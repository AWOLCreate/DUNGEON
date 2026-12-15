using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase X milestone 15 (sections 50-57): the Iron Colossus's first phase. It moves deliberately and every blow is
// heavy, readable and followed by a window to punish:
//   Foundry Hammer   - an overhead impact; the contact and the shockwave are separate hits and no one takes both.
//   Iron Sweep       - a broad swing of the claw, sparks trailing the arc, a long recovery.
//   Excavator's Advance - it lowers its machinery and grinds forward; once committed it barely turns.
//   Faultline        - a fracture along a telegraphed line; nothing outside the line is touched.
//   Crushing Assembly - left, then right, then a central crush, each announced, then a long recovery.
//   Armored Configuration - plates locked: they barely take wear, but a blow to a joint or its back breaks the stance.
// Its four plates (breast, both pauldrons, back) wear independently, crack visibly, and break off, baring a weak point
// and costing it poise. Wearing a plate never adds health damage: the hit that wore it has already counted.
public sealed partial class IronColossus
{
    public static readonly string[] PlateBones={"PlateC","PlateL","PlateR","PlateB"};
    public const int Plates=4;
    public const string ShedPlate="World/Hollowdeep/Creatures/HollowsteelPlate";
    [Header("Phase I")]
    public float plateHealth=260,plateReach=1.4f,stancePlateWear=.25f,stanceBreakPressure=40;
    public float shockRadius=5.5f,faultLength=10,faultWidth=1.3f;
    public readonly float[] plateWear=new float[Plates];
    public readonly bool[] broken=new bool[Plates];
    public readonly bool[] cracked=new bool[Plates];
    public readonly List<LootItem> Shed=new();
    public int Shockwaves {get;private set;}
    public int ShockHits {get;private set;}
    public int Spared {get;private set;}
    public int Ruptures {get;private set;}
    public int RuptureHits {get;private set;}
    public int AssemblyStages {get;private set;}
    public int AssemblyHits {get;private set;}
    public int StanceShrugs {get;private set;}
    public int StanceBreaks {get;private set;}
    public int Sparks {get;private set;}
    public float AdvanceTurn {get;private set;}
    public float AdvanceTravel {get;private set;}
    public Vector3 FaultFrom {get;private set;}
    public Vector3 FaultTo {get;private set;}
    public Vector3 ShockAt {get;private set;}
    public readonly List<GameObject> Telegraph=new();
    public int Broken=>broken.Count(b=>b);
    public int Cracked=>cracked.Count(c=>c);
    MonsterVolumes volumes;
    Transform[] plates;
    readonly List<GameObject>[] seams={new(),new(),new(),new()};
    MonsterStrike current,shock,rupture,crushL,crushR;
    float basePoise;
    int stage;
    bool landed;
    float flare;
    Quaternion committedFacing;
    Vector3 committedFrom;
    readonly HashSet<Health> waveStruck=new();
    readonly List<(float at,int damage)> recent=new();
    Transform origin;
    Material molten;
    void PhaseOneAwake()
    {
        // Its own copy of its definition: its weights shift with the fight and broken plates cost it poise.
        var own=Instantiate(Brain.data);own.name=Brain.data.name;Brain.data=own;
        basePoise=own.poise;
        shock=new MonsterStrike{id="ColossusShockwave",damage=14,stagger=1,push=7,blockable=false,defense=Defense.None};
        rupture=new MonsterStrike{id="ColossusRupture",damage=30,stagger=1,push=4,blockable=false,defense=Defense.None};
        crushL=new MonsterStrike{id="ColossusAssembly",socket="HammerTip",damage=22,stagger=.4f,push=3,blockable=true,defense=Defense.Either};
        crushR=new MonsterStrike{id="ColossusAssembly",socket="ClawTip",damage=22,stagger=.4f,push=3,blockable=true,defense=Defense.Either};
        origin=new GameObject("Impact").transform;origin.SetParent(transform,false);
        molten=Resources.Load<Material>("World/Hollowdeep/Molten");
    }
    void PhaseOneReady()
    {
        volumes=GetComponent<MonsterVolumes>();
        plates=PlateBones.Select(n=>Brain.Motion.Joint(n)).ToArray();
        Brain.Life.Impact+=Struck;
    }
    MonsterStrike Move(string id)=>Brain.data.attacks.FirstOrDefault(a=>a.id==id);
    void PhaseOne()
    {
        flare=Mathf.MoveTowards(flare,0,Time.deltaTime*2);
        if(Brain.Strike!=current)Begin(Brain.Strike);
        if(current!=null)Perform(current,Brain.AttackTime);
        else Choose();
        recent.RemoveAll(r=>Time.time-r.at>6);
    }
    // ---- Encounter behaviour: what it reaches for depends on where you stand and how hard you are pressing it ----
    void Choose()
    {
        if(!Brain.Target)return;
        float d=Vector3.ProjectOnPlane(Brain.Target.transform.position-transform.position,Vector3.up).magnitude;
        int pressed=recent.Count;float taken=recent.Sum(r=>r.damage);
        void W(string id,float w){if(Move(id) is MonsterStrike m && m.weight>=0 && !pinned)m.weight=w;}
        W("ColossusHammer",d<5?1.3f:.6f);
        W("ColossusSweep",d<5.5f?1.1f:.4f);
        W("ColossusAdvance",d>7?2.6f:.25f);
        W("ColossusFaultline",d>4 && d<9.5f?1.6f:.5f);
        W("ColossusAssembly",pressed>=3?1.6f:.45f);
        W("ColossusArmor",taken>120 || Cracked>Broken?1.8f:.3f);
        // The brain closes to arm's length before it swings. From further off the Colossus may instead commit to a
        // charge or a rupture, when it faces its prey and that blow is ready: soon if it is pinned to it, otherwise
        // now and then, more often the further away its prey stands.
        // Held at the edge of the floor with its prey just beyond: it swings from where it stands.
        if(Time.time-confinedAt<.5f && Brain.State==HuntState.Pursue)
        {
            var reach=Vector3.ProjectOnPlane(Brain.Target.transform.position-transform.position,Vector3.up);
            if(Vector3.Angle(transform.forward,reach)<24)
            {
                MonsterStrike pick=null;float total=0;
                foreach(var m in Brain.data.attacks)
                    if(m.weight>0 && d>=m.minimum && d<=m.reach && Brain.Ready(m) && Random.value*(total+=m.weight)<m.weight)pick=m;
                if(pick!=null && Brain.Commit(pick))return;
            }
        }
        if(Time.time<nextRanged)return;
        var to=Vector3.ProjectOnPlane(Brain.Target.transform.position-transform.position,Vector3.up);
        if(Vector3.Angle(transform.forward,to)>18)return;
        foreach(var id in new[]{"ColossusAdvance","ColossusFaultline"})
        {
            var m=Move(id);
            if(m==null || m.weight<=0 || d<m.minimum || d>m.reach || !Brain.Ready(m))continue;
            if(!pinned && Random.value>Time.deltaTime*m.weight*.35f)continue;
            if(Brain.Commit(m)){nextRanged=Time.time+m.Duration+2;return;}
        }
    }
    float nextRanged;
    bool pinned;
    // Tests and the director may fix the library to one blow.
    public void Only(string id){pinned=id!=null;foreach(var a in Brain.data.attacks)a.weight=id==null?1:a.id==id?1:0;}
    void Begin(MonsterStrike m)
    {
        // The blow that just finished leaves nothing behind.
        foreach(var g in Telegraph)if(g)Destroy(g);
        Telegraph.Clear();
        current=m;stage=0;landed=false;waveStruck.Clear();
        Begin2(m);
        if(m==null)return;
        committedFacing=transform.rotation;committedFrom=transform.position;AdvanceTurn=0;
        if(m.id=="ColossusFaultline")Fault(true);
        if(m.id=="ColossusSweep")Spark(Brain.Motion.Point("ClawTip"),6,-transform.right*2);
    }
    void Perform(MonsterStrike m,float t)
    {
        switch(m.id)
        {
            case "ColossusHammer":
                // Anticipation: the furnace flares and the hammer hisses as it is raised.
                if(t>m.startup*.5f && stage==0){stage=1;Spark(Brain.Motion.Point("HammerTip"),5,Vector3.up);flare=2.5f;}
                // The wave goes out when the contact window has closed, so no one is struck by both.
                if(t>=m.startup+m.active && !landed){landed=true;Shockwave(Ground(Brain.Motion.Point("HammerTip")));}
                break;
            case "ColossusSweep":
                if(Brain.State==HuntState.Active && Random.value<.6f)Spark(Brain.Motion.Point("ClawTip"),3,-transform.right*4);
                break;
            case "ColossusAdvance":
                AdvanceTurn=Quaternion.Angle(committedFacing,transform.rotation);
                AdvanceTravel=Vector3.ProjectOnPlane(transform.position-committedFrom,Vector3.up).magnitude;
                // Grinding: sparks under the feet with every stride.
                if(t>m.startup*.2f && Random.value<.25f)
                    Spark(Brain.Motion.Point(Random.value<.5f?"FootL":"FootR"),4,-transform.forward*2+Vector3.up);
                if(t>=m.startup && !landed){landed=true;Tremor.Emit(transform.position,20,transform);HuntCue.Burst(Ground(Brain.Motion.Point("ClawTip")),new Color(.55f,.5f,.44f),16,Vector3.up*1.5f);}
                break;
            case "ColossusFaultline":
                if(landed)break;
                Fault(t<m.startup*.5f);
                // The line brightens to the moment of rupture.
                foreach(var g in Telegraph)if(g && g.TryGetComponent<Renderer>(out var r))r.material.color=Color.Lerp(new Color(.4f,.1f,0),new Color(1,.6f,.2f),Mathf.Clamp01(t/m.startup));
                if(t>=m.startup && !landed){landed=true;Rupture();}
                break;
            case "ColossusAssembly":
                // Left, right, then the central crush (the brain's own contact window). Each is announced first.
                float d=m.Duration;
                if(stage==0 && t>d*.14f){stage=1;Warn("HammerTip");}
                if(stage==1 && t>d*.24f){stage=2;Crush(crushL);}
                if(stage==2 && t>d*.38f){stage=3;Warn("ClawTip");}
                if(stage==3 && t>d*.48f){stage=4;Crush(crushR);}
                if(stage==4 && t>d*.6f){stage=5;Warn("HammerTip");Warn("ClawTip");}
                if(stage==5 && t>=m.startup+m.active){stage=6;AssemblyStages++;Shockwave(Ground((Brain.Motion.Point("HammerTip")+Brain.Motion.Point("ClawTip"))*.5f),.6f);}
                break;
        }
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    Vector3 Ground(Vector3 p){p.y=transform.position.y;return p;}
    void Spark(Vector3 at,int n,Vector3 vel){Sparks++;HuntCue.Burst(at,new Color(1,.75f,.35f),n,vel);}
    void Warn(string limb)
    {
        var at=Brain.Motion.Point(limb);
        HuntCue.Burst(at,new Color(1,.55f,.15f),10,Vector3.up*.6f);
        AudioCuePlayer.Play("ColossusArmor",at,Bus.Attacks,.35f,false,30);
    }
    IEnumerable<Health> Players()=>RoyalHazard.Party().Where(h=>h && !h.IsDead && h.GetComponent<PlayerAttack>());
    void Deal(Health h,MonsterStrike m,Vector3 from,Vector3 point)
    {
        origin.position=from;
        h.ReceiveHit(new CombatImpact(origin,point,m.id,"Colossus",m.damage,m.stagger,m.push,m,Flat(point-from)));
    }
    // The hammer's wave: a ring of dust along the floor. Only those on the ground near it, and not struck by the
    // hammer itself, are thrown.
    void Shockwave(Vector3 at,float scale=1)
    {
        Shockwaves++;ShockAt=at;
        Tremor.Emit(at,30*scale,transform);
        AudioCuePlayer.Play("ColossusFaultline",at,Bus.Combat,.5f*scale,false,30);
        for(int i=0;i<12;i++)
        {
            var dir=Quaternion.Euler(0,i*30,0)*Vector3.forward;
            HuntCue.Burst(at+dir*.8f+Vector3.up*.2f,new Color(.55f,.5f,.44f),4,dir*shockRadius*scale+Vector3.up*.6f);
        }
        float r=shockRadius*scale;
        foreach(var h in Players())
        {
            var p=h.transform.position;
            if(Mathf.Abs(p.y-at.y)>1.2f || Flat(p-at).magnitude>r)continue;
            if(Brain.Struck(h) || waveStruck.Contains(h)){Spared++;continue;}
            waveStruck.Add(h);ShockHits++;
            Deal(h,shock,at,p+Vector3.up);
        }
    }
    // ---- Faultline: the path is drawn on the floor before it breaks, and only the drawn path breaks ----
    void Fault(bool follow)
    {
        if(follow || Telegraph.Count==0)
        {
            FaultFrom=Ground(transform.position+transform.forward*2.2f);
            FaultTo=FaultFrom+Flat(transform.forward).normalized*faultLength;
            FaultTo=Clip(FaultFrom,FaultTo);
        }
        if(Telegraph.Count==0)
        {
            for(int i=0;i<10;i++)
            {
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name="Faultline";Destroy(g.GetComponent<Collider>());
                if(molten)g.GetComponent<Renderer>().material=molten;
                Telegraph.Add(g);
            }
        }
        var along=FaultTo-FaultFrom;float seg=along.magnitude/Telegraph.Count;
        for(int i=0;i<Telegraph.Count;i++)
        {
            var g=Telegraph[i].transform;
            g.position=FaultFrom+along*((i+.5f)/Telegraph.Count)+Vector3.up*.03f;
            g.rotation=Quaternion.LookRotation(along.normalized)*Quaternion.Euler(0,(i%2==0?6:-6),0);
            g.localScale=new Vector3(faultWidth*.35f,.04f,seg*1.05f);
        }
    }
    // It fights on the open floor between the pillars: the gutters behind them, where the molten channels run, are
    // too narrow for it. A player sheltering there is reached by the faultline, not followed.
    public float floorHalfWidth=7.6f;
    public Vector3 FloorLocal(Vector3 world)=>Hall?Hall.InverseTransformPoint(world):world;
    void Confine()
    {
        if(!Hall || Now==Phase.Dormant || Brain.Life.IsDead)return;
        float half=World.plan.rooms[World.plan.boss].length*.5f;
        var l=Hall.InverseTransformPoint(transform.position);
        var c=new Vector3(Mathf.Clamp(l.x,-floorHalfWidth,floorHalfWidth),l.y,Mathf.Clamp(l.z,-half+3,half-6));
        if(c!=l){transform.position=Hall.TransformPoint(c);Confined++;confinedAt=Time.time;}
    }
    public int Confined {get;private set;}
    float confinedAt=-9;
    // The fracture runs along the floor and stops at the walls.
    Vector3 Clip(Vector3 from,Vector3 to)
    {
        if(!Hall)return to;
        var room=World.plan.rooms[World.plan.boss];
        var a=Hall.InverseTransformPoint(from);var b=Hall.InverseTransformPoint(to);
        float hx=room.width*.5f-1.2f,hz=room.length*.5f-1.2f,keep=1;
        for(float s=1;s>0;s-=.05f){var p=Vector3.Lerp(a,b,s);if(Mathf.Abs(p.x)<=hx && Mathf.Abs(p.z)<=hz){keep=s;break;}keep=s;}
        return Vector3.Lerp(from,to,keep);
    }
    public bool OnFault(Vector3 p)
    {
        var a=Flat(FaultFrom);var b=Flat(FaultTo);var q=Flat(p);
        float t=Mathf.Clamp01(Vector3.Dot(q-a,b-a)/Mathf.Max(.01f,(b-a).sqrMagnitude));
        return (q-(a+(b-a)*t)).magnitude<=faultWidth*.5f+.35f;
    }
    void Rupture()
    {
        Ruptures++;
        Tremor.Emit(FaultFrom,28,transform);
        for(int i=0;i<=8;i++)
            HuntCue.Burst(Vector3.Lerp(FaultFrom,FaultTo,i/8f)+Vector3.up*.2f,new Color(1,.55f,.2f),6,Vector3.up*3);
        foreach(var h in Players())
        {
            var p=h.transform.position;
            if(Mathf.Abs(p.y-FaultFrom.y)>1.2f || !OnFault(p) || Brain.Struck(h))continue;
            RuptureHits++;
            Deal(h,rupture,p-Flat(FaultTo-FaultFrom).normalized,p+Vector3.up*.5f);
        }
        foreach(var g in Telegraph)if(g)Destroy(g,.8f);
        Telegraph.Clear();
    }
    void Crush(MonsterStrike m)
    {
        AssemblyStages++;
        var at=Brain.Motion.Point(m.socket);
        Tremor.Emit(at,14,transform);
        HuntCue.Burst(Ground(at)+Vector3.up*.2f,new Color(.55f,.5f,.44f),10,Vector3.up*1.2f);
        foreach(var h in Players())
        {
            var p=h.transform.position+Vector3.up;
            if((p-at).magnitude>2.2f)continue;
            AssemblyHits++;
            Deal(h,m,transform.position,p);
        }
    }
    // ---- Armour: every plate wears on its own ----
    public Vector3 PlateCentre(int i)=>plates[i].position+(i==0?transform.forward*.1f:i==3?Vector3.zero:Vector3.up*.15f);
    public bool Stance=>Brain.Strike!=null && Brain.Strike.id=="ColossusArmor" && Brain.State==HuntState.Active;
    void Struck(CombatImpact hit)
    {
        if(Brain.Life.IsDead || plates==null)return;
        recent.Add((Time.time,hit.damage));
        // The blow that crosses the threshold starts the breach at once; nothing after it lands until the breach is over.
        if(Now==Phase.Fighting && Brain.Life.HealthPercent<=breachAt){BeginBreach();return;}
        // Phase II: spent after a charge or an overdrive, its bared core takes half as much again, and the charge's sag
        // costs it posture. The bonus is its own hit, not a repeat of this one.
        if(CoreBare && (Exhausted || ChargeSpent) && (hit.part==BodyPart.Gap || (hit.point-Brain.Motion.Point("Core")).magnitude<1.6f))
        {
            CoreBonusHits++;
            Brain.Life.ReceiveHit(Mathf.Max(1,Mathf.RoundToInt(hit.damage*coreBonus)),hit.point);
            HuntCue.Burst(hit.point,new Color(1,.7f,.3f),16,Vector3.up);
            if(ChargeSpent)Brain.posture.Add(hit.damage*.8f,hit.point);
        }
        bool behind=Vector3.Dot(Flat(hit.point-transform.position).normalized,transform.forward)<-.35f;
        // In its armoured configuration the plates are locked; joints and its back become the places to strike.
        if(Stance && (hit.part is BodyPart.Joint or BodyPart.Gap || behind))
        {
            StanceBreaks++;
            AudioCuePlayer.Play("ColossusHurt",hit.point,Bus.Combat,.6f,false,30);
            HuntCue.Burst(hit.point,new Color(1,.7f,.3f),14);
            Brain.Deflected(.6f,stanceBreakPressure,hit.point);
            return;
        }
        if(hit.part is BodyPart.Gap or BodyPart.Joint)return;
        int best=-1;float near=plateReach*plateReach;
        for(int i=0;i<Plates;i++)
        {
            if(broken[i] || !plates[i])continue;
            float d=(PlateCentre(i)-hit.point).sqrMagnitude;
            if(d<near){near=d;best=i;}
        }
        if(best<0)return;
        float wear=hit.damage*(hit.stagger>=1?1.5f:1)*(Stance?stancePlateWear:1);
        if(Stance)StanceShrugs++;
        plateWear[best]+=wear;
        HuntCue.Burst(hit.point,new Color(1,.8f,.45f),Stance?3:6,(hit.point-PlateCentre(best)).normalized+Vector3.up*.3f);
        if(!cracked[best] && plateWear[best]>=plateHealth*.5f)Crack(best);
        if(plateWear[best]>=plateHealth)Break(best);
    }
    void Crack(int i)
    {
        cracked[i]=true;
        AudioCuePlayer.Play("ColossusPlateBreak",PlateCentre(i),Bus.Combat,.35f,false,40);
        // Seams of furnace light open across the plate.
        for(int k=0;k<3;k++)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name="Plate seam";Destroy(g.GetComponent<Collider>());
            if(molten)g.GetComponent<Renderer>().material=molten;
            g.transform.SetParent(plates[i],false);
            g.transform.localPosition=new Vector3((k-1)*.22f,.05f*k,.32f);
            g.transform.localRotation=Quaternion.Euler(0,0,25+k*40);
            g.transform.localScale=new Vector3(.05f,.42f,.05f);
            seams[i].Add(g);
        }
    }
    public void Break(int i)
    {
        if(broken[i])return;
        broken[i]=true;cracked[i]=true;
        var at=PlateCentre(i);
        foreach(var g in seams[i])if(g)Destroy(g);
        seams[i].Clear();
        AudioCuePlayer.Play("ColossusPlateBreak",at,Bus.Combat,.8f,false,30);
        HuntCue.Burst(at,new Color(1,.55f,.2f),26,(at-transform.position-Vector3.up*3).normalized*2+Vector3.up);
        Tremor.Emit(at,10,transform);
        var item=Resources.Load<ItemDefinition>(ShedPlate);
        if(item && item.worldPrefab)
        {
            var piece=Instantiate(item.worldPrefab,at+(at-transform.position-Vector3.up*(at.y-transform.position.y)).normalized*.8f,Random.rotation);
            piece.name=item.id+" (shed)";
            var loot=piece.GetComponent<LootItem>();loot.SetData(item.Create());Shed.Add(loot);
            if(piece.TryGetComponent<Rigidbody>(out var rb))rb.linearVelocity=Flat(at-transform.position).normalized*3+Vector3.up*2;
        }
        // The machinery beneath is bare: a weak point that takes more from every blow, and less poise to stagger it.
        if(volumes)
        {
            int k=i;
            volumes.Track(PlateBones[i]+"Bare",()=>PlateCentre(k),i==0?.6f:.5f,BodyPart.Gap);
            volumes.GapsOpen=true;
        }
        Brain.data.poise=basePoise*(1-.15f*Broken);
        if(i==0)flare=3;
    }
    void LateUpdate()
    {
        // Phase II's stance replaces the ordinary one whenever it is not in a blow or reeling.
        if(Now==Phase.Uncontained && Brain.Strike==null && Brain.State is not (HuntState.Flinch or HuntState.Stagger or HuntState.Dead))
        {
            float v=Brain.Velocity.magnitude;
            Brain.Motion.Play(v>2.6f?"BreachRun":v>.2f?"BreachWalk":"BreachIdle",-1);
        }
        Confine();
        if(plates==null)return;
        for(int i=0;i<Plates;i++)
        {
            if(!plates[i])continue;
            if(broken[i])plates[i].localScale=Vector3.zero;
            else if(cracked[i])plates[i].localScale=Vector3.one*.94f;
        }
    }
}
