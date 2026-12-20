using UnityEngine;

// Section 29: the local player's low-health edge. A dark crimson, organic (noise-broken, vein-like) border drawn as a screen
// overlay of its own: not a post-process Volume, so it never touches the world's lighting (WorldMood, DungeonDarkness),
// room light or telegraph colours. The centre of the screen is never covered (alpha is zero inside 55% of the half-
// diagonal at its strongest), so silhouettes and windups stay readable.
//   Strength follows InjuryState.Red (eased by band: mild at Injured, strong at Critical, darkest at Near death), pulses with
//   the heartbeat envelope (reduced by GameSettings.PulseReduction), and a landed blow adds a brief accent.
//   GameSettings.InjuryRed scales all of it (0 turns it off). Active Bleeding on top of injury darkens the edge slightly, so the
//   combined state reads at a glance.
public sealed class InjuryVignette : MonoBehaviour
{
    // Three rings: mild (corners only), strong, darkest. Crossfaded by severity.
    Texture2D[] rings;
    public static readonly Color Crimson=new(.36f,0f,.03f,1f);
    public static Health Override;
    Health watched;
    float accentAt=-10,accent;
    public float Severity {get;private set;}
    public float Pulse {get;private set;}
    public float Accent {get;private set;}
    // Final alphas of the three rings drawn this frame.
    public readonly float[] Alpha=new float[3];
    public float Total=>Alpha[0]+Alpha[1]+Alpha[2];
    public static readonly float[] Inner={.86f,.70f,.55f};

    void Awake()
    {
        rings=new Texture2D[Inner.Length];
        for(int i=0;i<rings.Length;i++)rings[i]=Ring(Inner[i],11+i);
    }
    public Texture2D RingTexture(int i)=>rings[i];
    // An edge texture: alpha rises from `inner` (share of the half-diagonal, elliptical to the screen) to the corners,
    // its boundary broken by low-frequency noise and thin darker veins reaching inward.
    public static Texture2D Ring(float inner,int seed)
    {
        const int n=256;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name="InjuryRing",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var rng=new System.Random(seed);
        float ox=(float)rng.NextDouble()*100,oy=(float)rng.NextDouble()*100;
        var px=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1;
            float r=Mathf.Sqrt(u*u+v*v)/1.41421f;
            float ang=Mathf.Atan2(v,u);
            float wobble=(Mathf.PerlinNoise(ox+Mathf.Cos(ang)*2.2f,oy+Mathf.Sin(ang)*2.2f)-.5f)*.16f;
            float veins=Mathf.Pow(Mathf.Abs(Mathf.PerlinNoise(ox*2+Mathf.Cos(ang)*9,oy*2+Mathf.Sin(ang)*9)-.5f)*2,6)*.09f;
            float a=Mathf.SmoothStep(0,1,Mathf.InverseLerp(inner+wobble-veins,1.02f,r));
            if(r<.5f)a=0;
            float shade=.65f+.35f*Mathf.PerlinNoise(ox+u*3,oy+v*3);
            byte c=(byte)(255*shade);
            px[y*n+x]=new Color32(c,c,c,(byte)(255*Mathf.Clamp01(a)));
        }
        t.SetPixels32(px);t.Apply(false,false);
        return t;
    }
    void Watch(Health h)
    {
        if(h==watched)return;
        if(watched)watched.DamageTaken-=Hit;
        watched=h;accent=0;
        if(watched)watched.DamageTaken+=Hit;
    }
    void Hit(int amount)
    {
        if(StatusBearer.Ticking || !watched)return;
        accentAt=Time.unscaledTime;
        accent=Mathf.Clamp01(.25f+amount/(float)Mathf.Max(1,watched.maxHealth)*3);
    }
    void Update()
    {
        Watch(Override?Override:DungeonParty.Local<PlayerAttack>()?.GetComponent<Health>());
        Evaluate();
    }
    // Computes this frame's ring alphas (public for the trials and captures).
    public void Evaluate()
    {
        for(int i=0;i<Alpha.Length;i++)Alpha[i]=0;
        Severity=Pulse=Accent=0;
        if(!watched || watched.IsDead)return;
        var state=InjuryState.Of(watched,false);
        Severity=state?state.Red:0;
        var heart=InjuryDirector.Heart;
        Pulse=(heart?heart.Envelope:0)*(1-GameSettings.PulseReduction);
        float age=Time.unscaledTime-accentAt;
        Accent=age<.35f?accent*(1-age/.35f):0;
        float bleeding=StatusBearer.Of(watched,false) is {} b && b.Has(StatusKind.Bleeding)?.12f:0;
        float user=GameSettings.InjuryRed;
        // Severity picks the ring: 0..0.5 mild, 0.5..0.85 mild->strong, above that strong->darkest.
        float s=Severity;
        float baseAlpha=Mathf.Clamp01(s*(1+bleeding)*(1+.22f*Pulse));
        float w0=1-Mathf.InverseLerp(.4f,.75f,s),w2=Mathf.InverseLerp(.75f,1f,s),w1=1-w0-w2;
        Alpha[0]=baseAlpha*w0*user;Alpha[1]=baseAlpha*Mathf.Max(0,w1)*user;Alpha[2]=baseAlpha*w2*user;
        // The hit accent shows on the mild ring even at full health: a brief red flicker at the corners.
        Alpha[0]=Mathf.Clamp01(Alpha[0]+Accent*.6f*user);
    }
    // Draws the rings over the current GUI or render target (also used by the trial's capture).
    public void Draw(Rect screen)
    {
        var keep=GUI.color;
        for(int i=0;i<rings.Length;i++)
        {
            if(Alpha[i]<=.002f)continue;
            GUI.color=new Color(Crimson.r,Crimson.g,Crimson.b,Alpha[i]);
            GUI.DrawTexture(screen,rings[i],ScaleMode.StretchToFill,true);
        }
        GUI.color=keep;
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || Total<=.002f)return;
        GUI.depth=10;
        Draw(new Rect(0,0,Screen.width,Screen.height));
    }
    // CPU composite of the same rings over a picture (trial captures in batch mode, where no GUI pass is drawn).
    public void Composite(Texture2D picture)
    {
        int w=picture.width,h=picture.height;
        var px=picture.GetPixels();
        var ring=new Color[rings.Length][];
        for(int i=0;i<rings.Length;i++)ring[i]=rings[i].GetPixels();
        int n=rings[0].width;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            int rx=Mathf.Min(n-1,x*n/w),ry=Mathf.Min(n-1,y*n/h);
            var c=px[y*w+x];
            for(int i=0;i<rings.Length;i++)
            {
                if(Alpha[i]<=.002f)continue;
                var t=ring[i][ry*n+rx];
                float a=t.a*Alpha[i];
                var tint=new Color(Crimson.r*t.r,Crimson.g*t.g,Crimson.b*t.b);
                c=Color.Lerp(c,tint,a);
            }
            px[y*w+x]=c;
        }
        picture.SetPixels(px);picture.Apply();
    }
}
