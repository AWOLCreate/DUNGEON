using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Sections 38-43: tripwires and concealed spike pits in the real generated ruins. Batch mode only.
//   Unity -batchmode -executeMethod TrapCheck.Run        (seed sweep, every mechanism, persistence and a night)
//   Unity -batchmode -executeMethod TrapCheck.Seeds      (the seed sweep alone; -trapSeeds N, default 12)
//   Unity -batchmode -executeMethod TrapCheck.MakeAsset  (writes Assets/Resources/Traps/TrapTuning.asset with the defaults)
// Prints "TRAP PASS/FAIL ..." per check, "TRAP DATA ..." for the tables, and "TRAP results N checks, M failures".
[InitializeOnLoad]
public static class TrapCheck
{
    const string Key="TrapCheck.batch";
    static IEnumerator job;
    static int count,errors,frame=-1;
    static float started;
    static TrapCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"TRAP PASS ":"TRAP FAIL ")+label);}
    static void Data(string line)=>Debug.Log("TRAP DATA "+line);
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    public static void Run()=>Begin("all");
    public static void Seeds()=>Begin("seeds");
    public static void Mechanisms()=>Begin("mech");
    public static void MakeAsset()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Traps"))AssetDatabase.CreateFolder("Assets/Resources","Traps");
        if(!AssetDatabase.LoadAssetAtPath<TrapTuning>("Assets/Resources/Traps/TrapTuning.asset"))
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<TrapTuning>(),"Assets/Resources/Traps/TrapTuning.asset");
        AssetDatabase.SaveAssets();
        Debug.Log("TRAP results 1 checks, 0 failures (tuning asset written)");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("TrapCheck runs in batch mode");
        SessionState.SetString(Key,mode);
        SessionState.SetInt("Kista.Seed",1);
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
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
            if(Time.realtimeSinceStartup-started>1700)throw new TimeoutException("TrapCheck ran out of time");
            job??=Suite(mode);
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        Debug.Log($"TRAP results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable Wait(float s){float until=Time.time+s;while(Time.time<until)yield return null;}
    static IEnumerable Tap(ControlAction a){ControlBindings.SimPress(a);yield return null;yield return null;ControlBindings.SimRelease(a);yield return null;}
    static IEnumerable Frames(int n){for(int i=0;i<n;i++)yield return null;}
    static PlayerAttack p;static Health hp;static CharacterController cc;static StarterAssets.FirstPersonController fpc;
    static void Put(Vector3 feet){bool was=cc.enabled;cc.enabled=false;p.transform.position=feet;cc.enabled=was;Physics.SyncTransforms();}
    static float Feet=>TrapWeight.Feet(hp);
    static string HullsNear(SpikePit pit)=>string.Join(";",pit.transform.parent.GetComponentsInChildren<BoxCollider>().Where(b=>b.name=="Hull" && b.enabled && b.bounds.Intersects(new Bounds(pit.transform.position,new Vector3(2,1,2)))).Select(b=>b.bounds.ToString()));
    static string Under(){var o=p.transform.position+Vector3.up*.5f;return Physics.SphereCast(o,cc.radius*.9f,Vector3.down,out var h,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?$"{h.collider.name}<{(h.collider.transform.parent?h.collider.transform.parent.name:"")} at {h.point.y:F2}":"nothing";}
    static void Diag(string at)=>Debug.Log($"TRAP DIAG {at}: under {Under()} pos {p.transform.position:F2} feet {Feet:F2} cc {cc.enabled} fpc {fpc.enabled} grounded {fpc.Grounded} active {p.gameObject.activeInHierarchy} hp {hp.CurrentHealth}");
    static readonly List<TrapHit> hits=new();
    static IEnumerator Suite(string mode)
    {
        for(int i=0;i<1800 && (!(p=Object.FindAnyObjectByType<PlayerAttack>()) || !KistaWorld.Live);i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        p=Object.FindAnyObjectByType<PlayerAttack>();hp=p.GetComponent<Health>();cc=p.GetComponent<CharacterController>();fpc=p.GetComponent<StarterAssets.FirstPersonController>();
        hp.ConfigureState(90000,90000,false);
        SenseTuning.Live.hearing=false;
        TrapDamage.Struck+=h=>hits.Add(h);
        if(mode=="mech")chosen=int.Parse(Arg("-trapSeed","1"));
        var sweep=mode=="mech"?null:SeedRun(int.Parse(Arg("-trapSeeds","12")));
        while(sweep!=null && sweep.MoveNext())yield return sweep.Current;
        if(mode=="seeds")yield break;
        var mech=MechanismRun();
        while(mech.MoveNext())yield return mech.Current;
    }

    // ---- 1. Placement over many seeds, two days each ------------------------------------------------------------------
    static int chosen=-1;
    static IEnumerator SeedRun(int seeds)
    {
        var tune=TrapTuning.Live;
        int totalPits=0,totalWires=0,seedsWithPit=0,seedsWithWire=0,overCap=0,badSpot=0,noClue=0,blocked=0,rolled=0,alarms=0,deadfalls=0;
        var kinds=new Dictionary<AnchorKind,int>();
        string badList="";
        Data("seed | rooms d1/d2 | pits d1 | wires d1 | pits d2 | wires d2 | payloads | floor sites valid/rejected | wire ends | rejections (top)");
        for(int seed=1;seed<=seeds;seed++)
        {
            SessionState.SetInt("Kista.Seed",seed);
            DungeonGenerationDirector.RegenerateDungeon();
            foreach(var _ in Frames(12))yield return null;
            var w=KistaWorld.Live;var dir=TrapDirector.Live;
            if(!w || !dir){Ok(false,$"seed {seed}: no dungeon or no trap director");continue;}
            foreach(var den in w.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
            var d1=dir.Placed.Where(t=>t).ToList();
            int pits1=d1.Count(t=>t is SpikePit sp && !sp.FalseFloor),wires1=d1.Count(t=>t is Tripwire),rooms1=w.Rooms.Length;
            string rejectTop=string.Join("; ",dir.Log.Where(l=>l.StartsWith($"TRAP reject seed {seed} day")).Select(l=>l.Substring(l.IndexOf(':',l.IndexOf("day"))+2)).Take(3));
            if(pits1>tune.maxPitsPerDay || wires1>tune.maxWiresPerDay)overCap++;
            // Every pit: off the protected rooms and doorways, no ladder but a climb out with a landing, at least two visual clues and the hollow one.
            foreach(var t in d1)
            {
                if(t is SpikePit pit)
                {
                    bool prot=TrapAnchors.Protected(w,pit.transform.position,tune.doorClear*.6f,out var why);
                    if(prot){badSpot++;badList+=$" {pit.id}({why})";}
                    // A false floor (section 41 lower route) has no ladder: its way on is the tunnel it drops into.
                    bool way=pit.FalseFloor?TrapAnchors.Walk(pit.transform.position+Vector3.down*pit.depth,w.Rooms[0].position,2):pit.ladder && pit.ladder.pit==pit && !pit.GetComponentsInChildren<Transform>(true).Any(x=>x.name=="Ladder") && TrapAnchors.Support(pit.ladder.TopExit,out _,.4f,.4f);
                    if(pit.clues.Length<3 || !pit.clues.Contains("hollow") || !way)noClue++;
                }
                if(t is Tripwire wire)
                {
                    if(wire.payload==Tripwire.Payload.Alarm)alarms++;else deadfalls++;
                    var near=w.plan.rooms.SelectMany(r=>r.ports).Where(po=>!string.IsNullOrEmpty(po.link)).Min(po=>Vector3.ProjectOnPlane(w.transform.TransformPoint(po.floor)-wire.Mid,Vector3.up).magnitude);
                    if(near<tune.passageEndClear-.01f){badSpot++;badList+=$" {wire.id}({near:F1} m from a doorway)";}
                    if(!wire.anchorA || !wire.anchorB || wire.wire.GetComponent<Renderer>().sharedMaterial!=Tripwire.Glint() || wire.payload==Tripwire.Payload.Deadfall && wire.stones.Count==0)noClue++;
                    // The slack peg can be reached on foot (the safe disarm).
                    if(!TrapAnchors.Walk(w.Rooms[0].position,wire.Slack.transform.position,2.5f))noClue++;
                }
            }
            // Bring every pit down and check every room can still be walked to and from the entrance (never the only route).
            foreach(var pit in d1.OfType<SpikePit>())pit.Break("test");
            foreach(var _ in Wait(1.2f))yield return null;
            var rooms=w.Rooms;int cut=0;
            for(int i=1;i<rooms.Length;i++)if(!TrapAnchors.Walk(rooms[0].position,rooms[i].position,2) || !TrapAnchors.Walk(rooms[i].position,rooms[0].position,2))cut++;
            if(cut>0){blocked++;badList+=$" seed{seed}:{cut} rooms cut off";}
            // A night with the pits open: the growth (which rebakes and checks every room) must still succeed.
            bool grew=w.Grow();
            if(!grew)rolled++;
            foreach(var _ in Frames(12))yield return null;
            foreach(var den in w.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
            var d2=dir.Placed.Where(t=>t && !d1.Contains(t)).ToList();
            int pits2=d2.Count(t=>t is SpikePit sp && !sp.FalseFloor),wires2=d2.Count(t=>t is Tripwire);
            if(pits2>tune.maxPitsPerDay || wires2>tune.maxWiresPerDay)overCap++;
            var anchors=TrapAnchors.For(w);
            foreach(AnchorKind k in Enum.GetValues(typeof(AnchorKind))){kinds.TryGetValue(k,out int n);kinds[k]=n+anchors.Count(k,true);}
            Data($"seed {seed} | {rooms1}/{w.Rooms.Length} | {pits1} | {wires1} | {pits2} | {wires2} | {string.Join(",",d1.Concat(d2).OfType<Tripwire>().Select(x=>x.payload.ToString()))} | {anchors.Count(AnchorKind.Floor,true)}/{anchors.Count(AnchorKind.Floor,false)} | {anchors.Count(AnchorKind.WireEndpoint,true)} | {rejectTop}");
            totalPits+=pits1+pits2;totalWires+=wires1+wires2;
            if(pits1>0)seedsWithPit++;if(wires1>0)seedsWithWire++;
            if(chosen<0 && d1.OfType<SpikePit>().Any(x=>x.style=="") && d1.OfType<Tripwire>().Any(x=>x.payload==Tripwire.Payload.Deadfall))chosen=seed;
        }
        Data($"over {seeds} seeds: {totalPits} pits and {totalWires} tripwires ({deadfalls} deadfall, {alarms} alarm lines on day 1); anchors {string.Join(", ",kinds.Select(k=>k.Key+" "+k.Value))}");
        Ok(totalPits>0 && totalWires>0,$"ordinary generated runs contain concealed spike pits ({totalPits}) and tripwires ({totalWires}) over {seeds} seeds, days 1 and 2");
        Ok(seedsWithPit>=seeds-1 && seedsWithWire>=seeds-1,$"day 1 of nearly every seed has both: pits on {seedsWithPit}/{seeds}, wires on {seedsWithWire}/{seeds}");
        Ok(overCap==0,$"density limits hold every night (at most {tune.maxPitsPerDay} pits and {tune.maxWiresPerDay} wires a night)");
        Ok(badSpot==0,$"none in the entrance, boss hall, vigils, azure rooms or a doorway's landing zone{badList}");
        Ok(noClue==0,$"every pit has a hollow sound plus two visual clues, no ladder, and a climb out with a landing; every wire a glinting cord, two pegs, a payload and a slack peg reachable on foot ({noClue} short)");
        Ok(blocked==0,$"with every pit open, every room can still be walked to and from the entrance ({blocked} seeds cut a room off)");
        Ok(rolled==0,$"a night with the pits open still grows the ruins (rebake and reachability check pass) ({rolled} rolled back)");
        int kindsSeen=kinds.Count(k=>k.Value>0);
        Ok(kindsSeen==Enum.GetValues(typeof(AnchorKind)).Length,$"all {kinds.Count} anchor kinds are produced with valid examples ({kindsSeen} kinds have one)");
    }

    // ---- 2. The mechanisms, on one seed ------------------------------------------------------------------------------
    static MonsterBrain Spawn(string tribe,Vector3 at)
    {
        var m=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/"+tribe).prefab,at,Quaternion.identity).GetComponent<MonsterBrain>();
        return m;
    }
    static IEnumerable Cross(Component body,Tripwire t,float from,float to,float lift,float u=.5f)
    {
        float floor=t.WireY-TrapTuning.Live.wireHeight;
        int steps=Mathf.CeilToInt(Mathf.Abs(to-from)/.1f);
        // The player is carried along the path: its own gravity would otherwise build up between the placements.
        if(body==p)fpc.enabled=false;
        for(int i=0;i<=steps;i++)
        {
            float s=Mathf.Lerp(from,to,(float)i/steps);
            var at=Vector3.Lerp(t.a,t.b,u)+t.Normal*s;at.y=floor+lift;
            if(body==p)Put(at);else body.transform.position=at;
            yield return null;
        }
        if(body==p)fpc.enabled=true;
    }
    static IEnumerator MechanismRun()
    {
        if(chosen<0){Ok(false,"no seed with both a pit and a deadfall wire to test on");yield break;}
        SessionState.SetInt("Kista.Seed",chosen);
        DungeonGenerationDirector.RegenerateDungeon();
        foreach(var _ in Frames(12))yield return null;
        var w=KistaWorld.Live;var dir=TrapDirector.Live;
        foreach(var den in w.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))m.gameObject.SetActive(false);
        var wire=dir.Placed.OfType<Tripwire>().First(x=>x.payload==Tripwire.Payload.Deadfall);
        var pit=dir.Placed.OfType<SpikePit>().FirstOrDefault(x=>x.style=="")??dir.Placed.OfType<SpikePit>().First();
        Data($"mechanisms on seed {chosen}: {wire.id} span {wire.Length:F1} m, {pit.id} hole {pit.half.x*2:F2}x{pit.half.y*2:F2} m clues {string.Join("+",pit.clues)}");

        // -- Tripwire ---------------------------------------------------------------------------------------------------
        foreach(var _ in Cross(p,wire,-1.6f,1.6f,TrapTuning.Live.wireHeight+.5f))yield return null;
        Ok(wire.Live && wire.Trips==0,"jumping over the cord (feet above it) does not trip it");
        Put(wire.Slack.transform.position-wire.Along*(wire.Slack==wire.anchorA?-1:1)*.9f+Vector3.down*TrapTuning.Live.wireHeight);
        string verb=wire.Slack.Verb(p);
        bool unhooked=wire.Slack.Use(p);
        Ok(unhooked && wire.State==TrapState.Disabled && verb=="Unhook the cord",$"at the slack peg the held E unhooks the cord (\"{verb}\"): Disabled, nothing falls");
        foreach(var _ in Cross(p,wire,-1.6f,1.6f,.02f))yield return null;
        Ok(wire.State==TrapState.Disabled && wire.Trips==0 && wire.stones.All(s=>s.GetComponent<Rigidbody>().isKinematic),"walking through a disabled line does nothing");
        Put(wire.Slack.transform.position-wire.Along*(wire.Slack==wire.anchorA?-1:1)*.9f+Vector3.down*TrapTuning.Live.wireHeight);
        bool hooked=wire.Slack.Use(p);
        Ok(hooked && wire.State==TrapState.Reset && wire.Live,"hooked back by hand it is live again (Reset): a player can re-arm a line to use it");
        hits.Clear();
        foreach(var _ in Cross(p,wire,-1.6f,.4f,.02f))yield return null;
        bool trippedAB=wire.State==TrapState.Triggered && wire.TrippedBy=="player";
        var drop=new Vector3(wire.Drop.x,wire.WireY-TrapTuning.Live.wireHeight+.02f,wire.Drop.z);
        int before=hp.CurrentHealth;
        for(float t=0;t<3;t+=Time.deltaTime){Put(drop);yield return null;}
        int mine=hits.Count(h=>h.victim==hp);
        Ok(trippedAB,$"walked across one way (A to B) the cord trips (by {wire.TrippedBy}) and the rack releases after its creak");
        Ok(wire.Released==1 && wire.stones.All(s=>s.transform.position.y<wire.rack.position.y-1.5f),"the rack's stones fall under gravity onto the passage floor");
        Ok(mine==1 && before-hp.CurrentHealth==wire.damage && TrapDamage.Last(hp,out var lh) && lh.kind=="tripwire",$"a body under the falling stones is struck once, {wire.damage} damage, however many stones touch it ({mine} blows, {before-hp.CurrentHealth} damage)");
        foreach(var _ in Wait(.5f))yield return null;
        Ok(wire.stones.All(s=>s.Resting && !s.GetComponent<Collider>().enabled),"the fallen stones come to rest as rubble with no collider left in the passage");
        Ok(!wire.Repair("player",out var why1) && wire.Repair("Scavenger",out _) && wire.State==TrapState.Reset,$"a player cannot restock a fallen rack ({why1}); its group can (Reset)");
        hits.Clear();
        foreach(var _ in Cross(p,wire,1.6f,-.4f,.02f))yield return null;
        bool trippedBA=wire.State==TrapState.Triggered;
        for(float t=0;t<2.5f;t+=Time.deltaTime){Put(Vector3.Lerp(wire.a,wire.b,.5f)-wire.Normal*Mathf.Sign(Vector3.Dot(wire.Drop-wire.Mid,wire.Normal))*3.2f+Vector3.down*TrapTuning.Live.wireHeight);yield return null;}
        Ok(trippedBA && hits.Count(h=>h.victim==hp)==0,"walked across the other way (B to A) it trips too; stepping away from the drop during the creak escapes the stones");
        // The tensioned peg: cut it without the knack and the line goes; a deft hand eases it off.
        int ease=Tripwire.EaseDexterity;
        Tripwire.EaseDexterity=99;wire.Repair("Scavenger",out _);
        Put(wire.Tensioned.transform.position-wire.Along*(wire.Tensioned==wire.anchorA?-1:1)*.9f+Vector3.down*TrapTuning.Live.wireHeight);
        string cutVerb=wire.Tensioned.Verb(p);
        wire.Tensioned.Use(p);
        Ok(cutVerb=="Cut the cord" && wire.State==TrapState.Triggered && wire.TrippedBy=="cut","cutting the cord at the tensioned peg (the one with the line up the wall) releases the mechanism");
        foreach(var _ in Wait(1.5f))yield return null;
        Tripwire.EaseDexterity=0;wire.Repair("Scavenger",out _);
        string easeVerb=wire.Tensioned.Verb(p);
        wire.Tensioned.Use(p);
        Ok(easeVerb=="Ease the cord off its peg" && wire.State==TrapState.Disabled,"with enough Dexterity the same peg is eased off safely (Disabled): the skill assists, the slack peg never needs it");
        Tripwire.EaseDexterity=ease;
        // Tripped from safety by a thrown thing.
        wire.Repair("Scavenger",out _);
        var def=Resources.Load<ItemDefinition>("Loadout/Warhammer")??Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.worldPrefab);
        var thrown=Object.Instantiate(def.worldPrefab).GetComponent<LootItem>();thrown.SetData(def.Create());
        Put(Vector3.Lerp(wire.a,wire.b,.5f)-wire.Normal*4+Vector3.down*TrapTuning.Live.wireHeight);
        foreach(var _ in Cross(thrown,wire,-1.2f,1.2f,.1f,.35f))yield return null;
        foreach(var _ in Wait(.5f))yield return null;
        Ok(wire.State==TrapState.Triggered && wire.TrippedBy=="item",$"a thing thrown across the cord trips it from a safe distance (by {wire.TrippedBy})");
        Object.Destroy(thrown.gameObject);
        foreach(var _ in Wait(1.5f))yield return null;
        // Creatures: a group's own line is known to it; anyone else trips it.
        wire.owner="Scavenger";wire.Repair("Scavenger",out _);
        var scav=Spawn("Scavenger",wire.Mid-wire.Normal*1.5f);
        foreach(var _ in Frames(3))yield return null;
        foreach(var _ in Cross(scav,wire,-1.5f,1.5f,0,.4f))yield return null;
        Ok(wire.Live,"a Scavenger walks through its own group's line without tripping it");
        Object.Destroy(scav.gameObject);
        wire.owner="";
        var hound=Spawn("Hound",wire.Mid-wire.Normal*1.5f);
        foreach(var _ in Frames(3))yield return null;
        foreach(var _ in Cross(hound,wire,-1.5f,1.5f,0,.6f))yield return null;
        Ok(wire.State==TrapState.Triggered && wire.TrippedBy=="Hound",$"a Hound that does not know the line rushes through and trips it (by {wire.TrippedBy})");
        Object.Destroy(hound.gameObject);
        foreach(var _ in Wait(1.5f))yield return null;
        // The player trips a line that kills a creature under the stones: the world's hazard did it, not the player.
        wire.Repair("Scavenger",out _);
        var under=Spawn("Scavenger",new Vector3(wire.Drop.x,wire.WireY-TrapTuning.Live.wireHeight,wire.Drop.z));
        foreach(var _ in Frames(2))yield return null;
        under.Life.ConfigureState(10,10,false);
        string blamedDuring=null;void Blame(Health h,int n){if(h==under.Life)blamedDuring=TrapDamage.Current;}
        Health.AnyDamage+=Blame;
        foreach(var _ in Cross(p,wire,-1.6f,.6f,.02f,.15f))yield return null;
        for(float t=0;t<2.5f;t+=Time.deltaTime){if(under && !under.Life.IsDead)under.transform.position=new Vector3(wire.Drop.x,wire.WireY-TrapTuning.Live.wireHeight,wire.Drop.z);yield return null;}
        Health.AnyDamage-=Blame;
        bool ukilled=TrapDamage.Last(under.Life,out var uh);
        Ok(wire.TrippedBy=="player" && ukilled && uh.killed && uh.triggeredBy=="player" && !TrapDamage.PlayerCredit(uh) && blamedDuring==wire.id,
            $"a creature killed by stones the player released is the trap's kill (triggered by {uh.triggeredBy}, source {wire.id}): no player credit, the hazard stays the world's");
        Object.Destroy(under.gameObject);
        foreach(var _ in Wait(1))yield return null;
        // An alarm line: a loud mechanism stimulus at the peg that nearby creatures hear.
        wire.Repair("Scavenger",out _);wire.payload=Tripwire.Payload.Alarm;
        SenseTuning.Live.hearing=true;
        var heard=new List<NoiseEvent>();void Listen(NoiseEvent e)=>heard.Add(e);Stimulus.Raised+=Listen;
        // The player is far away (in the entrance room), so only the sound can reach the creature; a thrown thing trips it.
        Put(w.Rooms[0].position+Vector3.up*.1f);
        var ear=Spawn("Scavenger",wire.Mid+wire.Normal*7+Vector3.down*TrapTuning.Live.wireHeight);ear.transform.rotation=Quaternion.LookRotation(wire.Normal);
        foreach(var _ in Frames(10))yield return null;
        var stateBefore=ear.State;
        var bell=Object.Instantiate(def.worldPrefab).GetComponent<LootItem>();bell.SetData(def.Create());
        foreach(var _ in Cross(bell,wire,-1.2f,1.2f,.1f,.35f))yield return null;
        Object.Destroy(bell.gameObject);
        HuntState reacted=ear.State;
        for(float t=0;t<4;t+=Time.deltaTime){if(ear.State!=stateBefore && ear.State!=HuntState.Idle && ear.State!=HuntState.Patrol){reacted=ear.State;break;}yield return null;}
        Stimulus.Raised-=Listen;SenseTuning.Live.hearing=false;
        var alarm=heard.FirstOrDefault(e=>e.source==wire.transform && e.kind==NoiseKind.Mechanism);
        Ok(alarm.intensity>=85,$"an alarm line raises a loud mechanism stimulus at its peg ({alarm.intensity:F0} of 100, heard {heard.Count} events)");
        Ok(reacted==HuntState.Listen || reacted==HuntState.Investigate || reacted==HuntState.Search || reacted==HuntState.Alert || reacted==HuntState.Pursue,$"a Scavenger 7 m away turns to it ({stateBefore} to {reacted})");
        Object.Destroy(ear.gameObject);

        // -- Spike pit --------------------------------------------------------------------------------------------------
        var top=pit.transform.position;
        bool coverHit=Physics.Raycast(top+Vector3.up,Vector3.down,out var c0,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && Mathf.Abs(c0.point.y-pit.FloorY)<.06f;
        bool navTop=NavMesh.SamplePosition(top,out var n0,.3f,NavMesh.AllAreas) && Mathf.Abs(n0.position.y-pit.FloorY)<.3f;
        Ok(coverHit && navTop && pit.coverHull.GetComponent<SurfaceSound>().material==SurfaceSound.Surface.Wood,"an intact cover is solid floor, part of the walkable mesh (unknown covers look traversable) and sounds hollow");
        if(p.GetComponent<CombatController>().MenuOpen){p.GetComponent<SkillsPanel>()?.Close();typeof(CombatController).GetProperty("MenuOpen").GetSetMethod(true).Invoke(p.GetComponent<CombatController>(),new object[]{false});}
        // At the rim of a covered pit there is nothing to climb: Use at its landing does nothing (it carried people through the cover).
        Put(pit.ladder.TopExit);
        foreach(var _ in Frames(5))yield return null;
        foreach(var _ in Tap(ControlAction.Use))yield return null;
        foreach(var _ in Tap(ControlAction.Jump))yield return null;
        foreach(var _ in Wait(1))yield return null;
        Ok(!fpc.Climbing && !pit.ladder.Offered && Feet>pit.FloorY-.2f && pit.Live,$"at the rim, the cover shut: Use and Jump lead nowhere down (feet {Feet:F2}, floor {pit.FloorY:F2})");
        ControlBindings.SimClear();
        pit.threshold=TrapTuning.Live.sturdyCover;
        var light=Spawn("Scavenger",top);
        for(float t=0;t<1;t+=Time.deltaTime){light.transform.position=top;yield return null;}
        Ok(pit.Live && pit.Load>=30 && pit.Load<pit.threshold,$"a sturdy cover holds a Scavenger ({pit.Load:F0} kg of {pit.threshold:F0})");
        // A player steps on it: it cracks, gives, the player falls onto the stakes once, survives and can climb out.
        hp.ConfigureState(100,100,false);hits.Clear();
        // Side by side on the long axis of the cover, apart enough that neither body shoves the other off it.
        for(float t=0;t<.15f;t+=Time.deltaTime){light.transform.position=top+pit.transform.forward*.55f;Put(top+Vector3.up*.02f-pit.transform.forward*.5f);yield return null;}
        Object.Destroy(light.gameObject);
        bool cracked=pit.State==TrapState.Triggered || pit.History.Contains(TrapState.Triggered);
        for(float t=0;t<pit.crack+2.5f;t+=Time.deltaTime){yield return null;}
        var mineP=hits.Where(h=>h.victim==hp).ToList();
        Ok(cracked && pit.State==TrapState.Exposed && pit.LastBy=="player",$"the two together outweigh it: it cracks (Triggered), then after {pit.crack:F2}s gives way (Exposed)");
        Ok(Feet<pit.FloorY-pit.depth+.4f && !hp.IsDead,$"the player falls into the cavity and lives ({hp.CurrentHealth}/100)");
        Ok(mineP.Count==1 && mineP[0].damage==pit.fallDamage+pit.spikeDamage && mineP[0].kind=="spike pit",$"fall and stakes strike once: {mineP.Count} blow(s), {(mineP.Count>0?mineP[0].damage:0)} damage (fall {pit.fallDamage} + stakes {pit.spikeDamage})");
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(hits.Count(h=>h.victim==hp)==1,"standing among the stakes afterwards adds no second blow");
        // Whoever lies in the pit does not count as its floor.
        var c1=Physics.RaycastAll(top+Vector3.up,Vector3.down,5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(p.transform)).OrderBy(h=>h.distance).FirstOrDefault();
        bool floorHit=c1.collider && Mathf.Abs(c1.point.y-pit.BottomY)<.15f;
        // Not only at the middle: at points near each corner of the opening too, a ray falls to the floor of the pit.
        foreach(var (cx,cz) in new[]{(-1,-1),(1,-1),(-1,1),(1,1)}){var q=pit.transform.TransformPoint(cx*(pit.half.x-.25f),1,cz*(pit.half.y-.25f));if(!Physics.Raycast(q,Vector3.down,out var cq,5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || cq.point.y>pit.FloorY-1){floorHit=false;Debug.Log($"TRAP DIAG corner {cx},{cz} stops on {(cq.collider?cq.collider.name:"nothing")} at {cq.point.y:F2}");}}
        bool navGone=!NavMesh.SamplePosition(top,out var n1,.25f,NavMesh.AllAreas) || n1.position.y<pit.FloorY-1;
        bool stonesDown=pit.stones.All(s=>s.GetComponent<Renderer>().bounds.max.y<pit.FloorY-.2f);
        Data($"pit rays: middle on {(c1.collider?c1.collider.name+"<"+c1.collider.transform.parent?.name:"nothing")} at {c1.point.y:F2}, mesh gone {navGone}, stones down {stonesDown}, carved {pit.carve.enabled}");
        Ok(floorHit && navGone && stonesDown && pit.carve.enabled,$"render, collision and navigation agree: the cover stones lie in the pit, a ray falls to the pit floor ({(floorHit?c1.point.y:float.NaN):F2} vs {pit.BottomY:F2}), the walkable mesh is carved over the opening");
        // Out by the broken wall, on Jump alone: from each corner of the pit and from its middle, looking any way.
        if(p.GetComponent<CombatController>().MenuOpen){Data("a menu was open at the start: shut");p.GetComponent<SkillsPanel>()?.Close();typeof(CombatController).GetProperty("MenuOpen").GetSetMethod(true).Invoke(p.GetComponent<CombatController>(),new object[]{false});}
        int outs=0;string stuck="";
        for(int k=0;k<5;k++)
        {
            // Set down there again from the rim is a new fall, with its own blow: only the way out is tried here.
            hp.ConfigureState(1000,1000,false);ControlBindings.SimClear();
            Put(pit.transform.TransformPoint(k==4?0:(k%2*2-1)*(pit.half.x-.45f),.05f-pit.depth,k==4?0:(k/2*2-1)*(pit.half.y-.45f)));
            p.transform.rotation=Quaternion.Euler(0,k*77,0);
            // The blow of that fall staggers for a moment; the way out is there as soon as the player is their own again.
            foreach(var _ in Wait(.3f))yield return null;
            for(float t=0;t<2 && !pit.ladder.Offered;t+=Time.deltaTime)yield return null;
            bool offered=pit.ladder.Offered;
            foreach(var _ in Tap(ControlAction.Jump))yield return null;
            bool went=false;
            for(float t=0;t<8;t+=Time.deltaTime){went|=fpc.Climbing;if(went && !fpc.Climbing)break;yield return null;}
            foreach(var _ in Frames(5))yield return null;
            if(offered && went && !fpc.Climbing && Feet>pit.FloorY-.15f && fpc.ClimbAxisOverride==null)outs++;else stuck+=$" {k}(holds {pit.Holds(p.transform.position)} style '{pit.style}' phase {p.GetComponent<CombatController>().Phase} can {p.GetComponent<CombatController>().CanInteract} menu {p.GetComponent<CombatController>().MenuOpen} ladder {(bool)fpc.Ladder} at {p.transform.position-pit.transform.position:F2} offered {offered}, climbed {went}, feet {Feet-pit.FloorY:F2})";
        }
        bool began=outs==5;hp.ConfigureState(1000,1000,false);
        Ok(began,$"Jump takes the player out from every corner and the middle ({outs} of 5{stuck})");
        var outside=pit.transform.InverseTransformPoint(p.transform.position);
        Ok(began && !fpc.Climbing && Feet>pit.FloorY-.15f && (Mathf.Abs(outside.x)>pit.half.x || Mathf.Abs(outside.z)>pit.half.y) && TrapAnchors.Walk(p.transform.position,pit.transform.parent.position,2),
            $"the climb takes the survivor out onto the rim, from where the room can be walked (feet {Feet:F2}, floor {pit.FloorY:F2})");
        // Down again: break off the stakes; from then on a fall costs only the fall.
        Put(new Vector3(top.x,pit.BottomY+.05f,top.z));
        foreach(var _ in Frames(3))yield return null;
        var stakes=pit.stakes.GetComponent<SpikePitStakes>();
        bool broke=stakes.Use(p);
        Ok(broke && pit.State==TrapState.Disabled,"someone in the open pit can break off the stakes (Disabled)");
        fpc.BeginClimb(pit.ladder,false);fpc.ClimbAxisOverride=1;
        for(float t=0;t<6 && fpc.Climbing;t+=Time.deltaTime)yield return null;
        fpc.ClimbAxisOverride=null;
        hits.Clear();
        Put(top+Vector3.up*.6f);
        foreach(var _ in Wait(2))yield return null;
        var again=hits.Where(h=>h.victim==hp).ToList();
        Ok(again.Count==1 && again[0].damage==pit.fallDamage,$"a second fall is a new event: one blow, the fall alone ({(again.Count>0?again[0].damage:0)})");
        fpc.BeginClimb(pit.ladder,false);fpc.ClimbAxisOverride=1;
        for(float t=0;t<6 && fpc.Climbing;t+=Time.deltaTime)yield return null;
        fpc.ClimbAxisOverride=null;
        Put(pit.ladder.TopExit+(pit.ladder.TopExit-pit.transform.position).normalized*1.5f);
        // Only a real reset closes it: not the player, and then a group laying a new cover.
        foreach(var _ in Wait(2))yield return null;
        Ok(pit.Open && pit.State==TrapState.Disabled,"left alone the opening stays open");
        bool refused=!pit.Repair("player",out var why2);
        bool covered=dir.CoverPit(pit,"Scavenger",out _);
        // Nobody is covered over: with someone at the bottom the cover is not laid.
        if(covered)
        {
            pit.Break("test");foreach(var _ in Frames(3))yield return null;
            Put(new Vector3(top.x,pit.BottomY+.05f,top.z));foreach(var _ in Frames(3))yield return null;
            Ok(!dir.CoverPit(pit,"Scavenger",out string why3) && pit.Open,$"a group does not lay the cover over someone below ({why3})");
            Put(pit.ladder.TopExit+(pit.ladder.TopExit-pit.transform.position).normalized*1.5f);foreach(var _ in Frames(3))yield return null;
            covered=dir.CoverPit(pit,"Scavenger",out _);
        }
        Ok(refused && covered && pit.State==TrapState.Reset && pit.coverHull.enabled && !pit.carve.enabled,$"the player cannot cover it ({why2}); its group lays a new cover over the cavity (Reset)");
        // The group's own cover is known to it; a creature that does not know is caught and the kill is the trap's.
        pit.threshold=TrapTuning.Live.weakCover;
        var known=Spawn("Scavenger",top);
        for(float t=0;t<1;t+=Time.deltaTime){known.transform.position=top;yield return null;}
        Ok(pit.Live,"a Scavenger stands on its own group's cover without bringing it down");
        Object.Destroy(known.gameObject);
        pit.owner="";
        string during=null;void Seen(Health h,int n){if(TrapDamage.Current!=null)during=TrapDamage.Current;}
        Health.AnyDamage+=Seen;
        var victim=Spawn("Scavenger",top+pit.transform.forward*.2f);
        foreach(var _ in Frames(2))yield return null;
        victim.Life.ConfigureState(20,20,false);
        for(float t=0;t<pit.crack+2.5f;t+=Time.deltaTime){if(pit.Live)victim.transform.position=top;yield return null;}
        Health.AnyDamage-=Seen;
        bool vk=TrapDamage.Last(victim.Life,out var vh);
        Ok(pit.State==TrapState.Exposed && victim.transform.position.y<pit.FloorY-1.5f && vk && vh.killed && vh.trapId==pit.id,$"an unaware Scavenger (32 kg) brings a weak cover down, falls and is killed by the stakes (trap {vh.trapId}, by {vh.triggeredBy})");
        Ok(during==pit.id && !TrapDamage.PlayerCredit(vh) && vh.triggeredBy!="player","the kill is attributed to the trap (TrapDamage.Current during the blow, kind \"trap\"), never to the player: no harvest credit");
        // A survivor climbs out; a heavy one snaps the stakes.
        dir.CoverPit(pit,"Scavenger",out _);pit.owner="";
        var hardy=Spawn("Hound",top);
        foreach(var _ in Frames(2))yield return null;
        hardy.Life.ConfigureState(400,400,false);
        int climbed=pit.Climbed;
        for(float t=0;t<pit.crack+8;t+=Time.deltaTime){if(pit.Live)hardy.transform.position=top;if(pit.Climbed>climbed)break;yield return null;}
        Ok(TrapDamage.Last(hardy.Life,out var hh) && hh.trapId==pit.id && !hardy.Life.IsDead && pit.Climbed>climbed && hardy.transform.position.y>pit.FloorY-.3f,$"a Hound that survives the fall climbs out by the broken wall ({pit.Climbed-climbed} climbed, at {hardy.transform.position.y-pit.FloorY:F2} m from the floor)");
        Object.Destroy(hardy.gameObject);
        dir.CoverPit(pit,"Scavenger",out _);pit.owner="";
        var brute=Spawn("Brute",top);
        foreach(var _ in Frames(2))yield return null;
        brute.Life.ConfigureState(4000,4000,false);
        for(float t=0;t<pit.crack+2.5f;t+=Time.deltaTime){if(pit.Live)brute.transform.position=top;yield return null;}
        Ok(pit.State==TrapState.Destroyed && pit.LastBy=="Brute","a Brute's weight snaps the stakes when it lands (Destroyed)");
        Object.Destroy(brute.gameObject);
        // A weighted thing dropped onto a cover brings it down from safety.
        dir.CoverPit(pit,"Scavenger",out _);pit.owner="";
        var weight=Object.Instantiate(def.worldPrefab,top+Vector3.up*.5f,Quaternion.identity).GetComponent<LootItem>();weight.SetData(def.Create());
        weight.quantity=Mathf.Max(1,Mathf.CeilToInt(pit.threshold/Mathf.Max(.1f,weight.weight*TrapWeight.ItemScale))+1);
        Put(pit.ladder.TopExit+(pit.ladder.TopExit-pit.transform.position).normalized*1.2f);
        foreach(var _ in Wait(pit.crack+2))yield return null;
        Ok(pit.State==TrapState.Exposed && pit.LastBy=="item",$"a heavy thing set down on a cover brings it down from the rim (by {pit.LastBy}, {weight.weight*weight.quantity*TrapWeight.ItemScale:F0} kg)");
        Object.Destroy(weight.gameObject);
        // The four states seen across both kinds.
        var states=new HashSet<TrapState>(wire.History.Concat(pit.History));
        Ok(new[]{TrapState.Triggered,TrapState.Exposed,TrapState.Disabled,TrapState.Destroyed,TrapState.Reset}.All(states.Contains),$"states reached: Armed (built), {string.Join(", ",states)}");

        // -- Persistence: the ledger, a rebuild from the same plan, and a night ------------------------------------------
        var exp=w.plan.expedition;
        var saved=dir.Placed.Where(t=>t).ToDictionary(t=>t.id,t=>t.State);
        string json=TrapLedger.Capture();
        int records=TrapLedger.Count;
        TrapLedger.Clear();TrapLedger.Restore(json);
        Ok(TrapLedger.Count==records && saved.All(kv=>TrapLedger.Get(kv.Key)?.State==kv.Value),$"the ledger round-trips through JSON ({records} records: id, tile, seed, state, charges, day, time)");
        DungeonGenerationDirector.RegenerateDungeon();
        KistaWorld.Live.plan.expedition=exp;
        foreach(var _ in Frames(12))yield return null;
        w=KistaWorld.Live;
        foreach(var den in w.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
        var rebuilt=dir.Placed.Where(t=>t).ToList();
        // A rebuild lays each room's clutter round whatever creatures stand there at the time (RoomClutter), so a room
        // trap's site can differ; within an expedition tiles are never rebuilt (the night below is the real case).
        var lost=saved.Keys.Where(k=>!rebuilt.Any(t=>t.id==k)).ToList();
        // A trap that sets itself again by its own timer may fire or re-arm in the frames between: for it the two are one.
        TrapState Settled(TrapMechanism t,TrapState s)=>t is TrapVariant && s==TrapState.Triggered?TrapState.Reset:s;
        foreach(var kv in saved)foreach(var t in rebuilt.Where(t=>t.id==kv.Key && t.State!=kv.Value))Data($"rebuilt {t.id}: was {kv.Value}, is {t.State}");
        bool same=saved.Where(kv=>!lost.Contains(kv.Key)).All(kv=>rebuilt.Count(t=>t.id==kv.Key)==1 && Settled(rebuilt.First(t=>t.id==kv.Key),rebuilt.First(t=>t.id==kv.Key).State)==Settled(rebuilt.First(t=>t.id==kv.Key),kv.Value));
        var pit2=rebuilt.OfType<SpikePit>().FirstOrDefault(x=>x.id==pit.id);var wire2=rebuilt.OfType<Tripwire>().FirstOrDefault(x=>x.id==wire.id);
        Ok(same && pit2 && wire2 && pit2.Open && pit2.carve.enabled && !pit2.Live && !wire2.Live && lost.Count==0,$"rebuilt from the same plan (re-entering the tiles), every trap comes back once in its saved state, the opened pit and tripped wire included: {string.Join(", ",rebuilt.Select(t=>t.id+" "+t.State))}{(lost.Count>0?$"; NOT rebuilt: {string.Join(",",lost)}":"")}");
        var before2=rebuilt.ToDictionary(t=>t.id,t=>t.State);
        int countBefore=rebuilt.Count;
        bool grew=w.Grow();
        foreach(var _ in Frames(12))yield return null;
        var night=dir.Placed.Where(t=>t).ToList();
        bool kept=before2.All(kv=>night.Count(t=>t.id==kv.Key)==1 && night.First(t=>t.id==kv.Key).State==kv.Value);
        bool navStill=!NavMesh.SamplePosition(pit2.transform.position,out var n2,.25f,NavMesh.AllAreas) || n2.position.y<pit2.FloorY-1;
        Ok(grew && kept && navStill,$"overnight the ruins grow, the old traps keep their states and are not rebuilt, the open pit stays a hole in the rebaked mesh; {night.Count-countBefore} new traps in the new tiles");
        Ok(TrapLedger.All.All(r=>r.day>=1 && !string.IsNullOrEmpty(r.tile)),"each record carries its tile identity, seed and the day it last changed");
        // -- Saved with the creatures (CreatureSave + TrapSave): a resume in the middle of the expedition --------------
        var savedStates=dir.Placed.Where(t=>t).ToDictionary(t=>t.id,t=>t.State);
        bool stored=TrapSave.Stored && TrapSave.Stores>0;
        string creatures=CreatureSave.Capture(w);
        int savedDay=w.plan.day;
        // Built again from the seed (a new expedition id: a fresh ledger), the same day, then the save laid over it.
        DungeonGenerationDirector.RegenerateDungeon();
        foreach(var _ in Frames(12))yield return null;
        w=KistaWorld.Live;
        while(w.plan.day<savedDay && w.Grow())foreach(var _ in Frames(12))yield return null;
        var fresh=dir.Placed.Where(t=>t).ToList();
        bool wasFresh=fresh.Where(t=>savedStates.ContainsKey(t.id)).All(t=>t.State==TrapState.Armed);
        var rep=CreatureSave.Restore(w,creatures);
        foreach(var _ in Frames(3))yield return null;
        var back=dir.Placed.Where(t=>t).ToList();
        var pit3=back.OfType<SpikePit>().FirstOrDefault(x=>x.id==pit.id);
        int match=back.Count(t=>savedStates.TryGetValue(t.id,out var s) && t.State==s),total=back.Count(t=>savedStates.ContainsKey(t.id));
        Ok(stored && wasFresh && rep.ok && rep.traps>0 && match==total && total>0 && pit3 && pit3.Open && pit3.carve.enabled,
            $"saved with the creatures: the trap ledger is stored on every change ({TrapSave.Stores} writes), and a world built again from the seed takes every trap's saved state back when the creature save is restored ({match} of {total} traps; creature save: {rep}; the opened pit open again){string.Concat(back.Where(t=>savedStates.TryGetValue(t.id,out var s) && t.State!=s).Select(t=>"; DIFFERS "+t.id+" "+t.State+" saved "+savedStates[t.id]))}");
    }
}
