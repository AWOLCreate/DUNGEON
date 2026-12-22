using System.Collections.Generic;
using System.Linq;
using StarterAssets;
using UnityEngine;

// Phase X milestone 8 (sections 30-33): minecarts and the track lines they run on.
// A cart holds real item instances moved out of a pack (or dropped into its bed), within a slot and a weight limit.
// On its track it rolls: walk into an end to push it, or take the handle and tow it; let go and it brakes to a stop at
// the buffers. Off the track it can still be dragged by the handle, slowly, so a load can be brought out of the mine.
// A heavy load is slower, makes the one towing it slower, and rumbles: noise for ears, tremor for the ground.

// A straight run of rail with a buffer stop at each end. Ends are world points on the rail head.
public sealed class MineTrack : MonoBehaviour
{
    public static readonly List<MineTrack> All=new();
    public Vector3 localA,localB;
    public Vector3 A=>transform.TransformPoint(localA);
    public Vector3 B=>transform.TransformPoint(localB);
    public Vector3 Axis=>(B-A).normalized;
    public float Length=>Vector3.Distance(A,B);
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    // Distance along the line of the point nearest p, and how far p is from the line, sideways.
    public float Along(Vector3 p,out float off)
    {
        var a=A;var axis=Axis;
        float s=Mathf.Clamp(Vector3.Dot(p-a,axis),0,Length);
        var q=a+axis*s;
        off=Vector3.ProjectOnPlane(p-q,Vector3.up).magnitude;
        return s;
    }
    public Vector3 At(float s)=>A+Axis*Mathf.Clamp(s,0,Length);
}

public sealed class Minecart : Interactable
{
    public static readonly List<Minecart> Carts=new();
    [Min(1)] public int slots=12;
    [Min(1)] public float maxWeight=150;
    [Tooltip("Top speed on rails and dragged over stone, metres per second, empty.")]
    public float railSpeed=4.6f,floorSpeed=2.3f;
    [Tooltip("Rolling deceleration once nobody drives it.")]
    public float brake=2.2f;
    public MineTrack track;
    public readonly List<LootItemData> cargo=new();
    public PlayerAttack Tow {get;private set;}
    public float Speed {get;private set;}
    public bool OnTrack=>track && onRail;
    public float Load=>cargo.Sum(c=>c.TotalWeight);
    public float LoadShare=>Mathf.Clamp01(Load/maxWeight);
    public int Noises {get;private set;}
    bool onRail=true,wandered;
    public string LastBlock {get;private set;}="";
    float railS,rollVelocity,lastNoise;
    BoxCollider body;
    Vector3 half;
    FirstPersonController slowed;
    float slowWalk,slowRun;

    protected override void OnEnable(){base.OnEnable();Carts.Add(this);}
    protected override void OnDisable(){base.OnDisable();Carts.Remove(this);LetGo();}
    public void Setup(MineTrack line)
    {
        track=line;id="cart:"+name;title="Minecart";holdSeconds=.3f;range=2.6f;
        body=GetComponent<BoxCollider>();half=Vector3.Scale(body.size,transform.lossyScale)*.5f;
        if(track)railS=track.Along(transform.position,out _);
        var rb=gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
        // The bed: anything loose that lands in it is loaded.
        var bed=new GameObject("Bed").AddComponent<BoxCollider>();bed.transform.SetParent(transform,false);
        bed.isTrigger=true;bed.center=body.center+Vector3.up*(body.size.y*.5f);bed.size=new Vector3(body.size.x*.8f,.5f,body.size.z*.8f);
        bed.gameObject.AddComponent<CartBed>().cart=this;
        // The tailgate: the back end, where things are loaded and unloaded by hand.
        var gate=new GameObject("Tailgate");gate.transform.SetParent(transform,false);
        var gb=gate.AddComponent<BoxCollider>();gb.center=body.center-Vector3.forward*(body.size.z*.5f-.08f);gb.size=new Vector3(body.size.x*.9f,body.size.y*1.02f,.2f);
        gate.AddComponent<CartTailgate>().cart=this;
    }
    public override string Verb(PlayerAttack who)=>Tow==who?"Let go of the cart":"Take the cart's handle";
    public override string Clue=>$"{cargo.Sum(c=>c.quantity)} pieces, {Load:0} of {maxWeight:0} kg"+(OnTrack?"":"  (off the rails)");
    public override bool Usable(PlayerAttack who,out string why)
    {
        // Whoever holds the handle can always let go of it.
        if(Tow && Tow==who){why="";return true;}
        if(!base.Usable(who,out why))return false;
        if(Tow && Tow!=who){why="Someone has the handle";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who){if(Tow==who)LetGo();else Take(who);}
    public void Take(PlayerAttack who)
    {
        Tow=who;
        slowed=who.GetComponent<FirstPersonController>();
        if(slowed){slowWalk=slowed.MoveSpeed;slowRun=slowed.SprintSpeed;}
        Weigh();
    }
    public void LetGo()
    {
        if(slowed){slowed.MoveSpeed=slowWalk;slowed.SprintSpeed=slowRun;}
        slowed=null;Tow=null;
    }
    // The one at the handle walks more slowly the more the cart carries.
    void Weigh()
    {
        if(!slowed)return;
        float f=Mathf.Lerp(OnTrack?.92f:.72f,OnTrack?.7f:.45f,LoadShare);
        slowed.MoveSpeed=slowWalk*f;slowed.SprintSpeed=slowRun*f;
    }
    public static bool Eligible(LootItemData item)=>item!=null && !item.equipped && item.definition &&
        item.definition.category is ItemKind.Material or ItemKind.Valuable or ItemKind.Loot or ItemKind.Craft;
    public bool Fits(LootItemData item,out string why)
    {
        why="";
        if(!Eligible(item)){why="That does not go in a cart";return false;}
        bool stacks=cargo.Any(c=>c.Matches(item) && c.quantity+item.quantity<=c.Limit);
        if(!stacks && cargo.Count>=slots){why="The cart is full";return false;}
        if(Load+item.TotalWeight>maxWeight+.001f){why="Too heavy for the cart";return false;}
        return true;
    }
    // The only way in: the item leaves wherever it was before it is in the cart.
    public bool Add(LootItemData item)
    {
        if(DungeonParty.Guest || !Fits(item,out _))return false;
        var into=cargo.FirstOrDefault(c=>c.Matches(item) && c.quantity+item.quantity<=c.Limit);
        if(into!=null)into.quantity+=item.quantity;else cargo.Add(item.Clone());
        AudioCuePlayer.Play("CartLoad",transform.position,Bus.World,.35f,false,60);
        Weigh();
        return true;
    }
    public bool LoadFrom(Inventory bag,int index)
    {
        if(DungeonParty.Guest || index<0 || index>=bag.items.Count)return false;
        var item=bag.items[index].Clone();item.equipped=false;
        if(!Fits(item,out _) || !bag.Remove(index,item.quantity))return false;
        if(Add(item))return true;
        bag.AddItem(item);return false;
    }
    // Out by hand: into the pack if it fits, else onto the floor behind the cart. Never in two places.
    public bool Unload(Inventory bag)
    {
        if(DungeonParty.Guest || cargo.Count==0)return false;
        var item=cargo[^1];cargo.RemoveAt(cargo.Count-1);
        if(bag && bag.AddItem(item.Clone())){Weigh();return true;}
        var at=transform.position-transform.forward*(half.z+.6f)+Vector3.up*.6f;
        var prefab=item.definition?item.definition.worldPrefab:null;
        if(prefab)
        {
            var drop=Instantiate(prefab,at,Quaternion.identity,KistaWorld.Live?KistaWorld.Live.transform:null);
            drop.name="cart drop "+item.itemName;
            drop.GetComponent<LootItem>().SetData(item);
        }
        else{cargo.Add(item);return false;}
        Weigh();return true;
    }
    void Update()
    {
        if(DungeonParty.Guest)return;
        if(Tow && (!Tow.isActiveAndEnabled || Tow.TryGetComponent<Health>(out var life) && life.IsDead || (Tow.transform.position-transform.position).sqrMagnitude>6*6))LetGo();
        float dt=Time.deltaTime;if(dt<=0)return;
        var me=DungeonParty.Local<PlayerAttack>();
        float heavy=1-.45f*LoadShare;
        if(OnTrack)
        {
            var axis=track.Axis;
            float drive=0;bool driven=false;
            if(Tow)
            {
                // Towed: the cart keeps a handle's length from the one holding it, along the rail.
                float want=track.Along(Tow.transform.position,out float off);
                float behind=Vector3.Dot(Tow.transform.position-transform.position,axis)>0?-1.9f:1.9f;
                want+=behind;
                drive=Mathf.Clamp((want-railS)/Mathf.Max(dt,.02f),-railSpeed*heavy,railSpeed*heavy);
                driven=true;
                // Walk away from the rails with the handle and the cart comes off them.
                if(off>1.8f && Vector3.Distance(Tow.transform.position,transform.position)>2.6f)Derail();
            }
            else if(me && Pushing(me,axis,out float push)){drive=push*heavy;driven=true;}
            if(OnTrack)
            {
                if(driven)rollVelocity=Mathf.MoveTowards(rollVelocity,drive,(6-3*LoadShare)*dt);
                else rollVelocity=Mathf.MoveTowards(rollVelocity,0,brake*dt);
                float next=Mathf.Clamp(railS+rollVelocity*dt,half.z+.25f,track.Length-half.z-.25f);
                if(Blocked(track.At(next)-track.At(railS)))next=railS;
                if(Mathf.Approximately(next,railS) && Mathf.Abs(rollVelocity)>.01f){if(Mathf.Abs(rollVelocity)>1.2f)AudioCuePlayer.Play("CartBump",transform.position,Bus.World,.4f,false,60);rollVelocity=0;}
                Speed=Mathf.Abs(next-railS)/dt;railS=next;FxWorks.Cart(this,transform,Speed);
                var p=track.At(railS);p.y=transform.position.y;
                transform.SetPositionAndRotation(p,Quaternion.LookRotation(axis*(Vector3.Dot(transform.forward,axis)>=0?1:-1)));
            }
        }
        if(!OnTrack)
        {
            Speed=0;
            if(Tow)
            {
                var to=Tow.transform.position-transform.position;to.y=0;
                float gap=to.magnitude;
                if(gap>2.1f)
                {
                    var dir=to/gap;
                    float step=Mathf.Min(gap-2.1f,floorSpeed*heavy*dt);
                    var move=dir*step;
                    if(!Blocked(move))
                    {
                        var p=transform.position+move;
                        if(Physics.Raycast(p+Vector3.up*1.2f,Vector3.down,out var floor,2.5f,~0,QueryTriggerInteraction.Ignore))p.y=floor.point.y;
                        transform.SetPositionAndRotation(p,Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(dir),dt*4));
                        Speed=step/dt;
                    }
                }
                // Brought back over a rail and lined up, it drops onto it.
                foreach(var t in MineTrack.All)
                {
                    float s=t.Along(transform.position,out float off);
                    if(t==track && off>1.2f)wandered=true;
                    if(t==track && !wandered)continue;
                    if(off<.5f && s>half.z && s<t.Length-half.z && Mathf.Abs(Vector3.Dot(transform.forward,t.Axis))>.9f){track=t;onRail=true;wandered=false;railS=s;rollVelocity=0;Weigh();break;}
                }
            }
        }
        // Rolling iron on stone: louder and heavier the more it carries.
        if(Speed>.3f && Time.time-lastNoise>.6f)
        {
            lastNoise=Time.time;Noises++;
            float load=LoadShare;
            Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,(OnTrack?18:26)+34*load+Speed*3,.5f);
            Tremor.Emit(transform.position,12+44*load,transform);
        }
    }
    public void Derail(){onRail=false;wandered=false;rollVelocity=0;Weigh();}
    // Walking into either end along the rail pushes it.
    bool Pushing(PlayerAttack who,Vector3 axis,out float speed)
    {
        speed=0;
        var cc=who.GetComponent<CharacterController>();
        if(!cc)return false;
        var rel=who.transform.position-transform.position;rel.y=0;
        float along=Vector3.Dot(rel,axis),side=Vector3.ProjectOnPlane(rel,axis).magnitude;
        if(side>half.x+.5f || Mathf.Abs(along)>half.z+cc.radius+.45f)return false;
        // What the feet are trying to do: pressed against the cart, the body itself barely moves.
        var v=cc.velocity;v.y=0;
        if(who.TryGetComponent<StarterAssetsInputs>(out var input) && input.move.sqrMagnitude>.01f && who.TryGetComponent<FirstPersonController>(out var feet))
        {
            var want=who.transform.TransformDirection(new Vector3(input.move.x,0,input.move.y)).normalized*feet.MoveSpeed;
            if(Mathf.Abs(Vector3.Dot(want,axis))>Mathf.Abs(Vector3.Dot(v,axis)))v=want;
        }
        float into=-Mathf.Sign(along)*Vector3.Dot(v,axis);
        if(into<.4f)return false;
        speed=-Mathf.Sign(along)*Mathf.Min(railSpeed,into*1.15f);
        return true;
    }
    readonly RaycastHit[] hits=new RaycastHit[12];
    bool Blocked(Vector3 move)
    {
        float d=move.magnitude;if(d<1e-4f)return false;
        var c=transform.TransformPoint(body.center)+Vector3.up*.1f;
        int n=Physics.BoxCastNonAlloc(c,half*.92f-Vector3.up*.1f,move/d,hits,transform.rotation,d+.05f,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var h=hits[i].collider;
            if(h.transform.IsChildOf(transform) || h.GetComponentInParent<LootItem>() || Tow && h.transform.IsChildOf(Tow.transform))continue;
            if(hits[i].distance<=0 && hits[i].point==Vector3.zero)continue; // already touching: allow moving away
            LastBlock=h.name+" at "+hits[i].distance.ToString("0.00");
            return true;
        }
        return false;
    }
    public override int State=>Mathf.RoundToInt(Load);
    public float RailAt=>railS;
    // Pass 7 (ecology, expedition save): the cart as it was left. Where it stands, which way it faces, whether it is on
    // its rails, and what is in it. Nobody holds the handle of a cart that has just been put back.
    public void Restore(Vector3 at,float yaw,bool rails,IEnumerable<LootItemData> load)
    {
        LetGo();rollVelocity=0;Speed=0;
        transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        Physics.SyncTransforms();
        MineTrack line=null;float best=float.MaxValue,along=0;
        foreach(var t in MineTrack.All){float s=t.Along(at,out float off);if(off<best){best=off;line=t;along=s;}}
        if(rails && line && best<.6f){track=line;onRail=true;wandered=false;railS=along;}
        else{onRail=false;wandered=!track || track.Along(at,out float mine)<0 || mine>1.2f;}
        cargo.Clear();
        if(load!=null)foreach(var item in load)if(item!=null)cargo.Add(item);
    }
}

public sealed class CartTailgate : Interactable
{
    public Minecart cart;
    void Awake(){title="Cart";holdSeconds=.35f;range=2.6f;}
    public override Vector3 Point=>cart?cart.transform.position:transform.position;
    int Next(PlayerAttack who)
    {
        var bag=who?who.GetComponent<Inventory>():null;
        if(!bag)return -1;
        // The heaviest thing worth carting first.
        int best=-1;float weight=0;
        for(int i=0;i<bag.items.Count;i++)
            if(Minecart.Eligible(bag.items[i]) && cart.Fits(bag.items[i],out _) && bag.items[i].TotalWeight>weight){best=i;weight=bag.items[i].TotalWeight;}
        return best;
    }
    public override string Verb(PlayerAttack who)
    {
        int i=Next(who);
        if(i>=0)return "Load "+who.GetComponent<Inventory>().items[i].itemName;
        return cart.cargo.Count>0?"Unload "+cart.cargo[^1].itemName:"Load the cart";
    }
    public override string Clue=>cart?cart.Clue:"";
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!base.Usable(who,out why))return false;
        if(Next(who)<0 && cart.cargo.Count==0)
        {
            var bag=who.GetComponent<Inventory>();
            var first=bag.items.FirstOrDefault(Minecart.Eligible);
            if(first!=null && !cart.Fits(first,out why))return false;
            why="Nothing to load";return false;
        }
        return true;
    }
    protected override void Act(PlayerAttack who)
    {
        var bag=who.GetComponent<Inventory>();
        int i=Next(who);
        if(i>=0)cart.LoadFrom(bag,i);else cart.Unload(bag);
    }
}

// Loose cargo dropped or thrown into the bed is loaded.
public sealed class CartBed : MonoBehaviour
{
    public Minecart cart;
    void OnTriggerStay(Collider other)
    {
        if(!cart || DungeonParty.Guest)return;
        var loot=other.GetComponentInParent<LootItem>();
        if(!loot || !loot.isActiveAndEnabled)return;
        var rb=loot.GetComponent<Rigidbody>();
        if(rb && (rb.isKinematic || rb.linearVelocity.sqrMagnitude>4))return;
        var data=loot.GetData();
        if(!cart.Fits(data,out _))return;
        if(cart.Add(data)){loot.gameObject.SetActive(false);Destroy(loot.gameObject);}
    }
}
