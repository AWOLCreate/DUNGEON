using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Drowned Cathedral's own traps, placed when its rooms first appear (CathedralSnares picks the places). Kista's pits, plates and
// chests stay out of its rooms: a pit cut through one of these floors would open onto the tide.
public sealed partial class TrapDirector
{
    int Drowned(KistaWorld w,Transform[] rs,int r0,TrapAnchors anchors)
    {
        var plan=w.plan;var tune=TrapTuning.Live;var seen=new Dictionary<string,int>();int placed=0;
        foreach(var t in Placed)if(t && CathedralSnares.Kinds.Contains(t.Kind)){seen.TryGetValue(t.Kind,out int n);seen[t.Kind]=n+1;}
        for(int i=r0;i<rs.Length && i<plan.rooms.Count;i++)
        {
            int want=CathedralSnares.Wanted(plan,i);if(want==0)continue;
            var r=plan.rooms[i];var done=new HashSet<string>();
            foreach(var s in CathedralSnares.Order(plan,i,seen))
            {
                if(want==0)break;
                if(done.Contains(s.kind) || !TrapVariantData.For(s.kind).generate)continue;
                string id=r.id+"."+s.kind;if(Placed.Any(t=>t && t.id==id))continue;
                var room=rs[i];var at=room.TransformPoint(s.at);var rot=room.rotation*Quaternion.Euler(0,s.yaw,0);
                string label=$"{s.kind} in {r.id} {r.module}";
                if(!Sound(w,s,at,rot,out float roof,out var why) || !Spaced(at,tune.trapSpacing*.7f,out why)){Reject(label,why);continue;}
                int seed=unchecked(plan.seed*61+i*13+Stable(s.kind));
                TrapVariant t=s.kind switch
                {
                    "floodgate"=>TrapVariant.Spawn<Floodgate>(room,id,r.id,at,rot,seed,"",x=>{x.reach=s.reach;x.half=s.half;}),
                    "tollwire"=>TrapVariant.Spawn<TollWire>(room,id,r.id,at,rot,seed,"",x=>x.half=s.half),
                    "undertow"=>TrapVariant.Spawn<Undertow>(room,id,r.id,at,rot,seed),
                    "censer"=>TrapVariant.Spawn<SwingingCenser>(room,id,r.id,at,rot,seed,"",x=>{x.height=roof;x.halfSpan=s.half;}),
                    _=>TrapVariant.Spawn<Shatterglass>(room,id,r.id,at,rot,seed)
                };
                Placed.Add(t);Physics.SyncTransforms();done.Add(s.kind);seen.TryGetValue(s.kind,out int had);seen[s.kind]=had+1;placed++;want--;
                anchors.Add(AnchorKind.Floor,r.id,at,Vector3.up,new Vector3(1.5f,.1f,1.5f),true,"",s.kind).used=id;
                Note($"TRAP place seed {plan.seed} day {plan.day}: {id} in {r.module} (room-local {s.at:F1}, turned {s.yaw:F0}), clues {string.Join("+",t.clues.Select(c=>c.name.Substring(5)).Distinct())}");
            }
        }
        return placed;
    }
    // What was really built agrees with the plan: floor underfoot, nothing standing there, a wall behind or a roof above where one is needed.
    static bool Sound(KistaWorld w,CathedralSnares.Site s,Vector3 at,Quaternion rot,out float roof,out string why)
    {
        why="";roof=0;var ahead=rot*Vector3.forward;var right=rot*Vector3.right;
        bool Floor(Vector3 p,float slack=.12f)=>TrapAnchors.Support(p,out float y,.5f,.5f) && Mathf.Abs(y-at.y)<=slack;
        switch(s.kind)
        {
            case "floodgate":
                if(!Physics.Raycast(at+ahead*1.5f+Vector3.up*1.2f,-ahead,out var back,2.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || back.distance<1){why="no wall for the gate";return false;}
                for(float d=1;d<s.reach;d+=1.5f)if(!Floor(at+ahead*d)){why="no level lane";return false;}
                if(!TrapAnchors.Headroom(at+ahead*s.reach*.55f,.4f,1.8f)){why="something stands on the plate";return false;}
                return true;
            case "tollwire":
                if(!Floor(at) || !Floor(at+right*(s.half-.1f)) || !Floor(at-right*(s.half-.1f))){why="no level walk";return false;}
                return true;
            case "undertow":
                if(!Floor(at) || !Floor(at+right*.9f) || !Floor(at+ahead*.9f)){why="no level basin floor";return false;}
                return true;
            case "censer":
                if(!Floor(at) || !Floor(at+right*2) || !Floor(at-right*2)){why="no level floor";return false;}
                if(!Physics.Raycast(at+Vector3.up*2.2f,Vector3.up,out var top,24,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){why="no roof to hang from";return false;}
                roof=Mathf.Min(9,top.distance+2.2f);
                if(roof<4.6f){why="roof too low";return false;}
                if(!TrapAnchors.Clear(at+Vector3.up*1.6f,new Vector3(2.4f,1.2f,.35f),rot,out why)){why="the swing is not clear: "+why;return false;}
                return true;
            default:
                if(!Floor(at) || !Floor(at+ahead*2)){why="no level floor";return false;}
                if(!Physics.Raycast(at+Vector3.up*1.2f,-ahead,out var wall,1.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){why="no wall behind it";return false;}
                if(!TrapAnchors.Headroom(at+ahead*.4f,.35f,2)){why="something stands there";return false;}
                return true;
        }
    }
}

// The way moving water takes a body: along the floor, as far as the masonry lets it.
public static class SeaPush
{
    // False once something solid has it.
    public static bool Move(Health h,Vector3 step)
    {
        if(!h || h.IsDead)return false;
        if(h.TryGetComponent<CharacterController>(out var body))
        {
            if(!body.enabled)return false;
            var was=h.transform.position;body.Move(step+Vector3.down*.02f);var went=h.transform.position-was;went.y=0;return went.magnitude>step.magnitude*.4f;
        }
        if(!h.TryGetComponent<MonsterBrain>(out _) || !UnityEngine.AI.NavMesh.SamplePosition(h.transform.position,out var from,1.2f,UnityEngine.AI.NavMesh.AllAreas))return false;
        bool stopped=UnityEngine.AI.NavMesh.Raycast(from.position,from.position+step,out var edge,UnityEngine.AI.NavMesh.AllAreas);
        var to=stopped?edge.position:from.position+step;if(UnityEngine.AI.NavMesh.SamplePosition(to,out var floor,1,UnityEngine.AI.NavMesh.AllAreas))to=floor.position;
        h.transform.position=to;return !stopped;
    }
}
