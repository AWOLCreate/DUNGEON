using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class MeleeContact
{
    readonly Transform owner,chest,left,right,hip,back,shoulder,leftFoot,rightFoot;
    readonly HashSet<Health> victims=new();
    readonly Collider[] overlaps=new Collider[64];
    readonly RaycastHit[] walls=new RaycastHit[32];
    readonly Vector3[] last=new Vector3[16];
    readonly Vector3[] pathPoints=new Vector3[96];
    int pathCount;
    TrailRenderer ribbon;
    public void EndTrail(){if(ribbon)ribbon.emitting=false;}
    bool tracking,stowed;
    ItemDefinition equipped;
    Renderer[] renderers;
    // Something drawn on the held model after it was taken up (a bow's string), hidden from its bearer's own view with the rest of it.
    public void Draws(Renderer added){if(added && renderers!=null && System.Array.IndexOf(renderers,added)<0){System.Array.Resize(ref renderers,renderers.Length+1);renderers[^1]=added;}}
    public void HideForCamera(bool hidden)
    {
        if(renderers!=null)foreach(var r in renderers)OwnView.Hide(r,hidden);
        // The bearer sees their own copy of a carried light in their first-person hand, not the body's.
        if(offRenderers!=null)foreach(var r in offRenderers)OwnView.Hide(r,hidden,!lights);
        // The second blade of a pair, like the first.
        if(OffBlade!=twinOf){twinOf=OffBlade;twinRenderers=OffBlade?OffBlade.GetComponentsInChildren<Renderer>(true):null;}
        if(twinRenderers!=null)foreach(var r in twinRenderers)OwnView.Hide(r,hidden);
    }
    Transform twinOf;Renderer[] twinRenderers;
    float radius;
    int samples;
    public Transform Model { get; private set; }
    public int Count=>victims.Count;
    // Region of the last creature touched, and how far along the blade (0 hilt, 1 tip) the touch was.
    public BodyPart Part {get;private set;}
    public float Fraction {get;private set;}=1;
    public bool Struck(Health target)=>victims.Contains(target);
    // What a blow lands with: the weapon in the main hand, or the same one worn on the left fist. Nothing for a bare limb.
    Transform Arm(AttackDefinition move)=>move.source==StrikeSource.Equipped?Model:
        move.source==StrikeSource.LeftHand && WornOn(true) && equipped.conduit==ConduitKind.None?OtherFist:null;
    public bool Armed(AttackDefinition move)=>move!=null && (move.source==StrikeSource.Equipped || Arm(move));
    Vector3 Where(AttackDefinition move,ItemDefinition weapon,int i,int of)
    {
        var arm=Arm(move);
        if(arm)return arm.TransformPoint(GripSeat.Edge(weapon,Mathf.Lerp(weapon.sweepStart,weapon.sweepEnd,of>1?i/(float)(of-1):1)));
        // The second blade of a pair strikes with its own point, not with the fist that holds it.
        if(move.source==StrikeSource.LeftHand && OffBlade && weapon && weapon.paired)return OffBlade.TransformPoint(GripSeat.Edge(weapon,weapon.sweepEnd));
        var hand=move.source==StrikeSource.LeftHand?left:right;
        return move.source==StrikeSource.RightShoulder?shoulder.position:
            move.source==StrikeSource.LeftFoot?leftFoot.position:
            move.source==StrikeSource.RightFoot?rightFoot.position:
            hand.TransformPoint(new Vector3(hand==left?.015f:-.015f,.101f,0));
    }
    // Where the striking volume is right now, hilt to tip, without sweeping anything.
    public int Points(AttackDefinition move,ItemDefinition weapon,Vector3[] buffer)
    {
        bool blade=Armed(move);
        if(blade && (!Model||!weapon||stowed))return 0;
        int n=blade?2:1;
        for(int i=0;i<n;i++)buffer[i]=Where(move,weapon,i,n);
        return n;
    }
    // The blade's effective reach in the grip it is held in (EquipmentStats: item reach x the grip profile's reach, R9.10).
    CombatController wielder;
    float Reach(ItemDefinition weapon)
    {
        if(!wielder && owner)wielder=owner.GetComponent<CombatController>();
        return wielder && wielder.Held.item==weapon?wielder.Held.reach:weapon.reach;
    }
    public MeleeContact(Animator a,Transform owner)
    {
        this.owner=owner;
        Transform Socket(string name,HumanBodyBones id)
        {
            var t=new GameObject(name).transform;
            var parent=a.GetBoneTransform(id);
            t.SetParent(parent,false);
            t.localScale=Vector3.one/Mathf.Abs(parent.lossyScale.x);
            return t;
        }
        chest=a.GetBoneTransform(HumanBodyBones.Chest);
        shoulder=a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        leftFoot=a.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot=a.GetBoneTransform(HumanBodyBones.RightFoot);
        left=Socket("LeftGrip",HumanBodyBones.LeftHand);
        right=Socket("RightGrip",HumanBodyBones.RightHand);
        hip=Socket("HipCarry",HumanBodyBones.Hips);
        back=Socket("BackCarry",HumanBodyBones.Chest);
    }
    // Set by whatever puts a second weapon in the other hand (WeaponArts).
    public Transform OffBlade;
    public Transform OffModel {get;private set;}
    public ItemDefinition OffItem=>off;
    ItemDefinition off;
    LightSource offLight;
    Renderer[] offRenderers;
    // A carried light's own frame would throw its shadow over the whole room from beside the flame.
    bool lights;
    // What the other hand carries: a light. It is a model in the hand and nothing more; it never strikes.
    // Carrying poses for the off arm, authored in Blender (Art/PhaseIX/Hands/DungeonHands.blend, actions AN_HoldTorch and
    // AN_HoldLantern) and exported as local rotations. The arm rises into the pose when a light is equipped and sinks out of
    // it when the light is put away; a strike loosens it so the blow still shows.
    static Dictionary<string,List<(string bone,Quaternion local)>> holds;
    readonly Dictionary<string,Transform> arm=new();
    List<(string bone,Quaternion local)> hold;
    public float Held { get; private set; }
    public LightKind Carried=>off?off.light:LightKind.None;
    // A shield is in the off hand: not a light, nor a symbol or another small conduit, which are held by their stems.
    public bool Shielding=>OffModel && off && off.light==LightKind.None && off.category==ItemKind.Armor && off.conduit==ConduitKind.None;
    static void Holds()
    {
        holds=new();
        var text=Resources.Load<TextAsset>("DungeonHold");
        if(!text)return;
        foreach(var line in text.text.Split('\n'))
        {
            var w=line.Trim().Split(' ');
            if(w.Length<6)continue;
            var c=System.Globalization.CultureInfo.InvariantCulture;
            if(!holds.TryGetValue(w[0],out var list))holds[w[0]]=list=new();
            list.Add((w[1],new Quaternion(float.Parse(w[2],c),float.Parse(w[3],c),float.Parse(w[4],c),float.Parse(w[5],c))));
        }
    }
    void Carry(bool striking)
    {
        if(holds==null)Holds();
        List<(string bone,Quaternion local)> want=null;
        if(OffModel && off)holds.TryGetValue(off.light==LightKind.Lantern?"HoldLantern":"HoldTorch",out want);
        if(want!=null)hold=want;
        Held=Mathf.MoveTowards(Held,want==null?0:striking?.45f:1,Time.deltaTime*(want==null?4:5));
        if(hold==null || Held<=0)return;
        float ease=Held*Held*(3-2*Held);
        foreach(var (bone,local) in hold)
        {
            if(bone=="LeftShoulder")continue;
            if(!arm.TryGetValue(bone,out var t))
            {
                // The body's own arm: the chain the off hand hangs from. A search from the owner met the first-person
                // view's arms first whenever they were active, and the pose then never reached the body.
                var root=left;
                for(int up=0;up<3 && root.parent;up++)root=root.parent;
                foreach(var x in root.GetComponentsInChildren<Transform>(true))if(x.name==bone){t=x;break;}
                arm[bone]=t;
            }
            if(t)t.localRotation=Quaternion.Slerp(t.localRotation,local,ease);
        }
    }
    public void AttachOff(ItemDefinition item)
    {
        if(off==item)return;
        if(OffModel){OffModel.gameObject.SetActive(false);UnityEngine.Object.Destroy(OffModel.gameObject);OffModel=null;}
        off=item;offRenderers=null;strapSet=false;
        if(!item || !item.equippedModel)return;
        OffModel=UnityEngine.Object.Instantiate(item.equippedModel,left,false).transform;
        offLight=OffModel.GetComponent<LightSource>();
        if(offLight)offLight.carried=true;
        offRenderers=OffModel.GetComponentsInChildren<Renderer>(true);lights=OffModel.GetComponentInChildren<LightSource>(true);
        // Mirrored across the body from the weapon hand.
        GripSeat.Sit(OffModel,item,true,GripSeat.Left(item));
    }
    // A carried flame is kept upright by the wrist whatever the arm is doing: a torch leans a little the way its bearer faces,
    // a lantern hangs. Called once the bones have their pose for this frame.
    public void Steady(bool striking=false)
    {
        Carry(striking);
        PlaceStowed();
        if(Shielding)
        {
            var target=Strapped(left,off,owner,out float hung);
            float k=1-Mathf.Exp(-14*Time.deltaTime);
            strap=strapSet?Quaternion.Slerp(strap,target,k):target;strapHung=strapSet?Mathf.Lerp(strapHung,hung,k):hung;strapSet=true;
            // Held out from the body, further when it hangs on the arm; the hand takes it there by its handle.
            var at=left.TransformPoint(new Vector3(-off.gripOffset.x,off.gripOffset.y,off.gripOffset.z))+strap*Vector3.forward*(.05f+.03f*strapHung);
            GripSeat.Set(OffModel,off,at,strap);
            WeaponHold.Bear(owner,OffModel,off,at,strap);
        }
        else if(OffModel && off)WeaponHold.OpenLeft(owner.GetComponent<CombatController>(),off);
        // Only a flame is kept upright; a symbol turns with the hand that holds it.
        if(!OffModel || !off || off.light==LightKind.None)return;
        var lean=off.light==LightKind.Lantern?Vector3.up:(Vector3.up+owner.forward*.22f).normalized;
        var upright=Quaternion.LookRotation(Vector3.ProjectOnPlane(owner.forward,lean).normalized,lean);
        // Some of the hand's own motion is kept, so a swing still shows in the flame.
        OffModel.rotation=Quaternion.Slerp(left.rotation*Quaternion.Euler(off.gripEuler.x,-off.gripEuler.y,-off.gripEuler.z),upright,off.light==LightKind.Lantern?.92f:.8f);
        OffModel.position=left.TransformPoint(new Vector3(-off.gripOffset.x,off.gripOffset.y,off.gripOffset.z));
        if(offLight)offLight.Feed();
    }
    // A shield is strapped to the forearm and stays upright on it (gear audit): held up, ready or on guard, it is as the
    // hand holds it; once the hand turns it past upright (the arm hanging, or swung across the body in a strike) it hangs
    // upright on the arm instead, its face out to the left and forward, rather than lying flat like a tray or cutting
    // through the thigh. Also used by GearPreview's figure.
    Quaternion strap;bool strapSet;float strapHung;
    public static Quaternion Strapped(Transform hand,ItemDefinition item,Transform owner)=>Strapped(hand,item,owner,out _);
    public static Quaternion Strapped(Transform hand,ItemDefinition item,Transform owner,out float hung)
    {
        var held=hand.rotation*Quaternion.Euler(item.gripEuler.x,-item.gripEuler.y,-item.gripEuler.z)*Quaternion.Euler(0,item.gripRoll,0);
        var carry=Quaternion.LookRotation(Vector3.Slerp(owner.forward,-owner.right,.55f),Vector3.up);
        float keep=Mathf.InverseLerp(.55f,.85f,Vector3.Dot(held*Vector3.up,Vector3.up));
        hung=1-keep;
        return Quaternion.Slerp(carry,held,keep);
    }
    // Section 8: the item a grip switch put away is carried at its stow point (Stows.Point: the hip opposite the sheath,
    // across the back, or at the belt): carried and seen, never held.
    // Its lights are out and its colliders off; it never strikes, blocks or casts.
    public Transform StowedModel {get;private set;}
    ItemDefinition stowedItem;
    public void Stow(ItemDefinition item)
    {
        if(stowedItem==item && (StowedModel || !item))return;
        if(StowedModel){StowedModel.gameObject.SetActive(false);UnityEngine.Object.Destroy(StowedModel.gameObject);StowedModel=null;}
        stowedItem=item;
        if(!item || !item.equippedModel)return;
        StowedModel=UnityEngine.Object.Instantiate(item.equippedModel,hip,false).transform;
        StowedModel.name=item.equippedModel.name+" (stowed)";
        Place(StowedModel,item,false);
        foreach(var l in StowedModel.GetComponentsInChildren<Light>(true))l.enabled=false;
        foreach(var s in StowedModel.GetComponentsInChildren<LightSource>(true))s.enabled=false;
        foreach(var c in StowedModel.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(var p in StowedModel.GetComponentsInChildren<ParticleSystem>(true))p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    // Each frame after the pose: put-away gear follows the body at its stow point (StowSeat).
    void PlaceStowed()
    {
        if(StowedModel && stowedItem)Place(StowedModel,stowedItem,false);
        if(Model && stowed && equipped)Place(Model,equipped,true);
        Fists();
    }
    public static string StowName(ItemDefinition item)=>Stows.Point(item) switch{StowPoint.Back=>"back",StowPoint.Belt=>"belt",_=>"hip"};
    void Place(Transform m,ItemDefinition item,bool mainSide)
    {
        if(m && item)StowSeat.Put(m,item,mainSide?1:-1,owner,hip,back);
    }
    public void Attach(ItemDefinition item,bool sheathed)
    {
        if(equipped==item && stowed==sheathed)return;
        EndTrail();
        stowed=sheathed;
        if(equipped!=item)
        {
            if(Model){Model.gameObject.SetActive(false);UnityEngine.Object.Destroy(Model.gameObject);}
            equipped=item;
            Model=item?UnityEngine.Object.Instantiate(item.equippedModel,right,false).transform:null;
            renderers=Model?Model.GetComponentsInChildren<Renderer>():null;
            if(OtherFist){OtherFist.gameObject.SetActive(false);UnityEngine.Object.Destroy(OtherFist.gameObject);OtherFist=null;}
            if(item && item.equippedLeft)
            {
                OtherFist=UnityEngine.Object.Instantiate(item.equippedLeft,left,false).transform;
                foreach(var r in OtherFist.GetComponentsInChildren<Renderer>(true))Draws(r);
            }
        }
        if(!Model)return;
        if(sheathed){Place(Model,item,true);Fists();return;}
        Model.SetParent(right,false);
        GripSeat.Sit(Model,item,false,GripSeat.Right(item));
        Fists();
    }
    // What is worn on the fist is worn on the other one too, for as long as that hand holds nothing of its own. Put away, the two
    // hang one at each side of the belt.
    public Transform OtherFist {get;private set;}
    // Which hands a weapon is worn on now: these are closed into the fist it was made round (DungeonGait).
    public bool WornOn(bool leftHand)=>equipped && equipped.equippedLeft && !stowed && (leftHand?OtherFist && !off:Model);
    // Whether a hand is closed round the handle of something now.
    public bool Grips(bool leftHand,bool both)=>leftHand?OffModel || OffBlade || both && Model && !stowed:Model && !stowed && !(equipped && equipped.equippedLeft);
    void Fists()
    {
        if(!OtherFist || !equipped)return;
        bool shown=!off && !(stowed && StowedModel);
        if(OtherFist.gameObject.activeSelf!=shown)OtherFist.gameObject.SetActive(shown);
        if(!shown)return;
        if(stowed){Place(OtherFist,equipped,false);return;}
        if(OtherFist.parent!=left){OtherFist.SetParent(left,false);OtherFist.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);}
    }
    public void Reset(){EndTrail();surface=false;Reason="No overlap";victims.Clear();tracking=false;samples=pathCount=0;}
    public void Sample(AttackDefinition move,ItemDefinition weapon,bool active,Action<Health,Vector3> hit)
    {
        bool blade=Armed(move);
        if(blade && (!Model||!weapon||stowed))return;
        var edge=blade?Arm(move):null;
        if(blade && pathCount<pathPoints.Length)
            pathPoints[pathCount++]=edge.TransformPoint(GripSeat.Edge(weapon,weapon.sweepEnd));
        if(!active){EndTrail();tracking=false;return;}
        if(blade && AudioCuePlayer.Enabled(3) && FxBlade.On(edge,weapon) is FxBlade arc)arc.Cut(new Color(.80f,.89f,1),move.heavy?1.5f:1);
        else if(blade && AudioCuePlayer.Enabled(3))
        {
            if(!ribbon)
            {
                var t=new GameObject("Cut trace").transform;
                t.SetParent(edge,false);t.localPosition=GripSeat.Edge(weapon,weapon.sweepEnd);
                ribbon=t.gameObject.AddComponent<TrailRenderer>();
                ribbon.sharedMaterial=HuntCue.Ink;
                ribbon.time=.084f;ribbon.minVertexDistance=.015f;
                ribbon.startWidth=.062f;ribbon.endWidth=0;
                ribbon.startColor=new Color(.72f,.9f,1,.38f);ribbon.endColor=Color.clear;
            }
            if(ribbon.transform.parent!=edge){ribbon.transform.SetParent(edge,false);ribbon.Clear();}
            ribbon.emitting=true;
        }
        else EndTrail();
        var hand=move.source==StrikeSource.LeftHand?left:right;
        radius=move.radius;
        samples=blade?Mathf.Clamp(Mathf.CeilToInt((weapon.sweepEnd-weapon.sweepStart)/radius)+1,2,last.Length):1;
        // Tip first: when several parts of a blade reach a body in one frame, the outermost one is the cut.
        for(int k=0;k<samples;k++)
        {
            int i=blade?samples-1-k:k;
            Vector3 point=Where(move,weapon,i,samples);
            float along=blade?i/(float)(samples-1):1;
            var start=tracking?last[i]:point;
            last[i]=point;
            int count=Physics.OverlapCapsuleNonAlloc(start,point,radius,overlaps,move.targets,QueryTriggerInteraction.Ignore);
            for(int j=0;j<count;j++)
            {
                var other=overlaps[j];
                if(other.transform.IsChildOf(owner))continue;
                var target=other.GetComponentInParent<Health>();
                if(target && target.GetComponent<PlayerAttack>())continue;
                if(!target)
                {
                    if(!surface && !other.GetComponentInParent<LootItem>())Terrain(other,other.ClosestPoint(point));
                    continue;
                }
                if(!target.TryGetComponent<MonsterBrain>(out _) && !target.TryGetComponent<MonsterVolumes>(out _)){Part=BodyPart.Body;Fraction=along;TryContact(target,other.ClosestPoint(point));}
            }
            for(int j=MonsterVolumes.Active.Count-1;j>=0;j--)
            {
                var body=MonsterVolumes.Active[j];
                if(!body.Life || body.Life.IsDead || victims.Contains(body.Life) ||
                   (move.targets & (1<<body.gameObject.layer))==0)continue;
                if(body.Touch(start,point,radius,out var contact,out var part)){Part=part;Fraction=along;TryContact(body.Life,contact);}
            }
        }
        tracking=true;

        void TryContact(Health target,Vector3 contact)
        {
            if(target.IsDead || victims.Contains(target))return;
            var path=contact-chest.position;
            if(path.magnitude>move.range || (blade && path.magnitude>Reach(weapon))){Reason="Beyond reach";return;}
            int n=Physics.RaycastNonAlloc(chest.position,path.normalized,walls,path.magnitude,~0,QueryTriggerInteraction.Ignore);
            if(n==walls.Length){Reason="Obstructed";return;}
            for(int k=0;k<n;k++)
            {
                var t=walls[k].collider.transform;
                if(t.IsChildOf(owner) || t.IsChildOf(target.transform) || t.GetComponentInParent<Health>())continue;
                Reason="Blocked: "+t.name;
                return;
            }
            victims.Add(target);
            Reason="Contact";
            hit(target,contact);
        }
    }
    bool surface;
    public event Action<Collider,Vector3> Ground;
    void Terrain(Collider other,Vector3 point)
    {
        surface=true;
        Ground?.Invoke(other,point);
    }
    public string Reason {get;private set;}
    public void Draw()
    {
        if(Model && !stowed)
        {
            Gizmos.color=Color.white;
            Gizmos.DrawWireSphere(Model.position,.03f);
            Gizmos.DrawRay(right.position,right.forward*.14f);
            Gizmos.color=Color.green;
            Gizmos.DrawRay(Model.position,Model.up*equipped.sweepEnd);
            Gizmos.color=Color.red;
            Gizmos.DrawRay(Model.position+Model.up*.53f,Model.right*.2f);
            Gizmos.color=Color.cyan;
            for(int i=1;i<pathCount;i++)Gizmos.DrawLine(pathPoints[i-1],pathPoints[i]);
        }
        Gizmos.color=tracking?Color.red:Color.yellow;
        for(int i=0;i<samples;i++)Gizmos.DrawWireSphere(last[i],radius);
    }
}
