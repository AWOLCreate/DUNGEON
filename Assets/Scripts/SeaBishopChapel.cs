using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Walking Chapel: the first half of the fight. It is slow to turn and hard to hurt from in front; what it cannot do is
// stop, turn or stand on fewer legs. Its own library:
//   Pincer   - the crusher goes back, hangs open, and shuts on whatever is straight ahead.
//   Shear    - both claws wide, then crossed.
//   Scuttle  - it turns its side and charges. A pier in the way ends it, and it, on the floor.
//   Slam     - it leaves the floor and lands on its belly; a ring of water goes out, to be jumped. Then it is a while getting up.
//   Toll     - it rings the bell on its back. The sound crosses the hall and deadens every spell; a pier stops it. The water rises.
//   Froth    - slow bubbles that follow for a while and burst on whoever they touch.
//   Shutter  - the claws close before its face like doors and burst open on whoever is still there.
//   Brood    - it knocks on the floor, and what it has raised under there comes.
// Its legs wear out in pairs; a pair that gives drops it on its belly with its back in reach. The bell can be broken off it.
public sealed partial class SeaBishop
{
    [Header("The Walking Chapel")]
    [Tooltip("What a pair of legs takes before it gives, and what the bell takes before it comes off.")] public float legHealth=170,bellHealth=230;
    [Tooltip("Seconds on its belly when a pair of legs goes, and when it runs into a pier.")] public float legFell=6.2f,pierFell=4.2f;
    [Range(0,1)] [Tooltip("Share of a blow from in front that gets past the shut claws.")] public float shutterKeeps=.12f;
    public static readonly string[] ChapelMoves={"CrabPincer","CrabShear","CrabScuttle","CrabSlam","CrabToll","CrabFroth","CrabShutter","CrabBrood"};
    // Pairs of legs: right fore, left fore, right hind, left hind.
    static readonly string[][] LegPairs={new[]{"0R","1R"},new[]{"0L","1L"},new[]{"2R","3R"},new[]{"2L","3L"}};
    public readonly float[] legWear=new float[4];public readonly bool[] legGone=new bool[4];
    public float BellWear {get;private set;}
    public bool BellGone {get;private set;}
    public int Fells {get;private set;}
    public int Crashes {get;private set;}
    public int Tolls {get;private set;}
    public int TollsStopped {get;private set;}
    public int Bubbles {get;private set;}
    public int Called {get;private set;}
    public bool Felled=>felledUntil>0;
    public bool Shuttered=>Now==Phase.Chapel && Brain.Strike!=null && Brain.Strike.id=="CrabShutter" && Brain.AttackTime>Brain.Strike.startup*.7f && !landed;
    MonsterStrike shear,wash,deafen,bubble,doors;GameObject crabBody;
    float felledAt=-1,felledUntil=-1,stall;Vector3 lastAt;Transform[][] legs;Transform bell,brow;readonly List<Transform> bellBits=new();
    readonly List<GameObject> foam=new();
    void ChapelAwake()
    {
        crabBody=Brain.visual;
        shear=Rule("CrabShear",28,.6f,4,true);wash=Rule("CrabWash",18,.6f,5);deafen=Rule("CrabToll",12,.5f,3);bubble=Rule("CrabFroth",11,.2f,1);doors=Rule("CrabShutter",26,1,8,true);
    }
    void Joints()
    {
        if(legs!=null)return;
        var m=Brain.Motion;legs=LegPairs.Select(p=>p.SelectMany(n=>new[]{m.Joint("Thigh"+n),m.Joint("Shin"+n),m.Joint("Toe"+n)}).ToArray()).ToArray();
        bell=m.Joint("Bell");brow=m.Joint("Horn");foreach(var n in new[]{"BellBreak1","BellBreak2"})if(m.Joint(n) is Transform t)bellBits.Add(t);
    }
    void Chapel()
    {
        Joints();HallTick();
        if(Life.HealthPercent<=moltAt){BeginMolt();return;}
        if(Felled){Lie();return;}
        if(Brain.Strike!=current)Begin(Brain.Strike);
        if(current!=null){Come(current,Brain.AttackTime);Perform(current,Brain.AttackTime);Onward(current);}else Choose();
        Seek();
        // Every stride in the basin throws water.
        if(Brain.Velocity.sqrMagnitude>.6f && Random.value<Time.deltaTime*9 && DepthAt(transform.position)>.05f){var p=LegPairs[Random.Range(0,4)][Random.Range(0,2)];if(Brain.Motion.Joint("Toe"+p) is Transform t)SeaFoam.Splash(Skin(t.position+t.up*.8f),.4f,.5f,5);}
    }
    void Choose()
    {
        if(!Brain.Target)return;
        var to=Flat(Brain.Target.transform.position-transform.position);float d=to.magnitude,taken=recent.Sum(r=>r.damage);
        bool behind=Vector3.Angle(transform.forward,to)>80;int brood=Relicback.Following(this);
        Weight("CrabPincer",d<5.2f && !behind?1.4f:0);Weight("CrabShear",d<4.8f && !behind?1.1f:0);
        Weight("CrabScuttle",d>6 && !behind?1.5f:0);Weight("CrabSlam",behind && d<7?2.4f:d<6?.9f:.3f);
        Weight("CrabToll",BellGone?0:Time.time-FightAt<8?0:.8f);Weight("CrabFroth",behind?0:d>5?1.1f:.35f);
        Weight("CrabShutter",behind?0:d<5 && taken>90?2.2f:.15f);
        Weight("CrabBrood",Time.time-FightAt>14 && brood==0 && Life.HealthPercent>moltAt+.06f?.9f:0);
        Pick(2.4f,.55f,behind?180:26);
    }
    void Begin(MonsterStrike m)
    {
        FlowBegin(m);current=m;stage=0;landed=false;stall=0;lastAt=transform.position;fired=0;
    }
    void Perform(MonsterStrike m,float t)
    {
        float whole=m.Duration;bool struck=t>=m.startup,over=t>=m.startup+m.active;
        switch(m.id)
        {
            case "CrabPincer":
                if(struck && stage==0){stage=1;SeaFoam.Splash(Skin(Brain.Motion.Point("ClawTipR")),.9f,1,14);}
                break;
            case "CrabShear":
                // The brain's own contact follows the left claw; the right one crosses it.
                if(struck && !over)Reach("ClawTipR",1.1f,shear);
                break;
            case "CrabScuttle":
                if(struck && !over)
                {
                    if(Random.value<Time.deltaTime*40)SeaFoam.Splash(Skin(transform.position-transform.forward*2+transform.right*Random.Range(-2.5f,2.5f)),.6f,1.1f,6);
                    // It has stopped although it is still running: something solid is in its way.
                    float want=m.advance/(m.startup*.43f+m.active)*Time.deltaTime,went=Flat(transform.position-lastAt).magnitude;
                    stall=went<want*.3f?stall+Time.deltaTime:0;
                    if(stall>.10f && t>m.startup+.12f && Against()){Crash();return;}
                }
                lastAt=transform.position;
                break;
            case "CrabSlam":
                if(t>m.startup*.60f && stage==0){stage=1;SeaFoam.Splash(transform.position,2.6f,1.6f,34);}
                if(!landed && t>=m.startup+m.active*.35f)
                {
                    landed=true;Tremor.Emit(transform.position,42,transform);SeaFoam.Splash(transform.position+Vector3.up*.2f,3.4f,3.4f,80);
                    AudioCuePlayer.Play("SeaWave",transform.position,Bus.Combat,.8f,false,24);
                    Wash(transform.position,8.5f,9.5f,.75f,wash);
                }
                break;
            case "CrabToll":
                if(!landed && struck){landed=true;Toll(true);}
                break;
            case "CrabFroth":
                // Eleven of them over a second and a half, fanned out as it nods.
                while(struck && fired<11 && t>m.startup+m.active*fired/11f){Blow(fired);fired++;}
                break;
            case "CrabShutter":
                if(!landed && t>=m.startup+m.active*.94f)
                {
                    landed=true;SeaFoam.Splash(Skin(transform.position+transform.forward*3),1.6f,1.4f,26);
                    foreach(var h in Players().ToArray()){var d=Flat(h.transform.position-transform.position);if(d.magnitude<5.4f && Vector3.Angle(transform.forward,d)<62)Deal(h,doors,transform.position,h.transform.position+Vector3.up);}
                }
                break;
            case "CrabBrood":
                // Four knocks, and then they are answered.
                float[] knocks={0,.28f,.56f,.84f};
                while(stage<4 && t>=m.startup+m.active*knocks[stage]){var at=Skin(Brain.Motion.Point(stage%2==0?"ClawTipL":"ClawTipR"));SeaFoam.Splash(at,.6f,.9f,12);Ripple(at,9,1.1f);AudioCuePlayer.Play("CrabKnock",at,Bus.Combat,.7f,false,30);stage++;}
                if(!landed && over){landed=true;Call();}
                break;
        }
    }
    int fired;
    // A second limb in the same blow: it touches whoever the brain's own contact has not.
    readonly HashSet<Health> reached=new();MonsterStrike reachedIn;
    void Reach(string socket,float radius,MonsterStrike rule)
    {
        if(reachedIn!=current || stage==0){reached.Clear();reachedIn=current;stage=1;}
        var at=Brain.Motion.Point(socket);
        foreach(var h in Players().ToArray())
        {
            if(reached.Contains(h) || Brain.Struck(h) || (h.transform.position+Vector3.up*.9f-at).magnitude>radius+.55f)continue;
            reached.Add(h);Deal(h,rule,transform.position,h.transform.position+Vector3.up);
        }
    }
    void Wash(Vector3 at,float speed,float reach,float height,MonsterStrike rule)
    {
        at=Skin(at);var r=SeaRing.Send(at,speed,reach,height,SeaFoam.Spray);r.Hit=(h,_)=>{if(!DungeonParty.Guest && !Brain.Struck(h)){Deal(h,rule,at,h.transform.position+Vector3.up*.4f);StatusBearer.Apply(h,StatusKind.Wet);}};
        RoyalHazard.Share("sea","ring",at,speed,reach,height,0);
    }
    // The bell. It carries to every corner of the hall that has no pier before it.
    void Toll(bool harms)
    {
        var from=Brain.Motion.Joint("BellMouth") is Transform b?b.position:transform.position+Vector3.up*3;
        AudioCuePlayer.Play("CrabBell",from,Bus.Combat,1,false,8);Stimulus.Emit(from,transform,NoiseKind.Mechanism,60);
        var at=Ground(transform.position)+Vector3.up*.9f;var ring=SeaRing.Send(at,17,34,.05f,SeaRing.Sound);RoyalHazard.Share("sea","ring",at,17,34,.05f,1);
        if(!harms)return;
        Tolls++;
        ring.Hit=(h,_)=>
        {
            if(DungeonParty.Guest)return;
            if(Sheltered(at,h.transform.position)){TollsStopped++;return;}
            Deal(h,deafen,at,h.transform.position+Vector3.up*1.4f);StatusBearer.Apply(h,StatusKind.Silenced);
            if(h.TryGetComponent<CombatController>(out var c))c.Notice("The bell has taken your voice");
        };
        Fill(Mathf.Min(RiteDepth-.04f,surface+.07f),.05f);
    }
    void Blow(int n)
    {
        Bubbles++;
        var from=Brain.Motion.Joint("Maw") is Transform m?m.position+transform.forward*.5f:transform.position+transform.forward*2+Vector3.up;
        var way=Quaternion.Euler(Random.Range(-22f,4f),(n%2==0?-1:1)*(4+n*3.4f),0)*transform.forward;
        var b=SeaBubble.Blow(from,way*Random.Range(3.2f,4.8f),Random.Range(.30f,.52f),Random.Range(6f,8.5f));
        b.Touched=h=>{if(DungeonParty.Guest)return;Deal(h,bubble,b.transform.position,h.transform.position+Vector3.up);StatusBearer.Apply(h,StatusKind.Wet);StatusBearer.Apply(h,StatusKind.Weakened);};
        b.Blocked=at=>Solid(at,b.Radius);foam.Add(b.gameObject);foam.RemoveAll(x=>!x);
        if(n%3==0)AudioCuePlayer.Play("Bubble",from,Bus.Attacks,.4f,false,60);
    }
    // What it has raised under the floor: up to three of them, out of the drains by the walls.
    void Call()
    {
        if(DungeonParty.Guest)return;
        var kind=Resources.Load<MonsterDefinition>(Folder+"Relicback");if(!kind || !kind.prefab)return;
        int n=Mathf.Clamp(2+RoyalHazard.Party().Count()/2,2,3);
        for(int i=0;i<n;i++)
        {
            float side=i%2==0?-1:1;var at=Reachable(Hall.TransformPoint(side*(floor.hx-3.4f),0,Mathf.Lerp(-14,12,n<2?.5f:i/(n-1f))),2);
            SeaFoam.Splash(at,1,1.6f,24);var body=Instantiate(kind.prefab,at,Quaternion.LookRotation(Flat(transform.position-at).normalized),World.transform);
            body.name="Relicback (called)";if(body.TryGetComponent<Relicback>(out var r))r.Answer(this);Called++;
            if(body.TryGetComponent<MonsterBrain>(out var brain) && Brain.Target)StartCoroutine(Loose(brain));
        }
        AudioCuePlayer.Play("RelicbackAlert",transform.position,Bus.Voices,.6f);
    }
    System.Collections.IEnumerator Loose(MonsterBrain b){yield return new WaitForSeconds(.8f);if(b && !b.Life.IsDead && Brain.Target)b.Quarry(Brain.Target,Brain.Target.transform.position);}
    void ClearChapel(){foreach(var g in foam)if(g)Destroy(g);foam.Clear();}

    // A pier or a wall before it, and not merely somebody it has run into.
    bool Against()
    {
        if(NearPier(transform.position+transform.forward*1.6f,3.4f).HasValue)return true;
        var l=Hall.InverseTransformPoint(transform.position+transform.forward*3.2f);return Mathf.Abs(l.x)>floor.hx-1.2f || Mathf.Abs(l.z)>floor.hz-1.2f || FloorAt(l)>.5f;
    }
    // ---- Going down ----
    // It has run its own length into a pier.
    void Crash()
    {
        Crashes++;var pier=NearPier(transform.position,4.6f);var at=pier.HasValue?Vector3.Lerp(transform.position,pier.Value,.7f):transform.position+transform.forward*2;
        Tremor.Emit(at,46,transform);HuntCue.Burst(at+Vector3.up*2,new Color(.7f,.7f,.64f),40,Vector3.up);SeaFoam.Mist(at+Vector3.up*1.5f,1.6f,9,new Color(.6f,.6f,.55f,.22f));
        AudioCuePlayer.Play("CrabCrash",at,Bus.Combat,.95f,false,14);
        // A blow to nothing but itself: it costs it a little, and its footing.
        if(!DungeonParty.Guest)Life.ReceiveHit(Mathf.RoundToInt(Life.maxHealth*.012f),at);
        if(!Life.IsDead)Fell(pier.HasValue?pierFell:pierFell*.6f);
    }
    public void Fell(float seconds)
    {
        if(Now!=Phase.Chapel || Felled || Life.IsDead)return;
        Fells++;felledAt=Time.time;felledUntil=Time.time+Brain.Motion.Length("Topple")+seconds;
        Brain.Halt();Begin(null);Brain.enabled=false;
        AudioCuePlayer.Play("CrabTopple",transform.position+Vector3.up,Bus.Combat,.9f,false,14);
        // The seam behind its face and the soft of its mouth are in reach while it lies there.
        if(volumes)
        {
            if(!opened){opened=true;volumes.Track("Seam",()=>Brain.Motion.Point("Horn")-transform.forward*.75f+Vector3.up*-.05f,.85f,BodyPart.Gap);volumes.Track("Maw",()=>Brain.Motion.Point("Maw"),.55f,BodyPart.Gap);}
            volumes.GapsOpen=true;
        }
    }
    bool opened;
    void Lie()
    {
        float t=Time.time-felledAt,down=Brain.Motion.Length("Topple"),up=Brain.Motion.Length("Right");
        if(t<down){Brain.Motion.Play("Topple",t/down);if(t>=down*.55f && t-Time.deltaTime<down*.55f){Tremor.Emit(transform.position,36,transform);SeaFoam.Splash(transform.position,3.4f,2.4f,60);}return;}
        float left=felledUntil-Time.time;
        if(left>up){Brain.Motion.Play("Toppled",-1);if(Random.value<Time.deltaTime*7)SeaFoam.Splash(Skin(transform.position+transform.right*Random.Range(-3f,3f)),.5f,.5f,5);return;}
        if(left>0){Brain.Motion.Play("Right",1-left/up);if(volumes)volumes.GapsOpen=false;return;}
        Rise();
    }
    void Rise(){felledUntil=-1;if(volumes)volumes.GapsOpen=false;Brain.enabled=true;nextPick=Time.time+.5f;Seek();}
    // ---- What a blow does to it besides hurting ----
    float ChapelWeigh(CombatImpact hit)
    {
        if(!Shuttered || Felled || !hit.source)return 1;
        return Vector3.Angle(transform.forward,Flat(hit.source.position-transform.position))<62?shutterKeeps:1.15f;
    }
    void ChapelStruck(CombatImpact hit)
    {
        Joints();
        if(Shuttered && hit.source && Vector3.Angle(transform.forward,Flat(hit.source.position-transform.position))<62){HuntCue.Burst(hit.point,new Color(.9f,.7f,.5f),7);AudioCuePlayer.Play("Armor",hit.point,Bus.Combat,.5f,false,40);return;}
        float wear=hit.damage*(hit.stagger>=1?1.5f:1);
        if(!BellGone && bell && (hit.point-(bell.position+bell.up*.6f)).magnitude<1.35f){Dent(wear,hit.point);return;}
        // The nearest leg takes the wear of anything that lands on a leg.
        int pair=-1;float near=.62f;
        for(int i=0;i<legs.Length;i++)
        {
            if(legGone[i])continue;
            for(int k=0;k<legs[i].Length;k+=3)
            {
                Transform a=legs[i][k],b=legs[i][k+1],c=legs[i][k+2];if(!a || !b || !c)continue;
                float d=Mathf.Min(Off(hit.point,a.position,b.position),Mathf.Min(Off(hit.point,b.position,c.position),Off(hit.point,c.position,c.position+c.up*1.05f)));
                if(d<near){near=d;pair=i;}
            }
        }
        if(pair<0)return;
        legWear[pair]+=wear;HuntCue.Burst(hit.point,new Color(1,.62f,.35f),4+(int)(5*legWear[pair]/legHealth));
        if(legWear[pair]<legHealth)return;
        legGone[pair]=true;AudioCuePlayer.Play("CrabLeg",hit.point,Bus.Combat,.9f,false,20);
        foreach(int k in new[]{2,5})if(legs[pair][k]){HuntCue.Burst(legs[pair][k].position,new Color(.95f,.55f,.3f),22,Vector3.up);SeaFoam.Splash(legs[pair][k].position,.5f,.8f,10,SeaFoam.Bile);}
        Brain.data.speed*=.9f;Brain.data.turnSpeed*=.92f;BossVariants.Records.WeakPoint("cathedral","the legs");Notice("Its legs give under it");Fell(legFell);
    }
    static float Off(Vector3 p,Vector3 a,Vector3 b){var d=b-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(1e-5f,d.sqrMagnitude));return (p-a-d*t).magnitude;}
    void Dent(float wear,Vector3 at)
    {
        float was=BellWear;BellWear+=wear;AudioCuePlayer.Play("BellHit",at,Bus.Combat,.6f,false,30);HuntCue.Burst(at,new Color(.6f,.9f,.75f),8);
        for(int i=0;i<bellBits.Count;i++){float at_=bellHealth*(i+1)/(bellBits.Count+1f);if(was<at_ && BellWear>=at_){HuntCue.Burst(bellBits[i].position,new Color(.55f,.85f,.7f),20,Vector3.up);AudioCuePlayer.Play("BellCrack",at,Bus.Combat,.7f,false,24);}}
        if(BellWear<bellHealth)return;
        // It comes away in one piece and takes the Toll with it.
        BellGone=true;AudioCuePlayer.Play("CrabBell",at,Bus.Combat,.9f,false,12);BossVariants.Records.WeakPoint("cathedral","the bell");Notice("The bell is broken off its back");
        SeaFoam.Mist(bell.position,1,8,new Color(.5f,.65f,.58f,.25f));
        if(Brain.Strike!=null && Brain.Strike.id=="CrabToll")Brain.Halt();
        if(!DungeonParty.Guest)Shed("BellBronze",bell.position+Flat(bell.position-transform.position).normalized*1.6f);
    }
    // A piece of it that falls to the floor and may be carried off.
    void Shed(string spoil,Vector3 at)
    {
        var item=Resources.Load<ItemDefinition>(Folder+spoil);if(!item || !item.worldPrefab)return;
        var piece=Instantiate(item.worldPrefab,at,Random.rotation);piece.name=item.id+" (shed)";piece.GetComponent<LootItem>().SetData(item.Create());
        if(piece.TryGetComponent<Rigidbody>(out var rb))rb.linearVelocity=Flat(at-transform.position).normalized*3+Vector3.up*2.5f;
    }
    // The clips put every bone back each frame; what is broken is hidden again after them.
    void ChapelLate()
    {
        if(legs==null || !crabBody)return;
        for(int i=0;i<legs.Length;i++)if(legGone[i])foreach(int k in new[]{2,5})if(legs[i][k])legs[i][k].localScale=Vector3.one*.001f;
        for(int i=0;i<bellBits.Count;i++)if(BellGone || BellWear>=bellHealth*(i+1)/(bellBits.Count+1f))bellBits[i].localScale=Vector3.one*.001f;
        if(BellGone && bell)bell.localScale=Vector3.one*.001f;
        if(brow)brow.localScale=hornsTaken?Vector3.one*.001f:Vector3.one;
    }
    bool hornsTaken;
}

// A bubble of the crab's froth: it wanders after whoever is nearest, and bursts on the first thing it touches.
public sealed class SeaBubble : MonoBehaviour
{
    public System.Action<Health> Touched;public System.Func<Vector3,bool> Blocked;
    public float Radius {get;private set;}
    Vector3 go;float until,seed;Renderer skin;
    public static SeaBubble Blow(Vector3 at,Vector3 go,float radius,float seconds)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);ColliderStrip.Strip(o);o.name="Froth";o.transform.position=at;o.transform.localScale=Vector3.one*.1f;
        var b=o.AddComponent<SeaBubble>();b.go=go;b.Radius=radius;b.until=Time.time+seconds;b.seed=Random.value*9;b.skin=o.GetComponent<Renderer>();
        b.skin.sharedMaterial=SeaFoam.Water();b.skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;SeaFoam.Tint(b.skin,new Color(.80f,.96f,.90f,.34f));return b;
    }
    void Update()
    {
        Health prey=null;float near=14*14;
        foreach(var h in RoyalHazard.Party()){float d=(h.transform.position+Vector3.up-transform.position).sqrMagnitude;if(d<near){near=d;prey=h;}}
        var want=prey?(prey.transform.position+Vector3.up*1.05f-transform.position).normalized*2.1f:Vector3.zero;
        go=Vector3.MoveTowards(go,want+Vector3.up*(.25f*Mathf.Sin(Time.time*1.7f+seed)),Time.deltaTime*2.6f);transform.position+=go*Time.deltaTime;
        float wobble=Radius*2,s=Mathf.MoveTowards(transform.localScale.x,wobble,Time.deltaTime*1.6f);transform.localScale=new Vector3(s*(1+.06f*Mathf.Sin(Time.time*6+seed)),s*(1-.06f*Mathf.Sin(Time.time*6+seed)),s);
        if(prey && near<(Radius+.42f)*(Radius+.42f)){Touched?.Invoke(prey);Pop();return;}
        if(Time.time>until || Blocked!=null && Blocked(transform.position))Pop();
    }
    void Pop(){SeaFoam.Splash(transform.position,Radius*.8f,.4f,9);AudioCuePlayer.Play("BubblePop",transform.position,Bus.Attacks,.4f,false,70);Destroy(gameObject);}
}
