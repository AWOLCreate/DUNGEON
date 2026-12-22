using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Open builds (Art/PhaseX/Thief/PLAN.md): presets only start a character; talents open to every character make the
// build. Backstabs, grazes, hiding, quiet steps, poison, pickpocketing, lockpicking and Identify are talents with
// attribute requirements. Plays the dungeon on a scratch character so the real one is never touched.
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
        ThiefArts.Force=null;ThiefArts.Roll=()=>UnityEngine.Random.value;ThiefTools.Roll=()=>UnityEngine.Random.value;
        Clean();ThiefTools.Forget();CharacterSkills.UseStore(was);
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"THIEF results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var bag=DungeonParty.Local<Inventory>();var me=DungeonParty.Local<PlayerAttack>();var combat=me?me.GetComponent<CombatController>():null;
        Ok(bag && me && combat,"the dungeon gives a local player");
        // A Knight learns the Thief's arts: nothing belongs to a preset.
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out var said),"a Knight is chosen: "+said);
        Ok(ThiefLedger.Unspent==1,"every new character starts with one talent point");
        Ok(ThiefLedger.Discovered("swordsman") && ThiefLedger.Discovered("bulwark") && !ThiefLedger.Discovered("backstab"),"the Knight's preset suggests two talents, discovered from the start");
        Ok(!ThiefLedger.Spend("backstab",out var hidden) && hidden.Contains("not been discovered") && ThiefLedger.StateOf("backstab")==ThiefLedger.State.Undiscovered,"eligibility is not ownership: an undiscovered talent cannot be learned: "+hidden);
        Ok(ThiefLedger.Discover("backstab","A test manual",out _) && ThiefLedger.StateOf("backstab")==ThiefLedger.State.Locked,"discovered but locked below its attribute");
        Ok(!ThiefLedger.Spend("backstab",out var need) && need.Contains("DEX 5"),"talents ask for an attribute: "+need);
        var plan=new int[CharacterStats.Count];plan[(int)CharacterStats.Attribute.Dexterity]=1;plan[(int)CharacterStats.Attribute.Intelligence]=2;
        Ok(CharacterSkills.Allocate(plan,out _) && ThiefLedger.Attribute(CharacterStats.Attribute.Dexterity)==5,"one Dexterity point reaches DEX 5");
        Ok(ThiefLedger.StateOf("backstab")==ThiefLedger.State.Eligible && ThiefLedger.Spend("backstab",out _) && ThiefLedger.Talent("backstab")==1,"eligible, then learned: the Knight learns Backstab");
        ThiefLedger.Grant(6*ThiefLedger.Per); // six talent points
        // Asked before it is discovered: the mentor refuses below guild rank D and takes no gold.
        string hall=GuildStanding.StorageKey;GuildStanding.StorageKey=Store+".Guild";PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",99);
        int rich=bag.gold;bag.AddGold(1000);
        bool held=!ThiefLedger.Study("pathfinder",bag,out var early);Ok(held && early.Contains("guild rank D") && bag.gold==rich+1000 && !ThiefLedger.Discovered("pathfinder"),"a mentor holds Pathfinder back, and takes no gold: "+early);
        bag.SpendGold(1000);PlayerPrefs.DeleteKey(GuildStanding.StorageKey+".Reputation");GuildStanding.StorageKey=hall;
        foreach(var id in new[]{"lockpicking","fingers","shadow","identify","brawler","pathfinder","surgical"})ThiefLedger.Discover(id,"A test manual",out _);
        foreach(var id in new[]{"lockpicking","fingers","shadow"})ThiefLedger.Spend(id,out _);
        Ok(ThiefLedger.Attribute(CharacterStats.Attribute.Intelligence)==6,"two Intelligence points reach INT 6");
        Ok(ThiefLedger.Spend("identify",out _) && !ThiefLedger.Spend("identify",out _),"Identify is learned once");
        Ok(!ThiefLedger.Spend("brawler",out var might) && might.Contains("STR 6"),"Heavy Hands asks for STR 6: "+might);
        Ok(Mathf.Approximately(ThiefArts.CritChance(90),ThiefArts.CritBase),"without Critical Precision, Dexterity adds no critical chance");
        ThiefArts.Force=true;
        Ok(Mathf.Approximately(ThiefArts.CritChance(90),ThiefArts.CritCap),"Critical Precision lets Dexterity raise it, capped");
        ThiefArts.Force=null;
        var surgical=ThiefLedger.Get("surgical");
        Ok(surgical.needs.Length==2 && ThiefLedger.Missing(surgical).Contains("Critical Precision"),"several attributes and an earlier talent as prerequisites: "+string.Join(", ",ThiefLedger.Missing(surgical)));
        var offers=ThiefLedger.Mentors(3);
        Ok(offers.Length==ThiefLedger.Offers && offers.Select(t=>t.id).Distinct().Count()==offers.Length && offers.Select(t=>t.id).SequenceEqual(ThiefLedger.Mentors(3).Select(t=>t.id)) && !offers.Select(t=>t.id).SequenceEqual(ThiefLedger.Mentors(4).Select(t=>t.id)),"the guild's mentors offer three talents a campaign, the same all campaign");
        int purse=bag.gold;
        Ok(!ThiefLedger.Study(offers.First(t=>!ThiefLedger.Discovered(t.id)).id,bag,out var away) && bag.gold==purse,"mentors teach only at the guild: "+away);
        Ok(ThiefLedger.DiscoverFrom(12345,"A manual in the chest",out var manual),"a chest manual discovers a talent: "+manual);
        // QA L3: mentors pass over what is known; a felled creature is a deed.
        foreach(var t in ThiefLedger.Mentors(5))ThiefLedger.Discover(t.id,"test",out _);
        var fresh=ThiefLedger.Mentors(5);
        Ok(fresh.Length==ThiefLedger.Offers && fresh.All(t=>!ThiefLedger.Discovered(t.id)),"mentors never offer a talent already known");
        int fame=ThiefLedger.Notoriety;ThiefLedger.Deed("kill");
        Ok(ThiefLedger.Notoriety==fame+ThiefLedger.Worth["kill"] && System.IO.File.ReadAllText("Assets/Scripts/ExpeditionJournal.cs").Contains("Deed(\"kill\")"),"felling a creature earns renown");
        // QA M3: camp storage keeps a piece's own weight and value (a curse's pounds, a forged worth).
        string campWas=CampWorks.StorageKey;CampWorks.StorageKey="Dungeon.ThiefCheck.Camp";CampWorks.ResetCamp();CampWorks.Reload();
        PlayerPrefs.SetInt(CampWorks.StorageKey+".Level.warehouse",1);
        var axe=Resources.Load<ItemDefinition>("Loadout/Dagger").Create();Professions.Curse(axe,"leaden");axe.value=999;
        float heavy=axe.weight;bag.AddItem(axe);int at=bag.items.Count-1;
        bool stored=CampWorks.Deposit(bag,at,out var storeSaid),back=CampWorks.Withdraw(bag,0,out var backSaid);
        var again=bag.items.LastOrDefault();
        Ok(stored && back && again!=null && Mathf.Approximately(again.weight,heavy) && again.value==999 && again.curse=="leaden",$"stored and taken back, a cursed piece keeps its weight and value ({storeSaid} {backSaid} {again?.weight} lb, {again?.value})");
        Professions.Lift(again);
        Ok(Mathf.Approximately(again.weight,Resources.Load<ItemDefinition>("Loadout/Dagger").Create().weight),"and lifting the curse gives back the true weight, no lighter");
        bag.Remove(bag.items.IndexOf(again),1);
        CampWorks.ResetCamp();CampWorks.StorageKey=campWas;CampWorks.Reload();
        // Daggers bought anywhere: a Knight with daggers backstabs as well as a Thief.
        var dagger=Resources.Load<ItemDefinition>("Loadout/Dagger");
        bag.ClearItems();   // the Knight puts down sword, ward and hauberk for paired daggers and no armour
        bag.AddItem(dagger.Create());bag.Outfit(bag.items.FindLastIndex(i=>i.definition==dagger));
        foreach(var _ in Wait(.5f))yield return null;
        Ok(combat.Weapon==dagger,"the Knight holds daggers");
        var kind=Resources.LoadAll<MonsterDefinition>("Hunt").FirstOrDefault();
        if(kind)CreatureVariants.Spawn(kind,me.transform.position+me.transform.forward*1.6f,me.transform.rotation);
        MonsterBrain foe=null;
        for(int i=0;i<600 && !(foe=UnityEngine.Object.FindObjectsByType<MonsterBrain>().FirstOrDefault(m=>m.Life && !m.Life.IsDead));i++)yield return null;
        Ok(foe,"a creature to try blows on");
        if(foe)
        {
            ThiefArts.Roll=()=>.99f;
            int blow=ThiefArts.Strike(combat,foe.Life,40);
            bool unaware=AbilityCaster.Unaware(foe);
            Ok(unaware && blow==Mathf.RoundToInt(40*ThiefArts.BackstabScale[1]*ThiefArts.Critical) && ThiefArts.LastBlow=="Backstab",$"a backstab at rank 1 is x1.8 and critical ({blow})");
            ThiefArts.Force=false;
            Ok(ThiefArts.Strike(combat,foe.Life,40)==40,"without the talent there is no backstab");
            ThiefArts.Force=null;
            ThiefTools.Roll=()=>0;
            int gold=bag.gold;
            bool robbed=ThiefTools.Pocket(me,out var lifted);
            Ok(robbed && bag.gold>gold,"Light Fingers robs an unaware creature: "+lifted);
        }
        var picks=Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.id==ThiefTools.Picks);
        bag.AddItem(picks.Create(2));
        Ok(ThiefTools.CanPick(me),"with Lockpicking and picks, a Knight can pick locks");
        var go=new GameObject("ThiefCheck.Chest");go.transform.position=me.transform.position+me.transform.right;
        var box=go.AddComponent<TreasureChest>();box.needs="ancient_key";box.consumes=true;box.title="test chest";
        ThiefTools.Roll=()=>.99f;
        Ok(box.Usable(me,out var why) && box.Use(me) && box.Opened,"the Knight picks a lock "+why);
        UnityEngine.Object.Destroy(go);
        ThiefArts.Force=true;
        ThiefArts.Roll=()=>0;
        Ok(ThiefArts.Graze(combat,40)<=10,"Slippery and Thick Hide soften blows");
        Ok(Mathf.Approximately(ThiefArts.Hush(me.transform,NoiseKind.Footstep),ThiefArts.QuietSteps),"Shadowed quiets the steps");
        ThiefArts.Force=null;
        // Identify: a rare find comes unidentified and does nothing until identified.
        var blade=Resources.Load<ItemDefinition>("Loadout/Wayfarer");
        var find=blade.Create();find.enchant="keen";find.itemName="Keen Wayfarer";
        ItemLore.Veil(find);
        Ok(find.unknown && find.enchant=="" && find.itemName.StartsWith("Unidentified"),"a rare find is veiled: "+find.itemName);
        bag.AddItem(find);
        find=bag.items.First(i=>i.unknown);
        var copy=blade.Create();copy.enchant="keen";copy.itemName="Keen Wayfarer";ItemLore.Veil(copy);copy.grade=3;
        Ok(!ItemLore.Appraiser(bag,find,out var fee) && find.unknown,"the appraiser works at the guild only: "+fee);
        combat.RestoreMana(999);
        float mana=combat.Mana;
        Ok(ItemLore.Begin(combat,bag,find,out _) && combat.Mana<=mana-ItemLore.Mana+.01f && ItemLore.Studying==find,"Identify is a deliberate study of one find, paid in mana");
        Ok(ItemLore.Tick(combat)==null && find.unknown,"the study takes time");
        var shown=ItemLore.Tick(combat,0);
        Ok(!find.unknown && find.enchant=="keen" && bag.items.Any(i=>i.enchant=="keen" && !i.unknown),"Identify reveals it: "+shown);
        float hard=ItemLore.Chance(copy);
        Ok(hard<ItemLore.Chance(find),"higher-grade finds are harder to identify");
        var part=ItemLore.Resolve(copy,bag,hard+.1f);
        Ok(ItemLore.Partial(copy) && copy.enchant=="" && copy.itemName=="Keen Wayfarer","a near miss identifies partly: the name, not the enchantment: "+part);
        // Many talents across playstyles, each asking for an attribute; some teach a skill.
        Ok(ThiefLedger.Talents.Length>=30 && ThiefLedger.Talents.All(t=>t.min>=5) && ThiefLedger.Talents.Select(t=>t.need).Distinct().Count()>=6,$"{ThiefLedger.Talents.Length} talents across {ThiefLedger.Talents.Select(t=>t.branch).Distinct().Count()} branches, every one asking for an attribute");
        Ok(ThiefLedger.Talents.Select(t=>t.id).Distinct().Count()==ThiefLedger.Talents.Length && ThiefLedger.Talents.Where(t=>t.grants!=null).All(t=>AbilityLibrary.Get(t.grants)!=null),"talent ids are unique and every taught skill exists");
        ThiefLedger.Grant(20);
        // Recall costs 400 gold and guild rank D at the lectern: the talent that teaches it is no way round that.
        string guild=GuildStanding.StorageKey;GuildStanding.StorageKey=Store+".Guild";PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",99);
        var path=ThiefLedger.Get("pathfinder");
        bool barred=!ThiefLedger.Spend("pathfinder",out var low);Ok(barred && path.Price==250 && low.Contains("guild rank D") && !CharacterSkills.Knows("recall") && ThiefLedger.StateOf("pathfinder")==ThiefLedger.State.Locked,"below guild rank D Pathfinder is locked, for 250 gold: "+low);
        PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",100);
        Ok(ThiefLedger.Spend("pathfinder",out var taught) && CharacterSkills.Knows("recall"),"a talent teaches a skill: "+taught);
        PlayerPrefs.DeleteKey(GuildStanding.StorageKey+".Reputation");GuildStanding.StorageKey=guild;
        var life=me.GetComponent<Health>();int hp=life.maxHealth;
        ThiefArts.Force=true;
        me.GetComponent<CharacterStats>().Apply();
        Ok(life.maxHealth>=hp+30 && ThiefArts.Mastery(Resources.Load<ItemDefinition>("Loadout/Mace"))>1.2f && ThiefArts.Haggle<1,$"Stout, Crusher and Haggler take effect (health {hp} to {life.maxHealth})");
        ThiefArts.Force=null;
        me.GetComponent<CharacterStats>().Apply();
        // Balance: the Thief preset's daggers sit with the other starting weapons in an open fight.
        float Pace(string path)=>Resources.Load<ItemDefinition>(path) is ItemDefinition d?d.damage*d.speed:0;
        float pace=Pace("Loadout/Dagger")*(1+ThiefArts.CritChance(4)*(ThiefArts.Critical-1));
        var others=new[]{"Loadout/Wayfarer","Loadout/Mace","Loadout/Staff"}.Select(Pace).Where(v=>v>0).ToArray();
        Debug.Log($"THIEF balance: dagger pace {pace:F1}, others {string.Join(", ",others.Select(v=>v.ToString("F1")))}");
        Ok(pace<=others.Max()*1.25f && pace>=others.Min()*.8f,"in an open fight the daggers sit with the other starting weapons");
        Ok(CharacterStats.Base==4 && CharacterStats.HealthBonus(1)>=10 && CharacterStats.AttackSpeed(1)>1.02f,"stats start at 4 and one point is felt");
        Ok(ThiefLedger.Talents.Select(t=>t.branch).Distinct().Count()>=5 && ThiefLedger.Talents.Select(t=>t.need).Distinct().Count()>=4,"talents span several professions and attributes");
        Ok(ThiefLedger.Talents.Count(t=>t.needs.Length>1)>=8 && ThiefLedger.Talents.Count(t=>t.skill)>=2,"hybrid talents ask for two attributes; Identify and Appraise are skills");
        Ok(ThiefLedger.Professions().Contains("Larceny"),"what the character has become: "+ThiefLedger.Professions());
    }
}
