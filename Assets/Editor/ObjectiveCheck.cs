using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Phase X milestone 26 (sections 133-136): a multi-night objective, played over three nights from the camp.
//   -executeMethod ObjectiveCheck.Run   prints "OBJECTIVE results N checks, M failures"
[InitializeOnLoad]
public static class ObjectiveCheck
{
    const string Key="Dungeon.ObjectiveCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static ObjectiveCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("OBJECTIVE FAIL "+what);}else Debug.Log("OBJECTIVE ok "+what);}
    static readonly Dictionary<string,string> was=new();
    static void Keys(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){was[name]=get();set("Dungeon.ObjectiveTest."+name);}else if(was.TryGetValue(name,out var v))set(v);}
        K("Objective",()=>ExpeditionObjectives.StorageKey,v=>ExpeditionObjectives.StorageKey=v);
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>{ExpeditionJournal.StorageKey=v;ExpeditionJournal.ResetJournal();});
        K("Caravan",()=>CaravanWorks.StorageKey,v=>CaravanWorks.StorageKey=v);
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",7);
        SessionState.SetString("Dungeon.Objective.Force","mechanism");
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){Keys(true);GuildStanding.ResetStanding();}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        GuildStanding.ResetStanding();ExpeditionJournal.ResetJournal();
        Keys(false);
        SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Objective.Force");SessionState.EraseString("Dungeon.Modifiers.Force");
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"OBJECTIVE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static PlayerAttack Me()=>DungeonParty.Local<PlayerAttack>();
    static void Put(Vector3 p){var me=Me();var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=p+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();}
    static int Cogs()=>Me().GetComponent<Inventory>().items.Where(i=>i.definition==ExpeditionObjectives.Cog).Sum(i=>i.quantity);
    static IEnumerator<object> Play()
    {
        // ---- Rules that need no dungeon ----
        Ok(ExpeditionObjectives.Cog && ExpeditionObjectives.Relic && ExpeditionObjectives.Cog.worldPrefab,"the cog and the relic exist as items");
        var plan=new KistaPlan(3,"kista"){expedition="trial-last-night"};
        SessionState.SetString("Dungeon.Objective.Force","");
        Ok(ExpeditionObjectives.Decide(plan,3,3)==null,"no objective is offered on the last night, when nothing could supply it");
        int offered=0;
        for(int s=0;s<40;s++){var p=new KistaPlan(s,"kista"){expedition="trial-"+s};if(ExpeditionObjectives.Decide(p,1,3)!=null)offered++;ExpeditionObjectives.Forget("kista","trial-"+s);}
        Ok(offered>4 && offered<36,$"only some expeditions hold an objective ({offered} of 40)");
        var survey=new ExpeditionObjectives.Record{kind="survey",destination="kista",expedition="trial-survey",needed=3};
        for(int i=0;i<3;i++)survey.pieces.Add(new ExpeditionObjectives.Piece{room="r"+i});
        foreach(var p in survey.pieces)ExpeditionObjectives.Taken(survey,p,null);
        int dropped=0;
        bool first=ExpeditionObjectives.Reward(survey,Vector3.zero,(d,at)=>dropped++);
        bool again=ExpeditionObjectives.Reward(survey,Vector3.zero,(d,at)=>dropped++);
        var copy=ExpeditionObjectives.Load("kista","trial-survey");copy.rewarded=false;
        bool reloaded=ExpeditionObjectives.Reward(copy,Vector3.zero,(d,at)=>dropped++);
        Ok(first && !again && !reloaded && dropped==2,$"a lost survey's cache is given once, even from a stale copy ({dropped} items)");
        ExpeditionObjectives.Forget("kista","trial-survey");
        SessionState.SetString("Dungeon.Objective.Force","mechanism");

        // ---- Three nights ----
        foreach(var _ in TrialWait.RealUntil(()=>Me(),90f))yield return null;
        var rm=RunManager.Instance;rm.maxDays=3;
        rm.TravelToScene("DungeonScene");
        foreach(var _ in TrialWait.RealUntil(()=>!(SceneManager.GetActiveScene().name!="DungeonScene" || !KistaWorld.Live || !Me()),90f))yield return null;
        foreach(var _ in Wait(3))yield return null;
        var site=KistaWorld.Live.GetComponent<ObjectiveSite>();
        var r=site?site.Record:null;
        Ok(r!=null && r.kind=="mechanism" && site.Mechanism,$"the first night: a sealed mechanism ({ExpeditionObjectives.Describe(r)})");
        if(r==null)yield break;
        Ok(site.Pieces.Count==0,"its cogs are not in the first night's halls");
        Put(site.Mechanism.position+site.Mechanism.forward*1.7f);
        foreach(var _ in Wait(.5f))yield return null;
        Ok(!r.restored,"without the cogs the mechanism stays sealed");
        string room=r.room;int needed=r.needed;
        for(int night=2;night<=3 && Cogs()<needed;night++)
        {
            var zone=Object.FindAnyObjectByType<CaravanZone>();
            Put(zone.transform.position);foreach(var _ in Wait(.5f))yield return null;
            int day=rm.currentDay;
            Ok(rm.StayOvernightAtCaravan() && rm.currentDay==day+1,$"a night at the caravan (day {rm.currentDay})");
            foreach(var _ in TrialWait.RealUntil(()=>!(!KistaWorld.Live || !KistaWorld.Live.GetComponent<ObjectiveSite>() || KistaWorld.Live.GetComponent<ObjectiveSite>().Day!=rm.currentDay),90f))yield return null;
            foreach(var _ in Wait(3))yield return null;
            site=KistaWorld.Live.GetComponent<ObjectiveSite>();r=site.Record;
            var plan2=KistaWorld.Live.plan;
            Ok(r.room==room && r.needed==needed,"the objective is the same one after the night");
            Ok(site.Pieces.Count>0 && site.Pieces.All(p=>plan2.rooms.First(x=>x.id==p.piece.room).day==rm.currentDay),$"night {rm.currentDay}: {site.Pieces.Count} cogs, only in halls grown overnight");
            foreach(var (p,t) in site.Pieces.ToList()){Put(t.position);foreach(var _ in Wait(.4f))yield return null;}
            Ok(Cogs()==r.Found && r.pieces.All(p=>p.taken),$"the cogs are recovered ({Cogs()} of {needed})");
        }
        Ok(Cogs()>=needed,$"all {needed} cogs found over the nights");
        Put(site.Mechanism.position+site.Mechanism.forward*1.7f);
        foreach(var _ in Wait(1))yield return null;
        Ok(r.restored && !r.rewarded && Cogs()==0 && ExpeditionObjectives.Load(r.destination,r.expedition).restored,"the cogs go in, and that is kept while it is still opening");
        foreach(var _ in TrialWait.RealUntil(()=>r.rewarded,40f))yield return null;
        Ok(site.Vault.Open,"the reward waits until the vault stands open");
        Ok(r.restored && r.rewarded && site.Drops>=2 && Cogs()==0,$"brought back, they restore the mechanism and open the chamber ({site.Drops} rewards)");
        Ok(PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","").Contains("objective:"),"the reward is one guild transaction");
        Ok(ExpeditionJournal.Current!=null && ExpeditionJournal.Current.notable.Any(n=>n.Contains("mechanism")),"the journal remembers it");
        var stored=ExpeditionObjectives.Load(r.destination,r.expedition);
        Ok(stored.restored && stored.rewarded && !ExpeditionObjectives.Reward(stored,Vector3.zero,(d,a)=>{}),"kept as done: no second reward");
    }
}
