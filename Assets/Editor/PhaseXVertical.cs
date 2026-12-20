using System;
using System.Collections.Generic;
using System.Linq;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 5: ladders and lifts, driven in Play Mode on a generated Hollowdeep level.
//   xw run PhaseXVertical.Run XW05-Vertical
[InitializeOnLoad]
public static class PhaseXVertical
{
    const string Key="PhaseX.vertical";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static Action Note; // set once the lift is chosen: lift state and what stands under the cage, logged on a timeout
    static PhaseXVertical(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}

    public static void Run()
    {
        // A seed whose first day has a lift shaft and a platform room.
        var mines=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/World/Hollowdeep.asset");
        int pick=-1;
        for(int seed=1;seed<400 && pick<0;seed++)
        {
            var p=new KistaPlan(seed,"hollowdeep");p.Extend(mines.biome.generation,-1,mines.biome);
            if(p.rooms.Any(r=>r.module=="Shaft" && r.theme!="Gallery" && r.width>=24 && r.length>=22) && p.rooms.Count(r=>r.module is "Span" or "Walkway" or "Dig" or "Ledge")>=1)pick=seed;
        }
        Debug.Log("X vertical seed "+pick);
        SessionState.SetString(Key,"run");
        SessionState.SetInt("Kista.Seed",Mathf.Max(1,pick));
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static KistaWorld world;
    static FirstPersonController me;
    static void Put(Vector3 at)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=at;cc.enabled=true;
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(SessionState.GetString(Key,"")=="run")
        {
            if(!KistaWorld.Live || !DungeonParty.Local<FirstPersonController>()){if(TrialWait.Overdue("PhaseXVertical.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            SessionState.SetString(Key,"steps");
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e.Message);done=true;}
        if(done || ++frames>s.limit){if(!done){Ok(false,s.label+" timed out");Note?.Invoke();}steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");EditorApplication.Exit(code);}
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        UnityEngine.Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<FirstPersonController>();
        Debug.Log($"X world {world.plan.rooms.Count} rooms, deposits {world.deposits.Count}, fixtures {world.fixtures.Count}: "+string.Join(", ",world.plan.rooms.Select(q=>$"{q.module}/{q.theme}/{q.width:0}x{q.length:0}x{q.height:0}")));
        var ladders=world.ladders.Where(l=>l.ladder).Select(l=>l.ladder).ToArray();
        var lifts=world.lifts.Where(l=>l.lift).Select(l=>l.lift).ToArray();
        Ok(ladders.Length>0,$"the level has ladders ({ladders.Length})");
        Ok(lifts.Length>0,$"the level has lifts ({lifts.Length})");
        // Every ladder joins two real floors with room to stand at each end.
        float r=me.GetComponent<CharacterController>().radius,h=me.GetComponent<CharacterController>().height;
        bool Stand(Vector3 p)=>Physics.Raycast(p+Vector3.up*.5f,Vector3.down,out var hit,.9f,~0,QueryTriggerInteraction.Ignore) &&
            !Physics.CheckCapsule(hit.point+Vector3.up*(r+.08f),hit.point+Vector3.up*(h-r),r*.9f,~0,QueryTriggerInteraction.Ignore);
        Ok(ladders.All(l=>Stand(l.BottomExit) && Stand(l.TopExit)),$"every ladder starts and ends on a floor a player can stand on ({ladders.Count(l=>Stand(l.BottomExit))}/{ladders.Count(l=>Stand(l.TopExit))} of {ladders.Length})");
        var lad=ladders[0];
        // Batch frames run far faster than real time: fix each frame at 1/30 s so step limits mean game seconds.
        Time.captureFramerate=30;
        steps.Enqueue(("mount the ladder",()=>{Put(lad.Base);return me.BeginClimb(lad,false);},5));
        float gesture=0;var hands=new HashSet<string>();
        steps.Enqueue(("climb up",()=>{me.ClimbAxisOverride=1;gesture=Mathf.Max(gesture,ClimbGesture.WeightOf(me.GetComponent<LiveCharacterAnimation>()));
            var side=ClimbGesture.Reaching(me.GetComponent<LiveCharacterAnimation>());if(side!="")hands.Add(side);return !me.Climbing;},900));
        steps.Enqueue(("arrive on the platform",()=>{me.ClimbAxisOverride=null;
            Ok(Mathf.Abs(me.transform.position.y-lad.TopExit.y)<.35f && Vector3.Distance(me.transform.position,lad.TopExit)<.8f,$"climbing up ends standing on the platform (height {me.transform.position.y-lad.Base.y:0.00} of {lad.Height})");return true;},1));
        steps.Enqueue(("settle",()=>frames>30,40));
        steps.Enqueue(("stays on the platform",()=>{Ok(Mathf.Abs(me.transform.position.y-lad.TopExit.y)<.35f,"the player stays on the platform after climbing");
            Ok(gesture>.95f && hands.Count==2,$"the climb goes hand over hand (pose weight {gesture:0.00}, hands reaching: {string.Join(", ",hands)})");
            Ok(ClimbGesture.WeightOf(me.GetComponent<LiveCharacterAnimation>())==0,"the arms let go of the climbing pose on the landing");return true;},1));
        steps.Enqueue(("mount from the top",()=>me.BeginClimb(lad,true),5));
        steps.Enqueue(("climb down",()=>{me.ClimbAxisOverride=-1;return !me.Climbing;},900));
        steps.Enqueue(("arrive on the floor",()=>{me.ClimbAxisOverride=null;
            Ok(Mathf.Abs(me.transform.position.y-lad.Base.y)<.35f,$"climbing down ends on the floor ({me.transform.position.y-lad.Base.y:0.00})");return true;},1));
        steps.Enqueue(("let go",()=>{me.BeginClimb(lad,false);me.ClimbAxisOverride=1;return frames>40;},60));
        steps.Enqueue(("fall from the ladder",()=>{me.ClimbAxisOverride=null;me.LetGo();Ok(!me.Climbing,"Space lets go of the ladder");return true;},1));
        steps.Enqueue(("land",()=>frames>90,100));
        var lift=lifts[0];
        float deck0=0;
        Note=()=>{
            var f=typeof(MineLift).GetField("stuck",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var w=typeof(MineLift).GetField("waiting",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var under=Physics.OverlapBox(lift.cage.position+Vector3.up*-.15f,new Vector3(1.35f,.25f,1.35f),lift.cage.rotation,~0,QueryTriggerInteraction.Collide);
            var over=Physics.OverlapBox(lift.cage.position+Vector3.up*3f,new Vector3(1.35f,.25f,1.35f),lift.cage.rotation,~0,QueryTriggerInteraction.Collide);
            Debug.Log($"X note lift {lift.key}: position {lift.Position:0.000} target {lift.Target} moving {lift.Moving} stuck {f?.GetValue(lift)} waiting {w?.GetValue(lift)}; cage {lift.cage.position}, lift base {lift.transform.position}; player {me.transform.position} (local {lift.transform.InverseTransformPoint(me.transform.position)}), climbing {me.Climbing}; under the cage: {string.Join(", ",under.Select(c=>c.name+(c.GetComponentInParent<CharacterController>()?"[CC]":"")+(c.GetComponentInParent<MonsterBrain>()?"[monster]":"")))}; over: {string.Join(", ",over.Select(c=>c.name+(c.GetComponentInParent<CharacterController>()?"[CC]":"")+(c.GetComponentInParent<MonsterBrain>()?"[monster]":"")))}");
        };
        // The ride checks below are about the lift, not wildlife: creatures in and around its shaft are sent away first
        // (seed 27 had a Hound idling under the cage, which stopped it for good; the lift's answer to a body in its way is
        // checked on its own at the end).
        steps.Enqueue(("clear the shaft",()=>{
            foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
            foreach(var m in MonsterBrain.Living.ToArray())if(m && Vector3.ProjectOnPlane(m.transform.position-lift.transform.position,Vector3.up).magnitude<10)UnityEngine.Object.Destroy(m.gameObject);
            return true;},2));
        steps.Enqueue(("board the lift",()=>{Put(lift.cage.position+Vector3.up*.3f);deck0=lift.cage.position.y;return true;},2));
        steps.Enqueue(("ride up",()=>lift.Position>=1 && !lift.Moving,1500));
        steps.Enqueue(("arrive at the top",()=>{
            var l=lift.cage.InverseTransformPoint(me.transform.position);
            Ok(lift.Position>=1 && Mathf.Abs(l.x)<1.45f && Mathf.Abs(l.z)<1.45f && Mathf.Abs(l.y-.24f)<.35f,$"a player standing still is carried to the top landing on the deck (rose {lift.cage.position.y-deck0:0.00} m, player {l.y:0.00} above deck)");return true;},1));
        steps.Enqueue(("step off at the top",()=>{
            // The top landing is the platform beside the cage: its ladder's top exit is on that deck.
            var top=ladders.OrderBy(x=>Vector3.Distance(x.TopExit,lift.cage.position)).First();
            Put(top.TopExit);return frames>60;},80));
        steps.Enqueue(("lift waits while nobody calls",()=>{Ok(lift.Position>=1,"the lift waits at the top once its rider steps off");return true;},1));
        steps.Enqueue(("call from the floor",()=>{Put(lift.transform.TransformPoint(new Vector3(0,0,-2.4f))+Vector3.up*.05f);return lift.Position<=0 && !lift.Moving;},1500));
        steps.Enqueue(("came down",()=>{Ok(lift.Position<=0,"standing at the floor landing calls the lift down");return true;},1));
        steps.Enqueue(("no fall through",()=>{Put(lift.cage.position+Vector3.up*.3f);return lift.Position>=1 && !lift.Moving;},1500));
        steps.Enqueue(("ride down",()=>{
            Ok(me.transform.position.y>lift.cage.position.y-.1f,"the rider is still on the deck after the second climb");
            // Standing still again sends it back down.
            return true;},1));
        steps.Enqueue(("descend",()=>lift.Position<=0 && !lift.Moving,1500));
        steps.Enqueue(("down safe",()=>{var l=lift.cage.InverseTransformPoint(me.transform.position);
            Ok(Mathf.Abs(l.y-.24f)<.35f,$"riding down keeps the player on the deck ({l.y:0.00})");return true;},1));
        // A body under a sinking cage: it stops short (never crushes) and goes back up to the landing it left, with the
        // rider still on the deck, instead of hanging mid-shaft.
        MonsterBrain under=null;float lowest=1;
        steps.Enqueue(("ride up again",()=>{Put(lift.cage.position+Vector3.up*.3f);return lift.Position>=1 && !lift.Moving;},1500));
        steps.Enqueue(("a creature under the cage",()=>{
            under=UnityEngine.Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Hound").prefab,lift.transform.position,lift.transform.rotation).GetComponent<MonsterBrain>();
            under.enabled=false;lowest=1;return true;},2));
        steps.Enqueue(("blocked going down",()=>{lowest=Mathf.Min(lowest,lift.Position);return lowest<.95f && lift.Position>=1 && !lift.Moving;},1500));
        steps.Enqueue(("back at the top",()=>{var l=lift.cage.InverseTransformPoint(me.transform.position);
            Ok(lowest>.05f && lift.Position>=1 && Mathf.Abs(l.y-.24f)<.35f,$"a creature under the cage stops it short ({lowest:0.00} of the way down at the lowest) and it returns to the top with the rider on the deck ({l.y:0.00})");
            if(under)UnityEngine.Object.Destroy(under.gameObject);return true;},1));
    }
}
