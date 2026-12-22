using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What was walled up in a Vigil Saint. It has been in there since before the sea came, standing, with nails through it; the gold its cage was sealed with
// was poured in hot and has never cooled. It goes on its hands as often as on its feet, faster than a man walks, and does not care who is looking.
//   Rake   - one arm, low, right round the front of it.          Rend  - it stands up to its full height, both arms over its head, and comes down. No guard holds it.
//   Pounce - from as far off as six paces.                       Halo  - it pulls the ring out from behind its own head and throws it, flat. It comes back.
// Its breast is where it was opened, and it cannot close it: whenever it stands up to strike, that is the place to put a blade. Water does not put it out,
// but it steams. How it came to be out: VigilSaint.cs. It can also be found already out, where somebody else has broken the stone.
[RequireComponent(typeof(MonsterBrain))]
public sealed class Immured : MonoBehaviour
{
    public static readonly List<Immured> All=new();
    [Tooltip("How far it throws the ring, and how fast that goes out and comes home.")] public float cast=15,outward=17,homeward=15;
    public int Throws {get;private set;}
    public int Rung {get;private set;}
    public bool Bareheaded=>ring;
    public LavaGlow Fire=>fire;
    MonsterBrain brain;LavaGlow fire;Transform halo;SaintHalo ring;MonsterStrike last;bool thrown,ready,dead;float hurt,nextSteam,nextHand,wet;
    readonly Transform[] hands=new Transform[2];readonly float[] was=new float[2],falling=new float[2];
    void Awake(){brain=GetComponent<MonsterBrain>();All.Add(this);}
    void OnDestroy(){All.Remove(this);if(brain && brain.Life!=null)brain.Life.Impact-=Struck;}
    // Straight out of the stone: the body is there, and the brain has it already.
    public void Bind(MonsterBrain b,GameObject body){brain=b;Take(body);}
    void Take(GameObject body)
    {
        if(ready || brain.Motion==null)return;ready=true;
        body.TryGetComponent(out fire);halo=brain.Motion.Joint("Halo");hands[0]=brain.Motion.Joint("MiddleL2");hands[1]=brain.Motion.Joint("MiddleR2");brain.Life.Impact+=Struck;
    }
    void Struck(CombatImpact hit)
    {
        bool open=hit.part==BodyPart.Gap;hurt=Mathf.Max(hurt,open?1.6f:.7f);
        HuntCue.Burst(hit.point,open?new Color(1,.55f,.12f):new Color(.55f,.14f,.05f),open?22:9);
        // Struck to the quick while it stands over somebody: what comes out is what is in it.
        if(open && CathedralEcology.Depth(transform.position)<.05f)SeaFoam.Mist(hit.point,.3f,3,new Color(1,.45f,.12f,.4f));
    }
    void Update()
    {
        if(DungeonParty.Guest)return;
        if(!ready){if(brain.Motion!=null)Take(brain.visual);return;}
        if(brain.Life.IsDead){if(!dead){dead=true;if(ring)ring.Drop();if(fire)fire.Die(4.5f);}return;}
        hurt=Mathf.MoveTowards(hurt,0,Time.deltaTime*2.2f);
        var s=brain.Strike;if(s!=last){last=s;thrown=false;}
        float wind=brain.WindUp,want=s!=null?wind>=0?.35f+.65f*wind:.5f:brain.State is HuntState.Pursue or HuntState.Position or HuntState.Alert?.35f:brain.State is HuntState.Stagger?-.35f:0;
        if(fire)fire.Flare=Mathf.MoveTowards(fire.Flare,want+hurt,Time.deltaTime*5);
        if(s!=null && !thrown && s.id=="ImmuredHalo" && brain.AttackTime>=s.startup+s.active*.45f){thrown=true;Cast(s);}
        Tread();Steam();
    }
    // The two feet it has besides its feet.
    void Tread()
    {
        if(brain.Committed || brain.Velocity.sqrMagnitude<.09f)return;
        for(int i=0;i<2;i++)
        {
            if(!hands[i])continue;float y=hands[i].position.y-transform.position.y,dy=y-was[i];
            if(y<.22f && falling[i]<-.002f && dy>=-.002f && Time.time>nextHand){nextHand=Time.time+.07f;AudioCuePlayer.Play("ImmuredStep",hands[i].position,Bus.Footfalls,.34f,false,160);}
            was[i]=y;falling[i]=dy;
        }
    }
    void Steam()
    {
        if(Time.time<nextSteam)return;nextSteam=Time.time+.22f;float d=CathedralEcology.Depth(transform.position);if(d<.06f){wet=0;return;}
        if(wet<=0)AudioCuePlayer.Play("LavaHiss",transform.position,Bus.World,.6f,false,90);
        wet=1.6f;var at=transform.position+Vector3.up*(d+.04f)+Random.insideUnitSphere*.35f;at.y=transform.position.y+d+.05f;SeaFoam.Mist(at,.5f,2,new Color(.85f,.88f,.9f,.28f));
    }
    void Cast(MonsterStrike s)
    {
        if(ring || !halo)return;
        var from=brain.Motion.Point("HandR");var aim=brain.Target?brain.Target.transform.position+Vector3.up*1.05f:from+transform.forward*6;var way=aim-from;way.y=Mathf.Clamp(way.y,-.25f*way.magnitude,.25f*way.magnitude);way=way.sqrMagnitude>.01f?way.normalized:transform.forward;
        // Not behind its own back, whoever slips past while it winds up.
        way=Vector3.RotateTowards(transform.forward,way,48*Mathf.Deg2Rad,0);
        Throws++;halo.localScale=Vector3.one*.001f;ring=SaintHalo.Cast(this,s,from,way);AudioCuePlayer.Play("HaloFly",from,Bus.Attacks,.8f,false,20);RoyalHazard.Share("saint","halo",from,way.x,way.y,way.z,cast);
    }
    public Vector3 Crown=>halo?halo.position:transform.position+Vector3.up*1.2f;
    internal void Caught(){ring=null;if(halo)halo.localScale=Vector3.one;if(!brain.Life.IsDead)AudioCuePlayer.Play("HaloRing",Crown,Bus.Combat,.55f,false,40);}
    internal void Hit(Health h,Vector3 at,Vector3 way,MonsterStrike s)
    {
        Rung++;if(DungeonParty.Guest || h.IsDead)return;
        h.ReceiveHit(new CombatImpact(transform,at,s.id,"Immured",s.damage,s.stagger,s.push,s,way));
    }
}

// The fire in it: an overlay that is drawn over every place where it is open (Resources/Shaders/Lava), and a lamp in its breast. This only says how hot, and
// keeps the beat: quicker the hotter it is, and never a beat dropped when that changes.
public sealed class LavaGlow : MonoBehaviour
{
    public Renderer[] skins={};public Light lamp;
    [Tooltip("How hot it is at rest; what a flare adds; beats a second, at rest and in a rage.")] public float rest=1,flares=.95f,slow=.85f,quick=2.1f,shines=1.5f;
    public float Flare {get;set;}
    public float Heat {get;private set;}
    float phase,dying=-1,span=1,now=1;static MaterialPropertyBlock block;
    static readonly int heat=Shader.PropertyToID("_Heat"),beat=Shader.PropertyToID("_Beat"),shift=Shader.PropertyToID("_Phase");
    void Awake(){if(lamp)LightLife.Skip.Add(lamp);}
    // It goes black from the outside in, and does not catch again.
    public void Die(float seconds){if(dying>=0)return;dying=Time.time;span=Mathf.Max(.1f,seconds);}
    void LateUpdate()
    {
        float out_=dying<0?1:Mathf.Clamp01(1-(Time.time-dying)/span);now=Mathf.MoveTowards(now,rest+flares*Flare,Time.deltaTime*6);Heat=now*out_*out_;
        phase=(phase+Time.deltaTime*Mathf.Lerp(slow,quick,Mathf.Clamp01(Flare)))%1;
        block??=new MaterialPropertyBlock();
        foreach(var r in skins)if(r && r.enabled){r.GetPropertyBlock(block);block.SetFloat(heat,Heat);block.SetFloat(beat,0);block.SetFloat(shift,phase);r.SetPropertyBlock(block);}
        // Two strokes and a rest, as a heart has them.
        float a=phase*7,b=(phase-.16f)*7,pulse=Mathf.Exp(-a*a)+.6f*Mathf.Exp(-b*b);
        if(lamp)lamp.intensity=shines*Heat*(.72f+.42f*pulse+.10f*Mathf.PerlinNoise(Time.time*7,transform.position.x));
    }
}

// The ring from behind its head, in the air: out, flat, as far as it goes or as far as a wall, and home again. It takes whoever is in the way, once each way.
public sealed class SaintHalo : MonoBehaviour
{
    Immured owner;MonsterStrike strike;Vector3 from,way;float gone,reach,speed,back,spin,born;bool homing,fallen;readonly HashSet<Health> cut=new();static readonly RaycastHit[] hits=new RaycastHit[12];Transform look;
    static SaintHalo Make(Vector3 from,Vector3 way)
    {
        var prop=Resources.Load<GameObject>(MarbleStatue.Folder+"SaintHaloProp");var o=new GameObject("Thrown halo");o.transform.SetPositionAndRotation(from,Quaternion.LookRotation(way));
        var h=o.AddComponent<SaintHalo>();h.from=from;h.way=way;h.born=Time.time;if(prop){h.look=Instantiate(prop,o.transform,false).transform;h.look.localPosition=Vector3.zero;}
        return h;
    }
    public static SaintHalo Cast(Immured by,MonsterStrike s,Vector3 from,Vector3 way){var h=Make(from,way);h.owner=by;h.strike=s;h.reach=by.cast;h.speed=by.outward;h.back=by.homeward;return h;}
    // On the machines of a party's guests: the ring alone.
    public static void Show(Vector3 from,Vector3 way,float reach){var h=Make(from,way);h.reach=reach;h.speed=17;h.back=15;}
    void Update()
    {
        if(fallen){if(Time.time-born>40)Destroy(gameObject);return;}
        spin+=Time.deltaTime*(homing?-1100:1350);
        // Flat in the air, a little over on one side.
        if(look)look.localRotation=Quaternion.Euler(8,0,-6)*Quaternion.Euler(0,spin,0);
        float step=(homing?back:speed*Mathf.Lerp(1,.45f,Mathf.InverseLerp(reach*.6f,reach,gone)))*Time.deltaTime;Vector3 dir=way;
        if(homing)
        {
            var home=owner?owner.Crown:from;var to=home-transform.position;if(to.magnitude<=step+.35f || Time.time-born>7){if(owner)owner.Caught();Destroy(gameObject);return;}
            dir=to.normalized;
        }
        else if(Wall(dir,step+.34f,out var at,out var n)){AudioCuePlayer.Play("HaloRing",at,Bus.Combat,.8f,false,24);HuntCue.Burst(at,new Color(1,.78f,.35f),16,n);Turn();return;}
        transform.position+=dir*step;gone+=step;if(owner && strike!=null)Cut(dir,step);
        if(!homing && gone>=reach)Turn();
    }
    void Turn(){homing=true;cut.Clear();}
    bool Wall(Vector3 dir,float far,out Vector3 at,out Vector3 n)
    {
        int c=Physics.SphereCastNonAlloc(transform.position,.12f,dir,hits,far,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);float best=99;at=n=default;
        for(int i=0;i<c;i++)
        {
            var h=hits[i];if(h.collider.GetComponentInParent<Health>() || owner && h.transform.IsChildOf(owner.transform) || h.rigidbody || h.distance<=0 || h.distance>=best)continue;
            best=h.distance;at=h.point;n=h.normal;
            // Another saint in the way is no wall for long.
            if(owner && !DungeonParty.Guest)Breakable.Strike(h.collider,h.point,dir,false);
        }
        return best<99;
    }
    void Cut(Vector3 dir,float step)
    {
        foreach(var h in RoyalHazard.Party().ToArray())
        {
            if(cut.Contains(h))continue;var chest=h.transform.position+Vector3.up*1.05f;var d=chest-transform.position;if(Mathf.Abs(d.y)>.95f)continue;d.y=0;
            float along=Vector3.Dot(d,dir);if(Mathf.Abs(along)>.35f+step || (d-dir*along).magnitude>.62f)continue;
            cut.Add(h);owner.Hit(h,transform.position,dir,strike);
        }
    }
    // Whoever it belonged to is dead: it falls where it is, and rings on the floor for a while.
    public void Drop()
    {
        fallen=true;born=Time.time;var body=gameObject.AddComponent<Rigidbody>();var c=gameObject.AddComponent<SphereCollider>();c.radius=.07f;var rim=gameObject.AddComponent<BoxCollider>();rim.size=new Vector3(.55f,.05f,.55f);body.mass=2;body.linearVelocity=(homing?Vector3.zero:way*3)+Vector3.up;body.angularVelocity=new Vector3(2,9,1);
        AudioCuePlayer.Play("HaloRing",transform.position,Bus.Combat,.8f,false,30);
    }
}
