using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

// Phase II of the Sovereign leaves things in the hall that outlive the swing that made them: crescents in flight,
// spectral swords, rings of light, knight echoes and eruptions. Each is a short-lived object that marks where it
// will hurt before it does, hurts each player at most once per strike, and then goes away. None are creatures:
// they have no health and cannot be targeted. Damage is decided on the host only.
public abstract class RoyalHazard : MonoBehaviour
{
    public static readonly List<RoyalHazard> Live=new();
    public static int Count=>Live.Count;
    // Hazards that occupy ground (blades, echoes, eruptions). Crescents and rings are passing waves.
    public virtual bool Occupies=>true;
    protected KistaSovereign king;
    protected MonsterStrike strike;
    protected float born;
    protected float Age=>Time.time-born;
    readonly HashSet<Health> struck=new();
    public int Hits {get;private set;}
    protected virtual void OnEnable()=>Live.Add(this);
    protected virtual void OnDisable()=>Live.Remove(this);
    protected void Bind(KistaSovereign by,MonsterStrike s){king=by;strike=s;born=Time.time;}
    public static IEnumerable<Health> Party()
    {
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
            if(p.enabled && p.TryGetComponent<Health>(out var h) && !h.IsDead)yield return h;
    }
    protected static bool Host=>!DungeonParty.Guest;
    // Guests draw what the host spawns; only the host's copies can hurt anyone.
    static string F(float v)=>v.ToString("0.###",CultureInfo.InvariantCulture);
    public static void Share(string kind,string id,Vector3 p,params float[] v)
    {
        if(!DungeonParty.Host)return;
        DungeonParty.Spectacle(kind+";"+id+";"+F(p.x)+";"+F(p.y)+";"+F(p.z)+(v.Length>0?";"+string.Join(";",v.Select(F)):""));
    }
    // The encounter is over: nothing left in the hall may hurt anyone.
    public static void ClearAll()
    {
        foreach(var h in Live.ToArray())if(h)Destroy(h.gameObject);
        Live.Clear();
        if(DungeonParty.Host)DungeonParty.Spectacle("clear;;0;0;0");
    }
    public static int Replayed {get;private set;}
    public static void Replay(string spec)
    {
        var s=spec.Split(';');
        float G(int i)=>i<s.Length?float.Parse(s[i],CultureInfo.InvariantCulture):0;
        var p=new Vector3(G(2),G(3),G(4));
        var def=Resources.Load<MonsterDefinition>("Kista/Regent");
        var strike=def?System.Array.Find(def.attacks,a=>a.id==s[1]):null;
        Replayed++;
        switch(s[0])
        {
            case "crescent":if(strike!=null)AzureCrescent.Fire(null,strike,p,new Vector3(G(5),0,G(6)),G(7),G(8));break;
            case "blade":if(strike!=null)FallenBlade.Drop(null,strike,p,G(5),G(6));break;
            case "ring":if(strike!=null)CoronationRing.Release(null,strike,p,G(5),G(6),G(7));break;
            case "echo":if(strike!=null)KnightEcho.Summon(null,strike,def,p,new Vector3(G(5),G(6),G(7)),G(8));break;
            case "erupt":if(strike!=null)ThroneEruption.Mark(null,strike,p,G(5));break;
            case "descent":Destroy(RoyalMark.Descent(p,G(5),G(6),p.y),G(7));break;
            case "fracture":Destroy(RoyalMark.Fracture(p,new Vector3(G(5),0,G(6)),G(7),G(8),out _),G(9));break;
            case "surge":KistaWorld.RoyalSurge=G(5);break;
            case "clear":foreach(var h in Live.ToArray())if(h)Destroy(h.gameObject);Live.Clear();break;
        }
    }
    // One hit per player per hazard. Evasion, guards and armour are the target's own business.
    protected bool Hurt(Health h,Vector3 at,Vector3 travel)
    {
        if(!Host || !h || h.IsDead || !struck.Add(h) || !king)return false;
        Hits++;
        h.ReceiveHit(new CombatImpact(king.transform,at,strike.id,"Sovereign",strike.damage,strike.stagger,strike.push,strike,travel));
        return true;
    }
    protected void Forget(Health h)=>struck.Remove(h);
    static Material azure,spectral,stone,floor;
    protected static Material Ink(Color c,ref Material slot)
    {
        if(slot)return slot;
        var source=Resources.Load<Material>("ExpeditionUnlit");
        slot=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        slot.color=c;
        return slot;
    }
    protected static Material Azure=>Ink(new Color(.35f,.75f,1)*2.2f,ref azure);
    // Echo knights and their marks are a paler, greener light than the king's own azure.
    protected static Material Spectral=>Ink(new Color(.45f,.95f,.75f),ref spectral);
    // Floor marks: azure, but dim enough to read as light on stone rather than a white hole.
    protected static Material Floor=>Ink(new Color(.2f,.5f,1)*1.1f,ref floor);
    protected static Material Stone=>Ink(new Color(.42f,.4f,.38f),ref stone);
    protected static Transform Piece(Transform parent,PrimitiveType shape,Material m,Vector3 scale,Vector3 local,Quaternion turn=default)
    {
        var g=GameObject.CreatePrimitive(shape);
        DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent,false);
        g.transform.localPosition=local;g.transform.localScale=scale;
        g.transform.localRotation=turn==default?Quaternion.identity:turn;
        var r=g.GetComponent<Renderer>();r.sharedMaterial=m;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }
    protected static LineRenderer Arc(Transform parent,float radius,float width,Material m,float from=0,float sweep=360)
    {
        var host=new GameObject("Arc");host.transform.SetParent(parent,false);
        var line=host.AddComponent<LineRenderer>();
        int n=Mathf.Max(8,Mathf.CeilToInt(sweep/7.5f));
        line.loop=sweep>=360;line.useWorldSpace=false;line.widthMultiplier=width;line.positionCount=n;
        line.sharedMaterial=m;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        for(int i=0;i<n;i++)
        {
            float a=(from+sweep*i/(line.loop?n:n-1))*Mathf.Deg2Rad;
            line.SetPosition(i,new(Mathf.Sin(a)*radius,0,Mathf.Cos(a)*radius));
        }
        return line;
    }
    protected static Vector3 Flat(Vector3 v)=>Vector3.ProjectOnPlane(v,Vector3.up);
    protected static bool Grounded(Health h)
    {
        var motor=h.GetComponent<StarterAssets.FirstPersonController>();
        return !motor || motor.Grounded;
    }
}

// Azure Judgment: a crescent of light that travels in a straight line and stops at walls. High crescents pass
// over a crouch or under a jump is no help; low ones are jumped; the rising diagonal is guarded or dodged.
public sealed class AzureCrescent:RoyalHazard
{
    public override bool Occupies=>false;
    Vector3 heading;float height,speed=13,travelled,range,roll;
    public static AzureCrescent Fire(KistaSovereign by,MonsterStrike s,Vector3 origin,Vector3 dir,float height,float roll)
    {
        var go=new GameObject("Crescent "+s.id);
        var c=go.AddComponent<AzureCrescent>();
        c.Bind(by,s);
        c.heading=Flat(dir).normalized;c.height=height;c.roll=roll;c.range=s.reach;
        Share("crescent",s.id,origin,c.heading.x,c.heading.z,height,roll);
        go.transform.SetPositionAndRotation(new(origin.x,origin.y+height,origin.z),Quaternion.LookRotation(c.heading)*Quaternion.Euler(0,0,roll));
        // The crescent is a shallow arc of light as wide as the strike's reach to either side.
        var arc=Arc(go.transform,s.radius*1.6f,.22f,Azure,-60,120);
        arc.transform.localPosition=Vector3.back*s.radius*1.25f;
        var glow=go.AddComponent<Light>();glow.type=LightType.Point;glow.color=new(.35f,.7f,1);glow.range=4;glow.intensity=2.5f;glow.shadows=LightShadows.None;
        return c;
    }
    void Update()
    {
        float step=speed*Time.deltaTime;
        var from=transform.position;
        if(Physics.Raycast(from,heading,out var wall,step+.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
           !wall.collider.GetComponentInParent<Health>() && !wall.collider.GetComponentInParent<CharacterController>())
        {
            HuntCue.Burst(wall.point,new(.4f,.75f,1),10,wall.normal);SpellVisual.Burst(wall.point+wall.normal*.05f,new Color(.4f,.75f,1),1.1f,.4f,wall.normal);
            Destroy(gameObject);return;
        }
        transform.position+=heading*step;travelled+=step;
        // The crescent's own box: wide across, thin along the travel, tilted by its roll.
        var half=new Vector3(strike.radius,.35f,step*.5f+.3f);
        foreach(var h in Party())
        {
            var local=Quaternion.Inverse(transform.rotation)*(h.transform.position+Vector3.up*.9f-(from+heading*step*.5f));
            // Bodies are a capsule about .9 m above their feet, 1.8 m tall: widen the box by that.
            if(Mathf.Abs(local.x)<half.x+.3f && Mathf.Abs(local.y)<half.y+.9f && Mathf.Abs(local.z)<half.z+.3f)
            {
                if(strike.id=="WaveLow" && !Grounded(h))continue;
                Hurt(h,h.transform.position+Vector3.up,heading);
            }
        }
        if(travelled>=range)Destroy(gameObject);
    }
}

// Blades of the Fallen: a spectral sword hangs over a marked circle, drops after a delay, and stays planted as a
// smaller hazard for a while.
public sealed class FallenBlade:RoyalHazard
{
    float delay,linger;Transform sword;float lift=4.2f;bool landed;float tick;
    public bool Landed=>landed;
    public static FallenBlade Drop(KistaSovereign by,MonsterStrike s,Vector3 at,float delay,float linger)
    {
        var go=new GameObject("Fallen blade");go.transform.position=at;
        var b=go.AddComponent<FallenBlade>();b.Bind(by,s);b.delay=delay;b.linger=linger;
        Share("blade",s.id,at,delay,linger);
        Piece(go.transform,PrimitiveType.Cylinder,Floor,new(s.reach*2,.005f,s.reach*2),Vector3.up*.04f);
        Arc(go.transform,s.reach,.08f,Azure).transform.localPosition=Vector3.up*.05f;
        b.sword=new GameObject("Spectral sword").transform;b.sword.SetParent(go.transform,false);
        // Spec 139: shaped as a sword at a glance from the far side of the hall: a broad blade with a point, a wide guard,
        // grip and pommel, and its own light on the floor below it. (It was a 12 cm bar that read as a shaft of light.)
        Piece(b.sword,PrimitiveType.Cube,Azure,new(.32f,2f,.1f),Vector3.up*1.35f);
        Piece(b.sword,PrimitiveType.Cube,Azure,new(.226f,.226f,.1f),Vector3.up*.35f,Quaternion.Euler(0,0,45));
        Piece(b.sword,PrimitiveType.Cube,Azure,new(1f,.13f,.14f),Vector3.up*2.42f);
        Piece(b.sword,PrimitiveType.Cube,Azure,new(.1f,.45f,.1f),Vector3.up*2.7f);
        Piece(b.sword,PrimitiveType.Sphere,Azure,new(.18f,.18f,.18f),Vector3.up*2.98f);
        var glow=new GameObject("Blade light").AddComponent<Light>();glow.transform.SetParent(b.sword,false);glow.transform.localPosition=Vector3.up*1.2f;
        glow.type=LightType.Point;glow.color=new Color(.4f,.75f,1);glow.range=3.5f;glow.intensity=2.5f;glow.shadows=LightShadows.None;
        b.sword.localPosition=Vector3.up*b.lift;
        return b;
    }
    void Update()
    {
        if(!landed)
        {
            float fall=Mathf.Clamp01((Age-delay+.18f)/.18f);
            sword.localPosition=Vector3.up*(lift*(1-fall*fall)+(fall>=1?-.2f:0));
            sword.localRotation=Quaternion.Euler(0,30+Age*35,0);
            if(Age<delay)return;
            landed=true;
            AudioCuePlayer.Play("Break",transform.position,Bus.Attacks,.8f);
            HuntCue.Burst(transform.position+Vector3.up*.2f,new(.4f,.75f,1),12,Vector3.up);SpellVisual.Burst(transform.position+Vector3.up*.05f,new Color(.4f,.75f,1),1.3f,.45f,Vector3.up);
            foreach(var h in Party())
                if(Flat(h.transform.position-transform.position).magnitude<strike.reach && Mathf.Abs(h.transform.position.y-transform.position.y)<2)
                    Hurt(h,h.transform.position+Vector3.up,Vector3.down);
            return;
        }
        // Planted: touching the blade itself stings, every 0.6 s, for as long as it lingers.
        if(Time.time>=tick)
        {
            tick=Time.time+.6f;
            foreach(var h in Party())
            {
                Forget(h);
                if(Flat(h.transform.position-transform.position).magnitude<.75f && Host)
                    h.ReceiveHit(new CombatImpact(king?king.transform:transform,h.transform.position+Vector3.up,"Blades","Sovereign",5,0,1.5f,strike,Vector3.zero));
            }
        }
        if(Age>=delay+linger)Destroy(gameObject);
    }
}

// The Final Coronation: one expanding ring of light with a gap in it. Step through the gap, jump it, or dodge through.
public sealed class CoronationRing:RoyalHazard
{
    public override bool Occupies=>false;
    float delay,radius,speed=6.5f,gapAt,gapWidth;LineRenderer line;Vector3 center;
    public float Radius=>radius;
    public float GapAt=>gapAt;
    public float GapWidth=>gapWidth;
    public bool Released=>Age>=delay;
    public static CoronationRing Release(KistaSovereign by,MonsterStrike s,Vector3 center,float delay,float gapAt,float gapWidth)
    {
        var go=new GameObject("Coronation ring");go.transform.position=center+Vector3.up*.35f;
        var r=go.AddComponent<CoronationRing>();r.Bind(by,s);r.delay=delay;r.center=center;r.gapAt=gapAt;r.gapWidth=gapWidth;r.radius=.6f;
        Share("ring",s.id,center,delay,gapAt,gapWidth);
        return r;
    }
    void Draw()
    {
        if(line)Destroy(line.gameObject);
        line=Arc(transform,radius,strike.radius,Azure,gapAt+gapWidth*.5f,360-gapWidth);
    }
    public bool InGap(Vector3 point)
    {
        var d=Flat(point-center);
        float angle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        return Mathf.Abs(Mathf.DeltaAngle(angle,gapAt))<gapWidth*.5f;
    }
    void Update()
    {
        if(Age<delay)
        {
            if(!line){radius=.6f;Draw();}
            return;
        }
        float before=radius;
        radius+=speed*Time.deltaTime;
        Draw();
        foreach(var h in Party())
        {
            float d=Flat(h.transform.position-center).magnitude;
            // Crossed by the ring's band this frame, on the ground, and not standing in the gap.
            // It hurts as its line passes the body (about .3 m either side), once: short enough for a dodge's
            // protection to cover, and never wider than what is drawn.
            if(d>before-.3f && d<=radius+.3f && Grounded(h) && !InGap(h.transform.position)
               && Mathf.Abs(h.transform.position.y-center.y)<1.6f)
                Hurt(h,h.transform.position+Vector3.up,Flat(h.transform.position-center).normalized);
        }
        // A wall stops nothing visible here, but the ring ends at the edge of the throne hall.
        if(radius>=strike.reach)Destroy(gameObject);
    }
}

// Echoes of Kista: a pale knight that appears, marks a straight cut toward where the player stood, makes it, and fades.
public sealed class KnightEcho:RoyalHazard
{
    float delay;Vector3 heading;Transform strip;MonsterMotion motion;bool cut;GameObject body;
    public bool Struck=>cut;
    public Vector3 Heading=>heading;
    public static KnightEcho Summon(KistaSovereign by,MonsterStrike s,MonsterDefinition look,Vector3 at,Vector3 toward,float delay)
    {
        var go=new GameObject("Echo of Kista");
        var e=go.AddComponent<KnightEcho>();e.Bind(by,s);e.delay=delay;
        Share("echo",s.id,at,toward.x,toward.y,toward.z,delay);
        e.heading=Flat(toward-at).normalized;
        if(e.heading.sqrMagnitude<.01f)e.heading=Vector3.forward;
        go.transform.SetPositionAndRotation(at,Quaternion.LookRotation(e.heading));
        e.body=Instantiate(look.prefab,go.transform,false);
        e.body.transform.localScale=Vector3.one*.62f;
        foreach(var r in e.body.GetComponentsInChildren<Renderer>()){r.sharedMaterials=Enumerable.Repeat(Spectral,Mathf.Max(1,r.sharedMaterials.Length)).ToArray();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        foreach(var c in e.body.GetComponentsInChildren<Collider>())Destroy(c);
        e.motion=new MonsterMotion(e.body,look);
        var mark=new GameObject("Echo mark").transform;mark.SetParent(go.transform,false);
        e.strip=Piece(mark,PrimitiveType.Cube,Spectral,new(s.radius*2,.005f,s.reach),new(0,.04f,s.reach*.5f));
        HuntCue.Burst(at+Vector3.up,new(.6f,1,.85f),10);SpellVisual.Pillar(at,new Color(.6f,1,.85f),.6f,2.6f,.8f);
        AudioCuePlayer.Play("Arise",at,Bus.Attacks,.5f);
        return e;
    }
    void Update()
    {
        float swing=Mathf.Clamp01((Age-(delay-.75f))/1.3f);
        motion.Play("Reap",.2f+.6f*swing);
        if(!cut && Age>=delay)
        {
            cut=true;
            AudioCuePlayer.Play("Sweep",transform.position,Bus.Attacks,.6f);
            foreach(var h in Party())
            {
                var local=Quaternion.Inverse(transform.rotation)*(h.transform.position-transform.position);
                if(local.z>-.4f && local.z<strike.reach && Mathf.Abs(local.x)<strike.radius+.35f && Mathf.Abs(local.y)<2)
                    Hurt(h,h.transform.position+Vector3.up,heading);
            }
            if(strip)strip.localScale=new(strike.radius*.6f,.04f,strike.reach);
        }
        if(Age>=delay+.9f)Destroy(gameObject);
    }
}

// Shattered Throne: a marked patch of floor that erupts in shards of stone and light. Shards have no colliders,
// so the floor is never closed off.
public sealed class ThroneEruption:RoyalHazard
{
    float delay;bool burst;readonly List<Transform> shards=new();
    public bool Erupted=>burst;
    public static ThroneEruption Mark(KistaSovereign by,MonsterStrike s,Vector3 at,float delay)
    {
        var go=new GameObject("Throne eruption");go.transform.position=at;
        var e=go.AddComponent<ThroneEruption>();e.Bind(by,s);e.delay=delay;
        Share("erupt",s.id,at,delay);
        Piece(go.transform,PrimitiveType.Cylinder,Stone,new(s.reach*2,.006f,s.reach*2),Vector3.up*.03f);
        Arc(go.transform,s.reach,.1f,Azure).transform.localPosition=Vector3.up*.05f;
        for(int i=0;i<4;i++)
        {
            float a=i*90+25;
            Piece(go.transform,PrimitiveType.Cube,Azure,new(.06f,.01f,s.reach*.9f),new(0,.06f,0),Quaternion.Euler(0,a,0));
        }
        return e;
    }
    void Update()
    {
        if(!burst && Age>=delay)
        {
            burst=true;
            AudioCuePlayer.Play("Break",transform.position,Bus.Attacks,.85f);
            HuntCue.Burst(transform.position+Vector3.up*.3f,new(.55f,.52f,.48f),18,Vector3.up);
            HuntCue.Burst(transform.position+Vector3.up*.5f,new(.4f,.75f,1),8,Vector3.up);
            SpellVisual.Nova(transform.position+Vector3.up*.02f,new Color(.66f,.62f,.56f),2.6f,.8f);SpellVisual.Pillar(transform.position,new Color(.4f,.75f,1),.7f,3.4f,.7f);
            for(int i=0;i<6;i++)
            {
                float a=i*60+Random.Range(-15f,15f);
                var shard=Piece(transform,PrimitiveType.Cube,i%2==0?Stone:Azure,new(.35f,1.3f,.35f),
                    Quaternion.Euler(0,a,0)*Vector3.forward*Random.Range(.3f,strike.reach*.8f),Quaternion.Euler(Random.Range(-25f,25f),a,Random.Range(-25f,25f)));
                shards.Add(shard);
            }
            foreach(var h in Party())
                if(Flat(h.transform.position-transform.position).magnitude<strike.reach && Mathf.Abs(h.transform.position.y-transform.position.y)<2)
                    Hurt(h,h.transform.position+Vector3.up,Vector3.up);
        }
        if(burst)
        {
            // Shards punch up, hold, then sink back into the floor.
            float t=Age-delay;
            float rise=t<.15f?t/.15f:t<1.1f?1:Mathf.Max(0,1-(t-1.1f)/.5f);
            foreach(var s in shards)if(s)s.localPosition=new(s.localPosition.x,-.7f+1.2f*rise,s.localPosition.z);
            if(t>1.7f)Destroy(gameObject);
        }
    }
}
