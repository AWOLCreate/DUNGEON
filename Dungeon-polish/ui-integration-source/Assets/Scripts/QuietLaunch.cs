using UnityEngine;

// Test launches of the built game pass "-mute": every sound is silenced for the whole run (the person works beside test runs).
// Window placement uses Unity's own player switches: -monitor N -screen-fullscreen 0 -screen-width W -screen-height H.
public static class QuietLaunch
{
    public static bool Muted { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-mute") Muted = true;
        if (Muted) { AudioListener.volume = 0f; Debug.Log("QuietLaunch: -mute, AudioListener.volume " + AudioListener.volume); }
    }

    // AudioListener.volume is global; anything that later writes it should go through here so a muted run stays muted.
    public static void SetVolume(float v) => AudioListener.volume = Muted ? 0f : v;
}
