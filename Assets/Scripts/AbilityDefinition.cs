using System.Collections.Generic;
using UnityEngine;

public enum AbilityCategory { Martial, Arcane, Divine }
public enum AbilityTargeting { Self, Melee, Projectile, Ally, AroundSelf, Ground, Chain, Movement }
public enum AbilityResource { Stamina, Mana }
public enum AbilityRequirement { None, Shield, MeleeWeapon, FreeHand, Unarmed }
// Phase X Part Q: the schools an ability belongs to. Only for finding and grouping them: any character may learn any mix.
public enum AbilityDiscipline { WeaponArts, MartialArts, ShadowArts, Arcana, Pyromancy, Cryomancy, StormMagic, GravityMagic, Necromancy, DivineMagic, UtilityMagic, EarthMagic, WindMagic }
public enum StartingPreset { None, Knight, Mage, Priest, Thief }

// One learnable ability. Numbers are first-pass balance; see Art/PhaseVIII/SKILLS_AND_MAGIC.md.
[System.Serializable]
public sealed class AbilityDefinition
{
    public string id, displayName, description;
    public AbilityCategory category;
    public AbilityTargeting targeting;
    public AbilityResource resource;
    public AbilityRequirement requirement;
    public float cost, cooldown, castTime, duration, recovery;
    // Reach of a melee or area ability, or flight range of a projectile, in metres.
    public float range, radius;
    public int amount;              // Damage, or healing for divine support abilities.
    public float posture, stagger;  // Posture pressure multiplier and stagger dealt.
    public float projectileSpeed;
    public string scaling;          // Attribute the ability will scale with once attributes exist.
    public int price;               // Guild merchant price in gold.
    public string pose, castCue, impactCue;
    public Color tint=Color.white;
    // Set when a dependency the ability needs does not exist yet: it can be seen, not learned.
    public string unavailable;
    public AbilityDiscipline discipline;
    // Where it can be had. Abilities the lectern does not teach come only from shards: hidden caches, shrines, bosses, treasure and contracts.
    public bool lectern=true;
    public GuildRank rank;
    public string School=>discipline switch{AbilityDiscipline.WeaponArts=>"Weapon Arts",AbilityDiscipline.MartialArts=>"Martial Arts",AbilityDiscipline.ShadowArts=>"Shadow Arts",AbilityDiscipline.StormMagic=>"Storm Magic",AbilityDiscipline.GravityMagic=>"Gravity Magic",AbilityDiscipline.DivineMagic=>"Divine Magic",AbilityDiscipline.UtilityMagic=>"Utility Magic",AbilityDiscipline.EarthMagic=>"Earth Magic",AbilityDiscipline.WindMagic=>"Wind Magic",_=>discipline.ToString()};
    public string Source=>!lectern?"Found only: Skill Shards from caches, shrines, bosses, treasure and contracts":rank>GuildRank.F?$"Spellwright's Lectern from rank {rank}, or a Skill Shard":"Spellwright's Lectern, or a Skill Shard";
    public bool Heals=>category==AbilityCategory.Divine && (targeting==AbilityTargeting.Ally || id=="mass_heal");
    public string Requirement=>requirement switch {
        AbilityRequirement.Shield=>"Shield in off hand",
        AbilityRequirement.MeleeWeapon=>"Melee weapon in main hand",
        AbilityRequirement.FreeHand=>"A free or catalyst hand",
        AbilityRequirement.Unarmed=>"Empty hands",
        _=>"None"};
    public string Summary
    {
        get
        {
            string effect=amount<=0?"":Heals?$"Heals {amount}":$"{amount} damage";
            if(posture>0)effect+=(effect.Length>0?"   ":"")+$"Posture x{posture:0.#}";
            if(duration>0)effect+=(effect.Length>0?"   ":"")+$"{duration:0.#} s";
            return effect;
        }
    }
}

public static class AbilityLibrary
{
    public const float ManaMaximum=100, ManaRegen=.75f, ManaDelay=3;
    static Dictionary<string,AbilityDefinition> byId;
    static List<AbilityDefinition> all;
    public static IReadOnlyList<AbilityDefinition> All {get{Build();return all;}}
    public static AbilityDefinition Get(string id)
    {
        Build();
        return id!=null && byId.TryGetValue(id,out var a)?a:null;
    }
    public static string StartingAbility(StartingPreset preset)=>preset switch {
        StartingPreset.Knight=>"shield_bash", StartingPreset.Mage=>"arcane_bolt", StartingPreset.Priest=>"healing_light", StartingPreset.Thief=>"ambush", _=>null};
    internal static AbilityDefinition A(string id,string name,AbilityCategory cat,AbilityTargeting t,float cost,float cooldown,string text)
    {
        return new AbilityDefinition{id=id,displayName=name,category=cat,targeting=t,cost=cost,cooldown=cooldown,description=text,
            resource=cat==AbilityCategory.Martial?AbilityResource.Stamina:AbilityResource.Mana,
            castTime=cat==AbilityCategory.Martial?.18f:.35f,recovery=.25f,
            scaling=cat==AbilityCategory.Martial?"Strength":cat==AbilityCategory.Arcane?"Intellect":"Faith",
            castCue=cat==AbilityCategory.Martial?"Swing":cat==AbilityCategory.Arcane?"Primed":"Arise",
            impactCue=cat==AbilityCategory.Martial?"Smash":cat==AbilityCategory.Arcane?"Crush":"Revive",
            tint=cat==AbilityCategory.Martial?new Color(1,.72f,.3f):cat==AbilityCategory.Arcane?new Color(.55f,.6f,1):new Color(1,.93f,.6f)};
    }
    static void Build()
    {
        if(all!=null)return;
        const AbilityCategory M=AbilityCategory.Martial, R=AbilityCategory.Arcane, D=AbilityCategory.Divine;
        all=new List<AbilityDefinition>
        {
            // Martial
            Edit(A("shield_bash","Shield Bash",M,AbilityTargeting.Melee,22,6,"Drive the shield into the foe in front of you. Light damage, heavy posture pressure, staggers."),
                a=>{a.requirement=AbilityRequirement.Shield;a.range=1.9f;a.radius=70;a.amount=8;a.posture=3.2f;a.stagger=1;a.price=0;a.pose="Haymaker";a.impactCue="ClashWood";}),
            Edit(A("whirlwind","Whirlwind",M,AbilityTargeting.AroundSelf,35,10,"Spin with the blade extended and strike everything around you."),
                a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.radius=2.4f;a.amount=16;a.posture=1.2f;a.stagger=.5f;a.castTime=.3f;a.price=140;a.pose="Sweep";a.impactCue="Cut";}),
            Edit(A("power_strike","Power Strike",M,AbilityTargeting.Melee,28,7,"A committed overhead blow: slow to start, very hard to stand under."),
                a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.range=2.3f;a.radius=50;a.amount=30;a.posture=2.2f;a.stagger=1;a.castTime=.45f;a.price=180;a.pose="DownStrike";a.impactCue="Heavy";}),
            Edit(A("phantom_step","Phantom Step",M,AbilityTargeting.Movement,18,5,"A fast controlled step in the direction you are moving. Walls stop it."),
                a=>{a.range=3.6f;a.castTime=.05f;a.recovery=.2f;a.price=60;a.castCue="Dodge";a.pose=null;}),
            Edit(A("iron_guard","Iron Guard",M,AbilityTargeting.Self,25,16,"Set your stance. Incoming damage is reduced by a third for a few seconds."),
                a=>{a.duration=6;a.amount=0;a.price=100;a.castCue="Brace";a.pose="BoxGuard";}),
            Edit(A("piercing_thrust","Piercing Thrust",M,AbilityTargeting.Melee,24,6,"Advance a step and thrust along a narrow line."),
                a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.range=2.8f;a.radius=25;a.amount=22;a.posture=1.4f;a.stagger=.4f;a.price=120;a.pose="Cross";a.castCue="Lunge";a.impactCue="Cut";}),
            // Arcane
            Edit(A("arcane_bolt","Arcane Bolt",R,AbilityTargeting.Projectile,12,1.2f,"A bolt of force from the casting hand. Stops at walls."),
                a=>{a.requirement=AbilityRequirement.FreeHand;a.range=26;a.amount=14;a.posture=.6f;a.projectileSpeed=24;a.price=0;a.pose="Cross";}),
            Edit(A("fireball","Fireball",R,AbilityTargeting.Projectile,30,8,"A slow burning sphere that bursts on impact, harming every foe near the blast."),
                a=>{a.requirement=AbilityRequirement.FreeHand;a.range=24;a.radius=3;a.amount=26;a.posture=1;a.stagger=.6f;a.projectileSpeed=14;a.castTime=.55f;a.price=220;a.pose="Cross";a.impactCue="Smash";a.tint=new Color(1,.45f,.15f);}),
            Edit(A("frost_nova","Frost Nova",R,AbilityTargeting.AroundSelf,26,12,"Cold bursts from you. Nearby foes are hurt and slowed by half."),
                a=>{a.radius=4.5f;a.amount=6;a.duration=4;a.price=180;a.pose="DownStrike";a.impactCue="Glass";a.tint=new Color(.6f,.9f,1);}),
            Edit(A("chain_lightning","Chain Lightning",R,AbilityTargeting.Chain,28,9,"Lightning strikes the foe you aim at and leaps to up to three more, never the same one twice."),
                a=>{a.requirement=AbilityRequirement.FreeHand;a.range=14;a.radius=6;a.amount=18;a.posture=.5f;a.price=240;a.pose="Cross";a.impactCue="Crush";a.tint=new Color(.7f,.85f,1);}),
            Edit(A("gravity_well","Gravity Well",R,AbilityTargeting.Ground,32,14,"Open a well on the ground you aim at. Foes within are dragged toward it along the floor."),
                a=>{a.range=14;a.radius=5;a.amount=3;a.duration=3;a.price=260;a.pose="Cross";a.impactCue="Draft";a.tint=new Color(.55f,.35f,.9f);}),
            Edit(A("blink","Blink",R,AbilityTargeting.Movement,20,6,"Vanish and reappear a short way ahead, only where there is room to stand."),
                a=>{a.range=6;a.castTime=.12f;a.price=200;a.castCue="Draft";a.pose=null;}),
            // Divine
            Edit(A("healing_light","Healing Light",D,AbilityTargeting.Ally,22,3,"Heal the companion you look at, or yourself at half strength if no one is in sight. Never above full health."),
                a=>{a.range=12;a.amount=32;a.price=0;a.pose="Draw";}),
            Edit(A("consecration","Consecration",D,AbilityTargeting.AroundSelf,30,16,"Bless the ground around you. Foes standing in it burn; allies slowly mend."),
                a=>{a.radius=3.5f;a.amount=4;a.duration=6;a.price=200;a.pose="Draw";a.impactCue="Toll";}),
            Edit(A("divine_barrier","Divine Barrier",D,AbilityTargeting.Self,28,18,"A shell of light absorbs the next 40 damage you would take."),
                a=>{a.amount=40;a.duration=8;a.price=180;a.pose="Draw";a.impactCue="Decree";}),
            Edit(A("mass_heal","Mass Heal",D,AbilityTargeting.AroundSelf,45,20,"Heal every companion near you, and yourself at half strength."),
                a=>{a.radius=9;a.amount=22;a.price=260;a.pose="Draw";}),
            Edit(A("purification","Purification",D,AbilityTargeting.AroundSelf,18,10,"Cleanse yourself and nearby companions of slowing effects."),
                a=>{a.radius=9;a.price=140;a.pose="Draw";a.impactCue="Rest";}),
            Edit(A("resurrection","Resurrection",D,AbilityTargeting.Ally,80,120,"Stand over a fallen companion and raise them at a third of their health. A long cast. Their fall still costs them what death costs on the return to camp."),
                a=>{a.range=3.5f;a.amount=35;a.castTime=2.2f;a.recovery=.5f;a.price=600;a.pose="Draw";a.impactCue="Toll";}),
            // Phase IX: light a caster makes. Added last so the order of the first eighteen never changes.
            Edit(A("mage_light","Mage's Light",R,AbilityTargeting.Self,14,10,"A pale orb rises over your shoulder and follows you for a minute. Casting it again renews it."),
                a=>{a.duration=60;a.price=120;a.pose="Draw";a.impactCue="Glass";a.tint=new Color(.93f,.90f,1);}),
            Edit(A("divine_light","Divine Light",D,AbilityTargeting.Self,24,30,"A warm radiance stands over you for a short while, brighter than any lantern. Creatures that shun light hold back from it for as long as it lasts."),
                a=>{a.duration=20;a.price=160;a.pose="Draw";a.impactCue="Decree";a.tint=new Color(1,.93f,.70f);}),
        };
        foreach(var a in all)a.discipline=a.id switch{"fireball"=>AbilityDiscipline.Pyromancy,"frost_nova"=>AbilityDiscipline.Cryomancy,"chain_lightning"=>AbilityDiscipline.StormMagic,"gravity_well"=>AbilityDiscipline.GravityMagic,"phantom_step"=>AbilityDiscipline.ShadowArts,"iron_guard"=>AbilityDiscipline.MartialArts,"arcane_bolt" or "blink" or "mage_light"=>AbilityDiscipline.Arcana,_=>a.category==AbilityCategory.Divine?AbilityDiscipline.DivineMagic:AbilityDiscipline.WeaponArts};
        // Phase X: the advanced disciplines, after the first twenty so no index already in use ever moves.
        all.AddRange(AdvancedAbilities.Define(A,Edit));
        // Super prompt section 6: Earth and Wind, after the fifty.
        all.AddRange(ElementalAbilities.Define(A));
        byId=new Dictionary<string,AbilityDefinition>();
        foreach(var a in all)byId[a.id]=a;
    }
    internal static AbilityDefinition Edit(AbilityDefinition a,System.Action<AbilityDefinition> change){change(a);return a;}
}
