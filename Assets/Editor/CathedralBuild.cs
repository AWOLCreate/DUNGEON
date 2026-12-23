using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// The Drowned Cathedral: brings Art/Cathedral's kit into Unity, and lets a developer walk straight into the place.
//   Dungeon > Drowned Cathedral > Import kit        (batch: -executeMethod CathedralBuild.Import); then Import creatures (CathedralBestiary)
//   Dungeon > Drowned Cathedral > Walk on next Play (the next Play in DungeonScene is the cathedral, whatever the rank)
public static class CathedralBuild
{
    public const string Dir="Assets/Resources/World/Cathedral/";
    // What the builder and the sluice ask the kit for, beyond the pieces a CathedralShape names.
    public static readonly string[] Shell={"Court","Vault","Moss","Flags","Crypt","Rib","Crown","Seal","Vines","Sedge","Talus","FireCup","Kerb","Span","Glass","Pier","SluiceBase","SluiceWheel",
        "Floodgate","FloodgateLeaf","TollPost","TollBell","Undertow","Censer","CenserStand","Screen","ScreenBroken",
        // Art/Cathedral/more.py: what the tide works, the belfry's, the round window, and the chest and rune stone every destination uses.
        "TideGate","TideGauge","GaugeFloat","GaugeRing","Bier","BierLid","ChoirBell","Clapper","BellFrame","Ark","ArkDoor","ArkLamp","Timbers","Rose",
        "ChestBody","ChestLid","ChestLock","MimicLock","RuneStone","RuneCuts"};
    [System.Serializable] class Entry{public string hex="ff00ff",texture="";public float metres=1,metallic,smoothness=.2f,glow;}
    static Dictionary<string,Entry> Palette()
    {
        var found=new Dictionary<string,Entry>();
        foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText("Art/Cathedral/palette.json"),"\"([A-Za-z]+)\"\\s*:\\s*(\\{[^{}]*\\})"))
            found[m.Groups[1].Value]=JsonUtility.FromJson<Entry>(m.Groups[2].Value);
        return found;
    }
    static Texture2D Tex(string name,bool normal)
    {
        var path=Dir+"Textures/"+name+".png";
        if(!File.Exists(path))return null;
        if(AssetImporter.GetAtPath(path) is TextureImporter t && (t.textureType!=(normal?TextureImporterType.NormalMap:TextureImporterType.Default) || t.wrapMode!=TextureWrapMode.Repeat || t.maxTextureSize!=512))
        {
            t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;t.sRGBTexture=!normal;
            t.wrapMode=TextureWrapMode.Repeat;t.maxTextureSize=512;t.mipmapEnabled=true;t.anisoLevel=4;t.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Mat(string name)
    {
        var path=Dir+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        return m;
    }
    static Material Paint(string name,Entry e)
    {
        var m=Mat(name);
        ColorUtility.TryParseHtmlString("#"+e.hex,out var c);
        var albedo=string.IsNullOrEmpty(e.texture)?null:Tex(name,false);var bump=albedo?Tex(name+"_N",true):null;
        m.SetTexture("_BaseMap",albedo);m.SetColor("_BaseColor",albedo?Color.white:c);
        m.SetTexture("_BumpMap",bump);if(bump)m.EnableKeyword("_NORMALMAP");else m.DisableKeyword("_NORMALMAP");
        m.SetFloat("_Metallic",e.metallic);m.SetFloat("_Smoothness",e.smoothness);
        if(e.glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*e.glow);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
        else{m.DisableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
        m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    static void Water()
    {
        var m=Mat("Water");
        m.SetTexture("_BaseMap",Tex("Water",false));m.SetTexture("_BumpMap",Tex("Water_N",true));m.EnableKeyword("_NORMALMAP");
        m.SetTextureScale("_BaseMap",new Vector2(8,8));m.SetFloat("_BumpScale",.5f);
        m.SetColor("_BaseColor",new Color(.55f,.8f,.8f,.82f));m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.93f);
        // Transparent, both faces: a crouching eye may go under it.
        m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);
        m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;EditorUtility.SetDirty(m);
    }
    [MenuItem("Dungeon/Drowned Cathedral/Import kit")]
    public static void Import(){int bad=Bring();if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);}
    // What went wrong, counted.
    public static int Bring()
    {
        int errors=0;
        void Ok(bool pass,string what){if(!pass)errors++;Debug.Log((pass?"CATHEDRAL PASS ":"CATHEDRAL FAIL ")+what);}
        var sources=new[]{("Art/Cathedral/Cathedral.fbx","Kit.fbx","kit.py"),("Art/Cathedral/Additions.fbx","Kit2.fbx","more.py")};
        foreach(var (source,to,script) in sources)
        {
            if(!File.Exists(source)){Debug.LogError("CATHEDRAL FAIL no "+source+": run Art/Cathedral/"+script);return 1;}
            Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
            File.Copy(source,Dir+to,true);AssetDatabase.ImportAsset(Dir+to,ImportAssetOptions.ForceUpdate);
            var importer=(ModelImporter)AssetImporter.GetAtPath(Dir+to);
            if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
        }
        var palette=Palette();var paints=palette.ToDictionary(p=>p.Key,p=>Paint(p.Key,p.Value));Water();
        Material[] Dressed(MeshFilter f)=>f.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>paints.TryGetValue(m.name.Split('.')[0],out var p)?p:null).ToArray();
        var parts=sources.SelectMany(s=>AssetDatabase.LoadAssetAtPath<GameObject>(Dir+s.Item2).GetComponentsInChildren<MeshFilter>()).ToArray();
        var kit=new List<GameObject>();
        foreach(var near in parts.Where(f=>!f.name.EndsWith("_LOD1")))
        {
            var o=new GameObject(near.name);
            o.AddComponent<MeshFilter>().sharedMesh=near.sharedMesh;o.AddComponent<MeshRenderer>().sharedMaterials=Dressed(near);
            // What a rare creature wears stands in the creature's own space and goes with the other variants' (CreatureVariants).
            if(near.name.Contains("__")){o.GetComponent<MeshRenderer>().sharedMaterials=Dressed(near);PrefabUtility.SaveAsPrefabAsset(o,"Assets/Resources/Variants/"+o.name+".prefab");Object.DestroyImmediate(o);continue;}
            var far=parts.FirstOrDefault(f=>f.name==near.name+"_LOD1");
            if(far)HollowdeepArt.AddLod(o,far.sharedMesh,Dressed(far));
            kit.Add(PrefabUtility.SaveAsPrefabAsset(o,Dir+o.name+".prefab"));Object.DestroyImmediate(o);
        }
        var place=PhaseXWorld.Cathedral();
        place.biome.kit=kit.OrderBy(k=>k.name).ToArray();EditorUtility.SetDirty(place.biome);AssetDatabase.SaveAssets();
        var have=kit.Select(k=>k.name).ToHashSet();
        var want=Shell.Concat(CathedralRooms.Themes.SelectMany(t=>t).SelectMany(m=>new[]{(20,24),(34,34),(40,60)}.SelectMany(s=>CathedralRooms.Make(m,s.Item1,s.Item2,1).blocks)).Select(b=>b.key).Where(k=>k!="Wall" && !MarbleStatue.Is(k))).Distinct().ToArray();   // the marble saints come with the creatures
        Ok(want.All(have.Contains),$"the kit has every piece the rooms ask for ({kit.Count} pieces; missing {string.Join(",",want.Where(k=>!have.Contains(k)))})");
        Ok(kit.All(k=>k.GetComponent<MeshRenderer>().sharedMaterials.All(m=>m)),"every surface has a palette material");
        // Doorways, walls and floors keep Kista's footprint, because the generator lays them by it.
        var kista=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/Kista/Ruins.asset").biome.kit.Where(k=>k).ToDictionary(k=>k.name);
        foreach(var slot in new[]{"Court","Vault","Moss","Flags","Crypt","Rib","Crown","Seal"})
        {
            var a=kista[slot].GetComponentInChildren<MeshRenderer>().bounds.size;var c=kit.First(k=>k.name==slot).GetComponent<MeshRenderer>().bounds.size;
            Ok(Mathf.Abs(a.x-c.x)<.07f && Mathf.Abs(a.y-c.y)<.07f,$"{slot} matches the Kista slot ({c.x:0.00} x {c.y:0.00} against {a.x:0.00} x {a.y:0.00})");
        }
        place=PhaseXWorld.Cathedral();AssetDatabase.SaveAssets();
        Ok(place.Raisable,"the cathedral can be raised"+(place.Built?" and is on the expedition table":"; import its creatures to put it on the expedition table"));
        Debug.Log($"CATHEDRAL import: {errors} failures");return errors;
    }
    const string Walk="Cathedral.Walk";
    [MenuItem("Dungeon/Drowned Cathedral/Walk on next Play")]
    public static void Arm()
    {
        var d=AssetDatabase.LoadAssetAtPath<DestinationDefinition>("Assets/Resources/World/Cathedral.asset");
        if(!d || !d.Raisable){Debug.LogWarning("Import the kit first (Dungeon > Drowned Cathedral > Import kit).");return;}
        SessionState.SetBool(Walk,true);Debug.Log("The next Play in DungeonScene is the Drowned Cathedral.");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Go()
    {
        if(!SessionState.GetBool(Walk,false))return;
        SessionState.EraseBool(Walk);Select();
    }
    public static void Select()
    {
        typeof(DestinationDefinition).GetProperty("Selected").SetValue(null,DestinationDefinition.All().First(d=>d.id==CathedralPlan.Id));
        DestinationDefinition.IgnoreRank=true;
    }
}
