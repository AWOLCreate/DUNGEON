using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Phase X milestone 9 (sections 34-37): engine puzzle and unstable rock in a generated Hollowdeep, in Play Mode.
[InitializeOnLoad]
public static class PhaseXMachinery
{
    const string Key="PhaseX.machinery";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static KistaWorld world;
    static PlayerAttack me;
    static Inventory bag;
    static HollowdeepWorks.Puzzle puzzle;
    static int shaken,warned0;
    static KistaPlan.Way target;
    static PhaseXMachinery(){EditorApplication.update+=Tick;}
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
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("PhaseXMachinery.load",90f)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            SessionState.SetString(Key,"steps");frames=0;
            try{Setup();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");EditorApplication.Exit(code);}
    static void Put(Vector3 p)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=p+Vector3.up*.05f;cc.enabled=true;
        Physics.SyncTransforms();
    }
    static HollowdeepWorks Works=>HollowdeepWorks.Live;
    static bool Reachable(out int bad)
    {
        bad=0;var rooms=world.Rooms;var path=new NavMeshPath();
        for(int i=1;i<rooms.Length;i++)
        {
            if(puzzle!=null && i==puzzle.chamber && !puzzle.door.IsOpen)continue;
            NavMesh.SamplePosition(rooms[0].position,out var a,3,NavMesh.AllAreas);NavMesh.SamplePosition(rooms[i].position,out var b,3,NavMesh.AllAreas);
            if(!NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)bad++;
        }
        return bad==0;
    }
    static void Setup()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        UnityEngine.Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();bag=me.GetComponent<Inventory>();
        Time.captureFramerate=30;
        void Quiet(){foreach(var m in UnityEngine.Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))UnityEngine.Object.DestroyImmediate(m.gameObject);foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))UnityEngine.Object.DestroyImmediate(h.gameObject);}
        Quiet();
        steps.Enqueue(("furnish",()=>frames>3,5));
        steps.Enqueue(("find a puzzle",()=>{
            puzzle=Works.Puzzles.FirstOrDefault();
            if(puzzle==null && world.plan.day<3){world.Grow();Quiet();frames=0;return false;}
            return frames>3 || puzzle!=null;},20));
        steps.Enqueue(("check puzzle",()=>{
            puzzle=Works.Puzzles.FirstOrDefault();
            Ok(puzzle!=null,$"the mine sets an engine puzzle by day {world.plan.day} ({Works.Puzzles.Count})");
            if(puzzle==null){steps.Clear();return true;}
            var plan=world.plan;var r=plan.rooms[puzzle.chamber];
            Ok(r.ports.Count(p=>!string.IsNullOrEmpty(p.link))==1,$"its reward chamber {r.id} ({r.module}) is a dead end, never on the way out");
            Ok(puzzle.door && !puzzle.door.IsOpen && puzzle.door.mechanismOnly,"a foundry door seals it, with no handle on it");
            Ok(puzzle.cog && Works.RoomAt(puzzle.cog.transform.position)!=puzzle.chamber && puzzle.cogRoom!=puzzle.chamber,$"the drive cog lies outside the chamber, in {plan.rooms[puzzle.cogRoom].id}");
            Ok(puzzle.engine && puzzle.lever && Works.RoomAt(puzzle.engine.transform.position)==puzzle.outside,"the engine and lever stand in the room the door opens off");
            Ok(!puzzle.lever.Usable(Stand(puzzle.lever.transform.position),out var why) && why=="No power",$"the lever is dead without power ({why})");
            Ok(!puzzle.engine.Usable(Stand(puzzle.engine.transform.position),out why) && why.Contains("Drive Cog"),$"the engine needs its cog ({why})");
            Ok(!puzzle.door.Usable(Stand(puzzle.door.transform.position),out why),$"the door cannot be opened by hand ({why})");
            return true;},2));
        steps.Enqueue(("fetch the cog",()=>{
            Put(puzzle.cog.transform.position);
            var data=puzzle.cog.GetComponent<LootItem>().GetData();
            Ok(bag.AddItem(data),"the cog can be picked up");UnityEngine.Object.DestroyImmediate(puzzle.cog);
            return true;},2));
        steps.Enqueue(("fit the cog",()=>{
            Stand(puzzle.engine.transform.position);
            int cogs=bag.items.Where(i=>i.definition && i.definition.id==MiningTools.Cog).Sum(i=>i.quantity);
            Ok(puzzle.engine.Use(me) && puzzle.engine.Powered,"fitting the cog restores the engine's power");
            Ok(bag.items.Where(i=>i.definition && i.definition.id==MiningTools.Cog).Sum(i=>i.quantity)==cogs-1,"the cog is used up in the engine");
            return true;},2));
        steps.Enqueue(("pull the lever",()=>{
            Stand(puzzle.lever.transform.position);
            Ok(puzzle.lever.Use(me) && puzzle.door.state==GateState.Open,"with power, the lever opens the foundry door");
            return true;},2));
        steps.Enqueue(("door opens",()=>frames>60,70));
        steps.Enqueue(("open the chest",()=>{
            Ok(Reachable(out int bad),$"the chamber and every room can be walked to ({bad} unreachable)");
            Stand(puzzle.chest.transform.position);
            Ok(puzzle.chest.Use(me) && puzzle.chest.Opened,"the reward chest inside opens");
            return true;},2));
        steps.Enqueue(("overnight",()=>{
            if(world.plan.day>=3){Ok(true,"(no night left to test persistence)");return true;}
            bool grew=world.Grow();Quiet();
            Ok(grew && puzzle.engine.Powered && puzzle.door.IsOpen && puzzle.lever.on,"overnight, the engine keeps running and the door stays open");
            return true;},2));
        steps.Enqueue(("settle",()=>frames>5,10));
        // ---- Instability ----
        steps.Enqueue(("pick a passage",()=>{
            var plan=world.plan;
            Put(world.Rooms[0].position);
            target=plan.ways.FirstOrDefault(w=>w.a>0 && w.b>0 && Works.Eligible(w,out _));
            var only=plan.ways.FirstOrDefault(w=>w.a>0 && w.b>0 && !Works.Eligible(w,out var why) && why.StartsWith("the only way"));
            Ok(only!=null,$"a passage that is the only way somewhere is never eligible to fall ({only?.id})");
            Ok(target!=null,$"a passage with a way round it may fall ({target?.id})");
            if(target==null)return true;
            // Stand in it: then it may not fall.
            var mid=world.transform.TransformPoint(target.steps[target.steps.Length/2]);
            Put(mid);
            Ok(!Works.Eligible(target,out var why2) && why2=="someone is in it","nothing comes down on someone standing in it");
            Put(world.Rooms[0].position);
            warned0=Works.Warnings;shaken=0;
            return true;},2));
        steps.Enqueue(("shake",()=>{
            if(target==null)return true;
            int room=world.Rooms.Length>target.b && target.b>0?target.b:target.a;
            Works.Strain.TryGetValue(room,out float before);
            Tremor.Emit(world.Rooms[room].position+Vector3.up,30);shaken++;
            Works.Strain.TryGetValue(room,out float after);
            if(shaken==1)Ok(after>before,$"a tremor strains the rock of its room ({before:0} to {after:0})");
            return Works.Collapsed.Count>0;},400));
        steps.Enqueue(("check collapse",()=>{
            if(target==null)return true;
            Ok(Works.Warnings>warned0,$"dust and creaks warn before anything falls ({Works.Warnings-warned0} warnings)");
            var down=Works.Collapsed.LastOrDefault();
            Ok(down.rubble && down.rubble.GetComponent<BoxCollider>(),$"enough strain brings a passage down ({down.way}) as real rubble");
            return true;},2));
        steps.Enqueue(("carve",()=>frames>10,15));
        steps.Enqueue(("check routes",()=>{
            if(target==null)return true;
            Ok(Reachable(out int bad),$"every room can still be walked to after the fall ({bad} unreachable)");
            float health=me.GetComponent<Health>().CurrentHealth;
            Ok(health>0,"nobody was hurt");
            return true;},2));
    }
    // Stand beside a fixture, facing it.
    static PlayerAttack Stand(Vector3 at)
    {
        var room=world.Rooms[Mathf.Max(0,Works.RoomAt(at))];
        var away=Vector3.ProjectOnPlane(room.position-at,Vector3.up);
        away=away.sqrMagnitude<.01f?Vector3.forward:away.normalized;
        Put(at+away*1.4f);
        me.transform.rotation=Quaternion.LookRotation(-away);
        return me;
    }
}
