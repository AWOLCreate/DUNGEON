using UnityEngine;

// The king's mantle as cloth. It hangs from his shoulders and nowhere else: a sheet of points with weight, held together by
// its own weave, that the air pushes against. So it trails when he strides, lags and wraps when he turns, opens like a sail
// when he leaps, pools on the floor when he kneels, and never quite stops moving. The blue fire stirs it harder.
// The points carry the authored mesh (SovereignImport lays the weights), so the velvet, its gold hem and its folds are the
// model's own. It is only seen: nothing collides with it and it changes nothing in the fight.
public sealed class SovereignCape : MonoBehaviour
{
    [Header("Laid by the importer")]
    public int across,down;
    public Vector3[] rest={};           // in the chest's own space
    public Quaternion[] turn={};
    [Header("Feel")]
    [Tooltip("How much longer than the model the lower half is, to trail on the floor behind him.")] [Range(1,1.5f)] public float train=1.16f;
    [Tooltip("How hard the air holds the sheet. Higher: slower, wider billows.")] [Range(0,12)] public float sail=2.5f;
    [Range(0,3)] public float drag=.35f;
    public float gravity=9.8f;
    [Tooltip("Metres a second of moving air: at rest, and once he is unbound.")] public float draught=1.1f,storm=3.0f;
    [Range(1,10)] public int passes=6;
    const float Tick=1f/90;
    KistaSovereign king;MonsterMotion motion;Transform chest,root;
    Transform[] nodes;Vector3[] at,was,push;float[] tether,floor;
    int[] a,b;float[] length,give;
    float left,floorAt,clock,wind;Vector3 stood;Quaternion faced;bool laid;
    // For the trials.
    public float Travel {get;private set;}
    public float Worst {get;private set;}
    public Vector3 Hem=>laid?at[(down-1)*across+across/2]:transform.position;
    public Vector3 Point(int column,int row)=>at[row*across+column];

    public void Bind(KistaSovereign by,MonsterMotion m)
    {
        king=by;motion=m;chest=m.Joint("Chest");root=m.Joint("Root");
        int n=across*down;if(n==0 || rest.Length!=n || !chest)return;
        nodes=new Transform[n];at=new Vector3[n];was=new Vector3[n];push=new Vector3[n];tether=new float[n];floor=new float[across];
        for(int i=0;i<n;i++){nodes[i]=new GameObject("Weave").transform;nodes[i].SetParent(by.transform,false);}
        var r=GetComponent<SkinnedMeshRenderer>();r.bones=nodes;r.rootBone=root;r.updateWhenOffscreen=true;
        size=chest.lossyScale.x;Weave();Lay();
    }
    float Stretch(int row)=>row*2>down?train:1;
    float size=1;
    void Weave()
    {
        var from=new System.Collections.Generic.List<int>();var to=new System.Collections.Generic.List<int>();
        var l=new System.Collections.Generic.List<float>();var g=new System.Collections.Generic.List<float>();
        void Tie(int c,int r,int c2,int r2,float slack)
        {
            if(c2<0 || c2>=across || r2>=down)return;
            int i=r*across+c,j=r2*across+c2;
            from.Add(i);to.Add(j);l.Add(Vector3.Distance(rest[i],rest[j])*size*(r==r2?1:Stretch(r2)));g.Add(slack);
        }
        for(int r=0;r<down;r++)for(int c=0;c<across;c++)
        {
            Tie(c,r,c,r+1,1);Tie(c,r,c+1,r,.9f);
            Tie(c,r,c+1,r+1,.35f);Tie(c,r,c-1,r+1,.35f);
            // Stiffness against folding: velvet and a gold hem, not silk.
            Tie(c,r,c,r+2,.10f);Tie(c,r,c+2,r,.14f);
        }
        a=from.ToArray();b=to.ToArray();length=l.ToArray();give=g.ToArray();
        for(int c=0;c<across;c++)for(int r=1;r<down;r++)
            tether[r*across+c]=tether[(r-1)*across+c]+Vector3.Distance(rest[r*across+c],rest[(r-1)*across+c])*size*Stretch(r);
    }
    Vector3 Pin(int i)=>chest.TransformPoint(rest[i]);
    // Set down as the model wears it, and left to settle.
    public void Lay()
    {
        if(nodes==null)return;
        for(int i=0;i<at.Length;i++)at[i]=was[i]=Pin(i);
        stood=king.transform.position;faced=king.transform.rotation;floorAt=-1;laid=true;Ground();
        for(int i=0;i<140;i++)Step(i/140f);
        Show();
    }
    void LateUpdate()
    {
        if(!laid || Time.deltaTime<=0)return;
        // Set somewhere else entirely (a reset, a reload): the cloth goes with him instead of being dragged across the hall.
        var here=king.transform.position;
        if((here-stood).sqrMagnitude>4 || Quaternion.Angle(king.transform.rotation,faced)>70)
        {
            var spin=king.transform.rotation*Quaternion.Inverse(faced);
            for(int i=0;i<at.Length;i++){at[i]=here+spin*(at[i]-stood);was[i]=here+spin*(was[i]-stood);}
            floorAt=-1;
        }
        stood=here;faced=king.transform.rotation;
        // Long fallen, or far from anyone: it lies still.
        if(king.Life.IsDead && king.Age>14)return;
        var eye=Camera.main;if(eye && (eye.transform.position-stood).sqrMagnitude>55*55)return;
        wind=Mathf.MoveTowards(wind,king.Life.IsDead?.25f:king.Phase=="Throne"?.12f:king.Unbound?storm:draught,Time.deltaTime*1.6f);
        Ground();
        left=Mathf.Min(left+Time.deltaTime,.07f);
        int steps=Mathf.FloorToInt(left/Tick);left-=steps*Tick;
        // The body moved in one jump since the last frame; the shoulders carry the cloth through the way between.
        if(shoulders==null || shoulders.Length!=across*2)shoulders=new Vector3[across*2];
        for(int i=0;i<shoulders.Length;i++)shoulders[i]=at[i];
        for(int s=0;s<steps;s++)Step((s+1f)/steps);
        if(steps>0)Show();
    }
    Vector3[] shoulders;
    // The stone under each strip of the hem: he stands on stairs as well as on the floor.
    void Ground()
    {
        if(Time.time<floorAt && floorAt>=0)return;floorAt=Time.time+.12f;
        float y=king.Airborne?king.transform.position.y-9:king.transform.position.y;
        for(int c=0;c<across;c++)
        {
            var p=at[(down-1)*across+c];p.y=king.transform.position.y+1.1f;floor[c]=y;
            int n=Physics.RaycastNonAlloc(p,Vector3.down,ground,9,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float top=float.NegativeInfinity;
            for(int i=0;i<n;i++)if(!ground[i].collider.GetComponentInParent<CharacterController>() && !ground[i].collider.GetComponentInParent<Health>())top=Mathf.Max(top,ground[i].point.y);
            if(top>float.NegativeInfinity)floor[c]=top;
        }
    }
    static readonly RaycastHit[] ground=new RaycastHit[12];
    void Step(float part)
    {
        clock+=Tick;
        var back=-Vector3.ProjectOnPlane(root.parent?king.transform.forward:Vector3.forward,Vector3.up).normalized;
        var side=Vector3.Cross(Vector3.up,back);
        // Air: a slow stream past his shoulders with eddies that run down the sheet, and the heat of the fires under it.
        for(int r=2;r<down;r++)for(int c=0;c<across;c++)
        {
            int i=r*across+c;float low=r/(down-1f),x=c*.42f,y=r*.30f;
            float swirl=Mathf.PerlinNoise(x+clock*.31f,y-clock*.95f)*2-1,lift=Mathf.PerlinNoise(x*.7f-clock*.23f+40,y*.8f-clock*1.25f)*2-1;
            var air=(back*(.75f+.9f*swirl)+side*(.55f*Mathf.Sin(clock*.53f)+.75f*lift)+Vector3.up*(.22f+.55f*lift))*(wind*(.35f+.65f*low));
            var velocity=(at[i]-was[i])/Tick;var past=air-velocity;
            int cl=Mathf.Max(0,c-1),cr=Mathf.Min(across-1,c+1),rd=Mathf.Min(down-1,r+1);
            var face=Vector3.Cross(at[r*across+cr]-at[r*across+cl],at[rd*across+c]-at[(r-1)*across+c]).normalized;
            // The face of the sheet catches the air; along it the air slides by.
            push[i]=face*(Vector3.Dot(past,face)*sail)+past*drag+Vector3.down*gravity;
        }
        for(int r=2;r<down;r++)for(int c=0;c<across;c++)
        {
            int i=r*across+c;var now=at[i];
            var go=now-was[i];if(go.sqrMagnitude>.09f)go=go.normalized*.3f;
            at[i]=now+go*.996f+push[i]*(Tick*Tick);was[i]=now;
        }
        for(int i=0;i<across*2;i++){at[i]=shoulders==null?Pin(i):Vector3.Lerp(shoulders[i],Pin(i),part);was[i]=at[i];}
        Body();
        for(int k=0;k<passes;k++)
        {
            for(int j=0;j<a.Length;j++)
            {
                int p=a[j],q=b[j];var d=at[q]-at[p];float l=d.magnitude;if(l<1e-5f)continue;
                float wp=p<across*2?0:1,wq=q<across*2?0:1;if(wp+wq==0)continue;
                d*=(l-length[j])/l*give[j]/(wp+wq);
                at[p]+=d*wp;at[q]-=d*wq;
            }
            Keep(back,side,k==passes-1 || k==passes/2-1);
        }
        // Velvet gives a little and no more, even when he crosses the floor in one bound.
        for(int i=across*2;i<at.Length;i++)
        {
            var d=at[i]-at[i-across];float most=(tether[i]-tether[i-across])*1.22f;
            if(d.sqrMagnitude>most*most){var now=at[i-across]+d.normalized*most;was[i]+=(now-at[i])*.6f;at[i]=now;}
        }
    }
    readonly (Vector3 a,Vector3 b,float r)[] limbs=new (Vector3,Vector3,float)[8];
    void Body()
    {
        Vector3 P(string n)=>motion.Point(n);
        limbs[0]=(P("Root"),P("Spine"),.52f);limbs[1]=(P("Spine"),P("Mask"),.50f);
        limbs[2]=(P("ThighL"),P("ShinL"),.36f);limbs[3]=(P("ThighR"),P("ShinR"),.36f);
        limbs[4]=(P("ShinL"),P("FootL"),.27f);limbs[5]=(P("ShinR"),P("FootR"),.27f);
        limbs[6]=(P("ArmL"),P("ForeL"),.27f);limbs[7]=(P("ArmR"),P("ForeR"),.27f);
    }
    void Keep(Vector3 back,Vector3 side,bool body)
    {
        System.Span<Vector3> from=stackalloc Vector3[8],way=stackalloc Vector3[8];System.Span<float> inv=stackalloc float[8];
        for(int k=0;k<8;k++){from[k]=limbs[k].a;way[k]=limbs[k].b-limbs[k].a;inv[k]=1/Mathf.Max(1e-5f,way[k].sqrMagnitude);}
        bool seated=king.Phase=="Throne";var hip=limbs[0].a;var neck=limbs[1].b;
        for(int i=across*2;i<at.Length;i++)
        {
            var p=at[i];int c=i%across;
            if(body)for(int k=0;k<8;k++)
            {
                float r=limbs[k].r;var o=p-from[k];float t=Mathf.Clamp01(Vector3.Dot(o,way[k])*inv[k]);o-=way[k]*t;
                float m=o.sqrMagnitude;if(m<r*r && m>1e-8f){m=Mathf.Sqrt(m);p+=o*((r-m)/m);}
            }
            // It is worn behind him: it may wrap his flanks but never swing across his front and hide the sword arm.
            float h=Mathf.Clamp01((p.y-hip.y)/Mathf.Max(.2f,neck.y-hip.y));var line=Vector3.Lerp(hip,neck,h);
            float behind=Vector3.Dot(p-line,back),across01=Mathf.Clamp01(Mathf.Abs(Vector3.Dot(p-line,side))/.9f);
            float least=Mathf.Lerp(.30f,-.18f,across01);
            if(behind<least)p+=back*(least-behind);
            if(seated && behind>.60f)p-=back*(behind-.60f);
            // No further from the shoulder than the cloth is long.
            var pin=at[across+c];var far=p-pin;float most=(tether[i]-tether[across+c])*1.03f;
            if(far.sqrMagnitude>most*most)p=pin+far.normalized*most;
            float stone=floor[c]+.035f;
            if(p.y<stone)
            {
                p.y=stone;
                // Velvet drags on stone: the hem is pulled along, it does not skate.
                was[i]=Vector3.Lerp(was[i],new Vector3(p.x,p.y,p.z),.07f);
            }
            at[i]=p;
        }
    }
    void Show()
    {
        float longest=0,went=0;
        for(int r=0;r<down;r++)for(int c=0;c<across;c++)
        {
            int i=r*across+c;
            went+=(nodes[i].position-at[i]).magnitude;
            nodes[i].SetPositionAndRotation(at[i],chest.rotation*turn[i]);
            if(r<2){nodes[i].rotation=chest.rotation*turn[i];continue;}
            var x=at[r*across+Mathf.Min(across-1,c+1)]-at[r*across+Mathf.Max(0,c-1)];
            var y=at[(r-1)*across+c]-at[Mathf.Min(down-1,r+1)*across+c];
            nodes[i].rotation=Frame(x,y);
            longest=Mathf.Max(longest,Vector3.Distance(at[i],at[i-across])/(Mathf.Max(.01f,tether[i]-tether[i-across])));
        }
        Travel=went/at.Length;Worst=longest;
    }
    // The way a piece of the sheet faces: along it, and up it. The importer lays its rest the same way.
    public static Quaternion Frame(Vector3 x,Vector3 y)
    {
        var z=Vector3.Cross(x,y);
        return z.sqrMagnitude<1e-10f || y.sqrMagnitude<1e-10f?Quaternion.identity:Quaternion.LookRotation(z,y);
    }
}
