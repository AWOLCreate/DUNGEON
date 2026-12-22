using System.Collections.Generic;
using UnityEngine;

// Section 41: falling debris. A cracked stretch of roof held up by a split timber prop. Clue: dust sifting down from
// the cracks every few seconds, grit and pebbles on the floor below, the bowed, split prop. It gives under a heavy
// enough load passing beneath (TrapWeight: a player's own weight plus what they carry), or when the prop is struck.
// Counters: look up (inspect), carry less (a lightly laden player passes; data.threshold kg), knock the prop out from
// beside it to bring the roof down from safety, shore the prop up (Strength assists: Disabled), or go round.
// Spent once it has fallen; the rubble has no collider. Root: floor under the middle; ceiling: height of the roof.
public sealed class FallingDebris : TrapVariant
{
    public override string Kind=>"debris";
    public float ceiling=5.6f;
    public Transform prop;
    public TrapHandle shore;
    public readonly List<Transform> chunks=new();
    public float Load0 {get;private set;}
    ParticleSystem dust;
    float fallAt=-1,nextDust;
    readonly List<(Vector3 from,Vector3 to)> drop=new();
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        float r=data.radius;
        for(int k=0;k<4;k++)
            Part(transform,PrimitiveType.Cube,new Vector3(((float)rng.NextDouble()-.5f)*r,ceiling-.01f,((float)rng.NextDouble()-.5f)*r),new Vector3(.03f,.01f,.9f+(float)rng.NextDouble()*.6f),"Night",false,new Vector3(0,(float)rng.NextDouble()*180,0)).name="Clue crack";
        for(int k=0;k<9;k++)
            Part(transform,PrimitiveType.Sphere,new Vector3(((float)rng.NextDouble()-.5f)*r*1.6f,.03f,((float)rng.NextDouble()-.5f)*r*1.6f),Vector3.one*(.05f+(float)rng.NextDouble()*.06f),"Masonry").name="Clue pebble";
        for(int k=0;k<6;k++)
        {
            var c=Part(transform,PrimitiveType.Cube,new Vector3(((float)rng.NextDouble()-.5f)*r*1.4f,ceiling-.2f,((float)rng.NextDouble()-.5f)*r*1.4f),new Vector3(.5f,.35f,.45f)*(.8f+(float)rng.NextDouble()*.5f),"Masonry").transform;
            c.name="Chunk";chunks.Add(c);
        }
        prop=new GameObject("Prop").transform;prop.SetParent(transform,false);prop.localPosition=new Vector3(r+.5f,0,0);
        Part(prop,PrimitiveType.Cube,new Vector3(0,ceiling*.5f,0),new Vector3(.22f,ceiling,.22f),"Bark",true,new Vector3(0,0,4)).name="Clue split prop";
        Part(prop,PrimitiveType.Cube,new Vector3(-.02f,ceiling*.55f,.115f),new Vector3(.03f,ceiling*.35f,.01f),"Night").name="Clue split";
        var o=new GameObject("Dust");o.transform.SetParent(transform,false);o.transform.localPosition=new Vector3(0,ceiling-.05f,0);
        dust=o.AddComponent<ParticleSystem>();dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=dust.main;main.startLifetime=3;main.startSpeed=.05f;main.startSize=.05f;main.maxParticles=80;main.loop=false;main.playOnAwake=false;main.gravityModifier=.12f;main.startColor=new Color(.7f,.68f,.62f,.6f);
        var em=dust.emission;em.rateOverTime=0;var sh=dust.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(r,.02f,r);
        if(!FxFire.Grit(dust)){var m=Resources.Load<Material>("ExpeditionUnlit");if(m)o.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;}
        shore=Handle(prop,new Vector3(-.6f,.8f,0),"prop","Shore up the prop",2);
        Pose(State);
    }
    protected override void Update()
    {
        base.Update();
        if(!Host || !prop)return;
        if(Live)
        {
            if(Time.time>=nextDust){nextDust=Time.time+3.5f;if(dust)dust.Emit(10);}
            Load0=Weigh(out var who);
            if(Load0>=data.threshold)Fire(who);
            else if(Struck(prop.position+Vector3.up*1.1f,out bool heavy,out _) )Fire("strike");
        }
        if(fallAt<0)return;
        float t=Time.time-fallAt;if(t<0)return;
        bool down=true;
        for(int k=0;k<chunks.Count && k<drop.Count;k++)
        {
            float tk=Mathf.Max(0,t-k*.05f),fell=.5f*9.81f*tk*tk,h=drop[k].from.y-drop[k].to.y;
            if(fell<h)down=false;
            var p=drop[k].from;p.y-=Mathf.Min(fell,h);chunks[k].position=p;
            if(fell>=h-1.8f)foreach(var b in Bodies(new Vector3(p.x,drop[k].to.y+1,p.z),new Vector3(.5f,1,.5f),Quaternion.identity))
                if(Hit(b,p))AudioCuePlayer.Play("Heavy",p,Bus.Combat,.55f);
        }
        if(down){fallAt=-1;AudioCuePlayer.Play("Collapse",transform.position,Bus.Environment,.6f);HuntCue.Burst(transform.position+Vector3.up*.3f,new Color(.55f,.52f,.47f),20,Vector3.up);}
    }
    // Every body under the cracked roof: what they weigh with what they carry. Weights of bodies passing together add.
    float Weigh(out string heaviest)
    {
        float total=0,most=0;heaviest="";
        foreach(var h in Bodies(transform.position+Vector3.up*1,new Vector3(data.radius,1,data.radius),transform.rotation))
        {
            if(Boss(h) || h.TryGetComponent<MonsterBrain>(out var m) && Knows(m))continue;
            float w=TrapWeight.Of(h);total+=w;if(w>most){most=w;heaviest=TrapWeight.Name(h);}
        }
        return total;
    }
    protected override void Payload(string by)
    {
        AudioCuePlayer.Play("Fracture",transform.position+Vector3.up*ceiling,Bus.Environment,.6f);
        AudioCuePlayer.Play("Groan",transform.position+Vector3.up*ceiling,Bus.Environment,.5f);
        Stimulus.Emit(transform.position,transform,NoiseKind.Landing,75);
        if(dust)dust.Emit(40);
        drop.Clear();
        var rng=new System.Random(seed+7);
        foreach(var c in chunks)drop.Add((c.position,transform.TransformPoint(c.localPosition.x,.18f,c.localPosition.z)));
        fallAt=Time.time+data.delay;
        if(prop)prop.localRotation=Quaternion.Euler(0,0,-14);
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>"Shore up the prop";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why){why=Live?"":"";return Live;}
    public override void Work(TrapHandle h,PlayerAttack who){AudioCuePlayer.Play("Wood",prop.position,Bus.Environment,.5f);Disable("player");}
    protected override void Pose(TrapState s)
    {
        if(s==TrapState.Triggered || s==TrapState.Destroyed)foreach(var c in chunks)c.localPosition=new Vector3(c.localPosition.x,.18f,c.localPosition.z);
    }
    protected override void Rearmed(){foreach(var c in chunks)c.localPosition=new Vector3(c.localPosition.x,ceiling-.2f,c.localPosition.z);if(prop)prop.localRotation=Quaternion.identity;}
}
