using UnityEngine;

// RR-006: the dungeon's two caravan services were coloured boxes with a ball on top. They are dressed here from
// the game's own modelled kits: the Field Clinic as a small canvas shelter over a supply crate and jars, the
// Sharpening Stone as a grinding wheel of real stone on a timber frame beside a barrel of water. The station's
// collider, sign and behaviour are untouched; only the looks change.
public static class ServiceProps
{
    static GameObject Load(string path)=>Resources.Load<GameObject>(path);

    // Places a model so that its renderers' bounds fit the given size (largest axis), standing on the ground.
    static Transform Fit(Transform parent,GameObject src,Vector3 at,float yaw,float size)
    {
        if(!src)return null;
        var o=Object.Instantiate(src,parent,false).transform;
        o.localPosition=Vector3.zero;o.localRotation=Quaternion.identity;o.localScale=Vector3.one;
        var rs=o.GetComponentsInChildren<Renderer>();
        if(rs.Length==0)return o;
        var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
        float big=Mathf.Max(b.size.x,b.size.y,b.size.z);
        float k=big>1e-4f?size/big:1;
        o.localScale=Vector3.one*k;
        // Stand it on the ground at the spot.
        var low=(b.min.y-parent.position.y)*k;
        var centre=parent.InverseTransformPoint(b.center);
        o.localRotation=Quaternion.Euler(0,yaw,0);
        o.localPosition=at-Quaternion.Euler(0,yaw,0)*new Vector3(centre.x*k,0,centre.z*k)-Vector3.up*low;
        foreach(var c in o.GetComponentsInChildren<Collider>())Object.Destroy(c);
        // A crate or jar dressing a service is scenery: it is not one of the dungeon's breakable props (it has no hull now,
        // and Breakable.All would count it). Disabled at once so it leaves the list this frame, then removed.
        foreach(var prop in o.GetComponentsInChildren<Breakable>()){prop.enabled=false;Object.Destroy(prop);}
        return o;
    }

    static Material stone,wood;
    static Material Stone()
    {
        if(stone)return stone;
        stone=new Material(KistaApproach.Ground()){name="WhetStone",color=new Color(.62f,.6f,.56f)};
        stone.mainTextureScale=new Vector2(.4f,.4f);
        return stone;
    }
    static Material Wood()
    {
        if(wood)return wood;
        var plank=Resources.Load<Material>("Breakables/Plank");
        wood=plank?new Material(plank):new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.36f,.25f,.15f)};
        return wood;
    }
    static Transform Part(Transform parent,PrimitiveType type,Vector3 at,Vector3 size,Material m,Vector3 euler=default)
    {
        var p=GameObject.CreatePrimitive(type);
        Object.Destroy(p.GetComponent<Collider>());
        p.transform.SetParent(parent,false);p.transform.localPosition=at;p.transform.localScale=size;p.transform.localRotation=Quaternion.Euler(euler);
        p.GetComponent<Renderer>().sharedMaterial=m;
        return p.transform;
    }

    // Returns false when the kits are missing, so the caller builds its old boxes instead.
    public static bool Dress(Transform root,WorldProcessType type)
    {
        var crate=Load("Breakables/Crate");var jar=Load("Breakables/Jar");var barrel=Load("Breakables/Barrel");var tent=Load("Camp/Models/Tent");
        if(!crate || !barrel)return false;
        if(type==WorldProcessType.DungeonFieldClinic)
        {
            if(tent)Fit(root,tent,new Vector3(0,0,.25f),180,1.8f);
            Fit(root,crate,new Vector3(-.25f,0,0),12,.8f);
            if(jar)
            {
                Fit(root,jar,new Vector3(.35f,0,-.15f),0,.42f);
                Fit(root,jar,new Vector3(.5f,0,.15f),40,.34f);
            }
            // A rolled blanket on the crate: the clinic's cot.
            var roll=Part(root,PrimitiveType.Capsule,new Vector3(-.25f,.86f,0),new Vector3(.22f,.38f,.22f),
                new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.62f,.55f,.42f)},new Vector3(0,0,90));
            roll.name="Blanket";
        }
        else
        {
            // Two timber uprights, an axle, the wheel between them, and the water barrel to cool the edge.
            var w=Wood();
            foreach(int s in new[]{-1,1})Part(root,PrimitiveType.Cube,new Vector3(s*.3f,.42f,0),new Vector3(.1f,.84f,.14f),w);
            Part(root,PrimitiveType.Cube,new Vector3(0,.1f,0),new Vector3(.8f,.1f,.5f),w);
            Part(root,PrimitiveType.Cylinder,new Vector3(0,.78f,0),new Vector3(.05f,.36f,.05f),w,new Vector3(0,0,90));
            var wheel=Part(root,PrimitiveType.Cylinder,new Vector3(0,.78f,0),new Vector3(.62f,.07f,.62f),Stone(),new Vector3(0,0,90));
            wheel.name="Wheel";
            Part(root,PrimitiveType.Cube,new Vector3(.38f,.62f,.12f),new Vector3(.08f,.08f,.34f),w,new Vector3(0,0,-20));   // the crank
            Fit(root,barrel,new Vector3(-.15f,0,.5f),0,.75f);
        }
        return true;
    }
}
