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
    // "Wood" or "Clay": the sound, the dust and how hard the pieces fly.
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
        HuntCue.Burst(centre,clay?new Color(.78f,.52f,.38f):new Color(.62f,.46f,.32f),clay?14:10,Vector3.up);
        Stimulus.Emit(centre,transform,NoiseKind.Drop,40);
        if(Random.value<lootChance)Drop(centre,push);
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
            if(TryGetComponent<Collider>(out var c))Destroy(c);
        }
        float u=(Time.time-sinkFrom)/Sink;
        if(u>=1){Destroy(gameObject);return;}
        transform.position+=Vector3.down*Time.deltaTime*.25f;
        transform.localScale=scale*(1-u*u);
    }
}
