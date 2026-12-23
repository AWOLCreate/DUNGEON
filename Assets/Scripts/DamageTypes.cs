using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Kinds of damage. Every blow is physical, elemental (fire, frost, lightning, earth, wind) or magic; poison and bleeding are
// kinds of their own and mostly come over time. A spell is always one of the first six: its discipline says which.
//
// What is worn turns part of a kind away, and some of it lets more of another in (a coat of steel carries lightning). With
// nothing worn, or against plain steel, every number is what it was before kinds existed.
// Order for a blow on a player: kind (here), then guard and armour (CombatController.ResolveIncoming), then difficulty.
// A status is resisted by its own kind too: it lasts that much shorter, or longer. Its ticks are not cut a second time.
public enum DamageType { Physical, Fire, Frost, Lightning, Earth, Wind, Magic, Poison, Bleed }

public readonly struct Resist
{
    public readonly DamageType type;
    // Share turned away; below zero, share let in on top.
    public readonly float share;
    public Resist(DamageType t,float s){type=t;share=s;}
}

public sealed class DamageTuning
{
    public static DamageTuning Live=new();
    public bool enabled=true;
    // No pile of gear makes anybody immune, and none leaves them helpless.
    public float cap=.6f,floor=-.4f;
    // The part of a weapon's blow that is of its infusion's kind.
    public float infused=.3f;
    // How much of a set's figure each piece carries: a full set comes to the figure in the table.
    static readonly (string part,float share)[] parts={("chest",.4f),("head",.25f),("feet",.2f),("hands",.15f)};
    static Resist R(DamageType t,float s)=>new(t,s);
    // Worn by the full set.
    public readonly Dictionary<string,Resist[]> sets=new()
    {
        ["sovereign"]=new[]{R(DamageType.Magic,.35f),R(DamageType.Bleed,.2f),R(DamageType.Frost,-.2f)},
        ["hollowdeep"]=new[]{R(DamageType.Fire,.35f),R(DamageType.Earth,.2f),R(DamageType.Lightning,-.2f)},
        ["hollowhunter"]=new[]{R(DamageType.Poison,.35f),R(DamageType.Lightning,.2f),R(DamageType.Fire,-.2f)},
        ["tidewarden"]=new[]{R(DamageType.Frost,.35f),R(DamageType.Magic,.15f),R(DamageType.Lightning,-.2f)},
    };
    // Single pieces, by item id.
    public readonly Dictionary<string,Resist[]> pieces=new()
    {
        ["dungeon.Hauberk"]=new[]{R(DamageType.Bleed,.2f),R(DamageType.Lightning,-.1f)},
        ["dungeon.Robe"]=new[]{R(DamageType.Magic,.15f),R(DamageType.Fire,-.1f)},
        ["dungeon.ThiefLeathers"]=new[]{R(DamageType.Poison,.15f),R(DamageType.Fire,-.05f)},
        ["dungeon.Vestment"]=new[]{R(DamageType.Magic,.12f),R(DamageType.Poison,.08f),R(DamageType.Fire,-.05f)},
        ["dungeon.shield.greatshield"]=new[]{R(DamageType.Fire,.1f),R(DamageType.Earth,.1f)},
        ["dungeon.shield.tower"]=new[]{R(DamageType.Fire,.08f)},
        ["dungeon.exotic.buckler"]=new[]{R(DamageType.Magic,.1f),R(DamageType.Lightning,.05f)},
        ["dungeon.Ward"]=new[]{R(DamageType.Magic,.08f)},
    };
    // What each kind of creature is weak or hard against: how much of a blow of that kind it feels.
    public readonly Dictionary<Tribe,(DamageType type,float feels)[]> creatures=new()
    {
        [Tribe.Scavenger]=new[]{(DamageType.Fire,1.2f),(DamageType.Poison,.7f)},
        [Tribe.Hound]=new[]{(DamageType.Fire,1.25f),(DamageType.Frost,.75f)},
        [Tribe.Brute]=new[]{(DamageType.Lightning,1.2f),(DamageType.Earth,.75f)},
        [Tribe.Skeleton]=new[]{(DamageType.Magic,1.25f),(DamageType.Earth,1.2f),(DamageType.Frost,.6f)},
        [Tribe.Knight]=new[]{(DamageType.Lightning,1.3f),(DamageType.Fire,.75f)},
        [Tribe.Spider]=new[]{(DamageType.Fire,1.3f),(DamageType.Earth,.75f)},
        [Tribe.Broodmother]=new[]{(DamageType.Fire,1.25f),(DamageType.Earth,.75f)},
        [Tribe.Bat]=new[]{(DamageType.Wind,1.4f),(DamageType.Lightning,1.2f),(DamageType.Earth,.6f)},
        [Tribe.Crystalback]=new[]{(DamageType.Earth,1.25f),(DamageType.Magic,.7f),(DamageType.Fire,.7f)},
        [Tribe.Burrower]=new[]{(DamageType.Frost,1.25f),(DamageType.Earth,.6f)},
        [Tribe.Sentinel]=new[]{(DamageType.Lightning,1.3f),(DamageType.Frost,1.15f),(DamageType.Fire,.4f)},
        [Tribe.Deepcrawler]=new[]{(DamageType.Fire,1.3f),(DamageType.Earth,.7f)},
        [Tribe.Mimic]=new[]{(DamageType.Fire,1.3f),(DamageType.Magic,.8f)},
        [Tribe.Colossus]=new[]{(DamageType.Lightning,1.2f),(DamageType.Frost,1.15f),(DamageType.Fire,.4f)},
        [Tribe.SeaBishop]=new[]{(DamageType.Lightning,1.2f),(DamageType.Frost,.6f)},
        [Tribe.Relicback]=new[]{(DamageType.Lightning,1.25f),(DamageType.Frost,.7f)},
        [Tribe.Penitent]=new[]{(DamageType.Magic,1.2f),(DamageType.Fire,1.2f),(DamageType.Frost,.6f)},
        [Tribe.SluiceEel]=new[]{(DamageType.Lightning,1.4f),(DamageType.Fire,.7f)},
        [Tribe.VigilSaint]=new[]{(DamageType.Earth,1.3f),(DamageType.Fire,.5f),(DamageType.Lightning,.5f)},
        [Tribe.Votive]=new[]{(DamageType.Wind,1.4f),(DamageType.Fire,1.2f),(DamageType.Lightning,.2f)},
        [Tribe.Immured]=new[]{(DamageType.Frost,1.4f),(DamageType.Fire,.2f)},
    };
    // Creatures' own blows that are not plain teeth and steel, by the strike's id.
    public readonly Dictionary<string,DamageType> strikes=new()
    {
        // The Sovereign's azure edge once it leaves the sword.
        ["DescentWave"]=DamageType.Magic,["FallWave"]=DamageType.Magic,["FallLastWave"]=DamageType.Magic,["WaveHigh"]=DamageType.Magic,["WaveLow"]=DamageType.Magic,
        ["WaveRise"]=DamageType.Magic,["Blades"]=DamageType.Magic,["Echo"]=DamageType.Magic,["Shatter"]=DamageType.Magic,["Coronation"]=DamageType.Magic,
        // The Colossus's furnace, and the ground it breaks. The Sentinel's steam.
        ["ColossusPiston"]=DamageType.Fire,["ColossusRing"]=DamageType.Fire,["ColossusBackdraft"]=DamageType.Fire,["ColossusBarrage"]=DamageType.Fire,["ColossusEruption"]=DamageType.Fire,
        ["ColossusDischarge"]=DamageType.Fire,["ColossusLastFurnace"]=DamageType.Fire,["ColossusFaultline"]=DamageType.Earth,["Vent"]=DamageType.Fire,
        ["Quake"]=DamageType.Earth,["Erupt"]=DamageType.Earth,
        // The cathedral: the cold sea, the lights, the saints, the one walled up in fire.
        ["CrabWash"]=DamageType.Frost,["CrabFroth"]=DamageType.Frost,["BishopFont"]=DamageType.Frost,["BishopCrescent"]=DamageType.Frost,["BishopHour"]=DamageType.Frost,
        ["VotiveShock"]=DamageType.Lightning,["SaintSmite"]=DamageType.Magic,
        ["ImmuredRake"]=DamageType.Fire,["ImmuredRend"]=DamageType.Fire,["ImmuredPounce"]=DamageType.Fire,["ImmuredHalo"]=DamageType.Fire,
    };
    // Traps, by kind.
    public readonly Dictionary<string,DamageType> traps=new()
    {
        ["flame"]=DamageType.Fire,["charge"]=DamageType.Fire,["censer"]=DamageType.Fire,["gas"]=DamageType.Poison,["hushcap"]=DamageType.Poison,["glyph"]=DamageType.Frost,
        ["reliquary"]=DamageType.Magic,
    };
    readonly Dictionary<string,Resist[]> known=new();
    // What one item turns away, or lets in.
    public Resist[] Of(ItemDefinition d)
    {
        if(!d || string.IsNullOrEmpty(d.id))return System.Array.Empty<Resist>();
        if(known.TryGetValue(d.id,out var got))return got;
        if(!pieces.TryGetValue(d.id,out got))
        {
            got=System.Array.Empty<Resist>();
            if(!string.IsNullOrEmpty(d.set) && sets.TryGetValue(d.set,out var whole))
                foreach(var p in parts)if(d.id.EndsWith("."+p.part))got=whole.Select(r=>new Resist(r.type,Mathf.Round(r.share*p.share*100)/100)).ToArray();
        }
        return known[d.id]=got;
    }
}

public static class DamageKinds
{
    public static string Name(DamageType t)=>t.ToString();
    public static bool Elemental(DamageType t)=>t is >=DamageType.Fire and <=DamageType.Wind;
    public static readonly DamageType[] All=(DamageType[])System.Enum.GetValues(typeof(DamageType));

    // --- Which kind ------------------------------------------------------------------------------------------------
    public static DamageType Of(AbilityDefinition a)=>a==null?DamageType.Physical:a.discipline switch
    {
        AbilityDiscipline.Pyromancy=>DamageType.Fire,AbilityDiscipline.Cryomancy=>DamageType.Frost,AbilityDiscipline.StormMagic=>DamageType.Lightning,
        AbilityDiscipline.EarthMagic=>DamageType.Earth,AbilityDiscipline.WindMagic=>DamageType.Wind,
        AbilityDiscipline.WeaponArts or AbilityDiscipline.MartialArts or AbilityDiscipline.ShadowArts=>DamageType.Physical,
        _=>DamageType.Magic
    };
    public static DamageType Of(StatusKind k)=>k switch
    {
        StatusKind.Burning=>DamageType.Fire,StatusKind.Frostbite=>DamageType.Frost,StatusKind.Shocked=>DamageType.Lightning,StatusKind.Poisoned=>DamageType.Poison,
        StatusKind.Bleeding=>DamageType.Bleed,StatusKind.Cursed or StatusKind.Silenced=>DamageType.Magic,_=>DamageType.Physical
    };
    public static DamageType Of(in CombatImpact hit)
    {
        if(hit.kind=="Magic")return Of(AbilityLibrary.Get(hit.id));
        if(hit.kind==TrapDamage.Source)return hit.source && hit.source.TryGetComponent<TrapMechanism>(out var trap)?Trap(trap.Kind):DamageType.Physical;
        if(hit.kind is "Sword" or "Box" or "Arrow" || string.IsNullOrEmpty(hit.id))return DamageType.Physical;
        return DamageTuning.Live.strikes.TryGetValue(hit.id,out var t)?t:DamageType.Physical;
    }
    public static DamageType Trap(string kind)=>kind!=null && DamageTuning.Live.traps.TryGetValue(kind,out var t)?t:DamageType.Physical;

    // --- How much of it is felt ------------------------------------------------------------------------------------
    // Share of a kind this wearer turns away (below zero: lets in on top), capped.
    public static float Resistance(Inventory bag,DamageType type)
    {
        var rules=DamageTuning.Live;
        if(!rules.enabled || !bag || type==DamageType.Physical)return 0;
        float sum=0;
        foreach(var item in bag.items)
        {
            if(!item.equipped || item.sheathed || !item.definition)continue;
            // A broken piece protects at half, like its armour; what it lets in, it still lets in.
            float sound=bag.Condition(item)>0?1:CombatTuning.Live.brokenScale;
            foreach(var r in rules.Of(item.definition))if(r.type==type)sum+=r.share>0?r.share*sound:r.share;
            if(string.IsNullOrEmpty(item.enchant) || !EnchantTuning.Live.enabled)continue;
            foreach(var e in EnchantTuning.On(item))if(e.kind==EnchantKind.Warding && e.against==type)sum+=e.amount;
        }
        return Mathf.Clamp(sum,rules.floor,rules.cap);
    }
    // How much of a blow of this kind a body feels: 1 all of it.
    public static float Feels(Component who,DamageType type)
    {
        if(!DamageTuning.Live.enabled || !who || type==DamageType.Physical)return 1;
        if(who.TryGetComponent<MonsterBrain>(out var m) && m.data)
        {
            float feels=1;
            if(DamageTuning.Live.creatures.TryGetValue(m.data.tribe,out var rows))foreach(var r in rows)if(r.type==type)feels=r.feels;
            return feels;
        }
        // The Sovereign is no creature of the hunt: his azure is magic, and his plate carries lightning.
        if(who.TryGetComponent<KistaSovereign>(out _))return type==DamageType.Magic?.6f:type==DamageType.Lightning?1.2f:1;
        return who.TryGetComponent<Inventory>(out var bag)?1-Resistance(bag,type):1;
    }
    public static int Felt(Component who,DamageType type,int amount)
    {
        if(amount<=0)return amount;
        float f=Feels(who,type);
        return Mathf.Approximately(f,1)?amount:Mathf.Max(1,Mathf.RoundToInt(amount*f));
    }
    // A whole blow. An infused weapon's is steel with a share of its infusion's kind.
    public static int Felt(Component who,in CombatImpact hit)
    {
        if(!DamageTuning.Live.enabled)return hit.damage;
        if(hit.kind=="Sword" && hit.source && GearEffects.Infusion(hit.source) is DamageType edge)
            return Mathf.Max(1,Mathf.RoundToInt(hit.damage*(1+DamageTuning.Live.infused*(Feels(who,edge)-1))));
        return Felt(who,Of(hit),hit.damage);
    }

    // --- In words --------------------------------------------------------------------------------------------------
    static string Join(IEnumerable<(DamageType type,float share)> all)=>string.Join(", ",all.Select(r=>$"{Name(r.type)} {Mathf.Abs(r.share)*100:0}%"));
    static string Words(List<(DamageType type,float share)> all)
    {
        string good=Join(all.Where(r=>r.share>.004f)),bad=Join(all.Where(r=>r.share<-.004f));
        return (good!=""?"Resists "+good:"")+(good!="" && bad!=""?". ":"")+(bad!=""?"Weak to "+bad:"");
    }
    // One line for an item's card, or nothing.
    public static string Line(LootItemData item)
    {
        if(!DamageTuning.Live.enabled || item==null || !item.definition)return "";
        string s=Words(DamageTuning.Live.Of(item.definition).Select(r=>(r.type,r.share)).ToList());
        return s==""?"":s+".";
    }
    // Everything worn, added up.
    public static string Worn(Inventory bag)=>Words(All.Select(t=>(t,Resistance(bag,t))).ToList());
    // For the journal, once a creature is known.
    public static string Creature(Tribe tribe)
    {
        if(!DamageTuning.Live.creatures.TryGetValue(tribe,out var rows))return "";
        string weak=string.Join(", ",rows.Where(r=>r.feels>1).Select(r=>Name(r.type))),hard=string.Join(", ",rows.Where(r=>r.feels<1).Select(r=>Name(r.type)));
        return (weak!=""?"Weak to "+weak:"")+(weak!="" && hard!=""?"; ":"")+(hard!=""?"resists "+hard:"");
    }
}
