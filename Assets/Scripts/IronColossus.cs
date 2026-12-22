using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Iron Colossus, "The Furnace That Never Died", in the Eternal Foundry.
// It is found dormant and cold, slumped over its hammer before the great furnace. A party may look in from the doorway,
// and one of them may even step inside: a chain jumps, then the claw touches the floor and it listens. Leaving is still
// free. The next footfall is the commitment: the hall seals and it gets up, without a light on it anywhere.
// In the first half he carries the hammer: dead weight, one deliberate blow at a time. At half health he stops, dies and
// starts again (IronColossusRestart.cs), and from there the hammer carries him.
//   IronColossusActs.cs     choosing an action and playing its beats, and every contact
//   IronColossusMotor.cs    the only code that moves him
//   IronColossusFurnace.cs  what burns: visor, gates, stacks, jet, and the eight shutters that are his fuel
//   IronColossusArmour.cs   the four plates
// The camera is never taken. When it falls the furnace gutters, the hall opens and the boss is gone for good.
[RequireComponent(typeof(MonsterBrain))]
public sealed partial class IronColossus : MonoBehaviour
{
    public enum Phase { Dormant, Rising, Fighting, Breaching, Uncontained, Fallen }
    public static IronColossus Live {get;private set;}
    public const string Title="The Iron Colossus",Subtitle="The Furnace That Never Died";
    public Phase Now {get;private set;}=Phase.Dormant;
    public MonsterBrain Brain {get;private set;}
    public KistaWorld World {get;private set;}
    public Transform Hall {get;private set;}
    public int Stirs {get;private set;}
    public int Turned {get;private set;}
    public int WritsSpent {get;private set;}
    public float RoseAt {get;private set;}=-1;
    public float FightAt {get;private set;}=-1;
    public float FellAt {get;private set;}=-1;
    [Tooltip("How far inside the walls counts as having entered the hall.")]
    public float sealMargin=1.6f;
    [Tooltip("Seconds of the rising sequence, matched to the Rise clip.")]
    public float rise=5;
    readonly HashSet<Health> bound=new();
    Light furnace;
    float nextStir,stirUntil=-1,nextSmoke;
    Quaternion facing;
    bool ready;
    public bool Bound(Health who)=>bound.Contains(who);
    public float FurnaceGlow=>furnace?furnace.intensity:0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        var list=StatusTuning.Live.resist.ToList();
        foreach(var (kind,keep) in new[]{(StatusKind.Bleeding,0f),(StatusKind.Poisoned,0f),(StatusKind.Burning,0f),(StatusKind.Shocked,1.3f),(StatusKind.Frostbite,1.2f)})
            if(!list.Any(r=>r.tribe==Tribe.Colossus && r.kind==kind))list.Add(new StatusResistance{tribe=Tribe.Colossus,kind=kind,keep=keep});
        StatusTuning.Live.resist=list.ToArray();
    }
    void Awake()
    {
        Brain=GetComponent<MonsterBrain>();
        furnace=GetComponentInChildren<Light>();
        // Its own fire, not one of the hall's torches: the deep's darkness must never choose it to be cold.
        if(furnace)LightLife.Skip.Add(furnace);
        Live=this;
        ArmourAwake();
        if(furnace)furnace.intensity=0;
    }
    void OnDestroy(){RoyalHazard.ClearAll();Restore();if(Live==this)Live=null;if(Brain && Brain.Life!=null)Brain.Life.Impact-=Struck;}
    public void Bind(KistaWorld world,Transform hall)
    {
        World=world;Hall=hall;facing=transform.rotation;
        world.HallFoe="the Colossus";world.FallLine="THE IRON COLOSSUS HAS FALLEN";
        if(world.plan.defeated){Now=Phase.Fallen;Brain.enabled=false;gameObject.SetActive(false);return;}
        // It goes to sleep once its brain has set itself up (Update), so its motion and senses exist.
    }
    void Sleep()
    {
        Now=Phase.Dormant;Brain.enabled=false;
        nextStir=Time.time+Random.Range(4f,7f);
    }
    void Update()
    {
        if(Brain.Motion==null || !World)return;
        if(!ready){ready=true;ArmourReady();ActsReady();FurnaceReady();if(Now==Phase.Dormant)Sleep();}
        if(Brain.Life.IsDead && Now!=Phase.Fallen){Fall();return;}
        moved=Vector3.zero;
        switch(Now)
        {
            case Phase.Dormant:Dormant();break;
            case Phase.Rising:Rising();break;
            case Phase.Fighting:Fighting();break;
            case Phase.Breaching:Breaching();break;
            case Phase.Uncontained:Uncontained();break;
            case Phase.Fallen:Fallen();break;
        }
        spent=Exhausted || ChargeSpent;
        Speed=Time.deltaTime>0?moved/Time.deltaTime:Vector3.zero;
        if(Now is Phase.Rising or Phase.Fighting or Phase.Breaching or Phase.Uncontained)
        {
            if(beat==null)Boots(null,0);
            Pulls();Seal();
        }
    }
    IEnumerable<Health> Party()=>RoyalHazard.Party();
    // ---- Asleep: three thresholds, and the third is the commitment ----
    // Who has set the chain jumping, and who it is listening to, from where they were standing.
    bool chained;float heardAt=-1;Health heard;Vector3 heardFrom;
    public bool Chained=>chained;
    public bool Listening=>Now==Phase.Dormant && heard;
    void Dormant()
    {
        transform.rotation=facing;
        var inside=Party().Where(h=>h.GetComponent<PlayerAttack>() && World.InHall(h.transform.position,0)).ToList();
        // 1. The first of them through the doorway: a loose chain jumps on the floor. Nothing else happens.
        if(!chained && inside.Count>0)
        {
            chained=true;
            var at=transform.position+transform.forward*2+transform.right*1.2f;
            AudioCuePlayer.Play("ColossusChain",at,Bus.World,.55f,false,60);
            HuntCue.Burst(at+Vector3.up*.1f,new Color(.55f,.5f,.44f),6,Vector3.up*1.2f);
        }
        if(inside.Count==0)chained=false;
        // 2. Within the hall: the claw touches the stone and goes still. Going back out is free.
        if(!heard || !World.InHall(heard.transform.position,sealMargin) || heard.IsDead)
        {
            var next=inside.FirstOrDefault(h=>World.InHall(h.transform.position,sealMargin));
            if(next!=heard && next){heardAt=Time.time;heardFrom=next.transform.position;AudioCuePlayer.Play("ColossusSlap",Brain.Motion.Point("ClawTip"),Bus.World,.35f,false,60);}
            heard=next;
        }
        if(heard)
        {
            Brain.Motion.Play("Listen",Mathf.Clamp01((Time.time-heardAt)/Brain.Motion.Length("Listen")),1,.25f);
            stirUntil=-1;nextStir=Time.time+Random.Range(4f,7f);
            // 3. The next footfall.
            if(Flat(heard.transform.position-heardFrom).magnitude>=.6f)Wake(heard);
            return;
        }
        // The machinery inside still turns over now and then: a shift of the shoulders, a twitch of the claw.
        if(Time.time>=nextStir && stirUntil<0)
        {
            stirUntil=Time.time+Brain.Motion.Length("Stir");Stirs++;
            AudioCuePlayer.Play("ColossusStir",transform.position+Vector3.up*3,Bus.World,.45f);
        }
        if(stirUntil>0)
        {
            Brain.Motion.Play("Stir",1-(stirUntil-Time.time)/Brain.Motion.Length("Stir"));
            if(Time.time>=stirUntil){stirUntil=-1;nextStir=Time.time+Random.Range(6f,10f);}
        }
        else Brain.Motion.Play("Dormant",-1);
    }
    public void Wake(Health by)
    {
        if(Now!=Phase.Dormant)return;
        Now=Phase.Rising;RoseAt=Time.time;stirUntil=-1;heard=null;
        World.plan.awake=true;
        if(by)bound.Add(by);
        AudioCuePlayer.Play("ColossusScrape",Brain.Motion.Point("HammerTip"),Bus.Combat,.8f,false,30);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,60);
    }
    // A cold wake: the claw takes his weight, the shoulder heaves, and the drum grinds round until he stands on it.
    void Rising()
    {
        float at=Time.time-RoseAt,was=at-Time.deltaTime,t=Mathf.Clamp01(at/rise);
        transform.rotation=facing;
        Brain.Motion.Play("Rise",t,1,.3f);
        bool Past(float s)=>at>=s && was<s;
        if(Past(.8f))AudioCuePlayer.Play("ColossusSlap",Brain.Motion.Point("ClawTip"),Bus.Combat,.6f,false,40);
        if(Past(1.8f) || Past(2.9f)){AudioCuePlayer.Play("ColossusScrape",Brain.Motion.Point("HammerTip"),Bus.Combat,.7f,false,40);AudioCuePlayer.Play("ColossusChain",Brain.Motion.Point("Chest"),Bus.Combat,.4f,false,60);}
        if(Past(4f))Thud("FootL",.8f);
        if(Past(4.5f))Thud("FootR",1);
        if(t<1)return;
        Now=Phase.Fighting;FightAt=Time.time;
        Tremor.Emit(transform.position,40,transform);
        Brain.data.speed=book.speedCold;Brain.data.turnSpeed=book.turnCold;
        gait="Idle";gaitAt=0;restUntil=Time.time+book.rest;
        Brain.enabled=true;
        Watching();
    }
    void Fighting()
    {
        if(furnace)furnace.intensity=0;
        if(Breaches==0 && !Brain.Life.IsDead && Brain.Life.HealthPercent<=breachAt)due=true;
        // Whatever is under way is played out first: his own blow, a break he was brought to, a finishing strike.
        if(due && Settled){BeginBreach();return;}
        Fight();
    }
    void Uncontained()
    {
        flare=Mathf.MoveTowards(flare,0,Time.deltaTime*6);
        if(furnace)furnace.intensity=7.5f+1.2f*Mathf.Sin(Time.time*9)+flare+(Burning?1.5f:0);
        Smoke(1.2f);
        Fight();
    }
    void Fall()
    {
        beat=null;strike=null;Act=null;line.Clear();index=-1;Burning=false;snapped=false;due=false;reeling=false;coast=Vector3.zero;Brain.KeepTarget=false;
        ClearHazards();Brain.Life.Invulnerable=false;
        Restore();
        Now=Phase.Fallen;FellAt=Time.time;
        World.plan.defeated=true;World.plan.awake=false;bound.Clear();
        AudioCuePlayer.Play("ColossusDeath",transform.position+Vector3.up*3,Bus.Combat,.95f,false,20);
        Tremor.Emit(transform.position,45,transform);
    }
    void Fallen()
    {
        float t=Time.time-FellAt;
        Gutter(t);
        if(t>2.4f && t<2.4f+Time.deltaTime*1.5f)HuntCue.Burst(transform.position+Vector3.up*1.5f,new Color(.5f,.48f,.45f),40,Vector3.up*1.5f);
    }
    void Smoke(float rate)
    {
        if(Time.time<nextSmoke || Brain.Motion==null)return;
        nextSmoke=Time.time+1.6f/Mathf.Max(.1f,rate);
        foreach(var k in new[]{"StackL","StackR"})
            if(Brain.Motion.Joint(k) is Transform stack)HuntCue.Burst(stack.position+stack.up*2.2f,new Color(.3f,.29f,.28f),3,Vector3.up*1.5f);
    }
    // ---- The sealed hall: whoever has stood inside stays until it falls, unless they spend a Passage Stone ----
    void Seal()
    {
        if(DungeonParty.Guest)return;
        bound.RemoveWhere(h=>!h || h.IsDead);
        foreach(var h in Party())
        {
            var at=h.transform.position;
            if(World.InHall(at,sealMargin)){bound.Add(h);continue;}
            if(!bound.Contains(h) || World.InHall(at,.3f))continue;
            if(Spend(h)){bound.Remove(h);WritsSpent++;continue;}
            Hold(h);
        }
    }
    bool Spend(Health who)
    {
        if(!who.TryGetComponent<Inventory>(out var bag))return false;
        int index=bag.items.FindIndex(i=>i!=null && i.definition && i.definition.id==KistaSovereign.WritId && !i.equipped);
        if(index<0 || !bag.Remove(index,1))return false;
        AudioCuePlayer.Play("Decree",who.transform.position,Bus.World,.6f);
        HuntCue.Burst(who.transform.position+Vector3.up,new Color(1,.75f,.4f),14);
        if(who.TryGetComponent<CombatController>(out var c))c.Notice("Passage Stone spent");
        return true;
    }
    void Hold(Health who)
    {
        var back=World.HallClamp(who.transform.position,.7f);
        var motor=who.GetComponent<CharacterController>();
        if(motor)motor.enabled=false;
        who.transform.position=back;
        if(motor)motor.enabled=true;
        if(who.TryGetComponent<NetworkTraveller>(out var n))n.teleport++;
        Turned++;
        if(who.TryGetComponent<CombatController>(out var c))c.Notice("The foundry is sealed");
    }
    // ---- The boss bar, shown to whoever is in the fight ----
    void OnGUI()
    {
        if(Now is not (Phase.Rising or Phase.Fighting or Phase.Breaching or Phase.Uncontained) || !World)return;
        var me=DungeonParty.Local<PlayerAttack>();
        if(!me || !World.InHall(me.transform.position,-2))return;
        float width=Mathf.Min(Screen.width*.56f,620),x=(Screen.width-width)/2,y=22;
        float fill=Now==Phase.Rising?Mathf.Clamp01((Time.time-RoseAt)/rise):Brain.Life.HealthPercent;
        GUI.color=new Color(1,.9f,.75f);
        // His name alone until he has started again: the subtitle would give it away.
        bool named=Now==Phase.Uncontained || BreachTime>=6.8f;
        GUI.Label(new Rect(x,y,width,20),Title.ToUpperInvariant()+(named?"    /    "+Subtitle:""));
        GUI.color=new Color(.08f,.06f,.05f,.9f);GUI.DrawTexture(new Rect(x,y+22,width,12),Texture2D.whiteTexture);
        GUI.color=new Color(1,.5f,.15f);GUI.DrawTexture(new Rect(x+2,y+24,(width-4)*fill,8),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
}

public sealed partial class KistaWorld
{
    public IronColossus Colossus {get;private set;}
    partial void CreateColossus(Transform hall)
    {
        if(!biome.boss || !biome.boss.prefab)return;
        // It kneels before the great furnace at the far end, facing the way in.
        var at=hall.TransformPoint(0,0,plan.rooms[plan.boss].length/2-11);
        var body=Instantiate(biome.boss.prefab,at,Quaternion.LookRotation(-hall.forward),transform);
        body.name=IronColossus.Title;
        HallTint=biome.flames.Length>2?biome.flames[2]:new Color(1,.86f,.62f);
        Colossus=body.GetComponent<IronColossus>();
        Colossus.Bind(this,hall);
        if(!plan.defeated)BossVariants.Attach(body,"colossus",this,null,true).Wrap();
    }
}
