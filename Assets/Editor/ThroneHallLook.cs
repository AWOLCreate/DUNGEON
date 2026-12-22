using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

// The throne hall by itself, without the dungeon round it, in the mood the game gives it. For judging stone, light and fires;
// PhaseIIITest.SovereignLook films the fight in it.
//   Unity -batchmode -executeMethod ThroneHallLook.Shoot -out <folder> [-shots enter,throne] [-king 0_2_23.93] [-bright .5] [-wide 1600] [-tall 900]
public static class ThroneHallLook
{
    // From where, at what, how wide the lens. The door is at z -30, the throne at 24.
    static readonly (string name,Vector3 from,Vector3 at,float fov)[] Views=
    {
        ("enter",new(0,1.7f,-26.5f),new(0,5.2f,20),62),("mid",new(-3.5f,1.7f,-8),new(1.5f,4.6f,24),58),("floor",new(4,1.7f,-12),new(-2,.2f,2),58),("floorclose",new(1.5f,1.25f,-3),new(-.6f,0,.8f),50),("left",new(3,1.7f,-2),new(-19,4.5f,4),62),
        ("back",new(2.5f,3.7f,19),new(-.5f,5,-28),62),("throne",new(2.8f,3.4f,15.5f),new(0,4.6f,24.5f),46),("up",new(0,1.7f,-6),new(1,17,12),68),("aisle",new(16.5f,1.7f,-24),new(16.8f,3.2f,20),58),("door",new(-3.5f,1.8f,-17),new(.6f,5,-30),58),
        ("statue",new(-15.2f,1.7f,-6.8f),new(-19.8f,3.6f,-4.9f),46),("brazier",new(7.9f,1.7f,-2.2f),new(10,1.5f,0),36),("pier",new(9.2f,1.8f,4.2f),new(13,3,10),50),("wall",new(-16.4f,1.7f,9.8f),new(-20,2.6f,7.6f),52),
    };
    static string Arg(string name,string other){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static bool Has(string name)=>Environment.GetCommandLineArgs().Contains(name);
    static Vector3 To(string s){var q=s.Split('_').Select(float.Parse).ToArray();return new(q[0],q[1],q[2]);}
    public static void Shoot()
    {
        int code=0;
        try{if(Arg("-hall","")!="")ThroneHallImport.Run();Run();}catch(Exception e){Debug.LogException(e);code=1;}
        if(Application.isBatchMode)EditorApplication.Exit(code);
    }
    static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        string outTo=Arg("-out","Logs/Hall");Directory.CreateDirectory(outTo);
        // What WorldMood gives the throne at this brightness.
        var m=WorldMood.Regions["throne"];float bright=float.Parse(Arg("-bright","0.5")),dark=Mathf.Lerp(.08f,.4f,bright);
        Color Dim(Color c)=>new(Mathf.Max(c.r*dark,.008f),Mathf.Max(c.g*dark,.008f),Mathf.Max(c.b*dark,.01f));
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=Dim(m.sky);RenderSettings.ambientEquatorColor=Dim(m.equator);RenderSettings.ambientGroundColor=Dim(m.ground);RenderSettings.reflectionIntensity=dark*.5f;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=m.fog*dark*.8f;RenderSettings.fogDensity=m.fogDensity*1.8f;
        var key=new GameObject("Key").AddComponent<Light>();key.type=LightType.Directional;key.color=m.sun;key.intensity=0;key.shadows=LightShadows.Soft;key.transform.rotation=Quaternion.Euler(48,-32,0);RenderSettings.sun=key;
        var volume=new GameObject("Finish").AddComponent<Volume>();volume.isGlobal=true;var look=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=look;
        look.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);var b=look.Add<Bloom>(true);b.intensity.Override(m.bloom);b.threshold.Override(1.05f);b.scatter.Override(.68f);
        var c=look.Add<ColorAdjustments>(true);c.contrast.Override(m.contrast);c.saturation.Override(m.saturation);c.colorFilter.Override(m.filter);c.postExposure.Override(m.exposure+(bright-.5f)*1.2f+float.Parse(Arg("-exposure","0")));var v=look.Add<Vignette>(true);v.intensity.Override(m.vignette);v.color.Override(m.vignetteTint);v.smoothness.Override(.42f);
        var room=new GameObject("Hall").transform;var watch=System.Diagnostics.Stopwatch.StartNew();var hall=ThroneHall.Raise(room);Debug.Log($"HALL raised in {watch.ElapsedMilliseconds} ms, {room.childCount} children, {hall.lamps.Count} lamps");
        if(!Has("-unlent"))
        {
            RenderSettings.ambientSkyColor=ThroneHall.Lend(Dim(m.sky),0);RenderSettings.ambientEquatorColor=ThroneHall.Lend(Dim(m.equator),1);RenderSettings.ambientGroundColor=ThroneHall.Lend(Dim(m.ground),2);
            var seen=new Color[3];RenderSettings.ambientProbe.Evaluate(new[]{Vector3.up,Vector3.right,Vector3.down},seen);Debug.Log($"HALL lends {ThroneHall.Lent[0].linear} {ThroneHall.Lent[1].linear} {ThroneHall.Lent[2].linear}, bodies take {seen[0]} {seen[1]} {seen[2]}");
        }
        if(Arg("-king","")!="")
        {
            var king=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Kista/Armour.prefab"));king.transform.position=To(Arg("-king",""));king.transform.rotation=Quaternion.Euler(0,float.Parse(Arg("-turn","180")),0);
            var pose=Arg("-pose","Idle@0").Split('@');AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Kista/Sovereign.fbx").OfType<AnimationClip>().First(x=>x.name.Split('|')[^1]==pose[0]).SampleAnimation(king,float.Parse(pose[1]));
            foreach(var r in king.GetComponentsInChildren<Renderer>(true))if(r.name is "Socket" or "Ember" or "Edge")r.enabled=false;
            var glow=SovereignLight.On(king);glow.Eyes=1;var tick=typeof(SovereignLight).GetMethod("LateUpdate",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);for(int i=0;i<3;i++)tick.Invoke(glow,null);typeof(ThroneHall).GetMethod("LateUpdate",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(hall,null);
        }
        var cam=new GameObject("Camera").AddComponent<Camera>();cam.nearClipPlane=.1f;cam.farClipPlane=200;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Has("-holes")?Color.magenta:Color.black;cam.GetUniversalAdditionalCameraData().renderPostProcessing=!Has("-plain");
        // The faint sight at the player's own eyes (WorldMood.Near).
        var near=new GameObject("NearSight").AddComponent<Light>();near.transform.SetParent(cam.transform,false);near.transform.localPosition=new Vector3(0,.2f,.1f);near.type=LightType.Spot;near.spotAngle=164;near.innerSpotAngle=90;near.color=new Color(.62f,.66f,.78f);near.range=5.5f;near.intensity=1.3f*Mathf.Lerp(.18f,.45f,bright);ShadowBudget.Fill.Add(near);
        // As in play: the light from all round with its direction (WorldMood.Apply), and the nearest lamps throwing shadows.
        if(!Has("-unlent")){RenderSettings.ambientMode=AmbientMode.Custom;RenderSettings.ambientProbe=hall.Around();}
        int wide=int.Parse(Arg("-wide","1600")),tall=int.Parse(Arg("-tall","900"));
        foreach(var name in Arg("-shots","enter,throne,floor,left,up,brazier").Split(','))
        {
            var own=name.Split(':');var w=own.Length==4?(name:own[0],from:To(own[1]),at:To(own[2]),fov:float.Parse(own[3])):Views.First(x=>x.name==name);
            cam.transform.SetPositionAndRotation(w.from,Quaternion.LookRotation(w.at-w.from));cam.fieldOfView=w.fov;cam.aspect=(float)wide/tall;near.transform.rotation=Quaternion.LookRotation(Vector3.down,cam.transform.forward+cam.transform.up*.01f);ShadowBudget.Settle(cam);
            var rt=new RenderTexture(wide*2,tall*2,32,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);cam.targetTexture=rt;cam.Render();cam.Render();
            var small=RenderTexture.GetTemporary(wide,tall,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);Graphics.Blit(rt,small);
            var last=RenderTexture.active;RenderTexture.active=small;var pic=new Texture2D(wide,tall,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,wide,tall),0,0);pic.Apply();RenderTexture.active=last;
            File.WriteAllBytes($"{outTo}/{own[0]}.png",pic.EncodeToPNG());cam.targetTexture=null;RenderTexture.ReleaseTemporary(small);Object.DestroyImmediate(rt);Object.DestroyImmediate(pic);Debug.Log("HALL look "+own[0]);
        }
    }
}
