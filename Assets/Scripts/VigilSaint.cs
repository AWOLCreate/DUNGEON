using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Vigil Saint: two of them, one inside the other.
//   The statue is a gaoler. It was cast shut on something, sealed with gold, and set to keep it. It has only the strength it is given: while
//   anybody living has their eyes on it, it holds, and is marble. When nobody has, what is in it walks it - after whoever is nearest, through any
//   door and any water, however far, without a sound - and each time you look it stands nearer, and no longer as it stood. It comes right up to your
//   back. The eyes that hold it are your own: over your shoulder you may watch it do so, one stance to the next, and it is not held by that.
//   And where it can touch you, what is in it is near enough to smell you, and breaks out by itself. By then it is too late to turn round.
//   There is one way to be rid of it: a candle, lit at its feet, keeps watch in your place (SaintCandle.cs). While that burns it cannot move.
//   Strike it, and you have broken the cage for him. Either way it puts both arms round its own breast to keep it shut; something pounds from within; an arm comes out
//   between its hands; and then all of it above the waist is gone, and the rest of it breaks as the thing in it climbs out over the front
//   (Immured.cs). From there on it hunts you like anything else that hunts, but faster, and it does not care who is looking.
// Close to the stone, and quiet, one can hear it breathing in there. The statues that are only statues are silent (SaintFigure.cs).
[RequireComponent(typeof(MonsterBrain))]
public sealed class VigilSaint : MonoBehaviour
{
    public enum Phase{Vigil,Breaking,Out}
    public static readonly List<VigilSaint> All=new();
    [Header("What follows you")]
    [Tooltip("Metres a second while nobody looks: as it sets out, and after it has been left alone a while.")] public float stride=3.8f,hurry=5.4f;
    [Tooltip("It takes notice of whoever comes this near. After that there is no distance at which it gives up.")] public float wakes=13;
    [Tooltip("How many of them follow at once.")] public int company=2;
    [Tooltip("The furthest an eye on it counts, and half the angle of an eye that is not this machine's own.")] public float seenFrom=60,seenWithin=62;
    [Tooltip("What wading costs it, in water over its knees.")] [Range(.1f,1)] public float wading=.72f;
    [Tooltip("How near it comes: from its middle to the middle of whoever it follows.")] public float reach=1.2f;
    [Tooltip("Seconds it stands there before what is in it breaks out, and how far whoever it is has to get away in that time to be spared it.")] public float beat=.9f,slips=2.4f;
    [Tooltip("Where only the view over the shoulder has it: metres from one stance to the next, and seconds it stands in each.")] public float jolt=.8f,holds=.34f;
    [Header("The cage")]
    public SaintFigure figure;
    [Tooltip("Seconds: what pounds from within, the arm, the last of the seal, all of it above the waist, the rest of it.")] public float[] knocks={.50f,.95f,1.30f};
    public float breach=1.62f,white=2.80f,burst=3.05f,crumble=1.62f;
    [Tooltip("How much sooner it goes for every further blow.")] public float haste=.32f;
    public const float Arm=1.2f,Emerge=2.7f,Travel=1.25f,From=.42f,To=.84f;      // of its clips Breach and Emerge: how long, how far, and between which shares of the second it comes forward (Creatures/immured/acts.py)
    public Phase Now {get;private set;}
    public bool Watched {get;private set;}=true;
    public bool Roused {get;private set;}
    public bool Follows {get;private set;}
    public int Steps {get;private set;}
    // Broken open from within, with nobody having struck it.
    public bool ByItself {get;private set;}
    // It is on the screen, behind the back of whoever the screen belongs to.
    public bool Behind {get;private set;}
    public int Glimpses {get;private set;}
    public string Pose {get;private set;}="Idle";
    public Health Prey=>prey;
    // Held where it is by a candle that somebody lit.
    public bool Kept=>candle && candle.Lit;
    public SaintCandle Candle=>candle;
    MonsterBrain brain;readonly SleepWalk feet=new();Vector3 home;Quaternion stood;Health prey,breaker;float pace,unseen,behind,came=Travel,travelled,listened,clock,was,alone;bool ready,breathed;int seed;SaintCandle candle;
    GameObject prisoner,relic;MonsterMotion inner;Renderer[] skins={};MonsterDefinition immured;TideSway sway;Vector3 set;
    static float stungAt=-99,hush,castAt;static readonly RaycastHit[] between=new RaycastHit[12];static readonly Plane[] planes=new Plane[6];
    static readonly string[] far={"Idle","StanceRest"},mid={"StancePoint","StanceReach","StanceHush"};
    // Where one can be seen: the halo, the face, breast and hands, both sides of the hem.
    static readonly Vector3[] marks={new(0,2.35f,-.05f),new(0,1.95f,.1f),new(0,1.45f,.15f),new(-.42f,1.35f,.1f),new(.42f,1.35f,.1f),new(0,.8f,.2f),new(-.45f,.15f,0),new(.45f,.15f,0),new(0,.15f,.4f)};
    void Awake(){brain=GetComponent<MonsterBrain>();All.Add(this);if(figure)figure.Show("Idle");if(!TryGetComponent(out candle))candle=gameObject.AddComponent<SaintCandle>();candle.Refuses=()=>Now!=Phase.Vigil;}
    void OnDestroy(){All.Remove(this);if(brain && brain.Life!=null)brain.Life.Impact-=Struck;if(All.Count==0)Still(0);}
    void Init()
    {
        if(brain.Motion==null)return;
        // It stands as it was set down, its back to the wall. (A den turns what it sends toward whoever is near.)
        if(transform.parent && transform.parent.GetComponent<HuntSpawner>())transform.rotation=transform.parent.rotation;
        ready=true;home=transform.position;stood=transform.rotation;brain.enabled=false;seed=Mathf.Abs(Mathf.RoundToInt(home.x*7+home.z*13));
        // Stone is not worn down, it is broken: the first blow does it.
        brain.Life.Invulnerable=true;brain.Life.Impact+=Struck;immured=Resources.Load<MonsterDefinition>(SeaBishop.Folder+"Immured");
        foreach(var r in brain.visual.GetComponentsInChildren<Renderer>(true))if(!figure || !r.transform.IsChildOf(figure.transform))r.enabled=false;      // the bones are for the blows to find; what is seen is the figure
        Stand(far[seed%2]);
    }

    // ---- Eyes ----------------------------------------------------------------------------------------------------------------------------
    // Whether anybody living could see any of it now. For the eyes behind this screen that is a question of the very picture on it, but for what the
    // view over the shoulder shows of the place behind one's own back: that camera is nobody's eye.
    bool Seen()
    {
        var at=transform.position;var box=new Bounds(at+Vector3.up*1.25f,new Vector3(2.1f,2.8f,2.1f));Behind=false;
        foreach(var h in RoyalHazard.Party())
        {
            Vector3 eye=h.transform.position+Vector3.up*1.55f;Camera cam=null;
            if(h.TryGetComponent<PlayerAttack>(out var p) && p.playerCamera && p.playerCamera.isActiveAndEnabled){cam=p.playerCamera;eye=cam.transform.position;}
            float d=(at-eye).magnitude;if(d>seenFrom)continue;
            if(cam){GeometryUtility.CalculateFrustumPlanes(cam,planes);if(!GeometryUtility.TestPlanesAABB(planes,box))continue;}
            else if(Vector3.Angle(h.transform.forward,at+Vector3.up*1.2f-eye)>seenWithin)continue;
            // In the pitch dark nobody sees it who stands further than a few steps off.
            if(d>16 && Dark())continue;
            bool back=cam && h.TryGetComponent<ThirdPersonAnimationTest>(out var view) && view.IsThirdPerson && Vector3.Dot(h.transform.forward,at-h.transform.position)<0;
            foreach(var m in marks)
            {
                var spot=transform.TransformPoint(m);if(cam && !Shown(cam,spot) || !Clear(eye,spot,h.transform))continue;
                if(!back)return true;Behind=true;break;
            }
        }
        return false;
    }
    // On the picture, or no more than an arm's width beside it. (The box alone is far too kind to what stands at one's elbow.)
    static bool Shown(Camera cam,Vector3 at)
    {
        var v=cam.WorldToViewportPoint(at);if(v.z<=.05f)return false;
        float up=.35f/(v.z*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)*2),side=up/cam.aspect;return v.x>-side && v.x<1+side && v.y>-up && v.y<1+up;
    }
    bool dark;float darkAt;
    bool Dark(){if(Time.time>=darkAt){darkAt=Time.time+.5f;dark=LightProbe.At(transform.position+Vector3.up*1.5f)<.02f;}return dark;}
    bool Clear(Vector3 a,Vector3 b,Transform who)
    {
        int n=Physics.RaycastNonAlloc(a,b-a,between,(b-a).magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(!between[i].transform.IsChildOf(transform) && !between[i].transform.IsChildOf(who))return false;return true;
    }

    // ---- The vigil -----------------------------------------------------------------------------------------------------------------------------
    void Update()
    {
        if(DungeonParty.Guest){Mirrored();return;}
        if(!ready){Init();return;}
        if(Now==Phase.Out)return;
        if(brain.Life.IsDead){if(!brain.enabled)brain.enabled=true;return;}
        if(Now==Phase.Breaking){Break();return;}
        Muster();
        // Somebody else is keeping the vigil: a flame.
        if(Kept){Watched=true;unseen=behind=0;Listen();return;}
        bool before=Watched;Watched=Seen();
        // It has got to somebody. Turning round is no help any more; running is.
        if(behind>0)
        {
            float gap=prey?Flat(prey.transform.position-transform.position).magnitude:99;behind=gap<slips?behind+Time.deltaTime:0;
            if(behind>beat*.25f && !breathed){breathed=true;AudioCuePlayer.Play("VigilSaintIdle",transform.position+Vector3.up*1.6f,Bus.Voices,.7f,false,60);}
            if(behind>beat && Alone()){ByItself=true;Open(prey,transform);return;}
        }
        if(Watched)
        {
            if(!before){Glimpses++;Found();unseen=0;}
            if(behind<=0)breathed=false;Listen();return;
        }
        unseen+=Time.deltaTime;
        if(!Follows || !prey)
        {
            // Nobody it has any business with: back to its place, once everybody has been gone a while.
            alone+=Time.deltaTime;if(alone>30 && unseen>2){if((transform.position-home).sqrMagnitude>.6f)Go(home,stride*.7f);else{transform.rotation=stood;Stand(far[seed%2]);Roused=false;}}
            return;
        }
        alone=0;
        // It gives whoever looked away a breath, and then it comes.
        if(unseen<.22f)return;
        var to=Flat(prey.transform.position-transform.position);float d=to.magnitude;
        if(d<=reach+.05f)
        {
            // At your back.
            if(behind<=0){behind=.001f;breathed=false;transform.rotation=Quaternion.LookRotation(d>.05f?to:transform.forward);Stand(Steps%2==0?"StanceStoop":"StanceGrasp");Face();}
            return;
        }
        float speed=unseen>1.6f?hurry:stride;
        if(!Behind){Go(prey.transform.position,speed);return;}
        // Marble does not glide: where it can be watched it stands, and stands nearer.
        if(Time.time<pace)return;
        pace=Time.time+holds;float step=Mathf.Min(jolt,d-reach);for(int i=0;i<8;i++)Go(prey.transform.position,step/8/Mathf.Max(.0001f,Time.deltaTime));
        travelled=0;Steps++;Stand(Chosen(Flat(prey.transform.position-transform.position).magnitude));Face();
        AudioCuePlayer.Play("VigilSaintStep",transform.position+Vector3.up*.1f,Bus.Footfalls,.5f,false,120);
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    // One at a time. While something that came out of one of them is alive near by, the next only stands there.
    bool Alone()
    {
        foreach(var s in All)if(s && s!=this && s.Now==Phase.Breaking)return false;
        foreach(var i in Immured.All)if(i && (i.transform.position-transform.position).sqrMagnitude<900 && i.TryGetComponent<Health>(out var h) && !h.IsDead)return false;
        return true;
    }
    // Of all of them, the few nearest to somebody follow; the rest wait their turn where they are.
    void Muster()
    {
        prey=RoyalHazard.Party().OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();
        float d=prey?(prey.transform.position-transform.position).magnitude:999;
        if(!Roused && d<wakes && (d<6 || Watched))Roused=true;
        if(Time.time>=castAt)
        {
            castAt=Time.time+.5f;int n=0;
            foreach(var s in All.Where(s=>s && s.ready && s.Now==Phase.Vigil).OrderBy(s=>s.prey?(s.prey.transform.position-s.transform.position).sqrMagnitude:1e9f)){bool on=s.Roused && !s.Kept && s.prey && n<company;if(on)n++;s.Follows=on;}
        }
        // The world holds its breath for whoever has one of them at his back.
        if(All.Count>0 && All[0]==this)
        {
            float want=0;var cam=Camera.main;
            if(cam)foreach(var s in All)if(s && s.ready && s.Now==Phase.Vigil && s.Follows && !s.Watched)want=Mathf.Max(want,Mathf.InverseLerp(9,2,(s.transform.position-cam.transform.position).magnitude)*.9f);
            Still(Mathf.MoveTowards(hush,want,Time.deltaTime*(want>hush?.8f:2.5f)));
        }
    }
    static void Still(float k){if(Mathf.Approximately(k,hush))return;hush=k;AudioCuePlayer.Quiet(k);}
    void Go(Vector3 at,float speed)
    {
        var before=transform.position;feet.Go(transform,at,CathedralEcology.Depth(before)>.45f?speed*wading:speed,2000,reach);
        // Not before the altar: who is kept there is not its prisoner.
        if(SeaBishop.Live && SeaBishop.Live.World && SeaBishop.Live.World.InHall(transform.position,.5f)){transform.position=before;return;}
        float moved=(transform.position-before).magnitude;travelled+=moved;
        var to=prey?prey.transform.position-transform.position:transform.forward;to.y=0;if(prey && to.magnitude<18 && to.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(to);
        if(travelled>1.1f){travelled=0;Steps++;Stand(prey?Chosen(to.magnitude):far[seed%2]);}
        Face();
    }
    // Far off it prays. Nearer it has noticed you. Nearer still it is not praying.
    string Chosen(float d)=>d>13?far[(Steps/4+seed)%2]:d>6?mid[(Steps/3+seed)%3]:d>3.2f?Steps%3==0?"StanceHush":"StanceGrasp":Steps%2==0?"StanceGrasp":"StanceStoop";
    void Stand(string pose){if(!figure || !figure.Has(pose))pose="Idle";Pose=pose;if(figure)figure.Show(pose);brain.Motion?.Play(pose,1,1,.02f);}
    void Face(){if(figure && prey && figure.Face!="Calm")figure.Aim(prey.transform.position+Vector3.up*1.55f);}
    // Somebody turned round.
    void Found()
    {
        if(!prey || (prey.transform.position-transform.position).magnitude>4.8f || Time.time-stungAt<9)return;
        stungAt=Time.time;AudioCuePlayer.Play("VigilSaintAlert",transform.position+Vector3.up*1.6f,Bus.Voices,.8f,false,20);
    }
    // An ear to the stone.
    void Listen()
    {
        var cam=Camera.main;if(!cam || (cam.transform.position-transform.position-Vector3.up*1.4f).magnitude>1.9f){listened=0;return;}
        listened+=Time.deltaTime;if(listened<1.6f)return;listened=-5;AudioCuePlayer.Play("VigilSaintIdle",transform.position+Vector3.up*1.3f+transform.forward*.2f,Bus.Voices,.5f,false,60);
    }

    // ---- The cage ------------------------------------------------------------------------------------------------------------------------------
    void Struck(CombatImpact hit)
    {
        HuntCue.Burst(hit.point,hit.part==BodyPart.Gap?new Color(1,.8f,.35f):new Color(.86f,.85f,.80f),hit.part==BodyPart.Gap?14:9);
        if(Now==Phase.Breaking){if(clock<burst-.3f)clock+=haste;return;}
        if(Now!=Phase.Vigil)return;
        Open(hit.source?hit.source.GetComponentInParent<Health>():prey,hit.source?hit.source:transform);
    }
    void Open(Health who,Transform loud)
    {
        breaker=who;Now=Phase.Breaking;clock=was=behind=0;Follows=Behind=false;Still(0);if(candle)candle.Snuff();
        Stimulus.Emit(transform.position,loud,NoiseKind.Combat,60);
    }
    // For the machines of a party's guests: how far it has got.
    public string Wire=>Now==Phase.Breaking?"Breaking "+clock.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture):"Vigil";
    bool wired;float wiredAt;
    public void Mirror(string state,string clip)
    {
        if(state!=null && state.StartsWith("Breaking "))
        {
            if(!float.TryParse(state[9..],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float t))return;
            if(!wired){wired=true;clock=was=0;}
            if(Mathf.Abs(t-clock)>.35f)clock=t;return;
        }
        if(!wired && figure)figure.Show(clip);
    }
    void Mirrored(){if(!wired || clock>burst+Emerge+.5f)return;Next();}
    void Break(){Next();if(clock>=burst+Emerge)Loose();}
    void Next(){clock+=Time.deltaTime;Present(clock,was);was=clock;}
    Vector3 Breast=>transform.position+Vector3.up*1.5f+transform.forward*.3f;
    void Say(string cue,Vector3 at,float gain,int first=10){if(!DungeonParty.Guest)AudioCuePlayer.Play(cue,at,Bus.Combat,gain,false,first);}
    // Everything that is to be seen and heard of it, from a clock: the same on every machine.
    void Present(float t,float before)
    {
        bool Past(float at)=>t>=at && before<at;var stone=new Color(.86f,.85f,.80f);
        if(before<=0){Figure("StanceHold");Say("VigilSaintStun",Breast,.95f);HuntCue.Burst(Breast,stone,22,transform.forward);Tremor.Emit(transform.position,8,transform);}
        float k=0;foreach(var q in knocks)if(t>=q)k+=Mathf.Exp(-(t-q)*9);
        if(t<burst && figure)
        {
            figure.transform.localPosition=new Vector3(Random.Range(-1f,1f)*.008f*Mathf.Min(1,k*1.3f),0,Random.Range(-1f,1f)*.008f*Mathf.Min(1,k*1.3f)+.018f*k);
            figure.Warm(.12f+.8f*Mathf.Min(1,t/breach)+1.5f*k+(t>=white?2.2f+(t-white)*9:0));
        }
        foreach(var q in knocks)if(Past(q)){Say("SaintKnock",Breast,1);Tremor.Emit(transform.position,14,transform);HuntCue.Burst(Breast,stone,12,transform.forward);}
        if(Past(breach))
        {
            Figure("StanceBreach");Say("SaintBreach",Breast,1);Tremor.Emit(transform.position,20,transform);HuntCue.Burst(Breast,stone,26,transform.forward);
            if(figure)StoneFall.Throw(figure.transform,figure.chips,Breast-transform.forward*.35f,new(2.2f,4.6f),new(.4f,2.2f),transform.forward*1.6f,7,60,1);
            Wake();Dress(true);
        }
        if(inner!=null && t>=breach && t<burst){inner.Play("Breach",(t-breach)/Arm,1,.02f);}
        if(Past(white)){Figure("StanceBreak");Dress(false,false);Say("VigilSaintDeath",Breast,.8f);}
        if(Past(burst))
        {
            // All of it above the waist, in one frame. What is left standing has nobody in it but him.
            if(figure)
            {
                figure.transform.localPosition=Vector3.zero;figure.Hide();
                relic=new GameObject("Broken cage");relic.transform.SetPositionAndRotation(transform.position,transform.rotation);if(transform.parent)relic.transform.SetParent(transform.parent,true);
                figure.Warm(1);foreach(var o in new[]{figure.husk,figure.plinth})if(o)o.transform.SetParent(relic.transform,true);if(figure.husk)figure.husk.SetActive(true);
                StoneFall.Throw(figure.transform,figure.shards,transform.position+Vector3.up*1.35f-transform.forward*.1f,new(2.4f,6.4f),new(.2f,3.2f),transform.forward*.8f,6,75,2.2f);
            }
            Say("SaintShatter",Breast,1,4);Tremor.Emit(transform.position,42,transform);for(int i=0;i<4;i++)HuntCue.Burst(transform.position+Vector3.up*(1+.35f*i),stone,30,Vector3.up);
            Wake();Dress(false);set=transform.position;came=Room();if(sway)sway.Lay();Say("ImmuredEmerge",Breast,1,4);
            if(!DungeonParty.Guest)Stimulus.Emit(transform.position,transform,NoiseKind.Shout,95);
        }
        if(t>=burst && inner!=null)
        {
            float e=(t-burst)/Emerge,u=Mathf.Clamp01((e-From)/(To-From));inner.Play("Emerge",e,1,.02f);
            prisoner.transform.position=set+transform.forward*(came*u*u*(3-2*u));
            if(prisoner.TryGetComponent<LavaGlow>(out var lava))lava.Flare=Mathf.Clamp01((e-.05f)/.05f)*Mathf.Clamp01((.45f-e)/.1f);
        }
        if(Past(burst+crumble))
        {
            // And the rest of it goes as it pulls its feet out.
            if(figure){if(figure.husk)Destroy(figure.husk);if(figure.plinth)figure.plinth.SetActive(true);StoneFall.Throw(relic?relic.transform:transform,figure.heap,set+Vector3.up*.35f,new(.7f,2.1f),new(-.1f,.7f),transform.forward*.55f,1.6f,float.PositiveInfinity,.25f);}
            Say("SaintCrumble",set+Vector3.up*.4f,1,8);Tremor.Emit(set,22,transform);for(int i=0;i<3;i++)HuntCue.Burst(set+Vector3.up*(.3f+.3f*i),stone,24,Vector3.up);
        }
        if(Past(burst+Emerge*.77f))Tremor.Emit(set+transform.forward*came,16,transform);
    }
    // It climbs out as far as there is room for it before whoever stands there.
    float Room()
    {
        float room=Travel;
        foreach(var h in RoyalHazard.Party()){var to=Flat(h.transform.position-transform.position);float on=Vector3.Dot(to,transform.forward);if(on>0 && (to-transform.forward*on).magnitude<.9f)room=Mathf.Min(room,on-1);}
        return Mathf.Max(.35f,room);
    }
    void Figure(string pose){Pose=pose;if(figure)figure.Show(pose,"Howl");}
    // What is in it, brought in and not yet shown.
    void Wake()
    {
        if(prisoner)return;immured??=Resources.Load<MonsterDefinition>(SeaBishop.Folder+"Immured");
        if(!immured || !immured.prefab || !immured.prefab.TryGetComponent<MonsterBrain>(out var model) || !model.visual){Debug.LogWarning("What is in the Vigil Saint has not been imported (Dungeon > Drowned Cathedral > Import creatures).");return;}
        prisoner=Instantiate(model.visual,transform.position,transform.rotation,transform);prisoner.name="Body";skins=prisoner.GetComponentsInChildren<Renderer>(true);inner=new MonsterMotion(prisoner,immured);
        if(prisoner.TryGetComponent(out sway))sway.Bind(prisoner);
    }
    // partly: only hide and fire. All its hair and linen would come out through the stone.
    void Dress(bool partly,bool on=true)
    {
        foreach(var r in skins)if(r)r.enabled=on && (!partly || r.name.StartsWith("Flesh") || r.name.StartsWith("Lava"));
        if(prisoner)foreach(var l in prisoner.GetComponentsInChildren<Light>(true))l.enabled=on;
    }
    // It is out. The life that was the statue's is its own now, and all of it.
    void Loose()
    {
        Now=Phase.Out;brain.Life.Impact-=Struck;
        if(!prisoner){brain.Life.Invulnerable=false;brain.enabled=true;return;}
        var at=set+transform.forward*came;if(UnityEngine.AI.NavMesh.SamplePosition(at,out var floor,1.5f,UnityEngine.AI.NavMesh.AllAreas))at=floor.position;
        transform.position=at;prisoner.transform.localPosition=Vector3.zero;prisoner.transform.localRotation=Quaternion.identity;
        var old=brain.visual;brain.Become(immured,prisoner);brain.Motion.Play("Guard",0,1,.001f);if(old && old!=prisoner)Destroy(old);if(figure)Destroy(figure.gameObject);
        if(candle)Destroy(candle);brain.Life.ConfigureState(immured.hp,int.MaxValue,true);brain.Life.Invulnerable=false;gameObject.AddComponent<Immured>().Bind(brain,prisoner);if(sway)sway.Lay();
        brain.enabled=true;var who=breaker && !breaker.IsDead && breaker.TryGetComponent<PlayerAttack>(out _)?breaker:RoyalHazard.Party().OrderBy(h=>(h.transform.position-at).sqrMagnitude).FirstOrDefault();
        if(who)brain.Quarry(who,who.transform.position);
        // Those who walk in file will not have it: whoever let it out has them against him too.
        foreach(var p in FindObjectsByType<Penitent>(FindObjectsSortMode.None))if(who && (p.transform.position-at).magnitude<22)p.Wake(who);
        Destroy(this);
    }
}
