using UnityEngine;
using UnityEngine.Audio;

// Section 28: the local injured player's heartbeat. One clip is one heartbeat (a lub-dub double pulse); beats are scheduled
// on the DSP clock (AudioSource.PlayScheduled) alternately on two 2D voices, and each clip is shorter than the shortest beat
// interval, so no two beats overlap and there is never a loop to double up. R28.22: a late frame starts the next interval
// from the real start, a DSP guard never starts a beat before the other voice has ended on the audio clock, and a pause
// freezes a sounding beat and cancels a scheduled one (which would otherwise fire on resume over the next beat). The beat clock itself runs on unscaled
// time, so the state is the same with audio disabled (the trials read it).
//   BPM: 80 at 31-40% health, 95 at 21-30%, 115 at 11-20%, 130 at 1-10% (InjuryTuning); silent above 40% (fades out).
//   Local only: follows DungeonParty.Local's Health, nobody else's. Stops at once on death; pauses with the game
//   (Time.timeScale 0 or AudioListener.pause) and resumes without a burst; eases BPM and volume when health changes.
//   Volume: GameSettings.HeartbeatVolume, through the mixer's SFX bus (so Master applies). No ducking of anything else.
// Clips: Resources/Injury/Heartbeat_N and Heartbeat_Slow_N (MOSS-SoundEffect takes, section 28), with the synthesized
// originals kept as Synth/HeartSynth_N (HeartbeatForge.cs); InjuryTuning.heartSource picks. Provenance: Art/Sound/LICENSES.md.
public sealed class Heartbeat : MonoBehaviour
{
    public enum Mode { Silent, Beating, Fading, Paused, Stopped }
    readonly AudioSource[] voices=new AudioSource[2];
    AudioClip[] clips,slow,synth;
    // What the last beat played: "recorded", "recorded-slow" or "synthesized", and its clip.
    public string Source {get;private set;}="";
    public AudioClip LastClip {get;private set;}
    public int SlowCount=>slow?.Length??0;
    public int SynthCount=>synth?.Length??0;
    int voice,pick;
    Health watched;
    double nextBeat=-1;          // unscaled time of the next beat
    float gain;                  // current volume 0..1 before the settings volume
    public Mode State {get;private set;}=Mode.Silent;
    public float Bpm {get;private set;}
    public float TargetBpm {get;private set;}
    public float Gain=>gain;
    public float Volume {get;private set;}
    public int Beats {get;private set;}
    public float LastBeat {get;private set;}=-10;   // unscaled time
    public float Interval {get;private set;}
    public float ClipSeconds=>clips!=null && clips.Length>0 && clips[0]?clips[0].length:0;
    public int ClipCount=>clips?.Length??0;
    public int Voices=>voices.Length;
    // R28.22. Overlaps: beats whose start fell inside another beat's clip, on the scheduler's own timeline (unscaled time,
    // pause-aware), which exists with audio disabled too. HeardOverlaps: frames in which both voices were actually sounding
    // at once (only measurable with a live audio device; Sounding counts the frames a voice was heard at all).
    public int Overlaps {get;private set;}
    public int HeardOverlaps {get;private set;}
    public int Sounding {get;private set;}
    public int Pushed {get;private set;}        // beats the DSP guard moved later to clear the previous clip
    public int Cancelled {get;private set;}     // beats scheduled but not yet started when the game paused (dropped)
    public bool AudioLive=>AudioSettings.dspTime>0;
    // Per voice: unscaled start and end of its clip, the DSP end, and the remainder frozen by a pause.
    readonly double[] uStart={-1,-1},uEnd={-1,-1},dEnd={-1,-1};
    readonly float[] remain=new float[2];
    // A beat is scheduled but has not started yet (the trial pauses exactly then).
    public bool Pending=>uStart[0]>Time.unscaledTimeAsDouble || uStart[1]>Time.unscaledTimeAsDouble;
    // A beat is sounding now on the scheduler's timeline.
    public bool MidBeat{get{double n=Time.unscaledTimeAsDouble;for(int i=0;i<2;i++)if(uStart[i]>=0 && uStart[i]<=n && uEnd[i]>n)return true;return false;}}
    const double Gap=.01;
    // Test override for the watched body (null: the local player).
    public static Health Override;

    void Awake()
    {
        var all=Resources.LoadAll<AudioClip>("Injury");
        // Recorded takes (MOSS-SoundEffect, section 28): Heartbeat_N (short, every bracket) and Heartbeat_Slow_N (a longer natural
        // tail for the slow brackets). The synthesized originals (HeartbeatForge) are kept as HeartSynth_N, used when the
        // tuning asks for them or no recording is present.
        AudioClip[] Set(string pattern){var s=System.Array.FindAll(all,c=>System.Text.RegularExpressions.Regex.IsMatch(c.name,pattern));System.Array.Sort(s,(a,b)=>string.CompareOrdinal(a.name,b.name));return s;}
        clips=Set("^Heartbeat_[0-9]+$");slow=Set("^Heartbeat_Slow_[0-9]+$");synth=Set("^HeartSynth_[0-9]+$");
        AudioMixerGroup route=null;
        var mixer=Resources.Load<AudioMixer>("Resonance/Dungeon");
        if(mixer){var g=mixer.FindMatchingGroups("SFX");if(g.Length>0)route=g[0];}
        for(int i=0;i<voices.Length;i++)
        {
            var s=gameObject.AddComponent<AudioSource>();
            s.playOnAwake=false;s.loop=false;s.spatialBlend=0;s.priority=40;s.dopplerLevel=0;s.outputAudioMixerGroup=route;
            voices[i]=s;
        }
    }
    void StopAll(){foreach(var v in voices)if(v){v.Stop();}nextBeat=-1;for(int i=0;i<2;i++){uStart[i]=uEnd[i]=dEnd[i]=-1;remain[i]=0;}}
    public void Watch(Health h)
    {
        if(h==watched)return;
        if(watched)watched.Died-=Died;
        watched=h;gain=0;Bpm=0;StopAll();State=Mode.Silent;
        if(watched)watched.Died+=Died;
    }
    void Died(){gain=0;StopAll();State=Mode.Stopped;}
    void OnDisable(){StopAll();}
    void Update()
    {
        var local=Override?Override:DungeonParty.Local<PlayerAttack>()?.GetComponent<Health>();
        Watch(local);
        if(!watched){State=Mode.Silent;return;}
        if(watched.IsDead){if(State!=Mode.Stopped)Died();return;}
        bool paused=Time.timeScale<=0 || AudioListener.pause;
        if(paused)
        {
            if(State!=Mode.Paused)Pause();
            return;
        }
        if(State==Mode.Paused)Resume();
        Listen();
        if(State==Mode.Stopped)State=Mode.Silent;   // revived
        Advance(Time.unscaledDeltaTime);
    }
    // R28.22 pause: a beat already sounding is frozen where it is (its remainder plays out on resume); a beat scheduled but not
    // yet started is cancelled, because a scheduled source keeps its DSP start time through a pause and would otherwise fire
    // the instant the game resumes, on top of the next beat.
    // Review only (the trials' reproduction of R28.22): the old pause, which paused every voice and resumed them all, with a
    // fresh beat 0.15 s after the resume.
    public static bool LegacyPause;
    void Pause()
    {
        double n=Time.unscaledTimeAsDouble;
        if(LegacyPause){foreach(var v in voices)v.Pause();State=Mode.Paused;return;}
        for(int i=0;i<voices.Length;i++)
        {
            var v=voices[i];remain[i]=0;
            if(uStart[i]>n){v.Stop();uStart[i]=uEnd[i]=dEnd[i]=-1;Cancelled++;continue;}
            if(uEnd[i]>n){remain[i]=(float)(uEnd[i]-n);v.Pause();}
            else{v.Stop();uStart[i]=uEnd[i]=dEnd[i]=-1;}
        }
        State=Mode.Paused;
    }
    // Resume: the frozen remainder plays out first; the next beat starts only after it (never on top of it).
    void Resume()
    {
        double n=Time.unscaledTimeAsDouble,dsp=AudioSettings.dspTime,clear=n+.15;
        if(LegacyPause){foreach(var v in voices)v.UnPause();if(nextBeat>=0)nextBeat=clear;State=Mode.Beating;return;}
        for(int i=0;i<voices.Length;i++)
        {
            if(remain[i]<=0)continue;
            var v=voices[i];
            // With a live device the source itself says how much is left; otherwise the scheduler's own record.
            float left=AudioLive && v.clip?Mathf.Max(0,v.clip.length-v.time):remain[i];
            v.UnPause();
            uStart[i]=n-.0001;uEnd[i]=n+left;dEnd[i]=dsp+left;remain[i]=0;
            clear=System.Math.Max(clear,uEnd[i]+Gap);
        }
        if(nextBeat>=0)nextBeat=clear;
        State=Mode.Beating;
    }
    // What is actually heard (live device only): both voices sounding inside their clips in the same frame.
    void Listen()
    {
        int on=0;
        foreach(var v in voices)if(v && v.isPlaying && v.clip && v.time>.002f && v.time<v.clip.length-.002f)on++;
        if(on>0)Sounding++;
        if(on>1)HeardOverlaps++;
    }
    // The beat clock. Public for the trials (they step it with known time).
    public void Advance(float dt)
    {
        var t=InjuryTuning.Live;
        float h=watched?watched.HealthPercent:1;
        TargetBpm=InjuryRules.HeartBpm(h);
        float want=InjuryRules.HeartGain(h);
        // Fade in over heartFadeIn, out over heartFadeOut; the BPM follows at up to 25 BPM a second (smooth recovery).
        gain=Mathf.MoveTowards(gain,want,dt/(want>gain?t.heartFadeIn:t.heartFadeOut));
        if(TargetBpm>0)Bpm=Bpm<=0?TargetBpm:Mathf.MoveTowards(Bpm,TargetBpm,25*dt);
        Volume=gain*GameSettings.HeartbeatVolume;
        if(gain<=.001f && want<=0)
        {
            if(State!=Mode.Silent){State=Mode.Silent;nextBeat=-1;}
            return;
        }
        State=want>0?Mode.Beating:Mode.Fading;
        if(Bpm<=0)return;
        Interval=60f/Bpm;
        double now=Time.unscaledTimeAsDouble;
        if(nextBeat<0)nextBeat=now+.05;
        // Schedule one beat ahead (never more): a late frame cannot stack beats.
        if(nextBeat-now<.12)
        {
            // A late frame starts the beat now and the next interval from the real start, so a hitch can shorten no gap.
            double start=Schedule(System.Math.Max(nextBeat,now),now);
            LastBeat=(float)start;
            nextBeat=start+Interval;
        }
    }
    // Starts a beat at unscaled time 'at' (now or within the look-ahead) and returns when it really starts.
    double Schedule(double at,double now)
    {
        Beats++;
        int j=voice;var v=voices[j];voice=(voice+1)%voices.Length;
        var set=Pick(out var source);
        if(set==null || set.Length==0 || Volume<=0)return at;
        pick=(pick+1+Random.Range(0,set.Length-1))%set.Length;
        var clip=set[pick];
        double dsp=AudioSettings.dspTime,dStart=dsp+(at-now);
        if(AudioLive)
        {
            // DSP guard: the audio clock is the one that is heard; never start before the other voice's clip has ended there
            // (frame-to-DSP jitter and buffer granularity cannot shave the gap to nothing).
            double clearAt=-1;for(int i=0;i<voices.Length;i++)if(i!=j)clearAt=System.Math.Max(clearAt,dEnd[i]+Gap);
            if(dStart<clearAt){at+=clearAt-dStart;dStart=clearAt;Pushed++;}
        }
        for(int i=0;i<voices.Length;i++)if(i!=j && uStart[i]>=0 && at<uEnd[i]-1e-4)Overlaps++;
        Source=source;LastClip=clip;
        v.Stop();v.clip=clip;v.volume=Volume;
        v.PlayScheduled(dStart);
        uStart[j]=at;uEnd[j]=at+clip.length;dEnd[j]=dStart+clip.length;
        return at;
    }
    // The take set for the current beat: never one whose clips are longer than the beat interval (no overlap).
    AudioClip[] Pick(out string source)
    {
        var t=InjuryTuning.Live;
        bool recorded=clips!=null && clips.Length>0 && t.heartSource==HeartSource.Recorded;
        if(!recorded){source="synthesized";return synth!=null && synth.Length>0?synth:clips;}
        if(Bpm<t.slowBelowBpm && slow!=null && slow.Length>0 && Longest(slow)<Interval*.95f){source="recorded-slow";return slow;}
        source="recorded";return clips;
    }
    static float Longest(AudioClip[] s){float m=0;foreach(var c in s)if(c)m=Mathf.Max(m,c.length);return m;}
    // 0..1 pulse envelope for the vignette: lub at the beat, a smaller dub 0.16 s later, eased.
    public float Envelope
    {
        get
        {
            if(State!=Mode.Beating && State!=Mode.Fading)return 0;
            float age=Time.unscaledTime-LastBeat;
            if(age<0)age+=Interval;
            float lub=Mathf.Exp(-age*9f)*(age>=0?1:0);
            float d=age-.16f;
            float dub=d>=0?.6f*Mathf.Exp(-d*10f):0;
            return Mathf.Clamp01(lub+dub)*Mathf.Clamp01(gain/.35f);
        }
    }
}
