using System.Collections.Generic;
using UnityEngine;

// Sections 11-14: Magic Knowledge (the spell is learned: CharacterSkills), Magic Conductivity (the active conduit and
// grip, Grips.Conductivity) and Spell Manifestation (how this conduit delivers this spell, SpellConduits.Deliver).
// Equipping a Magic Conduit never teaches a spell. Stowed or carried conduits never qualify: only items in hand do.

// What a spell asks of the hands' equipment, independent of how it is activated.
public enum ConduitNeed { None, AnyConduit, Specific }

// How one spell is delivered through one conduit and grip.
public readonly struct Delivery
{
    public readonly Manifestation manifestation;
    public readonly float radius, speed, range, linger, steer;
    public readonly string source;   // "spell" or the item and grip that overrode it
    public Delivery(Manifestation m,float radius,float speed,float range,float linger,string source)
    {manifestation=m;this.radius=radius;this.speed=speed;this.range=range;this.linger=linger;this.source=source;steer=0;}
    public Delivery(Manifestation m,float radius,float speed,float range,float linger,float steer,string source):this(m,radius,speed,range,linger,source){this.steer=Mathf.Max(0,steer);}
    public override string ToString()=>$"{manifestation} r x{radius:0.##} v x{speed:0.##} reach x{range:0.##}{(linger>0?$" lingers {linger:0.#} s":"")}{(steer>0?$" steers {steer:0} deg/s":"")} ({source})";
}

public static class SpellConduits
{
    // Spells that need particular equipment, with the reason (section 12). Everything else that is magic and not on
    // the None list takes any Magic Conduit in hand.
    static readonly Dictionary<string,ConduitKind[]> specific=new()
    {
        // A long rite over the fallen: a holy focus.
        {"resurrection",new[]{ConduitKind.Seal,ConduitKind.Scepter,ConduitKind.Chime,ConduitKind.Talisman,ConduitKind.Relic}},
        // A summoning read from a book or worked through a staff.
        {"summon_wraith",new[]{ConduitKind.Grimoire,ConduitKind.Staff,ConduitKind.Greatstaff}},
        // A staff ritual: a dark star held open from a braced staff or an orb.
        {"singularity",new[]{ConduitKind.Staff,ConduitKind.Greatstaff,ConduitKind.Orb}},
    };
    // Minor light, simple utilities, the basic magical attack and minor healing need no conduit.
    static readonly HashSet<string> free=new()
    {
        "arcane_bolt","healing_light","mage_light","divine_light","blink","purification","telekinesis","detect_treasure","recall",
        // Blade arts: the weapon in hand is the medium (a conduit in hand still lends its conductivity).
        "fire_infusion","divine_smite",
    };
    public static ConduitNeed Need(AbilityDefinition a)
    {
        if(a==null || a.category==AbilityCategory.Martial)return ConduitNeed.None;
        if(specific.ContainsKey(a.id))return ConduitNeed.Specific;
        return free.Contains(a.id)?ConduitNeed.None:ConduitNeed.AnyConduit;
    }
    public static IReadOnlyList<ConduitKind> Kinds(AbilityDefinition a)=>a!=null && specific.TryGetValue(a.id,out var k)?k:System.Array.Empty<ConduitKind>();
    public static bool Accepts(AbilityDefinition a,ItemDefinition conduit)
    {
        var kind=Grips.Conduit(conduit);
        if(kind==ConduitKind.None)return false;
        if(Need(a)!=ConduitNeed.Specific)return true;
        foreach(var k in Kinds(a))if(k==kind)return true;
        return false;
    }
    public static string NeedText(AbilityDefinition a)=>Need(a) switch {
        ConduitNeed.AnyConduit=>"Any Magic Conduit in hand",
        ConduitNeed.Specific=>"Magic Conduit: "+string.Join(", ",Kinds(a)),
        _=>"No Magic Conduit needed"};

    // The spell's own delivery, from how it is targeted.
    public static Manifestation Default(AbilityDefinition a)
    {
        if(a==null)return Manifestation.Default;
        return a.targeting switch {
            AbilityTargeting.Projectile=>Manifestation.Projectile,
            AbilityTargeting.Chain=>Manifestation.Beam,
            AbilityTargeting.Melee=>Manifestation.Melee,
            AbilityTargeting.Ground=>a.duration>0?Manifestation.Sustained:Manifestation.Area,
            AbilityTargeting.AroundSelf=>a.id=="consecration" || a.id=="smoke_veil"?Manifestation.Sustained:Manifestation.Area,
            _=>Manifestation.Self};
    }
    // The delivery through this conduit held this way: an item-and-grip override for this spell, else one for every
    // spell, else the spell's own. One learned spell, one cast identity, whatever comes out.
    public static Delivery Deliver(AbilityDefinition a,ItemDefinition conduit,bool twoHanded)
    {
        var mine=new Delivery(Default(a),1,1,1,0,"spell");
        if(a==null || !Grips.IsConduit(conduit))return mine;
        var p=Grips.Profile(conduit,twoHanded);
        if(!p.supported || p.manifestations==null)return mine;
        ManifestationOverride any=null,exact=null;
        foreach(var o in p.manifestations)
        {
            if(o==null)continue;
            if(string.IsNullOrEmpty(o.spell))any??=o;
            else if(o.spell==a.id)exact??=o;
        }
        var use=exact??any;
        if(use==null)return mine;
        var m=use.manifestation==Manifestation.Default?mine.manifestation:use.manifestation;
        return new Delivery(m,Pos(use.radius),Pos(use.speed),Pos(use.range),Mathf.Max(0,use.linger),use.steer,$"{conduit.displayName} {(twoHanded?"two-handed":"one-handed")}");
    }
    static float Pos(float v)=>v>0?v:1;
}

// Installs the real resolvers behind the lead's CastingContext contract.
public static class EquipmentCasting
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Install()
    {
        CastingContext.Hands=Hands;
        CastingContext.Resolve=Resolve;
    }

    // What each hand holds right now. A two-handed off-hand item (a braced staff) is reported in off with
    // offTwoHanded; it is driven from the weapon grip like any two-handed weapon. A pair of daggers fills both hands.
    public static HandOccupancy Hands(CombatController actor)
    {
        var o=new HandOccupancy();
        if(!actor)return o;
        var bag=actor.GetComponent<Inventory>();
        if(!bag){o.main=actor.Weapon;o.mainFree=o.mainEmpty=!o.main;o.offFree=o.offEmpty=true;return o;}
        // Cumbersome treasure hauled in both arms (Handling): nothing is operated and no hand is free, though both are
        // physically holding the load.
        if(Hauling.Busy(actor))return o;
        var main=bag.Gear(GearSlot.MainHand);var off=bag.Gear(GearSlot.OffHand);
        bool mainIn=main!=null && !main.sheathed, offIn=off!=null && !off.sheathed;
        if(offIn && off.twoHands && Grips.TwoHandOk(off.definition))
        {
            o.off=off.definition;o.offTwoHanded=true;
            return o;
        }
        if(mainIn)
        {
            o.main=main.definition;
            o.mainTwoHanded=Grips.MustTwoHand(main.definition) && !main.definition.paired || main.twoHands && Grips.TwoHandOk(main.definition);
            if(main.definition.paired)o.off=main.definition;
        }
        if(offIn && !o.mainTwoHanded && o.off==null)o.off=off.definition;
        o.mainFree=o.main==null && !o.offTwoHanded;
        o.offFree=o.off==null && !o.mainTwoHanded;
        o.mainEmpty=o.mainFree; o.offEmpty=o.offFree;
        return o;
    }

    public static CastContext Resolve(CombatController actor,AbilityDefinition spell)
    {
        var c=new CastContext{conductivity=1,manifestation=SpellConduits.Default(spell)};
        if(!actor || spell==null){c.reason="No caster";return c;}
        var h=Hands(actor);
        var bag=actor.GetComponent<Inventory>();
        var weapon=bag?bag.ActiveWeapon:actor.Weapon;
        // The hands' own requirements first, in the order they were always checked.
        switch(spell.requirement)
        {
            case AbilityRequirement.Shield:
            {
                var s=bag?bag.Gear(GearSlot.OffHand):null;
                if(s==null || !s.definition || s.definition.category!=ItemKind.Armor){c.reason="Needs a shield";return c;}
                if(s.sheathed){c.reason="The shield is stowed";return c;}
                if(bag.Broken(GearSlot.OffHand)){c.reason="Shield is broken";return c;}
                c.hand=CastHand.Off;break;
            }
            case AbilityRequirement.MeleeWeapon:
                if(!weapon){c.reason="Draw a weapon";return c;}
                c.hand=h.offTwoHanded?CastHand.Off:CastHand.Main;break;
            case AbilityRequirement.Unarmed:
                if(weapon){c.reason="Put the weapon away";return c;}
                break;
        }
        if(spell.category==AbilityCategory.Martial)
        {
            if(c.hand==CastHand.None)c.hand=h.mainFree && !h.offFree?CastHand.Main:h.main?CastHand.Main:CastHand.Off;
            c.valid=true;return c;
        }
        // Magic: the best compatible Magic Conduit actually in hand, never both hands' conductivity together.
        // On equal footing the off hand casts: it is the predictable casting hand beside a weapon.
        var need=SpellConduits.Need(spell);
        ItemDefinition best=null;CastHand bestHand=CastHand.None;bool bestTwo=false;float bestC=0;
        void Consider(ItemDefinition item,CastHand hand,bool two)
        {
            if(!item || !SpellConduits.Accepts(spell,item))return;
            float k=Grips.Conductivity(item,two,spell.category);
            if(k>bestC){best=item;bestHand=hand;bestTwo=two;bestC=k;}
        }
        Consider(h.off,CastHand.Off,h.offTwoHanded);
        if(h.main!=h.off)Consider(h.main,CastHand.Main,h.mainTwoHanded);
        // The explicit casting hand comes first (R12.10): a compatible conduit in the chosen hand casts even when the other
        // hand's conducts better. Without a choice, or with nothing compatible there, the predictable rule above stands.
        var chosen=Chosen(actor);
        if(chosen!=CastHand.None)
        {
            var item=chosen==CastHand.Main?h.main:h.off;bool two=chosen==CastHand.Main?h.mainTwoHanded:h.offTwoHanded;
            if(item && SpellConduits.Accepts(spell,item)){best=item;bestHand=chosen;bestTwo=two;bestC=Grips.Conductivity(item,two,spell.category);}
        }
        bool handFree=h.offFree || h.mainFree;
        // A spell cast by gesture needs a free hand, or a conduit in hand to cast through.
        if(spell.requirement==AbilityRequirement.FreeHand && !handFree && best==null)
        {c.reason=need!=ConduitNeed.None && Stowed(bag,spell)?"The Magic Conduit is stowed":h.mainTwoHanded || h.offTwoHanded?"Both hands are on the weapon":"Both hands are full";return c;}
        if(need!=ConduitNeed.None && best==null)
        {
            c.reason=Stowed(bag,spell)?"The Magic Conduit is stowed":need==ConduitNeed.Specific?"Needs "+string.Join(" or ",SpellConduits.Kinds(spell)).ToLower()+" in hand":"Needs a Magic Conduit in hand";
            return c;
        }
        if(best!=null && (need!=ConduitNeed.None || bestC>Grips.Unaided))
        {
            c.conduit=best;c.hand=bestHand;c.twoHanded=bestTwo;c.conductivity=bestC;
            c.manifestation=SpellConduits.Deliver(spell,best,bestTwo).manifestation;
        }
        else
        {
            c.conductivity=Grips.Unaided;
            c.hand=h.offFree?CastHand.Off:h.mainFree?CastHand.Main:best!=null?bestHand:h.offTwoHanded?CastHand.Off:CastHand.Main;
        }
        c.valid=true;
        return c;
    }
    // The explicit casting hand per caster (None: the best compatible conduit in hand). Not saved: a session choice.
    static readonly Dictionary<CombatController,CastHand> chosen=new();
    public static CastHand Chosen(CombatController actor)=>actor && chosen.TryGetValue(actor,out var h)?h:CastHand.None;
    public static void Choose(CombatController actor,CastHand hand)
    {
        if(!actor)return;
        if(hand==CastHand.None)chosen.Remove(actor);else chosen[actor]=hand;
        CastingContext.RaiseChanged(actor);
    }
    public static CastHand CycleHand(CombatController actor)
    {
        var next=Chosen(actor) switch{CastHand.None=>CastHand.Main,CastHand.Main=>CastHand.Off,_=>CastHand.None};
        Choose(actor,next);
        return next;
    }
    // A conduit the spell would accept is carried but put away by a grip.
    static bool Stowed(Inventory bag,AbilityDefinition spell)
    {
        if(!bag)return false;
        foreach(var i in bag.items)
            if(i.equipped && i.sheathed && i.definition && SpellConduits.Accepts(spell,i.definition))return true;
        return false;
    }
    // Section 13 per-conduit casting traits (R13.14) of the conduit a spell is cast through, in its grip: the mana price,
    // cast pace, channel upkeep efficiency, healing and duration (GripProfile trait fields). All ones with no conduit.
    public static (float mana,float cast,float channel,float heal,float duration) Traits(ItemDefinition conduit,bool twoHanded)
    {
        if(!Grips.IsConduit(conduit))return (1,1,1,1,1);
        var p=Grips.Profile(conduit,twoHanded);
        static float P(float v)=>v>0?v:1;
        return (P(p.manaCost),P(p.castSpeed),P(p.channel),P(p.healing),P(p.duration));
    }
    public static (float mana,float cast,float channel,float heal,float duration) Traits(CombatController actor,AbilityDefinition spell)
    {
        var c=CastingContext.For(actor,spell);
        return c.conduit?Traits(c.conduit,c.twoHanded):(1,1,1,1,1);
    }
    // The conduit a caster works through when no particular spell is asked (the mana price on GearEffects.Mana): the chosen
    // hand's, else the main hand's, else the off hand's.
    public static (ItemDefinition item,bool twoHanded) Focus(CombatController actor)
    {
        if(!actor)return (null,false);
        var h=CastingContext.HandsOf(actor);
        bool m=Grips.IsConduit(h.main),o=Grips.IsConduit(h.off);
        var pick=Chosen(actor);
        if(pick==CastHand.Off && o)return (h.off,h.offTwoHanded);
        if(pick==CastHand.Main && m)return (h.main,h.mainTwoHanded);
        return m?(h.main,h.mainTwoHanded):o?(h.off,h.offTwoHanded):(null,false);
    }
    // The price of the conduit that does the work for this spell (none for a spell that needs no conduit). AbilityCaster.Cost
    // should read this through GearEffects.Mana(who, spell); until it does, GearEffects.Mana(who) prices by the focus.
    public static float ManaPrice(Component who,AbilityDefinition spell)
    {
        var actor=who?who.GetComponent<CombatController>():null;
        return actor && spell!=null?Traits(actor,spell).mana:1;
    }
    public static float ManaPrice(Component who)
    {
        var actor=who?who.GetComponent<CombatController>():null;
        var (item,two)=Focus(actor);
        return Traits(item,two).mana;
    }
    // The delivery the resolved context implies, with its scales (casting reads this beside For()).
    public static Delivery Delivery(CombatController actor,AbilityDefinition spell)
    {
        var c=CastingContext.For(actor,spell);
        return c.conduit?SpellConduits.Deliver(spell,c.conduit,c.twoHanded):new Delivery(SpellConduits.Default(spell),1,1,1,0,"spell");
    }
}
