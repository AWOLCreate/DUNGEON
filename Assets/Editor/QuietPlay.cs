using UnityEditor;
using UnityEngine;

// Editor side of QuietLaunch for trials run with "-mute" (sp.ps1 -AudioMuted): the copy keeps its audio device on so mixer
// and cue checks can run, and this holds the output silent. From editor load the editor's master mute is on; in play mode
// AudioListener.volume is pinned to 0 every editor tick (QuietLaunch's BeforeSceneLoad hook sets it too), and the first
// tick of each play session logs "QUIET AudioListener.volume == 0" so every such run proves it was silent.
//
// The editor's master mute (the Game view's "Mute Audio" button) is not per project: Unity stores it once per user
// (EditorPrefs AudioMasterMute) and every editor of every copy reads it at start. Muted trials used to leave it on, so the
// person's own editor on the main project opened with every sound silenced. Now a muted trial puts it back when it quits,
// and an ordinary editor (no -mute, not batch mode) clears a mute left on, once per editor session.
[InitializeOnLoad]
public static class QuietPlay
{
    public static readonly bool Muted=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-mute")>=0;
    const string Checked="Dungeon.QuietPlay.UnmuteChecked";
    static bool told;
    static QuietPlay()
    {
        if(!Muted){ClearLeftoverMute();return;}
        EditorUtility.audioMasterMute=true;
        AudioListener.volume=0;
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode){told=false;Hold();}};
        EditorApplication.update+=Hold;
        EditorApplication.quitting+=Release;
    }
    // A muted trial gives the shared setting back as it found it for everyone else: unmuted.
    public static void Release()=>EditorUtility.audioMasterMute=false;
    // The person's editor: once per session (a script reload or entering play mode does not repeat it, so muting by hand
    // with the Game view button still holds for the rest of the session).
    static void ClearLeftoverMute()
    {
        if(Application.isBatchMode || SessionState.GetBool(Checked,false))return;
        SessionState.SetBool(Checked,true);
        if(UnmuteLeftover())
            Debug.Log("QuietPlay: the editor's master mute was on (left by a muted test run; Unity shares it between projects). Turned it off so the game has sound. The Game view's Mute Audio button still mutes for this session.");
    }
    public static bool UnmuteLeftover()
    {
        if(!EditorUtility.audioMasterMute)return false;
        EditorUtility.audioMasterMute=false;
        return true;
    }
    static void Hold()
    {
        if(!Muted)return;
        if(!EditorUtility.audioMasterMute)EditorUtility.audioMasterMute=true;
        if(!EditorApplication.isPlaying)return;
        AudioListener.volume=0;
        if(told)return;
        told=true;
        Debug.Log($"QUIET AudioListener.volume == {AudioListener.volume} (QuietLaunch.Muted {QuietLaunch.Muted}, editor master mute {EditorUtility.audioMasterMute}, audio device {(AudioSettings.GetConfiguration().sampleRate>0?"on":"off")})");
    }
}
