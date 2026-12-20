using System;
using UnityEngine;

// Section 27: progressive injury from normalized current health, with threshold hysteresis so healing reverses the response
// without flicker. Gameplay reads MoveFactor (WeightMovement multiplies it in); presentation reads the smoothed weights
// (InjuryPosture for the body, Heartbeat and InjuryVignette for the local player). Death and respawn stay with Health and
// PlayerDeathHandler: a dead body reports no injury factor, and a revived one starts from its new health with no memory.
// Never invents an involuntary action: it only scales speed and shapes the pose.
[DisallowMultipleComponent]
public sealed class InjuryState : MonoBehaviour
{
    Health life;
    bool known;
    public InjuryBand Band {get;private set;}
    public int Crossings {get;private set;}
    public event Action<InjuryBand,InjuryBand> Changed;
    // Presentation weights, 0..1, eased toward the band's targets (never stepping in one frame).
    public float Breath {get;private set;}
    public float Guard {get;private set;}
    public float Limp {get;private set;}
    public float Red {get;private set;}
    public float Health01=>life?life.HealthPercent:1;
    public bool Dead=>life && life.IsDead;
    public float MoveFactor=>!life || life.IsDead?1:InjuryRules.MoveFactor(Band,life.HealthPercent);

    public static InjuryState Of(Component who,bool make=true)
    {
        if(!who)return null;
        var h=who.GetComponentInParent<Health>();
        if(!h)return null;
        if(h.TryGetComponent<InjuryState>(out var s))return s;
        return make?h.gameObject.AddComponent<InjuryState>():null;
    }
    void Awake(){life=GetComponent<Health>();}
    void OnEnable(){if(!life)life=GetComponent<Health>();if(life){life.DamageTaken+=Hurt;life.Revived+=Fresh;}}
    void OnDisable(){if(life){life.DamageTaken-=Hurt;life.Revived-=Fresh;}}
    void Hurt(int _)=>Evaluate();
    void Fresh(){known=false;Evaluate();}

    // Settles the band for the current health. Called on damage and every frame (healing has no event of its own).
    public InjuryBand Evaluate()
    {
        if(!life)return Band;
        float h=life.HealthPercent;
        var next=known?InjuryRules.Resolve(Band,h):InjuryRules.Plain(h);
        known=true;
        if(next!=Band)
        {
            var was=Band;Band=next;Crossings++;
            Changed?.Invoke(was,next);
        }
        return Band;
    }
    // Targets for the presentation weights by band (Healthy, Wounded, Injured, Critical, NearDeath).
    static readonly float[] breath={0,.5f,.7f,.9f,1},guard={0,.15f,.5f,.75f,1},limp={0,0,.25f,.65f,1},red={0,0,.25f,.6f,1};
    public static (float breath,float guard,float limp,float red) Targets(InjuryBand b)
    {
        int i=(int)b;return (breath[i],guard[i],limp[i],red[i]);
    }
    void Update()
    {
        Evaluate();
        var t=Targets(Dead?InjuryBand.Healthy:Band);
        // About a second to settle: readable, never a pop.
        float k=1-Mathf.Exp(-InjuryTuning.Live.presentationEase*Time.deltaTime);
        Breath=Mathf.Lerp(Breath,t.breath,k);Guard=Mathf.Lerp(Guard,t.guard,k);Limp=Mathf.Lerp(Limp,t.limp,k);Red=Mathf.Lerp(Red,t.red,k);
    }
    // Test and respawn support: snap the weights to the band now.
    public void Settle(){Evaluate();var t=Targets(Dead?InjuryBand.Healthy:Band);Breath=t.breath;Guard=t.guard;Limp=t.limp;Red=t.red;}
}
