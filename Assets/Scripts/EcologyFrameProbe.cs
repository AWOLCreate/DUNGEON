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
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Super-prompt R49.9 (ecology): what a frame with creatures in it draws, read in a built player, since the editor's Frame
// Debugger window cannot be used here (it lists nothing in batch mode and may not be opened on the person's screen).
// Inert unless a DEVELOPMENT build is started with
//   Dungeon.exe -ecoframe <folder> [-ecoLabel d3d12] [-superSeed 3]
// It opens Kista on a fixed seed, stands in the first room past the gate with six creatures in view, and writes:
//   ecoframe-<label>.txt   every render counter the engine offers (draw calls, batches, SetPass, triangles ...), the cameras
//                          the pipeline rendered, and a census of what was visible
//   ecoframe-<label>.raw   a Profiler capture of the same frames (main and render thread), which EcologyCheck.Frame reads
//                          back in the editor as the frame's render events in the order they ran
//   ecoframe-<label>.png   the frame itself
// It never reads or writes the player's save (the scratch build has its own product name, and saving is switched off).
public sealed class EcologyFrameProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Debug.isDebugBuild || Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-ecoframe");
        if(at<0 || at+1>=args.Length)return;
        var o=new GameObject("Ecology frame probe");DontDestroyOnLoad(o);
        var probe=o.AddComponent<EcologyFrameProbe>();probe.folder=args[at+1];
        int l=Array.IndexOf(args,"-ecoLabel");if(l>=0 && l+1<args.Length)probe.label=args[l+1];
        int s=Array.IndexOf(args,"-superSeed");if(s>=0 && s+1<args.Length)int.TryParse(args[s+1],out probe.seed);
    }
    string folder,label="run";int seed=3,errors;
    readonly List<string> report=new();
    readonly Dictionary<string,int> cameras=new();
    int contexts;
    void Line(string s){report.Add(s);Debug.Log("ECOFRAME "+s);File.WriteAllLines(Path.Combine(folder,$"ecoframe-{label}.txt"),report);}
    void Heard(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)errors++;}
    void OnCamera(ScriptableRenderContext context,Camera cam){cameras.TryGetValue(cam.name,out int n);cameras[cam.name]=n+1;}
    void OnContext(ScriptableRenderContext context,List<Camera> all)=>contexts++;
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        Application.runInBackground=true;Application.logMessageReceived+=Heard;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        SaveVault.Enabled=false;NoviceGrace.Enabled=false;
        if(RunManager.Instance)RunManager.Instance.currentDay=1;
        Line($"Ecology frame probe '{label}': Unity {Application.unityVersion}, development {Debug.isDebugBuild}, {SystemInfo.graphicsDeviceType} ({SystemInfo.graphicsDeviceVersion}), {SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height} {Screen.fullScreenMode}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, pipeline {(GraphicsSettings.currentRenderPipeline?GraphicsSettings.currentRenderPipeline.GetType().Name:"built-in")}, SRP batcher {GraphicsSettings.useScriptableRenderPipelineBatching}");
        var kista=DestinationDefinition.All().FirstOrDefault(d=>d.id=="kista");
        if(kista && kista.biome && kista.biome.generation)kista.biome.generation.seedOverride=seed;
        DestinationDefinition.Selected=kista;
        SceneManager.LoadScene("DungeonScene");
        float until=Time.realtimeSinceStartup+90;
        yield return null;
        while((SceneManager.GetActiveScene().name!="DungeonScene" || !DungeonParty.Local<PlayerAttack>() || !KistaWorld.Live || KistaWorld.Live.Rooms.Length==0) && Time.realtimeSinceStartup<until)yield return null;
        var w=KistaWorld.Live;var me=DungeonParty.Local<PlayerAttack>();
        if(!w || !me){Line("FAILED: the dungeon did not open");Application.Quit(2);yield break;}
        yield return new WaitForSecondsRealtime(3);
        var life=me.GetComponent<Health>();if(life)life.Invulnerable=true;
        var room=w.Rooms[Mathf.Min(1,w.Rooms.Length-1)];
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=room.position+Vector3.up*.1f;cc.enabled=true;
        yield return new WaitForSecondsRealtime(1);
        // Six creatures in front of him, as a den would send them.
        var eye=UnityEngine.Camera.main;var ahead=eye?Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up).normalized:Vector3.forward;
        int made=0;string[] kinds={"Hound","Scavenger","Brute","Hound","Scavenger","Skeleton"};
        for(int i=0;i<kinds.Length;i++)
        {
            var d=Resources.Load<MonsterDefinition>("Hunt/"+kinds[i]);
            var at=me.transform.position+ahead*(6+i%3*1.5f)+Vector3.Cross(Vector3.up,ahead)*((i-2.5f)*1.6f);
            if(d && d.prefab && HuntSpawner.Space(at,d.radius,d.height,out var spot)){CreatureVariants.Spawn(d,spot,Quaternion.LookRotation(-ahead),w.transform);made++;}
        }
        yield return new WaitForSecondsRealtime(2);
        Line($"Kista seed {w.plan.seed} day {w.plan.day}, {w.Rooms.Length} rooms; standing in {room.name}; {made} creatures set down in view, {MonsterBrain.Living.Count} alive in the dungeon");
        // Every counter the engine offers in the Render category.
        var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
        var names=new List<string>();var recorders=new List<ProfilerRecorder>();
        foreach(var h in handles)
        {
            var d=ProfilerRecorderHandle.GetDescription(h);
            if(d.Category!=ProfilerCategory.Render || (d.Flags&MarkerFlags.Counter)==0)continue;
            names.Add(d.Name);recorders.Add(ProfilerRecorder.StartNew(d.Category,d.Name));
        }
        RenderPipelineManager.beginCameraRendering+=OnCamera;RenderPipelineManager.endContextRendering+=OnContext;
        string raw=Path.Combine(folder,$"ecoframe-{label}.raw");
        if(File.Exists(raw))File.Delete(raw);
        Profiler.logFile=raw;Profiler.enableBinaryLog=true;Profiler.enabled=true;
        const int frames=120;
        var sum=new double[names.Count];var min=new long[names.Count];var max=new long[names.Count];
        for(int k=0;k<names.Count;k++)min[k]=long.MaxValue;
        var timings=new FrameTiming[1];double cpu=0,gpu=0;int timed=0;
        yield return null;
        for(int f=0;f<frames;f++)
        {
            yield return null;
            for(int k=0;k<names.Count;k++){long v=recorders[k].Valid?recorders[k].LastValue:0;sum[k]+=v;min[k]=Math.Min(min[k],v);max[k]=Math.Max(max[k],v);}
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timings)>0){cpu+=timings[0].cpuMainThreadFrameTime;gpu+=timings[0].gpuFrameTime;timed++;}
        }
        Profiler.enabled=false;Profiler.enableBinaryLog=false;Profiler.logFile="";
        RenderPipelineManager.beginCameraRendering-=OnCamera;RenderPipelineManager.endContextRendering-=OnContext;
        Line($"Render counters over {frames} frames (mean, least to most); {names.Count} offered by this player:");
        for(int k=0;k<names.Count;k++)Line($"  {names[k],-44} {sum[k]/frames,12:0.0}   ({min[k]} to {max[k]})");
        foreach(var r in recorders)r.Dispose();
        Line($"Frame timing: CPU main {(timed>0?cpu/timed:0):0.00} ms, GPU {(timed>0?gpu/timed:0):0.00} ms over {timed} timed frames");
        Line($"Pipeline: {contexts/(float)frames:0.0} context(s) a frame; cameras rendered a frame: {string.Join(", ",cameras.Select(c=>$"{c.Key} x{c.Value/(float)frames:0.0}"))}");
        // What was in view, counted from the scene.
        var seen=FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled && r.isVisible).ToList();
        var mats=new HashSet<Material>();var shaders=new HashSet<Shader>();
        foreach(var r in seen)foreach(var m in r.sharedMaterials)if(m){mats.Add(m);shaders.Add(m.shader);}
        var lights=FindObjectsByType<Light>(FindObjectsSortMode.None).Where(x=>x.isActiveAndEnabled).ToList();
        Line($"Census: {seen.Count} renderers visible ({seen.Count(r=>r is SkinnedMeshRenderer)} skinned, {seen.Count(r=>r is MeshRenderer)} mesh, {seen.Count(r=>r is ParticleSystemRenderer)} particle; {seen.Count(r=>r.shadowCastingMode!=ShadowCastingMode.Off)} cast shadows), {mats.Count} materials on {shaders.Count} shaders; {lights.Count} lights on ({lights.Count(x=>x.shadows!=LightShadows.None)} with shadows)");
        Line($"Creatures' own share: {seen.Count(r=>r.GetComponentInParent<MonsterBrain>())} visible renderers belong to creatures ({MonsterBrain.Living.Count(m=>m && m.GetComponentsInChildren<Renderer>().Any(r=>r.isVisible))} creatures in view)");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"ecoframe-{label}.png"));
        yield return null;yield return null;yield return new WaitForSecondsRealtime(1);
        Line($"Profiler capture {raw}: {(File.Exists(raw)?new FileInfo(raw).Length:0)} bytes; errors and exceptions logged: {errors}");
        Line("ECOFRAME done");
        Application.Quit(0);
    }
}
