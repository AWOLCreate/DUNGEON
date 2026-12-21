using System.Collections.Generic;
using UnityEngine;

// Phase VIII help (phase-x): the later weapon families held as themselves. After the body pose is sampled and before a
// blow is traced, the arms are set from where the weapon should be: two hands on one haft for the greatsword, spear,
// maul and axe, a pair of blades held apart for the daggers, the bow raised and its string drawn to the face.
// Each family's stance, guard and main blows are authored as a path of the weapon in the torso's frame; any other move
// keeps the borrowed body clip and only the off hand is set on the haft.
public sealed class WeaponHold : MonoBehaviour
{
    // Grip midpoint in metres from the hips (x right, y up, z forward, turning with the shoulders) and the haft's
    // direction toward the striking end, at a fraction of the move.
    public readonly struct Key
    {
        public readonly float t;public readonly Vector3 mid,dir;
        public Key(float t,float x,float y,float z,float dx,float dy,float dz){this.t=t;mid=new(x,y,z);dir=new Vector3(dx,dy,dz).normalized;}
    }
    public enum Kind{TwoHands,Pair,Bow}
    public sealed class Grip
    {
        public Kind kind;
        // Distance between the hands along the haft, and where the right hand sits on it from the midpoint (+ toward the head).
        public float span,right;
        // How far the hands sit down the haft from the model's own grip, toward its butt, so the head reaches further.
        public float slide;
        // A spear's lead hand stays where it is and the haft slides through it; zero for weapons held at one place.
        public Vector3 lead;
        public Key[] stance,guard;
        // Daggers: the left blade's own stance and guard.
        public Key[] offStance,offGuard;
        public readonly Dictionary<string,Key[]> moves=new();
        public float clipWeight=.0f;
    }
    static Dictionary<string,Grip> grips;
    public static IReadOnlyDictionary<string,Grip> Grips=>grips??=Author();
    public static Grip For(CombatController c)=>c && c.Weapon && c.Style && Grips.TryGetValue(c.Style.name,out var g)?g:null;
    // The first-person view keeps the off hand where the body has it relative to the weapon hand while this is true.
    public static bool Joined(CombatController c)
    {
        var g=For(c);if(g==null)return false;
        var h=c.GetComponent<WeaponHold>();
        if(!h || h.Path==null)return false;
        return g.kind!=Kind.Bow || h.pullMix>.01f;
    }

    // What tests read.
    public float Authored {get;private set;}
    public string Path {get;private set;}
    public Vector3 WantedDir {get;private set;}
    public Vector3 WantedGrip {get;private set;}
    public float OffGap {get;private set;}
    public float Reached {get;private set;}

    Animator body;Transform hips,upR,loR,handR,upL,loL,handL,probe;
    CombatController combat;WeaponArts arts;
    float guardMix,weight,drawMix,pullMix;

    public static void After(CombatController c)
    {
        if(!c)return;
        var g=For(c);
        var hold=c.GetComponent<WeaponHold>();
        if(g==null){if(hold)hold.Path=null;return;}
        if(!hold)hold=c.gameObject.AddComponent<WeaponHold>();
        hold.Apply(c,g);
    }
    bool Bind(CombatController c)
    {
        combat=c;
        if(!body)body=c.GetComponentInChildren<Animator>();
        if(!body || !body.isHuman)return false;
        if(!hips)
        {
            hips=body.GetBoneTransform(HumanBodyBones.Hips);
            upR=body.GetBoneTransform(HumanBodyBones.RightUpperArm);loR=body.GetBoneTransform(HumanBodyBones.RightLowerArm);handR=body.GetBoneTransform(HumanBodyBones.RightHand);
            upL=body.GetBoneTransform(HumanBodyBones.LeftUpperArm);loL=body.GetBoneTransform(HumanBodyBones.LeftLowerArm);handL=body.GetBoneTransform(HumanBodyBones.LeftHand);
        }
        return hips && handR && handL;
    }
    // A point held in the left hand the way the off hand holds a torch or the second dagger.
    Transform Probe(ItemDefinition w)
    {
        if(probe && probe.parent && probe.parent.parent==handL)return probe;
        var socket=handL.Find("LeftGrip");
        if(!socket)return null;
        probe=new GameObject("Off-hand haft").transform;
        probe.SetParent(socket,false);
        probe.localPosition=new Vector3(-w.gripOffset.x,w.gripOffset.y,w.gripOffset.z);
        probe.localRotation=Quaternion.Euler(w.gripEuler)*Quaternion.AngleAxis(-w.gripRoll,Vector3.up);
        return probe;
    }
    static Key Sample(Key[] path,float t)
    {
        if(path.Length==1 || t<=path[0].t)return path[0];
        for(int i=0;i<path.Length-1;i++)
        {
            var a=path[i];var b=path[i+1];
            if(t>b.t)continue;
            float s=Mathf.SmoothStep(0,1,(t-a.t)/Mathf.Max(.0001f,b.t-a.t));
            var d=Vector3.Slerp(a.dir,b.dir,s);
            return new Key(t,Mathf.Lerp(a.mid.x,b.mid.x,s),Mathf.Lerp(a.mid.y,b.mid.y,s),Mathf.Lerp(a.mid.z,b.mid.z,s),d.x,d.y,d.z);
        }
        return path[^1];
    }
    static Key Mix(Key a,Key b,float s)
    {
        if(s<=0)return a;if(s>=1)return b;
        var d=Vector3.Slerp(a.dir,b.dir,s);var m=Vector3.Lerp(a.mid,b.mid,s);
        return new Key(0,m.x,m.y,m.z,d.x,d.y,d.z);
    }
    // Two bones from a to the wrist, bent toward the pole.
    internal static float Reach(Transform a,Transform b,Transform c,Vector3 target,Vector3 pole)
    {
        float la=(b.position-a.position).magnitude,lb=(c.position-b.position).magnitude;
        var to=target-a.position;
        float want=to.magnitude,d=Mathf.Clamp(want,.02f,(la+lb)*.999f);
        var dir=to/Mathf.Max(.0001f,want);
        float cos=Mathf.Clamp((la*la+d*d-lb*lb)/(2*la*d),-1,1);
        var bend=Vector3.ProjectOnPlane(pole,dir);
        if(bend.sqrMagnitude<1e-4f)bend=Vector3.ProjectOnPlane(Vector3.down,dir);
        bend.Normalize();
        var elbow=a.position+dir*(la*cos)+bend*(la*Mathf.Sqrt(1-cos*cos));
        a.rotation=Quaternion.FromToRotation(b.position-a.position,elbow-a.position)*a.rotation;
        b.rotation=Quaternion.FromToRotation(c.position-b.position,a.position+dir*d-b.position)*b.rotation;
        return want-d;
    }
    // Sets an arm so that the held point lands at the grip with its up along dir; roll is kept from the pose.
    float Hold(Transform up,Transform lo,Transform hand,Transform held,Vector3 grip,Vector3 dir,Vector3 pole)
    {
        var rel=Quaternion.Inverse(hand.rotation)*held.rotation;
        var off=Quaternion.Inverse(hand.rotation)*(held.position-hand.position);
        var turn=Quaternion.FromToRotation(held.up,dir)*held.rotation;
        var wrist=turn*Quaternion.Inverse(rel);
        float miss=Reach(up,lo,hand,grip-wrist*off,pole);
        hand.rotation=wrist;
        return miss;
    }
    void Apply(CombatController c,Grip g)
    {
        if(!Bind(c))return;
        var model=c.Contact!=null?c.Contact.Model:null;
        if(!model || !model.parent || model.parent.parent!=handR){Path=null;return;}
        arts=WeaponArts.Of(c);
        if(g.slide!=0)model.localPosition=c.Weapon.gripOffset+model.localRotation*Vector3.up*g.slide;
        float dt=Time.deltaTime;
        // The frame the paths are written in: at the hips, facing where the body faces, turned a little with the shoulders
        // (the borrowed body clips twist far more than a two-handed blow wants).
        var across=Vector3.ProjectOnPlane(upR.position-upL.position,Vector3.up);
        var facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized,Vector3.up);
        float twist=across.sqrMagnitude<1e-4f?0:Vector3.SignedAngle(transform.right,across,Vector3.up);
        var frame=Quaternion.AngleAxis(twist*.25f,Vector3.up)*facing;
        var origin=hips.position;
        guardMix=Mathf.MoveTowards(guardMix,c.Guarding?1:0,dt*9);
        var rest=Mix(Sample(g.stance,Mathf.PingPong(Time.time*.25f,1)),Sample(g.guard,0),guardMix);
        Key want=rest;string path="stance";float target=1;
        var a=c.Attack;
        if(a!=null && !a.fullBody)
        {
            float t=c.PoseProgress;
            if(g.moves.TryGetValue(a.id,out var keys)){want=Mix(rest,Sample(keys,t),Mathf.Clamp01(Mathf.Min(t,1-t)*14));path=a.id;}
            else{path="clip";target=1-Mathf.Clamp01(Mathf.Min(t,1-t)*9);}
        }
        else if(a!=null || c.ExtraPose!=null){path="clip";target=0;}
        if(g.kind==Kind.Bow && arts)
        {
            drawMix=Mathf.MoveTowards(drawMix,arts.Drawing || arts.Aiming?1:0,dt*6);
            // The string hand goes to the string only while drawing; aiming alone raises the bow and leaves that hand be.
            pullMix=Mathf.MoveTowards(pullMix,arts.Drawing?1:0,dt*6);
            if(drawMix>0){want=Mix(want,new Key(0,.1f,.38f,.5f,.04f,1,-.06f),Mathf.SmoothStep(0,1,drawMix));path=arts.Drawing?"draw":path;}
        }
        bool bell=path=="clip" && a!=null && !a.fullBody;
        weight=bell?target:Mathf.MoveTowards(weight,target,dt*8);
        Path=path;Authored=weight;
        var pR=frame*new Vector3(1.1f,-1,-.5f);var pL=frame*new Vector3(-1.1f,-1,-.5f);
        // The weapon as the pose has it, and as it is wanted.
        var poseDir=model.up;var poseGrip=model.position-model.up*g.slide;
        var wantDir=frame*want.dir;
        var wantGrip=origin+frame*want.mid+wantDir*g.right;
        var dir=Vector3.Slerp(poseDir,wantDir,weight);
        var grip=Vector3.Lerp(poseGrip,wantGrip,weight);
        WantedDir=wantDir;WantedGrip=wantGrip;
        float miss=0;
        if(weight>.001f)
        {
            // Bring the grip within both arms' reach before setting them.
            float reach=Vector3.Distance(upR.position,loR.position)+Vector3.Distance(loR.position,handR.position);
            if(g.kind==Kind.TwoHands)
                for(int i=0;i<3;i++)
                {
                    var r=grip-upR.position;var l=g.lead!=Vector3.zero?Vector3.zero:grip-dir*(2*g.right)-upL.position;
                    float over=Mathf.Max(0,r.magnitude-reach*1.08f),overL=Mathf.Max(0,l.magnitude-reach*1.08f);
                    grip-=r.normalized*over*.6f+l.normalized*overL*.6f;
                }
            miss=Hold(upR,loR,handR,model,grip+dir*g.slide,dir,pR);
        }
        if(g.kind==Kind.TwoHands)
        {
            var off=Probe(c.Weapon);
            if(off)
            {
                var hand=model.position-model.up*g.slide;
                var at=hand-model.up*(2*g.right);
                if(g.lead!=Vector3.zero)
                {
                    var anchor=origin+frame*g.lead;
                    at=hand+model.up*Mathf.Clamp(Vector3.Dot(anchor-hand,model.up),.07f,.6f);
                    // Out of the lead arm's reach, it takes the haft where the haft passes nearest its shoulder.
                    float reachL=Vector3.Distance(upL.position,loL.position)+Vector3.Distance(loL.position,handL.position);
                    if(Vector3.Distance(at,upL.position)>reachL*1.05f)at=hand+model.up*Mathf.Clamp(Vector3.Dot(upL.position-hand,model.up),.07f,.6f);
                }
                miss=Mathf.Max(miss,Hold(upL,loL,handL,off,at,model.up,pL));
                OffGap=Vector3.Distance(off.position,at);
            }
        }
        else if(g.kind==Kind.Pair && arts && arts.Twin && weight>.001f)
        {
            var o=Mix(Sample(g.offStance,Mathf.PingPong(Time.time*.25f,1)),Sample(g.offGuard,0),guardMix);
            var od=Vector3.Slerp(arts.Twin.up,frame*o.dir,weight);
            var og=Vector3.Lerp(arts.Twin.position,origin+frame*o.mid,weight);
            Hold(upL,loL,handL,arts.Twin,og,od,pL);
            OffGap=0;
        }
        else if(g.kind==Kind.Bow && pullMix>0)
        {
            // The string hand comes back from the grip toward the face as the draw gathers.
            var aim=Vector3.ProjectOnPlane(model.position-upR.position,Vector3.up).normalized;
            if(aim.sqrMagnitude<.01f)aim=frame*Vector3.forward;
            var at=model.position-aim*(.08f+.24f*(arts?arts.Charge:0))+Vector3.up*.03f;
            var keep=handL.rotation;
            var before=handL.position;
            Reach(upL,loL,handL,Vector3.Lerp(before,at,pullMix),pL);
            handL.rotation=Quaternion.Slerp(keep,Quaternion.LookRotation(-aim,Vector3.up)*Quaternion.Euler(0,90,90),pullMix*.5f);
        }
        Reached=miss;
    }

    static Key K(float t,float x,float y,float z,float dx,float dy,float dz)=>new(t,x,y,z,dx,dy,dz);
    static Key[] Path_(Key[] stance,params Key[] keys)
    {
        var all=new List<Key>{new(0,stance[0].mid.x,stance[0].mid.y,stance[0].mid.z,stance[0].dir.x,stance[0].dir.y,stance[0].dir.z)};
        all.AddRange(keys);
        all.Add(new(1,stance[0].mid.x,stance[0].mid.y,stance[0].mid.z,stance[0].dir.x,stance[0].dir.y,stance[0].dir.z));
        return all.ToArray();
    }
    static Key[] Mirror(Key[] p){var m=new Key[p.Length];for(int i=0;i<p.Length;i++)m[i]=new(p[i].t,-p[i].mid.x,p[i].mid.y,p[i].mid.z,-p[i].dir.x,p[i].dir.y,p[i].dir.z);return m;}
    static Dictionary<string,Grip> Author()
    {
        var all=new Dictionary<string,Grip>();
        // Ashen Greatsword: both hands on a long grip, the right at the guard; wide flat sweeps and a falling cleave.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.16f,right=.08f};
            g.stance=new[]{K(0,.06f,.04f,.30f,-.18f,.8f,.56f),K(1,.06f,.06f,.29f,-.2f,.82f,.53f)};
            g.guard=new[]{K(0,.02f,.2f,.28f,-.62f,.74f,.24f)};
            var sweep=Path_(g.stance,
                K(.26f,.30f,.22f,.02f,.55f,.45f,-.7f),K(.38f,.24f,.16f,.25f,.95f,.05f,.3f),K(.47f,.02f,.12f,.36f,.05f,0,1),
                K(.58f,-.24f,.12f,.26f,-.9f,-.05f,.4f),K(.74f,-.30f,.08f,.06f,-.65f,-.25f,-.7f),K(.9f,-.06f,.04f,.24f,-.3f,.7f,.6f));
            g.moves["greatsword.Sweep"]=sweep;g.moves["greatsword.Sweep2"]=sweep;
            var ret=Mirror(sweep);ret[0]=sweep[0];ret[^1]=sweep[^1];
            g.moves["greatsword.ReturnCut"]=ret;
            g.moves["greatsword.Cleave"]=Path_(g.stance,
                K(.3f,.06f,.62f,.04f,0,.2f,-1),K(.4f,.04f,.55f,.25f,0,.95f,.3f),K(.48f,.02f,.22f,.4f,0,.1f,1),
                K(.58f,0,-.04f,.35f,0,-.75f,.65f),K(.78f,.04f,-.04f,.3f,0,-.6f,.8f));
            all["MovesGreatsword"]=g;
        }
        // Warden's Spear: the right hand behind, the left ahead; thrusts along the line of the haft.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.3f,right=0,slide=.45f,lead=new Vector3(-.04f,.14f,.26f)};
            g.stance=new[]{K(0,.12f,.05f,.08f,-.12f,.18f,.98f),K(1,.12f,.06f,.07f,-.12f,.2f,.98f)};
            g.guard=new[]{K(0,.22f,.22f,.2f,-.95f,.25f,.12f)};
            var stab=Path_(g.stance,K(.28f,.14f,.06f,-.08f,-.06f,.12f,1),K(.44f,.04f,.12f,.25f,-.02f,.06f,1),K(.58f,.04f,.12f,.24f,-.02f,.06f,1),K(.8f,.1f,.07f,.12f,-.1f,.15f,1));
            g.moves["spear.Stab"]=stab;g.moves["spear.Stab2"]=stab;
            g.moves["spear.LungeThrust"]=Path_(g.stance,K(.3f,.14f,.12f,-.1f,-.05f,.22f,1),K(.45f,.02f,.2f,.26f,0,.1f,1),K(.62f,.02f,.19f,.25f,0,.1f,1),K(.85f,.1f,.08f,.12f,-.1f,.16f,1));
            g.moves["spear.Lunge"]=Path_(g.stance,K(.3f,.15f,.04f,-.12f,-.05f,0,1),K(.48f,.04f,.1f,.19f,0,-.05f,1),K(.66f,.04f,.1f,.18f,0,-.05f,1),K(.86f,.1f,.06f,.12f,-.1f,.15f,1));
            all["MovesSpear"]=g;
        }
        // Gravel Maul: a heavy head carried high; it comes down rather than across.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.2f,right=.1f,slide=.2f};
            g.stance=new[]{K(0,.1f,.0f,.22f,-.45f,.85f,.25f),K(1,.1f,.01f,.21f,-.47f,.84f,.25f)};
            g.guard=new[]{K(0,.02f,.22f,.26f,-.9f,.4f,.15f)};
            g.moves["warhammer.Chop"]=Path_(g.stance,K(.3f,.1f,.5f,.02f,.1f,.3f,-.95f),K(.42f,.05f,.46f,.25f,0,.95f,.3f),K(.5f,.02f,.15f,.4f,0,.05f,1),K(.6f,0,-.08f,.35f,0,-.8f,.6f),K(.8f,.02f,-.08f,.32f,0,-.75f,.66f));
            var sw=Path_(g.stance,K(.28f,.3f,.15f,-.02f,.6f,.3f,-.72f),K(.4f,.24f,.08f,.25f,.95f,-.05f,.3f),K(.49f,.02f,.04f,.38f,.05f,-.1f,1),K(.6f,-.24f,.04f,.25f,-.9f,-.15f,.4f),K(.78f,-.3f,0,.05f,-.65f,-.35f,-.66f));
            g.moves["warhammer.Sweep"]=sw;
            g.moves["warhammer.Cleave"]=Path_(g.stance,K(.32f,.12f,.52f,-.02f,.2f,0,-1),K(.43f,.06f,.5f,.24f,0,.95f,.3f),K(.5f,.02f,.18f,.42f,0,.05f,1),K(.6f,0,-.1f,.36f,0,-.85f,.52f),K(.82f,.02f,-.1f,.34f,0,-.8f,.6f));
            all["MovesWarhammer"]=g;
        }
        // Bearded Axe: both hands low on the haft; diagonal cuts down from either shoulder and a chop.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.18f,right=.09f};
            g.stance=new[]{K(0,.08f,.02f,.24f,-.3f,.85f,.42f),K(1,.08f,.03f,.23f,-.32f,.84f,.42f)};
            g.guard=new[]{K(0,.02f,.22f,.26f,-.85f,.5f,.15f)};
            var slashR=Path_(g.stance,K(.26f,.28f,.45f,.05f,.5f,.7f,-.5f),K(.4f,.18f,.35f,.3f,.5f,.65f,.55f),K(.48f,0,.18f,.38f,-.3f,-.1f,.95f),K(.6f,-.22f,-.02f,.25f,-.7f,-.55f,.45f),K(.78f,-.25f,-.05f,.1f,-.6f,-.6f,-.5f));
            g.moves["battleaxe.SlashR"]=slashR;
            var slashL=Mirror(slashR);slashL[0]=slashR[0];slashL[^1]=slashR[^1];
            g.moves["battleaxe.SlashL"]=slashL;
            g.moves["battleaxe.Chop"]=Path_(g.stance,K(.3f,.08f,.58f,0,.05f,.3f,-.95f),K(.42f,.04f,.48f,.25f,0,.95f,.3f),K(.5f,.02f,.15f,.4f,0,.05f,1),K(.6f,0,-.06f,.34f,0,-.8f,.6f),K(.8f,.02f,-.06f,.3f,0,-.7f,.7f));
            g.moves["battleaxe.Cleave"]=Path_(g.stance,K(.32f,.12f,.6f,-.06f,.2f,0,-1),K(.43f,.05f,.52f,.24f,0,.95f,.3f),K(.5f,.02f,.16f,.42f,0,.05f,1),K(.6f,0,-.1f,.36f,0,-.85f,.52f),K(.82f,.02f,-.1f,.34f,0,-.8f,.6f));
            all["MovesBattleaxe"]=g;
        }
        // Twin Fangs: a blade in each hand held forward and apart; the strikes keep their quick, alternating clips.
        {
            var g=new Grip{kind=Kind.Pair,span=0,right=0};
            g.stance=new[]{K(0,.2f,.12f,.34f,.05f,.45f,1),K(1,.2f,.13f,.33f,.05f,.47f,1)};
            g.guard=new[]{K(0,.06f,.26f,.3f,-.7f,.7f,.2f)};
            g.offStance=new[]{K(0,-.18f,.16f,.3f,-.05f,.55f,1),K(1,-.18f,.17f,.29f,-.05f,.57f,1)};
            g.offGuard=new[]{K(0,-.06f,.28f,.3f,.7f,.7f,.2f)};
            all["MovesDagger"]=g;
        }
        // Yew Longbow: carried low in the bow hand; raised upright and drawn to the face while the button is held.
        {
            var g=new Grip{kind=Kind.Bow,span=0,right=0};
            g.stance=new[]{K(0,.22f,-.04f,.16f,.1f,.92f,.38f),K(1,.22f,-.03f,.15f,.1f,.93f,.36f)};
            g.guard=new[]{K(0,.06f,.24f,.28f,-.6f,.78f,.18f)};
            all["MovesLongbow"]=g;
        }
        // Section 10 (sp-equipment): the two-handed grips of the versatile families, each with its own blows.
        // A one-handed sword taken in both hands: the left hand closes under the right on the short grip. The arming sword,
        // the longsword and the katana each have their own set (section 10) over these weapon paths: a descending diagonal,
        // a rising cut, an overhead finish, a plunging thrust, the katana's flowing horizontal cut.
        foreach(var (set,prefix) in new[]{("MovesSwordTwo","swordtwo."),("MovesLongswordTwo","longswordtwo."),("MovesKatanaTwo","katanatwo.")})
        {
            var g=new Grip{kind=Kind.TwoHands,span=.11f,right=.055f};
            g.stance=new[]{K(0,.08f,.06f,.3f,-.2f,.82f,.52f),K(1,.08f,.07f,.29f,-.22f,.83f,.5f)};
            g.guard=new[]{K(0,.02f,.22f,.28f,-.62f,.74f,.24f)};
            g.moves[prefix+"Diagonal"]=Path_(g.stance,
                K(.27f,.26f,.48f,.06f,.35f,.55f,-.75f),K(.38f,.2f,.38f,.28f,.4f,.6f,.7f),K(.47f,.02f,.16f,.4f,-.35f,-.25f,.9f),
                K(.6f,-.2f,0,.28f,-.75f,-.4f,.5f),K(.8f,-.22f,0,.14f,-.7f,-.42f,-.45f));
            g.moves[prefix+"Rising"]=Path_(g.stance,
                K(.26f,-.24f,0,.12f,-.7f,-.42f,-.45f),K(.38f,-.16f,.02f,.3f,-.55f,-.35f,.75f),K(.47f,.02f,.18f,.4f,.3f,.35f,.9f),
                K(.6f,.2f,.42f,.26f,.6f,.65f,.4f),K(.8f,.22f,.45f,.08f,.45f,.8f,-.3f));
            var over=Path_(g.stance,
                K(.3f,.06f,.62f,.04f,0,.2f,-1),K(.4f,.04f,.55f,.25f,0,.95f,.3f),K(.48f,.02f,.22f,.4f,0,.1f,1),
                K(.58f,0,-.02f,.35f,0,-.55f,.75f),K(.78f,.04f,-.02f,.3f,0,-.45f,.85f));
            g.moves[prefix+"Overhead"]=over;g.moves[prefix+"Crown"]=over;
            g.moves[prefix+"Plunge"]=Path_(g.stance,
                K(.3f,.14f,.1f,-.06f,-.05f,.1f,1),K(.46f,.03f,.16f,.42f,0,.05f,1),K(.62f,.03f,.16f,.41f,0,.05f,1),K(.82f,.08f,.1f,.22f,-.1f,.3f,.95f));
            var flow=Path_(g.stance,
                K(.24f,.28f,.2f,.04f,.6f,.4f,-.65f),K(.36f,.22f,.16f,.26f,.95f,.05f,.3f),K(.46f,.02f,.14f,.38f,.05f,0,1),
                K(.58f,-.22f,.14f,.26f,-.9f,-.05f,.4f),K(.76f,-.26f,.1f,.08f,-.65f,-.2f,-.7f));
            g.moves[prefix+"Flow"]=flow;g.moves[prefix+"Flow2"]=flow;
            all[set]=g;
        }
        // A mace or scepter in both hands: planted rotational cleaves, the weight swung through the hips, and a crushing blow.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.13f,right=.065f,slide=.06f};
            g.stance=new[]{K(0,.1f,.02f,.22f,-.45f,.85f,.25f),K(1,.1f,.03f,.21f,-.47f,.84f,.25f)};
            g.guard=new[]{K(0,.02f,.22f,.26f,-.9f,.4f,.15f)};
            var wheel=Path_(g.stance,
                K(.28f,.34f,.18f,-.06f,.55f,.25f,-.8f),K(.4f,.26f,.12f,.26f,.95f,0,.3f),K(.5f,.02f,.1f,.42f,.05f,-.05f,1),
                K(.62f,-.28f,.1f,.24f,-.95f,-.05f,.3f),K(.8f,-.34f,.08f,0,-.6f,-.2f,-.75f));
            g.moves["macetwo.Wheel"]=wheel;
            var back=Mirror(wheel);back[0]=wheel[0];back[^1]=wheel[^1];
            g.moves["macetwo.WheelBack"]=back;
            g.moves["macetwo.Crush"]=Path_(g.stance,
                K(.32f,.1f,.55f,-.04f,.15f,.1f,-1),K(.43f,.05f,.52f,.24f,0,.95f,.3f),K(.5f,.02f,.16f,.42f,0,.05f,1),
                K(.6f,0,-.12f,.36f,0,-.85f,.52f),K(.82f,.02f,-.12f,.34f,0,-.8f,.6f));
            all["MovesMaceTwo"]=g;
        }
        // A staff braced in both hands, held wide like a quarterstaff: a jab, swings from either side and a low sweep.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.46f,right=.23f,slide=-.42f};
            g.stance=new[]{K(0,.04f,.12f,.26f,-.35f,.75f,.55f),K(1,.04f,.13f,.25f,-.36f,.76f,.54f)};
            g.guard=new[]{K(0,0,.26f,.28f,-.95f,.25f,.1f)};
            g.moves["stafftwo.Jab"]=Path_(g.stance,
                K(.22f,.12f,.1f,.02f,-.2f,.3f,.93f),K(.4f,.02f,.14f,.34f,-.05f,.15f,1),K(.56f,.02f,.14f,.33f,-.05f,.15f,1),K(.8f,.06f,.12f,.24f,-.25f,.55f,.8f));
            var swing=Path_(g.stance,
                K(.26f,.26f,.2f,0,.7f,.45f,-.55f),K(.38f,.2f,.2f,.24f,.9f,.3f,.3f),K(.47f,0,.2f,.36f,.1f,.2f,1),
                K(.6f,-.22f,.18f,.24f,-.9f,.2f,.4f),K(.8f,-.26f,.14f,.06f,-.7f,.1f,-.7f));
            g.moves["stafftwo.SwingR"]=swing;
            var other=Mirror(swing);other[0]=swing[0];other[^1]=swing[^1];
            g.moves["stafftwo.SwingL"]=other;
            g.moves["stafftwo.Sweep"]=Path_(g.stance,
                K(.28f,.26f,-.1f,-.02f,.6f,-.3f,-.75f),K(.4f,.22f,-.18f,.22f,.85f,-.45f,.25f),K(.48f,0,-.22f,.36f,.05f,-.55f,.85f),
                K(.6f,-.24f,-.2f,.22f,-.85f,-.45f,.3f),K(.8f,-.26f,-.12f,.02f,-.6f,-.3f,-.75f));
            all["MovesStaffTwo"]=g;
        }
        // Pass 5: the colossal sword, the zweihander and the bone scythe take the greatsword's two-handed hold (their own strikes
        // play from their clips); the heavy crossbow is held and drawn as the bow is.
        foreach(var n in new[]{"MovesColossal","MovesZweihander","MovesScythe"})all[n]=all["MovesGreatsword"];
        all["MovesCrossbow"]=all["MovesLongbow"];
        return all;
    }
}
