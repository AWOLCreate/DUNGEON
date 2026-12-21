using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Section 34, the Undead Knight: guarded territory, a predictable patrol, and it goes to look and comes back.
// It walks the same round of its ground in the same order, stopping the same time at each corner. Drawn off (a sound, an
// intruder, a call from the Skeletons it stands with), it deals with that through the shared brain and its senses, then
// goes back to the very stop it left and takes the round up from there. Its territory (MonsterDefinition.territory) is
// the brain's own: it warns first and does not follow an intruder out of it.
[RequireComponent(typeof(MonsterBrain))]
public sealed class GraveKnight : MonoBehaviour
{
    [Tooltip("Metres from its post to each corner of the round.")] public float round=5;
    [Tooltip("Seconds it stands at each corner.")] public float pause=4;
    // Plate and a raised blade: what comes at its front is turned by this share, unless it is itself striking or reeling.
    // (Kept here: a CreatureVariant cannot be saved on a prefab, its class has no file of its own.)
    [Range(0,.9f)] public float guard=.5f;
    [Range(1,180)] public float guardArc=110;
    public int Turned {get;private set;}
    float nextSpark;
    public readonly List<Vector3> route=new();
    public Vector3 Post {get;private set;}
    public int Stops {get;private set;}
    public int Rounds {get;private set;}
    public int Drawn {get;private set;}
    public int Resumed {get;private set;}
    public int Stop=>stop;
    // Every corner it has stood at, in order (the trials read the order).
    public readonly List<int> visited=new();
    MonsterBrain brain;
    int stop;
    float next;
    bool ready,away;
    void Awake()
    {
        brain=GetComponent<MonsterBrain>();
        var life=GetComponent<Health>();
        if(life && guard>0 && life.Scale==null)life.Scale=Weigh;
    }
    public bool Guarding(Vector3 from)
    {
        if(guard<=0 || !brain || brain.Life==null || brain.Life.IsDead || brain.Committed || brain.State is HuntState.Stagger or HuntState.Flinch or HuntState.Flee)return false;
        var to=from-transform.position;to.y=0;
        return to.sqrMagnitude<.0001f || Vector3.Angle(transform.forward,to)<=guardArc*.5f;
    }
    int Weigh(CombatImpact hit,int amount)
    {
        if(!Guarding(hit.source?hit.source.position:hit.point))return amount;
        Turned++;
        if(Time.time>=nextSpark)
        {
            nextSpark=Time.time+.25f;
            AudioCuePlayer.Play("Armor",hit.point,Bus.Combat,.5f,false,40);
            HuntCue.Burst(hit.point,new Color(.72f,.76f,.84f),7);
        }
        return Mathf.Max(1,Mathf.RoundToInt(amount*(1-guard)));
    }
    void Init()
    {
        if(brain.Motion==null || brain.Life==null)return;
        ready=true;Post=transform.position;
        Lay();
        next=Time.time+pause;
    }
    // The round: its post, then the four corners of a square about it, each only if it can be walked to.
    public void Lay()
    {
        route.Clear();route.Add(Post);
        if(!NavMesh.SamplePosition(Post,out var from,2,NavMesh.AllAreas))return;
        var path=new NavMeshPath();
        for(int i=0;i<4;i++)
        {
            var corner=Post+Quaternion.Euler(0,45+i*90,0)*transform.forward*round;
            if(!NavMesh.SamplePosition(corner,out var hit,1.5f,NavMesh.AllAreas) || Mathf.Abs(hit.position.y-Post.y)>1.2f)continue;
            if(!NavMesh.CalculatePath(from.position,hit.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)continue;
            float walk=0;for(int c=1;c<path.corners.Length;c++)walk+=Vector3.Distance(path.corners[c-1],path.corners[c]);
            if(walk>round*2.5f)continue;
            route.Add(hit.position);
        }
    }
    static float Flat(Vector3 v){v.y=0;return v.magnitude;}
    void Update()
    {
        if(!ready){Init();if(!ready)return;}
        if(brain.Life.IsDead || !brain.enabled || route.Count<2)return;
        bool busy=brain.Target || brain.Committed || !(brain.State is HuntState.Idle or HuntState.Patrol or HuntState.Return);
        if(busy){if(!away){away=true;Drawn++;}return;}
        if(away)
        {
            // Back to the stop it left, not the nearest one: where it will be next can be read from where it was.
            away=false;Resumed++;
            brain.Station(route[stop]);next=Time.time+pause;
            return;
        }
        if(brain.State!=HuntState.Idle || Time.time<next)return;
        if(Flat(transform.position-route[stop])>.9f){brain.Station(route[stop]);next=Time.time+1.5f;return;}
        if(visited.Count==0 || visited[^1]!=stop)visited.Add(stop);
        stop=(stop+1)%route.Count;Stops++;
        if(stop==0)Rounds++;
        brain.Station(route[stop]);next=Time.time+pause;
    }
}
