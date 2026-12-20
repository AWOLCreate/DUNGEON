using UnityEngine;

// A body held where it stands by a trap (jaws round a leg, a net over it). Only the feet are held: the head turns and
// the camera stays the player's own. A creature tears free when its time is up; a player is freed by working the
// trap's handle (or when the trap lets go). Never moves anyone, so it cannot push a body through anything.
[DefaultExecutionOrder(500)]
public sealed class TrapHold : MonoBehaviour
{
    public TrapMechanism by;
    public Vector3 at;
    public float until=-1;
    public static bool Held(Component c)=>c && c.TryGetComponent<TrapHold>(out var h) && h.enabled;
    public static TrapHold Grip(Health h,TrapMechanism trap,float seconds)
    {
        if(!h || h.IsDead)return null;
        if(!h.TryGetComponent<TrapHold>(out var hold))hold=h.gameObject.AddComponent<TrapHold>();
        hold.by=trap;hold.at=h.transform.position;hold.until=seconds>0?Time.time+seconds:-1;hold.enabled=true;
        return hold;
    }
    public static void Free(Component c){if(c && c.TryGetComponent<TrapHold>(out var h))Destroy(h);}
    void LateUpdate()
    {
        var life=GetComponent<Health>();
        if(!by || life && life.IsDead || until>=0 && Time.time>=until){Destroy(this);return;}
        var p=transform.position;
        if(new Vector2(p.x-at.x,p.z-at.z).sqrMagnitude<.0004f)return;
        var flat=new Vector3(at.x,p.y,at.z);
        if(TryGetComponent<CharacterController>(out var cc)){bool on=cc.enabled;cc.enabled=false;transform.position=flat;cc.enabled=on;}
        else transform.position=flat;
    }
}
