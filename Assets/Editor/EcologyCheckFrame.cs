using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

// Pass 7 (R49.9): the frame's render events, read another way than the Frame Debugger window.
//   -executeMethod EcologyCheck.Frame -ecoFrame <folder> [-ecoLabel d3d12]
// Reads what EcologyFrameProbe wrote in a development player (ecoframe-<label>.raw, a Profiler capture of a frame with
// creatures in view) and lays out one frame's render work in the order it ran: the pipeline's passes on the main thread
// and what the render thread submitted, each with its time, plus the render counters stored in the capture. Written to
// ecoframe-<label>-events.txt beside the capture. No scene is opened and nothing is played.
public static partial class EcologyCheck
{
    // "Draw Calls Count" and "Batches Count" are not offered by this player (URP, SRP batcher): the draws are counted by kind.
    static readonly string[] frameCounters={"Draw Calls Count","Batches Count","SRP Batcher Draw Calls Count","Standard Draw Calls Count","Null Geometry Draw Calls Count","Dynamic Batches Count","SetPass Calls Count","Triangles Count","Vertices Count","Shadow Casters Count","Visible Skinned Meshes Count","Render Textures Count","Used Textures Count"};
    static readonly string[] framePasses={"Draw Main Light Shadowmap","Draw Additional Lights Shadowmap","DrawDepthNormalPrepass","DrawOpaqueObjects","DrawSkybox","Volumetric march","Volumetric composite","DrawTransparentObjects","Bloom","Blit Post Processing","DrawScreenSpaceUI"};
    static void FrameDone()
    {
        Debug.Log($"ECO results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    public static void Frame()
    {
        count=0;errors=0;
        string folder=Arg("-ecoFrame",""),label=Arg("-ecoLabel","run");
        string raw=Path.Combine(folder,$"ecoframe-{label}.raw"),told=Path.Combine(folder,$"ecoframe-{label}.txt");
        bool loaded=File.Exists(raw) && ProfilerDriver.LoadProfile(raw,false);
        int first=ProfilerDriver.firstFrameIndex,last=ProfilerDriver.lastFrameIndex;
        Ok(loaded && last-first>30,$"the player's capture is read back in the editor ({raw}, {(File.Exists(raw)?new FileInfo(raw).Length/1024:0)} KB, frames {first}..{last})");
        if(!loaded || last-first<=30){FrameDone();return;}
        int frame=last-3;
        var text=new List<string>();
        if(File.Exists(told))text.AddRange(File.ReadAllLines(told).Take(3));
        text.Add("");text.Add($"One frame's render events in the order they ran (frame {frame} of the capture). Indent is nesting; time in ms.");
        var counts=new Dictionary<string,int>();int renderSamples=0,mainRender=0,draws=0,passes=0;string threads="";
        var passNames=new List<string>();var stored=new Dictionary<string,long>();var order=new List<string>();
        for(int t=0;t<64;t++)
            using(var view=ProfilerDriver.GetRawFrameDataView(frame,t))
            {
                if(view==null || !view.valid)break;
                threads+=(threads==""?"":", ")+view.threadName+" "+view.sampleCount;
                bool render=view.threadName=="Render Thread",main=view.threadName=="Main Thread";
                if(main)
                {
                    text.Add("");text.Add("Counters stored in this frame:");
                    foreach(string name in frameCounters)
                    {
                        int id=view.GetMarkerId(name);
                        bool has=id!=-1 && view.HasCounterValue(id);long value=has?view.GetCounterValueAsLong(id):0;
                        if(has)stored[name]=value;
                        text.Add($"  {name,-32} {(has?value.ToString():"not in the capture")}");
                    }
                }
                if(!render && !main)continue;
                text.Add("");text.Add($"--- {view.threadName} ({view.sampleCount} samples, frame {view.frameTimeMs:0.00} ms)"+(main?": the render loop only":""));
                var left=new List<int>();var names=new List<string>();int inLoop=-1;
                for(int s=0;s<view.sampleCount;s++)
                {
                    while(left.Count>0 && left[^1]<=0){left.RemoveAt(left.Count-1);names.RemoveAt(names.Count-1);if(inLoop>=left.Count)inLoop=-1;}
                    if(left.Count>0)left[^1]--;
                    string name=view.GetSampleName(s)??"(unnamed)";int depth=left.Count;
                    if(main && inLoop<0 && (name.Contains("RenderPipelineManager.DoRenderLoop") || name.Contains("UniversalRenderPipeline") || name=="PostLateUpdate.FinishFrameRendering"))inLoop=depth;
                    bool show=render || inLoop>=0;
                    if(show)
                    {
                        if(render)renderSamples++;else mainRender++;
                        counts.TryGetValue(name,out int had);counts[name]=had+1;
                        bool draw=name.Contains("Draw") && !name.Contains("Pass") || name.Contains("SRPBatcher") || name.Contains("BatchRenderer");
                        if(render && draw)draws++;
                        if(main && (name.EndsWith("Pass") || name.Contains("RenderPass") || name.StartsWith("Draw") || name.Contains("Shadow")) && !passNames.Contains(name)){passNames.Add(name);passes++;}
                        if(render && System.Array.IndexOf(framePasses,name)>=0 && !order.Contains(name))order.Add(name);
                        if(text.Count<6000)text.Add($"{view.GetSampleTimeMs(s),8:0.000}  {new string(' ',Mathf.Min(depth,24))}{name}");
                    }
                    left.Add(view.GetSampleChildrenCount(s));names.Add(name);
                }
            }
        text.Add("");text.Add("Events by name, most frequent first:");
        foreach(var k in counts.OrderByDescending(k=>k.Value).Take(60))text.Add($"  {k.Value,5}  {k.Key}");
        string outFile=Path.Combine(folder,$"ecoframe-{label}-events.txt");
        File.WriteAllLines(outFile,text);
        Debug.Log($"ECO data FRAME threads in the capture: {threads}");
        Debug.Log($"ECO data FRAME most frequent events: {string.Join("; ",counts.OrderByDescending(k=>k.Value).Take(25).Select(k=>k.Key+" x"+k.Value))}");
        Debug.Log($"ECO data FRAME pass-like samples on the main thread: {string.Join("; ",passNames.Take(40))}");
        Ok(renderSamples>50 && mainRender>20,$"one frame is laid out in running order: {mainRender} samples of the render loop on the main thread, {renderSamples} on the render thread, {draws} of them draw submissions; {passes} distinct pass-like samples; written to {outFile}");
        long srp=stored.TryGetValue("SRP Batcher Draw Calls Count",out long a)?a:0,plain=stored.TryGetValue("Standard Draw Calls Count",out long b)?b:0,none=stored.TryGetValue("Null Geometry Draw Calls Count",out long c)?c:0;
        Ok(srp+plain+none>0 && stored.ContainsKey("SetPass Calls Count"),$"the frame's draw counts are in the capture: {srp} SRP batcher, {plain} standard and {none} null-geometry draw calls ({srp+plain+none} in all), {(stored.TryGetValue("SetPass Calls Count",out long sp)?sp:0)} SetPass calls, {(stored.TryGetValue("Triangles Count",out long tr)?tr:0)} triangles, {(stored.TryGetValue("Shadow Casters Count",out long sc)?sc:0)} shadow casters; the names \"Draw Calls Count\" and \"Batches Count\" are offered by this player: {stored.ContainsKey("Draw Calls Count")}, {stored.ContainsKey("Batches Count")}");
        Ok(order.Count>=8 && order.IndexOf("Draw Main Light Shadowmap")>=0 && order.IndexOf("Draw Main Light Shadowmap")<order.IndexOf("DrawOpaqueObjects") && order.IndexOf("DrawOpaqueObjects")<order.IndexOf("DrawTransparentObjects"),$"the render thread ran the pipeline's passes in this order: {string.Join(" > ",order)}");
        FrameDone();
    }
}
