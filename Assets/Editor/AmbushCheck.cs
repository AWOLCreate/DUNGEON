using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Sections 44-48: coordinated Scavenger groups, the Golden Bait archway, other tactics, once-per-night danger and
// preparation budgets bound by surviving groups, in the real generated ruins. Batch mode only.
//   Unity -batchmode -executeMethod AmbushCheck.Run        (rules, then the saved two-day seed walkthrough with counterplay)
//   Unity -batchmode -executeMethod AmbushCheck.Seeds      (seed sweep: -ambushSeeds N, default 12; where the Golden Bait lands)
//   Unity -batchmode -executeMethod AmbushCheck.MakeAsset  (writes Assets/Resources/Ambush/AmbushTuning.asset with the defaults)
// Options: -ambushSeed S (the walkthrough seed; default AmbushCheck.DocumentedSeed).
// Prints "AMBUSH PASS/FAIL ..." per check, "AMBUSH DATA ..." for tables, and "AMBUSH results N checks, M failures".
[InitializeOnLoad]
public static partial class AmbushCheck
{
    // The documented Golden Bait seed (section 45): Kista seed whose first night puts the Golden Bait on an archway of the
    // party's day-one route under the walkthrough below. Found by AmbushCheck.Seeds; see the report for the sweep.
    // Seed 8: a two-member Scavenger group whose day-one archway is a hider and a flanker. (Seed 3, the documented seed until the
    // den rules of section 49.1, now has one lone Scavenger.)
    public const int DocumentedSeed=8;
    // The patterns need a group of two or more (a closing jaw, a false retreat): since the den rules (section 49.1) seed 3 has
    // one lone Scavenger, so the pattern suite walks seed 7 (a group of four).
    public const int PatternSeed=7;
    const string Key="AmbushCheck.batch";
    static IEnumerator job;
    static int count,errors,frame=-1;
    static float started;
    static AmbushCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"AMBUSH PASS ":"AMBUSH FAIL ")+label);}
    static void Data(string line)=>Debug.Log("AMBUSH DATA "+line);
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    public static void Run()=>Begin("all");
    public static void Seeds()=>Begin("seeds");
    public static void MakeAsset()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Ambush"))AssetDatabase.CreateFolder("Assets/Resources","Ambush");
        if(!AssetDatabase.LoadAssetAtPath<AmbushTuning>("Assets/Resources/Ambush/AmbushTuning.asset"))
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AmbushTuning>(),"Assets/Resources/Ambush/AmbushTuning.asset");
        AssetDatabase.SaveAssets();
        Debug.Log("AMBUSH results 1 checks, 0 failures (tuning asset written)");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    static int Seed=>int.Parse(Arg("-ambushSeed",DocumentedSeed.ToString()));
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("AmbushCheck runs in batch mode");
        SessionState.SetString(Key,mode);
        SessionState.SetInt("Kista.Seed",mode=="seeds"?1:mode=="resume"?PatternSeed+500:mode=="quit"?int.Parse(Arg("-patternSeed",PatternSeed.ToString())):Seed);
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene(mode=="resume"?"Assets/Scenes/TitleScene.unity":"Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        try
        {
            Time.captureFramerate=30;
            if(started==0)started=Time.realtimeSinceStartup;
            if(Time.realtimeSinceStartup-started>2400)throw new TimeoutException("AmbushCheck ran out of time");
            job??=Suite(mode);
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        AmbushLedger.Clear(true);
        Debug.Log($"AMBUSH results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable Wait(float s){float until=Time.time+s;while(Time.time<until)yield return null;}
    static IEnumerable Frames(int n){for(int i=0;i<n;i++)yield return null;}
    static PlayerAttack p;static Health hp;static CharacterController cc;static StarterAssets.FirstPersonController fpc;
    static void Put(Vector3 feet){bool was=cc.enabled;cc.enabled=false;p.transform.position=feet;cc.enabled=was;Physics.SyncTransforms();}
    static readonly System.Reflection.FieldInfo pitchField=typeof(StarterAssets.FirstPersonController).GetField("_cinemachineTargetPitch",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    // Points the player's view (yaw on the body, pitch on the camera target, and the camera itself).
    static void Look(Vector3 dir)
    {
        var flat=Vector3.ProjectOnPlane(dir,Vector3.up);
        if(flat.sqrMagnitude>.0001f)p.transform.rotation=Quaternion.LookRotation(flat.normalized,Vector3.up);
        float pitch=-Mathf.Atan2(dir.y,Mathf.Max(.001f,flat.magnitude))*Mathf.Rad2Deg;
        pitchField?.SetValue(fpc,pitch);
        if(fpc && fpc.CinemachineCameraTarget)fpc.CinemachineCameraTarget.transform.localRotation=Quaternion.Euler(pitch,0,0);
        if(p.playerCamera)p.playerCamera.transform.rotation=Quaternion.LookRotation(dir.normalized,Vector3.up);
    }
    static Vector3 Floor(Vector3 at)=>TrapAnchors.Support(at+Vector3.up*1.2f,out float y,1.5f,3f)?new Vector3(at.x,y+.05f,at.z):at;
    static Vector3 Flat(Vector3 v){v.y=0;return v;}

    static IEnumerator Suite(string mode)
    {
        if(mode=="resume"){var rr=ResumeRun();while(rr.MoveNext())yield return rr.Current;yield break;}
        for(int i=0;i<1800 && (!(p=Object.FindAnyObjectByType<PlayerAttack>()) || !KistaWorld.Live);i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        p=Object.FindAnyObjectByType<PlayerAttack>();hp=p.GetComponent<Health>();cc=p.GetComponent<CharacterController>();fpc=p.GetComponent<StarterAssets.FirstPersonController>();
        hp.ConfigureState(90000,90000,false);
        AmbushLedger.Clear(true);
        if(mode=="seeds")
        {
            var sweep=SeedSweep(int.Parse(Arg("-ambushSeeds","12")));
            while(sweep.MoveNext())yield return sweep.Current;
            yield break;
        }
        if(mode=="quit"){var qr=QuitRun();while(qr.MoveNext())yield return qr.Current;yield break;}
        if(mode=="patterns"){var ps=PatternSuite(int.Parse(Arg("-patternSeed",PatternSeed.ToString())));while(ps.MoveNext())yield return ps.Current;yield break;}
        Rules();
        var walk=Walkthrough(Seed);
        while(walk.MoveNext())yield return walk.Current;
    }

    // ---- 1. Rules that do not need the ruins -----------------------------------------------------------------------------
    static AmbushCandidate Cand(string group,string kind,string tile,float score,params (string,int)[] parts)
    {
        var c=new AmbushCandidate{group=group,kind=kind,tile=tile,score=score,note=group+":"+kind+":"+tile};
        foreach(var x in parts)c.parts.Add(x);
        return c;
    }
    static void Rules()
    {
        var t=TrapTuning.Live;var a=AmbushTuning.Live;
        Ok(AmbushPlanner.Wire==2 && AmbushPlanner.Hide==2 && AmbushPlanner.Lights==2 && AmbushPlanner.Bait==3 && AmbushPlanner.Barricade==4 && AmbushPlanner.Net==4 && AmbushPlanner.Pit==6 && AmbushPlanner.Alarm==1,
            $"costs: wire {AmbushPlanner.Wire}, hide {AmbushPlanner.Hide}, lights {AmbushPlanner.Lights}, bait {AmbushPlanner.Bait}, barricade {AmbushPlanner.Barricade}, net {AmbushPlanner.Net}, pit {AmbushPlanner.Pit}, alarm on a paid line {AmbushPlanner.Alarm}");
        Ok(Resources.Load<AmbushTuning>("Ambush/AmbushTuning")!=null,"starting values are an Inspector asset (Resources/Ambush/AmbushTuning.asset)");
        // The spec's example: eight points buy a seven-point coordinated ambush and a one-point alarm.
        var means=new AmbushPlanner.Means{members=2,access=true,resources=true,infrastructure=true};
        int eight=AmbushPlanner.Budget(means);
        var bait=Cand("G","goldenbait","R5",9,("bait@R5",3),("hide@R5",2));bait.optional.Add(("flank@R5",2));
        var alarm=Cand("G","alarm","W3",1,("alarm@W3",1));
        var extra=Cand("G","wire","W4",.5f,("wire@W4",2));
        var chosen=AmbushPlanner.Choose(new List<AmbushCandidate>{bait,alarm,extra},new Dictionary<string,int>{{"G",eight}},a.Day(2),9,7);
        Ok(eight==8 && bait.accepted && !bait.simplified && bait.paid==7 && alarm.accepted && alarm.paid==1 && !extra.accepted && extra.reason.StartsWith("over budget"),
            $"8-point example: budget {eight} from {means}; {bait}; {alarm}; {extra}");
        // Components paid once: an alarm on tonight's line costs only the alarm.
        var w1=Cand("G","wire","W3",3,("wire@W3",2));var al=Cand("G","alarm","W3",2,("wire@W3",2),("alarm@W3",1));
        AmbushPlanner.Choose(new List<AmbushCandidate>{w1,al},new Dictionary<string,int>{{"G",8}},a.Day(2),9,7);
        Ok(w1.accepted && w1.paid==2 && al.accepted && al.paid==1,$"component costs included once: {w1}; {al}");
        // Budget by survivors; an eliminated group prepares nothing.
        int one=AmbushPlanner.Budget(new AmbushPlanner.Means{members=1}),three=AmbushPlanner.Budget(new AmbushPlanner.Means{members=3,access=true}),none=AmbushPlanner.Budget(new AmbushPlanner.Means{members=0,access=true,resources=true,infrastructure=true});
        int carried=AmbushPlanner.Budget(new AmbushPlanner.Means{members=2,access=true,carriedOut=true});
        var dead=Cand("X","wire","W1",5,("wire@W1",2));
        AmbushPlanner.Choose(new List<AmbushCandidate>{dead},new Dictionary<string,int>{{"X",none}},a.Day(3),9,7);
        Ok(one==3 && three==8 && none==0 && carried<AmbushPlanner.Budget(new AmbushPlanner.Means{members=2,access=true}) && !dead.accepted,
            $"budget from numbers, access and time: 1 survivor {one}, 3 survivors {three}, after a midnight carry-out {carried}; eliminated {none}: {dead}");
        // Simplify before rejecting: optional roles and parts are dropped when the budget is short.
        var small=Cand("S","goldenbait","R2",5,("bait@R2",3),("hide@R2",2));small.optional.Add(("flank@R2",2));
        AmbushPlanner.Choose(new List<AmbushCandidate>{small},new Dictionary<string,int>{{"S",6}},a.Day(2),9,7);
        Ok(small.accepted && small.simplified && small.paid==5,$"a short budget simplifies the ambush (flanker dropped): {small}");
        // Local danger, total changes, other groups' tiles.
        var d1=Cand("G","goldenbait","R7",5,("bait@R7",3),("hide@R7",2));var d2=Cand("G","barricade","R7",4,("barricade@R7",4));
        var o1=Cand("H","wire","W9",3,("wire@W9",2));
        var cap0=Cand("G","wire","W2",2,("wire@W2",2));var cap1=Cand("G","wire","W1",1,("wire@W1",2));
        AmbushPlanner.Choose(new List<AmbushCandidate>{d1,d2,o1,cap0,cap1},new Dictionary<string,int>{{"G",12},{"H",8}},a.Day(4),2,7,null,new Dictionary<string,string>{{"W9","G"}});
        Ok(d1.accepted && !d2.accepted && d2.reason.StartsWith("local danger") && !o1.accepted && o1.reason.StartsWith("tile reserved") && cap0.accepted && !cap1.accepted && cap1.reason.StartsWith("night change cap"),
            $"local danger cap, change cap and reserved tiles: {d2.reason}; {o1.reason}; {cap1.reason}");
        // The day table (section 47).
        var r2=a.Day(2);var r3=a.Day(3);var r4=a.Day(4);var r5=a.Day(5);var r9=a.Day(9);
        Ok(AmbushPlanner.Allowed("darkcorridor",r2,0,0)!="" && AmbushPlanner.Allowed("barricade",r2,0,0)!="" && AmbushPlanner.Allowed("pit",r2,0,0)!="" && AmbushPlanner.Allowed("goldenbait",r2,0,0)=="" && AmbushPlanner.Allowed("wire",r2,0,0)=="" && AmbushPlanner.Allowed("wire",r2,0,1)!="" &&
           AmbushPlanner.Allowed("barricade",r3,0,0)=="" && AmbushPlanner.Allowed("darkcorridor",r3,0,0)=="" && AmbushPlanner.Allowed("pit",r3,0,0)!="" && r3.tracking &&
           AmbushPlanner.Allowed("pit",r4,0,0)=="" && r4.fallback && r9==r5 && r5.changes<=a.maxChangesPerNight,
            $"day table: {r2.label} / {r3.label} / {r4.label} / {r5.label} (day 9 uses day 5's capped rule)");
        // Roles: reserved, never shared; missing roles simplify or abandon; a wounded member never takes a forward role.
        var g=new ScavGroup{id="G-test",tribe=Tribe.Scavenger};
        var den=new GameObject("Rule den").AddComponent<HuntSpawner>();
        g.members.Add(new ScavMember{id="m1",den=den});
        bool full=g.Reserve("p1",Vector3.zero,new[]{ScavRole.Hider,ScavRole.Flanker},null,out var why1,out _);
        bool part=g.Reserve("p1",Vector3.zero,new[]{ScavRole.Hider},null,out _,out var got);
        bool twice=g.Reserve("p2",Vector3.zero,new[]{ScavRole.Hider},null,out var why2,out _);
        Ok(!full && why1.Contains("Flanker") && part && got.Count==1 && got[0].role==ScavRole.Hider && !twice,$"roles: one member cannot fill hider and flanker ({why1}); it takes the hider alone; a reserved member is not offered twice ({why2})");
        Object.Destroy(den.gameObject);
        Ok(!ScavengerGroups.Thinks(Tribe.Hound) && !ScavengerGroups.Thinks(Tribe.Brute) && ScavengerGroups.Thinks(Tribe.Scavenger),"only intelligent tribes plan as groups; Hounds and Brutes keep their simple triggers");
        // Night ids and the ledger survive a reload.
        AmbushLedger.Clear(true);AmbushLedger.Begin("exp-test");
        AmbushLedger.Record(new AmbushLedger.Night{id=AmbushLedger.NightId("exp-test",2),day=2});
        string json=AmbushLedger.Capture();AmbushLedger.Clear();bool lost=!AmbushLedger.Applied("exp-test:2");
        AmbushLedger.Begin("exp-test");   // reloads from the store
        Ok(lost && AmbushLedger.Applied("exp-test:2") && AmbushLedger.NightId("exp-test",2)=="exp-test:2" && AmbushLedger.Restore(json),"a stable night id \"<expedition>:<day>\" is kept in the store and found again after a reload");
        AmbushLedger.Clear(true);
    }

    // ---- 2. The saved two-day seed --------------------------------------------------------------------------------------
    static KistaWorld W=>KistaWorld.Live;
    static IEnumerator Load(int seed)
    {
        SessionState.SetInt("Kista.Seed",seed);
        if(p && cc && W)Put(Caravan());   // nobody stands in the ruins while they are rebuilt and surveyed
        DungeonGenerationDirector.RegenerateDungeon();
        for(int i=0;i<600;i++)
        {
            yield return null;
            if(W && W.plan.seed==seed && AmbushDirector.Live && AmbushDirector.Live.Summary.Any(l=>l.StartsWith($"AMBUSH groups seed {seed} day 1")) && ScavengerGroups.All.Count>=0 && i>20)break;
        }
        p=Object.FindAnyObjectByType<PlayerAttack>();hp=p.GetComponent<Health>();cc=p.GetComponent<CharacterController>();fpc=p.GetComponent<StarterAssets.FirstPersonController>();
        hp.ConfigureState(90000,90000,false);
    }
    static Vector3 Caravan()
    {
        var zone=Object.FindAnyObjectByType<CaravanZone>();
        var at=zone?(zone.GetComponent<Collider>()?zone.GetComponent<Collider>().bounds.center:zone.transform.position):W.Rooms[0].position-W.Rooms[0].forward*30;
        return Floor(at);
    }
    // Day one: the party walks the first rooms (the Scavengers' dens wake and see them), then returns to the caravan.
    static List<int> route=new();
    static string madeSafe="";
    static IEnumerator DayOne(int rooms,int vary=0)
    {
        var plan=W.plan;var g=ScavengerGroups.Graph(plan);
        // The same day one every time (the documented seed replays exactly): a fresh run day and danger, the first live
        // tripwire made safe by hand, then the walk.
        var run=RunManager.Instance;run.currentDay=1;run.expeditionDangerLevel=0;
        var safe=TrapDirector.Live.Placed.OfType<Tripwire>().Where(t=>t && t.Live).OrderBy(t=>t.id).FirstOrDefault();
        madeSafe="";if(safe){safe.Worked(safe.Slack,p);madeSafe=safe.id;}
        route=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>!plan.rooms[i].azure).OrderBy(i=>ScavengerGroups.Hops(g,0,i)).ThenBy(i=>i).Take(rooms).ToList();
        // The sweep varies the party's day per seed: a seeded pick of rooms within a few passages of the entrance, walked nearest first.
        if(vary>0){var rng=new System.Random(vary*7919);var near=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>!plan.rooms[i].azure && ScavengerGroups.Hops(g,0,i)>=0 && ScavengerGroups.Hops(g,0,i)<=4).OrderBy(_=>rng.Next()).Take(rooms).ToList();if(near.Count>0)route=near.OrderBy(i=>ScavengerGroups.Hops(g,0,i)).ToList();}
        foreach(int i in route)
        {
            var room=W.Rooms[i];
            Put(Floor(room.position+room.forward*-3.5f));Look(room.forward);
            foreach(var _ in Wait(1.6f))yield return null;
        }
        Put(Caravan());
        foreach(var _ in Wait(3))yield return null;
    }
    static IEnumerator Overnight()
    {
        var run=RunManager.Instance;
        if(run.currentDay>=run.maxDays)run.currentDay=run.maxDays-1;   // fixture guard for a replay of the same campaign
        int before=AmbushDirector.Live.NightsApplied;
        bool ok=run.StayOvernightAtCaravan();
        for(float t0=Time.time;Time.time-t0<25 && AmbushDirector.Live.NightsApplied==before;)yield return null;
        foreach(var _ in Frames(5))yield return null;
        var errands=Errands();while(errands.MoveNext())yield return errands.Current;
        if(!ok)Ok(false,"the caravan's overnight choice was refused");
    }
    static GoldenBait FindBait()=>GoldenBait.All.FirstOrDefault(x=>x && !x.id.StartsWith("fixture"));
    // The night's errands on foot (wire placers, repairers, movers, hiders walking to posts) finish before the day starts.
    static IEnumerator Errands(float most=75)
    {
        float until=Time.time+most;int seen=0,quiet=0;
        while(Time.time<until)
        {
            var open=Object.FindObjectsByType<AmbushErrand>(FindObjectsInactive.Exclude);
            // Quiet for a few frames: a member that finished one job may set off on the next (following its group).
            if(open.Length==0){if(++quiet>=4)break;yield return null;continue;}
            quiet=0;
            seen=Mathf.Max(seen,open.Length);
            yield return null;
        }
        foreach(var _ in Frames(3))yield return null;   // the barricades go up once the errands are walked
        if(seen>0)Data($"night errands: up to {seen} at once; {Object.FindObjectsByType<AmbushErrand>(FindObjectsInactive.Exclude).Length} still out after waiting; {string.Join(" | ",AmbushDirector.Live.Summary.Where(l=>l.Contains(" walked ") || l.Contains("gave up") || l.Contains("broke off")).TakeLast(8))}");
    }

    static IEnumerator Walkthrough(int seed)
    {
        var load=Load(seed);while(load.MoveNext())yield return load.Current;
        var w=W;
        Data($"walkthrough seed {seed}, expedition {w.plan.expedition}, rooms {w.Rooms.Length}, groups: {string.Join("; ",ScavengerGroups.All)}");
        var groups=ScavengerGroups.All.ToList();
        Ok(groups.Count>0 && groups.All(x=>x.Survivors>0 && x.territory.Count>0),$"Scavenger dens form groups with members and territory ({string.Join("; ",groups)})");
        var dens=w.GetComponentsInChildren<HuntSpawner>(true).Where(d=>d.monster).ToList();
        Ok(dens.Where(d=>!ScavengerGroups.Thinks(d.monster.tribe)).All(d=>!groups.Any(x=>x.members.Any(m=>m.den==d))),$"{dens.Count(d=>!ScavengerGroups.Thinks(d.monster.tribe))} dens of simpler creatures are in no group");
        // Mind reading through walls: two members, a wall between them, within range.
        MindReading(w);
        // A tripwire made safe by the player before the night (it must stay safe).
        // (day one, below, also makes the first live tripwire safe: it must stay safe over the night)

        string safeId="";
        var day1=DayOne(6);while(day1.MoveNext())yield return day1.Current;
        if(safeId=="")safeId=madeSafe;
        // What the survivors saw on day one (their own knowledge, never the player's route).
        foreach(var x in ScavengerGroups.All)Data($"day 1 knowledge {x.id}: {string.Join(", ",x.Known.GroupBy(f=>f.kind).Select(k=>k.Key+" "+k.Count()))}");
        Ok(ScavengerGroups.All.Any(x=>x.Known.Any(f=>f.kind=="seen")),"members that saw the party on day one know where (sampled from their own sight)");
        var lootBefore=new HashSet<int>(w.GetComponentsInChildren<LootItem>(true).Where(l=>!l.Claimed).Select(l=>l.GetInstanceID()));
        int lootCount=lootBefore.Count;
        var run=RunManager.Instance;int day0=run.currentDay,danger0=run.ExpeditionDangerLevel,quota0=run.quotaTarget;
        int boss0=w.plan.boss;bool fallen0=w.plan.defeated;int azure0=w.AzureSources;
        hp.ConfigureState(90000,60000,false);
        int hpNight=hp.CurrentHealth;
        var thinkersBefore=ScavengerGroups.All.SelectMany(x=>x.members).Where(m=>m.Alive).Select(m=>m.id).ToList();
        var deadBefore=w.GetComponentsInChildren<MonsterBrain>(true).Where(b=>b.Life.IsDead).Select(b=>b.GetInstanceID()).ToList();

        // -- The night --------------------------------------------------------------------------------------------------
        var night=Overnight();while(night.MoveNext())yield return night.Current;
        string nightId=AmbushLedger.NightId(w.plan.expedition,w.plan.day);
        var rec=AmbushLedger.Get(nightId);
        Ok(rec!=null && w.plan.day==2 && run.currentDay==day0+1 && run.ExpeditionDangerLevel==danger0+1,$"the overnight choice spends one day and one danger step and applies night {nightId} once (run day {day0}->{run.currentDay}, danger {danger0}->{run.ExpeditionDangerLevel})");
        if(rec==null)yield break;
        Data("night before: "+rec.before);Data("night after:  "+rec.after);
        foreach(var l in rec.lines)Data(l);
        Ok(rec.before.day==1 && rec.after.day==2 && rec.after.rooms>rec.before.rooms && rec.after.ways>rec.before.ways,$"before/after recorded: rooms {rec.before.rooms}->{rec.after.rooms}, passages {rec.before.ways}->{rec.after.ways}, budget {rec.before.budget}, spent {rec.spent}");
        Ok(hp.CurrentHealth>hpNight && run.quotaTarget==quota0,$"the caravan's recovery still applies ({hpNight}->{hp.CurrentHealth} health) and the quota is untouched ({quota0})");
        Ok((boss0<0 || w.plan.boss==boss0) && w.plan.defeated==fallen0 && w.AzureSources>=azure0,$"a boss already placed stays ({boss0}->{w.plan.boss}), a fallen one stays fallen ({fallen0}), blue torches kept ({azure0}->{w.AzureSources})");
        var profile=Resources.LoadAll<GenerationProfile>("").FirstOrDefault();
        Ok(profile && Enumerable.Range(2,3).All(b=>profile.Chance(b+1)>=profile.Chance(b)),$"optional boss chance does not fall with depth ({(profile?string.Join(",",Enumerable.Range(2,4).Select(b=>profile.Chance(b).ToString("F2"))):"no profile")})");
        var stillDead=w.GetComponentsInChildren<MonsterBrain>(true).Where(b=>b.Life.IsDead).Select(b=>b.GetInstanceID()).ToList();
        Ok(deadBefore.All(stillDead.Contains),$"casualties stay dead ({deadBefore.Count})");
        Ok(safeId=="" || TrapMechanism.All.First(t=>t && t.id==safeId).State==TrapState.Disabled,$"a tripwire the player made safe stays safe over the night ({safeId})");
        var newLoot=w.GetComponentsInChildren<LootItem>(true).Where(l=>!l.Claimed && !lootBefore.Contains(l.GetInstanceID())).ToList();
        Ok(newLoot.All(l=>!l.name.Contains("[bait]")),$"the night creates no bait from nothing ({newLoot.Count} new items in new tiles: {string.Join(", ",newLoot.Take(4).Select(l=>l.name))})");
        var thinkersAfter=ScavengerGroups.All.SelectMany(x=>x.members).Where(m=>m.Alive).Select(m=>m.id).ToList();
        Ok(thinkersBefore.All(thinkersAfter.Contains),$"every surviving thinker is still there and none came back from the dead ({thinkersBefore.Count} before, {thinkersAfter.Count} after)");
        Ok(rec.lines.Any(l=>l.Contains("REJECT")) && rec.lines.All(l=>!l.Contains("REJECT") || l.Contains(": ")),$"the debug summary lists accepted and rejected candidates with reasons ({rec.accepted} accepted, {rec.rejected} rejected)");
        Ok(rec.lines.Any(l=>l.Contains("newpit") && l.Contains("no existing cavity")) || !rec.lines.Any(l=>l.Contains("newpit")),"a new pit is never dug on an arbitrary floor overnight");
        Ok(AmbushLedger.Encounters.Where(e=>e.kind=="Wire").All(e=>TrapMechanism.All.Any(t=>t && t.tile==e.tile && t.owner=="Scavenger")),$"overnight tripwires are real tripwires owned by the group's tribe ({AmbushLedger.Encounters.Count(e=>e.kind=="Wire")})");
        var bells=Object.FindObjectsByType<AlarmBell>(FindObjectsInactive.Exclude);
        Ok(rec.lines.Any(l=>l.Contains("ACCEPT") && l.Contains(" alarm ")) && bells.Length>0 && bells.All(b=>b.wire),$"an alternate pattern beside the bait: an alarm bell hung on a tripwire ({string.Join(", ",bells.Select(b=>b.wire?b.wire.id:"?"))})");

        // -- Reload: the night is never applied twice ---------------------------------------------------------------------
        int baitsBefore=GoldenBait.All.Count(x=>x),trapsBefore=TrapMechanism.All.Count(t=>t),lootNow=w.GetComponentsInChildren<LootItem>(true).Count(l=>!l.Claimed);
        AmbushLedger.Store();
        var saved=SaveVault.Stores().Any(s=>s.key==AmbushLedger.StorageKey);
        AmbushLedger.Clear();
        AmbushLedger.Begin(w.plan.expedition);
        string again=AmbushDirector.Live.ApplyNight(w,w.plan.day,false);
        bool popAgain=PopulationLedger.Night(w);
        Ok(!popAgain && PopulationLedger.Applied(nightId) && AmbushLedger.PopulationNights.Contains(nightId),$"the single overnight authority (PopulationLedger) refuses the same night again; its id {nightId} is in the saved ambush book");
        foreach(var _ in Frames(5))yield return null;
        Ok(saved && again=="already applied" && GoldenBait.All.Count(x=>x)==baitsBefore && TrapMechanism.All.Count(t=>t)==trapsBefore && w.GetComponentsInChildren<LootItem>(true).Count(l=>!l.Claimed)==lootNow && AmbushLedger.Nights.Count(n=>n.id==nightId)==1,
            $"after a reload of the book (saved with the other stores: {saved}) the same night is refused ({again}): no new bait, traps or loot");

        // -- The Golden Bait by walking into it ----------------------------------------------------------------------------
        var gb=FindBait();
        Ok(gb,$"ordinary generation put a Golden Bait archway on seed {seed} night 1{(gb?" at "+gb.tile+" ("+gb.id+")":"")}");
        if(!gb){foreach(var l in rec.lines.Where(l=>l.Contains("goldenbait")))Data(l);yield break;}
        var site=gb.Site;
        Data($"golden bait {gb.id}: door {site.door:F1} inward {site.inward:F1} bait '{gb.BaitName}' from {site.lootFrom}, hiders {gb.hiders.Count}, flankers {gb.flankers.Count}, landings {site.landings.Count}");
        Ok(gb.Bait && lootBefore.Contains(gb.Bait.GetInstanceID()) && Flat(gb.Bait.transform.position-gb.BaitSpot).magnitude<.5f && gb.Bait.transform.Find("Glint"),$"the bait is a genuine spoil that existed before the night ('{gb.BaitName}', from {site.lootFrom}), moved just beyond the opening with a glint");
        var hider=gb.hiders.First();
        foreach(var _ in Wait(.5f))yield return null;
        Ok(hider.Now==AmbushPerch.Phase.Waiting && !hider.Brain.enabled && Mathf.Abs(hider.Perch.y-(site.door.y+5.25f))<.05f && hider.transform.position.y>site.door.y+4.2f && hider.Foot.y<site.door.y+5.25f && TrapAnchors.Sight(Floor(site.door-site.inward*3)+Vector3.up*1.6f,hider.Foot),$"the hider sits on the beam over the arch (hips {hider.transform.position.y-site.door.y:F2} m up, beam top 5.25), brain paused, a foot hanging past the edge, seen from the passage below ({Vector3.Dot(hider.Foot-site.door,site.inward):F2} m in, {hider.Foot.y-site.door.y:F2} m up)");
        Ok(PopulationLedger.ReservedBy(hider.Brain)==gb.id && PopulationLedger.Of(hider.Brain)!=null && !PopulationLedger.Reserve(hider.Brain,"another squad"),$"the hider is reserved for this ambush in the population ledger ({PopulationLedger.ReservedBy(hider.Brain)}); another squad cannot take it");
        var signs=gb.GetComponentsInChildren<Transform>().Where(x=>x.name.StartsWith("Sign")).GroupBy(x=>x.name).ToDictionary(k=>k.Key,k=>k.Count());
        Ok(signs.ContainsKey("Sign beam") && signs.ContainsKey("Sign hide screen") && signs.ContainsKey("Sign rope") && signs.ContainsKey("Sign scrape") && signs.ContainsKey("Sign track") && signs.ContainsKey("Sign fibre") && gb.Dust,$"clues and fresh evidence: {string.Join(", ",signs.Select(k=>k.Key+" x"+k.Value))}, falling dust");
        var passage=Floor(site.door-site.inward*4.5f);
        bool concealed=!TrapAnchors.Sight(passage+Vector3.up*1.6f,hider.Head),plain=TrapAnchors.Sight(Floor(site.door+site.inward*8)+Vector3.up*1.6f,hider.Head);
        Ok(concealed && plain,$"concealed from the approach through the passage ({concealed}), in plain view from the room side ({plain})");
        var shots=Captures(gb,hider);while(shots.MoveNext())yield return shots.Current;
        // Walk in, looking ahead, to the glint.
        var walk=WalkIn(gb,hider,false);while(walk.MoveNext())yield return walk.Current;
        Ok(gb.Drops>=1 && hider.Now==AmbushPerch.Phase.Released,$"walking in to the bait springs the ambush ({gb.Now}, {gb.log.LastOrDefault(l=>l.Contains("drops on"))})");
        Ok(tellSeconds>=AmbushTuning.Live.releaseTell-.05f && Mathf.Abs(hider.FallSeconds-Mathf.Sqrt(2*hider.FellFrom/Physics.gravity.magnitude))<.02f && hider.FellFrom>4,
            $"readable release ({tellSeconds:F2} s tell), then a gravity fall of {hider.FellFrom:F2} m in {hider.FallSeconds:F2} s");
        Ok(landGap>=AmbushTuning.Live.landMin-.05f && TrapAnchors.Support(hider.Landing+Vector3.up*.5f,out _,1,1),$"it lands on supported floor {landGap:F2} m from the player, never on top of them");
        Ok(hpAtRelease==hpBeforeDrop && firstHitAfter<0 || firstHitAfter>=AmbushTuning.Live.landRecover && hitFromActive,
            $"the landing deals nothing; the first blow (if any) comes {firstHitAfter:F2} s after landing from an ordinary wind-up (active {hitFromActive})");
        Ok(releasedAlert && hider.Brain.Target==hp && (closest<releasedFrom-.1f || firstHitAfter>=0),$"released, the hider goes for the player through the creature's Alert (target {(hider.Brain.Target?hider.Brain.Target.name:"none")}; {releasedFrom:F1} m at release, closest {closest:F1} m, first blow {firstHitAfter:F2} s after landing; state {hider.Brain.State}, homed {hider.Homed} ({hider.HomeWhy}), {(hider.transform.position-hider.Brain.Origin).magnitude:F1} m from its home, leash {hider.Brain.Leash:F0})");
        // Take the genuine bait, finish the fight, leave and come back: nothing respawns.
        var bag=p.GetComponent<Inventory>();
        string baitName=gb.BaitName;var baitObj=gb.Bait;
        bool took=bag && baitObj && bag.Collect(baitObj);
        foreach(var _ in Frames(3))yield return null;
        foreach(var h in gb.hiders)if(h && !h.Brain.Life.IsDead)h.Brain.Life.TakeDamage(h.Brain.Life.CurrentHealth);
        foreach(var f in gb.flankers)if(f && f.Brain && !f.Brain.Life.IsDead)f.Brain.Life.TakeDamage(f.Brain.Life.CurrentHealth);
        foreach(var _ in Wait(1))yield return null;
        int scavBefore=w.GetComponentsInChildren<MonsterBrain>(true).Count(b=>b.data && b.data.tribe==Tribe.Scavenger && !b.Life.IsDead);
        var encounter=AmbushLedger.Find(gb.id);
        Put(Caravan());foreach(var _ in Wait(4))yield return null;
        Put(Floor(site.door+site.inward*3));foreach(var _ in Wait(3))yield return null;
        int scavAfter=w.GetComponentsInChildren<MonsterBrain>(true).Count(b=>b.data && b.data.tribe==Tribe.Scavenger && !b.Life.IsDead);
        Ok(took && encounter!=null && encounter.baitTaken && w.GetComponentsInChildren<LootItem>(true).Count(l=>l.name==baitName)==0 && GoldenBait.All.Count(x=>x && !x.id.StartsWith("fixture"))==1 && scavAfter<=scavBefore,
            $"the bait was collected for real ({took}, ledger: taken by {encounter?.baitBy}, state {encounter?.state}); after leaving and re-entering, no bait and no ambushers respawn (Scavengers {scavBefore}->{scavAfter})");

        // -- Replay from the saved seed and look up early -----------------------------------------------------------------
        string tileA=gb.tile;
        load=Load(seed);while(load.MoveNext())yield return load.Current;
        RunManager.Instance.currentDay=day0;
        day1=DayOne(6);while(day1.MoveNext())yield return day1.Current;
        night=Overnight();while(night.MoveNext())yield return night.Current;
        var gb2=FindBait();
        Ok(gb2 && gb2.tile==tileA,$"replaying seed {seed} reproduces the archway ({tileA} then {(gb2?gb2.tile:"none")})");
        if(gb2)
        {
            var h2=gb2.hiders.First();
            foreach(var _ in Wait(.5f))yield return null;
            var look=WalkIn(gb2,h2,true);while(look.MoveNext())yield return look.Current;
            Ok(gb2.Now==GoldenBait.Phase.Exposed && gb2.Drops==0 && gb2.ExposedHow=="looked up at it" && (h2.Now==AmbushPerch.Phase.Climbing || h2.Now==AmbushPerch.Phase.Released) && gb2.Group.discovered,
                $"looking up early exposes the setup ({gb2.ExposedHow}); stared at, the hider climbs down instead of dropping ({h2.Now}); the group knows it is discovered");
            // Disrupt: the hider is cut down on its way down; the bait is still real and can be won.
            h2.Brain.Life.TakeDamage(h2.Brain.Life.CurrentHealth);
            foreach(var _ in Wait(2.5f))yield return null;
            var bait2=gb2.Bait;bool took2=bait2 && p.GetComponent<Inventory>().Collect(bait2);
            foreach(var _ in Frames(3))yield return null;
            var e2=AmbushLedger.Find(gb2.id);
            Ok(took2 && e2.baitTaken && e2.fallen.Count>=1 && (e2.state=="Defeated" || e2.state=="Spent" || e2.state=="Exposed"),$"spotting it wins the bait: hider down, bait collected, outcome kept ({e2.state}: {e2.outcome})");
            // -- Night 2 (day 3): the group reacts to its bait being seen through; overnight tripwires (section 46) -------------
            Put(Caravan());foreach(var _ in Wait(1))yield return null;
            var survivors2=gb2.Group.Survivors;
            var night2=Overnight();while(night2.MoveNext())yield return night2.Current;
            var rec2=AmbushLedger.Nights.LastOrDefault();
            if(rec2!=null){Data("night 2 before: "+rec2.before);Data("night 2 after:  "+rec2.after);foreach(var l in rec2.lines)Data(l);}
            var cands2=AmbushDirector.Live.LastNight;
            var wires2=cands2.Where(c=>c.accepted && c.kind=="wire").ToList();
            var demoted=cands2.Where(c=>c.kind=="goldenbait" && c.evidence.Contains("seen through")).ToList();
            var lines2=TrapMechanism.All.OfType<Tripwire>().Where(t=>t && t.owner=="Scavenger" && wires2.Any(c=>c.tile==t.tile)).ToList();
            Ok(rec2!=null && rec2.day==3 && demoted.Count>0 && demoted.All(c=>!c.accepted || c.score<3),$"night 2 ({rec2?.id}, {survivors2} survivor(s)): the discovered group trusts the bait less ({demoted.Count} bait candidates marked \"seen through\", top score {(demoted.Count>0?demoted.Max(c=>c.score):0):F1})");
            Ok(lines2.Count==wires2.Count && lines2.All(t=>t.Live),$"night 2: any new line is a real armed tripwire owned by the Scavengers ({wires2.Count} chosen; the forced run below shows night 1 lines) as real armed lines owned by the Scavengers ({string.Join(", ",lines2.Select(t=>t.id+" on "+t.tile))}), with fresh tracks and fibres");
            // What night 2 chose on its own (no tuning): the natural picks among the alternate patterns.
            var natural=cands2.Where(c=>c.accepted).Select(c=>c.kind).Distinct().ToList();
            Data($"night 2 natural choices: {string.Join(", ",cands2.Where(c=>c.accepted).Select(c=>c.kind+"@"+c.tile))}");
            var alternates=cands2.Where(c=>c.accepted && (c.kind=="barricade" || c.kind=="darkcorridor" || c.kind=="relocate" || c.kind=="repair" || c.kind=="net")).ToList();
            var built=alternates.Select(c=>AmbushLedger.Encounters.LastOrDefault(e=>e.id==c.note || e.id.StartsWith(c.note))).Where(e=>e!=null).ToList();
            Ok(alternates.Count>0 && built.Count==alternates.Count,
                $"chosen naturally on night 2 (default tuning): {string.Join("; ",alternates)} -> {string.Join("; ",built.Select(e=>e.kind+" "+e.state+" "+e.outcome))}");
            var walked2=wires2.Select(c=>AmbushLedger.Find(c.note)).Where(e=>e!=null).ToList();
            Ok(walked2.Count==wires2.Count && walked2.All(e=>e.state=="Armed" && e.outcome.Contains("after walking")),
                $"section 44: each new line was strung by a wire placer who walked to it ({string.Join("; ",walked2.Select(e=>e.id+": "+e.outcome))})");
            var counter=Counterplay(gb2.Site);while(counter.MoveNext())yield return counter.Current;
            var bellRing=Bell();while(bellRing.MoveNext())yield return bellRing.Current;
            var errandsOnFoot=ErrandFixtures(W);while(errandsOnFoot.MoveNext())yield return errandsOnFoot.Current;
        }
        // -- A cleared group prepares nothing -------------------------------------------------------------------------------
        load=Load(seed);while(load.MoveNext())yield return load.Current;
        RunManager.Instance.currentDay=day0;
        day1=DayOne(6);while(day1.MoveNext())yield return day1.Current;
        foreach(var b in W.GetComponentsInChildren<MonsterBrain>(true).Where(b=>b.data && ScavengerGroups.Thinks(b.data.tribe)))b.Life.TakeDamage(b.Life.CurrentHealth);
        foreach(var den in W.GetComponentsInChildren<HuntSpawner>(true).Where(d=>d.monster && ScavengerGroups.Thinks(d.monster.tribe)))den.count=den.GetComponentsInChildren<MonsterBrain>(true).Length;
        foreach(var _ in Wait(1))yield return null;
        int bodies=W.GetComponentsInChildren<MonsterBrain>(true).Count(b=>b.data && ScavengerGroups.Thinks(b.data.tribe));
        night=Overnight();while(night.MoveNext())yield return night.Current;
        var r3=AmbushLedger.Nights.LastOrDefault();
        var gone=ScavengerGroups.All.Where(x=>x.Eliminated).Select(x=>x.id).ToList();
        int bodiesAfter=W.GetComponentsInChildren<MonsterBrain>(true).Count(b=>b.data && ScavengerGroups.Thinks(b.data.tribe) && !b.name.Contains("Night"));
        Ok(r3!=null && gone.Count>0 && r3.accepted==0 && !GoldenBait.All.Any(x=>x && !x.id.StartsWith("fixture")) && bodiesAfter==bodies,
            $"cleared groups ({string.Join(",",gone)}) prepare nothing overnight ({r3?.accepted} accepted) and no thinker reappears ({bodies}->{bodiesAfter}): clearing a region keeps its value");
        // -- Tactics forced by tuning, an absent boss, days 4 and 5 ----------------------------------------------------------
        var forced=Forced(seed);while(forced.MoveNext())yield return forced.Current;
    }
    // Walks from the passage to the bait spot at walking pace. lookUp: once the hider is in clear sight, look at it.
    static float tellSeconds,landGap,firstHitAfter,releasedFrom,closest;static int hpAtRelease,hpBeforeDrop;static bool hitFromActive,releasedAlert;
    static IEnumerator WalkIn(GoldenBait gb,AmbushPerch h,bool lookUp)
    {
        var site=gb.Site;
        var start=Floor(site.door-site.inward*5);
        Put(start);Look(site.inward);
        tellSeconds=landGap=0;firstHitAfter=-1;hitFromActive=false;releasedAlert=false;releasedFrom=closest=99;hpBeforeDrop=hp.CurrentHealth;hpAtRelease=-1;
        float tellAt=-1,fallAt=-1,landAt=-1;bool sawPrepare=false;
        // Only the hider's own blows count here (a woken flanker now closes in through Alert and may strike too).
        float hiderHitAt=-1;System.Action<CombatImpact> onHit=i=>{if(hiderHitAt<0 && i.source && i.source.GetComponentInParent<MonsterBrain>()==h.Brain)hiderHitAt=Time.time;};
        hp.Impact+=onHit;
        for(int f=0;f<30*14;f++)
        {
            var to=Flat(gb.BaitSpot-p.transform.position);
            var eye=p.playerCamera?p.playerCamera.transform.position:p.transform.position+Vector3.up*1.6f;
            if(lookUp && h.Hidden && TrapAnchors.Sight(eye,h.Foot) && (h.Foot-eye).magnitude<8)Look(h.Foot-eye);
            else if(lookUp && h.Hidden && TrapAnchors.Sight(eye,h.Head))Look(h.Head-eye);else Look(to.sqrMagnitude>.01f?to:site.inward);
            if(to.magnitude>.6f && h.Waiting)cc.Move(to.normalized*3f*Time.deltaTime+Vector3.down*.05f);
            if(h.Now==AmbushPerch.Phase.Telling && tellAt<0){tellAt=Time.time;hpBeforeDrop=hp.CurrentHealth;}
            if(h.Now==AmbushPerch.Phase.Falling && fallAt<0){fallAt=Time.time;tellSeconds=fallAt-tellAt;}
            if(h.Now==AmbushPerch.Phase.Landed && landAt<0){landAt=Time.time;landGap=Flat(h.transform.position-p.transform.position).magnitude;}
            if(h.Now==AmbushPerch.Phase.Released && hpAtRelease<0){hpAtRelease=hp.CurrentHealth;releasedAlert=h.Alerted && h.Brain.Target==hp;releasedFrom=Flat(h.transform.position-p.transform.position).magnitude;}
            if(hpAtRelease>=0)closest=Mathf.Min(closest,Flat(h.transform.position-p.transform.position).magnitude);
            if(hpAtRelease>=0)
            {
                if(h.Brain.State==HuntState.Prepare)sawPrepare=true;
                if(hiderHitAt>=0 && firstHitAfter<0){firstHitAfter=hiderHitAt-landAt;hitFromActive=sawPrepare;}
                if(Time.time-landAt>5)break;
            }
            if(lookUp && gb.Now==GoldenBait.Phase.Exposed && (h.Now==AmbushPerch.Phase.Released || h.Now==AmbushPerch.Phase.Climbing) && f>30)break;
            if(!h || h.Brain.Life.IsDead)break;
            if(f%15==0)Data($"walk {gb.id} f{f}: player {Vector3.Dot(p.transform.position-site.door,site.inward):F1} in, {Flat(p.transform.position-gb.BaitSpot).magnitude:F1} from bait; hider {h.Now} {h.transform.position.y-site.door.y:F2} up; foot {Vector3.Dot(h.Foot-site.door,site.inward):F2} in {h.Foot.y-site.door.y:F2} up seen {TrapAnchors.Sight(eye,h.Foot)}; head seen {TrapAnchors.Sight(eye,h.Head)}; bait {gb.Now}; why {gb.Why}");
            yield return null;
        }
        hp.Impact-=onHit;
        if(hpAtRelease<0)hpAtRelease=hpBeforeDrop;
    }

    // ---- 3. Counterplay on test fixtures at the same arch ----------------------------------------------------------------
    // A fixture is an identified test setup (spec 51): a fresh Scavenger and a test spoil at the documented arch, so each
    // counterplay starts from a waiting ambush. It is never part of ordinary generation.
    static int fixtures;
    static GoldenBait Fixture(AmbushDirector.BaitSite s,int hiders=1,bool flanker=false)
    {
        Put(Caravan());   // nobody near while it is set up
        return FixtureAt(s,hiders,flanker);
    }
    static GoldenBait FixtureAt(AmbushDirector.BaitSite s,int hiders,bool flanker)
    {
        foreach(var old in GoldenBait.All.Where(x=>x && x.id.StartsWith("fixture")).ToList())
        {
            foreach(var h in old.hiders)if(h)Object.Destroy(h.gameObject);
            foreach(var f in old.flankers)if(f)Object.Destroy(f.gameObject);
            if(old.Bait)Object.Destroy(old.Bait.gameObject);
            Object.Destroy(old.gameObject);
        }
        var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var g=new ScavGroup{id="G-fixture"+(++fixtures),tribe=Tribe.Scavenger};
        var site=new AmbushDirector.BaitSite{room=s.room,tile=s.tile,door=s.door,inward=s.inward,side=s.side,width=s.width,hide=s.hide,bait=s.bait,climbFoot=s.climbFoot,flankSpot=s.flankSpot,fallback=s.fallback,lootFrom="test fixture"};
        site.landings.AddRange(s.landings);
        for(int k=0;k<hiders+(flanker?1:0);k++)
        {
            var b=CreatureVariants.Spawn(def,s.door+s.inward*.75f+Vector3.up*5.25f,Quaternion.LookRotation(s.inward));
            var m=new ScavMember{id=g.id+"/m"+k,brain=b,role=k<hiders?ScavRole.Hider:ScavRole.Flanker};
            g.members.Add(m);site.crew.Add(m);
        }
        var item=Resources.LoadAll<ItemDefinition>("Loadout").FirstOrDefault(d=>d && d.worldPrefab && d.category==ItemKind.Consumable);
        var loot=Object.Instantiate(item.worldPrefab,s.bait,Quaternion.identity,W.transform);loot.name="FIXTURE bait";
        loot.GetComponent<LootItem>().SetData(item.Create());
        site.loot=loot.GetComponent<LootItem>();
        ScavengerGroups.All.Add(g);
        return GoldenBait.Build(W,g,site,"fixture:"+fixtures,W.plan.day);
    }
    static IEnumerator Settle(){foreach(var _ in Wait(.6f))yield return null;}
    static IEnumerator Counterplay(AmbushDirector.BaitSite s)
    {
        var tune=AmbushTuning.Live;
        Put(Caravan());
        // Strike the hidden enemy: it loses its grip, falls, is hurt and lies stunned; no drop is ever fired.
        var gb=Fixture(s);var h=gb.hiders[0];
        var st=Settle();while(st.MoveNext())yield return st.Current;
        int full=h.Brain.Life.CurrentHealth;
        h.Brain.Life.ReceiveHit(new CombatImpact(p.transform,h.Head,"Arrow","player",5,0,0,null,Vector3.up));
        float struckAt=Time.time;bool stunned=false;float floorY=0;
        for(int f=0;f<30*5;f++){if(f%6==0)Data($"struck f{f}: {h.Now} {h.transform.position.y-s.door.y:F2} up, phase {h.PhaseTime:F2} s");if(h.Now==AmbushPerch.Phase.Knocked && h.PhaseTime>.2f && h.transform.position.y<s.door.y+.5f){stunned=true;floorY=h.transform.position.y;}if(h.Now==AmbushPerch.Phase.Released)break;yield return null;}
        Ok(stunned && gb.Drops==0 && h.Brain.Life.CurrentHealth<=full-5-(tune.knockedFall-1) && h.Now==AmbushPerch.Phase.Released && (gb.Now==GoldenBait.Phase.Exposed || gb.Now==GoldenBait.Phase.Spent),
            $"shooting the hidden enemy knocks it off the beam: it falls to the floor ({floorY-s.door.y:F2} m), takes {full-h.Brain.Life.CurrentHealth} (arrow + fall), lies stunned, then fights ({gb.ExposedHow})");
        // Kill it up there: the body falls and nothing drops on anyone.
        gb=Fixture(s);h=gb.hiders[0];
        st=Settle();while(st.MoveNext())yield return st.Current;
        h.Brain.Life.TakeDamage(h.Brain.Life.CurrentHealth);
        foreach(var _ in Wait(2))yield return null;
        int hp0=hp.CurrentHealth;
        var walk=WalkIn(gb,h,false);while(walk.MoveNext())yield return walk.Current;
        foreach(var _ in Wait(2))yield return null;
        Ok(gb.Drops==0 && hp.CurrentHealth==hp0 && h.transform.position.y<s.door.y+.6f && gb.Now==GoldenBait.Phase.Defeated,$"a dead ambusher fires nothing: its body fell ({h.transform.position.y-s.door.y:F2} m), the player walked to the bait unharmed ({gb.Now})");
        // A thrown distraction: its eye goes to the noise and it does not drop while it looks away.
        gb=Fixture(s);h=gb.hiders[0];
        st=Settle();while(st.MoveNext())yield return st.Current;
        Put(Floor(s.door-s.inward*1.2f));Look(s.inward);
        Stimulus.Emit(Floor(s.door+s.inward*7+s.side*3)+Vector3.up*.2f,null,NoiseKind.Drop,50);
        bool droppedWhileDistracted=false;float watchedFor=0;
        for(int f=0;f<30*2;f++){Look(s.inward);if(h.Distracted){watchedFor+=Time.deltaTime;if(!h.Waiting)droppedWhileDistracted=true;}yield return null;}
        Ok(gb.Distractions>=1 && watchedFor>1.5f && !droppedWhileDistracted,$"a noise thrown elsewhere draws its eye ({gb.Distractions} distraction, {watchedFor:F1} s): no drop while it looks away, the player stands in the landing zone");
        // Light on the beam: a lamp held up there reveals it.
        gb=Fixture(s);h=gb.hiders[0];
        st=Settle();while(st.MoveNext())yield return st.Current;
        var lamp=new GameObject("Test lamp").AddComponent<Light>();lamp.type=LightType.Point;lamp.range=6;lamp.intensity=8;lamp.transform.position=h.Head+s.inward*1.2f;
        LightProbe.Refresh();
        var far=Floor(s.door+s.inward*13);Put(far);
        for(int f=0;f<30*3 && gb.Now==GoldenBait.Phase.Waiting;f++){Look(Flat(s.door-p.transform.position));yield return null;}
        Object.Destroy(lamp.gameObject);LightProbe.Refresh();
        Ok(gb.Now==GoldenBait.Phase.Exposed && gb.ExposedHow=="lit up",$"light on the beam reveals the hider ({gb.ExposedHow}, light {LightProbe.At(h.Head):F2})");
        // The reverse approach: walking toward the arch from the room side it sits in plain view.
        gb=Fixture(s);h=gb.hiders[0];
        st=Settle();while(st.MoveNext())yield return st.Current;
        Put(Floor(s.door+s.inward*12));
        for(int f=0;f<30*5 && gb.Now==GoldenBait.Phase.Waiting;f++){var to=Flat(s.door-p.transform.position);var eyeAt=p.playerCamera?p.playerCamera.transform.position:p.transform.position+Vector3.up*1.6f;Look(s.door+Vector3.up*4.6f-eyeAt);if(f%10==0){var cam=p.playerCamera?p.playerCamera.transform:p.transform;Data($"reverse f{f}: {Vector3.Dot(p.transform.position-s.door,s.inward):F1} in, head {h.Head.y-s.door.y:F2} up at {Vector3.Dot(h.Head-s.door,s.inward):F2} in, angle {Vector3.Angle(cam.forward,h.Head-cam.position):F0} (fov {(p.playerCamera?p.playerCamera.fieldOfView:-1):F0}), sight {TrapAnchors.Sight(cam.position,h.Head)}, light {LightProbe.At(h.Head):F2}");}if(to.magnitude>3)cc.Move(to.normalized*3*Time.deltaTime+Vector3.down*.05f);yield return null;}
        Ok(gb.Now==GoldenBait.Phase.Exposed && gb.Drops==0 && (gb.ExposedHow=="in plain view from the room side" || gb.ExposedHow=="looked up at it"),$"approaching from the far side exposes the setup ({gb.ExposedHow}) before anyone is under it");
        // Walking away leaves it waiting.
        gb=Fixture(s);h=gb.hiders[0];
        st=Settle();while(st.MoveNext())yield return st.Current;
        Put(Floor(s.door-s.inward*8));foreach(var _ in Wait(1))yield return null;
        Put(Caravan());foreach(var _ in Wait(22))yield return null;
        var e=AmbushLedger.Find(gb.id);
        Ok(gb.Now==GoldenBait.Phase.Waiting && h.Waiting && e.avoided>=1,$"walking away is allowed: the setup stays as it was ({gb.Now}, avoided {e.avoided})");
        // Taking the bait from afar (a pull from a distance): the game is up, it climbs down.
        Put(Floor(s.door+s.inward*7));Look(Flat(s.door-p.transform.position)+Vector3.down*2);
        gb.Bait.transform.position=p.transform.position+p.transform.forward*.8f+Vector3.up*.3f;
        for(int f=0;f<30*2;f++)yield return null;
        Ok(gb.BaitTaken && gb.BaitTakenBy.Contains("afar") && gb.ExposedHow=="bait taken from afar" && gb.Drops==0,$"collecting the bait remotely exposes the setup without a drop ({gb.BaitTakenBy}; {gb.ExposedHow}; hider {h.Now})");
        // Two hiders and a flanker-lookout: one at a time, never onto the player, the flanker signals and joins.
        gb=Fixture(s,2,s.flankSpot!=Vector3.zero);
        st=Settle();while(st.MoveNext())yield return st.Current;
        var a=gb.hiders[0];var b=gb.hiders[1];
        float aAt=-1,bAt=-1;var start=Floor(s.door-s.inward*5);Put(start);
        for(int f=0;f<30*10;f++)
        {
            var to=Flat(gb.BaitSpot-p.transform.position);Look(to.sqrMagnitude>.01f?to:s.inward);
            if(to.magnitude>.6f && (a.Waiting || b.Waiting))cc.Move(to.normalized*3*Time.deltaTime+Vector3.down*.05f);   // the party keeps on toward the glint
            if(a.Now==AmbushPerch.Phase.Telling && aAt<0)aAt=Time.time;
            if(b.Now==AmbushPerch.Phase.Telling && bAt<0)bAt=Time.time;
            if(f%15==0)Data($"two f{f}: player {Vector3.Dot(p.transform.position-s.door,s.inward):F1} in; a {a.Now}, b {b.Now} ({Vector3.Dot(b.Perch-s.door,s.side):F1} side); why {gb.Why}; no landing {gb.NoLanding}");
            if(aAt>0 && bAt>0 && f>0 && a.Now==AmbushPerch.Phase.Released && b.Now==AmbushPerch.Phase.Released)break;
            yield return null;
        }
        float gap=Mathf.Abs(bAt-aAt);
        bool apart=Flat(a.Landing-b.Landing).magnitude>=1.2f;
        bool flankOk=gb.flankers.Count==0 || gb.flankers.All(x=>!x.Holding);
        Ok(aAt>0 && bAt>0 && gap>=tune.dropStagger-.05f && apart && flankOk,$"two hiders let go {gap:F2} s apart onto separate landings ({Flat(a.Landing-b.Landing).magnitude:F1} m apart); flanker signalled {gb.Signals} time(s) and joined ({string.Join(",",gb.flankers.Select(x=>x.WokeBy))})");
        // The woken flanker goes for the player (the creature's own Alert), and closes in.
        var fl=gb.flankers.FirstOrDefault(x=>x && x.Brain && !x.Brain.Life.IsDead);
        float f0=fl?Flat(fl.transform.position-p.transform.position).magnitude:0;
        for(float t0=Time.time;Time.time-t0<4 && fl && Flat(fl.transform.position-p.transform.position).magnitude>=Mathf.Max(f0-.3f,2.2f);)yield return null;   // its alert turn first, then the walk
        if(fl)Data($"woken flanker: state {fl.Brain.State}, target {(fl.Brain.Target?fl.Brain.Target.name:"none")}, enabled {fl.Brain.enabled}, origin {Flat(fl.Brain.Origin-fl.transform.position).magnitude:F1} m off");
        float f1=fl?Flat(fl.transform.position-p.transform.position).magnitude:0;
        Ok(fl && fl.Alerted && fl.Quarry==hp && (f1<f0-.3f || f1<2.2f || fl.Brain.State==HuntState.Ambush && fl.Brain.Target==hp),$"the woken flanker goes for the player through Alert ({(fl?fl.WokeBy:"no flanker")}, target {(fl&&fl.Brain.Target?fl.Brain.Target.name:"none")}; {f0:F1} m -> {f1:F1} m in up to 4 s; state {(fl?fl.Brain.State.ToString():"-")}: closing in, or lurking for it by its kin's own ambush)");
        foreach(var x in GoldenBait.All.Where(x=>x && x.id.StartsWith("fixture")))foreach(var hh in x.hiders)if(hh && !hh.Brain.Life.IsDead)hh.Brain.Life.TakeDamage(hh.Brain.Life.CurrentHealth);
        foreach(var _ in Wait(1.5f))yield return null;
        // Losses and wounds: survivors that hear a death learn of it; a wounded member takes the Retreat role.
        var gr=ScavengerGroups.All.FirstOrDefault(x=>x.id.StartsWith("G-fixture") && x.members.Count>=3);
        Ok(gr!=null && gr.losses>=1 && gr.morale<1,$"losses cost the group morale ({gr?.losses} lost, morale {gr?.morale:F2})");
        var split=SplitParty(s);while(split.MoveNext())yield return split.Current;
    }
    static void MindReading(KistaWorld w)
    {
        var rooms=w.Rooms;var plan=w.plan;
        int r=Enumerable.Range(1,rooms.Length-1).FirstOrDefault(i=>!plan.rooms[i].azure && plan.rooms[i].width>8);
        if(r<=0){Ok(false,"no room for the mind-reading check");return;}
        var room=rooms[r];var pr=plan.rooms[r];
        Vector3 inside=Floor(room.position);
        Vector3 behind=Vector3.zero;
        // Out along the floor until a wall, then just beyond it: a spot within talking range with stone in between.
        for(int k=0;k<16 && behind==Vector3.zero;k++)
        {
            var dir=Quaternion.Euler(0,k*22.5f,0)*Vector3.forward;var eye=inside+Vector3.up*1.2f;
            if(!Physics.Raycast(eye,dir,out var stone,AmbushTuning.Live.commRange-2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            for(float past=.6f;past<4;past+=.4f)
            {
                var probe=stone.point+dir*past;
                if(Physics.CheckSphere(probe,.25f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                var feet=probe-Vector3.up*1.2f;
                if((probe-eye).magnitude<AmbushTuning.Live.commRange-.5f && !TrapAnchors.Sight(inside+Vector3.up,feet+Vector3.up) && ScavGroup.Within(w,rooms,feet)!=r){behind=feet;break;}
            }
        }
        if(behind==Vector3.zero){Ok(false,"no spot behind a wall for the mind-reading check");return;}
        var g=new ScavGroup{id="G-walls",tribe=Tribe.Scavenger};
        var d1=new GameObject("den a").AddComponent<HuntSpawner>();d1.transform.position=inside;d1.enabled=false;
        var d2=new GameObject("den b").AddComponent<HuntSpawner>();d2.transform.position=behind;d2.enabled=false;
        var d3=new GameObject("den c").AddComponent<HuntSpawner>();d3.transform.position=Floor(room.position+room.forward*2);d3.enabled=false;
        var a=new ScavMember{id="a",den=d1};var b=new ScavMember{id="b",den=d2};var c=new ScavMember{id="c",den=d3};
        g.members.Add(a);g.members.Add(b);g.members.Add(c);
        g.Learn("seen",inside,r,1,"player",a);
        bool wall=!ScavengerGroups.Hops(ScavengerGroups.Graph(plan),0,0).Equals(-1) && !ScavengerGroups.All.Contains(g);
        bool talkB=ScavGroup.CanTalk(a,b,x=>ScavGroup.Within(w,rooms,x),AmbushTuning.Live.commRange),talkC=ScavGroup.CanTalk(a,c,x=>ScavGroup.Within(w,rooms,x),AmbushTuning.Live.commRange);
        Object.Destroy(d1.gameObject);Object.Destroy(d2.gameObject);Object.Destroy(d3.gameObject);
        Ok(wall && !talkB && talkC,$"no mind reading through walls: a member {Vector3.Distance(inside,behind):F1} m away behind a wall cannot be told ({talkB}); one in the same room can ({talkC})");
    }

    // ---- 4. Seed sweep ----------------------------------------------------------------------------------------------------
    static IEnumerator SeedSweep(int seeds)
    {
        int withBait=0,withGroup=0;var arches=new List<string>();var routes=new HashSet<string>();
        var reasons=new Dictionary<string,int>();
        Data("seed | groups (survivors) | budget | golden bait | accepted | top rejections");
        for(int seed=1;seed<=seeds;seed++)
        {
            var load=Load(seed);while(load.MoveNext())yield return load.Current;
            RunManager.Instance.currentDay=1;
            var day1=DayOne(6,seed);while(day1.MoveNext())yield return day1.Current;
            var night=Overnight();while(night.MoveNext())yield return night.Current;
            var rec=AmbushLedger.Nights.LastOrDefault(n=>n.expedition==W.plan.expedition);
            var gb=FindBait();
            if(ScavengerGroups.All.Any(x=>!x.Eliminated))withGroup++;
            if(gb){withBait++;arches.Add(gb.tile+"/"+(gb.id.Contains('@')?gb.id.Split('@')[1]:gb.id));}
            routes.Add(string.Join(",",route));
            var rej=AmbushDirector.Live.LastNight.Where(c=>!c.accepted).GroupBy(c=>c.kind+": "+c.reason).OrderByDescending(x=>x.Count()).Take(3).Select(x=>x.Key+" x"+x.Count());
            foreach(var c in AmbushDirector.Live.LastNight.Where(c=>!c.accepted && c.kind=="goldenbait")){reasons.TryGetValue(c.reason,out int n);reasons[c.reason]=n+1;}
            Data($"{seed} | {string.Join(",",ScavengerGroups.All.Select(x=>x.id+"("+x.Survivors+")"))} | {rec?.before.budget} | {(gb?gb.tile+" "+gb.hiders.Count+"h "+gb.flankers.Count+"f":"-")} | {string.Join(",",AmbushDirector.Live.LastNight.Where(c=>c.accepted).Select(c=>c.kind+"@"+c.tile))} | {string.Join("; ",rej)}");
        }
        Data("golden bait rejections across seeds: "+string.Join("; ",reasons.OrderByDescending(k=>k.Value).Select(k=>k.Key+" x"+k.Value)));
        var rooms=arches.Select(a=>a.Split('/')[0]).ToList();
        Data($"arch spread: {arches.Count} baits on {arches.Distinct().Count()} distinct arches in {rooms.Distinct().Count()} distinct rooms ({string.Join(", ",rooms.GroupBy(x=>x).OrderByDescending(x=>x.Count()).Select(x=>x.Key+" x"+x.Count()))}); {routes.Count} distinct day-one routes");
        Ok(withBait>0,$"the Golden Bait appears through ordinary generation on {withBait} of {seeds} seeds ({withGroup} with a surviving group)");
        Ok(routes.Count>seeds/2 && rooms.Distinct().Count()>1,$"varied day-one routes ({routes.Count} of {seeds}) give varied bait rooms ({rooms.Distinct().Count()} rooms over {arches.Count} baits)");
    }
}
