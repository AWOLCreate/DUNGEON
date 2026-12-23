using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Phase IX: things in the dungeon that are worked by hand or by weight. One base, one prompt, one key (E, held),
// the same centre-of-view ray the rest of the game uses. The host decides every use; a fixture's state is one small number.
public interface IMechanism
{
    // Driven by a lever, a plate or an event. What "on" means belongs to the thing driven.
    void Drive(bool on);
}

public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All=new();
    public string id="",title="Use";
    [Min(.5f)] public float range=3.2f;
    [Min(0)] public float holdSeconds=.5f;
    // ItemDefinition.id that must be in the pack, and whether one is used up.
    public string needs="";
    public bool consumes;
    public int Uses {get;protected set;}
    protected virtual void OnEnable(){All.Add(this);}
    protected virtual void OnDisable(){All.Remove(this);}
    public virtual Vector3 Point=>transform.position;
    // Whether the hand of a party's guest may do it too; anything else is for whoever leads the party.
    public virtual bool Shared=>false;
    // What the hand would do, and one line of what can be seen or read here.
    public virtual string Verb(PlayerAttack who)=>title;
    public virtual string Clue=>"";
    public static int Find(PlayerAttack who,string item)
    {
        var bag=who?who.GetComponent<Inventory>():null;
        return bag?bag.items.FindIndex(i=>i.definition && i.definition.id==item):-1;
    }
    public bool Near(PlayerAttack who)
    {
        var d=who.transform.position-Point;
        return new Vector2(d.x,d.z).magnitude<=range && Mathf.Abs(d.y)<3.5f;
    }
    public virtual bool Usable(PlayerAttack who,out string why)
    {
        why="";
        if(!who || !who.TryGetComponent<Health>(out var life) || life.IsDead)return false;
        if(!Near(who)){why="Too far";return false;}
        if(needs!="" && Find(who,needs)<0 && !ThiefTools.CanPick(who)){why="Needs "+Need;return false;}
        return true;
    }
    public string Need=>needs=="ancient_key"?"an Ancient Key":needs;
    public bool Use(PlayerAttack who)
    {
        if(DungeonParty.Guest || !isActiveAndEnabled || !Usable(who,out _))return false;
        // A Thief with no key may pick the lock instead; a failed pick leaves it shut.
        if(needs!="" && Find(who,needs)<0){if(!ThiefTools.Pick(who))return false;}
        else if(consumes && needs!="")
        {
            var bag=who.GetComponent<Inventory>();
            if(!bag.Remove(Find(who,needs),1))return false;
        }
        Uses++;
        Act(who);
        // Spec 162: the hand goes out to what it works (a lever, a cart's handle, a chest). Mining swings the tool instead.
        if(this is not MineralDeposit && who.TryGetComponent<LiveCharacterAnimation>(out var body))body.PlayAction("Grab");
        DungeonFixtures.Remember(this);
        return true;
    }
    protected abstract void Act(PlayerAttack who);
    // Kept for the length of an expedition.
    public virtual int State=>0;
    public virtual void Restore(int state){}
    protected static Material Mat(string key)=>Resources.Load<Material>("Hunt/"+key);
    protected static GameObject Block(Transform parent,PrimitiveType shape,Vector3 at,Vector3 size,string material,bool solid=false)
    {
        var o=GameObject.CreatePrimitive(shape);
        o.transform.SetParent(parent,false);o.transform.localPosition=at;o.transform.localScale=size;
        var m=Mat(material);if(m)o.GetComponent<Renderer>().sharedMaterial=m;
        if(!solid)ColliderStrip.Strip(o);
        return o;
    }
    public static Material Glow(Color colour)
    {
        var m=new Material(Resources.Load<Material>("ExpeditionUnlit"));
        m.color=colour;
        return m;
    }
}

// The held-E hand. It adds nothing to the input scheme: the same key and the same ray as doors and loot.
public sealed class InteractionHands : MonoBehaviour
{
    public static InteractionHands Live {get;private set;}
    public Interactable Focus {get;private set;}
    public float Progress {get;private set;}
    // Tests press the key through this.
    public bool? Pressed;
    Interactable held;
    float since;
    bool spent;
    string why="";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Interaction hands");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<InteractionHands>();
    }
    void Update()
    {
        Focus=null;why="";
        var who=Interactable.All.Count>0?DungeonParty.Local<PlayerAttack>():null;
        bool key=Pressed??ControlBindings.Held(ControlAction.Use);
        if(!key)spent=false;
        if(!who || who.TryGetComponent<CombatController>(out var combat) && (combat.MenuOpen || !combat.CanInteract)){held=null;Progress=0;return;}
        if(who.TryGetCenterHit(out var hit))Focus=hit.collider.GetComponentInParent<Interactable>();
        if(Focus && !Focus.Near(who))Focus=null;
        if(!Focus){held=null;Progress=0;return;}
        bool can=Focus.Usable(who,out why);
        if(!key || spent || !can){held=null;Progress=0;return;}
        if(held!=Focus){held=Focus;since=Time.time;}
        Progress=Mathf.Clamp01((Time.time-since)/Mathf.Max(.05f,Focus.holdSeconds));
        if(Progress<1)return;
        spent=true;held=null;Progress=0;
        if(DungeonParty.Guest){if(!Focus.Shared || !DungeonParty.Order("hand"))AudioCuePlayer.UI("Denied");return;}
        if(!Focus.Use(who))AudioCuePlayer.UI("Denied");
    }
    void OnGUI()
    {
        if(!Focus)return;
        var who=DungeonParty.Local<PlayerAttack>();
        string verb=Focus.Verb(who),clue=Focus.Clue;
        string text=(why!=""?why+":  ":"Hold "+ControlBindings.Label(ControlAction.Use)+"  ")+verb+(DungeonParty.Guest && !Focus.Shared?"   (the host works this)":"")+(clue!=""?"\n"+clue:"");
        float w=Mathf.Min(560,Screen.width-40),h=clue!=""?48:28;
        var box=new Rect((Screen.width-w)/2,Screen.height*.62f,w,h);
        GUI.Box(box,text);
        if(Progress>0)GUI.DrawTexture(new Rect(box.x,box.yMax,w*Progress,3),Texture2D.whiteTexture);
    }
}

public enum GateState { Closed, Open, Locked }

// A door leaf or a portcullis in an opening. Shut, it stops bodies and dulls sound; barred, creatures path round it.
public sealed class DungeonGate : Interactable, IMechanism
{
    public static readonly List<DungeonGate> Gates=new();
    public GateState state;
    public Transform leaf;
    public Vector3 slide=Vector3.up*4.7f;
    [Min(.1f)] public float seconds=1.3f;
    // Moved only by what drives it: no hand opens it.
    public bool mechanismOnly;
    // What does move it, told to whoever tries it; a gate that says so is also left alone by the Forgotten Passage.
    public string hint="";
    public Vector3 size=new(4,5,.4f);
    public bool IsOpen=>state==GateState.Open;
    public float Opening {get;private set;}
    BoxCollider wall;
    SoundBarrier barrier;
    NavMeshObstacle block;
    Vector3 home;
    readonly Collider[] inside=new Collider[12];
    protected override void OnEnable(){base.OnEnable();Gates.Add(this);}
    protected override void OnDisable(){base.OnDisable();Gates.Remove(this);}
    public override Vector3 Point=>transform.position;
    void Awake()
    {
        wall=gameObject.AddComponent<BoxCollider>();
        barrier=gameObject.AddComponent<SoundBarrier>();
        block=gameObject.AddComponent<NavMeshObstacle>();
        block.shape=NavMeshObstacleShape.Box;block.carving=false;
    }
    void Start()
    {
        wall.size=size;wall.center=Vector3.up*size.y*.5f;
        block.size=new Vector3(size.x,size.y,Mathf.Max(size.z,.8f));block.center=wall.center;
        if(leaf)home=leaf.localPosition;
        Opening=IsOpen?1:0;
        Apply();
    }
    void Apply()
    {
        if(!barrier)return;
        barrier.open=IsOpen;
        // The walkable floor is never cut: the dungeon checks every room can be reached each night it grows. The wall stops bodies, and a creature that cannot pass gives up at it.
        block.enabled=state==GateState.Locked || mechanismOnly && !IsOpen;
    }
    public override string Verb(PlayerAttack who)=>mechanismOnly?title+(IsOpen?" (open)":" (shut)"):state==GateState.Locked?"Unlock "+title:IsOpen?"Close "+title:"Open "+title;
    public override string Clue=>hint!=""?(IsOpen?"":hint):mechanismOnly?"No handle on this side: something elsewhere moves it":state==GateState.Locked && needs==""?"Barred. A mechanism holds it":"";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(mechanismOnly || state==GateState.Locked && needs==""){why="Barred";return false;}
        if(state!=GateState.Locked)
        {
            // An unlocked door asks for no key.
            string kept=needs;needs="";
            bool ok=base.Usable(who,out why);
            needs=kept;
            return ok;
        }
        return base.Usable(who,out why);
    }
    protected override void Act(PlayerAttack who)
    {
        if(state==GateState.Locked){state=GateState.Closed;needs="";}
        Set(!IsOpen);
    }
    public void Drive(bool on){Set(on);DungeonFixtures.Remember(this);}
    public void Set(bool open)
    {
        if(open==IsOpen && state!=GateState.Locked)return;
        state=open?GateState.Open:state==GateState.Locked?GateState.Locked:GateState.Closed;
        Apply();
        if(!Application.isPlaying)return;
        AudioCuePlayer.Play(size.y>3?"Portcullis":"Door",transform.position+Vector3.up,Bus.Environment,.7f);FxWorks.Door(transform,size.y>3);
        Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Mechanism);
    }
    // A creature that can work a latch lets itself through.
    public bool Admit(MonsterBrain who)
    {
        if(state!=GateState.Closed || mechanismOnly || !who.data.opensDoors)return false;
        Set(true);
        DungeonFixtures.Remember(this);
        return true;
    }
    public override int State=>(int)state;
    public override void Restore(int saved)
    {
        state=(GateState)saved;
        if(state!=GateState.Locked && !mechanismOnly)needs="";
        Opening=IsOpen?1:0;
        Apply();
    }
    bool Occupied()
    {
        int n=Physics.OverlapBoxNonAlloc(transform.TransformPoint(wall.center),size*.5f,inside,transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(inside[i]!=wall && inside[i].GetComponentInParent<Health>() is Health h && !h.IsDead)return true;
        return false;
    }
    void Update()
    {
        float want=IsOpen?1:0;
        if(Opening!=want)
        {
            // It never comes down on a living body standing under it.
            if(want<Opening && Opening>.5f && Occupied())return;
            Opening=Mathf.MoveTowards(Opening,want,Time.deltaTime/seconds);
        }
        if(leaf)leaf.localPosition=home+slide*Mathf.SmoothStep(0,1,Opening);
        wall.enabled=Opening<.6f;
    }
}

public sealed class DungeonLever : Interactable
{
    public readonly List<MonoBehaviour> targets=new();
    public bool on;
    public Transform arm;
    public string purpose="";
    public override string Verb(PlayerAttack who)=>(on?"Push back ":"Pull ")+title;
    public override string Clue=>purpose;
    protected override void Act(PlayerAttack who)=>Throw(!on);
    void Throw(bool value)
    {
        on=value;
        foreach(var t in targets)if(t is IMechanism m)m.Drive(on);
        if(Application.isPlaying)
        {
            AudioCuePlayer.Play("Door",transform.position+Vector3.up,Bus.Environment,.55f);FxWorks.Pulled(transform.position+Vector3.up);
            Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Mechanism);
        }
    }
    public override int State=>on?1:0;
    public override void Restore(int saved){on=saved!=0;}
    void Update(){if(arm)arm.localRotation=Quaternion.RotateTowards(arm.localRotation,Quaternion.Euler(on?55:-55,0,0),Time.deltaTime*260);}
}

// Weight on a stone. A body, a corpse or a heavy enough thing set down on it all count: a lone player has a way.
public sealed class PressurePlate : MonoBehaviour
{
    public readonly List<MonoBehaviour> targets=new();
    public Vector3 size=new(1.6f,.5f,1.6f);
    // Stays down once pressed.
    public bool latch;
    [Min(0)] public float itemWeight=6;
    public Transform stone;
    public bool Pressed {get;private set;}
    public int Presses {get;private set;}
    readonly Collider[] over=new Collider[16];
    float next;
    bool Weighted()
    {
        int n=Physics.OverlapBoxNonAlloc(transform.position+Vector3.up*size.y*.5f,size*.5f,over,transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
        for(int i=0;i<n;i++)
        {
            if(over[i].transform.IsChildOf(transform))continue;
            if(over[i].GetComponentInParent<Health>())return true;
            var item=over[i].GetComponentInParent<LootItem>();
            if(item && !item.Claimed && item.weight*item.quantity>=itemWeight)return true;
        }
        return false;
    }
    void Update()
    {
        if(stone)stone.localPosition=Vector3.MoveTowards(stone.localPosition,Vector3.up*(Pressed?.01f:.07f),Time.deltaTime*.4f);
        if(DungeonParty.Guest || Time.time<next)return;
        next=Time.time+.1f;
        bool now=Weighted() || latch && Pressed;
        if(now==Pressed)return;
        Pressed=now;
        if(now)Presses++;
        AudioCuePlayer.Play("Door",transform.position,Bus.Environment,.4f);if(now)FxWorks.Pressed(transform.position);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism);
        foreach(var t in targets)if(t is IMechanism m)m.Drive(now);
    }
}

// A glyph cut in the floor that glows where anyone can see it. Step into it and it hums, then bursts; step out in time and it does nothing.
public sealed class RuneTrap : MonoBehaviour, IMechanism
{
    public static readonly Color Hue=new(.72f,.2f,1);
    [Min(.2f)] public float radius=1.2f, warn=.9f, rearm=7;
    public int damage=22;
    public bool once;
    public bool Armed {get;private set;}=true;
    public bool Disabled {get;private set;}
    public int Bursts {get;private set;}
    public int Warnings {get;private set;}
    public float Charge=>charging<0?0:Mathf.Clamp01((Time.time-charging)/warn);
    public Light glow;
    public Renderer mark;
    float charging=-1,ready;
    readonly Collider[] hits=new Collider[24];
    // A lever marked for it puts it out for good.
    public void Drive(bool on){Disabled=on;charging=-1;}
    bool Trodden(out bool any)
    {
        any=false;
        int n=Physics.OverlapSphereNonAlloc(transform.position+Vector3.up*.6f,radius,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
            if(hits[i].GetComponentInParent<PlayerAttack>() is PlayerAttack p && p.TryGetComponent<Health>(out var h) && !h.IsDead &&
               new Vector2(p.transform.position.x-transform.position.x,p.transform.position.z-transform.position.z).magnitude<=radius)any=true;
        return any;
    }
    void Update()
    {
        bool live=Armed && !Disabled;
        float level=!live?.08f:charging>=0?1+3*Charge:.55f+.2f*Mathf.Sin(Time.time*3);
        if(glow){glow.intensity=level*1.6f;glow.enabled=level>.1f;}
        if(mark)mark.sharedMaterial.color=Hue*Mathf.Max(.15f,level);
        if(DungeonParty.Guest)return;
        if(!Armed && !once && Time.time>=ready)Armed=true;
        if(!live){charging=-1;return;}
        Trodden(out bool any);
        if(charging<0)
        {
            if(!any)return;
            charging=Time.time;Warnings++;
            AudioCuePlayer.PlayTelegraph(transform.position);FxWorks.Rune(transform.position,false);
            return;
        }
        if(Time.time-charging<warn)return;
        // Nobody left in it: the hum dies away and it stays armed.
        if(!any){charging=-1;return;}
        // Whoever is still standing in it when it goes off, of any kind.
        charging=-1;Armed=false;ready=Time.time+rearm;Bursts++;
        AudioCuePlayer.PlayHit(transform.position);
        FxWorks.Rune(transform.position,true);
        Stimulus.Emit(transform.position,transform,NoiseKind.Magic);
        var struck=new HashSet<Health>();
        int n=Physics.OverlapSphereNonAlloc(transform.position+Vector3.up*.6f,radius,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
            if(hits[i].GetComponentInParent<Health>() is Health h && !h.IsDead && struck.Add(h)){h.ReceiveHit(DamageKinds.Felt(h,DamageType.Magic,damage),transform.position,.5f,2);if(!h.IsDead)StatusBearer.Apply(h,StatusKind.Cursed);}
    }
}

// A blade on a chain across a passage. It never stops and never hides: its timing is the whole of it.
public sealed class SwingBlade : MonoBehaviour, IMechanism
{
    [Min(.5f)] public float period=3.2f, length=3.4f;
    [Range(5,80)] public float arc=58;
    public int damage=28;
    public Transform arm;
    public bool Stopped {get;private set;}
    public int Cuts {get;private set;}
    public float Angle {get;private set;}
    float clock;
    readonly Dictionary<Health,float> recent=new();
    readonly Collider[] hits=new Collider[16];
    public void Drive(bool on)=>Stopped=on;
    public Vector3 Tip=>transform.position+transform.rotation*Quaternion.Euler(0,0,Angle)*Vector3.down*length;
    void Update()
    {
        if(!Stopped)clock+=Time.deltaTime;
        float want=Stopped?0:arc*Mathf.Sin(clock/period*Mathf.PI*2);
        Angle=Mathf.MoveTowards(Angle,want,Time.deltaTime*(Stopped?40:400));
        if(arm)arm.localRotation=Quaternion.Euler(0,0,Angle);
        if(DungeonParty.Guest || Stopped && Mathf.Abs(Angle)<1)return;
        int n=Physics.OverlapSphereNonAlloc(Tip,.45f,hits,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            if(!(hits[i].GetComponentInParent<Health>() is Health h) || h.IsDead || recent.TryGetValue(h,out float t) && Time.time<t)continue;
            recent[h]=Time.time+1.2f;Cuts++;
            AudioCuePlayer.PlayHit(Tip);
            h.ReceiveHit(damage,Tip-transform.right*Mathf.Sign(Mathf.Cos(clock/period*Mathf.PI*2)),.6f,3);
            if(!h.IsDead)StatusBearer.Apply(h,StatusKind.Bleeding);
        }
    }
}

public sealed class TreasureChest : Interactable
{
    public readonly List<ItemDefinition> loot=new();
    // Things with enchantments of their own, set out with the rest.
    public readonly List<LootItemData> forged=new();
    public Transform lid;
    // Something else keeps the lid shut for now: the reason, or null when nothing does.
    public System.Func<string> held;
    public bool Opened {get;private set;}
    public readonly List<LootItem> Spilled=new();
    public override string Verb(PlayerAttack who)=>needs!=""?"Unlock "+title:"Open "+title;
    public override string Clue=>Opened?"":needs!=""?"An old lock. "+char.ToUpper(Need[0])+Need.Substring(1)+" would turn it":"";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(Opened){why="Empty";return false;}
        if(CathedralTide.Holds(transform.position)){why="The water holds the lid down";return false;}
        if(held?.Invoke() is string kept){why=kept;return false;}
        return base.Usable(who,out why);
    }
    protected override void Act(PlayerAttack who)
    {
        Opened=true;needs="";
        AudioCuePlayer.Play("Door",transform.position,Bus.Environment,.5f);FxWorks.Chest(transform,forged.Count>0);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism);
        // What was in it is set out in front of it, each thing once, to be picked up like anything else.
        for(int i=0;i<loot.Count;i++)
        {
            var item=loot[i];
            if(!item || !item.worldPrefab)continue;
            var at=transform.TransformPoint(new Vector3((i-(loot.Count-1)*.5f)*.55f,.5f,1));
            var drop=Instantiate(item.worldPrefab,at,Quaternion.identity,transform.parent);
            drop.name=id+".loot"+i+" "+item.displayName;
            var pickup=drop.GetComponent<LootItem>();
            // Things that come in bundles (arrows) keep the bundle their pickup was made with.
            pickup.SetData(item.Create(item.stackLimit>1?Mathf.Max(1,pickup.quantity):1));
            Spilled.Add(pickup);
        }
        for(int i=0;i<forged.Count;i++)
        {
            var item=forged[i];
            if(item==null || !item.definition || !item.definition.worldPrefab)continue;
            var at=transform.TransformPoint(new Vector3((i-(forged.Count-1)*.5f)*.7f,.5f,1.7f));
            var drop=Instantiate(item.definition.worldPrefab,at,Quaternion.identity,transform.parent);
            drop.name=id+".forged"+i+" "+item.itemName;
            var pickup=drop.GetComponent<LootItem>();
            pickup.SetData(ItemLore.Veil(item));
            Spilled.Add(pickup);
        }
        // About one chest in four keeps a manual: it teaches whoever opens it of one talent or skill not yet discovered.
        int seed=0;foreach(var ch in id??"")seed=seed*31+ch;
        if((seed&3)==0 && who && who==DungeonParty.Local<PlayerAttack>() && ThiefLedger.DiscoverFrom(seed>>2,"A manual in the chest",out var found) && who.TryGetComponent<CombatController>(out var reader))reader.Announce(found);
        // About one in four holds an ancient tablet, for whoever can read it (Professions).
        if(((seed>>2)&3)==1 && Professions.Item(Professions.Tablet) is ItemDefinition tablet && tablet.worldPrefab)
        {
            var drop=Instantiate(tablet.worldPrefab,transform.TransformPoint(new Vector3(0,.5f,2.2f)),Quaternion.identity,transform.parent);
            drop.name=id+".tablet";var pickup=drop.GetComponent<LootItem>();pickup.SetData(tablet.Create());Spilled.Add(pickup);
        }
        forged.Clear();
        loot.Clear();
    }
    public override int State=>Opened?1:0;
    // Opened on an earlier visit: it stands open and empty. What it held is wherever the party left it.
    public override void Restore(int saved){if(saved==0)return;Opened=true;needs="";loot.Clear();forged.Clear();}
    void Update(){if(lid)lid.localRotation=Quaternion.RotateTowards(lid.localRotation,Quaternion.Euler(Opened?-105:0,0,0),Time.deltaTime*220);}
}

// A stone that does not sit like the others: scratches on the floor in front of it and a draught through the joint.
public sealed class SecretCache : Interactable
{
    public readonly List<ItemDefinition> loot=new();
    // Things with enchantments of their own, set out with the rest.
    public readonly List<LootItemData> forged=new();
    public Transform stone;
    public bool Found {get;private set;}
    public readonly List<LootItem> Spilled=new();
    public override string Verb(PlayerAttack who)=>"Work the loose stone free";
    // An event may shift the stone with nobody near: what was behind it spills out the same way.
    public bool Reveal(){if(Found)return false;Uses++;Act(null);DungeonFixtures.Remember(this);return true;}
    public override string Clue=>Found?"":"Scratched flags in front of it, and a draught through the joint";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(Found){why="Empty";return false;}
        return base.Usable(who,out why);
    }
    protected override void Act(PlayerAttack who)
    {
        Found=true;
        AudioCuePlayer.Play("Heavy",transform.position,Bus.Environment,.5f);FxWorks.Cache(transform);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism);
        for(int i=0;i<loot.Count;i++)
        {
            var item=loot[i];
            if(!item || !item.worldPrefab)continue;
            var drop=Instantiate(item.worldPrefab,transform.TransformPoint(new Vector3((i-(loot.Count-1)*.5f)*.5f,.45f,.9f)),Quaternion.identity,transform.parent);
            drop.name=id+".loot"+i+" "+item.displayName;
            var pickup=drop.GetComponent<LootItem>();
            pickup.SetData(item.Create());
            Spilled.Add(pickup);
        }
        loot.Clear();
    }
    public override int State=>Found?1:0;
    public override void Restore(int saved){if(saved==0)return;Found=true;loot.Clear();}
    void Update(){if(stone)stone.localPosition=Vector3.MoveTowards(stone.localPosition,Found?new Vector3(.75f,.45f,0):new Vector3(0,.45f,0),Time.deltaTime*.9f);}
}

public enum ShrineKind { Mending, Vigour, Fortune }

// An old altar that still answers. What it offers and what it may take are both written on it.
public sealed class Shrine : Interactable
{
    public ShrineKind kind;
    // Chance that it takes instead of gives.
    [Range(0,1)] public float risk=.15f;
    public ItemDefinition gift;
    public int seed;
    public bool Spent {get;private set;}
    // 1 gave, -1 took.
    public int Outcome {get;private set;}
    public LootItem Given {get;private set;}
    public Light glow;
    public static string Offer(ShrineKind k)=>k==ShrineKind.Mending?"closes wounds":k==ShrineKind.Vigour?"restores breath and mana":"gives up something it has kept";
    public override string Verb(PlayerAttack who)=>"Kneel at the "+title;
    // Woken by an event: it can be knelt at again, gives more, and is likelier to take. The stone shows it.
    public bool Awake {get;private set;}
    public bool Awaken(ItemDefinition better=null)
    {
        if(Awake)return false;
        Awake=true;Spent=false;Outcome=0;seed=unchecked(seed*31+7);risk=Mathf.Clamp(risk+.2f,.2f,.5f);
        if(better)gift=better;
        if(Application.isPlaying)AudioCuePlayer.Play("Toll",transform.position+Vector3.up,Bus.Environment,.6f);
        DungeonFixtures.Remember(this);
        return true;
    }
    public override string Clue=>Spent?"":(Awake?"It has woken. ":"")+$"It {Offer(kind)}. "+(risk<=0?"The stone is whole":risk<.2f?"The stone is cracked: it may take a little blood instead":"The stone is split and stained: as likely to take as to give");
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(Spent){why="Silent";return false;}
        return base.Usable(who,out why);
    }
    protected override void Act(PlayerAttack who)
    {
        Spent=true;
        var life=who.GetComponent<Health>();
        bool takes=new System.Random(seed).NextDouble()<risk;
        Outcome=takes?-1:1;
        if(takes)
        {
            // Never lethal: a fifth of what the kneeler has left, and it always leaves one.
            int cost=Mathf.Min(life.CurrentHealth-1,Mathf.CeilToInt(life.CurrentHealth*.2f));
            if(cost>0)life.TakeDamage(cost);
            AudioCuePlayer.PlayHurt(transform.position);FxWorks.Knelt(this,who,true);
            Notice("The shrine takes its due.");
            return;
        }
        AudioCuePlayer.PlayStationUse(transform.position);FxCast.Quiet();FxWorks.Knelt(this,who,false);
        // A woken shrine that gives also blesses.
        if(Awake)StatusBearer.Apply(who,StatusKind.Blessed);
        if(kind==ShrineKind.Mending){life.RestoreHealth(Mathf.CeilToInt(life.maxHealth*(Awake?1:.5f)));Notice("Wounds close.");}
        else if(kind==ShrineKind.Vigour){if(who.TryGetComponent<CombatController>(out var c))c.RefillReserves();Notice("Breath and mana return.");}
        else if(gift && gift.worldPrefab)
        {
            var drop=Instantiate(gift.worldPrefab,transform.TransformPoint(new Vector3(0,.6f,1)),Quaternion.identity,transform.parent);
            drop.name=id+".gift "+gift.displayName;
            Given=drop.GetComponent<LootItem>();
            Given.SetData(gift.Create());
            Notice("The shrine gives up what it kept.");
        }
    }
    static void Notice(string text){if(RunManager.Instance)RunManager.Instance.PostNotice(text);}
    // Bit 0 spent, bit 1 woken.
    public override int State=>(Spent?1:0)|(Awake?2:0);
    public override void Restore(int saved)
    {
        if((saved&2)!=0 && !Awake){Awake=true;seed=unchecked(seed*31+7);risk=Mathf.Clamp(risk+.2f,.2f,.5f);}
        Spent=(saved&1)!=0;
    }
    void Update(){FxWorks.Shrine(this);if(glow)glow.intensity=Mathf.MoveTowards(glow.intensity,Spent?0:(Awake?3.2f:1.6f)+.3f*Mathf.Sin(Time.time*(Awake?5:2)),Time.deltaTime*3);}
}
