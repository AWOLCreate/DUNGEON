using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Section 41's other trap kinds in ordinary generated runs, placed with the pits and wires (same rules: each tile once
// when it first appears, its own dice, every candidate validated, failures skipped and logged, never forced).
//   Passages  a straight stretch away from both ends, level across, walls on both sides (measured, not assumed) and
//             the roof's height measured; each kind needs what it uses: a roof high enough for an axe, a net or a
//             cracked roof, a long level run for crushing walls or a powder fuse, a falling grade for a boulder.
//   Rooms     a clear patch of floor off the protected rooms and doorway landings; a chest or reliquary also stays out
//             of the clear lanes through the room and needs room to stand behind it (its safe side).
// Kinds are chosen by TrapVariantData.chance among those the site allows; each trap's id is "<tile>.<kind>".
public sealed partial class TrapDirector
{
    public int VariantsToday {get;private set;}
    static readonly string[] PassageKinds={"darts","axe","crusher","boulder","debris","net","flame","gas","charge","jaws","glyph"};
    static readonly string[] RoomKinds={"chest","reliquary","jaws","glyph","darts","gas","flame","charge","net"};
    // Kinds that need a wall beside them (a launcher, a vent, a valve, a powder niche): in a room, near one of its walls.
    static bool WallKind(string kind)=>kind is "darts" or "gas" or "flame" or "charge" or "net";
    public sealed class Spot
    {
        public Vector3 centre,ahead,right;public float d,half,height,drop;public bool longLevel,flat;public List<Vector3> run;
        public override string ToString()=>$"half {half:F2} m, roof {height:F1} m{(flat?", level":"")}{(longLevel?", long and level":"")}{(run!=null?$", falls {drop:F1} m":"")}";
    }

    int Variants(KistaWorld w,Transform[] rs,int r0,int w0,TrapAnchors anchors)
    {
        var plan=w.plan;var tune=TrapTuning.Live;
        // Half the night's allowance is kept for the rooms (the passages come first in the loop).
        int placed=0,passageCap=(tune.maxVariantsPerDay+1)/2;
        for(int k=w0;k<plan.ways.Count && placed<passageCap;k++)
        {
            var rng=new System.Random(unchecked(plan.seed*4253+k*86969+515));
            double roll=rng.NextDouble();
            var spots=PassageSpots(w,k);
            if(spots.Count==0)continue;
            // Rare ground (a long level run in a straight arcade, a falling grade) is used more often, and for what needs it.
            bool rare=spots.Any(x=>x.longLevel && x.flat || x.run!=null);
            if(roll>=(rare?Mathf.Max(tune.passageVariantChance,tune.rareGroundChance):tune.passageVariantChance))continue;
            // The kind first (by its chance), then a site that suits it: a kind that needs rarer ground (a long level run,
            // a falling grade) is placed wherever the passage has it, instead of almost never.
            var order=spots.OrderBy(_=>rng.Next()).ToList();
            var fits=PassageKinds.Where(kind=>order.Any(x=>PassageAllows(kind,x))).ToArray();
            foreach(var kind in Kinds(fits,rng,kd=>Rare(kd)?tune.rareGroundBoost:1))
            {
                var s=order.First(x=>PassageAllows(kind,x));
                if(PlacePassage(w,k,s,rng,anchors,kind)){placed++;break;}
            }
        }
        // The Drowned Cathedral has five kinds of its own for its rooms (TrapDirectorCathedral).
        if(CathedralPlan.Here(plan))return placed+Drowned(w,rs,r0,anchors);
        for(int i=r0;i<rs.Length && i<plan.rooms.Count && placed<tune.maxVariantsPerDay;i++)
        {
            var rng=new System.Random(unchecked(plan.seed*7121+i*39119+626));
            if(Excluded(plan,i)){Reject($"variant in {plan.rooms[i].id}","protected room");continue;}
            if(rng.NextDouble()>=tune.roomVariantChance)continue;
            if(PlaceRoom(w,rs,i,rng,anchors))placed++;
        }
        // Exotic hazards (51D.4): their own random stream, so the established kinds keep the placements they had.
        for(int i=r0;i<rs.Length && i<plan.rooms.Count;i++)
        {
            var r=plan.rooms[i];
            if(r.depth<=.45f || Excluded(plan,i))continue;
            var rng=new System.Random(unchecked(plan.seed*9173+i*7717+733));
            if(rng.NextDouble()>=TrapVariantData.For("hushcap").chance)continue;
            if(PlaceHushcap(w,rs,i,rng,anchors))break;// one a night: a rarity, not a carpet
        }
        return placed;
    }
    // A hushcap grows at the foot of a deep room's wall: level floor, a wall face 1.1 m off, clear of doors and traps.
    bool PlaceHushcap(KistaWorld w,Transform[] rs,int i,System.Random rng,TrapAnchors anchors)
    {
        var plan=w.plan;var r=plan.rooms[i];var room=rs[i];var tune=TrapTuning.Live;
        string label=$"hushcap in {r.id} {r.theme}",id=r.id+".hushcap";
        if(Placed.Any(t=>t && t.id==id))return false;
        float hx=r.width*.5f-1.6f,hz=r.length*.5f-1.6f;
        if(hx<1 || hz<1){Reject(label,"room too small");return false;}
        var tries=new List<(Vector3 local,Vector3 toWall)>();
        foreach(int s in new[]{-1,1})
        {
            for(float z=-hz+.6f;z<=hz-.6f+.01f;z+=1.4f)tries.Add((new Vector3(s*(r.width*.5f-1.5f),0,z),new Vector3(s,0,0)));
            for(float x=-hx+.6f;x<=hx-.6f+.01f;x+=1.4f)tries.Add((new Vector3(x,0,s*(r.length*.5f-1.5f)),new Vector3(0,0,s)));
        }
        foreach(var (local,toWall) in tries.OrderBy(_=>rng.Next()))
        {
            var at=room.TransformPoint(local);
            if(!TrapAnchors.Support(at,out float fy,.5f,.5f) || Mathf.Abs(fy-room.position.y)>.3f){Reject(label,"no level floor");continue;}
            var floor=new Vector3(at.x,fy,at.z);
            if(!TrapAnchors.Headroom(floor,.5f,2)){Reject(label,"something stands there");continue;}
            if(TrapAnchors.Protected(w,floor,tune.doorClear*.6f,out var why)){Reject(label,why);continue;}
            if(!Spaced(floor,tune.trapSpacing,out why)){Reject(label,why);continue;}
            if(Placed.OfType<SpikePit>().Any(p=>p && (p.transform.position-floor).magnitude<3)){Reject(label,"over a pit");continue;}
            var dir=room.TransformDirection(toWall);
            if(!Wall(floor+Vector3.up*.5f,dir,out var face0)){Reject(label,"no wall face");continue;}
            float wallAt=Vector3.ProjectOnPlane(face0-floor,Vector3.up).magnitude;
            if(wallAt<.8f || wallAt>1.6f){Reject(label,$"wall face {wallAt:F1} m away (something stands before it, or an opening)");continue;}
            // The root faces along the wall with its +x towards it.
            var rot=Quaternion.LookRotation(Vector3.Cross(dir,Vector3.up));
            int seed=unchecked(plan.seed*59+i*11+Stable("hushcap"));
            var t=TrapVariant.Spawn<Hushcap>(room,id,r.id,floor,rot,seed,"",x=>x.wall=wallAt-.02f);
            Placed.Add(t);Physics.SyncTransforms();
            anchors.Add(AnchorKind.Floor,r.id,floor,Vector3.up,new Vector3(1,.1f,1),true,"","hushcap").used=id;
            Note($"TRAP place seed {plan.seed} day {plan.day}: {id} (exotic) in {r.theme} at {w.transform.InverseTransformPoint(floor):F1} (room-local {local:F1}), wall {wallAt:F2} m, clues {string.Join("+",t.clues.Select(c=>c.name.Substring(5)).Distinct())}, state {t.State}");
            return true;
        }
        return false;
    }

    // ---- Validation shared by both ------------------------------------------------------------------------------------
    // Far enough from every other trap and every fixture (a legacy plate or blade, a chest, a lever).
    bool Spaced(Vector3 at,float spacing,out string why)
    {
        why="";
        foreach(var t in Placed)
        {
            if(!t)continue;
            var p=t is Tripwire wire?wire.Mid:t.transform.position;
            if(Vector3.ProjectOnPlane(p-at,Vector3.up).magnitude<spacing && Mathf.Abs(p.y-at.y)<4){why="too near "+t.id;return false;}
        }
        if(DungeonFixtures.Live)foreach(var c in DungeonFixtures.Live.Placed)
            if(c && (c.transform.position-at).magnitude<2.5f){why="too near a fixture";return false;}
        return true;
    }
    static int Stable(string s){unchecked{int h=17;foreach(char c in s)h=h*31+c;return h;}}
    // Every kind that may be generated, in a random order weighted by its chance.
    // Kinds that need rarer ground (a long level run, a falling grade) weigh more where that ground is found.
    static bool Rare(string kind)=>kind is "crusher" or "charge" or "net" or "boulder";
    static List<string> Kinds(string[] kinds,System.Random rng,System.Func<string,float> boost)
    {
        var left=kinds.Where(k=>{var d=TrapVariantData.For(k);return d.generate && d.chance>0;}).ToList();
        var order=new List<string>();
        while(left.Count>0)
        {
            float sum=left.Sum(k=>TrapVariantData.For(k).chance*boost(k));double roll=rng.NextDouble()*sum;string pick=left[^1];
            foreach(var k in left){roll-=TrapVariantData.For(k).chance*boost(k);if(roll<=0){pick=k;break;}}
            order.Add(pick);left.Remove(pick);
        }
        return order;
    }
    static float Pick(string[] kinds,System.Func<string,bool> allowed,System.Random rng,out string kind)
    {
        kind=null;float sum=0;
        var ok=kinds.Where(k=>{var d=TrapVariantData.For(k);return d.generate && d.chance>0 && allowed(k);}).ToList();
        foreach(var k in ok)sum+=TrapVariantData.For(k).chance;
        if(sum<=0)return 0;
        double roll=rng.NextDouble()*sum;
        foreach(var k in ok){roll-=TrapVariantData.For(k).chance;if(roll<=0){kind=k;break;}}
        kind??=ok[^1];
        return sum;
    }

    // ---- Passages -----------------------------------------------------------------------------------------------------
    public List<Spot> PassageSpots(KistaWorld w,int k)
    {
        var plan=w.plan;var way=plan.ways[k];var tune=TrapTuning.Live;
        var found=new List<Spot>();
        string label=$"variant in {way.id} {way.style}";
        if(way.azure || way.a==plan.boss || way.b==plan.boss){Reject(label,"protected passage");return found;}
        if(way.style=="Bridge"){Reject(label,"open bridge");return found;}
        int n=way.steps.Length;
        float total=0;var at=new float[n];
        for(int j=1;j<n;j++){total+=Vector3.Distance(way.steps[j-1],way.steps[j]);at[j]=total;}
        Vector3 Point(float d)
        {
            d=Mathf.Clamp(d,0,total);
            for(int j=1;j<n;j++)if(at[j]>=d)return Vector3.Lerp(way.steps[j-1],way.steps[j],Mathf.InverseLerp(at[j-1],at[j],d));
            return way.steps[n-1];
        }
        Vector3 W(Vector3 local)=>w.transform.TransformPoint(local);
        float end=tune.passageEndClear+1;
        for(float d=end+1;d<=total-end-1;d+=2.5f)
        {
            Vector3 back=Point(d-1.5f),here=Point(d),fore=Point(d+1.5f);
            var flat=Vector3.ProjectOnPlane(fore-back,Vector3.up);
            if(flat.magnitude<2.6f || Vector3.Angle(Vector3.ProjectOnPlane(here-back,Vector3.up),Vector3.ProjectOnPlane(fore-here,Vector3.up))>20){Reject(label,"on a turn");continue;}
            if(Mathf.Abs(fore.y-back.y)>flat.magnitude*.6f){Reject(label,"too steep");continue;}
            var m=W(here);
            var ahead=w.transform.TransformDirection(flat.normalized);ahead.y=0;ahead.Normalize();
            var right=Vector3.Cross(Vector3.up,ahead);
            if(!TrapAnchors.Support(m,out float fy,.8f,1f)){Reject(label,"no floor");continue;}
            if(!TrapAnchors.Support(new Vector3(m.x,fy,m.z)+right*1.5f,out float ry,.3f,.3f) || !TrapAnchors.Support(new Vector3(m.x,fy,m.z)-right*1.5f,out float ly,.3f,.3f) || Mathf.Abs(ry-fy)>.04f || Mathf.Abs(ly-fy)>.04f){Reject(label,"floor not level across");continue;}
            var h=new Vector3(m.x,fy+1,m.z);
            if(!Wall(h,right,out var pb) || !Wall(h,-right,out var pa)){Reject(label,"no wall on both sides");continue;}
            float span=Vector3.Distance(pa,pb);
            if(span<4.4f || span>7){Reject(label,$"width {span:F1} m");continue;}
            var centre=(pa+pb)*.5f;centre.y=fy;
            if(TrapAnchors.Protected(w,centre,tune.passageEndClear,out var why)){Reject(label,why);continue;}
            if(!Spaced(centre,tune.trapSpacing,out why)){Reject(label,why);continue;}
            float ceiling=fy+5.75f;
            if(Physics.Raycast(centre+Vector3.up,Vector3.up,out var roof,9,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))ceiling=Mathf.Min(ceiling,roof.point.y);
            var s=new Spot{centre=centre,ahead=ahead,right=right,d=d,half=span*.5f,height=ceiling-fy};
            // Level along where it stands (a plate, a grate or an inscription laid on a stair would straddle a step).
            s.flat=Mathf.Abs(Point(d+1).y-Point(d-1).y)<.08f && TrapAnchors.Support(centre+ahead*.8f,out float ay,.3f,.3f) && TrapAnchors.Support(centre-ahead*.8f,out float by,.3f,.3f) && Mathf.Abs(ay-fy)<.04f && Mathf.Abs(by-fy)<.04f;
            // A long straight level run (crushing walls, a powder fuse, a net's cleat): 3 m each way, nearly level and straight.
            Vector3 far0=Point(d-3),far1=Point(d+3);
            s.longLevel=d-3>=tune.passageEndClear && d+3<=total-tune.passageEndClear && Mathf.Abs(far1.y-far0.y)<.3f && Mathf.Abs(here.y-far0.y)<.2f
                && Vector3.Angle(Vector3.ProjectOnPlane(here-far0,Vector3.up),Vector3.ProjectOnPlane(far1-here,Vector3.up))<12;
            // A falling grade (a boulder): 10 m that drop at least 1.2 m, starting here, either way along the passage.
            foreach(int dir in new[]{1,-1})
            {
                float d1=d+dir*10;
                if(d1<end || d1>total-end)continue;
                float drop=W(Point(d)).y-W(Point(d1)).y;
                if(drop<1.2f)continue;
                var run=new List<Vector3>();bool ok=true;
                for(float u=0;u<=10.01f;u+=1)
                {
                    var p=W(Point(d+dir*u));
                    if(!TrapAnchors.Support(p,out float py,.8f,1.2f)){ok=false;break;}
                    run.Add(new Vector3(p.x,py,p.z));
                }
                if(!ok){Reject(label,"grade without a floor");continue;}
                s.run=run;s.drop=drop;break;
            }
            found.Add(s);
        }
        return found;
    }
    static bool PassageAllows(string kind,Spot s)=>kind switch
    {
        "axe"=>s.height>=5.3f && s.half>=2.3f,
        "crusher"=>s.longLevel && s.flat && s.height>=3.6f,
        "charge"=>s.longLevel && s.flat,
        "darts" or "gas" or "flame" or "glyph" or "jaws"=>s.flat,
        "boulder"=>s.run!=null && s.height>=2.6f,
        "debris"=>s.height>=4 && s.half>=2.6f,
        "net"=>s.height>=4 && s.longLevel && s.flat,
        _=>true
    };
    bool PlacePassage(KistaWorld w,int k,Spot s,System.Random rng,TrapAnchors anchors,string kind)
    {
        var plan=w.plan;var way=plan.ways[k];
        string id=way.id+"."+kind;
        if(Placed.Any(t=>t && t.id==id))return false;
        // A boulder rests where a walker can still pass it (it stands to one side); a passage too narrow for that gets none.
        if(kind=="boulder" && !RollingBoulder.Fits(s.run.ToArray(),TrapVariantData.For("boulder").radius,out _)){Reject("boulder in "+way.id,"no lane past the resting ball"+RollingBoulder.LastFit);return false;}
        int seed=unchecked(plan.seed*53+k*7+Stable(kind));
        // The wall-side kinds go on either wall.
        var face=rng.Next(2)==0?s.ahead:-s.ahead;
        var rot=Quaternion.LookRotation(face,Vector3.up);
        float half=s.half-.01f,roof=s.height;
        TrapVariant t=kind switch
        {
            "darts"=>TrapVariant.Spawn<DartTrap>(w.transform,id,way.id,s.centre,rot,seed,"",x=>x.span=half),
            "axe"=>TrapVariant.Spawn<SwingingAxe>(w.transform,id,way.id,s.centre,Quaternion.LookRotation(s.ahead),seed,"",x=>{x.halfSpan=half;x.height=Mathf.Min(5.2f,roof-.35f);}),
            "crusher"=>TrapVariant.Spawn<CrushingWalls>(w.transform,id,way.id,s.centre,Quaternion.LookRotation(s.ahead),seed,"",x=>x.halfSpan=half),
            "boulder"=>TrapVariant.Spawn<RollingBoulder>(w.transform,id,way.id,s.run[0],Quaternion.LookRotation(Vector3.ProjectOnPlane(s.run[1]-s.run[0],Vector3.up)),seed,"",x=>x.path=s.run.ToArray()),
            "debris"=>TrapVariant.Spawn<FallingDebris>(w.transform,id,way.id,s.centre,rot,seed,"",x=>x.ceiling=roof-.05f),
            "net"=>TrapVariant.Spawn<NetTrap>(w.transform,id,way.id,s.centre,rot,seed,"",x=>{x.wall=half;x.ceiling=Mathf.Min(5.6f,roof-.1f);}),
            "flame"=>TrapVariant.Spawn<FlameVent>(w.transform,id,way.id,s.centre,rot,seed,"",x=>{x.wall=half;x.ceiling=roof-.02f;}),
            "gas"=>TrapVariant.Spawn<GasVent>(w.transform,id,way.id,s.centre,rot,seed,"",x=>x.wall=half),
            "charge"=>TrapVariant.Spawn<PowderCharge>(w.transform,id,way.id,s.centre,rot,seed,"",x=>x.wall=half),
            "jaws"=>TrapVariant.Spawn<BearTrap>(w.transform,id,way.id,s.centre+s.right*((float)rng.NextDouble()-.5f)*2,rot,seed),
            "glyph"=>TrapVariant.Spawn<WardGlyph>(w.transform,id,way.id,s.centre,rot,seed),
            _=>null
        };
        if(!t)return false;
        Placed.Add(t);Physics.SyncTransforms();
        anchors.Add(AnchorKind.Floor,way.id,t.transform.position,Vector3.up,new Vector3(1,.1f,1),true,"",kind).used=id;
        Note($"TRAP place seed {plan.seed} day {plan.day}: {id} in {way.style} passage at {w.transform.InverseTransformPoint(t.transform.position):F1}, {s}, clues {string.Join("+",t.clues.Select(c=>c.name.Substring(5)).Distinct())}, state {t.State}");
        return true;
    }

    // ---- Rooms --------------------------------------------------------------------------------------------------------
    bool PlaceRoom(KistaWorld w,Transform[] rs,int i,System.Random rng,TrapAnchors anchors)
    {
        var plan=w.plan;var r=plan.rooms[i];var room=rs[i];var tune=TrapTuning.Live;
        string label=$"variant in {r.id} {r.theme}";
        // The kinds that rarely find their ground elsewhere (a net, a powder niche) weigh more where a room wall serves.
        var kind=Kinds(RoomKinds,rng,kd=>Rare(kd)?tune.rareGroundBoost*.5f:1).FirstOrDefault();
        if(kind==null)return false;
        bool chest=kind=="chest" || kind=="reliquary";
        float hx=r.width*.5f-1.6f,hz=r.length*.5f-1.6f;
        if(hx<1 || hz<1){Reject(label,"room too small");return false;}
        var tries=new List<(Vector3 local,Vector3 toWall)>();
        bool walled=WallKind(kind);
        if(walled)
        {
            // About 2.2 m out from a wall face (the face stands some 0.4 m inside the room's width), the trap's +x towards it.
            foreach(int s in new[]{-1,1})
            {
                for(float z=-hz+.6f;z<=hz-.6f+.01f;z+=1.4f)tries.Add((new Vector3(s*(r.width*.5f-2.6f),0,z),new Vector3(s,0,0)));
                for(float x=-hx+.6f;x<=hx-.6f+.01f;x+=1.4f)tries.Add((new Vector3(x,0,s*(r.length*.5f-2.6f)),new Vector3(0,0,s)));
            }
        }
        else for(float x=-hx;x<=hx+.01f;x+=1.4f)for(float z=-hz;z<=hz+.01f;z+=1.4f)tries.Add((new Vector3(x,0,z),Vector3.zero));
        foreach(var (local,toWall) in tries.OrderBy(_=>rng.Next()))
        {
            if(chest && (Mathf.Abs(local.x)<tune.laneHalf+.8f || Mathf.Abs(local.z)<tune.laneHalf+.8f)){Reject(label,"central lane");continue;}
            var at=room.TransformPoint(local);
            if(!TrapAnchors.Support(at,out float fy,.5f,.5f) || Mathf.Abs(fy-room.position.y)>.3f){Reject(label,"no level floor");continue;}
            var floor=new Vector3(at.x,fy,at.z);
            if(!TrapAnchors.Headroom(floor,chest?.7f:.5f,2)){Reject(label,"something stands there");continue;}
            if(TrapAnchors.Protected(w,floor,tune.doorClear*.6f,out var why)){Reject(label,why);continue;}
            if(!Spaced(floor,tune.trapSpacing,out why)){Reject(label,why);continue;}
            // Not over a pit's cavity, nor where the floor is cut.
            if(Placed.OfType<SpikePit>().Any(p=>p && (p.transform.position-floor).magnitude<2.5f)){Reject(label,"over a pit");continue;}
            var face=Vector3.ProjectOnPlane(room.position-floor,Vector3.up);
            var rot=face.sqrMagnitude>.01f?Quaternion.LookRotation(face.normalized):room.rotation;
            float wallAt=0;
            if(walled)
            {
                var dir=room.TransformDirection(toWall);
                if(!Wall(floor+Vector3.up,dir,out var face0)){Reject(label,"no wall face");continue;}
                wallAt=Vector3.ProjectOnPlane(face0-floor,Vector3.up).magnitude;
                if(wallAt<1.9f || wallAt>2.9f){Reject(label,$"wall face {wallAt:F1} m away (something stands before it, or an opening)");continue;}
                rot=Quaternion.LookRotation(Vector3.Cross(dir,Vector3.up));
                // The powder niche lies 2.4 m along the wall: the wall must go on that far.
                float along=kind=="charge"?2.4f:kind=="net"?TrapVariantData.For("net").radius+1.4f:0;
                if(along>0 && (!Wall(floor+Vector3.up+rot*Vector3.forward*along,dir,out var face1) || Mathf.Abs(Vector3.ProjectOnPlane(face1-floor-rot*Vector3.forward*along,Vector3.up).magnitude-wallAt)>.1f)){Reject(label,kind=="net"?"wall breaks off before the cleat":"wall breaks off before the powder niche");continue;}
                if(kind=="net" && (r.height<4 || r.height>9)){Reject(label,"roof height unsuited to a net");continue;}
            }
            if(chest)
            {
                // The safe side is behind it: there must be room to stand there.
                var behind=floor-rot*Vector3.forward*1.1f;
                if(!TrapAnchors.Support(behind,out float by,.4f,.4f) || !TrapAnchors.Headroom(new Vector3(behind.x,by,behind.z),.4f,1.9f)){Reject(label,"no room behind the chest");continue;}
            }
            string id=r.id+"."+kind;
            if(Placed.Any(t=>t && t.id==id))return false;
            int seed=unchecked(plan.seed*59+i*11+Stable(kind));
            TrapVariant t=kind switch
            {
                "chest"=>TrapVariant.Spawn<TrappedChest>(room,id,r.id,floor,rot,seed,"",x=>x.cursed=false),
                "reliquary"=>TrapVariant.Spawn<TrappedChest>(room,id,r.id,floor,rot,seed,"",x=>x.cursed=true),
                "jaws"=>TrapVariant.Spawn<BearTrap>(room,id,r.id,floor,rot,seed),
                "glyph"=>TrapVariant.Spawn<WardGlyph>(room,id,r.id,floor,rot,seed),
                "darts"=>TrapVariant.Spawn<DartTrap>(room,id,r.id,floor,rot,seed,"",x=>x.span=wallAt-.01f),
                "gas"=>TrapVariant.Spawn<GasVent>(room,id,r.id,floor,rot,seed,"",x=>x.wall=wallAt-.01f),
                "flame"=>TrapVariant.Spawn<FlameVent>(room,id,r.id,floor,rot,seed,"",x=>{x.wall=wallAt-.01f;x.ceiling=Mathf.Min(r.height,9)-.05f;}),
                "charge"=>TrapVariant.Spawn<PowderCharge>(room,id,r.id,floor,rot,seed,"",x=>x.wall=wallAt-.01f),
                "net"=>TrapVariant.Spawn<NetTrap>(room,id,r.id,floor,rot,seed,"",x=>{x.wall=wallAt-.01f;x.ceiling=r.height-.1f;}),
                _=>null
            };
            if(!t)return false;
            Placed.Add(t);Physics.SyncTransforms();
            anchors.Add(AnchorKind.Floor,r.id,floor,Vector3.up,new Vector3(1,.1f,1),true,"",kind).used=id;
            Note($"TRAP place seed {plan.seed} day {plan.day}: {id} in {r.theme} at {w.transform.InverseTransformPoint(floor):F1} (room-local {local:F1}), clues {string.Join("+",t.clues.Select(c=>c.name.Substring(5)).Distinct())}, state {t.State}");
            return true;
        }
        return false;
    }

    // ---- Spike pit chamber --------------------------------------------------------------------------------------------
    // The ground beside the cavity (opposite its ladder) must be solid with nothing in it for an alcove 1.4 m high.
    bool ChamberFits(SpikePit pit,out string why)
    {
        why="";
        var n=pit.ladder?pit.transform.InverseTransformDirection(pit.ladder.transform.forward):Vector3.forward;
        n=Mathf.Abs(n.x)>Mathf.Abs(n.z)?new Vector3(Mathf.Sign(n.x),0,0):new Vector3(0,0,Mathf.Sign(n.z));
        bool alongX=Mathf.Abs(n.x)>0;float reach=alongX?pit.half.x:pit.half.y,width=Mathf.Min(1.6f,(alongX?pit.half.y:pit.half.x)*2-.2f);
        var across=alongX?Vector3.forward:Vector3.right;
        var local=n*(reach+.35f+.75f)+Vector3.down*(pit.depth-.85f);
        var halfLocal=across*(width*.5f+.3f)+n*.75f+Vector3.up*.85f;
        halfLocal=new Vector3(Mathf.Abs(halfLocal.x),Mathf.Abs(halfLocal.y),Mathf.Abs(halfLocal.z));
        if(!TrapAnchors.Clear(pit.transform.TransformPoint(local),halfLocal,pit.transform.rotation,out var what)){why="chamber space taken by "+what;Reject($"chamber at {pit.id}",why);return false;}
        return true;
    }
}
