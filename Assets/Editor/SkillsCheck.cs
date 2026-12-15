using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Skills & Magic suite. Rules run in edit mode; casting runs in Play Mode in the combat lab.
// Uses its own PlayerPrefs key, so the real character is never touched.
//   Unity -batchmode -executeMethod SkillsCheck.Rules     (edit mode)
//   Unity -batchmode -executeMethod SkillsCheck.Casting   (Play Mode)
[InitializeOnLoad]
public static class SkillsCheck
{
    const string Key="Skills.batch", Store="Dungeon.Character.Skills.Test";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static SkillsCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"SK PASS ":"SK FAIL ")+label);}
    static void Finish()
    {
        Debug.Log($"SK results {count} checks, {errors} failures");
        CharacterSkills.ResetCharacter();
        CharacterSkills.StorageKey="Dungeon.Character.Skills";
        AbilityCaster.AnyScene=false;
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }

    public static void Rules()
    {
        count=errors=0;
        try{RuleChecks();}
        catch(Exception e){Debug.LogException(e);errors++;}
        Finish();
    }
    static void RuleChecks()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        var all=AbilityLibrary.All;
        Ok(all.Count==18,$"library holds 18 abilities ({all.Count})");
        Ok(all.Select(a=>a.id).Distinct().Count()==all.Count,"ability ids are unique");
        Ok(all.Count(a=>a.category==AbilityCategory.Martial)==6 && all.Count(a=>a.category==AbilityCategory.Arcane)==6 && all.Count(a=>a.category==AbilityCategory.Divine)==6,"six martial, six arcane, six divine");
        Ok(all.All(a=>a.cost>0 && a.cooldown>0 && !string.IsNullOrEmpty(a.description)),"every ability has a cost, cooldown and description");
        Ok(all.Where(a=>a.category==AbilityCategory.Martial).All(a=>a.resource==AbilityResource.Stamina),"martial abilities cost stamina");
        Ok(all.Where(a=>a.category!=AbilityCategory.Martial).All(a=>a.resource==AbilityResource.Mana),"arcane and divine abilities cost mana");
        foreach(StartingPreset p in new[]{StartingPreset.Knight,StartingPreset.Mage,StartingPreset.Priest})
            Ok(AbilityLibrary.Get(AbilityLibrary.StartingAbility(p))!=null,$"{p} has a starting ability");
        Ok(AbilityLibrary.Get("resurrection").unavailable!=null,"Resurrection is shown but cannot be learned until revival exists");

        Ok(CharacterSkills.Preset==StartingPreset.None && !CharacterSkills.Knows("arcane_bolt"),"a new character has no preset and no abilities");
        Ok(!CharacterSkills.Learn("resurrection",out _),"Resurrection cannot be learned");
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Mage,null,out var m) && CharacterSkills.Knows("arcane_bolt") && CharacterSkills.Slot(0)=="arcane_bolt",$"Mage starts with Arcane Bolt in slot 1 ({m})");
        Ok(!CharacterSkills.ChoosePreset(StartingPreset.Knight,null,out _) && CharacterSkills.Preset==StartingPreset.Mage && !CharacterSkills.Knows("shield_bash"),"a second preset choice is refused");
        // A Mage can become a hybrid: martial and divine abilities are open to every preset.
        Ok(CharacterSkills.Learn("shield_bash",out _) && CharacterSkills.Learn("healing_light",out _) && CharacterSkills.Learn("gravity_well",out _),"a Mage learns Shield Bash, Healing Light and Gravity Well");
        Ok(CharacterSkills.Slot(1)=="shield_bash" && CharacterSkills.Slot(2)=="healing_light" && CharacterSkills.Slot(3)=="gravity_well","newly learned abilities fill empty slots");
        Ok(!CharacterSkills.Learn("shield_bash",out _),"the same ability cannot be learned twice");
        Ok(CharacterSkills.Equip(0,"healing_light",out _) && CharacterSkills.Slot(0)=="healing_light" && CharacterSkills.Slot(2)=="arcane_bolt","equipping a slotted ability swaps the two slots");
        Ok(!CharacterSkills.Equip(0,"fireball",out _),"an unlearned ability cannot be equipped");
        Ok(CharacterSkills.Equip(3,null,out _) && CharacterSkills.Slot(3)==null && CharacterSkills.Knows("gravity_well"),"emptying a slot keeps the ability learned");
        var bag=new GameObject("Purse").AddComponent<Inventory>();
        bag.gold=1000;
        Ok(!CharacterSkills.Purchase("fireball",bag,out var why) && bag.gold==1000,$"abilities are not sold outside the guild ({why})");
        Object.DestroyImmediate(bag.gameObject);
        // Learned abilities survive reloading the record.
        CharacterSkills.StorageKey=Store;
        Ok(CharacterSkills.Preset==StartingPreset.Mage && CharacterSkills.Knows("gravity_well") && CharacterSkills.Slot(0)=="healing_light","the character is saved and loads back");
        CharacterSkills.ResetCharacter();
        Ok(CharacterSkills.Preset==StartingPreset.None && !CharacterSkills.Knows("arcane_bolt"),"reset gives a fresh character");
    }

    public static void Casting()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,"cast");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=30;
            if(Time.time>80)throw new TimeoutException();
            job??=Cast();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        Finish();
    }
    static IEnumerator Cast()
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var caster=p.GetComponent<AbilityCaster>();
        var combat=p.GetComponent<CombatController>();
        var hp=p.GetComponent<Health>();
        var bag=p.GetComponent<Inventory>();
        var motor=p.GetComponent<CharacterController>();
        Ok(caster && p.GetComponent<SkillsPanel>(),"the player has the ability caster and the Skills & Magic menu");
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        motor.enabled=false;
        p.transform.SetPositionAndRotation(new Vector3(0,.14f,-10),Quaternion.identity);
        motor.enabled=true;
        var look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        void Face(Vector3 at){var d=at-look.position;float flat=new Vector2(d.x,d.z).magnitude;look.localRotation=Quaternion.Euler(Mathf.Atan2(-d.y,flat)*Mathf.Rad2Deg,0,0);}
        yield return null;

        Ok(!caster.TryCast(0),$"an empty slot does nothing ({caster.LastResult})");
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out var granted),$"Knight preset: {granted}");
        foreach(var id in new[]{"arcane_bolt","healing_light","frost_nova"})CharacterSkills.Learn(id,out _);
        int ward=bag.items.FindIndex(i=>i.definition && i.definition.slot==GearSlot.OffHand);
        Ok(ward>=0 && bag.Equip(ward,GearSlot.OffHand),"the Knight's shield goes on the off hand");

        // Shield Bash on a Scavenger standing in front.
        var mob=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,new Vector3(0,0,-8.6f),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        yield return null;
        Face(mob.Center);yield return null;
        int before=mob.Life.CurrentHealth;float stamina=combat.Stamina;
        bool cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(0);if(!cast)yield return null;}
        Ok(cast,$"Shield Bash starts ({caster.LastResult})");
        for(float end=Time.time+.5f;Time.time<end;)yield return null;
        Ok(mob.Life.CurrentHealth<before,$"Shield Bash hurts ({before} -> {mob.Life.CurrentHealth})");
        Ok(mob.posture.Value>0 || mob.posture.Broken,$"Shield Bash adds posture pressure ({mob.posture.Value:0})");
        Ok(combat.Stamina<stamina,"Shield Bash costs stamina");
        Ok(!caster.TryCast(0) && caster.LastResult=="Recovering","Shield Bash is on cooldown");

        // Arcane Bolt needs a free hand: with sword drawn and shield held it is refused.
        bag.Unequip(bag.items.FindIndex(i=>i.equipped && i.definition && i.definition.slot==GearSlot.OffHand));
        for(float end=Time.time+.6f;Time.time<end;)yield return null;
        mob.transform.position=new Vector3(0,0,-2);
        yield return null;
        Face(mob.Center);yield return null;
        before=mob.Life.CurrentHealth;float mana=combat.Mana;
        CharacterSkills.Equip(1,"arcane_bolt",out _);
        cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(1);if(!cast)yield return null;}
        Ok(cast,$"Arcane Bolt starts ({caster.LastResult})");
        Ok(combat.Mana<mana,$"Arcane Bolt costs mana ({mana:0} -> {combat.Mana:0})");
        for(float end=Time.time+1.2f;Time.time<end;)yield return null;
        Ok(mob.Life.CurrentHealth<before,$"the bolt flies and hits ({before} -> {mob.Life.CurrentHealth})");

        // A wall stops a bolt: one placed between the caster and the creature.
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=new Vector3(0,1,-6);wall.transform.localScale=new Vector3(6,4,.4f);
        Physics.SyncTransforms();
        for(float end=Time.time+1.4f;Time.time<end;)yield return null;
        before=mob.Life.CurrentHealth;
        cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(1);if(!cast)yield return null;}
        for(float end=Time.time+1.3f;Time.time<end;)yield return null;
        Ok(cast && mob.Life.CurrentHealth==before,$"a wall stops the bolt ({before} -> {mob.Life.CurrentHealth})");
        Object.Destroy(wall);

        // Frost Nova slows creatures around the caster.
        mob.transform.position=new Vector3(0,0,-8.3f);
        CharacterSkills.Equip(2,"frost_nova",out _);
        for(float end=Time.time+.6f;Time.time<end;)yield return null;
        // The Scavenger fights back; a hit interrupts a cast, so try again until one goes off.
        int done=caster.Casts;cast=false;
        for(float end=Time.time+15;Time.time<end && caster.Casts==done;)
        {
            if(caster.Pending==null && caster.TryCast(2))cast=true;
            yield return null;
        }
        for(float end=Time.time+.3f;Time.time<end;)yield return null;
        Ok(cast && mob.Chilled && mob.Chill<1,$"Frost Nova slows ({mob.Chill:0.00}, {caster.LastResult})");

        // Healing Light: refused at full health, heals when hurt, never above maximum.
        Object.Destroy(mob.gameObject);
        for(float end=Time.time+.6f;Time.time<end;)yield return null;
        CharacterSkills.Equip(3,"healing_light",out _);
        hp.RestoreFullHealth();
        Ok(!caster.TryCast(3) && caster.LastResult=="Already at full health","Healing Light is refused at full health");
        hp.TakeDamage(15);
        int hurt=hp.CurrentHealth;
        cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(3);if(!cast)yield return null;}
        for(float end=Time.time+.6f;Time.time<end;)yield return null;
        Ok(cast && hp.CurrentHealth>hurt && hp.CurrentHealth<=hp.maxHealth,$"Healing Light heals without overhealing ({hurt} -> {hp.CurrentHealth}/{hp.maxHealth})");

        // Interrupted: a hit during the cast cancels it and refunds half the mana.
        CharacterSkills.Learn("fireball",out _);
        CharacterSkills.Equip(3,"fireball",out _);
        combat.RestoreMana(100);
        for(float end=Time.time+.3f;Time.time<end;)yield return null;
        mana=combat.Mana;
        cast=false;
        for(int tries=0;tries<20 && !cast;tries++){cast=caster.TryCast(3);if(!cast)yield return null;}
        hp.ReceiveHit(5,p.transform.position+p.transform.forward);
        for(float end=Time.time+.8f;Time.time<end;)yield return null;
        Ok(cast && caster.LastResult=="Cast interrupted" && Mathf.Abs(combat.Mana-(mana-15))<1.5f,$"a hit interrupts the cast and half the mana returns ({mana:0} -> {combat.Mana:0}, {caster.LastResult})");

        // Mana recovers slowly, and only after a pause.
        float low=combat.Mana;
        for(float end=Time.time+2;Time.time<end;)yield return null;
        float early=combat.Mana;
        for(float end=Time.time+3;Time.time<end;)yield return null;
        Ok(Mathf.Abs(early-low)<.5f && combat.Mana>early && combat.Mana-early<5,$"mana waits, then recovers slowly ({low:0.0} -> {early:0.0} -> {combat.Mana:0.0})");
        hp.RestoreFullHealth();
    }
}
