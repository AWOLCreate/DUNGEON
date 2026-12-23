using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase IX M10: rare equipment. An item carried by a player is a definition plus, sometimes, enchantments: small rules
// read from a table, never a script per item. Rarity says how many an item holds and what it is worth; the better
// tiers always carry one enchantment that has a price.
public enum Rarity { Common, Uncommon, Rare, Epic, Legendary, Unique }
public enum EnchantKind
{
    Keen,       // more damage
    Elemental,  // a wound may leave a status
    Crushing,   // more posture damage
    Slayer,     // more damage to one kind of creature
    Answering,  // more posture damage for a while after a perfect guard
    Flow,       // cheaper stamina for a while after a perfect dodge
    Mending,    // a perfect guard or perfect dodge heals
    Lingering,  // statuses this bearer inflicts last longer
    Hushed,     // quieter movement
    Porter,     // carries more
    Beacon,     // gives light while its bearer is badly hurt
    Bulwark,    // a blow taken hardens the bearer for a moment
    Reckless,   // more damage; louder and more tiring
    Plated,     // turns more of a blow; heavier and louder
    // Set bonuses only (EquipmentSets): never rolled onto an item.
    Poise,      // cheaper stamina for a while after a perfect guard
    Riposte,    // the first blow soon after a perfect dodge hits harder
    Catalyst,   // abilities that use mana cost less
    Attunement, // Arcana, Cryomancy and Gravity Magic are stronger
    Resolve,    // an enemy's posture break nearby fortifies the bearer
    Tideborn,   // water slows the bearer less
    Knell,      // a perfect guard rings out: what is near is drenched and loses posture
    Undertow,   // more damage to anything wet
    // On armour, rolled or worked in at the forge.
    Warding     // turns away part of one kind of damage (DamageTypes)
}

[System.Serializable]
public class EnchantDefinition
{
    public string id,name,description;
    // A prefix goes before the item's name, anything else after it.
    public bool prefix;
    public EnchantKind kind;
    public float amount,seconds,cooldown;
    public StatusKind status;
    public Tribe tribe;
    // Warding: what it turns away.
    public DamageType against;
    // Where it may sit.
    public bool weapon,armour;
    // Its price, if it has one: louder steps, dearer strikes, more weight.
    public float noise=1,effort=1,weight;
    public bool Priced=>noise>1 || effort>1 || weight>0;
}
[System.Serializable]
public class RarityDefinition
{
    public Rarity tier;public string name;public Color colour;
    // How many enchantments, how many of them must have a price, and what the item is worth.
    public int enchants,priced;public float value=1;
    // Share of rolls at the shallowest and deepest rooms.
    public float shallow,deep;
}
[System.Serializable]
public class UniqueDefinition
{
    public string id,item,name,lore;public string[] enchants;
}

[System.Serializable]
public class EnchantTuning
{
    public static EnchantTuning Live=new();
    public bool enabled=true;
    public RarityDefinition[] tiers=
    {
        new(){tier=Rarity.Common,name="Common",colour=new Color(.86f,.86f,.84f),enchants=0,value=1,shallow=.62f,deep=.3f},
        new(){tier=Rarity.Uncommon,name="Uncommon",colour=new Color(.45f,.85f,.45f),enchants=1,value=1.4f,shallow=.26f,deep=.3f},
        new(){tier=Rarity.Rare,name="Rare",colour=new Color(.4f,.62f,1),enchants=2,value=2,shallow=.1f,deep=.22f},
        new(){tier=Rarity.Epic,name="Epic",colour=new Color(.75f,.45f,.95f),enchants=3,priced=1,value=3,shallow=.02f,deep=.12f},
        new(){tier=Rarity.Legendary,name="Legendary",colour=new Color(1,.66f,.2f),enchants=4,priced=1,value=4.5f,shallow=0,deep=.05f},
        new(){tier=Rarity.Unique,name="Unique",colour=new Color(.95f,.85f,.55f),enchants=0,value=5,shallow=0,deep=.01f},
    };
    public EnchantDefinition[] table=
    {
        new(){id="keen",name="Keen",prefix=true,kind=EnchantKind.Keen,amount=.12f,weapon=true,description="Strikes do 12% more damage."},
        new(){id="embers",name="of Embers",kind=EnchantKind.Elemental,status=StatusKind.Burning,amount=.25f,weapon=true,description="One wound in four sets the target burning."},
        new(){id="rime",name="of Rime",kind=EnchantKind.Elemental,status=StatusKind.Frostbite,amount=.25f,weapon=true,description="One wound in four leaves frostbite, which slows."},
        new(){id="storms",name="of Storms",kind=EnchantKind.Elemental,status=StatusKind.Shocked,amount=.2f,weapon=true,description="One wound in five shocks the target, so its posture breaks faster."},
        new(){id="crushing",name="Crushing",prefix=true,kind=EnchantKind.Crushing,amount=.25f,effort=1.1f,weapon=true,description="Strikes do 25% more posture damage and cost a tenth more stamina."},
        new(){id="leaden",name="Leaden",prefix=true,kind=EnchantKind.Crushing,amount=.2f,weight=3,weapon=true,description="Weighted with lead: 20% more posture damage, and 3 lb heavier."},
        new(){id="ratcatcher",name="Ratcatcher's",prefix=true,kind=EnchantKind.Slayer,tribe=Tribe.Scavenger,amount=.3f,weapon=true,description="30% more damage to Scavengers."},
        new(){id="houndsbane",name="Houndsbane",prefix=true,kind=EnchantKind.Slayer,tribe=Tribe.Hound,amount=.3f,weapon=true,description="30% more damage to Hounds."},
        new(){id="giantsbane",name="Giantsbane",prefix=true,kind=EnchantKind.Slayer,tribe=Tribe.Brute,amount=.3f,weapon=true,description="30% more damage to Brutes."},
        new(){id="answering",name="Answering",prefix=true,kind=EnchantKind.Answering,amount=.6f,seconds=4,weapon=true,description="For 4 seconds after a perfect guard, strikes do 60% more posture damage."},
        new(){id="lingering",name="Lingering",prefix=true,kind=EnchantKind.Lingering,amount=.4f,weapon=true,description="Burns, bleeds and other marks this weapon leaves last 40% longer."},
        new(){id="reckless",name="Reckless",prefix=true,kind=EnchantKind.Reckless,amount=.25f,noise=1.5f,effort=1.15f,weapon=true,description="25% more damage; every strike costs 15% more stamina and its bearer is half again as loud."},
        new(){id="flow",name="of Flow",kind=EnchantKind.Flow,amount=.4f,seconds=4,armour=true,description="For 4 seconds after a perfect dodge, stamina costs 40% less."},
        new(){id="mending",name="of Mending",kind=EnchantKind.Mending,amount=6,cooldown=6,armour=true,description="A perfect guard or perfect dodge heals 6, at most once every 6 seconds."},
        new(){id="hushed",name="Hushed",prefix=true,kind=EnchantKind.Hushed,amount=.4f,armour=true,description="Movement is 40% quieter."},
        new(){id="porter",name="Porter's",prefix=true,kind=EnchantKind.Porter,amount=10,armour=true,description="Carries 10 lb more."},
        new(){id="beacon",name="of the Beacon",kind=EnchantKind.Beacon,amount=1.4f,armour=true,description="Gives off light while its bearer is below half health."},
        new(){id="bulwark",name="of the Bulwark",kind=EnchantKind.Bulwark,amount=1,cooldown=12,armour=true,description="A blow taken fortifies its bearer, at most once every 12 seconds."},
        new(){id="plated",name="Plated",prefix=true,kind=EnchantKind.Plated,amount=.06f,weight=4,noise=1.25f,armour=true,description="Turns 6% more of every blow; 4 lb heavier and a quarter louder."},
        new(){id="ward.fire",name="of the Hearth",kind=EnchantKind.Warding,against=DamageType.Fire,amount=.15f,armour=true,description="Turns away 15% of fire damage; burns go out sooner."},
        new(){id="ward.frost",name="of the Thaw",kind=EnchantKind.Warding,against=DamageType.Frost,amount=.15f,armour=true,description="Turns away 15% of frost damage; frostbite passes sooner."},
        new(){id="ward.lightning",name="of Grounding",kind=EnchantKind.Warding,against=DamageType.Lightning,amount=.15f,armour=true,description="Turns away 15% of lightning damage; shocks pass sooner."},
        new(){id="ward.magic",name="of the Null",kind=EnchantKind.Warding,against=DamageType.Magic,amount=.15f,armour=true,description="Turns away 15% of magic damage; curses lift sooner."},
        new(){id="ward.poison",name="of the Antidote",kind=EnchantKind.Warding,against=DamageType.Poison,amount=.2f,armour=true,description="Turns away 20% of poison damage; poison passes sooner."},
        new(){id="ward.bleed",name="of Staunching",kind=EnchantKind.Warding,against=DamageType.Bleed,amount=.2f,armour=true,description="Wounds bleed for a fifth less time."},
    };
    public UniqueDefinition[] uniques=
    {
        new(){id="emberfang",item="Dagger",name="Emberfang",lore="A pair of knives that never quite cooled.",enchants=new[]{"embers","lingering","reckless"}},
        new(){id="oathkeeper",item="Greatsword",name="Oathkeeper",lore="It answers for whoever holds the line.",enchants=new[]{"answering","leaden","keen"}},
        new(){id="pilgrimsrest",item="Vestment",name="Pilgrim's Rest",lore="Worn thin by someone who always came back.",enchants=new[]{"mending","hushed","beacon"}},
    };
    // Ceilings on what any number of enchantments may add up to.
    public float damageCap=.4f,slayerCap=.5f,postureCap=.5f,answerCap=.8f,flowCap=.6f,lingerCap=.8f,quietFloor=.4f,loudCap=2,effortCap=1.4f,carryCap=25,chanceCap=.5f,defenceCap=.12f;
    public EnchantDefinition For(string id)=>System.Array.Find(table,e=>e.id==id);
    public RarityDefinition Tier(Rarity r)=>System.Array.Find(tiers,t=>t.tier==r)??tiers[0];
    public UniqueDefinition Unique(string id)=>System.Array.Find(uniques,u=>u.id==id);
    public static IEnumerable<EnchantDefinition> On(LootItemData item)
    {
        if(item==null || string.IsNullOrEmpty(item.enchant))yield break;
        foreach(var id in item.enchant.Split(','))if(Live.For(id) is EnchantDefinition e)yield return e;
    }
    public static string Describe(LootItemData item)
    {
        if(item==null || item.grade<=0)return "";
        var tier=Live.Tier((Rarity)item.grade);
        return tier.name+"\n"+string.Join("\n",On(item).Select(e=>e.description));
    }
    public static Color Colour(LootItemData item)=>Live.Tier((Rarity)(item==null?0:item.grade)).colour;
}

// Makes the instances.
public static class GearForge
{
    static bool Fits(EnchantDefinition e,ItemDefinition d)
    {
        bool arm=d.category==ItemKind.Weapon;
        if(arm?!e.weapon:!e.armour)return false;
        // A bow's arrow, not its stave, does the wounding: marks that ride a melee wound are not put on one.
        if(d.weapon==WeaponClass.Bow && (e.kind==EnchantKind.Elemental || e.kind==EnchantKind.Lingering || e.kind==EnchantKind.Crushing || e.kind==EnchantKind.Answering))return false;
        return true;
    }
    // How many different kinds of enchantment this thing could hold at once.
    public static int Room(ItemDefinition d)=>EnchantTuning.Live.table.Where(e=>Fits(e,d)).Select(e=>e.kind).Distinct().Count();
    public static bool Takes(ItemDefinition d)=>d && d.slot!=GearSlot.None && (d.category==ItemKind.Weapon || d.category==ItemKind.Armor) && d.light==LightKind.None;
    public static Rarity Roll(System.Random rng,float depth)
    {
        var rules=EnchantTuning.Live;
        float total=rules.tiers.Sum(t=>Mathf.Lerp(t.shallow,t.deep,depth)),pick=(float)rng.NextDouble()*total;
        foreach(var t in rules.tiers){pick-=Mathf.Lerp(t.shallow,t.deep,depth);if(pick<=0)return t.tier;}
        return Rarity.Common;
    }
    public static LootItemData Make(ItemDefinition d,Rarity tier,System.Random rng)
    {
        var item=d.Create();
        var rules=EnchantTuning.Live;
        if(!rules.enabled || !Takes(d) || tier==Rarity.Common)return item;
        if(tier==Rarity.Unique)
        {
            var mine=rules.uniques.Where(u=>"dungeon."+u.item==d.id).ToArray();
            if(mine.Length==0)tier=Rarity.Legendary;
            else return Named(d,mine[rng.Next(mine.Length)]);
        }
        var rule=rules.Tier(tier);
        var pool=rules.table.Where(e=>Fits(e,d)).ToList();
        var chosen=new List<EnchantDefinition>();
        // The priced ones first, so the better tiers cannot dodge theirs; never two of a kind.
        for(int k=0;k<rule.enchants && pool.Count>0;k++)
        {
            var from=k<rule.priced && pool.Any(e=>e.Priced)?pool.Where(e=>e.Priced).ToList():k>=rule.priced && rule.priced>0 && pool.Any(e=>!e.Priced)?pool.Where(e=>!e.Priced).ToList():pool;
            var e=from[rng.Next(from.Count)];
            chosen.Add(e);
            pool.RemoveAll(x=>x.kind==e.kind || x.id==e.id);
        }
        return Stamp(item,d,tier,chosen,null);
    }
    // A particular set, for uniques, rewards and tests.
    public static LootItemData With(ItemDefinition d,Rarity tier,params string[] ids)=>Stamp(d.Create(),d,tier,ids.Select(EnchantTuning.Live.For).Where(e=>e!=null).ToList(),null);
    public static LootItemData Named(ItemDefinition d,UniqueDefinition u)
    {
        var chosen=u.enchants.Select(EnchantTuning.Live.For).Where(e=>e!=null).ToList();
        return Stamp(d.Create(),d,Rarity.Unique,chosen,u.name);
    }
    static LootItemData Stamp(LootItemData item,ItemDefinition d,Rarity tier,List<EnchantDefinition> chosen,string title)
    {
        var rule=EnchantTuning.Live.Tier(tier);
        item.grade=(int)tier;
        item.enchant=string.Join(",",chosen.Select(e=>e.id));
        var first=chosen.FirstOrDefault(e=>e.prefix);var last=chosen.FirstOrDefault(e=>!e.prefix);
        item.itemName=title??((first!=null?first.name+" ":"")+d.displayName+(last!=null?" "+last.name:""));
        item.value=Mathf.RoundToInt(d.value*rule.value);
        item.weight=d.weight+chosen.Sum(e=>e.weight);
        return item;
    }
}

// What a player's equipped enchantments add up to, and the moments they answer.
public sealed class GearEffects : MonoBehaviour
{
    CombatController combat;Inventory bag;Health life;
    readonly List<EnchantDefinition> worn=new();
    float damage,posture,answer,answerSeconds,flow,flowSeconds,linger,quiet=1,effort=1,carry,defence,mend,mendWait,glow,wardWait;
    readonly Dictionary<Tribe,float> slayer=new();
    readonly Dictionary<StatusKind,float> marks=new();
    float answerUntil,flowUntil,mendAt,wardAt;
    // Set bonuses (EquipmentSets).
    float poise,poiseSeconds,riposte,riposteSeconds,catalyst,attune,resolveWait;
    float poiseUntil,riposteUntil,resolveAt;
    float wade,knell,knellWait,undertow,knellAt;
    public int Knells {get;private set;}
    public float Tideborn=>wade;
    public float Undertow=>undertow;
    public int Resolved {get;private set;}
    public int Riposted {get;private set;}
    public bool Poised=>Time.time<poiseUntil;
    public bool Ready=>Time.time<riposteUntil;
    public float Catalyst=>catalyst;
    public float Attune=>attune;
    int guards,dodges;
    Light lamp;
    bool busy;
    public int Count=>worn.Count;
    public int Mended {get;private set;}
    public int Warded {get;private set;}
    public int Marked {get;private set;}
    public bool Answering=>Time.time<answerUntil;
    public bool Flowing=>Time.time<flowUntil;
    public bool Glowing=>lamp && lamp.enabled;
    public float Damage=>damage;
    public float Quiet=>quiet;
    public float Carry=>carry;
    public float Defence=>defence;
    public System.Random dice;
    bool Roll(float chance)=>(dice!=null?(float)dice.NextDouble():Random.value)<chance;

    public static GearEffects Of(Component who)=>who?who.GetComponent<GearEffects>():null;
    // Called whenever what is worn changes.
    public static void Gear(Inventory bag)
    {
        if(!bag)return;
        var g=bag.GetComponent<GearEffects>();
        bool any=EnchantTuning.Live.enabled && bag.items.Any(i=>i.equipped && !i.sheathed && !string.IsNullOrEmpty(i.enchant)) || EquipmentSets.Any(bag);
        if(!g)
        {
            if(!any)return;
            g=bag.gameObject.AddComponent<GearEffects>();
            g.bag=bag;g.combat=bag.GetComponent<CombatController>();g.life=bag.GetComponent<Health>();
            if(g.combat){g.combat.Hit+=g.Wound;g.guards=g.combat.Deflections;g.dodges=g.combat.PerfectDodges;}
            if(g.life)g.life.Impact+=g.Struck;
            EnemyPosture.Fractured+=g.Fracture;
        }
        g.Sum();
    }
    void OnDestroy()
    {
        if(combat)combat.Hit-=Wound;
        if(life)life.Impact-=Struck;
        EnemyPosture.Fractured-=Fracture;
        if(bag)bag.gearMaxWeight=0;
    }
    void Sum()
    {
        var rules=EnchantTuning.Live;
        worn.Clear();slayer.Clear();marks.Clear();
        damage=posture=answer=answerSeconds=flow=flowSeconds=linger=carry=defence=mend=glow=0;quiet=effort=1;mendWait=wardWait=0;
        float loud=1;bool ward=false;
        poise=poiseSeconds=riposte=riposteSeconds=catalyst=attune=resolveWait=0;wade=knell=knellWait=undertow=0;
        // Enchantments on what is worn, then the bonuses of any set worn: one list, one set of rules and caps.
        var all=new List<EnchantDefinition>();
        if(rules.enabled)foreach(var item in bag.items)if(item.equipped && !item.sheathed)all.AddRange(EnchantTuning.On(item));
        all.AddRange(EquipmentSets.Active(bag));
        {
            foreach(var e in all)
            {
                worn.Add(e);
                loud*=e.noise;effort*=e.effort;
                switch(e.kind)
                {
                    case EnchantKind.Keen:case EnchantKind.Reckless:damage+=e.amount;break;
                    case EnchantKind.Crushing:posture+=e.amount;break;
                    case EnchantKind.Slayer:slayer[e.tribe]=Mathf.Min(rules.slayerCap,(slayer.TryGetValue(e.tribe,out var s)?s:0)+e.amount);break;
                    case EnchantKind.Elemental:marks[e.status]=Mathf.Min(rules.chanceCap,(marks.TryGetValue(e.status,out var c)?c:0)+e.amount);break;
                    case EnchantKind.Answering:answer+=e.amount;answerSeconds=Mathf.Max(answerSeconds,e.seconds);break;
                    case EnchantKind.Flow:flow+=e.amount;flowSeconds=Mathf.Max(flowSeconds,e.seconds);break;
                    case EnchantKind.Mending:mend+=e.amount;mendWait=mendWait<=0?e.cooldown:Mathf.Min(mendWait,e.cooldown);break;
                    case EnchantKind.Lingering:linger+=e.amount;break;
                    case EnchantKind.Hushed:quiet*=1-e.amount;break;
                    case EnchantKind.Porter:carry+=e.amount;break;
                    case EnchantKind.Beacon:glow=Mathf.Max(glow,e.amount);break;
                    case EnchantKind.Bulwark:ward=true;wardWait=wardWait<=0?e.cooldown:Mathf.Min(wardWait,e.cooldown);break;
                    case EnchantKind.Plated:defence+=e.amount;break;
                    case EnchantKind.Poise:poise+=e.amount;poiseSeconds=Mathf.Max(poiseSeconds,e.seconds);break;
                    case EnchantKind.Riposte:riposte+=e.amount;riposteSeconds=Mathf.Max(riposteSeconds,e.seconds);break;
                    case EnchantKind.Catalyst:catalyst+=e.amount;break;
                    case EnchantKind.Attunement:attune+=e.amount;break;
                    case EnchantKind.Resolve:resolveWait=resolveWait<=0?e.cooldown:Mathf.Min(resolveWait,e.cooldown);break;
                    case EnchantKind.Tideborn:wade+=e.amount;break;
                    case EnchantKind.Knell:knell+=e.amount;knellWait=knellWait<=0?e.cooldown:Mathf.Min(knellWait,e.cooldown);break;
                    case EnchantKind.Undertow:undertow+=e.amount;break;
                }
            }
        }
        var sets=SetTuning.Live;
        poise=Mathf.Min(poise,sets.poiseCap);riposte=Mathf.Min(riposte,sets.riposteCap);catalyst=Mathf.Min(catalyst,sets.catalystCap);attune=Mathf.Min(attune,sets.schoolCap);
        wade=Mathf.Min(wade,sets.wadeCap);knell=Mathf.Min(knell,sets.knellCap);undertow=Mathf.Min(undertow,sets.undertowCap);
        // A defensive answer that could be kept up for ever is no answer: it waits longer than Fortified lasts.
        if(resolveWait>0)resolveWait=Mathf.Max(resolveWait,(StatusTuning.Live.For(StatusKind.Fortified)?.seconds??8)+1);
        damage=Mathf.Min(damage,rules.damageCap);posture=Mathf.Min(posture,rules.postureCap);answer=Mathf.Min(answer,rules.answerCap);
        flow=Mathf.Min(flow,rules.flowCap);linger=Mathf.Min(linger,rules.lingerCap);carry=Mathf.Min(carry,rules.carryCap);defence=Mathf.Min(defence,rules.defenceCap);
        quiet=Mathf.Clamp(Mathf.Max(quiet,rules.quietFloor)*loud,rules.quietFloor,rules.loudCap);
        effort=Mathf.Min(effort,rules.effortCap);
        if(!ward)wardWait=0;
        bag.gearMaxWeight=carry;
        if(glow<=0 && lamp)lamp.enabled=false;
    }
    // --- What the combat code asks ---------------------------------------------------------------------------------
    public static int Strike(CombatController c,Health target,int amount)
    {
        var g=Of(c);
        if(!g || g.worn.Count==0 || amount<=0)return amount;
        // Keen, Reckless and a ready riposte share one pool, capped once (the slayer bane is its own, also capped).
        float pool=g.damage;
        if(g.riposte>0 && g.Ready){pool+=g.riposte;g.riposteUntil=0;g.Riposted++;}
        if(g.undertow>0 && target && StatusBearer.Of(target,false) is {} soaked && soaked && soaked.Has(StatusKind.Wet))pool+=g.undertow;
        float scale=1+Mathf.Min(pool,EnchantTuning.Live.damageCap+SetTuning.Live.riposteCap);
        if(g.slayer.Count>0 && target && target.TryGetComponent<MonsterBrain>(out var foe) && foe.data && g.slayer.TryGetValue(foe.data.tribe,out var bane))scale+=bane;
        return Mathf.Max(1,Mathf.RoundToInt(amount*scale));
    }
    public static float Posture(CombatController c)
    {
        var g=Of(c);
        return !g || g.worn.Count==0?1:1+g.posture+(g.Answering?g.answer:0);
    }
    public static float Effort(CombatController c)
    {
        var g=Of(c);
        if(!g || g.worn.Count==0)return 1;
        // A price (heavier strikes) is never lowered by the floor; relief from flow and poise never goes below it.
        float relief=(g.Flowing?1-g.flow:1)*(g.Poised?1-g.poise:1);
        return g.effort*Mathf.Max(relief,SetTuning.Live.effortFloor);
    }
    // What an ability that uses mana costs this bearer, as a share of its usual cost.
    public static float Mana(Component who)
    {
        var g=Of(who);
        // Times the price of the Magic Conduit in hand (section 13 per-conduit traits, EquipmentCasting.ManaPrice).
        return (g?1-g.catalyst:1)*EquipmentCasting.ManaPrice(who);
    }
    // The same for one spell: only the conduit that does that spell's work sets its price (a spell needing none pays none).
    public static float Mana(Component who,AbilityDefinition spell){var g=Of(who);return (g?1-g.catalyst:1)*EquipmentCasting.ManaPrice(who,spell);}
    // Extra strength for the disciplines a set attunes (Arcana, Cryomancy, Gravity Magic).
    public static float School(Component who,AbilityDiscipline d)
    {
        var g=Of(who);
        if(!g || g.attune<=0)return 1;
        return d==AbilityDiscipline.Arcana || d==AbilityDiscipline.Cryomancy || d==AbilityDiscipline.GravityMagic?1+g.attune:1;
    }
    // Loudness of a step for this bearer, or -1 to leave the usual one.
    public static float Noise(Component who,NoiseKind kind)
    {
        var g=Of(who);
        if(!g || g.worn.Count==0 || Mathf.Approximately(g.quiet,1))return -1;
        return SenseTuning.Live.loudness[(int)kind]*g.quiet;
    }
    // The pace water leaves this bearer, from the pace it leaves anybody (1: not slowed at all).
    public static float Wade(Component who,float pace){var g=Of(who);return g && g.wade>0?Mathf.Lerp(pace,1,g.wade):pace;}
    // The kind of damage that runs along this bearer's weapon, if any: a fire infusion first, then the likeliest mark on it.
    public static DamageType? Infusion(Component who)
    {
        if(who.TryGetComponent<AbilityCaster>(out var c) && c.Infused)return DamageType.Fire;
        var g=Of(who);if(!g || g.marks.Count==0)return null;
        DamageType? best=null;float most=0;
        foreach(var m in g.marks)if(m.Value>most && DamageKinds.Elemental(DamageKinds.Of(m.Key))){most=m.Value;best=DamageKinds.Of(m.Key);}
        return best;
    }
    public static float Linger(Component who){var g=Of(who);return g?1+g.linger:1;}
    public static float Guard(Inventory bag)
    {
        var g=Of(bag);
        return g?g.defence:0;
    }
    // --- Moments ---------------------------------------------------------------------------------------------------
    // A wound from a weapon strike. Marks left here never come from a mark: this is only called by the strike itself.
    void Wound(Health target,int amount)
    {
        if(busy || marks.Count==0 || !target || target.IsDead || !StatusTuning.Live.enabled)return;
        busy=true;
        foreach(var m in marks)if(Roll(m.Value) && StatusBearer.Apply(target,m.Key,1+linger))Marked++;
        busy=false;
    }
    // A blow taken (not a burn or a poison ticking): the bulwark answers, on its own clock.
    void Struck(CombatImpact hit)
    {
        if(busy || wardWait<=0 || Time.time<wardAt || life.IsDead || !StatusTuning.Live.enabled)return;
        busy=true;
        wardAt=Time.time+wardWait;
        if(StatusBearer.Apply(this,StatusKind.Fortified))Warded++;
        busy=false;
    }
    // An enemy's posture broke somewhere: if it was close, Resolve answers, on its own clock.
    void Fracture(Vector3 point)
    {
        if(busy || resolveWait<=0 || Time.time<resolveAt || !life || life.IsDead || !StatusTuning.Live.enabled)return;
        if((point-transform.position).sqrMagnitude>SetTuning.Live.resolveReach*SetTuning.Live.resolveReach)return;
        busy=true;
        resolveAt=Time.time+resolveWait;
        if(StatusBearer.Apply(this,StatusKind.Fortified))Resolved++;
        busy=false;
    }
    // The harness gives the blow back as a bell would: everything hostile close by is drenched and loses some of its posture.
    void Toll()
    {
        if(busy || knell<=0 || Time.time<knellAt || life.IsDead)return;
        busy=true;knellAt=Time.time+knellWait;Knells++;float reach=SetTuning.Live.knellReach;var at=transform.position;
        AudioCuePlayer.Play("ChoirBell",at+Vector3.up,Bus.Combat,.4f);SeaRing.Send(at+Vector3.up*.08f,reach/.5f,reach,.16f,new Color(.72f,.93f,.88f,.5f));SeaFoam.Splash(at+Vector3.up*.1f,1.1f,.7f,14);
        for(int i=Health.Active.Count-1;i>=0;i--)
        {
            if(i>=Health.Active.Count)continue;var foe=Health.Active[i];
            if(!foe || foe.IsDead || foe==life || (foe.transform.position-at).sqrMagnitude>reach*reach || !foe.TryGetComponent<MonsterBrain>(out var brain) || !brain.enabled)continue;
            if(StatusTuning.Live.enabled)StatusBearer.Apply(foe,StatusKind.Wet);
            brain.Ring(knell,foe.transform.position+Vector3.up);
        }
        busy=false;
    }
    void Defended(bool guard)
    {
        if(guard)Toll();
        if(guard && answer>0)answerUntil=Time.time+answerSeconds;
        if(!guard && flow>0)flowUntil=Time.time+flowSeconds;
        if(guard && poise>0)poiseUntil=Time.time+poiseSeconds;
        if(!guard && riposte>0)riposteUntil=Time.time+riposteSeconds;
        if(mend>0 && Time.time>=mendAt && life && !life.IsDead && life.CurrentHealth<life.maxHealth)
        {
            mendAt=Time.time+mendWait;
            life.RestoreHealth(Mathf.Min(Mathf.RoundToInt(mend),life.maxHealth-life.CurrentHealth));
            Mended++;
        }
    }
    void Update()
    {
        if(!combat || !life)return;
        if(combat.Deflections!=guards){guards=combat.Deflections;if(worn.Count>0)Defended(true);}
        if(combat.PerfectDodges!=dodges){dodges=combat.PerfectDodges;if(worn.Count>0)Defended(false);}
        bool lit=glow>0 && !life.IsDead && life.CurrentHealth*2<life.maxHealth;
        if(lit && !lamp)
        {
            var go=new GameObject("Beacon glow");go.transform.SetParent(transform,false);go.transform.localPosition=Vector3.up*1.2f;
            lamp=go.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=9;lamp.color=new Color(1,.86f,.6f);lamp.shadows=LightShadows.None;
        }
        if(lamp){lamp.enabled=lit;lamp.intensity=glow;}
    }
}
