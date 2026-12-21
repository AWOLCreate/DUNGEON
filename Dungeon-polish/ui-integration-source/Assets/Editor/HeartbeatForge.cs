using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Section 28: the heartbeat, generated originally (no recording was available: no heartbeat in the Sonniss GDC 2026 bundle,
// MOSS-SoundEffect not installed on this machine, and downloads were not authorised for this pass). One take is one
// heartbeat: a "lub" (deeper, longer) and a "dub" (higher, shorter) 0.17 s apart, each a damped low sine gliding down in
// pitch with a soft second harmonic and a low-passed noise thump for soft-tissue body. No reverb, no clicks (6 ms attack,
// 30 ms fade-out), peak -1 dBFS, 44.1 kHz 16-bit mono, 0.44 s (shorter than the 0.46 s beat at 130 BPM, so takes never
// overlap). Three takes with small seeded variation (pitch +-5%, dub delay +-8 ms, level +-10%).
//   -executeMethod HeartbeatForge.Run   writes Assets/Resources/Injury/Synth/HeartSynth_0..2.wav (the fallback; the recorded takes are Heartbeat_N) and prints "HEARTFORGE wrote N"
// Parameters are recorded in Art/Sound/LICENSES.md with the provenance.
public static class HeartbeatForge
{
    public const int Rate=44100;
    public const float Seconds=.44f;
    public static readonly int[] Seeds={2601,2602,2603};

    public static float[] Take(int seed)
    {
        var rng=new System.Random(seed);
        float V(float spread)=>1+((float)rng.NextDouble()*2-1)*spread;
        int n=Mathf.RoundToInt(Seconds*Rate);
        var s=new float[n];
        float pitch=V(.05f),gap=.17f+((float)rng.NextDouble()*2-1)*.008f,lubAmp=V(.1f),dubAmp=.7f*V(.1f);
        Pulse(s,.012f,65*pitch,38*pitch,.055f,lubAmp,rng);
        Pulse(s,.012f+gap,86*pitch,50*pitch,.040f,dubAmp,rng);
        // One-pole low-pass at ~900 Hz over the whole take: nothing bright or clicky survives.
        float a=1-Mathf.Exp(-2*Mathf.PI*900f/Rate),y=0;
        for(int i=0;i<n;i++){y+=a*(s[i]-y);s[i]=y;}
        // Fade the tail.
        int fade=Mathf.RoundToInt(.03f*Rate);
        for(int i=0;i<fade;i++)s[n-1-i]*=i/(float)fade;
        float peak=0;foreach(var v in s)peak=Mathf.Max(peak,Mathf.Abs(v));
        float g=peak>0?.891f/peak:1;
        for(int i=0;i<n;i++)s[i]*=g;
        return s;
    }
    static void Pulse(float[] s,float start,float f0,float f1,float decay,float amp,System.Random rng)
    {
        double phase=0;float noise=0;
        float na=1-Mathf.Exp(-2*Mathf.PI*180f/Rate);
        for(int i=Mathf.RoundToInt(start*Rate);i<s.Length;i++)
        {
            float t=(i/(float)Rate)-start;
            float env=(1-Mathf.Exp(-t/.006f))*Mathf.Exp(-t/decay);
            if(env<1e-4f && t>.02f)break;
            float f=f1+(f0-f1)*Mathf.Exp(-t/.03f);
            phase+=2*Math.PI*f/Rate;
            noise+=na*(((float)rng.NextDouble()*2-1)-noise);
            float body=(float)Math.Sin(phase)+.25f*(float)Math.Sin(2*phase);
            s[i]+=amp*env*(body+.9f*noise*4);
        }
    }
    public static byte[] Wav(float[] samples)
    {
        using var m=new MemoryStream();
        using var w=new BinaryWriter(m);
        int bytes=samples.Length*2;
        w.Write(new[]{(byte)'R',(byte)'I',(byte)'F',(byte)'F'});w.Write(36+bytes);
        w.Write(new[]{(byte)'W',(byte)'A',(byte)'V',(byte)'E',(byte)'f',(byte)'m',(byte)'t',(byte)' '});
        w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(Rate);w.Write(Rate*2);w.Write((short)2);w.Write((short)16);
        w.Write(new[]{(byte)'d',(byte)'a',(byte)'t',(byte)'a'});w.Write(bytes);
        foreach(var v in samples)w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v*32767),-32768,32767));
        w.Flush();
        return m.ToArray();
    }
    // Import settings for every heartbeat take (the recorded Heartbeat_N and Heartbeat_Slow_N, and the synthesized fallback),
    // then rewrite the injury tuning asset so new fields show in it.
    //   -executeMethod HeartbeatForge.Import   prints "HEARTFORGE imported N"
    public static void Import()
    {
        AssetDatabase.Refresh();
        int n=0;
        foreach(var path in Directory.GetFiles("Assets/Resources/Injury","*.wav",SearchOption.AllDirectories))
        {
            if(AssetImporter.GetAtPath(path.Replace("\\","/")) is not AudioImporter imp)continue;
            imp.forceToMono=true;
            var st=imp.defaultSampleSettings;st.loadType=AudioClipLoadType.DecompressOnLoad;st.compressionFormat=AudioCompressionFormat.PCM;st.preloadAudioData=true;
            imp.defaultSampleSettings=st;
            imp.SaveAndReimport();n++;
        }
        if(AssetDatabase.LoadAssetAtPath<InjuryTuning>(InjuryTuningAsset.Path))AssetDatabase.ForceReserializeAssets(new[]{InjuryTuningAsset.Path});
        Debug.Log($"HEARTFORGE imported {n}");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Resources/Injury/Synth");
        int wrote=0;
        for(int i=0;i<Seeds.Length;i++)
        {
            string path=$"Assets/Resources/Injury/Synth/HeartSynth_{i}.wav";
            File.WriteAllBytes(path,Wav(Take(Seeds[i])));
            wrote++;
        }
        AssetDatabase.Refresh();
        for(int i=0;i<Seeds.Length;i++)
        {
            string path=$"Assets/Resources/Injury/Synth/HeartSynth_{i}.wav";
            if(AssetImporter.GetAtPath(path) is AudioImporter imp)
            {
                imp.forceToMono=true;
                var st=imp.defaultSampleSettings;st.loadType=AudioClipLoadType.DecompressOnLoad;st.compressionFormat=AudioCompressionFormat.PCM;st.preloadAudioData=true;
                imp.defaultSampleSettings=st;
                imp.SaveAndReimport();
            }
        }
        Debug.Log($"HEARTFORGE wrote {wrote}");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
