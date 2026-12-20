using UnityEditor;
using UnityEngine;

// Editor side of QuietLaunch for trials run with "-mute" (sp.ps1 -AudioMuted): the copy keeps its audio device on so mixer
// and cue checks can run, and this holds the output silent. From editor load the editor's master mute is on; in play mode
// AudioListener.volume is pinned to 0 every editor tick (QuietLaunch's BeforeSceneLoad hook sets it too), and the first
// tick of each play session logs "QUIET AudioListener.volume == 0" so every such run proves it was silent.
[InitializeOnLoad]
public static class QuietPlay
{
    public static readonly bool Muted=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-mute")>=0;
    static bool told;
    static QuietPlay()
    {
        if(!Muted)return;
        EditorUtility.audioMasterMute=true;
        AudioListener.volume=0;
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode){told=false;Hold();}};
        EditorApplication.update+=Hold;
    }
    static void Hold()
    {
        if(!Muted)return;
        EditorUtility.audioMasterMute=true;
        if(!EditorApplication.isPlaying)return;
        AudioListener.volume=0;
        if(told)return;
        told=true;
        Debug.Log($"QUIET AudioListener.volume == {AudioListener.volume} (QuietLaunch.Muted {QuietLaunch.Muted}, editor master mute {EditorUtility.audioMasterMute}, audio device {(AudioSettings.GetConfiguration().sampleRate>0?"on":"off")})");
    }
}
