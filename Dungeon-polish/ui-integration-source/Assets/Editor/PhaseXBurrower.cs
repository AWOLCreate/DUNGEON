using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 11 (sections 38, 40, 41): the Burrower in a generated Hollowdeep, in Play Mode.
//   xw run PhaseXBurrower.Run
[InitializeOnLoad]
public static class PhaseXBurrower
{
    const string Key="PhaseX.burrower";
    static int count,errors,frames,felt,quietFrames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static MonsterDefinition def;
    static MonsterBrain beast;
    static Burrower habits;
    static GroundSense feet;
    static BurrowHole[] holes;
    static BurrowHole far;
    static Vector3 spot,still;
    static bool sawUnder,hiddenUnder,warnedFirst;
    static readonly HashSet<string> moves=new();
    static PhaseXBurrower(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetString(Key,"run");
        SessionState.SetInt("Kista.Seed",7);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(SessionState.GetString(Key,"")=="run")
        {
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXBurrower.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            SessionState.SetString(Key,"steps");frames=0;
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;StatusTuning.Live.enabled=true;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");EditorApplication.Exit(code);}
    static void Put(Vector3 p)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=p+Vector3.up*.05f;cc.enabled=true;
        Physics.SyncTransforms();
    }
    static Vector3 Ground(Vector3 at){return UnityEngine.AI.NavMesh.SamplePosition(at,out var hit,2.5f,UnityEngine.AI.NavMesh.AllAreas)?hit.position:at;}
    static float Flat(Vector3 v){v.y=0;return v.magnitude;}
    static HollowdeepWorks Works=>HollowdeepWorks.Live;
    static Transform Bone(string n)=>beast.visual.GetComponentsInChildren<Transform>(true).First(t=>t.name==n);
    static void Quiet()
    {
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(m!=beast)Object.DestroyImmediate(m.gameObject);
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))Object.DestroyImmediate(h.gameObject);
    }
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();
        def=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Burrower");
        Time.captureFramerate=30;
        StatusTuning.Live.enabled=false;
        steps.Enqueue(("furnish",()=>frames>3,5));
        steps.Enqueue(("warrens",()=>{
            if(Works.Warrens.Count==0 && world.plan.day<4){world.Grow();frames=0;return false;}
            return frames>3;},40));
        steps.Enqueue(("validate",()=>{
            var w=Works.Warrens.FirstOrDefault();
            Ok(Works.Warrens.Count>0 && w.holes.Length>=3,$"Burrower warrens are dug ({Works.Warrens.Count} by day {world.plan.day}, {w.holes?.Length} mouths in the first)");
            holes=w.holes;
            var rooms=holes.Select(h=>h.room).Distinct().ToList();
            bool linked=rooms.All(k=>k==w.room || world.plan.ways.Any(x=>(x.a==w.room && x.b==k) || (x.b==w.room && x.a==k)));
            Ok(rooms.Count>=2 && linked,$"its mouths are in its own chamber and the chambers one passage away ({string.Join(",",rooms)})");
            bool walk=holes.All(a=>holes.All(b=>{
                var path=new UnityEngine.AI.NavMeshPath();
                return UnityEngine.AI.NavMesh.CalculatePath(Ground(a.Mouth),Ground(b.Mouth),UnityEngine.AI.NavMesh.AllAreas,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;}));
            Ok(walk,"every mouth can be walked to from every other: a tunnel never goes where feet could not");
            Ok(holes.All(h=>!Physics.CheckCapsule(h.Mouth+Vector3.up*(def.radius+.1f),h.Mouth+Vector3.up*(def.height-def.radius),def.radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)),
                "every mouth is open floor with room for the Burrower to stand");
            Quiet();
            Put(world.Rooms[0].position);
            beast=Object.Instantiate(def.prefab,holes[0].Mouth,Quaternion.identity,world.transform).GetComponent<MonsterBrain>();
            habits=beast.GetComponent<Burrower>();feet=beast.GetComponent<GroundSense>();
            Ok(beast && habits && feet && beast.data.tribe==Tribe.Burrower,"a Burrower waits at its burrow");
            return true;},2));
        steps.Enqueue(("settle",()=>frames>20,25));
        steps.Enqueue(("network",()=>{Ok(habits.Network==holes[0].network,"it knows its own network of mouths");return true;},2));
        // ---- Hunting by feel ----
        steps.Enqueue(("blind",()=>{
            life.Invulnerable=true;
            spot=Ground(beast.transform.position+beast.transform.forward*5);
            Put(spot);me.transform.rotation=Quaternion.LookRotation(beast.transform.position-spot);
            return true;},2));
        steps.Enqueue(("unseen",()=>frames>30*3,30*3+2));
        steps.Enqueue(("blinded",()=>{
            Ok(!beast.Target && !beast.Seen && def.sight<3,$"five metres off, standing still in plain view, the player goes unnoticed ({beast.State})");
            felt=feet.Felt;
            return true;},2));
        steps.Enqueue(("footfall",()=>{
            if(frames%12==0)Stimulus.Emit(me.transform.position,me.transform,NoiseKind.Sprint);
            return beast.Target==life;},30*4));
        steps.Enqueue(("felt",()=>{
            Ok(beast.Target==life && feet.Felt>felt,$"running near it is felt through the floor, and it takes the runner as its quarry ({beast.State}, seen {beast.Seen})");
            // Stand still somewhere else: it follows the last footfall, then loses the trail.
            still=Enumerable.Range(0,12).Select(k=>Ground(spot+Quaternion.Euler(0,k*30,0)*Vector3.forward*6.5f)).Where(p=>Mathf.Abs(p.y-spot.y)<.6f).OrderByDescending(p=>Mathf.Min(Flat(p-beast.transform.position),Flat(p-beast.LastKnown))).First();
            Put(still);
            quietFrames=0;
            return true;},2));
        steps.Enqueue(("lose",()=>{quietFrames++;if(frames%30==0)Debug.Log($"X trace lose {beast.State} target {(beast.Target?beast.Target.name:"-")} seen {beast.Seen} gap {Flat(me.transform.position-beast.transform.position):0.00} to last {Flat(beast.LastKnown-beast.transform.position):0.00} felt {feet.Felt}");return beast.Target!=life || beast.State is HuntState.Search or HuntState.Return or HuntState.Idle;},30*16));
        steps.Enqueue(("lost",()=>{
            Ok(beast.Target!=life || beast.State is HuntState.Search or HuntState.Return or HuntState.Idle,$"once the player stands still away from the last footfall, it loses them ({beast.State} after {quietFrames/30f:0.0} s)");
            return true;},2));
        steps.Enqueue(("home",()=>{
            if(beast.State!=HuntState.Idle && frames<30*14)return false;
            // Back at a mouth for the tunnel test.
            beast.transform.position=holes[0].Mouth;Physics.SyncTransforms();
            return true;},30*15));
        // ---- Tunnelling ----
        steps.Enqueue(("far",()=>{
            far=holes.Skip(1).OrderByDescending(h=>Flat(h.Mouth-holes[0].Mouth)).First();
            var side=Vector3.Cross(Vector3.up,Vector3.ProjectOnPlane(far.Mouth-holes[0].Mouth,Vector3.up).normalized);
            spot=Ground(far.Mouth+side*2.2f);
            Put(spot);
            Tremor.Emit(spot,40,me.transform);
            sawUnder=hiddenUnder=warnedFirst=false;
            return true;},2));
        steps.Enqueue(("sink",()=>habits.Burrows>0,30*4));
        steps.Enqueue(("under",()=>{
            if(habits.Now==Burrower.Phase.Under){sawUnder=true;hiddenUnder|=!beast.visual.activeSelf && beast.Life.Invulnerable && !beast.GetComponent<CapsuleCollider>().enabled;}
            if(habits.Warnings>0 && habits.Emerges==0)warnedFirst=true;
            return habits.Emerges>0;},30*15));
        steps.Enqueue(("emerged",()=>{
            Ok(habits.Burrows>0 && sawUnder,$"felt from far off, it digs down into its burrow ({Flat(far.Mouth-holes[0].Mouth):0.0} m to the far mouth)");
            Ok(hiddenUnder,"underground it cannot be seen, struck or collided with");
            Ok(warnedFirst,"before it breaks out, the mouth stirs: dust, digging and a tremor");
            Ok(habits.Exit==far && Flat(beast.transform.position-far.Mouth)<.6f,"it comes up at the mouth nearest the disturbance");
            Ok(beast.visual.activeSelf && !beast.Life.Invulnerable && beast.enabled,"and is solid and hunting again");
            return true;},2));
        steps.Enqueue(("erupt",()=>{if(beast.Strike!=null)moves.Add(beast.Strike.id);if(frames%15==0)Debug.Log($"X trace {beast.State} target {(beast.Target?beast.Target.name:"-")} seen {beast.Seen} gap {Flat(me.transform.position-beast.transform.position):0.00} erupt weight {beast.data.attacks.First(a=>a.id=="Erupt").weight} strike {beast.Strike?.id}");return habits.Erupts>0;},30*6));
        steps.Enqueue(("erupted",()=>{
            Ok(habits.Erupts>0 && beast.Target==life,$"its first blow out of the ground is the eruption ambush ({string.Join(",",moves)})");
            return true;},2));
        steps.Enqueue(("fight",()=>{
            if(beast.Strike!=null)moves.Add(beast.Strike.id);
            if(frames%60==0 && Flat(me.transform.position-beast.transform.position)>3)Put(Ground(beast.transform.position+beast.transform.forward*1.6f));
            return moves.Count>=3;},30*40));
        steps.Enqueue(("fought",()=>{
            Ok(moves.Count>=3,$"it fights with several blows ({string.Join(", ",moves)})");
            Ok(def.attacks.Any(a=>a.id=="Spring" && a.advance>3) && def.attacks.Any(a=>a.id=="Erupt" && !a.blockable && a.weight==0),"a leaping spring, and an unblockable eruption only offered out of the ground");
            return true;},2));
        // ---- Frills ----
        steps.Enqueue(("frill",()=>{
            Put(world.Rooms[0].position);
            float before=beast.data.groundSense;
            var fl=Bone("FrillL").position;var at=fl+(beast.transform.InverseTransformPoint(fl).x>=0?beast.transform.right:-beast.transform.right)*.14f+beast.transform.up*.1f;
            beast.Life.ReceiveHit(new CombatImpact(me.transform,at,"Test","Slash",20,0,0,null,Vector3.down,BodyPart.Joint,1));
            Ok(habits.frills[0] && !habits.frills[1],$"a solid cut snaps off a sensory frill ({habits.frillDamage[0]:0} damage)");
            Ok(Mathf.Approximately(beast.data.groundSense,before*.5f) && Mathf.Approximately(def.groundSense,2.6f),$"each lost frill halves what it feels ({before:0.0} to {beast.data.groundSense:0.0}); other Burrowers are untouched");
            Ok(Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Any(l=>l.GetData()?.definition?.id=="hollowdeep.burrower.frill"),"the frill falls where it can be picked up");
            Ok(def.Rule(BodyPart.Joint).health>1.4f && def.Rule(BodyPart.Head).health>1.2f,"its frills and head are its soft places");
            return true;},2));
        steps.Enqueue(("hidden",()=>frames>3,5));
        steps.Enqueue(("shown",()=>{Ok(Bone("FrillL").localScale==Vector3.zero && Bone("FrillR").localScale!=Vector3.zero,"the lost frill is gone from its head");return true;},2));
        // ---- Death, carving ----
        steps.Enqueue(("kill",()=>{beast.Life.ReceiveHit(new CombatImpact(me.transform,beast.transform.position+Vector3.up*.6f,"Test","Slash",9999,0,0,null,Vector3.forward,BodyPart.Body,1));return true;},2));
        steps.Enqueue(("down",()=>beast.GetComponent<Carvable>().CanCarve,30*6));
        steps.Enqueue(("dead",()=>{
            Ok(beast.State==HuntState.Dead && beast.GetComponent<Carvable>().CanCarve,"dead, it lies where it fell and can be carved");
            Ok(def.harvest.Any(h=>h.guaranteed && h.item.id=="hollowdeep.burrower.hide") && def.harvest.Any(h=>h.item.id=="hollowdeep.burrower.claw") && def.harvest.Any(h=>h.item.id=="hollowdeep.burrower.frill"),
                "carving gives hide, with a chance of claws and a frill");
            Ok(StatusTuning.Live.resist.Count(r=>r.tribe==Tribe.Burrower)>=2 && KinTuning.Live.Of(Tribe.Burrower,Tribe.Scavenger)==Relation.Predator,"it has its own resistances and preys on Scavengers");
            life.Invulnerable=false;
            return true;},2));
    }
}
