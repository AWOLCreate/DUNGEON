using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 24 (sections 111-120): camp facilities, built at the camp with gold and Hollowdeep materials.
//   -executeMethod CampWorksCheck.Run   prints "CAMP results N checks, M failures"
[InitializeOnLoad]
public static class CampWorksCheck
{
    const string Key="Dungeon.CampWorksCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static CampWorksCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("CAMP FAIL "+what);}else Debug.Log("CAMP ok "+what);}
    static readonly Dictionary<string,string> was=new();
    static void Keys(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){was[name]=get();set("Dungeon.CampTest."+name);}else if(was.TryGetValue(name,out var v))set(v);}
        K("Camp",()=>CampWorks.StorageKey,v=>{CampWorks.StorageKey=v;CampWorks.Reload();});
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Bosses",()=>BossVariants.StorageKey,v=>BossVariants.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>{ExpeditionJournal.StorageKey=v;ExpeditionJournal.ResetJournal();});
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){Keys(true);CampWorks.ResetCamp();CampWorks.Reload();GuildStanding.ResetStanding();BossVariants.Records.Forget();}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        CampWorks.ResetCamp();GuildStanding.ResetStanding();BossVariants.Records.Forget();ExpeditionJournal.ResetJournal();
        Keys(false);
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"CAMP results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static int Has(Inventory bag,ItemDefinition d)=>bag.items.Where(i=>i.definition==d).Sum(i=>i.quantity);
    static void Give(Inventory bag,string mineral,int n){var it=CampWorks.Mineral(mineral).Create(n);bag.AddItem(it);}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>!(!CampHub.Current || !DungeonParty.Local<PlayerAttack>()),90f))yield return null;
        foreach(var _ in Wait(1))yield return null;
        var bag=DungeonParty.Local<Inventory>();
        Ok(bag && CampHub.Current,"at the camp with a pack");
        Ok(CampWorks.Facilities.Length==7 && CampWorks.Facilities.All(f=>f.gold.Length==f.materials.Length && f.gold.Length==f.rank.Length),"seven facilities, each with a cost, materials and a rank per level");
        // ---- Building ----
        bag.gold=0;
        Ok(!CampWorks.Build("training",bag,out var m) && m.Contains("Copper"),$"building needs its materials ({m})");
        Give(bag,"copper",5);
        Ok(!CampWorks.Build("training",bag,out m) && m.Contains("gold") && Has(bag,CampWorks.Mineral("copper"))==5,$"and its gold, taking nothing when refused ({m})");
        bag.gold=1000;
        Ok(!CampWorks.Build("laboratory",bag,out m) && m.Contains("rank"),$"some facilities wait for guild rank ({m})");
        Ok(CampWorks.Build("training",bag,out m) && bag.gold==850 && Has(bag,CampWorks.Mineral("copper"))==2 && CampWorks.Level("training")==1,$"built: gold and materials spent ({m})");
        Ok(GameObject.Find("Camp facilities") && CampWorks.Pieces==1,"the camp shows the new structure");
        // ---- Training grounds ----
        var tribes=Enumerable.Range(0,5).Select(i=>CampWorks.Partners(CampHub.Partners)[i]).ToArray();
        Ok(tribes.Contains(Tribe.Crystalback) && tribes.Contains(Tribe.Burrower) && Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Crystalback"),"the training grounds bring partners from the deep");
        // ---- Medical tent, laboratory, warehouse ----
        Ok(Mathf.Approximately(CampWorks.CampRecovery(.4f),.4f),"camp recovery unchanged without a tent");
        Give(bag,"copper",2);CampWorks.Build("medical",bag,out m);
        Ok(Mathf.Approximately(CampWorks.CampRecovery(.4f),.55f) && CampWorks.CampRecovery(.8f)<=.85f,"the medical tent improves recovery, never to a full reset");
        PlayerPrefs.SetInt(GuildStanding.StorageKey+".Reputation",100);
        Give(bag,"azure",3);Give(bag,"ember",1);
        int before=AbilityMastery.RespecPrice;
        Ok(CampWorks.Build("laboratory",bag,out m) && AbilityMastery.RespecPrice==before/2,$"the laboratory halves the price of changing specialization ({before} to {AbilityMastery.RespecPrice})");
        Ok(CampWorks.Build("warehouse",bag,out m) && CampWorks.WarehouseSlots==12,$"the warehouse holds 12 ({m})");
        Give(bag,"copper",4);
        int copper=Has(bag,CampWorks.Mineral("copper"));
        int at=bag.items.FindIndex(i=>i.definition==CampWorks.Mineral("copper"));
        Ok(CampWorks.Deposit(bag,at,out m) && Has(bag,CampWorks.Mineral("copper"))==0 && CampWorks.Warehouse.Sum(s=>s.quantity)==copper,$"stored: the pack loses what the warehouse gains ({m})");
        var worn=bag.items.FindIndex(i=>i.equipped);
        if(worn>=0)Ok(!CampWorks.Deposit(bag,worn,out m),$"worn gear must come off first ({m})");
        CampWorks.Reload();
        Ok(CampWorks.Warehouse.Sum(s=>s.quantity)==copper,"the warehouse keeps it between sessions");
        Ok(CampWorks.Withdraw(bag,0,out m) && Has(bag,CampWorks.Mineral("copper"))==copper && CampWorks.Warehouse.Count==0,$"taken back: nothing copied either way ({m})");
        Ok(!CampWorks.Withdraw(bag,0,out m),"an empty warehouse gives nothing");
        // ---- Trophy hall and map archive ----
        BossVariants.Records.Defeated("kista",BossVariants.Get("cursed"),0,0);
        Give(bag,"gold",1);
        Ok(CampWorks.Build("trophies",bag,out m) && CampWorks.Trophies().Count()==2 && Has(bag,CampWorks.Mineral("gold"))==0,$"the trophy hall shows a felled boss and its variant ({string.Join("; ",CampWorks.Trophies())})");
        CampWorks.Build("maps",bag,out m);
        var maps=CampWorks.Maps().ToList();
        Ok(maps.Count>=2 && maps.All(x=>x.Contains("not yet visited")),$"the map archive lists charted places without what has not been explored ({string.Join("; ",maps)})");
        // ---- Workshop and ownership ----
        Give(bag,"alloy",2);bag.gold+=500;
        Ok(CampWorks.Build("workshop",bag,out m),$"the workshop ({m})");
        Ok(SaveVault.Stores().Any(s=>s.key==CampWorks.StorageKey+".Level.workshop") && SaveVault.Stores().Any(s=>s.key==CampWorks.StorageKey+".Stored"),"the settlement is part of the campaign save");
        Ok(!CampWorks.Build("trophies",bag,out m) && m.Contains("complete"),"a finished facility cannot be bought twice");
        Ok(CampWorks.Pieces==CampWorks.Facilities.Sum(f=>CampWorks.Level(f.id)),$"every level stands at the camp ({CampWorks.Pieces} pieces)");
        // ---- A sparring partner from the deep answers the bell ----
        var hub=CampHub.Current;
        for(int i=0;i<8 && hub.Next!=Tribe.Crystalback;i++)typeof(CampHub).GetField("round",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)?.SetValue(hub,i);
        Ok(hub.Next==Tribe.Crystalback,"the bell can call a Crystalback");
    }
}
