using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

// Section 41.2 "avoiding monsters" (and the other side of it): every placed trap marks its floor with a NavMesh area.
// A trap nobody owns is area "Trap" (cost 1, plain floor: unaware creatures walk into it). A trap laid or known by a tribe
// is area "Trap <tribe>", and a creature of that tribe plans its way with that area costing TrapTuning.knownTrapCost,
// so it goes round its own pit where it can, and steps over its own wire (TrapMechanism.Knows) where it cannot.
// The areas live on the dungeon's one NavMeshSurface (NavMeshModifierVolume children of it), rebuilt in the background
// after the trap director furnishes a night's tiles or a trap changes hands.
public static class TrapPaths
{
    public const string Unowned="Trap";
    static readonly Dictionary<string,int> areas=new();
    public static AsyncOperation Pending {get;private set;}
    public static int Rebuilds {get;private set;}

    public static int Area(string owner)
    {
        string name=string.IsNullOrEmpty(owner)?Unowned:Unowned+" "+owner;
        if(!areas.TryGetValue(name,out int a)){a=NavMesh.GetAreaFromName(name);if(a<0)a=NavMesh.GetAreaFromName(Unowned);areas[name]=a;}
        return a;
    }
    // The way a creature plans: plain costs, except the floor of traps its group knows.
    // One filter a tribe, kept (section 49.10: a brain plans often, and building the filter is 32 lookups and an array).
    // Rebuilt when the known-trap cost changes and every few seconds, in case the project's area costs were changed.
    static readonly Dictionary<Tribe,NavMeshQueryFilter> kept=new();
    static NavMeshQueryFilter plain;static bool plainSet;static float keptCost=-1,keptUntil;
    public static int FiltersBuilt {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget(){kept.Clear();plainSet=false;areas.Clear();keptCost=-1;}
    public static NavMeshQueryFilter Filter(MonsterBrain m)
    {
        float cost=TrapTuning.Live.knownTrapCost;
        if(cost!=keptCost || Time.unscaledTime>keptUntil){kept.Clear();plainSet=false;keptCost=cost;keptUntil=Time.unscaledTime+5;}
        if(!m || !m.data){if(!plainSet){plain=Filter("");plainSet=true;FiltersBuilt++;}return plain;}
        if(!kept.TryGetValue(m.data.tribe,out var f)){f=Filter(m.data.tribe.ToString());kept[m.data.tribe]=f;FiltersBuilt++;}
        return f;
    }
    public static NavMeshQueryFilter Filter(string tribe)
    {
        var f=new NavMeshQueryFilter{agentTypeID=0,areaMask=NavMesh.AllAreas};
        for(int i=0;i<32;i++)f.SetAreaCost(i,NavMesh.GetAreaCost(i));
        if(!string.IsNullOrEmpty(tribe)){int a=Area(tribe);if(a>=0 && a!=Area(""))f.SetAreaCost(a,Mathf.Max(1,TrapTuning.Live.knownTrapCost));}
        return f;
    }
    // Drop-in for NavMesh.CalculatePath(a,b,NavMesh.AllAreas,path) in a brain's path planning.
    public static bool Path(MonsterBrain m,Vector3 a,Vector3 b,NavMeshPath path)=>NavMesh.CalculatePath(a,b,Filter(m),path);

    // ---- Marking ----------------------------------------------------------------------------------------------------
    // The volume for one trap: its floor footprint in the trap's own frame (centre, size), on the dungeon's surface.
    public static NavMeshModifierVolume Mark(NavMeshSurface surface,TrapMechanism t)
    {
        if(!surface || !t || !Footprint(t,out var centre,out var rot,out var size))return null;
        var go=new GameObject("TrapArea "+t.id);
        go.transform.SetParent(surface.transform,false);
        go.transform.SetPositionAndRotation(centre,rot);
        var v=go.AddComponent<NavMeshModifierVolume>();
        v.center=Vector3.zero;v.size=size;v.area=Area(t.owner);
        return v;
    }
    public static bool Footprint(TrapMechanism t,out Vector3 centre,out Quaternion rot,out Vector3 size)
    {
        centre=t.transform.position;rot=Quaternion.Euler(0,t.transform.eulerAngles.y,0);size=Vector3.zero;
        switch(t)
        {
            case SpikePit p:size=new Vector3(p.half.x*2+.2f,3,p.half.y*2+.2f);centre+=Vector3.up*.5f;return true;
            case Tripwire w:
            {
                var d=Vector3.ProjectOnPlane(w.b-w.a,Vector3.up);if(d.sqrMagnitude<.01f)return false;
                centre=(w.a+w.b)*.5f;rot=Quaternion.LookRotation(Vector3.Cross(Vector3.up,d.normalized));
                size=new Vector3(d.magnitude+.4f,3,1.2f);return true;
            }
            case TrapVariant v:
            {
                float r=v.data?v.data.radius:1.2f;size=new Vector3(r*2,3,r*2);centre+=Vector3.up*.5f;return true;
            }
        }
        return false;
    }
    // Rebuild the surface in the background so the areas take effect (traps are laid after the night's bake).
    public static void Refresh(NavMeshSurface surface)
    {
        if(!surface || !surface.navMeshData)return;
        if(Pending!=null && !Pending.isDone){again=surface;return;}
        Pending=surface.UpdateNavMesh(surface.navMeshData);Rebuilds++;
    }
    static NavMeshSurface again;
    // Called each frame by the director: a rebuild asked for while one was running starts when that one ends.
    public static void Tick(){if(again && (Pending==null || Pending.isDone)){var s=again;again=null;Refresh(s);}}
    public static bool Busy=>again || Pending!=null && !Pending.isDone;
}
