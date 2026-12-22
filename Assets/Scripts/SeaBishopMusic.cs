using UnityEngine;

// Under the fight and only under it: nothing while it sleeps; a slow tread, a drone and a bell once the crab is on its feet;
// silence for the first half of the molt; and from the moment he roars, the same mode again with voices and the sea in it.
// The loops are made by Art/Cathedral/Sound/music.py. They follow the music volume in the settings.
public sealed class SeaBishopMusic : MonoBehaviour
{
    [Range(0,1)] public float level=.42f;
    SeaBishop boss;AudioSource one,two;
    public string Playing=>one && two?(two.volume>one.volume?"Bishop":one.volume>.001f?"Chapel":""):"";
    public static SeaBishopMusic Under(SeaBishop b){var m=b.gameObject.AddComponent<SeaBishopMusic>();m.boss=b;m.one=m.Loop("Chapel_0");m.two=m.Loop("Bishop_0");return m;}
    AudioSource Loop(string name)
    {
        var s=gameObject.AddComponent<AudioSource>();s.clip=Resources.Load<AudioClip>("World/Cathedral/Sound/"+name);s.loop=true;s.playOnAwake=false;s.spatialBlend=0;s.volume=0;s.priority=8;s.reverbZoneMix=0;
        s.outputAudioMixerGroup=AudioCuePlayer.Route(Bus.Master);return s;
    }
    void Update()
    {
        bool first=boss.Now is SeaBishop.Phase.Rising or SeaBishop.Phase.Chapel;
        bool second=boss.Now==SeaBishop.Phase.Bishop || boss.Now==SeaBishop.Phase.Molting && boss.MoltTime>7.75f;
        Ease(one,first,boss.Now==SeaBishop.Phase.Molting?1.1f:3);Ease(two,second,boss.Now==SeaBishop.Phase.Fallen?4.5f:1.4f);
    }
    void Ease(AudioSource s,bool on,float seconds)
    {
        if(!s.clip)return;
        float full=level*AudioCuePlayer.MusicLevel;if(on && !s.isPlaying){s.time=0;s.Play();}
        s.volume=Mathf.MoveTowards(s.volume,on?full:0,Mathf.Max(.01f,full)*Time.deltaTime/seconds);if(!on && s.volume<=0 && s.isPlaying)s.Stop();
    }
    void OnDisable(){if(one)one.Stop();if(two)two.Stop();}
}
