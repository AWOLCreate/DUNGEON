using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// From 7 PM creatures begin to come up out of the dungeon. A few, never a crowd: one at seven, another every
// three quarters of an hour, at most two before nightfall and four after. They arrive on walkable ground outside,
// well away from the party and the caravan, never underground, and are gone again at dawn.
public sealed class NightProwlers:MonoBehaviour
{
    public const float From=19;
    public static bool Enabled=true;
    // Game hours between arrivals, and how near to a player or the caravan one may appear.
    public static float Every=.75f,Nearest=18,Farthest=32,CaravanClear=12;
    public static int Arrived {get;private set;}
    public static int Out {get{Prune();return prowlers.Count;}}
    public static IReadOnlyList<MonsterBrain> Prowlers=>prowlers;
    static readonly List<MonsterBrain> prowlers=new();
    static NightProwlers live;
    float nextHour=From;
    int day=-1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("Night Prowlers");
        DontDestroyOnLoad(o);
        live=o.AddComponent<NightProwlers>();
    }
    public static int Cap(float hour)=>hour<From?0:hour<DayClock.Nightfall?2:4;
    static void Prune()=>prowlers.RemoveAll(m=>!m || m.Life && m.Life.IsDead);
    public static void Clear()
    {
        foreach(var m in prowlers)if(m)Destroy(m.gameObject);
        prowlers.Clear();
        if(live)live.nextHour=From;
    }
    void Update()
    {
        var run=RunManager.Instance;
        if(!DayClock.Running || !run || DungeonParty.Guest){if(prowlers.Count>0)Clear();return;}
        // Dawn: the night's prowlers are gone.
        if(run.currentDay!=day || DayClock.Hour<From){if(run.currentDay!=day || prowlers.Count>0)Clear();day=run.currentDay;return;}
        if(!Enabled || DayClock.Hour<nextHour || run.EnemiesTemporarilyDisabled)return;
        if(Out>=Cap(DayClock.Hour)){nextHour=DayClock.Hour+.1f;return;}
        nextHour=Arrive()?DayClock.Hour+Every:DayClock.Hour+.05f;
    }
    // One creature comes up. False when no fair place was found this time.
    public static bool Arrive()
    {
        var who=DungeonParty.Local<PlayerAttack>();
        var world=KistaWorld.Live;
        var zone=FindAnyObjectByType<CaravanZone>();
        if(!who || !world)return false;
        bool playerOut=!world.Indoors(who.transform.position);
        // Around the party when it is outside, around the caravan when it is below.
        Vector3 centre=playerOut || !zone?who.transform.position:zone.transform.position;
        var kind=Resources.Load<MonsterDefinition>("Hunt/"+(DayClock.Hour>=DayClock.Nightfall && Random.value<.4f?Tribe.Hound:Tribe.Scavenger));
        if(!kind || !kind.prefab)return false;
        for(int i=0;i<24;i++)
        {
            var at=centre+Quaternion.Euler(0,Random.Range(0f,360f),0)*Vector3.forward*Random.Range(Nearest,Farthest);
            if(!NavMesh.SamplePosition(at,out var ground,4,NavMesh.AllAreas))continue;
            var p=ground.position;
            if(world.Indoors(p))continue;
            if((p-who.transform.position).magnitude<Nearest)continue;
            if(zone && (p-zone.transform.position).magnitude<CaravanClear)continue;
            if(!HuntSpawner.Space(p,kind.radius,kind.height,out var spot))continue;
            var facing=Vector3.ProjectOnPlane(centre-spot,Vector3.up);
            var actor=Instantiate(kind.prefab,spot,facing.sqrMagnitude>.01f?Quaternion.LookRotation(facing):Quaternion.identity).GetComponent<MonsterBrain>();
            if(!actor)return false;
            actor.name=kind.name+" (prowler)";
            prowlers.Add(actor);Arrived++;
            Debug.Log($"Night prowler: {kind.name} at {DayClock.Reading(DayClock.Hour)}, {(spot-who.transform.position).magnitude:F0} m from the player");
            return true;
        }
        return false;
    }
}
