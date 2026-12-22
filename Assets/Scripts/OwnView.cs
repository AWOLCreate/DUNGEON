using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// What a player's own first-person camera does not draw of their body and gear (the held weapon, a helm, the face and hair) while
// it still casts its shadow. Hidden as that camera begins, shown again as it ends, so nothing else ever finds a part half hidden.
// A part that casts no shadow of its own (a bow's string, the frame of a carried light) is simply not drawn.
// Seen from outside (the third-person view uses the same camera) nothing is hidden: the helm and the hair are on the head.
public static class OwnView
{
    static readonly Dictionary<Renderer,ShadowCastingMode> was=new();
    // Set each frame by the third-person view.
    public static bool Outside;
    public static void Hide(Renderer r,bool hidden,bool casts=true)
    {
        if(!r || hidden && Outside)return;
        if(hidden)
        {
            if(was.ContainsKey(r))return;
            var mode=r.shadowCastingMode;
            if(!casts || mode==ShadowCastingMode.Off){was[r]=ShadowCastingMode.Off;r.forceRenderingOff=true;}
            else{was[r]=mode;r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;}
        }
        else if(was.Remove(r,out var mode))
        {
            if(r.forceRenderingOff)r.forceRenderingOff=false;else r.shadowCastingMode=mode;
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear(){was.Clear();Outside=false;}
}
