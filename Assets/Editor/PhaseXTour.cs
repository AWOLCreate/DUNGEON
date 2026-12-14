using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Play Mode look at the Hollowdeep kit through the shared generator. Test only: it builds from a throwaway copy of the
// destination that borrows Kista's residents, spoils and boss, and never charts Hollowdeep or writes an asset.
[InitializeOnLoad]
public static class PhaseXTour
{
    const string Key="PhaseX.tour";
    static int waited,errors,count;
    static PhaseXTour(){EditorApplication.update+=Tick;}
    public static void Hollow()
    {
        SessionState.SetString(Key,"hollow");
        SessionState.SetInt("Kista.Seed",7);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Tick()
    {
        if(SessionState.GetString(Key,"")!="hollow" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(!KistaWorld.Live){if(++waited>900){Debug.Log("X FAIL no world after 900 frames");Finish(1);}return;}
        SessionState.SetString(Key,"");
        try{Run();}
        catch(System.Exception e){Debug.Log("X FAIL exception "+e);errors++;}
        Debug.Log($"X results {count} checks, {errors} failures");
        Finish(errors>0?1:0);
    }
    static void Finish(int code){SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");EditorApplication.Exit(code);}
    static void Run()
    {
        var live=KistaWorld.Live;
        var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        var kista=Resources.Load<DestinationDefinition>("Kista/Ruins");
        var mines=Resources.Load<DestinationDefinition>("World/Hollowdeep");
        var probe=Object.Instantiate(mines);
        var biome=probe.biome=Object.Instantiate(mines.biome);
        biome.residents=kista.biome.residents;biome.spoils=kista.biome.spoils;biome.boss=kista.biome.boss;
        Ok(biome.kit.Length>=19 && biome.generation,"the probe has the Hollowdeep kit and profile");
        var world=KistaWorld.Create(root,at,probe);
        Ok(world.plan.rooms.Count>=9,$"day 1 builds from the Hollowdeep kit ({world.plan.rooms.Count} rooms)");
        Ok(world.Unreachable==0,$"day 1: every room is reachable on the NavMesh ({world.Unreachable} unreachable)");
        Ok(world.plan.rooms.All(r=>!string.IsNullOrEmpty(r.module)),"every built room carries its module");
        Shot(world,"Engine1-Adit",world.plan.rooms[0].center+new Vector3(-5,2.2f,-7),world.plan.rooms[0].center+new Vector3(1,2.6f,4));
        var way=world.plan.ways[0];
        Shot(world,"Engine2-Passage",way.steps[0]+new Vector3(0,1.7f,-3),way.steps[^1]+Vector3.up*1.5f);
        var third=world.plan.rooms[Mathf.Min(3,world.plan.rooms.Count-1)];
        Shot(world,"Engine3-"+third.module,third.center+new Vector3(-6,3,-8),third.center+new Vector3(2,2,4));
        bool grew=world.Grow();
        Ok(grew && world.plan.day==2 && world.Unreachable==0,$"overnight growth builds and stays reachable (day {world.plan.day}, {world.plan.rooms.Count} rooms, {world.Unreachable} unreachable)");
        grew=world.Grow();
        Ok(grew && world.plan.day==3 && world.Unreachable==0,$"second night builds and stays reachable (day {world.plan.day}, {world.plan.rooms.Count} rooms, {world.Unreachable} unreachable)");
        var deep=world.plan.rooms.OrderByDescending(r=>r.band).First();
        Shot(world,"Engine4-"+deep.module,deep.center+new Vector3(-6,3,-8),deep.center+new Vector3(2,2,4));
        Ok(!mines.Built,"Hollowdeep itself is still uncharted");
    }
    static void Shot(KistaWorld world,string name,Vector3 at,Vector3 look)
    {
        var cam=new GameObject("Observer").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=60;
        var place=world.transform;
        cam.transform.SetPositionAndRotation(place.TransformPoint(at),Quaternion.LookRotation(place.TransformDirection(look-at)));
        CombatLabCheck.Capture(cam,"X/"+name,place.position,999,1);
        Object.DestroyImmediate(cam.gameObject);
    }
}
