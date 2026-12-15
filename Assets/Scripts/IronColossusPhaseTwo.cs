using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase X milestone 16 (sections 58-68): the Furnace Breach and Phase II, "The Uncontained Furnace".
// At the configured health threshold, once, the Colossus stops whatever it was doing, every hazard of Phase I is
// cleared, and it plays its authored Breach: it shudders, sags onto its knees, its plates are forced off one by one,
// the core floods with light, it rears with its arms thrown wide and settles into a lower, wider stance with the core
// bared. The camera is never touched. Phase II has its own library, none of it Phase I with bigger numbers:
//   Molten Barrage     - three volleys of slag, each landing spot marked before it lands; pools burn for a while.
//   Furnace Eruption   - two expanding rings of heat from the core: step over them or stand beyond them.
//   Overheated Charge  - a fast charge that stops at walls and pillars, a hard stop, and a long sag to punish.
//   Foundry Ruin       - the hammer driven into a pillar; marked debris falls round it, then clears away.
//   Core Discharge     - it aims its whole chest, then a beam that stops at the first thing it meets.
//   Mechanical Overdrive - four blows, each faster, then an exhausted collapse with the core open to punishment.
//   The Last Furnace   - the signature: three marked waves across the floor, the hall itself responding, and a slam.
// Each blow's defences (block, parry, dodge, hyperarmour, posture, weak point, part damage) are set per blow in its
// MonsterStrike; the thermal ones cannot be blocked and the guard warning says so.
public sealed partial class IronColossus
{
    public const string PhaseTwoTitle="The Uncontained Furnace";
    [Header("Phase II")]
    [Tooltip("Fraction of health at which the Furnace Breach happens. It happens once.")]
    [Range(.1f,.9f)] public float breachAt=.5f;
    [Tooltip("Seconds of the Breach clip.")]
    public float breachSeconds=6;
    public int hazardLimit=10;
    public float poolSeconds=5,debrisSeconds=1.6f,coreBonus=.5f;
    public static readonly string[] PhaseOneMoves={"ColossusHammer","ColossusSweep","ColossusAdvance","ColossusFaultline","ColossusAssembly","ColossusArmor"};
    public static readonly string[] PhaseTwoMoves={"ColossusBarrage","ColossusEruption","ColossusCharge","ColossusRuin","ColossusDischarge","ColossusOverdrive","ColossusLastFurnace"};
    public int Breaches {get;private set;}
    public float BreachedAt {get;private set;}=-1;
    public float SettledAt {get;private set;}=-1;
    public int HazardsCleared {get;private set;}
    public int Projectiles {get;private set;}
    public int Landed {get;private set;}
    public int Pools {get;private set;}
    public int SplashHits {get;private set;}
    public int Rings {get;private set;}
    public int RingHits {get;private set;}
    public int ChargeStops {get;private set;}
    public int ChargeHits {get;private set;}
    public float ChargeTravel {get;private set;}
    public int Debris {get;private set;}
    public int DebrisHits {get;private set;}
    public int Beams {get;private set;}
    public int BeamHits {get;private set;}
    public float BeamLength {get;private set;}
    public int OverdriveStages {get;private set;}
    public int CoreBonusHits {get;private set;}
    public int Waves {get;private set;}
    public int WaveHits {get;private set;}
    public int HallFlares {get;private set;}
    public float PeakGlow {get;private set;}
    public bool CoreBare {get;private set;}
    public int ActiveHazards=>hazards.Count(h=>h.go);
    public IReadOnlyList<Hazard> Hazards=>hazards;
    // A marked place on the floor that will burn or be struck: shown first, then fired, then gone.
    public sealed class Hazard
    {
        public GameObject go;
        public Vector3 at;
        public float radius,fireAt,until,inner;
        public int damage;
        public string id;
        public bool fired,burns,ring;
        public readonly HashSet<Health> struck=new();
    }
    readonly List<Hazard> hazards=new();
    MonsterStrike splash,ring,stop,debris,beam,overdrive,wave;
    Vector3 beamDir;
    float nextBeamTick,breachT,lastWaveAt;
    int fired;
    Light[] hallLights;
    float[] hallBase;
    AudioSource rumble;
    void PhaseTwoAwake()
    {
        splash=new MonsterStrike{id="MoltenSplash",damage=18,stagger=.4f,push=2,blockable=false,defense=Defense.None};
        ring=new MonsterStrike{id="ColossusEruption",damage=24,stagger=1,push=5,blockable=false,defense=Defense.None};
        stop=new MonsterStrike{id="ColossusCharge",damage=14,stagger=.4f,push=4,blockable=true,defense=Defense.Either};
        debris=new MonsterStrike{id="DebrisFall",damage=26,stagger=1,push=2,blockable=false,defense=Defense.None};
        beam=new MonsterStrike{id="ColossusDischarge",damage=12,stagger=.2f,push=1,blockable=false,defense=Defense.None};
        overdrive=new MonsterStrike{id="ColossusOverdrive",damage=24,stagger=.4f,push=3,blockable=true,defense=Defense.Either};
        wave=new MonsterStrike{id="ColossusLastFurnace",damage=30,stagger=1,push=4,blockable=false,defense=Defense.None};
    }
    // ---- 58. Furnace Breach ----
    public bool Breached=>Breaches>0;
    void BeginBreach()
    {
        if(Breaches>0 || Now!=Phase.Fighting || Brain.Life.IsDead)return;
        Breaches++;BreachedAt=Time.time;Now=Phase.Breaching;
        // Whatever was under way ends: the blow, its drawings, every hazard on the floor.
        Brain.Halt();
        Begin(null);
        ClearHazards();
        Brain.enabled=false;
        Brain.Life.Invulnerable=true;
        AudioCuePlayer.Play("ColossusBreach",transform.position+Vector3.up*4,Bus.Combat,.95f,false,10);
        if(!rumble && Hall)rumble=Hall.GetComponentsInChildren<AudioSource>().FirstOrDefault(a=>a.clip && a.clip.name.StartsWith("FoundryRumble"));
        hallLights=Hall?Hall.GetComponentsInChildren<Light>().Where(l=>!l.transform.IsChildOf(transform)).ToArray():new Light[0];
        hallBase=hallLights.Select(l=>l.intensity).ToArray();
        foreach(var p in RoyalHazard.Party())if(p && p.TryGetComponent<CombatController>(out var c) && World.InHall(p.transform.position,0))c.Notice("The furnace breaches");
    }
    void ClearHazards()
    {
        foreach(var h in hazards)if(h.go){Destroy(h.go);HazardsCleared++;}
        hazards.Clear();
        foreach(var g in Telegraph)if(g)Destroy(g);
        Telegraph.Clear();
    }
    void Breaching()
    {
        float t=Mathf.Clamp01((Time.time-BreachedAt)/breachSeconds),was=breachT;breachT=t;
        Brain.Motion.Play("Breach",t);
        bool Past(float at)=>t>=at && was<at;
        // Instability: the frame shudders, the machinery shrieks.
        if(Past(.08f) || Past(.14f) || Past(.2f) || Past(.26f)){Spark(Brain.Motion.Point(Random.value<.5f?"ShoulderL":"ShoulderR"),8,Vector3.up*2);Tremor.Emit(transform.position,10,transform);}
        if(Past(.3f))AudioCuePlayer.Play("FurnaceWarning",transform.position+Vector3.up*4,Bus.Combat,.8f,false,12);
        // It sags; the plates are forced off, the breast plate first.
        if(Past(.48f) && !broken[0])Break(0);
        if(Past(.56f))for(int i=1;i<Plates;i++)if(!broken[i])Break(i);
        if(Past(.5f))Bare();
        // The core floods with heat; heat rises off the body; the hall's machinery speeds up with it.
        if(furnace)furnace.intensity=Mathf.Lerp(4,9,Mathf.SmoothStep(.3f,.8f,t));
        PeakGlow=Mathf.Max(PeakGlow,FurnaceGlow);
        if(t>.45f && Random.value<.3f)HuntCue.Burst(Brain.Motion.Point("Core")+transform.forward*.6f,new Color(1,.5f,.15f),3,Vector3.up*2.5f);
        if(rumble)rumble.pitch=Mathf.Lerp(1,1.3f,t);
        for(int i=0;i<hallLights.Length;i++)if(hallLights[i])hallLights[i].intensity=hallBase[i]*Mathf.Lerp(1,1.35f,t);
        if(Past(.76f)){Tremor.Emit(transform.position,40,transform);HuntCue.Burst(transform.position+Vector3.up*5,new Color(1,.6f,.2f),30,Vector3.up*3);}
        if(t<1)return;
        Now=Phase.Uncontained;SettledAt=Time.time;
        Brain.Life.Invulnerable=false;
        // A new library: Phase I's blows are put away and Phase II's come out.
        foreach(var a in Brain.data.attacks)a.weight=PhaseTwoMoves.Contains(a.id)?1:0;
        Brain.data.speed*=1.25f;Brain.data.turnSpeed*=1.3f;
        Brain.enabled=true;
        var prey=Party().Where(h=>World.InHall(h.transform.position,0)).OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
        if(prey)Brain.Quarry(prey,prey.transform.position);
    }
    // The core, bared: a weak point every blow can reach, and the one Overdrive leaves open.
    void Bare()
    {
        if(CoreBare)return;
        CoreBare=true;
        if(volumes){volumes.Track("CoreBare",()=>Brain.Motion.Point("Core")+transform.forward*.7f,.75f,BodyPart.Gap);volumes.GapsOpen=true;}
    }
    // ---- 59-66. Phase II ----
    void Uncontained()
    {
        if(furnace)furnace.intensity=7.5f+1.2f*Mathf.Sin(Time.time*9)+flare;
        PeakGlow=Mathf.Max(PeakGlow,FurnaceGlow);
        flare=Mathf.MoveTowards(flare,0,Time.deltaTime*2);
        Smoke(1.6f);
        if(Random.value<.12f)HuntCue.Burst(Brain.Motion.Point("Core")+transform.forward*.6f,new Color(1,.5f,.15f),2,Vector3.up*2);
        if(Brain.Strike!=current)Begin(Brain.Strike);
        if(current!=null)PerformTwo(current,Brain.AttackTime);
        else ChooseTwo();
        Hazards2();
        recent.RemoveAll(r=>Time.time-r.at>6);
        if(!Brain.Target)
        {
            var prey=Party().Where(h=>World.InHall(h.transform.position,0)).OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
            if(prey)Brain.Quarry(prey,prey.transform.position);
        }
    }
    float nextTwo;
    void ChooseTwo()
    {
        if(!Brain.Target || Time.time<nextTwo)return;
        var to=Flat(Brain.Target.transform.position-transform.position);float d=to.magnitude;
        if(!pinned)
        {
            void W(string id,float w){if(Move(id) is MonsterStrike m)m.weight=w;}
            bool pillar=NearPillar(out _);
            W("ColossusBarrage",d>6?1.4f:.4f);
            W("ColossusEruption",d<8?1.5f:.2f);
            W("ColossusCharge",d>7?1.3f:0);
            W("ColossusRuin",pillar && d<11?1.2f:0);
            W("ColossusDischarge",d>5?1.1f:.3f);
            W("ColossusOverdrive",d<5?1.2f:.2f);
            W("ColossusLastFurnace",Time.time-SettledAt>20 && Time.time-lastWaveAt>40?2.5f:0);
        }
        if(Vector3.Angle(transform.forward,to)>20)return;
        MonsterStrike pick=null;float total=0;
        foreach(var m in Brain.data.attacks)
            if(m.weight>0 && d>=m.minimum && d<=m.reach && Brain.Ready(m) && Random.value*(total+=m.weight)<m.weight)pick=m;
        if(pick==null)return;
        if(!pinned && Random.value>Time.deltaTime*2.2f)return;
        if(pick.id=="ColossusRuin" && !NearPillar(out _))return;
        if(Brain.Commit(pick))nextTwo=Time.time+pick.Duration+.6f;
    }
    // The pillars of the foundry: the hammer's target for Foundry Ruin.
    public bool NearPillar(out Transform pillar)
    {
        pillar=null;
        if(!Hall)return false;
        float best=7*7;
        foreach(var t in Hall.GetComponentsInChildren<Transform>())
        {
            if(t.name!="Pillar")continue;
            float d=Flat(t.position-transform.position).sqrMagnitude;
            if(d<best){best=d;pillar=t;}
        }
        return pillar;
    }
    void PerformTwo(MonsterStrike m,float t)
    {
        float D=m.Duration;
        switch(m.id)
        {
            case "ColossusBarrage":
                // Three heaves of the chest, three volleys; every landing place is marked as the slag leaves.
                if(fired==0 && t>D*.32f || fired==1 && t>D*.56f || fired==2 && t>D*.8f){fired++;Volley();}
                break;
            case "ColossusEruption":
                if(stage==0 && t>m.startup*.4f){stage=1;AudioCuePlayer.Play("FurnaceWarning",transform.position+Vector3.up*4,Bus.Combat,.6f,false,20);}
                if(furnace && t<m.startup)flare=Mathf.Lerp(0,4,t/m.startup);
                if(stage==1 && t>=m.startup){stage=2;Ring(0);}
                if(stage==2 && t>=m.startup+.6f){stage=3;Ring(.6f);}
                break;
            case "ColossusCharge":
                ChargeTravel=Flat(transform.position-committedFrom).magnitude;
                if(t>m.startup*.3f && Random.value<.4f)HuntCue.Burst(Brain.Motion.Point("Core")+transform.forward*.6f,new Color(1,.55f,.2f),3,-transform.forward*2+Vector3.up);
                if(t>m.startup && t<m.startup+m.active && Random.value<.3f)Spark(Brain.Motion.Point(Random.value<.5f?"FootL":"FootR"),4,-transform.forward*3);
                if(!landed && t>=m.startup+m.active){landed=true;ChargeStops++;Stop();}
                break;
            case "ColossusRuin":
                if(!landed && t>=m.startup+m.active){landed=true;Ruin();}
                break;
            case "ColossusDischarge":
                // It aims through most of the wind-up, then the direction is fixed: step out of it.
                if(t<m.startup*.7f || beamDir==Vector3.zero)
                {
                    // Aimed from the core at the chest of its prey (or level ahead), then fixed.
                    var core=Brain.Motion.Point("Core");var goal=Brain.Target?Brain.Target.transform.position+Vector3.up:core+transform.forward*10;
                    if(Vector3.Angle(Flat(goal-core),transform.forward)>25)goal=core+Flat(transform.forward)*10+Vector3.down*2;
                    beamDir=(goal-core).normalized;
                }
                if(t>=m.startup && t<m.startup+m.active)Beam();
                else foreach(var g in Telegraph)if(g)g.SetActive(false);
                if(t<m.startup)flare=Mathf.Lerp(0,3,t/m.startup);
                break;
            case "ColossusOverdrive":
                if(stage==0 && t>D*.18f){stage=1;Drive("HammerTip");}
                if(stage==1 && t>D*.33f){stage=2;Drive("ClawTip");}
                if(stage==2 && t>D*.45f){stage=3;Drive("HammerTip");}
                if(stage==3 && t>=m.startup+m.active){stage=4;OverdriveStages++;HuntCue.Burst(Brain.Motion.Point("Core"),new Color(.8f,.8f,.8f),30,Vector3.up*2);AudioCuePlayer.Play("ColossusStun",transform.position+Vector3.up*3,Bus.Combat,.7f,false,30);}
                break;
            case "ColossusLastFurnace":
                LastFurnace(m,t,D);
                break;
        }
    }
    void Begin2(MonsterStrike m)
    {
        fired=0;beamDir=Vector3.zero;
        if(m!=null && m.id=="ColossusLastFurnace")lastWaveAt=Time.time;
    }
    public bool Exhausted=>Brain.Strike!=null && Brain.Strike.id=="ColossusOverdrive" && Brain.State==HuntState.Recovery;
    public bool ChargeSpent=>Brain.Strike!=null && Brain.Strike.id=="ColossusCharge" && Brain.State==HuntState.Recovery;
    // ---- Hazards ----
    Hazard Mark(Vector3 at,float radius,float delay,MonsterStrike m,float life=0,float inner=0)
    {
        // Limit what is on the floor at once: the oldest lingering hazard gives way.
        while(ActiveHazards>=hazardLimit)
        {
            var old=hazards.Where(h=>h.go).OrderBy(h=>h.until).First();
            Destroy(old.go);hazards.Remove(old);
        }
        var g=new GameObject(m.id+" mark");
        var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(disc.GetComponent<Collider>());
        disc.transform.SetParent(g.transform,false);
        disc.transform.localScale=new Vector3(radius*2,.02f,radius*2);
        if(molten)disc.GetComponent<Renderer>().material=molten;
        disc.GetComponent<Renderer>().material.color=new Color(.5f,.12f,0);
        g.transform.position=Ground(at)+Vector3.up*.04f;
        var h=new Hazard{go=g,at=Ground(at),radius=radius,fireAt=Time.time+delay,until=Time.time+delay+life,damage=m.damage,id=m.id,burns=life>0,inner=inner};
        hazards.Add(h);
        return h;
    }
    void Hazards2()
    {
        for(int i=hazards.Count-1;i>=0;i--)
        {
            var h=hazards[i];
            if(!h.go){hazards.RemoveAt(i);continue;}
            var disc=h.go.transform.GetChild(0).GetComponent<Renderer>();
            if(!h.fired)
            {
                // The marking brightens to the moment it lands.
                float k=1-Mathf.Clamp01((h.fireAt-Time.time)/1.4f);
                disc.material.color=Color.Lerp(new Color(.4f,.1f,0),new Color(1,.55f,.15f),k);
                if(Time.time<h.fireAt)continue;
                h.fired=true;Fire(h);
            }
            if(Time.time>=h.until){Destroy(h.go);hazards.RemoveAt(i);continue;}
            // A molten pool burns whoever stands in it.
            if(h.burns)foreach(var p in Players())
                if(Flat(p.transform.position-h.at).magnitude<h.radius && Mathf.Abs(p.transform.position.y-h.at.y)<1)StatusBearer.Apply(p,StatusKind.Burning);
        }
    }
    MonsterStrike Rule(string id)=>id switch{"MoltenSplash"=>splash,"DebrisFall"=>debris,"ColossusLastFurnace"=>wave,_=>splash};
    void Fire(Hazard h)
    {
        var rule=Rule(h.id);
        HuntCue.Burst(h.at+Vector3.up*.2f,h.id=="DebrisFall"?new Color(.5f,.46f,.4f):new Color(1,.5f,.15f),12,Vector3.up*2.5f);
        AudioCuePlayer.Play(h.id=="DebrisFall"?"DebrisFall":"MoltenSplash",h.at,Bus.Combat,.6f,false,40);
        if(h.id=="MoltenSplash")Landed++;
        if(h.id=="DebrisFall")Debris++;
        if(h.id=="ColossusLastFurnace")Waves++;
        foreach(var p in Players())
        {
            float d=Flat(p.transform.position-h.at).magnitude;
            if(d>h.radius || d<h.inner || Mathf.Abs(p.transform.position.y-h.at.y)>1.4f || h.struck.Contains(p))continue;
            h.struck.Add(p);
            if(h.id=="MoltenSplash"){SplashHits++;StatusBearer.Apply(p,StatusKind.Burning);}
            if(h.id=="DebrisFall")DebrisHits++;
            if(h.id=="ColossusLastFurnace"){WaveHits++;StatusBearer.Apply(p,StatusKind.Burning);}
            Deal(p,rule,h.at,p.transform.position+Vector3.up);
        }
        if(!h.burns){h.until=Time.time+.4f;}
        else Pools++;
        // The pool left by slag is a darker, glowing patch.
        if(h.burns)h.go.transform.GetChild(0).GetComponent<Renderer>().material.color=new Color(1,.35f,.05f);
    }
    // 60. Molten Barrage
    void Volley()
    {
        if(!Brain.Target)return;
        var core=Brain.Motion.Point("Core")+transform.forward*.8f;
        var aim=Brain.Target.transform.position;
        HuntCue.Burst(core,new Color(1,.55f,.2f),14,Vector3.up*3+transform.forward*2);
        // One gout at the target and two beside it; space between them is always left to move into.
        foreach(var off in new[]{Vector3.zero,Quaternion.Euler(0,90,0)*Flat(aim-transform.position).normalized*3.4f,Quaternion.Euler(0,-90,0)*Flat(aim-transform.position).normalized*3.4f})
        {
            Projectiles++;
            var at=Floor(aim+off+Random.insideUnitSphere*.6f);
            var h=Mark(at,1.6f,1.1f,splash,poolSeconds);
            StartCoroutine(Arc(core,at,1.1f));
        }
    }
    Vector3 Floor(Vector3 p)
    {
        if(!Hall)return Ground(p);
        var l=Hall.InverseTransformPoint(p);var room=World.plan.rooms[World.plan.boss];
        l.x=Mathf.Clamp(l.x,-room.width*.5f+1.5f,room.width*.5f-1.5f);l.z=Mathf.Clamp(l.z,-room.length*.5f+1.5f,room.length*.5f-1.5f);l.y=0;
        return Hall.TransformPoint(l);
    }
    System.Collections.IEnumerator Arc(Vector3 from,Vector3 to,float seconds)
    {
        var gout=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        gout.name="Slag";Destroy(gout.GetComponent<Collider>());
        gout.transform.localScale=Vector3.one*.6f;
        if(molten)gout.GetComponent<Renderer>().material=molten;
        for(float s=0;s<1;s+=Time.deltaTime/seconds)
        {
            if(!gout)yield break;
            gout.transform.position=Vector3.Lerp(from,to,s)+Vector3.up*Mathf.Sin(s*Mathf.PI)*5;
            if(Random.value<.3f)HuntCue.Burst(gout.transform.position,new Color(1,.5f,.15f),1,Vector3.zero);
            yield return null;
        }
        if(gout)Destroy(gout);
    }
    // 61. Furnace Eruption: a ring that grows from the core outward. Those inside or beyond its edge are untouched.
    public float ringSpeed=8,ringWidth=1.1f,ringReach=12;
    void Ring(float delay)
    {
        Rings++;
        StartCoroutine(Expand(Ground(transform.position)));
    }
    System.Collections.IEnumerator Expand(Vector3 at)
    {
        var struck=new HashSet<Health>();
        AudioCuePlayer.Play("ColossusEruption",at,Bus.Combat,.5f,false,20);
        for(float r=1.5f;r<ringReach;r+=ringSpeed*Time.deltaTime)
        {
            for(int i=0;i<10;i++)
            {
                var dir=Quaternion.Euler(0,Random.value*360,0)*Vector3.forward;
                HuntCue.Burst(at+dir*r+Vector3.up*.2f,new Color(1,.5f,.15f),1,Vector3.up*1.5f);
            }
            foreach(var p in Players())
            {
                float d=Flat(p.transform.position-at).magnitude;
                if(struck.Contains(p) || Mathf.Abs(d-r)>ringWidth*.5f || p.transform.position.y-at.y>1.1f)continue;
                struck.Add(p);RingHits++;
                Deal(p,ring,at,p.transform.position+Vector3.up);
            }
            yield return null;
        }
    }
    // 62. Overheated Charge: the brain's own step stops at anything solid. The stop throws those beside it.
    void Stop()
    {
        var at=Ground(Brain.Motion.Point("ClawTip"));
        Tremor.Emit(at,26,transform);
        HuntCue.Burst(at+Vector3.up*.3f,new Color(.55f,.5f,.44f),24,Vector3.up*2);
        HuntCue.Burst(Brain.Motion.Point("Core"),new Color(.85f,.85f,.85f),20,Vector3.up*2.5f);
        foreach(var p in Players())
            if(Flat(p.transform.position-at).magnitude<3 && !Brain.Struck(p)){ChargeHits++;Deal(p,stop,at,p.transform.position+Vector3.up);}
    }
    // 63. Foundry Ruin: the hammer into a pillar; debris marked round it and round the target, then cleared.
    void Ruin()
    {
        NearPillar(out var pillar);
        var top=pillar?pillar.position-Vector3.up*6:Brain.Motion.Point("HammerTip");
        HuntCue.Burst(top,new Color(.55f,.5f,.44f),30,Vector3.down);
        AudioCuePlayer.Play("ColossusPlateBreak",top,Bus.Combat,.7f,false,30);
        var near=Brain.Target?Brain.Target.transform.position:transform.position+transform.forward*5;
        var spots=new List<Vector3>();
        for(int i=0;i<5;i++)
        {
            // Spaced apart, so there is always a gap to step into.
            Vector3 at=default;
            for(int k=0;k<24;k++)
            {
                at=Floor((i<2&&pillar?Vector3.Lerp(pillar.position,transform.position,.35f):near)+Quaternion.Euler(0,Random.value*360,0)*Vector3.forward*Random.Range(1f,4.5f));
                if(spots.All(s=>Flat(s-at).magnitude>3.2f))break;
            }
            spots.Add(at);
            Mark(at,1.4f,debrisSeconds,debris);
        }
    }
    // 64. Core Discharge: from the core along the locked direction, stopped by whatever it meets first.
    void Beam()
    {
        var from=Brain.Motion.Point("Core")+Flat(beamDir).normalized*1.1f;
        var dir=beamDir;
        float length=22;
        if(Physics.SphereCast(from,.3f,dir,out var hit,22,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !hit.collider.GetComponentInParent<Health>())length=hit.distance;
        BeamLength=length;
        if(Telegraph.Count==0)
        {
            Beams++;
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="Discharge";Destroy(g.GetComponent<Collider>());
            if(molten)g.GetComponent<Renderer>().material=molten;
            g.GetComponent<Renderer>().material.color=new Color(1,.8f,.45f);
            Telegraph.Add(g);
        }
        var beamGo=Telegraph[0];beamGo.SetActive(true);
        beamGo.transform.position=from+dir*length*.5f;
        beamGo.transform.rotation=Quaternion.LookRotation(dir);
        beamGo.transform.localScale=new Vector3(.8f,.8f,length);
        if(Random.value<.5f)HuntCue.Burst(from+dir*length,new Color(1,.6f,.2f),4,Vector3.up*2);
        if(Time.time<nextBeamTick)return;
        nextBeamTick=Time.time+.25f;
        foreach(var p in Players())
        {
            var q=p.transform.position+Vector3.up;
            float along=Vector3.Dot(q-from,dir);
            if(along<0 || along>length)continue;
            if((q-(from+dir*along)).magnitude>1.1f)continue;
            BeamHits++;
            Deal(p,beam,from,q);
            StatusBearer.Apply(p,StatusKind.Burning);
        }
    }
    // 65. Mechanical Overdrive: each blow lands with recoil; the last is the brain's own contact.
    void Drive(string limb)
    {
        OverdriveStages++;
        var at=Brain.Motion.Point(limb);
        Tremor.Emit(at,14,transform);
        HuntCue.Burst(Ground(at)+Vector3.up*.2f,new Color(.55f,.5f,.44f),12,Vector3.up*1.4f);
        HuntCue.Burst(Brain.Motion.Point("Core"),new Color(.85f,.85f,.85f),6,-transform.forward*2+Vector3.up);
        foreach(var p in Players())
            if((p.transform.position+Vector3.up-at).magnitude<2.4f){Deal(p,overdrive,transform.position,p.transform.position+Vector3.up);}
    }
    // 66. The Last Furnace: three waves, each a different pattern marked across the floor before it bursts, the hall
    // flaring with it, then a kneeling slam. Every wave leaves somewhere to stand.
    void LastFurnace(MonsterStrike m,float t,float D)
    {
        flare=Mathf.Lerp(0,5,Mathf.Clamp01(t/(D*.8f)));
        for(int i=0;i<(hallLights?.Length??0);i++)if(hallLights[i])hallLights[i].intensity=hallBase[i]*(1.35f+.6f*Mathf.Clamp01(t/(D*.8f)))*(1+.15f*Mathf.Sin(Time.time*12));
        if(rumble)rumble.pitch=1.3f+.25f*Mathf.Clamp01(t/(D*.8f));
        if(Hall && Random.value<.08f){HallFlares++;var w=Hall.TransformPoint(new Vector3((Random.value<.5f?-1:1)*(World.plan.rooms[World.plan.boss].width*.5f-.6f),Random.Range(2f,8f),Random.Range(-25f,25f)));HuntCue.Burst(w,new Color(.85f,.85f,.85f),8,Vector3.up*2);}
        var c=Ground(transform.position);
        // Waves are marked 1.4 s ahead of their impacts (at .3, .46, .62 of the clip) and the slam at .8.
        if(stage==0 && t>D*.3f-1.4f){stage=1;Warn2();Pattern(c,0,1.4f);}
        if(stage==1 && t>D*.46f-1.4f){stage=2;Warn2();Pattern(c,1,1.4f);}
        if(stage==2 && t>D*.62f-1.4f){stage=3;Warn2();Pattern(c,2,1.4f);}
        if(stage==3 && t>=m.startup+m.active){stage=4;Tremor.Emit(c,45,transform);HuntCue.Burst(c+Vector3.up*.3f,new Color(1,.55f,.2f),50,Vector3.up*3);}
    }
    void Warn2()=>AudioCuePlayer.Play("FurnaceWarning",transform.position+Vector3.up*4,Bus.Combat,.8f,false,12);
    // 0: an outer band (safe close in); 1: close in (safe further out); 2: alternate quarters (safe in the others).
    void Pattern(Vector3 c,int kind,float delay)
    {
        var f=Flat(transform.forward).normalized;var r=Vector3.Cross(Vector3.up,f);
        if(kind==0)for(int i=0;i<8;i++){var d=Quaternion.Euler(0,i*45,0)*f;Mark(Floor(c+d*10),2.4f,delay,wave);}
        if(kind==1)Mark(c,6,delay,wave);
        if(kind==2)foreach(var q in new[]{f+r,-f-r})for(int k=1;k<=2;k++)Mark(Floor(c+q.normalized*k*3.6f),2.2f,delay,wave);
    }
}
