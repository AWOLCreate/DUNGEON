using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Brings Art/SealedMechanism (model, textures, motion.json) into Resources/Objectives/Vault: the prefab "SealedVault", its loose cog
// "VaultCogModel", and the cog's item model.      -executeMethod SealedVaultBuild.Run
public static class SealedVaultBuild
{
    const string Source="Art/SealedMechanism/",Dir="Assets/Resources/Objectives/Vault/";
    [System.Serializable] class Paint{public float metallic,smoothness;}
    [System.Serializable] class Seat{public float[] pivotUnity,seatFromUnity;public float restAngle,ratio;}
    [System.Serializable] class Move{public string kind;public float[] pivotUnity,axisUnity,range,relicSeatUnity;public float ratio;public Seat[] sockets;}
    [System.Serializable] class Event{public float start,end,to,degrees;public string part,action;public int socket;}
    [System.Serializable] class Line{public Event[] items;}
    static int errors;
    static void Ok(bool pass,string what){if(!pass)errors++;Debug.Log((pass?"VAULT PASS ":"VAULT FAIL ")+what);}
    static Vector3 V(float[] a)=>a!=null && a.Length==3?new Vector3(a[0],a[1],a[2]):Vector3.zero;
    // The braces or brackets that open at 'from', whole.
    static string Whole(string s,int from){int d=0;for(int i=from;i<s.Length;i++){if(s[i]=='{'||s[i]=='[')d++;else if(s[i]=='}'||s[i]==']'){if(--d==0)return s.Substring(from,i-from+1);}}return "";}
    static string After(string s,string key){int at=s.IndexOf("\""+key+"\"");if(at<0)return "";at=s.IndexOfAny(new[]{'{','['},at);return at<0?"":Whole(s,at);}
    static Texture2D Tex(string name,bool normal,bool linear)
    {
        string to=Dir+"Textures/"+name+".png";Directory.CreateDirectory(Dir+"Textures");
        File.Copy(Source+"Textures/"+name+".png",to,true);AssetDatabase.ImportAsset(to,ImportAssetOptions.ForceUpdate);
        var t=(TextureImporter)AssetImporter.GetAtPath(to);
        t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;t.sRGBTexture=!normal && !linear;t.wrapMode=TextureWrapMode.Repeat;t.maxTextureSize=1024;t.anisoLevel=6;t.mipmapEnabled=true;t.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(to);
    }
    static Material Mat(string name)
    {
        string path=Dir+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetTexture("_BaseMap",Tex(name,false,false));m.SetColor("_BaseColor",Color.white);
        m.SetTexture("_BumpMap",Tex(name+"_N",true,true));m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap",Tex(name+"_M",false,true));m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Metallic",1);m.SetFloat("_Smoothness",1);m.SetFloat("_SmoothnessTextureChannel",0);
        m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    [MenuItem("Dungeon/Objectives/Import the sealed vault")]
    public static void Run()
    {
        errors=0;Directory.CreateDirectory(Dir);var found=Read(Source+"SealedMechanism.obj");
        // The meshes are kept by name, so what already points at one goes on pointing at it.
        string store=Dir+"SealedMechanism.asset";var kept=AssetDatabase.LoadAllAssetsAtPath(store).OfType<Mesh>().GroupBy(m=>m.name).ToDictionary(g=>g.Key,g=>g.First());
        foreach(var f in found)
        {
            if(kept.TryGetValue(f.name,out var old)){EditorUtility.CopySerialized(f.mesh,old);Object.DestroyImmediate(f.mesh);f.mesh=old;EditorUtility.SetDirty(old);}
            else if(!File.Exists(store))AssetDatabase.CreateAsset(f.mesh,store);else AssetDatabase.AddObjectToAsset(f.mesh,store);
        }
        AssetDatabase.SaveAssets();
        var json=File.ReadAllText(Source+"motion.json");var moves=After(json,"parts");
        var line=JsonUtility.FromJson<Line>("{\"items\":"+After(json,"timeline")+"}").items;
        
        var paints=new Dictionary<string,Material>();
        Material[] Dress(Shape f)=>f.paints.Select(k=>{if(!paints.TryGetValue(k,out var p))paints[k]=p=Mat(k);return p;}).ToArray();
        var root=new GameObject("SealedVault");var vault=root.AddComponent<SealedVault>();
        var near=new List<Renderer>();var far=new List<Renderer>();var parts=new List<SealedVault.Part>();var seats=new List<SealedVault.Socket>();float off=0;int tris=0,ftris=0;Transform core=null;
        GameObject Piece(Shape src,Transform parent,Vector3 at,bool distant)
        {
            var o=new GameObject(src.name);o.transform.SetParent(parent,false);o.transform.localPosition=at;
            o.AddComponent<MeshFilter>().sharedMesh=src.mesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterials=Dress(src);(distant?far:near).Add(r);
            int n=Enumerable.Range(0,src.mesh.subMeshCount).Sum(k=>(int)src.mesh.GetIndexCount(k)/3);if(distant)ftris+=n;else tris+=n;return o;
        }
        foreach(var src in found.Where(f=>!f.name.EndsWith("_LOD1")).OrderBy(f=>f.name))
        {
            var text=After(moves,src.name);if(text==""){Ok(false,src.name+" is in motion.json");continue;}
            var m=JsonUtility.FromJson<Move>(text);var twin=found.FirstOrDefault(f=>f.name==src.name+"_LOD1");
            if(src.name!="Base"){float reach=src.mesh.bounds.SqrDistance(Vector3.zero);off=Mathf.Max(off,Mathf.Sqrt(reach));}
            if(src.name=="Cog")
            {
                foreach(var s in m.sockets)
                {
                    var c=new GameObject("Cog "+(seats.Count+1)).transform;c.SetParent(root.transform,false);c.localPosition=V(s.pivotUnity);Piece(src,c,Vector3.zero,false);if(twin!=null)Piece(twin,c,Vector3.zero,true);
                    var e=line.First(x=>x.part=="Cog" && x.socket==seats.Count+1);
                    seats.Add(new SealedVault.Socket{cog=c,home=V(s.pivotUnity),from=V(s.seatFromUnity),rest=s.restAngle,ratio=s.ratio,start=e.start,end=e.end});
                }
                continue;
            }
            var hold=new GameObject(src.name).transform;hold.SetParent(root.transform,false);hold.localPosition=V(m.pivotUnity);
            Piece(src,hold,Vector3.zero,false);if(twin!=null)Piece(twin,hold,Vector3.zero,true);
            if(m.kind=="static")continue;
            var ev=line.FirstOrDefault(x=>x.part==src.name || src.name.StartsWith("Petal") && x.part.StartsWith("Petal"));
            var kind=src.name=="Core"?SealedVault.Kind.Core:m.kind=="gear"?SealedVault.Kind.Gear:m.kind=="tick"?SealedVault.Kind.Tick:m.kind=="swing"?SealedVault.Kind.Swing:m.kind=="hinge"?SealedVault.Kind.Petal:SealedVault.Kind.Bolt;
            parts.Add(new SealedVault.Part{name=src.name,at=hold,kind=kind,axis=V(m.axisUnity).normalized,home=V(m.pivotUnity),ratio=m.ratio,travel=ev!=null?ev.to:0,start=ev!=null?ev.start:0,end=ev!=null?ev.end:0});
            if(kind==SealedVault.Kind.Core){core=hold;var s=new GameObject("Seat").transform;s.SetParent(hold,false);s.localPosition=V(m.relicSeatUnity)-V(m.pivotUnity);vault.seat=s;}
        }
        var drive=line.First(x=>x.part=="drive");vault.turn=drive.degrees;vault.trainStart=drive.start;vault.trainEnd=drive.end;vault.length=line.Max(x=>x.end);
        vault.parts=parts.ToArray();vault.sockets=seats.ToArray();vault.core=core;
        // The drum is solid; its doors above are not, so what lies in the cradle can be reached.
        var hull=new GameObject("Hull");hull.transform.SetParent(root.transform,false);var box=hull.AddComponent<MeshCollider>();box.sharedMesh=Drum();box.convex=true;
        var cut=root.AddComponent<UnityEngine.AI.NavMeshObstacle>();cut.shape=UnityEngine.AI.NavMeshObstacleShape.Capsule;cut.center=new Vector3(0,.85f,0);cut.radius=.98f;cut.height=1.8f;cut.carving=true;cut.carveOnlyStationary=true;
        var glow=new GameObject("Glow").AddComponent<Light>();glow.transform.SetParent(root.transform,false);glow.transform.localPosition=new Vector3(0,1.15f,0);glow.type=LightType.Point;glow.color=new Color(1,.68f,.34f);glow.range=5;glow.intensity=1.5f;vault.lamp=glow;
        Light Fill(string name,Vector3 at,float range){var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(root.transform,false);l.transform.localPosition=at;l.type=LightType.Point;l.color=new Color(1,.76f,.48f);l.range=range;l.shadows=LightShadows.None;return l;}
        vault.face=Fill("Face glow",new Vector3(-.35f,1.55f,1.7f),2.8f);vault.crown=Fill("Crown glow",new Vector3(.25f,2.75f,.55f),2.8f);vault.crown.enabled=false;
        var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.16f,near.ToArray()),new LOD(.012f,far.ToArray())});lod.RecalculateBounds();
        var b=near.Select(r=>r.bounds).Aggregate((p,q)=>{p.Encapsulate(q);return p;});
        bool cored=core && vault.seat;PrefabUtility.SaveAsPrefabAsset(root,Dir+"SealedVault.prefab");Object.DestroyImmediate(root);
        Ok(off<.12f,$"every part's shape is about its own pivot (worst {off:0.00} m off)");
        int inward=0,all=0;foreach(var f in found){var v=f.mesh.vertices;var n=f.mesh.normals;var tr=f.mesh.triangles;for(int k=0;k<tr.Length;k+=3){all++;var c=Vector3.Cross(v[tr[k+1]]-v[tr[k]],v[tr[k+2]]-v[tr[k]]);if(c.sqrMagnitude>1e-14f && Vector3.Dot(c.normalized,(n[tr[k]]+n[tr[k+1]]+n[tr[k+2]]).normalized)<0)inward++;}}
        Ok(inward==0 && all>50000,$"every triangle faces the way its normals do ({inward} of {all} against)");
        Ok(parts.Count==32 && seats.Count==3 && cored,$"{parts.Count} moving parts and {seats.Count} spindles");
        Ok(paints.Count==5 && paints.Values.All(p=>p && p.GetTexture("_BaseMap") && p.GetTexture("_BumpMap") && p.GetTexture("_MetallicGlossMap")),$"{paints.Count} materials with all their maps");
        Ok(b.size.y>1.9f && b.size.y<2.2f && b.min.y>-.01f,$"it stands on the floor, {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} m, {tris} triangles near, {ftris} far");
        // The loose cog, flat on its back like the pickup it is, and the one in the bag.
        var cogs=found.First(f=>f.name=="Cog");var loose=new GameObject("VaultCogModel");near.Clear();far.Clear();Piece(cogs,loose.transform,-cogs.mesh.bounds.center,false);PrefabUtility.SaveAsPrefabAsset(loose,Dir+"VaultCogModel.prefab");Object.DestroyImmediate(loose);
        const string item="Assets/Resources/Loot/VaultCogLoot.prefab";var bag=PrefabUtility.LoadPrefabContents(item);var model=bag.transform.Find("Model");var hold2=bag.GetComponent<BoxCollider>();
        model.GetComponent<MeshFilter>().sharedMesh=cogs.mesh;model.GetComponent<MeshRenderer>().sharedMaterials=Dress(cogs);
        var size=cogs.mesh.bounds;model.localRotation=Quaternion.Euler(-90,0,0);model.localScale=Vector3.one;model.localPosition=new Vector3(0,size.size.z*.5f,0)-model.localRotation*size.center;
        hold2.size=new Vector3(size.size.x,size.size.z,size.size.y);hold2.center=new Vector3(0,size.size.z*.5f,0);
        PrefabUtility.SaveAsPrefabAsset(bag,item);PrefabUtility.UnloadPrefabContents(bag);
        Ok(size.size.x>.35f && size.size.x<.5f,$"the cog is {size.size.x:0.00} m across and {size.size.z:0.000} thick, in the bag and on the floor alike");
        AssetDatabase.SaveAssets();Debug.Log($"VAULT import: {errors} failures");if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    sealed class Shape{public string name;public Mesh mesh;public string[] paints;}
    // The model is written in Unity's own axes, which Unity's OBJ importer would mirror: so it is read here, as it stands.
    static List<Shape> Read(string path)
    {
        var v=new List<Vector3>();var vt=new List<Vector2>();var vn=new List<Vector3>();var all=new List<Shape>();
        List<Vector3> p=null,n=null;List<Vector2> u=null;List<List<int>> tris=null;List<string> paints=null;Dictionary<string,int> seen=null;string name=null;int slot=0;
        float F(string w)=>float.Parse(w,System.Globalization.CultureInfo.InvariantCulture);
        void Close()
        {
            if(name==null)return;var m=new Mesh{name=name,indexFormat=p.Count>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
            m.SetVertices(p);m.SetNormals(n);m.SetUVs(0,u);m.subMeshCount=tris.Count;for(int k=0;k<tris.Count;k++)m.SetTriangles(tris[k],k);
            m.RecalculateBounds();m.RecalculateTangents();MeshUtility.Optimize(m);all.Add(new Shape{name=name,mesh=m,paints=paints.ToArray()});
        }
        foreach(var line in File.ReadLines(path))
        {
            var w=line.Split(' ');
            switch(w[0])
            {
                case "v":v.Add(new Vector3(F(w[1]),F(w[2]),F(w[3])));break;case "vt":vt.Add(new Vector2(F(w[1]),F(w[2])));break;case "vn":vn.Add(new Vector3(F(w[1]),F(w[2]),F(w[3])));break;
                case "o":Close();name=w[1].Trim();p=new();n=new();u=new();tris=new();paints=new();seen=new();break;
                case "usemtl":slot=paints.IndexOf(w[1].Trim());if(slot<0){slot=paints.Count;paints.Add(w[1].Trim());tris.Add(new());}break;
                case "f":for(int k=1;k<4;k++){var key=w[k].Trim();if(!seen.TryGetValue(key,out int at)){var q=key.Split('/');at=seen[key]=p.Count;p.Add(v[int.Parse(q[0])-1]);u.Add(vt[int.Parse(q[1])-1]);n.Add(vn[int.Parse(q[2])-1]);}tris[slot].Add(at);}break;
            }
        }
        Close();return all;
    }
    static Mesh Drum()
    {
        string path=Dir+"Drum.asset";var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!m){m=new Mesh();AssetDatabase.CreateAsset(m,path);}
        const int n=16;var v=new List<Vector3>();var t=new List<int>();
        for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n;v.Add(new Vector3(Mathf.Cos(a)*.93f,0,Mathf.Sin(a)*.93f));v.Add(new Vector3(Mathf.Cos(a)*.93f,1.66f,Mathf.Sin(a)*.93f));}
        for(int i=0;i<n;i++){int a=i*2,c=(i+1)%n*2;t.AddRange(new[]{a,a+1,c,c,a+1,c+1});if(i>0 && i<n-1)t.AddRange(new[]{0,a,c,1,c+1,a+1});}
        m.Clear();m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();EditorUtility.SetDirty(m);return m;
    }
}
