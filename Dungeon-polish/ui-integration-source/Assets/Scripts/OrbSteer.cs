using System.Collections.Generic;
using UnityEngine;

// Section 14 (R14.11): an orb's Fireball can be steered a little. While a projectile cast through a conduit whose
// delivery has a steer rate (the Crystal Orb: GripTuning.orbSteer, one hand / both hands) is in flight, it turns toward
// what the middle of its caster's view is on, never faster than that rate. The rate is read once, when the projectile is
// first seen, from what it was cast through (CastPower.conduit and the grip at that moment), so a change of gear afterwards
// changes nothing already cast. Speed, reach, damage and the cast itself are untouched: only the heading bends.
//
// SpellEffect (casting) exposes what a thing in flight is (IsProjectile, Caster, Ability, Power) and lets its heading be
// set (Direction); nothing is read by reflection. Nothing here can create, hit or cost anything.
public sealed class OrbSteer : MonoBehaviour
{
    // Kept for callers that asked whether the flight fields could be reached: they are public members now.
    public static bool Available=>true;

    CombatController combat;AbilityCaster caster;PlayerAttack view;
    readonly Dictionary<SpellEffect,float> flying=new();
    readonly List<SpellEffect> gone=new();
    // What tests read: degrees the last steered projectile has been turned, and how many have been steered.
    public float Turned {get;private set;}
    public int Steered {get;private set;}
    public float LastRate {get;private set;}
    // A test may aim somewhere other than the camera.
    public Vector3? AimOverride;

    public static OrbSteer Of(CombatController c)
    {
        if(!c)return null;
        var s=c.GetComponent<OrbSteer>();
        return s?s:c.gameObject.AddComponent<OrbSteer>();
    }
    void Awake(){combat=GetComponent<CombatController>();caster=GetComponent<AbilityCaster>();view=GetComponent<PlayerAttack>();}
    // The steer rate a projectile of this spell cast now through this caster's hands would have.
    public static float Rate(CombatController c,AbilityDefinition a)
    {
        if(!c || a==null)return 0;
        var ctx=CastingContext.For(c,a);
        if(!ctx.valid || !ctx.conduit)return 0;
        return SpellConduits.Deliver(a,ctx.conduit,ctx.twoHanded).steer;
    }
    // A conduit in hand that steers something (scanning for projectiles only then, or while one is in flight).
    public static bool Steers(ItemDefinition item,bool twoHanded)
    {
        if(!Grips.IsConduit(item))return false;
        var p=Grips.Profile(item,twoHanded);
        if(!p.supported || p.manifestations==null)return false;
        foreach(var o in p.manifestations)if(o!=null && o.steer>0)return true;
        return false;
    }
    bool HoldsSteer()
    {
        var h=CastingContext.HandsOf(combat);
        return Steers(h.main,h.mainTwoHanded) || Steers(h.off,h.offTwoHanded);
    }
    void LateUpdate()
    {
        if(!Available || !combat)return;
        if(!caster)caster=GetComponent<AbilityCaster>();
        if(!caster || flying.Count==0 && !HoldsSteer())return;
        // New projectiles of this caster: the rate they were cast with.
        foreach(var e in FindObjectsByType<SpellEffect>())
        {
            if(!e || flying.ContainsKey(e) || e.Caster!=caster || !e.IsProjectile)continue;
            var power=e.Power;
            var a=e.Ability;
            float rate=0;
            if(power.conduit && a!=null)
            {
                bool two=CastingContext.For(combat,a).twoHanded;
                rate=SpellConduits.Deliver(a,power.conduit,two).steer;
            }
            flying[e]=rate;
            if(rate>0){Steered++;Turned=0;LastRate=rate;}
        }
        float dt=Time.deltaTime;
        foreach(var pair in flying)
        {
            var e=pair.Key;
            if(!e){gone.Add(e);continue;}
            if(pair.Value<=0)continue;
            var dir=e.Direction;
            var want=Aim(e.transform.position)-e.transform.position;
            if(want.sqrMagnitude<.01f)continue;
            var turned=Vector3.RotateTowards(dir,want.normalized,pair.Value*Mathf.Deg2Rad*dt,0).normalized;
            Turned+=Vector3.Angle(dir,turned);
            e.Direction=turned;
        }
        foreach(var e in gone)flying.Remove(e);
        gone.Clear();
    }
    // What the middle of the caster's view is on, or far ahead along it.
    Vector3 Aim(Vector3 from)
    {
        if(AimOverride.HasValue)return AimOverride.Value;
        var cam=view?view.playerCamera:null;
        if(!cam)return from+transform.forward*30;
        var ray=new Ray(cam.transform.position,cam.transform.forward);
        if(Physics.Raycast(ray,out var hit,60,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform))return hit.point;
        return ray.GetPoint(60);
    }
}
