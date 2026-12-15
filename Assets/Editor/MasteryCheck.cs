using System.Linq;
using UnityEditor;
using UnityEngine;

// Phase X milestone 21, ability mastery and specialization: the rules, in edit mode on a test character.
// The live hooks (damage, healing, wards, utility in the dungeon) are exercised by SkillsCheck.Library.
//   -executeMethod MasteryCheck.Run   prints "MASTERY results N checks, M failures"
public static class MasteryCheck
{
    static int checks,fails;
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("MASTERY FAIL "+what);}else Debug.Log("MASTERY ok "+what);}
    public static void Run()
    {
        checks=fails=0;
        string keep=CharacterSkills.StorageKey;
        CharacterSkills.StorageKey="Dungeon.Character.Skills.Test.Mastery";
        GameObject probe=null,bagObject=null;
        try
        {
            CharacterSkills.ResetCharacter();
            foreach(var a in AbilityLibrary.All)AbilityMastery.Forget(a.id);
            AbilityMastery.ResetSession();
            Rules(out probe,out bagObject);
        }
        catch(System.Exception e){Debug.LogException(e);fails++;}
        if(probe)Object.DestroyImmediate(probe);
        if(bagObject)Object.DestroyImmediate(bagObject);
        foreach(var a in AbilityLibrary.All)AbilityMastery.Forget(a.id);
        CharacterSkills.ResetCharacter();
        CharacterSkills.StorageKey=keep;
        Debug.Log($"MASTERY results {checks} checks, {fails} failures");
        if(Application.isBatchMode)EditorApplication.Exit(fails>0?1:0);
    }
    static void Rules(out GameObject probe,out GameObject bagObject)
    {
        var bolt=AbilityLibrary.Get("arcane_bolt");
        var heal=AbilityLibrary.Get("healing_light");
        var guard=AbilityLibrary.Get("iron_guard");
        var blink=AbilityLibrary.Get("blink");
        Ok(AbilityMastery.Needs.Length==4 && AbilityMastery.Needs.Zip(AbilityMastery.Needs.Skip(1),(a,b)=>b>a).All(x=>x),$"five mastery levels with rising, configurable needs ({string.Join(", ",AbilityMastery.Needs)})");
        Ok(AbilityMastery.KindOf(bolt)==AbilityMastery.Kind.Damage && AbilityMastery.KindOf(heal)==AbilityMastery.Kind.Healing && AbilityMastery.KindOf(guard)==AbilityMastery.Kind.Defence && AbilityMastery.KindOf(blink)==AbilityMastery.Kind.Utility,
            "each ability grows its own way: bolts by hurting, heals by healing, guards by warding, movement by exploring");

        // Nothing for an ability not learned, a target that is not a creature, or a creature struck over and over.
        probe=new GameObject("Mastery probe");
        var creature=probe.AddComponent<MonsterBrain>();
        AbilityMastery.Struck(bolt,creature,10);
        Ok(AbilityMastery.Points(bolt.id)==0,"an ability not learned gains nothing");
        CharacterSkills.Learn("arcane_bolt",out _);CharacterSkills.Learn("healing_light",out _);CharacterSkills.Learn("iron_guard",out _);CharacterSkills.Learn("blink",out _);
        AbilityMastery.Struck(bolt,null,10);
        Ok(AbilityMastery.Points(bolt.id)==0,"a bolt into a wall gains nothing");
        for(int i=0;i<10;i++)AbilityMastery.Struck(bolt,creature,10);
        Ok(Mathf.Approximately(AbilityMastery.Points(bolt.id),3),$"one creature struck ten times counts three times ({AbilityMastery.Points(bolt.id)}): no farming a single target");
        AbilityMastery.Restored(heal,0);
        Ok(AbilityMastery.Points(heal.id)==0,"healing someone already whole gains nothing");
        AbilityMastery.Restored(heal,25);
        Ok(AbilityMastery.Points(heal.id)>2 && AbilityMastery.Points(heal.id)<=3,$"restoring 25 missing health gains {AbilityMastery.Points(heal.id):0.#}");
        AbilityMastery.Prevented(guard.id,0);AbilityMastery.Prevented(guard.id,16);
        Ok(Mathf.Approximately(AbilityMastery.Points(guard.id),2),"a guard gains only for damage it actually kept off");
        AbilityMastery.Used(blink,Vector3.zero);
        Ok(AbilityMastery.Points(blink.id)==0,"movement outside a dungeon gains nothing");

        // Climbing, and what the levels give.
        for(int i=0;i<77;i++)AbilityMastery.Struck(bolt,probe.AddComponent<MonsterBrain>(),10);
        int level=AbilityMastery.Level(bolt.id);
        Ok(level==4,$"eighty earnest hits on many creatures reach mastery {level}");
        Ok(AbilityMastery.Cost(bolt)<bolt.cost && AbilityMastery.Cost(bolt)>=bolt.cost*.9f && AbilityMastery.Damage(bolt)==1,
            $"without a specialization mastery trims the cost a little ({bolt.cost} to {AbilityMastery.Cost(bolt):0.##}) and adds no damage");

        // Specialization: exclusive, chosen once, changed only at the guild for gold.
        string said;
        Ok(!AbilityMastery.Specialize(heal,"generous",out said),$"a specialization waits for mastery {AbilityMastery.SpecializeAt} ({said})");
        Ok(AbilityMastery.Specialize(bolt,"concussive",out said) && !AbilityMastery.Specialize(bolt,"empowered",out _),"one specialization at a time: Concussive taken, Empowered refused");
        Ok(AbilityMastery.Posture(bolt)==1.5f && AbilityMastery.Damage(bolt)<1,"Concussive: more posture pressure, a little less damage");
        bagObject=new GameObject("Mastery bag");var bag=bagObject.AddComponent<Inventory>();bag.gold=10;
        Ok(!AbilityMastery.Respecialize(bolt,bag,out _) && AbilityMastery.Chosen(bolt).id=="concussive","changing it costs gold the player may not have");
        bag.gold=100;
        Ok(AbilityMastery.Respecialize(bolt,bag,out _) && bag.gold==100-AbilityMastery.RespecPrice && AbilityMastery.Chosen(bolt)==null && AbilityMastery.Specialize(bolt,"empowered",out _),
            $"at the guild it can be changed for {AbilityMastery.RespecPrice} gold, then chosen afresh");
        // No runaway numbers: every specialization pays for what it gives.
        bool fair=AbilityLibrary.All.All(a=>AbilityMastery.Options(a).All(o=>o.damage<=1.2f && o.heal<=1.25f && o.cost>=.75f && o.cooldown>=.75f && (o.damage<=1 || o.cost>1) && (o.heal<=1 || o.cost>1)));
        Ok(fair,"every specialization trades something: more damage or healing always costs more, and nothing grows past a fifth or a quarter");
        Ok(AbilityLibrary.All.All(a=>AbilityMastery.Options(a).Length>=2),"every ability has at least two specializations to choose between");
        // Mastered.
        for(int i=0;i<90;i++)AbilityMastery.Struck(bolt,probe.AddComponent<MonsterBrain>(),10);
        Ok(AbilityMastery.Mastered(bolt.id) && AbilityMastery.Cost(bolt)<=bolt.cost*1.25f*.9f+.01f,$"mastery 5: marked mastered, the cost trimmed by a tenth ({AbilityMastery.Cost(bolt):0.##})");
    }
}
