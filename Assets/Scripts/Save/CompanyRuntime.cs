using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Save overhaul: everything a company keeps in memory or in PlayerPrefs, and how it is let go of.
//
// The company file is authoritative. PlayerPrefs company stores are the working copy of ONE company, named by the
// account key Dungeon.Company.Owner. Unload() empties every company store and every static cache that holds company or
// expedition state, and starts a bare RunManager. It is the single list: a new system keeping company state in statics
// adds its reset here. Steps that reach private members go by name (so no other worker's file had to change); each
// step that could not be found is listed in UnloadMisses, and CompanyCheck fails on any.
public static class CompanyRuntime
{
    public const string OwnerKey="Dungeon.Company.Owner";
    public static string Owner {get=>PlayerPrefs.GetString(OwnerKey,"");set{PlayerPrefs.SetString(OwnerKey,value??"");PlayerPrefs.Save();}}
    public static readonly List<string> UnloadMisses=new();
    public static int Unloads {get;private set;}

    // Company keys the save file must carry besides SaveVault.Stores() (found in the 2026-12-21 audit).
    public static IEnumerable<(string key,string kind)> ExtraStores()
    {
        string s=CharacterSkills.StorageKey;
        yield return (s+".Thief","j");yield return (s+".Armory","j");yield return (s+".ArmoryLegacy","i");yield return (s+".FirstSteps","i");yield return (s+".FirstSteps.Keys","i");
        yield return (ExpeditionPlayerSave.StorageKey,"j");
    }
    // The per-expedition keys of the expedition in progress (tier, modifier set and discoveries, objective).
    public static IEnumerable<(string key,string kind)> ExpeditionKeys(string destination,string expedition)
    {
        if(string.IsNullOrEmpty(expedition))yield break;
        destination??="";
        yield return ($"{ExpeditionDifficulty.StorageKey}.{destination}.{expedition}","i");
        string mod=$"Dungeon.Modifiers.{destination}.{expedition}";
        yield return (mod+".set","s");
        foreach(var m in ExpeditionModifiers.All)yield return (mod+"."+m.id,"i");
        yield return ($"{ExpeditionObjectives.StorageKey}.{destination}.{expedition}","s");
    }

    static void Call(Type t,string name,params object[] args)
    {
        var m=t.GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).FirstOrDefault(x=>x.Name==name && x.GetParameters().Length==args.Length);
        if(m==null){UnloadMisses.Add(t.Name+"."+name);return;}
        try{m.Invoke(null,args);}catch(Exception e){UnloadMisses.Add(t.Name+"."+name+": "+(e.InnerException??e).Message);}
    }
    static void SetStatic(Type t,string name,object value)
    {
        const BindingFlags f=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        var field=t.GetField(name,f);
        if(field!=null){try{field.SetValue(null,value);}catch(Exception e){UnloadMisses.Add(t.Name+"."+name+": "+e.Message);}return;}
        var prop=t.GetProperty(name,f);
        if(prop!=null && prop.GetSetMethod(true)!=null){try{prop.GetSetMethod(true).Invoke(null,new[]{value});}catch(Exception e){UnloadMisses.Add(t.Name+"."+name+": "+e.Message);}return;}
        UnloadMisses.Add(t.Name+"."+name);
    }
    static void ClearStatic(Type t,string name)
    {
        var field=t.GetField(name,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
        if(field?.GetValue(null) is System.Collections.IDictionary d)d.Clear();
        else if(field?.GetValue(null) is System.Collections.IList l)l.Clear();
        else if(field!=null && field.FieldType.GetMethod("Clear",Type.EmptyTypes) is MethodInfo clear && field.GetValue(null)!=null)clear.Invoke(field.GetValue(null),null);
        else UnloadMisses.Add(t.Name+"."+name);
    }

    // Empties every company store and cache. Only from the title menu (or a trial): no scene holds company objects then.
    public static void Unload()
    {
        UnloadMisses.Clear();Unloads++;
        SaveVault.CancelPending();
        // The expedition in progress names its own keys: read it before its record goes.
        var book=ExpeditionSave.Read();
        var keys=SaveVault.Stores().Concat(ExtraStores()).Select(k=>k.key).ToList();
        if(book!=null)keys.AddRange(ExpeditionKeys(book.destination,book.expedition).Select(k=>k.key));
        foreach(var k in keys)PlayerPrefs.DeleteKey(k);

        // Store caches (each also deletes its own keys again, harmlessly).
        CharacterSkills.ResetCharacter();ThiefLedger.Reset();StartingArmory.Forget();
        GuildStanding.ResetStanding();GuildContracts.Forget();CaravanWorks.ResetCaravan();
        CampWorks.ResetCamp();CampWorks.Reload();BossVariants.Records.Forget();ExpeditionJournal.ResetJournal();
        Appearance.ResetAppearance();FirstSteps.Reset();
        // Expedition caches.
        ExpeditionModifiers.End();ClearStatic(typeof(ExpeditionModifiers),"offers");
        ExpeditionDifficulty.End();
        SetStatic(typeof(ExpeditionObjectives),"Live",null);
        AmbushLedger.Clear(false);TrapLedger.Clear();
        Call(typeof(PopulationLedger),"Forget");ClearStatic(typeof(PopulationLedger),"nights");
        Call(typeof(ExpeditionSave),"Reset");
        AbilityMastery.ResetSession();
        SetStatic(typeof(DestinationDefinition),"Selected",null);
        SetStatic(typeof(DungeonParty),"RewardNotice","");
        DeathRules.Reset();
        // The campaign itself: a bare RunManager, as on a first launch. The scenes' own copies give way to it.
        var rm=UnityEngine.Object.FindAnyObjectByType<RunManager>();
        if(rm)UnityEngine.Object.DestroyImmediate(rm.gameObject);
        new GameObject(nameof(RunManager)).AddComponent<RunManager>();
        Owner="";
        PlayerPrefs.Save();
        if(UnloadMisses.Count>0)Debug.LogWarning("Company unload: steps not found: "+string.Join(", ",UnloadMisses));
    }
    // After a company's stores were written: caches that would otherwise keep what Unload left them read again.
    public static void Reread()
    {
        CharacterSkills.UseStore(CharacterSkills.StorageKey);
        SetStatic(typeof(ThiefLedger),"record",null);
        SetStatic(typeof(BossVariants.Records),"book",null);
        GuildContracts.Reload();CampWorks.Reload();
        SetStatic(typeof(GuildStanding),"done",null);
    }

    // ---- Playtime: counted only while a company is in play (not on the title, not with the game paused or unfocused). ----
    static double pending;
    public static double TakePlaytime(){double p=pending;pending=0;return p;}
    sealed class Clock:MonoBehaviour
    {
        void Update()
        {
            if(SaveVault.ActiveId=="" || SceneManager.GetActiveScene().name==TitleScreen.SceneName)return;
            if(!Application.isFocused && !Application.isBatchMode)return;
            pending+=Mathf.Min(Time.unscaledDeltaTime,.25f);
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){var go=new GameObject("Company clock");go.hideFlags=HideFlags.HideInHierarchy;UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<Clock>();}
}
