using UnityEngine;

// Section 31-32: active Bleeding (not low health) leaves evidence. While the body carries StatusKind.Bleeding it lays a blood
// mark and a scent record every few metres of ground actually travelled (closer together for deeper wounds and when
// sprinting), and a limited pool when standing still. A critically hurt body that is not bleeding lays nothing. A bandage
// clears Bleeding, so deposits stop at once; marks already laid stay until they expire. No trail is drawn across a teleport.
// Host authority: a guest's copy draws nothing and writes no records.
[DisallowMultipleComponent]
public sealed class BloodTrail : MonoBehaviour
{
    Health life;
    CharacterController body;
    Vector3 last,poolSpot;
    float travelled,next=-1,still;
    int poolsHere;
    bool started;
    System.Random dice;
    public int Drops {get;private set;}
    public int Pools {get;private set;}
    public int Skipped {get;private set;}
    public float NextSpacing=>next;
    static readonly RaycastHit[] hits=new RaycastHit[8];

    void Awake(){life=GetComponent<Health>();body=GetComponent<CharacterController>();dice=new System.Random(GetInstanceID());}
    public static BloodTrail Of(Component who){if(!who)return null;var h=who.GetComponentInParent<Health>();if(!h)return null;return h.TryGetComponent<BloodTrail>(out var t)?t:h.gameObject.AddComponent<BloodTrail>();}
    public static int Severity(StatusBearer b)=>b && b.Has(StatusKind.Bleeding)?Mathf.Clamp(b.Stacks(StatusKind.Bleeding),1,3):0;

    void Update()
    {
        var p=transform.position;
        if(!started){last=p;started=true;}
        var step=p-last;
        var bearer=StatusBearer.Of(this,false);
        int severity=life && !life.IsDead && !DungeonParty.Guest?Severity(bearer):0;
        // A jump of several metres in one frame is a teleport, a respawn or a scene move: never a trail across it.
        if(step.magnitude>InjuryTuning.Live.teleport){last=p;travelled=0;still=0;return;}
        last=p;
        if(severity==0){travelled=0;still=0;next=-1;return;}
        float dt=Mathf.Max(Time.deltaTime,1e-4f);
        float planar=new Vector2(step.x,step.z).magnitude;
        float speed=planar/dt;
        var motor=GetComponent<StarterAssets.FirstPersonController>();
        bool sprinting=motor && speed>motor.MoveSpeed*1.15f;
        if(next<0)next=InjuryRules.Spacing(severity,(float)dice.NextDouble(),sprinting);
        travelled+=planar;
        if(travelled>=next)
        {
            travelled=0;
            Deposit(p,severity,false);
            next=InjuryRules.Spacing(severity,(float)dice.NextDouble(),sprinting);
        }
        if(speed<.2f)
        {
            if((p-poolSpot).sqrMagnitude>1)poolsHere=0;
            still+=dt;
            if(still>=InjuryTuning.Live.poolSeconds && poolsHere<InjuryTuning.Live.poolMax)
            {
                still=0;poolSpot=p;poolsHere++;
                Deposit(p,severity,true);
            }
        }
        else still=0;
    }
    // Lays one drop (or a pool) under the body: the scent record always, the mark only where there is ground.
    public void Deposit(Vector3 at,int severity,bool pool)
    {
        severity=Mathf.Clamp(severity,1,3);
        var t=InjuryTuning.Live;
        Vector3 point=at,normal=Vector3.up;Collider ground=null;
        int n=Physics.RaycastNonAlloc(at+Vector3.up*.6f,Vector3.down,hits,3.2f,~0,QueryTriggerInteraction.Ignore);
        float best=float.MaxValue;
        for(int i=0;i<n;i++)
        {
            var h=hits[i];
            if(h.collider.transform.IsChildOf(transform) || h.collider.GetComponentInParent<Health>())continue;
            if(h.distance<best){best=h.distance;point=h.point;normal=h.normal;ground=h.collider;}
        }
        // Scattered a little to the side of the line walked, as drops fall.
        var side=new Vector3((float)dice.NextDouble()-.5f,0,(float)dice.NextDouble()-.5f)*.25f;
        float size=(new[]{.16f,.24f,.34f}[severity-1])*Mathf.Lerp(.8f,1.2f,(float)dice.NextDouble())*(pool?1.7f:1);
        if(ground)BloodDecals.Place(point+Vector3.ProjectOnPlane(side,normal),normal,ground,size,t.decalSeconds,(float)dice.NextDouble()*360);
        else Skipped++;
        string from=StatusBearer.Of(this,false) is {} b && b.Has(StatusKind.Bleeding)?$"Bleeding x{b.Stacks(StatusKind.Bleeding)}":"Bleeding";
        ScentLedger.Add(this,ground?point:at,severity/3f*(pool?1.5f:1),t.scentSeconds,ScentKind.Blood,from+(pool?" pool":""));
        if(pool)Pools++;else Drops++;
    }
}
