#if DUNGEON_CHEATS || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The test build tries its own cheats: "Dungeon.exe -cheatrun <folder>" founds a company of its own (only where
// nobody has one yet, and it is deleted afterwards), goes to every place, uses every cheat and says in the log and in Cheats.txt what came of it, with pictures.
// The editor runs the same through CheatCheck.
public sealed class CheatRun : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        if(Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-cheatrun");
        if(at>=0 && at+1<args.Length)Begin(args[at+1]);
    }
    public static CheatRun Begin(string folder)
    {
        Directory.CreateDirectory(folder);
        if(Application.isEditor)
        {
            string saves=Path.GetFullPath(Path.Combine(folder,"Saves"));if(Directory.Exists(saves))Directory.Delete(saves,true);
            SaveVault.FolderOverride=saves;
        }
        var o=new GameObject("Cheat run");DontDestroyOnLoad(o);var r=o.AddComponent<CheatRun>();r.folder=folder;return r;
    }
    string folder;int checks,fails,errors;readonly List<string> lines=new();
    public bool Done {get;private set;}
    public int Fails=>fails;
    void OnEnable()=>Application.logMessageReceived+=Heard;
    void OnDisable()=>Application.logMessageReceived-=Heard;
    void Heard(string text,string stack,LogType type)
    {
        if(type!=LogType.Error && type!=LogType.Exception && type!=LogType.Assert)return;
        errors++;string s="HEARD "+text.Split('\n')[0]+"  "+stack.Split('\n')[0];if(lines.Count<200 && !lines.Contains(s))lines.Add(s);
    }
    void Ok(bool pass,string what){checks++;if(!pass)fails++;string s=(pass?"CHEAT PASS ":"CHEAT FAIL ")+what;lines.Add(s);Debug.Log(s);}
    IEnumerator Shot(string name)
    {
        if(Application.isBatchMode)yield break;
        string path=Path.Combine(folder,name+".png");if(File.Exists(path))File.Delete(path);
        yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
        for(float end=Time.realtimeSinceStartup+5;Time.realtimeSinceStartup<end && !File.Exists(path);)yield return null;
    }
    static IEnumerator Wait(float s){for(float until=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<until;)yield return null;}
    IEnumerator Idle(){yield return null;for(float until=Time.realtimeSinceStartup+240;CheatDeeds.Busy && Time.realtimeSinceStartup<until;)yield return null;yield return Wait(1);}
    IEnumerator Start()
    {
        yield return Wait(1);
        SaveVault.Enabled=true;   // batch mode, with no window, has it off
        Ok(CheatMenu.Live,"the cheat menu is there");
        // In the built game this uses the usual folder, and clears it afterwards: never where somebody has been playing.
        if(!Application.isEditor && (Application.productName!="DUNGEON Cheats" || CompanyStore.List().Count>0)){Debug.Log("CHEAT FAIL there are companies here already: nothing was tried");Application.Quit(2);yield break;}
        yield return Shot("Title");
        lines.Add("Saves in "+SaveVault.Folder);
        string mine=null;
        Ok(TitleScreen.NewCompany("Cheat run","Standard"),"a company is founded "+TitleScreen.Problem);mine=SaveVault.ActiveId;
        for(float until=Time.realtimeSinceStartup+90;!(CheatDeeds.Scene==CheatDeeds.Camp && CheatDeeds.Me) && Time.realtimeSinceStartup<until;)yield return null;
        yield return Wait(3);
        Ok(CheatDeeds.Me,"the camp has loaded");
        if(!CheatDeeds.Me){End(mine);yield break;}
        // An ordinary save, written by the worker thread.
        SaveVault.Flush();int saved=SaveVault.Saves,failed=SaveVault.Failures;
        SaveVault.SaveAsync("cheat run");for(float until=Time.realtimeSinceStartup+10;SaveVault.InFlight && Time.realtimeSinceStartup<until;)yield return null;
        SaveVault.Flush();   // batch mode has no one to collect it
        Ok(SaveVault.Saves>saved && SaveVault.Failures==failed,"an ordinary save is written in the background ("+SaveVault.LastResult+")");
        // You.
        var bag=CheatDeeds.Mine<Inventory>();int gold=bag.gold;CheatDeeds.Gold(1000);Ok(bag.gold==gold+1000,"gold");
        int points=CharacterSkills.UnspentPoints;CheatDeeds.AttributePoints(10);Ok(CharacterSkills.UnspentPoints==points+10,"attribute points");
        CheatDeeds.Renown();Ok(ThiefLedger.Unspent>=10,"talent points");
        CheatDeeds.Rank();Ok(GuildStanding.Current==GuildRank.S,"the highest guild rank");
        if(CharacterSkills.Preset==StartingPreset.None)CharacterSkills.ChoosePreset(StartingPreset.Mage,bag,out _);
        CheatDeeds.Say(CheatDeeds.Learn());var unknown=AbilityLibrary.All.Where(a=>a.unavailable==null && !CharacterSkills.Knows(a.id)).Select(a=>a.id).ToList();
        Ok(unknown.Count==0,"every ability is learned ("+string.Join(", ",unknown)+")");
        // Things: every one of them can be had, every wearable can be put on.
        CheatDeeds.Pack(true);yield return null;
        var missing=new List<string>();var refused=new List<string>();
        foreach(var d in CheatDeeds.Things)
        {
            if(!bag.AddItem(d.Create()))missing.Add(d.name);
            if(CheatDeeds.Wearable(d))
            {
                if(d.light!=LightKind.None)for(float until=Time.time+5;!CheatDeeds.Mine<CombatController>().CanChangeGear && Time.time<until;)yield return null;
                CheatDeeds.Wear(d);if(!bag.items.Any(i=>i.definition==d && i.equipped))refused.Add(d.name);yield return null;
            }
            if(bag.items.Count>150)foreach(var i in bag.items.Where(i=>!i.equipped).ToArray())bag.items.Remove(i);
        }
        Ok(missing.Count==0,$"{CheatDeeds.Things.Count} things can be had (not: {string.Join(", ",missing)})");
        Ok(refused.Count==0,$"{CheatDeeds.Things.Count(CheatDeeds.Wearable)} wearables go on (not: {string.Join(", ",refused)})");
        foreach(var s in EquipmentSets.All){CheatDeeds.WearSet(s.id);Ok(EquipmentSets.Worn(bag,s)==4,s.name+" set worn whole ("+EquipmentSets.Worn(bag,s)+")");yield return null;}
        for(int p=0;p<5;p++){CheatMenu.Live.Show(true,p);yield return null;yield return null;yield return Shot("Menu"+p);}
        Ok(GameKeys.Blocked && Time.timeScale==0,"the game waits behind the menu");CheatMenu.Live.Show(false);yield return null;yield return null;
        Ok(!GameKeys.Blocked && Time.timeScale==1,"and goes on after it");
        CheatDeeds.Go(CheatDeeds.Guild);yield return Idle();Ok(CheatDeeds.Scene==CheatDeeds.Guild && CheatDeeds.Me,"to the guild");
        // Every dungeon, every boss.
        foreach(var place in CheatDeeds.Places)
        {
            Cheats.God=false;Cheats.Variant=place.id=="cathedral"?"gilded":"standard";
            CheatDeeds.Expedition(place.id,2,true);yield return Idle();
            var w=KistaWorld.Live;
            Ok(CheatDeeds.Below && w.plan.destination==place.id && w.plan.boss>=0 && CheatDeeds.Boss,place.name+": a dungeon with its boss, day "+(w?w.plan.day:0));
            if(!CheatDeeds.Below || w.plan.boss<0)continue;
            Ok((CheatDeeds.Me.transform.position-w.HallDoor(0,3.5f)).magnitude<6 && !w.InHall(CheatDeeds.Me.transform.position,0),"standing outside its hall");
            yield return Shot(place.id+"-door");
            var life=CheatDeeds.Mine<Health>();Cheats.God=true;int before=life.CurrentHealth;life.TakeDamage(5000);Ok(life.CurrentHealth==before && !life.IsDead,"cannot be hurt");
            var v=CheatDeeds.Boss.GetComponentInParent<BossVariant>();
            if(place.id=="cathedral")Ok(v && v.Variant!=null && v.Variant.id=="gilded","the form asked for ("+(v?v.Variant?.id:"none")+")");
            // In, and it wakes.
            CheatDeeds.Put(w.HallDoor(0,-5),w.Rooms[w.plan.boss].position);
            yield return Wait(1.5f);CheatDeeds.Put(w.HallDoor(0,-7),w.Rooms[w.plan.boss].position);   // the Colossus rises at the next footfall
            for(float until=Time.time+40;!w.HallSealed && Time.time<until;)yield return null;
            Ok(w.HallSealed,"it wakes when its hall is entered");yield return Wait(9);yield return Shot(place.id+"-boss");
            var b=CheatDeeds.Boss;for(float until=Time.time+40;b.Invulnerable && Time.time<until;)yield return null;   // still rising
            CheatDeeds.Say(CheatDeeds.BossTo(.75f));Ok(b.CurrentHealth<=b.maxHealth*.76f,$"brought to three quarters ({b.CurrentHealth}/{b.maxHealth})");
            // Down, through whatever it does between its phases.
            for(float until=Time.time+150;b && !b.IsDead && Time.time<until;){CheatDeeds.BossTo(0);yield return Wait(1);b=CheatDeeds.Boss;}
            Ok(!b || b.IsDead,"and felled");yield return Wait(8);
            if(place.id!="cathedral")continue;
            Ok(true,"the cathedral's rooms: "+string.Join(", ",Enumerable.Range(0,w.Rooms.Length).Select(CheatDeeds.RoomName)));
        }
        Cheats.Variant=null;
        // Nights, rooms, the tide, what happens, who can be brought.
        // Straight to the last day, a few layouts of it, as somebody would from the menu.
        for(int i=0;i<3;i++){CheatDeeds.Expedition("cathedral",3,false);yield return Idle();Ok(CheatDeeds.Below && KistaWorld.Live.plan.day==3,"straight to the third day of the cathedral ("+KistaWorld.Live.plan.seed+")");}
        CheatDeeds.Expedition("cathedral",2,false);yield return Idle();
        CheatDeeds.Say(CheatDeeds.NextNight());yield return Wait(2);
        Ok(CheatDeeds.Below && KistaWorld.Live.plan.day==3 && RunManager.Instance.currentDay==3,"the second day, then the third");
        int lost=0;for(int i=0;i<KistaWorld.Live.Rooms.Length;i++){if(i==KistaWorld.Live.plan.boss)continue;CheatDeeds.ToRoom(i);yield return Wait(.1f);var r=KistaWorld.Live.plan.rooms[i];if((CheatDeeds.Me.transform.position-KistaWorld.Live.Rooms[i].position).magnitude>Mathf.Max(r.length,r.width))lost++;}
        Ok(lost==0,$"every one of {KistaWorld.Live.Rooms.Length} rooms can be gone to ({lost} not)");
        CheatDeeds.ToRoom(Mathf.Max(0,KistaWorld.Live.plan.rooms.FindIndex(r=>r.module==ChoirBells.Room)));CheatDeeds.Tide(1);yield return Wait(4);
        Ok(CathedralTide.Live && CathedralTide.Live.Level==1,"the sea comes in");yield return Shot("Tide-in");CheatDeeds.Tide(0);yield return Wait(4);Ok(CathedralTide.Live.Level==0,"and goes out");yield return Shot("Tide-out");CheatDeeds.Tide(-1);
        CheatDeeds.ToRoom(1);yield return Wait(.5f);
        var absent=new List<string>();
        foreach(var k in CheatDeeds.Kinds){string said=CheatDeeds.Bring(k);if(!said.EndsWith("is here."))absent.Add(said);yield return Wait(.15f);CheatDeeds.Slay(60);yield return null;}
        Ok(absent.Count==0,$"{CheatDeeds.Kinds.Count} creatures can be brought: {string.Join(", ",CheatDeeds.Kinds.Select(k=>k.name))} (not: {string.Join(", ",absent)})");
        int living=MonsterBrain.Living.Count(m=>m && m.Life && !m.Life.IsDead && (m.transform.position-CheatDeeds.Me.transform.position).sqrMagnitude<400);
        Ok(living==0,"what is near falls ("+living+" left)");
        foreach(var e in EventTuning.Live.events)CheatDeeds.Say(CheatDeeds.Happen(e.kind));
        Ok(DungeonEvents.Live && DungeonEvents.Live.Active.Count+DungeonEvents.Live.History.Count>0,"something happens");
        CheatDeeds.Hour(22.5f);yield return Wait(1);Ok(DayClock.Night,"night falls when told");
        CheatDeeds.Say(CheatDeeds.ToLook());CheatDeeds.Say(CheatDeeds.Entrance());
        Cheats.Swift=Cheats.Endless=true;yield return null;yield return null;var legs=CheatDeeds.Mine<StarterAssets.FirstPersonController>();Ok(legs && legs.SpeedScale>2,"swift");
        CheatDeeds.Mine<CombatController>().SpendStamina(50);yield return null;yield return null;var c=CheatDeeds.Mine<CombatController>();Ok(c.Stamina>=c.MaxStamina-.5f,"endless stamina");
        Cheats.Swift=Cheats.Endless=false;yield return null;yield return null;Ok(legs.SpeedScale<2,"and no longer");
        CheatDeeds.Go(CheatDeeds.Camp);yield return Idle();Ok(CheatDeeds.Scene==CheatDeeds.Camp && CheatDeeds.Me && !CheatDeeds.Mine<Health>().IsDead && CheatDeeds.Mine<Inventory>().gold>=gold+1000,"back at the camp with everything");
        End(mine);
    }
    void End(string mine)
    {
        Cheats.God=false;Cheats.Variant=null;
        lines.Add($"CHEAT results {checks} checks, {fails} failures, {errors} errors heard");
        SaveVault.Flush();File.WriteAllLines(Path.Combine(folder,"Cheats.txt"),lines);
        Debug.Log($"CHEAT results {checks} checks, {fails} failures, {errors} errors heard");Done=true;
        if(!Application.isEditor)
        {
            // It leaves nothing behind for whoever plays next.
            SaveVault.Enabled=false;SaveVault.DeleteCompany(mine);PlayerPrefs.DeleteAll();PlayerPrefs.Save();
            Application.Quit(fails>0?1:0);
        }
    }
}
#endif
