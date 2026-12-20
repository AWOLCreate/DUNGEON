using UnityEngine;

// Section 41: a trapped chest (and its cursed kin, the reliquary). Clue: a bright new hinge on an old chest and a fine
// line running from the lid down the back into a hole; for the reliquary a seal of fine inscriptions and dark residue.
// Opened from the front while armed, a needle springs from the lock (poison; a curse for the reliquary). Counters:
// release it safely from the correct side — cut the line at the hinge from behind the chest (Dexterity assists) —
// or, for the reliquary, unbind the seal (Faith assists) or purify it with an existing purifying ability; or leave it.
// Its loot is taken once (TrapLedger.Remove): re-entering never refills it. Root: floor; local -z is the back.
public sealed class TrappedChest : TrapVariant
{
    public bool cursed;
    public override string Kind=>cursed?"reliquary":"chest";
    public Transform lid;
    public TrapHandle open,line;
    public bool Opened {get;private set;}
    public LootItem Spilt {get;private set;}
    public override void Shape(System.Random rng)
    {
        Part(transform,PrimitiveType.Cube,new Vector3(0,.3f,0),new Vector3(1.1f,.6f,.7f),cursed?"Graphite":"Bark",true).name="Body";
        for(int s=-1;s<=1;s+=2)Part(transform,PrimitiveType.Cube,new Vector3(s*.4f,.3f,0),new Vector3(.09f,.62f,.72f),"Bronze").name="Band";
        lid=new GameObject("Lid").transform;lid.SetParent(transform,false);lid.localPosition=new Vector3(0,.6f,-.35f);
        Part(lid,PrimitiveType.Cube,new Vector3(0,.09f,.35f),new Vector3(1.12f,.18f,.72f),cursed?"Graphite":"Bark",true).name="Lid board";
        Part(transform,PrimitiveType.Cube,new Vector3(0,.42f,.355f),new Vector3(.12f,.14f,.02f),"Brass").name="Lock";
        Part(transform,PrimitiveType.Cylinder,new Vector3(0,.4f,.367f),new Vector3(.03f,.005f,.03f),"Night",false,new Vector3(90,0,0)).name="Clue needle hole";
        // The tell: one hinge bright and new, and a fine line from the lid down the back into a hole.
        Part(transform,PrimitiveType.Cube,new Vector3(-.3f,.6f,-.36f),new Vector3(.14f,.06f,.03f),"Brass").name="Clue new hinge";
        Part(transform,PrimitiveType.Cube,new Vector3(.3f,.6f,-.36f),new Vector3(.14f,.06f,.03f),"Graphite").name="Old hinge";
        Part(transform,PrimitiveType.Cube,new Vector3(.05f,.42f,-.358f),new Vector3(.006f,.34f,.006f),"Tin").name="Clue line";
        Part(transform,PrimitiveType.Cylinder,new Vector3(.05f,.24f,-.36f),new Vector3(.03f,.005f,.03f),"Night",false,new Vector3(90,0,0)).name="Clue line hole";
        if(cursed)
        {
            for(int k=0;k<5;k++)Part(transform,PrimitiveType.Cube,new Vector3(-.3f+k*.15f,.605f,.2f),new Vector3(.1f,.004f,.01f),"Ink",false,new Vector3(0,k*31,0)).name="Clue inscription";
            Part(transform,PrimitiveType.Cylinder,new Vector3(0,.003f,0),new Vector3(1.6f,.002f,1.3f),"Night").name="Clue residue";
        }
        open=Handle(transform,new Vector3(0,.5f,.9f),"open","Open",1.8f);
        line=Handle(transform,new Vector3(0,.5f,-.9f),"line",cursed?"Unbind the seal":"Cut the line at the hinge",1.6f);
    }
    protected override void Site(System.Random rng)
    {
        foreach(var r in GetComponentsInChildren<Renderer>())if(r.name=="Clue line")r.sharedMaterial=Tripwire.Glint();
        // Creatures walk round it (the bake ignores trap parts).
        if(!TryGetComponent<UnityEngine.AI.NavMeshObstacle>(out var ob)){ob=gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();ob.shape=UnityEngine.AI.NavMeshObstacleShape.Box;ob.size=new Vector3(1.2f,.8f,.8f);ob.center=new Vector3(0,.4f,0);ob.carving=true;}
        Pose(State);
    }
    protected override void Payload(string by)
    {
        var who=DungeonParty.Local<PlayerAttack>();
        AudioCuePlayer.Play("Latch",transform.position,Bus.Environment,.55f);AudioCuePlayer.Play(cursed?"Primed":"Pierce",transform.position,Bus.Combat,.5f);
        // The needle reaches whoever stands at the lock.
        foreach(var h in Bodies(transform.TransformPoint(0,.9f,.9f),new Vector3(.7f,.9f,.6f),transform.rotation))Hit(h,transform.TransformPoint(0,.4f,.4f));
        if(cursed)HuntCue.Burst(transform.position+Vector3.up*.7f,new Color(.45f,.2f,.6f),16,Vector3.up);
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>h.role=="open"?"Open":cursed?"Unbind the seal":"Cut the line at the hinge";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why)
    {
        why="";
        if(Opened)return false;
        if(h.role=="line")return Live && who && (cursed || Side(who.transform.position)<-.2f);
        return true;
    }
    public override float HoldFor(TrapHandle h)=>h.role=="open"?.9f:base.HoldFor(h);
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        if(h.role=="line"){AudioCuePlayer.Play(cursed?"Arise":"Cut",h.transform.position,Bus.Environment,.45f);Disable("player");return;}
        // Opening from the front while it is armed springs the needle first.
        if(Live)Fire("player");
        Open(true);
    }
    protected override void Spell(AbilityDefinition a,Vector3 at)
    {
        if(cursed && Live && Purifying(a) && (at-transform.position).magnitude<(a.radius>0?a.radius:4)+2){HuntCue.Burst(transform.position+Vector3.up*.7f,new Color(1,.95f,.7f),14,Vector3.up);Disable("purified");}
    }
    // Opened once for good (TrapLedger "opened"); its loot lies where it spilt until someone takes it ("loot"), so a
    // re-entry shows the chest open, with the loot still there if nobody took it, and never fills it again.
    void Open(bool spill)
    {
        Opened=true;if(lid)lid.localRotation=Quaternion.Euler(-100,0,0);
        TrapLedger.Remove(id,"opened");
        if(!spill || Spilt || TrapLedger.Removed(id,"loot"))return;
        var spoils=DestinationDefinition.Active?.biome?.spoils;
        var rng=new System.Random(seed);
        var def=spoils!=null && spoils.Length>0?spoils[rng.Next(spoils.Length)]:null;
        if(!def || !def.worldPrefab)return;
        var o=Instantiate(def.worldPrefab,transform.TransformPoint(0,.75f,.55f),transform.rotation);
        if(o.TryGetComponent<LootItem>(out var item)){item.SetData(def.Create());Spilt=item;spilt=true;}
        AudioCuePlayer.Play("Coin",transform.position,Bus.World,.45f);
    }
    bool spilt;
    void Taken(){if(spilt && (!Spilt || Spilt.Claimed)){TrapLedger.Remove(id,"loot");spilt=false;Spilt=null;}}
    protected override void Update(){base.Update();if(Host)Taken();}
    protected override void Pose(TrapState s){if(TrapLedger.Removed(id,"opened"))Open(true);}
}
