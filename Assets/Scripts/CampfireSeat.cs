using System.Collections.Generic;
using UnityEngine;

// Three stops, prompt 5: a player sitting at the campfire with the journal on the lap and the quill in hand.
// The body is set each frame after its own animation: the pelvis on the log, feet on the ground, the hands on the book.
// The player's own eye keeps its direction and comes down with the body. What it sees of the arms and the book is the
// same pose, book, hands and all, brought up into the lower part of the view, so it is made only once.
[DefaultExecutionOrder(10600)]
public sealed class CampfireSeat : MonoBehaviour
{
    // The seat's own space: z ahead (to the fire), y up from the ground, metres.
    public static float SeatTop=.465f;
    // 
    static readonly Vector3 Lap=new(0,.735f,.33f);
    public static float Lean=4;
    const float Page=.033f;
    public static Vector3 Shaft=new(.62f,.75f,.12f);

    public Transform Seat {get;private set;}
    public float Weight {get;private set;}
    PlayerAttack me;CombatController combat;CharacterController body;StarterAssets.FirstPersonController motor;
    Animator rig;Transform visual;
    Transform hips,spine,chest,neck,head;
    Limb[] arms,legs;
    Transform book,left,right,page,quill,pot;
    Vector3 stood;Quaternion faced;float eyeY,eyeSeated;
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
        Set("Right","Thumb",-.1f,.1f,.0f,-.35f);
        Set("Right","Index",.05f,-.1f,.1f,0);Set("Right","Middle",-.1f,-.25f,-.1f,0);
        Set("Right","Ring",-.5f,-.75f,-.6f,0);Set("Right","Little",-.1f,-.55f,-.6f,0);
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

    public bool Sit(Transform seat)
    {
        if(Seat || !seat || !Bind() || !CoreSet.Has("JournalRight"))return false;
        Seat=seat;stood=transform.position;faced=transform.rotation;
        if(motor){eyeY=motor.CinemachineCameraTarget.transform.localPosition.y;motor.enabled=false;}
        body.enabled=false;body.enabled=true;
        eyeSeated=eyeY-.42f;
        book=new GameObject("Journal").transform;
        right=CoreSet.Place("JournalRight",book);left=CoreSet.Place("JournalLeft",book);page=CoreSet.Place("JournalPage",book,new Vector3(0,.0315f,0));
        quill=new GameObject("Quill").transform;CoreSet.Place("Quill",quill);
        pot=CoreSet.Place("InkPot",seat,new Vector3(-.3f,SeatTop,-.02f));
        Weight=1;
        return true;
    }
    public void Stand()
    {
        if(!Seat)return;
        Seat=null;Weight=0;
        foreach(var o in new[]{book,quill,pot})if(o)Destroy(o.gameObject);
        if(view)Destroy(view.gameObject);view=null;
        foreach(var r in away)if(r)r.enabled=true;
        away.Clear();
        body.enabled=false;transform.SetPositionAndRotation(stood,faced);body.enabled=true;
        if(motor){var t=motor.CinemachineCameraTarget.transform;var at=t.localPosition;at.y=eyeY;t.localPosition=at;motor.enabled=true;}
    }
    void OnDisable()=>Stand();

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
        if(!Seat)return;
        // The log's front is -z: the sitter looks that way, over the knees to the fire.
        var facing=Seat.rotation*Quaternion.Euler(0,180,0);var o=Seat.position;
        Vector3 At(Vector3 p)=>o+facing*p;
        float lift=transform.position.y-stood.y;
        transform.SetPositionAndRotation(new Vector3(o.x,stood.y,o.z)+facing*new Vector3(0,0,.02f),facing);
        var ahead=facing*Vector3.forward;var side=facing*Vector3.right;
        // The feet keep the turn they have standing; their height above the sole is measured there.
        float floor=o.y;
        var feet=new[]{legs[0].c.rotation,legs[1].c.rotation};
        float ankle=Mathf.Clamp(Mathf.Min(legs[0].c.position.y,legs[1].c.position.y)-floor,.04f,.16f);
        float thigh=Vector3.Distance(legs[0].a.position,legs[0].b.position),shin=Vector3.Distance(legs[0].b.position,legs[0].c.position);
        // Pelvis on the cushion, a little back; the trunk leans over the book.
        float seatY=floor+SeatTop+.1f;
        hips.position=new Vector3(o.x,0,o.z)+ahead*-.04f+Vector3.up*seatY;
        hips.rotation=Quaternion.AngleAxis(-6,side)*hips.rotation;
        spine.rotation=Quaternion.AngleAxis(9,side)*spine.rotation;
        if(chest)chest.rotation=Quaternion.AngleAxis(8,side)*chest.rotation;
        if(neck)neck.rotation=Quaternion.AngleAxis(8,side)*neck.rotation;
        head.rotation=Quaternion.AngleAxis(12,side)*head.rotation;
        for(int i=0;i<2;i++)
        {
            var l=legs[i];var hip=l.a.position;
            // Heels under the knees and a little ahead of them.
            var foot=new Vector3(o.x,floor+ankle,o.z)+side*(l.sign*.13f)+ahead*(Vector3.Dot(hip-o,ahead)+thigh*.93f+.04f);
            Reach(l,foot,ahead*.6f+Vector3.up);
            l.c.rotation=feet[i];
        }
        // The book lies on the thighs.
        var lie=facing*Quaternion.Euler(-Lean,0,0);
        var mid=(legs[0].a.position+legs[1].a.position+legs[0].b.position+legs[1].b.position)*.25f;
        var lap=o+ahead*Lap.z;lap.y=mid.y+LapRise;
        book.SetPositionAndRotation(lap,lie);
        foreach(var l in arms)
        {
            var up=lie*Vector3.up;Vector3 grip,ahd,back,pole=side*(l.sign*.8f)-Vector3.up*.7f-ahead*.35f;
            if(l.sign<0)
            {
                // Palm on the outer edge of the left page, fingers up the page.
                grip=book.TransformPoint(LeftWrist);
                ahd=lie*LeftAhead;back=lie*LeftBack;
            }
            else
            {
                // The side of the hand on the page; thumb and two fingers on the shaft a thumb's length above the nib.
                grip=book.TransformPoint(RightWrist);
                ahd=lie*RightAhead;back=lie*RightBack;
            }
            Reach(l,grip,pole);
            Lay(l,ahd.normalized,back.normalized);
            foreach(var (t,q) in shapes[l.sign<0?0:1])if(t)t.localRotation=q;
        }
        // The quill is where the fingers are: its shaft through the pinch, leaning back over the web of the thumb, its nib
        // on the page under them. The feather turns its broad side to the reader.
        var pinch=book.InverseTransformPoint(Pinch(arms[1]));var lean=Shaft.normalized;
        var nib=pinch-lean*((pinch.y-Page)/lean.y);
        var shaft=lie*lean;
        quill.SetPositionAndRotation(book.TransformPoint(nib),Quaternion.LookRotation(-Vector3.ProjectOnPlane(lie*Vector3.up-ahead,shaft).normalized,shaft));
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
        if(combat && combat.Contact!=null){Off(combat.Contact.Model);Off(combat.Contact.OffModel);}
    }
    void Eye()
    {
        if(!motor)return;
        var t=motor.CinemachineCameraTarget.transform;var at=t.localPosition;at.y=Mathf.Lerp(eyeY,eyeSeated,Weight);t.localPosition=at;
    }
    // ---- the sitter's own view ---------------------------------------------------------------------------------------
    Transform view;
    public static float ViewScale=.62f,ViewLift=46;
    public static Vector3 ViewShift=new(0,-.075f,.24f);
    // Called by SeatView once the view's own arms are placed: the seated arms, book and quill take their place.
    public (Transform upper,Transform lower,Transform hand) ArmOf(int side)=>(arms[side].a,arms[side].b,arms[side].c);
    public Transform[] Shown=>new[]{book,quill};
    public bool MapToView(Transform camera,out Vector3 eye,out Quaternion turn)
    {
        eye=transform.position+Vector3.up*(eyeSeated);turn=Quaternion.identity;
        if(!Seat || !camera)return false;
        // From the world to the view: about the eye, the pose raised, made smaller and set out before the lens.
        turn=Quaternion.Euler(-ViewLift,0,0)*Quaternion.Inverse(transform.rotation);
        return true;
    }
    public void Mirror(Transform model)=>view=model;
}

[DefaultExecutionOrder(11100)]
public sealed class SeatView : MonoBehaviour
{
    CampfireSeat seat;Camera eye;
    SkinnedMeshRenderer arms;Transform[] from;
    public static Vector3 FromBelow=new(.3f,-.8f,-.5f);
    Transform book,quill,srcBook,srcQuill;
    Renderer[] mine;
    readonly List<Renderer> off=new();
    public static void Ensure(CampfireSeat s,Camera c)
    {
        var v=s.TryGetComponent<SeatView>(out var had)?had:s.gameObject.AddComponent<SeatView>();
        v.seat=s;v.eye=c;
    }
    void OnEnable()=>UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=Before;
    void OnDisable(){UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=Before;Clear();}
    void Before(UnityEngine.Rendering.ScriptableRenderContext c,Camera cam)
    {
        bool own=cam==eye;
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
        if(!seat || !eye || !seat.Seat){if(book)Clear();return;}
        var model=eye.transform.Find("FirstPersonViewModel");
        if(!model)return;
        if(!arms){arms=model.GetComponent<SkinnedMeshRenderer>();from=null;}
        if(!arms || !seat.MapToView(eye.transform,out var at,out var turn))return;
        if(from==null)from=GetComponentInChildren<LiveCharacterAnimation>().transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").GetComponentInChildren<SkinnedMeshRenderer>().bones;
        if(!book)
        {
            srcBook=seat.Shown[0];srcQuill=seat.Shown[1];
            book=Instantiate(srcBook,model,false);quill=Instantiate(srcQuill,model,false);
            var all=new List<Renderer>(book.GetComponentsInChildren<Renderer>());all.AddRange(quill.GetComponentsInChildren<Renderer>());
            mine=all.ToArray();foreach(var r in mine)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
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
    }
}
