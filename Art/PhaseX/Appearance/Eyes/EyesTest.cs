using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using UnityEngine;
// Runs the shipped EyeMind and EyeRig outside Unity: checks them, and records each action for the viewer.
static class Bake
{
    const float DT=1/60f;
    static readonly (string id,float sec,Func<float,EyeSense> at)[] Acts=
    {
        ("idle",13,t=>EyeSense.Calm),
        ("look",4,t=>{var s=EyeSense.Calm;float a=t*Mathf.PI/2;s.aim=new Vector2(Mathf.Sin(a)*.95f,Mathf.Sin(a*2)*.5f);s.moving=true;return s;}),
        ("light",1.8f,t=>{var s=EyeSense.Calm;s.moving=true;s.winding=t>.4f&&t<.62f;s.swinging=t>=.62f&&t<.85f;return s;}),
        ("heavy",3,t=>{var s=EyeSense.Calm;s.moving=true;s.charging=t>.4f&&t<1.4f;s.swinging=t>=1.4f&&t<1.7f;s.landedAge=t>=1.55f?t-1.55f:99;return s;}),
        ("guard",4,t=>{var s=EyeSense.Calm;s.guarding=t>.3f&&t<3.6f;s.threatened=true;s.threat=new Vector2(Mathf.Sin(t*1.7f)*.8f,-.05f);return s;}),
        ("hit",2,t=>{var s=EyeSense.Calm;s.moving=true;if(t>.4f){s.hitAge=t-.4f;s.hitWeight=1;s.hitFrom=new Vector2(-.8f,0);}return s;}),
        ("sprint",3,t=>{var s=EyeSense.Calm;s.sprinting=s.moving=true;return s;}),
        ("sneak",5.2f,t=>{var s=EyeSense.Calm;s.low=true;return s;}),
        ("cast",3,t=>{var s=EyeSense.Calm;s.casting=t>.3f&&t<2.3f;s.hand=new Vector2(-.75f+.3f*Mathf.Sin(t*3),.35f*Mathf.Sin(t*2.2f));s.school=new Color(1,.35f,.08f);return s;}),
        ("loot",2.6f,t=>{var s=EyeSense.Calm;s.moving=true;s.lootAge=t>.4f?t-.4f:99;s.lootWorth=1;s.loot=new Vector2(.12f,-.95f);return s;}),
        ("low",4,t=>{var s=EyeSense.Calm;s.moving=true;s.health=.12f;s.aim=new Vector2(Mathf.Sin(t*1.5f)*.5f,0);return s;}),
        ("dead",2,t=>{var s=EyeSense.Calm;s.dead=t>.4f;return s;}),
    };
    static int bad;static void Check(string what,bool ok,string detail){Console.Error.WriteLine((ok?"PASS ":"FAIL ")+what+": "+detail);if(!ok)bad++;}
    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var L=File.ReadAllLines(a[0]);var v=L[0].Split(' ').Select(float.Parse).ToArray();var V=Enumerable.Range(0,v.Length/3).Select(i=>new Vector3(v[i*3],v[i*3+1],v[i*3+2])).ToArray();
        int[] I(string s)=>s.Split(' ').Select(int.Parse).ToArray();
        // The import may turn, mirror or scale the piece: the eyes must be found the same way every time.
        var rig=new EyeRig();var turned=new (string,Func<Vector3,Vector3>)[]{("as made",p=>p),("Unity import",p=>new Vector3(p.x*-.5f,p.z*.5f,p.y*-.5f)),("centimetres",p=>p*100),("turned over",p=>new Vector3(p.z,p.x,p.y))};
        foreach(var (n,f) in turned)
        {
            var r=new EyeRig();bool ok=r.Read(V.Select(f).ToArray(),I(L[1]),I(L[2]));var e=r.eyes[0];float k=n=="centimetres"?100:n=="Unity import"?.5f:1;
            var fw=f(new Vector3(0,-1,0));var up=f(new Vector3(0,0,1));
            Check("eyes found, "+n,ok && Math.Abs(e.radius/k-.124f)<.001f && Vector3.Dot(e.forward,fw.normalized)>.9f && Vector3.Dot(e.up,up.normalized)>.95f,$"radius {e.radius/k:F4}, ball {e.sphere/k:F4}, forward·face {Vector3.Dot(e.forward,fw.normalized):F3}, up {Vector3.Dot(e.up,up.normalized):F3}");
        }
        rig.Read(V,I(L[1]),I(L[2]));
        var o=new System.Text.StringBuilder("{");
        float worst=0;int frames=0,maxV=0;bool finite=true;
        EyePose far=default;foreach(var act in Acts)
        {
            var mind=new EyeMind(7);var rows=new List<string>();
            for(int i=0;i<Math.Round(act.sec/DT);i++)
            {
                var p=mind.Step(act.at(i*DT),DT);far.size=Math.Max(far.size,Math.Abs(p.size));far.lid=Math.Max(far.lid,Math.Abs(p.lid));far.browTurn=Math.Max(far.browTurn,Math.Abs(p.browTurn));far.browLift=Math.Max(far.browLift,Math.Abs(p.browLift));
                for(int st=0;st<18;st++)
                {
                    rig.Build(p,new EyeStyle{eyes=st%6,pupil=st/6,brow=(st+i)%7});frames++;maxV=Math.Max(maxV,rig.vertices.Count);
                    foreach(var q in rig.vertices)finite&=!float.IsNaN(q.x+q.y+q.z)&&!float.IsInfinity(q.x+q.y+q.z);
                    foreach(int part in new[]{EyeRig.Iris,EyeRig.Glint})foreach(int j in rig.triangles[part])
                    {
                        if(st%6==5)continue;var u=rig.vertices[j];Vector3 Pole(int k)=>rig.eyes[k].centre+rig.eyes[k].forward*rig.eyes[k].sphere;var e=rig.eyes[(u-Pole(1)).sqrMagnitude<(u-Pole(0)).sqrMagnitude?1:0];
                        var d=rig.vertices[j]-e.centre;var op=new EyeStyle{eyes=st%6}.Open*e.radius;float x=Vector3.Dot(d,e.right)/op.x,y=Vector3.Dot(d,e.up)/op.y;worst=Math.Max(worst,(float)Math.Sqrt(x*x+y*y));
                    }
                }
                if(i%2==0)rows.Add($"[{p.look.x:F3},{p.look.y:F3},{p.size:F3},{p.lid:F3},{p.squint:F3},{p.browLift:F3},{p.browTurn:F2},{p.tint:F2},{(p.crossed?1:0)},{p.blink:F3}]");
            }
            o.Append($"{(o.Length>1?",":"")}\"{act.id}\":[{string.Join(",",rows)}]");
        }
        Check("pupils and glints stay inside the outline",worst<=1,$"furthest {worst:F3} of the way to the edge, over {frames} frames");
        Check("no broken vertices",finite,$"at most {maxV} vertices");
        Check("reactions stay near the type",far.size<=.2201f&&far.lid<=.2001f&&far.browTurn<=11.01f&&far.browLift<=.1601f,$"at most: pupil {far.size:P0}, lid {far.lid:F2}, brow {far.browTurn:F1} degrees and {far.browLift:F2} of an eye");
        // How quickly each action shows.
        float Time_(Action<EyeSense[]> set,Func<EyePose,bool> done){var m=new EyeMind(1);var s=new[]{EyeSense.Calm};s[0].moving=true;for(int i=0;i<30;i++)m.Step(s[0],DT);set(s);for(int i=1;i<120;i++)if(done(m.Step(s[0],DT)))return i*DT;return 99;}
        float t1=Time_(s=>s[0].winding=true,p=>p.size<-.12f),t2=Time_(s=>{s[0].hitAge=0;s[0].hitWeight=1;},p=>p.lid>.17f),t3=Time_(s=>s[0].landedAge=0,p=>p.size>.19f),t4=Time_(s=>s[0].aim=new Vector2(1,0),p=>p.look.x>.9f);
        Check("fast enough",Math.Max(Math.Max(t1,t2),Math.Max(t3,t4))<=.12f,$"wind-up {t1:F3} s, hit {t2:F3} s, heavy landed {t3:F3} s, aim {t4:F3} s");
        // One thing wins.
        EyeAct Win(Action<EyeSense[]> set){var s=new[]{EyeSense.Calm};set(s);var m=new EyeMind(1);m.Step(s[0],DT);return m.Act;}
        void All(EyeSense[] s){s[0].winding=s[0].guarding=s[0].casting=s[0].sprinting=s[0].low=true;s[0].lootAge=0;s[0].health=.1f;}
        Check("order",Win(s=>{All(s);s[0].hitAge=0;s[0].dead=true;})==EyeAct.Dead && Win(s=>{All(s);s[0].hitAge=0;s[0].landedAge=0;})==EyeAct.Hit && Win(s=>{All(s);s[0].landedAge=0;})==EyeAct.Landed && Win(All)==EyeAct.Windup && Win(s=>{All(s);s[0].winding=false;})==EyeAct.Cast && Win(s=>{All(s);s[0].winding=s[0].casting=false;})==EyeAct.Guard && Win(s=>{s[0].lootAge=0;s[0].sprinting=true;})==EyeAct.Loot,"dead, hit, landed, attack, cast, guard, loot, movement");
        // Blinks over ten minutes of walking about.
        {var m=new EyeMind(3);var s=EyeSense.Calm;s.moving=true;int n=0;bool shut=false;for(int i=0;i<36000;i++){bool now=m.Step(s,DT).blink>.8f;if(now&&!shut)n++;shut=now;}Check("blinks",n>100&&n<240,$"{n/10f:F1} a minute");}
        {var m=new EyeMind(3);var s=EyeSense.Calm;s.swinging=true;bool any=false;for(int i=0;i<3600;i++)any|=m.Step(s,DT).blink>.8f;Check("no blink during a swing",!any,"60 s held");}
        // Same result at 30 and 144 frames a second.
        {EyePose End(int fps){var m=new EyeMind(1);var s=EyeSense.Calm;s.winding=true;EyePose p=default;for(int i=0;i<fps/10;i++)p=m.Step(s,1f/fps);return p;}var x=End(30);var y=End(140);Check("frame rate",Math.Abs(x.size-y.size)<.02f,$"after 0.1 s: {x.size:F3} at 30, {y.size:F3} at 140");}
        {var w=System.Diagnostics.Stopwatch.StartNew();var p=new EyePose();for(int i=0;i<5000;i++){p.look.x=i%7*.1f;rig.Build(p,new EyeStyle());}Console.Error.WriteLine($"INFO build {w.Elapsed.TotalMilliseconds/5000*1000:F0} microseconds a frame here, without Unity's mesh upload");}
        File.WriteAllText(a[1],o.Append("}").ToString());
        if(a.Length>3)
        {
            var Z=new EyePose();var Q=new (string,EyePose)[]{("rest",Z),("hit",new EyePose{look=new Vector2(.5f,-.4f),lid=.2f,squint=.3f,browTurn=10,browLift=-.14f}),("swing",new EyePose{size=-.18f,lid=.06f,browTurn=11,browLift=-.12f}),("landed",new EyePose{size=.22f,lid=-.16f,browLift=.16f}),("low",new EyePose{size=-.2f,browLift=.06f,browTurn=-6,look=new Vector2(-1,.2f)}),("in",new EyePose{look=new Vector2(1,.6f)}),("half",new EyePose{blink=.5f}),("shut",new EyePose{blink=1}),("dead",new EyePose{crossed=true}),("loot",new EyePose{look=new Vector2(.12f,-.95f),size=.18f,browLift=.14f})};
            var w=new List<string>();foreach(var (n,q) in Q)for(int u=0;u<3;u++)for(int e=0;e<6;e++)for(int b=0;b<(u==0?7:1);b++){rig.Build(q,new EyeStyle{eyes=e,brow=b,pupil=u});w.Add($"{(u==0?n:n+"/"+u)} {e} {b}|"+string.Join(" ",rig.vertices.Select(k=>$"{k.x:F5} {k.y:F5} {k.z:F5}"))+"|"+string.Join("|",rig.triangles.Select(k=>string.Join(" ",k))));}
            File.WriteAllLines(a[3],w);
        }
        // Reference vertices for the viewer's copy of EyeRig.
        var refs=new List<string>();var P=new EyePose{look=new Vector2(.6f,-.5f),size=-.1f,lid=.15f,squint=.25f,browLift=-.1f,browTurn=9,blink=.2f};
        for(int st=0;st<7;st++)foreach(bool cross in new[]{false,true}){P.crossed=cross;rig.Build(P,new EyeStyle{eyes=st%6,pupil=st%3,brow=st});refs.Add("{\"n\":"+rig.vertices.Count+",\"v\":["+string.Join(",",rig.vertices.Select(q=>$"{q.x:R},{q.y:R},{q.z:R}"))+"],\"t\":["+string.Join(",",rig.triangles.Select(t=>"["+string.Join(",",t)+"]"))+"]}");}
        File.WriteAllText(a[2],"["+string.Join(",",refs)+"]");
        Console.Error.WriteLine(bad==0?"ALL PASS":"FAILED "+bad);return bad;
    }
}
