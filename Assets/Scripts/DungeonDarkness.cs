using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public sealed class DarknessTuning
{
    public static DarknessTuning Live=new();
    public bool enabled=true;
    // Share of eligible rooms whose braziers stand cold. Rolled once per room on the room's own stream.
    [Range(0,1)] public float share=.25f;
    // Never two dark rooms in a row along the way in: the party always has a lit room behind it.
    public bool neverAdjacent=true;
}

// A brazier nobody has lit. A burning torch in the hand kindles it, and it stays lit for the expedition.
public sealed class ColdBrazier : Interactable
{
    public GameObject embers;
    public bool Kindled=>embers && embers.activeSelf;
    public override Vector3 Point=>transform.position+Vector3.up;
    public override string Verb(PlayerAttack who)=>Kindled?"brazier":"Kindle the brazier";
    public override string Clue=>Kindled?"":"Cold ash. A burning torch would light it";
    public static bool Flame(PlayerAttack who)
    {
        foreach(var s in LightSource.Active)
            if(s && s.Lit && s.kind==LightKind.Torch && who && s.transform.IsChildOf(who.transform))return true;
        return false;
    }
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!base.Usable(who,out why))return false;
        if(Kindled){why="Burning";return false;}
        if(!Flame(who)){why="Needs a burning torch in hand";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who)=>Kindle(true);
    public void Kindle(bool on)
    {
        if(!embers || embers.activeSelf==on)return;
        embers.SetActive(on);
        LightProbe.Refresh();
        if(!on || !Application.isPlaying)return;
        AudioCuePlayer.Play("Primed",Point,Bus.Environment,.5f);FxWorks.Lit(embers.transform.position,embers.TryGetComponent<Light>(out var l)?l.color:StatusZone.Flame);
        Stimulus.Emit(Point,transform,NoiseKind.Mechanism);
    }
    public override int State=>Kindled?1:0;
    public override void Restore(int state){Kindle(state!=0);}
}

// Phase IX: some rooms of a generated dungeon are dark. Which ones is read from the plan's seed; the layout is untouched.
// The royal (azure) braziers are never put out, and the entrance and the boss hall are never dark.
public sealed class DungeonDarkness : MonoBehaviour
{
    public static DungeonDarkness Live {get;private set;}
    public readonly HashSet<int> Dark=new();
    public readonly List<ColdBrazier> Braziers=new();
    readonly List<(GameObject embers,float until)> doused=new();
    KistaWorld world;
    int built;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Dungeon darkness");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<DungeonDarkness>();
    }
    public static bool Eligible(KistaPlan plan,int i)
    {
        var r=plan.rooms[i];
        // Nor the rooms that open off the entrance: the first dark is met a little way in, never at the door.
        foreach(var w in plan.ways)if(w.a==0 && w.b==i || w.b==0 && w.a==i)return false;
        return i!=0 && i!=plan.boss && !r.azure && r.theme!="Throne" && r.theme!="Vigil" && r.theme!="Gate";
    }
    // The roll alone: the same for a room on every day of the same expedition.
    public static bool Rolled(KistaPlan plan,int i)=>Eligible(plan,i) && new System.Random(unchecked(plan.seed*7349+i*9173+6160)).NextDouble()<DarknessTuning.Live.share;
    public static bool IsDark(KistaPlan plan,int i)
    {
        if(!Rolled(plan,i))return false;
        if(!DarknessTuning.Live.neverAdjacent)return true;
        // Of two neighbours that both rolled dark, the later-built one stays lit, so a room never changes once it stands.
        foreach(var w in plan.ways)
        {
            int other=w.a==i?w.b:w.b==i?w.a:-1;
            if(other>=0 && other<i && Rolled(plan,other))return false;
        }
        return true;
    }
    // Every brazier's flame in the world with the room it stands in. Azure ones are left out.
    IEnumerable<(GameObject embers,int room)> Flames(Transform[] rooms)
    {
        var royal=world.Flames.Where(f=>f.hue==2).Select(f=>f.at).ToArray();
        foreach(var lamp in world.GetComponentsInChildren<Light>(true))
        {
            if(lamp.name!="Embers")continue;
            var at=lamp.transform.position;
            if(royal.Any(p=>(p-at).sqrMagnitude<.01f))continue;
            yield return (lamp.gameObject,DungeonDirector.RoomOf(world,rooms,at));
        }
    }
    void Update()
    {
        for(int i=doused.Count-1;i>=0;i--)
        {
            if(Time.time<doused[i].until)continue;
            if(doused[i].embers)doused[i].embers.SetActive(true);
            doused.RemoveAt(i);LightProbe.Refresh();
        }
        var now=KistaWorld.Live;
        if(now!=world){world=now;built=0;Dark.Clear();Braziers.Clear();doused.Clear();}
        if(!world || world.plan==null || !DarknessTuning.Live.enabled)return;
        // A party's dungeon stays lit until what is kindled travels between machines.
        if(DungeonParty.Host || DungeonParty.Guest)return;
        var rooms=world.Rooms;
        int upto=Mathf.Min(rooms.Length,world.plan.rooms.Count);
        if(built>=upto)return;
        var plan=world.plan;
        var all=Flames(rooms).ToArray();
        for(;built<upto;built++)
        {
            if(!IsDark(plan,built))continue;
            int n=0;
            foreach(var f in all)
            {
                if(f.room!=built || f.embers.GetComponentInParent<ColdBrazier>())continue;
                var cup=f.embers.transform.parent.gameObject;
                // Its own shell, a finger wider than the stone hull, so the hand finds the brazier and not the wall of it.
                var grip=cup.AddComponent<BoxCollider>();grip.center=Vector3.up*.7f;grip.size=new Vector3(1.02f,1.42f,1.02f);
                var cold=cup.AddComponent<ColdBrazier>();
                cold.id=plan.rooms[built].id+".brazier"+n++;
                cold.title="brazier";cold.embers=f.embers;cold.range=2.6f;cold.holdSeconds=1.2f;
                f.embers.SetActive(false);
                Braziers.Add(cold);
                DungeonFixtures.Recall(cold);
            }
            if(n>0)Dark.Add(built);
        }
        LightProbe.Refresh();
    }
    // For events: every lit, ordinary brazier in a room goes out for a while and then catches again by itself.
    public int Blackout(int room,float seconds)
    {
        if(!world)return 0;
        int n=0;
        foreach(var f in Flames(world.Rooms))
        {
            if(f.room!=room || !f.embers.activeSelf)continue;
            f.embers.SetActive(false);doused.Add((f.embers,Time.time+seconds));n++;FxWorks.Dies(f.embers.transform.position);
        }
        LightProbe.Refresh();
        return n;
    }
}
