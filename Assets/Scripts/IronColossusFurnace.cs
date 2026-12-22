using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// His fire, and the signs of it: the visor, the furnace mouth, the two stacks and the nozzle, each lit by itself; the
// gates; the jet; and the eight shutters, which are his fuel. Eight open is two burns, a burn slams four shut, and the
// shut ones click open again one at a time through his opening. All of it is dark until the restart.
// The gates and shutters are turned after the pose has been applied. Only the Breach clip turns them itself.
public sealed partial class IronColossus
{
    public const int Shutters=8;
    const float ShutterRest=100,ShutterWide=136,GateWide=118;
    static readonly string[] Lamps={"ColossusVisor","ColossusFurnace","ColossusStackL","ColossusStackR","ColossusLimbs"};
    static readonly int Emission=Shader.PropertyToID("_EmissionColor");
    readonly float[] lit=new float[5];
    readonly Color[] litAs={Color.white,Color.white,Color.white,Color.white,Color.white};
    (Renderer r,int slot,int lamp)[] surfaces=System.Array.Empty<(Renderer,int,int)>();
    MaterialPropertyBlock paint;
    struct Leaf{public Transform t;public Quaternion shut;public Vector3 axis;public float angle;}
    Leaf[] petals,gates;
    ParticleSystem jet;readonly ParticleSystem[] stacks=new ParticleSystem[2];
    Light jetLight;readonly TrailRenderer[] grooves=new TrailRenderer[2];
    int fuel=8;float refillFrom,refillUntil;int refillWith;
    float kick,sputterUntil;bool snapped;
    // Whether the hammer is burning, how many shutters are open, and whether his fire is lit at all.
    public bool Burning {get;private set;}
    public int Fuel=>fuel;
    public bool Lit {get;private set;}
    public bool Snapped=>snapped;
    public float Glow(int lamp)=>lit[lamp];
    public Vector3 StrikeAxis=>(Brain.Motion.Point("HammerTip")-Brain.Motion.Point("HammerJet")).normalized;
    // The flame's own direction, for the trials.
    public Vector3 Exhaust=>jet?jet.transform.forward:Vector3.zero;
    void FurnaceReady()
    {
        paint=new MaterialPropertyBlock();
        surfaces=GetComponentsInChildren<Renderer>().Where(r=>r is SkinnedMeshRenderer or MeshRenderer)
            .SelectMany(r=>r.sharedMaterials.Select((m,i)=>(r,i,m?System.Array.FindIndex(Lamps,n=>m.name.StartsWith(n)):-1))).Where(s=>s.Item3>=0).ToArray();
        // How each leaf turns, read from the two stances: shut in the cold one, open in the burning one.
        var names=Enumerable.Range(0,Shutters).Select(i=>"Petal"+i).ToArray();
        var doors=new[]{"GateL","GateR"};
        Leaf[] Read(string[] n)=>n.Select(x=>{var t=Brain.Motion.Joint(x);return new Leaf{t=t,shut=t?t.localRotation:default};}).ToArray();
        Brain.Motion.Play("Idle",0,1,.0001f);Brain.Motion.Play("Idle",0);
        petals=Read(names);gates=Read(doors);
        Brain.Motion.Play("BreachIdle",0,1,.0001f);Brain.Motion.Play("BreachIdle",0);
        void Axis(Leaf[] leaves){for(int i=0;i<leaves.Length;i++)if(leaves[i].t)(Quaternion.Inverse(leaves[i].shut)*leaves[i].t.localRotation).ToAngleAxis(out _,out leaves[i].axis);}
        Axis(petals);Axis(gates);
        Brain.Motion.Play("Dormant",0,1,.0001f);Brain.Motion.Play("Dormant",0);
        jet=Flame("Hammer jet",9,17,.08f,.17f,.75f,260,true);
        jetLight=jet.gameObject.AddComponent<Light>();jetLight.type=LightType.Point;jetLight.color=new Color(1,.55f,.2f);jetLight.range=9;jetLight.intensity=0;jetLight.shadows=LightShadows.None;LightLife.Skip.Add(jetLight);
        stacks[0]=Flame("Stack flame L",2.6f,4.4f,.3f,.6f,.75f,60,false);stacks[1]=Flame("Stack flame R",2.6f,4.4f,.3f,.6f,.75f,60,false);
        for(int i=0;i<2;i++)
        {
            var g=new GameObject("Boot groove").AddComponent<TrailRenderer>();g.transform.SetParent(transform,false);g.transform.rotation=Quaternion.Euler(90,0,0);
            g.alignment=LineAlignment.TransformZ;g.time=4;g.widthMultiplier=.55f;g.minVertexDistance=.3f;g.emitting=false;g.shadowCastingMode=ShadowCastingMode.Off;
            g.sharedMaterial=Resources.Load<Material>("World/Hollowdeep/Soot");grooves[i]=g;
        }
        Paint();
    }
    ParticleSystem Flame(string name,float slow,float fast,float brief,float life,float size,int rate,bool world)
    {
        var o=new GameObject(name);o.transform.SetParent(transform,false);
        var p=o.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=p.main;main.startSpeed=new ParticleSystem.MinMaxCurve(slow,fast);main.startLifetime=new ParticleSystem.MinMaxCurve(brief,life);
        main.startSize=new ParticleSystem.MinMaxCurve(size*.6f,size*1.2f);main.maxParticles=140;main.simulationSpace=ParticleSystemSimulationSpace.World;main.playOnAwake=false;
        var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=world?7:9;shape.radius=world?.42f:.3f;
        var e=p.emission;e.rateOverTime=rate;
        // Soft tongues drawn out along the way they fly: white at the mouth, orange, and out in a dull red.
        var over=p.sizeOverLifetime;over.enabled=true;over.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.55f),new Keyframe(.3f,1),new Keyframe(1,.2f)));
        var tint=p.colorOverLifetime;tint.enabled=true;var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(new Color(1,.86f,.58f),0),new GradientColorKey(new Color(1,.5f,.14f),.3f),new GradientColorKey(new Color(.6f,.12f,.03f),1)},
            new[]{new GradientAlphaKey(.2f,0),new GradientAlphaKey(.9f,.12f),new GradientAlphaKey(.6f,.5f),new GradientAlphaKey(0,1)});tint.color=g;
        var drawn=p.GetComponent<ParticleSystemRenderer>();drawn.renderMode=ParticleSystemRenderMode.Stretch;drawn.lengthScale=world?2.6f:2;drawn.velocityScale=world?.03f:.05f;
        drawn.sharedMaterial=SovereignLight.Flame;drawn.shadowCastingMode=ShadowCastingMode.Off;
        main.prewarm=false;
        p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        return p;
    }
    // ---- Fuel ----
    void Snap()
    {
        snapped=true;
        AudioCuePlayer.Play("ColossusSnap",Brain.Motion.Point("HammerJet"),Bus.Attacks,.8f,false,15);
        Say("snap");
    }
    void Fire(ColossusBurn b)
    {
        Burns++;burnsSpent++;kick=1;
        AudioCuePlayer.Play("ColossusIgnite",Brain.Motion.Point("HammerJet"),Bus.Combat,.85f,false,10);
        Say("burn");
    }
    // The burn is over: the shutters it used slam shut.
    void Spend(ColossusBurn b)
    {
        Burning=false;
        if(b.start>BeatTime && fuel==0)return;
        fuel=Mathf.Max(0,fuel-b.spends);snapped=false;
        AudioCuePlayer.Play("ColossusSlam",Brain.Motion.Point("HammerJet"),Bus.Attacks,.6f,false,20);
        Say("spent "+b.spends);
    }
    // They open again one at a time over his opening; the last click ends it.
    void Refuel(ColossusBeat b)
    {
        float from=0,until=Brain.ReelLeft;
        if(b!=null){until=LengthOf(b);if(strike!=null)from=strike.startup+strike.active;}
        refillFrom=Time.time+from;refillUntil=Time.time+until-.02f;refillWith=-1;
    }
    void Refill()
    {
        if(refillUntil<=0 || Time.time<refillFrom)return;
        if(refillWith<0)refillWith=fuel;
        int now=refillWith+Mathf.FloorToInt((Shutters-refillWith)*Mathf.Clamp01((Time.time-refillFrom)/Mathf.Max(.01f,refillUntil-refillFrom))+.0001f);
        if(now>fuel){fuel=now;AudioCuePlayer.Play("ColossusShutter",Brain.Motion.Point("HammerJet"),Bus.Attacks,.5f,false,40);}
        if(Time.time>=refillUntil)refillUntil=0;
    }
    void Kick(float by){kick=Mathf.Max(kick,by);flare=Mathf.Max(flare,2.5f*by);}
    // The hunting walk goes from sputter to sputter.
    void Sputter()
    {
        sputterUntil=Time.time+.1f;kick=Mathf.Max(kick,.35f);
        AudioCuePlayer.Play("ColossusIgnite",Brain.Motion.Point("HammerJet"),Bus.Footfalls,.3f,false,70);
    }
    // ---- Every frame, after the pose ----
    void FurnaceLate()
    {
        if(petals==null)return;
        Refill();
        kick=Mathf.MoveTowards(kick,0,Time.deltaTime*2.6f);
        bool alive=!Brain.Life.IsDead;
        if(Now is Phase.Uncontained || Now==Phase.Fallen && Lit)
        {
            for(int i=0;i<Shutters;i++)Turn(ref petals[i],alive && i<fuel?snapped||Burning?ShutterWide:ShutterRest:0,1100);
            for(int i=0;i<gates.Length;i++)Turn(ref gates[i],GateWide-30*Mathf.Sin(kick*Mathf.PI)*kick,900);
        }
        else if(Now==Phase.Breaching)
        {
            // The clip has them; only their angles are remembered, so that nothing jumps when they are handed back.
            for(int i=0;i<Shutters;i++)petals[i].angle=ShutterRest;
            for(int i=0;i<gates.Length;i++)gates[i].angle=GateWide;
        }
        else
        {
            for(int i=0;i<Shutters;i++){petals[i].angle=0;Set(petals[i]);}
            for(int i=0;i<gates.Length;i++){gates[i].angle=0;Set(gates[i]);}
        }
        bool burn=alive && (Burning || Time.time<sputterUntil);
        var away=-StrikeAxis;
        jet.transform.SetPositionAndRotation(Brain.Motion.Point("HammerJet")+away*.25f,Quaternion.LookRotation(away));
        if(burn && !jet.isPlaying)jet.Play();else if(!burn && jet.isPlaying)jet.Stop();
        jetLight.intensity=Mathf.MoveTowards(jetLight.intensity,burn?Burning?6:2.5f:0,Time.deltaTime*40);
        for(int i=0;i<2;i++)
        {
            var at=Brain.Motion.Joint(i==0?"StackL":"StackR");if(!at)continue;
            stacks[i].transform.SetPositionAndRotation(at.position+at.up*.5f,Quaternion.LookRotation(Vector3.up));
            bool on=lit[2+i]>.4f;
            if(on && !stacks[i].isPlaying)stacks[i].Play();else if(!on && stacks[i].isPlaying)stacks[i].Stop();
            // Outside a burst no boot slides: only then does it cut the floor.
            var foot=Floored(Brain.Motion.Point(i==0?"FootL":"FootR"));
            grooves[i].transform.position=foot+Vector3.up*.03f;
            bool cut=Speed.magnitude>4 && Hot;
            grooves[i].emitting=cut;
            if(cut && Time.frameCount%2==i)HuntCue.Burst(foot+Vector3.up*.05f,new Color(1,.7f,.32f),2,-Speed*.12f+Vector3.up*.8f);
        }
        // The nozzle glows with what he has left; the furnace mouth breathes.
        if(Now is Phase.Uncontained){lit[4]=Mathf.MoveTowards(lit[4],fuel/8f*(Burning?1.3f:snapped?1.1f:.75f),Time.deltaTime*6);lit[1]=.9f+.12f*Mathf.Sin(Time.time*9)+kick*.5f;}
        Paint();
    }
    void Turn(ref Leaf l,float to,float rate){if(!l.t)return;l.angle=Mathf.MoveTowards(l.angle,to,rate*Time.deltaTime);Set(l);}
    static void Set(Leaf l){if(l.t)l.t.localRotation=l.shut*Quaternion.AngleAxis(l.angle,l.axis);}
    void Paint()
    {
        foreach(var (r,slot,lamp) in surfaces)
        {
            if(!r)continue;
            r.GetPropertyBlock(paint,slot);
            paint.SetColor(Emission,litAs[lamp]*(2.2f*lit[lamp]));
            r.SetPropertyBlock(paint,slot);
        }
    }
    // Everything lit, at once: a resumed fight in its second half.
    // Death: the hammer goes out first, then the gate light, the stacks and last the visor.
    void Gutter(float t)
    {
        lit[4]=Mathf.MoveTowards(lit[4],0,Time.deltaTime*8);
        if(t>.5f)lit[1]=Mathf.MoveTowards(lit[1],0,Time.deltaTime*1.4f);
        if(t>1.3f)lit[2]=lit[3]=Mathf.MoveTowards(lit[2],0,Time.deltaTime*1.6f);
        if(t>2.2f)lit[0]=Mathf.MoveTowards(lit[0],0,Time.deltaTime*1.2f);
        if(furnace)furnace.intensity=t<.5f?furnace.intensity:Mathf.MoveTowards(furnace.intensity,0,Time.deltaTime*9);
    }
}
