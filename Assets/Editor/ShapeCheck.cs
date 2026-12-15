using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The dungeon is not a flat grid of square tiles (Phase VIII+ item 65): measured over a three-day dungeon.
//   -executeMethod ShapeCheck.Run    prints "SHAPE results N checks, M failures"
[InitializeOnLoad]
public static class ShapeCheck
{
    const string Key="Dungeon.ShapeCheck";
    static IEnumerator job;
    static int checks,fails;
    static ShapeCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        // The seed the Tour uses, whose second day holds the throne.
        SessionState.SetInt("Kista.Seed",212);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("SHAPE FAIL "+what);}else Debug.Log("SHAPE ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.EraseInt("Kista.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"SHAPE results {checks} checks, {fails} failures");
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
        for(int i=0;i<20;i++)yield return null;
        var run=RunManager.Instance;var w=KistaWorld.Live;
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        NightProwlers.Enabled=false;
        for(int night=0;night<2;night++){run.StayOvernightAtCaravan();yield return null;yield return null;w=KistaWorld.Live;}
        var p=w.plan;
        Debug.Log("SHAPE themes "+string.Join(", ",p.rooms.GroupBy(r=>r.theme).Select(g=>g.Key+" x"+g.Count()))+"   regions "+string.Join(", ",p.rooms.GroupBy(r=>r.region+"/"+r.module).Select(g=>g.Key+" x"+g.Count())));
        Debug.Log("SHAPE ways "+string.Join(", ",p.ways.GroupBy(x=>x.style).Select(g=>g.Key+" x"+g.Count())));
        Debug.Log("SHAPE rooms "+string.Join(" | ",p.rooms.Select(r=>$"{r.theme} {r.width:F0}x{r.length:F0}x{r.height:F0} yaw {r.yaw:F0} y {r.center.y:F1}")));
        Ok(p.rooms.Count>=15 && w.Unreachable==0,$"a three-day dungeon of {p.rooms.Count} rooms and {p.ways.Count} passages, all reachable");
        // Rooms: not one size, not one heading, not one level.
        int shapes=p.rooms.Select(r=>$"{r.width:F0}x{r.length:F0}x{r.height:F0}").Distinct().Count();
        Ok(shapes>=5 && p.rooms.Select(r=>r.theme).Distinct().Count()>=4,$"{shapes} different room sizes across {p.rooms.Select(r=>r.theme).Distinct().Count()} kinds of room");
        int offGrid=p.rooms.Count(r=>Mathf.Abs(Mathf.DeltaAngle(Mathf.Round(r.yaw/90)*90,r.yaw))>4);
        Ok(offGrid>=p.rooms.Count*.25f,$"{offGrid} of {p.rooms.Count} rooms sit off the square grid");
        float low=p.rooms.Min(r=>r.center.y),high=p.rooms.Max(r=>r.center.y);
        int levels=p.rooms.Select(r=>Mathf.Round(r.center.y/2)).Distinct().Count();
        Ok(high-low>=8 && levels>=4,$"rooms lie on {levels} levels over {high-low:F0} m of height");
        Ok(p.rooms.Select(r=>r.height).Distinct().Count()>=4 && p.rooms.Max(r=>r.height)-p.rooms.Min(r=>r.height)>=5,$"ceilings at {p.rooms.Select(r=>r.height).Distinct().Count()} heights from {p.rooms.Min(r=>r.height):F0} to {p.rooms.Max(r=>r.height):F0} m");
        // Passages: bends, slopes and stairs both ways, bridges.
        int bent=0,angled=0,up=0,down=0,sloped=0;float sharpest=0;
        foreach(var way in p.ways)
        {
            if(way.steps==null || way.steps.Length<2)continue;
            float turn=0;
            for(int i=2;i<way.steps.Length;i++)
            {
                var a=Vector3.ProjectOnPlane(way.steps[i-1]-way.steps[i-2],Vector3.up);var b=Vector3.ProjectOnPlane(way.steps[i]-way.steps[i-1],Vector3.up);
                if(a.sqrMagnitude>.01f && b.sqrMagnitude>.01f)turn+=Vector3.Angle(a,b);
            }
            if(turn>=20)bent++;
            sharpest=Mathf.Max(sharpest,turn);
            var run0=Vector3.ProjectOnPlane(way.steps[way.steps.Length-1]-way.steps[0],Vector3.up);
            float heading=Mathf.Atan2(run0.x,run0.z)*Mathf.Rad2Deg;
            if(Mathf.Abs(Mathf.DeltaAngle(Mathf.Round(heading/90)*90,heading))>8)angled++;
            float rise=way.steps[way.steps.Length-1].y-way.steps[0].y;
            if(rise>1)up++;else if(rise<-1)down++;
            if(Mathf.Abs(rise)>.4f)sloped++;
        }
        Ok(bent>=p.ways.Count*.25f,$"{bent} of {p.ways.Count} passages bend (the most winding turns {sharpest:F0} degrees in all)");
        Ok(angled>=p.ways.Count*.25f,$"{angled} passages run at an angle to the grid");
        Ok(up>=1 && down>=2 && sloped>=p.ways.Count*.3f,$"{sloped} passages change level: {down} descend and {up} climb from the way in");
        var styles=p.ways.Select(x=>x.style).Where(x=>!string.IsNullOrEmpty(x)).Distinct().ToArray();
        Ok(styles.Length>=3,$"{styles.Length} kinds of passage ({string.Join(", ",styles)})");
        // Built pieces: stairs to walk, overlooks to stand on.
        var parts=w.GetComponentsInChildren<Transform>();
        var kinds=parts.GroupBy(t=>new string(t.name.TakeWhile(c=>char.IsLetter(c) || c==' ').ToArray()).Trim()).Where(g=>g.Key.Length>2).OrderByDescending(g=>g.Count()).ToArray();
        Debug.Log("SHAPE parts "+string.Join(", ",kinds.Take(60).Select(g=>g.Key+" x"+g.Count())));
        // Overlooks: walkable ground at least 3 m above other walkable ground within the same room footprint.
        int overlooks=0,stacked=0;
        for(int i=0;i<w.Rooms.Length;i++)
        {
            var r=p.rooms[i];var floors=new System.Collections.Generic.List<float>();
            for(float x=-r.width*.4f;x<=r.width*.4f;x+=r.width*.2f)for(float z=-r.length*.4f;z<=r.length*.4f;z+=r.length*.2f)
                foreach(float y in new[]{-6f,-3f,0f,3f,6f,9f})
                    if(UnityEngine.AI.NavMesh.SamplePosition(w.Rooms[i].TransformPoint(x,y,z),out var hit,1.2f,UnityEngine.AI.NavMesh.AllAreas))
                    {
                        float fy=Mathf.Round(hit.position.y-w.Rooms[i].position.y);
                        if(!floors.Contains(fy))floors.Add(fy);
                    }
            if(floors.Count>=2 && floors.Max()-floors.Min()>=3){overlooks++;if(floors.Count>=3)stacked++;}
        }
        Ok(overlooks>=3,$"{overlooks} rooms have walkable ground on more than one storey (3 m or more apart); {stacked} have three or more levels");
        Ok(p.rooms.GroupBy(r=>r.region).Count()>=2 || p.rooms.GroupBy(r=>r.band).Count()>=2,$"the dungeon changes character with depth ({string.Join(", ",p.rooms.GroupBy(r=>r.band).OrderBy(g=>g.Key).Select(g=>"band "+g.Key+" x"+g.Count()))})");
        // Pictures of the two most winding passages, from each end, for a person to look at.
        var who=DungeonParty.Local<PlayerAttack>();
        float Wind(KistaPlan.Way x){float t=0;for(int i=2;i<x.steps.Length;i++)t+=Vector3.Angle(Vector3.ProjectOnPlane(x.steps[i-1]-x.steps[i-2],Vector3.up),Vector3.ProjectOnPlane(x.steps[i]-x.steps[i-1],Vector3.up));return t;}
        int shot=0;
        foreach(var way in p.ways.Where(x=>x.steps!=null && x.steps.Length>3).OrderByDescending(Wind).Take(2))
        {
            foreach(bool back in new[]{false,true})
            {
                var from=w.transform.TransformPoint(back?way.steps[way.steps.Length-1]:way.steps[0]);
                var to=w.transform.TransformPoint(way.steps[way.steps.Length/2]);
                var body=who.GetComponent<CharacterController>();
                // Held in place for a few frames: the body settles and the camera catches up.
                for(int i=0;i<14;i++)
                {
                    if(body)body.enabled=false;
                    who.transform.position=from+Vector3.up*.2f;
                    who.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(to-from,Vector3.up));
                    if(body)body.enabled=true;
                    Physics.SyncTransforms();
                    yield return null;
                }
                who.playerCamera.transform.rotation=Quaternion.LookRotation(to+Vector3.up*1.2f-who.playerCamera.transform.position);
                CombatLabCheck.Capture(who.playerCamera,"Hunt/Shape"+(shot++),who.transform.position+Vector3.up*1.5f,999,1);
                Debug.Log($"SHAPE shot {shot-1} {way.id} {way.style} winds {Wind(way):F0} degrees, rise {way.steps[way.steps.Length-1].y-way.steps[0].y:F1}");
            }
        }
    }
}
