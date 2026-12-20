using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase X milestone 13 (section 44): the Hollowdeep's creatures as an ecosystem, in Play Mode.
//   xw run PhaseXEcosystem.Run
[InitializeOnLoad]
public static class PhaseXEcosystem
{
    const string Key="PhaseX.ecosystem";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static MonsterBrain strong,weak,crawler,prey;
    static Deepcrawler habits;
    static Vector3 contested;
    static int roomsBefore,densBefore,grows;
    static MineralDeposit seam,newSeam;
    static float startWalk;
    static float Walk(Vector3 a,Vector3 b)
    {
        if(!UnityEngine.AI.NavMesh.SamplePosition(a,out var x,3,UnityEngine.AI.NavMesh.AllAreas) || !UnityEngine.AI.NavMesh.SamplePosition(b,out var y,3,UnityEngine.AI.NavMesh.AllAreas))return 999;
        var path=new UnityEngine.AI.NavMeshPath();
        if(!UnityEngine.AI.NavMesh.CalculatePath(x.position,y.position,UnityEngine.AI.NavMesh.AllAreas,path))return 999;
        float n=0;for(int i=1;i<path.corners.Length;i++)n+=Vector3.Distance(path.corners[i-1],path.corners[i]);return n;
    }
    static HuntSpawner den;
    static MonsterBrain denBeast;
    static PhaseXEcosystem(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetString(Key,"run");
        var args=System.Environment.GetCommandLineArgs();int given=System.Array.IndexOf(args,"-ecoSeed");
        // A seed whose first day holds a deepcrawler nest (override: -ecoSeed N).
        SessionState.SetInt("Kista.Seed",given>=0?int.Parse(args[given+1]):9);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(SessionState.GetString(Key,"")=="run")
        {
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(++frames>1200){Debug.Log("X FAIL no world or player");Finish(1);}return;}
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
    static float Flat(Vector3 v){v.y=0;return v.magnitude;}
    static Vector3 Ground(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,3,NavMesh.AllAreas)?hit.position:at;
    static HollowdeepWorks Works=>HollowdeepWorks.Live;
    static void Clear(params MonsterBrain[] keep)
    {
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!keep.Contains(m))Object.DestroyImmediate(m.gameObject);
    }
    static MonsterBrain Spawn(MonsterDefinition d,Vector3 at)=>Object.Instantiate(d.prefab,at,Quaternion.identity,world.transform).GetComponent<MonsterBrain>();
    static int Dens(int from)=>Works.Lairs.Count(l=>l.room>=from)+Works.Warrens.Count(w=>w.room>=from)+Works.Nests.Count(n=>n.room>=from);
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();
        Time.captureFramerate=30;
        steps.Enqueue(("furnish",()=>frames>3,5));
        // ---- Migration: every new section can bring new dens ----
        steps.Enqueue(("grow",()=>{
            if(frames==0){roomsBefore=world.Rooms.Length;densBefore=Dens(0);}
            if(Dens(roomsBefore)>0 || grows>=4)return true;
            if(frames%20==1){world.Grow();grows++;}
            return false;},30*10));
        steps.Enqueue(("migrate",()=>{
            int before=densBefore;
            Ok(Dens(roomsBefore)>0 && Dens(0)>before,$"creatures move into newly opened sections ({Dens(roomsBefore)} dens in rooms past {roomsBefore}, by day {world.plan.day})");
            Ok(Works.Lairs.Concat(Works.Warrens.Select(w=>(w.room,w.den))).Concat(Works.Nests.Select(n=>(n.room,n.den))).All(d=>d.Item2 && !d.Item2.respawn),"no den sends a creature twice");
            return true;},2));
        steps.Enqueue(("settle",()=>frames>10,12));
        // ---- Crystalbacks compete over deposits ----
        steps.Enqueue(("rivals",()=>{
            Clear();
            foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;
            var kind=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Crystalback");
            var all=Object.FindObjectsByType<MineralDeposit>(FindObjectsSortMode.None).Where(d=>!d.Depleted).ToList();
            seam=all.OrderByDescending(a=>all.Count(b=>b!=a)).ThenBy(a=>a.name).First();
            contested=Ground(seam.transform.position+Vector3.ProjectOnPlane(world.Rooms[GroundShake.RoomOf(seam.transform.position) is int r && r>=0?r:0].position-seam.transform.position,Vector3.up).normalized*2.5f);
            Put(world.Rooms[0].position);life.Invulnerable=true;
            strong=Spawn(kind,contested+Vector3.right*.9f);weak=Spawn(kind,contested-Vector3.right*.9f);
            return true;},2));
        steps.Enqueue(("square",()=>frames>3 && (weak.GetComponent<CrystalRivalry>().Yielded+strong.GetComponent<CrystalRivalry>().Yielded)>0,30*8));
        steps.Enqueue(("parted",()=>frames>30*10,30*11));
        steps.Enqueue(("contest",()=>{
            var cw=weak.GetComponent<Crystalback>();var cs=strong.GetComponent<Crystalback>();
            if(weak.GetComponent<CrystalRivalry>().Yielded==0){(weak,strong)=(strong,weak);(cw,cs)=(cs,cw);}
            var w=weak.GetComponent<CrystalRivalry>();var s=strong.GetComponent<CrystalRivalry>();
            Debug.Log($"X note seam {seam.name}, homes {cs.Home?.name} / {cw.Home?.name}, weak {weak.State} at {Flat(weak.transform.position-cw.Home.transform.position):0.0} m from its new seam");
            Ok(w.Yielded==1 && s.Won==1 && s.Yielded==0,"two Crystalbacks on one seam square off, and only one gives way");
            Ok(cs.Home==seam && cw.Home && cw.Home!=seam && !cw.Home.Depleted,"the winner keeps the seam; the loser takes another with ore left");
            newSeam=cw.Home;startWalk=Walk(contested,newSeam.transform.position);
            return true;},2));
        // The new seam may be close or across the hall, round other things: measured along the mesh, the walk must
        // shorten by 2 m, in the time a Crystalback needs.
        steps.Enqueue(("walks off",()=>{
            float left=Walk(weak.transform.position,newSeam.transform.position);
            if(left>startWalk-2 && frames<30*20)return false;
            Ok(left<=startWalk-2,$"and walks off toward it ({left:0.0} m left to walk of {startWalk:0.0})");
            return true;},30*21));
        // ---- A Deepcrawler drops on a Scavenger; the kill lies there, with nothing for a player who never touched it ----
        steps.Enqueue(("hunt",()=>{
            Clear();
            var nest=Works.Nests.First();
            var perch=nest.perches[0];
            crawler=Spawn(Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Deepcrawler"),perch.Foot);
            habits=crawler.GetComponent<Deepcrawler>();
            return true;},2));
        steps.Enqueue(("perch",()=>frames>10,12));
        steps.Enqueue(("bait",()=>{
            Ok(habits.Now==Deepcrawler.Phase.Hanging,"a Deepcrawler hangs over its nest");
            prey=Spawn(Resources.Load<MonsterDefinition>("Hunt/Scavenger"),Ground(habits.Perch.Foot+Vector3.right*.6f));
            return true;},2));
        // An old, wounded Scavenger, so the hunt ends in a kill rather than a chase.
        steps.Enqueue(("drop",()=>{if(frames==5)prey.Life.ConfigureState(prey.data.hp,22,false);return frames>5 && habits.Drops>0;},30*6));
        steps.Enqueue(("kill",()=>{
            if(frames%90==0)Debug.Log($"X note crawler {crawler.State} {habits.Now} target {(crawler.Target?crawler.Target.name:"none")} hp {crawler.Life.CurrentHealth}; prey {prey.State} hp {prey.Life.CurrentHealth} at {Flat(prey.transform.position-crawler.transform.position):0.0} m");
            return prey.Life.IsDead;},30*60));
        steps.Enqueue(("carve",()=>prey.GetComponent<Carvable>().Ready,30*6));
        steps.Enqueue(("killed",()=>{
            Ok(habits.Drops>=1 && habits.Prey==prey,$"a Scavenger wandering under its perch is dropped on ({habits.Drops} drops)");
            Ok(prey.Life.IsDead,"and killed");
            // Master spec section 37 (was: "carvable for the same spoils as one the player killed"): untouched by any player, it gives nothing.
            Ok(prey.GetComponent<Carvable>().Ready && !prey.GetComponent<Carvable>().CanCarve && prey.data.harvest.Length>0,"the kill is left where it fell, but a body no player hurt gives no harvest (section 37)");
            return true;},2));
        // ---- The defeated stay defeated ----
        steps.Enqueue(("den",()=>{
            Clear();
            den=Works.Lairs.Select(l=>l.den).First(d=>d);
            den.enabled=true;
            Put(Ground(den.transform.position+Vector3.forward*6));
            return true;},2));
        steps.Enqueue(("wake",()=>(denBeast=den.GetComponentInChildren<MonsterBrain>())!=null,30*6));
        steps.Enqueue(("slay",()=>{denBeast.Life.ReceiveHit(new CombatImpact(me.transform,denBeast.transform.position,"Test","Pierce",99999,0,0,null,Vector3.up,BodyPart.Body,1));return true;},2));
        steps.Enqueue(("wait",()=>frames>30*20,30*21));
        steps.Enqueue(("grow",()=>{world.Grow();return true;},2));
        steps.Enqueue(("later",()=>frames>30*15,30*16));
        steps.Enqueue(("stayed",()=>{
            var alive=den?den.GetComponentsInChildren<MonsterBrain>().Where(b=>!b.Life.IsDead).ToArray():new MonsterBrain[0];
            Ok(den && !den.enabled && alive.Length==0,"a slain den beast stays slain: its den sends no other, through a new day's growth");
            life.Invulnerable=false;
            return true;},2));
    }
}
