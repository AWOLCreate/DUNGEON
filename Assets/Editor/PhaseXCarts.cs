using System;
using System.Collections.Generic;
using System.Linq;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 8 (sections 30-33): minecarts in a generated Hollowdeep, in Play Mode.
[InitializeOnLoad]
public static class PhaseXCarts
{
    const string Key="PhaseX.carts";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Inventory bag;
    static Minecart cart;
    static float s0,walk0;
    static int noise0;
    static Vector3 from;
    static PhaseXCarts(){EditorApplication.update+=Tick;}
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
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXCarts.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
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
    static void Put(Vector3 p,Vector3 face)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.SetPositionAndRotation(p+Vector3.up*.05f,Quaternion.LookRotation(Vector3.ProjectOnPlane(face,Vector3.up)));cc.enabled=true;
    }
    static float Along=>cart.track.Along(cart.transform.position,out _);
    static int Pieces(ItemDefinition d)=>bag.items.Where(i=>i.definition==d).Sum(i=>i.quantity)+cart.cargo.Where(i=>i.definition==d).Sum(i=>i.quantity);
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        UnityEngine.Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();bag=me.GetComponent<Inventory>();
        Time.captureFramerate=30;
        // Nothing hunts the tester here: the cart is the subject.
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))UnityEngine.Object.DestroyImmediate(h.gameObject);
        foreach(var m in UnityEngine.Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(m.gameObject);
        var carts=world.GetComponentsInChildren<Minecart>().ToList();
        Ok(carts.Count>0 && carts.All(c=>c.track && c.OnTrack),$"the mine has carts standing on their tracks ({carts.Count} carts, {world.tracks.Count} track lines)");
        Ok(world.tracks.All(t=>t.track.Length>=4 && Physics.OverlapSphere(t.track.A+Vector3.up*.4f,.3f).Length>0 && Physics.OverlapSphere(t.track.B+Vector3.up*.4f,.3f).Length>0),"every track line ends at a buffer stop, not in the open");
        Ok(world.tracks.All(t=>{var r=world.Rooms[t.room];var ext=new Vector2(world.plan.rooms[t.room].width,world.plan.rooms[t.room].length)*.5f;
            foreach(var p in new[]{t.track.A,t.track.B}){var l=r.InverseTransformPoint(p);if(Mathf.Abs(l.x)>ext.x-1 || Mathf.Abs(l.z)>ext.y-1)return false;}return true;}),"tracks stay inside their rooms and never run into a wall");
        cart=carts.OrderByDescending(c=>c.track.Length).First();
        var copper=MineralDefinition.Library.First(m=>m.id=="copper").item;
        var gold=MineralDefinition.Library.First(m=>m.id=="gold").item;
        int Index(ItemDefinition d)=>bag.items.FindIndex(i=>i.definition==d);

        steps.Enqueue(("load by hand",()=>{
            for(int i=0;i<3;i++)bag.AddItem(copper.Create());
            int before=Pieces(copper);
            var gate=cart.GetComponentInChildren<CartTailgate>();
            Put(cart.transform.position-cart.transform.forward*2.2f,cart.transform.forward);
            bool used=gate.Use(me);
            Ok(used && cart.cargo.Any(c=>c.definition==copper) && Index(copper)<0,$"holding E at the tailgate moves the ore out of the pack into the cart ({cart.cargo.Sum(c=>c.quantity)} in the cart)");
            Ok(Pieces(copper)==before,"the ore is in exactly one place: never both, never neither");
            return true;},2));
        steps.Enqueue(("unload",()=>{
            var gate=cart.GetComponentInChildren<CartTailgate>();
            int before=Pieces(copper);
            Ok(gate.Use(me) && bag.items.Any(i=>i.definition==copper) && Pieces(copper)==before,"with nothing to load, the tailgate unloads into the pack");
            gate.Use(me);
            return true;},2));
        steps.Enqueue(("loose ore",()=>{
            var piece=UnityEngine.Object.Instantiate(copper.worldPrefab,cart.transform.position+Vector3.up*1.6f,Quaternion.identity);
            piece.GetComponent<LootItem>().SetData(copper.Create());piece.name="thrown ore";
            noise0=cart.cargo.Sum(c=>c.quantity);return true;},2));
        steps.Enqueue(("bed",()=>cart.cargo.Sum(c=>c.quantity)>noise0,90));
        steps.Enqueue(("check bed",()=>{Ok(!GameObject.Find("thrown ore"),"ore dropped into the bed is loaded and leaves the floor");return true;},2));
        steps.Enqueue(("limits",()=>{
            // Weight: gold until the cart refuses.
            int refused=0;
            for(int i=0;i<80 && refused==0;i++)
            {
                var g=gold.Create();
                if(!cart.Fits(g,out var why)){refused=1;Ok(why.Contains("heavy") || why.Contains("full"),$"a full cart refuses more ({why}, {cart.Load:0} kg in {cart.cargo.Count} slots)");}
                else cart.Add(g);
            }
            Ok(refused==1 && cart.Load<=cart.maxWeight+.01f,"the cart never holds more than its weight limit");
            var sword=Resources.Load<ItemDefinition>("Loadout/Wayfarer");
            Ok(sword && !Minecart.Eligible(sword.Create()),"weapons and gear do not go in a cart");
            return true;},2));
        steps.Enqueue(("take handle",()=>{
            var fpc=me.GetComponent<FirstPersonController>();walk0=fpc.MoveSpeed;
            // Tow toward the far buffer, the long way down the line.
            var far=Vector3.Dot(cart.track.B-cart.transform.position,cart.track.Axis)>Vector3.Dot(cart.transform.position-cart.track.A,cart.track.Axis)?cart.track.Axis:-cart.track.Axis;
            Put(cart.transform.position+far*2.4f,far);
            Ok(cart.Use(me) && cart.Tow==me,"holding E on the cart takes its handle");
            Ok(fpc.MoveSpeed<walk0*.8f,$"towing a loaded cart slows the one pulling it ({walk0:0.0} to {fpc.MoveSpeed:0.0} m/s)");
            s0=Along;noise0=cart.Noises;from=me.transform.position;return true;},2));
        bool reached=false;
        steps.Enqueue(("reach for the handle",()=>{
            // Spec 162: taking hold of the handle plays the authored grab with the arms.
            var a=me.GetComponentInChildren<Animator>();
            reached|=a && (a.GetCurrentAnimatorStateInfo(0).IsName("Grab") || a.IsInTransition(0) && a.GetNextAnimatorStateInfo(0).IsName("Grab"));
            if(reached || frames>=20){Ok(reached,"taking the cart's handle reaches out with the arms (the Grab clip)");return true;}
            return false;},22));
        steps.Enqueue(("tow along",()=>{
            // Walk the handle down the line, the way the player's feet would.
            var axis=me.transform.forward;
            if(frames%2==0){var p=me.transform.position+axis*.06f;float s=cart.track.Along(p,out _);if(s<cart.track.Length-.6f && s>.6f)Put(p,axis);}
            return frames>150;},160));
        steps.Enqueue(("check tow",()=>{
            float moved=Mathf.Abs(Along-s0);cart.track.Along(cart.transform.position,out float off);
            Ok(moved>1.5f && off<.05f,$"the cart follows the handle along its rail ({moved:0.0} m, {off:0.000} m off the line)");
            Ok(cart.Noises>noise0,$"a rolling loaded cart rumbles ({cart.Noises-noise0} noises)");
            var bodyz=cart.GetComponent<BoxCollider>().size.z*.5f;
            Ok(Along<=cart.track.Length-bodyz && Along>=bodyz,"the buffer stops hold it on the line");
            return true;},2));
        steps.Enqueue(("let go",()=>{cart.Use(me);Ok(cart.Tow==null && Mathf.Abs(me.GetComponent<FirstPersonController>().MoveSpeed-walk0)<.01f,"letting go hands back full walking speed");s0=Along;return true;},2));
        steps.Enqueue(("brake",()=>frames>60,70));
        steps.Enqueue(("check brake",()=>{Ok(cart.Speed<.05f,$"left alone, the cart brakes to a stop ({cart.Speed:0.00} m/s)");return true;},2));
        steps.Enqueue(("push",()=>{
            var axis=Along<cart.track.Length*.5f?cart.track.Axis:-cart.track.Axis;
            var body=cart.GetComponent<BoxCollider>();
            Put(cart.transform.position-axis*(body.size.z*.5f+.75f),axis);
            s0=Along;return true;},2));
        steps.Enqueue(("walk into it",()=>{me.GetComponent<StarterAssetsInputs>().move=new Vector2(0,1);return frames>45;},50));
        steps.Enqueue(("check push",()=>{me.GetComponent<StarterAssetsInputs>().move=Vector2.zero;Ok(Mathf.Abs(s0-Along)>.3f,$"walking into the end of the cart pushes it along the rail ({Mathf.Abs(s0-Along):0.00} m)");return true;},2));
        steps.Enqueue(("block",()=>{
            // Something solid on the line stops it.
            var axis=-cart.track.Axis;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Obstacle";wall.transform.position=cart.transform.position+axis*2.6f+Vector3.up*.6f;wall.transform.localScale=new(1.4f,1.2f,.3f);
            Physics.SyncTransforms();
            Put(cart.transform.position-axis*2.4f,axis);cart.Use(me);s0=Along;from=wall.transform.position;return true;},2));
        steps.Enqueue(("tow into it",()=>{var axis=-cart.track.Axis;if(frames%2==0)Put(me.transform.position+axis*.06f,axis);return frames>140;},150));
        steps.Enqueue(("check block",()=>{
            var c=cart.GetComponent<BoxCollider>();
            float front=Vector3.Dot(cart.transform.position-from,cart.track.Axis);
            Ok(Mathf.Abs(front)>c.size.z*.5f+.1f,$"a cart stops at whatever is on the line instead of passing through it ({Mathf.Abs(front):0.00} m from it)");
            UnityEngine.Object.DestroyImmediate(GameObject.Find("Obstacle"));cart.Use(me);return true;},2));
        steps.Enqueue(("off the rails",()=>{
            var side=Vector3.Cross(Vector3.up,cart.track.Axis);
            // Which side has floor: toward the room centre.
            var room=world.Rooms[world.tracks.First(t=>t.track==cart.track).room];
            if(Vector3.Dot(room.position-cart.transform.position,side)<0)side=-side;
            Put(cart.transform.position+side*2.3f,side);cart.Use(me);from=cart.transform.position;return true;},2));
        steps.Enqueue(("drag",()=>{
            var side=(me.transform.position-from);side.y=0;side.Normalize();
            if(frames%2==0)Put(me.transform.position+side*.05f,side);
            return frames>200;},210));
        steps.Enqueue(("check drag",()=>{
            Ok(!cart.OnTrack && Vector3.Distance(cart.transform.position,from)>1.5f,$"dragged by the handle away from the rails, the cart leaves them and follows ({Vector3.Distance(cart.transform.position,from):0.0} m{(cart.LastBlock!=""?", last blocked by "+cart.LastBlock:"")})");
            cart.Use(me);return true;},2));
        steps.Enqueue(("overnight",()=>{
            float load=cart.Load;int n=cart.cargo.Count,lines=world.tracks.Count;
            bool grew=world.Grow();
            Ok(grew && cart && Mathf.Approximately(cart.Load,load) && cart.cargo.Count==n,$"overnight, a loaded cart keeps its load ({load:0} kg)");
            Ok(world.tracks.Count>lines,$"new nights lay new track where the mine grows ({lines} to {world.tracks.Count} lines)");
            return true;},2));
    }
}
