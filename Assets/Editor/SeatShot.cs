using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The seated pose at the campfire, as the sitter and as a friend sees it.
//   -executeMethod SeatShot.Run -shotFolder <folder>
[InitializeOnLoad]
public static class SeatShot
{
    const string Key="Dungeon.SeatShot";
    static IEnumerator<object> job;
    static SeatShot(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Debug.Log("SEATSHOT done");EditorApplication.Exit(0);
    }
    static string folder;
    static void Picture(string name,Camera cam)
    {
        var rt=new RenderTexture(1920,1080,24);var was=cam.targetTexture;cam.targetTexture=rt;for(int k=0;k<3;k++)cam.Render();
        RenderTexture.active=rt;var t=new Texture2D(1920,1080,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1080),0,0);t.Apply();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),t.EncodeToPNG());
        RenderTexture.active=null;cam.targetTexture=was;Object.Destroy(rt);Object.Destroy(t);
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>() && CampHub.Current,90f))yield return null;
        foreach(var _ in TrialWait.Seconds(2f))yield return null;
        var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-shotFolder");folder=i<0?"Shots":a[i+1];Directory.CreateDirectory(folder);
        var me=DungeonParty.Local<PlayerAttack>();
        var seat=CampHub.Current.Seats[1];
        var s=CampfireSeat.For(me);
        Debug.Log("SEATSHOT sat "+s.Sit(seat));
        SeatView.Ensure(s,me.playerCamera);
        foreach(var _ in TrialWait.Seconds(1f))yield return null;
        var cam=new GameObject("Friend").AddComponent<Camera>();cam.CopyFrom(me.playerCamera);cam.enabled=false;cam.nearClipPlane=.05f;
        var f=me.transform;
        void Look(string name,Vector3 at,Vector3 to,float fov=60){cam.fieldOfView=fov;cam.transform.position=f.TransformPoint(at);cam.transform.LookAt(f.TransformPoint(to));Picture(name,cam);}
        Picture("first",me.playerCamera);
        var fire=HubStop.Of(StopKind.Fire).Centre;
        foreach(var (n,lift,shift) in new[]{("fireA",CampfireSeat.ViewLift,CampfireSeat.ViewShift),("fireB",46f,new Vector3(0,-.13f,.25f)),("fireC",46f,new Vector3(0,-.16f,.27f)),("fireD",38f,new Vector3(0,-.15f,.27f))})
        {
            // As it is when the fire is clicked: the eyes on it.
            void Down()=>me.playerCamera.transform.rotation=Quaternion.LookRotation(fire-me.playerCamera.transform.position);
            var (l0,s0)=(CampfireSeat.ViewLift,CampfireSeat.ViewShift);
            CampfireSeat.ViewLift=lift;CampfireSeat.ViewShift=shift;yield return null;yield return null;Down();Picture(n,me.playerCamera);
            (CampfireSeat.ViewLift,CampfireSeat.ViewShift)=(l0,s0);
        }
        yield return null;yield return null;
        Look("friend",new Vector3(1.1f,1.25f,1.7f),new Vector3(0,.75f,.1f),48);
        Look("side",new Vector3(2.1f,.9f,.2f),new Vector3(0,.7f,.15f),45);
        Look("hands",new Vector3(.1f,1.35f,.75f),new Vector3(0,.72f,.25f),42);
        Look("over",new Vector3(.35f,1.6f,-.35f),new Vector3(0,.7f,.3f),50);
        yield return null;yield return null;Look("quill2",new Vector3(.1f,1.35f,.75f),new Vector3(0,.72f,.25f),42);
        Look("under",new Vector3(.75f,.75f,.75f),new Vector3(.05f,.72f,.3f),32);Look("quillside",new Vector3(-.5f,1.1f,.6f),new Vector3(.05f,.72f,.3f),32);
        Debug.Log($"SEATSHOT player {f.position} eye {me.playerCamera.transform.position} fwd {me.playerCamera.transform.forward}");
        s.Stand();yield return null;yield return null;
        Debug.Log($"SEATSHOT stood {f.position}");
    }
}
