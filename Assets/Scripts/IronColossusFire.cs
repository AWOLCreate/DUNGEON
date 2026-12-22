using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// What his fire looks like. Four flames, each standing in the iron it comes out of (the nozzle, the two stacks and the
// furnace mouth), marched as volumes by Dungeon/ForgePlume; the soot, the embers and the shaking air above them; what is
// left when a flame goes out: smoke, and iron that takes its time to go dark. And the light all of it throws.
// IronColossusFurnace says how much of each there is. Nothing here decides anything in the fight.
public sealed partial class IronColossus
{
    static Texture3D noise;static Mesh box;static Material plumeInk,smokeInk,steamInk,hazeInk,emberInk,shadeInk;
    static readonly int heatId=Shader.PropertyToID("_Heat"),reachId=Shader.PropertyToID("_Reach"),bendId=Shader.PropertyToID("_Bend"),noiseId=Shader.PropertyToID("_Noise"),
        mouthId=Shader.PropertyToID("_Mouth"),spreadId=Shader.PropertyToID("_Spread"),speedId=Shader.PropertyToID("_Speed"),grainId=Shader.PropertyToID("_Grain"),tearId=Shader.PropertyToID("_Tear"),
        shockId=Shader.PropertyToID("_Shock"),sootId=Shader.PropertyToID("_Soot"),gainId=Shader.PropertyToID("_Gain"),seedId=Shader.PropertyToID("_Seed"),underId=Shader.PropertyToID("_Under"),strengthId=Shader.PropertyToID("_Strength");
    sealed class Plume
    {
        public Transform t;public MeshRenderer r;public float want,power,heat,length,top=1;Vector3 was,lag;
        public bool Out=>!r.enabled;
        // The flame is thrown out in a tenth of a second and falls back in a quarter; it cools as it goes.
        public void Step(Vector3 at,Vector3 along,MaterialPropertyBlock block,float shock)
        {
            float dt=Time.deltaTime;
            power=Mathf.MoveTowards(power,want,dt*(want>power?11:4));
            heat=Mathf.MoveTowards(heat,want>0?top:.12f,dt*(want>0?14:3.2f));
            bool on=power>.02f;if(r.enabled!=on)r.enabled=on;
            t.SetPositionAndRotation(at,Quaternion.LookRotation(along,Mathf.Abs(along.y)>.95f?Vector3.forward:Vector3.up));
            // Gas already out keeps going where it was: the tail trails behind a mouth that moves.
            if(dt>0){var v=Vector3.ClampMagnitude((at-was)/dt,30);if((at-was).sqrMagnitude>9)v=Vector3.zero;lag=Vector3.Lerp(lag,v,1-Mathf.Exp(-16*dt));was=at;}
            if(!on)return;
            var side=t.InverseTransformDirection(-lag)*.055f*length*.3f;side=Vector3.ClampMagnitude(new Vector3(side.x,side.y,0),t.localScale.x*.28f);
            block.Clear();block.SetFloat(heatId,heat);block.SetFloat(reachId,Mathf.Clamp01(power));block.SetVector(bendId,side);block.SetFloat(shockId,shock);
            r.SetPropertyBlock(block);
        }
    }
    Plume jetPlume,mouthPlume;readonly Plume[] stackPlumes=new Plume[2];
    ParticleSystem soot,embers,shimmer,steam,ash;
    Light jetLight,floorLight,coolRim,coolFill;
    readonly Transform[] shades=new Transform[2];
    MaterialPropertyBlock fireBlock;
    float flash,after;readonly float[] owed=new float[8];
    // For the trials: no flame of his is left standing.
    public bool FireOut=>jetPlume==null || jetPlume.Out && mouthPlume.Out && stackPlumes[0].Out && stackPlumes[1].Out;
    public float JetReach=>jetPlume?.power??0;
    // One small block of noise that repeats, made once: two layers of smoothed values.
    static Texture3D Noise()
    {
        if(noise)return noise;
        const int n=32;var px=new Color32[n*n*n];
        float H(int x,int y,int z,int s){unchecked{uint h=(uint)(x*374761393+y*668265263+z*1274126177+s*974634777);h=(h^h>>13)*1274126177;return ((h^h>>16)&0xffff)/65535f;}}
        float V(float x,float y,float z,int c,int s)
        {
            int a=(int)x,b=(int)y,d=(int)z;float u=x-a,v=y-b,w=z-d;u*=u*(3-2*u);v*=v*(3-2*v);w*=w*(3-2*w);
            float P(int i,int j,int k)=>H((a+i)%c,(b+j)%c,(d+k)%c,s);
            return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(P(0,0,0),P(1,0,0),u),Mathf.Lerp(P(0,1,0),P(1,1,0),u),v),Mathf.Lerp(Mathf.Lerp(P(0,0,1),P(1,0,1),u),Mathf.Lerp(P(0,1,1),P(1,1,1),u),v),w);
        }
        for(int z=0;z<n;z++)for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float f=V(x/8f,y/8f,z/8f,4,1)*.65f+V(x/4f,y/4f,z/4f,8,2)*.35f;f=Mathf.Clamp01((f-.5f)*1.5f+.5f);
            byte b=(byte)(f*255);px[x+n*(y+n*z)]=new Color32(b,b,b,b);
        }
        noise=new Texture3D(n,n,n,TextureFormat.RGBA32,false){name="Forge noise",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,hideFlags=HideFlags.DontSave};
        noise.SetPixels32(px);noise.Apply(false,true);Shader.SetGlobalTexture("_ForgeNoise",noise);return noise;
    }
    static Material Ink(ref Material m,string shader,int order=0)
    {
        if(m)return m;
        m=new Material(Resources.Load<Shader>("Shaders/"+shader)){name=shader+" (shared)",hideFlags=HideFlags.DontSave};
        if(m.HasProperty(noiseId))m.SetTexture(noiseId,Noise());if(order!=0)m.renderQueue+=order;return m;
    }
    static Mesh Box()
    {
        if(box)return box;
        box=new Mesh{name="Plume box",hideFlags=HideFlags.DontSave};var v=new Vector3[8];
        for(int i=0;i<8;i++)v[i]=new Vector3((i&1)-.5f,(i>>1&1)-.5f,i>>2&1);
        box.vertices=v;box.triangles=new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,1,4,1,5,4,2,6,3,3,6,7,0,4,2,2,4,6,1,3,5,3,7,5};box.RecalculateBounds();return box;
    }
    Plume Flame(string name,float length,float width,float mouth,float spread,float speed,Vector3 grain,float tear,float sooty,float gain,float seed)
    {
        var o=new GameObject(name);o.transform.SetParent(transform,false);o.transform.localScale=new Vector3(width,width,length);
        o.AddComponent<MeshFilter>().sharedMesh=Box();var r=o.AddComponent<MeshRenderer>();
        var m=new Material(Ink(ref plumeInk,"ForgePlume")){name=name};inks.Add(m);
        m.SetFloat(mouthId,mouth);m.SetFloat(spreadId,spread);m.SetFloat(speedId,speed);m.SetVector(grainId,grain);m.SetFloat(tearId,tear);m.SetFloat(sootId,sooty);m.SetFloat(gainId,gain);m.SetFloat(seedId,seed);
        r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.enabled=false;
        return new Plume{t=o.transform,r=r,length=length};
    }
    readonly System.Collections.Generic.List<Material> inks=new();
    ParticleSystem Puffs(string name,Material ink,int most,float drag,Vector2 grow,Gradient fade,float wander)
    {
        var o=new GameObject(name);o.transform.SetParent(transform,false);
        var p=o.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=p.main;main.maxParticles=most;main.simulationSpace=ParticleSystemSimulationSpace.World;main.playOnAwake=false;main.loop=true;main.startSpeed=0;
        var e=p.emission;e.enabled=false;var s=p.shape;s.enabled=false;
        var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,grow.x,0,(grow.y-grow.x)*2.2f),new Keyframe(1,grow.y)));
        var tint=p.colorOverLifetime;tint.enabled=true;tint.color=fade;
        var slow=p.limitVelocityOverLifetime;slow.enabled=true;slow.drag=drag;slow.multiplyDragByParticleSize=false;slow.limit=1000;
        if(wander>0){var w=p.noise;w.enabled=true;w.strength=wander;w.frequency=.45f;w.scrollSpeed=.4f;w.octaveCount=2;}
        var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=ink;r.shadowCastingMode=ShadowCastingMode.Off;r.sortMode=ParticleSystemSortMode.Distance;r.maxParticleSize=3;
        r.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV,ParticleSystemVertexStream.AgePercent,ParticleSystemVertexStream.StableRandomX});
        p.Play();return p;
    }
    static Gradient Fade(params (float at,float alpha)[] keys)
    {
        var g=new Gradient();var a=new GradientAlphaKey[keys.Length];for(int i=0;i<a.Length;i++)a[i]=new GradientAlphaKey(keys[i].alpha,keys[i].at);
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},a);return g;
    }
    void FireReady()
    {
        fireBlock=new MaterialPropertyBlock();
        jetPlume=Flame("Hammer jet",5.2f,2.6f,.40f,.80f,24,new Vector3(.34f,.34f,.10f),.8f,.55f,7,.1f);
        for(int i=0;i<2;i++)stackPlumes[i]=Flame("Stack flame "+(i==0?"L":"R"),2.5f,1.5f,.25f,.42f,6.5f,new Vector3(.5f,.5f,.22f),1.15f,1.1f,4.6f,.37f+i*.3f);
        mouthPlume=Flame("Furnace flame",1.5f,2.5f,.92f,.95f,2.6f,new Vector3(.62f,.62f,.42f),2.1f,.12f,3.4f,.83f);mouthPlume.top=.5f;
        // Soot is lit by the fire under it only while there is one.
        Ink(ref smokeInk,"ForgeSmoke").SetColor("_Under",new Color(.060f,.020f,.007f));
        var cold=Ink(ref steamInk,"ForgeSmoke");cold.SetColor("_Under",Color.black);
        soot=Puffs("Soot",smokeInk,170,.55f,new(.45f,2.6f),Fade((0,0),(.07f,1),(.45f,.75f),(1,0)),.55f);
        steam=Puffs("Steam",steamInk,60,2.6f,new(.3f,2.2f),Fade((0,0),(.06f,1),(.4f,.5f),(1,0)),.3f);
        if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a && a.supportsCameraOpaqueTexture)
        {
            var hot=Ink(ref hazeInk,"ForgeSmoke",-20);hot.SetFloat("_Haze",.05f);hot.SetFloat("_Soft",2);
            shimmer=Puffs("Shimmer",hazeInk,40,.4f,new(.7f,1.6f),Fade((0,0),(.2f,1),(.7f,.6f),(1,0)),.3f);
        }
        // Embers: born white-hot, cooling through orange to a grey flake that still falls.
        if(!emberInk)emberInk=new Material(Resources.Load<Shader>("Shaders/ForgeEmber")){name="ForgeEmber (shared)",hideFlags=HideFlags.DontSave};
        var cooling=new Gradient();cooling.SetKeys(new[]{new GradientColorKey(new Color(1,.80f,.46f),0),new GradientColorKey(new Color(1,.40f,.07f),.22f),new GradientColorKey(new Color(.55f,.07f,.01f),.6f),new GradientColorKey(new Color(.03f,.025f,.022f),.85f)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,.7f),new GradientAlphaKey(0,1)});
        embers=Puffs("Embers",emberInk,260,.9f,new(1,.55f),cooling,1.5f);
        var er=embers.GetComponent<ParticleSystemRenderer>();er.renderMode=ParticleSystemRenderMode.Stretch;er.lengthScale=1;er.velocityScale=.022f;var em=embers.main;em.gravityModifier=.12f;
        ash=Puffs("Ash",emberInk,120,1.8f,new(1,1),Fade((0,0),(.1f,1),(.8f,1),(1,0)),.35f);var am=ash.main;am.gravityModifier=.16f;
        Light L(string name,Color c,float range,Transform under=null){var o=new GameObject(name);o.transform.SetParent(under?under:transform,false);var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.range=range;l.intensity=0;l.shadows=LightShadows.None;LightLife.Skip.Add(l);return l;}
        jetLight=L("Hammer jet light",new Color(1,.52f,.19f),11);jetLight.shadows=LightShadows.Soft;
        floorLight=L("Light off the floor",new Color(1,.42f,.13f),8);
        // The deep is not quite black: a cold breath of light behind him from wherever he is looked at, and a little on the
        // side that faces you. It draws his edge against the hall; the floor hardly sees it.
        coolRim=L("Cold edge",new Color(.50f,.66f,.95f),9.5f);coolFill=L("Cold fill",new Color(.56f,.68f,.88f),11);
        if(furnace){furnace.shadows=LightShadows.Soft;furnace.shadowStrength=.85f;furnace.shadowNearPlane=.25f;furnace.shadowBias=.08f;}
        for(int i=0;i<2;i++)
        {
            var q=GameObject.CreatePrimitive(PrimitiveType.Quad);ColliderStrip.Strip(q);q.name="Shade of a boot";q.transform.SetParent(transform,false);
            var r=q.GetComponent<Renderer>();r.sharedMaterial=Ink(ref shadeInk,"ForgeShade");r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;shades[i]=q.transform;
        }
    }
    void FireGone(){foreach(var m in inks)if(m)Destroy(m);inks.Clear();}
    // How many to let go this frame at so many a second.
    int Count(int slot,float rate){owed[slot]+=rate*Time.deltaTime;int n=Mathf.Min(6,(int)owed[slot]);owed[slot]-=(int)owed[slot];return n;}
    static float R(float a,float b)=>Random.Range(a,b);
    void Puff(ParticleSystem p,Vector3 at,Vector3 v,float size,float life,Color c)=>p.Emit(new ParticleSystem.EmitParams{position=at,velocity=v,startSize=size,startLifetime=life,startColor=c,rotation=R(0,360),applyShapeToPosition=false},1);
    void Ember(Vector3 at,Vector3 v,float life)=>Puff(embers,at,v,R(.022f,.06f)*(Random.value<.12f?1.7f:1),life,Color.white);
    // Every seam and joint that lets steam go: cold in the first half, black in the second.
    void Hiss(Vector3 at,Vector3 along,int n,float speed,bool dark=false)
    {
        var c=dark?new Color(.05f,.045f,.042f,.75f):new Color(.17f,.175f,.185f,.30f);
        for(int i=0;i<n;i++)Puff(dark?soot:steam,at+Random.insideUnitSphere*.08f,(along+Random.insideUnitSphere*.22f)*speed*R(.5f,1.15f),R(.35f,.6f),R(.7f,1.5f),c);
    }
    // The flash inside, before the fire takes.
    void Flash(float by){flash=Mathf.Max(flash,by);}
    void FireLate(bool burn,bool alive)
    {
        var m=Brain.Motion;float dt=Time.deltaTime;
        flash=Mathf.MoveTowards(flash,0,dt*(3+flash*7));
        var nozzle=m.Point("HammerJet");var away=-StrikeAxis;
        bool sputter=burn && !Burning;
        // ---- The hammer. A burn is a long hard flame with its pressure showing; a sputter, a cough of it.
        jetPlume.want=burn?sputter?.34f:.86f+.10f*Mathf.PerlinNoise(Time.time*13,.3f)+.14f*kick:0;
        jetPlume.Step(nozzle-away*.12f,away,fireBlock,Burning?.85f:0);
        jetLight.transform.position=nozzle+away*1.1f;
        jetLight.intensity=Mathf.MoveTowards(jetLight.intensity,burn?(Burning?15:6)*(.85f+.3f*Mathf.PerlinNoise(Time.time*17,.7f))+kick*9:0,dt*110);
        if(burn)after=1.6f;else after=Mathf.MoveTowards(after,0,dt);
        for(int i=Count(0,burn?Burning?95:40:0);i>0;i--)Ember(nozzle+away*R(.2f,1.4f)+Random.insideUnitSphere*.2f,away*R(4,17)+Random.insideUnitSphere*2.6f,R(.35f,1.5f));
        // Its smoke comes from the end of the flame, thick; and when it is out, a thread of it from the nozzle.
        for(int i=Count(1,burn?22:after*9);i>0;i--)
            if(burn)Puff(soot,nozzle+away*R(1.6f,4.2f)*jetPlume.power,away*R(3,7)+Vector3.up*R(.4f,1.6f)+Random.insideUnitSphere,R(.7f,1.1f),R(.9f,1.7f),new Color(.045f,.04f,.038f,.72f));
            else Puff(soot,nozzle+away*.15f,away*.7f+Vector3.up*R(.7f,1.3f),R(.35f,.6f),R(1.1f,2),new Color(.10f,.095f,.09f,.5f));
        if(shimmer && Count(2,burn?26:after*7) is int h)for(;h>0;h--)Puff(shimmer,nozzle+away*R(.5f,burn?4.5f:1.2f),away*R(2,5)+Vector3.up,R(1.1f,1.9f),R(.4f,.8f),new Color(1,1,1,burn?.9f:.45f));
        // ---- The stacks.
        for(int i=0;i<2;i++)
        {
            var at=m.Joint(i==0?"StackL":"StackR");if(!at)continue;
            float on=lit[2+i];var up=Vector3.Slerp(at.up,Vector3.up,.25f);var lip=at.position+at.up*StackTall;
            stackPlumes[i].want=on>.25f?on*(.62f+.22f*Mathf.PerlinNoise(Time.time*3.1f,i*5+.2f)+.34f*Mathf.Max(kick,release)):0;
            stackPlumes[i].Step(lip-at.up*.22f,up,fireBlock,0);
            // Black smoke, rolling, heavier when he works; on for a while after the fire is gone.
            float left=Lit?Mathf.Max(on,smoulder):0;
            for(int k=Count(3+i,left*(13+16*kick));k>0;k--)Puff(soot,lip+at.up*R(.5f,1.5f)*on,up*R(2.6f,4.6f)+Random.insideUnitSphere*.6f,R(.8f,1.4f),R(1.9f,3.4f),new Color(.022f,.020f,.019f,.9f*Mathf.Clamp01(left*1.4f)));
            if(on>.3f){for(int k=Count(5+i,9+30*kick);k>0;k--)Ember(lip+at.up*.2f+Random.insideUnitSphere*.18f,up*R(2,6.5f)+Random.insideUnitSphere*1.3f,R(.9f,2.8f));if(shimmer && Random.value<dt*5)Puff(shimmer,lip+at.up*.9f,up*2.5f,1.5f,.9f,new Color(1,1,1,.7f));}
        }
        smokeInk.SetColor(underId,new Color(.060f,.020f,.007f)*Mathf.Max(lit[2],burn?1:0));
        smoulder=Mathf.MoveTowards(smoulder,lit[2]>.3f?1:0,dt*(lit[2]>.3f?1:.14f));
        // ---- The furnace: burning in the bed, licking out over the sill when he works or bursts.
        var core=m.Joint("Core");
        if(core)
        {
            var ahead=transform.forward;
            mouthPlume.want=lit[1]>.05f?Mathf.Clamp01(lit[1]*(.62f+.16f*Mathf.PerlinNoise(Time.time*4.3f,.9f)+.3f*Mathf.Max(kick,release)+flash*.4f)):0;
            mouthPlume.Step(core.position+core.TransformDirection(coreBed),Vector3.Slerp(Vector3.up,ahead,.16f+.22f*Mathf.Max(kick,release)),fireBlock,0);
            if(lit[1]>.3f)for(int k=Count(7,7+26*Mathf.Max(kick,release));k>0;k--)Ember(core.position+ahead*R(.4f,.8f)+Random.insideUnitSphere*.4f,ahead*R(.6f,3)+Vector3.up*R(.4f,2.4f)+transform.right*R(-1,1),R(.7f,2.2f));
            if(furnace)
            {
                // In the mouth, not in the middle of him: so that the doors, the claw and the legs throw shadows.
                furnace.transform.position=core.position+ahead*1.05f+Vector3.up*.1f;furnace.range=14;
                furnace.color=Color.Lerp(new Color(1,.46f,.15f),new Color(1,.72f,.42f),Mathf.Clamp01(flash+kick*.3f));
                if(flash>0)furnace.intensity+=flash*22;
                floorLight.transform.position=Floored(core.position+ahead*2.1f)+Vector3.up*1.5f;floorLight.intensity=furnace.intensity*.22f;
            }
        }
        // ---- Light that draws his edge.
        var cam=Camera.main;
        if(cam)
        {
            var mid=transform.position+Vector3.up*4.6f;var to=Flat(mid-cam.transform.position);
            if(to.sqrMagnitude>.5f)
            {
                to.Normalize();var side=Vector3.Cross(Vector3.up,to);
                coolRim.transform.position=mid+to*3.7f+Vector3.up*3.1f+side*1.7f;coolFill.transform.position=mid-to*5.2f+Vector3.up*2.4f-side*3.2f;
            }
            coolRim.intensity=40;coolFill.intensity=4;   // his edge is drawn; the side of him that faces you is left to the hall's own fires
        }
        for(int i=0;i<2;i++)
        {
            var foot=m.Point(i==0?"FootL":"FootR");var on=Floored(foot);float lift=Mathf.Clamp01((foot.y-on.y-FootTall)/1.1f);
            shades[i].SetPositionAndRotation(on+Vector3.up*.025f,Quaternion.Euler(90,0,0));shades[i].localScale=Vector3.one*Mathf.Lerp(4.1f,5.4f,lift);
            fireBlock.Clear();fireBlock.SetFloat(strengthId,Mathf.Lerp(.78f,0,lift));shades[i].GetComponent<Renderer>().SetPropertyBlock(fireBlock);
        }
    }
    float smoulder;
    const float StackTall=.61f,FootTall=1.64f;
    Vector3 coreBed=new(0,0,0);
}
