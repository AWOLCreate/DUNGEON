using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The local character's starting preset, learned abilities and four equipped slots.
// Kept in PlayerPrefs until the game has a save system; learned skills survive death.
public static class CharacterSkills
{
    public const int Slots=4;
    static string key="Dungeon.Character.Skills";
    // Tests point this elsewhere so they never touch the real character.
    public static string StorageKey {get=>key;set{key=value;record=null;}}
    static string Key=>key;
    [System.Serializable] sealed class Record { public StartingPreset preset; public List<string> learned=new(); public string[] loadout=new string[Slots]; }
    static Record record;
    public static event System.Action Changed;
    static Record Data
    {
        get
        {
            if(record!=null)return record;
            string json=PlayerPrefs.GetString(Key,"");
            record=string.IsNullOrEmpty(json)?new Record():JsonUtility.FromJson<Record>(json)??new Record();
            if(record.loadout==null || record.loadout.Length!=Slots)System.Array.Resize(ref record.loadout,Slots);
            record.learned.RemoveAll(id=>AbilityLibrary.Get(id)==null);
            for(int i=0;i<Slots;i++)if(!Knows(record.loadout[i]))record.loadout[i]=null;
            return record;
        }
    }
    static void Save()
    {
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
    public static StartingPreset Preset=>Data.preset;
    public static bool Knows(string id)=>!string.IsNullOrEmpty(id) && (record??Data).learned.Contains(id);
    public static string Slot(int index)=>index>=0 && index<Slots?Data.loadout[index]:null;
    // Loadouts change only away from the dungeon, so there is no swapping mid-fight.
    public static bool CanChangeLoadout=>SceneManager.GetActiveScene().name!="DungeonScene";

    // Once per character: a second choice is refused, so presets cannot be farmed for gear or abilities.
    public static bool ChoosePreset(StartingPreset preset,Inventory bag,out string message)
    {
        message="";
        if(preset==StartingPreset.None){message="Choose a preset.";return false;}
        if(Data.preset!=StartingPreset.None){message="This character already chose "+Data.preset+".";return false;}
        Data.preset=preset;
        string start=AbilityLibrary.StartingAbility(preset);
        if(!Data.learned.Contains(start))Data.learned.Add(start);
        Data.loadout[0]=start;
        var granted=new List<string>();
        if(bag)
            foreach(var path in StartingGear(preset))
                if(Resources.Load<ItemDefinition>(path) is ItemDefinition def && bag.AddItem(def.Create()))granted.Add(def.displayName);
        Save();
        message=$"{preset} chosen. Learned {AbilityLibrary.Get(start).displayName}"+(granted.Count>0?"; received "+string.Join(", ",granted):"")+".";
        return true;
    }
    // Only gear that exists as a game item is granted. Staff, mace, holy symbol and robes are not built yet.
    public static IEnumerable<string> StartingGear(StartingPreset preset)
    {
        if(preset==StartingPreset.Knight){yield return "Loadout/Wayfarer";yield return "Loadout/Ward";}
    }
    public static bool Learn(string id,out string message)
    {
        var a=AbilityLibrary.Get(id);
        message="";
        if(a==null){message="Unknown ability.";return false;}
        if(a.unavailable!=null){message=a.unavailable;return false;}
        if(Knows(id)){message="Already learned.";return false;}
        Data.learned.Add(id);
        for(int i=0;i<Slots;i++)if(Data.loadout[i]==null){Data.loadout[i]=id;break;}
        Save();
        message="Learned "+a.displayName+".";
        return true;
    }
    public static bool Purchase(string id,Inventory bag,out string message)
    {
        var a=AbilityLibrary.Get(id);
        message="";
        if(a==null || !bag){message="Nothing to buy.";return false;}
        if(SceneManager.GetActiveScene().name!="GuildScene"){message="Abilities are taught at the guild.";return false;}
        if(Knows(id)){message="Already learned.";return false;}
        if(a.unavailable!=null){message=a.unavailable;return false;}
        if(bag.gold<a.price){message=$"Needs {a.price} gold.";return false;}
        if(!bag.SpendGold(a.price)){message="Payment refused.";return false;}
        return Learn(id,out message);
    }
    public static bool Equip(int slot,string id,out string message)
    {
        message="";
        if(!CanChangeLoadout){message="Change abilities at camp or the guild.";return false;}
        if(slot<0 || slot>=Slots){message="No such slot.";return false;}
        if(id!=null && !Knows(id)){message="Not learned.";return false;}
        for(int i=0;i<Slots;i++)if(id!=null && Data.loadout[i]==id)Data.loadout[i]=Data.loadout[slot];
        Data.loadout[slot]=id;
        Save();
        return true;
    }
    // Development and test only: forget the character so a preset can be chosen again.
    public static void ResetCharacter()
    {
        record=new Record();
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
