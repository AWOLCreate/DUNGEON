using UnityEngine;

// Everything the eyes are told about a player this frame. Directions are across and up the eye, -1..1; ages are seconds
// since it happened (large when it never did).
public struct EyeSense
{
    public Vector2 aim,threat,hand,hitFrom,loot;
    public bool threatened,guarding,winding,charging,swinging,casting,sprinting,low,moving,dead;
    public float hitAge,hitWeight,landedAge,lootAge,lootWorth,health,headTurn;   // headTurn in degrees a second
    public Color school;
    public static EyeSense Calm=>new EyeSense{hitAge=99,landedAge=99,lootAge=99,health=1};
}

public enum EyeAct{Idle,Aim,Loot,LowHealth,Sprint,Sneak,Guard,Cast,Windup,Swing,Landed,Hit,Dead}

// Decides what the eyes do, from what the player is doing. One thing wins at a time: being hit beats landing a blow, which
// beats attacking, casting, guarding, moving, looking at loot, and only then idling. It goes there fast and comes back slower.
// It only ever gives a nudge away from the chosen type (EyePose), and Limit is the furthest any nudge can go, so a worried
// brow still reads as worried in a fight and sleepy eyes stay sleepy. Where the eyes look is free.
// No scene access, so it can be run and checked outside Unity (Art/PhaseX/Appearance/Eyes).
public sealed class EyeMind
{
    public EyeAct Act {get;private set;}
    public EyePose Now;
    float clock,nextBlink=2.5f,blinkAt=-9,still;
    readonly System.Random dice;
    public EyeMind(int seed){dice=new System.Random(seed);}
    float Roll(float a,float b)=>a+(b-a)*(float)dice.NextDouble();

    // The furthest a reaction takes each part from its type: pupil +-22%, lids +-.2, brows 11 degrees and .16 of an eye.
    public const float Size=.22f,Lid=.2f,Squint=.3f,Turn=11,Lift=.16f;
    static EyePose Limit(EyePose p)
    {
        p.look=Vector2.ClampMagnitude(p.look,1);
        p.size=Mathf.Clamp(p.size,-Size,Size);p.lid=Mathf.Clamp(p.lid,-Lid,Lid);p.squint=Mathf.Clamp(p.squint,0,Squint);
        p.browTurn=Mathf.Clamp(p.browTurn,-Turn,Turn);p.browLift=Mathf.Clamp(p.browLift,-Lift,Lift);
        return p;
    }
    static EyeAct Choose(in EyeSense s)
    {
        if(s.dead)return EyeAct.Dead;
        if(s.hitAge<.45f)return EyeAct.Hit;
        if(s.landedAge<.28f)return EyeAct.Landed;
        if(s.swinging)return EyeAct.Swing;
        if(s.winding || s.charging)return EyeAct.Windup;
        if(s.casting)return EyeAct.Cast;
        if(s.guarding)return EyeAct.Guard;
        if(s.lootAge<(s.lootWorth>.5f?1.3f:.8f))return EyeAct.Loot;
        if(s.sprinting)return EyeAct.Sprint;
        if(s.low)return EyeAct.Sneak;
        if(s.health<.25f)return EyeAct.LowHealth;
        return EyeAct.Aim;
    }
    public EyePose Step(in EyeSense s,float dt)
    {
        dt=Mathf.Clamp(dt,0,.1f);clock+=dt;
        var act=Choose(s);
        still=act==EyeAct.Aim && !s.moving && s.aim.magnitude<.25f && s.headTurn<20?still+dt:0;
        if(act==EyeAct.Aim && still>4)act=EyeAct.Idle;
        Act=act;
        var want=new EyePose{look=s.aim,colour=s.school};
        bool snap=false;
        switch(act)
        {
            case EyeAct.Idle:
                // The drawing's own sidelong glance, then the other way, then front.
                float beat=(still-4)%9;
                want.look=beat<3.4f?new Vector2(.62f,-.62f):beat<4.6f?new Vector2(0,0):beat<7.4f?new Vector2(-.6f,-.3f):new Vector2(0,.05f);
                break;
            // A held charge narrows a little further than a quick swing.
            case EyeAct.Windup:want.size=s.charging?-.2f:-.14f;want.lid=s.charging?.14f:.08f;want.browTurn=s.charging?10:7;want.browLift=-.1f;snap=true;break;
            case EyeAct.Swing:want.size=-.18f;want.lid=.06f;want.browTurn=11;want.browLift=-.12f;snap=true;break;
            case EyeAct.Landed:want.size=.22f;want.lid=-.16f;want.browLift=.16f;snap=true;break;
            case EyeAct.Guard:
                if(s.threatened)want.look=s.threat;
                want.size=-.1f;want.lid=.08f;want.browTurn=7;want.browLift=-.08f;break;
            case EyeAct.Cast:want.look=s.hand;want.size=.08f;want.tint=1;want.browTurn=4;break;
            case EyeAct.Sprint:want.look=s.aim*.25f;want.size=-.06f;want.browTurn=4;want.browLift=-.04f;break;
            case EyeAct.Sneak:
                float flick=clock%2.6f;
                want.look=new Vector2(flick<1.0f?.7f:flick<1.3f?0:flick<2.3f?-.7f:0,s.aim.y*.5f+.04f);
                want.size=.12f;want.browLift=.06f;snap=true;break;
            case EyeAct.Loot:
                want.look=s.loot;want.size=Mathf.Lerp(.04f,.18f,s.lootWorth);want.browLift=Mathf.Lerp(.03f,.14f,s.lootWorth);break;
            case EyeAct.LowHealth:want.size=-.2f;want.browLift=.06f;want.browTurn=-6;break;
            case EyeAct.Hit:
                // A wince on the blow, thrown away from it, then back.
                if(s.hitAge<.16f){want.lid=.1f+.1f*s.hitWeight;want.squint=.3f;want.browTurn=10;want.browLift=-.14f;}
                else{want.size=-.12f;want.browLift=.06f;}
                want.look=new Vector2(-s.hitFrom.x,-.25f-s.hitFrom.y*.3f)*Mathf.Clamp01(1.25f-s.hitAge*2);snap=true;break;
            case EyeAct.Dead:want.crossed=true;want.look=Vector2.zero;break;
        }
        want=Limit(want);
        // In about a tenth of a second; out over a third.
        float quick=1-Mathf.Exp(-dt/.034f),slow=1-Mathf.Exp(-dt/.11f),k=snap?quick:slow,eye=act==EyeAct.Idle || act==EyeAct.Loot?slow:quick;
        var n=Now;
        n.look=Vector2.Lerp(n.look,want.look,eye);
        n.size=Mathf.Lerp(n.size,want.size,k);n.lid=Mathf.Lerp(n.lid,want.lid,k);n.squint=Mathf.Lerp(n.squint,want.squint,k);
        n.browLift=Mathf.Lerp(n.browLift,want.browLift,k);n.browTurn=Mathf.Lerp(n.browTurn,want.browTurn,k);n.tint=Mathf.Lerp(n.tint,want.tint,slow);
        if(want.tint>0)n.colour=want.colour;
        n.crossed=want.crossed;Now=n;

        // Laid over the top, so they never fight the smoothing: a tremble near death, and blinks.
        if(s.health<.25f && !s.dead){float t=clock*47;n.look+=new Vector2(Mathf.Sin(t)*.04f,Mathf.Sin(t*1.31f)*.03f);}
        bool busy=act==EyeAct.Swing || act==EyeAct.Windup || act==EyeAct.Hit || act==EyeAct.Landed || act==EyeAct.Dead;
        nextBlink-=dt;
        if(!busy && (nextBlink<=0 || s.headTurn>260 && clock-blinkAt>1.4f)){blinkAt=clock;nextBlink=Roll(3,6);if(Roll(0,1)<.15f)nextBlink=.28f;}
        float b=(clock-blinkAt)/.17f;
        if(b<1 && act!=EyeAct.Dead){float shut=b<.35f?b/.35f:1-(b-.35f)/.65f;n.blink=shut;}
        return n;
    }
}
