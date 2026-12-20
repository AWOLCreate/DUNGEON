using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Pass 6: fixtures across a quit and a resume, other than chests (EcologyCheck.Quit / Resume have those).
//   -executeMethod EcologyCheck.FixQuit   [-destination hollowdeep] [-ecoResume <folder>]
//   -executeMethod EcologyCheck.FixResume [-ecoResume <folder>]        (no -destination: the save must say where)
// The first run sets one fixture of every kind the dungeon has to a state other than the one it was built in, by its own
// action where it has one a player can take (a gate opened, a lever pulled, a cache found, a shrine knelt at, a brazier
// lit, an engine started, a mimic killed) and by its state where it has not (a deposit worked down), then closes the
// game by its own closing path. The second run starts at the title screen, continues, and reads every one of them.
public static partial class EcologyCheck
{
    public static void FixQuit()
    {
        string folder=FixFolder;
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        Directory.CreateDirectory(folder);
        Begin("fixquit",Dungeon);
        // -ecoWant mimic: the first seed whose plan, within three days, rolls a mimic into a treasury (read from the
        // plan alone, as the fixtures will roll it); the nights needed are spent at the caravan before anything is set.
        SessionState.SetInt("Eco.FixNights",int.Parse(Arg("-ecoNights","0")));
        if(Arg("-ecoWant","")=="mimic")
        {
            var profile=Resources.Load<GenerationProfile>("Kista/Strata");
            for(int days=1;days<=3;days++)for(int seed=1;seed<=120;seed++)
            {
                var plan=new KistaPlan(seed,"kista");
                for(int d=0;d<days;d++)plan.Extend(profile,-1);
                int room=plan.rooms.FindIndex(x=>x.theme=="Treasury" && CreatureVariants.Stream(plan.seed,0,plan.rooms.IndexOf(x)+8642).NextDouble()<Mimic.Odds(x.depth));
                if(room<0)continue;
                Debug.Log($"ECOFIX mimic wanted: seed {seed} rolls one into {plan.rooms[room].id} (depth {plan.rooms[room].depth:0.00}) by day {days}");
                SessionState.SetInt("Kista.Seed",seed);SessionState.SetInt("Eco.FixNights",days-1);
                return;
            }
            Debug.Log("ECOFIX mimic wanted: no seed of 120 rolls one within three days");
        }
    }
    public static void FixResume()
    {
        Begin("fixresume",Title);
        SessionState.SetInt("Kista.Seed",int.Parse(Arg("-ecoSeed","11"))+500);
    }
    static string FixFolder=>Arg("-ecoResume",Path.Combine(Path.GetTempPath(),"DungeonEcologyFixtures"));
    [Serializable] sealed class FixSeen
    {
        public string destination="",expedition="",rooms="";public int seed,day;
        public List<string> id=new(),kind=new(),how=new();public List<int> was=new(),now=new();
        public List<string> absent=new();
    }
    // Trap parts follow their traps (TrapSave); chests are in the other trial.
    static bool FixSkip(Interactable t)=>t is TrapHandle or TripwireAnchor or SpikePitStakes or TreasureChest;
    static readonly MethodInfo act=typeof(Interactable).GetMethod("Act",BindingFlags.Instance|BindingFlags.NonPublic);
    static IEnumerator<object> FixQuitRun()
    {
        string folder=FixFolder;
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        ExpeditionSave.Clear();CreatureSave.Clear();
        SaveVault.FolderOverride=Path.Combine(folder,"Saves");SaveVault.Enabled=true;
        var world=KistaWorld.Live;var plan=world.plan;
        KinTuning.Live.enabled=false;
        // Nothing comes at him while he works the fixtures (a trial condition).
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!m.GetComponent<Mimic>())m.enabled=false;
        for(int night=SessionState.GetInt("Eco.FixNights",0);night>0;night--)
        {
            bool slept=RunManager.Instance.StayOvernightAtCaravan();
            foreach(var _ in Wait(3))yield return null;
            for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
            Debug.Log($"ECOFIX a night at the caravan: {slept}, day {world.plan.day}");
        }
        plan=world.plan;
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!m.GetComponent<Mimic>())m.enabled=false;
        var seen=new FixSeen{destination=plan.destination,expedition=plan.expedition,seed=plan.seed,day=plan.day};
        var all=world.GetComponentsInChildren<Interactable>().Where(t=>t.id!="" && !FixSkip(t)).ToList();
        var outside=Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Where(t=>t.id!="" && !FixSkip(t) && !t.transform.IsChildOf(world.transform)).Select(t=>t.GetType().Name+" "+t.id).ToList();
        Debug.Log($"ECOFIX {plan.destination}: fixtures with a name under the dungeon: {string.Join(", ",all.GroupBy(t=>t.GetType().Name).Select(g=>g.Key+" x"+g.Count()))}; not under it: {(outside.Count==0?"none":string.Join(", ",outside.Take(12)))}");
        foreach(var group in all.GroupBy(t=>t.GetType()))
        {
            // A gate that only a mechanism moves is left to its lever; a locked or keyed thing has its need taken away.
            var thing=group.FirstOrDefault(t=>!(t is DungeonGate g && (g.mechanismOnly || g.state!=GateState.Closed)) && !(t is MimicLure l && !l.owner))??group.First();
            int was=thing.State;string how="its own action";
            Put(thing.Point+Vector3.up*.1f-thing.transform.forward*1.4f,Yaw(thing.transform.forward));
            yield return null;
            if(thing is MimicLure lure && lure.owner)
            {
                how="the mimic killed by the player";
                var life=lure.owner.GetComponent<Health>();
                life.ReceiveHit(new CombatImpact(p.transform,lure.owner.transform.position+Vector3.up*.5f,"Test","Box",999999,0,0));
                foreach(var _ in Wait(1.5f))yield return null;
            }
            else if(thing is MineralDeposit)
            {
                how="worked down by two pieces (its state set)";
                thing.Restore(Mathf.Max(0,was-2));
            }
            else
            {
                thing.needs="";
                try{act.Invoke(thing,new object[]{p});}catch(Exception e){how="its action failed ("+(e.InnerException??e).GetType().Name+")";}
                foreach(var _ in Wait(2.5f))yield return null;
                if(thing.State==was){how="its state set (its action changed nothing)";thing.Restore(was==0?1:0);}
            }
            foreach(var _ in Wait(.5f))yield return null;
            seen.id.Add(thing.id);seen.kind.Add(group.Key.Name);seen.how.Add(how);seen.was.Add(was);seen.now.Add(thing.State);
        }
        foreach(string need in plan.destination=="hollowdeep"?new[]{"MineralDeposit","MineEngine","MineLever"}:new[]{"DungeonGate","DungeonLever","SecretCache","Shrine","MimicLure","ColdBrazier"})
            if(!seen.kind.Contains(need))seen.absent.Add(need);
        int changed=Enumerable.Range(0,seen.id.Count).Count(i=>seen.was[i]!=seen.now[i]);
        Ok(seen.id.Count>=3 && changed>=seen.id.Count-1,
            $"{plan.destination} seed {plan.seed}: one fixture of each of {seen.id.Count} kinds set to another state ({changed} changed): {string.Join("; ",seen.id.Select((id,i)=>$"{seen.kind[i]} {id} {seen.was[i]}->{seen.now[i]} by {seen.how[i]}"))}; kinds this dungeon does not have: {(seen.absent.Count==0?"none":string.Join(", ",seen.absent))}");
        seen.rooms=ExpeditionSave.Fingerprint(plan);
        Put(world.Rooms[0].position+Vector3.up*.2f,0);
        foreach(var _ in Wait(1))yield return null;
        int saves=SaveVault.Saves;
        SaveVault.Quit();
        PlayerPrefs.Save();
        var book=ExpeditionSave.Read();
        Ok(SaveVault.Saves==saves+1 && book!=null && seen.id.All(id=>book.fixtures.Contains(id)) && Enumerable.Range(0,seen.id.Count).All(i=>book.fixtureState[book.fixtures.IndexOf(seen.id[i])]==seen.now[i]),
            $"closing the game writes them down ({SaveVault.LastResult}): {book?.fixtures.Count} fixture states on record, each of the {seen.id.Count} as it was left");
        File.WriteAllText(Path.Combine(folder,"fixtures.json"),JsonUtility.ToJson(seen,true));
        if(book!=null)File.WriteAllText(Path.Combine(folder,"book.json"),JsonUtility.ToJson(book));
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;
    }
    static IEnumerator<object> FixResumeRun()
    {
        string folder=FixFolder;
        string seenPath=Path.Combine(folder,"fixtures.json");
        if(!File.Exists(seenPath)){Ok(false,"EcologyCheck.FixQuit must be run first (no "+seenPath+")");yield break;}
        var seen=JsonUtility.FromJson<FixSeen>(File.ReadAllText(seenPath));
        Time.captureFramerate=30;
        for(int i=0;i<300 && SceneManager.GetActiveScene().name!=TitleScreen.SceneName;i++)yield return null;
        ExpeditionSave.Clear();CreatureSave.Clear();
        SaveVault.FolderOverride=Path.Combine(folder,"Saves");SaveVault.Enabled=true;
        string selectedWas=DestinationDefinition.Selected?DestinationDefinition.Selected.id:"nothing";
        bool loaded=SaveVault.Load();
        TitleScreen.Continue();
        for(int i=0;i<3600 && (SceneManager.GetActiveScene().name!="DungeonScene" || !KistaWorld.Live || !ExpeditionSave.Settled);i++)yield return null;
        foreach(var _ in FindPlayer(true))yield return null;
        hp.Invulnerable=true;
        var world=KistaWorld.Live;var plan=world?world.plan:null;
        Ok(loaded && plan!=null && ExpeditionSave.Resumes==1 && ExpeditionSave.Refused==0 && plan.destination==seen.destination && plan.seed==seen.seed && plan.expedition==seen.expedition && ExpeditionSave.Fingerprint(plan)==seen.rooms,
            $"Continue opens {seen.destination} again (selected at the title screen: {selectedWas}; the trial asked for seed {SessionState.GetInt("Kista.Seed",0)}): {ExpeditionSave.LastResult}");
        if(plan==null)yield break;
        foreach(var _ in Wait(1))yield return null;
        var all=world.GetComponentsInChildren<Interactable>().Where(t=>t.id!="").ToList();
        int same=0;string line="";
        for(int i=0;i<seen.id.Count;i++)
        {
            var thing=all.FirstOrDefault(t=>t.id==seen.id[i] && t.GetType().Name==seen.kind[i]);
            bool ok=thing && thing.State==seen.now[i];
            string more="";
            if(thing is DungeonGate gate){more=$", open {gate.IsOpen}";ok&=gate.IsOpen==(seen.now[i]==(int)GateState.Open);}
            if(thing is SecretCache cache){bool usable=cache.Usable(p,out _);more=$", gives again {usable}, {cache.loot.Count} things in it";ok&=!usable && cache.loot.Count==0;}
            if(thing is Shrine shrine){bool usable=shrine.Usable(p,out _);more=$", can be knelt at again {usable}";ok&=!usable;}
            if(seen.kind[i]=="MimicLure" && seen.now[i]==2)
            {
                // Killed before the game was closed: the one in its disguise is not built again, and its body lies there, the killer's to carve.
                var body=Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).FirstOrDefault(m=>m.data && m.data.tribe==Tribe.Mimic && m.Life.IsDead);
                var right=body?KillCredit.Of(body.Life):null;
                bool alive=Object.FindObjectsByType<Mimic>(FindObjectsSortMode.None).Any(m=>!m.Slain);
                more=$", a mimic alive there {alive}, its body there {(bool)body}, the player's to carve {(right && right.Eligible)}";
                ok=!alive && body && right && right.Eligible;
            }
            if(thing is MineralDeposit ore){more=$", {ore.Clue}";}
            if(ok)same++;
            line+=$"{seen.kind[i]} {seen.id[i]}: {(thing?thing.State.ToString():"not there")} (left at {seen.now[i]}, built at {seen.was[i]}){more}; ";
        }
        Ok(same==seen.id.Count && seen.id.Count>=3,$"every fixture is as it was left ({same} of {seen.id.Count}; {ExpeditionSave.FixturesSet} set by the resume): {line}");
        // And the rest of them were not disturbed: a second save reads the same states as the first.
        ExpeditionSave.Store();
        var again=ExpeditionSave.Read();
        var first=JsonUtility.FromJson<ExpeditionSave.Book>(File.ReadAllText(Path.Combine(folder,"book.json")));
        int differ=0;string which="";
        if(again!=null && first!=null)for(int i=0;i<first.fixtures.Count;i++)
        {
            int at=again.fixtures.IndexOf(first.fixtures[i]);
            if(at<0 || again.fixtureState[at]!=first.fixtureState[i]){differ++;if(differ<=6)which+=$" {first.fixtures[i]} {first.fixtureState[i]}->{(at<0?"gone":again.fixtureState[at].ToString())}";}
        }
        Ok(again!=null && first!=null && differ==0 && again.fixtures.Count==first.fixtures.Count,$"saved again straight away, all {first?.fixtures.Count} fixture states read as they were saved ({differ} differ:{which})");
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;
    }
}
