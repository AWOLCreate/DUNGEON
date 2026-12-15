using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 50: the Priest's mace and the Mage's staff as weapons in their own right, measured against the sword
// on real creatures in the combat lab. Solo play. The shield, Shield Bash and casting through a staff or holy symbol are
// measured in the preset, gear and ability suites.
public static partial class PhaseIIITest
{
    public static void StartArms()=>Begin("ixstart",CombatLabBuild.Scene);

    static IEnumerator StartArmsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=false;
        var sword=c.Weapon;
        var mace=Resources.Load<ItemDefinition>("Loadout/Mace");
        var staff=Resources.Load<ItemDefinition>("Loadout/Staff");
        IEnumerable<AttackDefinition> Every(CombatMoveset m)
        {
            foreach(var a in m.combo)yield return a;
            yield return m.heavy;
            if(m.moves!=null)foreach(var a in m.moves)if(a!=null)yield return a;
        }
        bool own=mace && staff && mace.moveset && staff.moveset && mace.moveset!=sword.moveset && staff.moveset!=sword.moveset && mace.moveset!=staff.moveset &&
            mace.moveset.Valid && staff.moveset.Valid && Every(mace.moveset).All(a=>a.Valid && a.id.StartsWith("mace.")) && Every(staff.moveset).All(a=>a.Valid && a.id.StartsWith("staff."));
        bool noThrust=own && !Every(mace.moveset).Any(a=>a.direction==AttackDirection.Thrust);
        Check(own && noThrust,$"the mace and the staff each have a moveset of their own ({(own?Every(mace.moveset).Count():0)} and {(own?Every(staff.moveset).Count():0)} strikes); the mace has no thrust");
        if(!own)yield break;

        IEnumerable Wield(ItemDefinition d)
        {
            while(c.Attack!=null)yield return null;
            if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
            bag.Equip(bag.items.FindIndex(i=>i.definition==d),GearSlot.MainHand);
            float until=Time.time+3;
            while((c.Weapon!=d || !c.CanInteract) && Time.time<until)yield return null;
            foreach(var _ in Wait(.3f))yield return null;
        }
        // One blow, measured: health and posture taken, hold, and how long the whole strike lasted.
        (int dealt,float pressed,float hold,float took,string id) last=default;
        IEnumerable Blow1(MonsterBrain at,bool heavy)
        {
            last=default;
            for(int tries=0;tries<4 && last.dealt<=0;tries++)
            {
                at.posture.Clear();
                int had=at.Life.CurrentHealth,landed=c.Confirmed;float t=Time.time;
                if(!c.Request(heavy)){foreach(var _ in Wait(.3f))yield return null;continue;}
                yield return null;
                var thrown=c.Attack;int seq=c.Sequence;string id=thrown?.id;
                while(c.Attack==thrown && c.Sequence==seq && thrown!=null)yield return null;
                if(c.Confirmed>landed)last=(had-at.Life.CurrentHealth,at.posture.Value,c.LastStop,Time.time-t,id);
                foreach(var _ in Wait(.6f))yield return null;
            }
        }

        // --- Weight: the mace against the sword on a Grave Brute ---------------------------------------------------
        PlacePlayer(arena,0);
        var block=Var(Tribe.Brute,"",arena+Vector3.forward*1.5f);
        block.Life.maxHealth=90000;block.Life.ConfigureState(90000,90000,false);
        yield return null;yield return null;
        block.enabled=false;
        foreach(var _ in Blow1(block,false))yield return null;var swordLight=last;
        foreach(var _ in Blow1(block,true))yield return null;var swordHeavy=last;
        foreach(var _ in Wield(mace))yield return null;
        foreach(var _ in Blow1(block,false))yield return null;var maceLight=last;
        foreach(var _ in Blow1(block,true))yield return null;var maceHeavy=last;
        Check(c.Weapon==mace && c.Style==mace.moveset && maceLight.dealt>0 && maceHeavy.dealt>0 &&
            maceLight.pressed>swordLight.pressed*1.3f && maceHeavy.pressed>swordHeavy.pressed*1.3f && maceLight.hold>swordLight.hold && maceHeavy.hold>swordHeavy.hold && maceLight.took>swordLight.took,
            $"the mace lands heavier than the sword on a Brute: a light blow takes {maceLight.pressed:F1} posture against {swordLight.pressed:F1} and holds {maceLight.hold:F3} s against {swordLight.hold:F3}; "+
            $"a heavy one {maceHeavy.pressed:F1} against {swordHeavy.pressed:F1}, holding {maceHeavy.hold:F3} s against {swordHeavy.hold:F3}; it is slower ({maceLight.took:F2} s against {swordLight.took:F2}) "+
            $"and does {maceLight.dealt} and {maceHeavy.dealt} damage against the sword's {swordLight.dealt} and {swordHeavy.dealt}");
        Object.Destroy(block.gameObject);
        yield return null;

        // --- Reach: the staff against the sword on a Scavenger standing off -----------------------------------------
        float gap=1.72f;
        var post=Var(Tribe.Scavenger,"",arena+Vector3.forward*gap);
        post.Life.maxHealth=9000;post.Life.ConfigureState(9000,9000,false);
        yield return null;yield return null;
        post.enabled=false;
        foreach(var _ in Wield(sword))yield return null;
        int before=post.Life.CurrentHealth;
        foreach(var _ in Strike())yield return null;
        foreach(var _ in Wait(.4f))yield return null;
        foreach(var _ in Strike())yield return null;
        bool swordShort=post.Life.CurrentHealth==before;
        foreach(var _ in Wait(.5f))yield return null;
        foreach(var _ in Wield(staff))yield return null;
        foreach(var _ in Blow1(post,false))yield return null;var staffLight=last;
        // The sweep is an arc, not a poke: it is tried a step closer.
        post.transform.position=arena+Vector3.forward*1.35f;Physics.SyncTransforms();
        yield return null;
        foreach(var _ in Blow1(post,true))yield return null;var staffHeavy=last;
        float push=staff.moveset.combo[0].knockback;
        Check(c.Weapon==staff && c.Style==staff.moveset && swordShort && staffLight.dealt>0 && staffHeavy.dealt>staffLight.dealt && staffLight.dealt<swordLight.dealt+10 && staff.moveset.guardArc>sword.moveset.guardArc,
            $"the staff is a weapon when it has to be: at {gap:F2} m the sword cannot reach a Scavenger and the staff's {staffLight.id} does, for {staffLight.dealt} damage; its heavy sweep does {staffHeavy.dealt} from 1.35 m; "+
            $"it presses posture lightly ({staffLight.pressed:F1}), shoves ({push:F2}) and guards a wider arc than the sword ({staff.moveset.guardArc:F0} against {sword.moveset.guardArc:F0} degrees)");
        // It still casts: a staff in hand counts as a free casting hand.
        bool casts=CastPose.HandFree(staff,null) && !CastPose.HandFree(sword,sword);
        Check(casts,"a staff in hand still leaves a casting hand free, where a sword with a full off hand does not");
        Object.Destroy(post.gameObject);
        foreach(var _ in Wield(sword))yield return null;
        StatusTuning.Live.enabled=true;
    }
}
