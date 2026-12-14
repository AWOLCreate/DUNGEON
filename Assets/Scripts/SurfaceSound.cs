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
        if(key.Contains("Caravan") || key.Contains("Door") || key.Contains("Desk"))return "Wood";
        if(key.Contains("Camp"))return "Dirt";
        return "Stone";
    }
    public static string Under(Vector3 foot)
    {
        return Physics.Raycast(foot+Vector3.up*.19f,Vector3.down,out var hit,.85f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?Of(hit.collider):"Stone";
    }
}
