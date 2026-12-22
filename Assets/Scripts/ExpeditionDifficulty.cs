using UnityEngine;
using System.Linq;

// Phase X milestone 30 (sections 151-155): expedition difficulty, chosen at the expedition table.
// A tier mostly changes the expedition, not the numbers on a creature: more dens, more prowlers at night, fewer fires
// still burning, more supernatural, rare and rival encounters, more unstable ground, and better boss and treasure
// chances. Creatures hit harder and last longer only as far as the provisional table in section 153, and never by the
// character's level. Rewards grow with the tier and the table says so before setting out.
// Tiers unlock through legitimate play: guild rank, campaigns won, bosses and boss variants beaten.
public static class ExpeditionDifficulty
{
    public enum Tier{Novice,Adventurer,Veteran,Elite,Nightmare}
    public sealed class Rule
    {
        public Tier tier;public string name,text;
        public float damage,health,reward;
        public ExpeditionModifiers.Effects effects;
        public GuildRank rank;public int campaigns;public bool boss,variant;
    }
    static ExpeditionModifiers.Effects E(float creatures,float night,float lights,float supernatural,float disturbance,float royal,float rivalry,float cursed,float treasure)
    {
        var e=ExpeditionModifiers.Effects.Neutral;
        e.creatures=creatures;e.nightDanger=night;e.lights=lights;e.supernatural=supernatural;e.disturbance=disturbance;
        e.royal=royal;e.rivalry=rivalry;e.cursed=cursed;e.treasure=treasure;
        return e;
    }
    public static readonly Rule[] Rules=
    {
        new Rule{tier=Tier.Novice,name="Novice",damage=1,health=1,reward=1,effects=E(1,1,1,1,1,1,1,1,1),rank=GuildRank.F,
            text="The expedition as the guild expects it."},
        new Rule{tier=Tier.Adventurer,name="Adventurer",damage=1.15f,health=1.1f,reward=1.2f,effects=E(1.1f,1.15f,.95f,1.15f,1.1f,1.1f,1.15f,1.1f,1.1f),rank=GuildRank.E,
            text="More dens, a few more prowlers at night, more rival and supernatural encounters."},
        new Rule{tier=Tier.Veteran,name="Veteran",damage=1.35f,health=1.25f,reward=1.5f,effects=E(1.25f,1.35f,.85f,1.35f,1.25f,1.3f,1.3f,1.2f,1.2f),rank=GuildRank.D,boss=true,
            text="Fewer fires burn, the ground is less stable, rare creatures and boss variants are likelier."},
        new Rule{tier=Tier.Elite,name="Elite",damage=1.6f,health=1.45f,reward=2,effects=E(1.4f,1.65f,.7f,1.65f,1.45f,1.6f,1.5f,1.35f,1.35f),rank=GuildRank.C,campaigns=2,boss=true,
            text="Dark halls, crowded dens, hungry nights and the rarest bosses; much richer spoils."},
        new Rule{tier=Tier.Nightmare,name="Nightmare",damage=1.9f,health=1.65f,reward=2.75f,effects=E(1.6f,2,.55f,2,1.7f,2,1.75f,1.6f,1.5f),rank=GuildRank.B,campaigns=2,boss=true,variant=true,
            text="Everything the deep can do, at once. Only for those who have beaten its variants."},
    };
    public static string StorageKey="Dungeon.Difficulty";
    public static Rule Of(Tier t)=>Rules[(int)t];
    // The tier chosen at the table for the next expedition.
    public static Tier Chosen
    {
        get{var t=(Tier)Mathf.Clamp(PlayerPrefs.GetInt(StorageKey+".Chosen",0),0,Rules.Length-1);return Unlocked(t,out _)?t:Tier.Novice;}
        set{if(Unlocked(value,out _)){PlayerPrefs.SetInt(StorageKey+".Chosen",(int)value);PlayerPrefs.Save();}}
    }
    // The tier of the expedition under way (fixed when it begins, kept across nights and reloads).
    public static Rule Live {get;private set;}=Rules[0];

    public static bool Unlocked(Tier t,out string why)
    {
        var r=Of(t);why="";
        int campaigns=GuildDone("campaign:");
        bool boss=GuildDone("boss:")>0 || BossVariants.Records.Defeats("kista")+BossVariants.Records.Defeats("colossus")+BossVariants.Records.Defeats("cathedral")>0;
        bool variant=BossVariants.Records.AllRecords.Any(x=>x.variants.Count>0);
        if(GuildStanding.Current<r.rank)why=$"needs guild rank {r.rank}";
        else if(campaigns<r.campaigns)why=$"needs {r.campaigns} campaigns won";
        else if(r.boss && !boss)why="needs a boss felled";
        else if(r.variant && !variant)why="needs a boss variant beaten";
        return why=="";
    }
    static int GuildDone(string prefix)=>PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","").Split('|').Count(s=>s.StartsWith(prefix));
    public static void Cycle(int step)
    {
        int at=(int)Chosen;
        for(int i=1;i<=Rules.Length;i++)
        {
            int next=((at+step*i)%Rules.Length+Rules.Length)%Rules.Length;
            if(Unlocked((Tier)next,out _)){Chosen=(Tier)next;return;}
        }
    }
    public static string Describe(Rule r)=>$"{r.name}: rewards x{r.reward:0.##}, creatures hit x{r.damage:0.##} and last x{r.health:0.##}. {r.text}";

    // Called by ExpeditionModifiers.Begin: the first night records the tier; later nights and reloads keep it.
    public static ExpeditionModifiers.Effects Begin(string destination,string expedition,ExpeditionModifiers.Effects effects)
    {
        string record=$"{StorageKey}.{destination}.{expedition}";
        int tier=PlayerPrefs.HasKey(record)?PlayerPrefs.GetInt(record):(int)Chosen;
#if UNITY_EDITOR
        int forced=UnityEditor.SessionState.GetInt("Dungeon.Difficulty.Force",-1);
        if(forced>=0)tier=forced;
#endif
        tier=Mathf.Clamp(tier,0,Rules.Length-1);
        PlayerPrefs.SetInt(record,tier);
        Live=Rules[tier];
        var d=Live.effects;
        effects.treasure*=d.treasure;effects.creatures*=d.creatures;effects.lights*=d.lights;effects.supernatural*=d.supernatural;
        effects.disturbance*=d.disturbance;effects.cursed*=d.cursed;effects.nightDanger*=d.nightDanger;effects.rivalry*=d.rivalry;
        effects.royal*=d.royal;effects.reward*=Live.reward;
        return effects;
    }
    public static void End()=>Live=Rules[0];

    // Creatures' blows against the party, by tier. Wraps the player's own scaling.
    public static void Guard(Health player)
    {
        if(!player || player.GetComponent<DifficultyMark>())return;
        player.gameObject.AddComponent<DifficultyMark>();
        var inner=player.Scale;
        player.Scale=(hit,amount)=>
        {
            int a=inner!=null?inner(hit,amount):amount;
            bool foe=hit.source && (hit.source.GetComponentInParent<MonsterBrain>() || hit.source.GetComponentInParent<KistaSovereign>() || hit.source.GetComponentInParent<BossVariant>());
            return foe?Mathf.Max(1,Mathf.RoundToInt(a*Live.damage*NoviceGrace.Factor)):a;
        };
    }
    sealed class DifficultyMark:MonoBehaviour{}
}
