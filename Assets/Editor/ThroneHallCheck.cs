using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// The throne hall against the plain hall it replaced, both raised in the real dungeon: the same solids underfoot and round the
// fight, doors that slide away into the portal, and pictures from where a player stands on both sides of them.
//   Unity -batchmode -executeMethod ThroneHallCheck.Run [-out <folder>]     prints "HALL results N checks, M failures"
//   Unity -batchmode -executeMethod ThroneHallCheck.Fires [-out <folder>]   pictures of the fires of the ruins, one of every colour
//   Unity -batchmode -executeMethod ThroneHallCheck.Time [-old]             how long one picture of the hall takes, from eight places
[InitializeOnLoad]
public static class ThroneHallCheck
{
    const string Key="Dungeon.ThroneHallCheck";
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static IEnumerator job;static int checks,fails;
    static ThroneHallCheck()
    {
        if(!SessionState.GetBool(Key,false))return;
        EditorApplication.update+=Tick;
        // The plain hall in place of the great one: as if its pieces were missing.
        if(SessionState.GetInt(Key+".Time",0)==2){typeof(ThroneHallKit).GetField("looked",Hidden).SetValue(null,true);typeof(ThroneHallKit).GetField("live",Hidden).SetValue(null,null);}
    }
    public static void Fires(){SessionState.SetInt(Key+".Time",3);Run();}
    public static void Time(){SessionState.SetInt(Key+".Time",Array.IndexOf(Environment.GetCommandLineArgs(),"-old")>=0?2:1);Run();}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",212);SessionState.SetInt("Kista.Force",2);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("HALL FAIL "+what);}else Debug.Log("HALL ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=SessionState.GetInt(Key+".Time",0) switch{0=>Play(),3=>Burning(),_=>Clock()};if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt(Key+".Time");SessionState.EraseInt("Kista.Seed");SessionState.EraseInt("Kista.Force");EditorApplication.update-=Tick;
        Debug.Log($"HALL results {checks} checks, {fails} failures");EditorApplication.Exit(fails>0?1:0);
    }
    static string Arg(string name,string other){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    // What is solid now and was not before: the piers' halves at the ends, the portal, the feet of the statues, and what is under
    // the dais and the stair.
    static readonly Bounds[] Added=New().ToArray();
    static IEnumerable<Bounds> New()
    {
        foreach(int s in new[]{-1,1})
        {
            foreach(int e in new[]{-1,1})yield return new(new(s*13,12,e*30),new(3.45f,24,3.45f));
            yield return new(new(s*6.33f,5.6f,-29.11f),new(4.46f,11.2f,1.12f));
            for(int k=-3;k<3;k++)yield return new(new(s*19.45f,2.8f,k*10+5),new(1.1f,5.6f,2.04f));
            yield return new(new(s*7.3f,4.8f,28.35f),new(2.04f,5.6f,1.92f));
        }
        yield return new(new(0,.85f,25),new(20,1.72f,10));yield return new(new(0,.85f,17),new(12,1.72f,6));
    }
    static bool InNew(Vector3 p,float more){foreach(var b in Added){var c=b;c.Expand(more*2);if(c.Contains(p))return true;}return false;}
    static readonly RaycastHit[] hits=new RaycastHit[64];
    static float Cast(Transform room,Vector3 from,Vector3 way,float far)
    {
        int n=Physics.RaycastNonAlloc(room.TransformPoint(from),room.TransformDirection(way),hits,far,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);float best=far;
        for(int i=0;i<n;i++)if(hits[i].distance<best && hits[i].transform.IsChildOf(room))best=hits[i].distance;return best;
    }
    static IEnumerator Burning()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        var run=RunManager.Instance;var w=KistaWorld.Live;string to=Arg("-out","Logs/HallCheck");Directory.CreateDirectory(to);
        foreach(var s in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;NightProwlers.Enabled=false;
        for(int night=0;night<3 && w.plan.boss<0;night++){run.StayOvernightAtCaravan();yield return null;yield return null;w=KistaWorld.Live;}
        var p=DungeonParty.Local<PlayerAttack>();p.GetComponent<Health>().Invulnerable=true;var motor=p.GetComponent<CharacterController>();if(w.King)w.King.enabled=false;
        var hall=w.plan.boss>=0?w.Rooms[w.plan.boss]:null;int[] shot=new int[3];
        foreach(var f in w.Flames.ToArray())
        {
            if(shot[f.hue]>=2 || hall && w.InHall(f.at,-1))continue;
            // A place to stand: three metres off, on the same floor, with nothing between.
            Vector3 eye=default;bool found=false;
            for(int k=0;k<24 && !found;k++)
            {
                var way=Quaternion.Euler(0,k*15,0)*Vector3.forward;var at=f.at+way*3.4f;
                if(Physics.Linecast(f.at+way*.75f,at,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || !Physics.Raycast(at,Vector3.down,out var ground,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || Mathf.Abs(ground.point.y-(f.at.y-1.58f))>.3f)continue;
                eye=ground.point+Vector3.up*1.65f;found=true;
            }
            if(!found)continue;
            motor.enabled=false;p.transform.position=eye-Vector3.up*1.47f;motor.enabled=true;foreach(var _ in TrialWait.Seconds(1.6f))yield return null;
            var cam=new GameObject("Observer").AddComponent<Camera>();cam.CopyFrom(p.playerCamera);cam.enabled=false;cam.nearClipPlane=.1f;const int W=1600,H=900;var rt=RenderTexture.GetTemporary(W,H,32,RenderTextureFormat.ARGB32);cam.targetTexture=rt;var pic=new Texture2D(W,H,TextureFormat.RGB24,false);
            for(int k=0;k<2;k++)
            {
                cam.fieldOfView=k==0?62:26;cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(f.at+Vector3.up*.1f-eye));cam.Render();cam.Render();var last=RenderTexture.active;RenderTexture.active=rt;pic.ReadPixels(new Rect(0,0,W,H),0,0);pic.Apply();RenderTexture.active=last;
                File.WriteAllBytes($"{to}/fire_{"amber crimson azure".Split(' ')[f.hue]}_{shot[f.hue]}{(k==0?"":"_near")}.png",pic.EncodeToPNG());
            }
            cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(pic);Object.DestroyImmediate(cam.gameObject);shot[f.hue]++;
        }
        Ok(shot.Sum()>0,$"fires seen: {shot[0]} amber, {shot[1]} crimson, {shot[2]} azure");
    }
    static IEnumerator Clock()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        var run=RunManager.Instance;var w=KistaWorld.Live;
        foreach(var s in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;NightProwlers.Enabled=false;
        for(int night=0;night<3 && w.plan.boss<0;night++){run.StayOvernightAtCaravan();yield return null;yield return null;w=KistaWorld.Live;}
        if(w.plan.boss<0)yield break;
        var hall=w.Rooms[w.plan.boss];string which=hall.GetComponent<ThroneHall>()?"great":"plain";w.King.enabled=false;
        var p=DungeonParty.Local<PlayerAttack>();p.GetComponent<Health>().Invulnerable=true;var cam=p.playerCamera;const int W=1920,H=1080,N=90;var rt=new RenderTexture(W,H,32,RenderTextureFormat.ARGB32);var dot=new Texture2D(1,1,TextureFormat.RGBA32,false);
        var looks=new (string name,Vector3 from,Vector3 at)[]{("enter",new(0,1.65f,-26.5f),new(0,5,20)),("mid",new(0,1.65f,-6),new(0,5,24)),("aisle",new(16,1.65f,-24),new(16,4,10)),("back",new(0,3.65f,22.4f),new(0,5,-30)),("left",new(6,1.65f,0),new(-20,5,4)),("up",new(0,1.65f,-8),new(0,22,6)),("throne",new(4,1.65f,10),new(0,4,25)),("corner",new(-10,1.65f,-22),new(14,5,20))};
        float all=0,busy=0;var watch=new System.Diagnostics.Stopwatch();
        foreach(var l in looks)
        {
            var motor=p.GetComponent<CharacterController>();motor.enabled=false;p.transform.position=hall.TransformPoint(l.from)-Vector3.up*1.47f;motor.enabled=true;
            foreach(var _ in TrialWait.Seconds(1.2f))yield return null;
            var at=hall.TransformPoint(l.from);var turn=Quaternion.LookRotation(hall.TransformPoint(l.at)-at);var was=cam.targetTexture;cam.targetTexture=rt;double calls=0,sum=0;
            for(int i=0;i<N+12;i++)
            {
                cam.transform.SetPositionAndRotation(at,turn*Quaternion.Euler(0,Mathf.Sin(i*.2f)*3,0));watch.Restart();cam.Render();double c=watch.Elapsed.TotalMilliseconds;
                var last=RenderTexture.active;RenderTexture.active=rt;dot.ReadPixels(new Rect(W/2,H/2,1,1),0,0);RenderTexture.active=last;double t=watch.Elapsed.TotalMilliseconds;if(i>=12){calls+=c;sum+=t;}
            }
            cam.targetTexture=was;all+=(float)(sum/N);busy+=(float)(calls/N);Debug.Log($"HALL time {which} {l.name}: {sum/N:F2} ms a picture, {calls/N:F2} ms of it on the processor's side");
        }
        Ok(true,$"time {which}: {all/looks.Length:F2} ms a picture at {W}x{H} ({busy/looks.Length:F2} ms on the processor's side)");
    }
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        var run=RunManager.Instance;var w=KistaWorld.Live;
        foreach(var s in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;NightProwlers.Enabled=false;
        for(int night=0;night<3 && w.plan.boss<0;night++){run.StayOvernightAtCaravan();yield return null;yield return null;w=KistaWorld.Live;}
        Ok(w.plan.boss>=0,"the throne hall is reached by day "+run.currentDay);if(w.plan.boss<0)yield break;
        var plan=w.plan.rooms[w.plan.boss];var hall=w.Rooms[w.plan.boss];Ok(hall.GetComponent<ThroneHall>(),"it is the great hall that was raised");
        // ---- The old hall again, high over the dungeon.
        var type=typeof(KistaWorld);var leaves=(List<Transform>)type.GetField("leaves",Hidden).GetValue(w);int doors=leaves.Count;
        var live=typeof(ThroneHallKit).GetField("live",Hidden);var kit=ThroneHallKit.Live;live.SetValue(null,null);
        type.GetMethod("Begin",Hidden).Invoke(w,new object[]{"Old hall",plan.center+Vector3.up*400,plan.yaw});type.GetMethod("Build",Hidden,null,new[]{plan.GetType(),typeof(int)},null).Invoke(w,new object[]{plan,w.plan.boss});
        live.SetValue(null,kit);var old=(Transform)type.GetField("group",Hidden).GetValue(w);leaves.RemoveRange(doors,leaves.Count-doors);Physics.SyncTransforms();
        Ok(!old.GetComponent<ThroneHall>() && old.childCount>50,$"the plain hall still builds without the pieces ({old.childCount} parts)");
        int rays=0,same=0,added=0;var wrong=new List<string>();
        void Both(Vector3 from,Vector3 way,float far)
        {
            rays++;float a=Cast(old,from,way,far),b=Cast(hall,from,way,far);if(Mathf.Abs(a-b)<.012f){same++;return;}
            if(b<a && InNew(from+way*b,.02f)){added++;return;}
            if(wrong.Count<400)wrong.Add($"from {from:F2} towards {way} old {a:F2} new {b:F2}");
        }
        for(float x=-19.25f;x<=19.25f;x+=.25f)for(float z=-29.25f;z<=29.25f;z+=.25f)Both(new(x,23,z),Vector3.down,30);
        foreach(float y in new[]{.35f,1.1f,1.8f,2.6f,4,7})
        {
            for(float z=-29.1f;z<=29.2f;z+=.25f)foreach(float x in new[]{-16.3f,0,16.3f})foreach(int s in new[]{-1,1})Both(new(x,y,z),Vector3.right*s,45);
            for(float x=-19;x<=19;x+=.25f)foreach(float z in new[]{-25,-5,5,12f,21.5f})foreach(int s in new[]{-1,1})Both(new(x,y,z),Vector3.forward*s,65);
        }
        Ok(wrong.Count==0,$"the solids are the old ones: {same} of {rays} rays end where they always did, {added} at the new half piers, portal, statues and dais, {wrong.Count} elsewhere");
        foreach(var s in wrong.Take(12))Debug.Log("HALL ray "+s);
        // ---- Where one can walk.
        var ground=old.gameObject.AddComponent<NavMeshSurface>();ground.collectObjects=CollectObjects.Children;ground.useGeometry=NavMeshCollectGeometry.PhysicsColliders;ground.overrideVoxelSize=true;ground.voxelSize=.14f;ground.BuildNavMesh();yield return null;
        bool Foot(Transform room,float x,float z){var from=room.TransformPoint(x,23,z);float d=Cast(room,new(x,23,z),Vector3.down,30);return d<30 && NavMesh.SamplePosition(from+Vector3.down*d,out var at,.35f,NavMesh.AllAreas) && Vector2.Distance(new(at.position.x,at.position.z),new(from.x,from.z))<.2f;}
        int walk=0,kept=0;var lost=new List<string>();
        for(float x=-19;x<=19;x+=.5f)for(float z=-29;z<=29;z+=.5f)if(Foot(old,x,z)){walk++;if(Foot(hall,x,z) || InNew(new(x,1,z),.75f) || InNew(new(x,3,z),.75f))kept++;else lost.Add($"({x},{z})");}
        Ok(lost.Count<=walk*.004f,$"one can walk where one could: {kept} of {walk} places; lost {string.Join(" ",lost.Take(12))}");
        {
            var path=new NavMeshPath();NavMesh.SamplePosition(hall.TransformPoint(0,0,-27),out var a,2,NavMesh.AllAreas);NavMesh.SamplePosition(hall.TransformPoint(0,2,21.5f),out var b,2,NavMesh.AllAreas);
            Ok(NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"a way leads from the doors up to the throne");
        }
        ground.RemoveData();old.gameObject.SetActive(false);
        // ---- Lamps, as the boss audit counts them.
        {
            var all=hall.GetComponentsInChildren<Light>();Ok(hall.GetComponent<ThroneHall>().lamps.Count==14 && all.Length==15,$"{all.Length} lights: fourteen braziers and the moon");
        }
        // ---- The doors, seen from both sides.
        string to=Arg("-out","Logs/HallCheck");Directory.CreateDirectory(to);var p=DungeonParty.Local<PlayerAttack>();p.GetComponent<Health>().Invulnerable=true;
        void Stand(Vector3 at){var motor=p.GetComponent<CharacterController>();motor.enabled=false;p.transform.position=at+Vector3.up*.18f;motor.enabled=true;}
        Vector3 Ground(float x,float z,float from){return Physics.Raycast(hall.TransformPoint(x,from,z),Vector3.down,out var h,30,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?h.point:hall.TransformPoint(x,0,z);}
        void Take(string name,Vector3 from,Vector3 at,float fov)
        {
            var cam=new GameObject("Observer").AddComponent<Camera>();cam.CopyFrom(p.playerCamera);cam.enabled=false;cam.fieldOfView=fov;cam.nearClipPlane=.1f;cam.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));
            const int W=1600,H=900;var rt=RenderTexture.GetTemporary(W,H,32,RenderTextureFormat.ARGB32);cam.targetTexture=rt;cam.Render();cam.Render();var last=RenderTexture.active;RenderTexture.active=rt;var pic=new Texture2D(W,H,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,W,H),0,0);pic.Apply();RenderTexture.active=last;
            File.WriteAllBytes($"{to}/{name}.png",pic.EncodeToPNG());cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(pic);Object.DestroyImmediate(cam.gameObject);Debug.Log("HALL picture "+name);
        }
        var bar=type.GetField("opened",Hidden);bool Open()=>(bool)bar.GetValue(w);w.King.enabled=false;
        // What stands at the mouth of the passage, to the centimetre.
        foreach(var r in w.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(r.transform.IsChildOf(hall) || r.transform.IsChildOf(old))continue;
            var mesh=r.GetComponent<MeshFilter>()?.sharedMesh;if(!mesh || !mesh.isReadable)continue;
            Vector3 lo=Vector3.one*999,hi=-lo;foreach(var v in mesh.vertices){var q=hall.InverseTransformPoint(r.transform.TransformPoint(v));lo=Vector3.Min(lo,q);hi=Vector3.Max(hi,q);}
            if(hi.z<-36 || lo.z>-28 || lo.x>9 || hi.x<-9 || lo.y>12 || hi.y<-2)continue;Debug.Log($"HALL ray mouth {r.name} {r.transform.parent.name} from {lo:F3} to {hi:F3} material {r.sharedMaterial.name} {r.sharedMaterial.shader.name}");
        }
        Ok(leaves.Count==2 && Mathf.Abs(leaves[0].localPosition.x-2)<.01f && Mathf.Abs(leaves[1].localPosition.x+2)<.01f && !Open(),"two leaves stand shut");
        // The way in arrives from below or above; every look is taken from a man's eyes over the ground there.
        Vector3 Eye(float x,float z,float from=5)=>Ground(x,z,from)+Vector3.up*1.65f;
        Stand(Ground(0,-46,8));foreach(var _ in TrialWait.Seconds(1.5f))yield return null;
        Ok(!Open(),"from sixteen metres the doors stay shut");Take("out_far",Eye(0,-46,8),hall.TransformPoint(0,3.5f,-30),60);Take("out_near",Eye(1.2f,-36.5f),hall.TransformPoint(0,3.6f,-30),70);
        Take("in_shut",Eye(-3.5f,-17),hall.TransformPoint(.6f,5,-30),58);
        Stand(Ground(0,-36,5));foreach(var _ in TrialWait.Seconds(3f))yield return null;
        Ok(Open() && leaves[0].localPosition.x>6.05f && leaves[1].localPosition.x<-6.05f,$"they open for whoever comes near ({leaves[0].localPosition.x:F2}, {leaves[1].localPosition.x:F2})");
        foreach(var leaf in leaves)
        {
            var b=leaf.GetComponent<MeshFilter>().sharedMesh.bounds;var c=new Bounds(hall.InverseTransformPoint(leaf.TransformPoint(b.center)),Vector3.zero);
            foreach(int i in Enumerable.Range(0,8))c.Encapsulate(hall.InverseTransformPoint(leaf.TransformPoint(b.center+Vector3.Scale(b.extents,new((i&1)*2-1,(i&2)-1,(i&4)/2-1)))));
            float inner=Mathf.Min(Mathf.Abs(c.min.x),Mathf.Abs(c.max.x)),outer=Mathf.Max(Mathf.Abs(c.min.x),Mathf.Abs(c.max.x));Ok(inner>=3.9f && outer<8.6f && c.max.z<-28.5f,$"an open leaf is gone behind the portal (from {inner:F2} to {outer:F2} m aside, front at {c.max.z:F2})");
        }
        Take("out_open",Eye(.8f,-36),hall.TransformPoint(0,4,10),62);Take("out_side",Eye(1.6f,-32),hall.TransformPoint(-4.4f,3,-29.4f),70);Take("in_open",Eye(-3.5f,-17),hall.TransformPoint(.6f,5,-30),58);Take("in_jamb",Eye(2,-26.5f),hall.TransformPoint(5.2f,2.6f,-30),70);
        Stand(Ground(0,-28.4f,5));foreach(var _ in TrialWait.Seconds(2f))yield return null;
        Take("threshold",Eye(0,-28.4f),hall.TransformPoint(0,5,20),64);Take("threshold_up",Eye(0,-30),hall.TransformPoint(0,9,-27),75);
        // Their own eyes at last: the hall as the player's camera shows it.
        w.King.enabled=true;
    }
}
