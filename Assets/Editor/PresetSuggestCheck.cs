using System.Linq;
using UnityEditor;
using UnityEngine;

// QA H2: with the Starting Armory on, a preset only suggests. Choosing one teaches no ability, so the Armory's
// starting-skill picker shows; without the Armory (older characters, tests) the preset still teaches its ability.
//   -executeMethod PresetSuggestCheck.Run   prints "SUGGEST results N checks, M failures"
public static class PresetSuggestCheck
{
    static int count,errors;
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("SUGGEST FAIL "+what);}else Debug.Log("SUGGEST ok "+what);}
    public static void Run()
    {
        string was=CharacterSkills.StorageKey;bool armory=StartingArmory.Enabled;
        try
        {
            foreach(var p in new[]{StartingPreset.Knight,StartingPreset.Mage,StartingPreset.Priest,StartingPreset.Thief})
            {
                CharacterSkills.UseStore("Dungeon.SuggestCheck."+p);CharacterSkills.ResetCharacter();StartingArmory.Forget();ThiefLedger.Reset();
                StartingArmory.Enabled=true;
                bool chose=CharacterSkills.ChoosePreset(p,null,out var said);
                bool none=AbilityLibrary.All.All(a=>!CharacterSkills.Knows(a.id));
                Ok(chose && none && CharacterSkills.Preset==p && !StartingArmory.Claimed,$"{p}: the preset teaches nothing, the Armory picks the skill ({said})");
                Ok(!CharacterSkills.Knows("ambush"),$"{p}: Ambush is not handed out");
                var kit=StartingArmory.Suggest(p);
                Ok(string.IsNullOrEmpty(kit.skill) || StartingArmory.Skills.Any(a=>a.id==kit.skill),$"{p}: the suggested skill ({kit.skill??"none"}) is one the picker offers");
                CharacterSkills.ResetCharacter();StartingArmory.Forget();ThiefLedger.Reset();
                StartingArmory.Enabled=false;
                CharacterSkills.ChoosePreset(p,null,out _);
                Ok(CharacterSkills.Knows(AbilityLibrary.StartingAbility(p)),$"{p}: without the Armory the preset still teaches {AbilityLibrary.StartingAbility(p)}");
                CharacterSkills.ResetCharacter();StartingArmory.Forget();ThiefLedger.Reset();
            }
        }
        finally{StartingArmory.Enabled=armory;CharacterSkills.UseStore(was);}
        Debug.Log($"SUGGEST results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
}
