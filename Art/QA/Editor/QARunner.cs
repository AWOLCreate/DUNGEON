using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// QA agent harness. Independent of the PhaseIIITest harness so that changes to it cannot break QA runs.
// Lives in Art/QA/Editor; copied only into .QAMirror.
[InitializeOnLoad]
public static partial class QARunner
{
    const string Key="QA.mode";
    static IEnumerator job;
    static int frame=-1,count,failures;
    static QARunner(){EditorApplication.update+=Tick;}

    public static string Evidence
    {
        get
        {
            // <root>/.QAMirror/Assets -> <root>/Art/QA/Evidence
            var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","Art","QA","Evidence"));
            Directory.CreateDirectory(dir);
            return dir;
        }
    }
    public static int Env(string name,int fallback)=>int.TryParse(Environment.GetEnvironmentVariable(name),out var v)?v:fallback;

    static void Begin(string mode,string scene)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("QA suites are batch only");
        EditorSceneManager.OpenScene(scene);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    public static void Pass(string what){count++;Debug.Log("QA PASS "+what);}
    public static void Fail(string what){count++;failures++;Debug.Log("QA FAIL "+what);}
    public static void Check(bool ok,string what){if(ok)Pass(what);else Fail(what);}
    public static void Info(string what)=>Debug.Log("QA INFO "+what);
    public static void Finish()
    {
        Debug.Log($"QA RESULT {count} checks, {failures} failures");
        EditorApplication.Exit(failures>0?1:0);
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.6f)return;
        try
        {
            job??=mode switch
            {
                "walk"=>QAGeneration.WalkRun(),
                "economy"=>QAEconomy.Run(),
                "overnight"=>QAOvernight.Run(),
                "firstperson"=>QAFirstPerson.Run(),
                _=>throw new InvalidOperationException("Unknown QA mode "+mode)
            };
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);Fail("suite threw "+e.GetType().Name+": "+e.Message);}
        SessionState.SetString(Key,"");
        Finish();
    }
    public static void Walk()=>Begin("walk","Assets/Scenes/DungeonScene.unity");
    public static void Overnight()=>Begin("overnight","Assets/Scenes/DungeonScene.unity");
    public static void Economy()=>Begin("economy","Assets/CharacterValidation/CombatLab.unity");
    public static void FirstPerson()=>Begin("firstperson","Assets/Scenes/DungeonScene.unity");
}
