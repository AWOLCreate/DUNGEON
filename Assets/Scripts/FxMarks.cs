using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// What a fight writes on the stone: scorches whose embers cool, frost that thaws, broken flags, the bite of a blade. At most
// forty-eight; the oldest goes first. Never blood (BloodDecals has that, and creatures follow it): these are only looks.
public static class FxMarks
{
    public enum Kind{Scorch,Frost,Crack,Gouge}
    sealed class Mark{public GameObject go;public MeshRenderer skin;public Collider ground;public Kind kind;public float born,life,lit;public Color glow,light;}
    static readonly List<Mark> live=new();static readonly Stack<Mark> idle=new();
    static Mesh quad;static Material ink;static Transform root;static MaterialPropertyBlock block;static int layer;
    static readonly int CellId=Shader.PropertyToID("_Cell"),LightId=Shader.PropertyToID("_Light"),GlowId=Shader.PropertyToID("_Glow"),FadeId=Shader.PropertyToID("_Fade"),OpenId=Shader.PropertyToID("_Open");
    public static int Live=>live.Count;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh(){live.Clear();idle.Clear();root=null;quad=null;ink=null;}
    static bool Ready()
    {
        if(!Fx.On)return false;
        if(!ink)
        {
            var s=Resources.Load<Shader>("Fx/FxMark");if(!s || !s.isSupported)return false;
            ink=new Material(s){name="Fx mark",hideFlags=HideFlags.DontSave};ink.SetTexture("_Sheet",Fx.Sheet("marks"));
        }
        if(!root){live.Clear();idle.Clear();var o=new GameObject("Marks");root=o.transform;o.AddComponent<FxMarksClock>();}
        if(!quad)
        {
            quad=new Mesh{name="Mark",hideFlags=HideFlags.DontSave};
            quad.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            quad.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};quad.triangles=new[]{0,1,2,0,2,3};quad.RecalculateNormals();quad.RecalculateBounds();
        }
        block??=new MaterialPropertyBlock();return true;
    }
    // On the floor beneath a point, if there is one within reach.
    public static bool Under(Vector3 at,Kind kind,float radius,float seconds,Color glow)
        =>Ready() && Physics.Raycast(at+Vector3.up*.3f,Vector3.down,out var hit,2.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && On(hit.collider,hit.point,hit.normal,kind,radius*2,seconds,glow);
    public static bool On(Collider ground,Vector3 at,Vector3 normal,Kind kind,float size,float seconds,Color glow,float turn=float.NaN)
    {
        // Only on what stands still: never on a body, a thing that can be picked up or a door that moves.
        if(!Ready() || !ground || ground.attachedRigidbody || ground is CharacterController || ground.GetComponentInParent<Health>())return false;
        // A mark may not hang over an edge: it is drawn in until its corners have floor under them.
        var right=Vector3.Cross(normal,Mathf.Abs(normal.y)>.9f?Vector3.forward:Vector3.up).normalized;var fore=Vector3.Cross(right,normal);
        for(int tries=0;tries<3 && size>.35f;tries++)
        {
            bool held=true;
            for(int i=0;i<4 && held;i++){var p=at+(right*(i%2*2-1)+fore*(i/2*2-1))*(size*.30f)+normal*.12f;held=Physics.Raycast(p,-normal,.24f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);}
            if(held)break;size*=.62f;if(tries==2)return false;
        }
        Mark m;
        if(live.Count>=48){m=live[0];live.RemoveAt(0);}else m=idle.Count>0?idle.Pop():null;
        if(m==null || !m.go)
        {
            m=new Mark{go=new GameObject("Mark")};m.go.transform.SetParent(root,false);m.go.AddComponent<MeshFilter>().sharedMesh=quad;m.skin=m.go.AddComponent<MeshRenderer>();
            m.skin.sharedMaterial=ink;m.skin.shadowCastingMode=ShadowCastingMode.Off;m.skin.receiveShadows=false;m.skin.lightProbeUsage=LightProbeUsage.Off;
        }
        layer=(layer+1)%12;
        m.go.transform.SetPositionAndRotation(at+normal*(.008f+layer*.0007f),Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.AngleAxis(float.IsNaN(turn)?Fx.R(0,360):turn,Vector3.up));
        m.go.transform.localScale=new Vector3(size,1,size);m.go.SetActive(true);
        m.ground=ground;m.kind=kind;m.born=Time.time;m.life=seconds;m.glow=Glow(glow);m.lit=-1;m.light=Fx.LightAt(at+normal*.3f);live.Add(m);Show(m,0);
        return true;
    }
    // A glow is asked for as a colour times a strength: the colour goes to linear, the strength stays.
    static Color Glow(Color c){float s=Mathf.Max(1,Mathf.Max(c.r,Mathf.Max(c.g,c.b)));return (c/s).linear*s;}
    static void Show(Mark m,float age)
    {
        block.Clear();block.SetFloat(CellId,(int)m.kind);block.SetVector(LightId,m.light);   // already linear, so not as a Color
        // Embers breathe as they cool, over some four seconds; frost keeps its glitter until it thaws.
        float cool=m.kind==Kind.Frost?1-age/m.life:Mathf.Exp(-age*.75f)*(.85f+.15f*Mathf.Sin(age*11+m.born));
        block.SetVector(GlowId,m.glow*cool);
        block.SetFloat(FadeId,Mathf.Clamp01((m.life-age)/Mathf.Max(.5f,m.life*.3f))*(m.kind==Kind.Frost?.85f:.9f));
        block.SetFloat(OpenId,1-Mathf.Pow(1-Mathf.Clamp01(age/.28f),3));
        m.skin.SetPropertyBlock(block);
    }
    internal static void Tick()
    {
        for(int i=live.Count-1;i>=0;i--)
        {
            var m=live[i];if(!m.go){live.RemoveAt(i);continue;}
            float age=Time.time-m.born;
            if(age>=m.life || !m.ground || !m.ground.gameObject.activeInHierarchy){m.go.SetActive(false);live.RemoveAt(i);idle.Push(m);continue;}
            if(!m.skin.isVisible && age>.5f)continue;
            // One mark in eight looks at its lamps again each frame.
            if((Time.frameCount+i)%8==0)m.light=Fx.LightAt(m.go.transform.position+Vector3.up*.3f);
            Show(m,age);
        }
    }
}
public sealed class FxMarksClock : MonoBehaviour{void LateUpdate()=>FxMarks.Tick();}
