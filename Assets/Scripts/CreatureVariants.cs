using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase IX M11: creature variants. A variant is a row of data laid over one of the base creatures: what it wears, how
// its body is weighed, how it thinks, the tricks it has, what is carved from it and where it may be met. Nothing here
// is a second copy of a creature; the base definition is cloned and changed, and one component carries the tricks.
// Six of them have a body of their own (CreatureBody). Without it they are the base creature, dressed and tinted.
[Serializable]
public sealed class VariantSpoil
{
    public string item;
    public int min=1,max=1;
    public float chance=1;
    public VariantSpoil(string key,float odds=1,int least=1,int most=1){item=key;chance=odds;min=least;max=most;}
}
[Serializable]
public sealed class VariantResist
{
    public StatusKind kind;
    public float keep;
    public VariantResist(StatusKind k,float share){kind=k;keep=share;}
}
[Serializable]
public sealed class VariantDefinition
{
    public string id,title,role;
    public Tribe tribe;
    // Body: multiples of the base creature.
    public float scale=1,hp=1,poise=1,speed=1,damage=1,resist;
    public Color tint=Color.white;
    [Range(0,1)] public float tintStrength;
    // Worn pieces, Resources/Variants/<Piece>__<Bone>.
    public string[] pieces={};
    public PartRule[] parts={};
    // Mind: below zero leaves the base creature's own value.
    public float caution=-1,fleeAt=-1,fleeSeconds=-1,nerve=-1,stalk=-1,stalkSeconds=-1,lightShy=-1,darkSight=-1,callRange=-1,ambush=-1,ambushSeconds=-1,territory=-1,fickle=-1,preyOnWounded=-1;
    // Share of a blow from the front turned aside while it is not itself striking or reeling, and the arc that counts as the front.
    [Range(0,1)] public float guard;
    public float guardArc=120;
    // Chance that a strike it has wound up is abandoned for a step aside.
    [Range(0,1)] public float feint;
    // Chance to break away after a strike of its own; a stalker melts back to stalking.
    [Range(0,1)] public float slip;
    // The pack within this many metres comes at its call and loses heart at its death.
    public float rally;
    public float routSeconds=4;
    // How much of itself it loses in the dark (never its eyes), the light that shows it whole, and what a blow is worth while it stands in that light.
    [Range(0,1)] public float fade;
    public float glare=.05f,glareHurt=1;
    public float dazzleSeconds=6;
    // Every strike carries at least this much armour, turns this much as fast, and takes this much longer to recover from.
    public float armor,commit=1,recover=1;
    // Its named strike throws a ring through the floor: metres, damage, and the calm ground at the middle.
    public string quakeStrike="";
    public float quake,quakeInner=1;
    public int quakeDamage;
    // What its blows leave, and what will not take on it.
    public bool inflict;
    public StatusKind inflicts;
    [Range(0,1)] public float inflictChance;
    public VariantResist[] resists={};
    public float pitch=1;
    public Color glow=Color.clear;
    public float glowRange;
    public VariantSpoil[] spoils={};
    // Where: least depth (0 gate, 1 bottom), least expedition day, chance in a den that qualifies, more each further day, more at night arrivals.
    public float fromDepth,chance,perDay,arrival;
    public int fromDay=1;
    public bool darkOnly,leads;
}

[Serializable]
public sealed class VariantTuning
{
    public static VariantTuning Live=new();
    public bool enabled=true;
    public float chanceCap=.6f;
    public VariantDefinition[] table=
    {
        new(){id="armored",title="Armored Scavenger",tribe=Tribe.Scavenger,role="A line-holder: stands in the doorway in scavenged plate and turns blows from the front. Strike its bare limbs, get behind it, or punish it while it swings.",
            hp=1.35f,poise=1.5f,speed=.86f,resist=.25f,pieces=new[]{"ScavHelm__Head","ScavPlate__Chest","ScavPauldronL__ArmL","ScavPauldronR__ArmR"},
            parts=new[]{new PartRule(BodyPart.Body,.55f,.6f,.5f),new PartRule(BodyPart.Head,.8f,.8f,.8f),new PartRule(BodyPart.Limb,1.4f,1.3f,1.3f)},
            caution=.15f,fleeAt=.12f,nerve=6,guard=.6f,pitch=.88f,
            spoils=new[]{new VariantSpoil("ScrapPlate",1,1,2)},fromDepth=.15f,chance=.22f,perDay=.04f,arrival=.1f},
        new(){id="trickster",title="Scavenger Trickster",tribe=Tribe.Scavenger,role="A harasser: feints, strikes when a back is turned, and is gone again. Frail when caught.",
            hp=.8f,poise=.8f,speed=1.24f,scale=.92f,pieces=new[]{"TrickHood__Head","TrickMantle__Chest","TrickCapeL__ArmL","TrickCapeR__ArmR"},
            caution=.85f,fleeAt=.55f,fleeSeconds=3.5f,nerve=1.2f,ambush=9,ambushSeconds=18,fickle=2,preyOnWounded=1.5f,feint=.45f,slip=.55f,pitch=1.22f,
            spoils=new[]{new VariantSpoil("TrickCharm",.8f)},fromDepth=.1f,chance=.2f,perDay=.03f,arrival=.12f},
        new(){id="alpha",title="Alpha Hollow Hound",tribe=Tribe.Hound,role="A pack leader: larger than its pack, calls them in from far off, and they break when it falls.",
            scale=1.32f,hp=1.9f,poise=1.6f,speed=1.04f,damage=1.25f,resist=.3f,tint=new Color(.5f,.42f,.4f),tintStrength=.45f,pieces=new[]{"AlphaMane__Withers","AlphaRidge__Spine","AlphaCrest__Skull"},
            caution=.3f,callRange=26,territory=9,stalkSeconds=3,rally=24,pitch=.7f,leads=true,
            spoils=new[]{new VariantSpoil("AlphaFang",1,1,2)},fromDepth=.4f,chance=.24f,perDay=.05f,arrival=.15f},
        new(){id="shadow",title="Shadow Hound",tribe=Tribe.Hound,role="A stalker of dark rooms: all but unseen out of the light except for its eyes, shown whole and hurt worse in it, and never where it was a moment ago.",
            hp=.85f,speed=1.1f,tint=new Color(.07f,.06f,.1f),tintStrength=.9f,pieces=new[]{"ShadowEyes__Skull","ShadowMane__Withers","ShadowRags__Croup","ShadowTail__Plume","ShadowHeelL__HockL","ShadowHeelR__HockR"},
            caution=.75f,stalk=8.5f,stalkSeconds=9,lightShy=1,darkSight=1,nerve=1.5f,slip=.6f,fade=.86f,glare=.05f,glareHurt=1.35f,pitch=1.12f,
            spoils=new[]{new VariantSpoil("ShadowPelt",.9f)},fromDepth=.45f,chance=.3f,perDay=.04f,arrival=.2f,darkOnly=true},
        new(){id="ancient",title="Ancient Grave Brute",tribe=Tribe.Brute,role="A siege piece: slower to turn and to recover, but nothing short of a break stops its blows, and its smash throws a ring through the floor.",
            hp=1.4f,poise=1.3f,speed=.9f,damage=1.15f,tint=new Color(.42f,.47f,.36f),tintStrength=.5f,pieces=new[]{"AncientCairnL__ArmL","AncientCairnR__ArmR","AncientCrown__Head","AncientSpine__Chest"},
            armor=26,commit=.55f,recover=1.25f,quakeStrike="Smash",quake=4.2f,quakeInner=1.1f,quakeDamage=18,pitch=.78f,
            resists=new[]{new VariantResist(StatusKind.Bleeding,0),new VariantResist(StatusKind.Poisoned,0)},
            spoils=new[]{new VariantSpoil("Heartstone")},fromDepth=.68f,chance=.22f,perDay=.05f},
        new(){id="cursed",title="Cursed Grave Brute",tribe=Tribe.Brute,role="A corrupter: rune-glass through its back, a curse in every blow that lands, and little that fire, frost or storm can do to it.",
            hp=1.15f,tint=new Color(.3f,.16f,.42f),tintStrength=.55f,pieces=new[]{"CursedShards__Chest","CursedBrand__Head"},
            inflict=true,inflicts=StatusKind.Cursed,inflictChance=1,pitch=.6f,glow=new Color(.7f,.42f,1),glowRange=5,
            resists=new[]{new VariantResist(StatusKind.Cursed,0),new VariantResist(StatusKind.Burning,.4f),new VariantResist(StatusKind.Frostbite,.4f),new VariantResist(StatusKind.Shocked,.4f)},
            spoils=new[]{new VariantSpoil("CursedMarrow",1,1,2)},fromDepth=.78f,chance=.2f,perDay=.06f,fromDay=2},
        // The Drowned Cathedral's two (CathedralDens gives them their rooms). At the end of the table: each kind has its own dice.
        new(){id="precentor",title="The Precentor",tribe=Tribe.Penitent,role="A choir leader: walks at the head of the file under a crown of candles, with a yoke of bells. Roused, it calls every one of them in; when it falls they break.",
            scale=1.14f,hp=2.1f,poise=1.7f,speed=1.05f,damage=1.2f,resist=.15f,tint=new Color(.62f,.60f,.52f),tintStrength=.25f,pieces=new[]{"PrecentorCrown__Head","PrecentorYoke__Chest"},
            callRange=26,rally=24,pitch=.74f,leads=true,glow=new Color(1,.72f,.38f),glowRange=6,
            spoils=new[]{new VariantSpoil("BellBronze",1,1,2),new VariantSpoil("GoldSeam",.6f)},fromDepth=.3f,chance=.24f,perDay=.06f},
        new(){id="elder",title="The Drowned Elder",tribe=Tribe.SluiceEel,role="An eel older than the flood: half as long again as the others, a torn sail down its back and somebody's trident still in it. The sail shows over the water before it does.",
            scale=1.4f,hp=2,poise=1.8f,speed=.95f,damage=1.3f,resist=.2f,tint=new Color(.34f,.40f,.34f),tintStrength=.45f,pieces=new[]{"EelSailA__Coil0","EelSailB__Coil1","EelSailC__Coil2","EelSailD__Coil3","EelSailE__Coil4","EelSpear__Coil1","EelCrown__Skull"},
            recover=1.15f,armor=12,pitch=.66f,resists=new[]{new VariantResist(StatusKind.Bleeding,.5f)},
            spoils=new[]{new VariantSpoil("EelSkin",1,1,2),new VariantSpoil("RoseGlass",1,1,2),new VariantSpoil("BlackPearl",.12f)},fromDepth=.35f,chance=.16f,perDay=.05f},
    };
    public VariantDefinition For(string id)=>table.FirstOrDefault(v=>v.id==id);
}

public static class CreatureVariants
{
    static readonly Dictionary<(MonsterDefinition,string),MonsterDefinition> made=new();
    static readonly Dictionary<MonsterDefinition,VariantDefinition> rules=new();
    static readonly MethodInfo copy=typeof(object).GetMethod("MemberwiseClone",BindingFlags.NonPublic|BindingFlags.Instance);
    static Transform hold;
    public static int Picked {get;private set;}
    public static VariantDefinition Of(MonsterDefinition d)=>d && rules.TryGetValue(d,out var v)?v:null;
    // What is carved from one: the variants' own spoils, or for the cathedral's the cathedral's.
    public static ItemDefinition Spoil(string key){var i=Resources.Load<ItemDefinition>("Variants/"+key);return i?i:Resources.Load<ItemDefinition>("World/Cathedral/Creatures/"+key);}
    // The base creature with the variant laid over it. One per variant for as long as the game runs.
    public static MonsterDefinition Make(MonsterDefinition origin,string id)
    {
        var v=VariantTuning.Live.For(id);
        if(!origin || v==null || v.tribe!=origin.tribe)return origin;
        if(made.TryGetValue((origin,id),out var d) && d)return d;
        d=Object.Instantiate(origin);var own=CreatureBody.Of(id);
        d.name=origin.name+" "+v.id;d.title=v.title;
        // It moves by its origin's poses. (Looked for under the new name there are none: in a build every variant stood in one
        // pose for good, and died standing.)
        d.motion=origin.motion.Length>0?origin.motion:origin.borrowed?origin.frame.ToString():origin.name;
        if(own){d.motion=own.motion;d.prefab=own.prefab;d.clips=own.clips;d.flesh=own.flesh;if(own.links.Length>0)d.links=own.links;}
        d.hp=Mathf.Max(1,Mathf.RoundToInt(origin.hp*v.hp));d.poise=origin.poise*v.poise;d.speed=origin.speed*v.speed;d.tread=origin.tread*v.speed/Mathf.Max(.1f,v.scale);
        // Its own gaits are not made for its origin's speed.
        if(own && own.Tread(d.speed,v.scale) is float held && held>0)d.tread=held;
        d.resist=Mathf.Clamp(origin.resist+v.resist,0,.95f);d.radius=origin.radius*v.scale;d.height=origin.height*v.scale;
        if(v.parts.Length>0)d.parts=v.parts;
        void Set(ref float field,float value){if(value>=0)field=value;}
        Set(ref d.caution,v.caution);Set(ref d.fleeAt,v.fleeAt);Set(ref d.fleeSeconds,v.fleeSeconds);Set(ref d.nerve,v.nerve);Set(ref d.stalk,v.stalk);Set(ref d.stalkSeconds,v.stalkSeconds);
        Set(ref d.lightShy,v.lightShy);Set(ref d.darkSight,v.darkSight);Set(ref d.callRange,v.callRange);Set(ref d.ambush,v.ambush);Set(ref d.ambushSeconds,v.ambushSeconds);
        Set(ref d.territory,v.territory);Set(ref d.fickle,v.fickle);Set(ref d.preyOnWounded,v.preyOnWounded);
        d.attacks=origin.attacks.Select(a=>
        {
            var s=(MonsterStrike)copy.Invoke(a,null);
            s.damage=Mathf.Max(1,Mathf.RoundToInt(a.damage*v.damage));
            s.reach=a.reach*v.scale;s.radius=a.radius*v.scale;s.minimum=a.minimum*v.scale;s.advance=a.advance*v.scale;
            if(own && a.Travels && System.Array.Find(own.courses,c=>c.blow==a.id) is CreatureBody.Course went && went.way.Length==a.way.Length)s.way=went.way;
            if(v.scale!=1 && s.Travels)s.way=s.way.Select(p=>new Vector3(p.x*v.scale,p.y*v.scale,p.z)).ToArray();
            s.armor=Mathf.Max(a.armor,v.armor);s.turn=a.turn*v.commit;s.recovery=a.recovery*v.recover;s.drawn=v.recover;
            return s;
        }).ToArray();
        d.sidePace=(own && own.side>0?own.side:origin.sidePace)*v.scale;d.backPace=(own && own.back>0?own.back:origin.backPace)*v.scale;
        if(own && own.antics.Length>0)d.antics=own.antics;
        if(v.scale!=1 && d.antics!=null)d.antics=d.antics.Select(a=>new MonsterAntic{id=a.id,seconds=a.seconds,minimum=a.minimum*v.scale,maximum=a.maximum*v.scale,cooldown=a.cooldown,weight=a.weight,near=a.near,dodge=a.dodge,into=a.into,
            way=a.way.Select(p=>new Vector3(p.x*v.scale,p.y*v.scale,p.z)).ToArray()}).ToArray();
        var spoils=new List<Harvest>(origin.harvest??new Harvest[0]);
        foreach(var s in v.spoils)
        {
            var item=Spoil(s.item);
            if(item)spoils.Add(new Harvest{item=item,min=s.min,max=s.max,chance=s.chance,guaranteed=s.chance>=1});
        }
        d.harvest=spoils.ToArray();
        made[(origin,id)]=d;rules[d]=v;
        return d;
    }
    // A stream of its own for each den. Neighbouring seeds of System.Random open on neighbouring numbers, so the seed is stirred first.
    public static System.Random Stream(int seed,int day,int room)
    {
        unchecked
        {
            uint h=(uint)seed*2654435761u^(uint)day*2246822519u^(uint)room*3266489917u;
            h^=h>>15;h*=2246822519u;h^=h>>13;h*=3266489917u;h^=h>>16;
            return new System.Random((int)h);
        }
    }
    public static MonsterDefinition Base(Tribe tribe){var d=Resources.Load<MonsterDefinition>("Hunt/"+tribe);return d?d:Resources.Load<MonsterDefinition>("World/Cathedral/Creatures/"+tribe);}
    public static MonsterDefinition Make(Tribe tribe,string id)=>Make(Base(tribe),id);
    // Which variants a den at this depth on this day could hold, and the odds of each.
    public static float Odds(VariantDefinition v,float depth,int day,bool dark,bool arrival)
    {
        if(depth<v.fromDepth || day<v.fromDay || v.darkOnly && !dark)return 0;
        return Mathf.Min(VariantTuning.Live.chanceCap,v.chance+v.perDay*Mathf.Max(0,day-v.fromDay)+(arrival?v.arrival:0));
    }
    // Chooses for a den. A variant that leads takes the first place only and leaves the rest of the den as it was.
    public static MonsterDefinition Pick(MonsterDefinition origin,float depth,int day,System.Random rng,bool dark,bool arrival,out MonsterDefinition leader)
    {
        leader=null;
        var rule=VariantTuning.Live;
        if(!rule.enabled || !origin || rng==null)return origin;
        foreach(var v in rule.table)
        {
            if(v.tribe!=origin.tribe)continue;
            // One roll for each candidate, whether or not it qualifies, so that a den's draw does not shift when the rules do.
            double roll=rng.NextDouble();
            if(roll>=Odds(v,depth,day,dark,arrival)*ExpeditionModifiers.VariantScale(v.id))continue;
            Picked++;
            var d=Make(origin,v.id);
            if(v.leads){leader=d;return origin;}
            return d;
        }
        return origin;
    }
    public static MonsterBrain Spawn(MonsterDefinition d,Vector3 at,Quaternion facing,Transform parent=null)
    {
        var v=Of(d);
        if(v==null)return (parent?Object.Instantiate(d.prefab,at,facing,parent):Object.Instantiate(d.prefab,at,facing)).GetComponent<MonsterBrain>();
        // Built asleep, so that the body wakes already knowing what it is.
        if(!hold){hold=new GameObject("Variant cradle").transform;hold.gameObject.SetActive(false);}
        var body=Object.Instantiate(d.prefab,at,facing,hold);
        var brain=body.GetComponent<MonsterBrain>();
        brain.data=d;
        body.AddComponent<CreatureVariant>().rule=v;
        body.name=v.title;
        body.transform.SetParent(parent,true);
        if(!parent)UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(body,UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return brain;
    }
    public static float Keep(MonsterBrain m,StatusKind kind)
    {
        var v=m?Of(m.data):null;
        if(v==null)return 1;
        float keep=1;
        foreach(var r in v.resists)if(r.kind==kind)keep=Mathf.Min(keep,r.keep);
        return keep;
    }
    public static void Bitten(MonsterBrain m,Health victim,System.Random dice)
    {
        var v=m?Of(m.data):null;
        if(v==null || !v.inflict || !victim || victim.IsDead)return;
        if((dice!=null?dice.NextDouble():UnityEngine.Random.value)<v.inflictChance && StatusBearer.Apply(victim,v.inflicts) && m.TryGetComponent<CreatureVariant>(out var c))c.Inflicted++;
    }
}

// What the tricks need from the creature's own mind.
public sealed partial class MonsterBrain
{
    [NonSerialized] public float voicePitch=1;
    // Routed, it does not stop at its den while the threat is still about.
    float routUntil;
    public Transform Figure=>visual?visual.transform:transform;
    public bool Stalking=>State==HuntState.Stalk;
    // Abandons a strike it has only wound up.
    public bool Feint()
    {
        if(State!=HuntState.Prepare || Strike==null || Joined!=null)return false;
        side=-side;
        Enter(HuntState.Position);
        return true;
    }
    // Gives ground at once; a stalker forgets that it has already stalked.
    public bool Slip()
    {
        if(Life.IsDead || Committed || State==HuntState.Stagger || State==HuntState.Flinch || State==HuntState.Flee || !Target)return false;
        if(data.stalk>0){stalked=false;regrouped=true;}
        Enter(HuntState.Retreat);
        return true;
    }
    // Called to a quarry by one it follows.
    public bool Summon(Health quarry)
    {
        if(!quarry || Life.IsDead || Target || Committed || State==HuntState.Flinch || State==HuntState.Stagger || State==HuntState.Flee)return false;
        if(Carrying)Fumble();
        wanted=null;
        HeardAt=quarry.transform.position;HeardTime=Time.time;HeardKind=NoiseKind.Shout;
        Suspicion=1;
        Enter(HuntState.Investigate);
        return true;
    }
    // Its leader is dead: it runs, whatever its own heart.
    public bool Rout(float seconds)
    {
        if(Life.IsDead || State==HuntState.Flee || State==HuntState.Stagger)return false;
        Fled=true;Flights++;
        // It does not circle back to stalk while it runs.
        stalked=regrouped=true;
        fleeUntil=routUntil=Time.time+seconds;
        Strike=null;
        Voice("Hurt");
        Enter(HuntState.Flee);
        return true;
    }
    public void Sturdy(float factor){if(posture!=null)posture.maximum*=factor;}
    // Shaken by a sound (GearEffects.Toll): posture only.
    public bool Ring(float amount,Vector3 at)=>posture!=null && !Life.IsDead && posture.Press(amount,at);
}

public sealed class CreatureVariant : MonoBehaviour
{
    public VariantDefinition rule;
    MonsterBrain brain;
    Health life;
    readonly List<Material> skins=new();
    readonly List<Renderer> worn=new();
    Light lamp;
    HuntState was;
    MonsterStrike swung;
    Health quarry;
    bool rolled,lit;
    float shown=1,dazzleReady,nextSpark,nextMote;
    bool own;
    public System.Random dice;
    public int Turned {get;private set;}
    public int Feints {get;private set;}
    public int Slips {get;private set;}
    public int Rallied {get;private set;}
    public int Routed {get;private set;}
    public int Quakes {get;private set;}
    public int Shaken {get;private set;}
    public int Dazzled {get;private set;}
    public int Inflicted {get;set;}
    public int Pieces=>worn.Count;
    // In a body made for it, with nothing hung on it.
    public bool Own=>own;
    public float Shown=>shown;
    public bool Lit=>lit;
    double Roll()=>dice!=null?dice.NextDouble():UnityEngine.Random.value;
    static readonly int baseColor=Shader.PropertyToID("_BaseColor");
    // How bright white is in a variant's own sheet of light (Art/Bestiary/forge/dress.py writes it so).
    const float Burn=2;
    // Where a hair ends in its sheet (BestiaryImport).
    public const float HairCut=.45f;
    // Some have the body they share painted over again in their own colours. Seen from far off it is the shared one, tinted.
    bool Repaint(Material m)
    {
        if(!m.name.Contains("_Skin"))return false;
        string at="World/Bestiary/Variants/"+char.ToUpperInvariant(rule.id[0])+rule.id.Substring(1)+"_Body_";
        var colour=Resources.Load<Texture2D>(at+"Color");var mask=Resources.Load<Texture2D>(at+"Mask");var light=Resources.Load<Texture2D>(at+"Glow");
        if(!colour)return false;
        m.SetTexture("_BaseMap",colour);
        if(mask){m.SetTexture("_MetallicGlossMap",mask);m.SetTexture("_OcclusionMap",mask);}
        if(light){m.SetTexture("_EmissionMap",light);m.SetColor("_EmissionColor",Color.white*Burn);m.EnableKeyword("_EMISSION");}
        return true;
    }
    void Awake()
    {
        brain=GetComponent<MonsterBrain>();life=GetComponent<Health>();
        if(rule==null || !brain){enabled=false;return;}
        brain.voicePitch=rule.pitch;
        brain.Sturdy(rule.poise);
        var figure=brain.Figure;own=CreatureBody.Of(rule.id) is CreatureBody body && brain.data.motion==body.motion;
        // Its hide first, then what it wears: the pieces stand in the creature's own space and are handed to their bones as they are.
        foreach(var r in figure.GetComponentsInChildren<Renderer>())
        {
            var mats=r.materials;
            foreach(var m in mats)
            {
                if(!own && !Repaint(m) && rule.tintStrength>0 && m.HasProperty(baseColor))m.SetColor(baseColor,Color.Lerp(m.GetColor(baseColor),rule.tint,rule.tintStrength));
                if(rule.fade>0)Sheer(m);
                skins.Add(m);
            }
            r.materials=mats;
        }
        if(!own)foreach(var key in rule.pieces)
        {
            var piece=Resources.Load<GameObject>("Variants/"+key);
            string bone=key.Substring(key.IndexOf("__",StringComparison.Ordinal)+2);
            var to=figure.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name==bone);
            if(!piece || !to)continue;
            var worn1=Instantiate(piece,figure,false);
            worn1.name=key;
            worn1.transform.SetParent(to,true);
            foreach(var r in worn1.GetComponentsInChildren<Renderer>())
            {
                worn.Add(r);
                // What fades takes its smoke with it. Only the eyes stay.
                if(rule.fade>0 && !key.Contains("Eyes"))
                {
                    var own=r.materials;
                    foreach(var m in own){Sheer(m);skins.Add(m);}
                    r.materials=own;
                }
                // What glows must glow however the material was last saved.
                foreach(var m in r.sharedMaterials)if(m && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent>.01f)m.EnableKeyword("_EMISSION");
            }
        }
        // Under a helmet or a hood there is no room for its own hair.
        if(!own && (rule.id is "armored" or "trickster") && figure.GetComponentInChildren<BeastSway>() is BeastSway loose)loose.Tuck("Head");
        transform.localScale*=rule.scale;
        if(rule.glowRange>0)
        {
            lamp=new GameObject("Variant glow").AddComponent<Light>();
            lamp.transform.SetParent(transform,false);lamp.transform.localPosition=Vector3.up*brain.data.height*.6f/Mathf.Max(.01f,rule.scale);
            lamp.type=LightType.Point;lamp.color=rule.glow;lamp.range=rule.glowRange;lamp.intensity=1.6f;lamp.shadows=LightShadows.None;
        }
        if(rule.guard>0 || rule.glareHurt!=1)life.Scale=Weigh;
        life.Died+=Fallen;
    }
    static bool Hair(Material m)=>m.name.Contains("_Hair");
    static void Sheer(Material m)
    {
        // Smoke comes and goes point by point (Shaders/BeastHide.shader): it stays among what is solid, and Alpha is all it needs.
        if(m.IsKeywordEnabled("_BEAST_SMOKE"))return;
        m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);
        m.SetOverrideTag("RenderType","Transparent");
        m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite",1);
        // Hair stays cut out: what is not hair must not stand in front of what is behind it.
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");if(!Hair(m))m.DisableKeyword("_ALPHATEST_ON");
        m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
    // Front, and not itself striking or reeling: the plate takes it. In its hated light a shadow is only flesh.
    int Weigh(CombatImpact hit,int amount)
    {
        float worth=amount;
        if(rule.glareHurt!=1 && lit)worth*=rule.glareHurt;
        if(rule.guard>0 && Guarding(hit.source?hit.source.position:hit.point))
        {
            worth*=1-rule.guard;Turned++;
            if(Time.time>=nextSpark)
            {
                nextSpark=Time.time+.25f;
                AudioCuePlayer.Play("Armor",hit.point,Bus.Combat,.5f,false,40);
                HuntCue.Burst(hit.point,new Color(.72f,.76f,.84f),7);
            }
        }
        return Mathf.Max(1,Mathf.RoundToInt(worth));
    }
    public bool Guarding(Vector3 from)
    {
        if(rule.guard<=0 || brain.Committed || brain.State==HuntState.Stagger || brain.State==HuntState.Flinch || brain.State==HuntState.Flee || life.IsDead)return false;
        var to=from-transform.position;to.y=0;
        return to.sqrMagnitude<.0001f || Vector3.Angle(transform.forward,to)<=rule.guardArc*.5f;
    }
    void Update()
    {
        if(life.IsDead)return;
        var state=brain.State;
        // A strike wound up: decide once whether it is real.
        if(state==HuntState.Prepare && brain.Strike!=null)
        {
            if(swung!=brain.Strike || was!=HuntState.Prepare){swung=brain.Strike;rolled=rule.feint>0 && Roll()<rule.feint;}
            if(rolled && brain.AttackTime>=swung.startup*.55f && brain.Feint()){rolled=false;Feints++;}
        }
        // A strike finished: the ring, and perhaps away.
        if(was==HuntState.Active && state==HuntState.Recovery && swung!=null && rule.quake>0 && swung.id==rule.quakeStrike)Quake(brain.StrikeAt);
        if(was==HuntState.Recovery && state!=HuntState.Recovery && state!=HuntState.Stagger && state!=HuntState.Flinch && rule.slip>0 && Roll()<rule.slip && brain.Slip())Slips++;
        // First sight of a quarry: the pack is told.
        if(rule.rally>0 && brain.Target && brain.Target!=quarry)Rally(brain.Target);
        quarry=brain.Target;
        if(rule.fade>0)Fade(state);
        if(lamp && !Fx.On && Time.time>=nextMote){nextMote=Time.time+.9f;HuntCue.Burst(transform.position+Vector3.up*brain.data.height*.7f,rule.glow,2);}
        was=state;
    }
    void Rally(Health target)
    {
        var s=AudioCuePlayer.Play(brain.data.tribe+"Alert",transform.position+Vector3.up,Bus.Voices,.9f,false,60);
        if(s)s.pitch*=.55f;
        FxBeast.Howl(brain);
        Stimulus.Emit(transform.position+Vector3.up,transform,NoiseKind.Shout);
        foreach(var peer in MonsterBrain.Living)
            if(peer && peer!=brain && peer.data.tribe==brain.data.tribe && (peer.transform.position-transform.position).sqrMagnitude<=rule.rally*rule.rally && peer.Summon(target))Rallied++;
    }
    void Fallen()
    {
        if(lamp)lamp.enabled=false;
        foreach(var m in skins)Alpha(m,1);
        if(rule.rally<=0)return;
        foreach(var peer in MonsterBrain.Living.ToArray())
            if(peer && peer!=brain && peer.data.tribe==brain.data.tribe && CreatureVariants.Of(peer.data)==null && (peer.transform.position-transform.position).sqrMagnitude<=rule.rally*rule.rally && peer.Rout(rule.routSeconds))Routed++;
    }
    void Quake(Vector3 at)
    {
        Quakes++;
        at.y=transform.position.y;
        AudioCuePlayer.Play("Trap",at,Bus.Combat,.8f,false,40);
        HuntCue.Burst(at+Vector3.up*.1f,new Color(.62f,.6f,.5f),26,Vector3.up);
        QuakeRing.Show(at,rule.quake);
        var felt=new HashSet<Health>();
        foreach(var hit in Physics.OverlapSphere(at+Vector3.up,rule.quake,~0,QueryTriggerInteraction.Ignore))
        {
            var victim=hit.GetComponentInParent<Health>();
            if(!victim || !felt.Add(victim) || victim==life || victim.IsDead || !victim.GetComponent<CombatController>())continue;
            var flat=victim.transform.position-at;flat.y=0;
            // The middle is the blow itself; the ring is what runs out from it along the floor, and it does not climb.
            if(flat.magnitude<rule.quakeInner || flat.magnitude>rule.quake || Mathf.Abs(victim.transform.position.y-at.y)>1.2f)continue;
            int before=victim.CurrentHealth;
            victim.ReceiveHit(new CombatImpact(transform,victim.transform.position+Vector3.up*.3f,"Quake",brain.data.tribe.ToString(),rule.quakeDamage,.6f,3));
            if(victim.CurrentHealth<before)Shaken++;
        }
    }
    void Fade(HuntState state)
    {
        float level=LightProbe.At(transform.position+Vector3.up*brain.data.height*.6f);
        bool now=level>rule.glare;
        // Light thrown on it of a sudden: it breaks away, once in a while.
        if(now && !lit && Time.time>=dazzleReady && brain.Target && brain.Slip()){dazzleReady=Time.time+rule.dazzleSeconds;Dazzled++;}
        lit=now;
        bool striking=state==HuntState.Prepare || state==HuntState.Active || state==HuntState.Recovery || state==HuntState.Stagger || state==HuntState.Flinch;
        float want=lit?1:striking?.7f:1-rule.fade;
        shown=Mathf.MoveTowards(shown,want,Time.deltaTime*(want>shown?4:1.2f));
        foreach(var m in skins)Alpha(m,shown);
    }
    static void Alpha(Material m,float a)
    {
        if(!m || !m.HasProperty(baseColor))return;
        var c=m.GetColor(baseColor);c.a=a;m.SetColor(baseColor,c);
        if(Hair(m) && !m.IsKeywordEnabled("_BEAST_SMOKE"))m.SetFloat("_Cutoff",HairCut*a);
    }
    void OnDestroy(){foreach(var m in skins)if(m)Destroy(m);}
}

// The ring a quake throws: a line on the floor that runs out to its reach and is gone.
public sealed class QuakeRing : MonoBehaviour
{
    LineRenderer line;
    float born,reach;
    const float Seconds=.45f;
    public static int Shown {get;private set;}
    public static void Show(Vector3 at,float radius)
    {
        var go=new GameObject("Quake ring");
        go.transform.position=at+Vector3.up*.06f;
        var ring=go.AddComponent<QuakeRing>();
        ring.reach=radius;ring.born=Time.time;
        // The line stays the honest edge of what it reaches; the floor heaves and cracks inside it.
        if(Fx.On)
        {
            Fx.Play("slam",at+Vector3.up*.05f,new Color(.60f,.56f,.50f),default,Mathf.Clamp(radius/3,.7f,1.6f),1.3f);
            FxMarks.Under(at,FxMarks.Kind.Crack,Mathf.Min(radius*.7f,3),45,Color.black);
        }
        var l=ring.line=go.AddComponent<LineRenderer>();
        l.useWorldSpace=false;l.loop=true;l.positionCount=40;l.widthMultiplier=.22f;
        l.material=new Material(Shader.Find("Sprites/Default"));
        l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Shown++;
        ring.Update();
    }
    void Update()
    {
        float t=Mathf.Clamp01((Time.time-born)/Seconds);
        float r=Mathf.Lerp(.4f,reach,t);
        for(int i=0;i<40;i++){float a=i*Mathf.PI*2/40;line.SetPosition(i,new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r));}
        var c=new Color(.8f,.74f,.6f,1-t);
        line.startColor=line.endColor=c;
        if(t>=1){Destroy(line.material);Destroy(gameObject);}
    }
}
