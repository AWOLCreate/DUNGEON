using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// RR-004 in play, on a scratch character: a new character arriving at camp is led through the mirror, the starting
// kits and the Armory, then the objective line walks the first loop (set out, carve and loot, extract, turn in) and
// hides after the first turn-in; the setting turns it off.
//   -executeMethod FirstStepsCheck.Run   prints "FIRST results N checks, M failures"
[InitializeOnLoad]
public static class FirstStepsCheck
{
    const string Key="Dungeon.FirstStepsCheck",Store="Dungeon.FirstStepsCheck.Skills";
    static int count,errors;
    static IEnumerator<object> job;
    static string was,guildWas;
    static FirstStepsCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("FIRST FAIL "+what);}else Debug.Log("FIRST ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null)
        {
            was=CharacterSkills.StorageKey;CharacterSkills.UseStore(Store);guildWas=GuildStanding.StorageKey;GuildStanding.StorageKey="Dungeon.FirstStepsCheck.Guild";GuildStanding.ResetStanding();
            CharacterSkills.ResetCharacter();StartingArmory.Forget();ThiefLedger.Reset();FirstSteps.Reset();
            StartingArmory.Enabled=true;FirstSteps.ForceSetup=true;
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        CharacterSkills.ResetCharacter();StartingArmory.Forget();ThiefLedger.Reset();FirstSteps.Reset();
        CharacterSkills.UseStore(was);GuildStanding.StorageKey=guildWas;FirstSteps.ForceSetup=false;GameSettings.Objectives=true;
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"FIRST results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerable<object> Until(Func<bool> done,float s=30){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end && !done();)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in Until(()=>DungeonParty.Local<SkillsPanel>()))yield return null;
        var mirror=AppearanceMirror.Live;
        foreach(var _ in Until(()=>mirror && mirror.IsOpen,8))yield return null;
        Ok(mirror && mirror.IsOpen,"a new character is shown the mirror first");
        bool Seated()=>DungeonParty.Local<PlayerAttack>().TryGetComponent<CampfireSeat>(out var s) && s.Index>=0;
        Ok(Seated(),"already seated at the camp fire");
        Ok(FirstSteps.Objective().StartsWith("Choose a starting kit"),"the line names the next step: "+FirstSteps.Objective());
        if(mirror)mirror.Cancel();
        var skills=DungeonParty.Local<SkillsPanel>();
        foreach(var _ in Until(()=>skills.IsOpen,6))yield return null;
        Ok(skills.IsOpen,"then the starting kits open (the Skills menu)");
        Ok(Seated(),"still seated");
        var bag=DungeonParty.Local<Inventory>();
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out var said) && FirstSteps.Objective().StartsWith("Pick your gear"),$"a kit chosen, the Armory is next ({said}): "+FirstSteps.Objective());
        Ok(StartingArmory.Claim(StartingArmory.Suggest(StartingPreset.Knight),bag,out var took),"the Armory is claimed: "+took);
        Ok(Seated(),"and through the Armory");
        skills.Toggle();
        foreach(var _ in Wait(.3f))yield return null;
        Ok(!Seated() && !FirstSteps.SettingUp,"when it is done the player stands up");
        Ok(FirstSteps.Objective().StartsWith("Go to the expedition table"),"then: "+FirstSteps.Objective());
        Ok(FirstSteps.Hint().Contains("W A S D") && FirstSteps.Hint().Contains("expedition table"),"with the keys it needs underneath: "+FirstSteps.Hint());
        SceneManager.LoadScene("DungeonScene");
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name=="DungeonScene" && DungeonParty.Local<Inventory>(),60))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(FirstSteps.Reached==FirstSteps.Stage.Carve && FirstSteps.Objective().StartsWith("Fell a creature"),"in Kista: "+FirstSteps.Objective());
        Ok(FirstSteps.Hint().Contains("Left mouse") && FirstSteps.Hint().Contains("guards") && FirstSteps.Hint().Contains("Press E on a fallen creature"),"and the fighting and carving keys: "+FirstSteps.Hint());
        bag=DungeonParty.Local<Inventory>();
        bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Dagger").Create());
        foreach(var _ in Wait(.3f))yield return null;
        Ok(FirstSteps.Reached==FirstSteps.Stage.Extract && FirstSteps.Objective().StartsWith("Find the way out"),"something taken, now: "+FirstSteps.Objective());
        Ok(FirstSteps.Hint().Contains("Return to Camp"),"and how to leave: "+FirstSteps.Hint());
        SceneManager.LoadScene("CampScene");
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name=="CampScene" && DungeonParty.Local<Inventory>(),60))yield return null;
        foreach(var _ in Wait(1))yield return null;
        Ok(FirstSteps.Reached==FirstSteps.Stage.Guild && FirstSteps.Objective().Contains("guild"),"back at camp: "+FirstSteps.Objective());
        FirstSteps.TurnedIn();
        Ok(FirstSteps.Reached==FirstSteps.Stage.Done && !FirstSteps.Showing,"after the first turn-in the line is gone");
        FirstSteps.Reset();
        GameSettings.Objectives=false;
        Ok(!FirstSteps.Showing,"and the setting turns it off");
        GameSettings.Objectives=true;
        // A character with a campaign behind them is not walked through it.
        FirstSteps.Reset();PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",50);
        Ok(!FirstSteps.Showing && FirstSteps.Reached==FirstSteps.Stage.Done,"a veteran character sees no first-loop line");
        GuildStanding.ResetStanding();
    }
}
