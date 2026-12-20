using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 10 (sections 38, 39, 41): the Crystalback in a generated Hollowdeep, in Play Mode.
//   xw run PhaseXCrystalback.Run
[InitializeOnLoad]
public static class PhaseXCrystalback
{
    const string Key="PhaseX.crystalback";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static MonsterDefinition def;
    static MonsterBrain beast;
    static Crystalback habits;
    static GroundSense feet;
    static int room,felt,tremors;
    static float hpBefore;
    static readonly HashSet<string> moves=new();
    static PhaseXCrystalback(){EditorApplication.update+=Tick;}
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
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXCrystalback.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            SessionState.SetString(Key,"steps");frames=0;
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");EditorApplication.Exit(code);}
    static void Put(Vector3 p)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=p+Vector3.up*.05f;cc.enabled=true;
        Physics.SyncTransforms();
    }
    static HollowdeepWorks Works=>HollowdeepWorks.Live;
    static Transform Bone(string n)=>beast.visual.GetComponentsInChildren<Transform>().First(t=>t.name==n);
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
        def=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Crystalback");
        Time.captureFramerate=30;
        steps.Enqueue(("furnish",()=>frames>3,5));
        steps.Enqueue(("dens",()=>{
            if(Works.Lairs.Count==0 && world.plan.day<3){world.Grow();frames=0;return false;}
            return frames>3;},30));
        steps.Enqueue(("spawn",()=>{
            var lair=Works.Lairs.FirstOrDefault();
            Ok(Works.Lairs.Count>0 && Works.Lairs.All(l=>world.deposits.Count(d=>d.room==l.room)>=2),$"Crystalback dens are set by rich seams ({Works.Lairs.Count} by day {world.plan.day})");
            room=lair.den?lair.room:world.deposits.GroupBy(d=>d.room).OrderByDescending(g=>g.Count()).First().Key;
            Quiet();
            Put(world.Rooms[0].position);
            var r=world.Rooms[room];
            HuntSpawner.Space(r.position,def.radius,def.height,out var spot);
            beast=Object.Instantiate(def.prefab,spot,Quaternion.identity,world.transform).GetComponent<MonsterBrain>();
            habits=beast.GetComponent<Crystalback>();feet=beast.GetComponent<GroundSense>();
            Ok(beast && habits && feet && beast.data.tribe==Tribe.Crystalback,"a Crystalback stands in the seam chamber");
            return true;},2));
        steps.Enqueue(("settle",()=>frames>20,25));
        steps.Enqueue(("home",()=>{
            Ok(habits.Home && (beast.Origin-habits.Home.transform.position).magnitude<beast.Size+2.5f,$"it makes its home beside a deposit ({(habits.Home?habits.Home.name:"none")})");
            return true;},2));
        steps.Enqueue(("graze",()=>habits.Grazes>0,30*30));
        steps.Enqueue(("grazed",()=>{Ok(habits.Grazes>0,$"left alone, it grazes on the seam ({habits.Grazes})");felt=feet.Felt;return true;},2));
        // ---- Vibration ----
        steps.Enqueue(("quiet things",()=>{
            var near=beast.transform.position+beast.transform.right*4;
            Stimulus.Emit(near,me.transform,NoiseKind.Sneak);Stimulus.Emit(near,me.transform,NoiseKind.Whisper);Stimulus.Emit(near,me.transform,NoiseKind.Magic);
            Ok(feet.Felt==felt,"a sneaking step, a whisper and a spell put nothing into the rock");
            var from=beast.transform.position+Vector3.right*9;
            float level=GroundShake.Reach(from,40,beast.transform.position,1.3f),above=GroundShake.Reach(from+Vector3.up*9,40,beast.transform.position,1.3f);
            Ok(level>0 && above<level*.2f,$"a blow on a level nine metres above barely reaches its feet ({above:0.00} against {level:0.00})");
            var ways=world.plan.ways.First(w=>w.a==room || w.b==room);int next=ways.a==room?ways.b:ways.a;
            Ok(GroundShake.Link(world.Rooms[room].position,world.Rooms[room].position)==1 && GroundShake.Link(world.Rooms[room].position,world.Rooms[next].position)<1,"each room the vibration crosses weakens it");
            float rock=GroundShake.Reach(from,40,beast.transform.position,1.3f),deaf=GroundShake.Reach(from,40,beast.transform.position,0);
            Ok(rock>0 && deaf==0,"a creature without ground sense feels none of it");
            return true;},2));
        steps.Enqueue(("mining",()=>{
            var r=world.Rooms[room];
            var at=beast.transform.position+Vector3.ProjectOnPlane(r.position-beast.transform.position,Vector3.up).normalized*7;
            if(!UnityEngine.AI.NavMesh.SamplePosition(at,out var hit,3,UnityEngine.AI.NavMesh.AllAreas))at=r.position;else at=hit.position;
            Tremor.Emit(at,46,null);
            Ok(feet.Felt>felt && (beast.State==HuntState.Listen || beast.State==HuntState.Investigate) && (beast.HeardAt-at).magnitude<3,$"mining nearby is felt through its feet and it turns to it ({beast.State})");
            return true;},2));
        steps.Enqueue(("investigate",()=>beast.State==HuntState.Investigate || beast.State==HuntState.Search,30*8));
        steps.Enqueue(("investigated",()=>{Ok(beast.State==HuntState.Investigate || beast.State==HuntState.Search || beast.Searches>0,$"it goes to look ({beast.State})");return true;},2));
        // ---- Territory and combat ----
        // Let it settle back on its seam first: a creature already hunting something does not stop to warn.
        steps.Enqueue(("calm",()=>beast.State is HuntState.Idle or HuntState.Patrol && (beast.transform.position-beast.Origin).magnitude<2.5f,30*30));
        steps.Enqueue(("intrude",()=>{
            life.Invulnerable=true;
            // Step into view: in front of it, on its ground, but outside the range at which it charges without warning.
            // Its eyes look over the seam it grazes, so take the nearest bearing to its front with a clear view and floor at the same level.
            var fwd=Vector3.ProjectOnPlane(beast.transform.forward,Vector3.up).normalized;
            var toward=fwd;var at=beast.transform.position+fwd*4.6f;
            foreach(float a in new[]{0f,20,-20,40,-40,60,-60,80,-80})
            {
                var d=Quaternion.Euler(0,a,0)*fwd;var p=beast.transform.position+d*4.6f;
                if(!UnityEngine.AI.NavMesh.SamplePosition(p,out var h,.8f,UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(h.position.y-beast.transform.position.y)>.5f)continue;
                if(!beast.Clear(h.position+Vector3.up*.84f,me.transform) || (h.position-beast.Origin).magnitude>def.territory-.5f)continue;
                toward=d;at=h.position;break;
            }
            Put(at);me.transform.rotation=Quaternion.LookRotation(-toward);
            tremors=Tremor.Count;
            return true;},2));
        steps.Enqueue(("warn",()=>{me.GetComponent<CharacterController>().Move(me.transform.right*((frames/30)%2==0?.04f:-.04f));if(frames%30==0)Debug.Log($"X trace warn {beast.State} target {(beast.Target?beast.Target.name:"-")} seen {beast.Seen} gap {(me.transform.position-beast.transform.position).magnitude:0.00} from home {(me.transform.position-beast.Origin).magnitude:0.00} dy {me.transform.position.y-beast.transform.position.y:0.00} sight {beast.SightNow:0.0} clear {beast.Clear(me.transform.position+Vector3.up*.84f,me.transform)} angle {Vector3.Angle(beast.transform.forward,Vector3.ProjectOnPlane(me.transform.position-beast.transform.position,Vector3.up)):0} block {(Physics.Linecast(beast.transform.position+Vector3.up*def.height*.73f,me.transform.position+Vector3.up*.84f,out var bh,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?bh.collider.name+"/"+bh.collider.transform.parent?.name:"-")}");return beast.Warnings>0 || beast.Committed;},30*12));
        steps.Enqueue(("warned",()=>{Ok(beast.Warnings>0,$"an intruder on its seam is warned off first ({beast.Warnings})");return true;},2));
        steps.Enqueue(("fight",()=>{
            if(beast.Strike!=null)moves.Add(beast.Strike.id);
            // Keep within its reach: retreat a little each time it closes so the charge comes up too.
            return moves.Count>=3;},30*45));
        steps.Enqueue(("fought",()=>{
            Ok(beast.Target==life && beast.attempts>0,$"it fights for its seam: {beast.attempts} blows ({string.Join(", ",moves)})");
            Ok(moves.Count>=2,"more than one kind of blow");
            Ok(def.attacks.Any(a=>a.id=="Charge" && a.armor>0 && a.advance>5 && !a.blockable) && def.attacks.Any(a=>a.id=="Quake" && a.defense==Defense.None) && def.attacks.Any(a=>a.id=="Bristle" && a.armorFrom==0),
                "a committed charge, an unblockable ground quake and an armoured bristle stance");
            return true;},2));
        // ---- Crystal armour ----
        steps.Enqueue(("break",()=>{
            Put(world.Rooms[0].position);
            var cluster=Bone("Crystal2").position+beast.transform.up*.2f;
            int before=beast.GetComponent<MonsterVolumes>().Regions;
            hpBefore=beast.Life.CurrentHealth;
            for(int k=0;k<2;k++)beast.Life.ReceiveHit(new CombatImpact(me.transform,cluster,"Test","Slash",28,1,0,null,Vector3.down,BodyPart.Plate,1));
            Ok(habits.broken[2] && habits.Broken==1,$"heavy blows on the ridge snap a crystal cluster off ({habits.damage[2]:0} damage)");
            Ok(habits.Shed.Count==1 && habits.Shed[0] && habits.Shed[0].GetData().definition.id=="hollowdeep.crystal.fragment","the cluster falls as a Crystal Fragment that can be picked up");
            var v=beast.GetComponent<MonsterVolumes>();
            Ok(v.Regions==before+1 && v.GapsOpen && v.PartAt(v.Regions-1)==BodyPart.Gap,"under it the hide is exposed: a new weak region");
            Ok(def.Rule(BodyPart.Gap).health>2*def.Rule(BodyPart.Plate).health && def.Rule(BodyPart.Joint).health>1.5f,"exposed hide and the throat gland take far more than the armour");
            return true;},2));
        steps.Enqueue(("hidden",()=>frames>3,5));
        steps.Enqueue(("shown",()=>{Ok(Bone("Crystal2").localScale==Vector3.zero && Bone("Crystal1").localScale!=Vector3.zero,"the broken cluster is gone from the body, the others remain");return true;},2));
        // ---- Retreat, death, carving ----
        steps.Enqueue(("wound",()=>{
            Put(beast.transform.position+beast.transform.forward*3);
            int deal=beast.Life.CurrentHealth-Mathf.FloorToInt(beast.Life.maxHealth*.18f);
            beast.Life.ReceiveHit(new CombatImpact(me.transform,beast.transform.position+Vector3.up,"Test","Slash",deal,0,0,null,Vector3.forward,BodyPart.Body,1));
            return true;},2));
        steps.Enqueue(("flee",()=>beast.Fled || beast.State==HuntState.Flee,30*8));
        steps.Enqueue(("fled",()=>{Ok(beast.Fled || beast.State==HuntState.Flee,$"badly hurt, it breaks off and retreats ({beast.State}, {beast.Life.CurrentHealth} hp)");return true;},2));
        steps.Enqueue(("kill",()=>{beast.Life.ReceiveHit(new CombatImpact(me.transform,beast.transform.position+Vector3.up,"Test","Slash",9999,0,0,null,Vector3.forward,BodyPart.Body,1));return true;},2));
        steps.Enqueue(("down",()=>beast.GetComponent<Carvable>().CanCarve,30*6));
        steps.Enqueue(("dead",()=>{
            Ok(beast.State==HuntState.Dead && beast.GetComponent<Carvable>().CanCarve,"dead, it lies where it fell and can be carved");
            Ok(def.harvest.Any(h=>h.guaranteed && h.item.id=="hollowdeep.crystalback.scale") && def.harvest.Any(h=>h.item.id=="hollowdeep.resonant.core") && def.harvest.Any(h=>h.item.id=="hollowdeep.crystalback.horn"),
                "carving gives scales, with a chance of horn, fragments and the resonant core");
            Ok(StatusTuning.Live.resist.Count(r=>r.tribe==Tribe.Crystalback)>=3 && KinTuning.Live.Of(Tribe.Crystalback,Tribe.Hound)==Relation.Territorial,"it has its own status resistances and drives other creatures off its ground");
            life.Invulnerable=false;
            return true;},2));
    }
}
