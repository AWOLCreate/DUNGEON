using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Professions in play (spec Part IV, sections 26 and 63): at the guild on a scratch character, a Mage who has put points
// into Intelligence and Faith works the bench (medicine, alchemy, salvage, chaplain), uses remedies on itself, meets
// a curse, identifies and lifts it, deciphers a tablet, and the smithing talents change the forge and mending.
//   -executeMethod ProfessionCheck.Run   prints "PROF results N checks, M failures"
[InitializeOnLoad]
public static class ProfessionCheck
{
    const string Key="Dungeon.ProfessionCheck", Store="Dungeon.ProfessionCheck.Character";
    static int count,errors;
    static IEnumerator<object> job;
    static string was;
    static ProfessionCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("PROF FAIL "+what);}else Debug.Log("PROF ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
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
        Clean();CharacterSkills.UseStore(was);
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"PROF results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static LootItemData Part(string id,int n)=>Professions.Item(id) is ItemDefinition d?d.Create(n):null;
    static int Count(Inventory bag,string id)=>bag.items.Where(i=>i.definition && i.definition.id==id).Sum(i=>i.quantity);
    static void Learn(string id){ThiefLedger.Discover(id,"Trial",out _);ThiefLedger.Spend(id,out var m);Debug.Log("PROF learn "+m);}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var bag=DungeonParty.Local<Inventory>();var me=DungeonParty.Local<PlayerAttack>();var combat=me?me.GetComponent<CombatController>():null;var life=me?me.GetComponent<Health>():null;
        Ok(bag && me && combat && life,"the guild gives a local player");
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Mage,bag,out _),"a Mage is chosen");
        var plan=new int[CharacterStats.Count];plan[(int)CharacterStats.Attribute.Intelligence]=1;plan[(int)CharacterStats.Attribute.Faith]=2;
        Ok(CharacterSkills.Allocate(plan,out _),"INT 5 and FTH 6");
        bag.ClearItems();bag.gold=500;
        foreach(var item in Professions.Remedies.Select(Professions.Item).Append(Professions.Item(Professions.Tablet)))
            Ok(item && item.worldPrefab && item.icon && item.worldPrefab.GetComponent<LootItem>()?.definition==item,$"{item?.displayName} has a pickup and an icon");

        // The workbench stands in the guild and opens.
        var bench=UnityEngine.Object.FindAnyObjectByType<Workbench>();
        Ok(bench,"the guild has a workbench");
        if(bench){me.transform.position=bench.transform.position+bench.transform.forward*1.2f;foreach(var _ in Wait(.3f))yield return null;}
        Ok(bench && bench.Usable(me,out _) && bench.Use(me) && me.GetComponent<WorkbenchPanel>().IsOpen,"working at the bench opens its panel");
        me.GetComponent<WorkbenchPanel>()?.Close();

        // Medicine, open to anyone.
        bag.AddItem(Part("hunt.Tattered",2));bag.AddItem(Part("hunt.Ear",8));bag.AddItem(Part("hunt.Crude",3));
        var rec=Professions.Recipes.ToDictionary(r=>r.id);
        Ok(Professions.Craft(bag,rec["bandage"],out var made) && Count(bag,Professions.Bandage)==3 && Count(bag,"hunt.Tattered")==1,"three bandages from one hide: "+made);
        Ok(Professions.Craft(bag,rec["salve"],out made) && Count(bag,Professions.Salve)==1,"a salve from hide and a soft part: "+made);
        // Alchemy needs the skill.
        Ok(!Professions.Craft(bag,rec["draught"],out var why) && why.Contains("Brew Potion"),"brewing needs the Brew Potion skill: "+why);
        ThiefLedger.Grant(200);
        Learn("brew");
        Ok(ThiefLedger.Has("brew") && Professions.Craft(bag,rec["draught"],out made) && Count(bag,Professions.Draught)==1,"with the skill a healing draught is brewed: "+made);
        Ok(Professions.Craft(bag,rec["antidote"],out made) && Professions.Craft(bag,rec["venom"],out made),"an antidote and blade venom");
        Ok(!Professions.Craft(bag,rec["philter"],out why) && why.Contains("crystal"),"a philter wants crystal from Hollowdeep: "+why);

        // Remedies in use.
        life.TakeDamage(60);
        int before=life.CurrentHealth;
        StatusBearer.Apply(me,StatusKind.Bleeding);
        int at=bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Bandage);
        Ok(Professions.Use(combat,bag,at,out var used) && !StatusBearer.Of(me).Has(StatusKind.Bleeding) && Count(bag,Professions.Bandage)==2 && life.CurrentHealth<before+5 && Mending.Active(life),"a bandage stops the bleeding at once and starts closing wounds: "+used);
        foreach(var _ in Wait(Professions.MendSeconds+.5f))yield return null;
        Ok(life.CurrentHealth>=before+18 && !Mending.Active(life),$"over {Professions.MendSeconds} s it closes its wounds ({before} to {life.CurrentHealth})");
        // Balance: a blow stops a dressing, so it is used out of the fight.
        life.TakeDamage(30);StatusBearer.Of(me).Clear(StatusKind.Bleeding);
        at=bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Bandage);
        Professions.Use(combat,bag,at,out _);
        foreach(var _ in Wait(1.5f))yield return null;
        int mid=life.CurrentHealth;life.TakeDamage(1);
        foreach(var _ in Wait(2f))yield return null;
        Ok(!Mending.Active(life) && life.CurrentHealth<=mid,$"a blow stops the dressing ({mid-1} after the blow, {life.CurrentHealth} two seconds later)");
        bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Professions/Bandage")?.Create());
        before=life.CurrentHealth;
        at=bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Draught);
        Ok(Professions.Use(combat,bag,at,out used) && life.CurrentHealth>=before+40 && Count(bag,Professions.Draught)==0,"a healing draught: "+used);
        StatusBearer.Apply(me,StatusKind.Poisoned);
        at=bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Antidote);
        Ok(StatusBearer.Of(me).Has(StatusKind.Poisoned) && Professions.Use(combat,bag,at,out used) && !StatusBearer.Of(me).Has(StatusKind.Poisoned),"an antidote cures poison");
        var dagger=Resources.Load<ItemDefinition>("Loadout/Dagger");
        bag.AddItem(dagger.Create());bag.Outfit(bag.items.FindLastIndex(i=>i.definition==dagger));
        foreach(var _ in Wait(.3f))yield return null;
        at=bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Venom);
        Ok(Professions.Use(combat,bag,at,out used) && Professions.Coated==Professions.VenomBlows,"blade venom coats the weapon: "+used);
        ThiefArts.Roll=()=>.99f;Professions.Venomed(life);
        Ok(Professions.Coated==Professions.VenomBlows-1,"each blow wears the coat down");
        // The H key path: the belt lists what is carried.
        Ok(RemedyBelt.Carried(bag).Contains(Professions.Bandage) && RemedyBelt.Carried(bag).Contains(Professions.Salve),"H can reach the remedies in the pack");
        ThiefArts.Force=true;ThiefArts.Roll=()=>0;
        int had=Count(bag,Professions.Bandage);
        at=bag.items.FindIndex(i=>i.definition && i.definition.id==Professions.Bandage);
        life.TakeDamage(5);
        Ok(Professions.Use(combat,bag,at,out used) && Count(bag,Professions.Bandage)==had,"Efficient Treatment: a bandage not used up: "+used);
        Ok(Professions.Saved(3)==2 && Professions.Precision>1.2f && Professions.RepairRate(bag)<1 && Professions.Wear(bag)<1,"smithing talents: fewer minerals, finer work, cheaper mending, slower wear");
        ThiefArts.Force=null;ThiefArts.Roll=()=>.99f;

        // Salvage.
        var spare=dagger.Create();bag.AddItem(spare);
        int iron=Count(bag,GuildForge.Mineral("iron")?.id??"");
        at=bag.items.FindLastIndex(i=>i.definition==dagger && !i.equipped);
        Ok(Professions.Salvage(bag,at,out var broke) && Count(bag,GuildForge.Mineral("iron").id)>iron,"salvage gives iron: "+broke);
        Ok(!Professions.Salvage(bag,bag.items.FindIndex(i=>i.equipped && i.definition==dagger),out broke),"what is worn is not salvaged: "+broke);

        // Curses: a cursed hauberk, worn, makes blows land harder, unseen until identified well.
        var hauberk=Resources.Load<ItemDefinition>("Loadout/Hauberk");
        var mail=hauberk.Create();mail.enchant="plated";mail.itemName="Plated Hauberk";
        ItemLore.Veil(mail);Professions.Curse(mail,"frail");
        // A pickup carries all of it.
        var go=new GameObject("ProfessionCheck.Drop");var drop=go.AddComponent<LootItem>();drop.SetData(mail);
        var back=drop.GetData();UnityEngine.Object.Destroy(go);
        Ok(back.unknown && back.curse=="frail" && back.hiddenEnchant=="plated" && !back.curseKnown,"a dropped and picked up find keeps its secrets");
        bag.AddItem(mail);int mi=bag.items.FindLastIndex(i=>i.definition==hauberk);mail=bag.items[mi];
        bag.Outfit(mi);
        foreach(var _ in Wait(.3f))yield return null;
        Ok(Professions.CurseTaken(combat)>1.1f && ThiefArts.Graze(combat,40)>40,"the hidden curse bites while worn");
        Learn("identify");   // needs INT 6
        Ok(!ThiefLedger.Has("identify"),"Identify still needs INT 6");
        CharacterSkills.AwardCampaign("prof-trial",3,out _);
        plan=new int[CharacterStats.Count];plan[(int)CharacterStats.Attribute.Intelligence]=1;
        CharacterSkills.Allocate(plan,out _);
        Learn("identify");
        Ok(ThiefLedger.Has("identify"),"at INT 6 Identify is learned");
        var shown=ItemLore.Resolve(mail,bag,0);
        Ok(!mail.unknown && mail.curseKnown && mail.itemName.EndsWith("(cursed)"),"a clear identification shows the curse: "+shown);
        int gold=bag.gold;
        Ok(Professions.Chaplain(bag,mail,out var lifted) && string.IsNullOrEmpty(mail.curse) && bag.gold==gold-Professions.ChaplainFee && Mathf.Approximately(Professions.CurseTaken(combat),1),"the chaplain lifts it for gold: "+lifted);
        var helm=hauberk.Create();Professions.Curse(helm,"dull");Professions.Reveal(helm);bag.AddItem(helm);helm=bag.items.Last(i=>i.curse=="dull");
        Learn("uncurse");
        combat.RestoreMana(999);
        Ok(ThiefLedger.Has("uncurse") && Professions.Uncurse(combat,bag,helm,out lifted) && string.IsNullOrEmpty(helm.curse),"Curse Removal (FTH 6) lifts one with mana: "+lifted);

        // Deciphering.
        bag.AddItem(Professions.Item(Professions.Tablet).Create());
        var tablet=bag.items.First(i=>i.definition.id==Professions.Tablet);
        Ok(!ItemLore.BeginDecipher(combat,bag,tablet,out var read),"without Decipher the script is closed: "+read);
        Learn("decipher");
        combat.RestoreMana(999);
        int known=ThiefLedger.Talents.Count(t=>ThiefLedger.Discovered(t.id));
        Ok(ItemLore.BeginDecipher(combat,bag,tablet,out read) && ItemLore.Reading,"Decipher studies the tablet: "+read);
        read=ItemLore.Tick(combat,0);
        Ok(Count(bag,Professions.Tablet)==0 && Count(bag,Professions.Translated)==1 && ThiefLedger.Talents.Count(t=>ThiefLedger.Discovered(t.id))==known+1,"a deciphered tablet tells of a talent and is worth more: "+read);

        // The profession talents.
        var branches=new[]{"Smithing","Alchemy","Medicine"};
        Ok(branches.All(b=>ThiefLedger.Talents.Count(t=>t.branch==b)>=3) && ThiefLedger.Talents.Length>=60,$"{ThiefLedger.Talents.Length} talents and skills; smithing, alchemy and medicine have their own");
        Ok(ThiefLedger.Professions().Contains("Alchemy") || ThiefLedger.Professions().Contains("Lore"),"what the character has become: "+ThiefLedger.Professions());
    }
}
