using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

// The Last Sovereign on a turntable, without the game round him: any clip at any second, from any side, in his own materials
// or in one plain gray, under the light of his hall. For judging the model and its surfaces; SovereignLook films the fight.
//   Unity -batchmode -executeMethod SovereignStudio.Shoot [-shots front,face] [-pose Idle@0] [-stage 2] [-gray] [-out Logs/Studio] [-wide 900] [-tall 1100]
public static class SovereignStudio
{
    const string Home="Assets/Resources/Kista/",Deep=Home+"Sovereign/";
    // From where, at what, how wide the lens.
    static readonly (string name,Vector3 from,Vector3 at,float fov)[] Views=
    {
        ("front",new(4.6f,2.6f,11.2f),new(.1f,2.80f,0),30),("left",new(-7.4f,2.6f,9.4f),new(0,2.80f,0),30),("side",new(12f,2.6f,1.2f),new(0,2.80f,.2f),30),("back",new(4.2f,3.2f,-11.6f),new(0,2.80f,0),30),("eye",new(.6f,1.7f,5.2f),new(0,3.3f,0),52),
        ("bust",new(1.7f,4.5f,5.2f),new(0,4.45f,0),32),("chest",new(.9f,4.35f,3.9f),new(0,3.95f,.3f),27),
        // Those with a bone follow it: from and at are measured from there.
        ("face@Visor",new(.45f,-.15f,2.7f),new(0,.02f,0),24),("facelow@Visor",new(.5f,-1.6f,2.4f),new(0,.02f,0),24),("guard@HandR",new(1.7f,-.2f,1.6f),new(.1f,-.35f,.25f),30),("sword@HandR",new(5.2f,1.4f,4.4f),new(.55f,-1.0f,1.1f),32),("pommel@HandR",new(1.0f,.7f,-.6f),new(-.1f,.28f,-.2f),26),("belt",new(.8f,3.3f,3.6f),new(0,3.0f,.3f),24),("armback",new(3.2f,3.8f,-3.4f),new(1.1f,3.6f,0),26),("blade",default,default,30),("collar@Visor",new(.7f,.25f,2.3f),new(0,-.42f,-.1f),24),("faceside@Visor",new(2.6f,0,.6f),new(0,.02f,0),24),("stone@Core",new(.35f,.15f,1.6f),new(0,0,0),17),("hand@HandR",new(1.3f,.25f,1.5f),new(0,0,0),24),("handin@HandR",new(-1.0f,.15f,1.7f),new(0,0,0),24),("lefthand@HandL",new(-1.2f,.25f,1.5f),new(0,-.05f,0),24),("knee@ShinL",new(-.5f,.4f,2.4f),new(0,0,0),28),("legs",new(2.4f,1.7f,5.6f),new(0,1.35f,0),29),("foot",new(1.9f,.9f,3.2f),new(.7f,.35f,.1f),22),("capeback",new(-2.4f,3.1f,-7.4f),new(0,2.6f,-.4f),33),("low",new(1.9f,.7f,6.4f),new(0,3.0f,0),42),
    };
    static string Arg(string name,string other){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static bool Has(string name)=>Environment.GetCommandLineArgs().Contains(name);
    public static void Shoot()
    {
        int code=0;
        try{Run();}catch(Exception e){Debug.LogException(e);code=1;}
        if(Application.isBatchMode)EditorApplication.Exit(code);
    }
    static Light Lamp(LightType type,Vector3 at,Vector3 to,float power,float range,Color c,bool shadow=false)
    {
        var l=new GameObject("Lamp").AddComponent<Light>();l.type=type;l.intensity=power;l.range=range;l.spotAngle=75;l.color=c;l.shadows=shadow?LightShadows.Soft:LightShadows.None;
        l.transform.SetPositionAndRotation(at,Quaternion.LookRotation(to-at));return l;
    }
    static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        string outTo=Arg("-out","Logs/Studio");Directory.CreateDirectory(outTo);
        bool gray=Has("-gray"),two=Arg("-stage","1")=="2",plain=Has("-daylight");
        RenderSettings.ambientMode=AmbientMode.Trilight;float dark=plain?3:1;
        RenderSettings.ambientSkyColor=new Color32(0x1e,0x2a,0x42,255)*(Color)new Color(dark,dark,dark);RenderSettings.ambientEquatorColor=new Color32(0x15,0x1c,0x2e,255)*(Color)new Color(dark,dark,dark);RenderSettings.ambientGroundColor=new Color32(0x07,0x08,0x0e,255)*(Color)new Color(dark,dark,dark);
        RenderSettings.ambientIntensity=1;RenderSettings.reflectionIntensity=.3f;RenderSettings.fog=false;DynamicGI.UpdateEnvironment();
        // The hall's key, his own cold sheen, one brazier to either side and a rim from the windows behind.
        Lamp(LightType.Directional,new(3,9,6),Vector3.zero,.5f,0,new Color32(0xc8,0xd8,0xff,255),true);
        Lamp(LightType.Spot,new(-5.5f,7.5f,-5),new(0,3.2f,0),float.Parse(Arg("-rim","60")),24,new Color(.70f,.84f,1),true);
        Lamp(LightType.Point,new(5.5f,2.2f,3.5f),Vector3.zero,6,9,new Color(.35f,.62f,1));Lamp(LightType.Point,new(-5.5f,2.2f,3.5f),Vector3.zero,6,9,new Color(.35f,.62f,1));
        if(plain || gray){Lamp(LightType.Spot,new(6,7,9),new(0,2.8f,0),110,30,new Color(1,.97f,.92f),true);Lamp(LightType.Spot,new(-7,4,8),new(0,2.8f,0),45,30,new Color(.9f,.95f,1));}
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.localScale=Vector3.one*4;var slate=new Material(Shader.Find("Universal Render Pipeline/Lit"));slate.SetColor("_BaseColor",new Color(.13f,.14f,.17f));slate.SetFloat("_Smoothness",.35f);floor.GetComponent<Renderer>().sharedMaterial=slate;

        var pose=Arg("-pose","Idle@0").Split('@');string clip=pose[0];float at=pose.Length>1?float.Parse(pose[1]):0;
        var move=AssetDatabase.LoadAllAssetsAtPath(Home+"Sovereign.fbx").OfType<AnimationClip>().First(c=>c.name.Split('|')[^1]==clip);
        var king=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Home+"Armour.prefab"));
        // Out of the game his cloth hangs from its bones: only the hall makes it live.
        foreach(var r in king.GetComponentsInChildren<Renderer>(true))
        {
            if(r.name=="Sapphire")r.enabled=!two;
            if(r.name is "Socket" or "Ember" or "Edge")r.enabled=two;
        }
        move.SampleAnimation(king,at);
        // His own lights, as the game sets them.
        var glow=SovereignLight.On(king);glow.Eyes=1;if(two)glow.Ignite(false);
        var tick=typeof(SovereignLight).GetMethod("LateUpdate",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        if(Arg("-crawl","")!="")glow.Crawl(float.Parse(Arg("-crawl","1")));
        for(int i=0;i<3;i++)tick.Invoke(glow,null);
        // Out of the game nothing carries the splinters to the blade.
        foreach(var r in king.GetComponentsInChildren<Renderer>())if(r.name.StartsWith("Sapphire piece"))r.enabled=false;
        foreach(var p in king.GetComponentsInChildren<ParticleSystem>()){p.useAutoRandomSeed=false;p.Simulate(1.3f,false,true);}
        if(gray)
        {
            var clay=new Material(Shader.Find("Universal Render Pipeline/Lit"));clay.SetColor("_BaseColor",new Color(.52f,.52f,.52f));clay.SetFloat("_Smoothness",.32f);
            foreach(var r in king.GetComponentsInChildren<Renderer>(true))if(r.name!="Gaze")r.sharedMaterials=r.sharedMaterials.Select(_=>clay).ToArray();
        }
        var volume=new GameObject("Finish").AddComponent<Volume>();volume.isGlobal=true;var look=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=look;
        look.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        if(!gray){var b=look.Add<Bloom>(true);b.intensity.Override(1.0f);b.threshold.Override(1.05f);b.scatter.Override(.6f);var c=look.Add<ColorAdjustments>(true);c.contrast.Override(plain?8:20);c.postExposure.Override(plain?.1f:.25f);}
        var cam=new GameObject("Camera").AddComponent<Camera>();cam.nearClipPlane=.1f;cam.farClipPlane=80;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=gray?new Color(.23f,.23f,.24f):plain?new Color(.12f,.13f,.15f):new Color(.012f,.017f,.030f);cam.allowHDR=true;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        int wide=int.Parse(Arg("-wide","900")),tall=int.Parse(Arg("-tall","1100"));var asked=Arg("-shots","front,back,bust,face,chest,stone,hand,legs").Split(',');
        Vector3 Bone(string n)=>king.GetComponentsInChildren<Transform>().First(t=>t.name==n).position;
        foreach(var name in asked)
        {
            // Any other look: name:bone:from x_y_z:at x_y_z:lens
            var own=name.Split(':');Vector3 To(string s){var q=s.Split('_').Select(float.Parse).ToArray();return new(q[0],q[1],q[2]);}
            (string name,Vector3 from,Vector3 at,float fov) v=own.Length==5?(own[0]+"@"+own[1],To(own[2]),To(own[3]),float.Parse(own[4])):Views.First(x=>x.name.Split('@')[0]==name);if(v.name.Contains('@')){var o=Bone(v.name.Split('@')[1]);v.from+=o;v.at+=o;}
            if(name=="blade"){v.at=Vector3.Lerp(Bone("Guard"),Bone("Tip"),.42f);v.from=v.at+new Vector3(3.2f,1.1f,5.4f);v.fov=30;}
            cam.transform.SetPositionAndRotation(v.from,Quaternion.LookRotation(v.at-v.from));cam.fieldOfView=v.fov;
            var rt=new RenderTexture(wide*2,tall*2,32,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);cam.targetTexture=rt;cam.Render();cam.Render();
            var small=RenderTexture.GetTemporary(wide,tall,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);Graphics.Blit(rt,small);
            var last=RenderTexture.active;RenderTexture.active=small;var pic=new Texture2D(wide,tall,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,wide,tall),0,0);pic.Apply();RenderTexture.active=last;
            File.WriteAllBytes($"{outTo}/{own[0]}.png",pic.EncodeToPNG());cam.targetTexture=null;RenderTexture.ReleaseTemporary(small);Object.DestroyImmediate(rt);Object.DestroyImmediate(pic);Debug.Log("STUDIO "+name);
        }
    }
}
