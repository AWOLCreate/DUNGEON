using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 6 (sections 23 and 193): Hollowdeep grows overnight without rebuilding what is already there.
// Builds day 1, changes its state the way play would (a deposit worked out, treasure taken, a watch cleared, a lift
// left at the top, the gate opened), then grows two nights and checks the old world is exactly as it was left, the
// new rooms are reachable and lie deeper, and a rejected night leaves no stale references behind.
[InitializeOnLoad]
public static class PhaseXExpansion
{
    const string Key="PhaseX.expansion";
    static int waited,errors,count;
    static PhaseXExpansion(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetString(Key,"run");
        SessionState.SetInt("Kista.Seed",int.TryParse(Arg("-xseed"),out int s)?s:7);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static string Arg(string name){var a=System.Environment.GetCommandLineArgs();int i=System.Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:"";}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Tick()
    {
        if(SessionState.GetString(Key,"")!="run" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(!KistaWorld.Live){if(++waited>900){Debug.Log("X FAIL no world after 900 frames");Finish(1);}return;}
        SessionState.SetString(Key,"");
        try{Check();}
        catch(System.Exception e){Debug.Log("X FAIL exception "+e);errors++;}
        Debug.Log($"X results {count} checks, {errors} failures");
        Finish(errors>0?1:0);
    }
    static void Finish(int code){SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseBool("Kista.TestReject");EditorApplication.Exit(code);}

    // Everything built for one room: each piece's name, place, turn and size, in order.
    static string Print(Transform room)
    {
        var sb=new System.Text.StringBuilder();
        foreach(var t in room.GetComponentsInChildren<Transform>(true))
            sb.Append(t.name).Append(t.localPosition.ToString("F3")).Append(t.localEulerAngles.ToString("F1")).Append(t.localScale.ToString("F3")).Append('|');
        return sb.ToString();
    }
    static void Check()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        var world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        Ok(world.plan.day==1 && world.Unreachable==0,$"day 1 builds ({world.plan.rooms.Count} rooms, seed {world.plan.seed})");

        // Play the first day a little.
        var spent=world.deposits.First(d=>d.lode).lode;spent.name="Deposit (worked out)";
        var loot=world.GetComponentsInChildren<LootItem>(true).Where(l=>l.transform.parent==world.transform).ToList();
        var taken=loot.First();string takenName=taken.name;Object.DestroyImmediate(taken.gameObject);
        var watches=world.GetComponentsInChildren<HuntSpawner>(true).ToList();
        string cleared=null;
        if(watches.Count>0){cleared=watches[0].name;Object.DestroyImmediate(watches[0].gameObject);}
        var lift=world.lifts.Select(l=>l.lift).FirstOrDefault(l=>l);
        if(lift)lift.LoadState("1;1");

        int rooms1=world.plan.rooms.Count,ways1=world.plan.ways.Count;
        var built=world.Rooms.Select(Print).ToArray();
        var placed=world.plan.rooms.Select(r=>(r.center,r.yaw,r.width,r.length,r.module)).ToArray();
        var loot1=world.GetComponentsInChildren<LootItem>(true).Select(l=>l.name).OrderBy(n=>n).ToArray();
        var watch1=world.GetComponentsInChildren<HuntSpawner>(true).Select(h=>h.name).OrderBy(n=>n).ToArray();
        int deposits1=world.deposits.Count,ladders1=world.ladders.Count,lifts1=world.lifts.Count;
        float deep1=world.plan.rooms.Max(r=>r.band);

        // A night the generator rejects changes nothing and leaves nothing dangling.
        SessionState.SetBool("Kista.TestReject",true);
        bool rejected=!world.Grow();
        SessionState.EraseBool("Kista.TestReject");
        Ok(rejected && world.plan.day==1 && world.plan.rooms.Count==rooms1,"a rejected night leaves day 1 as it was");
        bool Clean()=>world.deposits.All(d=>d.lode && d.room<world.plan.rooms.Count) && world.ladders.All(l=>l.ladder && l.room<world.plan.rooms.Count)
            && world.lifts.All(l=>l.lift && l.room<world.plan.rooms.Count) && world.fixtures.All(f=>f.piece && f.room<world.plan.rooms.Count);

        for(int night=2;night<=3;night++)
        {
            bool grew=world.Grow();
            Ok(grew && world.plan.day==night && world.Unreachable==0,$"night {night-1}: the mines grow and every room stays reachable (day {world.plan.day}, {world.plan.rooms.Count} rooms, {world.Unreachable} unreachable)");
            Ok(world.plan.rooms.Count>rooms1 && world.plan.ways.Count>ways1,$"night {night-1} adds rooms and passages ({rooms1} to {world.plan.rooms.Count}, {ways1} to {world.plan.ways.Count})");
            bool same=true;
            for(int i=0;i<rooms1;i++)
            {
                var r=world.plan.rooms[i];
                if(r.center!=placed[i].center || r.yaw!=placed[i].yaw || r.width!=placed[i].width || r.length!=placed[i].length || r.module!=placed[i].module)same=false;
                if(Print(world.Rooms[i])!=built[i])same=false;
            }
            Ok(same,$"night {night-1}: the {rooms1} day-1 rooms keep every piece where it was");
            Ok(spent && spent.name=="Deposit (worked out)" && world.deposits.Take(deposits1).All(d=>d.lode),"a worked-out deposit stays worked out, and the others stay");
            var loot2=world.GetComponentsInChildren<LootItem>(true).Select(l=>l.name).ToList();
            Ok(loot1.GroupBy(n=>n).All(g=>loot2.Count(n=>n==g.Key)==g.Count()) && loot2.Count(n=>n==takenName)==loot1.Count(n=>n==takenName),$"treasure taken stays taken; treasure left stays ({loot1.Length} pieces before, {loot2.Count} after)");
            var watch2=world.GetComponentsInChildren<HuntSpawner>(true).Select(h=>h.name).ToList();
            Ok(cleared==null || !watch2.Contains(cleared),$"a cleared watch does not come back ({cleared})");
            Ok(watch1.All(watch2.Contains),"every other watch is where it was");
            Ok(!lift || Mathf.Approximately(lift.Position,1) && lift.Target==1,"a lift left at the top is still at the top");
            Ok(world.ladders.Count>=ladders1 && world.lifts.Count>=lifts1 && world.deposits.Count>=deposits1 && Clean(),
                $"furnishing lists keep day 1 and add the new rooms ({world.deposits.Count} deposits, {world.ladders.Count} ladders, {world.lifts.Count} lifts)");
            rooms1=world.plan.rooms.Count;ways1=world.plan.ways.Count;
            built=world.Rooms.Select(Print).ToArray();
            placed=world.plan.rooms.Select(r=>(r.center,r.yaw,r.width,r.length,r.module)).ToArray();
            loot1=world.GetComponentsInChildren<LootItem>(true).Select(l=>l.name).OrderBy(n=>n).ToArray();
            watch1=world.GetComponentsInChildren<HuntSpawner>(true).Select(h=>h.name).OrderBy(n=>n).ToArray();
            deposits1=world.deposits.Count;ladders1=world.ladders.Count;lifts1=world.lifts.Count;
        }
        Ok(world.plan.rooms.Max(r=>r.band)>=deep1 && world.plan.rooms.Any(r=>r.day>1 && r.region!="works"),
            $"later nights reach deeper regions (deepest band {deep1} to {world.plan.rooms.Max(r=>r.band)}; regions {string.Join(",",world.plan.rooms.Where(r=>r.day>1).Select(r=>r.region).Distinct())})");
        Ok(world.deposits.Any(d=>world.plan.rooms[d.room].day>1),"new nights open new deposits to mine");
        Ok(!world.Grow() && world.plan.day==3,"there is no fourth night");
    }
}
