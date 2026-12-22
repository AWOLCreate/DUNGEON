using System.Collections.Generic;
using UnityEngine;

// A candle at the feet of a saint. For as long as it burns it keeps the vigil in place of whoever lit it: what stands behind it cannot move, whether
// anybody has an eye on it or not (VigilSaint.cs). It is the one way to get out from under a statue that follows. Every saint in the cathedral will take
// one, those that are nothing but stone as well, and nothing tells anybody which is which.
// The candles are the Penitents', or come off a stand (CandleStand, below). They burn two minutes, gutter before they die, and the tide puts them out.
public sealed class SaintCandle : Interactable
{
    public const string Wax="cathedral.penitent.candle";
    public static readonly List<SaintCandle> Burning=new();
    [Tooltip("Seconds a candle burns, and how long before the end it is heard to gutter.")] public float burns=120,gutters=15;
    [Tooltip("How far before it the candle is set down.")] public float foot=.72f;
    [Tooltip("Water higher than this at its foot puts it out.")] public float drowns=.10f;
    public float Left {get;private set;}
    public bool Lit=>Left>0;
    public bool Guttering=>Lit && Left<gutters;
    public int LitTimes {get;private set;}
    // Nothing is lit before one that is coming apart.
    public System.Func<bool> Refuses;
    GameObject stub;Transform wax;Light lamp;ParticleSystem flame;float nextSputter,nextLook,tall=.1f;
    static Material tongue;static ItemDefinition item;
    public static ItemDefinition Item=>item?item:item=Resources.Load<ItemDefinition>(SeaBishop.Folder+"PenitentCandle");
    void Reset(){title="Light a candle at its feet";range=2.3f;holdSeconds=1.5f;}
    void Awake(){title="Light a candle at its feet";range=2.3f;holdSeconds=1.5f;}
    protected override void OnDisable(){base.OnDisable();if(stub)Destroy(stub);Burning.Remove(this);Left=0;}
    public override bool Shared=>true;
    public override Vector3 Point=>transform.position+transform.forward*(foot*.6f)+Vector3.up*.6f;
    public override string Verb(PlayerAttack who)=>Lit?"candle":title;
    public override string Clue=>Lit?Left<gutters?"It is nearly out":$"It keeps watch. About {Mathf.Max(1,Mathf.RoundToInt(Left/10))*10} seconds left":"Old wax at its feet. Somebody used to light one here every night";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(Refuses!=null && Refuses()){why="Too late";return false;}
        if(!base.Usable(who,out why))return false;
        if(Lit){why="Burning";return false;}
        if(Find(who,Wax)<0){why="Needs a Penitent's Candle";return false;}
        if(Wet(Spot)){why="It would drown";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who)
    {
        if(!who.TryGetComponent<Inventory>(out var bag) || !bag.Remove(Find(who,Wax),1))return;
        Light(burns);
        AudioCuePlayer.Play("CandleLight",Spot+Vector3.up*.12f,Bus.World,.8f,false,40);Stimulus.Emit(Spot,who.transform,NoiseKind.Drop,8);
    }
    Vector3 Spot
    {
        get
        {
            var at=transform.position+transform.forward*foot;
            return Physics.Raycast(at+Vector3.up*.9f,Vector3.down,out var hit,2.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform) && !hit.collider.GetComponentInParent<Health>()?hit.point:new Vector3(at.x,transform.position.y,at.z);
        }
    }
    bool Wet(Vector3 at)=>CathedralEcology.Depth(at)>drowns;
    public void Light(float seconds)
    {
        if(seconds<=0){Snuff(false);return;}
        Left=seconds;LitTimes++;if(!Burning.Contains(this))Burning.Add(this);if(!stub)Stand();nextSputter=0;LightProbe.Refresh();RoyalHazard.Share("saint","candle",transform.position,seconds);
    }
    // Out, for whatever reason.
    public void Snuff(bool heard=true)
    {
        if(!Lit && !stub)return;
        Left=0;Burning.Remove(this);LightProbe.Refresh();RoyalHazard.Share("saint","candle",transform.position,0);
        if(heard && stub){AudioCuePlayer.Play("CandleOut",stub.transform.position+Vector3.up*.1f,Bus.World,.7f,false,40);SeaFoam.Mist(stub.transform.position+Vector3.up*(tall+.03f),.14f,4,new Color(.7f,.7f,.7f,.3f));}
        // What is left of it is wax.
        if(lamp)Destroy(lamp.gameObject);if(flame)flame.Stop(true,ParticleSystemStopBehavior.StopEmitting);
        if(stub)Destroy(stub,14);stub=null;wax=null;lamp=null;flame=null;
    }
    // The candle itself: a stub of a Penitent's, stood in its own wax, with a flame that is this one's own.
    void Stand()
    {
        stub=new GameObject("Candle");stub.transform.SetPositionAndRotation(Spot,Quaternion.Euler(0,Random.value*360,0));if(transform.parent)stub.transform.SetParent(transform.parent,true);
        var look=Item && Item.worldPrefab?Item.worldPrefab.transform.Find("Model"):null;
        if(look){wax=Instantiate(look.gameObject,stub.transform,false).transform;wax.localPosition=Vector3.zero;foreach(var c in wax.GetComponentsInChildren<Collider>())Destroy(c);var b=wax.GetComponentInChildren<Renderer>().bounds;tall=Mathf.Clamp(b.max.y-stub.transform.position.y,.06f,.3f);wax.position+=Vector3.up*(stub.transform.position.y-b.min.y);}
        var o=new GameObject("Flame");o.transform.SetParent(stub.transform,false);o.transform.localPosition=Vector3.up*(tall+.018f);o.transform.localRotation=Quaternion.Euler(-90,0,0);
        flame=o.AddComponent<ParticleSystem>();flame.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=flame.main;main.startLifetime=.34f;main.startSpeed=.11f;main.maxParticles=12;main.startSize3D=true;main.startSizeX=.020f;main.startSizeY=.058f;main.startSizeZ=.020f;main.startRotation=0;
        var emit=flame.emission;emit.rateOverTime=22;var shape=flame.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.0015f;shape.angle=1.5f;
        var draw=flame.GetComponent<ParticleSystemRenderer>();draw.renderMode=ParticleSystemRenderMode.Mesh;draw.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");draw.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;tongue=KistaWorld.Heat(flame,new Color(1,.62f,.24f),tongue);draw.sharedMaterial=tongue;flame.Play();
        lamp=new GameObject("Light").AddComponent<Light>();lamp.transform.SetParent(stub.transform,false);lamp.transform.localPosition=Vector3.up*(tall+.12f);lamp.type=LightType.Point;lamp.color=new Color(1,.68f,.34f);lamp.range=5.5f;lamp.shadows=LightShadows.None;lamp.intensity=0;LightLife.Skip.Add(lamp);
    }
    void Update()
    {
        if(!Lit)return;
        Left-=Time.deltaTime;if(Left<=0){Snuff();return;}
        float share=Mathf.Clamp01(Left/Mathf.Max(1,burns)),low=Guttering?Mathf.Clamp01(Left/gutters):1;
        if(wax)wax.localScale=new Vector3(wax.localScale.x,wax.localScale.x*(.42f+.58f*share),wax.localScale.z);
        if(flame)flame.transform.localPosition=Vector3.up*(tall*(.42f+.58f*share)+.018f);
        // A small flame in a big wet room; near its end it dips under, and comes back, and dips lower.
        float t=Time.time+transform.position.x,f=.82f+.26f*Mathf.PerlinNoise(t*5.5f,.3f);if(low<1)f*=Mathf.Lerp(.30f,.9f,low)*(Mathf.PerlinNoise(t*9,7)>.42f-.10f*low?1:.22f);
        if(lamp)lamp.intensity=Mathf.MoveTowards(lamp.intensity,1.5f*f,Time.deltaTime*16);
        if(flame){var m=flame.main;m.startSizeY=.058f*Mathf.Lerp(.45f,1.05f,f);}
        if(low<1 && Time.time>=nextSputter){nextSputter=Time.time+Mathf.Lerp(.75f,2.1f,low)*Random.Range(.8f,1.25f);if(stub)AudioCuePlayer.Play("CandleGutter",stub.transform.position+Vector3.up*.1f,Bus.World,.55f+.35f*(1-low),false,60);}
        if(DungeonParty.Guest || Time.time<nextLook)return;
        nextLook=Time.time+.4f;if(stub && Wet(stub.transform.position))Snuff();
    }

    // ---- For a party's guests: what the host says of a candle, a stand, or a statue that is no more -------------------------------------------------
    public static void Replay(string what,Vector3 at,System.Func<int,float> v)
    {
        T Nearest<T>(IEnumerable<T> all,float within) where T:Component
        {
            T best=null;float d=within*within;foreach(var x in all){if(!x)continue;float q=(x.transform.position-at).sqrMagnitude;if(q<d){d=q;best=x;}}return best;
        }
        switch(what)
        {
            case "candle":{var all=new List<SaintCandle>();foreach(var x in All)if(x is SaintCandle c)all.Add(c);var one=Nearest(all,1.6f);if(one)one.Mirror(v(5));break;}
            case "stand":{var one=Nearest(CandleStand.Stands,1);if(one)one.Restore(Mathf.RoundToInt(v(5)));break;}
            case "statue":{var all=new List<MarbleStatue>(MarbleStatue.All);var one=Nearest(all,1);if(one)one.Fall(at+Vector3.up,new Vector3(v(5),0,v(6)),1);break;}
            case "halo":SaintHalo.Show(at,new Vector3(v(5),v(6),v(7)),v(8));break;
        }
    }
    void Mirror(float left){if(left<=0){if(Lit)Snuff();}else if(!Lit)Light(left);else Left=left;}
}

// Iron stands of candles, burning: a few of them may be had for the taking, and it is that much darker there afterwards.
public sealed class CandleStand : Interactable
{
    public static readonly List<CandleStand> Stands=new();
    public int holds=3,left=3;public Light glow;float full;
    public override bool Shared=>true;
    protected override void OnEnable(){base.OnEnable();Stands.Add(this);}
    protected override void OnDisable(){base.OnDisable();Stands.Remove(this);}
    public void Name(string place,Light lamp){id="candles."+place;title="Take a candle";range=2.4f;holdSeconds=.35f;glow=lamp;full=lamp?lamp.intensity:0;DungeonFixtures.Recall(this);}
    public override Vector3 Point=>transform.position+Vector3.up;
    public override string Clue=>left<=0?"Nothing but wax":$"{left} left. They are lit at the feet of the saints";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!base.Usable(who,out why))return false;
        if(left<=0){why="None left";return false;}
        if(!SaintCandle.Item){why="Nothing here";return false;}
        if(!who.TryGetComponent<Inventory>(out var bag) || !bag.CanAddItem(SaintCandle.Item.Create())){why="No room for it";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who)
    {
        if(!who.TryGetComponent<Inventory>(out var bag) || !bag.AddItem(SaintCandle.Item.Create()))return;
        left--;Dim();RoyalHazard.Share("saint","stand",transform.position,holds-left);AudioCuePlayer.Play("CandleTake",Point,Bus.World,.6f,false,60);
    }
    void Dim(){if(glow)glow.intensity=full*Mathf.Lerp(.25f,1,left/(float)Mathf.Max(1,holds));}
    public override int State=>holds-left;
    public override void Restore(int state){left=Mathf.Clamp(holds-state,0,holds);Dim();}
}
