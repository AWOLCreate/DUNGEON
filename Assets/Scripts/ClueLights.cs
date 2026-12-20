using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Sections 24 and 41: a trap's clue stays readable in the dark without lifting the dark around it. In shaded places each
// nearby trap gets one small, shadowless light at its clue parts (the glint on a cord, the seam round a plate catching
// what little light there is), sized to the clue and scaled by the place's shade, so open ruins get none and the deep
// gets the most. Nothing else in the room is lit by it: its reach is a little over a metre.
// Traps are found through TrapMechanism.All and their renderers named "Clue ..." (section 41's convention), read by
// reflection so this file does not depend on the trap code; tests may add a clue root to Extra.
public sealed class ClueLights : MonoBehaviour
{
    public static ClueLights Live {get;private set;}
    public static readonly List<Transform> Extra=new();
    readonly List<Light> pool=new();
    readonly List<(Transform root,Vector3 at,float size)> sites=new();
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
    void LateUpdate()
    {
        var t=DepthLightTuning.Live;
        var cam=Camera.main;var w=KistaWorld.Live;
        if(Time.unscaledTime>=scanAt)
        {
            scanAt=Time.unscaledTime+.5f;
            sites.Clear();
            if(cam && w)foreach(var root in Traps())
            {
                if(!ClueBounds(root,out var b))continue;
                if((b.center-cam.transform.position).sqrMagnitude>t.clueReach*t.clueReach)continue;
                sites.Add((root,b.center,b.extents.magnitude));
            }
            sites.Sort((x,y)=>(x.at-cam.transform.position).sqrMagnitude.CompareTo((y.at-cam.transform.position).sqrMagnitude));
        }
        int n=0;
        foreach(var s in sites)
        {
            if(n>=t.clueLights || !s.root)break;
            float shade=w && w.LightAt(s.at,out var ls)?ls.shade:0;
            float k=Mathf.InverseLerp(t.clueFrom,1,shade);
            if(k<=0)continue;
            if(n>=pool.Count)
            {
                var l=new GameObject("Clue light").AddComponent<Light>();l.transform.SetParent(transform,false);
                l.type=LightType.Point;l.shadows=LightShadows.None;l.color=new Color(.9f,.84f,.72f);
                LightLife.Skip.Add(l);pool.Add(l);
            }
            var light=pool[n++];
            // Just above the clue so its top faces catch it, reaching only a hand past the clue's own size.
            light.transform.position=s.at+Vector3.up*(.25f+s.size*.3f);
            light.range=Mathf.Clamp(t.clueRange+s.size,.8f,2.6f);
            light.intensity=t.clueIntensity*k;
            light.enabled=true;
        }
        for(int i=n;i<pool.Count;i++)pool[i].enabled=false;
        Lit=n;
    }
}
