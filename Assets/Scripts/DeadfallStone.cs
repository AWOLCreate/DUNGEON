using UnityEngine;

// One stone of a tripwire's deadfall. While it falls fast it strikes the bodies it meets (the wire counts each body once
// per release, so a body touched by several stones, or by one stone through several colliders, takes one blow). Once it
// has come to rest it is rubble: no damage, and no collider left to block a passage.
public sealed class DeadfallStone : MonoBehaviour
{
    public Tripwire trap;
    public bool Falling {get;private set;}
    public bool Resting {get;private set;}
    Rigidbody body;
    float since,still;
    bool landed;float landedAt;
    readonly Collider[] touch=new Collider[12];
    void Awake()=>body=GetComponent<Rigidbody>();
    public void Fall(){Falling=true;Resting=false;since=Time.time;still=0;landed=false;}
    public void Settle()
    {
        Falling=false;Resting=true;
        if(!body)body=GetComponent<Rigidbody>();
        if(body){body.isKinematic=true;}
        var c=GetComponent<Collider>();if(c)c.enabled=false;
    }
    void FixedUpdate()
    {
        if(!Falling || !body || body.isKinematic)return;
        if(body.linearVelocity.magnitude>2.2f && trap)
        {
            float r=transform.lossyScale.x*.55f+.08f;
            int n=Physics.OverlapSphereNonAlloc(transform.position,r,touch,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)if(touch[i].GetComponentInParent<Health>() is Health h)trap.Struck(h,transform.position);
        }
        still=body.linearVelocity.magnitude<.25f?still+Time.fixedDeltaTime:0;
        // On a grade a stone would slide on and on: a second and a half after it first lands it stays where it is.
        if(still>.6f || landed && Time.time-landedAt>1.5f || Time.time-since>7)Settle();
    }
    void OnCollisionEnter(Collision c)
    {
        if(!Falling || !trap)return;
        if(c.collider.GetComponentInParent<Health>() is Health h){if(c.relativeVelocity.magnitude>2.2f)trap.Struck(h,c.GetContact(0).point);return;}
        if(!landed){landed=true;landedAt=Time.time;trap.Landed(transform.position);}
    }
}
