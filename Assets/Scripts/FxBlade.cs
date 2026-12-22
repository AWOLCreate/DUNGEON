using UnityEngine;
using UnityEngine.Rendering;

// The arc a blade leaves: a thin sheet between where the edge was and where it is, bright along the tip's path, torn away
// behind. It is measured from the drawn weapon after every pose of the frame, so it lies exactly on the swing and never says
// more than the blade did. Steel only catches light: in the dark it is a breath, under a torch it flashes.
[DefaultExecutionOrder(32000)]
public sealed class FxBlade : MonoBehaviour
{
    const int most=28,fine=3;
    readonly Vector3[] tip=new Vector3[most],root=new Vector3[most];readonly float[] when=new float[most];readonly bool[] first=new bool[most];
    int count;float from,to;bool cutting,was,given;Vector3 givenRoot,givenTip;Color tint=new(.78f,.88f,1);float power=1;
    Mesh mesh;GameObject sheet;MeshRenderer skin;
    static readonly Vector3[] verts=new Vector3[most*fine*2];static readonly Vector2[] uvs=new Vector2[most*fine*2];static readonly Color[] cols=new Color[most*fine*2];
    static readonly System.Collections.Generic.List<int> tris=new();
    public static FxBlade On(Transform model,ItemDefinition weapon)
    {
        if(!Fx.On)return null;
        if(!model.TryGetComponent<FxBlade>(out var b))b=model.gameObject.AddComponent<FxBlade>();
        b.to=weapon.sweepEnd;b.from=Mathf.Lerp(weapon.sweepStart,weapon.sweepEnd,.42f);
        return b;
    }
    // Called each frame of the live part of a strike.
    public void Cut(Color colour,float strength){cutting=true;tint=colour;power=strength;}
    // The same for a limb that is no weapon: whoever watches it says where its root and its end are this frame (FxBeast).
    public void Trace(Vector3 root,Vector3 tip,Color colour,float strength){Cut(colour,strength);given=true;givenRoot=root;givenTip=tip;}
    const float life=.17f;
    void LateUpdate()
    {
        if(cutting)
        {
            if(count==most){for(int i=1;i<most;i++){tip[i-1]=tip[i];root[i-1]=root[i];when[i-1]=when[i];first[i-1]=first[i];}count--;}
            var end=transform.TransformPoint(Vector3.up*to);var start=transform.TransformPoint(Vector3.up*from);
            // The player's own blade is drawn from the one in their own view.
            if(!given && FirstPersonViewModel.OnBlade(transform,to,out var seenTip) && FirstPersonViewModel.OnBlade(transform,from,out var seenRoot)){end=seenTip;start=seenRoot;}
            tip[count]=given?givenTip:end;root[count]=given?givenRoot:start;when[count]=Time.time;first[count]=!was;count++;
        }
        was=cutting;cutting=false;
        int gone=0;while(gone<count && Time.time-when[gone]>life)gone++;
        if(gone>0){for(int i=gone;i<count;i++){tip[i-gone]=tip[i];root[i-gone]=root[i];when[i-gone]=when[i];first[i-gone]=first[i];}count-=gone;}
        if(count<2){if(sheet && sheet.activeSelf)sheet.SetActive(false);return;}
        Build();
    }
    static Vector3 Round(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t){float t2=t*t,t3=t2*t;return .5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t2+(3*b-a-3*c+d)*t3);}
    void Build()
    {
        if(!sheet)
        {
            var ink=FxMagic.Ribbon("blade",new Vector4(1.1f,.7f,-.6f,0),1.5f,.22f,.75f,1,.8f);if(!ink){enabled=false;return;}
            sheet=new GameObject("Blade arc");mesh=new Mesh{name="Blade arc"};mesh.MarkDynamic();
            sheet.AddComponent<MeshFilter>().sharedMesh=mesh;skin=sheet.AddComponent<MeshRenderer>();skin.sharedMaterial=ink;
            skin.shadowCastingMode=ShadowCastingMode.Off;skin.receiveShadows=false;skin.lightProbeUsage=LightProbeUsage.Off;
        }
        if(!sheet.activeSelf)sheet.SetActive(true);
        var lamp=Fx.LightAt(tip[count-1]);float seen=Mathf.Clamp(Mathf.Max(lamp.r,Mathf.Max(lamp.g,lamp.b)),.22f,1);
        var c=new Color(tint.r*Mathf.Lerp(1,lamp.r,.35f),tint.g*Mathf.Lerp(1,lamp.g,.35f),tint.b*Mathf.Lerp(1,lamp.b,.35f))*(power*seen);
        int n=0;tris.Clear();
        for(int i=0;i<count;i++)
        {
            bool last=i==count-1 || first[i+1];
            for(int k=0;k<(last?1:fine);k++)
            {
                float t=k/(float)fine;int a=i>0 && !first[i]?i-1:i,b=Mathf.Min(i+1,count-1),d=i+2<count && !first[i+2]?i+2:b;
                var top=last?tip[i]:Round(tip[a],tip[i],tip[b],tip[d],t);var low=last?root[i]:Round(root[a],root[i],root[b],root[d],t);
                float age=Mathf.Clamp01((Time.time-(last?when[i]:Mathf.Lerp(when[i],when[b],t)))/life);
                verts[n]=low;verts[n+1]=top;uvs[n]=new Vector2(age,0);uvs[n+1]=new Vector2(age,1);c.a=1-age;cols[n]=cols[n+1]=c;
                if(n>0 && !(first[i] && k==0)){tris.Add(n-2);tris.Add(n-1);tris.Add(n);tris.Add(n);tris.Add(n-1);tris.Add(n+1);}
                n+=2;
            }
        }
        mesh.Clear();mesh.SetVertices(verts,0,n);mesh.SetUVs(0,uvs,0,n);mesh.SetColors(cols,0,n);mesh.SetTriangles(tris,0);
    }
    void OnDisable(){count=0;if(sheet)sheet.SetActive(false);}
    void OnDestroy(){if(sheet)Destroy(sheet);if(mesh)Destroy(mesh);}
}
