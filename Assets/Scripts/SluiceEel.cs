using System.Collections.Generic;
using UnityEngine;

// The Sluice Eel. At the ebb it is not there: it lies up in the drains under the basins. As the sea comes in it comes with
// it, and from then on the water is its own: it goes under the surface, where there is nothing to see but the wake it draws,
// and it rises only to bite. It never leaves the water, so whoever stands on the dry walk is safe from it, and whoever opens
// a sluice on it has it on the bare floor, where it can do nothing but throw itself about. Song keeps it down.
[RequireComponent(typeof(MonsterBrain))]
public sealed class SluiceEel : MonoBehaviour
{
    public static readonly List<SluiceEel> All=new();
    [Tooltip("Water it needs to swim, and to be out of sight in, in metres.")] public float swims=.32f,hides=.44f;
    [Tooltip("How far below the surface it goes.")] public float under=.52f;
    [Range(0,1)] [Tooltip("Share of a blow that reaches it down there.")] public float deepKeeps=.3f;
    [Tooltip("What a blow is worth while it is stranded.")] public float strandedTakes=2;
    public bool Away {get;private set;}
    public bool Stranded {get;private set;}
    public bool Submerged {get;private set;}
    public bool Lulled {get;private set;}
    public int Strands {get;private set;}
    public int Rises {get;private set;}
    MonsterBrain brain;Vector3 wet,lie;float sink,foam,startled=-1,next,strandedAt;bool ready;Renderer[] skin;CapsuleCollider hull;CathedralTide.Pool pool;Quaternion flat=Quaternion.identity;
    void Awake(){brain=GetComponent<MonsterBrain>();hull=GetComponent<CapsuleCollider>();All.Add(this);}
    void OnDestroy(){All.Remove(this);}
    void Init()
    {
        if(brain.Motion==null || !CathedralTide.Live)return;
        ready=true;skin=brain.visual.GetComponentsInChildren<Renderer>();
        // It belongs to the basin nearest to where it was put down.
        pool=CathedralEcology.PoolOf(transform.position);lie=wet=Deepest(transform.position);
        var weigh=brain.Life.Scale;brain.Life.Scale=(hit,amount)=>{int a=weigh!=null?weigh(hit,amount):amount;return Mathf.Max(1,Mathf.RoundToInt(a*(Stranded?strandedTakes:Submerged && !brain.Committed?deepKeeps:1)));};
        if(brain.visual.GetComponentInChildren<TideSway>() is TideSway sway && sway)sway.Bind(brain.visual);
        if(Depth(lie)<swims)Leave();else{transform.position=lie;brain.Rehome(lie);}
    }
    float Depth(Vector3 at)=>CathedralEcology.Depth(at);
    // The lowest floor within a few metres: where the drain is.
    Vector3 Deepest(Vector3 from)
    {
        var best=from;float low=float.MaxValue;
        for(int r=0;r<5;r++)for(int i=0;i<(r==0?1:10);i++)
        {
            var at=from+Quaternion.Euler(0,i*36,0)*Vector3.forward*(r*1.8f);if(!UnityEngine.AI.NavMesh.SamplePosition(at,out var hit,1.6f,UnityEngine.AI.NavMesh.AllAreas))continue;
            if(CathedralEcology.PoolOf(hit.position)!=pool || hit.position.y>=low-.05f)continue;low=hit.position.y;best=hit.position;
        }
        return best;
    }
    // Down the drain until the sea is back.
    void Leave(){Away=true;Stranded=false;Submerged=true;brain.enabled=false;Show(false);}
    void Show(bool on){foreach(var r in skin)if(r)r.enabled=on;if(hull)hull.enabled=on;if(TryGetComponent<MonsterVolumes>(out var v))v.enabled=on;}
    void Return()
    {
        Away=false;transform.position=wet=lie;brain.Rehome(lie);Show(true);sink=-under;brain.enabled=true;
        SeaFoam.Splash(lie+Vector3.up*Depth(lie),.7f,.6f,12);
    }
    // Something in the song has stopped.
    public void Startle(Vector3 at){if((at-transform.position).sqrMagnitude<24*24)startled=Time.time+12;}
    void Update()
    {
        if(!ready){Init();return;}
        if(brain.Life.IsDead){Submerged=Stranded=false;if(!brain.enabled)brain.enabled=true;return;}
        float here=Depth(transform.position);
        if(Away){if(Depth(lie)>swims+.06f)Return();return;}
        Lulled=Time.time>startled && Penitent.Sung(transform.position);
        if(Stranded)
        {
            brain.Motion.Play("Stranded",-1);
            if(Random.value<Time.deltaTime*5)SeaFoam.Splash(transform.position+Random.insideUnitSphere*.6f,.3f,.3f,4);
            if(here>swims+.05f){Stranded=false;brain.enabled=true;return;}
            // Long enough on the bare floor and it finds the grating.
            if(Time.time-strandedAt>14)Leave();
            return;
        }
        if(here<swims*.8f && Depth(wet)<swims*.8f)
        {
            // Let down slowly it goes with the water; let down quickly it is caught.
            if(pool!=null && pool.Drained || pool!=null && pool.hold.HasValue){Stranded=true;Strands++;strandedAt=Time.time;brain.Halt();brain.enabled=false;AudioCuePlayer.Play("SluiceEelStun",transform.position,Bus.Voices,.7f);}
            else Leave();
            return;
        }
        // Sung to, it lies where it is.
        if(Lulled && !brain.Committed){if(brain.enabled)brain.enabled=false;brain.Motion.Play("Idle",-1,.5f);}
        else if(!brain.enabled)brain.enabled=true;
        bool wake=brain.Velocity.sqrMagnitude>.3f && Submerged;
        if(wake && Time.time>foam){foam=Time.time+.07f;var top=transform.position+Vector3.up*here;SeaFoam.Splash(top-transform.forward*.3f,.22f,.16f,2);if(Random.value<.2f)SeaRing.Send(top+Vector3.up*.02f,1.1f,1.1f,.05f,new Color(.75f,.92f,.9f,.30f));}
    }
    void LateUpdate()
    {
        if(!ready || Away)return;
        float here=Depth(transform.position);
        // It never leaves the water: at the edge it is held to the last place that was deep enough.
        if(!brain.Life.IsDead && !Stranded)
        {
            if(here>=swims)wet=transform.position;
            else if(Depth(wet)>=swims*.8f){var back=wet;var slide=new Vector3(transform.position.x,wet.y,wet.z);var other=new Vector3(wet.x,wet.y,transform.position.z);if(Depth(slide)>=swims)back=slide;else if(Depth(other)>=swims)back=other;transform.position=wet=back;here=Depth(back);}
        }
        bool up=brain.Committed || brain.State is HuntState.Flinch or HuntState.Stagger || brain.Life.IsDead || Stranded || here<hides;
        if(up && Submerged){Rises++;if(!brain.Life.IsDead)SeaFoam.Splash(transform.position+Vector3.up*here,.7f,1.1f,22);}
        Submerged=!up;
        // The body rides at the surface when it is up and goes under when it is not; the hull stays on the floor with the brain.
        float want=up?Mathf.Max(0,here-.30f):Mathf.Max(0,here-under-.12f);sink=Mathf.MoveTowards(sink,want,Time.deltaTime*(up?3.4f:1.3f));
        if(brain.visual)brain.visual.transform.localPosition=Vector3.up*Mathf.Max(0,sink);
    }
}
