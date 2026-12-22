using UnityEngine;

// A piece of the look that bends with the body (a cloak, a hood, long hair, clothes): the names of the bones its mesh is weighted
// to, in order. Made by AppearanceBuild; WornLook puts it on the body's own bones. Pieces without one ride a single bone.
public sealed class LookPiece : MonoBehaviour
{
    public string[] bones=new string[0];
}
