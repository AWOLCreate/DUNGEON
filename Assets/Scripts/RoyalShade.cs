using System.Collections.Generic;
using UnityEngine;

// A figure of light: the king as he stood a moment ago, or one of his dead guard with a lance. One light mesh on his own
// bones (Resources/Kista/Sovereign/Shade), of the same stuff as the swords of the dead (RoyalSpectre.shader): it burns up from
// the floor where it takes its place and is eaten away where it goes. Pooled, with no collider, no health and no name.
public sealed class RoyalShade : MonoBehaviour
{
    static readonly Stack<RoyalShade> spare=new();
    static GameObject source;static MonsterDefinition look;
    static readonly int Shown=Shader.PropertyToID("_Shown"),Rim=Shader.PropertyToID("_Rim"),Veil=Shader.PropertyToID("_Veil"),Within=Shader.PropertyToID("_Body");
    MonsterMotion motion;MaterialPropertyBlock block;
    readonly Dictionary<string,Transform> bones=new();
    Renderer king,guard,lance;
    float born,rise,peak,dieAt=-1,fade=.4f,cycle,tall;string clip;float held=-1,speed=1;
    public static int Live {get;private set;}
    public static RoyalShade Stand(bool knight,Vector3 at,Quaternion facing,float risesIn,float strength,Color? tint=null)
    {
        RoyalShade s=null;
        while(spare.Count>0 && !s)s=spare.Pop();
        if(!s)
        {
            source=source?source:Resources.Load<GameObject>("Kista/Sovereign/Shade");
            look=look?look:Resources.Load<MonsterDefinition>("Kista/Regent");
            if(!source || !look)return null;
            var o=Instantiate(source);o.name="Royal shade";
            s=o.AddComponent<RoyalShade>();s.block=new();
            foreach(var t in o.GetComponentsInChildren<Transform>(true))s.bones[t.name]=t;
            s.king=s.bones["King mesh"].GetComponent<Renderer>();s.guard=s.bones["Guard mesh"].GetComponent<Renderer>();s.lance=s.bones["Lance mesh"].GetComponent<Renderer>();
            foreach(var r in new[]{s.king,s.guard,s.lance})r.sharedMaterial=RoyalFire.Ghost;
            s.motion=new MonsterMotion(o.transform.GetChild(0).gameObject,look);
        }
        s.gameObject.SetActive(true);
        s.transform.SetPositionAndRotation(at,facing);s.transform.localScale=Vector3.one*(knight?.62f:1);
        s.king.enabled=!knight;s.guard.enabled=s.lance.enabled=knight;
        s.born=Time.time;s.rise=Mathf.Max(.01f,risesIn);s.peak=strength;s.dieAt=-1;s.clip=null;s.held=-1;s.cycle=0;
        var ink=tint??(knight?new Color(.42f,.86f,1):new Color(.3f,.55f,1));s.tall=knight?2.6f:4.2f;
        s.block.Clear();s.block.SetColor(Rim,new Color(ink.r*.85f,ink.g*1.75f,ink.b*2.9f));s.block.SetColor(Within,new Color(ink.r*.03f,ink.g*.12f,ink.b*.46f));s.block.SetFloat(Veil,knight?.42f:.18f);
        s.LateUpdate();
        return s;
    }
    void OnEnable()=>Live++;
    void OnDisable()=>Live--;
    // Stands in one pose, or runs a clip.
    public void Hold(string name,float at){clip=name;held=at;motion.Play(name,at);for(int i=0;i<6;i++)motion.Play(name,at,1,.001f);}
    public void Play(string name,float rate=1){if(clip!=name){clip=name;cycle=0;}held=-1;speed=rate;}
    public void Pose(string name,float at){clip=name;held=at;motion.Play(name,at,1,.12f);}
    public Vector3 Point(string bone)=>bones[bone].position;
    // The very pose he is in now.
    public void Copy(MonsterMotion king)
    {
        clip=null;
        foreach(var b in bones)
        {
            var from=king.Joint(b.Key);
            if(from && b.Value!=transform && !b.Value.GetComponent<Renderer>())b.Value.SetLocalPositionAndRotation(from.localPosition,from.localRotation);
        }
    }
    // Stands a while, then goes.
    public void LateFade(float wait,float seconds){fade=Mathf.Max(.05f,seconds);dieAt=Time.time+wait+fade;}
    public void Fade(float seconds){if(dieAt<0){fade=Mathf.Max(.05f,seconds);dieAt=Time.time+fade;}}
    void LateUpdate()
    {
        if(clip!=null && held<0)motion.Play(clip,-1,speed,.12f);
        float formed=Mathf.Clamp01((Time.time-born)/rise),level=Mathf.Min(1,king.enabled?peak*.65f:peak),gone=0;
        if(dieAt>=0)
        {
            float left=Mathf.Clamp01((dieAt-Time.time)/fade);gone=1-left;level*=Mathf.Clamp01(left*2.5f);
            if(Time.time>=dieAt){gameObject.SetActive(false);spare.Push(this);return;}
        }
        // Thin where it stands in the eye: a ghost never hides the steel behind it.
        var eye=Camera.main;
        if(eye)level*=Mathf.Lerp(.12f,1,Mathf.InverseLerp(2.2f,6.5f,Vector3.Distance(eye.transform.position,transform.position+Vector3.up*1.4f)));
        block.SetVector(Shown,new Vector4(formed,gone,-tall,level));
        king.SetPropertyBlock(block);guard.SetPropertyBlock(block);lance.SetPropertyBlock(block);
    }
}
