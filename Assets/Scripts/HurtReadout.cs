using System.Collections.Generic;
using UnityEngine;

// RR-008: every source of harm to the player shows on screen.
// A blow puts a red mark at the edge of a ring around the crosshair, on the side it came from, for a second.
// Damage from a status (bleeding, poison, burning) rises as "-2 Bleeding" in the status's colour just above the
// status squares, and while one is wearing the player down a line under the squares names it, what it costs
// and what ends it.
public sealed class HurtReadout : MonoBehaviour
{
    struct Blow{public Vector3 from;public float born;public bool heavy;}
    struct Tick{public string text;public Color colour;public float born;}
    readonly List<Blow> blows=new();
    readonly List<Tick> ticks=new();
    static HurtReadout live;
    Health watched;
    int impactFrame=-1;
    // The latest tick of each status, for the line under the squares.
    readonly Dictionary<StatusKind,int> lastTick=new();
    GUIStyle style;
    public static int Blows {get;private set;}
    public static int Ticks {get;private set;}
    public static string LastTick {get;private set;}="";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("Hurt Readout");
        DontDestroyOnLoad(o);
        live=o.AddComponent<HurtReadout>();
    }
    void OnEnable()=>Health.AnyDamage+=Took;
    void OnDisable(){Health.AnyDamage-=Took;Watch(null);}
    void Update()
    {
        var me=DungeonParty.Local<PlayerAttack>();
        Watch(me?me.GetComponent<Health>():null);
    }
    void Watch(Health h)
    {
        if(h==watched)return;
        if(watched)watched.Impact-=Struck;
        watched=h;blows.Clear();ticks.Clear();lastTick.Clear();
        if(watched)watched.Impact+=Struck;
    }
    void Struck(CombatImpact hit)
    {
        impactFrame=Time.frameCount;
        if(!hit.source || !watched)return;
        Blows++;
        blows.Add(new Blow{from=hit.source.position,born=Time.time,heavy=hit.damage>=15});
        if(blows.Count>8)blows.RemoveAt(0);
    }
    // A blow reports its impact after the damage, in the same frame; anything else that hurts with no blow is a status.
    void Took(Health who,int amount)
    {
        if(!watched || who!=watched || amount<=0)return;
        var bearer=StatusBearer.Of(who,false);
        if(!bearer)return;
        StatusDefinition cause=null;
        foreach(var kind in bearer.All)
        {
            var d=StatusTuning.Live.For(kind);
            if(d!=null && d.harmful && d.damage>0 && d.tick>0 && (cause==null || d.damage>cause.damage))cause=d;
        }
        if(cause==null)return;
        // Defer one frame: a blow in this same frame is a blow, not a tick.
        StartCoroutine(Later(cause,amount,Time.frameCount));
    }
    System.Collections.IEnumerator Later(StatusDefinition cause,int amount,int frame)
    {
        yield return null;
        if(impactFrame==frame)yield break;
        Ticks++;
        LastTick=$"-{amount} {cause.name}";
        lastTick[cause.kind]=amount;
        ticks.Add(new Tick{text=LastTick,colour=cause.colour,born=Time.time});
        if(ticks.Count>6)ticks.RemoveAt(0);
    }
    public static string Remedy(StatusKind kind)=>kind switch
    {
        StatusKind.Bleeding=>"a bandage or salve stops it",
        StatusKind.Poisoned=>"a salve cures it",
        StatusKind.Burning=>"water puts it out",
        _=>"it wears off"
    };
    // The line under the status squares: what is wearing the player down.
    public static string Line(StatusBearer bearer,IReadOnlyDictionary<StatusKind,int> seen=null)
    {
        if(!bearer)return "";
        var parts=new List<string>();
        foreach(var kind in bearer.All)
        {
            var d=StatusTuning.Live.For(kind);
            if(d==null || !d.harmful || d.damage<=0 || d.tick<=0)continue;
            int each=seen!=null && seen.TryGetValue(kind,out var n)?n:d.damage;
            parts.Add($"{d.name}: -{each} health every {(d.tick==1?"second":d.tick+" seconds")}, {Remedy(kind)}");
        }
        return string.Join("   ",parts);
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || !watched || watched.IsDead)return;
        var eye=Camera.main;
        style??=new GUIStyle(GUI.skin.label){font=UiGuild.Face,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=17};
        var keep=GUI.color;var matrix=GUI.matrix;
        var centre=new Vector2(Screen.width*.5f,Screen.height*.5f);
        if(eye)for(int i=blows.Count-1;i>=0;i--)
        {
            var b=blows[i];
            float age=Time.time-b.born;
            if(age>1.1f){blows.RemoveAt(i);continue;}
            var to=Vector3.ProjectOnPlane(b.from-watched.transform.position,Vector3.up);
            var ahead=Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up);
            if(to.sqrMagnitude<.0001f || ahead.sqrMagnitude<.0001f)continue;
            float angle=Vector3.SignedAngle(ahead,to,Vector3.up);
            GUI.matrix=matrix;
            GUIUtility.RotateAroundPivot(angle,centre);
            GUI.color=new Color(.9f,.08f,.06f,(b.heavy?.95f:.8f)*(1-age/1.1f));
            float w=b.heavy?96:70,h=b.heavy?12:9;
            GUI.DrawTexture(new Rect(centre.x-w*.5f,centre.y-150,w,h),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(centre.x-w*.25f,centre.y-150-h*.8f,w*.5f,h*.8f),Texture2D.whiteTexture);
        }
        GUI.matrix=matrix;
        float y=Screen.height-118;
        for(int i=ticks.Count-1;i>=0;i--)
        {
            var t=ticks[i];
            float age=Time.time-t.born;
            if(age>1.2f){ticks.RemoveAt(i);continue;}
            var r=new Rect(centre.x-90,y-30-age*(BossBar.Showing?14:40),180,24);
            GUI.color=new Color(0,0,0,.8f*(1-age/1.2f));GUI.Label(new Rect(r.x+1,r.y+1,r.width,r.height),t.text,style);
            GUI.color=new Color(Mathf.Max(t.colour.r,.6f),t.colour.g,t.colour.b,1-age/1.2f);GUI.Label(r,t.text,style);
        }
        var line=Line(StatusBearer.Of(watched,false),lastTick);
        if(line!="")
        {
            var r=new Rect(centre.x-360,y+46,720,22);
            GUI.color=new Color(0,0,0,.85f);GUI.Label(new Rect(r.x+1,r.y+1,r.width,r.height),line,style);
            GUI.color=new Color(1,.85f,.8f);GUI.Label(r,line,style);
        }
        GUI.color=keep;
    }
}
