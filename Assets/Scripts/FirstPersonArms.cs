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
    public const float FistHalf=.056f,Broad=.78f;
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
        public float swivel;public bool settled;
        // Results, for whoever hangs something on the arm and for trials.
        public Vector3 elbowAt,wristAt,shoulderAt;public Quaternion handTurn=Quaternion.identity,foreTurn=Quaternion.identity,upperTurn=Quaternion.identity;
        public float wristBent,short_,rolled,strain,within,tuck;public Quaternion given=Quaternion.identity;
        // The hand as it was asked for before it gave way: the elbow goes where that would be easiest, and the hand has less to give.
        public Quaternion wish=Quaternion.identity;public bool wished;
        // Where a hand slipping round a handle was the frame before.
        // 1 at rest: the elbow then comes back to where it hangs, wherever the last blow left it.
        public float slantMost=20,calm;
        // How far the hand is closed into a fist: the fingers drawn against each other (0 to 1), and the thumb turned to face them, degrees.
        public float wantGather,gather,wantTurned,turned;
        // ...and how far the short little finger's knuckle comes in under the palm to reach round (1: the usual).
        public float wantUnder=1,under=1;
        // ...and how much this is a fist round nothing (or in a fist weapon), whose knuckles stand in one row.
        public float wantRow,row;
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
        if(Valid && !closedEmpty){closedEmpty=true;Handle(Right,.0085f,0,out var at,out var line);Fist=Closed(Right,.0085f,at,line,true);}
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
    // How far behind the knuckles the handle lies: against the palm, where a fist closes on it, and not out in the fingers.
    const float Deep=.028f,PalmAt=.0085f;
    public static void Handle(Side a,float r,float slant,out Vector3 at,out Vector3 line)
    {
        line=(a.thumb*Mathf.Cos(slant*Mathf.Deg2Rad)+a.fingers*Mathf.Sin(slant*Mathf.Deg2Rad)).normalized;
        at=a.knuckles-a.fingers*Deep-a.back*(PalmAt+r);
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
    // ---- The wrist -------------------------------------------------------------------------------------------------------------
    // What a wrist does easily, degrees: closed on something it folds toward the palm and back some way, but tips sideways only a little, and further to the
    // little finger's side than the thumb's. Strain is a bend measured against those four: 1 at the edge of what is easy.
    public const float Flex=48,Back=55,Thumb=25,Little=45;
    public static float Strain(Side a,Vector3 fore,Quaternion hand,out float flex,out float side)
    {
        // The hand is bent the other way from where the forearm lies in it.
        var f=Quaternion.Inverse(hand)*fore.normalized;
        flex=Mathf.Atan2(Vector3.Dot(f,a.back),Vector3.Dot(f,a.fingers))*Mathf.Rad2Deg;
        side=-Mathf.Asin(Mathf.Clamp(Vector3.Dot(f,a.thumb),-1,1))*Mathf.Rad2Deg;
        float x=flex/(flex>0?Flex:Back),y=side/(side>0?Thumb:Little);
        return Mathf.Sqrt(x*x+y*y);
    }
    public static float Strain(Side a,Vector3 fore,Quaternion hand)=>Strain(a,fore,hand,out _,out _);
    // The least turn that brings a hand within so much strain, the forearm staying where it is.
    public static Quaternion Give(Side a,Vector3 fore,Quaternion hand,float limit)
    {
        float s=Strain(a,fore,hand,out float flex,out float side);if(s<=limit)return Quaternion.identity;
        flex*=limit/s*Mathf.Deg2Rad;side*=limit/s*Mathf.Deg2Rad;
        return Quaternion.FromToRotation(hand*((a.fingers*Mathf.Cos(flex)+a.back*Mathf.Sin(flex))*Mathf.Cos(side)-a.thumb*Mathf.Sin(side)),fore.normalized);
    }
    public static float Over(Side a,Vector3 fore,Quaternion hand,float limit)=>Quaternion.Angle(Quaternion.identity,Give(a,fore,hand,limit));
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
        var wish=a.wished?a.wish:hand;a.wished=false;
        float best=float.MaxValue,pick=0,soft=Mathf.Lerp(2600,1200,a.calm);
        foreach(float w in tries)
        {
            var elbow=centre+Quaternion.AngleAxis(w,u)*down*ring;var fore=(wrist-elbow)/lb;
            float bent=Strain(a,fore,wish),cost=bent*bent*3+w*w/soft;
            // Past what a wrist can do it is no longer a matter of taste.
            if(bent>.9f)cost+=(bent-.9f)*14;
            // An elbow in the picture is an arm across the picture.
            if(elbow.z>.05f){float up=elbow.y/(elbow.z*half.y)+1.25f;if(up>0)cost+=up*up*14;}
            // Nor may a forearm lie flat across the foot of it: the elbow hangs below the hand.
            float flat=.15f-(wrist.y-elbow.y);if(flat>0)cost+=flat*flat*Mathf.Lerp(260,650,a.calm);
            float roll=Roll(a,fore,elbow,shoulder,hand);
            if(Mathf.Abs(roll)>90)cost+=(Mathf.Abs(roll)-90)*.09f;
            if(cost<best){best=cost;pick=w;}
        }
        // Where the wrist is near its end the elbow is quick about it.
        float hard=a.settled?Strain(a,wrist-centre-Quaternion.AngleAxis(a.swivel,u)*down*ring,wish):0;
        bool ran=a.settled;
        a.swivel=a.settled?Mathf.Lerp(a.swivel,pick,1-Mathf.Exp(-Mathf.Lerp(Mathf.Lerp(20,13,a.calm),45,Mathf.InverseLerp(1,1.3f,hard))*dt)):pick;a.settled=true;
        var at=centre+Quaternion.AngleAxis(a.swivel,u)*down*ring;
        Vector3 upper=(at-shoulder)/la,lower=(wrist-at)/lb;
        var crease=-(at-centre);if(crease.sqrMagnitude<1e-6f)crease=-down;
        a.upperTurn=Quaternion.LookRotation(upper,crease);
        var plain=Quaternion.LookRotation(lower,crease);
        // How far round the hand is, followed on from where it was; what a forearm cannot twist the whole arm turns with it, from the shoulder.
        float round=Roll(a,lower,at,shoulder,hand);if(ran)round=a.rolled+Mathf.DeltaAngle(a.rolled,round);if(Mathf.Abs(round)>270)round-=360*Mathf.Sign(round);a.rolled=round;
        float held=Mathf.Clamp(round*a.s,-100,90)*a.s;a.within=ran?Mathf.MoveTowards(a.within,held,900*dt):held;
        var spin=Quaternion.AngleAxis(round-a.within,Vector3.forward);plain*=spin;a.upperTurn*=Quaternion.Slerp(Quaternion.identity,spin,.6f);
        float turn=a.within+Middle(a);
        a.foreTurn=plain*Quaternion.AngleAxis(turn*.16f,Vector3.forward);
        a.elbowAt=at;a.wristAt=wrist;a.shoulderAt=shoulder;a.handTurn=hand;a.wristBent=Vector3.Angle(lower,hand*a.fingers);a.strain=Strain(a,lower,hand);
        Put(a.upper,a.upperTurn,shoulder);
        Put(a.lower,a.foreTurn,at);
        if(a.help>=0)Put(a.help,Quaternion.Slerp(a.upperTurn,a.foreTurn,.5f),at);
        if(a.twist>=0)Put(a.twist,plain*Quaternion.AngleAxis(turn*.6f,Vector3.forward),at+lower*(restAt[a.twist]-a.elbow).magnitude);
        // Half of the hand's bend: the skin across the wrist goes round it in a curve.
        if(a.cuff>=0)Put(a.cuff,Quaternion.Slerp(plain*Quaternion.AngleAxis(turn*.6f,Vector3.forward),hand,.5f),wrist);
        Put(a.hand,hand,wrist);
        for(int d=0;d<5;d++)
        {
            var r=hand;var p=wrist+hand*(restAt[a.joint[d,0]]+Gather(a,d,a.under,a.row)*a.gather-a.wrist);
            for(int j=0;j<3;j++)
            {
                if(j==0 && a.spread[d]!=0)r*=Quaternion.AngleAxis(a.spread[d]*a.s,a.back);
                r*=Quaternion.AngleAxis(a.bend[d,j],a.axis[d,j]);
                if(d==0){if(j==0)r*=Quaternion.AngleAxis(a.turned*a.s,Along(a,0));}
                else if(j<2)r*=Quaternion.AngleAxis((j==0?Tilt[d]:Tilt[d]*2)*a.gather*(1-a.row)*a.s,a.back);
                Put(a.joint[d,j],r,p);
                if(j<2)p+=r*(restAt[a.joint[d,j+1]]-restAt[a.joint[d,j]]);
            }
        }
    }
    // In a fist the fingers lie against each other: their knuckles come together and they lean toward the middle finger.
    static readonly float[] Draw={0,-.0115f,0,.0110f,.0180f},Tilt={0,-6,0,6,10};
    // Row, RowIn, RowBack: the same for a fist round nothing. The hand's and gloves' skin and the fist weapons are made for these numbers
    // (Art/FirstPerson/forge/STATUS.md): change them in both places or the little finger droops out of its row.
    static readonly float[] Row={0,-.008f,0,.009f,.022f};const float RowIn=.002f,RowBack=.007f;
    static Vector3 Gather(Side a,int d,float under,float row)
    {
        var held=a.thumb*Draw[d]-(d==4?a.fingers*.016f*under+a.back*.010f:d==3?a.fingers*.003f:Vector3.zero);
        return row<=0?held:Vector3.Lerp(held,a.thumb*Row[d]-(d==4?a.back*RowIn+a.fingers*RowBack:Vector3.zero),row);
    }
    Vector3 Along(Side a,int d)=>(restAt[a.joint[d,1]]-restAt[a.joint[d,0]]).normalized;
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
    // An empty fist is closed as one round a handle is (the numbers stand only until the first arms are made).
    public static float[] Fist {get;private set;}={24,38,42, 82,98,58, 84,100,60, 86,100,60, 78,98,58};
    static bool closedEmpty;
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
        a.wantGather=Mathf.Lerp(a.wantGather,shape.Length>16?shape[16]:0,share);a.wantTurned=Mathf.Lerp(a.wantTurned,shape.Length>17?shape[17]:0,share);a.wantUnder=Mathf.Lerp(a.wantUnder,shape.Length>18?shape[18]:1,share);
        a.wantRow=Mathf.Lerp(a.wantRow,shape.Length>19?shape[19]:0,share);
    }
    public static void Ease(Side a,float rate,float dt)
    {
        float k=1-Mathf.Exp(-rate*dt);
        for(int d=0;d<5;d++)for(int j=0;j<3;j++)a.bend[d,j]=Mathf.Lerp(a.bend[d,j],a.want[d,j],k);
        a.spread[0]=Mathf.Lerp(a.spread[0],a.wantSpread,k);a.gather=Mathf.Lerp(a.gather,a.wantGather,k);a.turned=Mathf.Lerp(a.turned,a.wantTurned,k);a.under=Mathf.Lerp(a.under,a.wantUnder,1-Mathf.Exp(-6*rate*dt));a.row=Mathf.Lerp(a.row,a.wantRow,k);
    }
    // ---- A fist ---------------------------------------------------------------------------------------------------------------------
    // Closes a hand on a handle as a hand does: all four fingers go round it together, each joint as far from its middle line as the finger is
    // thick, and the thumb comes over them from the other side. r: half its thickness; at, line: a point of its middle line and its way toward the
    // thumb, in this hand's rest space. The answer is a shape like those above.
    static readonly float[,] girth={{.0140f,.0118f,.0100f,.0080f},{.0130f,.0128f,.0118f,.0088f},{.0140f,.0136f,.0125f,.0096f},{.0135f,.0133f,.0122f,.0092f},{.0118f,.0116f,.0102f,.0074f}};
    static readonly float[] Folded={0,0,0, 82,98,58, 84,100,60, 86,100,60, 88,98,58};
    const float ThumbOver=.020f,Flesh=.0015f;
    public float[] Closed(Side a,float r,Vector3 at,Vector3 line,bool empty=false)
    {
        var shape=new float[20];shape[16]=1;shape[18]=1;shape[19]=empty?1:0;
        // Where the first two fingers end up, for the thumb to lie on.
        var on=new Vector3[3,4];
        for(int d=1;d<5;d++)
        {
            var side=a.thumb;Vector3 k=restAt[a.joint[d,0]]+Gather(a,d,shape[18],shape[19]);
            var c=at+line*(Vector3.Dot(k-at,side)/Vector3.Dot(line,side));
            // In the finger's own plane: x along the open fingers, y out of the palm.
            Vector2 F(Vector3 v)=>new(Vector3.Dot(v,a.fingers),-Vector3.Dot(v,a.back));
            var mid=F(c-k);var p=Vector2.zero;float turned=0,rest=0,off=0;
            for(int j=0;j<3;j++)
            {
                var from=restAt[a.joint[d,j]];var to=j<2?restAt[a.joint[d,j+1]]:a.tip[d];
                var open=F(to-from);float len=open.magnitude,flat=Mathf.Atan2(open.y,open.x)*Mathf.Rad2Deg;
                float ring=r+girth[d,j+1]-Flesh;var v=mid-p;float away=v.magnitude;
                float cos=Mathf.Clamp((len*len+away*away-ring*ring)/(2*len*Mathf.Max(1e-4f,away)),-1,1);
                float way=Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg-Mathf.Acos(cos)*Mathf.Rad2Deg;
                float bend=way-flat-(turned-rest);
                bend=Mathf.Clamp(Mathf.DeltaAngle(0,bend),j==0?0:12,j==0?90:j==1?112:76);
                // Round nothing the fingers fold as far as the skin was shaped for: tips in the palm.
                if(empty)bend=Folded[d*3+j];
                shape[d*3+j]=bend;turned+=bend+(flat-rest);rest=flat;
                float w=turned*Mathf.Deg2Rad;p+=new Vector2(Mathf.Cos(w),Mathf.Sin(w))*len;off=Mathf.Max(off,j>0?(p-mid).magnitude-ring:0);
                if(d<3){if(j==0)on[d,0]=k;on[d,j+1]=k+a.fingers*p.x-a.back*p.y+side*(Vector3.Dot(to-restAt[a.joint[d,0]],side)*.3f);}
            }
            // The little finger is too short for some handles from where it stands: its knuckle comes further in, and it closes again.
            if(d==4 && !empty && off>.0015f && shape[18]<3.4f){shape[18]+=.15f;d--;}
        }
        FistThumb(a,r,at,line,on,shape);
        return shape;
    }
    static float Apart(Vector3 p,Vector3 a,Vector3 b){var w=b-a;return (p-a-w*Mathf.Clamp01(Vector3.Dot(p-a,w)/Mathf.Max(1e-8f,w.sqrMagnitude))).magnitude;}
    // The thumb goes round the handle the other way and closes over the first fingers. Every way it can come is weighed: it lies on what is under
    // it, goes through nothing, and ends over the forefinger.
    void FistThumb(Side a,float r,Vector3 at,Vector3 line,Vector3[,] on,float[] shape)
    {
        Vector3 r0=restAt[a.joint[0,0]],r1=restAt[a.joint[0,1]],r2=restAt[a.joint[0,2]],r3=a.tip[0],along=Along(a,0);
        float best=float.MaxValue;var pick=new float[5];var now=new float[5];
        float target=Vector3.Dot(on[1,2]-at,a.thumb)-ThumbOver;
        float Cost(float[] x)
        {
            for(int i=0;i<5;i++)x[i]=Mathf.Clamp(x[i],LeastThumb[i],MostThumb[i]);
            var q=Quaternion.AngleAxis(x[0]*a.s,a.back)*Quaternion.AngleAxis(x[1],a.axis[0,0])*Quaternion.AngleAxis(x[2]*a.s,along);var p1=r0+q*(r1-r0);
            q*=Quaternion.AngleAxis(x[3],a.axis[0,1]);var p2=p1+q*(r2-r1);q*=Quaternion.AngleAxis(x[4],a.axis[0,2]);var p3=p2+q*(r3-r2);
            float cost=0;
            for(int i=0;i<7;i++)
            {
                var p=i<2?Vector3.Lerp(r0,p1,.55f+.45f*i):i<4?Vector3.Lerp(p1,p2,(i-1)*.5f):Vector3.Lerp(p2,p3,(i-3)/3f);
                float t=i<2?Mathf.Lerp(girth[0,0],girth[0,1],i):i<4?Mathf.Lerp(girth[0,1],girth[0,2],(i-1)*.5f):Mathf.Lerp(girth[0,2],girth[0,3],(i-3)/3f);
                var v=p-at;v-=line*Vector3.Dot(v,line);float gap=v.magnitude-r-t;
                for(int d=1;d<3;d++)for(int j=0;j<3;j++)gap=Mathf.Min(gap,Apart(p,on[d,j],on[d,j+1])-t-(girth[d,j]+girth[d,j+1])*.5f);
                // The palm is under the root of it.
                cost+=Mathf.Max(0,-gap-.0015f)*(i<2?2:4)+(i>=4?Mathf.Max(0,gap)*(i-3)*.45f:i>1?Mathf.Max(0,gap)*.3f:0);
            }
            float end=Vector3.Dot(p3-at,a.thumb);
            // It crosses the front of the fist, and its nail looks away from it.
            var nail=q*Vector3.Cross(a.axis[0,2],r3-r2).normalized;var outward=p3-at;outward-=line*Vector3.Dot(outward,line);
            cost+=Mathf.Abs(end-target)*.5f+Mathf.Max(0,Vector3.Dot(nail,outward.normalized)+.55f)*.010f-Vector3.Dot(p3-r0,a.fingers)*.12f;
            cost+=(Mathf.Abs(x[0])*2.2f+Mathf.Abs(x[2])*.6f+Mathf.Max(0,x[3]-45)+Mathf.Max(0,x[4]-50))*.00004f+Mathf.Abs(x[3]-x[4])*.00008f;
            return cost;
        }
        void Try(float[] x){float c=Cost(x);if(c<best){best=c;x.CopyTo(pick,0);}}
        for(float w=-40;w<=40;w+=20)for(float b=0;b<=75;b+=15)for(float t=-20;t<=60;t+=20)for(float m=5;m<=65;m+=20)for(float e=5;e<=65;e+=20){now[0]=w;now[1]=b;now[2]=t;now[3]=m;now[4]=e;Try(now);}
        for(float step=10;step>.6f;step*=.6f)for(int round=0;round<3;round++)for(int i=0;i<5;i++)for(int g=-1;g<=1;g+=2){pick.CopyTo(now,0);now[i]+=g*step;Try(now);}
        shape[15]=pick[0];shape[0]=pick[1];shape[17]=pick[2];shape[1]=pick[3];shape[2]=pick[4];
    }
    static readonly float[] LeastThumb={-45,-10,-30,0,0},MostThumb={45,80,60,65,75};
}
