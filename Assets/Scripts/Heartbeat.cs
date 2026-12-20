using UnityEngine;
using UnityEngine.Audio;

// Section 28: the local injured player's heartbeat. One clip is one heartbeat (a lub-dub double pulse); beats are scheduled
// on the DSP clock (AudioSource.PlayScheduled) alternately on two 2D voices, and each clip is shorter than the shortest beat
// interval, so no two beats ever overlap and there is never a loop to double up. The beat clock itself runs on unscaled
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
    public int Overlaps {get;private set;}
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
    void StopAll(){foreach(var v in voices)if(v){v.Stop();}nextBeat=-1;}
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
            if(State!=Mode.Paused){foreach(var v in voices)v.Pause();State=Mode.Paused;}
            return;
        }
        if(State==Mode.Paused)
        {
            foreach(var v in voices)v.UnPause();
            // Resume on a fresh beat instead of the ones the pause skipped.
            if(nextBeat>=0)nextBeat=Time.unscaledTimeAsDouble+.15;
            State=Mode.Beating;
        }
        if(State==Mode.Stopped)State=Mode.Silent;   // revived
        Advance(Time.unscaledDeltaTime);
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
            Schedule(nextBeat-now);
            LastBeat=(float)nextBeat;
            nextBeat+=Interval;
            if(nextBeat<now)nextBeat=now+Interval;
        }
    }
    void Schedule(double inSeconds)
    {
        Beats++;
        var v=voices[voice];voice=(voice+1)%voices.Length;
        var other=voices[voice];
        if(other.isPlaying && other.clip && other.time<other.clip.length*.999f && other.time>0 && other.time+inSeconds<other.clip.length)Overlaps++;
        var set=Pick(out var source);
        if(set==null || set.Length==0 || Volume<=0)return;
        pick=(pick+1+Random.Range(0,set.Length-1))%set.Length;
        Source=source;LastClip=set[pick];
        v.clip=set[pick];v.volume=Volume;
        v.PlayScheduled(AudioSettings.dspTime+System.Math.Max(0,inSeconds));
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
