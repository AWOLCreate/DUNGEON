using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 25: caravan upgrades and expedition logistics. The caravan's six fittings are bought at the guild
// and kept between expeditions; each has a limited daily use at the dungeon caravan, so it helps without erasing risk:
//   Cargo racks     carry more weight in the caravan (crates and racks appear on the wagon).
//   Medical chest   a daily pool of treatment for the wounded; the second fitting also cures poison and bleeding.
//   Bedrolls        a night's rest also restores stamina and mana, and lifts lingering ailments.
//   Workbench       once a day, mend half the wear on one weapon for one material from the pack.
//   Alchemy table   once a day, a Glowstone from two materials, or a draught that restores half the mana.
//   Supply locker   supplies packed at the guild wait in the caravan: they weigh against its cargo.
// The caravan page of the journal (J) shows the fittings, buys them at the guild and uses them at the caravan.
public static class CaravanWorks
{
    // A first fitting is gold alone; a better one also takes Hollowdeep minerals (spec 158), by MineralDefinition id.
    public sealed class Fitting{public string id,name,text;public int[] prices;public (string mineral,int count)[][] materials;}
    static (string,int)[] M(params (string,int)[] m)=>m;
    public static readonly Fitting[] Fittings=
    {
        new Fitting{id="cargo",name="Cargo racks",text="Room for more in the caravan.",prices=new[]{120,260,480},materials=new[]{M(),M(("copper",3)),M(("hollowsteel",2),("iron",2))}},
        new Fitting{id="medical",name="Medical chest",text="Treat wounds at the caravan, a little each day.",prices=new[]{150,320},materials=new[]{M(),M(("azure",2))}},
        new Fitting{id="rest",name="Bedrolls",text="A night's rest restores stamina and mana and lifts ailments.",prices=new[]{140,300},materials=new[]{M(),M(("copper",2),("deepstone",1))}},
        new Fitting{id="workbench",name="Workbench",text="Mend one weapon a day with a material from the pack.",prices=new[]{220}},
        new Fitting{id="alchemy",name="Alchemy table",text="Brew a Glowstone or a mana draught once a day.",prices=new[]{240}},
        new Fitting{id="supplies",name="Supply locker",text="Pack supplies at the guild; they wait in the caravan.",prices=new[]{90,200},materials=new[]{M(),M(("iron",2))}},
    };
    public static string StorageKey="Dungeon.Caravan";
    public static int Level(string id)=>PlayerPrefs.GetInt(StorageKey+".Level."+id,0);
    public static int Max(string id)=>Fittings.First(f=>f.id==id).prices.Length;
    public static (string mineral,int count)[] NextMaterials(string id){int l=Level(id);var f=Fittings.First(x=>x.id==id);return f.materials!=null && l<f.materials.Length?f.materials[l]:new (string,int)[0];}
    public static string NextCost(string id)=>string.Join(", ",new[]{NextPrice(id)+" g"}.Concat(NextMaterials(id).Select(m=>$"{m.count} {GuildForge.Mineral(m.mineral)?.displayName??m.mineral}")));
    public static int NextPrice(string id){int l=Level(id);var f=Fittings.First(x=>x.id==id);return l<f.prices.Length?f.prices[l]:0;}

    // Capacity of the caravan's cargo, by weight.
    public static float Capacity=>60+35*Level("cargo");
    public static int MedicalPool=>Level("medical")==0?0:Level("medical")==1?40:80;
    public const int SupplySlotsPerLevel=2;
    public static int SupplySlots=>SupplySlotsPerLevel*Level("supplies");

    public static bool Buy(string id,Inventory bag,out string message)
    {
        var f=Fittings.FirstOrDefault(x=>x.id==id);
        if(f==null){message="No such fitting.";return false;}
        if(Level(id)>=f.prices.Length){message=$"{f.name}: already the best there is.";return false;}
        int price=NextPrice(id);
        var need=NextMaterials(id);
        if(!bag){message="No one to pay.";return false;}
        foreach(var (mineral,n) in need)
            if(GuildForge.Have(bag,GuildForge.Mineral(mineral))<n){message=$"{f.name} needs {NextCost(id)}.";return false;}
        if(!bag.SpendGold(price)){message=$"{f.name} costs {price} gold.";return false;}
        // All checked: the minerals go with the gold, in the same step.
        foreach(var (mineral,n) in need)
        {
            var d=GuildForge.Mineral(mineral);int left=n;
            while(left>0){int at=bag.items.FindIndex(i=>i.definition==d && !i.equipped);int k=Mathf.Min(left,bag.items[at].quantity);bag.Remove(at,k);left-=k;}
        }
        PlayerPrefs.SetInt(StorageKey+".Level."+id,Level(id)+1);PlayerPrefs.Save();
        AudioCuePlayer.UI("Fitting",.34f);
        message=$"{f.name} fitted ({Level(id)} of {f.prices.Length}).";return true;
    }
    public static void ResetCaravan()
    {
        foreach(var f in Fittings)PlayerPrefs.DeleteKey(StorageKey+".Level."+f.id);
        foreach(var k in new[]{"Day","Treated","Mended","Brewed","Packed"})PlayerPrefs.DeleteKey(StorageKey+"."+k);
    }

    // --- Daily services ----------------------------------------------------------------------------------------------
    // Each service is used once per expedition day; the day is RunManager's.
    static int Today=>RunManager.Instance?RunManager.Instance.currentDay*1000+RunManager.Instance.cycleNumber:0;
    static void NewDay(){if(PlayerPrefs.GetInt(StorageKey+".Day",-1)!=Today){PlayerPrefs.SetInt(StorageKey+".Day",Today);foreach(var k in new[]{"Treated","Mended","Brewed"})PlayerPrefs.DeleteKey(StorageKey+"."+k);}}
    static int Used(string what){NewDay();return PlayerPrefs.GetInt(StorageKey+"."+what,0);}
    static void Use(string what,int amount=1){NewDay();PlayerPrefs.SetInt(StorageKey+"."+what,Used(what)+amount);}
    public static int TreatmentLeft=>Mathf.Max(0,MedicalPool-Used("Treated"));

    public static bool Treat(Health h,out string message)
    {
        if(Level("medical")==0){message="The caravan has no medical chest.";return false;}
        if(!h || h.IsDead){message="No one to treat.";return false;}
        int missing=h.maxHealth-h.CurrentHealth,left=TreatmentLeft;
        bool cured=false;
        if(Level("medical")>=2 && StatusBearer.Of(h,false) is StatusBearer s){cured=s.Clear(StatusKind.Poisoned)|s.Clear(StatusKind.Bleeding);}
        if(missing<=0 && !cured){message="Nothing to treat.";return false;}
        if(left<=0 && !cured){message="The medical chest is spent for today.";return false;}
        int given=Mathf.Min(missing,left);
        if(given>0){h.RestoreHealth(given);Use("Treated",given);}
        message=$"Treated: {given} health restored"+(cured?", poison and bleeding cured":"")+$". {TreatmentLeft} left today.";
        return true;
    }
    public static bool Mend(Inventory bag,out string message)
    {
        if(Level("workbench")==0){message="The caravan has no workbench.";return false;}
        if(Used("Mended")>0){message="The workbench has been used today.";return false;}
        var weapon=bag?bag.Gear(GearSlot.MainHand):null;
        if(weapon==null || !weapon.definition || weapon.definition.durability<=0 || weapon.wear<=0){message="Nothing in hand needs mending.";return false;}
        var stuff=Material(bag);
        if(stuff==null){message="Mending takes a material from the pack (ore, scrap, marrow).";return false;}
        bag.Remove(bag.items.IndexOf(stuff),1);
        weapon.wear*=.5f;
        Use("Mended");
        message=$"{weapon.definition.displayName} half mended with {stuff.definition.displayName}. The guild's smith mends fully.";
        return true;
    }
    public static bool Brew(Inventory bag,CombatController body,bool draught,out string message)
    {
        if(Level("alchemy")==0){message="The caravan has no alchemy table.";return false;}
        if(Used("Brewed")>0){message="The alchemy table has been used today.";return false;}
        if(draught)
        {
            if(!body){message="No one to drink it.";return false;}
            var one=Material(bag);
            if(one==null){message="A draught takes one material.";return false;}
            bag.Remove(bag.items.IndexOf(one),1);body.RestoreMana(body.MaxMana*.5f);Use("Brewed");
            message="A mana draught: half the mana restored.";return true;
        }
        var glow=Resources.Load<ItemDefinition>("Loadout/Glowstone");
        var mats=bag?bag.items.Where(IsMaterial).ToList():new List<LootItemData>();
        if(mats.Sum(m=>m.quantity)<2 || !glow){message="A Glowstone takes two materials.";return false;}
        var made=glow.Create();
        if(!bag.CanAddItem(made)){message="No room in the pack.";return false;}
        for(int need=2;need>0;){var m=bag.items.First(IsMaterial);int n=Mathf.Min(need,m.quantity);bag.Remove(bag.items.IndexOf(m),n);need-=n;}
        bag.AddItem(made);Use("Brewed");
        message="Brewed a Glowstone.";return true;
    }
    static bool IsMaterial(LootItemData i)=>i!=null && i.definition && (i.definition.category==ItemKind.Material || i.definition.category==ItemKind.Craft) && !SkillShards.IsShard(i);
    static LootItemData Material(Inventory bag)=>bag?bag.items.FirstOrDefault(IsMaterial):null;

    // A night in the caravan with bedrolls.
    public static string Rest(GameObject player)
    {
        int l=Level("rest");
        if(l==0 || !player)return "";
        if(player.GetComponent<CombatController>() is CombatController c)c.RefillReserves();
        int lifted=0;
        if(StatusBearer.Of(player.transform,false) is StatusBearer s)foreach(var k in s.All.ToList())if(l>=2 || k!=StatusKind.Cursed)if(s.Clear(k))lifted++;
        return " Bedrolls: stamina and mana restored"+(lifted>0?$", {lifted} ailment(s) lifted.":".");
    }

    // --- Supplies ----------------------------------------------------------------------------------------------------
    public sealed class Supply{public string id,name,item;public int count,price;}
    public static readonly Supply[] Supplies=
    {
        new Supply{id="torches",name="Spare torches",item="Loadout/Torch",count=2,price=24},
        new Supply{id="glow",name="Glowstone",item="Loadout/Glowstone",count=1,price=30},
        new Supply{id="passage",name="Passage Stone",item="Loadout/PassageStone",count=1,price=110},
    };
    public static List<string> Packed=>PlayerPrefs.GetString(StorageKey+".Packed","").Split('|').Where(s=>s!="").ToList();
    public static bool Pack(string id,Inventory bag,out string message)
    {
        var s=Supplies.FirstOrDefault(x=>x.id==id);
        if(s==null){message="No such supply.";return false;}
        if(Packed.Count>=SupplySlots){message=SupplySlots==0?"The caravan has no supply locker.":"The supply locker is full.";return false;}
        if(!Resources.Load<ItemDefinition>(s.item)){message=s.name+" cannot be had.";return false;}
        if(!bag || !bag.SpendGold(s.price)){message=$"{s.name} costs {s.price} gold.";return false;}
        var list=Packed;list.Add(id);PlayerPrefs.SetString(StorageKey+".Packed",string.Join("|",list));
        message=$"{s.name} packed for the next expedition.";return true;
    }
    // Spent when the caravan is first set up on an expedition: the packed supplies are laid in its cargo.
    public static List<LootItemData> Unpack()
    {
        var got=new List<LootItemData>();
        foreach(var id in Packed)
        {
            var s=Supplies.FirstOrDefault(x=>x.id==id);var def=s!=null?Resources.Load<ItemDefinition>(s.item):null;
            if(def)for(int i=0;i<s.count;i++)got.Add(def.Create());
        }
        PlayerPrefs.DeleteKey(StorageKey+".Packed");
        return got;
    }
}
