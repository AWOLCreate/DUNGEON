using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// The Gallery's spiral stair (KistaArchitecture.Undercroft) and the lower level it leads to (R41.16). Batch mode only.
//   Unity -batchmode -executeMethod StairsCheck.Run    (captures, the walk down and back up, then a seed sweep; -stairSeeds N)
//   Unity -batchmode -executeMethod StairsCheck.Shots  (captures only: from above, the stairwell and the landing; PNGs)
// Prints "STAIRS PASS/FAIL ...", "STAIRS DATA ..." and "STAIRS results N checks, M failures".
[InitializeOnLoad]
public static class StairsCheck
{
    const string Key="StairsCheck.batch";
    static IEnumerator job;
    static int count,errors,frame=-1;
    static float started;
    static StairsCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"STAIRS PASS ":"STAIRS FAIL ")+label);}
    static void Data(string line)=>Debug.Log("STAIRS DATA "+line);
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    public static void Run()=>Begin("all");
    public static void Shots()=>Begin("shots");
    public static void Entrance()=>Begin("entrance");
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("StairsCheck runs in batch mode");
        SessionState.SetString(Key,mode);
        SessionState.SetInt("Kista.Seed",int.Parse(Arg("-stairSeed","1")));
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
            if(Time.realtimeSinceStartup-started>6000)throw new TimeoutException("StairsCheck ran out of time");
            job??=Suite(mode);
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        Debug.Log($"STAIRS results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable Wait(float s){float until=Time.time+s;while(Time.time<until)yield return null;}
    static IEnumerable Frames(int n){for(int i=0;i<n;i++)yield return null;}
    static Vector3 Flat(Vector3 v){v.y=0;return v;}

    static PlayerAttack p;static Health hp;static CharacterController cc;static StarterAssets.FirstPersonController fpc;
    static void Put(Vector3 feet){bool was=cc.enabled;cc.enabled=false;p.transform.position=feet;cc.enabled=was;Physics.SyncTransforms();}
    static IEnumerator Regenerate(int seed,string expedition=null)
    {
        SessionState.SetInt("Kista.Seed",seed);
        DungeonGenerationDirector.RegenerateDungeon();
        // Re-entering the same expedition (as TrapCheck does): the rebuilt plan keeps the expedition's identity.
        if(expedition!=null)KistaWorld.Live.plan.expedition=expedition;
        foreach(var _ in Frames(12))yield return null;
    }
    static void Quiet(){foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))m.gameObject.SetActive(false);}

    static IEnumerator Suite(string mode)
    {
        for(int i=0;i<1800 && (!(p=Object.FindAnyObjectByType<PlayerAttack>()) || !KistaWorld.Live);i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        p=Object.FindAnyObjectByType<PlayerAttack>();hp=p.GetComponent<Health>();cc=p.GetComponent<CharacterController>();fpc=p.GetComponent<StarterAssets.FirstPersonController>();
        hp.ConfigureState(90000,90000,false);
        int seed=int.Parse(Arg("-stairSeed","1"));
        {var e=Regenerate(seed);while(e.MoveNext())yield return e.Current;}
        Quiet();
        {var e=ShotRun(seed);while(e.MoveNext())yield return e.Current;}
        if(mode=="entrance"){var e=EntranceRun(int.Parse(Arg("-stairSeeds","20")));while(e.MoveNext())yield return e.Current;}
        if(mode=="all")
        {
            {var e=WalkRun(seed);while(e.MoveNext())yield return e.Current;}
            {var e=CreatureRun(int.Parse(Arg("-stairCreatureSeed",seed.ToString())));while(e.MoveNext())yield return e.Current;}
            {var e=FallRun(seed);while(e.MoveNext())yield return e.Current;}
            {var e=SeedRun(int.Parse(Arg("-stairSeeds","20")));while(e.MoveNext())yield return e.Current;}
        }
    }

    // ---- The stairwell ------------------------------------------------------------------------------------------------
    // The Gallery whose spiral goes down to the lower level (a plan may hold more than one Gallery).
    static int Gallery(KistaWorld w){int i=w.plan.rooms.FindIndex(r=>r.theme=="Gallery" && r.ports.Length>1 && r.ports[1].kind==KistaPlan.StairPort && !string.IsNullOrEmpty(r.ports[1].link));return i>=0?i:w.plan.rooms.FindIndex(r=>r.theme=="Gallery");}
    static Vector3 Axis=>new(6,0,0);
    static IEnumerator ShotRun(int seed,int g=-1,string tag="")
    {
        var w=KistaWorld.Live;if(g<0)g=Gallery(w);
        if(g<0){Ok(false,$"seed {seed}: no Gallery room (the spiral stair stands in every Gallery)");yield break;}
        var room=w.Rooms[g];var r=w.plan.rooms[g];
        string dir="C:/Users/Titan/Documents/Dungeon-logs/Stairs";Directory.CreateDirectory(dir);
        Data($"seed {seed}: Gallery {r.id} at {room.position:F1}, {r.width}x{r.length}, form {r.form}; spiral stair axis {room.TransformPoint(Axis):F1}, foot {room.TransformPoint(Axis-Vector3.up*3.6f):F1}");
        fpc.enabled=false;
        var cam=new GameObject("Stairs camera").AddComponent<Camera>();cam.fieldOfView=70;cam.nearClipPlane=.05f;cam.farClipPlane=120;
        var rt=new RenderTexture(800,500,24);cam.targetTexture=rt;cam.enabled=false;
        // From above (the gallery floor, looking down the well), on the stair, and at its foot.
        var views=new (string name,Vector3 eye,Vector3 look)[]
        {
            ("top",new(4.6f,3.4f,-6.6f),new(7.2f,-3.6f,1.6f)),
            ("stairwell",Axis+Quaternion.Euler(0,150,0)*Vector3.forward*2.4f+Vector3.up*(-1.8f+1.6f),Axis+new Vector3(3.5f,-3.4f,0)),
            ("landing",new(3.4f,-3.6f+1.6f,-1.5f),new(8.6f,-2.2f,4.6f)),
            ("tunnel",new(7.6f,-3.6f+1.6f,5.8f),new(16f,-2.4f,6f)),
        };
        foreach(var v in views)
        {
            var eye=room.TransformPoint(v.eye);var look=room.TransformPoint(v.look);
            // On the Gallery's floor behind the camera: out of the picture, and near enough that the rooms round it are drawn
            // (a body set 80 m overhead left a deep Gallery undrawn: an empty capture).
            Put(room.TransformPoint(new Vector3(-r.width*.5f+2.5f,.05f,-r.length*.5f+2.5f)));
            cam.transform.position=eye;cam.transform.LookAt(look);
            foreach(var _ in Frames(3))yield return null;
            cam.Render();
            var was=RenderTexture.active;RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            RenderTexture.active=was;
            File.WriteAllBytes($"{dir}/seed{seed}{tag}_{v.name}.png",tex.EncodeToPNG());Object.Destroy(tex);
        }
        // The lower level: its landing hall from the door the stair passage comes in by.
        int hallIndex=StairEnd(w,g);if(hallIndex<0)hallIndex=w.plan.rooms.FindIndex(x=>x.level>0);
        if(hallIndex>=0)
        {
            var hall=w.Rooms[hallIndex];var hr=w.plan.rooms[hallIndex];
            var eye=hall.TransformPoint(new Vector3(0,1.6f,-hr.length*.5f+1.2f));
            cam.transform.position=eye;cam.transform.LookAt(hall.TransformPoint(new Vector3(0,1.4f,hr.length*.5f)));
            Put(eye-Vector3.up*1.6f-cam.transform.forward*1.2f);// near enough that the room is shown, behind the camera
            foreach(var _ in Frames(30))yield return null;
            cam.Render();var was=RenderTexture.active;RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=was;
            File.WriteAllBytes($"{dir}/seed{seed}{tag}_lowerhall.png",tex.EncodeToPNG());Object.Destroy(tex);
        }
        Object.Destroy(cam.gameObject);rt.Release();
        fpc.enabled=true;
        // Where the foot of the stair leads: every room reachable from it on the NavMesh other than the Gallery itself.
        var foot=room.TransformPoint(new Vector3(8.4f,-3.6f,3.2f));// under the highest treads, by the tunnel door
        int reach=0;string where="";
        if(NavMesh.SamplePosition(foot,out var hf,1.5f,NavMesh.AllAreas))
        {
            var path=new NavMeshPath();
            for(int i=0;i<w.Rooms.Length;i++)
            {
                if(i==g || !w.Rooms[i])continue;
                if(!NavMesh.SamplePosition(w.Rooms[i].position,out var hr,2.5f,NavMesh.AllAreas))continue;
                if(NavMesh.CalculatePath(hf.position,hr.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete)
                {
                    // Does the way leave by the stair (up through the Gallery's floor) or by a way of its own below?
                    bool up=path.corners.Any(c=>room.InverseTransformPoint(c).y>-.5f && Mathf.Abs(room.InverseTransformPoint(c).x)<r.width*.5f && Mathf.Abs(room.InverseTransformPoint(c).z)<r.length*.5f);
                    if(!up){reach++;where+=" "+w.plan.rooms[i].id;}
                }
            }
        }
        // This Gallery's own lower level (a plan holds one per stair, or one shared by several).
        var lower=hallIndex>=0?LowerGroup(w,hallIndex).Select(i=>w.plan.rooms[i]).ToList():new List<KistaPlan.Room>();
        Data($"seed {seed}: from the foot of the spiral, {reach} rooms are reached without climbing back into the Gallery:{where}; lower-level rooms in the plan: {lower.Count} ({string.Join(",",lower.Select(x=>x.id+" "+x.theme+" y"+x.center.y.ToString("F1")))})");
        Ok(reach>0 && lower.Count>0 && lower.All(x=>where.Contains(" "+x.id)),$"the spiral stair leads somewhere: from its foot {reach} rooms of a lower level are reached without going back up (captures in {dir})");
    }

    // ---- The walk: down the spiral, through the lower level, and back up ------------------------------------------
    static string Under(Vector3 at)=>Physics.Raycast(at+Vector3.up*.5f,Vector3.down,out var h,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?$"{h.collider.name}<{(h.collider.transform.parent?h.collider.transform.parent.name:"-")}> at {h.point.y:F2}":"nothing within 6 m";
    // Where a way that should be whole stops, and what stands there (carving obstacles and colliders within 4 m).
    static string Broken(Vector3 from,Vector3 to)
    {
        if(!NavMesh.SamplePosition(from,out var ha,2,NavMesh.AllAreas))return $"no mesh within 2 m of the start {from:F1}";
        if(!NavMesh.SamplePosition(to,out var hb,2.5f,NavMesh.AllAreas))return $"no mesh within 2.5 m of the goal {to:F1}";
        var path=new NavMeshPath();NavMesh.CalculatePath(ha.position,hb.position,NavMesh.AllAreas,path);
        if(path.corners.Length==0)return $"no path at all from {ha.position:F1} to {hb.position:F1}";
        var end=path.corners[^1];
        var obs=Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None).Where(o=>o.enabled && o.gameObject.activeInHierarchy && Vector3.Distance(o.transform.position,end)<5).Select(o=>$"{o.name}<{(o.transform.parent?o.transform.parent.name:"-")}> {Vector3.Distance(o.transform.position,end):F1} m, size {Vector3.Scale(o.size,o.transform.lossyScale):F1}, carve {o.carving}");
        var room=KistaWorld.Live?RoomGraph.RoomOf(end):-1;
        if(room>=0){var tr=KistaWorld.Live.Rooms[room];obs=obs.Concat(new[]{$"(in the room's frame: stop {tr.InverseTransformPoint(end):F1}, obstacles {string.Join(" ",Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None).Where(o=>o.enabled && o.gameObject.activeInHierarchy && Vector3.Distance(o.transform.position,end)<8).Select(o=>o.name.Split(' ')[0]+tr.InverseTransformPoint(o.transform.position).ToString("F1")))})"});}
        return $"path {path.status} with {path.corners.Length} corners stops at {end:F1} ({Vector3.Distance(end,hb.position):F1} m short of the goal, in {(room>=0?KistaWorld.Live.plan.rooms[room].id:"no room")}); under it {Under(end)}; obstacles near: {string.Join(" | ",obs)}";
    }
    static IEnumerator Walk(Vector3 from,Vector3 to,string label,List<string> log,Action<bool,float> done,Action<Vector3> each=null)
    {
        var path=new NavMeshPath();
        if(!NavMesh.SamplePosition(from,out var ha,2,NavMesh.AllAreas) || !NavMesh.SamplePosition(to,out var hb,2.5f,NavMesh.AllAreas)
           || !NavMesh.CalculatePath(ha.position,hb.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)
        {log.Add($"{label}: no complete NavMesh path; {Broken(from,to)}");done(false,0);yield break;}
        fpc.enabled=false;
        Put(ha.position+Vector3.up*.05f);
        float walked=0,lowest=float.MaxValue;var last=p.transform.position;float stall=0;int dodges=0;
        var corners=path.corners;
        for(int c=1;c<corners.Length;c++)
        {
            for(int f=0;f<30*40;f++)
            {
                var pos=p.transform.position;
                var d=Vector3.ProjectOnPlane(corners[c]-pos,Vector3.up);
                if(d.magnitude<.3f)break;
                // The body moves itself: 4 m/s toward the next corner, with gravity, so steps, treads and lips are climbed
                // (or not) exactly as the player's controller climbs them.
                var step=d.normalized*Mathf.Min(d.magnitude,4f/30)+Vector3.down*.35f;
                cc.Move(step);
                walked+=(p.transform.position-pos).magnitude;
                each?.Invoke(p.transform.position);
                lowest=Mathf.Min(lowest,p.transform.position.y);
                if(p.transform.position.y<Mathf.Min(corners[c-1].y,corners[c].y)-3f){log.Add($"{label}: FELL below the way near corner {c} {corners[c]} (from {corners[c-1]}), now at {p.transform.position} after {dodges} side-steps; floor under the last corner: {Under(corners[c-1])}");done(false,walked);yield break;}
                if((p.transform.position-last).magnitude<.02f)stall+=1f/30;else{stall=0;last=p.transform.position;}
                // Something the mesh does not know of (a boulder resting in a passage, an altar's block): step aside and go on, as a
                // player would (up to ten tries, alternating sides, wider each time).
                if(stall>.8f && dodges<10)
                {
                    var side=Vector3.Cross(Vector3.up,d.normalized)*((dodges%2==0)?1:-1);int len=10+dodges*6;dodges++;
                    var before=p.transform.position;
                    // Never off an edge (the well's rim, a pit's lip): a side-step stops where the floor does.
                    for(int k=0;k<len;k++){if(!Physics.Raycast(p.transform.position+side*.45f+Vector3.up*.5f,Vector3.down,1.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))break;cc.Move(side*4f/30-d.normalized*.02f+Vector3.down*.35f);yield return null;}
                    if(p.transform.position.y<before.y-3f){log.Add($"{label}: a side-step at {before} toward {side} dropped the body to {p.transform.position} (corner {c} {corners[c]})");done(false,walked);yield break;}
                    for(int k=0;k<len;k++){cc.Move(d.normalized*4f/30+Vector3.down*.35f);yield return null;}
                    stall=0;last=p.transform.position;continue;
                }
                if(stall>3)
                {
                    var ahead=p.transform.position+d.normalized*.45f+Vector3.up*.9f;
                    var inWay=Physics.OverlapCapsule(ahead+Vector3.down*.55f,ahead+Vector3.up*.4f,.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(x=>!x.transform.IsChildOf(p.transform)).Select(x=>$"{x.name}<{(x.transform.parent?x.transform.parent.name:"-")}> top {x.bounds.max.y-p.transform.position.y:F2}");
                    log.Add($"{label}: stuck at {p.transform.position:F2} on the way to corner {c} {corners[c]:F2}; in the way: {string.Join(", ",inWay)}");fpc.enabled=true;done(false,walked);yield break;
                }
                yield return null;
            }
        }
        bool there=Vector3.Distance(p.transform.position,hb.position)<1.2f;
        log.Add($"{label}: walked {walked:F1} m over {corners.Length} corners ({dodges} side-steps), lowest feet y {lowest:F1}, ended {Vector3.Distance(p.transform.position,hb.position):F2} m from the goal");
        fpc.enabled=true;
        done(there,walked);
    }
    static IEnumerator WalkRun(int seed)
    {
        var w=KistaWorld.Live;int g=Gallery(w);
        var lower=StairEnd(w,g)>=0?LowerGroup(w,StairEnd(w,g)):new List<int>();
        if(g<0 || lower.Count==0){Ok(false,"no lower level to walk");yield break;}
        var room=w.Rooms[g];
        var top=room.TransformPoint(new Vector3(4.7f,0,2.6f));
        // The far end of the lower level: its room furthest from the stair's foot.
        var foot=room.TransformPoint(Axis-Vector3.up*3.6f);
        int far=lower.OrderByDescending(i=>Vector3.Distance(w.Rooms[i].position,foot)).First();
        var goal=w.Rooms[far].position;
        var log=new List<string>();bool down=false,up=false;float dm=0,um=0;
        {var e=Walk(top,goal,"down",log,(ok,m)=>{down=ok;dm=m;});while(e.MoveNext())yield return e.Current;}
        float bottom=p.transform.position.y;
        {var e=Walk(goal,top,"up",log,(ok,m)=>{up=ok;um=m;});while(e.MoveNext())yield return e.Current;}
        foreach(var l in log)Data("walk "+l);
        float drop=room.position.y-bottom;
        Ok(down && up && drop>=10,$"the player walks from the Gallery floor down the spiral and through the lower level to its far room {w.plan.rooms[far].id} ({dm:F0} m, {drop:F1} m below the Gallery floor), and back up to the Gallery ({um:F0} m)");
        // The lower level is furnished by the same directors as the rest: dens, monsters, traps and clutter.
        var lowerRooms=lower.Select(i=>w.Rooms[i]).ToList();
        bool In(Vector3 at)=>lower.Any(i=>{var r=w.plan.rooms[i];var l=w.Rooms[i].InverseTransformPoint(at);return Mathf.Abs(l.x)<r.width*.5f+.5f && Mathf.Abs(l.z)<r.length*.5f+.5f && l.y>-4 && l.y<r.height;});
        int dens=w.GetComponentsInChildren<HuntSpawner>(true).Count(d=>In(d.transform.position));
        int clutter=lowerRooms.Sum(t=>t.GetComponentsInChildren<Transform>().Count(c=>c.name.StartsWith("Clutter ")));
        var ids=new HashSet<string>(lower.Select(i=>w.plan.rooms[i].id));
        var lowWays=w.plan.ways.Where(x=>ids.Contains(w.plan.rooms[x.a].id) && ids.Contains(w.plan.rooms[x.b].id) || x.b>=0 && ids.Contains(w.plan.rooms[x.b].id)).Select(x=>x.id).ToList();
        int traps=TrapDirector.Live?TrapDirector.Live.Placed.Count(t=>t && (ids.Contains(t.tile) || lowWays.Contains(t.tile))):0;
        Data($"lower level of seed {seed}: rooms {string.Join(",",lower.Select(i=>w.plan.rooms[i].id+" "+w.plan.rooms[i].theme+"/"+w.plan.rooms[i].form+" band "+w.plan.rooms[i].band))}; passages {string.Join(",",lowWays)}; dens {dens}, clutter {clutter}, traps {traps}");
        Ok(lower.Count>=2 && clutter>0,$"the lower level has rooms and paths of its own ({lower.Count} rooms, {lowWays.Count} passages, {clutter} clutter pieces) on the dungeon's NavMesh");
        Ok(w.Unreachable==0,$"every room, the lower level's included, is reachable both ways from the entrance (KistaWorld route check: {w.Unreachable} unreachable)");
    }


    // ---- From the entrance, down the spiral to the lower level and back (the person's report: the spiral ended in a
    // closed square). Every seed: the spiral's foot has a way out to every lower-level room without climbing back, and the
    // player walks entrance -> foot of the spiral -> far lower room -> foot -> entrance on their own controller.
    // Every Gallery's stair, on every day: the ruins are grown to day 3 first, then each Gallery (day 1, 2 or 3) is walked.
    // The lower room a Gallery's own stair passage goes down to; -1 when its stair goes nowhere.
    static int StairEnd(KistaWorld w,int g)
    {
        if(g<0)return -1;
        var r=w.plan.rooms[g];
        if(r.theme!="Gallery" || r.ports.Length<2 || r.ports[1].kind!=KistaPlan.StairPort || string.IsNullOrEmpty(r.ports[1].link))return -1;
        var way=w.plan.ways.FirstOrDefault(x=>x.id==r.ports[1].link);
        return way==null?-1:way.a==g?way.b:way.a;
    }
    // The lower-level rooms joined to a hall by ways on the lower level.
    static List<int> LowerGroup(KistaWorld w,int hall)
    {
        var seen=new List<int>{hall};
        for(int k=0;k<seen.Count;k++)
            foreach(var way in w.plan.ways)
            {
                int o=way.a==seen[k]?way.b:way.b==seen[k]?way.a:-1;
                if(o>=0 && w.plan.rooms[o].level>0 && !seen.Contains(o))seen.Add(o);
            }
        return seen;
    }
    static IEnumerator EntranceRun(int seeds)
    {
        int ok=0,trod=0,landingOpen=0,galleries=0,nowhere=0,shared=0,later=0,cloisters=0;string bad="",lost="";
        var shots=new HashSet<int>{1,7,13};
        var list=Arg("-stairSeedList","")!=""?Arg("-stairSeedList","").Split(',').Select(int.Parse).ToList():Enumerable.Range(1,seeds).ToList();seeds=list.Count;
        int dayTo=int.Parse(Arg("-stairDays","3"));
        var shotPairs=new HashSet<int>();
        foreach(int seed in list)
        {
            {var e=Regenerate(seed);while(e.MoveNext())yield return e.Current;}
            var w=KistaWorld.Live;
            void Descents(){if(w.plan.descentLog!=null)foreach(var line in w.plan.descentLog.Where(l=>l.StartsWith($"day {w.plan.day} "))){Data($"seed {seed} descent {line}");if(line.Contains("Cloister"))cloisters++;}}
            Descents();
            while(w.plan.day<dayTo){if(!w.Grow()){var lr=w.plan.rooms[w.plan.last];var door=w.transform.TransformPoint(lr.ports[0].floor);lost+=$" {seed}(day {w.plan.day+1} did not grow; entrance to the frontier door of {lr.id}: {Broken(w.Rooms[0].position,door+(w.Rooms[w.plan.last].position-door).normalized*2)})";break;}Descents();foreach(var _ in Frames(12))yield return null;}
            Quiet();
            foreach(var tm in TrapMechanism.All.ToArray()){if(!tm)continue;if(tm is SpikePit sp)sp.threshold=1e6f;tm.enabled=false;}
            DayClock.SetHour(7);
            var gals=Enumerable.Range(0,w.plan.rooms.Count).Where(i=>w.plan.rooms[i].theme=="Gallery").ToList();
            if(gals.Count==0){bad+=$" {seed}(no Gallery)";}
            var shown=new HashSet<int>();
            foreach(int g in gals)
            {
                galleries++;
                var room=w.Rooms[g];var r=w.plan.rooms[g];
                int hall=StairEnd(w,g);
                if(hall<0){nowhere++;bad+=$" {seed}/{r.id}(day {r.day}: its stair goes nowhere)";continue;}
                if(r.day>1)later++;
                var lower=LowerGroup(w,hall);
                bool isShared=gals.Any(o=>o!=g && StairEnd(w,o) is int h2 && h2>=0 && LowerGroup(w,h2).Contains(hall));
                if(isShared)shared++;
                // The walk is about the stair and the ways: traps inert, the clock in the morning (a long series runs past midnight,
                // when the day clock carries the player out to the caravan).
                DayClock.SetHour(7);
                // Captures: seeds 1, 7, 13 (first Gallery), and the first Gallery after the first one that is found.
                // Captures (top, stairwell, landing, tunnel, lower hall): the first Gallery of seeds 1, 7, 13, and two Galleries
                // each of the first four seeds that hold more than one (and of seed 3, where QA found the closed square).
                bool pair=gals.Count>1 && (seed==3 || shotPairs.Count<4 || shotPairs.Contains(seed)) && shown.Count<2;
                if(shots.Contains(seed) && shown.Count==0 || pair)
                {
                    if(pair)shotPairs.Add(seed);
                    shown.Add(g);
                    var e=ShotRun(seed,g,"_"+r.id+"_day"+r.day);while(e.MoveNext())yield return e.Current;
                }
                var foot=room.TransformPoint(new Vector3(8.4f,-3.6f,3.2f));
                int open=0;
                if(NavMesh.SamplePosition(foot,out var hf,1.5f,NavMesh.AllAreas))
                    foreach(int i in lower)
                    {
                        var path=new NavMeshPath();
                        if(!NavMesh.SamplePosition(w.Rooms[i].position,out var hr,2.5f,NavMesh.AllAreas) || !NavMesh.CalculatePath(hf.position,hr.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)continue;
                        if(!path.corners.Any(c=>{var l=room.InverseTransformPoint(c);return l.y>-.5f && Mathf.Abs(l.x)<r.width*.5f && Mathf.Abs(l.z)<r.length*.5f;}))open++;
                    }
                bool landing=open==lower.Count;if(landing)landingOpen++;
                else
                {
                    // Where the stair passage stops being whole: its first step the foot cannot reach.
                    var stair=w.plan.ways.First(x=>x.id==r.ports[1].link);
                    for(int j=0;j<stair.steps.Length;j++)
                    {
                        var at=w.transform.TransformPoint(stair.steps[j]);var pth=new NavMeshPath();
                        if(NavMesh.SamplePosition(at,out var hs,1.5f,NavMesh.AllAreas) && NavMesh.CalculatePath(hf.position,hs.position,NavMesh.AllAreas,pth) && pth.status==NavMeshPathStatus.PathComplete)continue;
                        Data($"seed {seed} {r.id}: stair passage {stair.id} ({stair.style}, {stair.steps.Length} steps) is cut at step {j} {at:F1}: {Broken(foot,at)}; colliders there: {string.Join(", ",Physics.OverlapSphere(at+Vector3.up,2.5f,~0,QueryTriggerInteraction.Ignore).Select(x=>x.name+"<"+(x.transform.parent?x.transform.parent.name:"-")+">").Distinct().Take(14))}");
                        break;
                    }
                }
                int far=lower.OrderByDescending(i=>Vector3.Distance(w.Rooms[i].position,foot)).First();
                var entrance=w.Rooms[0].position;var goal=w.Rooms[far].position;
                var log=new List<string>();bool a=false,b=false,c=false,d2=false;float m1=0,m2=0,m3=0,m4=0;
                // On the treads of this Gallery's own spiral: within the well, between its floor and its foot.
                float downHi=-9,downLo=9,upHi=-9,upLo=9;
                bool Tread(Vector3 at,out float y){var l=room.InverseTransformPoint(at);y=l.y;float rad=new Vector2(l.x-Axis.x,l.z-Axis.z).magnitude;return rad>.6f && rad<3.8f && l.y<-.5f && l.y>-3.3f;}
                {var e=Walk(entrance,foot,"entrance to the spiral's foot",log,(k,m)=>{a=k;m1=m;},at=>{if(Tread(at,out float y)){downHi=Mathf.Max(downHi,y);downLo=Mathf.Min(downLo,y);}});while(e.MoveNext())yield return e.Current;}
                float footY=p.transform.position.y;
                if(a){var e=Walk(foot,goal,"foot to the far lower room",log,(k,m)=>{b=k;m2=m;});while(e.MoveNext())yield return e.Current;}
                if(b){var e=Walk(goal,foot,"back to the foot",log,(k,m)=>{c=k;m3=m;});while(e.MoveNext())yield return e.Current;}
                if(c){var e=Walk(foot,entrance,"up the spiral to the entrance",log,(k,m)=>{d2=k;m4=m;},at=>{if(Tread(at,out float y)){upHi=Mathf.Max(upHi,y);upLo=Mathf.Min(upLo,y);}});while(e.MoveNext())yield return e.Current;}
                // Both ways by the treads themselves (not round by some other stair): from near the Gallery floor to near the foot.
                bool trodDown=downHi>-1.2f && downLo<-2.6f,trodUp=upHi>-1.2f && upLo<-2.6f;
                if(trodDown && trodUp)trod++;else if(a && d2)log.Add($"not by the spiral's own treads (down {downLo:F1}..{downHi:F1}, up {upLo:F1}..{upHi:F1})");
                bool deep=room.position.y-footY>3;
                bool pass=landing && a && b && c && d2 && deep && trodDown && trodUp;
                if(pass)ok++;else bad+=$" {seed}/{r.id}({(landing?"":$"landing reaches {open} of {lower.Count} lower rooms; ")}{string.Join("; ",log)})";
                Data($"seed {seed}: Gallery {r.id} (day {r.day}), stair to {w.plan.rooms[hall].id}{(isShared?" (shared level)":"")}, lower {string.Join(",",lower.Select(i=>w.plan.rooms[i].id+" "+w.plan.rooms[i].theme))}; the foot reaches {open} of {lower.Count} by its own way; walked entrance->foot {m1:F0} m (foot {room.position.y-footY:F1} m below), foot->{w.plan.rooms[far].id} {m2:F0} m, back {m3:F0} m, up {m4:F0} m: {(pass?"ok":"FAILED")}");
            }
        }
        Data($"{galleries} Galleries on {seeds} seeds grown to day {dayTo}: {later} laid out on day 2 or 3, {shared} on a shared lower level, {nowhere} whose stair goes nowhere; {cloisters} would-be Galleries built as Cloisters for want of room{lost}");
        Ok(lost=="",$"every seed grows to day {dayTo}{lost}");
        Ok(nowhere==0 && galleries>=seeds,$"every Gallery's spiral stair has a stair passage down to a lower level: {galleries-nowhere} of {galleries} Galleries on {seeds} seeds, days 1 to {dayTo} ({later} grown later, {shared} sharing a level)");
        Ok(landingOpen==galleries,$"no spiral stair's foot is a closed square: for {landingOpen} of {galleries} Galleries the landing has a way out to every room of its lower level without climbing back{bad}");
        Ok(trod==galleries,$"each walk goes down and comes up by that Gallery's own spiral treads (from its floor to its foot, 3.6 m): {trod} of {galleries}");
        Ok(ok==galleries,$"the player walks from the entrance down each Gallery's spiral stair into its lower level's far room and back up to the entrance: {ok} of {galleries} Galleries on {seeds} seeds");
    }
    // ---- A fall into the lower route (R41.16): the false floor over the tunnel -----------------------------------------
    static SpikePit DropOf(){var d=TrapDirector.Live;return d?d.Placed.OfType<SpikePit>().FirstOrDefault(x=>x && x.FalseFloor):null;}
    static IEnumerator FallRun(int seed)
    {
        {var e=Regenerate(seed);while(e.MoveNext())yield return e.Current;}
        Quiet();
        var w=KistaWorld.Live;int g=Gallery(w);var room=w.Rooms[g];var r=w.plan.rooms[g];
        foreach(var l in TrapDirector.Live.Log.Where(l=>l.Contains("false floor")).TakeLast(6))Data("director: "+l);
        var pit=DropOf();
        if(!pit){Ok(false,$"seed {seed}: no false floor over the stair tunnel");yield break;}
        float floorY=pit.FloorY,depth=pit.depth;var hole=pit.transform.position;
        bool overBefore=NavMesh.SamplePosition(hole,out var mo,.3f,NavMesh.AllAreas) && Mathf.Abs(mo.position.y-floorY)<.2f;
        bool underBefore=NavMesh.SamplePosition(hole+Vector3.down*depth,out var mu,.6f,NavMesh.AllAreas) && Mathf.Abs(mu.position.y-(floorY-depth))<.3f;
        Data($"false floor {pit.id} at room-local {room.InverseTransformPoint(hole):F1}, hole {pit.half.x*2:F2} x {pit.half.y*2:F2} m, holds {pit.threshold:F0} kg, clues {string.Join("+",pit.clues)}; NavMesh over the cover {overBefore}, in the tunnel under it {underBefore}");
        // Captures: the cover from the Gallery floor, as a player comes to it.
        var cam=new GameObject("Stairs camera").AddComponent<Camera>();cam.fieldOfView=70;cam.nearClipPlane=.05f;cam.farClipPlane=120;
        var rt=new RenderTexture(800,500,24);cam.targetTexture=rt;cam.enabled=false;
        void Shot(string name,Vector3 eye,Vector3 look)
        {
            cam.transform.position=eye;cam.transform.LookAt(look);cam.Render();
            var was=RenderTexture.active;RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=was;
            File.WriteAllBytes($"C:/Users/Titan/Documents/Dungeon-logs/Stairs/seed{seed}_{name}.png",tex.EncodeToPNG());Object.Destroy(tex);
        }
        var approach=room.TransformPoint(room.InverseTransformPoint(hole)+new Vector3(-3.2f,0,0));
        Put(approach+Vector3.back*.01f-room.right*1.5f);
        foreach(var _ in Frames(3))yield return null;
        Shot("falsefloor_closed",approach+Vector3.up*1.6f,hole);
        // The player walks onto it.
        hp.ConfigureState(200,200,false);
        fpc.enabled=true;
        Put(hole+Vector3.up*.05f);
        int before=hp.CurrentHealth;float t0=Time.time;bool fell=false;
        while(Time.time-t0<8){if(TrapWeight.Feet(hp)<floorY-depth+.4f){fell=true;break;}yield return null;}
        foreach(var _ in Wait(2.5f))yield return null;
        int lost=before-hp.CurrentHealth;
        var feet=TrapWeight.Feet(hp);
        bool stonesDown=pit.stones.All(s=>s && s.position.y<floorY-1);
        bool colliderGone=!Physics.Raycast(hole+Vector3.up*1.2f,Vector3.down,out var hit,2.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<PlayerAttack>();
        bool carved=!NavMesh.SamplePosition(hole,out var c2,.3f,NavMesh.AllAreas) || c2.position.y<floorY-1;
        bool underAfter=NavMesh.SamplePosition(hole+Vector3.down*depth,out var mu2,.6f,NavMesh.AllAreas) && Mathf.Abs(mu2.position.y-(floorY-depth))<.3f;
        Shot("falsefloor_open",approach+Vector3.up*1.6f,hole+Vector3.down*1.5f);
        Shot("falsefloor_below",room.TransformPoint(new Vector3(KistaPlan.UndercroftDepth*0+7.6f,-3.6f+1.6f,KistaPlan.UndercroftTunnelZ)),hole+Vector3.down*2.2f);
        Data($"the player stepped on it: fell {fell}, feet {feet-floorY:F2} m from the Gallery floor, lost {lost} health (fall damage {pit.fallDamage}), falls counted {pit.Falls}, state {pit.State}; stones down {stonesDown}, no collider over the hole {colliderGone}, NavMesh carved over it {carved}, tunnel floor still on the mesh {underAfter}");
        Ok(overBefore && underBefore && fell && Mathf.Abs(feet-(floorY-depth))<.4f && lost==pit.fallDamage && pit.Falls==1 && stonesDown && colliderGone && carved && underAfter,
            $"the false floor in the stair Gallery gives way under the player: a {depth:F1} m fall into the tunnel, hurt once ({lost} of {pit.fallDamage}), the stones, the floor's collider and the NavMesh all open over the hole and the tunnel floor stays walkable");
        // The way on from where it fell: down into the lower level, or back up the spiral.
        var lower=LowerGroup(w,StairEnd(w,g));
        var log=new List<string>();bool down=false,up=false;float dm=0,um=0;
        var landing=p.transform.position;
        {var e=Walk(landing,w.Rooms[lower[0]].position,"from the landing down",log,(ok,m)=>{down=ok;dm=m;});while(e.MoveNext())yield return e.Current;}
        {var e=Walk(w.Rooms[lower[0]].position,room.TransformPoint(new Vector3(-r.width*.25f,0,0)),"back up to the Gallery",log,(ok,m)=>{up=ok;um=m;});while(e.MoveNext())yield return e.Current;}
        foreach(var l in log)Data("fall walk "+l);
        Ok(down && up && hp.CurrentHealth>0,$"whoever survives the fall walks on: into the lower level ({dm:F0} m) and back up the spiral to the Gallery floor ({um:F0} m)");
        // Re-entry: the same expedition's ruins built again keep the hole open.
        string state=pit.State.ToString();string pid=pit.id;
        {var e=Regenerate(seed,w.plan.expedition);while(e.MoveNext())yield return e.Current;}
        Quiet();
        var again=DropOf();
        bool kept=again && again.id==pid && again.State.ToString()==state && again.Open && again.stones.All(s=>s && s.position.y<again.FloorY-1);
        Ok(kept,$"re-entering the same expedition, {pid} is still open ({(again?again.State.ToString():"gone")}, was {state}; stones down, no cover)");
        // A creature that does not know of it: a Hound on a weak cover goes through, is hurt once, and walks on.
        SpikePit weak=null;int wseed=seed;
        for(int s=seed+1;s<seed+12 && !weak;s++)
        {
            var e=Regenerate(s);while(e.MoveNext())yield return e.Current;
            var d=DropOf();if(d && d.threshold<48/* TrapWeight: a Hound */){weak=d;wseed=s;}
        }
        if(!weak){Ok(false,"no seed with a weak false floor within 11 seeds for the Hound");Object.Destroy(cam.gameObject);rt.Release();yield break;}
        Quiet();
        w=KistaWorld.Live;
        // Out of the way (in the entrance room): not over the cover, and nowhere the Hound would go for.
        Put(w.Rooms[0].position+Vector3.up*1.2f);
        var def=Resources.Load<MonsterDefinition>("Hunt/Hound");
        var ecoWas=EcologyTuning.Live;var eco=Object.Instantiate(ecoWas);EcologyTuning.Swap(eco);eco.Of(Tribe.Hound).roamEvery=100000;
        PopulationLedger.Force=SimTier.Full;
        var h=CreatureVariants.Spawn(def,weak.transform.position+Vector3.up*.05f,Quaternion.identity,w.transform);
        var life=h.GetComponent<Health>();
        yield return null;
        int hb=life.CurrentHealth;t0=Time.time;bool hfell=false;
        while(Time.time-t0<8){if(h.transform.position.y<weak.FloorY-weak.depth+.4f){hfell=true;break;}yield return null;}
        foreach(var _ in Wait(3))yield return null;
        int hlost=hb-life.CurrentHealth;
        var agent=h.GetComponent<UnityEngine.AI.NavMeshAgent>();
        for(int k=0;k<120 && !life.IsDead && agent && !agent.isOnNavMesh;k++)yield return null;
        var lw=Enumerable.Range(0,w.plan.rooms.Count).First(i=>w.plan.rooms[i].level>0);
        // Once it has shaken off the landing (a flinch refuses an order).
        bool sent=false;t0=Time.time;
        while(!sent && !life.IsDead && Time.time-t0<8){sent=h.Resettle(RoomGraph.Position(lw));if(!sent)yield return null;}
        if(!sent)Data($"hound would not set off: state {h.State}, target {(h.Target?h.Target.name:"none")}, committed {h.Committed}, on mesh {(agent?agent.isOnNavMesh:false)}, at {h.transform.position:F1}");
        t0=Time.time;
        while(sent && h.Migrating && Time.time-t0<120)yield return null;
        bool walkedOn=!life.IsDead && RoomGraph.RoomOf(h.transform.position)==lw;
        bool credit=TrapDamage.Last(life,out var th) && !TrapDamage.PlayerCredit(th);
        Data($"seed {wseed}: a Hound ({TrapWeight.Of(life):F0} kg) on {weak.id} (holds {weak.threshold:F0} kg): fell {hfell}, lost {hlost} (fall damage {weak.fallDamage}), falls {weak.Falls}, state {weak.State}; sent on to {w.plan.rooms[lw].id}: {sent}, there {walkedOn}; no player credit for the trap's harm {credit}");
        Ok(hfell && hlost==weak.fallDamage && weak.Falls==1 && walkedOn && credit,$"an unknowing Hound breaks a weak false floor, falls into the tunnel hurt once, and walks on into the lower level (seed {wseed})");
        PopulationLedger.Force=null;EcologyTuning.Swap(ecoWas);
        Object.Destroy(h.gameObject);Object.Destroy(cam.gameObject);rt.Release();
    }

    // ---- Every expedition has its lower level --------------------------------------------------------------------------
    // ---- Creatures use the stair too: a Hound sent to a neighbouring room walks there, lower level to lower level and
    // up the spiral into the Gallery, by the same roaming move the ecology uses (Resettle), at full simulation.
    static IEnumerator CreatureRun(int seed)
    {
        {var e=Regenerate(seed);while(e.MoveNext())yield return e.Current;}
        Quiet();
        Put(p.transform.position+Vector3.up*80);
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        var w=KistaWorld.Live;int g=Gallery(w);
        var lower=Enumerable.Range(0,w.plan.rooms.Count).Where(i=>w.plan.rooms[i].level>0).ToList();
        bool Gal(int i)=>w.plan.rooms[i].theme=="Gallery";
        var def=Resources.Load<MonsterDefinition>("Hunt/Hound");
        PopulationLedger.Force=SimTier.Full;
        // Left to itself it would rest and then pick its own next room (or go and look at a noise): it only walks where sent.
        var ecoWas=EcologyTuning.Live;var eco=Object.Instantiate(ecoWas);EcologyTuning.Swap(eco);eco.Of(Tribe.Hound).roamEvery=100000;
        var legs=new List<(int from,int to)>();
        // -stairCreatureAll 1: every join of the dungeon, upper rooms too (to tell a lower-level fault from one everywhere).
        var from0=Arg("-stairCreatureAll","0")=="1"?Enumerable.Range(1,w.plan.rooms.Count-1).ToList():lower;
        foreach(var a in from0)foreach(var b in RoomGraph.Neighbours(a))if(b>0 && RoomGraph.Suits(def,a))legs.Add((a,b));
        int made=0,upstairs=0;
        foreach(var (from,to) in legs)
        {
            // It sets out from inside the doorway the join leaves by: the joins are what is tested here, not the way out of the
            // room's own furniture (a creature set down on a pit's stair is a separate matter: see -stairCreatureAll).
            var way=w.plan.ways.Find(x=>x.a==from && x.b==to || x.a==to && x.b==from);
            var door=way!=null?Array.Find(w.plan.rooms[from].ports,x=>x.link==way.id):null;
            var setOff=RoomGraph.Position(from);
            if(door!=null){var d=w.Rooms[from].parent.TransformPoint(door.floor);/* plan points are in the shell's frame */var c=w.Rooms[from].position;c.y=d.y;setOff=d+(c-d).normalized*2.5f;}
            if(!HuntSpawner.Space(setOff,def.radius,def.height,out var spot)){Data($"hound leg {w.plan.rooms[from].id}->{w.plan.rooms[to].id}: no room to set it down");continue;}
            var h=CreatureVariants.Spawn(def,spot,Quaternion.identity,w.transform);
            foreach(var _ in Frames(10))yield return null;
            // The Gallery's own floor, west of the well (RoomGraph's point for the Gallery is the nearest mesh to its centre: the undercroft).
            var goal=Gal(to)?w.Rooms[to].TransformPoint(new Vector3(-6,0,0)):RoomGraph.Position(to);
            // A den has to have room for the body (HuntSpawner.Space moves it to the nearest free spot, which past the
            // clutter can be a tread of the spiral): take the first spot on the Gallery's own floor.
            if(Gal(to))foreach(var lp in new[]{new Vector3(-6,0,0),new Vector3(-4,0,-4),new Vector3(-4,0,4),new Vector3(-8,0,-3),new Vector3(-8,0,3),new Vector3(-2,0,0)})
                if(HuntSpawner.Space(w.Rooms[to].TransformPoint(lp),def.radius,def.height,out var fs) && w.Rooms[to].InverseTransformPoint(fs).y>-.5f){goal=fs;break;}
            bool sent=h.Resettle(goal);
            float t0=Time.time;var track=new List<string>();Vector3 last=h.transform.position;float walked=0,nextNote=0;bool reached=false;
            while(sent && h.Migrating && Time.time-t0<150)
            {
                walked+=(h.transform.position-last).magnitude;last=h.transform.position;
                if(RoomGraph.RoomOf(h.transform.position)==to && (!Gal(to) || w.Rooms[to].InverseTransformPoint(h.transform.position).y>-1.5f))reached=true;
                if(Time.time>=nextNote){nextNote=Time.time+4;track.Add($"{Time.time-t0:0}s {w.transform.InverseTransformPoint(h.transform.position):F1} {h.State}");}
                yield return null;
            }
            int at=RoomGraph.RoomOf(h.transform.position);
            // Into the Gallery means up on its floor, not under it at the foot of the spiral.
            bool ok=sent && (reached || at==to) && (reached || !Gal(to) || w.Rooms[to].InverseTransformPoint(h.transform.position).y>-1.5f);
            var toRoom=w.Rooms[to];
            Data($"hound leg {w.plan.rooms[from].id}->{w.plan.rooms[to].id}: goal {toRoom.InverseTransformPoint(h.Origin):F1} in the goal room's frame, ended at {toRoom.InverseTransformPoint(h.transform.position):F1}");
            if(!ok)
            {
                var fromRoom=w.Rooms[from];
                var path=new NavMeshPath();
                if(NavMesh.SamplePosition(h.transform.position,out var na,1.5f,NavMesh.AllAreas) && NavMesh.SamplePosition(RoomGraph.Position(to),out var nb,3,NavMesh.AllAreas))
                    NavMesh.CalculatePath(na.position,nb.position,NavMesh.AllAreas,path);
                Data($"hound leg {w.plan.rooms[from].id}->{w.plan.rooms[to].id} stuck: path {path.status}, corners (from-room frame) {string.Join(" ",path.corners.Take(8).Select(c=>fromRoom.InverseTransformPoint(c).ToString("F1")))}");
                var pos=h.transform.position;
                if(path.corners.Length>1)
                {
                    var dir=path.corners[1]-pos;dir.y=0;
                    var hits=Physics.SphereCastAll(pos+Vector3.up*.6f,def.radius*.9f,dir.normalized,Mathf.Min(6,dir.magnitude),~0,QueryTriggerInteraction.Ignore);
                    Data($"  in the way toward the next corner: {string.Join(", ",hits.Where(x=>!x.transform.IsChildOf(h.transform)).Select(x=>$"{x.collider.name} ({x.collider.GetType().Name}, parent {(x.transform.parent?x.transform.parent.name:"-")}) at {x.distance:F1} m"))}");
                    var near=Physics.OverlapSphere(pos+Vector3.up*.6f,1.5f,~0,QueryTriggerInteraction.Ignore).Where(c=>!c.transform.IsChildOf(h.transform)).Select(c=>$"{c.name}({(c.transform.parent?c.transform.parent.name:"-")})");
                    Data($"  within 1.5 m: {string.Join(", ",near)}");
                }
                // A look at where it stuck: from 7 m up, and from behind at eye height.
                var cam=new GameObject("Stairs camera").AddComponent<Camera>();cam.fieldOfView=70;cam.nearClipPlane=.05f;cam.farClipPlane=120;
                var rt=new RenderTexture(800,500,24);cam.targetTexture=rt;cam.enabled=false;
                var ahead=path.corners.Length>1?Flat(path.corners[Mathf.Min(3,path.corners.Length-1)]-pos).normalized:Vector3.forward;
                foreach(var (name,eye,look) in new[]{("above",pos+Vector3.up*7-ahead*2,pos+ahead*2),("behind",pos-ahead*3+Vector3.up*1.4f,pos+ahead*3)})
                {
                    Put(pos-ahead*5);// rooms far from the player are not drawn
                    cam.transform.position=eye;cam.transform.LookAt(look);
                    foreach(var _ in Frames(2))yield return null;
                    cam.Render();var was=RenderTexture.active;RenderTexture.active=rt;
                    var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=was;
                    File.WriteAllBytes($"C:/Users/Titan/Documents/Dungeon-logs/Stairs/seed{seed}_stuck_{w.plan.rooms[from].id}_{name}.png",tex.EncodeToPNG());Object.Destroy(tex);
                }
                Object.Destroy(cam.gameObject);rt.Release();
                Put(p.transform.position+Vector3.up*80);
            }
            if(ok){made++;if(Gal(to))upstairs++;}
            Data($"hound leg {w.plan.rooms[from].id} {w.plan.rooms[from].form}{(w.plan.rooms[from].level>0?" lower":"")}->{w.plan.rooms[to].id} {w.plan.rooms[to].form}{(Gal(to)?" (up the spiral)":"")}: sent {sent}, ended in {(at>=0?w.plan.rooms[at].id:"-")} after {Time.time-t0:0} s, walked {walked:0} m; {string.Join(" | ",track.Take(30))}");
            Object.Destroy(h.gameObject);
            foreach(var _ in Frames(3))yield return null;
        }
        PopulationLedger.Force=null;EcologyTuning.Swap(ecoWas);
        Ok(legs.Count>0 && made==legs.Count && upstairs>0,$"a Hound walks every join of the lower level on its own, up the spiral into the Gallery included ({made} of {legs.Count} legs, {upstairs} up the stair)");
    }

    // Every patch of walkable floor in the Gallery, on its floor and down in the undercroft and tunnel, that has no whole way
    // to the entrance (a creature standing there could go nowhere). "" when there is none.
    static string Islands(KistaWorld w,int g)
    {
        if(g<0)return "no Gallery";
        var room=w.Rooms[g];var r=w.plan.rooms[g];
        if(!NavMesh.SamplePosition(RoomGraph.Position(0),out var gate,3,NavMesh.AllAreas))return "no entrance on the mesh";
        var path=new NavMeshPath();var cut=new List<string>();var seen=new HashSet<Vector3Int>();
        foreach(float y in new[]{0f,-3.6f})
            for(float x=-r.width*.5f+.5f;x<r.width*.5f+12;x+=1)
                for(float z=-r.length*.5f+.5f;z<r.length*.5f;z+=1)
                {
                    if(!NavMesh.SamplePosition(room.TransformPoint(new Vector3(x,y,z)),out var hit,.45f,NavMesh.AllAreas))continue;
                    var key=Vector3Int.RoundToInt(hit.position*2);if(!seen.Add(key))continue;
                    if(NavMesh.CalculatePath(hit.position,gate.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete)continue;
                    cut.Add(room.InverseTransformPoint(hit.position).ToString("F1"));
                }
        return cut.Count==0?"":$"{cut.Count} cut-off points in {r.id} (its frame): {string.Join(" ",cut.Take(12))}";
    }

    static IEnumerator SeedRun(int seeds)
    {
        int with=0,dens=0,traps=0,grew=0,islands=0,drops=0,gals=0;string missing="",islandNote="",dropNote="",stuck="",blind="";
        var list=Arg("-stairSeedList","")!=""?Arg("-stairSeedList","").Split(',').Select(int.Parse).ToList():Enumerable.Range(1,seeds).ToList();seeds=list.Count;
        foreach(int seed in list)
        {
            var e=Regenerate(seed);while(e.MoveNext())yield return e.Current;
            var w=KistaWorld.Live;
            var lower=w.plan.rooms.Where(x=>x.level>0).ToList();
            if(lower.Count>=2 && w.Unreachable==0)with++;else missing+=$" {seed}({lower.Count} rooms, {w.Unreachable} unreachable)";
            bool cut=false;for(int gi=0;gi<w.plan.rooms.Count;gi++){if(w.plan.rooms[gi].theme!="Gallery")continue;gals++;if(StairEnd(w,gi)<0)blind+=$" {seed}/{w.plan.rooms[gi].id}";string isl=Islands(w,gi);if(isl!=""){cut=true;islandNote+=$" seed {seed}: {isl};";}}
            if(cut)islands++;
            var drop=DropOf();if(drop)drops++;else dropNote+=$" {seed}({TrapDirector.Live.Log.LastOrDefault(l=>l.Contains("false floor"))})";
            var ids=new HashSet<string>(lower.Select(x=>x.id));
            traps+=TrapDirector.Live.Placed.Count(t=>t && ids.Contains(t.tile));
            var li=Enumerable.Range(0,w.plan.rooms.Count).Where(i=>w.plan.rooms[i].level>0).ToList();
            dens+=w.GetComponentsInChildren<HuntSpawner>(true).Count(d=>li.Any(i=>{var r=w.plan.rooms[i];var l=w.Rooms[i].InverseTransformPoint(d.transform.position);return Mathf.Abs(l.x)<r.width*.5f+.5f && Mathf.Abs(l.z)<r.length*.5f+.5f && l.y>-4 && l.y<r.height;}));
            // Two nights: the ruins of day 2 and of day 3, each with whatever lower levels its new Galleries bring.
            bool g2=w.Grow();if(g2)foreach(var _ in Frames(12))yield return null;
            bool g3=g2 && w.Grow();if(g3)foreach(var _ in Frames(12))yield return null;
            if(g2 && g3)grew++;else stuck+=$" {seed}(day {(g2?3:2)})";
            for(int gi=0;gi<w.plan.rooms.Count;gi++)if(w.plan.rooms[gi].theme=="Gallery" && w.plan.rooms[gi].day>1){gals++;if(StairEnd(w,gi)<0)blind+=$" {seed}/{w.plan.rooms[gi].id}";string isl=Islands(w,gi);if(isl!=""){islands++;islandNote+=$" seed {seed} day {w.plan.rooms[gi].day}: {isl};";}}
            Data($"seed {seed}: lower level {string.Join(",",lower.Select(x=>$"{x.id} {x.theme} y{x.center.y:F0}"))}; day {w.plan.day} rooms {w.plan.rooms.Count}, unreachable {w.Unreachable}");
        }
        Ok(with==seeds,$"every expedition has a lower level below its Gallery, reachable both ways ({with} of {seeds} seeds){missing}");
        Ok(islands==0,$"no walkable floor in or under the stair's Gallery is cut off from the entrance ({seeds-islands} of {seeds} seeds clean){islandNote}");
        Ok(drops==seeds,$"every expedition's stair Gallery has a false floor over the tunnel, a fall into the lower route ({drops} of {seeds}){dropNote}");
        Ok(grew==seeds,$"the ruins still grow overnight, twice (to day 3), with the lower levels in place ({grew} of {seeds}){stuck}");
        Ok(blind=="" && gals>=seeds,$"no Gallery, of day 1 or grown overnight, has a stair that goes nowhere ({gals} Galleries on {seeds} seeds){blind}");
        Data($"over {seeds} seeds: traps placed in lower-level rooms {traps}, creature dens in lower-level rooms {dens}");
        Ok(dens>0,$"the population director puts creature dens in the lower level ({dens} over {seeds} seeds)");
    }
}
