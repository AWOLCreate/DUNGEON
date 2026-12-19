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
public static class Grips
{
    // Conductivity off a conduit's affinity (a staff channelling a divine prayer), as a share of its own.
    public const float OffAffinity=.8f;
    // Conductivity of an unaided hand for a spell that needs no conduit.
    public const float Unaided=1f;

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
            // A pair is one blade in each hand: both hands are taken, there is nothing to change grip to.
            if(item.twoHanded || item.paired || item.weapon==WeaponClass.Bow)return HandRule.TwoHanded;
            string id=(item.id??"").ToLowerInvariant();
            // Small handles: rapier, mining picks (one-handed tools). Never two hands on them.
            if(id.Contains("rapier") || id.Contains("pick"))return HandRule.OneHanded;
            if(item.weapon==WeaponClass.Sword || item.weapon==WeaponClass.Mace || item.weapon==WeaponClass.Axe || item.weapon==WeaponClass.Polearm)return HandRule.Versatile;
            return HandRule.OneHanded;
        }
        // Off-hand pieces in the catalogue: seals, a buckler-sized ward, a wooden shield, torch and lantern.
        return HandRule.OneHanded;
    }
    public static bool OneHandOk(ItemDefinition item)=>Rule(item)!=HandRule.TwoHanded;
    public static bool TwoHandOk(ItemDefinition item)=>Rule(item)!=HandRule.OneHanded;
    public static bool MustTwoHand(ItemDefinition item)=>Rule(item)==HandRule.TwoHanded;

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
    // Section 9 starting table, two-handed relative to one-handed: damage, attack speed, posture, stamina, guard.
    static (float dmg,float spd,float pos,float sta,float grd)? Row(ItemDefinition item)
    {
        string id=(item.id??"").ToLowerInvariant();
        if(id.Contains("shortsword"))return (.05f,.05f,.10f,-.05f,.10f);
        if(id.Contains("broadsword"))return (.18f,-.05f,.25f,.10f,.20f);
        if(id.Contains("longsword"))return (.15f,.05f,.20f,.05f,.20f);
        if(id.Contains("bastard"))return (.25f,0,.30f,.10f,.25f);
        if(id.Contains("katana"))return (.12f,.08f,.18f,-.05f,.15f);
        if(id.Contains("scimitar") || id.Contains("sabre"))return (.08f,.10f,.10f,-.05f,.05f);
        if(id.Contains("battleaxe"))return (.20f,-.05f,.30f,.15f,.15f);
        if(id.Contains("warhammer"))return (.25f,-.10f,.40f,.20f,.25f);
        if(id.Contains("spear"))return (.12f,.05f,.20f,-.05f,.15f);
        if(id.Contains("staff"))return (.15f,.15f,.25f,-.10f,.30f);
        if(item.weapon==WeaponClass.Mace)return (.15f,0,.35f,.10f,.20f);
        // Arming swords (the iron sword, the Wayfarer) and any other one-handed sword.
        if(item.weapon==WeaponClass.Sword)return (.10f,0,.15f,0,.15f);
        if(item.weapon==WeaponClass.Axe)return (.20f,-.05f,.30f,.15f,.15f);
        return null;
    }
    // The two-handed combo set for a versatile family, from the movesets that exist (section 10).
    public static string TwoHandMoveset(CombatMoveset oneHand)=>!oneHand?null:oneHand.name switch {
        "Sword"=>"MovesGreatsword", "MovesMace"=>"MovesWarhammer", "MovesStaff"=>"MovesSpear", _=>null};
    static CombatMoveset Moves(string name)=>string.IsNullOrEmpty(name)?null:Resources.Load<CombatMoveset>("Loadout/"+name);

    public static GripProfile Default(ItemDefinition item,bool twoHanded)
    {
        var p=new GripProfile();
        var (kind,one,two)=ConduitDefault(item);
        p.conductivity=twoHanded?two:one;
        p.manifestations=ManifestDefault(item,kind,twoHanded);
        // A two-handed-only item: its base numbers are its designed two-handed performance, applied once.
        if(!twoHanded || MustTwoHand(item))return p;
        var row=Row(item);
        if(row is var (dmg,spd,pos,sta,grd))
        {
            p.damage=1+dmg;p.attackSpeed=1+spd;p.posture=1+pos;p.stamina=1+sta;p.guard=1+grd;
        }
        else {p.damage=1.1f;p.posture=1.15f;p.guard=1.15f;}
        // Two hands lend Strength a little more of the work: one grade up, never past S.
        var g=WeaponScaling.Of(item);
        if(g.str!=ScaleGrade.None && g.str<ScaleGrade.S)p.strScale=g.str+1;
        p.moveset=Moves(TwoHandMoveset(item.moveset));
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
    // Section 13 table mapped onto the catalogue. Kinds with no item in the game (wand, grimoire, orb, greatstaff,
    // enchanted spear, Runic Gauntlet) are supported by the data and the resolver but have nothing to attach to yet.
    public static (ConduitKind kind,float one,float two) ConduitDefault(ItemDefinition item)
    {
        if(!item)return (ConduitKind.None,0,0);
        string id=(item.id??"").ToLowerInvariant();
        // Both staffs in the game are apprentice staffs (the Loadout "Apprentice's Staff" and the Armory "Apprentice Staff").
        if(id.Contains("staff") && (id.Contains("apprentice") || (item.displayName??"").Contains("Apprentice")))return (ConduitKind.Staff,.85f,1f);
        if(id.Contains("staff"))return (ConduitKind.Staff,1f,1.2f);                      // Standard staff
        if(id=="dungeon.symbol")return (ConduitKind.Seal,1f,0);                          // Sacred seal
        if(id.Contains("scepter"))return (ConduitKind.Scepter,.9f,1f);                   // no row: between seal and staff
        // A blessed or enchanted weapon (the Mace carries divine power): a hybrid conduit like an enchanted sword.
        if(item.category==ItemKind.Weapon && (item.arcane>0 || item.divine>0))return (ConduitKind.EnchantedBlade,.75f,.85f);
        // Any other off-hand focus with a magic value (none today) counts as a talisman.
        if(item.slot==GearSlot.OffHand && (item.arcane>0 || item.divine>0))return (ConduitKind.Talisman,.9f,0);
        return (ConduitKind.None,0,0);
    }
    // Section 14 starting overrides on the gear that exists: Fireball is a bigger, slower blast from a two-handed
    // staff, a fiery arc from a blessed weapon, a quick spark from a seal. Every other spell keeps its own delivery.
    static ManifestationOverride[] ManifestDefault(ItemDefinition item,ConduitKind kind,bool twoHanded)
    {
        switch(kind)
        {
            case ConduitKind.Staff:
                return twoHanded?new[]{new ManifestationOverride{spell="fireball",manifestation=Manifestation.Area,radius=1.5f,speed=.85f,range=1.1f}}
                    :Array.Empty<ManifestationOverride>();
            case ConduitKind.EnchantedBlade:
                return new[]{new ManifestationOverride{spell="fireball",manifestation=Manifestation.Melee,radius=1,speed=1,range=.15f}};
            case ConduitKind.Seal:
            case ConduitKind.Talisman:
                return new[]{new ManifestationOverride{spell="fireball",manifestation=Manifestation.Projectile,radius=.7f,speed=1.5f,range=1}};
            case ConduitKind.Scepter:
                return new[]{new ManifestationOverride{spell="fireball",manifestation=Manifestation.Area,radius=1.2f,speed=1,range=.8f,linger=3}};
        }
        return Array.Empty<ManifestationOverride>();
    }
}
