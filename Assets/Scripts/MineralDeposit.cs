using System;
using System.Collections.Generic;
using UnityEngine;

// Phase X milestone 7 (sections 24-29): a mineral deposit worked by hand with a pickaxe.
// Hold E at the face with a pickaxe in the main hand: each stroke is a real swing of the held tool, makes noise that
// creatures can hear, sends a tremor through the rock, and wears the tool. Every few strokes a piece of ore breaks out
// as a physical pickup. The deposit holds a fixed quantity for the whole expedition and stays worked out.
public static class MiningTools
{
    public static readonly string[] Ids={"hollowdeep.pick.basic","hollowdeep.pick.reinforced","hollowdeep.pick.advanced"};
    static readonly string[] Keys={"PickBasic","PickReinforced","PickAdvanced"};
    public static readonly string[] Names={"a Miner's Pickaxe","a Reinforced Pickaxe","a Hollowsteel Rock Breaker"};
    public const string Cog="hollowdeep.cog";
    public static ItemDefinition CogItem=>Resources.Load<ItemDefinition>("World/Hollowdeep/Tools/DriveCog");
    public static int Tier(ItemDefinition d)=>d?Array.IndexOf(Ids,d.id):-1;
    public static ItemDefinition Item(int tier)=>tier<0 || tier>2?null:Resources.Load<ItemDefinition>("World/Hollowdeep/Tools/"+Keys[tier]);
}

// What a creature that feels through the ground can sense. Mining, heavy machinery and falling rock raise it.
// Strength is 0-100 at the source and fades with distance through rock; listeners subscribe to Felt.
public static class Tremor
{
    public struct Event{public Vector3 position;public float strength,time;public Transform source;}
    public static event Action<Event> Felt;
    static readonly List<Event> recent=new();
    public static IReadOnlyList<Event> Recent=>recent;
    public static int Count {get;private set;}
    public static void Emit(Vector3 at,float strength,Transform source=null)
    {
        if(DungeonParty.Guest || !Application.isPlaying || strength<=0)return;
        var e=new Event{position=at,strength=Mathf.Min(100,strength),time=Time.time,source=source};
        recent.Add(e);if(recent.Count>64)recent.RemoveAt(0);
        Count++;
        Felt?.Invoke(e);
    }
    // 0-1 at a listener: a tremor carries further than sound (a metre per point) but loses a third through each 10 m.
    public static float Reach(in Event e,Vector3 at,float sensitivity)
    {
        float d=Vector3.Distance(e.position,at),carry=e.strength*Mathf.Max(0,sensitivity);
        return d>=carry?0:(1-d/carry)*Mathf.Pow(.67f,d/10);
    }
}

public sealed class MineralDeposit : Interactable
{
    public static readonly List<MineralDeposit> Deposits=new();
    public MineralDefinition mineral;
    public DepositQuality quality;
    public int total,remaining;
    [Tooltip("Seconds between strokes.")]
    [Min(.3f)] public float stroke=.85f;
    public int Strokes {get;private set;}
    public float Work {get;private set;}
    public bool Depleted=>remaining<=0;
    public PlayerAttack Miner=>owner;
    Renderer look;int veinSlot=-1;
    PlayerAttack owner;
    float nextStroke;
    public float PieceSeconds=>mineral?MineralDefinition.Duration(mineral,quality):1;

    protected override void OnEnable(){base.OnEnable();Deposits.Add(this);}
    protected override void OnDisable(){base.OnDisable();Deposits.Remove(this);Stop();}
    public void Configure(MineralDefinition m,DepositQuality q,string key)
    {
        mineral=m;quality=q;id=key;title="Mine";
        total=remaining=MineralDefinition.Pieces(m,q);
        holdSeconds=.25f;
        var box=GetComponent<BoxCollider>();
        range=box?Mathf.Max(box.size.x,box.size.z)*transform.lossyScale.x*.5f+2.2f:3;
        Look();
    }
    public override Vector3 Point=>transform.position;
    public override string Verb(PlayerAttack who)=>mineral?(owner?"Mining ":"Mine ")+mineral.title:"Mine";
    public override string Clue=>!mineral?"":Depleted?"Worked out":$"{quality} deposit: {remaining} of {total} pieces left"+(mineral.tool>0?$". Needs {MiningTools.Names[mineral.tool]} or better":"");
    public override int State=>remaining;
    public override void Restore(int state){remaining=Mathf.Clamp(state,0,total);Look();}
    public int ToolTier(PlayerAttack who)
    {
        var bag=who?who.GetComponent<Inventory>():null;
        var held=bag?bag.Gear(GearSlot.MainHand):null;
        return held!=null?MiningTools.Tier(held.definition):-1;
    }
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!base.Usable(who,out why))return false;
        if(!mineral){why="Nothing here";return false;}
        if(Depleted){why="Worked out";return false;}
        if(owner && owner!=who){why="Someone is already working it";return false;}
        int tier=ToolTier(who);
        if(tier<0){why="Hold a pickaxe";return false;}
        if(tier<mineral.tool){why="Too hard: needs "+MiningTools.Names[mineral.tool];return false;}
        if(who.GetComponent<Inventory>().Broken(GearSlot.MainHand)){why="The pickaxe is broken";return false;}
        return true;
    }
    protected override void Act(PlayerAttack who){owner=who;nextStroke=Time.time;}
    public void Stop(){owner=null;}
    void Update()
    {
        if(!owner)return;
        bool held=InteractionHands.Live && InteractionHands.Live.Pressed.HasValue?InteractionHands.Live.Pressed.Value:ControlBindings.Held(ControlAction.Use);
        if(!held || !owner.isActiveAndEnabled || !Usable(owner,out _)){Stop();return;}
        if(Time.time<nextStroke)return;
        nextStroke=Time.time+stroke;
        Strike();
    }
    void Strike()
    {
        int tier=ToolTier(owner);
        Strokes++;
        var face=FaceToward(owner.transform.position);
        // The stroke is the held tool's own swing: the whole body moves, not a hand.
        if(owner.TryGetComponent<CombatController>(out var combat))combat.Request(false);
        AudioCuePlayer.Play("PickStrike",face,Bus.Combat,.5f+.08f*tier,false,24);
        if(!FxWorks.Mined(mineral,face,(owner.transform.position-face).normalized,tier))HuntCue.Burst(face,mineral.crystal?mineral.vein:new Color(1,.8f,.55f),4+tier,(owner.transform.position-face).normalized);
        // Harder rock and heavier tools ring further and shake more. Whether anything comes is up to who is listening.
        float jitter=.85f+UnityEngine.Random.value*.3f;
        Stimulus.Emit(face,owner.transform,NoiseKind.Mechanism,(34+9*tier+mineral.hardness*4)*jitter,.4f);
        Tremor.Emit(face,(18+14*tier+mineral.hardness*5)*jitter,owner.transform);
        owner.GetComponent<Inventory>().Wear(GearSlot.MainHand,1);
        // A better tool than the rock needs works it faster.
        Work+=stroke*(1+.4f*Mathf.Max(0,tier-mineral.tool));
        if(Work>=PieceSeconds){Work-=PieceSeconds;Yield(face);}
    }
    Vector3 FaceToward(Vector3 from)
    {
        var box=GetComponent<BoxCollider>();
        var centre=box?transform.TransformPoint(box.center):transform.position+Vector3.up;
        var p=box?box.ClosestPoint(new Vector3(from.x,centre.y,from.z)):centre;
        return p;
    }
    void Yield(Vector3 face)
    {
        remaining--;FxWorks.Freed(face,(owner.transform.position-face).normalized);
        var item=mineral.item;
        if(item && item.worldPrefab)
        {
            var dir=Vector3.ProjectOnPlane(owner.transform.position-face,Vector3.up).normalized;
            var piece=Instantiate(item.worldPrefab,face+dir*.45f+Vector3.up*.15f,UnityEngine.Random.rotation,KistaWorld.Live?KistaWorld.Live.transform:null);
            piece.name=id+".ore "+item.displayName;
            piece.GetComponent<LootItem>().SetData(item.Create(ThiefArts.Ore()));
            if(piece.TryGetComponent<Rigidbody>(out var rb))rb.linearVelocity=dir*1.6f+Vector3.up*1.2f;
            Stimulus.Emit(face,owner.transform,NoiseKind.Drop,22);
        }
        DungeonFixtures.Remember(this);
        if(Depleted)
        {
            AudioCuePlayer.Play("OreCrack",face,Bus.Combat,.75f,false,12);FxWorks.Spent(face);
            Tremor.Emit(face,30,owner.transform);
            Look();Stop();
        }
    }
    // The seam shows the mineral's colour while there is ore in it; worked out, it is dull rock.
    void Look()
    {
        if(!look){look=GetComponent<Renderer>();if(look)veinSlot=Array.FindIndex(look.sharedMaterials,m=>m && m.name.StartsWith("Vein"));}
        if(!look || veinSlot<0 || !mineral)return;
        var block=new MaterialPropertyBlock();
        look.GetPropertyBlock(block,veinSlot);
        var c=Depleted?new Color(.18f,.17f,.16f):mineral.vein;
        block.SetColor("_BaseColor",c);
        block.SetColor("_EmissionColor",!Depleted && mineral.crystal?c*1.6f:Color.black);
        look.SetPropertyBlock(block,veinSlot);
    }
    void OnGUI()
    {
        if(!owner || owner!=DungeonParty.Local<PlayerAttack>())return;
        float w=260,x=(Screen.width-w)/2,y=Screen.height*.62f+34;
        GUI.Box(new Rect(x,y,w,8),"");
        GUI.DrawTexture(new Rect(x,y,w*Mathf.Clamp01(Work/PieceSeconds),8),Texture2D.whiteTexture);
    }
}
