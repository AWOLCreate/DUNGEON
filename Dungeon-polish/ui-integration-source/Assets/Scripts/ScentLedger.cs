using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Section 32: lightweight logical scent records, kept apart from the visible blood decals so culling a decal never erases a
// trail from AI memory. Injury publishes; ecology (section 33, the Hound) consumes. Host authority only: a guest never
// writes records (BloodTrail checks DungeonParty.Guest).
//
// API for dungeon-ecology:
//   ScentLedger.Deposited                  event, raised for each new record
//   ScentLedger.All                        every live record, oldest first (read only)
//   ScentLedger.Near(p, radius, into, ownerId, kind)   fills `into` with live records within radius, freshest first
//   ScentLedger.Freshest(p, radius, out rec, ownerId)  the strongest live record nearby
//   ScentLedger.Next(rec, radius, out next)  the next newer record from the same owner within radius (follow a trail)
//   ScentLedger.Strength(rec, now)         intensity x remaining life (0 when expired): fresh scent is strong scent
//   ScentLedger.Prune(now)                 drops expired records (also done as records are added)
//   ScentLedger.TileOf                     world position -> tile (5.5 m dungeon cells by default; replaceable)
//   ScentLedger.Clear()                    on scene change (a new expedition instance)
//   ScentLedger.UnloadTile(tile, persisted) a streamer that unloads a tile: persisted keeps its records, otherwise they go
//   Records on destroyed ground are dropped by Prune; on deactivated (persisted) ground they stay. ScentRecord.ground says
//   what the drop landed on (water: no mark, weaker and shorter scent).
public enum ScentKind { Blood, Dressing }
// What the drop landed on (section 32): ordinary ground, standing water (no visible mark; weaker, shorter scent), or a moving body.
public enum ScentGround { Floor, Water, Moving, None }

[Serializable]
public struct ScentRecord
{
    public int id;
    public int owner;          // instance id of the bleeding body's Health
    public string ownerName;
    public Vector3 position;   // on the ground where the drop landed
    public Vector2Int tile;
    public float time;         // Time.time when laid
    public float intensity;    // 0..1.5 (severity / 3, pools stronger)
    public float expiry;       // Time.time when it is gone
    public ScentKind kind;
    public string wound;       // what caused it, e.g. "Bleeding x2 (Hound)"
    public ScentGround ground;
    // The collider (or water) it lies on. Tile unloading (section 32): ground that is only deactivated is persisted and keeps
    // its records; ground that is destroyed is gone, and so are the records anchored to it. Unanchored records stay until expiry.
    [NonSerialized] public UnityEngine.Object anchor;
    public bool anchored;
}

public static class ScentLedger
{
    public const float TileSize=5.5f;
    public static Func<Vector3,Vector2Int> TileOf=p=>new Vector2Int(Mathf.FloorToInt(p.x/TileSize),Mathf.FloorToInt(p.z/TileSize));
    public static int Capacity=4096;
    static readonly List<ScentRecord> records=new();
    static int nextId=1;
    static bool hooked;
    public static event Action<ScentRecord> Deposited;
    public static IReadOnlyList<ScentRecord> All=>records;
    public static int Count=>records.Count;
    public static int Laid {get;private set;}

    static void Hook()
    {
        if(hooked)return;hooked=true;
        SceneManager.activeSceneChanged+=(_,_)=>Clear();
    }
    public static ScentRecord Add(Component owner,Vector3 at,float intensity,float seconds,ScentKind kind,string wound)
        =>Add(owner,at,intensity,seconds,kind,wound,ScentGround.Floor,null);
    public static int Unloaded {get;private set;}
    public static ScentRecord Add(Component owner,Vector3 at,float intensity,float seconds,ScentKind kind,string wound,ScentGround ground,UnityEngine.Object anchor)
    {
        Hook();
        float now=Time.time;
        Prune(now);
        var h=owner?owner.GetComponentInParent<Health>():null;
        var r=new ScentRecord{id=nextId++,owner=h?h.GetInstanceID():0,ownerName=h?h.name:"",position=at,tile=TileOf(at),time=now,
            intensity=Mathf.Max(0,intensity),expiry=now+Mathf.Max(.1f,seconds),kind=kind,wound=wound??"",ground=ground,anchor=anchor,anchored=anchor!=null};
        if(records.Count>=Capacity)records.RemoveAt(0);
        records.Add(r);Laid++;
        Deposited?.Invoke(r);
        return r;
    }
    public static float Strength(in ScentRecord r,float now)
    {
        if(now>=r.expiry)return 0;
        float life=Mathf.Max(.01f,r.expiry-r.time);
        return r.intensity*Mathf.Clamp01((r.expiry-now)/life);
    }
    public static void Prune(float now)
    {
        int n=0;
        while(n<records.Count && records[n].expiry<=now)n++;
        if(n>0)records.RemoveRange(0,n);
        // Expiry is time+seconds with seconds possibly differing by kind: sweep the rest too (cheap at this size).
        for(int i=records.Count-1;i>=0;i--)if(records[i].expiry<=now)records.RemoveAt(i);
        // Ground that was destroyed (an unloaded, unpersisted tile) takes its records with it.
        for(int i=records.Count-1;i>=0;i--)if(records[i].anchored && records[i].anchor==null){records.RemoveAt(i);Unloaded++;}
    }
    public static int Near(Vector3 p,float radius,List<ScentRecord> into,int owner=0,ScentKind? kind=null)
    {
        into.Clear();float now=Time.time,r2=radius*radius;Prune(now);
        foreach(var r in records)
            if(r.expiry>now && (owner==0 || r.owner==owner) && (kind==null || r.kind==kind) && (r.position-p).sqrMagnitude<=r2)into.Add(r);
        into.Sort((a,b)=>b.time.CompareTo(a.time));
        return into.Count;
    }
    public static bool Freshest(Vector3 p,float radius,out ScentRecord best,int owner=0)
    {
        best=default;float now=Time.time,r2=radius*radius,top=0;bool found=false;Prune(now);
        foreach(var r in records)
        {
            if(r.expiry<=now || owner!=0 && r.owner!=owner || (r.position-p).sqrMagnitude>r2)continue;
            float s=Strength(r,now);
            if(s>top){top=s;best=r;found=true;}
        }
        return found;
    }
    public static bool Next(in ScentRecord from,float radius,out ScentRecord next)
    {
        next=default;float now=Time.time,r2=radius*radius,soonest=float.MaxValue;bool found=false;Prune(now);
        foreach(var r in records)
        {
            if(r.owner!=from.owner || r.time<=from.time || r.expiry<=now || (r.position-from.position).sqrMagnitude>r2)continue;
            if(r.time<soonest){soonest=r.time;next=r;found=true;}
        }
        return found;
    }
    // For a tile streamer: a persisted tile keeps its records while unloaded; one that is not persisted loses them.
    public static int UnloadTile(Vector2Int tile,bool persisted)
    {
        if(persisted)return 0;
        int n=records.RemoveAll(r=>r.tile==tile);Unloaded+=n;return n;
    }
    public static void Clear(){records.Clear();}
}
