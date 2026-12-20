using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Section 51D: the places creatures come from. A den (a heap of bones and straw), a nest (egg sacs), a crypt (a stone
// coffin) or an altar stands in the room its creatures keep, and can be destroyed like anything else with health.
// Destroying one reduces reinforcements in three ways, all of them counted on the population books:
//   - its own den sends nothing it had not already sent, and never fills again (HuntSpawner.Close);
//   - the room is no longer a way in for the replenishment experiment (PopulationLedger.Entrance);
//   - the region's target falls by the site's part of EcologyTuning.replenish.siteShare (PopulationLedger.Evaluate), and
//     DenSite.Share(band) is there for the night's arrivals to read as well.
// The creatures already out are untouched, and what was destroyed stays destroyed (CreatureSave keeps it).
public enum DenKind { Den, Nest, Crypt, Altar }

[DisallowMultipleComponent]
public sealed class DenSite : MonoBehaviour
{
    public DenKind kind;
    public string id="";
    public int room=-1,band;
    public HuntSpawner den;
    public bool Destroyed {get;private set;}
    public Health Life {get;private set;}
    public static readonly List<DenSite> All=new();
    public static int Lost {get;private set;}
    public static event System.Action<DenSite> Fell;
    Transform whole,rubble;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){All.Clear();Lost=0;Fell=null;}
    void OnEnable(){if(!All.Contains(this))All.Add(this);}
    void OnDestroy(){All.Remove(this);if(Life)Life.Died-=Fall;}
    public static DenKind For(string theme)=>theme=="Ossuary" || theme=="Prison"?DenKind.Crypt:theme=="Chapel" || theme=="Shrine"?DenKind.Altar:theme=="Den"?DenKind.Nest:DenKind.Den;
    public static bool Ruined(int room){foreach(var s in All)if(s && s.room==room && s.Destroyed)return true;return false;}
    public static int Standing(int band){int n=0;foreach(var s in All)if(s && s.band==band && !s.Destroyed)n++;return n;}
    public static int Total(int band){int n=0;foreach(var s in All)if(s && s.band==band)n++;return n;}
    // What is left of a region's reinforcements: 1 with every site standing (or none built), down to 1-siteShare with all gone.
    public static float Share(int band)
    {
        int total=Total(band);
        if(total==0)return 1;
        return 1-EcologyTuning.Live.replenish.siteShare*(total-Standing(band))/total;
    }
    public static DenSite Find(string id){foreach(var s in All)if(s && s.id==id)return s;return null;}

    // The site carves a hole in the walkable floor. It may stand only where unbroken floor runs all the way round it, so
    // the hole can never cut a room, a stair foot or a ledge off from the rest (which would make the next day's growth
    // fail its reachability check and be rolled back: "The passage is blocked").
    public static int RingRefused {get;private set;}
    static bool Ringed(Vector3 at)
    {
        const int n=16;const float reach=2.6f;
        if(!UnityEngine.AI.NavMesh.SamplePosition(at,out var mid,.6f,UnityEngine.AI.NavMesh.AllAreas))return false;
        var ring=new Vector3[n];
        for(int i=0;i<n;i++)
        {
            var p=at+Quaternion.Euler(0,i*360f/n,0)*Vector3.forward*reach;
            if(!UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,.5f,UnityEngine.AI.NavMesh.AllAreas))return false;
            var flat=hit.position-p;flat.y=0;
            if(flat.sqrMagnitude>.09f || Mathf.Abs(hit.position.y-mid.position.y)>.35f)return false;
            ring[i]=hit.position;
        }
        for(int i=0;i<n;i++)if(UnityEngine.AI.NavMesh.Raycast(ring[i],ring[(i+1)%n],out _,UnityEngine.AI.NavMesh.AllAreas))return false;
        return true;
    }
    // Stands the site on clear floor near `near` (within the room), or nowhere if there is none.
    public static DenSite Place(DenKind kind,string id,Vector3 near,Quaternion facing,Transform parent,HuntSpawner den,int room,int band,float clearOfDen=3.2f)
    {
        Vector3 at=near;bool found=false;
        for(int i=0;i<32 && !found;i++)
        {
            var probe=near+facing*(Quaternion.Euler(0,i*45,0)*Vector3.forward*(i<8?0:i<16?1.1f:i<24?2.2f:3.3f))*(i==0?0:1);
            if(!Physics.Raycast(probe+Vector3.up*1.2f,Vector3.down,out var floor,2.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || floor.normal.y<.9f ||
               floor.collider.GetComponentInParent<Health>() || floor.collider.GetComponentInParent<LootItem>() || floor.collider.GetComponentInParent<DungeonTrap>())continue;
            if(Physics.CheckBox(floor.point+Vector3.up*.75f,new Vector3(1.05f,.6f,1.05f),facing,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            // The room's middle (where its den stands, and where routes to the room are measured to) stays open floor.
            if(den){var apart=floor.point-den.transform.position;apart.y=0;if(apart.magnitude<clearOfDen){RingRefused++;continue;}}
            if(!Ringed(floor.point)){RingRefused++;continue;}
            at=floor.point;found=true;
        }
        if(!found)return null;
        var go=new GameObject(id);
        go.transform.SetParent(parent,true);go.transform.SetPositionAndRotation(at,facing);
        // Never part of the floor bake: its box would be baked as a walkable island a creature or a route check can be
        // snapped onto (and the next day's bake would see it where the first day's did not). The carving obstacle alone
        // keeps walkers off it.
        go.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        var site=go.AddComponent<DenSite>();
        site.kind=kind;site.id=id;site.den=den;site.room=room;site.band=band;
        site.Build();
        if(den){var d=at-den.transform.position;d.y=0;Debug.Log($"Den site {id} stands {d.magnitude:0.0} m from its den at {at}");}
        return site;
    }
    static Material Mat(string name)=>Resources.Load<Material>("Art/Materials/"+name);
    static Transform Piece(Transform parent,PrimitiveType shape,Vector3 at,Vector3 size,string mat,Vector3 turn=default)
    {
        var p=GameObject.CreatePrimitive(shape).transform;
        Destroy(p.GetComponent<Collider>());
        p.SetParent(parent,false);p.localPosition=at;p.localScale=size;p.localEulerAngles=turn;
        var m=Mat(mat);if(m)p.GetComponent<Renderer>().sharedMaterial=m;
        return p;
    }
    void Build()
    {
        whole=new GameObject("Whole").transform;whole.SetParent(transform,false);
        rubble=new GameObject("Rubble").transform;rubble.SetParent(transform,false);
        switch(kind)
        {
            case DenKind.Crypt:
                Piece(whole,PrimitiveType.Cube,new Vector3(0,.12f,0),new Vector3(1.3f,.24f,2.3f),"Stone");
                Piece(whole,PrimitiveType.Cube,new Vector3(0,.52f,0),new Vector3(1,.56f,2),"CarvedStone");
                Piece(whole,PrimitiveType.Cube,new Vector3(.08f,.86f,.05f),new Vector3(1.12f,.14f,2.12f),"Stone",new Vector3(0,7,0));
                Piece(whole,PrimitiveType.Cube,new Vector3(0,.95f,-.6f),new Vector3(.14f,.06f,.5f),"Iron");
                Piece(whole,PrimitiveType.Cube,new Vector3(0,.95f,-.7f),new Vector3(.4f,.06f,.12f),"Iron");
                break;
            case DenKind.Altar:
                Piece(whole,PrimitiveType.Cube,new Vector3(0,.1f,0),new Vector3(1.9f,.2f,1.3f),"Stone");
                Piece(whole,PrimitiveType.Cube,new Vector3(0,.55f,0),new Vector3(1.3f,.7f,.8f),"CarvedStone");
                Piece(whole,PrimitiveType.Cube,new Vector3(0,.95f,0),new Vector3(1.6f,.12f,1),"Stone");
                Piece(whole,PrimitiveType.Cube,new Vector3(0,1.02f,0),new Vector3(1.2f,.02f,.5f),"RedCloth");
                foreach(float x in new[]{-.6f,.6f}){Piece(whole,PrimitiveType.Cylinder,new Vector3(x,1.16f,0),new Vector3(.07f,.15f,.07f),"Parchment");Piece(whole,PrimitiveType.Sphere,new Vector3(x,1.36f,0),new Vector3(.06f,.1f,.06f),"FlameCore");}
                Piece(whole,PrimitiveType.Sphere,new Vector3(0,1.14f,0),new Vector3(.22f,.2f,.24f),"Ash");
                break;
            case DenKind.Nest:
                Piece(whole,PrimitiveType.Sphere,new Vector3(0,.14f,0),new Vector3(2,.5f,2),"Canvas");
                for(int i=0;i<6;i++)
                {
                    var p=Quaternion.Euler(0,i*60+15,0)*Vector3.forward*(i%2==0?.5f:.28f);
                    Piece(whole,PrimitiveType.Sphere,p+Vector3.up*(.42f+(i%3)*.08f),new Vector3(.42f,.56f,.42f)*(i%2==0?1:.8f),"Parchment",new Vector3(i*9,0,i*7));
                }
                for(int i=0;i<4;i++)Piece(whole,PrimitiveType.Cylinder,Quaternion.Euler(0,i*90+40,0)*Vector3.forward*.8f+Vector3.up*.55f,new Vector3(.03f,.6f,.03f),"Rope",new Vector3(28,i*90+40,0));
                break;
            default:
                Piece(whole,PrimitiveType.Sphere,new Vector3(0,.1f,0),new Vector3(2.1f,.4f,2.1f),"Straw");
                Piece(whole,PrimitiveType.Sphere,new Vector3(.1f,.3f,-.1f),new Vector3(1.3f,.5f,1.3f),"Straw");
                for(int i=0;i<7;i++)Piece(whole,PrimitiveType.Cylinder,Quaternion.Euler(0,i*51,0)*Vector3.forward*(.5f+(i%3)*.2f)+Vector3.up*(.3f+(i%2)*.14f),new Vector3(.06f,.32f,.06f),"Parchment",new Vector3(70+i*5,i*51,20));
                Piece(whole,PrimitiveType.Cube,new Vector3(-.5f,.36f,.4f),new Vector3(.5f,.34f,.4f),"DarkWood",new Vector3(8,30,-12));
                Piece(whole,PrimitiveType.Sphere,new Vector3(.4f,.5f,.3f),new Vector3(.22f,.2f,.24f),"Parchment");
                break;
        }
        // What is left when it falls in.
        for(int i=0;i<7;i++)
            Piece(rubble,PrimitiveType.Cube,Quaternion.Euler(0,i*51,0)*Vector3.forward*(.3f+(i%3)*.32f)+Vector3.up*.08f,new Vector3(.4f,.16f,.3f)*(1-(i%3)*.2f),kind==DenKind.Nest?"Canvas":kind==DenKind.Den?"Straw":"Stone",new Vector3(i*13,i*47,i*9));
        rubble.gameObject.SetActive(false);
        // The body that takes the blows: one solid box round the whole thing, on a child the generic death tilt may tip unseen.
        var core=new GameObject("Core");core.transform.SetParent(transform,false);core.transform.localPosition=Vector3.up*.6f;
        var box=core.AddComponent<BoxCollider>();box.size=new Vector3(kind==DenKind.Crypt?1.3f:1.9f,1.2f,kind==DenKind.Altar?1.3f:kind==DenKind.Crypt?2.3f:1.9f);
        var block=core.AddComponent<NavMeshObstacle>();block.shape=NavMeshObstacleShape.Box;block.size=box.size;block.carving=true;
        Life=core.AddComponent<Health>();
        int hp=EcologyTuning.Live.spawn.siteHealth;
        Life.ConfigureState(hp,hp,false);
        Life.Died+=Fall;
    }
    public string Title=>kind==DenKind.Crypt?"Crypt":kind==DenKind.Altar?"Altar":kind==DenKind.Nest?"Nest":"Den";
    void Fall()=>Ruin(true);
    // Destroyed: now (a blow), or as it was saved.
    public void Ruin(bool loud)
    {
        if(Destroyed)return;
        Destroyed=true;Lost++;
        if(whole)whole.gameObject.SetActive(false);
        if(rubble)rubble.gameObject.SetActive(true);
        if(Life)
        {
            if(Life.TryGetComponent<Collider>(out var c))c.enabled=false;
            if(Life.TryGetComponent<NavMeshObstacle>(out var o))o.enabled=false;
        }
        int cancelled=0;
        if(den){den.Close();cancelled=den.Cancelled;}
        if(loud)
        {
            Stimulus.Emit(transform.position+Vector3.up*.5f,transform,NoiseKind.Mechanism);
            Debug.Log($"Den site {id} ({Title}) destroyed: its den sends {cancelled} fewer and never refills; band {band} keeps {Standing(band)} of {Total(band)} sites, reinforcement share {Share(band):0.00}");
        }
        Fell?.Invoke(this);
    }
}
