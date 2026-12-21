using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sections 24-25 (R25.9, R25.12, R25.13): "Dungeon.exe -lightperf <folder>" (development builds) measures what the lighting
// costs in the player itself: the same walk through Kista at midday, room to room on a fixed path, once per volumetric
// setting (off; glows; geometry shafts; ray-marched at half and at quarter resolution), alternating off and on so drift
// shows. Each setting records the player's own render counters (draw calls, batches, SetPass calls, triangles, through
// ProfilerRecorder) and wall-clock frame times, CPU and GPU frame times from FrameTimingManager. Writes LightPerf.txt and
// quits. It measures; it does not assert.
public sealed class LightPerf : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Debug.isDebugBuild || Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-lightperf");
        if(at<0 || at+1>=args.Length)return;
        var o=new GameObject("Light perf");DontDestroyOnLoad(o);
        o.AddComponent<LightPerf>().folder=args[at+1];
    }
    string folder;int errors;
    readonly List<string> report=new();
    void OnEnable()=>Application.logMessageReceived+=Heard;
    void OnDisable()=>Application.logMessageReceived-=Heard;
    void Heard(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)errors++;}
    void Line(string s){report.Add(s);Debug.Log("LIGHTPERF "+s);}
    static float Median(List<float> v){if(v.Count==0)return 0;var c=v.OrderBy(x=>x).ToList();return c[c.Count/2];}
    static float Pct(List<float> v,float p){if(v.Count==0)return 0;var c=v.OrderBy(x=>x).ToList();return c[Mathf.Min(c.Count-1,(int)(c.Count*p))];}
    IEnumerator Load(string scene)
    {
        float t0=Time.realtimeSinceStartup;var old=KistaWorld.Live;
        SceneManager.LoadScene(scene);
        yield return null;
        while(old && KistaWorld.Live==old && Time.realtimeSinceStartup<t0+10)yield return null;
        while((SceneManager.GetActiveScene().name!=scene || !DungeonParty.Local<PlayerAttack>() || scene=="DungeonScene" && (!KistaWorld.Live || KistaWorld.Live.Rooms.Length==0)) && Time.realtimeSinceStartup<t0+90)yield return null;
        yield return new WaitForSecondsRealtime(2);
    }
    IEnumerator Walk(string name,int quality,int resolution,float seconds)
    {
        var tune=VolumetricTuning.Live;
        tune.enabled=quality>0;tune.quality=Mathf.Max(0,quality);tune.resolution=resolution;
        var w=KistaWorld.Live;var me=DungeonParty.Local<PlayerAttack>();
        var cc=me?me.GetComponent<CharacterController>():null;
        var vol=FindAnyObjectByType<VolumetricShafts>();
        // The same path for every setting: room to room in order, each faced toward the next.
        void Step(int i)
        {
            if(!w || !me || w.Rooms.Length<2)return;
            var a=w.Rooms[i%w.Rooms.Length];var b=w.Rooms[(i+1)%w.Rooms.Length];
            var dir=b.position-a.position;dir.y=0;
            if(cc)cc.enabled=false;
            me.transform.SetPositionAndRotation(a.position+Vector3.up*.1f,dir.sqrMagnitude>.01f?Quaternion.LookRotation(dir):me.transform.rotation);
            if(cc)cc.enabled=true;
        }
        Step(0);
        yield return new WaitForSecondsRealtime(1.5f);   // settle: the setting's objects built, the first scan done
        using var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        using var batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
        using var setpass=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
        using var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        var dc=new List<float>();var bc=new List<float>();var sp=new List<float>();var tc=new List<float>();
        var frame=new List<float>();var cpu=new List<float>();var gpu=new List<float>();var lit=new List<float>();
        var timings=new FrameTiming[1];
        // Every render counter this player exposes (names differ between Unity versions and graphics paths): medians listed.
        var all=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(all);
        var counters=new List<(string name,ProfilerRecorder rec,List<float> v)>();
        foreach(var h in all)
        {
            var d=ProfilerRecorderHandle.GetDescription(h);
            if(d.Category!=ProfilerCategory.Render || d.UnitType!=ProfilerMarkerDataUnit.Count)continue;
            if(!(d.Name.Contains("Draw") || d.Name.Contains("Batch") || d.Name.Contains("SetPass") || d.Name.Contains("Shadow Casters")))continue;
            counters.Add((d.Name,ProfilerRecorder.StartNew(ProfilerCategory.Render,d.Name),new List<float>()));
        }
        int room=0;float next=Time.realtimeSinceStartup+1.5f,end=Time.realtimeSinceStartup+seconds;
        yield return null;
        double last=Time.realtimeSinceStartupAsDouble;
        while(Time.realtimeSinceStartup<end)
        {
            if(Time.realtimeSinceStartup>=next){next=Time.realtimeSinceStartup+1.5f;Step(++room);}
            yield return null;
            double now=Time.realtimeSinceStartupAsDouble;frame.Add((float)((now-last)*1000));last=now;
            if(draws.Valid)dc.Add(draws.LastValue);if(batches.Valid)bc.Add(batches.LastValue);
            if(setpass.Valid)sp.Add(setpass.LastValue);if(tris.Valid)tc.Add(tris.LastValue);
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timings)>0){if(timings[0].cpuFrameTime>0)cpu.Add((float)timings[0].cpuFrameTime);if(timings[0].gpuFrameTime>0)gpu.Add((float)timings[0].gpuFrameTime);}
            if(vol)lit.Add(vol.Glows+vol.ShaftsLit);
            foreach(var c in counters)if(c.rec.Valid)c.v.Add(c.rec.LastValue);
        }
        string Gpu()=>gpu.Count>0?$"gpu median {Median(gpu),5:0.00} ms 95th {Pct(gpu,.95f),5:0.00}":"gpu n/a";
        string Cpu()=>cpu.Count>0?$"cpu median {Median(cpu),5:0.00} ms":"cpu n/a";
        Line($"{name,-30} frames {frame.Count,5}  frame median {Median(frame),5:0.00} ms 95th {Pct(frame,.95f),5:0.00} 99th {Pct(frame,.99f),5:0.00}  {Cpu()}  {Gpu()}  "+
             $"draw calls median {Median(dc),5:0} max {(dc.Count>0?dc.Max():0),5:0}  batches {Median(bc),5:0}  setpass {Median(sp),4:0}  triangles {Median(tc)/1000,6:0.0}k  "+
             $"volumetric lights+shafts {(lit.Count>0?lit.Average():0),4:0.0}{(vol && vol.Marching?"  (ray-marched)":"")}");
        Line("    render counters (median, max): "+string.Join(";  ",counters.Select(c=>$"{c.name} {Median(c.v):0} / {(c.v.Count>0?c.v.Max():0):0}")));
        foreach(var c in counters)c.rec.Dispose();
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        Application.runInBackground=true;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        Line($"Build {Application.version} (development build), Unity {Application.unityVersion}");
        Line($"Machine: {SystemInfo.processorType} ({SystemInfo.processorCount} threads), {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {SystemInfo.operatingSystem}");
        Line($"Screen {Screen.width}x{Screen.height} {Screen.fullScreenMode}; quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}; vsync off, no frame limit; Lighting setting {GameSettings.Lighting}, Atmosphere {(GameSettings.Atmosphere?"on":"off")}");
        WorldMood.ForceHour=13;
        yield return Load("CampScene");
        DestinationDefinition.Selected=DestinationDefinition.All().FirstOrDefault(d=>d.id=="kista");
        yield return Load("DungeonScene");
        var w=KistaWorld.Live;
        Line($"Kista generated: {(w?w.Rooms.Length:0)} rooms; the walk visits them in order at 1.5 s a room, the same path for every setting, midday.");
        int q0=VolumetricTuning.Live.quality,r0=VolumetricTuning.Live.resolution;bool e0=VolumetricTuning.Live.enabled;
        const float s=24;
        yield return Walk("volumetric off",0,2,s);
        yield return Walk("tier 3 ray-marched, 1/2 res",3,2,s);
        yield return Walk("volumetric off (again)",0,2,s);
        yield return Walk("tier 3 ray-marched, 1/4 res",3,4,s);
        yield return Walk("tier 2 geometry shafts",2,2,s);
        yield return Walk("tier 1 glows only",1,2,s);
        yield return Walk("tier 3 ray-marched, 1/2 res (again)",3,2,s);
        yield return Walk("volumetric off (third)",0,2,s);
        VolumetricTuning.Live.quality=q0;VolumetricTuning.Live.resolution=r0;VolumetricTuning.Live.enabled=e0;WorldMood.ForceHour=-1;
        Line($"Errors and exceptions logged: {errors}");
        File.WriteAllLines(Path.Combine(folder,"LightPerf.txt"),report);
        Debug.Log("LIGHTPERF done");
        Application.Quit(0);
    }
}
