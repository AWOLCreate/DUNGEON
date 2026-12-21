using System;
using System.Collections.Generic;
using UnityEngine;

// Phase X: host-authoritative state for world mechanisms (lifts, deposits, carts, machinery, collapses).
// Each mechanism registers under a key that is the same on every machine (built from the shared plan).
// The host writes every registered state into its snapshot (Capture) and guests apply it (Apply).
// A guest asks the host to act through DungeonParty.Order("x:<key>:<verb>"), which the host hands to Handle.
// Solo and host machines act directly. Until the snapshot hook exists, Capture/Apply are simply not called.
public interface IWorldSynced
{
    string SyncKey {get;}
    // Compact state string written by the host. Empty means nothing to send yet.
    string SaveState();
    void LoadState(string state);
    // An action requested by a player (0 is the host or solo player).
    void Request(int player,string verb,int a,int b);
}

public static class WorldSync
{
    static readonly Dictionary<string,IWorldSynced> registry=new();
    [Serializable] class Entry{public string k,v;}
    [Serializable] class Frame{public Entry[] e;}
    static readonly List<Entry> scratch=new();

    public static void Register(IWorldSynced s){if(s!=null && !string.IsNullOrEmpty(s.SyncKey))registry[s.SyncKey]=s;}
    public static void Unregister(IWorldSynced s){if(s!=null && registry.TryGetValue(s.SyncKey,out var o) && o==s)registry.Remove(s.SyncKey);}
    public static int Count=>registry.Count;
    public static IWorldSynced Find(string key)=>registry.TryGetValue(key,out var s)?s:null;

    // Host side: every registered mechanism's state, as one JSON string (empty when there is nothing).
    public static string Capture()
    {
        if(registry.Count==0)return "";
        scratch.Clear();
        foreach(var (k,s) in registry)
        {
            if(s==null || s is UnityEngine.Object o && !o)continue;
            string v;
            try{v=s.SaveState();}catch(Exception e){Debug.LogWarning("WorldSync capture "+k+": "+e.Message);continue;}
            if(!string.IsNullOrEmpty(v))scratch.Add(new Entry{k=k,v=v});
        }
        return scratch.Count==0?"":JsonUtility.ToJson(new Frame{e=scratch.ToArray()});
    }
    // Guest side.
    public static void Apply(string json)
    {
        if(string.IsNullOrEmpty(json))return;
        Frame f;
        try{f=JsonUtility.FromJson<Frame>(json);}catch(Exception){return;}
        if(f?.e==null)return;
        foreach(var x in f.e)
            if(x!=null && registry.TryGetValue(x.k??"",out var s) && !(s is UnityEngine.Object o && !o))
                try{s.LoadState(x.v);}catch(Exception e){Debug.LogWarning("WorldSync apply "+x.k+": "+e.Message);}
    }
    // Host side: a guest's request, "x:<key>:<verb>". player is the guest's pawn (or null).
    public static void Handle(Component player,string action,int a,int b)
    {
        if(string.IsNullOrEmpty(action) || !action.StartsWith("x:"))return;
        int split=action.LastIndexOf(':');
        if(split<=2)return;
        string key=action.Substring(2,split-2),verb=action.Substring(split+1);
        if(!registry.TryGetValue(key,out var s) || s is UnityEngine.Object o && !o)return;
        int id=player && player.TryGetComponent<NetworkTraveller>(out var t)?t.GetInstanceID():-1;
        s.Request(id,verb,a,b);
    }
    // Any machine: ask for an action. A guest sends it to the host; the host or a solo player acts at once.
    public static bool Ask(IWorldSynced s,string verb,int a=0,int b=0)
    {
        if(s==null)return false;
        if(DungeonParty.Guest)return DungeonParty.Order("x:"+s.SyncKey+":"+verb,a,b);
        s.Request(0,verb,a,b);
        return true;
    }
    // A guest only shows what the host says.
    public static bool Authority=>!DungeonParty.Guest;
}
