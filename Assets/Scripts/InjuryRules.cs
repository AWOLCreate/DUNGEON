using UnityEngine;

// Sections 27, 28, 30 and 32 of the master spec as data and pure functions, so the trial (InjuryCheck) and gameplay read
// the same numbers. Every value is a starting point for tuning: change InjuryTuning.Live (or the defaults here).
public enum InjuryBand { Healthy, Wounded, Injured, Critical, NearDeath }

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
    // With the tuning curve on, the factor follows normalized health smoothly; otherwise the band's stepped factor.
    public static float MoveFactor(InjuryBand band,float health01)=>T.useMoveCurve && T.moveByHealth!=null && T.moveByHealth.length>0?Mathf.Clamp(T.moveByHealth.Evaluate(Mathf.Clamp01(health01)),.05f,1.5f):MoveFactor(band);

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
