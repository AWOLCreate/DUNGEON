using System.Collections.Generic;
using UnityEngine;

// What the tide opens and shuts in the Drowned Cathedral.
//   Sea gates    across a passage that closes a loop. Some stand open only while the sea is out, some only while it is in; the
//                float in the gauge beside each shows how near it is. No room ever hangs on one: with all of them down every
//                room can still be walked to, because only the passages that join two rooms already joined are given a gate.
//   Biers        a reliquary built into a shallow boat. It lies on the bottom of its basin at the ebb, its mooring chain across
//                the lid, and comes up with the flood to where somebody on the dry floor can reach it: what the high water
//                gives, as the drowned chests are what the low water gives.
// Both are read from the plan alone, so a resume or a reload finds the same ones. In a party there are none, like the tide.
public static class CathedralWays
{
    public struct Gate{public int way,room;public bool high;}
    public const float GateShare=.8f,BierShare=.6f;
    // Passages in the order they were dug: one whose two ends were already joined by ungated ones is spare. The order never
    // changes as the dungeon grows, so neither does the answer for a passage that is already there.
    public static List<Gate> Of(KistaPlan plan)
    {
        var found=new List<Gate>();if(!CathedralPlan.Here(plan))return found;
        var root=new int[plan.rooms.Count];for(int i=0;i<root.Length;i++)root[i]=i;
        int Find(int i){while(root[i]!=i)i=root[i]=root[root[i]];return i;}
        for(int k=0;k<plan.ways.Count;k++)
        {
            var w=plan.ways[k];int a=Find(w.a),b=Find(w.b);
            if(a!=b){root[a]=b;continue;}
            if(w.azure || w.a==plan.boss || w.b==plan.boss || plan.rooms[w.a].azure || plan.rooms[w.b].azure)continue;
            var rng=new System.Random(unchecked(plan.seed*486187739+k*7919+61));rng.Next();
            if(rng.NextDouble()>=GateShare)continue;
            found.Add(new Gate{way=k,room=rng.Next(2)==0?w.a:w.b,high=rng.Next(2)==0});
        }
        return found;
    }
    // The ids of the passages with a gate, for whoever takes passages away (the Collapse).
    public static HashSet<string> Gated(KistaPlan plan){var ids=new HashSet<string>();foreach(var g in Of(plan))ids.Add(plan.ways[g.way].id);return ids;}
    // Where a room's bier lies, room-local, its open side to the nearest dry floor; none where the basin has no such place.
    public static bool Berth(KistaPlan plan,int i,out Vector3 at,out float yaw)
    {
        at=default;yaw=0;if(i==0 || i==plan.boss || plan.rooms[i].azure || plan.rooms[i].module=="Fallen Belfry")return false;
        var s=CathedralPlan.Shape(plan,i);if(s.cut<.6f || CathedralPlan.Holds(plan,i))return false;
        var rng=new System.Random(CathedralPlan.Seed(plan,i,41));rng.Next();if(rng.NextDouble()>=BierShare)return false;
        var all=new List<(Vector3,float)>();
        for(float z=-s.hz+1;z<=s.hz-1;z+=.5f)for(float x=-s.hx+1;x<=s.hx-1;x+=.5f)
        {
            float low=s.At(x,z);if(low>-.6f)continue;var p=new Vector3(x,low,z);
            if(!CathedralSnares.Quiet(s,p,2.1f,2.2f))continue;
            for(int k=0;k<4;k++)
            {
                var way=CathedralSnares.Turn(k,0,1);var side=CathedralSnares.Turn(k,1,0);
                if(!CathedralSnares.Open(s,p,side,1.35f,.55f,low,.1f))continue;
                // Dry floor before it, near enough to reach over from, wide enough to stand on.
                bool dry=false;
                for(float d=1;d<=2.01f && !dry;d+=.25f){var q=p+way*d;dry=Mathf.Abs(q.x)<s.hx-.4f && Mathf.Abs(q.z)<s.hz-.4f && Mathf.Abs(s.At(q.x,q.z))<.01f && CathedralSnares.Open(s,q+way*.35f,side,.5f,.3f,0,.05f);}
                if(dry)all.Add((p,90*k));
            }
        }
        if(all.Count==0)return false;
        (at,yaw)=all[rng.Next(all.Count)];return true;
    }

    // ---- Building -----------------------------------------------------------------------------------------------------------
    static Transform Root(KistaWorld world,string id,Vector3 at,Quaternion facing)
    {
        var o=new GameObject(id).transform;o.SetParent(world.transform,true);o.SetPositionAndRotation(at,facing);
        o.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;return o;
    }
    public static TideGate Raise(KistaWorld world,Gate g)
    {
        var plan=world.plan;var way=plan.ways[g.way];
        var port=System.Array.Find(plan.rooms[g.room].ports,p=>p.link==way.id);if(port==null)return null;
        var facing=world.transform.rotation*Quaternion.Euler(0,port.yaw,0);
        var root=Root(world,way.id+".seagate",world.transform.TransformPoint(port.floor),facing);
        var leaf=new GameObject("Leaf").transform;leaf.SetParent(root,false);
        if(!world.Part("TideGate",leaf))world.Part("Bars",leaf);
        var bars=root.gameObject.AddComponent<DungeonGate>();bars.id=way.id+".seagate";bars.title="sea gate";bars.leaf=leaf;bars.size=new Vector3(4,5,.3f);bars.slide=Vector3.up*4.75f;
        bars.range=3.6f;bars.holdSeconds=.8f;bars.mechanismOnly=true;bars.seconds=3.2f;
        bars.hint=g.high?"The sea lifts this one. It opens when the float stands over the ring":"The sea holds this one down. It opens when the float sinks under the ring";
        var tide=root.gameObject.AddComponent<TideGate>();tide.gate=bars;tide.high=g.high;
        bars.state=tide.Wanted(CathedralTide.Live?CathedralTide.Live.Level:0)?GateState.Open:GateState.Closed;
        // The gauge stands inside the room, at the jamb. A port looks out of its room.
        var post=Root(world,way.id+".gauge",root.TransformPoint(new Vector3(-2.28f,0,-.92f)),facing*Quaternion.Euler(0,180,0));
        world.Part("TideGauge",post);var box=post.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,1.4f,0);box.size=new Vector3(.52f,2.8f,.42f);
        var mark=new GameObject("Ring").transform;mark.SetParent(post,false);mark.localPosition=Vector3.up*TideGate.Mark(tide.Turns);world.Part("GaugeRing",mark);
        tide.ball=new GameObject("Float").transform;tide.ball.SetParent(post,false);world.Part("GaugeFloat",tide.ball);
        var glow=new GameObject("Float light").AddComponent<Light>();glow.transform.SetParent(tide.ball,false);glow.transform.localPosition=new Vector3(0,0,.35f);
        glow.type=LightType.Point;glow.color=new Color(1,.72f,.38f);glow.range=2.2f;glow.intensity=.3f;glow.shadows=LightShadows.None;glow.gameObject.AddComponent<NearLight>();
        return tide;
    }
    public static TideBier Moor(KistaWorld world,CathedralTide.Pool pool)
    {
        if(!Berth(world.plan,pool.room,out var at,out float yaw))return null;
        var id=world.plan.rooms[pool.room].id+".bier";
        var root=Root(world,id,pool.floor.TransformPoint(at),pool.floor.rotation*Quaternion.Euler(0,yaw,0));
        world.Part("Bier",root);var lid=new GameObject("Lid").transform;lid.SetParent(root,false);lid.localPosition=new Vector3(0,.495f,-.31f);world.Part("BierLid",lid);
        var hull=root.gameObject.AddComponent<BoxCollider>();hull.center=new Vector3(0,.38f,0);hull.size=new Vector3(2.3f,.74f,.96f);
        var chest=root.gameObject.AddComponent<TreasureChest>();chest.id=id;chest.title="floating reliquary";chest.lid=lid;chest.holdSeconds=1.2f;chest.range=3.1f;
        var bier=root.gameObject.AddComponent<TideBier>();bier.pool=pool;bier.floor=at.y;bier.chest=chest;
        chest.held=()=>bier.Afloat?null:"Its mooring chain lies tight across the lid until it floats";
        Fill(chest,world,pool.room,43,3);
        DungeonFixtures.Recall(chest);bier.Settle();
        return bier;
    }
    // What the sea's own reliquaries hold: the biome's spoils, now and then a piece of the Tidewarden's harness.
    public static void Fill(TreasureChest box,KistaWorld world,int room,int salt,int count,float piece=.16f)
    {
        var plan=world.plan;var spoils=world.Biome?world.Biome.spoils:null;var rng=new System.Random(CathedralPlan.Seed(plan,room,salt));rng.Next();
        if(spoils!=null && spoils.Length>0)for(int k=0;k<count;k++)box.loot.Add(spoils[Mathf.Clamp(plan.rooms[room].band+rng.Next(-1,2),0,spoils.Length-1)]);
        if(EquipmentSets.Piece(rng,CathedralPlan.Id,piece) is ItemDefinition worn)box.forged.Add(worn.Create());
    }
}

// Drives one gate by the tide's level. The two halves of the turn do not meet: it opens at one mark and shuts at another, so it
// never chatters, and like every gate it does not come down on anybody standing under it.
public sealed class TideGate : MonoBehaviour
{
    public static readonly List<TideGate> All=new();
    public DungeonGate gate;public bool high;public Transform ball;
    public float Turns=>high?.68f:.32f;
    public bool Wanted(float level)=>high?level>=(gate && gate.IsOpen?.45f:Turns):level<=(gate && gate.IsOpen?.55f:Turns);
    // How high up the gauge a level stands.
    public static float Mark(float level)=>Mathf.Lerp(.56f,2.26f,level);
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    void Update()
    {
        float level=CathedralTide.Live?CathedralTide.Live.Level:0;
        if(ball)ball.localPosition=Vector3.up*(Mark(level)+.008f*Mathf.Sin(Time.time*1.7f+transform.position.x));
        if(!gate)return;bool want=Wanted(level);if(want!=gate.IsOpen)gate.Drive(want);
    }
}

// The boat rides on its pool: down on the bottom at the ebb, up with the flood, and down again if somebody opens the sluice.
public sealed class TideBier : MonoBehaviour
{
    public static readonly List<TideBier> All=new();
    // How deep it lies in the water, and how far off the bottom it must be before the chain hangs slack.
    public const float Draught=.20f,Slack=.30f;
    public CathedralTide.Pool pool;public float floor;public TreasureChest chest;
    public bool Afloat=>pool!=null && pool.surface-Draught>floor+Slack;
    Quaternion home;float phase;
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    float Height=>Mathf.Max(floor+.02f,pool.surface-Draught);
    public void Settle(){home=transform.rotation;phase=transform.position.x*1.3f;Update();}
    void Update()
    {
        if(pool==null || !pool.floor)return;
        float y=Height,free=Mathf.Clamp01((y-floor-.02f)/.2f);var at=transform.position;at.y=pool.floor.position.y+y+free*.012f*Mathf.Sin(Time.time*1.1f+phase);transform.position=at;
        transform.rotation=home*Quaternion.Euler(free*1.5f*Mathf.Sin(Time.time*.8f+phase),free*1.8f*Mathf.Sin(Time.time*.37f+phase),free*1.1f*Mathf.Sin(Time.time*.61f+phase*2));
    }
}

// The front of the flood as it comes in over a basin's floor: a low roller that runs the length of the water and breaks on
// whatever stops it. It shows how fast the sea is coming; it moves nobody and hurts nobody.
public sealed class TideBore : MonoBehaviour
{
    public static int Sent {get;private set;}
    const int Across=57,Rows=5;
    Mesh crest;readonly Vector3[] froth=new Vector3[Across*2];readonly Color[] thick=new Color[Across*2];
    CathedralTide.Pool pool;CathedralShape shape;Mesh mesh;readonly Vector3[] at=new Vector3[Across*Rows];readonly float[] tall=new float[Across];readonly bool[] was=new bool[Across];float z,height,speed,way;
    public static TideBore Send(CathedralTide.Pool pool,CathedralShape shape,float height,float speed,bool north)
    {
        var o=new GameObject("Tide bore");o.transform.SetParent(pool.floor,false);var b=o.AddComponent<TideBore>();b.pool=pool;b.shape=shape;b.height=height;b.speed=speed;b.way=north?1:-1;b.z=-b.way*(shape.hz-.3f);
        b.Raise();Sent++;return b;
    }
    void Raise()
    {
        var t=new int[(Across-1)*(Rows-1)*6];var uv=new Vector2[at.Length];int k=0;
        for(int i=0;i<Across;i++)for(int r=0;r<Rows;r++)uv[i*Rows+r]=new Vector2(i*.06f,r*.22f);
        for(int i=0;i<Across-1;i++)for(int r=0;r<Rows-1;r++){int a=i*Rows+r,c=a+Rows;t[k++]=a;t[k++]=a+1;t[k++]=c;t[k++]=c;t[k++]=a+1;t[k++]=c+1;}
        mesh=new Mesh{name="Bore",vertices=at,uv=uv,triangles=t};mesh.MarkDynamic();gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var skin=gameObject.AddComponent<MeshRenderer>();skin.sharedMaterial=SeaFoam.Water();skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;SeaFoam.Tint(skin,new Color(.62f,.86f,.84f,.86f));
        // The white along its top: a ribbon of the same stuff as the spray, thick here and thin there.
        var ft=new int[(Across-1)*6];var fuv=new Vector2[froth.Length];
        for(int i=0;i<Across;i++){fuv[i*2]=new Vector2(.5f,.04f);fuv[i*2+1]=new Vector2(.5f,.96f);if(i==Across-1)break;int a=i*2,q=i*6;ft[q]=a;ft[q+1]=a+1;ft[q+2]=a+2;ft[q+3]=a+2;ft[q+4]=a+1;ft[q+5]=a+3;}
        crest=new Mesh{name="Froth",vertices=froth,uv=fuv,colors=thick,triangles=ft};crest.MarkDynamic();
        var o=new GameObject("Froth");o.transform.SetParent(transform,false);o.AddComponent<MeshFilter>().sharedMesh=crest;var white=o.AddComponent<MeshRenderer>();white.sharedMaterial=SeaFoam.Soft;white.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;Shape();
    }
    void OnDestroy(){if(mesh)Destroy(mesh);if(crest)Destroy(crest);}
    // Whether water stands at this place now.
    bool Wet(float x,float at_)=>Mathf.Abs(at_)<shape.hz-.1f && shape.At(x,at_)<pool.surface-.03f && !CathedralSnares.Taken(shape,x,at_,-.1f);
    void Shape()
    {
        for(int i=0;i<Across;i++)
        {
            float x=Mathf.Lerp(-shape.hx+.15f,shape.hx-.15f,i/(Across-1f)),bend=.5f*Mathf.Sin(i*.45f+z*.35f)+.35f*Mathf.Sin(i*1.05f-z*.6f),front=z+way*bend;bool wet=Wet(x,front);
            tall[i]=Mathf.MoveTowards(tall[i],wet?height*(.8f+.2f*Mathf.Sin(i*.85f+Time.time*5)):0,Time.deltaTime*(wet?1.6f:3.5f));
            // It has come to a wall, a step or a pier.
            if(was[i] && !wet && Random.value<.35f)SeaFoam.Splash(pool.floor.TransformPoint(new Vector3(x,pool.surface+.1f,front-way*.25f)),.35f,.35f+height*1.6f,6);
            was[i]=wet;float h=tall[i],y=pool.surface;
            at[i*Rows]=new Vector3(x,y-.02f,front-way*2.4f);at[i*Rows+1]=new Vector3(x,y+h*.5f,front-way*1.05f);at[i*Rows+2]=new Vector3(x,y+h,front-way*.12f);at[i*Rows+3]=new Vector3(x,y+h*.72f,front+way*.16f);at[i*Rows+4]=new Vector3(x,y-.03f,front+way*.10f);
        }
        mesh.vertices=at;mesh.RecalculateNormals();mesh.RecalculateBounds();
        for(int i=0;i<Across;i++)
        {
            var top=at[i*Rows+2];float h=tall[i],n=Mathf.PerlinNoise(i*.37f,z*.5f+7),wide=.35f+.5f*n;
            froth[i*2]=top+new Vector3(0,.03f-h*.25f,-way*wide);froth[i*2+1]=top+new Vector3(0,.03f-h*.35f,way*(.2f+.25f*n));
            thick[i*2]=thick[i*2+1]=new Color(.72f,.86f,.86f,Mathf.Clamp01(h/height)*Mathf.Lerp(.3f,1,n));
        }
        crest.vertices=froth;crest.colors=thick;crest.RecalculateNormals();crest.RecalculateBounds();
    }
    void Update()
    {
        z+=way*speed*Time.deltaTime;Shape();
        if(Random.value<Time.deltaTime*40){int i=Random.Range(1,Across-1);if(tall[i]>.08f)SeaFoam.Splash(pool.floor.TransformPoint(at[i*Rows+2]),.3f,.28f,3);}
        if(Mathf.Abs(z)>shape.hz+1.2f)Destroy(gameObject);
    }
}
