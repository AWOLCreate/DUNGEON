using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// The class chest pieces and the three equipment sets, fitted to the body: Art/PhaseXII/special_armour.py's SpecialArmour.fbx goes into
// the prefabs these items have already, so items, shops, sets and saves keep pointing at the same assets.
//   <key>Model.prefab    a SkinnedMeshRenderer and an ArmorPiece, as StarterArtBuild.Armour makes them: WornArmor puts it on the wearer's
//                        own bones. It was a rigid block that WornGear held in front of the shoulders.
//   <key>Pickup.prefab   shows the same piece on the ground.
// Numbers and texts stay with StartGearBuild and EquipmentSetBuild, which call Fit when they are done, so running them again keeps these
// models. The pictures are the interface's: UiCheck.ItemIcons with -uiIconForce and the names of the pieces.
//   -executeMethod SpecialArmourBuild.Build
public static class SpecialArmourBuild
{
    const string Gear="Assets/Resources/Loadout/",Sets=Gear+"Sets/",Source=Gear+"SpecialArmour.fbx",Pictures="Assets/Resources/UI/ItemIcons/";
    public const int Count=20;
    public static IEnumerable<(string dir,string key,GearSlot slot)> Pieces()
    {
        foreach(var key in new[]{"Hauberk","Robe","Vestment","ThiefLeathers"})yield return (Gear,key,GearSlot.Chest);
        foreach(var set in new[]{"Sovereign","Hollowdeep","HollowHunter","Tidewarden"})
            foreach(var slot in new[]{GearSlot.Head,GearSlot.Chest,GearSlot.Hands,GearSlot.Feet})yield return (Sets,set+slot,slot);
    }
    public static void Build()
    {
        int made=Fit();
        Debug.Log($"SPECIAL armour built {made} of {Count}");
        if(Application.isBatchMode)EditorApplication.Exit(made==Count?0:1);
    }
    // Puts the fitted models on the items. Returns how many were done; whatever is missing is logged and left as it was.
    public static int Fit()
    {
        AssetDatabase.Refresh();
        var imp=AssetImporter.GetAtPath(Source) as ModelImporter;
        if(!imp){Debug.LogError("SPECIAL missing "+Source);return 0;}
        // Imported exactly as the body is, so every piece sits in the body mesh's own space.
        var body=(ModelImporter)AssetImporter.GetAtPath("Assets/CharacterValidation/DungeonMotion.fbx");
        imp.globalScale=body.globalScale;imp.useFileScale=body.useFileScale;imp.bakeAxisConversion=body.bakeAxisConversion;
        imp.importAnimation=false;imp.animationType=ModelImporterAnimationType.Generic;imp.avatarSetup=ModelImporterAvatarSetup.NoAvatar;
        imp.importBlendShapes=false;imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        imp.SaveAndReimport();
        var kit=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
        var skins=kit.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        int made=0;
        foreach(var (dir,key,slot) in Pieces())
        {
            var src=skins.FirstOrDefault(r=>r.name==key);
            var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(dir+key+".asset");
            if(!src || !item){Debug.LogError($"SPECIAL {key}: no {(src?"item":"model")}");continue;}
            var paints=src.sharedMaterials.Select(m=>Paint(m.name)).ToArray();
            var model=new GameObject(key+"Model");
            var smr=model.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh=src.sharedMesh;smr.sharedMaterials=paints;
            var piece=model.AddComponent<ArmorPiece>();
            piece.slot=slot;piece.bones=src.bones.Select(b=>b?b.name:"").ToArray();
            item.equippedModel=PrefabUtility.SaveAsPrefabAsset(model,dir+key+"Model.prefab");
            Object.DestroyImmediate(model);
            Ground(dir+key+"Pickup.prefab",kit,key,src);
            // The interface's own picture of it, once there is one: the two builders set theirs, drawn from the old blocks.
            var picture=AssetDatabase.LoadAssetAtPath<Texture2D>(Pictures+key+".png");
            if(picture)item.icon=picture;
            EditorUtility.SetDirty(item);
            Debug.Log($"SPECIAL {key} tris {src.sharedMesh.triangles.Length/3} bones {piece.bones.Length} materials {string.Join(", ",paints.Select(p=>p.name))}");
            made++;
        }
        AssetDatabase.SaveAssets();
        return made;
    }
    // Where a worn piece is this moment, in the world: its points as the body's bones carry them. (For the checks.)
    public static Bounds Extent(SkinnedMeshRenderer worn)
    {
        var mesh=new Mesh();worn.BakeMesh(mesh,true);
        var to=worn.transform.localToWorldMatrix;var v=mesh.vertices;
        var b=new Bounds(v.Length>0?to.MultiplyPoint3x4(v[0]):worn.transform.position,Vector3.zero);
        foreach(var p in v)b.Encapsulate(to.MultiplyPoint3x4(p));
        Object.DestroyImmediate(mesh);
        return b;
    }
    // The game's material of that name. Those of the starter armour are StarterArtBuild's.
    static Material Paint(string name)
    {
        name=name.Split(' ')[0].Split('.')[0];
        foreach(var dir in new[]{Gear,Sets}){var m=AssetDatabase.LoadAssetAtPath<Material>(dir+name+".mat");if(m)return m;}
        if(!name.StartsWith("Armour"))throw new Exception("SPECIAL no material "+name);
        return StarterArtBuild.Paint(name);
    }
    // What lies on the ground: the piece as it stands on a body, or, for gloves, the pair laid down side by side (<key>_Ground). The
    // item, the weight and the collider's kind of the pickup stay; the box is fitted to the new shape.
    static void Ground(string path,GameObject kit,string key,SkinnedMeshRenderer src)
    {
        var flat=kit.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f=>f.name==key+"_Ground");
        var from=flat?flat.transform:src.transform;var mesh=flat?flat.sharedMesh:src.sharedMesh;
        var paints=(flat?flat.GetComponent<MeshRenderer>().sharedMaterials:src.sharedMaterials).Select(m=>Paint(m.name)).ToArray();
        if(!AssetDatabase.LoadAssetAtPath<GameObject>(path)){Debug.LogError("SPECIAL no pickup "+path);return;}
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var old=root.transform.Find("Model");if(old)Object.DestroyImmediate(old.gameObject);
            var show=new GameObject("Model").transform;show.SetParent(root.transform,false);
            show.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;show.gameObject.AddComponent<MeshRenderer>().sharedMaterials=paints;
            // Turned and sized as the file itself has it (the body's import turn and scale).
            var rel=kit.transform.worldToLocalMatrix*from.localToWorldMatrix;
            show.localRotation=rel.rotation;show.localScale=rel.lossyScale;
            var turn=Matrix4x4.TRS(Vector3.zero,rel.rotation,rel.lossyScale);var b=mesh.bounds;
            var box=new Bounds(turn.MultiplyPoint3x4(b.center),Vector3.zero);
            for(int i=0;i<8;i++)box.Encapsulate(turn.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
            show.localPosition=-box.center;
            var c=root.GetComponent<BoxCollider>();if(c){c.center=Vector3.zero;c.size=Vector3.Max(box.size,new Vector3(.08f,.05f,.08f));}
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
}
