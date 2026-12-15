using UnityEngine;

// The root of Resources/Appearance/AppearanceParts (built by AppearanceBuild from Assets/Models/Appearance): every
// appearance piece as a child, in the body's own model space, and the bone each one rides.
public sealed class AppearanceParts : MonoBehaviour
{
    public string[] pieces=new string[0];
    public string[] bones=new string[0];
    public string Bone(string piece){int i=System.Array.IndexOf(pieces,piece);return i>=0?bones[i]:null;}
    static AppearanceParts set;
    public static AppearanceParts Set=>set?set:set=Resources.Load<GameObject>("Appearance/AppearanceParts")?.GetComponent<AppearanceParts>();
}
