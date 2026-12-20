using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase X milestone 15 (sections 50-57): the Iron Colossus's first phase, blow by blow, and its breakable armour.
//   xw run PhaseXColossusOne.Run
[InitializeOnLoad]
public static class PhaseXColossusOne
{
    const string Key="PhaseX.colossus1";
    static int count,errors,frames,tries;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Health life;
    static IronColossus boss;
    static Transform hall;
    static readonly List<(string id,float at,Vector3 pos)> taken=new();
    static int mark,mark2,mark3,hp0;
    static float f0;
    static Vector3 p0,line;
    static bool moved;
    static PhaseXColossusOne(){EditorApplication.update+=Tick;}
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
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXColossusOne.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            SessionState.SetString(Key,"steps");frames=0;
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(boss && frames>0 && frames%300==0)Debug.Log($"X note {steps.Peek().label}: {boss.Brain.State} target {(boss.Brain.Target?boss.Brain.Target.name:"none")} move {Move} range {Flat(me.transform.position-boss.transform.position).magnitude:0.0} weights {string.Join(",",boss.Brain.data.attacks.Select(a=>a.weight))} ready {string.Join(",",boss.Brain.data.attacks.Select(a=>boss.Brain.Ready(a)))} at {hall.InverseTransformPoint(boss.transform.position)} me {hall.InverseTransformPoint(me.transform.position)} speed {boss.Brain.Velocity.magnitude:0.00} angle {Vector3.Angle(boss.transform.forward,Flat(me.transform.position-boss.transform.position)):0}");
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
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
    // In front of it, at a distance, a little to one side.
    static void Front(float distance,float side=0)
    {
        var b=boss.transform;
        // Towards the middle of the hall, so it is never asked to follow into the gutters.
        var inward=Flat(hall.position-b.position);var ahead=inward.magnitude>4?inward.normalized:Flat(b.forward).normalized;
        Put(Ground(b.position+ahead*distance+Vector3.Cross(Vector3.up,ahead)*side));
        me.transform.rotation=Quaternion.LookRotation(Flat(b.position-me.transform.position));
    }
    static string Move=>boss.Brain.Strike?.id;
    static bool Free=>boss.Brain.Strike==null;
    static Transform Bone(string n)=>boss.Brain.visual.GetComponentsInChildren<Transform>().First(t=>t.name==n);
    static int Hits(string id)=>taken.Count(t=>t.id==id);
    static void Strike(Vector3 at,int damage,BodyPart part,float stagger=0)=>
        boss.Brain.Life.ReceiveHit(new CombatImpact(me.transform,at,"Test","Blunt",damage,stagger,0,null,at-me.transform.position,part,1));
    // Wait for one whole blow of this kind: committed, then free again.
    static void Blow(string id,string label,Action setup,Action during,int limit=30*25)
    {
        bool began=false;
        steps.Enqueue((label+" prepared",()=>{boss.Only(id);setup();began=false;return true;},2));
        steps.Enqueue((label,()=>{
            if(Move==id)began=true;
            if(began)during?.Invoke();
            else if(frames%60==30)setup();
            return began && Free;},limit));
    }
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();
        Time.captureFramerate=30;
        StatusTuning.Live.enabled=false;
        steps.Enqueue(("furnish",()=>frames>3,5));
        steps.Enqueue(("grow",()=>{
            if(world.plan.boss<0 && world.plan.day<3 && frames%20==1)world.Grow();
            return world.plan.boss>=0 && frames>25;},30*6));
        steps.Enqueue(("enter",()=>{
            hall=world.Rooms[world.plan.boss];boss=world.Colossus;
            Ok(boss,"the Colossus waits in its foundry");
            foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(m!=boss.Brain)Object.DestroyImmediate(m.gameObject);
            foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;
            life.ConfigureState(100000,100000,false);
            life.Impact+=h=>taken.Add((h.id,Time.time,me.transform.position));
            Put(Ground(hall.TransformPoint(0,0,0)));
            return true;},2));
        steps.Enqueue(("rise",()=>boss.Now==IronColossus.Phase.Fighting,30*10));
        steps.Enqueue(("risen",()=>{
            Ok(boss.Brain.data!=Resources.Load<MonsterDefinition>("World/Hollowdeep/Creatures/Colossus"),"it fights from its own copy of its definition");
            Ok(boss.Brain.data.speed<3 && boss.Brain.data.turnSpeed<=60,$"it moves deliberately (speed {boss.Brain.data.speed}, turning {boss.Brain.data.turnSpeed}°/s)");
            var r=boss.Brain.data.attacks.ToDictionary(a=>a.id,a=>a.recovery);
            Ok(r.Where(k=>k.Key!="ColossusArmor").All(k=>k.Value>=.6f) && r["ColossusHammer"]>=1 && r["ColossusAssembly"]>=1.1f,"every blow leaves a window to punish, longest after the hammer and the assembly");
            return true;},2));
        // ---- 51. Foundry Hammer: contact and shockwave are separate, and no one takes both ----
        Blow("ColossusHammer","hammer (close)",()=>Front(3.6f),null);
        Blow("ColossusHammer","hammer (wave)",()=>{Front(5.2f,1.5f);mark=boss.ShockHits;},()=>{if(boss.ShockHits>mark && p0==default)p0=me.transform.position;});
        steps.Enqueue(("hammered",()=>{
            Ok(boss.Shockwaves>=2,$"each hammer blow sends a shockwave along the floor ({boss.Shockwaves})");
            Ok(Hits("ColossusHammer")+Hits("ColossusShockwave")>=1,$"the hammer lands (contact {Hits("ColossusHammer")}, wave {Hits("ColossusShockwave")})");
            var hammer=taken.Where(t=>t.id=="ColossusHammer").Select(t=>t.at).ToList();
            Ok(taken.Where(t=>t.id=="ColossusShockwave").All(w=>hammer.All(h=>Mathf.Abs(h-w.at)>1.5f)),$"no one is struck by both the hammer and its wave ({boss.Spared} spared by the wave)");
            if(boss.ShockHits>0)
            {
                var hit=taken.Last(t=>t.id=="ColossusShockwave");
                Ok(Flat(me.transform.position-boss.ShockAt).magnitude>Flat(hit.pos-boss.ShockAt).magnitude+.4f,$"the wave throws you back ({Flat(hit.pos-boss.ShockAt).magnitude:0.0} to {Flat(me.transform.position-boss.ShockAt).magnitude:0.0} m)");
            }
            else Ok(false,"the wave reached someone outside the hammer's reach");
            return true;},2));
        // ---- 52. Iron Sweep ----
        Blow("ColossusSweep","sweep",()=>{Front(3.8f);mark=boss.Sparks;},null);
        steps.Enqueue(("swept",()=>{
            Ok(boss.Sparks>mark+2,$"the sweep trails sparks along its arc ({boss.Sparks-mark})");
            return true;},2));
        // ---- 53. Excavator's Advance: committed, it barely turns ----
        Blow("ColossusAdvance","advance",()=>{Front(9.5f);moved=false;mark=boss.Sparks;},()=>{
            if(!moved && boss.Brain.AttackTime>.9f){moved=true;var b=boss.transform;Put(Ground(me.transform.position+b.right*5));}});
        steps.Enqueue(("advanced",()=>{
            Ok(boss.AdvanceTravel>2.5f,$"it grinds forward ({boss.AdvanceTravel:0.0} m)");
            Ok(moved && boss.AdvanceTurn<20,$"once committed it does not follow a sidestep ({boss.AdvanceTurn:0} degrees)");
            Ok(boss.Sparks>mark+3,$"sparks fly from its feet ({boss.Sparks-mark})");
            return true;},2));
        // ---- 54. Faultline: telegraphed, and only the telegraphed path breaks ----
        Blow("ColossusFaultline","faultline (on the line)",()=>{p0=default;Front(6.5f);mark=boss.RuptureHits;moved=false;},()=>{
            if(!moved && boss.Brain.AttackTime>.95f)
            {
                moved=true;
                Ok(boss.Telegraph.Count==10 && boss.Telegraph.All(g=>g && !g.GetComponent<Collider>()),"its path is drawn on the floor first");
                {var room=world.plan.rooms[world.plan.boss];var e=hall.InverseTransformPoint(boss.FaultTo);float n=(boss.FaultTo-boss.FaultFrom).magnitude;
                Ok(n>3 && n<=boss.faultLength+.1f && Mathf.Abs(e.x)<room.width*.5f && Mathf.Abs(e.z)<room.length*.5f,$"the drawn path runs along the floor and stops short of the walls ({n:0.0} m)");}
                line=(boss.FaultFrom+boss.FaultTo)*.5f;Put(Ground(line));
            }
            if(moved && boss.Brain.State==HuntState.Recovery && p0==default){p0=Vector3.one;Ok(boss.Telegraph.Count==0,"the drawing clears with the rupture, and nothing is drawn again while it recovers");}});
        steps.Enqueue(("ruptured",()=>{
            Ok(boss.RuptureHits==mark+1 && Hits("ColossusRupture")==1,"standing on the line is punished");
            moved=false;
            return true;},2));
        Blow("ColossusFaultline","faultline (beside it)",()=>{p0=default;Front(6.5f);mark=boss.RuptureHits;mark2=boss.Ruptures;moved=false;},()=>{
            if(moved && boss.Ruptures>mark3 && p0==default){p0=me.transform.position;Debug.Log($"X note at rupture: me {hall.InverseTransformPoint(p0)} line {hall.InverseTransformPoint(boss.FaultFrom)} to {hall.InverseTransformPoint(boss.FaultTo)} on {boss.OnFault(p0)} hits {string.Join(",",taken.Where(t=>Time.time-t.at<3).Select(t=>t.id))}");}
            if(!moved && boss.Brain.AttackTime>.95f)
            {
                moved=true;var along=(boss.FaultTo-boss.FaultFrom).normalized;
                var side=Vector3.Cross(Vector3.up,along);if(Vector3.Dot(side,hall.position-boss.transform.position)<0)side=-side;
                Put(Ground((boss.FaultFrom+boss.FaultTo)*.5f+side*2.6f));mark3=boss.Ruptures;Debug.Log($"X note beside the line: {boss.OnFault(me.transform.position)} at {hall.InverseTransformPoint(me.transform.position)} line {hall.InverseTransformPoint(boss.FaultFrom)} to {hall.InverseTransformPoint(boss.FaultTo)}");
            }});
        steps.Enqueue(("missed",()=>{
            Ok(boss.Ruptures==mark2+1 && boss.RuptureHits==mark && p0!=default && !boss.OnFault(p0),$"stepping off the line is enough: nothing outside it is struck (ruptures {boss.Ruptures}/{mark2}, hits {boss.RuptureHits}/{mark}, at rupture {p0} on line {boss.OnFault(p0)}, now {boss.OnFault(me.transform.position)})");
            return true;},2));
        // ---- 55. Crushing Assembly: three announced stages, then a long recovery ----
        Blow("ColossusAssembly","assembly",()=>{Front(3.2f);mark=boss.AssemblyStages;},null,30*30);
        steps.Enqueue(("assembled",()=>{
            Ok(boss.AssemblyStages==mark+3,$"left, right, then the central crush ({boss.AssemblyStages-mark} stages)");
            return true;},2));
        // ---- 56. Armored Configuration ----
        Blow("ColossusArmor","stance",()=>{Front(2.8f);mark=boss.StanceBreaks;moved=false;},()=>{
            if(!moved && boss.Stance)
            {
                moved=true;
                f0=boss.plateWear[0];
                Strike(boss.PlateCentre(0),40,BodyPart.Plate);
                Ok(boss.StanceShrugs>=1 && Mathf.Abs(boss.plateWear[0]-f0-40*boss.stancePlateWear)<.01f,$"locked plates barely wear ({boss.plateWear[0]-f0:0} of 40)");
                Strike(Bone("ShinL").position,30,BodyPart.Joint);
                Ok(boss.StanceBreaks==mark+1 && boss.Brain.State is HuntState.Flinch or HuntState.Stagger,$"a blow to a joint breaks the stance ({boss.Brain.State})");
            }},30*20);
        steps.Enqueue(("stanced",()=>{Ok(moved,"it takes up its armoured configuration, and leaves it");
            var l=hall.InverseTransformPoint(boss.transform.position);Ok(Mathf.Abs(l.x)<=boss.floorHalfWidth+.01f,$"through all of it, it has kept to the open floor between the pillars (x {l.x:0.0}, held back {boss.Confined} times)");return true;},2));
        // ---- 57. Breakable armour ----
        steps.Enqueue(("plates",()=>{
            boss.Only("none");
            if(!Free)return false;
            Front(3);
            mark=0;f0=boss.Brain.data.poise;
            return true;},30*10));
        steps.Enqueue(("wear",()=>{
            if(frames%6!=0)return false;
            hp0=boss.Brain.Life.CurrentHealth;
            Strike(boss.PlateCentre(1),50,BodyPart.Plate);
            int drop=hp0-boss.Brain.Life.CurrentHealth;
            if(mark==0)mark2=drop;
            mark++;
            if(mark==3)
            {
                Ok(boss.cracked[1] && !boss.broken[1] && Bone("PlateL").GetComponentsInChildren<Transform>().Count(t=>t.name=="Plate seam")==3,"halfway worn, the pauldron cracks and furnace light shows through");
            }
            if(boss.broken[1])
            {
                Ok(mark==6,$"it breaks off after its own durability is spent ({mark} blows of 50 against {boss.plateHealth})");
                Ok(drop==mark2,$"the breaking blow does no more health damage than any other ({drop} and {mark2})");
                Ok(boss.plateWear[0]<=40*boss.stancePlateWear+.01f && boss.plateWear[2]==0 && boss.plateWear[3]==0,"blows aimed at one plate wear only that plate");
                Ok(boss.Brain.data.poise<f0,$"with a plate gone it staggers more easily (poise {f0:0} to {boss.Brain.data.poise:0})");
                Ok(boss.GetComponent<MonsterVolumes>().GapsOpen,"the machinery beneath is a weak point");
                return true;
            }
            return mark>=12;},30*20));
        steps.Enqueue(("back",()=>{
            Ok(Bone("PlateL").localScale==Vector3.zero && boss.Shed.Count==1 && boss.Shed[0],"the plate is gone from the body and lies on the floor");
            for(int i=0;i<12 && !boss.broken[3];i++)Strike(boss.PlateCentre(3),60,BodyPart.Plate,1);
            Ok(boss.broken[3] && boss.Broken==2,"the back plate wears and breaks the same way, faster under heavy blows");
            boss.Only(null);
            return true;},2));
    }
}
