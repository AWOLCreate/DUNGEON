using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// RR-010: which scripts allocate garbage every frame. Plays a scene, measures "GC Allocated In Frame" with everything
// on, then turns each script type off in turn and measures again; the difference is that type's share.
//   -executeMethod AllocHunt.Camp / AllocHunt.Dungeon   prints "ALLOC <bytes per frame> <type>" lines, largest first
[InitializeOnLoad]
public static class AllocHunt
{
    const string Key="Dungeon.AllocHunt";
    static IEnumerator<object> job;
    static AllocHunt(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    public static void Camp()=>Begin("Assets/Scenes/CampScene.unity");
    public static void Dungeon()=>Begin("Assets/Scenes/DungeonScene.unity");
    public static void Guild()=>Begin("Assets/Scenes/GuildScene.unity");
    static void Begin(string scene){EditorSceneManager.OpenScene(scene);SessionState.SetString(Key,scene);EditorApplication.EnterPlaymode();}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Hunt();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetString(Key,"");EditorApplication.update-=Tick;
        EditorApplication.ExitPlaymode();EditorApplication.Exit(0);
    }
    static ProfilerRecorder rec;
    static IEnumerable<object> Measure(int frames,List<long> into)
    {
        for(int i=0;i<frames;i++){yield return null;into.Add(rec.LastValue);}
    }
    static IEnumerator<object> Hunt()
    {
        rec=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
        for(float end=Time.realtimeSinceStartup+4;Time.realtimeSinceStartup<end;)yield return null;
        var all=new List<long>();
        foreach(var _ in Measure(120,all))yield return null;
        double baseline=all.Skip(10).Average();
        Debug.Log($"ALLOC baseline {baseline:0} bytes a frame (median {all.OrderBy(x=>x).ElementAt(all.Count/2)})");
        var types=UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)
            .Where(b=>b && b.enabled).GroupBy(b=>b.GetType()).ToList();
        var share=new List<(double bytes,string name,int n)>();
        foreach(var g in types)
        {
            var list=g.Where(b=>b && b.enabled).ToList();
            foreach(var b in list)b.enabled=false;
            var off=new List<long>();
            foreach(var _ in Measure(40,off))yield return null;
            foreach(var b in list)if(b)b.enabled=true;
            for(int i=0;i<5;i++)yield return null;
            share.Add((baseline-off.Skip(5).Average(),g.Key.Name,list.Count));
        }
        foreach(var s in share.OrderByDescending(s=>s.bytes).Take(25))Debug.Log($"ALLOC {s.bytes,8:0} {s.name} (x{s.n})");
        rec.Dispose();
    }
}
