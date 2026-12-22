using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// RR-010: torches, lanterns and fires each cast point-light shadows (six shadow maps a light). With many in view URP
// shrank them to fit its shadow atlas and said so in the log every frame. Now only the nearest few lights cast
// shadows, by the Shadow quality setting (Off 0, Low 1, Medium 2, High 4), at a resolution that always fits the atlas.
// A light that never cast shadows is left alone; one that did gets them back when it is among the nearest again.
public sealed class ShadowBudget : MonoBehaviour
{
    public static readonly int[] Lights={0,1,2,4};
    public static readonly int[] Atlas={1024,1024,2048,4096};
    public static int Allowed=>Lights[Mathf.Clamp(GameSettings.Shadows,0,3)];
    public static int Casting {get;private set;}
    // A light that makes the place it shines on (the moon in the throne hall stands far outside it) and comes before any torch
    // while the camera is there. The place is the light's parent.
    public static readonly HashSet<Light> Key=new();
    static float Far(Light l,Vector3 at)=>Key.Contains(l) && l.transform.parent?Mathf.Max(0,(l.transform.parent.position-at).magnitude-40)*Mathf.Max(0,(l.transform.parent.position-at).magnitude-40):(l.transform.position-at).sqrMagnitude;
    static readonly HashSet<Light> casters=new();
    static readonly List<Light> live=new();
    static readonly List<(float d,Light l)> order=new();
    static readonly System.Reflection.FieldInfo Tier=typeof(UniversalAdditionalLightData).GetField("m_AdditionalLightsShadowResolutionTier",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    public static bool TierSet=>Tier!=null;
    float nextScan,nextSort;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){var go=new GameObject("Shadow budget");DontDestroyOnLoad(go);go.AddComponent<ShadowBudget>();SceneManager.sceneLoaded+=(s,m)=>{casters.Clear();Key.RemoveWhere(l=>!l);};}
    void Update()
    {
        if(Time.unscaledTime>=nextScan)
        {
            nextScan=Time.unscaledTime+1;
            live.Clear();
            foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if(l.type!=LightType.Point && l.type!=LightType.Spot)continue;
                if(l.shadows!=LightShadows.None && casters.Add(l))
                {
                    var data=l.GetComponent<UniversalAdditionalLightData>();if(!data)data=l.gameObject.AddComponent<UniversalAdditionalLightData>();
                    // The tier has no public setter; its serialized field takes the value (Low 256, Medium 512 in the pipeline asset).
                    Tier?.SetValue(data,GameSettings.Shadows>=2?UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium:UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
                }
                if(casters.Contains(l))live.Add(l);
            }
        }
        if(Time.unscaledTime<nextSort)return;
        nextSort=Time.unscaledTime+.25f;
        var cam=Camera.main;Vector3 at=cam?cam.transform.position:Vector3.zero;
        order.Clear();
        foreach(var l in live)if(l)order.Add((l.isActiveAndEnabled?Far(l,at):float.MaxValue,l));
        order.Sort((a,b)=>a.d.CompareTo(b.d));
        int allowed=Allowed;Casting=0;
        for(int i=0;i<order.Count;i++)
        {
            bool cast=i<allowed && order[i].d<float.MaxValue;
            var want=cast?LightShadows.Soft:LightShadows.None;
            if(order[i].l.shadows!=want)order[i].l.shadows=want;
            if(cast)Casting++;
        }
    }
}
