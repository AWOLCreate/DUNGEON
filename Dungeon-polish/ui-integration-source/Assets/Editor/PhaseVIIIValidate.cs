using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Phase VIII+ items 156-158: generation, overnight and boss probability validation over many seeds, at plan level.
// The built world (navigation mesh, enemies, loot, torches) is checked separately by PhaseVIIIValidate.Worlds.
//   Unity -batchmode -executeMethod PhaseVIIIValidate.Generation
// Writes Logs/Validation/Generation.csv and Probability.csv beside the project.
public static partial class PhaseVIIIValidate
{
    static int count,errors;
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"VAL PASS ":"VAL FAIL ")+label);}
    public const int Seeds=400;
    static string Hash(KistaPlan p)
    {
        // Shape only: where rooms are and how they connect. Decoration is not part of it.
        var s=new StringBuilder();
        foreach(var r in p.rooms)s.Append(r.theme).Append(Mathf.RoundToInt(r.center.x)).Append(',').Append(Mathf.RoundToInt(r.center.y)).Append(',').Append(Mathf.RoundToInt(r.center.z)).Append(',').Append(Mathf.RoundToInt(r.yaw)).Append(';');
        foreach(var w in p.ways)s.Append(w.a).Append('-').Append(w.b).Append(';');
        return Hash128.Compute(s.ToString()).ToString();
    }
    static bool Stair(KistaPlan.Way w)=>Mathf.Abs(w.steps[0].y-w.steps[^1].y)>.5f;
    public static void Generation()
    {
        count=errors=0;
        try{Run();}
        catch(Exception e){Debug.LogException(e);errors++;}
        Debug.Log($"VAL results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static void Run()
    {
        var destination=Resources.Load<DestinationDefinition>("Kista/Ruins");
        var biome=destination.biome;var profile=biome.generation;
        string folder=Path.Combine(Application.dataPath,"../Logs/Validation");Directory.CreateDirectory(folder);
        var csv=new StringBuilder("seed,day,rooms,added,links,stairs,up,down,loops,lowest,highest,maxBand,bossRoom,bossBand,site,siteBand,attempts,azureRooms,rejected,reachable,layout\n");
        var firstDay=new HashSet<string>();var themes=new HashSet<string>();
        int overlaps=0,invalid=0,unreached=0,noEntrance=0,moved=0,undetermined=0,noGrowth=0,steep=0,azureWithout=0,azureMissing=0,thrones=0,bossMoved=0,bossShallow=0,throneLoose=0,defeatedLost=0,bossAfterDefeat=0;
        int withStairsUp=0,withStairsDown=0,deepEnough=0,bandOrder=0,lowerHalls=0;
        int[] offered=new int[6],placed=new int[6],bossByDay=new int[4],bossBand=new int[6];
        int none=0,gainedLater=0,blocked=0;
        float elevationSum=0;int roomsMin=int.MaxValue,roomsMax=0;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int seed=1;seed<=Seeds;seed++)
        {
            var a=new KistaPlan(seed,"kista");var b=new KistaPlan(seed,"kista"){expedition=a.expedition};
            // A third copy on which the boss is killed as soon as he appears, to follow defeat overnight.
            var slain=new KistaPlan(seed,"kista"){expedition=a.expedition};
            for(int day=1;day<=3;day++)
            {
                var prior=a.rooms.Select(r=>(r.center,r.yaw,r.theme,r.width,r.length)).ToArray();
                int bossBefore=a.boss,roomsBefore=a.rooms.Count;
                a.Extend(profile,-1,biome);b.Extend(profile,-1,biome);
                bool hadBoss=slain.boss>=0;
                slain.Extend(profile,-1,biome);
                if(slain.defeated && !hadBoss)bossAfterDefeat++;
                if(slain.boss>=0 && !slain.defeated)slain.defeated=true;
                else if(hadBoss && !slain.defeated)defeatedLost++;
                // 157 determinism and preservation.
                if(JsonUtility.ToJson(a)!=JsonUtility.ToJson(b))undetermined++;
                for(int i=0;i<prior.Length;i++){var r=a.rooms[i];if(r.center!=prior[i].center || r.yaw!=prior[i].yaw || r.theme!=prior[i].theme || r.width!=prior[i].width || r.length!=prior[i].length)moved++;}
                if(a.rooms.Count<=roomsBefore)noGrowth++;
                if(bossBefore>=0 && a.boss!=bossBefore)bossMoved++;
                // 156 structure.
                if(!a.ValidLayout(out _))invalid++;
                if(a.rooms[0].theme!="Gate" || !a.ways.Any(w=>w.a==0 || w.b==0))noEntrance++;
                var seen=new HashSet<int>{0};var queue=new Queue<int>();queue.Enqueue(0);
                while(queue.Count>0){int at=queue.Dequeue();foreach(var w in a.ways){int to=w.a==at?w.b:w.b==at?w.a:-1;if(to>=0 && seen.Add(to))queue.Enqueue(to);}}
                unreached+=a.rooms.Count-seen.Count;
                // A passage may touch the two rooms it joins; nothing else may intersect.
                {
                    var ends=a.ways.ToDictionary(w=>w.id,w=>(a.rooms[w.a].id,a.rooms[w.b].id));
                    bool Joined(string x,string y)=>ends.TryGetValue(x,out var e) && (e.Item1==y || e.Item2==y);
                    for(int j=0;j<a.cells.Count;j++)for(int i=0;i<j;i++)
                        if(a.cells[i].id!=a.cells[j].id && !Joined(a.cells[i].id,a.cells[j].id) && !Joined(a.cells[j].id,a.cells[i].id) && a.cells[i].Overlaps(a.cells[j]))overlaps++;
                }
                foreach(var w in a.ways)for(int j=1;j<w.steps.Length;j++){var d=w.steps[j]-w.steps[j-1];float flat=new Vector2(d.x,d.z).magnitude;if(flat<.01f || Mathf.Abs(d.y)/flat>.45f)steep++;}
                // 158 boss placement.
                if(a.rooms.Count(r=>r.theme=="Throne")>1)thrones++;
                bool anyAzure=a.rooms.Any(r=>r.azure) || a.ways.Any(w=>w.azure);
                if(a.boss<0 && anyAzure)azureWithout++;
                if(a.boss>=0 && !a.rooms[a.boss].azure)azureMissing++;
                int site=bossBefore<0?a.opportunitySite:-1,siteBand=site>=0?a.rooms[site].band:-1;
                if(site>=0)offered[siteBand]++;
                if(bossBefore<0 && a.boss>=0)
                {
                    int band=a.rooms[a.boss].band;
                    placed[band]++;bossByDay[day]++;bossBand[band]++;
                    if(band<2)bossShallow++;
                    if(day>1)gainedLater++;
                    // The throne hangs off the vigil hall, which hangs off an existing room: two real passages.
                    var toThrone=a.ways.Where(w=>w.b==a.boss || w.a==a.boss).ToList();
                    if(toThrone.Count!=1 || !seen.Contains(a.boss))throneLoose++;
                }
                else if(site>=0 && a.placementAttempts>0)blocked++;
                int up=a.ways.Count(w=>Stair(w) && w.steps[^1].y>w.steps[0].y),down=a.ways.Count(w=>Stair(w) && w.steps[^1].y<w.steps[0].y);
                float low=a.rooms.Min(r=>r.center.y),high=a.rooms.Max(r=>r.center.y);
                csv.Append($"{seed},{day},{a.rooms.Count},{a.rooms.Count-roomsBefore},{a.ways.Count},{up+down},{up},{down},{Mathf.Max(0,a.ways.Count-a.rooms.Count+1)},{low:F1},{high:F1},{a.rooms.Max(r=>r.band)},{a.boss},{(a.boss>=0?a.rooms[a.boss].band:-1)},{site},{siteBand},{a.placementAttempts},{a.rooms.Count(r=>r.azure)},{a.rejected},{seen.Count},{Hash(a)}\n");
                if(day==1)firstDay.Add(Hash(a));
                if(day==3)
                {
                    if(up>0)withStairsUp++;if(down>0)withStairsDown++;
                    if(high-low>=8)deepEnough++;
                    elevationSum+=high-low;
                    roomsMin=Mathf.Min(roomsMin,a.rooms.Count);roomsMax=Mathf.Max(roomsMax,a.rooms.Count);
                    // Depth progression: along the spine the band never falls, and the last spine room is at least as deep as the first.
                    // The spine is the chain of rooms joined forward door to back door from the gate; it wanders, so position cannot pick it out.
                    var spine=new System.Collections.Generic.List<KistaPlan.Room>{a.rooms[0]};
                    for(int at=0;;)
                    {
                        var onward=a.ways.FirstOrDefault(w=>w.a==at && a.rooms[at].ports[0].link==w.id);
                        if(onward==null)break;
                        at=onward.b;spine.Add(a.rooms[at]);
                    }
                    if(spine.Zip(spine.Skip(1),(x,y)=>y.band>=x.band).All(v=>v) && spine[^1].band>=2)bandOrder++;
                    if(a.rooms.Any(r=>r.center.y<=-6 && r.theme!="Throne" && r.theme!="Vigil"))lowerHalls++;
                    foreach(var r in a.rooms)themes.Add(r.theme);
                    if(a.boss<0)none++;
                }
            }
        }
        File.WriteAllText(Path.Combine(folder,"Generation.csv"),csv.ToString());
        var odds=new StringBuilder("band,configured,offered,placed,observed,sigma\n");
        Debug.Log($"VAL generation {Seeds} seeds x 3 days in {timer.ElapsedMilliseconds} ms; rooms on day 3 {roomsMin}-{roomsMax}; mean elevation range {elevationSum/Seeds:F1} m; themes {string.Join(" ",themes.OrderBy(t=>t))}");

        // ---- 156
        Ok(firstDay.Count>=Seeds*.98f,$"layouts differ by seed: {firstDay.Count} distinct first-day layouts from {Seeds} seeds");
        Ok(noEntrance==0,"every state has the Gate as its entrance, linked onward");
        Ok(unreached==0 && invalid==0,$"every room is reachable from the entrance and every state passes layout validation ({unreached} unreachable, {invalid} invalid)");
        Ok(overlaps==0,$"no two occupancy volumes intersect ({overlaps})");
        Ok(steep==0,$"no passage segment is steeper than the stair grade ({steep})");
        Ok(withStairsDown==Seeds && withStairsUp>=Seeds*.5f,$"stairs descend in every expedition ({withStairsDown}/{Seeds}) and climb in most ({withStairsUp}/{Seeds})");
        Ok(deepEnough>=Seeds*.95f,$"elevation changes are meaningful: {deepEnough}/{Seeds} expeditions span 8 m or more");
        Ok(lowerHalls>=Seeds*.95f,$"lower halls exist and are reachable in {lowerHalls}/{Seeds}");
        Ok(bandOrder==Seeds,$"depth bands never fall along the spine and reach the buried bands ({bandOrder}/{Seeds})");
        // ---- 157
        Ok(undetermined==0,"the same seed gives the same expedition on every night (two independent copies agree)");
        Ok(noGrowth==0,"every night adds rooms");
        Ok(moved==0,$"no existing room moves, turns or changes when the dungeon grows ({moved})");
        Ok(bossMoved==0,"a placed boss chamber stays where it is on later nights");
        Ok(defeatedLost==0 && bossAfterDefeat==0,"a defeated boss stays defeated overnight and no second boss is generated");
        Ok(gainedLater>0,$"an expedition without a boss can gain one when it grows ({gainedLater} of {Seeds} gained theirs on night 2 or 3)");
        // ---- 158
        Ok(bossShallow==0 && offered[0]==0 && offered[1]==0,"no boss, and no boss opportunity, in the entrance or outer ruins");
        Ok(thrones==0,"never more than one throne");
        Ok(azureWithout==0 && azureMissing==0,"blue light exists only with a placed boss, and always with one");
        Ok(throneLoose==0,"every throne is joined to the dungeon by its approach hall");
        bool within=true;
        for(int band=2;band<=5;band++)
        {
            float p=profile.Chance(band),seen=offered[band]>0?placed[band]/(float)offered[band]:0;
            float sigma=offered[band]>0?Mathf.Sqrt(p*(1-p)/offered[band]):0;
            odds.Append($"{band},{p:F2},{offered[band]},{placed[band]},{seen:F3},{sigma:F3}\n");
            // Blocked placements only lower the observed rate; allow them and four standard deviations.
            if(offered[band]>=30 && (seen>p+4*sigma || seen<p-4*sigma-blocked/(float)Mathf.Max(1,offered[band])))within=false;
        }
        File.WriteAllText(Path.Combine(folder,"Probability.csv"),odds.ToString()+$"\nseeds,{Seeds}\nno boss by day 3,{none}\nboss on day 1/2/3,{bossByDay[1]}/{bossByDay[2]}/{bossByDay[3]}\nplacements blocked by geometry,{blocked}\n");
        Debug.Log("VAL probability by band (configured / offered / placed / observed): "+string.Join("   ",Enumerable.Range(2,4).Select(b=>$"band {b}: {profile.Chance(b):P0} / {offered[b]} / {placed[b]} / {(offered[b]>0?placed[b]/(float)offered[b]:0):P1}")));
        Debug.Log($"VAL boss by day {bossByDay[1]}/{bossByDay[2]}/{bossByDay[3]}; none by day 3 {none}/{Seeds} ({none/(float)Seeds:P0}); blocked {blocked}");
        Ok(within,"the observed placement rate in each band matches the configured chance (within sampling error)");
        Ok(Enumerable.Range(2,3).All(b=>offered[b]<30 || offered[b+1]<30 || placed[b]/(float)offered[b]<=placed[b+1]/(float)offered[b+1]+.05f),"deeper bands place a boss more often when offered");
        int offers=offered.Sum();
        Ok(offers<=Seeds*3 && none>=Seeds*.1f && none<Seeds*.95f,$"one opportunity a night at most ({offers} over {Seeds*3} nights); a boss is neither guaranteed nor absent ({Seeds-none} of {Seeds} expeditions)");
    }
}
