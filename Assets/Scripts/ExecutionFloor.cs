using System.Collections.Generic;
using UnityEngine;

// Keeps a slumping or falling body whole and on the floor (ExecutionBody lays its sag over the clip pose through this).
// The sag used to be the whole figure pushed down: legs, the weapon arm and the weapon went through the floor, and what
// still stuck out (a Scavenger's club) stood there as if nobody held it. Now, for a body with two legs:
//  - the hips come down and the legs fold under them: standing sags keep their feet planted, knees go down on the floor;
//  - an arm that would reach under the floor is lifted at the shoulder, and whatever the hand holds comes with it;
//  - last, the figure is lifted by whatever would still be under the floor.
// Every joint turned here is given back on the next frame before the clip plays on, so nothing piles up.
// Bodies are measured by their joints with a thickness for each (the meshes are not readable in a build).
public sealed class ExecutionFloor
{
    sealed class Leg{public Transform thigh,shin,foot;public Vector3 foot0;public Quaternion turn0;public float upper,lower;}
    readonly Transform root;
    readonly float height;
    readonly List<(Transform t,float r)> body=new();
    readonly List<(Transform t,float r)>[] arms={new(),new()};
    readonly Transform[] shoulders=new Transform[2];
    readonly Leg[] legs;
    readonly List<(Transform t,Quaternion wrote,Quaternion was)> turned=new();
    float low0;
    public bool Legged=>legs!=null;
    // For trials: how far the arms were lifted (degrees) and the figure raised (metres) on the last frame.
    public float Raised {get;private set;}
    public float Lifted {get;private set;}

    public ExecutionFloor(Transform visual,float height)
    {
        root=visual;this.height=height;
        var by=new Dictionary<string,Transform>();
        foreach(var t in visual.GetComponentsInChildren<Transform>(true))by.TryAdd(t.name,t);
        Transform J(string n)=>by.TryGetValue(n,out var t)?t:null;
        foreach(var kv in by)
        {
            float r=Thick(kv.Key);
            if(r<0)continue;
            int arm=Under(kv.Value,J("ArmL"))?0:Under(kv.Value,J("ArmR"))?1:-1;
            if(arm>=0)arms[arm].Add((kv.Value,r*height));else body.Add((kv.Value,r*height));
        }
        shoulders[0]=J("ArmL");shoulders[1]=J("ArmR");
        var made=new List<Leg>();
        foreach(var s in new[]{"L","R"})
        {
            var l=new Leg{thigh=J("Thigh"+s),shin=J("Shin"+s),foot=J("Foot"+s)};
            if(!l.thigh || !l.shin || !l.foot)continue;
            l.upper=Vector3.Distance(l.thigh.position,l.shin.position);l.lower=Vector3.Distance(l.shin.position,l.foot.position);
            made.Add(l);
        }
        legs=made.Count==2?made.ToArray():null;
    }
    static bool Under(Transform t,Transform top){for(;t;t=t.parent)if(top && t==top)return true;return false;}
    // Half the body's thickness at a joint, as a share of its height; -1 for what is not a joint.
    static float Thick(string n)
    {
        if(n=="Hip" || n=="Chest")return .1f;
        if(n=="Head")return .12f;
        if(n=="Neck")return .08f;
        if(n=="Tip")return .03f;
        if(n.StartsWith("Thigh") || n.StartsWith("Shin") || n.StartsWith("Arm"))return .06f;
        if(n.StartsWith("Elbow") || n.StartsWith("Palm"))return .05f;
        if(n.StartsWith("Foot"))return .035f;
        if(n.StartsWith("Digit") || n.StartsWith("Knuckle"))return .03f;
        return -1;
    }
    // Before the clip plays on: every joint turned last frame back as it was, unless the clip has written it since.
    public void Undo()
    {
        for(int i=turned.Count-1;i>=0;i--){var (t,wrote,was)=turned[i];if(t && t.localRotation==wrote)t.localRotation=was;}
        turned.Clear();Raised=Lifted=0;
    }
    // The clip's own pose, before the sag: where the feet stand, and how low it already lies.
    public void Remember(float floor)
    {
        if(legs!=null)foreach(var l in legs){l.foot0=l.foot.position;l.turn0=l.foot.rotation;}
        low0=Mathf.Min(0,Low()-floor);
    }
    float Trunk()
    {
        float y=float.MaxValue;
        foreach(var (t,r) in body)if(t)y=Mathf.Min(y,t.position.y-r);
        return y;
    }
    float Low()
    {
        float y=Trunk();
        foreach(var a in arms)foreach(var (t,r) in a)if(t)y=Mathf.Min(y,t.position.y-r);
        return y;
    }
    void Turn(Transform t,Quaternion world)
    {
        var was=t.localRotation;
        for(int i=0;i<turned.Count;i++)if(turned[i].t==t){was=turned[i].was;turned.RemoveAt(i);break;}
        t.rotation=world;
        turned.Add((t,t.localRotation,was));
    }
    // After the sag is on the root. plant: the feet stay where they stood; kneel 0..1 for each leg: its knee goes to the floor.
    public void Settle(float floor,Vector3 forward,Vector3 slide,bool plant,float kneelL,float kneelR)
    {
        float least=floor+low0;
        for(int pass=0;pass<2;pass++)
        {
            if(plant && legs!=null)for(int i=0;i<2;i++)Plant(legs[i],floor,forward,slide,i==0?kneelL:kneelR);
            // The trunk first, then the arms from where the shoulders really are.
            float trunk=least-Trunk();
            if(trunk>.001f){root.position+=Vector3.up*trunk;Lifted+=trunk;if(plant && legs!=null)for(int i=0;i<2;i++)Plant(legs[i],floor,forward,slide,i==0?kneelL:kneelR);}
            for(int a=0;a<2;a++)Raise(a,least);
            float under=least-Low();
            if(under<=.001f)return;
            root.position+=Vector3.up*under;Lifted+=under;
        }
        if(plant && legs!=null)for(int i=0;i<2;i++)Plant(legs[i],floor,forward,slide,i==0?kneelL:kneelR);
    }
    void Plant(Leg l,float floor,Vector3 forward,Vector3 slide,float kneel)
    {
        var hip=l.thigh.position;
        var goal=l.foot0+slide;
        if(kneel>0)
        {
            // Knee under and a little ahead of the hip, shin lying back along the floor.
            float up=floor+height*.055f,drop=Mathf.Clamp(hip.y-up,0,l.upper);
            var knee=hip+forward*Mathf.Sqrt(Mathf.Max(0,l.upper*l.upper-drop*drop));
            var back=new Vector3(knee.x,floor+height*.045f,knee.z)-forward*l.lower*.98f;
            goal=Vector3.Lerp(goal,back,kneel);
        }
        var to=goal-hip;float d=Mathf.Clamp(to.magnitude,Mathf.Abs(l.upper-l.lower)+.01f,(l.upper+l.lower)*.999f);
        if(to.sqrMagnitude<1e-6f)return;
        to.Normalize();
        // The knee bends forward.
        float along=(l.upper*l.upper-l.lower*l.lower+d*d)/(2*d),off=Mathf.Sqrt(Mathf.Max(0,l.upper*l.upper-along*along));
        var bend=Vector3.ProjectOnPlane(forward,to);
        if(bend.sqrMagnitude<1e-4f)bend=Vector3.ProjectOnPlane(Vector3.up,to);
        var at=hip+to*along+bend.normalized*off;
        Turn(l.thigh,Quaternion.FromToRotation(l.shin.position-hip,at-hip)*l.thigh.rotation);
        Turn(l.shin,Quaternion.FromToRotation(l.foot.position-l.shin.position,hip+to*d-l.shin.position)*l.shin.rotation);
        // A planted foot stays flat; a kneeling one lies on its instep, toes back.
        Turn(l.foot,Quaternion.Slerp(l.turn0,Quaternion.AngleAxis(160,Vector3.Cross(Vector3.up,forward))*l.turn0,kneel));
    }
    void Raise(int a,float least)
    {
        var s=shoulders[a];
        if(!s)return;
        for(int k=0;k<4;k++)
        {
            float worst=0;Vector3 at=default;
            foreach(var (t,r) in arms[a])
            {
                if(!t || t==s)continue;
                float under=least-(t.position.y-r);
                if(under>worst){worst=under;at=t.position;}
            }
            if(worst<=.002f)return;
            var reach=at-s.position;var flat=Vector3.ProjectOnPlane(reach,Vector3.up);
            // Straight down: swing it out to the front.
            if(flat.sqrMagnitude<.0025f)flat=root.forward;
            float len=reach.magnitude,now=Mathf.Asin(Mathf.Clamp(reach.y/len,-1,1)),want=Mathf.Asin(Mathf.Clamp((reach.y+worst)/len,-1,1));
            float turn=Mathf.Min((want-now)*Mathf.Rad2Deg,75);
            Turn(s,Quaternion.AngleAxis(turn,Vector3.Cross(flat,Vector3.up).normalized)*s.rotation);
            Raised+=turn;
        }
    }
}
