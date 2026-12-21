using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// AmbushCheck, the prepared ambushes across the closing of the game (section 47 with ecology's mid-expedition resume,
// ExpeditionSave). Two runs of the editor, so the game really closes between them, as EcologyCheck.Quit / Resume do:
//   -executeMethod AmbushCheck.Quit     seed 7: day one walked, night 1 prepares a loot guard, night 2 the Golden Bait;
//                                       at night on day three the game is closed by its own path (SaveVault.Quit)
//   -executeMethod AmbushCheck.Resume   at the title screen: the save loads as at start-up and Continue is pressed; the
//                                       same arch (bait, hider on the beam, posts) and the same guard stand as they were,
//                                       nothing is applied twice, nothing is duplicated, and both still work
// The save folder and what the first run saw are kept in a scratch folder (-ambushResume <folder>).
public static partial class AmbushCheck
{
    public static void Quit()
    {
        string folder=ResumeFolder;
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        Directory.CreateDirectory(folder);
        Begin("quit");
    }
    public static void Resume()=>Begin("resume");
    static string ResumeFolder=>Arg("-ambushResume",Path.Combine(Path.GetTempPath(),"DungeonAmbushResume"));
    [Serializable] sealed class Seen
    {
        public string expedition="",bait="",baitLoot="",guard="",guardLoot="",groups="",rooms="";
        public int seed,day,runDay,hiders,posts,nights,baitCopies;
        public float hour;
        public Vector3 baitSpot,guardSpot,guardLootAt;
        public System.Collections.Generic.List<Vector3> perches=new(),grounds=new();
        public System.Collections.Generic.List<string> nightIds=new();
    }
    static string Groups()=>string.Join("; ",ScavengerGroups.All.Where(g=>!g.Eliminated).OrderBy(g=>g.id).Select(g=>$"{g.id} {g.Survivors}"));

    static IEnumerator QuitRun()
    {
        string folder=ResumeFolder;
        var t=AmbushTuning.Live;var run=RunManager.Instance;
        int seed=int.Parse(Arg("-patternSeed",PatternSeed.ToString()));
        homeId="";var load=Load(seed);while(load.MoveNext())yield return load.Current;
        ExpeditionSave.Clear();CreatureSave.Clear();TrapSave.Clear();
        SaveVault.FolderOverride=Path.Combine(folder,"Saves");SaveVault.Enabled=true;
        homeId=Home()?.id??"";
        run.currentDay=1;run.expeditionDangerLevel=0;run.maxDays=14;
        t.perMember=8;t.maxBudget=40;t.maxChangesPerNight=10;t.localDanger=40;
        var day1=DayOne(6);while(day1.MoveNext())yield return day1.Current;
        // Night 1: a loot guard by the group's loot. Night 2: the Golden Bait with the members left (the guard still holds).
        Only("lootguard");
        var adv=Advance();while(adv.MoveNext())yield return adv.Current;
        Put(Caravan());foreach(var _ in Wait(3))yield return null;
        Only("goldenbait");
        adv=Advance();while(adv.MoveNext())yield return adv.Current;
        Put(Caravan());foreach(var _ in Wait(3))yield return null;
        var gb=FindBait();
        var guard=AmbushPattern.All.FirstOrDefault(x=>x && x.kind==AmbushPattern.Kind.LootGuard && x.State=="Waiting");
        // Day three, at night, at the caravan: the game is closed.
        DayClock.SetHour(23.25f);
        foreach(var _ in Wait(1))yield return null;
        var seen=new Seen{expedition=W.plan.expedition,seed=W.plan.seed,day=W.plan.day,runDay=run.currentDay,hour=DayClock.Hour,groups=Groups(),rooms=ExpeditionSave.Fingerprint(W.plan)};
        seen.nightIds.AddRange(AmbushLedger.Nights.Select(n=>n.id));seen.nights=seen.nightIds.Count;
        if(gb)
        {
            seen.bait=gb.id;seen.baitLoot=gb.Bait?gb.Bait.itemName:"";seen.baitSpot=gb.BaitSpot;
            seen.baitCopies=W.GetComponentsInChildren<LootItem>().Count(x=>!x.Claimed && x.itemName==seen.baitLoot);
            foreach(var h in gb.hiders)if(h && h.Waiting)seen.perches.Add(h.transform.position);
            foreach(var f in gb.flankers)if(f && f.Holding)seen.grounds.Add(f.transform.position);
            seen.hiders=seen.perches.Count;seen.posts=seen.grounds.Count;
        }
        if(guard && guard.posts.Count>0 && guard.loot){seen.guard=guard.id;seen.guardSpot=guard.posts[0].transform.position;seen.guardLoot=guard.loot.itemName;seen.guardLootAt=guard.loot.transform.position;}
        Ok(gb && gb.Now==GoldenBait.Phase.Waiting && seen.hiders>0 && guard && seen.guard!="" && DayClock.Night && seen.day==3,
            $"before closing, day {seen.day} at {DayClock.Reading(seen.hour)} (night {DayClock.Night}): the Golden Bait {seen.bait} waits with '{seen.baitLoot}' ({seen.baitCopies} of it in the ruins), {seen.hiders} hider(s) on the beam and {seen.posts} on the ground; the loot guard {seen.guard} holds by '{seen.guardLoot}'; nights {string.Join(", ",seen.nightIds)}; groups {seen.groups}");
        int saves=SaveVault.Saves;
        SaveVault.Quit();
        PlayerPrefs.Save();
        var file=File.Exists(SaveVault.MainPath)?JsonUtility.FromJson<SaveVault.SaveFile>(File.ReadAllText(SaveVault.MainPath)):null;
        var ex=file?.prefs.FirstOrDefault(x=>x.key==ExpeditionSave.StorageKey);var am=file?.prefs.FirstOrDefault(x=>x.key==AmbushLedger.StorageKey);
        Ok(SaveVault.Saves==saves+1 && file!=null && ex!=null && ex.value.Contains(seen.expedition) && am!=null && am.value.Contains(seen.expedition) && am.value.Contains(seen.bait) && am.value.Contains(seen.guard) && am.value.Contains("\"places\""),
            $"closing the game writes the save ({SaveVault.LastResult}) with the expedition in progress and the ambush book ({am?.value.Length} characters: its nights, groups and both encounters with their posts)");
        File.WriteAllText(Path.Combine(folder,"seen.json"),JsonUtility.ToJson(seen,true));
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;
    }

    static IEnumerator ResumeRun()
    {
        string folder=ResumeFolder;
        string seenPath=Path.Combine(folder,"seen.json");
        if(!File.Exists(seenPath)){Ok(false,"AmbushCheck.Quit must be run first (no "+seenPath+")");yield break;}
        var seen=JsonUtility.FromJson<Seen>(File.ReadAllText(seenPath));
        for(int i=0;i<300 && SceneManager.GetActiveScene().name!=TitleScreen.SceneName;i++)yield return null;
        // A new process: the stores are wiped as well, so the save file alone must do.
        ExpeditionSave.Clear();CreatureSave.Clear();TrapSave.Clear();AmbushLedger.Clear(true);
        SaveVault.FolderOverride=Path.Combine(folder,"Saves");SaveVault.Enabled=true;
        bool loaded=SaveVault.Load();
        Ok(loaded && ExpeditionSave.Stored && PlayerPrefs.HasKey(AmbushLedger.StorageKey),$"a new run of the game at the title screen: the save loads ({SaveVault.LastResult}) with an expedition in progress and the ambush book");
        TitleScreen.Continue();
        for(int i=0;i<3600 && (SceneManager.GetActiveScene().name!="DungeonScene" || !KistaWorld.Live || !ExpeditionSave.Settled);i++)yield return null;
        for(int i=0;i<1800 && !(p=Object.FindAnyObjectByType<PlayerAttack>());i++)yield return null;
        hp=p.GetComponent<Health>();cc=p.GetComponent<CharacterController>();fpc=p.GetComponent<StarterAssets.FirstPersonController>();
        hp.ConfigureState(90000,90000,false);
        // The director sets the ambushes up again once the creatures are back.
        for(int i=0;i<600 && AmbushDirector.Resumes==0;i++)yield return null;
        foreach(var _ in Frames(10))yield return null;
        var world=W;var plan=world?world.plan:null;
        Ok(plan!=null && ExpeditionSave.Resumes==1 && plan.expedition==seen.expedition && plan.day==seen.day && AmbushDirector.Resumes==1,
            $"Continue takes the expedition up again ({ExpeditionSave.LastResult}); the ambush director set it up again: {string.Join(" | ",AmbushDirector.Live.ResumeLog)}");
        if(plan==null)yield break;
        homeId="";
        // Nothing applied twice: the same nights, none since.
        Ok(AmbushLedger.Expedition==seen.expedition && AmbushLedger.Nights.Count==seen.nights && seen.nightIds.All(AmbushLedger.Applied) && AmbushDirector.Live.NightsApplied==0,
            $"the ambush book is the saved one: {AmbushLedger.Nights.Count} nights ({string.Join(", ",AmbushLedger.Nights.Select(n=>n.id))}; saved {seen.nights}), none applied since the resume ({AmbushDirector.Live.NightsApplied})");
        Ok(Groups()==seen.groups,$"the groups and their survivors: {Groups()} (saved {seen.groups})");
        // The Golden Bait: the same arch, the same bait (one copy, not two), the hider back on the beam, the ground posts held.
        var gb=GoldenBait.All.FirstOrDefault(x=>x && x.id==seen.bait);
        int copies=world.GetComponentsInChildren<LootItem>().Count(x=>!x.Claimed && x.itemName==seen.baitLoot);
        var perches=gb?gb.hiders.Where(h=>h && h.Waiting).Select(h=>h.transform.position).ToList():new System.Collections.Generic.List<Vector3>();
        float perchOff=seen.perches.Count==0?99:seen.perches.Max(s=>perches.Count==0?99:perches.Min(q=>(q-s).magnitude));
        int grounds=gb?gb.flankers.Count(f=>f && f.Holding):0;
        Ok(gb && gb.Now==GoldenBait.Phase.Waiting && gb.Bait && gb.Bait.itemName==seen.baitLoot && Flat(gb.Bait.transform.position-seen.baitSpot).magnitude<.6f && copies==seen.baitCopies && perches.Count==seen.hiders && perchOff<.8f && grounds==seen.posts,
            $"the Golden Bait {seen.bait} stands again: waiting {(gb?gb.Now.ToString():"missing")}, bait '{(gb&&gb.Bait?gb.Bait.itemName:"")}' {(gb&&gb.Bait?Flat(gb.Bait.transform.position-seen.baitSpot).magnitude:-1):F2} m from its spot ({copies} in the ruins, saved {seen.baitCopies}: not duplicated), {perches.Count} hider(s) on the beam (saved {seen.hiders}, at most {perchOff:F2} m from where they were), {grounds} on the ground (saved {seen.posts})");
        var guard=AmbushPattern.All.FirstOrDefault(x=>x && x.id==seen.guard);
        var post=guard?guard.posts.FirstOrDefault():null;
        Ok(guard && guard.State=="Waiting" && post && post.Holding && Flat(post.transform.position-seen.guardSpot).magnitude<.6f && guard.loot && guard.loot.itemName==seen.guardLoot,
            $"the loot guard {seen.guard} holds again: {(guard?guard.State:"missing")}, post {(post?Flat(post.transform.position-seen.guardSpot).magnitude:-1):F2} m from where it held, by '{(guard&&guard.loot?guard.loot.itemName:"")}'");
        // Both still work: the guarded loot taken sets the guard on the thief; walking up to the bait brings the drop.
        if(guard && guard.loot && post)
        {
            // Taken from beyond its reach, on the far side of the loot from it (out of its view).
            var away=Flat(guard.loot.transform.position-post.transform.position);var dirA=away.sqrMagnitude>.01f?away.normalized:-post.Facing;
            Put(Floor(post.transform.position+dirA*Mathf.Max(post.reach+1.2f,away.magnitude+.8f)));Look(guard.loot.transform.position-(p.transform.position+Vector3.up*1.6f));
            foreach(var _ in Frames(3))yield return null;
            guard.loot.Pickup();
            var u=Until(()=>guard.State!="Waiting",4);while(u.MoveNext())yield return u.Current;
            Ok(guard.State=="Robbed" && post.Brain && post.Brain.Target==hp,$"after the resume, taking the guarded loot sets the guard on the thief ({guard.State}: {guard.How}; target {(post.Brain&&post.Brain.Target?post.Brain.Target.name:"none")})");
            post.Brain.gameObject.SetActive(false);
            Put(Caravan());foreach(var _ in Wait(2))yield return null;
        }
        if(gb && gb.Now==GoldenBait.Phase.Waiting)
        {
            Put(Floor(gb.Door-gb.Inward*4));Look(gb.Inward);
            foreach(var _ in Wait(1))yield return null;
            Put(Floor(gb.BaitSpot-gb.Inward*.3f));Look(gb.BaitSpot-(p.transform.position+Vector3.up*1.6f));
            var u=Until(()=>gb.Now!=GoldenBait.Phase.Waiting,10);while(u.MoveNext())yield return u.Current;
            Ok(gb.Now!=GoldenBait.Phase.Waiting,$"after the resume, walking in under the arch to the bait brings the hider down ({gb.Now}; {gb.log.LastOrDefault()})");
        }
        // A save now holds the same book, with these outcomes.
        SaveVault.Gather();SaveVault.Save("ambush check, resumed");
        var file=File.Exists(SaveVault.MainPath)?JsonUtility.FromJson<SaveVault.SaveFile>(File.ReadAllText(SaveVault.MainPath)):null;
        var am=file?.prefs.FirstOrDefault(x=>x.key==AmbushLedger.StorageKey);
        Ok(am!=null && am.value.Contains(seen.expedition) && am.value.Contains("Robbed"),$"a save after the resume keeps the same ambush book with what happened since ({am?.value.Length} characters)");
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;
    }
}
