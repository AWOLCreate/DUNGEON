using UnityEngine;

// One piece of fitted armour (progression spec section 34): a mesh modelled on the player's own body, in the body
// mesh's space, with the names of the bones it is weighted to. Made by StarterArtBuild.Armour.
public sealed class ArmorPiece : MonoBehaviour
{
    public GearSlot slot;
    public string[] bones;
}
