using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A camera-relative crop of the same posed arms. No input, hit or item authority.
[DefaultExecutionOrder(11000)]
public sealed class FirstPersonViewModel : MonoBehaviour
{
    Camera view;
    Transform actor;
    CombatController combat;
    StarterAssets.FirstPersonController motor;
    CharacterController body;
    float moving;
    Transform[] source,proxy;
    // Bones that are neither the arm's own nor the hand's: the helpers that keep its joints full (JointFollow), and how each rides.
    int[] ride;JointFollow joints;
    Transform held,replica;
    // The second blade of a pair, in the off hand.
    Transform pair,pairCopy;Renderer[] pairParts;
    // A light carried in the off hand: the bearer's own view of it.
    Transform carried,lamp;
    Renderer[] lampParts;
    LightSource lampFlame;
    Mesh crop;
    readonly Arm[] sides=new Arm[2];
    LiveCharacterAnimation live;float schoolShown,lowered;
    Arm[] side;
    sealed class Arm
    {
        public Transform shoulder,elbow,wrist,index,middle,little;
        public Quaternion palmRotation,foreRotation,upperRotation;
        // top: where the upper arm starts when it keeps its own length from the elbow; upper: where the cut end of the skin goes.
        public Vector3 palm,fore,upper,top;
        public float sign;
        // What keeps this arm off the thing aimed at (KeepAim), in the view's own space.
        public Vector3 nudge;
    }
    SkinnedMeshRenderer arms;
    Renderer[] replicaParts;
    void OnEnable()=>RenderPipelineManager.beginCameraRendering+=ShowForOwner;
    void OnDisable()=>RenderPipelineManager.beginCameraRendering-=ShowForOwner;
    void ShowForOwner(ScriptableRenderContext context,Camera camera)
    {
        if(arms)arms.forceRenderingOff=camera!=view;
        if(replicaParts!=null)foreach(var r in replicaParts)if(r)r.forceRenderingOff=camera!=view;
        if(pairParts!=null)foreach(var r in pairParts)if(r)r.forceRenderingOff=camera!=view;
        if(lampParts!=null)foreach(var r in lampParts)if(r)r.forceRenderingOff=camera!=view;
    }
    // The body's own weapon casts the shadow (OwnView); this copy beside the eye would cast a second one.
    static void Unshadowed(Renderer[] parts){if(parts!=null)foreach(var r in parts)r.shadowCastingMode=ShadowCastingMode.Off;}
    public static void Ensure(Camera camera)
    {
        if(!camera || camera.transform.Find("FirstPersonViewModel"))return;
        var root=new GameObject("FirstPersonViewModel");
        root.transform.SetParent(camera.transform,false);
        root.AddComponent<FirstPersonViewModel>().view=camera;
    }
    bool Bind()
    {
        var player=view.GetComponentInParent<PlayerAttack>();
        if(!player)
            foreach(var p in FindObjectsByType<PlayerAttack>())if(p.playerCamera==view){player=p;break;}
        if(!player)return false;
        combat=player.GetComponent<CombatController>();
        motor=player.GetComponent<StarterAssets.FirstPersonController>();
        body=player.GetComponent<CharacterController>();
        actor=player.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        if(!actor || !combat)return false;
        var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
        source=skin.bones;
        proxy=new Transform[source.Length];
        var selected=new bool[source.Length];
        var a=actor.GetComponent<Animator>();
        var l=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var r=a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        sides[0]=new Arm{sign=-1,shoulder=l,elbow=a.GetBoneTransform(HumanBodyBones.LeftLowerArm),
            wrist=a.GetBoneTransform(HumanBodyBones.LeftHand),index=a.GetBoneTransform(HumanBodyBones.LeftIndexProximal),
            middle=a.GetBoneTransform(HumanBodyBones.LeftMiddleProximal),little=a.GetBoneTransform(HumanBodyBones.LeftLittleProximal)};
        sides[1]=new Arm{sign=1,shoulder=r,elbow=a.GetBoneTransform(HumanBodyBones.RightLowerArm),
            wrist=a.GetBoneTransform(HumanBodyBones.RightHand),index=a.GetBoneTransform(HumanBodyBones.RightIndexProximal),
            middle=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal),little=a.GetBoneTransform(HumanBodyBones.RightLittleProximal)};
        side=new Arm[source.Length];
        ride=new int[source.Length];joints=actor.GetComponent<JointFollow>();
        for(int i=0;i<source.Length;i++)
        {
            proxy[i]=new GameObject(source[i].name).transform;
            proxy[i].SetParent(transform,false);
            side[i]=source[i].IsChildOf(l)?sides[0]:source[i].IsChildOf(r)?sides[1]:null;
            selected[i]=side[i]!=null;
            // The shoulder's helper hangs from the collarbone but goes with the arm here; the view still ends below it.
            ride[i]=JointFollow.Rides(source[i].name);
            if(ride[i]==1 && source[i].name.EndsWith("ShoulderHelp"))ride[i]=Trail;
            if(ride[i]>0 && side[i]==null)side[i]=source[i].name.StartsWith("Left")?sides[0]:sides[1];
        }
        crop=Instantiate(skin.sharedMesh);
        var tris=crop.triangles;
        var weights=crop.boneWeights;
        // The view keeps every point with three tenths of its skin on the arm (the shoulder's helper counts half: it is half the
        // body's). What share such a point has on the torso's bones has nothing to follow here, since those copies stay at the
        // eye, so it goes with the shoulder's helper: the cut end trails off behind the view whole.
        int homeL=System.Array.FindIndex(source,b=>b.name=="LeftShoulderHelp"),homeR=System.Array.FindIndex(source,b=>b.name=="RightShoulderHelp");
        trails=homeL>=0 && homeR>=0;
        if(!trails){homeL=System.Array.IndexOf(source,l);homeR=System.Array.IndexOf(source,r);}
        var kept=new bool[weights.Length];
        for(int v=0;v<weights.Length;v++)
        {
            var w=weights[v];Arm on=null;float share=0;
            void Count(int b,float k)
            {
                if(k<=0 || side[b]==null)return;
                on??=side[b];share+=selected[b]?k:k*.5f;
            }
            Count(w.boneIndex0,w.weight0);Count(w.boneIndex1,w.weight1);Count(w.boneIndex2,w.weight2);Count(w.boneIndex3,w.weight3);
            kept[v]=share>=.3f;
            if(on==null)continue;
            int home=on==sides[0]?homeL:homeR;
            if(side[w.boneIndex0]==null)w.boneIndex0=home;
            if(side[w.boneIndex1]==null)w.boneIndex1=home;
            if(side[w.boneIndex2]==null)w.boneIndex2=home;
            if(side[w.boneIndex3]==null)w.boneIndex3=home;
            weights[v]=w;
        }
        // The rim of the cut goes behind the view altogether. A share of it left on the upper arm, which starts at the elbow now, kept
        // the opening in the picture whenever the elbow was up in front (a staff at rest, a greatsword's swing).
        if(trails)
        {
            var at=crop.vertices;var cut=new HashSet<Vector3>();
            for(int i=0;i<tris.Length;i+=3)
                if(!kept[tris[i]] || !kept[tris[i+1]] || !kept[tris[i+2]])for(int j=0;j<3;j++)cut.Add(at[tris[i+j]]);
            for(int v=0;v<weights.Length;v++)
            {
                if(!kept[v] || !cut.Contains(at[v]))continue;
                var w=weights[v];var on=side[w.boneIndex0]??side[w.boneIndex1]??side[w.boneIndex2]??side[w.boneIndex3];
                weights[v]=new BoneWeight{boneIndex0=on==sides[0]?homeL:homeR,weight0=1};
            }
        }
        crop.boneWeights=weights;
        var indices=new List<int>();
        for(int i=0;i<tris.Length;i+=3)
        {
            if(!kept[tris[i]] || !kept[tris[i+1]] || !kept[tris[i+2]])continue;
            indices.Add(tris[i]);indices.Add(tris[i+1]);indices.Add(tris[i+2]);
        }
        crop.SetTriangles(indices,0);
        arms=gameObject.AddComponent<SkinnedMeshRenderer>();
        arms.sharedMesh=crop;
        arms.bones=proxy;
        arms.sharedMaterial=skin.sharedMaterial;
        arms.updateWhenOffscreen=true;
        arms.shadowCastingMode=ShadowCastingMode.Off;
        return true;
    }
    const float Scale=.61f;
    // Room for half the arm's thickness beside a line that must stay clear.
    const float Clear=.055f;
    // The way the shoulder's helper rides: with the upper arm, but from behind the view.
    const int Trail=3;
    bool trails;
    float offFree,mainFree,offEngage,twoHeld,shieldUp;
    // Where a shield guard holds the shield hand in the view, as fractions of the view (x of its half width, y of its half
    // height) at a depth in metres: up and in toward the middle, so the raised shield is seen covering the lower left.
    public static Vector3 ShieldGuardAt=new(-.36f,-.36f,.55f);
    // ...and where a carried one is (it was held out where a torch is, at the end of a straight arm), and how far the forearm behind it
    // is brought up from under it, so the arm is seen bent at the elbow as the body's is.
    public static Vector3 ShieldCarryAt=new(-.52f,-.33f,.5f);
    public static float ShieldBend=.85f;
    // The way from that elbow back to the shoulder.
    public static Vector3 ShieldElbow=new(-.9f,.05f,-.4f);
    // Reframe only the owner's presentation bones. Use the knuckle plane rather
    // than assuming either mirrored wrist has a particular local roll axis.
    void Frame(Arm arm,Quaternion basis,float ready,float action,float fov,float run)
    {
        float s=arm.sign;
        // An arm carrying a light is held up where its bearer can see it, as the body holds it.
        float carry=s<0 && combat.Contact!=null?combat.Contact.Held:0;
        ready=Mathf.Max(ready,carry);
        // An empty off hand beside a one-handed weapon is not held up in the view (it was clamped into the lower corner,
        // a fist closed on nothing): it hangs and swings as the bare arm does, and comes up only for what it takes part in.
        if(s<0)ready=Mathf.Lerp(ready,ready*offEngage,offFree);
        else ready=Mathf.Lerp(ready,ready*offEngage,mainFree);
        var wrist=arm.wrist.position;
        var local=basis*(wrist-actor.position-Vector3.up*(1.23f-motor.EyeDrop));
        var current=actor.InverseTransformPoint(wrist);
        // Out of a fight the arms hang at the body's sides. They are placed against the body, not the camera,
        // so a level gaze does not see them and looking down does.
        // On the move each hand follows the body's own run cycle: it comes up into the lower view as it
        // swings forward and drops out again as it swings back.
        float swing=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.04f,.22f,current.z));
        // Placed as fractions of the view, so a narrow or wide field of view frames them the same.
        float edge=fov*view.aspect;
        // Body space is the camera with its pitch removed: x right, y up, z ahead, origin at the eye.
        var toView=Quaternion.Inverse(view.transform.rotation)*Quaternion.Euler(0,view.transform.eulerAngles.y,0);
        float idle=(1-ready)*(1-run);
        var hang=toView*new Vector3(s*.2f,-.56f,.13f);
        var pump=Vector3.Lerp(new Vector3(s*.7f*.42f*edge,-2f*.42f*fov,.42f),new Vector3(s*.5f*.52f*edge,-.72f*.52f*fov,.52f),swing);
        pump.x=Mathf.Min(Mathf.Abs(pump.x),pump.z*fov*view.aspect*.64f)*s;
        var relaxed=Vector3.Lerp(hang,pump,run);
        // The body's hand is shown at a reduced scale about a point low in the view; a school's gesture at a larger one
        // (schoolShown, below), so its sweep, rise or push is seen for what it is.
        var posed=new Vector3(local.x*Mathf.Lerp(.7f,.9f,schoolShown),local.y*Mathf.Lerp(.44f,.62f,schoolShown)-.045f,.31f+local.z*Mathf.Lerp(.5f,.7f,schoolShown));
        if(combat.Weapon && s<0)posed=Vector3.Lerp(relaxed,posed,Mathf.Max(action*.8f,carry));
        // A carried light sits low and to the side so its flame stays inside the view and out of the middle of it.
        // A staff in one hand stands close to the body's side; shown that close, its hand rested where a cast gathers it, and the
        // gathering and the release could not be seen.
        bool staff=s>0 && twoHeld<=0 && combat.Weapon && combat.Style && combat.Style.name=="MovesStaff";
        if(staff)posed.x*=Mathf.Lerp(1.3f,1,schoolShown);
        // A blow has more room than a guard (below), and is shown a little wider.
        float blow=s>0?action*(1-schoolShown):0;
        posed.x*=1+.24f*blow;
        float depth=Mathf.Clamp(posed.z,Mathf.Lerp(staff?.46f:Mathf.Lerp(.36f,.3f,blow),.3f,schoolShown),.74f);
        // A school's gesture is wider than a guard: held to a guard's frame, the hand sat still in the lower corner
        // while the body's swept, drew back or rose (a fifth of the body's path was seen, RigCheck.Nine). While a
        // school's arms are at work the frame opens: the hand may go out to nine tenths of the way to the side edge,
        // down out of the picture as it is drawn back behind the body, and up beside the aim (never over it: that is
        // kept clear by Aside), higher the further out to the side it is.
        float wide=schoolShown;
        // A blow has more room above and to the side than a guard: held to a guard's, the hand reached the edge halfway through a
        // wind-up and waited there while the body's still drew back, and so was ahead of it when the blow landed.
        float width=Mathf.Min(Mathf.Lerp(Mathf.Lerp(.29f,.42f,blow),.5f,wide),depth*fov*view.aspect*Mathf.Lerp(staff?.76f:.64f,.9f,wide));
        posed.x=Mathf.Clamp(posed.x,-width,width);
        float top=Mathf.Lerp(.19f,Mathf.Lerp(.19f,.62f,Mathf.Clamp01(Mathf.Abs(posed.x)/Mathf.Max(.01f,width))),Mathf.Max(wide,blow));
        posed.y=Mathf.Clamp(posed.y,-depth*fov*Mathf.Lerp(.64f,1.2f,wide),depth*fov*top);
        posed.z=depth;
        if(carry>0)
        {
            // A carried light is placed as a fraction of the view, not from the body: it stays put through a stride and frames
            // the same at any field of view. It is held far enough out that a torch's whole length fits below the top edge.
            // A lantern hangs below its fist, so that hand is higher than one gripping a torch below its flame.
            float reach=Mathf.Clamp(.3f/fov,.46f,.8f);
            bool hangs=combat.Contact.Carried==LightKind.Lantern;
            var grip=new Vector3(-(hangs?.5f:.56f)*reach*edge,(hangs?.12f:-.62f)*reach*fov,reach);
            if(combat.Contact.Shielding)grip=new Vector3(ShieldCarryAt.x*ShieldCarryAt.z*edge,ShieldCarryAt.y*ShieldCarryAt.z*fov,ShieldCarryAt.z);
            posed=Vector3.Lerp(posed,grip,carry);
        }
        // A shield guard (2026-12-21): the shield hand is brought up and in from where a carried shield is held, as the
        // body raises it.
        if(s<0 && shieldUp>0)
        {
            var guard=new Vector3(ShieldGuardAt.x*ShieldGuardAt.z*edge,ShieldGuardAt.y*ShieldGuardAt.z*fov,ShieldGuardAt.z);
            posed=Vector3.Lerp(posed,guard,shieldUp);ready=Mathf.Max(ready,shieldUp);
        }
        arm.palm=Vector3.Lerp(relaxed,posed,ready);
        // A weapon in both hands: its hands are a forearm's length apart along the shaft, so with the weapon hand low in
        // the picture the other was below the bottom edge and the eye saw one hand on a staff. The weapon hand is
        // carried higher for a two-handed hold, which leaves the shaft room below it for the second hand.
        if(s>0 && twoHeld>0)arm.palm.y=Mathf.Lerp(arm.palm.y,Mathf.Max(arm.palm.y,-.24f*fov*arm.palm.z),twoHeld*ready);
        var forward=arm.middle.position-wrist;
        var normal=Vector3.Cross(forward,arm.index.position-arm.little.position)*s;
        // Thumb up, palm turned in toward the body, fingers ahead: a runner's hand, not a raised open palm.
        // Hanging: fingers toward the ground, palm against the thigh.
        var rest=Quaternion.Slerp(toView*Quaternion.LookRotation(new Vector3(0,-1,.2f),new Vector3(-s,0,.12f)),
            Quaternion.LookRotation(new Vector3(-s*.16f,.32f,1),new Vector3(-s,.22f,-.1f)),run)
            *Quaternion.Inverse(Quaternion.LookRotation(forward,normal));
        float handMix=ready;
        // A free hand that comes up with the guard is turned as the body has it: left hanging, its wrist was bent square.
        if(combat.Weapon && s<0)handMix*=Mathf.Lerp(.21f,1,Mathf.Max(Mathf.Max(action,carry),Mathf.Max(shieldUp,offFree*offEngage)));
        arm.palmRotation=Quaternion.Slerp(rest,basis,handMix);
        // Both hands on one weapon, or a pair of blades: the off hand sits where the body has it, relative to the weapon hand.
        if(s<0 && WeaponHold.Joined(combat))
        {
            var lead=sides[1];
            arm.palmRotation=lead.palmRotation;
            arm.palm=lead.palm+lead.palmRotation*(wrist-lead.wrist.position)*Scale;
            // ...and the second hand closes up along the shaft as far as it must to stay inside the picture (never
            // nearer than a fist's width to the weapon hand): it stays on the shaft, which a clamp to the edge would not.
            var model=combat.Contact!=null?combat.Contact.Model:null;
            if(twoHeld>0 && model)
            {
                var between=arm.palm-lead.palm;
                var shaft=(lead.palmRotation*model.up).normalized;
                float along=Vector3.Dot(between,shaft),least=Mathf.Sign(along)*Mathf.Min(Mathf.Abs(along),.075f);
                float k=1;
                for(;k>0;k-=.05f)
                {
                    var at=lead.palm+between+shaft*((Mathf.Lerp(least,along,k))-along);
                    if(at.y>=-.66f*fov*at.z)break;
                }
                k=Mathf.Clamp01(k);
                arm.palm=lead.palm+between+shaft*((Mathf.Lerp(along,Mathf.Lerp(least,along,k),twoHeld))-along);
            }
        }
        // A braced shield (both hands on it): the shield is held up ahead, low and left of the middle of the view,
        // face to the front, and the weapon hand is pressed in beside the shield hand.
        if(combat.Braced && carried)
        {
            var shape=Shape(carried);
            // Centre at 45% of the way to the left edge and a third of the way down, 0.6 m out: the middle of the view stays clear.
            var aim=new Vector3(-.45f*.6f*edge,-.34f*.6f*fov,.6f);
            if(s<0)
            {
                arm.palmRotation=Quaternion.Slerp(arm.palmRotation,basis,ready);
                arm.palm=Vector3.Lerp(arm.palm,aim-arm.palmRotation*(shape.center-wrist)*Scale,ready);
            }
            else
            {
                var lead=sides[0];
                arm.palmRotation=lead.palmRotation;
                // Pressed beside the shield hand at the rim (the body's own offset, kept a fist's width clear so the two hands
                // never fold into one another).
                var on=lead.palm+lead.palmRotation*(wrist-lead.wrist.position)*Scale;
                on.x=Mathf.Clamp(on.x,lead.palm.x+.11f,lead.palm.x+.16f);on.y=Mathf.Clamp(on.y,lead.palm.y-.02f,lead.palm.y+.06f);
                arm.palm=Vector3.Lerp(arm.palm,on,ready);
            }
        }
        arm.palm+=arm.nudge;
        var limb=wrist-arm.elbow.position;
        // Forearm direction, elbow to wrist: raised into a guard when ready, hanging when not, carried when running.
        Vector3 lift=Vector3.Slerp(Vector3.Slerp(toView*new Vector3(0,-1,.1f),new Vector3(-s*.3f,.42f,.9f),run),new Vector3(-s*.47f,.72f,.92f),ready).normalized;
        // In a two-handed hold the weapon arm comes in from the side, not up from below: its forearm would otherwise lie
        // across the shaft under the hand and cover the second hand.
        if(s>0 && twoHeld>0)lift=Vector3.Slerp(lift,new Vector3(-s*.86f,.3f,.72f).normalized,twoHeld*ready);
        // A hand with a weapon in it is met by its forearm the way the body's is (WeaponHold.Meet keeps that wrist straight):
        // laid along the fixed line above, the hand was turned 20 to 60 degrees off its own forearm. The same for the off hand and
        // what it carries. The forearm still never comes down into the picture from high above, nor points out of the lens.
        float own=.28f*action;
        if(s>0?combat.Weapon:combat.Contact!=null && combat.Contact.OffModel || WeaponHold.Joined(combat))own=Mathf.Max(own,.85f*ready);
        lift=Vector3.Slerp(lift,(basis*limb).normalized,own);
        if(s<0 && combat.Contact!=null && combat.Contact.Shielding)lift=Vector3.Slerp(lift,new Vector3(.3f,.88f,.36f).normalized,ShieldBend*ready);
        // Beside a raised shield the body draws the other elbow up and back, right in front of the lens: there it is kept below the hand.
        float low=s>0 && combat.Attack==null && combat.Contact!=null && combat.Contact.Shielding?1:0;
        lowered=Mathf.MoveTowards(lowered,low,s>0?Time.deltaTime*6:0);
        lift=new Vector3(lift.x,Mathf.Max(lift.y,Mathf.Lerp(-1.1f,Mathf.Lerp(-.3f,.42f,s>0?lowered:0),ready)),Mathf.Max(lift.z,Mathf.Lerp(-1,.1f,ready))).normalized;
        // The lens cuts off whatever comes nearer than its near plane (0.2 m), and a forearm laid as the body's is could bring the
        // elbow there in the middle of the picture: a hollow arm. The elbow is kept beyond it.
        float near=view.nearClipPlane,len=limb.magnitude*Scale,deep=(arm.palm.z-near-Clear)/len;
        if(lift.z>deep && ready>0)
        {
            var flat=new Vector2(lift.x,lift.y);if(flat.sqrMagnitude<1e-4f)flat=new Vector2(-s*.47f,.72f);
            float z=Mathf.Clamp(deep,-.6f,1);flat=flat.normalized*Mathf.Sqrt(1-z*z);
            lift=Vector3.Slerp(lift,new Vector3(flat.x,flat.y,z),ready).normalized;
        }
        arm.fore=arm.palm-lift*len;
        arm.foreRotation=Quaternion.FromToRotation(arm.palmRotation*limb,lift)*arm.palmRotation;
        var upper=arm.elbow.position-arm.shoulder.position;
        var back=new Vector3(s*.43f,-.32f,-1).normalized;
        // ...and an upper arm that starts inside the picture leaves it by the bottom before it reaches the near plane.
        float down=arm.fore.y+near*fov+Clear,aside=near*edge+Clear-s*arm.fore.x;
        float seen=trails?Mathf.SmoothStep(0,1,Mathf.Min(down,aside)/.06f)*(1-idle):0;
        if(seen>0)back=Vector3.Slerp(back,new Vector3(s*.2f,-Mathf.Max(.32f,down/Mathf.Max(.02f,arm.fore.z-near-Clear*.8f)),-1).normalized,seen);
        float shielded=s<0 && combat.Contact!=null && combat.Contact.Shielding?ready:0;
        if(shielded>0)back=Vector3.Slerp(back,ShieldElbow.normalized,shielded);
        // The mesh ends at the shoulder. Keep that opening behind the near plane
        // even at maximum extension, without displacing the grip or finger bones.
        arm.upper=new Vector3(arm.fore.x+s*.135f,Mathf.Min(-.38f,arm.fore.y-.155f),-.135f);
        arm.upper=Vector3.Lerp(arm.upper,new Vector3(arm.fore.x+s*.08f,-.6f,near+Clear),seen);
        if(shielded>0)
        {
            // ...from behind the shield it leaves by the side of the picture.
            var way=ShieldElbow.normalized;float off=Mathf.Max(.12f,(arm.fore.x+arm.fore.z*edge+.12f)/Mathf.Max(.2f,-way.x+way.z*edge));
            arm.upper=Vector3.Lerp(arm.upper,arm.fore+way*off,shielded);
        }
        // Hanging, the upper arm runs from a shoulder beside the neck down to the elbow.
        var socket=toView*new Vector3(s*.21f,-.2f,-.16f);
        arm.upper=Vector3.Lerp(arm.upper,socket,idle);
        arm.upperRotation=Quaternion.FromToRotation(arm.foreRotation*upper,Vector3.Slerp(-back,(arm.fore-socket).normalized,idle))*arm.foreRotation;
        // The upper arm keeps its own length from the elbow, so the elbow is whole however far it bends. Drawn out all the way to
        // the shoulder behind the view, its skin tore into points at the crook as soon as the forearm followed the hand. A hanging arm
        // is straight and seen down its whole length: that one is drawn out as before.
        arm.top=trails?Vector3.Lerp(arm.fore-arm.upperRotation*upper*Scale,arm.upper,idle):arm.upper;
    }
    // How far an arm must move, across the view, for its forearm, hand and fingers to leave the aim clear: a cone
    // about the view's axis, aim wide at a metre. Things in the middle are sent down and to their own side of it (the
    // push is taken from a point above the middle), so a hand passing under the aim is not thrown over it.
    Vector3 Aside(Arm arm,float aim)
    {
        float worst=0;Vector3 way=Vector3.zero;
        void Try(Vector3 q,float radius)
        {
            if(q.z<.05f)return;
            var flat=new Vector2(q.x,q.y);
            float need=aim*q.z+radius-flat.magnitude;
            if(need<=worst)return;
            var from=flat-new Vector2(0,aim*q.z*.8f);
            if(from.sqrMagnitude<1e-8f)from=Vector2.down;
            worst=need;way=from.normalized;
        }
        for(int i=0;i<=5;i++)Try(Vector3.Lerp(arm.fore,arm.palm,i/5f),.046f*Scale);
        Try(arm.palm,.04f*Scale);
        // Every bone of the hand, where Follow will put it.
        for(int i=0;i<source.Length;i++)
            if(side[i]==arm && ride[i]==0 && source[i] && source[i]!=arm.shoulder && source[i]!=arm.elbow && source[i]!=arm.wrist)
                Try(arm.palm+arm.palmRotation*(source[i].position-arm.wrist.position)*Scale,.02f*Scale);
        return worst<=0?Vector3.zero:(Vector3)(way*worst*1.08f);
    }
    static Bounds Shape(Transform model)
    {
        var parts=model.GetComponentsInChildren<Renderer>();
        if(parts.Length==0)return new Bounds(model.position,Vector3.zero);
        var b=parts[0].bounds;foreach(var r in parts)b.Encapsulate(r.bounds);
        return b;
    }
    void Follow(Transform src,Transform dst,Arm arm,int rides=0)
    {
        if(arm==null)return;
        if(rides==1 || rides==Trail)
        {
            dst.localPosition=(rides==Trail?arm.upper:arm.top)+arm.upperRotation*(src.position-arm.shoulder.position)*Scale;
            dst.localRotation=arm.upperRotation*src.rotation;
        }
        else if(rides==2)
        {
            // Half way between the two bones as they stand here, which is not how they stand on the body.
            Quaternion near=arm.upperRotation*arm.shoulder.rotation,far=arm.foreRotation*arm.elbow.rotation;
            dst.localPosition=arm.fore;
            dst.localRotation=joints?joints.Between(src,near,far):Quaternion.Slerp(near,far,.5f);
        }
        else if(src==arm.shoulder)
        {
            dst.localPosition=arm.top;
            dst.localRotation=arm.upperRotation*src.rotation;
        }
        else if(src==arm.elbow)
        {
            dst.localPosition=arm.fore;
            dst.localRotation=arm.foreRotation*src.rotation;
        }
        else
        {
            dst.localPosition=arm.palm+arm.palmRotation*(src.position-arm.wrist.position)*Scale;
            dst.localRotation=arm.palmRotation*src.rotation;
        }
        dst.localScale=src.lossyScale*Scale;
    }
    void LateUpdate()
    {
        if(!view || (!arms && !Bind()))return;
        bool show=combat && motor && combat.Phase!=CombatPhase.Disabled;
        arms.enabled=show;
        var blade=combat && combat.Weapon?combat.Contact.Model:null;
        if(held!=blade || (!blade && replica))
        {
            if(replica)Destroy(replica.gameObject);
            held=blade;
            replica=blade?Instantiate(blade,transform,false):null;
            replicaParts=replica?replica.GetComponentsInChildren<Renderer>():null;Unshadowed(replicaParts);
        }
        var light=combat && combat.Contact!=null?combat.Contact.OffModel:null;
        if(carried!=light || (!light && lamp))
        {
            if(lamp)Destroy(lamp.gameObject);
            carried=light;lamp=null;lampParts=null;lampFlame=null;
            if(light)
            {
                LightSource.Display=true;
                try{lamp=Instantiate(light,transform,false);}
                finally{LightSource.Display=false;}
                lampParts=lamp.GetComponentsInChildren<Renderer>(true);Unshadowed(lampParts);
                // This copy hangs a hand's breadth from its own flame, far closer than the body's does to the lamp that
                // lights the room, so its surfaces are darkened to read as wood and iron instead of white.
                foreach(var part in lampParts)
                {
                    if(part is not MeshRenderer || !lamp.GetComponent<LightSource>())continue;
                    foreach(var m in part.materials)
                        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",m.GetColor("_BaseColor")*new Color(.12f,.12f,.12f,1));
                }
                lampFlame=lamp.GetComponent<LightSource>();
                if(lampFlame)lampFlame.carried=true;
            }
        }
        if(lamp)lamp.gameObject.SetActive(show);
        if(replica)replica.gameObject.SetActive(show);
        var twin=combat && combat.Weapon && combat.Weapon.paired && WeaponArts.Of(combat)?WeaponArts.Of(combat).Twin:null;
        if(twin && !twin.gameObject.activeInHierarchy)twin=null;
        if(pair!=twin || (!twin && pairCopy))
        {
            if(pairCopy)Destroy(pairCopy.gameObject);
            pair=twin;
            pairCopy=twin?Instantiate(twin,transform,false):null;
            pairParts=pairCopy?pairCopy.GetComponentsInChildren<Renderer>():null;Unshadowed(pairParts);
        }
        if(pairCopy)pairCopy.gameObject.SetActive(show);
        if(!show)return;
        float action=combat.Attack==null?0:Mathf.SmoothStep(0,1,combat.Progress/.37f)*Mathf.SmoothStep(0,1,(1-combat.Progress)/.31f);
        float pitch=Mathf.Clamp(combat.Pitch,-38,54)*action;
        var basis=Quaternion.Euler(-pitch,0,0)*Quaternion.Inverse(actor.rotation);
        float fov=Mathf.Tan(view.fieldOfView*Mathf.Deg2Rad*.5f);
        float pace=body?Vector3.ProjectOnPlane(body.velocity,Vector3.up).magnitude:0;
        moving=Mathf.Lerp(moving,Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.2f,4.6f,pace)),1-Mathf.Exp(-8*Time.deltaTime));
        offFree=Mathf.MoveTowards(offFree,DungeonGait.FreeOffHand(combat)?1:0,Time.deltaTime*6);
        twoHeld=Mathf.MoveTowards(twoHeld,combat.Weapon && combat.HeldTwoHanded && WeaponHold.Joined(combat)?1:0,Time.deltaTime*4);
        mainFree=Mathf.MoveTowards(mainFree,DungeonGait.FreeMainHand(combat)?1:0,Time.deltaTime*6);
        float taking=Mathf.Max(action,combat.Guarding?1:0);
        var gesture=combat.CastGesture;
        if(gesture.Weight>0 && (gesture.Style==CastPose.Kind.Hand || gesture.Style==CastPose.Kind.Both))taking=Mathf.Max(taking,gesture.Weight);
        offEngage=Mathf.Lerp(offEngage,taking,1-Mathf.Exp(-14*Time.deltaTime));
        shieldUp=Mathf.MoveTowards(shieldUp,combat.ShieldGuarding?1:0,Time.deltaTime*9);
        // How much of a school's arm gesture the body is making (CastSchoolArms): the frame opens and closes with the
        // gesture itself, so the hand in the view moves only while the body's does.
        if(!live && actor)live=actor.GetComponentInParent<LiveCharacterAnimation>()??actor.GetComponentInChildren<LiveCharacterAnimation>();
        var school=live && live.Gait!=null?live.Gait.SchoolArms:null;
        // Eased, but less than fully: fully eased, the hand hurried halfway home while the body's was going slowly.
        {float w=school!=null?Mathf.Clamp01(school.Weight):0;schoolShown=Mathf.Lerp(w,Mathf.SmoothStep(0,1,w),.7f);}
        // The weapon hand first: an off hand on the same weapon is placed from it.
        // A braced shield is led by the shield hand instead.
        bool braced=combat.Braced && carried;
        int first=braced?0:1;
        // What moved an arm aside last frame is let go slowly, and this frame's need is added to it: the arm leaves the
        // aim smoothly and by the side it was already on (worked out afresh each frame, it jerked as the nearest part
        // of the arm changed).
        float let=Mathf.Exp(-5*Time.deltaTime);
        sides[0].nudge*=let;sides[1].nudge*=let;
        if(RigTuning.Live.viewAim<=0)sides[0].nudge=sides[1].nudge=Vector3.zero;
        Frame(sides[first],basis,combat.Blend,action,fov,moving);Frame(sides[1-first],basis,combat.Blend,action,fov,moving);
        // The hands and forearms are kept off the thing aimed at (the middle of the view): a two-handed swing carried
        // the forearm across it for a third of the strike. The arm that would cover it is moved aside as a whole, and
        // with it the other hand when both are on one weapon or shield, so no hold is opened.
        float aim=RigTuning.Live.viewAim*2*fov;
        if(aim>0)
        {
            bool together=braced || WeaponHold.Joined(combat);
            for(int pass=0;pass<6;pass++)
            {
                var a=Aside(sides[first],aim);var b=Aside(sides[1-first],aim);
                if(a.sqrMagnitude<1e-10f && b.sqrMagnitude<1e-10f)break;
                if(together)sides[first].nudge+=a.sqrMagnitude>=b.sqrMagnitude?a:b;
                else{sides[first].nudge+=a;sides[1-first].nudge+=b;}
                Frame(sides[first],basis,combat.Blend,action,fov,moving);Frame(sides[1-first],basis,combat.Blend,action,fov,moving);
            }
        }
        for(int i=0;i<proxy.Length;i++)Follow(source[i],proxy[i],side[i],ride[i]);
        if(replica)
        {
            Follow(held,replica,sides[1]);
            // A bow's string is drawn here as it is on the body.
            if(replica.TryGetComponent<LineRenderer>(out var shown) && held.TryGetComponent<LineRenderer>(out var cord))
                for(int i=0;i<shown.positionCount && i<cord.positionCount;i++)shown.SetPosition(i,cord.GetPosition(i));
        }
        if(pairCopy)Follow(pair,pairCopy,sides[0]);
        if(lamp)
        {
            Follow(carried,lamp,sides[0]);
            if(lampFlame)
            {
                var real=carried.GetComponent<LightSource>();
                lampFlame.Set(real && real.Lit);
                lampFlame.Feed();
            }
        }
    }
    void OnDestroy(){if(crop)Destroy(crop);}
}
