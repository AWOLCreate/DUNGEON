using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Stylised effects (SpellVisual): import settings for the Blender kit, and a review that stages every effect
// at three moments of its life and photographs it.
//   -executeMethod VfxReview.Import    once after Art/PhaseVIII/vfx.py has written new files
//   -executeMethod VfxReview.Shots     writes Logs/Combat/Hunt/Vfx*.png and prints "VFX results N checks, M failures"
[InitializeOnLoad]
public static class VfxReview
{
    const string Key="Dungeon.VfxReview";
    static IEnumerator job;
    static int checks,fails;
    static VfxReview(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Import()
    {
        AssetDatabase.Refresh();
        var tex=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Vfx/VfxMasks.png");
        tex.sRGBTexture=false;tex.wrapMode=TextureWrapMode.Repeat;tex.mipmapEnabled=true;tex.filterMode=FilterMode.Bilinear;
        tex.textureCompression=TextureImporterCompression.Uncompressed;tex.alphaSource=TextureImporterAlphaSource.None;
        tex.SaveAndReimport();
        var fbx=(ModelImporter)AssetImporter.GetAtPath("Assets/Resources/Vfx/VfxKit.fbx");
        fbx.materialImportMode=ModelImporterMaterialImportMode.None;fbx.importAnimation=false;fbx.importCameras=false;fbx.importLights=false;
        fbx.isReadable=false;fbx.SaveAndReimport();
        var meshes=AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Vfx/VfxKit.fbx").OfType<Mesh>().Select(m=>$"{m.name} {m.vertexCount}v {m.bounds.size}").ToArray();
        Debug.Log("VFX import: "+string.Join(" | ",meshes));
        if(Application.isBatchMode)EditorApplication.Exit(meshes.Length>=7?0:1);
    }
    public static void Shots()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("VFX FAIL "+what);}else Debug.Log("VFX ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Run();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"VFX results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerator Run()
    {
        foreach(var _ in TrialWait.Seconds(.7f))yield return null; // settle after the load on game time (Art/QA/FRAME_WAITS.md)
        Ok(SpellVisual.Ready,"the effect surface, masks and kit load from Resources");
        var names=SpellVisual.KitMeshes.OrderBy(n=>n).ToArray();
        Ok(new[]{"Crescent","Crown","Disc","Funnel","Helix","Shell","Tube"}.All(names.Contains),$"the Blender kit holds all seven meshes ({string.Join(", ",names)})");
        var shader=Resources.Load<Shader>("Vfx/StylizedVfx");
        Ok(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"the surface compiles for this renderer");
        // A dark stage well away from the camp.
        var origin=new Vector3(300,40,300);
        var stage=new GameObject("Vfx stage").transform;
        void Slab(Vector3 at,Vector3 size,Color c)
        {
            var s=GameObject.CreatePrimitive(PrimitiveType.Cube);s.transform.SetParent(stage);s.transform.position=origin+at;s.transform.localScale=size;
            var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.color=c;s.GetComponent<Renderer>().sharedMaterial=m;
        }
        Slab(new(0,-.5f,0),new(60,1,30),new Color(.07f,.07f,.09f));
        Slab(new(0,8,12),new(60,18,1),new Color(.035f,.035f,.05f));
        var fire=new Color(1,.45f,.1f);var frost=new Color(.4f,.8f,1);var holy=new Color(1,.88f,.45f);var arcane=new Color(.62f,.45f,1);var blood=new Color(.9f,.15f,.2f);
        var cam=new GameObject("Vfx camera").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=38;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.02f,.02f,.03f);
        int before=SpellVisual.Made;
        foreach(var age in new[]{.12f,.42f,.78f})
        {
            SpellVisual.TestAge=age;
            var made=new System.Collections.Generic.List<SpellVisual>();
            var carrier=new GameObject("Orb carrier").transform;carrier.position=origin+new Vector3(-1.2f,1.3f,0);
            // Row one: things that happen in a moment.
            made.Add(SpellVisual.Burst(origin+new Vector3(-7,1.1f,0),fire,1.6f));
            made.Add(SpellVisual.Burst(origin+new Vector3(-4,.05f,0),arcane,1.1f,.45f,Vector3.up));
            made.Add(SpellVisual.Orb(carrier,fire,.34f));
            made.Add(SpellVisual.Gather(null,origin+new Vector3(.6f,1.3f,0),arcane,.6f));
            made.Add(SpellVisual.Slash(origin+new Vector3(3.2f,1.1f,0),Vector3.back,new Color(.9f,.92f,1),1.5f));
            made.Add(SpellVisual.Wave(origin+new Vector3(7,0,0),blood,2.2f));
            made.Add(SpellVisual.Impact(origin+new Vector3(5,1.4f,0),Vector3.back,new Color(1,.62f,.3f),1.4f));
            for(int i=0;i<3;i++)yield return null;
            Ok(made.All(m=>m && m.Layers>=2),$"every momentary effect is built from two or more layers at age {age}");
            cam.transform.position=origin+new Vector3(0,3.6f,-19);cam.transform.rotation=Quaternion.LookRotation(origin+new Vector3(0,1,0)-cam.transform.position);
            CombatLabCheck.Capture(cam,$"Hunt/VfxMoment{Mathf.RoundToInt(age*100):00}",origin,999,1);
            // A weapon's impact, close, as the striker sees it.
            cam.transform.position=origin+new Vector3(5,1.6f,-2.2f);cam.transform.rotation=Quaternion.LookRotation(origin+new Vector3(5,1.4f,0)-cam.transform.position);
            CombatLabCheck.Capture(cam,$"Hunt/VfxImpact{Mathf.RoundToInt(age*100):00}",origin,999,1);
            foreach(var m in made)if(m)UnityEngine.Object.Destroy(m.gameObject);
            UnityEngine.Object.Destroy(carrier.gameObject);
            made.Clear();
            yield return null;
            // Row two: things that stand.
            made.Add(SpellVisual.Zone(origin+new Vector3(-7,0,0),holy,2.4f));
            made.Add(SpellVisual.Zone(origin+new Vector3(-1.5f,0,0),arcane,2.4f,true));
            made.Add(SpellVisual.Pillar(origin+new Vector3(3,0,0),holy,.7f,2.8f));
            made.Add(SpellVisual.Nova(origin+new Vector3(7.5f,0,0),frost,2.6f));
            for(int i=0;i<3;i++)yield return null;
            Ok(made.All(m=>m && m.Layers>=3),$"every standing effect is built from three or more layers at age {age}");
            cam.transform.position=origin+new Vector3(0,6.5f,-19);cam.transform.rotation=Quaternion.LookRotation(origin+new Vector3(0,.8f,0)-cam.transform.position);
            CombatLabCheck.Capture(cam,$"Hunt/VfxStanding{Mathf.RoundToInt(age*100):00}",origin,999,1);
            foreach(var m in made)if(m)UnityEngine.Object.Destroy(m.gameObject);
            yield return null;
        }
        Ok(SpellVisual.Made-before==33,$"thirty-three effects were made for the review ({SpellVisual.Made-before})");
        // Lifetime: a momentary effect removes itself; a held one stays until ended, then dissolves and goes.
        SpellVisual.TestAge=-1;
        yield return null;
        int alive=SpellVisual.Alive;
        var burst=SpellVisual.Burst(origin+Vector3.up,fire,1,.3f);
        var zone=SpellVisual.Zone(origin,holy,2);
        for(float until=Time.time+.8f;Time.time<until;)yield return null;
        Ok(!burst && zone,"a burst cleans itself up; a zone stays while it is held");
        zone.End();
        for(float until=Time.time+.9f;Time.time<until;)yield return null;
        Ok(!zone && SpellVisual.Alive==alive,$"an ended zone dissolves and is removed, leaving nothing behind ({SpellVisual.Alive-alive} left)");
        UnityEngine.Object.Destroy(stage.gameObject);
    }
}
