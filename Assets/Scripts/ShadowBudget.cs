using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Which torches, braziers, lamps and spells throw shadows. Every one of them could, but a point light draws the things round
// it six times over, so only the few that matter most to what is on screen do: the brightest and nearest whose light falls
// into the picture, by the Shadow quality setting (Off 0, Low 2, Medium 4, High 8), at a resolution that always fits the
// atlas (RR-010). A light needs no setting of its own to take part. Left out are:
//   Fill      light that stands for no flame or lamp (the eyes' faint sight in the dark, a clue's glimmer), added by its maker
//   small     anything that reaches less than Least metres
//   carried   a glow inside a creature or a player, which its own body would put out; one whose maker sets its shadows on
//             (a torch in the hand, the Colossus's furnace) takes part
// A shadow comes and goes over a third of a second where it can be seen, so none pops when the order changes.
public sealed class ShadowBudget : MonoBehaviour
{
    public static readonly int[] Lights={0,2,4,8};
    public static readonly int[] Atlas={1024,1024,4096,4096};
    public const float Least=3.5f,Fade=.35f;
    // Tests: this many whatever the setting (negative: off).
    public static int Limit=-1;
    public static int Allowed=>Limit>=0?Limit:Lights[Mathf.Clamp(GameSettings.Shadows,0,3)];
    public static int Casting {get;private set;}
    // A light that makes the place it shines on (the moon in the throne hall stands far outside it). It casts besides the
    // others, at twice their resolution, while the camera is there. The place is the light's parent.
    public static readonly HashSet<Light> Key=new();
    public static readonly HashSet<Light> Fill=new();
    static bool Here(Light l,Vector3 at)=>!l.transform.parent || (l.transform.parent.position-at).sqrMagnitude<60*60;

    sealed class Entry{public Light light;public bool own,on,seen,wanted;public float share,strength,wrote=float.NaN,score;}
    static readonly Dictionary<Light,Entry> known=new();
    static readonly List<Entry> live=new(),order=new();
    static readonly List<Light> dead=new();
    static readonly Plane[] view=new Plane[6];
    static readonly System.Comparison<Entry> Most=(a,b)=>b.score.CompareTo(a.score);
    static readonly System.Reflection.FieldInfo Tier=typeof(UniversalAdditionalLightData).GetField("m_AdditionalLightsShadowResolutionTier",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    public static bool TierSet=>Tier!=null;
    static readonly Unity.Profiling.ProfilerMarker Marker=new("Light.ShadowBudget");
    int stamp=-1,quality=-1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        known.Clear();live.Clear();
        var go=new GameObject("Shadow budget");DontDestroyOnLoad(go);go.AddComponent<ShadowBudget>();
        SceneManager.sceneLoaded+=(s,m)=>{Key.RemoveWhere(l=>!l);Fill.RemoveWhere(l=>!l);};
    }
    static void Scan(List<Light> roster)
    {
        dead.Clear();foreach(var k in known.Keys)if(!k)dead.Add(k);foreach(var k in dead)known.Remove(k);
        live.Clear();
        foreach(var l in roster)
        {
            if(!l || l.type!=LightType.Point && l.type!=LightType.Spot)continue;
            if(!known.TryGetValue(l,out var e))
            {
                e=new Entry{light=l,own=l.shadows!=LightShadows.None};known[l]=e;
                Resolve(e);
            }
            // Asked for by its maker after it was first seen.
            else if(!e.on && l.shadows!=LightShadows.None)e.own=true;
            if(Fill.Contains(l) || (l.cullingMask&1)==0 || !e.own && !Key.Contains(l) && (l.range<Least || l.GetComponentInParent<Health>()))
            {
                if(e.on)Set(e,false);
                continue;
            }
            live.Add(e);
        }
    }
    // The tier has no public setter; its serialized field takes the value (Low 256, Medium 512, High 1024 in the pipeline asset).
    static void Resolve(Entry e)
    {
        var l=e.light;var data=l.GetComponent<UniversalAdditionalLightData>();if(!data)data=l.gameObject.AddComponent<UniversalAdditionalLightData>();
        int tier=(GameSettings.Shadows>=2?1:0)+(Key.Contains(l)?1:0);
        Tier?.SetValue(data,tier==0?UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow:tier==1?UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium:UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
    }
    static void Set(Entry e,bool on)
    {
        e.on=on;if(!on)e.share=0;
        e.light.shadows=on?LightShadows.Soft:LightShadows.None;
        if(!on && !float.IsNaN(e.wrote)){e.light.shadowStrength=e.strength;e.wrote=float.NaN;}
    }
    // After the lights have been moved and flickered for the frame, before it is drawn.
    void LateUpdate()
    {
        using var marker=Marker.Auto();
        var roster=LightRoster.All;
        if(stamp!=LightRoster.Stamp){stamp=LightRoster.Stamp;Scan(roster);}
        if(quality!=GameSettings.Shadows){quality=GameSettings.Shadows;foreach(var e in known.Values)if(e.light)Resolve(e);}
        var cam=Camera.main;if(cam)Choose(cam,Mathf.Max(Time.deltaTime,Time.unscaledDeltaTime));
    }
    // For a picture taken outside play: every light there is, and no fade.
    public static void Settle(Camera cam)
    {
        known.Clear();Scan(new List<Light>(FindObjectsByType<Light>(FindObjectsSortMode.None)));Choose(cam,Fade*2);
    }
    static void Choose(Camera cam,float time)
    {
        var eye=cam.transform.position;GeometryUtility.CalculateFrustumPlanes(cam,view);
        int allowed=Allowed;float step=time/Fade;
        order.Clear();
        foreach(var e in live)
        {
            var l=e.light;if(!l)continue;
            e.wanted=false;e.score=0;
            bool was=e.seen;e.seen=false;
            if(l.isActiveAndEnabled && l.intensity>.01f)
            {
                if(Key.Contains(l))
                {
                    // Besides the count; shadows switched off are off for it too.
                    bool cast=allowed>0 && Here(l,eye);
                    if(cast!=e.on || (l.shadows!=LightShadows.None)!=cast)Set(e,cast);
                    continue;
                }
                var at=l.transform.position;float reach=l.range;
                e.seen=true;for(int i=0;i<6;i++)if(view[i].GetDistanceToPoint(at)<-reach){e.seen=false;break;}
                if(e.seen)
                {
                    // What it gives to things near the eye; one that already casts keeps its place against an equal.
                    e.score=l.intensity*l.color.maxColorComponent/(6+(at-eye).sqrMagnitude)*(e.on?1.35f:1);
                    if(!was && !e.on)e.share=1;      // it comes into the picture with its shadows
                    order.Add(e);
                }
            }
            if(!e.seen && (e.on || l.shadows!=LightShadows.None))Set(e,false);
        }
        order.Sort(Most);
        for(int i=0;i<order.Count && i<allowed;i++)order[i].wanted=true;
        int taken=0;
        foreach(var e in order)
        {
            if(!e.on)continue;
            e.share=Mathf.Clamp01(e.share+(e.wanted?step:-step));
            if(allowed==0 || !e.wanted && e.share<=0)Set(e,false);else taken++;
        }
        for(int i=0;i<order.Count;i++)
        {
            var e=order[i];
            if(!e.on && e.wanted && taken<allowed){Set(e,true);taken++;}
            else if(!e.on){e.share=0;if(e.light.shadows!=LightShadows.None)Set(e,false);}
            if(!e.on)continue;
            // How dark its shadows are is its maker's to say; the fade is laid over that.
            float has=e.light.shadowStrength;if(float.IsNaN(e.wrote) || !Mathf.Approximately(has,e.wrote))e.strength=has;
            float want=e.strength*Mathf.SmoothStep(0,1,e.share);
            if(!Mathf.Approximately(has,want))e.light.shadowStrength=want;e.wrote=e.light.shadowStrength;
        }
        Casting=taken;
    }
}
