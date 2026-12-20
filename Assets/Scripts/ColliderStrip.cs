using UnityEngine;

// Takes the collider off something built at run time (a primitive comes with one).
// Destroy only removes a component at the end of the frame. Until then the collider is still solid, and one that
// appears inside a character's capsule makes the controller push that character out of it: Mage's Light moved its
// caster a hand's width for a frame that way. So the collider is switched off first, then destroyed.
public static class ColliderStrip
{
    public static void Strip(Collider c)
    {
        if(!c)return;
        c.enabled=false;
        Object.Destroy(c);
    }
    public static void Strip(GameObject o)
    {
        if(!o)return;
        foreach(var c in o.GetComponents<Collider>())Strip(c);
    }
    public static void Strip(Component o){if(o)Strip(o.gameObject);}
    public static void StripAll(GameObject o,bool inactive=false)
    {
        if(!o)return;
        foreach(var c in o.GetComponentsInChildren<Collider>(inactive))Strip(c);
    }
    public static void StripAll(Component o,bool inactive=false){if(o)StripAll(o.gameObject,inactive);}
}
