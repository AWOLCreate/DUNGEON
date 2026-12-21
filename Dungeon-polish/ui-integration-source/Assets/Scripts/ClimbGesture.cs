using System.Collections.Generic;
using StarterAssets;
using UnityEngine;

// Spec 162, ladder traversal: the climber goes up hand over hand. Two authored poses (Art/PhaseVIII/cast_pose.py,
// ClimbLeftHigh and ClimbRightHigh in DungeonCast.txt) alternate with the height climbed, one hand reaching for the rung
// above while the other pulls at the chest; the hands change over every two rungs' worth of climb, easing through
// the middle and holding at the ends. The arms take the pose as the climber mounts and let go of it on stepping off.
public sealed class ClimbGesture
{
    const float Rung=.3f;
    static readonly Dictionary<int,ClimbGesture> live=new();
    readonly Transform body;
    readonly FirstPersonController climber;
    readonly Dictionary<string,Transform> bones=new();
    float weight;
    public static float WeightOf(Component owner)=>owner && live.TryGetValue(owner.GetInstanceID(),out var g)?g.weight:0;
    public static string Reaching(Component owner)=>owner && live.TryGetValue(owner.GetInstanceID(),out var g) && g.weight>0
        ?(Phase(g.climber.ClimbHeight)>.5f?"Left":"Right"):"";
    ClimbGesture(Component owner)
    {
        body=owner.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual") is Transform b?b:owner.transform;
        climber=owner.GetComponent<FirstPersonController>();
    }
    // 1 with the left hand high, 0 with the right; eased so each hand rests a moment on its rung.
    static float Phase(float height)
    {
        float s=.5f+.5f*Mathf.Cos(height/(2*Rung)*Mathf.PI*2);
        return s*s*(3-2*s);
    }
    // Called once the body has its pose for the frame.
    public static void After(Component owner)
    {
        if(!owner || !CastPose.Has("ClimbLeftHigh"))return;
        int id=owner.GetInstanceID();
        if(!live.TryGetValue(id,out var g))
        {
            if(!owner.TryGetComponent<FirstPersonController>(out var c) || !c.Climbing)return;
            live[id]=g=new ClimbGesture(owner);
        }
        g.Apply(Mathf.Min(Time.deltaTime,.05f));
    }
    Transform Bone(string name)
    {
        if(!bones.TryGetValue(name,out var t))
        {
            foreach(var x in body.GetComponentsInChildren<Transform>())if(x.name==name){t=x;break;}
            bones[name]=t;
        }
        return t;
    }
    static readonly string[] Arm={"UpperArm","LowerArm","Hand","Index1","Index2","Index3","Middle1","Middle2","Middle3",
        "Ring1","Ring2","Ring3","Little1","Little2","Little3","Thumb1","Thumb2","Thumb3"};
    void Apply(float dt)
    {
        bool on=climber && climber.Climbing;
        weight=Mathf.MoveTowards(weight,on?1:0,dt*(on?7:5));
        if(weight<=0)return;
        float w=weight*weight*(3-2*weight),left=Phase(climber?climber.ClimbHeight:0);
        foreach(var side in new[]{"Left","Right"})
            foreach(var part in Arm)
            {
                string name=side+part;
                var t=Bone(name);
                if(!t || !CastPose.Local("ClimbLeftHigh",name,out var a) || !CastPose.Local("ClimbRightHigh",name,out var b))continue;
                t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.Slerp(b,a,left),w);
            }
    }
}
