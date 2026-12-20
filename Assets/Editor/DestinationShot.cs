using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X section 184: destination artwork rendered from the generated destination itself.
//   -executeMethod DestinationShot.Run -destination hollowdeep -shotFolder <folder>
// Writes Candidate0..5.png (720x480) from the largest halls, looking across them at eye height.
[InitializeOnLoad]
public static class DestinationShot
{
    const string Key="Dungeon.DestinationShot";
    static IEnumerator<object> job;
    static DestinationShot(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-shotFolder");
        SessionState.SetString("Dungeon.DestinationShot.Folder",at>=0?args[at+1]:"Art/PhaseX/Logs/Shots");
        SessionState.SetInt("Kista.Seed",11);
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Debug.Log("SHOT done");
        EditorApplication.Exit(0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>!(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()),90f))yield return null;
        foreach(var _ in Wait(3))yield return null;
        string folder=SessionState.GetString("Dungeon.DestinationShot.Folder","");
        Directory.CreateDirectory(folder);
        var w=KistaWorld.Live;var plan=w.plan;
        var me=DungeonParty.Local<PlayerAttack>();
        foreach(var r in me.GetComponentsInChildren<Renderer>())r.enabled=false;
        var main=Camera.main;
        var halls=Enumerable.Range(1,plan.rooms.Count-1).OrderByDescending(i=>plan.rooms[i].width*plan.rooms[i].length).Take(6).ToList();
        int n=0;
        foreach(int i in halls)
        {
            var room=plan.rooms[i];var centre=w.Rooms[i].position;
            var along=Quaternion.Euler(0,room.yaw,0)*Vector3.forward;
            var eye=centre-along*(room.length*.42f)+Vector3.up*1.7f;
            var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=eye-Vector3.up*1.6f;cc.enabled=true;
            foreach(var _ in Wait(1.2f))yield return null;
            var go=new GameObject("Shot");var cam=go.AddComponent<Camera>();
            if(main)cam.CopyFrom(main);
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(along+Vector3.down*.08f));cam.fieldOfView=62;
            var fill=new GameObject("Fill").AddComponent<Light>();fill.type=LightType.Point;fill.range=14;fill.intensity=1.6f;fill.color=new Color(1,.78f,.5f);fill.transform.position=eye+along*2+Vector3.up*.6f;
            var rt=new RenderTexture(720,480,24);cam.targetTexture=rt;
            yield return null;
            cam.Render();
            var prev=RenderTexture.active;RenderTexture.active=rt;
            var t=new Texture2D(720,480,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,720,480),0,0);t.Apply();RenderTexture.active=prev;
            File.WriteAllBytes(Path.Combine(folder,$"Candidate{n}.png"),t.EncodeToPNG());
            Debug.Log($"SHOT Candidate{n}: room {i} {room.form} {room.module} {room.width:F0}x{room.length:F0}");
            n++;
            Object.Destroy(go);Object.Destroy(fill.gameObject);rt.Release();
        }
    }
}
