using System.Collections.Generic;
using UnityEngine;

// Section 22: a crimson body glow driven by the true attack definition (MonsterStrike.blockable == false), never by a
// blow's weight. It builds through the anticipation, pulses three times just before release, accents the striking limb
// or weapon, holds through the danger and dissipates after it; if the attack is cancelled (a break, a flinch, death,
// a lost target) the glow goes with it. One shared material (Resources/Shaders/DangerRim) is drawn by pooled shell renderers over
// the attacker's renderers only while it glows; per-frame intensity is a MaterialPropertyBlock. The creature's own
// alarm sound (MonsterBrain voice, GuardWarning counts) and the silhouette brightening are the secondary cues.
public sealed class UnblockableGlow : MonoBehaviour
{
    sealed class Glow
    {
        public Renderer[] renderers;
        public Renderer[] shells;
        public Transform accent;
        public MonsterStrike strike;
        public float level,began;
        public bool live;
        // The Colossus is all flat plates seen from below, and the usual glow turned him into one red shape. The King of Kista is
        // all polished ones: on him it burns along the edge of every plate.
        public bool vast,royal;
    }
    static UnblockableGlow on;
    static Material rim;
    static Mesh ball;
    static readonly int colorId=Shader.PropertyToID("_Color"),intensityId=Shader.PropertyToID("_Intensity"),powerId=Shader.PropertyToID("_Power"),fillId=Shader.PropertyToID("_Fill");
    readonly Dictionary<Component,Glow> glows=new();
    readonly List<Component> gone=new();
    readonly Stack<Transform> accents=new();
    MaterialPropertyBlock block;
    // For trials: glows begun, materials ever made (stays at one), and the live state of one body.
    public static int Begun {get;private set;}
    public static int MaterialsMade {get;private set;}
    public static int Cancelled {get;private set;}
    public static int ShellsMade {get;private set;}
    public static bool Glowing(Component body)=>on && body && on.glows.TryGetValue(body,out var g) && g.level>0;
    public static float LevelOf(Component body)=>on && body && on.glows.TryGetValue(body,out var g)?g.level:0;
    // The accent on the striking limb or weapon while it glows (null otherwise).
    public static Transform AccentOf(Component body)=>on && body && on.glows.TryGetValue(body,out var g) && g.accent && g.accent.gameObject.activeSelf?g.accent:null;
    public static int ShellCount=>ShellsMade;
    // Whether a renderer is drawing the rim now (the body's shells while it glows).
    public static bool HasSlot(Renderer r)
    {
        if(!r || !rim || !r.enabled || !r.gameObject.activeInHierarchy)return false;
        foreach(var m in r.sharedMaterials)if(m==rim)return true;
        return false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(on)return;
        var o=new GameObject("Unblockable Glow");
        DontDestroyOnLoad(o);
        on=o.AddComponent<UnblockableGlow>();
    }
    // The Colossus's flames and the shade under his boots are drawn on boxes and sheets; an outline would show them.
    static bool Fire(Renderer r)=>r.sharedMaterial && r.sharedMaterial.shader.name.StartsWith("Dungeon/Forge");
    // Hair and smoke are pictures of strands on flat cards; the shell knows nothing of the gaps and would paint whole cards red.
    static bool Strands(Renderer r)=>r.name.Contains("_Hair_LOD");
    static Material Rim()
    {
        if(rim)return rim;
        var shader=Resources.Load<Shader>("Shaders/DangerRim")??Shader.Find("Dungeon/DangerRim");
        if(!shader || !shader.isSupported)return null;
        rim=new Material(shader){name="DangerRim (shared)",hideFlags=HideFlags.DontSave,enableInstancing=true};
        MaterialsMade++;
        return rim;
    }
    // Anticipation builds from a faint rim to most of its strength, three quick pulses mark the last 30% before release,
    // full while the blow can land, then it fades over a quarter second.
    public static float Level(float age,float startup,float active,out bool pulsing)
    {
        pulsing=false;
        if(age<0)return 0;
        startup=Mathf.Max(.05f,startup);
        if(age<startup)
        {
            float t=age/startup;
            float build=.18f+.55f*Mathf.SmoothStep(0,1,t);
            if(t<.7f)return build;
            pulsing=true;
            float p=(t-.7f)/.3f;
            return build+.32f*Mathf.Abs(Mathf.Sin(p*3*Mathf.PI));
        }
        if(age<startup+active)return 1;
        return Mathf.Clamp01(1-(age-startup-active)/.25f);
    }
    // What a body is winding up, if anything: the strike, how long into it, and where the striking limb is.
    static bool Read(MonsterVolumes v,out Component body,out MonsterStrike strike,out float age,out Vector3 limb)
    {
        body=null;strike=null;age=0;limb=default;
        if(!v)return false;
        if(v.Brain)
        {
            var m=v.Brain;body=m;
            if(m.Life.IsDead || m.Strike==null || m.State!=HuntState.Prepare && m.State!=HuntState.Active && m.State!=HuntState.Recovery)return true;
            strike=m.Strike;age=m.AttackTime;
            var j=m.Motion!=null && !string.IsNullOrEmpty(strike.socket)?m.Motion.Joint(strike.socket):null;
            limb=j?j.position:m.transform.position+Vector3.up*m.data.height*.6f+m.transform.forward*m.data.radius;
            return true;
        }
        if(v.TryGetComponent<KistaSovereign>(out var king))
        {
            body=king;
            if(king.Life==null || king.Life.IsDead || king.Attack==null)return true;
            strike=king.Attack;age=king.Age;
            var j=king.Motion!=null?king.Motion.Joint(!string.IsNullOrEmpty(strike.socket)?strike.socket:"Tip")??king.Motion.Joint("Tip"):null;
            limb=j?j.position:king.transform.position+Vector3.up*3;
            return true;
        }
        return false;
    }
    // The body has been shed for another: what was found on the old one is let go.
    public static void Forget(Component body){if(on && body && on.glows.TryGetValue(body,out var g)){on.Detach(g);on.glows.Remove(body);}}
    void LateUpdate()
    {
        block??=new MaterialPropertyBlock();
        foreach(var g in glows.Values)g.live=false;
        foreach(var v in MonsterVolumes.Active)
        {
            if(!Read(v,out var body,out var strike,out float age,out var limb) || !body)continue;
            bool danger=strike!=null && !strike.blockable && age>=0 && age<strike.startup+strike.active+.25f;
            glows.TryGetValue(body,out var g);
            if(danger)
            {
                if(g!=null && g.strike!=strike && g.level>0)Cancelled++;
                if(g==null || g.renderers==null){g=Begin(body);if(g==null)continue;}
                if(g.strike!=strike){g.strike=strike;g.began=Time.time-age;Begun++;Attach(g);}
                g.live=true;
                g.level=Level(age,strike.startup,strike.active,out _);
                if(g.accent){g.accent.position=limb;g.accent.gameObject.SetActive(g.level>0);}
            }
        }
        gone.Clear();
        foreach(var kv in glows)
        {
            var g=kv.Value;
            if(!kv.Key){gone.Add(kv.Key);continue;}
            if(!g.live && g.level>0)
            {
                // Cancelled or over: it dissipates quickly, never lingers past the danger.
                if(g.strike!=null){Cancelled+=WasCut(kv.Key,g)?1:0;g.strike=null;}
                g.level=Mathf.Max(0,g.level-Time.deltaTime/.15f);
            }
            if(!g.live && g.level<=0)Detach(g);
            Paint(g);
        }
        foreach(var k in gone){Detach(glows[k]);glows.Remove(k);}
    }
    // A glow that ends before the danger window finished was cancelled with its attack.
    static bool WasCut(Component body,Glow g)=>g.strike!=null && Time.time-g.began<g.strike.startup+g.strike.active-.02f;
    Glow Begin(Component body)
    {
        if(!Rim())return null;
        var list=new List<Renderer>();
        foreach(var r in body.GetComponentsInChildren<Renderer>(true))
            if(r is SkinnedMeshRenderer s && s.sharedMesh || r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh && !Fire(r))if(!Strands(r))list.Add(r);
        var g=new Glow{vast=body.TryGetComponent<IronColossus>(out _),royal=body is KistaSovereign,renderers=list.ToArray(),shells=new Renderer[list.Count]};
        glows[body]=g;
        return g;
    }
    // Each body renderer gets one shell, made the first time that body glows and kept (disabled) afterwards: the same
    // mesh, the same bones, every sub-mesh drawn with the one shared rim material. The creature's own materials are
    // never touched, so hit tints and other systems that change them are unaffected, and every sub-mesh glows.
    static Renderer Shell(Renderer r)
    {
        var o=new GameObject("Danger rim",r is SkinnedMeshRenderer?typeof(SkinnedMeshRenderer):typeof(MeshRenderer));
        o.layer=r.gameObject.layer;o.hideFlags=HideFlags.DontSave;
        o.transform.SetParent(r.transform,false);
        Mesh mesh;
        Renderer shell;
        if(r is SkinnedMeshRenderer s)
        {
            var k=o.GetComponent<SkinnedMeshRenderer>();
            k.sharedMesh=mesh=s.sharedMesh;k.bones=s.bones;k.rootBone=s.rootBone;k.localBounds=s.localBounds;
            k.updateWhenOffscreen=s.updateWhenOffscreen;
            shell=k;
        }
        else
        {
            mesh=r.GetComponent<MeshFilter>().sharedMesh;
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            shell=o.GetComponent<MeshRenderer>();
        }
        var mats=new Material[Mathf.Max(1,mesh.subMeshCount)];
        for(int i=0;i<mats.Length;i++)mats[i]=rim;
        shell.sharedMaterials=mats;
        shell.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;shell.receiveShadows=false;
        shell.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;shell.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
        ShellsMade++;
        return shell;
    }
    void Attach(Glow g)
    {
        for(int i=0;i<g.renderers.Length;i++)
        {
            var r=g.renderers[i];
            if(!r)continue;
            if(!g.shells[i])g.shells[i]=Shell(r);
            g.shells[i].enabled=r.enabled && r.gameObject.activeInHierarchy;
        }
        if(!g.accent)
        {
            g.accent=accents.Count>0?accents.Pop():Accent();
            g.accent.gameObject.SetActive(true);
        }
    }
    void Detach(Glow g)
    {
        if(g.shells!=null)foreach(var s in g.shells)if(s)s.enabled=false;
        if(g.accent){g.accent.gameObject.SetActive(false);accents.Push(g.accent);g.accent=null;}
        g.level=0;
    }
    void Paint(Glow g)
    {
        if(g.shells==null || g.level<=0)return;
        block.Clear();
        var rules=ExecutionRules.Live;
        block.SetFloat(intensityId,g.level*rules.glowStrength*(g.vast?.6f:1));block.SetColor(colorId,rules.glowColor);
        if(g.vast){block.SetFloat(powerId,5);block.SetFloat(fillId,0);}
        if(g.royal){block.SetFloat(powerId,4.2f);block.SetFloat(fillId,.012f);}
        foreach(var s in g.shells)if(s && s.enabled)s.SetPropertyBlock(block);
        if(g.accent && g.accent.gameObject.activeSelf)
        {
            block.Clear();
            block.SetFloat(intensityId,g.level*rules.accentStrength);block.SetFloat(powerId,1.8f);block.SetFloat(fillId,.06f);block.SetColor(colorId,rules.glowColor);
            g.accent.localScale=Vector3.one*rules.accentSize;
            g.accent.GetComponent<Renderer>().SetPropertyBlock(block);
        }
    }
    Transform Accent()
    {
        if(!ball)
        {
            var tmp=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball=tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
        }
        var o=new GameObject("Unblockable accent",typeof(MeshFilter),typeof(MeshRenderer));
        o.transform.SetParent(transform,false);
        o.transform.localScale=Vector3.one*.2f;
        o.GetComponent<MeshFilter>().sharedMesh=ball;
        var r=o.GetComponent<MeshRenderer>();
        r.sharedMaterial=rim;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
        return o.transform;
    }
}
