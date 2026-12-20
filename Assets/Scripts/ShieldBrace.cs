using UnityEngine;

// The shield charge's rush (section 10): when a braced set's strike reaches the start of its drive the body is pushed
// forward once at the shield's rush speed (GripTuning brace rows), and the push decays with the body's other impulses.
// The strike itself is an ordinary committed strike of the braced set: stamina, buffering, contact on the shield arm,
// hit stop and posture all go through CombatController, so nothing here can land a blow or skip a cost.
public sealed class ShieldBrace : MonoBehaviour
{
    CombatController combat;
    AttackDefinition pushedFor;int pushedSequence=-1;bool stopped;
    public int Rushes {get;private set;}
    public Vector3 LastRush {get;private set;}
    public static ShieldBrace Of(CombatController c)
    {
        if(!c)return null;
        var b=c.GetComponent<ShieldBrace>();
        return b?b:c.gameObject.AddComponent<ShieldBrace>();
    }
    void Awake(){combat=GetComponent<CombatController>();}
    void Update()
    {
        if(!combat || !combat.ShieldCharging){pushedFor=null;return;}
        var a=combat.Attack;
        // Once per strike, from the end of the gather (a little before contact), straight ahead.
        // The rush ends on what the shield meets, so it drives into a body instead of through it.
        if(pushedFor==a && pushedSequence==combat.Sequence){if(!stopped && combat.Contact.Count>0){stopped=true;combat.StopShove(LastRush.normalized);}return;}
        if(combat.Progress<a.Commit)return;
        pushedFor=a;pushedSequence=combat.Sequence;stopped=false;
        var row=GripTuning.Live.Brace(combat.BracedShield);
        var ahead=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
        LastRush=ahead*row.rush;
        combat.Shove(LastRush);
        Rushes++;
    }
}
