using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// A prop that breaks apart when a blow lands on it: crates, barrels, urns and jars. The prop is modelled as the pieces
// it breaks into (Art/PhaseVIII/breakables.py), so the burst is the prop itself coming apart, not a swap for rubble.
// The pieces fly from the blow, tumble, rest a moment, then sink into the floor and are gone.
public sealed class Breakable:MonoBehaviour
{
    public static readonly List<Breakable> All=new();
    public static int Broken {get;private set;}
    // "Wood" or "Clay": the sound, the dust and how hard the pieces fly. (A saint of marble has a way of its own: MarbleStatue.)
    public string material="Wood";
    public Mesh[] pieces;
    public Vector3[] at;
    public Quaternion[] turn;
    public Material[] paint;
    [Range(0,1)] public float lootChance=.2f;
    public bool IsBroken {get;private set;}
    public int Spawned {get;private set;}
    public string Dropped {get;private set;}="";
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);

    // Puts a few props along the walls of a dungeon room, by what the room was for: crates and barrels where things were
    // kept or men lived, urns and jars where the dead lie, a stray one elsewhere. Its own random numbers come from the
    // room's id, so the room's own layout is untouched; a prop only goes where the floor is found and nothing stands.
    public static readonly string[] Stores={"Bunks","Dorm","Cells","Cage","Racks","Tables","Counting","Vault","Lair","Hermit","Ruin"};
    public static readonly string[] Graves={"Tombs","Niches","Alcoves","Saints","Slabs","Idol","Seat"};
    public static readonly Dictionary<string,int> Refused=new();
    static void Refuse(string why){Refused.TryGetValue(why,out int n);Refused[why]=n+1;}
    public static int Furnish(Transform room,string id,string dress,float x,float z,float pit)
    {
        uint h=2166136261;foreach(char ch in id+dress)h=(h^ch)*16777619;
        var rng=new System.Random((int)(h&0x7fffffff));
        bool store=System.Array.IndexOf(Stores,dress)>=0,grave=System.Array.IndexOf(Graves,dress)>=0;
        int want=store||grave?2+rng.Next(3):rng.Next(3)==0?1:0;
        if(want==0)return 0;
        string[] kinds=store?new[]{"Crate","Crate","Barrel","Jar"}:grave?new[]{"Urn","Urn","Jar","Jar"}:new[]{"Crate","Barrel","Urn","Jar"};
        // Along the side walls, clear of the middle of each wall and of the ends, where doors are.
        var spots=new List<Vector3>();
        foreach(float s in new[]{-1f,1f})foreach(float e in new[]{-1f,1f})
        {
            spots.Add(new Vector3(s*(x-1.05f),0,e*(z-1.1f)));
            spots.Add(new Vector3(s*(x-1.05f),0,e*(z*.55f)));
            spots.Add(new Vector3(s*(x-1.9f),0,e*(z-1.1f)));
        }
        for(int i=spots.Count-1;i>0;i--){int j=rng.Next(i+1);(spots[i],spots[j])=(spots[j],spots[i]);}
        Physics.SyncTransforms();
        int placed=0;
        foreach(var local in spots)
        {
            if(placed>=want)break;
            var kind=kinds[rng.Next(kinds.Length)];
            var prefab=Resources.Load<GameObject>("Breakables/"+kind);
            if(!prefab)continue;
            var size=prefab.GetComponent<BoxCollider>().size;
            var top=room.TransformPoint(local+Vector3.up*2.2f);
            // Only the dungeon being built is read (RoomClutter.Part): creatures, the player and loose loot do not change a seed.
            if(!RoomClutter.Ground(top,3.4f+pit,out var ground,room.root) || ground.normal.y<.9f){Refuse("no floor");continue;}
            {float y=room.InverseTransformPoint(ground.point).y;if(y>.35f || y<-pit-.3f){Refuse("floor at "+y.ToString("F1"));continue;}}
            var yaw=room.rotation*Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
            var centre=ground.point+Vector3.up*(size.y*.5f+.03f);
            var crowd=System.Array.FindAll(Physics.OverlapBox(centre,new Vector3(size.x*.5f+.08f,size.y*.5f,size.z*.5f+.08f),yaw,~0,QueryTriggerInteraction.Ignore),c=>RoomClutter.Part(c,room.root));
            if(crowd.Length>0){Refuse("crowded by "+crowd[0].name+" "+crowd[0].GetType().Name);continue;}
            var o=Object.Instantiate(prefab,ground.point,yaw,room);
            o.name=kind;placed++;
            Physics.SyncTransforms();
        }
        return placed;
    }
    // Called for any collider a blow lands on. True when that collider belonged to an unbroken prop, which is now broken.
    public static bool Strike(Collider other,Vector3 point,Vector3 push,bool heavy)
    {
        var prop=other?other.GetComponentInParent<Breakable>():null;
        if(!prop || prop.IsBroken)return false;
        prop.Break(point,push,heavy?1.45f:1);
        return true;
    }

    // A swing breaks what stands in front of it within its reach, however low: a pot at the feet breaks as surely as a
    // crate at the waist. True when something broke.
    public static bool Sweep(Transform who,float range,bool heavy)
    {
        bool any=false;
        var fwd=Vector3.ProjectOnPlane(who.forward,Vector3.up).normalized;
        for(int i=All.Count-1;i>=0;i--)
        {
            var prop=All[i];
            if(!prop || prop.IsBroken || !prop.TryGetComponent<Collider>(out var hull) || !hull.enabled)continue;
            var near=hull.ClosestPoint(who.position+Vector3.up*.6f);
            var flat=Vector3.ProjectOnPlane(near-who.position,Vector3.up);
            if(flat.magnitude>range+.35f || near.y>who.position.y+1.9f || near.y<who.position.y-.8f)continue;
            if(flat.sqrMagnitude>.0001f && Vector3.Angle(flat,fwd)>55)continue;
            prop.Break(near,fwd,heavy?1.45f:1);any=true;
        }
        return any;
    }
    public void Break(Vector3 point,Vector3 push,float force=1)
    {
        if(IsBroken)return;
        // Marble takes more than one blow, and comes down in its own way.
        if(TryGetComponent<MarbleStatue>(out var saint))
        {
            if(!saint.Give(point,push,force))return;
            IsBroken=true;Broken++;Spawned=saint.bits.Count;saint.Fall(point,push,force);return;
        }
        IsBroken=true;Broken++;
        foreach(var r in GetComponents<Renderer>())r.enabled=false;
        foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
        if(TryGetComponent<NavMeshObstacle>(out var block))block.enabled=false;
        bool clay=material=="Clay";
        var centre=transform.TransformPoint(Vector3.up*Size.y*.5f);
        push=Vector3.ProjectOnPlane(push,Vector3.up).normalized;
        var players=FindObjectsByType<CharacterController>(FindObjectsInactive.Exclude);
        for(int i=0;i<pieces.Length;i++)
        {
            var o=new GameObject(name+" piece");
            o.layer=2;
            o.transform.SetPositionAndRotation(transform.TransformPoint(at[i]),transform.rotation*turn[i]);
            o.transform.localScale=transform.lossyScale;
            o.AddComponent<MeshFilter>().sharedMesh=pieces[i];
            o.AddComponent<MeshRenderer>().sharedMaterial=paint[i];
            var box=o.AddComponent<BoxCollider>();
            var size=pieces[i].bounds.size;
            box.center=pieces[i].bounds.center;box.size=Vector3.Max(size,Vector3.one*.025f);
            foreach(var p in players)Physics.IgnoreCollision(box,p);
            var body=o.AddComponent<Rigidbody>();
            body.mass=Mathf.Clamp(size.x*size.y*size.z*(clay?900:500),.05f,3);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            // Out from the middle, on along the blow, a little up; pieces near the blow go fastest.
            var from=o.transform.position-centre;
            float near=Mathf.Lerp(1.4f,.6f,Mathf.Clamp01(Vector3.Distance(o.transform.position,point)/.9f));
            var fly=(Vector3.ProjectOnPlane(from,Vector3.up).normalized*(clay?1.1f:.8f)+push*1.4f+Vector3.up*(clay?1.3f:1.1f))*force*near;
            body.linearVelocity=fly+Random.insideUnitSphere*.35f;
            body.angularVelocity=Random.insideUnitSphere*(clay?14:9);
            o.AddComponent<Debris>();
        }
        Spawned=pieces.Length;
        AudioCuePlayer.Play(clay?"ClayBreak":"WoodBreak",centre,Bus.Combat,.8f,false,30);
        if(!FxWorks.Broke(name,centre,clay,push))HuntCue.Burst(centre,clay?new Color(.78f,.52f,.38f):new Color(.62f,.46f,.32f),clay?14:10,Vector3.up);
        Stimulus.Emit(centre,transform,NoiseKind.Drop,40);
        if(Random.value<lootChance)Drop(centre,push);
        // Gone from the room for good: its own renderer and hull cannot be switched back on by anything that shows the room.
        gameObject.SetActive(false);
    }
    // A small find inside: a few arrows, a torch, a lump of ore.
    static readonly string[] finds={"Arrow","Arrow","Torch","Ore"};
    void Drop(Vector3 centre,Vector3 push)
    {
        var item=Resources.Load<ItemDefinition>("Loadout/"+finds[Random.Range(0,finds.Length)]);
        if(!item || !item.worldPrefab)return;
        var piece=Instantiate(item.worldPrefab,centre+Vector3.up*.15f,Random.rotation);
        piece.name=item.id+" (found)";
        if(piece.TryGetComponent<LootItem>(out var loot))loot.SetData(item.Create());
        if(piece.TryGetComponent<Rigidbody>(out var rb))rb.linearVelocity=push*.8f+Vector3.up*2.2f;
        Dropped=item.id;
    }
    public Vector3 Size=>TryGetComponent<BoxCollider>(out var b)?b.size:Vector3.one*.8f;
}

// One broken piece: it tumbles, settles, then sinks out of sight. The oldest go early when there are too many.
public sealed class Debris:MonoBehaviour
{
    public static readonly List<Debris> Live=new();
    public const int Limit=180;
    const float Rest=2.6f,Sink=.9f;
    float born,sinkFrom=-1;Vector3 scale;
    void OnEnable(){Live.Add(this);born=Time.time+Random.Range(0,.6f);scale=transform.localScale;
        while(Live.Count>Limit){var old=Live[0];Live.RemoveAt(0);if(old)Destroy(old.gameObject);}}
    void OnDisable()=>Live.Remove(this);
    void Update()
    {
        float age=Time.time-born;
        if(age<Rest)return;
        if(sinkFrom<0)
        {
            sinkFrom=Time.time;
            if(TryGetComponent<Rigidbody>(out var rb))Destroy(rb);
            ColliderStrip.Strip(gameObject);
        }
        float u=(Time.time-sinkFrom)/Sink;
        if(u>=1){Destroy(gameObject);return;}
        transform.position+=Vector3.down*Time.deltaTime*.25f;
        transform.localScale=scale*(1-u*u);
    }
}
