using System.Linq;
using UnityEngine;

// Section 46, alarm line: a group hangs a bell cord on a tripwire in its territory (a component on a line already paid
// for: AmbushTuning.alarmCost). When the line is tripped, by a foot or by anything thrown across it from a distance (the
// tripwire already fires for a loose item crossing it), the bell rings: a loud mechanism noise from the wire. Members who
// can actually hear it (CreatureSenses' Stimulus reach) learn where, and any of the group's posted guards come to look.
// The bell carries no knowledge by itself: who heard it is decided by distance, walls and doors.
public sealed class AlarmBell : MonoBehaviour
{
    public Tripwire wire;
    public ScavGroup group;
    public string encounter="";
    public int Rings {get;private set;}
    public int Heard {get;private set;}
    public static AlarmBell Hang(Tripwire w,ScavGroup g,string encounter)
    {
        var b=w.GetComponent<AlarmBell>();if(!b)b=w.gameObject.AddComponent<AlarmBell>();
        b.wire=w;b.group=g;b.encounter=encounter;
        // The bell itself: a small brass lump at the slack peg, something to notice before stepping over.
        var bell=GameObject.CreatePrimitive(PrimitiveType.Sphere);bell.name="Sign alarm bell";ColliderStrip.Strip(bell);
        bell.transform.SetParent(w.transform,true);bell.transform.position=w.Slack.transform.position+Vector3.up*.18f;bell.transform.localScale=Vector3.one*.12f;
        var brass=Resources.Load<Material>("Art/Materials/Brass");if(brass)bell.GetComponent<Renderer>().sharedMaterial=brass;
        return b;
    }
    void OnEnable()=>TrapLedger.Changed+=Changed;
    void OnDisable()=>TrapLedger.Changed-=Changed;
    void Changed(TrapMechanism t,TrapState was,TrapState now,string by)
    {
        if(t!=wire || now!=TrapState.Triggered || DungeonParty.Guest)return;
        Rings++;
        var at=wire.Slack.transform.position;
        AudioCuePlayer.Play("Metal",at,Bus.Environment,.75f);FxWorks.Bell(at);
        Stimulus.Emit(at,null,NoiseKind.Mechanism,95,1.5f);
        if(group==null)return;
        // Tripped by a player: those who hear it go for that player (from where the line was crossed).
        Health tripper=null;
        if(by=="player")foreach(var pa in FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude).OrderBy(x=>Vector3.Distance(x.transform.position,wire.Mid)))if(pa.TryGetComponent<Health>(out var ph) && !ph.IsDead){tripper=ph;break;}
        var e=new NoiseEvent{position=at,kind=NoiseKind.Mechanism,intensity=95,duration=1.5f,time=Time.time};
        foreach(var m in group.Alive)
        {
            if(!m.brain || Stimulus.Reach(e,m.Eye,m.brain.data.hearing)<=0)continue;
            Heard++;
            group.Learn("alarm",at,-1,KistaWorld.Live?KistaWorld.Live.plan.day:0,wire.id+" tripped by "+by,m);
            var post=m.brain.GetComponent<AmbushPost>();
            if(post && post.Holding)post.Wake("alarm",tripper,wire.Mid);
            else if(tripper && m.brain.enabled)m.brain.Alert(tripper.transform,wire.Mid);
        }
        Debug.Log($"AMBUSH alarm {wire.id} rang (tripped by {by}); {Heard} of {group.Survivors} members heard it");
        var rec=AmbushLedger.Find(encounter);if(rec!=null){rec.sprung++;rec.state="Rang";rec.outcome="tripped by "+by;AmbushLedger.Changed();}
    }
}
