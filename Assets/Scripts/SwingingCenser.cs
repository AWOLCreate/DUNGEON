using System.Collections.Generic;
using UnityEngine;

// The Drowned Cathedral: a great censer on a chain, swung by nobody. The bronze is a heavy blow across the way in; the smoke that
// hangs behind it closes the throat of whoever breathes it (Silenced: no spell).
// Clues: the chain and its creak, the smoke, soot across the flagstones, the light of the coals moving on the walls.
// Counters: go by between two swings, and round the smoke; put the coals out with frost or water, and only the weight is left;
// or let the chain go at its stand (held E, Strength, or a heavy blow): it comes down where it hangs, coals and all.
// The drowned are at home in this smoke. A Penitent that stands in it forgets what it was roused by.
// Root: floor under the middle of the swing, which goes along x; the stand is off its east end.
public sealed class SwingingCenser : TrapVariant
{
    public override string Kind=>"censer";
    public float height=6,halfSpan=2.2f;
    public Transform pivot,arm,bowl;
    public TrapHandle stand;
    public bool Lit {get;private set;}=true;
    public float Angle {get;private set;}
    public float Period {get;private set;}
    public int Hushed {get;private set;}
    // The bowl's middle at the bottom of its swing; how long its smoke hangs, and how far it reaches.
    public const float Low=1.1f,Linger=3.6f,Cloud=1.05f;
    static readonly List<SwingingCenser> all=new();
    readonly List<(Vector3 at,float born)> trail=new();readonly Dictionary<Health,float> again=new();readonly Dictionary<Health,(Vector3 way,float until)> knocked=new();readonly List<Health> landed=new();
    float amplitude,length,phase,nextPuff,nextBreath,fall=-1,coals=-1;Vector3 dropFrom;Light glow;
    public override void Shape(System.Random rng){}
    protected override void Site(System.Random rng)
    {
        length=height-Low-.15f;amplitude=Mathf.Asin(Mathf.Clamp01(halfSpan/length))*Mathf.Rad2Deg;Period=Mathf.PI*2*Mathf.Sqrt(length/9.81f);phase=(float)rng.NextDouble()*Period;
        var w=KistaWorld.Live;
        pivot=new GameObject("Pivot").transform;pivot.SetParent(transform,false);pivot.localPosition=new Vector3(0,height-.15f,0);
        Part(pivot,PrimitiveType.Cube,Vector3.zero,new Vector3(.34f,.22f,.34f),"Graphite").name="Clue ring";
        arm=new GameObject("Arm").transform;arm.SetParent(pivot,false);
        // Links, turned a quarter each time.
        int links=Mathf.CeilToInt((length-.45f)/.19f);for(int k=0;k<links;k++)Part(arm,PrimitiveType.Cube,new Vector3(0,-.1f-k*.19f,0),new Vector3(.085f,.17f,.025f),"Graphite",false,new Vector3(0,k%2*90,0)).name="Clue chain";
        bowl=new GameObject("Bowl").transform;bowl.SetParent(arm,false);bowl.localPosition=new Vector3(0,-length,0);
        var body=w?w.Part("Censer",bowl):null;if(!body)body=Part(bowl,PrimitiveType.Sphere,Vector3.zero,Vector3.one*.7f,"Tin");
        foreach(var r in body.GetComponentsInChildren<Renderer>(true))r.name="Clue censer";
        var l=new GameObject("Coals");l.transform.SetParent(bowl,false);glow=l.AddComponent<Light>();glow.type=LightType.Point;glow.color=new Color(1,.55f,.25f);glow.range=7;glow.intensity=2.4f;glow.shadows=LightShadows.None;l.AddComponent<NearLight>();
        for(int k=-5;k<=5;k++)Part(transform,PrimitiveType.Cylinder,new Vector3(k/5f*halfSpan*.95f,.003f,((float)rng.NextDouble()-.5f)*.25f),new Vector3(.5f+(float)rng.NextDouble()*.35f,.003f,.4f+(float)rng.NextDouble()*.3f),"Ash").name="Clue soot";
        var foot=new Vector3(halfSpan+.7f,0,-.9f);
        var post=w?w.Part("CenserStand",transform):null;if(!post)post=Part(transform,PrimitiveType.Cylinder,Vector3.up*.6f,new Vector3(.2f,.6f,.2f),"Graphite");
        post.transform.localPosition=foot+(post.name=="Cylinder"?Vector3.up*.6f:Vector3.zero);
        // Its chain runs from the stand up to the ring in the roof.
        var a=foot+Vector3.up*1.05f;var b=pivot.localPosition;var line=Part(transform,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(.03f,(b-a).magnitude*.5f,.03f),"Graphite").transform;line.name="Clue haul chain";line.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);haul=line;
        stand=Handle(transform,foot+Vector3.up*.95f,"stand","Let the chain go",2.3f);
        Pose(State);
    }
    Transform haul;
    protected override void OnEnable(){base.OnEnable();all.Add(this);}
    protected override void OnDisable(){base.OnDisable();all.Remove(this);trail.Clear();knocked.Clear();}
    // Whether this place lies in incense: the drowned are quiet in it.
    public static bool Soothes(Vector3 at)
    {
        foreach(var c in all)if(c && c.Lit)foreach(var (p,_) in c.trail)if(new Vector2(p.x-at.x,p.z-at.z).sqrMagnitude<2.6f && Mathf.Abs(p.y-at.y)<2.4f)return true;
        return false;
    }
    protected override void Update()
    {
        base.Update();
        if(!arm)return;
        for(int i=trail.Count-1;i>=0;i--)if(Time.time-trail[i].born>Linger)trail.RemoveAt(i);
        if(glow)glow.intensity=Lit?2.1f+.6f*Mathf.PerlinNoise(Time.time*3,phase):0;
        if(fall>=0){Falling();Embers();return;}
        if(State==TrapState.Destroyed){Embers();return;}
        float t=Time.time+phase,was=Angle;
        Angle=amplitude*Mathf.Sin(t/Period*Mathf.PI*2);arm.localRotation=Quaternion.Euler(0,0,Angle);
        if(Mathf.Abs(Angle)<3 && Mathf.Abs(was)>=3)AudioCuePlayer.Play("CenserSwing",bowl.position,Bus.Environment,.45f);
        if(Lit && Time.time>=nextPuff){nextPuff=Time.time+.16f;var p=bowl.position;trail.Add((p,Time.time));SeaFoam.Mist(p,.5f,1,new Color(.78f,.74f,.66f,.30f));}
        if(!Host)return;
        // The bronze.
        var way=transform.right*Mathf.Sign(Angle-was);
        foreach(var h in Bodies(bowl.position,new Vector3(.42f,.46f,.42f),Quaternion.identity).ToArray())
        {
            if(again.TryGetValue(h,out float at) && Time.time<at || h.TryGetComponent<MonsterBrain>(out var mb) && Knows(mb))continue;
            again[h]=Time.time+Period*.4f;struck.Clear();Events++;Fired++;
            if(!Hit(h,bowl.position))continue;
            knocked[h]=(way,Time.time+.4f);AudioCuePlayer.Play("CenserHit",bowl.position,Bus.Combat,.7f);
        }
        if(knocked.Count>0)
        {
            landed.Clear();foreach(var (h,k) in knocked){float left=(k.until-Time.time)/.4f;if(left<=0 || !SeaPush.Move(h,k.way*4.6f*left*Time.deltaTime))landed.Add(h);}
            foreach(var h in landed)knocked.Remove(h);
        }
        if(Lit && Time.time>=nextBreath){nextBreath=Time.time+.35f;Breathe();}
        if(Struck(stand.transform.position,out bool heavy,out _) && heavy)Drop("strike");
    }
    void Breathe()
    {
        for(int i=Health.Active.Count-1;i>=0;i--)
        {
            if(i>=Health.Active.Count)continue;var h=Health.Active[i];if(!h || h.IsDead || Boss(h))continue;
            var at=h.transform.position;if((at-transform.position).sqrMagnitude>36 || h.TryGetComponent<MonsterBrain>(out var b) && b.data.tribe is Tribe.Penitent or Tribe.VigilSaint or Tribe.Immured or Tribe.SeaBishop)continue;
            foreach(var (p,_) in trail)if(new Vector2(p.x-at.x,p.z-at.z).sqrMagnitude<Cloud*Cloud && p.y-at.y<2.4f && p.y>at.y){Hushed++;StatusBearer.Apply(h,StatusKind.Silenced,data.statusScale);break;}
        }
    }
    // The chain let go: it comes down from wherever it hangs.
    void Drop(string by)
    {
        if(State==TrapState.Destroyed)return;
        dropFrom=bowl.position;bowl.SetParent(transform,true);foreach(Transform c in arm)c.gameObject.SetActive(false);if(haul)haul.gameObject.SetActive(false);
        fall=Time.time;Break(by);AudioCuePlayer.Play("Lash",stand.transform.position,Bus.Environment,.7f);
    }
    void Falling()
    {
        float t=Time.time-fall,down=.5f*9.81f*t*t,floor=transform.position.y+.42f;var p=dropFrom+Vector3.down*down;
        if(p.y>floor){bowl.position=p;return;}
        p.y=floor;bowl.position=p;bowl.rotation=Quaternion.Euler(0,40,62);fall=-1;struck.Clear();
        AudioCuePlayer.Play("CenserFall",p,Bus.Environment,.95f);Stimulus.Emit(p,transform,NoiseKind.Mechanism,85);
        if(!Host)return;
        foreach(var h in Bodies(p+Vector3.up*.4f,new Vector3(1.2f,1,1.2f),Quaternion.identity).ToArray())Hit(h,p,1.9f);
        if(Lit && CathedralEcology.Depth(p)<.05f)coals=Time.time+7;
        Lit=false;
    }
    // What it held burns on the floor for a while.
    float nextEmber;
    void Embers()
    {
        if(coals<0 || Time.time>=coals || Time.time<nextEmber)return;
        nextEmber=Time.time+.3f;var c=bowl.position;c.y=transform.position.y;
        SeaFoam.Mist(c+Vector3.up*.15f,.9f,2,new Color(1,.5f,.2f,.35f));if(!Host)return;
        foreach(var h in Bodies(c+Vector3.up*.6f,new Vector3(1.4f,.8f,1.4f),Quaternion.identity).ToArray())if(CathedralEcology.Depth(h.transform.position)<.05f)StatusBearer.Apply(h,StatusKind.Burning,.5f);
    }
    protected override void Payload(string by){}
    protected override void Spell(AbilityDefinition a,Vector3 at)
    {
        if(State==TrapState.Destroyed || a.id==null || (at-transform.position).sqrMagnitude>30)return;
        if(a.id.Contains("frost") || a.id.Contains("ice") || a.id.Contains("water") || a.id.Contains("glaci")){if(!Lit)return;Lit=false;trail.Clear();SeaFoam.Mist(bowl.position,.8f,8);AudioCuePlayer.Play("CandleOut",bowl.position,Bus.Environment,.7f);Learn();}
        else if(Fiery(a))Lit=true;
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>"Let the chain go";
    public override void Work(TrapHandle h,PlayerAttack who)=>Drop("player");
    protected override void Pose(TrapState s)
    {
        if(s!=TrapState.Destroyed || !arm)return;
        Lit=false;foreach(Transform c in arm)if(c!=bowl)c.gameObject.SetActive(false);if(haul)haul.gameObject.SetActive(false);
        bowl.SetParent(transform,false);bowl.localPosition=new Vector3(0,.42f,0);bowl.localRotation=Quaternion.Euler(0,40,62);
    }
}
