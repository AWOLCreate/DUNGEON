using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// A player build always carries sound. Silent test copies switch Unity's audio off in their own ProjectSettings
// (sp.ps1: m_DisableAudio 1), and a player built there inherited it: no audio device at all, so no setting or volume in
// the game could bring sound back. Before every build the switch is turned back on; quiet test launches of a build
// pass -mute instead (QuietLaunch), which silences the player without taking its audio away.
public class AudioOnBuild : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;
    public void OnPreprocessBuild(BuildReport report)
    {
        if (EnsureAudioOn())
            Debug.LogWarning("AudioOnBuild: Unity's audio was switched off in this project's settings (a silent test copy); switched it on for this build so the game has sound. Quiet runs of the build use -mute.");
    }
    const string AudioManagerPath = "ProjectSettings/AudioManager.asset";
    public static bool AudioDisabled()
    {
        var p = Property(out _);
        return p != null && p.boolValue;
    }
    // Returns true when it had to switch audio back on.
    public static bool EnsureAudioOn()
    {
        var p = Property(out var so);
        if (p == null || !p.boolValue) return false;
        p.boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return true;
    }
    static SerializedProperty Property(out SerializedObject so)
    {
        so = null;
        var all = AssetDatabase.LoadAllAssetsAtPath(AudioManagerPath);
        if (all == null || all.Length == 0 || !all[0]) return null;
        so = new SerializedObject(all[0]);
        return so.FindProperty("m_DisableAudio");
    }
}
