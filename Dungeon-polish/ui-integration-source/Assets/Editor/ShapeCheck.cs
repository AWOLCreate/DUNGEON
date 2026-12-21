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
        var args=Environment.GetCommandLineArgs();int given=Array.IndexOf(args,"-shapeSeed");
        SessionState.SetInt("Kista.Seed",given>=0 && given+1<args.Length?int.Parse(args[given+1]):212);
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
    // Many seeds, plans only (no world is built): every layout must be valid, and runs must differ from each other.
    //   -executeMethod ShapeCheck.Seeds    prints "SEEDS results N checks, M failures"
    public static void Seeds()
    {
        checks=fails=0;
        void Say(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("SEEDS FAIL "+what);}else Debug.Log("SEEDS ok "+what);}
        var profile=Resources.Load<GenerationProfile>("Kista/Strata");
        int total=300,thrown=0,invalid=0,turned=0,rooms=0,curved=0,ways=0,forced=0,forcedMet=0,natural=0,loops=0,wings=0,rejected=0,unstable=0;
        string firstFault=null;
        var shapes=new System.Collections.Generic.HashSet<string>();
        var bearings=new System.Collections.Generic.List<float>();
        float widest=0;
        var types=new System.Collections.Generic.Dictionary<string,int>();int typed=0,perDungeon=0,storeys=0,levels=0;var held=new System.Collections.Generic.Dictionary<int,System.Collections.Generic.HashSet<string>>();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int seed=0;seed<total;seed++)
        {
            var p=new KistaPlan(seed,"kista");var twin=new KistaPlan(seed,"kista"){expedition=p.expedition};
            int force=seed<240?-1:1+seed%3;
            try
            {
                for(int day=1;day<=3;day++)
                {
                    var before=p.rooms.Select(r=>(r.center,r.yaw)).ToArray();
                    p.Extend(profile,force);twin.Extend(profile,force);
                    for(int i=0;i<before.Length;i++)if(p.rooms[i].center!=before[i].center || p.rooms[i].yaw!=before[i].yaw)unstable++;
                    if(!p.ValidLayout(out var fault)){invalid++;firstFault??=$"seed {seed} day {day}: {fault}";break;}
                }
                if(JsonUtility.ToJson(p)!=JsonUtility.ToJson(twin))unstable++;
            }
            catch(Exception e){thrown++;firstFault??=$"seed {seed}: {e.Message}";continue;}
            rooms+=p.rooms.Count;ways+=p.ways.Count;rejected+=p.rejected;
            turned+=p.rooms.Count(r=>Mathf.Abs(Mathf.DeltaAngle(Mathf.Round(r.yaw/90)*90,r.yaw))>4);
            curved+=p.ways.Count(w=>w.style=="Bend" || Bends(w)>12);
            wings+=p.rooms.Count(r=>r.theme=="Treasury");
            if(p.ways.Count>=p.rooms.Count)loops++;
            if(force>0){forced++;if(p.boss>=0)forcedMet++;}else if(p.boss>=0)natural++;
            // The outline of the first eight rooms, to the nearest 4 m and 15 degrees: two runs alike here would feel alike.
            shapes.Add(string.Join(";",p.rooms.Take(8).Select(r=>$"{Mathf.Round(r.center.x/4)},{Mathf.Round(r.center.z/4)},{Mathf.Round(r.yaw/15)}")));
            var end=p.rooms[p.last].center;bearings.Add(Mathf.Atan2(end.x,end.z)*Mathf.Rad2Deg);
            widest=Mathf.Max(widest,p.rooms.Max(r=>Mathf.Abs(r.center.x)));
            foreach(var r in p.rooms)if(!string.IsNullOrEmpty(r.form)){typed++;types[r.form]=types.TryGetValue(r.form,out int had)?had+1:1;}
            perDungeon+=p.rooms.Select(r=>r.form).Where(f=>!string.IsNullOrEmpty(f)).Distinct().Count();
            if(force<0)held[seed]=new System.Collections.Generic.HashSet<string>(p.rooms.Select(r=>r.form).Where(f=>!string.IsNullOrEmpty(f)));
            storeys+=p.rooms.Count(r=>KistaRooms.Of(r.form) is {} k && (k.plan=="Deck" || k.plan=="Twin" || k.plan=="Undercroft"));
            levels+=p.rooms.Count(r=>KistaRooms.Of(r.form) is {} k && (k.pit>0 || k.rise>0 || k.plan=="Terrace" || k.plan=="Corners"));
        }
        int made=total-thrown;
        Say(thrown==0,$"{total} seeds over three days build without an error ({thrown} threw{(firstFault!=null?"; first: "+firstFault:"")})");
        Say(invalid==0,$"every layout passes validation ({invalid} invalid)");
        Say(unstable==0,$"a new day never moves an earlier room and the same seed gives the same dungeon ({unstable} differences)");
        Say(turned>=rooms*.6f,$"{turned} of {rooms} rooms stand at their own angle, off the square grid");
        Say(curved>=ways*.6f,$"{curved} of {ways} passages curve");
        Say(shapes.Count>=made*.98f,$"{shapes.Count} different outlines among {made} dungeons");
        float spread=bearings.Count>0?bearings.Max()-bearings.Min():0;
        Say(spread>=90,$"the deepest room lies anywhere across {spread:F0} degrees of bearing from the gate (widest dungeon reaches {widest:F0} m to one side)");
        Say(forced==0 || forcedMet>=forced*.9f,$"a forced throne finds room in {forcedMet} of {forced} dungeons");
        Say(natural>=20,$"{natural} of 240 unforced dungeons hold the throne by day 3");
        Say(loops>=made*.2f,$"{loops} of {made} dungeons hold a loop; {wings} treasuries; {rejected} placements rejected; {timer.ElapsedMilliseconds} ms");
        var common=types.OrderByDescending(t=>t.Value).First();var rare=types.OrderBy(t=>t.Value).First();
        var missing=KistaRooms.All.Where(k=>!types.ContainsKey(k.name)).Select(k=>k.name).ToList();
        Debug.Log("SEEDS types "+string.Join(", ",types.OrderByDescending(t=>t.Value).Select(t=>t.Key+" "+t.Value)));
        Say(KistaRooms.All.Length==40 && KistaRooms.All.Select(k=>k.plan+"+"+k.dress).Distinct().Count()==40,$"the catalogue holds {KistaRooms.All.Length} room types, no two with the same floor plan and furniture");
        Say(missing.Count==0,$"all {KistaRooms.All.Length} types turn up across {made} dungeons ({(missing.Count>0?"missing: "+string.Join(", ",missing):"rarest: "+rare.Key+" in "+rare.Value+" rooms")})");
        Say(common.Value<=typed*.08f,$"no type dominates: the commonest ({common.Key}) is {100f*common.Value/typed:F1}% of {typed} rooms");
        Say(perDungeon>=made*12,$"a three-day dungeon holds {(float)perDungeon/made:F1} different room types on average");
        Say(storeys>=made*3 && levels>=made*4,$"a three-day dungeon holds {(float)storeys/made:F1} rooms with a second storey (balconies, galleries) and {(float)levels/made:F1} with a sunken or raised floor on average");
        // A handful of seeds that between them show every type, for photographing (ShapeCheck.Run -shapeSeed N).
        var want=new System.Collections.Generic.HashSet<string>(KistaRooms.All.Select(k=>k.name));var cover=new System.Collections.Generic.List<int>();
        while(want.Count>0 && held.Count>0)
        {
            var best=held.OrderByDescending(h=>h.Value.Count(want.Contains)).First();
            if(!best.Value.Any(want.Contains))break;
            cover.Add(best.Key);want.ExceptWith(best.Value);held.Remove(best.Key);
        }
        Debug.Log("SEEDS cover "+string.Join(" ",cover));
        Maps(profile);
        Debug.Log($"SEEDS results {checks} checks, {fails} failures");
        if(Application.isBatchMode)EditorApplication.Exit(fails>0?1:0);
    }
    static float Bends(KistaPlan.Way x){float t=0;for(int i=2;i<x.steps.Length;i++)t+=Vector3.Angle(Vector3.ProjectOnPlane(x.steps[i-1]-x.steps[i-2],Vector3.up),Vector3.ProjectOnPlane(x.steps[i]-x.steps[i-1],Vector3.up));return t;}
    // Prints one seed's plan, for diagnosis:  -executeMethod ShapeCheck.Probe -shapeSeed N [-shapeWay pN]
    public static void Probe()
    {
        var args=Environment.GetCommandLineArgs();
        int seed=int.Parse(args[Array.IndexOf(args,"-shapeSeed")+1]);
        int wi=Array.IndexOf(args,"-shapeWay");string only=wi>=0?args[wi+1]:null;
        var p=new KistaPlan(seed,"kista");
        var profile=Resources.Load<GenerationProfile>("Kista/Strata");
        for(int day=1;day<=3;day++)
        {
            p.Extend(profile,-1);
            Debug.Log($"PROBE day {day}: {p.rooms.Count} rooms, {p.ways.Count} ways");
        }
        for(int i=0;i<p.rooms.Count;i++){var r=p.rooms[i];Debug.Log($"PROBE room {i} {r.id} {r.theme} day {r.day} at {r.center} {r.width}x{r.length} yaw {r.yaw:F1} form {r.form} flank {r.flank} h {r.height}");}
        foreach(var w in p.ways)
        {
            if(only!=null && w.id!=only)continue;
            var a=Array.Find(p.rooms[w.a].ports,x=>x.link==w.id);var b=Array.Find(p.rooms[w.b].ports,x=>x.link==w.id);
            Debug.Log($"PROBE way {w.id} {w.style} {w.a}->{w.b} port yaws {a.yaw:F0} {b.yaw:F0} bends {Bends(w):F0}: "+string.Join(" ",w.steps.Select(s=>$"({s.x:F1},{s.y:F1},{s.z:F1})")));
        }
        EditorApplication.Exit(0);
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
        Ok(overlooks>=2,$"{overlooks} rooms have walkable ground on more than one storey (3 m or more apart); {stacked} have three or more levels");
        Ok(p.rooms.GroupBy(r=>r.region).Count()>=2 || p.rooms.GroupBy(r=>r.band).Count()>=2,$"the dungeon changes character with depth ({string.Join(", ",p.rooms.GroupBy(r=>r.band).OrderBy(g=>g.Key).Select(g=>"band "+g.Key+" x"+g.Count()))})");
        // Rooms differ inside: balconies, sunken floors and rough rock chambers among the plain halls.
        var inside=p.rooms.GroupBy(r=>string.IsNullOrEmpty(r.form)?"plain":r.form).ToDictionary(g=>g.Key,g=>g.Count());
        Ok(inside.Count>=8,$"rooms take {inside.Count} forms inside ({string.Join(", ",inside.OrderBy(k=>k.Key).Select(k=>k.Value+" "+k.Key))})");
        // Every balcony can be walked up to and every pit walked down into, from the room's own door.
        int decks=0,decksReached=0,pits=0,pitsReached=0;
        bool Walk(Vector3 from,Vector3 to)
        {
            var path=new UnityEngine.AI.NavMeshPath();
            return UnityEngine.AI.NavMesh.SamplePosition(from,out var a,1.2f,UnityEngine.AI.NavMesh.AllAreas) && UnityEngine.AI.NavMesh.SamplePosition(to,out var b,.6f,UnityEngine.AI.NavMesh.AllAreas) &&
                UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,UnityEngine.AI.NavMesh.AllAreas,path) && path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;
        }
        for(int i=0;i<p.rooms.Count;i++)
        {
            var r=p.rooms[i];var room=w.Rooms[i];
            var door=room.TransformPoint(new Vector3(0,.1f,-r.length*.5f+1.2f));
            var kind=KistaRooms.Of(r.form);
            if(KistaRooms.Decked(kind))
            {
                decks++;
                int flankSide=r.flank==3?-1:1;
                var deck=kind.plan=="Terrace"?room.TransformPoint(new Vector3(flankSide*(r.width*.5f-1.5f),KistaRooms.Terrace+.1f,-2.4f)):room.TransformPoint(new Vector3(flankSide*(r.width*.5f-1.8f),KistaWorld.DeckHeight(r.height)+.1f,-r.length*.5f+4));
                if(Walk(door,deck) && Walk(deck,door))decksReached++;else Debug.LogWarning($"SHAPE deck of {r.id} {r.form} {r.width}x{r.length} cannot be walked to");
            }
            if(kind!=null && kind.rise-kind.pit!=0)
            {
                pits++;
                var pit=room.TransformPoint(new Vector3(0,kind.rise-kind.pit+.1f,0));
                if(Walk(door,pit) && Walk(pit,door))pitsReached++;else Debug.LogWarning($"SHAPE heart of {r.id} {r.form} {r.width}x{r.length} cannot be walked to");
            }
        }
        Ok(decksReached==decks && pitsReached==pits,$"{decksReached} of {decks} balconies and terraces and {pitsReached} of {pits} sunken or raised floors can be walked to and back from the room's door");
        foreach(var form in p.rooms.Select(r=>r.form).Where(f=>!string.IsNullOrEmpty(f)).Distinct().ToList())
        {
            int at=p.rooms.FindIndex(r=>r.form==form);
            var r=p.rooms[at];var room=w.Rooms[at];
            Snap("Type "+form+" A",room.TransformPoint(new Vector3(0,3.4f,-r.length*.5f+1.3f)),room.TransformPoint(new Vector3(r.width*.3f,KistaRooms.Of(form).pit>0?-1:1.2f,r.length*.4f)),82);
            Snap("Type "+form+" B",room.TransformPoint(new Vector3(0,3.4f,r.length*.5f-1.3f)),room.TransformPoint(new Vector3(-r.width*.3f,KistaRooms.Of(form).pit>0?-1:1.2f,-r.length*.4f)),82);
        }
        // Pictures for a person to look at: along the two most winding passages from a quarter and from three quarters
        // of the way, and the dungeon from above.
        int shot=0;
        foreach(var way in p.ways.Where(x=>x.steps!=null && x.steps.Length>5).OrderByDescending(Bends).Take(3))
        {
            int n=way.steps.Length;
            foreach(bool back in new[]{false,true})
            {
                int at=back?n-2:1,toward=back?Mathf.Max(0,n-2-n/2):Mathf.Min(n-1,1+n/2);
                Snap("Passage"+(shot++),w.transform.TransformPoint(way.steps[at])+Vector3.up*1.7f,w.transform.TransformPoint(way.steps[toward])+Vector3.up*1.5f,74);
                Debug.Log($"SHAPE shot {shot-1} {way.id} {way.style} winds {Bends(way):F0} degrees, rise {way.steps[n-1].y-way.steps[0].y:F1}");
            }
        }
        var whole=Box(w.gameObject);
        Snap("Above",whole.center+Vector3.up*(whole.extents.magnitude*1.5f)-Vector3.forward*.01f,whole.center,60);
        yield return null;
    }
    static void Snap(string name,Vector3 from,Vector3 to,float fov)
    {
        // The world hides what is far from the player and puts out distant fires; a photograph needs them back.
        foreach(var r in KistaWorld.Live.GetComponentsInChildren<Renderer>())r.forceRenderingOff=false;
        foreach(var lamp in KistaWorld.Live.GetComponentsInChildren<Light>(true))lamp.enabled=(lamp.transform.position-from).sqrMagnitude<45*45;
        var cam=new GameObject("Shape camera").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=fov;cam.nearClipPlane=.1f;cam.farClipPlane=1500;
        cam.transform.position=from;cam.transform.rotation=Quaternion.LookRotation(to-from,Mathf.Abs(Vector3.Dot((to-from).normalized,Vector3.up))>.99f?Vector3.forward:Vector3.up);
        var target=RenderTexture.GetTemporary(960,640,24);var last=RenderTexture.active;
        cam.targetTexture=target;cam.Render();RenderTexture.active=target;
        var tex=new Texture2D(960,640,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,960,640),0,0);tex.Apply();
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);
        var dir=System.IO.Path.Combine(Application.dataPath,"../Logs/Shape");
        System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+".png"),tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.Destroy(cam.gameObject);
    }
    // Plans of six dungeons side by side, drawn from the plan itself: rooms as their true rectangles, passages as their paths.
    static void Maps(GenerationProfile profile)
    {
        const int cell=420;
        var sheet=new Texture2D(cell*3,cell*2,TextureFormat.RGB24,false);
        var px=new Color32[cell*3*cell*2];
        for(int i=0;i<px.Length;i++)px[i]=new Color32(18,17,16,255);
        for(int m=0;m<6;m++)
        {
            var p=new KistaPlan(11+m*37,"kista");
            for(int day=0;day<3;day++)p.Extend(profile,-1);
            float minX=p.rooms.Min(r=>r.center.x)-40,maxX=p.rooms.Max(r=>r.center.x)+40,minZ=p.rooms.Min(r=>r.center.z)-40,maxZ=p.rooms.Max(r=>r.center.z)+40;
            float span=Mathf.Max(maxX-minX,maxZ-minZ),scale=(cell-16)/span;
            float cx=(minX+maxX)*.5f,cz=(minZ+maxZ)*.5f;
            int ox=m%3*cell,oy=(1-m/3)*cell;
            void Dot(float x,float z,Color32 c)
            {
                int u=Mathf.RoundToInt(cell*.5f+(x-cx)*scale),v=Mathf.RoundToInt(cell*.5f+(z-cz)*scale);
                if(u<1 || v<1 || u>=cell-1 || v>=cell-1)return;
                px[(oy+v)*cell*3+ox+u]=c;
            }
            float step=.45f/scale;
            foreach(var way in p.ways)
                for(int i=1;i<way.steps.Length;i++)
                {
                    var a=way.steps[i-1];var b=way.steps[i];
                    var flat=new Vector3(b.x-a.x,0,b.z-a.z);var side=Vector3.Cross(Vector3.up,flat.normalized);
                    for(float t=0;t<=1;t+=step/Mathf.Max(.1f,flat.magnitude))
                        for(float s=-3.2f;s<=3.2f;s+=step)
                        {var q=Vector3.Lerp(a,b,t)+side*s;Dot(q.x,q.z,way.style=="Bridge"?new Color32(120,150,170,255):way.azure?new Color32(70,110,200,255):new Color32(120,104,84,255));}
                }
            foreach(var r in p.rooms)
            {
                var c=r.theme=="Gate"?new Color32(90,170,90,255):r.theme=="Throne"?new Color32(60,100,220,255):r.theme=="Vigil"?new Color32(80,120,200,255):
                    r.theme=="Treasury"?new Color32(214,170,70,255):new Color32(200,188,160,255);
                for(float x=-r.width*.5f;x<=r.width*.5f;x+=step)
                    for(float z=-r.length*.5f;z<=r.length*.5f;z+=step)
                    {
                        bool edge=Mathf.Abs(x)>r.width*.5f-1 || Mathf.Abs(z)>r.length*.5f-1;
                        var q=r.Local(x,0,z);Dot(q.x,q.z,edge?new Color32(60,52,44,255):c);
                    }
            }
        }
        sheet.SetPixels32(px);sheet.Apply();
        var dir=System.IO.Path.Combine(Application.dataPath,"../Logs/Shape");
        System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,"Maps.png"),sheet.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(sheet);
    }
}
