using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// EcologyCheck, section 37.13 in play: an expedition left in the middle is taken up again. Two runs of the editor, so
// the game really closes between them:
//   -executeMethod EcologyCheck.Quit     plays into the second day of a dungeon, then closes the game by its own closing
//                                        path (SaveVault.Quit) at night, and exits Unity
//   -executeMethod EcologyCheck.Resume   starts at the title screen, loads the save as the game does at start-up
//                                        (SaveVault.Load) and presses Continue (TitleScreen.Continue)
// The save folder and what the first run saw are kept in a scratch folder (-ecoResume <folder>).
public static partial class EcologyCheck
{
    const string Title="Assets/Scenes/TitleScene.unity";
    public static void Quit()
    {
        string folder=ResumeFolder;
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        Directory.CreateDirectory(folder);
        Begin("quit",Dungeon);
    }
    public static void Resume()
    {
        Begin("resume",Title);
        // Any seed but the saved one: the dungeon must come from the save, not from the trial.
        SessionState.SetInt("Kista.Seed",int.Parse(Arg("-ecoSeed","11"))+500);
    }
    static string ResumeFolder=>Arg("-ecoResume",Path.Combine(Path.GetTempPath(),"DungeonEcologyResume"));
    [Serializable] sealed class Seen
    {
        public int seed,day,runDay,living,dead,initial,loot,props,sitesDown,dens,sent;
        public string expedition="",rooms="",night="",taken="",site="",destination="";
        public float hour;public Vector3 at,takenAt,brokenAt;
        public int killedPlayer,woundedHealth,woundedPlayer,untouchedOther;
        public bool chest;public string chestId="";
        // Pass 5: what lay about when the game was closed (put down, carved and left, set out by a chest and left).
        public List<string> lyName=new(),lyKind=new();public List<Vector3> lyAt=new();public List<int> lyQty=new();public List<float> lyWear=new();public List<bool> lyLoose=new();
        public int lootAll,bookLying;public string chest2="";
        // Save overhaul: the player's own condition, and the night written at once.
        public float stamina=-1,mana=-1,fortified;
    }
    static void MenuShut()
    {
        var cc=p?p.GetComponent<CombatController>():null;
        if(cc && cc.MenuOpen)typeof(CombatController).GetProperty("MenuOpen").GetSetMethod(true).Invoke(cc,new object[]{false});
    }
    static IEnumerator<object> QuitRun()
    {
        string folder=ResumeFolder;
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        ExpeditionSave.Clear();CreatureSave.Clear();
        SaveVault.FolderOverride=Path.Combine(folder,"Saves");SaveVault.Enabled=true;
        var world=KistaWorld.Live;var plan=world.plan;
        KinTuning.Live.enabled=false;PopulationLedger.Force=SimTier.Full;
        int room=Arena(world,out var mid,out var f,out var r,out float reach);
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))if(Flat(den.transform.position,mid)<48)den.enabled=false;
        yield return null;
        Vector3 P(int i)=>mid+r*(i-1)*2.6f-f*1.5f;
        // ---- Day one: a kill, a wound, a death nobody caused; a thing picked up, a prop broken, a den site destroyed.
        Put(mid+f*6,Yaw(-f));
        var a=Place(world,"Scavenger",P(0));a.name="Resume killed";
        var b=Place(world,"Hound",P(1));b.name="Resume wounded";
        var c0=Place(world,"Scavenger",P(2));c0.name="Resume untouched";
        yield return null;yield return null;
        b.Life.ConfigureState(200,200,false);
        a.Life.ReceiveHit(Blow(p.transform,a,9999));
        b.Life.ReceiveHit(Blow(p.transform,b,30));
        using(KillCredit.Environment())c0.Life.TakeDamage(99999);
        b.enabled=false; // it stays where it is for the comparison: a trial condition, not a rule
        foreach(var _ in Wait(4))yield return null;
        var seen=new Seen();var lying=new List<LootItem>();var lyKind=new List<string>();LootItemData carried=null;
        var item=world.GetComponentsInChildren<LootItem>().Where(x=>!x.Claimed && !x.Loose).OrderBy(x=>Flat(x.transform.position,mid)).FirstOrDefault();
        // Into the pack (it is put down again elsewhere further on, a little worn).
        if(item){seen.taken=item.itemName;seen.takenAt=item.transform.position;carried=item.GetData();carried.wear=3.5f;item.Pickup();}
        var prop=Breakable.All.Where(x=>x && !x.IsBroken).OrderBy(x=>Flat(x.transform.position,mid)).FirstOrDefault();
        if(prop){seen.brokenAt=prop.transform.position;prop.Break(prop.transform.position,Vector3.up);}
        var chest=world.GetComponentsInChildren<TreasureChest>().FirstOrDefault(x=>!x.Opened && x.needs=="");
        if(chest)
        {
            Put(chest.transform.position+chest.transform.forward*1.6f,Yaw(-chest.transform.forward));
            yield return null;
            typeof(TreasureChest).GetMethod("Act",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(chest,new object[]{p});
            yield return null;
            // What it set out is left lying where it is.
            foreach(var spilled in chest.Spilled)if(spilled){lying.Add(spilled);lyKind.Add("set out by a chest");}
            seen.chest2=chest.id;
            seen.chest=chest.Opened;seen.chestId=chest.id;
        }
        // ---- Pass 5: things left lying. A second chest opened and its contents left; a body carved and its spoils left;
        // a thing from the pack put down.
        var d=Place(world,"Scavenger",mid+f*2.5f);d.name="Resume carved";
        yield return null;yield return null;
        d.Life.ReceiveHit(Blow(p.transform,d,9999));
        foreach(var _ in Wait(4))yield return null;
        MenuShut();
        var before=new HashSet<LootItem>(Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None));
        foreach(var _ in Carve(d,mid.y))yield return null;
        foreach(var spoil in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(!before.Contains(spoil) && !spoil.Claimed){lying.Add(spoil);lyKind.Add("carved and left");}
        string carveLine=$"carve began {carveBegan}, {carveGot} spoil(s) ({carveNote})";
        var bag=p.GetComponent<Inventory>();string dropLine="nothing to put down";
        if(carried!=null && bag.AddItem(carried))
        {
            before=new HashSet<LootItem>(Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None));
            var spot=mid+f*4.5f-r*2;if(Flat(spot,seen.takenAt)<2.5f)spot+=r*5;
            Put(spot,Yaw(-f));yield return null;
            int at=bag.items.FindIndex(x=>x!=null && x.itemName==carried.itemName && Mathf.Abs(x.wear-3.5f)<.001f);
            bool put=bag.Drop(at,carried.quantity,p.transform.position+p.transform.forward*1.2f+Vector3.up*.6f);
            foreach(var _ in Wait(1.5f))yield return null;
            foreach(var down in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(!before.Contains(down) && !down.Claimed){lying.Add(down);lyKind.Add("put down by the player");}
            dropLine=$"'{carried.itemName}' x{carried.quantity} (wear {carried.wear}) put down: {put} (pack slot {at}; {bag.items.Count} in the pack)";
        }
        var site=DenSite.All.Where(s=>s && s.den && !s.Destroyed).OrderBy(s=>s.id).FirstOrDefault();
        if(site){seen.site=site.id;site.Life.TakeDamage(99999);}
        foreach(var _ in Wait(1))yield return null;
        // ---- The night at the caravan, by the game's own rule: the ruins grow a day.
        var rm=RunManager.Instance;int dayWas=rm.currentDay,planDayWas=plan.day;
        bool slept=rm.StayOvernightAtCaravan();
        foreach(var _ in Wait(2))yield return null;
        plan=world.plan;
        Ok(slept && rm.currentDay==dayWas+1 && plan.day==planDayWas+1,$"a night is spent at the caravan: day {dayWas} -> {rm.currentDay}, the ruins have grown to day {plan.day} ({plan.rooms.Count} rooms)");
        Ok(SaveVault.Committed($"night:{plan.expedition}:{rm.currentDay}") || SaveVault.Committed($"night:{plan.expedition}:{dayWas}"),$"the night is committed and written the moment it is spent ({SaveVault.LastResult})");
        // ---- Day two, at night, inside: the game is closed.
        DayClock.SetHour(23.25f);
        Put(mid+f*4+r*1.5f,Yaw(-f));
        foreach(var _ in Wait(1))yield return null;
        PopulationLedger.Census(true);
        var ra=KillCredit.Of(a.Life);var rb=KillCredit.Of(b.Life);var rc=KillCredit.Of(c0.Life);
        seen.seed=plan.seed;seen.day=plan.day;seen.runDay=rm.currentDay;seen.expedition=plan.expedition;seen.destination=plan.destination;seen.rooms=ExpeditionSave.Fingerprint(plan);
        seen.night=PopulationLedger.NightId(world);seen.hour=DayClock.Hour;seen.at=p.transform.position;
        seen.living=PopulationLedger.Living;seen.dead=PopulationLedger.Dead;seen.initial=PopulationLedger.Initial;
        seen.loot=-1;
        seen.props=Breakable.All.Count(x=>x && !x.IsBroken);
        seen.sent=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Sum(x=>x.Sent);
        seen.sitesDown=DenSite.All.Count(s=>s && s.Destroyed);seen.dens=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Length;
        seen.killedPlayer=ra?ra.playerDamage:0;seen.woundedHealth=b.Life.CurrentHealth;seen.woundedPlayer=rb?rb.playerDamage:0;seen.untouchedOther=rc?rc.otherDamage:0;
        Ok(a.Life.IsDead && ra && ra.Eligible && !b.Life.IsDead && seen.woundedPlayer==30 && c0.Life.IsDead && rc && !rc.Eligible && DayClock.Night && seen.day==2,
            $"before closing, day {seen.day} at {DayClock.Reading(seen.hour)} (night: {DayClock.Night}): a body the player killed ({seen.killedPlayer} of his damage), a Hound he wounded ({seen.woundedPlayer} damage, {seen.woundedHealth} health), a body nobody touched; '{seen.taken}' picked up, a prop broken ({seen.props} left standing), chest {(seen.chest?seen.chestId+" opened and emptied":"none to open")}, site {seen.site} destroyed; books {seen.living} living, {seen.dead} dead of {seen.initial}; night {seen.night} applied: {PopulationLedger.Applied(seen.night)}");
        for(int i=0;i<lying.Count;i++)
        {
            var it=lying[i];if(!it || it.Claimed)continue;
            seen.lyName.Add(it.itemName);seen.lyKind.Add(lyKind[i]);seen.lyAt.Add(it.transform.position);seen.lyQty.Add(it.quantity);seen.lyWear.Add(it.wear);seen.lyLoose.Add(it.Loose);
        }
        seen.lootAll=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Count(x=>x && !x.Claimed && x.gameObject.activeInHierarchy);
        Ok(seen.lyKind.Contains("set out by a chest") && seen.lyKind.Contains("carved and left") && seen.lyKind.Contains("put down by the player") && seen.lyLoose.Count(x=>x)==1,
            $"before closing, {seen.lyName.Count} thing(s) lie about that the dungeon did not lay out: {string.Join(", ",seen.lyName.Select((n,i)=>$"{n} x{seen.lyQty[i]} ({seen.lyKind[i]})"))}; {carveLine}; {dropLine}; {seen.lootAll} things lying in all");
        // Save overhaul: spent stamina and mana, and a status with time left on it.
        var me=p.GetComponent<CombatController>();
        if(me)
        {
            typeof(CombatController).GetProperty("Stamina").GetSetMethod(true).Invoke(me,new object[]{me.MaxStamina*.4f});
            typeof(CombatController).GetProperty("Mana").GetSetMethod(true).Invoke(me,new object[]{me.MaxMana*.3f});
            var bearer=StatusBearer.Of(me);bearer.Give(StatusKind.Fortified,6);
            seen.stamina=me.Stamina;seen.mana=me.Mana;seen.fortified=bearer.Left(StatusKind.Fortified);
        }
        Ok(me && seen.fortified>5,$"before closing: stamina {seen.stamina:0}, mana {seen.mana:0}, fortified for {seen.fortified:0.0} s");
        // The game's own closing path.
        int saves=SaveVault.Saves;
        SaveVault.Quit();
        PlayerPrefs.Save();
        var file=File.Exists(SaveVault.MainPath)?JsonUtility.FromJson<SaveVault.SaveFile>(File.ReadAllText(SaveVault.MainPath)):null;
        var ex=file?.prefs.FirstOrDefault(x=>x.key==ExpeditionSave.StorageKey);var cr=file?.prefs.FirstOrDefault(x=>x.key==CreatureSave.StorageKey);
        Ok(SaveVault.Saves==saves+1 && file!=null && file.scene=="DungeonScene" && ex!=null && ex.value.Contains(seen.expedition) && cr!=null && cr.value.Contains(seen.expedition),
            $"closing the game writes the save ({SaveVault.LastResult}; {(file!=null?new FileInfo(SaveVault.MainPath).Length:0)} bytes, scene {file?.scene}) with the expedition in progress ({ex?.value.Length} characters) and its creatures ({cr?.value.Length} characters)");
        var written=ExpeditionSave.Read();
        if(written!=null){seen.loot=written.loot.Count;seen.bookLying=written.lying.Count;}
        Ok(written!=null && written.lying.Count>=seen.lyName.Count && written.chests.Contains(seen.chest2),$"the record keeps {written?.lying.Count} lying thing(s) with what they are, {written?.loot.Count} of the dungeon's own, {written?.chests.Count} opened chest(s), {written?.fixtures.Count} fixture state(s)");
        File.WriteAllText(Path.Combine(folder,"seen.json"),JsonUtility.ToJson(seen,true));
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;
    }
    static IEnumerator<object> ResumeRun()
    {
        string folder=ResumeFolder;
        string seenPath=Path.Combine(folder,"seen.json");
        if(!File.Exists(seenPath)){Ok(false,"EcologyCheck.Quit must be run first (no "+seenPath+")");yield break;}
        var seen=JsonUtility.FromJson<Seen>(File.ReadAllText(seenPath));
        Time.captureFramerate=30;
        for(int i=0;i<300 && SceneManager.GetActiveScene().name!=TitleScreen.SceneName;i++)yield return null;
        // A new process: nothing of the last run is in memory. The stores are wiped as well, so the file alone must do.
        ExpeditionSave.Clear();CreatureSave.Clear();
        SaveVault.FolderOverride=Path.Combine(folder,"Saves");SaveVault.Enabled=true;
        bool hadKista=KistaWorld.Live;
        bool loaded=SaveVault.Load();
        var rm=RunManager.Instance;
        Ok(loaded && !hadKista && SceneManager.GetActiveScene().name==TitleScreen.SceneName && TitleScreen.HasSave && rm.currentDay==seen.runDay && ExpeditionSave.Stored,
            $"a new run of the game, at the title screen: the save loads as at start-up ({SaveVault.LastResult}), day {rm.currentDay}, with an expedition in progress on record ({ExpeditionSave.Stored})");
        // Continue.
        TitleScreen.Continue();
        for(int i=0;i<3600 && (SceneManager.GetActiveScene().name!="DungeonScene" || !KistaWorld.Live || !ExpeditionSave.Settled);i++)yield return null;
        foreach(var _ in FindPlayer(true))yield return null;
        hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        var world=KistaWorld.Live;var plan=world?world.plan:null;
        Ok(SceneManager.GetActiveScene().name=="DungeonScene" && plan!=null && ExpeditionSave.Resumes==1 && ExpeditionSave.Refused==0,
            $"Continue opens the dungeon, not the camp: {ExpeditionSave.LastResult}");
        if(plan==null)yield break;
        Ok(plan.seed==seen.seed && plan.seed!=SessionState.GetInt("Kista.Seed",0) && plan.expedition==seen.expedition && plan.day==seen.day && ExpeditionSave.Fingerprint(plan)==seen.rooms && plan.destination==seen.destination,
            $"the same dungeon: seed {plan.seed} (the trial asked for {SessionState.GetInt("Kista.Seed",0)}), expedition {plan.expedition==seen.expedition}, grown to day {plan.day}, rooms {ExpeditionSave.Fingerprint(plan)} (saved {seen.rooms})");
        Ok(rm.currentDay==seen.runDay && Mathf.Abs(DayClock.Hour-seen.hour)<.2f && DayClock.Night && Flat(p.transform.position,seen.at)<1.5f,
            $"the same moment: day {rm.currentDay}, {DayClock.Reading(DayClock.Hour)} (saved {DayClock.Reading(seen.hour)}; night {DayClock.Night}), the player {Flat(p.transform.position,seen.at):0.0} m from where he stood");
        {
            // Save overhaul: the player comes back as he left, after a pause that waits for a key (let go at once in a batch run).
            var me=p.GetComponent<CombatController>();var bearer=me?StatusBearer.Of(me,false):null;var kept=ExpeditionPlayerSave.Last;
            Ok(kept!=null && ExpeditionPlayerSave.Applied==1 && Mathf.Abs(kept.stamina-seen.stamina)<.5f && Mathf.Abs(kept.mana-seen.mana)<.5f && me && me.Mana<me.MaxMana*.5f,
               $"stamina and mana are as they were left, not refilled (saved {seen.stamina:0}/{seen.mana:0}; restored {kept?.stamina:0}/{kept?.mana:0}; mana now {(me?me.Mana:-1):0} of {(me?me.MaxMana:-1):0})");
            Ok(bearer && bearer.Has(StatusKind.Fortified) && bearer.Left(StatusKind.Fortified)<=seen.fortified+.1f,$"a status comes back with only the time it had left ({(bearer?bearer.Left(StatusKind.Fortified):0):0.0} s of {seen.fortified:0.0})");
            Ok(ResumeGate.Gates==1 && !ResumeGate.Holding && !ResumeGate.Shielding && Time.timeScale>0,$"the resume pause was raised once and let go ({ResumeGate.Gates} gate(s), time scale {Time.timeScale})");
        }
        KinTuning.Live.enabled=false;PopulationLedger.Force=SimTier.Full;
        PopulationLedger.Census(true);
        var rep=ExpeditionSave.Creatures;
        int sentSince=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Sum(x=>x.Sent)-seen.sent;
        var newcomers=Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).Where(m=>!m.Life.IsDead && PopulationLedger.Record(m)!=null ).Select(m=>m.name+"/"+(m.transform.parent?m.transform.parent.name:"-")).ToList();
        Ok(rep.ok && PopulationLedger.Applied(seen.night) && rep.living==seen.living && PopulationLedger.Living>=seen.living && PopulationLedger.Dead==seen.dead && PopulationLedger.Initial==seen.initial &&
           Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Length==seen.dens,
            $"the creatures: {rep}; the night {seen.night} is on the books and not applied again ({PopulationLedger.Applied(seen.night)}); {PopulationLedger.Living} living, {PopulationLedger.Dead} dead of {PopulationLedger.Initial} (saved {seen.living}, {seen.dead} of {seen.initial}; {sentSince} sent by dens near the player since he was set down; everything alive: {string.Join(", ",newcomers)}); {seen.dens} dens as saved, the ones added overnight among them ({rep.madeDens})");
        var a=Named("Resume killed");var b=Named("Resume wounded");var c0=Named("Resume untouched");
        var ra=a?KillCredit.Of(a.Life):null;var rb=b?KillCredit.Of(b.Life):null;var rc=c0?KillCredit.Of(c0.Life):null;
        Ok(b && !b.Life.IsDead && b.Life.CurrentHealth==seen.woundedHealth && rb && rb.playerDamage==seen.woundedPlayer,
            $"the Hound the player wounded is alive with {(b?b.Life.CurrentHealth:-1)} health and his {(rb?rb.playerDamage:-1)} damage on its record (saved {seen.woundedHealth}, {seen.woundedPlayer})");
        var site=DenSite.Find(seen.site);
        Ok(seen.site!="" && site && site.Destroyed && DenSite.All.Count(s=>s && s.Destroyed)==seen.sitesDown,$"the den site {seen.site} destroyed before closing is still destroyed ({DenSite.All.Count(s=>s && s.Destroyed)} down, saved {seen.sitesDown})");
        // ---- The loot side: nothing taken, opened or broken is there to take twice.
        int loot=world.GetComponentsInChildren<LootItem>().Count(x=>!x.Claimed && !x.Loose);
        bool back=seen.taken!="" && world.GetComponentsInChildren<LootItem>().Any(x=>!x.Claimed && x.itemName==seen.taken && (x.transform.position-seen.takenAt).sqrMagnitude<1);
        int props=Breakable.All.Count(x=>x && !x.IsBroken);
        bool propBack=Breakable.All.Any(x=>x && !x.IsBroken && (x.transform.position-seen.brokenAt).sqrMagnitude<.25f);
        var chest=seen.chestId!=""?world.GetComponentsInChildren<TreasureChest>().FirstOrDefault(x=>x.id==seen.chestId):null;
        Ok(seen.taken!="" && !back && loot==seen.loot && !propBack && props==seen.props && (!seen.chest || chest && chest.Opened && chest.loot.Count==0),
            $"the thing picked up ('{seen.taken}') is not lying there again ({ExpeditionSave.LootRemoved} removed, {ExpeditionSave.LootMoved} put back where it lay; {loot} of the dungeon's things left, saved {seen.loot}); the broken prop is not standing again ({ExpeditionSave.PropsRemoved} cleared; {props} standing, saved {seen.props}); chest {(seen.chest?(chest?$"{seen.chestId} open {chest.Opened} with {chest.loot.Count} thing(s) in it":"missing among "+string.Join(",",world.GetComponentsInChildren<TreasureChest>(true).Select(x=>x.id))+" / all "+string.Join(",",Object.FindObjectsByType<TreasureChest>(FindObjectsInactive.Include,FindObjectsSortMode.None).Select(x=>x.id))):"none was opened")}");
        // ---- Pass 5: what lay about lies there again, once, as it was.
        var all=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(x=>x && !x.Claimed && x.gameObject.activeInHierarchy).ToList();
        int found=0;string lyingLine="";LootItem putDown=null;
        for(int i=0;i<seen.lyName.Count;i++)
        {
            var near=all.Where(x=>x.itemName==seen.lyName[i] && (x.transform.position-seen.lyAt[i]).magnitude<.75f).ToList();
            bool same=near.Count==1 && near[0].quantity==seen.lyQty[i] && Mathf.Abs(near[0].wear-seen.lyWear[i])<.001f && near[0].Loose==seen.lyLoose[i];
            if(same)found++;
            if(same && seen.lyLoose[i])putDown=near[0];
            lyingLine+=$"{seen.lyName[i]} ({seen.lyKind[i]}): {near.Count} there{(near.Count==1?$", x{near[0].quantity} wear {near[0].wear} loose {near[0].Loose}, {(near[0].transform.position-seen.lyAt[i]).magnitude:0.00} m off":"")}; ";
        }
        var chest2=seen.chest2!=""?world.GetComponentsInChildren<TreasureChest>().FirstOrDefault(x=>x.id==seen.chest2):null;
        Ok(seen.lyName.Count>=3 && found==seen.lyName.Count && all.Count==seen.lootAll && chest2 && chest2.Opened && chest2.loot.Count==0 && chest2.forged.Count==0,
            $"what lay about lies there again, once and as it was ({found} of {seen.lyName.Count}; {ExpeditionSave.LootLaid} laid again): {lyingLine}{all.Count} things lying in all (saved {seen.lootAll}); the chest they came from is open and empty ({chest2 && chest2.Opened})");
        ExpeditionSave.Store();
        var again=ExpeditionSave.Read();
        var bag=p.GetComponent<Inventory>();int had=bag.items.Count;LootItemData got=putDown?putDown.GetData():null;
        bool took=putDown && bag.AddItem(got);if(took)putDown.Pickup();
        Ok(again!=null && again.lying.Count==seen.bookLying && again.loot.Count==seen.loot && took && Mathf.Abs(got.wear-3.5f)<.001f && got.itemName==seen.taken,
            $"saved again straight away the record is the same ({again?.lying.Count} lying, {again?.loot.Count} of the dungeon's own; first save {seen.bookLying}, {seen.loot}); the thing put down goes back into the pack as it was ({(got!=null?got.itemName:"-")}, wear {(got!=null?got.wear:-1)}, kind known {(got!=null && got.definition)})");
        // ---- The corpse rule across the closing of the game.
        // Nothing may come at the player while he carves (a trial condition): the dens about him are shut and what they sent is cleared away.
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))if(a && Flat(den.transform.position,a.transform.position)<60)den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(m!=a && m!=b && m!=c0 && !m.Life.IsDead){m.gameObject.SetActive(false);Object.Destroy(m.gameObject);}
        yield return null;
        MenuShut();
        Vector3 mid=a?a.transform.position:p.transform.position;
        if(b)b.enabled=false; // the wounded Hound stands by while the bodies are carved
        string whyA=Why(a);bool aThere=a;int aPlayer=ra?ra.playerDamage:-1;
        foreach(var _ in Carve(a,mid.y))yield return null;
        Ok(aThere && aPlayer==seen.killedPlayer && carveBegan && carveGot>0,$"37.13 in play: the body the player killed before closing the game is still his after Continue and is carved for {carveGot} item(s) ({whyA}; {carveNote})");
        foreach(var _ in Carve(c0,mid.y))yield return null;
        Ok(c0 && c0.Life.IsDead && rc && !rc.Eligible && rc.otherDamage==seen.untouchedOther && !carveBegan && carveGot==0,$"37.13 in play: the body nobody touched still gives nothing (carve refused: {!carveBegan}, items {carveGot})");
        if(b)b.enabled=true;
        using(KillCredit.Environment()){if(b)b.Life.TakeDamage(99999);}
        foreach(var _ in Wait(3.6f))yield return null;
        bool bDead=b && b.Life.IsDead;
        foreach(var _ in Carve(b,mid.y))yield return null;
        Ok(bDead && carveBegan && carveGot>0,$"37.13 in play: the Hound wounded before closing and killed by the world after Continue is harvestable, for {carveGot} item(s)");
        // ---- The expedition goes on: another night grows another day, and leaving for camp ends it.
        int dayWas=rm.currentDay;
        bool slept=rm.StayOvernightAtCaravan();
        foreach(var _ in Wait(2))yield return null;
        Ok(slept && rm.currentDay==dayWas+1 && world.plan.day==seen.day+1 && world.plan.expedition==seen.expedition,$"the expedition goes on: a further night at the caravan grows the ruins to day {world.plan.day} (slept {slept}; {SaveVault.LastResult})");
        SaveVault.Gather();SaveVault.Save("ecology check, day three");
        var third=ExpeditionSave.Read();
        Ok(third!=null && third.day==world.plan.day && third.expedition==seen.expedition,$"a save now records day {(third!=null?third.day:-1)} of the same expedition");
        SceneManager.LoadScene("CampScene");
        for(int i=0;i<1800 && SceneManager.GetActiveScene().name!="CampScene";i++)yield return null;
        foreach(var _ in Wait(1))yield return null;
        SaveVault.Gather();SaveVault.Save("ecology check, camp");
        Ok(SceneManager.GetActiveScene().name=="CampScene" && !ExpeditionSave.Stored && ExpeditionSave.Scene("CampScene")=="CampScene",
            $"back at camp the expedition is over: nothing is on record to resume ({ExpeditionSave.Stored}), and Continue would open the camp");
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;
    }
}
