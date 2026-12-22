using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Talents and utility skills, open to every character (Art/PhaseX/CharacterProgressionSpec.md, Parts III to VI).
// States (section 12): Undiscovered, Discovered (Locked while prerequisites are unmet, else Eligible), Learned.
// Meeting attributes never teaches anything: a talent must first be discovered from a source (guild mentors each
// campaign, manuals in dungeon chests, a preset's suggestions), then learned with a talent point.
// Prerequisites are lists: one or more attribute minimums and optional talents learned before.
// (The class keeps its old name; it began as the Thief's ledger.)
public static class ThiefLedger
{
    // Balance (early campaigns weak): a talent point every 20 renown. A new character starts with one, each finished campaign
    // gives one, and deeds (kills, backstabs, locks) fill the rest at half the old pace.
    public const int Per=20, StartRenown=20, CampaignRenown=20, Offers=3;
    public enum State {Undiscovered,Locked,Eligible,Learned}
    public readonly struct Need {public readonly CharacterStats.Attribute a;public readonly int min;public Need(CharacterStats.Attribute a,int min){this.a=a;this.min=min;}}
    public sealed class Def
    {
        public string id,branch,name,text,grants;public Need[] needs;public int ranks=1;public string[] after=new string[0];
        // A utility skill (Identify, Appraise): learned like a talent, used from the Talents screen, never on the hotbar.
        public bool skill;
        public CharacterStats.Attribute need=>needs[0].a;
        public int min=>needs[0].min;
        // A talent that teaches something the lectern holds back asks for the same guild rank, and may set its own price.
        public GuildRank rank=GuildRank.F;public int price;
        public int Price=>price>0?price:40+needs.Sum(n=>Mathf.Max(0,n.min-4))*25;
    }
    const CharacterStats.Attribute STR=CharacterStats.Attribute.Strength,DEX=CharacterStats.Attribute.Dexterity,VIT=CharacterStats.Attribute.Vitality,END=CharacterStats.Attribute.Endurance,INT=CharacterStats.Attribute.Intelligence,FTH=CharacterStats.Attribute.Faith,CON=CharacterStats.Attribute.Constitution;
    static Def D(string id,string branch,string name,int ranks,string text,params Need[] needs)=>new Def{id=id,branch=branch,name=name,ranks=ranks,text=text,needs=needs};
    static Need N(CharacterStats.Attribute a,int min)=>new(a,min);
    static Def Teach(this Def d,string ability){d.grants=ability;return d;}
    static Def After(this Def d,params string[] ids){d.after=ids;return d;}
    static Def Guild(this Def d,GuildRank rank,int price){d.rank=rank;d.price=price;return d;}
    static Def Skill(this Def d){d.skill=true;return d;}
    public static readonly Def[] Talents={
        // Shadow
        D("shadow","Shadow","Shadowed",3,"Low and in shade you are hidden: eyes reach you from 55% as far, 8% less per further rank, and your steps are half as loud. Rank 3 teaches Shadow Step.",N(DEX,5)).Teach("shadow_step"),
        D("evasion","Shadow","Slippery",3,"In light armour, 8% of blows only graze you, 6% more per further rank.",N(DEX,5)),
        // Blade
        D("backstab","Blade","Backstab",3,"A dagger blow on a creature that has not noticed you, or from behind, lands 1.8 times as hard (2.2, 2.5) and is always critical. Rank 3 teaches Ambush.",N(DEX,5)).Teach("ambush"),
        D("blade","Blade","Critical Precision",3,"Critical hits 3% more likely per rank.",N(DEX,6)),
        D("surgical","Blade","Surgical Precision",2,"Critical hits 2% more likely and 10% harder per rank.",N(DEX,5),N(INT,6)).After("blade"),
        D("venom","Blade","Venom",3,"Dagger blows poison 15% of the time, 10% more per further rank, and the poison bites harder.",N(DEX,5),N(INT,5)),
        D("swordsman","Blade","One-Handed Mastery",3,"Sword blows 6% harder per rank.",N(DEX,5)),
        D("spellblade","Blade","Spellblade",3,"Sword and dagger blows 5% harder per rank while you have more than half your mana.",N(DEX,5),N(INT,5)),
        // Larceny
        D("fingers","Larceny","Light Fingers",3,"T picks the pocket of a creature that has not noticed you, close by. Each rank, surer hands and fuller pockets.",N(DEX,5)),
        D("lockpicking","Larceny","Lockpicking",3,"Lockpicks open what wants a key. A pick snaps 34% of the time, 10% less per further rank.",N(DEX,5)),
        D("fence","Larceny","Fence's Friend",3,"What you turn in at the guild pays 5% more per rank.",N(INT,5)),
        // Traps (section 41: specialist abilities, discovered and learned like any talent; skills only assist)
        D("lightstep","Traps","Light Step",3,"Trap covers and pressure plates feel you 12 kg lighter per rank.",N(DEX,5)),
        D("sapper","Traps","Sapper",3,"Working a trap by hand goes 15% quicker per rank; at rank 3 your hands never slip on the wrong side of a mechanism.",N(DEX,5),N(INT,5)),
        D("trapper","Traps","Trapper",1,"Take a jaw trap you have made safe up into your pack, and set one yourself (Shift+Z). What a trap you set catches is yours.",N(DEX,6)).After("sapper"),
        // Might
        D("brawler","Might","Heavy Weapon Handling",3,"Weapon blows 5% harder per rank.",N(STR,6)),
        D("discipline","Might","Warrior's Discipline",3,"Martial abilities 5% stronger per rank. Rank 3 teaches Power Strike.",N(STR,5)).Teach("power_strike"),
        D("crusher","Might","Crusher",3,"Maces, hammers and axes strike 7% harder per rank.",N(STR,6)),
        D("spearman","Might","Spearman",3,"Polearms strike 6% harder per rank.",N(STR,5)),
        D("greatblade","Might","Two-Handed Mastery",3,"Greatswords strike 7% harder per rank.",N(STR,7)),
        D("holystrike","Might","Holy Strike",2,"Weapon blows 4% harder per rank, and martial abilities draw on Faith too.",N(STR,5),N(FTH,5)),
        // Guard
        D("hide","Guard","Thick Hide",3,"Blows that reach you are 5% lighter per rank.",N(VIT,6)),
        D("stout","Guard","Stout",3,"10 more health per rank.",N(VIT,5)),
        D("bulwark","Guard","Efficient Blocking",3,"While you guard, blows that get through are 8% lighter per rank. Rank 3 teaches Iron Guard.",N(STR,6)).Teach("iron_guard"),
        D("unbreakable","Guard","Unbreakable Stance",2,"While you guard, a further 6% lighter per rank.",N(STR,5),N(END,6)).After("bulwark"),
        // Faith
        D("devout","Faith","Devotion",3,"Divine abilities and healing 5% stronger per rank. Rank 3 teaches Healing Light.",N(FTH,6)).Teach("healing_light"),
        D("martyr","Faith","Martyr's Resolve",3,"Below a third of your health, blows are 10% lighter per rank.",N(FTH,6)),
        D("vigil","Faith","Vigil",2,"Divine abilities 4% stronger per rank; rank 2 teaches Divine Light.",N(FTH,5)).Teach("divine_light"),
        D("uncurse","Faith","Curse Removal",1,"A skill: lift a known curse from a carried piece (25 mana), from the Talents screen.",N(FTH,6)).Skill(),
        D("resilience","Faith","Divine Resilience",3,"8 more health per rank.",N(VIT,5),N(FTH,5)),
        // Arcane
        D("arcanist","Arcane","Spell Potency",3,"Arcane abilities 5% stronger per rank. Rank 3 teaches Fireball.",N(INT,6)).Teach("fireball"),
        D("deepwell","Arcane","Mana Reserve",3,"15 more mana per rank.",N(INT,5)),
        D("meditation","Arcane","Battle Meditation",2,"10 more mana and 10 more stamina per rank.",N(END,5),N(INT,5)),
        // Lore and treasure (archaeology)
        D("identify","Lore","Identify",1,"A skill: study one unidentified find (3 seconds, 15 mana). Intelligence and the talents below make it surer; a near miss reveals the name only.",N(INT,6)).Skill(),
        D("appraise","Lore","Appraise",1,"A skill: estimate what your pack is worth at the guild before you go back.",N(INT,5)).Skill(),
        D("artifact","Lore","Artifact Expertise",3,"Identify 12% surer per rank.",N(INT,6)).After("identify"),
        D("rapid","Lore","Rapid Analysis",2,"Identify takes a third less time per rank.",N(INT,6),N(DEX,5)).After("identify"),
        D("relic","Lore","Relic Identification",1,"Identify 20% surer on finds of high grade.",N(INT,6),N(FTH,5)).After("identify"),
        D("cursedetect","Lore","Curse Detection",1,"Identifying a find always shows a curse on it.",N(INT,6),N(FTH,5)).After("identify"),
        D("decipher","Lore","Decipher",1,"A skill: read an ancient tablet from the dungeon (4 seconds, 10 mana). It tells of a talent and is worth more translated.",N(INT,6)).Skill(),
        D("scholar","Lore","Ancient Scholar",2,"Deciphering 15% surer per rank.",N(INT,7)).After("decipher"),
        D("historian","Lore","Historical Knowledge",2,"Translated tablets worth 25% more per rank.",N(INT,6),N(FTH,5)).After("decipher"),
        D("treasure","Lore","Keen Eye",1,"Teaches Detect Treasure.",N(INT,7)).Teach("detect_treasure"),
        // Survival and medicine
        D("nighteyes","Survival","Night Eyes",3,"In the dark you see further around you, per rank. Rank 3 teaches Mage Light.",N(VIT,5)).Teach("mage_light"),
        D("marathon","Survival","Marathon",3,"12 more stamina per rank.",N(END,5)),
        D("fleet","Survival","Fleet Foot",3,"3% quicker steps per rank.",N(END,6)),
        D("pathfinder","Survival","Pathfinder",1,"Teaches Recall: mark a place and return to it.",N(INT,5)).Teach("recall").Guild(GuildRank.D,250),
        D("physician","Medicine","Field Physician",3,"Healing you receive from any ability is 8% stronger per rank. Medicine without divine magic.",N(DEX,5),N(INT,5)),
        // Medicine: bandages and salves from the workbench (Professions)
        D("efficienttreat","Medicine","Efficient Treatment",2,"A bandage or salve is not used up 20% of the time per rank.",N(DEX,5)),
        D("herbal","Medicine","Herbal Medicine",2,"Bandages and salves heal 20% more per rank.",N(INT,5)),
        D("emergency","Medicine","Emergency Response",2,"Below a third of your health, treatments heal 30% more per rank.",N(VIT,5),N(DEX,5)),
        // Alchemy: brewing at the workbench
        D("brew","Alchemy","Brew Potion",1,"A skill: brew draughts, tonics, philters, antidotes and blade venom at the guild's workbench.",N(INT,5)).Skill(),
        D("potent","Alchemy","Potent Mixtures",3,"Potions you drink work 15% better per rank.",N(INT,6)).After("brew"),
        D("resourceful","Alchemy","Resourceful Brewer",2,"A brew yields two 20% of the time per rank.",N(INT,5),N(DEX,5)).After("brew"),
        D("toxicologist","Alchemy","Toxicologist",2,"Blade venom lasts 4 more blows and poisons 10% more often per rank.",N(DEX,5),N(INT,6)).After("brew"),
        D("antidotespec","Alchemy","Antidote Specialist",1,"Antidotes also restore 25 health.",N(INT,5),N(VIT,5)).After("brew"),
        // Smithing: the guild forge and mending
        D("efficientforge","Smithing","Efficient Forging",3,"At the forge, each kind of mineral has a 15% chance per rank of needing one less.",N(STR,5),N(INT,5)),
        D("precisionforge","Smithing","Precision Forging",2,"Work you do at the forge makes the piece worth 15% more per rank.",N(STR,5),N(DEX,5)).After("efficientforge"),
        D("masterrepair","Smithing","Master Repair",3,"Mending costs 15% less per rank.",N(STR,5)),
        D("reinforced","Smithing","Reinforced Craft",3,"Your gear wears 15% slower per rank.",N(STR,6),N(END,5)),
        D("metalrecovery","Smithing","Metal Recovery",2,"Salvaging at the workbench gives one more iron per rank.",N(STR,5),N(END,5)),
        // Logistics
        D("packmule","Logistics","Pack Mule",3,"Carry 8 lb more per rank.",N(CON,5)),
        D("transport","Logistics","Heavy Transport",2,"Carry 6 lb more and step 2% quicker per rank.",N(CON,5),N(END,5)).After("packmule"),
        // Harvest, mining and trade
        D("carver","Harvest & Trade","Expert Carver",3,"Rare parts come away from a carcass 15% more often per rank.",N(DEX,5)),
        D("prospector","Harvest & Trade","Resource Extraction",3,"Each lump mined has a 15% chance per rank of giving two.",N(STR,5)),
        D("marksman","Harvest & Trade","Marksman",3,"Arrows strike 8% harder per rank.",N(DEX,6)),
        D("haggler","Harvest & Trade","Skilled Negotiator",3,"The armourer charges you 5% less per rank.",N(INT,5))};
    // A preset suggests two talents it starts having discovered. Anyone can discover them elsewhere.
    public static string[] Suggested(StartingPreset p)=>p switch{
        StartingPreset.Knight=>new[]{"swordsman","bulwark"},
        StartingPreset.Mage=>new[]{"arcanist","identify"},
        StartingPreset.Priest=>new[]{"devout","resilience"},
        StartingPreset.Thief=>new[]{"backstab","lockpicking"},
        _=>new string[0]};
    public static readonly Dictionary<string,int> Worth=new(){{"backstab",2},{"critical",1},{"pick",3},{"lock",3},{"trap",1},{"kill",1},{"identify",2}};
    [System.Serializable] sealed class Record {public int notoriety;public List<string> ranks=new(),discovered=new(),bought=new();public bool started;}
    static Record record;static string loaded;
    static string Key=>CharacterSkills.StorageKey+".Thief";
    static Record Data
    {
        get
        {
            if(record!=null && loaded==Key)return record;
            loaded=Key;
            var json=PlayerPrefs.GetString(Key,"");
            record=string.IsNullOrEmpty(json)?new Record():JsonUtility.FromJson<Record>(json)??new Record();
            record.ranks??=new();record.discovered??=new();record.bought??=new();
            record.ranks.RemoveAll(r=>Get(r)==null);
            record.discovered.RemoveAll(r=>Get(r)==null);
            // Older records learned talents before discovery existed: what was learned counts as discovered.
            foreach(var r in record.ranks.Distinct())if(!record.discovered.Contains(r))record.discovered.Add(r);
            return record;
        }
    }
    static void Save(){PlayerPrefs.SetString(Key,JsonUtility.ToJson(Data));PlayerPrefs.Save();Changed?.Invoke();}
    public static event System.Action Changed;
    public static void Reset(){PlayerPrefs.DeleteKey(Key);record=null;}
    public static int Notoriety=>Data.notoriety;
    public static int Earned=>Data.notoriety/Per;
    public static int Spent=>Data.ranks.Count;
    public static int Unspent=>Mathf.Max(0,Earned-Spent);
    public static Def Get(string id)=>Talents.FirstOrDefault(t=>t.id==id);
    public static int Talent(string id)=>Data.ranks.Count(r=>r==id);
    public static bool Has(string id)=>Talent(id)>0;
    public static bool Discovered(string id)=>Data.discovered.Contains(id);
    public static int Attribute(CharacterStats.Attribute a)=>CharacterStats.Base+CharacterStats.Points(a);
    public static IEnumerable<string> Missing(Def t)
    {
        foreach(var n in t.needs)if(Attribute(n.a)<n.min)yield return CharacterStats.Short[(int)n.a]+" "+n.min;
        foreach(var a in t.after)if(!Has(a))yield return Get(a)?.name??a;
        if(GuildStanding.Current<t.rank)yield return "guild rank "+t.rank;
    }
    public static string Needs(Def t)=>string.Join(" + ",t.needs.Select(n=>CharacterStats.Short[(int)n.a]+" "+n.min).Concat(t.after.Select(a=>Get(a)?.name??a)).Concat(t.rank>GuildRank.F?new[]{"guild rank "+t.rank}:new string[0]));
    public static State StateOf(string id)
    {
        var t=Get(id);
        if(t==null || !Discovered(id))return State.Undiscovered;
        if(Talent(id)>=t.ranks)return State.Learned;
        return Missing(t).Any()?State.Locked:State.Eligible;
    }
    public static void Grant(int renown){if(renown>0){Data.notoriety+=renown;Save();}}
    // Once per character, at its start: enough renown for a first talent, and the preset's two suggestions discovered.
    public static void Start(StartingPreset preset=StartingPreset.None)
    {
        if(Data.started)return;
        Data.started=true;Data.notoriety+=StartRenown;
        foreach(var id in Suggested(preset))if(!Data.discovered.Contains(id))Data.discovered.Add(id);
        Save();
    }
    public static bool Discover(string id,string source,out string message)
    {
        var t=Get(id);message="";
        if(t==null || Discovered(id))return false;
        Data.discovered.Add(id);Save();
        message=$"{source}: discovered {(t.skill?"the skill":"the talent")} {t.name}.";
        return true;
    }
    // A manual in a chest: one undiscovered talent, chosen by the chest's own seed.
    public static bool DiscoverFrom(int seed,string source,out string message)
    {
        message="";
        var left=Talents.Where(t=>!Discovered(t.id)).ToArray();
        if(left.Length==0)return false;
        return Discover(left[Mathf.Abs(seed)%left.Length].id,source,out message);
    }
    // The guild's mentors: a few talents each campaign, different each cycle, for gold.
    public static Def[] Mentors(int cycle)
    {
        var rng=new System.Random(cycle*7919+17);
        // The cycle's order is fixed; talents already known are passed over, so no slot is wasted (QA L3).
        return Talents.OrderBy(_=>rng.Next()).ToList().Where(t=>!Discovered(t.id)).Take(Offers).ToArray();
    }
    public static bool Study(string id,Inventory bag,out string message)
    {
        var t=Get(id);message="";
        if(t==null){message="No such talent.";return false;}
        if(Discovered(id)){message=t.name+" is already known to you.";return false;}
        if(GuildStanding.Current<t.rank){message=$"The mentor teaches {t.name} from guild rank {t.rank}.";return false;}
        if(!ItemLore.AtGuild){message="The mentors teach at the guild.";return false;}
        if(!bag || !bag.SpendGold(t.Price)){message=$"The mentor asks {t.Price} gold.";return false;}
        return Discover(id,"A guild mentor",out message);
    }
    public static void Deed(string what)
    {
        if(string.IsNullOrEmpty(what) || !Worth.TryGetValue(what,out int n))return;
        Data.notoriety+=n;Save();
    }
    public static bool Spend(string id,out string message)
    {
        var t=Get(id);
        if(t==null){message="No such talent.";return false;}
        if(!Discovered(id)){message=t.name+" has not been discovered yet: guild mentors, manuals in chests.";return false;}
        var missing=Missing(t).ToList();
        if(missing.Count>0){message=$"{t.name} needs {string.Join(" + ",missing)}.";return false;}
        if(Unspent<=0){message="No talent points: renown comes from deeds below and from finished campaigns.";return false;}
        if(Talent(id)>=t.ranks){message=t.name+" is already at its last rank.";return false;}
        Data.ranks.Add(id);Save();
        message=t.name+(t.ranks>1?" rank "+Talent(id):" learned")+".";
        // A talent at its last rank may teach an ability: skills as talent rewards.
        if(Talent(id)>=t.ranks && t.grants!=null && !CharacterSkills.Knows(t.grants) && CharacterSkills.Learn(t.grants,out var learned))message+=" "+learned;
        return true;
    }
    // Professions describe what a character has become (section 15): never chosen, never exclusive.
    public static string Professions()
    {
        var by=Data.ranks.GroupBy(r=>Get(r).branch).OrderByDescending(g=>g.Count()).Select(g=>$"{g.Key} {g.Count()}");
        var s=string.Join(", ",by);
        return s==""?"None yet":s;
    }
}
