using UnityEngine;

// The music of his fight, counted by his own engine. Nothing while he sits or gets up; a slow march while the furnace is cold;
// silence from the moment he goes to his knees; and when both boots come down again, the same tune at twice the pace. In the
// last stretch a choir and a second drum come in over it. The loops are made by Art/Sound/colossus_music.py. They follow the
// music volume in the settings.
public sealed class IronColossusMusic : MonoBehaviour
{
    [Range(0,1)] public float level=.42f;
    // The share of his life at which the last layer begins.
    [Range(0,1)] public float lastAt=.22f;
    IronColossus him;AudioSource one,two,last;
    public string Playing=>!one?"":two.volume>one.volume?last.volume>.001f?"Overdrive+Last":"Overdrive":one.volume>.001f?"Shift":"";
    public float Loudness=>one?Mathf.Max(one.volume,two.volume):0;
    public bool Whole=>one && one.clip && two.clip && last.clip;
    // The loop his engine keeps time with.
    public AudioSource Beat(bool second){var s=second?two:one;return s && s.isPlaying && s.volume>0?s:null;}
    public static IronColossusMusic Under(IronColossus c)
    {
        var m=c.gameObject.AddComponent<IronColossusMusic>();m.him=c;m.one=m.Loop("Shift");m.two=m.Loop("Overdrive");m.last=m.Loop("Last");return m;
    }
    AudioSource Loop(string name)
    {
        var s=gameObject.AddComponent<AudioSource>();
        s.clip=Resources.Load<AudioClip>("World/Hollowdeep/Creatures/Colossus/Music/"+name);s.loop=true;s.playOnAwake=false;s.spatialBlend=0;s.volume=0;s.priority=8;s.reverbZoneMix=0;
        s.outputAudioMixerGroup=AudioCuePlayer.Route(Bus.Master);return s;
    }
    void Update()
    {
        if(!him)return;
        bool alive=him.Now!=IronColossus.Phase.Fallen && !him.Brain.Life.IsDead,first=alive && him.Now==IronColossus.Phase.Fighting;
        bool second=alive && (him.Now==IronColossus.Phase.Uncontained || him.Now==IronColossus.Phase.Breaching && him.BreachTime>=6.8f);
        // Both parts of the second half start on the same sample; the upper one waits unheard.
        if(second && !two.isPlaying && two.clip && last.clip){last.timeSamples=two.timeSamples=0;two.Play();last.Play();}
        Ease(one,first,alive?first?3:.5f:3);
        Ease(two,second,second?.12f:4);
        Ease(last,second && him.Brain.Life.HealthPercent<lastAt,second?5:4,second);
        if(two.isPlaying && last.isPlaying && Mathf.Abs(two.timeSamples-last.timeSamples)>2900)last.timeSamples=two.timeSamples;
    }
    void Ease(AudioSource s,bool on,float seconds,bool keep=false)
    {
        if(!s.clip)return;
        float full=level*AudioCuePlayer.MusicLevel;
        if(on && !s.isPlaying){s.timeSamples=0;s.Play();}
        s.volume=Mathf.MoveTowards(s.volume,on?full:0,Mathf.Max(.01f,full)*Time.deltaTime/seconds);
        if(!on && !keep && s.volume<=0 && s.isPlaying)s.Stop();
    }
    void OnDisable(){if(one)one.Stop();if(two)two.Stop();if(last)last.Stop();}
}
