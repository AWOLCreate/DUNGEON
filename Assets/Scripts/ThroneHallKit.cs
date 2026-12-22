using UnityEngine;

// The throne hall of Kista as it comes from Art/ThroneHall: its pieces, where each one stands, its fires and candles, and the
// light that was measured on every point with everything in its place. Made by Assets/Editor/ThroneHallImport.cs.
[PreferBinarySerialization]
public sealed class ThroneHallKit : ScriptableObject
{
    [System.Serializable] public struct Place{public int piece;public Vector3 at;public float turn;public bool mirrored;public int light;}
    public string[] names;
    public Mesh[] meshes;
    public Place[] places;
    public Vector3[] fires,candles;
    public Material stone,flame,beam,dust;
    public Texture2D cookie;
    static ThroneHallKit live;static bool looked;
    // Null when the pieces are missing: the hall is then built from the ruins' own kit, as it once was.
    public static ThroneHallKit Live{get{if(!looked){looked=true;live=Resources.Load<ThroneHallKit>("Kista/Hall/Hall");}return live;}}
#if UNITY_EDITOR
    public static void Forget(){looked=false;live=null;}
#endif
}
