using System;
using System.Collections.Generic;
using UnityEngine;

// The marble a Vigil Saint is seen as: one carved figure for every way it ever stands, one head that can be turned, three faces for it, and
// behind the last of them an eye that is not marble. One figure is drawn at a time, and going from one to the next is a cut: whoever asks for it
// sees to it that nobody is looking. The same figures stand about the cathedral as nothing but statues (CathedralBestiary makes both).
public sealed class SaintFigure : MonoBehaviour
{
    [Serializable] public sealed class Stand
    {
        [Tooltip("Its name is the name of the clip that has the skeleton stand the same way.")] public string pose;
        [Tooltip("The face it has on.")] public string face;
        public Renderer[] skins={};
        [Tooltip("Where the joint of the head is when it stands so, and how the head is turned.")] public Vector3 at;
        public Quaternion turn=Quaternion.identity;
    }
    [Serializable] public sealed class Mask{public string name;public Renderer[] skins={};}
    public Stand[] stands={};
    public Mask[] faces={};
    public Renderer[] crown={};
    [Tooltip("Turns about the joint of the neck; faces, hair and halo hang under it.")] public Transform head;
    [Tooltip("The eye behind the stone, turning about its own middle.")] public Transform eye;
    public Renderer eyeSkin;
    [Tooltip("What it leaves standing for a breath, the base that stays, and what it breaks into: chips of the breast, all above the waist, all below.")] public GameObject husk,plinth;
    public StoneBits chips,shards,heap;
    [ColorUsage(false,true)] public Color molten=new(2.6f,1.05f,.28f),ember=new(3.4f,1.5f,.5f);
    public string Pose {get;private set;}="";
    public string Face {get;private set;}="";
    // How hot the gold is that it was mended with: nought is cold gold, one glows, three is about to go.
    public float Heat {get;private set;}
    Stand now;Vector3 stare;bool aims;static MaterialPropertyBlock block;static readonly int glow=Shader.PropertyToID("_EmissionColor");
    void Awake(){foreach(var s in stands)Set(s.skins,false);foreach(var f in faces)Set(f.skins,false);Set(crown,false);if(eyeSkin)eyeSkin.enabled=false;if(husk)husk.SetActive(false);if(plinth)plinth.SetActive(false);}
    static void Set(Renderer[] skins,bool on){foreach(var r in skins)if(r)r.enabled=on;}
    public bool Has(string pose){foreach(var s in stands)if(s.pose==pose)return true;return false;}
    // Stands another way. Nothing for a name it does not know: a guest's machine may ask for anything.
    public void Show(string pose,string face=null)
    {
        if(pose==Pose && (face==null || face==Face))return;
        Stand to=null;foreach(var s in stands)if(s.pose==pose){to=s;break;}
        if(to==null)return;
        if(to!=now){if(now!=null)Set(now.skins,false);Set(to.skins,true);now=to;Pose=pose;}
        Set(crown,true);face??=to.face;
        if(face!=Face){foreach(var f in faces)Set(f.skins,f.name==face);Face=face;if(eyeSkin)eyeSkin.enabled=face=="Howl";}
        if(head)head.SetLocalPositionAndRotation(to.at,to.turn);
        if(Heat>0)Warm(Heat);
    }
    public void Hide(){if(now!=null)Set(now.skins,false);foreach(var f in faces)Set(f.skins,false);Set(crown,false);if(eyeSkin)eyeSkin.enabled=false;now=null;Pose=Face="";}
    // Turns its face to a place, as far as a neck goes. Only while nobody sees it: it is stone.
    public void Aim(Vector3 at,float most=52)
    {
        if(now==null || !head)return;
        var to=head.parent.InverseTransformPoint(at)-now.at;if(to.sqrMagnitude<.01f)return;
        var ahead=now.turn*Vector3.forward;var q=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(ahead,to),most);
        // A head that is turned stays upright on its neck.
        var face=q*ahead;head.localRotation=Quaternion.LookRotation(face,Vector3.Slerp(now.turn*Vector3.up,Vector3.up,.5f));
    }
    public void Warm(float heat)
    {
        Heat=heat;block??=new MaterialPropertyBlock();
        void Lay(Renderer[] skins,Color c){foreach(var r in skins)if(r){r.GetPropertyBlock(block);block.SetColor(glow,c);r.SetPropertyBlock(block);}}
        if(now!=null)Lay(now.skins,molten*heat);foreach(var f in faces)if(f.name==Face)Lay(f.skins,molten*heat);
        if(husk)foreach(var r in husk.GetComponentsInChildren<Renderer>(true)){r.GetPropertyBlock(block);block.SetColor(glow,molten*heat);r.SetPropertyBlock(block);}
    }
    // Everything about it is stone but this. It goes on following whoever is nearest, however still the rest of it stands.
    void LateUpdate()
    {
        if(!eye || !eyeSkin || !eyeSkin.enabled || !eyeSkin.isVisible)return;
        var cam=Camera.main;if(!cam)return;
        var to=eye.parent.InverseTransformDirection(cam.transform.position-eye.position);
        var want=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(Vector3.forward,to),26);
        // In jerks, as eyes go.
        if(!aims || Quaternion.Angle(eye.localRotation,want)>3.2f)aims=true;if(aims){eye.localRotation=Quaternion.RotateTowards(eye.localRotation,want,300*Time.deltaTime);if(Quaternion.Angle(eye.localRotation,want)<.4f)aims=false;}
        block??=new MaterialPropertyBlock();eyeSkin.GetPropertyBlock(block);block.SetColor(glow,ember*(.72f+.28f*Mathf.PerlinNoise(Time.time*3.1f,transform.position.x)+Heat*.4f));eyeSkin.SetPropertyBlock(block);
    }
}

// Pieces of stone lying in wait: where each of them is while the thing they belong to is whole.
[Serializable] public sealed class StoneBits
{
    public Mesh[] mesh={};public Material[] paint={};
    [Tooltip("How each lies under what it is part of.")] public Vector3[] at={},size={};public Quaternion[] turn={};
    public int Count=>mesh.Length;
}

// Stone coming apart. Every piece is a body of its own: it flies, rings on the floor, comes to rest and stays there, out of everybody's way.
public static class StoneFall
{
    // For the trials.
    public static int Thrown {get;private set;}
    // from: the middle it is driven out of. out, up: metres a second, least and most. push: what drives it all one way.
    public static void Throw(Transform whole,StoneBits bits,Vector3 from,Vector2 outward,Vector2 upward,Vector3 push,float spin,float stays,float heat=0)
    {
        if(bits==null)return;
        var players=UnityEngine.Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        for(int i=0;i<bits.Count;i++)
        {
            var m=bits.mesh[i];if(!m)continue;
            var o=new GameObject("Marble"){layer=2};var t=o.transform;t.SetPositionAndRotation(whole.TransformPoint(bits.at[i]),whole.rotation*bits.turn[i]);t.localScale=Vector3.Scale(whole.lossyScale,bits.size[i]);
            o.AddComponent<MeshFilter>().sharedMesh=m;var skin=o.AddComponent<MeshRenderer>();skin.sharedMaterial=bits.paint[i];
            var box=o.AddComponent<BoxCollider>();var b=m.bounds;box.center=b.center;box.size=Vector3.Max(b.size*.82f,Vector3.one*.02f/Mathf.Max(.0001f,bits.size[i].x));
            foreach(var p in players)Physics.IgnoreCollision(box,p);
            var body=o.AddComponent<Rigidbody>();var real=Vector3.Scale(b.size,t.lossyScale);body.mass=Mathf.Clamp(Mathf.Abs(real.x*real.y*real.z)*2600*.25f,.2f,30);body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            var middle=t.TransformPoint(b.center);var away=(middle-from).normalized;
            body.linearVelocity=away*UnityEngine.Random.Range(outward.x,outward.y)+Vector3.up*UnityEngine.Random.Range(upward.x,upward.y)+push*UnityEngine.Random.Range(.6f,1.2f);body.angularVelocity=UnityEngine.Random.insideUnitSphere*spin;
            o.AddComponent<Marble>().Begin(stays,heat);Thrown++;
        }
    }
}

// One piece of it, until it lies still; then only something to look at, for as long as it was told to stay.
public sealed class Marble : MonoBehaviour
{
    public static readonly List<Marble> Lying=new();
    // More than this and the oldest go: a hall where four of them were broken.
    public const int Limit=420;
    float born,stays,heat,still;bool settled,rang;static MaterialPropertyBlock block;static readonly int glow=Shader.PropertyToID("_EmissionColor");static float rung;
    public void Begin(float stays,float heat){this.stays=stays;this.heat=heat;born=Time.time;Lying.Add(this);while(Lying.Count>Limit){var old=Lying[0];Lying.RemoveAt(0);if(old)Destroy(old.gameObject);}}
    void OnDestroy()=>Lying.Remove(this);
    void OnCollisionEnter(Collision c)
    {
        if(rang || c.relativeVelocity.sqrMagnitude<4 || Time.time-rung<.045f)return;rang=true;rung=Time.time;
        AudioCuePlayer.Play("StatueStrike",transform.position,Bus.Environment,Mathf.Clamp01(c.relativeVelocity.magnitude*.05f)*.5f,false,170);
    }
    void Update()
    {
        float age=Time.time-born;
        if(heat>0){heat=Mathf.Max(0,heat-Time.deltaTime*1.6f);block??=new MaterialPropertyBlock();var r=GetComponent<Renderer>();r.GetPropertyBlock(block);block.SetColor(glow,new Color(2.6f,1.05f,.28f)*heat);r.SetPropertyBlock(block);}
        if(!settled)
        {
            if(!TryGetComponent<Rigidbody>(out var body)){settled=true;return;}
            still=body.linearVelocity.sqrMagnitude<.01f?still+Time.deltaTime:0;if(still<.4f && age<7)return;
            settled=true;Destroy(body);ColliderStrip.Strip(gameObject);
        }
        if(age<stays){if(heat<=0 && stays>1e6f)enabled=false;return;}
        // Into the floor, when nobody has thought about it for a while.
        if(age>stays+1.6f){Destroy(gameObject);return;}
        transform.position+=Vector3.down*Time.deltaTime*.34f;
    }
}
