using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase X milestone 13 (section 43): the Deepcrawler on its perches in a generated Hollowdeep, in Play Mode.
//   xw run PhaseXDeepcrawler.Run
[InitializeOnLoad]
public static class PhaseXDeepcrawler
{
    const string Key="PhaseX.deepcrawler";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static MonsterDefinition def;
    static MonsterBrain crawler;
    static Deepcrawler habits;
    static CrawlPerch[] perches;
    static CrawlPerch start;
    static float lowest;
    static bool offPath;
    static readonly List<Vector3> track=new();
    static readonly HashSet<string> moves=new();
    static PhaseXDeepcrawler(){EditorApplication.update+=Tick;}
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
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXDeepcrawler.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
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
    static Vector3 Ground(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,2.5f,NavMesh.AllAreas)?hit.position:at;
    static HollowdeepWorks Works=>HollowdeepWorks.Live;
    static void Quiet()
    {
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(m!=crawler)Object.DestroyImmediate(m.gameObject);
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))Object.DestroyImmediate(h.gameObject);
    }
    static bool Rock(Vector3 from,Vector3 dir,float far,out RaycastHit hit)=>Physics.Raycast(from,dir,out hit,far,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();
        def=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Deepcrawler");
        Time.captureFramerate=30;
        steps.Enqueue(("furnish",()=>frames>3,5));
        steps.Enqueue(("nests",()=>{
            if(Works.Nests.Count==0 && world.plan.day<3){world.Grow();frames=0;return false;}
            Debug.Log("X note perch misses "+string.Join(", ",HollowdeepWorks.PerchMisses.Select(k=>k.Key+" "+k.Value)));
            return frames>3;},50));
        steps.Enqueue(("validate",()=>{
            var n=Works.Nests.FirstOrDefault();
            Ok(Works.Nests.Count>0 && n.perches.Length>=2,$"Deepcrawler perches are laid out ({Works.Nests.Count} nests by day {world.plan.day}, {n.perches?.Length} perches in the first)");
            perches=n.perches;
            Ok(perches.All(p=>p.Height>=4 && p.Height<=10 && Mathf.Abs(world.Rooms[p.room].TransformPoint(Vector3.up*world.plan.rooms[p.room].height).y-p.Ceiling.y)<.05f),"every perch hangs from its room's roof, four to ten metres over its landing spot");
            Ok(perches.All(p=>!Physics.SphereCast(p.Ceiling-Vector3.up*.6f,.45f,Vector3.down,out _,p.Height-1.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)),"every drop column is clear to the floor");
            bool seams=perches.All(p=>{for(float y=.6f;y<p.Height-.4f;y+=.4f)if(!Rock(p.WallBase+p.Normal*.7f+Vector3.up*y,-p.Normal,1.4f,out _))return false;return true;});
            Ok(seams,"every seam is solid wall from floor to ceiling: a climb never leaves the rock");
            bool walk=perches.All(a=>perches.All(b=>{var path=new NavMeshPath();return NavMesh.CalculatePath(Ground(a.Foot),Ground(b.Foot),NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;}));
            Ok(walk,"every landing spot can be walked to from every other");
            Ok(perches.All(p=>p.GetComponentsInChildren<Renderer>().Length>=6),"every seam is drawn on the wall, so a player can learn to read it");
            Quiet();
            Put(world.Rooms[0].position);
            crawler=Object.Instantiate(def.prefab,perches[0].Foot,Quaternion.identity,world.transform).GetComponent<MonsterBrain>();
            habits=crawler.GetComponent<Deepcrawler>();
            Ok(crawler && habits && crawler.data.tribe==Tribe.Deepcrawler,"a Deepcrawler comes to its nest");
            return true;},2));
        steps.Enqueue(("settle",()=>frames>15,20));
        steps.Enqueue(("hanging",()=>{
            start=habits.Perch;
            Ok(habits.Now==Deepcrawler.Phase.Hanging && start && (crawler.transform.position-start.Ceiling).magnitude<.1f && crawler.transform.up.y<-.9f && !crawler.enabled,
                $"it hangs upside down from its perch ({habits.Now}, up {crawler.transform.up.y:0.00})");
            life.Invulnerable=true;
            // Near another perch, but not under any: it should cross the ceiling to the better one.
            var other=perches.Where(p=>p!=start).OrderByDescending(p=>Flat(p.Foot-start.Foot)).First();
            var toward=Vector3.ProjectOnPlane(other.Foot-start.Foot,Vector3.up).normalized;
            var spot=Ground(other.Foot-toward*3.4f+Vector3.Cross(Vector3.up,toward)*.5f);
            if(Flat(spot-start.Foot)<Flat(spot-other.Foot)+2.2f)spot=Ground(other.Foot+toward*3.2f);
            Put(spot);
            lowest=float.MaxValue;offPath=false;
            return true;},2));
        steps.Enqueue(("crawl",()=>{
            if(habits.Now==Deepcrawler.Phase.Crawling)
            {
                lowest=Mathf.Min(lowest,crawler.transform.position.y);
                track.Add(crawler.transform.position);
            }
            return habits.Crawls>0 && habits.Now==Deepcrawler.Phase.Hanging;},30*12));
        steps.Enqueue(("crawled",()=>{
            // Along the ceiling: never more than a hand's width off the straight line between the two ceiling points.
            foreach(var at in track){var a=start.Ceiling;var b=habits.Perch.Ceiling;offPath|=(a+Vector3.Project(at-a,b-a)-at).magnitude>.3f;}
            Ok(habits.Crawls>0 && habits.Perch!=start && habits.Now==Deepcrawler.Phase.Hanging,$"it follows the player across the ceiling to a nearer perch ({habits.Crawls} crawls)");
            Ok(!offPath && lowest>Mathf.Min(perches.Min(p=>p.Ceiling.y))-1.2f,$"it keeps to the checked ceiling path the whole way (lowest {lowest:0.0}, ceilings from {perches.Min(p=>p.Ceiling.y):0.0})");
            Put(Ground(habits.Perch.Foot+Vector3.ProjectOnPlane(world.Rooms[habits.Perch.room].position-habits.Perch.Foot,Vector3.up).normalized*.8f));
            return true;},2));
        steps.Enqueue(("drop",()=>habits.LandedAt>0,30*6));
        steps.Enqueue(("dropped",()=>{
            Ok(habits.Warnings==1 && habits.Drops==1,"walking under it brings it down, once");
            Ok(habits.LandedAt-habits.WarnedAt>=1,$"a hiss and falling grit come {habits.LandedAt-habits.WarnedAt:0.00} s before it lands: time to step aside");
            Ok(Flat(crawler.transform.position-habits.Perch.Foot)<.3f && crawler.transform.up.y>.9f,"it lands on its feet in the checked landing spot");
            Ok(crawler.enabled && crawler.Target==life,"and goes straight for the one it dropped on");
            return true;},2));
        steps.Enqueue(("descend",()=>{if(crawler.Strike!=null)moves.Add(crawler.Strike.id);return habits.Descents>0;},30*4));
        steps.Enqueue(("descended",()=>{Ok(habits.Descents>0,$"its first blow is the landing strike ({string.Join(",",moves)})");return true;},2));
        steps.Enqueue(("fight",()=>{
            if(crawler.Strike!=null)moves.Add(crawler.Strike.id);
            if(frames%60==0 && Flat(me.transform.position-crawler.transform.position)>2.6f)Put(Ground(crawler.transform.position+crawler.transform.forward*1.4f));
            if(frames%45==0)me.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(crawler.transform.position-me.transform.position,Vector3.up));
            return moves.Count>=3 && habits.FlurryStages>0 && !crawler.Committed;},30*90));
        steps.Enqueue(("fought",()=>{
            Ok(moves.Count>=3,$"on the ground it fights with several blows ({string.Join(", ",moves)})");
            Ok(habits.FlurryStages>0,$"its flurry lands more than one snap ({habits.FlurryStages} extra snaps)");
            Ok(def.attacks.Any(a=>a.id=="Lash" && a.advance>2) && def.attacks.Any(a=>a.id=="BodySweep") && def.attacks.Any(a=>a.id=="Curl" && a.armor>=100 && a.armorFrom==0) && def.attacks.Any(a=>a.id=="Descend" && !a.blockable),
                "a lunging lash, a body sweep, a defensive curl and the unblockable landing strike");
            return true;},2));
        // ---- Hurt: curls, then runs for a seam and climbs out of reach ----
        steps.Enqueue(("wound",()=>{
            int deal=crawler.Life.CurrentHealth-Mathf.FloorToInt(crawler.Life.maxHealth*.45f);
            crawler.Life.ReceiveHit(new CombatImpact(me.transform,crawler.transform.position+Vector3.up*.4f,"Test","Slash",deal,0,0,null,Vector3.forward,BodyPart.Body,1));
            return true;},2));
        steps.Enqueue(("curl",()=>{
            if(frames<3)return false;
            var c=crawler.data.attacks.First(a=>a.id=="Curl");var basis=def.attacks.First(a=>a.id=="Curl");
            Ok(c.weight>basis.weight*2,$"hurt, it curls up much more readily ({basis.weight:0.0} to {c.weight:0.0})");
            int deal=crawler.Life.CurrentHealth-Mathf.FloorToInt(crawler.Life.maxHealth*.3f);
            crawler.Life.ReceiveHit(new CombatImpact(me.transform,crawler.transform.position+Vector3.up*.4f,"Test","Slash",deal,0,0,null,Vector3.forward,BodyPart.Body,1));
            return true;},10));
        steps.Enqueue(("retreat",()=>habits.Retreats>0,30*6));
        steps.Enqueue(("climb",()=>habits.Now==Deepcrawler.Phase.Hanging,30*25));
        steps.Enqueue(("climbed",()=>{
            Ok(habits.Retreats==1 && habits.Climbs>0 && habits.Now==Deepcrawler.Phase.Hanging,$"badly hurt, it runs for a seam and climbs back to its perch ({habits.Retreats} retreat, {habits.Climbs} climbs)");
            Ok(crawler.transform.position.y-habits.Perch.Foot.y>3.5f,"up there, it is out of reach");
            return true;},2));
        steps.Enqueue(("rest",()=>frames>30*4,30*5));
        steps.Enqueue(("rested",()=>{
            Ok(habits.Now==Deepcrawler.Phase.Hanging && habits.Drops==1,$"and rests there a while instead of dropping straight back on the player below ({habits.Now}, {habits.Drops} drops)");
            return true;},2));
        // ---- Death ----
        steps.Enqueue(("kill",()=>{Put(world.Rooms[0].position);crawler.Life.ReceiveHit(new CombatImpact(me.transform,crawler.transform.position,"Test","Pierce",9999,0,0,null,Vector3.up,BodyPart.Body,1));return true;},2));
        steps.Enqueue(("fall",()=>crawler.GetComponent<Carvable>().CanCarve,30*8));
        steps.Enqueue(("dead",()=>{
            Ok(crawler.State==HuntState.Dead && Flat(crawler.transform.position-habits.Perch.Foot)<.5f && Mathf.Abs(crawler.transform.position.y-habits.Perch.Foot.y)<.3f,"killed on the ceiling, it falls to the floor below");
            Ok(crawler.GetComponent<Carvable>().CanCarve,"and can be carved there");
            Ok(def.harvest.Any(h=>h.guaranteed && h.item.id=="hollowdeep.deepcrawler.mandible") && def.harvest.Any(h=>h.item.id=="hollowdeep.deepcrawler.carapace") && def.harvest.Any(h=>h.item.id=="hollowdeep.deepcrawler.eye"),
                "carving gives mandibles, with a chance of carapace and lamp eyes");
            Ok(KinTuning.Live.Of(Tribe.Deepcrawler,Tribe.Scavenger)==Relation.Predator && KinTuning.Live.Of(Tribe.Deepcrawler,Tribe.Burrower)==Relation.Predator,"it preys on Scavengers and Burrowers");
            life.Invulnerable=false;
            return true;},2));
    }
}
