using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// The guild and the camp have three stops each. A stop is one thing to click; it opens a short menu (HubMenu), and each
// row of the menu opens the screen or runs the service that was there before. Nothing here owns a price, a reward, a
// turn-in, a journey or a save: every option calls the method that already did it.
public enum StopKind{Counter,Smith,Mystic,Table,Fire,Caravan,Leave}

public sealed class HubOption
{
    public string id,name,icon,group;
    // One short line of what is true now (a price, a count, the days left).
    public Func<string> line=()=>"";
    // Why it cannot be chosen now; empty when it can. The row stays in the list and says this instead.
    public Func<string> locked=()=>"";
    public Func<bool> shown=()=>true;
    // True: it was done, or a screen was opened. Otherwise `said` says why not.
    public Func<PlayerAttack,HubResult> act;
    // A question put once more before it is done; empty for none.
    public Func<string> ask=()=>"";
}
public readonly struct HubResult
{
    public readonly bool ok;public readonly string said;
    public HubResult(bool ok,string said=""){this.ok=ok;this.said=said??"";}
    public static implicit operator HubResult(bool ok)=>new(ok);
}

[RequireComponent(typeof(BoxCollider))]
public sealed class HubStop : MonoBehaviour
{
    public static readonly List<HubStop> All=new();
    public static HubStop Of(StopKind kind)=>All.FirstOrDefault(s=>s && s.kind==kind);
    public StopKind kind;
    // What the menu leaves in view.
    public Transform focus;
    List<HubOption> options;
    public IReadOnlyList<HubOption> Options=>options??=HubOptions.For(kind);
    public string Title=>HubOptions.Title(kind);
    public string Glyph=>HubOptions.Glyph(kind);
    public Vector3 Centre=>focus?focus.position:TryGetComponent<Collider>(out var c)?c.bounds.center:transform.position;
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    public string GetPromptText()=>$"Click  {Title}\n{HubOptions.Summary(kind)}";
    public void Press(PlayerAttack player)
    {
        if(!player)return;
        if(!HubMenu.For(player).Open(this))AudioCuePlayer.UI("Denied");
    }
    // A stop on a box of its own, under a parent.
    public static HubStop Put(StopKind kind,Transform parent,Vector3 centre,Vector3 size,Transform focus=null)
    {
        var o=new GameObject("Stop "+kind,typeof(BoxCollider));
        o.transform.SetParent(parent,false);
        var box=o.GetComponent<BoxCollider>();box.center=centre;box.size=size;
        var s=o.AddComponent<HubStop>();s.kind=kind;s.focus=focus;
        return s;
    }
    // An old station becomes a service of this stop: it keeps its component and its work, and loses its looks and its box.
    public void Adopt(Component service)
    {
        if(!service)return;
        var o=service.gameObject;
        if(o==gameObject)return;
        o.transform.SetParent(transform,true);
        o.transform.position=new Vector3(Centre.x,transform.position.y,Centre.z);
        kept.Add(o);Hush(o);
    }
    readonly List<GameObject> kept=new();
    static void Hush(GameObject o)
    {
        foreach(var r in o.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        foreach(var l in o.GetComponentsInChildren<Light>(true))l.enabled=false;
        foreach(var c in o.GetComponentsInChildren<Collider>(true))c.enabled=false;
    }
    // A station names itself with a label a moment after it is made: once more, when they have all started.
    System.Collections.IEnumerator Start(){for(int i=0;i<3;i++){yield return null;foreach(var o in kept)if(o)Hush(o);}}
    // Where a player stands from it: the nearest of its boxes.
    public float Away(Vector3 at)
    {
        float best=float.PositiveInfinity;
        foreach(var c in GetComponentsInChildren<Collider>())if(c.enabled)best=Mathf.Min(best,Vector3.Distance(at,c.ClosestPoint(at)));
        return best;
    }
}

public static class HubOptions
{
    public const string HostOnly="The host works this";
    static RunManager Run=>RunManager.Instance;
    static Inventory Bag=>DungeonParty.Local<Inventory>();
    static bool Guest=>DungeonParty.Guest;
    static string For_(bool guest)=>guest?HostOnly:"";
    public static string Title(StopKind k)=>k switch
    {
        StopKind.Counter=>"Guildmaster's Counter",StopKind.Smith=>"The Smith",StopKind.Mystic=>"The Mystic",
        StopKind.Table=>"Map Table",StopKind.Fire=>"Campfire",StopKind.Caravan=>"The Caravan",_=>"Leave the Dungeon"
    };
    public static string Summary(StopKind k)=>k switch
    {
        StopKind.Counter=>"Turn in loot, contracts, supplies",StopKind.Smith=>"Buy, repair, forge and craft",
        StopKind.Mystic=>"Abilities, attributes, body and look",StopKind.Table=>"Choose a dungeon, go to the guild, build",
        StopKind.Fire=>CharacterSkills.Preset==StartingPreset.None?"Choose how this character starts":"Skills, attributes and look",
        StopKind.Caravan=>"Pack, storage and dyes",_=>"Return to camp or stay overnight"
    };
    public static string Glyph(StopKind k)=>"Guide/glyph_"+(k switch
    {
        StopKind.Counter=>"pay",StopKind.Smith=>"smith",StopKind.Mystic=>"mystic",StopKind.Table=>"expedition",
        StopKind.Fire=>"journal",StopKind.Caravan=>"caravan",_=>"bell"
    });
    public static List<HubOption> For(StopKind kind)=>kind switch
    {
        StopKind.Counter=>Counter(),StopKind.Smith=>Smith(),StopKind.Mystic=>Mystic(),
        StopKind.Table=>Table(),StopKind.Fire=>Fire(),StopKind.Caravan=>Caravan(),_=>Leave()
    };

    // ---- helpers ------------------------------------------------------------------------------------------------------
    static T Panel<T>(PlayerAttack p) where T:Component=>p.TryGetComponent<T>(out var x)?x:p.gameObject.AddComponent<T>();
    static bool Opened(PlayerAttack p)=>p.TryGetComponent<CombatController>(out var c) && c.MenuOpen;
    // The guild's stock: one purchase a cycle at each desk, by the same call the desks make.
    static HubOption Desk(string id,string name,string icon,string group)=>new()
    {
        id=id,name=name,icon=icon,group=group,
        line=()=>{var t=Run.GetGuildStationOfferType(id);return $"{Run.GetGuildUpgradeDisplayName(t)}, {Run.GetGuildUpgradeEffectSummary(t)}   {Run.GetGuildUpgradeCost(t)} gold";},
        locked=()=>
        {
            if(Run.IsGuildStationSoldOut(id))return "Sold out until the next contract";
            // A guest's prices are the host's to work out: it answers.
            if(Guest)return "";
            int cost=Run.GetGuildUpgradeCost(Run.GetGuildStationOfferType(id));
            return Bag && Bag.gold<cost?$"{Run.GetGuildUpgradeDisplayName(Run.GetGuildStationOfferType(id))}: needs {cost} gold, you have {Bag.gold}":"";
        },
        act=p=>Buy(p,id)
    };
    static HubResult Buy(PlayerAttack p,string id)
    {
        if(Guest)return new HubResult(DungeonParty.Order("desk",System.Array.IndexOf(DungeonParty.Desks,id)),"Asked the host.");
        bool ok=Run.TryPurchaseGuildStation(id,p.GetComponent<Inventory>(),out var said);
        if(ok){p.Perform("GuildPurchase");AudioCuePlayer.PlayStationUse(p.transform.position);}
        return new HubResult(ok,said);
    }

    // ---- the guild ----------------------------------------------------------------------------------------------------
    static List<HubOption> Counter()
    {
        const string now="This contract",up="Upgrades";
        SellZone Zone()=>Object.FindAnyObjectByType<SellZone>();
        return new()
        {
            new(){id="turnin",name="Turn in loot",icon="Guide/glyph_deliver",group=now,
                line=()=>{var z=Zone();int v=z?z.GetLootValue():0;return $"{z.GetLootCount()} on the floor, worth {v}.  Still owed {Mathf.Max(0,Run.GetRemainingQuotaValue()-v)} after";},
                locked=()=>Run.CycleResolved?"This contract is settled":Zone() is not { } z || !z.HasLoot()?$"Put loot on the floor before the counter.  Still owed {Run.GetRemainingQuotaValue()}":"",
                act=p=>
                {
                    if(Guest)return new HubResult(DungeonParty.Order("desk",0),"Asked the host.");
                    var desk=Object.FindAnyObjectByType<SellButton>();
                    if(!desk)return new HubResult(false,"No one is at the counter.");
                    int value=Zone()?Zone().GetLootValue():0,pay=Run.GetGuildPayoutEstimate(value);
                    bool ok=desk.Press(p.GetComponent<Inventory>());
                    if(ok)p.Perform("DepositLoot");
                    return new HubResult(ok,ok?$"Turned in {value} value for {pay} gold.":"Nothing was turned in.");
                }},
            new(){id="contracts",name="Contracts",icon="Guide/glyph_journal",group=now,
                line=()=>{int done=GuildContracts.Taken.Count(c=>c.complete);return $"{GuildContracts.Taken.Count} held, {GuildContracts.Offers.Count} offered"+(done>0?$", {done} to hand in":"");},
                locked=()=>For_(Guest),act=p=>Panel<ContractPanel>(p).Open()},
            Desk("broker","Market deals","icon_gold",now),
            Desk("quartermaster","Quartermaster's stock","icon_load",up),
            Desk("provisioner","Provisioner's stock","icon_pack",up),
            new(){id="fit",name="Caravan",icon="Guide/glyph_caravan",group=up,
                line=()=>{int have=CaravanWorks.Fittings.Sum(f=>CaravanWorks.Level(f.id)),all=CaravanWorks.Fittings.Sum(f=>f.prices.Length);return $"{have} of {all} fittings"+(CaravanWorks.SupplySlots>0?$", supplies {CaravanWorks.Packed.Count}/{CaravanWorks.SupplySlots}":"");},
                act=p=>{ExpeditionJournal.Show(4);return Opened(p);}},
        };
    }
    static List<HubOption> Smith()=>new()
    {
        new(){id="gear",name="Buy gear",icon="gear_chest",line=()=>$"{GearShop.Stock.Count} pieces in stock, you have {(Bag?Bag.gold:0)} gold",
            act=p=>Panel<GearShopPanel>(p).Open()},
        new(){id="repair",name="Repair",icon="mark_broken",line=()=>$"Mend everything worn   {(Bag?Bag.RepairCost():0)} gold",
            locked=()=>!Bag || Bag.RepairCost()<=0?"Nothing needs mending":"",act=p=>Buy(p,RunManager.Smith)},
        new(){id="forge",name="Forge",icon="Guide/glyph_smith",line=()=>"Work deep minerals into a weapon or armour",
            locked=()=>For_(Guest),act=p=>Panel<ForgePanel>(p).Open()},
        new(){id="craft",name="Craft",icon="Guide/glyph_carve",line=()=>"Medicine, alchemy, salvage, the chaplain",
            locked=()=>For_(Guest),act=p=>Panel<WorkbenchPanel>(p).Open()},
        new(){id="appraise",name="Appraise",icon="icon_unknown",shown=()=>Bag && Bag.items.Any(i=>i.unknown),
            line=()=>{var i=Bag.items.First(x=>x.unknown);int n=Bag.items.Count(x=>x.unknown);return $"{n} unknown, the first for {ItemLore.GuildFee(i)} gold";},
            act=p=>{var t=ThiefPanel.Live;if(!t)return false;if(!t.Open)t.Toggle();return t.Open;}},
    };
    static List<HubOption> Mystic()=>new()
    {
        new(){id="learn",name="Abilities and attributes",icon="Guide/glyph_mystic",
            line=()=>CharacterProgress.Unspent>0?$"Learn, redeem shards.  {CharacterProgress.Unspent} attribute points to spend":"Learn abilities, redeem Skill Shards, train",
            act=p=>p.TryGetComponent<SkillsPanel>(out var s) && s.OpenAtMerchant()},
        Desk("surgeon","Body","gear_hands",null),
        Look(),
    };
    static HubOption Look()=>new(){id="look",name="Look",icon="gear_head",line=()=>"Face, hair, body and colours",
        act=p=>AppearanceMirror.Live && AppearanceMirror.Live.Open()};

    // ---- the camp -----------------------------------------------------------------------------------------------------
    static bool KitDue=>CharacterSkills.Preset==StartingPreset.None || StartingArmory.Enabled && !StartingArmory.Claimed;
    static string NeedsKit()=>CharacterSkills.Preset==StartingPreset.None?"Choose a starting kit first":"";
    static List<HubOption> Table()=>new()
    {
        new(){id="dungeon",name="Choose a dungeon",icon="Guide/glyph_expedition",
            line=()=>$"Day {Run.currentDay} of {Run.maxDays}"+(Guest?", the host departs":""),
            locked=()=>Run.GetTravelRestrictionSummary("DungeonScene") is {Length:>0} why?$"{why}: settle with the guild":"",
            act=p=>{if(!ExpeditionTable.Current)return false;ExpeditionTable.Current.Open();return ExpeditionTable.Reading;}},
        new(){id="ready",name="Ready up",icon="Guide/glyph_bell",shown=()=>DungeonParty.InParty,
            line=()=>DungeonParty.LocalReady?"You are ready.  Choose to withdraw":"Tell the party you are ready",
            act=p=>{bool ok=CampHub.Current && CampHub.Current.Muster();return new HubResult(ok,ok?DungeonParty.LocalReady?"Ready.":"Readiness withdrawn.":"");}},
        new(){id="guild",name="Go to the guild",icon="Guide/glyph_guild",
            line=()=>$"Owed {Run.GetRemainingQuotaValue()},  day {Run.currentDay} of {Run.maxDays}",
            locked=()=>Guest?"The host decides when to travel":Run.GetTravelRestrictionSummary("GuildScene") is {Length:>0} why?$"{why}: a dungeon comes first":"",
            act=p=>{Run.GoToGuild();return true;}},
        new(){id="build",name="Build at camp",icon="Guide/glyph_smith",
            line=()=>$"{CampWorks.Facilities.Sum(f=>CampWorks.Level(f.id))} of {CampWorks.Facilities.Sum(f=>f.gold.Length)} built, you have {(Bag?Bag.gold:0)} gold",
            act=p=>{ExpeditionJournal.ShowCamp(ExpeditionJournal.Build);return Opened(p);}},
        new(){id="charts",name="Charts and trophies",icon="Guide/glyph_journal",
            line=()=>$"Map archive {(CampWorks.Level("maps")>0?"built":"not built")}, trophy hall {(CampWorks.Level("trophies")>0?"built":"not built")}",
            act=p=>{ExpeditionJournal.ShowCamp(CampWorks.Level("maps")==0 && CampWorks.Level("trophies")>0?ExpeditionJournal.Trophies:ExpeditionJournal.Maps);return Opened(p);}},
    };
    static List<HubOption> Fire()=>new()
    {
        new(){id="kit",name="Starting kit",icon="icon_main",shown=()=>KitDue,
            line=()=>CharacterSkills.Preset==StartingPreset.None?"Choose how this character starts":"Choose your first gear",
            act=p=>p.TryGetComponent<SkillsPanel>(out var s) && s.OpenAt(0)},
        new(){id="skills",name="Skills",icon="Guide/glyph_mystic",shown=()=>!KitDue,line=()=>"Learned abilities and the four you carry",
            act=p=>p.TryGetComponent<SkillsPanel>(out var s) && s.OpenAt(0)},
        new(){id="attributes",name="Attributes",icon="diamond_solid",
            line=()=>CharacterProgress.Unspent>0?$"{CharacterProgress.Unspent} points to spend":"All points spent",locked=NeedsKit,
            act=p=>p.TryGetComponent<SkillsPanel>(out var s) && s.OpenAt(1)},
        Look(),
    };
    static List<HubOption> Caravan()=>new()
    {
        new(){id="pack",name="Pack and gear",icon="icon_pack",line=()=>Bag?$"{Bag.items.Count} items, {Bag.currentWeight:0.#} of {Bag.MaxWeight:0.#} lb":"",
            act=p=>{if(!p.TryGetComponent<InventoryPanel>(out var i))return false;i.Toggle();return i.IsOpen;}},
        new(){id="storage",name="Storage",icon="icon_load",line=()=>$"{CampWorks.Warehouse.Count} of {CampWorks.WarehouseSlots} places used",
            locked=()=>CampWorks.Level("warehouse")==0?"Build the supply warehouse at the map table":"",
            act=p=>{ExpeditionJournal.ShowCamp(ExpeditionJournal.Warehouse);return Opened(p);}},
        new(){id="dyes",name="Dyes",icon="act_split",line=()=>$"{Appearance.Dyes[Appearance.Saved.dye].name}, {Appearance.Trims[Appearance.Saved.trim].name} trim",
            locked=()=>CampWorks.Level("workshop")==0?"Build the equipment workshop at the map table":"",
            act=p=>{ExpeditionJournal.ShowCamp(ExpeditionJournal.Workshop);return Opened(p);}},
    };

    // ---- the dungeon's caravan ------------------------------------------------------------------------------------------
    static CaravanZone Zone=>Object.FindAnyObjectByType<CaravanZone>();
    static string Outside(){if(Guest)return "The host confirms caravan travel";var me=DungeonParty.Local<PlayerAttack>();return Zone && me && Zone.IsPlayerInside(me.gameObject)?"":"Step up into the caravan first";}
    // The last day, and everything brought out would still not cover the quota: the guild ends the run on the way home.
    static bool LastChance=>Run.currentDay>=Run.maxDays && Run.GetRemainingQuotaValue()>(Zone?Zone.CurrentCargoValue:0)+Object.FindObjectsByType<Inventory>(FindObjectsSortMode.None).Sum(b=>b.items.Where(i=>!i.equipped).Sum(i=>i.TotalValue));
    static HubResult Decide(CaravanDecisionAction what)
    {
        Run.SelectCaravanDecision(what);
        bool ok=Run.ExecuteSelectedCaravanDecision(out var said);
        return new HubResult(ok,said);
    }
    static List<HubOption> Leave()=>new()
    {
        new(){id="camp",name="Return to camp",icon="Guide/glyph_leave",
            line=()=>$"Bank the haul: cargo worth {(Zone?Zone.CurrentCargoValue:0)}.  Day {Run.currentDay} of {Run.maxDays}",locked=Outside,
            ask=()=>LastChance?"The quota is unpaid and no days are left. Leaving with too little ends the run.":"",
            act=p=>{var r=Decide(CaravanDecisionAction.ReturnToCamp);if(r.ok)p.Perform("CaravanConfirm");return r;}},
        new(){id="night",name="Stay overnight",icon="Guide/glyph_bell",
            line=()=>$"Rest, spend a day, and the dungeon grows harsher.  Day {Run.currentDay} of {Run.maxDays}",
            locked=()=>Run.currentDay>=Run.maxDays?"No days remain":Outside(),
            act=p=>{var r=Decide(CaravanDecisionAction.StayOvernight);if(r.ok)p.Perform("CaravanConfirm");return r;}},
    };
}
