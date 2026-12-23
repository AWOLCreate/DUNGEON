using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase X milestone 10 (section 39).
// The Crystalback's own habits on top of the shared brain: a ridge of five crystal clusters that break off,
// grazing on the seam it lives by, the weight of its tread, and the ground blows of its charge and quake.
[RequireComponent(typeof(MonsterBrain))]
public sealed class Crystalback : MonoBehaviour
{
    public const int Ridge=5;
    public const string Fragment="World/Hollowdeep/Creatures/CrystalFragment";
    [Tooltip("Damage a ridge cluster takes before it snaps off.")]
    public float clusterHealth=45;
    public readonly float[] damage=new float[Ridge];
    public readonly bool[] broken=new bool[Ridge];
    public int Broken=>broken.Count(b=>b);
    public int Grazes {get;private set;}
    public int Quakes {get;private set;}
    public bool Grazing {get;private set;}
    public MineralDeposit Home {get;private set;}
    public readonly List<LootItem> Shed=new();
    MonsterBrain brain;
    MonsterVolumes volumes;
    Transform[] crystals;
    float nextGraze,nextTread;
    int struck=-1;
    bool ready;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        // Stone hide: cuts, poison and fire take hold poorly. Frost and lightning find the crystal.
        var add=new[]{(StatusKind.Bleeding,.3f),(StatusKind.Poisoned,.5f),(StatusKind.Burning,.6f)};
        var list=StatusTuning.Live.resist.ToList();
        foreach(var (kind,keep) in add)
            if(!list.Any(r=>r.tribe==Tribe.Crystalback && r.kind==kind))list.Add(new StatusResistance{tribe=Tribe.Crystalback,kind=kind,keep=keep});
        StatusTuning.Live.resist=list.ToArray();
    }
    void Awake()=>brain=GetComponent<MonsterBrain>();
    void Init()
    {
        if(brain.Motion==null)return;
        ready=true;
        volumes=GetComponent<MonsterVolumes>();
        crystals=Enumerable.Range(0,Ridge).Select(i=>brain.Motion.Joint("Crystal"+i)).ToArray();
        brain.Life.Impact+=Hit;
        // It lives by the nearest seam that still has ore in it.
        int room=GroundShake.RoomOf(transform.position);
        Home=FindObjectsByType<MineralDeposit>(FindObjectsSortMode.None).Where(d=>!d.Depleted && Mathf.Abs(d.transform.position.y-transform.position.y)<4)
            .OrderBy(d=>(room>=0 && GroundShake.RoomOf(d.transform.position)==room?0:1000)+Vector3.ProjectOnPlane(d.transform.position-transform.position,Vector3.up).magnitude).FirstOrDefault();
        if(Home && Vector3.ProjectOnPlane(Home.transform.position-transform.position,Vector3.up).magnitude>16)Home=null;
        if(Home)Settle(Home,false);
    }
    // Takes up a deposit as its home: it keeps beside it, and grazes it when calm. Moving walks it there.
    public Vector3 Settle(MineralDeposit seam,bool move=true)
    {
        Home=seam;
        var away=Vector3.ProjectOnPlane(transform.position-seam.transform.position,Vector3.up);
        away=away.sqrMagnitude>.01f?away.normalized:Vector3.forward;
        var spot=seam.transform.position+away*(brain.Size+1.1f);
        if(UnityEngine.AI.NavMesh.SamplePosition(spot,out var hit,2,UnityEngine.AI.NavMesh.AllAreas))spot=hit.position;
        // Moving to a new seam: the nearest spot beside it that it can actually walk to.
        if(move && UnityEngine.AI.NavMesh.SamplePosition(transform.position,out var from,2,UnityEngine.AI.NavMesh.AllAreas))
        {
            var path=new UnityEngine.AI.NavMeshPath();
            for(int a=0;a<12;a++)
            {
                var d=Quaternion.Euler(0,a*30,0)*away;
                if(!UnityEngine.AI.NavMesh.SamplePosition(seam.transform.position+d*(brain.Size+1.1f),out var at,1.5f,UnityEngine.AI.NavMesh.AllAreas))continue;
                if(UnityEngine.AI.NavMesh.CalculatePath(from.position,at.position,UnityEngine.AI.NavMesh.AllAreas,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete){spot=at.position;break;}
            }
        }
        if(move)brain.Station(spot);else brain.Rehome(spot);
        return spot;
    }
    void OnDestroy(){if(brain && brain.Life!=null)brain.Life.Impact-=Hit;}
    void Hit(CombatImpact hit)
    {
        if(brain.Life.IsDead || crystals==null || hit.part==BodyPart.Gap || hit.part==BodyPart.Joint)return;
        int best=-1;float near=.8f*.8f;
        for(int i=0;i<Ridge;i++)
        {
            if(broken[i] || !crystals[i])continue;
            float d=(crystals[i].position+transform.up*.18f-hit.point).sqrMagnitude;
            if(d<near){near=d;best=i;}
        }
        if(best<0)return;
        damage[best]+=hit.damage*(hit.stagger>=1?1.5f:1);
        if(damage[best]>=clusterHealth)Break(best);
    }
    public void Break(int i)
    {
        if(broken[i])return;
        broken[i]=true;
        var at=crystals[i].position+transform.up*.25f;
        AudioCuePlayer.Play("CrystalBreak",at,Bus.Combat,.62f,false,40);
        HuntCue.Burst(at,new Color(.5f,.95f,.9f),16,Vector3.up*.6f);
        Stimulus.Emit(at,transform,NoiseKind.Drop,50);
        var item=Resources.Load<ItemDefinition>(Fragment);
        if(item && item.worldPrefab)
        {
            var piece=Instantiate(item.worldPrefab,at+transform.right*(i%2==0?.6f:-.6f),Random.rotation);
            piece.name=item.id+" (shed)";
            var loot=piece.GetComponent<LootItem>();loot.SetData(item.Create());Shed.Add(loot);
            if(piece.TryGetComponent<Rigidbody>(out var rb))rb.linearVelocity=(transform.right*(i%2==0?1:-1)+Vector3.up*1.4f)*1.8f;
        }
        // Where the cluster stood, the hide underneath is soft.
        var bone=crystals[i];
        volumes.Track("Gap"+i,()=>bone.position+transform.up*.08f,.3f,BodyPart.Gap);
        volumes.GapsOpen=true;
    }
    void Update()
    {
        if(!ready){Init();if(!ready)return;}
        if(brain.Life.IsDead)return;
        // Its tread is felt and heard well before it is seen.
        if(brain.Velocity.magnitude>.9f && Time.time>=nextTread)
        {
            nextTread=Time.time+(brain.Velocity.magnitude>2.5f?.45f:.8f);
            Stimulus.Emit(transform.position,transform,NoiseKind.Landing,brain.Velocity.magnitude>2.5f?34:24);
        }
        // Ground blows: the quake and the end of a charge shake the rock (and may strain it).
        if(brain.Committed && brain.State==HuntState.Recovery && struck!=brain.attempts)
        {
            struck=brain.attempts;
            var id=brain.Strike.id;
            if(id=="Quake" || id=="Charge")
            {
                var at=brain.StrikeAt;at.y=transform.position.y;
                if(id=="Quake")Quakes++;
                Tremor.Emit(at,id=="Quake"?46:28,transform);
                if(!AudioCuePlayer.Has("CrystalbackQuakeHit"))AudioCuePlayer.Play("Heavy",at,Bus.Attacks,.62f);
                HuntCue.Burst(at+Vector3.up*.2f,new Color(.55f,.5f,.46f),id=="Quake"?22:10,Vector3.up*.4f);
                if(id=="Quake")HuntCue.Burst(at+Vector3.up*.4f,new Color(.5f,.95f,.9f),10,Vector3.up);
            }
        }
    }
    void LateUpdate()
    {
        if(!ready)return;
        for(int i=0;i<Ridge;i++)if(broken[i] && crystals[i])crystals[i].localScale=Vector3.zero;
        Grazing=false;
        if(brain.Life.IsDead || !Home || Home.Depleted || brain.State!=HuntState.Idle || brain.Target)return;
        var to=Vector3.ProjectOnPlane(Home.transform.position-transform.position,Vector3.up);
        if(to.magnitude>brain.Size+2.4f)return;
        // Head down at the seam, grinding.
        Grazing=true;
        transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(to),Time.deltaTime*60);
        brain.Motion.Play("Feed");
        if(Time.time>=nextGraze)
        {
            nextGraze=Time.time+2.4f;Grazes++;
            AudioCuePlayer.Play("Graze",Home.transform.position,Bus.World,.4f,false,120);
            Stimulus.Emit(Home.transform.position,transform,NoiseKind.Mechanism,24);
            HuntCue.Burst(Home.transform.position+Vector3.up*.6f,new Color(.55f,.5f,.46f),4,Vector3.down);
        }
    }
}
