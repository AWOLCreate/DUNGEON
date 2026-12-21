using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Profiling;
using Object=UnityEngine.Object;

// Pass 7 (R49.10): who allocates in a frame with 60 creatures that an empty dungeon does not.
//   -executeMethod EcologyCheck.Alloc [-ecoN 60] [-ecoProfile <folder>] [-deepprofiling]
// Two Profiler captures of the same dungeon from the same place, one with no creatures and one with N at full fidelity.
// Every GC.Alloc sample on the main thread is charged to the nearest script sample above it (or, with none, to the
// engine sample it sits in). The difference between the two captures, by owner, is the answer.
public static partial class EcologyCheck
{
    public static void Alloc()=>Begin("alloc",Dungeon);
    static Dictionary<string,double> AllocRead(string raw,int skip,out int frames,out double total)
    {
        var by=new Dictionary<string,double>();frames=0;total=0;
        if(!File.Exists(raw) || !ProfilerDriver.LoadProfile(raw,false))return by;
        int first=ProfilerDriver.firstFrameIndex,last=ProfilerDriver.lastFrameIndex;
        for(int frame=first+skip;frame<last;frame++)
            using(var view=ProfilerDriver.GetRawFrameDataView(frame,0))
            {
                if(view==null || !view.valid)continue;
                frames++;
                var left=new List<int>();var names=new List<string>();
                for(int s=0;s<view.sampleCount;s++)
                {
                    while(left.Count>0 && left[^1]<=0){left.RemoveAt(left.Count-1);names.RemoveAt(names.Count-1);}
                    if(left.Count>0)left[^1]--;
                    string name=view.GetSampleName(s);
                    if(name=="GC.Alloc")
                    {
                        long bytes=view.GetSampleMetadataCount(s)>0?view.GetSampleMetadataAsLong(s,0):0;
                        string owner=null;
                        // The game's own method nearest the allocation, and the script call it ran under.
                        string under=null;
                        for(int i=names.Count-1;i>=0 && owner==null;i--)if(names[i].Contains("Assembly-CSharp"))owner=names[i];
                        for(int i=0;i<names.Count && under==null;i++)if(names[i].Contains("Assembly-CSharp"))under=names[i];
                        if(owner==null)for(int i=names.Count-1;i>=0 && owner==null;i--)if(names[i].Contains("()") || names[i].Contains("::"))owner=names[i];
                        if(owner!=null && under!=null && under!=owner)owner+="  <  "+under;
                        owner??=names.Count>0?"(engine) "+names[^1]:"(engine) top";
                        owner=owner.Replace("Assembly-CSharp.dll!::","").Replace("Assembly-CSharp.dll!","").Replace(" [Invoke]","");
                        by.TryGetValue(owner,out double had);by[owner]=had+bytes;total+=bytes;
                    }
                    left.Add(view.GetSampleChildrenCount(s));names.Add(name);
                }
            }
        return by;
    }
    static IEnumerator<object> AllocRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        int n=int.Parse(Arg("-ecoN","60"));
        string folder=Arg("-ecoProfile",Path.Combine(Path.GetTempPath(),"DungeonEcologyAlloc"));Directory.CreateDirectory(folder);
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.Destroy(m.gameObject);
        foreach(var _ in Wait(3))yield return null;
        var counter=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
        const int frames=330,skip=30;
        var measured=new double[2];
        IEnumerable<object> Capture(string file,int which)
        {
            if(File.Exists(file))File.Delete(file);
            Profiler.logFile=file;Profiler.enableBinaryLog=true;Profiler.enabled=true;
            double sum=0;int count=0;
            for(int i=0;i<frames;i++){yield return null;if(i>=skip){sum+=counter.Valid?counter.LastValue:0;count++;}}
            Profiler.enabled=false;Profiler.enableBinaryLog=false;Profiler.logFile="";
            measured[which]=sum/Mathf.Max(1,count);
            yield return null;yield return null;
        }
        string rawEmpty=Path.Combine(folder,"alloc_empty.raw"),rawFull=Path.Combine(folder,"alloc_creatures.raw");
        foreach(var _ in Capture(rawEmpty,0))yield return null;
        var houndDef=Resources.Load<MonsterDefinition>("Hunt/Hound");
        var rooms=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>RoomGraph.Suits(houndDef,i) && Flat(RoomGraph.Position(i),p.transform.position)>45).ToList();
        var herd=new List<MonsterBrain>();
        for(int i=0;i<n*3 && herd.Count<n && rooms.Count>0;i++)
        {
            int room=rooms[i%rooms.Count];float reach=Mathf.Max(2,RoomGraph.Size(room)*.3f);
            var spot=RoomGraph.Position(room)+Quaternion.Euler(0,i*47,0)*Vector3.forward*(reach*((i/rooms.Count)%4+1)/4f);
            int slot=i%rooms.Count;
            var one=Place(world,slot%5==4?"Brute":slot%5<2?"Hound":"Scavenger",spot);
            if(one)herd.Add(one);
        }
        PopulationLedger.Force=SimTier.Full;
        foreach(var _ in Wait(4))yield return null;
        foreach(var _ in Capture(rawFull,1))yield return null;
        PopulationLedger.Force=null;
        var empty=AllocRead(rawEmpty,skip,out int framesEmpty,out double totalEmpty);
        yield return null;
        var full=AllocRead(rawFull,skip,out int framesFull,out double totalFull);
        Ok(herd.Count>=n*3/4 && framesEmpty>200 && framesFull>200 && totalEmpty>0 && totalFull>0,
            $"two captures read back: no creatures, {framesEmpty} frames, {totalEmpty/Mathf.Max(1,framesEmpty):0} B a frame in GC.Alloc samples (the engine's counter said {measured[0]:0}); {herd.Count} creatures at full fidelity, {framesFull} frames, {totalFull/Mathf.Max(1,framesFull):0} B a frame (counter {measured[1]:0}); deep profile {ProfilerDriver.deepProfiling}");
        var rows=empty.Keys.Union(full.Keys).Select(k=>(owner:k,e:(empty.TryGetValue(k,out double a)?a:0)/Mathf.Max(1,framesEmpty),f:(full.TryGetValue(k,out double b)?b:0)/Mathf.Max(1,framesFull))).OrderByDescending(r=>System.Math.Abs(r.f-r.e)).ToList();
        var lines=new List<string>{$"GC.Alloc on the main thread by owner, bytes a frame: with {herd.Count} creatures / with none / difference"};
        foreach(var r in rows)lines.Add($"{r.f,9:0.0} {r.e,9:0.0} {r.f-r.e,9:0.0}  {r.owner}");
        File.WriteAllLines(Path.Combine(folder,"alloc.txt"),lines);
        foreach(var r in rows.Take(14))Data($"ALLOC {r.f-r.e,8:0.0} B a frame more ({r.f:0.0} with creatures, {r.e:0.0} without): {r.owner}");
        string[] mine={"MonsterBrain","MonsterMotion","MonsterSenses","CreatureSenses","MonsterHound","MonsterKin","MonsterTemper","MonsterScavenge","MonsterVolumes","PopulationLedger","HuntSpawner","ScentTrail","Stimulus","RoomGraph","HarvestRight","KillCredit","DistantCalls","CreatureVariant","GraveKnight","DenSite","Tremor","LivingPlayers"};
        double extra=rows.Sum(r=>r.f-r.e),creature=rows.Where(r=>mine.Any(m=>r.owner.Contains(m))).Sum(r=>r.f-r.e),engine=rows.Where(r=>r.owner.StartsWith("(engine)")).Sum(r=>r.f-r.e);
        double other=extra-creature-engine;
        Data($"ALLOC with {herd.Count} creatures the main thread allocates {extra:0} B a frame more than with none: {creature:0} B in creature scripts, {engine:0} B in engine samples with no script above them, {other:0} B in other scripts");
        Ok(creature<herd.Count*2,$"creature code allocates {creature:0} B a frame for {herd.Count} creatures ({creature/Mathf.Max(1,herd.Count):0.0} B each; under 2 B each asked): the rest of the {extra:0} B difference is {engine:0} B engine and {other:0} B other scripts (alloc.txt in {folder})");
    }
}
