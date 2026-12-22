using UnityEngine;

// What he sounds like while he is not doing anything in particular: an engine that turns over once a second and drags every
// fourth stroke; the iron weights going round behind his head; wheel, springs and leaking seams. It runs down when he goes to
// his knees, and what catches again is four times as fast and misses now and then, more often the nearer he is to his end.
// The fire behind the grates and the hammer's blast are heard for exactly as long as they are seen.
// The sounds are made by Art/Sound/colossus_machine.py. Nothing here decides anything in the fight.
public sealed partial class IronColossus
{
    [Range(0,1),Tooltip("How loud the machine runs under everything else.")] public float engineLevel=.62f;
    [Range(0,1),Tooltip("What is left of the fast engine and the fire while he gives warning, so that the warning is heard.")] public float drawnIn=.5f;
    AudioSource engineCold,engineHot,fireLoop,jetLoop,weightLoop;
    float missAt,missUntil,soundWas=-1;int ventsHeard;bool soundHeld;
    public IronColossusMusic Music {get;private set;}
    // For the trials: how loud each of the five is now.
    public float[] Running=>new[]{engineCold,engineHot,fireLoop,jetLoop,weightLoop}.Length==0 || !engineCold?new float[5]:new[]{engineCold.volume,engineHot.volume,fireLoop.volume,jetLoop.volume,weightLoop.volume};
    public int Misses {get;private set;}
    // How often the engine had to be put back on the count.
    public int Jumps {get;private set;}
    static AnimationCurve carry;
    static AnimationCurve Carry()
    {
        // Full within five metres, then as sound falls in air, and nothing at all past the hall.
        if(carry!=null)return carry;
        var k=new Keyframe[21];for(int i=0;i<k.Length;i++){float x=i/20f,d=x*44,v=d<=5?1:5/d;if(x>.7f)v*=Mathf.SmoothStep(1,0,(x-.7f)/.3f);k[i]=new Keyframe(x,v);}
        carry=new AnimationCurve(k);for(int i=0;i<k.Length;i++)carry.SmoothTangents(i,0);return carry;
    }
    AudioSource Loop(string name,string joint)
    {
        var at=Brain.Motion.Joint(joint);var o=new GameObject("Sound of "+name);o.transform.SetParent(at?at:transform,false);
        var s=o.AddComponent<AudioSource>();s.clip=Resources.Load<AudioClip>("World/Hollowdeep/Creatures/Colossus/Sound/Colossus"+name);
        s.loop=true;s.playOnAwake=false;s.volume=0;s.spatialBlend=1;s.spread=60;s.dopplerLevel=0;s.priority=20;s.maxDistance=44;s.rolloffMode=AudioRolloffMode.Custom;s.SetCustomCurve(AudioSourceCurveType.CustomRolloff,Carry());
        s.outputAudioMixerGroup=AudioCuePlayer.Route(Bus.Monsters);return s;
    }
    void SoundReady()
    {
        engineCold=Loop("EngineCold","Core");engineHot=Loop("EngineHot","Core");fireLoop=Loop("Furnace","Core");jetLoop=Loop("Jet","HammerJet");weightLoop=Loop("Governor","Governor");
        Music=IronColossusMusic.Under(this);missAt=Time.time+6;
    }
    static void Run(AudioSource s,float to,float up,float down)
    {
        if(!s.clip)return;
        if(to>0 && !s.isPlaying && s.volume<=0)s.Play();
        s.volume=Mathf.MoveTowards(s.volume,to,Time.deltaTime/Mathf.Max(.01f,to>s.volume?up:down));
        if(to<=0 && s.volume<=0 && s.isPlaying)s.Stop();
    }
    void Heard(string cue,string joint,float gain,int rank=60)=>AudioCuePlayer.Play(cue,Brain.Motion.Point(joint),Bus.Monsters,gain,false,rank);
    void SoundLate(bool alive)
    {
        if(!engineCold)return;
        bool held=Time.timeScale<=0;
        if(held!=soundHeld){soundHeld=held;foreach(var s in new[]{engineCold,engineHot,fireLoop,jetLoop,weightLoop})if(held)s.Pause();else s.UnPause();}
        if(held)return;
        float worn=Lit?1-Mathf.Clamp01(Brain.Life.HealthPercent/Mathf.Max(.01f,breachAt)):0,t=BreachTime,was=soundWas;soundWas=Now==Phase.Breaching?t:-1;
        bool Past(float at)=>Now==Phase.Breaching && t>=at && was<at;
        if(Past(.25f))Heard("ColossusEngineStop","Core",.85f,8);
        if(Past(3.75f))Heard("ColossusEngineStart","Core",.95f,8);
        bool cold=alive && !Lit && (Now is Phase.Rising or Phase.Fighting || Now==Phase.Breaching && t<.25f);
        bool hot=alive && Lit && (Now==Phase.Uncontained || Now==Phase.Breaching && t>6);
        // It misses: the engine drops out for a third of a second and knocks as it catches.
        if(hot && Now==Phase.Uncontained && Time.time>=missAt)
        {
            missAt=Time.time+R(.75f,1.25f)*Mathf.Lerp(9,3.2f,worn);missUntil=Time.time+.34f;Misses++;Heard("ColossusCough","Core",.55f+.25f*worn);
        }
        float work=spent?.5f:1,room=Music?Mathf.Lerp(1,drawnIn,Music.Warned):1;
        Run(engineCold,cold?engineLevel*work:0,Now==Phase.Rising?2.5f:.5f,.35f);
        Run(engineHot,hot?room*engineLevel*(Time.time<missUntil?.12f:work*(1+.25f*worn)):0,.25f,alive?.12f:1.1f);
        Run(fireLoop,Lit?room*Mathf.Clamp01(lit[1])*(.34f+.30f*Mathf.Max(kick,release)+.12f*pressure):0,.2f,room<1?.12f:.7f);
        Run(jetLoop,JetReach>.02f?.95f*JetReach:0,.05f,.16f);
        Run(weightLoop,alive && (cold || hot)?.05f+.13f*Mathf.InverseLerp(60,620,governorSpeed):0,.6f,.6f);
        weightLoop.pitch=Mathf.Clamp(governorSpeed/330,.55f,1.9f);
        // One count for the engine and the music over it, from the start of this half: a new stage of the music may come in on
        // any bar, and the engine does not notice.
        double beat=Music?Music.Clock:-1;var engine=Lit?engineHot:engineCold;
        if(beat>=0 && engine.clip && engine.isPlaying)
        {
            int n=engine.clip.samples,want=(int)(beat*engine.clip.frequency%n),off=Mathf.Abs(want-engine.timeSamples);
            if(Mathf.Min(off,n-off)>2900){engine.timeSamples=want;Jumps++;}
        }
        if(Releases!=ventsHeard){ventsHeard=Releases;Heard("ColossusVent","Core",.75f,30);}
    }
}
