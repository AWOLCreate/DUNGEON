using System.Collections.Generic;
using UnityEngine;

// Section 40: a cord stretched low across a passage between two pegs driven into the walls.
//   Trigger      the line itself: a body whose feet cross it below the cord (walking, running, from either side), a thing
//                thrown or dropped across it, or a weapon that strikes it.
//   Connection   from the tensioned peg a cord runs up the wall and along the roof to the mechanism (readable from below).
//   Mechanism    a slatted rack under the roof that tips when the cord goes; or, on an alarm line, tins and bones that rattle.
//   Payload      the rack's stones fall (real rigidbodies, each body struck once per release), or the rattle carries far.
//   Evidence     the cord is iron-grey and polished: it catches light only from some angles. Pegs, scuffed stone below them.
//   Disarm       unhook the cord at its slack peg (always safe); cut it at the tensioned peg and it releases, unless a deft
//                hand (Dexterity) eases it off; step or jump over it; trip it from a distance with a swing or a thrown thing.
//   Reset        a disabled cord can be hooked back (by anyone, the player included); a spent rack can be restocked by the
//                group that owns it (section 48). A torn-out peg cannot.
public sealed class Tripwire : TrapMechanism
{
    public enum Payload { Alarm, Deadfall }
    public override string Kind=>"tripwire";
    public Payload payload=Payload.Deadfall;
    public Vector3 a,b;
    public bool tensionAtB=true;
    // Feet this far above the cord clear it.
    [Min(0)] public float clearance=.12f;
    [Min(0)] public float creak=.35f;
    public int damage=18;
    [Min(0)] public float alarmLoudness=90;
    // Dexterity at which a tensioned cord can be eased off without releasing it. The slack peg never needs it.
    public static int EaseDexterity{get=>TrapTuning.Live.easeDexterity;set=>TrapTuning.Live.easeDexterity=value;}
    public float WireY=>(a.y+b.y)*.5f;
    public Vector3 Mid=>(a+b)*.5f;
    public Vector3 Along=>Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;
    public Vector3 Normal=>Vector3.Cross(Vector3.up,Along);
    public float Length=>Vector3.Distance(a,b);
    public Vector3 Drop {get;private set;}
    public int Trips {get;private set;}
    public string TrippedBy {get;private set;}="";
    public int Released {get;private set;}
    public Transform wire,rack;
    public TripwireAnchor anchorA,anchorB;
    public TripwireAnchor Tensioned=>tensionAtB?anchorB:anchorA;
    public TripwireAnchor Slack=>tensionAtB?anchorA:anchorB;
    public readonly List<DeadfallStone> stones=new();
    readonly Dictionary<Component,(float side,float feet)> track=new();
    readonly HashSet<Health> struck=new();
    readonly Collider[] near=new Collider[48];
    readonly HashSet<Component> seen=new();
    float releaseAt=-1,ceiling;
    int stonesLeft;
    static Material glint;

    // The cord's own material: dark iron, polished, so it shows only where a light's reflection lines up with the eye.
    public static Material Glint()
    {
        if(glint)return glint;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        glint=new Material(shader?shader:Shader.Find("Standard")){name="TripwireGlint"};
        glint.SetColor("_BaseColor",new Color(.16f,.16f,.17f));glint.color=new Color(.16f,.16f,.17f);
        glint.SetFloat("_Metallic",1);glint.SetFloat("_Smoothness",.93f);
        return glint;
    }
    static Transform Rod(Transform parent,string name,Vector3 from,Vector3 to,float thick,string material)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);o.name=name;
        Object.DestroyImmediate(o.GetComponent<Collider>());
        o.transform.SetParent(parent,true);
        Lay(o.transform,from,to,thick);
        var m=material=="glint"?Glint():Hunt(material);if(m)o.GetComponent<Renderer>().sharedMaterial=m;
        return o.transform;
    }
    static void Lay(Transform rod,Vector3 from,Vector3 to,float thick)
    {
        var d=to-from;
        rod.position=(from+to)*.5f;
        rod.rotation=d.sqrMagnitude>1e-6f?Quaternion.FromToRotation(Vector3.up,d.normalized):Quaternion.identity;
        rod.localScale=new Vector3(thick,d.magnitude*.5f,thick);
    }
    // a and b: where the cord meets each wall, at cord height. ceilingY: the underside of the roof above.
    public static Tripwire Make(Transform parent,string id,string tile,Vector3 a,Vector3 b,float ceilingY,Payload payload,bool tensionAtB,int seed,string owner="")
    {
        var root=new GameObject(id).transform;
        root.SetParent(parent,true);root.position=(a+b)*.5f;
        root.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        var t=root.gameObject.AddComponent<Tripwire>();
        t.id=id;t.tile=tile;t.a=a;t.b=b;t.payload=payload;t.tensionAtB=tensionAtB;t.seed=seed;t.owner=owner??"";t.ceiling=ceilingY;
        var rng=new System.Random(seed);
        t.wire=Rod(root,"Cord",a,b,.011f,"glint");
        // Pegs: a short iron spike with a ring, driven into each wall; the cord's end is wrapped round it.
        TripwireAnchor Peg(Vector3 at,Vector3 outward,bool tensioned,string name)
        {
            var peg=new GameObject(name).transform;peg.SetParent(root,true);peg.position=at;
            peg.rotation=Quaternion.LookRotation(outward,Vector3.up);
            Part(peg,PrimitiveType.Cylinder,new Vector3(0,0,-.05f),new Vector3(.035f,.08f,.035f),"Graphite",false,new Vector3(90,0,0));
            Part(peg,PrimitiveType.Cylinder,new Vector3(0,0,.03f),new Vector3(.07f,.008f,.07f),"Graphite",false,new Vector3(90,0,0));
            Part(peg,PrimitiveType.Cylinder,new Vector3(0,0,.01f),new Vector3(.045f,.025f,.045f),"Bark",false,new Vector3(90,0,0));
            // Worn stone under the peg where the line was set and tested.
            Part(peg,PrimitiveType.Cube,new Vector3(0,-at.y+WireFloor(at)+.004f,-.18f),new Vector3(.3f+(float)rng.NextDouble()*.2f,.004f,.22f),"Chalk",false,new Vector3(0,(float)rng.NextDouble()*30-15,0));
            var hold=peg.gameObject.AddComponent<BoxCollider>();hold.size=new Vector3(.2f,.2f,.2f);hold.center=new Vector3(0,0,-.02f);
            var anchor=peg.gameObject.AddComponent<TripwireAnchor>();
            anchor.wire=t;anchor.tensioned=tensioned;anchor.id=id+(tensioned?".tension":".slack");anchor.title="cord";anchor.range=2.4f;
            return anchor;
        }
        var along=(b-a).normalized;
        t.anchorA=Peg(a,-along,!tensionAtB,"Peg A");
        t.anchorB=Peg(b,along,tensionAtB,"Peg B");
        var tension=tensionAtB?b:a;
        float side=rng.Next(2)==0?1:-1;
        t.Drop=t.Mid+t.Normal*side*.9f;
        if(payload==Payload.Deadfall)
        {
            // The rack: two slats and a crossbar under the roof, six stones on it, the cord up the wall and along the roof.
            var top=new Vector3(tension.x,ceilingY-.2f,tension.z);
            Rod(root,"Line up",tension,top,.012f,"Bark");
            var over=new Vector3(t.Drop.x,ceilingY-.2f,t.Drop.z);
            Rod(root,"Line over",top,over,.012f,"Bark");
            t.rack=new GameObject("Rack").transform;t.rack.SetParent(root,true);
            t.rack.SetPositionAndRotation(new Vector3(t.Drop.x,ceilingY-.42f,t.Drop.z),Quaternion.LookRotation(t.Normal,Vector3.up));
            foreach(int s in new[]{-1,1})Part(t.rack,PrimitiveType.Cube,new Vector3(s*.55f,0,0),new Vector3(.08f,.06f,1.3f),"Bark");
            Part(t.rack,PrimitiveType.Cube,new Vector3(0,-.02f,0),new Vector3(1.25f,.05f,.1f),"Bark");
            Rod(root,"Hanger",over,t.rack.position,.01f,"Bark");
            t.Stock(rng);
        }
        else
        {
            // An alarm line: tins and a jawbone on the slack peg that rattle when the cord jerks. They hang in plain sight.
            var slack=tensionAtB?a:b;
            for(int k=0;k<3;k++)
            {
                var hang=slack+Vector3.up*(.25f+k*.13f)-along*.06f*(tensionAtB?-1:1)+t.Normal*((k-1)*.09f);
                Rod(root,"Tie",slack+Vector3.up*.55f,hang+Vector3.up*.05f,.006f,"Bark");
                Part(root,PrimitiveType.Cylinder,root.InverseTransformPoint(hang),new Vector3(.07f,.05f,.07f),k==1?"Chalk":"Tin");
            }
        }
        t.Recall();
        return t;
    }
    static float WireFloor(Vector3 at)=>Physics.Raycast(at+Vector3.up*.3f,Vector3.down,out var hit,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?hit.point.y:at.y-.22f;
    void Stock(System.Random rng)
    {
        foreach(var s in stones)if(s)Destroy(s.gameObject);
        stones.Clear();
        for(int k=0;k<6;k++)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name="Stone";
            o.transform.SetParent(transform,true);
            float r=.36f+(float)rng.NextDouble()*.16f;
            o.transform.localScale=new Vector3(r,r*.8f,r);
            o.transform.position=rack.TransformPoint(new Vector3((k%3-1)*.36f,.2f,(k/3-.5f)*.5f));
            var m=Hunt(k%2==0?"Masonry":"Slate");if(m)o.GetComponent<Renderer>().sharedMaterial=m;
            var body=o.AddComponent<Rigidbody>();body.isKinematic=true;body.mass=40;
            o.GetComponent<Collider>().enabled=false;
            var stone=o.AddComponent<DeadfallStone>();stone.trap=this;
            stones.Add(stone);
        }
    }
    // ---- What can set it off -----------------------------------------------------------------------------------------
    float Side(Vector3 p)=>Vector3.Dot(Vector3.ProjectOnPlane(p-a,Vector3.up),Normal);
    float Param(Vector3 p)=>Vector3.Dot(Vector3.ProjectOnPlane(p-a,Vector3.up),Along)/Mathf.Max(.01f,Vector3.ProjectOnPlane(b-a,Vector3.up).magnitude);
    void Update()
    {
        if(releaseAt>=0 && Time.time>=releaseAt){releaseAt=-1;Release();}
        if(!Host || !Live)return;
        // Bodies and loose things near the line: where they stand against it now and a moment ago.
        var centre=Mid+Vector3.up*1.1f;
        var half=new Vector3(Length*.5f+.6f,1.6f,2.6f);
        int n=Physics.OverlapBoxNonAlloc(centre,half,near,Quaternion.LookRotation(Normal,Vector3.up),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        seen.Clear();
        for(int i=0;i<n && Live;i++)
        {
            var h=near[i].GetComponentInParent<Health>();
            Component body=h && !h.IsDead?h:near[i].GetComponentInParent<LootItem>();
            if(!body || !seen.Add(body))continue;
            if(body is LootItem item && item.Claimed)continue;
            Vector3 pos=body.transform.position;
            float s=Side(pos),feet=TrapWeight.Feet(body);
            if(track.TryGetValue(body,out var was) && Mathf.Sign(was.side)!=Mathf.Sign(s) && Mathf.Abs(was.side)<1.6f && Mathf.Abs(s)<1.6f)
            {
                float u=Param(pos);
                float low=Mathf.Min(was.feet,feet)-WireY;
                bool knows=Boss(body) || body.TryGetComponent<MonsterBrain>(out var m) && Knows(m);
                if(u>-.05f && u<1.05f && low<clearance && !knows)Trip(TrapWeight.Name(body));
            }
            track[body]=(s,feet);
        }
        if(track.Count>32)track.Clear();
        if(!Live)return;
        // A swing that meets the cord, or a heavy one into a peg.
        if(Swinging(out var who,out float reach,out bool heavy))
        {
            var chest=who.transform.position+Vector3.up*.9f;
            var on=a+Vector3.Project(chest-a,b-a);
            float u=Vector3.Dot(on-a,b-a)/(b-a).sqrMagnitude;
            if(u>=0 && u<=1 && Reaches(who,on,reach) && Mathf.Abs(Side(who.transform.position))>.3f){Learn();Trip("strike");}
            else if(heavy && Reaches(who,Tensioned.transform.position,reach)){Learn();Trip("strike");}
            else if(heavy && Reaches(who,Slack.transform.position,reach)){Learn();Set(TrapState.Destroyed,"strike");Slacken(true);AudioCuePlayer.Play("Metal",Slack.transform.position,Bus.Environment,.5f);}
        }
    }
    public void Trip(string by)
    {
        if(!Host || !Live)return;
        Trips++;Fired++;Charges=0;TrippedBy=by;
        Set(TrapState.Triggered,by);
        Slacken(false);
        var at=Tensioned.transform.position;
        Stimulus.Emit(at,transform,NoiseKind.Mechanism,payload==Payload.Alarm?alarmLoudness:55,payload==Payload.Alarm?1.2f:.4f);
        if(payload==Payload.Alarm)
        {
            AudioCuePlayer.Play("Coin",Slack.transform.position,Bus.Environment,.7f);
            AudioCuePlayer.Play("Bone",Slack.transform.position,Bus.Environment,.5f);
        }
        else
        {
            AudioCuePlayer.Play("Release",at,Bus.Environment,.6f);
            AudioCuePlayer.Play("Groan",rack?rack.position:at,Bus.Environment,.55f);
            releaseAt=Time.time+creak;
        }
    }
    // The rack tips and its stones fall where they will.
    void Release()
    {
        if(payload!=Payload.Deadfall || !rack)return;
        Released++;struck.Clear();
        rack.localRotation*=Quaternion.Euler(0,0,38);
        var rng=new System.Random(seed+Released);
        stonesLeft=0;
        foreach(var s in stones)
        {
            if(!s)continue;
            var body=s.GetComponent<Rigidbody>();
            s.GetComponent<Collider>().enabled=true;
            body.isKinematic=false;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity=new Vector3((float)rng.NextDouble()-.5f,-.5f,(float)rng.NextDouble()-.5f);
            body.angularVelocity=Random.insideUnitSphere*3;
            s.Fall();stonesLeft++;
        }
        HuntCue.Burst(rack.position,new Color(.55f,.52f,.47f),12,Vector3.down);
        AudioCuePlayer.Play("Dust",rack.position,Bus.Environment,.5f);
    }
    // One stone found a body: each body is struck once per release, however many stones meet it.
    internal void Struck(Health h,Vector3 point)
    {
        if(!h || h.IsDead || !struck.Add(h))return;
        AudioCuePlayer.Play("Thud",point,Bus.Combat,.6f);
        TrapDamage.Deal(h,damage,this,point,.8f,1.5f);
    }
    internal void Landed(Vector3 point){AudioCuePlayer.Play("Heavy",point,Bus.Environment,.5f);Stimulus.Emit(point,transform,NoiseKind.Landing,60);}
    // The cord after it is gone: on the floor where it fell, or coiled away at the peg.
    void Slacken(bool torn)
    {
        if(!wire)return;
        float f=WireFloor(Mid)+.012f;
        if(State==TrapState.Disabled){wire.gameObject.SetActive(false);return;}
        wire.gameObject.SetActive(true);
        Lay(wire,new Vector3(a.x,f,a.z)+Normal*.12f,new Vector3(b.x,f,b.z)-Normal*.08f,.011f);
        if(torn && Slack)foreach(var r in Slack.GetComponentsInChildren<Renderer>())r.enabled=false;
    }
    void Taut(){if(!wire)return;wire.gameObject.SetActive(true);Lay(wire,a,b,.011f);}
    // ---- The hand at a peg -------------------------------------------------------------------------------------------
    public static int Dexterity(PlayerAttack who)=>CharacterStats.Points(CharacterStats.Attribute.Dexterity);
    public bool Eases(PlayerAttack who)=>Dexterity(who)>=EaseDexterity;
    public string Verb(TripwireAnchor peg,PlayerAttack who)
    {
        if(State==TrapState.Disabled)return "Hook the cord back";
        if(!Live)return "";
        if(!peg.tensioned)return "Unhook the cord";
        return Eases(who)?"Ease the cord off its peg":"Cut the cord";
    }
    public bool Workable=>Live || State==TrapState.Disabled;
    public void Worked(TripwireAnchor peg,PlayerAttack who)
    {
        if(!Host)return;
        Learn();
        if(State==TrapState.Disabled){Repair("player",out _);return;}
        if(!Live)return;
        if(peg.tensioned && !Eases(who)){Trip("cut");return;}
        Set(TrapState.Disabled,"player");
        Slacken(false);
        AudioCuePlayer.Play("Latch",peg.transform.position,Bus.Environment,.45f);
    }
    public override bool Repair(string by,out string why)
    {
        why="";
        if(Live){why="already armed";return false;}
        if(State==TrapState.Destroyed){why="a peg is torn out";return false;}
        if(State==TrapState.Triggered)
        {
            if(payload==Payload.Deadfall)
            {
                // Restocking a fallen rack takes its group's hands (section 48), not a passer-by.
                if(by=="player"){why="the rack is empty";return false;}
                rack.rotation=Quaternion.LookRotation(Normal,Vector3.up);
                Stock(new System.Random(seed+97*(Released+1)));
            }
        }
        Charges=1;
        Set(TrapState.Reset,by);
        Taut();
        if(Application.isPlaying)AudioCuePlayer.Play("Latch",Mid,Bus.Environment,.4f);
        return true;
    }
    protected override void Restored(TrapState saved)
    {
        switch(saved)
        {
            case TrapState.Disabled:Slacken(false);break;
            case TrapState.Destroyed:Slacken(true);if(payload==Payload.Deadfall)Rubble();break;
            case TrapState.Triggered:Slacken(false);if(payload==Payload.Deadfall)Rubble();break;
            default:Taut();break;
        }
    }
    // A rack that fell before: its stones lie where they came down, harmless.
    void Rubble()
    {
        if(!rack)return;
        var rng=new System.Random(seed+5);
        rack.localRotation*=Quaternion.Euler(0,0,38);
        foreach(var s in stones)
        {
            if(!s)continue;
            var p=Drop+new Vector3((float)rng.NextDouble()-.5f,0,(float)rng.NextDouble()-.5f)*1.6f;
            s.transform.position=new Vector3(p.x,WireFloor(p)+.15f,p.z);
            s.Settle();
        }
    }
    void OnDrawGizmosSelected()
    {
        Gizmos.color=Live?Color.yellow:Color.gray;Gizmos.DrawLine(a,b);
        Gizmos.color=new Color(1,.5f,0,.3f);
        Gizmos.matrix=Matrix4x4.TRS(Mid+Vector3.up*.3f,Quaternion.LookRotation(Normal,Vector3.up),Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero,new Vector3(Length,.6f,.1f));
        Gizmos.matrix=Matrix4x4.identity;
        if(rack){Gizmos.color=Color.red;Gizmos.DrawLine(rack.position,new Vector3(Drop.x,WireY,Drop.z));Gizmos.DrawWireSphere(new Vector3(Drop.x,WireY,Drop.z),1.2f);}
    }
}
