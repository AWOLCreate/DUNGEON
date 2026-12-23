using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public sealed partial class KistaWorld : MonoBehaviour
{
    public static KistaWorld Live {get;private set;}
    public KistaPlan plan;
    public Transform[] Rooms=>rooms.ToArray();
    readonly List<Transform> rooms=new();
    readonly Dictionary<string,GameObject> kit=new();
    readonly List<Mesh> generated=new();
    readonly List<(Transform root,Renderer[] surfaces)> sectors=new();
    readonly HashSet<Transform> hidden=new();
    readonly List<(Light lamp,ParticleSystem plume,int hue)> fires=new();
    readonly Material[] sparks=new Material[3];
    BiomeDefinition biome;
    Transform shell,group;
    GameObject frontier;
    readonly List<Transform> leaves=new();
    internal MonsterDefinition[] biomeResidents=>biome.residents;
    public int ResidentKinds=>biome.residents.Length;
    internal bool GateOpen {get=>opened;set=>opened=value;}
    bool opened;
    float slide;
    void Portal(Vector3 pos)
    {
        if(leaves.Count!=2)return;
        if(!opened && !DungeonParty.Guest && ((leaves[0].position-pos).sqrMagnitude<100 || DungeonParty.Host && FindObjectsByType<NetworkTraveller>().Any(x=>(x.transform.position-leaves[0].position).sqrMagnitude<100)))
        {
            opened=true;
            AudioCuePlayer.Play("Portcullis",leaves[0].position,Bus.Environment,.85f);
        }
        if(!opened || slide>=1)return;
        slide=Mathf.Min(1,slide+Time.deltaTime*.69f);
        for(int i=0;i<2;i++)
        {
            var t=leaves[i];var v=t.localPosition;
            v.x=(1-2*i)*(2+Mathf.SmoothStep(0,4.1f,slide));t.localPosition=v;
        }
    }
#if UNITY_EDITOR
    // A room the last growth could not reach, before it is taken away again: for a check to draw.
    public static System.Action<KistaWorld,int,Vector3> CutOff;
#endif
    NavMeshSurface surface;
    PlayerAttack player;
    float tick;
    bool debug;
    public int Unreachable {get;private set;}
    public static KistaWorld Create(Transform root,Vector3 at,DestinationDefinition destination)
    {
        var obj=new GameObject(destination.title);
        obj.transform.SetParent(root,false);obj.transform.position=at;
        var w=Live=obj.AddComponent<KistaWorld>();
        w.biome=destination.biome;
        foreach(var o in w.biome.kit)w.kit[o.name]=o;
        int seed=w.biome.generation.seedOverride;
#if UNITY_EDITOR
        seed=UnityEditor.SessionState.GetInt("Kista.Seed",seed);
#endif
        // An expedition left in the middle (ExpeditionSave): the same dungeon again, under its own name, grown as far as it had.
        seed=ExpeditionSave.Seed(destination.id,seed);
        w.plan=new(seed==0?System.Guid.NewGuid().GetHashCode():seed,destination.id);
#if UNITY_EDITOR
        // A trial that has looked for a dungeon with what it wants to try names it: seed and expedition together make the layout.
        if(UnityEditor.SessionState.GetString("Kista.Expedition","") is {Length:>0} named)w.plan.expedition=named;
#endif
        ExpeditionSave.Adopt(w.plan);
        w.shell=new GameObject("Architecture").transform;w.shell.SetParent(w.transform,false);
        w.surface=w.shell.gameObject.AddComponent<NavMeshSurface>();
        w.surface.collectObjects=CollectObjects.Children;w.surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        w.surface.overrideVoxelSize=true;w.surface.voxelSize=.14f;
        if(!w.Grow())throw new System.InvalidOperationException("Kista entrance could not be built");
        ExpeditionSave.Regrow(w);
        return w;
    }
    // Stage the next day without mutating the accepted graph or spending a night.
    public bool Grow()
    {
        if(plan.day>=3)return false;
        var prior=plan;
        var oldGate=frontier;
        var oldKing=King;
        int sc=sectors.Count,fc=fires.Count,lc=leaves.Count,mc=generated.Count;
        int geometry=shell.childCount,objects=transform.childCount,roomCount=rooms.Count;
        int previousErrors=Unreachable;
        try
        {
            plan=JsonUtility.FromJson<KistaPlan>(JsonUtility.ToJson(prior));
            Stage(prior);
            if(oldGate)Destroy(oldGate);
            return true;
        }
        catch(System.Exception e)
        {
            // Destruction is deferred until frame end. Disable failed geometry before rebaking.
            void Discard(Transform parent,int start)
            {
                for(int i=start;i<parent.childCount;i++)
                {
                    var child=parent.GetChild(i).gameObject;
                    child.SetActive(false);
                    Destroy(child);
                }
            }
            Discard(shell,geometry);
            Discard(transform,objects);
            for(int i=mc;i<generated.Count;i++)Destroy(generated[i]);
            generated.RemoveRange(mc,generated.Count-mc);
            rooms.RemoveRange(roomCount,rooms.Count-roomCount);
            sectors.RemoveRange(sc,sectors.Count-sc);
            fires.RemoveRange(fc,fires.Count-fc);
            leaves.RemoveRange(lc,leaves.Count-lc);
            King=oldKing;plan=prior;frontier=oldGate;Unreachable=previousErrors;
            if(frontier)frontier.SetActive(true);
            Physics.SyncTransforms();
            if(roomCount>0)surface.BuildNavMesh();
            Debug.LogWarning($"Kista growth rolled back: {e}");
            return false;
        }
    }
    void Stage(KistaPlan prior)
    {
        ExpeditionModifiers.Begin(plan.destination,plan.expedition,plan.seed,ExpeditionModifiers.Ore(plan.destination));
        ModifierSigns.Attach(this);
        ExpeditionObjectives.Attach(this);
        int rc=plan.rooms.Count,wc=plan.ways.Count,force=-1;
#if UNITY_EDITOR
        force=UnityEditor.SessionState.GetInt("Kista.Force",-1);
#endif
        #if DEVELOPMENT_BUILD
        if(DungeonParty.ForceThrone)force=2;
#endif
        // Developer panel (debug builds only): never touches the odds of an ordinary game.
        if(DevConsole.Allowed && DevConsole.ForceBoss>=0)force=DevConsole.ForceBoss;
        if(DungeonParty.Guest)plan=DungeonParty.Accepted;
        else plan.Extend(biome.generation,force,biome);
        if(!plan.ValidLayout(out var fault))throw new System.InvalidOperationException(fault);
        if(plan.boss>=0 && prior.boss<0)
        {
            var def=biome.boss?biome.boss:Resources.Load<MonsterDefinition>("Kista/Regent");
            if(!def || !def.prefab || def.clips.Length==0 || def.attacks.Length<4 || biome.flames.Length<3 ||
               biome.responses.Length<=(int)SpaceTone.Throne)
                throw new System.InvalidOperationException("Incomplete throne configuration");
        }
        if(plan.day!=prior.day+1 || plan.rooms.Count<=rc || plan.ways.Count<=wc ||
            rc>0 && plan.expedition!=prior.expedition)
            throw new System.InvalidOperationException("No connected growth for this expedition");
        if(frontier)frontier.SetActive(false);
        frontier=null;
        for(int i=rc;i<plan.rooms.Count;i++)
        {
            var r=plan.rooms[i];Begin(r.id+" "+r.theme,r.center,r.yaw);
            rooms.Add(group);Build(r,i);Finish();
        }
        for(int i=wc;i<plan.ways.Count;i++)Passage(plan.ways[i]);
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        Unreachable=0;
        for(int i=1;i<rooms.Count;i++)
        {
            // From the floor nearest each room's centre: something standing there that carves the mesh (a den site,
            // DenSite's obstacle) does not cut the room off.
            // From the room it was joined to, not from the entrance: Unity's search gives up on a very long way (a third-day
            // dungeon), and a night was taken back for rooms that could be walked to. Every room before it has been tried the same way.
            int joined=plan.ways.First(w=>w.b==i).a;Vector3 home=Nearest(rooms[joined].position),there=Nearest(rooms[i].position);
            if(!Route(home,there) || !Route(there,home))
            {
                Unreachable++;Debug.LogWarning($"VI inaccessible seed {plan.seed} day {plan.day} {rooms[i].name} from {plan.rooms[joined].theme}");
#if UNITY_EDITOR
                CutOff?.Invoke(this,i,home);
#endif
            }
        }
        for(int i=wc;i<plan.ways.Count;i++)
        {
            var way=plan.ways[i];
            if(way.steps[0].y==way.steps[^1].y)continue;
            for(int j=1;j<way.steps.Length;j++)
            {
                var a=transform.TransformPoint(way.steps[j-1]);
                var b=transform.TransformPoint(way.steps[j]);
                if(Route(a,b,true) && Route(b,a,true))continue;
                Unreachable++;
                NavMesh.SamplePosition(a,out var na,3,NavMesh.AllAreas);NavMesh.SamplePosition(b,out var nb,3,NavMesh.AllAreas);
                Debug.LogWarning($"Kista blocked grade {plan.seed} {way.id} {way.style} segment {j} of {way.steps.Length-1}: {a} (mesh {na.position}) to {b} (mesh {nb.position}), rooms {plan.rooms[way.a].theme} yaw {plan.rooms[way.a].yaw:F0} to {plan.rooms[way.b].theme} yaw {plan.rooms[way.b].yaw:F0}");
                break;
            }
        }
#if UNITY_EDITOR
        if(UnityEditor.SessionState.GetBool("Kista.TestReject",false))Unreachable++;
#endif
        if(Unreachable>0)throw new System.InvalidOperationException("Unreachable Kista section");
        if(!DungeonParty.Guest)for(int i=rc;i<rooms.Count;i++)Populate(i);
        if(!DungeonParty.Guest)for(int i=wc;i<plan.ways.Count;i++)PassageDen(i);
        Debug.Log($"VI seed {plan.seed} day {plan.day} rooms {rooms.Count} passages {plan.ways.Count} inaccessible {Unreachable}");
    }
    static Vector3 Nearest(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,3f,NavMesh.AllAreas) && Mathf.Abs(hit.position.y-at.y)<1.5f?hit.position:at;
    static bool Route(Vector3 a,Vector3 b,bool direct=false)
    {
        var path=new NavMeshPath();
        if(!NavMesh.CalculatePath(a,b,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)return false;
        if(!direct)return true;
        float length=0;
        var points=path.corners;
        for(int i=1;i<points.Length;i++)length+=Vector3.Distance(points[i-1],points[i]);
        return length<=Vector3.Distance(a,b)+1.5f;
    }
    void Begin(string label,Vector3 pos,float yaw)
    {
        group=new GameObject(label).transform;group.SetParent(shell,false);group.localPosition=pos;group.localRotation=Quaternion.Euler(0,yaw,0);
    }
    void Finish()=>sectors.Add((group,group.GetComponentsInChildren<Renderer>()));
    GameObject Piece(string key,Vector3 at,float yaw=0,float x=1,float y=1,float z=1)
    {
        var o=Instantiate(kit[key],group,false);
        o.transform.localPosition=at;o.transform.localRotation=Quaternion.Euler(0,yaw,0);
        o.transform.localScale=new(x,y,z);return o;
    }
    BoxCollider Box(Vector3 at,Vector3 size,float yaw=0)
    {
        var o=new GameObject("Hull").transform;o.SetParent(group,false);o.localPosition=at;
        o.localRotation=Quaternion.Euler(0,yaw,0);
        var box=o.gameObject.AddComponent<BoxCollider>();box.size=size;return box;
    }
    // Each tongue of flame is born white-hot, burns the fire's colour and dies to a dull ember (visual review: the
    // tongues were one flat colour from birth to death and a lit brazier read as a solid lump). The particle colour
    // carries the heat; the material (a particle shader, Resources/FlameTongue) lifts it past white for the bloom.
    // Returns a material for the fire, the old flat one if the particle material is missing.
    // A pale amber lamp (Hollowdeep's 1/.69/.29) lights well but, lifted for the bloom, its tongues burned to white blobs:
    // a warm colour whose green runs above .45 of its red is deepened along its own hue. Red, blue and white flames are kept.
    public static Color Deeper(Color c)
    {
        if(c.r<=0 || c.r<c.g || c.r<c.b || c.b/c.r>.6f)return c;
        float g=c.g/c.r;if(g<=.45f)return c;
        float k=Mathf.Log(.45f)/Mathf.Log(g);
        return new Color(c.r,c.r*Mathf.Pow(g,k),c.r*Mathf.Pow(c.b/c.r,k),c.a);
    }
    public static Material Heat(ParticleSystem ps,Color color,Material reuse=null,bool sparks=false)
    {
        // Tongues of baked flame with embers and smoke (FxFire); the spheres below only when the effect kit is missing.
        // sparks: this emitter only throws the few sparks of a fire that is drawn otherwise (KistaFlames, ThroneHall): left as it is.
        if(!sparks && FxFire.Dress(ps,color) is Material dressed)return dressed;
        var burn=ps.colorOverLifetime;burn.enabled=true;
        color=Deeper(color);
        var heat=new Gradient();
        // The material lifts every colour 2.4 times for the bloom, so a birth three-quarters white burned to plain white and
        // a lit brazier read as a white egg in the build: born only a little whiter than the fire, and in its colour soon.
        heat.SetKeys(new[]{new GradientColorKey(Color.Lerp(color,Color.white,.35f),0),new GradientColorKey(Color.Lerp(color,Color.white,.08f),.2f),
                new GradientColorKey(color*.85f,.6f),new GradientColorKey(color*.3f,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});
        burn.color=heat;
        var main=ps.main;main.startColor=new ParticleSystem.MinMaxGradient(new Color(1,1,1),new Color(.82f,.82f,.82f));
        // Already burning when the room appears: without it a fire seen at once was one fresh tongue, a pale egg (guild hall).
        main.loop=true;main.prewarm=true;
        var tongue=Resources.Load<Material>("FlameTongue");
        if(!tongue){burn.enabled=false;main.startColor=Color.white;}
        // Instanced mesh particles take their colour from a shader variant the build leaves out: in Dungeon.exe every
        // tongue drew plain white. Drawn without instancing, the colour rides the mesh as it does in the editor.
        var drawn=ps.GetComponent<ParticleSystemRenderer>();if(drawn)drawn.enableGPUInstancing=false;
        // Each tongue thins as it rises and dies to a point, so a fire is a crown of separate tongues, not one round egg.
        var thin=ps.sizeOverLifetime;thin.enabled=true;
        thin.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.75f),new Keyframe(.2f,1),new Keyframe(1,.15f)));
        if(reuse)return reuse;
        var m=new Material(tongue?tongue:Resources.Load<Material>("ExpeditionUnlit"));
        if(!tongue)m.color=color*3;
        return m;
    }
    void Fire(Vector3 at,int hue)
    {
        var cup=Piece("FireCup",at);
        Box(at+Vector3.up*.69f,new(.94f,1.38f,.94f));
        var source=new GameObject("Embers");source.transform.SetParent(cup.transform,false);
        source.transform.localPosition=Vector3.up*1.58f;
        var lamp=source.AddComponent<Light>();lamp.type=LightType.Point;
        lamp.color=biome.flames[hue];lamp.range=10;lamp.shadowNearPlane=.55f;   // ShadowBudget gives it shadows; its own cup is nearer than that
        LightLife.Skip.Add(lamp);   // these fires flicker here, below, because the royal flames' brightness is read by play
        var ps=source.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.startLifetime=.66f;main.startSpeed=1.43f;main.startSize=.44f;main.maxParticles=40;
        var emission=ps.emission;emission.rateOverTime=34;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.21f;shape.angle=6;
        var render=ps.GetComponent<ParticleSystemRenderer>();
        render.renderMode=ParticleSystemRenderMode.Mesh;
        render.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        main.startSize3D=true;main.startSizeX=.27f;main.startSizeY=.54f;main.startSizeZ=.25f;
        main.startRotation=new ParticleSystem.MinMaxCurve(-.4f,.4f);
        source.transform.localRotation=Quaternion.Euler(-90,0,0);
        var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
        sparks[hue]=Heat(ps,lamp.color,sparks[hue],string.IsNullOrEmpty(biome.architecture) && ThroneHallKit.Live && ThroneHallKit.Live.flame);
        ps.GetComponent<Renderer>().sharedMaterial=sparks[hue];
        // A Forsaken expedition: many ordinary fires are cold. Which ones follows from where they stand, so a fire never relights.
        // Few fires burn even on an ordinary expedition (WorldMood.FireShare): light is something you find.
        float burning=ExpeditionModifiers.Live.lights*WorldMood.FireShare;
        if(hue!=2 && burning<1)
        {
            var p=cup.transform.position;
            float roll=Mathf.Abs(Mathf.Sin(p.x*12.9898f+p.z*78.233f+p.y*37.719f)*43758.5453f)%1;
            if(roll>=burning){Destroy(source);cup.name="Cold FireCup";Cold++;return;}
        }
        if(string.IsNullOrEmpty(biome.architecture))Kindle(lamp,ps);
        ps.Play();fires.Add((lamp,ps,hue));
    }
    // Caches left by a lost party (Lost Expedition modifier).
    public int LostCaches {get;private set;}
    // Fires left unlit by an expedition modifier.
    public int Cold {get;private set;}
    public int AzureSources=>fires.Count(f=>f.hue==2);
    // Every lit brazier with its colour index (0 amber, 1 crimson, 2 azure), for validation.
    public IEnumerable<(Vector3 at,int hue)> Flames=>fires.Where(f=>f.lamp).Select(f=>(f.lamp.transform.position,f.hue));
    // 0 to 1: how far the royal (azure) braziers have flared. The Sovereign raises it when he awakens.
    public static float RoyalSurge;
    public float RoyalLight=>fires.Where(f=>f.hue==2).Select(f=>f.lamp.intensity).DefaultIfEmpty(0).Max();
    static System.Collections.Generic.Dictionary<string,ItemDefinition> supplies;
    static ItemDefinition EarlySupply(string id){supplies??=Resources.LoadAll<ItemDefinition>("Loadout").Where(d=>d && !string.IsNullOrEmpty(d.id)).GroupBy(d=>d.id).ToDictionary(g=>g.Key,g=>g.First());return supplies.TryGetValue(id,out var d)?d:null;}
    // Section 49.1: a long passage may be somebody's ground too (DenRules.Passage decides; the lightest kind, one creature).
    void PassageDen(int w)
    {
        if(!DenRules.Passage(plan,w,out _))return;
        var way=plan.ways[w];var steps=way.steps;
        float half=DenRules.Length(way)*.5f;var at=steps[0];
        for(int j=1;j<steps.Length;j++){float seg=Vector3.Distance(steps[j-1],steps[j]);if(half<=seg || j==steps.Length-1){at=Vector3.Lerp(steps[j-1],steps[j],seg>0?Mathf.Clamp01(half/seg):0);break;}half-=seg;}
        at=transform.TransformPoint(at);
        if(!NavMesh.SamplePosition(at,out var floor,2.5f,NavMesh.AllAreas))return;
        var kind=biome.residents[0];
        var spawner=HuntSpawner.Place(kind.tribe,floor.position,transform);
        spawner.monster=CreatureVariants.Pick(kind,plan.rooms[way.a].depth,plan.day,CreatureVariants.Stream(plan.seed,plan.day,w+9000),false,false,out spawner.leader);
        spawner.name=way.id+" Watch (passage)";spawner.triggerDistance=32;
    }
    void Populate(int i)
    {
        var r=plan.rooms[i];var pos=rooms[i].position;
        if(i==0)
        {
            var sword=Resources.Load<GameObject>("Loadout/WayfarerPickup");
            if(sword)Instantiate(sword,pos+new Vector3(1,.45f,-2),Quaternion.identity,transform);
            // The entrance hall is lit; beyond it a party brings its own light.
            string[] kit={"Torch","Lantern","Glowstone"};
            for(int k=0;k<kit.Length;k++)
                if(Resources.Load<GameObject>("Loadout/"+kit[k]+"Pickup") is GameObject lamp)
                {
                    var placed=Instantiate(lamp,pos+new Vector3(-1-k*.6f,.45f,-2),Quaternion.identity,transform);
                    if(kit[k]=="Glowstone")placed.GetComponent<LootItem>().quantity=3;
                }
            return;
        }
        if(r.azure){if(i==plan.boss){if(biome.boss && biome.boss.tribe==Tribe.Colossus)CreateColossus(rooms[i]);else if(biome.boss && biome.boss.tribe==Tribe.SeaBishop)CreateBishop(rooms[i]);else CreateKing(rooms[i]);}return;}
        var rng=plan.Stream(i+888);
        // The kind by depth, with RR-008 (a new character's first day meets no Brute and every other den past the first rooms is
        // empty) and the early-campaign ramp: DenRules.BaseRank, so the forecast in the trials reads the same rule.
        int rank=DenRules.BaseRank(plan,i,out bool quiet);
        // Section 49.1: the room's size, the party and the band's threat budget settle the kind and the number (DenRules).
        var denPlan=DenRules.Room(plan,i,rank,quiet,biome.residents.Length);rank=Mathf.Clamp(denPlan.rank,0,biome.residents.Length-1);
        // A sunken room keeps its den and its spoils down in the pit; a mezzanine keeps one more piece up on the balcony.
        bool plainBiome=string.IsNullOrEmpty(biome.architecture);
        var kind=plainBiome?KistaRooms.Of(r.form):null;
        float sink=kind!=null?kind.rise-kind.pit:CathedralPlan.Here(plan)?CathedralPlan.Shape(plan,i).middle:0;
        HuntSpawner keep=null;
        if(!quiet){var spawner=keep=HuntSpawner.Place(biome.residents[rank].tribe,pos+Vector3.up*sink,transform);
        spawner.monster=CreatureVariants.Pick(biome.residents[rank],r.depth,plan.day,CreatureVariants.Stream(plan.seed,plan.day,i),DungeonDarkness.IsDark(plan,i),false,out spawner.leader);spawner.name=r.id+" Watch";spawner.triggerDistance=32;spawner.count=Mathf.Max(1,denPlan.count);spawner.maximum=Mathf.Max(spawner.maximum,spawner.count);}
        // Habitat (sections 34, 49.1): what the room is decides who keeps it. Section 51D: and its den stands there to be destroyed.
        if(keep && CathedralPlan.Here(plan))CathedralDens.Settle(this,keep,plan,i,rank,rooms[i]);
        else if(keep)DenRules.Habitat(transform,keep,plan,i,rank,rooms[i],plainBiome,sink!=0);
        int count=r.theme=="Treasury"?3:2,usual=count;
        // Expedition modifiers: more or fewer spoils, and more dens. Their own stream, so the ordinary rolls are unchanged.
        var extra=plan.Stream(i+5150);
        var mods=ExpeditionModifiers.Live;
        if(mods.treasure!=1){float want=count*mods.treasure;count=Mathf.FloorToInt(want)+(extra.NextDouble()<want-Mathf.Floor(want)?1:0);count=Mathf.Clamp(count,1,usual+2);}
        // Spoils beyond the usual sit between the usual ones, where every room form keeps its floor clear; a lost cache takes the next gap.
        float gap=sink!=0?.6f:1.5f;int gaps=0;
        if(mods.creatures>1 && extra.NextDouble()<mods.creatures-1)
        {
            var second=HuntSpawner.Place(biome.residents[Mathf.Max(0,rank-1)].tribe,pos+Vector3.up*sink+rooms[i].right*2.5f,transform);
            second.monster=CreatureVariants.Pick(biome.residents[Mathf.Max(0,rank-1)],r.depth,plan.day,CreatureVariants.Stream(plan.seed,plan.day,i+7000),DungeonDarkness.IsDark(plan,i),false,out second.leader);
            second.name=r.id+" Watch (infested)";second.triggerDistance=32;
        }
        // Lost Expedition: about one cache a night of another party's supplies, a light or a consumable.
        if(mods.caches>0 && i>0 && extra.NextDouble()<mods.caches/7f)
        {
            var kit=GearShop.Stock.Where(d=>d.category==ItemKind.Consumable || d.category==ItemKind.Light).ToList();
            if(kit.Count>0)
            {
                var item=kit[extra.Next(kit.Count)];
                var drop=Instantiate(item.worldPrefab,rooms[i].TransformPoint(sink!=0?new Vector3(gap*(count-usual>=1?1:-1),.4f+sink,2.6f):new Vector3(gap*(count-usual>=1?1:-1),.4f,3.6f)),Quaternion.identity,transform);
                drop.name=r.id+".lost "+item.displayName;
                drop.GetComponent<LootItem>().SetData(item.Create());
                LostCaches++;
            }
        }
        for(int j=0;j<count;j++)
        {
            var roll=j<usual?rng:extra;
            int index=roll.Next(Mathf.Min(3,(int)(r.depth*4)),Mathf.Min(6,3+(int)(r.depth*4)));
            var item=biome.spoils[index];
            var offset=sink!=0?new Vector3(-1.2f+j*1.2f,.4f+sink,2):new Vector3(-3+j*3,.4f,3);
            if(j>=usual)offset=new Vector3((gaps++==0?-1:1)*gap,offset.y,sink!=0?2:3);
            if(r.theme=="Gallery" && j==1)
            {
                offset=new Vector3(4.25f,-3.2f,-1.45f);
                item=biome.spoils[r.depth>.5f?5:2];
            }
            var drop=Instantiate(item.worldPrefab,rooms[i].TransformPoint(offset),Quaternion.identity,transform);
            drop.name=r.id+".loot"+j+" "+item.displayName;
            drop.GetComponent<LootItem>().SetData(item.Create());
        }
        if(KistaRooms.Decked(kind))
        {
            var item=biome.spoils[Mathf.Min(biome.spoils.Length-1,rng.Next(Mathf.Min(3,(int)(r.depth*4)),Mathf.Min(6,3+(int)(r.depth*4)))+1)];
            var drop=Instantiate(item.worldPrefab,rooms[i].TransformPoint(kind.plan=="Terrace"?new Vector3((r.flank==3?-1:1)*(r.width*.5f-1.8f),KistaRooms.Terrace+.4f,r.length*.5f-4.8f):new Vector3((r.flank==3?-1:1)*(r.width*.5f-1.8f),DeckHeight(r.height)+.4f,r.length*.5f-2.5f)),Quaternion.identity,transform);
            drop.name=r.id+".balcony "+item.displayName;
            drop.GetComponent<LootItem>().SetData(item.Create());
        }
        // A Brute's den keeps the room's richest spoil as its hoard (MonsterRage): take it and the Brute comes for you.
        if(keep && biome.residents[rank].tribe==Tribe.Brute)
        {
            LootItem richest=null;
            foreach(Transform t in transform)if(t.name.StartsWith(r.id+".") && t.TryGetComponent<LootItem>(out var l) && (!richest || l.TotalValue>richest.TotalValue))richest=l;
            keep.hoard=richest;
        }
        // Early campaigns (NoviceGrace.Ramping): one room in three past the entrance holds a fallen party's remedy, a
        // bandage most often, an antidote against Scavenger poison or a salve. Its own stream, so nothing else moves.
        if(NoviceGrace.Ramping && i>=2)
        {
            // Spread seeds apart and drop the first draws: neighbouring seeds give near-equal first values.
            var aid=plan.Stream((i+1)*104729+6060);aid.Next();aid.Next();
            if(aid.NextDouble()<NoviceGrace.SupplyChance)
            {
                double pick=aid.NextDouble();
                string id=pick<.6?Professions.Bandage:pick<.85?Professions.Antidote:Professions.Salve;
                if(EarlySupply(id) is ItemDefinition remedy && remedy.worldPrefab)
                {
                    var drop=Instantiate(remedy.worldPrefab,rooms[i].TransformPoint(new Vector3(1.5f,.4f+sink,sink!=0?.5f:-1.5f)),Quaternion.identity,transform);
                    drop.name=r.id+".supply "+remedy.displayName;
                    drop.GetComponent<LootItem>().SetData(remedy.Create());
                }
            }
        }
        // A deep treasury sometimes holds a Skill Shard. Its own roll, after the spoils, so they are unchanged.
        if(r.theme=="Treasury" && r.depth>.45f && rng.NextDouble()<.4 && SkillShards.Pick(rng) is ItemDefinition shard && shard.worldPrefab)
        {
            var drop=Instantiate(shard.worldPrefab,rooms[i].TransformPoint(new Vector3(0,.5f+sink,sink!=0?2.7f:4.4f)),Quaternion.identity,transform);
            drop.name=r.id+".shard "+shard.displayName;
            drop.GetComponent<LootItem>().SetData(shard.Create());
        }
        // The undercroft of a gallery past the outer halls sometimes hides one under the head of its stair. Its own stream, so nothing else moves.
        if(r.theme=="Gallery" && r.depth>.3f)
        {
            var hidden=plan.Stream(i+4242);
            if(hidden.NextDouble()<SkillShards.UndercroftChance && SkillShards.Pick(hidden) is ItemDefinition secret && secret.worldPrefab)
            {
                var drop=Instantiate(secret.worldPrefab,rooms[i].TransformPoint(SkillShards.UndercroftSpot),Quaternion.identity,transform);
                drop.name=r.id+".hidden.shard "+secret.displayName;
                drop.GetComponent<LootItem>().SetData(secret.Create());
            }
        }
    }
    partial void CreateKing(Transform hall);
    // Phase X: a biome whose boss is the Iron Colossus raises it instead (IronColossus.cs).
    partial void CreateColossus(Transform hall);
    // And the Drowned Cathedral's: what sleeps in the High Altar (SeaBishop.cs).
    partial void CreateBishop(Transform hall);
    // Who holds the sealed hall, for its notices, and the colour of its bars.
    public string HallFoe="the King",FallLine="THE LAST SOVEREIGN HAS FALLEN";
    public Color HallTint=new Color(.3f,.7f,1);
    void Update()
    {
        SealHall();
        WayOut();
        if(!player)player=DungeonParty.Local<PlayerAttack>();
        if(!player)return;
        Portal(player.transform.position);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(Debug.isDebugBuild && GameKeys.Down(KeyCode.F11))debug=!debug; // RR-003: development builds only
        if(debug && GameKeys.Down(KeyCode.F12))Dry=!Dry;
#endif
        if(Time.time<tick)return;
        tick=Time.time+.12f;
        Vector3 p=player.transform.position;
        Air(p);
        for(int i=0;i<rooms.Count;i++)
        {
            var r=plan.rooms[i];var pt=rooms[i].InverseTransformPoint(p);
            if(Mathf.Abs(pt.z)<r.length/2 && Mathf.Abs(pt.x)<r.width/2 && pt.y>=-.5f && pt.y<r.height)r.seen=true;
        }
        foreach(var sector in sectors)
        {
            bool off=(sector.root.position-p).sqrMagnitude>110*110;
            if(off?!hidden.Add(sector.root):!hidden.Remove(sector.root))continue;
            foreach(var ren in sector.surfaces)if(ren)ren.forceRenderingOff=off;
        }
        foreach(var f in fires)
        {
            float d=(f.lamp.transform.position-p).sqrMagnitude;
            bool lit=f.hue!=2 || !plan.defeated;
            // Section 24: a fire's light fades in over its last 6 m of reach (27..33 m) instead of popping on at 33 m.
            // The throne hall is seen from one end to the other, so its braziers burn at any distance within it.
            bool great=hallLamps.Contains(f.lamp);float last=great?92:33;
            f.lamp.enabled=d<last*last;
            float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(last,last-6,Mathf.Sqrt(d)));
            float surge=f.hue==2?RoyalSurge:0;
            float z=f.lamp.transform.position.z;
            // An uneven flame: two speeds of noise instead of one even wave, with the same average and reach as before.
            // A dying fire gutters out for a few seconds now and then.
            float gutter=f.hue!=2 && WorldMood.Dying(z)?WorldMood.Outage(Time.time,z):1;
            lit&=gutter>.05f;
            f.lamp.intensity=(lit?(5+1.5f*(Mathf.PerlinNoise(Time.time*6.5f,z)-.5f)+.6f*(Mathf.PerlinNoise(Time.time*17,z+3.1f)-.5f))*(1+1.4f*surge)*gutter:.45f)*(great?ThroneHall.Power:1);
            // The fade is on the light's reach, not its intensity: intensity stays the flame's own state (TorchCheck reads it).
            f.lamp.range=((great?ThroneHall.Reach:10)+5*surge)*Mathf.Max(.02f,reach);
            if(blazes.TryGetValue(f.lamp,out var b) && b.fire){float high=(lit?gutter:.1f)+.5f*surge;b.fire.enabled=d<75*75;Burn(b.fire,f.lamp.color,high);if(b.coals)Burn(b.coals,f.lamp.color,high);}
            if(d<60*60 && lit){if(!f.plume.isPlaying){f.plume.Play();f.plume.Emit(9);}}
            else if(f.plume.isPlaying)f.plume.Stop();
        }
    }
    void OnGUI()
    {
        SealNotice();
        if(debug)GUI.Box(new(15,Screen.height-139,456,30),$"{cue}  {sourceTone} to {listenerTone}  wall {blocked}  F12 dry {Dry}");
        if(debug)GUI.Box(new(15,Screen.height-108,456,70),$"Kista   {plan.seed} / {plan.day}   {rooms.Count} rooms   {plan.ways.Count} links\n{plan.cells.Count} volumes   {plan.rejected} rejected   {Unreachable} unreachable\nThrone {plan.boss}   Active {plan.awake}   Fallen {plan.defeated}");
    }
    void OnDrawGizmos()
    {
        if(!debug)return;
        Gizmos.matrix=transform.localToWorldMatrix;
        foreach(var cell in plan.cells){Gizmos.color=Color.green;Gizmos.DrawWireCube(cell.center,cell.size);}
        foreach(var r in plan.rooms)foreach(var port in r.ports){Gizmos.color=port.link==null?Color.red:Color.cyan;Gizmos.DrawSphere(port.floor,.34f);}
        Gizmos.matrix=Matrix4x4.identity;
    }
    void OnDestroy()
    {
        foreach(var m in generated)Destroy(m);
        // The effect kit shares its inks between places (Fx.Ink, DontSave): the camp's fire already burns with this one while
        // the dungeon is being torn down, and turned to a purple square when it went.
        foreach(var m in sparks)if(m && m.hideFlags!=HideFlags.DontSave)Destroy(m);
        if(Live==this)Live=null;
    }
}
