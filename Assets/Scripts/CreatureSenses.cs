using UnityEngine;
using UnityEngine.AI;
using System;
using System.Collections.Generic;

// Phase IX: what the world can know about what happens in it.
// Game noise is a gameplay quantity on a 0-100 scale. It has nothing to do with how loud a clip is mixed.
public enum NoiseKind { Sneak, Footstep, Whisper, Voice, Sprint, Drop, Shout, Combat, Magic, Mechanism, Landing }

public struct NoiseEvent
{
    public Vector3 position;
    public Transform source;
    public NoiseKind kind;
    public float intensity,duration,time;
    // The acoustic region the sound was made in.
    public SpaceTone region;
}

[Serializable]
public sealed class SenseTuning
{
    public static SenseTuning Live=new();
    // Indexed by NoiseKind.
    public float[] loudness={5,15,20,35,45,55,70,75,90,30,30};
    // How far one point of noise carries to an ordinary ear in open air.
    [Min(0)] public float metresPerPoint=.2f;
    // Sound that has to go round a corner travels the walked distance, a little dulled. Through solid stone it barely carries.
    [Min(1)] public float cornerLoss=1.15f, stoneLoss=3;
    // Each closed door in the way costs this many metres.
    [Min(0)] public float doorLoss=5;
    // Distance a body covers between footfalls that count as noise.
    [Min(.1f)] public float stride=1.5f;
    // Below this a creature only turns its head.
    [Range(0,1)] public float curious=.22f;
    [Min(0)] public float listenSeconds=.9f, lookSeconds=.8f, searchRadius=4.5f, calm=.07f;
    // Sight against a crouched, a still and a running body.
    [Range(.1f,2)] public float crouched=.72f, still=.88f, running=1.12f;
    // Share of sight range left at the edge of vision.
    [Range(0,1)] public float peripheral=.4f;
    public bool hearing=true, lightMatters=true;
}

public static class Stimulus
{
    public static event Action<NoiseEvent> Raised;
    static readonly List<NoiseEvent> recent=new();
    static readonly RaycastHit[] hits=new RaycastHit[24];
    static NavMeshPath route;
    public static IReadOnlyList<NoiseEvent> Recent=>recent;
    public static int Count {get;private set;}
    public static void Clear(){recent.Clear();Count=0;}
    // How noisy the expedition has been lately, 0-100: the loudest recent events, fading over half a minute.
    public static float Pressure
    {
        get
        {
            float total=0;
            for(int i=recent.Count-1;i>=0;i--)
            {
                float age=Time.time-recent[i].time;
                if(age>30){recent.RemoveAt(i);continue;}
                total+=recent[i].intensity*(1-age/30)*.12f;
            }
            return Mathf.Min(100,total);
        }
    }
    public static void Emit(Vector3 at,Transform source,NoiseKind kind,float intensity=-1,float duration=.3f)
    {
        var rules=SenseTuning.Live;
        // The host's world is the only one that listens.
        if(!rules.hearing || DungeonParty.Guest || !Application.isPlaying)return;
        if(intensity<0)intensity=rules.loudness[(int)kind];
        intensity*=ThiefArts.Hush(source,kind);
        intensity=Mathf.Clamp(intensity,0,100);
        if(intensity<=0)return;
        var e=new NoiseEvent{position=at,source=source,kind=kind,intensity=intensity,duration=duration,time=Time.time,
            region=KistaWorld.Live?KistaWorld.Live.Region(at):SpaceTone.Outside};
        recent.Add(e);
        if(recent.Count>96)recent.RemoveAt(0);
        Count++;
        Raised?.Invoke(e);
    }
    // 0 when it cannot be heard at this ear, up to 1 right beside it.
    public static float Reach(in NoiseEvent e,Vector3 ear,float sensitivity)=>Reach(e,ear,sensitivity,out _);
    public static float Reach(in NoiseEvent e,Vector3 ear,float sensitivity,out float travelled)
    {
        var rules=SenseTuning.Live;
        float carry=e.intensity*rules.metresPerPoint*Mathf.Max(0,sensitivity);
        var line=e.position-ear;
        travelled=line.magnitude;
        if(carry<=0 || travelled>carry)return 0;
        int n=line.sqrMagnitude>.0001f?Physics.RaycastNonAlloc(ear,line.normalized,hits,travelled,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore):0;
        bool stone=false;float extra=0;
        for(int i=0;i<n;i++)
        {
            var c=hits[i].collider;
            if(c.GetComponentInParent<Health>() || c.GetComponentInParent<LootItem>() || e.source && c.transform.IsChildOf(e.source))continue;
            var leaf=c.GetComponentInParent<SoundBarrier>();
            if(leaf){if(!leaf.open)extra+=leaf.loss>0?leaf.loss:rules.doorLoss;}
            else stone=true;
        }
        if(stone)
        {
            // Round the corner, up the stair, along the corridor: as far as feet would have to go.
            route??=new NavMeshPath();
            float walked=-1;
            if(NavMesh.SamplePosition(ear,out var a,2,NavMesh.AllAreas) && NavMesh.SamplePosition(e.position,out var b,2,NavMesh.AllAreas) &&
               NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,route) && route.status==NavMeshPathStatus.PathComplete)
            {
                walked=0;
                var corners=route.corners;
                for(int i=1;i<corners.Length;i++)walked+=Vector3.Distance(corners[i-1],corners[i]);
            }
            travelled=walked>=0?Mathf.Max(walked,travelled)*rules.cornerLoss:travelled*rules.stoneLoss;
        }
        travelled+=extra;
        return Mathf.Clamp01(1-travelled/carry);
    }
}

// How lit a place is, 0 dark to 1 bright, from the lights that are actually switched on.
public static class LightProbe
{
    static Light[] lamps=new Light[0];
    static float listed=-99;
    // A lamp that has just been lit or put out counts at once.
    public static void Refresh()=>listed=-99;
    static readonly RaycastHit[] hits=new RaycastHit[8];
    static bool Shadowed(Vector3 from,Vector3 dir,float distance)
    {
        int n=Physics.RaycastNonAlloc(from,dir,hits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var c=hits[i].collider;
            if(!c.GetComponentInParent<Health>() && !c.GetComponentInParent<LootItem>())return true;
        }
        return false;
    }
    public static float At(Vector3 point)
    {
        if(Time.time-listed>.5f || listed>Time.time)
        {
            listed=Time.time;
            lamps=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
        }
        var sky=WorldMood.Live?WorldMood.SenseSky:RenderSettings.ambientLight;
        float level=Mathf.Clamp01((sky.r+sky.g+sky.b)/3*RenderSettings.ambientIntensity)*.6f;
        foreach(var lamp in lamps)
        {
            if(!lamp || !lamp.isActiveAndEnabled || lamp.intensity<=0)continue;
            float tint=Mathf.Max(lamp.color.r,lamp.color.g,lamp.color.b);
            if(lamp.type==LightType.Directional)
            {
                if(!Shadowed(point+Vector3.up*.2f,-lamp.transform.forward,40))level+=lamp.intensity*tint;
                continue;
            }
            var to=point-lamp.transform.position;
            float d=to.magnitude;
            if(d>=lamp.range)continue;
            if(lamp.type==LightType.Spot && Vector3.Angle(lamp.transform.forward,to)>lamp.spotAngle*.5f)continue;
            float fall=1-d/lamp.range;
            float gain=lamp.intensity*tint*fall*fall;
            if(gain<.03f || Shadowed(lamp.transform.position,to/Mathf.Max(d,.001f),Mathf.Max(0,d-.3f)))continue;
            level+=gain;
            if(level>=1)break;
        }
        return Mathf.Clamp01(level);
    }
}

// Something thin that sound has to get through: a door leaf, a gate, a hanging. Open, it costs nothing.
public sealed class SoundBarrier : MonoBehaviour
{
    public bool open;
    // Metres of carry it costs when shut. Zero uses the general door value.
    [Min(0)] public float loss;
}
