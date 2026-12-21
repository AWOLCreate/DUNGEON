using UnityEngine;

// Lead-owned contract between equipment (who holds what, how), casting (what a spell is delivered through) and the rig
// (which hand is free). Equipment installs the real resolvers; until then the fallbacks keep today's behaviour.
// Gameplay code asks here instead of reading gear slots itself, so a grip change is seen the same way everywhere.
public enum CastHand { None, Main, Off }
public enum Manifestation { Default, Projectile, Beam, Area, Self, Melee, Sustained }

// What each hand is doing right now. Derived from the active item, grip and action, never cached across equips.
public struct HandOccupancy
{
    public ItemDefinition main, off;   // items actually in hand (stowed gear is not here)
    public bool mainTwoHanded, offTwoHanded;
    public bool mainFree, offFree;      // free = may swing, balance, or assist a cast
    public bool mainEmpty, offEmpty;    // physically empty: nothing held, nothing gripping it (rig poses from this)
    public override string ToString()=>$"main {(main?main.displayName:"-")}{(mainTwoHanded?" 2H":"")} off {(off?off.displayName:"-")}{(offTwoHanded?" 2H":"")} free {(mainFree?"M":"")}{(offFree?"O":"")}";
}

// How one spell would be delivered for one actor at this moment. Snapshot it at commitment.
public struct CastContext
{
    public bool valid;
    public string reason;              // first reason it is not valid; null when valid
    public CastHand hand;
    public ItemDefinition conduit;     // the Magic Conduit doing the work, null when the spell needs none
    public bool twoHanded;
    public float conductivity;         // applied once: power = base + attribute contribution x conductivity
    public Manifestation manifestation;
}

public static class CastingContext
{
    public delegate HandOccupancy HandsResolver(CombatController actor);
    public delegate CastContext CastResolver(CombatController actor, AbilityDefinition spell);
    public static HandsResolver Hands;     // installed by equipment
    public static CastResolver Resolve;    // installed by equipment
    // Raised by equipment whenever an actor's hands, grip or active conduit change (grip switch, equip, drop, break).
    public static event System.Action<CombatController> Changed;
    public static void RaiseChanged(CombatController actor)=>Changed?.Invoke(actor);

    public static HandOccupancy HandsOf(CombatController actor)
    {
        if(Hands!=null)return Hands(actor);
        var o=new HandOccupancy();
        if(!actor)return o;
        o.main=actor.Weapon;
        var bag=actor.GetComponent<Inventory>();
        var off=bag?bag.Gear(GearSlot.OffHand):null;
        o.off=off!=null?off.definition:null;
        o.offFree=CastPose.HandFree(o.main,o.off);
        o.mainFree=!o.main;
        o.mainEmpty=!o.main && !o.offTwoHanded; o.offEmpty=!o.off && !o.mainTwoHanded;
        return o;
    }

    public static CastContext For(CombatController actor, AbilityDefinition spell)
    {
        if(Resolve!=null)return Resolve(actor,spell);
        var c=new CastContext{conductivity=1,manifestation=Manifestation.Default};
        if(!actor || spell==null){c.reason="No caster";return c;}
        var h=HandsOf(actor);
        if(spell.requirement==AbilityRequirement.FreeHand && !h.offFree){c.reason="Both hands are full";return c;}
        c.valid=true;
        c.hand=h.offFree?CastHand.Off:CastHand.Main;
        return c;
    }
}
