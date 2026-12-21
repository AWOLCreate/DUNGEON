using System.Collections.Generic;
using UnityEngine;

// Arcane Halo (super-prompt 51D: an exotic spell). A delivery none of the others give: nothing is thrown, set down or
// swung. Motes of force circle the caster at chest height; each leaps at the first foe that comes within reach and is
// spent on it. What is left fades when the time is up, when the caster falls, or when the spell is cast again.
// The harm is the caster's own (AbilityCaster.HaloStrike, with the power the cast was committed with), so scaling,
// mastery, statuses and ownership are the same as for any other spell.
public sealed class ArcaneHalo : MonoBehaviour
{
    public const float Height=1.0f,Ring=1.25f,Turn=150,Gap=.3f;
    AbilityCaster owner;AbilityDefinition ability;
    float until,angle,nextStrike;
    readonly List<Transform> motes=new();
    public int Motes=>motes.Count;
    public IEnumerable<Vector3> Spots{get{foreach(var m in motes)if(m)yield return m.position;}}
    public int Strikes {get;private set;}
    public float Left=>Mathf.Max(0,until-Time.time);

    public static ArcaneHalo Make(AbilityCaster by,AbilityDefinition a,int count,float seconds)
    {
        var go=new GameObject("Arcane Halo");
        go.transform.position=by.transform.position;
        var h=go.AddComponent<ArcaneHalo>();
        h.owner=by;h.ability=a;h.until=Time.time+seconds;
        for(int i=0;i<count;i++)
        {
            var mote=new GameObject("Mote").transform;
            mote.SetParent(go.transform,false);
            if(!SpellVisual.Orb(mote,a.tint,.07f))
            {
                var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ColliderStrip.Strip(ball);
                ball.transform.SetParent(mote,false);ball.transform.localScale=Vector3.one*.1f;
                var r=ball.GetComponent<Renderer>();r.sharedMaterial=Interactable.Glow(a.tint);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var glow=mote.gameObject.AddComponent<Light>();
            glow.type=LightType.Point;glow.color=a.tint;glow.range=1.6f;glow.intensity=1.1f;glow.shadows=LightShadows.None;
            h.motes.Add(mote);
        }
        h.Place();
        return h;
    }
    // The leap of a mote: a thin tapering streak from where it was to what it struck, gone in a moment.
    public static void Streak(Vector3 from,Vector3 to,Color tint)
    {
        var go=new GameObject("Halo streak");
        var line=go.AddComponent<LineRenderer>();
        line.useWorldSpace=true;line.positionCount=2;line.SetPosition(0,from);line.SetPosition(1,to);
        line.startWidth=.05f;line.endWidth=.012f;line.numCapVertices=3;
        line.sharedMaterial=Interactable.Glow(tint);line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go,.16f);
    }
    void Place()
    {
        transform.position=owner.transform.position;
        for(int i=0;i<motes.Count;i++)
        {
            float at=(angle+i*360f/Mathf.Max(1,motes.Count))*Mathf.Deg2Rad;
            // A slow rise and fall, each mote out of step with the next.
            motes[i].position=transform.position+new Vector3(Mathf.Cos(at)*Ring,Height+Mathf.Sin(Time.time*2.2f+i*2.1f)*.08f,Mathf.Sin(at)*Ring);
        }
    }
    void Update()
    {
        if(!owner || ability==null || Time.time>=until || motes.Count==0 || owner.TryGetComponent<Health>(out var h) && h.IsDead){Fade();return;}
        angle+=Turn*Time.deltaTime;
        Place();
        if(DungeonParty.Guest || Time.time<nextStrike)return;
        var prey=owner.HaloTarget(ability.radius);
        if(!prey)return;
        // The mote nearest the foe goes.
        int best=0;float near=float.MaxValue;
        for(int i=0;i<motes.Count;i++){float d=(motes[i].position-prey.Center).sqrMagnitude;if(d<near){near=d;best=i;}}
        var from=motes[best].position;
        Destroy(motes[best].gameObject);motes.RemoveAt(best);
        nextStrike=Time.time+Gap;Strikes++;
        owner.HaloStrike(prey,ability,from);
    }
    void Fade()
    {
        foreach(var m in motes)if(m)HuntCue.Burst(m.position,ability!=null?ability.tint:Color.white,5,Vector3.up);
        Destroy(gameObject);
    }
}
