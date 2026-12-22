using System;
using System.Collections.Generic;
using UnityEngine;

// Keeps the body full where it bends. Laid over the finished pose each frame, after the gait, the weapon hold, the casts and
// the injured carriage. It comes after WornGear (10900), which measures the torso from the shoulder joints and must see them
// level, and before the fitted armour (10960) and the first-person view (11000), which copy the bones.
//   Collarbones: the clips and holds leave them all but still, so a raised or reaching arm creased at its root. Here the shoulder
//   goes with the arm: up as it rises, forward as it reaches, back as it is drawn back. The upper arm and forearm turn to suit
//   and the hand is put back where the pose had it, at the same angle, so grips, aim and contact are untouched.
//   Helper bones: one at each shoulder, elbow, hip and knee carries part of that joint's turn, and one in each upper arm part of
//   its roll. Skin blended through them keeps its thickness; blended straight from one bone to the next, it pinches.
// Writes: both Shoulders, the UpperArms, LowerArms and Hands below them (only to keep the hands in place), and the ten helper
// bones, which nothing else writes. A dead body belongs to the ragdoll: only the helpers are written then.
// No bone is moved in its parent or scaled. Each answer is worked out from the pose given, never from the last answer.
[DefaultExecutionOrder(10910)]
[DisallowMultipleComponent]
public sealed class JointFollow : MonoBehaviour
{
    // Trials only: writes nothing at all, for the trial that watches who writes which bone. The helpers then stay where they were,
    // so the skin at the joints looks wrong meanwhile.
    public static bool Still;
    // Degrees at the end of the arm's travel: up with a raised arm, forward with a reaching one, back with one drawn back.
    public const float Lift=24,Ahead=14,Behind=7;
    // For trials: how far the last frame moved a hand (metres) and turned it (degrees), and how far it lifted a shoulder (degrees).
    public float HandShift {get;private set;}
    public float HandTurn {get;private set;}
    public float Lifted {get;private set;}
    public int Helpers=>shares.Count;

    sealed class Arm
    {
        public readonly Transform[] joint=new Transform[4];      // Shoulder, UpperArm, LowerArm, Hand
        public readonly Quaternion[] given=new Quaternion[4],wrote=new Quaternion[4];
        public Vector3 raise,reach;                              // axes the shoulder turns about, in the body's rest frame
        public bool laid;
    }
    sealed class Share
    {
        public Transform near,far,help;
        public Quaternion farRest,helpRest;                      // at rest, in the near bone's frame
        public Vector3 axis;                                     // the far bone's length at rest, in the near bone's frame
        public float bend,roll,limit,side;
    }
    readonly Arm[] arms=new Arm[2];
    readonly List<Share> shares=new();
    Animator animator;Transform chest;Quaternion chestRest;bool bound,tried;

    // How a first-person copy of the arm carries a helper: 1 with the upper arm, 2 at the elbow, 0 not a helper of the arm.
    public static int Rides(string bone)=>bone.EndsWith("ShoulderHelp") || bone.EndsWith("ArmTwist")?1:bone.EndsWith("ElbowHelp")?2:0;

    bool Bind()
    {
        if(tried)return bound;
        tried=true;
        animator=GetComponent<Animator>();
        SkinnedMeshRenderer skin=null;
        foreach(var s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!s.sharedMesh || !Array.Exists(s.bones,b=>b && b.name=="Hips"))continue;
            if(!skin)skin=s;
            if(Array.Exists(s.bones,b=>b && b.name=="LeftElbowHelp")){skin=s;break;}
        }
        if(!skin)return false;
        // Rest is read from the skin's own bind poses, in this object's axes (x right, y up, z ahead).
        var bones=skin.bones;var binds=skin.sharedMesh.bindposes;var place=transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
        var at=new Dictionary<string,Transform>();var turn=new Dictionary<string,Quaternion>();var spot=new Dictionary<string,Vector3>();
        for(int i=0;i<bones.Length && i<binds.Length;i++)
        {
            if(!bones[i])continue;
            var m=place*binds[i].inverse;
            at[bones[i].name]=bones[i];turn[bones[i].name]=Quaternion.LookRotation(m.GetColumn(2),m.GetColumn(1));spot[bones[i].name]=m.GetColumn(3);
        }
        if(at.TryGetValue("Chest",out chest))
        {
            chestRest=turn["Chest"];
            for(int k=0;k<2;k++)
            {
                string s=k==0?"Left":"Right";var a=new Arm();int n=0;
                foreach(var part in new[]{"Shoulder","UpperArm","LowerArm","Hand"})if(at.TryGetValue(s+part,out var t))a.joint[n++]=t;
                if(n<4)continue;
                var outward=k==0?Vector3.left:Vector3.right;
                a.raise=Vector3.Cross(outward,Vector3.up);a.reach=Vector3.Cross(outward,Vector3.forward);
                arms[k]=a;
            }
        }
        for(int k=0;k<2;k++)
        {
            string s=k==0?"Left":"Right";
            void Add(string help,string near,string far,string next,float bend,float roll,float limit)
            {
                if(!at.TryGetValue(help,out var h) || !at.TryGetValue(near,out var n) || !at.TryGetValue(far,out var f) || !spot.ContainsKey(next))return;
                var into=Quaternion.Inverse(turn[near]);
                // The mirror of a turn on one side turns the other way on the other; side makes the roll's limit read alike on both.
                shares.Add(new Share{near=n,far=f,help=h,farRest=into*turn[far],helpRest=into*turn[help],axis=into*(spot[next]-spot[far]).normalized,bend=bend,roll=roll,limit=limit,side=k==0?-1:1});
            }
            Add(s+"ShoulderHelp",s+"Shoulder",s+"UpperArm",s+"LowerArm",.5f,1/3f,95);
            Add(s+"ArmTwist",s+"Shoulder",s+"UpperArm",s+"LowerArm",1,2/3f,95);
            Add(s+"ElbowHelp",s+"UpperArm",s+"LowerArm",s+"Hand",.5f,.5f,110);
            Add(s+"HipHelp","Hips",s+"UpperLeg",s+"LowerLeg",.5f,.5f,180);
            Add(s+"KneeHelp",s+"UpperLeg",s+"LowerLeg",s+"Foot",.5f,.5f,180);
        }
        return bound=true;
    }
    void LateUpdate()=>Lay();
    // Also for editor sheets, which pose a body by hand and have no frame of their own.
    public void Lay()
    {
        if(!Bind())return;
        HandShift=HandTurn=Lifted=0;
        foreach(var a in arms)if(a!=null)Give(a);
        if(Still)return;
        if(chest && (!animator || animator.enabled))foreach(var a in arms)if(a!=null)Collar(a);
        foreach(var s in shares)if(s.near && s.far && s.help)s.help.rotation=Between(s,s.near.rotation,s.far.rotation);
    }
    // A joint still holding exactly what was written to it last frame has not been posed since (a paused game, a stopped pose
    // writer): it is given back the pose it came with, so the follow-through is never laid over itself.
    static void Give(Arm a)
    {
        if(!a.laid)return;
        a.laid=false;
        for(int i=0;i<4;i++)if(a.joint[i] && a.joint[i].localRotation.Equals(a.wrote[i]))a.joint[i].localRotation=a.given[i];
    }
    static float Ease(float from,float to,float v){v=Mathf.Clamp01((v-from)/(to-from));return v*v*(3-2*v);}
    void Collar(Arm a)
    {
        Transform collar=a.joint[0],upper=a.joint[1],lower=a.joint[2],hand=a.joint[3];
        if(!collar || !upper || !lower || !hand)return;
        for(int i=0;i<4;i++)a.given[i]=a.joint[i].localRotation;
        Vector3 root=collar.position,shoulder=upper.position,elbow=lower.position,wrist=hand.position;
        float length=(elbow-shoulder).magnitude,fore=(wrist-elbow).magnitude;
        if(length<1e-4f || fore<1e-4f)return;
        // From the body's rest axes to the chest's now.
        var torso=chest.rotation*Quaternion.Inverse(chestRest);
        var way=Quaternion.Inverse(torso)*(elbow-shoulder)/length;
        float lift=Lift*Ease(-.6f,.95f,way.y),swing=Ahead*Ease(.15f,1,way.z)-Behind*Ease(.15f,1,-way.z);
        Quaternion turn;Vector3 at;float far;
        // An arm near its full reach leaves the shoulder less to give: the hand comes first.
        for(int i=0;;i++)
        {
            turn=torso*Quaternion.AngleAxis(swing,a.reach)*Quaternion.AngleAxis(lift,a.raise)*Quaternion.Inverse(torso);
            at=root+turn*(shoulder-root);far=(wrist-at).magnitude;
            if(i==5 || far<(length+fore)*.9985f)break;
            lift*=.6f;swing*=.6f;
        }
        if(far<1e-4f)return;
        // The elbow keeps to the side it was on; both arm bones take the least turn that puts it there.
        var line=(wrist-at)/far;float along=(length*length-fore*fore+far*far)/(2*far),aside=Mathf.Sqrt(Mathf.Max(0,length*length-along*along));
        var side=elbow-at;side-=line*Vector3.Dot(side,line);side=side.normalized;
        var bent=at+line*along+side*aside;
        Quaternion c=collar.rotation,u=upper.rotation,l=lower.rotation,h=hand.rotation;
        collar.rotation=turn*c;
        upper.rotation=Quaternion.FromToRotation(elbow-shoulder,bent-at)*u;
        lower.rotation=Quaternion.FromToRotation(wrist-elbow,wrist-lower.position)*l;
        hand.rotation=h;
        for(int i=0;i<4;i++)a.wrote[i]=a.joint[i].localRotation;
        a.laid=true;
        HandShift=Mathf.Max(HandShift,(hand.position-wrist).magnitude);HandTurn=Mathf.Max(HandTurn,Quaternion.Angle(hand.rotation,h));Lifted=Mathf.Max(Lifted,lift);
    }
    // The rotation a helper takes between two bones turned so (world or any one shared frame): the first-person arms use it for
    // their own copies of the bones.
    public Quaternion Between(Transform help,Quaternion near,Quaternion far)
    {
        if(Bind())foreach(var s in shares)if(s.help==help)return Between(s,near,far);
        return Quaternion.Slerp(near,far,.5f);
    }
    static Quaternion Between(Share s,Quaternion near,Quaternion far)
    {
        // The joint's turn away from rest, in the near bone's frame, taken apart into a bend and a roll about the far bone's
        // own length. Shares of the two are taken one by one, so a joint turned far round never throws its helper over.
        var d=Quaternion.Inverse(near)*far*Quaternion.Inverse(s.farRest);
        var now=d*s.axis;var across=Vector3.Cross(s.axis,now);
        float bend=Mathf.Atan2(across.magnitude,Vector3.Dot(s.axis,now))*Mathf.Rad2Deg;across=across.normalized;
        var rest=Quaternion.Inverse(Quaternion.AngleAxis(bend,across))*d;
        float roll=2*Mathf.Atan2(rest.x*s.axis.x+rest.y*s.axis.y+rest.z*s.axis.z,rest.w)*Mathf.Rad2Deg;
        if(roll>180)roll-=360;else if(roll<-180)roll+=360;
        // An arm swung overhead rolls past half a turn one way only. Read past this limit it has come round from the other side.
        if(roll*s.side>s.limit)roll-=360*s.side;
        return near*Quaternion.AngleAxis(bend*s.bend,across)*Quaternion.AngleAxis(roll*s.roll,s.axis)*s.helpRest;
    }
}
