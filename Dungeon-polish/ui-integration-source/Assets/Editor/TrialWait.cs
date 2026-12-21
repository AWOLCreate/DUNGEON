using System;
using System.Collections.Generic;
using UnityEngine;

// Shared waits for editor trials (dungeon-qa, section 51; see Art/QA/FRAME_WAITS.md).
// Batch mode does not cap the frame rate, so a wait counted in frames lasts a different time on every copy and machine:
// a 60-frame wait for a 0.3 s swing passes at 60 fps and fails at 600 fps. Wait on time instead:
//   Seconds / Until        game time (Time.time, or Time.unscaledTime with scaled:false). Use these for anything the game
//                          measures in seconds: wind-ups, flinches, cooldowns, beats, bouts, timers. Deterministic under
//                          Time.captureFramerate (game time then advances 1/rate per frame whatever the machine does).
//   RealUntil              wall-clock time. Use it only for work that takes real time: scene loads, world generation,
//                          asset imports. Never for game behaviour (under captureFramerate game time and real time differ).
//   Frames                 a frame count, for frame semantics only: let Awake/Start run, let physics sync after a
//                          teleport (1-5 frames), or sample N frames on purpose.
// Every time wait also stops after a real-time guard, so a paused game (timeScale 0) cannot hang a trial forever.
// Use: foreach(var _ in TrialWait.Until(()=>dummy.Hits>0,2f))yield return null;  then test the condition again.
public static class TrialWait
{
    // Real seconds a game-time wait may take at most, beyond its own length (a slow first frame, a hitch, timeScale 0).
    public const float Guard=60f;

    public static float Now(bool scaled=true)=>scaled?Time.time:Time.unscaledTime;

    public static IEnumerable<object> Seconds(float seconds,bool scaled=true)
    {
        float end=Now(scaled)+seconds,stop=Time.realtimeSinceStartup+Guard+seconds*10f;
        while(Now(scaled)<end && Time.realtimeSinceStartup<stop)yield return null;
    }

    public static IEnumerable<object> Until(Func<bool> done,float seconds,bool scaled=true)
    {
        float end=Now(scaled)+seconds,stop=Time.realtimeSinceStartup+Guard+seconds*10f;
        while(!done() && Now(scaled)<end && Time.realtimeSinceStartup<stop)yield return null;
    }

    public static IEnumerable<object> RealUntil(Func<bool> done,float seconds)
    {
        float stop=Time.realtimeSinceStartup+seconds;
        while(!done() && Time.realtimeSinceStartup<stop)yield return null;
    }

    // For step machines driven from EditorApplication.update (no coroutine): true once `seconds` of wall clock have passed
    // since the first call with this key. Use it for "no world or player" give-ups instead of counting frames:
    //   if(!KistaWorld.Live){if(TrialWait.Overdue("MyCheck.load",90f)){Ok(false,"no world");Finish();}return;}
    static readonly Dictionary<string,float> started=new();
    public static bool Overdue(string key,float seconds)
    {
        float now=Time.realtimeSinceStartup;
        if(!started.TryGetValue(key,out var since))started[key]=since=now;
        return now-since>seconds;
    }

    public static IEnumerable<object> Frames(int frames)
    {
        for(int i=0;i<frames;i++)yield return null;
    }

    // Samples once a frame for `seconds` of game time (instead of "for N frames"), calling sample each frame.
    public static IEnumerable<object> Sample(float seconds,Action sample,Func<bool> whileTrue=null,bool scaled=true)
    {
        float end=Now(scaled)+seconds,stop=Time.realtimeSinceStartup+Guard+seconds*10f;
        while(Now(scaled)<end && Time.realtimeSinceStartup<stop && (whileTrue==null || whileTrue()))
        {
            sample?.Invoke();
            yield return null;
        }
    }
}
