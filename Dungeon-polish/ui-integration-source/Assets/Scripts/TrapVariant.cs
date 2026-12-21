using System.Collections.Generic;
using UnityEngine;

// Section 41's additional variants share this: data (TrapVariantData), a payload event that strikes each body once,
// explicit repeat and re-arm timing, disarm points (TrapHandle) worked with the established held E and assisted by an
// attribute, pressure-plate triggers that weigh what stands on them, spells that can dispel or set them off, and the
// ledger state every trap keeps. Each kind builds its own parts (Shape), its payload and its counters.
//
// Prefab variants (section 39): a kind with self-contained parts can be saved as a prefab variant of
// Resources/Traps/Prefabs/TrapBase (TrapPrefabs.Build in the editor). Spawn uses the prefab when there is one, and
// builds the parts in code otherwise; either way the same component runs.
public abstract class TrapVariant : TrapMechanism
{
    public TrapVariantData data;
    // Parts already built (true in a prefab), so Spawn does not build them twice.
    public bool built;
    public int Events {get;protected set;}
    public int Volleys {get;protected set;}
    protected readonly HashSet<Health> struck=new();
    protected readonly Collider[] near=new Collider[48];
    protected float rearmAt=-1;
    // Section 41: what the trap shows (named parts "Clue ..."), for tests and for the readability check.
    public readonly List<Renderer> clues=new();

    public static T Spawn<T>(Transform parent,string id,string tile,Vector3 at,Quaternion facing,int seed,string owner="",System.Action<T> setup=null) where T:TrapVariant
    {
        GameObject go=null;
        var probe=new GameObject("probe").AddComponent<T>();setup?.Invoke(probe);string kind=probe.Kind;DestroyImmediate(probe.gameObject);
        var prefab=Resources.Load<GameObject>("Traps/Prefabs/"+kind);
        if(prefab && prefab.GetComponent<T>())go=Instantiate(prefab);
        if(!go)go=new GameObject();
        go.name=id;
        go.transform.SetParent(parent,true);go.transform.SetPositionAndRotation(at,facing);
        if(!go.TryGetComponent<Unity.AI.Navigation.NavMeshModifier>(out var mod))mod=go.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
        mod.ignoreFromBuild=true;
        if(!go.TryGetComponent<T>(out var t))t=go.AddComponent<T>();
        t.id=id;t.tile=tile;t.seed=seed;t.owner=owner??"";
        foreach(var hd in go.GetComponentsInChildren<TrapHandle>(true)){hd.trap=t;hd.id=id+"."+hd.role;}
        setup?.Invoke(t);
        t.data=TrapVariantData.For(t.Kind);t.Charges=Mathf.Max(1,t.data.charges);
        var rng=new System.Random(seed);
        if(!t.built)t.Shape(rng);
        t.built=true;
        t.Site(rng);
        // Pressure flagstones sit on the floor where they are, even on a slight grade.
        foreach(var c in t.GetComponentsInChildren<Transform>(true))
            if(c.name.StartsWith("Plate") && TrapAnchors.Support(c.position,out float fy,.3f,.3f) && Mathf.Abs(fy-c.position.y)>.003f)c.position=new Vector3(c.position.x,fy,c.position.z);
        t.clues.Clear();
        foreach(var r in t.GetComponentsInChildren<Renderer>(true))if(r.name.StartsWith("Clue"))t.clues.Add(r);
        t.Recall();
        // Taken up into a pack (R51D.3): the ruins built again do not put it back.
        if(TrapLedger.Removed(id,"taken"))go.SetActive(false);
        return t;
    }
    // Self-contained parts (a prefab can hold them).
    public abstract void Shape(System.Random rng);
    // Parts that depend on the site (spans, heights, paths). Run after Shape every time.
    protected virtual void Site(System.Random rng){}
    protected virtual bool Unlimited=>data && data.charges==0;

    // ---- Firing ---------------------------------------------------------------------------------------------------
    protected bool Fire(string by)
    {
        if(!Host || !Live)return false;
        Fired++;Events++;struck.Clear();
        if(!Unlimited)Charges=Mathf.Max(0,Charges-1);
        Set(TrapState.Triggered,by);
        rearmAt=data.rearm>=0 && (Unlimited || Charges>0)?Time.time+data.rearm:-1;
        Payload(by);
        return true;
    }
    protected abstract void Payload(string by);
    protected virtual void Rearmed(){}
    protected virtual void Update()
    {
        if(rearmAt>=0 && Time.time>=rearmAt && State==TrapState.Triggered){rearmAt=-1;Rearmed();Set(TrapState.Reset,"timer");}
    }
    // One blow per body per event, through the shared trap damage (never a player's).
    protected bool Hit(Health h,Vector3 at,float scale=1)
    {
        if(!h || h.IsDead || Boss(h) || !struck.Add(h))return false;
        int amount=Mathf.RoundToInt(data.damage*scale);
        if(amount>0)TrapDamage.Deal(h,amount,this,at,.6f,0);
        if(data.applies && !h.IsDead)StatusBearer.Apply(h,data.status,data.statusScale);
        return true;
    }
    // The living bodies in a box (each once however many colliders it has).
    protected readonly List<Health> found=new();
    protected List<Health> Bodies(Vector3 centre,Vector3 half,Quaternion rot)
    {
        found.Clear();
        int n=Physics.OverlapBoxNonAlloc(centre,half,near,rot,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++){var h=near[i].GetComponentInParent<Health>();if(h && !h.IsDead && !found.Contains(h))found.Add(h);}
        return found;
    }
    // Weight standing on a plate: bodies with their feet on it that do not know the trap, and loose things lying on it.
    protected float Load(Transform plate,Vector2 half,out string heaviest)
    {
        heaviest="";float total=0,most=0;
        int n=Physics.OverlapBoxNonAlloc(plate.position+plate.up*.6f,new Vector3(half.x,.65f,half.y),near,plate.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        var seen=new HashSet<Component>();
        for(int i=0;i<n;i++)
        {
            if(near[i].transform.IsChildOf(transform))continue;
            var h=near[i].GetComponentInParent<Health>();
            Component body=h?h:near[i].GetComponentInParent<LootItem>();
            if(!body || !seen.Add(body))continue;
            float w;
            if(h)
            {
                if(h.IsDead || Boss(h) || TrapWeight.Feet(h)-plate.position.y>.3f)continue;
                if(h.TryGetComponent<MonsterBrain>(out var m) && Knows(m))continue;
                w=TrapWeight.Of(h);
            }
            else{var item=(LootItem)body;if(item.Claimed || item.transform.position.y-plate.position.y>.6f)continue;w=TrapWeight.Of(item);}
            total+=w;if(w>most){most=w;heaviest=TrapWeight.Name(body);}
        }
        return total;
    }
    // A pressure flagstone: a slab standing a finger's width proud of the floor, with a dark gap round it (the clue).
    protected Transform Plate(Transform parent,Vector3 local,Vector2 half,string name="Plate")
    {
        var root=new GameObject(name).transform;root.SetParent(parent,false);root.localPosition=local;
        Part(root,PrimitiveType.Cube,new Vector3(0,.004f,0),new Vector3(half.x*2+.06f,.008f,half.y*2+.06f),"Night").name="Clue gap";
        Part(root,PrimitiveType.Cube,new Vector3(0,.012f,0),new Vector3(half.x*2,.024f,half.y*2),"Slate").name="Clue proud slab";
        return root;
    }
    protected void Sink(Transform plate,bool down)
    {
        if(!plate)return;
        foreach(Transform c in plate)if(c.name=="Clue proud slab")c.localPosition=new Vector3(0,down?.002f:.012f,0);
    }

    // ---- Disarm points ----------------------------------------------------------------------------------------------
    protected TrapHandle Handle(Transform parent,Vector3 local,string role,string title,float range=2.2f)
    {
        var o=new GameObject("Handle "+role).transform;o.SetParent(parent,false);o.localPosition=local;
        var h=o.gameObject.AddComponent<TrapHandle>();
        h.trap=this;h.role=role;h.title=title;h.range=range;h.id=id+"."+role;
        if(!h.TryGetComponent<Collider>(out _)){var c=o.gameObject.AddComponent<SphereCollider>();c.isTrigger=true;c.radius=.35f;}
        return h;
    }
    // Sapper (R41.9): 15% quicker per rank.
    public virtual float HoldFor(TrapHandle h)=>data.hold/CharacterStats.AttackSpeed(CharacterStats.Points(data.skill))/(1+.15f*ThiefArts.Rank("sapper"));
    public virtual string Verb(TrapHandle h,PlayerAttack who)=>h.title;
    public virtual bool Workable(TrapHandle h,PlayerAttack who,out string why){why="";return State!=TrapState.Destroyed;}
    public abstract void Work(TrapHandle h,PlayerAttack who);
    // Which side of a line (through the trap, along its local x) a point is on: + is the trap's forward side.
    protected float Side(Vector3 world)=>Vector3.Dot(world-transform.position,transform.forward);

    // ---- Swings and spells ------------------------------------------------------------------------------------------
    bool swung;
    // True once per player swing that reaches the point; heavy for a heavy attack.
    protected bool Struck(Vector3 point,out bool heavy,out PlayerAttack who)
    {
        heavy=false;
        if(!Swinging(out who,out float reach,out heavy)){swung=false;return false;}
        if(swung || !Reaches(who,point,reach))return false;
        swung=true;Learn();
        return true;
    }
    protected override void OnEnable(){base.OnEnable();AbilityMastery.Cast+=OnCast;}
    protected override void OnDisable(){base.OnDisable();AbilityMastery.Cast-=OnCast;}
    void OnCast(AbilityDefinition a,Vector3 at){if(a!=null && Host)Spell(a,at);}
    protected virtual void Spell(AbilityDefinition a,Vector3 at){}
    protected static bool Purifying(AbilityDefinition a)=>a!=null && (a.id=="purification" || a.id=="consecration" || a.id=="divine_light");
    protected static bool Fiery(AbilityDefinition a)=>a!=null && a.id!=null && (a.id.Contains("fire") || a.id.Contains("flame") || a.id.Contains("ember") || a.id.Contains("inferno"));

    // ---- Repair and saved state -------------------------------------------------------------------------------------
    // Players may re-arm what their hands can (a jaw set, a valve opened, holes cleared); spent mechanisms need the
    // group that keeps them (section 48).
    protected virtual bool PlayerMayRepair=>false;
    public override bool Repair(string by,out string why)
    {
        why="";
        if(State==TrapState.Destroyed){why="it is broken";return false;}
        if(by=="player" && !PlayerMayRepair && State!=TrapState.Disabled){why="it needs the hands and stores of the group that keeps it";return false;}
        // A trap disabled by hand keeps what it had left when it is made live again; a restock fills it.
        if(State!=TrapState.Disabled || Charges<=0 && !Unlimited)Charges=Mathf.Max(1,data.charges);
        rearmAt=-1;
        Rearmed();
        Set(TrapState.Reset,by);
        return true;
    }
    protected void Disable(string by){rearmAt=-1;Set(TrapState.Disabled,by);Learn();}
    protected void Break(string by){rearmAt=-1;Set(TrapState.Destroyed,by);Learn();}
    protected override void Restored(TrapState saved){Pose(saved);}
    // Put the parts where the saved state leaves them (no sound, no damage).
    protected virtual void Pose(TrapState s){}
    protected static void Moving(GameObject o){var b=o.AddComponent<Rigidbody>();b.isKinematic=true;}
}
