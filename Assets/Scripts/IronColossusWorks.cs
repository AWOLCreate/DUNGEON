using System.Linq;
using UnityEngine;

// The machine that never stops: what moves on him between the bones of the animation. The struts at the ankles are aimed
// and run in and out by themselves, the collars sink on their springs when a boot lands, the wheel turns in the furnace,
// the governor behind his head swings wide as the pressure rises, the stacks shake, slack chains answer a blow, steam gets
// out where it can. In the second half the pressure strains at the breastplate and the doors, and is let go in bursts:
// the more he has been hurt, the sooner. All of it runs after the pose, and nothing a blow is judged by is touched.
public sealed partial class IronColossus
{
    sealed class Strut{public Transform t,b,coil;public float rest;}
    sealed class Leg{public Transform foot,collar;public Vector3 seat,onBoot;public Quaternion turn,bootTurn;public Strut[] struts;public float x,v,high,fell;}
    readonly Leg[] legs=new Leg[2];
    Transform wheel,governor;readonly Transform[] weights=new Transform[2],stackBones=new Transform[2];
    Vector3 wheelAxis,governorAxis;readonly Vector3[] weightAxis=new Vector3[2];
    Transform[] slack=System.Array.Empty<Transform>();
    float wheelTurn,governorTurn,governorOut,jar,jarSpeed,pressure,release,nextHiss,strain;
    // For the trials: the farthest a strut has been from its other half, and how far the collars have sunk.
    public float StrutGap {get;private set;}
    public float CollarSunk {get;private set;}
    public float Pressure=>pressure;
    public int Releases {get;private set;}
    static readonly string[] Seams={"ShinL","ShinR","ForeR","ShoulderR","ForeL","Waist"};
    void WorksReady()
    {
        var m=Brain.Motion;Transform J(string n)=>m.Joint(n);
        // Measured with the boots flat, as he was built.
        for(int s=0;s<2;s++)
        {
            string L=s==0?"L":"R";var leg=new Leg{foot=J("Foot"+L),collar=J("Collar"+L)};legs[s]=leg;if(!leg.collar || !leg.foot)continue;
            leg.seat=leg.collar.localPosition;leg.turn=leg.collar.localRotation;
            leg.onBoot=leg.foot.InverseTransformPoint(leg.collar.position);leg.bootTurn=Quaternion.Inverse(leg.foot.rotation)*leg.collar.rotation;
            leg.struts=Enumerable.Range(0,5).Select(i=>new Strut{t=J($"Strut{L}{i}T"),b=J($"Strut{L}{i}B"),coil=i<2?J($"Coil{L}{i}"):null}).Where(x=>x.t && x.b).ToArray();
            foreach(var x in leg.struts)x.rest=(x.t.position-x.b.position).magnitude;
        }
        wheel=J("FireWheel");governor=J("Governor");weights[0]=J("WeightL");weights[1]=J("WeightR");stackBones[0]=J("StackL");stackBones[1]=J("StackR");
        if(wheel)wheelAxis=Vector3.up;if(governor)governorAxis=Vector3.up;
        for(int i=0;i<2;i++)if(weights[i] && governor)
        {
            // It hinges across its own arm, outward and up.
            var arm=weights[i].up;var spindle=governor.up;weightAxis[i]=weights[i].InverseTransformDirection(Vector3.Cross(arm,Vector3.ProjectOnPlane(arm,spindle))).normalized;
        }
        slack=new[]{"ChainA0","ChainB0","ChainC0","ChainD0","ChainE0","ChainF0","LoopA","LoopB","LoopL","LoopR"}.Select(J).Where(t=>t).ToArray();
        var core=J("Core");if(core)coreBed=core.InverseTransformDirection(Vector3.down*.62f+transform.forward*.12f);
        nextHiss=Time.time+2;
    }
    void Jolt(float by){jarSpeed+=by*7;}
    void WorksLate(bool alive)
    {
        if(legs[0]==null)return;
        float dt=Mathf.Min(.05f,Time.deltaTime);var m=Brain.Motion;
        bool awake=alive && Now!=Phase.Dormant,hot=Lit && alive;
        // ---- Pressure: it climbs while he burns, faster the nearer he is to his end, and has to go somewhere.
        float worn=hot?1-Mathf.Clamp01(Brain.Life.HealthPercent/Mathf.Max(.01f,breachAt)):0;
        release=Mathf.MoveTowards(release,0,dt*1.7f);
        if(hot && Now==Phase.Uncontained)
        {
            pressure+=dt*Mathf.Lerp(.16f,.42f,worn);
            if(pressure>=1)
            {
                pressure=0;release=1;Releases++;Jolt(.25f);
                for(int i=0;i<2;i++){var g=m.Joint(i==0?"GateL":"GateR");if(g)Hiss(g.position,(transform.forward+transform.right*(i==0?-.7f:.7f)).normalized,5,5,true);}
            }
        }
        else pressure=Mathf.MoveTowards(pressure,0,dt*.5f);
        strain=hot?pressure*pressure*(.5f+.5f*worn):0;
        // ---- A blow that shakes him: a spring that rings and dies.
        jarSpeed+=(-jar*190-jarSpeed*5.5f)*dt;jar+=jarSpeed*dt;
        StrutGap=0;CollarSunk=0;
        foreach(var leg in legs)
        {
            if(leg.struts==null)continue;
            // A boot that comes down hard sinks the collar on its springs.
            float y=leg.foot.position.y-transform.position.y,v=dt>0?(y-leg.high)/dt:0;leg.high=y;
            if(leg.fell<-1.4f && v>leg.fell*.35f && y<FootTall+.45f && awake)
            {
                leg.v+=Mathf.Clamp(-leg.fell,0,9)*.42f;Jolt(Mathf.Clamp(-leg.fell,0,9)*.05f);
                for(int i=0;i<7;i++){var d=Quaternion.Euler(0,i*51+R(0,40),0)*Vector3.forward;Puff(ash,Floored(leg.foot.position)+d*1.45f+Vector3.up*.08f,d*R(.6f,2.4f)+Vector3.up*R(.5f,1.8f),R(.02f,.05f),R(.5f,1.1f),new Color(.10f,.09f,.08f,1));}
                Hiss(leg.collar.position,-transform.forward,2,1.6f);
                AudioCuePlayer.Play("ColossusSpring",leg.collar.position,Bus.Monsters,Mathf.Clamp(-leg.fell*.07f,.12f,.4f),false,90);
            }
            leg.fell=v;
            leg.v+=(-leg.x*210-leg.v*9)*dt;leg.x=Mathf.Clamp(leg.x+leg.v*dt,-.10f,.17f);
            float breathe=awake?.012f*Mathf.Sin(Time.time*(hot?5.1f:1.7f)+(leg==legs[0]?0:1.9f)):0;
            // The collar hangs loose round the shin and goes mostly with the boot, or a bent ankle would pull the rods out.
            leg.collar.SetLocalPositionAndRotation(leg.seat,leg.turn);
            leg.collar.SetPositionAndRotation(Vector3.Lerp(leg.collar.position,leg.foot.TransformPoint(leg.onBoot),CollarLoose),Quaternion.Slerp(leg.collar.rotation,leg.foot.rotation*leg.bootTurn,CollarLoose));
            leg.collar.position+=(leg.foot.position-leg.collar.position).normalized*(leg.x+breathe);CollarSunk=Mathf.Max(CollarSunk,leg.x);
            foreach(var s in leg.struts)
            {
                // Each half looks at the other: a rod cannot leave its barrel.
                var to=s.b.position-s.t.position;float l=to.magnitude;if(l<.01f)continue;to/=l;
                s.t.rotation=Quaternion.FromToRotation(s.t.up,to)*s.t.rotation;s.b.rotation=Quaternion.FromToRotation(s.b.up,-to)*s.b.rotation;
                float share=l/s.rest;if(s.coil)s.coil.localScale=new Vector3(1,Mathf.Clamp(share+(share-1)*.35f,.35f,1.9f),1);
                StrutGap=Mathf.Max(StrutGap,Mathf.Abs(share-1));
            }
        }
        // ---- Things that turn. Cold, the wheel goes over a tooth at a time.
        float tick=Mathf.Repeat(Time.time*.8f,1);
        if(!hot && awake && Now!=Phase.Breaching && tick<ticked)AudioCuePlayer.Play("ColossusRatchet",m.Point("Core"),Bus.Monsters,.2f,false,120);
        ticked=tick;
        wheelTurn+=dt*(hot?150+420*Mathf.Max(kick,release):awake?(tick<.22f?95:0):0);
        if(wheel)wheel.localRotation=wheelRest*Quaternion.AngleAxis(wheelTurn,wheelAxis);
        float spin=hot?Mathf.Lerp(300,620,pressure)+300*kick:awake?70:0;governorSpeed=Mathf.MoveTowards(governorSpeed,spin,dt*260);governorTurn+=dt*governorSpeed;
        governorOut=Mathf.Lerp(governorOut,Mathf.Clamp(governorSpeed/9,0,62),1-Mathf.Exp(-4*dt));
        if(governor)governor.localRotation=governorRest*Quaternion.AngleAxis(governorTurn,governorAxis);
        for(int i=0;i<2;i++)if(weights[i])weights[i].localRotation=weightRest[i]*Quaternion.AngleAxis(governorOut,weightAxis[i]);
        // ---- The stacks shake with what goes through them.
        for(int i=0;i<2;i++)if(stackBones[i])
        {
            float a=hot?.35f+1.5f*Mathf.Max(kick,release)+.6f*pressure:0,t=Time.time*31+i*7;
            stackBones[i].rotation=Quaternion.AngleAxis((Mathf.PerlinNoise(t,.2f)-.5f)*2*a+jar*3,transform.right)*Quaternion.AngleAxis((Mathf.PerlinNoise(.4f,t)-.5f)*2*a,transform.forward)*stackBones[i].rotation;
        }
        for(int i=0;i<slack.Length;i++)slack[i].rotation=Quaternion.AngleAxis(jar*(26+7*(i%3))*(i%2==0?1:-.8f),i%3==0?transform.forward:transform.right)*slack[i].rotation;
        // ---- The breastplate lifts on its bolts, and drops back when the pressure goes. A finger's width, no more.
        if(plates!=null && plates[0] && !broken[0] && strain>0)
        {
            plates[0].position+=transform.forward*(.055f*strain+.012f*strain*Mathf.Sin(Time.time*47));
            plates[0].rotation=Quaternion.AngleAxis(-1.6f*strain+.4f*strain*Mathf.Sin(Time.time*39),transform.right)*plates[0].rotation;
        }
        // ---- What gets out of him.
        if(awake && Time.time>=nextHiss)
        {
            nextHiss=Time.time+(hot?R(.7f,1.8f):R(1.6f,3.8f));
            var at=m.Joint(Seams[Random.Range(0,Seams.Length)]);
            if(at){var side=Flat(at.position-transform.position);Hiss(at.position,(side.normalized+Vector3.up*.5f).normalized,hot?4:3,hot?3.2f:2.1f);AudioCuePlayer.Play("ColossusLeak",at.position,Bus.Monsters,hot?.26f:.18f,false,120);}
        }
        ashOwed+=dt*(awake?hot?9:3.5f:0)+Mathf.Abs(jarSpeed)*dt*4;
        for(;ashOwed>=1;ashOwed--)
        {
            var from=transform.position+Vector3.up*R(3.8f,6.6f)+transform.right*R(-2.2f,2.2f)+transform.forward*R(-1,1.5f);
            Puff(ash,from,new Vector3(R(-.3f,.3f),-.2f,R(-.3f,.3f)),R(.018f,.042f),R(2,4.2f),new Color(.16f,.15f,.14f,.9f));
        }
    }
    const float CollarLoose=.8f;
    float ashOwed,governorSpeed,ticked;Quaternion wheelRest=Quaternion.identity,governorRest=Quaternion.identity;readonly Quaternion[] weightRest=new Quaternion[2];
    void WorksRest(){if(wheel)wheelRest=wheel.localRotation;if(governor)governorRest=governor.localRotation;for(int i=0;i<2;i++)if(weights[i])weightRest[i]=weights[i].localRotation;}
}
