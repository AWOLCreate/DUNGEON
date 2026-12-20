using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Early-campaign pacing for a solo beginner, through real scene changes: a fresh character's first Kista cycle,
// days one to three (dens and spoils each day, the first-day grace on day one only), extraction with what the caravan
// holds, the guild tray and its payout against the quota, the next cycle, and re-supplying with what was earned
// (no gold handed out by the check). The fights have their own trial (PhaseIIITest.Novice); here the beginner is
// invulnerable and gathers every loose spoil it can reach, so the spoils counted are what a thorough party could carry.
// Checks that the loop never leaves a beginner stuck: the first quota is within reach of the spoils Kista offers,
// a met quota pays enough to re-supply, and the grace ends after the first win.
//   -executeMethod BeginnerCampaignCheck.Run    prints "BEGIN results N checks, M failures"
[InitializeOnLoad]
public static class BeginnerCampaignCheck
{
    const string Key="Dungeon.BeginnerCampaignCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static BeginnerCampaignCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("BEGIN FAIL "+what);}else Debug.Log("BEGIN ok "+what);}
    static void Note(string what)=>Debug.Log("BEGIN note "+what);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var a=Environment.GetCommandLineArgs();int at=Array.IndexOf(a,"-beginnerseed");
        SessionState.SetInt("Kista.Seed",at>=0 && at+1<a.Length && int.TryParse(a[at+1],out var s)?s:11);
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static readonly Dictionary<string,string> was=new();
    static void Keys(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){was[name]=get();set("Dungeon.BeginnerTest."+name);}else if(was.TryGetValue(name,out var v))set(v);}
        K("Skills",()=>CharacterSkills.StorageKey,v=>CharacterSkills.StorageKey=v);
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>{ExpeditionJournal.StorageKey=v;ExpeditionJournal.ResetJournal();});
        K("Caravan",()=>CaravanWorks.StorageKey,v=>CaravanWorks.StorageKey=v);
        K("Bosses",()=>BossVariants.StorageKey,v=>BossVariants.StorageKey=v);
        K("Contracts",()=>GuildContracts.StorageKey,v=>{GuildContracts.StorageKey=v;GuildContracts.Reload();});
        K("Look",()=>Appearance.StorageKey,v=>Appearance.StorageKey=v);
        K("Difficulty",()=>ExpeditionDifficulty.StorageKey,v=>ExpeditionDifficulty.StorageKey=v);
    }
    static void Clean(){foreach(var (k,_) in SaveVault.Stores())PlayerPrefs.DeleteKey(k);GuildStanding.ResetStanding();ExpeditionJournal.ResetJournal();GuildContracts.Forget();}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        try{Clean();Keys(false);}catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"BEGIN results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static void Put(GameObject me,Vector3 p){var cc=me.GetComponent<CharacterController>();if(cc)cc.enabled=false;me.transform.position=p+Vector3.up*.05f;if(cc)cc.enabled=true;Physics.SyncTransforms();}
    static IEnumerable<object> Travel(string scene)
    {
        RunManager.Instance.TravelToScene(scene);
        foreach(var _ in TrialWait.RealUntil(()=>!(SceneManager.GetActiveScene().name!=scene || !DungeonParty.Local<Inventory>()),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
    }
    // Loose spoils are set down inside the caravan, a little apart, the richest for their weight first, as far as its
    // capacity allows (a sensible party leaves the cheap and heavy behind).
    static IEnumerable<object> Haul(CaravanZone zone)
    {
        var box=zone.GetComponent<Collider>().bounds;int n=zone.CurrentCargoValue>0?Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Count(l=>l && zone.ContainsLoot(l)):0;
        float room=CaravanWorks.Capacity-zone.CargoWeight;
        static float W(LootItem l)=>Mathf.Max(.1f,l.GetData()?.TotalWeight??1);
        foreach(var l in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l && !l.Claimed && !zone.ContainsLoot(l) && !(l.GetData()?.definition && l.GetData().definition.category==ItemKind.Consumable)).OrderByDescending(l=>l.TotalValue/W(l)).ToList())
        {
            if(W(l)>room)continue;room-=W(l);
            var rb=l.GetComponent<Rigidbody>();if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;}
            float x=Mathf.Lerp(box.min.x+.3f,box.max.x-.3f,(n%5)/4f),z=Mathf.Lerp(box.min.z+.3f,box.max.z-.3f,(n/5%5)/4f);
            l.transform.position=new Vector3(x,box.min.y+.4f+n/25*.35f,z);n++;
        }
        Physics.SyncTransforms();
        foreach(var _ in Wait(1))yield return null;
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in Wait(1))yield return null;
        Keys(true);Clean();CharacterSkills.ResetCharacter();
        var rm=RunManager.Instance;
        Inventory bag()=>DungeonParty.Local<Inventory>();
        GameObject me()=>bag()?bag().gameObject:null;
        int gold0=bag().gold,quota=rm.quotaTarget;
        Note($"a new character: {gold0} gold, quota {quota} in {rm.maxDays} days (cycle quotas {string.Join(", ",Enumerable.Range(0,4).Select(k=>Mathf.RoundToInt(quota*Mathf.Pow(rm.quotaGrowthMultiplier,k))))})");
        Ok(ExpeditionDifficulty.Chosen==ExpeditionDifficulty.Tier.Novice && NoviceGrace.CampaignsWon==0,"a new character sets out on the Novice tier with no campaign won");

        // ---- Days one to three. ----
        foreach(var _ in Travel("DungeonScene"))yield return null;
        foreach(var _ in TrialWait.RealUntil(()=>KistaWorld.Live,90f))yield return null;
        foreach(var _ in Wait(1))yield return null;
        var seen=new HashSet<int>();int spoils=0,keptOvernight=0;var brutes=new int[rm.maxDays+1];
        for(int day=1;day<=rm.maxDays;day++)
        {
            var world=KistaWorld.Live;
            Ok(world && rm.currentDay==day,$"day {day} is in Kista ({(world?world.plan.destination:"none")}, day {rm.currentDay})");
            if(!world)break;
            Health life=me().GetComponent<Health>();life.Invulnerable=true;
            var dens=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Where(s=>s.monster).GroupBy(s=>s.monster.tribe).ToDictionary(g=>g.Key,g=>g.Count());
            var loot=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l && !l.Claimed && seen.Add(l.GetInstanceID())).ToList();
            int value=loot.Sum(l=>l.TotalValue);spoils+=value;
            Note($"day {day}: grace {NoviceGrace.Active}, dens {string.Join(", ",dens.Select(kv=>kv.Key+" "+kv.Value))}, {loot.Count} new spoils worth {value} ({spoils} so far)");
            if(day==1)
            {
                Ok(NoviceGrace.Active,"the first day of a first expedition carries the grace");
                Ok(!dens.ContainsKey(Tribe.Brute),"and meets no Brute");
                var aid=loot.Where(l=>l.GetData()?.definition && l.GetData().definition.category==ItemKind.Consumable).Select(l=>l.GetData().definition.displayName).ToList();
                Note($"modifiers {string.Join(", ",ExpeditionModifiers.Active.Select(m=>m.name))}; {loot.Count(l=>l.name.Contains(".supply "))} placed early supplies, {world.plan.rooms.Count} rooms, ramping {NoviceGrace.Ramping}");
                Ok(aid.Count>=1,$"an early expedition finds remedies to bind wounds with ({aid.Count}: {string.Join(", ",aid.GroupBy(x=>x).Select(g=>g.Count()+" "+g.Key))})");
            }
            else Ok(!NoviceGrace.Active,$"day {day} has no grace");
            brutes[day]=dens.TryGetValue(Tribe.Brute,out var nb)?nb:0;
            if(day>1)Ok(brutes[day]>=brutes[day-1] && brutes[day]-brutes[day-1]<=3,$"Brute dens ramp up gently ({brutes[day-1]} on day {day-1}, {brutes[day]} on day {day})");
            var zone=Object.FindAnyObjectByType<CaravanZone>();
            Ok(zone,"the caravan waits at the entrance");
            if(!zone)break;
            int before=zone.CurrentCargoValue;if(day>1)Ok(before>=keptOvernight,$"the caravan keeps its load overnight ({keptOvernight} before the night, {before} in the morning)");
            foreach(var _ in Haul(zone))yield return null;
            Note($"day {day}: the caravan holds {zone.CurrentCargoValue} ({zone.CargoWeight:F0} weight)");
            if(day==rm.maxDays)break;
            keptOvernight=zone.CurrentCargoValue;
            Put(me(),zone.transform.position);
            foreach(var _ in Wait(.5f))yield return null;
            Ok(rm.StayOvernightAtCaravan(),$"the night after day {day} is spent at the caravan");
            foreach(var _ in TrialWait.RealUntil(()=>KistaWorld.Live,90f))yield return null;
            foreach(var _ in Wait(2))yield return null;
        }
        var hold=Object.FindAnyObjectByType<CaravanZone>();
        int carried=hold?hold.CurrentCargoValue:0;
        Ok(carried>=quota,$"a thorough beginner can carry the first quota out of Kista in {rm.maxDays} days ({carried} carried, {spoils} found, quota {quota})");
        Note($"spoils found against later quotas: cycle 2 needs {Mathf.RoundToInt(quota*rm.quotaGrowthMultiplier)}, cycle 3 {Mathf.RoundToInt(quota*rm.quotaGrowthMultiplier*rm.quotaGrowthMultiplier)}");

        // ---- Extraction, the guild tray and the payout. ----
        foreach(var _ in Travel("CampScene"))yield return null;
        if(Object.FindAnyObjectByType<CaravanZone>() is CaravanZone campHold){var cb=campHold.GetComponent<Collider>().bounds;var near=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l && cb.Intersects(l.GetComponent<Collider>()?l.GetComponent<Collider>().bounds:new Bounds(l.transform.position,Vector3.zero))).ToList();Note($"at camp the caravan holds {campHold.CurrentCargoValue} ({campHold.CargoWeight:F2} of {CaravanWorks.Capacity}); in its bounds {near.Count} spoils: {string.Join(", ",near.Where(l=>!campHold.ContainsLoot(l)).Select(l=>l.itemName+" "+l.TotalValue+" w"+(l.GetData()?.TotalWeight??0)))}");}
        var recap=ExpeditionJournal.Last;
        Ok(recap!=null && recap.outcome=="Extracted",$"the expedition is recorded as extracted ({recap?.outcome}, {recap?.days} days)");
        foreach(var _ in Travel("GuildScene"))yield return null;
        var guildHold=Object.FindAnyObjectByType<CaravanZone>();
        Ok(guildHold && guildHold.CurrentCargoValue==carried,$"the caravan's load arrives at the guild ({(guildHold?guildHold.CurrentCargoValue:-1)} of {carried})");
        var tray=Object.FindAnyObjectByType<SellZone>();var button=Object.FindAnyObjectByType<SellButton>();
        Ok(tray && button,"the guild has its tray and turn-in");
        if(!tray || !button)yield break;
        var trayBox=tray.GetComponent<Collider>().bounds;int k2=0;
        foreach(var l in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l && !l.Claimed && guildHold.ContainsLoot(l)).ToList())
        {
            var rb=l.GetComponent<Rigidbody>();if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;}
            var c=trayBox.center;var e=trayBox.extents*.6f;l.transform.position=new Vector3(c.x-e.x+2*e.x*(k2%6)/5f,c.y+k2/36*.2f,c.z-e.z+2*e.z*(k2/6%6)/5f);k2++;
        }
        Physics.SyncTransforms();
        foreach(var _ in Wait(1))yield return null;
        int onTray=tray.GetLootValue(),goldBefore=bag().gold;
        Ok(tray.GetLootCount()==k2,$"everything the caravan brought lies on the tray ({tray.GetLootCount()} of {k2})");
        Ok(button.Press(bag()),$"the tray is turned in ({tray.GetLootCount()} left, {onTray} value laid out)");
        foreach(var _ in Wait(.5f))yield return null;
        int earned=bag().gold-goldBefore;
        Note($"turn-in: {rm.CurrentQuotaValue}/{rm.quotaTarget}, {earned} gold earned at the tray; {rm.CycleSummary}");
        rm.ResolveCycleAtGuildExit();
        Ok(rm.LastCycleSucceeded,$"the first quota is met ({rm.CurrentQuotaValue}/{quota})");
        Ok(earned>0 && earned<=Mathf.CeilToInt(onTray*.5f*NoviceGrace.EarlyPay[0])+1,$"a first campaign pays at the early rate ({earned} gold for {onTray} value, rate x{NoviceGrace.EarlyPay[0]})");
        earned=bag().gold-goldBefore;
        Ok(NoviceGrace.CampaignsWon==1 && !NoviceGrace.Active,$"one campaign won ends the grace ({NoviceGrace.CampaignsWon} won)");

        // ---- The next cycle and re-supplying with what was earned. ----
        foreach(var _ in Travel("CampScene"))yield return null;
        if(rm.CycleResolved)rm.ResolveCycleAndReturnToCamp();
        foreach(var _ in Wait(1))yield return null;
        Note($"cycle {rm.cycleNumber}: quota {rm.quotaTarget}, {bag().gold} gold ({bag().gold-gold0:+#;-#;0} since the start, {earned} from the guild)");
        int goldNow=bag().gold;
        var kit=new[]{"supplies","medical"}.Select(id=>(id,ok:CaravanWorks.Buy(id,bag(),out var said),said)).ToList();
        foreach(var (id,okBuy,said) in kit)Note($"re-supply {id}: {(okBuy?"bought":"not bought")} ({said})");
        Ok(kit.Any(x=>x.ok),$"what the first cycle paid re-supplies the caravan ({goldNow} gold before, {bag().gold} after)");
    }
}
