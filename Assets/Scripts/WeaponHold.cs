using System.Collections.Generic;
using UnityEngine;

// Phase VIII help (phase-x): the later weapon families held as themselves. After the body pose is sampled and before a
// blow is traced, the arms are set from where the weapon should be: two hands on one haft for the greatsword, spear,
// maul and axe, a pair of blades held apart for the daggers, the bow raised and its string drawn to the face.
// Each family's stance, guard and main blows are authored as a path of the weapon in the torso's frame, with the way each fist
// sits round the haft; any other move keeps the borrowed body clip and only the off hand is set on the haft.
// In every one of these, for a weapon in one hand, for bare or armed fists and for a shield, the hands run straight on from the
// forearms (Meet): the weapon stays where the move has it and the elbow, then the fist round the grip, give way.
public sealed class WeaponHold : MonoBehaviour
{
    // Grip midpoint in metres from the hips (x right, y up, z forward, turning with the shoulders) and the haft's
    // direction toward the striking end, at a fraction of the move.
    public readonly struct Key
    {
        public readonly float t;public readonly Vector3 mid,dir;
        // Which way round the haft the right and the left hand point, in degrees from straight ahead (Around).
        public readonly float r,l;
        public Key(float t,float x,float y,float z,float dx,float dy,float dz,float r=0,float l=0){this.t=t;mid=new(x,y,z);dir=new Vector3(dx,dy,dz).normalized;this.r=r;this.l=l;}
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
        // A staff's lower hand does the same behind the right one: it slides between these two distances (metres; x 0 = it does
        // not slide) to stay near this place.
        public Vector2 apart;public Vector3 near;
        public Key[] stance,guard;
        // Daggers: the left blade's own stance and guard.
        public Key[] offStance,offGuard;
        // Which way the model's own front (+Z) is turned about the haft, in the torso's frame: a bow's string is kept toward the
        // archer (the clips' hand carried it string foremost), a crossbow's top up. Zero: the turn the clip gives the hand.
        public Vector3 front;
        // Where it is held while it is drawn (a bow) or spanned and aimed (a crossbow).
        public Key[] raised;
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

    Animator body;Transform hips,chest,upR,loR,handR,upL,loL,handL,probe;
    // The hand's turn on its forearm as the body was modelled.
    Quaternion restR=Quaternion.identity,restL=Quaternion.identity;
    CombatController combat;WeaponArts arts;
    float guardMix,weight,drawMix,pullMix;

    public static void After(CombatController c)
    {
        if(!c)return;
        var g=For(c);
        var hold=c.GetComponent<WeaponHold>();
        bool fists=g==null && Fighting(c);
        if(g==null && !fists && !c.Weapon){if(hold)hold.Path=null;return;}
        if(!hold)hold=c.gameObject.AddComponent<WeaponHold>();
        if(g!=null)hold.Apply(c,g);else if(fists)hold.Fists(c);else hold.OneHand(c);
    }
    bool Bind(CombatController c)
    {
        combat=c;
        if(!body)body=LiveCharacterAnimation.Seen(c);
        if(!body || !body.isHuman)return false;
        if(!hips)
        {
            hips=body.GetBoneTransform(HumanBodyBones.Hips);chest=body.GetBoneTransform(HumanBodyBones.Chest);
            upR=body.GetBoneTransform(HumanBodyBones.RightUpperArm);loR=body.GetBoneTransform(HumanBodyBones.RightLowerArm);handR=body.GetBoneTransform(HumanBodyBones.RightHand);
            upL=body.GetBoneTransform(HumanBodyBones.LeftUpperArm);loL=body.GetBoneTransform(HumanBodyBones.LeftLowerArm);handL=body.GetBoneTransform(HumanBodyBones.LeftHand);
            restR=Rest(loR,handR);restL=Rest(loL,handL);
        }
        return hips && chest && handR && handL;
    }
    Quaternion Rest(Transform fore,Transform hand)
    {
        foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!skin.sharedMesh)continue;
            int a=System.Array.IndexOf(skin.bones,fore),b=System.Array.IndexOf(skin.bones,hand);
            var bind=skin.sharedMesh.bindposes;
            if(a>=0 && b>=0 && a<bind.Length && b<bind.Length)return bind[a].rotation*Quaternion.Inverse(bind[b].rotation);
        }
        return hand.localRotation;
    }
    // Where a haft lies in the closed right hand (every weapon's own grip is set to it); in the left hand it is mirrored.
    static readonly Vector3 Fist=new Vector3(-.029f,.082f,.003f),FistL=new Vector3(.029f,.082f,.003f),Haft=new Vector3(0,.22495f,-.97437f);
    // Fighting with the fists themselves: bare, or with a gauntlet, a cestus or claws worn on them (there is no haft for the fist to
    // turn on). Not while a load, a book or a shield is held in both arms: those have sets of their own.
    static bool Fighting(CombatController c)=>c.Style && c.Style.name is "MovesFist" or "MovesClaws" or "MovesFistBoth" or "MovesClawsBoth" or "BoxingRight" || c.Style && c.Style.name=="Boxing" && (!c.Weapon || c.Weapon.conduit==ConduitKind.RunicGauntlet);
    // The point of a model that the fist closes on, in the model's own frame: its origin, unless the item's grip says otherwise (the
    // longbow's stave stands off its model's own line).
    public static Vector3 Heart(ItemDefinition w)
    {
        if(!w)return Vector3.zero;
        var s=GripSeat.Of(w);
        return Quaternion.Inverse(GripSeat.Right(w)*s.turn)*(Fist-w.gripOffset)+s.core;
    }
    // A point held in the left hand the way the off hand holds a torch or the second dagger.
    Transform Probe(ItemDefinition w)
    {
        if(!probe || !probe.parent || probe.parent.parent!=handL)
        {
            var socket=handL.Find("LeftGrip");
            if(!socket)return null;
            if(!probe)probe=new GameObject("Off-hand haft").transform;
            probe.SetParent(socket,false);
        }
        probe.localPosition=FistL+GripSeat.Push(GripSeat.Of(w).left,true);
        probe.localRotation=GripSeat.Twin(w);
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
            return new Key(t,Mathf.Lerp(a.mid.x,b.mid.x,s),Mathf.Lerp(a.mid.y,b.mid.y,s),Mathf.Lerp(a.mid.z,b.mid.z,s),d.x,d.y,d.z,Mathf.Lerp(a.r,b.r,s),Mathf.Lerp(a.l,b.l,s));
        }
        return path[^1];
    }
    static Key Mix(Key a,Key b,float s)
    {
        if(s<=0)return a;if(s>=1)return b;
        var d=Vector3.Slerp(a.dir,b.dir,s);var m=Vector3.Lerp(a.mid,b.mid,s);
        return new Key(0,m.x,m.y,m.z,d.x,d.y,d.z,Mathf.Lerp(a.r,b.r,s),Mathf.Lerp(a.l,b.l,s));
    }
    // Two bones from a to the wrist, bent toward the pole (DungeonGait raises the shield arm with it).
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
    // Which way a hand points on a haft, in degrees round it. 0 is straight ahead for a haft leaning forward at 45 degrees; the
    // frame is carried from there to any other line without a turn of its own, so an angle means the same all through a swing.
    static readonly Vector3 Leaning=new Vector3(0,1,1).normalized,Ahead=new Vector3(0,-1,1).normalized;
    public static Vector3 Around(Vector3 dir,float angle)=>Quaternion.AngleAxis(angle,dir)*(Quaternion.FromToRotation(Leaning,dir)*Ahead);
    // The turn of a hand that has the haft (its line in the hand is axis) along dir and the hand itself pointing toward along.
    static Quaternion Seat(Vector3 dir,Vector3 along,Vector3 axis)
        =>Quaternion.LookRotation(Vector3.ProjectOnPlane(along,dir).normalized,dir)*Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up,axis).normalized,axis));

    // How far (degrees) a fist may turn round the haft from the way it is asked to sit: freely when that comes from a clip made
    // for another weapon, a little when it is written in the key. And how far the haft may slant across the palm, either way.
    const float Free=60,Set=25,Slant=14;
    // The share of what is left that is taken at each step, and the steps.
    const float Give=.55f;const int Steps=6;
    // What lets an elbow down: always a little; more when it is inside the trunk, above the shoulder, or across the body.
    const float Down=.12f,In=5,High=9,Cross=7;
    // The largest bend left in either wrist this frame, degrees (tests).
    public float Bent {get;private set;}

    // Sets an arm so that the held point (off, in the hand) lands at the grip with the haft along dir, and the hand running
    // straight on from the forearm. There is one elbow that would make the wrist straight for each way the hand can sit on the
    // haft: the elbow goes to the nearest place to it the arm can reach, and what is left of the bend is taken by the fist
    // turning round the haft and, a little, slanting on it. There is no search and no memory of the frame before: the same
    // pose always gives the same arm, and a smooth move a smooth one.
    float Meet(bool right,Vector3 grip,Vector3 dir,Quaternion seat,Vector3 off,float round,float slack=Slant)
    {
        Transform up=right?upR:upL,lo=right?loR:loL,hand=right?handR:handL;
        float s=right?1:-1;
        var from=up.position;
        float la=Vector3.Distance(lo.position,from),lb=Vector3.Distance(hand.position,lo.position);
        // The trunk's own frame, so it holds in a roll as it does upright.
        var y=(chest.position-hips.position).normalized;
        var x=Vector3.ProjectOnPlane(upR.position-upL.position,y).normalized;var z=Vector3.Cross(x,y);
        var middle=(chest.position+hips.position)*.5f;var easy=x*(.35f*s)-y-z*.25f;
        var along=seat*Vector3.up;var reach=seat*off;var across=Vector3.Cross(along,dir).normalized;
        float roll=0,slant=0,miss=0;var turn=Quaternion.identity;
        Vector3 elbow=lo.position,wrist=hand.position;
        for(int i=0;;i++)
        {
            turn=Quaternion.AngleAxis(roll,dir)*Quaternion.AngleAxis(slant,across);
            var line=turn*along;
            var to=grip-turn*reach-from;
            float want=to.magnitude,d=Mathf.Clamp(want,.02f,(la+lb)*.999f);
            miss=want-d;
            var u=to/Mathf.Max(want,1e-5f);
            float cos=Mathf.Clamp((la*la+d*d-lb*lb)/(2*la*d),-1,1),ring=la*Mathf.Sqrt(1-cos*cos);
            var centre=from+u*(la*cos);
            wrist=from+u*d;
            var straight=Vector3.ProjectOnPlane(wrist-line*lb-centre,u)/Mathf.Max(ring,.02f);
            if(straight.sqrMagnitude>1)straight.Normalize();
            var low=Vector3.ProjectOnPlane(easy,u).normalized;
            elbow=centre+(straight+low*Down).normalized*ring;
            Vector3 e=elbow-middle,f=(elbow+wrist)*.5f-middle,o=elbow-from;
            float let=Down+In*(Within(e,x,z,.235f,.175f)+Within(f,x,z,.2f,.15f))+High*Mathf.Max(0,Vector3.Dot(o,y)+.05f)+Cross*Mathf.Max(0,-Vector3.Dot(o,x)*s-.06f);
            elbow=centre+(straight+low*let).normalized*ring;
            var fore=(wrist-elbow)/lb;
            if(i==Steps){Bent=Mathf.Max(Bent,Vector3.Angle(fore,line));break;}
            var turned=Vector3.Cross(line,fore);
            turned*=Mathf.Acos(Mathf.Clamp(Vector3.Dot(fore,line),-1,1))/Mathf.Max(turned.magnitude,1e-6f);
            var side=Vector3.Cross(dir,line);float arm=side.magnitude;
            float slanting=Vector3.Dot(turned,Quaternion.AngleAxis(roll,dir)*across);
            roll=Mathf.Clamp(roll+Vector3.Dot(Vector3.Cross(turned,line),side/Mathf.Max(arm,1e-6f))/Mathf.Max(arm,.3f)*Give*Mathf.Rad2Deg,-round,round);
            slant=Mathf.Clamp(slant+slanting*Give*Mathf.Rad2Deg,-slack,slack);
        }
        // The elbow is a hinge: both bones are laid so that it folds about its own axis, whatever way the clip had them turned.
        var span=wrist-from;var hinge=right?HingeR:HingeL;
        var fold=Vector3.Cross(Vector3.ProjectOnPlane(elbow-from,span).normalized,span.normalized);
        Vector3 upper=Quaternion.Inverse(up.rotation)*(lo.position-from),lower=Quaternion.Inverse(lo.rotation)*(hand.position-lo.position);
        up.rotation=Laid(hinge,upper,fold,elbow-from);
        lo.rotation=Laid(hinge,lower,fold,wrist-elbow);
        var set=turn*seat;
        // Half of what the hand is turned about the forearm's own length is taken by the forearm.
        var bent=Quaternion.Inverse(lo.rotation*(right?restR:restL))*set;
        bent=Quaternion.FromToRotation(bent*Vector3.up,Vector3.up)*bent;
        var ahead=bent*Vector3.right;
        lo.rotation=Quaternion.AngleAxis(Mathf.Atan2((bent*Vector3.forward).x,ahead.x)*Mathf.Rad2Deg*.5f,wrist-elbow)*lo.rotation;
        hand.rotation=set;
        return miss;
    }
    // The elbow's axis in the upper arm and in the forearm, measured from the body's own clips; it is square to both bones.
    static readonly Vector3 HingeR=new Vector3(-.7f,0,.55f).normalized,HingeL=new Vector3(-.77f,0,-.5f).normalized;
    // A bone's turn that has its own line (bone, in its frame) along a direction and its hinge along the fold.
    static Quaternion Laid(Vector3 hinge,Vector3 bone,Vector3 fold,Vector3 along)
        =>Quaternion.LookRotation(Vector3.Cross(fold,along),along)*Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(hinge,bone),bone));
    // How far inside an upright oval about the trunk a point is: 1 at its middle, 0 at its edge and outside.
    static float Within(Vector3 p,Vector3 x,Vector3 z,float wide,float deep)
    {
        float a=Vector3.Dot(p,x)/wide,b=Vector3.Dot(p,z)/deep;
        return Mathf.Max(0,1-Mathf.Sqrt(a*a+b*b));
    }
    // The way a hand points when nothing says otherwise: from where its elbow hangs easily to what it holds.
    Vector3 Easily(bool right,Vector3 grip)
    {
        var y=(chest.position-hips.position).normalized;var x=Vector3.ProjectOnPlane(upR.position-upL.position,y).normalized;
        return grip-((right?upR:upL).position+x*(right?.1f:-.1f)-y*.24f-Vector3.Cross(x,y)*.02f);
    }
    // Through a blow the weapon keeps the line its clip was made for, and the wrist gives instead: laid along the fingers (GripSeat.Lean)
    // it stood straighter up from the fist and reached less far.
    float blown;
    Vector3 Struck(Vector3 dir,float thick,bool striking)
    {
        blown=Mathf.MoveTowards(blown,striking?1:0,Time.deltaTime*10);
        if(thick<=0 || blown<=0)return dir;
        return handR.rotation*Quaternion.Slerp(Quaternion.identity,Quaternion.Inverse(GripSeat.Lean(false)),Mathf.SmoothStep(0,1,blown))*Quaternion.Inverse(handR.rotation)*dir;
    }
    // The weapon as the item says it sits in the hand, before anything below turns the hand on it.
    static void Settle(Transform model,ItemDefinition w)
    {
        GripSeat.Sit(model,w,false,GripSeat.Right(w));
    }
    // A weapon in the right hand alone. The clip (or its own carried pose) says where the weapon is; only the arm is set.
    void OneHand(CombatController c)
    {
        Path=null;weight=0;
        if(!Bind(c))return;
        var w=c.Weapon;var model=c.Contact!=null?c.Contact.Model:null;
        if(!model || !model.parent || model.parent.parent!=handR)return;
        Settle(model,w);
        // The point of it the fist closes round, and the model about that point.
        var sits=GripSeat.Of(w);var core=sits.core;
        Vector3 dir=model.parent.rotation*GripSeat.Right(w)*Vector3.up,grip=model.position+model.rotation*core;var keep=model.rotation;var seat=handR.rotation;
        Vector3 off=Quaternion.Inverse(handR.rotation)*(grip-handR.position),axis=Quaternion.Inverse(handR.rotation)*dir;
        float round=Free,ask=0;Key want=default;
        bool busy=c.Attack!=null || c.ExtraPose!=null || c.CastGesture.Weight>0;
        guardMix=Mathf.MoveTowards(guardMix,c.Guarding?1:0,Time.deltaTime*9);
        // The small conduits are held out from the body while nothing else is asked of the arm (the bare-handed guard put them
        // against the face), a staff in one hand upright at the side (its foot went through the leg), and on guard a weapon is drawn
        // back to the side of a shield (its hilt was in the board with the fist) and clear of anything else in the other hand.
        // A book or an orb held in both hands is where its own clip has it.
        bool small=Carried.TryGetValue(w.conduit,out var hold) && !c.HeldTwoHanded;
        if(!small && c.Style && c.Style.name=="MovesStaff"){hold=Staved;small=true;}
        if(small){want=Mix(hold.stance,hold.guard,guardMix);ask=busy?0:c.Blend;}
        else if(c.Contact.OffModel && !c.Braced){want=c.Contact.Shielding?Beside:Apart;ask=c.Guarding && !busy?1:0;}
        else carry=0;
        carry=Mathf.MoveTowards(carry,ask,Time.deltaTime*6);
        var blow=Struck(dir,sits.right,c.Attack!=null);
        if(blow!=dir){var lay=Quaternion.FromToRotation(dir,blow);keep=lay*keep;seat=lay*seat;dir=blow;}
        if(carry>0)
        {
            float k=Mathf.SmoothStep(0,1,carry);
            var frame=Frame();
            var line=Vector3.Slerp(dir,frame*want.dir,k).normalized;
            keep=Quaternion.FromToRotation(dir,line)*keep;
            seat=Quaternion.Slerp(Quaternion.FromToRotation(dir,line)*seat,Seat(line,frame*Around(want.dir,want.r),axis),k);
            grip=Vector3.Lerp(grip,hips.position+frame*want.mid,k);dir=line;round=Mathf.Lerp(Free,Set,k);
        }
        Bent=0;
        Reached=Meet(true,grip,dir,seat,off,round);
        if(small && hold.open)
        {
            // A book lies on the open palm, not in the fist.
            Open(false,1,1);
            model.rotation=handR.rotation*Quaternion.AngleAxis(180,Vector3.up)*sits.turn;model.position=handR.position+handR.rotation*OnPalm-model.rotation*core;
        }
        else{model.rotation=keep;model.position=handR.position+handR.rotation*off-keep*core;Open(false,sits.right,w);}
        // The free hand of a small conduit guards the face as a bare one does.
        if(small && guardMix>0 && carry>0 && c.Style && c.Style.name=="Boxing" && !c.Contact.OffModel)Bring(false,Boxed.leftGuard,Mathf.SmoothStep(0,1,carry*guardMix),Frame());
    }
    float carry,carryL;
    // Bare fists, and what is worn on them. The clips' guard was made for a smaller head and put the right hand in this one's cheek
    // and a claw across its eye: between blows both fists are carried out in front of the face.
    void Fists(CombatController c)
    {
        Path=null;weight=0;
        if(!Bind(c))return;
        bool busy=c.Attack!=null || c.ExtraPose!=null || c.CastGesture.Weight>0;
        guardMix=Mathf.MoveTowards(guardMix,c.Guarding?1:0,Time.deltaTime*9);
        // The hand that does not strike keeps its claws out in front: the clips hold it against the eye.
        bool claws=c.Weapon && c.Style && c.Style.name is "MovesClaws" or "MovesClawsBoth";
        bool blow=claws && c.Attack!=null && c.ExtraPose==null;
        carry=Mathf.MoveTowards(carry,busy && !(blow && c.Attack.source==StrikeSource.LeftHand)?0:c.Blend,Time.deltaTime*6);
        carryL=Mathf.MoveTowards(carryL,busy && !(blow && c.Attack.source==StrikeSource.Equipped)?0:c.Blend,Time.deltaTime*6);
        if(carry<=0 && carryL<=0)return;
        float k=Mathf.SmoothStep(0,1,carry),kL=Mathf.SmoothStep(0,1,carryL);
        var pose=claws?Clawed:Boxed;
        var frame=Frame();Bent=0;
        Reached=0;if(carry>0)Reached=Bring(true,Mix(pose.right,pose.rightGuard,guardMix),k,frame);
        // A hand that carries something of its own is posed with it (MeleeContact).
        if(kL>0 && (c.Contact==null || !c.Contact.OffModel))Reached=Mathf.Max(Reached,Bring(false,Mix(pose.left,pose.leftGuard,guardMix),kL,frame));
    }
    // Takes an empty or gloved fist a share k of the way to a key.
    float Bring(bool right,Key want,float k,Quaternion frame)
    {
        var hand=right?handR:handL;var off=right?Fist:FistL;
        Vector3 dir=hand.rotation*Haft,at=hand.position+hand.rotation*off;
        var line=Vector3.Slerp(dir,frame*want.dir,k).normalized;
        var seat=Quaternion.Slerp(Quaternion.FromToRotation(dir,line)*hand.rotation,Seat(line,frame*Around(want.dir,right?want.r:want.l),Haft),k);
        return Meet(right,Vector3.Lerp(at,hips.position+frame*want.mid,k),line,seat,off,Mathf.Lerp(Free,Set,k));
    }
    // A shield in the left hand: the fist closes on the handle at the middle of its back, palm up, and the forearm comes up to it
    // from behind (it used to stand beside the handle, flat against the board). The shield stays where the pose has it, turned
    // square to that forearm. Called when the shield has been placed for the frame (MeleeContact.Steady).
    // at and turn: the middle of its back and the way it stands, before the model's own seat.
    public static void Bear(Transform owner,Transform shield,ItemDefinition item,Vector3 at,Quaternion turn)
    {
        var c=owner && shield?owner.GetComponent<CombatController>():null;
        if(!c)return;
        var hold=c.GetComponent<WeaponHold>();
        if(!hold)hold=c.gameObject.AddComponent<WeaponHold>();
        if(!hold.Bind(c))return;
        hold.borne=shield;hold.borneAs=item;hold.borneAt=at;hold.borneTurn=turn;
        hold.Shield(shield,item,at,turn);
    }
    // The shield Bear has just placed, moved by this much and taken up again, so a raised shield (DungeonGait.ShieldGuardArm) is
    // still held with a straight wrist. False when there is none.
    public static bool Lift(CombatController c,Vector3 by)
    {
        var hold=c?c.GetComponent<WeaponHold>():null;
        if(!hold || !hold.borne || c.Contact==null || hold.borne!=c.Contact.OffModel || !hold.Bind(c))return false;
        hold.Shield(hold.borne,hold.borneAs,hold.borneAt+by,hold.borneTurn);
        return true;
    }
    Transform borne;ItemDefinition borneAs;Vector3 borneAt;Quaternion borneTurn;
    // The bend left in the shield hand's wrist, degrees (tests).
    public float ShieldBent {get;private set;}
    void Shield(Transform shield,ItemDefinition item,Vector3 at,Quaternion turn)
    {
        var easy=Easily(false,at).normalized;
        float aside=Mathf.Asin(Mathf.Clamp(Vector3.Dot(easy,turn*Vector3.right),-1,1))*Mathf.Rad2Deg;
        turn=Quaternion.AngleAxis(Mathf.Clamp(aside,-25,25),turn*Vector3.up)*turn;
        // The handle runs across the back; the thumb is on the outer side.
        var across=Vector3.ProjectOnPlane(upR.position-upL.position,chest.position-hips.position);
        var bar=turn*Vector3.right;if(Vector3.Dot(bar,across)>=0)bar=-bar;
        var seat=GripSeat.Of(item);var line=Haft;var fist=FistL;
        if(seat.upright){bar=turn*Vector3.up;line=GripSeat.Lean(true)*Haft;fist+=GripSeat.Push(seat.left,true);}
        float bent=Bent;Bent=0;
        Meet(false,at,bar,Seat(bar,easy,line),fist,Set,seat.upright?4:Slant);Open(true,seat.left,item);
        ShieldBent=Bent;Bent=bent;
        // With its bar in the closed fist; one with no bar is held a little clear, so no knuckle comes through its face.
        GripSeat.Set(shield,item,handL.position+handL.rotation*fist+turn*Vector3.forward*(seat.upright?0:.012f),turn);
    }
    // What the off hand holds by its stem (a symbol, a chime, a relic): the fingers open round it. Called once that hand has its pose.
    public static void OpenLeft(CombatController c,ItemDefinition held)
    {
        float r=GripSeat.Of(held).right;
        if(!c || r<=0 && GripFingers.Of(held,true)==null)return;
        var hold=c.GetComponent<WeaponHold>();
        if(!hold)hold=c.gameObject.AddComponent<WeaponHold>();
        if(!hold.Bind(c))return;
        if(held.conduit!=ConduitKind.None && held.light==LightKind.None)hold.Staid(c);
        hold.Open(true,r,held);
    }
    // A staff or symbol carried in the off hand is kept where it was through a blow of the other hand: the turn of the shoulders swung it
    // further than the hand that struck.
    float staid;Vector3 staidAt;
    void Staid(CombatController c)
    {
        bool blow=c.Attack!=null && !c.HeldTwoHanded;var frame=Frame();
        var grip=handL.position+handL.rotation*FistL;
        if(!blow && staid<=0)staidAt=Quaternion.Inverse(frame)*(grip-hips.position);
        staid=Mathf.MoveTowards(staid,blow?1:0,Time.deltaTime*7);
        if(staid<=0)return;
        float bent=Bent;
        Meet(false,Vector3.Lerp(grip,hips.position+frame*staidAt,.6f*Mathf.SmoothStep(0,1,staid)),handL.rotation*Haft,handL.rotation,FistL,Free);
        Bent=bent;
    }
    // For FingerFit: leaves the hands as their poses close them.
    public static bool Shut;
    public static Vector3 FistRight=>Fist;
    public static Vector3 FistLeft=>FistL;
    public static Vector3 HaftLine=>Haft;
    // Each finger closes on the handle it is on: by the measured shares of this model where there are any (GripFingers), else all four
    // alike by the haft's thickness.
    void Open(bool left,float r,ItemDefinition w)
    {
        if(Shut)return;
        var each=GripFingers.Of(w,left,combat && combat.HeldTwoHanded);
        if(each==null && r<=0)return;
        var share=GripSeat.Opening(r);Open(left,share.x,share.y,each);
    }
    // Lets a hand open a share of the way to the hand as it was modelled, from the turn its pose gives each joint. A joint nothing has
    // posed since (time stopped, or asked twice in a frame) opens from what it was opened from before, so it never creeps.
    void Open(bool left,float finger,float thumb,float[] each=null)
    {
        foreach(var j in Fingers(left))
        {
            if(!j.done || !j.set.Equals(j.joint.localRotation))j.from=j.joint.localRotation;
            j.joint.localRotation=Quaternion.SlerpUnclamped(j.from,j.rest,j.thumb?thumb:each!=null && j.part>=0?each[j.part]:finger);
            j.set=j.joint.localRotation;j.done=true;
        }
    }
    sealed class Joint{public Transform joint;public Quaternion rest,from,set;public bool thumb,done;public int part;}
    // Each hand's finger joints and their turns as the body was modelled: an open hand.
    List<Joint> fingersR,fingersL;
    List<Joint> Fingers(bool left)
    {
        var list=left?fingersL:fingersR;
        if(list!=null)return list;
        list=new();var hand=left?handL:handR;
        foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!skin.sharedMesh || System.Array.IndexOf(skin.bones,hand)<0)continue;
            var bones=skin.bones;var bind=skin.sharedMesh.bindposes;
            for(int i=0;i<bones.Length && i<bind.Length;i++)
            {
                if(!bones[i] || bones[i]==hand || !bones[i].IsChildOf(hand))continue;
                int up=System.Array.IndexOf(bones,bones[i].parent);
                if(up>=0)list.Add(new Joint{joint=bones[i],rest=bind[up].rotation*Quaternion.Inverse(bind[i].rotation),thumb=bones[i].name.Contains("Thumb"),part=GripFingers.Part(bones[i].name)});
            }
            break;
        }
        if(left)fingersL=list;else fingersR=list;
        return list;
    }
    // The frame the paths are written in: at the hips, facing where the body faces, turned a little with the shoulders
    // (the borrowed body clips twist far more than a two-handed blow wants).
    Quaternion Frame()
    {
        var across=Vector3.ProjectOnPlane(upR.position-upL.position,Vector3.up);
        var facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized,Vector3.up);
        float twist=across.sqrMagnitude<1e-4f?0:Vector3.SignedAngle(transform.right,across,Vector3.up);
        return Quaternion.AngleAxis(twist*.25f,Vector3.up)*facing;
    }
    void Apply(CombatController c,Grip g)
    {
        if(!Bind(c))return;
        var model=c.Contact!=null?c.Contact.Model:null;
        if(!model || !model.parent || model.parent.parent!=handR){Path=null;return;}
        arts=WeaponArts.Of(c);
        Settle(model,c.Weapon);
        // How far down the haft from the right hand the left one goes: the moveset's span, or as far as this haft is long.
        var sits=GripSeat.Of(c.Weapon);float far=2*g.right;if(sits.apart>0 && g.lead==Vector3.zero)far=Mathf.Min(far,sits.apart);
        float dt=Time.deltaTime;
        var frame=Frame();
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
        var front=g.front;
        if(g.raised!=null && arts)
        {
            drawMix=Mathf.MoveTowards(drawMix,arts.Drawing || arts.Aiming?1:0,dt*6);
            // The string hand goes to the string only while drawing; aiming alone raises the bow and leaves that hand be.
            pullMix=Mathf.MoveTowards(pullMix,arts.Drawing?1:0,dt*6);
            if(drawMix>0)
            {
                float s=Mathf.SmoothStep(0,1,drawMix);
                want=Mix(want,g.raised[0],s);path=arts.Drawing?"draw":path;
                // A drawn bow's string runs straight back from the aim.
                if(g.kind==Kind.Bow)front=Vector3.Slerp(front,Vector3.right*front.magnitude,s);
            }
        }
        bool bell=path=="clip" && a!=null && !a.fullBody;
        weight=bell?target:Mathf.MoveTowards(weight,target,dt*8);
        Path=path;Authored=weight;Bent=0;
        // The weapon as the pose has it, and as it is wanted. The fist closes at the grip; the weapon's own origin is slide
        // further along the haft (and off it by the model's own heart).
        Vector3 poseDir=model.parent.rotation*GripSeat.Right(c.Weapon)*Vector3.up,offR=Fist+GripSeat.Push(sits.right,false),poseGrip=handR.position+handR.rotation*offR,axisR=Quaternion.Inverse(handR.rotation)*poseDir,heart=Heart(c.Weapon);
        var wantDir=frame*want.dir;
        // The paths were set for thin hafts: a thick one is carried that much further off the thigh (a spear) or ahead of the hips.
        var clear=g.kind!=Kind.TwoHands || sits.right<=0?Vector3.zero:g.lead!=Vector3.zero?new Vector3(.012f+sits.right*.5f,0,0):new Vector3(0,0,Mathf.Max(0,Mathf.Max(sits.right,sits.left)-.018f));
        var wantGrip=origin+frame*(want.mid+clear)+wantDir*g.right;
        var dir=Vector3.Slerp(Struck(poseDir,sits.right,a!=null),wantDir,weight).normalized;
        var grip=Vector3.Lerp(poseGrip,wantGrip,weight);
        WantedDir=wantDir;WantedGrip=wantGrip;
        float round=Mathf.Lerp(Free,Set,weight);
        if(weight>.001f)
        {
            // Bring the grip within both arms' reach before setting them.
            float reach=Vector3.Distance(upR.position,loR.position)+Vector3.Distance(loR.position,handR.position);
            if(g.kind==Kind.TwoHands)
                for(int i=0;i<3;i++)
                {
                    var r=grip-upR.position;var l=g.lead!=Vector3.zero?Vector3.zero:grip-dir*far-upL.position;
                    float over=Mathf.Max(0,r.magnitude-reach*1.08f),overL=Mathf.Max(0,l.magnitude-reach*1.08f);
                    grip-=r.normalized*over*.6f+l.normalized*overL*.6f;
                }
        }
        // The edge keeps the turn the clip gives it, so a blow lands on the same side of the blade however the fist sits.
        var lay=Quaternion.FromToRotation(poseDir,dir);var keep=lay*model.rotation;
        if(front!=Vector3.zero)keep=Quaternion.Slerp(keep,Quaternion.LookRotation(Vector3.ProjectOnPlane(frame*front,dir).normalized,dir),weight);
        var seat=lay*handR.rotation;
        if(weight>0)seat=Quaternion.Slerp(seat,Seat(dir,frame*Around(want.dir,want.r),axisR),weight);
        float miss=Meet(true,grip,dir,seat,offR,round);
        var fist=handR.position+handR.rotation*offR;
        model.rotation=keep;model.position=fist+dir*g.slide-keep*heart;
        Open(false,sits.right,c.Weapon);if(g.kind!=Kind.Bow)Open(true,sits.left,c.Weapon);
        if(g.kind==Kind.TwoHands)
        {
            var off=Probe(c.Weapon);
            if(off)
            {
                var at=fist-dir*far;
                if(g.lead!=Vector3.zero)
                {
                    var anchor=origin+frame*g.lead;
                    at=fist+dir*Mathf.Clamp(Vector3.Dot(anchor-fist,dir),.07f,.6f);
                    // Out of the lead arm's reach, it takes the haft where the haft passes nearest its shoulder.
                    float reachL=Vector3.Distance(upL.position,loL.position)+Vector3.Distance(loL.position,handL.position);
                    if(Vector3.Distance(at,upL.position)>reachL*1.05f)at=fist+dir*Mathf.Clamp(Vector3.Dot(upL.position-fist,dir),.07f,.6f);
                }
                else if(g.apart.x>0)at=fist-dir*Mathf.Clamp(Vector3.Dot(fist-origin-frame*g.near,dir),g.apart.x,g.apart.y);
                miss=Mathf.Max(miss,Off(off,at,dir,Seat(dir,Easily(false,at),Quaternion.Inverse(handL.rotation)*off.up),frame,want,round));
                OffGap=Vector3.Distance(off.position,at);
            }
        }
        else if(g.kind==Kind.Pair && arts && arts.Twin)
        {
            var twin=arts.Twin;
            GripSeat.Sit(twin,c.Weapon,true,GripSeat.Twin(c.Weapon));
            var o=Mix(Sample(g.offStance,Mathf.PingPong(Time.time*.25f,1)),Sample(g.offGuard,0),guardMix);
            var od=Vector3.Slerp(twin.up,frame*o.dir,weight).normalized;
            var og=Vector3.Lerp(twin.position,origin+frame*o.mid,weight);
            var edge=Quaternion.FromToRotation(twin.up,od)*twin.rotation;
            var offL=Quaternion.Inverse(handL.rotation)*(twin.position-handL.position);
            Off(twin,og,od,Quaternion.FromToRotation(twin.up,od)*handL.rotation,frame,o,round);
            twin.rotation=edge;twin.position=handL.position+handL.rotation*offL;
            OffGap=0;
        }
        else if(g.kind==Kind.Bow && pullMix>0)
        {
            // The string hand comes back from the grip toward the face as the draw gathers, closed round the string.
            var off=Probe(c.Weapon);
            if(off)
            {
                var aim=Vector3.ProjectOnPlane(fist-upR.position,Vector3.up).normalized;
                if(aim.sqrMagnitude<.01f)aim=frame*Vector3.forward;
                // On the string itself: where it rests behind the grip, and back with it as it is drawn.
                var at=Vector3.Lerp(off.position,fist-aim*(arts?arts.Brace+arts.StringDraw:.08f)+Vector3.up*.03f,pullMix);
                var line=Vector3.Slerp(off.up,Vector3.up,pullMix).normalized;
                var seatL=Quaternion.Slerp(Quaternion.FromToRotation(off.up,line)*handL.rotation,Seat(line,aim,Quaternion.Inverse(handL.rotation)*off.up),pullMix);
                Meet(false,at,line,seatL,Quaternion.Inverse(handL.rotation)*(off.position-handL.position),Free);
            }
        }
        Reached=miss;
    }
    // The off hand on a haft or a second blade: sitting the way it does with a borrowed clip (seat), or the way the key says.
    float Off(Transform held,Vector3 at,Vector3 dir,Quaternion seat,Quaternion frame,Key want,float round)
    {
        Vector3 off=Quaternion.Inverse(handL.rotation)*(held.position-handL.position),axis=Quaternion.Inverse(handL.rotation)*held.up;
        if(weight>0)seat=Quaternion.Slerp(seat,Seat(dir,frame*Around(want.dir,want.l),axis),weight);
        return Meet(false,at,dir,seat,off,round);
    }

    static Key K(float t,float x,float y,float z,float dx,float dy,float dz,float r=0,float l=0)=>new(t,x,y,z,dx,dy,dz,r,l);
    static Key At(float t,Key k)=>new(t,k.mid.x,k.mid.y,k.mid.z,k.dir.x,k.dir.y,k.dir.z,k.r,k.l);
    static Key[] Path_(Key[] stance,params Key[] keys)
    {
        var all=new List<Key>{At(0,stance[0])};
        all.AddRange(keys);
        all.Add(At(1,stance[0]));
        return all.ToArray();
    }
    // The small conduits in the right hand, which have no moveset of their own: held out ahead, and up across the chest on guard.
    // A book is carried on the open palm.
    static readonly Dictionary<ConduitKind,(Key stance,Key guard,bool open)> Carried=new()
    {
        [ConduitKind.Wand]=(K(0,.203f,.175f,.343f,-.076f,.625f,.777f,-17),K(0,.105f,.248f,.329f,-.426f,.892f,.148f,-1),false),
        [ConduitKind.Orb]=(K(0,.2f,.17f,.32f,-.051f,.952f,.301f,-1),K(0,.132f,.257f,.322f,-.205f,.961f,.186f,-5),false),
        [ConduitKind.Grimoire]=(K(0,.135f,.315f,.354f,.961f,.062f,.27f,-60),K(0,.05f,.373f,.331f,.71f,.581f,.399f,-63),true),
    };
    // Where the book's own origin (the foot of its spine edge) lies in the hand.
    static readonly Vector3 OnPalm=new Vector3(-.076f,-.012f,.032f);
    static readonly (Key stance,Key guard,bool open) Staved=(K(0,.27f,.19f,.3f,-.095f,.946f,.31f,14),K(0,.162f,.24f,.322f,-.363f,.922f,.134f,-1),false);
    // Bare or gloved fists, and claws, between blows: both hands out ahead of the face, the claws low and pointing at the foe.
    static readonly (Key right,Key rightGuard,Key left,Key leftGuard) Boxed=(K(0,.132f,.484f,.375f,.382f,.8f,-.463f,-27),K(0,.129f,.578f,.4f,.3f,.682f,-.667f,-23),
        K(0,-.148f,.468f,.42f,-.197f,.782f,-.591f,0,21),K(0,-.124f,.563f,.418f,-.171f,.627f,-.76f,0,19));
    static readonly (Key right,Key rightGuard,Key left,Key leftGuard) Clawed=(K(0,.16f,.347f,.384f,.227f,.965f,-.128f,-22),K(0,.145f,.507f,.395f,.648f,.625f,-.436f,-39),
        K(0,-.165f,.335f,.416f,-.217f,.959f,-.184f,0,25),K(0,-.138f,.503f,.405f,-.522f,.619f,-.587f,0,33));
    // A weapon in the right hand while the left holds a shield up.
    static readonly Key Beside=K(0,.252f,.175f,.137f,.106f,.887f,.449f,-10);
    // ...and on guard while it holds up a light, a symbol or another small conduit.
    static readonly Key Apart=K(0,.045f,.371f,.374f,-.187f,.972f,.141f,-34);
    // Every key: time, the grip's middle, the haft's line, and how the right and the left fist sit round it. The wind-ups and
    // recoveries were found by search, both wrists against the whole move; while a blow can land the grip stays within 7 cm
    // and the line within 16 degrees of the paths first authored.
    static Dictionary<string,Grip> Author()
    {
        var all=new Dictionary<string,Grip>();
        // Ashen Greatsword: both hands on a long grip, the right at the guard; wide flat sweeps and a falling cleave.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.16f,right=.08f};
            g.stance=new[]{K(0,.013f,.125f,.374f,.059f,.655f,.753f,-40,60),K(1,.013f,.135f,.37f,.055f,.678f,.733f,-40,60)};
            g.guard=new[]{K(0,-.011f,.268f,.321f,.441f,.869f,.226f,-49,56)};
            g.moves["greatsword.Sweep"]=g.moves["greatsword.Sweep2"]=Path_(g.stance,
                K(.26f,.309f,.174f,.076f,.647f,.59f,-.482f,-1,120),K(.38f,.192f,.124f,.253f,.91f,.267f,.315f,-42,73),
                K(.47f,.018f,.115f,.373f,.036f,.109f,.993f,-68,56),K(.58f,-.245f,.159f,.23f,-.866f,-.023f,.499f,-91,8),
                K(.74f,-.495f,.246f,.104f,-.663f,.744f,-.087f,-118,-8),K(.9f,-.079f,.08f,.345f,.009f,.701f,.713f,-66,40));
            g.moves["greatsword.ReturnCut"]=Path_(g.stance,
                K(.26f,-.422f,.207f,.156f,-.787f,.606f,.117f,-116,36),K(.38f,-.192f,.203f,.285f,-.877f,.42f,.235f,-83,36),
                K(.47f,.003f,.169f,.409f,.329f,.04f,.944f,-50,110),K(.58f,.206f,.147f,.292f,.959f,.042f,.281f,-36,66),
                K(.74f,.314f,.066f,.097f,.811f,.291f,-.507f,42,81),K(.9f,.11f,.041f,.291f,.535f,.608f,.586f,-54,52));
            g.moves["greatsword.Cleave"]=Path_(g.stance,
                K(.3f,.144f,.526f,.071f,-.026f,.016f,-1,-80,92),K(.4f,.008f,.529f,.306f,.093f,.86f,.501f,-113,71),
                K(.48f,.02f,.21f,.398f,.003f,.159f,.987f,-82,75),K(.58f,.054f,-.048f,.342f,-.151f,-.639f,.754f,-103,88),
                K(.78f,.071f,.035f,.37f,.003f,-.141f,.99f,-57,77));
            all["MovesGreatsword"]=g;
        }
        // Warden's Spear: the right hand behind, the left ahead; thrusts along the line of the haft.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.3f,right=0,slide=.45f,lead=new Vector3(-.02f,.155f,.27f)};
            g.stance=new[]{K(0,.19f,.049f,.058f,-.396f,.457f,.796f,-1,65),K(1,.195f,.054f,.058f,-.384f,.471f,.794f,0,67)};
            g.guard=new[]{K(0,.243f,.168f,.322f,-.865f,.322f,.385f,-7,57)};
            g.moves["spear.Stab"]=g.moves["spear.Stab2"]=Path_(g.stance,
                K(.28f,.138f,.162f,.002f,-.253f,.253f,.934f,-70,74),K(.44f,.032f,.15f,.191f,-.234f,.041f,.971f,-75,22),
                K(.58f,.025f,.145f,.18f,-.229f,.013f,.973f,-75,22),K(.8f,-.014f,.122f,.161f,-.474f,.086f,.876f,-77,49));
            g.moves["spear.LungeThrust"]=Path_(g.stance,
                K(.3f,.145f,.134f,-.098f,-.203f,.256f,.945f,-76,73),K(.45f,.055f,.212f,.208f,-.201f,.026f,.979f,-99,44),
                K(.62f,.046f,.203f,.193f,-.179f,-.018f,.984f,-57,36),K(.85f,.003f,.115f,.154f,-.476f,.091f,.875f,-96,46));
            g.moves["spear.Lunge"]=Path_(g.stance,
                K(.3f,.131f,.114f,-.14f,-.16f,.235f,.959f,-39,108),K(.48f,.008f,.17f,.172f,-.14f,.17f,.975f,-110,33),
                K(.66f,.042f,.169f,.175f,-.223f,-.016f,.975f,-89,31),K(.86f,-.007f,.109f,.165f,-.365f,.119f,.923f,-81,47));
            all["MovesSpear"]=g;
        }
        // Gravel Maul: a heavy head carried high; it comes down rather than across.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.2f,right=.1f,slide=.2f};
            g.stance=new[]{K(0,-.027f,.279f,.347f,-.118f,.933f,.34f,-44,47),K(1,-.024f,.285f,.343f,-.118f,.94f,.321f,-44,46)};
            g.guard=new[]{K(0,-.014f,.26f,.327f,.546f,.821f,.169f,-51,49)};
            g.moves["warhammer.Chop"]=Path_(g.stance,
                K(.3f,.161f,.515f,.092f,.343f,.295f,-.892f,-108,58),K(.42f,.083f,.413f,.234f,-.029f,.873f,.487f,-131,106),
                K(.5f,.014f,.15f,.4f,-.001f,.118f,.993f,-83,67),K(.6f,-.047f,-.104f,.304f,-.004f,-.625f,.781f,-88,88),
                K(.8f,-.026f,-.053f,.342f,.293f,-.19f,.937f,-81,81));
            g.moves["warhammer.Sweep"]=Path_(g.stance,
                K(.28f,.341f,.124f,.067f,.694f,.486f,-.531f,4,115),K(.4f,.189f,.06f,.258f,.962f,.155f,.223f,-27,62),
                K(.49f,.01f,.032f,.39f,.153f,.019f,.988f,-61,50),K(.6f,-.277f,.083f,.233f,-.813f,-.059f,.58f,-103,5),
                K(.78f,-.468f,.144f,.032f,-.516f,-.701f,.491f,-65,54));
            g.moves["warhammer.Cleave"]=Path_(g.stance,
                K(.32f,.177f,.551f,.077f,.393f,.02f,-.919f,-97,28),K(.43f,.083f,.424f,.226f,-.029f,.901f,.433f,-84,116),
                K(.5f,.017f,.179f,.41f,.003f,.134f,.991f,-91,65),K(.6f,-.019f,-.154f,.307f,-.066f,-.718f,.693f,-92,83),
                K(.82f,-.006f,-.093f,.372f,.249f,-.071f,.966f,-46,70));
            all["MovesWarhammer"]=g;
        }
        // Bearded Axe: both hands low on the haft; diagonal cuts down from either shoulder and a chop.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.18f,right=.09f};
            g.stance=new[]{K(0,.006f,.245f,.332f,-.1f,.846f,.524f,-42,58),K(1,.007f,.252f,.327f,-.109f,.862f,.495f,-42,57)};
            g.guard=new[]{K(0,-.012f,.261f,.319f,.517f,.837f,.179f,-54,53)};
            g.moves["battleaxe.SlashR"]=Path_(g.stance,
                K(.26f,.246f,.427f,.159f,.409f,.847f,-.339f,-9,113),K(.4f,.148f,.372f,.314f,.549f,.654f,.52f,-55,61),
                K(.48f,.005f,.229f,.426f,-.291f,.114f,.95f,-63,52),K(.6f,-.255f,.021f,.285f,-.538f,-.597f,.595f,-86,67),
                K(.78f,-.27f,.166f,.317f,.164f,-.948f,.271f,-115,185));
            g.moves["battleaxe.SlashL"]=Path_(g.stance,
                K(.26f,-.293f,.316f,.109f,-.382f,.922f,-.065f,-131,8),K(.4f,-.151f,.367f,.329f,-.37f,.831f,.416f,-78,40),
                K(.48f,-.034f,.239f,.398f,.516f,-.195f,.834f,-74,150),K(.6f,.187f,.002f,.307f,.835f,-.499f,.232f,-51,85),
                K(.78f,.279f,-.023f,.163f,.93f,.172f,-.326f,30,84));
            g.moves["battleaxe.Chop"]=Path_(g.stance,
                K(.3f,.11f,.532f,.061f,.131f,.076f,-.988f,-80,66),K(.42f,.115f,.472f,.258f,.157f,.884f,.441f,-85,81),
                K(.5f,.015f,.205f,.452f,.071f,.214f,.974f,-87,52),K(.6f,-.038f,-.022f,.391f,-.11f,-.668f,.736f,-92,80),
                K(.8f,-.174f,.1f,.396f,.671f,.06f,.739f,-37,41));
            g.moves["battleaxe.Cleave"]=Path_(g.stance,
                K(.32f,.169f,.55f,.011f,.081f,.124f,-.989f,-93,74),K(.43f,.118f,.512f,.231f,.216f,.91f,.354f,-111,110),
                K(.5f,.048f,.198f,.451f,-.132f,.169f,.977f,-95,84),K(.6f,.062f,-.075f,.402f,-.153f,-.753f,.64f,-86,74),
                K(.82f,.209f,.112f,.546f,.084f,.021f,.996f,-70,92));
            all["MovesBattleaxe"]=g;
        }
        // Twin Fangs: a blade in each hand held forward and apart, crossed before the chest on guard with the hands well clear of either
        // edge; the strikes keep their quick, alternating clips.
        {
            var g=new Grip{kind=Kind.Pair,span=0,right=0};
            g.stance=new[]{K(0,.201f,.144f,.312f,-.161f,.755f,.635f,1),K(1,.201f,.153f,.305f,-.161f,.77f,.617f,1)};
            g.guard=new[]{K(0,.124f,.241f,.339f,-.633f,.761f,.139f,-17)};
            g.offStance=new[]{K(0,-.146f,.174f,.309f,.12f,.774f,.622f,0,34),K(1,-.146f,.183f,.302f,.12f,.788f,.604f,0,34)};
            g.offGuard=new[]{K(0,-.143f,.22f,.287f,.592f,.806f,.007f,0,28)};
            all["MovesDagger"]=g;
        }
        // Yew Longbow: carried at the side in the bow hand, clear of the legs, its string on the inner side of the forearm; raised
        // upright and drawn to the chest while the button is held.
        {
            var g=new Grip{kind=Kind.Bow,span=0,right=0,front=new Vector3(.82f,0,-.57f)};
            g.stance=new[]{K(0,.288f,.168f,.27f,-.12f,.949f,.291f,13),K(1,.288f,.175f,.265f,-.12f,.953f,.278f,13)};
            g.guard=new[]{K(0,.151f,.259f,.318f,-.455f,.876f,.156f,-1)};
            g.raised=new[]{K(0,.1f,.37f,.475f,0,1,.01f,-10)};
            all["MovesLongbow"]=g;
        }
        // Heavy Crossbow: the right hand on the stock before the butt, the left under it behind the bow, its top up; levelled from
        // the shoulder while it is spanned and aimed.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.18f,right=-.09f,front=new Vector3(0,1,0)};
            g.stance=new[]{K(0,.041f,.128f,.294f,-.589f,.069f,.805f,-24,49),K(1,.041f,.134f,.292f,-.589f,.08f,.804f,-24,49)};
            g.guard=new[]{K(0,-.006f,.261f,.379f,-.584f,.606f,.54f,-30,64)};
            g.raised=new[]{K(0,.133f,.318f,.258f,-.095f,-.011f,.995f,-42,87)};
            all["MovesCrossbow"]=g;
        }
        // Section 10 (sp-equipment): the two-handed grips of the versatile families, each with its own blows.
        // A one-handed sword taken in both hands: the left hand closes under the right on the short grip. The arming sword,
        // the longsword and the katana each have their own set (section 10) over these weapon paths: a descending diagonal,
        // a rising cut, an overhead finish, a plunging thrust, the katana's flowing horizontal cut.
        foreach(var (set,prefix) in new[]{("MovesSwordTwo","swordtwo."),("MovesLongswordTwo","longswordtwo."),("MovesKatanaTwo","katanatwo.")})
        {
            var g=new Grip{kind=Kind.TwoHands,span=.11f,right=.055f};
            g.stance=new[]{K(0,.054f,.148f,.376f,.012f,.706f,.708f,-37,61),K(1,.054f,.158f,.371f,.005f,.731f,.682f,-36,60)};
            g.guard=new[]{K(0,0,.278f,.327f,.417f,.884f,.211f,-49,64)};
            g.moves[prefix+"Diagonal"]=Path_(g.stance,
                K(.27f,.264f,.45f,.138f,.109f,.652f,-.75f,-28,105),K(.38f,.169f,.378f,.277f,.441f,.587f,.679f,-76,72),
                K(.47f,.023f,.152f,.384f,-.271f,-.146f,.951f,-92,56),K(.6f,-.196f,-.013f,.22f,-.686f,-.283f,.67f,-107,22),
                K(.8f,-.335f,.198f,.109f,-.597f,-.498f,.628f,-72,53));
            g.moves[prefix+"Rising"]=Path_(g.stance,
                K(.26f,-.348f,.195f,.081f,-.687f,-.463f,.56f,-80,35),K(.38f,-.191f,.052f,.278f,-.434f,-.297f,.851f,-37,33),
                K(.47f,.012f,.194f,.413f,.494f,.265f,.828f,-79,70),K(.6f,.199f,.418f,.26f,.616f,.666f,.421f,-66,94),
                K(.8f,.208f,.443f,.154f,.373f,.906f,-.202f,-53,111));
            g.moves[prefix+"Overhead"]=g.moves[prefix+"Crown"]=Path_(g.stance,
                K(.3f,.141f,.529f,.126f,-.033f,.079f,-.996f,-62,92),K(.4f,.041f,.498f,.282f,.01f,.864f,.504f,-97,84),
                K(.48f,.021f,.219f,.401f,-.009f,.104f,.995f,-80,63),K(.58f,.006f,-.029f,.335f,-.129f,-.446f,.886f,-100,82),
                K(.78f,.029f,-.019f,.297f,.018f,-.33f,.944f,-75,78));
            g.moves[prefix+"Plunge"]=Path_(g.stance,
                K(.3f,.106f,.183f,.124f,.354f,.546f,.759f,-65,126),K(.46f,.03f,.123f,.392f,-.03f,-.063f,.998f,-86,56),
                K(.62f,.028f,.155f,.407f,-.033f,.103f,.994f,-82,62),K(.82f,.06f,.111f,.259f,.122f,.196f,.973f,-58,50));
            g.moves[prefix+"Flow"]=g.moves[prefix+"Flow2"]=Path_(g.stance,
                K(.24f,.272f,.182f,.087f,.69f,.615f,-.381f,-10,87),K(.36f,.176f,.125f,.271f,.924f,.259f,.281f,-8,64),
                K(.46f,.016f,.128f,.379f,-.058f,.042f,.997f,-82,44),K(.58f,-.235f,.16f,.197f,-.794f,.041f,.607f,-107,57),
                K(.76f,-.34f,.23f,.161f,-.719f,.694f,-.04f,-107,43));
            all[set]=g;
        }
        // A mace or scepter in both hands: planted rotational cleaves, the weight swung through the hips, and a crushing blow.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.13f,right=.065f,slide=.06f};
            g.stance=new[]{K(0,-.033f,.237f,.286f,-.28f,.794f,.54f,-46,51),K(1,-.028f,.244f,.283f,-.279f,.808f,.519f,-46,51)};
            g.guard=new[]{K(0,.001f,.262f,.32f,.467f,.86f,.205f,-52,61)};
            g.moves["macetwo.Wheel"]=Path_(g.stance,
                K(.28f,.325f,.184f,.029f,.682f,.484f,-.548f,1,126),K(.4f,.212f,.081f,.26f,.923f,.216f,.32f,-18,63),
                K(.5f,.008f,.086f,.41f,-.167f,.001f,.986f,-82,18),K(.62f,-.326f,.129f,.195f,-.807f,.038f,.59f,-104,48),
                K(.8f,-.418f,.241f,.163f,-.645f,.758f,-.095f,-111,38));
            g.moves["macetwo.WheelBack"]=Path_(g.stance,
                K(.28f,-.4f,.255f,.092f,-.568f,.821f,-.058f,-126,25),K(.4f,-.212f,.125f,.307f,-.853f,.181f,.489f,-75,60),
                K(.5f,.025f,.13f,.461f,.046f,.219f,.975f,-42,122),K(.62f,.3f,.134f,.272f,.961f,.136f,.24f,-42,79),
                K(.8f,.292f,.089f,.106f,.867f,.326f,-.378f,-10,101));
            g.moves["macetwo.Crush"]=Path_(g.stance,
                K(.32f,.019f,.484f,.044f,.028f,-.253f,-.967f,-92,76),K(.43f,.102f,.485f,.273f,.21f,.894f,.397f,-129,87),
                K(.5f,.026f,.155f,.421f,.016f,.078f,.997f,-53,55),K(.6f,.036f,-.145f,.307f,-.044f,-.712f,.701f,-91,92),
                K(.82f,.023f,-.068f,.403f,.166f,-.149f,.975f,-79,84));
            all["MovesMaceTwo"]=g;
        }
        // A staff braced in both hands, held wide like a quarterstaff: a jab, swings from either side and a low sweep. The lower
        // hand slides up the staff when the arms would cross.
        {
            var g=new Grip{kind=Kind.TwoHands,span=.46f,right=.23f,slide=-.42f,apart=new Vector2(.14f,.46f),near=new Vector3(-.16f,.06f,.22f)};
            g.stance=new[]{K(0,.012f,.301f,.384f,.465f,.859f,.216f,-44,22),K(1,.012f,.308f,.379f,.465f,.866f,.187f,-44,22)};
            g.guard=new[]{K(0,-.004f,.293f,.327f,.761f,.625f,.173f,-55,16)};
            g.moves["stafftwo.Jab"]=Path_(g.stance,
                K(.22f,-.128f,.321f,.044f,.453f,-.374f,.809f,-68,79),K(.4f,.087f,.127f,.351f,-.234f,.172f,.957f,-45,100),
                K(.56f,.086f,.138f,.31f,-.015f,.068f,.998f,-45,105),K(.8f,-.157f,.32f,.192f,.52f,-.139f,.843f,-73,94));
            g.moves["stafftwo.SwingR"]=Path_(g.stance,
                K(.26f,.251f,.221f,.085f,.714f,.564f,-.416f,1,75),K(.38f,.19f,.209f,.26f,.964f,.258f,.067f,-54,56),
                K(.47f,-.043f,.251f,.37f,.293f,.036f,.956f,-75,36),K(.6f,-.162f,.143f,.265f,-.839f,.053f,.542f,-37,17),
                K(.8f,-.061f,.054f,.287f,-.58f,.753f,.31f,-100,77));
            g.moves["stafftwo.SwingL"]=Path_(g.stance,
                K(.26f,-.25f,.25f,.209f,-.13f,.93f,.345f,-120,2),K(.38f,-.178f,.167f,.293f,-.792f,.459f,.402f,-79,61),
                K(.47f,-.057f,.245f,.364f,.146f,.041f,.988f,-72,77),K(.6f,.158f,.212f,.261f,.978f,.172f,.12f,-53,98),
                K(.8f,.296f,.186f,.117f,.786f,.398f,-.473f,4,67));
            g.moves["stafftwo.Sweep"]=Path_(g.stance,
                K(.28f,.356f,-.136f,.141f,.849f,.169f,-.501f,16,78),K(.4f,.107f,-.15f,.266f,.969f,-.247f,.025f,-16,68),
                K(.48f,-.052f,-.19f,.47f,-.238f,-.383f,.892f,-51,34),K(.6f,-.172f,-.246f,.318f,-.864f,-.173f,.473f,-78,13),
                K(.8f,-.7f,-.512f,-.281f,-.556f,-.728f,.401f,-41,21));
            all["MovesStaffTwo"]=g;
        }
        // Pass 5: the colossal sword, the zweihander and the bone scythe take the greatsword's two-handed hold (their own strikes
        // play from their clips).
        foreach(var n in new[]{"MovesColossal","MovesZweihander","MovesScythe"})all[n]=all["MovesGreatsword"];
        return all;
    }
}

// How far each finger joint opens from its closed pose round each model's own handle (Assets/Resources/GripFingers.txt, measured by
// FingerFit on the player's body): 0 as the pose closes it, 1 the open hand, under 0 closed further. The handle lies slanted across the
// hand, so with one share for all four fingers the index sank into it and the little finger stood off it.
public static class GripFingers
{
    static readonly string[] Digits={"Index","Middle","Ring","Little"};
    static Dictionary<string,float[]> table;
    // Which of the twelve shares a finger bone takes: index, middle, ring and little, each knuckle to tip; -1 for none of them.
    public static int Part(string bone)
    {
        for(int d=0;d<4;d++)if(bone.Contains(Digits[d]))return d*3+Mathf.Clamp(bone[^1]-'1',0,2);
        return -1;
    }
    // two: held in both hands, which puts the right one at another place on the handle.
    public static float[] Of(ItemDefinition w,bool left,bool two=false)
    {
        if(!w || !w.equippedModel)return null;
        if(table==null)
        {
            table=new();
            var text=Resources.Load<TextAsset>("GripFingers");
            if(text)foreach(var line in text.text.Split('\n'))
            {
                var p=line.Trim().Split(' ');if(p.Length!=14)continue;
                var v=new float[12];for(int i=0;i<12;i++)v[i]=float.Parse(p[i+2],System.Globalization.CultureInfo.InvariantCulture);
                table[p[0]+" "+p[1]]=v;
            }
        }
        if(two && !left && table.TryGetValue(w.equippedModel.name+" R2",out var b))return b;
        return table.TryGetValue(w.equippedModel.name+(left?" L":" R"),out var s)?s:null;
    }
}

// How each model sits in the hand, by its own measures (the 49 remade weapons, conduits and shields of 2026-12-21). An item's
// gripOffset, gripEuler and gripRoll say where a fist closes and which way a haft runs in it, the same for nearly every weapon; this
// says what the model itself needs on top of that: which point of it is held, a turn of its own, and how thick it is there. A model
// that is not listed sits exactly as its item says.
public static class GripSeat
{
    public readonly struct Seat
    {
        // The point of the model the fist closes round, in the model's own space.
        public readonly Vector3 core;
        // Laid on after the item's own grip: an axe's edge to the front, a shield's face away from its bearer, a book square on the palm.
        public readonly Quaternion turn;
        // Half the haft's thickness in the right and in the left fist, metres; 0 for what is not gripped round.
        public readonly float right,left;
        // The furthest the left hand may sit from the right one before it is off the end of the haft; 0 leaves the moveset's own span.
        public readonly float apart;
        // Blows are read along the held line instead of the model's own (the sabre's blade stands 75 mm beside its model's line).
        public readonly bool line;
        // The handle on its back stands upright (the tower shield's iron grip): the fist takes it thumb up, not palm up.
        public readonly bool upright;
        public Seat(float x,float y,float z,float ex,float ey,float ez,float right,float left,float apart,bool line=false,bool upright=false)
        {core=new(x,y,z);turn=Quaternion.Euler(ex,ey,ez);this.right=right;this.left=left;this.apart=apart;this.line=line;this.upright=upright;}
    }
    static readonly Seat None=new(0,0,0,0,0,0,0,0,0);
    public static Seat Of(ItemDefinition w)=>w && w.equippedModel && seats.TryGetValue(w.equippedModel.name,out var s)?s:None;
    // By half-thickness: how far a haft lies out of the palm (x, toward the back of the fingers' curl; y, toward the fingertips), and
    // how far the fingers and the thumb open round it. Fitted against this body's own hand: the skin rests on the haft.
    static readonly float[] Thick={.010f,.014f,.018f,.022f,.026f,.030f,.034f,.038f,.044f,.050f},
        Out={-.001f,-.005f,-.009f,-.013f,-.017f,-.021f,-.025f,-.028f,-.033f,-.037f},Along={.016f,.018f,.019f,.019f,.020f,.020f,.020f,.020f,.020f,.022f},
        Finger={.16f,.22f,.32f,.40f,.48f,.55f,.61f,.65f,.71f,.79f},Thumb={.50f,.50f,.52f,.74f,.86f,.95f,1,1,1,1};
    static float At(float r,float[] v)
    {
        if(r<=Thick[0])return v[0];
        for(int i=1;i<Thick.Length;i++)if(r<=Thick[i])return Mathf.Lerp(v[i-1],v[i],(r-Thick[i-1])/(Thick[i]-Thick[i-1]));
        return v[^1];
    }
    // What a haft of this thickness is moved by in the hand, and the shares (fingers, thumb) the hand opens.
    public static Vector3 Push(float r,bool left)=>r<=0?Vector3.zero:new Vector3(At(r,Out)*(left?-1:1),At(r,Along),0);
    public static Vector2 Opening(float r)=>r<=0?Vector2.zero:new Vector2(At(r,Finger),At(r,Thumb));
    // Where in the hand the held point lies.
    public static Vector3 Point(ItemDefinition w,bool left)
    {
        var g=w.gripOffset;if(left)g.x=-g.x;
        return g+Push(Of(w).right,left);
    }
    // Puts a model in its socket: hold is the turn the item's grip gives it in that hand.
    public static void Sit(Transform m,ItemDefinition w,bool left,Quaternion hold)
    {
        var s=Of(w);var turn=hold*s.turn;
        m.localRotation=turn;m.localPosition=Point(w,left)-turn*s.core;
    }
    // The items' own angles lay a haft slanted across this hand: at the index inside the fingers, at the little finger out of its reach.
    // Laid nearer the knuckle row, all four close on it about alike (FingerFit -line). In the hand: rolled about its length, then leaned
    // across the palm.
    public static float Roll=10,Slant=-12;
    public static Quaternion Lean(bool left)=>Quaternion.AngleAxis(left?-Roll:Roll,Vector3.up)*Quaternion.AngleAxis(Slant,Vector3.right);
    static Quaternion Row(ItemDefinition w,bool left)=>Of(w).right<=0?Quaternion.identity:Lean(left);
    public static Quaternion Right(ItemDefinition w)=>Row(w,false)*Quaternion.Euler(w.gripEuler)*Quaternion.AngleAxis(w.gripRoll,Vector3.up);
    // Mirrored across the body, for what the off hand holds.
    public static Quaternion Left(ItemDefinition w)=>Row(w,true)*Quaternion.Euler(w.gripEuler.x,-w.gripEuler.y,-w.gripEuler.z)*Quaternion.Euler(0,w.gripRoll,0);
    // The second blade of a pair, which is the first one's twin.
    public static Quaternion Twin(ItemDefinition w)=>Row(w,true)*Quaternion.Euler(w.gripEuler)*Quaternion.AngleAxis(-w.gripRoll,Vector3.up);
    // The held point at a place and the item's own turn, both in the world.
    public static void Set(Transform m,ItemDefinition w,Vector3 at,Quaternion hold)
    {
        var s=Of(w);var turn=hold*s.turn;m.SetPositionAndRotation(at-turn*s.core,turn);
    }
    // A point along the line a blow is read on, in the model's own space.
    public static Vector3 Edge(ItemDefinition w,float along)
    {
        var s=Of(w);return s.line?new Vector3(s.core.x,along,s.core.z):Vector3.up*along;
    }
    // Model: held point; own turn; half-thickness in the right and the left fist; most between the hands.
    static readonly Dictionary<string,Seat> seats=new()
    {
        ["ApprenticeStaffModel"]=new(0,0,0, 0,0,0, .0245f,.0245f, 0),
        ["IronBattleaxeModel"]=new(.001f,0,.001f, 0,0,0, .0335f,.0365f, 0),
        ["IronBroadswordModel"]=new(0,0,0, 0,0,0, .0245f,.0245f, 0),
        ["IronDaggerModel"]=new(0,-.007f,0, 0,0,0, .0155f,.0155f, 0),
        ["IronDirkModel"]=new(0,0,0, 0,0,0, .0155f,.0155f, 0),
        // The world's own tools and trophies.
        ["PickBasicModel"]=new(0,0,0, 0,0,0, .0225f,.0225f, 0),
        ["PickReinforcedModel"]=new(0,0,0, 0,0,0, .0225f,.0225f, 0),
        ["PickAdvancedModel"]=new(0,0,0, 0,0,0, .0255f,.0255f, 0),
        ["ShepherdsTridentModel"]=new(0,0,0, 0,0,0, .0215f,.0195f, 0),
        ["IronGlaiveModel"]=new(.01f,0,0, 0,0,0, .02f,.021f, 0),
        ["IronGreataxeModel"]=new(0,0,-.003f, 0,0,0, .0355f,.041f, .16f),
        ["IronGreatswordModel"]=new(0,0,0, 0,0,0, .026f,.024f, .12f),
        ["IronHalberdModel"]=new(0,0,.001f, 0,142,0, .0245f,.0245f, 0),
        ["IronKatanaModel"]=new(0,0,-.001f, 0,-15,0, .0195f,.0195f, 0),
        ["IronLongswordModel"]=new(0,0,.001f, 0,0,0, .029f,.031f, 0),
        ["IronMaceModel"]=new(0,0,0, 0,0,0, .02f,.02f, 0),
        ["IronRapierModel"]=new(.013f,0,0, 0,0,0, .014f,.014f, 0),
        ["IronSabreModel"]=new(-.075f,0,.001f, 0,0,0, .016f,.016f, 0,true),
        ["IronScimitarModel"]=new(.001f,0,.001f, 0,25,0, .0245f,.0245f, 0),
        ["IronShortswordModel"]=new(0,0,.001f, 0,0,0, .018f,.018f, 0),
        ["IronSpearModel"]=new(.004f,0,.002f, 0,0,0, .036f,.0255f, 0),
        ["IronSwordModel"]=new(0,0,0, 0,0,0, .016f,.02f, 0),
        ["IronWarhammerModel"]=new(0,0,0, 0,0,0, .019f,.019f, .1f),
        ["PilgrimsScepterModel"]=new(0,0,0, 0,0,0, .016f,.016f, 0),
        ["BastardSwordModel"]=new(0,0,-.001f, 0,0,0, .035f,.036f, 0),
        ["BattleaxeModel"]=new(0,0,0, 0,0,0, .025f,.032f, 0),
        ["BoneScytheModel"]=new(.001f,0,.001f, 0,38,0, .0195f,.022f, .105f),
        ["ColossalBladeModel"]=new(.001f,0,0, 0,0,0, .0455f,.049f, .14f),
        ["ArchmageStaffModel"]=new(0,0,0, 0,0,0, .023f,.023f, 0),
        ["ChimeModel"]=new(0,0,-.001f, 0,0,0, .017f,.017f, 0),
        ["EmberbrandModel"]=new(0,0,0, 0,0,0, .018f,.022f, 0),
        ["GreatstaffModel"]=new(0,0,0, 0,0,0, .0325f,.0325f, 0),
        ["OrbModel"]=new(-.002f,0,0, 0,0,0, .02f,.02f, 0),
        ["OakheartStaffModel"]=new(0,0,0, 0,0,0, .031f,.031f, 0),
        ["StormSpearModel"]=new(0,0,0, 0,0,0, .02f,.02f, 0),
        ["TalismanModel"]=new(-.024f,.054f,0, 0,0,0, .017f,.017f, 0),
        ["WandModel"]=new(0,0,0, 0,0,0, .017f,.017f, 0),
        ["DaggerModel"]=new(0,-.005f,0, 0,0,0, .0205f,.0205f, 0),
        ["GreatswordModel"]=new(0,0,0, 0,0,0, .036f,.039f, .11f),
        ["MaceModel"]=new(0,0,0, 0,0,0, .021f,.021f, 0),
        ["SpearModel"]=new(.001f,0,.001f, 0,0,0, .025f,.025f, 0),
        ["StaffModel"]=new(.001f,0,0, 0,0,0, .028f,.028f, 0),
        ["SymbolModel"]=new(0,0,0, 0,0,0, .0225f,.0225f, 0),
        ["WarhammerModel"]=new(-.001f,0,-.001f, 0,0,0, .040f,.043f, .08f),
        ["LongbowModel"]=new(0,0,0, 0,0,0, .022f,.022f, 0),
        ["WoodenBowModel"]=new(0,0,0, 0,0,0, .022f,.022f, 0),
        ["HeavyCrossbowModel"]=new(0,0,0, 0,0,0, .023f,.024f, 0),
        ["Wayfarer"]=new(0,0,0, 0,0,0, .027f,.038f, 0),
        ["ZweihanderModel"]=new(-.001f,0,.001f, 0,0,0, .036f,.043f, .11f),
        ["RelicModel"]=new(-.0559f,.0277f,.0011f, -1.7f,17.9f,32, .024f,.024f, 0),
        // Every shield has an upright bar on its back (2026-12-22): its middle, and half its thickness.
        ["GreatshieldModel"]=new(0,0,.016f, 0,0,0, 0,.0175f, 0,upright:true),
        ["GrimoireModel"]=new(-.0126f,.0151f,.0569f, 34.9f,35.1f,25.3f, 0,0, 0),
        ["WoodenShieldModel"]=new(.0015f,.010f,-.013f, 0,0,0, 0,.0155f, 0,upright:true),
        ["TowerShieldModel"]=new(0,0,-.001f, 0,0,0, 0,.0175f, 0,upright:true),
        ["MirroredBucklerModel"]=new(-.001f,0,.017f, 0,0,0, 0,.0175f, 0,upright:true),
        ["WardModel"]=new(0,0,.016f, 0,0,0, 0,.0175f, 0,upright:true),
    };
}
