using System.Collections.Generic;
using UnityEngine;

// The camp's and the guild's modelled places (Resources/Core/Models, laid out by Art/CorePass/LAYOUT.json).
// Metres, front to -z, origin on the ground. The models carry no colliders: only the boxes named here are solid.
public static class CoreSet
{
    static readonly Dictionary<string,GameObject> loaded=new();
    static GameObject Source(string model)
    {
        if(loaded.TryGetValue(model,out var src) && src)return src;
        return loaded[model]=Resources.Load<GameObject>(model.Contains("/")?model:"Core/Models/"+model);
    }
    public static bool Has(string model)=>Source(model);
    public static Transform Place(string model,Transform parent,Vector3 at=default,float yaw=0,Vector3? scale=null)
    {
        var src=Source(model);
        if(!src)return null;
        var o=Object.Instantiate(src,parent,false);
        ColliderStrip.StripAll(o,true);
        o.name=model.Substring(model.LastIndexOf('/')+1);
        Cool(model,o);
        o.transform.localPosition=at;
        o.transform.localRotation=Quaternion.Euler(0,yaw,0)*src.transform.localRotation;
        o.transform.localScale=Vector3.Scale(scale??Vector3.one,src.transform.localScale);
        return o.transform;
    }
    // Ash is the bed of a burning fire: its material glows. Slate, shadowed boxes and lettering use the same surface cold,
    // as a copy of its own; the shared material stays as it is.
    static Material cold,glass;
    static void Cool(string model,GameObject o)
    {
        if(model.StartsWith("Smith"))return;
        foreach(var r in o.GetComponentsInChildren<Renderer>())
        {
            var mats=r.sharedMaterials;bool any=false;
            for(int i=0;i<mats.Length;i++)
            {
                if(mats[i] && mats[i].name=="Crystal" && model=="InkPot")
                {
                    // The pot is dark glass, not a lit crystal.
                    if(!glass){glass=new Material(mats[i]){name="Ink glass"};glass.DisableKeyword("_EMISSION");glass.SetColor("_EmissionColor",Color.black);glass.SetColor("_BaseColor",new Color(.07f,.09f,.13f));}
                    mats[i]=glass;any=true;continue;
                }
                if(!mats[i] || mats[i].name!="Ash")continue;
                if(!cold){cold=new Material(mats[i]){name="Cold ash"};cold.DisableKeyword("_EMISSION");cold.SetColor("_EmissionColor",Color.black);}
                mats[i]=cold;any=true;
            }
            if(any)r.sharedMaterials=mats;
        }
    }
    public static BoxCollider Box(Transform parent,string name,Vector3 centre,Vector3 size,float yaw=0)
    {
        var o=new GameObject(name,typeof(BoxCollider));
        o.transform.SetParent(parent,false);o.transform.localPosition=centre;o.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var b=o.GetComponent<BoxCollider>();b.size=size;
        return b;
    }
    public static Light Glow(Transform parent,string name,Vector3 at,Color color,float range,float intensity,float flicker=0)
    {
        var o=new GameObject(name);o.transform.SetParent(parent,false);o.transform.localPosition=at;
        var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.range=range;l.intensity=intensity;l.shadowNearPlane=.3f;   // whether it casts is chosen by ShadowBudget
        if(flicker>0){var f=o.AddComponent<FireFlicker>();f.steady=intensity;f.depth=flicker;}
        return l;
    }
    // Lettering on a sign's face, read from -z.
    public static TextMesh Write(Transform parent,string text,Vector3 at,float size)
    {
        var label=new GameObject("Writing").AddComponent<TextMesh>();label.transform.SetParent(parent,false);label.transform.localPosition=at;
        label.text=text;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.fontSize=40;label.characterSize=size;label.fontStyle=FontStyle.Bold;label.color=new Color(.9f,.84f,.68f);
        return label;
    }
    // Shown only: a renderer switched off, its collider and scripts left as they are.
    public static void Unseen(Component c){if(c && c.TryGetComponent<Renderer>(out var r))r.enabled=false;}
    // Palisade pieces between two points on the ground, rails facing along yaw.
    public static void Fence(Transform parent,Vector3 from,Vector3 to,float yaw,int pieces)
    {
        float squeeze=Vector3.Distance(from,to)/pieces/3.3f;
        for(int i=0;i<pieces;i++)Place("Camp/Models/Palisade",parent,Vector3.Lerp(from,to,(i+.5f)/pieces),yaw,new Vector3(squeeze,1,1));
    }
}

public sealed class FireFlicker : MonoBehaviour
{
    public float steady=1,depth=.25f;
    Light lit;float seed;
    void Awake(){lit=GetComponent<Light>();seed=transform.position.x*7.3f+transform.position.z*3.1f;}
    void Update(){if(lit)lit.intensity=steady*(1-depth*.5f+depth*Mathf.PerlinNoise(Time.time*3.4f,seed));}
}

// A guild figure is one mesh, so it lives by its transform alone: it breathes, sways a little, and turns toward whoever
// comes close. The Smith also strikes the anvil now and then.
public sealed class CoreFigure : MonoBehaviour
{
    public bool strikes;
    public Vector3 anvil;
    const float Notice=4,MostTurn=25;
    Quaternion home;Vector3 size;float turn,seed,strikeAt,struck=-9;bool rang;
    void Start()
    {
        home=transform.localRotation;size=transform.localScale;seed=transform.position.x*1.7f;
        strikeAt=Time.time+Random.Range(5f,9f);
    }
    void Update()
    {
        bool still=UiGuild.ReducedMotion;
        float t=Time.time;
        float breath=1.006f-.006f*Mathf.Cos((t+seed)*Mathf.PI*2/3.5f);
        transform.localScale=new Vector3(size.x,size.y*breath,size.z);
        // The nearest player within four metres, and how far round this figure would have to turn (its front is -z).
        PlayerAttack near=DungeonParty.Nearest(transform.position);
        float want=0;
        if(near)
        {
            var to=Vector3.ProjectOnPlane(near.transform.position-transform.position,Vector3.up);
            if(to.magnitude<Notice && to.sqrMagnitude>.01f)
            {
                var front=(transform.parent?transform.parent.rotation:Quaternion.identity)*home*Vector3.back;
                want=Mathf.Clamp(Vector3.SignedAngle(front,to,Vector3.up),-MostTurn,MostTurn);
            }
        }
        turn=Mathf.Lerp(turn,want,1-Mathf.Exp(-2.2f*Time.deltaTime));
        float sway=still?0:Mathf.Sin((t+seed)*.62f)*1.1f,lean=still?0:Mathf.Sin((t+seed)*.41f)*.7f;
        if(strikes)
        {
            if(t>=strikeAt && Mathf.Abs(turn)<8){struck=t;strikeAt=t+Random.Range(9f,17f);rang=false;}
            float k=(t-struck)/.9f;
            if(k>=0 && k<1)
            {
                // Back, down on the iron, and up again: a bow of the whole body.
                float bow=k<.45f?-3*Mathf.Sin(k/.45f*Mathf.PI*.5f):k<.58f?Mathf.Lerp(-3,8,(k-.45f)/.13f):Mathf.Lerp(8,0,(k-.58f)/.42f);
                if(!still)lean+=bow;
                if(k>=.57f && !rang){rang=true;if(!DungeonParty.Guest)AudioCuePlayer.Play("Metal",anvil,Bus.World,.16f);}
            }
        }
        transform.localRotation=Quaternion.Euler(0,turn,0)*home*Quaternion.Euler(-lean,0,sway);
    }
}

// The guild's chest: as full as the contract is paid. The heap and the pointer follow RunManager's own count, so they
// move only once a turn-in has been accepted, and on every machine.
public sealed class QuotaChest : MonoBehaviour
{
    public const float Low=.35f,High=2.05f,Brim=1.12f;
    public Transform coins,marker;
    public float Shown {get;private set;}=-1;
    float from,to;float movedAt=-9;Renderer[] heap;
    static float Paid()=>RunManager.Instance?RunManager.Instance.CurrentQuotaValue/(float)Mathf.Max(1,RunManager.Instance.quotaTarget):0;
    void Start(){heap=coins?coins.GetComponentsInChildren<Renderer>():new Renderer[0];from=to=Paid();Set(to);}
    void Update()
    {
        float paid=Paid();
        if(!Mathf.Approximately(paid,to))
        {
            from=Shown;movedAt=Time.time;
            if(paid>to && !DungeonParty.Guest)AudioCuePlayer.Play("Coin",transform.position+Vector3.up*.8f,Bus.World,.4f);
            to=paid;
        }
        float k=Mathf.Clamp01((Time.time-movedAt)/1.2f);
        float now=Mathf.Lerp(from,to,k*k*(3-2*k));
        if(!Mathf.Approximately(now,Shown))Set(now);
    }
    public static float Heap(float paid)=>paid>1?Brim:Mathf.Lerp(.05f,1,Mathf.Clamp01(paid));
    void Set(float paid)
    {
        Shown=paid;
        float heapY=paid<=1?Heap(paid):Mathf.Lerp(1,Brim,Mathf.Clamp01((paid-1)/.1f));
        if(coins)coins.localScale=new Vector3(1,heapY,1);
        foreach(var r in heap)if(r)r.enabled=heapY>=.1f;
        if(marker){var p=marker.localPosition;p.y=Mathf.Lerp(Low,High,Mathf.Clamp01(paid));marker.localPosition=p;}
    }
}
