using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase X milestone 14 (sections 45-49): the Iron Colossus, "The Furnace That Never Died", in the Eternal Foundry.
// It is found dormant: knelt before the great furnace, banked low, the machinery inside still turning over now and
// then. A party may look in from the doorway for as long as it likes. Walking in is the commitment: the hall seals,
// the furnace lights, and the Colossus repositions its limbs one by one and rises into its stance before it fights.
// The camera is never taken. When it falls the furnace gutters, the hall opens and the boss is gone for good.
// Its Phase I and II fighting (armour, director, Furnace Breach) is built on top of this in milestones 15 and 16.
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
        PhaseOneAwake();
        PhaseTwoAwake();
    }
    void OnDestroy(){if(Live==this)Live=null;if(Brain && Brain.Life!=null)Brain.Life.Impact-=Struck;}
    public void Bind(KistaWorld world,Transform hall)
    {
        World=world;Hall=hall;facing=transform.rotation;
        world.HallFoe="the Colossus";world.FallLine="THE IRON COLOSSUS HAS FALLEN";
        if(world.plan.defeated){Now=Phase.Fallen;Brain.enabled=false;gameObject.SetActive(false);return;}
        // It goes to sleep once its brain has set itself up (Update), so its motion and senses exist.
        if(furnace)furnace.intensity=.5f;
    }
    void Sleep()
    {
        Now=Phase.Dormant;Brain.enabled=false;
        nextStir=Time.time+Random.Range(4f,7f);
        if(furnace)furnace.intensity=.5f;
    }
    void Update()
    {
        if(Brain.Motion==null || !World)return;
        if(!ready){ready=true;PhaseOneReady();if(Now==Phase.Dormant)Sleep();}
        if(Brain.Life.IsDead && Now!=Phase.Fallen){Fall();return;}
        switch(Now)
        {
            case Phase.Dormant:Dormant();break;
            case Phase.Rising:Rising();break;
            case Phase.Fighting:Fighting();break;
            case Phase.Breaching:Breaching();break;
            case Phase.Uncontained:Uncontained();break;
            case Phase.Fallen:Fallen();break;
        }
        if(Now is Phase.Rising or Phase.Fighting or Phase.Breaching or Phase.Uncontained)Seal();
    }
    IEnumerable<Health> Party()=>RoyalHazard.Party();
    void Dormant()
    {
        transform.rotation=facing;
        // The machinery inside still turns over: a shift of the shoulders, a twitch of the claw, a breath of the furnace.
        if(Time.time>=nextStir && stirUntil<0)
        {
            stirUntil=Time.time+Brain.Motion.Length("Stir");Stirs++;
            AudioCuePlayer.Play("ColossusStir",transform.position+Vector3.up*3,Bus.World,.45f);
        }
        if(stirUntil>0)
        {
            Brain.Motion.Play("Stir",1-(stirUntil-Time.time)/Brain.Motion.Length("Stir"));
            if(furnace)furnace.intensity=.5f+.5f*Mathf.Sin(Mathf.Clamp01(1-(stirUntil-Time.time)/Brain.Motion.Length("Stir"))*Mathf.PI);
            if(Time.time>=stirUntil){stirUntil=-1;nextStir=Time.time+Random.Range(6f,10f);}
        }
        else Brain.Motion.Play("Dormant",-1);
        Smoke(.3f);
        // Walking in is the challenge.
        foreach(var h in Party())
            if(World.InHall(h.transform.position,sealMargin) && h.GetComponent<PlayerAttack>()){Wake(h);break;}
    }
    public void Wake(Health by)
    {
        if(Now!=Phase.Dormant)return;
        Now=Phase.Rising;RoseAt=Time.time;stirUntil=-1;
        World.plan.awake=true;
        if(by)bound.Add(by);
        AudioCuePlayer.Play("ColossusWake",transform.position+Vector3.up*3,Bus.Combat,.9f,false,30);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism,60);
    }
    void Rising()
    {
        float t=Mathf.Clamp01((Time.time-RoseAt)/rise);
        transform.rotation=facing;
        Brain.Motion.Play("Rise",t);
        if(furnace)furnace.intensity=Mathf.Lerp(.5f,4,Mathf.SmoothStep(0,1,t));
        Smoke(.6f);
        if(t>.72f && t-Time.deltaTime/rise<=.72f)HuntCue.Burst(transform.position+Vector3.up*5.5f-transform.forward*.2f,new Color(.85f,.85f,.85f),24,Vector3.up*3);
        if(t<1)return;
        Now=Phase.Fighting;FightAt=Time.time;
        Tremor.Emit(transform.position,40,transform);
        Brain.enabled=true;
        var prey=Party().Where(h=>World.InHall(h.transform.position,0)).OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
        if(prey)Brain.Quarry(prey,prey.transform.position);
    }
    void Fighting()
    {
        if(furnace)furnace.intensity=3.6f+.6f*Mathf.Sin(Time.time*5)+flare;
        Smoke(.9f);
        PhaseOne();
        if(Brain.Life.HealthPercent<=breachAt)BeginBreach();
        // Nobody left inside: it waits where it is, burning.
        if(!Brain.Target)
        {
            var prey=Party().Where(h=>World.InHall(h.transform.position,0)).OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
            if(prey)Brain.Quarry(prey,prey.transform.position);
        }
    }
    void Fall()
    {
        ClearHazards();Brain.Life.Invulnerable=false;
        for(int i=0;i<(hallLights?.Length??0);i++)if(hallLights[i])hallLights[i].intensity=hallBase[i];
        if(rumble)rumble.pitch=1;
        Now=Phase.Fallen;FellAt=Time.time;
        World.plan.defeated=true;World.plan.awake=false;bound.Clear();
        AudioCuePlayer.Play("ColossusDeath",transform.position+Vector3.up*3,Bus.Combat,.95f,false,20);
        Tremor.Emit(transform.position,45,transform);
    }
    void Fallen()
    {
        if(furnace)furnace.intensity=Mathf.MoveTowards(furnace.intensity,0,Time.deltaTime*.9f);
        if(Time.time-FellAt>2.4f && Time.time-FellAt<2.4f+Time.deltaTime*1.5f)HuntCue.Burst(transform.position+Vector3.up*1.5f,new Color(.5f,.48f,.45f),40,Vector3.up*1.5f);
    }
    void Smoke(float rate)
    {
        if(Time.time<nextSmoke || Brain.Motion==null)return;
        nextSmoke=Time.time+1.6f/Mathf.Max(.1f,rate);
        foreach(var k in new[]{"StackL","StackR"})
            if(Brain.Motion.Joint(k) is Transform stack)HuntCue.Burst(stack.position+stack.up*.6f,new Color(.3f,.29f,.28f),4,Vector3.up*1.5f);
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
        GUI.Label(new Rect(x,y,width,20),Title.ToUpperInvariant()+"    /    "+(Now is Phase.Breaching or Phase.Uncontained?PhaseTwoTitle:Subtitle));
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
