using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Sections 24-25 and 51B performance (R25.9, R25.12, R25.13): "Dungeon.exe -lightcost <folder> [-lightSeed 3] [-lightLabel x]"
// in a DEVELOPMENT build measures what each lighting system costs on the main thread, in the player itself. Inert otherwise.
//   profile  standing at the Kista entrance (QA's fixture: seed 3, rooms[0], day 1, nothing saved), standing in the deepest
//            room and on the fixed room-to-room route: frame time, and every profiler marker the player exposes, ranked
//            (the engine names each script callback "Class.Method()", so every script in the game is listed, not only the
//            lighting ones); the worst frames of each sample with the markers that peaked in them
//   switch   the same spot with one lighting system switched off at a time, alternating with everything on, so each
//            system's whole cost shows (its script and whatever it makes the renderer do)
//   draws    fixed views, creatures put away, each volumetric tier in turn with the SRP Batcher on and off: the render
//            counters the player reports (draw calls, batches, SetPass, triangles), the volumetric renderers in view and
//            GPU time, so "the shafts cost N draw calls" is a reading and not an estimate
// Writes LightCost-<label>.txt and quits. It measures; it asserts nothing; it never saves (SaveVault is switched off).
public sealed class LightCost : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Debug.isDebugBuild || Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-lightcost");
        if(at<0 || at+1>=args.Length)return;
        var o=new GameObject("Light cost");DontDestroyOnLoad(o);
        var c=o.AddComponent<LightCost>();c.folder=args[at+1];
        int s=Array.IndexOf(args,"-lightSeed");if(s>=0 && s+1<args.Length)int.TryParse(args[s+1],out c.seed);
        int l=Array.IndexOf(args,"-lightLabel");if(l>=0 && l+1<args.Length)c.label=args[l+1];
        c.only=Array.IndexOf(args,"-lightOnly") is int k && k>=0 && k+1<args.Length?args[k+1]:"";
    }
    string folder,label="run",only="";int seed=3,errors;
    readonly List<string> report=new();
    void OnEnable()=>Application.logMessageReceived+=Heard;
    void OnDisable()=>Application.logMessageReceived-=Heard;
    void Heard(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)errors++;}
    void Line(string s){report.Add(s);Debug.Log("LIGHTCOST "+s);File.WriteAllLines(Path.Combine(folder,$"LightCost-{label}.txt"),report);}
    static float Pct(List<float> sorted,float q)=>sorted.Count==0?0:sorted[Mathf.Clamp((int)(sorted.Count*q),0,sorted.Count-1)];
    static long Pct(List<long> sorted,float q)=>sorted.Count==0?0:sorted[Mathf.Clamp((int)(sorted.Count*q),0,sorted.Count-1)];

    sealed class Rec{public string name;public ProfilerRecorder r;public readonly List<long> v=new();public long sum;}
    readonly List<Rec> recs=new();
    // Every time marker the player has registered by now; after a short stand the 80 that cost most are kept, with every
    // lighting one whatever it costs.
    static readonly string[] Always={"WorldMood","LightLife","VolumetricShafts","ClueLights","ShadowBudget","KistaWorld","Volumetric","Light.","GC.Collect","GarbageCollect","WaitForLastPresent","WaitOnSwapChain","PlayerLoop"};
    IEnumerator Discover()
    {
        foreach(var x in recs)x.r.Dispose();recs.Clear();
        var all=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(all);
        var open=new List<Rec>();
        foreach(var h in all)
        {
            var d=ProfilerRecorderHandle.GetDescription(h);
            if(d.UnitType!=ProfilerMarkerDataUnit.TimeNanoseconds)continue;
            var r=new ProfilerRecorder(h,1,ProfilerRecorderOptions.SumAllSamplesInFrame|ProfilerRecorderOptions.WrapAroundWhenCapacityReached);
            r.Start();open.Add(new Rec{name=d.Name,r=r});
        }
        for(int i=0;i<240;i++){yield return null;foreach(var x in open)if(x.r.Valid)x.sum+=x.r.LastValue;}
        var keep=new HashSet<Rec>(open.OrderByDescending(x=>x.sum).Take(80));
        foreach(var x in open)if(Always.Any(a=>x.name.Contains(a)))keep.Add(x);
        foreach(var x in open)if(keep.Contains(x)){x.sum=0;recs.Add(x);}else x.r.Dispose();
        Line($"markers: {open.Count} time markers registered in this player, {recs.Count} recorded (the 80 costliest over 240 frames here, and every lighting one)");
    }
    sealed class Result{public float median,p95,p99,worst,cpu,gpu,alloc;public int frames;}
    // One sample: frame time between yields, CPU main thread and GPU time from FrameTimingManager, managed bytes allocated,
    // and each recorded marker's time in every frame.
    IEnumerator Sample(string name,float seconds,bool detail,Action each=null,Result into=null)
    {
        var frame=new List<float>();var cpu=new List<float>();var gpu=new List<float>();var bytes=new List<float>();
        using var alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
        foreach(var x in recs)x.v.Clear();
        var timings=new FrameTiming[1];
        yield return null;
        double last=Time.realtimeSinceStartupAsDouble;float end=Time.realtimeSinceStartup+seconds;
        while(Time.realtimeSinceStartup<end)
        {
            each?.Invoke();
            yield return null;
            double now=Time.realtimeSinceStartupAsDouble;frame.Add((float)((now-last)*1000));last=now;
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timings)>0){if(timings[0].cpuMainThreadFrameTime>0)cpu.Add((float)timings[0].cpuMainThreadFrameTime);if(timings[0].gpuFrameTime>0)gpu.Add((float)timings[0].gpuFrameTime);}
            if(alloc.Valid)bytes.Add(alloc.LastValue);
            if(detail)foreach(var x in recs){long v=x.r.Valid?x.r.LastValue:0;x.v.Add(v<0 || v>60_000_000_000?0:v);}
        }
        var raw=new List<float>(frame);
        frame.Sort();cpu.Sort();gpu.Sort();
        var res=into??new Result();
        res.median=Pct(frame,.5f);res.p95=Pct(frame,.95f);res.p99=Pct(frame,.99f);res.worst=frame.Count>0?frame[^1]:0;res.cpu=Pct(cpu,.5f);res.gpu=Pct(gpu,.5f);res.alloc=bytes.Count>0?bytes.Average():0;res.frames=frame.Count;
        int over=frame.Count(f=>f>16);
        Line($"{name,-46} frames {frame.Count,5}  frame median {res.median,5:0.00} ms  95th {res.p95,5:0.00}  99th {res.p99,6:0.00}  worst {res.worst,6:0.00}  over 16 ms: {over}  | CPU main median {res.cpu,5:0.00}  GPU median {res.gpu,5:0.00} | GC {res.alloc,7:0} B/frame");
        if(!detail)yield break;
        // The ranking. A marker's reading for a frame arrives the frame after, so index i+1 belongs to frame i.
        var rows=new List<(string name,long med,long p99,long max,double mean)>();
        foreach(var x in recs)
        {
            if(x.v.Count==0)continue;
            var s=new List<long>(x.v);s.Sort();
            rows.Add((x.name,Pct(s,.5f),Pct(s,.99f),s[^1],x.v.Average(v=>(double)v)));
        }
        Line("    marker (all threads summed)                                 median    mean     99th     worst   [microseconds per frame]");
        foreach(var row in rows.OrderByDescending(x=>x.mean).Take(60))
            Line($"    {row.name,-58} {row.med/1000f,8:0.0} {row.mean/1000,8:0.0} {row.p99/1000f,8:0.0} {row.max/1000f,9:0.0}");
        Line("    lighting scripts: "+string.Join(";  ",rows.Where(x=>Always.Take(8).Any(a=>x.name.Contains(a))).OrderByDescending(x=>x.mean).Select(x=>$"{x.name} median {x.med/1000f:0.0} mean {x.mean/1000:0.0} 99th {x.p99/1000f:0.0} worst {x.max/1000f:0.0}")));
        // What the long frames are made of: of each frame over 16 ms, the time the main thread spent waiting for the last
        // frame to be presented (the swap chain: the display, the compositor and whatever else has the GPU), collecting
        // garbage, and in the lighting scripts.
        {
            long At(string marker,int i){var x=recs.FirstOrDefault(q=>q.name==marker);return x!=null && x.v.Count>i+1?x.v[i+1]:0;}
            var longOnes=Enumerable.Range(0,raw.Count-1).Where(i=>raw[i]>16).ToList();
            if(longOnes.Count>0)
            {
                double wait=longOnes.Average(i=>At("TimeUpdate.WaitForLastPresentationAndUpdateTime",i)/1e6),cpuAll=longOnes.Average(i=>At("PlayerLoop",i)/1e6),gcT=longOnes.Average(i=>(At("GC.Collect",i)+At("GarbageCollectAssets",i))/1e6);
                double light=longOnes.Average(i=>recs.Where(q=>q.name.StartsWith("Light.") && q.name.Count(c=>c=='.')==1).Sum(q=>q.v.Count>i+1?q.v[i+1]:0)/1e6);
                Line($"    the {longOnes.Count} frames over 16 ms (mean {longOnes.Average(i=>raw[i]):0.0} ms): player loop mean {cpuAll:0.00} ms, of which waiting for the last present {wait:0.00} ms, garbage collection {gcT:0.00} ms, lighting scripts {light:0.000} ms");
            }
            var rest=Enumerable.Range(0,raw.Count-1).Where(i=>raw[i]<=16).ToList();
            if(rest.Count>0)Line($"    the other {rest.Count} frames: waiting for the last present mean {rest.Average(i=>At("TimeUpdate.WaitForLastPresentationAndUpdateTime",i)/1e6):0.000} ms, lighting scripts mean {rest.Average(i=>recs.Where(q=>q.name.StartsWith("Light.") && q.name.Count(c=>c=='.')==1).Sum(q=>q.v.Count>i+1?q.v[i+1]:0)/1e6):0.000} ms");
        }
        // The worst frames and what peaked in each (leaf-like markers: the umbrella loops are left out).
        string[] umbrella={"PlayerLoop","Update.","PreLateUpdate.","PostLateUpdate.","EarlyUpdate.","FixedUpdate.","Initialization.","PreUpdate.","BehaviourUpdate","LateBehaviourUpdate","FixedBehaviourUpdate","TimeUpdate","Main Thread","Idle","Semaphore","WaitFor","Job"};
        var worstFrames=Enumerable.Range(0,raw.Count-1).OrderByDescending(i=>raw[i]).Take(8).ToList();
        foreach(int i in worstFrames)
        {
            var peaks=recs.Where(x=>x.v.Count>i+1 && !umbrella.Any(u=>x.name.StartsWith(u) || x.name.Contains(u))).OrderByDescending(x=>x.v[i+1]).Take(6).Select(x=>$"{x.name} {x.v[i+1]/1e6f:0.00}");
            Line($"    worst frame {raw[i],6:0.00} ms (frame {i}): "+string.Join(", ",peaks));
        }
    }
    IEnumerator Load(string scene)
    {
        float t0=Time.realtimeSinceStartup;var old=KistaWorld.Live;
        SceneManager.LoadScene(scene);
        yield return null;
        while(old && KistaWorld.Live==old && Time.realtimeSinceStartup<t0+10)yield return null;
        while((SceneManager.GetActiveScene().name!=scene || !DungeonParty.Local<PlayerAttack>() || scene=="DungeonScene" && (!KistaWorld.Live || KistaWorld.Live.Rooms.Length==0)) && Time.realtimeSinceStartup<t0+120)yield return null;
        yield return new WaitForSecondsRealtime(2);
    }
    PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    void Put(Vector3 at,Vector3 look=default)
    {
        var me=Me;if(!me)return;var cc=me.GetComponent<CharacterController>();
        look.y=0;
        cc.enabled=false;me.transform.SetPositionAndRotation(at+Vector3.up*.1f,look.sqrMagnitude>.01f?Quaternion.LookRotation(look):me.transform.rotation);cc.enabled=true;
    }
    // The lighting systems that can be switched off for a comparison, each with what "off" means.
    (string name,Action<bool> set)[] Systems()
    {
        void Component<T>(bool on) where T:Behaviour{foreach(var c in FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None))c.enabled=on;}
        return new (string,Action<bool>)[]
        {
            ("volumetric light (tier 0)",on=>VolumetricTuning.Live.enabled=on),
            ("volumetric script (component off)",on=>{VolumetricTuning.Live.enabled=on;Component<VolumetricShafts>(on);}),
            ("clue lights",on=>{Component<ClueLights>(on);if(!on && ClueLights.Live)foreach(var l in ClueLights.Live.GetComponentsInChildren<Light>())l.enabled=false;}),
            ("light life (flicker, deep cut)",on=>Component<LightLife>(on)),
            ("world mood (place light each frame)",on=>Component<WorldMood>(on)),
            ("shadow budget",on=>Component<ShadowBudget>(on)),
            ("all of the above",on=>{VolumetricTuning.Live.enabled=on;Component<VolumetricShafts>(on);Component<ClueLights>(on);if(!on && ClueLights.Live)foreach(var l in ClueLights.Live.GetComponentsInChildren<Light>())l.enabled=false;Component<LightLife>(on);Component<WorldMood>(on);Component<ShadowBudget>(on);}),
        };
    }
    IEnumerator Switches(string where,float seconds,int rounds)
    {
        var systems=Systems();
        var on=new List<float>();var off=systems.Select(_=>new List<float>()).ToArray();var onCpu=new List<float>();var offCpu=systems.Select(_=>new List<float>()).ToArray();
        for(int round=0;round<rounds;round++)
        {
            for(int k=0;k<systems.Length;k++)
            {
                var a=new Result();yield return Sample($"{where}: everything on",seconds,false,null,a);on.Add(a.median);onCpu.Add(a.cpu);
                systems[k].set(false);
                yield return new WaitForSecondsRealtime(.5f);
                var b=new Result();yield return Sample($"{where}: {systems[k].name} OFF",seconds,false,null,b);off[k].Add(b.median);offCpu[k].Add(b.cpu);
                systems[k].set(true);
                yield return new WaitForSecondsRealtime(.5f);
            }
        }
        {var a=new Result();yield return Sample($"{where}: everything on",seconds,false,null,a);on.Add(a.median);onCpu.Add(a.cpu);}
        // Each off sample against the two on samples either side of it.
        for(int k=0;k<systems.Length;k++)
        {
            var d=new List<float>();var dc=new List<float>();
            for(int round=0;round<rounds;round++){int i=round*systems.Length+k;d.Add((on[i]+on[i+1])/2-off[k][round]);dc.Add((onCpu[i]+onCpu[i+1])/2-offCpu[k][round]);}
            Line($"  {where}: {systems[k].name,-38} costs {d.Average(),6:0.000} ms of the median frame ({string.Join(", ",d.Select(x=>x.ToString("0.000")))}); CPU main {dc.Average(),6:0.000} ms");
        }
    }
    // ---- Draw calls --------------------------------------------------------------------------------------------------
    static int VolumetricInView(out int shells,out int glows,out int dust)
    {
        shells=glows=dust=0;
        foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if(!r.enabled || !r.isVisible || !r.sharedMaterial)continue;
            switch(r.sharedMaterial.name){case "Volumetric shaft":shells++;break;case "Volumetric glow":glows++;break;case "Volumetric dust":dust++;break;}
        }
        return shells+glows+dust;
    }
    IEnumerator Draws()
    {
        var w=KistaWorld.Live;var plan=w.plan;var rooms=w.Rooms;var tune=VolumetricTuning.Live;var vol=VolumetricShafts.Live;
        var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        WorldMood.ForceHour=13;
        var away=MonsterBrain.Living.Where(m=>m && m.gameObject.activeSelf).ToList();foreach(var m in away)m.gameObject.SetActive(false);
        Line($"draws: fixed views at 13:00, {away.Count} creatures put away for the count; graphics {SystemInfo.graphicsDeviceType}, multithreaded {SystemInfo.graphicsMultiThreaded}, rendering threading mode {SystemInfo.renderingThreadingMode}, SRP Batcher {(pipe?pipe.useSRPBatcher:false)}");
        var all=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(all);
        var names=new List<string>();
        foreach(var h in all){var d=ProfilerRecorderHandle.GetDescription(h);if(d.Category==ProfilerCategory.Render && d.UnitType==ProfilerMarkerDataUnit.Count)names.Add(d.Name);}
        Line("draws: render counters this player registers: "+string.Join(", ",names.OrderBy(x=>x)));
        // Whatever else this player calls a draw or a batch, in any category and unit.
        var other=new List<string>();
        foreach(var h in all){var d=ProfilerRecorderHandle.GetDescription(h);if((d.Name.Contains("Draw Call") || d.Name.Contains("Batches") || d.Name.Contains("DrawCall")) && !names.Contains(d.Name))other.Add($"{d.Name} [{d.Category.Name}, {d.UnitType}]");}
        Line("draws: other markers naming draws or batches: "+(other.Count>0?string.Join(", ",other.OrderBy(x=>x)):"none"));
        string[] wanted={"Draw Calls Count","Batches Count","SetPass Calls Count","Triangles Count","Vertices Count","Shadow Casters Count","Visible Skinned Meshes Count","Instanced Batched Draw Calls Count","Instanced Batches Count","Static Batched Draw Calls Count","Dynamic Batched Draw Calls Count"};
        var views=new List<(string name,Vector3 at,Vector3 look)>();
        {var t=rooms[0];var r=plan.rooms[0];views.Add(("entrance, looking out through the arch",t.position,-t.forward));views.Add(("entrance, looking in",t.position-t.forward*(r.length*.3f),t.forward));}
        int court=Enumerable.Range(1,Mathf.Min(rooms.Length,plan.rooms.Count)-1).Where(i=>rooms[i] && plan.rooms[i].depth<.3f && plan.rooms[i].theme!="Throne").DefaultIfEmpty(-1).First();
        if(court>=0){var t=rooms[court];var r=plan.rooms[court];views.Add(($"roofless court (room {court})",t.position-t.forward*(r.length*.42f)-t.right*(r.width*.3f),t.forward+t.right*.4f));}
        int deep=Enumerable.Range(1,Mathf.Min(rooms.Length,plan.rooms.Count)-1).Where(i=>rooms[i]).OrderByDescending(i=>w.RoomMetres(i)).First();
        {var t=rooms[deep];var r=plan.rooms[deep];views.Add(($"deepest room (room {deep})",t.position-t.forward*(r.length*.4f),t.forward));}
        bool batcher0=pipe && pipe.useSRPBatcher;
        foreach(var (viewName,at,look) in views)
        {
            Put(at,look);
            yield return new WaitForSecondsRealtime(2.5f);
            foreach(bool batcher in new[]{true,false})
            {
                if(pipe)pipe.useSRPBatcher=batcher;
                yield return new WaitForSecondsRealtime(.5f);
                var base0=new Dictionary<string,float>();float gpu0=0;
                foreach(var (tierName,q,res) in new[]{("off",0,2),("tier 1 glows",1,2),("tier 2 geometry shafts",2,2),("tier 3 ray-marched 1/2",3,2),("tier 3 ray-marched 1/4",3,4),("off again",0,2)})
                {
                    tune.enabled=q>0;tune.quality=q;tune.resolution=res;
                    for(int i=0;i<45;i++)yield return null;
                    var open=wanted.Select(n=>(n,r:ProfilerRecorder.StartNew(ProfilerCategory.Render,n),v:new List<float>())).ToList();
                    var gpu=new List<float>();var timings=new FrameTiming[1];var vis=new List<float>();int shells=0,glows=0,dust=0;
                    for(int i=0;i<90;i++)
                    {
                        yield return null;
                        foreach(var c in open)if(c.r.Valid)c.v.Add(c.r.LastValue);
                        FrameTimingManager.CaptureFrameTimings();
                        if(FrameTimingManager.GetLatestTimings(1,timings)>0 && timings[0].gpuFrameTime>0)gpu.Add((float)timings[0].gpuFrameTime);
                        if(i%30==29)vis.Add(VolumetricInView(out shells,out glows,out dust));
                    }
                    gpu.Sort();
                    var med=new Dictionary<string,float>();
                    foreach(var c in open){c.v.Sort();med[c.n]=Pct(c.v,.5f);c.r.Dispose();}
                    float g=Pct(gpu,.5f);
                    bool marched=vol && vol.Marching;
                    if(q==0 && tierName=="off"){base0=med;gpu0=g;}
                    string F(string n)=>$"{med[n]:0}{(q>0?$" ({med[n]-base0[n]:+0;-0;+0})":"")}";
                    Line($"  {viewName,-40} batcher {(batcher?"on ":"off")} {tierName,-24} draw calls {F("Draw Calls Count"),-12} batches {F("Batches Count"),-12} SetPass {F("SetPass Calls Count"),-10} triangles {med["Triangles Count"]/1000:0.0}k ({(med["Triangles Count"]-base0["Triangles Count"])/1000:+0.0;-0.0;+0.0}k)"+
                         $"  instanced draws {F("Instanced Batched Draw Calls Count")} in {F("Instanced Batches Count")} batches"+
                         $"  volumetric renderers in view {(vis.Count>0?vis[^1]:0):0} ({shells} shaft shells, {glows} glows, {dust} dust){(marched?" + 2 full-screen passes (march, composite)":"")}  lights {(vol?vol.Glows:0)} shafts lit {(vol?vol.ShaftsLit:0)}  GPU median {g:0.00} ms ({g-gpu0:+0.00;-0.00;+0.00})");
                }
            }
            if(pipe)pipe.useSRPBatcher=batcher0;
        }
        tune.enabled=true;tune.quality=-1;tune.resolution=2;WorldMood.ForceHour=-1;
        foreach(var m in away)if(m)m.gameObject.SetActive(true);
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        Application.runInBackground=true;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        Line($"LightCost label '{label}', build {Application.version} (development {Debug.isDebugBuild}), Unity {Application.unityVersion}");
        Line($"Machine: {SystemInfo.processorType} ({SystemInfo.processorCount} threads), {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {SystemInfo.operatingSystem}");
        Line($"Screen {Screen.width}x{Screen.height} {Screen.fullScreenMode}; quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}; vsync off, no frame limit; Lighting setting {GameSettings.Lighting}, Shadows {GameSettings.Shadows}, Atmosphere {(GameSettings.Atmosphere?"on":"off")}; frame timing stats {FrameTimingManager.IsFeatureEnabled()}");
        NoviceGrace.Enabled=false;SaveVault.Enabled=false;
        if(RunManager.Instance)RunManager.Instance.currentDay=1;
        yield return Load("CampScene");
        var kista=DestinationDefinition.All().FirstOrDefault(d=>d.id=="kista");
        if(kista && kista.biome && kista.biome.generation)kista.biome.generation.seedOverride=seed;
        DestinationDefinition.Selected=kista;
        yield return Load("DungeonScene");
        var me=Me;var life=me?me.GetComponent<Health>():null;if(life)life.Invulnerable=true;
        var w=KistaWorld.Live;
        int lights=FindObjectsByType<Light>(FindObjectsSortMode.None).Count(x=>x.isActiveAndEnabled);
        Line($"Kista seed {w.plan.seed} day {w.plan.day}: {w.Rooms.Length} rooms, {MonsterBrain.Living.Count} creatures, {lights} lights on, volumetric tier {VolumetricTuning.Live.Tier}{(VolumetricShafts.Live && VolumetricShafts.Live.Marching?" (ray-marched)":"")}");
        Put(w.Rooms[0].position);
        yield return new WaitForSecondsRealtime(3);
        if(only=="" || only.Contains("profile"))
        {
            yield return Discover();
            yield return Sample("Kista entrance, standing",12,true);
            yield return Sample("Kista entrance, standing (again)",12,true);
            int deep=Enumerable.Range(1,w.Rooms.Length-1).OrderByDescending(i=>w.RoomMetres(i)).First();
            Put(w.Rooms[deep].position);
            yield return new WaitForSecondsRealtime(3);
            yield return Sample($"deepest room ({deep}), standing",10,true);
            int i=0;float next=0;
            yield return Sample("fixed route, a room a second",24,true,()=>{if(Time.realtimeSinceStartup<next)return;next=Time.realtimeSinceStartup+1;Put(w.Rooms[i++%w.Rooms.Length].position);});
            Put(w.Rooms[0].position);
            yield return new WaitForSecondsRealtime(3);
        }
        if(only=="" || only.Contains("switch"))
        {
            Put(w.Rooms[0].position);
            yield return new WaitForSecondsRealtime(2);
            yield return Switches("entrance",5,3);
        }
        if(only=="" || only.Contains("draws"))yield return Draws();
        Line($"Errors and exceptions logged: {errors}");
        Line("LIGHTCOST done");
        yield return new WaitForSecondsRealtime(.5f);
        Application.Quit(0);
    }
}
