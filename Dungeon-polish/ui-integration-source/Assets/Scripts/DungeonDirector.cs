using UnityEngine;
using System;

// Phase IX: the pace of an expedition. It reads what has actually happened (how deep, which day, how long,
// how loud, how hard the last fight was) and turns that into one number and one mood.
// It never changes a creature's health, damage or speed, and never places anything: it only says how restless the dungeon is.
public enum Mood { Calm, Uneasy, Active, Hunting, Intense, Relief }

[Serializable]
public sealed class DirectorTuning
{
    public static DirectorTuning Live=new();
    // Each contribution is capped on its own, then the sum is clamped to 0-100.
    [Min(0)] public float depth=30, perDay=8, dayCap=32, perMinute=1.2f, timeCap=20, noise=.35f, noiseCap=30, apart=8, apartBeyond=14;
    // A party with someone past half dead is eased off by up to this much.
    [Min(0)] public float mercy=10;
    // Mood thresholds on the settled threat.
    public float uneasy=25, active=50, hunting=75;
    // Threat moves toward its target at these rates per second: up quickly, down slowly.
    [Min(0)] public float rise=14, fall=5;
    // After a real fight the dungeon lets go for a while: threat is held to this share.
    [Min(0)] public float reliefSeconds=40, minimumFight=4;
    [Range(0,1)] public float reliefShare=.4f;
    // How restless creatures are at threat 0 and at threat 100, and during relief.
    public float quiet=.7f, restless=1.5f, resting=.6f;
    public bool enabled=true;
}

public struct DirectorInputs
{
    // 0 at the gate to 1 at the deepest room, for the deepest living player.
    public float depth;
    public int day;
    public float minutes,noise,spread;
    // Creatures that currently see a player they are after.
    public int fighting;
    // Living creatures in the dungeon, and how badly the worst-off living player is hurt (0 unhurt to 1).
    public int population;
    public float hurt;
}

public sealed partial class DungeonDirector : MonoBehaviour
{
    public static DungeonDirector Live {get;private set;}
    // What creatures read. 1 when nothing directs.
    public static float Activity=>Live && DirectorTuning.Live.enabled && !DungeonParty.Guest?Live.activity:1;
    public float Threat {get;private set;}
    public float Target {get;private set;}
    public Mood Mood {get;private set;}
    public DirectorInputs Inputs {get;private set;}
    public float ReliefLeft=>Mathf.Max(0,reliefUntil-Time.time);
    public int Fights {get;private set;}
    // A test, or a later event, may supply the inputs itself.
    public Func<DirectorInputs> Source;
    float activity=1,reliefUntil,fightSince=-1,started,nextRead;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(Live)return;
        var home=new GameObject("Dungeon director");
        DontDestroyOnLoad(home);
        Live=home.AddComponent<DungeonDirector>();
    }
    public void Restart(){Threat=Target=0;Mood=Mood.Calm;reliefUntil=0;fightSince=-1;started=Time.time;activity=DirectorTuning.Live.quiet;Fights=0;}
    void OnEnable(){if(!Live)Live=this;started=Time.time;}
    public static float Score(in DirectorInputs i)
    {
        var r=DirectorTuning.Live;
        float sum=Mathf.Clamp01(i.depth)*r.depth+Mathf.Min(r.dayCap,Mathf.Max(0,i.day-1)*r.perDay)+Mathf.Min(r.timeCap,Mathf.Max(0,i.minutes)*r.perMinute)+
            Mathf.Min(r.noiseCap,Mathf.Max(0,i.noise)*r.noise)+(i.spread>r.apartBeyond?r.apart:0)-r.mercy*Mathf.Clamp01((i.hurt-.5f)*2);
        return Mathf.Clamp(sum,0,100);
    }
    DirectorInputs Read()
    {
        var world=KistaWorld.Live;
        var input=new DirectorInputs{noise=Stimulus.Pressure,minutes=(Time.time-started)/60,day=world && world.plan!=null?Mathf.Max(1,world.plan.day):1};
        var players=FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude);
        Vector3 low=default,high=default;bool any=false;
        foreach(var p in players)
        {
            if(!p.TryGetComponent<Health>(out var life) || life.IsDead)continue;
            var at=p.transform.position;
            input.hurt=Mathf.Max(input.hurt,1-life.HealthPercent);
            if(!any){low=high=at;any=true;}
            else{low=Vector3.Min(low,at);high=Vector3.Max(high,at);}
            if(world && world.plan!=null)
            {
                float best=float.MaxValue,depth=0;
                foreach(var room in world.plan.rooms)
                {
                    float d=(room.center-at).sqrMagnitude;
                    if(d<best){best=d;depth=room.depth;}
                }
                input.depth=Mathf.Max(input.depth,depth);
            }
        }
        input.spread=any?Vector3.Distance(low,high):0;
        foreach(var body in MonsterVolumes.Active)
        {
            if(body.Brain && !body.Brain.Life.IsDead)input.population++;
            if(body.Brain && !body.Brain.Life.IsDead && body.Brain.Target && body.Brain.Seen && !body.Brain.Feud)input.fighting++;
        }
        return input;
    }
    void Update()
    {
        if(DungeonParty.Guest || !DirectorTuning.Live.enabled)return;
        if(Time.time<nextRead && Source==null){Settle(Time.deltaTime);return;}
        nextRead=Time.time+.5f;
        Inputs=Source!=null?Source():Read();
        Respond();
        Settle(Time.deltaTime);
    }
    void Settle(float dt)
    {
        var r=DirectorTuning.Live;
        bool fight=Inputs.fighting>0;
        if(fight && fightSince<0)fightSince=Time.time;
        if(!fight && fightSince>=0)
        {
            // A fight that really was one earns a breather. A glance across a room does not.
            if(Time.time-fightSince>=r.minimumFight){reliefUntil=Time.time+r.reliefSeconds;Fights++;}
            fightSince=-1;
        }
        bool relief=!fight && Time.time<reliefUntil;
        Target=Score(Inputs)*(relief?r.reliefShare:1);
        Threat=Mathf.MoveTowards(Threat,Target,(Target>Threat?r.rise:r.fall)*dt);
        Mood=fight?Mood.Intense:relief?Mood.Relief:Threat>=r.hunting?Mood.Hunting:Threat>=r.active?Mood.Active:Threat>=r.uneasy?Mood.Uneasy:Mood.Calm;
        activity=relief?r.resting:Mathf.Lerp(r.quiet,r.restless,Threat/100);
    }
}
