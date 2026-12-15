using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 25: caravan fittings and logistics, at the dungeon caravan.
//   -executeMethod CaravanCheck.Run   prints "CARAVAN results N checks, M failures"
[InitializeOnLoad]
public static class CaravanCheck
{
    const string Key="Dungeon.CaravanCheck";
    static int checks,fails;
    static IEnumerator job;
    static CaravanCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("CARAVAN FAIL "+what);}else Debug.Log("CARAVAN ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        checks=fails=0;
        CaravanWorks.ResetCaravan();
        // Buying: gold spent, one step at a time, never past the last.
        var holder=new GameObject("purse");var bag=holder.AddComponent<Inventory>();bag.gold=5000;
        bool bought=CaravanWorks.Buy("cargo",bag,out _) && CaravanWorks.Level("cargo")==1 && bag.gold==5000-120;
        // The better fittings also take Hollowdeep minerals: a pack with plenty of each.
        foreach(var m in MineralDefinition.Library)for(int k=0;k<6;k++)bag.items.Add(m.item.Create());
        bool refusedBare=false;{var bare=new GameObject("bare").AddComponent<Inventory>();bare.gold=5000;CaravanWorks.Buy("medical",bare,out _);refusedBare=!CaravanWorks.Buy("medical",bare,out var why) && why.Contains("Azure") && bare.gold==5000-150;CaravanWorks.ResetCaravan();UnityEngine.Object.DestroyImmediate(bare.gameObject);CaravanWorks.Buy("cargo",bag,out _);}
        Ok(refusedBare,"a second-level fitting without its minerals is refused and takes no gold");
        foreach(var f in CaravanWorks.Fittings)while(CaravanWorks.Level(f.id)<f.prices.Length)CaravanWorks.Buy(f.id,bag,out _);
        bool refusedTop=!CaravanWorks.Buy("cargo",bag,out var top);Ok(bought && refusedTop && CaravanWorks.Level("cargo")==3,$"fittings are bought with gold one step at a time and stop at the last ({top})");
        Ok(CaravanWorks.Capacity==60+35*3 && CaravanWorks.Capacity<200,$"cargo racks raise the caravan's capacity to {CaravanWorks.Capacity}, not without limit");
        bag.gold=0;
        Ok(!CaravanWorks.Pack("torches",bag,out var poor),$"supplies cost gold ({poor})");
        bag.gold=500;
        bool packed=CaravanWorks.Pack("torches",bag,out _) & CaravanWorks.Pack("glow",bag,out _) & CaravanWorks.Pack("glow",bag,out _) & CaravanWorks.Pack("torches",bag,out _);
        bool locked=Refuse("glow",bag,out var full);
        Ok(packed && locked,
            $"the supply locker holds {CaravanWorks.SupplySlots} and no more ({full})");
        UnityEngine.Object.DestroyImmediate(holder);
        // Down to one cargo rack for the trial below, so the limit can be reached.
        PlayerPrefs.SetInt(CaravanWorks.StorageKey+".Level.cargo",1);PlayerPrefs.Save();
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        SessionState.SetInt("CaravanCheck.Checks",checks);SessionState.SetInt("CaravanCheck.Fails",fails);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){checks=SessionState.GetInt("CaravanCheck.Checks",0);fails=SessionState.GetInt("CaravanCheck.Fails",0);}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        CaravanWorks.ResetCaravan();
        SessionState.SetBool(Key,false);SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"CARAVAN results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static bool Refuse(string id,Inventory bag,out string said)=>!CaravanWorks.Pack(id,bag,out said);
    static IEnumerable<object> Wait(float seconds){for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>() || !UnityEngine.Object.FindAnyObjectByType<CaravanZone>())yield return null;
        foreach(var _ in Wait(2))yield return null;
        var zone=UnityEngine.Object.FindAnyObjectByType<CaravanZone>();
        var me=DungeonParty.Local<PlayerAttack>();
        var bag=me.GetComponent<Inventory>();var hp=me.GetComponent<Health>();var body=me.GetComponent<CombatController>();
        Ok(CaravanZone.Unpacked==6 && CaravanWorks.Packed.Count==0,$"the packed supplies are waiting in the caravan on the first day ({CaravanZone.Unpacked} items) and the locker is emptied");
        Ok(zone.RackCount==1 && zone.GetComponentsInChildren<Transform>().Count(t=>t.name=="Crate")==3,"one cargo rack of crates stands on the wagon");
        // Capacity: heavy bones until the caravan will take no more.
        var bone=Resources.Load<ItemDefinition>("Hunt/Bone");var claw=Resources.Load<ItemDefinition>("Hunt/Claw");
        var b=zone.GetComponent<Collider>().bounds;
        for(int i=0;i<16 && CaravanZone.Refused==0;i++)
        {
            var o=UnityEngine.Object.Instantiate(bone.worldPrefab,b.center+Vector3.up*.6f+new Vector3((i%4-1.5f)*.5f,0,(i/4-1.5f)*.5f),Quaternion.identity);
            o.GetComponent<LootItem>().SetData(bone.Create());
            foreach(var _ in Wait(.3f))yield return null;
        }
        Ok(CaravanZone.Refused>0 && zone.CargoWeight<=CaravanWorks.Capacity+.01f,$"the caravan refuses what it has no room for ({zone.CargoWeight:0}/{CaravanWorks.Capacity:0} weight)");
        // Treatment.
        hp.ConfigureState(100,40,false);
        Ok(CaravanWorks.Treat(hp,out var treat) && hp.CurrentHealth==100 && CaravanWorks.TreatmentLeft==20,$"the medical chest treats the wounded from a daily pool ({treat})");
        hp.ConfigureState(100,40,false);
        CaravanWorks.Treat(hp,out _);
        Ok(hp.CurrentHealth==60 && CaravanWorks.TreatmentLeft==0 && !CaravanWorks.Treat(hp,out _),"and the pool runs out: the rest waits for the next day");
        // Workbench and alchemy, each once a day, each for materials.
        Debug.Log($"CARAVAN note pack before: {bag.items.Count} items, weight {bag.items.Sum(i=>i.TotalWeight):0.#} of {bag.MaxWeight}");
        bag.items.Clear();
        var weapon=bag.Gear(GearSlot.MainHand);
        if(weapon==null || weapon.definition.durability<=0){if(weapon!=null)weapon.equipped=false;var sword=Resources.Load<ItemDefinition>("Loadout/Dagger");if(sword){bag.AddItem(sword.Create());weapon=bag.items.Find(i=>i.definition==sword);weapon.equipped=true;}}
        bool mended=false;string mend="no weapon in hand";
        if(weapon!=null && weapon.definition.durability>0)
        {
            weapon.wear=weapon.definition.durability*.6f;float before=weapon.wear;
            Ok(!CaravanWorks.Mend(bag,out var noStuff),$"mending needs a material ({noStuff})");
            bag.AddItem(claw.Create());
            mended=CaravanWorks.Mend(bag,out mend) && Mathf.Approximately(weapon.wear,before*.5f) && !bag.items.Any(i=>i.definition==claw) && !CaravanWorks.Mend(bag,out _);
        }
        Ok(mended,$"the workbench half mends the weapon in hand for one material, once a day ({mend})");
        bag.AddItem(claw.Create());bag.AddItem(claw.Create());
        int glows=bag.items.Count(i=>i.definition && i.definition.name=="Glowstone");
        Ok(CaravanWorks.Brew(bag,body,false,out var brew) && bag.items.Count(i=>i.definition && i.definition.name=="Glowstone")==glows+1 && !CaravanWorks.Brew(bag,body,true,out _),$"the alchemy table makes a Glowstone from two materials, once a day ({brew})");
        // A night with bedrolls.
        body.SpendMana(body.Mana);
        StatusBearer.Apply(me,StatusKind.Poisoned);
        RunManager.Instance.StayOvernightAtCaravan();
        foreach(var _ in Wait(1.5f))yield return null;
        me=DungeonParty.Local<PlayerAttack>();body=me.GetComponent<CombatController>();
        Ok(body.Mana>=body.MaxMana-1 && !(StatusBearer.Of(me,false)?.Has(StatusKind.Poisoned)??false) && RunManager.Instance.CycleSummary.Contains("Bedrolls"),
            $"a night on bedrolls restores mana and lifts poison ({body.Mana:0}/{body.MaxMana:0})");
        Ok(CaravanWorks.TreatmentLeft==CaravanWorks.MedicalPool,"a new day refills the medical chest");
    }
}
