using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// The death rule in force (DeathRules: everything worn, carried and loaded goes, the first day's gear comes back, gold stays) and
// RR-001 in play: a solo player dies in the dungeon, the death screen comes up within 3 s with what is lost and kept,
// the death is already in the save, confirming wakes the player at camp at full health on the next day, and a game
// closed on the death screen applies the same at the next start. Saves go to a scratch folder.
//   -executeMethod DeathCheck.Run   prints "DEATH results N checks, M failures"
[InitializeOnLoad]
public static class DeathCheck
{
    const string Key="Dungeon.DeathCheck",Store="Dungeon.DeathCheck.Character";
    static int count,errors;
    static IEnumerator<object> job;
    static string folder;static bool wasEnabled;
    static DeathCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("DEATH FAIL "+what);}else Debug.Log("DEATH ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){folder=Path.Combine(Path.GetTempPath(),"DungeonDeathCheck");Directory.CreateDirectory(folder);SaveVault.FolderOverride=folder;wasEnabled=SaveVault.Enabled;SaveVault.Enabled=true;}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SaveVault.FolderOverride=null;SaveVault.Enabled=wasEnabled;
        StartingArmory.Forget();CharacterSkills.ResetCharacter();DeathRules.everything=true;DeathRules.Reset();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"DEATH results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static T Get<T>(object o,string f)=>(T)o.GetType().GetField(f,Any).GetValue(o);
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static Inventory Bag=>DungeonParty.Local<Inventory>();
    static bool In(string scene)=>SceneManager.GetActiveScene().name==scene && DungeonParty.Local<Health>() && !LoadingVeil.Busy;
    static List<LootItemData> Cargo(RunManager rm)=>Get<List<LootItemData>>(rm,"savedCaravanCargo");
    static void Load(LootItemData d)=>typeof(CaravanZone).GetMethod("SpawnCargoItem",Any).Invoke(UnityEngine.Object.FindAnyObjectByType<CaravanZone>(),new object[]{d});
    // The kit as it was chosen: what is in the pack is exactly that, worn, and worth nothing.
    static bool DayOne(StartingArmory.Kit kit)=>Bag.items.Count==kit.items.Count && kit.items.All(n=>Bag.items.Any(i=>i.definition && i.definition.name==n && i.value==0 && i.wear==0)) &&
        Bag.Gear(GearSlot.MainHand)?.definition==kit.MainHand && Bag.Gear(GearSlot.OffHand)?.definition==kit.OffHand && Bag.Gear(GearSlot.Chest)?.definition==kit.Worn(GearSlot.Chest);
    static string Held=>string.Join(", ",Bag.items.Select(i=>i.itemName+(i.equipped?"*":"")+(i.quantity>1?" x"+i.quantity:"")));
    static void Fill(int gold)
    {
        Bag.capacity=40;Bag.baseMaxWeight=400;
        foreach(var (n,v,q) in new[]{("Kingwood reliquary of the drowned chancellor, sealed",620,1),("Gold idol",310,1),("Hound pelt",22,5),("Old coin",2,20),("Cracked cup",0,1)})
            Bag.items.Add(new LootItemData(n,v,.1f){quantity=q});
        Bag.gold=gold;Bag.Refresh();
    }
    static IEnumerator<object> Play()
    {
        // Waits on time, not frames (Art/QA/FRAME_WAITS.md): loads on the wall clock, the death screen on unscaled time.
        CharacterSkills.UseStore(Store);CharacterSkills.ResetCharacter();StartingArmory.Forget();StartingArmory.Enabled=true;
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Health>(),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var rm=RunManager.Instance;var life=DungeonParty.Local<Health>();
        Ok(rm && life && RunManager.Solo,"a solo player in the dungeon");
        foreach(var b in UnityEngine.Object.FindObjectsByType<MonsterBrain>())b.gameObject.SetActive(false);
        CharacterSkills.ChoosePreset(StartingPreset.Knight,Bag,out _);
        Ok(StartingArmory.DayOneGear().Count==0,"while the first gear is still to be chosen, there is none to give back");
        Appearance.Preview(Appearance.Look.Fresh());
        // The kit of the first day (claimed as at camp; the claim itself refuses in the dungeon).
        var kit=StartingArmory.Suggest(StartingPreset.Knight);
        var record=Activator.CreateInstance(typeof(StartingArmory).GetNestedType("Record",BindingFlags.NonPublic));
        record.GetType().GetField("claimed").SetValue(record,true);record.GetType().GetField("kit").SetValue(record,kit);
        PlayerPrefs.SetString(CharacterSkills.StorageKey+".Armory",JsonUtility.ToJson(record));
        // QA H1: a development revive undoes the death completely.
        life.TakeDamage(99999);
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null;
        life.GetComponent<PlayerDeathHandler>().RevivePlayer();
        foreach(var _ in Wait(.3f))yield return null;
        Ok(!rm.SoloDeathPending && !DeathScreen.Showing && !life.IsDead && !Get<bool>(rm,"fellThisExpedition"),"a development revive leaves no death pending for the next extraction");

        // ---- a death with a full pack, better gear on, gold, and cargo in the caravan ----
        Bag.ClearItems();
        foreach(var i in StartingArmory.DayOneGear())Bag.items.Add(i);
        var better=Resources.Load<ItemDefinition>("Loadout/Hauberk").Create();better.wear=9;
        foreach(var i in Bag.items)if(i.definition.slot==GearSlot.Chest)i.equipped=false;
        better.equipped=true;Bag.items.Add(better);
        Fill(42);
        Load(new LootItemData("Cargo ingot",130,2));Load(new LootItemData("Cargo urn",55,2));
        foreach(var _ in Wait(1))yield return null;
        int cargo=UnityEngine.Object.FindAnyObjectByType<CaravanZone>().CreateSnapshot().Count;
        Ok(cargo==2,$"two things are loaded in the caravan ({cargo})");
        int day=rm.currentDay;
        int things=Bag.items.Sum(i=>i.quantity)+cargo,worth=Bag.items.Sum(i=>i.value*i.quantity)+185;
        life.TakeDamage(99999);
        float fell=Time.realtimeSinceStartup;
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null; // was 600 frames: 1 s at 600 fps though 3 s are allowed
        Ok(DeathScreen.Showing && Time.realtimeSinceStartup-fell<3,$"the death screen comes up within 3 s ({Time.realtimeSinceStartup-fell:F1} s)");
        Ok(rm.SoloDeathPending,"the death is marked at once");
        var saved=File.Exists(SaveVault.MainPath)?File.ReadAllText(SaveVault.MainPath):"";
        Ok(saved.Contains("soloDeathPending\\\":true") || saved.Contains("\"soloDeathPending\":true"),$"and written to the save before anything else happens ({SaveVault.LastResult}, {SaveVault.MainPath}, enabled {SaveVault.Enabled})");
        var d=DeathScreen.Recap;
        Ok(d.mode==LootLostCard.Mode.Alone && d.things==things && d.worth==worth && d.rows.Sum(r=>r.count)+d.moreThings==things,$"it accounts for everything worn, carried and loaded ({d.things} of {things} things, {d.worth} of {worth} gold)");
        Ok(d.also.Contains("cargo (2 things") && d.kept.Contains("42 gold") && d.kept.Contains("starting gear") && !d.kept.Contains("cargo"),$"and says what else goes and what stays ({d.also} {d.kept})");
        foreach(var _ in Wait(DeathScreen.Delay+.2f))yield return null;
        Ok(DeathPortrait.Face,"the character's own face was drawn");
        var bad=new List<string>();
        foreach(var z in new Vector2Int[]{new(1920,1080),new(2560,1440),new(1280,720),new(3440,1440),new(1280,800),new(1024,768)})bad.AddRange(LootLostCard.Problems(LootLostCard.Measure(z.x,z.y,d)).Select(b=>$"{z.x}x{z.y}: {b}"));
        Ok(bad.Count==0,"nothing overlaps or leaves the screen at six sizes "+string.Join("; ",bad));
        Shot("Full_1920",5,1920,1080);Shot("Full_early",.24f,1920,1080);Shot("Full_1024",5,1024,768);Shot("Full_3440",5,3440,1440);
        // The other faces a character can have, for the eye to judge.
        int n=0;
        foreach(var look in new[]{new Appearance.Look{face="Face_Drawn",hair="Hair_Long",beard="Beard_Full",skin=2,hairColour=1},new Appearance.Look{face="Face_Drawn",head="Hood_Cowl",cloak="Cloak_Long",skin=4},new Appearance.Look{face="Face_Eyes",hair="Hair_Swept",hairColour=2,skin=1}})
        {
            Appearance.Preview(look);foreach(var _ in Wait(.5f))yield return null;
            DeathPortrait.Take(life.gameObject);Shot("Face_"+(++n),5,1920,1080);
        }
        Appearance.EndPreview();foreach(var _ in Wait(.3f))yield return null;
        DeathScreen.Confirm();
        Ok(DeathScreen.Recap==null && !DeathPortrait.Face,"the picture goes with the screen");
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        life=DungeonParty.Local<Health>();
        Ok(SceneManager.GetActiveScene().name=="CampScene" && !DeathScreen.Showing,"confirming returns to camp");
        Ok(life && !life.IsDead && life.CurrentHealth>=life.maxHealth-1,$"awake at camp at full health ({(life?life.CurrentHealth:0)})");
        Ok(!rm.SoloDeathPending && rm.currentDay==Mathf.Min(day+1,rm.maxDays),$"the day ended ({day} to {rm.currentDay})");
        Ok(DayOne(kit),"nothing is left but the first day's gear, worn as it was chosen: "+Held);
        Ok(Bag.gold==42 && Cargo(rm).Count==0,$"the gold is kept, the caravan is empty ({Bag.gold} gold, {Cargo(rm).Count} loaded)");
        Ok(rm.RecentCampReturnSummary.Contains("full health") && rm.RecentCampReturnSummary.Contains("cargo") && rm.RecentCampReturnSummary.Contains("starting gear"),"camp says what happened: "+rm.RecentCampReturnSummary);

        // ---- closed on the death screen: the next start (any scene but the dungeon) applies the same ----
        day=rm.currentDay;
        Fill(17);foreach(var _ in Wait(.2f))yield return null;
        SaveVault.Gather();
        Cargo(rm).Add(new LootItemData("Cargo ingot",130,2));
        typeof(RunManager).GetField("soloDeathPending",Any).SetValue(rm,true);
        SceneManager.LoadScene("CampScene");
        foreach(var _ in Wait(2))yield return null;
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),30f))yield return null;
        Ok(!rm.SoloDeathPending && rm.RecentCampReturnSummary.Contains("You died") && rm.currentDay==Mathf.Min(day+1,rm.maxDays),"a death left on the screen is applied at the next start: "+rm.RecentCampReturnSummary);
        Ok(DayOne(kit) && Bag.gold==17 && Cargo(rm).Count==0,$"with the same cost ({Held}; {Bag.gold} gold, {Cargo(rm).Count} loaded)");

        // ---- giving an expedition up costs what a fall costs ----
        rm.currentDay=1;rm.GoToDungeon();
        foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(DayOne(kit),"the first day's gear goes back into the dungeon: "+Held);
        Fill(9);
        SettingsMenu.Live.Show(true);SettingsMenu.Live.PressAbandon();
        string warn=SettingsMenu.Live.AbandonWarning;
        Ok(warn.Contains("whole pack") && warn.Contains("what you wear") && warn.Contains("cargo"),"the warning names it all: "+warn);
        SettingsMenu.Live.PressAbandon();
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(DayOne(kit) && Bag.gold==9,$"abandoned: only the first day's gear and the gold ({Held}; {Bag.gold} gold)");

        // ---- the party's words, and the older rule behind its one switch ----
        Fill(9);
        var p=LootLostCard.From(Bag,new[]{new LootItemData("Cargo ingot",130,2)},"",LootLostCard.Mode.Party);
        Ok(p.things==Bag.items.Sum(i=>i.quantity) && p.kept.Contains("If no one makes it back") && p.ButtonLabel!=d.ButtonLabel,$"in a party the cargo is not lost yet ({p.also} {p.kept})");
        DeathRules.everything=false;DeathRules.Reset();
        var older=LootLostCard.From(Bag,null,"+5 damage");
        Ok(older.things==0 && older.also.Contains("+5 damage") && older.kept.Contains("what you wear") && older.kept.Contains("what you carry") && older.kept.Contains("cargo"),$"a changed rule changes the screen ({older.also} {older.kept})");
        DeathRules.everything=true;DeathRules.Reset();
        // The player text never names the debug revive.
        var src=File.ReadAllText("Assets/Scripts/PlayerDeathHandler.cs");
        Ok(!src.Contains("Press Y") && src.Contains("Debug.isDebugBuild"),"Y revives only in development builds and is never named");
    }
    static void Shot(string name,float t,int w,int h)
    {
        var rt=new RenderTexture(w,h,24){antiAliasing=1};
        DeathScreen.PaintTo(rt,t);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();RenderTexture.active=null;rt.Release();
        Directory.CreateDirectory("Logs/Death");File.WriteAllBytes("Logs/Death/"+name+".png",tex.EncodeToPNG());
    }
}
