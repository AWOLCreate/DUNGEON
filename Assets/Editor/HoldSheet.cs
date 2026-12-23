using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Pictures of everything a player can hold and wear, on the player's own body in the running game: each weapon, shield and conduit
// ready, on guard, the hand close up, put away (from behind) and in first person; each armour set from the front, the side and
// behind; the drawn face close up. Pages: Logs/HoldSheet/Hold_1.png and on, Armour_1.png and on, Face.png (not committed).
//   sp.ps1 -Method HoldSheet.Run [-Extra '-only','TowerShield,Claws']
// With -hands: only the hands, close from four sides on guard (thumb side, front, back of the hand, palm), the second hand too where it holds:
// Hands_1.png and on; -armour Set wears that set, -tag names the pages.
// With -pose: also every joint of both hands on guard, the body's and the view's own, from the wrist (Logs/HoldSheet/Pose_<item>.txt).
[InitializeOnLoad]
public static class HoldSheet
{
    const string Key="Dungeon.HoldSheet";const int H=300,Wide=436,PerPage=10;
    static IEnumerator job;static Camera eye;static RenderTexture tall,wide;static PlayerAttack p;static CombatController c;static Inventory bag;
    static HoldSheet(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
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
        try{job??=Steps();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        Debug.Log("HOLDSHEET done");EditorApplication.Exit(0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static IEnumerator Steps()
    {
        string was=CharacterSkills.StorageKey;
        CharacterSkills.UseStore("Dungeon.HoldSheet.Character");CharacterSkills.ResetCharacter();
        // Strong and skilled enough for everything.
        for(int i=0;i<12;i++)CharacterSkills.AwardCampaign("hold-sheet-"+i,6,out _);
        for(int i=0;i<60;i++){var add=new int[CharacterStats.Count];add[i%add.Length]=1;CharacterSkills.Allocate(add,out _);}
        for(int i=0;i<200;i++){var add=new int[CharacterStats.Count];add[i%2==0?(int)CharacterStats.Attribute.Strength:(int)CharacterStats.Attribute.Dexterity]=1;if(!CharacterSkills.Allocate(add,out _))break;}
        try{var run=Play();while(run.MoveNext())yield return run.Current;}
        finally{CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);}
    }
    static Texture2D Shoot(Camera cam,RenderTexture rt)
    {
        var keep=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=keep;
        RenderTexture.active=rt;var x=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);x.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);x.Apply();RenderTexture.active=null;
        return x;
    }
    static Texture2D From(float yaw,Vector3 at,float far,float lift=.15f)
    {
        var dir=Quaternion.AngleAxis(yaw,Vector3.up)*p.transform.forward;
        eye.transform.position=at+dir*far+Vector3.up*lift;eye.transform.LookAt(at);
        return Shoot(eye,tall);
    }
    static void Page(string name,List<Texture2D[]> rows,int columns)
    {
        if(rows.Count==0)return;
        int w=rows.Max(r=>r.Sum(t=>t.width)),lines=(rows.Count+columns-1)/columns;
        var page=new Texture2D(w*columns,H*lines,TextureFormat.RGB24,false);
        for(int i=0;i<rows.Count;i++)
        {
            int x=(i%columns)*w,y=(lines-1-i/columns)*H;
            foreach(var t in rows[i]){page.SetPixels(x,y,t.width,t.height,t.GetPixels());x+=t.width;UnityEngine.Object.Destroy(t);}
        }
        page.Apply();File.WriteAllBytes($"Logs/HoldSheet/{name}.png",page.EncodeToPNG());UnityEngine.Object.Destroy(page);rows.Clear();
    }
    // Where every joint of the hands is, from its own wrist, metres and quaternions (x y z w) in Unity's axes: now, and with the hand open at rest.
    static void Pose(string item,Animator body)
    {
        var said=new System.Text.StringBuilder("who hand bone | position | rotation | rest position | rest rotation\n");
        string V(Vector3 v)=>string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:0.00000} {1:0.00000} {2:0.00000}",v.x,v.y,v.z);
        string Q(Quaternion q)=>string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:0.00000} {1:0.00000} {2:0.00000} {3:0.00000}",q.x,q.y,q.z,q.w);
        void Say(string who,string hand,Transform wrist,SkinnedMeshRenderer skin,Func<Transform,bool> mine)
        {
            var bind=skin.sharedMesh.bindposes;int w=Array.IndexOf(skin.bones,wrist);if(w<0){said.AppendLine($"{who} {hand}: no wrist in the skin");return;}
            for(int i=0;i<skin.bones.Length;i++)
            {
                var b=skin.bones[i];if(!b || !mine(b))continue;
                // Without the lens: the skin's own root is squashed in the view.
                var now=wrist.localToWorldMatrix.inverse*b.localToWorldMatrix;var rest=bind[w]*bind[i].inverse;
                said.AppendLine($"{who} {hand} {b.name} | {V(now.GetColumn(3))} | {Q(now.rotation)} | {V(rest.GetColumn(3))} | {Q(rest.rotation)}");
            }
        }
        foreach(bool right in new[]{false,true})
        {
            var wrist=body.GetBoneTransform(right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
            var skin=body.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(r=>r.bones.Contains(wrist));
            if(skin)Say("body",right?"right":"left",wrist,skin,b=>b==wrist || b.IsChildOf(wrist));
        }
        var view=UnityEngine.Object.FindAnyObjectByType<FirstPersonViewModel>(FindObjectsInactive.Include);
        foreach(var skin in view?view.GetComponentsInChildren<SkinnedMeshRenderer>(true).Take(1):new SkinnedMeshRenderer[0])
            foreach(var wrist in skin.bones.Where(b=>b && b.name.EndsWith("Hand")))
            {
                string side=wrist.name.Substring(0,wrist.name.Length-4);
                Say("view",side.ToLowerInvariant(),wrist,skin,b=>b==wrist || b.name.StartsWith(side) && FirstPersonArms.Digits.Any(f=>b.name.Contains(f)));
            }
        // What is held, from the wrist it hangs on.
        foreach(var m in body.GetComponentsInChildren<MeshFilter>().Where(m=>m.sharedMesh && m.gameObject.activeInHierarchy))
        {
            var wrist=body.GetBoneTransform(HumanBodyBones.RightHand);if(!m.transform.IsChildOf(wrist))continue;
            var now=wrist.localToWorldMatrix.inverse*m.transform.localToWorldMatrix;
            said.AppendLine($"held right {m.name} mesh {m.sharedMesh.name} | {V(now.GetColumn(3))} | {Q(now.rotation)} | size {V(now.lossyScale)} | wrist size in metres {V(wrist.lossyScale)}");
        }
        File.WriteAllText($"Logs/HoldSheet/Pose_{item}.txt",said.ToString());Debug.Log($"HOLDSHEET pose {item}");
    }
    static int Give(ItemDefinition d){bag.AddItem(d.Create());return bag.items.FindLastIndex(i=>i.definition==d && !i.equipped);}
    static IEnumerable<object> Hold(ItemDefinition d,GearSlot slot)
    {
        int at=Give(d);if(at<0)yield break;
        if(slot==GearSlot.OffHand)bag.items[at].offHand=true;
        for(float until=Time.time+3;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,slot);yield return null;}
        if(!bag.items[at].equipped)Debug.Log($"HOLDSHEET could not equip {d.name}");
    }
    static IEnumerator Play()
    {
        while(!(p=UnityEngine.Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        foreach(var _ in Wait(2))yield return null;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        bag=p.GetComponent<Inventory>();c=p.GetComponent<CombatController>();bag.bonusMaxWeight+=500;
        var own=p.playerCamera?p.playerCamera:Camera.main;
        eye=new GameObject("Sheet eye").AddComponent<Camera>();eye.enabled=false;eye.fieldOfView=30;eye.nearClipPlane=.03f;
        eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.55f,.58f,.62f);
        tall=new RenderTexture(H,H,24){antiAliasing=4};wide=new RenderTexture(Wide,H,24){antiAliasing=4};
        Directory.CreateDirectory("Logs/HoldSheet");
        var body=p.GetComponentInChildren<Animator>();
        // Out in the open, facing the sun.
        var shell=p.GetComponent<CharacterController>();shell.enabled=false;
        var sun=UnityEngine.Object.FindObjectsByType<Light>().FirstOrDefault(l=>l.type==LightType.Directional);
        var to=sun?Vector3.ProjectOnPlane(-sun.transform.forward,Vector3.up):Vector3.back;
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(60,1,60);
        floor.GetComponent<Renderer>().material.color=new Color(.42f,.44f,.47f);
        p.transform.SetPositionAndRotation(new Vector3(300,.05f,300),Quaternion.LookRotation(to)*Quaternion.Euler(0,-25,0));shell.enabled=true;
        foreach(var _ in Wait(1))yield return null;
        Transform B(HumanBodyBones b)=>body.GetBoneTransform(b);
        string[] only=null;var args=Environment.GetCommandLineArgs();int oi=Array.IndexOf(args,"-only");if(oi>=0 && oi+1<args.Length)only=args[oi+1].Split(',');
        var all=new[]{"Armory","Loadout","World"}.SelectMany(f=>Resources.LoadAll<ItemDefinition>(f)).Distinct().OrderBy(d=>d.name).ToArray();
        bool Wanted(string n)=>only==null || only.Any(o=>n.IndexOf(o,StringComparison.OrdinalIgnoreCase)>=0);
        // -arms: the first-person arms large, in one swing, with where the cut ends of the arms lie in the view (metres from the eye).
        if(Array.IndexOf(args,"-arms")>=0)
        {
            var large=new RenderTexture(1280,720,24){antiAliasing=4};
            foreach(var d in all.Where(d=>d.category==ItemKind.Weapon && d.equippedModel && Wanted(d.name)))
            {
                bag.ClearItems();foreach(var _ in Wait(.35f))yield return null;
                foreach(var _ in Hold(d,GearSlot.MainHand))yield return null;
                foreach(var _ in Wait(1.3f))yield return null;
                for(int shot=0;shot<6;shot++)
                {
                    if(shot==1)for(float until=Time.time+2;!c.Request(false) && Time.time<until;)yield return null;
                    if(shot>0)foreach(var _ in Wait(.11f))yield return null;
                    yield return new WaitForEndOfFrame();
                    var x=Shoot(own,large);File.WriteAllBytes($"Logs/HoldSheet/Arms_{d.name}_{shot}.png",x.EncodeToPNG());UnityEngine.Object.Destroy(x);
                    var arms=UnityEngine.Object.FindAnyObjectByType<FirstPersonViewModel>().GetComponent<SkinnedMeshRenderer>();
                    var m=arms.sharedMesh;var v=m.vertices;var bw=m.boneWeights;var bind=m.bindposes;var tr=m.triangles;
                    // In the view's own metres: its lens (the squash of its transform) is left out.
                    var mats=arms.bones.Select((b,i)=>arms.transform.worldToLocalMatrix*b.localToWorldMatrix*bind[i]).ToArray();
                    Vector3 On(int i){var w=bw[i];return mats[w.boneIndex0].MultiplyPoint3x4(v[i])*w.weight0+mats[w.boneIndex1].MultiplyPoint3x4(v[i])*w.weight1+mats[w.boneIndex2].MultiplyPoint3x4(v[i])*w.weight2+mats[w.boneIndex3].MultiplyPoint3x4(v[i])*w.weight3;}
                    var edges=new Dictionary<(Vector3,Vector3),(int n,int a,int b)>();
                    for(int i=0;i<tr.Length;i+=3)for(int j=0;j<3;j++)
                    {
                        int a=tr[i+j],b=tr[i+(j+1)%3];var key=v[a].GetHashCode()<v[b].GetHashCode()?(v[a],v[b]):(v[b],v[a]);
                        edges.TryGetValue(key,out var e);edges[key]=(e.n+1,a,b);
                    }
                    var rim=edges.Values.Where(e=>e.n==1).Select(e=>e.a).Distinct().ToArray();
                    foreach(var g in rim.GroupBy(i=>v[i].x>0))Debug.Log($"HOLDSHEET arms {d.name} {shot} side {(g.Key?"+x":"-x")}: rim of {g.Count()}, in the view z {g.Min(i=>On(i).z):0.000} to {g.Max(i=>On(i).z):0.000}, y {g.Min(i=>On(i).y):0.000} to {g.Max(i=>On(i).y):0.000}, x {g.Min(i=>On(i).x):0.000} to {g.Max(i=>On(i).x):0.000}; bones {string.Join(",",g.Select(i=>arms.bones[bw[i].boneIndex0].name+" "+bw[i].weight0.ToString("0.0")).Distinct())}");
                }
            }
            yield break;
        }
        // -shadow: what the player's own camera sees of the shadow their body, weapon, shield and helm throw ahead of them.
        if(Array.IndexOf(args,"-shadow")>=0)
        {
            var large=new RenderTexture(1280,720,24){antiAliasing=4};
            shell.enabled=false;p.transform.rotation=Quaternion.LookRotation(-to);shell.enabled=true;
            foreach(var kit in new[]{"ArmoryIronGreatsword","ArmoryIronSword,TowerShield,IronPlate","ArmoryIronSword,Torch"})
            {
                bag.ClearItems();foreach(var _ in Wait(.35f))yield return null;
                var names2=kit.Split(',');
                foreach(var d in all.Where(d=>names2.Contains(d.name)))foreach(var _ in Hold(d,d.slot==GearSlot.OffHand?GearSlot.OffHand:GearSlot.MainHand))yield return null;
                if(names2.Contains("IronPlate"))foreach(var d in all.Where(d=>d.equippedModel && d.slot==GearSlot.Head && d.equippedModel.name.StartsWith("IronPlate")).Take(1))bag.Outfit(Give(d));
                foreach(var _ in Wait(1.3f))yield return null;
                yield return new WaitForEndOfFrame();
                var turn=own.transform.rotation;own.transform.rotation=Quaternion.LookRotation(-to)*Quaternion.Euler(38,0,0);
                var x=Shoot(own,large);File.WriteAllBytes($"Logs/HoldSheet/Shadow_{names2[^1]}.png",x.EncodeToPNG());UnityEngine.Object.Destroy(x);own.transform.rotation=turn;
                var held=c.Contact!=null?p.GetComponentsInChildren<Renderer>(true).Count(r=>r.forceRenderingOff):0;Debug.Log($"HOLDSHEET shadow {kit}: {held} parts left hidden after the frame");
            }
            yield break;
        }
        if(Array.IndexOf(args,"-hands")>=0)
        {
            string Said(string n,string or){int i=Array.IndexOf(args,n);return i>=0 && i+1<args.Length?args[i+1]:or;}
            var strips=new List<Texture2D[]>();var said=new List<string>();int sheet=1;string tag=Said("-tag","Hands"),suit=Said("-armour","");
            void Out(){if(strips.Count==0)return;Debug.Log($"HOLDSHEET {tag}_{sheet}: {string.Join(" | ",said)}");Page($"{tag}_{sheet}",strips,1);said.Clear();sheet++;}
            foreach(var d in all.Where(d=>d.equippedModel && (d.category==ItemKind.Weapon || d.slot==GearSlot.OffHand) && Wanted(d.name)))
            {
                bool left=d.slot==GearSlot.OffHand;
                c.SetGuardInput(false);bag.ClearItems();foreach(var _ in Wait(.3f))yield return null;
                foreach(var a in all.Where(a=>suit!="" && a.equippedModel && a.category==ItemKind.Armor && a.slot==GearSlot.Hands && a.equippedModel.name.StartsWith(suit)).Take(1))bag.Outfit(Give(a));
                if(left)foreach(var _ in Hold(all.First(x=>x.name=="ArmoryIronSword"),GearSlot.MainHand))yield return null;
                foreach(var _ in Hold(d,left?GearSlot.OffHand:GearSlot.MainHand))yield return null;
                foreach(var _ in Wait(1.2f))yield return null;
                c.SetGuardInput(true);foreach(var _ in Wait(.6f))yield return null;
                yield return new WaitForEndOfFrame();
                var strip=new List<Texture2D>();
                foreach(bool right in left?new[]{false}:new[]{true,false})
                {
                    // Round the fist: where the knuckles and the thumb are says which way it is turned.
                    Transform F(HumanBodyBones r,HumanBodyBones l)=>B(right?r:l);
                    var wrist=F(HumanBodyBones.RightHand,HumanBodyBones.LeftHand).position;var first=F(HumanBodyBones.RightIndexProximal,HumanBodyBones.LeftIndexProximal).position;var last=F(HumanBodyBones.RightLittleProximal,HumanBodyBones.LeftLittleProximal).position;
                    var along=((first+last)*.5f-wrist).normalized;var up=Vector3.ProjectOnPlane(first-last,along).normalized;var back=Vector3.Cross(along,up)*(right?1:-1);
                    var fist=(first+last)*.5f-back*.03f;var keepNear=eye.nearClipPlane;eye.nearClipPlane=.2f;
                    foreach(var way in new[]{up+along*.35f,along+up*.25f,back+up*.2f+along*.2f,-back+up*.2f+along*.35f})
                    {eye.transform.position=fist+way.normalized*.62f;eye.transform.rotation=Quaternion.LookRotation(-way,Mathf.Abs(Vector3.Dot(way.normalized,up))>.8f?back:up);strip.Add(Shoot(eye,tall));}
                    eye.nearClipPlane=keepNear;
                }
                while(strip.Count<8){var none=new Texture2D(H,H,TextureFormat.RGB24,false);strip.Add(none);}
                if(Array.IndexOf(args,"-pose")>=0)Pose(d.name,body);
                strips.Add(strip.ToArray());said.Add(d.name);if(strips.Count==5)Out();
            }
            Out();yield break;
        }
        // The face.
        bag.ClearItems();foreach(var _ in Wait(1.5f))yield return null;
        if(only==null)
        {
            var big=new RenderTexture(900,900,24){antiAliasing=8};var keep=tall;tall=big;
            var head=B(HumanBodyBones.Head).position+Vector3.up*.14f;
            foreach(var (n,yaw,far) in new[]{("Face",-12f,1.25f),("FaceSide",-60f,1.25f),("Body",-20f,3.6f)})
            {
                var t=From(yaw,n=="Body"?p.transform.position+Vector3.up*.8f:head,far,.05f);
                File.WriteAllBytes($"Logs/HoldSheet/{n}.png",t.EncodeToPNG());UnityEngine.Object.Destroy(t);
            }
            tall=keep;big.Release();
        }
        var rows=new List<Texture2D[]>();var names=new List<string>();int page=1;
        void Flush(string kind,int columns){if(rows.Count==0)return;Debug.Log($"HOLDSHEET {kind}_{page}: {string.Join(" | ",names)}");Page($"{kind}_{page}",rows,columns);names.Clear();page++;}
        var sword=all.First(d=>d.name=="ArmoryIronSword");
        foreach(var d in all.Where(d=>d.equippedModel && (d.category==ItemKind.Weapon || d.slot==GearSlot.OffHand) && Wanted(d.name)))
        {
            bool left=d.slot==GearSlot.OffHand;
            c.SetGuardInput(false);bag.ClearItems();foreach(var _ in Wait(.35f))yield return null;
            if(left)foreach(var _ in Hold(sword,GearSlot.MainHand))yield return null;
            foreach(var _ in Hold(d,left?GearSlot.OffHand:GearSlot.MainHand))yield return null;
            foreach(var _ in Wait(1.3f))yield return null;
            // A swing brings the fighting stance up, as in play.
            var row=new List<Texture2D>();var mid=p.transform.position+Vector3.up*.95f;float side=left?-28:28;
            yield return new WaitForEndOfFrame();
            row.Add(From(side,mid,4.1f));
            row.Add(From(side,B(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand).position,1.15f,.1f));
            row.Add(Shoot(own,wide));
            c.SetGuardInput(true);foreach(var _ in Wait(.6f))yield return null;
            yield return new WaitForEndOfFrame();
            row.Insert(1,From(side,mid,4.1f));
            row.Add(Shoot(own,wide));
            if(Array.IndexOf(args,"-pose")>=0)Pose(d.name,body);
            c.SetGuardInput(false);foreach(var _ in Wait(.3f))yield return null;
            // Put away: from behind.
            foreach(var i in bag.items)if(i.equipped && (i.definition==d))i.sheathed=true;
            bag.GripCommit();foreach(var _ in Wait(.7f))yield return null;
            yield return new WaitForEndOfFrame();
            row.Add(From(180+side,mid,4.1f));
            rows.Add(row.ToArray());names.Add(d.displayName);
            if(rows.Count==PerPage)Flush("Hold",1);
        }
        Flush("Hold",1);page=1;
        c.SetGuardInput(false);
        string Set(ItemDefinition d){string n=d.equippedModel.name;foreach(var s in new[]{"Model","Head","Chest","Legs","Hands","Feet"})n=n.Replace(s,"");return n;}
        foreach(var set in all.Where(d=>d.equippedModel && d.category==ItemKind.Armor && d.slot is GearSlot.Head or GearSlot.Chest or GearSlot.Legs or GearSlot.Hands or GearSlot.Feet).Where(d=>d.equippedModel).GroupBy(Set).Where(g=>Wanted(g.Key)))
        {
            bag.ClearItems();
            foreach(var one in set.GroupBy(d=>d.slot).Select(g=>g.First())){int at=Give(one);bag.Outfit(at);}
            foreach(var _ in Wait(1))yield return null;
            var mid=p.transform.position+Vector3.up*.82f;
            yield return new WaitForEndOfFrame();
            rows.Add(new[]{From(-20,mid,3.7f),From(-90,mid,3.7f),From(160,mid,3.7f)});names.Add($"{set.Key} ({set.GroupBy(d=>d.slot).Count()})");
            if(rows.Count==PerPage)Flush("Armour",2);
        }
        Flush("Armour",2);
    }
}
