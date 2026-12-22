using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// The older death rule (DeathRules.everything off), which the high-stakes wager belongs to; DeathCheck covers the rule in force.
// Build queue item 1, loot risk on death, in play: the toggle is at the expedition table and off by default; an
// expedition set out with it loses the carried pack on a solo death (listed under Lost on the death screen), also when
// the game is closed on the death screen; worn gear and caravan cargo stay; the next expedition without it keeps the
// pack again; and a pack carried out alive is valued up once. Saves go to a scratch folder.
//   -executeMethod StakesCheck.Run   prints "STAKES results N checks, M failures"
[InitializeOnLoad]
public static class StakesCheck
{
    const string Key="Dungeon.StakesCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string folder;static bool wasEnabled;
    static StakesCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("STAKES FAIL "+what);}else Debug.Log("STAKES ok "+what);}
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static T Get<T>(object o,string f)=>(T)o.GetType().GetField(f,Any).GetValue(o);
    static void Set(object o,string f,object v)=>o.GetType().GetField(f,Any).SetValue(o,v);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var table=File.ReadAllText("Assets/Scripts/ExpeditionTable.cs");
        Ok(table.Contains("HighStakesChosen") && table.Contains("HighStakesTerms"),"the expedition table has the high-stakes row");
        Ok(RunManager.HighStakesTerms.Contains("pack") && RunManager.HighStakesTerms.Contains("35%"),"and says what it risks and pays before setting out: "+RunManager.HighStakesTerms);
        SessionState.SetInt("StakesCheck.Count",count);SessionState.SetInt("StakesCheck.Errors",errors);
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null)
        {
            count=SessionState.GetInt("StakesCheck.Count",0);errors=SessionState.GetInt("StakesCheck.Errors",0);
            folder=Path.Combine(Path.GetTempPath(),"DungeonStakesCheck");if(Directory.Exists(folder))Directory.Delete(folder,true);Directory.CreateDirectory(folder);
            SaveVault.FolderOverride=folder;wasEnabled=SaveVault.Enabled;SaveVault.Enabled=true;
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SaveVault.FolderOverride=null;SaveVault.Enabled=wasEnabled;DeathRules.everything=true;DeathRules.Reset();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"STAKES results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static Inventory Bag=>DungeonParty.Local<Inventory>();
    static bool In(string scene)=>SceneManager.GetActiveScene().name==scene && DungeonParty.Local<Health>() && !LoadingVeil.Busy;
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var rm=RunManager.Instance;
        Ok(rm && RunManager.Solo && Bag,"a solo player at camp");
        rm.HighStakesChosen=true;
        Ok(!rm.HighStakesChosen && !RunManager.HighStakesOffered,"with everything lost on every death, the wager is not offered");
        DeathRules.everything=false;DeathRules.Reset();
        Ok(!rm.HighStakesChosen && !rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept,"high stakes is off unless chosen, and the pack is kept by default");

        // ---- An expedition with high stakes, lost on a death the game is closed on. ----
        rm.currentDay=1;
        Bag.items.Add(new LootItemData("Stakes gem",40,.1f));
        rm.HighStakesChosen=true;
        Ok(rm.HighStakesChosen,"the table's toggle takes the choice");
        rm.GoToDungeon();
        foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        Ok(rm.HighStakesLive && !rm.HighStakesChosen && DeathRules.carriedLoot==OnDeath.Lost,"the expedition set out with high stakes (the choice goes back to off for the next)");
        var carried=Bag.items.Count(i=>i!=null && !i.equipped);var worn=Bag.items.Count(i=>i!=null && i.equipped);
        Ok(carried>0 && Bag.items.Any(i=>i!=null && i.itemName=="Stakes gem"),$"carrying loot into the dungeon ({carried} carried, {worn} worn)");
        var card=LootLostCard.From(Bag,null,"");
        Ok(card.things==Bag.items.Where(i=>i!=null && !i.equipped).Sum(i=>i.quantity) && (worn==0 || card.kept.Contains("what you wear")),$"the death screen lists the carried pack ({card.things} things; {card.kept})");
        var life=DungeonParty.Local<Health>();
        life.Invulnerable=false;life.TakeDamage(99999);
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null;
        Ok(DeathScreen.Showing && rm.SoloDeathPending,"a solo death brings up the death screen");
        foreach(var o in Card(carried,worn))yield return o;
        var saved=File.Exists(SaveVault.MainPath)?File.ReadAllText(SaveVault.MainPath):"";
        Ok(saved.Contains("highStakesLive\\\":true") || saved.Contains("\"highStakesLive\":true"),"the save already holds the high-stakes expedition");
        // Closed on the death screen: statics are gone at the next start, the save's flag is not.
        DeathRules.Reset();
        SceneManager.LoadScene("CampScene");
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var items=Get<List<LootItemData>>(rm,"savedItems");
        Ok(!rm.SoloDeathPending && !items.Any(i=>i!=null && !i.equipped),$"the pack is lost even though the game closed on the death screen ({items.Count(i=>i!=null && !i.equipped)} carried left)");
        Ok(items.Count(i=>i!=null && i.equipped)==worn && Bag.items.Count(i=>i!=null && i.equipped)==worn,$"worn gear is kept ({worn})");
        Ok(rm.RecentCampReturnSummary.Contains("carried item") && rm.RecentCampReturnSummary.Contains("High stakes"),"camp says what was lost: "+rm.RecentCampReturnSummary);
        Ok(!rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept,"the expedition's rule ends with it");

        // ---- A high-stakes death confirmed on the death screen, as a player usually leaves it. ----
        rm.currentDay=1;
        Bag.items.Add(new LootItemData("Second gem",25,.1f));
        // A full pack: more kinds than the card has lines for, stacks of one thing, and a long name.
        foreach(var (n,v,q) in new[]{("Kingwood reliquary of the drowned chancellor, sealed",620,1),("Gold idol",310,1),("Silver chalice",140,2),("Hound pelt",22,5),("Bone charm",9,3),("Old coin",2,20),("Cracked cup",0,1)})
            Bag.items.Add(new LootItemData(n,v,.1f){quantity=q});
        rm.HighStakesChosen=true;
        rm.GoToDungeon();
        foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        life=DungeonParty.Local<Health>();
        life.Invulnerable=false;life.TakeDamage(99999);
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null;
        foreach(var o in Card(Bag.items.Count(i=>i!=null && !i.equipped),Bag.items.Count(i=>i!=null && i.equipped),true))yield return o;
        foreach(var _ in Wait(DeathScreen.Delay+.2f))yield return null;
        DeathScreen.Confirm();
        Ok(DeathScreen.Recap==null,"the card closes with the death screen");
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        items=Get<List<LootItemData>>(rm,"savedItems");
        Ok(!items.Any(i=>i!=null && !i.equipped) && !Bag.items.Any(i=>i!=null && !i.equipped),$"confirmed on the death screen, the pack is lost too ({Bag.items.Count(i=>i!=null && !i.equipped)} carried at camp)");
        Ok(!rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept,"and the rule ends with that expedition");
        // The rule reaches only the pack: the caravan's cargo is a list of its own, untouched by a death.
        var cargo=Get<List<LootItemData>>(rm,"savedCaravanCargo");
        var ingot=new LootItemData("Cargo ingot",30,1);cargo.Add(ingot);
        items.Add(new LootItemData("Pack ingot",30,1));
        Set(rm,"highStakesLive",true);Set(rm,"soloDeathPending",true);
        typeof(RunManager).GetMethod("ApplyPendingSoloDeath",Any).Invoke(rm,null);
        Ok(cargo.Contains(ingot) && !items.Any(i=>i!=null && i.itemName=="Pack ingot"),"loot already loaded into the caravan's cargo stays safe");
        cargo.Remove(ingot);rm.currentDay=1;

        // ---- The next expedition without it keeps the pack. ----
        rm.currentDay=1;
        Bag.items.Add(new LootItemData("Plain gem",40,.1f));
        rm.GoToDungeon();
        foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        card=LootLostCard.From(Bag,null,"");
        Ok(!rm.HighStakesLive && DeathRules.carriedLoot==OnDeath.Kept && card.things==0 && card.kept.Contains("what you carry"),$"an expedition without it keeps loot again ({card.kept})");
        rm.GoToCamp();
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var gem=Bag.items.FirstOrDefault(i=>i!=null && i.itemName=="Plain gem");
        Ok(gem!=null && gem.value==40 && !gem.staked,"and pays nothing extra");

        // ---- High stakes, carried out alive: valued up once. ----
        for(int run=0;run<2;run++)
        {
            rm.currentDay=1;rm.HighStakesChosen=true;
            rm.GoToDungeon();
            foreach(var _ in TrialWait.RealUntil(()=>In("DungeonScene"),120f))yield return null;
            foreach(var _ in Wait(2))yield return null;
            rm.GoToCamp();
            foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
            foreach(var _ in Wait(1.5f))yield return null;
            gem=Bag.items.FirstOrDefault(i=>i!=null && i.itemName=="Plain gem");
            if(run==0)Ok(gem!=null && gem.value==54 && gem.staked && rm.RecentCampReturnSummary.Contains("High stakes paid"),$"carried out alive, the pack is worth 35% more ({gem?.value}; {rm.RecentCampReturnSummary})");
            else Ok(gem!=null && gem.value==54,$"but only once per thing carried ({gem?.value})");
        }
        Ok(DeathRules.carriedLoot==OnDeath.Kept && !rm.HighStakesLive,"and the rules are back to the default afterwards");
    }
    // ---- Build queue follow-up (December 21, 2026): the loot-lost card on a high-stakes death. ----
    static readonly Vector2Int[] Sizes={new(1920,1080),new(2560,1440),new(1280,720),new(3440,1440),new(1280,800),new(1024,768)};
    static IEnumerable<object> Card(int carried,int worn,bool full=false)
    {
        var d=DeathScreen.Recap;
        var pack=Bag.items.Where(i=>i!=null && !i.equipped).ToList();
        int things=pack.Sum(i=>Mathf.Max(1,i.quantity)),worth=pack.Sum(i=>i.value*Mathf.Max(1,i.quantity));
        Ok(d!=null && pack.Count==carried && d.things==things && d.worth==worth && d.rows.Sum(r=>r.worth)+d.moreWorth==worth && d.rows.Sum(r=>r.count)+d.moreThings==things,$"the loot-lost card accounts for the whole pack ({d?.things} things worth {d?.worth}; the pack held {things} worth {worth})");
        if(d==null)yield break;
        Ok(d.rows.Count>0 && d.rows.Count<=LootLostCard.Rows && d.rows.Zip(d.rows.Skip(1),(a,b)=>a.worth>=b.worth).All(x=>x) && (d.moreThings==0 || d.rows.Count==LootLostCard.Rows-1),$"dearest first, at most {LootLostCard.Rows} lines ({string.Join("; ",d.rows.Select(r=>r.name+" x"+r.count+" "+r.worth))}; {d.moreThings} more worth {d.moreWorth})");
        Ok((Bag.gold==0 || d.kept.Contains("gold")) && (worn==0 || d.kept.Contains(worn+" piece")) && d.also.Contains("the day"),$"and says what else goes and what stays ({d.also} {d.kept})");
        var bad=new List<string>();
        foreach(var z in Sizes)bad.AddRange(LootLostCard.Problems(LootLostCard.Measure(z.x,z.y,d)).Select(b=>$"{z.x}x{z.y}: {b}"));
        Ok(bad.Count==0,"nothing overlaps or leaves the screen at six sizes "+string.Join("; ",bad));
        string tag=full?"Full":"Few";
        Shot($"{tag}_1920",3,1920,1080);
        if(full){Shot("Full_early",.3f,1920,1080);Shot("Full_mid",.62f,1920,1080);Shot("Full_1024",3,1024,768);Shot("Full_3440",3,3440,1440);Shot("Full_1280",3,1280,720);}
        yield return null;
    }
    static void Shot(string name,float t,int w,int h)
    {
        var rt=new RenderTexture(w,h,24){antiAliasing=1};
        DeathScreen.PaintTo(rt,t);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();RenderTexture.active=null;rt.Release();
        Directory.CreateDirectory("Logs/LootLost");File.WriteAllBytes("Logs/LootLost/"+name+".png",tex.EncodeToPNG());
    }
}
