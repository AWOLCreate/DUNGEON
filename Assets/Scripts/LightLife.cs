using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Living light. Every point and spot light near the player is given a behaviour from its colour:
//   flame (orange and yellow)      an uneven flicker, with now and then a gutter
//   lava and embers (deep red)     a slow heave
//   crystal (cyan, blue)           a slow shimmer
//   magic (violet, magenta, green) a quicker pulse
//   white, pale or grey light      left steady (windows, lamps, the moon)
// The behaviour multiplies whatever intensity the light's owner sets, so scripts that drive a light themselves keep
// working: when the intensity is not what this last wrote, that is taken as the owner's new value.
// Lights made by LightSource and ConjuredLight have their own behaviour and are left alone, as is any light in Skip.
public sealed class LightLife : MonoBehaviour
{
    public enum Kind{Steady,Flame,Lava,Crystal,Magic}
    sealed class Entry{public Light light;public Kind kind;public float seed,owner,wrote,shade=-1;public Vector3 judged;public bool far;}
    public static readonly HashSet<Light> Skip=new();
    public static LightLife Live {get;private set;}
    public static float Reach=45;
    readonly Dictionary<Light,Entry> known=new();
    readonly List<Entry> list=new();


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(Live)return;
        var o=new GameObject("Light Life");DontDestroyOnLoad(o);Live=o.AddComponent<LightLife>();
        // Lights from the last scene are gone; their entries in Skip would otherwise pile up over a long session.
        SceneManager.sceneLoaded+=(_,_)=>{Skip.RemoveWhere(l=>!l);if(Live)Live.rosterStamp=-1;};
    }
    public static Kind Classify(Color c)
    {
        Color.RGBToHSV(c,out float h,out float s,out float v);
        if(s<.3f || v<.05f)return Kind.Steady;
        if(h<.035f || h>.95f)return s>.75f?Kind.Lava:Kind.Flame;
        if(h<.17f)return Kind.Flame;
        if(h<.25f)return Kind.Magic;          // sickly yellow-green
        if(h<.45f)return Kind.Magic;          // green
        if(h<.70f)return Kind.Crystal;        // cyan and blue
        return Kind.Magic;                    // violet and magenta
    }
    // Underground, most flames are cold and many of the rest are dying (WorldMood.FireShare, Outage).
    static bool Underground=>WorldMood.Live && !WorldMood.OpenSky(WorldMood.Live.Place);
    public static float Deep(Kind kind,float t,float seed)=>Deep(kind,t,seed,Underground?1:0);
    // Section 24: judged by how deep the light itself stands (KistaDepth shade, 0 open air to 1 the deep), not by where the
    // player is: crossing a doorway once switched every flame and fill in view at the same moment.
    public static float Deep(Kind kind,float t,float seed,float shade)
    {
        if(shade<=0 || kind==Kind.Lava)return 1;
        // Room fills and glows are cut down too, more the deeper they stand: the deep stays dark between the few real fires.
        if(kind!=Kind.Flame)return Mathf.Lerp(1,kind==Kind.Steady?Mathf.Lerp(.15f,.5f,GameSettings.Brightness):Mathf.Lerp(.35f,.8f,GameSettings.Brightness),shade);
        // A flame either burns or is cold; it is a fixed light, so its place decides once and it never flips.
        if(shade<.5f)return 1;
        if(Mathf.Repeat(Mathf.Abs(seed)*53.3f,1)>WorldMood.FireShare+.15f)return 0;
        return WorldMood.Dying(seed)?WorldMood.Outage(t,seed):1;
    }
    // How deep a light stands: read again only when it has moved.
    static float ShadeOf(Entry e,Vector3 at)
    {
        var w=KistaWorld.Live;
        if(!w)return 0;
        if(e.shade<0 || (at-e.judged).sqrMagnitude>2.25f)
        {
            e.judged=at;
            e.shade=w.LightAt(at,out var s)?s.shade:0;
        }
        return e.shade;
    }
    KistaWorld judgedIn;int judgedRooms;
    public static float Factor(Kind kind,float t,float seed)
    {
        switch(kind)
        {
            case Kind.Flame:
            {
                float a=Mathf.PerlinNoise(t*6.5f,seed)-.5f,b=Mathf.PerlinNoise(t*17,seed+3.1f)-.5f;
                float gutter=Mathf.PerlinNoise(t*.7f,seed+9.7f);
                return 1+a*.32f+b*.12f-(gutter>.78f?(gutter-.78f)*1.6f:0);
            }
            case Kind.Lava:return 1+.16f*Mathf.Sin(t*.85f+seed*6)+.08f*(Mathf.PerlinNoise(t*1.3f,seed)-.5f);
            case Kind.Crystal:return 1+.10f*Mathf.Sin(t*1.5f+seed*6)+.04f*Mathf.Sin(t*3.7f+seed*11);
            case Kind.Magic:return 1+.14f*Mathf.Sin(t*3.1f+seed*6)*(.6f+.8f*Mathf.PerlinNoise(t*.9f,seed));
            default:return 1;
        }
    }
    public static Kind KindOf(Light l)=>Live && Live.known.TryGetValue(l,out var e)?e.kind:Kind.Steady;
    static readonly Unity.Profiling.ProfilerMarker Marker=new("Light.LightLife");
    readonly List<Light> dead=new();
    int rosterStamp=-1;
    // New lights are classified whenever the shared roster (LightRoster) has read the scene again, once a second.
    void Scan(List<Light> roster)
    {
        bool gone=false;foreach(var e in list)if(!e.light){gone=true;break;}
        if(gone)
        {
            list.RemoveAll(e=>!e.light);
            dead.Clear();foreach(var k in known.Keys)if(!k)dead.Add(k);foreach(var k in dead)known.Remove(k);
        }
        else if(known.Count>list.Count+512){dead.Clear();foreach(var k in known.Keys)if(!k)dead.Add(k);foreach(var k in dead)known.Remove(k);}
        foreach(var l in roster)
        {
            if(!l || known.ContainsKey(l))continue;
            var kind=l.type==LightType.Directional || Skip.Contains(l) || l.GetComponentInParent<LightSource>() || l.GetComponentInParent<ConjuredLight>()?Kind.Steady:Classify(l.color);
            var e=new Entry{light=l,kind=kind,seed=(l.GetInstanceID()&1023)*.137f,owner=l.intensity,wrote=float.NaN};
            known[l]=e;
            if(kind!=Kind.Steady)list.Add(e);
        }
    }
    void LateUpdate()
    {
        using var marker=Marker.Auto();
        var roster=LightRoster.All;
        if(LightRoster.Stamp!=rosterStamp){rosterStamp=LightRoster.Stamp;Scan(roster);}
        var cam=Camera.main;if(!cam)return;
        var eye=cam.transform.position;float reach=Reach*Reach,t=Time.time;
        // A new dungeon, or one grown overnight: judge every light's place again (old rooms keep their depth, KistaDepth).
        var world=KistaWorld.Live;int roomsNow=world && world.plan!=null?world.plan.rooms.Count:0;
        if(world!=judgedIn || roomsNow!=judgedRooms){judgedIn=world;judgedRooms=roomsNow;foreach(var e in list){e.shade=-1;e.far=false;}}
        int turn=Time.frameCount&7;
        for(int i=0;i<list.Count;i++)
        {
            var e=list[i];var l=e.light;
            if(!l)continue;
            float has=l.intensity;
            // A light beyond reach does not flicker: it is looked at every eighth frame, in turn, unless its owner has just set
            // it (then at once, as before, so an owner that writes every frame never shows through).
            if(e.far && (i&7)!=turn && has==e.wrote)continue;
            if(!l.isActiveAndEnabled)continue;
            if(float.IsNaN(e.wrote) || Mathf.Abs(has-e.wrote)>.002f*Mathf.Max(1,e.wrote))e.owner=has;
            var at=l.transform.position;
            float shade=ShadeOf(e,at);
            e.far=(at-eye).sqrMagnitude>reach;
            if(e.far)
            {
                float far=e.owner*Deep(e.kind,t,e.seed,shade);
                if(!Mathf.Approximately(has,far)){l.intensity=far;e.wrote=l.intensity;}else e.wrote=has;
                continue;
            }
            l.intensity=e.owner*Mathf.Max(0,Factor(e.kind,t,e.seed))*Deep(e.kind,t,e.seed,shade);
            e.wrote=l.intensity;
        }
    }
}
