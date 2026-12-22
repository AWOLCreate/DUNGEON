using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Section 40: a concealed spike pit cut into a room's own flagstone floor.
// The hole is a block of two by two of the tile's own stones: the cover is those very stones (same mesh, material,
// size and light), so nothing about its outline differs from the floor around it except the clues it is given.
//   Trigger    weight on the cover: bodies standing on it together, or a heavy enough thing set down or thrown on it.
//              A strike shows it up: a light blow knocks hollow and starts a crack, a heavy one (or a second) brings it down.
//   Mechanism  a quick cover gives way at once, a slow one creaks for most of a second first (time for a quick player).
//   Payload    a real hole: the floor's collider is cut round it, the cavity has walls and a floor, stakes stand at the
//              bottom, and the navigation mesh is carved over the opening once it is open (and baked so the next night).
//              Fall and stakes strike each body once per fall.
//   Escape     a stretch of broken wall on the side nearest the room's middle, stones standing out of it: whoever fell in
//              scrambles up it (Jump, from anywhere in the pit), a creature that survives does the same. No ladder, and no
//              way down it from the rim.
//   Evidence   a hollow knock underfoot and under a blade (the cover is tagged Wood for footsteps and strikes), and two of:
//              a hairline seam on part of the edge, clean stones in dusty surroundings, a slightly darker tone, one stone
//              sunk a few millimetres, an old stain at the edge, a bone left by someone who found it first, dust breathing
//              out of the joints when someone comes close.
//   Disarm     the cover can be brought down from the rim (a heavy blow, a weighted thing dropped on it, a lured creature);
//              someone in the open pit can break off the stakes. Walk round it, or jump it.
//   Reset      a group that owns the cavity can lay a new cover over it (section 48). The player cannot.
public sealed class SpikePit : TrapMechanism
{
    // Section 41 variants of the same hole: "bridge" (a plank span on failing supports, no stakes), "remains" (a former
    // expedition at the bottom, its gear by the rim), "chamber" (a hidden alcove off the cavity with what was left there).
    // "drop" (section 41 alternative falls, a lower route): a false floor with no cavity of its own; it opens into the
    // passage below (the tunnel under the stair Gallery that leads to the lower level). No stakes and no ladder: a body
    // that falls lands on that passage's floor and walks on from there.
    public string style="";
    public bool FalseFloor=>style=="drop";
    public override string Kind=>style=="bridge"?"collapsing bridge":FalseFloor?"false floor":"spike pit";
    public Vector2 half;
    public float depth=2.2f;
    // Kilograms the cover holds. A weak cover goes under a Scavenger; a sturdy one only under a player or something heavier.
    public float threshold=30;
    public float crack=.2f;
    public int fallDamage=10,spikeDamage=18;
    // A body this heavy snaps the stakes when it lands on them.
    public float snaps=150;
    public string[] clues=new string[0];
    public float FloorY=>transform.position.y;
    public float BottomY=>transform.position.y-depth;
    public float Load {get;private set;}
    public int Falls {get;private set;}
    public int Strikes {get;private set;}
    public int Climbed {get;private set;}
    public Transform cover,stakes;
    public BoxCollider coverHull;
    public NavMeshObstacle carve;
    public LadderClimb ladder;
    public readonly List<Transform> stones=new();
    readonly List<(Vector3 pos,Quaternion rot)> laid=new();
    readonly List<Mesh> made=new();
    sealed class Fall{public bool damaged;public float speed,landed=-1,climb=-1;public Vector3 from;}
    readonly Dictionary<Component,Fall> falls=new();
    readonly Collider[] near=new Collider[48];
    readonly HashSet<Component> seen=new();
    readonly List<Component> gone=new();
    float crackAt=-1,breathe;
    bool swing;
    readonly List<(Transform stake,Quaternion rest)> upright=new();
    void Snap(float angle){foreach(var s in upright)if(s.stake)s.stake.localRotation=s.rest*Quaternion.Euler(angle,0,0);}
    void Stand(){foreach(var s in upright)if(s.stake)s.stake.localRotation=s.rest;}
    ParticleSystem dust;

    // ---- Building -----------------------------------------------------------------------------------------------------
    // Cuts the block of stones (i0..i0+1, j0..j0+1) out of a floor tile of the room and builds the pit under it.
    // The caller has validated the site (TrapAnchors.Floor). hull: the floor collider under that tile.
    public static SpikePit Make(Transform room,Transform tile,BoxCollider hull,int i0,int j0,string id,string tile_,int seed,float depth,bool sturdy,bool quick,string owner="",IList<(Transform tile,int i0,int j0)> alsoCut=null,bool drop=false)
    {
        var filter=tile.GetComponent<MeshFilter>();var source=filter.sharedMesh;
        var b=source.bounds;
        float cw=b.size.x/4,ch=b.size.z/4;
        var meshCentre=new Vector3(b.min.x+(i0+1)*cw,b.max.y,b.min.z+(j0+1)*ch);
        var root=new GameObject(id).transform;
        root.SetParent(room,false);
        root.localPosition=tile.localPosition+Vector3.Scale(new Vector3(meshCentre.x,0,meshCentre.z),tile.localScale);
        root.localRotation=tile.localRotation;
        var pit=root.gameObject.AddComponent<SpikePit>();
        pit.id=id;pit.tile=tile_;pit.seed=seed;pit.owner=owner??"";pit.depth=depth;if(drop){pit.style="drop";pit.spikeDamage=0;}
        pit.half=new Vector2(cw*tile.localScale.x,ch*tile.localScale.z);
        pit.threshold=sturdy?70:30;pit.crack=quick?.12f:.85f;
        var rng=new System.Random(seed);
        // 1. The tile keeps every stone but the four; the four become the cover.
        var verts=source.vertices;
        var kept=new List<int>[source.subMeshCount];
        var lifted=new List<int>[4,source.subMeshCount];
        for(int s=0;s<source.subMeshCount;s++)
        {
            kept[s]=new List<int>();for(int k=0;k<4;k++)lifted[k,s]=new List<int>();
            var tris=source.GetTriangles(s);
            for(int t=0;t<tris.Length;t+=3)
            {
                Vector3 p0=verts[tris[t]],p1=verts[tris[t+1]],p2=verts[tris[t+2]];
                var n=Vector3.Cross(p1-p0,p2-p0);n=n.sqrMagnitude>1e-12f?n.normalized:Vector3.up;
                // Nudge into the stone a face belongs to, so a side face on a joint is counted with its own stone.
                var c=(p0+p1+p2)/3-n*Mathf.Min(cw,ch)*.1f;
                int ix=Mathf.Clamp(Mathf.FloorToInt((c.x-b.min.x)/cw),0,3),iz=Mathf.Clamp(Mathf.FloorToInt((c.z-b.min.z)/ch),0,3);
                bool hole=ix>=i0 && ix<=i0+1 && iz>=j0 && iz<=j0+1;
                var list=hole?lifted[(ix-i0)+(iz-j0)*2,s]:kept[s];
                list.Add(tris[t]);list.Add(tris[t+1]);list.Add(tris[t+2]);
            }
        }
        var cut=Object.Instantiate(source);cut.name=source.name+" (pit cut)";
        for(int s=0;s<source.subMeshCount;s++)cut.SetTriangles(kept[s],s,false);
        cut.RecalculateBounds();
        filter.sharedMesh=cut;pit.made.Add(cut);
        // Where the room lays a second slab over the same ground, its stones over the opening go too (the director
        // checked that its joints meet the opening's edges).
        if(alsoCut!=null)foreach(var (other,oi,oj) in alsoCut)pit.made.Add(CutOnly(other,oi,oj));
        var paint=tile.GetComponent<MeshRenderer>().sharedMaterials;
        pit.cover=new GameObject("Cover").transform;pit.cover.SetParent(root,false);
        for(int k=0;k<4;k++)
        {
            var centre=new Vector3(b.min.x+(i0+(k%2)+.5f)*cw,0,b.min.z+(j0+(k/2)+.5f)*ch);
            var mesh=new Mesh{name="Cover stone"};
            var moved=new Vector3[verts.Length];for(int v=0;v<verts.Length;v++)moved[v]=verts[v]-centre;
            mesh.vertices=moved;mesh.normals=source.normals;if(source.uv!=null && source.uv.Length==verts.Length)mesh.uv=source.uv;
            if(source.tangents!=null && source.tangents.Length==verts.Length)mesh.tangents=source.tangents;
            mesh.subMeshCount=source.subMeshCount;
            for(int s=0;s<source.subMeshCount;s++)mesh.SetTriangles(lifted[k,s],s,false);
            mesh.RecalculateBounds();pit.made.Add(mesh);
            var stone=new GameObject("Cover stone "+k).transform;
            stone.SetParent(pit.cover,false);
            stone.position=tile.TransformPoint(centre);stone.rotation=tile.rotation;
            stone.localScale=tile.localScale;
            stone.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            stone.gameObject.AddComponent<MeshRenderer>().sharedMaterials=paint;
            pit.stones.Add(stone);pit.laid.Add((stone.localPosition,stone.localRotation));
        }
        // 2. The floor collider is cut round the hole; the cover carries its own, the same thickness, sounding hollow.
        SplitAll(room,hull,root.localPosition,pit.half);
        pit.coverHull=pit.cover.gameObject.AddComponent<BoxCollider>();
        pit.coverHull.size=new Vector3(pit.half.x*2,.3f,pit.half.y*2);pit.coverHull.center=new Vector3(0,-.15f,0);
        pit.cover.gameObject.AddComponent<SurfaceSound>().material=SurfaceSound.Surface.Wood;
        // 3. The cavity: walls under the rim, a floor, stakes and the bones of the last thing that fell in.
        float hx=pit.half.x,hz=pit.half.y,wall=.3f,top=-.2f,h=depth-.2f;
        if(drop)
        {
            // A false floor: under the stones is the passage below. Only the stone's own depth lines the opening.
            pit.stakes=new GameObject("Stakes").transform;pit.stakes.SetParent(root,false);pit.stakes.localPosition=new Vector3(0,-depth,0);
            var lip=new GameObject("Carve");lip.transform.SetParent(root,false);
            pit.carve=lip.AddComponent<NavMeshObstacle>();pit.carve.shape=NavMeshObstacleShape.Box;
            pit.carve.size=new Vector3(2*hx+.3f,1.2f,2*hz+.3f);pit.carve.center=new Vector3(0,.3f,0);
            pit.carve.carving=true;pit.carve.carveOnlyStationary=false;pit.carve.enabled=false;
            pit.Clues(rng);
            pit.Recall();
            return pit;
        }
        foreach(int s in new[]{-1,1})
        {
            Part(root,PrimitiveType.Cube,new Vector3(s*(hx+wall*.5f),top-h*.5f,0),new Vector3(wall,h,2*hz+2*wall),"Masonry",true).name="Pit wall";
            Part(root,PrimitiveType.Cube,new Vector3(0,top-h*.5f,s*(hz+wall*.5f)),new Vector3(2*hx,h,wall),"Masonry",true).name="Pit wall";
        }
        Part(root,PrimitiveType.Cube,new Vector3(0,-depth-.15f,0),new Vector3(2*hx+2*wall,.3f,2*hz+2*wall),"Slate",true).name="Pit floor";
        pit.stakes=new GameObject("Stakes").transform;pit.stakes.SetParent(root,false);pit.stakes.localPosition=new Vector3(0,-depth,0);
        int nx=Mathf.Max(2,Mathf.RoundToInt(hx*2/.42f)),nz=Mathf.Max(2,Mathf.RoundToInt(hz*2/.42f));
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
        {
            float x=-hx+(i+.5f)*2*hx/nx+((float)rng.NextDouble()-.5f)*.12f,z=-hz+(j+.5f)*2*hz/nz+((float)rng.NextDouble()-.5f)*.12f;
            float tall=.45f+(float)rng.NextDouble()*.25f;
            var stake=Part(pit.stakes,PrimitiveType.Cylinder,new Vector3(x,tall*.5f,z),new Vector3(.055f,tall*.5f,.055f),"Graphite",false,
                new Vector3(((float)rng.NextDouble()-.5f)*18,0,((float)rng.NextDouble()-.5f)*18)).transform;
            pit.upright.Add((stake,stake.localRotation));
        }
        for(int k=0;k<3;k++)Part(pit.stakes,PrimitiveType.Capsule,new Vector3(((float)rng.NextDouble()-.5f)*hx,.05f,((float)rng.NextDouble()-.5f)*hz),new Vector3(.06f,.18f,.06f),"Chalk",false,new Vector3(90,(float)rng.NextDouble()*180,0));
        var hand=pit.stakes.gameObject.AddComponent<BoxCollider>();hand.isTrigger=true;hand.size=new Vector3(2*hx-.2f,.6f,2*hz-.2f);hand.center=new Vector3(0,.3f,0);
        pit.stakes.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        var breaker=pit.stakes.gameObject.AddComponent<SpikePitStakes>();breaker.pit=pit;breaker.id=id+".stakes";breaker.title="stakes";breaker.range=2.2f;breaker.holdSeconds=2.5f;
        // 4. The way out: the wall toward the room's middle is broken, and stones stand out of it all the way up.
        var toMiddle=-root.localPosition;toMiddle.y=0;
        Vector3 n2=Mathf.Abs(toMiddle.x)/Mathf.Max(.01f,hx)>Mathf.Abs(toMiddle.z)/Mathf.Max(.01f,hz)?new Vector3(Mathf.Sign(toMiddle.x),0,0):new Vector3(0,0,Mathf.Sign(toMiddle.z));
        float reach=Mathf.Abs(n2.x)>0?hx:hz;
        var foot=new GameObject("Broken wall").transform;foot.SetParent(root,false);
        foot.localPosition=n2*(reach-.06f)+Vector3.down*depth;foot.localRotation=Quaternion.LookRotation(-n2,Vector3.up);
        foot.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        // Dice of its own, so that the rest of the pit is laid as it always was for this seed.
        var rough=new System.Random(unchecked(seed*13+5));float Any(float a,float b)=>Mathf.Lerp(a,b,(float)rough.NextDouble());
        int side=rough.Next(2)*2-1;
        for(float y=.32f;y<depth-.35f;y+=Any(.26f,.36f),side=-side)
            Part(foot,PrimitiveType.Cube,new Vector3(side*Any(.13f,.3f),y,Any(.02f,.05f)),new Vector3(Any(.24f,.4f),Any(.09f,.15f),Any(.16f,.24f)),"Masonry",false,new Vector3(Any(-9,9),Any(-14,14),Any(-10,10))).name="Broken stone";
        for(int k=0;k<4;k++)
            Part(foot,PrimitiveType.Cube,new Vector3(Any(-.6f,.6f),Any(.05f,.1f),Any(.1f,.32f)),new Vector3(Any(.14f,.3f),Any(.1f,.18f),Any(.12f,.22f)),"Masonry",false,new Vector3(Any(-20,20),Any(0,90),Any(-20,20))).name="Fallen stone";
        pit.ladder=foot.gameObject.AddComponent<LadderClimb>();pit.ladder.pit=pit;
        pit.ladder.height=depth;pit.ladder.topLocal=new Vector3(0,depth+.02f,-.62f);pit.ladder.stand=.48f;
        // 5. Navigation: carved over the opening once it is open. Never below the rim, so the cavity floor keeps its mesh.
        var cut2=new GameObject("Carve");cut2.transform.SetParent(root,false);
        pit.carve=cut2.AddComponent<NavMeshObstacle>();pit.carve.shape=NavMeshObstacleShape.Box;
        pit.carve.size=new Vector3(2*hx+.3f,1.2f,2*hz+.3f);pit.carve.center=new Vector3(0,.3f,0);
        pit.carve.carving=true;pit.carve.carveOnlyStationary=false;pit.carve.enabled=false;
        pit.Clues(rng);
        pit.Recall();
        return pit;
    }
    // Replaces one floor collider with up to four round a hole (room-local centre and half size of the hole).
    static Mesh CutOnly(Transform tile,int i0,int j0)
    {
        var filter=tile.GetComponent<MeshFilter>();var source=filter.sharedMesh;
        var b=source.bounds;float cw=b.size.x/4,ch=b.size.z/4;
        var verts=source.vertices;
        var cut=Object.Instantiate(source);cut.name=source.name+" (pit cut)";
        for(int s=0;s<source.subMeshCount;s++)
        {
            var kept=new List<int>();var tris=source.GetTriangles(s);
            for(int t=0;t<tris.Length;t+=3)
            {
                Vector3 p0=verts[tris[t]],p1=verts[tris[t+1]],p2=verts[tris[t+2]];
                var n=Vector3.Cross(p1-p0,p2-p0);n=n.sqrMagnitude>1e-12f?n.normalized:Vector3.up;
                var c=(p0+p1+p2)/3-n*Mathf.Min(cw,ch)*.1f;
                int ix=Mathf.Clamp(Mathf.FloorToInt((c.x-b.min.x)/cw),0,3),iz=Mathf.Clamp(Mathf.FloorToInt((c.z-b.min.z)/ch),0,3);
                if(ix>=i0 && ix<=i0+1 && iz>=j0 && iz<=j0+1)continue;
                kept.Add(tris[t]);kept.Add(tris[t+1]);kept.Add(tris[t+2]);
            }
            cut.SetTriangles(kept,s,false);
        }
        cut.RecalculateBounds();filter.sharedMesh=cut;
        return cut;
    }
    // Cuts the hole out of every floor collider of the room that reaches over it (a room's floor can be laid as several
    // overlapping slabs): each becomes up to four boxes round the opening.
    static void SplitAll(Transform room,BoxCollider hull,Vector3 centre,Vector2 half)
    {
        float top=hull.transform.localPosition.y+hull.center.y+hull.size.y*.5f;
        foreach(var b in room.GetComponentsInChildren<BoxCollider>())
        {
            if(b.name!="Hull" || !b.enabled || b.transform.parent!=room || Quaternion.Angle(b.transform.localRotation,Quaternion.identity)>.5f || (b.transform.localScale-Vector3.one).sqrMagnitude>1e-4f)continue;
            var c=b.transform.localPosition+b.center;
            if(Mathf.Abs(c.y+b.size.y*.5f-top)>.03f)continue;
            if(Mathf.Abs(c.x-centre.x)>=b.size.x*.5f+half.x || Mathf.Abs(c.z-centre.z)>=b.size.z*.5f+half.y)continue;
            Split(room,b,centre,half);
        }
    }
    static void Split(Transform room,BoxCollider hull,Vector3 centre,Vector2 half)
    {
        var t=hull.transform;
        var hc=t.localPosition+hull.center;var hs=hull.size;
        float x0=hc.x-hs.x*.5f,x1=hc.x+hs.x*.5f,z0=hc.z-hs.z*.5f,z1=hc.z+hs.z*.5f;
        float a0=Mathf.Max(x0,centre.x-half.x),a1=Mathf.Min(x1,centre.x+half.x),b0=Mathf.Max(z0,centre.z-half.y),b1=Mathf.Min(z1,centre.z+half.y);
        var pieces=new List<(float x0,float x1,float z0,float z1)>
        {
            (x0,a0,z0,z1),(a1,x1,z0,z1),(a0,a1,z0,b0),(a0,a1,b1,z1)
        };
        bool first=true;
        foreach(var p in pieces)
        {
            if(p.x1-p.x0<.02f || p.z1-p.z0<.02f)continue;
            BoxCollider box;
            if(first){box=hull;first=false;}
            else{var o=new GameObject("Hull").transform;o.SetParent(room,false);o.localPosition=t.localPosition;o.localRotation=t.localRotation;box=o.gameObject.AddComponent<BoxCollider>();}
            box.center=new Vector3((p.x0+p.x1)*.5f,hc.y,(p.z0+p.z1)*.5f)-box.transform.localPosition;
            box.size=new Vector3(p.x1-p.x0,hs.y,p.z1-p.z0);
        }
        if(first)hull.enabled=false;
    }
    // Two of the visual clues, never the same pair on every pit, plus the hollow sound every cover has.
    // ---- Section 41 variants ------------------------------------------------------------------------------------------
    float creakAt;
    public LootItem Left {get;private set;}
    bool leftOnce;
    public Transform alcove;
    // Turns a freshly made pit into one of the variants. The director has validated the extra space a chamber needs.
    public void Variant(string kind,System.Random rng,float bridgeThreshold=110)
    {
        style=kind??"";
        float hx=half.x,hz=half.y;
        if(style=="bridge")
        {
            // Planks instead of stones, laid across on a bowed and split beam; the gaps show the dark below. No stakes.
            foreach(var s in stones)if(s)Destroy(s.gameObject);
            stones.Clear();laid.Clear();
            int n=6;
            for(int k=0;k<n;k++)
            {
                var plank=Part(cover,PrimitiveType.Cube,new Vector3(-hx+(k+.5f)*2*hx/n,-.04f-(k==2||k==3?.03f:0),0),new Vector3(2*hx/n-.05f,.08f,2*hz),"Bark").transform;
                plank.name="Plank";stones.Add(plank);laid.Add((plank.localPosition,plank.localRotation));
            }
            Part(transform,PrimitiveType.Cube,new Vector3(0,-.2f,0),new Vector3(2*hx,.16f,.18f),"Bark",false,new Vector3(0,0,2.5f)).name="Clue bowed beam";
            Part(transform,PrimitiveType.Cube,new Vector3(.1f,-.2f,.092f),new Vector3(hx*.9f,.03f,.01f),"Night").name="Clue split";
            spikeDamage=0;if(stakes)foreach(Transform c in stakes)c.gameObject.SetActive(false);
            threshold=bridgeThreshold;
            clues=new[]{"hollow","planks","bowed beam","creak"};
        }
        if(style=="remains" || style=="chamber")
        {
            // Someone came this way before: their bones at the bottom, a piece of their gear dropped by the rim.
            var at=style=="chamber"?Alcove(rng):new Vector3(((float)rng.NextDouble()-.5f)*hx,-depth,((float)rng.NextDouble()-.5f)*hz);
            Part(transform,PrimitiveType.Sphere,at+new Vector3(.1f,.1f,0),Vector3.one*.2f,"Chalk").name="Remains skull";
            for(int k=0;k<4;k++)Part(transform,PrimitiveType.Capsule,at+new Vector3(-.15f+k*.1f,.05f,-.2f),new Vector3(.05f,.2f,.05f),"Chalk",false,new Vector3(90,20*k,0)).name="Remains rib";
            Part(transform,PrimitiveType.Sphere,at+new Vector3(-.3f,.08f,.15f),new Vector3(.3f,.18f,.3f),"Graphite").name="Remains helm";
            float side=rng.Next(2)*2-1;
            Part(transform,PrimitiveType.Cube,new Vector3(side*(hx+.5f),.03f,((float)rng.NextDouble()-.5f)*hz),new Vector3(.08f,.05f,.8f),"Graphite",false,new Vector3(0,(float)rng.NextDouble()*60,8)).name="Clue dropped blade";
            clues=new List<string>(clues){"discarded gear"}.ToArray();
            if(!TrapLedger.Removed(id,"remains"))
            {
                var spoils=DestinationDefinition.Active?.biome?.spoils;
                var def=spoils!=null && spoils.Length>0?spoils[rng.Next(spoils.Length)]:null;
                if(def && def.worldPrefab)
                {
                    var o=Instantiate(def.worldPrefab,transform.TransformPoint(at+new Vector3(.25f,.25f,.2f)),transform.rotation);
                    if(o.TryGetComponent<LootItem>(out var item)){item.SetData(def.Create());Left=item;leftOnce=true;}
                    if(o.TryGetComponent<Rigidbody>(out var body))body.isKinematic=true;
                }
            }
        }
        if(State!=TrapState.Armed && State!=TrapState.Reset)Restored(State);
    }
    // A hidden chamber: the pit wall opposite the ladder opens into an alcove 1.4 m high and 1.2 m deep.
    Vector3 Alcove(System.Random rng)
    {
        float hx=half.x,hz=half.y,wall=.3f;
        var n=ladder?-transform.InverseTransformDirection(-ladder.transform.forward):Vector3.forward;
        n=Mathf.Abs(n.x)>Mathf.Abs(n.z)?new Vector3(Mathf.Sign(n.x),0,0):new Vector3(0,0,Mathf.Sign(n.z));
        bool alongX=Mathf.Abs(n.x)>0;float reach=alongX?hx:hz,width=Mathf.Min(1.6f,(alongX?hz:hx)*2-.2f);
        // The plain wall on that side gives way to an opening with walls round the alcove.
        foreach(Transform c in transform)
            if(c.name=="Pit wall" && Vector3.Dot(c.localPosition,n)>reach*.9f){Destroy(c.gameObject);break;}
        alcove=new GameObject("Hidden chamber").transform;alcove.SetParent(transform,false);
        alcove.localPosition=n*(reach+.6f)+Vector3.down*depth;alcove.localRotation=Quaternion.LookRotation(n,Vector3.up);
        float h=1.4f,deep=1.2f,full=depth-.2f;
        // Upper wall over the opening, and the rest of the wall to either side of it.
        var across=alongX?Vector3.forward:Vector3.right;float span=(alongX?hz:hx)*2+2*wall;
        Part(transform,PrimitiveType.Cube,n*(reach+wall*.5f)+Vector3.down*(depth-h-(full-h)*.5f),Abs(across*span+n*wall+Vector3.up*(full-h)),"Masonry",true).name="Pit wall upper";
        float rest=(span-width)*.5f;
        foreach(int s in new[]{-1,1})Part(transform,PrimitiveType.Cube,n*(reach+wall*.5f)+across*s*(width*.5f+rest*.5f)+Vector3.down*(depth-h*.5f),Abs(across*rest+n*wall+Vector3.up*h),"Masonry",true).name="Pit wall side";
        Part(alcove,PrimitiveType.Cube,new Vector3(0,h+.15f,deep*.5f-.3f),new Vector3(width+.6f,.3f,deep+.6f),"Masonry",true).name="Chamber roof";
        Part(alcove,PrimitiveType.Cube,new Vector3(0,-.15f,deep*.5f-.3f),new Vector3(width+.6f,.3f,deep+.6f),"Slate",true).name="Chamber floor";
        Part(alcove,PrimitiveType.Cube,new Vector3(0,h*.5f,deep-.3f+.15f),new Vector3(width+.6f,h,.3f),"Masonry",true).name="Chamber back";
        foreach(int s in new[]{-1,1})Part(alcove,PrimitiveType.Cube,new Vector3(s*(width*.5f+.15f),h*.5f,deep*.5f-.3f),new Vector3(.3f,h,deep+.6f),"Masonry",true).name="Chamber side";
        return transform.InverseTransformPoint(alcove.TransformPoint(0,0,deep*.5f-.2f));
    }
    static Vector3 Abs(Vector3 v)=>new(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));
    void Clues(System.Random rng)
    {
        var all=new List<string>{"seam","dust","tone","sunk","stain","bone","breath"};
        var pick=new List<string>{"hollow"};
        for(int k=0;k<2;k++){int i=rng.Next(all.Count);pick.Add(all[i]);all.RemoveAt(i);}
        clues=pick.ToArray();
        float hx=half.x,hz=half.y;
        foreach(var c in clues)switch(c)
        {
            case "seam":
            {
                // A hairline on one or two edges, not an outline.
                int sides=1+rng.Next(2),from=rng.Next(4);
                for(int k=0;k<sides;k++)
                {
                    int e=(from+k)%4;bool x=e%2==0;float s=e<2?1:-1;
                    float len=(x?2*hz:2*hx)*(.45f+(float)rng.NextDouble()*.4f);
                    Part(cover,PrimitiveType.Cube,x?new Vector3(s*(hx-.004f),.002f,((float)rng.NextDouble()-.5f)*hz*.4f):new Vector3(((float)rng.NextDouble()-.5f)*hx*.4f,.002f,s*(hz-.004f)),
                        x?new Vector3(.012f,.003f,len):new Vector3(len,.003f,.012f),"Night").name="Seam";
                }
                break;
            }
            case "dust":
                // The stones round it are dusty; the cover, recently laid, is clean.
                for(int k=0;k<7;k++)
                {
                    float ang=(float)rng.NextDouble()*Mathf.PI*2;float r=1.1f+(float)rng.NextDouble()*.6f;
                    var at=new Vector3(Mathf.Cos(ang)*(hx*r+.3f),.003f,Mathf.Sin(ang)*(hz*r+.3f));
                    Part(transform,PrimitiveType.Cylinder,at,new Vector3(.5f+(float)rng.NextDouble()*.5f,.002f,.4f+(float)rng.NextDouble()*.4f),"Chalk",false,new Vector3(0,(float)rng.NextDouble()*180,0)).name="Dust";
                }
                break;
            case "tone":
            {
                var block=new MaterialPropertyBlock();
                foreach(var s in stones){var r=s.GetComponent<Renderer>();r.GetPropertyBlock(block);block.SetColor("_BaseColor",new Color(.86f,.85f,.84f));r.SetPropertyBlock(block);}
                break;
            }
            case "sunk":
            {
                var s=stones[rng.Next(stones.Count)];
                s.localPosition+=Vector3.down*.012f;s.localRotation*=Quaternion.Euler(.7f,0,-.5f);
                int k=stones.IndexOf(s);laid[k]=(s.localPosition,s.localRotation);
                break;
            }
            case "stain":
                Part(transform,PrimitiveType.Cylinder,new Vector3((rng.Next(2)*2-1)*(hx+.15f),.003f,((float)rng.NextDouble()-.5f)*hz),new Vector3(.55f,.002f,.35f),"RedClay",false,new Vector3(0,(float)rng.NextDouble()*180,0)).name="Stain";
                break;
            case "bone":
                Part(transform,PrimitiveType.Capsule,new Vector3(((float)rng.NextDouble()-.5f)*hx*1.6f,.04f,(rng.Next(2)*2-1)*(hz+.35f)),new Vector3(.07f,.2f,.07f),"Chalk",false,new Vector3(90,(float)rng.NextDouble()*180,0)).name="Bone";
                break;
            case "breath":
            {
                // Air moves in the joints: a little dust lifts out of them when a body comes close.
                var o=new GameObject("Breath");o.transform.SetParent(transform,false);o.transform.localPosition=new Vector3(0,.02f,0);
                dust=o.AddComponent<ParticleSystem>();dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=dust.main;main.startLifetime=1.6f;main.startSpeed=.15f;main.startSize=.12f;main.maxParticles=30;main.loop=false;main.playOnAwake=false;
                main.startColor=new Color(.62f,.6f,.55f,.35f);main.gravityModifier=-.02f;
                var em=dust.emission;em.rateOverTime=0;
                var sh=dust.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(2*hx,.01f,2*hz);
                if(!FxFire.Cloud(dust)){var m=Resources.Load<Material>("ExpeditionUnlit");if(m)o.GetComponent<ParticleSystemRenderer>().sharedMaterial=m;}
                break;
            }
        }
    }
    // ---- Running ------------------------------------------------------------------------------------------------------
    // Whether a point (someone's feet) is down in the cavity, or in a chamber off it: under the rim and not in a passage below.
    public bool Holds(Vector3 feet)
    {
        if(FalseFloor || feet.y>FloorY-.6f || feet.y<BottomY-1)return false;
        return InHole(feet,-.05f) || alcove && (feet-alcove.position).sqrMagnitude<2.2f*2.2f;
    }
    bool Occupied()
    {
        foreach(var h in RoyalHazard.Party())if(h && !h.IsDead && Holds(h.transform.position))return true;
        return false;
    }
    bool InHole(Vector3 world,float inset=0)
    {
        var p=transform.InverseTransformPoint(world);
        return Mathf.Abs(p.x)<half.x-inset && Mathf.Abs(p.z)<half.y-inset;
    }
    void Update()
    {
        if(!Host)return;
        // Section 43: the remains' gear is gone for good once someone takes it (re-entry never puts it back).
        if(Left && Left.Claimed || leftOnce && !Left){TrapLedger.Remove(id,"remains");Left=null;leftOnce=false;}
        if(Live)Watch();
        if(crackAt>=0 && Time.time>=crackAt){crackAt=-1;Collapse(true);}
        if(State!=TrapState.Armed && State!=TrapState.Reset || crackAt>=0)Bodies();
    }
    void Watch()
    {
        // Weight: every living body whose feet are on the cover, and loose things lying on it.
        Load=0;string heaviest="";float most=0;
        int n=Physics.OverlapBoxNonAlloc(transform.TransformPoint(0,1.1f,0),new Vector3(half.x-.05f,1.1f,half.y-.05f),near,transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        seen.Clear();
        for(int i=0;i<n;i++)
        {
            var h=near[i].GetComponentInParent<Health>();
            Component body=h?h:near[i].GetComponentInParent<LootItem>();
            if(!body || !seen.Add(body))continue;
            float w;
            if(h)
            {
                if(h.IsDead || Mathf.Abs(TrapWeight.Feet(h)-FloorY)>.35f || !InHole(h.transform.position))continue;
                if(Boss(h) || h.TryGetComponent<MonsterBrain>(out var m) && Knows(m))continue;
                w=TrapWeight.Of(h);
            }
            else
            {
                var item=(LootItem)body;
                if(item.Claimed || item.transform.position.y-FloorY>.8f || item.transform.position.y<FloorY-.3f || !InHole(item.transform.position))continue;
                w=TrapWeight.Of(item);
            }
            Load+=w;
            if(w>most){most=w;heaviest=TrapWeight.Name(body);}
        }
        if(style=="bridge" && Load>=threshold*.55f && Time.time>=creakAt){creakAt=Time.time+1.1f;AudioCuePlayer.Play("Wood",transform.position,Bus.Environment,.45f);AudioCuePlayer.Play("Groan",transform.position,Bus.Environment,.3f);}
        if(dust && Time.time>=breathe)
        {
            breathe=Time.time+.5f;
            foreach(var h in RoyalHazard.Party())if(h && (h.transform.position-transform.position).sqrMagnitude<2.2f*2.2f && !dust.isPlaying){dust.Emit(6);break;}
        }
        if(Load>=threshold && crackAt<0)Give(heaviest);
        if(!Live || crackAt>=0)return;
        // One swing counts once, however many frames it is live.
        if(!Swinging(out var who,out float reach,out bool heavy)){swing=false;return;}
        if(!swing)
        {
            var near2=coverHull.ClosestPoint(who.transform.position+Vector3.up*.6f);
            if(!Reaches(who,near2,reach))return;
            swing=true;
            Strikes++;Learn();
            AudioCuePlayer.Play("Wood",near2,Bus.Combat,.5f);
            HuntCue.Burst(near2,new Color(.6f,.58f,.52f),6,Vector3.up);
            if(heavy || Strikes>=2)Give("strike");
            else AudioCuePlayer.Play("OreCrack",near2,Bus.Environment,.35f);
        }
    }
    // The cover starts to go: a crack, then (after its delay) the fall.
    void Give(string by)
    {
        if(!Live)return;
        Fired++;Charges=0;
        Set(TrapState.Triggered,by);
        AudioCuePlayer.Play("OreCrack",transform.position,Bus.Environment,.55f);
        AudioCuePlayer.Play("Fracture",transform.position,Bus.Environment,.4f);
        if(dust)dust.Emit(14);
        crackAt=Time.time+crack;
    }
    void Collapse(bool loud)
    {
        coverHull.enabled=false;
        carve.enabled=true;
        // The stones drop straight into the cavity and lie broken on its floor. They are moved here, not by physics: free
        // rigid bodies wedged in the opening and caught whoever stood on them above the pit (the hole must be a hole).
        dropFrom.Clear();
        for(int k=0;k<stones.Count;k++)
        {
            var s=stones[k];
            var body=s.GetComponent<Rigidbody>();if(body)Destroy(body);
            var box=s.GetComponent<BoxCollider>();if(box)box.enabled=false;
            dropFrom.Add((s.position,s.rotation));
            if(!loud)Rubble(s,k);
        }
        dropAt=loud?Time.time:-1;
        if(loud)
        {
            AudioCuePlayer.Play("Collapse",transform.position,Bus.Environment,.65f);
            HuntCue.Burst(transform.position+Vector3.up*.2f,new Color(.55f,.52f,.47f),18,Vector3.up*.6f);
            Stimulus.Emit(transform.position,transform,NoiseKind.Landing,70);
        }
        Learn();
        Set(TrapState.Exposed,LastBy);
    }
    float dropAt=-1;
    readonly List<(Vector3 at,Quaternion turn)> dropFrom=new();
    (Vector3 at,Quaternion turn) RubblePose(int k)
    {
        var rng=new System.Random(seed*7+k);
        var at=transform.TransformPoint(new Vector3(((float)rng.NextDouble()-.5f)*half.x*.5f,-depth+.12f+k*.05f,((float)rng.NextDouble()-.5f)*half.y*.5f));
        var turn=transform.rotation*Quaternion.Euler((float)rng.NextDouble()*30-15,(float)rng.NextDouble()*60-30,(float)rng.NextDouble()*30-15);
        return (at,turn);
    }
    void Rubble(Transform s,int k)
    {
        var body=s.GetComponent<Rigidbody>();if(body)Destroy(body);
        var box=s.GetComponent<BoxCollider>();if(box)box.enabled=false;
        var pose=RubblePose(k);
        s.SetPositionAndRotation(pose.at,pose.turn);
    }
    void Drop()
    {
        float t=Time.time-dropAt;bool all=true;
        for(int k=0;k<stones.Count && k<dropFrom.Count;k++)
        {
            float tk=Mathf.Max(0,t-k*.06f);
            var (from,turn)=dropFrom[k];var to=RubblePose(k);
            float fell=.5f*9.81f*tk*tk,whole=Mathf.Max(.01f,from.y-to.at.y);
            float u=Mathf.Clamp01(fell/whole);
            if(u<1)all=false;
            var p=Vector3.Lerp(from,to.at,u);p.y=from.y-Mathf.Min(fell,whole);
            stones[k].SetPositionAndRotation(p,Quaternion.Slerp(turn,to.turn,u));
        }
        if(all){dropAt=-1;AudioCuePlayer.Play("Heavy",transform.TransformPoint(0,-depth,0),Bus.Environment,.55f);}
    }
    // Bodies over or in the open pit: creatures fall (they are not physics bodies), every body is struck once per fall,
    // survivors climb out by the broken wall, and nothing ever ends up under the pit's floor.
    void Bodies()
    {
        if(dropAt>=0)Drop();
        int n=Physics.OverlapBoxNonAlloc(transform.TransformPoint(0,-depth*.5f+.8f,0),new Vector3(half.x+.1f,depth*.5f+1.4f,half.y+.1f),near,transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        seen.Clear();
        for(int i=0;i<n;i++)
        {
            var h=near[i].GetComponentInParent<Health>();
            if(!h || !seen.Add(h))continue;
            Track(h);
        }
        gone.Clear();
        // A climber is finished even once it has stepped off the ladder past the edge of the watched box.
        foreach(var kv in falls)if(kv.Key && !seen.Contains(kv.Key) && kv.Value.climb>=0)gone.Add(kv.Key);
        foreach(var g in gone)if(g is Health gh)Climb(gh,falls[gh]);
        gone.Clear();
        foreach(var kv in falls)if(!kv.Key || !seen.Contains(kv.Key) && kv.Value.climb<0)gone.Add(kv.Key);
        foreach(var g in gone)falls.Remove(g);
    }
    void Track(Health h)
    {
        bool inside=InHole(h.transform.position);
        float feet=TrapWeight.Feet(h);
        falls.TryGetValue(h,out var f);
        var brain=h.GetComponent<MonsterBrain>();
        // A boss is not caught; a creature wider than the opening straddles it (its weight still broke the cover).
        if(Boss(h) || brain && Width(h)>Mathf.Min(half.x,half.y)*2-.1f)return;
        if(f!=null && f.climb>=0){Climb(h,f);return;}
        // Back up at floor level (climbed, lifted, carried): the next drop is a new fall.
        if(f!=null && f.damaged && feet>FloorY-.2f){falls.Remove(h);f=null;}
        // A creature down in the pit stays in it (its own stepping would walk it through the cavity walls) until it
        // climbs out.
        if(brain && f!=null && feet<FloorY-.5f && !(FalseFloor && f.damaged))
        {
            var local=transform.InverseTransformPoint(h.transform.position);
            float r=h.TryGetComponent<CapsuleCollider>(out var cap)?Mathf.Min(cap.radius,Mathf.Min(half.x,half.y)-.1f):.3f;
            var held=new Vector3(Mathf.Clamp(local.x,-half.x+r,half.x-r),local.y,Mathf.Clamp(local.z,-half.y+r,half.y-r));
            if(held!=local){h.transform.position=transform.TransformPoint(held);inside=true;}
        }
        if(!inside){if(f!=null && feet>FloorY-.2f)falls.Remove(h);return;}
        // Never under the floor of the pit.
        if(feet<BottomY-1.2f)
        {
            Place(h,transform.TransformPoint(0,-depth+.05f,0));
            feet=BottomY;
        }
        if(feet>FloorY-.2f && coverHull.enabled)return;
        if(f==null)
        {
            falls[h]=f=new Fall{from=h.transform.position};
            // Under a false floor is a passage people walk along: first met already down there, it did not fall.
            if(FalseFloor && feet<FloorY-1)f.damaged=true;
        }
        // Creatures are moved by their own stepping, not by physics: here they fall.
        if(brain && feet>BottomY+.02f && !coverHull.enabled)
        {
            f.speed+=9.81f*Time.deltaTime;
            var p=h.transform.position;p.y=Mathf.Max(BottomY,p.y-f.speed*Time.deltaTime);h.transform.position=p;
            feet=p.y;
        }
        if(feet<=BottomY+.35f && !f.damaged)
        {
            f.damaged=true;f.landed=Time.time;Falls++;
            bool stakes=!FalseFloor && (State==TrapState.Exposed || State==TrapState.Triggered);
            var at=new Vector3(h.transform.position.x,BottomY+.3f,h.transform.position.z);
            AudioCuePlayer.Play(stakes?"Pierce":"Land",at,Bus.Combat,.55f);
            TrapDamage.Deal(h,fallDamage+(stakes?spikeDamage:0),this,at,.9f,0);
            if(stakes && !h.IsDead)StatusBearer.Apply(h,StatusKind.Bleeding);
            if(stakes && TrapWeight.Of(h)>=snaps)
            {
                Snap(70);
                Set(TrapState.Destroyed,TrapWeight.Name(h));
            }
        }
        // A creature that lives climbs out by the broken wall after a moment.
        // Through a false floor it is in the passage below and goes on from there on its own feet.
        if(brain && f.damaged && !h.IsDead && f.climb<0 && Time.time-f.landed>2.5f && !FalseFloor){f.climb=Time.time;f.from=h.transform.position;}
    }
    void Climb(Health h,Fall f)
    {
        if(h.IsDead){f.climb=-1;return;}
        float t=(Time.time-f.climb)/2.4f;
        var foot=ladder.Base;var top=ladder.TopExit;
        Vector3 p=t<.25f?Vector3.Lerp(f.from,foot,t/.25f):t<.85f?Vector3.Lerp(foot,new Vector3(foot.x,top.y,foot.z),(t-.25f)/.6f):Vector3.Lerp(new Vector3(foot.x,top.y,foot.z),top,(t-.85f)/.15f);
        h.transform.position=p;
        if(t>=1){f.climb=-1;falls.Remove(h);Climbed++;}
    }
    static float Width(Health h)=>h.TryGetComponent<CapsuleCollider>(out var cap)?cap.radius*2*Mathf.Max(Mathf.Abs(h.transform.lossyScale.x),Mathf.Abs(h.transform.lossyScale.z)):.6f;
    static void Place(Health h,Vector3 at)
    {
        if(h.TryGetComponent<CharacterController>(out var cc)){bool on=cc.enabled;cc.enabled=false;h.transform.position=at;cc.enabled=on;}
        else h.transform.position=at;
    }
    // Brings the cover down now (a test, or a mechanism elsewhere).
    public void Break(string by){if(Live){Give(by);crackAt=Time.time;}}
    public void StakesBroken(PlayerAttack who)
    {
        if(State!=TrapState.Exposed)return;
        Snap(80);
        AudioCuePlayer.Play("Break",stakes.position,Bus.Environment,.5f);
        Set(TrapState.Disabled,"player");
    }
    public bool Open=>!coverHull || !coverHull.enabled;
    public override bool Repair(string by,out string why)
    {
        why="";
        if(Live){why="already covered";return false;}
        if(by=="player"){why="laying a cover takes stones and hands the player does not have";return false;}
        if(Occupied()){why="someone is down there";return false;}
        // A new cover over the existing cavity: the stones laid again, the stakes stood up, the carve lifted.
        for(int k=0;k<stones.Count;k++)
        {
            var s=stones[k];var body=s.GetComponent<Rigidbody>();if(body)Destroy(body);
            var box=s.GetComponent<BoxCollider>();if(box)box.enabled=false;
            s.localPosition=laid[k].pos;s.localRotation=laid[k].rot;
        }
        Stand();
        coverHull.enabled=true;carve.enabled=false;crackAt=-1;falls.Clear();
        Charges=1;
        Set(TrapState.Reset,by);
        return true;
    }
    protected override void Restored(TrapState saved)
    {
        if(saved==TrapState.Armed || saved==TrapState.Reset)return;
        Collapse(false);
        if(saved!=TrapState.Exposed && saved!=TrapState.Triggered)
        {
            Snap(75);
            Set(saved,LastBy);
        }
    }
    void OnDestroy(){foreach(var m in made)if(m)Destroy(m);}
    void OnDrawGizmosSelected()
    {
        Gizmos.matrix=transform.localToWorldMatrix;
        Gizmos.color=Live?new Color(1,.6f,0):Color.red;
        Gizmos.DrawWireCube(new Vector3(0,-depth*.5f,0),new Vector3(half.x*2,depth,half.y*2));
        if(ladder){Gizmos.matrix=Matrix4x4.identity;Gizmos.color=Color.green;Gizmos.DrawLine(ladder.Base,ladder.TopExit);Gizmos.DrawWireSphere(ladder.TopExit,.3f);}
    }
}
