using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;
using Object=UnityEngine.Object;

// EcologyCheck, section 49.9 (DungeonScene):
//   -executeMethod EcologyCheck.Profile [-ecoProfile <folder>] [-ecoN 40]
// Makes the captures the section asks for, with a populated dungeon running, and reads each one back:
//   ecology.raw    a Unity Profiler capture (open it in the Profiler window: CPU module, Hierarchy or Timeline view)
//   ecology.snap   a Memory Profiler snapshot (open it with the Memory Profiler package)
//   ecology.txt    what was read back out of them: the frame's script samples in timeline order and by cost, the
//                  Frame Debugger's event list, the render counters, and the AI's own diagnostics
public static partial class EcologyCheck
{
    public static void Profile()=>Begin("profile",Dungeon);
    static IEnumerator<object> ProfileRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        string folder=Arg("-ecoProfile",Path.Combine(Path.GetTempPath(),"DungeonEcologyProfile"));
        Directory.CreateDirectory(folder);
        var text=new List<string>{$"Ecology profile, seed {plan.seed} day {plan.day}, Unity {Application.unityVersion}, editor batch mode (indicative: a player build is faster)"};
        // A populated dungeon: every den's creatures out at once, and a handful round the player at full fidelity.
        int n=int.Parse(Arg("-ecoN","40"));
        string[] kinds={"Scavenger","Hound","Brute","Skeleton","Spider","Knight","Bat"};
        var rooms=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>!plan.rooms[i].azure && Level(RoomGraph.Position(i))).ToList();
        var herd=new List<MonsterBrain>();
        for(int i=0;i<n*3 && herd.Count<n && rooms.Count>0;i++)
        {
            int room=rooms[i%rooms.Count];float reach=Mathf.Max(2,RoomGraph.Size(room)*.25f);
            var m=Place(world,kinds[i%kinds.Length],RoomGraph.Position(room)+Quaternion.Euler(0,i*97,0)*Vector3.forward*reach*((i/rooms.Count)%3)*.4f);
            if(m)herd.Add(m);
        }
        foreach(var _ in Wait(4))yield return null;
        PopulationLedger.Census(true);
        var tiers=herd.Where(m=>m).GroupBy(m=>m.Tier).OrderBy(g=>g.Key).Select(g=>g.Key+" "+g.Count()).ToList();
        // Batch mode has no Game view, so nothing is drawn unless asked: the player's camera draws each frame into a texture.
        var eye=Camera.main?Camera.main:Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault(c=>c.isActiveAndEnabled);
        var canvas=new RenderTexture(1280,720,24);var hadTarget=eye?eye.targetTexture:null;
        long drawSum=0,batchSum=0,passSum=0,triSum=0;
        void Draw(bool count)
        {
            if(!eye)return;
            eye.targetTexture=canvas;eye.Render();eye.targetTexture=hadTarget;
            if(count){drawSum+=UnityStats.drawCalls;batchSum+=UnityStats.dynamicBatches+UnityStats.staticBatches+UnityStats.instancedBatches;passSum+=UnityStats.setPassCalls;triSum+=UnityStats.triangles;}
        }
        // ---- The render counters the Frame Debugger's header shows.
        var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        var batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
        var passes=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
        var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        var alloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
        // ---- 1. Profiler capture.
        string raw=Path.Combine(folder,"ecology.raw");
        if(File.Exists(raw))File.Delete(raw);
        Profiler.logFile=raw;Profiler.enableBinaryLog=true;Profiler.enabled=true;
        var gc=new List<long>();var frameMs=new List<double>();var clock=System.Diagnostics.Stopwatch.StartNew();
        const int frames=240;
        for(int i=0;i<frames;i++)
        {
            yield return null;Draw(true);
            frameMs.Add(clock.Elapsed.TotalMilliseconds);clock.Restart();gc.Add(alloc.Valid?alloc.LastValue:0);
        }
        Profiler.enabled=false;Profiler.enableBinaryLog=false;Profiler.logFile="";
        yield return null;yield return null;
        long rawSize=File.Exists(raw)?new FileInfo(raw).Length:0;
        // Read back: the last whole frame's main thread, as the Timeline lays it out and as the Hierarchy totals it.
        bool loaded=rawSize>0 && ProfilerDriver.LoadProfile(raw,false);
        yield return null;
        int first=ProfilerDriver.firstFrameIndex,last=ProfilerDriver.lastFrameIndex,samples=0,scripts=0,deepest=0;
        var cost=new Dictionary<string,(double ms,int calls)>();var timeline=new List<string>();double frameTime=0;
        if(loaded && last>first)
        {
            int taken=0;
            for(int frame=last-1;frame>first && taken<30;frame--,taken++)
                using(var view=ProfilerDriver.GetRawFrameDataView(frame,0))
                {
                    if(view==null || !view.valid)continue;
                    if(taken==0){frameTime=view.frameTimeMs;samples=view.sampleCount;}
                    var depth=new Stack<int>();
                    for(int s=0;s<view.sampleCount;s++)
                    {
                        while(depth.Count>0 && depth.Peek()<=0)depth.Pop();
                        if(depth.Count>0){int left=depth.Pop();depth.Push(left-1);}
                        string name=view.GetSampleName(s);double ms=view.GetSampleTimeMs(s);
                        if(taken==0)deepest=Mathf.Max(deepest,depth.Count);
                        bool script=name.EndsWith(".Update() [Invoke]") || name.EndsWith(".LateUpdate() [Invoke]") || name.EndsWith(".FixedUpdate() [Invoke]") || name.StartsWith("Ecology.");
                        if(script)
                        {
                            cost.TryGetValue(name,out var had);cost[name]=(had.ms+ms,had.calls+1);
                            if(taken==0){scripts++;if(timeline.Count<400)timeline.Add($"{view.GetSampleStartTimeMs(s)-view.frameStartTimeMs:0.000} ms  +{ms:0.000}  {new string(' ',Mathf.Min(depth.Count,8))}{name}");}
                        }
                        depth.Push(view.GetSampleChildrenCount(s));
                    }
                }
            text.Add($"");text.Add($"PROFILER {raw} ({rawSize} bytes), frames {first}..{last}; last whole frame {frameTime:0.00} ms on the main thread, {samples} samples, {deepest} deep");
            text.Add("Script samples by cost, mean per frame over the last 30 frames (Hierarchy view):");
            foreach(var k in cost.OrderByDescending(k=>k.Value.ms).Take(25))text.Add($"  {k.Value.ms/30:0.000} ms  {k.Value.calls/30f:0.#} calls  {k.Key}");
            text.Add("The last frame's script samples in the order they ran (Timeline view, main thread; first 400):");
            text.AddRange(timeline.Select(l=>"  "+l));
        }
        var top=cost.OrderByDescending(k=>k.Value.ms).Take(4).Select(k=>$"{k.Key.Replace("() [Invoke]","").Replace("Assembly-CSharp.dll!::","")} {k.Value.ms/30:0.00} ms").ToList();
        double brainMs=cost.Where(k=>k.Key.Contains("MonsterBrain.")).Sum(k=>k.Value.ms)/30;
        Ok(loaded && last-first>=frames/2 && samples>100 && cost.Count>0,
            $"Profiler: a {rawSize/1024} KB capture of {last-first+1} frames with {herd.Count(m=>m)} creatures out ({string.Join(", ",tiers)}) is written and read back: last frame {frameTime:0.00} ms on the main thread in {samples} samples; dearest scripts {string.Join("; ",top)}");
        Ok(timeline.Count>0 && brainMs>0,$"Timeline: the same frame laid out in running order, {scripts} script samples to {deepest} deep (written to ecology.txt); all MonsterBrain samples together {brainMs:0.00} ms a frame, {(herd.Count(m=>m)>0?brainMs*1000/herd.Count(m=>m):0):0} us a creature");
        // ---- 2. Memory Profiler snapshot.
        string snap=Path.Combine(folder,"ecology.snap");
        if(File.Exists(snap))File.Delete(snap);
        bool done=false,good=false;
        Unity.Profiling.Memory.MemoryProfiler.TakeSnapshot(snap,(path,ok)=>{done=true;good=ok;},Unity.Profiling.Memory.CaptureFlags.ManagedObjects|Unity.Profiling.Memory.CaptureFlags.NativeObjects);
        for(int i=0;i<1800 && !done;i++)yield return null;
        long snapSize=File.Exists(snap)?new FileInfo(snap).Length:0;
        long mono=Profiler.GetMonoUsedSizeLong(),total=Profiler.GetTotalAllocatedMemoryLong();
        int brains=Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).Length;
        text.Add("");text.Add($"MEMORY {snap} ({snapSize} bytes): managed heap in use {mono/1048576f:0.0} MB, native allocated {total/1048576f:0.0} MB, {brains} MonsterBrain, {PopulationLedger.Actors.Count} population records, {Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Length} dens; GC allocated per frame during the capture: mean {gc.Average()/1024:0.0} KB, worst {gc.Max()/1024f:0.0} KB");
        Ok(done && good && snapSize>1000000,$"Memory Profiler: a snapshot of managed and native objects is taken ({snapSize/1048576f:0.0} MB at {snap}); managed heap {mono/1048576f:0.0} MB with {brains} creatures and {PopulationLedger.Actors.Count} records; GC allocated in a frame {gc.Average()/1024:0.0} KB mean");
        // ---- 3. Frame Debugger.
        int events=-1;string how="";var names=new List<string>();
        var util=typeof(Editor).Assembly.GetType("UnityEditorInternal.FrameDebuggerInternal.FrameDebuggerUtility")??typeof(Editor).Assembly.GetType("UnityEditorInternal.FrameDebuggerUtility");
        const BindingFlags any=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        if(util!=null)
        {
            object Call(string method,params object[] args){var m=util.GetMethods(any).FirstOrDefault(x=>x.Name==method && x.GetParameters().Length==args.Length);return m?.Invoke(null,args);}
            object Get(string prop)=>util.GetProperty(prop,any)?.GetValue(null);
            bool on=false;
            try{object local=Call("GetRemotePlayerGUID")??0;Call("SetEnabled",true,local);on=true;}catch(Exception e){how="could not be switched on: "+(e.InnerException??e).Message;}
            if(on)
            {
                for(int i=0;i<30;i++){yield return null;Draw(false);}
                try
                {
                    events=Convert.ToInt32(Get("count")??-1);
                    for(int i=0;i<events && i<400;i++)names.Add(Convert.ToString(Call("GetFrameEventInfoName",i)??""));
                }
                catch(Exception e){how="could not be read: "+(e.InnerException??e).Message;}
                try{Call("SetEnabled",false,Call("GetRemotePlayerGUID")??0);}catch(Exception){}
            }
        }
        else how="FrameDebuggerUtility not found in this editor";
        text.Add("");text.Add($"FRAME DEBUGGER: {(events>=0?events+" events in the frame":how)}; render counters, mean over {frames} frames: {drawSum/(float)frames:0} draw calls, {batchSum/(float)frames:0} batches, {passSum/(float)frames:0} SetPass calls, {triSum/(float)frames:0} triangles");
        foreach(var g in names.GroupBy(x=>x).OrderByDescending(g=>g.Count()).Take(40))text.Add($"  {g.Count()} x {g.Key}");
        // Batch mode draws no Game view, and the Frame Debugger lists only what a view draws: so here it has nothing to
        // list. What can be had without a window: the frame itself, drawn through the player's camera and written out, and a
        // census of what that camera drew.
        Draw(false);
        string shot=Path.Combine(folder,"ecology_frame.png");
        var was=RenderTexture.active;RenderTexture.active=canvas;
        var picture=new Texture2D(canvas.width,canvas.height,TextureFormat.RGB24,false);
        picture.ReadPixels(new Rect(0,0,canvas.width,canvas.height),0,0);picture.Apply();RenderTexture.active=was;
        File.WriteAllBytes(shot,picture.EncodeToPNG());
        var pixels=picture.GetPixels32();long lit=0;for(int i=0;i<pixels.Length;i+=97)if(pixels[i].r+pixels[i].g+pixels[i].b>24)lit++;
        float litShare=lit/(pixels.Length/97f);
        var seen=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(x=>x.enabled && x.isVisible).ToList();
        int mats=seen.SelectMany(x=>x.sharedMaterials).Where(x=>x).Distinct().Count();
        int skinned=seen.Count(x=>x is SkinnedMeshRenderer);
        int lamps=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(x=>x.isActiveAndEnabled),shadowed=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(x=>x.isActiveAndEnabled && x.shadows!=LightShadows.None);
        text.Add($"RENDER CENSUS (not the Frame Debugger): {seen.Count} renderers drawn by {(eye?eye.name:"no camera")} ({skinned} skinned), {mats} materials, {lamps} lights on ({shadowed} casting shadows); frame written to {shot}, {litShare:P0} of it lit");
        Debug.Log($"ECO data Frame Debugger in batch mode: {(events>=0?events+" events listed":how)}; engine render counters {drawSum/(float)frames:0} draw calls, {passSum/(float)frames:0} SetPass (no Game view is drawn in batch mode, so neither has anything to count)");
        Ok(File.Exists(shot) && seen.Count>0 && litShare>.02f,$"Render census in place of the Frame Debugger (which lists {events} events with no Game view to draw): the frame through {(eye?eye.name:"no camera")} is written to ecology_frame.png ({litShare:P0} of it lit) with {seen.Count} renderers drawn ({skinned} skinned), {mats} materials, {lamps} lights on, {shadowed} casting shadows");
        // ---- 4. The AI's own diagnostics.
        text.Add("");text.Add("AI DIAGNOSTICS");
        text.Add("  "+PopulationLedger.Summary());
        text.Add($"  tiers: {string.Join(", ",tiers)}; tier changes {PopulationLedger.TierChanges}; evaluations {PopulationLedger.Evaluations}; reinforcements {PopulationLedger.Reinforcements}; den sites {DenSite.All.Count} ({DenSite.Lost} lost)");
        foreach(var g in herd.Where(m=>m).GroupBy(m=>m.data.title).OrderBy(g=>g.Key))text.Add($"  {g.Key}: {g.Count()} out, states {string.Join(", ",g.GroupBy(m=>m.State).Select(s=>s.Key+" "+s.Count()))}");
        foreach(var region in PopulationLedger.Regions.OrderBy(x=>x.band))text.Add($"  band {region.band}: initial {region.initial}, living {region.living}, pending {region.pending}, dead {region.dead}, sites {DenSite.Standing(region.band)}/{DenSite.Total(region.band)}, verdict '{region.lastVerdict}'");
        string report=Path.Combine(folder,"ecology.txt");
        File.WriteAllLines(report,text);
        Ok(File.Exists(report) && PopulationLedger.Summary().Length>0,$"AI diagnostics: the population books, tiers, states by kind and regions are written beside the captures ({report}, {text.Count} lines): {PopulationLedger.Summary()}");
        draws.Dispose();batches.Dispose();passes.Dispose();tris.Dispose();alloc.Dispose();
    }
}
