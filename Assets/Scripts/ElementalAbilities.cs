using System;
using System.Collections.Generic;
using UnityEngine;

// Super prompt section 6: the two schools the body language asks for that the catalogue did not have. Earth Magic (a
// grounded push) and Wind Magic (a circular follow-through), three abilities each, added after the fifty so no index
// already in use moves. They are resolved by the caster's ordinary rules for a projectile and for a burst around the
// caster: the same costs, cooldowns, interruption, mastery, line of sight and collision as every other spell.
public static class ElementalAbilities
{
    const AbilityCategory R=AbilityCategory.Arcane;
    static readonly Color Stone=new(.74f,.6f,.4f),Gale=new(.8f,.96f,.9f);
    public static IEnumerable<AbilityDefinition> Define(Func<string,string,AbilityCategory,AbilityTargeting,float,float,string,AbilityDefinition> A)
    {
        AbilityDefinition S(AbilityDiscipline school,Color tint,AbilityDefinition a,Action<AbilityDefinition> set)
        {
            a.discipline=school;a.tint=tint;
            set(a);
            return a;
        }
        // Earth Magic
        yield return S(AbilityDiscipline.EarthMagic,Stone,A("stone_spear","Stone Spear",R,AbilityTargeting.Projectile,14,3,"A spike of rock thrown from the casting hand. It flies straight and lands hard on a foe's balance."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=26;a.amount=18;a.posture=1.6f;a.stagger=.4f;a.projectileSpeed=26;a.price=220;a.pose="Cross";a.impactCue="Heavy";});
        yield return S(AbilityDiscipline.EarthMagic,Stone,A("tremor","Tremor",R,AbilityTargeting.AroundSelf,26,12,"Drive your weight into the floor. Everything standing near you is shaken off its balance."),
            a=>{a.radius=4;a.amount=8;a.posture=2.2f;a.stagger=.8f;a.castTime=.5f;a.price=300;a.pose="Cross";a.impactCue="Heavy";});
        yield return S(AbilityDiscipline.EarthMagic,Stone,A("boulder","Boulder",R,AbilityTargeting.Projectile,32,10,"Heave a slow boulder ahead of you. It breaks where it lands and batters every foe near it."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=20;a.radius=2.5f;a.amount=28;a.posture=2;a.stagger=.8f;a.projectileSpeed=11;a.castTime=.7f;a.recovery=.4f;a.price=420;a.pose="Cross";a.impactCue="Heavy";a.rank=GuildRank.E;});
        // Wind Magic
        yield return S(AbilityDiscipline.WindMagic,Gale,A("wind_blade","Wind Blade",R,AbilityTargeting.Projectile,12,2.5f,"A thin edge of air cut loose from the casting hand. Very fast, and gone at the first wall."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=28;a.amount=13;a.posture=.5f;a.projectileSpeed=40;a.price=200;a.pose="Cross";a.impactCue="Draft";});
        yield return S(AbilityDiscipline.WindMagic,Gale,A("gale","Gale",R,AbilityTargeting.AroundSelf,22,11,"Turn the air about you once, hard. Foes close by are cut and knocked back on their heels."),
            a=>{a.radius=5;a.amount=6;a.posture=1;a.stagger=.6f;a.price=260;a.pose="Cross";a.impactCue="Draft";});
        yield return S(AbilityDiscipline.WindMagic,Gale,A("squall","Squall",R,AbilityTargeting.Projectile,28,9,"A knot of wind sent rolling ahead. It bursts where it meets something and throws its force over everything near."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=22;a.radius=3;a.amount=16;a.posture=1.4f;a.stagger=.7f;a.projectileSpeed=16;a.castTime=.5f;a.price=380;a.pose="Cross";a.impactCue="Draft";a.rank=GuildRank.E;});
    }
}
