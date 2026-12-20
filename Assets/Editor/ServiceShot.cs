using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// RR-006: the dungeon's caravan services, rendered in play mode.
//   -executeMethod ServiceShot.Run -shotFolder <folder>
// Writes Service0..3.png (960x540), two views of each service station.
[InitializeOnLoad]
public static class ServiceShot
{
    const string Key="Dungeon.ServiceShot";
    static IEnumerator<object> job;
    static ServiceShot(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-shotFolder");
        SessionState.SetString(Key+".Folder",at>=0?args[at+1]:"Art/PhaseX/Logs/Shots");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log("SERVICESHOT done");
        EditorApplication.Exit(0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>!(!DungeonParty.Local<PlayerAttack>() || !Object.FindAnyObjectByType<WorldProcessStation>()),90f))yield return null;
        foreach(var _ in Wait(3))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        string folder=SessionState.GetString(Key+".Folder","");
        Directory.CreateDirectory(folder);
        foreach(var r in me.GetComponentsInChildren<Renderer>())r.enabled=false;
        var spots=new List<(Vector3 at,Vector3 look)>();
        foreach(var st in Object.FindObjectsByType<WorldProcessStation>(FindObjectsSortMode.None))
        {
            Debug.Log($"SERVICESHOT {st.name} at {st.transform.position}");
            var p=st.transform.position;
            spots.Add((p+new Vector3(.8f,1.6f,-2.6f),(p+Vector3.up*.7f)-(p+new Vector3(.8f,1.6f,-2.6f))));
            spots.Add((p+new Vector3(-2.2f,1.5f,1.2f),(p+Vector3.up*.7f)-(p+new Vector3(-2.2f,1.5f,1.2f))));
        }
        int n=0;
        foreach(var (at,look) in spots)
        {
            var go=new GameObject("Shot");var cam=go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);cam.fieldOfView=70;
            go.transform.SetPositionAndRotation(at,Quaternion.LookRotation(look));
            var rt=new RenderTexture(960,540,24);cam.targetTexture=rt;cam.Render();
            RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(folder,$"Service{n++}.png"),tex.EncodeToPNG());
            RenderTexture.active=null;cam.targetTexture=null;Object.Destroy(rt);Object.Destroy(go);
            yield return null;
        }
    }
}
