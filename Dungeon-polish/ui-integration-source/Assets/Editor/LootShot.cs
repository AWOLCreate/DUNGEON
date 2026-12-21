using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Art review: one picture of each loot model as it lies on the ground, lit as a room is, so models that look alike
// show up side by side.   -executeMethod LootShot.Run [-shotFolder <dir>] [-only <category>]
// Writes <folder>/<category>-<item id>.png (320 x 320) and logs LOOT <id>: <prefab> <size>.
public static class LootShot
{
    public static void Run()
    {
        var args=System.Environment.GetCommandLineArgs();
        int at=System.Array.IndexOf(args,"-shotFolder");string folder=at>=0?args[at+1]:"Art/PhaseX/Logs/Loot";
        at=System.Array.IndexOf(args,"-only");string only=at>=0?args[at+1]:null;
        Directory.CreateDirectory(folder);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.1f;sun.color=new Color(1,.93f,.82f);
        sun.transform.rotation=Quaternion.Euler(48,-35,0);
        var fill=new GameObject("Fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.35f;fill.color=new Color(.6f,.7f,1);
        fill.transform.rotation=Quaternion.Euler(20,150,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.32f,.3f,.3f);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.localScale=Vector3.one*3;
        var fm=new Material(Shader.Find("Universal Render Pipeline/Lit"));fm.SetColor("_BaseColor",new Color(.23f,.21f,.2f));floor.GetComponent<Renderer>().sharedMaterial=fm;
        var cam=new GameObject("Eye").AddComponent<Camera>();cam.fieldOfView=30;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.12f,.12f,.14f);
        var rt=new RenderTexture(320,320,24);cam.targetTexture=rt;
        var items=AssetDatabase.FindAssets("t:ItemDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(i=>i && i.worldPrefab && (only==null || i.category.ToString()==only)).OrderBy(i=>i.category.ToString()).ThenBy(i=>i.id).ToList();
        foreach(var item in items)
        {
            var o=(GameObject)PrefabUtility.InstantiatePrefab(item.worldPrefab);
            o.transform.position=Vector3.zero;
            var loot=o.GetComponent<LootItem>();if(loot)loot.SetData(item.Create());
            var rs=o.GetComponentsInChildren<Renderer>();
            if(rs.Length==0){Object.DestroyImmediate(o);continue;}
            var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
            o.transform.position+=Vector3.up*(-b.min.y);b.center+=Vector3.up*(-b.min.y);
            float size=Mathf.Max(b.size.x,b.size.y,b.size.z);
            cam.transform.position=b.center+new Vector3(.55f,.5f,-.9f).normalized*size*2.6f;
            cam.transform.LookAt(b.center);
            cam.Render();cam.Render();
            var tex=new Texture2D(320,320,TextureFormat.RGB24,false);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,320,320),0,0);tex.Apply();RenderTexture.active=null;
            string id=(item.id??item.name).Replace('/','_').Replace(':','_');
            File.WriteAllBytes(Path.Combine(folder,$"{item.category}-{id}.png"),tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"LOOT {item.category} {item.id} '{item.displayName}': {item.worldPrefab.name} {b.size.x:0.00}x{b.size.y:0.00}x{b.size.z:0.00} value {item.value}");
            Object.DestroyImmediate(o);
        }
        Debug.Log($"LOOT done {items.Count}");
        EditorApplication.Exit(0);
    }
}
