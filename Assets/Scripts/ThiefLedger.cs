using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Talents: open to every character, whatever preset it began with (the person: no class owns anything; builds
// are made by the player). Each talent asks for an attribute at a level, so talents and attribute points shape a
// build together. Renown earns talent points: deeds in the dungeon, a finished campaign, and one to start.
// (The class keeps its old name; it began as the Thief's ledger.)
public static class ThiefLedger
{
    public const int Per=10, StartRenown=10, CampaignRenown=10;
    public readonly struct Def
    {
        public readonly string id,branch,name,text;public readonly CharacterStats.Attribute need;public readonly int min,ranks;
        public Def(string id,string branch,string name,CharacterStats.Attribute need,int min,int ranks,string text){this.id=id;this.branch=branch;this.name=name;this.need=need;this.min=min;this.ranks=ranks;this.text=text;}
    }
    const CharacterStats.Attribute STR=CharacterStats.Attribute.Strength,DEX=CharacterStats.Attribute.Dexterity,VIT=CharacterStats.Attribute.Vitality,INT=CharacterStats.Attribute.Intelligence,FTH=CharacterStats.Attribute.Faith;
    public static readonly Def[] Talents={
        new("shadow","Shadow","Shadowed",DEX,5,3,"Low and in shade you are hidden: eyes reach you from 55% as far, 8% less per further rank, and your steps are half as loud."),
        new("evasion","Shadow","Slippery",DEX,5,3,"In light armour, 8% of blows only graze you, 6% more per further rank."),
        new("backstab","Blade","Backstab",DEX,5,3,"A dagger blow on a creature that has not noticed you, or from behind, lands 1.8 times as hard (2.2, 2.5) and is always critical."),
        new("blade","Blade","Keen Edge",DEX,6,3,"Critical hits 3% more likely per rank."),
        new("venom","Blade","Venom",INT,5,3,"Dagger blows poison 15% of the time, 10% more per further rank, and the poison bites harder."),
        new("fingers","Larceny","Light Fingers",DEX,5,3,"T picks the pocket of a creature that has not noticed you, close by. Each rank, surer hands and fuller pockets."),
        new("lockpicking","Larceny","Lockpicking",DEX,5,3,"Lockpicks open what wants a key. A pick snaps 34% of the time, 10% less per further rank."),
        new("fence","Larceny","Fence's Friend",INT,5,3,"What you turn in at the guild pays 5% more per rank."),
        new("identify","Lore","Identify",INT,6,1,"Rare finds come unidentified: their enchantment is hidden and does nothing. Identify reveals and wakes them (in this screen)."),
        new("brawler","Might","Heavy Hands",STR,6,3,"Weapon blows 5% harder per rank."),
        new("hide","Might","Thick Hide",VIT,6,3,"Blows that reach you are 5% lighter per rank."),
        new("devout","Lore","Devotion",FTH,6,3,"Divine abilities and healing 5% stronger per rank.")};
    public static readonly Dictionary<string,int> Worth=new(){{"backstab",2},{"critical",1},{"pick",3},{"lock",3},{"trap",1},{"kill",1},{"identify",2}};
    [System.Serializable] sealed class Record {public int notoriety;public List<string> ranks=new();public bool started;}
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
            record.ranks??=new();
            record.ranks.RemoveAll(r=>!Talents.Any(t=>t.id==r));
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
    public static int Attribute(CharacterStats.Attribute a)=>CharacterStats.Base+CharacterStats.Points(a);
    public static void Grant(int renown){if(renown>0){Data.notoriety+=renown;Save();}}
    // Once per character, at its start (any preset): enough renown for a first talent.
    public static void Start(){if(Data.started)return;Data.started=true;Data.notoriety+=StartRenown;Save();}
    public static void Deed(string what)
    {
        if(string.IsNullOrEmpty(what) || !Worth.TryGetValue(what,out int n))return;
        Data.notoriety+=n;Save();
    }
    public static bool Spend(string id,out string message)
    {
        var t=Get(id);
        if(t.id==null){message="No such talent.";return false;}
        if(Attribute(t.need)<t.min){message=$"{t.name} needs {CharacterStats.Short[(int)t.need]} {t.min}.";return false;}
        if(Unspent<=0){message="No talent points: renown comes from deeds below and from finished campaigns.";return false;}
        if(Talent(id)>=t.ranks){message=t.name+" is already at its last rank.";return false;}
        Data.ranks.Add(id);Save();
        message=t.name+" rank "+Talent(id)+".";
        return true;
    }
}
