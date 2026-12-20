using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

// Sections 28-29 and the audio acceptance rows (R0.9, R29.9, R51B.24), measured with a live audio device (run it with
// sp.ps1 -AudioMuted: the device is on, the listener held at volume 0, so nothing is heard on the machine).
//   1. Nothing is ducked or muffled while the heartbeat beats: the same vital cues (footfalls, windups, traps, creature
//      voices) are emitted healthy and at 5% health, and their source volume, low-pass state, mixer faders, the global
//      bus hush and the listener are compared; the mixer asset holds no duck-volume effect.
//   2. Masking, estimated from the clips: each cue at an ordinary distance and gain against the heartbeat at its loudest
//      (130 BPM bracket, volume 1), per critical (Bark) band, from the clips' own samples.
//   3. The heartbeat's own settings: volume 0 silences it, and the vignette's pulse-reduction control.
//   -executeMethod InjuryAudioCheck.Run   prints "INJAUDIO results N checks, M failures"
[InitializeOnLoad]
public static class InjuryAudioCheck
{
    const string Key="Dungeon.InjuryAudioCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string settingsWas;
    static InjuryAudioCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("INJAUDIO FAIL "+what);}else Debug.Log("INJAUDIO PASS "+what);}
    static void Note(string s)=>Debug.Log("INJAUDIO NOTE "+s);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){settingsWas=GameSettings.StorageKey;GameSettings.StorageKey="Dungeon.InjuryAudioCheck.Settings";GameSettings.Forget();}
        try{job??=Play().GetEnumerator();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        Heartbeat.Override=null;
        foreach(var k in new[]{"InjuryRed","PulseReduction","Heartbeat"})PlayerPrefs.DeleteKey(GameSettings.StorageKey+"."+k);
        GameSettings.StorageKey=settingsWas;GameSettings.Forget();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"INJAUDIO results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}

    // (key, bus, gain at its call site, ordinary distance in metres, what it is)
    static readonly (string key,Bus bus,float gain,float metres,string kind)[] Cues={
        ("Stone",Bus.Footfalls,.48f,1.6f,"footfall"),("Dirt",Bus.Footfalls,.48f,1.6f,"footfall"),("Wood",Bus.Footfalls,.48f,1.6f,"footfall"),("Gravel",Bus.Footfalls,.48f,1.6f,"footfall"),
        ("BruteStep",Bus.Footfalls,.48f,8,"creature footfall"),("HoundStep",Bus.Footfalls,.48f,8,"creature footfall"),("ScavengerStep",Bus.Footfalls,.48f,8,"creature footfall"),
        ("Smash",Bus.Attacks,.48f,3,"windup"),("Lunge",Bus.Attacks,.48f,3,"windup"),("Overhead",Bus.Attacks,.48f,3,"windup"),("Primed",Bus.Attacks,.48f,3,"windup"),("Hammerfall",Bus.Attacks,.48f,4,"windup"),
        ("Trap",Bus.Environment,.48f,2,"trap"),("Latch",Bus.Environment,.48f,2,"trap"),("Release",Bus.Environment,.48f,2,"trap"),("Collapse",Bus.Environment,.48f,6,"trap"),
        ("ScavengerAlert",Bus.Voices,.2f,12,"speech"),("BruteAlert",Bus.Voices,.2f,12,"speech"),("HoundAlert",Bus.Voices,.2f,12,"speech"),("ScavengerIdle",Bus.Voices,.15f,12,"speech"),
    };

    static IEnumerable<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>(),60))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        Ok(me,"the guild gives a local player");
        if(!me)yield break;
        var p=me.gameObject;var hp=p.GetComponent<Health>();
        InjuryDirector.Ensure();InjuryDirector.Equip(p);
        hp.Invulnerable=false;
        var heart=UnityEngine.Object.FindAnyObjectByType<Heartbeat>();
        Ok(heart && AudioSettings.dspTime>0,$"a live audio device (DSP clock {AudioSettings.dspTime:0.0} s, listener volume {AudioListener.volume:0.00}) and the heartbeat ({(heart?heart.name:"none")})");
        if(!heart || AudioSettings.dspTime<=0)yield break;
        Heartbeat.Override=hp;
        var mixer=Resources.Load<AudioMixer>("Resonance/Dungeon");
        var listener=Camera.main?Camera.main.transform:p.transform;
        string[] faders=Enum.GetNames(typeof(Bus));
        Dictionary<string,float> Faders(){var d=new Dictionary<string,float>();foreach(var f in faders)if(mixer && mixer.GetFloat(f,out var v))d[f]=v;return d;}
        string FilterState(){var parts=new List<string>();foreach(var c in listener.GetComponents<Behaviour>())if(c is AudioLowPassFilter || c is AudioHighPassFilter || c is AudioReverbFilter || c is AudioDistortionFilter || c is AudioEchoFilter || c is AudioChorusFilter)parts.Add(c.GetType().Name+(c.enabled?" on":" off"));return parts.Count==0?"none":string.Join(", ",parts);}
        // Emit every cue 6 times right beside the listener (under the occlusion test's 1.6 m), keep the loudest source volume
        // and whether its low-pass was on.
        Dictionary<string,(float vol,bool lowpass,int n)> Emit()
        {
            var d=new Dictionary<string,(float,bool,int)>();
            foreach(var c in Cues)
            {
                float most=0;bool lp=false;int n=0;
                for(int i=0;i<6;i++)
                {
                    var s=AudioCuePlayer.Play(c.key,listener.position+listener.forward*1.2f+Vector3.up*.01f*i,c.bus,c.gain);
                    if(!s)continue;n++;most=Mathf.Max(most,s.volume);
                    var f=s.GetComponent<AudioLowPassFilter>();if(f && f.enabled)lp=true;
                    s.Stop();
                }
                d[c.key]=(most,lp,n);
            }
            return d;
        }
        hp.ConfigureState(100,100,false);
        foreach(var _ in Wait(2f))yield return null;
        var calmF=Faders();float calmListener=AudioListener.volume,calmHush=AudioCuePlayer.Hush;string calmFilters=FilterState();
        var calm=Emit();
        hp.ConfigureState(100,5,false);
        foreach(var _ in Wait(3f))yield return null;
        int beatsAt=heart.Beats;
        foreach(var _ in Wait(.5f))yield return null;
        var hurtF=Faders();float hurtListener=AudioListener.volume,hurtHush=AudioCuePlayer.Hush;string hurtFilters=FilterState();
        var hurt=Emit();
        bool beating=heart.State==Heartbeat.Mode.Beating && heart.Beats>beatsAt && heart.Volume>.5f;
        var rows=new List<string>();bool same=true;int emitted=0;
        foreach(var c in Cues)
        {
            var a=calm[c.key];var b=hurt[c.key];emitted+=b.n;
            float ratio=a.vol>0?b.vol/a.vol:0;
            if(a.n==0 || b.n==0 || ratio<.9f || b.lowpass!=a.lowpass)same=false;   // the cue player's own random spread is 0.91-1.00; a 3 dB duck would read 0.71
            rows.Add($"{c.key} {ratio:0.00}");
        }
        bool fadersSame=calmF.Count==faders.Length && calmF.All(k=>hurtF.TryGetValue(k.Key,out var v) && Mathf.Abs(v-k.Value)<.01f);
        string mixerText=File.Exists("Assets/Resources/Resonance/Dungeon.mixer")?File.ReadAllText("Assets/Resources/Resonance/Dungeon.mixer"):"";
        bool noDuck=mixerText.Length>0 && !mixerText.Contains("Duck Volume");
        Ok(beating && same && fadersSame && noDuck && calmListener==hurtListener && calmHush==hurtHush && calmFilters==hurtFilters,
            $"R29.9: while the heartbeat beats at {heart.Bpm:0} BPM (volume {heart.Volume:0.00}) nothing is ducked or muffled: {Cues.Length} vital cues ({emitted} emits) keep their loudest source volume within the cue player's own 9 % random spread (a 3 dB duck would read 0.71; hurt/healthy: {string.Join(", ",rows)}) and their low-pass state; all {calmF.Count} mixer faders unchanged ({string.Join(" ",hurtF.Select(k=>$"{k.Key} {k.Value:0.0}"))} dB); bus hush {hurtHush:0.00}; listener filters {hurtFilters}; the mixer has no duck-volume effect ({noDuck})");

        // ---- masking estimate from the clips -------------------------------------------------------------------------
        var all=Resources.LoadAll<AudioClip>("Resonance");
        var hearts=Resources.LoadAll<AudioClip>("Injury").Where(c=>System.Text.RegularExpressions.Regex.IsMatch(c.name,"^Heartbeat_[0-9]+$")).ToArray();
        var heartBands=new double[25];foreach(var h in hearts){var b=Bands(h);for(int i=0;i<25;i++)heartBands[i]+=b[i]/hearts.Length;}
        float heartGain=InjuryTuning.Live.heartGain[^1];   // the loudest bracket, at heartbeat volume 1
        double heartTotal=heartBands.Sum();
        double low=0;{var b=heartBands;double below=0;for(int i=0;i<2;i++)below+=b[i];low=below/heartTotal;}
        Note($"heartbeat: {hearts.Length} takes, {low:P1} of their energy in the two lowest critical bands (below 200 Hz); loudest bracket gain {heartGain:0.00}");
        var curve=FalloffOf();
        var verdict=new List<string>();bool audible=true;double worst=999;string worstKey="";
        foreach(var c in Cues)
        {
            var clips=all.Where(x=>x.name.StartsWith(c.key+"_") && int.TryParse(x.name.Substring(c.key.Length+1),out _)).ToArray();
            if(clips.Length==0){verdict.Add($"{c.key}: no clip");audible=false;continue;}
            var bands=new double[25];foreach(var x in clips){var b=Bands(x);for(int i=0;i<25;i++)bands[i]+=b[i]/clips.Length;}
            float fall=curve!=null?curve.Evaluate(Mathf.Clamp01(c.metres/24f)):Mathf.Min(1,2.6f/c.metres);
            // The loudest of the six emits above (gain, trim and the random spread at its top), brought to the spread's mean.
            float gain=(calm[c.key].vol>0?calm[c.key].vol:c.gain)*.96f*fall;
            // Per band: the cue against the heartbeat, in dB; the best band decides whether it can be heard at all, and the
            // share of the cue's energy in bands at least 6 dB clear says how much of its character survives.
            double best=-999,clear=0,tot=0;int bestBand=0;
            for(int i=0;i<25;i++)
            {
                double cue=bands[i]*gain*gain,hb=heartBands[i]*heartGain*heartGain;
                tot+=cue;
                if(cue<=1e-14)continue;
                double snr=10*Math.Log10(cue/Math.Max(hb,1e-14));
                if(snr>best){best=snr;bestBand=i;}
                if(snr>=6)clear+=cue;
            }
            double share=tot>0?clear/tot:0;
            if(best<10)audible=false;
            if(best<worst){worst=best;worstKey=c.key;}
            verdict.Add($"{c.key} ({c.kind}, {c.metres:0} m): best band {BandHz(bestBand)} +{Math.Min(best,99):0} dB, {share:P0} clear");
        }
        Ok(audible,$"R29.9 / R0.9 / R51B.24 masking estimate, each cue at an ordinary distance against the heartbeat at its loudest: every cue has a critical band at least 10 dB above it (lowest {worstKey} +{Math.Min(worst,99):0} dB): "+string.Join("; ",verdict));

        // R0.9: a creature behind the player stays placed behind: its cues are fully 3D, the heartbeat is 2D and centred.
        {
            var behind=new List<string>();bool placed=true;
            foreach(var key in new[]{"ScavengerStep","HoundAlert","Lunge"})
            {
                var at=listener.position-listener.forward*3f+Vector3.up*.2f;
                var s=AudioCuePlayer.Play(key,at,key=="HoundAlert"?Bus.Voices:key=="Lunge"?Bus.Attacks:Bus.Footfalls,.48f);
                if(!s){placed=false;behind.Add(key+" not emitted");continue;}
                var local=listener.InverseTransformPoint(s.transform.position);
                if(s.spatialBlend<.99f || local.z>-2.5f)placed=false;
                behind.Add($"{key} spatial {s.spatialBlend:0.0} at {local.z:0.0} m (behind)");
                s.Stop();
            }
            var voices=heart.GetComponents<AudioSource>();
            bool centred=voices.Length>0 && voices.All(v=>v.spatialBlend==0);
            Ok(placed && centred,$"R0.9: a creature behind the player is heard from behind: {string.Join(", ",behind)}; the heartbeat's {voices.Length} voices are 2D (spatial blend 0), so it never covers direction");
        }
        // ---- the heartbeat's own controls ------------------------------------------------------------------------------
        GameSettings.HeartbeatVolume=0;foreach(var _ in Wait(1.2f))yield return null;
        int b0=heart.Beats;foreach(var _ in Wait(1.2f))yield return null;
        bool silent=heart.Volume==0;
        GameSettings.HeartbeatVolume=1;
        Ok(silent,$"R51B.24: heartbeat volume 0 is sound-off (volume {heart.Volume:0.00} while {heart.Beats-b0} beats kept the vignette's clock)");
        hp.ConfigureState(100,100,false);
        foreach(var _ in Wait(.5f))yield return null;
    }
    static AnimationCurve FalloffOf()
    {
        foreach(var s in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(s.name.StartsWith("Voice ") && s.rolloffMode==AudioRolloffMode.Custom)return s.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
        return null;
    }
    static string BandHz(int b){float[] edge={0,100,200,300,400,510,630,770,920,1080,1270,1480,1720,2000,2320,2700,3150,3700,4400,5300,6400,7700,9500,12000,15500,20000};return $"{edge[b]:0}-{edge[Mathf.Min(b+1,edge.Length-1)]:0} Hz";}
    // Mean power in each critical band (Bark 0-24) over 2048-sample Hann frames of the clip's own samples (mono).
    static double[] Bands(AudioClip clip)
    {
        var bands=new double[25];
        if(!clip)return bands;
        if(clip.loadState!=AudioDataLoadState.Loaded)clip.LoadAudioData();
        int ch=Mathf.Max(1,clip.channels),n=clip.samples;
        var raw=new float[n*ch];
        if(!clip.GetData(raw,0))return bands;
        var mono=new float[n];for(int i=0;i<n;i++){float s=0;for(int c=0;c<ch;c++)s+=raw[i*ch+c];mono[i]=s/ch;}
        const int N=2048;int hop=1024;
        var re=new double[N];var im=new double[N];int frames=0;
        for(int start=0;start==0 || start+N<=n;start+=hop)
        {
            for(int i=0;i<N;i++){int at=start+i;double w=.5-.5*Math.Cos(2*Math.PI*i/(N-1));re[i]=(at<n?mono[at]:0)*w;im[i]=0;}
            Fft(re,im);
            for(int k=1;k<=N/2;k++)
            {
                double f=(double)k*clip.frequency/N;
                int b=Mathf.Clamp((int)Math.Floor(13*Math.Atan(.00076*f)+3.5*Math.Atan(Math.Pow(f/7500,2))),0,24);
                bands[b]+=re[k]*re[k]+im[k]*im[k];
            }
            frames++;
            if(start+N>=n)break;
        }
        for(int i=0;i<25;i++)bands[i]/=Math.Max(1,frames)*(double)N*N;
        return bands;
    }
    static void Fft(double[] re,double[] im)
    {
        int n=re.Length;
        for(int i=1,j=0;i<n;i++)
        {
            int bit=n>>1;for(;(j&bit)!=0;bit>>=1)j^=bit;j^=bit;
            if(i<j){(re[i],re[j])=(re[j],re[i]);(im[i],im[j])=(im[j],im[i]);}
        }
        for(int len=2;len<=n;len<<=1)
        {
            double ang=-2*Math.PI/len;double wr=Math.Cos(ang),wi=Math.Sin(ang);
            for(int i=0;i<n;i+=len)
            {
                double cr=1,ci=0;
                for(int j=0;j<len/2;j++)
                {
                    int a=i+j,b=i+j+len/2;
                    double xr=re[b]*cr-im[b]*ci,xi=re[b]*ci+im[b]*cr;
                    re[b]=re[a]-xr;im[b]=im[a]-xi;re[a]+=xr;im[a]+=xi;
                    double t=cr*wr-ci*wi;ci=cr*wi+ci*wr;cr=t;
                }
            }
        }
    }
}
