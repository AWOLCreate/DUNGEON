using System.Linq;
using UnityEngine;

// Phase X milestone 11 (section 40): the Burrower's own habits on top of the shared brain.
// It hunts by feel (see MonsterBrain.FeelGround): a noisy player is followed footfall by footfall, a still one is lost.
// When something shakes the rock far off, it goes down into its burrow and comes up at the mouth of its network
// nearest the disturbance. Going down and coming up are both seen and heard: dust, digging, a rumble at the exit
// a second before it breaks out. Its first blow out of the ground is the Erupt ambush.
// Its two sensory frills break; each lost frill halves what it feels.
[RequireComponent(typeof(MonsterBrain))]
public sealed class Burrower : MonoBehaviour
{
    public enum Phase { Surface, Sinking, Under, Rising }
    public const string Frill="World/Hollowdeep/Creatures/SensoryFrill";
    public Phase Now {get;private set;}
    public int Burrows {get;private set;}
    public int Emerges {get;private set;}
    public int Warnings {get;private set;}
    public int Erupts {get;private set;}
    public BurrowHole Entry {get;private set;}
    public BurrowHole Exit {get;private set;}
    public readonly bool[] frills=new bool[2];
    public readonly float[] frillDamage=new float[2];
    public float frillHealth=16;
    [Tooltip("Seconds to dig in, and to come up.")]
    public float sink=1.4f,rise=.9f,warning=1.2f;
    [Tooltip("Underground speed between mouths, metres a second.")]
    public float tunnel=7;
    public int Network {get;private set;}=-1;
    MonsterBrain brain;
    GroundSense feet;
    CapsuleCollider body;
    MonsterVolumes volumes;
    Transform[] fans;
    MonsterStrike erupt;
    Vector3 toward;
    float began,until,eruptUntil,nextDust;
    int seen,tries,eruptAttempt=-1;
    bool ready,warned;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        var list=StatusTuning.Live.resist.ToList();
        foreach(var (kind,keep) in new[]{(StatusKind.Poisoned,.4f),(StatusKind.Weakened,.6f)})
            if(!list.Any(r=>r.tribe==Tribe.Burrower && r.kind==kind))list.Add(new StatusResistance{tribe=Tribe.Burrower,kind=kind,keep=keep});
        StatusTuning.Live.resist=list.ToArray();
    }
    void Awake()
    {
        brain=GetComponent<MonsterBrain>();feet=GetComponent<GroundSense>();body=GetComponent<CapsuleCollider>();
        // Its own copy of the definition: the ambush blow is only on offer just after it breaks out, and lost frills dull it.
        var own=Instantiate(brain.data);own.name=brain.data.name;brain.data=own;
        erupt=own.attacks.FirstOrDefault(a=>a.id=="Erupt");
        if(erupt!=null)erupt.weight=0;
    }
    void Init()
    {
        if(brain.Motion==null)return;
        ready=true;
        volumes=GetComponent<MonsterVolumes>();
        fans=new[]{brain.Motion.Joint("FrillL"),brain.Motion.Joint("FrillR")};
        brain.Life.Impact+=Hit;
        var home=BurrowHole.All.Where(h=>h).OrderBy(h=>(h.Mouth-transform.position).sqrMagnitude).FirstOrDefault();
        if(home && (home.Mouth-transform.position).sqrMagnitude<8*8){Network=home.network;brain.Rehome(home.Mouth);}
    }
    void OnDestroy(){if(brain && brain.Life!=null)brain.Life.Impact-=Hit;}
    void Hit(CombatImpact hit)
    {
        if(brain.Life.IsDead || hit.part!=BodyPart.Joint || fans==null)return;
        // Which frill: the one on the same side of the head as the blow.
        bool left0=transform.InverseTransformPoint(fans[0].position).x>=0;
        int i=(transform.InverseTransformPoint(hit.point).x>=0)==left0?0:1;
        if(frills[i])return;
        frillDamage[i]+=hit.damage;
        if(frillDamage[i]>=frillHealth)BreakFrill(i);
    }
    public void BreakFrill(int i)
    {
        if(frills[i])return;
        frills[i]=true;
        brain.data.groundSense*=.5f;
        var at=fans[i].position;
        AudioCuePlayer.Play("Break",at,Bus.Combat,.55f,false,40);
        HuntCue.Burst(at,new Color(.8f,.5f,.55f),10,Vector3.up*.4f);
        var item=Resources.Load<ItemDefinition>(Frill);
        if(item && item.worldPrefab)
        {
            var piece=Instantiate(item.worldPrefab,at+Vector3.up*.2f,Random.rotation);
            piece.GetComponent<LootItem>().SetData(item.Create());
            if(piece.TryGetComponent<Rigidbody>(out var rb))rb.linearVelocity=(transform.right*(i==0?1:-1)+Vector3.up)*1.5f;
        }
    }
    BurrowHole[] Holes=>BurrowHole.All.Where(h=>h && h.network==Network).ToArray();
    void Update()
    {
        if(!ready){Init();if(!ready)return;}
        if(brain.Life.IsDead){if(Now!=Phase.Surface)Surface();return;}
        switch(Now)
        {
            case Phase.Surface:Decide();break;
            case Phase.Sinking:Sinking();break;
            case Phase.Under:Under();break;
            case Phase.Rising:Rising();break;
        }
    }
    void Decide()
    {
        if(erupt!=null)erupt.weight=Time.time<eruptUntil?8:0;
        if(Network<0 || brain.Committed || !brain.enabled)return;
        bool stalking=brain.Target && !brain.Seen;
        if(brain.Target && !stalking)return;
        if(!feet || feet.Felt==seen)return;
        seen=feet.Felt;
        var at=stalking?brain.LastKnown:feet.LastFrom;
        float far=Flat(at-transform.position);
        if(far<10)return;
        var holes=Holes;
        var entry=holes.Where(h=>Flat(h.Mouth-transform.position)<3.5f).OrderBy(h=>Flat(h.Mouth-transform.position)).FirstOrDefault();
        var exit=holes.Where(h=>h!=entry).OrderBy(h=>Flat(h.Mouth-at)).FirstOrDefault();
        if(!entry || !exit || Flat(exit.Mouth-at)>far-5)return;
        Entry=entry;Exit=exit;toward=at;
        Now=Phase.Sinking;began=Time.time;Burrows++;
        brain.enabled=false;
        AudioCuePlayer.Play("Dig",transform.position,Bus.World,.6f,false,60);
        Stimulus.Emit(transform.position,transform,NoiseKind.Drop,40);
    }
    static float Flat(Vector3 v){v.y=0;return v.magnitude;}
    void Sinking()
    {
        float p=Mathf.Clamp01((Time.time-began)/sink);
        brain.visual.transform.localPosition=Vector3.down*(p*1.9f);
        brain.Motion.Play("Burrow",-1,1.4f);
        Dust(transform.position,.25f);
        if(p>.5f && body.enabled){body.enabled=false;volumes.enabled=false;brain.Life.Invulnerable=true;}
        if(p<1)return;
        brain.visual.SetActive(false);
        Now=Phase.Under;began=Time.time;warned=false;tries=0;
        until=Time.time+.6f+Flat(Exit.Mouth-Entry.Mouth)/tunnel;
    }
    void Under()
    {
        if(!Exit){Exit=Entry;}
        // A second before it breaks out the mouth stirs: dust, digging, the rock shaking underfoot.
        if(!warned && Time.time>=until-warning)
        {
            warned=true;Warnings++;
            AudioCuePlayer.Play("Dig",Exit.Mouth,Bus.World,.75f,false,40);
            HuntCue.Burst(Exit.Mouth+Vector3.up*.2f,new Color(.55f,.5f,.46f),18,Vector3.up*.8f);
            Stimulus.Emit(Exit.Mouth,transform,NoiseKind.Mechanism,45);
        }
        if(Time.time<until)return;
        // Never up through a body standing on the mouth: it waits, then tries another.
        if(Physics.CheckCapsule(Exit.Mouth+Vector3.up*(brain.Size+.1f),Exit.Mouth+Vector3.up*(brain.data.height-brain.Size),brain.Size,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            until=Time.time+.5f;
            if(++tries>=3){Exit=Holes.Where(h=>h!=Exit).OrderBy(h=>Flat(h.Mouth-toward)).FirstOrDefault()??Entry;tries=0;warned=false;until=Time.time+warning;}
            return;
        }
        var face=Vector3.ProjectOnPlane(toward-Exit.Mouth,Vector3.up);
        transform.SetPositionAndRotation(Exit.Mouth,face.sqrMagnitude>.01f?Quaternion.LookRotation(face):transform.rotation);
        Physics.SyncTransforms();
        brain.visual.SetActive(true);
        brain.visual.transform.localPosition=Vector3.down*1.9f;
        Now=Phase.Rising;began=Time.time;
        AudioCuePlayer.Play("Erupt",Exit.Mouth,Bus.Attacks,.7f,false,30);
        Tremor.Emit(Exit.Mouth,18,transform);
    }
    void Rising()
    {
        float p=Mathf.Clamp01((Time.time-began)/rise);
        brain.visual.transform.localPosition=Vector3.down*((1-p)*1.9f);
        brain.Motion.Play("Emerge",p);
        Dust(Exit.Mouth,.15f);
        if(p<1)return;
        Surface();
        Emerges++;
        eruptUntil=Time.time+4;
        // The whole network is its ground: it now ranges from the mouth it came up at.
        brain.Rehome(Exit.Mouth);
        // Up beside whoever it was following: it takes them as its quarry and its first blow is the ambush.
        var prey=FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None).Select(p=>p.GetComponent<Health>()).Where(h=>h && !h.IsDead && Flat(h.transform.position-transform.position)<6)
            .OrderBy(h=>Flat(h.transform.position-transform.position)).FirstOrDefault();
        if(prey)brain.Quarry(prey,prey.transform.position);else brain.FeelGround(toward,null,.9f);
    }
    void Surface()
    {
        Now=Phase.Surface;
        if(brain.visual){brain.visual.SetActive(true);brain.visual.transform.localPosition=Vector3.zero;}
        body.enabled=true;if(volumes)volumes.enabled=true;brain.Life.Invulnerable=false;
        brain.enabled=true;
    }
    void Dust(Vector3 at,float every)
    {
        if(Time.time<nextDust)return;
        nextDust=Time.time+every;
        HuntCue.Burst(at+Vector3.up*.15f,new Color(.55f,.5f,.46f),6,Vector3.up*.5f);
    }
    void LateUpdate()
    {
        if(!ready)return;
        for(int i=0;i<2;i++)if(frills[i] && fans[i])fans[i].localScale=Vector3.zero;
        if(erupt!=null && brain.Strike==erupt && brain.attempts!=eruptAttempt){eruptAttempt=brain.attempts;Erupts++;}
    }
}
