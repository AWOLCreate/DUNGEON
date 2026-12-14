using UnityEditor;
using UnityEngine;
using System.Linq;

public static class PhaseIIIProbe
{
    public static void Run()
    {
        const string path="Assets/Bestiary/Scavenger.fbx";
        var obj=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        var skin=obj.GetComponentInChildren<SkinnedMeshRenderer>();
        var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>();
        Debug.Log("III bounds "+skin.bounds+" clips "+string.Join(",",clips.Select(c=>c.name+"="+c.length)));
        foreach(var c in clips.Where(a=>a.name.EndsWith("Swing")))
        {
            c.SampleAnimation(obj,c.length*.51f);
            foreach(var t in obj.GetComponentsInChildren<Transform>().Where(t=>t.name=="Tip" || t.name=="Head"))
                Debug.Log("III "+t.name+" "+t.position);
        }
        Object.DestroyImmediate(obj);
    }
}
