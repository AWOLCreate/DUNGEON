using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public enum Bus { Master,SFX,Monsters,Ambience,UI,Movement,Combat,World,Environment,Footfalls,Attacks,Voices }

public sealed class AudioCuePlayer : MonoBehaviour
{
    sealed class Bank
    {
        public readonly List<AudioClip> clips=new();
        public int last=-1;
    }
    sealed class Voice
    {
        public AudioSource source;
        public AudioLowPassFilter filter;
        public AudioReverbFilter reflection;
        public string key;
        public float start;
    }
    static AudioCuePlayer live;
    // Normalised distance (0 at the source, 1 at maxDistance 24 m) to volume: full within 2.6 m,
    // inverse distance after, faded to silence over the last quarter.
    static AnimationCurve falloff;
    static AnimationCurve Falloff
    {
        get
        {
            if(falloff!=null)return falloff;
            var keys=new Keyframe[25];
            for(int i=0;i<keys.Length;i++)
            {
                float x=i/(keys.Length-1f),d=x*24,v=d<=2.6f?1:2.6f/d;
                if(x>.75f)v*=Mathf.SmoothStep(1,0,(x-.75f)/.25f);
                keys[i]=new Keyframe(x,v);
            }
            falloff=new AnimationCurve(keys);
            for(int i=0;i<keys.Length;i++)falloff.SmoothTangents(i,0);
            return falloff;
        }
    }
    readonly Dictionary<string,Bank> bank=new();
    readonly Voice[] pool=new Voice[32];
    readonly System.Random random=new();
    readonly AudioMixerGroup[] routes=new AudioMixerGroup[12];
    readonly float[] levels=new float[12];
    readonly string[] labels=System.Enum.GetNames(typeof(Bus));
    readonly string[] options={"Particles","Hit markers","Damage edges","Trails"};
    readonly bool[] flags=new bool[4];
    AudioMixer mixer;
    readonly RaycastHit[] surfaces=new RaycastHit[24];
    AudioSource bed,old;
    Transform listener;
    bool panel;
    int row,index;
    string[] keys;
    public static bool Enabled(int i)=>!live || live.flags[i];
    public static int Peak {get;private set;}
    public static int Count=>live?live.bank.Count:0;
    public static bool Has(string key)=>live && live.bank.ContainsKey(key);
    readonly Dictionary<string,float> trims=new();
    public static float Trim(AudioClip clip)=>live && clip && live.trims.TryGetValue(clip.name,out var t)?t:1;
    public static event System.Action<string,Bus,AudioSource> Played;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        Peak=0;
        Played=null;
        if(!live)new GameObject("Dungeon | Soundstage").AddComponent<AudioCuePlayer>();
    }
    void Awake()
    {
        live=this;
        DontDestroyOnLoad(gameObject);
        mixer=Resources.Load<AudioMixer>("Resonance/Dungeon");
        if(!mixer){Debug.LogError("Missing Dungeon mixer");enabled=false;return;}
        foreach(var group in mixer.FindMatchingGroups(""))
            if(System.Enum.TryParse<Bus>(group.name,out var bus))routes[(int)bus]=group;
        for(int i=0;i<labels.Length;i++)
        {
            levels[i]=PlayerPrefs.GetFloat("Mix."+labels[i],i==0?.8f:1);
            if(!routes[i])Debug.LogError("Missing bus "+labels[i]);
        }
        for(int i=0;i<flags.Length;i++)flags[i]=PlayerPrefs.GetInt("FX."+options[i],1)==1;
        foreach(var clip in Resources.LoadAll<AudioClip>("Resonance"))
        {
            int cut=clip.name.LastIndexOf('_');
            string name=cut>0?clip.name.Substring(0,cut):clip.name;
            if(!bank.TryGetValue(name,out var b))bank[name]=b=new Bank();
            if(clip.loadState==AudioDataLoadState.Unloaded && !clip.LoadAudioData())Debug.LogError("Could not preload "+clip.name);
            b.clips.Add(clip);
        }
        // Takes of one cue can lie several dB apart (Unity plays them as they are in the file: its import setting
        // 'normalize' does nothing without force to mono); each take's
        // correction to its cue's median (Art/Sound/trim.py) is applied as it plays.
        if(Resources.Load<TextAsset>("Resonance/Trims") is {} trimText)
            foreach(var line in trimText.text.Split('\n'))
            {
                var w=line.Trim().Split(' ');
                if(w.Length==2 && float.TryParse(w[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var db))
                    trims[w[0]]=Mathf.Pow(10,db/20);
            }
        keys=new string[bank.Count];
        bank.Keys.CopyTo(keys,0);
        System.Array.Sort(keys);
        for(int i=0;i<pool.Length;i++)
        {
            var t=new GameObject("Voice "+i).transform;
            t.SetParent(transform,false);
            t.gameObject.SetActive(false);
            var s=t.gameObject.AddComponent<AudioSource>();
            s.playOnAwake=false;s.dopplerLevel=0;s.minDistance=2.6f;s.maxDistance=24;
            // Sound falls off as it does in air (about 6 dB each time the distance doubles), then fades to
            // nothing at the edge of hearing, instead of a straight line that keeps far sounds too loud.
            s.rolloffMode=AudioRolloffMode.Custom;
            s.SetCustomCurve(AudioSourceCurveType.CustomRolloff,Falloff);
            var f=t.gameObject.AddComponent<AudioLowPassFilter>();
            f.enabled=false;
            t.gameObject.SetActive(true);
            var reflection=t.gameObject.AddComponent<AudioReverbFilter>();
            reflection.enabled=false;
            pool[i]=new Voice{source=s,filter=f,reflection=reflection};
        }

    }
    void Start()
    {
        for(int i=0;i<labels.Length;i++)Set(i);
        SceneManager.activeSceneChanged+=Scene;
        Scene(default,SceneManager.GetActiveScene());
    }
    void OnDestroy(){SceneManager.activeSceneChanged-=Scene;if(live==this)live=null;}
    // A held breath: ambience, world and environment sink by this fraction without touching the saved mix.
    // Phase X 185: the settings menu's sliders (the same saved mix the F9 panel edits).
    public static float Level(Bus b)=>live?live.levels[(int)b]:PlayerPrefs.GetFloat("Mix."+b,b==Bus.Master?.8f:1);
    public static void Level(Bus b,float v){v=Mathf.Clamp01(v);PlayerPrefs.SetFloat("Mix."+b,v);PlayerPrefs.Save();if(live){live.levels[(int)b]=v;live.Set((int)b);}}
    public static float Hush {get;private set;}
    public static void Quiet(float amount)
    {
        Hush=Mathf.Clamp01(amount);
        if(live)foreach(int i in new[]{(int)Bus.Ambience,(int)Bus.World,(int)Bus.Environment})live.Set(i);
    }
    static bool Sounding=>AudioSettings.GetConfiguration().sampleRate>0;
    readonly HashSet<int> missing=new();
    void Set(int i)
    {
        float hushed=i==(int)Bus.Ambience||i==(int)Bus.World||i==(int)Bus.Environment?1-Hush*.85f:1;
        // With no sound device (or audio switched off, as in most test runs) the engine runs no mixer and answers false for every
        // fader: only a fader that is missing while there is sound is a fault, and it is reported once.
        if(!mixer.SetFloat(labels[i],20*Mathf.Log10(Mathf.Max(.0001f,levels[i]*hushed))) && Sounding && missing.Add(i))Debug.LogError("Missing fader "+labels[i]);
    }
    void Scene(Scene previous,Scene current)
    {
        foreach(var v in pool)if(v.source.loop && v.source!=bed)v.source.Stop();
        listener=null;
        old=bed;blue=null;blueMix=0;
        // Leaving the title, its music fades out in a little over a second; a place's bed fades as before.
        oldFade=Mathf.Max(.16f,(old?old.volume:0)/1.2f);
        bedKey=current.name==TitleScreen.SceneName?"Title":current.name.Contains("Guild")?"Guild":current.name.Contains("Camp")?"Camp":PlaceBed();
        // The title's bed is the person's menu theme, "One More Night in Kista": music, so it goes to the master bus
        // (not the ambience slider) with its own level, MusicLevel, on the settings Audio page.
        bed=Play(BedCue(bedKey),default,bedKey=="Title"?Bus.Master:Bus.Ambience,0,true,32);
    }
    // Kista's halls have two beds of the person's design, crossfaded (equal power) by how blue the fires around the
    // listener are (KistaWorld.Blueness): Overgrown Arches among the amber and crimson fires, Blue Torch Halls among the
    // azure ones. The mix moves slowly, a full crossfade in about eight seconds, so it is felt more than heard.
    AudioSource blue;
    float blueMix,blueWant;
    string BedCue(string key)=>key=="Kista"?(bank.ContainsKey("KistaArches")?"KistaArches":"Dungeon"):key=="Title"?"MenuTheme":key;
    float oldFade=.16f;
    // For a source kept outside the pool (SovereignMusic).
    public static AudioMixerGroup Route(Bus bus)=>live?live.routes[(int)bus]:null;
    public static float MusicLevel {get=>PlayerPrefs.GetFloat("Mix.Music",1);set{PlayerPrefs.SetFloat("Mix.Music",Mathf.Clamp01(value));PlayerPrefs.Save();}}
    void Blue()
    {
        blueWant=0;
        if(bedKey!="Kista" || !bank.ContainsKey("KistaBlue"))return;
        var at=listener?listener.position:Camera.main?Camera.main.transform.position:default;
        if(KistaWorld.Live)blueWant=KistaWorld.Live.Blueness(at);
        if(!blue)blue=Play("KistaBlue",default,Bus.Ambience,0,true,32);
    }
    string bedKey;
    // In the dungeon scene the bed follows the player: open air on the field before the gates, Kista's halls, or the mines.
    static string PlaceBed()
    {
        if(!KistaWorld.Live)return "Dungeon";
        var who=DungeonParty.Local<PlayerAttack>();
        if(!who || !KistaWorld.Live.Indoors(who.transform.position))return "Field";
        return KistaWorld.Live.plan==null?"Kista":KistaWorld.Live.plan.destination=="hollowdeep"?"Mines":KistaWorld.Live.plan.destination==CathedralPlan.Id && Has("Cathedral")?"Cathedral":"Kista";
    }
    void FollowPlace()
    {
        if(bedKey!="Dungeon" && bedKey!="Field" && bedKey!="Mines" && bedKey!="Kista" && bedKey!="Cathedral")return;
        string want=PlaceBed();
        if(want==bedKey){Blue();return;}
        if(old)old.Stop();
        old=bed;bedKey=want;oldFade=.16f;
        bed=Play(BedCue(want),default,Bus.Ambience,0,true,32);
        Blue();
    }
    public static AudioSource Play(string key,Vector3 point,Bus bus=Bus.World,float gain=.48f,bool loop=false,int priority=128,AudioClip custom=null)
    {
        if(!live || !live.enabled)return null;
        if(!loop)DungeonParty.Broadcast(key,point,bus,gain);
        return live.Emit(key,point,bus,gain,loop,priority,custom);
    }
    public static void UI(string key,float gain=.32f)=>Play(key,default,Bus.UI,gain,false,key=="Hover"?203:68);
    public static void PlayClip(AudioClip clip,Vector3 at,float volume=.22f){if(clip)Play(clip.name,at,Bus.World,volume,false,110,clip);}
    public static void PlayTelegraph(Vector3 p)=>Play("Warning",p,Bus.Environment);
    public static void PlayHit(Vector3 p)=>Play("Trap",p,Bus.Environment);
    public static void PlayHurt(Vector3 p)=>Play("Hurt",p,Bus.Combat);
    public static void PlayCarve(Vector3 p)=>Play("Harvest",p);
    public static void PlayStationUse(Vector3 p)=>Play("Buy",p);
    public static void PlayStationLocked(Vector3 p)=>UI("Denied");

    float duckUntil;
    public static bool Ducked=>live && Time.unscaledTime<live.duckUntil;
    // Every listener the scene uses carries the limiter that keeps the final mix from clipping.
    AudioListener heard;
    void Limit()
    {
        if(heard && heard.isActiveAndEnabled)return;
        heard=FindAnyObjectByType<AudioListener>();
        if(heard && !heard.GetComponent<MasterLimiter>())heard.gameObject.AddComponent<MasterLimiter>();
    }
    AudioSource Emit(string key,Vector3 p,Bus bus,float gain,bool loop,int rank,AudioClip clip)
    {
        if(bus==Bus.Combat || bus==Bus.Attacks)duckUntil=Time.unscaledTime+1.2f;
        bool spatial=bus!=Bus.UI && bus!=Bus.Ambience && bus!=Bus.Master;
        if(!listener && Camera.main)listener=Camera.main.transform;
        if(spatial && listener && (listener.position-p).sqrMagnitude>=576)return null;
        Voice free=null,replace=null;
        int running=0,same=0;
        float now=Time.unscaledTime;
        foreach(var v in pool)
        {
            var a=v.source;
            if(!a.isPlaying && a!=bed && a!=old && a!=blue){free??=v;continue;}
            running++;
            if(!loop && v.key==key && !a.loop)
            {
                if(++same>4 || now-v.start<.048f && (a.transform.position-p).sqrMagnitude<.16f)return null;
            }
            if(!a.loop && a.priority>rank && (replace==null || replace.source.priority<a.priority))replace=v;
        }
        var voice=free??replace;
        if(voice==null)return null;
        if(!clip)
        {
            if(!bank.TryGetValue(key,out var b)){Debug.LogError("Unknown sound: "+key);return null;}
            int n=b.clips.Count;
            int pick=n<2?0:(b.last+1+random.Next(b.last<0?n:n-1))%n;
            clip=b.clips[pick];b.last=pick;
        }
        Peak=Mathf.Max(Peak,Mathf.Min(32,running+1));
        var s=voice.source;
        s.Stop();
        voice.key=key;voice.start=now;
        s.transform.position=p;
        s.clip=clip;s.loop=loop;
        s.outputAudioMixerGroup=routes[(int)bus];
        s.spatialBlend=spatial?1:0;
        s.priority=rank;
        s.pitch=loop?1:.956f+(float)random.NextDouble()*.088f;
        s.reverbZoneMix=0;
        bool muted=false;
        float occlusion=1;
        voice.reflection.enabled=false;
        if(spatial && listener)
        {
            var dir=p-listener.position;
            int count=dir.magnitude<1.6f?0:Physics.RaycastNonAlloc(listener.position,dir,surfaces,dir.magnitude-.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            int walls=0;
            for(int i=0;i<count && walls<2;i++)
            {
                var hit=surfaces[i].collider;
                if(hit.GetComponentInParent<Health>() || hit.GetComponentInParent<LootItem>() || hit.attachedRigidbody)continue;
                walls++;
            }
            muted=walls>0;
            // Through a wall, highs are lost first: one wall leaves a muffled sound, two leave a dull thud.
            voice.filter.cutoffFrequency=walls>=2?900:1800;
            occlusion=walls>=2?.38f:walls==1?.58f:1;
            if(KistaWorld.Live)KistaWorld.Live.Reflections(voice.reflection,p,listener.position,key,muted);
        }
        voice.filter.enabled=muted;
        s.volume=gain*(.91f+.09f*(float)random.NextDouble())*occlusion*Trim(clip);
        s.Play();
        Played?.Invoke(key,bus,s);
        return s;
    }
    void Update()
    {
        if(Time.frameCount%15==0){FollowPlace();Limit();}
        if(bed && !bed.isPlaying && !AudioListener.pause)bed.Play();
        // The place's bed steps back about 5 dB while a fight is sounding, so blows and warnings are never under it.
        float level=bedKey=="Title"?.55f*MusicLevel:Time.unscaledTime<duckUntil?.052f:.095f;
        blueMix=Mathf.MoveTowards(blueMix,blueWant,Time.unscaledDeltaTime*.125f);
        if(bed)bed.volume=Mathf.MoveTowards(bed.volume,level*(bedKey=="Kista"?Mathf.Cos(blueMix*Mathf.PI/2):1),Time.unscaledDeltaTime*.126f);
        if(blue)
        {
            if(!blue.isPlaying && !AudioListener.pause)blue.Play();
            blue.volume=Mathf.MoveTowards(blue.volume,bedKey=="Kista"?level*Mathf.Sin(blueMix*Mathf.PI/2):0,Time.unscaledDeltaTime*.126f);
            if(bedKey!="Kista" && blue.volume<=0){blue.Stop();blue=null;blueMix=0;}
        }
        if(old && (old.volume=Mathf.MoveTowards(old.volume,0,Time.unscaledDeltaTime*oldFade))<=0){old.Stop();old=null;}
        if(Debug.isDebugBuild && GameKeys.Down(KeyCode.F9))panel=!panel; // the cue board is a developer tool (RR-003)
        if(!panel)return;
        int n=labels.Length+flags.Length+1;
        if(GameKeys.Down(KeyCode.DownArrow))row=(row+1)%n;
        if(GameKeys.Down(KeyCode.UpArrow))row=(row+n-1)%n;
        int delta=GameKeys.Down(KeyCode.LeftArrow)?-1:GameKeys.Down(KeyCode.RightArrow)?1:0;
        if(delta!=0)
        {
            if(row<labels.Length)
            {
                levels[row]=Mathf.Clamp01(levels[row]+delta*.05f);
                Set(row);PlayerPrefs.SetFloat("Mix."+labels[row],levels[row]);
            }
            else if(row<n-1)
            {
                int i=row-labels.Length;
                flags[i]=!flags[i];PlayerPrefs.SetInt("FX."+options[i],flags[i]?1:0);
            }
            else index=(index+keys.Length+delta)%keys.Length;
            PlayerPrefs.Save();
            UI("Select",.16f);
        }
        if(GameKeys.Down(KeyCode.F10))
        {
            UI(keys[index]);
            if(listener)HuntCue.Burst(listener.position+listener.forward*2,Color.yellow,9);
        }
    }
    void OnGUI()
    {
        if(!panel)return;
        GUI.depth=-500;
        var before=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(Vector3.one*Mathf.Min(1,Screen.height/490f));
        GUI.Box(new Rect(12,12,334,466),"F9   /   Sound & feedback    |    Arrow keys");
        for(int i=0;i<labels.Length+flags.Length+1;i++)
        {
            int j=i-labels.Length;
            string line=j<0?labels[i]+"    "+levels[i].ToString("P0"):j<flags.Length?options[j]+(flags[j]?"    On":"    Off"):"F10 preview    "+keys[index];
            GUI.Label(new Rect(30,46+i*23,290,23),(row==i?">   ":"     ")+line);
        }
        GUI.Label(new Rect(30,448,290,22),"Voices   /   high water "+Peak+" of 32");
        GUI.matrix=before;
    }
}
