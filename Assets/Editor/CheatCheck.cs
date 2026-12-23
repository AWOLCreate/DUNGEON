using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The test build's cheats, tried in Play Mode by the same run the build can make of itself (CheatRun.cs).
//   batch: -executeMethod CheatCheck.Run       "CHEAT results N checks, M failures"
[InitializeOnLoad]
public static class CheatCheck
{
    const string Key="Cheats.Tried";
    static CheatRun run;static float since;
    static CheatCheck(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetBool(Key,true);
        EditorSceneManager.OpenScene("Assets/Scenes/TitleScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(!run && since==0){since=Time.realtimeSinceStartup;Cheats.On=true;CheatMenu.Raise();run=CheatRun.Begin("Logs/Cheats");return;}
        bool late=Time.realtimeSinceStartup-since>1500;
        if(run && !run.Done && !late)return;
        if(late)Debug.Log("CHEAT FAIL the run did not end");
        SessionState.SetBool(Key,false);Cheats.On=false;SaveVault.FolderOverride=null;
        EditorApplication.Exit(run && run.Done && run.Fails==0?0:1);
    }
}
