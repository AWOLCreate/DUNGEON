using UnityEngine;
using UnityEngine.AI;

public sealed class KistaSovereign:MonoBehaviour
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
    readonly int[] order={0,1,0,2,3};
    public void Bind(KistaWorld w,Transform room,MonsterDefinition d)
    {
        data=d;world=w;hall=room;
        actor=DungeonParty.Local<PlayerAttack>();
        if(actor)target=actor.GetComponent<Health>();
        var visual=Instantiate(d.prefab,transform,false);
        motion=new MonsterMotion(visual,d);
        Life=gameObject.AddComponent<Health>();Life.ConfigureState(d.hp,d.hp,false);
        Life.Died+=Die;Life.Impact+=React;
        hull=gameObject.AddComponent<CapsuleCollider>();hull.height=4.34f;hull.radius=.95f;hull.center=Vector3.up*2.17f;
        hull.enabled=false;
        Enter("Throne");
        for(int i=0;i<7;i++)motion.Play("Throne",0);
    }
    void Enter(string name)
    {
        Attack=null;Phase=name;since=Time.time;hit=false;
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
        if(Life.IsDead || !hull.enabled || posture.Broken)return;
        if(posture.Hit(impact))Enter("Break");
        else if(Phase=="Idle" && Time.time>next){Enter("Hit");next=Time.time+1.4f;}
    }
    void Die()
    {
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
        if(DungeonParty.Host && Attack!=null && (!target || target.IsDead))
        {
            Enter("Idle");nextTarget=0;
        }
        if(DungeonParty.Host && Phase!="Throne" && Attack==null && Time.time>=nextTarget)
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
        if(Attack!=null)
        {
            var move=Attack;
            motion.Play(move.id,Age/move.Duration);
            var tip=motion.Point("Tip");
            if(Active && !hit)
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
            prior=tip;
            if(Age>=move.Duration)
            {
                Enter("Idle");next=Time.time+(order[pattern%order.Length]==2?.04f:.55f);
            }
            return;
        }
        if(Mathf.Abs(pt.x)>19 || Mathf.Abs(pt.z)>29){motion.Play("Idle");return;}
        float angle=Vector3.Angle(delta,transform.forward);
        if(delta.sqrMagnitude>.02f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),Time.deltaTime*120);
        if(angle>42){motion.Play("Turn");return;}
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
            Walk(goal,3.65f);return;
        }
        if(Time.time<next)
        {
            if(delta.magnitude<2.1f)Walk(transform.position-transform.forward+transform.right*.4f,1.9f);
            else motion.Play("Idle");
            return;
        }
        var action=data.attacks[order[pattern++%order.Length]];
        Enter(action.id);Attack=action;prior=motion.Point("Tip");
        AudioCuePlayer.Play(action.blockable?"Sweep":"Decree",transform.position,Bus.Attacks,.74f);
    }
    Vector3 goal;
    bool Clear(Vector3 end)
    {
        var src=transform.position+Vector3.up*1.7f;
        return !Physics.Linecast(src,end,out var h,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            || h.collider.GetComponentInParent<Health>()==target;
    }
    void Walk(Vector3 goal,float speed)
    {
        var point=Vector3.MoveTowards(transform.position,goal,speed*Time.deltaTime);
        if(NavMesh.SamplePosition(point,out var ground,.75f,NavMesh.AllAreas))transform.position=ground.position;
        motion.Play(speed<2?"Sidestep":"March");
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
        if(Attack!=null && Age<Attack.startup+Attack.active)
            GUI.Box(new(x,y-32,width,29),Attack.blockable?Attack.id+"    /    RMB   Guard":"EDICT    /    Unblockable    /    Move away");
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
