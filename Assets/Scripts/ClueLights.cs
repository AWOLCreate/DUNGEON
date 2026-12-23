using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Sections 24 and 41: a trap's clue stays readable in the dark without lifting the dark around it. In shaded places each
// nearby trap gets a small, shadowless light at each group of its clue parts (the glint on a cord, the seam round a plate catching
// what little light there is), sized to the clue and scaled by the place's shade, so open ruins get none and the deep
// gets the most. Nothing else in the room is lit by it: its reach is a little over a metre.
// Traps are found through TrapMechanism.All and their renderers named "Clue ..." (section 41's convention), read by
// reflection so this file does not depend on the trap code; tests may add a clue root to Extra.
public sealed class ClueLights : MonoBehaviour
{
    public static ClueLights Live {get;private set;}
    public static readonly List<Transform> Extra=new();
    readonly List<Light> pool=new();
    readonly List<(Transform root,Vector3 at,float size,Vector3 face,float k)> sites=new();
    float scanAt;
    System.Type trapType;System.Reflection.FieldInfo allField;bool looked;
    public int Lit {get;private set;}
    // The clue parts' combined bounds centre and size under a root, or false when it shows none.
    public static bool ClueBounds(Transform root,out Bounds b)
    {
        b=default;bool any=false;
        foreach(var r in root.GetComponentsInChildren<Renderer>())
        {
            if(!r.name.StartsWith("Clue") || !r.enabled || !r.gameObject.activeInHierarchy)continue;
            if(!any){b=r.bounds;any=true;}else b.Encapsulate(r.bounds);
        }
        return any;
    }
    // The clue parts grouped by the piece they belong to (section 41 builds each clue under its own part: the plate, the
    // launcher, the vent; loose marks sit on the trap itself): a dart trap's slab on the floor and its holes in the wall are
    // two groups, each with its own light, since one light between them reaches neither.
    static readonly Dictionary<Transform,int> groupOf=new();
    public static void ClueGroups(Transform root,List<Bounds> groups)
    {
        groups.Clear();groupOf.Clear();
        foreach(var r in root.GetComponentsInChildren<Renderer>())
        {
            if(!r.name.StartsWith("Clue") || !r.enabled || !r.gameObject.activeInHierarchy)continue;
            var key=r.transform.parent?r.transform.parent:r.transform;
            if(groupOf.TryGetValue(key,out int i)){var g=groups[i];g.Encapsulate(r.bounds);groups[i]=g;}
            else{groupOf[key]=groups.Count;groups.Add(r.bounds);}
        }
        // Pieces whose centres are within a metre share one light (a gas vent and the residue on the floor under it).
        for(int a=0;a<groups.Count;a++)
            for(int b=groups.Count-1;b>a;b--)
                if((groups[a].center-groups[b].center).sqrMagnitude<1){var g=groups[a];g.Encapsulate(groups[b]);groups[a]=g;groups.RemoveAt(b);}
    }
    readonly List<Bounds> groupScratch=new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(Live)return;
        var o=new GameObject("Clue lights");DontDestroyOnLoad(o);Live=o.AddComponent<ClueLights>();
    }
    IEnumerable<Transform> Traps()
    {
        if(!looked)
        {
            looked=true;
            foreach(var a in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                trapType=a.GetType("TrapMechanism");
                if(trapType!=null){allField=trapType.GetField("All");break;}
            }
        }
        if(allField?.GetValue(null) is IList all)foreach(var o in all)if(o is Component c && c)yield return c.transform;
        foreach(var t in Extra)if(t)yield return t;
    }
    // What a trap shows, found once (its renderers named "Clue ..." and the piece each belongs to) and read again every
    // few seconds: the half-second scan used to walk every renderer of every trap in the dungeon and read each one's name
    // (a new string each time), wherever the player stood.
    sealed class Parts{public Renderer[] clues;public Transform[] piece;public float readAt;}
    readonly Dictionary<Transform,Parts> partsOf=new();
    readonly List<Renderer> rendererScratch=new();
    static readonly Unity.Profiling.ProfilerMarker Marker=new("Light.ClueLights"),ScanMarker=new("Light.ClueLights.Scan");
    KistaWorld scannedIn;
    Parts PartsOf(Transform root)
    {
        if(partsOf.TryGetValue(root,out var p) && Time.unscaledTime<p.readAt)return p;
        p??=new Parts();
        root.GetComponentsInChildren(true,rendererScratch);
        int n=0;foreach(var r in rendererScratch)if(r.name.StartsWith("Clue"))n++;
        if(p.clues==null || p.clues.Length!=n){p.clues=new Renderer[n];p.piece=new Transform[n];}
        n=0;foreach(var r in rendererScratch)if(r.name.StartsWith("Clue")){p.clues[n]=r;p.piece[n]=r.transform.parent?r.transform.parent:r.transform;n++;}
        // A trap still building its clue is read again at the next scan; the rest every few seconds, spread out so the
        // traps near the eye are not all read in the same frame.
        p.readAt=n==0?0:Time.unscaledTime+4+(root.GetInstanceID()&255)/128f;
        partsOf[root]=p;
        return p;
    }
    // ClueGroups over the remembered parts: the same grouping, without walking the hierarchy.
    void Groups(Parts p,List<Bounds> groups)
    {
        groups.Clear();groupOf.Clear();
        for(int k=0;k<p.clues.Length;k++)
        {
            var r=p.clues[k];
            if(!r || !r.enabled || !r.gameObject.activeInHierarchy)continue;
            var key=p.piece[k];
            if(groupOf.TryGetValue(key,out int i)){var g=groups[i];g.Encapsulate(r.bounds);groups[i]=g;}
            else{groupOf[key]=groups.Count;groups.Add(r.bounds);}
        }
        for(int a=0;a<groups.Count;a++)
            for(int b=groups.Count-1;b>a;b--)
                if((groups[a].center-groups[b].center).sqrMagnitude<1){var g=groups[a];g.Encapsulate(groups[b]);groups[a]=g;groups.RemoveAt(b);}
    }
    void LateUpdate()
    {
        using var marker=Marker.Auto();
        var t=DepthLightTuning.Live;
        var cam=Camera.main;var w=KistaWorld.Live;
        if(!cam){for(int i=0;i<pool.Count;i++)pool[i].enabled=false;Lit=0;return;}
        var eye=cam.transform.position;
        if(Time.unscaledTime>=scanAt)
        {
            using var scan=ScanMarker.Auto();
            scanAt=Time.unscaledTime+.5f;
            sites.Clear();
            if(w!=scannedIn){scannedIn=w;partsOf.Clear();}
            // A trap is looked at only when it stands near enough for one of its clues to be in reach (a clue lies within
            // metres of its trap: the plate before a boulder's run, the launcher in the wall beside a slab).
            float near=(t.clueReach+30)*(t.clueReach+30);
            if(w)foreach(var root in Traps())
            {
                if((root.position-eye).sqrMagnitude>near)continue;
                Groups(PartsOf(root),groupScratch);
                foreach(var b in groupScratch)
                {
                    if((b.center-eye).sqrMagnitude>t.clueReach*t.clueReach)continue;
                    // The place is read here, twice a second, not every frame: clues do not move.
                    float k=Mathf.InverseLerp(t.clueFrom,1,w.LightAt(b.center,out var ls)?ls.shade:0);
                    if(k<=0)continue;
                    // A group standing in a wall (taller than it is thick): its light sits out from the wall face.
                    var e=b.extents;Vector3 face=Vector3.zero;
                    if(e.y>Mathf.Min(e.x,e.z)*2)face=e.x<e.z?Vector3.right:Vector3.forward;
                    sites.Add((root,b.center,b.extents.magnitude,face,k));
                }
            }
            sites.Sort((x,y)=>(x.at-eye).sqrMagnitude.CompareTo((y.at-eye).sqrMagnitude));
        }
        int n=0;
        foreach(var s in sites)
        {
            if(n>=t.clueLights || !s.root)break;
            float k=s.k;
            if(n>=pool.Count)
            {
                var l=new GameObject("Clue light").AddComponent<Light>();l.transform.SetParent(transform,false);
                l.type=LightType.Point;l.shadows=LightShadows.None;l.color=new Color(.9f,.84f,.72f);
                LightLife.Skip.Add(l);ShadowBudget.Fill.Add(l);pool.Add(l);
            }
            var light=pool[n++];
            // Just above the clue so its top faces catch it, reaching only a hand past the clue's own size.
            // A clue in a wall gets it out from the wall face, on the side the eye is on, so its face is lit and not the stone.
            var at=s.at+Vector3.up*(.25f+s.size*.3f);
            if(s.face!=Vector3.zero){at=s.at+s.face*(Vector3.Dot(eye-s.at,s.face)>=0?.35f:-.35f);}
            else
            {
                // And a little toward the eye, so the faces the eye sees are the lit ones: a clue on the front of a chest
                // (its lock plate) had the light over the middle of the lid, behind its own face (seed 3 r5.chest: the
                // clue read 0.072 with the light and without).
                var toEye=eye-s.at;toEye.y=0;float far=toEye.magnitude;
                if(far>.01f)at+=toEye/far*Mathf.Min(.45f,s.size*.7f);
            }
            light.transform.position=at;
            light.range=Mathf.Clamp(t.clueRange*.8f+s.size*.5f,.7f,1.8f);
            // A large clue gets the same light spread over more of it, not more light: the dark around it stays.
            light.intensity=1.15f*t.clueIntensity*k/Mathf.Max(1,s.size*1.5f);
            light.enabled=true;
        }
        for(int i=n;i<pool.Count;i++)if(pool[i].enabled)pool[i].enabled=false;
        Lit=n;
    }
}
