using System;
using UnityEngine;

// Sections 7, 9, 11 and 13: how an item is held and what each way of holding it does.
// The base numbers on ItemDefinition never change at runtime; a grip only chooses which of the item's two GripProfiles
// is read. Profiles are relative to the item's own base data (1 = as the item is authored), except conductivity, which
// is absolute. Items that were never given profiles get them derived here from their family and the design tables,
// so an unmigrated item behaves exactly as it did before (its current behaviour is its one-handed profile, or, for an
// item that already needed both hands, its two-handed profile).

// Explicit grip requirement. Auto derives it from the item (see Grips.Rule); set it on the item to override.
public enum HandRule { Auto, OneHanded, Versatile, TwoHanded }

// The kind of Magic Conduit an item is. None: it channels nothing, whatever its arcane or divine numbers say.
public enum ConduitKind { None, Staff, Greatstaff, Wand, Grimoire, Orb, Seal, Chime, Talisman, Relic, Scepter, EnchantedBlade, EnchantedSpear, RunicGauntlet }

// Which magic a conduit channels best. Off its affinity it still channels, at Grips.OffAffinity of its conductivity.
public enum ConduitAffinity { Any, Arcane, Divine }

// A Magic Conduit's override of how one spell (or every spell, spell empty) is delivered in this grip.
[Serializable]
public class ManifestationOverride
{
    [Tooltip("Ability id, or empty for every spell delivered through this grip.")]
    public string spell;
    public Manifestation manifestation;
    [Tooltip("Blast or area radius, flight speed and reach, relative to the spell's own (1 = unchanged).")]
    public float radius=1, speed=1, range=1;
    [Tooltip("Seconds a lingering patch stays where the spell lands (0 = none).")]
    public float linger;
    [Tooltip("Degrees a second a projectile may turn in flight toward where its caster aims (0 = flies straight).")]
    public float steer;
}

[Serializable]
public class GripProfile
{
    [Tooltip("False: the item cannot be held this way.")]
    public bool supported=true;
    [Header("Melee (relative to the item's base)")]
    public float damage=1;
    [Tooltip("Strength and Dexterity grades in this grip. None keeps the item's own grade.")]
    public ScaleGrade strScale, dexScale;
    public float attackSpeed=1, stamina=1, posture=1, guard=1, knockback=1;
    [Tooltip("Critical and execution damage coefficients (read by the execution system).")]
    public float critical=1, execution=1;
    [Tooltip("Charge gather rate and recovery pace (above 1 is quicker).")]
    public float charge=1, recovery=1;
    [Tooltip("Effective reach of the sweep, relative to the item's reach.")]
    public float reach=1;
    [Tooltip("Extra poise while striking in this grip (0 = none).")]
    public float hyperarmor;
    [Tooltip("Parry window relative to the moveset's.")]
    public float parry=1;
    [Tooltip("Movement while holding the item this way (1 = no penalty).")]
    public float movement=1;
    [Tooltip("Combo set for this grip. Empty keeps the item's moveset.")]
    public CombatMoveset moveset;
    [Tooltip("Authored hold (WeaponHold grip name). Empty uses the moveset's name.")]
    public string animation;
    [Header("Magic Conduit")]
    [Tooltip("Magic Conductivity in this grip, absolute (1.2 = 120%). Zero: no conduit in this grip.")]
    public float conductivity;
    [Tooltip("Per-conduit casting traits in this grip (1 = unchanged): mana price, cast pace (above 1 is quicker), channel upkeep efficiency (above 1 drains less), healing and effect duration.")]
    public float manaCost=1, castSpeed=1, channel=1, healing=1, duration=1;
    public ManifestationOverride[] manifestations=Array.Empty<ManifestationOverride>();

    public GripProfile Clone()
    {
        var c=(GripProfile)MemberwiseClone();
        c.manifestations=manifestations==null?Array.Empty<ManifestationOverride>():(ManifestationOverride[])manifestations.Clone();
        return c;
    }
    public static GripProfile Unsupported=>new(){supported=false};
}


// Rules over items: hand requirement, the profile for a grip, Magic Conduit kind and conductivity.
// Starting values come from GripTuning (Resources/GripTuning.asset), tunable in the Inspector.
public static class Grips
{
    // Conductivity off a conduit's affinity (a staff channelling a divine prayer), as a share of its own.
    public static float OffAffinity=>GripTuning.Live.offAffinity;
    // Conductivity of an unaided hand for a spell that needs no conduit.
    public static float Unaided=>GripTuning.Live.unaided;

    // Section 7: explicit rule, or the starting assignment for the item's family.
    public static HandRule Rule(ItemDefinition item)
    {
        if(!item)return HandRule.OneHanded;
        if(item.handRule!=HandRule.Auto)return item.handRule;
        return Derived(item);
    }
    public static HandRule Derived(ItemDefinition item)
    {
        if(!item)return HandRule.OneHanded;
        if(item.category==ItemKind.Weapon)
        {
            string id=(item.id??"").ToLowerInvariant();
            // Spears, battle axes and war hammers were authored for two hands but are versatile (section 7): their base
            // numbers stay their two-handed performance and a one-handed grip is derived below them.
            if(item.twoHanded && !item.paired && (id.Contains("spear") || id.Contains("battleaxe") || id.Contains("warhammer")))return HandRule.Versatile;
            // A pair is one blade in each hand: both hands are taken, there is nothing to change grip to.
            if(item.twoHanded || item.paired || item.weapon==WeaponClass.Bow)return HandRule.TwoHanded;
            // Small handles: rapier, daggers, mining picks (one-handed tools). Never two hands on them.
            if(id.Contains("rapier") || id.Contains("pick") || item.weapon==WeaponClass.Dagger)return HandRule.OneHanded;
            if(item.weapon==WeaponClass.Sword || item.weapon==WeaponClass.Mace || item.weapon==WeaponClass.Axe || item.weapon==WeaponClass.Polearm
               || item.weapon==WeaponClass.Hammer)return HandRule.Versatile;
            return HandRule.OneHanded;
        }
        // A medium or tower shield can be braced in both hands (section 7: suitable shields are versatile).
        if(Braceable(item))return HandRule.Versatile;
        // Things that are not wielded (no hand slot) are carried: a small throwable in one hand, cumbersome treasure or a
        // heavy tool in both arms (Handling, section 7).
        if(item.slot==GearSlot.None)return Handling.CarryRule(item);
        // Other off-hand pieces: seals, chimes, talismans, relics, torch and lantern.
        return HandRule.OneHanded;
    }
    // A shield sound enough to be braced with both hands (GripTuning.braceFrom block); a tower shield from towerFrom.
    public static bool Braceable(ItemDefinition item)=>item && item.category==ItemKind.Armor && item.slot==GearSlot.OffHand && item.blockBonus>=GripTuning.Live.braceFrom;
    public static bool Tower(ItemDefinition item)=>Braceable(item) && item.blockBonus>=GripTuning.Live.towerFrom;
    // A massive greatshield: always braced in both hands (section 7: two-handed only).
    public static bool Great(ItemDefinition item)=>Braceable(item) && item.blockBonus>=GripTuning.Live.greatFrom;
    // Section 51D: the grip-only Strength allowance. A compatible weapon whose Strength need is above the wielder's may still
    // be handled in both hands if Strength x GripTuning.twoHandStrength meets it. It only lets the item be held (in both
    // hands, and kept so): no stat, damage scaling or unlock comes of it.
    public static int Strength(int[] pending=null)=>CharacterStats.Base+CharacterStats.Points(CharacterStats.Attribute.Strength,pending);
    public static bool StrongEnough(ItemDefinition item,bool twoHanded,int strength)=>!item || strength>=item.needStrength
        || twoHanded && TwoHandOk(item) && Mathf.FloorToInt(strength*GripTuning.Live.twoHandStrength+1e-4f)>=item.needStrength;
    // Held in both hands only because the allowance is what lets this wielder handle it.
    public static bool AllowanceOnly(ItemDefinition item,int strength)=>item && strength<item.needStrength && StrongEnough(item,true,strength);
    // Both hands are reserved: by the item's rule, or by the allowance.
    public static bool Reserves(ItemDefinition item,int strength)=>item && (MustTwoHand(item) || AllowanceOnly(item,strength));
    public static bool OneHandOk(ItemDefinition item)=>Rule(item)!=HandRule.TwoHanded;
    public static bool TwoHandOk(ItemDefinition item)=>Rule(item)!=HandRule.OneHanded;
    public static bool MustTwoHand(ItemDefinition item)=>Rule(item)==HandRule.TwoHanded;
    // A versatile item whose base numbers are its two-handed performance: taken up in both hands when the other hand is
    // free, and its one-handed grip is the derived one.
    public static bool PrefersTwo(ItemDefinition item)=>item && item.twoHanded && !item.paired && Rule(item)==HandRule.Versatile;

    // The profile for a grip: the item's authored one, or the derived one. Never null; check supported.
    public static GripProfile Profile(ItemDefinition item,bool twoHanded)
    {
        if(!item)return new GripProfile();
        bool ok=twoHanded?TwoHandOk(item):OneHandOk(item);
        if(!ok)return GripProfile.Unsupported;
        if(item.profilesAuthored)
        {
            var p=twoHanded?item.twoHand:item.oneHand;
            if(p!=null)return p;
        }
        return Default(item,twoHanded);
    }

    // --- Derived profiles (the migration) ------------------------------------------------------------------------
    // The combo set of each grip, from the movesets that exist (section 10). The item's own moveset is kept for the grip
    // its base numbers describe; the other grip brings its own set, folded back by EquipmentStats.
    public static string TwoHandMoveset(ItemDefinition item)
    {
        if(!item || !item.moveset)return null;
        string id=(item.id??"").ToLowerInvariant();
        // Pass 5: the enchanted sword's committed elemental cleaves, the bastard sword's own two-handed set, the book opened
        // in both hands (one holds, the other turns pages) and the orb framed by both.
        if(id.Contains("emberbrand"))return "MovesEmberTwo";
        if(id.Contains("bastard"))return "MovesBastardTwo";
        if(Conduit(item)==ConduitKind.Grimoire)return "MovesGrimoireTwo";
        if(Conduit(item)==ConduitKind.Orb)return "MovesOrbTwo";
        if(item.moveset.name=="Sword" && id.Contains("longsword"))return "MovesLongswordTwo";
        if(item.moveset.name=="Sword" && id.Contains("katana"))return "MovesKatanaTwo";
        return item.moveset.name switch{"Sword"=>"MovesSwordTwo","MovesMace"=>"MovesMaceTwo","MovesStaff"=>"MovesStaffTwo",_=>null};
    }
    public static string OneHandMoveset(ItemDefinition item)
    {
        if(!item || !item.moveset)return null;
        string id=(item.id??"").ToLowerInvariant();
        // The enchanted sword's quick magical melee combinations.
        if(id.Contains("emberbrand"))return "MovesEmberOne";
        if(item.moveset.name=="Sword" && id.Contains("longsword"))return "MovesLongsword";
        if(item.moveset.name=="Sword" && id.Contains("katana"))return "MovesKatana";
        if(!PrefersTwo(item))return null;
        return item.moveset.name switch{"MovesSpear"=>"MovesSpearOne","MovesBattleaxe"=>"MovesAxeOne","MovesWarhammer"=>"MovesHammerOne",_=>null};
    }
    public static CombatMoveset Moves(string name)=>string.IsNullOrEmpty(name)?null:Resources.Load<CombatMoveset>("Loadout/"+name);

    public static GripProfile Default(ItemDefinition item,bool twoHanded)
    {
        var p=new GripProfile();
        var (kind,one,two)=ConduitDefault(item);
        p.conductivity=twoHanded?two:one;
        p.manifestations=ManifestDefault(item,kind,twoHanded);
        if(kind!=ConduitKind.None)ApplyTraits(p,kind,twoHanded);
        var row=GripTuning.Live.Find(item);
        var g=WeaponScaling.Of(item);
        if(PrefersTwo(item))
        {
            // Base = two hands. One hand is the table row taken back off it, a Strength grade lower, with its own set.
            if(twoHanded)return p;
            if(row!=null){p.damage=1/(1+row.damage);p.attackSpeed=1/(1+row.attackSpeed);p.posture=1/(1+row.posture);p.stamina=1/(1+row.stamina);p.guard=1/(1+row.guard);}
            if(g.str>ScaleGrade.E)p.strScale=g.str-1;
            p.moveset=Moves(OneHandMoveset(item));
            p.animation=p.moveset?p.moveset.name:null;
            return p;
        }
        if(!twoHanded)
        {
            p.moveset=Moves(OneHandMoveset(item));
            p.animation=p.moveset?p.moveset.name:null;
            return p;
        }
        // A braced shield: the guard and the gait are the profile's (GripTuning brace rows); the set is the braced defence
        // with its shield charge (section 10).
        if(Braceable(item))
        {
            var b=GripTuning.Live.Brace(item);
            p.guard=b.guard;p.movement=b.movement;p.posture=b.charge;p.stamina=b.stamina;
            p.moveset=Moves(Great(item)?"MovesGreatBrace":Tower(item)?"MovesTowerBrace":"MovesShieldBrace");p.animation=p.moveset?p.moveset.name:null;
            return p;
        }
        // A two-handed-only item: its base numbers are its designed two-handed performance, applied once.
        if(MustTwoHand(item))return p;
        if(row!=null){p.damage=1+row.damage;p.attackSpeed=1+row.attackSpeed;p.posture=1+row.posture;p.stamina=1+row.stamina;p.guard=1+row.guard;}
        else {p.damage=1.1f;p.posture=1.15f;p.guard=1.15f;}
        p.charge=GripTuning.Live.twoHandCharge;
        // Two hands lend Strength a little more of the work: one grade up, never past S.
        if(g.str!=ScaleGrade.None && g.str<ScaleGrade.S)p.strScale=g.str+1;
        p.moveset=Moves(TwoHandMoveset(item));
        p.animation=p.moveset?p.moveset.name:null;
        return p;
    }

    // --- Magic Conduits (sections 11 and 13) --------------------------------------------------------------------
    public static ConduitKind Conduit(ItemDefinition item)
    {
        if(!item)return ConduitKind.None;
        if(item.conduit!=ConduitKind.None || item.profilesAuthored)return item.conduit;
        return ConduitDefault(item).kind;
    }
    public static bool IsConduit(ItemDefinition item)=>Conduit(item)!=ConduitKind.None;
    public static ConduitAffinity Affinity(ItemDefinition item)
    {
        if(!item)return ConduitAffinity.Any;
        bool a=item.arcane>0,d=item.divine>0;
        return a==d?ConduitAffinity.Any:a?ConduitAffinity.Arcane:ConduitAffinity.Divine;
    }
    // Absolute conductivity of an item held this way, for magic of this category. Applied once by the caller.
    public static float Conductivity(ItemDefinition item,bool twoHanded,AbilityCategory school)
    {
        if(!IsConduit(item))return 0;
        var p=Profile(item,twoHanded);
        if(!p.supported)return 0;
        float c=Mathf.Max(0,p.conductivity);
        var aff=Affinity(item);
        bool off=aff==ConduitAffinity.Arcane && school==AbilityCategory.Divine || aff==ConduitAffinity.Divine && school==AbilityCategory.Arcane;
        return off?c*OffAffinity:c;
    }
    // The kind an item is: its explicit field, else read from the catalogue (the items made before the field existed).
    static ConduitKind KindOf(ItemDefinition item)
    {
        if(item.conduit!=ConduitKind.None)return item.conduit;
        string id=(item.id??"").ToLowerInvariant();
        if(id.Contains("staff"))return ConduitKind.Staff;
        if(id=="dungeon.symbol")return ConduitKind.Seal;
        if(id.Contains("scepter"))return ConduitKind.Scepter;
        // A blessed or enchanted weapon (the Mace carries divine power): a hybrid conduit like an enchanted sword.
        if(item.category==ItemKind.Weapon && (item.arcane>0 || item.divine>0))return ConduitKind.EnchantedBlade;
        // Any other off-hand focus with a magic value counts as a talisman.
        if(item.slot==GearSlot.OffHand && (item.arcane>0 || item.divine>0))return ConduitKind.Talisman;
        return ConduitKind.None;
    }
    // Section 13: a few casting advantages per conduit kind (R13.14), as (mana price, cast pace, channel efficiency,
    // healing, duration); a second hand on a two-handed-capable focus steadies it a little more. Written into a profile's
    // trait fields by the default, and into authored profiles by the builder (GripArmsBuild.BuildFive).
    public static (float mana,float cast,float channel,float heal,float duration) TraitDefault(ConduitKind kind,bool twoHanded)
    {
        var r=kind switch
        {
            ConduitKind.Staff=>(.92f,1f,1.1f,1f,1.05f),
            ConduitKind.Greatstaff=>(.9f,.9f,1.25f,1f,1.15f),
            ConduitKind.Wand=>(1.05f,1.2f,.9f,1f,.9f),
            ConduitKind.Grimoire=>(1f,.95f,1.15f,1f,1.3f),
            ConduitKind.Orb=>(.95f,1f,1.2f,1f,1.1f),
            ConduitKind.Seal=>(.95f,1.1f,1f,1.15f,1f),
            ConduitKind.Chime=>(1f,1f,1.1f,1.25f,1.1f),
            ConduitKind.Talisman=>(.95f,1.05f,1f,1.15f,1f),
            ConduitKind.Relic=>(.9f,.95f,1f,1.3f,1.15f),
            ConduitKind.Scepter=>(1f,1f,1.05f,1.1f,1.2f),
            ConduitKind.EnchantedBlade=>(1.1f,1.15f,.85f,1f,.9f),
            ConduitKind.EnchantedSpear=>(1.05f,1.05f,.9f,1f,1f),
            ConduitKind.RunicGauntlet=>(1.1f,1.25f,.85f,1f,.85f),
            _=>(1f,1f,1f,1f,1f)
        };
        if(twoHanded && kind!=ConduitKind.None)r=(r.Item1*.95f,r.Item2,r.Item3*1.05f,r.Item4,r.Item5);
        return r;
    }
    public static void ApplyTraits(GripProfile p,ConduitKind kind,bool twoHanded)
    {
        var t=TraitDefault(kind,twoHanded);
        p.manaCost=t.mana;p.castSpeed=t.cast;p.channel=t.channel;p.healing=t.heal;p.duration=t.duration;
    }
    // Section 13 table (GripTuning) mapped onto the catalogue.
    public static (ConduitKind kind,float one,float two) ConduitDefault(ItemDefinition item)
    {
        if(!item)return (ConduitKind.None,0,0);
        var kind=KindOf(item);
        if(kind==ConduitKind.None)return (kind,0,0);
        var t=GripTuning.Live;
        string id=(item.id??"").ToLowerInvariant();
        // Both old staffs in the game are apprentice staffs (the Loadout "Apprentice's Staff" and the Armory "Apprentice Staff").
        if(kind==ConduitKind.Staff && (id.Contains("apprentice") || (item.displayName??"").Contains("Apprentice")))return (kind,t.apprenticeStaff.x,t.apprenticeStaff.y);
        if(kind==ConduitKind.Staff && id.Contains("archmage"))return (kind,t.archmageStaff.x,t.archmageStaff.y);
        var row=t.Conduit(kind);
        return row==null?(kind,1,1):(kind,row.oneHand,row.twoHand);
    }
    // Section 14 starting overrides: Fireball is a bigger, slower blast from a two-handed staff, a fiery arc from a blessed
    // weapon, a quick spark from a seal, a fast bolt from a wand, a lingering patch from a grimoire, a slow controllable
    // orb, a short explosive punch from a gauntlet. Every other spell keeps its own delivery.
    static ManifestationOverride[] ManifestDefault(ItemDefinition item,ConduitKind kind,bool twoHanded)
    {
        ManifestationOverride F(Manifestation m,float radius,float speed,float range,float linger=0)=>
            new ManifestationOverride{spell="fireball",manifestation=m,radius=radius,speed=speed,range=range,linger=linger};
        switch(kind)
        {
            case ConduitKind.Staff:
                return twoHanded?new[]{F(Manifestation.Area,1.5f,.85f,1.1f)}:Array.Empty<ManifestationOverride>();
            case ConduitKind.Greatstaff:return new[]{F(Manifestation.Area,1.8f,.75f,1.2f)};
            case ConduitKind.EnchantedBlade:return new[]{F(Manifestation.Melee,1,1,.15f)};
            case ConduitKind.EnchantedSpear:return new[]{F(Manifestation.Projectile,.8f,1.2f,1.35f)};
            case ConduitKind.Seal:
            case ConduitKind.Talisman:
            case ConduitKind.Relic:
                return new[]{F(Manifestation.Projectile,.7f,1.5f,1)};
            case ConduitKind.Chime:return new[]{F(Manifestation.Area,.9f,1,.6f)};
            case ConduitKind.Scepter:return new[]{F(Manifestation.Area,1.2f,1,.8f,3)};
            case ConduitKind.Wand:return new[]{F(Manifestation.Projectile,.8f,1.6f,1.1f)};
            case ConduitKind.Grimoire:return new[]{F(Manifestation.Sustained,1.1f,.9f,1,twoHanded?5:4)};
            // The orb: slow and long-ranged, and the caster can bend its flight a little toward where they look.
            case ConduitKind.Orb:{var o=F(Manifestation.Projectile,1,.7f,1.25f);o.steer=twoHanded?GripTuning.Live.orbSteer.y:GripTuning.Live.orbSteer.x;return new[]{o};}
            case ConduitKind.RunicGauntlet:return new[]{F(Manifestation.Melee,.9f,1,.2f)};
        }
        return Array.Empty<ManifestationOverride>();
    }
}

// Section 8 / 14: where put-away gear is carried. Hip: a blade at the hip (the old place). Back: long arms, staffs and
// shields slung across the back. Belt: small items hung at the front of the belt.
public enum StowPoint { Auto, Hip, Back, Belt }
public static class Stows
{
    public static StowPoint Point(ItemDefinition item)
    {
        if(!item)return StowPoint.Hip;
        if(item.stow!=StowPoint.Auto)return item.stow;
        if(item.category==ItemKind.Light)return StowPoint.Belt;
        if(item.category==ItemKind.Armor)return item.blockBonus>0 || item.defense>0?StowPoint.Back:StowPoint.Belt;
        var kind=Grips.Conduit(item);
        if(kind is ConduitKind.Wand or ConduitKind.Grimoire or ConduitKind.Orb or ConduitKind.RunicGauntlet)return StowPoint.Belt;
        if(item.weapon==WeaponClass.Dagger || (item.id??"").ToLowerInvariant().Contains("pick"))return StowPoint.Belt;
        if(item.twoHanded || item.reach>=1.8f || item.weapon is WeaponClass.Polearm or WeaponClass.Bow or WeaponClass.Greatsword or WeaponClass.Hammer)return StowPoint.Back;
        return StowPoint.Hip;
    }
    // Staffs, spears and bows are slung head up; blades, axes and hammers hilt up, head down.
    public static bool HeadUp(ItemDefinition item)=>item && (item.weapon is WeaponClass.Polearm or WeaponClass.Bow);
}
