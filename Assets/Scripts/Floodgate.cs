using System.Collections.Generic;
using UnityEngine;

// The Drowned Cathedral: a floodgate. The sea stands behind a grating at the end of a walk; a proud flagstone out in the lane
// lets it go. The gate shivers, then a wall of water runs the length of the lane and takes with it whoever is in the way,
// friend or foe: a little harm in the water, more against whatever stops them.
// Clues: water weeping from under the gate, a fan of weed and silt before it, the flagstone.
// Counters: step round the flagstone; stand off the lane or behind something solid; jump the wave; let it go from beside the
// gate with a heavy blow, or with something dropped on the stone; pin the gate (held E, Strength); freeze it shut.
// It is the tide that sets it again: once spent it stays spent until the next flood has stood behind it.
// Root: floor at the wall; +z along the lane, into the room.
public sealed class Floodgate : TrapVariant
{
    public override string Kind=>"floodgate";
    public float reach=9,half=1.25f;
    public Transform plate,leaf;
    public TrapHandle pin;
    public bool Running {get;private set;}
    public int Swept {get;private set;}
    public int Slammed {get;private set;}
    public const float Height=1.25f,Speed=8.2f,Carry=.85f;
    readonly Vector2 plateHalf=new(.6f,.6f);
    readonly Dictionary<Health,float> carried=new();readonly List<Health> landed=new();
    float goAt=-1,firedAt=-99,lift;SeaWave wave;Renderer film;bool iced;
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        var w=KistaWorld.Live;
        void Clue(GameObject o,string name){if(o)foreach(var r in o.GetComponentsInChildren<Renderer>(true))r.name="Clue "+name;}
        var frame=w?w.Part("Floodgate",transform):null;if(frame)frame.transform.localPosition=new Vector3(0,0,.04f);Clue(frame,"gate");
        leaf=new GameObject("Leaf").transform;leaf.SetParent(transform,false);leaf.localPosition=new Vector3(0,0,.16f);
        var bars=w?w.Part("FloodgateLeaf",leaf):null;
        if(!bars)for(int k=-3;k<=3;k++)Part(leaf,PrimitiveType.Cube,new Vector3(k*.3f,1,0),new Vector3(.07f,2,.07f),"Graphite");
        Clue(leaf.gameObject,"bars");
        // It weeps: a film of water on the floor before it, and what the water leaves behind.
        var weep=GameObject.CreatePrimitive(PrimitiveType.Quad);ColliderStrip.Strip(weep);weep.name="Clue weep";weep.transform.SetParent(transform,false);
        weep.transform.localPosition=new Vector3(0,.012f,1.35f);weep.transform.localRotation=Quaternion.Euler(90,0,0);weep.transform.localScale=new Vector3(1.7f,2.3f,1);
        film=weep.GetComponent<Renderer>();film.sharedMaterial=SeaFoam.Water();film.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;SeaFoam.Tint(film,new Color(.30f,.46f,.44f,.55f));
        foreach(int s in new[]{-1,1}){var weed=w?w.Part("Sedge",transform):null;if(!weed)continue;weed.transform.localPosition=new Vector3(s*(.75f+(float)rng.NextDouble()*.3f),0,.45f+(float)rng.NextDouble()*.4f);weed.transform.localScale=Vector3.one*.5f;weed.transform.localRotation=Quaternion.Euler(0,rng.Next(360),0);Clue(weed,"weed");}
        plate=Plate(transform,new Vector3(0,0,reach*.55f),plateHalf);
        pin=Handle(transform,new Vector3(1.05f,1.1f,.55f),"pin","Pin the gate",2.3f);
        Pose(State);
    }
    protected override void Update()
    {
        base.Update();
        if(!leaf)return;
        float want=Running?2.05f:0;lift=Mathf.MoveTowards(lift,want,Time.deltaTime*(Running?9:1.1f));
        float shiver=goAt>=0?.012f*Mathf.Sin(Time.time*70):0;leaf.localPosition=new Vector3(shiver,lift,.16f);
        if(goAt>=0 && Random.value<Time.deltaTime*30)SeaFoam.Splash(transform.TransformPoint(Random.Range(-1f,1f),Random.Range(.05f,.5f),.3f),.2f,.3f,2);
        if(!Host)return;
        if(Live)
        {
            if(Load(plate,plateHalf,out var who)>=data.threshold)Fire(who==""?"weight":who);
            else if(Struck(transform.TransformPoint(0,1,.3f),out bool heavy,out _) && heavy)Fire("strike");
        }
        if(goAt>=0 && Time.time>=goAt){goAt=-1;Burst();}
        if(Running){Sweep();if(!wave)Running=false;}
        Drag();
        // The sea sets it again, when it has stood behind it a while.
        if(State==TrapState.Triggered && !Running && goAt<0 && Time.time-firedAt>14 && CathedralTide.Live && CathedralTide.Live.Level>.6f){Set(TrapState.Reset,"tide");Sink(plate,false);}
    }
    protected override void Payload(string by)
    {
        firedAt=Time.time;goAt=Time.time+data.delay;Sink(plate,true);
        AudioCuePlayer.Play("Portcullis",leaf.position+Vector3.up,Bus.Environment,.6f);
        Stimulus.Emit(leaf.position+Vector3.up,transform,NoiseKind.Mechanism,60);
    }
    void Burst()
    {
        if(State!=TrapState.Triggered)return;
        Running=true;
        wave=SeaWave.Send(transform.TransformPoint(0,.02f,.7f),transform.forward,half*2+.7f,Height,Speed,reach-.7f,.35f,.9f);wave.Open=Lets;
        SeaFoam.Splash(transform.TransformPoint(0,.4f,.4f),.9f,1.6f,34);
        AudioCuePlayer.Play("SeaWave",leaf.position+Vector3.up*.5f,Bus.Environment,.85f,false,26);
    }
    static readonly RaycastHit[] hits=new RaycastHit[8];
    static bool Lets(Vector3 from,Vector3 to)
    {
        var up=Vector3.up*.55f;var d=to-from;int n=Physics.RaycastNonAlloc(from+up,d.normalized,hits,d.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(!hits[i].collider.GetComponentInParent<Health>() && !hits[i].collider.GetComponentInParent<LootItem>())return false;
        return true;
    }
    void Sweep()
    {
        if(!wave)return;
        foreach(var h in Bodies(wave.transform.position+Vector3.up*.6f,new Vector3(half+.4f,.75f,.85f),transform.rotation).ToArray())
        {
            if(!wave.Over(h.transform.position) || h.TryGetComponent<MonsterBrain>(out var mb) && (Knows(mb) || CathedralEcology.AtHome(mb)))continue;
            if(!Hit(h,h.transform.position-transform.forward+Vector3.up*.6f))continue;
            Swept++;carried[h]=Time.time+Carry;
        }
    }
    // It takes them along, and is not gentle with them where it stops.
    void Drag()
    {
        if(carried.Count==0)return;
        landed.Clear();
        foreach(var (h,until) in carried)
        {
            float left=(until-Time.time)/Carry;if(!h || h.IsDead || left<=0){landed.Add(h);continue;}
            float speed=Mathf.Lerp(1,6.4f,left);if(SeaPush.Move(h,transform.forward*speed*Time.deltaTime))continue;
            landed.Add(h);if(speed<3)continue;
            Slammed++;TrapDamage.Deal(h,Mathf.RoundToInt(data.damage*.6f),this,h.transform.position+transform.forward*.4f+Vector3.up,.5f);
            AudioCuePlayer.Play("Heavy",h.transform.position+Vector3.up,Bus.Combat,.6f);
        }
        foreach(var h in landed)carried.Remove(h);
    }
    protected override void Spell(AbilityDefinition a,Vector3 at)
    {
        if(!Live || a.id==null || (at-transform.position).sqrMagnitude>20 || !(a.id.Contains("frost") || a.id.Contains("ice") || a.id.Contains("glaci")))return;
        iced=true;Disable("frost");SeaFoam.Tint(film,new Color(.75f,.9f,.95f,.8f));
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>State==TrapState.Disabled?iced?"Knock the ice off":"Draw the pin":"Pin the gate";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why)
    {
        why="";if(State==TrapState.Triggered){why="It has let its water go";return false;}
        return State!=TrapState.Destroyed;
    }
    public override void Work(TrapHandle h,PlayerAttack who)
    {
        AudioCuePlayer.Play("Metal",h.transform.position,Bus.Environment,.5f);
        if(State==TrapState.Disabled){iced=false;SeaFoam.Tint(film,new Color(.30f,.46f,.44f,.55f));Repair("player",out _);}else Disable("player");
    }
    protected override void Pose(TrapState s){if(plate)Sink(plate,s==TrapState.Triggered);}
    protected override void OnDisable(){base.OnDisable();carried.Clear();if(wave)Destroy(wave.gameObject);Running=false;goAt=-1;}
}
