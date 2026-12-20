using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Section 43: reusable placement data on the generated tiles. Every candidate the trap director (and later the ambush
// planner) considers is kept here, accepted or rejected with its reason, so a seed's placements can be read back.
//   Floor          a block of flagstones over free space where a pit can be dug (validated: support, cavity, headroom).
//   Wall           a wall face at chest height inside a room.
//   Ceiling        a roof point above a passage or room (deadfall racks, nets).
//   WireEndpoint   a peg point on a passage wall; partner is the other end of the same line.
//   OverheadHide   above a doorway's arch on the room side, where something can wait unseen from the approach.
//   Observation    a room corner at eye height that sees at least one doorway.
//   Bait           floor just inside a doorway, in view of the opening.
//   Climb          a wall line beside a doorway that leads up to the overhead hide.
//   Landing        clear floor beside a doorway where a body dropping from the hide can land.
//   Cover          a pier or block that stops sight and blows.
//   Barricade      a doorway opening that can be obstructed (its width is the size).
// Reservations (section 48): Reserve() gives an anchor to one group; a reserved anchor is not offered to another.
public enum AnchorKind { Floor, Wall, Ceiling, WireEndpoint, OverheadHide, Observation, Bait, Climb, Landing, Cover, Barricade }

[Serializable]
public sealed class TrapAnchor
{
    public AnchorKind kind;
    public string tile="",note="",used="",reserved="";
    public Vector3 position,normal=Vector3.up,size=Vector3.one;
    public float clearance;
    public int partner=-1;
    public bool valid;
    public string reason="";
    public override string ToString()=>$"{kind} {tile} {position:F1}{(valid?"":" rejected: "+reason)}{(used!=""?" used by "+used:"")}";
}

public sealed class TrapAnchors : MonoBehaviour
{
    public static TrapAnchors Live {get;private set;}
    // All anchors (not only the selected world's) drawn in the Scene view.
    public static bool Show;
    public readonly List<TrapAnchor> anchors=new();
    public static TrapAnchors For(KistaWorld w)
    {
        if(!w)return null;
        var a=w.GetComponentInChildren<TrapAnchors>();
        if(!a){var o=new GameObject("Trap anchors");o.transform.SetParent(w.transform,false);a=o.AddComponent<TrapAnchors>();}
        Live=a;return a;
    }
    public TrapAnchor Add(AnchorKind kind,string tile,Vector3 at,Vector3 normal,Vector3 size,bool valid,string reason="",string note="")
    {
        var a=new TrapAnchor{kind=kind,tile=tile,position=at,normal=normal,size=size,valid=valid,reason=valid?"":reason,note=note};
        anchors.Add(a);return a;
    }
    public IEnumerable<TrapAnchor> Of(AnchorKind kind,string tile=null,bool validOnly=true)=>
        anchors.Where(a=>a.kind==kind && (tile==null || a.tile==tile) && (!validOnly || a.valid));
    public bool Reserve(TrapAnchor a,string group)
    {
        if(a==null || !a.valid || a.reserved!="" && a.reserved!=group || a.used!="")return false;
        a.reserved=group;return true;
    }
    public void Release(string group){foreach(var a in anchors)if(a.reserved==group)a.reserved="";}
    public int Count(AnchorKind kind,bool valid)=>anchors.Count(a=>a.kind==kind && a.valid==valid);

    // ---- Validation ---------------------------------------------------------------------------------------------------
    static readonly Collider[] hits=new Collider[32];
    static bool Solid(Collider c)=>c && !c.isTrigger && !c.GetComponentInParent<Health>() && !c.GetComponentInParent<LootItem>();
    // Floor under a point, within reach below it, flat enough to stand on.
    public static bool Support(Vector3 at,out float y,float above=.6f,float below=1.2f)
    {
        y=at.y;
        var h=Physics.RaycastAll(at+Vector3.up*above,Vector3.down,above+below,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(r=>Solid(r.collider)).OrderBy(r=>r.distance).ToArray();
        if(h.Length==0 || h[0].normal.y<.85f)return false;
        y=h[0].point.y;return true;
    }
    // Nothing solid in a box (world centre, half extents, rotation).
    public static bool Clear(Vector3 centre,Vector3 halfExtents,Quaternion rot,out string what,Collider ignore=null)
    {
        what="";
        int n=Physics.OverlapBoxNonAlloc(centre,halfExtents,hits,rot,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var c=hits[i];
            if(c==ignore || !c.enabled)continue;
            // Loot laid by the generation (remains, a spilt chest) counts; loot dropped or left lying about does not.
            if(c.GetComponentInParent<LootItem>()){if(c.transform.root.name!="__GeneratedDungeon")continue;what="loot "+c.name;return false;}
            if(RoomClutter.Passerby(c))continue;
            if(c.GetComponentInParent<Health>())continue;
            what=c.name;return false;
        }
        return true;
    }
    // Nothing fixed in a standing capsule. Creatures, the player (RoomClutter.Passerby) and loose loot are passers-by: a
    // doorway or bait post surveyed while someone stands in it is still a valid site for the whole expedition.
    public static bool Headroom(Vector3 floor,float radius,float height)
    {
        int n=Physics.OverlapCapsuleNonAlloc(floor+Vector3.up*(radius+.08f),floor+Vector3.up*Mathf.Max(radius+.09f,height-radius),radius,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(hits[i].enabled && !RoomClutter.Passerby(hits[i]) && !hits[i].GetComponentInParent<LootItem>())return false;
        return true;
    }
    public static bool Sight(Vector3 eye,Vector3 target)
    {
        foreach(var h in Physics.RaycastAll(eye,target-eye,Vector3.Distance(eye,target)-.05f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(Solid(h.collider))return false;
        return true;
    }
    public static bool Walk(Vector3 from,Vector3 to,float snap=1.5f)
    {
        if(!NavMesh.SamplePosition(from,out var a,snap,NavMesh.AllAreas) || !NavMesh.SamplePosition(to,out var b,snap,NavMesh.AllAreas))return false;
        var path=new NavMeshPath();
        return NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
    }
    // Entrances and the places a party must be able to stand: the entrance hall, the boss hall, vigils and azure rooms,
    // and a ring round every doorway (landing zones; the mandatory route always passes through them).
    public static bool Protected(KistaWorld w,Vector3 at,float radius,out string why)
    {
        why="";
        var plan=w.plan;var rooms=w.Rooms;
        for(int i=0;i<rooms.Length && i<plan.rooms.Count;i++)
        {
            var r=plan.rooms[i];
            var p=rooms[i].InverseTransformPoint(at);
            bool inside=Mathf.Abs(p.x)<r.width*.5f+.5f && Mathf.Abs(p.z)<r.length*.5f+.5f && p.y>-3 && p.y<r.height;
            if(inside && (i==0 || r.azure || i==plan.boss || r.theme=="Throne" || r.theme=="Vigil" || r.theme=="Gate")){why="protected room "+r.theme;return true;}
            foreach(var port in r.ports)
            {
                if(string.IsNullOrEmpty(port.link) && !(i==0))continue;
                var door=w.transform.TransformPoint(port.floor);
                if(Vector3.ProjectOnPlane(door-at,Vector3.up).magnitude<radius && Mathf.Abs(door.y-at.y)<3){why="doorway landing";return true;}
            }
        }
        return false;
    }

    // ---- Gizmos -------------------------------------------------------------------------------------------------------
    static Color Hue(AnchorKind k)=>k switch
    {
        AnchorKind.Floor=>new Color(1,.55f,.1f),AnchorKind.Wall=>new Color(.6f,.6f,.6f),AnchorKind.Ceiling=>new Color(.4f,.7f,1),
        AnchorKind.WireEndpoint=>Color.yellow,AnchorKind.OverheadHide=>new Color(.7f,.2f,1),AnchorKind.Observation=>Color.cyan,
        AnchorKind.Bait=>new Color(1,.85f,.2f),AnchorKind.Climb=>new Color(.3f,1,.4f),AnchorKind.Landing=>new Color(.2f,.9f,.6f),
        AnchorKind.Cover=>new Color(.5f,.4f,.3f),_=>new Color(.9f,.3f,.3f)
    };
    void OnDrawGizmos(){if(Show)Draw();}
    void OnDrawGizmosSelected(){if(!Show)Draw();}
    void Draw()
    {
        for(int i=0;i<anchors.Count;i++)
        {
            var a=anchors[i];
            var c=Hue(a.kind);if(!a.valid)c=new Color(1,0,0,.6f);else if(a.reserved!="")c=Color.Lerp(c,Color.white,.5f);
            Gizmos.color=c;
            var rot=a.normal.sqrMagnitude>.01f && Mathf.Abs(Vector3.Dot(a.normal.normalized,Vector3.up))<.99f?Quaternion.LookRotation(a.normal,Vector3.up):Quaternion.identity;
            Gizmos.matrix=Matrix4x4.TRS(a.position,rot,Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero,a.size);
            Gizmos.matrix=Matrix4x4.identity;
            if(a.clearance>0){Gizmos.color=new Color(c.r,c.g,c.b,.25f);Gizmos.DrawWireSphere(a.position+Vector3.up*a.clearance*.5f,a.clearance*.5f);}
            if(a.kind==AnchorKind.WireEndpoint && a.partner>i && a.partner<anchors.Count){Gizmos.color=Color.yellow;Gizmos.DrawLine(a.position,anchors[a.partner].position);}
            if(!a.valid){Gizmos.color=Color.red;Gizmos.DrawLine(a.position-Vector3.one*.2f,a.position+Vector3.one*.2f);}
#if UNITY_EDITOR
            if(!a.valid || Show)UnityEditor.Handles.Label(a.position+Vector3.up*.3f,a.valid?a.kind.ToString():a.kind+": "+a.reason);
#endif
        }
        foreach(var t in TrapMechanism.All)
        {
            if(t is SpikePit p && p.ladder){Gizmos.color=Color.green;Gizmos.DrawLine(p.ladder.Base,p.ladder.TopExit);}
            if(t is Tripwire w){Gizmos.color=t.Live?Color.yellow:Color.gray;Gizmos.DrawLine(w.a,w.b);if(w.rack){Gizmos.color=Color.red;Gizmos.DrawWireSphere(new Vector3(w.Drop.x,w.WireY,w.Drop.z),1.2f);}}
        }
    }
}
