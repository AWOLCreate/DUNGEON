using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase IX milestone 12 (sections 86-88): the Mimic, a creature that passes for a treasure chest.
public sealed class MimicTuning
{
    public static MimicTuning Live=new();
    public bool enabled=true;
    // Chance that a treasury's chest is a Mimic, from the shallowest room that can hold one to the deepest.
    [Range(0,1)] public float chance=.1f,deep=.32f,minDepth=.2f;
    // The signs it gives while it waits. Seconds between small movements and between creaks, and how near a
    // player comes before it stirs once.
    public Vector2 shiver=new(8,17),creak=new(12,26);
    public float notice=4.5f,forget=7.5f,creakRange=9;
    // Degrees the lid rises with each breath, and seconds a breath takes.
    public float breath=1.1f,breathSeconds=4.2f;
    // Standing this close for this long wakes it.
    public float loiter=1.5f,loiterSeconds=6;
    public float ambushSeconds=.35f,wakeSeconds=.95f,settleSeconds=1.3f,restAfter=12;
}

[RequireComponent(typeof(MonsterBrain))]
public sealed class Mimic : MonoBehaviour
{
    public const string Asset="Mimic/Mimic";
    public static readonly PartRule[] Parts={
        new(BodyPart.Plate,.55f,.6f,.5f),new(BodyPart.Gap,1.8f,1.6f,1.6f),new(BodyPart.Joint,1.4f,1.5f,1.4f),new(BodyPart.Limb,.8f,.8f,.8f),new(BodyPart.Body,1,1,1)};
    public static readonly List<Mimic> All=new();
    public bool Disguised {get;private set;}=true;
    public bool Slain=>brain && brain.Life!=null && brain.Life.IsDead;
    public bool Waking=>waking>=0;
    public bool Settling=>settling>=0;
    public int Reveals {get;private set;}
    public int Rests {get;private set;}
    public int Shivers {get;private set;}
    public int Creaks {get;private set;}
    public int Stirred {get;private set;}
    public int Ambushes {get;private set;}
    public int Breaths {get;private set;}
    public float LidLift {get;private set;}
    public string LastCause {get;private set;}="";
    public Vector3 Post {get;private set;}
    public readonly List<ItemDefinition> loot=new();
    public readonly List<LootItemData> forged=new();
    public readonly List<LootItem> Spilled=new();
    public MimicLure lure;
    public BoxCollider shell;
    MonsterBrain brain;
    MonsterVolumes volumes;
    Quaternion facing;
    float waking=-1,wakeFor,nextReach,settling=-1,shivering=-1,nextShiver,nextCreak,near,quietSince,nextLook;
    bool ready,noticed,ambush,spilled,inhaled;
    Health quarry;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        // Wood and gristle: it bleeds little, shrugs poison, and burns well.
        var list=StatusTuning.Live.resist.ToList();
        foreach(var (kind,keep) in new[]{(StatusKind.Bleeding,.5f),(StatusKind.Poisoned,.5f),(StatusKind.Burning,1.5f)})
            if(!list.Any(r=>r.tribe==Tribe.Mimic && r.kind==kind))list.Add(new StatusResistance{tribe=Tribe.Mimic,kind=kind,keep=keep});
        StatusTuning.Live.resist=list.ToArray();
    }
    // Chance that the chest of a room this deep is a Mimic.
    public static float Odds(float depth)
    {
        var t=MimicTuning.Live;
        if(!t.enabled || depth<t.minDepth)return 0;
        return Mathf.Lerp(t.chance,t.deep,Mathf.InverseLerp(t.minDepth,1,depth));
    }
    // Sets one down where a chest would stand.
    public static Mimic Place(Transform parent,string id,Vector3 at,Quaternion face)
    {
        var data=Resources.Load<MonsterDefinition>(Asset);
        if(!data || !data.prefab)return null;
        var o=Instantiate(data.prefab,at,face,parent);
        o.name=id;
        // Like the furniture it passes for, it never changes the floor the dungeon bakes.
        o.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        var m=o.GetComponent<Mimic>();
        m.lure.id=id;
        return m;
    }
    // Where blows land. The shell and the lid turn them; the mouth and the tongue are soft, and the mouth is
    // only there to be hit while it is open.
    public static void Anatomy(MonsterVolumes v,MonsterBrain brain,MonsterMotion motion)
    {
        var body=brain.transform;
        Vector3 P(string n)=>motion.Point(n);
        v.Span("Lid","LidTip",.5f,.36f,BodyPart.Plate);
        v.Track("Shell",()=>P("Body")+motion.Joint("Body").up*.3f,.4f,BodyPart.Plate);
        v.Track("Maw",()=>Vector3.Lerp(P("Body")+motion.Joint("Body").up*.6f,P("LidTip"),.35f),.3f,BodyPart.Gap);
        v.Span("Tongue2","Tongue3",.5f,.15f,BodyPart.Gap);
        v.Span("Tongue4","TongueTip",.5f,.15f,BodyPart.Gap);
        foreach(var s in new[]{"L","R"})
        {
            v.Span("Thigh"+s,"Shin"+s,.5f,.11f,BodyPart.Limb);
            v.Track("Knee"+s,()=>P("Shin"+s),.11f,BodyPart.Joint);
            v.Span("Shin"+s,"Foot"+s,.5f,.09f,BodyPart.Limb);
            v.Span("Haunch"+s,"Calf"+s,.5f,.11f,BodyPart.Limb);
            v.Track("Hock"+s,()=>P("Calf"+s),.11f,BodyPart.Joint);
            v.Span("Calf"+s,"Heel"+s,.5f,.09f,BodyPart.Limb);
        }
    }
    void Awake(){brain=GetComponent<MonsterBrain>();}
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    void OnDestroy(){if(brain && brain.Life!=null){brain.Life.Impact-=Hit;brain.Life.Died-=Die;}}
    void Init()
    {
        if(brain.Motion==null || brain.Life==null)return;
        ready=true;
        volumes=GetComponent<MonsterVolumes>();
        brain.Life.Impact+=Hit;brain.Life.Died+=Die;
        Post=transform.position;facing=transform.rotation;
        var t=MimicTuning.Live;
        nextShiver=Time.time+Random.Range(t.shiver.x,t.shiver.y)*.5f;nextCreak=Time.time+Random.Range(t.creak.x,t.creak.y)*.5f;
        Hide(true);
    }
    // It wears whatever chest the dungeon has (DungeonFixtures.Chest), with a lock of its own. Put on while it lies shut, when its
    // box and its lid are where a chest's are.
    bool dressed;int lain;
    readonly List<GameObject> worn=new();Renderer[] own;
    // Shut it is the chest and nothing else; roused it is its own flesh, whose box and lid are part of it, and the chest it wore is gone.
    void Seem(bool chest)
    {
        if(worn.Count==0)return;
        foreach(var w in worn)if(w)w.SetActive(chest);
        foreach(var r in own)if(r)r.enabled=!chest;
    }
    void Dress()
    {
        if(dressed || !Disguised || waking>=0 || ++lain<3)return;dressed=true;
        var body=brain.Motion.Joint("Body");var lid=brain.Motion.Joint("Lid");if(!body || !lid)return;
        own=brain.visual.GetComponentsInChildren<Renderer>();
        void Wear(string key,Transform to,Vector3 off){var o=DungeonFixtures.Made(key,transform,Vector3.zero);if(!o)return;o.transform.position=body.position+transform.rotation*off;o.transform.rotation=transform.rotation;o.transform.SetParent(to,true);worn.Add(o);}
        Wear("ChestBody",body,Vector3.zero);Wear("ChestLid",lid,new Vector3(0,.6f,-.385f));Wear("MimicLock",lid,new Vector3(0,.6f,-.385f));
        Seem(true);
    }
    void Hide(bool first=false)
    {
        Disguised=true;waking=settling=-1;noticed=false;near=0;
        brain.enabled=false;
        if(shell)shell.enabled=true;
        Seem(true);
        if(volumes)volumes.GapsOpen=false;
        if(!first){Rests++;transform.SetPositionAndRotation(Post,facing);}
    }
    // Shows itself. An ambush is quick and ends in its jaws; woken any other way it is slower to its feet.
    public void Reveal(string why,Health who=null,bool spring=false)
    {
        if(!ready || Slain || !Disguised || waking>=0)return;
        Reveals++;LastCause=why;waking=Time.time;ambush=spring && who;quarry=who;
        if(ambush)Ambushes++;
        var t=MimicTuning.Live;
        wakeFor=ambush?t.ambushSeconds:t.wakeSeconds;
        if(shell)shell.enabled=false;
        Seem(false);
        AudioCuePlayer.Play("MimicReveal",transform.position+Vector3.up*.6f,Bus.World,.7f,false,40);
        HuntCue.Burst(transform.position+Vector3.up*.7f,new Color(.48f,.12f,.17f),12,Vector3.up);
        Stimulus.Emit(transform.position,transform,NoiseKind.Mechanism);
        if(lure)DungeonFixtures.Remember(lure);
    }
    void Hit(CombatImpact hit)
    {
        if(Slain || !Disguised)return;
        var attacker=hit.source?hit.source.GetComponentInParent<Health>():null;
        Reveal("Struck",attacker && attacker!=brain.Life?attacker:null);
    }
    void Die()
    {
        if(spilled)return;
        spilled=true;Disguised=false;waking=settling=-1;
        if(shell)shell.enabled=false;
        Seem(false);
        if(volumes)volumes.GapsOpen=true;
        // What it had swallowed lies where it fell, to be picked up like anything else.
        for(int i=0;i<loot.Count;i++)
        {
            var item=loot[i];
            if(!item || !item.worldPrefab)continue;
            var drop=Instantiate(item.worldPrefab,Lay(i,loot.Count,1.1f),Quaternion.identity,transform.parent);
            drop.name=name+".loot"+i+" "+item.displayName;
            var pickup=drop.GetComponent<LootItem>();
            pickup.SetData(item.Create(item.stackLimit>1?Mathf.Max(1,pickup.quantity):1));
            Spilled.Add(pickup);
        }
        for(int i=0;i<forged.Count;i++)
        {
            var item=forged[i];
            if(item==null || !item.definition || !item.definition.worldPrefab)continue;
            var drop=Instantiate(item.definition.worldPrefab,Lay(i,forged.Count,1.8f),Quaternion.identity,transform.parent);
            drop.name=name+".forged"+i+" "+item.itemName;
            var pickup=drop.GetComponent<LootItem>();
            pickup.SetData(item);
            Spilled.Add(pickup);
        }
        loot.Clear();forged.Clear();
        if(lure)DungeonFixtures.Remember(lure);
    }
    Vector3 Lay(int i,int of,float ahead)=>transform.TransformPoint(new Vector3((i-(of-1)*.5f)*.6f,.5f,ahead));
    static float Flat(Vector3 v){v.y=0;return v.magnitude;}
    void Update()
    {
        if(!ready){Init();if(!ready)return;}
        if(Slain)return;
        var t=MimicTuning.Live;
        if(waking>=0)
        {
            if(Time.time-waking<wakeFor)return;
            waking=-1;Disguised=false;
            brain.enabled=true;quietSince=Time.time;
            if(quarry && !quarry.IsDead)
            {
                if(!ambush || !brain.Ambush(quarry,"Gulp"))brain.Quarry(quarry,quarry.transform.position);
            }
            return;
        }
        if(settling>=0)
        {
            if(Time.time-settling>=t.settleSeconds)Hide();
            return;
        }
        if(Disguised){Dress();Wait(t);return;}
        volumes.GapsOpen=brain.State is HuntState.Prepare or HuntState.Active or HuntState.Recovery or HuntState.Stagger or HuntState.Alert;
        Reach();
        if(brain.Target || brain.Committed || brain.State is HuntState.Investigate or HuntState.Search or HuntState.Listen or HuntState.Alert or HuntState.Flinch or HuntState.Stagger){quietSince=Time.time;return;}
        // Nothing left to eat: back to where it sat, and it folds itself away again.
        if(Time.time-quietSince<t.restAfter)return;
        if((brain.Origin-Post).sqrMagnitude>.04f)brain.Station(Post);
        if(Flat(transform.position-Post)<.6f && brain.State==HuntState.Idle)
        {
            settling=Time.time;brain.enabled=false;
            AudioCuePlayer.Play("MimicSettle",transform.position+Vector3.up*.5f,Bus.World,.5f,false,60);
        }
    }
    // The shared brain only strikes from arm's length. The tongue and the leap are for a quarry it has not yet closed with.
    void Reach()
    {
        if(Time.time<nextReach || !brain.Target || !brain.Seen || brain.Committed || brain.State!=HuntState.Pursue)return;
        float range=Flat(brain.Target.transform.position-transform.position);
        if(range<2.5f || range>3.9f)return;
        if(Vector3.Angle(transform.forward,Vector3.ProjectOnPlane(brain.Target.transform.position-transform.position,Vector3.up))>35)return;
        if(brain.Ambush(brain.Target,range<3.1f && Random.value<.35f?"Crash":"Lash"))nextReach=Time.time+2.5f;
    }
    // Disguised: it breathes, shifts now and then, creaks, and stirs once when someone comes near.
    void Wait(MimicTuning t)
    {
        if(Time.time>=nextShiver){nextShiver=Time.time+Random.Range(t.shiver.x,t.shiver.y);Shiver();}
        if(Time.time>=nextCreak)
        {
            nextCreak=Time.time+Random.Range(t.creak.x,t.creak.y);
            var listener=DungeonParty.Nearest(transform.position);
            if(listener && (listener.transform.position-transform.position).sqrMagnitude<t.creakRange*t.creakRange)
            {
                Creaks++;
                AudioCuePlayer.Play("MimicCreak",transform.position+Vector3.up*.5f,Bus.World,.34f,false,90);
            }
        }
        if(Time.time<nextLook)return;
        float step=Time.time-(nextLook-.2f);
        nextLook=Time.time+.2f;
        Health close=null;float best=float.MaxValue;
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
        {
            if(!p.TryGetComponent<Health>(out var h) || h.IsDead)continue;
            float d=Flat(p.transform.position-transform.position);
            if(d<best && Mathf.Abs(p.transform.position.y-transform.position.y)<3){best=d;close=h;}
        }
        if(close && best<t.notice && !noticed){noticed=true;Stirred++;Shiver();}
        if(best>t.forget)noticed=false;
        near=close && best<t.loiter?near+Mathf.Min(step,.5f):0;
        if(near>=t.loiterSeconds)Reveal("Lingered",close);
    }
    public void Shiver(){if(Disguised && waking<0 && shivering<0){shivering=Time.time;Shivers++;}}
    void LateUpdate()
    {
        if(!ready || Slain)return;
        var m=brain.Motion;var t=MimicTuning.Live;
        if(waking>=0){m.Play("Reveal",Mathf.Clamp01((Time.time-waking)/wakeFor));LidLift=0;return;}
        if(settling>=0){m.Play("Settle",Mathf.Clamp01((Time.time-settling)/t.settleSeconds));return;}
        if(!Disguised)return;
        if(shivering>=0)
        {
            float p=(Time.time-shivering)/.55f;
            if(p>=1)shivering=-1;else{m.Play("Shiver",p);LidLift=4;return;}
        }
        // The first quarter of the shiver is the lid rising four degrees: a breath is a small part of that.
        float wave=.5f-.5f*Mathf.Cos(Time.time*2*Mathf.PI/Mathf.Max(.5f,t.breathSeconds));
        if(wave>.9f && !inhaled){inhaled=true;Breaths++;}
        if(wave<.1f)inhaled=false;
        LidLift=t.breath*wave;
        m.Play("Shiver",.25f*Mathf.Clamp01(LidLift/4));
    }
}

public sealed partial class MonsterBrain
{
    // A bone of its body by name, for whatever needs to know where a part of it is.
    public Transform Bone(string name)=>motion?.Joint(name);
    // Strikes at once at someone within reach, without the circling that comes before a blow.
    public bool Ambush(Health prey,string move)
    {
        if(Life==null || Life.IsDead || !prey || prey.IsDead || data.attacks==null)return false;
        MonsterStrike attack=null;
        foreach(var a in data.attacks)if(a.id==move)attack=a;
        if(attack==null)return false;
        if(reuse.TryGetValue(attack,out float until) && until>Time.time)return false;
        Choose(prey,3);Seen=true;
        var dir=Vector3.ProjectOnPlane(prey.transform.position-transform.position,Vector3.up);
        if(dir.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(dir);
        Enter(HuntState.Prepare);Fresh();Strike=priorMove=attack;attempts++;
        began=Time.time;resolved.Clear();SetOut(attack,0);reuse[attack]=began+attack.Duration+attack.cooldown;
        warning=AudioCuePlayer.Play(attack.id,Eye,Bus.Attacks,.64f,false,25,attack.cue);
        return true;
    }
}
