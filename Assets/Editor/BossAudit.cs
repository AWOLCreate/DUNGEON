using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Measures the throne hall and the Sovereign against the Phase VIII+ wording (items 78, 79, 81, 88).
//   -executeMethod BossAudit.Run    prints "BOSS results N checks, M failures"
[InitializeOnLoad]
public static class BossAudit
{
    const string Key="Dungeon.BossAudit";
    static IEnumerator job;
    static int checks,fails;
    static BossAudit(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        // The seed the Tour uses, whose second day holds the throne.
        SessionState.SetInt("Kista.Seed",212);SessionState.SetInt("Kista.Force",2);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("BOSS FAIL "+what);}else Debug.Log("BOSS ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.EraseInt("Kista.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"BOSS results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static Bounds Box(GameObject o)
    {
        var rs=o.GetComponentsInChildren<Renderer>().Where(r=>!(r is ParticleSystemRenderer) && !(r is LineRenderer) && !(r is TrailRenderer)).ToArray();
        if(rs.Length==0)return new Bounds(o.transform.position,Vector3.zero);
        var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;
    }
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null; // settle after the load on game time (Art/QA/FRAME_WAITS.md)
        var run=RunManager.Instance;var w=KistaWorld.Live;
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        NightProwlers.Enabled=false;
        for(int night=0;night<3 && w.plan.boss<0;night++){run.StayOvernightAtCaravan();yield return null;yield return null;w=KistaWorld.Live;}
        Ok(w.plan.boss>=0 && w.King,"the throne hall is reached by day "+run.currentDay);
        if(w.plan.boss<0)yield break;
        var plan=w.plan.rooms[w.plan.boss];var hall=w.Rooms[w.plan.boss];
        Debug.Log($"BOSS hall plan width {plan.width} length {plan.length} height {plan.height} theme {plan.theme}");
        var names=hall.GetComponentsInChildren<Transform>().GroupBy(t=>new string(t.name.TakeWhile(c=>!char.IsDigit(c) && c!='(' && c!='.').ToArray()).Trim()).OrderByDescending(g=>g.Count()).Take(40).Select(g=>g.Key+" x"+g.Count());
        Debug.Log("BOSS hall parts "+string.Join(", ",names));
        var lamps=hall.GetComponentsInChildren<Light>();
        Debug.Log("BOSS hall lights "+string.Join(", ",lamps.GroupBy(l=>l.transform.parent?l.transform.parent.name:l.name).Take(12).Select(g=>g.Key+" x"+g.Count()+" "+g.First().color)));
        var king=w.King;
        var kb=Box(king.gameObject);
        var seat=hall.InverseTransformPoint(king.transform.position);
        Debug.Log($"BOSS king at {seat} height {kb.size.y:F2} phase {king.Phase} renderers {king.GetComponentsInChildren<Renderer>().Length} meshes {string.Join(",",king.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r=>r.sharedMesh?r.sharedMesh.name:"?").Distinct().Take(12))} bones {king.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r=>r.bones.Length).DefaultIfEmpty(0).Max()}");
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");var brute=Resources.Load<MonsterDefinition>("Hunt/Brute");
        Debug.Log("BOSS moves "+string.Join("; ",regent.attacks.Select(a=>$"{a.id} startup {a.startup:F2} blockable {a.blockable} defense {a.defense} dmg {a.damage} recovery {a.recovery:F2} weight {a.weight}")));
        Debug.Log($"BOSS clips regent {regent.clips.Length} brute {brute.clips.Length} shared {regent.clips.Intersect(brute.clips).Count()} prefab same {regent.prefab==brute.prefab}");
        var ray=Physics.Raycast(hall.TransformPoint(0,1,0),Vector3.up,out var roof,80,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        Debug.Log($"BOSS ceiling over the floor centre {(ray?roof.distance+1:-1):F1}");
        // ---- Item 79: the chamber. ----
        Ok(plan.width>=35 && plan.width<=50 && plan.length>=50 && plan.length<=70 && plan.height>=20 && plan.height<=30,$"the hall is {plan.width} m wide, {plan.length} m long and {plan.height} m high, inside the suggested size");
        var parts=hall.GetComponentsInChildren<Transform>();
        int Count(string key)=>parts.Count(t=>t.name.StartsWith(key));
        var leaves=parts.Where(t=>t.name.StartsWith("Seal")).Select(t=>Box(t.gameObject)).ToArray();
        float door=leaves.Length>0?leaves.Max(b=>b.size.y):0;
        Ok(leaves.Length>=2 && door>=7 && door<=10.5f,$"two entrance door leaves {door:F1} m tall");
        Ok(Count("Pier")>=8,$"{Count("Pier")} massive piers");
        int blue=lamps.Count(l=>l.color.b>.8f && l.color.r<.3f);
        Ok(Count("FireCup")>=4 && blue>=4,$"{Count("FireCup")} braziers, {blue} burning blue");
        Ok(seat.y>=1 && Count("Seat")>=1,$"the throne stands {seat.y:F1} m above the floor");
        // The stair: distinct floor levels met walking from the middle of the hall to the foot of the throne.
        var levels=new System.Collections.Generic.List<float>();
        for(float z=0;z<=seat.z-1;z+=.25f)
            if(Physics.Raycast(hall.TransformPoint(0,seat.y+3,z),Vector3.down,out var tread,seat.y+6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                float y=Mathf.Round(hall.InverseTransformPoint(tread.point).y*20)/20;
                if(levels.Count==0 || Mathf.Abs(levels[levels.Count-1]-y)>.04f)levels.Add(y);
            }
        Ok(levels.Count>=4 && levels[levels.Count-1]>levels[0]+.9f,$"a stair of {levels.Count-1} rises climbs to the throne ({string.Join(" ",levels.Select(v=>v.ToString("F2")))})");
        int open=0,all=0;
        for(float x=-12;x<=12;x+=3)for(float z=-18;z<=12;z+=3)
        {
            all++;
            var at=hall.TransformPoint(x,0,z);
            if(UnityEngine.AI.NavMesh.SamplePosition(at,out var nav,.6f,UnityEngine.AI.NavMesh.AllAreas) && !Physics.CheckCapsule(nav.position+Vector3.up*.6f,nav.position+Vector3.up*2.2f,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))open++;
        }
        Ok(open>=all*.9f,$"the fighting floor is open: {open} of {all} sample points over 24 by 30 m are walkable and clear");
        Ok(Count("Saint")>=4 && Count("Crown")>=4 && Count("High window")>=1,$"ceremonial detail: {Count("Saint")} saints, {Count("Crown")} crowned arches, a high window");
        Ok(w.Region(hall.position+Vector3.up)==SpaceTone.Throne,"the hall has its own acoustics");
        // ---- Item 78: the Sovereign is his own creature. ----
        float playerHeight=Box(DungeonParty.Local<PlayerAttack>().transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").gameObject).size.y;
        Ok(regent.prefab!=brute.prefab && regent.clips.Length>=30 && !regent.clips.Intersect(brute.clips).Any(),$"his own model and {regent.clips.Length} animations, none shared with the Brute");
        Ok(kb.size.y>=playerHeight*2,$"enormous: {kb.size.y:F1} m seated against a {playerHeight:F1} m adventurer");
        Ok(king.Phase=="Throne" && !w.plan.awake,"he sits motionless on the throne until the hall is entered");
        var bones=king.GetComponentsInChildren<Transform>().Select(t=>t.name).ToArray();
        Debug.Log("BOSS bones "+string.Join(",",bones.Take(60)));
        var tip=king.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Tip");
        Ok(tip && tip.parent.name=="Sword" && Vector3.Distance(tip.position,tip.parent.position)>=2 && bones.Contains("Mask") && bones.Contains("Mantle"),$"a greatsword {(tip?Vector3.Distance(tip.position,tip.parent.position):0):F1} m from grip to tip in his right hand, a masked helm and a mantle");
        var ear=DungeonParty.Local<PlayerAttack>().transform.position+Vector3.up;
        // Needs the sound on (-AudioMuted). What is played when, and what of it can be heard: SovereignTrials.
        var cut=AudioCuePlayer.Play("KingSwing",ear,Bus.Attacks,.01f);var horn=AudioCuePlayer.Play("KingWarnLong",ear,Bus.Voices,.01f);
        var bell=AudioCuePlayer.Play("KingBell",ear,Bus.Attacks,.01f);
        Ok(cut && horn && bell && cut.clip && horn.clip && bell.clip && cut.clip!=horn.clip && bell.clip!=horn.clip,"his own sounds: the cut of his sword, a horn before a blow that cannot be guarded, and his bell");
        // ---- Items 81 and 88: Phase I reads as swordsmanship and leaves openings. ----
        string[] first={"Reap","Return","Descent","Advance","Thronebreaker","Counter","Crownfall1","Crownfall2","Crownfall3"};
        var one=regent.attacks.Where(a=>first.Contains(a.id)).ToArray();
        var guardable=one.Where(a=>a.blockable).ToArray();var not=one.Where(a=>!a.blockable).ToArray();
        Ok(one.Length==first.Length && guardable.Length>=one.Length*.6f,$"{guardable.Length} of {one.Length} Phase I blows can be guarded");
        Ok(guardable.All(a=>a.Eligible(true)) ,"every guardable Phase I blow can also be met with a perfect guard");
        Ok(not.All(a=>a.startup>=1.1f),$"every blow that cannot be guarded is wound up for at least 1.1 s ({string.Join(", ",not.Select(a=>a.id+" "+a.startup.ToString("F2")))})");
        // How long the player has from the first movement of each action to its first blow.
        var openers=king.Book.actions.Where(a=>a.phase!=2 && a.id!="Reprisal").Select(a=>a.beats.TakeWhile(b=>b.strike=="").Sum(b=>king.Book.Clip(b.clip)?.length??0)+(king.Book.Clip(a.beats.First(b=>b.strike!="").clip)?.startup??0)).ToArray();
        Ok(openers.All(a=>a>=.7f),$"every action is wound up for at least 0.7 s before its first blow ({openers.Min():F2} s quickest)");
        Ok(one.Average(a=>a.opening)>=1 && one.Count(a=>a.opening>=1.2f)>=4,$"openings after his blows average {one.Average(a=>a.opening):F2} s; {one.Count(a=>a.opening>=1.2f)} moves leave 1.2 s or more");
        Ok(not.Length<=one.Length*.35f,$"area and unguardable attacks are the exception: {not.Length} of {one.Length} (each has a marked safe place, PhaseIIITest.Sovereign)");
        Ok(king.posture!=null && one.All(a=>a.damage<=40),$"no Phase I blow takes more than 40 of 100 health (heaviest {one.Max(a=>a.damage)})");
    }
}
