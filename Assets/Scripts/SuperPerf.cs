using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// Super-prompt section 51B performance (dungeon-qa harness). Inert unless a DEVELOPMENT build is started with
//   Dungeon.exe -superperf <folder> [-superSeed 3] [-superLabel after]
// Then it plays one fixed script on a fixed Kista seed and a fixed route, so two builds (before and after) can be compared on
// the same machine, quality and resolution: the camp, the entrance, the route tour, creature cost (the same spot with the
// creatures thinking and with them switched off), a busy fight with a fixed crowd, a bleeding walk that lays many trail
// deposits, and the world after two overnight extensions. Each scenario writes frame time (average, median, 99th, 99.9th,
// worst), CPU main thread and GPU time (FrameTimingManager), GC collections and bytes allocated per frame, draw calls,
// batches and SetPass calls, memory, live lights and creatures. It measures and writes SuperPerf-<label>.txt; it asserts
// nothing. It never reads or writes the player's save (the scratch build has its own product name, see SuperCheckPerf).
// Uses only API that also exists in the pre-pass baseline (8d8e0ff), so the same file can be built into both.
public sealed class SuperPerf : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Debug.isDebugBuild || Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-superperf");
        if(at<0 || at+1>=args.Length)return;
        var o=new GameObject("Super perf");DontDestroyOnLoad(o);
        var perf=o.AddComponent<SuperPerf>();perf.folder=args[at+1];
        int s=Array.IndexOf(args,"-superSeed");if(s>=0 && s+1<args.Length)int.TryParse(args[s+1],out perf.seed);
        int l=Array.IndexOf(args,"-superLabel");if(l>=0 && l+1<args.Length)perf.label=args[l+1];
        perf.onlyEntrance=Array.IndexOf(args,"-superEntrance")>=0;
        perf.profilerOn=Array.IndexOf(args,"-superProfiler")>=0;
        perf.framesOn=Array.IndexOf(args,"-superFrames")>=0;
    }
    string folder,label="run";int seed=3,errors;bool onlyEntrance,profilerOn,framesOn;
    readonly List<string> report=new();
    void OnEnable()=>Application.logMessageReceived+=Heard;
    void OnDisable()=>Application.logMessageReceived-=Heard;
    void Heard(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)errors++;}
    void Line(string s){report.Add(s);Debug.Log("SUPERPERF "+s);File.WriteAllLines(Path.Combine(folder,$"SuperPerf-{label}.txt"),report);}
    static string Mb(long b)=>$"{b/1048576f:0}";
    static float Pct(List<float> v,float q)=>v.Count==0?0:v[Mathf.Clamp((int)(v.Count*q),0,v.Count-1)];

    IEnumerator Sample(string name,float seconds,Action each=null)
    {
        var frame=new List<float>();var cpu=new List<float>();var gpu=new List<float>();
        var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        var batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
        var setpass=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
        var alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
        long drawSum=0,batchSum=0,passSum=0,allocSum=0,allocMax=0;int n=0;
        int gc0=GC.CollectionCount(0);
        var timings=new FrameTiming[1];
        yield return null;
        double last=Time.realtimeSinceStartupAsDouble;
        float end=Time.realtimeSinceStartup+seconds;
        while(Time.realtimeSinceStartup<end)
        {
            each?.Invoke();
            yield return null;
            double now=Time.realtimeSinceStartupAsDouble;frame.Add((float)((now-last)*1000));last=now;
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timings)>0){cpu.Add((float)timings[0].cpuMainThreadFrameTime);gpu.Add((float)timings[0].gpuFrameTime);}
            if(draws.Valid)drawSum+=draws.LastValue;if(batches.Valid)batchSum+=batches.LastValue;if(setpass.Valid)passSum+=setpass.LastValue;
            if(alloc.Valid){allocSum+=alloc.LastValue;allocMax=Math.Max(allocMax,alloc.LastValue);}
            n++;
        }
        draws.Dispose();batches.Dispose();setpass.Dispose();alloc.Dispose();
        frame.Sort();cpu.Sort();gpu.Sort();
        float avg=frame.Count>0?frame.Average():0;
        int lights=FindObjectsByType<Light>(FindObjectsSortMode.None).Count(x=>x.isActiveAndEnabled);
        int creatures=MonsterBrain.Living.Count(m=>m && m.isActiveAndEnabled);
        Line($"{name,-44} frame avg {avg,5:0.00} ms ({(avg>0?1000/avg:0),4:0} fps)  median {Pct(frame,.5f),5:0.00}  99th {Pct(frame,.99f),6:0.00}  99.9th {Pct(frame,.999f),6:0.00}  worst {(frame.Count>0?frame[^1]:0),6:0.0}"+
             $" | CPU main median {Pct(cpu,.5f),5:0.00} 99th {Pct(cpu,.99f),5:0.00} | GPU median {Pct(gpu,.5f),5:0.00} 99th {Pct(gpu,.99f),5:0.00}"+
             $" | GC {GC.CollectionCount(0)-gc0} collections, {(n>0?allocSum/n:0)} B/frame avg, {allocMax} B worst"+
             $" | draws {(drawSum>0?(drawSum/n).ToString():"n/a")} batches {(batchSum>0?(batchSum/n).ToString():"n/a")} setpass {(n>0?passSum/n:0)}"+
             $" | memory {Mb(Profiler.GetTotalAllocatedMemoryLong())} MB allocated, {Mb(Profiler.GetMonoUsedSizeLong())} MB managed | lights {lights} creatures {creatures} | frames {frame.Count}");
    }
    // Attribution (pass 5): every profiler marker the player has registered that measures time, recorded per frame over a
    // separate sample (the plain samples above stay unrecorded), written whole to SuperPerf-<label>-attr-<name>.txt and the
    // heaviest 30 to the report, so two builds can be compared marker by marker at the same place. The counters of the Render
    // category (draw calls, batches and the like) are listed with their per-frame averages next to it, by the names this
    // player actually registers.
    IEnumerator Attribute(string name,string file,float seconds)
    {
        var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
        var timed=new List<(string name,string cat,ProfilerRecorder r)>();var counts=new List<(string name,string cat,ProfilerRecorder r)>();
        foreach(var h in handles)
        {
            var d=ProfilerRecorderHandle.GetDescription(h);
            if(d.UnitType==ProfilerMarkerDataUnit.TimeNanoseconds && timed.Count<4000)timed.Add((d.Name,d.Category.Name,new ProfilerRecorder(h,1,ProfilerRecorderOptions.Default)));
            else if(d.UnitType==ProfilerMarkerDataUnit.Count && (d.Category==ProfilerCategory.Render || d.Name.IndexOf("Draw",StringComparison.OrdinalIgnoreCase)>=0 || d.Name.IndexOf("Batch",StringComparison.OrdinalIgnoreCase)>=0))
                counts.Add((d.Name,d.Category.Name,new ProfilerRecorder(h,1,ProfilerRecorderOptions.Default)));
        }
        foreach(var t in timed)t.r.Start();foreach(var c in counts)c.r.Start();
        var sum=new double[timed.Count];var max=new long[timed.Count];var hit=new int[timed.Count];var csum=new double[counts.Count];
        yield return null;yield return null;
        int n=0;float end=Time.realtimeSinceStartup+seconds;
        while(Time.realtimeSinceStartup<end)
        {
            yield return null;n++;
            for(int i=0;i<timed.Count;i++){long v=timed[i].r.LastValue;sum[i]+=v;if(v>max[i])max[i]=v;if(v>0)hit[i]++;}
            for(int i=0;i<counts.Count;i++)csum[i]+=counts[i].r.LastValue;
        }
        foreach(var t in timed)t.r.Dispose();foreach(var c in counts)c.r.Dispose();
        var rows=Enumerable.Range(0,timed.Count).Where(i=>hit[i]>0).OrderByDescending(i=>sum[i]).Select(i=>$"{sum[i]/n/1e6,9:0.0000} ms/frame  max {max[i]/1e6,8:0.000}  in {hit[i]*100f/n,5:0}% of frames  [{timed[i].cat}] {timed[i].name}").ToList();
        var crow=Enumerable.Range(0,counts.Count).Select(i=>$"{csum[i]/Math.Max(1,n),12:0.0} per frame  [{counts[i].cat}] {counts[i].name}").ToList();
        File.WriteAllLines(Path.Combine(folder,$"SuperPerf-{label}-attr-{file}.txt"),new[]{$"{name}: {n} frames, {timed.Count} time markers recorded ({rows.Count} active), {counts.Count} counters"}.Concat(rows).Append("Counters:").Concat(crow));
        Line($"ATTRIBUTION {name}: {n} frames, {timed.Count} time markers ({rows.Count} active), {counts.Count} render counters; heaviest 30:");
        foreach(var r in rows.Take(30))Line("  "+r);
        foreach(var c in crow.Where(c=>!c.TrimStart().StartsWith("0.0 ")))Line("  counter "+c.Trim());
        Line($"  (render counters that read 0: {crow.Count(c=>c.TrimStart().StartsWith("0.0 "))})");
    }
    IEnumerator Load(string scene,string what)
    {
        float t0=Time.realtimeSinceStartup;var old=KistaWorld.Live;
        SceneManager.LoadScene(scene);
        yield return null;
        while(old && KistaWorld.Live==old && Time.realtimeSinceStartup<t0+10)yield return null;
        while((SceneManager.GetActiveScene().name!=scene || !DungeonParty.Local<PlayerAttack>() || scene=="DungeonScene" && (!KistaWorld.Live || KistaWorld.Live.Rooms.Length==0)) && Time.realtimeSinceStartup<t0+120)yield return null;
        var w=KistaWorld.Live;
        Line($"{what,-44} ready in {Time.realtimeSinceStartup-t0:0.00} s"+(scene=="DungeonScene" && w?$"  seed {w.plan.seed} day {w.plan.day}, {w.Rooms.Length} rooms, {MonsterBrain.Living.Count} creatures":""));
        yield return new WaitForSecondsRealtime(2);
    }
    PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    void Put(Vector3 at)
    {
        var me=Me;if(!me)return;var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=at+Vector3.up*.1f;cc.enabled=true;
    }
    // The fixed route: the rooms in plan order, one second each, so both builds visit the same places in the same order.
    IEnumerator Route(string name,float seconds)
    {
        var w=KistaWorld.Live;int i=0;float next=0;
        yield return Sample(name,seconds,()=>{if(!w || Time.realtimeSinceStartup<next)return;next=Time.realtimeSinceStartup+1;Put(w.Rooms[i++%w.Rooms.Length].position);});
    }
    MonsterBrain Spawn(string tribe,Vector3 at)
    {
        var d=Resources.Load<MonsterDefinition>("Hunt/"+tribe);
        return d && d.prefab?Instantiate(d.prefab,at,Quaternion.identity).GetComponent<MonsterBrain>():null;
    }
    static int Count(string type,string member)
    {
        var t=typeof(SuperPerf).Assembly.GetType(type);if(t==null)return -1;
        var f=t.GetProperty(member,System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public);
        var v=f?.GetValue(null);if(v is System.Collections.ICollection c)return c.Count;if(v is int k)return k;return -1;
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        Application.runInBackground=true;
        Line($"SuperPerf label '{label}', build {Application.version}, Unity {Application.unityVersion}, development {Debug.isDebugBuild}");
        Line($"Machine: {SystemInfo.processorType} ({SystemInfo.processorCount} threads), {SystemInfo.systemMemorySize} MB RAM, {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB), {SystemInfo.operatingSystem}");
        Line($"Screen {Screen.width}x{Screen.height} {Screen.fullScreenMode}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, frame timing stats {FrameTimingManager.IsFeatureEnabled()}");
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        Line($"Fixed script: Kista seed {seed}, route = rooms in plan order at 1 s each; vsync off, no frame limit.");
        NoviceGrace.Enabled=false;
        // Fixed and harmless: nothing is saved by this run, and the campaign is set to day 1 of a fresh cycle whatever the
        // scratch identity holds (a first launch copies an older identity's save in through SaveMigration).
        SaveVault.Enabled=false;
        if(RunManager.Instance){Line($"Campaign as loaded: day {RunManager.Instance.currentDay}/{RunManager.Instance.maxDays}; set to day 1 for the fixed script");RunManager.Instance.currentDay=1;}
        yield return Load("CampScene","Camp");
        yield return Sample("Camp, standing",6);
        yield return Attribute("Camp, standing","camp",4);
        var kista=DestinationDefinition.All().FirstOrDefault(d=>d.id=="kista");
        if(kista && kista.biome && kista.biome.generation)kista.biome.generation.seedOverride=seed;
        DestinationDefinition.Selected=kista;
        yield return Load("DungeonScene","Kista day 1");
        var me=Me;var life=me?me.GetComponent<Health>():null;
        if(life)life.Invulnerable=true;
        var w=KistaWorld.Live;
        Put(w.Rooms[0].position);
        yield return Sample("Kista, entrance standing",6);
        yield return Attribute("Kista, entrance standing","entrance",6);
        if(profilerOn){Profiler.enabled=true;Line($"Profiler.enabled {Profiler.enabled} (-superProfiler): the render counters again with the profiler collecting");yield return new WaitForSecondsRealtime(1);yield return Attribute("Kista, entrance standing, profiler on","entrance-profiler",6);Profiler.enabled=false;}
        // Footage (R51B.42): with -superFrames, the first rooms of the fixed route at 10 pictures a second, written as a PNG
        // sequence (frames-<label>/f0000.png ...) so two builds can be laid side by side frame for frame. After the measured
        // samples, so the writing never weighs on them.
        if(framesOn)
        {
            var dir=Path.Combine(folder,$"frames-{label}");Directory.CreateDirectory(dir);
            int shot=0;float nextShot=0;int room=0;float nextRoom=0;float stop=Time.realtimeSinceStartup+8;
            while(Time.realtimeSinceStartup<stop)
            {
                if(Time.realtimeSinceStartup>=nextRoom){nextRoom=Time.realtimeSinceStartup+1.33f;Put(w.Rooms[room++%w.Rooms.Length].position);}
                if(Time.realtimeSinceStartup>=nextShot){nextShot=Time.realtimeSinceStartup+.1f;ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"f{shot++:0000}.png"));}
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1);
            Line($"footage: {shot} pictures of the first {room} rooms of the route in {dir}");
        }
        if(onlyEntrance){Line("SUPERPERF done (-superEntrance: entrance only)");yield return new WaitForSecondsRealtime(.5f);Application.Quit(0);yield break;}
        yield return Route("Kista day 1, fixed route",30);
        // Creature cost: the same spot with the creatures thinking, then with their brains switched off.
        Put(w.Rooms[Mathf.Min(1,w.Rooms.Length-1)].position);
        yield return Sample("Kista room 1, creatures thinking",6);
        var off=MonsterBrain.Living.Where(m=>m && m.enabled).ToList();foreach(var m in off)m.enabled=false;
        yield return Sample("Kista room 1, creature brains off",6);
        foreach(var m in off)if(m)m.enabled=true;
        // A busy fight: a fixed crowd round the player, swinging at the nearest.
        var arena=w.Rooms[Mathf.Min(2,w.Rooms.Length-1)].position;Put(arena);
        var crowd=new List<MonsterBrain>();
        string[] tribes={"Scavenger","Scavenger","Scavenger","Scavenger","Scavenger","Scavenger","Hound","Hound","Brute","Scavenger"};
        for(int k=0;k<tribes.Length;k++){var m=Spawn(tribes[k],arena+Quaternion.Euler(0,k*36,0)*Vector3.forward*(3+k%3));if(m)crowd.Add(m);}
        yield return new WaitForSecondsRealtime(1);
        var fighter=me?me.GetComponent<CombatController>():null;
        yield return Sample($"busy fight, {crowd.Count} creatures on the player",12,()=>
        {
            if(!me)return;
            if(life && life.CurrentHealth<life.maxHealth*.5f)life.RestoreFullHealth();
            var foe=crowd.Where(m=>m && m.Life && !m.Life.IsDead).OrderBy(m=>(m.transform.position-me.transform.position).sqrMagnitude).FirstOrDefault();
            if(!foe)return;
            var to=Vector3.ProjectOnPlane(foe.transform.position-me.transform.position,Vector3.up);
            if(to.sqrMagnitude>.01f)me.transform.rotation=Quaternion.LookRotation(to);
            if(fighter && fighter.Attack==null)fighter.Request(false);
        });
        foreach(var m in crowd)if(m)Destroy(m.gameObject);
        // Many trail deposits: the player bleeds along the route for 20 s, then the route is sampled with the deposits live.
        var bleed=me?StatusBearer.Of(me.transform):null;
        if(bleed){bleed.Give(StatusKind.Bleeding,30);bleed.Give(StatusKind.Bleeding,30);bleed.Give(StatusKind.Bleeding,30);}
        int i2=0;float next2=0;var walkFrom=me?me.transform.position:Vector3.zero;
        yield return Sample("bleeding walk (laying trail deposits)",20,()=>
        {
            if(!me)return;
            if(life && life.CurrentHealth<life.maxHealth*.5f)life.RestoreFullHealth();
            var target=w.Rooms[(i2/4)%w.Rooms.Length].position;
            if(Time.realtimeSinceStartup>next2){next2=Time.realtimeSinceStartup+.25f;i2++;var dir=target-me.transform.position;dir.y=0;var cc=me.GetComponent<CharacterController>();if(dir.magnitude>1)cc.Move(dir.normalized*Mathf.Min(dir.magnitude,1.2f));else Put(target);}
        });
        Line($"trail deposits live: scent records {Count("ScentLedger","All")}, blood marks {Count("BloodDecals","Live")} (-1: not in this build)");
        yield return Route("route with the trail deposits live",20);
        if(bleed)bleed.Clear(StatusKind.Bleeding);
        // The extended world: two overnight stays at the caravan, then the same route.
        var run=RunManager.Instance;
        for(int night=0;night<2;night++)
        {
            var zone=FindAnyObjectByType<CaravanZone>();if(zone)Put(zone.transform.position);
            yield return new WaitForSecondsRealtime(1);
            bool stayed=run && run.StayOvernightAtCaravan();
            float t0=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup<t0+60 && (!KistaWorld.Live || KistaWorld.Live.plan.day<night+2))yield return null;
            yield return new WaitForSecondsRealtime(3);
            w=KistaWorld.Live;me=Me;life=me?me.GetComponent<Health>():null;if(life)life.Invulnerable=true;
            Line($"overnight {night+1}: stayed {stayed}, world day {(w?w.plan.day:0)}, {(w?w.Rooms.Length:0)} rooms, {MonsterBrain.Living.Count} creatures, took {Time.realtimeSinceStartup-t0:0.0} s");
        }
        yield return Route("Kista day 3 (two extensions), fixed route",30);
        Resources.UnloadUnusedAssets();GC.Collect();
        yield return new WaitForSecondsRealtime(1);
        Line($"Memory at the end: allocated {Mb(Profiler.GetTotalAllocatedMemoryLong())} MB, reserved {Mb(Profiler.GetTotalReservedMemoryLong())} MB, managed {Mb(Profiler.GetMonoUsedSizeLong())} MB");
        Line($"Errors and exceptions logged: {errors}");
        Line("SUPERPERF done");
        yield return new WaitForSecondsRealtime(.5f);
        Application.Quit(0);
    }
}
