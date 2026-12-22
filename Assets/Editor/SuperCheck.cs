using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Super-prompt section 51 (dungeon-qa): reproduction trials for the reported symptoms. Read-only on production code.
// A "SUPER FAIL" here means the reported defect (or a spec rule) was reproduced; numbers are logged as "SUPER data".
//   -executeMethod SuperCheck.Hands    left hand with one-handed weapons and an empty off hand; thumb distal bend (CombatLab)
//   -executeMethod SuperCheck.Cast     100 presses of one Press spell at several capture frame rates (CombatLab)
//   -executeMethod SuperCheck.Dark     lighting along a route from the Kista entrance to the deepest room [-superSeed N] (DungeonScene)
//   -executeMethod SuperCheck.Traps    traps per generated Kista run, seeds 1..10, days 1 and 2 (DungeonScene)
//   -executeMethod SuperCheck.Corpse   harvest from monster-only kills and from player-damaged kills (CombatLab)
//   -executeMethod SuperCheck.Expedition  section 51A two-day expedition from the camp [-superSeed N, default 11: seed 3 has one lone Scavenger since the den rules of 49.1, so no group to set the archway] (SuperCheckExpedition.cs)
//   -executeMethod SuperCheck.Grow  the ruins grow twice on every seed of a sweep [-superSeeds a,b,c] (SuperCheckGrow.cs)
// Each prints "SUPER results N checks, M failures".
[InitializeOnLoad]
public static partial class SuperCheck
{
    const string Key="Dungeon.SuperCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static float started;
    static SuperCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log("SUPER "+(pass?"PASS ":"FAIL ")+what);}
    static void Data(string what)=>Debug.Log("SUPER data "+what);
    static void Begin(string mode,string scene,string seed="11")
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetString(Key,mode);
        SessionState.SetInt("Kista.Seed",int.Parse(Arg("-superSeed",seed)));
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene(scene);
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    const string Dungeon="Assets/Scenes/DungeonScene.unity";
    public static void Hands()=>Begin("hands",CombatLabBuild.Scene);
    public static void Cast()=>Begin("cast",CombatLabBuild.Scene);
    public static void Dark()=>Begin("dark",Dungeon);
    public static void Traps()=>Begin("traps",Dungeon);
    public static void Corpse()=>Begin("corpse",CombatLabBuild.Scene);
    public static void Expedition()=>Begin("expedition","Assets/Scenes/CampScene.unity","11");
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        try
        {
            if(started==0)started=Time.realtimeSinceStartup;
            if(Time.realtimeSinceStartup-started>(mode=="expedition"?2700:1380))throw new TimeoutException("SuperCheck "+mode+" ran out of time");
            job??=mode switch{"hands"=>HandsRun(),"cast"=>CastRun(),"dark"=>DarkRun(),"traps"=>TrapsRun(),"corpse"=>CorpseRun(),"expedition"=>ExpeditionRun(),"authority"=>AuthorityRun(),"grow"=>GrowRun(),_=>null};
            if(job!=null && job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        if(mode=="expedition")try{ExpeditionEnd();}catch(Exception e){Debug.LogException(e);}
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Time.captureFramerate=0;
        Debug.Log($"SUPER results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static IEnumerable<object> Frames(int n){for(int i=0;i<n;i++)yield return null;}
    static PlayerAttack p;static CombatController c;static Inventory bag;static Health hp;
    static IEnumerable<object> FindPlayer(bool dungeon)
    {
        // Scene load and spawn take real time: a real-time timeout, not a frame count (Art/QA/FRAME_WAITS.md).
        foreach(var _ in TrialWait.RealUntil(()=>!(!(p=DungeonParty.Local<PlayerAttack>()??Object.FindAnyObjectByType<PlayerAttack>()) || dungeon && !KistaWorld.Live),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        p=DungeonParty.Local<PlayerAttack>()??Object.FindAnyObjectByType<PlayerAttack>();
        c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();
    }
    static void Put(Vector3 feet,float yaw)
    {
        var cc=p.GetComponent<CharacterController>();bool was=cc.enabled;cc.enabled=false;
        p.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,yaw,0));cc.enabled=was;Physics.SyncTransforms();
    }
    static string V(Vector3 v)=>$"({v.x:+0.000;-0.000},{v.y:+0.000;-0.000},{v.z:+0.000;-0.000})";

    // ================================================================================================================
    // (a) Left hand with one-handed weapons, nothing in the off hand; (b) thumb distal bend.
    // ================================================================================================================
    static Animator body;
    static float SegDist(Vector3 x,Vector3 a,Vector3 b){var ab=b-a;float t=Mathf.Clamp01(Vector3.Dot(x-a,ab)/Mathf.Max(1e-6f,ab.sqrMagnitude));return Vector3.Distance(x,a+ab*t);}
    static Transform B(HumanBodyBones b)=>body.GetBoneTransform(b);
    // Thumb distal (IP) joint. The palm side of each hand is taken from the fingers themselves: in the fist pose the
    // index, middle and ring fingers curl toward it (PalmCalibrate). Then, per pose:
    //   ip      the angle between the intermediate segment and the distal bone's tip direction (0 = straight)
    //   ipBind  the same angle if the distal joint kept its bind-pose relative rotation
    //   curl    how far the tip has moved toward the palm side compared with the bind-relative tip (+ = flexed toward the
    //           palm, - = bent back toward the back of the hand); the reported defect is a strongly negative value
    static readonly Vector3[] palmLocal=new Vector3[2];static readonly bool[] palmKnown=new bool[2];
    static SkinnedMeshRenderer skinCache;
    static Matrix4x4? BindOf(Transform t)
    {
        skinCache??=body.GetComponentInChildren<SkinnedMeshRenderer>();
        if(!skinCache || !t)return null;int i=Array.IndexOf(skinCache.bones,t);
        return i<0?null:skinCache.sharedMesh.bindposes[i].inverse;
    }
    static Vector3 FingerCurl(bool left)
    {
        var sum=Vector3.zero;
        foreach(var (p0,p1,p2) in left?new[]{(HumanBodyBones.LeftIndexProximal,HumanBodyBones.LeftIndexIntermediate,HumanBodyBones.LeftIndexDistal),(HumanBodyBones.LeftMiddleProximal,HumanBodyBones.LeftMiddleIntermediate,HumanBodyBones.LeftMiddleDistal),(HumanBodyBones.LeftRingProximal,HumanBodyBones.LeftRingIntermediate,HumanBodyBones.LeftRingDistal)}
                                       :new[]{(HumanBodyBones.RightIndexProximal,HumanBodyBones.RightIndexIntermediate,HumanBodyBones.RightIndexDistal),(HumanBodyBones.RightMiddleProximal,HumanBodyBones.RightMiddleIntermediate,HumanBodyBones.RightMiddleDistal),(HumanBodyBones.RightRingProximal,HumanBodyBones.RightRingIntermediate,HumanBodyBones.RightRingDistal)})
        {
            var a=B(p0);var b=B(p1);var d=B(p2);if(!a||!b||!d)continue;
            sum+=(d.position-b.position).normalized-(b.position-a.position).normalized;
        }
        return sum;
    }
    static void PalmCalibrate(bool left)
    {
        var wrist=B(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);var mid=B(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal);
        var axis=(mid.position-wrist.position).normalized;
        var curl=Vector3.ProjectOnPlane(FingerCurl(left),axis);
        var index=B(left?HumanBodyBones.LeftIndexProximal:HumanBodyBones.RightIndexProximal);var little=B(left?HumanBodyBones.LeftLittleProximal:HumanBodyBones.RightLittleProximal);
        var cross=Vector3.Cross(index.position-wrist.position,little.position-wrist.position).normalized*(left?-1:1);
        int k=left?0:1;
        palmKnown[k]=curl.magnitude>.15f;
        var n=palmKnown[k]?curl.normalized:-cross;
        palmLocal[k]=Quaternion.Inverse(wrist.rotation)*n;
        Data($"PALM {(left?"left":"right")}: finger curl magnitude {curl.magnitude:F2} ({(palmKnown[k]?"palm side taken from the curled fingers":"fingers barely curled; palm side assumed opposite the knuckle cross product")}); agreement with cross product {Vector3.Dot(n,cross):+0.00;-0.00}");
    }
    static (float ip,float ipBind,float curl,bool child) Thumb(bool left)
    {
        var wrist=B(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
        var mid=B(left?HumanBodyBones.LeftThumbIntermediate:HumanBodyBones.RightThumbIntermediate);
        var dist=B(left?HumanBodyBones.LeftThumbDistal:HumanBodyBones.RightThumbDistal);
        var bm=BindOf(mid);var bd=BindOf(dist);
        if(!wrist || !mid || !dist || bm==null || bd==null)return (float.NaN,float.NaN,float.NaN,false);
        bool child=dist.childCount>0 && BindOf(dist.GetChild(0))!=null;
        Quaternion rm=bm.Value.rotation,rd=bd.Value.rotation;Vector3 pm=bm.Value.GetColumn(3),pd=bd.Value.GetColumn(3);
        // The distal bone's own long axis, in its local frame (from its child in the bind pose, else the chain's axis).
        Vector3 axisLocal=child?Quaternion.Inverse(rd)*((Vector3)BindOf(dist.GetChild(0)).Value.GetColumn(3)-pd).normalized:Quaternion.Inverse(rd)*(pd-pm).normalized;
        var qBind=Quaternion.Inverse(rm)*rd;
        var seg=(dist.position-mid.position).normalized;
        var tipNow=(dist.rotation*axisLocal).normalized;
        var tipBind=(mid.rotation*qBind*axisLocal).normalized;
        var palm=wrist.rotation*palmLocal[left?0:1];
        return (Vector3.Angle(seg,tipNow),Vector3.Angle(seg,tipBind),Vector3.Dot(tipNow-tipBind,palm),child);
    }
    static Camera close;static RenderTexture closeRT;
    static void HandShot(string file,bool left)
    {
        Directory.CreateDirectory("Logs/SuperCheck");
        if(!close){close=new GameObject("Super hand close").AddComponent<Camera>();close.enabled=false;close.orthographic=true;close.orthographicSize=.11f;close.nearClipPlane=.3f;close.farClipPlane=1;
            close.clearFlags=CameraClearFlags.SolidColor;close.backgroundColor=new Color(.18f,.19f,.22f);closeRT=new RenderTexture(360,360,24);}
        var tex=new Texture2D(720,360,TextureFormat.RGB24,false);
        var h=B(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);var t=B(left?HumanBodyBones.LeftThumbIntermediate:HumanBodyBones.RightThumbIntermediate);
        var at=Vector3.Lerp(h.position,t.position,.6f);var me=p.transform;float s=left?-1:1;
        int col=0;
        foreach(var angle in new[]{60f*s,-120f*s})
        {
            var from=(Quaternion.Euler(0,angle,0)*me.forward+Vector3.up*.3f).normalized;
            close.transform.SetPositionAndRotation(at+from*.6f,Quaternion.LookRotation(-from));
            close.targetTexture=closeRT;close.Render();close.targetTexture=null;
            var prev=RenderTexture.active;RenderTexture.active=closeRT;tex.ReadPixels(new Rect(0,0,360,360),col*360,0);RenderTexture.active=prev;col++;
        }
        tex.Apply();File.WriteAllBytes("Logs/SuperCheck/"+file+".png",tex.EncodeToPNG());Object.Destroy(tex);
    }
    static void ViewShot(string file,Camera cam)
    {
        if(!cam)return;Directory.CreateDirectory("Logs/SuperCheck");
        var rt=new RenderTexture(640,360,24);var old=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=old;
        var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(640,360,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,640,360),0,0);tex.Apply();RenderTexture.active=prev;
        File.WriteAllBytes("Logs/SuperCheck/"+file+".png",tex.EncodeToPNG());Object.Destroy(tex);rt.Release();
    }
    static string HandReport(string label,Camera third,Camera first)
    {
        var me=p.transform;
        var hips=B(HumanBodyBones.Hips);var neck=B(HumanBodyBones.Neck)??B(HumanBodyBones.Head);
        var hl=B(HumanBodyBones.LeftHand);var hr=B(HumanBodyBones.RightHand);var sl=B(HumanBodyBones.LeftUpperArm);
        var lLocal=me.InverseTransformPoint(hl.position);var rLocal=me.InverseTransformPoint(hr.position);
        float torso=SegDist(hl.position,hips.position,neck.position);
        float reach=Vector3.Distance(hl.position,sl.position);
        var skin=body.GetComponentInChildren<SkinnedMeshRenderer>();
        string vis="";
        if(third){var vp=third.WorldToViewportPoint(hl.position);vis+=$" thirdVP {V(vp)}";}
        var fpv=first?first.transform.Find("FirstPersonViewModel"):null;
        if(fpv)
        {
            var arms=fpv.GetComponent<SkinnedMeshRenderer>();
            // The view has arms of its own: their bones hang from it under fixed names, whatever the body's are called.
            var proxy=fpv.Find("LeftHand");var proxyR=fpv.Find("RightHand");
            vis+=$" fpArms {(arms?(arms.enabled?"on":"off"):"none")}";
            if(proxy){var vp=first.WorldToViewportPoint(proxy.position);vis+=$" fpLeftVP {V(vp)}";}
            if(proxyR){var vp=first.WorldToViewportPoint(proxyR.position);vis+=$" fpRightVP {V(vp)}";}
        }
        var hold=p.GetComponent<WeaponHold>();
        string s=$"{label}: L {V(lLocal)} R {V(rLocal)} torsoGap {torso:F3} shoulderToWrist {reach:F3} Lscale {hl.lossyScale.x:F3} skin {(skin?(skin.enabled?"on":"off")+(skin.forceRenderingOff?"/forcedOff":""):"none")} hold {(hold?hold.Path+"/"+hold.Authored.ToString("F2"):"-")} hands[{CastingContext.HandsOf(c)}] phase {c.Phase}{vis}";
        return s;
    }
    static IEnumerator<object> HandsRun()
    {
        foreach(var _ in FindPlayer(false))yield return null;
        Time.captureFramerate=30;
        var me=p.transform;body=me.GetComponentInChildren<Animator>();
        hp.ConfigureState(90000,90000,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(40,1,40);
        Put(new Vector3(300,.05f,300),0);
        var view=me.GetComponent<ThirdPersonAnimationTest>();
        var cam=p.playerCamera?p.playerCamera:Camera.main;
        foreach(var _ in Wait(.5f))yield return null;
        IEnumerable<object> Strip()
        {
            foreach(var slot in new[]{GearSlot.OffHand,GearSlot.MainHand})
            {
                if(bag.Gear(slot)==null)continue;
                foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
                bag.Unequip(bag.items.FindIndex(x=>x==bag.Gear(slot)));
                foreach(var _ in Wait(.4f))yield return null;
            }
            // Test items do not pile up in the pack (weight would block the next equip).
            for(int i=bag.items.Count-1;i>=0;i--)if(!bag.items[i].equipped && bag.items[i].definition && bag.items[i].definition.category==ItemKind.Weapon)bag.Remove(i,bag.items[i].quantity);
        }
        IEnumerable<object> Hold(ItemDefinition d)
        {
            foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
            if(!bag.items.Any(x=>x.definition==d))bag.AddItem(d.Create());
            int at=bag.items.FindIndex(x=>x.definition==d);
            bool ok=at>=0 && bag.Equip(at,GearSlot.MainHand);
            if(!ok)Data($"could not equip {d.name}: in bag {at>=0}, meets strength/dexterity needs {Inventory.MeetsNeeds(d)} (needs STR {d.needStrength} DEX {d.needDexterity}), bag items {bag.items.Count}");
            for(float end=Time.time+3;Time.time<end && !(c.CanInteract && c.Weapon==d);)yield return null;
            foreach(var _ in Wait(1f))yield return null;
        }
        // Samples the left hand over a second: how much it moves (a frozen hand reads as stale), and its mean place.
        Vector3 mean=default;float wander=0,rightWander=0;
        IEnumerable<object> Sample()
        {
            var ls=new List<Vector3>();var rs=new List<Vector3>();
            foreach(var _ in TrialWait.Sample(1f,()=>{ls.Add(me.InverseTransformPoint(B(HumanBodyBones.LeftHand).position));rs.Add(me.InverseTransformPoint(B(HumanBodyBones.RightHand).position));}))yield return null;
            mean=ls.Aggregate(Vector3.zero,(a,b)=>a+b)/ls.Count;
            wander=ls.Max(x=>Vector3.Distance(x,mean));
            var rm=rs.Aggregate(Vector3.zero,(a,b)=>a+b)/rs.Count;rightWander=rs.Max(x=>Vector3.Distance(x,rm));
        }
        var all=Resources.LoadAll<ItemDefinition>("Loadout").Concat(Resources.LoadAll<ItemDefinition>("Armory")).Where(d=>d.category==ItemKind.Weapon && d.slot==GearSlot.MainHand && !d.twoHanded && d.weapon!=WeaponClass.None)
            .GroupBy(d=>d.name).Select(g=>g.First()).OrderBy(d=>d.name).ToList();
        var only=Arg("-superWeapons","");
        if(only!="")all=all.Where(d=>only.Split(',').Contains(d.name)).ToList();
        Data("one-handed weapons found: "+all.Count+" ("+string.Join(", ",all.Select(d=>d.name+(d.paired?"[pair]":"")))+")");
        // The trial covers every one-handed weapon, so its scratch character meets every strength and dexterity need
        // (points earned and allocated the game's own way, on a store of its own; restored at the end).
        string skillsWas=CharacterSkills.StorageKey;
        CharacterSkills.UseStore("Dungeon.SuperCheck.Hands");CharacterSkills.ResetCharacter();
        int needStr=Mathf.Max(0,all.Select(d=>d.needStrength).DefaultIfEmpty(0).Max()-CharacterStats.Base),needDex=Mathf.Max(0,all.Select(d=>d.needDexterity).DefaultIfEmpty(0).Max()-CharacterStats.Base);
        int spare=Mathf.Max(0,needStr+needDex-CharacterProgress.Unspent);
        if(spare>0)CharacterSkills.AwardCampaign("super-hands",spare,out _);
        var raise=new int[CharacterStats.Count];raise[(int)CharacterStats.Attribute.Strength]=needStr;raise[(int)CharacterStats.Attribute.Dexterity]=needDex;
        if(needStr+needDex>0)CharacterSkills.Allocate(raise,out _);
        var refused=all.Where(d=>!Inventory.MeetsNeeds(d)).Select(d=>d.name).ToList();
        Data($"test character: STR {CharacterStats.Base+CharacterStats.Points(CharacterStats.Attribute.Strength)} DEX {CharacterStats.Base+CharacterStats.Points(CharacterStats.Attribute.Dexterity)}; needs unmet: {(refused.Count==0?"none":string.Join(", ",refused))}");
        if(all.Count>20)all=all.Take(20).ToList();

        // Reference: bare hands, third and first person.
        foreach(var _ in Strip())yield return null;
        if(view)view.SetThirdPerson(true);
        foreach(var _ in Wait(.8f))yield return null;
        foreach(var _ in Sample())yield return null;
        var bare=mean;
        Data(HandReport("Unarmed third",cam,null)+$" wander {wander:F3}");
        var thumbs=new List<string>();
        int shot=0;
        void ThumbLine(string pose)
        {
            var l=Thumb(true);var r=Thumb(false);
            thumbs.Add($"{pose}: left IP {l.ip:F1} deg (bind-relative {l.ipBind:F1}) curl {l.curl:+0.00;-0.00}; right IP {r.ip:F1} deg (bind-relative {r.ipBind:F1}) curl {r.curl:+0.00;-0.00}; tip from {(l.child?"child bone":"chain axis")}");
            Data("THUMB "+thumbs[^1]);
            Ok(!(l.curl<-.1f),$"left thumb tip is not bent back toward the back of the hand, {pose} (curl {l.curl:+0.00;-0.00}, IP {l.ip:F1} deg)");
            Ok(!(r.curl<-.1f),$"right thumb tip is not bent back toward the back of the hand, {pose} (curl {r.curl:+0.00;-0.00}, IP {r.ip:F1} deg)");
            string f=$"Thumb{shot++:00}-"+new string(pose.Where(char.IsLetterOrDigit).ToArray());
            HandShot(f+"-R",false);HandShot(f+"-L",true);
            Data($"close-ups: <mirror>/Logs/SuperCheck/{f}-R.png and -L.png");
        }
        // The fist first: it calibrates which side of each hand the palm is.
        c.SetGuardInput(true);foreach(var _ in Wait(.9f))yield return null;
        PalmCalibrate(true);PalmCalibrate(false);
        ThumbLine("fist (unarmed guard)");
        c.SetGuardInput(false);foreach(var _ in Wait(.8f))yield return null;
        ThumbLine("open (unarmed idle)");

        var greatsword=Resources.Load<ItemDefinition>("Loadout/Greatsword");
        foreach(var d in all)
        {
            // Fresh: from bare hands.
            foreach(var _ in Strip())yield return null;
            foreach(var _ in Hold(d))yield return null;
            if(c.Weapon!=d){Ok(false,$"{d.name}: could not be equipped for the test");continue;}
            if(view)view.SetThirdPerson(true);
            foreach(var _ in Wait(.6f))yield return null;
            foreach(var _ in Sample())yield return null;
            var fresh=mean;float freshWander=wander,freshRight=rightWander;
            var hl=B(HumanBodyBones.LeftHand);
            float torso=SegDist(hl.position,B(HumanBodyBones.Hips).position,(B(HumanBodyBones.Neck)??B(HumanBodyBones.Head)).position);
            Data(HandReport($"{d.name} third rest",cam,null)+$" wander {freshWander:F3} rightWander {freshRight:F3} vsBare {Vector3.Distance(fresh,bare):F3}");
            ViewShot($"Hands-{d.name}-third",cam);HandShot($"Hands-{d.name}-leftclose",true);
            var occ=CastingContext.HandsOf(c);
            Ok(occ.offFree,$"{d.name}: HandsOf reports the off hand free ({occ})");
            Ok(torso>.12f,$"{d.name}: third person, the free left hand is clear of the torso (gap {torso:F3} m)");
            Ok(freshWander>.002f || freshRight<.002f,$"{d.name}: the free left hand is not frozen while the body breathes (left moves {freshWander*100:F1} cm, right {freshRight*100:F1} cm in 1 s)");
            if(d.name=="Wayfarer" || all.IndexOf(d)==0)ThumbLine($"{d.name} grip, rest");
            c.SetGuardInput(true);foreach(var _ in Wait(.9f))yield return null;
            Data(HandReport($"{d.name} third guard",cam,null));
            if(d.name=="Wayfarer" || all.IndexOf(d)==0)ThumbLine($"{d.name} grip, guard");
            c.SetGuardInput(false);foreach(var _ in Wait(.5f))yield return null;
            // First person.
            if(view)view.SetThirdPerson(false);
            foreach(var _ in Wait(.8f))yield return null;
            var fcam=Camera.main?Camera.main:cam;
            Data(HandReport($"{d.name} first rest",null,fcam));
            ViewShot($"Hands-{d.name}-first",fcam);
            var fpv=fcam.transform.Find("FirstPersonViewModel");
            var lp=fpv?fpv.Find("LeftHand"):null;
            var rp=fpv?fpv.Find("RightHand"):null;
            Ok(lp && rp && rp.position!=fcam.transform.position,$"{d.name}: the first-person view has both hands");
            if(lp && rp)
            {
                var lv=fcam.WorldToViewportPoint(lp.position);var rv=fcam.WorldToViewportPoint(rp.position);
                bool lIn=lv.z>0 && lv.x>0 && lv.x<1 && lv.y>0 && lv.y<1,rIn=rv.z>0 && rv.x>0 && rv.x<1 && rv.y>0 && rv.y<1;
                Data($"{d.name} first person, level gaze: right wrist in view {rIn}, left wrist in view {lIn}");
            }
            else Data($"{d.name}: no first-person view model proxies found");
            // A light strike, first person: is the left hand doing anything?
            if(c.Request(false))
            {
                var seen=new List<Vector3>();
                foreach(var _ in TrialWait.Sample(4f/3f,()=>{if(lp)seen.Add(fcam.WorldToViewportPoint(lp.position));},()=>c.Attack!=null))yield return null;
                if(seen.Count>0)Data($"{d.name} first person light strike: left wrist in view on {seen.Count(v=>v.z>0 && v.x>0 && v.x<1 && v.y>0 && v.y<1)} of {seen.Count} frames");
            }
            c.Release();
            foreach(var _ in Wait(.8f))yield return null;
            // Stale: from a two-handed weapon straight to this one.
            if(greatsword && d!=greatsword)
            {
                foreach(var _ in Strip())yield return null;
                foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
                if(!bag.items.Any(x=>x.definition==greatsword))bag.AddItem(greatsword.Create());
                bag.Equip(bag.items.FindIndex(x=>x.definition==greatsword),GearSlot.MainHand);
                foreach(var _ in Wait(1.2f))yield return null;
                foreach(var _ in Hold(d))yield return null;
                if(view)view.SetThirdPerson(true);
                foreach(var _ in Wait(.6f))yield return null;
                foreach(var _ in Sample())yield return null;
                float drift=Vector3.Distance(mean,fresh);
                Data(HandReport($"{d.name} third rest after Greatsword",cam,null)+$" vsFresh {drift:F3}");
                Ok(drift<.05f,$"{d.name}: after a two-handed weapon the left hand returns to the same free pose (differs by {drift*100:F1} cm)");
            }
        }
        // Thumbs on the right hand with a dagger, a staff (a thin and a thick haft) when present.
        foreach(var n in new[]{"Dagger","Staff","Ward"})
        {
            var d=Resources.Load<ItemDefinition>("Loadout/"+n);if(!d)continue;
            foreach(var _ in Strip())yield return null;
            foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
            if(!bag.items.Any(x=>x.definition==d))bag.AddItem(d.Create());
            bool ok=bag.Equip(bag.items.FindIndex(x=>x.definition==d),d.slot==GearSlot.OffHand?GearSlot.OffHand:GearSlot.MainHand);
            if(view)view.SetThirdPerson(true);
            foreach(var _ in Wait(1.4f))yield return null;
            if(ok)ThumbLine($"{n} held");
        }
        if(view)view.SetThirdPerson(false);
        CharacterSkills.ResetCharacter();CharacterSkills.UseStore(skillsWas);
    }

    // ================================================================================================================
    // (c) Cast reliability: N presses of one Press spell, cooldown respected, mana refilled.
    // ================================================================================================================
    static IEnumerator<object> CastRun()
    {
        foreach(var _ in FindPlayer(false))yield return null;
        CharacterSkills.StorageKey="Dungeon.SuperCheck.Skills";
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        StartingArmory.Enabled=false;
        var caster=p.GetComponent<AbilityCaster>();
        hp.ConfigureState(90000,90000,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        Put(new Vector3(0,.14f,-10),0);
        var look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        void Face(Vector3 at){var d=at-look.position;float flat=new Vector2(d.x,d.z).magnitude;look.localRotation=Quaternion.Euler(Mathf.Atan2(-d.y,flat)*Mathf.Rad2Deg,0,0);}
        string spellId=Arg("-superSpell","arcane_bolt");
        bool learnt=CharacterSkills.Learn(spellId,out var said);
        bool slotted=CharacterSkills.Equip(0,spellId,out var said2);
        var a=AbilityLibrary.Get(spellId);
        Ok(a!=null && CharacterSkills.Knows(spellId) && CharacterSkills.Slot(0)==spellId,$"{spellId} learnt ({learnt}: {said}) and slotted ({slotted}: {said2})");
        if(a==null)yield break;
        Data($"{spellId}: castTime {a.castTime:F2} s, recovery {a.recovery:F2}, cooldown {AbilityMastery.Cooldown(a):F2} s, cost {caster.Cost(a):F1} {a.resource}, targeting {a.targeting}, requirement {a.requirement}");
        var mob=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,new Vector3(0,0,-5),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        yield return null;yield return null;
        mob.enabled=false;
        mob.Life.ConfigureState(9000000,9000000,false);
        Face(mob.Center);yield return null;
        var counted=new HashSet<int>();
        int Spawned(){int n=0;foreach(var e in Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None))if(e.GetComponent<TrailRenderer>() && counted.Add(e.GetInstanceID()))n++;return n;}
        Spawned();
        int presses=int.Parse(Arg("-superPresses","100"));
        foreach(var (rate,early) in new[]{(30,0f),(60,0f),(120,0f),(144,0f),(30,.15f),(60,.15f)})
        {
            Time.captureFramerate=rate;
            caster.ResetCooldowns();
            foreach(var _ in Wait(1))yield return null;
            int requested=0,accepted=0,committed=0,spawned=0,debited=0,interrupted=0,hits=0,doubles=0;
            var reasons=new Dictionary<string,int>();var diag=new List<string>();
            for(int n=0;n<presses;n++)
            {
                // Wait for readiness: idle, cooldown (or within 'early' seconds of it), enough mana.
                for(int i=0;i<rate*6;i++)
                {
                    combat_refill();
                    if(caster.Pending==null && caster.Cooldown(a)<=early && (early>0 || caster.Unusable(a)==null))break;
                    yield return null;
                }
                Face(mob.Center);
                combat_refill();
                float before=c.Mana;int casts=caster.Casts;int life=mob.Life.CurrentHealth;Spawned();
                requested++;
                bool ok=caster.TryCast(0);   // exactly what AbilityCaster.Update does on a key-down frame
                if(!ok){reasons[caster.LastResult??"?"]=reasons.GetValueOrDefault(caster.LastResult??"?")+1;yield return null;continue;}
                accepted++;
                // Section 17 bills at commitment, not on the press frame: track the lowest mana through the cast and compare once.
                float lowest=c.Mana;
                int got=0;float pressAt=Time.time;int pressFrame=Time.frameCount;bool lost=false;
                for(float end=Time.time+a.castTime+1.5f;Time.time<end;)
                {
                    if(!lost && caster.Pending!=null && !c.Casting)
                    {
                        lost=true;
                        if(diag.Count<6)diag.Add($"press at {pressAt:F4}: combat cast state gone after {Time.time-pressAt:F4} s ({Time.frameCount-pressFrame} frames) while the ability still waited to release at +{a.castTime:F2} s; phase {c.Phase}");
                    }
                    lowest=Mathf.Min(lowest,c.Mana);
                    got+=Spawned();
                    if(caster.Casts>casts && got>0 && mob.Life.CurrentHealth<life)break;
                    if(caster.LastResult=="Cast interrupted")break;
                    yield return null;
                }
                lowest=Mathf.Min(lowest,c.Mana);
                float paid=before-lowest;
                if(Mathf.Abs(paid-caster.Cost(a))<.6f)debited++;else if(paid>caster.Cost(a)+.6f)doubles++;
                if(caster.LastResult=="Cast interrupted")interrupted++;
                if(caster.Casts>casts)committed++;
                if(caster.Casts>casts+1)doubles++;
                if(got>0)spawned++;
                if(got>1)doubles++;
                if(mob.Life.CurrentHealth<life)hits++;
            }
            string tag=early>0?$"{rate} fps, pressed up to {early*1000:F0} ms before the cooldown ends":$"{rate} fps, pressed when ready";
            Data($"CAST {tag}: requested {requested} accepted {accepted} committed {committed} spawned {spawned} hit {hits} mana debited once {debited} interrupted {interrupted} duplicates {doubles}; refusals [{string.Join(", ",reasons.Select(kv=>kv.Key+" x"+kv.Value))}]");
            foreach(var line in diag)Data($"CAST {tag}: {line}");
            if(early==0)Ok(accepted==requested && committed==accepted && spawned==accepted && debited==accepted && doubles==0,$"{tag}: every press casts once ({accepted}/{requested} accepted, {committed} committed, {spawned} spawned, {debited} billed once, {doubles} duplicates)");
            else Ok(accepted+0>=requested*.95f,$"{tag}: a press inside a 150 ms buffer window is not dropped ({accepted}/{requested} accepted; spec 17 asks for a 120-200 ms buffer)");
        }
        Time.captureFramerate=30;
        void combat_refill(){if(c.Mana<c.MaxMana)c.RestoreMana(c.MaxMana);}
        CharacterSkills.ResetCharacter();
    }

    // ================================================================================================================
    // (d) Darkness along a route from the entrance into the deepest room.
    // ================================================================================================================
    static float Lum(Color x)=>x.r*.2126f+x.g*.7152f+x.b*.0722f;
    static RenderTexture small;static Texture2D smallTex;
    static float Seen(Camera cam)
    {
        if(!cam)return -1;
        small??=new RenderTexture(160,90,24,RenderTextureFormat.ARGB32);smallTex??=new Texture2D(160,90,TextureFormat.RGB24,false);
        // Rendered with every point and spot light off: the light of the place (ambient, key, fog, reflections, exposure,
        // grading). A fire a step away lights a door frame that legitimately leaves the view as it is walked past.
        var off=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.enabled && l.type!=LightType.Directional).ToArray();
        foreach(var l in off)l.enabled=false;
        var old=cam.targetTexture;cam.targetTexture=small;cam.Render();cam.targetTexture=old;
        foreach(var l in off)l.enabled=true;
        var prev=RenderTexture.active;RenderTexture.active=small;smallTex.ReadPixels(new Rect(0,0,160,90),0,0);smallTex.Apply();RenderTexture.active=prev;
        // The light of the place, not of one flame: the brightest tenth of the view (a brazier filling a corner as it is
        // walked past) is left out; a change of the place's light moves the whole view and still counts.
        var px=smallTex.GetPixels();var v=new float[px.Length];for(int i=0;i<px.Length;i++)v[i]=px[i].r*.3f+px[i].g*.59f+px[i].b*.11f;
        System.Array.Sort(v);float s=0;int keep=(int)(v.Length*.9f);for(int i=0;i<keep;i++)s+=v[i];return s/keep;
    }
    static IEnumerator<object> DarkRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;
        hp.ConfigureState(90000,90000,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var w=KistaWorld.Live;var plan=w.plan;var rooms=w.Rooms;
        int seed=SessionState.GetInt("Kista.Seed",11);
        Data($"Kista seed {seed}: {plan.rooms.Count} rooms, boss room {plan.boss}, Brightness {GameSettings.Brightness:F2}, Darkness factor {WorldMood.Darkness:F3}");
        // The deepest reachable room by band, then by path length.
        var start=rooms[0].position+Vector3.up*.1f;
        UnityEngine.AI.NavMesh.SamplePosition(start,out var sh,4,UnityEngine.AI.NavMesh.AllAreas);start=sh.position;
        UnityEngine.AI.NavMeshPath best=null;int target=-1;float bestScore=-1;
        for(int i=1;i<rooms.Length && i<plan.rooms.Count;i++)
        {
            if(!rooms[i])continue;
            var path=new UnityEngine.AI.NavMeshPath();
            if(!UnityEngine.AI.NavMesh.SamplePosition(rooms[i].position,out var h,4,UnityEngine.AI.NavMesh.AllAreas))continue;
            if(!UnityEngine.AI.NavMesh.CalculatePath(start,h.position,UnityEngine.AI.NavMesh.AllAreas,path) || path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)continue;
            float len=0;for(int k=1;k<path.corners.Length;k++)len+=Vector3.Distance(path.corners[k-1],path.corners[k]);
            float score=plan.rooms[i].band*1000+len;
            if(score>bestScore){bestScore=score;best=path;target=i;}
        }
        Ok(best!=null,$"a complete path from the entrance to the deepest room (room {target}, band {(target>=0?plan.rooms[target].band:-1)})");
        if(best==null)yield break;
        var corners=best.corners;
        float total=0;for(int k=1;k<corners.Length;k++)total+=Vector3.Distance(corners[k-1],corners[k]);
        Data($"route: {corners.Length} corners, {total:F1} m, rooms on it: "+string.Join(" ",plan.rooms.Select((r,i)=>(r,i)).Where(x=>x.i<rooms.Length && rooms[x.i] && corners.Any(q=>w.MoodAt(q)!="" && Vector3.Distance(q,rooms[x.i].position)<Mathf.Max(x.r.width,x.r.length)*.6f)).Select(x=>$"{x.i}(band {x.r.band})")));
        var cam=Camera.main;
        var mood=WorldMood.Live;
        Vector3 At(float d)
        {
            for(int k=1;k<corners.Length;k++){float seg=Vector3.Distance(corners[k-1],corners[k]);if(d<=seg)return Vector3.Lerp(corners[k-1],corners[k],seg<1e-4f?0:d/seg);d-=seg;}
            return corners[^1];
        }
        var cc=p.GetComponent<CharacterController>();
        var csv=new StringBuilder("pass,metre,place,outside,ambSky,ambEq,fogDensity,fogLum,keyIntensity,reflection,nearLight,nearRange,nearIntensity,seen\n");
        var lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach(var (name,speed,back) in new[]{("walk",1.6f,false),("sprint",6f,true)})
        {
            WorldMood.BlendSeconds=2.2f;
            float d0=back?total:0;
            Put(At(d0),0);cc.enabled=false;
            foreach(var _ in Wait(4))yield return null;
            float prevAmb=-1,prevSeen=-1,lastMetre=-1;string prevPlace=mood.Place;
            int steps=0,jumps=0,seenDrops=0;float maxFrameAmb=0;string worst="";
            float travelled=0;
            while(travelled<total)
            {
                travelled=Mathf.Min(total,travelled+speed/30f);
                float d=back?total-travelled:travelled;
                // The eye stands on the floor under the path (its straight lines cut under stair treads and through tombs).
                var pos=At(d);var ahead=At(back?d-1:d+1)-pos;ahead.y=0;
                foreach(var fh in Physics.RaycastAll(pos+Vector3.up*1.2f,Vector3.down,3.5f,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
                    if(!fh.collider.transform.IsChildOf(p.transform)){pos=fh.point;break;}
                p.transform.SetPositionAndRotation(pos,ahead.sqrMagnitude>1e-4f?Quaternion.LookRotation(ahead):p.transform.rotation);
                yield return null;
                float amb=Lum(RenderSettings.ambientSkyColor);
                if(prevAmb>=0)
                {
                    float jump=Mathf.Abs(amb-prevAmb);
                    if(jump>maxFrameAmb){maxFrameAmb=jump;worst=$"{prevPlace}->{mood.Place} at {d:F1} m ({prevAmb:F4} -> {amb:F4} in one frame)";}
                    if(jump>Mathf.Max(prevAmb,amb)*.25f && jump>.002f){jumps++;Data($"DARK {name}: one-frame ambient step at {d:F1} m, {prevPlace}->{mood.Place}: sky {prevAmb:F4} -> {amb:F4}, fog density {RenderSettings.fogDensity:F4}, reflection {RenderSettings.reflectionIntensity:F2}");}
                }
                if(mood.Place!=prevPlace)Data($"DARK {name}: place {prevPlace} -> {mood.Place} at {d:F1} m");
                prevAmb=amb;prevPlace=mood.Place;
                float metre=Mathf.Floor(d*2)/2;
                if(metre!=lastMetre)
                {
                    lastMetre=metre;steps++;
                    Light near=null;float nd=float.MaxValue;
                    foreach(var l in lights){if(!l || !l.enabled || l.type==LightType.Directional || l.name=="NearSight")continue;float x=Vector3.Distance(l.transform.position,pos);if(x<nd){nd=x;near=l;}}
                    bool inStone=Physics.OverlapSphere(cam.transform.position,.25f,~0,QueryTriggerInteraction.Ignore).Any(x=>!x.transform.IsChildOf(p.transform));
                    if(inStone)prevSeen=-1;
                    float seen=Mathf.Approximately(metre%1,0) && !inStone?Seen(cam):-1;
                    // Counted: a fall over 40% and over 0.03 of luminance (8 of 255 levels; the reported defect was 0.084). Smaller falls in
                    // the near-black of the deep are listed, not counted.
                    if(seen>=0 && prevSeen>0 && seen<prevSeen*.6f && prevSeen-seen>.01f){bool big=prevSeen-seen>.03f;if(big)seenDrops++;Data($"DARK {name}: rendered brightness falls {prevSeen:F3} -> {seen:F3} within 1 m at {d:F1} m ({mood.Place}){(big?"":" (under 0.03, not counted)")}");}
                    if(seen>=0)prevSeen=seen;
                    csv.Append($"{name},{d:F1},{mood.Place},{WorldMood.OpenSky(mood.Place)},{amb:F4},{Lum(RenderSettings.ambientEquatorColor):F4},{RenderSettings.fogDensity:F4},{Lum(RenderSettings.fogColor):F4},{(RenderSettings.sun?RenderSettings.sun.intensity:0):F3},{RenderSettings.reflectionIntensity:F2},{(near?nd:-1):F1},{(near?near.range:0):F1},{(near?near.intensity:0):F2},{seen:F3}\n");
                }
            }
            Data($"DARK {name} at {speed} m/s over {total:F1} m: {jumps} one-frame ambient steps over 25%, {seenDrops} rendered-brightness drops over 40% within 1 m; largest one-frame ambient change {maxFrameAmb:F4} ({worst})");
            Ok(jumps==0,$"{name}: no one-frame ambient step change along the route ({jumps} found; largest {worst})");
            Ok(seenDrops==0,$"{name}: no sudden rendered darkening within a metre ({seenDrops} found)");
        }
        cc.enabled=true;
        Directory.CreateDirectory("Logs/SuperCheck");
        File.WriteAllText($"Logs/SuperCheck/Dark-seed{seed}.csv",csv.ToString());
        Data($"per-half-metre table written to <mirror>/Logs/SuperCheck/Dark-seed{seed}.csv ({steps_total(csv)} rows)");
        static int steps_total(StringBuilder s){int n=0;for(int i=0;i<s.Length;i++)if(s[i]=='\n')n++;return n-1;}
    }

    // ================================================================================================================
    // (e) Traps in generated Kista runs.
    // ================================================================================================================
    static IEnumerator<object> TrapsRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;
        hp.ConfigureState(90000,90000,false);
        var trapType=typeof(DungeonTrap).GetField("trapType",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        int totalWire=0,totalSpike=0,totalPit=0,runs=0;
        for(int seed=1;seed<=10;seed++)
        {
            SessionState.SetInt("Kista.Seed",seed);
            DungeonGenerationDirector.RegenerateDungeon();
            foreach(var _ in Frames(20))yield return null;
            var w=KistaWorld.Live;
            for(int day=1;day<=2;day++)
            {
                if(day>1){w.Grow();foreach(var _ in Frames(20))yield return null;}
                var traps=Object.FindObjectsByType<DungeonTrap>(FindObjectsInactive.Include,FindObjectsSortMode.None);
                // Section 39 traps are TrapMechanism components (Tripwire, SpikePit); the old DungeonTrap types are counted too.
                int wire=traps.Count(t=>trapType.GetValue(t).ToString()=="Tripwire")+Object.FindObjectsByType<Tripwire>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length,spike=traps.Count(t=>trapType.GetValue(t).ToString()=="Spike"),pit=traps.Count(t=>trapType.GetValue(t).ToString()=="Pit")+Object.FindObjectsByType<SpikePit>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
                int runes=Object.FindObjectsByType<RuneTrap>(FindObjectsSortMode.None).Length,blades=Object.FindObjectsByType<SwingBlade>(FindObjectsSortMode.None).Length,plates=Object.FindObjectsByType<PressurePlate>(FindObjectsSortMode.None).Length;
                int named=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t=>t.name.IndexOf("tripwire",StringComparison.OrdinalIgnoreCase)>=0 || t.name.IndexOf("spike",StringComparison.OrdinalIgnoreCase)>=0 || t.name.IndexOf("falsefloor",StringComparison.OrdinalIgnoreCase)>=0);
                Data($"TRAPS seed {seed} day {day}: {(w?w.plan.rooms.Count:0)} rooms; tripwires {wire}, spike floors {spike}, pits {pit}; rune traps {runes}, swing blades {blades}, pressure plates {plates}; objects named tripwire/spike/falsefloor {named}");
                if(day==1){totalWire+=wire;totalSpike+=spike;totalPit+=pit;runs++;}
            }
        }
        Data($"TRAPS over {runs} seeds (day 1): tripwires {totalWire}, spike floors {totalSpike}, pits {totalPit}");
        Ok(totalWire>0,$"generated Kista runs contain tripwires ({totalWire} over {runs} seeds)");
        Ok(totalSpike+totalPit>0,$"generated Kista runs contain concealed spike floors or pits ({totalSpike+totalPit} over {runs} seeds)");
    }

    // ================================================================================================================
    // (f) Corpse rule: harvest from a monster killed only by another monster, and from one the player damaged first.
    // ================================================================================================================
    static IEnumerator<object> CorpseRun()
    {
        foreach(var _ in FindPlayer(false))yield return null;
        Time.captureFramerate=30;
        hp.ConfigureState(900,900,false);
        SenseTuning.Live.hearing=false;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var arena=new Vector3(0,.12f,-16);
        var harvested=new List<string>();
        Carvable.CarvedOne+=(cv,def,got)=>harvested.Add($"{def.name}: {string.Join(", ",got.Select(g=>g.itemName+" x"+g.quantity))}");
        MonsterBrain Spawn(string tribe,Vector3 at)=>Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/"+tribe).prefab,at,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        foreach(var playerFirst in new[]{false,true})
        {
            string label=playerFirst?"player hurt it, a Brute killed it":"a Brute killed an untouched Scavenger";
            Put(arena,0);
            var screen=GameObject.CreatePrimitive(PrimitiveType.Cube);screen.transform.position=arena+Vector3.forward*1.2f+Vector3.up*1.5f;screen.transform.localScale=new Vector3(40,3,.2f);
            Physics.SyncTransforms();
            UnityEngine.Random.InitState(11);
            var den=arena+Vector3.forward*14;
            var brute=Spawn("Brute",den);
            var scav=Spawn("Scavenger",den+new Vector3(2,0,-5));
            scav.transform.rotation=Quaternion.identity;
            yield return null;yield return null;
            scav.Life.ConfigureState(24,24,false);
            int playerDamage=0;
            if(playerFirst)
            {
                int before=scav.Life.CurrentHealth;
                scav.Life.ReceiveHit(new CombatImpact(p.transform,scav.Center,"Test","Box",3,0,0));
                yield return null;
                playerDamage=before-scav.Life.CurrentHealth;
            }
            bool byFight=true;
            for(float until=Time.time+30;Time.time<until && !scav.Life.IsDead;)yield return null;
            if(!scav.Life.IsDead)
            {
                byFight=false;
                scav.Life.ReceiveHit(new CombatImpact(brute.transform,scav.Center,"Test","Box",scav.Life.CurrentHealth+5,0,0));
            }
            foreach(var _ in Wait(3.2f))yield return null;
            Data($"CORPSE {label}: player damage {playerDamage}, killed by {(byFight?"the Brute's own strikes":"a Brute-sourced test hit (the fight did not finish in 30 s)")}, dead {scav.Life.IsDead}");
            var body=scav?scav.GetComponent<Carvable>():null;
            bool can=body && body.CanCarve;
            brute.gameObject.SetActive(false);
            Object.Destroy(screen);
            yield return null;
            // Carve through the real interaction: stand beside it and hold until done.
            int loot=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Length;harvested.Clear();
            bool began=false;
            if(body)
            {
                var to=scav.transform.position-scav.transform.forward*1.1f;to.y=arena.y;
                var face=scav.transform.position-to;face.y=0;
                Put(to,Quaternion.LookRotation(face).eulerAngles.y);
                foreach(var _ in Wait(.4f))yield return null;
                began=body.Begin(p);
                for(float until=Time.time+scav.data.carveSeconds+1.5f;Time.time<until && body && body.CanCarve;)yield return null;
            }
            foreach(var _ in Wait(.3f))yield return null;
            int gained=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Length-loot;
            Data($"CORPSE {label}: CanCarve {can}, carve began {began}, items dropped {gained}; harvest: {(harvested.Count>0?string.Join(" | ",harvested):"none")}");
            if(playerFirst)Ok(can && gained>0,$"{label}: eligible and harvested (CanCarve {can}, {gained} items)");
            else Ok(!can && gained==0,$"{label}: section 37 says ineligible; CanCarve {can}, {gained} items harvested");
            if(scav)Object.Destroy(scav.gameObject);
            Object.Destroy(brute.gameObject);
            foreach(var _ in Wait(.5f))yield return null;
        }
    }
}
