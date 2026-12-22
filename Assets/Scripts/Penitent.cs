using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// The Drowned Penitent. They walk their round in file, hoods down, each with a candle that the water never put out, and they
// want nothing of anybody. Walk with them, or stand aside, and they go by. Run at them, block the way, strike one, or put out
// the light in front, and it is another matter: every one of them turns at once.
// At the flood they stop where they are and sing; while they sing no eel comes up. When the first of the file falls the rest
// are lost for a little while: they stand with their candles and do not know where to go.
[RequireComponent(typeof(MonsterBrain))]
public sealed class Penitent : MonoBehaviour
{
    public enum Mood { Walking, Singing, Lost, Roused }
    public static readonly List<Penitent> All=new();
    [Tooltip("Metres a second in procession, and between one and the next.")] public float pace=.62f,spacing=1.75f;
    [Tooltip("Metres of the ring they walk, from the place they were found.")] public float round=6.5f;
    [Tooltip("How near somebody may stand before they are in the way, and for how long.")] public float room=1.15f,patience=.7f;
    [Tooltip("Seconds without a quarry before they take up the round again.")] public float forgives=11;
    public Mood Now {get;private set;}=Mood.Walking;
    public Penitent Head {get;private set;}
    public int Roused {get;private set;}
    public int Songs {get;private set;}
    public bool Lit {get;private set;}=true;
    MonsterBrain brain;readonly SleepWalk feet=new();readonly List<Vector3> trail=new();Vector3 home;Vector3[] stops;int stop;float lostUntil=-1,quiet,unease,seek;bool ready;Light candle;float glow;AudioSource voice;Transform flame;
    // Song over a place: the eels hear it.
    public static bool Sung(Vector3 at,float within=20){foreach(var p in All)if(p && p.Now==Mood.Singing && !p.brain.Life.IsDead && (p.transform.position-at).sqrMagnitude<within*within)return true;return false;}
    void Awake(){brain=GetComponent<MonsterBrain>();All.Add(this);candle=GetComponentInChildren<Light>();if(candle){glow=candle.intensity;LightLife.Skip.Add(candle);}}
    void OnDestroy(){All.Remove(this);if(brain && brain.Life!=null){brain.Life.Impact-=Struck;brain.Life.Died-=Fallen;}}
    void Init()
    {
        if(brain.Motion==null)return;
        ready=true;home=transform.position;flame=brain.Motion.Joint("Flame");brain.Life.Impact+=Struck;brain.Life.Died+=Fallen;
        if(TryGetComponentInBody<TideSway>(out var sway))sway.Bind(brain.visual);
        brain.enabled=false;Join();
    }
    bool TryGetComponentInBody<T>(out T c){c=brain.visual?brain.visual.GetComponentInChildren<T>():default;return c!=null;}
    // The first of them found in a place leads; the others fall in behind in the order they came.
    void Join()
    {
        Head=All.Where(p=>p && p.ready && !p.brain.Life.IsDead && p.Head==p && (p.home-home).sqrMagnitude<20*20).OrderBy(p=>(p.home-home).sqrMagnitude).FirstOrDefault()??this;
        if(Head==this)Lay();
    }
    // Sent out of its round, from hall to hall, singing as it goes; where it ends it takes up a round again (DungeonEventsCathedral).
    public bool Pilgrim {get;private set;}
    public int Following=>File.Count()-1;
    public bool Go(List<Vector3> way)
    {
        if(!ready || Head!=this || Now!=Mood.Walking || way==null || way.Count==0)return false;
        stops=way.ToArray();stop=0;Pilgrim=true;feet.Forget();return true;
    }
    void Arrive(){Pilgrim=false;home=transform.position;Lay();}
    IEnumerable<Penitent> File=>All.Where(p=>p && p.Head==Head && !p.brain.Life.IsDead);
    int Place(){int n=0;foreach(var p in All){if(p==this)return n;if(p && p.Head==Head && p!=Head && !p.brain.Life.IsDead)n++;}return n;}
    // The round: up to six places about where they were found, each of which can be walked to from the last.
    void Lay()
    {
        var list=new List<Vector3>();var path=new NavMeshPath();var from=home;float turn=Mathf.Repeat(Mathf.Abs(GetInstanceID())*37f,360);
        for(int i=0;i<6;i++)
        {
            var at=home+Quaternion.Euler(0,turn+i*60,0)*Vector3.forward*round;if(!NavMesh.SamplePosition(at,out var hit,2.5f,NavMesh.AllAreas))continue;
            if(!NavMesh.CalculatePath(from,hit.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)continue;
            list.Add(hit.position);from=hit.position;
        }
        stops=list.ToArray();stop=0;trail.Clear();
    }
    void Update()
    {
        if(!ready){Init();return;}
        Flame();
        // The brain plays the death, and slept through the procession.
        if(brain.Life.IsDead){if(!brain.enabled)brain.enabled=true;if(voice){voice.Stop();voice=null;}return;}
        if(Now==Mood.Roused){Hunting();return;}
        if(!Head || Head.brain.Life.IsDead){if(lostUntil<0){lostUntil=Time.time+7;Now=Mood.Lost;}if(Time.time>=lostUntil){lostUntil=-1;Now=Mood.Walking;Head=null;home=transform.position;Join();}}
        // At the flood they stop and sing.
        bool flood=CathedralTide.Live && CathedralTide.Live.Level>.55f && Now!=Mood.Lost && CathedralPlan.Here(KistaWorld.Live?.plan);
        if(flood && Now==Mood.Walking){Now=Mood.Singing;Songs++;}
        else if(!flood && Now==Mood.Singing)Now=Mood.Walking;
        Listen();if(Now==Mood.Roused)return;
        switch(Now)
        {
            case Mood.Lost:brain.Motion.Play("Lost",-1);break;
            case Mood.Singing:brain.Motion.Play("Sing",-1);Song();break;
            default:Walk();break;
        }
        // On the way they sing as they walk, and the song comes with them.
        if(Pilgrim && Now==Mood.Walking){Song();if(voice)voice.transform.position=transform.position+Vector3.up*1.5f;}
        else if(Now!=Mood.Singing && voice){voice.Stop();voice=null;}
    }
    void Walk()
    {
        bool still;
        if(Head==this)
        {
            if(stops==null || stops.Length<2 && !Pilgrim){brain.Motion.Play("Idle",-1);return;}
            still=feet.Go(transform,stops[stop],Pilgrim?pace*1.5f:pace,150);
            if(still || feet.Lost){if(Pilgrim && stop>=stops.Length-1)Arrive();else stop=(stop+1)%stops.Length;}
            if(trail.Count==0 || (trail[^1]-transform.position).sqrMagnitude>.09f){trail.Add(transform.position);if(trail.Count>220)trail.RemoveRange(0,40);}
            still=feet.Heading==Vector3.zero;
        }
        else
        {
            // Each keeps its place on the way the first has gone.
            float back=(Place()+1)*spacing;var line=Head.trail;Vector3 want=Head.transform.position-Head.transform.forward*back;
            float left=back;var last=Head.transform.position;
            for(int i=line.Count-1;i>=0;i--){float d=Vector3.Distance(last,line[i]);if(d>=left){want=Vector3.Lerp(last,line[i],left/Mathf.Max(.001f,d));left=0;break;}left-=d;last=line[i];}
            float far=Vector3.Distance(want,transform.position);still=feet.Go(transform,want,(Head.Pilgrim?pace*1.5f:pace)*Mathf.Clamp(.4f+far*.7f,.5f,1.7f),170,.18f);
            if(still)transform.rotation=Quaternion.RotateTowards(transform.rotation,Head.transform.rotation,90*Time.deltaTime);
        }
        // Feet at the pace the body goes.
        going=Mathf.Lerp(going,(transform.position-stepped).magnitude/Mathf.Max(.001f,Time.deltaTime),Time.deltaTime*5);stepped=transform.position;
        brain.Motion.Play(still?"Idle":"Procession",-1,still?1:Mathf.Clamp(going/Stride,.6f,2.2f));
    }
    // Metres a second the Procession clip covers at its own speed.
    const float Stride=.42f;float going;Vector3 stepped;
    void Song()
    {
        if(Head!=this || voice)return;
        voice=AudioCuePlayer.Play("PenitentSong",transform.position+Vector3.up*1.5f,Bus.Voices,.5f,true,30);
    }
    // Nobody has done anything yet. Whether they are about to.
    void Listen()
    {
        if(Time.time<seek)return;seek=Time.time+.1f;float was=unease;
        // Incense quiets them, whoever is standing about in it.
        if(SwingingCenser.Soothes(transform.position)){unease=Mathf.Max(0,unease-.1f);return;}
        foreach(var h in RoyalHazard.Party())
        {
            var d=h.transform.position-transform.position;if(Mathf.Abs(d.y)>2)continue;d.y=0;float m=d.magnitude;
            if(m<room)unease+=.1f/patience;
            // Running at them, or fighting within arm's reach of them.
            else if(m<4.2f && h.TryGetComponent<CharacterController>(out var c) && Vector3.Dot(c.velocity,-d.normalized)>4.2f)unease+=.08f;
        }
        if(unease<=was)unease=Mathf.Max(0,unease-.05f);
        if(was<.45f && unease>=.45f)AudioCuePlayer.Play("PenitentIdle",transform.position+Vector3.up*1.5f,Bus.Voices,.6f);
        if(unease>=1){Health near=RoyalHazard.Party().OrderBy(h=>(h.transform.position-transform.position).sqrMagnitude).FirstOrDefault();Wake(near);}
    }
    void Struck(CombatImpact hit)
    {
        if(brain.Life.IsDead)return;
        Health by=hit.source?hit.source.GetComponentInParent<Health>():null;Wake(by);
        // Struck down in the middle of the song: whatever it was keeping quiet hears it stop.
        if(CathedralTide.Live && CathedralTide.Live.Level>.55f)foreach(var e in SluiceEel.All)if(e)e.Startle(transform.position);
    }
    // All of them, at once.
    public void Wake(Health by)
    {
        if(Now==Mood.Roused)return;
        foreach(var p in File.ToArray())p.Rouse(by);if(Now!=Mood.Roused)Rouse(by);
        AudioCuePlayer.Play("PenitentAlert",transform.position+Vector3.up*1.5f,Bus.Voices,.8f);
    }
    void Rouse(Health by)
    {
        if(Now==Mood.Roused || brain.Life.IsDead)return;
        Pilgrim=false;Now=Mood.Roused;Roused++;unease=0;quiet=Time.time;lostUntil=-1;brain.enabled=true;if(by && !by.IsDead)brain.Quarry(by,by.transform.position);
        if(voice){voice.Stop();voice=null;}
    }
    void Hunting()
    {
        if(brain.Target || brain.Committed || brain.State is HuntState.Flinch or HuntState.Stagger)quiet=Time.time;
        if(!brain.Committed && SwingingCenser.Soothes(transform.position))quiet=Mathf.Min(quiet,Time.time-forgives);
        if(Time.time-quiet<forgives)return;
        // It is over. They find the file again.
        Now=Mood.Walking;brain.Halt();brain.enabled=false;feet.Forget();unease=0;
        if(!Head || Head.brain.Life.IsDead){Head=null;home=transform.position;Join();}
    }
    void Fallen(){Pilgrim=false;if(Lit){Lit=false;AudioCuePlayer.Play("CandleOut",transform.position+Vector3.up,Bus.World,.4f);SeaFoam.Mist(flame?flame.position:transform.position+Vector3.up,.2f,3,new Color(.6f,.6f,.6f,.25f));}}
    void Flame()
    {
        float want=Lit?1:0;if(flame)flame.localScale=Vector3.one*Mathf.Max(.001f,Mathf.MoveTowards(flame.localScale.x,want,Time.deltaTime*3));
        if(candle)candle.intensity=Mathf.MoveTowards(candle.intensity,Lit?glow*(.82f+.3f*Mathf.PerlinNoise(Time.time*6,GetInstanceID()*.013f))*(Now==Mood.Singing?1.5f:1):0,Time.deltaTime*8);
    }
}
