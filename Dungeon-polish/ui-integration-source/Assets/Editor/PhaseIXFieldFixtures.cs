using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase IX M4: where a generated dungeon gets its fixtures, checked in the real scene.
//   Unity -batchmode -executeMethod PhaseIXField.Lay      (seed 7; run twice to compare the layout with the last run)
//   Unity -batchmode -executeMethod PhaseIXField.Lay2 / Lay3   (seeds 11 and 23)
public static partial class PhaseIXField
{
    public static void Lay()=>Begin("fixtures",7);
    public static void Lay2()=>Begin("fixtures",11);
    public static void Lay3()=>Begin("fixtures",23);
    static IEnumerator More(string mode)
    {
        IEnumerator run=mode switch{"fixtures"=>LayRun(),"dark"=>GloomRun(),"events"=>EventRun(),"dens"=>DensRun(),"mimics"=>LurkRun(true),"mimics0"=>LurkRun(false),_=>null};
        if(run==null){Ok(false,"unknown suite "+mode);yield break;}
        while(run.MoveNext())yield return run.Current;
    }
    static bool Walk(Vector3 from,Vector3 to,float reach=2.5f)
    {
        if(!NavMesh.SamplePosition(from,out var a,3,NavMesh.AllAreas) || !NavMesh.SamplePosition(to,out var b,reach,NavMesh.AllAreas))return false;
        var path=new NavMeshPath();
        return NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
    }
    static IEnumerator LayRun()
    {
        while(!KistaWorld.Live)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        SenseTuning.Live.hearing=false;
        // Nothing wakes: this suite is about the rooms, not their residents.
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
        // Three more nights, so there are deep rooms to furnish.
        int nights=0,undone=0;
        void Heard(string text,string trace,LogType kind){if(text.Contains("rolled back")||text.Contains("IX fixtures skipped"))undone++;}
        Application.logMessageReceived+=Heard;
        for(int night=0;night<3;night++){if(world.Grow())nights++;foreach(var _ in Wait(1.5f))yield return null;}
        foreach(var _ in Wait(2))yield return null;
        var player=Object.FindAnyObjectByType<PlayerAttack>();
        plan=world.plan;
        var rooms=world.Rooms;var start=rooms[0].position;
        bool Barred(DungeonGate g){var mid=g.transform.position+Vector3.up*1.2f;return Physics.Linecast(mid-g.transform.forward*1.5f,mid+g.transform.forward*1.5f,out var hit,~0,QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<DungeonGate>()==g;}

        var fix=DungeonFixtures.Live;
        var index=new Dictionary<string,int>();
        for(int i=0;i<plan.rooms.Count;i++)index[plan.rooms[i].id]=i;
        int RoomOf(string name){int cut=name.LastIndexOf('.');return cut>0 && index.TryGetValue(name[..cut],out int i)?i:-1;}
        var placed=fix.Placed.Where(c=>c).ToArray();
        var gates=placed.OfType<DungeonGate>().ToArray();var levers=placed.OfType<DungeonLever>().ToArray();var plates=placed.OfType<PressurePlate>().ToArray();
        var chests=placed.OfType<TreasureChest>().ToArray();var caches=placed.OfType<SecretCache>().ToArray();var shrines=placed.OfType<Shrine>().ToArray();
        var runes=placed.OfType<RuneTrap>().ToArray();var blades=placed.OfType<SwingBlade>().ToArray();
        var keys=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Where(l=>l.name.Contains(".key ")).ToArray();
        string tally=$"{gates.Length} gates ({gates.Count(g=>g.mechanismOnly)} worked by a mechanism), {levers.Length} levers, {plates.Length} plates, {chests.Length} chests ({chests.Count(c=>c.needs!="")} locked), {keys.Length} keys, {shrines.Length} shrines, {runes.Length} runes, {blades.Length} blades, {caches.Length} caches";
        Application.logMessageReceived-=Heard;
        Ok(nights>=2 && undone==0 && rooms.Length>=12 && placed.Length>=3,$"seed {plan.seed}: the dungeon grew on {nights} nights with its fixtures in place and no night was undone; {rooms.Length} rooms hold {placed.Length} fixtures: {tally}");

        // The same expedition always has the same fixtures.
        string sig=string.Join("\n",placed.Select(c=>$"{c.name} {c.GetType().Name} {world.transform.InverseTransformPoint(c.transform.position):F2}").OrderBy(s=>s));
        string file=$"Art/PhaseIX/Logs/IXLay-seed{plan.seed}.sig";
        Directory.CreateDirectory("Art/PhaseIX/Logs");
        if(File.Exists(file))Ok(File.ReadAllText(file)==sig,$"the layout is identical to the last run of seed {plan.seed} ({placed.Length} fixtures, names and positions)");
        else Debug.Log($"IXF NOTE first run of seed {plan.seed}: layout recorded for the next run to compare");
        File.WriteAllText(file,sig);

        // Where nothing may be put.
        string wrong=string.Join(" ",placed.Where(c=>{int i=RoomOf(c.name);if(i<0)return true;var r=plan.rooms[i];return i==0 || i==plan.boss || r.azure || r.theme=="Throne" || r.theme=="Vigil" || r.theme=="Gate";}).Select(c=>{int i=RoomOf(c.name);return c.name+(i<0?"?":$"[{i} {plan.rooms[i].theme} boss {plan.boss} azure {plan.rooms[i].azure}]");}));
        bool spared=wrong=="";
        Ok(spared,$"none stands in the entrance room, the boss hall, a vigil or an azure room {wrong}");
        Ok(placed.Select(c=>c.name).Distinct().Count()==placed.Length,"every fixture has its own name, so each one's state is remembered separately");

        // Whatever opens a way is always on the near side of it.
        yield return null;
        int shut=0,stuck=0;string which="";
        foreach(var g in gates.Where(g=>g.mechanismOnly))
        {
            int i=RoomOf(g.name);
            if(Barred(g) && Walk(start,rooms[i].position,4))shut++;else{stuck++;which+=g.name+" ";}
        }
        Ok(stuck==0,$"{shut} treasuries behind a mechanism's gate are walled off by it while it is shut, and the floor behind is still part of the dungeon {which}");
        int drivers=0,far=0;which="";
        foreach(var l in levers){drivers++;if(!Walk(start,l.transform.position)){far++;which+=l.name+" ";}}
        foreach(var p in plates){drivers++;if(!Walk(start,p.transform.position)){far++;which+=p.name+" ";}}
        Ok(far==0 && drivers==gates.Count(g=>g.mechanismOnly),$"each of those gates has one lever or plate, and all {drivers} can be walked to from the entrance with every gate shut {which}");
        int lost=0;which="";
        foreach(var k in keys){if(!Walk(start,k.transform.position)){lost++;which+=k.name+" ";}}
        bool nearer=chests.Where(c=>c.needs!="").All(c=>keys.Any(k=>k.name.StartsWith(c.id[..c.id.LastIndexOf('.')]+".key")));
        Ok(lost==0 && keys.Length==chests.Count(c=>c.needs!="") && nearer,$"each of the {chests.Count(c=>c.needs!="")} locked chests has its own key lying in the dungeon, reachable from the entrance {which}");
        int open=0;which="";
        foreach(var c in shrines.Cast<Component>().Concat(caches)){if(Walk(start,c.transform.position))open++;else which+=c.name+" ";}
        Ok(open==shrines.Length+caches.Length,$"all {open} shrines and caches can be walked to {which}");

        // Pulling the lever (or weighting the plate) opens the way in, and the chest inside can then be reached.
        int opened=0,total=0;which="";
        bool pulled=true;
        foreach(var l in levers)
        {
            var body=player.GetComponent<CharacterController>();body.enabled=false;
            player.transform.position=l.transform.position-l.transform.forward*1.2f+Vector3.up*.2f;body.enabled=true;
            Physics.SyncTransforms();
            pulled&=l.Use(player) && l.on;
        }
        foreach(var p in plates)foreach(var t in p.targets.OfType<IMechanism>())t.Drive(true);
        foreach(var _ in Wait(2.5f))yield return null;
        foreach(var g in gates.Where(g=>g.mechanismOnly))
        {
            total++;int i=RoomOf(g.name);
            if(pulled && g.IsOpen && !Barred(g) && Walk(start,rooms[i].position,4))opened++;else which+=g.name+" ";
        }
        Ok(opened==total,$"with the levers pulled and the plates weighted, all {total} of those treasuries can be walked into {which}");
        int got=0;which="";
        foreach(var c in chests){if(Walk(start,c.transform.position))got++;else which+=c.name+" ";}
        Ok(got==chests.Length,$"all {chests.Length} chests can then be walked to {which}");

        // A rune never fills a doorway: there is always a lane past it.
        int lanes=0;which="";
        foreach(var t in runes)
        {
            int i=RoomOf(t.name);var r=plan.rooms[i];
            float best=float.MaxValue;Vector3 door=default;
            foreach(var p in r.ports.Where(p=>!string.IsNullOrEmpty(p.link))){var at=world.transform.TransformPoint(p.floor);float d=(at-t.transform.position).sqrMagnitude;if(d<best){best=d;door=at;}}
            var inward=Vector3.ProjectOnPlane(rooms[i].position-door,Vector3.up).normalized;
            var off=Vector3.ProjectOnPlane(t.transform.position-door,Vector3.up);
            float aside=Mathf.Abs(Vector3.Dot(off,Vector3.Cross(Vector3.up,inward)));
            // The far edge of the glyph is past the doorway's middle by at most a hand's width.
            if(aside>=t.radius-.35f)lanes++;else which+=$"{t.name} ({aside:F2}) ";
        }
        Ok(lanes==runes.Length,$"all {runes.Length} runes lie to one side of their doorway, leaving a lane past {which}");
        Ok(blades.All(b=>{var r=plan.rooms[RoomOf(b.name)];return r.height>=6;}),$"all {blades.Length} blades hang in rooms tall enough for them");
        if(placed.Length>0)
        {
            var show=(Component)gates.FirstOrDefault()??placed[0];
            player.GetComponent<CharacterController>().enabled=false;
            player.transform.position=show.transform.position-show.transform.forward*5+Vector3.up*.2f;
            player.transform.rotation=Quaternion.LookRotation(show.transform.forward);
            player.GetComponent<CharacterController>().enabled=true;
            foreach(var _ in Wait(.6f))yield return null;
            ScreenCapture.CaptureScreenshot($"Logs/Combat/Hunt/Lay_seed{plan.seed}.png");
            foreach(var _ in Wait(.3f))yield return null;
        }
    }
}
