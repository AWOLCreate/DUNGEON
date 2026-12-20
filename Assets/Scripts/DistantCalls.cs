using System.Linq;
using UnityEngine;

// Extraction tension: creatures too far away to hear are, now and then, heard anyway. A faint echo of a
// real living creature's own voice arrives from its direction. Nothing is invented: with nothing alive out of
// earshot, the dungeon is silent. Calls come more often as the day runs toward nightfall and as the danger rises.
public sealed class DistantCalls:MonoBehaviour
{
    // Seconds between calls at midday on a quiet first day, and the least it shrinks to.
    public static float Every=55,Least=16;
    // A creature nearer than this is heard for itself.
    public const float Earshot=24;
    public static int Calls {get;private set;}
    public static string LastCall {get;private set;}="";
    public static Vector3 LastFrom {get;private set;}
    static DistantCalls live;
    float next=-1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("Distant Calls");
        DontDestroyOnLoad(o);
        live=o.AddComponent<DistantCalls>();
    }
    // How long until the next call: shorter toward nightfall, shorter again on each harsher night.
    public static float Interval(float hour,int danger)
    {
        float dusk=Mathf.InverseLerp(16,DayClock.Nightfall,hour);
        return Mathf.Max(Least,Every*Mathf.Lerp(1,.45f,dusk)/(1+.18f*Mathf.Max(0,danger)));
    }
    public static void Soon(float seconds=0){if(live)live.next=Time.time+seconds;}
    void Update()
    {
        if(!DayClock.Running || !DayClock.Underground || DungeonParty.Guest){next=-1;return;}
        var run=RunManager.Instance;
        float wait=Interval(DayClock.Hour,run?run.ExpeditionDangerLevel:0);
        if(next<0)next=Time.time+wait*Random.Range(.5f,1f);
        if(Time.time<next)return;
        next=Time.time+wait*Random.Range(.75f,1.3f);
        Call();
    }
    public static bool Call()
    {
        var ear=Camera.main?Camera.main.transform.position:Vector3.zero;
        Vector3 at=default;Tribe tribe=default;bool roused=false,found=false,fight=false;int seen=0;
        void Consider(Vector3 p,Tribe t,bool awake)
        {
            float d=(p-ear).magnitude;
            if(d<=Earshot+2 || d>140)return;
            // Any of them may be the one that calls.
            if(Random.Range(0,++seen)==0){at=p;tribe=t;roused=awake;found=true;}
        }
        // Creatures in parts of the dungeon that are switched off while nobody is near still count: they are who is out there.
        foreach(var m in FindObjectsByType<MonsterBrain>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!m || !m.data || m.Life && m.Life.IsDead)continue;
            bool calm=m.State==HuntState.Idle || m.State==HuntState.Patrol || m.State==HuntState.Return;
            // In a fight the near sounds are the ones that matter.
            if((m.transform.position-ear).magnitude<12 && !calm)fight=true;
            Consider(m.transform.position,m.data.tribe,!calm);
        }
        // So do dens whose creatures have not stirred yet, or are still out.
        foreach(var den in FindObjectsByType<HuntSpawner>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(den && den.monster && den.enabled && !den.Complete)Consider(den.transform.position,den.monster.tribe,false);
        if(fight || !found)return false;
        var toward=(at-ear).normalized;
        // Placed at the edge of hearing in the creature's direction, so walls between muffle it like any other sound.
        var from=ear+toward*(Earshot-3);
        // The creature's own clean voice, only quieter: the mixer's occlusion and room reflections do the rest. No pitch or reverb tricks.
        // A kind that has another's voice (the Skeleton the Scavenger's, the Bat the Burrower's) calls with that one.
        var kind=Resources.Load<MonsterDefinition>("Hunt/"+tribe);
        string cue=(kind?kind.Voice:tribe.ToString())+(roused?"Alert":"Idle");
        if(!AudioCuePlayer.Has(cue))return false;
        AudioCuePlayer.Play(cue,from,Bus.Voices,roused?.2f:.15f,false,150);
        Calls++;LastCall=tribe+(roused?" roused":" idle");LastFrom=from;
        return true;
    }
}
