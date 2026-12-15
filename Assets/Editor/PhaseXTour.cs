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
        var mines=Resources.Load<DestinationDefinition>("World/Hollowdeep");
        Ok(mines.biome.kit.Length>=41 && mines.biome.generation && mines.biome.spoils.Length>=6 && mines.biome.residents.Length>=3,"Hollowdeep has its kit, props, profile, spoils and residents");
        int seed=SessionState.GetInt("Kista.Seed",7);
        var world=KistaWorld.Create(root,at,mines);
        Ok(world.plan.destination=="hollowdeep" && world.plan.rooms.Count>=9,$"day 1 builds Hollowdeep from its own definition ({world.plan.rooms.Count} rooms)");
        Ok(world.Unreachable==0,$"day 1: every room is reachable on the NavMesh ({world.Unreachable} unreachable)");
        Ok(world.plan.rooms.All(r=>!string.IsNullOrEmpty(r.module)),"every built room carries its module");
        int Count(string n)=>world.GetComponentsInChildren<MeshFilter>(true).Count(m=>m.sharedMesh && m.sharedMesh.name==n);
        Ok(Count("Crate")+Count("Barrel")+Count("Cart")>0,$"the works are furnished as a mine (crates {Count("Crate")}, barrels {Count("Barrel")}, carts {Count("Cart")}, rails {Count("Rail")})");
        Ok(world.deposits.Count(d=>d.lode)>0,$"deposits are laid against walls ({world.deposits.Count(d=>d.lode)} on day 1)");
        Shot(world,"Dress1-Adit",world.plan.rooms[0].center+new Vector3(-5,2.2f,-7),world.plan.rooms[0].center+new Vector3(1,1.6f,4));
        var way=world.plan.ways[0];
        Shot(world,"Dress2-Passage",way.steps[0]+new Vector3(0,1.7f,-3),way.steps[^1]+Vector3.up*1.5f);
        bool grew=world.Grow();
        Ok(grew && world.plan.day==2 && world.Unreachable==0,$"overnight growth builds and stays reachable (day {world.plan.day}, {world.plan.rooms.Count} rooms, {world.Unreachable} unreachable)");
        grew=world.Grow();
        Ok(grew && world.plan.day==3 && world.Unreachable==0,$"second night builds and stays reachable (day {world.plan.day}, {world.plan.rooms.Count} rooms, {world.Unreachable} unreachable)");
        Ok(world.plan.boss<0 || world.Colossus,"a Hollowdeep boss site, when there is one, raises the Iron Colossus");
        Ok(world.plan.rooms.Select(r=>r.module).Distinct().Count()>=8,$"three days show a spread of modules ({string.Join(",",world.plan.rooms.Select(r=>r.module).Distinct())})");
        // One look at each kind of room that was built, from a corner.
        foreach(var module in world.plan.rooms.Select(r=>r.module).Distinct().Take(12))
        {
            var r=world.plan.rooms.First(x=>x.module==module);
            Shot(world,"Dress-"+module,r.Local(-r.width*.42f,2.4f,-r.length*.42f),r.Local(r.width*.2f,1.2f,r.length*.2f));
        }
        Ok(mines.Built,"Hollowdeep is charted");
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
