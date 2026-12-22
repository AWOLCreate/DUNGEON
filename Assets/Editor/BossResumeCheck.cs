using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Save overhaul test E: a boss killed stays dead after the game is closed and the same expedition taken up again (BossSave).
// Two runs of the editor, so the game really closes between them:
//   -executeMethod BossResumeCheck.Quit    kills the boss of day two (or not, see the case), closes the game
//   -executeMethod BossResumeCheck.Resume  title screen, load, Continue
// -bossCase fallen (default: rewards laid, body uncarved) | carved | falling (closed as he falls, before his rewards) | fight (closed mid-fight)
// Quit in Hollowdeep: add -destination hollowdeep (Resume must find the way there from the save alone).
// Prints "BOSSSAVE results N checks, M failures". The save folder is a scratch one.
[InitializeOnLoad]
public static class BossResumeCheck
{
    const string Key="Dungeon.BossResumeCheck";
    static int count,errors;static float started;
    static IEnumerator<object> job;
    static BossResumeCheck()
    {
        if(SessionState.GetString(Key,"")=="")return;
        NoviceGrace.Enabled=false;NoviceGrace.EarlyRamp=false;
        EditorApplication.update+=Tick;
    }
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    static string Case=>Arg("-bossCase","fallen");
    static string Folder=>Path.Combine(Path.GetTempPath(),"DungeonBossResume");
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log("BOSSSAVE "+(pass?"PASS ":"FAIL ")+what);}
    public static void Quit()
    {
        if(Directory.Exists(Folder))Directory.Delete(Folder,true);
        Directory.CreateDirectory(Folder);
        Begin("quit","Assets/Scenes/DungeonScene.unity");
    }
    public static void Resume()=>Begin("resume","Assets/Scenes/TitleScene.unity");
    static void Begin(string mode,string scene)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetString(Key,mode);
        SessionState.SetInt("Kista.Seed",mode=="quit"?Arg("-destination","")==""?212:7:900);
        // The lottery is forced in both runs: the forced day is not part of a save (it does not exist in the game).
        SessionState.SetInt("Kista.Force",2);
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene(scene);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        try
        {
            if(started==0)started=Time.realtimeSinceStartup;
            if(Time.realtimeSinceStartup-started>900)throw new TimeoutException("BossResumeCheck "+mode);
            job??=mode=="quit"?QuitRun():ResumeRun();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;Time.captureFramerate=0;
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseInt("Kista.Force");SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"BOSSSAVE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    [Serializable] sealed class Seen
    {
        public string which="",expedition="",variant="";public int seed,day,boss,defeats,reputation,loot,health;
        public bool fallen,canCarve;public Vector3 at;public List<string> names=new();
    }
    static PlayerAttack p;static Health hp;
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static IEnumerable<object> Ready()
    {
        for(int i=0;i<3600 && (!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>() || !ExpeditionSave.Settled);i++)yield return null;
        p=DungeonParty.Local<PlayerAttack>();hp=p.GetComponent<Health>();hp.Invulnerable=true;
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        NightProwlers.Enabled=false;
        foreach(var _ in Wait(1))yield return null;
    }
    static void Put(Vector3 at)
    {
        if(UnityEngine.AI.NavMesh.SamplePosition(at,out var g,4,UnityEngine.AI.NavMesh.AllAreas))at=g.position;
        var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=at+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();
    }
    static GameObject Body(KistaWorld w)=>w.Bishop?w.Bishop.gameObject:w.Colossus?w.Colossus.gameObject:w.King?w.King.gameObject:null;
    static Health Life(KistaWorld w)=>w.Bishop?w.Bishop.Life:w.Colossus?w.Colossus.Brain.Life:w.King?w.King.Life:null;
    static string Phase(KistaWorld w)=>w.Bishop?w.Bishop.Now.ToString():w.Colossus?w.Colossus.Now.ToString():w.King?w.King.Phase:"none";
    static string Tune(KistaWorld w)=>Object.FindObjectsByType<IronColossusMusic>(FindObjectsSortMode.None).Where(m=>m.Loudness>0 || m.Playing!="").Select(m=>m.Playing).FirstOrDefault()??(w.King && w.King.Music && w.King.Music.Loudness>0?w.King.Music.Playing:"");
    static Vector3 Hall(KistaWorld w)=>w.Rooms[w.plan.boss].position;
    // Everything lying in and around the hall.
    static List<string> Spoils(KistaWorld w)=>Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(x=>x && !x.Claimed && x.gameObject.activeInHierarchy && w.InHall(x.transform.position,-1)).Select(x=>x.itemName).OrderBy(x=>x).ToList();

    static IEnumerator<object> QuitRun()
    {
        foreach(var _ in Ready())yield return null;
        Time.captureFramerate=30;
        ExpeditionSave.Clear();CreatureSave.Clear();
        SaveVault.FolderOverride=Path.Combine(Folder,"Saves");SaveVault.Enabled=true;
        var rm=RunManager.Instance;
        rm.StayOvernightAtCaravan();
        foreach(var _ in Wait(2))yield return null;
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        var w=KistaWorld.Live;
        Ok(w.plan.day==2 && w.plan.boss>=0 && Body(w),$"day {w.plan.day}: the boss is there ({(Body(w)?Body(w).name:"none")}, {w.plan.destination})");
        if(!Body(w))yield break;
        Put(Hall(w));
        // The Colossus only listens to someone who has come in; the next footfall wakes it.
        if(w.Colossus){foreach(var _ in Wait(1))yield return null;Put(Hall(w)+(w.Colossus.transform.position-Hall(w)).normalized);}
        for(int i=0;i<900 && !(w.Bishop?w.Bishop.Now==SeaBishop.Phase.Chapel:w.Colossus?w.Colossus.Now==IronColossus.Phase.Fighting:w.King.Phase!="Throne" && w.King.Phase!="Rise");i++)yield return null;
        var life=Life(w);
        Ok(w.HallSealed,$"walking in wakes him and seals the hall ({Phase(w)})");
        void Strike(int amount){life.Invulnerable=false;life.ReceiveHit(new CombatImpact(p.transform,life.transform.position+Vector3.up*1.5f,"Cut","Strike",amount,0,0,null,p.transform.forward,BodyPart.Body,0));}
        if(Case=="fight")Strike(60);
        else for(int i=0;i<900 && !life.IsDead;i++){Strike(99999);yield return null;}
        Ok(Case=="fight"?!life.IsDead && life.CurrentHealth<life.maxHealth:life.IsDead,$"{Case}: {life.CurrentHealth} of {life.maxHealth} health");
        foreach(var _ in Wait(Case=="falling"?1:Case=="fight"?.2f:8))yield return null;
        w=KistaWorld.Live;
        var carve=Body(w)?Body(w).GetComponent<Carvable>():null;
        if(Case=="carved")
        {
            Ok(carve && carve.CanCarve,"the body can be carved");
            typeof(Carvable).GetMethod("Resolve",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(carve,null);
            typeof(Carvable).GetMethod("HarvestItems",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(carve,null);
            Body(w).GetComponent<HarvestRight>().granted=true;
            typeof(Carvable).GetField("canCarve",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(carve,false);
            if(w.Colossus || w.Bishop)Object.Destroy(Body(w));
            foreach(var _ in Wait(1))yield return null;
        }
        // The guild's books look once a second.
        if(Case!="fight")foreach(var _ in Wait(Case=="falling"?.05f:1.5f))yield return null;
        string key=w.plan.destination=="hollowdeep"?"colossus":w.plan.destination=="cathedral"?"cathedral":"kista";
        var seen=new Seen{which=w.plan.destination,expedition=w.plan.expedition,seed=w.plan.seed,day=w.plan.day,boss=w.plan.boss,fallen=w.plan.defeated,defeats=BossVariants.Records.Defeats(key),reputation=GuildStanding.Reputation,
            at=Body(w)?Body(w).transform.position:Vector3.zero,names=Spoils(w),canCarve=Body(w) && Body(w).GetComponent<Carvable>().CanCarve,health=life?life.CurrentHealth:0};
        seen.loot=seen.names.Count;
        var bv=Body(w)?Body(w).GetComponent<BossVariant>():null;seen.variant=bv && bv.Variant!=null?bv.Variant.id:"";
        SaveVault.Quit();PlayerPrefs.Save();
        var book=ExpeditionSave.Read();
        Ok(book!=null && book.boss.known && book.boss.fallen==(Case!="fight") && (Case=="fight" || book.boss.paid==(Case!="falling" || w.Colossus || w.Bishop)),$"closing writes the boss into the record: fallen {book?.boss.fallen}, rewards laid {book?.boss.paid}, carved {book?.boss.granted}; {seen.loot} thing(s) in the hall: {string.Join(", ",seen.names)}");
        File.WriteAllText(Path.Combine(Folder,"seen.json"),JsonUtility.ToJson(seen,true));
    }
    static IEnumerator<object> ResumeRun()
    {
        var seen=JsonUtility.FromJson<Seen>(File.ReadAllText(Path.Combine(Folder,"seen.json")));
        for(int i=0;i<300 && SceneManager.GetActiveScene().name!=TitleScreen.SceneName;i++)yield return null;
        Time.captureFramerate=30;
        ExpeditionSave.Clear();CreatureSave.Clear();
        SaveVault.FolderOverride=Path.Combine(Folder,"Saves");SaveVault.Enabled=true;
        Ok(SaveVault.Load() && ExpeditionSave.Stored,$"the save loads ({SaveVault.LastResult})");
        TitleScreen.Continue();
        for(int i=0;i<3600 && (SceneManager.GetActiveScene().name!="DungeonScene" || !KistaWorld.Live);i++)yield return null;
        foreach(var _ in Ready())yield return null;
        var w=KistaWorld.Live;
        Ok(ExpeditionSave.Resumes==1 && w.plan.seed==seen.seed && w.plan.day==seen.day && w.plan.expedition==seen.expedition && w.plan.boss==seen.boss,$"the same expedition: {ExpeditionSave.LastResult}");
        foreach(var _ in Wait(3))yield return null;
        string key=seen.which=="hollowdeep"?"colossus":seen.which=="cathedral"?"cathedral":"kista";
        var life=Life(w);
        if(!seen.fallen)
        {
            Ok(!w.plan.defeated && life && !life.IsDead && life.CurrentHealth==life.maxHealth,$"a fight not finished starts over: {Phase(w)}, {life?.CurrentHealth} of {life?.maxHealth}");
            // He who is continued inside the throne hall finds the king getting up, and that has a piece of its own.
            Ok(Tune(w)=="" || Phase(w)=="Rise" && Tune(w)=="Rise",$"and no music of a fight plays before it does ({Tune(w)})");
            yield break;
        }
        bool gone=Case=="carved" && seen.which!="kista";
        Ok(w.plan.defeated && !w.plan.awake && !w.HallSealed && (gone?!Body(w) || !Body(w).activeInHierarchy:life && life.IsDead && Vector3.Distance(Body(w).transform.position,seen.at)<.6f),
            $"the boss is dead: {Phase(w)}, defeated {w.plan.defeated}, hall sealed {w.HallSealed}, body {(gone?"carved away":Body(w)?$"{Vector3.Distance(Body(w).transform.position,seen.at):0.00} m from where it fell":"missing")}");
        // Into the hall, right up to him, for a while.
        Put(Hall(w));foreach(var _ in Wait(6))yield return null;
        Ok(w.plan.defeated && !w.plan.awake && !w.HallSealed && (gone || life.IsDead && (Phase(w)=="Death" || Phase(w)=="Fallen")),$"walking into the hall wakes nothing ({Phase(w)})");
        Ok(Tune(w)=="",$"no music for a boss already dead ({Tune(w)})");
        var now=Spoils(w);
        if(Case=="falling")Ok(now.Count>seen.loot || seen.which!="kista",$"rewards not yet laid when the game closed are laid now ({seen.loot} to {now.Count}: {string.Join(", ",now)})");
        else Ok(now.SequenceEqual(seen.names),$"his rewards lie there once, as they did ({now.Count} of {seen.loot}: {string.Join(", ",now)})");
        Ok(BossVariants.Records.Defeats(key)==Mathf.Max(1,seen.defeats) && (Case=="falling" || GuildStanding.Reputation==seen.reputation),$"the defeat is counted once (records {BossVariants.Records.Defeats(key)}, were {seen.defeats}; reputation {GuildStanding.Reputation}, was {seen.reputation})");
        var carve=!gone && Body(w)?Body(w).GetComponent<Carvable>():null;
        Ok(Case=="carved"?!carve || !carve.CanCarve:carve && carve.CanCarve,Case=="carved"?"a body already carved gives nothing more":"the body can still be carved");
        Ok(w.Waygate && w.Waygate.Standing && w.InHall(w.Waygate.transform.position,1),"the way back to the entrance stands in his hall");
        // Saved again: the same record. And another night does not bring him back.
        ExpeditionSave.Store();var again=ExpeditionSave.Read();
        Ok(again!=null && again.boss.fallen && again.boss.paid && again.boss.variantPaid,$"saved again he is still fallen and paid ({again?.boss.fallen}, {again?.boss.paid})");
        bool slept=RunManager.Instance.StayOvernightAtCaravan();
        foreach(var _ in Wait(2))yield return null;
        w=KistaWorld.Live;
        Ok(slept && w.plan.day==3 && w.plan.defeated && !w.HallSealed && (!Life(w) || Life(w).IsDead || !Body(w).activeInHierarchy),$"after another night (day {w.plan.day}) he is still dead");
    }
}
