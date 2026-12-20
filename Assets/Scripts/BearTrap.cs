using UnityEngine;

// Section 41: a bear trap. Iron jaws half buried in grit and straw, chained to a stake. Clue: a sliver of bright metal
// that catches the light, the chain and the stake (which also show the hinge side). A body that steps in it is bitten
// once and held (a creature tears free after data.holdSeconds; a player pries the jaws open). Counters: step round it,
// spring it from safety (a weighted thing dropped on it, or a blow), or release it safely from the correct side:
// worked from the hinge side (the chain's side) the springs are pinned (Disabled); from the jaw side it slips and
// snaps on the hand. Strength assists prying and pinning. A sprung trap can be set again by hand (Reset).
// Root: floor at the jaws; local -z is the hinge side (the stake).
public sealed class BearTrap : TrapVariant
{
    public override string Kind=>"jaws";
    public Transform jawA,jawB,stake;
    public TrapHandle hands;
    public Health Holding {get;private set;}
    public bool Sprung {get;private set;}
    public int Slips {get;private set;}
    public override void Shape(System.Random rng)
    {
        Part(transform,PrimitiveType.Cylinder,new Vector3(0,.008f,0),new Vector3(.75f,.012f,.75f),"Sand").name="Grit";
        jawA=new GameObject("Jaw A").transform;jawA.SetParent(transform,false);jawA.localPosition=new Vector3(0,.03f,.0f);
        jawB=new GameObject("Jaw B").transform;jawB.SetParent(transform,false);jawB.localPosition=new Vector3(0,.03f,0);
        foreach(var (jaw,s) in new[]{(jawA,1),(jawB,-1)})
            for(int k=-3;k<=3;k++)Part(jaw,PrimitiveType.Cube,new Vector3(k*.06f,.0f,s*.17f),new Vector3(.025f,.05f,.025f),"Tin").name=k==0?"Clue glint":"Tooth";
        stake=Part(transform,PrimitiveType.Cylinder,new Vector3(0,.12f,-.7f),new Vector3(.06f,.14f,.06f),"Graphite").transform;stake.name="Clue stake";
        for(int k=0;k<5;k++)Part(transform,PrimitiveType.Cube,new Vector3(0,.015f,-.15f-k*.11f),new Vector3(.03f,.02f,.07f),"Graphite").name="Clue chain";
        hands=Handle(transform,new Vector3(0,.3f,0),"hands","Pin the springs",1.8f);
    }
    // The bright sliver uses the same polished, dark metal as a tripwire: it shows only where light catches it.
    protected override void Site(System.Random rng){foreach(var r in GetComponentsInChildren<Renderer>())if(r.name=="Clue glint")r.sharedMaterial=Tripwire.Glint();Pose(State);}
    void Jaws(bool shut){if(!jawA)return;jawA.localRotation=Quaternion.Euler(shut?-80:0,0,0);jawB.localRotation=Quaternion.Euler(shut?80:0,0,0);Sprung=shut;}
    protected override void Update()
    {
        base.Update();
        if(!Host || !jawA)return;
        if(Live)
        {
            int n=Physics.OverlapSphereNonAlloc(transform.position+Vector3.up*.2f,data.radius,near,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n && Live;i++)
            {
                if(near[i].transform.IsChildOf(transform))continue;
                var h=near[i].GetComponentInParent<Health>();
                if(h)
                {
                    if(h.IsDead || Boss(h) || TrapWeight.Feet(h)-transform.position.y>.3f)continue;
                    var flat=Vector3.ProjectOnPlane(h.transform.position-transform.position,Vector3.up);
                    if(flat.magnitude>data.radius)continue;
                    if(h.TryGetComponent<MonsterBrain>(out var m) && Knows(m))continue;
                    Holding=h;Fire(TrapWeight.Name(h));break;
                }
                var item=near[i].GetComponentInParent<LootItem>();
                if(item && !item.Claimed && TrapWeight.Of(item)>=data.threshold){Holding=null;Fire("item");break;}
            }
            if(Live && Struck(transform.position+Vector3.up*.1f,out _,out _)){Holding=null;Fire("strike");}
        }
        if(Holding && (!TrapHold.Held(Holding) || Holding.IsDead))Holding=null;
    }
    protected override void Payload(string by)
    {
        Jaws(true);
        AudioCuePlayer.Play("Latch",transform.position,Bus.Combat,.7f);AudioCuePlayer.Play("Metal",transform.position,Bus.Environment,.55f);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,60);
        if(!Holding)return;
        Hit(Holding,transform.position+Vector3.up*.2f);
        bool player=Holding.GetComponent<PlayerAttack>();
        if(!Holding.IsDead)TrapHold.Grip(Holding,this,player?-1:data.holdSeconds);
    }
    // The hinge side is the stake's (local -z).
    // Sapper rank 3 (R41.9): the specialist's hands never slip, whichever side they work from.
    public bool HingeSide(PlayerAttack who)=>who && (Side(who.transform.position)<0 || ThiefArts.Rank("sapper")>=3);
    // Trapper (R51D.3): a jaw trap made safe can be taken up into the pack (an item, JawTrapItem) and set again elsewhere.
    public const string JawTrapItem="dungeon.JawTrap";
    public static bool Trapper=>ThiefArts.Rank("trapper")>0;
    public int TakenUp {get;private set;}
    public override string Verb(TrapHandle h,PlayerAttack who)=>Holding?"Pry the jaws open":State==TrapState.Disabled?(Trapper?"Take up the trap":"Pull the pin"):Sprung?"Set the jaws":"Pin the springs";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why){why="";return State!=TrapState.Destroyed;}
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        if(Holding)
        {
            // Prying from the jaw side lets them slip: one more bite before they open.
            if(!HingeSide(who) && Holding.gameObject!=who.gameObject){Slip(who);}
            TrapHold.Free(Holding);Holding=null;
            AudioCuePlayer.Play("Metal",transform.position,Bus.Environment,.5f);
            return;
        }
        if(State==TrapState.Disabled && Trapper && TakeUp(who))return;
        if(State==TrapState.Disabled){Repair("player",out _);return;}
        if(Sprung){Jaws(false);Repair("player",out _);AudioCuePlayer.Play("Latch",transform.position,Bus.Environment,.45f);return;}
        if(HingeSide(who)){Jaws(false);Disable("player");AudioCuePlayer.Play("Metal",transform.position,Bus.Environment,.4f);return;}
        // From the wrong side the springs slip and the jaws take the hand.
        Slip(who);
    }
    bool TakeUp(PlayerAttack who)
    {
        var bag=who?who.GetComponent<Inventory>():null;
        var def=Resources.Load<ItemDefinition>("Loadout/JawTrap");
        if(!bag || !def || !bag.AddItem(def.Create()))return false;
        TakenUp++;
        TrapLedger.Remove(id,"taken");Learn();
        AudioCuePlayer.Play("Metal",transform.position,Bus.Environment,.45f);
        gameObject.SetActive(false);
        return true;
    }
    // Set by a player (ThiefTools, Shift+Z with a jaw trap in the pack): theirs, and what it catches is credited to them.
    public static BearTrap SetBy(PlayerAttack who,Vector3 at,Quaternion facing)
    {
        if(!who)return null;
        int n=++placedByPlayers;
        var t=Spawn<BearTrap>(null,$"player.jaws{n}.{Time.frameCount}","player",at,facing,unchecked(Time.frameCount*31+n),PlayerOwner);
        t.setter=who.transform;
        PlayerOwned.Mark(t.gameObject,who.transform);
        return t;
    }
    static int placedByPlayers;
    void Slip(PlayerAttack who)
    {
        Slips++;
        var life=who.GetComponent<Health>();
        if(Live)Fire("slip");else{struck.Clear();Events++;}
        Jaws(true);
        if(life){struck.Remove(life);Hit(life,transform.position+Vector3.up*.3f,.5f);}
    }
    protected override bool PlayerMayRepair=>true;
    protected override void Rearmed(){Jaws(false);}
    protected override void Pose(TrapState s){Jaws(s==TrapState.Triggered);}
}
