using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Phase X milestone 13 (section 44): Crystalbacks compete over deposits.
// Two Crystalbacks that keep the same seam square off: both bellow, and the weaker gives way and walks to the
// nearest other seam with ore left that no Crystalback keeps and that it can reach. With nowhere to go, they share.
[RequireComponent(typeof(MonsterBrain),typeof(Crystalback))]
public sealed class CrystalRivalry : MonoBehaviour
{
    public static int Contests {get;private set;}
    public int Yielded {get;private set;}
    public int Won {get;private set;}
    [Tooltip("Seconds a newcomer settles in before it will contest a seam.")]
    public float settle=3;
    MonsterBrain brain;
    Crystalback beast;
    float next;
    void Awake(){brain=GetComponent<MonsterBrain>();beast=GetComponent<Crystalback>();}
    void Start()=>next=Time.time+settle;
    static bool Calm(MonsterBrain b)=>b && b.Life!=null && !b.Life.IsDead && !b.Target && !b.Committed && b.State is HuntState.Idle or HuntState.Patrol or HuntState.Return;
    static float Strength(MonsterBrain b)=>b.Life.CurrentHealth+b.Life.maxHealth*.25f;
    void Update()
    {
        if(Time.time<next)return;
        next=Time.time+1;
        if(!Calm(brain) || !beast.Home)return;
        foreach(var rival in FindObjectsByType<Crystalback>(FindObjectsSortMode.None))
        {
            if(rival==beast || rival.Home!=beast.Home || !rival.TryGetComponent<MonsterBrain>(out var other) || !Calm(other))continue;
            float mine=Strength(brain),theirs=Strength(other);
            bool weaker=mine<theirs || Mathf.Approximately(mine,theirs) && GetInstanceID()<rival.GetInstanceID();
            if(!weaker)continue;
            var seam=Elsewhere();
            if(!seam)return;
            Contests++;Yielded++;
            if(rival.TryGetComponent<CrystalRivalry>(out var winner)){winner.Won++;winner.next=Time.time+1;}
            AudioCuePlayer.Play("CrystalbackAlert",rival.transform.position+Vector3.up*1.4f,Bus.World,.8f);
            AudioCuePlayer.Play("CrystalbackHurt",transform.position+Vector3.up*1.4f,Bus.World,.6f);
            Stimulus.Emit(transform.position,transform,NoiseKind.Voice,30);
            beast.Settle(seam);
            return;
        }
    }
    // The nearest seam with ore left that no other Crystalback keeps, that it can walk to.
    MineralDeposit Elsewhere()
    {
        if(!NavMesh.SamplePosition(transform.position,out var from,2,NavMesh.AllAreas))return null;
        var kept=FindObjectsByType<Crystalback>(FindObjectsSortMode.None).Where(c=>c!=beast && c.Home && c.TryGetComponent<MonsterBrain>(out var b) && !b.Life.IsDead).Select(c=>c.Home).ToHashSet();
        var path=new NavMeshPath();
        foreach(var d in FindObjectsByType<MineralDeposit>(FindObjectsSortMode.None).Where(d=>!d.Depleted && d!=beast.Home && !kept.Contains(d)).OrderBy(d=>(d.transform.position-transform.position).sqrMagnitude))
        {
            if(!NavMesh.SamplePosition(d.transform.position,out var spot,3,NavMesh.AllAreas) || !NavMesh.CalculatePath(from.position,spot.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)continue;
            return d;
        }
        return null;
    }
}
