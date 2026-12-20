using System.Collections.Generic;
using UnityEngine;

// Section 35: the generated tile graph as creatures use it. Rooms are nodes, passages are joins. Built from the live Kista
// plan and rebuilt when the plan grows overnight; a trial may supply a graph of its own (Set) where there is no Kista world.
// The graph says which room is next to which; whether the floor between them can actually be walked is always asked of the
// NavMesh (MonsterBrain.Resettle requires a complete path).
public static class RoomGraph
{
    static Vector3[] at=new Vector3[0];
    static float[] size=new float[0];
    static int[] band=new int[0];
    static bool[] den=new bool[0];
    static List<int>[] links=new List<int>[0];
    static Transform[] halls;
    static KistaWorld from;
    static int built=-1;
    static bool injected;
    static readonly Queue<int> queue=new();
    static int[] mark=new int[0];
    public static int Version {get;private set;}
    public static int Count{get{Sync();return at.Length;}}
    public static bool Ready=>Count>1;
    public static void Set(Vector3[] centres,(int a,int b)[] ways,float[] sizes=null)
    {
        injected=true;from=null;halls=null;
        at=centres;size=new float[at.Length];band=new int[at.Length];den=new bool[at.Length];links=new List<int>[at.Length];
        for(int i=0;i<at.Length;i++){size[i]=sizes!=null?sizes[i]:12;den[i]=true;links[i]=new();band[i]=0;}
        foreach(var w in ways){links[w.a].Add(w.b);links[w.b].Add(w.a);}
        mark=new int[at.Length];Version++;
    }
    public static void Clear(){injected=false;from=null;built=-1;at=new Vector3[0];Version++;}
    static void Sync()
    {
        if(injected)return;
        var world=KistaWorld.Live;
        if(!world || world.plan==null){if(at.Length>0){at=new Vector3[0];from=null;built=-1;Version++;}return;}
        if(world==from && world.plan.rooms.Count==built)return;
        var rooms=world.Rooms;var plan=world.plan;
        // Mid-build the plan can be ahead of the halls: wait for them.
        if(rooms.Length<plan.rooms.Count)return;
        from=world;built=plan.rooms.Count;halls=rooms;
        int n=plan.rooms.Count;
        at=new Vector3[n];size=new float[n];band=new int[n];den=new bool[n];mark=new int[n];
        links=DungeonDirector.Graph(plan);
        for(int i=0;i<n;i++)
        {
            var r=plan.rooms[i];
            at[i]=rooms[i].position;size[i]=Mathf.Min(r.width,r.length);band[i]=r.band;
            den[i]=i>0 && i!=plan.boss && !r.azure && r.theme!="Throne" && r.theme!="Gate";
        }
        Version++;
    }
    public static Vector3 Position(int room){Sync();return room>=0 && room<at.Length?at[room]:Vector3.zero;}
    public static float Size(int room){Sync();return room>=0 && room<size.Length?size[room]:0;}
    public static int Band(int room){Sync();return room>=0 && room<band.Length?band[room]:0;}
    public static IReadOnlyList<int> Neighbours(int room){Sync();return room>=0 && room<links.Length?links[room]:System.Array.Empty<int>();}
    // A room a creature of this kind may settle in: never the gate, a boss hall or a royal room, and big enough for it.
    public static bool Suits(MonsterDefinition kind,int room)
    {
        Sync();
        if(room<0 || room>=at.Length || !den[room])return false;
        var rules=PressureTuning.Live;
        return size[room]>=(kind && kind.tribe==Tribe.Brute?rules.bruteRoom:rules.smallRoom);
    }
    public static int RoomOf(Vector3 p)
    {
        Sync();
        if(at.Length==0)return -1;
        if(!injected && from && halls!=null)return DungeonDirector.RoomOf(from,halls,p);
        int best=-1;float nearest=float.MaxValue;
        for(int i=0;i<at.Length;i++){float d=(at[i]-p).sqrMagnitude;if(d<nearest){nearest=d;best=i;}}
        return best;
    }
    // Rooms between two rooms along the joins; -1 when they are not connected.
    public static int Hops(int a,int b)
    {
        Sync();
        if(a<0 || b<0 || a>=at.Length || b>=at.Length)return -1;
        if(a==b)return 0;
        for(int i=0;i<mark.Length;i++)mark[i]=-1;
        queue.Clear();queue.Enqueue(a);mark[a]=0;
        while(queue.Count>0)
        {
            int x=queue.Dequeue();
            foreach(int y in links[x])
            {
                if(mark[y]>=0)continue;
                mark[y]=mark[x]+1;
                if(y==b)return mark[y];
                queue.Enqueue(y);
            }
        }
        return -1;
    }
}
