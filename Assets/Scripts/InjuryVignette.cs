using UnityEngine;

// Section 29: the local player's low-health edge. A dark crimson, organic (noise-broken, vein-like) border drawn as a screen
// overlay of its own: not a post-process Volume, so it never touches the world's lighting (WorldMood, DungeonDarkness),
// room light or telegraph colours. The centre of the screen is never covered (alpha is zero inside 55% of the half-
// diagonal at its strongest), so silhouettes and windups stay readable.
//   Strength follows InjuryState.Red (eased by band: mild at Injured, strong at Critical, darkest at Near death), pulses with
//   the heartbeat envelope (reduced by GameSettings.PulseReduction), and a landed blow adds a brief accent.
//   GameSettings.InjuryRed scales all of it (0 turns it off).
// Section 31 (R31.4): Bleeding has a cue of its own, separable from the injury edge on three measured axes. The injury edge is
// dark crimson at the corners and sides, driven by health only (bleeding does not change it); the bleeding cue is brighter red
// runnels hanging from the top edge, driven by Bleeding stacks only (health does not change it), flaring at each bleed tick
// (its own rhythm, not the heartbeat). Injured and bleeding shows both at once: EvidenceCheck tells all four states apart from
// a composited picture by region and colour alone.
public sealed class InjuryVignette : MonoBehaviour
{
    // Three rings: mild (corners only), strong, darkest. Crossfaded by severity.
    Texture2D[] rings;
    public static readonly Color Crimson=new(.36f,0f,.03f,1f);
    public static readonly Color BleedRed=new(.62f,.03f,.04f,1f);
    Texture2D runnels;float flashAt=-10;
    // Strength of the bleeding cue this frame (0 without Bleeding). Independent of health.
    public float Bleed {get;private set;}
    public Texture2D RunnelTexture=>runnels;
    public static Health Override;
    Health watched;
    float accentAt=-10,accent;Vector3 accentFrom;
    // R26.12: the directional part of the hit accent, by edge (left, right, top = ahead, bottom = behind), and its textures.
    public readonly float[] SideAlpha=new float[4];
    Texture2D[] sides;
    public Texture2D SideTexture(int i)=>sides[i];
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
        runnels=Runnels(29);
        sides=new Texture2D[4];for(int i=0;i<4;i++)sides[i]=Edge(i,41+i);
    }
    // Blood running down from the top edge: streaks of uneven length with rounded heads, reaching at most 24% of the height
    // down, longest near the top corners and short over the centre, so the middle of the view stays clear.
    public static Texture2D Runnels(int seed)
    {
        const int n=256;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name="BleedRunnels",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var rng=new System.Random(seed);
        var a=new float[n*n];
        // A wet band along the top (v is the distance down from the top edge, 0..1).
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float v=1-(y+.5f)/n;
            a[y*n+x]=Mathf.Clamp01((.04f+.02f*Mathf.PerlinNoise(x*.05f+seed,3)-v)*40);
        }
        for(int k=0;k<34;k++)
        {
            float cx=(float)rng.NextDouble();
            float side=Mathf.Abs(cx-.5f)*2;
            float len=Mathf.Lerp(.06f,.22f,(float)rng.NextDouble())*Mathf.Lerp(.45f,1f,side);
            float w=Mathf.Lerp(.004f,.010f,(float)rng.NextDouble());
            for(int y=0;y<n;y++)
            {
                float v=1-(y+.5f)/n;if(v>len+w*3)continue;
                float wob=(Mathf.PerlinNoise(k*7.1f,v*9)-.5f)*.012f;
                for(int x=0;x<n;x++)
                {
                    float u=(x+.5f)/n,d=Mathf.Abs(u-cx-wob);
                    float tip=v>len?Mathf.Clamp01(1-Vector2.Distance(new Vector2(u,v),new Vector2(cx+wob,len))/(w*1.8f)):Mathf.Clamp01(1-d/w);
                    a[y*n+x]=Mathf.Max(a[y*n+x],tip);
                }
            }
        }
        var px=new Color32[n*n];
        for(int i=0;i<px.Length;i++){float s=.8f+.2f*Mathf.PerlinNoise(i%n*.07f,i/n*.07f);byte c=(byte)(255*s);px[i]=new Color32(c,c,c,(byte)(255*Mathf.Clamp01(a[i])));}
        t.SetPixels32(px);t.Apply(false,false);
        return t;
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
    // A soft crimson swell from one edge (0 left, 1 right, 2 top, 3 bottom): deepest at the middle of that edge, fading over 20% of
    // the screen, its inner boundary broken by noise like the rings. Never reaches the centre.
    public static Texture2D Edge(int side,int seed)
    {
        const int n=128;
        var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name="InjuryEdge"+side,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var rng=new System.Random(seed);
        float ox=(float)rng.NextDouble()*100;
        var px=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x+.5f)/n,v=(y+.5f)/n;
            // Distance in from the chosen edge, and position along it (0..1).
            float into=side==0?u:side==1?1-u:side==2?1-v:v;
            float along=side<2?v:u;
            float reach=.2f*(.75f+.5f*Mathf.PerlinNoise(ox+along*4,seed))*Mathf.Sin(Mathf.Clamp01(along)*Mathf.PI);
            float a=reach<=0?0:Mathf.Pow(Mathf.Clamp01(1-into/reach),1.6f);
            float shade=.7f+.3f*Mathf.PerlinNoise(ox+u*5,v*5);
            byte c=(byte)(255*shade);
            px[y*n+x]=new Color32(c,c,c,(byte)(255*a));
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
        if(!watched)return;
        if(StatusBearer.Ticking)
        {
            // A bleed tick (its amount is the bleed damage times the stacks) flares the bleeding cue.
            var b=StatusBearer.Of(watched,false);var d=StatusTuning.Live.For(StatusKind.Bleeding);
            if(b && d!=null && b.Has(StatusKind.Bleeding) && amount==d.damage*b.Stacks(StatusKind.Bleeding))flashAt=Time.unscaledTime;
            return;
        }
        accentAt=Time.unscaledTime;
        accent=Mathf.Clamp01(.25f+amount/(float)Mathf.Max(1,watched.maxHealth)*3);
        // Where it came from (R26.12): the blow this frame, as HitReaction judged it; a hit with no known source shows all round.
        var r=watched.GetComponent<HitReaction>();
        accentFrom=r && Time.time-r.LastAt<.05f?r.LastLocal:Vector3.zero;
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
        Severity=Pulse=Accent=Bleed=0;
        for(int i=0;i<4;i++)SideAlpha[i]=0;
        if(!watched || watched.IsDead)return;
        var state=InjuryState.Of(watched,false);
        Severity=state?state.Red:0;
        var heart=InjuryDirector.Heart;
        Pulse=(heart?heart.Envelope:0)*(1-GameSettings.PulseReduction);
        float age=Time.unscaledTime-accentAt;
        Accent=age<.35f?accent*(1-age/.35f):0;
        float user=GameSettings.InjuryRed;
        var tune=InjuryTuning.Live;
        if(StatusBearer.Of(watched,false) is {} b && b.Has(StatusKind.Bleeding))
        {
            float since=Time.unscaledTime-flashAt;
            float flare=since<tune.bleedFlashSeconds?tune.bleedFlash*(1-since/tune.bleedFlashSeconds)*(1-GameSettings.PulseReduction):0;
            Bleed=Mathf.Clamp01(tune.bleedCue+tune.bleedCuePerStack*(Mathf.Clamp(b.Stacks(StatusKind.Bleeding),1,3)-1)+flare)*user;
        }
        // Severity picks the ring: 0..0.5 mild, 0.5..0.85 mild->strong, above that strong->darkest.
        float s=Severity;
        float baseAlpha=Mathf.Clamp01(s*(1+.22f*Pulse));
        float w0=1-Mathf.InverseLerp(.4f,.75f,s),w2=Mathf.InverseLerp(.75f,1f,s),w1=1-w0-w2;
        Alpha[0]=baseAlpha*w0*user;Alpha[1]=baseAlpha*Mathf.Max(0,w1)*user;Alpha[2]=baseAlpha*w2*user;
        // The hit accent shows even at full health: a faint flicker all round and a brief crimson swell on the edge the blow came
        // from (left, right, top for ahead, bottom for behind). No text, no arrow, nothing over the centre.
        Alpha[0]=Mathf.Clamp01(Alpha[0]+Accent*(accentFrom==Vector3.zero?.6f:.15f)*user);
        if(accentFrom!=Vector3.zero)
        {
            var f=new Vector2(accentFrom.x,accentFrom.z).normalized;
            SideAlpha[0]=Accent*.85f*user*Mathf.Max(0,-f.x);SideAlpha[1]=Accent*.85f*user*Mathf.Max(0,f.x);
            SideAlpha[2]=Accent*.85f*user*Mathf.Max(0,f.y);SideAlpha[3]=Accent*.85f*user*Mathf.Max(0,-f.y);
        }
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
        if(Bleed>.002f){GUI.color=new Color(BleedRed.r,BleedRed.g,BleedRed.b,Bleed);GUI.DrawTexture(screen,runnels,ScaleMode.StretchToFill,true);}
        for(int i=0;i<4;i++)if(SideAlpha[i]>.002f){GUI.color=new Color(Crimson.r,Crimson.g,Crimson.b,SideAlpha[i]);GUI.DrawTexture(screen,sides[i],ScaleMode.StretchToFill,true);}
        GUI.color=keep;
    }
    void OnGUI()
    {
        if(Event.current.type!=EventType.Repaint || Total+Bleed+SideAlpha[0]+SideAlpha[1]+SideAlpha[2]+SideAlpha[3]<=.002f)return;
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
        var run=runnels.GetPixels();int rn=runnels.width;
        var edge=new Color[4][];for(int i=0;i<4;i++)edge[i]=sides[i].GetPixels();int en=sides[0].width;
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
            if(Bleed>.002f)
            {
                var t=run[Mathf.Min(rn-1,y*rn/h)*rn+Mathf.Min(rn-1,x*rn/w)];
                c=Color.Lerp(c,new Color(BleedRed.r*t.r,BleedRed.g*t.g,BleedRed.b*t.b),t.a*Bleed);
            }
            for(int i=0;i<4;i++)
            {
                if(SideAlpha[i]<=.002f)continue;
                var t=edge[i][Mathf.Min(en-1,y*en/h)*en+Mathf.Min(en-1,x*en/w)];
                c=Color.Lerp(c,new Color(Crimson.r*t.r,Crimson.g*t.g,Crimson.b*t.b),t.a*SideAlpha[i]);
            }
            px[y*w+x]=c;
        }
        picture.SetPixels(px);picture.Apply();
    }
}
