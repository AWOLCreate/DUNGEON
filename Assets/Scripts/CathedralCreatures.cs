using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// What lives in the Drowned Cathedral, and what it is to the rest of it.
//   Relicback    - a hermit crab in a sacred vessel. It takes what is left lying about, shuts itself in when it is hurt, and
//                  passes for treasure (Relicback.cs).
//   Penitent     - the drowned, in procession, each with a candle. They want nothing of anybody who lets them by (Penitent.cs).
//   Sluice Eel   - it has the pools while the sea is in, and only then (SluiceEel.cs).
//   Vigil Saint  - a statue. It has moved since you last looked (VigilSaint.cs). There is something in it, and that comes out (Immured.cs).
//   Votive       - a drifting light with a sting that goes through water (Votive.cs).
// They hang together by the tide: at the flood the eels come up and the processions stop to sing; the song keeps the eels
// quiet; a votive that bursts over a pool stuns everything in it, eels and players alike; the Relicbacks keep off the eels
// and answer the thing in the High Altar, whose young they are.
public static class CathedralAnatomy
{
    public static readonly PartRule[] CrabParts={
        new(BodyPart.Head,.9f,.9f,.9f),new(BodyPart.Joint,1.3f,1.2f,1.2f),new(BodyPart.Plate,.42f,.5f,.4f),new(BodyPart.Limb,.8f,.8f,.8f),new(BodyPart.Body,.7f,.7f,.7f),new(BodyPart.Gap,1.9f,1.7f,1.6f)};
    public static readonly PartRule[] BishopParts={
        new(BodyPart.Head,1.45f,1.3f,1.4f),new(BodyPart.Shoulder,.7f,.8f,.7f),new(BodyPart.Plate,.6f,.7f,.6f),new(BodyPart.Limb,.8f,.8f,.8f),new(BodyPart.Hind,.85f,.9f,.9f),new(BodyPart.Body,1,1,1),new(BodyPart.Gap,1.8f,1.7f,1.6f)};
    public static readonly PartRule[] RelicbackParts={
        new(BodyPart.Head,1.4f,1.3f,1.4f),new(BodyPart.Plate,.35f,.5f,.35f),new(BodyPart.Limb,.8f,.8f,.8f),new(BodyPart.Body,1.1f,1,1.1f),new(BodyPart.Gap,1.7f,1.6f,1.6f)};
    public static readonly PartRule[] PenitentParts={new(BodyPart.Head,1.5f,1.4f,1.5f),new(BodyPart.Limb,.75f,.8f,.8f),new(BodyPart.Body,1,1,1)};
    public static readonly PartRule[] EelParts={new(BodyPart.Head,1.4f,1.3f,1.4f),new(BodyPart.Joint,1.5f,1.4f,1.4f),new(BodyPart.Body,1,1,1),new(BodyPart.Limb,.8f,.8f,.8f)};
    public static readonly PartRule[] SaintParts={new(BodyPart.Head,.5f,.8f,.6f),new(BodyPart.Plate,.22f,.4f,.3f),new(BodyPart.Limb,.3f,.5f,.4f),new(BodyPart.Body,.3f,.5f,.4f),new(BodyPart.Gap,2.4f,2.2f,2)};
    // Hide over bone, and a breast that was opened and cannot be shut.
    public static readonly PartRule[] ImmuredParts={new(BodyPart.Head,1.3f,1.2f,1.3f),new(BodyPart.Plate,.5f,.6f,.5f),new(BodyPart.Limb,.75f,.8f,.75f),new(BodyPart.Hind,.85f,.9f,.85f),new(BodyPart.Body,1,1,1),new(BodyPart.Gap,2,1.8f,1.7f)};
    public static readonly PartRule[] VotiveParts={new(BodyPart.Head,1.4f,1,1),new(BodyPart.Limb,.5f,.5f,.5f),new(BodyPart.Body,1,1,1)};
    public static bool Bind(MonsterVolumes v,MonsterBrain brain,MonsterMotion motion)
    {
        var body=brain.transform;Vector3 P(string n)=>motion.Point(n);bool Has(string n)=>motion.Joint(n);
        switch(brain.data.Body)
        {
            case Tribe.SeaBishop:
                if(Has("ShellL"))
                {
                    // The crab: the mask before, two lids of shell, claws and legs, the bell and the chapel on its back.
                    v.Track("Mask",()=>P("Horn")+body.forward*.75f-body.up*.62f,.95f,BodyPart.Head);
                    foreach(var s in new[]{"L","R"})
                    {
                        float x=s=="L"?-1:1;v.Track("Lid"+s,()=>Vector3.Lerp(P("Body"),P("Shell"+s),.55f)+body.up*.35f,1.05f,BodyPart.Plate);v.Track("Rim"+s,()=>P("Shell"+s)+body.up*.12f,.62f,BodyPart.Plate);
                        v.Span("Arm"+s,"Fore"+s,.5f,.42f,BodyPart.Limb);v.Span("Fore"+s,"Palm"+s,.55f,.42f,BodyPart.Limb);v.Span("Palm"+s,"Finger"+s,.45f,s=="R"?.72f:.52f,BodyPart.Plate);v.Span("Finger"+s,"ClawTip"+s,.6f,.36f,BodyPart.Plate);
                        for(int n=0;n<4;n++){v.Span("Thigh"+n+s,"Shin"+n+s,.45f,.32f,BodyPart.Limb);v.Span("Shin"+n+s,"Toe"+n+s,.02f,.28f,BodyPart.Joint);v.Span("Shin"+n+s,"Toe"+n+s,.55f,.25f,BodyPart.Limb);v.Track("Foot"+n+s,()=>P("Toe"+n+s)+motion.Joint("Toe"+n+s).up*.45f,.2f,BodyPart.Limb);}
                    }
                    v.Track("Belly",()=>P("Body")-body.up*.35f,.95f,BodyPart.Body);v.Track("Bell",()=>P("Bell")+motion.Joint("Bell").up*.6f,.85f,BodyPart.Joint);v.Track("Chapel",()=>P("Chapel")+body.up*.8f,.8f,BodyPart.Plate);
                    return true;
                }
                v.Span("Neck2","Head",.9f,.30f,BodyPart.Head);v.Track("Mitre",()=>P("Head")+motion.Joint("Head").up*.62f,.30f,BodyPart.Head);
                v.Span("Spine2","Chest",.9f,.42f,BodyPart.Body);v.Span("Hips","Spine2",.4f,.40f,BodyPart.Body);
                foreach(var s in new[]{"L","R"}){v.Track("Pauldron"+s,()=>P("UpperArm"+s),.27f,BodyPart.Shoulder);v.Span("UpperArm"+s,"Forearm"+s,.55f,.17f,BodyPart.Limb);v.Span("Forearm"+s,"Hand"+s,.5f,.16f,BodyPart.Plate);}
                for(int n=1;n<10;n++)v.Span("Tail"+n,"Tail"+(n+1),.5f,Mathf.Lerp(.42f,.15f,n/10f),BodyPart.Hind);
                return true;
            case Tribe.Relicback:
                v.Track("Vessel",()=>P("Vessel")+motion.Joint("Vessel").up*.22f,.34f,BodyPart.Plate);v.Track("Face",()=>P("Body")+body.forward*.20f,.17f,BodyPart.Head);v.Track("Under",()=>P("Body")-body.up*.02f,.20f,BodyPart.Body);
                foreach(var s in new[]{"L","R"}){v.Span("Palm"+s,"ClawTip"+s,.4f,.13f,BodyPart.Plate);for(int n=0;n<4;n++)v.Span("Thigh"+n+s,"Toe"+n+s,.5f,.09f,BodyPart.Limb);}
                return true;
            case Tribe.Penitent:
            case Tribe.VigilSaint:
            {
                bool stone=brain.data.Body==Tribe.VigilSaint;float k=stone?1.22f:1;
                v.Span("Neck","Head",.8f,.17f*k,BodyPart.Head);v.Span("Spine2","Chest",.9f,.24f*k,BodyPart.Body);v.Span("Hips","Spine2",.4f,.25f*k,BodyPart.Body);
                v.Track("Skirt",()=>P("Hips")-body.up*.35f*k,.27f*k,stone?BodyPart.Plate:BodyPart.Body);v.Track("Hem",()=>P("Hips")-body.up*.75f*k,.29f*k,stone?BodyPart.Plate:BodyPart.Limb);
                foreach(var s in new[]{"L","R"}){v.Span("UpperArm"+s,"Forearm"+s,.5f,.10f*k,BodyPart.Limb);v.Span("Forearm"+s,"Hand"+s,.55f,.09f*k,BodyPart.Limb);}
                // The gold that holds a saint together is where it comes apart.
                if(stone){v.Track("Seam",()=>P("Chest")+body.forward*.16f,.21f,BodyPart.Gap);v.Track("Crack",()=>P("Hips")+body.forward*.2f+body.right*.08f,.17f,BodyPart.Gap);v.GapsOpen=true;}
                return true;
            }
            case Tribe.Immured:
            {
                // Which way its breast is turned: down, on all fours; at you, when it stands up to strike.
                Vector3 Front(){var up=P("Neck")-P("Chest");return Vector3.Cross(P("UpperArmR")-P("UpperArmL"),up).normalized;}
                v.Span("Neck","Head",.9f,.17f,BodyPart.Head);v.Span("Spine2","Chest",.7f,.21f,BodyPart.Body);v.Span("Hips","Spine2",.35f,.21f,BodyPart.Hind);
                v.Track("Back",()=>P("Chest")-Front()*.14f,.20f,BodyPart.Plate);v.Track("Heart",()=>Vector3.Lerp(P("Chest"),P("Neck"),.35f)+Front()*.15f,.19f,BodyPart.Gap);v.GapsOpen=true;
                foreach(var s in new[]{"L","R"}){v.Span("UpperArm"+s,"Forearm"+s,.5f,.10f,BodyPart.Limb);v.Span("Forearm"+s,"Hand"+s,.55f,.09f,BodyPart.Limb);v.Span("Thigh"+s,"Shin"+s,.5f,.12f,BodyPart.Hind);v.Span("Shin"+s,"Foot"+s,.5f,.09f,BodyPart.Limb);}
                return true;
            }
            case Tribe.SluiceEel:
                v.Span("Skull","Snout",.4f,.20f,BodyPart.Head);v.Span("Skull","Snout",-.45f,.21f,BodyPart.Joint);
                for(int n=0;n<8;n++)v.Span("Coil"+n,"Coil"+(n+1),.5f,Mathf.Lerp(.23f,.10f,n/8f),n<6?BodyPart.Body:BodyPart.Limb);
                return true;
            case Tribe.Votive:
                v.Track("Bell",()=>P("Bell")+body.up*.05f,.34f,BodyPart.Body);v.Track("Lamp",()=>P("Lamp"),.15f,BodyPart.Head);v.Track("Trail",()=>P("Bell")-body.up*.45f,.24f,BodyPart.Limb);
                return true;
        }
        return false;
    }
}

public static class CathedralEcology
{
    public static readonly Tribe[] Kinds={Tribe.Relicback,Tribe.Penitent,Tribe.SluiceEel,Tribe.VigilSaint,Tribe.Votive,Tribe.Immured};
    public static bool Native(Tribe t)=>t==Tribe.SeaBishop || System.Array.IndexOf(Kinds,t)>=0;
    // Feet that belong in the water are not slowed by it.
    public static bool AtHome(MonsterBrain b)=>b && b.data && b.data.Body is Tribe.SluiceEel or Tribe.SeaBishop or Tribe.Relicback;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        var rules=KinTuning.Live.rules.ToList();
        void Kin(Tribe a,Tribe b,Relation r){if(!rules.Any(x=>x.from==a && x.to==b))rules.Add(new KinRule(a,b,r));}
        // The eels take a Relicback that comes down to the water and keep away from anything that stings through it.
        Kin(Tribe.SluiceEel,Tribe.Relicback,Relation.Predator);Kin(Tribe.Relicback,Tribe.SluiceEel,Relation.Fearful);Kin(Tribe.SluiceEel,Tribe.Votive,Relation.Fearful);Kin(Tribe.SluiceEel,Tribe.Scavenger,Relation.Predator);
        // What was kept in the statues is everybody's enemy, and they know it.
        Kin(Tribe.Penitent,Tribe.Immured,Relation.Hostile);Kin(Tribe.Immured,Tribe.Penitent,Relation.Hostile);Kin(Tribe.Relicback,Tribe.Immured,Relation.Fearful);Kin(Tribe.SluiceEel,Tribe.Immured,Relation.Fearful);
        // The drowned are nobody's enemy here, and everything answers what sleeps in the High Altar.
        foreach(var t in Kinds){Kin(Tribe.SeaBishop,t,Relation.Allied);Kin(t,Tribe.SeaBishop,Relation.Allied);}
        KinTuning.Live.rules=rules.ToArray();
        var tuning=EcologyTuning.Live;var rows=(tuning.senses??new SenseRow[0]).ToList();
        void Row(SenseRow r){if(!rows.Any(x=>x!=null && x.tribe==r.tribe))rows.Add(r);}
        Row(new SenseRow(Tribe.Relicback,"Relicback: small eyes, a good ear for coin, no taste for a fight"){sight=.9f,hearing=1.1f,curiosity=1.3f,confidenceLoss=.18f,searchSeconds=6,roamRooms=1,roamEvery=70,interest=new[]{.3f,1,.6f,1.8f,.4f,.8f,1,.8f}});
        Row(new SenseRow(Tribe.Penitent,"Drowned Penitent: walks its round; roused, it follows a sound and forgets"){sight=.8f,confidenceLoss=.22f,searchSeconds=5,pursuit=.8f,interest=new[]{0,1,1,.4f,1.2f,.5f,1,1.4f}});
        Row(new SenseRow(Tribe.SluiceEel,"Sluice Eel: feels every step in the water, blind to what is dry"){sight=.7f,vibration=2.4f,curiosity=1.4f,smell=11,tracks=false,scentFloor=.05f,confidenceLoss=.16f,searchSeconds=7,interest=new[]{1.8f,1.5f,1,.4f,.6f,.6f,1.8f,.5f}});
        Row(new SenseRow(Tribe.VigilSaint,"Vigil Saint: knows where you are when you are not looking"){curiosity=0,searchSeconds=0,interest=new float[]{0,0,0,0,0,0,0,0}});
        Row(new SenseRow(Tribe.Immured,"Immured: one eye, and ears that have had nothing to hear for an age"){sight=1,hearing=1.5f,curiosity=1.2f,confidenceLoss=.05f,searchSeconds=16,pursuit=1.4f,interest=new[]{.6f,1.4f,1.4f,.6f,.8f,1,1.6f,1.4f}});
        Row(new SenseRow(Tribe.Votive,"Votive: drifts toward light"){sight=1.1f,hearing=.3f,curiosity=.8f,confidenceLoss=.3f,searchSeconds=3,roamRooms=1,roamEvery=40,interest=new[]{0,.2f,.4f,0,1.6f,0,.3f,.2f}});
        Row(new SenseRow(Tribe.SeaBishop,"Boss: its own hall and rules"){interest=new float[]{0,1,1,1,1,1,1,1}});
        tuning.senses=rows.ToArray();
        var resist=StatusTuning.Live.resist.ToList();
        void Keep(Tribe t,StatusKind k,float keep){if(!resist.Any(r=>r.tribe==t && r.kind==k))resist.Add(new StatusResistance{tribe=t,kind=k,keep=keep});}
        // The drowned have no blood to lose and nothing left to poison; stone has neither, and does not burn; an eel is all nerve.
        foreach(var k in new[]{StatusKind.Bleeding,StatusKind.Poisoned}){Keep(Tribe.Penitent,k,0);Keep(Tribe.VigilSaint,k,0);Keep(Tribe.Votive,k,0);}
        Keep(Tribe.VigilSaint,StatusKind.Burning,0);Keep(Tribe.VigilSaint,StatusKind.Frostbite,.4f);Keep(Tribe.VigilSaint,StatusKind.Shocked,0);Keep(Tribe.Penitent,StatusKind.Burning,1.3f);
        Keep(Tribe.SluiceEel,StatusKind.Shocked,1.6f);Keep(Tribe.SluiceEel,StatusKind.Burning,.5f);Keep(Tribe.Votive,StatusKind.Shocked,0);Keep(Tribe.Votive,StatusKind.Burning,1.4f);Keep(Tribe.Relicback,StatusKind.Bleeding,.5f);
        // Fire is what it has instead of blood.
        Keep(Tribe.Immured,StatusKind.Burning,0);Keep(Tribe.Immured,StatusKind.Bleeding,0);Keep(Tribe.Immured,StatusKind.Poisoned,0);Keep(Tribe.Immured,StatusKind.Frostbite,1.5f);
        StatusTuning.Live.resist=resist.ToArray();
    }
    // Asleep to its brain and still there to be seen: a procession, a statue, a vessel with something in it, an eel on a bare floor.
    public static bool Shown(MonsterBrain b)=>b && b.data && b.Motion!=null && System.Array.IndexOf(Kinds,b.data.Body)>=0 && !(b.TryGetComponent<SluiceEel>(out var eel) && eel.Away);
    // Metres of sea over a place, and whether two places lie in the same basin.
    public static float Depth(Vector3 at)=>CathedralTide.DepthAt(at);
    public static CathedralTide.Pool PoolOf(Vector3 at)
    {
        if(!CathedralTide.Live)return null;
        foreach(var p in CathedralTide.Live.Pools)
        {
            if(!p.floor)continue;var v=p.floor.InverseTransformPoint(at);
            if(Mathf.Abs(v.x)<p.half.x && Mathf.Abs(v.z)<p.half.y && v.y>-p.cut-.6f && v.y<4)return p;
        }
        return null;
    }
    // A sting let loose in water reaches everything standing in the same water.
    public static int Conduct(Vector3 at,Transform by,int damage,float reach)
    {
        var pool=PoolOf(at);if(pool==null || Depth(at)<=.04f && Depth(at+Vector3.down*1.6f)<=.04f)return 0;
        int n=0;SeaRing.Send(new Vector3(at.x,pool.floor.TransformPoint(0,pool.surface,0).y+.05f,at.z),18,reach,.05f,new Color(.65f,.95f,1,.6f));
        for(int i=Health.Active.Count-1;i>=0;i--)
        {
            if(i>=Health.Active.Count)continue;var h=Health.Active[i];
            if(!h || h.IsDead || h.transform==by || (h.transform.position-at).sqrMagnitude>reach*reach || PoolOf(h.transform.position)!=pool || Depth(h.transform.position)<=.05f)continue;
            n++;if(DungeonParty.Guest)continue;
            h.ReceiveHit(new CombatImpact(by?by:h.transform.root==h.transform?CathedralTide.Live.transform:h.transform.root,h.transform.position+Vector3.up*.4f,"VotiveShock","Votive",damage,.4f,0,shock));
            if(!h.IsDead)StatusBearer.Apply(h,StatusKind.Shocked);
        }
        return n;
    }
    static readonly MonsterStrike shock=new(){id="VotiveShock",damage=14,stagger=.4f,blockable=false,defense=Defense.None};
}

// Walks a body whose brain is asleep: over the NavMesh to a place, feet on the floor. True when it is there.
public sealed class SleepWalk
{
    // Made on the first step: Unity allows no path in the constructor of a component, and a creature's own SleepWalk is made there.
    NavMeshPath path;readonly Vector3[] corners=new Vector3[32];int count,at;float next;Vector3 aim;
    public Vector3 Heading {get;private set;}
    public bool Lost {get;private set;}
    public bool Go(Transform body,Vector3 goal,float speed,float turn,float close=.35f)
    {
        var here=body.position;var flat=goal-here;flat.y=0;Heading=Vector3.zero;if(flat.magnitude<=close)return true;
        if(Time.time>=next || (goal-aim).sqrMagnitude>1)
        {
            path??=new NavMeshPath();next=Time.time+.5f;aim=goal;count=0;at=1;Lost=true;
            if(NavMesh.SamplePosition(here,out var a,1.5f,NavMesh.AllAreas) && NavMesh.SamplePosition(goal,out var b,2,NavMesh.AllAreas) && NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status!=NavMeshPathStatus.PathInvalid){count=path.GetCornersNonAlloc(corners);Lost=count<2;}
        }
        if(Lost)return false;
        Vector3 to;while(true){to=corners[Mathf.Min(at,count-1)]-here;to.y=0;if(to.magnitude>.25f || at>=count-1)break;at++;}
        if(to.sqrMagnitude<.0004f)return true;
        Heading=to.normalized;body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(Heading),turn*Time.deltaTime);
        var step=here+Heading*Mathf.Min(speed*Time.deltaTime,to.magnitude);if(NavMesh.SamplePosition(step,out var floor,1,NavMesh.AllAreas))step=floor.position;body.position=step;return false;
    }
    public void Forget(){count=0;next=0;}
}
