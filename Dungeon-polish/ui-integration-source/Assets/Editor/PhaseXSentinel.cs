using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 12 (section 42): the Foundry Sentinel over an engine puzzle in a generated Hollowdeep, in Play Mode.
//   xw run PhaseXSentinel.Run
[InitializeOnLoad]
public static class PhaseXSentinel
{
    const string Key="PhaseX.sentinel";
    static int count,errors,frames,wakes;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static Inventory bag;
    static MonsterDefinition def;
    static MonsterBrain guard;
    static Sentinel habits;
    static HollowdeepWorks.Puzzle works;
    static Vector3 postAt;
    static Quaternion postFacing;
    static bool investigated;
    static readonly HashSet<string> moves=new();
    static PhaseXSentinel(){EditorApplication.update+=Tick;}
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
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXSentinel.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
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
    static float Flat(Vector3 v){v.y=0;return v.magnitude;}
    static HollowdeepWorks Works=>HollowdeepWorks.Live;
    static Transform Bone(string n)=>guard.visual.GetComponentsInChildren<Transform>(true).First(t=>t.name==n);
    static void Quiet()
    {
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(m!=guard)Object.DestroyImmediate(m.gameObject);
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))Object.DestroyImmediate(h.gameObject);
    }
    // A spot in front of the Sentinel, on its own level, with a clear line to it.
    static Vector3 Front(float distance)
    {
        var fwd=Vector3.ProjectOnPlane(guard.transform.forward,Vector3.up).normalized;
        foreach(float a in new[]{0f,20,-20,40,-40,60,-60,90,-90})
        {
            var p=guard.transform.position+Quaternion.Euler(0,a,0)*fwd*distance;
            if(!UnityEngine.AI.NavMesh.SamplePosition(p,out var h,.8f,UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(h.position.y-guard.transform.position.y)>.5f)continue;
            if(guard.Clear(h.position+Vector3.up*.84f,me.transform))return h.position;
        }
        return guard.transform.position+fwd*distance;
    }
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();bag=me.GetComponent<Inventory>();
        def=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Sentinel");
        Time.captureFramerate=30;
        steps.Enqueue(("furnish",()=>frames>3,5));
        steps.Enqueue(("posts",()=>{
            if(Works.Sentinels.Count==0 && world.plan.day<4){world.Grow();frames=0;return false;}
            return frames>3;},40));
        steps.Enqueue(("posted",()=>{
            var s=Works.Sentinels.FirstOrDefault();
            Ok(Works.Sentinels.Count>0 && Works.Sentinels.Count<=Works.Puzzles.Count,$"each engine puzzle has a Sentinel at its post ({Works.Sentinels.Count} for {Works.Puzzles.Count} by day {world.plan.day})");
            works=s.works;
            var mid=(works.engine.transform.position+works.lever.transform.position)*.5f;
            postAt=s.post.transform.position;postFacing=s.post.transform.rotation;
            Ok(Works.RoomAt(postAt)==works.outside && Flat(postAt-mid)<6,$"it stands by the engine and lever, in the room the foundry door opens off ({Flat(postAt-mid):0.0} m)");
            Quiet();
            Put(world.Rooms[0].position);
            guard=Object.Instantiate(def.prefab,postAt,postFacing,world.transform).GetComponent<MonsterBrain>();
            habits=guard.GetComponent<Sentinel>();
            Ok(guard && habits && guard.data.tribe==Tribe.Sentinel,"a Foundry Sentinel stands at the post");
            return true;},2));
        steps.Enqueue(("settle",()=>frames>20,25));
        steps.Enqueue(("dormant",()=>{
            Ok(habits.Dormant && !guard.enabled && habits.Wakes==0,"it starts dormant: still, its fire banked");
            Ok(habits.guarded.Contains(works.engine) && habits.guarded.Contains(works.lever) && habits.route.Count>=2,$"it guards the engine and lever and has a round to walk ({habits.guarded.Count} things, {habits.route.Count} stops)");
            life.Invulnerable=true;
            Put(Front(5));me.transform.rotation=Quaternion.LookRotation(guard.transform.position-me.transform.position);
            return true;},2));
        steps.Enqueue(("ignored",()=>frames>30*3,30*3+2));
        steps.Enqueue(("unwoken",()=>{
            Ok(habits.Dormant && habits.Wakes==0,"someone merely standing about does not rouse it");
            return true;},2));
        // ---- Tampering ----
        steps.Enqueue(("tamper",()=>{
            var data=works.cog.GetComponent<LootItem>().GetData();
            bag.AddItem(data);Object.DestroyImmediate(works.cog);
            var e=works.engine.transform.position;
            var away=Vector3.ProjectOnPlane(world.Rooms[works.outside].position-e,Vector3.up).normalized;
            Put(e+away*1.4f);me.transform.rotation=Quaternion.LookRotation(-away);
            Ok(works.engine.Use(me) && works.engine.Powered,"the player fits the cog to the engine it guards");
            return true;},2));
        steps.Enqueue(("wake",()=>!habits.Dormant,30*4));
        steps.Enqueue(("woken",()=>{
            Ok(habits.Wakes==1 && !habits.Dormant && guard.enabled,$"working the engine wakes it ({habits.LastAlarm})");
            Ok(habits.LastAlarm.StartsWith("Tampered"),"it knows which machine was touched");
            return true;},2));
        steps.Enqueue(("investigate",()=>{
            investigated|=guard.State==HuntState.Investigate;
            return guard.Target==life;},30*10));
        steps.Enqueue(("found",()=>{
            Ok(investigated || guard.Target==life,$"it goes to the engine to see ({(investigated?"investigated":"went straight for them")})");
            Ok(guard.Target==life,"and takes the one standing at it for an intruder");
            return true;},2));
        // ---- Combat ----
        steps.Enqueue(("fight",()=>{
            if(guard.Strike!=null)moves.Add(guard.Strike.id);
            if(frames%60==0 && Flat(me.transform.position-guard.transform.position)>3.2f)Put(Front(1.9f));
            return moves.Count>=3 && habits.VentHits>0 && !guard.Committed;},30*90));
        steps.Enqueue(("fought",()=>{
            Ok(moves.Count>=3,$"it fights with several blows ({string.Join(", ",moves)})");
            Ok(def.attacks.Any(a=>a.id=="Hammerfall") && def.attacks.Any(a=>a.id=="ArmSweep") && def.attacks.Any(a=>a.id=="Slam" && !a.blockable && a.radius>1.5f)
               && def.attacks.Any(a=>a.id=="Bulwark" && a.armor>=90 && a.armorFrom==0) && def.attacks.Any(a=>a.id=="Vent" && !a.blockable && a.reach<3) && def.attacks.Any(a=>a.id=="Advance" && a.advance>4 && a.armor>0),
                "an overhead hammer blow, a sweeping arm, a braced guard, a ground slam, a short fire vent and a committed advance");
            Ok(habits.VentHits>0 && habits.Burns==habits.VentHits,$"its fire vent sets a player it reaches burning ({habits.VentHits} vent hits, {habits.Burns} burns)");
            return true;},2));
        // ---- Plates ----
        steps.Enqueue(("plate",()=>{
            Put(world.Rooms[0].position);
            var v=guard.GetComponent<MonsterVolumes>();
            int regions=v.Regions;
            var c=habits.Centre(0);
            for(int k=0;k<3;k++)guard.Life.ReceiveHit(new CombatImpact(me.transform,c,"Test","Crush",30,1,0,null,-guard.transform.forward,BodyPart.Plate,1));
            Ok(habits.broken[0] && !habits.broken[1],$"heavy blows tear the breast plate away ({habits.damage[0]:0} damage)");
            Ok(habits.Shed.Count==1 && habits.Shed[0] && habits.Shed[0].GetData().definition.id=="hollowdeep.sentinel.plate","the plate falls where it can be picked up");
            Ok(v.Regions==regions+1 && v.PartAt(v.Regions-1)==BodyPart.Gap && v.GapsOpen,"behind it the furnace core is bared: a new weak region");
            Ok(def.Rule(BodyPart.Gap).health>5*def.Rule(BodyPart.Plate).health,"the core takes far more than the plating");
            return true;},2));
        steps.Enqueue(("shown",()=>frames>3,5));
        steps.Enqueue(("bare",()=>{Ok(Bone("PlateC").localScale==Vector3.zero && Bone("PlateL").localScale!=Vector3.zero,"the torn plate is gone from its chest; the pauldrons remain");return true;},2));
        // ---- Back to its post ----
        steps.Enqueue(("rest",()=>habits.Rests>0,30*90));
        steps.Enqueue(("rested",()=>{
            Ok(habits.Rests>0 && habits.Dormant && Flat(guard.transform.position-postAt)<1.2f,$"with nobody left to find, it walks its round and returns to its post to rest ({habits.Stops} stops, {Flat(guard.transform.position-postAt):0.0} m from the post)");
            Ok(habits.Stops>0,"it walked part of its round first");
            wakes=habits.Wakes;
            Put(guard.transform.position+guard.transform.forward*1.6f);
            return true;},2));
        steps.Enqueue(("touch",()=>!habits.Dormant,30*4));
        steps.Enqueue(("touched",()=>{
            Ok(habits.Wakes==wakes+1 && habits.LastAlarm=="Touched","walking right up to it wakes it");
            return true;},2));
        steps.Enqueue(("seize",()=>guard.Target==life,30*4));
        steps.Enqueue(("seized",()=>{Ok(guard.Target==life,"and it turns on whoever is there");return true;},2));
        // ---- Death ----
        steps.Enqueue(("kill",()=>{guard.Life.ReceiveHit(new CombatImpact(me.transform,guard.transform.position+Vector3.up,"Test","Slash",9999,0,0,null,Vector3.forward,BodyPart.Body,1));return true;},2));
        steps.Enqueue(("down",()=>guard.GetComponent<Carvable>().CanCarve,30*6));
        steps.Enqueue(("dead",()=>{
            Ok(guard.State==HuntState.Dead && guard.GetComponent<Carvable>().CanCarve,"destroyed, it can be stripped for parts");
            Ok(def.harvest.Any(h=>h.guaranteed && h.item.id=="hollowdeep.sentinel.fittings") && def.harvest.Any(h=>h.item.id=="hollowdeep.sentinel.core") && def.harvest.Any(h=>h.item.id=="hollowdeep.sentinel.plate"),
                "stripping it gives brass fittings, with a chance of plate and its furnace core");
            Ok(StatusTuning.Live.resist.Any(r=>r.tribe==Tribe.Sentinel && r.kind==StatusKind.Bleeding && r.keep==0) && StatusTuning.Live.resist.Any(r=>r.tribe==Tribe.Sentinel && r.kind==StatusKind.Shocked && r.keep>1),
                "a construct does not bleed or sicken, and lightning bites it harder");
            life.Invulnerable=false;
            return true;},2));
    }
}
