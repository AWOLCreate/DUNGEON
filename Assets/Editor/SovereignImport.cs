using System.Linq;
using UnityEditor;
using UnityEngine;

// After Art/PhaseVI/king.py exports new actions: every clip in Sovereign.fbx goes on the Regent (existing order kept,
// new ones appended) and the Regent's pose bank is baked again.
//   Unity -batchmode -executeMethod SovereignImport.Refresh
public static class SovereignImport
{
    [MenuItem("DUNGEON/Animation/Refresh Sovereign clips")]
    public static void Refresh()
    {
        const string fbx="Assets/Resources/Kista/Sovereign.fbx";
        AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceUpdate);
        var clips=AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToList();
        var def=Resources.Load<MonsterDefinition>("Kista/Regent");
        string Short(AnimationClip c)=>c.name.Split('|')[^1];
        var ordered=def.clips.Where(c=>c).Select(c=>clips.FirstOrDefault(n=>Short(n)==Short(c))).Where(c=>c).ToList();
        ordered.AddRange(clips.Where(c=>!ordered.Contains(c)).OrderBy(Short));
        def.clips=ordered.ToArray();
        EditorUtility.SetDirty(def);
        AssetDatabase.SaveAssets();
        Debug.Log("Sovereign clips: "+string.Join(", ",def.clips.Select(c=>Short(c)+" "+c.length.ToString("F2"))));
        MonsterPoseBake.Bake("Kista/Regent");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
