using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Starting Armory (progression spec sections 30, 35 to 37 and 53): a new character picks a starting kit from the
// common starter catalogue with a budget of credits, which are not gold and never become gold, and may explicitly pick
// one basic starting skill. Gear never teaches anything. The kit is granted once per character; a second claim, a
// reload, a scene change, a death or a repeated confirmation grants nothing.
public static class StartingArmory
{
    // While false, presets hand out their fixed gear as before.
    public static bool Enabled=true;
    // Credits for the kit; configurable (section 35).
    public static int Budget=75;
    // How many of a stacking item one purchase gives.
    public static int Bundle(ItemDefinition d)=>!d || d.stackLimit<=1?1:d.category==ItemKind.Material?Mathf.Min(d.stackLimit,20):Mathf.Min(d.stackLimit,3);
    // Basic skills a new character may start with (section 37); ids that do not exist yet are left out.
    public static readonly string[] SkillChoices={"power_strike","quickstep","phantom_step","shield_bash","arcane_bolt","minor_heal","healing_light","second_wind","basic_identify"};
    public static IEnumerable<AbilityDefinition> Skills=>SkillChoices.Select(AbilityLibrary.Get).Where(a=>a!=null && a.unavailable==null).GroupBy(a=>a.id).Select(g=>g.First());

    static ItemDefinition[] offered;
    public static IReadOnlyList<ItemDefinition> Offered=>offered??=Resources.LoadAll<ItemDefinition>("Armory")
        .Concat(Resources.LoadAll<ItemDefinition>("Loadout").Where(d=>d.InArmory))
        .Where(d=>d.InArmory).GroupBy(d=>d.name).Select(g=>g.First())
        .OrderBy(d=>d.category==ItemKind.Weapon?0:d.slot==GearSlot.OffHand?1:d.category==ItemKind.Armor?2:3)
        .ThenBy(d=>d.outfit).ThenBy(d=>d.slot).ThenBy(d=>d.starterCost).ToArray();
    public static ItemDefinition Find(string name)=>Offered.FirstOrDefault(d=>d.name==name);
    public static IEnumerable<string> Outfits=>Offered.Where(d=>!string.IsNullOrEmpty(d.outfit)).Select(d=>d.outfit).Distinct();
    public static IEnumerable<ItemDefinition> Outfit(string key)=>Offered.Where(d=>d.outfit==key);

    [System.Serializable] public sealed class Kit
    {
        public List<string> items=new();
        public string skill;
        public IEnumerable<ItemDefinition> Items=>items.Select(Find).Where(d=>d);
        public int Cost=>Items.Sum(d=>d.starterCost);
        public int Left=>Budget-Cost;
        public float Weight=>Items.Sum(d=>d.weight*Bundle(d));
        public ItemDefinition MainHand=>Items.FirstOrDefault(d=>d.slot==GearSlot.MainHand);
        public ItemDefinition OffHand=>Items.FirstOrDefault(d=>d.slot==GearSlot.OffHand);
        public ItemDefinition Worn(GearSlot slot)=>Items.FirstOrDefault(d=>d.category==ItemKind.Armor && d.slot==slot);
        public Kit Copy()=>new(){items=new List<string>(items),skill=skill};
    }

    // What makes a kit unacceptable, each in plain words; empty when it can be confirmed.
    public static List<string> Problems(Kit kit,float capacity)
    {
        var p=new List<string>();
        if(kit==null){p.Add("Nothing chosen.");return p;}
        foreach(var name in kit.items)if(!Find(name))p.Add($"{name} is not offered in the Armory.");
        var items=kit.Items.ToList();
        if(kit.Cost>Budget)p.Add($"Over budget by {kit.Cost-Budget} credits.");
        var weapons=items.Where(d=>d.slot==GearSlot.MainHand).ToList();
        if(weapons.Count>2)p.Add("At most two weapons: one in hand and one spare.");
        if(weapons.GroupBy(d=>d.name).Any(g=>g.Count()>1))p.Add("The same weapon twice.");
        var off=items.Where(d=>d.slot==GearSlot.OffHand).ToList();
        if(off.Count>1)p.Add("Only one off-hand item.");
        var main=kit.MainHand;
        if(main && main.twoHanded && off.Count>0)p.Add($"{main.displayName} needs both hands, so {off[0].displayName} cannot be carried with it.");
        foreach(var g in items.Where(d=>d.category==ItemKind.Armor && d.slot!=GearSlot.OffHand).GroupBy(d=>d.slot).Where(g=>g.Count()>1))
            p.Add($"Two pieces for the {g.Key.ToString().ToLowerInvariant()}: {string.Join(" and ",g.Select(d=>d.displayName))}.");
        foreach(var d in items.Where(d=>!Inventory.MeetsNeeds(d)))p.Add($"{d.displayName} needs {Needs(d)}.");
        if(kit.Weight>capacity+.001f)p.Add($"Too heavy: {kit.Weight:0.#} lb of {capacity:0.#} lb.");
        if(!string.IsNullOrEmpty(kit.skill) && !Skills.Any(a=>a.id==kit.skill))p.Add("That skill cannot be chosen at the start.");
        return p;
    }
    // Things the player should know that do not stop them (section 37: nothing unusable without saying so).
    public static List<string> Notes(Kit kit,float capacity)
    {
        var n=new List<string>();
        if(kit==null)return n;
        var a=string.IsNullOrEmpty(kit.skill)?null:AbilityLibrary.Get(kit.skill);
        var main=kit.MainHand;var off=kit.OffHand;
        if(a!=null)switch(a.requirement)
        {
            case AbilityRequirement.Shield: if(!off || off.category!=ItemKind.Armor)n.Add($"{a.displayName} needs a shield in the off hand.");break;
            case AbilityRequirement.MeleeWeapon: if(!main || main.weapon==WeaponClass.Bow)n.Add($"{a.displayName} needs a melee weapon in hand.");break;
            case AbilityRequirement.FreeHand: if(!CastPose.HandFree(main,off))n.Add($"{a.displayName} needs a free hand or a catalyst; {main?.displayName} and {off?.displayName} fill both.");break;
        }
        if(main && main.weapon==WeaponClass.Bow && !kit.Items.Any(d=>d.id==main.ammo))n.Add($"{main.displayName} comes with 10 arrows; buy more for 5 credits.");
        if(!main)n.Add("No weapon: you start with your fists.");
        if(kit.Weight>capacity*.9f && kit.Weight<=capacity)n.Add("Nearly at your carry limit before any loot.");
        if(kit.Left>0)n.Add($"{kit.Left} credits unspent. They are not kept and do not become gold.");
        return n;
    }
    static string Needs(ItemDefinition d)=>string.Join(" and ",new[]{d.needStrength>0?$"{d.needStrength} Strength":null,d.needDexterity>0?$"{d.needDexterity} Dexterity":null}.Where(s=>s!=null));

    // A suggested kit for each preset (presets only suggest; section 30).
    public static Kit Suggest(StartingPreset preset)=>preset switch {
        StartingPreset.Knight=>new Kit{items=new(){"ArmoryIronSword","ArmoryWoodenShield","ArmoryChainmailChest","ArmoryChainmailHead","ArmoryTravelerLegs","ArmoryTravelerFeet"},skill="shield_bash"},
        StartingPreset.Mage=>new Kit{items=new(){"ArmoryApprenticeStaff","ArmoryApprenticeChest","ArmoryApprenticeLegs","ArmoryApprenticeFeet","ArmoryApprenticeHands","ArmoryIronDagger"},skill="arcane_bolt"},
        StartingPreset.Priest=>new Kit{items=new(){"ArmoryPilgrimScepter","ArmoryWoodenShield","ArmoryPaddedChest","ArmoryPaddedLegs","ArmoryPaddedHead","ArmoryTravelerFeet"},skill="healing_light"},
        StartingPreset.Thief=>new Kit{items=new(){"ArmoryIronDagger","ArmoryLeatherChest","ArmoryLeatherHands","ArmoryLeatherFeet","ArmoryLeatherLegs","SmokeBomb","Lockpicks","Caltrops","ArmoryWoodenBow","Arrow"},skill=null},
        _=>new Kit()};

    // Claim state, kept beside the character (CharacterSkills.StorageKey) so a test character and the real one never mix.
    [System.Serializable] sealed class Record{public bool claimed;public Kit kit;public string when;}
    static string Key=>CharacterSkills.StorageKey+".Armory";
    static Record Load()=>PlayerPrefs.HasKey(Key)?JsonUtility.FromJson<Record>(PlayerPrefs.GetString(Key))??new Record():new Record();
    // A character made before the Armory, who already chose a preset, was handed that preset's kit: it counts as claimed.
    public static bool Claimed=>Load().claimed || CharacterSkills.Preset!=StartingPreset.None && !PlayerPrefs.HasKey(Key) && Legacy;
    // True for a character whose preset predates the Armory (set when a preset is chosen while the Armory is off).
    static bool Legacy=>!Enabled || PlayerPrefs.GetInt(CharacterSkills.StorageKey+".ArmoryLegacy",1)==1;
    // Called when a new character chooses how to start (a preset can be chosen only once): the Armory opens for them.
    public static void Begin(){PlayerPrefs.DeleteKey(Key);PlayerPrefs.SetInt(CharacterSkills.StorageKey+".ArmoryLegacy",0);PlayerPrefs.Save();}
    public static Kit ClaimedKit=>Load().kit;
    // Development and test only.
    public static void Forget(){PlayerPrefs.DeleteKey(Key);PlayerPrefs.DeleteKey(CharacterSkills.StorageKey+".ArmoryLegacy");PlayerPrefs.Save();}

    // ---- The first day's gear, handed out again after a death in the dungeon (DeathRules.startingGear). ----
    // Exactly the kit this character took, new and worn as it was handed over; for a character from before the Armory, the
    // preset's own. Nothing while the kit is still waiting to be chosen. The guild pays nothing for a kit handed out again,
    // or dying over and over would be a way to pay a quota.
    public static List<LootItemData> DayOneGear()
    {
        if(Enabled && !Claimed)return new List<LootItemData>();
        var kit=ClaimedKit;
        if(PlayerPrefs.HasKey(Key) && kit!=null)
        {
            var list=kit.Items.Select(d=>(d,Bundle(d))).ToList();
            if(Quiver(kit) is ItemDefinition arrows)list.Add((arrows,10));
            return Handed(list);
        }
        return PresetGear(CharacterSkills.Preset);
    }
    public static List<LootItemData> PresetGear(StartingPreset preset)=>Handed(CharacterSkills.StartingGear(preset)
        .Select(p=>Resources.Load<ItemDefinition>(p)).Where(d=>d).Select(d=>(d,d.stackLimit>1?Mathf.Min(d.stackLimit,3):1)));
    // Worn as Claim puts it on: the first weapon in the hand and the second carried, then the off hand and the armour.
    static List<LootItemData> Handed(IEnumerable<(ItemDefinition d,int count)> gear)
    {
        var list=new List<LootItemData>();var full=new HashSet<GearSlot>();bool both=false;
        foreach(var (d,count) in gear)
        {
            var item=d.Create(count);item.value=0;list.Add(item);
            if(d.slot==GearSlot.None || count!=1 || full.Contains(d.slot))continue;
            bool main=d.slot==GearSlot.MainHand;
            if(main && (d.category!=ItemKind.Weapon || !d.moveset || !d.moveset.Valid || !d.equippedModel))continue;
            if(!main && d.category!=ItemKind.Armor && !(d.slot==GearSlot.OffHand && d.light!=LightKind.None && d.equippedModel))continue;
            if(d.slot==GearSlot.OffHand && both)continue;
            item.equipped=true;full.Add(d.slot);both|=main && d.twoHanded;
        }
        return list;
    }
    // A bow comes with a quiver of its arrows when none were bought (section 61: ranged weapons start with ammunition).
    static ItemDefinition Quiver(Kit kit)
    {
        var bow=kit.Items.FirstOrDefault(d=>d.weapon==WeaponClass.Bow && !string.IsNullOrEmpty(d.ammo));
        return bow && !kit.Items.Any(d=>d.id==bow.ammo)?Resources.LoadAll<ItemDefinition>("Loadout").FirstOrDefault(d=>d.id==bow.ammo):null;
    }

    // Section 53: validate, grant only what was chosen, equip it, learn the chosen skill, save. Once per character.
    public static bool Claim(Kit kit,Inventory bag,out string message)
    {
        message="";
        if(!Enabled){message="The Armory is closed.";return false;}
        if(!bag){message="No pack to fill.";return false;}
        if(Claimed){message="This character has already taken a starting kit.";return false;}
        if(!CharacterSkills.CanChangeLoadout){message="The Armory is at camp, not in the dungeon.";return false;}
        var problems=Problems(kit,bag.MaxWeight-bag.currentWeight);
        if(problems.Count>0){message=problems[0];return false;}
        // Claimed first, so a failure part-way can never be retried into a second kit.
        var rec=new Record{claimed=true,kit=kit.Copy(),when=System.DateTime.UtcNow.ToString("u")};
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(rec));PlayerPrefs.Save();
        var got=new List<string>();
        var spare=new List<int>();
        foreach(var d in kit.Items)
        {
            var item=d.Create(Bundle(d));item.wear=0;
            if(!bag.AddItem(item))continue;
            got.Add(Bundle(d)>1?$"{d.displayName} x{Bundle(d)}":d.displayName);
            int at=bag.items.FindLastIndex(i=>i.definition==d && !i.equipped);
            if(at<0)continue;
            // The first weapon goes in the hand and the second is carried; the off hand, then armor, are worn.
            if(d.slot==GearSlot.MainHand && bag.Gear(GearSlot.MainHand)!=null)continue;
            if(d.slot!=GearSlot.None)bag.Outfit(at);
        }
        if(Quiver(kit) is ItemDefinition quiver && bag.AddItem(quiver.Create(10)))got.Add(quiver.displayName+" x10 (with the bow)");
        var off=kit.OffHand;int oi=off?bag.items.FindLastIndex(i=>i.definition==off && !i.equipped):-1;
        if(oi>=0)bag.Equip(oi,GearSlot.OffHand);
        string learned="";
        if(!string.IsNullOrEmpty(kit.skill) && CharacterSkills.Learn(kit.skill,out _))learned=AbilityLibrary.Get(kit.skill).displayName;
        bag.Refresh();
        message=(got.Count>0?"Took "+string.Join(", ",got):"Set out with nothing but your fists")+(learned!=""?$". Learned {learned}.":".");
        return true;
    }
}
