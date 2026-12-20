using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// Pass 6: the Grave Brute's body against what stops a player walking into it.
//   -executeMethod EcologyCheck.Brute [-ecoShots <folder>]
// Measures the Brute's drawn body (its skinned meshes, baked in the pose it stands in), its hit volumes and its blocking
// capsule, walks the player into it, and says how wide the band is in which a blade can land: from as close as one can
// stand to where the point of a light cut no longer reaches a hit volume. Pictures from the side and from above go to
// the folder given.
public static partial class EcologyCheck
{
    public static void Brute()=>Begin("brute",CombatLabBuild.Scene);
    static IEnumerator<object> BruteRun()
    {
        foreach(var _ in FindPlayer(false))yield return null;
        Time.captureFramerate=30;
        hp.ConfigureState(9000,9000,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        yield return null;
        var arena=new Vector3(0,.12f,-16);
        // A one-handed sword in hand, as the combat trials arm him.
        p.GetComponent<ThirdPersonAnimationTest>().SetThirdPerson(true);
        var sword=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).First(x=>x.definition && x.definition.weapon==WeaponClass.Sword);
        var blade=sword.definition;bool got=bag.Collect(sword);
        bool armed=got && bag.Equip(bag.items.FindLastIndex(i=>i.definition==blade),GearSlot.MainHand);
        for(int i=0;i<600 && (!c.Weapon || !c.CanInteract);i++)yield return null;
        string folder=Arg("-ecoShots","");
        if(folder!="")Directory.CreateDirectory(folder);
        foreach(string kind in new[]{"Brute","Scavenger","Hound"})
        {
            Put(arena+new Vector3(14,0,0),0);
            var b=Spawn(kind,arena,180);
            b.Life.ConfigureState(90000,90000,false);
            yield return null;yield return null;
            b.enabled=false;
            foreach(var _ in Wait(.5f))yield return null;
            var cap=b.GetComponent<CapsuleCollider>();
            // The drawn body, from the knees to the shoulders, towards the player (-z) and to the sides.
            var front=new List<float>();var side=new List<float>();var cloud=new List<Vector3>();
            var baked=new Mesh();float top=0;
            foreach(var skin in b.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.BakeMesh(baked,true);
                var to=skin.transform.localToWorldMatrix;
                foreach(var v in baked.vertices)
                {
                    var w=to.MultiplyPoint3x4(v)-b.transform.position;
                    top=Mathf.Max(top,w.y);cloud.Add(w);
                    if(w.y<b.data.height*.25f || w.y>b.data.height*.8f)continue;
                    front.Add(-w.z);side.Add(Mathf.Abs(w.x));
                }
            }
            foreach(var solid in b.GetComponentsInChildren<MeshFilter>())
            {
                if(!solid.sharedMesh || !solid.GetComponent<MeshRenderer>())continue;
                var to=solid.transform.localToWorldMatrix;
                foreach(var v in solid.sharedMesh.vertices)
                {
                    var w=to.MultiplyPoint3x4(v)-b.transform.position;
                    top=Mathf.Max(top,w.y);cloud.Add(w);
                    if(w.y<b.data.height*.25f || w.y>b.data.height*.8f)continue;
                    front.Add(-w.z);side.Add(Mathf.Abs(w.x));
                }
            }
            // The same by height, in bands of 0.6 m: what is in front of a man is not what is above his head.
            string bands="";
            for(float lo=0;lo<top;lo+=.6f)
            {
                var ff=new List<float>();var ss=new List<float>();var bb=new List<float>();
                foreach(var w in cloud){if(w.y<lo || w.y>=lo+.6f)continue;ff.Add(-w.z);bb.Add(w.z);ss.Add(Mathf.Abs(w.x));}
                ff.Sort();ss.Sort();bb.Sort();
                if(ff.Count>0)bands+=$" [{lo:0.0}-{lo+.6f:0.0} m: front {ff[(ff.Count-1)*98/100]:0.00}, back {bb[(bb.Count-1)*98/100]:0.00}, side {ss[(ss.Count-1)*98/100]:0.00}]";
            }
            Debug.Log($"ECOBRUTE {b.data.title} drawn body by height:{bands}");
            front.Sort();side.Sort();
            float F(List<float> l,float q)=>l.Count==0?0:l[Mathf.Clamp(Mathf.RoundToInt((l.Count-1)*q),0,l.Count-1)];
            // The hit volumes, as far forward as they come between the same heights.
            var vol=b.GetComponent<MonsterVolumes>();float volFront=0,volSide=0;
            for(int i=0;vol && i<vol.Regions;i++)
            {
                var ce=vol.Center(i)-b.transform.position;
                if(ce.y<b.data.height*.25f || ce.y>b.data.height*.8f)continue;
                volFront=Mathf.Max(volFront,-ce.z+vol.Radius(i));volSide=Mathf.Max(volSide,Mathf.Abs(ce.x)+vol.Radius(i));
            }
            // As close as the player can walk.
            var cc=p.GetComponent<CharacterController>();
            Put(arena+new Vector3(0,0,-4),0);
            yield return null;
            for(int i=0;i<240;i++){cc.Move(Vector3.forward*.03f+Vector3.down*.02f);yield return null;}
            float stand=Flat(p.transform.position,b.transform.position);
            var low=cloud.Where(w=>w.y<1.8f).Select(w=>-w.z).OrderBy(x=>x).ToList();float frontLow=F(low,.98f);
            float gapBody=stand-cc.radius-frontLow;
            // Light cuts from there outwards, 5 cm at a time: how far out one still lands on it as it stands.
            float landsTo=0;int landed=0,tried=0;
            for(float d=stand;d<=stand+.9f;d+=.05f)
            {
                Put(b.transform.position+Vector3.back*d,0);
                foreach(var _ in Wait(.35f))yield return null;
                float was=b.posture.Value;
                if(c.Request(false))
                {
                    yield return null;
                    var attack=c.Attack;int sequence=c.Sequence;
                    for(int i=0;i<300 && c.Attack==attack && c.Sequence==sequence && attack!=null;i++)yield return null;
                }
                tried++;
                if(b.posture.Value>was){landed++;landsTo=d;}else if(landed>0 && d>landsTo+.11f)break;
                foreach(var _ in Wait(.5f))yield return null;
            }
            Put(b.transform.position+Vector3.back*stand,0);
            // The band: from there to where the point of the cut is still inside a hit volume.
            float furthest=landsTo;
            float band=furthest-stand;
            string line=$"{b.data.title}: definition radius {b.data.radius:0.00} m, height {b.data.height:0.00} m (drawn {top:0.00} m); blocking capsule {(cap?cap.radius*b.transform.lossyScale.x:0):0.00} m; drawn body between knee and shoulder reaches {F(front,.98f):0.00} m forward (most {F(front,1):0.00}) and {F(side,.98f):0.00} m to the side (most {F(side,1):0.00}); hit volumes reach {volFront:0.00} m forward, {volSide:0.00} m to the side; the player (radius {cc.radius:0.00}) can stand {stand:0.00} m from its middle, {gapBody:0.00} m of air between his capsule and its drawn front below 1.8 m ({frontLow:0.00} m forward); a light cut with the {c.Weapon?.id} lands from {stand:0.00} to {furthest:0.00} m ({landed} of {tried} cuts tried): a band of {band:0.00} m";
            Debug.Log("ECOBRUTE "+line);
            if(kind=="Brute")
            {
                // Its blocking capsule must not hold the player further out than a cut can reach comfortably, and must
                // not let him stand inside the drawn body.
                Ok(armed && band>=.3f && gapBody<=.15f && gapBody>=-.15f,line);
                Ok(cap && Mathf.Abs(cap.radius-PhaseIIIBuild.BruteBlock)<.001f && cap.radius>=frontLow-.1f && Mathf.Abs(b.data.radius-.86f)<.001f,$"the Brute's blocking capsule is the builder's ({(cap?cap.radius:0):0.00} m) and not thinner than its drawn front at a man's height ({frontLow:0.00} m); the room it takes up for spacing, reach and movement is unchanged (radius {b.data.radius:0.00} m)");
            }
            if(folder!="")
            {
                foreach(var _ in Wait(.3f))yield return null;
                var mid=(p.transform.position+b.transform.position)*.5f+Vector3.up*b.data.height*.5f;
                Shot(Path.Combine(folder,kind+"_side.png"),mid+Vector3.right*12,mid,true,b.data.height*.75f);
                Shot(Path.Combine(folder,kind+"_above.png"),mid+Vector3.up*12+Vector3.forward*.01f,mid,true,2.2f);
                Shot(Path.Combine(folder,kind+"_view.png"),p.transform.position+Vector3.up*1.6f-Vector3.forward*1.6f+Vector3.right*1.4f,b.transform.position+Vector3.up*1.5f,false,0);
            }
            Object.Destroy(b.gameObject);
            yield return null;
        }
    }
    static void Shot(string path,Vector3 from,Vector3 at,bool flat,float half)
    {
        var eye=new GameObject("Brute picture").AddComponent<Camera>();
        eye.transform.position=from;eye.transform.LookAt(at);
        eye.orthographic=flat;if(flat)eye.orthographicSize=half;else eye.fieldOfView=55;
        eye.nearClipPlane=.1f;eye.farClipPlane=60;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.32f,.34f,.38f);
        var lamp=new GameObject("Brute picture light").AddComponent<Light>();
        lamp.type=LightType.Directional;lamp.intensity=1.4f;lamp.transform.rotation=Quaternion.LookRotation(at-from+Vector3.down*4);
        var canvas=new RenderTexture(1280,720,24);eye.targetTexture=canvas;eye.Render();
        var was=RenderTexture.active;RenderTexture.active=canvas;
        var picture=new Texture2D(canvas.width,canvas.height,TextureFormat.RGB24,false);
        picture.ReadPixels(new Rect(0,0,canvas.width,canvas.height),0,0);picture.Apply();RenderTexture.active=was;
        File.WriteAllBytes(path,picture.EncodeToPNG());
        eye.targetTexture=null;Object.DestroyImmediate(eye.gameObject);Object.DestroyImmediate(lamp.gameObject);canvas.Release();
    }
}
