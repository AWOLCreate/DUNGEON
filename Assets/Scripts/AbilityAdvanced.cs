using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random=UnityEngine.Random;

// Phase X milestone 20 (sections 83-94): the advanced classless disciplines. Thirty abilities in ten schools, defined
// here and resolved by the same caster as the first twenty: the same costs, cooldowns, interruption, mastery, line of
// sight and collision rules. Nothing here is a class: any character may learn any mix.
public static class AdvancedAbilities
{
    const AbilityCategory M=AbilityCategory.Martial, R=AbilityCategory.Arcane, D=AbilityCategory.Divine;
    static readonly Color Fire=new(1,.42f,.12f),Frost=new(.62f,.9f,1),Storm=new(.75f,.85f,1),Grave=new(.5f,.32f,.9f),Death=new(.45f,.95f,.7f),Holy=new(1,.92f,.62f),Fist=new(1,.66f,.32f),Steel=new(.92f,.86f,.72f),Shade=new(.55f,.5f,.62f),Work=new(.85f,.8f,1);
    public static IEnumerable<AbilityDefinition> Define(Func<string,string,AbilityCategory,AbilityTargeting,float,float,string,AbilityDefinition> A,Func<AbilityDefinition,Action<AbilityDefinition>,AbilityDefinition> Edit)
    {
        AbilityDefinition S(AbilityDiscipline school,Color tint,AbilityDefinition a,Action<AbilityDefinition> set)
        {
            a.discipline=school;a.tint=tint;
            set(a);
            return a;
        }
        // Pyromancy
        yield return S(AbilityDiscipline.Pyromancy,Fire,A("flame_wall","Flame Wall",R,AbilityTargeting.Ground,30,16,"Raise a wall of fire across the floor where you aim. It burns whatever walks into it, you included, and dies down after a few seconds."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=14;a.radius=1;a.duration=6;a.price=320;a.pose="Draw";a.impactCue="Primed";a.rank=GuildRank.E;});
        yield return S(AbilityDiscipline.Pyromancy,Fire,A("meteor","Meteor",R,AbilityTargeting.Ground,48,24,"Call a burning stone down on the ground you aim at. Its mark shows for a moment before it lands: anything still inside is crushed and set alight."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=20;a.radius=3.2f;a.amount=46;a.posture=1.6f;a.stagger=1;a.castTime=.9f;a.recovery=.45f;a.price=520;a.pose="Draw";a.impactCue="Heavy";a.lectern=false;});
        yield return S(AbilityDiscipline.Pyromancy,Fire,A("fire_infusion","Fire Infusion",R,AbilityTargeting.Self,24,25,"Run fire along your weapon. For a while every blow that lands burns, and adds a little fire of its own."),
            a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.duration=15;a.amount=5;a.price=280;a.pose="Draw";a.impactCue="Primed";});
        // Cryomancy
        yield return S(AbilityDiscipline.Cryomancy,Frost,A("ice_lance","Ice Lance",R,AbilityTargeting.Projectile,16,3,"A spear of ice from the casting hand. It flies fast and straight and leaves frost in what it strikes."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=30;a.amount=20;a.posture=.9f;a.stagger=.3f;a.projectileSpeed=34;a.price=200;a.pose="Cross";a.impactCue="Glass";});
        yield return S(AbilityDiscipline.Cryomancy,Frost,A("frozen_barrier","Frozen Barrier",R,AbilityTargeting.Ground,30,20,"Raise a slab of ice a pace in front of you. It stops bodies and missiles for a few seconds, then melts. It needs open floor."),
            a=>{a.range=1.8f;a.radius=1.6f;a.duration=8;a.price=300;a.pose="Cross";a.impactCue="Glass";a.rank=GuildRank.E;});
        yield return S(AbilityDiscipline.Cryomancy,Frost,A("blizzard","Blizzard",R,AbilityTargeting.Ground,40,22,"A storm of ice over the ground you aim at. Foes within are hurt each second, frostbitten and slowed, never frozen fast."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=16;a.radius=4;a.amount=5;a.duration=5;a.price=460;a.pose="Draw";a.impactCue="Glass";a.lectern=false;});
        // Storm Magic
        yield return S(AbilityDiscipline.StormMagic,Storm,A("thunderstrike","Thunderstrike",R,AbilityTargeting.Ground,34,12,"Lightning falls where you aim. The ground glows for a breath before it strikes: what is still there is shocked, and anything wet takes it twice over."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=18;a.radius=2;a.amount=34;a.posture=1.2f;a.stagger=.8f;a.castTime=.4f;a.price=340;a.pose="Draw";a.impactCue="Crush";});
        yield return S(AbilityDiscipline.StormMagic,Storm,A("storm_field","Storm Field",R,AbilityTargeting.Ground,36,20,"Charge the air over a patch of ground. Foes standing in it are struck and shocked every second for a while."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=14;a.radius=3.5f;a.amount=6;a.duration=6;a.price=400;a.pose="Draw";a.impactCue="Crush";a.lectern=false;});
        yield return S(AbilityDiscipline.StormMagic,Storm,A("lightning_dash","Lightning Dash",R,AbilityTargeting.Movement,22,7,"Become a bolt for an instant: dash forward a few paces, shocking whatever you pass. Walls and bodies stop you as they stop anyone."),
            a=>{a.range=5;a.amount=12;a.posture=.6f;a.castTime=.08f;a.recovery=.2f;a.price=260;a.castCue="Dodge";a.impactCue="Crush";a.pose=null;});
        // Gravity Magic
        yield return S(AbilityDiscipline.GravityMagic,Grave,A("gravity_crush","Gravity Crush",R,AbilityTargeting.Chain,26,8,"Press the weight of the earth on the foe you aim at. Heavy on its balance as well as its body."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=16;a.amount=26;a.posture=2.6f;a.stagger=.9f;a.castTime=.45f;a.price=300;a.pose="Cross";a.impactCue="Heavy";});
        yield return S(AbilityDiscipline.GravityMagic,Grave,A("repulsion","Repulsion",R,AbilityTargeting.AroundSelf,24,12,"Throw everything near you back along the floor. Walls stop them."),
            a=>{a.radius=4.5f;a.amount=6;a.posture=.8f;a.stagger=.6f;a.price=240;a.pose="Cross";a.impactCue="Draft";});
        yield return S(AbilityDiscipline.GravityMagic,Grave,A("singularity","Singularity",R,AbilityTargeting.Ground,46,26,"A small dark star over the ground you aim at. It drags foes toward its heart along the floor and grinds them while it lasts."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=14;a.radius=4.5f;a.amount=5;a.duration=4;a.castTime=.6f;a.price=500;a.pose="Draw";a.impactCue="Draft";a.lectern=false;});
        // Necromancy
        yield return S(AbilityDiscipline.Necromancy,Death,A("summon_wraith","Summon Wraith",R,AbilityTargeting.Self,40,30,"Call a wraith out of the dark to fight beside you for a while. Only one answers you at a time; calling again replaces it."),
            a=>{a.duration=20;a.amount=8;a.range=12;a.castTime=.8f;a.price=480;a.pose="Draw";a.impactCue="Toll";a.lectern=false;});
        yield return S(AbilityDiscipline.Necromancy,Death,A("soul_drain","Soul Drain",R,AbilityTargeting.Chain,22,6,"Draw the life out of the foe you aim at. Half of what it loses comes to you, never above your full health."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=12;a.amount=16;a.posture=.4f;a.price=280;a.pose="Cross";a.impactCue="Toll";});
        yield return S(AbilityDiscipline.Necromancy,Death,A("bone_armor","Bone Armor",R,AbilityTargeting.Self,26,22,"Bone plates close over you: they soak up the next 30 damage and blunt every blow a little while they hold."),
            a=>{a.amount=30;a.duration=10;a.price=300;a.pose="BoxGuard";a.impactCue="Smash";});
        // Divine Magic
        yield return S(AbilityDiscipline.DivineMagic,Holy,A("sanctuary","Sanctuary",D,AbilityTargeting.Ground,34,24,"Hallow the ground you aim at. You and your companions mend while you stand in it, and blows land a little lighter there."),
            a=>{a.range=10;a.radius=3.5f;a.amount=5;a.duration=8;a.price=360;a.pose="Draw";a.impactCue="Toll";});
        yield return S(AbilityDiscipline.DivineMagic,Holy,A("divine_smite","Divine Smite",D,AbilityTargeting.Melee,26,9,"A blow carried by light: slow to start, and it lands with more than the weapon's weight."),
            a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.range=2.3f;a.radius=60;a.amount=34;a.posture=2;a.stagger=1;a.castTime=.5f;a.price=320;a.pose="DownStrike";a.impactCue="Decree";});
        yield return S(AbilityDiscipline.DivineMagic,Holy,A("guardian_spirit","Guardian Spirit",D,AbilityTargeting.Ally,30,26,"A spirit stands over the companion you look at, or yourself: it takes the next 35 damage meant for them."),
            a=>{a.range=12;a.amount=35;a.duration=10;a.price=380;a.pose="Draw";a.impactCue="Decree";a.lectern=false;});
        // Martial Arts
        yield return S(AbilityDiscipline.MartialArts,Fist,A("iron_fist","Iron Fist",M,AbilityTargeting.Melee,18,5,"A blow from an empty hand that lands like a hammer. Hard on balance."),
            a=>{a.requirement=AbilityRequirement.Unarmed;a.range=1.7f;a.radius=60;a.amount=22;a.posture=2.4f;a.stagger=.9f;a.castTime=.22f;a.price=200;a.pose="Haymaker";a.impactCue="Smash";});
        yield return S(AbilityDiscipline.MartialArts,Fist,A("counter_stance","Counter Stance",M,AbilityTargeting.Self,20,12,"Settle and wait. For three seconds blows land lighter, and the first creature to strike you is struck back at once."),
            a=>{a.duration=3;a.amount=26;a.posture=1.6f;a.stagger=1;a.castTime=.12f;a.price=240;a.pose="BoxGuard";a.castCue="Brace";a.impactCue="Smash";});
        yield return S(AbilityDiscipline.MartialArts,Fist,A("rising_dragon","Rising Dragon",M,AbilityTargeting.Melee,30,11,"A whole-body rising strike that lifts through everything in front of you."),
            a=>{a.range=2.1f;a.radius=100;a.amount=28;a.posture=1.8f;a.stagger=1.2f;a.castTime=.35f;a.recovery=.4f;a.price=340;a.pose="Uppercut";a.impactCue="Heavy";a.lectern=false;});
        // Weapon Arts
        yield return S(AbilityDiscipline.WeaponArts,Steel,A("blade_tempest","Blade Tempest",M,AbilityTargeting.AroundSelf,34,14,"Three wide cuts one after another, each catching whatever is close."),
            a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.radius=2.4f;a.amount=12;a.posture=.8f;a.stagger=.4f;a.castTime=.2f;a.recovery=.6f;a.price=360;a.pose="Sweep";a.impactCue="Cut";a.lectern=false;});
        yield return S(AbilityDiscipline.WeaponArts,Steel,A("earthshatter","Earthshatter",M,AbilityTargeting.Melee,32,12,"Drive the weapon into the floor. The ground breaks in a wedge ahead of you and throws everything in it off its feet."),
            a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.range=4.2f;a.radius=70;a.amount=26;a.posture=2;a.stagger=1.2f;a.castTime=.55f;a.recovery=.45f;a.price=340;a.pose="DownStrike";a.impactCue="Heavy";a.rank=GuildRank.E;});
        yield return S(AbilityDiscipline.WeaponArts,Steel,A("piercing_assault","Piercing Assault",M,AbilityTargeting.Melee,28,9,"Rush forward up to a few paces and run the first foe in your way through."),
            a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.range=3.5f;a.radius=30;a.amount=30;a.posture=1.4f;a.stagger=.6f;a.castTime=.25f;a.price=300;a.pose="Cross";a.castCue="Lunge";a.impactCue="Cut";});
        // Shadow Arts
        yield return S(AbilityDiscipline.ShadowArts,Shade,A("shadow_step","Shadow Step",M,AbilityTargeting.Melee,20,9,"Slip behind the foe you look at, if there is floor and room there and nothing solid between."),
            a=>{a.range=8;a.castTime=.1f;a.recovery=.15f;a.price=300;a.castCue="Dodge";a.pose=null;a.lectern=false;});
        yield return S(AbilityDiscipline.ShadowArts,Shade,A("smoke_veil","Smoke Veil",M,AbilityTargeting.AroundSelf,22,20,"Break a smoke flask at your feet. While you stay inside the cloud, eyes beyond arm's reach lose you."),
            a=>{a.radius=3.5f;a.duration=7;a.price=240;a.pose=null;a.castCue="Draft";a.impactCue="Draft";});
        yield return S(AbilityDiscipline.ShadowArts,Shade,A("ambush","Ambush",M,AbilityTargeting.Melee,22,8,"A cut where it is not expected. Against a foe that has not noticed you, or from behind, it lands two and a half times as hard."),
            a=>{a.requirement=AbilityRequirement.MeleeWeapon;a.range=2;a.radius=60;a.amount=18;a.posture=1;a.stagger=.6f;a.castTime=.15f;a.price=260;a.pose="Cut";a.impactCue="Cut";});
        // Arcana: an exotic delivery (section 51D). The motes are an ArcaneHalo; nothing is thrown or set down.
        yield return S(AbilityDiscipline.Arcana,Work,A("arcane_halo","Arcane Halo",R,AbilityTargeting.Self,28,18,"Three motes of force circle you. Each leaps at the first foe that comes within reach and is spent on it; what is left fades after a while."),
            a=>{a.radius=2.6f;a.amount=16;a.duration=14;a.posture=.8f;a.stagger=.3f;a.price=340;a.pose="Draw";a.impactCue="Glass";a.rank=GuildRank.E;});
        // Utility Magic
        yield return S(AbilityDiscipline.UtilityMagic,Work,A("telekinesis","Telekinesis",R,AbilityTargeting.Projectile,8,3,"Lift a loose object you look at and bring it to your feet. Not through walls, and nothing too heavy to carry."),
            a=>{a.requirement=AbilityRequirement.FreeHand;a.range=14;a.amount=0;a.price=160;a.pose="Cross";a.impactCue="Draft";});
        yield return S(AbilityDiscipline.UtilityMagic,Work,A("detect_treasure","Detect Treasure",R,AbilityTargeting.Self,18,30,"For a few seconds the nearest valuables and hidden caches around you glow through the dark, up to six of them."),
            a=>{a.radius=18;a.duration=10;a.price=220;a.pose="Draw";a.impactCue="Glass";});
        yield return S(AbilityDiscipline.UtilityMagic,Work,A("recall","Recall",R,AbilityTargeting.Self,30,90,"Cast once to set a mark where you stand; cast again to return to it after a long cast. Not while a boss hall is sealed, and not with a creature hunting you close by."),
            a=>{a.castTime=2.5f;a.recovery=.4f;a.price=400;a.pose="Draw";a.impactCue="Toll";a.rank=GuildRank.D;});
    }
}

public sealed partial class AbilityCaster
{
    // Smoke clouds: where they hang and until when. Creatures beyond arm's reach see a body inside one at a fifth of the range.
    static readonly List<(Vector3 at,float radius,float until)> veils=new();
    public const float VeilSight=.2f;
    // A thrown smoke bomb (ThiefTools) makes the same cloud as Smoke Veil.
    public static void Veil(Vector3 at,float radius,float seconds)=>veils.Add((at,radius,Time.time+seconds));
    public static float Veiled(Vector3 at)
    {
        for(int i=veils.Count-1;i>=0;i--)
        {
            var v=veils[i];
            if(Time.time>=v.until){veils.RemoveAt(i);continue;}
            var d=at-v.at;d.y=0;
            if(d.magnitude<=v.radius && Mathf.Abs(at.y-v.at.y)<2.5f)return VeilSight;
        }
        return ThiefArts.Concealment(at);
    }
    public static float TickEvery(AbilityDefinition a)=>a.id=="gravity_well" || a.id=="singularity"?0:1;

    // State for abilities that last.
    float infusedUntil,stanceUntil;
    bool watching;
    Light infusion;
    WraithAlly wraith;
    readonly Dictionary<MonsterBrain,float> pullHurt=new();
    public Vector3? RecallMark {get;private set;}
    public WraithAlly Wraith=>wraith;
    public bool Infused=>Time.time<infusedUntil;
    public bool Countering=>Time.time<stanceUntil;
    public int Counters {get;private set;}
    public int LastStruck {get;private set;}
    public LootItem Lifted {get;private set;}
    public int Detected {get;private set;}

    void Watch()
    {
        if(watching)return;
        watching=true;
        combat.Hit+=OnWeaponHit;
        health.Impact+=OnStruck;
    }
    void OnDestroy(){if(watching){if(combat)combat.Hit-=OnWeaponHit;if(health)health.Impact-=OnStruck;}if(wraith)Destroy(wraith.gameObject);if(halo)Destroy(halo.gameObject);}
    // The power each lasting effect was committed with.
    CastPower infusedPower=CastPower.One,wraithPower=CastPower.One,haloPower=CastPower.One;
    ArcaneHalo halo;
    public ArcaneHalo Halo=>halo;
    public const int HaloMotes=3;
    // The nearest foe a mote can reach: within the spell's reach of the caster and not behind anything solid.
    public MonsterBrain HaloTarget(float reach)
    {
        MonsterBrain best=null;float near=float.MaxValue;
        foreach(var m in Foes(transform.position,reach+.01f,3))
        {
            var gap=m.transform.position-transform.position;gap.y=0;
            float d=gap.magnitude-m.Size;
            if(d>reach || d>=near || !Clear(Chest,m.Center,m.transform))continue;
            near=d;best=m;
        }
        return best;
    }
    public void HaloStrike(MonsterBrain m,AbilityDefinition a,Vector3 from)
    {
        ArcaneHalo.Streak(from,m.Center,a.tint);
        SpellVisual.Impact(m.Center,from-m.Center,a.tint,1.2f);
        var keep=live;live=haloPower;
        try{Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-transform.position));}
        finally{live=keep;}
    }
    // Things a cast put in the world that a routine of this component was going to take away again (a falling stone and
    // its mark, a smoke cloud, a charge's glow). If the component is switched off the routine dies with it, so they are
    // taken away here instead of being left standing.
    readonly List<UnityEngine.Object> owned=new();
    T Own<T>(T thing) where T:UnityEngine.Object
    {
        owned.RemoveAll(o=>!o);
        if(thing)owned.Add(thing);
        return thing;
    }
    void Disown()
    {
        foreach(var o in owned)
        {
            if(!o)continue;
            if(o is SpellVisual v)v.End();
            else Destroy(o);
        }
        owned.Clear();
        if(infusion)infusion.enabled=false;
        infusedUntil=stanceUntil=0;
        if(wraith)Destroy(wraith.gameObject);
        if(halo)Destroy(halo.gameObject);
    }
    // One pull of a channel. share is how much of the ability's amount it carries; the opening pull carries it all.
    bool PulseReady(AbilityDefinition a)=>a.id!="soul_drain" || Aimed(a.range);
    void Pulse(AbilityDefinition a,float share)
    {
        if(a.id=="soul_drain")Drain(a,share);
    }
    bool Drain(AbilityDefinition a,float share)
    {
        var m=Aimed(a.range);
        if(!m)return false;
        int before=Mathf.CeilToInt(m.Life.CurrentHealth);
        Hurt(m,a,Mathf.Max(1,Mathf.RoundToInt(a.amount*share)),m.Center,Flat(m.transform.position-transform.position));
        int taken=Mathf.Max(0,before-Mathf.CeilToInt(Mathf.Max(0,m.Life.CurrentHealth)));
        int gain=Mathf.Min(taken/2,Mathf.CeilToInt(health.maxHealth-health.CurrentHealth));
        if(gain>0){health.RestoreHealth(gain);HuntCue.Burst(Chest,a.tint,10,Vector3.up);}
        LastStruck=gain;
        SpellEffect.Arc(a,new List<Vector3>{m.Center,HandPoint});
        return true;
    }

    // Checks that need the world, before anything is paid.
    string Refuse(AbilityDefinition a)
    {
        switch(a.id)
        {
            case "frozen_barrier":return BarrierSpot(a,out _,out _)?null:"No room";
            case "shadow_step":return BehindFoe(a,out _,out _)?null:"No foe to slip behind";
            case "telekinesis":return Lift(a)?null:"Nothing loose to lift there";
            case "gravity_crush":case "soul_drain":return Aimed(a.range)?null:"No target";
            case "recall":
                if(RecallMark==null)return null;
                if(KistaWorld.Live && KistaWorld.Live.HallSealed)return "The hall is sealed";
                if(Hunted(15))return "Something is hunting you";
                return Standing(RecallMark.Value)?null:"The mark is gone";
        }
        return null;
    }
    bool Hunted(float near)=>MonsterBrain.Living.Any(m=>m && !m.Life.IsDead && m.Target==health && (m.transform.position-transform.position).magnitude<near);
    bool Standing(Vector3 at)=>Physics.Raycast(at+Vector3.up,Vector3.down,out var g,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && g.normal.y>.6f &&
        !Physics.CheckCapsule(at+Vector3.up*.5f,at+Vector3.up*1.5f,.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    // The foe nearest the line of sight within reach.
    MonsterBrain Aimed(float range)
    {
        var eye=Eye?Eye.transform.position:Chest;
        MonsterBrain best=null;float angle=12;
        foreach(var m in Foes(transform.position,range,4))
        {
            float x=Vector3.Angle(Look,m.Center-eye);
            if(x<angle){angle=x;best=m;}
        }
        return best;
    }
    bool GroundPoint(AbilityDefinition a,out Vector3 point)
    {
        float reach=a.range*live.Range;
        if(Aim(reach,out var hit) && hit.normal.y>.6f){point=hit.point;return true;}
        var probe=Aim(reach,out hit)?hit.point-Look*.3f:(Eye?Eye.transform.position:Chest)+Look*reach;
        if(Physics.Raycast(probe,Vector3.down,out var floor,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){point=floor.point;return true;}
        point=default;return false;
    }
    bool BarrierSpot(AbilityDefinition a,out Vector3 at,out Quaternion turn)
    {
        var dir=Flat(Look);
        at=transform.position+dir*a.range;turn=Quaternion.LookRotation(dir);
        if(!Physics.Raycast(at+Vector3.up,Vector3.down,out var floor,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || floor.normal.y<.6f)return false;
        at=floor.point;
        // Open floor: nothing solid, and no one, where the slab would stand.
        return !Physics.CheckBox(at+Vector3.up*1.15f,new Vector3(a.radius,1,.25f),turn,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
               Clear(Chest,at+Vector3.up*1.2f);
    }
    bool BehindFoe(AbilityDefinition a,out MonsterBrain foe,out Vector3 spot)
    {
        spot=default;
        foe=Aimed(a.range);
        if(!foe)return false;
        var back=-Flat(foe.transform.forward);
        float radius=body?body.radius:.35f,height=body?body.height:1.8f;
        foreach(float gap in new[]{1.2f,1.6f})
        {
            var at=foe.transform.position+back*(foe.Size+radius+gap*.5f);
            if(!Physics.Raycast(at+Vector3.up*1.2f,Vector3.down,out var g,2.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || g.normal.y<.6f || Mathf.Abs(g.point.y-transform.position.y)>1.1f)continue;
            at=g.point+Vector3.up*.02f;
            bool blocked=false;
            foreach(var c in Physics.OverlapCapsule(at+Vector3.up*(radius+.1f),at+Vector3.up*(height-radius),radius*.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!Mine(c)){blocked=true;break;}
            // Never through architecture: the way there must be open at chest height and at the knee.
            if(blocked || !Clear(Chest,at+Vector3.up*1.35f,foe.transform) || !Clear(transform.position+Vector3.up*.5f,at+Vector3.up*.5f,foe.transform))continue;
            spot=at;return true;
        }
        return false;
    }
    LootItem Lift(AbilityDefinition a)
    {
        var eye=Eye?Eye.transform.position:Chest;
        LootItem best=null;float angle=10;
        foreach(var l in FindObjectsByType<LootItem>(FindObjectsSortMode.None))
        {
            if(!l || l.Claimed || !l.gameObject.activeInHierarchy || l.weight>20 || !l.TryGetComponent<Rigidbody>(out _))continue;
            // Aim at the middle of the thing, not its pivot: a relic modelled from its base has its pivot on the floor,
            // and a line to the floor ends in the floor.
            var body=l.GetComponentInChildren<Collider>();var at=body?body.bounds.center:l.transform.position;
            if((at-transform.position).magnitude>a.range)continue;
            float x=Vector3.Angle(Look,at-eye);
            if(x>=angle || !Clear(Chest,at,l.transform))continue;
            angle=x;best=l;
        }
        return best;
    }

    // Returns true when the ability was resolved here.
    bool ReleaseAdvanced(AbilityDefinition a)
    {
        var look=Flat(Look);
        switch(a.id)
        {
            case "flame_wall":
            {
                if(!GroundPoint(a,out var at)){Fail("No ground there");return true;}
                var across=Vector3.Cross(Vector3.up,look);
                int lit=0;
                for(int i=-2;i<=2;i++)
                {
                    var spot=at+across*i*a.radius*1.5f;
                    if(!Physics.Raycast(spot+Vector3.up*1.5f,Vector3.down,out var g,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || Mathf.Abs(g.point.y-at.y)>.8f)continue;
                    if(i!=0 && !Clear(at+Vector3.up*.4f,g.point+Vector3.up*.4f))continue;
                    var zone=StatusZone.Make(null,"Flame Wall",g.point,ZoneKind.Fire,a.radius);
                    zone.seconds=Lasting(a);zone.enabled=false;zone.enabled=true;zone.owner=transform;
                    lit++;
                }
                if(lit==0){Fail("No ground there");return true;}
                StatusZone.Kindle(at,a.radius*4,transform);
                Cue(a.impactCue,at,Bus.Attacks,.55f);
                Outcome=a.displayName;
                return true;
            }
            case "meteor":
            {
                if(!GroundPoint(a,out var at)){Fail("No ground there");return true;}
                StartCoroutine(Fall(a,at,1.1f,true));
                return true;
            }
            case "thunderstrike":
            {
                if(!GroundPoint(a,out var at)){Fail("No ground there");return true;}
                StartCoroutine(Fall(a,at,.6f,false));
                return true;
            }
            case "fire_infusion":
                Watch();
                infusedUntil=Time.time+Lasting(a);infusedPower=live;
                if(!infusion)
                {
                    infusion=new GameObject("Fire Infusion").AddComponent<Light>();
                    infusion.type=LightType.Point;infusion.color=a.tint;infusion.range=2.2f;infusion.intensity=1.6f;infusion.shadows=LightShadows.None;
                }
                infusion.transform.SetParent(hand?hand:transform,false);infusion.transform.localPosition=hand?Vector3.zero:Vector3.up*1.2f;
                infusion.enabled=true;
                StartCoroutine(Douse(Lasting(a)));
                SelfFlash(a);
                return true;
            case "frozen_barrier":
            {
                if(!BarrierSpot(a,out var at,out var turn)){Fail("No room");return true;}
                var slab=GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name="Frozen Barrier";slab.transform.SetPositionAndRotation(at+Vector3.up*1.15f,turn);
                slab.transform.localScale=new Vector3(a.radius*2,2.3f,.4f);
                var r=slab.GetComponent<Renderer>();r.sharedMaterial=Interactable.Glow(new Color(a.tint.r,a.tint.g,a.tint.b)*.8f);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                slab.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
                var obstacle=slab.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.carving=true;obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Box;obstacle.size=Vector3.one;
                Destroy(slab,Lasting(a));
                FxCast.Stand(a.id,slab.transform.position,0,Lasting(a),a.tint,slab.transform,new Vector2(a.radius,.26f));
                SpellVisual.Burst(at+Vector3.up,a.tint,a.radius,.5f);
                Cue(a.impactCue,at,Bus.Attacks,.55f);
                Outcome=a.displayName;
                return true;
            }
            case "lightning_dash":
            {
                if(!Room(a,out var spot)){Fail("No room");return true;}
                var from=transform.position;
                var path=spot-from;
                // The body travels by the ordinary collision step, so nothing it is stopped by is crossed.
                dash=path/.12f;dashLeft=.12f;
                var hit=new HashSet<MonsterBrain>();
                for(float t=0;t<=1.001f;t+=.25f)
                    foreach(var m in Foes(from+path*t,1.2f))
                        if(hit.Add(m))Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-from));
                SpellEffect.Arc(a,new List<Vector3>{from+Vector3.up,spot+Vector3.up});
                Outcome=hit.Count>0?a.displayName:"Dashed";
                return true;
            }
            case "gravity_crush":
            {
                var m=Aimed(a.range);
                if(!m){Fail("No target");return true;}
                Hurt(m,a,a.amount,m.Center,Vector3.down);
                SpellVisual.Wave(m.transform.position,a.tint,m.Size+1.2f,.5f);
                SpellVisual.Pillar(m.transform.position,a.tint,m.Size+.3f,m.data.height+1,.5f);
                Outcome=a.displayName;
                return true;
            }
            case "soul_drain":
            {
                if(!Drain(a,1)){Fail("No target");return true;}
                Outcome=a.displayName;
                return true;
            }
            case "repulsion":
            {
                var at=transform.position;int n=0;
                SpellVisual.Wave(at,a.tint,a.radius,.45f);
                foreach(var m in Foes(at,a.radius))
                {
                    var away=Flat(m.transform.position-at);
                    Hurt(m,a,a.amount,m.Center,away);
                    m.Drag(m.transform.position+away*6,10);
                    n++;
                }
                Cue(a.impactCue,Chest,Bus.Attacks,.5f);
                Outcome=n>0?a.displayName:"Nothing near";
                return true;
            }
            case "singularity":case "blizzard":case "storm_field":case "sanctuary":
            {
                if(!GroundPoint(a,out var at)){Fail("No ground there");return true;}
                SpellEffect.Area(this,a,at);
                Cue(a.impactCue,at,Bus.Attacks,.5f);
                Outcome=a.displayName;
                return true;
            }
            case "summon_wraith":
            {
                if(wraith)Destroy(wraith.gameObject);
                var at=transform.position+look*1.2f+Vector3.up*1.3f;
                if(!Clear(Chest,at))at=Chest;
                wraith=WraithAlly.Make(this,a,at);wraithPower=live;
                SpellVisual.Pillar(transform.position+look*1.2f,a.tint,.6f,2.4f,.8f);
                Cue(a.impactCue,at,Bus.Combat,.5f);
                Outcome=a.displayName;
                return true;
            }
            case "arcane_halo":
                if(halo)Destroy(halo.gameObject);
                halo=ArcaneHalo.Make(this,a,HaloMotes,Lasting(a));haloPower=live;
                SelfFlash(a);
                return true;
            case "bone_armor":
                combat.Shelter(a.amount,Lasting(a));
                combat.Fortify(.15f,Lasting(a));
                SelfFlash(a);
                return true;
            case "guardian_spirit":
            {
                var target=HealTarget(a);
                if(!target || target.IsDead){Fail("Lost the target");return true;}
                if(target.TryGetComponent<CombatController>(out var guarded))guarded.Shelter(a.amount,Lasting(a));
                FxCast.Hold(a.id,target.transform,Lasting(a),a.tint);
                SpellVisual.Pillar(target.transform.position,a.tint,.7f,2.6f,1);
                HuntCue.Burst(target.transform.position+Vector3.up*1.2f,a.tint,14,Vector3.up);
                Cue(a.impactCue,target.transform.position+Vector3.up,Bus.Combat,.5f);
                Outcome=target==health?a.displayName:"Guarded companion";
                return true;
            }
            case "counter_stance":
                Watch();
                stanceUntil=Time.time+Lasting(a);
                combat.Fortify(.4f,Lasting(a));
                StatusBearer.Apply(this,StatusKind.Fortified);
                SelfFlash(a);
                return true;
            case "blade_tempest":
                StartCoroutine(Tempest(a));
                return true;
            case "earthshatter":
            {
                int n=0;
                var at=transform.position;
                // The wedge is drawn as it is: the weapon's arc, then the floor thrown up in three widening rows inside the
                // wedge's own angle and length. No round ring.
                SpellVisual.Slash(transform.position+Vector3.up*.2f,look,a.tint,a.range,a.radius,.4f);
                for(int row=0;row<3;row++)
                {
                    float far=a.range*(.35f+.3f*row),half=a.radius*.42f;int across=row+2;
                    for(int i=0;i<across;i++)
                        SpellVisual.Pillar(transform.position+Quaternion.Euler(0,Mathf.Lerp(-half,half,(i+.5f)/across),0)*look*far,a.tint,.3f+.08f*row,1.1f+.3f*row,.55f+.12f*row);
                }
                foreach(var m in Foes(at,a.range))
                {
                    var to=Flat(m.transform.position-at);
                    if(Vector3.Angle(look,to)>a.radius*.5f)continue;
                    Hurt(m,a,a.amount+(bag?bag.DamageBonus:0),m.transform.position+Vector3.up*.3f,to);n++;
                }
                Cue(a.impactCue,at+look*1.5f,Bus.Attacks,.6f);
                Stimulus.Emit(at,transform,NoiseKind.Mechanism);
                Outcome=n>0?a.displayName:"Missed";
                return true;
            }
            case "piercing_assault":
            {
                // The rush stops a step short of the first foe in line, or at anything solid.
                float go=a.range;
                foreach(var m in Foes(transform.position,a.range+2))
                {
                    var to=m.transform.position-transform.position;to.y=0;
                    if(Vector3.Angle(look,to)<25)go=Mathf.Min(go,Mathf.Max(0,to.magnitude-m.Size-1.1f));
                }
                if(body && body.enabled)body.Move(look*go);
                int n=0;
                SpellVisual.Slash(Chest,look,a.tint,2.4f,a.radius,.24f);
                foreach(var m in Foes(transform.position,2.4f))
                {
                    var to=Flat(m.transform.position-transform.position);
                    if(Vector3.Angle(look,to)>a.radius*.5f)continue;
                    Hurt(m,a,a.amount+(bag?bag.DamageBonus:0),m.Center-to*m.Size,to);n++;
                }
                Outcome=n>0?a.displayName:"Missed";
                return true;
            }
            case "shadow_step":
            {
                if(!BehindFoe(a,out var foe,out var spot)){Fail("No room");return true;}
                SpellEffect.Flash(a,Chest,2,.25f);
                bool was=body && body.enabled;
                if(body)body.enabled=false;
                transform.position=spot;
                transform.rotation=Quaternion.LookRotation(Flat(foe.transform.position-spot));
                if(body)body.enabled=was;
                SpellEffect.Flash(a,Chest,2,.25f);
                Outcome=a.displayName;
                return true;
            }
            case "smoke_veil":
            {
                veils.Add((transform.position,a.radius,Time.time+Lasting(a)));
                FxCast.Stand(a.id,transform.position,a.radius,Lasting(a),a.tint);
                var cloud=Own(SpellVisual.Zone(transform.position,a.tint,a.radius));
                if(cloud)StartCoroutine(Fade(cloud,Lasting(a)));
                for(int i=0;i<6;i++)HuntCue.Burst(transform.position+Random.insideUnitSphere*a.radius*.6f+Vector3.up,a.tint,10,Vector3.up);
                Cue(a.impactCue,Chest,Bus.Combat,.5f);
                Outcome=a.displayName;
                return true;
            }
            case "ambush":
            {
                int n=0;
                SpellVisual.Slash(Chest,look,a.tint,a.range,a.radius,.28f);
                foreach(var m in Foes(transform.position,a.range))
                {
                    var to=Flat(m.transform.position-transform.position);
                    if(Vector3.Angle(look,to)>a.radius*.5f)continue;
                    bool unseen=Unaware(m);
                    int dmg=Mathf.RoundToInt((a.amount+(bag?bag.DamageBonus:0))*(unseen?2.5f:1));
                    Hurt(m,a,dmg,m.Center-to*m.Size,to);
                    LastStruck=dmg;n++;
                    if(unseen)combat.Notice("Ambush");
                }
                Outcome=n>0?a.displayName:"Missed";
                return true;
            }
            case "telekinesis":
            {
                var item=Lift(a);
                if(!item){Fail("Nothing loose to lift there");return true;}
                var to=transform.position+look*1.1f+Vector3.up*.6f;
                if(!Clear(Chest,to))to=Chest+look*.4f;
                var rb=item.GetComponent<Rigidbody>();
                rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;
                SpellEffect.Arc(a,new List<Vector3>{item.transform.position,HandPoint});
                item.transform.position=to;rb.position=to;
                Lifted=item;
                Cue(a.impactCue,to,Bus.Combat,.4f);
                Outcome="Brought it to hand";
                return true;
            }
            case "detect_treasure":
            {
                var at=transform.position;
                var things=FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l && !l.Claimed && l.gameObject.activeInHierarchy).Select(l=>l.transform.position)
                    .Concat(Interactable.All.OfType<SecretCache>().Where(s=>s && !s.Found).Select(s=>s.transform.position))
                    .Where(p=>(p-at).magnitude<=a.radius).OrderBy(p=>(p-at).sqrMagnitude).Take(6).ToList();
                foreach(var p in things)SpellVisual.Pillar(p,a.tint,.25f,3.5f,Lasting(a));
                Detected=things.Count;
                SelfFlash(a);
                Outcome=things.Count>0?$"{things.Count} glint{(things.Count>1?"s":"")} nearby":"Nothing of value near";
                return true;
            }
            case "recall":
                if(RecallMark==null)
                {
                    RecallMark=transform.position;
                    // Setting the mark is the cheap half: the long wait comes with the return.
                    Wait(a,2);
                    SpellVisual.Pillar(transform.position,a.tint,.4f,2,1.5f);
                    Outcome="Recall mark set";
                    return true;
                }
                var back=RecallMark.Value;RecallMark=null;
                SpellEffect.Flash(a,Chest,3,.4f);
                bool on=body && body.enabled;
                if(body)body.enabled=false;
                transform.position=back;
                if(body)body.enabled=on;
                SpellEffect.Flash(a,Chest,3,.4f);
                Outcome="Recalled";
                return true;
        }
        return false;
    }
    void SelfFlash(AbilityDefinition a)
    {
        // A ring opens at the feet, so a spell that only changes the caster is still seen to have been cast.
SpellVisual.Wave(transform.position+Vector3.up*.05f,a.tint,3.2f,.5f);
        SpellVisual.Pillar(transform.position,a.tint,1f,2.1f,.6f);
        Cue(a.impactCue,Chest,Bus.Combat,.45f);
        HuntCue.Burst(Chest,a.tint,12,Vector3.up);
        Outcome=a.displayName;
    }
    public static bool Unaware(MonsterBrain m)
    {
        var me=DungeonParty.Local<PlayerAttack>();
        bool hunting=m.Target && (m.State is HuntState.Pursue or HuntState.Position or HuntState.Prepare or HuntState.Active or HuntState.Recovery or HuntState.Alert);
        bool behind=me && Vector3.Angle(Flat0(m.transform.forward),Flat0(me.transform.position-m.transform.position))>110;
        return !hunting || behind;
    }
    static Vector3 Flat0(Vector3 v){v.y=0;return v.normalized;}

    IEnumerator Fall(AbilityDefinition a,Vector3 at,float warning,bool stone)
    {
        // The mark shows where it will land, long enough to step out of.
        var power=live;
        var mark=Own(SpellVisual.Zone(at,a.tint,a.radius,true));
        Cue("Primed",at,Bus.Attacks,.4f);
        GameObject rock=null;
        if(stone)
        {
            rock=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ColliderStrip.Strip(rock);
            rock.name="Meteor";rock.transform.localScale=Vector3.one*.9f;
            rock.GetComponent<Renderer>().sharedMaterial=Interactable.Glow(a.tint);
            Own(rock);
        }
        for(float t=0;t<warning;t+=Time.deltaTime)
        {
            if(rock)rock.transform.position=at+Vector3.up*Mathf.Lerp(14,.4f,t/warning);
            yield return null;
        }
        if(rock)Destroy(rock);
        if(mark)mark.End();
        if(!this || health.IsDead)yield break;
        int n=0;
        var keep=live;live=power;
        foreach(var m in Foes(at+Vector3.up*.3f,a.radius,a.radius)){Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-at));n++;}
        live=keep;
        if(stone){StatusZone.Kindle(at,a.radius,transform);SpellVisual.Wave(at,a.tint,a.radius,.6f);}
        else{SpellEffect.Arc(a,new List<Vector3>{at+Vector3.up*12,at+Vector3.up*6+Random.insideUnitSphere,at});SpellVisual.Pillar(at,a.tint,.5f,8,.35f);}
        SpellEffect.Flash(a,at+Vector3.up*.5f,a.radius*3,.35f);
        FxCast.Hit(a,at+Vector3.up*.35f,Vector3.down);
        Cue(a.impactCue,at,Bus.Attacks,.8f);
        Stimulus.Emit(at,transform,NoiseKind.Magic);
        LastStruck=n;
        Outcome=n>0?a.displayName:"Struck nothing";
    }
    IEnumerator Tempest(AbilityDefinition a)
    {
        int total=0;
        for(int stage=0;stage<3;stage++)
        {
            if(health.IsDead)yield break;
            var look=Flat(Look);
            SpellVisual.Slash(Chest,Quaternion.Euler(0,stage==1?40:-40,0)*look,a.tint,a.radius,160,.24f);
            int n=0;
            foreach(var m in Foes(transform.position,a.radius)){Hurt(m,a,a.amount+(bag?bag.DamageBonus:0),m.Center,Flat(m.transform.position-transform.position));n++;}
            if(n==0)Cue("Swipe",Chest,Bus.Combat,.35f);
            total+=n;
            for(float t=0;t<.22f;t+=Time.deltaTime)yield return null;
        }
        LastStruck=total;
        Outcome=total>0?a.displayName:"Missed";
    }
    IEnumerator Douse(float seconds)
    {
        float until=infusedUntil;
        for(float t=0;t<seconds;t+=Time.deltaTime)yield return null;
        if(infusion && Mathf.Approximately(until,infusedUntil))infusion.enabled=false;
    }
    IEnumerator Fade(SpellVisual v,float seconds)
    {
        for(float t=0;t<seconds;t+=Time.deltaTime)yield return null;
        if(v)v.End();
    }
    // A weapon blow has landed while fire runs on it.
    void OnWeaponHit(Health h,int amount)
    {
        if(!Infused || !h || h.IsDead || !h.TryGetComponent<MonsterBrain>(out var m))return;
        var a=AbilityLibrary.Get("fire_infusion");
        StatusBearer.Apply(m,StatusKind.Burning);
        var keep=live;live=infusedPower;
        Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-transform.position));
        live=keep;
    }
    // Struck while in the stance: the first creature to land a blow is struck back, once.
    void OnStruck(CombatImpact hit)
    {
        if(!Countering || !hit.source || !hit.source.TryGetComponent<MonsterBrain>(out var m) || m.Life.IsDead)return;
        if((m.transform.position-transform.position).magnitude>m.Size+3)return;
        stanceUntil=0;Counters++;
        var a=AbilityLibrary.Get("counter_stance");
        var to=Flat(m.transform.position-transform.position);
        SpellVisual.Slash(Chest,to,a.tint,2,90,.22f);
        Hurt(m,a,a.amount,m.Center-to*m.Size,to);
        combat.Notice("Countered");
    }
    // Lingering areas made by the advanced abilities.
    bool TickAdvanced(AbilityDefinition a,Vector3 at)
    {
        switch(a.id)
        {
            case "singularity":
                foreach(var m in Foes(at,a.radius,1.2f))
                {
                    m.Drag(at,6);
                    if(!pullHurt.TryGetValue(m,out var next) || Time.time>=next){pullHurt[m]=Time.time+1;Hurt(m,a,a.amount,m.Center,Flat(at-m.transform.position));}
                }
                return true;
            case "blizzard":
                foreach(var m in Foes(at,a.radius,1.5f)){Hurt(m,a,a.amount,m.Center,Vector3.down);m.Slow(.65f,1.2f);}
                HuntCue.Burst(at+Vector3.up*2.5f,a.tint,14,Vector3.down);
                return true;
            case "storm_field":
                foreach(var m in Foes(at,a.radius,1.5f))Hurt(m,a,a.amount,m.Center,Vector3.up);
                return true;
            case "sanctuary":
                foreach(var h in Allies(at,a.radius))
                {
                    Mend(h,a,a.amount);
                    if(h.TryGetComponent<CombatController>(out var c))c.Fortify(.15f,1.2f);
                }
                return true;
        }
        return false;
    }
    public void WraithStrike(MonsterBrain m,AbilityDefinition a){var keep=live;live=wraithPower;Hurt(m,a,a.amount,m.Center,Flat(m.transform.position-transform.position));live=keep;}
    public MonsterBrain WraithTarget(Vector3 at,float range)
    {
        MonsterBrain best=null;float near=float.MaxValue;
        foreach(var m in Foes(at,range,3))
        {
            float d=(m.transform.position-at).sqrMagnitude;
            if(d<near){near=d;best=m;}
        }
        return best;
    }
}

// A spectral ally. It floats to the nearest foe the summoner could see, never through anything solid, strikes it, and
// fades when its time is up or its summoner falls. It cannot summon anything itself.
public sealed class WraithAlly : MonoBehaviour
{
    public const float Speed=4.5f,Reach=1.6f,Every=1.2f;
    AbilityCaster owner;AbilityDefinition ability;
    float until,nextStrike;
    public int Strikes {get;private set;}
    public MonsterBrain Prey {get;private set;}
    public static WraithAlly Make(AbilityCaster by,AbilityDefinition a,Vector3 at)
    {
        var go=new GameObject("Wraith");
        go.transform.position=at;
        var w=go.AddComponent<WraithAlly>();
        w.owner=by;w.ability=a;w.until=Time.time+(by?by.Lasting(a):a.duration);
        var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);
        ColliderStrip.Strip(body);
        body.transform.SetParent(go.transform,false);body.transform.localScale=new Vector3(.5f,.6f,.5f);
        var r=body.GetComponent<Renderer>();r.sharedMaterial=Interactable.Glow(a.tint*.7f);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var glow=go.AddComponent<Light>();glow.type=LightType.Point;glow.color=a.tint;glow.range=3;glow.intensity=1.2f;glow.shadows=LightShadows.None;
        // A head, two dark eyes and a turning shroud, so it reads as a spirit and not as a shape.
        body.transform.localScale=new Vector3(.4f,.5f,.4f);body.transform.localPosition=Vector3.down*.15f;
        var head=GameObject.CreatePrimitive(PrimitiveType.Sphere);ColliderStrip.Strip(head);
        head.transform.SetParent(go.transform,false);head.transform.localPosition=Vector3.up*.52f;head.transform.localScale=Vector3.one*.34f;
        var hr=head.GetComponent<Renderer>();hr.sharedMaterial=r.sharedMaterial;hr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach(float side in new[]{-1f,1f})
        {
            var eye=GameObject.CreatePrimitive(PrimitiveType.Sphere);ColliderStrip.Strip(eye);
            eye.transform.SetParent(head.transform,false);eye.transform.localPosition=new Vector3(side*.2f,.06f,.42f);eye.transform.localScale=new Vector3(.2f,.26f,.12f);
            var er=eye.GetComponent<Renderer>();er.sharedMaterial=Interactable.Glow(new Color(.02f,.02f,.03f));er.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        SpellVisual.Orb(go.transform,a.tint,.5f);
        return w;
    }
    void Update()
    {
        if(!owner || Time.time>=until || owner.TryGetComponent<Health>(out var h) && h.IsDead){Fade();return;}
        if(DungeonParty.Guest)return;
        if(!Prey || Prey.Life.IsDead)Prey=owner.WraithTarget(owner.transform.position,ability.range);
        Vector3 goal;
        if(Prey)goal=Prey.Center+Vector3.up*.3f;
        else goal=owner.transform.position+owner.transform.right*.9f+Vector3.up*1.8f;
        var step=goal-transform.position;
        float stop=Prey?Prey.Size+Reach*.6f:.3f;
        if(step.magnitude>stop)
        {
            var move=step.normalized*Mathf.Min(Speed*Time.deltaTime,step.magnitude-stop);
            // Solid things stop it; creatures do not.
            bool blocked=false;
            foreach(var hit in Physics.SphereCastAll(transform.position,.25f,move.normalized,move.magnitude+.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!hit.collider.GetComponentInParent<Health>()){blocked=true;break;}
            if(!blocked)transform.position+=move;
            else if(!Prey)transform.position=Vector3.MoveTowards(transform.position,owner.transform.position+Vector3.up*1.6f,Speed*Time.deltaTime);
        }
        // It looks at what it hunts, or the way its summoner looks.
        var face=Prey?Prey.Center-transform.position:owner.transform.forward;face.y=0;
        if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(face),8*Time.deltaTime);
        transform.position+=Vector3.up*Mathf.Sin(Time.time*3)*.002f;
        if(Prey && Time.time>=nextStrike && (Prey.Center-transform.position).magnitude<=Prey.Size+Reach)
        {
            nextStrike=Time.time+Every;Strikes++;
            owner.WraithStrike(Prey,ability);
        }
    }
    void Fade()
    {
        HuntCue.Burst(transform.position,ability!=null?ability.tint:Color.white,12,Vector3.up);
        Destroy(gameObject);
    }
}
