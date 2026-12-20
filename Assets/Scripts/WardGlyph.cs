using UnityEngine;

// Section 41: a magical rune. Fine inscriptions cut into the floor, filled with a faint residue; it does not glow
// until it wakes. A body that steps inside it wakes it: a hum (data.delay seconds), then a burst of cold on everyone
// within data.radius (one blow each, frostbite). Counters: avoid it (step round), set it off from safety (a thrown
// thing), dispel it with an existing compatible ability (any arcane ability cast close by, or purifying magic:
// Disabled), or scrape the inscription out by hand from its edge (Intelligence assists; slow without it). It
// recharges data.rearm seconds after a burst, data.charges times. Flying creatures do not touch it (none exist yet).
public sealed class WardGlyph : TrapVariant
{
    protected override void Site(System.Random rng){if(!glow)glow=transform.Find("Wake")?.GetComponent<Light>();if(glow)glow.enabled=false;}
    public override string Kind=>"glyph";
    public TrapHandle scrape;
    public bool Humming {get;private set;}
    float burstAt=-1;
    Light glow;
    const float trigger=.95f;
    public override void Shape(System.Random rng)
    {
        Part(transform,PrimitiveType.Cylinder,new Vector3(0,.002f,0),new Vector3(trigger*2.1f,.002f,trigger*2.1f),"Ash").name="Clue residue";
        for(int k=0;k<10;k++)
        {
            float a=k*36*Mathf.Deg2Rad;
            Part(transform,PrimitiveType.Cube,new Vector3(Mathf.Cos(a)*trigger*.85f,.004f,Mathf.Sin(a)*trigger*.85f),new Vector3(.012f,.003f,.32f),"Ink",false,new Vector3(0,-k*36,0)).name="Clue inscription";
        }
        for(int k=0;k<3;k++)Part(transform,PrimitiveType.Cube,new Vector3(0,.004f,0),new Vector3(.012f,.003f,trigger*1.3f),"Ink",false,new Vector3(0,k*60,0)).name="Clue inscription";
        glow=new GameObject("Wake").AddComponent<Light>();glow.transform.SetParent(transform,false);glow.transform.localPosition=Vector3.up*.4f;
        glow.type=LightType.Point;glow.color=new Color(.55f,.75f,1);glow.range=4;glow.intensity=2.5f;glow.shadows=LightShadows.None;glow.enabled=false;
        scrape=Handle(transform,new Vector3(0,.3f,-(trigger+.5f)),"scrape","Scrape out the inscription",1.4f);
    }
    protected override void Update()
    {
        base.Update();
        if(!Host)return;
        if(Live)
        {
            int n=Physics.OverlapSphereNonAlloc(transform.position+Vector3.up*.3f,trigger,near,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n && Live;i++)
            {
                if(near[i].transform.IsChildOf(transform))continue;
                var h=near[i].GetComponentInParent<Health>();
                if(h)
                {
                    if(h.IsDead || Boss(h) || TrapWeight.Feet(h)-transform.position.y>.3f)continue;
                    if(Vector3.ProjectOnPlane(h.transform.position-transform.position,Vector3.up).magnitude>trigger)continue;
                    if(h.TryGetComponent<MonsterBrain>(out var m) && Knows(m))continue;
                    Fire(TrapWeight.Name(h));break;
                }
                var item=near[i].GetComponentInParent<LootItem>();
                if(item && !item.Claimed && item.transform.position.y-transform.position.y<.5f){Fire("item");break;}
            }
        }
        if(Humming && Time.time>=burstAt)
        {
            Humming=false;glow.enabled=false;
            AudioCuePlayer.Play("Crush",transform.position,Bus.Combat,.6f);
            HuntCue.Burst(transform.position+Vector3.up*.3f,new Color(.6f,.8f,1),24,Vector3.up);
            foreach(var h in Bodies(transform.position+Vector3.up,new Vector3(data.radius,1,data.radius),Quaternion.identity))
                if(Vector3.ProjectOnPlane(h.transform.position-transform.position,Vector3.up).magnitude<=data.radius)Hit(h,h.transform.position+Vector3.up);
        }
    }
    protected override void Payload(string by)
    {
        Humming=true;burstAt=Time.time+data.delay;glow.enabled=true;
        AudioCuePlayer.Play("Primed",transform.position,Bus.Environment,.55f);
        Stimulus.Emit(transform.position,transform,NoiseKind.Magic,55);
    }
    // An existing compatible ability dispels it: any arcane ability released close by, or purifying magic.
    protected override void Spell(AbilityDefinition a,Vector3 at)
    {
        if(State==TrapState.Disabled || State==TrapState.Destroyed)return;
        bool fits=a.category==AbilityCategory.Arcane || Purifying(a);
        if(!fits || (at-transform.position).magnitude>(a.radius>0?a.radius:4)+3)return;
        Humming=false;glow.enabled=false;
        HuntCue.Burst(transform.position+Vector3.up*.2f,new Color(.8f,.85f,1),14,Vector3.up);
        AudioCuePlayer.Play("Arise",transform.position,Bus.Environment,.45f);
        Disable("dispelled");
    }
    public override string Verb(TrapHandle h,PlayerAttack who)=>"Scrape out the inscription";
    public override bool Workable(TrapHandle h,PlayerAttack who,out string why){why="";return Live;}
    public override void Work(TrapHandle h,PlayerAttack who){AudioCuePlayer.Play("Dig",h.transform.position,Bus.Environment,.45f);Break("scraped");}
    protected override void Pose(TrapState s){if(glow)glow.enabled=false;}
}
