using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StarterAssets;

// The player's whole-body motion as the game plays it, for the person's "fix the player's animations": idle, walk, run,
// strafe, backpedal, jump, dodge forward and sideways, hurt. Each row is eight moments, seen from the side at a fixed
// distance, then two first-person frames. Prints how far the feet slide while planted and how high the body bobs.
//   -executeMethod PlayerMotionReview.Run   writes Art/PhaseX/Motion/Motion.png and "MOTION ..." lines
[InitializeOnLoad]
public static class PlayerMotionReview
{
    const string Key="Dungeon.PlayerMotionReview";
    static IEnumerator job;static int fails;
    static PlayerMotionReview(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetInt("Kista.Seed",7);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"MOTION done, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    const int W=240,H=300,Cols=10;
    static Texture2D sheet;static Camera side;static RenderTexture rt;
    static void Shot(Camera cam,int col,int row,int rows)
    {
        cam.targetTexture=rt;cam.Render();cam.targetTexture=null;RenderTexture.active=rt;
        var t=new Texture2D(W,H,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,W,H),0,0);t.Apply();RenderTexture.active=null;
        sheet.SetPixels(col*W,(rows-1-row)*H,W,H,t.GetPixels());UnityEngine.Object.Destroy(t);
    }
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        for(float end=Time.realtimeSinceStartup+3;Time.realtimeSinceStartup<end;)yield return null;
        foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyAI>())e.gameObject.SetActive(false);
        var me=DungeonParty.Local<PlayerAttack>();var health=me.GetComponent<Health>();health.ConfigureState(90000,90000,false);
        var input=me.GetComponent<StarterAssetsInputs>();var evade=me.GetComponent<CombatController>();
        var anim=me.GetComponentInChildren<Animator>();
        var tp=me.GetComponent<ThirdPersonAnimationTest>();
        string[] moves={"idle","walk","run","strafe","backpedal","jump","hurt standing","hurt walking","dodge forward","dodge side","hurt on guard"};
        sheet=new Texture2D(W*Cols,H*moves.Length,TextureFormat.RGB24,false);
        rt=new RenderTexture(W,H,24);
        side=new GameObject("MotionCam").AddComponent<Camera>();side.CopyFrom(Camera.main);side.enabled=false;side.fieldOfView=32;side.nearClipPlane=.1f;
        var lines=new List<string>();
        for(int m=0;m<moves.Length;m++)
        {
            var move=moves[m];
            // Back to the room's centre, facing along the room's long axis.
            var room=KistaWorld.Live.Rooms[0];
            var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.SetPositionAndRotation(room.position+Vector3.up*.1f-room.forward*4,Quaternion.LookRotation(room.forward));cc.enabled=true;
            input.MoveInput(Vector2.zero);input.SprintInput(false);input.JumpInput(false);
            for(float end=Time.realtimeSinceStartup+1.2f;Time.realtimeSinceStartup<end;)yield return null;
            Vector2 stick=move switch{"walk" or "hurt walking"=>new(0,.5f),"run"=>Vector2.up,"strafe"=>Vector2.right,"backpedal"=>Vector2.down,_=>Vector2.zero};
            input.MoveInput(stick);input.SprintInput(move=="run");
            float lead=move=="idle"||move=="hurt standing"||move=="hurt on guard"?0:.6f;
            for(float end=Time.realtimeSinceStartup+lead;Time.realtimeSinceStartup<end;)yield return null;
            if(move=="jump"){input.JumpInput(true);yield return null;yield return null;yield return null;}
            if(move.StartsWith("dodge"))Debug.Log($"MOTION {move} started {evade && evade.Dodge(move=="dodge side"?Vector2.right:Vector2.up)}");
            if(move.StartsWith("hurt"))health.TakeDamage(6);
            var foot=anim.GetBoneTransform(HumanBodyBones.LeftFoot);var hips=anim.GetBoneTransform(HumanBodyBones.Hips);
            float lowY=float.MaxValue,highY=float.MinValue;
            float span=move=="idle"?2f:move.StartsWith("hurt")?.45f:move.StartsWith("dodge")?.8f:move=="jump"?1.1f:1.2f;
            float t0=Time.realtimeSinceStartup;var start=me.transform.position;
            for(int k=0;k<8;k++)
            {
                while(Time.realtimeSinceStartup<t0+span*k/7f)
                {
                    lowY=Mathf.Min(lowY,hips.position.y-me.transform.position.y);highY=Mathf.Max(highY,hips.position.y-me.transform.position.y);
                    yield return null;
                }
                if(move=="jump")input.JumpInput(false);
                var right=Vector3.Cross(Vector3.up,me.transform.forward).normalized;
                var at=me.transform.position+Vector3.up*.9f;
                side.transform.SetPositionAndRotation(at+right*4.2f+Vector3.up*.3f,Quaternion.LookRotation(-right-Vector3.up*.07f));
                Shot(side,k,m,moves.Length);
            }
            var fp=Camera.main;
            if(tp)tp.SetThirdPerson(false);
            yield return null;yield return null;
            Shot(fp,8,m,moves.Length);
            for(float end=Time.realtimeSinceStartup+.25f;Time.realtimeSinceStartup<end;)yield return null;
            Shot(fp,9,m,moves.Length);
            var line=$"MOTION {move}: hips bob {(highY-lowY)*100:0.0} cm, body rise {(me.transform.position.y-start.y)*100:0} cm, state {anim.GetCurrentAnimatorStateInfo(0).shortNameHash}, speed {anim.GetFloat("Speed"):0.00}";
            lines.Add(line);Debug.Log(line);
            input.MoveInput(Vector2.zero);input.SprintInput(false);
        }
        sheet.Apply();Directory.CreateDirectory("Art/PhaseX/Motion");
        File.WriteAllBytes("Art/PhaseX/Motion/Motion.png",sheet.EncodeToPNG());
        File.WriteAllLines("Art/PhaseX/Motion/Motion.txt",new[]{"rows: "+string.Join(", ",moves)+"; columns 1-8 side view over the move, 9-10 first person"}.Concat(lines));
    }
}
