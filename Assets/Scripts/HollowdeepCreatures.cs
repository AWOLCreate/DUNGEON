using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase X milestones 10-13 (sections 38-44): the Hollowdeep creature families and the ground they feel through.
//
// Vibration is a second sense beside hearing, not a copy of it. It travels through the floor, not the air:
//  - only things that strike the ground make it (mining, footfalls, running, landing, heavy drops, carts, machinery,
//    falls of rock, creatures' own weight); speech, spells and a sneaking step carry none;
//  - it ignores line of sight and walls, but fades with each room it has to cross and with every metre of height
//    between source and listener (a ledge above or a level below is nearly silent);
//  - timber and iron (platforms, lifts, rails) carry it further; loose rubble swallows it;
//  - each creature has its own sensitivity (MonsterDefinition.groundSense).

public static class GroundShake
{
    // Share of an airborne noise that goes into the rock, by NoiseKind.
    // Sneak, Footstep, Whisper, Voice, Sprint, Drop, Shout, Combat, Magic, Mechanism, Landing
    public static readonly float[] share={0,.4f,0,0,.5f,.4f,0,.25f,0,.6f,.8f};
    public static float Strength(in NoiseEvent e)=>e.kind>=0 && (int)e.kind<share.Length?e.intensity*share[(int)e.kind]:0;
    public static int Felt {get;private set;}
    public static int RoomOf(Vector3 p)
    {
        var w=KistaWorld.Live;
        if(!w || w.plan==null)return -1;
        var rooms=w.Rooms;
        for(int i=0;i<rooms.Length && i<w.plan.rooms.Count;i++)
        {
            var l=rooms[i].InverseTransformPoint(p);var r=w.plan.rooms[i];
            if(Mathf.Abs(l.x)<=r.width*.5f+.5f && Mathf.Abs(l.z)<=r.length*.5f+.5f && l.y>-8 && l.y<r.height+2)return i;
        }
        return -1;
    }
    // Rooms between two places: the same room carries fully, each passage crossed costs some.
    public static float Link(Vector3 from,Vector3 to)
    {
        int a=RoomOf(from),b=RoomOf(to);
        if(a<0 || b<0)return .85f;
        if(a==b)return 1;
        var ways=KistaWorld.Live.plan.ways;
        var seen=new HashSet<int>{a};var edge=new List<int>{a};
        for(int hop=1;hop<=3;hop++)
        {
            var next=new List<int>();
            foreach(int r in edge)foreach(var w in ways)
            {
                int o=w.a==r?w.b:w.b==r?w.a:-1;
                if(o<0 || !seen.Add(o))continue;
                if(o==b)return hop==1?.7f:hop==2?.4f:.2f;
                next.Add(o);
            }
            edge=next;
        }
        return .1f;
    }
    static readonly RaycastHit[] under=new RaycastHit[6];
    public static float Surface(Vector3 at)
    {
        int n=Physics.RaycastNonAlloc(at+Vector3.up*.4f,Vector3.down,under,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float best=float.MaxValue;Transform floor=null;
        for(int i=0;i<n;i++)if(under[i].distance<best && !under[i].collider.GetComponentInParent<Health>()){best=under[i].distance;floor=under[i].transform;}
        for(var t=floor;t;t=t.parent)
        {
            string s=t.name;
            if(s.Contains("Platform") || s.Contains("Lift") || s.Contains("Cage") || s.Contains("Rail") || s.Contains("Track") || s.Contains("Cart") || s.Contains("Deck"))return 1.25f;
            if(s.Contains("Rockfall") || s.Contains("Talus") || s.Contains("Heap") || s.Contains("Rubble"))return .6f;
            if(t.GetComponent<KistaWorld>())break;
        }
        return 1;
    }
    // 0-1 at a listener's feet.
    public static float Reach(Vector3 from,float strength,Vector3 at,float sensitivity)
    {
        float carry=strength*Mathf.Max(0,sensitivity);
        var flat=from-at;float rise=Mathf.Abs(flat.y);flat.y=0;
        float d=flat.magnitude;
        if(carry<=0 || d>=carry)return 0;
        float s=(1-d/carry)*Mathf.Pow(.75f,d/10);
        if(rise>2)s*=Mathf.Exp(-(rise-2)/2.5f);
        if(s<.03f)return 0;
        s*=Link(from,at)*Surface(from);
        if(s>0)Felt++;
        return Mathf.Clamp01(s);
    }
}

public sealed partial class MonsterBrain
{
    public int GroundFelt {get;private set;}
    // Every creature awake in the world.
    public static IReadOnlyList<MonsterBrain> All=>group;
    // Takes a quarry it has felt rather than seen: it knows where the last footfall came from, nothing more.
    public void Quarry(Health prey,Vector3 where)
    {
        if(Life==null || Life.IsDead || !prey || prey.IsDead)return;
        // Prey that is another creature is a feud: its blows land on it as they would on a player.
        if(prey.TryGetComponent<MonsterBrain>(out var other) && other!=this){feudWith=prey;Feuds++;}
        Choose(prey,1.5f);last=where;Seen=false;
        if(State is HuntState.Idle or HuntState.Listen or HuntState.Investigate or HuntState.Search or HuntState.Return)Enter(HuntState.Alert);
    }
    // A vibration through the floor: like a sound, it points somewhere to look, but it is placed more roughly.
    public void FeelGround(Vector3 at,Transform source,float strength)
    {
        if(Life==null || Life.IsDead || !isActiveAndEnabled)return;
        GroundFelt++;
        strength=Mathf.Clamp01(strength*Mathf.Max(1,DungeonDirector.Activity));
        var blur=Random.insideUnitCircle*((1-strength)*2f);
        var where=at+new Vector3(blur.x,0,blur.y);
        if(Target)
        {
            if(!Seen && source==Target.transform){last=where;lost=Mathf.Max(lost,Time.time+data.memory*.5f);}
            return;
        }
        if(Committed || State==HuntState.Flinch || State==HuntState.Stagger || State==HuntState.Alert)return;
        // A hunter by feel (ground sense 2 and up) takes a player whose tread it feels clearly as its quarry, unseen:
        // it follows each new footfall, and loses a quarry that stands still once its memory runs out.
        if(data.groundSense>=2 && strength>=.45f && source && source.GetComponent<PlayerAttack>() && source.TryGetComponent<Health>(out var prey) && !prey.IsDead
           && Flat(where-Origin).magnitude<=data.leash*data.reachOut)
        {
            Quarry(prey,where);
            return;
        }
        HeardAt=where;HeardTime=Time.time;HeardKind=NoiseKind.Landing;
        Suspicion=Mathf.Clamp01(Suspicion+strength*.6f);
        var rules=SenseTuning.Live;
        bool inside=Flat(where-Origin).magnitude<=data.leash*data.reachOut;
        if(Suspicion<rules.curious || !inside)
        {
            if(State==HuntState.Idle || State==HuntState.Patrol || State==HuntState.Return || State==HuntState.Migrate)Enter(HuntState.Listen);
        }
        else if(State!=HuntState.Investigate)
        {
            if(State==HuntState.Listen && Age<rules.listenSeconds*.5f)return;
            Enter(State==HuntState.Search?HuntState.Investigate:HuntState.Listen);
        }
    }
    // A scripted moment (a boss transition) ends the blow under way at once: nothing more of it lands.
    public void Halt(){if(Strike==null)return;Strike=null;resolved.Clear();Enter(HuntState.Position);}
    // A boss may commit to a blow from beyond the range the brain closes to: a charge, a rupture along the floor.
    public bool Ready(MonsterStrike attack)=>!reuse.TryGetValue(attack,out var until) || Time.time>=until;
    public bool Commit(MonsterStrike attack)
    {
        if(attack==null || !enabled || Life==null || Life.IsDead || !Target || Committed || !Ready(attack))return false;
        if(State is not (HuntState.Pursue or HuntState.Position or HuntState.Alert or HuntState.Investigate))return false;
        Enter(HuntState.Prepare);Strike=priorMove=attack;attempts++;
        began=Time.time;resolved.Clear();SetOut(attack,0);reuse[attack]=began+attack.Duration+attack.cooldown;
        warning=AudioCuePlayer.Play(attack.id,Eye,Bus.Attacks,.64f,false,25,attack.cue);
        if(attack.defense==Defense.None)AudioCuePlayer.Play("Warning",Eye,Bus.Attacks,.41f,false,27);
        return true;
    }
    // Moves the place it guards and wanders about, such as onto a seam it feeds from.
    public void Rehome(Vector3 at){Origin=at;}
    // Sends it to stand somewhere else, walking: a guard's round, or back to its post.
    public void Station(Vector3 at){Origin=at;if(!Target && !Committed && State is HuntState.Idle or HuntState.Patrol)Enter(HuntState.Return);}
    // Goes to look at something it was told of, not something it sensed itself.
    public void Inspect(Vector3 at)
    {
        if(Life==null || Life.IsDead || Target || Committed)return;
        HeardAt=at;HeardTime=Time.time;HeardKind=NoiseKind.Mechanism;
        Suspicion=1;
        Enter(HuntState.Investigate);
    }
}

// Hit regions for the Hollowdeep families, by their own bone names.
public static class CreatureAnatomy
{
    public static readonly PartRule[] CrystalbackParts={
        new(BodyPart.Head,1.2f,1.2f,1.2f),new(BodyPart.Joint,1.8f,1.6f,1.5f),new(BodyPart.Plate,.45f,.6f,.4f),
        new(BodyPart.Limb,.8f,.9f,.8f),new(BodyPart.Body,1.1f,1.1f,1),new(BodyPart.Gap,1.6f,1.5f,1.3f)};
    public static readonly PartRule[] DeepcrawlerParts={
        new(BodyPart.Head,1.5f,1.3f,1.4f),new(BodyPart.Plate,.5f,.7f,.45f),new(BodyPart.Limb,.9f,.8f,.9f),new(BodyPart.Body,1.1f,1,1.1f)};
    public static readonly PartRule[] ColossusParts={
        new(BodyPart.Head,1.3f,1.2f,1.3f),new(BodyPart.Joint,1.4f,1.6f,1.4f),new(BodyPart.Plate,.3f,.45f,.3f),new(BodyPart.Limb,.75f,.7f,.75f),new(BodyPart.Body,.85f,.8f,.85f),new(BodyPart.Gap,2.2f,2,2.2f)};
    public static readonly PartRule[] SentinelParts={
        new(BodyPart.Head,1.3f,1.2f,1.3f),new(BodyPart.Joint,1.5f,1.7f,1.5f),new(BodyPart.Plate,.35f,.5f,.35f),new(BodyPart.Limb,.7f,.7f,.7f),new(BodyPart.Body,.8f,.8f,.8f),new(BodyPart.Gap,2.2f,2,2.2f)};
    public static readonly PartRule[] BurrowerParts={
        new(BodyPart.Head,1.4f,1.3f,1.4f),new(BodyPart.Joint,1.6f,1.8f,1.6f),new(BodyPart.Limb,.8f,.8f,.8f),new(BodyPart.Body,1,1,1)};
    public static bool Bind(MonsterVolumes v,MonsterBrain brain,MonsterMotion motion)
    {
        if(CathedralAnatomy.Bind(v,brain,motion))return true;
        var body=brain.transform;
        Vector3 P(string n)=>motion.Point(n);
        // The middle of a frill fan: out to its own side of the head and up a little.
        Vector3 Fan(string n){var p=P(n);return p+(body.InverseTransformPoint(p).x>=0?body.right:-body.right)*.14f+body.up*.1f;}
        if(brain.data.Body==Tribe.Bat)
        {
            // A small body on the wing: the trunk, the head, and two wings that are the easier mark.
            v.Span("Core","Skull",.4f,.24f,BodyPart.Body);
            v.Span("Skull","Fang",.3f,.15f,BodyPart.Head);
            foreach(var s in new[]{"L","R"})v.Span("Wing"+s,"WingTip"+s,.5f,.2f,BodyPart.Limb);
            return true;
        }
        if(brain.data.Body==Tribe.Spider)
        {
            v.Span("Core","Abdomen",.75f,.32f,BodyPart.Body);
            v.Span("Abdomen","Core",.9f,.24f,BodyPart.Body);
            v.Span("Core","Skull",.9f,.17f,BodyPart.Head);
            for(int n=0;n<4;n++)foreach(var s in new[]{"L","R"}){v.Span("Leg"+n+s,"Shin"+n+s,.6f,.08f,BodyPart.Limb);v.Span("Shin"+n+s,"Foot"+n+s,.45f,.07f,BodyPart.Limb);}
            return true;
        }
        if(brain.data.Body==Tribe.Deepcrawler)
        {
            v.Span("Skull","MawTip",.3f,.17f,BodyPart.Head);
            v.Span("Withers","Skull",.4f,.16f,BodyPart.Body);
            v.Span("Spine","Withers",.5f,.18f,BodyPart.Body);
            v.Span("Croup","Spine",.5f,.19f,BodyPart.Body);
            v.Span("Tail","Tail2",.2f,.18f,BodyPart.Body);
            v.Span("Tail2","Tail3",.5f,.15f,BodyPart.Body);
            v.Span("Tail3","TailTip",.5f,.11f,BodyPart.Limb);
            // The mineral plates on its back: struck from above, they turn blows.
            foreach(var seg in new[]{"Withers","Spine","Croup","Tail","Tail2"})
                v.Track("Back"+seg,()=>P(seg)+body.up*.09f*(Vector3.Dot(body.up,Vector3.up)>=0?1:-1),.15f,BodyPart.Plate);
            for(int n=0;n<5;n++)
                foreach(var s in new[]{"L","R"})v.Span("Shin"+n+s,"Leg"+n+s,.5f,.06f,BodyPart.Limb);
            return true;
        }
        if(brain.data.Body==Tribe.Colossus)
        {
            // Seven metres of machine on two bell boots. What a sword reaches is low: the collars of the boots and the wrists
            // are his joints; the knees are three metres up.
            v.reach=9;
            v.Span("Neck","Head",.6f,.55f,BodyPart.Head);
            v.Track("PlateC",()=>P("PlateC")+body.forward*.1f,.85f,BodyPart.Plate);
            v.Track("PlateB",()=>P("PlateB"),.75f,BodyPart.Plate);
            v.Track("PlateL",()=>P("PlateL")+body.up*.15f,.75f,BodyPart.Plate);
            v.Track("PlateR",()=>P("PlateR")+body.up*.15f,.75f,BodyPart.Plate);
            v.Span("Chest","Neck",.4f,1.15f,BodyPart.Body);
            v.Span("Pelvis","Chest",.4f,.9f,BodyPart.Body);
            foreach(var s in new[]{"L","R"})
            {
                v.Span("Shoulder"+s,"Fore"+s,.5f,.45f,BodyPart.Limb);
                v.Span("Fore"+s,"Hand"+s,.45f,.45f,BodyPart.Limb);
                v.Track("Wrist"+s,()=>P("Hand"+s),.7f,BodyPart.Joint);
                v.Span("Thigh"+s,"Shin"+s,.5f,.5f,BodyPart.Limb);
                v.Span("Shin"+s,"Foot"+s,.45f,.5f,BodyPart.Limb);
                v.Track("Collar"+s,()=>P("Foot"+s),.75f,BodyPart.Joint);
                // The bell of the boot, down to the floor: iron that rings and gives little.
                v.Track("Boot"+s,()=>{var p=P("Foot"+s);p.y=body.position.y+.6f;return p;},1.25f,BodyPart.Plate);
            }
            // The hammer in the right fist, the claw at the end of the left.
            v.Span("Hammer","HammerTip",.5f,.35f,BodyPart.Limb);
            v.Span("HammerJet","HammerTip",.5f,.95f,BodyPart.Limb);
            v.Span("HandL","ClawTip",.55f,.55f,BodyPart.Limb);
            return true;
        }
        if(brain.data.Body==Tribe.Sentinel)
        {
            v.Span("Nape","Skull",.6f,.2f,BodyPart.Head);
            // Breast plate over the furnace, and the two pauldrons.
            v.Track("PlateC",()=>P("PlateC")-body.up*.04f,.31f,BodyPart.Plate);
            v.Track("PlateL",()=>P("PlateL")-body.up*.12f-body.right*.11f,.28f,BodyPart.Plate);
            v.Track("PlateR",()=>P("PlateR")-body.up*.12f+body.right*.11f,.28f,BodyPart.Plate);
            v.Span("Spine","Withers",.7f,.5f,BodyPart.Body);
            v.Span("Croup","Spine",.3f,.36f,BodyPart.Body);
            foreach(var s in new[]{"L","R"})
            {
                v.Span("Shoulder"+s,"Fore"+s,.5f,.15f,BodyPart.Limb);
                v.Track("Elbow"+s,()=>P("Fore"+s),.16f,BodyPart.Joint);
                v.Span("Fore"+s,"Foot"+s,.5f,.22f,BodyPart.Limb);
                v.Span("Foot"+s,"FistTip"+s,.3f,.26f,BodyPart.Limb);
                v.Span("Haunch"+s,"Calf"+s,.5f,.17f,BodyPart.Limb);
                v.Track("Knee"+s,()=>P("Calf"+s),.15f,BodyPart.Joint);
                v.Span("Calf"+s,"Heel"+s,.5f,.15f,BodyPart.Limb);
            }
            return true;
        }
        if(brain.data.Body==Tribe.Burrower)
        {
            v.Span("Skull","Jaw",.4f,.2f,BodyPart.Head);
            v.Span("Skull","MuzzleTip",.65f,.12f,BodyPart.Head);
            // The two sensory frills: soft, and they break.
            v.Track("FrillL",()=>Fan("FrillL"),.16f,BodyPart.Joint);
            v.Track("FrillR",()=>Fan("FrillR"),.16f,BodyPart.Joint);
            v.Span("Withers","Nape",.2f,.25f,BodyPart.Body);
            v.Span("Spine","Withers",.5f,.29f,BodyPart.Body);
            v.Span("Croup","Spine",.2f,.27f,BodyPart.Body);
            v.Span("Tail","TailTip",.4f,.1f,BodyPart.Limb);
            foreach(var s in new[]{"L","R"})
            {
                v.Span("Shoulder"+s,"Fore"+s,.5f,.11f,BodyPart.Limb);
                v.Span("Fore"+s,"Foot"+s,.5f,.08f,BodyPart.Limb);
                v.Span("Haunch"+s,"Calf"+s,.4f,.12f,BodyPart.Limb);
                v.Span("Calf"+s,"Heel"+s,.5f,.07f,BodyPart.Limb);
            }
            return true;
        }
        if(brain.data.Body!=Tribe.Crystalback)return false;
        v.Span("Skull","Jaw",.35f,.3f,BodyPart.Head);
        v.Span("Horn","HornTip",.3f,.14f,BodyPart.Plate);
        // The throat gland under the jaw: always bare.
        v.Track("Gland",()=>P("Skull")-body.up*.24f+body.forward*.02f,.17f,BodyPart.Joint);
        v.Span("Withers","Nape",.3f,.45f,BodyPart.Plate);
        v.Span("Spine","Withers",.5f,.5f,BodyPart.Plate);
        v.Span("Croup","Spine",.1f,.48f,BodyPart.Plate);
        // The pale belly between the legs.
        v.Track("Belly",()=>Vector3.Lerp(P("Spine"),P("Withers"),.3f)-body.up*.42f,.32f,BodyPart.Body);
        v.Span("Tail","Club",.5f,.2f,BodyPart.Limb);
        v.Span("ClubTip","Club",.1f,.24f,BodyPart.Plate);
        foreach(var s in new[]{"L","R"})
        {
            v.Span("Shoulder"+s,"Fore"+s,.45f,.21f,BodyPart.Limb);
            v.Span("Fore"+s,"Foot"+s,.5f,.17f,BodyPart.Limb);
            v.Span("Haunch"+s,"Calf"+s,.45f,.23f,BodyPart.Limb);
            v.Span("Calf"+s,"Heel"+s,.5f,.17f,BodyPart.Limb);
        }
        for(int i=0;i<Crystalback.Ridge;i++){string n="Crystal"+i;v.Track(n,()=>P(n)+body.up*.18f,.26f,BodyPart.Plate);}
        return true;
    }
}
