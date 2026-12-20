using System.Linq;
using System.Collections.Generic;
using UnityEngine;

// Section 43 persistence, saved: the trap ledger of the expedition in progress (every trap's state by its stable id, what
// was taken from it, encounters' seeds and survivors) kept beside the creature save (CreatureSave) so that a resume in the
// middle of an expedition finds each pit open, each wire cut, each jaw trap taken up, as it was left.
// Store runs on every ledger write (TrapLedger.Write); SaveVault saves the key with the other stores. Load lays the book
// over a world built again from the same seed once CreatureSave has taken back the expedition id: every trap standing is
// put back in its saved state without any of its effects (TrapMechanism.Recall).
// The key holds the two most recent expeditions' books: building the world again writes a fresh book (each trap records
// itself as built) under a new expedition id before the creature save is laid over it, and that must not wipe the book
// the resume is about to ask for.
public static class TrapSave
{
    public const string StorageKey="Dungeon.Traps";
    public static bool Persist=true;
    public static int Stores {get;private set;}
    public static void Store()
    {
        if(!Persist || !Application.isPlaying || string.IsNullOrEmpty(TrapLedger.Expedition))return;
        // A dungeon being built again for a resume carries the saved expedition's own name: its fresh traps must not write over the book about to be read (ExpeditionSave).
        if(ExpeditionSave.Resuming)return;
        var shelf=Read();
        var now=TrapLedger.Capture();
        if(shelf.books.Count>0 && Expedition(shelf.books[0])!=TrapLedger.Expedition)shelf.books.Insert(0,now);else if(shelf.books.Count>0)shelf.books[0]=now;else shelf.books.Add(now);
        // The same expedition never twice; at most two books.
        for(int i=shelf.books.Count-1;i>0;i--)if(Expedition(shelf.books[i])==TrapLedger.Expedition)shelf.books.RemoveAt(i);
        while(shelf.books.Count>2)shelf.books.RemoveAt(shelf.books.Count-1);
        PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(shelf));Stores++;
    }
    public static bool Stored=>Read().books.Count>0;
    public static void Clear(){PlayerPrefs.DeleteKey(StorageKey);}
    // The stored book of an expedition, or null.
    public static string Book(string expedition)
    {
        if(string.IsNullOrEmpty(expedition))return null;
        foreach(var b in Read().books)if(Expedition(b)==expedition)return b;
        return null;
    }
    // Returns how many standing traps took their saved state back (-1: nothing stored for this world's expedition).
    public static int Load(KistaWorld world)
    {
        if(!world || world.plan==null)return -1;
        var json=Book(world.plan.expedition);
        if(json==null)return -1;
        bool was=Persist;Persist=false;
        try
        {
            if(!TrapLedger.Restore(json))return -1;
            int n=0;
            foreach(var t in TrapMechanism.All.ToArray())
            {
                if(!t || TrapLedger.Get(t.id)==null)continue;
                t.Recall();n++;
                if(TrapLedger.Removed(t.id,"taken"))t.gameObject.SetActive(false);
            }
            return n;
        }
        finally{Persist=was;}
        // The restored book is stored again on the next ledger write, as the latest.
    }
    static Shelf Read()
    {
        var s=PlayerPrefs.GetString(StorageKey,"");
        if(string.IsNullOrEmpty(s))return new Shelf();
        try{var shelf=JsonUtility.FromJson<Shelf>(s);if(shelf!=null && shelf.books!=null && shelf.books.Count>0)return shelf;}catch{}
        // An older single book (before the shelf) is read as the only one.
        return Expedition(s)!=""?new Shelf{books=new List<string>{s}}:new Shelf();
    }
    static string Expedition(string book)
    {
        try{return JsonUtility.FromJson<Probe>(book)?.expedition??"";}catch{return "";}
    }
    [System.Serializable] sealed class Shelf{public List<string> books=new();}
    [System.Serializable] sealed class Probe{public string expedition="";}
}
