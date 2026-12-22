using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// Phase X sections 187-191: developer pages added to the developer console (F5 steps through them; [ and ] choose a
// control, Enter runs it). Debug builds and the editor only, like the console itself.
//   Hollowdeep    deposits, quality and depletion, tremors, carts, lifts, engines, strain and collapses (188)
//   Creatures     the creatures near you, their senses and state, the Iron Colossus (189)
//   Progression   guild, contracts, skills, mastery, camp, caravan, looks, bestiary, difficulty (190). Granting progress
//                 is only possible in a scratch profile, whose stores are kept apart from the real ones and never saved.
//   Save          version, file, backup, migration, recovery counters, reward transactions (191)
// The biome debugger (187) is the console's Dungeon page.
public static class DevPages
{
    public sealed class Page{public string title;public Func<string> text;public Func<List<(string name,Func<string> run)>> controls;}
    public static readonly Page[] All=
    {
        new Page{title="HOLLOWDEEP",text=Hollowdeep,controls=HollowdeepControls},
        new Page{title="CREATURES",text=Creatures,controls=CreatureControls},
        new Page{title="PROGRESSION",text=Progression,controls=ProgressionControls},
        new Page{title="SAVE",text=Save,controls=SaveControls},
        new Page{title="EFFECTS",text=FxGallery.Text,controls=FxGallery.Controls},
    };
    static PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    static Vector3 Here=>Me?Me.transform.position:Vector3.zero;

    // ---- 188 Hollowdeep ------------------------------------------------------------------------------------------------
    static MineralDeposit NearestDeposit()=>MineralDeposit.Deposits.Where(d=>d).OrderBy(d=>(d.transform.position-Here).sqrMagnitude).FirstOrDefault();
    static string Hollowdeep()
    {
        var s=new StringBuilder();
        var all=MineralDeposit.Deposits.Where(d=>d).ToList();
        s.AppendLine($"Deposits {all.Count}   worked out {all.Count(d=>d.Depleted)}   pieces left {all.Sum(d=>d.remaining)} of {all.Sum(d=>d.total)}");
        foreach(var g in all.GroupBy(d=>d.quality))s.AppendLine($"  {g.Key,-10} {g.Count()}");
        var near=NearestDeposit();
        if(near)s.AppendLine($"Nearest   {(near.mineral?near.mineral.title:"?")} {near.quality} {near.remaining}/{near.total}  {Vector3.Distance(near.transform.position,Here):F1} m  strokes {near.Strokes}");
        s.AppendLine($"Tremors   {Tremor.Count}   recent {Tremor.Recent.Count}   felt by creatures {GroundShake.Felt}");
        foreach(var c in Minecart.Carts.Where(c=>c))s.AppendLine($"Cart      load {c.Load:F0}/{c.maxWeight:F0} ({c.LoadShare:P0})   speed {c.Speed:F1}   noises {c.Noises}");
        foreach(var l in MineLift.All.Where(l=>l))s.AppendLine($"Lift      {l.key}  at {l.Position:F2} to {l.Target}  trips {l.Trips}");
        var works=HollowdeepWorks.Live;
        if(works)
        {
            s.AppendLine($"Engines   {works.Puzzles.Count(p=>p.engine && p.engine.Powered)} of {works.Puzzles.Count} powered");
            s.AppendLine($"Strain    highest {(works.Strain.Count>0?works.Strain.Values.Max():0):F2}   warnings {works.Warnings}   falls {works.Falls}   collapsed ways {works.Collapsed.Count}   damaged {works.Damaged.Count}");
        }
        else s.AppendLine("Not in the Hollowdeep Mines (no machinery here).");
        return s.ToString();
    }
    static List<(string,Func<string>)> HollowdeepControls()=>new()
    {
        ("Refill the nearest deposit",()=>{var d=NearestDeposit();if(!d)return "no deposit";d.remaining=d.total;return "refilled";}),
        ("Deplete the nearest deposit",()=>{var d=NearestDeposit();if(!d)return "no deposit";d.remaining=0;return "worked out";}),
        ("Mining tremor here (strength 1)",()=>{Tremor.Emit(Here,1,Me?Me.transform:null);return "tremor";}),
        ("Heavy tremor here (strength 3)",()=>{Tremor.Emit(Here,3,Me?Me.transform:null);return "heavy tremor";}),
        ("Power every engine",()=>{var w=HollowdeepWorks.Live;if(!w)return "no machinery";foreach(var p in w.Puzzles)if(p.engine)p.engine.Restore(1);return "powered";}),
        ("Call every lift up",()=>{foreach(var l in MineLift.All)if(l)l.Call(1);return "called";}),
        ("Call every lift down",()=>{foreach(var l in MineLift.All)if(l)l.Call(0);return "called";}),
    };

    // ---- 189 Creatures and bosses --------------------------------------------------------------------------------------
    static MonsterBrain Nearest()=>MonsterBrain.Living.Where(m=>m && m.Life && !m.Life.IsDead).OrderBy(m=>(m.transform.position-Here).sqrMagnitude).FirstOrDefault();
    static string Creatures()
    {
        var s=new StringBuilder();
        var near=MonsterBrain.Living.Where(m=>m && m.Life && !m.Life.IsDead).OrderBy(m=>(m.transform.position-Here).sqrMagnitude).Take(10).ToList();
        s.AppendLine($"Living creatures {MonsterBrain.Living.Count(m=>m)}");
        s.AppendLine("  tribe        state        hp        posture  dist   ground felt  variant");
        foreach(var m in near)
            s.AppendLine($"  {m.data.tribe,-12} {m.State,-12} {m.Life.CurrentHealth,4}/{m.Life.maxHealth,-4}  {m.posture.Value,5:F0}  {Vector3.Distance(m.transform.position,Here),5:F1}   {m.GroundFelt,4}        {(m.GetComponent<BossVariant>()?m.GetComponent<BossVariant>().Variant?.name:"")}");
        var col=IronColossus.Live;
        if(col)s.AppendLine($"Iron Colossus  {col.Now}   stirs {col.Stirs}   furnace {col.FurnaceGlow:F1}   hp {(col.Brain&&col.Brain.Life?col.Brain.Life.CurrentHealth+"/"+col.Brain.Life.maxHealth:"-")}");
        var sea=SeaBishop.Live;
        if(sea)s.AppendLine($"Sea Bishop     {sea.Now}   fells {sea.Fells}   tolls {sea.Tolls}   waves {sea.Waves}   water {sea.Surface:F2}   hp {(sea.Life?sea.Life.CurrentHealth+"/"+sea.Life.maxHealth:"-")}");
        var king=KistaWorld.Live?KistaWorld.Live.King:null;
        if(king)s.AppendLine($"Sovereign      {king.Phase} stage {king.Stage}   hp {king.Life.CurrentHealth}/{king.Life.maxHealth}");
        s.AppendLine("Boss abilities and hazards: the BOSS page.");
        return s.ToString();
    }
    static List<(string,Func<string>)> CreatureControls()=>new()
    {
        ("Nearest: hunt me",()=>{var m=Nearest();if(!m || !Me)return "none near";m.Quarry(Me.GetComponent<Health>(),Here);return m.data.tribe+" hunts you";}),
        ("Nearest: halt its attack",()=>{var m=Nearest();if(!m)return "none near";m.Halt();return "halted";}),
        ("Nearest: feel a tremor here",()=>{var m=Nearest();if(!m)return "none near";m.FeelGround(Here,Me?Me.transform:null,2);return "felt";}),
        ("Nearest: take 25 damage",()=>{var m=Nearest();if(!m)return "none near";m.Life.TakeDamage(25);return $"{m.Life.CurrentHealth} left";}),
        ("Nearest: fell it",()=>{var m=Nearest();if(!m)return "none near";m.Life.Invulnerable=false;m.Life.TakeDamage(m.Life.CurrentHealth+1);return "felled";}),
        ("Sea Bishop: wake",()=>{var c=SeaBishop.Live;if(!c || !Me)return "no Sea Bishop";c.Wake(Me.GetComponent<Health>());return "waking";}),
        ("Sea Bishop: to the molt",()=>{var c=SeaBishop.Live;if(!c || !c.Life)return "no Sea Bishop";if(c.Now!=SeaBishop.Phase.Chapel)return "not in its first phase";c.Life.TakeDamage(Mathf.Max(0,c.Life.CurrentHealth-Mathf.FloorToInt(c.Life.maxHealth*c.moltAt)+1));return "molting";}),
        ("Sea Bishop: turn a wheel",()=>{var c=SeaBishop.Live;if(!c)return "no Sea Bishop";if(!c.CanDrain)return "not now";c.Drain();return "draining";}),
        ("Iron Colossus: wake",()=>{var c=IronColossus.Live;if(!c || !Me)return "no Colossus";c.Wake(Me.GetComponent<Health>());return "waking";}),
        ("Iron Colossus: clear its hazards",()=>{var c=IronColossus.Live;if(!c)return "no Colossus";int before=c.ActiveHazards;typeof(IronColossus).GetMethod("ClearHazards",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)?.Invoke(c,null);return $"{before} hazards cleared";}),
    };

    // ---- 190 Progression -----------------------------------------------------------------------------------------------
    // The scratch profile: every progression store moves to its own keys while on, and the campaign save is paused.
    public static bool Scratch {get;private set;}
    static readonly Dictionary<string,string> real=new();
    static bool savingWas;
    public static void SetScratch(bool on)
    {
        if(on==Scratch)return;
        void K(string name,Func<string> get,Action<string> set){if(on){real[name]=get();set("Dungeon.Scratch."+name);}else if(real.TryGetValue(name,out var v))set(v);}
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Camp",()=>CampWorks.StorageKey,v=>{CampWorks.StorageKey=v;CampWorks.Reload();});
        K("Caravan",()=>CaravanWorks.StorageKey,v=>CaravanWorks.StorageKey=v);
        K("Bosses",()=>BossVariants.StorageKey,v=>BossVariants.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>{ExpeditionJournal.StorageKey=v;ExpeditionJournal.ResetJournal();if(!on)PlayerPrefs.DeleteKey("Dungeon.Scratch.Journal");});
        K("Difficulty",()=>ExpeditionDifficulty.StorageKey,v=>ExpeditionDifficulty.StorageKey=v);
        if(on){savingWas=SaveVault.Enabled;SaveVault.Enabled=false;}else SaveVault.Enabled=savingWas;
        Scratch=on;
    }
    static string Progression()
    {
        var s=new StringBuilder();
        s.AppendLine(Scratch?"SCRATCH PROFILE: grants here never reach your character or the save.":"Your real progress. Turn on the scratch profile to grant anything.");
        s.AppendLine($"Guild      rank {GuildStanding.Current}   reputation {PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation")}   transactions {PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","").Split('|').Count(x=>x!="")}");
        s.AppendLine($"Contracts  taken {GuildContracts.Taken.Count}   offered {GuildContracts.Offers.Count}   completed {GuildContracts.Completed}");
        s.AppendLine($"Skills     unspent {CharacterProgress.Unspent}");
        var top=AbilityLibrary.All.Select(a=>(a,p:AbilityMastery.Points(a.id))).OrderByDescending(x=>x.p).Take(3).ToList();
        s.AppendLine($"Mastery    {string.Join(", ",top.Select(x=>$"{x.a.displayName} {x.p:F0}"+(AbilityMastery.Chosen(x.a) is AbilityMastery.Spec sp?$" ({sp.name})":"")))}");
        s.AppendLine($"Set bonus  {string.Join(", ",EquipmentSets.Active(Me?Me.GetComponent<Inventory>():null).Select(e=>e.name).DefaultIfEmpty("none"))}");
        s.AppendLine($"Camp       {string.Join(", ",CampWorks.Facilities.Select(f=>$"{f.id} {CampWorks.Level(f.id)}"))}");
        s.AppendLine($"Caravan    {string.Join(", ",CaravanWorks.Fittings.Select(f=>$"{f.id} {CaravanWorks.Level(f.id)}"))}");
        s.AppendLine($"Looks      dye {Appearance.Dyes[Appearance.Saved.dye].name}, trim {Appearance.Trims[Appearance.Saved.trim].name}");
        s.AppendLine($"Bestiary   {ExpeditionJournal.Beasts.Count} known, {ExpeditionJournal.Beasts.Sum(b=>b.felled)} felled");
        s.AppendLine($"Difficulty open {string.Join(", ",ExpeditionDifficulty.Rules.Where(r=>ExpeditionDifficulty.Unlocked(r.tier,out _)).Select(r=>r.name))}");
        return s.ToString();
    }
    static string Grant(Func<string> act)=>Scratch?act():"turn on the scratch profile first";
    static List<(string,Func<string>)> ProgressionControls()=>new()
    {
        (Scratch?"Leave the scratch profile":"Use a scratch profile",()=>{SetScratch(!Scratch);return Scratch?"scratch profile on":"back to your own progress";}),
        ("+50 guild reputation",()=>Grant(()=>{GuildStanding.Award("dev:"+Guid.NewGuid().ToString("N"),50,"Developer grant");return "rank "+GuildStanding.Current;})),
        ("Every camp facility one level up",()=>Grant(()=>{foreach(var f in CampWorks.Facilities)PlayerPrefs.SetInt(CampWorks.StorageKey+".Level."+f.id,Mathf.Min(f.gold.Length,CampWorks.Level(f.id)+1));CampWorks.Show();return "built";})),
        ("Every caravan fitting one level up",()=>Grant(()=>{foreach(var f in CaravanWorks.Fittings)PlayerPrefs.SetInt(CaravanWorks.StorageKey+".Level."+f.id,Mathf.Min(f.prices.Length,CaravanWorks.Level(f.id)+1));return "fitted";})),
        ("Record a Sovereign defeat",()=>Grant(()=>{BossVariants.Records.Defeated("kista",null,0,0);return "recorded";})),
        ("Wipe the scratch profile",()=>Grant(()=>{GuildStanding.ResetStanding();CampWorks.ResetCamp();CampWorks.Reload();CaravanWorks.ResetCaravan();BossVariants.Records.Forget();ExpeditionJournal.ResetJournal();return "wiped";})),
    };

    // ---- 191 Save ------------------------------------------------------------------------------------------------------
    static string Save()
    {
        var s=new StringBuilder();
        s.AppendLine($"Save format version {SaveVault.Version}   saving {(SaveVault.Enabled?"on":"paused")}");
        s.AppendLine($"File     {SaveVault.MainPath}");
        s.AppendLine($"         {(File.Exists(SaveVault.MainPath)?new FileInfo(SaveVault.MainPath).Length+" bytes, "+File.GetLastWriteTime(SaveVault.MainPath).ToString("HH:mm:ss"):"none")}   backup {(File.Exists(SaveVault.BackupPath)?"yes":"no")}   legacy backup {(File.Exists(SaveVault.LegacyBackupPath)?"yes":"no")}");
        s.AppendLine($"This session  saves {SaveVault.Saves}   loads {SaveVault.Loads}   migrations {SaveVault.Migrations}   recovered from backup {SaveVault.Recovered}   quarantined {SaveVault.Quarantined}   stores restored {SaveVault.Restored}   damaged stores kept {SaveVault.Damaged}");
        s.AppendLine($"Last     {SaveVault.LastResult}");
        if(SaveVault.MigrationReport!="")s.AppendLine("Migration "+SaveVault.MigrationReport);
        s.AppendLine($"Stores   {SaveVault.Stores().Count()} keys, {SaveVault.Stores().Count(x=>PlayerPrefs.HasKey(x.key))} present");
        var done=PlayerPrefs.GetString(GuildStanding.StorageKey+".Done","").Split('|').Where(x=>x!="").ToList();
        s.AppendLine($"Reward transactions {done.Count} (each id pays once):");
        foreach(var g in done.GroupBy(x=>x.Split(':')[0]))s.AppendLine($"  {g.Key,-12} {g.Count()}   last {Clip(g.Last(),40)}");
        s.AppendLine($"Ownership  solo: this machine owns the campaign, the settlement and the character.");
        return s.ToString();
    }
    static string Clip(string v,int n)=>v.Length<=n?v:v.Substring(0,n)+"...";
    static List<(string,Func<string>)> SaveControls()=>new()
    {
        ("Save now",()=>SaveVault.Save("developer")?"saved":"not saved: "+SaveVault.LastResult),
        ("Check the save file",()=>{if(!File.Exists(SaveVault.MainPath))return "no file";var f=JsonUtility.FromJson<SaveVault.SaveFile>(File.ReadAllText(SaveVault.MainPath));return f==null?"unreadable":$"version {f.version}, {f.prefs.Count} stores, saved {f.savedAt} in {f.scene}";}),
    };
}
