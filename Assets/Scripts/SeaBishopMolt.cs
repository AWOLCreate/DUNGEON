using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Molt. Once, when the crab has lost half its life: the screen goes dark for a breath, and when it comes back the thing
// is reeling before the altar with everybody standing off from it. It goes down on its belly; a seam of light runs along its
// back; the two halves of its shell fall open with the chapel on one and the bell on the other. The saint's face stays where
// it is, and up behind it, hands over its brow, comes the man whose face it is. He roars; he takes hold of the three horns
// and draws them out of the crab like a sword, and they are the head of a trident; he strikes it once and leaps down.
// Fourteen seconds, one clock for both bodies (clips "Molt" of Crab and SeaBishop, made together in Art/Cathedral/Creatures).
// Nothing in it hurts anybody and nobody can be hurt, it can be skipped, and it is one life from first to last.
public sealed partial class SeaBishop
{
    [Header("The Molt")]
    [Range(.1f,.9f)] public float moltAt=.5f;
    [Tooltip("Seconds of the scene, matched to the Molt clips, and of the dark before it.")] public float moltSeconds=14,dark=.4f;
    // Where he comes down, ahead of where the crab lay.
    public const float Leap=3.6f;
    public int Molts {get;private set;}
    public float MoltedAt {get;private set;}=-1;
    public float MoltTime=>Now==Phase.Molting && staged?Time.time-clock:0;
    public SeaScene Scene=>scene;
    MonsterDefinition risen,shell;MonsterMotion crabMotion,manMotion;GameObject manBody;Renderer[] manSkin;Light manLight;
    SeaScene scene;SeaHusk husk;bool staged;float clock,was;
    public SeaHusk Husk=>husk;
    void BeginMolt()
    {
        if(Molts>0 || Now!=Phase.Chapel || Life.IsDead)return;
        Molts++;MoltedAt=Time.time;Now=Phase.Molting;
        // Whatever was under way ends: the blow, the fall, the bubbles, the water on its way to somebody.
        LetGo();felledUntil=-1;if(volumes)volumes.GapsOpen=false;
        Brain.Halt();Begin(null);Brain.enabled=false;Life.Invulnerable=true;
        AudioCuePlayer.Play("CrabMolt",transform.position+Vector3.up*2,Bus.Combat,.95f,false,8);
        staged=false;was=0;scene=SeaScene.Open(this);RoyalHazard.Share("clear","",transform.position);
        crabMotion=Brain.Motion;shell=Brain.data;risen=Resources.Load<MonsterDefinition>(Folder+"SeaBishop");
        if(!risen || !risen.prefab || !risen.prefab.TryGetComponent<MonsterBrain>(out var model) || !model.visual)
        {
            // No second body in this build: the crab fights on to the end.
            Debug.LogWarning("The Sea Bishop has not been imported (Dungeon > Drowned Cathedral > Import creatures).");moltAt=0;Life.Invulnerable=false;Now=Phase.Chapel;Brain.enabled=true;if(scene)Destroy(scene.gameObject);return;
        }
        risen=Instantiate(risen);risen.name="SeaBishop";
        manBody=Instantiate(model.visual,transform.position,transform.rotation,transform);manBody.name="Body";
        manMotion=new MonsterMotion(manBody,risen);manSkin=manBody.GetComponentsInChildren<Renderer>(true);foreach(var r in manSkin)r.enabled=false;
        manLight=new GameObject("His light").AddComponent<Light>();manLight.transform.SetParent(manMotion.Joint("Head")??manBody.transform,false);manLight.type=LightType.Point;manLight.color=new Color(.35f,1,.85f);manLight.range=7;manLight.intensity=0;manLight.shadows=LightShadows.None;ShadowBudget.Fill.Add(manLight);LightLife.Skip.Add(manLight);
        if(manBody.TryGetComponent<TideSway>(out var sway))sway.Bind(manBody);
    }
    // In the dark: the middle of the basin, everybody before it at a distance, nobody in the way of the light.
    void Stage()
    {
        staged=true;clock=Time.time;
        var at=new Vector3(0,FloorAt(new Vector3(0,0,3)),3);transform.SetPositionAndRotation(Hall.TransformPoint(at),Quaternion.LookRotation(-Hall.forward));
        int n=0;
        foreach(var h in Party())
        {
            if(!World.InHall(h.transform.position,-1))continue;
            float side=(n%2==0?1:-1)*(n+1)/2*1.7f;var to=new Vector3(side,0,-10.5f);to.y=FloorAt(to)+.05f;Put(h,Hall.TransformPoint(to),Hall.rotation);n++;
        }
        if(manBody.TryGetComponent<TideSway>(out var sway))sway.Lay();
        foreach(var b in FindObjectsByType<Relicback>())if(b)b.Hide(2);
    }
    void Molting()
    {
        HallTick();Life.Invulnerable=true;
        if(!staged){if(Time.time-MoltedAt<dark){crabMotion.Play("HeavyHit",Mathf.Clamp01((Time.time-MoltedAt)/.9f));return;}Stage();}
        float t=Mathf.Min(Time.time-clock,moltSeconds),before=was;was=t;bool Past(float at)=>t>=at && before<at;
        crabMotion.Play("Molt",t/moltSeconds,1,.02f);manMotion.Play("Molt",t/moltSeconds,1,.02f);
        var back=crabMotion.Point("Horn");
        // It reels, and every stagger puts it lower.
        if(Past(.5f) || Past(1.1f) || Past(1.8f)){SeaFoam.Splash(Skin(transform.position+transform.right*(Past(1.1f)?2.6f:-2.6f)),1.4f,1.2f,24);Tremor.Emit(transform.position,18,transform);AudioCuePlayer.Play("CrabStep",transform.position,Bus.Combat,.9f,false,20);}
        if(Past(2.55f)){SeaFoam.Splash(transform.position,3.6f,2.2f,70);Tremor.Emit(transform.position,40,transform);AudioCuePlayer.Play("CrabTopple",transform.position,Bus.Combat,.95f,false,10);AudioCuePlayer.Quiet(.75f);}
        // Something inside: the seam lights from end to end.
        if(t>3 && t<4.6f)
        {
            float k=Mathf.InverseLerp(3,4.5f,t);var along=back-transform.forward*(2.1f*k*Random.value)+Vector3.up*.1f;
            if(Random.value<Time.deltaTime*30)HuntCue.Burst(along,new Color(.45f,1,.85f),5,Vector3.up*1.4f);
            manLight.intensity=6*k*(.7f+.3f*Mathf.PerlinNoise(t*9,0));
        }
        if(Past(3.05f) || Past(3.6f) || Past(4.1f))AudioCuePlayer.Play("CrabCrack",back,Bus.Combat,.85f,false,14);
        // The shell opens. What stood on its brow was never a horn.
        if(Past(4.55f))
        {
            hornsTaken=true;foreach(var r in manSkin)r.enabled=true;
            SeaFoam.Splash(transform.position+Vector3.up*1.4f,2.6f,4.2f,120);SeaFoam.Mist(transform.position+Vector3.up*1.6f,2.6f,18);
            AudioCuePlayer.Quiet(0);AudioCuePlayer.Play("CrabSplit",transform.position+Vector3.up*2,Bus.Combat,1,false,6);Tremor.Emit(transform.position,46,transform);
        }
        if(Past(5.05f) || Past(5.3f))AudioCuePlayer.Play("BishopGrip",back,Bus.Combat,.7f,false,20);
        if(t>4.6f)manLight.intensity=Mathf.MoveTowards(manLight.intensity,2.4f,Time.deltaTime*3);
        if(t>4.8f && t<8.5f && Random.value<Time.deltaTime*12)SeaFoam.Splash(manMotion.Point("Chest"),.35f,.1f,3);
        // He finds his voice, and the water answers.
        if(Past(7.75f)){AudioCuePlayer.Play("BishopRoar",manMotion.Point("Head"),Bus.Voices,1,false,4);Tremor.Emit(transform.position,44,transform);Fill(RiteDepth,.09f);SeaFoam.Mist(manMotion.Point("Head")+transform.forward*.5f,.5f,6);Ripple(transform.position,16,1.6f);}
        if(Past(9.62f)){AudioCuePlayer.Play("BishopDraw",back,Bus.Combat,.95f,false,8);SeaFoam.Splash(back,.7f,1.8f,40);}
        if(Past(12.0f))
        {
            AudioCuePlayer.Play("BishopStrike",transform.position+Vector3.up,Bus.Combat,1,false,6);Tremor.Emit(transform.position,50,transform);SeaFoam.Splash(transform.position+Vector3.up,3,3.6f,110);
            var ring=SeaRing.Send(Skin(transform.position),13,26,.35f,SeaFoam.Spray);ring.Hit=null;
        }
        if(Past(13.72f)){var down=Skin(transform.position+transform.forward*Leap);SeaFoam.Splash(down,1.9f,2.2f,60);AudioCuePlayer.Play("SeaWave",down,Bus.Combat,.7f,false,16);Tremor.Emit(down,24,transform);}
        if(t>=moltSeconds)Part();
    }
    // Fallen before the game was closed: he lies there as himself, and what he came out of is long gone.
    void Shed()
    {
        var def=Resources.Load<MonsterDefinition>(Folder+"SeaBishop");if(!def || !def.prefab || !def.prefab.TryGetComponent<MonsterBrain>(out var model) || !model.visual)return;
        risen=Instantiate(def);risen.name="SeaBishop";manBody=Instantiate(model.visual,transform.position,transform.rotation,transform);manBody.name="Body";
        if(crabBody)Destroy(crabBody);crabBody=null;Molts=1;
        if(Brain.Motion!=null)Brain.Become(risen,manBody);else{Brain.data=risen;Brain.visual=manBody;}
    }
    // For the machines of a party's guests: each of the two bodies by itself for as long as there is one to be seen, with the
    // motion it is in. The one with the life in it comes last.
    public const string Hornless="Hornless";
    public IEnumerable<(Transform body,string kind,MonsterMotion motion,string how)> Bodies()
    {
        if(Brain.Motion==null || !isActiveAndEnabled)yield break;
        if(husk)yield return (husk.transform,"Crab",husk.Motion,Hornless);
        if(crabBody)yield return (crabBody.transform,"Crab",Now==Phase.Molting?crabMotion:Brain.Motion,hornsTaken?Hornless:Now.ToString());
        if(manBody && (!crabBody || manSkin!=null && manSkin.Length>0 && manSkin[0].enabled))yield return (manBody.transform,"SeaBishop",crabBody?manMotion:Brain.Motion,Brain.State.ToString());
    }
    public static void Unhorn(MonsterMotion m,bool gone){var horn=m?.Joint("Horn");if(horn)horn.localScale=gone?Vector3.one*.001f:Vector3.one;}
    // To the leap, for whoever has seen it. What would have happened on the way has happened, without fourteen seconds of noise in one.
    internal void Skip()
    {
        const float leap=13.2f;if(Now!=Phase.Molting || !staged || Time.time-clock>=leap)return;
        clock=Time.time-leap;was=leap;hornsTaken=true;foreach(var r in manSkin)r.enabled=true;manLight.intensity=2.4f;
        AudioCuePlayer.Quiet(0);AudioCuePlayer.Play("BishopRoar",manMotion.Point("Head"),Bus.Voices,.8f,false,8);Fill(RiteDepth,.12f);
    }
    // The two of them part: the shell stays where it fell, and the life goes on in him.
    void Part()
    {
        crabBody.transform.SetParent(World.transform,true);husk=crabBody.AddComponent<SeaHusk>();husk.Lay(this,crabMotion);
        crabBody=null;foreach(var r in manSkin)r.enabled=true;hornsTaken=true;
        transform.position=Ground(transform.position+transform.forward*Leap);manBody.transform.localPosition=Vector3.zero;manBody.transform.localRotation=Quaternion.identity;
        Brain.Become(risen,manBody);if(volumes)volumes.reach=6.5f;opened=false;if(TryGetComponent<BossVariant>(out var kind))kind.Dress(manBody);
        if(manBody.TryGetComponent<TideSway>(out var sway))sway.Lay();
        Life.Invulnerable=false;Now=Phase.Bishop;SettledAt=Time.time;World.HallFoe="the Sea Bishop";
        if(scene)scene.Close();
        RiteBegin();Brain.enabled=true;nextPick=Time.time+1.1f;Seek();
    }
}

// What a player sees of the Molt: his own eyes shut, seven shots, black bars, and his eyes open again where he stood. The
// ears stay on his head. Each player's own machine decides whether he is there to see it.
public sealed class SeaScene : MonoBehaviour
{
    readonly struct Shot
    {
        public readonly float from,to,wide;public readonly Vector3 eyeA,eyeB,atA,atB;
        // Written as the clips are, in the creature's own frame: x to its left, y behind it, z up.
        public Shot(float from,float to,float wide,Vector3 eyeA,Vector3 eyeB,Vector3 atA,Vector3 atB){this.from=from;this.to=to;this.wide=wide;this.eyeA=Turn(eyeA);this.eyeB=Turn(eyeB);this.atA=Turn(atA);this.atB=Turn(atB);}
        static Vector3 Turn(Vector3 v)=>new(-v.x,v.z,-v.y);
    }
    static readonly Shot[] shots={
        new(0,2.5f,52,new(-5,-11,1.5f),new(-4.4f,-9.8f,1.6f),new(0,-.3f,2.2f),new(0,-.4f,1.9f)),
        new(2.5f,4.5f,50,new(-1.7f,-6.8f,1.35f),new(-1.1f,-5.6f,1.45f),new(0,-1.1f,1.75f),new(0,-1,1.6f)),
        new(4.5f,7.35f,50,new(-3.6f,-8.4f,1.1f),new(-2.6f,-7.6f,1.5f),new(.1f,-.2f,1.9f),new(0,.1f,2.6f)),
        new(7.35f,9.05f,47,new(1.9f,-5.4f,2.2f),new(1.5f,-4.8f,2.4f),new(0,.2f,2.7f),new(0,.25f,2.9f)),
        new(9.05f,11.35f,50,new(-3.4f,-6.4f,2),new(-2.8f,-6.2f,2.1f),new(0,-.2f,2.1f),new(-.2f,-.1f,3)),
        new(11.35f,12.65f,52,new(.2f,-10,1.3f),new(.2f,-9.4f,1.3f),new(0,0,2.5f),new(0,0,2.4f)),
        new(12.65f,14.2f,52,new(3,-9.6f,1.2f),new(2.6f,-9,1.4f),new(0,-1.2f,2.3f),new(-.1f,-2.9f,1.7f))};
    SeaBishop boss;Camera eye,own;CombatController who;FirstPersonViewModel hands;readonly List<Renderer> hidden=new();float opened,closing=-1;bool there;GUIStyle big,small;
    public bool Watching=>there && closing<0;
    public int ShotNow {get;private set;}=-1;
    public static SeaScene Open(SeaBishop b)
    {
        var s=new GameObject("The Molt").AddComponent<SeaScene>();s.boss=b;s.opened=Time.time;
        var me=DungeonParty.Local<PlayerAttack>();
        s.there=me && me.playerCamera && me.TryGetComponent<Health>(out var life) && !life.IsDead && b.World.InHall(me.transform.position,-1);
        if(!s.there)return s;
        s.own=me.playerCamera;s.who=me.GetComponent<CombatController>();return s;
    }
    void Begin()
    {
        eye=new GameObject("Molt camera"){tag="MainCamera"}.AddComponent<Camera>();eye.transform.SetParent(transform,false);eye.CopyFrom(own);eye.nearClipPlane=.12f;eye.depth=own.depth+1;
        // His hands belong to his own eyes; other eyes see the whole of him.
        hands=own.GetComponentInChildren<FirstPersonViewModel>(true);if(hands)hands.enabled=false;
        foreach(var r in own.GetComponentsInChildren<Renderer>())if(r.enabled){r.enabled=false;hidden.Add(r);}
        own.enabled=false;
    }
    void LateUpdate()
    {
        if(!boss || !there)return;
        // Nobody plays while it lasts: the same lock an open pack sets.
        if(closing<0){if(who)who.MenuOpen=true;}
        else {if(Time.time-closing>.5f)Destroy(gameObject);return;}
        float t=boss.MoltTime;if(t<=0)return;
        if(!eye)Begin();
        if(t>.6f && (GameKeys.Down(KeyCode.Escape) || GameKeys.Down(KeyCode.Space) || GameKeys.Down(KeyCode.Return)))boss.Skip();
        int i=0;while(i<shots.Length-1 && t>=shots[i].to)i++;ShotNow=i;var s=shots[i];
        float u=Mathf.SmoothStep(0,1,Mathf.InverseLerp(s.from,s.to,t));if(GameSettings.ReducedMotion)u=.5f;
        var from=boss.transform.TransformPoint(Vector3.Lerp(s.eyeA,s.eyeB,u));var at=boss.transform.TransformPoint(Vector3.Lerp(s.atA,s.atB,u));
        if(!GameSettings.ReducedMotion)
        {
            float k=Kick(t,2.55f,.05f)+Kick(t,4.55f,.06f)+Kick(t,7.8f,.05f)+Kick(t,12,.09f)+Kick(t,13.72f,.04f);
            from+=new Vector3(Mathf.PerlinNoise(t*23,1)-.5f,Mathf.PerlinNoise(2,t*23)-.5f,Mathf.PerlinNoise(t*23,5)-.5f)*(k*2);
        }
        eye.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));eye.fieldOfView=s.wide;
    }
    static float Kick(float t,float at,float how)=>t<at?0:how*Mathf.Exp(-(t-at)*4.5f);
    public void Close()
    {
        if(closing>=0)return;
        closing=Time.time;Restore();
    }
    void Restore()
    {
        if(own)own.enabled=true;if(eye)eye.enabled=false;
        foreach(var r in hidden)if(r)r.enabled=true;hidden.Clear();if(hands)hands.enabled=true;
        if(there && who)who.MenuOpen=false;
    }
    void OnDestroy(){if(closing<0)Restore();AudioCuePlayer.Quiet(0);}
    void OnGUI()
    {
        if(!there || !boss)return;
        GUI.depth=-60;float w=Screen.width,h=Screen.height,t=boss.MoltTime;
        void Fill(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);}
        float bars=closing>=0?1-Mathf.Clamp01((Time.time-closing)/.45f):Mathf.Clamp01((Time.time-opened)/.4f),bar=h*.115f*bars;
        Fill(new Rect(0,0,w,bar),Color.black);Fill(new Rect(0,h-bar,w,bar),Color.black);
        // Dark at the start, over the change of place, and for an instant as his eyes open again.
        float night=closing>=0?.6f*(1-Mathf.Clamp01((Time.time-closing)/.4f)):t<=0?Mathf.Clamp01((Time.time-opened)/(boss.dark*.9f)):1-Mathf.Clamp01(t/.45f);
        if(night>0)Fill(new Rect(0,0,w,h),new Color(0,0,0,night));
        if(closing>=0){GUI.color=Color.white;return;}
        float name=Mathf.Clamp01((t-11.5f)/.5f)*Mathf.Clamp01((13.4f-t)/.4f);
        if(name>0)
        {
            float s=Mathf.Max(.7f,h/1080f);big??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};small??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter};big.fontSize=Mathf.RoundToInt(46*s);small.fontSize=Mathf.RoundToInt(19*s);
            GUI.color=new Color(0,0,0,.55f*name);GUI.Label(new Rect(2,h*.72f+2,w,64*s),SeaBishop.RisenTitle.ToUpperInvariant(),big);
            GUI.color=new Color(.86f,1,.96f,name);GUI.Label(new Rect(0,h*.72f,w,64*s),SeaBishop.RisenTitle.ToUpperInvariant(),big);GUI.color=new Color(.98f,.66f,.36f,name);GUI.Label(new Rect(0,h*.72f+60*s,w,30*s),SeaBishop.RisenSubtitle,small);
        }
        if(t>1 && t<11){GUI.color=new Color(1,1,1,.38f);GUI.Label(new Rect(w-150,h-bar+8,140,24),"Space: skip");}
        GUI.color=Color.white;
    }
}

// What he left: the crab's shell, open and empty, its legs still under it. It is something to stand behind, until he points
// at it; then the water in it gets up and runs. A pier breaks it a little more each time, and the third time it stays down.
public sealed class SeaHusk : MonoBehaviour
{
    public enum State { Lying, Waking, Running, Falling, Gone }
    public State Now {get;private set;}=State.Lying;
    public int Runs {get;private set;}
    public int Struck {get;private set;}
    public const int Most=3;
    public bool Stands=>Now==State.Lying && Runs<Most;
    [Tooltip("Metres a second.")] public float pace=11.5f;
    SeaBishop boss;MonsterMotion motion;float since;Vector3 way;float gone,reach;readonly HashSet<Health> hit=new();BoxCollider hull;UnityEngine.AI.NavMeshObstacle block;MonsterStrike rule;Transform horn;
    public void Lay(SeaBishop b,MonsterMotion m)
    {
        boss=b;motion=m;since=Time.time;name="The empty shell";horn=m.Joint("Horn");
        if(TryGetComponent<TideSway>(out var sway))sway.enabled=false;
        hull=gameObject.AddComponent<BoxCollider>();hull.center=new Vector3(0,.95f,.1f);hull.size=new Vector3(4.2f,1.9f,2.7f);
        block=gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();block.shape=UnityEngine.AI.NavMeshObstacleShape.Box;block.center=hull.center;block.size=hull.size;block.carving=true;block.carveOnlyStationary=true;
        rule=new MonsterStrike{id="CrabScuttle",damage=34,stagger=1,push=8,blockable=false,defense=Defense.None};
    }
    public bool Ready=>Now==State.Lying && Runs<Most;
    public MonsterMotion Motion=>motion;
    // Gets up and runs at where somebody is standing, and past it.
    public void Charge(Vector3 at)
    {
        if(!Ready)return;
        Runs++;hit.Clear();gone=0;way=at-transform.position;way.y=0;reach=Mathf.Max(12,way.magnitude+7);way=way.sqrMagnitude>.01f?way.normalized:transform.forward;Go(State.Waking);hull.enabled=block.enabled=false;
        AudioCuePlayer.Play("CrabWake",transform.position+Vector3.up,Bus.Combat,.75f,false,14);SeaFoam.Splash(transform.position,3,2,50);
    }
    void Go(State s){Now=s;since=Time.time;}
    // He is dead: on its feet it goes down once more, and lying it stays as it lies.
    public void Crumble(float after){if(Now!=State.Gone)StartCoroutine(Sink(after));}
    System.Collections.IEnumerator Sink(float after)
    {
        yield return new WaitForSeconds(after);
        if(Now is State.Waking or State.Running)Go(State.Falling);else if(Now==State.Lying)Go(State.Gone);
    }
    void Update()
    {
        float t=Time.time-since;
        switch(Now)
        {
            case State.Lying:motion.Play("Husk",1);break;
            case State.Waking:
                motion.Play("HuskWake",t/motion.Length("HuskWake"));transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(way),Time.deltaTime*170);
                if(Random.value<Time.deltaTime*20)SeaFoam.Splash(transform.position+Random.insideUnitSphere*2+Vector3.up*1.5f,.3f,.2f,3);
                if(t>=motion.Length("HuskWake"))Go(State.Running);
                break;
            case State.Running:
                motion.Play("HuskRun",-1);transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(way),Time.deltaTime*400);
                var next=transform.position+way*(pace*Time.deltaTime);gone+=pace*Time.deltaTime;
                if(Random.value<Time.deltaTime*40)SeaFoam.Splash(boss.Skin(transform.position-way*1.5f),.7f,1.1f,6);
                if(!DungeonParty.Guest)foreach(var h in RoyalHazard.Party())
                {
                    if(hit.Contains(h) || h.IsDead)continue;var d=h.transform.position-transform.position;if(Mathf.Abs(d.y)>2.2f)continue;d.y=0;if(d.magnitude>2.5f)continue;
                    hit.Add(h);Struck++;h.ReceiveHit(new CombatImpact(transform,h.transform.position+Vector3.up,rule.id,"SeaBishop",rule.damage,rule.stagger,rule.push,rule,way));
                }
                if(gone>=reach || boss.Blocks(next+way*2.1f)){Go(State.Falling);AudioCuePlayer.Play("CrabCrash",transform.position+way*2,Bus.Combat,.85f,false,14);Tremor.Emit(transform.position,32,transform);SeaFoam.Mist(transform.position+way*2+Vector3.up,1.4f,8,new Color(.6f,.6f,.55f,.2f));break;}
                transform.position=boss.Ground2(next);
                break;
            case State.Falling:
                float full=motion.Length("HuskFall");motion.Play("HuskFall",t/full);
                if(t>=full*.5f && t-Time.deltaTime<full*.5f){SeaFoam.Splash(transform.position,3,1.8f,50);AudioCuePlayer.Play("CrabTopple",transform.position,Bus.Combat,.8f,false,14);}
                if(t<full)break;
                bool done=Runs>=Most || boss.Now==SeaBishop.Phase.Fallen;Go(done?State.Gone:State.Lying);hull.enabled=true;block.enabled=true;
                break;
            case State.Gone:motion.Play("Husk",1);break;
        }
    }
    // The horns went with him.
    void LateUpdate(){if(horn)horn.localScale=Vector3.one*.001f;}
}
