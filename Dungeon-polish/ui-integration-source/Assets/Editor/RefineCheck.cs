using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 32 (spec 165): every Hollowdeep and progression moment has its own sound. Each key loads and
// plays; the systems name their own keys (no borrowed Stone, Door or Portcullis); a rank promotion, a paid contract
// and a mastery rise each play their cue through the systems' own events.
//   -executeMethod RefineCheck.Run   prints "REFINE results N checks, M failures"
[InitializeOnLoad]
public static class RefineCheck
{
    const string Key="Dungeon.RefineCheck";
    static int checks,fails;
    static IEnumerator job;
    static RefineCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("REFINE FAIL "+what);}else Debug.Log("REFINE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static string rep,done;
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        if(done!=null){PlayerPrefs.SetString(GuildStanding.StorageKey+".Done",done);PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",int.Parse(rep));PlayerPrefs.Save();}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"REFINE results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static readonly string[] Keys={"PickStrike","OreCrack","CartLoad","CartBump","LiftWinch","EngineStart","Lever","Groan","Collapse","Promotion","ContractSealed","Mastery","Fitting"};
    static readonly (string file,string[] keys)[] Uses=
    {
        ("MineralDeposit",new[]{"PickStrike","OreCrack"}),("Minecart",new[]{"CartLoad","CartBump"}),("MineLift",new[]{"LiftWinch"}),
        ("HollowdeepWorks",new[]{"EngineStart","Lever","Groan","Collapse"}),
    };
    static void Raise(Type type,string name,params object[] args)
    {
        var field=type.GetField(name,BindingFlags.Static|BindingFlags.NonPublic);
        (field?.GetValue(null) as Delegate)?.DynamicInvoke(args);
    }
    static IEnumerator Play()
    {
        while(!DungeonParty.Local<PlayerAttack>() || AudioCuePlayer.Count==0)yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        var heard=new List<string>();
        AudioCuePlayer.Played+=(k,b,s)=>heard.Add(k);
        foreach(var k in Keys)
        {
            var clips=Resources.LoadAll<AudioClip>("Resonance").Where(c=>c.name.StartsWith(k+"_")).ToArray();
            Ok(clips.Length==3 && clips.All(c=>c.length>.2f && c.frequency==48000),$"{k}: three takes at 48 kHz");
            Ok(AudioCuePlayer.Play(k,me.transform.position,Bus.Environment,.01f),$"{k} plays");
            yield return null;
        }
        foreach(var (file,keys) in Uses)
        {
            var code=System.IO.File.ReadAllText("Assets/Scripts/"+file+".cs");
            Ok(keys.All(k=>code.Contains("\""+k+"\"")) && !code.Contains("Play(\"Stone\"") && !code.Contains("Play(\"Door\"") && !code.Contains("Play(\"Portcullis\""),file+" plays its own sounds, none borrowed");
        }
        // Progression cues through the systems' own events.
        done=PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","");rep=PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation",0).ToString();
        GuildStanding.ResetStanding();heard.Clear();
        GuildStanding.Award("refine-check",50,"check");yield return null;
        Ok(heard.Contains("Promotion"),"a guild promotion plays Promotion");
        heard.Clear();Raise(typeof(GuildContracts),"Paid",new object[]{null});yield return null;
        Ok(heard.Contains("ContractSealed"),"a paid contract plays ContractSealed");
        heard.Clear();Raise(typeof(AbilityMastery),"LevelRaised","arcane_bolt",2);yield return null;
        Ok(heard.Contains("Mastery"),"a mastery rise plays Mastery");
    }
}
