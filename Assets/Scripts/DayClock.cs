using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The expedition day. Every dungeon day starts at 6 AM and reaches 10 PM after about thirty real minutes.
// By 10 PM the party should be back outside, to rest in the caravan or return to camp. Anyone still underground
// after nightfall is worn down by the dark, and at midnight is carried out: the day is spent as a night at the
// caravan without its recovery, or as a return to camp when no night can be spent there.
// The clock only runs in the dungeon; camp and the guild are outside the expedition day.
public sealed class DayClock:MonoBehaviour
{
    public const float Dawn=6,Nightfall=22,Midnight=24;
    // Real seconds from 6 AM to 10 PM.
    public static float DayLength=1800;
    // Test and developer control: a multiplier on how fast the day passes.
    public static float Rate=1;
    public static float Hour {get;private set;}=Dawn;
    public static bool Running {get;private set;}
    public static bool Night=>Running && Hour>=Nightfall;
    // Underground after nightfall.
    public static bool Benighted {get;private set;}
    public static bool Underground {get;private set;}
    public static int CarriedOut {get;private set;}
    public static int Drained {get;private set;}
    public static string Warning {get;private set;}="";
    public static int Warnings {get;private set;}
    public static float RealSecondsLeft=>Mathf.Max(0,(Nightfall-Hour)/16*DayLength/Mathf.Max(.01f,Rate));
    static DayClock live;
    static int clockDay=-1;
    float warningUntil,drainAt;
    int stage;
    Light sun;float sunBase;Color sunTint,ambientBase;bool lit;
    GUIStyle face,banner;
    Texture2D fill;
    Canvas healthCanvas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("Day Clock");
        DontDestroyOnLoad(o);
        live=o.AddComponent<DayClock>();
        SceneManager.sceneLoaded+=(_,_)=>live.Arrive();
        live.Arrive();
    }
    // 12-hour reading, to the nearest five minutes so the face is calm.
    public static string Reading(float hour)
    {
        int minutes=Mathf.FloorToInt(Mathf.Clamp(hour,0,24)*60/5)*5;
        int h=minutes/60%24,m=minutes%60;
        return $"{(h%12==0?12:h%12)}:{m:00} {(h<12?"AM":"PM")}";
    }
    public static void SetHour(float hour)
    {
        Hour=Mathf.Clamp(hour,Dawn,Midnight);
        if(live)live.stage=Stage(Hour);   // a set time owes no warnings for the hours skipped
    }
    static void SetHourKeepingWarnings(float hour)=>Hour=Mathf.Clamp(hour,Dawn,Midnight);
    // A new day: dawn again, and the warnings are owed again.
    public static void NewDay()
    {
        Hour=Dawn;Benighted=false;Warning="";
        if(live){live.stage=0;live.warningUntil=0;}
        if(RunManager.Instance)clockDay=RunManager.Instance.currentDay;
    }
    static int Stage(float hour)=>hour>=Midnight?5:hour>=Nightfall?4:hour>=21.5f?3:hour>=21?2:hour>=20?1:0;
    void Arrive()
    {
        Running=SceneManager.GetActiveScene().name=="DungeonScene";
        lit=false;sun=null;
        // Every expedition leaves camp at dawn.
        NewDay();
    }
    void Update()
    {
        var run=RunManager.Instance;
        if(!Running || !run || DungeonParty.Guest){Benighted=false;return;}
        if(run.currentDay!=clockDay)NewDay();
        // Developer builds: F4 moves the day on an hour, to try the evening without the wait.
        if(Debug.isDebugBuild && GameKeys.Down(KeyCode.F4))SetHourKeepingWarnings(Hour+1);
        var who=DungeonParty.Local<PlayerAttack>();
        Underground=who && KistaWorld.Live && KistaWorld.Live.Indoors(who.transform.position);
        Hour=Mathf.Min(Midnight,Hour+Time.deltaTime*Rate*16/Mathf.Max(1,DayLength));
        Benighted=Hour>=Nightfall && Underground;
        int now=Stage(Hour);
        if(now>stage)
        {
            stage=now;
            Tell(now switch
            {
                1=>"Dusk. Two hours until nightfall.",
                2=>Underground?"One hour until nightfall. Start back for the surface.":"One hour until nightfall.",
                3=>Underground?"Night falls in half an hour. Get outside.":"Night falls in half an hour. Rest in the caravan or return to camp.",
                4=>Underground?"Night has fallen. The dark is wearing you down. Get outside.":"Night has fallen. Rest in the caravan or return to camp.",
                _=>Underground?"":"Midnight. Rest in the caravan or return to camp."
            },now>=3);
            if(now==5 && Underground)CarryOut(run,who);
        }
        // Coming up late, or going back down after dark.
        if(Benighted && Time.time>=drainAt)
        {
            drainAt=Time.time+5/Mathf.Max(1,Rate);
            var life=who.GetComponent<Health>();
            // The dark never kills on its own; it leaves a player at the mercy of whatever finds them.
            if(life && !life.IsDead && life.CurrentHealth>1)
            {
                int loss=Mathf.Min(life.CurrentHealth-1,Mathf.Max(1,Mathf.RoundToInt(life.maxHealth*.01f)));
                bool guarded=life.Invulnerable;
                if(!guarded){life.TakeDamage(loss);Drained+=loss;}
            }
        }
        if(!WorldMood.Live)Sky();   // WorldMood lights the sky when it is there
    }
    // A line for the player from outside the clock, such as a modifier found in the dungeon.
    public static void Warn(string text){if(live)live.Tell(text,false);}
    void Tell(string text,bool urgent)
    {
        if(string.IsNullOrEmpty(text))return;
        Warning=text;Warnings++;warningUntil=Time.unscaledTime+7;
        AudioCuePlayer.UI(urgent?"Denied":"Rest",.35f);
        Debug.Log("Day clock: "+Reading(Hour)+" "+text);
    }
    void CarryOut(RunManager run,PlayerAttack who)
    {
        CarriedOut++;
        string told=run.CarriedOutAtMidnight();
        Debug.Log("Day clock: carried out. "+told);
        if(SceneManager.GetActiveScene().name!="DungeonScene")return;
        var zone=FindAnyObjectByType<CaravanZone>();
        if(zone && who)
        {
            var body=who.GetComponent<CharacterController>();
            var at=zone.GetComponent<Collider>()?zone.GetComponent<Collider>().bounds.center:zone.transform.position;
            if(Physics.Raycast(at+Vector3.up*2,Vector3.down,out var floor,8,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))at=floor.point+Vector3.up*.1f;
            if(body)body.enabled=false;
            who.transform.position=at;
            if(body)body.enabled=true;
        }
        NewDay();
        Warning=told;Warnings++;warningUntil=Time.unscaledTime+10;
    }
    // The sky outside dims from six in the evening and is dark by ten.
    void Sky()
    {
        if(!lit)
        {
            sun=RenderSettings.sun?RenderSettings.sun:FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);
            if(sun){sunBase=sun.intensity;sunTint=sun.color;}
            ambientBase=RenderSettings.ambientLight;
            lit=true;
        }
        float dusk=Mathf.SmoothStep(0,1,Mathf.InverseLerp(18,Nightfall,Hour));
        float dark=dusk;
        if(sun)
        {
            sun.intensity=sunBase*Mathf.Lerp(1,.12f,dark);
            sun.color=Color.Lerp(sunTint,new Color(.45f,.5f,.9f),dark*.8f);
        }
        RenderSettings.ambientLight=Color.Lerp(ambientBase,ambientBase*new Color(.3f,.34f,.55f),dark);
    }
    public static Color FaceColor(float hour)=>hour>=Nightfall?new Color(1,.42f,.38f):hour>=21?new Color(1,.62f,.3f):hour>=20?new Color(1,.82f,.45f):new Color(.93f,.93f,.86f);
    void OnGUI()
    {
        if(!Running || DungeonParty.Guest || !RunManager.Instance)return;
        face??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=15,fontStyle=FontStyle.Bold};
        banner??=new GUIStyle(GUI.skin.box){alignment=TextAnchor.MiddleCenter,fontSize=15,fontStyle=FontStyle.Bold,wordWrap=true};
        if(!fill){fill=new Texture2D(1,1);fill.SetPixel(0,0,Color.white);fill.Apply();}
        var run=RunManager.Instance;
        // Top left, under the day and health readouts (the health bar is on a 1920x1080 canvas, so its bottom is
        // found through that canvas's scale); the top centre belongs to the run status line.
        if(!healthCanvas)healthCanvas=FindAnyObjectByType<HealthBarUI>()?.GetComponent<Canvas>();
        // Drawn at 1080p size, scaled to the screen and the text size setting (RR-005), so it reads at 1440p and up.
        float scale=Mathf.Max(1,Screen.height/1080f)*GameSettings.Scale;
        var matrix=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float x=16,top=Mathf.Max(124,(152+24+10)*(healthCanvas?healthCanvas.scaleFactor:Screen.height/1080f)/scale);
        var old=GUI.color;
        if(!GuildHud.Showing){
        GUI.BeginGroup(new Rect(0,top-124,Screen.width/scale,Screen.height/scale));
        GUI.Box(new Rect(x,124,160,42),GUIContent.none);
        var tint=FaceColor(Hour);
        GUI.color=tint;
        string state=Hour>=Nightfall?(Underground?"Night, underground":"Night"):Hour>=20?"Dusk":"";
        GUI.Label(new Rect(x,126,160,22),$"{Reading(Hour)}{(state==""?"":"   "+state)}",face);
        // The day as a bar: 6 AM at the left, 10 PM at the right.
        GUI.color=new Color(1,1,1,.18f);GUI.DrawTexture(new Rect(x+10,152,140,6),fill);
        GUI.color=tint;GUI.DrawTexture(new Rect(x+10,152,140*Mathf.InverseLerp(Dawn,Nightfall,Hour),6),fill);
        // The expedition's known modifiers, under the clock.
        if(KistaWorld.Live && ExpeditionModifiers.Banner!="")
        {
            var size=GUI.skin.label.CalcSize(new GUIContent(ExpeditionModifiers.Banner));
            GUI.color=new Color(0,0,0,.6f);GUI.DrawTexture(new Rect(x,168,size.x+12,22),fill);
            GUI.color=new Color(.98f,.9f,.72f);GUI.Label(new Rect(x+6,168,420,22),ExpeditionModifiers.Banner);
        }
        GUI.EndGroup();
        }
        GUI.matrix=matrix;
        if(Benighted)
        {
            // The dark closes in at the edges of the view.
            float pulse=.16f+.06f*Mathf.Sin(Time.unscaledTime*2.2f);
            GUI.color=new Color(.02f,.02f,.08f,pulse);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),fill);
        }
        if(Time.unscaledTime<warningUntil && Warning!="")
        {
            GUI.color=FaceColor(Mathf.Max(Hour,20));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.Box(new Rect(Screen.width*.5f/scale-260,124,520,34),Warning,banner);
            GUI.matrix=matrix;
        }
        GUI.color=old;
    }
}

public sealed partial class KistaWorld
{
    // Underground: within the walls of any room, or in the passages and stairs between them (the box that holds
    // all the rooms). The caravan and the road to the gate are outside.
    public bool Indoors(Vector3 point)
    {
        if(plan==null || rooms.Count==0)return false;
        var all=new Bounds();bool any=false;
        for(int i=0;i<rooms.Count && i<plan.rooms.Count;i++)
        {
            if(!rooms[i])continue;
            var r=plan.rooms[i];var pt=rooms[i].InverseTransformPoint(point);
            if(Mathf.Abs(pt.x)<r.width/2+.5f && Mathf.Abs(pt.z)<r.length/2+.5f && pt.y>-2.5f && pt.y<r.height+2)return true;
            float reach=Mathf.Max(r.width,r.length)/2;
            var box=new Bounds(rooms[i].position+Vector3.up*r.height/2,new Vector3(reach*2,r.height+5,reach*2));
            if(any)all.Encapsulate(box);else{all=box;any=true;}
        }
        return any && all.Contains(point);
    }
}
