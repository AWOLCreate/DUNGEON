using System.IO;
using UnityEditor;
using UnityEngine;

// Trials for the "game is hard muted" fix (run in a test copy through Art\Super\sp.ps1, never the main project):
//   -executeMethod AudioUnmuteCheck.Run     prints "UNMUTE results N checks, M failures"
//   -executeMethod AudioUnmuteCheck.Build   builds the title scene into <copy>/Temp/AudioBuild with the copy's audio switched
//                                            off, then reports whether the build guard switched it back on.
public static class AudioUnmuteCheck
{
    static int count, errors;
    static void Check(bool ok, string what){count++;if(!ok)errors++;Debug.Log((ok?"UNMUTE ok   ":"UNMUTE FAIL ")+what);}
    public static void Run()
    {
        count=errors=0;
        // With Unity audio off (sp.ps1 leaves the copy so), the limiter no longer logs "Audio system is disabled".
        Check(AudioOnBuild.AudioDisabled(),"this run has Unity audio switched off, as a silent test copy does");
        int warned=0;
        Application.LogCallback watch=(m,s,t)=>{if(m.Contains("Audio system is disabled"))warned++;};
        Application.logMessageReceived+=watch;
        var go=new GameObject("limiter probe",typeof(AudioListener));
        var lim=go.AddComponent<MasterLimiter>();
        typeof(MasterLimiter).GetMethod("OnEnable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(lim,null);
        Application.logMessageReceived-=watch;
        Object.DestroyImmediate(go);
        Check(warned==0,$"the master limiter starts without an 'Audio system is disabled' warning ({warned})");
        // The editor master mute a muted trial leaves behind is cleared by an ordinary editor.
        EditorUtility.audioMasterMute=true;
        Check(QuietPlay.UnmuteLeftover() && !EditorUtility.audioMasterMute,"a leftover editor master mute is cleared");
        Check(!QuietPlay.UnmuteLeftover(),"nothing to clear when the editor is not muted");
        EditorUtility.audioMasterMute=true;QuietPlay.Release();
        Check(!EditorUtility.audioMasterMute,"a muted trial gives the mute back on quit");
        // The project switch a silent copy sets is turned back on before a build.
        SetDisabled(true);
        Check(AudioOnBuild.AudioDisabled(),"the copy starts with audio switched off (as sp.ps1 leaves it)");
        Check(AudioOnBuild.EnsureAudioOn() && !AudioOnBuild.AudioDisabled(),"the build guard switches audio back on");
        Check(!AudioOnBuild.EnsureAudioOn(),"the guard does nothing when audio is already on");
        Check(File.ReadAllText("ProjectSettings/AudioManager.asset").Contains("m_DisableAudio: 0"),"the saved settings file says audio on");
        Debug.Log($"UNMUTE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    public static void Build()
    {
        count=errors=0;
        SetDisabled(true);
        Check(AudioOnBuild.AudioDisabled(),"audio switched off before the build");
        var path=Path.GetFullPath("Temp/AudioBuild/Dungeon.exe");
        var report=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/TitleScene.unity"},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
        Check(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"title-scene build "+report.summary.result+" at "+path);
        Check(!AudioOnBuild.AudioDisabled(),"the build ran with audio switched on");
        Debug.Log($"UNMUTE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static void SetDisabled(bool off)
    {
        var so=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
        so.FindProperty("m_DisableAudio").boolValue=off;so.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
    }
}
