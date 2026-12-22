using System.Collections.Generic;
using UnityEngine;

// What a spell is made of. The spell shells (SpellVisual) give a cast its shape; this gives it matter: a fireball bursts into
// flame, soot and embers and leaves a scorch, frost throws shards and freezes the floor, a storm spits, the dead leave a vapour.
// The school is read from the colour the ability already has, so every ability and every boss that draws a shell has it.
public static class FxMagic
{
    public static string School(Color c)
    {
        Color.RGBToHSV(c,out float h,out float s,out float v);
        if(v<.40f && s<.45f)return "earth";
        if(s<.24f && (h<.2f || h>.95f))return v<.8f?"earth":"force";
        if(s<.30f && v<.75f)return "shadow";
        if(h<.075f || h>.95f)return s>.6f?"fire":"force";
        if(h<.20f)return s<.5f?"holy":"force";
        if(h<.50f)return "death";
        if(h<.575f)return s<.5f?"frost":"royal";
        if(h<.63f)return s<.36f?"storm":"royal";
        if(h<.70f)return "arcane";
        return s<.35f?"arcane":"grave";
    }
    static string Standing(string school)=>school switch{"fire"=>"zone_fire","frost"=>"zone_frost","storm"=>"zone_storm","holy"=>"zone_holy","grave"=>"zone_grave","shadow"=>"zone_shadow","earth"=>"step","force"=>"zone_magic",_=>"zone_magic"};

    public static void Burst(Vector3 at,Color tint,float radius,Vector3? normal=null)
    {
        if(!Fx.On)return;
        string s=School(tint);var n=normal??Vector3.up;
        if(s=="earth"){Fx.Play("dust",at,Color.Lerp(tint,new Color(.6f,.56f,.5f),.6f),n,Mathf.Clamp(radius,.6f,2));return;}
        Fx.Play("burst_"+s,at,tint,n*.35f,Mathf.Clamp(radius/1.7f,.32f,1.7f),Mathf.Clamp(radius/2,.4f,1.5f));
        if(radius<.8f)return;
        if(s=="fire")FxMarks.Under(at,FxMarks.Kind.Scorch,radius*1.1f,26,new Color(1,.34f,.07f)*3);
        else if(s=="frost")FxMarks.Under(at,FxMarks.Kind.Frost,radius*1.2f,14,tint*.35f);
        else if(s=="storm" || s=="royal")FxMarks.Under(at,FxMarks.Kind.Scorch,radius*.8f,18,tint*2.2f);
        else if(s=="grave")FxMarks.Under(at,FxMarks.Kind.Crack,radius*1.1f,20,tint*1.2f);
    }
    // Something runs out along the ground.
    public static void Wave(Vector3 at,Color tint,float radius)
    {
        if(!Fx.On)return;
        string s=School(tint);float k=Mathf.Clamp(radius/2.4f,.5f,2.6f);
        Fx.Play(s=="earth"?"slam":"land",at+Vector3.up*.08f,s=="earth"?new Color(.62f,.57f,.5f):Color.Lerp(new Color(.6f,.56f,.5f),tint,.25f),default,k,Mathf.Clamp(k,.6f,1.6f));
        if(s=="earth"){if(radius>1.6f)FxMarks.Under(at,FxMarks.Kind.Crack,Mathf.Min(radius*.8f,4),40,Color.black);return;}
        int n=Mathf.Clamp(Mathf.RoundToInt(radius*3),6,18);string name=s=="fire"?"tail_fire":s=="frost"?"tail_frost":"tail_magic";
        for(int i=0;i<n;i++){float a=(i+Fx.R01())/n*6.2831853f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Fx.Play(name,at+d*(radius*Fx.R(.55f,.95f))+Vector3.up*.12f,tint,d*2,1.1f);}
    }
    // Cold or stone breaking out of the floor all round.
    public static void Nova(Vector3 at,Color tint,float radius)
    {
        if(!Fx.On)return;
        string s=School(tint);
        if(s=="earth"){Fx.Play("slam",at+Vector3.up*.1f,new Color(.62f,.57f,.5f),default,Mathf.Clamp(radius/2.6f,.6f,2),1.3f);FxMarks.Under(at,FxMarks.Kind.Crack,Mathf.Min(radius*.95f,4.5f),45,Color.black);return;}
        int n=Mathf.Clamp(Mathf.RoundToInt(radius*2),5,10);
        for(int i=0;i<n;i++){float a=(i+Fx.R(-.3f,.3f))/n*6.2831853f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Fx.Play("burst_"+s,at+d*(radius*.62f)+Vector3.up*.25f,tint,d*.8f,.55f,.45f);}
        if(s=="frost")for(int i=0;i<n*3;i++){float a=(i+Fx.R(-.4f,.4f))/(n*3)*6.2831853f,d=radius*Fx.R(.42f,.92f);Fx.Play("spike",at+new Vector3(Mathf.Cos(a)*d,.02f,Mathf.Sin(a)*d),tint,default,Fx.R(.6f,1.25f));}
        FxMarks.Under(at,s=="frost"?FxMarks.Kind.Frost:FxMarks.Kind.Scorch,radius*1.02f,s=="frost"?16:20,tint*(s=="frost"?.35f:2));
    }
    public static void Pillar(Vector3 at,Color tint,float radius,float height)
    {
        if(!Fx.On)return;
        string s=School(tint);
        if(s is "earth" or "force"){Fx.Play("dust",at+Vector3.up*.15f,new Color(.62f,.57f,.5f),Vector3.up*1.6f,Mathf.Clamp(radius*2.4f,.7f,1.8f),1.2f);return;}
        int n=Mathf.Clamp(Mathf.RoundToInt(height*7),8,34);string name=Standing(s);
        for(int i=0;i<n;i++){float a=Fx.R(0,6.28f);Fx.Play(name,at+new Vector3(Mathf.Cos(a)*radius*Fx.R(.3f,1),height*(i+.5f)/n*.8f,Mathf.Sin(a)*radius*Fx.R(.3f,1)),tint,default,.8f);}
    }
    // Ground that is held: called each frame by the zone for as long as it stands.
    public static void Stand(object who,Vector3 at,Color tint,float radius)
    {
        if(!Fx.On)return;
        string s=School(tint);float rate=Mathf.Clamp(radius*radius*(s=="fire"?1.5f:s=="shadow"?2.4f:1.8f),3,s=="storm"?9:26);
        for(int n=Fx.Owed(who,rate);n>0;n--)
        {
            float a=Fx.R(0,6.2831853f),d=radius*Mathf.Sqrt(Fx.R01())*.95f;
            Fx.Play(Standing(s),at+new Vector3(Mathf.Cos(a)*d,s=="shadow"?Fx.R(.3f,1.7f):s=="fire"?.25f:.06f,Mathf.Sin(a)*d),s=="earth"?new Color(.6f,.56f,.5f):tint);
        }
    }
    // Drawn in toward the hand while a cast gathers.
    public static void Gather(object who,Vector3 at,Color tint){if(Fx.On)for(int n=Fx.Owed(who,16);n>0;n--)Fx.Play("gather",at,tint);}
    // One piece of tail for each step flown, however fast it flies.
    public static void Tail(Vector3 from,Vector3 to,Color tint,float width,ref float carried,string id=null)
    {
        if(!Fx.On)return;
        string s=School(tint);// A missile with a tail of its own (areas.py) has that; the rest have their school's.
        string name=id!=null && Fx.Has("tail_"+id)?"tail_"+id:s=="fire"?"tail_fire":s=="frost"?"tail_frost":"tail_magic";
        const float step=.24f;float len=Vector3.Distance(from,to),along=step-carried;
        for(int guard=0;along<=len && guard<8;guard++,along+=step)Fx.Play(name,Vector3.Lerp(from,to,along/Mathf.Max(.0001f,len)),tint,default,width);
        carried=Mathf.Repeat(carried+len,step);
    }
    static readonly Dictionary<string,Material> ribbons=new();
    // tile: how often the pattern repeats along it.
    public static Material Ribbon(string key,Vector4 tile,float gain,float core,float tear,float edge=0,float add=.9f)
    {
        if(ribbons.TryGetValue(key,out var m) && m)return m;
        var shader=Resources.Load<Shader>("Fx/FxRibbon");
        if(!shader || !shader.isSupported)return null;
        m=new Material(shader){name="Fx ribbon "+key,hideFlags=HideFlags.DontSave};
        m.SetTexture("_Masks",Resources.Load<Texture2D>("Vfx/VfxMasks"));m.SetVector("_Tile",tile);
        m.SetFloat("_Gain",gain);m.SetFloat("_Core",core);m.SetFloat("_Tear",tear);m.SetFloat("_Edge",edge);m.SetFloat("_Add",add);
        return ribbons[key]=m;
    }
    // The band behind a missile: hot at the head, torn away at its end.
    public static void Dress(TrailRenderer trail,Color tint,bool heavy)
    {
        if(!Fx.On)return;
        var ink=Ribbon("tail",new Vector4(1.4f,.5f,-2.2f,0),2.6f,.5f,1.1f);if(!ink)return;
        trail.sharedMaterial=ink;trail.time=heavy?.30f:.24f;trail.startWidth=heavy?.34f:.20f;trail.endWidth=heavy?.10f:.04f;
        trail.applyActiveColorSpace=true;trail.minVertexDistance=.06f;trail.numCapVertices=2;trail.textureMode=LineTextureMode.Stretch;
        var from=tint;from.a=.95f;var to=SpellVisual.Contrast(tint);to.a=0;trail.startColor=from;trail.endColor=to;
    }
}

// A line of power between points. A storm's jumps and forks and is never the same for two frames running; anything else that is
// drawn from one body to another (a life drained, a weight lifted) sways like a thread and carries motes along it.
public sealed class FxBolt : MonoBehaviour
{
    LineRenderer[] lines;Vector3[] at;Color tint;float born,life,next;bool storm;float width;
    public static bool Strike(IList<Vector3> points,Color tint,float seconds,float width=.10f)
    {
        if(!Fx.On || points==null || points.Count<2)return false;
        var ink=FxMagic.Ribbon("bolt",new Vector4(3,.4f,-5,0),3.4f,.62f,.45f,0,1);if(!ink)return false;
        var b=new GameObject("Bolt").AddComponent<FxBolt>();
        b.storm=FxMagic.School(tint)=="storm" || seconds<.2f && FxMagic.School(tint) is "arcane" or "royal";
        b.at=new Vector3[points.Count];for(int i=0;i<b.at.Length;i++)b.at[i]=points[i];
        b.tint=tint;b.born=Time.time;b.life=Mathf.Max(b.storm?.26f:.4f,seconds);b.width=width;
        b.lines=new LineRenderer[b.storm?4:2];
        for(int i=0;i<b.lines.Length;i++)
        {
            var o=new GameObject("Thread");o.transform.SetParent(b.transform,false);
            var l=b.lines[i]=o.AddComponent<LineRenderer>();l.sharedMaterial=ink;l.useWorldSpace=true;l.applyActiveColorSpace=true;l.numCornerVertices=0;l.numCapVertices=1;
            l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;l.textureMode=LineTextureMode.Stretch;
        }
        for(int i=1;i<b.at.Length;i++)
            if(b.storm)Fx.Play("burst_storm",b.at[i],tint,default,.42f,.5f);
            else for(int k=0;k<8;k++)Fx.Play("tail_magic",Vector3.Lerp(b.at[i-1],b.at[i],(k+Fx.R01())/8),tint,(b.at[i]-b.at[i-1]).normalized*1.5f);
        b.Draw();return true;
    }
    static readonly List<Vector3> path=new();static readonly Vector2[] bend=new Vector2[33];
    // A line this near the eye would be a plank across the view: it is as thick as it looks, not as it is.
    static float Thin(Vector3 at){var cam=Camera.main;return cam?Mathf.Clamp(Vector3.Distance(cam.transform.position,at)/3.2f,.10f,1.5f):1;}
    void Draw()
    {
        float t=(Time.time-born)/life;
        for(int k=0;k<lines.Length;k++)
        {
            path.Clear();bool fork=storm && k>=2;int from=0,to=at.Length-1;
            if(fork){from=Mathf.Min(to-1,(int)(Fx.R01()*to));to=from+1;}
            Vector3 aim=default;if(fork){var a=Vector3.Lerp(at[from],at[to],Fx.R(.2f,.6f));aim=a;}
            for(int i=from;i<to;i++)
            {
                Vector3 a=fork?aim:at[i],b=fork?aim+((at[to]-at[from]).normalized+Fx.Any()*.8f)*Vector3.Distance(at[from],at[to])*Fx.R(.15f,.32f):at[i+1];
                float len=Vector3.Distance(a,b);int n=storm?len>3?32:len>1.2f?16:8:Mathf.Clamp(Mathf.CeilToInt(len/.12f),6,40);
                var side=Vector3.Cross(b-a,Vector3.up);side=side.sqrMagnitude<.001f?Vector3.right:side.normalized;var up=Vector3.Cross(side,(b-a).normalized);
                float wild=Mathf.Min(.42f,len*.10f)*(k==1?1.5f:1);
                // Broken in the middle, and each half again: large bends with small ones on them, and both ends where they belong.
                if(storm){System.Array.Clear(bend,0,bend.Length);float by=wild;for(int s2=n;s2>1;s2/=2,by*=.56f)for(int j=s2/2;j<n;j+=s2)bend[j]=(bend[j-s2/2]+bend[j+s2/2])*.5f+new Vector2(Fx.R(-1,1),Fx.R(-1,1))*by;}
                for(int j=0;j<n;j++)
                {
                    float s=j/(float)n,hold=Mathf.Sin(s*Mathf.PI),x,y;
                    if(storm){x=bend[j].x;y=bend[j].y;}
                    else{x=Mathf.Sin(s*7+Time.time*9+k*2.4f)*.10f;y=Mathf.Cos(s*5-Time.time*7+k*1.7f)*.10f-hold*len*.03f;}
                    path.Add(Vector3.Lerp(a,b,s)+(side*x+up*y)*(storm?1:Mathf.Min(1,hold*2.2f)));
                }
                if(i==to-1)path.Add(b);
            }
            var l=lines[k];l.positionCount=path.Count;for(int j=0;j<path.Count;j++)l.SetPosition(j,path[j]);
            float w=width*(k==0?1.6f:k==1?.8f:.55f)*(1-t*.6f)*(storm?Fx.R(.7f,1.25f):1);l.startWidth=w*Thin(path[0]);l.endWidth=w*(fork?.1f:.7f)*Thin(path[^1]);
            float a1=Mathf.Clamp01((1-t)*1.6f)*(storm && k>0?Fx.R(.4f,1):1);var c=tint;c.a=a1;l.startColor=c;c.a=a1*(fork?.35f:.9f);l.endColor=c;
        }
    }
    void Update()
    {
        if(Time.time-born>=life){Destroy(gameObject);return;}
        if(storm && Time.time<next)return;
        next=Time.time+.034f;Draw();
    }
}
