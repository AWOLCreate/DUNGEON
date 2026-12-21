using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase X milestone 16 (sections 58-68): the Furnace Breach and the Iron Colossus's second phase, and its rewards.
//   xw run PhaseXColossusTwo.Run
[InitializeOnLoad]
public static class PhaseXColossusTwo
{
    const string Key="PhaseX.colossus2";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static IronColossus boss;
    static Transform hall;
    static Camera view;
    static Transform viewParent;
    static int mark,mark2,peak,pierHits;
    static float t0,glow0;
    static bool flag;
    static Vector3 spot;
    static PhaseXColossusTwo(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetString(Key,"run");
        SessionState.SetInt("Kista.Seed",7);
        SessionState.SetInt("Kista.Force",2);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(SessionState.GetString(Key,"")=="run")
        {
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXColossusTwo.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            SessionState.SetString(Key,"steps");frames=0;
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        if(boss)peak=Mathf.Max(peak,boss.ActiveHazards);
        if(boss && frames>0 && frames%300==0)Debug.Log($"X note {steps.Peek().label}: {boss.Now} hp {boss.Brain.Life.CurrentHealth} {boss.Brain.State} move {Move} range {Flat(me.transform.position-boss.transform.position).magnitude:0.0} at {hall.InverseTransformPoint(boss.transform.position)}");
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.SetInt("Kista.Force",-1);EditorApplication.Exit(code);}
    static void Put(Vector3 p)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=p+Vector3.up*.05f;cc.enabled=true;
        Physics.SyncTransforms();
    }
    static Vector3 Ground(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,3,NavMesh.AllAreas)?hit.position:at;
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    static Vector3 Inward=>Flat(hall.position-boss.transform.position).magnitude>4?Flat(hall.position-boss.transform.position).normalized:Flat(boss.transform.forward).normalized;
    static void Front(float distance,float side=0)
    {
        var b=boss.transform;var ahead=Inward;
        Put(Ground(b.position+ahead*distance+Vector3.Cross(Vector3.up,ahead)*side));
        me.transform.rotation=Quaternion.LookRotation(Flat(b.position-me.transform.position));
    }
    static string Move=>boss.Brain.Strike?.id;
    static bool Free=>boss.Brain.Strike==null;
    static void Hit(Vector3 at,int damage,BodyPart part=BodyPart.Body)=>
        boss.Brain.Life.ReceiveHit(new CombatImpact(me.transform,at,"Test","Blunt",damage,0,0,null,at-me.transform.position,part,1));
    static void Blow(string id,string label,Action setup,Action during,int limit=30*30)
    {
        bool began=false;
        steps.Enqueue((label+" prepared",()=>{boss.Only(id);setup();began=false;return true;},2));
        steps.Enqueue((label,()=>{
            if(Move==id)began=true;
            if(began)during?.Invoke();
            else if(frames%60==30)setup();
            return began && Free;},limit));
    }
    static int PierContacts()
    {
        var b=boss.transform;
        return Physics.OverlapCapsule(b.position+Vector3.up*1.7f,b.position+Vector3.up*4.8f,boss.Brain.data.radius*.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            .Count(c=>c.transform.IsChildOf(hall) && c.name=="Pillar");
    }
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();
        Time.captureFramerate=30;
        steps.Enqueue(("furnish",()=>frames>3,5));
        steps.Enqueue(("grow",()=>{
            if(world.plan.boss<0 && world.plan.day<3 && frames%20==1)world.Grow();
            return world.plan.boss>=0 && frames>25;},30*6));
        steps.Enqueue(("enter",()=>{
            hall=world.Rooms[world.plan.boss];boss=world.Colossus;
            foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(m!=boss.Brain)Object.DestroyImmediate(m.gameObject);
            foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;
            life.ConfigureState(100000,100000,false);
            Put(Ground(hall.TransformPoint(0,0,0)));
            view=Camera.main;viewParent=view?view.transform.parent:null;
            return true;},2));
        steps.Enqueue(("rise",()=>boss.Now==IronColossus.Phase.Fighting,30*10));
        // ---- 58. Furnace Breach ----
        steps.Enqueue(("wear it down",()=>{
            Ok(Mathf.Abs(boss.breachAt-.5f)<.001f,$"the breach comes at {boss.breachAt:P0} health, and the threshold is a setting");
            // Down to just above the threshold, with a faultline under way.
            for(int i=0;i<40 && boss.Brain.Life.HealthPercent>boss.breachAt+.03f;i++)Hit(boss.transform.position+Vector3.up*3+boss.transform.forward,60);
            Ok(boss.Now==IronColossus.Phase.Fighting && !boss.Breached,$"above the threshold it is still in its first phase ({boss.Brain.Life.HealthPercent:P0})");
            return true;},2));
        Blow("ColossusFaultline","faultline before the breach",()=>Front(6.5f),()=>{
            if(flag || boss.Telegraph.Count==0)return;
            flag=true;
            for(int i=0;i<20 && !boss.Breached;i++)Hit(boss.transform.position+Vector3.up*3+boss.transform.forward,60);
        },30*20);
        steps.Enqueue(("breaching",()=>{
            Ok(flag && boss.Breaches==1 && boss.Now==IronColossus.Phase.Breaching,"crossing the threshold begins the Furnace Breach");
            Ok(boss.Telegraph.Count==0 && boss.ActiveHazards==0 && boss.Brain.Strike==null && !boss.Brain.enabled,"what it was doing stops, and its drawings and hazards are cleared");
            Ok(boss.Brain.Life.Invulnerable,"it cannot be killed mid-transition");
            glow0=boss.FurnaceGlow;t0=Time.time;
            return true;},2));
        steps.Enqueue(("transition",()=>boss.Now==IronColossus.Phase.Uncontained,30*9));
        steps.Enqueue(("settled",()=>{
            float took=boss.SettledAt-boss.BreachedAt;
            Ok(took>=boss.breachSeconds-.1f && took<boss.breachSeconds+.5f,$"the transition is its authored animation, played through ({took:0.0} s)");
            Ok(boss.Broken==IronColossus.Plates && boss.Shed.Count>=IronColossus.Plates,$"its plates are forced off ({boss.Broken} of {IronColossus.Plates})");
            Ok(boss.CoreBare && boss.GetComponent<MonsterVolumes>().GapsOpen,"the furnace core is bared");
            Ok(boss.PeakGlow>8 && boss.FurnaceGlow>glow0+2,$"its furnace burns far brighter ({glow0:0.0} to {boss.FurnaceGlow:0.0}, peak {boss.PeakGlow:0.0})");
            var rumble=hall.GetComponentsInChildren<AudioSource>().FirstOrDefault(a=>a.clip && a.clip.name.StartsWith("FoundryRumble"));
            Ok(rumble && rumble.pitch>1.2f,$"the foundry's machinery speeds up with it (pitch {(rumble?rumble.pitch:0):0.00})");
            Ok(!boss.Brain.Life.Invulnerable && boss.Brain.enabled,"and then it fights again");
            Ok(boss.Brain.Life.HealthPercent>boss.breachAt-.06f && boss.Brain.Life.HealthPercent<=boss.breachAt,$"no blow lands past the threshold while it breaches ({boss.Brain.Life.HealthPercent:P0} left)");
            var a=boss.Brain.data.attacks;
            Ok(a.Where(x=>IronColossus.PhaseOneMoves.Contains(x.id)).All(x=>x.weight==0) && a.Where(x=>IronColossus.PhaseTwoMoves.Contains(x.id)).All(x=>x.weight>0),"with a new library: Phase I's blows are put away");
            Ok(IronColossus.PhaseTwoMoves.All(id=>a.Any(x=>x.id==id)) && IronColossus.PhaseTwoMoves.Length==7,"seven Phase II blows, none of them Phase I's");
            Ok(view && view==Camera.main && view.transform.parent==viewParent,"the camera stays the player's throughout");
            {var cam=new GameObject("Observer").AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=58;cam.farClipPlane=200;
            var eye=boss.transform.position+boss.transform.forward*9+Vector3.up*2.6f+boss.transform.right*2;
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(boss.transform.position+Vector3.up*3.6f-eye));
            CombatLabCheck.Capture(cam,"X/Foundry5-Breached",eye,999,1);Object.DestroyImmediate(cam.gameObject);}
            Hit(boss.transform.position+Vector3.up*3+boss.transform.forward,60);
            return true;},2));
        steps.Enqueue(("stance",()=>frames>20,25));
        steps.Enqueue(("once",()=>{
            Ok(boss.Breaches==1 && boss.Now==IronColossus.Phase.Uncontained,"the breach happens exactly once");Debug.Log($"X note hp after breach {boss.Brain.Life.CurrentHealth}");
            return true;},2));
        // ---- 67. Defences, per blow ----
        steps.Enqueue(("defences",()=>{
            var a=boss.Brain.data.attacks.ToDictionary(x=>x.id);
            string[] thermal={"ColossusBarrage","ColossusEruption","ColossusDischarge","ColossusLastFurnace"},physical={"ColossusCharge","ColossusRuin","ColossusOverdrive"};
            Ok(thermal.All(id=>!a[id].blockable && GuardWarning.Classify(a[id],true,true)==GuardWarning.Kind.Unblockable),"its thermal blows cannot be blocked, and the guard warning says so");
            Ok(physical.All(id=>a[id].blockable && a[id].defense==Defense.Either),"its physical blows can be blocked and parried");
            Ok(IronColossus.PhaseTwoMoves.All(id=>a[id].armor>0),"every Phase II blow carries hyperarmour against light hits");
            return true;},2));
        // ---- 60. Molten Barrage ----
        Blow("ColossusBarrage","barrage",()=>{Front(10);mark=boss.Projectiles;mark2=boss.Landed;flag=false;},()=>{
            if(flag || boss.Projectiles<mark+3)return;
            flag=true;
            var marks=boss.Hazards.Where(h=>h.go && h.id=="MoltenSplash" && !h.fired).ToList();
            Ok(marks.Count>=3 && marks.All(h=>h.fireAt>Time.time+.5f),"each gout's landing place is marked before it lands");
            Ok(marks.Take(3).SelectMany((h,i)=>marks.Take(3).Skip(i+1).Select(o=>Flat(o.at-h.at).magnitude)).All(d=>d>2.5f),"with room between them to move into");
            spot=marks[0].at;Put(Ground(spot+Flat(boss.transform.position-spot).normalized*-0.2f));
        },30*20);
        steps.Enqueue(("landing",()=>boss.Hazards.All(h=>!h.go || h.id!="MoltenSplash" || h.fired),30*3));
        steps.Enqueue(("barraged",()=>{
            Ok(boss.Projectiles-mark==9 && boss.Landed-mark2==9,$"three volleys of three ({boss.Projectiles-mark} thrown, {boss.Landed-mark2} landed)");
            Ok(boss.SplashHits>=1,$"standing where it was marked is punished ({boss.SplashHits})");
            Ok(boss.Pools>=1 && boss.Hazards.Any(h=>h.go && h.burns && h.fired),"the slag lies burning for a while");
            return true;},2));
        steps.Enqueue(("pools cool",()=>boss.Hazards.All(h=>!h.go || !h.burns),30*8));
        steps.Enqueue(("cooled",()=>{Ok(true,$"and the pools go out ({boss.poolSeconds} s)");return true;},2));
        // ---- 61. Furnace Eruption ----
        Blow("ColossusEruption","eruption (close)",()=>{Front(4);mark=boss.RingHits;mark2=boss.Rings;},null);
        steps.Enqueue(("erupted",()=>{
            Ok(boss.Rings-mark2==2 && boss.RingHits>mark,$"two rings of heat go out from the core, and catch whoever is near ({boss.RingHits-mark})");
            return true;},2));
        Blow("ColossusEruption","eruption (beyond)",()=>{Front(6);mark=boss.RingHits;flag=false;},()=>{if(!flag){flag=true;Front(boss.ringReach+1.5f);}});
        steps.Enqueue(("outran",()=>{
            Ok(boss.RingHits==mark,"standing beyond their reach is safe: the eruption never covers the whole hall");
            return true;},2));
        // ---- 62. Overheated Charge ----
        Blow("ColossusCharge","charge",()=>{Front(12);mark=boss.ChargeStops;mark2=boss.CoreBonusHits;flag=false;pierHits=0;},()=>{
            pierHits+=PierContacts();
            if(!flag && boss.ChargeSpent){flag=true;Hit(boss.transform.position+Vector3.up*4.2f+boss.transform.forward*1.2f,40,BodyPart.Gap);}
        });
        steps.Enqueue(("charged",()=>{
            Ok(boss.ChargeTravel>5 && boss.ChargeStops==mark+1,$"a committed, fast charge with a hard stop ({boss.ChargeTravel:0.0} m)");
            Ok(pierHits==0,"it never passes through a pillar");
            Ok(boss.CoreBonusHits>mark2,"spent after it, its bared core takes more from every blow");
            return true;},2));
        // ---- 63. Foundry Ruin ----
        steps.Enqueue(("to a pillar",()=>{
            boss.Only("none");
            if(!Free)return false;
            var piers=hall.GetComponentsInChildren<Transform>().Where(t=>t.name=="Pillar").ToList();
            Ok(piers.Count>=6,$"the foundry's pillars are marked as structures it can strike ({piers.Count})");
            var p=hall.InverseTransformPoint(piers.OrderBy(t=>Mathf.Abs(hall.InverseTransformPoint(t.position).z)).First().position);
            boss.transform.position=hall.TransformPoint(new Vector3(Mathf.Sign(p.x)*7.4f,0,p.z));
            return true;},30*10));
        Blow("ColossusRuin","ruin",()=>{
            var at=boss.transform.position;Put(Ground(at+Flat(hall.position-at).normalized*4));mark=boss.Debris;mark2=boss.DebrisHits;flag=false;},()=>{
            if(flag || !boss.Hazards.Any(h=>h.go && h.id=="DebrisFall"))return;
            flag=true;
            var marks=boss.Hazards.Where(h=>h.go && h.id=="DebrisFall").ToList();
            Ok(marks.Count==5 && marks.All(h=>!h.fired && h.fireAt-Time.time>1),"it drives the hammer into a pillar and five places are marked where debris will fall");
            Ok(marks.SelectMany((h,i)=>marks.Skip(i+1).Select(o=>Flat(o.at-h.at).magnitude)).All(d=>d>3),"far enough apart to stand between");
            Put(Ground(marks[0].at));
        });
        steps.Enqueue(("debris",()=>boss.Debris>=mark+5 && boss.Hazards.All(h=>!h.go || h.id!="DebrisFall"),30*6));
        steps.Enqueue(("fallen",()=>{
            Ok(boss.DebrisHits>mark2,"standing on a mark is punished");
            var door=Ground(world.HallDoor(0,-2));var path=new NavMeshPath();
            Ok(NavMesh.CalculatePath(door,Ground(hall.TransformPoint(0,0,16)),NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"the debris clears away and every route across the hall stays open");
            return true;},2));
        // ---- 64. Core Discharge ----
        Blow("ColossusDischarge","discharge (in line)",()=>{Front(9);mark=boss.BeamHits;mark2=boss.Beams;},null);
        steps.Enqueue(("discharged",()=>{
            Ok(boss.Beams==mark2+1 && boss.BeamHits>mark,$"it aims its chest and the beam strikes whoever stays in line ({boss.BeamHits-mark} ticks)");
            Ok(boss.BeamLength>3 && boss.BeamLength<=22,$"the beam stops at the first thing it meets ({boss.BeamLength:0.0} m)");
            return true;},2));
        Blow("ColossusDischarge","discharge (sidestep)",()=>{Front(9);mark=boss.BeamHits;flag=false;},()=>{
            var m=boss.Brain.Strike;
            if(!flag && m!=null && boss.Brain.AttackTime>m.startup*.8f){flag=true;Put(Ground(me.transform.position+Vector3.Cross(Vector3.up,Flat(me.transform.position-boss.transform.position).normalized)*4));}
        });
        steps.Enqueue(("evaded",()=>{
            Ok(boss.BeamHits==mark,"once it is committed, stepping out of its line is enough");
            return true;},2));
        // ---- 65. Mechanical Overdrive ----
        Blow("ColossusOverdrive","overdrive",()=>{Front(3.2f);mark=boss.OverdriveStages;mark2=boss.CoreBonusHits;flag=false;},()=>{
            if(boss.Brain.Strike!=null && frames%15==0)Debug.Log($"X note od {boss.Brain.State} t {boss.Brain.AttackTime:0.00} hp {boss.Brain.Life.CurrentHealth}");
            if(!flag && boss.Exhausted){flag=true;Hit(boss.transform.position+Vector3.up*4.2f+boss.transform.forward*1.2f,40,BodyPart.Gap);}
        });
        steps.Enqueue(("overdriven",()=>{
            Debug.Log($"X note overdrive: flag {flag} hp {boss.Brain.Life.CurrentHealth} bare {boss.CoreBare} parries {boss.Brain.parries}");
            Ok(boss.OverdriveStages-mark==4,$"four blows, then it collapses ({boss.OverdriveStages-mark} stages)");
            var od=boss.Brain.data.attacks.First(x=>x.id=="ColossusOverdrive");
            Ok(od.recovery>=2,$"the exhausted recovery is long ({od.recovery:0.0} s)");
            Ok(flag && boss.CoreBonusHits>mark2,"and its core is open to punishment while it is spent");
            return true;},2));
        // ---- 66. The Last Furnace ----
        Blow("ColossusLastFurnace","the last furnace",()=>{
            Front(8);mark=boss.Waves;mark2=boss.WaveHits;flag=false;spot=default;},()=>{
            // Once it has committed (and stopped turning), stand where none of the three patterns reaches.
            if(spot==default){var f=Flat(boss.transform.forward).normalized;var r=Vector3.Cross(Vector3.up,f);spot=boss.transform.position+(f-r).normalized*6.8f;Put(Ground(spot));}
            if(!flag && boss.Hazards.Any(h=>h.go && h.id=="ColossusLastFurnace")){flag=true;Ok(boss.Hazards.Where(h=>h.go && h.id=="ColossusLastFurnace").All(h=>h.fireAt-Time.time>1.2f),"every wave is marked on the floor before it bursts");}
        },30*20);
        steps.Enqueue(("last",()=>{
            Ok(boss.Waves-mark==13,$"three waves in three patterns ({boss.Waves-mark} marked places burst)");
            Ok(boss.WaveHits==mark2,"and one place in the hall stays safe through all three");
            Ok(boss.HallFlares>0,"the hall's machinery answers it");
            Ok(peak<=boss.hazardLimit,$"no more than {boss.hazardLimit} hazards are ever on the floor at once (most {peak})");
            return true;},2));
        // ---- 68. It falls, and what it leaves ----
        steps.Enqueue(("kill",()=>{boss.Only(null);boss.Brain.Life.ReceiveHit(new CombatImpact(me.transform,boss.transform.position+Vector3.up*4,"Test","Pierce",99999,0,0,null,Vector3.forward,BodyPart.Body,1));return true;},2));
        steps.Enqueue(("fall",()=>boss.GetComponent<Carvable>().CanCarve,30*10));
        steps.Enqueue(("rewards",()=>{
            Ok(boss.Now==IronColossus.Phase.Fallen && world.plan.defeated && boss.ActiveHazards==0,"when it falls every hazard goes with it");
            var h=boss.Brain.data.harvest;
            string[] want={"hollowdeep.colossus.core","hollowdeep.colossus.heart","hollowdeep.colossus.plate","hollowdeep.colossus.joint","hollowdeep.colossus.emberstone","hollowdeep.colossus.alloy"};
            Ok(want.All(id=>h.Any(x=>x.item && x.item.id==id && x.item.worldPrefab && x.item.icon)),"its rewards are real things to carve: core, furnace heart, hollowsteel, joints, emberstone and alloy");
            Ok(h.Where(x=>x.guaranteed).Select(x=>x.item.id).OrderBy(x=>x).SequenceEqual(new[]{"hollowdeep.colossus.core","hollowdeep.colossus.heart"}) && h.First(x=>x.item.id=="hollowdeep.colossus.core").max==1,"the core and the heart are certain, and there is only ever one core");
            Ok(boss.GetComponent<Carvable>().RemainingCarves==1,"it is carved once");
            Ok(boss.Shed.All(l=>l && l.name.StartsWith("hollowdeep.colossus.plate")),"the plates it shed are hollowsteel, lying where they fell");
            int site=world.plan.boss;world.Grow();
            Ok(world.plan.defeated && world.plan.boss==site,"its defeat holds for the rest of the expedition");
            return true;},2));
    }
}
