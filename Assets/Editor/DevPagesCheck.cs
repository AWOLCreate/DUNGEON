using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X sections 187-191: the developer pages, run in a Hollowdeep expedition.
//   -executeMethod DevPagesCheck.Run -destination hollowdeep   prints "DEVPAGES results N checks, M failures"
[InitializeOnLoad]
public static class DevPagesCheck
{
    const string Key="Dungeon.DevPagesCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static DevPagesCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("DEVPAGES FAIL "+what);}else Debug.Log("DEVPAGES ok "+what);}
    static readonly Dictionary<string,string> was=new();
    static void Keys(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){was[name]=get();set("Dungeon.DevPagesTest."+name);}else if(was.TryGetValue(name,out var v))set(v);}
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Camp",()=>CampWorks.StorageKey,v=>{CampWorks.StorageKey=v;CampWorks.Reload();});
        K("Caravan",()=>CaravanWorks.StorageKey,v=>CaravanWorks.StorageKey=v);
        K("Bosses",()=>BossVariants.StorageKey,v=>BossVariants.StorageKey=v);
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",7);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){Keys(true);GuildStanding.ResetStanding();}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        if(DevPages.Scratch)DevPages.SetScratch(false);
        GuildStanding.ResetStanding();CampWorks.ResetCamp();CaravanWorks.ResetCaravan();BossVariants.Records.Forget();
        Keys(false);
        SessionState.EraseInt("Kista.Seed");
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"DEVPAGES results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static string Run(int page,string control)
    {
        var p=DevPages.All[page];var list=p.controls();
        int i=list.FindIndex(c=>c.name.StartsWith(control));
        if(i<0)return "missing control "+control;
        DevConsole.Live.Tab=4+page;
        return DevConsole.Live.RunPage(i);
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>!(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()),90f))yield return null;
        foreach(var _ in Wait(3))yield return null;
        Ok(DevConsole.Live && DevPages.All.Length==4,"the developer console carries four more pages");
        Ok(KistaWorld.Live.plan.destination=="hollowdeep","in the Hollowdeep Mines");
        // ---- Biome (187): the console's Dungeon page ----
        string biome=DevConsole.DungeonText(KistaWorld.Live);
        Ok(biome.Contains("Seed 7") && biome.Contains("destination hollowdeep") && biome.Contains("Expansion sockets") && biome.Contains("Boss candidates"),"the biome page: seed, destination, rooms, sockets, boss candidates");
        // ---- Hollowdeep (188) ----
        string text=DevPages.All[0].text();
        Ok(text.Contains("Deposits") && MineralDeposit.Deposits.Count>0,"the Hollowdeep page lists deposits");
        var me=DungeonParty.Local<PlayerAttack>();
        var d=MineralDeposit.Deposits.Where(x=>x).OrderBy(x=>(x.transform.position-me.transform.position).sqrMagnitude).First();
        Run(0,"Deplete");
        bool depleted=d.Depleted;
        Run(0,"Refill");
        Ok(depleted && d.remaining==d.total,$"deplete and refill the nearest deposit ({d.remaining}/{d.total})");
        int tremors=Tremor.Count;Run(0,"Mining tremor");
        Ok(Tremor.Count==tremors+1,"a mining tremor on demand");
        string said=Run(0,"Power every engine");
        var works=HollowdeepWorks.Live;
        Ok(works && works.Puzzles.Where(p=>p.engine).All(p=>p.engine.Powered),$"power every engine ({said})");
        Run(0,"Call every lift up");
        Ok(MineLift.All.Where(l=>l).All(l=>l.Target==1),$"call the lifts ({MineLift.All.Count} lifts)");
        // ---- Creatures (189) ----
        for(int t=0;t<30 && !MonsterBrain.Living.Any(m=>m && m.Life && !m.Life.IsDead);t++)
        {
            var room=KistaWorld.Live.Rooms[1+t%(KistaWorld.Live.Rooms.Length-1)];var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=room.position+Vector3.up*.1f;cc.enabled=true;
            foreach(var _ in Wait(.5f))yield return null;
        }
        text=DevPages.All[1].text();
        int living=MonsterBrain.Living.Count(m=>m && m.Life && !m.Life.IsDead);
        Ok(text.Contains("Living creatures") && living>0,$"the creature page ({living} living)");
        said=Run(1,"Nearest: take 25");
        Ok(said.Contains("left"),$"damage the nearest creature ({said})");
        said=Run(1,"Nearest: fell");
        foreach(var _ in Wait(.3f))yield return null;
        Ok(MonsterBrain.Living.Count(m=>m && m.Life && !m.Life.IsDead)==living-1,$"fell it ({said})");
        // ---- Progression (190) ----
        int realRep=PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation");bool saving=SaveVault.Enabled;
        said=Run(2,"+50");
        Ok(said.Contains("scratch") && PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation")==realRep,$"no grants outside the scratch profile ({said})");
        Run(2,"Use a scratch profile");
        Ok(DevPages.Scratch && !SaveVault.Enabled && GuildStanding.StorageKey.Contains("Scratch"),"the scratch profile moves the stores and pauses saving");
        Run(2,"Wipe the scratch profile");   // another trial may have left it in use
        said=Run(2,"+50");Run(2,"Every camp facility");
        Ok(PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation")==50 && CampWorks.Level("training")==1,$"grants land in the scratch profile ({said})");
        Ok(DevPages.All[2].text().Contains("SCRATCH"),"the page says so");
        Run(2,"Wipe");Run(2,"Leave");
        Ok(!DevPages.Scratch && SaveVault.Enabled==saving && PlayerPrefs.GetInt(GuildStanding.StorageKey+".Reputation")==realRep && CampWorks.Level("training")==0,"leaving it: the real progress is untouched");
        // ---- Save (191) ----
        text=DevPages.All[3].text();
        Ok(text.Contains($"version {SaveVault.Version}") && text.Contains("Reward transactions") && text.Contains("Ownership"),"the save page: version, file, counters, transactions, ownership");
        Ok(DevConsole.Allowed,"developer pages only where the console is allowed (debug builds and the editor)");
    }
}
