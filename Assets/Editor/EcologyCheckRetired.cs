using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Pass 7: the first game's dungeon generator is retired (it could not be reached in play and had no NavMesh under it).
//   -executeMethod EcologyCheck.Retired
// What must hold now: no first-game enemy in the dungeon scene, nothing in the game's source that names the old path or
// its switch, the old switch does nothing, every destination that can be chosen is built from a kit, and a destination
// with no kit is refused out loud instead of falling back to anything.
public static partial class EcologyCheck
{
    public static void Retired()=>Begin("retired",Dungeon);
    static IEnumerator<object> RetiredRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        foreach(var _ in Wait(2))yield return null;
        var old=Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        Ok(KistaWorld.Live && old.Length==0,$"the dungeon scene holds none of the first game's enemies, active or put away ({old.Length}); the ruins stand ({(bool)KistaWorld.Live}, {(KistaWorld.Live?KistaWorld.Live.Rooms.Length:0)} rooms)");
        // The source the game is built from.
        string[] gone={"SpawnEnemy","PopulateEncounters","GenerateModuleGraph","BuildPropsAndTraps","Kista.Legacy","DungeonEnemyDirector","RebuildDungeonNavMesh"};
        var hits=new List<string>();
        foreach(string file in Directory.GetFiles(Path.Combine(Application.dataPath,"Scripts"),"*.cs",SearchOption.AllDirectories))
        {
            int n=0;
            foreach(string text in File.ReadAllLines(file))
            {
                n++;
                string code=text.TrimStart();
                if(code.StartsWith("//"))continue;
                foreach(string word in gone)if(code.Contains(word))hits.Add(Path.GetFileName(file)+":"+n+" "+word);
            }
        }
        var flags=BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
        var methods=typeof(DungeonGenerationDirector).GetMethods(flags).Select(m=>m.Name).Distinct().OrderBy(n=>n).ToArray();
        bool director=typeof(DungeonGenerationDirector).Assembly.GetType("DungeonEnemyDirector")!=null;
        Ok(hits.Count==0 && !director && !methods.Any(m=>gone.Contains(m)),
            $"nothing the game is built from names the old generator, its enemies or its switch ({hits.Count} lines of code: {string.Join(", ",hits.Take(6))}; DungeonEnemyDirector exists {director}); the generator keeps {methods.Length} methods: {string.Join(", ",methods)}");
        // The old switch does nothing now.
        var before=KistaWorld.Live;int seed=before.plan.seed;
        SessionState.SetBool("Kista.Legacy",true);
        DungeonGenerationDirector.RegenerateDungeon();
        foreach(var _ in Wait(1))yield return null;
        SessionState.EraseBool("Kista.Legacy");
        Ok(KistaWorld.Live && KistaWorld.Live!=before && Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==0,
            $"with the old batch switch set, building again gives the ruins as ever ({(KistaWorld.Live?KistaWorld.Live.Rooms.Length:0)} rooms, seed {(KistaWorld.Live?KistaWorld.Live.plan.seed:0)}; was seed {seed})");
        // Every destination a player can choose is built from a kit.
        var every=Resources.LoadAll<DestinationDefinition>("");
        var open=DestinationDefinition.Charted();
        var bare=every.Where(d=>!(d.biome && d.biome.kit!=null && d.biome.kit.Length>0)).ToArray();
        Ok(open.Length>0 && open.All(d=>d.biome && d.biome.kit!=null && d.biome.kit.Length>0) && !open.Intersect(bare).Any() && bare.All(d=>!d.Built && !d.Available(out _)),
            $"{open.Length} destinations are shown at the expedition table ({string.Join(", ",open.Select(d=>d.id))}) and each is built from a biome kit; {every.Length} exist in all, {bare.Length} without a kit ({string.Join(", ",bare.Select(d=>d.id))}): none of those is shown, none can be confirmed ({string.Join(", ",bare.Select(d=>{d.Available(out string why);return why;}).Distinct())}), and the -destination argument and a saved expedition both ask for a built one");
        // One with no kit, forced past the choice: refused out loud, nothing built, nothing thrown.
        var selected=typeof(DestinationDefinition).GetProperty("Selected",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
        var was=selected.GetValue(null);
        var hollow=ScriptableObject.CreateInstance<DestinationDefinition>();hollow.id="nowhere";hollow.name="nowhere";
        int errors=0,thrown=0;string said="";
        void Heard(string text,string trace,LogType kind){if(kind==LogType.Exception)thrown++;if(kind==LogType.Error){errors++;said=text;}}
        Application.logMessageReceived+=Heard;
        selected.SetValue(null,hollow);
        bool active=DestinationDefinition.Active==hollow;
        DungeonGenerationDirector.RegenerateDungeon();
        foreach(var _ in Wait(1))yield return null;
        Application.logMessageReceived-=Heard;
        bool built=KistaWorld.Live;var root=GameObject.Find("__GeneratedDungeon");
        int enemies=Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
        selected.SetValue(null,was);
        Object.DestroyImmediate(hollow);
        Ok(!active || (!built && !root && enemies==0 && thrown==0 && errors==1 && said.Contains("No dungeon can be built")),
            active?$"a destination with no kit, forced past the choice, is refused: '{said}' ({errors} error, {thrown} exceptions), no dungeon ({built}), no root left ({(bool)root}), no old enemies ({enemies})"
                  :"a destination with no kit cannot even be made the active one (the accepted contract or the default takes its place)");
        DungeonGenerationDirector.RegenerateDungeon();
        foreach(var _ in Wait(1))yield return null;
        Ok(KistaWorld.Live,$"and with the choice put back the ruins are built again ({(KistaWorld.Live?KistaWorld.Live.Rooms.Length:0)} rooms)");
    }
}
