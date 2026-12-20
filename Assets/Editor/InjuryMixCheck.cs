using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

// Where each mixer fader's value at game start comes from (the Movement fader read -80 dB in an injury audio trial).
// Reads every bus's stored level (PlayerPrefs "Mix.<Bus>", the store AudioCuePlayer reads in Awake), the mixer asset's
// own snapshot value, and the live fader on the first frames of play. Changes nothing.
//   -executeMethod InjuryMixCheck.Run (with sp.ps1 -AudioMuted: needs a live device)   prints "MIX results N checks, M failures"
[InitializeOnLoad]
public static class InjuryMixCheck
{
    const string Key="Dungeon.InjuryMixCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static InjuryMixCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("MIX FAIL "+what);}else Debug.Log("MIX PASS "+what);}
    static void Note(string s)=>Debug.Log("MIX NOTE "+s);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Resources/Resonance/Dungeon.mixer");
        var text=System.IO.File.ReadAllText("Assets/Resources/Resonance/Dungeon.mixer");
        Note($"mixer asset: snapshot float overrides {(text.Contains("m_FloatValues: {}")?"none (every group at its 0 dB default)":"present")}");
        foreach(var b in Enum.GetNames(typeof(Bus)))
            Note($"stored before play: Mix.{b} {(PlayerPrefs.HasKey("Mix."+b)?PlayerPrefs.GetFloat("Mix."+b).ToString("0.000"):"absent (default "+(b=="Master"?"0.8":"1")+")")}");
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play().GetEnumerator();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"MIX results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Play()
    {
        for(int i=0;i<3;i++)yield return null;
        var mixer=Resources.Load<AudioMixer>("Resonance/Dungeon");
        var rows=new List<string>();bool match=true;string movement="";
        foreach(var b in Enum.GetNames(typeof(Bus)))
        {
            bool stored=PlayerPrefs.HasKey("Mix."+b);
            float level=PlayerPrefs.GetFloat("Mix."+b,b=="Master"?.8f:1);
            float want=20*Mathf.Log10(Mathf.Max(.0001f,level));
            bool got=mixer.GetFloat(b,out var db);
            if(!got || Mathf.Abs(db-want)>.05f)match=false;
            rows.Add($"{b} {db:0.0} dB ({(stored?"stored "+level.ToString("0.000"):"default")})");
            if(b=="Movement")movement=$"{db:0.0} dB from {(stored?$"the stored level Mix.Movement = {level:0.000}":"the default 1")}";
        }
        Ok(match,"every fader at game start is exactly the stored level (or the default when nothing is stored): "+string.Join(", ",rows));
        Note("Movement fader at game start: "+movement);
        Ok(AudioSettings.dspTime>0,$"a live audio device (DSP {AudioSettings.dspTime:0.0} s)");
    }
}
