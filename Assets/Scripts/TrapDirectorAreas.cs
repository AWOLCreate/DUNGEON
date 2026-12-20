using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;

// The trap director's part of TrapPaths: each placed trap's floor carries its NavMesh area, kept in step with the trap's
// owner (a Scavenger group covering a pit or laying a wire takes it over) and removed when the trap is destroyed.
public sealed partial class TrapDirector
{
    readonly Dictionary<TrapMechanism,(NavMeshModifierVolume v,string owner)> marked=new();
    float nextAreas;
    public NavMeshModifierVolume AreaOf(TrapMechanism t)=>t && marked.TryGetValue(t,out var m)?m.v:null;

    void Areas(KistaWorld w,bool now=false)
    {
        TrapPaths.Tick();
        if(!now && Time.unscaledTime<nextAreas)return;
        nextAreas=Time.unscaledTime+.5f;
        var surface=w?w.GetComponentInChildren<NavMeshSurface>():null;
        if(!surface)return;
        bool changed=false;
        foreach(var t in Placed)
        {
            if(!t)continue;
            bool gone=t.State==TrapState.Destroyed;
            marked.TryGetValue(t,out var m);
            if(gone){if(m.v){Destroy(m.v.gameObject);marked.Remove(t);changed=true;}continue;}
            if(!m.v){var v=TrapPaths.Mark(surface,t);if(v){marked[t]=(v,t.owner);changed=true;}continue;}
            if(m.owner!=t.owner){m.v.area=TrapPaths.Area(t.owner);marked[t]=(m.v,t.owner);changed=true;}
        }
        foreach(var dead in marked.Keys.Where(k=>!k).ToList()){var v=marked[dead].v;if(v)Destroy(v.gameObject);marked.Remove(dead);changed=true;}
        if(changed)TrapPaths.Refresh(surface);
    }
}
