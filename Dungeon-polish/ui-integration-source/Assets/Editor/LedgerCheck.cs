using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X section 160, two defects: the guild ledger stayed cached across profile switches (a scratch or test profile
// could leak into the real ledger), and a stale copy of a finished contract could be paid a second time.
//   -executeMethod LedgerCheck.Run   prints "LEDGER results N checks, M failures"
[InitializeOnLoad]
public static class LedgerCheck
{
    const string Key="Dungeon.LedgerCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static LedgerCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("LEDGER FAIL "+what);}else Debug.Log("LEDGER ok "+what);}
    static readonly Dictionary<string,string> was=new();
    static void Keys(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){was[name]=get();set("Dungeon.LedgerTest."+name);}else if(was.TryGetValue(name,out var v))set(v);}
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Contracts",()=>GuildContracts.StorageKey,v=>{GuildContracts.StorageKey=v;GuildContracts.Reload();});
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){Keys(true);GuildStanding.ResetStanding();GuildContracts.Forget();}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        if(DevPages.Scratch)DevPages.SetScratch(false);
        GuildStanding.ResetStanding();GuildContracts.Forget();
        foreach(var k in new[]{"Done","Reputation"})PlayerPrefs.DeleteKey("Dungeon.LedgerTest.Other."+k);
        Keys(false);
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"LEDGER results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>(),90f))yield return null;
        foreach(var _ in Wait(1))yield return null;
        var bag=DungeonParty.Local<Inventory>();var rm=RunManager.Instance;
        Ok(GuildStanding.Transaction("trial:gold") && !GuildStanding.Transaction("trial:gold"),"a transaction that pays no reputation is recorded once");
        GuildStanding.Award("trial:one",10,"trial");
        string mine=GuildStanding.StorageKey;
        GuildStanding.StorageKey="Dungeon.LedgerTest.Other";
        bool apart=!GuildStanding.Has("trial:one");
        GuildStanding.Award("other:only",5,"trial");
        GuildStanding.StorageKey=mine;
        Ok(apart && GuildStanding.Has("trial:one") && !GuildStanding.Has("other:only") && !PlayerPrefs.GetString(mine+".Done").Contains("other:only"),"switching profiles switches the ledger: nothing leaks between them");
        DevPages.SetScratch(true);
        GuildStanding.Award("dev:scratch-only",50,"trial");
        GuildStanding.ResetStanding();   // leave the scratch profile as it was found
        DevPages.SetScratch(false);
        Ok(!GuildStanding.Has("dev:scratch-only") && !PlayerPrefs.GetString(mine+".Done").Contains("dev:"),"the developer scratch profile never reaches the real ledger");
        GuildContracts.Refresh(true);
        var offer=GuildContracts.Offers.FirstOrDefault();
        Ok(offer!=null,"the board offers a contract");
        if(offer==null)yield break;
        GuildContracts.Accept(offer.id,out var said);
        var c=GuildContracts.Taken.First(t=>t.id==offer.id);
        c.progress=c.needed;c.complete=true;
        var data=typeof(GuildContracts).GetProperty("Data",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null);
        string stale=JsonUtility.ToJson(data);
        int quota=rm.CurrentQuotaValue,gold=bag.gold;
        GuildContracts.HandIn(bag,out said);
        Ok(bag.gold-gold==c.gold && GuildContracts.Done(c.id),$"the finished contract pays {c.gold} gold ({said})");
        PlayerPrefs.SetString(GuildContracts.StorageKey,stale);GuildContracts.Reload();
        Ok(GuildContracts.Taken.Any(t=>t.id==c.id && t.complete && !t.paid),"a stale copy brings the finished, unpaid contract back");
        gold=bag.gold;
        GuildContracts.HandIn(bag,out said);
        Ok(bag.gold==gold && said.Contains("already paid") && !GuildContracts.Taken.Any(t=>t.id==c.id),$"it is not paid again ({said})");
        Ok(rm.CurrentQuotaValue==quota,"contract rewards never count toward the quota");
    }
}
