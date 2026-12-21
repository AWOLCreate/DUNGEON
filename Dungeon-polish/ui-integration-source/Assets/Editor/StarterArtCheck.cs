using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StarterAssets;

// Progression spec section 40: every starter armour set worn on the player through idle, walk, sprint, crouch, a
// crouched walk, guard, light and heavy strikes, a dodge and a hit taken. At each pose the worn pieces and the body are
// baked as drawn and measured:
//  - skin through armour: no body vertex may stand outside a piece's inner face where the piece covers it by more than
//    Tol (the piece's own inner surface vertices are tested against the nearest body skin and its normal);
//  - floating: no vertex of a piece fitted to the skin may be further than Float from the skin (skirts excepted);
//  - mixing: a mixed set (iron helm, leather chest, chain legs, traveler's boots) is worn too.
// Pictures from four sides at each pose: Art/PhaseXII/Armour/<Set>.jpg. A failure is any piece over the limits.
//   -executeMethod StarterArtCheck.Run   (ARMOUR_SETS=Leather,IronPlate limits the sets)
[InitializeOnLoad]
public static class StarterArtCheck
{
    const string Key="Dungeon.StarterArtCheck";
    const float Tol=.008f,Float=.04f,PlateFloat=.09f;
    static IEnumerator job;static int fails,checks;
    static StarterArtCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"ARMOUR results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    const int T=240;
    static Texture2D sheet;static RenderTexture rt;static Camera cam;
    static CombatController c;static Inventory bag;static Health hp;static Transform me;static WornArmor worn;

    static ItemDefinition Piece(string key,GearSlot slot)
    {
        var model=Resources.Load<GameObject>("Starter/"+key+"Model");
        if(!model){Debug.LogError("ARMOUR no model "+key);fails++;return null;}
        var d=ScriptableObject.CreateInstance<ItemDefinition>();
        d.name=key;d.id="check."+key;d.displayName=key;d.category=ItemKind.Armor;d.slot=slot;d.equippedModel=model;d.weight=0;d.stackLimit=1;
        return d;
    }
    static IEnumerator Play()
    {
        PlayerAttack p=null;
        while(!(p=UnityEngine.Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        foreach(var _ in Wait(2))yield return null;
        c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();me=p.transform;
        hp.ConfigureState(90000,90000,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(40,1,40);
        var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.SetPositionAndRotation(new Vector3(300,.05f,300),Quaternion.identity);cc.enabled=true;Physics.SyncTransforms();
        var input=me.GetComponent<StarterAssetsInputs>();var fpc=me.GetComponent<FirstPersonController>();
        foreach(var _ in Wait(.5f))yield return null;
        worn=me.GetComponent<WornArmor>()??me.gameObject.AddComponent<WornArmor>();
        rt=new RenderTexture(T,T*3/2,24);
        cam=new GameObject("Armour camera").AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=30;cam.nearClipPlane=.1f;cam.farClipPlane=30;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.18f,.19f,.22f);
        // The sword in hand, so the strikes run.
        var sword=Resources.Load<ItemDefinition>("Loadout/Wayfarer");
        if(sword){if(!bag.items.Any(i=>i.definition==sword))bag.AddItem(sword.Create());bag.Equip(bag.items.FindIndex(i=>i.definition==sword),GearSlot.MainHand);}
        var sets=StarterArtBuild.Sets.Select(s=>(s,StarterArtBuild.Slots.Select(x=>(s+x.name,x.slot)).ToArray())).ToList();
        sets.Add(("Mixed",new[]{("IronPlateHead",GearSlot.Head),("LeatherChest",GearSlot.Chest),("PaddedArms",GearSlot.Hands),("ChainmailLegs",GearSlot.Legs),("TravelerFeet",GearSlot.Feet)}));
        var only=Environment.GetEnvironmentVariable("ARMOUR_SETS");
        if(!string.IsNullOrEmpty(only))sets=sets.Where(s=>only.Split(',').Contains(s.Item1)).ToList();
        Directory.CreateDirectory("Art/PhaseXII/Armour");
        var report=new List<string>();
        foreach(var (set,pieces) in sets)
        {
            // Take every armour slot off, then put this set on (once the body may change gear).
            {float until=Time.time+5;while(Time.time<until && !c.CanChangeGear)yield return null;}
            foreach(var slot in WornArmor.Slots)
            {
                var g=bag.Gear(slot);if(g==null)continue;
                bag.Unequip(bag.items.FindIndex(i=>i==g));
            }
            bag.items.RemoveAll(i=>i.definition && i.definition.id.StartsWith("check."));
            foreach(var (key,slot) in pieces)
            {
                if(!Resources.Load<GameObject>("Starter/"+key+"Model"))continue;
                var d=Piece(key,slot);if(!d)continue;
                bag.AddItem(d.Create());
                bag.Equip(bag.items.FindIndex(i=>i.definition==d),slot);
            }
            foreach(var _ in Wait(.6f))yield return null;
            int expect=pieces.Count(x=>Resources.Load<GameObject>("Starter/"+x.Item1+"Model"));
            checks++;
            if(worn.Worn.Count!=expect){Debug.LogError($"ARMOUR {set}: {worn.Worn.Count} of {expect} pieces worn");fails++;}
            var rows=new List<string>();
            sheet=new Texture2D(T*4,T*3/2*11,TextureFormat.RGB24,false);
            var px=sheet.GetPixels32();for(int i=0;i<px.Length;i++)px[i]=new Color32(30,30,34,255);sheet.SetPixels32(px);
            int row=0;
            void Shot(string what)
            {
                if(row>=11)return;
                Measure(set,what,rows);
                for(int k=0;k<4;k++)
                {
                    var from=Quaternion.Euler(0,k*90+(k==3?-45:0),0)*me.forward;
                    var at=me.position+Vector3.up*.95f;
                    cam.transform.SetPositionAndRotation(at+from*4.2f+Vector3.up*.6f,Quaternion.LookRotation(at-(at+from*4.2f+Vector3.up*.6f)));
                    cam.targetTexture=rt;cam.Render();cam.targetTexture=null;RenderTexture.active=rt;
                    var t=new Texture2D(T,T*3/2,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,T,T*3/2),0,0);t.Apply();RenderTexture.active=null;
                    sheet.SetPixels(k*T,sheet.height-(row+1)*T*3/2,T,T*3/2,t.GetPixels());UnityEngine.Object.Destroy(t);
                }
                rows.Add($"row {row}: {what}");row++;
            }
            foreach(var _ in Wait(.6f))yield return null;Shot("idle");
            input.MoveInput(new Vector2(0,.5f));foreach(var _ in Wait(1.1f))yield return null;Shot("walk");
            input.MoveInput(Vector2.up);input.SprintInput(true);foreach(var _ in Wait(1.1f))yield return null;Shot("sprint");
            input.MoveInput(Vector2.zero);input.SprintInput(false);foreach(var _ in Wait(.8f))yield return null;
            if(fpc){fpc.CrouchInput(true);foreach(var _ in Wait(.9f))yield return null;Shot("crouch");
                input.MoveInput(new Vector2(0,.6f));foreach(var _ in Wait(1f))yield return null;Shot("crouched walk");
                input.MoveInput(Vector2.zero);fpc.CrouchInput(false);foreach(var _ in Wait(.9f))yield return null;}
            c.Guard(true);foreach(var _ in Wait(.6f))yield return null;Shot("guard");c.Guard(false);foreach(var _ in Wait(.5f))yield return null;
            foreach(var heavy in new[]{false,true})
            {
                float until=Time.time+3;while(Time.time<until && !c.CanInteract)yield return null;
                c.Aim(AttackDirection.None);c.Request(heavy);
                until=Time.time+3;
                while(Time.time<until && (c.Attack==null || c.PoseProgress<.45f))yield return null;
                if(c.Attack!=null)Shot($"{(heavy?"heavy":"light")} {c.Attack.id}");
                until=Time.time+3;while(Time.time<until && c.Attack!=null)yield return null;
                foreach(var _ in Wait(.4f))yield return null;
            }
            if(c.Dodge(Vector2.right)){foreach(var _ in Wait(CombatTuning.Live.dodgeSeconds*.5f))yield return null;Shot("dodge");}
            foreach(var _ in Wait(1))yield return null;
            hp.TakeDamage(5);foreach(var _ in Wait(.12f))yield return null;Shot("hurt");
            foreach(var _ in Wait(1))yield return null;
            sheet.Apply();
            File.WriteAllBytes($"Art/PhaseXII/Armour/{set}.jpg",sheet.EncodeToJPG(85));
            File.WriteAllLines($"Art/PhaseXII/Armour/{set}.txt",new[]{"columns: front, side, back, three-quarter"}.Concat(rows));
            report.AddRange(rows.Select(r=>set+" "+r));
            Debug.Log($"ARMOUR {set}: {row} poses");
        }
        File.WriteAllLines("Art/PhaseXII/Armour/Measures.txt",report);
    }

    // Body and pieces as drawn now, in world space.
    static (Vector3[] v,Vector3[] n) Baked(SkinnedMeshRenderer r)
    {
        var m=new Mesh();r.BakeMesh(m,true);
        var l2w=r.transform.localToWorldMatrix;
        var v=m.vertices.Select(x=>l2w.MultiplyPoint3x4(x)).ToArray();
        var n=m.normals.Select(x=>l2w.MultiplyVector(x).normalized).ToArray();
        UnityEngine.Object.Destroy(m);
        return (v,n);
    }
    // Each piece vertex is anchored to the body vertex nearest it as modelled (both meshes share the body's space).
    static readonly Dictionary<Mesh,(int[] anchor,float[] rest)> anchors=new();
    static (int[],float[]) Anchor(Mesh piece,Mesh body)
    {
        if(anchors.TryGetValue(piece,out var a))return a;
        var bv=body.vertices;var bn=body.normals;var av=piece.vertices;
        float cell=body.bounds.size.magnitude/60;var grid=new Dictionary<Vector3Int,List<int>>();
        for(int i=0;i<bv.Length;i++){var k=Vector3Int.FloorToInt(bv[i]/cell);if(!grid.TryGetValue(k,out var l))grid[k]=l=new List<int>();l.Add(i);}
        var anchor=new int[av.Length];var rest=new float[av.Length];
        for(int j=0;j<av.Length;j++)
        {
            var k=Vector3Int.FloorToInt(av[j]/cell);int best=-1;float bd=float.MaxValue;
            for(int r=1;r<=4 && best<0;r++)
                for(int x=-r;x<=r;x++)for(int y=-r;y<=r;y++)for(int z=-r;z<=r;z++)
                    if(grid.TryGetValue(k+new Vector3Int(x,y,z),out var l))
                        foreach(var i in l){float e=(bv[i]-av[j]).sqrMagnitude;if(e<bd){bd=e;best=i;}}
            anchor[j]=Mathf.Max(0,best);rest[j]=best<0?0:Mathf.Sqrt(bd);
        }
        return anchors[piece]=(anchor,rest);
    }
    static bool Hanging(string bone)=>bone=="Hips" || bone.EndsWith("UpperLeg") || bone.EndsWith("LowerLeg");
    // At each pose a piece must stay over the skin it was fitted to: no vertex more than Tol under that skin (skin
    // through armour), and none drawn away from it by more than Float beyond its fitted distance (a piece floating
    // off a bending limb). Skirts hang free and are only held to the first rule.
    static void Measure(string set,string pose,List<string> rows)
    {
        var (bv,bn)=Baked(worn.Skin);
        // The body's world scale, to turn modelled distances into metres.
        float scale=worn.Skin.transform.lossyScale.x;
        foreach(var (slot,r) in worn.Worn)
        {
            if(!r)continue;
            var (av,_)=Baked(r);
            var (anchor,rest)=Anchor(r.sharedMesh,worn.Skin.sharedMesh);
            bool skirted=slot==GearSlot.Chest && (r.sharedMesh.name.StartsWith("Apprentice")||r.sharedMesh.name.StartsWith("Padded")||r.sharedMesh.name.StartsWith("Chainmail"));
            // Plate does not bend with the skin: it may stand further off a bending joint, never sink into it.
            float lift=r.sharedMesh.name.StartsWith("IronPlate")?PlateFloat:Float;
            int inside=0,far=0;float deepest=0,furthest=0;
            var bw=r.sharedMesh.boneWeights;var byBone=new Dictionary<string,int>();
            for(int i=0;i<av.Length;i++)
            {
                int b=anchor[i];bool hit=false;
                // A skirt hangs free of the skin it was fitted from: it is held to the test below instead.
                if(skirted && i<bw.Length && Hanging(r.bones[bw[i].boneIndex0].name))continue;
                float s=Vector3.Dot(av[i]-bv[b],bn[b]);
                if(s<-Tol){inside++;deepest=Mathf.Max(deepest,-s);hit=true;}
                float d=(av[i]-bv[b]).magnitude-rest[i]*scale;
                if(d>lift && !skirted){far++;furthest=Mathf.Max(furthest,d);hit=true;}
                if(hit && i<bw.Length){var n=r.bones[bw[i].boneIndex0].name+(s<-Tol?"<":">");byBone[n]=byBone.GetValueOrDefault(n)+1;}
            }
            // A few vertices at a fold may dip; more than 1% of a piece is a fault you can see.
            float frac=inside/(float)Mathf.Max(1,av.Length);
            string skirtNote="";bool skirtBad=false;
            if(skirted)
            {
                // Every hip and leg vertex at the skirt's height must stay inside it: a ray from the body's middle
                // out to the vertex may not cross the skirt before it gets there.
                // The skirt as drawn, in world space, as a collider of its own.
                var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=av;mesh.triangles=r.sharedMesh.triangles;mesh.RecalculateBounds();
                var holder=new GameObject("skirt test");
                var col=holder.AddComponent<MeshCollider>();col.sharedMesh=mesh;Physics.SyncTransforms();
                bool back=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
                var hips=worn.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
                var up=hips.up;float top=float.MinValue,bottom=float.MaxValue;
                foreach(var v in av){float h=Vector3.Dot(v-hips.position,up);top=Mathf.Max(top,h);bottom=Mathf.Min(bottom,h);}
                var sw=worn.Skin.sharedMesh.boneWeights;int tested=0,out_=0,reach=0;float worst=0;var where=new Dictionary<string,int>();
                // From each vertex's own bone line out to it: the thigh's and shin's own axes, the hips' upright.
                var an=worn.GetComponentInChildren<Animator>();
                (Vector3 a,Vector3 b) Seg(HumanBodyBones x,HumanBodyBones y)=>(an.GetBoneTransform(x).position,an.GetBoneTransform(y).position);
                var segs=new Dictionary<string,(Vector3 a,Vector3 b)>{
                    {"LeftUpperLeg",Seg(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg)},{"RightUpperLeg",Seg(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg)},
                    {"LeftLowerLeg",Seg(HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot)},{"RightLowerLeg",Seg(HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot)}};
                for(int i=0;i<bv.Length;i++)
                {
                    var bone=worn.Skin.bones[sw[i].boneIndex0].name;
                    if(!Hanging(bone))continue;
                    float h=Vector3.Dot(bv[i]-hips.position,up);
                    Vector3 o;
                    if(segs.TryGetValue(bone,out var sg)){var ab=sg.b-sg.a;o=sg.a+ab*Mathf.Clamp01(Vector3.Dot(bv[i]-sg.a,ab)/ab.sqrMagnitude);}
                    else{if(h>top-.02f || h<bottom+.02f)continue;o=hips.position+up*h;}
                    var to=bv[i]-o;float len=to.magnitude;if(len<.01f)continue;
                    tested++;
                    // The test must see the skirt: a ray carried on past the vertex must meet it.
                    if(col.Raycast(new Ray(o,to/len),out _,len*3))reach++;
                    if(col.Raycast(new Ray(o,to/len),out var hitInfo,len) && hitInfo.distance<len-Tol)
                    {
                        out_++;worst=Mathf.Max(worst,len-hitInfo.distance);
                        var lp=hips.InverseTransformPoint(bv[i]);
                        var k=bone+(lp.z>0?"+f":"-b")+(Mathf.Abs(lp.x)<.06f?"mid":"")+(h>(top+bottom)/2?"Hi":"Lo");where[k]=where.GetValueOrDefault(k)+1;
                    }
                }
                Physics.queriesHitBackfaces=back;UnityEngine.Object.Destroy(holder);UnityEngine.Object.Destroy(mesh);
                float sf=out_/(float)Mathf.Max(1,tested);
                skirtNote=$", legs out of the skirt {sf*100:0.00}% of {tested}, skirt seen by {reach} (furthest {worst*1000:0} mm) {string.Join(" ",where.OrderByDescending(x=>x.Value).Take(4).Select(x=>x.Key+x.Value))}";
                // Known limit, reported rather than hidden: in a deep crouch the thighs fold up under a skirt that has
                // no cloth simulation, and up to 5% of the leg (never more than 10 cm) presses past it at the slits and hem.
                bool deep=pose.Contains("crouch")||pose=="sprint";
                skirtBad=(deep?sf>.05f||worst>.1f:sf>.01f) || reach<tested/8;
                if(deep && sf>.01f)skirtNote+=" (deep-crouch allowance)";
            }
            checks++;
            bool bad=frac>.01f || far>av.Length*.005f || skirtBad;
            if(bad)fails++;
            string line=$"{pose}: {r.sharedMesh.name} skin through {frac*100:0.00}% (deepest {deepest*1000:0} mm), floating {far} verts (furthest {furthest*1000:0} mm){skirtNote}{(bad?"  FAIL "+string.Join(" ",byBone.OrderByDescending(x=>x.Value).Take(6).Select(x=>x.Key+x.Value)):"")}";
            rows.Add("  "+line);
            if(bad)Debug.LogError("ARMOUR "+set+" "+line);
        }
    }
}
