using System;
using UnityEngine;

// A variant's own body (Art/Bestiary/beasts/alpha.py and the like), made ready by BestiaryImport beside the prefab that wears it: only what is
// shown. What the variant is worth, how it thinks and what it may do stay with its rule and its origin (CreatureVariants).
// It is made at its origin's size: the rule's scale still goes on top.
public sealed class CreatureBody : ScriptableObject
{
    public const string Home="World/Bestiary/Own/";
    [Serializable] public sealed class Course{public string blow="";public Vector3[] way={};}
    // The name of its baked poses, beside this.
    public string motion="";
    public GameObject prefab;
    public AnimationClip[] clips={};
    public Flesh[] flesh={};
    public MonsterLink[] links={};
    public MonsterAntic[] antics={};
    public Course[] courses={};
    // Metres a second its feet go by in its own clips.
    public float walk,run,side,back;
    public static string Called(string id)=>char.ToUpperInvariant(id[0])+id.Substring(1);
    // Null when there is none: the variant is then its origin's body, dressed and tinted.
    public static CreatureBody Of(string id)
    {
        var b=string.IsNullOrEmpty(id)?null:Resources.Load<CreatureBody>(Home+Called(id));
        return b && b.prefab && b.clips.Length>0?b:null;
    }
    // How fast its walk and run are played for the feet to hold the floor (MonsterBrain.Footfall turns a share of its speed into 2.75 and 1.25).
    public float Tread(float speed,float scale)=>walk<=0 || run<=0?0:speed/scale*.5f*(1/(2.75f*walk)+1/(1.25f*run));
}
