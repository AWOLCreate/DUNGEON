using System.Collections.Generic;
using UnityEngine;

// Short-lived world objects made by abilities: a travelling projectile, a lingering area, or a lightning arc.
public sealed class SpellEffect : MonoBehaviour
{
    enum Mode { Projectile, Area, Arc }
    Mode mode;
    AbilityCaster caster;
    AbilityDefinition ability;
    Vector3 direction;
    float travelled, ends, nextTick;
    LineRenderer line;
    Light glow;
    static readonly Dictionary<Color,Material> inks=new();
    readonly RaycastHit[] hits=new RaycastHit[16];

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
        if(glowRange>0)
        {
            e.glow=go.AddComponent<Light>();
            e.glow.type=LightType.Point;e.glow.color=a.tint;e.glow.range=glowRange;e.glow.intensity=2.2f;e.glow.shadows=LightShadows.None;
        }
        return e;
    }
    public static void Projectile(AbilityCaster by,AbilityDefinition a,Vector3 from,Vector3 dir)
    {
        var e=Make(a.displayName,by,a,from,Mode.Projectile,a.radius>0?5:3.5f);
        e.direction=dir.normalized;
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(ball.GetComponent<Collider>());
        ball.transform.SetParent(e.transform,false);
        ball.transform.localScale=Vector3.one*(a.radius>0?.34f:.2f);
        var r=ball.GetComponent<Renderer>();
        r.sharedMaterial=Ink(a.tint);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var trail=e.gameObject.AddComponent<TrailRenderer>();
        trail.time=.18f;trail.startWidth=a.radius>0?.28f:.14f;trail.endWidth=0;trail.sharedMaterial=Ink(a.tint);
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    public static void Area(AbilityCaster by,AbilityDefinition a,Vector3 at)
    {
        var e=Make(a.displayName,by,a,at,Mode.Area,a.radius*1.4f);
        e.ends=Time.time+a.duration;
        e.line=e.gameObject.AddComponent<LineRenderer>();
        e.line.loop=true;e.line.positionCount=40;e.line.useWorldSpace=true;e.line.widthMultiplier=.06f;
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
        e.line=e.gameObject.AddComponent<LineRenderer>();
        e.line.positionCount=points.Count;e.line.useWorldSpace=true;e.line.widthMultiplier=.07f;
        e.line.sharedMaterial=Ink(a.tint);e.line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<points.Count;i++)e.line.SetPosition(i,points[i]);
    }
    public static void Flash(AbilityDefinition a,Vector3 at,float range=4,float seconds=.25f)
    {
        var e=Make(a.displayName+" flash",null,a,at,Mode.Arc,range);
        e.ends=Time.time+seconds;
    }

    void Update()
    {
        if(mode==Mode.Projectile){Fly();return;}
        if(glow && mode==Mode.Arc)glow.intensity=Mathf.Max(0,glow.intensity-Time.deltaTime*9);
        if(Time.time>=ends){Destroy(gameObject);return;}
        if(mode!=Mode.Area || !caster || Time.time<nextTick)return;
        nextTick=Time.time+(ability.id=="gravity_well"?0:1);
        caster.AreaTick(ability,transform.position);
    }
    void Fly()
    {
        float step=ability.projectileSpeed*Time.deltaTime;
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
            caster.ProjectileImpact(ability,point,h.normal,h.collider.GetComponentInParent<MonsterBrain>(),direction);
            Destroy(gameObject);
            return;
        }
        transform.position+=direction*step;
        travelled+=step;
        if(travelled>=ability.range || !caster)
        {
            if(caster && ability.radius>0)caster.ProjectileImpact(ability,transform.position,-direction,null,direction);
            Destroy(gameObject);
        }
    }
}
