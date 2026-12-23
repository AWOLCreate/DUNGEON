using UnityEngine;
using System.Linq;

// Phase IX M9: what the weapon families need beyond a moveset. One component, added to a player the first time a weapon
// that needs it is taken in hand: the second dagger of a pair, what a wound may leave behind, and the longbow.
[System.Serializable]
public class BowTuning
{
    public static BowTuning Live=new();
    // Seconds to nock, then to full draw; the least draw that looses at all.
    public float nock=.35f,draw=1.1f,least=.2f;
    // Pace while drawing; stamina to begin; seconds a full draw is held for free, then stamina a second.
    public float slow=.45f,startCost=6,holdFree=1.6f,holdDrain=9;
    // Arrow speed and share of the bow's damage, from the least draw to the full one.
    public Vector2 speed=new(16,46),damage=new(.4f,1.3f);
    public float gravity=7,life=6,radius=.04f,posture=.5f,stagger=.25f,push=.6f;
    // Chance that an arrow which missed can be picked up again.
    public float keep=.7f;
    public float wear=1;
    // Aiming (right mouse by default): the view narrows to this share of its field of view over aimIn seconds, the pace
    // drops to aimSlow, and the arrow flies true. An arrow loosed without aiming strays up to hipSpread degrees.
    public float aimZoom=.68f,aimIn=.16f,aimSlow=.7f,hipSpread=3.5f;
}

public sealed class WeaponArts : MonoBehaviour
{
    CombatController combat;Inventory bag;Health life;PlayerAttack view;
    ItemDefinition weapon;
    Transform twin;
    LineRenderer cord;Vector3 nockA,nockB,pull;Transform stave;Quaternion rest;
    float since=-1;
    string notice;float noticeUntil;
    public bool Drawing=>since>=0;
    // Aiming with the bow (ControlAction.Aim held), and how far the view has narrowed for it (0 to 1).
    public bool Aiming {get;private set;}
    public float AimShown {get;private set;}
    float baseFov=-1,paceSet=1;
    public float Charge {get;private set;}
    public int Loosed {get;private set;}
    public int Inflicted {get;private set;}
    public Arrow Last {get;private set;}
    public Transform Twin=>twin;
    public string Notice=>Time.time<noticeUntil?notice:"";
    public string LastNotice=>notice??"";
    // Tests fix the dice.
    public System.Random dice;
    bool Roll(float chance)=>(dice!=null?(float)dice.NextDouble():Random.value)<chance;
    bool Bow=>weapon && weapon.weapon==WeaponClass.Bow;
    public bool HoldsBow=>Bow && combat && combat.Weapon==weapon;
    bool LocalPlayer=>view && DungeonParty.Local<PlayerAttack>()==view;
    bool Crossbow=>weapon && (weapon.id??"").ToLowerInvariant().Contains("crossbow");
    // How far behind the grip a bow's string rests, and how far a full draw takes it from there: to the archer's chest (metres).
    // The string hand goes with it (WeaponHold).
    public float Brace {get;private set;}
    const float Drawn=.22f;

    public static WeaponArts Of(Component who)=>who?who.GetComponent<WeaponArts>():null;
    public static void Gear(CombatController c,ItemDefinition w)
    {
        if(!c)return;
        var a=c.GetComponent<WeaponArts>();
        if(!a)
        {
            if(!w || !(w.paired || w.weapon==WeaponClass.Bow || w.inflictChance>0))return;
            a=c.gameObject.AddComponent<WeaponArts>();
            a.combat=c;a.bag=c.GetComponent<Inventory>();a.life=c.GetComponent<Health>();a.view=c.GetComponent<PlayerAttack>();
            c.Hit+=a.Wound;
            if(a.life)a.life.DamageTaken+=a.Hurt;
        }
        a.Equip(w);
    }
    // The attack button with a bow in hand draws and looses; it never swings the stave. When the local player has given the
    // draw a key of its own (ControlAction.DrawBow), PlayerAttack draws on that key and the attack button does nothing here.
    public static bool Draw(CombatController c,bool down)
    {
        var a=c?c.GetComponent<WeaponArts>():null;
        if(!a || !a.Bow)return false;
        if(a.LocalPlayer && !ControlBindings.DrawOnAttack)return true;
        if(down)a.Begin();else a.Loose();
        return true;
    }
    // Aim is held (PlayerAttack, every frame). Only a bow in hand aims; anything else lets go of it.
    public void SetAim(bool on)
    {
        Aiming=on && HoldsBow && !life.IsDead && !combat.MenuOpen && !DungeonParty.Guest;
    }
    void OnDisable()=>GiveBackView();
    void GiveBackView()
    {
        Aiming=false;AimShown=0;
        var cam=view?view.playerCamera:null;
        if(cam && baseFov>0)cam.fieldOfView=baseFov;
    }
    void OnDestroy()
    {
        GiveBackView();
        if(combat)combat.Hit-=Wound;
        if(life)life.DamageTaken-=Hurt;
        if(twin)Destroy(twin.gameObject);
    }
    void Equip(ItemDefinition w)
    {
        if(w==weapon && (!w || !w.paired || twin) && (!Bow || cord))return;
        Slack();
        weapon=w;
        if(twin){Destroy(twin.gameObject);twin=null;}
        cord=null;
        if(!w)return;
        if(w.paired && w.equippedModel)
        {
            var hand=GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="LeftGrip");
            if(hand)
            {
                twin=Instantiate(w.equippedModel,hand,false).transform;
                twin.name=w.equippedModel.name+" (left)";
                GripSeat.Sit(twin,w,true,GripSeat.Twin(w));
                if(combat.Contact!=null)combat.Contact.OffBlade=twin;
            }
        }
        if(Bow && combat.Contact!=null && combat.Contact.Model)String(combat.Contact.Model);
    }
    // The string runs between the two nocks, which are the ends of the stave, on the side away from its belly.
    void String(Transform bow)
    {
        var mesh=bow.GetComponentInChildren<MeshFilter>();
        if(!mesh || !mesh.sharedMesh)return;
        var v=mesh.sharedMesh.vertices;
        float top=v.Max(p=>p.y),low=v.Min(p=>p.y);
        var a=v.Where(p=>p.y>top-.03f).Aggregate(Vector3.zero,(s,p)=>s+p)/v.Count(p=>p.y>top-.03f);
        var b=v.Where(p=>p.y<low+.03f).Aggregate(Vector3.zero,(s,p)=>s+p)/v.Count(p=>p.y<low+.03f);
        var belly=v.Where(p=>Mathf.Abs(p.y)<.05f).Aggregate(Vector3.zero,(s,p)=>s+p)/Mathf.Max(1,v.Count(p=>Mathf.Abs(p.y)<.05f));
        nockA=a;nockB=b;
        var mid=(a+b)*.5f;
        pull=mid-new Vector3(belly.x,mid.y,belly.z);
        Brace=pull.magnitude;pull=pull.normalized;
        stave=bow;rest=bow.localRotation;
        // A bow put away and taken out again within a frame or two is the same model, with its string still on it.
        cord=bow.TryGetComponent<LineRenderer>(out var strung)?strung:bow.gameObject.AddComponent<LineRenderer>();
        cord.useWorldSpace=false;cord.positionCount=3;cord.widthMultiplier=.006f;
        cord.material=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(.85f,.8f,.68f)};
        cord.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        // A crossbow carries its own string across a flat prod (its model): the bow's cord along the stave is not drawn.
        if(Crossbow)cord.enabled=false;
        combat.Contact?.Draws(cord);
        Pull(0);
    }
    void Pull(float drawn)
    {
        if(!cord)return;
        cord.SetPosition(0,nockA);cord.SetPosition(1,(nockA+nockB)*.5f+pull*(Drawn*drawn));cord.SetPosition(2,nockB);
    }
    public float StringDraw=>cord?Vector3.Distance(cord.GetPosition(1),(nockA+nockB)*.5f):0;
    void Say(string text,bool denied=true)
    {
        notice=text;noticeUntil=Time.time+1.6f;
        if(denied)AudioCuePlayer.UI("Denied");
    }
    // A wound from a weapon that leaves something behind.
    void Wound(Health target,int amount)
    {
        if(!weapon || weapon.inflictChance<=0 || !target || target.IsDead || !StatusTuning.Live.enabled)return;
        if(!Roll(weapon.inflictChance))return;
        if(StatusBearer.Apply(target,weapon.inflicts,GearEffects.Linger(this)))Inflicted++;
    }
    void Hurt(int amount)
    {
        if(!Drawing)return;
        Slack();
        Say("The draw is broken");
    }
    // Asked every frame while a crossbow is held: counted without leaving garbage.
    public int Arrows
    {
        get
        {
            if(!weapon || !bag || string.IsNullOrEmpty(weapon.ammo))return 0;
            int n=0;for(int i=0;i<bag.items.Count;i++){var s=bag.items[i];if(s.definition && s.definition.id==weapon.ammo)n+=s.quantity;}
            return n;
        }
    }
    public bool Begin()
    {
        if(!Bow || Drawing)return false;
        if(DungeonParty.Guest || !combat.CanInteract || life.IsDead)return false;
        if(Arrows<=0){Say("No arrows");return false;}
        if(!combat.SpendStamina(BowTuning.Live.startCost)){Say("Too tired to draw");return false;}
        since=Time.time;Charge=0;
        AudioCuePlayer.PlayClip(weapon.sound,transform.position,.12f);
        return true;
    }
    void Slack()
    {
        since=-1;Charge=0;
        if(stave)stave.localRotation=rest;
        Pull(0);
        var pace=StatusBearer.Of(this,false);
        if(pace)pace.SetHinder(1);
        paceSet=1;
    }
    public bool Loose()
    {
        if(!Drawing)return false;
        float charge=Charge;
        Slack();
        var rules=BowTuning.Live;
        if(charge<rules.least){Say("Not drawn",false);return false;}
        int index=bag.items.FindIndex(i=>i.definition && i.definition.id==weapon.ammo && !i.equipped);
        if(index<0 || !bag.Remove(index,1)){Say("No arrows");return false;}
        var eye=view && view.playerCamera?view.playerCamera.transform:null;
        var from=transform.position+Vector3.up*1.5f;
        var along=transform.forward;
        if(eye)
        {
            // The arrow leaves the archer, not the camera, and flies at what the middle of the screen is on.
            var mark=eye.position+eye.forward*60;
            var seen=Physics.RaycastAll(eye.position,eye.forward,60,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            System.Array.Sort(seen,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var h in seen)
            {
                if(h.collider.transform.IsChildOf(transform) || Vector3.Dot(h.point-from,eye.forward)<1.5f)continue;
                mark=h.point;break;
            }
            along=(mark-from).normalized;
        }
        // Loosed without aiming, the arrow strays a little from the middle of the screen; an aimed arrow flies true.
        if(!Aiming && rules.hipSpread>0)
        {
            float R()=>dice!=null?(float)dice.NextDouble():Random.value;
            var side=Vector3.Cross(along,Vector3.up);
            if(side.sqrMagnitude<1e-4f)side=transform.right;
            along=Quaternion.AngleAxis(R()*360,along)*Quaternion.AngleAxis(Mathf.Sqrt(R())*rules.hipSpread,side.normalized)*along;
        }
        Fire(from+along*.4f,along,charge);
        bag.Wear(GearSlot.MainHand,rules.wear);
        return true;
    }
    // The arrow itself. Public so a test can loose one along a line it chose.
    public Arrow Fire(Vector3 from,Vector3 along,float charge)
    {
        var rules=BowTuning.Live;
        float t=Mathf.InverseLerp(rules.least,1,charge);
        var def=Resources.LoadAll<ItemDefinition>("Loadout").FirstOrDefault(d=>d.id==weapon.ammo);
        var go=def && def.equippedModel?Instantiate(def.equippedModel):new GameObject("Arrow");
        go.name="Arrow in flight";
        var arrow=go.AddComponent<Arrow>();
        // The bow scales like any weapon (WeaponScaling): base, the attributes by its grades, and gear.
        float power=weapon.damage+(bag?bag.DamageBonus:0)+combat.AttributeDamage;
        arrow.Loose(transform,def,from,along.normalized*Mathf.Lerp(rules.speed.x,rules.speed.y,t),
            Mathf.Max(1,Mathf.RoundToInt(power*Mathf.Lerp(rules.damage.x,rules.damage.y,t)*combat.Edge)),weapon.inflictChance>0 && Roll(weapon.inflictChance)?weapon.inflicts:(StatusKind?)null);
        Loosed++;Last=arrow;
        Fx.Play("arrow_loose",from,new Color(.9f,.88f,.8f),along.normalized);
        Stimulus.Emit(transform.position,transform,NoiseKind.Sneak);
        return arrow;
    }
    void Update()
    {
        var rules=BowTuning.Live;
        if(Aiming && (!HoldsBow || life.IsDead || combat.MenuOpen))Aiming=false;
        if(Drawing)WhileDrawn(rules);
        // The pace while the bow is up: slower while drawing, a little slower while only aiming, set only when it changes.
        float want=Drawing?rules.slow:Aiming?rules.aimSlow:1;
        if(want!=paceSet)
        {
            paceSet=want;
            var p=StatusBearer.Of(this,want<1);
            if(p)p.SetHinder(want);
        }
    }
    void WhileDrawn(BowTuning rules)
    {
        if(!Bow || combat.Weapon!=weapon || life.IsDead || combat.MenuOpen || combat.Phase!=CombatPhase.Idle && combat.Phase!=CombatPhase.Ready){Slack();return;}
        float t=Time.time-since;
        // A crossbow (id "crossbow") is spanned at its own pace (its speed: slower for a heavier one) and, once spanned, holds
        // the bolt without the archer's strength: no stamina while it is held.
        bool crossbow=Crossbow;float pace=crossbow && weapon.speed>0?weapon.speed:1;
        Charge=Mathf.Clamp01((t-rules.nock/pace)/(rules.draw/pace));
        Pull(Charge);
        if(!crossbow && t>rules.nock+rules.draw+rules.holdFree && !combat.SpendStamina(rules.holdDrain*Time.deltaTime)){Slack();Say("Arms give out");}
    }
    // While it is drawn or aimed the bow stands upright with its string toward the archer, whatever the hand is doing:
    // there is no authored draw for the body yet. It turns about the place the hand has it by. A crossbow is levelled by
    // its own hold. Aiming narrows the local player's view.
    void LateUpdate()
    {
        Zoom();
        if(!(Drawing || Aiming) || !stave || Crossbow)return;
        var eye=view && view.playerCamera?view.playerCamera.transform.forward:transform.forward;
        var aim=Vector3.ProjectOnPlane(eye,Vector3.up).normalized;
        if(aim.sqrMagnitude<.01f)aim=transform.forward;
        // The model's pull axis (its X, one way or the other) is turned to point back at the archer.
        var x=pull.x>=0?-aim:aim;
        var heart=WeaponHold.Heart(weapon);var held=stave.position+stave.rotation*heart;
        stave.rotation=Quaternion.LookRotation(Vector3.Cross(x,Vector3.up),Vector3.up);
        stave.position=held-stave.rotation*heart;
    }
    bool aimedLast;
    void Zoom()
    {
        var cam=view?view.playerCamera:null;
        if(!cam || !LocalPlayer){AimShown=0;return;}
        if(!Aiming && aimedLast && stave)stave.localRotation=rest;
        aimedLast=Aiming;
        if(!Aiming && AimShown<=0)return;
        var rules=BowTuning.Live;
        // The field of view the game had before aiming is kept and given back exactly when the aim is let go.
        if(baseFov<=0)baseFov=cam.fieldOfView;
        AimShown=Mathf.MoveTowards(AimShown,Aiming?1:0,Time.deltaTime/Mathf.Max(.01f,rules.aimIn));
        cam.fieldOfView=baseFov*Mathf.Lerp(1,rules.aimZoom,Mathf.SmoothStep(0,1,AimShown));
        if(AimShown<=0){cam.fieldOfView=baseFov;baseFov=-1;}
    }
    void OnGUI()
    {
        if(!Bow || !view || !view.enabled || DungeonParty.Local<PlayerAttack>()!=view)return;
        float w=Screen.width,h=Screen.height;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(h*.018f)};
        GUI.Label(new Rect(w*.5f-120,h*.845f,240,24),Notice!=""?Notice:"Arrows "+Arrows,style);
        if(!Drawing)return;
        var bar=new Rect(w*.5f-70,h*.875f,140,6);
        GUI.color=new Color(0,0,0,.55f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
        GUI.color=Charge>=1?new Color(1,.85f,.4f):new Color(.85f,.85f,.8f);
        GUI.DrawTexture(new Rect(bar.x,bar.y,bar.width*Charge,bar.height),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
}

// An arrow in the air. It is the thing that does the damage: each frame it sweeps the stretch it just flew and stops at
// the first thing in the way, wall or body.
public sealed class Arrow : MonoBehaviour
{
    Transform owner;ItemDefinition item;Vector3 velocity;int amount;StatusKind? leaves;float born;
    public bool Done {get;private set;}
    public Health Victim {get;private set;}
    public int Dealt {get;private set;}
    public Collider Stopped {get;private set;}
    public LootItem Left {get;private set;}
    public Vector3 End {get;private set;}
    public float Travelled {get;private set;}
    public float Speed=>velocity.magnitude;
    public void Loose(Transform from,ItemDefinition what,Vector3 at,Vector3 speed,int damage,StatusKind? status)
    {
        owner=from;item=what;velocity=speed;amount=ThiefArts.Arrow(from,damage);leaves=status;born=Time.time;
        transform.position=at;Face();
        foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
    }
    void Face(){if(velocity.sqrMagnitude>.01f)transform.rotation=Quaternion.FromToRotation(Vector3.up,velocity.normalized);}
    void Update()
    {
        if(Done)return;
        var rules=BowTuning.Live;
        if(Time.time-born>rules.life){Finish(transform.position);Destroy(gameObject);return;}
        velocity+=Vector3.down*(rules.gravity*Time.deltaTime);
        var step=velocity*Time.deltaTime;float far=step.magnitude;
        if(far<1e-5f)return;
        var hits=Physics.SphereCastAll(transform.position,rules.radius,step/far,far,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var h in hits)
        {
            var t=h.collider.transform;
            if(owner && t.IsChildOf(owner))continue;
            var point=h.distance<=0?transform.position:h.point;
            var target=h.collider.GetComponentInParent<Health>();
            if(target)
            {
                if(target.IsDead)continue;
                Travelled+=h.distance;
                Strike(target,point);
                return;
            }
            Travelled+=h.distance;
            Stick(h.collider,point);
            return;
        }
        for(int n=Fx.Owed(this,60);n>0;n--)Fx.Play("arrow_flight",transform.position+step*Fx.R01(),new Color(.9f,.92f,1),default,1);
        transform.position+=step;Travelled+=far;
        Face();
    }
    void Finish(Vector3 at){Done=true;End=at;transform.position=at;}
    void Strike(Health target,Vector3 point)
    {
        var rules=BowTuning.Live;
        Finish(point);
        Victim=target;
        int before=target.CurrentHealth;
        target.ReceiveHit(new CombatImpact(owner?owner:transform,point,"dungeon.Arrow","Arrow",amount,rules.stagger,rules.push,null,velocity,BodyPart.Body,rules.posture));
        Dealt=before-target.CurrentHealth;
        if(Dealt>0 && leaves.HasValue && StatusTuning.Live.enabled && !target.IsDead)StatusBearer.Apply(target,leaves.Value);
        Stimulus.Emit(point,owner,NoiseKind.Combat);
        AudioCuePlayer.PlayHit(point);
        Fx.Play("arrow_hit",point,Color.white,-velocity.normalized);Fx.Play(CombatController.Matter(target)=="flesh"?"stab_flesh":"flash",point,Color.white,-velocity.normalized);Fx.Forget(this);
        Destroy(gameObject,.05f);
    }
    void Stick(Collider what,Vector3 point)
    {
        Finish(point);
        Stopped=what;Fx.Forget(this);
        Fx.Play("arrow_stuck",point,new Color(.62f,.59f,.54f),-velocity.normalized);
        Stimulus.Emit(point,owner,NoiseKind.Sneak);
        if(item && item.worldPrefab && Random.value<BowTuning.Live.keep)
        {
            var back=velocity.sqrMagnitude>.01f?velocity.normalized:Vector3.forward;
            var drop=Instantiate(item.worldPrefab,point-back*.25f,Quaternion.FromToRotation(Vector3.up,back));
            drop.name="Spent "+item.displayName;
            if(drop.TryGetComponent<Rigidbody>(out var body))body.isKinematic=true;
            Left=drop.GetComponent<LootItem>();
            if(Left)Left.SetData(item.Create());
        }
        Destroy(gameObject);
    }
}
