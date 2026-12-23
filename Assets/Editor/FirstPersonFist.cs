using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// A bench for grips, without playing: the view's own hands closed on real weapons at rest, from the player's eye and close up from three sides.
//   FirstPersonFist.Run  -only a,b (parts of weapon names)  -tag name  -slant n
public static class FirstPersonFist
{
    const int W=560,H=400,Layer=31;
    static string Arg(string n,string otherwise=""){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,n);return i>=0 && i+1<a.Length?a[i+1]:otherwise;}
    static float F(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.42f,.44f,.50f);
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.15f;sun.transform.rotation=Quaternion.Euler(42,-38,0);sun.shadows=LightShadows.Soft;
        var eye=new GameObject("Eye").AddComponent<Camera>();eye.enabled=false;eye.nearClipPlane=.02f;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.50f,.53f,.57f);eye.aspect=W/(float)H;eye.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var names=Arg("-only","IronRapier,ArmoryIronSword,Dirk,IronMace,IronGreatsword,IronBattleaxe,IronSpear,ConduitWand").Split(',');
        var all=AssetDatabase.FindAssets("t:ItemDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(d=>d && d.equippedModel).ToList();
        var rows=new List<List<Texture2D>>();string slants=Arg("-slant");
        foreach(var n in names)
        {
            if(n=="bare"){rows.Add(Bare(eye));continue;}
            var item=all.FirstOrDefault(d=>d.name==n)??all.FirstOrDefault(d=>d.name.Contains(n));if(!item){Debug.Log("FPFIST no "+n);continue;}
            var h=Style(item);var root=new GameObject("View").transform;var arms=new FirstPersonArms(root);
            var model=UnityEngine.Object.Instantiate(item.equippedModel).transform;model.SetParent(root,false);model.localPosition=Vector3.zero;model.localRotation=Quaternion.identity;
            FirstPersonGrip.Forget();var g=FirstPersonGrip.Of(item,model,Vector3.forward,h.most);g.Slim(model);
            var pose=h.ready;Vector3 up=pose.Up,front=pose.Front;
            if(Arg("-up")!=""){var u=Arg("-up").Split('/').Select(F).ToArray();up=new Vector3(u[0],u[1],u[2]).normalized;if(u.Length>5)front=new Vector3(u[3],u[4],u[5]);front=Vector3.ProjectOnPlane(front,up).normalized;}
            if(Arg("-at")!=""){var u=Arg("-at").Split('/').Select(F).ToArray();pose.grip=new Vector3(u[0],u[1],u[2]);}float half=FirstPersonArms.FistHalf;
            float y=float.IsNaN(h.seat)?Mathf.Clamp(GripSeat.Of(item).core.y,g.lo+half,g.hi-half):h.seat>=0?g.hi-Mathf.Max(h.seat,half):g.lo-h.seat;if(g.hi-g.lo<half*2)y=(g.lo+g.hi)*.5f;
            var q=Quaternion.LookRotation(Vector3.ProjectOnPlane(front,up).normalized,up)*Quaternion.Inverse(Quaternion.LookRotation(g.edge,Vector3.up));
            model.localRotation=q*g.Lean;model.localPosition=pose.grip-q*g.Lean*g.Real(g.On(y));
            string said="";
            for(int side=h.joined?0:1;side<2;side++)
            {
                var a=arms.Of(side);float slant=slants!=""?F(slants):side==1?h.slant:h.offSlant,roll=side==1?h.roll+F(Arg("-roll","0")):-h.offRoll,at=side==1?y:y-h.gap;
                if(side==0){float best=999,at_=0;for(int i=-12;i<=12;i++){var t=FirstPersonArms.Seat(a,g.radius,slant,pose.grip+up*(at-y),up,front,roll+i*10,out var w);float b=Vector3.Angle(w-new Vector3(-.30f,-.42f,.15f),t*a.fingers)+Mathf.Abs(i)*1.5f;if(b<best){best=b;at_=i*10;}}roll+=at_;}
                var hand=FirstPersonArms.Seat(a,g.radius,slant,pose.grip+up*(at-y),up,front,roll,out var wrist);
                var shape=g.Fingers(arms,a,slant,true);FirstPersonArms.Shape(a,shape);FirstPersonArms.Ease(a,1000,1);
                var shoulder=new Vector3(.185f*a.s,-.265f,-.07f);for(int i=0;i<40;i++)arms.Lay(a,shoulder,wrist,hand,new Vector3(a.s*.55f,-1,-.25f),new Vector2(.9f,.51f),.05f);
                said+=$" {(side==0?"left":"right")} wrist {Vector3.Angle(wrist-a.elbowAt,hand*a.fingers):0} thumb {shape[0]:0} {shape[1]:0} {shape[2]:0} fingers {string.Join(" ",shape.Skip(3).Take(12).Select(x=>x.ToString("0")))};";
            }
            Debug.Log($"FPFIST {item.name} {h.name} half thick {g.radius*1000:0.0} factor {g.Factor:0.00} long {(g.hi-g.lo)*1000:0} blade to forearm {Vector3.Angle(up,arms.Right.wristAt-arms.Right.elbowAt):0}:{said}");
            var row=new List<Texture2D>();rows.Add(row);var r=arms.Right;var turn=r.handTurn;var fist=pose.grip;
            Vector3 fw=turn*r.fingers,th=turn*r.thumb,back=turn*r.back;
            // As the player sees it, then nearer, then the front of the fist, its underside where the thumb closes, and from over the thumb.
            Shoot(row,eye,Vector3.zero,Vector3.forward,Vector3.up,54);
            Shoot(row,eye,Vector3.zero,fist+up*.03f,Vector3.up,22);
            Shoot(row,eye,fist+(fw*1.1f+back*.35f+th*.25f).normalized*.45f,fist,th,28,true);
            Shoot(row,eye,fist+(-back+fw*.45f+th*.3f).normalized*.45f,fist,th,28,true);
            Shoot(row,eye,fist+(back+fw*.2f+th*.25f).normalized*.45f,fist,th,28,true);
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }
        string folder="Logs/FirstPerson";Directory.CreateDirectory(folder);
        int cols=5;var sheet=new Texture2D(W*cols,H*rows.Count,TextureFormat.RGB24,false);
        for(int i=0;i<rows.Count;i++)for(int k=0;k<cols;k++)sheet.SetPixels32(k*W,(rows.Count-1-i)*H,W,H,rows[i][k].GetPixels32());
        File.WriteAllBytes($"{folder}/{Arg("-tag","fist")}.png",sheet.EncodeToPNG());Debug.Log("FPFIST done");EditorApplication.Exit(0);
    }
    // What the view measures of every model that can be held, beside what its mesh says at the point held (FPTABLE, millimetres):
    //   FirstPersonFist.Table   -profile a,b: also each centimetre of these, across
    public static void Table()
    {
        foreach(var d in AssetDatabase.FindAssets("t:ItemDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).Where(d=>d && d.equippedModel && (d.category==ItemKind.Weapon || d.slot==GearSlot.OffHand)).GroupBy(d=>d.equippedModel).Select(g=>g.First()).OrderBy(d=>d.equippedModel.name))
        {
            var model=UnityEngine.Object.Instantiate(d.equippedModel).transform;model.position=Vector3.zero;model.rotation=Quaternion.identity;
            FirstPersonGrip.Forget();var g=FirstPersonGrip.Of(d,model,Vector3.forward,.0165f);var s=GripSeat.Of(d);
            // The solid of the handle about that height: its middle and half its size across, of what is near the middle line.
            var near=new List<Vector3>();
            foreach(var f in model.GetComponentsInChildren<MeshFilter>())
            {
                if(f.name=="LOD1" || !f.sharedMesh.isReadable)continue;var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();
                foreach(var p in v)if(Mathf.Abs(p.y-s.core.y)<.03f && new Vector2(p.x-s.core.x,p.z-s.core.z).magnitude<.06f)near.Add(p);
            }
            string at=near.Count==0?"nothing near":$"middle {(near.Min(p=>p.x)+near.Max(p=>p.x))*500:0.0} {(near.Min(p=>p.z)+near.Max(p=>p.z))*500:0.0} half {(near.Max(p=>p.x)-near.Min(p=>p.x))*500:0.0} {(near.Max(p=>p.z)-near.Min(p=>p.z))*500:0.0}";
            Debug.Log($"FPTABLE {d.equippedModel.name}: seat {s.core.x*1000:0} {s.core.y*1000:0} {s.core.z*1000:0} thick {s.right*1000:0.0} {s.left*1000:0.0}; mesh {at}; view core {g.core.x*1000:0} {g.core.z*1000:0} handle {g.handle} from {g.lo*1000:0} to {g.hi*1000:0} of {g.bottom*1000:0} to {g.top*1000:0}, half {g.radius*1000:0.0} factor {g.Factor:0.00} bow {g.Bow} edge {g.edge.x:0.0} {g.edge.z:0.0}");
            if(Arg("-profile").Split(',').Any(n=>n!="" && d.equippedModel.name.Contains(n)))
            {
                var pts=model.GetComponentsInChildren<MeshFilter>().Where(f=>f.name!="LOD1").SelectMany(f=>f.sharedMesh.vertices.Select(f.transform.TransformPoint)).ToList();
                foreach(var slice in pts.GroupBy(p=>Mathf.FloorToInt(p.y*100)).OrderBy(s=>s.Key))
                {var far=slice.Select(p=>new Vector2(p.x-s.core.x,p.z-s.core.z).magnitude*1000).OrderBy(x=>x).ToList();Debug.Log($"FPTABLE   {d.equippedModel.name} at {slice.Key,4} cm: x {slice.Min(p=>p.x)*1000:0} to {slice.Max(p=>p.x)*1000:0}, z {slice.Min(p=>p.z)*1000:0} to {slice.Max(p=>p.z)*1000:0}, from the held line median {far[far.Count/2]:0} most {far[^1]:0} ({far.Count})");}
            }
            UnityEngine.Object.DestroyImmediate(model.gameObject);
        }
        Debug.Log("FPTABLE done");EditorApplication.Exit(0);
    }
    static ViewHandling Style(ItemDefinition d)
    {
        string n=d.name;
        return n.Contains("Rapier")?ViewHandlings.Rapier:n.Contains("Wand")?ViewHandlings.Charm:n.Contains("Dirk") || n.Contains("Dagger")?ViewHandlings.Dagger:n.Contains("Greatsword")?ViewHandlings.Great:n.Contains("Longsword")?ViewHandlings.TwoSword:
            n.Contains("Battleaxe")?ViewHandlings.Haft:n.Contains("Spear")?ViewHandlings.Spear:n.Contains("Mace")?ViewHandlings.Blunt:n.Contains("Staff")?ViewHandlings.StaffTwo:ViewHandlings.Sword;
    }
    // An empty fist, held out: from the player's side, the front, its underside, over the thumb and from the little finger's side.
    static List<Texture2D> Bare(Camera eye)
    {
        var root=new GameObject("View").transform;var arms=new FirstPersonArms(root);var a=arms.Right;var shape=FirstPersonArms.Fist;var row=new List<Texture2D>();
        FirstPersonArms.Shape(a,shape);FirstPersonArms.Ease(a,1000,1);
        var hand=Quaternion.identity;var wrist=new Vector3(.12f,-.12f,.36f);for(int i=0;i<40;i++)arms.Lay(a,new Vector3(.185f,-.265f,-.07f),wrist,hand,new Vector3(.55f,-1,-.25f),new Vector2(.9f,.51f),.05f);
        Vector3 fw=a.handTurn*a.fingers,th=a.handTurn*a.thumb,back=a.handTurn*a.back,fist=a.wristAt+fw*.075f-back*.02f;
        Debug.Log("FPFIST bare: "+string.Join(" ",shape.Select(x=>x.ToString("0.0"))));
        foreach(var v in new[]{back-fw*.6f,fw+back*.35f+th*.25f,-back+fw*.45f+th*.3f,back+fw*.2f+th*.9f,-th+fw*.3f+back*.25f})Shoot(row,eye,fist+v.normalized*.45f,fist,Vector3.Angle(v,back)<40?fw:back,28,true);
        UnityEngine.Object.DestroyImmediate(root.gameObject);return row;
    }
    static void Shoot(List<Texture2D> row,Camera eye,Vector3 from,Vector3 at,Vector3 up,float lens,bool lit=false)
    {
        eye.transform.position=from;eye.transform.rotation=Quaternion.LookRotation(at-from,up);eye.fieldOfView=lens;
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,4);eye.targetTexture=rt;eye.Render();eye.targetTexture=null;
        RenderTexture.active=rt;var t=new Texture2D(W,H,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,W,H),0,0);t.Apply();RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);row.Add(t);
    }
}
