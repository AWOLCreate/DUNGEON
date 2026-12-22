using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The guide marker from the player's eye: over the fire, over the table, at the screen's edge, behind a wall, with a key cap.
//   -executeMethod GuideShot.Run -shotFolder <folder>
[InitializeOnLoad]
public static class GuideShot
{
    const string Key="Dungeon.GuideShot",Store="Dungeon.GuideShot.Skills";
    static IEnumerator<object> job;static string was,guild,folder;static int guidance;
    static GuideShot(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){guild=GuildStanding.StorageKey;GuildStanding.StorageKey=Key+".Guild";GuildStanding.ResetStanding();was=CharacterSkills.StorageKey;CharacterSkills.UseStore(Store);CharacterSkills.ResetCharacter();StartingArmory.Forget();FirstSteps.Reset();StartingArmory.Enabled=true;guidance=(int)GameSettings.Guidance;GameSettings.Guidance=GameSettings.Guide.Markers;}
        try{job??=Play();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);}
        CharacterSkills.ResetCharacter();StartingArmory.Forget();FirstSteps.Reset();CharacterSkills.UseStore(was);GuildStanding.ResetStanding();GuildStanding.StorageKey=guild;GameSettings.Guidance=(GameSettings.Guide)guidance;
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Debug.Log("GUIDESHOT done");EditorApplication.Exit(0);
    }
    static void Picture(string name)
    {
        var cam=DungeonParty.Local<PlayerAttack>().playerCamera;
        var rt=new RenderTexture(1920,1080,24);var old=cam.targetTexture;cam.targetTexture=rt;for(int k=0;k<3;k++)cam.Render();cam.targetTexture=old;
        UiGuild.Begin(rt);GuideMarker.Live.Paint(1920,1080);UiGuild.End();
        RenderTexture.active=rt;var t=new Texture2D(1920,1080,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1080),0,0);t.Apply();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),t.EncodeToPNG());
        RenderTexture.active=null;Object.Destroy(rt);Object.Destroy(t);
        var g=GuideMarker.Live;Debug.Log($"GUIDESHOT {name}: {g.Glyph} strength {g.Strength:0.00} edge {g.OnEdge} {g.Pixels:0} px");
    }
    static void Stand(Vector3 at,Vector3 look,float turn=0)
    {
        var me=DungeonParty.Local<PlayerAttack>();var c=me.GetComponent<CharacterController>();
        c.enabled=false;me.transform.position=at;c.enabled=true;
        var to=look-at;to.y=0;me.transform.rotation=Quaternion.LookRotation(to)*Quaternion.Euler(0,turn,0);Physics.SyncTransforms();
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>() && HubStop.Of(StopKind.Table),90f))yield return null;
        foreach(var _ in TrialWait.Seconds(2f))yield return null;
        var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-shotFolder");folder=i<0?"Shots":a[i+1];Directory.CreateDirectory(folder);
        var me=DungeonParty.Local<PlayerAttack>();var start=me.transform.position;
        var fire=HubStop.Of(StopKind.Fire).Centre;var table=HubStop.Of(StopKind.Table).Centre;
        Stand(start,fire);foreach(var _ in TrialWait.Seconds(1f))yield return null;Picture("guide-fire");
        var bag=me.GetComponent<Inventory>();CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out _);StartingArmory.Claim(StartingArmory.Suggest(StartingPreset.Knight),bag,out _);
        Stand(start,table);foreach(var _ in TrialWait.Seconds(1f))yield return null;Picture("guide-table");
        Stand(start,table,75);foreach(var _ in TrialWait.Seconds(.7f))yield return null;Picture("guide-edge");
        var wagon=HubStop.Of(StopKind.Caravan).transform.position;var away=(wagon-table);away.y=0;
        Stand(new Vector3(wagon.x,start.y,wagon.z)+away.normalized*4,table);foreach(var _ in TrialWait.Seconds(1f))yield return null;Picture("guide-behind");
    }
}
