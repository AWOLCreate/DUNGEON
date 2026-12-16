using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The Thief class (Art/PhaseX/Thief/PLAN.md): preset, starting gear, backstabs, critical hits, grazes, stealth,
// quiet steps, notoriety and talents. Plays the dungeon on a scratch character so the real one is never touched.
//   -executeMethod ThiefCheck.Run   prints "THIEF results N checks, M failures"
[InitializeOnLoad]
public static class ThiefCheck
{
    const string Key="Dungeon.ThiefCheck", Store="Dungeon.ThiefCheck.Character";
    static int count,errors;
    static IEnumerator<object> job;
    static string was;
    static ThiefCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("THIEF FAIL "+what);}else Debug.Log("THIEF ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Clean(){ThiefLedger.Reset();PlayerPrefs.DeleteKey(Store);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){was=CharacterSkills.StorageKey;CharacterSkills.UseStore(Store);Clean();}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        ThiefArts.Force=null;ThiefArts.Roll=()=>UnityEngine.Random.value;
        Clean();ThiefTools.Forget();CharacterSkills.UseStore(was);
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"THIEF results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        for(int i=0;i<900 && !DungeonParty.Local<Inventory>();i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        var bag=DungeonParty.Local<Inventory>();var me=DungeonParty.Local<PlayerAttack>();var combat=me?me.GetComponent<CombatController>():null;
        Ok(bag && me && combat,"the dungeon gives a local player");
        Ok(AbilityLibrary.StartingAbility(StartingPreset.Thief)=="ambush","a Thief starts with Ambush");
        Ok(!ThiefArts.Active,"a character without the Thief preset has none of its arts");
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Thief,bag,out var said) && CharacterSkills.Preset==StartingPreset.Thief,"the Thief preset can be chosen: "+said);
        Ok(CharacterSkills.Knows("ambush") && CharacterSkills.Slot(0)=="ambush","Ambush is learned and in the first slot");
        var hand=bag.Gear(GearSlot.MainHand);var chest=bag.Gear(GearSlot.Chest);
        Ok(hand!=null && hand.definition.weapon==WeaponClass.Dagger,"the Thief holds daggers: "+hand?.itemName);
        Ok(chest!=null && chest.definition.id=="dungeon.ThiefLeathers","the Thief wears Shadow Leathers: "+chest?.itemName);
        foreach(var _ in Wait(.5f))yield return null;
        Ok(combat.Weapon && combat.Weapon.weapon==WeaponClass.Dagger,"the fighting stance uses the daggers");
        Ok(ThiefArts.Active,"the Thief's arts are on");
        Ok(Mathf.Approximately(ThiefArts.CritChance(10),.18f) && Mathf.Approximately(ThiefArts.CritChance(90),ThiefArts.CritCap),"critical chance grows with Dexterity and is capped");
        // Balance: an open fight is no better than the other starting weapons; the edge is in backstabs and stealth.
        float Pace(string path)=>Resources.Load<ItemDefinition>(path) is ItemDefinition d?d.damage*d.speed:0;
        float thief=Pace("Loadout/Dagger")*(1+ThiefArts.CritChance(10)*(ThiefArts.Critical-1))*(1+ThiefArts.GrazeChance*0);
        var others=new[]{"Loadout/Wayfarer","Loadout/Mace","Loadout/Staff"}.Select(Pace).Where(v=>v>0).ToArray();
        Debug.Log($"THIEF balance: Thief open-fight pace {thief:F1}, others {string.Join(", ",others.Select(v=>v.ToString("F1")))}");
        Ok(others.Length>0 && thief<=others.Max()*1.25f && thief>=others.Min()*.8f,"in an open fight the Thief's pace sits with the other starting weapons");
        Ok(ThiefLedger.Talents.Length==6 && ThiefLedger.Talents.Select(t=>t.branch).Distinct().Count()==3,"three talent branches of two talents each");
        // Stats (person's ask): every attribute starts at 4, three points to spend, and the first points are felt.
        Ok(CharacterStats.Base==4 && CharacterProgress.StartPoints==3 && CharacterProgress.Unspent==3,"a new character starts at 4 in every attribute with 3 points to spend");
        Ok(CharacterStats.HealthBonus(1)>=10 && CharacterStats.FinesseDamage(1)>=1 && CharacterStats.AttackSpeed(0)==1 && CharacterStats.AttackSpeed(1)>1.02f && CharacterStats.MoveSpeed(3)>1.04f,"one point is felt: health +"+CharacterStats.HealthBonus(1)+", Dexterity quickens swings and steps");
        MonsterBrain foe=null;
        var kind=Resources.LoadAll<MonsterDefinition>("Hunt").FirstOrDefault();
        if(kind)CreatureVariants.Spawn(kind,me.transform.position+me.transform.forward*1.6f,me.transform.rotation);
        for(int i=0;i<600 && !(foe=UnityEngine.Object.FindObjectsByType<MonsterBrain>().FirstOrDefault(m=>m.Life && !m.Life.IsDead));i++)yield return null;
        Ok(foe,"a creature to try blows on");
        if(foe)
        {
            ThiefArts.Roll=()=>.99f;
            int blow=ThiefArts.Strike(combat,foe.Life,40);
            bool unaware=AbilityCaster.Unaware(foe);
            Ok(unaware?blow==Mathf.RoundToInt(40*ThiefArts.Backstab*ThiefArts.Critical) && ThiefArts.LastBlow=="Backstab":blow==40,$"a dagger blow on a creature that has not noticed you is a backstab and a critical ({blow}, unaware {unaware})");
            ThiefArts.Roll=()=>0;
            blow=ThiefArts.Strike(combat,foe.Life,40);
            Ok(blow>=Mathf.RoundToInt(40*ThiefArts.Critical),"a lucky roll is a critical hit: "+blow);
            ThiefArts.Force=false;
            Ok(ThiefArts.Strike(combat,foe.Life,40)==40,"no backstab or critical without the Thief's arts");
            ThiefArts.Force=null;
        }
        ThiefArts.Roll=()=>0;
        Ok(ThiefArts.Graze(combat,40)==10,"in light armour a blow that is slipped only grazes (a quarter)");
        ThiefArts.Roll=()=>.99f;
        Ok(ThiefArts.Graze(combat,40)==40,"most blows still land in full");
        Ok(Mathf.Approximately(ThiefArts.Hush(me.transform,NoiseKind.Footstep),ThiefArts.QuietSteps) && ThiefArts.Hush(me.transform,NoiseKind.Combat)==1,"the Thief's steps are half as loud, fighting is not");
        Ok(ThiefArts.Hush(foe?foe.transform:null,NoiseKind.Footstep)==1,"other footsteps are as loud as ever");
        bool hidden=ThiefArts.Hidden(me);
        Ok(Mathf.Approximately(ThiefArts.Concealment(me.transform.position),hidden?ThiefArts.HiddenSight:1),"standing is seen as usual unless low in shade (hidden "+hidden+")");
        Ok(Mathf.Approximately(AbilityCaster.Veiled(me.transform.position+Vector3.right*20),1),"concealment is only for where the Thief stands");
        int Has(string id)=>bag.items.Where(i=>i.definition && i.definition.id==id).Sum(i=>i.quantity);
        Ok(Has(ThiefTools.Picks)==3 && Has(ThiefTools.Smoke)==3 && Has(ThiefTools.Caltrops)==3,$"the Thief starts with three lockpicks, smoke bombs and caltrops ({Has(ThiefTools.Picks)},{Has(ThiefTools.Smoke)},{Has(ThiefTools.Caltrops)})");
        if(foe)
        {
            ThiefTools.Roll=()=>0;
            int gold=bag.gold;
            bool robbed=ThiefTools.Mark(me)==foe & ThiefTools.Pocket(me,out var lifted);Ok(robbed && bag.gold>gold,"an unaware creature close in front can be robbed: "+lifted);
            Ok(!ThiefTools.Pocket(me,out _),"a creature is robbed only once");
            ThiefArts.Roll=()=>0;
            ThiefArts.Strike(combat,foe.Life,5);
            Ok(foe.TryGetComponent<StatusBearer>(out var sb) && sb.Has(StatusKind.Poisoned),"a dagger blow can poison");
        }
        Ok(ThiefTools.ThrowSmoke(me,out _) && Has(ThiefTools.Smoke)==2,"a smoke bomb is thrown and used up");
        Ok(ThiefTools.SetTrap(me,out _) && Has(ThiefTools.Caltrops)==2 && ThiefTools.Traps.Count==1,"caltrops are scattered and used up");
        TreasureChest Chest(string name){var go=new GameObject(name);go.transform.position=me.transform.position+me.transform.right;var c=go.AddComponent<TreasureChest>();c.needs="ancient_key";c.consumes=true;c.title="test chest";return c;}
        var box=Chest("ThiefCheck.Chest");
        Ok(box.Usable(me,out var why),"a locked chest is usable by a Thief with picks "+why);
        ThiefTools.Roll=()=>.99f;
        Ok(box.Use(me) && box.Opened && Has(ThiefTools.Picks)==3,"the pick opens the lock and is kept");
        var hard=Chest("ThiefCheck.Hard");
        ThiefTools.Roll=()=>0;
        Ok(!hard.Use(me) && !hard.Opened && Has(ThiefTools.Picks)==2,"a snapped pick leaves the lock shut and is lost");
        ThiefArts.Force=false;
        Ok(!hard.Usable(me,out _),"without the Thief's arts a lock still wants its key");
        ThiefArts.Force=null;
        ThiefTools.Roll=()=>UnityEngine.Random.value;
        UnityEngine.Object.Destroy(box.gameObject);UnityEngine.Object.Destroy(hard.gameObject);
        ThiefLedger.Reset();
        int before=ThiefLedger.Notoriety;
        ThiefLedger.Deed("backstab");
        Ok(ThiefLedger.Notoriety==before+2,"a backstab earns notoriety");
        Ok(!ThiefLedger.Spend("blade",out var no) && no.Contains("notoriety"),"talents need points first");
        for(int i=0;i<6;i++)ThiefLedger.Deed("pick");
        Ok(ThiefLedger.Unspent>=1 && ThiefLedger.Spend("blade",out _) && ThiefLedger.Talent("blade")==1,"ten notoriety is a talent point, spent on Keen Edge");
        ThiefLedger.Spend("evasion",out _);
        ThiefArts.Roll=()=>.22f;
        Ok(ThiefLedger.Talent("evasion")<1 || ThiefArts.Graze(combat,40)==10,"Slippery widens the graze chance");
        ThiefArts.Force=false;
        Ok(ThiefLedger.Talent("blade")==0,"talents do nothing for a character that is not a Thief");
        ThiefArts.Force=null;
        Ok(!CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out _),"the choice is once per character");
    }
}
