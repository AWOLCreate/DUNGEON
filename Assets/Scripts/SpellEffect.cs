using System.Collections.Generic;
using UnityEngine;

// Short-lived world objects made by abilities: a travelling projectile, a lingering area, or a lightning arc.
public sealed class SpellEffect : MonoBehaviour
{
    enum Mode { Projectile, Area, Arc }
    Mode mode;
    AbilityCaster caster;
    AbilityDefinition ability;
    CastPower power;
    Vector3 direction;
    float travelled, ends, nextTick;
    LineRenderer line;
    SpellVisual look;
    Light glow;
    float shed;
    static readonly Dictionary<Color,Material> inks=new();
    readonly RaycastHit[] hits=new RaycastHit[16];
    // What a thing in flight is, for whoever may bend its path (section 14: OrbSteer). Only the heading can be set.
    public bool IsProjectile=>mode==Mode.Projectile;
    public AbilityCaster Caster=>caster;
    public AbilityDefinition Ability=>ability;
    public CastPower Power=>power;
    public Vector3 Direction{get=>direction;set{if(value.sqrMagnitude>.0001f)direction=value.normalized;}}

    static Material Ink(Color tint)
    {
        if(inks.TryGetValue(tint,out var m) && m)return m;
        var source=Resources.Load<Material>("ExpeditionUnlit");
        m=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.color=tint*2.2f;
        return inks[tint]=m;
    }
    static SpellEffect Make(string name,AbilityCaster by,AbilityDefinition a,Vector3 at,Mode mode,float glowRange)
    {
        var go=new GameObject(name);
        go.transform.position=at;
        var e=go.AddComponent<SpellEffect>();
        e.caster=by;e.ability=a;e.mode=mode;
        // What the cast was committed with travels with what it left in the world.
        e.power=by?by.LivePower:CastPower.One;
        if(glowRange>0)
        {
            // In one's own eyes the hand it leaves is a palm's breadth from it and would burn white: its light stands a little further on.
            var lit=go;var ahead=FirstPersonViewModel.Beyond(at);
            if(ahead!=Vector3.zero){lit=new GameObject("Glow");lit.transform.SetParent(go.transform,false);lit.transform.position=at+ahead;}
            e.glow=lit.AddComponent<Light>();
            e.glow.type=LightType.Point;e.glow.color=a.tint;e.glow.range=glowRange;e.glow.intensity=2.2f;e.glow.shadows=LightShadows.None;
        }
        return e;
    }
    public static void Projectile(AbilityCaster by,AbilityDefinition a,Vector3 from,Vector3 dir)
    {
        var e=Make(a.displayName,by,a,from,Mode.Projectile,a.radius>0?5:3.5f);
        e.direction=dir.normalized;
        // A churning orb; a plain ball only if the effect kit is missing.
        e.look=SpellVisual.Orb(e.transform,a.tint,a.radius>0?.36f:.22f);
        if(!e.look)
        {
            var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ColliderStrip.Strip(ball);
            ball.transform.SetParent(e.transform,false);
            ball.transform.localScale=Vector3.one*(a.radius>0?.34f:.2f);
            var r=ball.GetComponent<Renderer>();
            r.sharedMaterial=Ink(a.tint);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var trail=e.gameObject.AddComponent<TrailRenderer>();
        trail.time=.18f;trail.startWidth=a.radius>0?.28f:.14f;trail.endWidth=0;trail.sharedMaterial=Ink(a.tint);
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        FxMagic.Dress(trail,a.tint,a.radius>0);
    }
    public static void Area(AbilityCaster by,AbilityDefinition a,Vector3 at)
    {
        var e=Make(a.displayName,by,a,at,Mode.Area,a.radius*1.4f);
        e.look=SpellVisual.Zone(at,a.tint,a.radius,a.id=="gravity_well" || a.id=="singularity");
        e.ends=Time.time+(by?by.Lasting(a):a.duration);
        e.line=e.gameObject.AddComponent<LineRenderer>();
        e.line.loop=true;e.line.positionCount=40;e.line.useWorldSpace=true;e.line.widthMultiplier=Fx.On?.025f:.06f;   // the burning rim shows the edge; the line only fixes it
        e.line.sharedMaterial=Ink(a.tint);e.line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<40;i++)
        {
            float t=i/40f*Mathf.PI*2;
            e.line.SetPosition(i,at+new Vector3(Mathf.Cos(t)*a.radius,.06f,Mathf.Sin(t)*a.radius));
        }
    }
    public static void Arc(AbilityDefinition a,IList<Vector3> points)
    {
        var e=Make(a.displayName,null,a,points[0],Mode.Arc,0);
        e.ends=Time.time+.16f;
        // Lightning that forks, or a living thread (FxBolt); the straight bar only when the kit is missing.
        if(FxBolt.Strike(points,a.tint,.16f))return;
        e.line=e.gameObject.AddComponent<LineRenderer>();
        e.line.positionCount=points.Count;e.line.useWorldSpace=true;e.line.widthMultiplier=.07f;
        e.line.sharedMaterial=Ink(a.tint);e.line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<points.Count;i++)e.line.SetPosition(i,points[i]);
    }
    // A burst as the hands delivered it. The look is sized by the burst that was really set off (a seal's is tighter, a
    // braced staff's wider), and it is drawn so that the caster can read it from where they stand: a burst at arm's
    // length is a crescent in front of the fist and not a dome over the eyes; a burst around the caster, who stands
    // inside it, is a ring running out along the ground.
    public static void Burst(AbilityDefinition a,Vector3 at,float radius,Manifestation form,Vector3 forward)
    {
        var e=Make(a.displayName+" flash",null,a,at,Mode.Arc,radius*2);
        e.ends=Time.time+.3f;
        bool grounded=Physics.Raycast(at,Vector3.down,out var floor,2.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        var feet=grounded?floor.point+Vector3.up*.03f:at+Vector3.down*1.3f;
        switch(form)
        {
            case Manifestation.Melee:
                // The crescent swings about the caster at arm's length, as a blade's would; the pop is where it lands.
                SpellVisual.Slash(at-forward*1.25f+Vector3.down*.3f,forward,a.tint,1.45f,100,.4f);
                SpellVisual.Burst(at+forward*.35f+Vector3.down*.2f,a.tint,Mathf.Min(.5f,radius*.28f),.4f);
                break;
            case Manifestation.Self:
                // Seen from inside: a ring running out along the ground, and for a moment a low wall of wisps at the edge.
                SpellVisual.Wave(feet,a.tint,radius,.7f);
                e.look=SpellVisual.Zone(feet,a.tint,radius);
                e.ends=Time.time+.55f;
                break;
            case Manifestation.Area:
                if(a.id=="frost_nova"){Show(a,at,radius*2,.3f);break;}
                // The dome is kept to a size that does not white out the view of a caster standing at its edge; the ring
                // on the ground runs out to the true width.
                SpellVisual.Burst(at,a.tint,Mathf.Clamp(radius,.6f,3),.6f);
                SpellVisual.Wave(feet,a.tint,radius,.6f);
                break;
            default:
                if(Mathf.Approximately(radius,a.radius) || a.id=="frost_nova")Show(a,at,radius*2,.3f);
                else SpellVisual.Burst(at,a.tint,Mathf.Max(.6f,radius),.6f);
                break;
        }
    }
    public static void Flash(AbilityDefinition a,Vector3 at,float range=4,float seconds=.25f)
    {
        var e=Make(a.displayName+" flash",null,a,at,Mode.Arc,range);
        e.ends=Time.time+seconds;
        Show(a,at,range,seconds);
    }

    // A cast gathering in the hand, for as long as its wind-up lasts. (It used to be told from a release by its length alone, and a wand or
    // staff that casts faster or slower then set off the whole burst in the caster's face.)
    public static void Gather(AbilityDefinition a,Vector3 at,float seconds)
    {
        var e=Make(a.displayName+" flash",null,a,at,Mode.Arc,2.5f);
        e.ends=Time.time+seconds;
        SpellVisual.Gather(null,at,a.tint,seconds);
    }
    // The look that goes with a flash of light: a release.
    static void Show(AbilityDefinition a,Vector3 at,float range,float seconds)
    {
        bool grounded=Physics.Raycast(at,Vector3.down,out var floor,2.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        var feet=grounded?floor.point:at+Vector3.down*1.3f;
        switch(a.id)
        {
            case "frost_nova":SpellVisual.Nova(feet,a.tint,a.radius,.9f);break;
            case "resurrection":SpellVisual.Pillar(feet,a.tint,.8f,3.2f,1.2f);SpellVisual.Wave(feet,a.tint,2.2f,.7f);break;
            case "blink":SpellVisual.Burst(at,a.tint,.9f,.35f);SpellVisual.Pillar(feet,a.tint,.45f,2,.4f);break;
            default:SpellVisual.Burst(at,a.tint,a.radius>0?Mathf.Max(1,a.radius):Mathf.Clamp(range*.3f,.5f,1.2f),Mathf.Max(.4f,seconds+.15f));break;
        }
    }

    void Update()
    {
        if(mode==Mode.Projectile){Fly();return;}
        if(glow && mode==Mode.Arc)glow.intensity=Mathf.Max(0,glow.intensity-Time.deltaTime*9);
        if(Time.time>=ends){Destroy(gameObject);return;}
        if(mode==Mode.Area)FxCast.Area(this,ability.id,transform.position,ability.radius,ability.tint);
        if(mode!=Mode.Area || !caster || Time.time<nextTick)return;
        nextTick=Time.time+AbilityCaster.TickEvery(ability);
        caster.AreaTick(ability,power,transform.position);
    }
    void OnDestroy()
    {
        Fx.Forget(this);
        // A standing zone outlives this object for the moment it takes to dissolve; an orb goes with its bolt.
        if(look && (mode==Mode.Area || mode==Mode.Arc)){look.transform.SetParent(null);look.End();}
    }
    void Fly()
    {
        float step=ability.projectileSpeed*power.Speed*Time.deltaTime;
        int n=Physics.SphereCastNonAlloc(transform.position,ability.radius>0?.16f:.1f,direction,hits,step,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float best=float.MaxValue;int pick=-1;
        for(int i=0;i<n;i++)
        {
            var c=hits[i].collider;
            // Never the caster, and never a companion: abilities do not wound friends.
            if(!caster || c.transform.IsChildOf(caster.transform) || c.GetComponentInParent<CombatController>())continue;
            if(hits[i].distance<best){best=hits[i].distance;pick=i;}
        }
        if(pick>=0)
        {
            var h=hits[pick];
            var point=h.point==Vector3.zero?transform.position+direction*h.distance:h.point;
            caster.ProjectileImpact(ability,power,point,h.normal,h.collider.GetComponentInParent<MonsterBrain>(),direction);
            Destroy(gameObject);
            return;
        }
        FxMagic.Tail(transform.position,transform.position+direction*step,ability.tint,ability.radius>0?1:.6f,ref shed,ability.id);
        transform.position+=direction*step;
        travelled+=step;
        if(travelled>=ability.range*power.Range || !caster)
        {
            if(caster && ability.radius>0)caster.ProjectileImpact(ability,power,transform.position,-direction,null,direction);
            Destroy(gameObject);
        }
    }
}
