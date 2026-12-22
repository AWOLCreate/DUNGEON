using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

// The stop menus, in play mode: every row opens the right screen, closing comes back, the hold on the menu and the
// cursor are always given back, locked rows say why, a double press buys once, guests are told, Escape never sticks.
//   -executeMethod HubMenuCheck.Guild | HubMenuCheck.Camp   prints "HUBMENU results N checks, M failures"
//   -shotFolder <folder> also paints each menu to a picture.
[InitializeOnLoad]
public static class HubMenuCheck
{
    const string Key="Dungeon.HubMenuCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static HubMenuCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("HUBMENU FAIL "+what);}else Debug.Log("HUBMENU ok "+what);}
    public static void Guild()=>Begin("GuildScene");
    public static void Camp()=>Begin("CampScene");
    static void Begin(string scene)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-shotFolder");
        SessionState.SetString(Key+".Folder",at>=0?args[at+1]:"");
        EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
        SessionState.SetString(Key,scene);
        EditorApplication.EnterPlaymode();
    }
    static readonly Dictionary<string,string> was=new();
    static void Keys_(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){was[name]=get();set("Dungeon.HubTest."+name);}else if(was.TryGetValue(name,out var v))set(v);}
        K("Camp",()=>CampWorks.StorageKey,v=>{CampWorks.StorageKey=v;CampWorks.Reload();});
        K("Skills",()=>CharacterSkills.StorageKey,v=>CharacterSkills.StorageKey=v);
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>{ExpeditionJournal.StorageKey=v;ExpeditionJournal.ResetJournal();});
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        string scene=SessionState.GetString(Key,"");
        if(job==null){Keys_(true);CampWorks.ResetCamp();CampWorks.Reload();CharacterSkills.ResetCharacter();}
        try{job??=scene=="GuildScene"?GuildJob():CampJob();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        CampWorks.ResetCamp();CharacterSkills.ResetCharacter();Keys_(false);
        SessionState.SetString(Key,"");
        EditorApplication.update-=Tick;
        Debug.Log($"HUBMENU results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }

    // ---- common -----------------------------------------------------------------------------------------------------------
    static PlayerAttack me;static CombatController fight;static Inventory bag;static HubMenu menu;static Keyboard keys;
    static CursorLockMode lockWas;static bool shownWas;
    static bool Free=>!fight.MenuOpen && !menu.Visiting && Cursor.lockState==lockWas && Cursor.visible==shownWas;
    static IEnumerable<object> Ready()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>(),90f))yield return null;
        foreach(var _ in TrialWait.Seconds(2f))yield return null;
        me=DungeonParty.Local<PlayerAttack>();fight=me.GetComponent<CombatController>();bag=me.GetComponent<Inventory>();menu=HubMenu.For(me);
        keys=InputSystem.AddDevice<Keyboard>("Trial keyboard");
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        lockWas=Cursor.lockState;shownWas=Cursor.visible;
    }
    static IEnumerable<object> Outfit()
    {
        StartingArmory.Enabled=false;
        CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out _);
        foreach(var _ in TrialWait.Until(()=>fight.CanInteract,8f))yield return null;
    }
    static IEnumerable<object> Press(UnityEngine.InputSystem.Key k)
    {
        InputSystem.QueueStateEvent(keys,new KeyboardState(k));yield return null;yield return null;
        InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;yield return null;
    }
    // The stop that stands in the scene, or one put before the player.
    static HubStop Stop(StopKind k)
    {
        var s=HubStop.Of(k);
        if(!s)s=HubStop.Put(k,null,me.transform.position+me.transform.forward*2+Vector3.up,new Vector3(.8f,1.6f,.4f));
        return s;
    }
    static void Near(HubStop s)
    {
        var c=s.GetComponent<Collider>().bounds.center;c.y=me.transform.position.y;
        if(Vector3.Distance(c,me.transform.position)<2.6f)return;
        var room=(SessionState.GetString(Key,"")=="GuildScene"?new Vector3(-.5f,0,4.1f):new Vector3(-.4f,0,-.8f));
        var at=Vector3.MoveTowards(c,room,2.1f);at.y=me.transform.position.y+.05f;
        var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.SetPositionAndRotation(at,Quaternion.LookRotation(Vector3.ProjectOnPlane(c-at,Vector3.up)));cc.enabled=true;
        Physics.SyncTransforms();
    }
    static void Picture(string name)
    {
        string folder=SessionState.GetString(Key+".Folder","");
        if(folder=="")return;
        Directory.CreateDirectory(folder);
        var cam=me.playerCamera?me.playerCamera:Camera.main;
        var rt=new RenderTexture(1920,1080,24);var before=cam.targetTexture;
        cam.targetTexture=rt;cam.Render();cam.targetTexture=before;
        UiGuild.FreezeClock(Time.unscaledTime+5);
        UiGuild.Begin(rt);menu.Paint(1920,1080);UiGuild.End();UiGuild.Alpha=1;
        UiGuild.ThawClock();
        RenderTexture.active=rt;var t=new Texture2D(1920,1080,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1080),0,0);t.Apply();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),t.EncodeToPNG());
        RenderTexture.active=null;Object.Destroy(rt);Object.Destroy(t);
    }
    // Open the stop, choose the row, see the screen, close it, be back, leave with Escape.
    static IEnumerable<object> Round(StopKind kind,string id,Func<bool> screen,Action close,string what)
    {
        var s=Stop(kind);Near(s);yield return null;
        bool opened=menu.Open(s);
        Ok(opened && menu.IsOpen && fight.MenuOpen && Cursor.visible,$"{s.Title}: the menu opens and frees the cursor");
        yield return null;
        bool chose=menu.Choose(id);
        Ok(chose && screen() && fight.MenuOpen && !menu.IsOpen && menu.InScreen,$"{s.Title}, {id}: {what} ({menu.Notice})");
        yield return null;yield return null;
        close();
        for(int i=0;i<4;i++)yield return null;
        Ok(menu.IsOpen && fight.MenuOpen && !screen(),$"{s.Title}, {id}: closing it comes back to the menu");
        foreach(var _ in Press(UnityEngine.InputSystem.Key.Escape))yield return null;
        Ok(Free && !(SettingsMenu.Live && SettingsMenu.Live.Open),$"{s.Title}, {id}: Escape leaves, the controls and the cursor are back (menu {fight.MenuOpen}, cursor {Cursor.lockState} {Cursor.visible})");
        menu.Leave();
    }
    static string Why(StopKind k,string id)=>Stop(k).Options.First(o=>o.id==id).locked();
    // A guest's machine has a server. Only the rows are read while it seems so.
    static void AsGuest(Action look)
    {
        var live=typeof(DungeonParty).GetField("live",BindingFlags.NonPublic|BindingFlags.Static)?.GetValue(null);
        var f=typeof(DungeonParty).GetField("server",BindingFlags.NonPublic|BindingFlags.Instance);
        if(live==null || f==null){Ok(false,"the party could not be read");return;}
        var old=f.GetValue(live);
        try{f.SetValue(live,System.Runtime.Serialization.FormatterServices.GetUninitializedObject(f.FieldType));Ok(DungeonParty.Guest,"standing in as a guest");look();}
        finally{f.SetValue(live,old);}
    }
    static IEnumerable<object> Interruptions(StopKind kind,string id)
    {
        var s=Stop(kind);Near(s);yield return null;
        menu.Open(s);yield return null;
        me.GetComponent<Health>().TakeDamage(1);yield return null;
        Ok(Free,"being hurt closes the menu");
        foreach(var _ in TrialWait.Until(()=>fight.CanInteract,4f))yield return null;
        menu.Open(s);yield return null;menu.Choose(id);yield return null;
        bool there=menu.InScreen;
        me.GetComponent<Health>().TakeDamage(1);yield return null;yield return null;
        Ok(there && Free,"being hurt closes the screen it opened too, and it does not come back");
        foreach(var _ in TrialWait.Until(()=>fight.CanInteract,4f))yield return null;
        var at=me.transform.position;var cc=me.GetComponent<CharacterController>();
        menu.Open(s);yield return null;
        cc.enabled=false;me.transform.position=at+Vector3.up*9;cc.enabled=true;yield return null;yield return null;
        Ok(Free,"moving away closes the menu");
        cc.enabled=false;me.transform.position=at;cc.enabled=true;yield return null;
        menu.Open(s);yield return null;menu.Choose(id);yield return null;
        s.gameObject.SetActive(false);yield return null;yield return null;
        Ok(Free,"the stop going away closes everything");
        s.gameObject.SetActive(true);yield return null;
        for(int i=0;i<12;i++){menu.Open(s);menu.Choose(id);menu.Leave();}
        yield return null;
        Ok(Free,"twelve quick visits leave nothing held");
        // The attack ray finds the stop, as it finds the old stations.
        var attack=typeof(PlayerAttack).GetMethod("Attack",BindingFlags.NonPublic|BindingFlags.Instance);
        var c=s.GetComponent<Collider>().bounds.center;
        // The middle of the counter is the turn-in desk itself; beside it is the stop.
        if(s.kind==StopKind.Counter && GuildHall.Small)c=new Vector3(-2.4f,.8f,6.95f);
        me.playerCamera.transform.rotation=Quaternion.LookRotation(c-me.playerCamera.transform.position);
        Physics.SyncTransforms();
        foreach(var _ in TrialWait.Until(()=>fight.CanInteract,4f))yield return null;
        me.playerCamera.transform.rotation=Quaternion.LookRotation(c-me.playerCamera.transform.position);
        bool hit=me.TryGetCenterHit(out var h);
        Ok(hit && h.collider.GetComponentInParent<HubStop>()==s,$"looking at the stop finds it ({(hit?h.collider.name:"nothing")})");
        attack.Invoke(me,null);
        Ok(menu.IsOpen && menu.Stop==s,"a click on it opens its menu");
        Ok(s.GetPromptText().StartsWith("Click  "+s.Title) && s.GetPromptText().Split('\n').Length==2,$"and it says what it is: {s.GetPromptText().Replace("\n"," / ")}");
        menu.Leave();yield return null;
    }

    // ---- the guild --------------------------------------------------------------------------------------------------------
    static IEnumerator<object> GuildJob()
    {
        foreach(var _ in Ready())yield return null;
        foreach(var _ in Outfit())yield return null;
        T P<T>() where T:Component=>me.GetComponent<T>();
        var esc=UnityEngine.InputSystem.Key.Escape;
        foreach(var _ in Round(StopKind.Counter,"contracts",()=>P<ContractPanel>() && P<ContractPanel>().IsOpen,()=>P<ContractPanel>().Close(),"the contracts open"))yield return null;
        foreach(var _ in Round(StopKind.Counter,"fit",()=>ExpeditionJournal.Open && ExpeditionJournal.Page==4,ExpeditionJournal.Shut,"the journal opens at the caravan"))yield return null;
        foreach(var _ in Round(StopKind.Smith,"gear",()=>P<GearShopPanel>() && P<GearShopPanel>().IsOpen,()=>P<GearShopPanel>().Close(),"the gear shop opens"))yield return null;
        foreach(var _ in Round(StopKind.Smith,"forge",()=>P<ForgePanel>() && P<ForgePanel>().IsOpen,()=>P<ForgePanel>().Close(),"the forge opens"))yield return null;
        foreach(var _ in Round(StopKind.Smith,"craft",()=>P<WorkbenchPanel>() && P<WorkbenchPanel>().IsOpen,()=>P<WorkbenchPanel>().Close(),"the workbench opens"))yield return null;
        foreach(var _ in Round(StopKind.Mystic,"learn",()=>P<SkillsPanel>().IsOpen && P<SkillsPanel>().AtMerchant,()=>P<SkillsPanel>().Close(),"skills open, with trading"))yield return null;
        foreach(var _ in Round(StopKind.Mystic,"look",()=>AppearanceMirror.Live.IsOpen,()=>AppearanceMirror.Live.Cancel(),"the mirror opens"))yield return null;
        // Escape inside a screen that reads the same keyboard: back to the menu, not out of it.
        {
            var s=Stop(StopKind.Counter);Near(s);yield return null;menu.Open(s);menu.Choose("fit");yield return null;yield return null;
            foreach(var _ in Press(esc))yield return null;
            Ok(menu.IsOpen && !ExpeditionJournal.Open,"Escape in a screen comes back to the stop's menu");
            foreach(var _ in Press(esc))yield return null;
            Ok(Free,"and Escape there leaves");
            menu.Leave();
        }
        // Keys walk the rows.
        {
            var s=Stop(StopKind.Smith);Near(s);menu.Open(s);yield return null;
            int from=menu.Focus;
            foreach(var _ in Press(UnityEngine.InputSystem.Key.DownArrow))yield return null;
            Ok(menu.Focus==(from+1)%menu.Rows.Count,$"the down key moves the choice ({from} to {menu.Focus})");
            foreach(var _ in Press(UnityEngine.InputSystem.Key.Digit1))yield return null;
            Ok(P<GearShopPanel>().IsOpen,"the 1 key takes the first row");
            menu.Leave();yield return null;
            Ok(Free,"leaving from inside a screen frees everything");
        }
        // Locked rows.
        bag.gold=0;
        Ok(Why(StopKind.Counter,"turnin").Contains("floor"),"with an empty floor the turn-in says where to put loot: "+Why(StopKind.Counter,"turnin"));
        Ok(Why(StopKind.Smith,"repair")!="","with nothing worn the smith says so: "+Why(StopKind.Smith,"repair"));
        Ok(new[]{"broker","quartermaster","provisioner"}.All(d=>Why(StopKind.Counter,d).Contains("needs")) && Why(StopKind.Mystic,"surgeon").Contains("needs"),"with no gold the desks name their price: "+Why(StopKind.Counter,"broker"));
        Ok(!Stop(StopKind.Smith).Options.First(o=>o.id=="appraise").shown(),"no appraiser while nothing is unknown");
        {
            var s=Stop(StopKind.Counter);Near(s);menu.Open(s);yield return null;
            Ok(!menu.Choose("broker") && menu.IsOpen && menu.Notice.Contains("needs"),"choosing a locked row keeps the menu open and says why");
            menu.Leave();yield return null;
        }
        // A double press buys once.
        bag.gold=5000;
        foreach(var (kind,desk) in new[]{(StopKind.Counter,"broker"),(StopKind.Counter,"quartermaster"),(StopKind.Counter,"provisioner"),(StopKind.Mystic,"surgeon")})
        {
            var s=Stop(kind);Near(s);yield return null;menu.Open(s);yield return null;
            var type=RunManager.Instance.GetGuildStationOfferType(desk);int cost=RunManager.Instance.GetGuildUpgradeCost(type),gold=bag.gold,level=RunManager.Instance.GetGuildUpgradeLevel(type);
            bool a=menu.Choose(desk),b=menu.Choose(desk);
            foreach(var _ in TrialWait.Seconds(.4f,false))yield return null;
            bool c=menu.Choose(desk);
            Ok(a && !b && !c && gold-bag.gold==cost && RunManager.Instance.GetGuildUpgradeLevel(type)==level+1 && menu.IsOpen,$"{desk}: three presses, bought once for {gold-bag.gold} ({menu.Notice})");
            menu.Leave();yield return null;
        }
        // Repair.
        {
            var worn=bag.items.FirstOrDefault(i=>i.definition && i.definition.durability>0);
            Ok(worn!=null,"something in the kit can wear");
            if(worn!=null)
            {
                worn.wear=worn.definition.durability*.5f;int due=bag.RepairCost(),gold=bag.gold;
                var s=Stop(StopKind.Smith);Near(s);yield return null;menu.Open(s);yield return null;
                Picture("Smith");
                bool a=menu.Choose("repair");menu.Choose("repair");
                Ok(a && due>0 && gold-bag.gold==due && bag.RepairCost()==0,$"the smith mends once for {gold-bag.gold} (asked {due})");
                menu.Leave();yield return null;
            }
        }
        // Something unknown brings the appraiser.
        {
            var i=bag.items.First();bool keep=i.unknown;i.unknown=true;
            foreach(var _ in Round(StopKind.Smith,"appraise",()=>ThiefPanel.Live.Open,()=>ThiefPanel.Live.Close(),"the appraiser's page opens"))yield return null;
            i.unknown=keep;
        }
        // Loot on the floor is turned in once.
        {
            var zone=Object.FindAnyObjectByType<SellZone>();
            var def=Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.worldPrefab && d.value>0 && d.worldPrefab.GetComponent<LootItem>());
            var o=Object.Instantiate(def.worldPrefab,zone.transform.position+Vector3.up*.5f,Quaternion.identity);
            var loot=o.GetComponent<LootItem>();
            foreach(var _ in TrialWait.Until(()=>zone.HasLoot(),3f))yield return null;
            Ok(zone.HasLoot(),$"a {def.displayName} lies in the turn-in zone");
            int value=zone.GetLootValue(),pay=RunManager.Instance.GetGuildPayoutEstimate(value),gold=bag.gold,owed=RunManager.Instance.CurrentQuotaValue;
            var s=Stop(StopKind.Counter);Near(s);yield return null;menu.Open(s);yield return null;
            Picture("Counter");
            bool a=menu.Choose("turnin"),b=menu.Choose("turnin");
            foreach(var _ in TrialWait.Seconds(.4f,false))yield return null;
            bool c=menu.Choose("turnin");
            Ok(a && !b && !c && bag.gold-gold==pay && RunManager.Instance.CurrentQuotaValue-owed==value,$"three presses turn in {value} once: paid {bag.gold-gold} (promised {pay}), quota up {RunManager.Instance.CurrentQuotaValue-owed}");
            menu.Leave();yield return null;
            s=Stop(StopKind.Mystic);Near(s);yield return null;menu.Open(s);yield return null;Picture("Mystic");menu.Leave();
        }
        AsGuest(()=>
        {
            Ok(Why(StopKind.Counter,"contracts")==HubOptions.HostOnly && Why(StopKind.Smith,"forge")==HubOptions.HostOnly && Why(StopKind.Smith,"craft")==HubOptions.HostOnly,"a guest is told the host works contracts, forge and craft");
            Ok(Why(StopKind.Smith,"gear")=="" ,"a guest may still buy gear");
        });
        foreach(var _ in Interruptions(StopKind.Counter,"fit"))yield return null;
    }

    // ---- the camp ---------------------------------------------------------------------------------------------------------
    static IEnumerator<object> CampJob()
    {
        foreach(var _ in Ready())yield return null;
        var skills=me.GetComponent<SkillsPanel>();var pack=me.GetComponent<InventoryPanel>();
        bool Shown(StopKind k,string id)=>Stop(k).Options.First(o=>o.id==id).shown();
        Ok(Shown(StopKind.Fire,"kit") && !Shown(StopKind.Fire,"skills") && Why(StopKind.Fire,"attributes")!="","a new character sees the starting kit first: "+Why(StopKind.Fire,"attributes"));
        {var s=Stop(StopKind.Fire);Near(s);yield return null;menu.Open(s);yield return null;Picture("FireNew");menu.Leave();yield return null;}
        foreach(var _ in Round(StopKind.Fire,"kit",()=>skills.IsOpen && CharacterSkills.Preset==StartingPreset.None,skills.Close,"the kits open"))yield return null;
        foreach(var _ in Outfit())yield return null;
        Ok(!Shown(StopKind.Fire,"kit") && Shown(StopKind.Fire,"skills"),"once chosen the kit row is gone and skills take its place");
        foreach(var _ in Round(StopKind.Fire,"skills",()=>skills.IsOpen && !skills.AtMerchant,skills.Close,"skills open, without trading"))yield return null;
        foreach(var _ in Round(StopKind.Fire,"attributes",()=>skills.IsOpen,skills.Close,"attributes open"))yield return null;
        foreach(var _ in Round(StopKind.Fire,"look",()=>AppearanceMirror.Live.IsOpen,()=>AppearanceMirror.Live.Cancel(),"the mirror opens"))yield return null;
        foreach(var _ in Round(StopKind.Table,"dungeon",()=>ExpeditionTable.Reading,pack.Close,"the map opens"))yield return null;
        foreach(var _ in Round(StopKind.Table,"build",()=>ExpeditionJournal.Open && ExpeditionJournal.Page==5 && ExpeditionJournal.CampPage==ExpeditionJournal.Build,ExpeditionJournal.Shut,"the journal opens at Build"))yield return null;
        foreach(var _ in Round(StopKind.Table,"charts",()=>ExpeditionJournal.Open && ExpeditionJournal.CampPage==ExpeditionJournal.Maps,ExpeditionJournal.Shut,"the journal opens at Maps"))yield return null;
        foreach(var _ in Round(StopKind.Caravan,"pack",()=>pack.IsOpen && !ExpeditionTable.Reading,pack.Close,"the pack opens"))yield return null;
        // Locked rows: day 1, no warehouse, no workshop; alone nobody readies up.
        var run=RunManager.Instance;int day=run.currentDay;
        run.currentDay=1;
        Ok(Why(StopKind.Table,"guild").Contains("day 1"),"on day 1 the guild says why it is closed: "+Why(StopKind.Table,"guild"));
        {var s=Stop(StopKind.Table);Near(s);yield return null;menu.Open(s);yield return null;Picture("Table");Ok(!menu.Choose("guild") && menu.IsOpen,"and choosing it goes nowhere");menu.Leave();yield return null;}
        run.currentDay=2;Ok(Why(StopKind.Table,"guild")=="","from day 2 it is open");run.currentDay=day;
        Ok(!Shown(StopKind.Table,"ready"),"alone there is no one to ready up for");
        Ok(Why(StopKind.Caravan,"storage")!="" && Why(StopKind.Caravan,"dyes")!="","storage and dyes say what unlocks them: "+Why(StopKind.Caravan,"storage")+" / "+Why(StopKind.Caravan,"dyes"));
        PlayerPrefs.SetInt(CampWorks.StorageKey+".Level.warehouse",1);PlayerPrefs.SetInt(CampWorks.StorageKey+".Level.workshop",1);
        foreach(var _ in Round(StopKind.Caravan,"storage",()=>ExpeditionJournal.Open && ExpeditionJournal.CampPage==ExpeditionJournal.Warehouse,ExpeditionJournal.Shut,"the journal opens at the warehouse"))yield return null;
        foreach(var _ in Round(StopKind.Caravan,"dyes",()=>ExpeditionJournal.Open && ExpeditionJournal.CampPage==ExpeditionJournal.Workshop,ExpeditionJournal.Shut,"the journal opens at the workshop"))yield return null;
        {var s=Stop(StopKind.Caravan);Near(s);yield return null;menu.Open(s);yield return null;Picture("Caravan");menu.Leave();yield return null;
         s=Stop(StopKind.Fire);Near(s);yield return null;menu.Open(s);yield return null;Picture("Fire");menu.Leave();yield return null;}
        AsGuest(()=>Ok(Why(StopKind.Table,"guild").Contains("host"),"a guest is told the host decides the journey"));
        foreach(var _ in Interruptions(StopKind.Fire,"skills"))yield return null;
        // Going to the guild lets go of everything.
        run.currentDay=2;
        var t=Stop(StopKind.Table);Near(t);yield return null;menu.Open(t);yield return null;menu.Choose("guild");
        foreach(var _ in TrialWait.RealUntil(()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="GuildScene" && DungeonParty.Local<PlayerAttack>(),30f))yield return null;
        foreach(var _ in TrialWait.Seconds(1f))yield return null;
        var now=DungeonParty.Local<CombatController>();
        Ok(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="GuildScene" && now && !now.MenuOpen,"going to the guild from the table arrives with no menu held");
    }
}
