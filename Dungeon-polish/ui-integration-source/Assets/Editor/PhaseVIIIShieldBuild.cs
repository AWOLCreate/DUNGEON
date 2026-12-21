using UnityEditor;
using UnityEngine;

// The Knight's Ward had no model in the hand: the shield could be bashed with and guarded behind but never seen.
// This builds a round oak shield with a steel rim and boss and gives it to the Ward, held on the off arm.
//   ix-run PhaseVIIIShieldBuild.Build
public static class PhaseVIIIShieldBuild
{
    const string Dir="Assets/Resources/Loadout/";
    // Where the shield sits in the off hand: upright and facing the way its bearer faces, the fist behind the board on the strap.
    public static readonly Vector3 Offset=new(-.01f,.05f,.06f), Euler=new(308,-312,-44);
    public const float Roll=0;

    public static void Build()
    {
        AssetDatabase.Refresh();
        var ward=AssetDatabase.LoadAssetAtPath<ItemDefinition>(Dir+"Ward.asset");
        if(!ward)throw new System.Exception("Ward.asset missing");
        Apply(ward);
        AssetDatabase.SaveAssets();
        Debug.Log("VIII shield built: "+ward.equippedModel);
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
    // Also called when the combat lab rebuilds the Ward from nothing.
    public static void Apply(ItemDefinition ward)
    {
        ward.equippedModel=Model();
        ward.gripOffset=Offset;ward.gripEuler=Euler;ward.gripRoll=Roll;
        ward.description="A round oak shield for the off arm. Improves defense and guarding.";
        EditorUtility.SetDirty(ward);
    }
    static GameObject Model()
    {
        var oak=AssetDatabase.LoadAssetAtPath<Material>(Dir+"GearOak.mat");
        var steel=AssetDatabase.LoadAssetAtPath<Material>(Dir+"GearSteel.mat");
        var hide=AssetDatabase.LoadAssetAtPath<Material>(Dir+"GearHide.mat");
        var root=new GameObject("WardModel");
        void Part(string name,PrimitiveType shape,Vector3 at,Vector3 euler,Vector3 scale,Material m)
        {
            var g=GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name=name;g.transform.SetParent(root.transform,false);
            g.transform.localPosition=at;g.transform.localEulerAngles=euler;g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=m;
        }
        // A cylinder is 2 high along its Y; turned so the board's face is the model's Z.
        Part("Rim",PrimitiveType.Cylinder,new Vector3(0,0,.06f),new Vector3(90,0,0),new Vector3(.56f,.011f,.56f),steel);
        Part("Board",PrimitiveType.Cylinder,new Vector3(0,0,.064f),new Vector3(90,0,0),new Vector3(.52f,.014f,.52f),oak);
        Part("Boss",PrimitiveType.Sphere,new Vector3(0,0,.076f),Vector3.zero,new Vector3(.15f,.15f,.07f),steel);
        Part("Strap",PrimitiveType.Cube,new Vector3(0,0,.02f),Vector3.zero,new Vector3(.2f,.035f,.012f),hide);
        var made=PrefabUtility.SaveAsPrefabAsset(root,Dir+"WardModel.prefab");
        Object.DestroyImmediate(root);
        return made;
    }
}
