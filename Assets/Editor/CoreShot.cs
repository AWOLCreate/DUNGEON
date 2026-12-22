using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;

// The camp and the guild from the player's eye, in play mode, and what a frame costs there.
//   -executeMethod CoreShot.Guild | CoreShot.Camp -shotFolder <folder> [-shots name:x/y/z:lx/ly/lz;...] [-hour 0..24]
// Without -shots: from where the player starts, looking ahead. "CORESHOT frame" is the median of 240 renders at 1920x1080.
[InitializeOnLoad]
public static class CoreShot
{
    const string Key="Dungeon.CoreShot";
    static IEnumerator<object> job;
    static CoreShot(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    public static void Guild()=>Begin("GuildScene");
    public static void Camp()=>Begin("CampScene");
    static string Arg(string name){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:"";}
    // A check that needs the scene in another state sets it here before the photos.
    public static Action Prepare;
    static void Begin(string scene)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
        SessionState.SetString(Key,scene);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetString(Key,"");
        EditorApplication.update-=Tick;
        if(CampWorks.StorageKey=="Dungeon.Camp.Test")CampWorks.ResetCamp();
        Debug.Log("CORESHOT done");
        EditorApplication.Exit(0);
    }
    static Vector3 V(string s){var p=s.Split('/').Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray();return new Vector3(p[0],p[1],p[2]);}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>(),90f))yield return null;
        if(Arg("-hour")!="")WorldMood.ForceHour=float.Parse(Arg("-hour"),CultureInfo.InvariantCulture);
        foreach(var _ in TrialWait.Seconds(Arg("-hour")!=""?6f:3f))yield return null;
        if(Environment.GetCommandLineArgs().Contains("-built")){CampWorks.StorageKey="Dungeon.Camp.Test";CampPlaceCheck.BuyAll();}
        Prepare?.Invoke();yield return null;yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        Debug.Log($"CORESHOT player at {me.transform.position} facing {me.transform.forward}");
        foreach(var r in me.GetComponentsInChildren<Renderer>())r.enabled=false;
        string folder=Arg("-shotFolder");if(folder=="")folder="Shots";
        Directory.CreateDirectory(folder);
        var eye=me.transform.position;eye.y=1.65f;
        var spots=new List<(string name,Vector3 at,Vector3 look)>{("start",eye,eye+me.transform.forward*5)};
        foreach(var s in Arg("-shots").Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries)){var p=s.Split(':');spots.Add((p[0],V(p[1]),V(p[2])));}
        var go=new GameObject("Shot");var cam=go.AddComponent<Camera>();
        cam.CopyFrom(me.playerCamera?me.playerCamera:Camera.main);cam.enabled=false;
        var rt=new RenderTexture(1920,1080,24);cam.targetTexture=rt;
        var tex=new Texture2D(1920,1080,TextureFormat.RGB24,false);var one=new Texture2D(1,1,TextureFormat.RGB24,false);
        foreach(var (name,at,look) in spots)
        {
            go.transform.SetPositionAndRotation(at,Quaternion.LookRotation(look-at));
            for(int i=0;i<3;i++){cam.Render();yield return null;}
            cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1080),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
            if(name!="start")continue;
            var ms=new List<double>();
            for(int i=0;i<260;i++)
            {
                var w=Stopwatch.StartNew();
                cam.Render();RenderTexture.active=rt;one.ReadPixels(new Rect(0,0,1,1),0,0);
                if(i>=20)ms.Add(w.Elapsed.TotalMilliseconds);
                if(i%20==0)yield return null;
            }
            ms.Sort();
            var lit=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            Debug.Log($"CORESHOT frame {ms[ms.Count/2]:F2} ms median, {ms[(int)(ms.Count*.95)]:F2} ms at 95%, {lit.Length} renderers, {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length} lights");
        }
        RenderTexture.active=null;
    }
}
