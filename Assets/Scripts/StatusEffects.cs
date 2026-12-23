using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum StatusKind { Burning, Frostbite, Shocked, Poisoned, Bleeding, Cursed, Silenced, Weakened, Fortified, Blessed, Regeneration, Haste, Wet, Oiled }
public enum ReactionResult { Amplify, Consume, Remove }

// One status. Everything it does is here as data; the bearer only reads it.
[System.Serializable]
public sealed class StatusDefinition
{
    public StatusKind kind;
    public string name="",mark="";
    public bool harmful=true;
    [Min(0)] public float seconds=6;
    // Applying it again refreshes its time and, up to this many, deepens it.
    [Min(1)] public int stacks=1;
    // Every tick it takes (or, negative, gives) this much health for each stack.
    [Min(0)] public float tick;
    public int damage;
    // Multipliers while it lasts; 1 leaves the thing alone.
    public float move=1,dealt=1,taken=1,postureTaken=1;
    // Stamina and mana lost each second (a curse), as shares of nothing: plain points.
    public float staminaDrain,manaDrain;
    public bool blocksMagic;
    public Color colour=Color.white;
}

// When a bearer that has one status receives another.
[System.Serializable]
public sealed class StatusReaction
{
    public StatusKind has,gets;
    public ReactionResult result;
    // Amplify: the incoming status lasts this many times longer and gains a stack. The status it met is used up.
    public float factor=2;
    public string name="";
}

[System.Serializable]
public sealed class StatusResistance
{
    public Tribe tribe;
    public StatusKind kind;
    // Share of the duration kept: 0 immune, 1 unaffected by the resistance.
    [Range(0,1)] public float keep=.5f;
}

public sealed class StatusTuning
{
    public static StatusTuning Live=new();
    public bool enabled=true;
    public StatusDefinition[] defs=
    {
        new(){kind=StatusKind.Burning,name="Burning",mark="Bu",seconds=5,stacks=3,tick=1,damage=3,colour=new Color(1,.45f,.1f)},
        new(){kind=StatusKind.Frostbite,name="Frostbite",mark="Fr",seconds=5,move=.55f,staminaDrain=3,colour=new Color(.6f,.9f,1)},
        new(){kind=StatusKind.Shocked,name="Shocked",mark="Sh",seconds=5,postureTaken=1.5f,colour=new Color(1,.95f,.35f)},
        new(){kind=StatusKind.Poisoned,name="Poisoned",mark="Po",seconds=12,stacks=2,tick=2,damage=2,colour=new Color(.45f,.8f,.2f)},
        new(){kind=StatusKind.Bleeding,name="Bleeding",mark="Bl",seconds=8,stacks=3,tick=1,damage=2,colour=new Color(.75f,.05f,.08f)},
        new(){kind=StatusKind.Cursed,name="Cursed",mark="Cu",seconds=10,manaDrain=3,staminaDrain=2,taken=1.15f,colour=new Color(.6f,.25f,.85f)},
        new(){kind=StatusKind.Silenced,name="Silenced",mark="Si",seconds=6,blocksMagic=true,colour=new Color(.55f,.55f,.6f)},
        new(){kind=StatusKind.Weakened,name="Weakened",mark="We",seconds=8,dealt=.7f,colour=new Color(.6f,.5f,.35f)},
        new(){kind=StatusKind.Fortified,name="Fortified",mark="Fo",harmful=false,seconds=6,taken=.67f,colour=new Color(.75f,.78f,.85f)},
        new(){kind=StatusKind.Blessed,name="Blessed",mark="Be",harmful=false,seconds=30,taken=.85f,tick=3,damage=-2,colour=new Color(1,.93f,.6f)},
        new(){kind=StatusKind.Regeneration,name="Regeneration",mark="Re",harmful=false,seconds=10,tick=1,damage=-3,colour=new Color(.35f,1,.5f)},
        new(){kind=StatusKind.Haste,name="Haste",mark="Ha",harmful=false,seconds=8,move=1.25f,colour=new Color(.4f,1,.9f)},
        new(){kind=StatusKind.Wet,name="Wet",mark="Wt",harmful=false,seconds=12,colour=new Color(.3f,.55f,1)},
        new(){kind=StatusKind.Oiled,name="Oiled",mark="Oi",harmful=false,seconds=15,colour=new Color(.35f,.3f,.2f)},
    };
    public StatusReaction[] reactions=
    {
        new(){has=StatusKind.Wet,gets=StatusKind.Shocked,result=ReactionResult.Amplify,factor=2,name="Conducted"},
        new(){has=StatusKind.Oiled,gets=StatusKind.Burning,result=ReactionResult.Amplify,factor=1.6f,name="Ignited"},
        // Fire dries, water douses: neither stays.
        new(){has=StatusKind.Burning,gets=StatusKind.Wet,result=ReactionResult.Remove,name="Doused"},
        new(){has=StatusKind.Wet,gets=StatusKind.Burning,result=ReactionResult.Consume,name="Steamed"},
        new(){has=StatusKind.Frostbite,gets=StatusKind.Burning,result=ReactionResult.Consume,name="Thawed"},
    };
    public StatusResistance[] resist=
    {
        // The Brute's hide: cuts and poison take half as long on it. A Hound shakes off frost sooner.
        new(){tribe=Tribe.Brute,kind=StatusKind.Bleeding,keep=.5f},
        new(){tribe=Tribe.Brute,kind=StatusKind.Poisoned,keep=.5f},
        new(){tribe=Tribe.Brute,kind=StatusKind.Weakened,keep=.5f},
        new(){tribe=Tribe.Hound,kind=StatusKind.Frostbite,keep=.6f},
    };
    // Nothing that rules the dungeon is helpless: a boss keeps this share of any harmful status's time, and is never silenced.
    [Range(0,1)] public float bossKeep=.4f;
    // A struck posture bar takes this much more when a frostbitten creature is hit by a heavy blow, and the frost breaks.
    public float shatter=1.5f,heavy=1.5f;
    // What abilities leave behind on what they hurt, and what a creature's own blows can leave on a player (kind, chance).
    public (string ability,StatusKind kind)[] abilities=
    {
        ("fireball",StatusKind.Burning),("frost_nova",StatusKind.Frostbite),("chain_lightning",StatusKind.Shocked),("piercing_thrust",StatusKind.Bleeding),("shield_bash",StatusKind.Weakened),
        // Phase X disciplines.
        ("meteor",StatusKind.Burning),("flame_wall",StatusKind.Burning),("ice_lance",StatusKind.Frostbite),("blizzard",StatusKind.Frostbite),("thunderstrike",StatusKind.Shocked),("storm_field",StatusKind.Shocked),("lightning_dash",StatusKind.Shocked),("soul_drain",StatusKind.Weakened),("piercing_assault",StatusKind.Bleeding),("blade_tempest",StatusKind.Bleeding),
    };
    // What a creature's own blow leaves lasts this share of the status's full time: a bite bleeds for four seconds, not eight (RR-008).
    [Range(.1f,1)] public float strikeSeconds=.5f;
    public (Tribe tribe,StatusKind kind,float chance)[] strikes=
    {
        (Tribe.Scavenger,StatusKind.Poisoned,.25f),(Tribe.Hound,StatusKind.Bleeding,.2f),(Tribe.Brute,StatusKind.Weakened,.2f),
    };
    public StatusDefinition For(StatusKind kind){foreach(var d in defs)if(d.kind==kind)return d;return null;}
    public float Keep(MonsterBrain m,StatusDefinition d)
    {
        if(!m || !d.harmful)return 1;
        float keep=1;
        foreach(var r in resist)if(r.tribe==m.data.tribe && r.kind==d.kind)keep=Mathf.Min(keep,r.keep);
        keep=Mathf.Min(keep,CreatureVariants.Keep(m,d.kind));
        return keep;
    }
}

// What one body is carrying. Added the first time anything is applied to it; players and creatures use the same one.
public sealed class StatusBearer : MonoBehaviour
{
    sealed class Held {public StatusDefinition rule;public float until,nextTick;public int stacks;public string source="";public Transform owner;}
    // Section 37: the player (or player-owned thing) a status belongs to, so its ticks are that player's damage. Set by a
    // caller around Apply; otherwise the player whose blow on this body has just landed (KillCredit.RecentStriker). Null: nobody's.
    public static Transform Owner;
    public Transform OwnerOf(StatusKind kind)=>Find(kind)?.owner;
    // Attribution (section 31): who or what caused a status, set by the caller around Apply. Read with Source(kind).
    public static string Cause;
    public string Source(StatusKind kind)=>Find(kind)?.source??"";
    readonly List<Held> held=new();
    Health life;
    MonsterBrain brain;
    CombatController combat;
    WeightMovement feet;
    float[] pace;
    float nextMark;
    // Counters the tests read.
    public int Reactions {get;private set;}
    // True only while a status tick is being dealt (HitReaction tells ticks from blows by it).
    public static bool Ticking {get;private set;}
    public int Resisted {get;private set;}
    public string LastReaction {get;private set;}="";
    public static StatusBearer Of(Component who,bool make=true)
    {
        if(!who)return null;
        var life=who.GetComponentInParent<Health>();
        if(!life)return null;
        if(life.TryGetComponent<StatusBearer>(out var b))return b;
        return make?life.gameObject.AddComponent<StatusBearer>():null;
    }
    void Awake()
    {
        life=GetComponent<Health>();brain=GetComponent<MonsterBrain>();combat=GetComponent<CombatController>();feet=GetComponent<WeightMovement>();
    }
    Held Find(StatusKind kind){foreach(var h in held)if(h.rule.kind==kind)return h;return null;}
    public bool Has(StatusKind kind)=>Find(kind)!=null;
    public int Stacks(StatusKind kind)=>Find(kind)?.stacks??0;
    public float Left(StatusKind kind){var h=Find(kind);return h==null?0:Mathf.Max(0,h.until-Time.time);}
    public int Count=>held.Count;
    public IEnumerable<StatusKind> All=>held.Select(h=>h.rule.kind);
    public static bool Apply(Component who,StatusKind kind,float scale=1)
    {
        var b=StatusTuning.Live.enabled && !DungeonParty.Guest?Of(who):null;
        return b && b.Give(kind,scale);
    }
    // Returns whether the bearer now has it.
    public bool Give(StatusKind kind,float scale=1)
    {
        var rules=StatusTuning.Live;var rule=rules.For(kind);
        if(rule==null || !life || life.IsDead || scale<=0)return false;
        float keep=rules.Keep(brain,rule);
        // Neither an ordinary creature nor a player: the Sovereign and his like.
        if(!brain && !combat && rule.harmful)keep=rule.kind==StatusKind.Silenced?0:rules.bossKeep;
        if(keep<=0){Resisted++;Tell("Immune");return false;}
        if(keep<1)Resisted++;
        // Section 31: a player's worn armour shortens a wound (Inventory defense 0..0.8, up to InjuryTuning.armourBleed).
        if(kind==StatusKind.Bleeding && combat && TryGetComponent<Inventory>(out var worn))
            keep*=1-Mathf.Clamp(worn.Defense,0,.8f)*InjuryTuning.Live.armourBleed;
        // What a player wears against its kind shortens it, or draws it out (DamageTypes).
        if(combat && rule.harmful)keep*=DamageKinds.Feels(this,DamageKinds.Of(kind));
        float seconds=rule.seconds*scale*keep;int add=1;
        // One reaction at most for each application, and a reaction never applies anything further: nothing can chain.
        foreach(var r in rules.reactions)
        {
            if(r.gets!=kind || !Has(r.has))continue;
            Reactions++;LastReaction=r.name;Tell(r.name);FxBody.React(this,r.name);
            Drop(r.has);
            if(r.result==ReactionResult.Remove)return false;
            if(r.result==ReactionResult.Consume)return false;
            seconds*=r.factor;add=2;
            break;
        }
        var h=Find(kind);
        if(h==null){h=new Held{rule=rule,nextTick=Time.time+rule.tick};held.Add(h);Begin(rule);FxBody.Gain(this,rule);}
        h.until=Mathf.Max(h.until,Time.time+seconds);
        h.stacks=Mathf.Min(rule.stacks,h.stacks+add);
        if(!string.IsNullOrEmpty(Cause))h.source=Cause;
        if(rule.harmful){var by=Owner?Owner:KillCredit.RecentStriker(life);if(by)h.owner=by;}
        if(brain==null && rule.harmful)Tell(rule.name);
        return true;
    }
    public bool Clear(StatusKind kind){if(!Has(kind))return false;Drop(kind);return true;}
    // Purification: everything harmful goes; what helps stays.
    public int Cleanse()
    {
        int n=0;
        for(int i=held.Count-1;i>=0;i--)if(held[i].rule.harmful){Drop(held[i].rule.kind);n++;}
        if(n>0)FxBody.Cleansed(this);
        return n;
    }
    public static int Cleanse(Component who){var b=Of(who,false);return b?b.Cleanse():0;}
    void Tell(string text){if(combat && Application.isPlaying)combat.Notice(text);}
    void Begin(StatusDefinition rule)
    {
        if(rule.kind==StatusKind.Fortified && combat && !combat.Fortified)combat.Fortify(1-rule.taken,rule.seconds);
        if(rule.kind==StatusKind.Blessed && combat && !combat.Fortified)combat.Fortify(1-rule.taken,rule.seconds);
        Pace();
    }
    void Drop(StatusKind kind)
    {
        held.RemoveAll(h=>h.rule.kind==kind);FxBody.Leave(this,kind);
        if(kind==StatusKind.Frostbite && brain)brain.ClearSlow();
        Pace();
    }
    // The product of every held status's multiplier of one sort.
    float Product(System.Func<StatusDefinition,float> pick){float p=1;foreach(var h in held)p*=pick(h.rule);return p;}
    public float Move=>Product(d=>d.move);
    // Something other than a status holding the bearer back (a drawn bow). One writer at a time.
    public float Hinder {get;private set;}=1;
    // Standing in deep water (CathedralTide), apart from Hinder so a drawn bow and the tide never undo each other.
    public float Wade {get;private set;}=1;
    public void SetWade(float pace){if(Mathf.Approximately(pace,Wade))return;Wade=pace;Pace();}
    public void SetHinder(float pace){if(Mathf.Approximately(pace,Hinder))return;Hinder=pace;Pace();}
    public float Dealt=>Product(d=>d.dealt);
    public float Taken=>Product(d=>d.taken);
    public float PostureTaken=>Product(d=>d.postureTaken);
    public bool Silent=>held.Any(h=>h.rule.blocksMagic);
    public static float DealtBy(Component who){var b=Of(who,false);return b?b.Dealt:1;}
    public static bool Silenced(Component who){var b=Of(who,false);return b && b.Silent;}
    // A player's pace: slowed through the load system's own multiplier, quickened by lifting its speeds while haste lasts.
    void Pace()
    {
        if(!feet)return;
        float move=Move*Mathf.Clamp(Hinder,.2f,1)*Mathf.Clamp(Wade,.2f,1);
        feet.SetEnvironmentalMoveMultiplier(Mathf.Min(1,move));
        pace??=new[]{feet.normalMoveSpeed,feet.mediumMoveSpeed,feet.heavyMoveSpeed,feet.normalSprintSpeed,feet.mediumSprintSpeed,feet.heavySprintSpeed};
        float lift=Mathf.Max(1,move);
        feet.normalMoveSpeed=pace[0]*lift;feet.mediumMoveSpeed=pace[1]*lift;feet.heavyMoveSpeed=pace[2]*lift;
        feet.normalSprintSpeed=pace[3]*lift;feet.mediumSprintSpeed=pace[4]*lift;feet.heavySprintSpeed=pace[5]*lift;
    }
    void Update()
    {
        if(held.Count==0)return;
        if(!life || life.IsDead){while(held.Count>0)Drop(held[0].rule.kind);return;}
        for(int i=held.Count-1;i>=0;i--)
        {
            var h=held[i];var rule=h.rule;
            if(Time.time>=h.until){Drop(rule.kind);continue;}
            if(brain && rule.move<1)brain.Slow(rule.move,.3f);
            if(combat)
            {
                if(rule.staminaDrain>0)combat.SpendStamina(rule.staminaDrain*Time.deltaTime);
                if(rule.manaDrain>0)combat.SpendMana(Mathf.Min(combat.Mana,rule.manaDrain*Time.deltaTime));
            }
            if(rule.tick<=0 || rule.damage==0 || Time.time<h.nextTick)continue;
            h.nextTick=Time.time+rule.tick;
            int amount=rule.damage*h.stacks;
            if(amount<0)life.RestoreHealth(Mathf.Min(-amount,life.maxHealth-life.CurrentHealth));
            else
            {
                // What a curse or a weakness adds to a blow it adds to a burn as well.
                // Ticking: a status tick is not a blow (no flinch, no stagger: section 26).
                Ticking=true;var outer=Health.Dealer;Health.Dealer=h.owner;
                try{life.TakeDamage(Mathf.Max(1,Mathf.RoundToInt(amount*(brain?Taken:1))));}
                finally{Ticking=false;Health.Dealer=outer;}
                if(life.IsDead)return;
            }
        }
        // Each status has a look of its own while it lasts (FxBody); the coloured flecks below are the fallback.
        if(Fx.On && Application.isPlaying){foreach(var h in held)FxBody.Carry(this,h.rule,h.stacks);return;}
        if(Time.time<nextMark || held.Count==0 || !Application.isPlaying)return;
        nextMark=Time.time+.45f;
        // Each status shows in its own colour on the body that carries it, one after another.
        var show=held[(int)(Time.time/.45f)%held.Count].rule;
        var body=transform.position+Vector3.up*(brain?brain.data.height*.6f:1.1f);
        HuntCue.Burst(body,show.colour,3,Vector3.up);
    }
    // A blow has landed on a creature: what its statuses add to the posture it costs. True when that alone broke it.
    public static bool Struck(MonsterBrain m,CombatImpact hit)
    {
        var b=Of(m,false);
        if(!b || b.held.Count==0 || hit.pressure<=0)return false;
        var rules=StatusTuning.Live;
        float more=b.PostureTaken-1;
        CombatController striker=null;
        if(hit.source)hit.source.TryGetComponent(out striker);
        bool heavy=hit.pressure>=rules.heavy || striker && striker.ComboIndex<0 && hit.kind!="Magic";
        if(b.Has(StatusKind.Frostbite) && heavy)
        {
            more+=rules.shatter-1;
            b.Reactions++;b.LastReaction="Shattered";
            b.Drop(StatusKind.Frostbite);
            if(!FxBody.Shattered(hit.point,hit.direction))HuntCue.Burst(hit.point,rules.For(StatusKind.Frostbite).colour,16,-hit.direction);
            if(striker)striker.Notice("Shattered");
        }
        return more>0 && m.posture.Add((striker && striker.ComboIndex<0?m.posture.heavy:m.posture.light)*hit.pressure*more,hit.point);
    }
    // A creature's blow has drawn blood from a player.
    public static void Bitten(MonsterBrain m,Health victim,System.Random dice=null)
    {
        if(!m || !victim || victim.IsDead)return;
        CreatureVariants.Bitten(m,victim,dice);
        foreach(var s in StatusTuning.Live.strikes)
            if(s.tribe==m.data.tribe && (dice!=null?dice.NextDouble():Random.value)<s.chance){Cause=m.data.tribe.ToString();try{Apply(victim,s.kind,StatusTuning.Live.strikeSeconds);}finally{Cause=null;}}
    }
    public static void FromAbility(Component target,string ability)
    {
        foreach(var a in StatusTuning.Live.abilities)if(a.ability==ability){Cause=ability;try{Apply(target,a.kind);}finally{Cause=null;}}
    }
    // The local player's own statuses, each a square of its own colour with its mark and the seconds left.
    void OnGUI()
    {
        if(brain || held.Count==0 || DungeonParty.Local<PlayerAttack>()?.gameObject!=gameObject)return;
        float x=Screen.width*.5f-held.Count*23,y=Screen.height-118;
        var keep=GUI.color;
        foreach(var h in held)
        {
            GUI.color=h.rule.colour;
            GUI.DrawTexture(new Rect(x,y,42,42),Texture2D.whiteTexture);
            GUI.color=h.rule.colour.grayscale>.55f?Color.black:Color.white;
            GUI.Label(new Rect(x+4,y+2,40,20),h.rule.mark+(h.stacks>1?" x"+h.stacks:""));
            GUI.Label(new Rect(x+4,y+20,40,20),Mathf.CeilToInt(h.until-Time.time)+"s");
            x+=46;
        }
        GUI.color=keep;
    }
}

public enum ZoneKind { Water, Oil, Fire }

// A patch of floor that does something to whoever stands in it: a puddle wets, spilt oil clings, fire burns.
// Oil that meets fire (a burning body, or a fire spell landing in it) catches once, burns for a while, and is gone.
public sealed class StatusZone : MonoBehaviour
{
    public static readonly List<StatusZone> All=new();
    public ZoneKind kind;
    [Min(.3f)] public float radius=1.8f;
    // A fire burns this long. Zero for water and oil: they stay.
    public float seconds;
    public Renderer skin;
    public int Ignitions {get;private set;}
    // Who lit it (a caster), when anyone did.
    public Transform owner;
    float until,next;
    Light glow;object wall;
    void OnEnable(){All.Add(this);if(kind==ZoneKind.Fire && seconds>0)until=Time.time+seconds;}
    void OnDisable(){All.Remove(this);Fx.Forget(this);}
    public static readonly Color Flame=new(1,.5f,.12f);
    StatusKind Gives=>kind==ZoneKind.Water?StatusKind.Wet:kind==ZoneKind.Oil?StatusKind.Oiled:StatusKind.Burning;
    bool Inside(Vector3 at){var d=at-transform.position;return new Vector2(d.x,d.z).sqrMagnitude<=radius*radius && Mathf.Abs(d.y)<2;}
    public bool Ignite()
    {
        if(kind!=ZoneKind.Oil)return false;
        kind=ZoneKind.Fire;Ignitions++;seconds=seconds>0?seconds:8;until=Time.time+seconds;
        if(skin)skin.sharedMaterial=Interactable.Glow(Flame);
        glow=new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(transform,false);glow.transform.localPosition=Vector3.up*.6f;
        glow.type=LightType.Point;glow.color=Flame;glow.range=radius*3;glow.intensity=3;glow.shadows=LightShadows.None;
        if(Application.isPlaying)
        {
            AudioCuePlayer.Play("Primed",transform.position,Bus.Environment,.8f);
            Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Magic);
        }
        LightProbe.Refresh();
        return true;
    }
    // A fire spell has landed: any oil it reaches catches.
    // by: whoever cast it. The fire that catches is theirs (section 37: what it burns is their damage).
    public static int Kindle(Vector3 at,float reach,Transform by=null)
    {
        int n=0;
        foreach(var z in All.ToArray())
            if(z.kind==ZoneKind.Oil && Vector3.ProjectOnPlane(z.transform.position-at,Vector3.up).magnitude<=reach+z.radius && z.Ignite()){n++;if(by)z.owner=by;}
        return n;
    }
    void Update()
    {
        if(kind==ZoneKind.Fire && Application.isPlaying){FxMagic.Stand(this,transform.position,Flame,radius);if(name=="Flame Wall")FxCast.Area(wall??=new object(),"flame_wall",transform.position,radius*.8f,Flame);}   // flames over the whole of it, for everyone
        if(DungeonParty.Guest)return;
        if(kind==ZoneKind.Fire && Time.time>=until){LightProbe.Refresh();Destroy(gameObject);return;}
        if(Time.time<next)return;
        next=Time.time+.4f;
        bool lit=false;
        // Backwards over the kept list (R49.10): a status that kills may take its bearer off the list as it is read.
        for(int at=Health.Active.Count-1;at>=0;at--)
        {
            if(at>=Health.Active.Count)continue;
            var life=Health.Active[at];
            if(!life)continue;
            if(life.IsDead || !Inside(life.transform.position))continue;
            var b=StatusBearer.Of(life,false);
            // Fire walked into oil sets it alight, before the oil can cling to what carried the fire in.
            if(kind==ZoneKind.Oil && b && b.Has(StatusKind.Burning)){lit=true;continue;}
            // Section 37: a fire somebody lit is theirs (owner); a puddle or a fire nobody owns is the dungeon's.
            var outer=StatusBearer.Owner;StatusBearer.Owner=owner;
            try{StatusBearer.Apply(life,Gives);}finally{StatusBearer.Owner=outer;}
        }
        if(lit)Ignite();
        if(kind==ZoneKind.Fire && Application.isPlaying && !Fx.On)HuntCue.Burst(transform.position+Vector3.up*.3f,Flame,6,Vector3.up);
    }
    public static StatusZone Make(Transform parent,string id,Vector3 at,ZoneKind kind,float radius=1.8f)
    {
        var o=new GameObject(id);
        o.transform.SetParent(parent,true);o.transform.position=at;
        o.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild=true;
        var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ColliderStrip.Strip(disc);
        disc.transform.SetParent(o.transform,false);
        disc.transform.localPosition=Vector3.up*.012f;disc.transform.localScale=new Vector3(radius*2,.006f,radius*2);
        var ren=disc.GetComponent<Renderer>();
        ren.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var m=kind==ZoneKind.Fire?Interactable.Glow(Flame):Resources.Load<Material>(kind==ZoneKind.Oil?"Hunt/Ink":"Hunt/Night");
        if(m)ren.sharedMaterial=m;
        o.SetActive(false);
        var zone=o.AddComponent<StatusZone>();
        zone.kind=kind;zone.radius=radius;zone.skin=ren;zone.seconds=kind==ZoneKind.Fire?8:0;
        o.SetActive(true);
        return zone;
    }
}
