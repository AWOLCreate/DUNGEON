using UnityEngine;

// Audio pass 2: the mix never clips. The mixer has only volume stages, so a pile-up (several blows, a creature's voice,
// a warning, footsteps) could sum past full scale and crack. This sits on the AudioListener, where Unity hands over the
// final mix, and holds it under -1 dBFS: an instant-attack peak follower with a 150 ms release, and a soft knee so the
// gain never steps. Below the threshold it passes the mix untouched. It counts what it did, for the perf and soak runs.
[RequireComponent(typeof(AudioListener))]
public sealed class MasterLimiter : MonoBehaviour
{
    const float Ceiling=.89f;            // -1 dBFS
    static float envelope=0;
    static float release=-1;
    public static long Blocks;           // audio blocks seen
    public static long Held;             // blocks in which the limiter lowered the gain
    public static float LoudestIn;       // the loudest peak that reached it (1 is full scale)
    public static float DeepestCut=1;    // the smallest gain it applied
    // GetConfiguration, not outputSampleRate: with Unity audio switched off (the silent test copies) outputSampleRate logs
    // "Audio system is disabled" on every run; the configuration just reports 0, and the limiter then has nothing to do.
    void OnEnable(){if(release<0){int rate=AudioSettings.GetConfiguration().sampleRate;release=Mathf.Exp(-1f/(.15f*(rate>0?rate:48000)));}}
    void OnAudioFilterRead(float[] data,int channels)
    {
        bool held=false;
        for(int i=0;i<data.Length;i+=channels)
        {
            float peak=0;
            for(int c=0;c<channels;c++){float a=data[i+c];if(a<0)a=-a;if(a>peak)peak=a;}
            if(peak>LoudestIn)LoudestIn=peak;
            envelope=peak>envelope?peak:envelope*release+peak*(1-release);
            if(envelope<=Ceiling)continue;
            float g=Ceiling/envelope;
            held=true;if(g<DeepestCut)DeepestCut=g;
            for(int c=0;c<channels;c++)data[i+c]*=g;
        }
        Blocks++;if(held)Held++;
    }
}
