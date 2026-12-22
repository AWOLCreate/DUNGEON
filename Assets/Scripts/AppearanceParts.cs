using UnityEngine;

// The root of Resources/Appearance/AppearanceParts (built by AppearanceBuild from Assets/Models/Appearance): every
// appearance piece as a child, in the body's own model space, and the bone each one rides ("*" for a piece that bends with
// the body and names its bones itself, LookPiece).
public sealed class AppearanceParts : MonoBehaviour
{
    public string[] pieces=new string[0];
    public string[] bones=new string[0];
    public string Bone(string piece){int i=System.Array.IndexOf(pieces,piece);return i>=0?bones[i]:null;}
    // The children that make up one piece of the catalogue: itself, or for an outfit its parts.
    public System.Collections.Generic.IEnumerable<string> Of(string id)
    {
        if(transform.Find(id))yield return id;
        foreach(var part in Appearance.OutfitParts)if(transform.Find(id+part))yield return id+part;
    }
    static AppearanceParts set;
    public static AppearanceParts Set=>set?set:set=Resources.Load<GameObject>("Appearance/AppearanceParts")?.GetComponent<AppearanceParts>();
}
