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
            if(Time.realtimeSinceStartup-started>3000)throw new TimeoutException("StairsCheck ran out of time");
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

    static PlayerAttack p;static Health hp;static CharacterController cc;static StarterAssets.FirstPersonController fpc;
    static void Put(Vector3 feet){bool was=cc.enabled;cc.enabled=false;p.transform.position=feet;cc.enabled=was;Physics.SyncTransforms();}
    static IEnumerator Regenerate(int seed)
    {
        SessionState.SetInt("Kista.Seed",seed);
        DungeonGenerationDirector.RegenerateDungeon();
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
        if(mode=="all")
        {
            {var e=WalkRun(seed);while(e.MoveNext())yield return e.Current;}
            {var e=SeedRun(int.Parse(Arg("-stairSeeds","20")));while(e.MoveNext())yield return e.Current;}
        }
    }

    // ---- The stairwell ------------------------------------------------------------------------------------------------
    static int Gallery(KistaWorld w)=>w.plan.rooms.FindIndex(r=>r.theme=="Gallery");
    static Vector3 Axis=>new(6,0,0);
    static IEnumerator ShotRun(int seed)
    {
        var w=KistaWorld.Live;int g=Gallery(w);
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
            Put(room.position+Vector3.up*80);// out of the picture (its hands and weapon would fill the frame)
            cam.transform.position=eye;cam.transform.LookAt(look);
            foreach(var _ in Frames(3))yield return null;
            cam.Render();
            var was=RenderTexture.active;RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            RenderTexture.active=was;
            File.WriteAllBytes($"{dir}/seed{seed}_{v.name}.png",tex.EncodeToPNG());Object.Destroy(tex);
        }
        // The lower level: its landing hall from the door the stair passage comes in by.
        int hallIndex=w.plan.rooms.FindIndex(x=>x.level>0);
        if(hallIndex>=0)
        {
            var hall=w.Rooms[hallIndex];var hr=w.plan.rooms[hallIndex];
            var eye=hall.TransformPoint(new Vector3(0,1.6f,-hr.length*.5f+1.2f));
            cam.transform.position=eye;cam.transform.LookAt(hall.TransformPoint(new Vector3(0,1.4f,hr.length*.5f)));
            Put(eye-Vector3.up*1.6f-cam.transform.forward*1.2f);// near enough that the room is shown, behind the camera
            foreach(var _ in Frames(30))yield return null;
            cam.Render();var was=RenderTexture.active;RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();RenderTexture.active=was;
            File.WriteAllBytes($"{dir}/seed{seed}_lowerhall.png",tex.EncodeToPNG());Object.Destroy(tex);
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
        var lower=w.plan.rooms.Where(x=>x.level>0).ToList();
        Data($"seed {seed}: from the foot of the spiral, {reach} rooms are reached without climbing back into the Gallery:{where}; lower-level rooms in the plan: {lower.Count} ({string.Join(",",lower.Select(x=>x.id+" "+x.theme+" y"+x.center.y.ToString("F1")))})");
        Ok(reach>0 && lower.Count>0 && lower.All(x=>where.Contains(" "+x.id)),$"the spiral stair leads somewhere: from its foot {reach} rooms of a lower level are reached without going back up (captures in {dir})");
    }

    // ---- The walk: down the spiral, through the lower level, and back up ------------------------------------------
    static IEnumerator Walk(Vector3 from,Vector3 to,string label,List<string> log,Action<bool,float> done)
    {
        var path=new NavMeshPath();
        if(!NavMesh.SamplePosition(from,out var ha,2,NavMesh.AllAreas) || !NavMesh.SamplePosition(to,out var hb,2.5f,NavMesh.AllAreas)
           || !NavMesh.CalculatePath(ha.position,hb.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)
        {log.Add($"{label}: no complete NavMesh path");done(false,0);yield break;}
        fpc.enabled=false;
        Put(ha.position+Vector3.up*.05f);
        float walked=0,lowest=float.MaxValue;var last=p.transform.position;float stall=0;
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
                lowest=Mathf.Min(lowest,p.transform.position.y);
                if((p.transform.position-last).magnitude<.02f)stall+=1f/30;else{stall=0;last=p.transform.position;}
                if(stall>3){log.Add($"{label}: stuck at {p.transform.position:F2} on the way to corner {c} {corners[c]:F2}");fpc.enabled=true;done(false,walked);yield break;}
                yield return null;
            }
        }
        bool there=Vector3.Distance(p.transform.position,hb.position)<1.2f;
        log.Add($"{label}: walked {walked:F1} m over {corners.Length} corners, lowest feet y {lowest:F1}, ended {Vector3.Distance(p.transform.position,hb.position):F2} m from the goal");
        fpc.enabled=true;
        done(there,walked);
    }
    static IEnumerator WalkRun(int seed)
    {
        var w=KistaWorld.Live;int g=Gallery(w);
        var lower=Enumerable.Range(0,w.plan.rooms.Count).Where(i=>w.plan.rooms[i].level>0).ToList();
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

    // ---- Every expedition has its lower level --------------------------------------------------------------------------
    static IEnumerator SeedRun(int seeds)
    {
        int with=0,dens=0,traps=0,grew=0;string missing="";
        for(int seed=1;seed<=seeds;seed++)
        {
            var e=Regenerate(seed);while(e.MoveNext())yield return e.Current;
            var w=KistaWorld.Live;
            var lower=w.plan.rooms.Where(x=>x.level>0).ToList();
            if(lower.Count>=2 && w.Unreachable==0)with++;else missing+=$" {seed}({lower.Count} rooms, {w.Unreachable} unreachable)";
            var ids=new HashSet<string>(lower.Select(x=>x.id));
            traps+=TrapDirector.Live.Placed.Count(t=>t && ids.Contains(t.tile));
            var li=Enumerable.Range(0,w.plan.rooms.Count).Where(i=>w.plan.rooms[i].level>0).ToList();
            dens+=w.GetComponentsInChildren<HuntSpawner>(true).Count(d=>li.Any(i=>{var r=w.plan.rooms[i];var l=w.Rooms[i].InverseTransformPoint(d.transform.position);return Mathf.Abs(l.x)<r.width*.5f+.5f && Mathf.Abs(l.z)<r.length*.5f+.5f && l.y>-4 && l.y<r.height;}));
            if(w.Grow()){grew++;foreach(var _ in Frames(12))yield return null;}
            Data($"seed {seed}: lower level {string.Join(",",lower.Select(x=>$"{x.id} {x.theme} y{x.center.y:F0}"))}; day 2 rooms {w.plan.rooms.Count}, unreachable {w.Unreachable}");
        }
        Ok(with==seeds,$"every expedition has a lower level below its Gallery, reachable both ways ({with} of {seeds} seeds){missing}");
        Ok(grew==seeds,$"the ruins still grow overnight with the lower level in place ({grew} of {seeds})");
        Data($"over {seeds} seeds: traps placed in lower-level rooms {traps}, creature dens in lower-level rooms {dens}");
        Ok(dens>0,$"the population director puts creature dens in the lower level ({dens} over {seeds} seeds)");
    }
}
