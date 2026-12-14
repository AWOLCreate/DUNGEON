using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

public static class PhaseIVBuild
{
    public static void Practice()
    {
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        var scene=EditorSceneManager.OpenScene(PhaseIIIBuild.Court);
        var arena=Object.FindAnyObjectByType<HuntArena>();
        if(arena.transform.Find("Practice lanes"))return;
        var bay=new GameObject("Practice lanes").transform;
        bay.SetParent(arena.transform);
        var walls=arena.GetComponentsInChildren<MeshRenderer>();
        Material Get(string name)=>System.Array.Find(walls,r=>r.sharedMaterial.name==name).sharedMaterial;
        GameObject Block(string label,Vector3 at,Vector3 size,string material="Edge",PrimitiveType form=PrimitiveType.Cube)
        {
            var o=GameObject.CreatePrimitive(form);
            o.name=label;o.transform.SetParent(bay);o.transform.position=at;o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=Get(material);
            return o;
        }
        for(int i=0;i<8;i++)
        {
            var surface=(SurfaceSound.Surface)i;
            var pos=new Vector3(-10,.023f,-10+i*2.25f);
            var tile=Block(surface.ToString(),pos,new Vector3(2.92f,.043f,2.23f),"Tile"+(i%2==0?"A":"B"));
            tile.AddComponent<SurfaceSound>().material=surface;
            var sign=new GameObject("Label").AddComponent<TextMesh>();
            sign.transform.SetParent(bay);sign.transform.position=pos+new Vector3(-1.15f,.36f,.86f);
            sign.transform.rotation=Quaternion.Euler(0,-36,0);
            sign.fontSize=52;sign.characterSize=.029f;sign.anchor=TextAnchor.MiddleCenter;
            sign.text=surface.ToString();sign.color=new Color(1,.77f,.43f);
        }
        for(int i=0;i<5;i++)Block("Stone step",new Vector3(9.85f,.07f*(1+i),-5+i*.46f),new Vector3(2.8f,.14f*(i+1),.455f));
        Block("Landing",new Vector3(9.85f,.35f,-1.46f),new Vector3(2.8f,.7f,2.96f),"TileC");
        Block("Ramp",new Vector3(9.85f,.29f,1.62f),new Vector3(2.8f,.12f,3.3f),"TileB").transform.rotation=Quaternion.Euler(12,0,0);
        void Target(string label,float z,float height)
        {
            var o=Block(label,new Vector3(-10,height,z),new Vector3(.58f,.58f,.58f),"Edge",PrimitiveType.Sphere);
            o.AddComponent<Health>().maxHealth=10000;
            Block("Post",new Vector3(-10,(height-.27f)/2,z),new Vector3(.11f,height-.27f,.11f),"Masonry");
        }
        Target("Low",8,.59f);Target("High",11,1.74f);
        Block("Training dummy",new Vector3(9.8f,.92f,6),new Vector3(.65f,.92f,.65f),"Edge",PrimitiveType.Capsule).AddComponent<Health>().maxHealth=10000;
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Practice save failed");
        Debug.Log("IV Practice saved");
    }
}
