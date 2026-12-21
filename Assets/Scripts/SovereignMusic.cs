using UnityEngine;

// What is heard under the fight, and only under it: nothing while he sits; a slow drum and a low drone once he is on his
// feet; silence from the moment he falls to one knee; and when the stone breaks, the same key again with heavier drums and
// a low choir. The loops are made by Art/Sovereign/music.py. They follow the music volume in the settings.
public sealed class SovereignMusic : MonoBehaviour
{
    [Range(0,1)] public float level=.42f;
    public string Playing=>one && two?(two.volume>one.volume?"Unbound":one.volume>.001f?"Regent":""):"";
    public float Loudness=>one && two?Mathf.Max(one.volume,two.volume):0;
    KistaSovereign king;AudioSource one,two;
    public static SovereignMusic Under(KistaSovereign k)
    {
        var m=k.gameObject.AddComponent<SovereignMusic>();
        m.king=k;m.one=m.Loop("Regent_0");m.two=m.Loop("Unbound_0");
        return m;
    }
    AudioSource Loop(string name)
    {
        var s=gameObject.AddComponent<AudioSource>();
        s.clip=Resources.Load<AudioClip>("Kista/Sovereign/"+name);s.loop=true;s.playOnAwake=false;s.spatialBlend=0;s.volume=0;s.priority=8;s.reverbZoneMix=0;
        s.outputAudioMixerGroup=AudioCuePlayer.Route(Bus.Master);
        return s;
    }
    void Update()
    {
        bool fighting=king && !king.Life.IsDead && king.Phase is not ("Throne" or "Rise" or "Kneel");
        bool second=king && king.Unbound;
        // The first breath of the Awakening is silent; the choir comes in as the fires leap up.
        if(king.Phase=="Awaken" && !second)fighting=false;
        Ease(one,fighting && !second,king.Phase=="Kneel"?.7f:3);
        Ease(two,fighting && second,king.Life.IsDead?4:1.6f);
    }
    void Ease(AudioSource s,bool on,float seconds)
    {
        if(!s.clip)return;
        float full=level*AudioCuePlayer.MusicLevel;
        if(on && !s.isPlaying){s.time=0;s.Play();}
        s.volume=Mathf.MoveTowards(s.volume,on?full:0,Mathf.Max(.01f,full)*Time.deltaTime/seconds);
        if(!on && s.volume<=0 && s.isPlaying)s.Stop();
    }
    void OnDisable(){if(one)one.Stop();if(two)two.Stop();}
}
