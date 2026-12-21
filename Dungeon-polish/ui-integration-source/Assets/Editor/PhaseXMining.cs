using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 7 (sections 24-29 and 194): mining a Hollowdeep deposit in Play Mode with a held pickaxe.
[InitializeOnLoad]
public static class PhaseXMining
{
    const string Key="PhaseX.mining";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Inventory bag;
    static MineralDeposit soft,hard,spare;
    static int noise0,tremor0,ore0;
    static PhaseXMining(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetString(Key,"run");
        SessionState.SetInt("Kista.Seed",7);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(SessionState.GetString(Key,"")=="run")
        {
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXMining.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            SessionState.SetString(Key,"steps");frames=0;
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code)
    {
        Time.captureFramerate=0;
        if(InteractionHands.Live)InteractionHands.Live.Pressed=null;
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");EditorApplication.Exit(code);
    }
    static void Stand(MineralDeposit d)
    {
        var box=d.GetComponent<BoxCollider>();
        var centre=box.transform.TransformPoint(box.center);
        var room=world.Rooms.OrderBy(r=>(r.position-centre).sqrMagnitude).First();
        var away=Vector3.ProjectOnPlane(room.position-centre,Vector3.up).normalized;
        var spot=d.transform.position+away*(Mathf.Max(box.size.x,box.size.z)*.5f+1.1f);
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.SetPositionAndRotation(spot+Vector3.up*.05f,Quaternion.LookRotation(-away));cc.enabled=true;
    }
    static int Ore(MineralDeposit d)=>world.GetComponentsInChildren<LootItem>(true).Count(l=>l.name.StartsWith(d.id+".ore "));
    static bool Equip(int tier)
    {
        var item=MiningTools.Item(tier);
        if(!bag.AddItem(item.Create()))return false;
        return bag.Equip(bag.items.FindLastIndex(i=>i.definition==item),GearSlot.MainHand);
    }
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        UnityEngine.Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();bag=me.GetComponent<Inventory>();
        Time.captureFramerate=30;
        var all=world.deposits.Select(d=>d.lode?d.lode.GetComponent<MineralDeposit>():null).ToList();
        Ok(all.Count>0 && all.All(d=>d && d.mineral && d.total>0 && d.remaining==d.total),$"every deposit has a mineral, a quality and a quantity ({all.Count} deposits)");
        Ok(world.deposits.All(d=>{var m=d.lode.GetComponent<MineralDeposit>().mineral;int band=world.plan.rooms[d.room].band;return band>=m.fromBand && band<=m.toBand;}),
            "each deposit's mineral belongs to its room's depth ("+string.Join(", ",all.GroupBy(d=>d.mineral.id).Select(g=>g.Key+" "+g.Count()))+")");
        var tools=world.GetComponentsInChildren<LootItem>(true).Where(l=>l.name.Contains(".tool ")).ToList();
        Ok(tools.Any(t=>t.name.StartsWith("r0.tool ")),$"a miner's pickaxe lies in the entrance ({string.Join(", ",tools.Select(t=>t.name))})");
        Ok(all.All(d=>d.GetComponent<BoxCollider>() && !d.GetComponent<BoxCollider>().isTrigger),"every deposit is a solid face the hand can find");
        soft=all.Where(d=>d.mineral.tool==0).OrderBy(d=>d.total).Last();
        spare=all.FirstOrDefault(d=>d!=soft && d.mineral.tool==0);
        hard=all.FirstOrDefault(d=>d!=soft && d!=spare) ?? spare;
        // Make the hard one need the rock breaker whatever was rolled there.
        var alloy=MineralDefinition.Library.First(m=>m.id=="alloy");
        hard.Configure(alloy,DepositQuality.Poor,hard.id);
        foreach(var i in bag.items.Where(i=>i.equipped && i.definition && i.definition.slot==GearSlot.MainHand).Select(i=>bag.items.IndexOf(i)).ToList())bag.Unequip(i);

        // Mining is loud and brings the mine's creatures; this suite is about the work, so the level is emptied first.
        foreach(var den in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var beast in UnityEngine.Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))UnityEngine.Object.Destroy(beast.gameObject);
        steps.Enqueue(("bare hands",()=>{Stand(soft);bool can=soft.Usable(me,out var why);Ok(!can && why.Contains("pickaxe"),$"bare hands cannot mine ({why})");return true;},2));
        steps.Enqueue(("equip the pick",()=>{Ok(Equip(0) && MiningTools.Tier(bag.Gear(GearSlot.MainHand)?.definition)==0,"the miner's pickaxe goes into the main hand");return true;},2));
        steps.Enqueue(("settle",()=>frames>20,30));
        steps.Enqueue(("start",()=>{
            Stand(soft);
            bool can=soft.Usable(me,out var why);Ok(can,$"with the pickaxe in hand the deposit can be worked ({soft.mineral.title}, {soft.quality}, {soft.total} pieces{(why!=""?", "+why:"")})");
            noise0=Stimulus.Count;tremor0=Tremor.Count;ore0=Ore(soft);
            InteractionHands.Live.Pressed=true;
            Ok(soft.Use(me) && soft.Miner==me,"holding E at the face starts mining");return true;},2));
        steps.Enqueue(("first piece",()=>soft.remaining<soft.total,30*12));
        steps.Enqueue(("check first piece",()=>{
            Ok(Ore(soft)==ore0+1 && world.GetComponentsInChildren<LootItem>().Any(l=>l.name.StartsWith(soft.id+".ore") && l.GetData()!=null && l.GetData().definition==soft.mineral.item),$"a physical piece of {soft.mineral.item.displayName} breaks out of the face");
            Ok(soft.Strokes>=2,$"it took real strokes of the pick ({soft.Strokes} strokes for {soft.PieceSeconds:0.0} s of work)");
            Ok(Stimulus.Recent.Count(e=>e.kind==NoiseKind.Mechanism && e.source==me.transform)>=soft.Strokes && Stimulus.Count-noise0>=soft.Strokes,$"every stroke is a noise creatures can hear ({Stimulus.Count-noise0} events)");
            Ok(Tremor.Count-tremor0>=soft.Strokes,$"every stroke sends a tremor through the rock ({Tremor.Count-tremor0})");
            var e=Stimulus.Recent.Last(x=>x.kind==NoiseKind.Mechanism);
            Ok(Stimulus.Reach(e,e.position+Vector3.right*4,1)>0 && Stimulus.Reach(e,e.position+Vector3.right*45,1)==0,"the noise carries a few rooms' worth, not the whole mine");
            Ok(bag.Gear(GearSlot.MainHand).wear>0,$"the pickaxe wears ({bag.Gear(GearSlot.MainHand).wear:0.#} points)");
            return true;},2));
        steps.Enqueue(("someone else",()=>{
            // A second worker at the same face is turned away while the first is at it.
            var other=new GameObject("Other").AddComponent<PlayerAttack>();
            bool refused=!soft.Usable(other,out _);UnityEngine.Object.DestroyImmediate(other.gameObject);
            Ok(refused,"nobody else can work a face that is being worked");return true;},2));
        steps.Enqueue(("work it out",()=>soft.Depleted,30*90));
        steps.Enqueue(("check worked out",()=>{
            Ok(Ore(soft)==ore0+soft.total,$"the deposit gave exactly its quantity ({Ore(soft)-ore0} of {soft.total})");
            Ok(!soft.Usable(me,out var why) && why=="Worked out" && soft.Miner==null,"a worked-out deposit stops and cannot be worked again");
            return true;},2));
        steps.Enqueue(("let go",()=>{
            InteractionHands.Live.Pressed=false;
            if(!spare)return true;
            Stand(spare);InteractionHands.Live.Pressed=true;spare.Use(me);return true;},2));
        steps.Enqueue(("release",()=>{if(spare && frames==20)InteractionHands.Live.Pressed=false;return frames>40;},50));
        steps.Enqueue(("check release",()=>{Ok(!spare || spare.Miner==null && spare.remaining>=spare.total-1,"letting go of E stops mining");return true;},2));
        steps.Enqueue(("hard rock",()=>{
            Stand(hard);
            bool can=hard.Usable(me,out var why);
            Ok(!can && why.Contains("Rock Breaker"),$"ancient alloy refuses the basic pick ({why})");
            Ok(Equip(2),"the rock breaker goes into the main hand");return true;},2));
        steps.Enqueue(("settle 2",()=>frames>20,30));
        steps.Enqueue(("hard start",()=>{Stand(hard);InteractionHands.Live.Pressed=true;Ok(hard.Use(me),"the rock breaker works ancient alloy");return true;},2));
        steps.Enqueue(("hard piece",()=>hard.remaining<hard.total,30*15));
        steps.Enqueue(("overnight",()=>{
            InteractionHands.Live.Pressed=false;
            int left=hard.remaining;
            bool grew=world.Grow();
            Ok(grew && soft && soft.Depleted && hard.remaining==left,$"overnight, worked deposits stay as they were left ({soft.remaining} and {hard.remaining} left)");
            Ok(world.deposits.Where(d=>world.plan.rooms[d.room].day==2).All(d=>d.lode.GetComponent<MineralDeposit>().remaining>0) && world.deposits.Any(d=>world.plan.rooms[d.room].day==2),"the night opens new, full deposits");
            return true;},2));
    }
}
