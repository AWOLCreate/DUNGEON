using UnityEngine;

// Section 31-32: active Bleeding (not low health) leaves evidence. While the body carries StatusKind.Bleeding it lays a blood
// mark and a scent record every few metres of ground actually travelled (closer together for deeper wounds and when
// sprinting), and a limited pool when standing still. A critically hurt body that is not bleeding lays nothing. A bandage
// clears Bleeding, so deposits stop at once; marks already laid stay until they expire. No trail is drawn across a teleport.
// Host authority: a guest's copy draws nothing and writes no records.
[DisallowMultipleComponent]
public sealed class BloodTrail : MonoBehaviour
{
    Health life;
    CharacterController body;
    Vector3 last,poolSpot;
    float travelled,next=-1,still;
    int poolsHere;
    bool started;
    System.Random dice;
    public int Drops {get;private set;}
    public int Pools {get;private set;}
    public int Skipped {get;private set;}
    public float NextSpacing=>next;
    static readonly RaycastHit[] hits=new RaycastHit[8];

    void Awake(){life=GetComponent<Health>();body=GetComponent<CharacterController>();dice=new System.Random(GetInstanceID());}
    public static BloodTrail Of(Component who){if(!who)return null;var h=who.GetComponentInParent<Health>();if(!h)return null;return h.TryGetComponent<BloodTrail>(out var t)?t:h.gameObject.AddComponent<BloodTrail>();}
    public static int Severity(StatusBearer b)=>b && b.Has(StatusKind.Bleeding)?Mathf.Clamp(b.Stacks(StatusKind.Bleeding),1,3):0;

    void Update()
    {
        var p=transform.position;
        if(!started){last=p;started=true;}
        var step=p-last;
        var bearer=StatusBearer.Of(this,false);
        int severity=life && !life.IsDead && !DungeonParty.Guest?Severity(bearer):0;
        // A jump of several metres in one frame is a teleport, a respawn or a scene move: never a trail across it.
        if(step.magnitude>InjuryTuning.Live.teleport){last=p;travelled=0;still=0;return;}
        last=p;
        if(severity==0){travelled=0;still=0;next=-1;return;}
        float dt=Mathf.Max(Time.deltaTime,1e-4f);
        float planar=new Vector2(step.x,step.z).magnitude;
        float speed=planar/dt;
        var motor=GetComponent<StarterAssets.FirstPersonController>();
        bool sprinting=motor && speed>motor.MoveSpeed*1.15f;
        if(next<0)next=InjuryRules.Spacing(severity,(float)dice.NextDouble(),sprinting);
        travelled+=planar;
        if(travelled>=next)
        {
            travelled=0;
            Deposit(p,severity,false);
            next=InjuryRules.Spacing(severity,(float)dice.NextDouble(),sprinting);
        }
        if(speed<.2f)
        {
            if((p-poolSpot).sqrMagnitude>1)poolsHere=0;
            still+=dt;
            if(still>=InjuryTuning.Live.poolSeconds && poolsHere<InjuryTuning.Live.poolMax)
            {
                still=0;poolSpot=p;poolsHere++;
                Deposit(p,severity,true);
            }
        }
        else still=0;
    }
    // Lays one drop (or a pool) under the body: the scent record always; the mark only where there is ground it can lie flat
    // on. Per surface (section 32):
    //   floor and slopes  mark aligned to the surface normal;
    //   stairs and ledges the mark is shrunk until every edge point lies on the same tread (markFitTolerance), never hanging
    //                     over a riser; where even markMinSize does not fit, the scent record only (Unfit);
    //   standing water    no mark (blood disperses), a weaker, shorter scent record (waterScentShare, waterScentLife; Washed);
    //   moving bodies     the mark rides with the body (BloodDecals parents it); the scent stays where it fell, in the air;
    //   tile unloading    the record is anchored to the ground collider: destroyed ground drops it, deactivated ground keeps it.
    public void Deposit(Vector3 at,int severity,bool pool)
    {
        severity=Mathf.Clamp(severity,1,3);
        var t=InjuryTuning.Live;
        Vector3 point=at,normal=Vector3.up;Collider ground=null;
        Ground(at,out point,out normal,out ground);
        float intensity=severity/3f*(pool?1.5f:1),seconds=t.scentSeconds;
        var kind=!ground?ScentGround.None:ground.attachedRigidbody?ScentGround.Moving:ScentGround.Floor;
        UnityEngine.Object anchor=ground;
        string from=StatusBearer.Of(this,false) is {} b && b.Has(StatusKind.Bleeding)?$"Bleeding x{b.Stacks(StatusKind.Bleeding)}":"Bleeding";
        if(WaterAt(ground?point:at,ground,out var water))
        {
            kind=ScentGround.Water;anchor=water?water:ground;
            intensity*=t.waterScentShare;seconds*=t.waterScentLife;
            Washed++;
            from+=" (water)";
        }
        else if(ground)
        {
            // Scattered a little to the side of the line walked, as drops fall.
            var side=Vector3.ProjectOnPlane(new Vector3((float)dice.NextDouble()-.5f,0,(float)dice.NextDouble()-.5f)*.25f,normal);
            float size=(new[]{.16f,.24f,.34f}[severity-1])*Mathf.Lerp(.8f,1.2f,(float)dice.NextDouble())*(pool?1.7f:1);
            float turn=(float)dice.NextDouble()*360;
            float fit=Fit(point+side,normal,size,turn);
            var spot=point+side;
            if(fit<=0){fit=Fit(point,normal,size,turn);spot=point;}
            if(fit>0)
            {
                if(fit<size-1e-4f)Shrunk++;
                LastSize=fit;
                BloodDecals.Place(spot,normal,ground,fit,t.decalSeconds,turn);
            }
            else Unfit++;
        }
        else Skipped++;
        ScentLedger.Add(this,ground?point:at,intensity,seconds,ScentKind.Blood,from+(pool?" pool":""),kind,anchor);
        if(pool)Pools++;else Drops++;
    }
    public int Washed {get;private set;}
    public int Shrunk {get;private set;}
    public int Unfit {get;private set;}
    public float LastSize {get;private set;}
    bool Mine(Collider c)=>c.transform.IsChildOf(transform) || c.GetComponentInParent<Health>();
    void Ground(Vector3 at,out Vector3 point,out Vector3 normal,out Collider ground)
    {
        point=at;normal=Vector3.up;ground=null;
        int n=Physics.RaycastNonAlloc(at+Vector3.up*.6f,Vector3.down,hits,3.2f,~0,QueryTriggerInteraction.Ignore);
        float best=float.MaxValue;
        for(int i=0;i<n;i++)
        {
            var h=hits[i];
            if(Mine(h.collider))continue;
            if(h.distance<best){best=h.distance;point=h.point;normal=h.normal;ground=h.collider;}
        }
    }
    // The largest size (from `size` down to markMinSize) at which the mark's four corners and four edge midpoints all rest on a
    // surface within markFitTolerance of the centre's plane; 0 when none does.
    public float Fit(Vector3 centre,Vector3 normal,float size,float turn)
    {
        var t=InjuryTuning.Live;
        var up=normal.sqrMagnitude>.01f?normal.normalized:Vector3.up;
        var q=Quaternion.FromToRotation(Vector3.up,up)*Quaternion.AngleAxis(turn,Vector3.up);
        for(float s=size;s>=t.markMinSize-1e-4f;s*=.75f)
        {
            bool flat=true;
            foreach(var c in Edge)
            {
                if(!Rests(centre+q*new Vector3(c.x*s*.5f,0,c.y*s*.5f),up,t.markFitTolerance)){flat=false;break;}
            }
            if(flat)return s;
        }
        return 0;
    }
    static readonly Vector2[] Edge={new(1,1),new(1,-1),new(-1,1),new(-1,-1),new(1,0),new(-1,0),new(0,1),new(0,-1)};
    bool Rests(Vector3 p,Vector3 up,float tol)
    {
        int n=Physics.RaycastNonAlloc(p+up*.2f,-up,hits,.2f+tol,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(!Mine(hits[i].collider) && Mathf.Abs(hits[i].distance-.2f)<=tol)return true;
        return false;
    }
    // Standing water: a StatusZone puddle (Water) around the point, or ground tagged as water (SurfaceSound).
    public static bool WaterAt(Vector3 p,Collider ground,out StatusZone zone)
    {
        zone=null;
        foreach(var z in StatusZone.All)
        {
            if(!z || z.kind!=ZoneKind.Water)continue;
            var d=p-z.transform.position;
            if(new Vector2(d.x,d.z).sqrMagnitude<=z.radius*z.radius && Mathf.Abs(d.y)<2){zone=z;return true;}
        }
        return CathedralTide.DepthAt(p)>.02f || ground && SurfaceSound.Of(ground)=="Water";
    }
}
