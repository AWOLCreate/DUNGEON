using UnityEngine;

// The staged timeline of a finishing strike (the person's Sekiro brief, 2026-12-21): one clock from the click, in
// seconds for a standard enemy, scaled by the variant's pace. The pose is not played at a constant speed: each stage
// has its own share of the strike's pose and its own easing, fast -> deliberate -> explosive -> heavy -> fluid.
//   0-100 ms     engage      target alignment and forward step        immediate
//   100-250      grab        the free hand takes hold                  dominance
//   250-400      anticipate  the weapon is drawn back                  tension
//   400-500      strike      the decisive blow                         power
//   500-580      stop        localized hit-stop (executor and target)  weight
//   580-800      follow      follow-through against resistance         physical resistance
//   800-1100     withdraw    pull free, push the body away             release
//   1100-1300    recover     back to the combat stance                 readiness
// The blow itself lands at the end of the strike stage (500 ms). Only the executing player's pose and the target are
// held in the stop: nothing global is slowed, so co-op play and other fights carry on.
public enum ExecutionStage { None, Engage, Grab, Anticipate, Strike, Stop, Follow, Withdraw, Recover, Done }

public static class ExecutionSequence
{
    // Stage ends, seconds at pace 1. Editable through ExecutionRules.sequence (a uniform scale).
    public const float Engage=.10f, Grab=.25f, Anticipate=.40f, Strike=.50f, Stop=.58f, Follow=.80f, Withdraw=1.10f, Total=1.30f;
    static readonly float[] ends={Engage,Grab,Anticipate,Strike,Stop,Follow,Withdraw,Total};
    public static float Length(float pace)=>Total*Mathf.Max(.5f,pace)*Mathf.Max(.5f,ExecutionRules.Live.sequence);
    // Seconds at which the blow lands.
    public static float ImpactTime(float pace)=>Strike/Total*Length(pace);
    public static ExecutionStage StageAt(float t,float pace)
    {
        float k=t/Mathf.Max(.01f,Length(pace)/Total);
        for(int i=0;i<ends.Length;i++)if(k<ends[i])return (ExecutionStage)(i+1);
        return ExecutionStage.Done;
    }
    // 0..1 through the stage the clock is in.
    public static float Within(float t,float pace)
    {
        float k=t/Mathf.Max(.01f,Length(pace)/Total);
        float from=0;
        foreach(var e in ends){if(k<e)return Mathf.Clamp01((k-from)/(e-from));from=e;}
        return 1;
    }
    static float Smooth(float x)=>x*x*(3-2*x);
    static float In(float x)=>x*x*x;              // explosive: slow start, everything at the end
    static float Out(float x)=>1-(1-x)*(1-x);     // heavy: carried by the blow's momentum, slowing against resistance
    // The strike's pose progress at clock t: impact is the pose's own contact frame (AttackDefinition.active.x).
    public static float Pose(float t,float pace,float impact)
    {
        float I=Mathf.Clamp(impact,.15f,.85f),R=1-I;
        float k=t/Mathf.Max(.01f,Length(pace)/Total);
        if(k<=0)return 0;
        if(k<Engage)return Mathf.Lerp(0,.22f*I,Out(k/Engage));                                       // a quick step
        if(k<Grab)return Mathf.Lerp(.22f*I,.45f*I,Smooth((k-Engage)/(Grab-Engage)));                 // the hand takes hold
        if(k<Anticipate)return Mathf.Lerp(.45f*I,.8f*I,Smooth((k-Grab)/(Anticipate-Grab)));          // drawn back, held
        if(k<Strike)return Mathf.Lerp(.8f*I,I,In((k-Anticipate)/(Strike-Anticipate)));                // explosive
        if(k<Stop)return I;                                                                            // the stop
        if(k<Follow)return Mathf.Lerp(I,I+.3f*R,Out((k-Stop)/(Follow-Stop)));                         // resisted
        if(k<Withdraw)return Mathf.Lerp(I+.3f*R,I+.78f*R,Smooth((k-Follow)/(Withdraw-Follow)));       // pulled free
        if(k<Total)return Mathf.Lerp(I+.78f*R,1,Out((k-Withdraw)/(Total-Withdraw)));                  // fluid return
        return 1;
    }

    // --- The impact's breath: everything but the fight sinks for a moment, then comes straight back. Enemy attack
    // cues (the Attacks and Voices buses) are left alone. Never over a scripted hush (the Sovereign's hall).
    static float duckUntil,duckSet;
    static bool ducking;
    public static void Duck(float seconds)
    {
        if(seconds<=0 || AudioCuePlayer.Hush>0 && !ducking)return;
        ducking=true;duckUntil=Time.time+Mathf.Max(.05f,seconds);
        AudioCuePlayer.Quiet(duckSet=.6f);
    }
    public static void TickDuck()
    {
        if(!ducking)return;
        // Someone else (a scripted hush) took the faders over: leave them to it.
        if(!Mathf.Approximately(AudioCuePlayer.Hush,duckSet)){ducking=false;return;}
        float left=duckUntil-Time.time;
        if(left>0)return;
        // Restored over a tenth of a second rather than all at once.
        float back=Mathf.Clamp01(-left/.1f);
        AudioCuePlayer.Quiet(duckSet=.6f*(1-back));
        if(back>=1){ducking=false;AudioCuePlayer.Quiet(duckSet=0);}
    }
    public static bool Ducking=>ducking;
    // A cue only when the bank has it, so a missing take never logs or plays a stand-in.
    public static AudioSource Cue(string key,Vector3 at,Bus bus,float gain,int priority=40,float pitch=1)
    {
        if(string.IsNullOrEmpty(key) || !AudioCuePlayer.Has(key))return null;
        var s=AudioCuePlayer.Play(key,at,bus,gain,false,priority);
        if(s && pitch!=1)s.pitch*=pitch;
        return s;
    }
}
