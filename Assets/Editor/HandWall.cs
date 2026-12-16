using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// The person: the palm is a hard wall for the thumb and fingers, and fingers never bend backwards. Every pose of every
// baked clip (the gait, every strike, rush, context, evasion and clash clip, every hand shape), each also half-way to the
// relaxed hand as the game blends it, is put on the game body's hands with the same fist carry the game uses, and held to:
//  - no finger or thumb segment into the palm: the palm is the skin that moves only with the hand;
//  - no digit into another: each segment is a capsule with its skin's radius, measured on the bind;
//  - no finger joint bent past straight toward the back of the hand, and no fingertip behind its knuckle.
// The same solid shapes as Art/PhaseX/Hands/hand_wall.py, which shapes the hands in Blender.
//   xw run HandWall.Run
public static class HandWall
{
    const string Body="Assets/CharacterValidation/DungeonMotion.fbx";
    static readonly string[] Digits={"Thumb","Index","Middle","Ring","Little"};
    const float Tol=.25f,BackBend=-10f;static readonly float PalmWeight=float.Parse(Environment.GetEnvironmentVariable("WALL_PALM")??".97",System.Globalization.CultureInfo.InvariantCulture);
    sealed class Seg{public Transform a,b;public Vector3 tipLocal;public float r,L;}
    sealed class Hand
    {
        public string side;public Transform hand;public Vector3 palmLocal,acrossLocal;public float curlSign;
        public readonly Dictionary<(string d,int j),Seg> segs=new();
        public Vector3 lo;public float step;public Vector3Int size;public float[] field;
    }
    public static void Run()
    {
        int code=1;
        try{code=Check();}
        catch(Exception e){Debug.LogException(e);}
        EditorApplication.Exit(code);
    }
    static int Check()
    {
        var root=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Body));
        root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var smr=root.GetComponentInChildren<SkinnedMeshRenderer>();
        var all=root.GetComponentsInChildren<Transform>();
        Transform T(string n)=>Array.Find(all,t=>t.name==n);
        // The bind, from the skin's own bind poses (parents first).
        var mesh=smr.sharedMesh;var bp=mesh.bindposes;var bones=smr.bones;
        foreach(var i in Enumerable.Range(0,bones.Length).OrderBy(i=>Depth(bones[i])))
        {
            var m=smr.transform.localToWorldMatrix*bp[i].inverse;
            bones[i].SetPositionAndRotation(m.GetPosition(),m.rotation);
        }
        var verts=mesh.vertices.Select(v=>smr.transform.TransformPoint(v)).ToArray();
        var weights=mesh.boneWeights;
        float W(int v,int bone){var w=weights[v];return (w.boneIndex0==bone?w.weight0:0)+(w.boneIndex1==bone?w.weight1:0)+(w.boneIndex2==bone?w.weight2:0)+(w.boneIndex3==bone?w.weight3:0);}
        int B(string n)=>Array.FindIndex(bones,b=>b.name==n);
        var hands=new List<Hand>();
        foreach(var side in new[]{"Left","Right"})
        {
            var h=new Hand{side=side,hand=T(side+"Hand")};
            var F=(T(side+"Middle1").position-h.hand.position).normalized;
            // In the bind the palm faces the body's middle.
            var toward=new Vector3(-Mathf.Sign(h.hand.position.x),0,0);
            var palmW=Vector3.ProjectOnPlane(toward,F).normalized;
            h.palmLocal=Quaternion.Inverse(h.hand.rotation)*palmW;
            // Fingers bend about the knuckle line; a turn that moves the hand's length toward the palm counts positive.
            var K=Vector3.ProjectOnPlane(T(side+"Index1").position-T(side+"Little1").position,F).normalized;
            h.acrossLocal=Quaternion.Inverse(h.hand.rotation)*K;
            h.curlSign=Mathf.Sign(Vector3.SignedAngle(F,Vector3.Slerp(F,palmW,.2f),K));
            foreach(var d in Digits)
                for(int j=1;j<=3;j++)
                {
                    var s=new Seg{a=T(side+d+j)};s.b=j<3?T(side+d+(j+1)):null;
                    Vector3 dir;
                    if(s.b){dir=s.b.position-s.a.position;s.L=dir.magnitude;}
                    else{var prev=T(side+d+(j-1));dir=s.a.position-prev.position;s.L=dir.magnitude;}
                    // Every bone runs along the same local axis (Blender's bone length axis): the last one's is
                    // taken from the one before it, so the tip follows the last bone as it was modelled.
                    s.tipLocal=j<3?s.a.InverseTransformDirection(dir.normalized):T(side+d+(j-1)).InverseTransformDirection(dir.normalized);
                    if(j==3)dir=s.a.TransformDirection(s.tipLocal)*dir.magnitude;
                    var ax=dir.normalized;var bi=B(side+d+j);var rr=new List<float>();float far=0;
                    for(int v=0;v<verts.Length;v++)
                        if(W(v,bi)>.5f){var o=verts[v]-s.a.position;rr.Add(Vector3.ProjectOnPlane(o,ax).magnitude);far=Mathf.Max(far,Vector3.Dot(o,ax));}
                    rr.Sort();s.r=rr.Count>0?rr[rr.Count/2]:.008f;
                    if(j==3 && rr.Count>0)s.L=Mathf.Max(s.L,far-s.r);
                    h.segs[(d,j)]=s;
                }
            // The first segment's skin runs into the palm and webs: its median overstates it, so use the next one's.
            foreach(var d in Digits)h.segs[(d,1)].r=Mathf.Min(h.segs[(d,1)].r,h.segs[(d,2)].r);
            // The palm is its own skin: the faces that move only with the hand (weight over .99), in the hand's frame,
            // sampled once into a field of how far inside it each point is (negative outside). A point counts as inside
            // only when the nearest palm face is straight behind it, not past an open edge of the patch.
            var hb=B(side+"Hand");var normals=mesh.normals;var tris=mesh.triangles;
            var faces=new List<(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Vector3 m,float r)>();
            for(int k=0;k<tris.Length;k+=3)
            {
                int i0=tris[k],i1=tris[k+1],i2=tris[k+2];
                if(W(i0,hb)<=.99f || W(i1,hb)<=.99f || W(i2,hb)<=.99f)continue;
                var A=Local(h,verts[i0]);var Bq=Local(h,verts[i1]);var C=Local(h,verts[i2]);
                var n=Quaternion.Inverse(h.hand.rotation)*smr.transform.TransformDirection(normals[i0]+normals[i1]+normals[i2]).normalized;
                var m=(A+Bq+C)/3;faces.Add((A,Bq,C,n,m,Mathf.Max((A-m).magnitude,Mathf.Max((Bq-m).magnitude,(C-m).magnitude))));
            }
            var lo=faces.Aggregate(Vector3.positiveInfinity,(x,f)=>Vector3.Min(x,f.m))-Vector3.one*.08f;
            var hi=faces.Aggregate(Vector3.negativeInfinity,(x,f)=>Vector3.Max(x,f.m))+Vector3.one*.08f;
            h.lo=lo;h.step=.006f;h.size=Vector3Int.CeilToInt((hi-lo)/h.step)+Vector3Int.one;
            h.field=new float[h.size.x*h.size.y*h.size.z];
            for(int z=0;z<h.size.z;z++)for(int y=0;y<h.size.y;y++)for(int x=0;x<h.size.x;x++)
            {
                var p=lo+new Vector3(x,y,z)*h.step;float best=float.MaxValue;Vector3 bc=default,bn=default;
                foreach(var f in faces)
                {
                    if((p-f.m).magnitude-f.r>=best)continue;
                    var c=Closest(p,f.a,f.b,f.c);float d=(p-c).magnitude;
                    if(d<best){best=d;bc=c;bn=f.n;}
                }
                var v=p-bc;float dn=Vector3.Dot(v,bn);
                h.field[(z*h.size.y+y)*h.size.x+x]=dn<0 && -dn>.8f*v.magnitude?best:-best;
            }
            hands.Add(h);
            Debug.Log($"WALL {side} palm field from {faces.Count} faces, finger radius {h.segs[("Middle",2)].r*1000:0.0} mm");
        }
        // The game's bones in the bank's order.
        var names=DungeonGait.PoseNames;
        var joints=names.Select(T).ToArray();
        var finger=names.Select(n=>char.IsDigit(n[n.Length-1])).ToArray();
        var sides=new[]{"Left","Right"}.Select(s=>Enumerable.Range(0,names.Length).Where(i=>finger[i] && names[i].StartsWith(s)).ToArray()).ToArray();
        var bind=joints.Select(j=>j?j.localRotation:Quaternion.identity).ToArray();
        // The game's joint limits, as DungeonGait applies them on every frame.
        var limits=new DungeonGait.HandJoints(names,joints,smr);
        var poses=DungeonGait.AllPoses().ToList();
        var relaxed=poses.First(p=>p.clip=="Hand_RestX").rotations;
        int checks=0,failures=0;var byClip=new Dictionary<string,int>();var byKind=new Dictionary<string,(int n,string ex)>();var shown=0;
        void Fail(string what)
        {
            failures++;
            var clip=what.Split(' ')[0];byClip[clip]=byClip.TryGetValue(clip,out var c)?c+1:1;
            var kind=System.Text.RegularExpressions.Regex.Replace(what.Substring(what.IndexOf(" Left ")>=0?what.IndexOf(" Left ")+6:what.IndexOf(" Right ")+7),@"[\d\.]+ (mm|deg)( \(old.*)?$","");
            if(!byKind.ContainsKey(kind))byKind[kind]=(0,what);byKind[kind]=(byKind[kind].n+1,byKind[kind].ex);
            if(shown++<0)Debug.Log("WALL FAIL "+what);
        }
        // The bind itself first, then every pose and its half-way blend to the relaxed hand.
        var list=new List<(string label,Quaternion[] r)>{("bind",null)};
        foreach(var p in poses)
        {
            list.Add((p.clip+" "+p.frame,p.rotations));
            list.Add((p.clip+" "+p.frame+"+relaxed",p.rotations.Select((q,i)=>Quaternion.Slerp(q,relaxed[i],.5f)).ToArray()));
        }
        foreach(var (label,r) in list)
        {
            for(int i=0;i<joints.Length;i++)if(finger[i] && joints[i])joints[i].localRotation=r==null?bind[i]:r[i];
            var apart=new float[2];
            if(r!=null)for(int sd=0;sd<2;sd++)apart[sd]=DungeonGait.CarryFist(joints,sides[sd]);
            if(r!=null && Environment.GetEnvironmentVariable("WALL_RAW")==null)limits.Apply(joints);
            // Every joint inside its range: flexion 0 to the limit, sideways within its allowance.
            foreach(var (i,flex,side,thumb,j) in limits.Measure(joints))
            {
                if(thumb){if(flex>DungeonGait.HandJoints.Thumb[j]+1)Fail(label+" "+(names[i].StartsWith("Left")?"Left":"Right")+" "+names[i]+" past its range "+flex.ToString("0")+" deg");continue;}
                if(flex<-1)Fail(label+" "+(names[i].StartsWith("Left")?"Left":"Right")+" "+names[i]+" bent back "+(-flex).ToString("0")+" deg");
                if(flex>DungeonGait.HandJoints.Flex[j]+1)Fail(label+" "+(names[i].StartsWith("Left")?"Left":"Right")+" "+names[i]+" over-bent "+flex.ToString("0")+" deg");
                if(side>DungeonGait.HandJoints.Side[j]+1)Fail(label+" "+(names[i].StartsWith("Left")?"Left":"Right")+" "+names[i]+" sideways "+side.ToString("0")+" deg");
            }
            if(label=="SwordParry 0" || label=="Hand_GripX 0")
                for(int sd=0;sd<2;sd++)
                {
                    var near=new List<string>();
                    foreach(var key in new[]{"Hand_Grip","Hand_GripX","Hand_Support","Hand_SupportX","Hand_Boxing","Hand_Fist","Hand_Defend","Hand_DefendX","Hand_Parry","Hand_ParryX"})
                    {
                        var q=poses.FirstOrDefault(p=>p.clip==key).rotations;if(q==null)continue;
                        near.Add(key+" "+sides[sd].Average(i=>Quaternion.Angle(joints[i].localRotation,q[i])).ToString("0.0"));
                    }
                    Debug.Log($"WALL near {label} side {sd} carried from {apart[sd]:0.0}: "+string.Join(", ",near));
                }
            foreach(var h in hands)
            {
                checks++;
                foreach(var problem in Problems(h))Fail(label+" "+h.side+" "+problem+" (old shape "+apart[h.side=="Left"?0:1].ToString("0")+" deg away)");
            }
        }
        foreach(var kv in byKind.OrderByDescending(k=>k.Value.n))Debug.Log($"WALL kind {kv.Key}: {kv.Value.n}, e.g. {kv.Value.ex}");
        foreach(var kv in byClip.OrderByDescending(k=>k.Value).Take(40))Debug.Log($"WALL clip {kv.Key}: {kv.Value}");
        Debug.Log($"WALL results {checks} checks, {failures} failures");
        Object.DestroyImmediate(root);
        return failures>0?1:0;
    }
    static IEnumerable<string> Problems(Hand h)
    {
        var palm=h.hand.rotation*h.palmLocal;var across=h.hand.rotation*h.acrossLocal;
        (Vector3 a,Vector3 b,float r) Cap(string d,int j){var s=h.segs[(d,j)];return (s.a.position,s.a.position+s.a.TransformDirection(s.tipLocal)*s.L,s.r);}
        var caps=new Dictionary<(string,int),(Vector3 a,Vector3 b,float r)>();
        foreach(var d in Digits)for(int j=1;j<=3;j++)caps[(d,j)]=Cap(d,j);
        foreach(var d in Digits)
        {
            for(int j=2;j<=3;j++)
            {
                var (a,b,r)=caps[(d,j)];
                float deep=float.MinValue;
                foreach(var t in new[]{.3f,.5f,.75f,1f})deep=Mathf.Max(deep,PalmDepth(h,Local(h,Vector3.Lerp(a,b,t))));
                deep+=r;
                if(deep>r*Tol*2)yield return $"{d}{j} into the palm {deep*1000:0.0} mm";
                foreach(var e in Digits)
                {
                    if(e==d)continue;
                    for(int k=1;k<=3;k++)
                    {
                        var (a2,b2,r2)=caps[(e,k)];
                        float over=r+r2-SegDist(a,b,a2,b2);
                        if(over>Tol*(r+r2))yield return $"{d}{j} into {e}{k} {over*1000:0.0} mm";
                    }
                }
            }
            if(d=="Thumb")continue;
            // Bends: each joint's turn toward the palm, wrist to knuckle to tip.
            var p0=h.hand.position;var j1=caps[(d,1)].a;var j2=caps[(d,2)].a;var j3=caps[(d,3)].a;var tip=caps[(d,3)].b;
            var pts=new[]{p0,j1,j2,j3,tip};
            for(int k=1;k<=3;k++)
            {
                var prev=(pts[k]-pts[k-1]).normalized;var next=(pts[k+1]-pts[k]).normalized;
                float bend=h.curlSign*Vector3.SignedAngle(Vector3.ProjectOnPlane(prev,across),Vector3.ProjectOnPlane(next,across),across);
                if(bend<BackBend)yield return $"{d} joint {k} bent back {-bend:0} deg";
            }
            float behind=Vector3.Dot(tip-j1,palm);
            if(behind<-.5f*caps[(d,3)].r)yield return $"{d} tip behind the knuckles {-behind*1000:0.0} mm";
        }
    }
    // In the hand's frame without its scale, so depths stay in metres.
    static Vector3 Local(Hand h,Vector3 p)=>Quaternion.Inverse(h.hand.rotation)*(p-h.hand.position);
    static float PalmDepth(Hand h,Vector3 local)
    {
        var g=(local-h.lo)/h.step;
        int x=Mathf.FloorToInt(g.x),y=Mathf.FloorToInt(g.y),z=Mathf.FloorToInt(g.z);
        if(x<0||y<0||z<0||x>=h.size.x-1||y>=h.size.y-1||z>=h.size.z-1)return -1;
        float fx=g.x-x,fy=g.y-y,fz=g.z-z;
        float F(int i,int j,int k)=>h.field[((z+k)*h.size.y+(y+j))*h.size.x+(x+i)];
        float c00=Mathf.Lerp(F(0,0,0),F(1,0,0),fx),c10=Mathf.Lerp(F(0,1,0),F(1,1,0),fx),c01=Mathf.Lerp(F(0,0,1),F(1,0,1),fx),c11=Mathf.Lerp(F(0,1,1),F(1,1,1),fx);
        return Mathf.Lerp(Mathf.Lerp(c00,c10,fy),Mathf.Lerp(c01,c11,fy),fz);
    }
    static Vector3 Closest(Vector3 p,Vector3 a,Vector3 b,Vector3 c)
    {
        var ab=b-a;var ac=c-a;var ap=p-a;float d1=Vector3.Dot(ab,ap),d2=Vector3.Dot(ac,ap);
        if(d1<=0 && d2<=0)return a;
        var bp=p-b;float d3=Vector3.Dot(ab,bp),d4=Vector3.Dot(ac,bp);
        if(d3>=0 && d4<=d3)return b;
        float vc=d1*d4-d3*d2;
        if(vc<=0 && d1>=0 && d3<=0)return a+ab*(d1/(d1-d3));
        var cp=p-c;float d5=Vector3.Dot(ab,cp),d6=Vector3.Dot(ac,cp);
        if(d6>=0 && d5<=d6)return c;
        float vb=d5*d2-d1*d6;
        if(vb<=0 && d2>=0 && d6<=0)return a+ac*(d2/(d2-d6));
        float va=d3*d6-d5*d4;
        if(va<=0 && d4-d3>=0 && d5-d6>=0)return b+(c-b)*((d4-d3)/((d4-d3)+(d5-d6)));
        float den=1/(va+vb+vc);return a+ab*(vb*den)+ac*(vc*den);
    }
    static float SegDist(Vector3 p1,Vector3 q1,Vector3 p2,Vector3 q2)
    {
        float best=float.MaxValue;
        for(int i=0;i<=8;i++)
        {
            var x=Vector3.Lerp(p1,q1,i/8f);best=Mathf.Min(best,Vector3.Distance(x,Closest(x,p2,q2)));
            var y=Vector3.Lerp(p2,q2,i/8f);best=Mathf.Min(best,Vector3.Distance(y,Closest(y,p1,q1)));
        }
        return best;
    }
    static Vector3 Closest(Vector3 x,Vector3 a,Vector3 b){var ab=b-a;float t=Mathf.Clamp01(Vector3.Dot(x-a,ab)/Mathf.Max(1e-9f,ab.sqrMagnitude));return a+ab*t;}
    static float Gauss(System.Random r){double u=1-r.NextDouble(),v=r.NextDouble();return (float)(Math.Sqrt(-2*Math.Log(u))*Math.Cos(2*Math.PI*v));}
    static int Depth(Transform t){int n=0;while(t.parent){n++;t=t.parent;}return n;}
}




