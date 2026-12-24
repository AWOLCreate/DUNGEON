using System.Collections.Generic;
using UnityEngine;

// What a creature is, seen in what comes off it. It only watches (MonsterBrain's public state and the pose of the frame) and
// decides nothing. Four rules keep it fair:
//   A creature that hides stays hidden. Nothing shows while it hangs, sleeps, lies buried, passes for a chest, stalks or lies in
//   wait: its eyes light and its breath steams only once it has taken a quarry.
//   Nothing is laid over a wind-up. The crimson of a blow that cannot be guarded (UnblockableGlow) stays the only thing said there.
//   The arc of a blow is measured from the limb that strikes, while it can hurt, and never longer.
//   The Iron Colossus and the Last Sovereign have their own fire and are left alone.
public sealed class FxBeasts : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin(){var o=new GameObject("Fx beasts");DontDestroyOnLoad(o);o.AddComponent<FxBeasts>();}
    void OnEnable(){Health.Lost+=Hurt;EnemyPosture.Fractured+=Broke;DenSite.Fell+=Fell;}
    void OnDisable(){Health.Lost-=Hurt;EnemyPosture.Fractured-=Broke;DenSite.Fell-=Fell;}
    static void Fell(DenSite s){if(s)Fx.Play("den_falls",s.transform.position+Vector3.up*.5f,new Color(.62f,.57f,.5f));}
    // Where creatures come from: flies over a heap of straw, something wet in a nest, cold air from under a lid.
    void Update()
    {
        if(!Fx.On)return;
        foreach(var s in DenSite.All)
        {
            if(!s || s.Destroyed || !FxWorks.Close(s.transform.position,18))continue;
            var e=Fx.Get("den_"+s.kind.ToString().ToLowerInvariant());if(e==null)continue;
            for(int n=Fx.Owed(s,e.rate);n>0;n--)Fx.Play(e.name,s.transform.position+Vector3.up*(s.kind==DenKind.Altar?1.05f:.35f),e.Tint);
        }
    }
    static void Broke(Vector3 at)=>Fx.Play("shatter",at,new Color(1,.72f,.30f));
    // A creature's blow has cost a player health: blood where it came in, in front of the eyes and not over them.
    static void Hurt(Health who,int amount,Transform by)
    {
        if(!Fx.On || !by || !who || StatusBearer.Ticking || !who.TryGetComponent<CombatController>(out var body) || !by.TryGetComponent<MonsterBrain>(out var beast) || beast.Strike==null)return;
        var chest=who.transform.position+Vector3.up*1.12f;var from=by.position+Vector3.up*Mathf.Min(1.2f,beast.data.height*.6f)-chest;
        var at=chest+from.normalized*Mathf.Min(.62f,from.magnitude*.5f);
        if(Time.time-body.BlockedAt<.1f)return;   // the guard took it: FxBeast throws sparks
        FxBody.Hurt(at,-from.normalized*.5f+Vector3.up*.2f,amount);
    }
}

[DefaultExecutionOrder(31000)]
public sealed class FxBeast : MonoBehaviour
{
    MonsterBrain brain;Tribe tribe;
    // whole: a body painted in one piece, whose own glow map already says where its eyes are and what colour they burn.
    readonly List<(Material m,Color own,bool whole)> eyes=new();
    Color eye,blood;float eyeGain,level,mass,breathAt,dripAt,moteAt,sawAt=-9,blockSeen=-1;
    Transform head,mouth,vent;
    string kin,lies,mark;float corpseUntil;   // the names of its own effects in the book: die_hound, spot_hound; how it lies; what variant it is
    HuntState was;MonsterStrike swung;bool dead,enraged,down;Vector3 bitAt;
    FxBlade arc;Transform strikeTip,strikeRoot;MonsterStrike arcOf;
    Burrower digger;Burrower.Phase dug;Deepcrawler crawler;float landed=-1;Mimic mimic;bool hid;Sentinel sentinel;bool slept;
    static readonly int Emission=Shader.PropertyToID("_EmissionColor");
    // For trials.
    public float EyeLevel=>level;
    public int Landed {get;private set;}

    // Where the root of the sheet lies for each striking point: the part of the limb it hangs from. Jaws leave no arc.
    static string Root(string socket)=>socket switch
    {
        "Tip"=>"PalmR","KnuckleR1"=>"ElbowR","PawR"=>"ForeR","ClawR"=>"ForeR","ClawL"=>"ForeL","FistTipL"=>"ForeL","FistTipR"=>"ForeR",
        "HornTip"=>"Horn","ClubTip"=>"Tail","TailTip"=>"Tail2","TongueTip"=>"Tongue2",_=>null
    };
    static Color C(float r,float g,float b)=>new(r,g,b);
    // Whose eyes are whose: the materials each body's eyes are drawn with, and the light in them.
    static (string[] skins,Color light,float gain) Eyes(Tribe t)=>t switch
    {
        Tribe.Scavenger=>(new[]{"Ember"},C(1,.66f,.16f),2.4f),
        Tribe.Hound=>(new[]{"Ember"},C(1,.36f,.08f),3.4f),
        Tribe.Brute=>(new[]{"Ember"},C(1,.50f,.12f),3),
        Tribe.Mimic=>(new[]{"Ember"},C(1,.72f,.20f),3),
        Tribe.Bat=>(new[]{"BatEye"},C(1,.45f,.10f),4.5f),
        Tribe.Spider or Tribe.Broodmother=>(new[]{"SpiderEye"},C(1,.14f,.10f),4.5f),
        Tribe.Skeleton=>(new[]{"SkeletonHollow"},C(.36f,1,.62f),1.1f),
        Tribe.Knight=>(new[]{"KnightHollow"},C(.62f,.50f,1),1.4f),
        Tribe.Crystalback=>(new[]{"CreatureGlint"},C(1,.70f,.28f),3.5f),
        Tribe.Deepcrawler=>(new[]{"CreatureLamp"},C(.37f,.95f,.85f),4),
        _=>(null,Color.white,0)
    };
    // Called once by each creature as it starts, so that one which begins asleep or hidden is already watched when it wakes.
    public static void Watch(MonsterBrain b)
    {
        if(Application.isPlaying && b && b.data && b.data.tribe!=Tribe.Colossus && !b.TryGetComponent<FxBeast>(out _))b.gameObject.AddComponent<FxBeast>().Bind(b);
    }
    void Bind(MonsterBrain b)
    {
        brain=b;tribe=b.data.tribe;kin=tribe.ToString().ToLowerInvariant();
        lies=tribe switch{Tribe.Skeleton or Tribe.Knight=>"corpse_bone",Tribe.Crystalback=>"corpse_crystal",Tribe.Sentinel=>"corpse_iron",Tribe.Spider or Tribe.Broodmother or Tribe.Deepcrawler=>"corpse_ichor",_=>"corpse_flesh"};
        mark=CreatureVariants.Of(b.data) is VariantDefinition v?"variant_"+v.id:null;
        mass=Mathf.Clamp(b.data.radius/.4f,.5f,2.6f);was=b.State;
        var motion=b.Motion;
        head=motion.Joint("Head")??motion.Joint("Skull")??motion.Joint("Lid");
        mouth=motion.Joint("Muzzle")??motion.Joint("MuzzleTip")??motion.Joint("MawTip")??motion.Joint("Fang")??motion.Joint("TongueTip")??head;
        vent=motion.Joint("Vent");
        var (skins,light,gain)=Eyes(tribe);eye=light;eyeGain=gain;blood=CombatController.Blood(tribe);
        if(skins!=null)
            foreach(var r in GetComponentsInChildren<Renderer>(true))
                foreach(var m in r.sharedMaterials)
                {
                    // Each creature already has its own copies (Health keeps them for the hit flush): the shared asset is never touched.
                    if(!m || !m.name.Contains("(Instance)") || !m.HasProperty(Emission))continue;
                    if(m.name.Contains("_Skin") || m.name.EndsWith("_Far")){if(m.IsKeywordEnabled("_EMISSION"))eyes.Add((m,m.GetColor(Emission),true));continue;}
                    foreach(var s in skins)if(m.name.StartsWith(s)){eyes.Add((m,m.IsKeywordEnabled("_EMISSION")?m.GetColor(Emission):Color.black,false));break;}
                }
        TryGetComponent(out digger);TryGetComponent(out crawler);TryGetComponent(out mimic);TryGetComponent(out sentinel);
        if(digger)dug=digger.Now;if(crawler)landed=crawler.LandedAt;if(mimic)hid=mimic.Disguised;if(sentinel)slept=sentinel.Dormant;
        dead=b.Life.IsDead;enraged=b.Enraged;
        BeastFire.Kindle(b);
    }
    void OnDestroy(){Fx.Forget(this);Fx.Forget(eyes);}
    bool Hunting=>brain.enabled && brain.Target && brain.State is not (HuntState.Stalk or HuntState.Ambush or HuntState.Flee);
    Vector3 Feet=>transform.position+Vector3.up*.06f;
    static readonly Color Floor=new(.60f,.56f,.50f);
    void LateUpdate()
    {
        if(!brain || !Fx.On)return;
        if(brain.Life.IsDead){if(!dead){dead=true;level=Mathf.Max(level,.5f);Die();}Look(0);Lie();return;}
        dead=false;down=false;
        Emerge();
        var cam=Camera.main;
        float far=cam?(cam.transform.position-transform.position).sqrMagnitude:0;
        bool hunts=Hunting;
        Look(hunts?1:0);
        if(!brain.enabled || far>1600){was=brain.State;return;}
        // The moment it has seen you: a glint in the eyes, once, and not again for a while.
        if(brain.State==HuntState.Alert && was!=HuntState.Alert && Time.time>sawAt+6){sawAt=Time.time;if(head)Fx.Play("spot_"+kin,FxCast.Near(head.position+transform.forward*.12f*mass,.3f*mass),eyeGain>0?eye:Fx.Get("spot_"+kin)?.Tint??Color.white,transform.forward*.6f,.75f+.25f*mass);if(eyeGain>0 && head)Fx.Play("glare",head.position+transform.forward*.16f*mass,eye,default,.7f+.3f*mass);}
        if(brain.Enraged && !enraged){enraged=true;Roar();}
        if(brain.State==HuntState.Stagger && was!=HuntState.Stagger && head)Fx.Play("reel",head.position+Vector3.up*.18f*mass,C(1,.86f,.4f),default,.8f+.3f*mass);
        Strike();
        if(hunts && far<500){Presence();Marked();}
        was=brain.State;
    }
    void Look(float want)
    {
        float before=level;level=Mathf.MoveTowards(level,want,Time.deltaTime*(want>level?5:1.6f));
        if(level==before && (level==0 || level==1 && !enraged) || eyes.Count==0)return;
        var c=(enraged?C(1,.16f,.05f):eye).linear*(eyeGain*(enraged?1.5f+.35f*Mathf.Sin(Time.time*9):1));
        foreach(var (m,own,whole) in eyes)
        {
            if(!m)continue;
            // Hunting, the light is up; in a rage it flares red; dead, it goes out.
            if(whole){m.SetColor(Emission,own*(brain.Life.IsDead?level:Mathf.Lerp(1,enraged?1.9f:1.3f,level))*(enraged?C(1,.55f,.5f):Color.white));continue;}
            if(level>0)m.EnableKeyword("_EMISSION");
            m.SetColor(Emission,Color.LerpUnclamped(own,c,level));
        }
    }

    // ---- Blows
    void Strike()
    {
        var s=brain.Strike;var state=brain.State;
        if(state==HuntState.Active && s!=null)
        {
            if(arcOf!=s)
            {
                arcOf=s;var root=Root(s.socket);strikeTip=brain.Motion.Joint(s.socket);strikeRoot=root==null?null:brain.Motion.Joint(root);
                // The blow is loose: only now, never while it was being drawn back.
                if(strikeTip && was!=HuntState.Active)Fx.Play("attack_"+kin,strikeTip.position,Fx.Get("attack_"+kin)?.Tint??Color.white,transform.forward*.8f,Mathf.Clamp(mass,.8f,1.7f));
                if(strikeTip && !strikeRoot && was!=HuntState.Active && s.socket is "Muzzle" or "Fang" or "MawTip" or "MuzzleTip")Fx.Play("spit",strikeTip.position,blood,transform.forward*.8f,Mathf.Sqrt(mass));
            }
            if(strikeTip && strikeRoot)
            {
                if(!arc){arc=gameObject.AddComponent<FxBlade>();}
                Vector3 tip=strikeTip.position,root=Vector3.Lerp(strikeRoot.position,tip,s.socket=="Tip"?.35f:.45f);
                // A blow that no guard stops cuts the air in the crimson it was announced in; the rest are bone, iron or air.
                bool none=!s.blockable || s.defense==Defense.None;
                var c=none?C(1,.20f,.12f):tribe switch{Tribe.Knight=>C(.80f,.78f,1),Tribe.Skeleton=>C(.80f,1,.88f),Tribe.Crystalback=>C(.62f,1,.95f),Tribe.Sentinel=>C(1,.66f,.36f),_=>C(.95f,.90f,.80f)};
                arc.Trace(root,tip,c,(s.startup>=.7f?1.5f:.9f)*(none?1.3f:1));
            }
            // It met a raised guard: steel answers steel where the two came together.
            if(brain.Target && brain.Target.TryGetComponent<CombatController>(out var foe) && foe.BlockedAt>blockSeen && Time.time-foe.BlockedAt<.12f)
            {
                blockSeen=foe.BlockedAt;var at=Vector3.Lerp(brain.StrikeAt,foe.transform.position+Vector3.up*1.2f+foe.transform.forward*.55f,.6f);
                Fx.Play(foe.Weapon?"metal":"dust",at,Floor,-transform.forward*.6f,Mathf.Lerp(.9f,1.5f,(mass-.5f)/2));
            }
            swung=s;
        }
        else
        {
            arcOf=null;
            if(was==HuntState.Active && state==HuntState.Recovery && swung!=null)Land(swung);
            if(state is not HuntState.Recovery)swung=null;
        }
    }
    // The end of a blow, where it came down: the floor answers by the weight behind it. A blow that ended in the air raises nothing.
    void Land(MonsterStrike s)
    {
        var at=brain.Motion.Point(s.socket);float over=at.y-transform.position.y;bool heavy=s.startup>=.7f || s.defense==Defense.None;
        bool body=s.id is "Lunge" or "Charge" or "Descend" or "Erupt" or "Spring" or "Crash" or "Advance" or "Drive";
        if(!body && over>.30f+.12f*brain.data.height)return;
        if(!brain.Ground(new Vector3(at.x,transform.position.y,at.z),out var floor))return;
        Landed++;floor+=Vector3.up*.05f;
        float size=Mathf.Clamp(mass*(heavy?.75f:.5f),.4f,1.7f);
        if(body && s.id!="Drive" && s.id!="Advance"){Fx.Play("land",Feet,Floor,default,size*1.3f);if(!heavy)return;}
        if(mass>1.4f)
        {
            Fx.Play("slam",floor,Floor,default,size,heavy?1.2f:.7f);
            if(heavy)FxMarks.Under(floor,FxMarks.Kind.Crack,size*1.25f,45,tribe==Tribe.Crystalback?C(.3f,1,.9f)*1.4f:tribe==Tribe.Sentinel?C(1,.4f,.1f)*1.6f:Color.black);
        }
        else Fx.Play(heavy?"stone":"land",floor,Floor,Vector3.up,size);
        if(tribe is Tribe.Sentinel or Tribe.Knight)Fx.Play("metal",floor,Floor,Vector3.up*.8f,size);
        if(tribe==Tribe.Crystalback && s.id=="Quake")for(int i=0;i<12;i++){float a=(i+Fx.R(-.3f,.3f))/12*6.2831853f,d=s.reach*Fx.R(.35f,.8f);Fx.Play("spike",floor+new Vector3(Mathf.Cos(a)*d,-.03f,Mathf.Sin(a)*d),C(.5f,1,.92f),default,Fx.R(.45f,.8f));}
        if(tribe==Tribe.Burrower && s.id=="Erupt")Fx.Play("eruption",floor,C(.50f,.42f,.34f),default,1.1f);
    }

    // ---- What comes off it while it hunts
    void Presence()
    {
        float now=Time.time;bool runs=brain.Velocity.sqrMagnitude>4;
        // Never while a blow is being drawn back.
        if(brain.State==HuntState.Prepare)return;
        switch(tribe)
        {
            case Tribe.Hound:
                if(now>breathAt){breathAt=now+(runs?.42f:.9f);Fx.Play("breath",mouth.position,C(.8f,.82f,.86f),mouth.forward*0+transform.forward*.7f,.55f);}
                if(now>dripAt){dripAt=now+Fx.R(.35f,.8f);Fx.Play("drip",mouth.position-Vector3.up*.05f,C(.75f,.78f,.76f));}break;
            case Tribe.Brute:
                if(now>breathAt){breathAt=now+(enraged?.55f:1.5f);Fx.Play("breath",mouth.position+transform.forward*.3f,enraged?C(1,.72f,.6f):C(.78f,.78f,.8f),transform.forward*.9f-Vector3.up*.2f,enraged?1.7f:1.25f);}
                if(enraged && now>moteAt){moteAt=now+.07f;Fx.Play("rage",transform.position+Vector3.up*brain.data.height*Fx.R(.45f,.85f)+Fx.Any()*.45f,C(1,.26f,.07f));}break;
            case Tribe.Scavenger:
                if(runs && now>breathAt){breathAt=now+.8f;Fx.Play("breath",mouth.position+transform.forward*.14f,C(.8f,.8f,.8f),transform.forward*.6f,.32f);}break;
            case Tribe.Skeleton:
                if(now>moteAt){moteAt=now+.30f;Fx.Play("soul",transform.position+Vector3.up*Fx.R(.7f,1.25f)+Fx.Any()*.14f,eye,default,.6f);}break;
            case Tribe.Knight:
                if(now>moteAt){moteAt=now+.24f;Fx.Play("soul",transform.position+Vector3.up*Fx.R(.8f,1.6f)+Fx.Any()*.18f,eye,default,.8f);}
                if(now>breathAt){breathAt=now+.35f;Fx.Play("chill",Feet+Fx.Any()*.12f,C(.66f,.64f,.86f));}break;
            case Tribe.Spider or Tribe.Broodmother:
                if(now>dripAt){dripAt=now+(tribe==Tribe.Broodmother?.18f:.4f)*Fx.R(.7f,1.4f);Fx.Play("venom",mouth.position,C(.52f,.95f,.16f),default,tribe==Tribe.Broodmother?1.5f:1);}break;
            case Tribe.Bat:
                if(now>breathAt){breathAt=now+.32f;Fx.Play("gust",transform.position+Vector3.up*(brain.data.aloft-.1f),C(.62f,.58f,.52f));}break;
            case Tribe.Crystalback:
                if(now>moteAt){moteAt=now+(runs?.10f:.35f);var j=brain.Motion.Joint("Crystal"+(int)(Fx.R01()*4.99f));if(j && j.localScale.x>.1f)Fx.Play("shard",j.position+transform.up*.3f,C(.5f,1,.92f));}
                if(runs && now>breathAt){breathAt=now+.5f;Fx.Play("breath",mouth.position+transform.forward*.3f,C(.75f,.78f,.8f),transform.forward*.9f,1.1f);}break;
            case Tribe.Sentinel:
                if(now>moteAt){moteAt=now+.12f;Fx.Play("ember",(vent?vent.position:head.position)+Fx.Any()*.12f,C(1,.45f,.12f));}
                if(now>breathAt){breathAt=now+.5f;Fx.Play("plume",(vent?vent.position:head.position)+Vector3.up*.2f,Color.white,default,.7f);}break;
            case Tribe.Burrower:
                if(runs && now>moteAt){moteAt=now+.11f;Fx.Play("crumb",transform.position+Vector3.up*.7f+Fx.Any()*.4f,C(.46f,.38f,.30f));}break;
            case Tribe.Deepcrawler:
                if(now>dripAt){dripAt=now+Fx.R(.2f,.5f);Fx.Play("drip",mouth.position,blood,default,1.2f);}break;
            case Tribe.Mimic:
                if(now>dripAt){dripAt=now+Fx.R(.12f,.3f);Fx.Play("drip",mouth.position,C(.80f,.42f,.50f),default,1.5f);}break;
        }
    }
    void Roar()
    {
        Fx.Play("land",Feet,Floor,default,2.1f,1.6f);
        Fx.Play("breath",mouth.position+transform.forward*.4f,C(1,.7f,.55f),transform.forward*1.6f,3);
        Fx.Play("enrage",FxCast.Near(transform.position+Vector3.up*brain.data.height*.55f,brain.data.radius),C(1,.26f,.07f),default,Mathf.Clamp(mass*.7f,.8f,1.4f));
        for(int i=0;i<8;i++)Fx.Play("rage",transform.position+Vector3.up*brain.data.height*Fx.R(.4f,.9f)+Fx.Any()*.6f,C(1,.26f,.07f));
    }

    // ---- Creatures that come from somewhere: the floor, the roof, a chest, a long sleep.
    void Emerge()
    {
        if(digger && digger.Now!=dug)
        {
            if(digger.Now==Burrower.Phase.Rising && digger.Exit){var m=digger.Exit.Mouth;Fx.Play("eruption",m+Vector3.up*.05f,C(.50f,.42f,.34f),default,1.4f);FxMarks.Under(m+Vector3.up*.2f,FxMarks.Kind.Crack,1.5f,60,Color.black);}
            else if(digger.Now==Burrower.Phase.Sinking)Fx.Play("land",Feet,C(.50f,.42f,.34f),default,1.3f);
            dug=digger.Now;
        }
        if(crawler && crawler.LandedAt!=landed){landed=crawler.LandedAt;Fx.Play("slam",Feet,Floor,default,.8f);}
        if(mimic && mimic.Disguised!=hid){hid=mimic.Disguised;if(!hid){Fx.Play("wood",transform.position+Vector3.up*.7f,Floor,Vector3.up,1.5f);Fx.Play("spit",transform.position+Vector3.up*.7f,C(.8f,.42f,.5f),transform.forward+Vector3.up,1.6f);}}
        if(sentinel && sentinel.Dormant!=slept)
        {
            slept=sentinel.Dormant;
            if(!slept){Fx.Play("steam",vent?vent.position:transform.position+Vector3.up*1.8f,C(.72f,.72f,.74f),Vector3.up*.5f-transform.forward*.6f,1.4f);Fx.Play("fall",Feet,C(.4f,.38f,.36f),default,1.2f);}
        }
    }

    // ---- How each one ends
    void Die()
    {
        var mid=transform.position+Vector3.up*Mathf.Min(1.4f,(brain.data.aloft+brain.data.height*.55f));
        arcOf=null;enraged=false;
        Fx.Play("die_"+kin,FxCast.Near(mid,brain.data.radius*.7f),Fx.Get("die_"+kin)?.Tint??Color.white,Vector3.up*.5f,Mathf.Clamp(Mathf.Sqrt(mass),.85f,1.35f));
        corpseUntil=Time.time+45;
        switch(tribe)
        {
            case Tribe.Skeleton:Fx.Play("crumble",mid,C(.88f,.82f,.68f),default,1,.5f);Souls(mid,6,1);break;
            case Tribe.Knight:Souls(mid,10,1.2f);break;
            case Tribe.Crystalback:Fx.After(.6f,"crystal",Feet+Vector3.up*.3f,C(.5f,1,.92f),1.3f);break;
            case Tribe.Sentinel:for(int i=1;i<9;i++)Fx.After(i*.35f,"plume",mid+Vector3.up*(.3f-.1f*i*.35f),Color.white,1);break;
        }
    }
    // How it lies, for a while: flies, a last light going out of the bones, a furnace cooling.
    void Lie()
    {
        if(Time.time>corpseUntil || !FxWorks.Close(transform.position,14))return;
        var e=Fx.Get(lies);if(e==null)return;
        for(int n=Fx.Owed(this,e.rate);n>0;n--)Fx.Play(e.name,transform.position+new Vector3(Fx.R(-.4f,.4f)*mass,.22f,Fx.R(-.4f,.4f)*mass),tribe is Tribe.Skeleton or Tribe.Knight?eye:e.Tint);
    }
    // What sets a marked one apart from its kind.
    void Marked()
    {
        var e=mark==null || brain.State==HuntState.Prepare?null:Fx.Get(mark);if(e==null)return;
        for(int n=Fx.Owed(eyes,e.rate);n>0;n--)Fx.Play(e.name,FxCast.Skin(this,brain.data.height,brain.data.radius*1.02f),e.Tint,default,Mathf.Clamp(mass,.8f,1.6f));
    }
    public static void Howl(MonsterBrain b){if(b)Fx.Play("howl",b.transform.position+Vector3.up*(b.data.aloft+b.data.height*.73f),new Color(.8f,.85f,1));}
    public static void Carving(Carvable c,MonsterDefinition d)
    {
        var e=Fx.On && d?Fx.Get(d.tribe is Tribe.Crystalback or Tribe.Sentinel or Tribe.Deepcrawler or Tribe.Skeleton or Tribe.Knight or Tribe.Mimic?"carve_shell":"carve_flesh"):null;if(e==null)return;
        for(int n=Fx.Owed(c,e.rate);n>0;n--)Fx.Play(e.name,c.transform.position+Vector3.up*.3f+Fx.Any()*.12f,e.Tint);
    }
    public static void Carved(Vector3 at)=>Fx.Play("carve_done",at+Vector3.up*.35f,new Color(1,.86f,.5f));
    // What held the bones up goes out of them, slowly.
    void Souls(Vector3 at,int n,float size){Fx.Play("soul",at,eye,default,size*1.4f,2);for(int i=1;i<n;i++)Fx.After(i*.16f+Fx.R(0,.1f),"soul",at+Fx.Any()*.3f+Vector3.down*Mathf.Min(.6f,i*.08f),eye,size);}

    // A foot has come down (MonsterBrain.Steps knows the moment; the sound is played there).
    public static void Foot(MonsterBrain b,Vector3 foot)
    {
        if(!Fx.On || b.State is HuntState.Stalk or HuntState.Ambush)return;
        bool runs=b.Velocity.sqrMagnitude>5;
        string own="foot_"+b.data.tribe.ToString().ToLowerInvariant();
        switch(b.data.tribe)
        {
            case Tribe.Brute or Tribe.Crystalback or Tribe.Sentinel:Fx.Play(own,foot,Fx.Get(own)?.Tint??Floor,default,runs?1.1f:.8f,runs?1:.6f);break;
            case Tribe.Hound:if(runs && Fx.R01()<.5f)Fx.Play(own,foot,Fx.Get(own)?.Tint??Floor,-b.transform.forward);else Fx.Play("step",foot,Floor,-b.transform.forward*.6f,.8f);break;
            case Tribe.Knight:Fx.Play(own,foot,Fx.Get(own)?.Tint??Floor);if(Fx.R01()<.25f)Fx.Play("scrape",foot,new Color(1,.7f,.35f));break;
            case Tribe.Spider or Tribe.Broodmother:if(runs)Fx.Play("foot_spider",foot,Floor,default,b.data.tribe==Tribe.Broodmother?2.2f:1);break;
            case Tribe.Bat:break;
            default:if(runs)Fx.Play("step",foot,Floor);break;
        }
    }
}
