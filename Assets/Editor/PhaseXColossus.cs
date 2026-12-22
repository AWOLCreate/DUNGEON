using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase X milestone 14 (sections 45-49): the Eternal Foundry and the Iron Colossus in a generated Hollowdeep, in Play Mode.
//   xw run PhaseXColossus.Run
[InitializeOnLoad]
public static class PhaseXColossus
{
    const string Key="PhaseX.colossus";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static IronColossus boss;
    static Transform hall;
    static float glowAsleep;
    static int stirsBefore;
    static readonly HashSet<string> moves=new();
    static PhaseXColossus(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetString(Key,"run");
        SessionState.SetInt("Kista.Seed",7);
        SessionState.SetInt("Kista.Force",2);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(SessionState.GetString(Key,"")=="run")
        {
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXColossus.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            SessionState.SetString(Key,"steps");frames=0;
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.SetInt("Kista.Force",-1);EditorApplication.Exit(code);}
    static void Put(Vector3 p)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=p+Vector3.up*.05f;cc.enabled=true;
        Physics.SyncTransforms();
    }
    static Vector3 Ground(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,3,NavMesh.AllAreas)?hit.position:at;
    static Vector3 Local(Vector3 p)=>hall.TransformPoint(p);
    static void Shot(string name,Vector3 at,Vector3 look)
    {
        var cam=new GameObject("Observer").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=62;cam.farClipPlane=200;
        cam.transform.SetPositionAndRotation(Local(at),Quaternion.LookRotation(hall.TransformDirection(look-at)));
        CombatLabCheck.Capture(cam,"X/"+name,cam.transform.position,999,1);
        Object.DestroyImmediate(cam.gameObject);
    }
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();
        Time.captureFramerate=30;
        steps.Enqueue(("furnish",()=>frames>3,5));
        steps.Enqueue(("grow",()=>{
            if(world.plan.boss<0 && world.plan.day<3 && frames%20==1)world.Grow();
            return world.plan.boss>=0 && frames>25;},30*6));
        steps.Enqueue(("found",()=>{
            Ok(world.plan.boss>=0,$"a boss site is accepted in the deep Hollowdeep (day {world.plan.day})");
            var r=world.plan.rooms[world.plan.boss];
            Ok(r.theme=="Throne" && r.module=="EternalFoundry",$"the boss hall is the Eternal Foundry ({r.theme}/{r.module})");
            hall=world.Rooms[world.plan.boss];
            boss=world.Colossus;
            Ok(boss && boss.Brain.data.tribe==Tribe.Colossus && boss.Now==IronColossus.Phase.Dormant && !boss.Brain.enabled,"the Iron Colossus is found there, dormant");
            Ok(!world.King,"and Kista's sovereign is not");
            var to=hall.InverseTransformPoint(boss.transform.position);
            Ok(to.z>r.length/2-14 && Mathf.Abs(to.x)<1 && Vector3.Dot(boss.transform.forward,-hall.forward)>.95f,$"it kneels before the great furnace at the far end, facing the way in ({to.z:0.0} m along)");
            // The arena: built to the fight.
            var foundry=world.Foundries.FirstOrDefault(x=>x.room==world.plan.boss);
            Ok(foundry.root && foundry.walkways.Length==2 && foundry.channels.Length==2,"the arena has raised walkways on both walls and two molten channels");
            Ok(hall.GetComponentsInChildren<Light>().Length>=12 && hall.GetComponentsInChildren<Transform>().Count(t=>t.name=="Chain")>=6,"it is lit by furnaces and hung with chains");
            Ok(hall.GetComponentsInChildren<AudioSource>().Any(a=>a.clip && a.clip.name.StartsWith("FoundryRumble") && a.loop),"the furnace's rumble fills the hall");
            // An open floor between the pillars, clear of anything solid.
            var open=Physics.OverlapBox(Local(new Vector3(0,2,-4)),new Vector3(8.5f,1.6f,14),hall.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .Where(c=>!c.GetComponentInParent<MonsterBrain>() && !c.GetComponentInParent<PlayerAttack>()).ToArray();
            Ok(open.Length==0,$"the fighting floor is open, 17 by 28 m ({string.Join(",",open.Select(c=>c.name))})");
            // The walkways can be reached on foot from the way in.
            var door=Ground(world.HallDoor(0,-2));
            var path=new NavMeshPath();
            bool reach=new[]{-1,1}.All(s=>NavMesh.SamplePosition(Local(new Vector3(s*17.6f,5,6)),out var deck,1.2f,NavMesh.AllAreas) && deck.position.y-hall.position.y>4.5f &&
                NavMesh.CalculatePath(door,deck.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete);
            Ok(reach,"both walkways can be climbed to by their stairs");
            NavMesh.SamplePosition(boss.transform.position,out var stand,3,NavMesh.AllAreas);
            Ok(NavMesh.CalculatePath(door,stand.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"the whole floor can be crossed from the door to the furnace");
            // Look in from the doorway: nothing happens.
            foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(m!=boss.Brain)Object.DestroyImmediate(m.gameObject);
            foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;
            life.Invulnerable=true;
            Put(Ground(world.HallDoor(0,2.5f)));
            me.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(boss.transform.position-me.transform.position,Vector3.up));
            stirsBefore=boss.Stirs;
            return true;},2));
        steps.Enqueue(("inspect",()=>frames>30*12,30*13));
        steps.Enqueue(("inspected",()=>{
            Ok(boss.Now==IronColossus.Phase.Dormant && !world.HallSealed,"a party can look in from the doorway as long as it likes: it does not wake");
            Ok(boss.Stirs>stirsBefore,$"the machinery inside still turns over now and then ({boss.Stirs-stirsBefore} stirs in 12 s)");
            glowAsleep=boss.FurnaceGlow;
            Shot("Foundry1-Door",new Vector3(0,2.2f,-28),new Vector3(0,3.5f,10));
            Shot("Foundry2-Walkway",new Vector3(-17.6f,6.8f,-14),new Vector3(4,3,14));
            Shot("Foundry3-Furnace",new Vector3(9,3,4),new Vector3(-2,3.5f,24));
            Ok(glowAsleep<1.2f,$"its furnace is banked low ({glowAsleep:0.0})");
            Put(Ground(world.HallDoor(0,-7)));
            return true;},2));
        steps.Enqueue(("heard",()=>frames>30*3,30*4));
        steps.Enqueue(("listening",()=>{
            Ok(boss.Now==IronColossus.Phase.Dormant && boss.Chained && boss.Listening && !world.HallSealed,"someone standing still in the hall is only listened to: the chain has jumped, the claw is on the stone, the way out is open");
            Put(Ground(world.HallDoor(0,-8.5f)));
            return true;},2));
        steps.Enqueue(("rising",()=>boss.Now==IronColossus.Phase.Rising && frames>3,30*2));
        steps.Enqueue(("sealed",()=>{
            Ok(world.plan.awake && world.HallSealed && world.SealBars>0,"the next step is the commitment: the hall seals");
            var bar=hall.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name=="Bar");
            Ok(bar && bar.sharedMaterial.color.b<bar.sharedMaterial.color.r,"its bars burn white-hot, not Kista's azure");
            Ok(!boss.Brain.enabled && boss.Bound(life),"it rises before it fights, and the one who walked in is held");
            return true;},2));
        steps.Enqueue(("rise",()=>boss.Now==IronColossus.Phase.Fighting,30*8));
        steps.Enqueue(("risen",()=>{
            Ok(boss.FightAt-boss.RoseAt>=4.5f,$"the rise is a deliberate sequence ({boss.FightAt-boss.RoseAt:0.0} s)");
            Ok(boss.FurnaceGlow<.5f && !boss.Hot,$"it wakes cold: no fire in the furnace yet ({boss.FurnaceGlow:0.0})");
            Ok(boss.Brain.enabled && boss.Brain.Target==life,"then it fights, and goes for whoever is in the hall");
            Shot("Foundry4-Risen",new Vector3(0,2.2f,-4),new Vector3(0,4,18));
            // Try to leave.
            Put(Ground(world.HallDoor(0,3)));
            return true;},2));
        steps.Enqueue(("held",()=>frames>4,6));
        steps.Enqueue(("holding",()=>{
            Ok(boss.Turned>0 && world.InHall(me.transform.position,0),"no one who has stood inside may leave until it falls");
            return true;},2));
        steps.Enqueue(("fight",()=>{
            if(boss.Brain.Strike!=null)moves.Add(boss.Brain.Strike.id);
            if(frames%90==0)Put(Ground(boss.transform.position+boss.transform.forward*4.5f));
            if(frames%45==0)me.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(boss.transform.position-me.transform.position,Vector3.up));
            return moves.Count>=3 && !boss.Brain.Committed;},30*120));
        steps.Enqueue(("fought",()=>{
            Ok(moves.Count>=3,$"it fights with its own blows ({string.Join(", ",moves)})");
            var cold=new[]{"ColossusHammer","ColossusSweep","ColossusRake","ColossusStompL","ColossusStompR","ColossusFaultline","ColossusAdvance"};
            Ok(moves.All(cold.Contains),"and only with the cold half's: hammer, sweep, rake, either boot, fault line and haul");
            // The molten channels burn.
            var ch=MoltenChannel.All.First(c=>c.transform.IsChildOf(hall));
            Put(ch.transform.position+Vector3.down*.55f);
            return true;},2));
        steps.Enqueue(("burn",()=>MoltenChannel.All.Any(c=>c.Burns>0),30*2));
        steps.Enqueue(("burned",()=>{
            Ok(MoltenChannel.All.Sum(c=>c.Burns)>0 && StatusBearer.Of(life,false) is StatusBearer sb && sb.Has(StatusKind.Burning),"standing in a molten channel sets you burning");
            Put(Ground(world.HallDoor(0,-7)));
            return true;},2));
        // ---- It falls ----
        steps.Enqueue(("kill",()=>{boss.Brain.Life.ReceiveHit(new CombatImpact(me.transform,boss.transform.position+Vector3.up*4,"Test","Pierce",99999,0,0,null,Vector3.forward,BodyPart.Body,1));return true;},2));
        steps.Enqueue(("fall",()=>boss.GetComponent<Carvable>().CanCarve,30*10));
        steps.Enqueue(("fallen",()=>{
            Ok(boss.Now==IronColossus.Phase.Fallen && world.plan.defeated && !world.HallSealed,"when it falls the hall opens");
            Ok(boss.GetComponent<Carvable>().CanCarve && boss.Brain.data.harvest.Any(h=>h.guaranteed),"and what is left of it can be carved");
            Ok(boss.FurnaceGlow<2,$"its furnace gutters ({boss.FurnaceGlow:0.0})");
            return true;},2));
        steps.Enqueue(("bars",()=>frames>3,5));
        steps.Enqueue(("later",()=>{
            Ok(world.SealBars==0,"the bars are gone");
            Put(Ground(world.HallDoor(0,3)));
            int site=world.plan.boss;
            world.Grow();
            Ok(world.plan.boss==site && world.plan.defeated && world.Colossus==boss,"no second boss rises once it has fallen");
            life.Invulnerable=false;
            return true;},2));
    }
}
