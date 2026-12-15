using System.Collections.Generic;
using UnityEngine;

// Phase X milestone 11 (section 40): a validated burrow mouth. Holes are only laid on walkable floor with room to
// stand, and every hole of a network is walkable from every other, so a Burrower that goes down in one and comes up in
// another never passes through anything a body on foot could not.
public sealed class BurrowHole : MonoBehaviour
{
    public static readonly List<BurrowHole> All=new();
    public int network,room;
    public Vector3 Mouth=>transform.position;
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
}
