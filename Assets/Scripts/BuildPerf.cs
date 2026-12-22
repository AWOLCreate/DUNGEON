using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// Phase X sections 176-182: "Dungeon.exe -perf <folder>" (development builds) measures the standalone game solo:
// frame times (average, median, 99th percentile, worst, share of frames over 16.7 ms), generation and scene-load time,
// memory and garbage collection, in the camp, a Kista tour, a crowd of physical loot, a Hollowdeep tour with heavy
// tremors, and repeated dungeon loads for memory growth. Writes Perf.txt; measures, never asserts a target was met.
public sealed class BuildPerf : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(!Debug.isDebugBuild || Application.isEditor)return;
        var args=Environment.GetCommandLineArgs();
        int at=Array.IndexOf(args,"-perf");
        if(at<0 || at+1>=args.Length)return;
        var o=new GameObject("Build perf");DontDestroyOnLoad(o);
        var perf=o.AddComponent<BuildPerf>();perf.folder=args[at+1];
        // "-soak N": instead of the tour, N minutes of scripted play round camp, Kista and Hollowdeep, memory sampled each cycle.
        int soak=Array.IndexOf(args,"-soak");
        if(soak>=0 && soak+1<args.Length && float.TryParse(args[soak+1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var minutes))perf.soakMinutes=minutes;
    }
    string folder;int errors;float soakMinutes;
    readonly List<string> report=new();
    void OnEnable()=>Application.logMessageReceived+=Heard;
    void OnDisable()=>Application.logMessageReceived-=Heard;
    void Heard(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)errors++;}
    void Line(string s){report.Add(s);Debug.Log("PERF "+s);}
    static string Mb(long b)=>$"{b/1048576f:0} MB";
    IEnumerator Sample(string name,float seconds,Action each=null)
    {
        var times=new List<float>();
        int gc0=GC.CollectionCount(0);long alloc0=Profiler.GetMonoUsedSizeLong();
        float end=Time.realtimeSinceStartup+seconds;
        yield return null;
        // Wall-clock time between frames (Unity's delta can be clamped).
        double last=Time.realtimeSinceStartupAsDouble;
        int focused=0;
        while(Time.realtimeSinceStartup<end){each?.Invoke();yield return null;if(Application.isFocused)focused++;double now=Time.realtimeSinceStartupAsDouble;times.Add((float)((now-last)*1000));last=now;}
        times.Sort();
        float avg=times.Average(),med=times[times.Count/2],p99=times[Mathf.Min(times.Count-1,(int)(times.Count*.99f))],worst=times[^1];
        float over=times.Count(t=>t>16.7f)/(float)times.Count;
        Line($"{name,-34} {1000/avg,6:0} fps avg   median {med,5:0.0} ms   99th {p99,5:0.0} ms   worst {worst,6:0.0} ms   over 16.7 ms {over,5:P0}   GCs {GC.CollectionCount(0)-gc0,3}   heap {Mb(Profiler.GetMonoUsedSizeLong())} ({(Profiler.GetMonoUsedSizeLong()-alloc0)/1048576f:+0.0;-0.0} MB)   frames {times.Count}, focused {focused*100f/Mathf.Max(1,times.Count):0}%");
    }
    IEnumerator Load(string scene,string label)
    {
        float t0=Time.realtimeSinceStartup;
        var old=KistaWorld.Live;
        SceneManager.LoadScene(scene);
        yield return null;
        while(old && KistaWorld.Live==old && Time.realtimeSinceStartup<t0+10)yield return null;
        float limit=t0+90;
        while((SceneManager.GetActiveScene().name!=scene || !DungeonParty.Local<PlayerAttack>() || scene=="DungeonScene" && (!KistaWorld.Live || KistaWorld.Live.Rooms.Length==0)) && Time.realtimeSinceStartup<limit)yield return null;
        Line($"{label,-34} ready in {Time.realtimeSinceStartup-t0:0.00} s"+(scene=="DungeonScene" && KistaWorld.Live?$"   {KistaWorld.Live.Rooms.Length} rooms, {MonsterBrain.Living.Count} creatures, {Breakable.All.Count} props":""));
        yield return new WaitForSecondsRealtime(2);
    }
    IEnumerator Tour(string name,float seconds)
    {
        var w=KistaWorld.Live;var me=DungeonParty.Local<PlayerAttack>();
        int i=0;float next=0;
        yield return Sample(name,seconds,()=>
        {
            if(!w || !me || Time.realtimeSinceStartup<next)return;
            next=Time.realtimeSinceStartup+.75f;
            var room=w.Rooms[++i%w.Rooms.Length];
            var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=room.position+Vector3.up*.1f;cc.enabled=true;
        });
    }
    // Long-session soak: scripted play for soakMinutes. Each cycle: camp, then Kista, then Hollowdeep, each toured room by
    // room for 60 s while the player swings at any creature in reach (health kept topped up, so the run never ends in a death).
    // Every cycle writes load times, frame rate, collections and memory, so growth over the session shows.
    IEnumerator Soak()
    {
        // A fresh profile is a first campaign on Novice, whose grace empties most dens; the soak wants the creatures.
        NoviceGrace.Enabled=false;
        Line($"Soak: {soakMinutes:0} minutes of scripted play");
        float until=Time.realtimeSinceStartup+soakMinutes*60;
        long first=0;long firstMono=0;int cycle=0;
        while(Time.realtimeSinceStartup<until)
        {
            cycle++;
            yield return Load("CampScene",$"cycle {cycle}: camp");
            yield return Sample($"cycle {cycle}: camp, standing",5);
            foreach(var place in new[]{"kista","hollowdeep",CathedralPlan.Id})
            {
                if(Time.realtimeSinceStartup>=until)break;
                var where=DestinationDefinition.All().FirstOrDefault(d=>d.id==place);
                if(!where || !where.Built)continue;
                DestinationDefinition.Selected=where;
                yield return Load("DungeonScene",$"cycle {cycle}: {place}");
                yield return Play($"cycle {cycle}: {place}, playing",60);
            }
            Resources.UnloadUnusedAssets();GC.Collect();
            yield return new WaitForSecondsRealtime(1);
            long now=Profiler.GetTotalAllocatedMemoryLong(),mono=Profiler.GetMonoUsedSizeLong();
            if(cycle==1){first=now;firstMono=mono;}
            Growth(cycle==1);
            Line($"cycle {cycle} memory after collection: allocated {Mb(now)} ({(now-first)/1048576f:+0;-0;0} MB since cycle 1), managed {Mb(mono)} ({(mono-firstMono)/1048576f:+0;-0;0} MB), objects {FindObjectsByType<GameObject>(FindObjectsSortMode.None).Length}, audio sources {FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length}, problems logged so far {errors}");
        }
        Line($"Soak done: {cycle} cycles. Problems logged: {errors}");
        File.WriteAllLines(Path.Combine(folder,"Soak.txt"),report);
        Debug.Log("PERF done");
        Application.Quit(0);
    }
    // Every static collection in the game's own code, counted each cycle: the ones that keep growing are where a long
    // session's managed memory goes.
    readonly Dictionary<System.Reflection.FieldInfo,int> baseline=new();
    void Growth(bool first)
    {
        const System.Reflection.BindingFlags any=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
        var grew=new List<(string name,int was,int now)>();
        foreach(var type in typeof(BuildPerf).Assembly.GetTypes())
        {
            if(type.ContainsGenericParameters)continue;
            foreach(var field in type.GetFields(any))
            {
                if(field.IsLiteral || !typeof(System.Collections.ICollection).IsAssignableFrom(field.FieldType))continue;
                int count;try{count=field.GetValue(null) is System.Collections.ICollection c?c.Count:0;}catch{continue;}
                if(first || !baseline.ContainsKey(field)){baseline[field]=count;continue;}
                if(count>baseline[field])grew.Add((type.Name+"."+field.Name,baseline[field],count));
            }
        }
        if(!first)Line("  growing since cycle 1: "+(grew.Count==0?"none":string.Join(", ",grew.OrderByDescending(g=>g.now-g.was).Take(8).Select(g=>$"{g.name} {g.was} to {g.now}"))));
    }
    IEnumerator Play(string name,float seconds)
    {
        var w=KistaWorld.Live;var me=DungeonParty.Local<PlayerAttack>();
        var life=me?me.GetComponent<Health>():null;var fighter=me?me.GetComponent<CombatController>():null;
        int i=0;float next=0;
        yield return Sample(name,seconds,()=>
        {
            if(!w || !me)return;
            if(life && life.CurrentHealth<life.maxHealth*.6f)life.RestoreFullHealth();
            var foe=MonsterBrain.Living.Where(m=>m && m.Life && !m.Life.IsDead).OrderBy(m=>(m.transform.position-me.transform.position).sqrMagnitude).FirstOrDefault();
            if(foe && (foe.transform.position-me.transform.position).sqrMagnitude<9)
            {
                var to=Vector3.ProjectOnPlane(foe.transform.position-me.transform.position,Vector3.up);
                if(to.sqrMagnitude>.01f)me.transform.rotation=Quaternion.LookRotation(to);
                if(fighter && fighter.Attack==null)fighter.Request(false);
                return;
            }
            if(Time.realtimeSinceStartup<next)return;
            next=Time.realtimeSinceStartup+3;
            var room=w.Rooms[++i%w.Rooms.Length];
            var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=room.position+Vector3.up*.1f;cc.enabled=true;
        });
    }
    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        // A standalone player pauses while its window is in the background; the measurement must not.
        Application.runInBackground=true;
        Line($"Build {Application.version} (development build: profiler hooks on), Unity {Application.unityVersion}");
        Line($"Machine: {SystemInfo.processorType} ({SystemInfo.processorCount} threads), {SystemInfo.systemMemorySize} MB RAM, {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB), {SystemInfo.operatingSystem}");
        Line($"Screen {Screen.width}x{Screen.height} {Screen.fullScreenMode}, vsync {QualitySettings.vSyncCount}, frame limit {Application.targetFrameRate}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, render scale {GameSettings.RenderScale:P0}, shadows {GameSettings.ShadowNames[GameSettings.Shadows]}");
        QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
        Line("Measured with vertical sync off and no frame limit.");
        if(soakMinutes>0){yield return Soak();yield break;}
        yield return Load("CampScene","Camp");
        yield return Sample("Camp, standing",8);
        yield return Load("GuildScene","Guild");
        yield return Sample("Guild, standing",8);
        DestinationDefinition.Selected=DestinationDefinition.All().FirstOrDefault(d=>d.id=="kista");
        yield return Load("DungeonScene","Kista dungeon generated");
        yield return Sample("Kista, standing at the entrance",6);
        yield return Tour("Kista, touring every room",20);
        // A crowd of physical loot round the player.
        var item=Resources.LoadAll<ItemDefinition>("").FirstOrDefault(d=>d.worldPrefab && d.weight<=3);
        var me=DungeonParty.Local<PlayerAttack>();
        var spawned=new List<GameObject>();
        if(item && me)for(int k=0;k<200;k++){var at=me.transform.position+Quaternion.Euler(0,k*137.5f,0)*Vector3.forward*(1+k*.03f)+Vector3.up*(1+k%5*.4f);var g=Instantiate(item.worldPrefab,at,UnityEngine.Random.rotation);g.GetComponent<LootItem>()?.SetData(item.Create());spawned.Add(g);}
        yield return Sample($"Kista, {spawned.Count} physical loot objects",8);
        foreach(var g in spawned)if(g)Destroy(g);
        DestinationDefinition.Selected=DestinationDefinition.All().FirstOrDefault(d=>d.id=="hollowdeep");
        yield return Load("DungeonScene","Hollowdeep mines generated");
        yield return Tour("Hollowdeep, touring every hall",20);
        float pulse=0;
        yield return Sample("Hollowdeep, heavy tremors every 2 s",8,()=>{if(Time.realtimeSinceStartup>pulse){pulse=Time.realtimeSinceStartup+2;var p=DungeonParty.Local<PlayerAttack>();if(p)Tremor.Emit(p.transform.position,3,p.transform);}});
        // The Drowned Cathedral, once it is charted: with its basins empty, and with every one of them full.
        var sea=DestinationDefinition.All().FirstOrDefault(d=>d.id==CathedralPlan.Id);
        if(sea && sea.Built)
        {
            DestinationDefinition.Selected=sea;
            yield return Load("DungeonScene","Drowned Cathedral generated");
            CathedralTide.Force=0;yield return Tour("Drowned Cathedral at the ebb, touring every hall",20);
            CathedralTide.Force=1;yield return Tour("Drowned Cathedral at the flood, touring every hall",20);
            CathedralTide.Force=-1;
        }
        // Long-session stability: repeated generation and scene changes.
        long start=Profiler.GetTotalAllocatedMemoryLong();
        for(int k=0;k<4;k++)
        {
            yield return Load("CampScene","  repeat "+(k+1)+": camp");
            DestinationDefinition.Selected=DestinationDefinition.All().FirstOrDefault(d=>d.id==(k%2==0?"kista":"hollowdeep"));
            yield return Load("DungeonScene","  repeat "+(k+1)+": "+(k%2==0?"Kista":"Hollowdeep"));
        }
        Resources.UnloadUnusedAssets();GC.Collect();
        yield return new WaitForSecondsRealtime(1);
        Line($"Memory after 8 more scene loads: allocated {Mb(Profiler.GetTotalAllocatedMemoryLong())} (was {Mb(start)}), reserved {Mb(Profiler.GetTotalReservedMemoryLong())}, audio sources {FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length}");
        Line($"Errors and exceptions logged: {errors}");
        Line("Not measured here: both cinematic bosses, large creature fights, two- and four-player sessions, network bandwidth.");
        File.WriteAllLines(Path.Combine(folder,"Perf.txt"),report);
        Debug.Log("PERF done");
        Application.Quit(0);
    }
}
