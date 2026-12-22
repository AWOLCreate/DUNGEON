using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Dynamic lighting and atmosphere. Every place has a mood: the sun or moon, the ambient light from sky, horizon and
// ground, fog, the sky itself and a colour grade (bloom, exposure, saturation, contrast, tint, vignette).
//   Outside (camp, the guild, the road and caravan at a dungeon) the mood follows the hour: a pale blue night, a rose
//   dawn, clear day, a golden afternoon, a red dusk and a violet twilight, with the sun crossing the sky.
//   Underground each region has its own: Kista's mossy gate and outer halls, the dusty buried halls, the crimson deep,
//   the abyss and the throne; Hollowdeep's amber works, bright crystal hollows, the furnace-red foundry and the pale
//   dig below. A region nobody has tuned takes its colour from its region light.
// Moving between places blends over a couple of seconds. Underground ambient light stays close to what it was, because
// creatures see by it (CreatureSenses).
public sealed class WorldMood : MonoBehaviour
{
    public struct Mood
    {
        public Color sky,equator,ground,sun,fog,filter,vignetteTint,skyTint;
        public float sunPower,fogDensity,bloom,exposure,saturation,contrast,vignette,skyExposure,atmosphere,fill;
        public static Mood Lerp(in Mood a,in Mood b,float t)
        {
            Color C(Color x,Color y)=>Color.LerpUnclamped(x,y,t);float F(float x,float y)=>Mathf.LerpUnclamped(x,y,t);
            return new Mood{sky=C(a.sky,b.sky),equator=C(a.equator,b.equator),ground=C(a.ground,b.ground),sun=C(a.sun,b.sun),fog=C(a.fog,b.fog),
                filter=C(a.filter,b.filter),vignetteTint=C(a.vignetteTint,b.vignetteTint),skyTint=C(a.skyTint,b.skyTint),
                sunPower=F(a.sunPower,b.sunPower),fogDensity=F(a.fogDensity,b.fogDensity),bloom=F(a.bloom,b.bloom),exposure=F(a.exposure,b.exposure),
                saturation=F(a.saturation,b.saturation),contrast=F(a.contrast,b.contrast),vignette=F(a.vignette,b.vignette),
                skyExposure=F(a.skyExposure,b.skyExposure),atmosphere=F(a.atmosphere,b.atmosphere),fill=F(a.fill,b.fill)};
        }
    }
    static Color H(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    static Mood M(string sky,string equator,string ground,string sun,float sunPower,string fog,float fogDensity,string filter,
        float saturation,float contrast,float bloom,float vignette,float exposure=0,string vignetteTint="000000",string skyTint="7f8a99",float skyExposure=1.2f,float atmosphere=1,float fill=.28f)
        =>new Mood{sky=H(sky),equator=H(equator),ground=H(ground),sun=H(sun),sunPower=sunPower,fog=H(fog),fogDensity=fogDensity,filter=H(filter),
            saturation=saturation,contrast=contrast,bloom=bloom,vignette=vignette,exposure=exposure,vignetteTint=H(vignetteTint),skyTint=H(skyTint),
            skyExposure=skyExposure,atmosphere=atmosphere,fill=fill};

    // The outdoor day, by hour. Night keys light the scene with the moon.
    public static readonly (float hour,Mood mood)[] Day=
    {
        (0,    M("141a2c","0d1120","07070a","8ea6ff",.32f,"0d1220",.010f,"c7d2ff",-18,12,.7f,.36f,-.15f,"03040c","1d2645",.22f,.8f,.10f)),
        (4.8f, M("161c2e","10131f","07070a","8ea6ff",.30f,"111626",.010f,"c7d2ff",-15,12,.7f,.34f,-.10f,"03040c","232c4d",.28f,.8f,.10f)),
        (6.2f, M("6a5f7c","7d5a52","191312","ff9a6b",.75f,"9c7a78",.009f,"ffe2d6",4,8,1.0f,.26f,0,"1a0c08","8f86a8",1.1f,1.25f,.18f)),
        (8.5f, M("6a7fa0","5c5c5e","1c1814","ffe9c9",1.15f,"a9b6c8",.004f,"fff7ee",9,6,.6f,.2f,0,"000000","7f8a99",1.25f,1,.26f)),
        (13,   M("6f86aa","606366","1d1915","fff4e6",1.35f,"b4c1d2",.003f,"ffffff",12,8,.5f,.18f,0,"000000","7f8a99",1.3f,1,.28f)),
        (17,   M("6d7896","6b5d52","1d1712","ffd39a",1.2f,"b8aa98",.0045f,"fff0dc",14,10,.8f,.22f,0,"120800","808a9c",1.3f,1.05f,.24f)),
        (19.4f,M("5a4a6c","7a4a38","1a110d","ff7a3d",.85f,"a06450",.008f,"ffd9c4",16,14,1.2f,.3f,0,"1f0800","8a7aa0",1.1f,1.4f,.18f)),
        (21,   M("252840","2a2236","0b0a0d","a090ff",.38f,"221f36",.010f,"d8d2ff",-6,12,.9f,.34f,-.08f,"07040f","3a3060",.45f,1.1f,.12f)),
        (22.5f,M("141a2c","0d1120","07070a","8ea6ff",.32f,"0d1220",.010f,"c7d2ff",-18,12,.7f,.36f,-.15f,"03040c","1d2645",.22f,.8f,.10f)),
        (24,   M("141a2c","0d1120","07070a","8ea6ff",.32f,"0d1220",.010f,"c7d2ff",-18,12,.7f,.36f,-.15f,"03040c","1d2645",.22f,.8f,.10f)),
    };
    // Underground moods by region id. Ambient sky stays near the old .12-.24 so the dark still hides and reveals as before.
    public static readonly Dictionary<string,Mood> Regions=new()
    {
        // Kista
        ["gate"]    =M("2b3434","252822","141210","ffe0b8",.55f,"1d2422",.020f,"fff4e4",6,12,.8f,.28f,0,"050403"),
        ["outer"]   =M("24332c","1f2a22","100f0c","e8f0c8",.5f,"16211b",.022f,"eef8e2",8,14,.8f,.3f,0,"020604"),
        ["buried"]  =M("2e2a24","2a2218","120e0a","ffd6a0",.5f,"231a10",.026f,"ffeedb",2,16,1.0f,.33f,0,"0a0602"),
        ["crimson"] =M("3a2020","2c1414","120707","ff8a70",.5f,"2a0b08",.028f,"ffd8d2",10,20,1.2f,.4f,.2f,"1a0202"),
        ["abyss"]   =M("1c2238","121628","06070c","a8b8ff",.45f,"070a16",.032f,"d8e2ff",-12,22,1.1f,.45f,0,"02030c"),
        // The throne hall is sixty metres long and its end is to be seen from its door: clear air (its haze is the moonbeam).
        ["throne"]  =M("1e2a42","151c2e","07080e","c8d8ff",.5f,"0a1222",.0085f,"dce6ff",-4,20,1.6f,.38f,0,"02040e"),
        // Hollowdeep
        // Hollowdeep, from the region table in Art/PhaseX/Lighting/HollowdeepMood.md (the lighting review, spec 167).
        ["works"]   =M("29211a","1a140f","0a0805","ffb04a",.5f,"382b1f",.020f,"ffecd6",6,14,1.0f,.3f,0,"0a0602"),
        ["hollows"] =M("14293d","0d1a29","050a0f","52c8ff",.5f,"1a2e42",.015f,"e6fbff",10,14,1.6f,.3f,.05f,"001018"),
        ["foundry"] =M("33140a","1f0d05","0d0503","ff7a1c",.55f,"331a0f",.030f,"ffe0c8",18,20,1.4f,.36f,0,"1a0500"),
        ["below"]   =M("161a22","0a0b10","030305","e8f4ff",.4f,"0a0d12",.045f,"eef3ff",-24,22,.9f,.44f,.18f,"04060a"),
        // The Drowned Cathedral: grey-green daylight on the steps, sea-blue under the glass, near-black teal in the deep.
        ["narthex"] =M("26332f","1a2422","0a0f0e","c8e6da",.5f,"1b2a27",.022f,"ecfaf4",-4,12,.9f,.3f,0,"020807"),
        ["nave"]    =M("173038","0f2027","060c10","7fd0e0",.5f,"0f2a33",.026f,"def6fb",6,16,1.3f,.33f,.05f,"010a0f"),
        ["crypt"]   =M("0f1f2a","0a141c","04070a","8fe4ff",.42f,"06141c",.036f,"d6f0fb",-8,22,1.2f,.42f,.1f,"01060a"),
        // The High Altar: the same sea, but clear enough to see across, under a pale gold light from the glass behind the altar.
        ["altar"]   =M("17323a","12252b","060b0e","ffe9c4",.62f,"0d2a30",.016f,"eefbf5",8,18,1.5f,.36f,.08f,"010a0c"),
        ["eternal"] =M("381a0d","24100a","0d0503","ffdb9e",.6f,"40200f",.020f,"fff0dc",20,18,1.7f,.34f,.05f,"1a0500"),
    };
    public static readonly Mood Guild=M("5d5a62","5a4a3c","1c140e","ffd9a8",1.05f,"4a3a2c",.006f,"fff0dc",10,10,1.0f,.26f,0,"0c0602","8a8a90",1.2f,1.1f,.2f);
    static readonly Mood Underground=M("2a2e34","24262a","100e0c","ffe6c8",.5f,"1c1d1e",.024f,"fff4ea",4,14,.9f,.32f);

    public static WorldMood Live {get;private set;}
    // Outside a dungeon there is no running clock: camp and the guild keep the hour the party came home at.
    public static float CampHour=10;
    // Tests and photographs: a fixed hour (negative: off) and a fixed place ("" off; "day" for outdoors, or a region id).
    public static float ForceHour=-1;
    public static string ForcePlace="";
    public static float BlendSeconds=2.2f;
    public string Place {get;private set;}="";
    public float Hour {get;private set;}
    public Mood Current=>now;

    Mood now;bool started;
    // Tests: the light as last applied, and a way to show an earlier one for a single render (the same view under the
    // light of the previous metre, so a change of light is told apart from a change of what is in view).
    public readonly struct State{public readonly Mood mood;public readonly float sky,shade;public State(Mood m,float k,float s){mood=m;sky=k;shade=s;}}
    public State Applied=>new(now,Sky,Shade);
    public void Show(State s)=>Apply(s.mood,s.sky,s.shade);
    Light key,fill;
    Material sky;
    Volume volume;Bloom bloom;Tonemapping tone;ColorAdjustments grade;Vignette vignette;
    Camera lastCamera;
    static bool wasDungeon;static float dungeonHour=-1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Arrived;SceneManager.sceneLoaded+=Arrived;}
    static void Arrived(Scene scene,LoadSceneMode mode)
    {
        bool dungeon=scene.name=="DungeonScene";
        // Home from an expedition: camp and the guild show the hour the party left at.
        if(!dungeon && wasDungeon && dungeonHour>=0)CampHour=Mathf.Clamp(dungeonHour,DayClock.Dawn,DayClock.Midnight);
        wasDungeon=dungeon;
    }
    public void Use(Light key,Light fill){this.key=key;this.fill=fill;}
    void OnEnable(){Live=this;}
    // RR-010: Scene.name makes a new string each time it is read; this object never changes scene.
    string sceneName;string SceneName=>sceneName??=gameObject.scene.name;
    void OnDisable(){if(Live==this)Live=null;}
    void OnDestroy()
    {
        if(sky)Destroy(sky);
        if(volume && volume.profile)Destroy(volume.profile);
    }
    void Start()
    {
        if(RenderSettings.skybox){sky=new Material(RenderSettings.skybox);RenderSettings.skybox=sky;}
        var go=new GameObject("Mood Volume");go.transform.SetParent(transform,false);
        volume=go.AddComponent<Volume>();volume.isGlobal=true;volume.priority=5;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();
        bloom=profile.Add<Bloom>(true);tone=profile.Add<Tonemapping>(true);grade=profile.Add<ColorAdjustments>(true);vignette=profile.Add<Vignette>(true);
        tone.mode.Override(TonemappingMode.Neutral);
        bloom.threshold.Override(1.05f);bloom.scatter.Override(.68f);
        vignette.smoothness.Override(.42f);
        volume.profile=profile;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.ambientMode=AmbientMode.Trilight;
    }
    // The mood for where the local player is now, at this hour.
    // Section 24: underground the place is read continuously from the dungeon's graph depth (KistaDepth.cs): a room has
    // its region's mood, and along a passage the mood, the open-sky share and the underground shade blend from one room to
    // the next (through any region the route skips), so no doorway switches the light in one step.
    public float Sky {get;private set;}
    public float Shade {get;private set;}
    float skyTarget,shadeTarget;
    public Mood Target(out string place)
    {
        bool dungeon=SceneName=="DungeonScene";
        Hour=ForceHour>=0?ForceHour:dungeon && DayClock.Running?DayClock.Hour:CampHour;
        if(dungeon && DayClock.Running)dungeonHour=DayClock.Hour;
        place=ForcePlace;
        if(place!="")
        {
            skyTarget=OpenSky(place)?1:0;shadeTarget=1-skyTarget;
            return Region(place,skyTarget);
        }
        skyTarget=1;shadeTarget=0;
        if(SceneName=="GuildScene"){place="guild";return Region(place,1);}
        place="day";
        if(!dungeon)return OutdoorAt(Hour);
        var who=DungeonParty.Local<PlayerAttack>();
        var w=KistaWorld.Live;
        Vector3 at=who?who.transform.position:Camera.main?Camera.main.transform.position:Vector3.zero;
        if(!w || !w.LightAt(at,out var s) || s.from=="day")return OutdoorAt(Hour);
        place=s.Place;skyTarget=s.sky;shadeTarget=s.shade;
        // Kista's gate and outer halls stand open to the sky: they keep part of the hour's light, less the deeper they lie.
        var m=Along(w,s.from,s.to,s.blend);
        return s.sky>0?Mood.Lerp(m,OutdoorAt(Hour),.45f*s.sky):m;
    }
    static Vector3 Viewer{get{var who=DungeonParty.Local<PlayerAttack>();return who?who.transform.position:Camera.main?Camera.main.transform.position:Vector3.zero;}}
    Mood Region(string place,float sky)
    {
        if(place=="day")return OutdoorAt(Hour);
        if(place=="guild")return Mood.Lerp(Guild,OutdoorAt(Hour),GuildHall.Indoors(Viewer)?.3f:.7f);   // the guild yard: a warmer town light, still under the sky; in the shop its own lamps lead
        var m=RegionMood(place);
        return sky>0?Mood.Lerp(m,OutdoorAt(Hour),.45f*sky):m;
    }
    // The mood between two rooms: straight from one region to the other, or through each region the route skips (Kista
    // can step from the outer halls straight to the crimson deep; that passage passes through the buried halls' light).
    static Mood Along(KistaWorld w,string from,string to,float t)
    {
        if(from==to || t<=0)return RegionMood(from);
        if(t>=1)return RegionMood(to);
        int a=w.RegionOrder(from),b=w.RegionOrder(to);
        if(a<0 || b<0 || Mathf.Abs(a-b)<2)return Mood.Lerp(RegionMood(from),RegionMood(to),t);
        int steps=Mathf.Abs(a-b),dir=b>a?1:-1;
        float x=t*steps;int k=Mathf.Min(steps-1,Mathf.FloorToInt(x));
        string Id(int o)=>o==a?from:o==b?to:w.RegionAt(o);
        return Mood.Lerp(RegionMood(Id(a+dir*k)),RegionMood(Id(a+dir*(k+1))),x-k);
    }
    public static Mood RegionMood(string place)
    {
        if(Regions.TryGetValue(place,out var m))return m;
        // An untuned region: the generic underground, tinted toward its region light.
        var region=KistaWorld.Live?KistaWorld.Live.RegionLight(place):(Color?)null;
        if(region is Color c)
        {
            var t=Underground;
            t.fog=Color.Lerp(t.fog,c*.18f,.6f);t.fog.a=1;t.sky=Color.Lerp(t.sky,c*.25f,.35f);t.sky.a=1;t.filter=Color.Lerp(Color.white,c,.12f);
            return t;
        }
        return Underground;
    }
    public static bool OpenSky(string place)=>place is "day" or "guild" or "gate" or "outer";
    public static Mood OutdoorAt(float hour)
    {
        hour=Mathf.Repeat(hour,24);
        for(int i=0;i<Day.Length-1;i++)
            if(hour<=Day[i+1].hour)return Mood.Lerp(Day[i].mood,Day[i+1].mood,Mathf.SmoothStep(0,1,Mathf.InverseLerp(Day[i].hour,Day[i+1].hour,hour)));
        return Day[^1].mood;
    }
    // Where the sun stands: rising in the east at about six, high at one, setting in the west at about eight.
    // From nine at night to dawn the key light is the moon, high in the south.
    public static Quaternion SunAt(float hour,out bool moon)
    {
        hour=Mathf.Repeat(hour,24);
        moon=hour<5.6f || hour>20.6f;
        if(moon)
        {
            float n=Mathf.InverseLerp(20.6f,29.6f,hour<12?hour+24:hour);
            return Quaternion.Euler(Mathf.Lerp(28,48,Mathf.Sin(n*Mathf.PI)),Mathf.Lerp(120,240,n),0);
        }
        float d=Mathf.InverseLerp(5.6f,20.6f,hour);
        return Quaternion.Euler(Mathf.Lerp(3,62,Mathf.Sin(d*Mathf.PI)),Mathf.Lerp(-80,80,d),0);
    }
    static readonly Unity.Profiling.ProfilerMarker Marker=new("Light.WorldMood");
    void LateUpdate()
    {
        using var marker=Marker.Auto();
        if(KistaWorld.Live)KistaWorld.Live.TintLanterns();
        var target=Target(out var place);
        if(!started || place!=Place && BlendSeconds<=0){now=target;Sky=skyTarget;Shade=shadeTarget;started=true;}
        else
        {
            // The light follows over a couple of seconds as well as across the passage, so a sprint smooths too.
            float k=1-Mathf.Exp(-Time.unscaledDeltaTime*3/Mathf.Max(.05f,BlendSeconds));
            now=Mood.Lerp(now,target,k);Sky=Mathf.Lerp(Sky,skyTarget,k);Shade=Mathf.Lerp(Shade,shadeTarget,k);
        }
        Place=place;
        Apply(now,Sky,Shade);
    }
    // Underground darkness (the person asked for near pitch black, like Lethal Company): ambient and the
    // cast through the stone fall far down, fog thickens, fires are few, and a faint light around the player keeps
    // the floor at your feet readable. Brightness (settings) moves it within a narrow band, never back to bright.
    public static float Darkness=>Mathf.Lerp(.08f,.4f,GameSettings.Brightness);
    // The ambient creatures judge sight by, before darkening: sneaking and creature sight keep their balance.
    public static Color SenseSky {get;private set;}=new(.16f,.16f,.18f);
    // A share of ordinary fires burn; many of those are dying and go out now and then.
    public const float FireShare=.4f;
    public static bool Dying(float seed)=>Mathf.Repeat(Mathf.Abs(seed)*91.7f,1)<.45f;
    public static float Outage(float t,float seed)
    {
        float g=Mathf.PerlinNoise(t*.3f,Mathf.Abs(seed)*7.3f+2);
        return g>.66f?Mathf.Clamp01(1-(g-.66f)*14):1;
    }
    Light near;
    void Near(float shade)
    {
        var cam=Camera.main;
        if(!cam)return;
        if(!near || near.transform.parent!=cam.transform)
        {
            if(near)Destroy(near.gameObject);
            var go=new GameObject("NearSight");go.transform.SetParent(cam.transform,false);go.transform.localPosition=new Vector3(0,.2f,.1f);
            near=go.AddComponent<Light>();near.type=LightType.Spot;near.spotAngle=164;near.innerSpotAngle=90;near.shadows=LightShadows.None;near.color=new Color(.62f,.66f,.78f);
            LightLife.Skip.Add(near);ShadowBudget.Fill.Add(near);
        }
        // It shows the floor at your feet and the shins of who stands on it. As a lamp at the eyes it lit the front of whatever
        // was looked at, and nothing had a dark side.
        near.transform.rotation=Quaternion.LookRotation(Vector3.down,cam.transform.forward+cam.transform.up*.01f);
        // It fades in with the dark instead of switching on at a doorway.
        near.enabled=shade>.01f;near.range=5.5f+ThiefArts.NightEyes*1.5f;near.intensity=1.3f*(Mathf.Lerp(.18f,.45f,GameSettings.Brightness)+ThiefArts.NightEyes*.08f)*shade;
    }
    float roof=-1;
    // How far the light from all round leans to the sun's side, and how much of the old fill is left on the other.
    const float Lean=.7f,Bounce=.3f;
    static Color Floor(Color c,float dark)=>new(Mathf.Max(c.r*dark,.008f),Mathf.Max(c.g*dark,.008f),Mathf.Max(c.b*dark,.01f));
    // shade: 0 open air, 1 the full underground dark (ambient, fog colour, reflections and the cast through the stone fall,
    // the fog thickens). Everything between blends, so nothing steps when the shade moves. skyShare turns the key light
    // from the fixed underground cast toward the hour's sun.
    void Apply(in Mood m,float skyShare,float shade)
    {
        SenseSky=m.sky;
        float dark=Mathf.Lerp(1,Darkness,shade);
        Color A(Color c)=>Color.Lerp(c,Floor(c,dark),shade);
        // In the throne hall the light among its stones is measured, and falls on whoever stands there too.
        RenderSettings.ambientSkyColor=ThroneHall.Lend(A(m.sky),0);RenderSettings.ambientEquatorColor=ThroneHall.Lend(A(m.equator),1);RenderSettings.ambientGroundColor=ThroneHall.Lend(A(m.ground),2);
        RenderSettings.fog=m.fogDensity>0;RenderSettings.fogColor=Color.Lerp(m.fog,m.fog*dark*.8f,shade);RenderSettings.fogDensity=m.fogDensity*Mathf.Lerp(1,1.8f,shade);
        // Sky reflections would light the stone from nowhere underground.
        RenderSettings.reflectionIntensity=Mathf.Lerp(1,dark*.5f,shade);
        Near(shade);
        float own=ThroneHall.Lends?1-ThroneHall.Share:1;
        if(key)
        {
            key.color=m.sun;key.intensity=own*m.sunPower*Mathf.Lerp(1,dark*.5f,shade);   // the hall has its own moon, from the other side
            // Under the sky the sun moves with the hour; underground the key keeps its old fixed angle, a dim cast through the stone.
            var cast=Quaternion.Euler(48,-32,0);
            key.transform.rotation=skyShare<=0?cast:Quaternion.Slerp(cast,SunAt(Hour,out _),Mathf.SmoothStep(0,1,skyShare/.3f));
            RenderSettings.sun=key;
        }
        // The three colours above stay for whoever reads them; bodies and stones are lit by the same light with a direction in it.
        RenderSettings.ambientMode=AmbientMode.Custom;
        var around=LightAround.Three(RenderSettings.ambientSkyColor.linear,RenderSettings.ambientEquatorColor.linear,RenderSettings.ambientGroundColor.linear,key?-key.transform.forward:Vector3.up,Lean*Mathf.Lerp(1,.5f,shade));
        RenderSettings.ambientProbe=own<1?around*own+ThroneHall.Live.Around()*(1-own):around;
        // The guild has a roof: less comes in from all round, and its fires do the work.
        // In the small guild that is the shop alone; the yard lies under the sky, and the step through the door is a slow one.
        if(SceneName=="GuildScene")
        {
            float under=!GuildHall.Small || GuildHall.Indoors(Viewer)?1:0;
            roof=roof<0?under:Mathf.MoveTowards(roof,under,Time.deltaTime/1.2f);
            RenderSettings.ambientProbe=RenderSettings.ambientProbe*Mathf.Lerp(1,.42f,Mathf.SmoothStep(0,1,roof));
        }
        // The little that comes back off the ground on the far side from the sun.
        if(fill){if(key)fill.transform.rotation=Quaternion.Euler(12,key.transform.eulerAngles.y+180,0);fill.intensity=own*Bounce*m.fill*Mathf.Lerp(1,dark,shade);fill.color=Color.Lerp(new Color(.53f,.70f,1f),m.sky*2.2f,.35f);}
        if(sky)
        {
            if(sky.HasProperty("_SkyTint"))sky.SetColor("_SkyTint",m.skyTint);
            if(sky.HasProperty("_GroundColor"))sky.SetColor("_GroundColor",m.ground*1.6f);
            if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",m.skyExposure);
            if(sky.HasProperty("_AtmosphereThickness"))sky.SetFloat("_AtmosphereThickness",m.atmosphere);
        }
        bool on=GameSettings.Atmosphere;
        if(volume)
        {
            volume.weight=on?1:0;
            bloom.intensity.Override(m.bloom);
            grade.postExposure.Override(m.exposure+(GameSettings.Brightness-.5f)*Mathf.Lerp(.8f,1.2f,shade));grade.saturation.Override(m.saturation);grade.contrast.Override(m.contrast);grade.colorFilter.Override(m.filter);
            vignette.intensity.Override(m.vignette);vignette.color.Override(m.vignetteTint);
        }
        var cam=Camera.main;
        if(cam && cam!=lastCamera){lastCamera=cam;var data=cam.GetUniversalAdditionalCameraData();if(data)data.renderPostProcessing=true;}
        if(lastCamera){var data=lastCamera.GetUniversalAdditionalCameraData();if(data && data.renderPostProcessing!=on)data.renderPostProcessing=on;}
    }
    // Developer builds: F4 outside a dungeon moves camp an hour on (the day clock already does this in a dungeon).
    void Update()
    {
        if(Debug.isDebugBuild && GameKeys.Down(KeyCode.F4) && SceneName!="DungeonScene")CampHour=Mathf.Repeat(CampHour+1,24);
    }
}

public sealed partial class KistaWorld
{
    // The mood name for a point underground: the throne and its hall, or the region of the room it stands in.
    public string MoodAt(Vector3 point)
    {
        if(plan==null)return "";
        int nearest=-1;float best=float.MaxValue;
        for(int i=0;i<rooms.Count && i<plan.rooms.Count;i++)
        {
            if(!rooms[i])continue;
            var r=plan.rooms[i];var pt=rooms[i].InverseTransformPoint(point);
            float dx=Mathf.Max(0,Mathf.Abs(pt.x)-r.width/2),dz=Mathf.Max(0,Mathf.Abs(pt.z)-r.length/2),dy=pt.y<-2.5f?-2.5f-pt.y:pt.y>r.height+2?pt.y-r.height-2:0;
            float d=dx*dx+dz*dz+dy*dy*4;
            if(d<best){best=d;nearest=i;}
        }
        // Kista names no region on its rooms: the region is the one for the room's depth band (KistaDepth.RoomMood).
        return nearest<0?"":RoomMood(nearest);
    }
    // Lanterns take on their region's light: Hollowdeep's ember lanterns turn amber in the works, cyan in the hollows,
    // deep orange in the foundry and pale in the dig below. The royal azure flames are never changed; play reads them.
    int tinted;
    readonly System.Collections.Generic.Dictionary<Color,Material> flameTints=new();
    public void TintLanterns()
    {
        if(tinted>fires.Count)tinted=0;
        if(tinted==fires.Count || !biome || string.IsNullOrEmpty(biome.architecture))return;
        for(int i=tinted;i<fires.Count;i++)
        {
            var f=fires[i];
            if(!f.lamp || f.hue==2)continue;
            if(RegionLight(MoodAt(f.lamp.transform.position)) is Color c)
            {
                f.lamp.color=Color.Lerp(biome.flames[f.hue],c,.6f);
                // A flame that burns hot to ember (KistaWorld.Heat, the FlameTongue particle material) is re-heated in the
                // region's colour; a flat start colour and a triple-bright copy of its material drew it as a solid blob.
                var tongue=f.plume?f.plume.GetComponent<Renderer>():null;
                if(tongue && tongue.sharedMaterial && tongue.sharedMaterial.shader.name.Contains("Particle"))
                    KistaWorld.Heat(f.plume,f.lamp.color,tongue.sharedMaterial);
                else if(f.plume)
                {
                    var main=f.plume.main;main.startColor=Color.Lerp(main.startColor.color,c,.6f);
                    // The flame meshes draw with an unlit material coloured from the base flame, so they stayed yellow
                    // (lime under the hollows' blue). Each region's tint gets its own copy, shared by its lanterns.
                    var render=f.plume.GetComponent<Renderer>();
                    if(render && render.sharedMaterial)
                    {
                        var key=f.lamp.color;
                        if(!flameTints.TryGetValue(key,out var m))
                        {
                            m=flameTints[key]=new Material(render.sharedMaterial){name="Flame "+ColorUtility.ToHtmlStringRGB(key)};
                            m.color=key*3;
                        }
                        render.sharedMaterial=m;
                    }
                }
            }
        }
        tinted=fires.Count;
    }
    public Color? RegionLight(string id)
    {
        if(!biome || biome.regions==null)return null;
        foreach(var r in biome.regions)if(r!=null && r.id==id)return r.light;
        return null;
    }
}
