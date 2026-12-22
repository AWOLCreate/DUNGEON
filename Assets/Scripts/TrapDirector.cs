using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Sections 38 and 43: puts tripwires and concealed spike pits into ordinary generated runs of the redesigned ruins.
//
// What happened to the prototypes (section 38): the original tripwire (a red box trigger dropping boulders) and the pit
// under a collapsing false floor (DungeonTrap.cs: TrapType.Tripwire, TrapType.Pit, CollapsingFloorCover) were built only by
// DungeonGenerationDirector.BuildPropsAndTraps, on the legacy grid path (retired, see git history). GenerateDungeonInternal returned right after
// KistaWorld.Create for every destination with a biome kit, so no generated run since the Kista redesign has had one.
// The legacy builders also assumed grid cells ("Floor_" tiles, PitCells) the new tiles do not have, damaged only objects
// tagged Player, and the pit killed outright. Rather than revert the redesign, this places new mechanisms on the new
// tiles: the same ideas (a line that drops stones, a floor that gives way into a pit) built from the tiles themselves.
//
// Placement follows DungeonFixtures: each room and passage once, when it first appears (a night of growth adds more),
// on dice of its own (seeded by the plan's seed and the tile's index, not the day), so nothing else in the room moves and
// the same expedition always gets the same traps. Every candidate is validated (TrapAnchors) and failures are skipped,
// never forced. Results and rejections are logged ("TRAP place", "TRAP reject").
[DefaultExecutionOrder(200)]
public sealed partial class TrapDirector : MonoBehaviour
{
    public static TrapDirector Live {get;private set;}
    public readonly List<TrapMechanism> Placed=new();
    public readonly List<string> Log=new();
    public readonly Dictionary<string,int> Rejected=new();
    public int PitsToday {get;private set;}
    public int WiresToday {get;private set;}
    KistaWorld world;
    int rooms,ways;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Trap director");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<TrapDirector>();
    }
    void Update()
    {
        var now=KistaWorld.Live;
        if(now!=world){world=now;rooms=ways=0;Placed.Clear();Rejected.Clear();marked.Clear();}
        if(!world || world.plan==null || !TrapTuning.Live.generate)return;
        // As with fixtures: until trap state travels between machines, a party's dungeon has none (network play unverified).
        if(DungeonParty.Host || DungeonParty.Guest)return;
        TrapLedger.Begin(world.plan.expedition);
        var rs=world.Rooms;
        if(rooms>=rs.Length && ways>=world.plan.ways.Count){Areas(world);return;}
        try{Furnish(world,rs);}
        catch(System.Exception e){Debug.LogWarning($"TRAP placement skipped: {e}");rooms=rs.Length;ways=world.plan.ways.Count;}
        Areas(world,true);
    }
    void Note(string line){Log.Add(line);Debug.Log(line);}
    void Reject(string what,string why){string key=what+": "+why;Rejected.TryGetValue(key,out int n);Rejected[key]=n+1;}

    void Furnish(KistaWorld w,Transform[] rs)
    {
        var plan=w.plan;var tune=TrapTuning.Live;
        var anchors=TrapAnchors.For(w);
        Physics.SyncTransforms();
        int r0=rooms,w0=ways;
        rooms=Mathf.Min(rs.Length,plan.rooms.Count);ways=plan.ways.Count;
        // Anchors for the new tiles (section 43): doorways, corners, walls, roofs, cover.
        for(int i=r0;i<rooms;i++)Survey(w,rs,i,anchors);
        // Pits: one per room at most.
        var sites=new List<(int room,Site site)>();
        int eligible=0;
        for(int i=r0;i<rooms;i++)
        {
            var list=PitSites(w,rs,i,anchors,out bool ok);
            if(ok)eligible++;
            if(list.Count==0)continue;
            var rng=new System.Random(unchecked(plan.seed*7919+i*104729+31337));
            sites.Add((i,list[rng.Next(list.Count)]));
        }
        int pitCap=Mathf.Min(tune.maxPitsPerDay,1+eligible/4),pits=0;
        foreach(var (i,site) in sites)
        {
            if(pits>=pitCap)break;
            var rng=new System.Random(unchecked(plan.seed*7919+i*104729+4242));
            if(rng.NextDouble()<tune.pitChance && Dig(w,rs,i,site,rng))pits++;
        }
        if(pits==0 && tune.atLeastOne && sites.Count>0)
        {
            var (i,site)=sites[0];
            if(Dig(w,rs,i,site,new System.Random(unchecked(plan.seed*7919+i*104729+4243))))pits++;
        }
        // Section 41 alternative falls, a lower route (R41.16): the stair Gallery's floor over the tunnel to the lower
        // level is a false floor. Whoever goes through lands in the tunnel, a fall of 3.6 m, and walks on: down to the
        // lower level or back up the spiral.
        for(int i=r0;i<rooms;i++)if(StairGallery(plan,i))FalseFloor(w,rs,i,anchors);
        // Wires: one per passage at most.
        var lines=new List<(int way,Line line)>();
        int passages=0;
        for(int k=w0;k<ways;k++)
        {
            var list=WireSites(w,rs,k,anchors);
            if(list.Count==0)continue;
            passages++;
            var rng=new System.Random(unchecked(plan.seed*6007+k*15485863+777));
            lines.Add((k,list[rng.Next(list.Count)]));
        }
        int wireCap=Mathf.Min(tune.maxWiresPerDay,1+(ways-w0)/4),wires=0;
        foreach(var (k,line) in lines)
        {
            if(wires>=wireCap)break;
            var rng=new System.Random(unchecked(plan.seed*6007+k*15485863+991));
            if(rng.NextDouble()<tune.wireChance && Stretch(w,k,line,rng))wires++;
        }
        if(wires==0 && tune.atLeastOne && lines.Count>0)
        {
            var (k,line)=lines[0];
            if(Stretch(w,k,line,new System.Random(unchecked(plan.seed*6007+k*15485863+992))))wires++;
        }
        PitsToday=pits;WiresToday=wires;
        VariantsToday=Variants(w,rs,r0,w0,anchors);
        Note($"TRAP seed {plan.seed} day {plan.day}: rooms {r0}-{rooms-1} passages {w0}-{ways-1}: {pits} pits (of {sites.Count} rooms with a valid site, cap {pitCap}), {wires} tripwires (of {lines.Count} passages with a valid line, cap {wireCap}), {VariantsToday} other traps (cap {tune.maxVariantsPerDay})");
        foreach(var kv in Rejected.OrderByDescending(kv=>kv.Value))Note($"TRAP reject seed {plan.seed} day {plan.day}: {kv.Key} x{kv.Value}");
        Rejected.Clear();
    }

    // ---- Pits ---------------------------------------------------------------------------------------------------------
    public sealed class Site{public Transform tile;public BoxCollider hull;public int i0,j0;public Vector3 centre;public Vector2 half;public TrapAnchor anchor;public readonly List<(Transform tile,int i0,int j0)> extra=new();}
    static bool Excluded(KistaPlan plan,int i)
    {
        var r=plan.rooms[i];
        // A pit cut through a cathedral floor would open onto the tide under it.
        return CathedralPlan.Here(plan) || i==0 || r.azure || i==plan.boss || r.theme=="Throne" || r.theme=="Vigil" || r.theme=="Gate";
    }
    List<Site> PitSites(KistaWorld w,Transform[] rs,int i,TrapAnchors anchors,out bool eligible)
    {
        var plan=w.plan;var r=plan.rooms[i];var room=rs[i];var tune=TrapTuning.Live;
        var found=new List<Site>();
        eligible=!Excluded(plan,i);
        string label=$"pit site in {r.id} {r.theme}";
        if(!eligible){Reject(label,"protected room");return found;}
        var hulls=room.GetComponentsInChildren<BoxCollider>().Where(b=>b.name=="Hull" && b.transform.parent==room && Quaternion.Angle(b.transform.localRotation,Quaternion.identity)<.5f).ToArray();
        var fixtures=DungeonFixtures.Live?DungeonFixtures.Live.Placed.Where(c=>c).Select(c=>c.transform.position).ToArray():new Vector3[0];
        var ports=r.ports.Where(p=>!string.IsNullOrEmpty(p.link)).Select(p=>w.transform.TransformPoint(p.floor)).ToArray();
        foreach(Transform tile in room)
        {
            if(!(tile.name.StartsWith("Flags") || tile.name.StartsWith("Crypt")) || Mathf.Abs(tile.localPosition.y)>.01f || Mathf.Abs(tile.localScale.y-1)>.01f)continue;
            if(!tile.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh || !mf.sharedMesh.isReadable || Quaternion.Angle(tile.localRotation,Quaternion.identity)>.5f)continue;
            var b=mf.sharedMesh.bounds;
            if(b.size.y>.4f || b.max.y>.05f){Reject(label,"tile not a flagstone slab");continue;}
            float cw=b.size.x/4*tile.localScale.x,ch=b.size.z/4*tile.localScale.z;
            if(cw<.55f || ch<.55f || cw>1.3f || ch>1.3f){Reject(label,"stones too small or large");continue;}
            for(int i0=0;i0<=2;i0++)for(int j0=0;j0<=2;j0++)
            {
                var mc=new Vector3(b.min.x+(i0+1)*b.size.x/4,0,b.min.z+(j0+1)*b.size.z/4);
                var centre=tile.localPosition+Vector3.Scale(mc,tile.localScale);
                var half=new Vector2(cw,ch);
                var site=new Site{tile=tile,i0=i0,j0=j0,centre=centre,half=half};
                string why=CheckPit(w,room,r,site,hulls,fixtures,ports,tune);
                var at=room.TransformPoint(centre);
                if(why!=""){Reject(label,why);if(why!="central lane" && why!="against a wall")anchors.Add(AnchorKind.Floor,r.id,at,Vector3.up,new Vector3(half.x*2,.1f,half.y*2),false,why);continue;}
                site.anchor=anchors.Add(AnchorKind.Floor,r.id,at,Vector3.up,new Vector3(half.x*2,tune.pitDepth,half.y*2),true,"",$"tile {tile.GetSiblingIndex()} block {i0},{j0}");
                site.anchor.clearance=2.2f;
                found.Add(site);
            }
        }
        return found;
    }
    // ---- The false floor over the stair tunnel (section 41, a lower route) -------------------------------------------
    // The Gallery whose spiral leads to the lower level, and the tunnel under its floor (KistaWorld.UnderTunnel): from the
    // spiral's foot (x 6.9) to the Gallery's east wall, 3.5 m wide about z = KistaPlan.UndercroftTunnelZ, floor at -3.6.
    public static bool StairGallery(KistaPlan plan,int i)
    {
        var r=plan.rooms[i];
        return r.theme=="Gallery" && r.ports.Length>1 && r.ports[1].kind==KistaPlan.StairPort && !string.IsNullOrEmpty(r.ports[1].link);
    }
    // Where the Gallery's floor meets the landing beside the spiral's first tread (KistaArchitecture.Undercroft: the well's
    // north edge, the only side without a parapet): the way onto the stair. Nothing that blocks may stand within
    // StairHeadClear of it (a protected route, section 43).
    public const float StairHeadClear=3f;
    public static bool StairHead(KistaWorld w,int i,out Vector3 head)
    {
        head=default;
        if(!w || i<0 || i>=w.plan.rooms.Count || i>=w.Rooms.Length || !w.Rooms[i] || !StairGallery(w.plan,i))return false;
        head=w.Rooms[i].TransformPoint(new Vector3(4.7f,0,4.6f));return true;
    }
    // True where something that blocks must not stand in a stair Gallery: in the well itself (its treads and landing, 8 m
    // square about x 6, with a walker's width round it) or within StairHeadClear of the stair's head.
    public static bool StairKeep(KistaWorld w,int i,Vector3 at)
    {
        if(!StairHead(w,i,out var head))return false;
        var l=w.Rooms[i].InverseTransformPoint(at);
        if(Mathf.Abs(l.x-6)<4.9f && Mathf.Abs(l.z)<4.9f)return true;
        var d=head-at;d.y=0;return d.magnitude<StairHeadClear;
    }
    const float TunnelX0=6.9f;
    static float TunnelZ0=>KistaPlan.UndercroftTunnelZ-KistaWorld.TunnelSouth;
    static float TunnelZ1=>KistaPlan.UndercroftTunnelZ+KistaWorld.TunnelNorth;
    static bool OverTunnel(KistaPlan.Room r,Vector3 c,Vector2 half,float margin)=>
        c.x+half.x>TunnelX0-margin && c.x-half.x<r.width*.5f+margin && c.z+half.y>TunnelZ0-margin && c.z-half.y<TunnelZ1+margin;
    static bool InsideTunnel(KistaPlan.Room r,Vector3 c,Vector2 half,float margin)=>
        c.x-half.x>=TunnelX0+margin && c.x+half.x<=r.width*.5f-margin && c.z-half.y>=TunnelZ0+margin && c.z+half.y<=TunnelZ1-margin;
    public SpikePit FalseFloorToday {get;private set;}
    bool FalseFloor(KistaWorld w,Transform[] rs,int i,TrapAnchors anchors)
    {
        var plan=w.plan;var r=plan.rooms[i];var room=rs[i];var tune=TrapTuning.Live;
        string id=r.id+".drop",label=$"false floor in {r.id} {r.theme}";
        FalseFloorToday=null;
        if(Placed.Any(t=>t && t.id==id))return false;
        var hulls=room.GetComponentsInChildren<BoxCollider>().Where(b=>b.name=="Hull" && b.transform.parent==room && Quaternion.Angle(b.transform.localRotation,Quaternion.identity)<.5f).ToArray();
        var ports=r.ports.Where(p=>!string.IsNullOrEmpty(p.link) && p.kind!=KistaPlan.StairPort).Select(p=>w.transform.TransformPoint(p.floor)).ToArray();
        var sites=new List<Site>();
        foreach(Transform tile in room)
        {
            if(!(tile.name.StartsWith("Flags") || tile.name.StartsWith("Crypt")) || Mathf.Abs(tile.localPosition.y)>.01f || Mathf.Abs(tile.localScale.y-1)>.01f)continue;
            if(!tile.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh || !mf.sharedMesh.isReadable || Quaternion.Angle(tile.localRotation,Quaternion.identity)>.5f)continue;
            var b=mf.sharedMesh.bounds;
            if(b.size.y>.4f || b.max.y>.05f)continue;
            float cw=b.size.x/4*tile.localScale.x,ch=b.size.z/4*tile.localScale.z;
            if(cw<.55f || ch<.55f || cw>1.3f || ch>1.3f){Reject(label,"stones too small or large");continue;}
            for(int i0=0;i0<=2;i0++)for(int j0=0;j0<=2;j0++)
            {
                var mc=new Vector3(b.min.x+(i0+1)*b.size.x/4,0,b.min.z+(j0+1)*b.size.z/4);
                var site=new Site{tile=tile,i0=i0,j0=j0,centre=tile.localPosition+Vector3.Scale(mc,tile.localScale),half=new Vector2(cw,ch)};
                if(!InsideTunnel(r,site.centre,site.half,.2f))continue;
                string why=CheckDrop(w,room,r,site,hulls,ports);
                var at=room.TransformPoint(site.centre);
                if(why!=""){Reject(label,$"{why} (block at {site.centre.x:F2},{site.centre.z:F2}, {site.half.x*2:F2} x {site.half.y*2:F2} m)");anchors.Add(AnchorKind.Floor,r.id,at,Vector3.up,new Vector3(site.half.x*2,.1f,site.half.y*2),false,why,"false floor");continue;}
                sites.Add(site);
            }
        }
        if(sites.Count==0){Reject(label,"no block of stones wholly over the tunnel");return false;}
        // The block nearest the middle of the tunnel's run.
        float mid=(TunnelX0+r.width*.5f)*.5f;
        var s=sites.OrderBy(x=>Mathf.Abs(x.centre.x-mid)+Mathf.Abs(x.centre.z-(TunnelZ0+TunnelZ1)*.5f)).First();
        var world=room.TransformPoint(s.centre);
        s.anchor=anchors.Add(AnchorKind.Floor,r.id,world,Vector3.up,new Vector3(s.half.x*2,KistaPlan.UndercroftDepth,s.half.y*2),true,"","false floor over the stair tunnel");
        s.anchor.clearance=KistaPlan.UndercroftDepth;
        var land=world+Vector3.down*KistaPlan.UndercroftDepth;
        anchors.Add(AnchorKind.Landing,r.id,land,Vector3.up,new Vector3(s.half.x*2,.1f,s.half.y*2),true,"","under the false floor: the tunnel to the lower level");
        var rng=new System.Random(unchecked(plan.seed*31+i*7+5));
        bool sturdy=rng.NextDouble()<tune.sturdyShare,quick=rng.NextDouble()<tune.quickShare;
        var pit=SpikePit.Make(room,s.tile,s.hull,s.i0,s.j0,id,r.id,unchecked(plan.seed*31+i*7+5),KistaPlan.UndercroftDepth,sturdy,quick,"",s.extra,true);
        pit.threshold=sturdy?tune.sturdyCover:tune.weakCover;pit.crack=quick?tune.quickCrack:tune.slowCrack;
        // A longer drop than a pit's: the fall alone hurts more, and nothing waits below but the tunnel floor.
        pit.fallDamage=Mathf.RoundToInt(tune.fallDamage*1.6f);
        s.anchor.used=id;
        Placed.Add(pit);FalseFloorToday=pit;
        Physics.SyncTransforms();
        Note($"TRAP place seed {plan.seed} day {plan.day}: {id} (false floor) in {r.theme} over the stair tunnel at {w.transform.InverseTransformPoint(world):F1} (room-local {s.centre:F1}), hole {pit.half.x*2:F2} x {pit.half.y*2:F2} m, drop {KistaPlan.UndercroftDepth:F1} m, {(sturdy?"sturdy":"weak")} {(quick?"quick":"slow")} cover, clues {string.Join("+",pit.clues)}, state {pit.State}");
        return true;
    }
    // Whether a mesh has any part on the opening at floor height (room frame; face: the opening's slab). A mesh that cannot
    // be read counts as touching.
    static bool Touches(Transform room,Transform piece,Mesh mesh,Bounds face)
    {
        if(!mesh.isReadable)return true;
        var probe=new Bounds(face.center+Vector3.up*.25f,face.size+Vector3.up*.5f);
        var verts=mesh.vertices;var tris=mesh.triangles;
        for(int t=0;t<tris.Length;t+=3)
        {
            Vector3 a=room.InverseTransformPoint(piece.TransformPoint(verts[tris[t]])),b=room.InverseTransformPoint(piece.TransformPoint(verts[tris[t+1]])),c=room.InverseTransformPoint(piece.TransformPoint(verts[tris[t+2]]));
            var tb=new Bounds(a,Vector3.zero);tb.Encapsulate(b);tb.Encapsulate(c);
            if(!tb.Intersects(probe))continue;
            // Small triangles: their box is close enough. A large one is tested at its corners and middle.
            if(tb.size.magnitude<.6f || probe.Contains(a) || probe.Contains(b) || probe.Contains(c) || probe.Contains((a+b+c)/3))return true;
        }
        return false;
    }
    // "" when the block can be a false floor over the tunnel; otherwise why not.
    static string CheckDrop(KistaWorld w,Transform room,KistaPlan.Room r,Site s,BoxCollider[] hulls,Vector3[] ports)
    {
        float hx=s.half.x,hz=s.half.y;var c=s.centre;var world=room.TransformPoint(c);var rot=room.rotation;
        // The Gallery's floor round the well is laid in strips that meet over the tunnel: the floor under the middle of the
        // block will do (the hole is cut out of every floor collider it reaches, and the rim is tested for support below).
        BoxCollider hull=null;
        foreach(var h in hulls)
        {
            var hc=h.transform.localPosition+h.center;
            if(Mathf.Abs(hc.y+h.size.y*.5f-s.tile.localPosition.y)>.03f)continue;
            if(Mathf.Abs(c.x-hc.x)<=h.size.x*.5f && Mathf.Abs(c.z-hc.z)<=h.size.z*.5f){hull=h;break;}
        }
        if(!hull)return "no floor under it";
        var face=new Bounds(c,new Vector3(2*hx-.3f,.08f,2*hz-.3f));
        s.extra.Clear();
        foreach(var mr in room.GetComponentsInChildren<MeshRenderer>())
        {
            if(mr.transform==s.tile || !mr.enabled || !mr.TryGetComponent<MeshFilter>(out var omf) || !omf.sharedMesh || !InRoom(room,mr.transform,omf.sharedMesh.bounds).Intersects(face))continue;
            // An arch's box spans the open floor between its feet: only what the mesh itself puts on the opening counts.
            if(!Touches(room,mr.transform,omf.sharedMesh,face))continue;
            if(!Joints(mr.transform,s,out int oi,out int oj))return "another piece laid over it ("+mr.name.Split(' ','(')[0]+")";
            s.extra.Add((mr.transform,oi,oj));
        }
        s.hull=hull;
        for(int k=0;k<8;k++)
        {
            float ang=k*Mathf.PI/4;
            var rim=room.TransformPoint(c+new Vector3(Mathf.Cos(ang)*(hx+.3f),0,Mathf.Sin(ang)*(hz+.3f)));
            if(!TrapAnchors.Support(rim,out float y,.4f,.4f) || Mathf.Abs(y-world.y)>.06f)return "rim unsupported";
        }
        if(!TrapAnchors.Clear(world+Vector3.up*1.2f,new Vector3(hx+.45f,1.1f,hz+.45f),rot,out var what))return what.StartsWith("loot")?"loot on it":"furniture on it";
        // Cavity: open air from under the slab down to the tunnel floor (nothing in the tunnel under it).
        float d=KistaPlan.UndercroftDepth;
        if(!TrapAnchors.Clear(world+Vector3.down*(d*.5f+.1f),new Vector3(hx-.05f,d*.5f-.45f,hz-.05f),rot,out var under))return "something in the tunnel under it ("+under+")";
        // Landing: the tunnel floor under it, with headroom, and walks from there both ways: down to the lower level and
        // up the spiral to the Gallery's floor.
        var land=world+Vector3.down*d;
        if(!TrapAnchors.Support(land,out float ly,.4f,.4f) || Mathf.Abs(ly-land.y)>.1f)return "no tunnel floor under it";
        if(!TrapAnchors.Headroom(new Vector3(land.x,ly,land.z),.4f,1.8f))return "no headroom in the tunnel";
        // The lower room this Gallery's own stair passage goes down to (its own lower level, or a shared one).
        int gi=w.plan.rooms.IndexOf(r);var stair=w.plan.ways.FirstOrDefault(x=>x.id==r.ports[1].link);
        int lower=stair==null?-1:stair.a==gi?stair.b:stair.a;
        if(lower<=0 || !TrapAnchors.Walk(land,w.Rooms[lower].position,2))return "no walk from the landing to the lower level";
        if(!TrapAnchors.Walk(land,room.TransformPoint(new Vector3(-r.width*.25f,0,0)),2))return "no walk from the landing back up to the Gallery";
        bool seen=false;
        foreach(var p in ports)if(TrapAnchors.Sight(p+Vector3.up*1.6f,world+Vector3.up*.08f)){seen=true;break;}
        if(!seen)return "not visible from any doorway";
        return "";
    }
    // "" when the block can hold a pit; otherwise why not.
    static string CheckPit(KistaWorld w,Transform room,KistaPlan.Room r,Site s,BoxCollider[] hulls,Vector3[] fixtures,Vector3[] ports,TrapTuning tune)
    {
        float hx=s.half.x,hz=s.half.y;var c=s.centre;
        // A pit's walls and stakes would stand in the tunnel under the stair Gallery (the false floor there opens into it instead).
        if(StairGallery(w.plan,w.plan.rooms.IndexOf(r)) && OverTunnel(r,c,s.half,.65f))return "over the stair tunnel";
        // Lanes door to door through the room's middle stay clear, and so does its middle (where its residents wait).
        if(Mathf.Abs(c.x)-hx-.5f<tune.laneHalf || Mathf.Abs(c.z)-hz-.5f<tune.laneHalf)return "central lane";
        if(Mathf.Abs(c.x)+hx>r.width*.5f-1.2f || Mathf.Abs(c.z)+hz>r.length*.5f-1.2f)return "against a wall";
        var world=room.TransformPoint(c);
        foreach(var p in ports)if(Vector3.ProjectOnPlane(p-world,Vector3.up).magnitude-Mathf.Max(hx,hz)<tune.doorClear)return "doorway landing";
        if(TrapAnchors.Protected(w,world,tune.doorClear*.6f,out var prot))return prot;
        // The floor collider under the block (the hole is cut from it) and its rim.
        BoxCollider hull=null;
        foreach(var h in hulls)
        {
            var hc=h.transform.localPosition+h.center;
            if(Mathf.Abs(hc.y+h.size.y*.5f-s.tile.localPosition.y)>.03f)continue;
            if(Mathf.Abs(c.x-hc.x)+hx+.35f<=h.size.x*.5f && Mathf.Abs(c.z-hc.z)+hz+.35f<=h.size.z*.5f){hull=h;break;}
        }
        if(!hull)return "no single floor under it";
        // Nothing else drawn over the opening (a step, a column, clutter): the hole must look like a hole. A second floor
        // slab over the same ground is cut too, but only where its stone joints meet the opening's edges.
        // In the room's own frame: a room stands at any yaw, and world-aligned bounds of its tiles would overlap their neighbours.
        var face=new Bounds(c,new Vector3(2*hx-.3f,.08f,2*hz-.3f));
        s.extra.Clear();
        foreach(var mr in room.GetComponentsInChildren<MeshRenderer>())
        {
            if(mr.transform==s.tile || !mr.enabled || !mr.TryGetComponent<MeshFilter>(out var omf) || !omf.sharedMesh || !InRoom(room,mr.transform,omf.sharedMesh.bounds).Intersects(face))continue;
            var o=mr.transform;
            if(!Joints(o,s,out int oi,out int oj))return "another piece laid over it ("+mr.name.Split(' ','(')[0]+")";
            s.extra.Add((o,oi,oj));
        }
        s.hull=hull;
        var rot=room.rotation;
        for(int k=0;k<8;k++)
        {
            float ang=k*Mathf.PI/4;
            var rim=room.TransformPoint(c+new Vector3(Mathf.Cos(ang)*(hx+.3f),0,Mathf.Sin(ang)*(hz+.3f)));
            if(!TrapAnchors.Support(rim,out float y,.4f,.4f) || Mathf.Abs(y-world.y)>.06f)return "rim unsupported";
        }
        // Headroom: nothing stands on it (furniture, loot, fixtures).
        if(!TrapAnchors.Clear(world+Vector3.up*1.2f,new Vector3(hx+.45f,1.1f,hz+.45f),rot,out var what))return what.StartsWith("loot")?"loot on it":"furniture on it";
        foreach(var f in fixtures)if(Vector3.ProjectOnPlane(f-world,Vector3.up).magnitude<Mathf.Max(hx,hz)+1.2f)return "a fixture beside it";
        // Cavity: free space under the floor, and no other room or passage below.
        float d=tune.pitDepth;
        if(!TrapAnchors.Clear(world+Vector3.down*(d*.5f+.4f),new Vector3(hx+.35f,d*.5f+.05f,hz+.35f),rot,out _))return "solid ground or a room below";
        var cell=new KistaPlan.Cell{center=w.transform.InverseTransformPoint(world)+Vector3.down*(d*.5f+.2f),size=new Vector3(2*hx+.8f,d+.4f,2*hz+.8f),yaw=r.yaw,id="pit"};
        foreach(var other in w.plan.cells)if(other.id!=r.id && cell.Overlaps(other))return "volume "+other.id+" below";
        // A way out: the climber's landing on the rim, toward the middle of the room, can be stood on and walked from.
        var mid=-c;mid.y=0;
        var n=Mathf.Abs(mid.x)/hx>Mathf.Abs(mid.z)/hz?new Vector3(Mathf.Sign(mid.x),0,0):new Vector3(0,0,Mathf.Sign(mid.z));
        var exit=room.TransformPoint(c+n*((Mathf.Abs(n.x)>0?hx:hz)+.56f));
        if(!TrapAnchors.Support(exit,out float ey,.4f,.4f) || !TrapAnchors.Headroom(new Vector3(exit.x,ey,exit.z),.4f,1.8f))return "no landing for a climber";
        if(!TrapAnchors.Walk(exit,room.position,2))return "no walk from the landing to the room";
        // The clue can be seen from an approach: from at least one doorway at eye height.
        bool seen=false;
        foreach(var p in ports)if(TrapAnchors.Sight(p+Vector3.up*1.6f,world+Vector3.up*.08f)){seen=true;break;}
        if(!seen)return "not visible from any doorway";
        return "";
    }
    static Bounds InRoom(Transform room,Transform t,Bounds local)
    {
        var box=new Bounds(room.InverseTransformPoint(t.TransformPoint(local.min)),Vector3.zero);
        for(int k=1;k<8;k++)box.Encapsulate(room.InverseTransformPoint(t.TransformPoint(new Vector3((k&1)!=0?local.max.x:local.min.x,(k&2)!=0?local.max.y:local.min.y,(k&4)!=0?local.max.z:local.min.z))));
        return box;
    }
    // Whether another floor tile of the room lies flat at the same height with a stone grid whose joints meet the edges of
    // the opening, and which 2x2 block of its stones that is.
    static bool Joints(Transform o,Site s,out int i0,out int j0)
    {
        i0=j0=-1;
        if(!(o.name.StartsWith("Flags") || o.name.StartsWith("Crypt")) || o.parent!=s.tile.parent || Mathf.Abs(o.localPosition.y-s.tile.localPosition.y)>.01f)return false;
        if(Quaternion.Angle(o.localRotation,Quaternion.identity)>.5f || Mathf.Abs(o.localScale.y-1)>.01f)return false;
        if(!o.TryGetComponent<MeshFilter>(out var mf) || !mf.sharedMesh || !mf.sharedMesh.isReadable)return false;
        var b=mf.sharedMesh.bounds;
        float cw=b.size.x/4*o.localScale.x,ch=b.size.z/4*o.localScale.z;
        if(Mathf.Abs(cw-s.half.x)>.02f || Mathf.Abs(ch-s.half.y)>.02f)return false;
        var min=o.localPosition+Vector3.Scale(b.min,o.localScale);
        float fi=(s.centre.x-s.half.x-min.x)/cw,fj=(s.centre.z-s.half.y-min.z)/ch;
        i0=Mathf.RoundToInt(fi);j0=Mathf.RoundToInt(fj);
        if(Mathf.Abs(fi-i0)*cw>.03f || Mathf.Abs(fj-j0)*ch>.03f)return false;
        // The opening must lie wholly within this slab's stones; part of a block would leave a stone half over the hole.
        return i0>=0 && i0<=2 && j0>=0 && j0<=2;
    }
    bool Dig(KistaWorld w,Transform[] rs,int i,Site s,System.Random rng)
    {
        var plan=w.plan;var r=plan.rooms[i];var tune=TrapTuning.Live;
        string id=r.id+".pit";
        if(Placed.Any(t=>t && t.id==id))return false;
        bool sturdy=rng.NextDouble()<tune.sturdyShare,quick=rng.NextDouble()<tune.quickShare;
        var pit=SpikePit.Make(rs[i],s.tile,s.hull,s.i0,s.j0,id,r.id,unchecked(plan.seed*31+i),tune.pitDepth,sturdy,quick,"",s.extra);
        pit.threshold=sturdy?tune.sturdyCover:tune.weakCover;pit.crack=quick?tune.quickCrack:tune.slowCrack;
        pit.fallDamage=tune.fallDamage;pit.spikeDamage=tune.spikeDamage;pit.snaps=tune.stakesSnap;
        // Section 41 alternative falls: some pits are a plank bridge, some hold a former expedition's remains, some open
        // into a hidden chamber (only where the ground beside the cavity is solid rock with nothing else in it).
        double style=rng.NextDouble();
        if(style<tune.bridgeShare)pit.Variant("bridge",rng,TrapVariantData.For("bridge").threshold);
        else if(style<tune.bridgeShare+tune.chamberShare && ChamberFits(pit,out string no))pit.Variant("chamber",rng);
        else if(style<tune.bridgeShare+tune.chamberShare+tune.remainsShare)pit.Variant("remains",rng);
        s.anchor.used=id;
        Placed.Add(pit);
        Physics.SyncTransforms();
        Note($"TRAP place seed {plan.seed} day {plan.day}: {id} in {r.theme} at {w.transform.InverseTransformPoint(pit.transform.position):F1}, hole {pit.half.x*2:F2} x {pit.half.y*2:F2} m, {(sturdy?"sturdy":"weak")} {(quick?"quick":"slow")} cover, clues {string.Join("+",pit.clues)}, style {(pit.style==""?"spikes":pit.style)}, state {pit.State}");
        return true;
    }

    // ---- Tripwires ----------------------------------------------------------------------------------------------------
    public sealed class Line{public Vector3 a,b,mid;public float ceiling;public TrapAnchor endA,endB;}
    List<Line> WireSites(KistaWorld w,Transform[] rs,int k,TrapAnchors anchors)
    {
        var plan=w.plan;var way=plan.ways[k];var tune=TrapTuning.Live;
        var found=new List<Line>();
        string label=$"wire in {way.id} {way.style}";
        if(way.azure || way.a==plan.boss || way.b==plan.boss){Reject(label,"protected passage");return found;}
        if(way.style=="Bridge"){Reject(label,"open bridge");return found;}
        // Walked distance along the passage, so the ends (the rooms' landing zones) stay clear. The steps are short
        // (a metre or two), so sites are sampled along the walked line every few metres rather than per step.
        int n=way.steps.Length;
        float total=0;var at=new float[n];
        for(int j=1;j<n;j++){total+=Vector3.Distance(way.steps[j-1],way.steps[j]);at[j]=total;}
        Vector3 Point(float d)
        {
            d=Mathf.Clamp(d,0,total);
            for(int j=1;j<n;j++)if(at[j]>=d)return Vector3.Lerp(way.steps[j-1],way.steps[j],Mathf.InverseLerp(at[j-1],at[j],d));
            return way.steps[n-1];
        }
        for(float d=tune.passageEndClear+1;d<=total-tune.passageEndClear-1;d+=3)
        {
            Vector3 back=Point(d-1.5f),here=Point(d),fore=Point(d+1.5f);
            var flat=Vector3.ProjectOnPlane(fore-back,Vector3.up);
            if(flat.magnitude<2.6f || Vector3.Angle(Vector3.ProjectOnPlane(here-back,Vector3.up),Vector3.ProjectOnPlane(fore-here,Vector3.up))>20){Reject(label,"on a turn");continue;}
            // Grades and stairs are fine as long as the floor is level across the passage where the cord crosses.
            if(Mathf.Abs(fore.y-back.y)>flat.magnitude*.6f){Reject(label,"too steep");continue;}
            var m=w.transform.TransformPoint(here);
            var ahead=w.transform.TransformDirection(flat.normalized);var right=Vector3.Cross(Vector3.up,ahead);
            if(!TrapAnchors.Support(m,out float fy,.8f,1f)){Reject(label,"no floor");continue;}
            if(!TrapAnchors.Support(new Vector3(m.x,fy,m.z)+right*1.2f,out float ry,.3f,.3f) || !TrapAnchors.Support(new Vector3(m.x,fy,m.z)-right*1.2f,out float ly,.3f,.3f) || Mathf.Abs(ry-fy)>.04f || Mathf.Abs(ly-fy)>.04f){Reject(label,"floor not level across");continue;}
            var h=new Vector3(m.x,fy+tune.wireHeight,m.z);
            if(!Wall(h,right,out var pb) || !Wall(h,-right,out var pa)){Reject(label,"no wall to peg");continue;}
            float span=Vector3.Distance(pa,pb);
            if(span<3.5f || span>7){Reject(label,$"span {span:F1} m");continue;}
            if(TrapAnchors.Protected(w,h,tune.passageEndClear,out var why)){Reject(label,why);continue;}
            // The passage roof is a render-only slab laid 6.1 m above the walked line (KistaArchitecture.Passage): its
            // underside is the rack's ceiling. A collider above (a room's roof) wins if lower.
            float ceiling=fy+5.75f;
            if(Physics.Raycast(h,Vector3.up,out var roof,9,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))ceiling=Mathf.Min(ceiling,roof.point.y);
            if(ceiling-fy<3){Reject(label,"roof too low");continue;}
            var line=new Line{a=pa,b=pb,mid=h,ceiling=ceiling};
            line.endA=anchors.Add(AnchorKind.WireEndpoint,way.id,pa,-right,new Vector3(.2f,.2f,.2f),true);
            line.endB=anchors.Add(AnchorKind.WireEndpoint,way.id,pb,right,new Vector3(.2f,.2f,.2f),true);
            line.endA.partner=anchors.anchors.IndexOf(line.endB);line.endB.partner=anchors.anchors.IndexOf(line.endA);
            line.endA.note=line.endB.note=$"span {span:F1} m";
            if(ceiling>0)anchors.Add(AnchorKind.Ceiling,way.id,new Vector3(h.x,ceiling,h.z),Vector3.down,new Vector3(1.2f,.3f,1.2f),true,"","roof above a wire site");
            found.Add(line);
        }
        return found;
    }
    static bool Wall(Vector3 from,Vector3 dir,out Vector3 point)
    {
        point=from;
        foreach(var h in Physics.RaycastAll(from,dir,4.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(x=>x.distance))
        {
            if(h.collider.GetComponentInParent<Health>() || h.collider.GetComponentInParent<LootItem>() || h.collider.isTrigger)continue;
            if(Mathf.Abs(h.normal.y)>.3f)return false;
            point=h.point-dir*.02f;return true;
        }
        return false;
    }
    bool Stretch(KistaWorld w,int k,Line line,System.Random rng)
    {
        var plan=w.plan;var way=plan.ways[k];var tune=TrapTuning.Live;
        string id=way.id+".wire";
        if(Placed.Any(t=>t && t.id==id))return false;
        var payload=line.ceiling>0 && line.ceiling-line.mid.y<9 && rng.NextDouble()>=tune.alarmShare?Tripwire.Payload.Deadfall:Tripwire.Payload.Alarm;
        bool tensionB=rng.Next(2)==0;
        var t=Tripwire.Make(w.transform,id,way.id,line.a,line.b,line.ceiling,payload,tensionB,unchecked(plan.seed*17+k));
        t.clearance=tune.wireClearance;t.damage=tune.deadfallDamage;t.creak=tune.deadfallCreak;t.alarmLoudness=tune.alarmLoudness;
        line.endA.used=line.endB.used=id;
        Placed.Add(t);
        Note($"TRAP place seed {plan.seed} day {plan.day}: {id} ({payload}) across {way.style} passage, span {t.Length:F1} m at {w.transform.InverseTransformPoint(t.Mid):F1}, cord {tune.wireHeight:F2} m, tension at {(tensionB?"B":"A")}, state {t.State}");
        return true;
    }

    // ---- Anchors for encounters (section 43) --------------------------------------------------------------------------
    void Survey(KistaWorld w,Transform[] rs,int i,TrapAnchors anchors)
    {
        var plan=w.plan;var r=plan.rooms[i];var room=rs[i];
        float x=r.width*.5f,z=r.length*.5f,h=r.height;
        bool off=Excluded(plan,i) && i!=plan.boss;
        foreach(var port in r.ports)
        {
            if(string.IsNullOrEmpty(port.link))continue;
            var door=w.transform.TransformPoint(port.floor);
            var inward=Vector3.ProjectOnPlane(room.position-door,Vector3.up).normalized;
            var side=Vector3.Cross(Vector3.up,inward);
            anchors.Add(AnchorKind.Barricade,r.id,door+Vector3.up*1.25f,inward,new Vector3(port.width,2.5f,.6f),TrapAnchors.Support(door,out _),"no floor in the opening");
            var bait=door+inward*2.2f;
            bool baitOk=TrapAnchors.Support(bait,out float by) && TrapAnchors.Headroom(new Vector3(bait.x,by,bait.z),.35f,1);
            anchors.Add(AnchorKind.Bait,r.id,new Vector3(bait.x,by,bait.z),Vector3.up,new Vector3(.6f,.3f,.6f),baitOk&&!off,off?"protected room":"no clear floor");
            foreach(int s in new[]{-1,1})
            {
                var land=door+inward*1.3f+side*s*1.5f;
                bool ok=TrapAnchors.Support(land,out float ly) && TrapAnchors.Headroom(new Vector3(land.x,ly,land.z),.45f,1.9f);
                var a=anchors.Add(AnchorKind.Landing,r.id,new Vector3(land.x,ly,land.z),Vector3.up,new Vector3(.9f,.1f,.9f),ok&&!off,off?"protected room":"no clear landing");a.clearance=1.9f;
                var climb=door+side*s*(port.width*.5f+.9f)+inward*.45f;
                bool wall=Physics.Raycast(climb+Vector3.up*1.5f,-inward,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                anchors.Add(AnchorKind.Climb,r.id,climb+Vector3.up*2.75f,inward,new Vector3(.6f,5.5f,.3f),wall&&!off&&h>=6.5f,off?"protected room":!wall?"no wall to climb":"room too low");
            }
            var hide=door+inward*.75f+Vector3.up*5.75f;
            bool room_=h-5.75f>=1.1f;
            bool hidden=room_ && TrapAnchors.Clear(hide,new Vector3(.4f,.5f,.4f),Quaternion.identity,out _);
            bool sees=hidden && TrapAnchors.Sight(hide,new Vector3(bait.x,by+.3f,bait.z));
            var ha=anchors.Add(AnchorKind.OverheadHide,r.id,hide,inward,new Vector3(.8f,1,.8f),sees&&!off,off?"protected room":!room_?"no headroom above the arch":!hidden?"blocked":"cannot see the bait spot");
            ha.clearance=1.1f;
        }
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
        {
            var eye=room.TransformPoint(new Vector3(sx*(x-2),1.6f,sz*(z-2)));
            bool sees=r.ports.Any(p=>!string.IsNullOrEmpty(p.link) && TrapAnchors.Sight(eye,w.transform.TransformPoint(p.floor)+Vector3.up*1.4f));
            bool stand=TrapAnchors.Support(eye+Vector3.down*1.6f,out float oy,.4f,.4f);
            anchors.Add(AnchorKind.Observation,r.id,eye,(room.position-eye).normalized,new Vector3(.5f,.5f,.5f),sees&&stand&&!off,off?"protected room":!stand?"no floor":"sees no doorway");
        }
        anchors.Add(AnchorKind.Ceiling,r.id,room.TransformPoint(new Vector3(0,h-.3f,0)),Vector3.down,new Vector3(1.5f,.3f,1.5f),h>=4 && !off,off?"protected room":"room too low");
        foreach(int s in new[]{-1,1})
        {
            var face=room.TransformPoint(new Vector3(s*(x-.5f),1.5f,z*.5f));
            bool wall=Physics.Raycast(face,room.right*s,1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            anchors.Add(AnchorKind.Wall,r.id,face,-room.right*s,new Vector3(.4f,1,.1f),wall&&!off,off?"protected room":"no wall face");
        }
        foreach(var b in room.GetComponentsInChildren<BoxCollider>())
            if(b.name=="Hull" && b.size.x<2.2f && b.size.z<2.2f && b.size.y>=1.5f)
                anchors.Add(AnchorKind.Cover,r.id,b.transform.TransformPoint(b.center),Vector3.up,b.size,!off,"protected room");
    }

    // ---- Section 48 hooks ---------------------------------------------------------------------------------------------
    // A group lays a cord on a validated wire site of a passage (cost TrapTuning.wireCost). False with a reason otherwise.
    public bool PlaceWire(string wayId,string owner,out Tripwire wire,out string why)
    {
        wire=null;why="";
        if(!world){why="no dungeon";return false;}
        int k=world.plan.ways.FindIndex(x=>x.id==wayId);
        if(k<0){why="no such passage";return false;}
        if(Placed.Any(t=>t && t.id==wayId+".wire" && t.State!=TrapState.Destroyed)){why="a wire is already there";return false;}
        var lines=WireSites(world,world.Rooms,k,TrapAnchors.For(world));
        Rejected.Clear();
        var free=lines.FirstOrDefault(l=>l.endA.reserved=="" || l.endA.reserved==owner);
        if(free==null){why="no valid wire site";return false;}
        var rng=new System.Random(unchecked(world.plan.seed*6007+k*15485863+world.plan.day));
        if(!Stretch(world,k,free,rng)){why="could not string it";return false;}
        wire=(Tripwire)Placed[^1];wire.owner=owner??"";
        return true;
    }
    // A pit needs an existing cavity (section 48): only an open pit can be covered again (cost TrapTuning.pitCost).
    public bool CoverPit(SpikePit pit,string owner,out string why)
    {
        why="";
        if(!pit){why="no cavity";return false;}
        if(!pit.Repair(owner,out why))return false;
        pit.owner=owner??"";
        return true;
    }
}
