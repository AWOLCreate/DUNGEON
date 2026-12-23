using System.Collections.Generic;
using UnityEngine;

// The player's own arms as the player sees them: a model of their own (Resources/FirstPerson/Arms), the same hands as the body's, with
// real joints. Nothing is copied from the body's arms. Each frame the view says where a hand is and how it is turned; the arm is
// solved back from there to a shoulder beside and below the eye: the elbow swings about the line from shoulder to wrist to the place
// that keeps the wrist straightest, the forearm takes the hand's roll along its length, and the fingers bend at their own joints.
// All positions are metres in the view's own space: x right, y up, z ahead, the eye at zero.
// The model's rest pose: arms straight ahead, palms down. Everything else (joint centres, lengths, which way a finger bends) is
// measured from the model's bind poses, so a better mesh on the same bones needs no change here.
public sealed class FirstPersonArms
{
    public const string Path="FirstPerson/Arms";
    // The hands are the body's own, broad and short in the finger (Art/FirstPerson/body.py): half of what a fist covers of a handle, and
    // how much thicker a handle may be shown in them than in a grown man's hand.
    public const float FistHalf=.056f,Broad=1.2f;
    public static readonly string[] Digits={"Thumb","Index","Middle","Ring","Little"};
    static readonly string[] Parts={"Proximal","Intermediate","Distal"};

    public sealed class Side
    {
        public float s;                                    // -1 left, 1 right
        public int upper=-1,help=-1,lower=-1,twist=-1,cuff=-1,hand=-1;
        public readonly int[,] joint=new int[5,3];
        public readonly Vector3[] tip=new Vector3[5];
        // The hand at rest: along the fingers, toward the thumb, out of the back of the hand; the middle of the knuckle row.
        public Vector3 fingers,thumb,back,knuckles;
        public Vector3 shoulder,elbow,wrist;
        public float upperLength,foreLength,palm=.0140f;
        public readonly Vector3[,] axis=new Vector3[5,3];  // the way each joint bends (degrees positive: into the palm)
        // Bends asked for and shown, degrees.
        public readonly float[,] want=new float[5,3],bend=new float[5,3];
        public readonly float[] spread=new float[5];public float wantSpread;
        // How far the little finger's side of the palm is cupped round what is held (0 to 1), asked for and shown.
        public float wantCup,cup;
        public float swivel;public bool settled;
        // Results, for whoever hangs something on the arm and for trials.
        public Vector3 elbowAt,wristAt,shoulderAt;public Quaternion handTurn=Quaternion.identity,foreTurn=Quaternion.identity,upperTurn=Quaternion.identity;
        public float wristBent,short_;
        // Where a hand slipping round a handle was the frame before.
        // 1 at rest: the elbow then comes back to where it hangs, wherever the last blow left it.
        public float slantMost=20,calm;public float[] core;
    }
    public readonly Side Left=new(){s=-1},Right=new(){s=1};
    public Side Of(int i)=>i==0?Left:Right;
    public readonly SkinnedMeshRenderer Skin;
    public readonly Transform[] Bones;
    readonly Vector3[] restAt,restSize;readonly Quaternion[] restTurn;
    readonly Dictionary<string,int> index=new();
    public int Index(string bone)=>index.TryGetValue(bone,out int i)?i:-1;
    public bool Valid {get;}

    public FirstPersonArms(Transform root)
    {
        var source=Resources.Load<GameObject>(Path);
        var skin=source?source.GetComponentInChildren<SkinnedMeshRenderer>():null;
        if(!skin || !skin.sharedMesh)return;
        // Bind poses to the model's own root: its axes are the view's.
        var place=source.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
        var binds=skin.sharedMesh.bindposes;int n=skin.bones.Length;
        Bones=new Transform[n];restAt=new Vector3[n];restTurn=new Quaternion[n];restSize=new Vector3[n];
        for(int i=0;i<n;i++)
        {
            var m=place*binds[i].inverse;string name=skin.bones[i].name;
            restAt[i]=m.GetColumn(3);restTurn[i]=Quaternion.LookRotation(m.GetColumn(2),m.GetColumn(1));restSize[i]=m.lossyScale;
            // Every bone hangs from the view itself, so the view's own squash (its lens) reaches them all alike.
            var t=new GameObject(name).transform;t.SetParent(root,false);
            t.localPosition=restAt[i];t.localRotation=restTurn[i];t.localScale=restSize[i];
            Bones[i]=t;index[name]=i;
        }
        Skin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
        Skin.sharedMesh=skin.sharedMesh;Skin.bones=Bones;Skin.rootBone=root;Skin.sharedMaterials=skin.sharedMaterials;
        Skin.updateWhenOffscreen=true;Skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Valid=Measure(Left,"Left") && Measure(Right,"Right");
    }
    bool Measure(Side a,string s)
    {
        a.upper=Index(s+"UpperArm");a.lower=Index(s+"LowerArm");a.hand=Index(s+"Hand");a.help=Index(s+"ElbowHelp");a.twist=Index(s+"ForearmTwist");a.cuff=Index(s+"WristHelp");
        if(a.upper<0 || a.lower<0 || a.hand<0)return false;
        for(int d=0;d<5;d++)for(int j=0;j<3;j++)
        {
            a.joint[d,j]=Index(s+Digits[d]+Parts[j]);
            if(a.joint[d,j]<0)return false;
        }
        a.shoulder=restAt[a.upper];a.elbow=restAt[a.lower];a.wrist=restAt[a.hand];
        a.upperLength=(a.elbow-a.shoulder).magnitude;a.foreLength=(a.wrist-a.elbow).magnitude;
        Vector3 I=restAt[a.joint[1,0]],M=restAt[a.joint[2,0]],R=restAt[a.joint[3,0]],L=restAt[a.joint[4,0]];
        a.knuckles=(I+M+R+L)*.25f;
        a.fingers=(a.knuckles-a.wrist).normalized;
        a.thumb=Vector3.ProjectOnPlane(I-L,a.fingers).normalized;
        a.back=Vector3.Cross(a.fingers,a.thumb)*a.s;            // right hand palm down: ahead x left = up
        if(a.back.y<0)a.back=-a.back;
        for(int d=0;d<5;d++)
        {
            for(int j=0;j<3;j++)
            {
                var from=restAt[a.joint[d,j]];var to=j<2?restAt[a.joint[d,j+1]]:from+(from-restAt[a.joint[d,1]]);
                if(j==2){int t=Index(s+Digits[d]+"Tip");to=t>=0?restAt[t]:from+(from-restAt[a.joint[d,1]]).normalized*.024f;a.tip[d]=to;}
                var along=(to-from).normalized;
                // A finger folds straight into the palm. The thumb comes across it, toward the little finger's side and under.
                var into=d>0?-a.back:j==0?(-a.back*.85f-a.thumb*.5f).normalized:(-a.thumb*.8f-a.back*.55f+a.fingers*.1f).normalized;
                a.axis[d,j]=Vector3.Cross(along,into).normalized;
            }
        }
        return true;
    }
    // ---- What a hand holds ------------------------------------------------------------------------------------------------
    // A round handle of this half-thickness in the closed hand, in the model's rest space: a point of its middle line and its way
    // toward the thumb. It lies across the palm just short of the knuckles, slanting from under the index finger to the heel. The steeper it
    // slants the further out it lies: the index finger takes it further along, and the short little finger still gets round it.
    public static void Handle(Side a,float r,float slant,out Vector3 at,out Vector3 line)
    {
        line=(a.thumb*Mathf.Cos(slant*Mathf.Deg2Rad)+a.fingers*Mathf.Sin(slant*Mathf.Deg2Rad)).normalized;
        at=a.knuckles-a.fingers*Mathf.Lerp(.004f,.014f,Mathf.InverseLerp(.008f,.03f,r))+a.fingers*Mathf.Clamp((slant-30)*.0006f,0,.010f)-a.back*(a.palm+r);
    }
    // The turn of a hand that has the handle's line along up and its knuckles toward edge (rolled round the handle by roll degrees),
    // and where its wrist then is when the handle's point is at grip.
    public static Quaternion Seat(Side a,float r,float slant,Vector3 grip,Vector3 up,Vector3 edge,float roll,out Vector3 wrist)
    {
        Handle(a,r,slant,out var at,out var line);
        var front=Vector3.ProjectOnPlane(a.fingers,line).normalized;
        var to=Quaternion.AngleAxis(roll,up)*Vector3.ProjectOnPlane(edge,up).normalized;
        if(to.sqrMagnitude<.5f)to=Vector3.ProjectOnPlane(Vector3.forward,up).normalized;
        var turn=Quaternion.LookRotation(to,up)*Quaternion.Inverse(Quaternion.LookRotation(front,line));
        wrist=grip-turn*(at-a.wrist);
        return turn;
    }
    // ---- The arm --------------------------------------------------------------------------------------------------------------
    static readonly float[] tries=MakeTries();
    static readonly float[] deeper={1.5f,2};
    static float[] MakeTries(){var t=new float[25];for(int i=0;i<25;i++)t[i]=-84+7*i;return t;}
    // Lays an arm so its hand is at wrist, turned so. pole: where the elbow hangs when nothing else matters. low: how much the elbow is kept
    // out of the picture (0 to 1), half: the tangents of half the view.
    public void Lay(Side a,Vector3 shoulder,Vector3 wrist,Quaternion hand,Vector3 pole,Vector2 half,float dt)
    {
        float la=a.upperLength,lb=a.foreLength;
        // The shoulder gives before the arm is quite straight: a body leans into a long reach, and away from a hand held close.
        var to=wrist-shoulder;float far=to.magnitude,most=(la+lb)*.965f,least=.17f;
        a.short_=Mathf.Max(0,far-most);
        if(far>most)shoulder+=to*((far-most)/far);
        else if(far<least)shoulder-=to*((least-far)/Mathf.Max(.02f,far));
        to=wrist-shoulder;far=to.magnitude;
        var u=to/far;float cos=Mathf.Clamp((la*la+far*far-lb*lb)/(2*la*far),-1,1),ring=la*Mathf.Sqrt(1-cos*cos);
        var centre=shoulder+u*(la*cos);
        var down=Vector3.ProjectOnPlane(pole,u);if(down.sqrMagnitude<1e-4f)down=Vector3.ProjectOnPlane(Vector3.down,u);down.Normalize();
        var line=hand*a.fingers;
        float best=float.MaxValue,pick=0,soft=Mathf.Lerp(2600,1200,a.calm);
        foreach(float w in tries)
        {
            var elbow=centre+Quaternion.AngleAxis(w,u)*down*ring;var fore=(wrist-elbow)/lb;
            float bent=Vector3.Angle(fore,line),cost=bent*bent/900+w*w/soft;
            // Past what a wrist can do it is no longer a matter of taste.
            if(bent>55)cost+=(bent-55)*.35f;
            // An elbow in the picture is an arm across the picture.
            if(elbow.z>.05f){float up=elbow.y/(elbow.z*half.y)+1.25f;if(up>0)cost+=up*up*14;}
            // Nor may a forearm lie flat across the foot of it: the elbow hangs below the hand.
            float flat=.15f-(wrist.y-elbow.y);if(flat>0)cost+=flat*flat*650;
            float roll=Roll(a,fore,elbow,shoulder,hand);
            if(Mathf.Abs(roll)>95)cost+=(Mathf.Abs(roll)-95)*.06f;
            if(cost<best){best=cost;pick=w;}
        }
        // Where the wrist is near its end the elbow is quick about it.
        float hard=a.settled?Vector3.Angle(wrist-centre-Quaternion.AngleAxis(a.swivel,u)*down*ring,line):0;
        a.swivel=a.settled?Mathf.Lerp(a.swivel,pick,1-Mathf.Exp(-Mathf.Lerp(13,45,Mathf.InverseLerp(62,76,hard))*dt)):pick;a.settled=true;
        var at=centre+Quaternion.AngleAxis(a.swivel,u)*down*ring;
        Vector3 upper=(at-shoulder)/la,lower=(wrist-at)/lb;
        var crease=-(at-centre);if(crease.sqrMagnitude<1e-6f)crease=-down;
        a.upperTurn=Quaternion.LookRotation(upper,crease);
        var plain=Quaternion.LookRotation(lower,crease);
        float turn=Roll(a,lower,at,shoulder,hand)+Middle(a);
        a.foreTurn=plain*Quaternion.AngleAxis(turn*.16f,Vector3.forward);
        a.elbowAt=at;a.wristAt=wrist;a.shoulderAt=shoulder;a.handTurn=hand;a.wristBent=Vector3.Angle(lower,line);
        Put(a.upper,a.upperTurn,shoulder);
        Put(a.lower,a.foreTurn,at);
        if(a.help>=0)Put(a.help,Quaternion.Slerp(a.upperTurn,a.foreTurn,.5f),at);
        if(a.twist>=0)Put(a.twist,plain*Quaternion.AngleAxis(turn*.6f,Vector3.forward),at+lower*(restAt[a.twist]-a.elbow).magnitude);
        // Half of the hand's bend: the skin across the wrist goes round it in a curve.
        if(a.cuff>=0)Put(a.cuff,Quaternion.Slerp(plain*Quaternion.AngleAxis(turn*.6f,Vector3.forward),hand,.5f),wrist);
        Put(a.hand,hand,wrist);
        for(int d=0;d<5;d++)
        {
            var r=hand;var p=wrist+hand*(restAt[a.joint[d,0]]+(d==4?Cup(a)*a.cup:Vector3.zero)-a.wrist);
            for(int j=0;j<3;j++)
            {
                if(j==0 && a.spread[d]!=0)r*=Quaternion.AngleAxis(a.spread[d]*a.s,a.back);
                r*=Quaternion.AngleAxis(a.bend[d,j],a.axis[d,j]);
                Put(a.joint[d,j],r,p);
                if(j<2)p+=r*(restAt[a.joint[d,j+1]]-restAt[a.joint[d,j]]);
            }
        }
    }
    // The short little finger gets round a handle because its knuckle comes in under the palm.
    static Vector3 Cup(Side a)=>-a.back*.0085f-a.fingers*.004f+a.thumb*.002f;
    // Palm down is the end of the forearm's turn; its middle is the thumb upward.
    static float Middle(Side a)=>-80*a.s;
    // How far the hand is rolled on the forearm from the middle of its range, degrees.
    static float Roll(Side a,Vector3 fore,Vector3 elbow,Vector3 shoulder,Quaternion hand)
    {
        var crease=Vector3.ProjectOnPlane(shoulder-elbow,fore);if(crease.sqrMagnitude<1e-6f)return 0;
        var q=Quaternion.Inverse(Quaternion.LookRotation(fore,crease))*hand;
        q=Quaternion.Inverse(Quaternion.FromToRotation(Vector3.forward,q*Vector3.forward))*q;
        var y=q*Vector3.up;
        return Mathf.DeltaAngle(Middle(a),Mathf.Atan2(-y.x,y.y)*Mathf.Rad2Deg);
    }
    void Put(int bone,Quaternion turn,Vector3 at)
    {
        Bones[bone].localPosition=at;Bones[bone].localRotation=turn*restTurn[bone];
    }
    // Where a point of a bone's rest pose is now (view space), for what is worn or hung on the arm.
    public Vector3 Point(int bone,Vector3 rest)=>Bones[bone].localPosition+Bones[bone].localRotation*Quaternion.Inverse(restTurn[bone])*(rest-restAt[bone]);
    public Vector3 RestAt(int bone)=>restAt[bone];

    // ---- Fingers ----------------------------------------------------------------------------------------------------------------
    // Set shapes of the hand: bends of knuckle, middle and end joint for the thumb and the four fingers.
    public static readonly float[] Fist={24,38,42, 82,98,58, 84,100,60, 86,100,60, 88,98,58};
    public static readonly float[] Loose={6,10,12, 22,26,14, 28,32,18, 33,36,20, 37,38,22};
    public static readonly float[] Flat={-4,2,2, 3,5,3, 2,5,3, 3,6,3, 5,8,4};
    public static readonly float[] Spell={-12,8,14, 8,24,16, 24,34,20, 38,42,24, 46,46,28};
    public static readonly float[] Point_={26,34,36, 2,6,4, 78,96,56, 84,98,58, 86,98,58};
    // Three fingers on a string: nearly straight at the knuckles, bent at the next two joints. The thumb and the little finger keep out of it.
    public static readonly float[] Hook={30,34,30, 22,78,44, 22,82,46, 26,80,46, 62,96,58};
    // Where a string lies in those fingers, in the hand's rest space: in the bend of the last joint of the first two, on the palm's side. The
    // arrow's end is between them.
    public Vector3 InHook(Side a,float[] shape)
    {
        var sum=Vector3.zero;
        for(int d=1;d<3;d++)
        {
            var q=Quaternion.identity;var p=restAt[a.joint[d,0]];
            for(int j=0;j<2;j++){q*=Quaternion.AngleAxis(shape[d*3+j],a.axis[d,j]);p+=q*(restAt[a.joint[d,j+1]]-restAt[a.joint[d,j]]);}
            q*=Quaternion.AngleAxis(shape[d*3+2]*.5f,a.axis[d,2]);sum+=p-q*a.back*.0125f;
        }
        return sum*.5f;
    }
    public static readonly float[] Palm={-8,6,8, 12,16,10, 13,17,10, 16,20,12, 20,24,14};
    public static void Shape(Side a,float[] shape,float share=1)
    {
        for(int d=0;d<5;d++)for(int j=0;j<3;j++)a.want[d,j]=Mathf.Lerp(a.want[d,j],shape[d*3+j],share);
        a.wantSpread=Mathf.Lerp(a.wantSpread,shape.Length>15?shape[15]:0,share);
        a.wantCup=Mathf.Lerp(a.wantCup,shape.Length>16?shape[16]:0,share);
        a.core=shape.Length>23 && share==1?shape:null;
    }
    // Between one bend and the next a thumb would pass through what it holds: it is lifted over it.
    public void Over(Side a)
    {
        var c=a.core;if(c==null || c[17]<=0)return;
        var at=new Vector3(c[18],c[19],c[20]);var line=new Vector3(c[21],c[22],c[23]);float need=c[17]+Lift;
        Vector3 r0=restAt[a.joint[0,0]],r1=restAt[a.joint[0,1]],r2=restAt[a.joint[0,2]];
        for(int n=0;n<14;n++)
        {
            var q=Quaternion.AngleAxis(a.spread[0]*a.s,a.back)*Quaternion.AngleAxis(a.bend[0,0],a.axis[0,0]);var p=r0+q*(r1-r0);
            q*=Quaternion.AngleAxis(a.bend[0,1],a.axis[0,1]);var m=p+q*(r2-r1);q*=Quaternion.AngleAxis(a.bend[0,2],a.axis[0,2]);var end=m+q*(a.tip[0]-r2);
            float near=1;for(int i=0;i<4;i++){var v=(i==0?Vector3.Lerp(p,m,.6f):Vector3.Lerp(m,end,(i-1)*.5f))-at;v-=line*Vector3.Dot(v,line);near=Mathf.Min(near,v.magnitude);}
            if(near>=need)return;
            a.bend[0,0]-=2.5f;
        }
    }
    public const float Lift=.0050f;
    public static void Ease(Side a,float rate,float dt)
    {
        float k=1-Mathf.Exp(-rate*dt);
        for(int d=0;d<5;d++)for(int j=0;j<3;j++)a.bend[d,j]=Mathf.Lerp(a.bend[d,j],a.want[d,j],k);
        a.spread[0]=Mathf.Lerp(a.spread[0],a.wantSpread,k);a.cup=Mathf.Lerp(a.cup,a.wantCup,k);
    }
    // Closes a hand on a real handle: each joint in turn bends until the finger it moves lies on the surface. points: the handle's surface
    // about the held place, in this hand's rest space. The answer is a shape like those above.
    public float[] Close(Side a,List<Vector3> points,float r,Vector3 middle=default,Vector3 line=default)
    {
        coreAt=middle;coreLine=line;coreThick=0;
        // The thin of the handle, not what stands out from it: a knuckle bow or a ring measures as thick.
        if(line!=default && points.Count>0)
        {
            var away=new float[points.Count];for(int i=0;i<away.Length;i++){var v=points[i]-middle;away[i]=(v-line*Vector3.Dot(v,line)).magnitude;}
            System.Array.Sort(away);coreThick=Mathf.Min(r,away[away.Length/3])*.8f;
        }
        // The bends, the thumb's lean, the cup, and the middle line of what is held with how thick it is.
        var shape=new float[24];shape[17]=coreThick/.8f;for(int i=0;i<3;i++){shape[18+i]=middle[i];shape[21+i]=line[i];}
        // Bent further than 78 at its knuckle, the little finger leaves a ridge of skin standing on the back of the hand.
        float[] half={.0118f,.0127f,.0137f,.0132f,.0114f},limitK={48,92,94,96,78},limitM={58,108,110,110,108},limitE={70,66,66,66,64};
        // A finger closes in one plane: only the points beside that plane can stop it. (The thumb comes round, and is tried on all.)
        var beside=new List<Vector3>();
        Thumb(a,points,half[0]*.92f,limitK[0],limitM[0],limitE[0],shape);
        for(int d=1;d<5;d++)
        {
            float t=half[d]*.92f;var turn=Quaternion.identity;var p=restAt[a.joint[d,0]];
            if(d>0){beside.Clear();var out_=a.axis[d,0].normalized;foreach(var x in points)if(Mathf.Abs(Vector3.Dot(x-p,out_))<half[d]+.009f)beside.Add(x);}
            var near=d>0 && beside.Count>8?beside:points;
            shape[d*3]=Touch(a,near,d,0,p,turn,t,limitK[d],10);
            turn=Quaternion.AngleAxis(shape[d*3],a.axis[d,0]);p+=turn*(restAt[a.joint[d,1]]-restAt[a.joint[d,0]]);
            shape[d*3+1]=Touch(a,near,d,1,p,turn,t*.96f,limitM[d],d==0?6:24);
            turn*=Quaternion.AngleAxis(shape[d*3+1],a.axis[d,1]);p+=turn*(restAt[a.joint[d,2]]-restAt[a.joint[d,1]]);
            shape[d*3+2]=Mathf.Min(Touch(a,near,d,2,p,turn,t*.88f,limitE[d],d==0?4:12),shape[d*3+1]*.85f+12);
            // Joint by joint a short finger, or one out at the edge of the handle, can close past it and stand in the air: it looks for the bend
            // that lays it on. Where there is no handle left under it, it closes beside its neighbour.
            float off=Lies(a,near,d,half[d],shape[d*3],shape[d*3+1],shape[d*3+2],0,out _);
            if(off<.003f && inside<.001f)continue;
            off=Lay(a,near,d,half[d],limitK[d],limitM[d],limitE[d],shape);
            if(d<3)continue;
            float lost=Mathf.InverseLerp(.018f,.026f,off);
            for(int j=0;j<3;j++)shape[d*3+j]=Mathf.Lerp(shape[d*3+j],shape[d*3-3+j]+(j==0?8:0),lost);
            shape[16]*=1-lost;
        }
        return shape;
    }
    // How far the last two parts of a finger bent so are from the points (the end counts most), and how deep any of it is in them, metres.
    float Lies(Side a,List<Vector3> points,int d,float half,float b0,float b1,float b2,float cup,out float deep)
    {
        Vector3 r0=restAt[a.joint[d,0]],r1=restAt[a.joint[d,1]],r2=restAt[a.joint[d,2]];
        var from=r0+Cup(a)*cup;
        var q=Quaternion.AngleAxis(b0,a.axis[d,0]);var p1=from+q*(r1-r0);q*=Quaternion.AngleAxis(b1,a.axis[d,1]);var p2=p1+q*(r2-r1);
        q*=Quaternion.AngleAxis(b2,a.axis[d,2]);var end=p2+q*(a.tip[d]-r2);
        Vector3 w0=p1-from,w1=p2-p1,w2=end-p2;float l0=w0.sqrMagnitude,l1=w1.sqrMagnitude,l2=w2.sqrMagnitude,c0=1,c1=1,c2=1;
        foreach(var x in points)
        {
            var v=x-from;c0=Mathf.Min(c0,(v-w0*Mathf.Clamp(Vector3.Dot(v,w0)/l0,.3f,1)).sqrMagnitude);
            v=x-p1;c1=Mathf.Min(c1,(v-w1*Mathf.Clamp01(Vector3.Dot(v,w1)/l1)).sqrMagnitude);
            v=x-p2;c2=Mathf.Min(c2,(v-w2*Mathf.Clamp01(Vector3.Dot(v,w2)/l2)).sqrMagnitude);
        }
        c0=Mathf.Sqrt(c0)-half;c1=Mathf.Sqrt(c1)-half;c2=Mathf.Sqrt(c2)-half;
        // The surface alone does not say on which side of it a finger is: one that has gone in as far as the middle is through, not on.
        inside=Through(p1,p2,end);
        deep=inside*1.5f+Mathf.Max(0,-c0-.007f)+Mathf.Max(0,-c1-.009f)+Mathf.Max(0,-c2-.009f);
        // Flesh gives: a finger that only just touches looks as if it were held away.
        return Mathf.Max(0,c2+.006f)*.6f+Mathf.Max(0,c1+.006f)*.4f;
    }
    float Through(Vector3 p,Vector3 q,Vector3 end)
    {
        float sum=0;if(coreThick>0)for(int i=1;i<=4;i++)
        {
            var v=(i<3?Vector3.Lerp(p,q,i*.5f):Vector3.Lerp(q,end,(i-2)*.5f))-coreAt;v-=coreLine*Vector3.Dot(v,coreLine);sum+=Mathf.Max(0,coreThick-v.magnitude);
        }
        return sum;
    }
    // The middle line of the handle being closed on, and how near it is inside it (0: not known).
    Vector3 coreAt,coreLine;float coreThick,inside;
    List<Vector3> thin=new();
    float Lay(Side a,List<Vector3> all,int d,float half,float limitK,float limitM,float limitE,float[] shape)
    {
        // Roughly first on a few points, then closely on more.
        void Thin(int n){thin.Clear();float skip=Mathf.Max(1,all.Count/(float)n);for(float i=0;i<all.Count;i+=skip)thin.Add(all[(int)i]);}
        Thin(34);
        float best=float.MaxValue,off=1,k=0,m=0,e=0,u=0;
        void Try(float b0,float b1,float b2,float cup)
        {
            b0=Mathf.Clamp(b0,-4,limitK);b1=Mathf.Clamp(b1,0,limitM);b2=Mathf.Clamp(b2,0,limitE);
            float o=Lies(a,thin,d,half,b0,b1,b2,cup,out float deep);
            // As a finger bends by itself: the end joint with the middle one, and not far from the finger beside it.
            float cost=o*1.4f+deep*1.2f+Mathf.Abs(b2-b1*.6f)*.00003f+(d>1?(Mathf.Abs(b0-shape[d*3-3])+Mathf.Abs(b1-shape[d*3-2]))*.00002f:0)+cup*.0004f+Mathf.Max(0,b0-88)*.00004f;
            if(cost<best){best=cost;off=o;k=b0;m=b1;e=b2;u=cup;}
        }
        for(float b0=4;b0<=limitK+3;b0+=14)for(float b1=8;b1<=limitM;b1+=16)Try(b0,b1,b1*.6f+3,d==4?1:0);
        Thin(64);best=float.MaxValue;float x=k,y=m,z=e;
        Try(x,y,z,u);if(d==4){Try(x,y,z,.5f);Try(x,y,z,0);foreach(float c in deeper)for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)Try(x+i*10,y+j*10,z+j*6,c);}
        for(float step=8;step>=1;step*=.5f){x=k;y=m;z=e;for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)if(i!=0 || j!=0)Try(x+i*step,y+j*step,z+j*step*.6f,u);x=k;y=m;z=e;Try(x,y,z+step*1.5f,u);Try(x,y,z-step*1.5f,u);}
        shape[d*3]=k;shape[d*3+1]=m;shape[d*3+2]=e;if(d==4)shape[16]=u;
        return off;
    }
    // The thumb closes over the handle from the other side. How far it comes round and which way it leans is tried, and the way that leaves its
    // end lying on the handle, up beside the first fingers, is taken: a thumb that misses the handle only curls into the air.
    List<Vector3> reach=new(),few=new();
    // The same hands with a slate of their own, to be closed on something beside the game.
    public FirstPersonArms Beside(){var b=(FirstPersonArms)MemberwiseClone();b.thin=new();b.reach=new();b.few=new();return b;}
    void Thumb(Side a,List<Vector3> all,float t,float limitK,float limitM,float limitE,float[] shape)
    {
        // The ways are tried on a thinned surface, and only the one taken is laid on the whole of it.
        reach.Clear();few.Clear();float far=((a.tip[0]-restAt[a.joint[0,0]]).magnitude+.02f);far*=far;
        foreach(var x in all)if((x-restAt[a.joint[0,0]]).sqrMagnitude<far)reach.Add(x);
        if(reach.Count==0)reach.AddRange(all);
        int skip=Mathf.Max(1,reach.Count/70);for(int i=0;i<reach.Count;i+=skip)few.Add(reach[i]);
        var points=few;int way_=0;
        float Gap(Vector3 from,Vector3 to)
        {
            var way=to-from;float len=way.sqrMagnitude,close=1;
            foreach(var x in points){float k=Mathf.Clamp01(Vector3.Dot(x-from,way)/len);close=Mathf.Min(close,(x-from-way*k).sqrMagnitude);}
            return Mathf.Sqrt(close);
        }
        // A thumb whose root already lies on the handle opens away from it instead.
        float Opened(float most,int n)=>most<8 && a.s<0?most-n*7:most*(1-n*.3f);
        // How far the end of it is sunk in, measured from the handle's middle line: the surface is only points, and between them it reads as clear.
        // Only the second hand: its thumb is seen from the inside, where a sunk one is a sliver. The first hand's lies along the handle and stays.
        float Sunk(Vector3 from,Vector3 to)
        {
            float sum=0;if(coreThick>0 && a.s<0)for(int i=1;i<=3;i++)
            {
                var v=Vector3.Lerp(from,to,i/3f)-coreAt;v-=coreLine*Vector3.Dot(v,coreLine);sum+=Mathf.Max(0,coreThick/.8f+t*.25f-v.magnitude);
            }
            return sum;
        }
        float best=float.MaxValue;var root=restAt[a.joint[0,0]];
        for(int i=-3;i<=3;i++)
        {
            float w=i*11;var lean=Quaternion.AngleAxis(w*a.s,a.back);float most=Touch(a,points,0,0,root,lean,t,limitK,0);
            for(int n=0;n<4;n++)
            {
                if(n>0 && most<8 && a.s>0)break;float b0=Opened(most,n);
                var turn=lean*Quaternion.AngleAxis(b0,a.axis[0,0]);var p=root+turn*(restAt[a.joint[0,1]]-root);
                float b1=Touch(a,points,0,1,p,turn,t*.96f,limitM,4);
                turn*=Quaternion.AngleAxis(b1,a.axis[0,1]);var q=p+turn*(restAt[a.joint[0,2]]-restAt[a.joint[0,1]]);
                float b2=Mathf.Min(Touch(a,points,0,2,q,turn,t*.88f,limitE,2),b1*.85f+14);
                var end=q+turn*Quaternion.AngleAxis(b2,a.axis[0,2])*(a.tip[0]-restAt[a.joint[0,2]]);
                float cost=Mathf.Max(0,Gap(q,end)-t)*1.6f+Mathf.Max(0,Gap(Vector3.Lerp(q,end,.6f),end)-t)+Mathf.Max(0,Gap(p,q)-t)*.4f
                    -Vector3.Dot(end-root,a.thumb)*.16f-Vector3.Dot(end-root,a.fingers)*.05f+Mathf.Abs(w)*.00006f+(b1+b2)*.00003f+Through(p,q,end)*1.5f+Sunk(q,end)*1.2f;
                if(cost<best){best=cost;shape[15]=w;way_=n;}
            }
        }
        {
            var lean=Quaternion.AngleAxis(shape[15]*a.s,a.back);float b0=Opened(Touch(a,reach,0,0,root,lean,t,limitK,0),way_);
            var turn=lean*Quaternion.AngleAxis(b0,a.axis[0,0]);var p=root+turn*(restAt[a.joint[0,1]]-root);
            float b1=Touch(a,reach,0,1,p,turn,t*.96f,limitM,4);
            turn*=Quaternion.AngleAxis(b1,a.axis[0,1]);p+=turn*(restAt[a.joint[0,2]]-restAt[a.joint[0,1]]);
            shape[0]=b0;shape[1]=b1;shape[2]=Mathf.Min(Touch(a,reach,0,2,p,turn,t*.88f,limitE,2),b1*.85f+14);
        }
    }
    // The furthest a joint bends before the part beyond it (and what hangs on from it, held as it is) comes onto the points.
    float Touch(Side a,List<Vector3> points,int d,int j,Vector3 pivot,Quaternion turn,float thick,float limit,float least)
    {
        var from=restAt[a.joint[d,j]];var to=j<2?restAt[a.joint[d,j+1]]:a.tip[d];
        // How far into the surface it lies at this bend, metres.
        float Deep(float deg)
        {
            var q=turn*Quaternion.AngleAxis(deg,a.axis[d,j]);
            var end=pivot+q*(to-from);var way=end-pivot;float len=way.sqrMagnitude;
            float close=1;
            foreach(var x in points)
            {
                float k=Mathf.Clamp(Vector3.Dot(x-pivot,way)/len,.12f,1);
                close=Mathf.Min(close,(x-pivot-way*k).sqrMagnitude);
            }
            return thick-Mathf.Sqrt(close);
        }
        // A joint that already lies on the handle still folds round it, as long as it goes no deeper than flesh gives.
        float at=least,give=Mathf.Clamp(Deep(least),0,.005f)+.0010f;bool Meets(float deg)=>Deep(deg)>give;
        if(Meets(at))return at;
        for(float next=at+4;next<=limit;next+=4){if(Meets(next))break;at=next;}
        if(at+4>limit)return limit;
        for(float step=2;step>.4f;step*=.5f)if(!Meets(at+step))at+=step;
        return at;
    }
}
