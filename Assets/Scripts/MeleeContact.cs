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
    public void HideForCamera(bool hidden)
    {
        if(renderers!=null)foreach(var r in renderers)if(r)r.forceRenderingOff=hidden;
        // The bearer sees their own copy of a carried light in their first-person hand, not the body's.
        if(offRenderers!=null)foreach(var r in offRenderers)if(r)r.forceRenderingOff=hidden;
    }
    float radius;
    int samples;
    public Transform Model { get; private set; }
    public int Count=>victims.Count;
    // Region of the last creature touched, and how far along the blade (0 hilt, 1 tip) the touch was.
    public BodyPart Part {get;private set;}
    public float Fraction {get;private set;}=1;
    public bool Struck(Health target)=>victims.Contains(target);
    Vector3 Where(AttackDefinition move,ItemDefinition weapon,int i,int of)
    {
        if(move.source==StrikeSource.Equipped)return Model.TransformPoint(Vector3.up*Mathf.Lerp(weapon.sweepStart,weapon.sweepEnd,of>1?i/(float)(of-1):1));
        // The second blade of a pair strikes with its own point, not with the fist that holds it.
        if(move.source==StrikeSource.LeftHand && OffBlade && weapon && weapon.paired)return OffBlade.TransformPoint(Vector3.up*weapon.sweepEnd);
        var hand=move.source==StrikeSource.LeftHand?left:right;
        return move.source==StrikeSource.RightShoulder?shoulder.position:
            move.source==StrikeSource.LeftFoot?leftFoot.position:
            move.source==StrikeSource.RightFoot?rightFoot.position:
            hand.TransformPoint(new Vector3(hand==left?.015f:-.015f,.101f,0));
    }
    // Where the striking volume is right now, hilt to tip, without sweeping anything.
    public int Points(AttackDefinition move,ItemDefinition weapon,Vector3[] buffer)
    {
        bool blade=move.source==StrikeSource.Equipped;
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
    ItemDefinition off;
    LightSource offLight;
    Renderer[] offRenderers;
    // What the other hand carries: a light. It is a model in the hand and nothing more; it never strikes.
    // Carrying poses for the off arm, authored in Blender (Art/PhaseIX/Hands/DungeonHands.blend, actions AN_HoldTorch and
    // AN_HoldLantern) and exported as local rotations. The arm rises into the pose when a light is equipped and sinks out of
    // it when the light is put away; a strike loosens it so the blow still shows.
    static Dictionary<string,List<(string bone,Quaternion local)>> holds;
    readonly Dictionary<string,Transform> arm=new();
    List<(string bone,Quaternion local)> hold;
    public float Held { get; private set; }
    public LightKind Carried=>off?off.light:LightKind.None;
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
        offRenderers=OffModel.GetComponentsInChildren<Renderer>(true);
        // Mirrored across the body from the weapon hand.
        OffModel.localPosition=new Vector3(-item.gripOffset.x,item.gripOffset.y,item.gripOffset.z);
        OffModel.localRotation=Quaternion.Euler(item.gripEuler.x,-item.gripEuler.y,-item.gripEuler.z)*Quaternion.Euler(0,item.gripRoll,0);
    }
    // A carried flame is kept upright by the wrist whatever the arm is doing: a torch leans a little the way its bearer faces,
    // a lantern hangs. Called once the bones have their pose for this frame.
    public void Steady(bool striking=false)
    {
        Carry(striking);
        PlaceStowed();
        if(OffModel && off && off.light==LightKind.None && off.category==ItemKind.Armor)
        {
            var target=Strapped(left,off,owner,out float hung);
            float k=1-Mathf.Exp(-14*Time.deltaTime);
            strap=strapSet?Quaternion.Slerp(strap,target,k):target;strapHung=strapSet?Mathf.Lerp(strapHung,hung,k):hung;strapSet=true;
            OffModel.rotation=strap;
            // Hung on the arm, the shield stands off the back of the hand, so the fist never shows through its face.
            OffModel.position=left.TransformPoint(new Vector3(-off.gripOffset.x,off.gripOffset.y,off.gripOffset.z))+strap*Vector3.forward*(.08f*strapHung);
        }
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
        StowedModel.localPosition=new Vector3(-.243f,.055f,-.07f);
        StowedModel.localRotation=Quaternion.Euler(153,0,0);
        Place(StowedModel,item,false);
        foreach(var l in StowedModel.GetComponentsInChildren<Light>(true))l.enabled=false;
        foreach(var s in StowedModel.GetComponentsInChildren<LightSource>(true))s.enabled=false;
        foreach(var c in StowedModel.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(var p in StowedModel.GetComponentsInChildren<ParticleSystem>(true))p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    // Each frame after the pose: put-away gear follows the body at its stow point. The hip keeps its old fixed place;
    // the back and the belt are set from the body's own facing, so a twist of the hips never swings a slung staff through it.
    void PlaceStowed()
    {
        if(StowedModel && stowedItem)Place(StowedModel,stowedItem,false);
        if(Model && stowed && equipped)Place(Model,equipped,true);
    }
    public static string StowName(ItemDefinition item)=>Stows.Point(item) switch{StowPoint.Back=>"back",StowPoint.Belt=>"belt",_=>"hip"};
    void Place(Transform m,ItemDefinition item,bool mainSide)
    {
        if(!m || !item)return;
        var p=Stows.Point(item);
        float side=mainSide?1:-1;
        if(p==StowPoint.Hip || !back)
        {
            if(m.parent!=hip)m.SetParent(hip,false);
            m.localPosition=new Vector3(.243f*side,.055f,-.07f);
            m.localRotation=Quaternion.Euler(153,0,0);
            return;
        }
        var socket=p==StowPoint.Back?back:hip;
        if(m.parent!=socket)m.SetParent(socket,true);
        Vector3 r=owner.right,u=owner.up,f=owner.forward,dir,face,at;
        if(p==StowPoint.Back)
        {
            face=-f;
            if(item.category==ItemKind.Armor){dir=u;at=socket.position-f*.2f;}
            else
            {
                dir=((r*(-.5f*side)+u*.86f)*(Stows.HeadUp(item)?1:-1)).normalized;
                // The middle of the length sits across the shoulder blades.
                at=socket.position-f*.17f-dir*(item.sweepEnd*.5f);
            }
        }
        else
        {
            dir=(-u*.95f+f*.3f).normalized;face=r*side;
            at=socket.position+r*(.17f*side)+f*.08f-u*.02f;
        }
        m.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(face,dir).normalized,dir);
        m.position=at;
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
        }
        if(!Model)return;
        Model.SetParent(sheathed?hip:right,false);
        Model.localPosition=sheathed?new Vector3(.243f,.055f,-.07f):item.gripOffset;
        Model.localRotation=Quaternion.Euler(sheathed?new Vector3(153,0,0):item.gripEuler)
            *Quaternion.AngleAxis(item.gripRoll,Vector3.up);
    }
    public void Reset(){EndTrail();surface=false;Reason="No overlap";victims.Clear();tracking=false;samples=pathCount=0;}
    public void Sample(AttackDefinition move,ItemDefinition weapon,bool active,Action<Health,Vector3> hit)
    {
        bool blade=move.source==StrikeSource.Equipped;
        if(blade && (!Model||!weapon||stowed))return;
        if(blade && pathCount<pathPoints.Length)
            pathPoints[pathCount++]=Model.TransformPoint(Vector3.up*weapon.sweepEnd);
        if(!active){EndTrail();tracking=false;return;}
        if(blade && AudioCuePlayer.Enabled(3) && FxBlade.On(Model,weapon) is FxBlade arc)arc.Cut(new Color(.80f,.89f,1),move.heavy?1.5f:1);
        else if(blade && AudioCuePlayer.Enabled(3))
        {
            if(!ribbon)
            {
                var t=new GameObject("Cut trace").transform;
                t.SetParent(Model,false);t.localPosition=Vector3.up*weapon.sweepEnd;
                ribbon=t.gameObject.AddComponent<TrailRenderer>();
                ribbon.sharedMaterial=HuntCue.Ink;
                ribbon.time=.084f;ribbon.minVertexDistance=.015f;
                ribbon.startWidth=.062f;ribbon.endWidth=0;
                ribbon.startColor=new Color(.72f,.9f,1,.38f);ribbon.endColor=Color.clear;
            }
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
