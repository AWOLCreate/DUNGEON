using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 115, skill balance: every ability has a role, none is simply a better copy of another, any character may
// learn any school, and a blade up close out-damages a bolt from afar. Numbers read from the library and one measured
// comparison on a test character. Solo play; this is arithmetic and a trial, not a playtest.
public static partial class PhaseIIITest
{
    public static void Balance()=>Begin("ixbalance",CombatLabBuild.Scene);

    static IEnumerator BalanceRun()
    {
        const string store="Dungeon.Character.Skills.Test.Balance";
        CharacterSkills.StorageKey=store;
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=false;
        var caster=p.GetComponent<AbilityCaster>();
        var look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        var all=AbilityLibrary.All.Where(a=>string.IsNullOrEmpty(a.unavailable)).ToList();

        // --- Every ability has a role, and every role has more than one ability ---------------------------------------
        var roles=new Dictionary<string,string[]>
        {
            ["offensive damage"]=new[]{"power_strike","piercing_thrust","whirlwind","arcane_bolt","fireball","chain_lightning","meteor","ice_lance","thunderstrike","soul_drain","divine_smite","rising_dragon","piercing_assault","ambush","iron_fist","earthshatter"},
            ["posture pressure"]=new[]{"shield_bash","power_strike","gravity_crush","divine_smite","iron_fist","earthshatter"},
            ["defensive utility"]=new[]{"iron_guard","divine_barrier","divine_light","mage_light","frozen_barrier","bone_armor","counter_stance","smoke_veil"},
            ["healing"]=new[]{"healing_light","mass_heal","consecration"},
            ["positioning"]=new[]{"phantom_step","blink","gravity_well","lightning_dash","shadow_step","repulsion"},
            ["crowd control"]=new[]{"shield_bash","frost_nova","gravity_well","divine_light","flame_wall","blizzard","storm_field","singularity","repulsion","blade_tempest"},
            ["cooperative support"]=new[]{"healing_light","mass_heal","purification","resurrection","consecration","sanctuary","guardian_spirit"},
            ["empowerment"]=new[]{"fire_infusion","summon_wraith"},
            ["exploration"]=new[]{"telekinesis","detect_treasure","recall","mage_light"},
        };
        var without=all.Where(a=>!roles.Values.Any(r=>r.Contains(a.id))).Select(a=>a.displayName).ToList();
        var unknown=roles.Values.SelectMany(r=>r).Where(id=>AbilityLibrary.Get(id)==null).Distinct().ToList();
        // The table has to agree with the numbers, not only with what the ability is called.
        bool honest=roles["offensive damage"].All(id=>AbilityLibrary.Get(id).amount>=14 && !AbilityLibrary.Get(id).Heals)
            && roles["posture pressure"].All(id=>AbilityLibrary.Get(id).posture>=2)
            && roles["positioning"].Take(2).All(id=>AbilityLibrary.Get(id).targeting==AbilityTargeting.Movement)
            && new[]{"healing_light","mass_heal"}.All(id=>AbilityLibrary.Get(id).Heals);
        int thin=roles.Count(r=>r.Value.Length<2);
        var schools=new[]{AbilityCategory.Martial,AbilityCategory.Arcane,AbilityCategory.Divine};
        var breadth=schools.Select(s=>roles.Count(r=>r.Value.Any(id=>AbilityLibrary.Get(id).category==s))).ToArray();
        Check(without.Count==0 && unknown.Count==0 && honest && thin==0 && breadth.All(b=>b>=3),
            $"all {all.Count} abilities have a role and each of the {roles.Count} roles has at least two ({string.Join(", ",roles.Select(r=>r.Key+" "+r.Value.Length))}); "+
            $"martial covers {breadth[0]} roles, arcane {breadth[1]}, divine {breadth[2]}"+(without.Count>0?"; WITHOUT a role: "+string.Join(", ",without):""));

        // --- No ability is a plain better copy of another -------------------------------------------------------------
        bool Many(AbilityDefinition a)=>a.targeting is AbilityTargeting.AroundSelf or AbilityTargeting.Ground or AbilityTargeting.Chain || a.targeting==AbilityTargeting.Projectile && a.radius>0;
        float Far(AbilityDefinition a)=>a.targeting is AbilityTargeting.AroundSelf?a.radius:a.range;
        var harm=all.Where(a=>a.amount>0 && !a.Heals && a.targeting!=AbilityTargeting.Self && a.targeting!=AbilityTargeting.Ally).ToList();
        var beaten=new List<string>();
        foreach(var a in harm)foreach(var b in harm)
        {
            if(a==b)continue;
            // b is no worse than a in anything a player would choose it for.
            // Pulling foes in (Gravity Well, Singularity) is a reason to choose an ability that the numbers do not show.
            static bool Pulls(AbilityDefinition x)=>x.id is "gravity_well" or "singularity";
            bool noWorse=b.amount>=a.amount && b.posture>=a.posture && b.stagger>=a.stagger && b.cost<=a.cost && b.cooldown<=a.cooldown && Far(b)>=Far(a) && (Many(b) || !Many(a)) && (Pulls(b) || !Pulls(a)) && b.duration>=a.duration && b.castTime<=a.castTime;
            bool sameNeed=b.requirement==a.requirement && b.resource==a.resource;
            if(noWorse && sameNeed)beaten.Add($"{a.displayName} by {b.displayName}");
        }
        float dearest=harm.Max(a=>a.amount/a.cost),cheapest=harm.Min(a=>a.amount/a.cost);
        Check(beaten.Count==0 && all.All(a=>a.cost>0 && a.cost<=AbilityLibrary.ManaMaximum && a.cooldown>0),
            $"of {harm.Count} harmful abilities none is a plain better copy of another (damage, posture, stagger, cost, cooldown, reach, area, duration and cast time compared); every ability costs something, fits in one full pool and has a cooldown; "+
            $"damage per point spent runs from {cheapest:F2} to {dearest:F2}"+(beaten.Count>0?"; BEATEN: "+string.Join(", ",beaten):""));

        // --- Any character may learn any school ----------------------------------------------------------------------
        bool knight=CharacterSkills.ChoosePreset(StartingPreset.Knight,null,out _);
        bool mixed=CharacterSkills.Learn("fireball",out _) & CharacterSkills.Learn("consecration",out _) & CharacterSkills.Learn("whirlwind",out _);
        var starts=new[]{StartingPreset.Knight,StartingPreset.Mage,StartingPreset.Priest};
        var arms=starts.Select(s=>CharacterSkills.StartingGear(s).Select(n=>Resources.Load<ItemDefinition>(n)).FirstOrDefault(d=>d && d.moveset)).ToList();
        Check(knight && mixed && arms.All(d=>d && d.damage>0 && d.moveset.Valid),
            $"no school is locked to a class: a Knight learns Fireball, Consecration and Whirlwind; each starting kit carries a weapon that fights on its own ({string.Join(", ",arms.Select(d=>d?d.name+" "+d.damage:"none"))}), so a party of one class can still fight");
        CharacterSkills.ResetCharacter();
        bool taught=CharacterSkills.Learn("arcane_bolt",out _);
        CharacterSkills.Equip(1,"arcane_bolt",out _);

        // --- Measured: fifteen seconds of blade against fifteen seconds of bolts --------------------------------------
        const float span=15;
        Vector3 spot=new Vector3(-14,.12f,-12);
        MonsterBrain Post(Vector3 at)
        {
            var m=Var(Tribe.Scavenger,"",at,180);
            m.Life.maxHealth=9000;m.Life.ConfigureState(9000,9000,false);
            return m;
        }
        PlacePlayer(spot,0);
        var near=Post(spot+Vector3.forward*1.1f);
        yield return null;yield return null;
        near.enabled=false;
        yield return null;
        c.RefillReserves();
        int swings=0,last=c.Sequence;
        for(float end=Time.time+span;Time.time<end;)
        {
            c.Request(false);
            if(c.Sequence!=last){last=c.Sequence;swings++;}
            yield return null;
        }
        int blade=9000-near.Life.CurrentHealth;
        while(c.Attack!=null)yield return null;
        Object.Destroy(near.gameObject);
        yield return null;

        var far=Post(spot+Vector3.forward*7);
        yield return null;yield return null;
        far.enabled=false;
        float tilt=0;
        for(int k=0;k<60;k++)
        {
            // The camera follows the view with a delay, so the tilt is corrected by what the eye still misses.
            var eye=Camera.main.transform;var d=far.Center-eye.position;
            float want=Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,have=Mathf.Asin(Mathf.Clamp(-eye.forward.y,-1,1))*Mathf.Rad2Deg;
            if(k%3==0)tilt=Mathf.Clamp(tilt+(want-have)*.6f,-60,60);
            look.localRotation=Quaternion.Euler(tilt,0,0);
            yield return null;
        }
        c.RefillReserves();caster.ResetCooldowns();
        int casts=caster.Casts;
        for(float end=Time.time+span;Time.time<end;)
        {
            if(caster.Pending==null)caster.TryCast(1);
            yield return null;
        }
        casts=caster.Casts-casts;
        foreach(var _ in Wait(.8f))yield return null;
        int bolts=9000-far.Life.CurrentHealth;
        var bolt=AbilityLibrary.Get("arcane_bolt");
        Check(taught && swings>5 && casts>3 && blade>bolts && bolts>0,
            $"magic is not simply stronger: in {span:F0} s on one Scavenger the sword deals {blade} in {swings} strikes at arm's length, and Arcane Bolt deals {bolts} in {casts} casts before the mana is gone, "+
            $"but from {bolt.range:F0} m away ({blade/span:F0} against {bolts/span:F0} a second)");
        Object.Destroy(far.gameObject);
        CharacterSkills.ResetCharacter();
        CharacterSkills.StorageKey=CharacterSkills.ProductionKey;
        AbilityCaster.AnyScene=false;
        StatusTuning.Live.enabled=true;
    }
}
