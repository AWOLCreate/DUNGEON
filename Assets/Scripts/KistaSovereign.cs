using UnityEngine;
using UnityEngine.AI;

public sealed partial class KistaSovereign:MonoBehaviour
{
    public EnemyPosture posture=new(3);
    public Health Life {get;private set;}
    public string Phase {get;private set;}="Throne";
    public MonsterStrike Attack {get;private set;}
    public float Age=>Time.time-since;
    public bool Active=>Attack!=null && Age>=Attack.startup && Age<Attack.startup+Attack.active;
    MonsterDefinition data;
    internal MonsterMotion Motion=>motion;
    float nextTarget;
    MonsterMotion motion;
    Transform hall;
    KistaWorld world;
    CapsuleCollider hull;
    PlayerAttack actor;
    Health target;
    float since,foot,next,turn;
    int pattern;
    bool hit,invited,paid;
    Vector3 prior;
    // Indices into the Regent's attacks. Reap always carries its reverse strike (Royal Decree); 9 starts Crownfall.
    readonly int[] order={0,1,0,3,7,9,1,0,7,3,9};
    // Phase VIII+ Phase I attacks. Readable state is public so the trials can check it without guessing.
    public Vector3 Landing {get;private set;}
    public Vector3 FractureOrigin {get;private set;}
    public Vector3 FractureHeading {get;private set;}
    public float FractureLength {get;private set;}
    public float FractureFront {get;private set;}
    public GameObject Telegraph {get;private set;}
    public string LastLanding {get;private set;}="";
    public int Sparks {get;private set;}
    public int Counters {get;private set;}
    public string Playing=>motion?.Clip;
    public float DecreeHold {get;private set;}
    public bool DecreeBaited {get;private set;}
    public bool Opening=>Attack==null && Time.time<openUntil;
    float openUntil;
    public bool InStance=>Phase=="Reprisal";
    // The range moves wait for the opening rotation; trials skip it rather than sit through five attacks.
    public void SkipOpening()=>pattern=Mathf.Max(pattern,5);
    Vector3 launch;
    GameObject figure;
    Transform crack;
    Light glow;
    float descentReady,advanceReady,reprisalReady,flurryAt,spark;
    int flurry;
    bool provoked;
    MonsterStrike Strike(string id)=>System.Array.Find(data.attacks,a=>a.id==id);
    public void Bind(KistaWorld w,Transform room,MonsterDefinition d)
    {
        data=d;world=w;hall=room;
        actor=DungeonParty.Local<PlayerAttack>();
        if(actor)target=actor.GetComponent<Health>();
        var visual=figure=Instantiate(d.prefab,transform,false);
        motion=new MonsterMotion(visual,d);
        Life=gameObject.AddComponent<Health>();Life.ConfigureState(d.hp,d.hp,false);
        Life.Died+=Die;Life.Impact+=React;
        hull=gameObject.AddComponent<CapsuleCollider>();hull.height=4.34f;hull.radius=.95f;hull.center=Vector3.up*2.17f;
        hull.enabled=false;
        glow=new GameObject("Reprisal glow").AddComponent<Light>();glow.transform.SetParent(transform,false);
        glow.type=LightType.Point;glow.color=new(.35f,.65f,1);glow.range=4.5f;glow.shadows=LightShadows.None;glow.enabled=false;
        Enter("Throne");
        for(int i=0;i<7;i++)motion.Play("Throne",0);
    }
    void Enter(string name)
    {
        // Cut short in the air (a break, a lost target): come down where he is instead of hanging there.
        if(Attack!=null && (Attack.id=="Descent" || Attack.id=="Fall") && transform.position.y>Landing.y+.05f &&
           NavMesh.SamplePosition(transform.position,out var ground,6,NavMesh.AllAreas))transform.position=ground.position;
        if(Telegraph)Destroy(Telegraph);
        Telegraph=null;crack=null;
        if(glow)glow.enabled=false;
        Attack=null;Phase=name;since=Time.time;hit=false;released=false;
    }
    // Starts one named move now, as if it were his choice. The trials use it; so does the range logic.
    public void Command(string id)
    {
        if(id=="Reprisal"){Enter("Reprisal");reprisalReady=Time.time+9;AudioCuePlayer.Play("Brace",transform.position,Bus.Attacks,.8f);return;}
        var move=Strike(id);
        if(move==null)return;
        Enter(move.id);Attack=move;prior=motion.Point("Tip");
        var to=target?Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up):transform.forward;
        if(to.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(to);
        if(id=="Descent")
        {
            launch=transform.position;
            var at=target?target.transform.position:transform.position+transform.forward*6;
            Landing=NavMesh.SamplePosition(at,out var ground,2,NavMesh.AllAreas)?ground.position:at;
            Telegraph=RoyalMark.Descent(Landing,move.reach,Strike("DescentWave").reach,Landing.y);
            RoyalHazard.Share("descent",id,Landing,move.reach,Strike("DescentWave").reach,move.startup);
            LastLanding="";
        }
        else if(id=="Thronebreaker")
        {
            FractureHeading=transform.forward;
            FractureOrigin=transform.position+FractureHeading*.9f;
            FractureLength=move.reach;FractureFront=0;
            // The fracture stops at the first wall; creatures and players do not stop it.
            foreach(var h in Physics.RaycastAll(FractureOrigin+Vector3.up*.6f,FractureHeading,move.reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!h.collider.GetComponentInParent<Health>() && !h.collider.GetComponentInParent<CharacterController>())FractureLength=Mathf.Min(FractureLength,h.distance);
            Telegraph=RoyalMark.Fracture(FractureOrigin,FractureHeading,FractureLength,move.radius,out crack);
            RoyalHazard.Share("fracture",id,FractureOrigin,FractureHeading.x,FractureHeading.z,FractureLength,move.radius,move.startup+move.active);
        }
        else if(id=="Advance")Sparks=0;
        else Prepare(id,move);
        AudioCuePlayer.Play(move.blockable?"Sweep":"Decree",transform.position,Bus.Attacks,.74f);
    }
    // A heavy blow, a running blow or a leaping blow. Light, measured attacks are the answer to the stance.
    public static bool Reckless(CombatImpact impact)
    {
        var fighter=impact.source?impact.source.GetComponent<CombatController>():null;
        var move=fighter?fighter.Attack:null;
        return move!=null && (move.heavy || move.context==AttackContext.Sprint || move.context==AttackContext.Air);
    }
    internal void Invite(PlayerAttack candidate)
    {
        var pt=hall.InverseTransformPoint(candidate.transform.position);
        if(Phase!="Throne" || Mathf.Abs(pt.x)>=10 || pt.z<=2 || pt.z>=24 || pt.y<-.6f || pt.y>=6)return;
        invited=true;actor=candidate;target=candidate.GetComponent<Health>();
        Challenge();
    }
    public void Challenge()
    {
        if(!invited || Phase!="Throne" || world.plan.defeated || !actor.GetComponent<CombatController>().CanInteract)return;
        world.plan.awake=true;Enter("Rise");
        AudioCuePlayer.Play("Arise",transform.position,Bus.Voices,.93f);
    }
    public void Parry(MonsterStrike move)
    {
        if(!Active || move!=Attack || !hit)return;
        Enter(posture.Add(posture.parry,transform.position+Vector3.up*2)?"Break":"Recoil");
    }
    void React(CombatImpact impact)
    {
        if(Awakening)return;
        if(Life.IsDead || !hull.enabled || posture.Broken)return;
        if(Phase=="Reprisal" && Reckless(impact))
        {
            var by=impact.source.GetComponent<Health>();
            if(by){target=by;actor=impact.source.GetComponent<PlayerAttack>()??actor;}
            Counters++;
            HuntCue.Burst(motion.Point("Tip"),new(.4f,.75f,1),10);
            Command("Counter");
            return;
        }
        if(impact.source && impact.source.GetComponent<CombatController>())
        {
            if(Time.time-flurryAt>1.8f)flurry=0;
            flurry++;flurryAt=Time.time;
            if(flurry>=3)provoked=true;
        }
        if(posture.Hit(impact))Enter("Break");
        else if(Phase=="Idle" && Time.time>next){Enter("Hit");next=Time.time+1.4f;}
    }
    // ---- Phase VIII+ item 89: The King's Awakening. Once, at the threshold: kneel, plant the sword, the hall
    // falls quiet, the azure braziers flare, light breaks through the armour, and he rises in a new stance.
    // He cannot be harmed from the kneel to the end of the rise, and the screen says so.
    [Range(.1f,.9f)] public float awakeningThreshold=.5f;
    public int Stage {get;private set;}=1;
    public int Awakenings {get;private set;}
    public bool Awakening=>Phase=="Kneel" || Phase=="Hush" || Phase=="Awaken";
    public bool Unbound=>aura;
    string Rest=>Stage==2?"Unbound":"Idle";
    GameObject aura;
    readonly System.Collections.Generic.List<GameObject> seams=new();
    Light heart;
    bool planted;
    float mote;
    void Awaken()
    {
        Stage=2;Awakenings++;
        Enter("Kneel");
        posture.Clear();provoked=false;flurry=0;planted=false;
        Life.Invulnerable=true;
        AudioCuePlayer.Play("Toll",transform.position,Bus.Voices,.9f);
    }
    void Transition()
    {
        Life.Invulnerable=true;
        if(Phase=="Kneel")
        {
            motion.Play("Kneel",Age/1.8f);
            if(!planted && Age>=1.1f)
            {
                planted=true;
                var tip=motion.Point("Tip");
                AudioCuePlayer.Play("Break",tip,Bus.Attacks,.95f);
                HuntCue.Burst(new Vector3(tip.x,transform.position.y+.1f,tip.z),new(.6f,.56f,.5f),16,Vector3.up);
            }
            if(Age>=1.8f)Enter("Hush");
            return;
        }
        if(Phase=="Hush")
        {
            motion.Play("Awaken",0);
            AudioCuePlayer.Quiet(Mathf.Clamp01(Age/.35f));
            if(Age>=1.3f){Enter("Awaken");AudioCuePlayer.Play("Arise",transform.position,Bus.Voices,.96f);}
            return;
        }
        motion.Play("Awaken",Age/2.8f);
        AudioCuePlayer.Quiet(1-Mathf.Clamp01(Age/.7f));
        KistaWorld.RoyalSurge=Mathf.Clamp01(Age/1.4f);
        if(!aura && Age>=.7f){Kindle();RoyalHazard.Share("surge","",transform.position,1);}
        if(aura && Time.time>=mote)
        {
            mote=Time.time+.07f;
            HuntCue.Burst(motion.Point("Spine")+Random.insideUnitSphere*.5f,new(.35f,.7f,1),4);
        }
        if(Age>=2.8f)
        {
            AudioCuePlayer.Quiet(0);
            Life.Invulnerable=false;
            Enter("Idle");next=Time.time+.6f;nextTarget=0;
        }
    }
    // Azure light breaking through the seams of the armour: the look of the second phase.
    void Kindle()
    {
        aura=new GameObject("Unbound aura");aura.transform.SetParent(transform,false);
        var source=Resources.Load<Material>("ExpeditionUnlit");
        var azure=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        azure.color=new Color(.35f,.75f,1)*2.4f;
        foreach(var (joint,scale,offset) in new[]{("Spine",new Vector3(.5f,.06f,.06f),new Vector3(0,-.5f,.35f)),("Spine",new Vector3(.06f,.5f,.06f),new Vector3(0,-.55f,.55f)),
            ("ArmR",new Vector3(.05f,.32f,.05f),new Vector3(0,.3f,0)),("ArmL",new Vector3(.05f,.32f,.05f),new Vector3(0,.3f,0)),
            ("ThighL",new Vector3(.05f,.36f,.05f),new Vector3(0,.35f,-.1f)),("ThighR",new Vector3(.05f,.36f,.05f),new Vector3(0,.35f,-.1f)),
            ("Mask",new Vector3(.3f,.04f,.04f),new Vector3(0,.2f,-.42f))})
        {
            var bone=motion.Joint(joint);
            if(!bone)continue;
            var seam=GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(seam.GetComponent<Collider>());
            seam.name="Seam "+joint;seam.transform.SetParent(bone,false);
            seam.transform.localPosition=offset;seam.transform.localScale=scale;
            var r=seam.GetComponent<Renderer>();r.sharedMaterial=azure;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            seams.Add(seam);
        }
        heart=new GameObject("Unbound heart").AddComponent<Light>();
        heart.transform.SetParent(aura.transform,false);
        heart.type=LightType.Point;heart.color=new(.35f,.7f,1);heart.range=6;heart.intensity=3;heart.shadows=LightShadows.None;
    }
    void Smolder()
    {
        if(!heart)return;
        heart.transform.position=motion.Point("Spine")+transform.forward*.2f;
        heart.intensity=2.6f+Mathf.PingPong(Time.time*1.5f,1.2f);
        if(Time.time>=mote){mote=Time.time+.35f;HuntCue.Burst(motion.Point("Spine")+Random.insideUnitSphere*.6f,new(.35f,.7f,1),2);}
    }
    void OnDestroy()
    {
        KistaWorld.RoyalSurge=0;
        if(Awakening)AudioCuePlayer.Quiet(0);
    }
    void Die()
    {
        KistaWorld.RoyalSurge=0;AudioCuePlayer.Quiet(0);
        RoyalHazard.Share("surge","",transform.position,0);
        if(aura)Destroy(aura);
        foreach(var s in seams)if(s)Destroy(s);
        Enter("Death");world.plan.defeated=true;world.plan.awake=false;hull.enabled=false;
        AudioCuePlayer.Play("Funeral",transform.position,Bus.Voices,.94f);
    }
    void Update()
    {
        if(Life.IsDead)
        {
            motion.Play("Death",Age/2.14f);
            if(Age>2.12f && !paid)
            {
                paid=true;
                foreach(var key in new[]{"Diadem","Heart"})
                {
                    var item=Resources.Load<ItemDefinition>("Kista/Royal"+key);
                    var loot=Instantiate(item.worldPrefab,transform.position+Vector3.up+transform.right*(key=="Heart"?1:-1),Quaternion.identity);
                    loot.GetComponent<LootItem>().SetData(item.Create());
                }
            }
            return;
        }
        if(Stage==1 && Phase!="Throne" && Phase!="Rise" && Life.HealthPercent<=awakeningThreshold)Awaken();
        if(Awakening){Transition();return;}
        if(Life.Invulnerable)Life.Invulnerable=false;
        if(Stage==2)Smolder();
        if(DungeonParty.Host && Attack!=null && (!target || target.IsDead))
        {
            Enter("Idle");nextTarget=0;
        }
        if(DungeonParty.Host && Phase!="Throne" && Attack==null && Time.time>=nextTarget && (Stage==1 || !target || target.IsDead))
        {
            nextTarget=Time.time+1.7f;
            actor=DungeonParty.Nearest(transform.position);
            target=actor?actor.GetComponent<Health>():null;
        }
        if(!target || target.IsDead || RunManager.Instance && RunManager.Instance.EnemiesTemporarilyDisabled)return;
        var pt=hall.InverseTransformPoint(target.transform.position);
        invited=Mathf.Abs(pt.x)<10 && pt.z>2 && pt.z<24 && pt.y>=-.6f && pt.y<6;
        if(Phase=="Throne")
        {
            if(invited && Input.GetKeyDown(KeyCode.E) && !actor.GetComponent<CombatController>().MenuOpen)Challenge();
            return;
        }
        posture.Tick();
        if(Phase=="Rise")
        {
            motion.Play(Phase,Age/2.4f);
            if(Age>=2.4f){hull.enabled=true;Enter("March");}
            return;
        }
        if(Phase=="Break")
        {
            if(Age<.6f)motion.Play("Break",Age/.6f);
            else if(posture.Until-Time.time>.72f)motion.Play("Broken");
            else motion.Play("Recover",1-(posture.Until-Time.time)/.72f);
            if(!posture.Broken){Enter("Idle");next=Time.time+.4f;}
            return;
        }
        if(Phase=="Recoil" || Phase=="Hit")
        {
            motion.Play(Phase,Age/motion.Length(Phase));
            if(Age>motion.Length(Phase)){Enter("Idle");next=Time.time+.25f;}
            return;
        }
        var delta=Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up);
        if(Phase=="Decree")
        {
            // Held at the end of the sweep. A player who swings into the pause is answered at once.
            motion.Play("Return",0);
            var fighter=actor?actor.GetComponent<CombatController>():null;
            bool eager=fighter && fighter.Attack!=null && delta.magnitude<4.6f;
            if(eager || Age>=.38f){DecreeHold=Age;DecreeBaited=eager;Command("Return");}
            return;
        }
        if(Phase=="Reprisal")
        {
            // Sword drawn back across the body, blade lit: a held answer, not an attack.
            motion.Play("Reprisal",Age<.5f?Age/.5f*.3f:.3f+.4f*Mathf.PingPong((Age-.5f)*.5f,1));
            if(delta.sqrMagnitude>.02f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*90);
            glow.enabled=true;
            glow.transform.position=motion.Point("Tip");
            glow.intensity=2.4f+Mathf.PingPong(Age*4,1.2f);
            if(Age>2.6f){Enter("Idle");next=Time.time+.3f;}
            return;
        }
        if(Attack!=null)
        {
            var move=Attack;
            var (clip,from,to)=Span(move);
            motion.Play(clip,from+(to-from)*Progress(move));
            var tip=motion.Point("Tip");
            if(Unbound2(move.id))Drive(move,pt);
            else if(move.id=="Descent")
            {
                if(!hit)Leap(move);
                if(Active && !hit)Land(move,pt);
            }
            else if(move.id=="Thronebreaker")
            {
                if(Active && !hit && Fracture(move) && Mathf.Abs(pt.x)<19 && Mathf.Abs(pt.z)<29)
                {
                    hit=true;
                    var at=target.transform.position+Vector3.up;
                    target.ReceiveHit(new CombatImpact(transform,at,move.id,"Sovereign",move.damage,move.stagger,move.push,move,FractureHeading));
                    if(Attack==null)return;
                }
                if(Active && Time.time>=spark){spark=Time.time+.05f;HuntCue.Burst(FractureOrigin+FractureHeading*FractureFront+Vector3.up*.15f,new(.5f,.47f,.43f),5,Vector3.up);}
                if(Age>=move.startup && Age-Time.deltaTime<move.startup)AudioCuePlayer.Play("Break",FractureOrigin,Bus.Attacks,.95f);
            }
            else if(Active && !hit)
            {
                bool area=move.defense==Defense.None;
                var center=target.transform.position+Vector3.up;
                bool contact=area && delta.magnitude<move.reach;
#if DEVELOPMENT_BUILD
                if(DungeonParty.ForceThrone && !area)
                    Debug.Log($"CREW sweep {Phase} {Age:F3} at={transform.InverseTransformPoint(center)} hand={transform.InverseTransformPoint(motion.Point("HandR"))} tip={transform.InverseTransformPoint(tip)} sight={Clear(center)} parry={actor.GetComponent<CombatController>().Deflecting}");
#endif
                if(!area)
                {
                    var hand=motion.Point("HandR");
                    for(int i=0;i<6;i++)
                    {
                        var endpoint=Vector3.Lerp(prior,tip,i*.2f);
                        var dir=endpoint-hand;
                        var nearest=hand+dir*Mathf.Clamp01(Vector3.Dot(center-hand,dir)/Mathf.Max(.01f,dir.sqrMagnitude));
                        if((nearest-center).sqrMagnitude<1.22f){contact=true;break;}
                    }
                }
                if(contact && Mathf.Abs(pt.x)<19 && Mathf.Abs(pt.z)<29 && Clear(center))
                {
#if UNITY_EDITOR
                    if(Application.isBatchMode)Debug.Log($"VI contact {Phase} age {Age:F2} / {move.startup:F2} parrying {actor.GetComponent<CombatController>().Deflecting}");
#endif
                    hit=true;
                    target.ReceiveHit(new CombatImpact(transform,center,move.id,"Sovereign",move.damage,move.stagger,move.push,move,tip-prior));
                    if(Attack==null)return;
                }
            }
            else if(move.id=="Advance")Rush(move,delta);
            if(move.id=="Crownfall2" && delta.magnitude>2.4f)
            {
                // The repositioning beat: he steps in behind the blade to set up the overhead.
                var point=transform.position+delta.normalized*Mathf.Min(2.6f*Time.deltaTime,delta.magnitude-2.4f);
                if(NavMesh.SamplePosition(point,out var ground,.75f,NavMesh.AllAreas))transform.position=ground.position;
            }
            if(move.id=="Procession")Glide(move,delta);
            prior=tip;
            // Royal Decree: the sweep stops at its follow-through and holds there before the reverse strike.
            if(move.id=="Reap" && Age>=move.Duration*.72f){Enter("Decree");return;}
            if(Age>=move.Duration)
            {
                if(move.id=="Crownfall1"){Command("Crownfall2");return;}
                if(move.id=="Crownfall2"){Command("Crownfall3");return;}
                if(Chain(move))return;
                Enter("Idle");
                next=Time.time+(move.id=="Crownfall3"?1.35f:Stage==2?director.Recovery:.55f);
                // The overhead's long recovery is the opening the combination pays for.
                if(move.id=="Crownfall3")openUntil=next;
            }
            return;
        }
        if(Mathf.Abs(pt.x)>19 || Mathf.Abs(pt.z)>29){motion.Play(Rest);return;}
        float angle=Vector3.Angle(delta,transform.forward);
        if(delta.sqrMagnitude>.02f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*120);
        if(angle>42){motion.Play("Turn");return;}
        if(Stage==2 && !Puppet && !DungeonParty.Guest && Time.time>=next && Direct(delta.magnitude))return;
        // Range moves wait until the opening rotation has been shown once.
        if(Stage==1 && pattern>=5 && Time.time>=next && Clear(target.transform.position+Vector3.up))
        {
            float far=delta.magnitude;
            if(far>6.5f && far<15 && Time.time>=descentReady){descentReady=Time.time+11;Command("Descent");return;}
            if(far>4.2f && far<9.5f && Time.time>=advanceReady){advanceReady=Time.time+7;Command("Advance");return;}
        }
        if(Stage==1 && provoked && Time.time>=next && Time.time>=reprisalReady && delta.magnitude<6)
        {
            provoked=false;flurry=0;Command("Reprisal");return;
        }
        if(delta.magnitude>3.25f || !Clear(target.transform.position+Vector3.up))
        {
            if(Time.time>=turn)
            {
                turn=Time.time+.23f;
                var path=new NavMeshPath();
                if(NavMesh.CalculatePath(transform.position,target.transform.position,NavMesh.AllAreas,path) && path.corners.Length>1)
                    goal=path.corners[1];
                else goal=target.transform.position;
            }
            Walk(goal,Stage==2?4.3f:3.65f);return;
        }
        if(Time.time<next)
        {
            if(delta.magnitude<2.1f)Walk(transform.position-transform.forward+transform.right*.4f,1.9f);
            else motion.Play(Rest);
            return;
        }
        if(Stage==2){motion.Play(Rest);return;}
        Command(data.attacks[order[pattern++%order.Length]].id);
    }
    // Leaping in: lifts at .38 of the clip, comes down on the marked ground at the strike.
    void Leap(MonsterStrike move)
    {
        float lift=move.id=="Fall"?.44f:.95f;
        float u=Mathf.InverseLerp(lift,move.startup,Age);
        if(Age<lift)return;
        var flat=Vector3.Lerp(launch,Landing,u);
        transform.position=flat+Vector3.up*Mathf.Sin(u*Mathf.PI)*3.2f;
        var to=Vector3.ProjectOnPlane(Landing-launch,Vector3.up);
        if(to.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(to);
    }
    // One landing, one result: the blade's own ground hits harder; the ring beyond only shoves and stings.
    void Land(MonsterStrike move,Vector3 pt)
    {
        hit=true;
        transform.position=Landing;
        if(Telegraph)Destroy(Telegraph);
        AudioCuePlayer.Play("Break",Landing,Bus.Attacks,.9f);
        HuntCue.Burst(Landing+Vector3.up*.2f,new(.62f,.58f,.52f),18,Vector3.up);
        var wave=Strike(move.id=="Fall"?"FallWave":"DescentWave");
        // Everyone near the landing is judged once: inside the blade's ground, or in the ring, or clear.
        foreach(var body in RoyalHazard.Party())
        {
            var center=body.transform.position+Vector3.up;
            float d=Vector3.ProjectOnPlane(body.transform.position-Landing,Vector3.up).magnitude;
            var blow=d<move.reach?move:d<wave.reach?wave:null;
            if(body==target)LastLanding=blow==null?"Clear":blow==move?"Direct":"Wave";
            var local=hall.InverseTransformPoint(body.transform.position);
            if(blow==null || Mathf.Abs(local.x)>=19 || Mathf.Abs(local.z)>=29 || !Clear(center,body))continue;
            body.ReceiveHit(new CombatImpact(transform,center,blow.id,"Sovereign",blow.damage,blow.stagger,blow.push,blow,center-Landing));
        }
    }
    // The sword drags and throws sparks while he closes; the rising slash is an ordinary guardable blow.
    void Rush(MonsterStrike move,Vector3 delta)
    {
        if(Age<.6f || Age>=move.startup+.1f)return;
        if(delta.magnitude>2.2f)
        {
            var point=transform.position+delta.normalized*Mathf.Min(6.5f*Time.deltaTime,delta.magnitude-2.2f);
            if(NavMesh.SamplePosition(point,out var ground,.75f,NavMesh.AllAreas))transform.position=ground.position;
            transform.rotation=Quaternion.LookRotation(delta);
        }
        if(Age<move.startup-.1f && Time.time>=spark)
        {
            spark=Time.time+.06f;Sparks++;
            var tip=motion.Point("Tip");
            HuntCue.Burst(new Vector3(tip.x,transform.position.y+.05f,tip.z),new(1,.62f,.2f),4,Vector3.up);
            if(Sparks==1)AudioCuePlayer.Play("Scrape",tip,Bus.Attacks,.6f);
        }
    }
    // The crack runs out along the marked strip; only ground it has reached can hurt.
    bool Fracture(MonsterStrike move)
    {
        FractureFront=FractureLength*Mathf.Clamp01((Age-move.startup)/move.active);
        if(crack)
        {
            crack.localScale=new(move.radius*1.6f,.04f,Mathf.Max(.01f,FractureFront));
            crack.localPosition=Vector3.forward*FractureFront*.5f+Vector3.up*.02f;
        }
        var local=Quaternion.Inverse(Quaternion.LookRotation(FractureHeading))*(target.transform.position-FractureOrigin);
        return local.z>=-.4f && local.z<=FractureFront && Mathf.Abs(local.x)<move.radius+.35f && Mathf.Abs(local.y)<2;
    }
    Vector3 goal;
    bool Clear(Vector3 end)=>Clear(end,target);
    bool Clear(Vector3 end,Health who)
    {
        var src=transform.position+Vector3.up*1.7f;
        return !Physics.Linecast(src,end,out var h,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || h.collider.GetComponentInParent<Health>()==who;
    }
    void Walk(Vector3 goal,float speed)
    {
        var point=Vector3.MoveTowards(transform.position,goal,speed*Time.deltaTime);
        if(NavMesh.SamplePosition(point,out var ground,.75f,NavMesh.AllAreas))transform.position=ground.position;
        motion.Play(speed<2?"Sidestep":Stage==2?"Stride":"March");
        if(Time.time>foot){foot=Time.time+.55f;AudioCuePlayer.Play("BruteStep",transform.position,Bus.Footfalls,.71f);}
    }
    void OnGUI()
    {
        if(!target || target.IsDead || Life.IsDead)return;
        float width=Mathf.Min(Screen.width*.6f,540),x=(Screen.width-width)/2,y=Screen.height-118;
        if(Phase=="Throne")
        {
            if(invited)GUI.Box(new(x,y,width,32),"E    Challenge the Last Sovereign    /    Leave to withdraw");
            return;
        }
        var old=GUI.color;
        GUI.Box(new(x,y,width,42),data.title);
        GUI.color=new(.83f,.16f,.12f);GUI.DrawTexture(new(x+5,y+23,(width-10)*Life.HealthPercent,6),Texture2D.whiteTexture);
        GUI.color=old;posture.Meter(x+5,y+32,width-10);
        if(Awakening)GUI.Box(new(x,y-32,width,29),"THE KING AWAKENS    /    He cannot be harmed until he rises");
        else if(Phase=="Decree")GUI.Box(new(x,y-32,width,29),"ROYAL DECREE    /    Hold    /    the reverse strike is coming");
        else if(Opening)GUI.Box(new(x,y-32,width,29),"OPENING    /    Strike now");
        else if(Phase=="Reprisal")GUI.Box(new(x,y-32,width,29),"ROYAL REPRISAL    /    Heavy, running or leaping blows are answered    /    Strike light");
        else if(Attack!=null && Age<Attack.startup+Attack.active)
            GUI.Box(new(x,y-32,width,29),Hint(Attack));
    }
    static string Hint(MonsterStrike move)=>move.id switch
    {
        "Descent"=>"SOVEREIGN'S DESCENT    /    Unblockable    /    Leave the marked ground",
        "Thronebreaker"=>"THRONEBREAKER    /    Unblockable    /    Step off the line",
        "Advance"=>"KING'S ADVANCE    /    RMB   Guard    /    or roll past",
        "Reap"=>"ROYAL DECREE    /    RMB   Guard    /    a reverse strike follows",
        "Return"=>"ROYAL DECREE    /    Reverse strike    /    RMB   Guard",
        "Crownfall1"=>"CROWNFALL    /    Diagonal    /    RMB   Guard",
        "Fall"=>"FALLING KINGDOM    /    Leave each marked circle before he lands",
        "WaveHigh"=>"AZURE JUDGMENT    /    High crescent    /    Guard or dodge through",
        "WaveLow"=>"AZURE JUDGMENT    /    Low crescent    /    Jump it or dodge through",
        "WaveRise"=>"AZURE JUDGMENT    /    Rising crescent    /    Guard or dodge through",
        "Blades"=>"BLADES OF THE FALLEN    /    Leave the marked circles",
        "Procession"=>"PHANTOM PROCESSION    /    Only the lit blade is real    /    RMB   Guard",
        "Coronation"=>"THE FINAL CORONATION    /    Pass through the gaps; jump or dodge the last ring",
        "Echo"=>"ECHOES OF KISTA    /    Pale knights cut along their marks",
        "Shatter"=>"SHATTERED THRONE    /    Leave the cracked ground",
        "Crownfall2"=>"CROWNFALL    /    Low cut    /    RMB   Guard",
        "Crownfall3"=>"CROWNFALL    /    Overhead breaks guards    /    Roll or parry, then punish",
        "Counter"=>"REPRISAL    /    RMB   Guard",
        _=>move.blockable?move.id+"    /    RMB   Guard":"EDICT    /    Unblockable    /    Move away"
    };
}

// Ground marks for the Sovereign's area attacks. Flat, unlit, no colliders, gone when the move ends.
static class RoyalMark
{
    static Material ink;
    static Material Ink(Color c)
    {
        if(!ink)
        {
            var source=Resources.Load<Material>("ExpeditionUnlit");
            ink=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        }
        var m=new Material(ink){color=c};
        return m;
    }
    static Transform Slab(Transform parent,PrimitiveType shape,Color c,Vector3 scale,Vector3 local)
    {
        var g=GameObject.CreatePrimitive(shape);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent,false);
        g.transform.localPosition=local;g.transform.localScale=scale;
        var r=g.GetComponent<Renderer>();
        r.sharedMaterial=Ink(c);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }
    static void Ring(Transform parent,float radius,float width,Color c)
    {
        var line=parent.gameObject.AddComponent<LineRenderer>();
        line.loop=true;line.useWorldSpace=false;line.widthMultiplier=width;line.positionCount=48;
        line.sharedMaterial=Ink(c);line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;line.SetPosition(i,new(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}
    }
    public static GameObject Descent(Vector3 at,float direct,float wave,float floor)
    {
        var root=new GameObject("Descent mark");
        root.transform.position=new(at.x,floor+.04f,at.z);
        Slab(root.transform,PrimitiveType.Cylinder,new(.95f,.32f,.12f),new(direct*2,.005f,direct*2),Vector3.zero);
        var outer=new GameObject("Wave");outer.transform.SetParent(root.transform,false);
        Ring(outer.transform,wave,.12f,new(.9f,.6f,.25f));
        return root;
    }
    public static GameObject Fracture(Vector3 origin,Vector3 heading,float length,float half,out Transform crack)
    {
        var root=new GameObject("Thronebreaker mark");
        root.transform.SetPositionAndRotation(origin+Vector3.up*.04f,Quaternion.LookRotation(heading));
        Slab(root.transform,PrimitiveType.Cube,new(.55f,.2f,.1f),new(half*2,.005f,length),Vector3.forward*length*.5f);
        crack=Slab(root.transform,PrimitiveType.Cube,new(1.2f,.55f,.18f),new(half*1.6f,.04f,.01f),Vector3.up*.02f);
        return root;
    }
}

public sealed partial class KistaWorld
{
    public KistaSovereign King {get;private set;}
    partial void CreateKing(Transform hall)
    {
        var body=new GameObject("The Last Sovereign of Kista");
        body.transform.SetParent(transform,false);
        body.transform.SetPositionAndRotation(hall.TransformPoint(0,2,23.93f),Quaternion.LookRotation(-hall.forward));
        King=body.AddComponent<KistaSovereign>();
        King.Bind(this,hall,Resources.Load<MonsterDefinition>("Kista/Regent"));
    }
}
