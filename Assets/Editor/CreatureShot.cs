using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Art review: every creature prefab in a plain lit room, front three-quarter and side, with its size logged.
//   -executeMethod CreatureShot.Run -shotFolder <folder>     writes <Creature>.png (1200x600, two views)
public static class CreatureShot
{
    static readonly string[] Paths={"Hunt/Hound","Hunt/Scavenger","Hunt/Brute","Kista/Regent","Mimic/Mimic",
        "World/Hollowdeep/Creatures/Burrower","World/Hollowdeep/Creatures/Crystalback","World/Hollowdeep/Creatures/Deepcrawler",
        "World/Hollowdeep/Creatures/Sentinel","World/Hollowdeep/Creatures/Colossus"};
    public static void Run()
    {
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-shotFolder");
        string folder=at>=0?args[at+1]:"Art/PhaseX/Logs/Creatures";Directory.CreateDirectory(folder);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.38f,.38f,.42f);
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.2f;sun.transform.rotation=Quaternion.Euler(40,-35,0);sun.shadows=LightShadows.Soft;
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.localScale=Vector3.one*10;
        floor.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.3f,.3f,.32f)};
        var cam=new GameObject("Cam").AddComponent<Camera>();cam.fieldOfView=35;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.12f,.12f,.14f);
        foreach(var path in Paths)
        {
            var def=Resources.Load<MonsterDefinition>(path);
            var prefab=def?def.prefab:null;
            if(!prefab){Debug.Log($"CREATURE {path}: no prefab");continue;}
            var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            o.transform.position=Vector3.zero;o.transform.rotation=Quaternion.identity;
            foreach(var b in o.GetComponentsInChildren<MonoBehaviour>())b.enabled=false;
            var rs=o.GetComponentsInChildren<Renderer>();
            var bounds=rs.Length>0?rs[0].bounds:new Bounds(Vector3.up,Vector3.one);foreach(var r in rs)bounds.Encapsulate(r.bounds);
            int prims=0;foreach(var mf in o.GetComponentsInChildren<MeshFilter>())if(mf.sharedMesh && (mf.sharedMesh.name=="Cube" || mf.sharedMesh.name=="Sphere" || mf.sharedMesh.name=="Capsule" || mf.sharedMesh.name=="Cylinder"))prims++;
            Debug.Log($"CREATURE {path}: size {bounds.size}, renderers {rs.Length}, primitive meshes {prims}, skinned {o.GetComponentsInChildren<SkinnedMeshRenderer>().Length}");
            float dist=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)*2.2f+1;
            var sheet=new Texture2D(1200,600,TextureFormat.RGB24,false);
            var rt=new RenderTexture(600,600,24);cam.targetTexture=rt;
            int k=0;
            foreach(var dir in new[]{new Vector3(.6f,.35f,.75f),new Vector3(1,.15f,0)})
            {
                cam.transform.position=bounds.center+dir.normalized*dist;cam.transform.LookAt(bounds.center);
                cam.Render();cam.Render();RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,600,600),600*k++,0);
            }
            sheet.Apply();RenderTexture.active=null;cam.targetTexture=null;Object.DestroyImmediate(rt);
            File.WriteAllBytes(Path.Combine(folder,Path.GetFileName(path)+".png"),sheet.EncodeToPNG());
            Object.DestroyImmediate(o);
        }
        Debug.Log("CREATURE done");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
