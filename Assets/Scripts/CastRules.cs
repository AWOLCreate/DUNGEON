using System.Collections.Generic;

// Super-prompt sections 16-18: how each ability is activated, sustained and interrupted. One explicit rule per ability;
// nothing is inferred from a cost. Press is the default: Hold, Toggle and Charge are named here, one by one.
public enum CastMode { Press, Hold, Toggle, Charge }
// Where an attempt is. One caster holds one attempt at a time; AbilityCaster is the only writer.
public enum CastStage { None, Requested, Buffered, Windup, Committed, Executing, Sustained, Recovery, Terminal }
// How an attempt ended. Rejected: validation said no and nothing was paid. Expired: a buffered press ran out of time.
// Cancelled: the caster's own doing (release of a channel is Completed; gear that no longer fits at commitment is
// Cancelled, paid back in full). Interrupted: something else broke it. SpawnFailed: committed, but the world gave the
// effect nowhere to be; paid back in full.
public enum CastEnd { None, Completed, Rejected, Expired, Cancelled, Interrupted, SpawnFailed }

public sealed class CastRule
{
    public CastMode mode;
    // Toggle: mana per second while it is on. Hold: resource per second while held, paid pulse by pulse.
    public float drain;
    // Hold: seconds between pulses after the first, and the share of the ability's amount each one carries.
    public float tick=.5f, pulse=.5f;
    // Charge: seconds of holding past the wind-up for a full charge, and what a full charge adds to damage and posture.
    public float chargeTime, chargeBonus;
    // Any blow that lands breaks the wind-up. Otherwise only a stagger, a stun or death does: a light blow is ridden out.
    public bool fragile;
    // Toggle: it stays on when the hands change (it needs no conduit to keep going).
    public bool persists=true;
}

public static class CastRules
{
    // One short buffer for the whole ability path: a press that lands in the tail of a recovery, of another cast or of a
    // cooldown is kept this long and tried again each frame. Stale presses are dropped, never fired late.
    public const float Buffer=.15f;
    // A wind-up this long or longer is a vulnerable one.
    public const float FragileFrom=.5f;
    // After a cast that the world refused at the last moment (paid back), the ability is ready again this soon.
    public const float FailWait=.5f;
    // After an interrupted wind-up.
    public const float InterruptWait=1;
    // Half of the cost comes back from an interrupted wind-up: an interrupted cast is a loss, not a free retry.
    public const float InterruptRefund=.5f;

    static readonly Dictionary<string,CastRule> named=new()
    {
        // A drain is a channel: the first pull is the whole spell, and it keeps pulling for as long as the key is held.
        ["soul_drain"]=new CastRule{mode=CastMode.Hold,drain=16,tick=.5f,pulse=.5f},
        // Magical light is a toggle: lit once, it feeds on mana until it is let go or the mana is gone.
        ["mage_light"]=new CastRule{mode=CastMode.Toggle,drain=.25f},
        // The two slow, committed blows can be held past their wind-up for more weight.
        ["power_strike"]=new CastRule{mode=CastMode.Charge,chargeTime=1,chargeBonus=.5f},
        ["divine_smite"]=new CastRule{mode=CastMode.Charge,chargeTime=1,chargeBonus=.5f,fragile=true},
    };
    static readonly Dictionary<string,CastRule> made=new();
    public static CastRule For(AbilityDefinition a)
    {
        if(a==null)return null;
        if(named.TryGetValue(a.id,out var r))
        {
            if(a.castTime>=FragileFrom)r.fragile=true;
            return r;
        }
        if(!made.TryGetValue(a.id,out r))made[a.id]=r=new CastRule{mode=CastMode.Press,fragile=a.castTime>=FragileFrom};
        return r;
    }
    public static CastMode Mode(AbilityDefinition a)=>a==null?CastMode.Press:For(a).mode;
    // What the key does, for the spell menu and the controls page.
    public static string Contract(AbilityDefinition a)
    {
        var r=For(a);
        return r.mode switch
        {
            CastMode.Hold=>$"Hold: starts on the press and keeps going while the key is held ({r.drain:0.#} {a.resource.ToString().ToLower()} a second). A tap gives the first pull.",
            CastMode.Toggle=>$"Toggle: press to start, press again to stop. Feeds on {r.drain:0.##} mana a second and ends when the mana is gone.",
            CastMode.Charge=>$"Charge: a tap strikes after the wind-up. Hold up to {r.chargeTime:0.#} s longer for up to {r.chargeBonus:P0} more, and let go to strike.",
            _=>"Press: one cast for one press. Letting go does not take it back."
        };
    }
    public static string Interruptions(AbilityDefinition a)
    {
        var r=For(a);
        string windup=r.fragile?"Any blow that lands breaks the wind-up":"A light blow is ridden out; a stagger breaks the wind-up";
        string after=r.mode switch
        {
            CastMode.Hold=>"; the channel ends on release, when the resource runs out, on a stagger or when the target is lost",
            CastMode.Toggle=>"; once lit it stays through blows and ends on the second press, at no mana, or on death",
            _=>"; once released it cannot be stopped"
        };
        return windup+after+".";
    }
    // What happens when the hands change.
    public static string EquipmentLoss(AbilityDefinition a)
    {
        var r=For(a);
        if(r.mode==CastMode.Toggle)return r.persists?"Stays on when the hands change.":"Ends when the hands no longer fit.";
        if(a.requirement==AbilityRequirement.None)return "Needs nothing in the hands.";
        return r.mode==CastMode.Hold?"Checked again at release and at every pull: the channel ends if the hands no longer fit. What has left the hand flies on."
            :"Checked again at release: if the hands no longer fit, nothing is cast and the cost comes back. What has left the hand flies on.";
    }
    // The catalogue's own words, except where the activation changed what they say.
    public static string Describe(AbilityDefinition a)=>a.id=="mage_light"
        ?"A pale orb rises over your shoulder and follows you for as long as you feed it. Press again to let it go."
        :a.description;
}
