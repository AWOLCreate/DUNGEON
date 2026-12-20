using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.LowLevel;
using Object=UnityEngine.Object;

// Super-prompt sections 15-18 and 51B: casting reliability.
//   Unity -batchmode -executeMethod CastCheck.Baseline      TryCast called from inside the frame, as a key press is
//   Unity -batchmode -executeMethod CastCheck.Reliability   100 key presses at 30, 60, 120 and 240 frames a second
//   Unity -batchmode -executeMethod CastCheck.Spells        every ability, pressed once through its key
//   Unity -batchmode -executeMethod CastCheck.Boundaries    taps, holds, buffer, cooldown and mana edges, pause, menus, gear, death
// The trial's steps run at the head of the frame's Update phase (a player-loop system), which is where a key press is
// seen: before AbilityCaster.Update and CombatController.Update of the same frame. Trials stepped from
// EditorApplication.update sit outside the frame and do not show the same timing.
[InitializeOnLoad]
public static partial class CastCheck
{
    const string Key="Cast.batch", Store="Dungeon.Character.Skills.Test.Cast";
    static IEnumerator job;
    static int count,errors;
    static bool hooked;
    static CastCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"CAST PASS ":"CAST FAIL ")+label);}
    static void Note(string text)=>Debug.Log("CAST note "+text);
    static void Finish()
    {
        Hook(false);
        Time.captureFramerate=0;
        AbilityBindings.SimClear();
        InputEnd();
        if(installed){CastingContext.Resolve=priorResolve;installed=false;}
        if(SettingsMenu.Live && SettingsMenu.Live.Open)SettingsMenu.Live.Show(false);
        Debug.Log($"CAST results {count} checks, {errors} failures");
        CharacterSkills.ResetCharacter();
        CharacterSkills.StorageKey="Dungeon.Character.Skills";
        AbilityCaster.AnyScene=false;
        SessionState.SetString(Key,"");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    public static void Baseline()=>Begin("baseline");
    public static void Reliability()=>Begin("reliability");
    public static void Spells()=>Begin("spells");
    public static void Boundaries()=>Begin("boundaries");
    public static void Look()=>Begin("look");
    public static void Sound()=>Begin("sound");
    public static void Delivery()=>Begin("delivery");
    public static void Policies()=>Begin("policies");
    public static void Conduits()=>Begin("conduits");
    public static void Scene()=>Begin("scene");

    static void Hook(bool on)
    {
        var loop=PlayerLoop.GetCurrentPlayerLoop();
        for(int i=0;i<loop.subSystemList.Length;i++)
        {
            if(loop.subSystemList[i].type!=typeof(UnityEngine.PlayerLoop.Update))continue;
            var subs=loop.subSystemList[i].subSystemList.Where(s=>s.type!=typeof(CastCheck)).ToList();
            if(on)subs.Insert(0,new PlayerLoopSystem{type=typeof(CastCheck),updateDelegate=InFrame});
            loop.subSystemList[i].subSystemList=subs.ToArray();
        }
        PlayerLoop.SetPlayerLoop(loop);
        hooked=on;
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(Time.time<.55f && !hooked)return;
        if(!hooked){count=errors=0;job=null;Hook(true);}
        if(Time.realtimeSinceStartup>limit && limit>0){Debug.LogError("CAST FAIL timed out");errors++;Finish();}
    }
    static float limit;
    static void InFrame()
    {
        if(!hooked || !EditorApplication.isPlaying)return;
        try
        {
            if(job==null)
            {
                limit=Time.realtimeSinceStartup+1200;
                job=SessionState.GetString(Key,"") switch {"baseline"=>BaselineRun(),"traits"=>TraitsRun(),"exotic"=>ExoticRun(),"reliability"=>ReliabilityRun(),"spells"=>SpellsRun(),"boundaries"=>BoundariesRun(),"look"=>LookRun(),"sound"=>SoundRun(),"sounddevice"=>SoundDeviceRun(),"policies"=>PoliciesRun(),"conduits"=>ConduitsRun(),"scene"=>SceneRun(),"input"=>InputRun(),"evidence"=>EvidenceRun(),"delivery"=>DeliveryRun(),_=>Nothing()};
            }
            Pins();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        job=null;
        Finish();
    }
    static IEnumerator Nothing(){yield break;}

    // The surface that existed before this pass (TryCast, Pending, Casts, LastResult), called from inside the frame.
    // No creature is awake, nothing strikes the caster: every one of these casts is valid and should complete.
    static IEnumerator BaselineRun()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var caster=p.GetComponent<AbilityCaster>();
        var combat=p.GetComponent<CombatController>();
        var hp=p.GetComponent<Health>();
        var bag=p.GetComponent<Inventory>();
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        StartingArmory.Enabled=false;
        CharacterSkills.ChoosePreset(StartingPreset.Mage,bag,out _);
        foreach(var id in new[]{"arcane_bolt","frost_nova","phantom_step","iron_guard"})CharacterSkills.Learn(id,out _);
        for(int i=0;i<30;i++)yield return null;
        hp.ConfigureState(9000,9000,false);
        foreach(int rate in new[]{30,60,120,240})
        {
            Time.captureFramerate=rate;
            for(int i=0;i<10;i++)yield return null;
            foreach(var id in new[]{"arcane_bolt","frost_nova","phantom_step","iron_guard"})
            {
                var a=AbilityLibrary.Get(id);
                CharacterSkills.Equip(0,id,out _);
                int started=0,completed=0,interrupted=0,other=0;
                for(int n=0;n<25;n++)
                {
                    caster.ResetCooldowns();combat.RefillReserves();
                    for(float end=Time.time+.5f;Time.time<end && !combat.CanCast;)yield return null;
                    yield return null;
                    int done=caster.Casts;
                    if(!caster.TryCast(0)){other++;Note($"{id} at {rate}: not started ({caster.LastResult})");continue;}
                    started++;
                    for(float end=Time.time+a.castTime+1;Time.time<end && caster.Pending!=null;)yield return null;
                    if(caster.Casts>done)completed++;
                    else if(caster.LastResult=="Cast interrupted")interrupted++;
                    else other++;
                    for(float end=Time.time+a.recovery+.15f;Time.time<end;)yield return null;
                }
                Ok(completed==started && started==25,$"baseline {rate} fps {id} (cast {a.castTime}s): pressed 25, started {started}, completed {completed}, 'Cast interrupted' {interrupted}, other {other}");
            }
        }
    }
}
