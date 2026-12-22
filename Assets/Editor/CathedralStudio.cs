using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

// The creatures of the Drowned Cathedral on a turntable, without the game round them: one sheet to each, the upper row in plain gray, the lower in
// its own materials. The gray row is judged first: silhouette, construction, anatomy.
//   Unity -batchmode -executeMethod CathedralStudio.Shoot [-who Crab,SeaBishop,...] [-pose Idle@0] [-out Logs/CathedralStudio] [-wide 620] [-tall 760] [-close Head:.9]
public static class CathedralStudio
{
    const string Dir="Assets/Resources/World/Cathedral/";
    static string Arg(string name,string other){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static Light Lamp(LightType type,Vector3 at,Vector3 to,float power,float range,Color c,bool shadow)
    {
        var l=new GameObject("Lamp").AddComponent<Light>();l.type=type;l.intensity=power;l.range=range;l.spotAngle=70;l.color=c;l.shadows=shadow?LightShadows.Soft:LightShadows.None;
        l.transform.SetPositionAndRotation(at,Quaternion.LookRotation(to-at));return l;
    }
    public static void Shoot()
    {
        int bad=0;
        foreach(var who in Arg("-who","Crab,SeaBishop,Relicback,Penitent,SluiceEel,VigilSaint,Immured,Votive").Split(','))
            try{One(who);}catch(Exception e){Debug.LogException(e);bad++;}
        if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);
    }
    // The piece it is looked at closest by.
    static (string bone,float size) Close(string who)
    {
        var asked=Arg("-close","");if(asked!=""){var p=asked.Split(':');return (p[0],float.Parse(p[1]));}
        return who switch{"Crab"=>("Horn",3.4f),"SeaBishop"=>("Head",1.5f),"Relicback"=>("Vessel",.95f),"Penitent"=>("Head",.75f),"SluiceEel"=>("Snout",.8f),"Immured"=>("Head",.8f),"VigilSaint"=>("Head",.9f),_=>("Bell",.7f)};
    }
    static Vector3 Way(string s){var p=s.Split(',').Select(float.Parse).ToArray();return new(p[0],p[1],p[2]);}
    static void One(string who)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        string to=Arg("-out","Logs/CathedralStudio");Directory.CreateDirectory(to);int W=int.Parse(Arg("-wide","620")),H=int.Parse(Arg("-tall","760"));
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"Creatures/"+who+".prefab");var body=(GameObject)Object.Instantiate(prefab);body.transform.position=Vector3.zero;
        foreach(var l in body.GetComponentsInChildren<Light>(true))l.enabled=false;
        var brain=body.GetComponent<MonsterBrain>();var pose=Arg("-pose","Idle@0").Split('@');
        var clip=brain.data.clips.FirstOrDefault(c=>c.name.Split('|')[^1]==pose[0]);if(clip)clip.SampleAnimation(brain.visual,pose.Length>1?float.Parse(pose[1]):0);
        if(body.TryGetComponent<SaintFigure>(out var stone) || (stone=body.GetComponentInChildren<SaintFigure>(true)))
        {
            foreach(var s in stone.stands)foreach(var r in s.skins)if(r)r.enabled=false;foreach(var f in stone.faces)foreach(var r in f.skins)if(r)r.enabled=false;
            stone.Show(stone.Has(pose[0])?pose[0]:"Idle");if(stone.husk)stone.husk.SetActive(false);if(stone.plinth)stone.plinth.SetActive(false);
        }
        foreach(var g in body.GetComponentsInChildren<LODGroup>(true))g.ForceLOD(0);
        var skins=body.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && r.gameObject.activeInHierarchy).ToArray();
        // How large it is, by its hide as it is posed.
        var box=new Bounds();bool any=false;
        foreach(var r in skins)
        {
            var mesh=new Mesh();var m=r.transform.localToWorldMatrix;
            if(r is SkinnedMeshRenderer s){s.BakeMesh(mesh,true);}else if(r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh){Object.DestroyImmediate(mesh);mesh=null;if(!any){box=r.bounds;any=true;}else box.Encapsulate(r.bounds);}
            if(mesh){var v=mesh.vertices;for(int i=0;i<v.Length;i+=7){var p=m.MultiplyPoint3x4(v[i]);if(!any){box=new Bounds(p,Vector3.zero);any=true;}else box.Encapsulate(p);}Object.DestroyImmediate(mesh);}
        }
        float size=box.extents.magnitude;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.20f,.24f,.28f);RenderSettings.ambientEquatorColor=new Color(.12f,.14f,.16f);RenderSettings.ambientGroundColor=new Color(.05f,.05f,.05f);RenderSettings.fog=false;RenderSettings.reflectionIntensity=.4f;DynamicGI.UpdateEnvironment();
        var at=box.center;float k=size*size;
        Lamp(LightType.Spot,at+new Vector3(1.6f,1.7f,2.4f)*size,at,26*k,size*9,new Color(1,.96f,.90f),true);
        Lamp(LightType.Spot,at+new Vector3(-2.4f,.7f,1.6f)*size,at,7*k,size*9,new Color(.8f,.92f,1),false);
        Lamp(LightType.Spot,at+new Vector3(-1.1f,1.7f,-2.6f)*size,at,24*k,size*9,new Color(.75f,.9f,1),true);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.localScale=Vector3.one*size*2;floor.transform.position=Vector3.up*Mathf.Min(0,box.min.y);
        var slate=new Material(Shader.Find("Universal Render Pipeline/Lit"));slate.SetColor("_BaseColor",new Color(.14f,.15f,.16f));slate.SetFloat("_Smoothness",.1f);floor.GetComponent<Renderer>().sharedMaterial=slate;
        var volume=new GameObject("Finish").AddComponent<Volume>();volume.isGlobal=true;var look=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=look;look.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);var glare=look.Add<Bloom>(true);glare.intensity.Override(.35f);glare.threshold.Override(1.1f);
        var cam=new GameObject("Camera").AddComponent<Camera>();cam.nearClipPlane=.03f;cam.farClipPlane=size*20+10;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.012f,.013f,.016f);cam.fieldOfView=26;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;cam.GetUniversalAdditionalCameraData().antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var clay=new Material(Shader.Find("Universal Render Pipeline/Lit"));clay.SetColor("_BaseColor",new Color(.5f,.5f,.5f));clay.SetFloat("_Smoothness",.3f);clay.SetFloat("_Cull",0);
        var (bone,near)=Close(who);var joint=stone && stone.head?stone.head:body.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name==bone);
        var views=new List<(Vector3 way,Vector3 at,float reach)>{(new(.55f,.22f,1),at,size),(new(-1,.12f,.15f),at,size),(new(-.5f,.4f,-1),at,size)};
        if(joint)views.Add((Way(Arg("-closeway",".42,.10,1")),joint.position+Vector3.up*(who=="VigilSaint"?.12f:0),near*.5f));
        var sheet=new Texture2D(W*views.Count,H*2,TextureFormat.RGB24,false);var own=skins.Select(r=>r.sharedMaterials).ToArray();
        for(int row=0;row<2;row++)
        {
            for(int i=0;i<skins.Length;i++){skins[i].sharedMaterials=row==0?own[i].Select(m=>m && m.shader.name=="Dungeon/Lava"?m:clay).ToArray():own[i];if(row==0 && own[i].All(m=>m && m.shader.name=="Dungeon/Lava"))skins[i].enabled=false;else skins[i].enabled=true;}
            for(int i=0;i<views.Count;i++)
            {
                var v=views[i];float half=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad)*Mathf.Min(1,W/(float)H);
                cam.transform.position=v.at+v.way.normalized*(v.reach*1.02f/half);cam.transform.LookAt(v.at);
                var rt=RenderTexture.GetTemporary(W,H,32,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4);cam.targetTexture=rt;cam.Render();cam.Render();
                RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,W,H),W*i,H*(1-row));RenderTexture.active=null;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
            }
        }
        sheet.Apply();File.WriteAllBytes($"{to}/{who}_{pose[0]}.png",sheet.EncodeToPNG());
        Debug.Log($"CATHEDRAL studio {who} {pose[0]}: {box.size.x:0.00} x {box.size.y:0.00} x {box.size.z:0.00} m, {skins.Length} skins, lowest {box.min.y:0.00}");
    }
}
