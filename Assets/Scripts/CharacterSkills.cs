using System.Collections.Generic;
using System.Linq;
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
    public const string ProductionKey="Dungeon.Character.Skills", SandboxKey="Dungeon.Character.Skills.Sandbox";
    public static bool Sandbox=>key==SandboxKey;
    // Switches which character the game reads and tells everything that shows it.
    public static void UseStore(string store){StorageKey=store;Changed?.Invoke();}
    static string Key=>key;
    [System.Serializable] sealed class Record
    {
        public StartingPreset preset; public string name=""; public List<string> learned=new(); public string[] loadout=new string[Slots];
        // Points allocated to each attribute above its base, points not yet spent, points ever earned,
        // and the campaigns already rewarded so a reward cannot be claimed twice.
        public int[] attributes=new int[CharacterStats.Count]; public int unspent, earned; public List<string> rewarded=new();
    }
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
            if(record.attributes==null || record.attributes.Length!=CharacterStats.Count)System.Array.Resize(ref record.attributes,CharacterStats.Count);
            record.rewarded??=new();
            for(int i=0;i<record.attributes.Length;i++)record.attributes[i]=Mathf.Max(0,record.attributes[i]);
            record.unspent=Mathf.Clamp(record.unspent,0,Mathf.Max(0,record.earned-record.attributes.Sum()));
            record.learned.RemoveAll(id=>AbilityLibrary.Get(id)==null);
            for(int i=0;i<Slots;i++)if(!Knows(record.loadout[i]))record.loadout[i]=null;
            // Older characters chose a preset before starting points existed: they get them once.
            if(record.preset!=StartingPreset.None && !record.rewarded.Contains(StartToken)){record.rewarded.Add(StartToken);record.unspent+=CharacterProgress.StartPoints;record.earned+=CharacterProgress.StartPoints;}
            return record;
        }
    }
    static void Save()
    {
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
    const string StartToken="start-points";
    public static StartingPreset Preset=>Data.preset;
    // The character's own name: kept with the character, shown in the Character tab and to the party.
    public const int NameLimit=18;
    public static string Name=>string.IsNullOrWhiteSpace(Data.name)?"Delver":Data.name;
    public static bool Named=>!string.IsNullOrWhiteSpace(Data.name);
    public static bool Rename(string value,out string message)
    {
        value=new string((value??"").Where(c=>char.IsLetterOrDigit(c) || c==' ' || c=='-' || c=='\'').ToArray()).Trim();
        if(value.Length>NameLimit)value=value.Substring(0,NameLimit).Trim();
        if(value.Length<2){message="A name needs at least two letters.";return false;}
        if(value==Data.name){message="";return true;}
        Data.name=value;Save();
        message="Named "+value+".";
        return true;
    }
    public static bool Knows(string id)=>!string.IsNullOrEmpty(id) && (record??Data).learned.Contains(id);
    public static string Slot(int index)=>index>=0 && index<Slots?Data.loadout[index]:null;
    // Loadouts change only away from the dungeon, so there is no swapping mid-fight.
    public static bool CanChangeLoadout=>SceneManager.GetActiveScene().name!="DungeonScene" || Cheats.On;

    // Once per character: a second choice is refused, so presets cannot be farmed for gear or abilities.
    public static bool ChoosePreset(StartingPreset preset,Inventory bag,out string message)
    {
        message="";
        if(preset==StartingPreset.None){message="Choose a preset.";return false;}
        if(Data.preset!=StartingPreset.None){message="This character already chose "+Data.preset+".";return false;}
        Data.preset=preset;
        ThiefLedger.Start(preset);
        if(!Data.rewarded.Contains(StartToken)){Data.rewarded.Add(StartToken);Data.unspent+=CharacterProgress.StartPoints;Data.earned+=CharacterProgress.StartPoints;}
        string start=AbilityLibrary.StartingAbility(preset);
        // QA H2 (spec 30, 37, 59.10): with the Starting Armory the preset only suggests. The starting skill is picked there
        // with the kit, so a Knight who leaves the shield behind does not keep Shield Bash. Without the Armory it is taught.
        bool teach=!StartingArmory.Enabled || DungeonParty.Guest;
        if(teach){if(!Data.learned.Contains(start))Data.learned.Add(start);Data.loadout[0]=start;}
        // A guest's pack is kept by the host, which hands over the gear when asked.
        var granted=new List<string>();
        bool asked=bag && DungeonParty.Guest;
        if(asked)DungeonParty.AskForKit(preset);
        // With the Starting Armory the preset only suggests a kit; the gear is chosen there (StartingArmory).
        else if(StartingArmory.Enabled)StartingArmory.Begin();
        else if(bag)granted=GrantStartingGear(preset,bag);
        Save();
        message=$"{preset} chosen."+(teach?$" Learned {AbilityLibrary.Get(start).displayName}":" Pick your kit and starting skill in the Armory")+(granted.Count>0?"; received "+string.Join(", ",granted)+"; "+CharacterProgress.StartPoints+" attribute points to spend":asked?"; your gear is on its way":"")+".";
        return true;
    }
    public static List<string> GrantStartingGear(StartingPreset preset,Inventory bag)
    {
        var granted=new List<string>();
        foreach(var path in StartingGear(preset))
            if(Resources.Load<ItemDefinition>(path) is ItemDefinition def && bag.AddItem(def.Create(def.stackLimit>1?Mathf.Min(def.stackLimit,3):1)))
            {
                granted.Add(def.displayName);
                // Worn at once where the slot is free, so a new character is not sent out bare.
                int at=bag.items.FindLastIndex(i=>i.definition==def && !i.equipped);
                if(at>=0)bag.Outfit(at);
            }
        return granted;
    }
    // Each preset starts with its own weapon and garment (Art/PhaseVIII/startgear.py).
    public static IEnumerable<string> StartingGear(StartingPreset preset)
    {
        if(preset==StartingPreset.Knight){yield return "Loadout/Wayfarer";yield return "Loadout/Ward";yield return "Loadout/Hauberk";}
        if(preset==StartingPreset.Mage){yield return "Loadout/Staff";yield return "Loadout/Robe";}
        if(preset==StartingPreset.Priest){yield return "Loadout/Mace";yield return "Loadout/Symbol";yield return "Loadout/Vestment";}
        if(preset==StartingPreset.Thief){yield return "Loadout/Dagger";yield return "Loadout/ThiefLeathers";yield return "Loadout/SmokeBomb";yield return "Loadout/Lockpicks";yield return "Loadout/Caltrops";}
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
        FxBody.Learned(a);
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
        if(!a.lectern){message="The lectern does not teach "+a.displayName+": it is learned only from a Skill Shard.";return false;}
        if(GuildStanding.Current<a.rank){message=$"The lectern teaches {a.displayName} from guild rank {a.rank}.";return false;}
        if(bag.gold<a.price){message=$"Needs {a.price} gold.";return false;}
        // A guest pays the host first and learns when the receipt comes back.
        if(DungeonParty.Guest)return DungeonParty.Ask("learn",AbilityCaster.IndexOf(a),out message);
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
    public static int AttributeRecord(int index)=>index>=0 && index<Data.attributes.Length?Data.attributes[index]:0;
    public static int UnspentPoints=>Data.unspent;
    public static int EarnedPoints=>Data.earned;
    // Once per campaign token: a successful campaign grants its points a single time, whatever is replayed.
    public static bool AwardCampaign(string token,int points,out string message)
    {
        message="";
        if(string.IsNullOrEmpty(token) || points<=0){message="No reward.";return false;}
        if(Data.rewarded.Contains(token)){message="This campaign was already rewarded.";return false;}
        Data.rewarded.Add(token);
        if(Data.rewarded.Count>200)Data.rewarded.RemoveAt(0);
        ThiefLedger.Grant(ThiefLedger.CampaignRenown);
        Data.unspent+=points;Data.earned+=points;
        Save();
        message=$"Campaign complete: {points} attribute points to spend.";
        return true;
    }
    // Applies a whole planned allocation at once, or nothing.
    public static bool Allocate(int[] add,out string message)
    {
        message="";
        if(add==null || add.Length!=CharacterStats.Count || add.Any(n=>n<0)){message="Invalid allocation.";return false;}
        int total=add.Sum();
        if(total==0){message="Nothing to confirm.";return false;}
        if(total>Data.unspent){message="Not enough points.";return false;}
        for(int i=0;i<add.Length;i++)Data.attributes[i]+=add[i];
        Data.unspent-=total;
        Save();
        message=$"Spent {total} point(s).";
        return true;
    }
    // Returns every allocated point to the pool; never creates points.
    public static bool Respec(Inventory bag,out string message)
    {
        message="";
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="GuildScene"){message="Attributes are redistributed at the guild.";return false;}
        int spent=Data.attributes.Sum();
        if(spent==0){message="No points are allocated.";return false;}
        if(DungeonParty.Guest)
        {
            if(!bag || bag.gold<CharacterProgress.RespecPrice){message=$"Needs {CharacterProgress.RespecPrice} gold.";return false;}
            return DungeonParty.Ask("respec",0,out message);
        }
        if(!bag || !bag.SpendGold(CharacterProgress.RespecPrice)){message=$"Needs {CharacterProgress.RespecPrice} gold.";return false;}
        return RespecPaid(out message);
    }
    // The gold has been taken (here, or by the host for a guest): give the points back.
    public static bool RespecPaid(out string message)
    {
        int spent=Data.attributes.Sum();
        for(int i=0;i<Data.attributes.Length;i++)Data.attributes[i]=0;
        Data.unspent+=spent;
        Save();
        message=$"Attributes reset; {spent} point(s) to spend again.";
        return true;
    }
    // Development and test only: forget the character so a preset can be chosen again.
    public static void ResetCharacter()
    {
        foreach(var a in AbilityLibrary.All)AbilityMastery.Forget(a.id);
        record=new Record();
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}

// Attribute points: earned by finishing quota campaigns, allocated in the Character tab, redistributed at the guild.
public static partial class CharacterProgress
{
    public const int CampaignReward=2, StartPoints=3;
    public static int RespecPrice=>CombatTuning.Live.respecPrice;
    public static int Allocated(int attribute)=>CharacterSkills.AttributeRecord(attribute);
    public static int Unspent=>CharacterSkills.UnspentPoints;
    public static int Earned=>CharacterSkills.EarnedPoints;
}
