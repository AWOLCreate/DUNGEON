using UnityEngine;

// Sections 19-20 for the Sovereign: he can be finished while his posture is broken (Regent.asset executable), never
// during his throne, rise, awakening or death, and a finishing blow in his first stage cannot carry him past the
// awakening threshold: the blow takes him to it and the awakening happens as it always does. If ordinary blows had already
// carried him past it, while the awakening still waited for the break to end, the finish may take most of what is left.
public sealed partial class KistaSovereign : IExecutable, IHazardOwner
{
    string IHazardOwner.HazardKind=>"Sovereign";
    void IHazardOwner.Waved(Health who)=>Waved(who);
    float kingHeldFrom,kingHeldBreak=-1,kingSpent=-1;
    bool kingHolding;
    float pierced=-1;
    static readonly RaycastHit[] sight=new RaycastHit[16];
    public Transform Root=>transform;
    // A finish is a great wound, not a whole phase: his two halves are each to be fought through.
    public Vector2 FinishShare=>book.finishShare;
    public bool Open=>data && data.executable && Life && !Life.IsDead && !Life.Invulnerable && !Awakening && !Fallen &&
        hull && hull.enabled && Phase=="Break" && !Airborne && posture.Broken && posture.Until!=kingSpent && gameObject.activeInHierarchy;
    public float OpenUntil=>posture.Until;
    public Vector3 Core=>motion!=null?motion.Point("Core"):transform.position+Vector3.up*2.6f;
    // On his knee his chest hangs well forward of where he stands: the finish is measured from there.
    public float Radius=>Phase=="Break" && motion!=null?Mathf.Max(.55f,Flat(Core-transform.position).magnitude+.12f):.55f;
    public float Height=>Phase=="Break"?2.9f:4.7f;
    public float Gap=>data?data.finishGap:1.4f;
    public bool BareHanded=>data && data.finishUnarmed;
    public ExecutionShape Physique=>ExecutionShape.Large;
    public bool InSight(Vector3 from,Transform viewer)
    {
        var to=Core-from;
        // The stone is in his breast: it cannot be reached through his back.
        if(Vector3.Angle(transform.forward,Flat(from-transform.position))>100)return false;
        int n=Physics.RaycastNonAlloc(from,to.normalized,sight,to.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var t=sight[i].transform;
            if(t.IsChildOf(transform) || viewer && t.IsChildOf(viewer) || sight[i].collider.GetComponentInParent<Health>())continue;
            return false;
        }
        return true;
    }
    public void Hold(float seconds)
    {
        if(kingHeldBreak==posture.Until || !posture.Broken)return;
        kingHeldFrom=posture.Until;kingHolding=true;
        posture.Extend(Mathf.Max(posture.Until,Time.time+Mathf.Min(seconds,CombatTuning.Live.executeHold)));
        kingHeldBreak=posture.Until;
    }
    public void Unhold(bool landed)
    {
        if(landed){pierced=Time.time;posture.Shorten(Time.time+ExecutionRules.Live.composure);kingSpent=posture.Until;}
        else if(kingHolding)posture.Shorten(kingHeldFrom);
        kingHeldBreak=posture.Until;
        kingHolding=false;
    }
    public int Cap(int amount)
    {
        if(Stage!=1)return amount;
        int floor=Mathf.FloorToInt(Life.maxHealth*awakeningThreshold);
        if(Life.CurrentHealth<=floor)floor=Mathf.Max(1,Mathf.FloorToInt(Life.maxHealth*.15f));
        return Mathf.Clamp(Life.CurrentHealth-floor,0,amount);
    }
    // Down on one knee, the sword slipped aside and the free hand on the floor, his chest in reach. A finish that he
    // survives shows in him; then he gathers himself and rises.
    void Broken()
    {
        light.Tick(this);
        if(pierced>=0)
        {
            float into=Time.time-pierced,all=motion.Length("Pierced");
            motion.Play("Pierced",into/all,1,.05f);
            if(into>=all && !posture.Broken)Gather();
            return;
        }
        float length=motion.Length("Break");
        if(Age<length)motion.Play("Break",Age/length,1,.1f);
        else motion.Play("Broken",-1,1,.12f);
        if(cueBreak!=posture.Until && Age>=length*.55f){cueBreak=posture.Until;Tread(1,1.6f);}
        if(!posture.Broken && Age>=length)Gather();
    }
    float cueBreak=-1;
    void Gather(){pierced=-1;openUntil=0;Enter("Recover");}
}
