using UnityEngine;

// Section 41: a crushing corridor. Two wall slabs hidden flush in the passage walls slide in when a pressure flagstone
// at either end of the stretch is stepped on. Clue: straight vertical seams in both walls, grooves worn in the floor
// along the wall bases, the proud flagstones. Counters: retreat (they take data.delay seconds to close), set it off
// from safety (a thrown thing on a flagstone), or jam the mechanism: a solid thing lying in the floor track stops the
// slabs a body's width apart (Disabled while it stays), or drive a wedge into the track by hand (Strength assists).
// A body caught when they meet takes one blow and is squeezed out of the nearer end, never left inside a wall.
// Re-arms by itself (data.rearm seconds after the slabs are home again). Root: floor, middle of the stretch; x across.
public sealed class CrushingWalls : TrapVariant
{
    public override string Kind=>"crusher";
    public float halfSpan=2.68f,length=3f;
    public Transform left,right,plateA,plateB;
    public TrapHandle wedge;
    public float Gap {get;private set;}
    public bool Jammed {get;private set;}
    float startedAt=-1;bool pressedA,pressedB;
    readonly Vector2 plateHalf=new(1.1f,.5f);
    const float closeTo=.45f,holdTime=1.2f,openTime=3f;
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        foreach(int s in new[]{-1,1})
        {
            var slab=new GameObject(s<0?"Left slab":"Right slab").transform;slab.SetParent(transform,false);
            Part(slab,PrimitiveType.Cube,new Vector3(s*.25f,1.6f,0),new Vector3(.5f,3.2f,length),"Masonry",true);
            if(s<0)left=slab;else right=slab;
            foreach(int e in new[]{-1,1})Part(transform,PrimitiveType.Cube,new Vector3(s*(halfSpan-.008f),1.6f,e*length*.5f),new Vector3(.012f,3.2f,.02f),"Night").name="Clue seam";
            Part(transform,PrimitiveType.Cube,new Vector3(s*(halfSpan-.35f),.003f,0),new Vector3(.06f,.004f,length+.2f),"Night").name="Clue groove";
        }
        plateA=Plate(transform,new Vector3(0,0,-length*.5f-.8f),plateHalf,"Plate A");
        plateB=Plate(transform,new Vector3(0,0,length*.5f+.8f),plateHalf,"Plate B");
        wedge=Handle(transform,new Vector3(-halfSpan+.45f,.6f,-length*.5f-.4f),"wedge","Drive a wedge into the track",2.2f);
        Place(0);
    }
    // 0 = home in the walls, 1 = closed.
    void Place(float u)
    {
        float x=Mathf.Lerp(halfSpan+.02f,closeTo*.5f+.0f,u);
        if(left)left.localPosition=new Vector3(-x,0,0);
        if(right)right.localPosition=new Vector3(x,0,0);
        Gap=2*x-0f;
    }
    float u;
    protected override void Update()
    {
        base.Update();
        if(!Host || !left)return;
        bool a=Load(plateA,plateHalf,out var whoA)>=data.threshold,b=Load(plateB,plateHalf,out var whoB)>=data.threshold;
        Sink(plateA,a);Sink(plateB,b);
        if(Live && (a && !pressedA || b && !pressedB)){if(Fire(a?whoA:whoB))startedAt=Time.time;}
        pressedA=a;pressedB=b;
        if(startedAt<0)
        {
            // Jammed by something left in the track: free again once it is taken away.
            if(Jammed && State==TrapState.Disabled && !wedged && Track()>=1){Jammed=false;Repair("timer",out _);}
            return;
        }
        float t=Time.time-startedAt,close=Mathf.Max(.3f,data.delay);
        float want=t<close?t/close:t<close+holdTime?1:Mathf.Clamp01(1-(t-close-holdTime)/openTime);
        // A solid thing in the track stops the slabs a body's width apart.
        float stop=Track();
        if(want>stop){want=stop;if(!Jammed && stop<1 && t<close){Jammed=true;Disable("jammed");}}
        u=want;
        Place(u);
        if(t<close && u>.05f)Squeeze();
        if(t>=close+holdTime+openTime){startedAt=-1;Place(0);u=0;if(Jammed && !wedged && Track()>=1){Jammed=false;Repair("timer",out _);}}
    }
    bool wedged;
    // How far the slabs can close before meeting something lying in the track (1 = nothing there).
    float Track()
    {
        if(wedged)return 0;
        int n=Physics.OverlapBoxNonAlloc(transform.TransformPoint(0,.35f,0),new Vector3(halfSpan-.1f,.33f,length*.5f),near,transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float best=1;
        for(int i=0;i<n;i++)
        {
            var item=near[i].GetComponentInParent<LootItem>();
            if(!item || item.Claimed)continue;
            // Wedged: the slabs stop with a body's width (1.2 m) between them.
            float x=Mathf.Max(.6f,Mathf.Abs(transform.InverseTransformPoint(item.transform.position).x));
            best=Mathf.Min(best,Mathf.InverseLerp(halfSpan+.02f,closeTo*.5f,x));
        }
        return best;
    }
    void Squeeze()
    {
        foreach(var h in Bodies(transform.TransformPoint(0,1,0),new Vector3(halfSpan,1,length*.5f),transform.rotation))
        {
            if(h.TryGetComponent<MonsterBrain>(out var m) && Knows(m))continue;
            float width=h.TryGetComponent<CharacterController>(out var cc)?cc.radius*2:h.TryGetComponent<CapsuleCollider>(out var cap)?cap.radius*2*h.transform.lossyScale.x:.7f;
            if(Gap>width+.05f)continue;
            Hit(h,h.transform.position+Vector3.up);
            AudioCuePlayer.Play("Heavy",h.transform.position,Bus.Combat,.55f);
            // Squeezed out of the nearer end of the stretch, onto the floor of the passage.
            var local=transform.InverseTransformPoint(h.transform.position);
            var outAt=transform.TransformPoint(new Vector3(0,local.y,Mathf.Sign(local.z==0?-1:local.z)*(length*.5f+.6f)));
            if(cc){cc.enabled=false;h.transform.position=outAt;cc.enabled=true;}else h.transform.position=outAt;
        }
    }
    protected override void Payload(string by)
    {
        AudioCuePlayer.Play("Groan",transform.position,Bus.Environment,.6f);
        AudioCuePlayer.Play("Collapse",transform.position,Bus.Environment,.4f);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,65);
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>wedged?"Pull the wedge out":"Drive a wedge into the track";
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Wood",h.transform.position,Bus.Environment,.5f);
        if(wedged){wedged=false;Repair("player",out _);}
        else{wedged=true;Disable("player");}
    }
    protected override void Pose(TrapState s){wedged=s==TrapState.Disabled;Place(0);}
}
