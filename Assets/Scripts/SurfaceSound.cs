using UnityEngine;

public sealed class SurfaceSound : MonoBehaviour
{
    public enum Surface { Stone,Dirt,Gravel,Wood,Grass,Metal,Water,Sand }
    public Surface material;
    static readonly string[] names=System.Enum.GetNames(typeof(Surface));
    public static string Of(Collider c)
    {
        if(!c)return "Stone";
        if(c.TryGetComponent<SurfaceSound>(out var tag))return names[(int)tag.material];
        var key=c.sharedMaterial?c.sharedMaterial.name:c.name;
        foreach(string s in names)if(key.IndexOf(s,System.StringComparison.OrdinalIgnoreCase)>=0)return s;
        bool Has(string w)=>key.IndexOf(w,System.StringComparison.OrdinalIgnoreCase)>=0;
        if(Has("Caravan") || Has("Door") || Has("Desk") || Has("Table") || Has("Seat") || Has("Bench") || Has("Crate") || Has("Bunk"))return "Wood";
        // The places themselves (SurfaceProbe found every one of them answering Stone): the grass field before the
        // dungeons, the camp's trodden earth, and the Hollowdeep mines' loose rock; Kista's halls and the guild stay stone.
        if(Has("Exterior"))return "Grass";
        if(Has("Camp") || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="CampScene" && (Has("Ground") || Has("Plane")))return "Dirt";
        if(Has("Hull") && KistaWorld.Live && KistaWorld.Live.plan!=null && KistaWorld.Live.plan.destination=="hollowdeep")return "Gravel";
        return "Stone";
    }
    public static string Under(Vector3 foot)
    {
        if(CathedralTide.DepthAt(foot)>.03f)return "Water";
        return Physics.Raycast(foot+Vector3.up*.19f,Vector3.down,out var hit,.85f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?Of(hit.collider):"Stone";
    }
}
