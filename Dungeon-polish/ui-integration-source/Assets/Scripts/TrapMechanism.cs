using System.Collections.Generic;
using UnityEngine;

// Sections 39-42: what every physical trap shares. The parts (trigger, connection, mechanism, payload, evidence,
// disarm point, reset) live in the concrete trap; this holds its identity, its state and who knows of it.
// The host decides every change (single authority); a guest never fires, damages or changes state.
public abstract class TrapMechanism : MonoBehaviour
{
    public static readonly List<TrapMechanism> All=new();
    // Stable identity: the tile (room or passage id) and what it is. The ledger keys on it.
    public string id="",tile="";
    public int seed;
    // The tribe whose group placed it ("" for the ruins' own traps, which nobody alive remembers). Creatures of that
    // tribe know it and step round it; nobody else gets that knowledge for free.
    public string owner="";
    // A trap a player set (R51D.3): owner PlayerOwner, and who set it (its blows are theirs).
    public const string PlayerOwner="player";
    public Transform setter;
    public abstract string Kind {get;}
    public TrapState State {get;private set;}=TrapState.Armed;
    public bool Live=>State==TrapState.Armed || State==TrapState.Reset;
    // Someone has seen it for what it is (the player struck it, saw it fire, or found it open).
    public bool Discovered {get;protected set;}
    public int Charges {get;protected set;}=1;
    public int Hits {get;internal set;}
    public int Kills {get;internal set;}
    public int Fired {get;protected set;}
    public string LastBy {get;protected set;}="";
    public readonly List<TrapState> History=new();
    protected virtual void OnEnable(){All.Add(this);}
    protected virtual void OnDisable(){All.Remove(this);}
    protected void Set(TrapState next,string by)
    {
        if(next==State)return;
        var was=State;State=next;LastBy=by??"";History.Add(next);
        TrapLedger.Write(this,was,LastBy);
    }
    protected void Learn(){if(Discovered)return;Discovered=true;TrapLedger.Write(this,State,LastBy);}
    // Puts a saved state back without any of its effects (no sound, no damage, no falling stones).
    public void Recall()
    {
        var r=TrapLedger.Get(id);
        if(r==null){TrapLedger.Write(this,State,"built");return;}
        State=r.State;Discovered=r.discovered;Charges=r.charges;LastBy=r.by??"";
        if(r.State!=TrapState.Armed)History.Add(r.State);
        Restored(r.State);
    }
    protected abstract void Restored(TrapState saved);
    // A real repair: re-arms a trap that has fired or been made safe, where its kind allows. Section 48 hooks call it.
    public abstract bool Repair(string by,out string why);
    // A creature knows a trap its tribe laid or took over, and the traps of its own home ground: the room it lives in and
    // the floor just outside it (TrapTuning.homeKnownRadius from where it settled). Anything else can catch it (section 42).
    // Its own kind's work never catches it. Home ground is only safe at a walk (MonsterBrain.AtAWalk): going about its own
    // room it steps round what it knows is there, but running after a quarry or for its life it does not look where it treads.
    // Everywhere else a knower keeps clear by the way it plans (TrapPaths.Path, MonsterBrain.KnowsTrap), not by immunity.
    public bool Knows(MonsterBrain m)=>m && m.data && (owner!="" && m.data.tribe.ToString()==owner || m.AtAWalk && Home(m));
    public bool Home(MonsterBrain m)
    {
        // Residents only: a creature that lives in the ruins (one of a den's own). A stranger brought in knows nothing here.
        if(!m || !m.transform.parent || !m.transform.parent.GetComponent<HuntSpawner>())return false;
        var o=m.Origin;var at=transform.position;
        if(Mathf.Abs(o.y-at.y)<3 && Vector3.ProjectOnPlane(o-at,Vector3.up).magnitude<=TrapTuning.Live.homeKnownRadius)return true;
        var w=KistaWorld.Live;if(!w || w.plan==null)return false;
        var rs=w.Rooms;
        for(int i=0;i<rs.Length && i<w.plan.rooms.Count;i++)
        {
            var r=w.plan.rooms[i];if(!rs[i])continue;
            if(Inside(rs[i],r,o) && Inside(rs[i],r,at))return true;
        }
        return false;
    }
    static bool Inside(Transform room,KistaPlan.Room r,Vector3 p){var l=room.InverseTransformPoint(p);return Mathf.Abs(l.x)<=r.width*.5f+.5f && Mathf.Abs(l.z)<=r.length*.5f+.5f && l.y>-r.depth-4 && l.y<r.height;}
    // Boss rule (section 42): a boss is not caught by the ruins' traps (its fight has its own rules and its own hall).
    public static bool Boss(Component c)=>c && c.GetComponentInParent<KistaSovereign>();
    public static bool Host=>!DungeonParty.Guest;
    // The local player's swing this frame, if it is live: who, its reach, whether it is heavy.
    protected static bool Swinging(out PlayerAttack who,out float reach,out bool heavy)
    {
        who=DungeonParty.Local<PlayerAttack>();reach=0;heavy=false;
        if(!who || !who.TryGetComponent<CombatController>(out var c) || c.Phase!=CombatPhase.Active || c.Attack==null)return false;
        reach=c.Attack.range;heavy=c.ComboIndex<0;
        return true;
    }
    // A swing lands on a point when it is within reach, in front and no higher than the chest or lower than the feet.
    protected static bool Reaches(PlayerAttack who,Vector3 point,float reach)
    {
        var flat=Vector3.ProjectOnPlane(point-who.transform.position,Vector3.up);
        if(flat.magnitude>reach+.35f || point.y>who.transform.position.y+1.9f || point.y<who.transform.position.y-.8f)return false;
        return flat.sqrMagnitude<.0001f || Vector3.Angle(flat,Vector3.ProjectOnPlane(who.transform.forward,Vector3.up))<=55;
    }
    protected static Material Hunt(string key)=>Resources.Load<Material>("Hunt/"+key);
    protected static GameObject Part(Transform parent,PrimitiveType shape,Vector3 at,Vector3 size,string material,bool solid=false,Vector3 euler=default)
    {
        var o=GameObject.CreatePrimitive(shape);
        o.transform.SetParent(parent,false);o.transform.localPosition=at;o.transform.localScale=size;o.transform.localEulerAngles=euler;
        var m=Hunt(material);if(m)o.GetComponent<Renderer>().sharedMaterial=m;
        if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }
}
