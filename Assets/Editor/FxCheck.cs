using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The effect book in the running game (Art/PhaseXIII/Fx). Prints "FX results N checks, M failures".
//   -executeMethod FxCheck.Book     every effect of the book is played; a contact sheet for each area in Logs/Fx
//   -executeMethod FxCheck.Beasts   creatures that hunt and that do not, a hit, the fires of the ruins; pictures in Logs/Fx
//   -executeMethod FxCheck.Perf     the frame with the effects on and off, by turns, at the same places
//   -executeMethod FxCheck.Show     large pictures of spells, wounds and creatures that hunt, in Logs/Fx/Show-*.png
[InitializeOnLoad]
public static class FxCheck
{
    const string Key="Dungeon.FxCheck",Out="Logs/Fx/";
    static int count,errors,thrown;static float limit;static IEnumerator<object> job;static PlayerAttack p;
    static FxCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("FX FAIL "+what);}else Debug.Log("FX ok "+what);}
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",11);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");SessionState.SetString(Key,mode);EditorApplication.EnterPlaymode();
    }
    public static void Book()=>Begin("book");
    public static void Beasts()=>Begin("beasts");
    public static void Perf()=>Begin("perf");
    public static void Show()=>Begin("show");
    static void Heard(string text,string trace,LogType kind){if(kind==LogType.Exception && !trace.Contains("UnityEditor.Search"))thrown++;}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){limit=Time.realtimeSinceStartup+420;Application.logMessageReceived+=Heard;Directory.CreateDirectory(Out);}
        try
        {
            string mode=SessionState.GetString(Key,"");job??=mode=="book"?BookRun():mode=="perf"?PerfRun():mode=="show"?ShowRun():BeastRun();
            if(Time.realtimeSinceStartup>limit)Ok(false,"timed out");else if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        Ok(thrown==0,$"nothing threw ({thrown})");
        Application.logMessageReceived-=Heard;EditorApplication.update-=Tick;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");
        Debug.Log($"FX results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static List<Transform> RoomsOf(KistaWorld w)=>(List<Transform>)typeof(KistaWorld).GetField("rooms",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(w);
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static IEnumerable<object> World(bool sleep)
    {
        for(int i=0;i<2400 && (!(p=DungeonParty.Local<PlayerAttack>()) || !KistaWorld.Live || !WorldMood.Live);i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        p.GetComponent<Health>().ConfigureState(90000,90000,false);p.GetComponent<Health>().Invulnerable=true;
        if(sleep)foreach(var m in MonsterBrain.Living.ToList())if(m)m.gameObject.SetActive(false);
    }
    static void Put(Vector3 feet,float yaw)
    {
        var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,yaw,0));cc.enabled=true;Physics.SyncTransforms();
    }
    static Texture2D Grab(Camera cam,int w,int h)
    {
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var old=cam.targetTexture;var last=RenderTexture.active;var t=new Texture2D(w,h,TextureFormat.RGB24,false);
        cam.targetTexture=rt;cam.Render();cam.targetTexture=old;RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,w,h),0,0);t.Apply();RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);return t;
    }
    static void Save(Texture2D t,string name){File.WriteAllBytes(Out+name+".png",t.EncodeToPNG());Object.DestroyImmediate(t);Debug.Log("FX picture "+name);}
    static Camera Eye(Vector3 from,Vector3 at,float fov=50)
    {
        var c=new GameObject("Observer").AddComponent<Camera>();c.CopyFrom(Camera.main);c.enabled=false;c.fieldOfView=fov;c.targetTexture=null;c.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));return c;
    }
    static void Quiet(){foreach(var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))if(ps.transform.parent && ps.transform.parent.name=="Fx")ps.Clear(false);}
    static IEnumerator<object> BookRun()
    {
        Time.captureFramerate=30;
        foreach(var _ in World(true))yield return null;
        Ok(Fx.Ready && Fx.On,"the book is read and the shader is supported here");
        int all=Fx.All.Count();Ok(all==530,$"530 effects ({all})");
        foreach(var s in new[]{"flame","smoke","blast","bits","signs","marks"})Ok(Fx.Sheet(s),"sheet "+s);
        Object.FindAnyObjectByType<FxAir>().enabled=false;   // the air of the place would drift through every picture
        var hall=RoomsOf(KistaWorld.Live)[0].position;Put(hall+new Vector3(0,.1f,-4),0);
        // Everything that moves behind is stopped, so that what changes in the picture is the effect.
        KistaWorld.Live.enabled=false;foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))if(r is ParticleSystemRenderer || r.name is "Fire" or "Coals")r.enabled=false;foreach(var x in Object.FindObjectsByType<LightLife>(FindObjectsSortMode.None))x.enabled=false;
        var lamp=new GameObject("Lamp").AddComponent<Light>();lamp.type=LightType.Point;lamp.range=14;LightLife.Skip.Add(lamp);lamp.intensity=6;lamp.transform.position=hall+new Vector3(1.5f,3,-3);
        foreach(var _ in Wait(.5f))yield return null;
        int most=0;const int W=160,H=120,Cols=12;
        foreach(var area in Fx.All.GroupBy(e=>e.area).OrderBy(g=>g.Key))
        {
            var list=area.OrderBy(e=>e.name,StringComparer.Ordinal).ToList();int rows=Mathf.CeilToInt(list.Count/(float)Cols);
            var sheet=new Texture2D(W*Cols,H*rows,TextureFormat.RGB24,false);
            for(int i=0;i<list.Count;i++)
            {
                var e=list[i];Quiet();
                bool low=e.at is "ground" or "feet" or "zone";var at=hall+new Vector3(0,low?.06f:1.2f,0);
                var cam=Eye(hall+new Vector3(0,1.6f,-3),at,42);
                var before=Grab(cam,W,H);
                int n=e.rate>0?Mathf.Clamp(Mathf.RoundToInt(e.rate*.5f),2,12):1;for(int k=0;k<n;k++)Fx.Play(e.name,at+(e.rate>0?Fx.Any()*.25f:Vector3.zero),e.Tint,new Vector3(0,.2f,-.5f));
                float peak=0;Texture2D best=null;
                for(int f=0;f<7;f++)
                {
                    yield return null;if(f is not (1 or 3 or 6))continue;
                    var now=Grab(cam,W,H);var a=before.GetPixels32();var b=now.GetPixels32();float d=0;for(int q=0;q<a.Length;q+=3)d+=Mathf.Abs(a[q].r-b[q].r)+Mathf.Abs(a[q].g-b[q].g)+Mathf.Abs(a[q].b-b[q].b);
                    if(best==null || d>peak){peak=d;if(best)Object.DestroyImmediate(best);best=now;}else Object.DestroyImmediate(now);
                }
                sheet.SetPixels(i%Cols*W,(rows-1-i/Cols)*H,W,H,best.GetPixels());Object.DestroyImmediate(best);Object.DestroyImmediate(before);Object.DestroyImmediate(cam.gameObject);
                most=Mathf.Max(most,Fx.Awake);
            }
            sheet.Apply();Save(sheet,"Book-"+area.Key);
            Debug.Log($"FX data {area.Key}: {list.Count} effects photographed; look at the sheet, a number cannot tell a faint one from a flicker");
        }
        Ok(Fx.Systems<=337,$"at most 337 particle systems ({Fx.Systems}, {most} awake at once)");
        Quiet();foreach(var _ in Wait(8))yield return null;
        Ok(Fx.Awake<=10,$"they sleep when nothing is in them ({Fx.Awake} awake)");
        Object.FindAnyObjectByType<FxAir>().enabled=true;
    }
    static IEnumerator<object> BeastRun()
    {
        Time.captureFramerate=30;
        foreach(var _ in World(true))yield return null;
        // The fires of the ruins and of the throne hall are the newer simulated ones: the book may not dress them.
        var w=KistaWorld.Live;int lit=w.Flames.Count();
        Ok(lit>0 && Object.FindObjectsByType<FxHearth>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==0,$"the {lit} fires of Kista keep their own flame and sparks");
        var near=w.Flames.OrderBy(f=>(f.at-p.transform.position).sqrMagnitude).First().at;
        var cam=Eye(near+new Vector3(2.4f,.5f,-2.4f),near+Vector3.up*.4f,46);Save(Grab(cam,960,720),"Brazier");Object.DestroyImmediate(cam.gameObject);
        var hall=RoomsOf(w)[0].position;Put(hall+new Vector3(0,.1f,-5),0);
        var lamp=new GameObject("Lamp").AddComponent<Light>();lamp.type=LightType.Point;lamp.range=12;lamp.intensity=1.6f;lamp.transform.position=hall+new Vector3(2,3.2f,-1);
        foreach(var tribe in new[]{"Hunt/Scavenger","Hunt/Hound","Hunt/Brute","Hunt/Skeleton","Hunt/Knight","Hunt/Spider","Hunt/Bat","World/Hollowdeep/Creatures/Crystalback","World/Hollowdeep/Creatures/Sentinel","World/Hollowdeep/Creatures/Deepcrawler"})
        {
            var def=Resources.Load<MonsterDefinition>(tribe);if(!def){Ok(false,"no "+tribe);continue;}
            var was=MonsterBrain.Living.ToHashSet();
            var den=HuntSpawner.Place(def.tribe,hall+new Vector3(0,.1f,1.5f),w.transform);den.monster=def;den.count=den.maximum=1;den.triggerDistance=40;
            MonsterBrain b=null;for(int i=0;i<150 && !(b=MonsterBrain.Living.FirstOrDefault(x=>x && !was.Contains(x)));i++)yield return null;
            if(!b){Ok(false,"no body of "+tribe);continue;}
            yield return null;yield return null;
            var fx=b.GetComponent<FxBeast>();Ok(fx,$"{def.tribe} is watched");if(!fx)continue;
            float calm=b.Target?-1:fx.EyeLevel;
            var pages=new Texture2D(1280,480,TextureFormat.RGB24,false);
            void Half(int x){var c=Eye(b.transform.position+b.transform.forward*(1.4f+b.data.height)+b.transform.right*.7f+Vector3.up*(b.data.aloft+b.data.height*.8f),b.transform.position+Vector3.up*(b.data.aloft+b.data.height*.62f),44);var t=Grab(c,640,480);pages.SetPixels(x,0,640,480,t.GetPixels());Object.DestroyImmediate(t);Object.DestroyImmediate(c.gameObject);}
            Half(0);
            for(int i=0;i<240 && !(b.Target && fx.EyeLevel>.95f);i++){if(i%30==0 && !b.Target)b.Life.ReceiveHit(new CombatImpact(p.transform,b.Center,"Slash","Weapon",1,0,0,null,p.transform.forward));yield return null;}
            Half(640);pages.Apply();Save(pages,"Beast-"+def.tribe);
            Ok(calm<=0 && (fx.EyeLevel>.9f || !b.Target || !b.enabled),$"{def.tribe}: eyes dark before it hunts ({calm:0.00}), lit when it does ({fx.EyeLevel:0.00}, target {(b.Target?"yes":"no")}, {b.State})");
            b.gameObject.SetActive(false);Object.Destroy(den.gameObject);Quiet();yield return null;
        }
    }
    static IEnumerator<object> ShowRun()
    {
        Time.captureFramerate=30;
        foreach(var _ in World(true))yield return null;
        var w=KistaWorld.Live;var rooms=RoomsOf(w);var hall=rooms[0].position;Put(hall+new Vector3(0,.1f,-6),0);foreach(var _ in Wait(1))yield return null;
        var mid=hall+Vector3.up*1.1f;var eye=hall+new Vector3(.4f,1.65f,-4.6f);
        MonsterBrain Beast(string path,Vector3 at){var d=Resources.Load<MonsterDefinition>(path);var den=HuntSpawner.Place(d.tribe,at,w.transform);den.monster=d;den.count=den.maximum=1;den.triggerDistance=40;return null;}
        IEnumerable<object> Shoot(string name,Action act,params int[] at){act();int f=0;foreach(int stop in at){for(;f<stop;f++)yield return null;var c=Eye(eye,mid,58);Save(Grab(c,1280,720),$"Show-{name}{(at.Length>1?"-"+stop:"")}");Object.DestroyImmediate(c.gameObject);}foreach(var _ in Wait(1.2f))yield return null;Quiet();}
        var fire=new Color(1,.45f,.15f);var frost=new Color(.55f,.85f,1);var storm=new Color(.72f,.86f,1);
        foreach(var _ in Shoot("Fireball",()=>{SpellVisual.Burst(mid,fire,2.4f,.6f);},3,8))yield return null;
        foreach(var _ in Shoot("FrostNova",()=>{SpellVisual.Nova(hall+Vector3.up*.05f,frost,3);Fx.Play("cast_frost_nova",hall+Vector3.up*.05f,frost);},6))yield return null;
        foreach(var _ in Shoot("Lightning",()=>{FxBolt.Strike(new List<Vector3>{hall+new Vector3(-2.6f,1.3f,-1.5f),mid,hall+new Vector3(2.8f,1.5f,1.5f)},storm,.2f);},2))yield return null;
        foreach(var path in new[]{"Hunt/Hound","Hunt/Skeleton","Hunt/Knight"})
        {
            var was=MonsterBrain.Living.ToHashSet();Beast(path,hall+new Vector3(0,.1f,0));MonsterBrain b=null;for(int i=0;i<150 && !(b=MonsterBrain.Living.FirstOrDefault(x=>x && !was.Contains(x)));i++)yield return null;
            if(!b){Ok(false,"no body of "+path);continue;}
            for(int i=0;i<200 && b.GetComponent<FxBeast>().EyeLevel<.95f;i++)yield return null;
            foreach(var _ in Wait(.9f))yield return null;
            var from=b.transform.position+b.transform.forward*2.6f+b.transform.right*.8f+Vector3.up*1.3f;var look=b.transform.position+Vector3.up*b.data.height*.6f;
            var c=Eye(from,look,48);Save(Grab(c,1280,720),"Show-Hunts-"+b.data.tribe);
            string cut="cut_"+(b.data.tribe==Tribe.Skeleton?"bone":b.data.tribe==Tribe.Knight?"iron":"flesh");Fx.Play(cut,look,Color.white,Vector3.right*.9f+Vector3.up*.2f,1.3f,1.4f);
            yield return null;yield return null;yield return null;Save(Grab(c,1280,720),"Show-Struck-"+b.data.tribe);Object.DestroyImmediate(c.gameObject);b.gameObject.SetActive(false);Quiet();
        }
        Ok(true,"pictures taken");
    }
    static IEnumerator<object> PerfRun()
    {
        foreach(var _ in World(true))yield return null;
        QualitySettings.vSyncCount=0;Time.captureFramerate=30;
        var flags=(bool[])typeof(AudioCuePlayer).GetField("flags",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(Object.FindAnyObjectByType<AudioCuePlayer>());
        var w=KistaWorld.Live;var cam=Camera.main;var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);var one=new Texture2D(1,1,TextureFormat.RGBA32,false);
        var rooms=RoomsOf(w).Where(r=>r).Take(6).ToList();
        var gc=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC Allocated In Frame");
        foreach(var fight in new[]{false,true})
        {
            var frame=new[]{new List<double>(),new List<double>()};var draw=new[]{new List<double>(),new List<double>()};var made=new[]{new List<double>(),new List<double>()};
            for(int round=0;round<4;round++)foreach(var room in rooms)for(int on=0;on<2;on++)
            {
                int use=round%2==0?on:1-on;flags[0]=use==1;   // by turns, so that a busy machine weighs on both
                Put(room.position+new Vector3(0,.1f,-2),0);foreach(var _ in Wait(.35f))yield return null;
                for(int f=0;f<16;f++)
                {
                    // A hard fight: three blows, their wounds and marks and a burst of magic within half a second.
                    if(fight && f%5==0)
                    {
                        var at=cam.transform.position+cam.transform.forward*2.5f;
                        HuntCue.Burst(at,new Color(1,.74f,.52f),9,Vector3.up);SpellVisual.Impact(at,-cam.transform.forward,new Color(1,.62f,.3f),1.2f);
                        if(use==1){Fx.Play("cut_flesh",at,Color.white,Vector3.right,1.3f,1.4f);Fx.Play("finish_Blade",at,Color.white,Vector3.right);}
                        if(f==5)SpellVisual.Burst(at,new Color(1,.45f,.15f),2.4f,.6f);
                    }
                    var t=System.Diagnostics.Stopwatch.StartNew();yield return null;frame[use].Add(t.Elapsed.TotalMilliseconds);made[use].Add(gc.LastValue/1024.0);
                    t.Restart();var old=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=old;var last=RenderTexture.active;RenderTexture.active=rt;one.ReadPixels(new Rect(0,0,1,1),0,0);one.Apply();RenderTexture.active=last;draw[use].Add(t.Elapsed.TotalMilliseconds);
                }
            }
            double P(List<double> x,double q){var s=x.OrderBy(v=>v).ToList();return s[(int)(q*(s.Count-1))];}
            string L(List<double>[] x)=>$"off {P(x[0],.5):F2} / {P(x[0],.95):F2}, on {P(x[1],.5):F2} / {P(x[1],.95):F2}";
            Debug.Log($"FX data {(fight?"a hard fight":"walking")}, median / p95 of {frame[0].Count} each: game frame ms {L(frame)}; picture 1920x1080 ms {L(draw)}; garbage KB {L(made)}; systems {Fx.Systems}, awake {Fx.Awake}, marks {FxMarks.Live}");
            double more=P(frame[1],.5)+P(draw[1],.5)-P(frame[0],.5)-P(draw[0],.5);
            Ok(more<(fight?2.0:1.0),$"{(fight?"a hard fight":"walking")}: the effects cost {more:F2} ms a frame at the median");
        }
        flags[0]=true;gc.Dispose();
    }
}
