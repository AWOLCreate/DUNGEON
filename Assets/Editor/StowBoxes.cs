using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// What each held model measures as it is seated, beside the box StowSeat has for it: a box that is off hangs its thing in the back or in the air.
//   sp.ps1 -Method StowBoxes.Run        prints STOWBOXES
public static class StowBoxes
{
    public static void Run()
    {
        var size=typeof(StowSeat).GetMethod("Size",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
        foreach(var d in new[]{"Armory","Loadout","World"}.SelectMany(f=>Resources.LoadAll<ItemDefinition>(f)).Distinct().Where(d=>d.equippedModel).OrderBy(d=>d.name))
        {
            var turn=GripSeat.Of(d).turn;var m=Object.Instantiate(d.equippedModel);m.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            Vector3 lo=Vector3.one*9,hi=-lo;
            foreach(var f in m.GetComponentsInChildren<MeshFilter>())
            {
                if(!f.sharedMesh || f.TryGetComponent<Renderer>(out var r) && !r.enabled)continue;
                foreach(var v in f.sharedMesh.vertices){var p=turn*f.transform.TransformPoint(v);lo=Vector3.Min(lo,p);hi=Vector3.Max(hi,p);}
            }
            Object.DestroyImmediate(m);
            var b=(Bounds)size.Invoke(null,new object[]{d});float off=Mathf.Max((b.min-lo).magnitude,(b.max-hi).magnitude);
            Debug.Log($"STOWBOXES {(off>.012f?"OFF ":"fits")} {d.name} [{d.equippedModel.name}] has {b.min:F4} {b.max:F4} measures {lo:F4} {hi:F4}");
        }
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}
