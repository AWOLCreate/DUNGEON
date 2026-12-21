using UnityEngine;

// Section 37: something a player owns that deals damage in its own name (a summoned ally, a placed device).
// Its damage is credited to the owner (KillCredit.Owner).
public sealed class PlayerOwned : MonoBehaviour
{
    public Transform owner;
    public static PlayerOwned Mark(GameObject thing,Transform owner)
    {
        var m=thing.GetComponent<PlayerOwned>();if(!m)m=thing.AddComponent<PlayerOwned>();
        m.owner=owner;return m;
    }
}
