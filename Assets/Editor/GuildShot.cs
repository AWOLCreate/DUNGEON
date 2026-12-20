using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// RR-006: the guild hall seen from the player's eye, rendered in play mode.
//   -executeMethod GuildShot.Run -shotFolder <folder>
// Logs every station and the kit pieces' sizes, then writes Guild0..5.png (960x540) from the spawn and around the hall.
[InitializeOnLoad]
public static class GuildShot
{
    const string Key="Dungeon.GuildShot";
    static IEnumerator<object> job;
    static GuildShot(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-shotFolder");
        SessionState.SetString(Key+".Folder",at>=0?args[at+1]:"Art/PhaseX/Logs/Shots");
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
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
        Debug.Log("GUILDSHOT done");
        EditorApplication.Exit(0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>(),90f))yield return null;
        foreach(var _ in Wait(3))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        Debug.Log($"GUILDSHOT player at {me.transform.position} facing {me.transform.forward}");
        foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var rs=root.GetComponentsInChildren<Renderer>();
            var b=rs.Length>0?rs.Select(r=>r.bounds).Aggregate((a,c)=>{a.Encapsulate(c);return a;}):new Bounds(root.transform.position,Vector3.zero);
            Debug.Log($"GUILDSHOT root {root.name} at {root.transform.position} bounds {b.center} size {b.size} active {root.activeInHierarchy}");
        }
        foreach(var key in new[]{"Court","Flags","Crypt","Pier","Vault","Moss","FireCup","Seat","MapTable","Bunks","Rib","Seal","Ruin","Saint","Plate","Bars"})
        {
            var p=Resources.Load<GameObject>("Kista/"+key);
            if(!p){Debug.Log($"GUILDSHOT kit {key} missing");continue;}
            var o=Object.Instantiate(p,new Vector3(500,0,500),Quaternion.identity);
            var rs=o.GetComponentsInChildren<Renderer>();
            if(rs.Length>0){var b=rs.Select(r=>r.bounds).Aggregate((a,c)=>{a.Encapsulate(c);return a;});Debug.Log($"GUILDSHOT kit {key} min {b.min-new Vector3(500,0,500)} max {b.max-new Vector3(500,0,500)}");}
            Object.Destroy(o);
        }
        string folder=SessionState.GetString(Key+".Folder","");
        Directory.CreateDirectory(folder);
        foreach(var r in me.GetComponentsInChildren<Renderer>())r.enabled=false;
        var eye=me.transform.position+Vector3.up*1.65f;
        var spots=new List<(Vector3 at,Vector3 look)>
        {
            (eye,me.transform.forward),
            (eye,-me.transform.forward),
            (eye,me.transform.right),
            (eye,-me.transform.right),
            (eye+me.transform.forward*8,me.transform.forward),
            (eye+Vector3.up*6-me.transform.forward*4,me.transform.forward+Vector3.down*.5f),
        };
        int n=0;
        foreach(var (at,look) in spots)
        {
            var go=new GameObject("Shot");var cam=go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);cam.fieldOfView=70;
            go.transform.SetPositionAndRotation(at,Quaternion.LookRotation(look));
            var rt=new RenderTexture(960,540,24);cam.targetTexture=rt;cam.Render();
            RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(folder,$"Guild{n++}.png"),tex.EncodeToPNG());
            RenderTexture.active=null;cam.targetTexture=null;Object.Destroy(rt);Object.Destroy(go);
            yield return null;
        }
    }
}
