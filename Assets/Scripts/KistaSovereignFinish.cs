using UnityEngine;

// Sections 19-20 for the Sovereign: he can be finished while his posture is broken (Regent.asset executable), never
// during his throne, rise, awakening or death, and a finishing blow in his first stage cannot carry him past the
// awakening threshold: the blow takes him to it and the awakening happens as it always does.
public sealed partial class KistaSovereign : IExecutable
{
    float kingHeldFrom,kingHeldBreak=-1,kingSpent=-1;
    bool kingHolding;
    static readonly RaycastHit[] sight=new RaycastHit[16];
    public Transform Root=>transform;
    public bool Open=>data && data.executable && Life && !Life.IsDead && !Life.Invulnerable && !Awakening && !Fallen &&
        hull && hull.enabled && Phase=="Break" && posture.Broken && posture.Until!=kingSpent && gameObject.activeInHierarchy;
    public float OpenUntil=>posture.Until;
    public Vector3 Core=>motion!=null?Chest:transform.position+Vector3.up*2.6f;
    public float Radius=>data?data.radius:.8f;
    public float Height=>data?data.height:4.3f;
    public float Gap=>data?data.finishGap:1.4f;
    public bool BareHanded=>data && data.finishUnarmed;
    public ExecutionShape Physique=>ExecutionShape.Large;
    public bool InSight(Vector3 from,Transform viewer)
    {
        var to=Core-from;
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
        if(landed){posture.Shorten(Time.time+ExecutionRules.Live.composure);kingSpent=posture.Until;}
        else if(kingHolding)posture.Shorten(kingHeldFrom);
        kingHeldBreak=posture.Until;
        kingHolding=false;
    }
    public int Cap(int amount)
    {
        if(Stage!=1)return amount;
        int floor=Mathf.FloorToInt(Life.maxHealth*awakeningThreshold);
        return Mathf.Clamp(Life.CurrentHealth-floor,0,amount);
    }
}
