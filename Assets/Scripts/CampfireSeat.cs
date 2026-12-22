using System.Collections.Generic;
using UnityEngine;

// Three stops, prompt 5: a player sitting at the campfire with the journal on the lap and the quill in hand.
// The body is set each frame after its own animation: the pelvis on the log, feet on the ground, the hands on the book.
// The player's own eye keeps its direction and comes down with the body. What it sees of the arms and the book is the
// same pose, book, hands and all, brought up into the lower part of the view, so it is made only once.
[DefaultExecutionOrder(10600)]
public sealed partial class CampfireSeat : MonoBehaviour
{
    // The seat's own space: z ahead (to the fire), y up from the ground, metres.
    public static float SeatTop=.465f;
    static readonly Vector3 Lap=new(0,.735f,.275f);
    public static float Lean=4;
    const float Page=.033f;
    public static Vector3 Shaft=new(.62f,.75f,.12f);

    public Transform Seat {get;private set;}
    public float Weight => sit;
    PlayerAttack me;CombatController combat;CharacterController body;StarterAssets.FirstPersonController motor;
    Animator rig;Transform visual;
    Transform hips,spine,chest,neck,head;
    Limb[] arms,legs;
    Transform book,left,right,page,quill,pot;
    Vector3 stood;float eyeY,eyeSeated;
    readonly List<Renderer> away=new();
    readonly Dictionary<Transform,Quaternion>[] shapes=new Dictionary<Transform,Quaternion>[2];
    sealed class Limb
    {
        public float sign;
        public Transform a,b,c,root,index,middle,little;
        public float sole;
    }

    public static CampfireSeat For(PlayerAttack p)=>p.TryGetComponent<CampfireSeat>(out var s)?s:p.gameObject.AddComponent<CampfireSeat>();
    bool Bind()
    {
        if(visual)return true;
        me=GetComponent<PlayerAttack>();combat=GetComponent<CombatController>();body=GetComponent<CharacterController>();
        motor=GetComponent<StarterAssets.FirstPersonController>();
        visual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        rig=visual?visual.GetComponentInChildren<Animator>():null;
        if(!rig || !rig.isHuman){visual=null;return false;}
        Transform B(HumanBodyBones b)=>rig.GetBoneTransform(b);
        hips=B(HumanBodyBones.Hips);spine=B(HumanBodyBones.Spine);chest=B(HumanBodyBones.Chest);neck=B(HumanBodyBones.Neck);head=B(HumanBodyBones.Head);
        arms=new[]{
            new Limb{sign=-1,root=B(HumanBodyBones.LeftShoulder),a=B(HumanBodyBones.LeftUpperArm),b=B(HumanBodyBones.LeftLowerArm),c=B(HumanBodyBones.LeftHand),index=B(HumanBodyBones.LeftIndexProximal),middle=B(HumanBodyBones.LeftMiddleProximal),little=B(HumanBodyBones.LeftLittleProximal)},
            new Limb{sign=1,root=B(HumanBodyBones.RightShoulder),a=B(HumanBodyBones.RightUpperArm),b=B(HumanBodyBones.RightLowerArm),c=B(HumanBodyBones.RightHand),index=B(HumanBodyBones.RightIndexProximal),middle=B(HumanBodyBones.RightMiddleProximal),little=B(HumanBodyBones.RightLittleProximal)}};
        legs=new[]{
            new Limb{sign=-1,a=B(HumanBodyBones.LeftUpperLeg),b=B(HumanBodyBones.LeftLowerLeg),c=B(HumanBodyBones.LeftFoot)},
            new Limb{sign=1,a=B(HumanBodyBones.RightUpperLeg),b=B(HumanBodyBones.RightLowerLeg),c=B(HumanBodyBones.RightFoot)}};
        Fingers();
        return true;
    }

    // Finger shapes made on a copy of the rig through the avatar's own muscles, so no joint is asked past its limit.
    void Fingers()
    {
        var copy=Instantiate(rig.gameObject,new Vector3(0,-50,0),Quaternion.identity);
        foreach(var m in copy.GetComponentsInChildren<MonoBehaviour>())m.enabled=false;
        foreach(var r in copy.GetComponentsInChildren<Renderer>())r.enabled=false;
        var a=copy.GetComponent<Animator>();a.enabled=false;
        var hand=new HumanPoseHandler(a.avatar,a.transform);var pose=new HumanPose();hand.GetHumanPose(ref pose);
        void Set(string side,string finger,float one,float two,float three,float spread)
        {
            for(int i=0;i<HumanTrait.MuscleCount;i++)
            {
                var n=HumanTrait.MuscleName[i];
                if(!n.StartsWith(side+" "+finger+" "))continue;
                pose.muscles[i]=n.EndsWith("Spread")?spread:n.Contains(" 1 ")?one:n.Contains(" 2 ")?two:three;
            }
        }
        // Left: open, resting on the page. Right: thumb, index and middle meet on the shaft, the others folded under.
        Set("Left","Thumb",.35f,.45f,.5f,.2f);
        foreach(var f in new[]{"Index","Middle","Ring","Little"})Set("Left",f,.52f,.68f,.68f,0);
        Set("Right","Thumb",Grip[0],Grip[1],Grip[2],Grip[3]);
        Set("Right","Index",Grip[4],Grip[5],Grip[6],0);Set("Right","Middle",Grip[7],Grip[8],Grip[9],0);
        Set("Right","Ring",-.5f,-.75f,-.6f,0);Set("Right","Little",-.6f,-.8f,-.6f,0);
        hand.SetHumanPose(ref pose);
        for(int s=0;s<2;s++)
        {
            shapes[s]=new();
            var from=a.GetBoneTransform(s==0?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            foreach(var t in from.GetComponentsInChildren<Transform>())
            {
                if(t==from)continue;
                foreach(var mine in arms[s].c.GetComponentsInChildren<Transform>())if(mine.name==t.name){shapes[s][mine]=t.localRotation;break;}
            }
        }
        hand.Dispose();
        copy.SetActive(false);Destroy(copy);
    }

    // The pose itself, without any rule (Take is the way in).
    public bool Sit(Transform seat)
    {
        if(rising)Up();
        if(Seat || !seat || !Bind() || !CoreSet.Has("JournalRight"))return false;
        Seat=seat;seated=true;stood=placed=from=transform.position;turned=transform.rotation;
        if(motor){eyeY=motor.CinemachineCameraTarget.transform.localPosition.y;drove=motor.enabled;motor.enabled=false;}
        // The log is solid and the sitter is in its place.
        log=seat.GetComponentsInChildren<Collider>();foreach(var c in log)Physics.IgnoreCollision(body,c,true);
        if(!life && TryGetComponent(out life))life.DamageTaken+=Hurt;
        if(Own(me) && me.playerCamera)SeatView.Ensure(this,me.playerCamera);
        eyeSeated=eyeY-.42f;
        book=new GameObject("Journal").transform;
        right=CoreSet.Place("JournalRight",book);left=Hinge("JournalLeft",Vector3.zero);page=Hinge("JournalPage",Leaf);
        quill=new GameObject("Quill").transform;CoreSet.Place("Quill",quill);
        pot=CoreSet.Place("InkPot",seat,new Vector3(-.3f,SeatTop,-.02f));
        Begin();
        return true;
    }
    // Up at once, nothing left in the hands.
    public void Up()
    {
        if(!seated)return;
        bool sat=Index>=0;
        var up=carried?transform.position:rising?to:Clear();
        seated=carried=rising=false;Index=-1;Seat=null;sit=arm=0;
        foreach(var o in new[]{book,quill,pot})if(o){o.gameObject.SetActive(false);Destroy(o.gameObject);}
        foreach(var r in away)if(r)r.enabled=true;
        away.Clear();
        if(body)
        {
            bool on=body.enabled;body.enabled=false;transform.position=up;body.enabled=on;
            if(log!=null)foreach(var c in log)if(c)Physics.IgnoreCollision(body,c,false);
        }
        log=null;
        if(motor){var t=motor.CinemachineCameraTarget.transform;var at=t.localPosition;at.y=eyeY;t.localPosition=at;motor.enabled=drove;}
        if(sat)Moved?.Invoke(this,false);
    }
    bool seated,drove,carried;Vector3 placed;Collider[] log;
    void OnDisable(){all.Remove(this);Broken();}
    void OnDestroy(){if(life)life.DamageTaken-=Hurt;}

    // ---- the rules of sitting ----------------------------------------------------------------------------------------
    // A seat belongs to one player at a time and the host says whose it is. Only three things are ever sent: which seat a
    // player sits on, that they wrote, and that they stood up; every machine shows it for itself.
    public int Index {get;private set;}=-1;      // the seat sat on, -1 when standing
    public int Wrote {get;private set;}          // choices written down since the game began
    public static event System.Action<CampfireSeat,bool> Moved;
    static int wanted=-1;static float wantedAt;  // a guest's own request, waiting for the host
    bool visiting;                               // held by the first visit, not by a menu
    static bool Own(PlayerAttack p)=>p && p==DungeonParty.Local<PlayerAttack>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        HubMenu.Began-=Began;HubMenu.Began+=Began;
        HubMenu.Ended-=Ended;HubMenu.Ended+=Ended;
        HubMenu.Chose-=Written;HubMenu.Chose+=Written;
        HubMenu.Turned-=Leafed;HubMenu.Turned+=Leafed;
    }
    static void Began(HubMenu m,HubStop at){if(at && at.kind==StopKind.Fire && m.TryGetComponent<PlayerAttack>(out var p) && Own(p))Ask(p);}
    static void Ended(HubMenu m,HubStop at)
    {
        if(!m || !m.TryGetComponent<PlayerAttack>(out var p) || !Own(p))return;
        Rise(p);
        // Nothing to get up from in one's own time.
        if((!at || !at.isActiveAndEnabled) && p.TryGetComponent<CampfireSeat>(out var s))s.Up();
    }
    static void Written(HubMenu m,HubOption o)
    {
        if(!m || !m.TryGetComponent<CampfireSeat>(out var s) || s.Index<0)return;
        s.Wrote++;
        if(DungeonParty.Guest)DungeonParty.Order("wrote");
    }
    public static CampfireSeat On(int seat)
    {
        foreach(var s in all)if(s && s.Index==seat)return s;
        return null;
    }
    static readonly List<CampfireSeat> all=new();
    void OnEnable()=>all.Add(this);
    // The nearest seat nobody has, or -1.
    public static int Free(Vector3 from)
    {
        var hub=CampHub.Current;int best=-1;float near=float.PositiveInfinity;
        if(!hub)return -1;
        for(int i=0;i<hub.Seats.Count;i++)
        {
            if(!hub.Seats[i] || On(i))continue;
            float d=(hub.Seats[i].position-from).sqrMagnitude;
            if(d<near){near=d;best=i;}
        }
        return best;
    }
    // The player asks for the nearest free seat. A guest sits when the host has said yes; until then, and when every seat
    // is taken, their menu simply stands open.
    public static bool Ask(PlayerAttack p)
    {
        if(!p || !CampHub.Current)return false;
        var s=For(p);
        if(s.Index>=0)return true;
        int seat=Free(p.transform.position);
        if(seat<0)return false;
        if(DungeonParty.Guest){wanted=seat;wantedAt=Time.unscaledTime;return DungeonParty.Order("seat",seat+1);}
        return s.Take(seat);
    }
    public static void Rise(PlayerAttack p)
    {
        if(!p)return;
        bool asked=wanted>=0;wanted=-1;
        if(!p.TryGetComponent<CampfireSeat>(out var s))return;
        if(s.visiting && FirstSteps.SettingUp)return;
        s.visiting=false;
        if(s.rising)return;
        if((asked || s.Index>=0) && DungeonParty.Guest)DungeonParty.Order("seat",0);
        s.Stand();
    }
    // The first visit is taken seated, before any menu is open.
    public static void Visit(PlayerAttack p){if(Ask(p)){var s=For(p);s.visiting=true;s.Settle();}}
    public static void EndVisit(PlayerAttack p){if(p && p.TryGetComponent<CampfireSeat>(out var s) && s.visiting){s.visiting=false;Rise(p);}}
    // Host: an order from a guest's machine. Anything it may not have is refused by leaving things as they are.
    public static void Ordered(PlayerAttack pawn,int seat)
    {
        var s=For(pawn);
        if(seat<=0){s.Stand();return;}
        var hub=CampHub.Current;
        if(!hub || seat>hub.Seats.Count || s.Index>=0)return;
        if(Vector3.Distance(pawn.transform.position,hub.Seats[seat-1].position)>HubMenu.Reach+1.5f)return;
        s.Take(seat-1);
    }
    public static void WroteFor(PlayerAttack pawn){if(pawn.TryGetComponent<CampfireSeat>(out var s) && s.Index>=0)s.Wrote++;}
    // Guest: what the host says about anybody's seat (0: standing).
    public static void Told(PlayerAttack p,int seat,int wrote)
    {
        if(!p)return;
        p.TryGetComponent<CampfireSeat>(out var s);
        if(Own(p))
        {
            if(wanted>=0 && seat==wanted+1){wanted=-1;For(p).Take(seat-1);}
            else if(wanted>=0 && Time.unscaledTime-wantedAt>2)wanted=-1;
            return;
        }
        if(seat==0){if(s)s.Stand();return;}
        if(!s)s=For(p);
        if(s.Index!=seat-1){s.Up();s.Take(seat-1);}
        s.Wrote=wrote;
    }
    bool Take(int seat)
    {
        var hub=CampHub.Current;
        if(!hub || (uint)seat>=(uint)hub.Seats.Count || On(seat))return false;
        if(!Sit(hub.Seats[seat]))return false;
        Index=seat;
        Moved?.Invoke(this,true);
        return true;
    }
    Health life;
    void Hurt(int amount){if(amount>0)Broken();}
    // Hurt, dead, carried off or the fire gone: up at once.
    void Broken()
    {
        visiting=false;
        if(Own(me)){wanted=-1;if(DungeonParty.Guest && Index>=0)DungeonParty.Order("seat",0);}
        Up();
    }
    // Where to stand up: beside the log, on the side the player came from, where there is room for a body.
    Vector3 Clear()
    {
        if(!Seat || !body)return stood;
        var best=stood;float near=float.PositiveInfinity;
        foreach(var way in new[]{Vector3.right,Vector3.left,Vector3.forward})
        {
            var to=Seat.position+Seat.rotation*way*(way.z!=0?.8f:1f);to.y=stood.y;
            float r=body.radius;var c=to+body.center;var half=Vector3.up*(body.height*.5f-r);
            bool blocked=false;
            foreach(var hit in Physics.OverlapCapsule(c-half+Vector3.up*.08f,c+half,r*.96f,~0,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(transform)){blocked=true;break;}
            float d=(to-stood).sqrMagnitude;
            if(!blocked && d<near){near=d;best=to;}
        }
        // Someone who sat down from right beside the seat gets up where they stood.
        return (stood-Seat.position).sqrMagnitude<1.7f*1.7f?stood:best;
    }
    static void Turn(Transform joint,Vector3 from,Vector3 to)=>joint.rotation=Quaternion.FromToRotation(from,to)*joint.rotation;
    static void Reach(Limb l,Vector3 target,Vector3 pole)
    {
        var o=l.a.position;float p=Vector3.Distance(o,l.b.position),q=Vector3.Distance(l.b.position,l.c.position);
        var axis=(target-o).normalized;float d=Mathf.Clamp(Vector3.Distance(target,o),Mathf.Abs(p-q)+.001f,(p+q)*.998f);
        float along=(p*p-q*q+d*d)/(2*d);
        var k=o+axis*along+Vector3.ProjectOnPlane(pole,axis).normalized*Mathf.Sqrt(Mathf.Max(0,p*p-along*along));
        Turn(l.a,l.b.position-o,k-o);
        Turn(l.b,l.c.position-l.b.position,o+axis*d-l.b.position);
    }
    // Fingers along `ahead`, the back of the hand along `up`.
    static void Lay(Limb l,Vector3 ahead,Vector3 up)
    {
        var f=l.middle.position-l.c.position;var n=Vector3.Cross(f,l.index.position-l.little.position)*l.sign;
        l.c.rotation=Quaternion.LookRotation(ahead,up)*Quaternion.Inverse(Quaternion.LookRotation(f,-n))*l.c.rotation;
    }
    void LateUpdate()
    {
        if(!seated)return;
        if(!Seat || life && life.IsDead){Broken();return;}
        // Something else has put this player somewhere: they are up, and stay where they were put.
        if((transform.position-placed).sqrMagnitude>.36f){carried=true;Broken();return;}
        if(!Pass())return;
        // The log's front is -z: the sitter looks that way, over the knees to the fire.
        var facing=Facing;var o=Seat.position;
        Move();
        placed=transform.position;
        Remember();
        var ahead=facing*Vector3.forward;var side=facing*Vector3.right;
        // The feet keep the turn they have standing; their height above the sole is measured there.
        float floor=o.y;
        var feet=new[]{legs[0].c.rotation,legs[1].c.rotation};
        var was=new[]{legs[0].c.position,legs[1].c.position};
        float ankle=Mathf.Clamp(Mathf.Min(was[0].y,was[1].y)-floor,.04f,.16f);
        float thigh=Vector3.Distance(legs[0].a.position,legs[0].b.position),shin=Vector3.Distance(legs[0].b.position,legs[0].c.position);
        // Pelvis on the cushion, a little back; the trunk leans over the book.
        float seatY=floor+SeatTop+.1f;
        hips.position=Vector3.Lerp(hips.position,new Vector3(o.x,0,o.z)+ahead*-.04f+Vector3.up*seatY,sit);
        // On the way the trunk bows over the knees, as anyone's does who sits down or gets up.
        float bow=Mathf.Sin(sit*Mathf.PI)*14;
        hips.rotation=Quaternion.AngleAxis(-6*sit+bow*.5f,side)*hips.rotation;
        spine.rotation=Quaternion.AngleAxis(15*sit+bow,side)*spine.rotation;
        // The writing shoulder comes a little forward.
        if(chest)chest.rotation=Quaternion.AngleAxis(-7*arm,Vector3.up)*Quaternion.AngleAxis(14*sit,side)*chest.rotation;
        if(neck)neck.rotation=Quaternion.AngleAxis(8*sit-bow*.5f,side)*neck.rotation;
        head.rotation=Quaternion.AngleAxis(7*arm,Vector3.up)*Quaternion.AngleAxis(4*sit-bow*.5f+nod,side)*head.rotation;
        for(int i=0;i<2;i++)
        {
            var l=legs[i];var hip=l.a.position;
            // Heels under the knees and a little ahead of them.
            var foot=new Vector3(o.x,floor+ankle,o.z)+side*(l.sign*.13f)+ahead*(Vector3.Dot(hip-o,ahead)+thigh*.93f+.04f);
            // One foot after the other finds its place, lifted a little on the way.
            float step=Mathf.SmoothStep(0,1,Mathf.Clamp01(sit*1.35f-(i==0?0:.35f)));
            foot=Vector3.Lerp(was[i],foot,step)+Vector3.up*Mathf.Sin(step*Mathf.PI)*.05f;
            Reach(l,foot,ahead*.6f+Vector3.up);
            Ease(l,Mathf.Clamp01(sit*4));
            l.c.rotation=feet[i];
        }
        // The book lies on the thighs.
        var lie=facing*Quaternion.Euler(-Lean,0,0);
        var mid=(legs[0].a.position+legs[1].a.position+legs[0].b.position+legs[1].b.position)*.25f;
        var lap=o+ahead*Lap.z;lap.y=mid.y+LapRise;
        Desk(lap,lie,o,facing);
        foreach(var l in arms)
        {
            var up=lie*Vector3.up;Vector3 grip,ahd,back,pole=side*(l.sign*.8f)-Vector3.up*.7f-ahead*.35f;
            if(l.sign<0)
            {
                // Palm on the outer edge of the left page, fingers up the page.
                grip=LeftHand(lap,lie);
                ahd=lie*LeftAhead;back=lie*LeftBack;
            }
            else
            {
                // The side of the hand on the page; thumb and two fingers on the shaft a thumb's length above the nib.
                grip=RightHand(lap,lie);
                ahd=lie*RightAhead;back=lie*RightBack;
            }
            Reach(l,grip,pole);
            Lay(l,ahd.normalized,back.normalized);
            // Where the pinch of the closed fingers lies from the wrist, in the page's own directions: the hand is led by the nib.
            var shape=shapes[l.sign<0?0:1];
            foreach(var (t,q) in shape)if(t){own[t]=t.localRotation;t.localRotation=q;}
            if(l.sign>0)rel=Quaternion.Inverse(lie)*(Pinch(l)-l.c.position);
            Ease(l,arm);
            if(arm<1)foreach(var (t,q) in shape)if(t)t.localRotation=Quaternion.Slerp(own[t],q,arm);
        }
        // The quill is where the fingers are: its shaft through the pinch, leaning back over the web of the thumb, its nib
        // on the page under them. The feather turns its broad side to the reader.
        var shaft=lie*Shaft.normalized;
        quill.SetPositionAndRotation(Pinch(arms[1])-shaft*Hold,Quaternion.LookRotation(-Vector3.ProjectOnPlane(lie*Vector3.up-ahead,shaft).normalized,shaft));
        Miss=pen>=1 && arm>=1?Vector3.Distance(quill.position,aim):0;
        Hide();
        Eye();
    }
    public static float LapRise=.072f;
    public static Vector3 LeftWrist=new(-.17f,.05f,-.115f),LeftAhead=new(.42f,-.02f,1),LeftBack=new(-.25f,1,0);
    public static Vector3 RightWrist=new(.16f,.1f,-.12f),RightAhead=new(-.5f,-.2f,1),RightBack=new(.55f,.85f,-.1f);
    Vector3 Pinch(Limb l)
    {
        Transform T(HumanBodyBones b)=>rig.GetBoneTransform(b);
        return (T(HumanBodyBones.RightThumbDistal).position+T(HumanBodyBones.RightIndexDistal).position)*.5f;
    }
    // Weapons are put by: what the body and the view hold is not drawn while seated.
    void Hide()
    {
        void Off(Transform t){if(t)foreach(var r in t.GetComponentsInChildren<Renderer>())if(r.enabled){r.enabled=false;away.Add(r);}}
        if(!Out){foreach(var r in away)if(r)r.enabled=true;away.Clear();return;}
        if(combat && combat.Contact!=null){Off(combat.Contact.Model);Off(combat.Contact.OffModel);}
    }
    void Eye()
    {
        if(!motor)return;
        var t=motor.CinemachineCameraTarget.transform;var at=t.localPosition;at.y=Mathf.Lerp(eyeY,eyeSeated,Weight);t.localPosition=at;
    }
    // ---- the sitter's own view ---------------------------------------------------------------------------------------
    public static float ViewScale=.62f,ViewLift=46;
    public static Vector3 ViewShift=new(0,-.1f,.265f);
    // Called by SeatView once the view's own arms are placed: the seated arms, book and quill take their place.
    public (Transform upper,Transform lower,Transform hand) ArmOf(int side)=>(arms[side].a,arms[side].b,arms[side].c);
    public Transform[] Shown=>new[]{book,quill};
    public bool MapToView(Transform camera,out Vector3 eye,out Quaternion turn)
    {
        eye=default;turn=Quaternion.identity;
        if(!Seat || !camera)return false;
        eye=SeatRoot+Vector3.up*eyeSeated;
        // From the world to the view: about the eye, the pose raised, made smaller and set out before the lens.
        turn=Quaternion.Euler(-ViewLift,0,0)*Quaternion.Inverse(Facing);
        return true;
    }
}

[DefaultExecutionOrder(11100)]
public sealed class SeatView : MonoBehaviour
{
    CampfireSeat seat;Camera eye;
    SkinnedMeshRenderer arms;Transform[] from;
    public static Vector3 FromBelow=new(.3f,-.8f,-.5f);
    Transform book,quill,srcBook,srcQuill,moved;
    Transform[] mineAll,srcAll;int version;
    Renderer[] mine;
    readonly List<Renderer> off=new();
    public static void Ensure(CampfireSeat s,Camera c)
    {
        var v=s.TryGetComponent<SeatView>(out var had)?had:s.gameObject.AddComponent<SeatView>();
        v.seat=s;v.eye=c;
    }
    WornArmor worn;
    void OnEnable(){UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=Before;UnityEngine.Rendering.RenderPipelineManager.endCameraRendering+=After;TryGetComponent(out worn);}
    void OnDisable(){UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=Before;UnityEngine.Rendering.RenderPipelineManager.endCameraRendering-=After;Clear();}
    // Bowing, the body comes before its own eye: its armour casts its shadow and is not seen.
    void After(UnityEngine.Rendering.ScriptableRenderContext c,Camera cam){if(cam==eye)Armour(false);}
    void Armour(bool hidden)
    {
        if(!worn && !TryGetComponent(out worn))return;
        foreach(var r in worn.Worn.Values)OwnView.Hide(r,hidden);
        if(worn.Skin)OwnView.Hide(worn.Skin,hidden);
    }
    void Before(UnityEngine.Rendering.ScriptableRenderContext c,Camera cam)
    {
        bool own=cam==eye;
        if(own && seat && seat.Busy)Armour(true);
        if(mine!=null)foreach(var r in mine)if(r)r.forceRenderingOff=!own;
        if(srcBook)foreach(var r in srcBook.GetComponentsInChildren<Renderer>())r.forceRenderingOff=own;
        if(srcQuill)foreach(var r in srcQuill.GetComponentsInChildren<Renderer>())r.forceRenderingOff=own;
    }
    void Clear()
    {
        if(book)Destroy(book.gameObject);if(quill)Destroy(quill.gameObject);book=quill=null;mine=null;
        foreach(var r in off)if(r)r.enabled=true;off.Clear();
    }
    void LateUpdate()
    {
        if(!seat || !eye || !seat.Seat){Clear();if(moved){moved.localPosition=Vector3.zero;moved=null;}return;}
        var model=eye.transform.Find("FirstPersonViewModel");
        if(!model)return;
        // The arms go down out of the picture with what they hold, and come up again with the book; the same the other way.
        moved=model;model.localPosition=Vector3.down*(.5f*seat.Drop);
        if(!seat.Out){Clear();return;}
        if(!arms){arms=model.GetComponent<SkinnedMeshRenderer>();from=null;}
        if(!arms || !seat.MapToView(eye.transform,out var at,out var turn))return;
        if(from==null)from=GetComponentInChildren<LiveCharacterAnimation>().transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").GetComponentInChildren<SkinnedMeshRenderer>().bones;
        if(book && version!=seat.Version){Destroy(book.gameObject);Destroy(quill.gameObject);book=null;}
        if(!book)
        {
            version=seat.Version;
            srcBook=seat.Shown[0];srcQuill=seat.Shown[1];
            book=Instantiate(srcBook,model,false);quill=Instantiate(srcQuill,model,false);
            var all=new List<Renderer>(book.GetComponentsInChildren<Renderer>());all.AddRange(quill.GetComponentsInChildren<Renderer>());
            mine=all.ToArray();foreach(var r in mine)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            srcAll=srcBook.GetComponentsInChildren<Transform>(true);mineAll=book.GetComponentsInChildren<Transform>(true);
        }
        // What the view holds in a fight is put by.
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>())
            if(r.enabled && !r.transform.IsChildOf(book) && !r.transform.IsChildOf(quill)){r.enabled=false;off.Add(r);}
        void Put(Transform src,Transform dst)
        {
            dst.localPosition=turn*(src.position-at)*CampfireSeat.ViewScale+CampfireSeat.ViewShift;
            dst.localRotation=turn*src.rotation;dst.localScale=src.lossyScale*CampfireSeat.ViewScale;
        }
        var to=arms.bones;
        for(int i=0;i<from.Length;i++)if(from[i] && to[i])Put(from[i],to[i]);
        // The rest of the body goes well below the frame, or skin shared by arm and chest is drawn out across it.
        for(int i=0;i<from.Length;i++)
            if(from[i] && to[i] && !from[i].IsChildOf(seat.ArmOf(0).upper) && !from[i].IsChildOf(seat.ArmOf(1).upper))to[i].localPosition+=new Vector3(0,-1.2f,-.6f);
        // The hands stay on the book; the forearms come up to them from below the frame, so the arm's cut end is never seen.
        for(int s=0;s<2;s++)
        {
            var (upper,lower,hand)=seat.ArmOf(s);
            Vector3 V(Transform t)=>turn*(t.position-at)*CampfireSeat.ViewScale+CampfireSeat.ViewShift;
            Vector3 u=V(upper),e=V(lower),w=V(hand);
            var way=Vector3.Scale(FromBelow,new Vector3(s==0?-1:1,1,1)).normalized;
            var fore=Quaternion.FromToRotation(e-w,way);
            var elbow=w+way*(e-w).magnitude;
            var rear=Quaternion.FromToRotation(u-e,way);
            for(int i=0;i<from.Length;i++)
            {
                var b=from[i];
                if(!b || !to[i] || !b.IsChildOf(upper) || b.IsChildOf(hand))continue;
                bool f=b.IsChildOf(lower);
                to[i].localPosition=f?w+fore*(to[i].localPosition-w):elbow+rear*(to[i].localPosition-e);
                to[i].localRotation=(f?fore:rear)*to[i].localRotation;
            }
        }
        Put(srcBook,book);Put(srcQuill,quill);
        // Cover, page and ink move in the hand's book as they do in the one on the lap.
        for(int i=1;i<srcAll.Length && i<mineAll.Length;i++)
            if(srcAll[i] && mineAll[i]){mineAll[i].localPosition=srcAll[i].localPosition;mineAll[i].localRotation=srcAll[i].localRotation;mineAll[i].localScale=srcAll[i].localScale;}
        book.gameObject.SetActive(srcBook.gameObject.activeSelf);quill.gameObject.SetActive(srcQuill.gameObject.activeSelf);
    }
}
