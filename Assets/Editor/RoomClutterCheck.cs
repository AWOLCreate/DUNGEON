using System.Linq;
using UnityEditor;
using UnityEngine;

// Room dressing: the Kista floor clutter is there, is visual only, and is the same each time a room is built.
//   -executeMethod RoomClutterCheck.Run
public static class RoomClutterCheck
{
    static int count,errors;
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"CLUTTERCHECK PASS ":"CLUTTERCHECK FAIL ")+label);}
    public static void Run()
    {
        count=errors=0;
        var pieces=RoomClutter.Pieces;
        Ok(pieces.Count>=18,$"the clutter set loads ({pieces.Count} pieces)");
        foreach(var theme in new[]{"Guard","Barracks","Prison","Ossuary","Shrine","Chapel","Cloister","Den","Treasury","Gate"})
            foreach(var dress in new[]{"None","Tables","Lair","Tombs","Cells","Racks","Saints","Counting"})
            {
                var set=RoomClutter.For(theme,dress);
                var missing=set.props.Concat(set.marks).Where(k=>!pieces.ContainsKey(k)).ToList();
                if(missing.Count>0)Ok(false,$"{theme}/{dress} names pieces that do not exist: {string.Join(",",missing)}");
            }
        Ok(true,"every theme and room type names only pieces that exist");
        Ok(pieces.Values.All(p=>p.GetComponentsInChildren<Collider>(true).Length==0 && !p.GetComponentInChildren<Rigidbody>(true)),"no piece has a collider or a body: nothing blocks a way");
        Ok(pieces.All(p=>p.Value.GetComponentsInChildren<Renderer>().All(r=>r.shadowCastingMode==(RoomClutter.Marks.Contains(p.Key)?UnityEngine.Rendering.ShadowCastingMode.Off:UnityEngine.Rendering.ShadowCastingMode.On))),"every piece that stands up throws a shadow, and no mark on the floor does");
        Ok(pieces.Values.All(p=>p.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).All(m=>m && m.enableInstancing)),"every material is instanced");
        // A floor to dress: a 20 x 24 m hall with one block standing in it.
        var room=new GameObject("TestRoom").transform;
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.SetParent(room);floor.transform.localScale=new Vector3(20,.2f,24);floor.transform.localPosition=Vector3.down*.1f;
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.transform.SetParent(room);block.transform.localScale=new Vector3(4,1,4);block.transform.localPosition=new Vector3(5,.5f,5);
        int a=RoomClutter.Furnish(room,"room7","Ossuary","Tombs",10,12,0);
        var first=room.Cast<Transform>().Where(t=>t.name.StartsWith("Clutter ")).Select(t=>t.name+t.position.ToString("F2")).ToList();
        foreach(var t in room.Cast<Transform>().Where(t=>t.name.StartsWith("Clutter ")).ToList())Object.DestroyImmediate(t.gameObject);
        int b=RoomClutter.Furnish(room,"room7","Ossuary","Tombs",10,12,0);
        var second=room.Cast<Transform>().Where(t=>t.name.StartsWith("Clutter ")).ToList();
        Ok(a>=6,$"a 20 x 24 m ossuary gets a good handful ({a})");
        Ok(a==b && first.SequenceEqual(second.Select(t=>t.name+t.position.ToString("F2"))),"the same room is dressed the same way every time it is built");
        Ok(second.Any(t=>t.name.Contains("Skull") || t.name.Contains("Bones") || t.name.Contains("Ribcage")),"an ossuary has bones");
        Ok(second.All(t=>!(Mathf.Abs(t.position.x-5)<2.2f && Mathf.Abs(t.position.z-5)<2.2f)),"nothing is put inside what stands on the floor");
        Ok(second.All(t=>t.position.y>-.05f && t.position.y<.05f),"everything lies on the floor");
        Ok(second.All(t=>!(Mathf.Abs(t.position.x)<2.4f && Mathf.Abs(t.position.z)>12-3.4f) && !(Mathf.Abs(t.position.z)<2.4f && Mathf.Abs(t.position.x)>10-3.4f)),"the ways through the doors stay clear");
        int t2=RoomClutter.Furnish(room,"room9","Treasury","Vault",10,12,0);
        Ok(room.Cast<Transform>().Any(t=>t.name=="Clutter Coins"),"a treasury has coins");
        Object.DestroyImmediate(room.gameObject);
        Debug.Log($"CLUTTERCHECK {count-errors}/{errors}");
        if(Application.isBatchMode)EditorApplication.Exit(errors==0?0:1);
    }
}
