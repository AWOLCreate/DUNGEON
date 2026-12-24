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

// The remade creatures as they are met: in a room of Kista, by its own lamps, with somebody there to hunt.
//   -executeMethod BestiaryTrial.Look  [-who Hound,alpha,...] [-out <folder>]   a sheet to each: four sides at rest, four blows at the moment they land
//   -executeMethod BestiaryTrial.Fight [-who ...] [-out <folder>]              every blow called up, then left to fight, then killed: snaps, slides, hair and cloth, fire
//   -executeMethod BestiaryTrial.Close [-who ...] [-out <folder>]              what it is made of, by a torch before and behind it; its three distance models; hit, dying, gone
//   -executeMethod BestiaryTrial.Sound [-who ...] [-out <folder>]              what is heard of it, and when: every blow, a fight, its death; <who>_sound.txt for Art/Sound/Beasts/heard.py
// Prints "BEAST PASS/FAIL ..." and "BEAST trial N checks, M failures".
[InitializeOnLoad]
public static class BestiaryTrial
{
    const string Key="Bestiary.Tried";
    static readonly string[] Everyone={"Scavenger","armored","trickster","Hound","alpha","shadow","Brute","ancient","cursed","Skeleton","Knight","Spider","Broodmother","Bat","Mimic","Crystalback","Burrower","Sentinel","Deepcrawler"};
    static IEnumerator job;static int count,errors,frame=-1;static float started;
    static KistaWorld world;static PlayerAttack me;static Health life;static Camera eye;static Vector3 spot;static Quaternion face;static RenderTexture small;
    static BestiaryTrial(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"BEAST PASS ":"BEAST FAIL ")+what);}
    static void Note(string s)=>Debug.Log("BEAST note "+s);
    static string Arg(string name,string other=""){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static string Out=>Arg("-out","Logs/Bestiary");
    static string[] Who=>Arg("-who",string.Join(",",Everyone)).Split(',');
    public static void Look()=>Begin("look");
    public static void Fight()=>Begin("fight");
    public static void Floor()=>Begin("floor");
    public static void Close()=>Begin("close");
    public static void Sound()=>Begin("sound");
    static void Begin(string mode)
    {
        Directory.CreateDirectory(Out);SessionState.SetString(Key,mode);SessionState.SetInt("Kista.Seed",7);SessionState.SetInt("Kista.Force",-1);SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        try
        {
            Time.captureFramerate=mode=="sound"?60:30;if(started==0)started=Time.realtimeSinceStartup;
            if(Time.realtimeSinceStartup-started>900)throw new TimeoutException("the trial ran out of time");
            job??=Trial(mode);if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);Ok(false,"the trial threw "+e.Message);}
        Time.captureFramerate=0;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        Debug.Log($"BEAST trial {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable Wait(float s){float until=Time.time+s;while(Time.time<until){Glance();yield return null;}}
    // Hair, cloth and fire are only worked out for somebody who can see them.
    static void Glance(){eye.targetTexture=small;eye.Render();eye.targetTexture=null;}
    static Vector3 Ground(Vector3 at,float within=3)=>NavMesh.SamplePosition(at,out var hit,within,NavMesh.AllAreas)?hit.position:at;
    static void Put(Vector3 p,Vector3 look)
    {
        var body=me.GetComponent<CharacterController>();body.enabled=false;me.transform.position=p+Vector3.up*.05f;var way=look-p;way.y=0;if(way.sqrMagnitude>.01f)me.transform.rotation=Quaternion.LookRotation(way);
        body.enabled=true;Physics.SyncTransforms();
    }
    static void See(Vector3 from,Vector3 at){eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));}
    static void Clear()
    {
        foreach(var h in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Include,FindObjectsSortMode.None))h.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.DestroyImmediate(m.gameObject);
        foreach(var l in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))l.gameObject.SetActive(false);
        if(TrapDirector.Live)foreach(var t in TrapDirector.Live.Placed.ToArray())if(t)t.gameObject.SetActive(false);
    }
    // The widest open floor of the place.
    static void Choose()
    {
        float best=0;var lamps=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.type!=LightType.Directional && l.intensity>0).ToArray();
        foreach(var r in world.Rooms)for(int x=-3;x<=3;x++)for(int z=-3;z<=3;z++)
        {
            var at=r.TransformPoint(x*1.5f,0,z*1.5f);if(!NavMesh.SamplePosition(at,out var h,.5f,NavMesh.AllAreas) || !NavMesh.FindClosestEdge(h.position,out var e,NavMesh.AllAreas))continue;
            if(e.distance<4)continue;float glow=lamps.Sum(l=>Mathf.Max(0,1-(l.transform.position-h.position).magnitude/Mathf.Max(6,l.range)))+e.distance*.02f;if(glow>best){best=glow;spot=h.position;}
        }
        float far=0;for(int a=0;a<16;a++){var d=Quaternion.Euler(0,a*22.5f,0);float n=Physics.Raycast(spot+Vector3.up*1.5f,d*Vector3.forward,out var hit,30,~0,QueryTriggerInteraction.Ignore)?hit.distance:30;if(n>far){far=n;face=d;}}
        Note($"stands at {spot}, light {best:0.00}, open for {far:0.0} m ahead");
    }
    static MonsterDefinition Data(string who)
    {
        if(char.IsLower(who[0])){var v=VariantTuning.Live.table.First(x=>x.id==who);return CreatureVariants.Make(CreatureVariants.Base(v.tribe),who);}
        return new[]{"Hunt/","Mimic/","World/Hollowdeep/Creatures/"}.Select(p=>Resources.Load<MonsterDefinition>(p+who)).First(d=>d);
    }
    static MonsterBrain beast;
    static IEnumerable Bring(string who)
    {
        Clear();beast=null;life.ConfigureState(100000,100000,false);Put(Ground(spot+face*Vector3.forward*3.6f),spot);
        var d=Data(who);
        if(d.tribe==Tribe.Mimic)
        {
            var m=Mimic.Place(null,"trial",spot,face);foreach(var _ in Wait(.3f))yield return null;m.Reveal("Trial",life,false);beast=m.GetComponent<MonsterBrain>();foreach(var _ in Wait(1.4f))yield return null;
        }
        else beast=CreatureVariants.Spawn(d,spot,face);
        foreach(var _ in Wait(.2f))yield return null;
        if(beast.TryGetComponent<Sentinel>(out var s)){s.Wake(life.transform.position,"Trial",life);foreach(var _ in Wait(2))yield return null;}
        // One that goes to ground or up the wall is held to the floor for this.
        if(beast.TryGetComponent<Burrower>(out var b))b.enabled=false;if(beast.TryGetComponent<Deepcrawler>(out var c))c.enabled=false;
        beast.enabled=true;beast.Quarry(life,life.transform.position);
    }
    static object motion;static System.Reflection.MethodInfo play;
    static void Pose(string clip,float t)
    {
        motion=typeof(MonsterBrain).GetProperty("Motion",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(beast);
        play=motion.GetType().GetMethod("Play");play.Invoke(motion,new object[]{clip,t,1f,.0001f});
    }
    static Bounds Box(bool loose=false)
    {
        var b=new Bounds(beast.transform.position,Vector3.zero);bool any=false;
        foreach(var r in beast.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled && r.name.EndsWith("_LOD0")))
            foreach(var j in r.bones)if(j){if(!any){b=new Bounds(j.position,Vector3.zero);any=true;}else b.Encapsulate(j.position);}
        b.Expand(.18f*beast.transform.lossyScale.x);return b;
    }
    static readonly HashSet<string> hazes=new();
    static Color[] Take(int w,int h)
    {
        eye.fieldOfView=34;
        // The room's own haze and embers would stand in front of it.
        foreach(var x in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(x.sharedMaterial && x.sharedMaterial.renderQueue>=2900 && !x.transform.IsChildOf(beast.transform)){x.forceRenderingOff=true;hazes.Add(x.name);}
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);eye.targetTexture=rt;eye.Render();RenderTexture.active=rt;
        var t=new Texture2D(w,h,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,w,h),0,0);t.Apply();var px=t.GetPixels();RenderTexture.active=null;eye.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(t);return px;
    }
    static void Aim(Vector3 way,Vector3 at,float size)
    {
        float d=size/Mathf.Tan(17*Mathf.Deg2Rad);var v=face*way.normalized;See(at+v*d,at);
    }
    static IEnumerator Trial(string mode)
    {
        for(float limit=Time.realtimeSinceStartup+120;!(KistaWorld.Live && DungeonParty.Local<PlayerAttack>());){if(Time.realtimeSinceStartup>limit){Ok(false,"no world or no player");yield break;}yield return null;}
        world=KistaWorld.Live;me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();NightProwlers.Enabled=false;
        for(float until=Time.realtimeSinceStartup+2;Time.realtimeSinceStartup<until;)yield return null;
        var main=Camera.main;eye=new GameObject("Trial eye").AddComponent<Camera>();eye.CopyFrom(main);eye.tag="MainCamera";eye.fieldOfView=34;eye.nearClipPlane=.03f;main.enabled=false;small=new RenderTexture(160,120,24);
        var a=main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();var b=eye.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()??eye.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        b.renderPostProcessing=!a || a.renderPostProcessing;b.requiresDepthTexture=true;b.antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;eye.enabled=true;
        var flame=Resources.Load<Shader>("Shaders/BeastFlame");var said=flame?ShaderUtil.GetShaderMessages(flame):null;
        Ok(flame && flame.isSupported && !ShaderUtil.ShaderHasError(flame),"the flame shader compiles"+(said==null?" (missing)":string.Concat(said.Select(m=>$"; {m.severity} {m.message} line {m.line}"))));
        var hide=Resources.Load<Shader>("Shaders/BeastHide");var hs=hide?ShaderUtil.GetShaderMessages(hide):null;
        Ok(hide && hide.isSupported && !ShaderUtil.ShaderHasError(hide),"the hide shader compiles"+(hs==null?" (missing)":string.Concat(hs.Select(m=>$"; {m.severity} {m.message} line {m.line}"))));
        Choose();Put(Ground(spot+face*Vector3.forward*3.6f),spot);See(spot+face*new Vector3(2,1.6f,4),spot);
        foreach(var r in me.GetComponentsInChildren<Renderer>())r.forceRenderingOff=true;
        foreach(var _ in Wait(2))yield return null;
        // What somebody down here carries: a torch, beside the eye.
        var torch=new GameObject("Trial torch").AddComponent<Light>();torch.type=LightType.Point;torch.color=new Color(1,.72f,.42f);torch.range=14;torch.intensity=float.Parse(Arg("-torch","9"));torch.shadows=LightShadows.Soft;torch.transform.SetParent(eye.transform,false);torch.transform.localPosition=new Vector3(-.9f,.7f,1.2f);carried=torch.transform;
        foreach(var who in Who)
        {
            var run=(mode=="look"?Sheet(who):mode=="floor"?Stand(who):mode=="close"?Near(who):mode=="sound"?Hear(who):Bout(who)).GetEnumerator();
            while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Debug.LogException(e);Ok(false,who+" threw "+e.Message);break;}if(!more)break;yield return run.Current;}
        }
    }

    // ---- Where it stands, and whether its steps cover the ground it goes over
    static float Low(bool hair=true)
    {
        float low=float.MaxValue;var baked=new Mesh();
        foreach(var r in beast.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name.EndsWith("_LOD0") && (hair || !r.name.Contains("_Hair"))))
        {r.BakeMesh(baked,true);var m=r.transform.localToWorldMatrix;foreach(var v in baked.vertices)low=Mathf.Min(low,m.MultiplyPoint3x4(v).y);}
        Object.DestroyImmediate(baked);
        float floor=Physics.RaycastAll(beast.transform.position+Vector3.up*.8f,Vector3.down,3,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.GetComponentInParent<MonsterBrain>() && !h.collider.GetComponentInParent<PlayerAttack>()).Select(h=>h.point.y).DefaultIfEmpty(beast.transform.position.y).Max();
        return low-floor;
    }
    static IEnumerable Stand(string who)
    {
        foreach(var _ in Bring(who))yield return null;
        beast.Owned=true;var said=new List<string>();
        foreach(var (clip,at) in new[]{("Idle",.1f),("Idle",.6f),("Guard",.5f),("Run",.1f),("Run",.6f),("Dead",1f)})
        {
            for(int k=0;k<12;k++){beast.transform.SetPositionAndRotation(spot,face);Pose(clip,at);yield return null;}
            Pose(clip,at);float low=Low();said.Add($"{clip} {low*100:0} cm");
            if(clip=="Idle" && at<.5f)Ok(beast.data.aloft>0?low>.5f:low<.05f && low>-.08f,$"{who}: stands at the right height (lowest point {low*100:0} cm above the floor"+(beast.data.aloft>0?$", should fly at {beast.data.aloft*100:0} cm":"")+")");
        }
        var feet=beast.Figure.GetComponentsInChildren<Transform>().Where(t=>System.Text.RegularExpressions.Regex.IsMatch(t.name,"^(Foot|Paw|FistTip)\\d?[LR]$")).ToArray();
        if(feet.Length>0 && beast.data.aloft==0)foreach(var (clip,ratio) in new[]{("Walk",.4f),("Run",1f)})
        {
            float length=(float)motion.GetType().GetMethod("Length").Invoke(motion,new object[]{clip});const int N=60;var pace=new List<float>();var steps=new List<(float y,float v)>();var was=feet.Select(_=>Vector3.zero).ToArray();
            Pose(clip,0);Pose(clip,0);yield return null;
            for(int k=0;k<=N;k++)
            {
                Pose(clip,k/(float)N*.999f);if(k==0)Pose(clip,0);
                var now=feet.Select(f=>beast.transform.InverseTransformPoint(f.position)).ToArray();int low=Enumerable.Range(0,feet.Length).OrderBy(i=>now[i].y).First();
                if(k>0)for(int i=0;i<feet.Length;i++)steps.Add((Mathf.Max(now[i].y,was[i].y),-(now[i].z-was[i].z)*beast.transform.lossyScale.z/(length/N)));was=now;
            }
            // A foot is down while it is within a few centimetres of the lowest it goes.
            float least=steps.Min(x=>x.y);foreach(var x in steps)if(x.y<least+.03f)pace.Add(x.v);pace.Sort();float natural=pace[pace.Count/2],goes=beast.data.speed*ratio,rate=Mathf.Clamp(beast.Footfall(ratio),.65f,1.9f);
            Ok(natural*rate>goes*.75f && natural*rate<goes*1.33f,$"{who}: {clip} covers its ground (feet {natural*rate:0.0} m/s, body {goes:0.0} m/s; clip's own pace {natural:0.0}, played {rate:0.00} times as fast)");
        }
        // Dead by a blow, not posed: hair and cloth swing after the clip, and a pose set just before the look would undo that.
        beast.Owned=false;beast.Life.Invulnerable=false;beast.Life.TakeDamage(9999999);foreach(var _ in Wait(3.2f)){Glance();yield return null;}
        float down=Low(),bare=Low(false);Ok(down<.05f && down>-.12f,$"{who}: lies on the floor when dead (lowest point {down*100:0} cm above it, without its hair {bare*100:0})");
        Note(who+" lowest point above the floor: "+string.Join(", ",said));
    }

    // ---- Pictures
    static IEnumerable Sheet(string who)
    {
        foreach(var _ in Bring(who))yield return null;
        beast.Owned=true;const int W=640,H=600;var sheet=new Texture2D(W*4,H*2,TextureFormat.RGB24,false);
        IEnumerable Hold(string clip,float t,float s){for(float until=Time.time+s;Time.time<until;){beast.transform.SetPositionAndRotation(spot,face);Pose(clip,t);Glance();yield return null;}}
        Aim(new Vector3(.55f,.25f,1),spot+Vector3.up,2);
        foreach(var _ in Hold("Idle",.1f,1.5f))yield return null;
        var box=Box();float size=Mathf.Max(Mathf.Max(box.extents.y,beast.data.height*beast.transform.lossyScale.x*.55f)*1.3f,new Vector2(box.extents.x,box.extents.z).magnitude*1.05f);
        var head=beast.Bone("Head")??beast.Bone("Skull")??beast.Bone("Lid")??beast.Bone("Core");
        int i=0;
        foreach(var way in new[]{new Vector3(.55f,.25f,1),new Vector3(1,.12f,.05f),new Vector3(-.5f,.35f,-1),new Vector3(-.35f,.12f,1)})
        {
            bool near=i==3 && head;Aim(way,near?head.position:box.center,near?Mathf.Max(.3f,size*.42f):size);
            foreach(var _ in Hold("Idle",.1f,.4f))yield return null;
            sheet.SetPixels(W*i++,H,W,H,Take(W,H));
        }
        foreach(var m in beast.data.attacks.OrderByDescending(m=>m.damage).Take(4).ToArray())
        {
            Aim(new Vector3(.8f,.3f,1),box.center,size*1.25f);
            for(float t=0;t<m.startup+.02f;t+=Time.deltaTime){beast.transform.SetPositionAndRotation(spot,face);Pose(m.id,t/m.Duration);Glance();yield return null;}
            sheet.SetPixels(W*(i++-4),0,W,H,Take(W,H));
        }
        sheet.Apply();File.WriteAllBytes($"{Out}/{who}.png",sheet.EncodeToPNG());Object.DestroyImmediate(sheet);
        Note($"{who} pictured: {box.size.x:0.00} x {box.size.y:0.00} x {box.size.z:0.00} m, lowest {box.min.y+.09f-spot.y:0.00}; below: {string.Join(", ",beast.data.attacks.OrderByDescending(m=>m.damage).Take(4).Select(m=>m.id))}");
    }

    // ---- What it is made of, and what becomes of that
    static Transform carried;
    static float Pink(Color[] px)=>px.Count(c=>c.r>.9f && c.b>.9f && c.g<.15f)/(float)px.Length;
    static IEnumerable Near(string who)
    {
        foreach(var _ in Bring(who))yield return null;
        beast.Owned=true;const int W=640,H=600;var sheet=new Texture2D(W*4,H*3,TextureFormat.RGB24,false);float pink=0;var lod=beast.GetComponentInChildren<LODGroup>();var home=carried.localPosition;
        IEnumerable Hold(float s){for(float until=Time.time+s;Time.time<until;){beast.transform.SetPositionAndRotation(spot,face);Pose("Idle",.1f);Glance();yield return null;}}
        void Shoot(int col,int row){var px=Take(W,H);pink=Mathf.Max(pink,Pink(px));sheet.SetPixels(W*col,H*(2-row),W,H,px);}
        foreach(var m in beast.GetComponentsInChildren<Renderer>().Where(r=>r.name.Contains("_LOD")).SelectMany(r=>r.sharedMaterials).Distinct())if(m)Note($"{who} wears {m.name}: {m.shader.name} {string.Join(" ",m.shaderKeywords)}, queue {m.renderQueue}");
        Aim(new Vector3(.55f,.25f,1),spot+Vector3.up,2);foreach(var _ in Hold(1.5f))yield return null;
        var box=Box();float size=Mathf.Max(Mathf.Max(box.extents.y,beast.data.height*beast.transform.lossyScale.x*.55f)*1.3f,new Vector2(box.extents.x,box.extents.z).magnitude*1.05f);
        var head=beast.Bone("Head")??beast.Bone("Skull")??beast.Bone("Lid")??beast.Bone("Core");
        if(lod)lod.ForceLOD(0);
        // By a torch in the hand; by the same torch behind it; close to its head, and to its back.
        Aim(new Vector3(.7f,.25f,.8f),box.center,size);foreach(var _ in Hold(.4f))yield return null;Shoot(0,0);
        carried.position=box.center-face*new Vector3(.7f,-.2f,.8f).normalized*(size*1.1f);foreach(var _ in Hold(.3f))yield return null;Shoot(1,0);
        carried.localPosition=home;
        Aim(new Vector3(.25f,.1f,1),head?head.position:box.center,Mathf.Max(.22f,size*.26f));foreach(var _ in Hold(.4f))yield return null;Shoot(2,0);
        Aim(new Vector3(.9f,.7f,-.4f),box.center+Vector3.up*box.extents.y*.4f,size*.45f);foreach(var _ in Hold(.4f))yield return null;Shoot(3,0);
        // The three copies from the one place, then the last where it is first seen.
        Aim(new Vector3(.7f,.25f,.8f),box.center,size);
        for(int k=0;k<3;k++){if(lod)lod.ForceLOD(Mathf.Min(k,lod.lodCount-1));foreach(var _ in Hold(.3f))yield return null;Shoot(k,1);}
        Aim(new Vector3(0,.12f,1),box.center,Mathf.Min(size*5,5));foreach(var _ in Hold(.3f))yield return null;eye.fieldOfView=34;Shoot(3,1);
        if(lod)lod.ForceLOD(-1);
        // Hit; dying; long dead.
        beast.Life.ConfigureState(1000,1000,false);beast.Life.Invulnerable=false;Aim(new Vector3(.7f,.25f,.8f),box.center,size*1.15f);foreach(var _ in Hold(.4f))yield return null;
        beast.Life.TakeDamage(1);yield return null;Shoot(0,2);foreach(var _ in Hold(.5f))yield return null;Shoot(1,2);
        beast.Owned=false;beast.Life.TakeDamage(9999999);foreach(var _ in Wait(1))yield return null;Aim(new Vector3(.7f,.5f,.8f),beast?beast.transform.position+Vector3.up*box.extents.y*.4f:box.center,size*1.15f);yield return null;Shoot(2,2);
        foreach(var _ in Wait(7))yield return null;if(beast)Shoot(3,2);
        Ok(pink<.0005f,$"{who}: nothing of it is drawn in the pink of a broken shader ({pink*100:0.00}% at most)");
        sheet.Apply();File.WriteAllBytes($"{Out}/{who}_close.png",sheet.EncodeToPNG());Object.DestroyImmediate(sheet);
    }

    // ---- What is heard of it, and when
    // Each line: E <doing> <seconds into the blow, the fight or the death> <cue> <clip> <volume> <pitch> <metres away>; B <blow> <startup> <active> <duration>; G <doing> <seconds>
    // when its body stops falling <how fast it fell>.
    static IEnumerable Hear(string who)
    {
        foreach(var _ in Bring(who))yield return null;
        var inv=System.Globalization.CultureInfo.InvariantCulture;var book=new System.Text.StringBuilder();var heard=new List<(float t,string key,AudioClip clip,AudioSource s,float real)>();string doing="";float zero=0;
        string own=beast.data.tribe.ToString();var borrowed=new HashSet<string>();bool Apart(string key,string what)=>beast.calls.Length>0 && key==beast.calls+what;
        void Ear(string key,Bus bus,AudioSource s)
        {
            if(bus!=Bus.Attacks && bus!=Bus.Voices && bus!=Bus.Footfalls && bus!=Bus.Movement && bus!=Bus.Combat)return;
            heard.Add((Time.time-zero,key,s.clip,s,Time.realtimeSinceStartup));book.AppendLine(string.Format(inv,"E {0} {1:0.000} {2} {3} {4:0.0000} {5:0.000} {6:0.00}",doing,Time.time-zero,key,s.clip.name,s.volume,s.pitch,Vector3.Distance(s.transform.position,eye.transform.position)));
            if(!key.StartsWith(own) && !(beast && beast.calls.Length>0 && key.StartsWith(beast.calls)))borrowed.Add(key);
        }
        void Sit(){var h=me.transform.position+Vector3.up*1.6f;See(h,beast.transform.position+Vector3.up*(beast.data.aloft+beast.data.height*.5f));}
        // How the body as a whole goes down: the middle of its bones.
        var bones=beast.Figure.GetComponentsInChildren<Transform>().Where(t=>!t.GetComponent<Renderer>() && !t.name.StartsWith("Sw") && !t.name.StartsWith("Sv")).ToArray();var falls=new List<(float t,float v)>();float hi=0,now=0,most=0;
        void Weigh(bool first=false){float y=bones.Average(t=>t.position.y);if(first){hi=y;now=most=0;falls.Clear();return;}now=(y-hi)/Mathf.Max(1e-4f,Time.deltaTime);hi=y;if(now<most)most=now;else if(most<-.25f && now>=most*.3f){falls.Add((Time.time-zero,-most));most=0;}else if(now>0)most=0;}
        AudioCuePlayer.Played+=Ear;MonsterBrain.Linking=false;
        var noWind=new List<string>();var noBlow=new List<string>();var off=new List<string>();var never=new List<string>();
        try
        {
            foreach(var m in beast.data.attacks.ToArray())
            {
                doing="between";for(float until=Time.time+4;(beast.Committed || beast.State is HuntState.Caper or HuntState.Stagger or HuntState.Flinch) && Time.time<until;){Sit();Glance();yield return null;}
                life.ConfigureState(100000,100000,false);float r=Mathf.Clamp(Mathf.Lerp(m.minimum,m.reach,.6f),beast.Size+.7f,m.reach);
                beast.transform.SetPositionAndRotation(spot,face);Put(Ground(spot+face*Vector3.forward*r),spot);
                if(m.flank){var side=beast.transform.rotation*new Vector3(m.side==1?-1:1,0,-.6f).normalized;Put(Ground(spot+side*Mathf.Min(r,m.reach-.2f)),spot);}
                Reuse.Clear();yield return null;heard.Clear();doing=m.id;zero=Time.time;Weigh(true);
                if(!beast.Ambush(life,m.id)){never.Add(m.id);continue;}
                if(m.flank)beast.transform.rotation=face;
                book.AppendLine(string.Format(inv,"B {0} {1:0.000} {2:0.000} {3:0.000}",m.id,m.startup,m.active,m.Duration));zero=Time.time-beast.AttackTime;float opened=-1,slow=0;
                while(beast.Committed && beast.Strike==m){Sit();Glance();if(opened<0 && beast.State==HuntState.Active)opened=Time.time-zero;if(slow==0){var h=heard.FirstOrDefault(x=>x.key==own+m.id || x.key==m.id || Apart(x.key,m.id));if(h.s && h.s.clip==h.clip)slow=h.s.pitch;}yield return null;Weigh();}
                foreach(var f in falls)book.AppendLine(string.Format(inv,"G {0} {1:0.000} {2:0.00}",m.id,f.t,f.v));
                var wind=heard.Where(h=>h.key==own+m.id || h.key==m.id || Apart(h.key,m.id)).ToArray();var blow=heard.Where(h=>h.key==own+m.id+"Hit" || h.key==m.id+"Hit" || Apart(h.key,m.id+"Hit")).ToArray();
                if(wind.Length!=1)noWind.Add($"{m.id} x{wind.Length}");else if(Mathf.Abs(wind[0].t)>.05f)off.Add($"{m.id} wind-up at {wind[0].t:0.00} s");
                if(opened<0 && blow.Length==0)Note($"{who}: {m.id} was a feint, or was broken off");else if(blow.Length!=1)noBlow.Add($"{m.id} x{blow.Length}");else if(Mathf.Abs(blow[0].t-m.startup)>.05f)off.Add($"{m.id} blow at {blow[0].t:0.00} of {m.startup:0.00} s");
                if(wind.Length==1 && slow>0 && wind[0].clip.length/slow>m.startup+.35f)off.Add($"{m.id} wind-up sounds {wind[0].clip.length/slow:0.00} s, blow after {m.startup:0.00}");
            }
            MonsterBrain.Linking=true;
            Ok(never.Count==0,$"{who}: each of its {beast.data.attacks.Length} blows can be thrown"+(never.Count>0?" (not "+string.Join(", ",never)+")":""));
            Ok(noWind.Count==0,$"{who}: every blow is heard winding up, once"+(noWind.Count>0?" (not "+string.Join(", ",noWind)+")":""));
            Ok(noBlow.Count==0,$"{who}: every blow is heard as it is let go, once"+(noBlow.Count>0?" (not "+string.Join(", ",noBlow)+")":""));
            Ok(off.Count==0,$"{who}: and each at its moment"+(off.Count>0?" (not "+string.Join("; ",off)+")":""));
            // Left to itself: linked blows come in part way.
            beast.transform.SetPositionAndRotation(spot,face);Put(Ground(spot+face*Vector3.forward*3),spot);heard.Clear();doing="fight";zero=Time.time;var goal=spot;float next=0;var rng=new System.Random(5);int was=beast.Follows,joined=0;var lateLinks=new List<string>();var waits=new List<(AudioSource s,AudioClip clip,string id,float wait,float real)>();
            for(float until=Time.time+20;Time.time<until;)
            {
                if(life.CurrentHealth<50000)life.ConfigureState(100000,100000,false);
                if(Time.time>next){next=Time.time+1.5f;goal=Ground(spot+Quaternion.Euler(0,(float)rng.NextDouble()*360,0)*Vector3.forward*(1+(float)rng.NextDouble()*2.4f));}
                var to=goal-me.transform.position;to.y=0;if(to.magnitude>.3f)me.GetComponent<CharacterController>().Move(to.normalized*2.6f*Time.deltaTime+Vector3.down*Time.deltaTime);
                Sit();Glance();yield return null;
                // One that has still to begin is silent as long as that takes, on the clock the sound goes by.
                for(int i=waits.Count-1;i>=0;i--){var x=waits[i];float gone=Time.realtimeSinceStartup-x.real;if(!x.s || x.s.clip!=x.clip || !x.s.isPlaying){Note($"{who}: {x.id} was to wait {x.wait:0.00} s, and was broken off after {gone:0.00}");waits.RemoveAt(i);}else if(x.s.time>0){float began=gone-x.s.time/x.s.pitch;Note($"{who}: {x.id} waits {began:0.00} of {x.wait:0.00} s");if(Mathf.Abs(began-x.wait)>.08f)lateLinks.Add($"{x.id} waits {began:0.00} of {x.wait:0.00} s");waits.RemoveAt(i);}}
                if(beast.Follows>was)
                {
                    was=beast.Follows;var n=beast.Strike;if(n==null)continue;var h=heard.LastOrDefault(x=>x.key==own+n.id || x.key==n.id || Apart(x.key,n.id));
                    if(h.s && Time.time-zero-h.t<.1f && h.s.isPlaying){joined++;if(beast.AttackTime<-.02f){waits.Add((h.s,h.clip,n.id,-beast.AttackTime,h.real));continue;}float lag=beast.AttackTime-(Time.time-zero-h.t)-(h.s.time/h.s.pitch-(Time.realtimeSinceStartup-h.real));if(Mathf.Abs(lag)>.15f)lateLinks.Add($"{n.id} {lag:0.00} s");}
                }
            }
            Ok(lateLinks.Count==0,$"{who}: a blow grown out of another is heard from where it takes over ({joined} heard)"+(lateLinks.Count>0?" (not "+string.Join(", ",lateLinks.Distinct().Take(8))+")":""));
            var said=heard.Select(h=>h.key).GroupBy(k=>k).OrderByDescending(g=>g.Count()).Select(g=>$"{g.Key} {g.Count()}").ToArray();Note($"{who} heard in 20 s: {string.Join(", ",said)}");
            // Hurt, then killed.
            doing="hurt";zero=Time.time;beast.Life.ConfigureState(1000,1000,false);beast.Life.Invulnerable=false;beast.Life.TakeDamage(1);foreach(var _ in Wait(.6f))yield return null;
            doing="Death";heard.Clear();zero=Time.time;Weigh(true);beast.Life.TakeDamage(9999999);for(float until=Time.time+4;Time.time<until;){if(beast)Sit();Glance();yield return null;Weigh();}
            falls.RemoveAll(f=>f.t<.15f);foreach(var f in falls)book.AppendLine(string.Format(inv,"G Death {0:0.000} {1:0.00}",f.t,f.v));
            Ok(heard.Count(h=>h.key.EndsWith("Death"))==1,$"{who}: its death is heard once ({string.Join(", ",heard.Select(h=>$"{h.key} at {h.t:0.00}"))}); its body stops falling at {string.Join(", ",falls.Select(f=>$"{f.t:0.00} s ({f.v:0.0} m/s)"))}");
            Note($"{who} borrows: {string.Join(", ",borrowed.OrderBy(x=>x))}");
        }
        finally{AudioCuePlayer.Played-=Ear;MonsterBrain.Linking=true;File.WriteAllText($"{Out}/{who}_sound.txt",book.ToString());}
    }

    // ---- A fight, measured frame by frame
    sealed class Watch
    {
        public Transform[] joints;public Quaternion[] was;public float[] step,prior;public Vector3 at;public float went,priorWent,slipRoot,slipFoot;public Transform[] feet;public Vector3[] foot;
        public BeastSway[] sway;public Dictionary<Transform,(Vector3 at,float v)> tips=new();public List<string> snaps=new();public float worstSnap;public int frames,bad,through,links;public float bend,fast;public string lastState="";
    }
    static Watch w;
    static void Mark(string who,string doing)
    {
        float dt=Time.deltaTime;w.frames++;
        // A joint that turns far in one frame, and neither before nor after it, has snapped.
        for(int i=0;i<w.joints.Length;i++)
        {
            float turn=Quaternion.Angle(w.was[i],w.joints[i].localRotation);w.was[i]=w.joints[i].localRotation;
            if(w.step[i]>40 && w.prior[i]<w.step[i]*.3f && turn<w.step[i]*.3f){if(w.snaps.Count<400)w.snaps.Add($"{doing}: {w.joints[i].name} {w.step[i]:0}");w.worstSnap=Mathf.Max(w.worstSnap,w.step[i]);}
            w.prior[i]=w.step[i];w.step[i]=turn;
        }
        var move=beast.transform.position-w.at;move.y=0;float d=move.magnitude;
        if(w.went>.3f && w.priorWent<w.went*.3f && d<w.went*.3f)w.snaps.Add($"{doing}: the whole body {w.went:0.00} m");
        w.priorWent=w.went;w.went=d;w.at=beast.transform.position;
        // The lowest foot should hold the floor while the body goes over it.
        int low=-1;for(int i=0;i<w.feet.Length;i++)if(low<0 || w.feet[i].position.y<w.feet[low].position.y)low=i;
        if(low>=0 && d>.01f && w.feet[low].position.y-spot.y<.2f*Mathf.Max(1,beast.Size*2)){var f=w.feet[low].position-w.foot[low];f.y=0;w.slipFoot+=Mathf.Min(f.magnitude,d*2);w.slipRoot+=d;}
        for(int i=0;i<w.feet.Length;i++)w.foot[i]=w.feet[i].position;
        foreach(var s in w.sway)foreach(var c in s.book.chains)
        {
            Transform last=null;
            foreach(var n in c.bones)
            {
                var b=BeastSway.Find(s.transform,n);if(!b)continue;last=b;
                if(float.IsNaN(b.position.x) || (b.position-beast.transform.position).sqrMagnitude>36*beast.transform.lossyScale.x){w.bad++;continue;}
                if(b.name!=c.bones[^1])w.bend=Mathf.Max(w.bend,Quaternion.Angle(b.localRotation,Quaternion.identity));
                for(int k=0;k<c.hard.Length;k++)
                {
                    var la=beast.Bone(s.book.hard.Length>c.hard[k]?s.book.hard[c.hard[k]].a:"");var lb=beast.Bone(s.book.hard.Length>c.hard[k]?s.book.hard[c.hard[k]].b:"");if(!la || !lb || b.name==c.bones[0])continue;
                    var p=la.position;var q=lb.position-p;var o=b.position-p-q*Mathf.Clamp01(Vector3.Dot(b.position-p,q)/Mathf.Max(1e-6f,q.sqrMagnitude));if(o.magnitude<c.clear[k]*beast.transform.lossyScale.x*.6f)w.through++;
                }
                w.links++;
            }
            if(last){if(w.tips.TryGetValue(last,out var o)){float v=(last.position-o.at).magnitude/dt;w.fast=Mathf.Max(w.fast,v);w.tips[last]=(last.position,v);}else w.tips[last]=(last.position,0);}
        }
        if(fire && fire.Steady && !fire.Hid)due++;
        if(sheetOf && sheetOf.enabled){lit++;var m=sheetOf.GetComponent<MeshFilter>().sharedMesh;if(m.vertexCount>0){var b=Box();var kinds=new List<Vector4>();m.GetUVs(0,kinds);var vs=m.vertices;for(int i=0;i<vs.Length;i++)if(kinds[i].w<3){float d2=Mathf.Sqrt(b.SqrDistance(vs[i]));if(d2>stray){stray=d2;strayIn=doing;}}}}
    }
    static MeshRenderer sheetOf;static BeastFire fire;static int lit,due;static float stray;static string strayIn="";
    static IDictionary Reuse=>typeof(MonsterBrain).GetField("reuse",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(beast) as IDictionary;
    static IEnumerable Bout(string who)
    {
        foreach(var _ in Bring(who))yield return null;
        float began=Time.realtimeSinceStartup;
        var sways=beast.GetComponentsInChildren<BeastSway>();var loose=sways.SelectMany(s=>s.book.chains).SelectMany(c=>c.bones).ToHashSet();
        var figure=beast.Figure;var all=figure.GetComponentsInChildren<Transform>().Where(t=>t!=figure && !loose.Contains(t.name) && !t.GetComponent<Renderer>()).ToArray();
        string[] soles={"FootL","FootR","PawL","PawR","HeelL","HeelR","FistTipL","FistTipR"};
        w=new Watch{joints=all,was=all.Select(t=>t.localRotation).ToArray(),step=new float[all.Length],prior=new float[all.Length],at=beast.transform.position,sway=sways,feet=who=="Bat"?new Transform[0]:soles.Select(beast.Bone).Where(t=>t).ToArray()};w.foot=w.feet.Select(f=>f.position).ToArray();
        sheetOf=beast.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Beast flame")?.GetComponent<MeshRenderer>();fire=beast.GetComponent<BeastFire>();lit=due=0;stray=0;bool burns=sheetOf;
        int strip=0;const int W=320,H=300;var film=new Texture2D(W*8,H*3,TextureFormat.RGB24,false);
        void Follow(float wide=1.5f){var at=beast.transform.position+Vector3.up*(beast.data.height*.5f+(beast.Life.IsDead?0:beast.data.aloft));float size=Mathf.Max(beast.data.height*.7f,beast.Size*1.6f)*wide;See(at+(face*Quaternion.Euler(0,55,0)*Vector3.forward+Vector3.up*.3f).normalized*(size/Mathf.Tan(17*Mathf.Deg2Rad)),at);}
        void Home(float r){beast.transform.SetPositionAndRotation(spot,face);w.at=spot;Put(Ground(spot+face*Vector3.forward*r),spot);Physics.SyncTransforms();}
        var still=new List<string>();var never=new List<string>();var moved=new List<string>();var hitNot=new List<string>();var late=new List<string>();int linked=0;
        // Its furthest-going blow is the one filmed.
        var show=beast.data.attacks.Where(m=>m.Travels).OrderByDescending(m=>m.way.Max(p=>new Vector2(p.x,p.y).magnitude)).FirstOrDefault()??beast.data.attacks[0];
        MonsterBrain.Linking=false;
        foreach(var m in beast.data.attacks.ToArray())
        {
            for(float until=Time.time+4;(beast.Committed || beast.State is HuntState.Caper or HuntState.Stagger or HuntState.Flinch) && Time.time<until;){Follow();Glance();yield return null;Mark(who,"between");}
            bool landed=false;string tries="";
            foreach(float share in new[]{.6f,.85f,.35f})
            {
            if(landed)break;
            for(float until=Time.time+4;(beast.Committed || beast.State is HuntState.Caper or HuntState.Stagger or HuntState.Flinch) && Time.time<until;){Follow();Glance();yield return null;Mark(who,"between");}
            life.ConfigureState(100000,100000,false);
            float r=Mathf.Clamp(Mathf.Lerp(m.minimum,m.reach,share),beast.Size+.7f,m.reach),near=99;
            Home(r);if(m.flank){var side=beast.transform.rotation*new Vector3(m.side==1?-1:1,0,-.6f).normalized;Put(Ground(spot+side*Mathf.Min(r,m.reach-.2f)),spot);}
            Reuse.Clear();yield return null;for(int i=0;i<w.joints.Length;i++){w.was[i]=w.joints[i].localRotation;w.step[i]=w.prior[i]=0;}w.went=w.priorWent=0;w.at=beast.transform.position;
            if(!beast.Ambush(life,m.id)){never.Add(m.id);break;}
            if(m.flank)beast.transform.rotation=face;
            var from=beast.transform.position;float far=0;int touch=beast.contacts,shots=0;
            while(beast.Committed && beast.Strike==m)
            {
                Follow(m==show?2:1.5f);Glance();float t=beast.AttackTime;
                if(m==show && shots<8 && t>=m.Duration*shots/8f)film.SetPixels(W*shots++,H*2,W,H,Take(W,H));
                if(beast.State==HuntState.Active){var a=beast.StrikeAt;var q=me.transform.position;near=Mathf.Min(near,(a-new Vector3(q.x,Mathf.Clamp(a.y,q.y+.2f,q.y+1.6f),q.z)).magnitude-m.radius-.3f);}
                yield return null;Mark(who,m.id);far=Mathf.Max(far,Vector3.ProjectOnPlane(beast.transform.position-from,Vector3.up).magnitude);
            }
            landed=beast.contacts>touch;tries+=$"{r:0.0} m {(landed?"hit":$"by {near:0.00}")} ";if(share<.6f || share>.6f)continue;
            if(m.Travels){if(far<.12f)still.Add($"{m.id} {far:0.00}");else moved.Add($"{m.id} {far:0.0}");}
            }
            if(!landed && !never.Contains(m.id))hitNot.Add($"{m.id} ({tries.Trim()})");else if(tries.Contains("by"))late.Add($"{m.id} ({tries.Trim()})");
        }
        MonsterBrain.Linking=true;
        Ok(never.Count==0,$"{who}: each of its {beast.data.attacks.Length} blows can be thrown"+(never.Count>0?" (not "+string.Join(", ",never)+")":""));
        Ok(still.Count==0,$"{who}: blows with a way of their own carry it ({string.Join(", ",moved)} m)"+(still.Count>0?"; stands still in "+string.Join(", ",still):""));
        Ok(hitNot.Count==0,$"{who}: every blow lands on somebody standing still at one distance or another"+(hitNot.Count>0?"; never "+string.Join(", ",hitNot):""));if(late.Count>0)Note($"{who}: lands only at some distances: {string.Join(", ",late)}");
        // Left to itself, with somebody who walks about.
        int calls=beast.attempts,follows=beast.Follows,antics=beast.Antics;float way=0,next=0;var goal=spot;var rng=new System.Random(5);var prior=beast.transform.position;var strings=0;string now="";Home(4);w.slipFoot=w.slipRoot=0;
        for(float until=Time.time+22;Time.time<until;)
        {
            if(life.CurrentHealth<50000)life.ConfigureState(100000,100000,false);
            if(Time.time>next){next=Time.time+1.5f;goal=Ground(spot+Quaternion.Euler(0,(float)rng.NextDouble()*360,0)*Vector3.forward*(1+(float)rng.NextDouble()*2.4f));}
            var to=goal-me.transform.position;to.y=0;if(to.magnitude>.3f)me.GetComponent<CharacterController>().Move(to.normalized*2.6f*Time.deltaTime+Vector3.down*Time.deltaTime);
            Follow(2);Glance();if(strip<8 && beast.Joined!=null && beast.AttackTime>0){film.SetPixels(W*strip++,H,W,H,Take(W,H));}
            yield return null;now=beast.State==HuntState.Caper?"antic "+beast.Antic.id:beast.Strike!=null?(beast.Joined!=null?beast.Joined.after+" to ":"")+beast.Strike.id:beast.State.ToString();Mark(who,now);
            if(beast.Blow>strings)strings=beast.Blow;way+=Vector3.ProjectOnPlane(beast.transform.position-prior,Vector3.up).magnitude;prior=beast.transform.position;
        }
        linked=beast.Follows-follows;
        Note($"{who} left to itself 22 s: {beast.attempts-calls} blows, {linked} grown out of another, {strings} in the longest string, {beast.Antics-antics} antics, went {way:0} m; lowest foot slid {(w.slipRoot>0?w.slipFoot/w.slipRoot:0):0.00} of the way");
        Ok(beast.data.links.Length==0 || linked>0,$"{who} links its blows when left alone");
        var worst=w.snaps.GroupBy(s=>s).OrderByDescending(g=>g.Count()).Take(12).Select(g=>g.Key+(g.Count()>1?" x"+g.Count():"")).ToArray();
        Ok(w.snaps.Count==0,$"{who}: no joint jumps in {w.frames} frames"+(w.snaps.Count>0?$" ({w.snaps.Count} do, {w.worstSnap:0} degrees at worst: {string.Join("; ",worst)})":""));
        if(sways.Length>0)
        {
            Ok(w.bad==0,$"{who}: hair and cloth stay whole ({sways.Sum(s=>s.Chains)} chains, bend to {w.bend:0} degrees, tips to {w.fast:0.0} m/s"+(w.bad>0?$", {w.bad} points flew off":"")+")");
            Ok(w.through<=w.links*.01f,$"{who}: hair and cloth stay out of the limbs ({100f*w.through/Mathf.Max(1,w.links):0.00}% of points inside)");
            Ok(w.bend>4,$"{who}: hair and cloth do swing");
        }
        // What only burns in a hunt or a blow (a Burrower's dust, a Bat's eyes) is not asked to be there all the time.
        if(burns)Ok(lit>=due*.9f && lit>0 && stray<1.2f*beast.transform.lossyScale.x,$"{who}: its fire is seen in {100f*lit/w.frames:0}% of frames, {100f*due/w.frames:0}% due, and goes no further than {stray:0.00} m from its bones ({strayIn})");
        // Killed.
        beast.Life.Invulnerable=false;Follow(1.8f);beast.Life.TakeDamage(9999999);float died=Time.time,gone=-1;int k=0;
        while(Time.time<died+5)
        {
            Follow(1.8f);Glance();float t=Time.time-died;if(k<8 && t>=new[]{0,.25f,.5f,.8f,1.2f,1.8f,3,4.6f}[k])film.SetPixels(W*k++,0,W,H,Take(W,H));
            if(gone<0 && (!sheetOf || !sheetOf.enabled))gone=t;yield return null;
        }
        if(burns)Ok(gone>=0 && gone<4.5f,$"{who}: its fire goes out {gone:0.0} s after it dies");
        Ok(beast.Life.IsDead,$"{who} dies");
        film.Apply();File.WriteAllBytes($"{Out}/{who}_film.png",film.EncodeToPNG());Object.DestroyImmediate(film);
        Note($"{who} film: {show.id} above, joined blows in the middle, death below; {Time.realtimeSinceStartup-began:0} s of work");
    }
}
