using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The player's own view of their arms and what they hold. It has arms of its own (FirstPersonArms), poses of its own (ViewHandlings,
// FirstPersonMove) and a lens of its own, and takes everything that matters from the one combat clock the body follows: which strike,
// how far through it, whether it is held back, what is in each hand. It decides nothing: no input, no hit, no cost, no reach.
//
// The weapon comes first. Each frame the pose says where the weapon is; the hands are put on it where it is made to be held; the arms are
// solved back from the hands; the fingers close on its real surface (FirstPersonGrip).
//
// Its lens: everything hangs from this transform, which is squashed across the view by the ratio of the two lenses. A point squashed so
// and seen through the world's lens lands exactly where the view model's own lens would put it, so no second camera, no layer and no
// second pass is needed, and lamps, shadows and fog reach the arms as they reach everything else. It is also drawn smaller and nearer
// by the same share (Near), which changes nothing in the picture and keeps a long blade from standing in the wall ahead.
[DefaultExecutionOrder(11000)]
public sealed partial class FirstPersonViewModel : MonoBehaviour
{
    public const float Near=.55f;
    // For pictures from outside (FirstPersonSheet): every camera draws the arms.
    public static bool ShowToAll;
    Camera view;Transform actor;
    CombatController combat;StarterAssets.FirstPersonController motor;CharacterController body;Health health;
    LiveCharacterAnimation live;
    FirstPersonArms arms;readonly FirstPersonMotion motion=new();
    // The second hand is off the weapon, or on its way (tests).
    public bool OffHandFree=>OffFree || joinShown<.99f;
    public FirstPersonArms Arms=>arms;
    public ViewHandling Held {get;private set;}=ViewHandlings.Fists;
    // What is shown this frame, before the small movements are laid on (trials).
    public FirstPersonPose Shown {get;private set;}

    // ---- Copies of what the body holds -------------------------------------------------------------------------------------
    sealed class Copy{public Transform source,shown;public Renderer[] parts;public ItemDefinition item;public FirstPersonGrip grip;public LightSource flame;public GripSeat.Seat seat;}
    readonly Copy main=new(),twin=new(),off=new();
    static void Drop(Copy c){if(c.shown)Destroy(c.shown.gameObject);c.source=c.shown=null;c.parts=null;c.item=null;c.grip=null;c.flame=null;}

    // Gloves, sleeves and plates on the arms (FirstPersonWorn).
    partial void HideWorn(bool hide);
    partial void Dress();
    void OnEnable(){RenderPipelineManager.beginCameraRendering+=ShowForOwner;RenderPipelineManager.endCameraRendering+=Restore;}
    void OnDisable(){RenderPipelineManager.beginCameraRendering-=ShowForOwner;RenderPipelineManager.endCameraRendering-=Restore;Lift(false);if(current==this)current=null;}
    void ShowForOwner(ScriptableRenderContext context,Camera camera)
    {
        bool hide=camera!=view && !ShowToAll;
        if(arms!=null && arms.Skin)arms.Skin.forceRenderingOff=hide;
        Hide(main,hide);Hide(twin,hide);Hide(off,hide);HideWorn(hide);HideFlask(hide);
        if(camera==view)Lift(true);
    }
    void Restore(ScriptableRenderContext context,Camera camera){if(camera==view)Lift(false);}
    // The arms here are nearer the flame they carry than the body's are to its own, and would burn white in it. For this one camera the lamp
    // stands an arm's length further off, the same side the flame is on, and never through a wall.
    Light lifted;Vector3 lamped;
    void Lift(bool up)
    {
        if(!up){if(lifted){lifted.transform.localPosition=lamped;lifted=null;}return;}
        if(lifted || !off.source || !off.source.TryGetComponent<LightSource>(out var real) || !real.Lit || !real.Lamp)return;
        var eye=view.transform.position;
        var way=view.transform.TransformVector(real.kind==LightKind.Lantern?new Vector3(-.62f,-.30f,.88f):new Vector3(-.70f,.50f,.85f));
        float far=way.magnitude;
        if(Physics.Raycast(eye,way,out var wall,far+.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && wall.collider.transform.root!=transform.root)far=Mathf.Max(.2f,wall.distance-.1f);
        lifted=real.Lamp;lamped=lifted.transform.localPosition;lifted.transform.position=eye+way.normalized*far;
    }
    static void Hide(Copy c,bool hide){if(c.parts!=null)foreach(var r in c.parts)if(r)r.forceRenderingOff=hide;}
    public static void Ensure(Camera camera)
    {
        if(!camera || camera.transform.Find("FirstPersonViewModel"))return;
        var root=new GameObject("FirstPersonViewModel");
        root.transform.SetParent(camera.transform,false);
        root.AddComponent<FirstPersonViewModel>().view=camera;
    }
    bool broken;
    bool Bind()
    {
        if(broken)return false;
        var player=view.GetComponentInParent<PlayerAttack>();
        if(!player)foreach(var p in FindObjectsByType<PlayerAttack>())if(p.playerCamera==view){player=p;break;}
        if(!player)return false;
        combat=player.GetComponent<CombatController>();motor=player.GetComponent<StarterAssets.FirstPersonController>();
        body=player.GetComponent<CharacterController>();health=player.GetComponent<Health>();
        actor=player.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        if(!actor || !combat)return false;
        live=player.GetComponentInChildren<LiveCharacterAnimation>();
        if(!bodyHands.Bind(actor.GetComponentInChildren<Animator>()))return false;
        arms=new FirstPersonArms(transform);
        if(!arms.Valid){Debug.LogError("The first-person arms ("+FirstPersonArms.Path+") are missing or lack a bone.",this);broken=true;return false;}
        if(tint.HasValue)Paint(tint.Value);
        view.nearClipPlane=Mathf.Min(view.nearClipPlane,.04f);
        combat.Hit+=Landed;if(live)live.Acted+=Act;
        return true;
    }
    void OnDestroy()
    {
        if(combat)combat.Hit-=Landed;if(live)live.Acted-=Act;if(heard!=null)heard.Ground-=Struck;
        if(painted)Destroy(painted);if(covered)Destroy(covered);if(flask)foreach(var f in flask.GetComponentsInChildren<MeshFilter>(true)){Destroy(f.sharedMesh);Destroy(f.GetComponent<Renderer>().sharedMaterial);}
    }
    // The arms' own skin takes the player's chosen colour.
    Color? tint;Material painted;
    public void Paint(Color c)
    {
        tint=c;if(arms==null || !arms.Skin)return;
        if(!painted){painted=new Material(arms.Skin.sharedMaterial);arms.Skin.sharedMaterial=painted;}
        if(painted.HasProperty("_BaseColor"))painted.SetColor("_BaseColor",c);
    }

    // ---- The body's own hands, for what has no pose here (an execution, a load, a seat by the fire) ----------------------------------
    sealed class BodyHands
    {
        readonly Transform[] wrist=new Transform[2],index=new Transform[2],middle=new Transform[2],little=new Transform[2];
        readonly Transform[,,] joint=new Transform[2,5,3];
        static HumanBodyBones Bone(int s,string n)=>Enum.Parse<HumanBodyBones>((s==0?"Left":"Right")+n);
        public bool Bind(Animator a)
        {
            if(!a || !a.isHuman)return false;
            for(int s=0;s<2;s++)
            {
                wrist[s]=a.GetBoneTransform(Bone(s,"Hand"));index[s]=a.GetBoneTransform(Bone(s,"IndexProximal"));
                middle[s]=a.GetBoneTransform(Bone(s,"MiddleProximal"));little[s]=a.GetBoneTransform(Bone(s,"LittleProximal"));
                if(!wrist[s] || !index[s] || !little[s])return false;
                for(int d=0;d<5;d++)for(int j=0;j<3;j++)joint[s,d,j]=a.GetBoneTransform(Bone(s,FirstPersonArms.Digits[d]+(j==0?"Proximal":j==1?"Intermediate":"Distal")));
            }
            return true;
        }
        public Vector3 Wrist(int s)=>wrist[s].position;
        // The middle of the closed fist.
        public Vector3 Fist(int s){var f=Fingers(s);var t=index[s].position-little[s].position;var b=Vector3.Cross(f,t).normalized*(s==0?-1:1);return (index[s].position+little[s].position)*.5f+Down(s)*.03f;}
        public Vector3 Fingers(int s)=>((middle[s]?middle[s]:index[s]).position-wrist[s].position).normalized;
        // Out of the palm.
        Vector3 Down(int s){var x=Vector3.Cross(Fingers(s),index[s].position-little[s].position).normalized;return s==0?-x:x;}
        public Quaternion Turn(int s)=>Quaternion.LookRotation(Fingers(s),-Down(s));
        public float Bend(int s,int d,int j)
        {
            var a=joint[s,d,j];if(!a)return 20;
            var from=j==0?Fingers(s):a.position-joint[s,d,j-1].position;
            var next=j<2?joint[s,d,j+1]:null;
            if(!next)return j>0?Bend(s,d,j-1)*.6f:20;
            return Mathf.Min(100,Vector3.Angle(from,next.position-a.position));
        }
    }
    readonly BodyHands bodyHands=new();
    Quaternion ToView=>Quaternion.Inverse(view.transform.rotation);
    static readonly Vector3 BodyShift=new(0,.10f,.10f);
    Vector3 InView(Vector3 world)=>view.transform.InverseTransformPoint(world)+BodyShift;

    // ---- Which strike is shown, and what it grew out of -------------------------------------------------------------------------------
    AttackDefinition strike;FirstPersonMove move;FirstPersonPose from,calm;bool calmSet;float entered;Quaternion turned,homed;
    // From one turn toward another that is itself moving, always round the side it set out on: past half a turn apart the shorter way
    // changes sides, and the weapon would flip over in one frame.
    static Quaternion Round(Quaternion a,Quaternion b,float t,ref Quaternion last)
    {
        var d=Quaternion.Inverse(a)*b;
        if(Quaternion.Dot(d,last)<0)d=new Quaternion(-d.x,-d.y,-d.z,-d.w);
        last=d;
        var v=new Vector3(d.x,d.y,d.z);float s=v.magnitude;if(s<1e-5f)return a;
        return a*Quaternion.AngleAxis(2*Mathf.Atan2(s,d.w)*Mathf.Rad2Deg*t,v/s);
    }
    void Follow(AttackDefinition a)
    {
        strike=a;if(a==null)return;
        move=FirstPersonMove.Of(a);from=last;
        // A blow is first seen a frame into itself: it is wound up from its very start all the same, so every frame rate shows the same swing.
        entered=combat.Progress<.15f?0:combat.Progress;turned=homed=Quaternion.identity;
    }
    static FirstPersonPose Mirror(FirstPersonPose p)
    {
        // Across the middle of the view: what the right hand does, the left hand does.
        static Vector3 X(Vector3 v)=>new(-v.x,v.y,v.z);
        return new FirstPersonPose{grip=X(p.off),off=X(p.grip),turn=FirstPersonPose.Turn(X(p.offTurn*Vector3.up),X(p.offTurn*Vector3.forward)),offTurn=FirstPersonPose.Turn(X(p.turn*Vector3.up),X(p.turn*Vector3.forward))};
    }
    FirstPersonPose Strike(AttackDefinition a,FirstPersonPose rest)
    {
        float t=at_,charge=combat.ChargeShown;
        FirstPersonPose p;
        if(move.kind==FirstPersonMove.Kind.Body)p=FirstPersonPose.Mix(calm,FromBody(rest),1-Mathf.Exp(-20*step));
        else if(!Held.fists && (Held.pair || !move.left) && move.kind==FirstPersonMove.Kind.Punch)
        {
            // A blade in the fist: what an empty hand punches, it thrusts, and what would be a hook is a cut.
            var kind=move.curl<.1f?FirstPersonMove.Kind.Thrust:FirstPersonMove.Kind.Cut;
            var armed=new FirstPersonMove(kind,move.left?180-move.way:move.way,95,80,0,move.y);
            p=armed.At(Held,a,t,charge);
            if(move.left){p=Mirror(p);p.grip=Held.ready.grip+new Vector3(.01f,-.01f,-.05f)*Mathf.Sin(t*Mathf.PI);p.turn=Held.ready.turn;}
        }
        else if(Held.pair && a.source==StrikeSource.LeftHand && move.kind is FirstPersonMove.Kind.Cut or FirstPersonMove.Kind.Thrust)
        {
            var other=new FirstPersonMove(move.kind,180-move.way,move.back,move.through,-move.x,move.y,move.curl);
            p=Mirror(other.At(Held,a,t,charge));p.grip=Held.ready.grip+new Vector3(.01f,-.01f,-.05f)*Mathf.Sin(t*Mathf.PI);p.turn=Held.ready.turn;
        }
        else p=move.At(Held,a,t,charge);
        // Out of whatever was being done: the end of one cut is where the next is wound up from.
        float into=Mathf.Clamp01((t-entered)/Mathf.Max(.02f,a.active.x*Mathf.Lerp(.66f,.88f,Held.weight)-entered));
        if(into<1)
        {
            float k=into*into*(3-2*into);var turn=Round(from.turn,p.turn,k,ref turned);
            p=FirstPersonPose.Mix(from,p,k);p.turn=turn;
        }
        // ...and back toward the ready hold once the next blow can no longer follow on.
        // A heavy thing is brought back slower than it was swung.
        float home=Mathf.InverseLerp(Mathf.Lerp(a.active.y,Mathf.Max(a.chain.y,a.active.y),Mathf.Lerp(.35f,.12f,Held.weight)),1.02f,t);
        if(home>0 && move.kind!=FirstPersonMove.Kind.Body){float k=home*home*(3-2*home);var turn=Round(p.turn,rest.turn,k,ref homed);p=FirstPersonPose.Mix(p,rest,k);p.turn=turn;}
        return p;
    }
    // What the body itself is doing, seen from the eye.
    FirstPersonPose FromBody(FirstPersonPose rest)
    {
        var p=rest;var q=ToView;
        if(main.shown && main.source && Held.fists==false)
        {
            p.grip=InView(bodyHands.Fist(1));p.turn=FirstPersonPose.Turn(q*main.source.up,q*main.source.rotation*main.grip.edge);
        }
        else{p.grip=InView(bodyHands.Fist(1));var t=q*bodyHands.Turn(1);p.turn=FirstPersonPose.Turn(t*Vector3.left,t*Vector3.forward);}
        {p.off=InView(bodyHands.Fist(0));var t=q*bodyHands.Turn(0);p.offTurn=FirstPersonPose.Turn(t*Vector3.right,t*Vector3.forward);}
        // Kept before the lens, above the picture's lower edge, and inside the arms' reach.
        p.grip.z=Mathf.Max(p.grip.z,.27f);p.off.z=Mathf.Max(p.off.z,.27f);
        p.grip.y=Mathf.Max(p.grip.y,-.40f*p.grip.z);p.grip.x=Mathf.Clamp(p.grip.x,-.62f*p.grip.z,.66f*p.grip.z);
        p.grip=Vector3.ClampMagnitude(p.grip,.68f);p.off=Vector3.ClampMagnitude(p.off,.68f);
        return p;
    }

    // ---- Every frame ------------------------------------------------------------------------------------------------------------------
    float guard,sprint,shield,drawn,aimed,put,worldLens,joinShown=1;
    float offRollShown,mainRollShown;
    void LateUpdate()
    {
        if(!view || (arms==null && !Bind()) || arms==null)return;
        bool show=combat && motor && combat.Phase!=CombatPhase.Disabled && !(health && health.IsDead);
        arms.Skin.enabled=show;
        Equip(show);
        if(!show){HideGear();calmSet=false;strike=null;return;}
        Lens();Dress();
        if(borrowed>0){borrowed--;return;}
        current=this;
        // A frame is gone through in short steps, the blow's own time with it: hands that follow and ease are then where they are whatever the
        // frame rate, and nothing that turns fast is stepped over.
        float whole=Time.deltaTime,end=combat.PoseProgress;var now=combat.Attack;
        float start=now==null?end:now==stepped && steppedAt<=end?steppedAt:end<.15f?0:end;stepped=now;steppedAt=end;
        int n=Mathf.Clamp(Mathf.CeilToInt(whole/.0072f),1,6);
        for(int i=1;i<=n;i++)
        {
            Bias=combat.Attack!=null && at_<combat.Attack.active.x-.12f?0:35;
            Unwinds=combat.Attack!=null && at_<combat.Attack.active.y+.08f?320:225;
            float dt=whole/n;pace=whole>0?(end-start)/whole:0;first=i==1;last_=i==n;at_=Mathf.Lerp(start,end,(float)i/n);step=dt;
            var pose=Compose(dt);
            slid=strike!=null && move.kind==FirstPersonMove.Kind.Thrust && Held.gap<0?Mathf.Max(0,pose.grip.z-Held.ready.grip.z)*.9f:Mathf.MoveTowards(slid,0,dt*.6f);
            Shown=pose;
            Lay(pose,dt);
        }
        Cord();Gathered();
    }
    // The step of the frame being gone through: how far through the blow it is, how long it lasts, whether it is the first or the last.
    float at_,step,pace;bool first,last_;AttackDefinition stepped;float steppedAt;
    static float Bias=35,Unwinds=225;
    float viewed=-1;
    void Lens()
    {
        if(viewed!=GameSettings.WorldView && !(Arts is WeaponArts w && w.AimShown>0)){viewed=GameSettings.WorldView;view.fieldOfView=viewed;}
        float world=Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f),own=Mathf.Tan(GameSettings.ViewLens*Mathf.Deg2Rad*.5f);
        float k=world/own;
        transform.localScale=new Vector3(k,k,1)*Near;
        worldLens=own;
    }
    FirstPersonPose Compose(float dt)
    {
        var h=Held;var a=combat.Attack;
        float pace=body?Vector3.ProjectOnPlane(body.velocity,Vector3.up).magnitude:0;
        bool busy=a!=null || combat.Guarding || combat.ExtraPose!=null || combat.CastGesture.Weight>0;
        float quick=Mathf.Lerp(11,6.5f,h.weight);
        guard=Mathf.MoveTowards(guard,combat.Guarding && !combat.ShieldGuarding?1:0,dt*Mathf.Lerp(9,6.5f,h.weight));
        shield=Mathf.MoveTowards(shield,combat.ShieldGuarding || combat.Braced && combat.Guarding?1:0,dt*9);
        sprint=Mathf.MoveTowards(sprint,!busy && pace>4.6f && motor.Grounded?1:0,dt*(busy?9:4));
        float up=combat.Weapon || combat.Ready?Mathf.SmoothStep(0,1,combat.Blend):0;
        // With a weapon out it is never quite put down: it waits lower.
        var rest=FirstPersonPose.Mix(h.low,h.ready,up);
        rest=FirstPersonPose.Mix(rest,h.guard,Mathf.SmoothStep(0,1,guard));
        rest=FirstPersonPose.Mix(rest,h.sprint,Mathf.SmoothStep(0,1,sprint));
        OffHand(ref rest,up);
        // The arms swing against each other; two hands on one weapon swing it together, across and back.
        if(sprint>0)
        {
            float beat=motion.Pump*sprint*(h.fists?.040f:h.joined?.020f:.026f);rest.grip+=new Vector3(-beat*(h.joined?.9f:.35f),beat*.55f,beat);
            rest.turn=Quaternion.Euler(-beat*190,h.joined?-beat*120:0,beat*150)*rest.turn;
            if(!h.joined)rest.off+=new Vector3(-beat*.35f,-beat*.55f,-beat);
        }
        Actions(ref rest,dt);
        // The hold drifts to where it is wanted as a weight does; a strike is played as it is written.
        if(!calmSet){calm=rest;calmSet=true;}
        // What the other hand has only now taken up comes into the picture as it will be held, not turned as an empty hand was.
        if(fresh){fresh=false;rolled=false;leftFor=-1;calm.off=rest.off;calm.offTurn=rest.offTurn;}
        last=calm;float k=1-Mathf.Exp(-quick*(combat.Guarding?1.7f:1)*dt);calm=FirstPersonPose.Mix(calm,rest,k);
        if(a!=strike || a!=null && combat.Progress<entered-.02f)Follow(a);
        var pose=calm;
        if(a!=null)pose=calm=Offhanded(Strike(a,rest),rest);
        else if(combat.Victim!=null)return calm=FromBody(rest);
        Clear(ref pose,a!=null,dt);
        return pose;
    }
    bool fresh,rolled;
    // One hand makes room for the other: what crosses the view passes over it, not through it.
    // It is laid over the hold and not part of it: it moves aside as the blow comes and back after it, never at once.
    float cleared,clearedArm;FirstPersonPose last;
    void Clear(ref FirstPersonPose p,bool blow,float dt)
    {
        float hand=0,arm=0;bool big=off.shown && combat.Contact.Shielding;
        if(blow && !Held.joined && move.kind!=FirstPersonMove.Kind.Body && move.kind!=FirstPersonMove.Kind.Bash)
        {
            if(move.left || strike.source==StrikeSource.LeftHand)arm=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.12f,.10f,p.off.x));
            else
            {
                hand=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,-.09f,p.grip.x));
                // The blade too, where it lies over on that side.
                if(!Held.fists)hand=Mathf.Min(1.75f,hand+(off.shown || twin.shown?1.5f:.3f)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,-.22f,p.grip.x+(p.turn*Vector3.up).x*.42f)));
            }
        }
        cleared=Mathf.Lerp(cleared,hand,1-Mathf.Exp(-(hand>cleared?17:9)*dt));clearedArm=Mathf.Lerp(clearedArm,arm,1-Mathf.Exp(-(arm>clearedArm?22:9)*dt));
        if(Held.joined)return;
        p.grip+=new Vector3(.055f,-.11f,-.05f)*clearedArm;
        // What stands tall in the hand is leaned out of the way as well.
        if(off.shown && !big)p.offTurn=Quaternion.AngleAxis(20*cleared,Vector3.forward)*p.offTurn;
        p.off+=(big?new Vector3(-.080f,-.140f,.01f):new Vector3(-.065f,-.135f,-.05f))*cleared;
    }
    // The other hand's load stays its own through a strike of the weapon hand.
    FirstPersonPose Offhanded(FirstPersonPose pose,in FirstPersonPose rest)
    {
        if(!off.shown || strike==null)return pose;
        if(move.kind==FirstPersonMove.Kind.Bash){float t=at_;float push=Mathf.Clamp01(Mathf.InverseLerp(.05f,strike.active.x,t))*Mathf.Clamp01(Mathf.InverseLerp(1,strike.active.y,t));
            var bash=ViewHandlings.ShieldBash;pose.off=Vector3.Lerp(rest.off,bash.off,Mathf.SmoothStep(0,1,push));pose.offTurn=Quaternion.Slerp(rest.offTurn,bash.offTurn,push);return pose;}
        if(move.kind==FirstPersonMove.Kind.Body)return pose;
        float lean=Mathf.Sin(Mathf.Clamp01(at_)*Mathf.PI);
        pose.off=rest.off+new Vector3(-.035f,-.035f,-.03f)*lean;pose.offTurn=rest.offTurn;
        return pose;
    }
    void OffHand(ref FirstPersonPose p,float up)
    {
        if(!off.shown)return;
        FirstPersonPose q;
        if(combat.Contact.Shielding)
        {
            q=FirstPersonPose.Mix(ViewHandlings.ShieldLow,ViewHandlings.ShieldReady,up);
            q=FirstPersonPose.Mix(q,ViewHandlings.ShieldGuard,Mathf.SmoothStep(0,1,shield));
            // A shield as tall as a man is carried lower, and is looked over even when it is up.
            float tall=off.grip!=null?Mathf.InverseLerp(.75f,1.15f,off.grip.top-off.grip.bottom):0;
            q.off+=Vector3.Lerp(new Vector3(-.06f,-.21f,.09f),new Vector3(0,-.18f,.13f),Mathf.SmoothStep(0,1,shield))*tall;
            if(combat.Braced)p.grip=q.off+new Vector3(.10f,-.03f,-.02f);
        }
        else q=combat.Contact.Carried==LightKind.Lantern?ViewHandlings.Lantern:combat.Contact.Carried!=LightKind.None?ViewHandlings.Torch:ViewHandlings.CharmLeft;
        p.off=q.off;p.offTurn=q.offTurn;
        if(sprint>0){p.off+=new Vector3(-.02f,-.05f,-.05f)*sprint;}
        // A torch or a book is taken out of the way of a guarding blade.
        if(guard>0 && !combat.Contact.Shielding)p.off+=new Vector3(-.075f,-.06f,.02f)*Mathf.SmoothStep(0,1,guard);
    }

    // ---- Hands on what they hold ----------------------------------------------------------------------------------------------------
    static readonly Vector3 ShoulderR=new(.185f,-.265f,-.07f);
    void Lay(FirstPersonPose p,float dt)
    {
        var h=Held;
        // The small movements: all of it moves together, about a point between the elbows.
        var v=view.transform.InverseTransformDirection(body?body.velocity:Vector3.zero);
        float steady=combat.Attack!=null?.75f:Mathf.Max(guard,Mathf.Max(shield,aimed));
        if(first)motion.Step(view.transform.rotation,Quaternion.Euler(view.transform.eulerAngles.x,0,0)*v,motor.Grounded,motor.Posture,motor.SlideBlend,main.shown?h.weight:0,steady,GameSettings.ViewSway,GameSettings.ViewBob,Time.deltaTime);
        var turn=Quaternion.Euler(motion.Turn);var about=new Vector3(0,-.25f,.12f);
        Wall(ref p,dt);
        Vector3 M(Vector3 x)=>about+turn*(x-about)+motion.Move;
        p.grip=M(p.grip);p.off=M(p.off);p.turn=turn*p.turn;p.offTurn=turn*p.offTurn;
        var half=new Vector2(worldLens*view.aspect,worldLens);
        FirstPersonArms.Side R=arms.Right,L=arms.Left;L.calm=R.calm=Mathf.MoveTowards(L.calm,strike==null?1:0,dt*(strike==null?3:12));
        // The weapon hand.
        Quaternion hand;Vector3 wrist;
        float r=main.grip!=null?main.grip.radius:.012f,y=0;
        if(main.shown && main.grip!=null && main.grip.handle)
        {
            y=Place(main.grip,h,out float yOff);
            Vector3 up=p.turn*Vector3.up,front=p.turn*Vector3.forward;
            if(h.joined)p.grip+=pulled;else pulled=default;
            layShown=R.settled?Mathf.MoveTowards(layShown,Lay(),(strike!=null?130:70)*dt):Lay();
            float slant=h.slant,roll=h.roll+p.roll;hand=Fit(R,r,ref slant,p.grip,up,front,roll,ref mainRollShown,strike==null?20:h.gap<0?80:at_>strike.active.y?32:24,dt,out wrist);
            RollOver(R,p.grip,up,ref front,ref hand,ref wrist,dt);
            // What no wrist can do the weapon gives way to: past its limit the whole of it turns back with the hand.
            if(R.settled)
            {
                bears=Mathf.MoveTowards(bears,strike==null?.96f:combat.Victim!=null?1:move.kind==FirstPersonMove.Kind.Thrust && at_<strike.active.y+.05f?1.45f:lands?Mathf.Lerp(1.35f,1.5f,Mathf.InverseLerp(Mathf.Lerp(strike.active.x,strike.active.y,.5f),strike.active.y,at_)):1.1f,4*dt);
                var give=Relax(R,p.grip,dt,ref hand,ref wrist,bears);up=give*up;front=give*front;
            }
            // Fingers laid along a handle need more of it below the guard.
            float lower=Mathf.Min(.022f*Mathf.InverseLerp(h.slant,h.slant+30,slant),Mathf.Max(0,y-main.grip.lo-FirstPersonArms.FistHalf));y-=lower;yOff=Mathf.Max(main.grip.lo+.02f,yOff-lower);
            float seat=yOff;
            if(h.joined)
            {
                // A shaft slides through the leading hand rather than drag the shoulder after it.
                if(h.gap<0)
                {
                    float held=yOff,least=y+.112f;
                    for(int i=0;i<24 && yOff>least && Short(L,p.grip-pulled+up*(yOff-y)+leadWrist)>.105f;i++)yOff=Mathf.Max(least,yOff-.0125f);
                    drawnIn=L.settled?Mathf.Lerp(drawnIn,held-yOff,1-Mathf.Exp(-(held-yOff>drawnIn?34:12)*dt)):held-yOff;yOff=held-drawnIn;
                }
                // What is still out of its reach brings the weapon nearer.
                var lead=p.grip-pulled+up*(yOff-y)+leadWrist;float far=L.settled && !OffFree?Short(L,lead)-.103f:0;
                pulled=Vector3.Lerp(pulled,far>0?(Shoulder(L,lead)-lead).normalized*far:Vector3.zero,1-Mathf.Exp(-40*dt));
                L.slantMost=Mathf.MoveTowards(L.slantMost,strike!=null && at_<strike.active.y+.02f?move.kind==FirstPersonMove.Kind.Thrust?30:22:12,(strike!=null?110:60)*dt);
                Yield(R,L,h,p.grip,p.roll,r,yOff-y,ref up,ref front,ref hand,ref wrist,dt);
            }
            Pin(main,p.grip,up,front,y);
            FirstPersonArms.Shape(R,main.grip.Fingers(arms,R,slant));
            if(h.joined)
            {
                var at=p.grip+up*(yOff-y);
                offY=Mathf.Lerp(offY,yOff,1-Mathf.Exp(-20*dt));
                joinShown=Mathf.MoveTowards(joinShown,OffFree?0:1,dt*7);
                float offSlant=h.offSlant,offRoll=p.roll-h.offRoll;
                var lh=Fit(L,r,ref offSlant,at,up,front,offRoll,ref offRollShown,h.bow?34:120,dt,out var lw);
                leadWrist=lw-at;
                // The last few degrees, for a moment, are taken up in the hand: it tips on the handle sooner than the wrist breaks.
                if(L.settled && !OffFree)
                {
                    var q=FirstPersonArms.Give(L,lw-L.elbowAt,lh,strike==null?1.05f:bears);float over=tipped=Quaternion.Angle(Quaternion.identity,q);
                    if(over>0){q=Quaternion.Slerp(Quaternion.identity,q,Mathf.Min(1,36/over));lh=q*lh;lw=at+q*(lw-at);
                        // The fingers close on the handle as it now lies in the hand.
                        var lies=Quaternion.Inverse(lh)*up;offSlant=Mathf.Atan2(Vector3.Dot(lies,L.fingers),Vector3.Dot(lies,L.thumb))*Mathf.Rad2Deg;}
                }
                float j=Mathf.SmoothStep(0,1,joinShown);
                var shape=main.grip.Fingers(arms,L,offSlant);
                if(j<1)
                {
                    var fh=FirstPersonArms.Seat(L,.012f,12,p.off,p.offTurn*Vector3.up,p.offTurn*Vector3.forward,0,out var fw);
                    lh=Quaternion.Slerp(fh,lh,j);lw=Vector3.Lerp(fw,lw,j);
                    FirstPersonArms.Shape(L,offShape);FirstPersonArms.Shape(L,shape,j);
                }
                else FirstPersonArms.Shape(L,shape);
                // The hand under a crossbow lies along its side: it holds it up, it does not grip it.
                if(h.bow)for(int d=1;d<5;d++){L.want[d,1]*=.42f;L.want[d,2]*=.2f;}
                Settle(ref lw,ref lh,dt);Arm(L,lw,lh,half,dt);
            }
            else yielded=Quaternion.identity;
        }
        else if(main.shown)
        {
            // Nothing to close a fist round: it lies in the hand as it does in the body's.
            hand=FirstPersonArms.Seat(R,.014f,12,p.grip,p.turn*Vector3.up,p.turn*Vector3.forward,0,out wrist);
            Relax(R,p.grip,dt,ref hand,ref wrist,1);Rest(main,R,1,hand,wrist);FirstPersonArms.Shape(R,h.fists?mainShape:FirstPersonArms.Palm);
        }
        else
        {
            hand=FirstPersonArms.Seat(R,.012f,12,p.grip,p.turn*Vector3.up,p.turn*Vector3.forward,0,out wrist);
            Relax(R,p.grip,dt,ref hand,ref wrist,1);FirstPersonArms.Shape(R,mainShape);
        }
        Arm(R,wrist,hand,half,dt);
        if(main.shown && main.grip!=null && !main.grip.handle)
        {
            // What is worn over the fist follows the forearm; what lies on the palm follows the palm.
            if(h.fists)hand=Quaternion.FromToRotation(hand*R.fingers,(R.wristAt-R.elbowAt).normalized)*hand;
            Rest(main,R,1,hand,wrist);
        }
        // The other hand, when it is not on the same weapon.
        if(!(h.joined && main.shown))
        {
            if(h.bow && OnString(out var nock)){float k=Mathf.SmoothStep(0,1,stringed);p.off=Vector3.Lerp(p.off,nock,k);}
            Vector3 up=p.offTurn*Vector3.up,front=p.offTurn*Vector3.forward;Quaternion lh;Vector3 lw;
            var c=twin.shown?twin:off;bool has=c.shown && !OffAway;
            if(has && c.grip!=null && (c.grip.handle || combat.Contact.Shielding && c==off))
            {
                bool board=c==off && combat.Contact.Shielding;bool brand=c==off && combat.Contact.Carried==LightKind.Torch;
                // A torch is held low, well clear of its head.
                float cy=board?0:brand?Mathf.Clamp(c.grip.bottom+.20f,c.grip.lo+FirstPersonArms.FistHalf,Mathf.Max(c.grip.lo+FirstPersonArms.FistHalf,c.grip.hi-FirstPersonArms.FistHalf)):Place(c.grip,h,out _);
                float slant=board?4:h.offSlant;
                lh=Fit(L,board?.0125f:c.grip.radius,ref slant,p.off,up,front,0,ref offRollShown,board?10:c==twin?60:20,rolled?dt:0,out lw);rolled=true;
                var give=Relax(L,p.off,dt,ref lh,ref lw,strike!=null?1.15f:1);up=give*up;front=give*front;
                if(board)PinShield(c,p.off,up,front);else Pin(c,p.off,up,front,cy);
                FirstPersonArms.Shape(L,board?BarGrip():c.grip.Fingers(arms,L,slant));
            }
            else
            {
                lh=FirstPersonArms.Seat(L,.012f,12,p.off,up,front,0,out lw);
                if(h.bow && stringed>0)lw=Vector3.Lerp(lw,p.off-lh*(arms.InHook(L,FirstPersonArms.Hook)-L.wrist),Mathf.SmoothStep(0,1,stringed*2));
                Relax(L,p.off,dt,ref lh,ref lw,1);
                bool hangs=has && c==off && combat.Contact.Carried==LightKind.Lantern;
                FirstPersonArms.Shape(L,hangs?BarGrip():has?FirstPersonArms.Palm:offShape);
                if(hangs)Hang(c,p.off,dt);else if(has)Rest(c,L,0,lh,lw);
            }
            var (sw,sh)=(lw,lh);Settle(ref lw,ref lh,dt);
            // What it holds goes with it on the way.
            if(has && leftLag>0){var q=lh*Quaternion.Inverse(sh);c.shown.localPosition=lw+q*(c.shown.localPosition-sw);c.shown.localRotation=q*c.shown.localRotation;}
            Arm(L,lw,lh,half,dt);
        }
        FirstPersonArms.Ease(R,18,dt);FirstPersonArms.Ease(L,Held.joined && strike!=null?30:18,dt);
    }
    // Two hands on one handle: where the second wrist would have to bend double, the whole weapon gives way, by no more than the first can bear.
    Quaternion yielded=Quaternion.identity;float drawnIn;
    void Yield(FirstPersonArms.Side R,FirstPersonArms.Side L,ViewHandling h,Vector3 grip,float roll,float r,float along,ref Vector3 up,ref Vector3 front,ref Quaternion hand,ref Vector3 wrist,float dt)
    {
        var want=Quaternion.identity;
        if(L.settled && R.settled && !OffFree)
        {
            float slant=h.offSlant,eased=offRollShown;
            slant=Laid(slant,up,grip+up*along-L.elbowAt,L.slantMost);
            var lh=FirstPersonArms.Seat(L,r,slant,grip+up*along,up,front,roll-h.offRoll+eased,out var lw);
            var gives=FirstPersonArms.Give(L,lw-L.elbowAt,lh,1.2f);gives.ToAngleAxis(out float over,out var axis);
            if(over>0)
            {
                float best=float.MaxValue;
                float t=at_;float most=62;
                // Given back before the blow lands and taken again after it, never during it: the edge would run backwards.
                if(strike!=null)most=Mathf.Lerp(62,22,Mathf.Min(Mathf.SmoothStep(0,1,Mathf.InverseLerp(strike.active.x-.24f,strike.active.x-.06f,t)),1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(strike.active.y+.02f,strike.active.y+.2f,t))));
                for(int i=0;i<=8;i++)
                {
                    float w=Mathf.Min(over,most)*i/8;var q=Quaternion.AngleAxis(w,axis);
                    float a=FirstPersonArms.Over(L,grip+q*(lw-grip)-L.elbowAt,q*lh,1.2f),b=FirstPersonArms.Over(R,grip+q*(wrist-grip)-R.elbowAt,q*hand,1.1f)*1.6f;
                    float cost=a*a+b*b+w*w*.12f;if(cost<best){best=cost;want=q;}
                }
            }
        }
        // While the blow can land it stays as it is: giving way then would run the edge backwards.
        bool lands=strike!=null && at_>strike.active.x-.03f && at_<strike.active.y+.02f;
        if(!lands)yielded=Quaternion.Slerp(yielded,want,1-Mathf.Exp(-27*dt));
        up=yielded*up;front=yielded*front;hand=yielded*hand;wrist=grip+yielded*(wrist-grip);
        // What the second hand asks for is never paid for with the first one's wrist.
        if(R.settled)
        {
            var back=FirstPersonArms.Give(R,wrist-R.elbowAt,hand,bears+.03f);float far=Quaternion.Angle(Quaternion.identity,back);
            if(far>0){back=Quaternion.Slerp(Quaternion.identity,back,Mathf.Min(1,16/far));up=back*up;front=back*front;hand=back*hand;wrist=grip+back*(wrist-grip);}
        }
    }
    // The free hand goes from what it held to what it holds next; it is never there at once.
    int leftFor;float leftLag;Vector3 leftFrom,leftAt;Quaternion leftFromTurn=Quaternion.identity,leftTurn=Quaternion.identity;
    void Settle(ref Vector3 wrist,ref Quaternion hand,float dt)
    {
        int now=(main.shown && Held.joined?1:0)+(off.shown?2:0)+(twin.shown?4:0)+(Held.fists?8:0);
        if(now!=leftFor && calmSet){leftFor=now;if(leftAt!=Vector3.zero){leftLag=1;leftFrom=leftAt;leftFromTurn=leftTurn;}}
        if(leftLag>0){leftLag=Mathf.MoveTowards(leftLag,0,dt/.22f);float k=leftLag*leftLag*(3-2*leftLag);wrist=Vector3.Lerp(wrist,leftFrom,k);hand=Quaternion.Slerp(hand,leftFromTurn,k);}
        leftAt=wrist;leftTurn=hand;
    }
    float offY;
    // Where on the weapon each hand sits, along its own length.
    float Place(FirstPersonGrip g,ViewHandling h,out float offAt)
    {
        const float Half=FirstPersonArms.FistHalf;float len=g.hi-g.lo,y;
        if(!float.IsNaN(h.seat))y=h.seat>=0?g.hi-Mathf.Max(h.seat,Half):g.lo-h.seat;
        else y=Mathf.Clamp(bodyAt,g.lo+Half,g.hi-Half);
        if(len<Half*2)y=(g.lo+g.hi)*.5f;
        offAt=y;
        if(!h.joined)return y;
        if(h.gap>0)
        {
            // Both fists on the handle where it is long enough; on a short one the lower hand closes over the pommel.
            float room=len-2*Half,gap=Mathf.Clamp(Mathf.Min(h.gap,room),.108f,h.gap);
            if(room>h.gap+.02f && h.gap>.15f)y=Mathf.Min(g.hi-Half,g.lo+Half+h.gap+Mathf.Min(.10f,(room-h.gap)*.35f));
            offAt=y-gap;
        }
        else
        {
            y=Mathf.Clamp(float.IsNaN(h.seat)?bodyAt:y,g.lo+Half,g.hi-Half+h.gap);offAt=Mathf.Min(y-h.gap,g.hi-Half);
            // A thrust runs the shaft through the leading hand.
            offAt=Mathf.Max(offAt-slid,y+.09f);
        }
        return y;
    }
    float bodyAt,slid,stow;
    // The second hand on a handle both hold is not kept to the edge: it slips round as the forearm asks, no further than keeps the wrist sound,
    // and always on from where it is. (Held to the edge it folds double as a cut runs out; let round the wrong way it folds as it passes.)
    static Quaternion Slip(FirstPersonArms.Side a,float r,float slant,Vector3 grip,Vector3 up,Vector3 front,float roll,Vector3 elbow,float easy,ref float eased,float dt,out Vector3 wrist)
    {
        float was=eased,middle=eased,most=180;
        for(int i=0;i<2;i++)
        {
            FirstPersonArms.Seat(a,r,slant,grip,up,front,roll+eased,out var at);
            var fore=(at-elbow).normalized;var zero=Quaternion.AngleAxis(roll,up)*Vector3.ProjectOnPlane(front,up);
            // The wrist is straightest with the fingers on the forearm's side of the handle: how far round that is from the edge.
            // Where that is the far side of the handle either way round would do: it is always the same one, or the least thing would settle it.
            float best=eased+Mathf.Repeat(Vector3.SignedAngle(zero,Vector3.ProjectOnPlane(fore,up),up)-eased+180+Bias,360)-180-Bias;
            // Come round far enough, it is the same place from the other side: from there it unwinds through the straight wrist, and rests as it
            // always does whatever the last blow was.
            float turn=best>Unwinds?-360:best<-Unwinds?360:0;best+=turn;eased+=turn;was+=turn;
            float lies=Vector3.Angle(up,fore)*Mathf.Deg2Rad,s=slant*Mathf.Deg2Rad,least=Mathf.Acos(Mathf.Clamp(Mathf.Sin(s)*Mathf.Cos(lies)+Mathf.Cos(s)*Mathf.Sin(lies),-1,1))*Mathf.Rad2Deg;
            float Room(float bent)=>Mathf.Acos(Mathf.Clamp((Mathf.Cos(Mathf.Max(bent,least+10)*Mathf.Deg2Rad)-Mathf.Sin(s)*Mathf.Cos(lies))/Mathf.Max(.02f,Mathf.Cos(s)*Mathf.Sin(lies)),-1,1))*Mathf.Rad2Deg;
            float room=Room(easy);middle=best;most=Room(70);
            // Along the forearm a handle may be held any way round, and which way is best means nothing: the hand stays as it is.
            if(a.settled && dt>0 && i==0)dt*=Mathf.Max(1e-3f,Mathf.InverseLerp(.06f,.36f,Mathf.Sin(lies)));
            // As near the edge as that allows.
            float want=Mathf.Clamp(0,best-room,best+room);
            eased=a.settled && dt>0?Mathf.Lerp(eased,want,1-Mathf.Exp(-(Mathf.Abs(want-eased)>12?27:11)*dt)):want;
        }
        // A hand is only so quick about it.
        if(a.settled && dt>0){
            eased=Mathf.MoveTowards(was,eased,2100*dt);
            // The last few degrees are not waited for.
            eased=Mathf.MoveTowards(eased,Mathf.Clamp(eased,middle-most,middle+most),1800*dt);
        }
        return FirstPersonArms.Seat(a,r,slant,grip,up,front,roll+eased,out wrist);
    }
    // How far a handle slants across the palm when it lies this way to the forearm. The second hand can slip round it instead, and keeps it
    // nearer square, where its short little finger lies over it with the others; a little less so while a blow is on its way.
    static float Laid(float slant,Vector3 up,Vector3 fore,float most)=>Mathf.Min(most,slant+Mathf.Max(0,most-slant)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(105,45,Vector3.Angle(up,fore))));
    // How far it may slant now: hardly at all in a hand at rest, further while a blow is under way, and furthest in a thrust.
    float layShown;
    float Lay()=>strike==null?Mathf.Max(Held.slant,10):Held.lay+(combat.Victim!=null?14:move.kind==FirstPersonMove.Kind.Thrust?10:0);
    // The turn of a hand on a handle: as the weapon's edge asks, eased round it by as much as makes the wrist straightest.
    Quaternion Fit(FirstPersonArms.Side a,float r,ref float slant,Vector3 grip,Vector3 up,Vector3 front,float roll,ref float eased,float free,float dt,out Vector3 wrist)
    {
        float best=float.MaxValue,pick=0;var elbow=free==20?Hangs(a,grip):a.settled?a.elbowAt:new Vector3(a.s*.26f,-.42f,.12f);
        // The more a handle lies along the forearm, the more it runs from the forefinger to the heel of the hand: a blade is reached out with
        // in the fingers, not with a wrist bent double. (A shield's bar stays square in the fist: free is 10 for it.)
        if(free>10)slant=Laid(slant,up,grip-elbow,free>100?a.slantMost:layShown);
        if(free>50)return Slip(a,r,slant,grip,up,front,roll,elbow,free>100?52:60,ref eased,dt,out wrist);
        for(int i=-4;i<=4;i++)
        {
            float w=free*i/4;var q=FirstPersonArms.Seat(a,r,slant,grip,up,front,roll+w,out var at);
            float bent=FirstPersonArms.Strain(a,at-elbow,q),cost=bent*bent*5+w*w/(free*free)*1.1f;
            if(cost<best){best=cost;pick=w;}
        }
        eased=a.settled?Mathf.Lerp(eased,pick,1-Mathf.Exp(-12*dt)):pick;
        return FirstPersonArms.Seat(a,r,slant,grip,up,front,roll+eased,out wrist);
    }
    // How far out of an arm's reach a wrist is: what the body would have to lean.
    // The forearm rolls over. Only while a blow can land must the edge lead; before that and after it the weapon turns about its own length to
    // where the wrist is straight: a cut carried through is seen to turn its knuckles up, and is not folded back over the hand.
    // It turns no faster than a forearm does, and is back in time for the edge to lead when the blow lands.
    float rolledTo;bool lands;
    // Where an elbow hangs at rest.
    static Vector3 Hangs(FirstPersonArms.Side a,Vector3 wrist)
    {
        var from=Shoulder(a,wrist);var u=wrist-from;float d=Mathf.Clamp(u.magnitude,.05f,(a.upperLength+a.foreLength)*.995f);u.Normalize();
        float x=(a.upperLength*a.upperLength-a.foreLength*a.foreLength+d*d)/(2*d);
        return from+u*x+Vector3.ProjectOnPlane(new Vector3(a.s*.55f,-1,-.25f),u).normalized*Mathf.Sqrt(Mathf.Max(0,a.upperLength*a.upperLength-x*x));
    }
    // For the checks: how far the weapon is rolled over, how far each hand has given way, and how much the leading wrist may take.
    public string Trace=>$"rolled {rolledTo:0} gave {Quaternion.Angle(Quaternion.identity,arms.Right.given):0} bears {bears:0.00} strain {arms.Right.strain:0.00}, left round {offRollShown:0} tipped {tipped:0} yielded {Quaternion.Angle(Quaternion.identity,yielded):0} strain {arms.Left.strain:0.00} elbows {arms.Left.swivel:0} {arms.Right.swivel:0}";float tipped;
    const float RollRate=1300;
    void RollOver(FirstPersonArms.Side a,Vector3 grip,Vector3 up,ref Vector3 front,ref Quaternion hand,ref Vector3 wrist,float dt)
    {
        float most_=180;
        if(strike!=null && move.kind==FirstPersonMove.Kind.Cut)
        {
            float t=at_,x=strike.active.x-.03f,y=strike.active.y+.005f;
            most_=t>=y?180:t>=x?0:(x-t)/Mathf.Max(.2f,pace)*RollRate*.8f;
        }
        lands=strike!=null && at_>strike.active.x-.06f && at_<strike.active.y+.02f;
        if(!a.settled){rolledTo=Mathf.MoveTowards(rolledTo,0,RollRate*dt);return;}
        float best=float.MaxValue,pick=0;
        // At rest and on guard the weapon keeps the way it stands, but for a little.
        bool past=strike!=null && at_>strike.active.y && move.kind==FirstPersonMove.Kind.Cut;int most=strike==null?4:move.kind==FirstPersonMove.Kind.Thrust?3:past && !Held.joined?18:12;
        // At rest it is judged from where an elbow hangs, not from where the last blow left this one: how a weapon rests is the same every time.
        bool rests=strike==null;var elbow=rests?Hangs(a,wrist):a.elbowAt;
        for(int i=-most;i<=most;i++)
        {
            // Once it is on its way over it goes on that way: it does not turn back half-way for the other side.
            float w=i*10;if(strike!=null && Mathf.Abs(rolledTo)>12 && w*rolledTo<0)continue;var q=Quaternion.AngleAxis(w,up);float s=FirstPersonArms.Strain(a,grip+q*(wrist-grip)-elbow,q*hand),d=rests?0:w-rolledTo;
            float cost=(s>.75f?(s-.75f)*(s-.75f)*8:0)+w*w/8100*(past?.10f:.35f)+d*d/8100*.2f+(rests && w<0?.2f:0);
            if(cost<best){best=cost;pick=w;}
        }
        float to=Mathf.Lerp(rolledTo,pick,1-Mathf.Exp(-(strike!=null?24:10)*dt));to=Mathf.Clamp(to,-most_,most_);
        rolledTo=Mathf.MoveTowards(rolledTo,to,(strike==null?600:Mathf.Abs(to)<Mathf.Abs(rolledTo) && at_>strike.active.y?700:at_<strike.active.x?950:RollRate)*dt);
        var turn=Quaternion.AngleAxis(rolledTo,up);front=turn*front;hand=turn*hand;wrist=grip+turn*(wrist-grip);
    }
    // How much strain the weapon hand's wrist takes before the weapon gives way: a little more in a blow.
    float bears=1;
    Vector3 leadWrist,pulled;
    // A hand that would be bent past what a wrist does turns back about what it holds; what it holds is to turn by the same.
    // It gives way and comes back at no more than a wrist's own speed: where the way out changes sides, the weapon travels across and does not flip.
    Quaternion Relax(FirstPersonArms.Side a,Vector3 about,float dt,ref Quaternion hand,ref Vector3 wrist,float limit)
    {
        if(!a.wished){a.wish=hand;a.wished=true;}
        if(!a.settled){a.given=Quaternion.identity;return a.given;}
        var fore=wrist-a.elbowAt;var least=FirstPersonArms.Give(a,fore,hand,limit);
        // Asked for far more than it can do, the nearest way out may lie on the other side: the hand stays on the side it is on, and drifts across.
        float far=Mathf.InverseLerp(35,70,Quaternion.Angle(a.given,least));if(far>0){var near=Quaternion.RotateTowards(a.given,least,(strike!=null && at_<strike.active.x?1000:300)*dt);least=Quaternion.Slerp(least,FirstPersonArms.Give(a,fore,near*hand,limit)*near,far);}
        var q=a.given=Quaternion.RotateTowards(a.given,least,1700*dt);hand=q*hand;wrist=about+q*(wrist-about);return q;
    }
    static float Short(FirstPersonArms.Side a,Vector3 wrist)=>(wrist-Shoulder(a,wrist)).magnitude-(a.upperLength+a.foreLength)*.965f;
    void Arm(FirstPersonArms.Side a,Vector3 wrist,Quaternion hand,Vector2 half,float dt)
    {
        // In a backhand the elbow is kept in before the body and the forearm opens from it like a gate.
        bool opens=a==arms.Right && strike!=null && move.kind==FirstPersonMove.Kind.Cut && at_>strike.active.x-.08f && Mathf.Cos(move.way*Mathf.Deg2Rad)>.3f;
        a.tuck=Mathf.MoveTowards(a.tuck,opens?1:0,dt*(opens?7:4));
        var pole=new Vector3(a.s*Mathf.Lerp(.55f,-.75f,a.tuck),-1,-.25f);
        arms.Lay(a,Shoulder(a,wrist),wrist,hand,pole,half,dt);
    }
    static Vector3 Shoulder(FirstPersonArms.Side a,Vector3 wrist)
    {
        var shoulder=new Vector3(ShoulderR.x*a.s,ShoulderR.y,ShoulderR.z);
        // The trunk turns into what its arms do.
        shoulder.z+=Mathf.Clamp((wrist.z-.42f)*.35f,-.03f,.10f);shoulder.x+=Mathf.Clamp(wrist.x*a.s<0?wrist.x*.25f:0,-.07f,.07f);
        shoulder.y+=Mathf.Clamp((wrist.y+.12f)*.22f,-.02f,.08f);
        return shoulder;
    }
    // Puts a weapon's copy so the place y along it is at grip.
    static void Pin(Copy c,Vector3 grip,Vector3 up,Vector3 front,float y)
    {
        var q=Quaternion.LookRotation(Vector3.ProjectOnPlane(front,up).normalized,up)*Quaternion.Inverse(Quaternion.LookRotation(c.grip.edge,Vector3.up));
        var real=q*c.grip.Lean;c.shown.localRotation=real;c.shown.localScale=Vector3.one;c.shown.localPosition=grip-real*c.grip.Real(c.grip.On(y));
    }
    // A shield stands in front of the fist that holds the bar on its back.
    static void PinShield(Copy c,Vector3 grip,Vector3 up,Vector3 front)
    {
        var seat=c.seat;var hold=Quaternion.LookRotation(Vector3.ProjectOnPlane(front,up).normalized,up);
        var q=hold*seat.turn;c.shown.localRotation=q;c.shown.localScale=Vector3.one;c.shown.localPosition=grip-q*seat.core+(seat.upright?Vector3.zero:hold*Vector3.forward*.05f);
    }
    float[] bar;
    float[] BarGrip()
    {
        if(bar!=null)return bar;
        FirstPersonArms.Handle(arms.Left,.0125f,4,out var at,out var line);
        return bar=arms.Closed(arms.Left,.0125f,at,line);
    }
    // A lantern hangs by its ring from the fist, plumb, and swings after it.
    FirstPersonMotion.Spring swing;Vector3 hung;
    void Hang(Copy c,Vector3 grip,float dt)
    {
        var plumb=Quaternion.Inverse(view.transform.rotation)*Vector3.up;
        var pull=(grip-hung)/Mathf.Max(dt,1e-3f);hung=grip;
        var side=view.transform.InverseTransformDirection(body?body.velocity:Vector3.zero);
        swing.Step(new Vector3(-Mathf.Clamp(pull.x+side.x*.25f,-2,2)*.20f,0,-Mathf.Clamp(pull.z+side.z*.25f,-2,2)*.16f),1.3f,.25f,dt);
        var up=(plumb-swing.at).normalized;var q=Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(.35f,0,1),up),up);
        c.shown.localRotation=q;c.shown.localScale=Vector3.one;c.shown.localPosition=grip-q*new Vector3(c.grip.core.x,c.grip.top-.016f,c.grip.core.z);
    }
    // What lies in an open hand is where it is in the body's hand: the same place on the palm.
    void Rest(Copy c,FirstPersonArms.Side a,int s,Quaternion hand,Vector3 wrist)
    {
        if(!c.source)return;
        var from=bodyHands.Turn(s);var into=Quaternion.Inverse(from);
        var at=into*(c.source.position-bodyHands.Fist(s));var turn=into*c.source.rotation;
        var frame=hand*Quaternion.LookRotation(a.fingers,a.back);
        FirstPersonArms.Handle(a,.012f,8,out var mid,out _);
        c.shown.localRotation=frame*turn;c.shown.localScale=Vector3.one*.92f;c.shown.localPosition=wrist+hand*(mid-a.wrist)+frame*at*.92f;
    }

    // ---- What is in the hands ---------------------------------------------------------------------------------------------------------
    // Asked for every frame, and most weapons have none: in the editor GetComponent leaves garbage each time it finds nothing.
    WeaponArts Arts=>combat && combat.TryGetComponent<WeaponArts>(out var a)?a:null;
    static void Unshadowed(Renderer[] parts){if(parts!=null)foreach(var r in parts)r.shadowCastingMode=ShadowCastingMode.Off;}
    void Equip(bool show)
    {
        var contact=combat?combat.Contact:null;
        var blade=combat && combat.Weapon && contact!=null?contact.Model:null;
        // What was in the hand goes down out of the picture before the next thing comes up. A blow does not wait for it.
        bool other_=main.source!=blade || !blade && main.shown;
        // Nor does it come up before it has been measured, which is done beside the game.
        bool waits=other_ && blade && combat.Attack==null && !Known(combat.Weapon,blade,1);
        bool lowering=other_ && main.shown && show && combat.Attack==null && (stow<1 || waits);
        if(lowering)
        {
            stow=Mathf.MoveTowards(stow,1,Time.deltaTime/.12f);
        }
        else if(waits)put=1;
        else if(other_)
        {
            stow=0;joinShown=0;Drop(main);main.source=blade;
            Held=combat?ViewHandlings.Of(combat):ViewHandlings.Fists;
            if(blade){Take(main,combat.Weapon,1);put=1;}
        }
        else if(stow>0){stow=0;put=Mathf.Max(put,.5f);}
        if(!other_ && combat && show){var now=ViewHandlings.Of(combat);if(now!=Held)Held=now;}
        var arts=Arts;
        var second=combat && combat.Weapon && combat.Weapon.paired && arts?arts.Twin:null;
        if(second && !second.gameObject.activeInHierarchy)second=null;
        // The other hand takes nothing new while it still helps the old weapon down.
        lowering|=waits;
        if(!lowering && (twin.source!=second || !second && twin.shown)){Drop(twin);twin.source=second;if(second){Take(twin,combat.Weapon,0);putOff=1;fresh=true;}}
        var other=contact!=null?contact.OffModel:null;
        if(!lowering && (off.source!=other || !other && off.shown) && (!other || Known(contact.OffItem,other,0))){Drop(off);off.source=other;if(other){Take(off,contact.OffItem,0);putOff=1;fresh=true;}}
        if(main.shown)main.shown.gameObject.SetActive(show);
        if(twin.shown)twin.shown.gameObject.SetActive(show && !OffAway);
        if(off.shown)off.shown.gameObject.SetActive(show && !OffAway);
        if(main.shown && main.grip!=null && main.source && !other_)
            bodyAt=main.source.InverseTransformPoint(bodyHands.Fist(1)).y;
    }
    bool Known(ItemDefinition item,Transform source,int hand)=>hand==1 && FistPiece(item)!="" || FirstPersonGrip.Ready(item,source,source.InverseTransformDirection(bodyHands.Fingers(hand)),ViewHandlings.Of(combat).most);
    void Take(Copy c,ItemDefinition item,int hand)
    {
        c.item=item;c.seat=GripSeat.Of(item);
        if(c==main && FistPiece(item)!="")return;
        bool light=c.source.GetComponent<LightSource>();
        if(light)LightSource.Display=true;
        try{c.shown=Instantiate(c.source,transform,false);}
        finally{if(light)LightSource.Display=false;}
        c.shown.name=c.source.name+" (own view)";
        c.parts=c.shown.GetComponentsInChildren<Renderer>(true);Unshadowed(c.parts);
        // Measured against the way the body's own knuckles face on it.
        var front=c.source.InverseTransformDirection(bodyHands.Fingers(hand));
        c.grip=FirstPersonGrip.Of(item,c.source,front,Held.most);
        c.grip.Slim(c.shown);
        if(!light)return;
        // This copy hangs a hand's breadth from its own flame, far closer than the body's does to the lamp that lights the room, so its
        // surfaces are darkened to read as wood and iron instead of white.
        foreach(var part in c.parts)
        {
            if(part is not MeshRenderer)continue;
            foreach(var m in part.materials)if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",m.GetColor("_BaseColor")*new Color(.52f,.42f,.34f,1));
        }
        c.flame=c.shown.GetComponent<LightSource>();
        if(c.flame)c.flame.carried=true;
    }
    Vector3 flameFrom;
    // A bow's string is drawn here as it is on the body, and a carried flame burns as it does there.
    void Cord()
    {
        if(main.shown && main.source && main.shown.TryGetComponent<LineRenderer>(out var shown) && main.source.TryGetComponent<LineRenderer>(out var cord))
        {
            shown.widthMultiplier=cord.widthMultiplier*Near*.30f;
            for(int i=0;i<shown.positionCount && i<cord.positionCount;i++)shown.SetPosition(i,i==1 && !Held.joined?Pulled(cord):cord.GetPosition(i));
        }
        Nock();
        if(off.flame)
        {
            bool lit=off.source && off.source.TryGetComponent<LightSource>(out var real) && real.Lit;
            off.flame.Set(lit);
            // It goes where the head goes, whatever moves that: the legs, the eye or the arm. A little of the way is left, so it leans back.
            var here=off.flame.Point;var went=here-flameFrom;flameFrom=here;
            off.flame.Feed(went.sqrMagnitude<1?went*.93f:default);
        }
    }
}
