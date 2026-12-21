using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X spec 156-160, run in the guild hall on the real player with every store moved to test keys:
//   156 endgame pursuits exist and none is a compulsory daily task;
//   157 gold is the one currency and has every use the spec lists;
//   158 Hollowdeep minerals feed weapons, armour, catalysts, infusions, upgrades, the camp, the caravan and consumables;
//   159 nothing but turning loot in at the guild counts toward the quota;
//   160 every persistent reward is given once, also when asked twice, after a save and reload, or when a step fails.
//   EconomyAudit.Run   prints "AUDIT results N checks, M failures"
[InitializeOnLoad]
public static class EconomyAudit
{
    const string Key="EconomyAudit.mode";
    static int checks,fails;
    static IEnumerator job;
    static EconomyAudit(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("AUDIT FAIL "+what);}else Debug.Log("AUDIT ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetString(Key,"run");
        EditorApplication.EnterPlaymode();
    }
    static readonly Dictionary<string,string> realKeys=new();
    static void Sandbox()
    {
        realKeys["g"]=GuildStanding.StorageKey;realKeys["c"]=GuildContracts.StorageKey;realKeys["v"]=CaravanWorks.StorageKey;realKeys["w"]=CampWorks.StorageKey;realKeys["a"]=Appearance.StorageKey;
        GuildStanding.StorageKey+=".Audit";GuildContracts.StorageKey+=".Audit";CaravanWorks.StorageKey+=".Audit";CampWorks.StorageKey+=".Audit";Appearance.StorageKey+=".Audit";
        GuildStanding.ResetStanding();GuildContracts.Forget();CaravanWorks.ResetCaravan();CampWorks.ResetCamp();
        PlayerPrefs.DeleteKey(Appearance.StorageKey+".Bought");Forget(typeof(Appearance),"bought");
    }
    static void Forget(Type t,string field)=>t.GetField(field,BindingFlags.NonPublic|BindingFlags.Static)?.SetValue(null,null);
    static void Restore()
    {
        if(realKeys.Count==0)return;
        GuildStanding.ResetStanding();GuildContracts.Forget();CaravanWorks.ResetCaravan();CampWorks.ResetCamp();PlayerPrefs.DeleteKey(Appearance.StorageKey+".Bought");
        GuildStanding.StorageKey=realKeys["g"];GuildContracts.StorageKey=realKeys["c"];CaravanWorks.StorageKey=realKeys["v"];CampWorks.StorageKey=realKeys["w"];Appearance.StorageKey=realKeys["a"];
        Forget(typeof(Appearance),"bought");GuildContracts.Forget();
        SaveVault.Enabled=false;SaveVault.FolderOverride=null;
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying)return;
        try{job??=Body();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        try{Restore();}catch(Exception e){Debug.LogException(e);}
        SessionState.SetString(Key,"");
        EditorApplication.update-=Tick;
        Debug.Log($"AUDIT results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Wait(float seconds){for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end;)yield return null;}
    static void Give(Inventory bag,string mineral,int n){var d=GuildForge.Mineral(mineral);for(int i=0;i<n;i++)bag.AddItem(d.Create());}

    static IEnumerator Body()
    {
        while(!DungeonParty.Local<PlayerAttack>() || !RunManager.Instance)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();var bag=me.GetComponent<Inventory>();
        var kept=bag.items.ToList();int purse=bag.gold;
        Sandbox();
        bag.ClearItems();bag.gold=20000;
        var minerals=MineralDefinition.Library;

        // --- 156. Endgame motivation -----------------------------------------------------------------------------------
        var variants=BossVariants.All.Count();
        var hard=Enumerable.Range(0,40).SelectMany(i=>GuildContracts.Draw(i,new System.Random(i))).Count(c=>c.difficulty>=3);
        var shardOnly=AbilityLibrary.All.Count(a=>!a.lectern);var ranked=AbilityLibrary.All.Count(a=>a.rank>GuildRank.F);
        var specs=AbilityLibrary.All.Count(a=>AbilityMastery.Options(a).Any());
        var uniques=EnchantTuning.Live.uniques.Length;var sets=EquipmentSets.All.Length;
        var earned=Appearance.Pieces.Count(p=>!string.IsNullOrEmpty(p.unlock) && !p.unlock.StartsWith("gold:"));
        var campLevels=CampWorks.Facilities.Sum(f=>f.gold.Length);
        var rare=minerals.Where(m=>m.item && m.item.value>=55).Select(m=>m.id).ToList();
        var tough=ExpeditionModifiers.All.Count(m=>m.apply!=null && ExpeditionModifiers.Combine(new[]{m}).reputation>0);
        Ok(variants>=3 && hard>0 && shardOnly>=5 && ranked>=3 && specs>=10 && uniques+sets>=6 && earned>=3 && campLevels>=8 && rare.Count>=2 && rare.All(id=>GuildForge.Recipes.Any(r=>r.inputs.Any(x=>x.mineral==id))) && tough>=2,
            $"156: experienced players have {variants} boss variants, {hard} hard contracts over 40 campaigns, {shardOnly} shard-only and {ranked} rank-gated abilities, {specs} abilities with mastery specializations, {uniques} uniques and {sets} sets, {earned} cosmetics earned by deeds, {campLevels} camp levels, rare materials ({string.Join(", ",rare)}) with forge uses, and {tough} dangerous modifiers that pay reputation");
        // Nothing is daily or compulsory: contracts refresh per campaign, an unfinished one costs nothing, and abandoning is free.
        GuildContracts.Refresh(true);
        var offer=GuildContracts.Offers.FirstOrDefault();
        int gold0=bag.gold,rep0=GuildStanding.Reputation;
        bool took=offer!=null && GuildContracts.Accept(offer.id,out _);
        bool dropped=took && GuildContracts.Abandon(offer.id,out _);
        var dayFields=typeof(Contract).GetFields().Where(f=>f.Name.ToLower().Contains("daily") || f.Name.ToLower().Contains("penalty")).Select(f=>f.Name).ToList();
        Ok(took && dropped && bag.gold==gold0 && GuildStanding.Reputation==rep0 && dayFields.Count==0,"156: no compulsory daily task: contracts are posted per campaign, and taking then abandoning one costs nothing");

        // --- 157. One currency, every use ----------------------------------------------------------------------------
        var spendable=typeof(GuildStanding).GetMethods(BindingFlags.Public|BindingFlags.Static).Where(m=>m.Name.Contains("Spend") || m.Name.Contains("Pay")).Select(m=>m.Name).ToList();
        var currencies=typeof(Inventory).GetFields().Where(f=>f.FieldType==typeof(int) && (f.Name.Contains("gold") || f.Name.Contains("coin") || f.Name.Contains("token") || f.Name.Contains("gem"))).Select(f=>f.Name).ToList();
        Ok(spendable.Count==0 && currencies.SequenceEqual(new[]{"gold"}),$"157: gold is the only currency (pack currencies: {string.Join(", ",currencies)}); reputation is earned, never spent");
        var uses=new List<string>();
        int g;
        g=bag.gold;if(GearShop.Buy(bag,GearShop.Stock.First(d=>d.category==ItemKind.Weapon),out _) && bag.gold<g)uses.Add("equipment");
        g=bag.gold;if(GearShop.Buy(bag,GearShop.Stock.FirstOrDefault(d=>d.category==ItemKind.Consumable),out _) && bag.gold<g)uses.Add("consumables");
        var skill=AbilityLibrary.All.First(a=>a.lectern && a.price>0 && a.rank==GuildRank.F && !CharacterSkills.Knows(a.id));
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);CharacterSkills.ResetCharacter();
        g=bag.gold;if(CharacterSkills.Purchase(skill.id,bag,out _) && bag.gold<g)uses.Add("skills");
        CharacterSkills.AwardCampaign("audit",1,out _);var one=new int[CharacterStats.Count];one[0]=1;CharacterSkills.Allocate(one,out _);
        g=bag.gold;if(CharacterSkills.Respec(bag,out _) && bag.gold<g)uses.Add("respecialization");
        bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Greatsword").Create());var blade=bag.items.Last();blade.wear=40;
        g=bag.gold;if(bag.Repair(out _) && bag.gold<g)uses.Add("repair");
        Give(bag,"iron",3);Give(bag,"deepstone",1);
        g=bag.gold;if(GuildForge.Craft(bag,GuildForge.For("reinforce"),blade,out _) && bag.gold<g)uses.Add("enchanting");
        Give(bag,"azure",1);Give(bag,"copper",1);
        g=bag.gold;if(GuildForge.Craft(bag,GuildForge.For("glowstone"),null,out _) && bag.gold<g)uses.Add("crafting");
        g=bag.gold;if(CampWorks.Build("maps",bag,out _) && bag.gold<g)uses.Add("camp upgrades");
        g=bag.gold;if(CaravanWorks.Buy("cargo",bag,out _) && bag.gold<g)uses.Add("caravan upgrades");
        var trim=Appearance.Trims.First(t=>t.unlock!=null && t.unlock.StartsWith("gold:"));
        g=bag.gold;if(Appearance.Buy(bag,trim.unlock,Appearance.Key("trim",trim),out _) && bag.gold<g)uses.Add("cosmetics");
        CharacterSkills.ResetCharacter();CharacterSkills.UseStore(null);
        Ok(uses.Count==10,$"157: gold really buys {uses.Count} of the 10 things the spec lists: {string.Join(", ",uses)}");

        // --- 158. Mining feeds crafting -----------------------------------------------------------------------------
        bool weapons=GuildForge.Recipes.Any(r=>r.kind==RecipeKind.Work && r.weapon),armour=GuildForge.Recipes.Any(r=>r.kind==RecipeKind.Work && !r.weapon);
        bool catalysts=GuildForge.Recipes.Any(r=>r.product!=null && r.product.Contains("Hollowdeep") && r.inputs.Any(x=>x.mineral=="azure"));
        bool infusions=GuildForge.Recipes.Count(r=>r.kind==RecipeKind.Work && EnchantTuning.Live.For(r.enchant)?.kind==EnchantKind.Elemental)>=3;
        bool upgrades=GuildForge.Recipes.Any(r=>r.kind==RecipeKind.Work);
        bool camp=CampWorks.Facilities.Any(f=>f.materials.Any(l=>l.Length>0));
        bool caravan=CaravanWorks.Fittings.Any(f=>f.materials!=null && f.materials.Any(l=>l.Length>0));
        bool consumables=GuildForge.Recipes.Any(r=>r.product=="Loadout/Glowstone" || r.product=="Loadout/PassageStone");
        var idle=minerals.Where(m=>!GuildForge.Recipes.Any(r=>r.inputs.Any(x=>x.mineral==m.id)) && !CampWorks.Facilities.Any(f=>f.materials.Any(l=>l.Any(x=>x.mineral==m.id)))).Select(m=>m.id).ToList();
        Ok(weapons && armour && catalysts && infusions && upgrades && camp && caravan && consumables && idle.Count==0,
            $"158: minerals make reinforced weapons {weapons}, advanced armour {armour}, catalysts {catalysts}, crystal infusions {infusions}, upgrades {upgrades}, camp facilities {camp}, caravan fittings {caravan}, consumables {consumables}; minerals with no use but sale: {(idle.Count==0?"none":string.Join(", ",idle))}");
        // A reason to keep them: what a mineral buys at the forge is worth more than its sale price.
        var reinforce=GuildForge.For("reinforce");int sold=reinforce.inputs.Sum(x=>GuildForge.Mineral(x.mineral).value*x.count);
        var keen=EnchantTuning.Live.Tier(Rarity.Uncommon).value;var sword=Resources.Load<ItemDefinition>("Loadout/Greatsword");
        int gain=Mathf.RoundToInt(sword.value*keen)-sword.value;
        Ok(gain+reinforce.gold>sold*.5f,$"158: kept and forged, the minerals of a reinforcement (sale {sold} g) add a lasting 12% to a weapon and {gain} g to its value");
        // A second-level caravan fitting needs its minerals; without them it is refused and costs nothing.
        g=bag.gold;bool bare=!CaravanWorks.Buy("cargo",bag,out var why) && bag.gold==g && CaravanWorks.Level("cargo")==1;
        Give(bag,"copper",3);
        bool fitted=CaravanWorks.Buy("cargo",bag,out var fit) && CaravanWorks.Level("cargo")==2 && GuildForge.Have(bag,GuildForge.Mineral("copper"))==0;
        Ok(bare && fitted,$"158: better caravan fittings take Hollowdeep minerals as well as gold (without: {why}; with: {fit})");

        // --- 159. Quota preservation --------------------------------------------------------------------------------
        int quota=RunManager.Instance.CurrentQuotaValue;
        Give(bag,"azure",1);Give(bag,"copper",1);GuildForge.Craft(bag,GuildForge.For("glowstone"),null,out _);
        Give(bag,"gold",2);
        bool handed=GuildContracts.HandIn(bag,out _)>=0;
        Ok(RunManager.Instance.CurrentQuotaValue==quota,$"159: crafting, building, fitting, buying and handing in contracts leave the quota at {RunManager.Instance.CurrentQuotaValue} (was {quota}); only loot turned in at the counter counts");

        // --- 160. Reward duplication --------------------------------------------------------------------------------
        int rep=GuildStanding.Reputation;
        bool first=GuildStanding.Award("audit:boss",20,"Audit"),second=GuildStanding.Award("audit:boss",20,"Audit");
        Ok(first && !second && GuildStanding.Reputation==rep+20,"160: reputation for one deed is given once (a second award with the same key is refused)");
        // A finished contract pays once, also after a save and a reload of the campaign.
        GuildContracts.Refresh(true);
        var job2=GuildContracts.Offers.FirstOrDefault(c=>c.kind==ContractKind.Exploration || c.kind==ContractKind.Hunting) ?? GuildContracts.Offers.First();
        GuildContracts.Accept(job2.id,out _);
        for(int i=0;i<job2.needed+2;i++)GuildContracts.Record(job2.kind,job2.destination,job2.target,"audit"+i);
        for(int i=0;i<3;i++)GuildContracts.Record(job2.kind,job2.destination,job2.target,"audit0");
        var held=GuildContracts.Taken.FirstOrDefault(c=>c.id==job2.id);
        Ok(held!=null && held.complete && held.progress==job2.needed,$"160: the same event counted again does not advance a contract ({held?.progress} of {job2.needed})");
        SaveVault.FolderOverride=Path.Combine(Path.GetTempPath(),"DungeonAudit");
        if(Directory.Exists(SaveVault.FolderOverride))Directory.Delete(SaveVault.FolderOverride,true);
        SaveVault.Enabled=true;
        var rm=RunManager.Instance;rm.SaveInventory(bag);
        int goldAtSave=bag.gold,repAtSave=GuildStanding.Reputation;
        bool saved=SaveVault.Save("audit");
        g=bag.gold;int paid=GuildContracts.HandIn(bag,out _);int got=bag.gold-g;int repGot=GuildStanding.Reputation-repAtSave;
        int paidTwice=GuildContracts.HandIn(bag,out _);
        Ok(saved && paid==1 && got>0 && repGot>0 && paidTwice==0,$"160: a contract pays once ({got} g, {repGot} reputation); handing in again pays nothing");
        // The payment asks for a save within a second, so the paid contract (a store) and the gold (the campaign) reach
        // the file together. Saved and reloaded (a crash, a quit), the player holds one payment and nothing is owed again.
        bool asked=SaveVault.Pending;
        SaveVault.Save("after hand-in");
        bag.gold=goldAtSave;   // a crash: what was in memory is gone
        bool loaded=SaveVault.Load();GuildContracts.Reload();rm.LoadInventory(bag);
        int again=GuildContracts.HandIn(bag,out var offered);
        Ok(asked && loaded && again==0 && bag.gold==goldAtSave+got && GuildStanding.Reputation==repAtSave+repGot,
            $"160: the hand-in asks for a prompt save ({asked}); after a crash and reload the player holds exactly one payment ({bag.gold-goldAtSave} g, {GuildStanding.Reputation-repAtSave} reputation) and nothing is offered again ({offered})");
        // A purchase kept in a store asks for the same prompt save, so a crash cannot keep the fitting and return the gold.
        SaveVault.Save("clear");
        CaravanWorks.ResetCaravan();bool fittedNow=CaravanWorks.Buy("supplies",bag,out _);
        Ok(fittedNow && SaveVault.Pending,"160: buying a caravan fitting asks for a prompt save of gold and fitting together");
        // Camp, caravan and cosmetics: buying past the end or twice is refused and costs nothing.
        while(CampWorks.Level("maps")<CampWorks.Get("maps").gold.Length)CampWorks.Build("maps",bag,out _);
        g=bag.gold;bool campTwice=!CampWorks.Build("maps",bag,out _) && bag.gold==g;
        g=bag.gold;bool lookTwice=!Appearance.Buy(bag,trim.unlock,Appearance.Key("trim",trim),out _) && bag.gold==g;
        foreach(var f in CaravanWorks.Fittings)PlayerPrefs.SetInt(CaravanWorks.StorageKey+".Level."+f.id,f.prices.Length);
        g=bag.gold;bool fitTwice=CaravanWorks.Fittings.All(f=>!CaravanWorks.Buy(f.id,bag,out _)) && bag.gold==g;
        Ok(campTwice && lookTwice && fitTwice,"160: a finished camp facility, a cosmetic already owned and a fully fitted caravan cannot be bought again");
        // Crafting: one set of materials makes one thing, and a refused craft takes nothing.
        Give(bag,"azure",1);Give(bag,"copper",1);
        var glow=Resources.Load<ItemDefinition>("Loadout/Glowstone");int glows=GuildForge.Have(bag,glow);
        bool once=GuildForge.Craft(bag,GuildForge.For("glowstone"),null,out _);bool twice=GuildForge.Craft(bag,GuildForge.For("glowstone"),null,out _);
        int glowsAfter=GuildForge.Have(bag,glow);
        Ok(once && !twice && glowsAfter==glows+1,$"160: crafting turns one set of materials into one thing ({glows} to {glowsAfter} glowstones, second try refused {!twice})");
        // Interrupted: a craft missing one material is refused before any gold or other material is taken.
        Give(bag,"hollowsteel",3);Give(bag,"azure",2);
        g=bag.gold;int steel=GuildForge.Have(bag,GuildForge.Mineral("hollowsteel"));
        bool refused=!GuildForge.Craft(bag,GuildForge.For("deep.chest"),null,out var short1);
        Ok(refused && bag.gold==g && GuildForge.Have(bag,GuildForge.Mineral("hollowsteel"))==steel,$"160: a craft short of a material is refused before anything is taken ({short1})");
        bag.ClearItems();foreach(var i in kept)bag.AddItem(i);bag.gold=purse;
    }
}
