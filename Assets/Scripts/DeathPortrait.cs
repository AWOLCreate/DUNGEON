using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// The picture of the fallen character on the death screen: their own body and look, drawn once in the moment of death on a
// stage far below the world, head and shoulders, turned a little aside, cut out so it stands before the ember sky. The helm is
// left off so the face is seen; the rest of what they wore is on. The body lies as a ragdoll by then, so the copy stands in
// the model's own rest pose with the arms let down. The drawn eyes are as the game leaves the dead: crossed out.
public static class DeathPortrait
{
    public static Texture2D Face {get;private set;}
    const int Layer=GearPreview.Layer,Width=1296,Height=1080;
    static readonly Vector3 Stage=new(0,-12600,0);
    public static float Turn=-20,Tip=4,Lens=20;

    // The ember sky of the game over cutaway's face shot, without the drawn silhouette: its own colours, read off a grid.
    static Texture2D sky;
    static readonly int[] ember=
    {
        0x7D422E,0xA55D3A,0xD27B48,0xE5884E,0xEC8C50,
        0x8B492E,0xB2623A,0xDD7F48,0xF18C4E,0xF79050,
        0x964A2B,0xBA6036,0xE37E44,0xF68B4A,0xFC8F4C,
        0x994828,0xB65A32,0xDC7640,0xED8143,0xF48545,
        0x9D4726,0xB55730,0xD16A36,0xDD723A,0xE2763B,
        0xA84B24,0xB5532A,0xC45D2D,0xCC6330,0xCF6531,
        0xB24D22,0xB85125,0xBE5526,0xC35828,0xC55928,
        0xC05122,0xC35423,0xC55524,0xC65624,0xC75624,
        0xD15923,0xD05923,0xCE5823,0xCC5723,0xCB5723
    };
    public static Texture2D Sky
    {
        get
        {
            if(sky)return sky;
            const int cols=5,rows=9,w=128,h=192;
            sky=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Ember sky",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            var px=new Color[w*h];
            Color At(int c,int r)=>UiGuild.Hex(ember[Mathf.Clamp(r,0,rows-1)*cols+Mathf.Clamp(c,0,cols-1)]);
            // Two passes of a smooth cubic, so the grid does not show.
            static Color Cubic(Color a,Color b,Color c,Color d,float t)=>.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float u=x/(w-1f)*(cols-1),v=(1-y/(h-1f))*(rows-1);int i=Mathf.Min((int)u,cols-2),j=Mathf.Min((int)v,rows-2);u-=i;v-=j;
                Color Row(int r)=>Cubic(At(i-1,r),At(i,r),At(i+1,r),At(i+2,r),u);
                var c=Cubic(Row(j-1),Row(j),Row(j+1),Row(j+2),v);c.a=1;px[y*w+x]=c;
            }
            sky.SetPixels(px);sky.Apply(false,true);
            return sky;
        }
    }
    public static void Release(){if(Face)Object.Destroy(Face);Face=null;}

    // Draws the picture. False when there is no body to draw (the screen is then shown without one).
    public static bool Take(GameObject player)
    {
        Release();
        var visual=player?player.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual"):null;
        if(!visual)return false;
        if(player.TryGetComponent<Health>(out var life))life.EndDamageFlash();
        foreach(var eyes in visual.GetComponentsInChildren<EyeActor>(true))eyes.Redraw();
        var root=new GameObject("Death portrait");root.SetActive(false);root.transform.position=Stage;
        RenderTexture rt=null;
        try
        {
            var clone=Object.Instantiate(visual.gameObject,root.transform,false);
            LookLayers.Copied(visual,clone.transform);
            clone.transform.localPosition=Vector3.zero;clone.transform.localRotation=Quaternion.identity;
            var skin=clone.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.sharedMesh && !r.name.StartsWith("Armour ") && !r.name.StartsWith("Look "));
            if(!skin)return false;
            // Only the picture is wanted: nothing on the copy runs, falls, sounds or shines. (It never wakes, so its order is free.)
            foreach(var t in clone.GetComponentsInChildren<Transform>(true).ToList())
                if(t && (t.name=="Cut trace" || (t.name is "RightGrip" or "LeftGrip" or "HipCarry" or "BackCarry") && t.childCount>0))
                    if(t.name=="Cut trace")Object.DestroyImmediate(t.gameObject);
                    else for(int i=t.childCount-1;i>=0;i--)Object.DestroyImmediate(t.GetChild(i).gameObject);
            foreach(var c in clone.GetComponentsInChildren<Component>(true).Reverse())
                if(c is MonoBehaviour || c is Animator || c is Joint || c is AudioSource || c is ParticleSystem)Object.DestroyImmediate(c);
            foreach(var c in clone.GetComponentsInChildren<Component>(true))
                if(c is Collider || c is Rigidbody || c is Light)Object.DestroyImmediate(c);
            var worn=player.GetComponent<WornArmor>();
            var helm=worn && worn.Worn.TryGetValue(GearSlot.Head,out var h) && h?h.name:null;
            if(helm!=null)foreach(var r in clone.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(r.name==helm)r.gameObject.SetActive(false);
            LookLayers.Settle(skin.transform.parent,slot=>slot!=GearSlot.Head && worn && worn.Wearing(slot) is ItemDefinition d?d.equippedModel.name:null);
            foreach(var r in clone.GetComponentsInChildren<Renderer>(true))
            {
                r.forceRenderingOff=false;r.enabled=!(r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer);r.shadowCastingMode=ShadowCastingMode.On;
                if(r is SkinnedMeshRenderer s)s.updateWhenOffscreen=true;
            }
            Stand(skin);
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=Layer;
            root.SetActive(true);

            // ---- the camera and its lights. The body looks along the visual's own forward.
            var head=skin.bones.FirstOrDefault(b=>b && b.name.ToLowerInvariant().EndsWith("head"));
            var at=head?head.position:Stage+Vector3.up*1.6f;
            var forward=clone.transform.forward;
            var look=Quaternion.AngleAxis(Turn,Vector3.up)*forward;
            var cam=new GameObject("Lens").AddComponent<Camera>();cam.transform.SetParent(root.transform,false);
            cam.enabled=false;cam.cullingMask=1<<Layer;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
            cam.fieldOfView=Lens;cam.nearClipPlane=.05f;cam.farClipPlane=12;cam.allowHDR=false;
            rt=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32){name="Death portrait",antiAliasing=8};cam.targetTexture=rt;
            float high=1.08f,away=high*.5f/Mathf.Tan(Lens*.5f*Mathf.Deg2Rad);      // metres of the picture's height
            var aim=at+Vector3.up*.185f;
            cam.transform.position=aim+Quaternion.AngleAxis(-Tip,Vector3.Cross(Vector3.up,look))*look*away;
            cam.transform.LookAt(aim);
            var right=cam.transform.right;var back=cam.transform.forward;
            void Lamp(Vector3 from,Color c,float power)
            {
                var l=new GameObject("Light").AddComponent<Light>();l.transform.SetParent(root.transform,false);l.transform.position=at+from;
                l.type=LightType.Point;l.range=5;l.color=c;l.intensity=power;l.shadows=LightShadows.None;l.cullingMask=1<<Layer;
            }
            Lamp(right*-.7f+Vector3.up*.45f-back*1.1f,new Color(1,.86f,.7f),1.5f);       // the face, soft and warm
            Lamp(right*.95f+Vector3.up*.35f+back*.55f,new Color(1,.55f,.22f),4.5f);      // the ember behind, along the far edge
            Lamp(right*-.95f+Vector3.up*.6f+back*.6f,new Color(1,.45f,.2f),1.8f);

            // The world's fog and sky light stay out of the picture.
            bool fog=RenderSettings.fog;var mode=RenderSettings.ambientMode;var probe=RenderSettings.ambientProbe;var flat=RenderSettings.ambientLight;
            try
            {
                RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.2f,.13f,.11f);
                cam.Render();
            }
            finally{RenderSettings.fog=fog;RenderSettings.ambientMode=mode;RenderSettings.ambientLight=flat;RenderSettings.ambientProbe=probe;}
            Face=Cut(rt);
            return true;
        }
        catch(System.Exception e){Debug.LogWarning("Death portrait: "+e.Message);return false;}
        finally{if(rt){rt.Release();Object.Destroy(rt);}Object.Destroy(root);}
    }
    // The model's rest pose, from its bind poses, with the arms let down from it.
    static void Stand(SkinnedMeshRenderer skin)
    {
        var binds=skin.sharedMesh.bindposes;var bones=skin.bones;var place=skin.transform.localToWorldMatrix;
        // Parents first, so that each bone lands where its own bind pose says.
        foreach(var i in Enumerable.Range(0,Mathf.Min(binds.Length,bones.Length)).Where(i=>bones[i]).OrderBy(i=>Depth(bones[i])))
        {
            var m=place*binds[i].inverse;
            bones[i].SetPositionAndRotation(m.GetColumn(3),m.rotation);
        }
        Transform Bone(params string[] names)=>bones.FirstOrDefault(b=>b && names.Contains(b.name.ToLowerInvariant().Replace("mixamorig:","").Replace("_","").Replace(".","")));
        foreach(var (arm,fore) in new[]{(Bone("leftarm","leftupperarm","upperarml","lupperarm"),Bone("leftforearm","leftlowerarm","lowerarml","forearml")),(Bone("rightarm","rightupperarm","upperarmr","rupperarm"),Bone("rightforearm","rightlowerarm","lowerarmr","forearmr"))})
        {
            if(!arm || !fore)continue;
            var now=(fore.position-arm.position).normalized;var side=Vector3.ProjectOnPlane(now,Vector3.up).normalized;
            arm.rotation=Quaternion.FromToRotation(now,(Vector3.down+side*.28f).normalized)*arm.rotation;
        }
    }
    static int Depth(Transform t){int n=0;for(;t;t=t.parent)n++;return n;}
    // Out of the render: straight edges against any background (the camera leaves colours already dimmed by their own coverage).
    static Texture2D Cut(RenderTexture rt)
    {
        var was=RenderTexture.active;RenderTexture.active=rt;
        var t=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false){name="Death portrait",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
        t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);RenderTexture.active=was;
        var px=t.GetPixels32();
        for(int i=0;i<px.Length;i++)
        {
            var c=px[i];if(c.a==0 || c.a==255)continue;
            float k=1/Mathf.LinearToGammaSpace(c.a/255f);
            px[i]=new Color32((byte)Mathf.Min(255,c.r*k),(byte)Mathf.Min(255,c.g*k),(byte)Mathf.Min(255,c.b*k),c.a);
        }
        t.SetPixels32(px);t.Apply(false,true);
        return t;
    }
}
