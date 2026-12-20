using System.Collections.Generic;
using UnityEngine;

// The players in the scene, looked up a few times a second instead of by every creature on every scan (section 49.10).
// Entries are the active PlayerAttack bodies with their Health; a body switched off or destroyed since the last
// refresh is skipped by the callers' own checks (Active), and a new one is found within Every seconds.
public static class LivingPlayers
{
    public static float Every=.25f;
    public static int Refreshes {get;private set;}
    static readonly List<(PlayerAttack body,Health life)> all=new();
    static readonly List<PlayerAttack> bodies=new();
    static float next=-1;static int frame=-1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){all.Clear();bodies.Clear();next=-1;frame=-1;}
    public static List<(PlayerAttack body,Health life)> All
    {
        get
        {
            if(Time.frameCount!=frame)
            {
                frame=Time.frameCount;
                bool stale=Time.unscaledTime>=next || all.Count==0;
                if(!stale)foreach(var e in all)if(!e.body){stale=true;break;}
                if(stale)Refresh();
                bodies.Clear();
                foreach(var e in all)if(Active(e))bodies.Add(e.body);
            }
            return all;
        }
    }
    // The active player bodies this frame: what FindObjectsByType<PlayerAttack>(Exclude) would return, without the array.
    public static List<PlayerAttack> Bodies{get{_=All;return bodies;}}
    public static void Refresh()
    {
        all.Clear();next=Time.unscaledTime+Every;Refreshes++;
        foreach(var p in Object.FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude))
            if(p.TryGetComponent<Health>(out var h))all.Add((p,h));
    }
    public static bool Active(in (PlayerAttack body,Health life) e)=>e.body && e.body.isActiveAndEnabled && e.life;
    // Living players right now (solo: 1). Never less than 1 for anything that scales by it.
    public static int Count{get{int n=0;foreach(var e in All)if(Active(e) && !e.life.IsDead)n++;return n;}}
}

// "Is this under a T?" without garbage. In the editor GetComponentInParent<T>() allocates whenever the answer is no
// (the placeholder null object); line-of-sight and light tests ask it for every collider a ray crosses.
public static class Parented<T> where T:Component
{
    static readonly List<T> found=new(4);
    public static bool Has(Component c)
    {
        if(!c)return false;
        c.GetComponentsInParent(false,found);
        bool any=found.Count>0;found.Clear();
        return any;
    }
}
