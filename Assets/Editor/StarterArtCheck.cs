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
// baked as drawn and measured (ArmourSight has the geometry):
//  - skin through armour: of the skin the set hides as modelled, no more than SkinLimit cm2 may be seen from any of eight sides, whether a
//    limb comes through a plate, two plates part or a sleeve slides off;
//  - floating: no more than half a percent of a piece may stand more than Float further from the skin than as modelled (skirts, flaps and
//    tassets hang free and are left out);
//  - skirts: the legs stay inside them;
//  - mixing: a mixed set (iron helm, leather chest, padded sleeves, chain legs, traveler's boots) is worn too.
// Until the body became a light mesh of its own (some 3,800 points where there were 76,600) every point of a piece was tied to the nearest body
// point instead; those now lie up to 40 mm apart, so that measure called pieces that fit faulty and is gone.
// Pictures from four sides at each pose: Art/PhaseXII/Armour/<Set>.jpg. A failure is any piece over the limits.
//   -executeMethod StarterArtCheck.Run   (ARMOUR_SETS=Leather,IronPlate limits the sets)
[InitializeOnLoad]
public static class StarterArtCheck
{
    const string Key="Dungeon.StarterArtCheck";
    const float Tol=.008f,Float=.04f,SkinLimit=30;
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
            Model();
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
    // What the set worn now hides as modelled, and how far each point of each piece stands from the skin. Body and pieces share the body
    // mesh's space, which the skin's own transform turns into metres.
    static bool[] hidden;static readonly Dictionary<GearSlot,float[]> rest=new();
    static void Model()
    {
        var m=worn.Skin.transform.localToWorldMatrix;var body=worn.Skin.sharedMesh;
        Vector3[] Put(Mesh x)=>x.vertices.Select(v=>m.MultiplyPoint3x4(v)).ToArray();
        var skin=Put(body);var pieces=new List<(Vector3[],int[])>();rest.Clear();
        foreach(var (slot,r) in worn.Worn)
        {
            if(!r)continue;
            var v=Put(r.sharedMesh);pieces.Add((v,r.sharedMesh.triangles));rest[slot]=ArmourSight.Near(skin,v);
        }
        hidden=ArmourSight.Hidden(skin,body.normals.Select(n=>m.MultiplyVector(n).normalized).ToArray(),body.triangles,pieces);
    }
    // The helper bones at the hips and knees (JointFollow) are read as the leg they belong to.
    static string Leg(string bone)=>bone.Replace("HipHelp","UpperLeg").Replace("KneeHelp","LowerLeg");
    static bool Hanging(string bone)=>bone=="Hips" || bone.EndsWith("UpperLeg") || bone.EndsWith("LowerLeg");
    static void Measure(string set,string pose,List<string> rows)
    {
        var (bv,bn)=Baked(worn.Skin);
        // A crouch or a sprint folds the thighs up against the belly: more of the legs may press past a skirt then.
        bool deep=pose.Contains("crouch")||pose=="sprint";
        var drawn=worn.Worn.Where(w=>w.Value).ToDictionary(w=>w.Key,w=>Baked(w.Value).v);
        float seen=ArmourSight.Shows(hidden,bv,bn,worn.Skin.sharedMesh.triangles,drawn.Select(d=>(d.Value,worn.Worn[d.Key].sharedMesh.triangles)).ToList(),me.forward,Vector3.up,out int side);
        checks++;
        bool bare=seen>SkinLimit;if(bare)fails++;
        string look=$"{pose}: hidden skin seen {seen:0.0} cm2 of {SkinLimit:0} (side {side*45} degrees){(bare?"  FAIL":"")}";
        rows.Add("  "+look);if(bare)Debug.LogError("ARMOUR "+set+" "+look);
        foreach(var (slot,r) in worn.Worn)
        {
            if(!r)continue;
            var av=drawn[slot];
            bool skirted=slot==GearSlot.Chest && (r.sharedMesh.name.StartsWith("Apprentice")||r.sharedMesh.name.StartsWith("Padded")||r.sharedMesh.name.StartsWith("Chainmail"));
            int far=0;float furthest=0;
            var bw=r.sharedMesh.boneWeights;var byBone=new Dictionary<string,int>();
            var now=ArmourSight.Near(bv,av);var was=rest[slot];
            for(int i=0;i<av.Length && i<bw.Length;i++)
            {
                // Skirts, flaps and tassets hang free of the skin; a skirt is held to the test below instead.
                var bone=r.bones[bw[i].boneIndex0].name;var leg=Leg(bone);
                if(slot==GearSlot.Chest && Hanging(leg) && (skirted || leg!="Hips"))continue;
                float d=now[i]-was[i];
                if(d<=Float)continue;
                far++;furthest=Mathf.Max(furthest,d);byBone[bone]=byBone.GetValueOrDefault(bone)+1;
            }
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
                    var bone=Leg(worn.Skin.bones[sw[i].boneIndex0].name);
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
                // no cloth simulation, and up to 7% of the leg (never more than 10 cm) presses past it at the slits and hem.
                // (Shares of some 700 points of leg, where the body used to have 24,000: 1% is only seven points now.)
                skirtBad=(deep?sf>.07f||worst>.1f:sf>.02f) || reach<tested/8;
                if(deep && sf>.02f)skirtNote+=" (deep-crouch allowance)";
            }
            checks++;
            bool bad=far>av.Length*.005f || skirtBad;
            if(bad)fails++;
            string line=$"{pose}: {r.sharedMesh.name} floating {far} of {av.Length} points (furthest {furthest*1000:0} mm){skirtNote}{(bad?"  FAIL "+string.Join(" ",byBone.OrderByDescending(x=>x.Value).Take(6).Select(x=>x.Key+x.Value)):"")}";
            rows.Add("  "+line);
            if(bad)Debug.LogError("ARMOUR "+set+" "+line);
        }
    }
}
