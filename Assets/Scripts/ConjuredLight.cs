using System.Collections.Generic;
using UnityEngine;

// Phase IX: light made by an ability. Mage's Light is an orb that trails the caster's shoulder; Divine Light a radiance that stands over the head.
// Both are ordinary LightSources, so creatures, the light probe and the tests treat them like any torch.
public sealed class ConjuredLight : MonoBehaviour
{
    public static readonly List<ConjuredLight> All=new();
    public Transform bearer;
    public LightSource Source {get;private set;}
    public LightKind Kind=>Source?Source.kind:LightKind.None;
    Vector3 offset;
    float follow,born;
    Transform orb;
    public static ConjuredLight Of(Transform bearer,LightKind kind)
    {
        foreach(var c in All)if(c && c.bearer==bearer && c.Kind==kind)return c;
        return null;
    }
    public static ConjuredLight Cast(Transform bearer,LightKind kind)
    {
        // One of each kind to a caster: casting again renews it.
        var old=Of(bearer,kind);
        if(old){All.Remove(old);Destroy(old.gameObject);}
        var rule=LightTuning.Live.For(kind);
        var home=new GameObject(kind==LightKind.MageLight?"Mage's Light":"Divine Light");
        home.SetActive(false);
        var light=home.AddComponent<ConjuredLight>();
        light.bearer=bearer;
        bool divine=kind==LightKind.DivineLight;
        light.offset=divine?new Vector3(0,2.45f,0):new Vector3(.5f,1.95f,.15f);
        light.follow=divine?40:5;
        home.transform.position=bearer.position+Vector3.up*1.3f+bearer.forward*.4f;
        var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        // The primitive comes with a collider, and Destroy only takes it at the end of the frame: left on for that
        // frame it stood inside the caster's own capsule and the controller pushed the caster a hand's width back.
        var solid=ball.GetComponent<Collider>();
        solid.enabled=false;
        Destroy(solid);
        ball.transform.SetParent(home.transform,false);
        ball.transform.localScale=Vector3.one*(divine?.3f:.16f);
        ball.GetComponent<Renderer>().sharedMaterial=Interactable.Glow(rule!=null?rule.color:Color.white);
        ball.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        light.orb=ball.transform;
        var source=home.AddComponent<LightSource>();
        source.kind=kind;
        light.Source=source;
        home.SetActive(true);
        // Nothing of the caster's own body should throw a shadow from a lamp that sits this close to it.
        if(source.Lamp)source.Lamp.shadows=LightShadows.None;
        return light;
    }
    // Fed by its caster (a toggle): it does not run down this frame.
    public void Sustain(){if(Source)Source.Sustain();}
    // Let go by its caster: it goes out now.
    public void End()
    {
        All.Remove(this);
        if(Source)Source.Set(false);
        HuntCue.Burst(transform.position,Source && Source.Lamp?Source.Lamp.color:Color.white,6,Vector3.up);
        Destroy(gameObject);
    }
    void OnEnable(){All.Add(this);born=Time.time;}
    void OnDisable(){All.Remove(this);}
    void LateUpdate()
    {
        if(!bearer || !Source || !Source.Lit && Time.time-born>.2f){Destroy(gameObject);return;}
        var want=bearer.TransformPoint(offset);
        // The orb drifts after its caster and bobs; the radiance simply stays overhead.
        if(follow<10)want+=Vector3.up*Mathf.Sin(Time.time*2.1f)*.06f;
        transform.position=Vector3.Lerp(transform.position,want,1-Mathf.Exp(-follow*Time.deltaTime));
        // Left behind by a step through a wall or a long fall, it comes straight back.
        if((transform.position-want).sqrMagnitude>36)transform.position=want;
        if(orb)orb.localScale=Vector3.one*(follow<10?.16f:.3f)*Mathf.Clamp01(Source.Left/4)*(1+.06f*Mathf.Sin(Time.time*9));
    }
}
