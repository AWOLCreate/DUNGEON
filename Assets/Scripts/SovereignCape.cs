using System;
using System.Collections.Generic;
using System.Text;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

// The king's cloth: the mantle that hangs from his shoulders, and the heraldic fall at his belt. A sheet of points with
// weight, held together by its own weave, that the air pushes against. So it trails when he strides, lags and wraps when he
// turns, opens like a sail when he leaps, pools on the floor when he kneels, and never quite stops moving. The blue fire
// stirs it harder. It lies on his own plates and is held off by his sword: SovereignBody knows how far every point is from
// the steel, whichever way he is bent.
// The points carry the authored mesh (SovereignImport lays the weights), so the velvet, its gold hem and its folds are the
// model's own. It is only seen: nothing else collides with it and it changes nothing in the fight.
public sealed class SovereignCape : MonoBehaviour
{
    [Header("Laid by the importer: upright, in metres, as he stands in the rest pose")]
    public int across,down;
    [Tooltip("Rows held fast by what it hangs from.")] public int held=2;
    public string hung="Chest";
    [Tooltip("Worn before him, not behind him.")] public bool fore;
    public Mesh live;
    public Vector3[] rest={};
    public Quaternion[] turn={};
    [Tooltip("How far each point keeps from the plates: its folds and its lining lie between.")] public float[] clear={};
    [Tooltip("From the space of the bone it hangs from to the rest pose.")] public Matrix4x4 hanger;
    public TextAsset body;public string[] solids={};public Matrix4x4[] seats={};
    [Tooltip("The front of the mail skirt, three strips of it, which stretches between his thighs: the fall lies over it.")] public Vector3[] skirt={};
    [Tooltip("How much of each hangs on his hips and on each thigh.")] public Vector3[] skirtOn={};
    [Header("Feel")]
    [Tooltip("How much longer than the model the lower half is, to trail on the floor behind him.")] [Range(1,1.5f)] public float train=1.16f;
    [Tooltip("How hard the air holds the sheet. Higher: slower, wider billows.")] [Range(0,12)] public float sail=1.7f;
    [Range(0,3)] public float drag=.25f;
    [Tooltip("How much of his own way over the floor it is simply carried along: the rest it feels.")] [Range(0,1)] public float carried=0;
    public float gravity=9.8f;
    [Tooltip("Metres a second of moving air: at rest, and once he is unbound.")] public float draught=1.1f,storm=3.0f;
    [Range(1,12)] public int passes=5;
    const float Tick=1f/120;
    KistaSovereign king;Transform bone,root,neck;Transform[] limbs;
    Transform[] nodes;float left,floorAt,clock,wind,size=1;Vector3 stood,owed;Quaternion faced;bool laid;
    NativeArray<float3> at,was,push,pinWas,pinNow,webWas,webNow;NativeArray<int2> tie;NativeArray<float2> give;NativeArray<float> length,tether,room,floor,depth,told;
    NativeArray<quaternion> face;NativeArray<Solid> solid;
    // For the trials.
    public float Travel {get;private set;}
    // Metres a second it moves on the whole: what it is heard by.
    public float Speed {get;private set;}
    float span;
    public float Worst {get;private set;}
    public Vector3 Hem=>laid?(Vector3)at[(down-1)*across+across/2]:transform.position;
    public Vector3 Point(int column,int row)=>at[row*across+column];
    // How deep in his plates a point of the world lies, in metres, and in which of them; the sword is not one of them.
    public float Buried(Vector3 point,out string plate)
    {
        float worst=0;plate="";if(form==null)return 0;
        for(int i=0;i<solids.Length;i++)
        {
            if(solids[i]=="Sword")continue;
            float d=-form.At(form.Find(solids[i]),((Matrix4x4)solid[i].now).MultiplyPoint3x4(point));if(d>worst){worst=d;plate=solids[i];}
        }
        return worst;
    }
    SovereignBody form;

    public void Bind(KistaSovereign by,MonsterMotion m)
    {
        king=by;bone=m.Joint(hung);root=m.Joint("Root");neck=m.Joint("Mask");
        int n=across*down;if(n==0 || rest.Length!=n || !bone || !body || !live)return;
        Free();
        size=((Vector3)(bone.localToWorldMatrix*hanger.inverse).GetColumn(1)).magnitude;
        nodes=new Transform[n];
        for(int i=0;i<n;i++){nodes[i]=new GameObject("Weave").transform;nodes[i].SetParent(by.transform,false);nodes[i].localScale=Vector3.one*(size/by.transform.lossyScale.x);}
        NativeArray<T> New<T>(int count) where T:struct=>new(count,Allocator.Persistent);
        at=New<float3>(n);was=New<float3>(n);push=New<float3>(n);pinWas=New<float3>(across*held);pinNow=New<float3>(across*held);webWas=New<float3>(skirt.Length);webNow=New<float3>(skirt.Length);
        tether=New<float>(n);room=New<float>(n);floor=New<float>(across);told=New<float>(2);face=New<quaternion>(n);
        for(int i=0;i<n;i++)room[i]=clear[i];
        form=new SovereignBody(body);limbs=new Transform[solids.Length];solid=New<Solid>(solids.Length);
        depth=new NativeArray<float>(form.Depth,Allocator.Persistent);
        for(int i=0;i<solids.Length;i++)
        {
            var p=form.Find(solids[i]);limbs[i]=m.Joint(solids[i]);
            // A heel is narrower than the weave is wide: the mantle keeps far enough off it not to be pierced between two points.
            bool blade=solids[i]=="Sword",heel=!fore && (solids[i].StartsWith("Foot") || solids[i].StartsWith("Shin"));
            solid[i]=new Solid{min=p.min,cell=p.cell,n=p.n,from=p.from,more=blade?.05f:heel?.07f:0,most=blade?.03f:fore?.10f:.07f};
        }
        Weave();
        var r=GetComponent<SkinnedMeshRenderer>();r.sharedMesh=live;r.bones=nodes;r.rootBone=root;r.updateWhenOffscreen=true;
        Lay();
    }
    void Free()
    {
        laid=false;if(!at.IsCreated)return;
        at.Dispose();was.Dispose();push.Dispose();pinWas.Dispose();pinNow.Dispose();webWas.Dispose();webNow.Dispose();tie.Dispose();give.Dispose();length.Dispose();tether.Dispose();
        room.Dispose();floor.Dispose();depth.Dispose();told.Dispose();face.Dispose();solid.Dispose();
    }
    void OnDestroy()=>Free();
    float Stretch(int row)=>row*2>down?train:1;
    void Weave()
    {
        var ties=new List<int2>();var l=new List<float>();var g=new List<float2>();
        // How hard a tie pulls when it is drawn out, and how hard it pushes back when the cloth is gathered.
        void Tie(int c,int r,int c2,int r2,float pull,float gather)
        {
            if(c2<0 || c2>=across || r2>=down)return;
            int i=r*across+c,j=r2*across+c2;
            ties.Add(new int2(i,j));l.Add(Vector3.Distance(rest[i],rest[j])*size*(r==r2?1:Stretch(r2)));g.Add(new float2(pull,gather));
        }
        // Two points that may come no nearer to each other than this share of their distance.
        void Keep(int c,int r,int c2,int r2,float least)
        {
            if(c2<0 || c2>=across || r2>=down)return;
            int i=r*across+c,j=r2*across+c2;ties.Add(new int2(i,j));l.Add(Vector3.Distance(rest[i],rest[j])*size*(r==r2?1:Stretch(r2))*least);g.Add(new float2(0,.45f));
        }
        for(int r=0;r<down;r++)for(int c=0;c<across;c++)
        {
            // Down its length it gathers almost freely: when he drops to a knee it sinks with him, a stiff sheet would be thrown up behind him.
            Tie(c,r,c,r+1,1,.12f);Tie(c,r,c+1,r,.9f,.40f);
            Tie(c,r,c+1,r+1,.30f,.12f);Tie(c,r,c-1,r+1,.30f,.12f);
            // Stiffness against folding: heavy velvet, a lining and a gold hem, not silk.
            Tie(c,r,c,r+2,.10f,.08f);Tie(c,r,c+2,r,.10f,.14f);
            // The fall at his belt is brocade on canvas, as stiff as a carpet: it bends over a thigh, but it never folds in two or
            // rolls itself up, however fast he drops.
            if(fore){Keep(c,r,c,r+2,.93f);Keep(c,r,c,r+4,.80f);Keep(c,r,c,r+7,.66f);Keep(c,r,c+2,r,.93f);if(c==0)Keep(0,r,across-1,r,.84f);}
        }
        tie=new(ties.ToArray(),Allocator.Persistent);length=new(l.ToArray(),Allocator.Persistent);give=new(g.ToArray(),Allocator.Persistent);
        for(int c=0;c<across;c++)for(int r=1;r<down;r++)
            tether[r*across+c]=tether[(r-1)*across+c]+Vector3.Distance(rest[r*across+c],rest[(r-1)*across+c])*size*Stretch(r);
    }
    // Set down as the model wears it, and left to settle.
    public void Lay()
    {
        if(nodes==null)return;
        var to=bone.localToWorldMatrix*hanger.inverse;
        for(int i=0;i<at.Length;i++)at[i]=was[i]=to.MultiplyPoint3x4(rest[i]);
        stood=king.transform.position;owed=Vector3.zero;faced=king.transform.rotation;floorAt=-1;laid=true;Ground();Pose(true);
        for(int i=0;i<20;i++)Run(12);
        Show();
    }
    void LateUpdate()
    {
        if(!laid || Time.deltaTime<=0)return;
        // Set somewhere else entirely (a reset, a reload): the cloth goes with him instead of being dragged across the hall.
        var here=king.transform.position;bool moved=(here-stood).sqrMagnitude>4 || Quaternion.Angle(king.transform.rotation,faced)>70;
        if(moved)
        {
            var spin=king.transform.rotation*Quaternion.Inverse(faced);
            for(int i=0;i<at.Length;i++){at[i]=here+spin*((Vector3)at[i]-stood);was[i]=here+spin*((Vector3)was[i]-stood);}
            floorAt=-1;
        }
        else owed+=here-stood;
        stood=here;faced=king.transform.rotation;
        // Long fallen, or far from anyone: it lies still.
        if(king.Life.IsDead && king.Age>14)return;
        var eye=Camera.main;if(eye && (eye.transform.position-stood).sqrMagnitude>55*55)return;
        wind=Mathf.MoveTowards(wind,king.Life.IsDead?.25f:king.Phase=="Throne"?.12f:king.Unbound?storm:draught,Time.deltaTime*1.6f);
        Ground();
        left=Mathf.Min(left+Time.deltaTime,.07f);
        int steps=Mathf.FloorToInt(left/Tick);left-=steps*Tick;
        if(steps==0)return;
        span=steps*Tick;
        // The body moved in one jump since the last frame; its shoulders and its plates carry the cloth through the way between.
        Pose(moved);Run(steps);Show();
    }
    void Pose(bool anew)
    {
        var to=bone.localToWorldMatrix*hanger.inverse;
        for(int i=0;i<pinNow.Length;i++){var p=(float3)to.MultiplyPoint3x4(rest[i]);pinWas[i]=anew?p:pinNow[i];pinNow[i]=p;}
        for(int i=0;i<limbs.Length;i++){var s=solid[i];float4x4 now=seats[i]*limbs[i].worldToLocalMatrix;s.was=anew?now:s.now;s.now=now;solid[i]=s;}
        if(skirt.Length==0)return;
        Matrix4x4 On(string n){int i=System.Array.IndexOf(solids,n);return limbs[i].localToWorldMatrix*seats[i].inverse;}
        Matrix4x4 h=On("Root"),l=On("ThighL"),r=On("ThighR");
        for(int i=0;i<skirt.Length;i++)
        {
            var w=skirtOn[i];var p=(float3)(h.MultiplyPoint3x4(skirt[i])*w.x+l.MultiplyPoint3x4(skirt[i])*w.y+r.MultiplyPoint3x4(skirt[i])*w.z);
            webWas[i]=anew?p:webNow[i];webNow[i]=p;
        }
    }
    void Run(int steps)
    {
        var fwd=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;var line=neck.position-root.position;
        new Weaving
        {
            across=across,down=down,held=across*held,steps=steps,passes=passes,tick=Tick,clock=clock,wind=wind,gravity=gravity,sail=sail,drag=drag,size=size,fore=fore,
            carry=owed*((fore && king.Airborne?1:carried)/steps),ahead=fwd,side=Vector3.Cross(Vector3.up,fwd),hip=root.position,neck=root.position+line,seat=king.Phase=="Throne"?.62f:0,
            at=at,was=was,push=push,face=face,told=told,pinWas=pinWas,pinNow=pinNow,webWas=webWas,webNow=webNow,tie=tie,length=length,give=give,tether=tether,room=room,floor=floor,solid=solid,depth=depth
        }.Run();
        clock+=steps*Tick;owed=Vector3.zero;
    }
    // The stone under each strip of the hem: he stands on stairs as well as on the floor.
    void Ground()
    {
        if(Time.time<floorAt && floorAt>=0)return;floorAt=Time.time+.12f;
        float y=king.Airborne?king.transform.position.y-9:king.transform.position.y;
        for(int c=0;c<across;c++)
        {
            Vector3 p=at[(down-1)*across+c];p.y=king.transform.position.y+1.1f;floor[c]=y;
            int n=Physics.RaycastNonAlloc(p,Vector3.down,ground,9,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float top=float.NegativeInfinity;
            for(int i=0;i<n;i++)if(!ground[i].collider.GetComponentInParent<CharacterController>() && !ground[i].collider.GetComponentInParent<Health>())top=Mathf.Max(top,ground[i].point.y);
            if(top>float.NegativeInfinity)floor[c]=top;
        }
    }
    static readonly RaycastHit[] ground=new RaycastHit[12];
    void Show()
    {
        var fixedTo=bone.rotation*Quaternion.Inverse(hanger.rotation);int pins=across*held;
        for(int i=0;i<nodes.Length;i++)nodes[i].SetPositionAndRotation(at[i],i<pins?fixedTo*turn[i]:(Quaternion)face[i]);
        Travel=told[0]/at.Length;Worst=told[1];Speed=span>0?Travel/span:0;
    }
    // The way a piece of the sheet faces: along it, and up it. The importer lays its rest the same way.
    public static Quaternion Frame(Vector3 x,Vector3 y)
    {
        var z=Vector3.Cross(x,y);
        return z.sqrMagnitude<1e-10f || y.sqrMagnitude<1e-10f?Quaternion.identity:Quaternion.LookRotation(z,y);
    }

    struct Solid{public float4x4 was,now;public float3 min;public float cell,more,most;public int3 n;public int from;}
    [BurstCompile(FloatMode=FloatMode.Fast)]
    struct Weaving:IJob
    {
        public int across,down,held,steps,passes;public float tick,clock,wind,gravity,sail,drag,size,seat;public bool fore;
        public float3 ahead,side,hip,neck,carry;
        public NativeArray<float3> at,was,push;public NativeArray<quaternion> face;public NativeArray<float> told;
        [ReadOnly] public NativeArray<float3> pinWas,pinNow,webWas,webNow;[ReadOnly] public NativeArray<int2> tie;[ReadOnly] public NativeArray<float2> give;
        [ReadOnly] public NativeArray<float> length,tether,room,floor,depth;[ReadOnly] public NativeArray<Solid> solid;
        public void Execute()
        {
            var up=new float3(0,1,0);
            for(int s=0;s<steps;s++)
            {
                float part=(s+1f)/steps;clock+=tick;
                if(math.any(carry!=0))for(int i=held;i<at.Length;i++){at[i]+=carry;was[i]+=carry;}
                Air(up);
                for(int i=held;i<at.Length;i++)
                {
                    var now=at[i];var go=now-was[i];float far=math.length(go);if(far>.25f)go*=.25f/far;
                    at[i]=now+go*.9965f+push[i]*(tick*tick);was[i]=now;
                }
                for(int i=0;i<held;i++)at[i]=was[i]=math.lerp(pinWas[i],pinNow[i],part);
                // The fall is heavy: whatever strikes it from below, it is soon back where it lies straight out from his belt, or on
                // his thigh when that is higher.
                if(fore)for(int i=held;i<at.Length;i++)
                {
                    var p=at[i];var belt=at[held-across+i%across];float drop=math.min(p.y-belt.y-.10f*math.length(p-belt),.045f*size);
                    if(drop>0){p.y-=drop;at[i]=p;p=was[i];p.y=math.max(p.y-drop,at[i].y);was[i]=p;}
                }
                for(int k=0;k<passes;k++)
                {
                    Pull((k&1)==0);
                    if(k==passes-1 || k==passes/2-1){Rest(part);if(webNow.Length>0)Lap(part);}
                    Bounds();
                }
                // Velvet gives a little and no more, even when he crosses the floor in one bound.
                for(int i=held;i<at.Length;i++)
                {
                    var d=at[i]-at[i-across];float most=(tether[i]-tether[i-across])*1.15f,l=math.length(d);
                    if(l>most){var now=at[i-across]+d*(most/l);was[i]+=(now-at[i])*.7f;at[i]=now;}
                }
            }
            Faces();
        }
        // A slow stream past his shoulders with eddies that run down the sheet, and the heat of the fires under it.
        void Air(float3 up)
        {
            float reach=fore?.45f:1;var stream=fore?-ahead*.25f:-ahead;
            for(int i=held;i<at.Length;i++)
            {
                int c=i%across,r=i/across;float low=r/(down-1f),x=c*(fore?.5f:.27f),y=low*4.3f;
                float swirl=noise.cnoise(new float2(x+clock*.31f,y-clock*.95f)),lift=noise.cnoise(new float2(x*.7f-clock*.23f+40,y*.8f-clock*1.25f));
                var air=(stream*(.75f+.9f*swirl)+side*(.55f*math.sin(clock*.53f)+.75f*lift)+up*(.22f+.55f*lift))*(wind*reach*(.35f+.65f*low));
                var past=air-(at[i]-was[i])/tick;
                int row=r*across,below=math.min(down-1,r+1)*across;
                var n=math.normalizesafe(math.cross(at[row+math.min(across-1,c+1)]-at[row+math.max(0,c-1)],at[below+c]-at[row-across+c]));
                // The face of the sheet catches the air; along it the air slides by.
                push[i]=n*(math.dot(past,n)*sail)+past*drag-up*gravity;
            }
        }
        void Pull(bool forth)
        {
            for(int k=0;k<tie.Length;k++)
            {
                int j=forth?k:tie.Length-1-k,p=tie[j].x,q=tie[j].y;var d=at[q]-at[p];float l=math.length(d);if(l<1e-5f)continue;
                float wp=p<held?0:1,wq=q<held?0:1;if(wp+wq==0)continue;
                d*=(l-length[j])/l*(l>length[j]?give[j].x:give[j].y)/(wp+wq);
                at[p]+=d*wp;at[q]-=d*wq;
            }
        }
        // On his plates, and off his sword.
        void Rest(float part)
        {
            for(int s=0;s<solid.Length;s++)
            {
                var b=solid[s];
                var to=new float4x4(math.lerp(b.was.c0,b.now.c0,part),math.lerp(b.was.c1,b.now.c1,part),math.lerp(b.was.c2,b.now.c2,part),math.lerp(b.was.c3,b.now.c3,part));
                var back=math.transpose(new float3x3(to.c0.xyz,to.c1.xyz,to.c2.xyz));var most=(float3)(b.n-1)-.001f;float cells=1/b.cell;
                for(int i=held;i<at.Length;i++)
                {
                    var q=(math.transform(to,at[i])-b.min)*cells;
                    if(math.any(q<0) || math.any(q>most))continue;
                    var o=(int3)q;var f=q-o;int X=b.n.y*b.n.z,Y=b.n.z,a=b.from+o.x*X+o.y*Y+o.z;
                    float4 near=new float4(depth[a],depth[a+Y],depth[a+X],depth[a+X+Y]),far=new float4(depth[a+1],depth[a+Y+1],depth[a+X+1],depth[a+X+Y+1]),z=math.lerp(near,far,f.z),dz=far-near;
                    float z0=math.lerp(z.x,z.y,f.y),z1=math.lerp(z.z,z.w,f.y),d=math.lerp(z0,z1,f.x),want=room[i]+b.more;
                    if(d>=want)continue;
                    var slope=new float3(z1-z0,math.lerp(z.y-z.x,z.w-z.z,f.x),math.lerp(math.lerp(dz.x,dz.y,f.y),math.lerp(dz.z,dz.w,f.y),f.x));
                    var go=math.normalizesafe(math.mul(back,slope))*math.min((want-d)*size,b.most);
                    // A shin that lies on the floor is covered, not slipped under.
                    if(go.y<0 && at[i].y<floor[i%across]+.5f*size)go.y=-go.y;
                    // It is set aside, not thrown; and it clings to what it lies on.
                    var now=at[i]+go;at[i]=now;was[i]=math.lerp(was[i]+go,now,fore?.12f:.05f);
                }
            }
        }
        // Over the mail between his thighs, however far apart they are: each strip of the fall over its own strip of the skirt.
        void Lap(float part)
        {
            int rows=webNow.Length/3;
            for(int i=held;i<at.Length;i++)
            {
                float u=(i%across)/(across-1f)*2;int c=math.min((int)u,1);u-=c;var p=at[i];float near=9,off=0;float3 way=0;
                var a=math.lerp(math.lerp(webWas[c],webNow[c],part),math.lerp(webWas[c+1],webNow[c+1],part),u);
                for(int k=1;k<rows;k++)
                {
                    var b=math.lerp(math.lerp(webWas[k*3+c],webNow[k*3+c],part),math.lerp(webWas[k*3+c+1],webNow[k*3+c+1],part),u);
                    var s=b-a;float t=math.dot(p-a,s)/math.max(1e-6f,math.lengthsq(s));
                    // Below its hem there is nothing to lie on.
                    if(k<rows-1 || t<1)
                    {
                        var q=p-(a+s*math.saturate(t));float d=math.lengthsq(q);
                        if(d<near){near=d;way=math.normalizesafe(math.cross(s,side));off=math.dot(q,way);}
                    }
                    a=b;
                }
                float want=math.max(.045f,room[i]*.7f)*size;
                if(near<.36f && off<want){var go=way*math.min(want-off,.07f);at[i]=p+go;was[i]=math.lerp(was[i]+go,at[i],.12f);}
            }
        }
        void Bounds()
        {
            float tall=math.max(.2f,neck.y-hip.y);var away=math.normalize(new float3(0,1,0)+ahead*1.1f);
            for(int i=held;i<at.Length;i++)
            {
                var p=at[i];int c=i%across;
                var line=math.lerp(hip,neck,math.saturate((p.y-hip.y)/tall));float before=math.dot(p-line,ahead),wide=math.dot(p-line,side);
                if(fore)
                {
                    // The fall stays before him and between his knees.
                    if(before<.16f*size)p+=ahead*(.16f*size-before);
                    if(math.abs(wide)>.62f*size)p-=side*(wide-math.sign(wide)*.62f*size);
                }
                else
                {
                    // The mantle is worn behind him: it may wrap his flanks but never swing across his front and hide the sword arm.
                    float least=math.lerp(.24f,-.20f,math.saturate(math.abs(wide)/(.95f*size)))*size;
                    if(-before<least)p-=ahead*(least+before);
                    // Seated, it is gathered in behind him, between his back and the back of the throne.
                    if(seat>0){if(-before>seat*size)p+=ahead*(-before-seat*size);if(math.abs(wide)>.80f*size)p-=side*(wide-math.sign(wide)*.80f*size);}
                }
                // No further from where it hangs than the cloth is long.
                var pin=at[held-across+c];
                // Even when he drops out of the air it streams up and away behind him; it never stands over his crown.
                if(!fore){float over=math.dot(p-pin,away)-.12f*size;if(over>0)p-=away*over;}
                var out_=p-pin;float most=(tether[i]-tether[held-across+c])*1.03f,l=math.length(out_);
                if(l>most)p=pin+out_*(most/l);
                float stone=floor[c]+.035f;
                // Velvet drags on stone: the hem is pulled along, it does not skate.
                if(p.y<stone){p.y=stone;was[i]=math.lerp(was[i],p,.10f);}
                at[i]=p;
            }
        }
        void Faces()
        {
            float worst=0,went=0;
            for(int i=held;i<at.Length;i++)
            {
                int c=i%across,r=i/across,row=r*across;
                var x=at[row+math.min(across-1,c+1)]-at[row+math.max(0,c-1)];var y=at[i-across]-at[math.min(down-1,r+1)*across+c];var z=math.cross(x,y);
                if(math.lengthsq(z)>1e-10f && math.lengthsq(y)>1e-10f)face[i]=quaternion.LookRotation(math.normalize(z),math.normalize(y));
                worst=math.max(worst,math.distance(at[i],at[i-across])/math.max(.01f,tether[i]-tether[i-across]));went+=math.distance(at[i],was[i]);
            }
            told[0]=went*steps;told[1]=worst;
        }
    }
}

// How far any point is from each plated part of him, in metres, less than nothing inside (Art/Sovereign/body.py). Every part
// is a block of distances that stands where its bone stood in the rest pose.
public sealed class SovereignBody
{
    public struct Part{public string name;public Vector3 head,min;public float cell;public int3 n;public int from;}
    public readonly List<Part> Parts=new();
    public readonly float[] Depth;
    public SovereignBody(TextAsset file)
    {
        var b=file.bytes;int at=0;
        int Whole(){int v=BitConverter.ToInt32(b,at);at+=4;return v;}
        float Real(){float v=BitConverter.ToSingle(b,at);at+=4;return v;}
        int count=Whole();
        for(int i=0;i<count;i++)
        {
            var p=new Part{name=Encoding.ASCII.GetString(b,at,16).TrimEnd('\0')};at+=16;
            p.head=new(Real(),Real(),Real());p.min=new(Real(),Real(),Real());p.cell=Real();p.n=new int3(Whole(),Whole(),Whole());p.from=Whole();Parts.Add(p);
        }
        Depth=new float[Whole()];
        for(int i=0;i<Depth.Length;i++,at+=2)Depth[i]=BitConverter.ToInt16(b,at)*1e-4f;
    }
    public Part Find(string name)=>Parts.Find(p=>p.name==name);
    // At a point of the rest pose; far away when it is outside the block.
    public float At(Part p,Vector3 point)
    {
        var q=(float3)(point-p.min)/p.cell;if(math.any(q<0) || math.any(q>(float3)(p.n-1)-.001f))return 9;
        var o=(int3)q;var f=q-o;int X=p.n.y*p.n.z,Y=p.n.z,a=p.from+o.x*X+o.y*Y+o.z;
        float L(int k)=>Mathf.Lerp(Depth[k],Depth[k+1],f.z);
        return Mathf.Lerp(Mathf.Lerp(L(a),L(a+Y),f.y),Mathf.Lerp(L(a+X),L(a+X+Y),f.y),f.x);
    }
}
