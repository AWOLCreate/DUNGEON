using System.Collections.Generic;
using UnityEngine;

// Every ability has a look of its own: what leaves the caster ("cast_" and its id), what lands ("hit_"), what flies behind it
// ("tail_") and what hangs about while it lasts ("hold_"). The names are in the effect book (Art/PhaseXIII/Fx/areas.py): an
// ability without one keeps what it had. It listens to the stages a cast goes through and decides nothing.
public sealed class FxCast : MonoBehaviour
{
    static FxCast live;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin(){if(live)return;var o=new GameObject("Fx casts");DontDestroyOnLoad(o);live=o.AddComponent<FxCast>();}
    void OnEnable(){AbilityCaster.StageEntered+=Stage;AbilityCaster.Ended+=End;}
    void OnDisable(){AbilityCaster.StageEntered-=Stage;AbilityCaster.Ended-=End;}

    // ---- Where on a body a thing belongs. What is on one's own body is brought out in front of one's own eyes, low, where it is
    // seen and hides nothing.
    public static bool Own(Component who,out Transform eye)
    {
        eye=null;var cam=Camera.main;if(!cam || !who)return false;
        eye=cam.transform;var d=eye.position-(who.transform.position+Vector3.up*1.6f);
        return d.sqrMagnitude<.8f && DungeonParty.Local<PlayerAttack>() is PlayerAttack me && me.transform==who.transform;
    }
    public static Vector3 Before(Transform eye,float ahead,float down)=>eye.position+Flat(eye.forward)*ahead+Vector3.down*down;
    public static Vector3 Flat(Vector3 v){v.y=0;return v.sqrMagnitude>.0001f?v.normalized:Vector3.forward;}
    // On the near side of a body, so that the body does not hide it.
    public static Vector3 Near(Vector3 mid,float radius){var cam=Camera.main;if(!cam)return mid;var d=cam.transform.position-mid;return mid+d.normalized*Mathf.Min(radius,d.magnitude*.5f);}
    public static Vector3 At(string where,Component who,float height=1.8f,float radius=.36f)
    {
        var t=who.transform;
        if(where is "feet" or "ground")return t.position+Vector3.up*.05f;
        bool own=Own(who,out var eye);
        if(where=="hand" && who is AbilityCaster a)return a.HandPoint;
        if(where=="blade")return Edge(who,.6f);
        if(where=="front")return own?Before(eye,1.15f,.28f):t.position+Vector3.up*height*.66f+Flat(t.forward)*1.0f;
        if(where is "mouth" or "head")return own?Before(eye,.5f,.22f):t.position+Vector3.up*height*.88f+t.forward*radius*.6f;
        return own?Before(eye,.95f,.42f):Near(t.position+Vector3.up*height*.55f,radius);
    }
    // A point along the drawn weapon, or before the hand that would hold it.
    public static Vector3 Edge(Component who,float along)
    {
        if(who.TryGetComponent<CombatController>(out var o) && o.Weapon && o.Contact!=null && FirstPersonViewModel.OnBlade(o.Contact.Model,Mathf.Lerp(o.Weapon.sweepStart,o.Weapon.sweepEnd,along),out var seen))return seen;
        if(who.TryGetComponent<CombatController>(out var c) && c.Contact!=null && c.Contact.Model && c.Weapon)return c.Contact.Model.TransformPoint(Vector3.up*Mathf.Lerp(c.Weapon.sweepStart,c.Weapon.sweepEnd,along));
        return At("front",who);
    }

    // ---- The stages of a cast
    static readonly Dictionary<AbilityCaster,AbilityDefinition> channels=new();
    static void Stage(AbilityCaster by,AbilityDefinition a,CastStage s)
    {
        if(!Fx.On || !by || a==null)return;
        if(s==CastStage.Executing)   // paid for and sure to happen
        {
            Cast(by,a);
            if(a.duration>0 && a.id is "iron_guard" or "divine_barrier" or "fire_infusion" or "bone_armor" or "counter_stance" or "divine_light")Hold(a.id,by.transform,by.Lasting(a),a.tint);
        }
        else if(s==CastStage.Sustained)channels[by]=a;
        // Those that end somewhere else are seen to arrive.
        else if(s==CastStage.Recovery){channels.Remove(by);if(a.id is "blink" or "shadow_step")Cast(by,a);}
        if(!known.Contains(by))known.Add(by);
    }
    static void Cast(AbilityCaster by,AbilityDefinition a)
    {
        var e=Fx.Get("cast_"+a.id);if(e==null)return;
        var way=Flat(by.transform.forward);
        Fx.Play(e.name,At(e.at,by),a.tint,e.at is "feet" or "ground" or "body"?default:way);
    }
    static void End(AbilityCaster by,AbilityDefinition a,CastEnd end)
    {
        if(!by)return;channels.Remove(by);
        if(a==null || a.category==AbilityCategory.Martial)return;
        if(end==CastEnd.Interrupted)Fx.Play("cast_broken",by.HandPoint,a.tint);
        else if(end is CastEnd.Cancelled or CastEnd.SpawnFailed)Fx.Play("cast_fizzle",by.HandPoint,a.tint);
    }
    public static void Ready(AbilityCaster by,AbilityDefinition a){if(by && a!=null)Fx.Play("charge_ready",by.HandPoint,a.tint);}

    // ---- Where it lands. m: the creature it landed on; none: a wall or the floor.
    public static bool Hit(AbilityDefinition a,Vector3 at,Vector3 way,MonsterBrain m=null)
    {
        if(!Fx.On || a==null)return false;
        // The great ones burst once, where they fall; what each creature takes from them is smaller.
        string id=m==null?a.id:a.id switch{"meteor"=>"fireball","thunderstrike"=>"storm_field","boulder"=>"stone_spear","squall"=>"gale",_=>a.id};
        if(!Fx.Has("hit_"+id))return false;
        float size=1;if(m){at=Near(at,m.Size*.9f);size=Mathf.Clamp(m.data.height/1.7f,.8f,1.7f);}
        return Fx.Play("hit_"+id,at,a.tint,-way*.6f+Vector3.up*.2f,size);
    }
    public static bool Land(AbilityDefinition a,Vector3 at)=>a!=null && a.id is "boulder" or "squall" && Hit(a,at,Vector3.down);
    static float mending;
    // A mend shows itself: the plain sign of health returning (FxBody.Healed) keeps quiet for it.
    public static bool Mending=>Time.time-mending<.05f;
    public static void Quiet()=>mending=Time.time;
    public static bool Mend(Health h,AbilityDefinition a,int given)
    {
        if(!Fx.On || !h)return false;
        return Fx.Play(given>=8?"mend":"mend_small",At("body",h),a.tint);
    }

    // ---- What lasts
    sealed class Held{public string name;public Transform on;public Vector3 at;public Color tint;public float until,radius,since;public Vector2 slab;}
    static readonly List<Held> holds=new();static readonly List<AbilityCaster> known=new();
    public static void Hold(string id,Transform on,float seconds,Color tint)
    {
        if(!Fx.Has("hold_"+id) || !on)return;
        holds.RemoveAll(x=>x.name=="hold_"+id && x.on==on);
        holds.Add(new Held{name="hold_"+id,on=on,tint=tint,since=Time.time,until=Time.time+seconds});
    }
    // A patch of ground, or (slab) a standing wall so wide and so thick.
    public static void Stand(string id,Vector3 at,float radius,float seconds,Color tint,Transform on=null,Vector2 slab=default)
    {
        if(Fx.Has("hold_"+id))holds.Add(new Held{name="hold_"+id,at=at,on=on,radius=radius,tint=tint,until=Time.time+seconds,slab=slab});
    }
    // Called each frame by an area for as long as it stands.
    public static void Area(object who,string id,Vector3 at,float radius,Color tint)
    {
        var e=Fx.Get("hold_"+id);if(e==null || !Fx.On)return;
        for(int n=Fx.Owed(who,e.rate*Mathf.Clamp(radius/3,.6f,1.8f),3);n>0;n--)Spot(e,at,radius,tint);
    }
    static void Spot(Fx.Effect e,Vector3 at,float radius,Color tint)
    {
        float a=Fx.R(0,6.2831853f),d=radius*Mathf.Sqrt(Fx.R01())*.95f;
        Fx.Play(e.name,at+new Vector3(Mathf.Cos(a)*d,.06f+Fx.R(0,e.high),Mathf.Sin(a)*d),tint);
    }
    // Somewhere on the outside of a standing body.
    public static Vector3 Skin(Component who,float height,float radius,float low=.2f,float high=.9f)
    {
        if(Own(who,out var eye))
        {
            // One's own: at the sides of the view and below it, never before the crosshair.
            float side=Fx.R01()<.5f?-1:1;
            return eye.position+Flat(eye.forward)*Fx.R(.7f,1.0f)+Vector3.Cross(Vector3.up,Flat(eye.forward))*(side*Fx.R(.32f,.75f))+Vector3.down*Fx.R(.15f,.6f);
        }
        float a=Fx.R(0,6.2831853f);return who.transform.position+new Vector3(Mathf.Cos(a)*radius,height*Fx.R(low,high),Mathf.Sin(a)*radius);
    }
    void Update()
    {
        if(!Fx.On){holds.Clear();return;}
        for(int i=holds.Count-1;i>=0;i--)
        {
            var h=holds[i];
            bool gone=Time.time>h.until || h.radius<=0 && !h.on || h.slab.x>0 && !h.on;
            // A shell that has taken all it could take is gone before its time.
            if(!gone && h.on && h.name is "hold_divine_barrier" or "hold_bone_armor" or "hold_guardian_spirit" && Time.time>h.since+.3f && h.on.TryGetComponent<CombatController>(out var c) && c.Barrier<=0)gone=true;
            if(gone){holds.RemoveAt(i);Fx.Forget(h);continue;}
            var e=Fx.Get(h.name);if(e==null)continue;
            for(int n=Fx.Owed(h,h.radius>0?e.rate*Mathf.Clamp(h.radius/3,.6f,1.8f):e.rate,3);n>0;n--)
            {
                if(h.slab.x>0)Fx.Play(e.name,h.on.position+h.on.right*Fx.R(-h.slab.x,h.slab.x)+h.on.forward*(Fx.R01()<.5f?-h.slab.y:h.slab.y)+Vector3.up*Fx.R(-1.1f,1.1f),h.tint);
                else if(h.radius>0)Spot(e,h.at,h.radius,h.tint);
                else if(e.at=="blade")Fx.Play(e.name,Edge(h.on,Fx.R(.1f,1)),h.tint);
                else if(e.at=="feet")Fx.Play(e.name,h.on.position+Vector3.up*.05f,h.tint);
                else Fx.Play(e.name,Skin(h.on,1.8f,.42f),h.tint);
            }
        }
        foreach(var kv in channels)
        {
            if(!kv.Key)continue;
            var e=Fx.Get("cast_channel");if(e==null)break;
            for(int n=Fx.Owed(kv.Key,e.rate);n>0;n--)Fx.Play(e.name,kv.Key.HandPoint,kv.Value.tint);
        }
        // The mark a recall was set at, and the wraith that was called.
        for(int i=known.Count-1;i>=0;i--)
        {
            var k=known[i];if(!k){known.RemoveAt(i);continue;}
            if(k.RecallMark is Vector3 mark)Area(known,"recall",mark,.3f,new Color(.85f,.8f,1));
            if(k.Wraith){var e=Fx.Get("hold_summon_wraith");if(e!=null)for(int n=Fx.Owed(k.Wraith,e.rate);n>0;n--)Fx.Play(e.name,k.Wraith.transform.position+Vector3.down*Fx.R(.1f,.6f),new Color(.45f,.95f,.7f));}
        }
    }
}
