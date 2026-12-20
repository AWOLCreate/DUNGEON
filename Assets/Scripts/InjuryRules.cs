using UnityEngine;

// Sections 27, 28, 30 and 32 of the master spec as data and pure functions, so the trial (InjuryCheck) and gameplay read
// the same numbers. Every value is a starting point for tuning: change InjuryTuning.Live (or the defaults here).
public enum InjuryBand { Healthy, Wounded, Injured, Critical, NearDeath }

public sealed class InjuryTuning
{
    public static InjuryTuning Live=new();
    // Section 27 table: a band is entered when normalized health falls to or below its upper edge ("over 50% to 70%" is
    // Wounded, so 70% itself is Wounded). Order: Wounded, Injured, Critical, NearDeath.
    public float[] edges={.70f,.50f,.30f,.15f};
    // Initial movement factor per band (Healthy first).
    public float[] move={1f,1f,.95f,.85f,.75f};
    // Hysteresis: once in a worse band, health must rise this far above the edge to leave it (5% of the bar).
    [Range(0,.15f)] public float hysteresis=.05f;

    // Section 30 load table: share of capacity used -> movement factor. Up to 50% 1.00, to 70% .95, to 85% .85,
    // to 100% .75, over capacity .55.
    public float[] loadEdges={.50f,.70f,.85f,1.00f};
    public float[] loadMove={1f,.95f,.85f,.75f,.55f};
    // A configurable floor for voluntary traversal (load x injury never drops walking below this share of the base).
    // Explicit immobilization and death are not floors: they disable WeightMovement or set their own multipliers.
    [Range(0,1)] public float voluntaryFloor=.40f;

    // Section 28 heartbeat targets: BPM by normalized health. Faint 80 at 31-40%, 95 at 21-30%, 115 at 11-20%, 130 at
    // 1-10%; fades out above 40%.
    public float heartStart=.40f;
    public float[] heartEdges={.30f,.20f,.10f};
    public float[] heartBpm={80,95,115,130};
    public float[] heartGain={.35f,.55f,.75f,.9f};
    public float heartFadeIn=1.2f,heartFadeOut=2.5f;

    // Section 32 blood spacing (metres between drops) by bleed severity (stacks 1, 2, 3): minor 3-5, moderate 1.5-3,
    // severe 0.5-1.5. A drop is placed somewhere in the range; sprinting and exertion shorten it.
    public Vector2[] bloodSpacing={new(3,5),new(1.5f,3),new(.5f,1.5f)};
    public float sprintSpacing=.75f;
    // Stationary pooling: standing still while bleeding adds to one pool at most this many times at one spot.
    public float poolSeconds=2.5f;public int poolMax=3;
    // Visible decal lifetime and the separate, longer scent memory (seconds).
    public float decalSeconds=120,scentSeconds=240;
    // A step longer than this in one frame is a teleport: no trail is drawn across it.
    public float teleport=4;
    // Pooled decals alive at once in the whole world.
    public int decalPool=96;

    // Section 31: worn armour (Inventory defense 0..0.8) shortens a player's bleeding by up to this share.
    [Range(0,1)] public float armourBleed=.5f;
    // Bandaging: a short deliberate action.
    public float bandageSeconds=1.6f,salveSeconds=2.0f;
}

public static class InjuryRules
{
    static InjuryTuning T=>InjuryTuning.Live;

    // The band for this health with no memory (used when nothing is known, and by the table check).
    public static InjuryBand Plain(float health01)
    {
        var e=T.edges;
        if(health01<=e[3])return InjuryBand.NearDeath;
        if(health01<=e[2])return InjuryBand.Critical;
        if(health01<=e[1])return InjuryBand.Injured;
        if(health01<=e[0])return InjuryBand.Wounded;
        return InjuryBand.Healthy;
    }
    // The band with hysteresis: getting worse happens at the edge, getting better needs the edge plus the margin.
    public static InjuryBand Resolve(InjuryBand current,float health01)
    {
        var plain=Plain(health01);
        if(plain>=current)return plain;
        // Healing: step up one band at a time while health clears the edge above the current band by the margin.
        var band=current;
        while(band>plain)
        {
            float edge=T.edges[(int)band-1];
            if(health01>edge+T.hysteresis+1e-4f)band--;
            else break;
        }
        return band;
    }
    public static float MoveFactor(InjuryBand band)=>T.move[Mathf.Clamp((int)band,0,T.move.Length-1)];

    public static int LoadBand(float used01)
    {
        var e=T.loadEdges;
        for(int i=0;i<e.Length;i++)if(used01<=e[i]+1e-5f)return i;
        return e.Length;
    }
    public static float LoadFactor(float used01)=>T.loadMove[LoadBand(used01)];
    public static readonly string[] LoadNames={"Light","Laden","Burdened","Heavy","Overloaded"};

    // effective speed = base x load factor x injury factor x other movement factors, with the voluntary floor applied to
    // load x injury only (never lifting an explicit slow or immobilization in "other").
    public static float Voluntary(float load,float injury)=>Mathf.Max(T.voluntaryFloor,load*injury);
    public static float Speed(float baseSpeed,float used01,float health01,float other=1)=>
        baseSpeed*Voluntary(LoadFactor(used01),MoveFactor(Plain(health01)))*other;

    // Heartbeat: zero above the start (silent); otherwise the BPM of the bracket.
    public static int HeartBracket(float health01)
    {
        if(health01>T.heartStart || health01<=0)return -1;
        var e=T.heartEdges;
        for(int i=0;i<e.Length;i++)if(health01>e[i])return i;
        return e.Length;
    }
    public static float HeartBpm(float health01){int b=HeartBracket(health01);return b<0?0:T.heartBpm[b];}
    public static float HeartGain(float health01){int b=HeartBracket(health01);return b<0?0:T.heartGain[b];}

    // Blood: metres to the next drop for a severity (1..3) and how hard the body is moving.
    public static float Spacing(int severity,float pick01,bool sprinting)
    {
        var r=T.bloodSpacing[Mathf.Clamp(severity,1,3)-1];
        return Mathf.Lerp(r.x,r.y,Mathf.Clamp01(pick01))*(sprinting?T.sprintSpacing:1);
    }
}
