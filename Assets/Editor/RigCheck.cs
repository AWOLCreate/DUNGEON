using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Super-prompt sections 2-6 (dungeon-rig): measures the player's body in the combat lab.
//   -executeMethod RigCheck.Run      everything; RigCheck.Hands / Lean / View / Energy run one part
// Prints "RIG PASS/FAIL ..." lines, "RIG note ..." measurements and "RIG results N checks, M failures".
// Photographs go to Logs/Combat/Rig/*.png, per-frame camera logs to Logs/Combat/Rig/*.csv.
//   Hands   which hand is free (CastingContext.HandsOf), how closed each hand is, each thumb joint as a hinge
//   Lean    the torso line (hips to neck) against the spec table, settling, rate, 30 against 120 frames a second
//   View    camera pitch, yaw, roll and reticle under fixed look input through a cast, sprint turn, heavy hit, execution
//   Energy  how far the body sinks, turns and drives in light and heavy blows and in a cast
[InitializeOnLoad]
public static partial class RigCheck
{
    const string Key="Dungeon.RigCheck",Out="Logs/Combat/Rig/";
    static IEnumerator job;
    static int checks,fails;
    static PlayerAttack p;static CombatController c;static Inventory bag;static Health hp;static StarterAssetsInputs pad;
    static FirstPersonController legs;static CharacterController shell;static Animator anim;static Transform visual;
    static readonly Dictionary<string,Transform> bone=new();
    static RigCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    public static void Run()=>Begin("hands lean view energy more two props nine gait feet");
    public static void More()=>Begin("more");
    public static void Clips()=>Begin("clips");
    public static void Two()=>Begin("two");
    public static void Feet()=>Begin("feet");
    public static void Props()=>Begin("props");
    public static void Stride()=>Begin("gait");
    public static void Late()=>Begin("clips two feet");
    public static void Hands()=>Begin("hands");
    public static void Lean()=>Begin("lean");
    public static void View()=>Begin("view");
    public static void Energy()=>Begin("energy");
    public static void Nine()=>Begin("nine");
    public static void Eye()=>Begin("eye");   // the first-person arms alone
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        Directory.CreateDirectory(Out);
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass)fails++;Debug.Log((pass?"RIG PASS ":"RIG FAIL ")+what);}
    static void Note(string what)=>Debug.Log("RIG note "+what);
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play(SessionState.GetString(Key,""));if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetString(Key,"");
        EditorApplication.update-=Tick;
        Time.captureFramerate=0;
        Debug.Log($"RIG results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Frames(int n){for(int i=0;i<n;i++)yield return null;}
    static IEnumerable Seconds(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static Transform B(string name)=>bone.TryGetValue(name,out var t)?t:null;

    // ---- setup -------------------------------------------------------------------------------------------------
    static Vector3 arena;
    static Dictionary<Transform,(float length,Vector3 scale)> build;
    static IEnumerator Play(string mode)
    {
        while(!(p=Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        foreach(var _ in Frames(40))yield return null;
        c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();
        pad=p.GetComponent<StarterAssetsInputs>();legs=p.GetComponent<FirstPersonController>();shell=p.GetComponent<CharacterController>();
        visual=p.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");anim=visual.GetComponent<Animator>();
        foreach(var t in visual.GetComponentsInChildren<Transform>())bone.TryAdd(t.name,t);
        foreach(var m in MonsterBrain.Living.ToArray())if(m)m.gameObject.SetActive(false);
        foreach(var s in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        Time.captureFramerate=60;
        bag.bonusMaxWeight+=500;
        hp.ConfigureState(5000,5000,false);
        // An empty floor of its own, well away from the lab's props, on the layer the lab's floor is on.
        int layer=Physics.Raycast(p.transform.position+Vector3.up,Vector3.down,out var under,5,~0,QueryTriggerInteraction.Ignore)?under.collider.gameObject.layer:0;
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Rig floor";floor.layer=layer;
        floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(120,1,120);
        Physics.SyncTransforms();
        arena=new Vector3(300,.05f,300);
        Place();
        foreach(var _ in Frames(20))yield return null;
        Facts();
        build=Build();
        if(mode.Contains("hands")){var run=HandsRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("lean")){var run=LeanRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("view")){var run=ViewRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("energy")){var run=EnergyRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("more")){var run=MoreRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("clips")){var run=ClipsRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("two")){var run=TwoRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("props")){var run=PropsRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("nine")){var run=NineRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("eye")){NineSetup();var run=EyeRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("gait")){var run=GaitRun();while(run.MoveNext())yield return null;}
        if(mode.Contains("feet")){var run=FeetRun();while(run.MoveNext())yield return null;}
        Intact("at the end of the run");
    }
    // Section 2: what kind of rig this is, and that no test or layer ever changed a bone's length or scale.
    static void Facts()
    {
        var a=anim.avatar;
        Ok(anim.isHuman && a && a.isValid && a.isHuman,$"the body is a valid Humanoid avatar ({(a?a.name:"none")}), root motion {(anim.applyRootMotion?"on":"off")}, update {anim.updateMode}, culling {anim.cullingMode}");
        var d=a.humanDescription;
        int custom=d.human.Count(h=>!h.limit.useDefaultValues);
        Note($"avatar: {d.human.Length} mapped bones, {d.skeleton.Length} skeleton entries, {custom} with custom muscle limits; arm stretch {d.armStretch:F3} leg stretch {d.legStretch:F3} twist upper {d.upperArmTwist:F2} lower {d.lowerArmTwist:F2} translation DoF {d.hasTranslationDoF}");
        foreach(var h in d.human.Where(h=>h.humanName.Contains("Thumb")))
            Note($"avatar thumb {h.humanName} -> {h.boneName} default limits {h.limit.useDefaultValues} min {h.limit.min} max {h.limit.max}");
        var skin=anim.GetComponentInChildren<SkinnedMeshRenderer>();
        Note($"skin {skin.name}: {skin.bones.Length} bones, quality {skin.quality}, root bone {(skin.rootBone?skin.rootBone.name:"-")}");
        foreach(var n in new[]{"Hips","Spine","Chest","LeftHand","LeftThumb1","LeftThumb2","LeftThumb3","RightThumb3"})
        {
            var t=B(n);if(!t)continue;
            var child=t.childCount>0?t.GetChild(0):null;
            Note($"axes {n}: right {V(visual.InverseTransformDirection(t.right))} up {V(visual.InverseTransformDirection(t.up))} forward {V(visual.InverseTransformDirection(t.forward))} local scale {V(t.localScale)} first child {(child?child.name+" at "+V(child.localPosition):"-")}");
        }
    }
    static string V(Vector3 v)=>$"({v.x:0.000},{v.y:0.000},{v.z:0.000})";
    static Dictionary<Transform,(float,Vector3)> Build()
    {
        var all=new Dictionary<Transform,(float,Vector3)>();
        var skin=anim.GetComponentInChildren<SkinnedMeshRenderer>();
        foreach(var t in skin.bones)if(t && t.parent)all[t]=(t.localPosition.magnitude,t.localScale);
        return all;
    }
    static void Intact(string when)
    {
        float worst=0,scale=0;string which="";
        foreach(var (t,(length,size)) in build)
        {
            if(!t || t.name=="Hips")continue;   // the pelvis is carried by the gait
            float d=Mathf.Abs(t.localPosition.magnitude-length);
            if(d>worst){worst=d;which=t.name;}
            scale=Mathf.Max(scale,(t.localScale-size).magnitude);
        }
        Ok(worst<1e-5f && scale<1e-5f,$"no bone was stretched or scaled {when} (largest length change {worst*1000:F4} mm{(which!=""?" at "+which:"")}, scale change {scale:F6})");
    }

    // ---- hands -------------------------------------------------------------------------------------------------
    static string[] names;
    static Dictionary<string,Quaternion[]> shapes;
    static DungeonGait.HandJoints joints;
    static Transform[] jointBones;
    static readonly Dictionary<string,Vector3> hinge=new();
    static void HandSetup()
    {
        if(names!=null)return;
        names=DungeonGait.PoseNames;
        shapes=new();
        foreach(var (clip,frame,rot) in DungeonGait.AllPoses())if(frame==0 && clip.StartsWith("Hand_"))shapes[clip]=rot;
        jointBones=names.Select(B).ToArray();
        joints=new DungeonGait.HandJoints(names,jointBones,anim.GetComponentInChildren<SkinnedMeshRenderer>());
        // Each thumb joint's hinge, in the bone's own frame: the axis the first authored hand shapes (the imported
        // hand's own bends) close it about, measured from the open hand.
        foreach(var side in new[]{"Left","Right"})
            for(int j=1;j<=3;j++)
            {
                string n=side+"Thumb"+j;int i=Array.IndexOf(names,n);
                var sum=Vector3.zero;
                foreach(var closed in new[]{"Hand_Grip","Hand_Boxing","Hand_Support","Hand_Loose"})
                {
                    var d=Quaternion.Inverse(shapes["Hand_Open"][i])*shapes[closed][i];
                    if(d.w<0)d=new Quaternion(-d.x,-d.y,-d.z,-d.w);
                    sum+=new Vector3(d.x,d.y,d.z).normalized;
                }
                hinge[n]=sum.normalized;
                // What that hinge is in the hand: against the palm's normal and the knuckle line, and where it carries the tip.
                var t=B(n);var hand=B(side+"Hand");
                var K=(B(side+"Index1").position-B(side+"Little1").position).normalized;
                var F=(B(side+"Middle2").position-B(side+"Middle1").position).normalized;
                var N=Vector3.Cross(K,F).normalized;
                var world=t.TransformDirection(hinge[n]).normalized;
                Note($"hinge {n}: local {V(hinge[n])}; to the palm normal {Vector3.Angle(world,N):F0} deg, to the knuckle line {Vector3.Angle(world,K):F0} deg, to its own bone {Vector3.Angle(world,(t.position-t.parent.position).normalized):F0} deg");
            }
    }
    // A thumb joint now: degrees closed about its hinge, and degrees turned any other way (which a hinge cannot do).
    static (float flex,float off) Thumb(string n)
    {
        int i=Array.IndexOf(names,n);var h=hinge[n];
        var dev=Quaternion.Inverse(shapes["Hand_Open"][i])*B(n).localRotation;
        if(dev.w<0)dev=new Quaternion(-dev.x,-dev.y,-dev.z,-dev.w);
        var pr=Vector3.Dot(new Vector3(dev.x,dev.y,dev.z),h)*h;
        var twist=new Quaternion(pr.x,pr.y,pr.z,dev.w);
        float m=Mathf.Sqrt(twist.x*twist.x+twist.y*twist.y+twist.z*twist.z+twist.w*twist.w);
        twist=m<1e-6f?Quaternion.identity:new Quaternion(twist.x/m,twist.y/m,twist.z/m,twist.w/m);
        var swing=dev*Quaternion.Inverse(twist);
        return (2*Mathf.Atan2(Vector3.Dot(new Vector3(twist.x,twist.y,twist.z),h),twist.w)*Mathf.Rad2Deg,Quaternion.Angle(Quaternion.identity,swing));
    }
    // How far a hand closes round a haft: what a thin one asks, less the share GripSeat opens the fingers by for a thick one
    // (2026-12-22: the skin rests on the haft now; a fist closed as on a thin haft had its fingers inside the wood).
    static float Closed(float thin,Transform model,ItemDefinition w,bool left)=>model && w?thin*(1-GripSeat.Opening(left?GripSeat.Of(w).left:GripSeat.Of(w).right).x):thin;
    // Mean over the four fingers of how far each is closed (knuckle + middle + tip joint, degrees).
    static float Curl(string side)
    {
        float sum=0;
        foreach(var (i,flex,_,thumb,_) in joints.Measure(jointBones))if(!thumb && names[i].StartsWith(side))sum+=flex;
        return sum/4;
    }
    sealed class HandRead
    {
        public string hands;public float curlL,curlR,bindL,bindR;public Vector3 view;public (float flex,float off) l2,l3,r2,r3;public Vector3 wristL,wristR;public float elbowL;
        public override string ToString()=>$"[{hands}] left curl {curlL:F0} thumb mid {l2.flex:F0}/{l2.off:F0} tip {l3.flex:F0}/{l3.off:F0} wrist {V(wristL)} elbow {elbowL:F0} | right curl {curlR:F0} thumb mid {r2.flex:F0}/{r2.off:F0} tip {r3.flex:F0}/{r3.off:F0} wrist {V(wristR)}; tips from the skin's bind {bindL:F0}/{bindR:F0}; in the first-person view the left wrist is at ({view.x:F2},{view.y:F2}) {(InView(view)?"in view":"out of view")}";
    }
    static bool InView(Vector3 v)=>v.z>0 && v.x>0 && v.x<1 && v.y>0 && v.y<1;
    static Transform viewWrist;
    // Where the first-person arms put the left wrist on screen (0-1 across and up).
    static Vector3 ViewWrist()
    {
        if(!viewWrist)
        {
            var vm=UnityEngine.Object.FindFirstObjectByType<FirstPersonViewModel>();
            if(vm)foreach(Transform t in vm.transform)if(t.name=="LeftHand")viewWrist=t;
        }
        return viewWrist?p.playerCamera.WorldToViewportPoint(viewWrist.position):new Vector3(-9,-9,-9);
    }
    static float FromBind(string n){int i=Array.IndexOf(names,n);foreach(var m in joints.Measure(jointBones))if(m.i==i)return m.flex;return -1;}
    static HandRead Read()
    {
        HandSetup();
        var hips=B("Hips").position;
        Vector3 Local(string n)=>visual.InverseTransformDirection(B(n).position-hips);
        return new HandRead{hands=CastingContext.HandsOf(c).ToString(),curlL=Curl("Left"),curlR=Curl("Right"),
            l2=Thumb("LeftThumb2"),l3=Thumb("LeftThumb3"),r2=Thumb("RightThumb2"),r3=Thumb("RightThumb3"),
            wristL=Local("LeftHand"),wristR=Local("RightHand"),bindL=FromBind("LeftThumb3"),bindR=FromBind("RightThumb3"),view=ViewWrist(),
            elbowL=Vector3.Angle(B("LeftUpperArm").position-B("LeftLowerArm").position,B("LeftHand").position-B("LeftLowerArm").position)};
    }
    // A held shaft against the fingers of the hand that holds it: the shaft's thickness (the smaller of its two cross
    // measures, over every mesh of the model), the nearest and furthest finger joint from its middle line (the two
    // outer joints of each finger and of the thumb), and how many of them lie inside it.
    static (float near,float far,float thick,int inside) Shaft(Transform model,string side)
    {
        var b=new Bounds();bool any=false;
        foreach(var f in model.GetComponentsInChildren<MeshFilter>())
        {
            if(!f.sharedMesh)continue;
            var mb=f.sharedMesh.bounds;
            for(int k=0;k<8;k++)
            {
                var corner=mb.center+Vector3.Scale(mb.extents,new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1));
                var local=model.InverseTransformPoint(f.transform.TransformPoint(corner));
                if(!any){b=new Bounds(local,Vector3.zero);any=true;}else b.Encapsulate(local);
            }
        }
        if(!any)return (0,0,0,99);
        var size=Vector3.Scale(b.size,model.lossyScale);
        int axis=size.x>size.y?(size.x>size.z?0:2):(size.y>size.z?1:2);
        var dir=model.TransformDirection(axis==0?Vector3.right:axis==1?Vector3.up:Vector3.forward).normalized;
        var on=model.TransformPoint(b.center);
        // The shaft where the hand is: the widest any vertex within 5 cm of the wrist along the shaft stands off its middle line.
        var wrist=B(side+"Hand").position;float thick=0;
        foreach(var f in model.GetComponentsInChildren<MeshFilter>())
        {
            if(!f.sharedMesh || !f.sharedMesh.isReadable)continue;
            foreach(var v in f.sharedMesh.vertices)
            {
                var w=f.transform.TransformPoint(v)-on;float along=Vector3.Dot(w,dir);
                if(Mathf.Abs(along-Vector3.Dot(wrist-on,dir))>.05f)continue;
                thick=Mathf.Max(thick,(w-dir*along).magnitude*2);
            }
        }
        if(thick<=0)thick=axis==0?Mathf.Min(size.y,size.z):axis==1?Mathf.Min(size.x,size.z):Mathf.Min(size.x,size.y);
        float near=9,far=0;int inside=0;
        for(int i=0;i<names.Length;i++)
        {
            if(!names[i].StartsWith(side) || !(names[i].EndsWith("2") || names[i].EndsWith("3")) || names[i].Contains("Arm") || names[i].Contains("Leg"))continue;
            var q=jointBones[i].position-on;
            float d=(q-dir*Vector3.Dot(q,dir)).magnitude;
            near=Mathf.Min(near,d);far=Mathf.Max(far,d);
            if(d<thick*.5f)inside++;
        }
        return (near,far,thick,inside);
    }
    static void Shots(string name,bool hands=true)
    {
        float yaw=p.transform.eulerAngles.y;
        var mid=p.transform.position+Vector3.up*.95f;
        CombatLabCheck.Capture(p.playerCamera,"Rig/"+name+"_Front",mid,yaw+180,1.1f);
        CombatLabCheck.Capture(p.playerCamera,"Rig/"+name+"_Left",mid,yaw+90,1.1f);
        CombatLabCheck.Capture(p.playerCamera,"Rig/"+name+"_View",mid,999);
        if(!hands)return;
        CombatLabCheck.Capture(p.playerCamera,"Rig/"+name+"_HandL",B("LeftHand").position,yaw+90,.16f);
        CombatLabCheck.Capture(p.playerCamera,"Rig/"+name+"_HandLFront",B("LeftHand").position,yaw+180,.16f);
        CombatLabCheck.Capture(p.playerCamera,"Rig/"+name+"_HandR",B("RightHand").position,yaw-90,.16f);
        CombatLabCheck.Capture(p.playerCamera,"Rig/"+name+"_HandRFront",B("RightHand").position,yaw+180,.16f);
    }
    static ItemDefinition Item(string path)=>string.IsNullOrEmpty(path)?null:Resources.Load<ItemDefinition>(path);
    static IEnumerable Rest()
    {
        pad.MoveInput(Vector2.zero);pad.SprintInput(false);pad.LookInput(Vector2.zero);
        c.SetGuardInput(false);c.Release();
        while(c.Attack!=null || !c.CanInteract)yield return null;
    }
    static IEnumerable Wield(string main,string off)
    {
        foreach(var _ in Rest())yield return null;
        var want=new[]{Item(main),Item(off)};
        for(int i=bag.items.Count-1;i>=0;i--)
        {
            if(!bag.items[i].equipped || !(bag.items[i].definition.slot==GearSlot.MainHand || bag.items[i].definition.slot==GearSlot.OffHand) || want.Contains(bag.items[i].definition))continue;
            for(float until=Time.time+4;bag.items[i].equipped && Time.time<until;){bag.Unequip(i);yield return null;}
        }
        foreach(var d in want)
        {
            if(!d)continue;
            if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
            int at=bag.items.FindIndex(i=>i.definition==d);
            for(float until=Time.time+4;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,d.slot);yield return null;}
            if(!bag.items[at].equipped)Note("could not equip "+d.name);
        }
        foreach(var _ in Seconds(.8f))yield return null;
        foreach(var _ in Rest())yield return null;
    }
    static void Place(float yaw=0)
    {
        shell.enabled=false;p.transform.SetPositionAndRotation(arena,Quaternion.Euler(0,yaw,0));shell.enabled=true;
        Physics.SyncTransforms();
    }
    static IEnumerator HandsRun()
    {
        HandSetup();
        // (name, main hand, off hand, the off hand is empty and should hang loose, seconds to stand first)
        var cases=new (string name,string main,string off,bool free,float wait)[]{
            ("Unarmed",null,null,true,3.4f),
            ("Sword","Loadout/Wayfarer",null,true,1.2f),
            ("Mace","Loadout/Mace",null,true,1.2f),
            ("Scepter","Armory/ArmoryPilgrimScepter",null,true,1.2f),
            ("Staff","Loadout/Staff",null,true,1.2f),
            ("SwordShield","Loadout/Wayfarer","Loadout/Ward",false,1.2f),
            ("SwordTorch","Loadout/Wayfarer","Loadout/Torch",false,1.6f),
            ("SwordSymbol","Loadout/Wayfarer","Loadout/Symbol",false,1.2f),
            ("Daggers","Loadout/Dagger",null,false,1.2f),
            ("Greatsword","Loadout/Greatsword",null,false,1.2f),
            // QA: is the off hand stale after a two-handed weapon?
            ("SwordAfterGreatsword","Loadout/Wayfarer",null,true,1.2f),
        };
        var reads=new Dictionary<string,HandRead>();
        float offAsks=120;
        foreach(var k in cases)
        {
            Place();
            foreach(var _ in Wield(k.main,k.off))yield return null;
            foreach(var _ in Seconds(k.wait))yield return null;
            var r=reads[k.name]=Read();
            if(k.name=="Greatsword")offAsks=Closed(120,c.Contact?.Model,c.Weapon,true);
            Note($"hands {k.name} standing {r}");
            Shots("Hands_"+k.name);
            Intact("holding "+k.name);
            Ok(r.l3.off<=12 && r.r3.off<=12 && r.l3.flex>=-5 && r.r3.flex>=-5 && r.l3.flex<=82 && r.r3.flex<=82,
                $"{k.name}: both thumb tips bend only about their hinge (left {r.l3.flex:F0} closed, {r.l3.off:F0} off it; right {r.r3.flex:F0} closed, {r.r3.off:F0} off it; at most 12 off)");
            if(k.name=="Unarmed")
            {
                // Clenched: the fighting stance's fists.
                c.Press();c.Release();
                foreach(var _ in Seconds(.9f))yield return null;
                foreach(var _ in Rest())yield return null;
                foreach(var _ in Seconds(.5f))yield return null;
                var f=reads["Fists"]=Read();
                Note($"hands Fists standing {f}");
                Shots("Hands_Fists");
                Ok(f.l3.off<=12 && f.r3.off<=12 && f.l3.flex>=-5 && f.r3.flex>=-5,$"Fists: both thumb tips bend only about their hinge (left {f.l3.flex:F0}/{f.l3.off:F0}, right {f.r3.flex:F0}/{f.r3.off:F0})");
                Ok(f.curlL>r.curlL+60 && f.curlR>r.curlR+60,$"empty hands go from relaxed ({r.curlL:F0}/{r.curlR:F0}) to the unarmed stance's fists ({f.curlL:F0}/{f.curlR:F0})");
                foreach(var _ in Seconds(3.2f))yield return null;
                var back=Read();
                Ok(back.curlL<r.curlL+15 && back.curlR<r.curlR+15,$"and back to relaxed when the fight is over ({back.curlL:F0}/{back.curlR:F0})");
            }
            if(k.main!=null)
            {
                // The same hold on the move, and in a light blow.
                pad.MoveInput(Vector2.up);
                foreach(var _ in Seconds(1.2f))yield return null;
                float lo=9,hi=-9;var run=Read();
                for(int i=0;i<90;i++){float z=visual.InverseTransformDirection(B("LeftHand").position-B("Hips").position).z;lo=Mathf.Min(lo,z);hi=Mathf.Max(hi,z);if(i==20){run=Read();Shots("Hands_"+k.name+"_Run",false);}yield return null;}
                Note($"hands {k.name} running {run} left hand swing {hi-lo:F3} m");
                reads[k.name+".swing"]=new HandRead{curlL=hi-lo};
                Ok(run.l3.off<=12 && run.r3.off<=12,$"{k.name} running: thumb tips on their hinge (left {run.l3.off:F0} off, right {run.r3.off:F0} off)");
                foreach(var _ in Rest())yield return null;
                foreach(var _ in Seconds(.5f))yield return null;
                if(c.Request(false))
                {
                    while(c.Attack!=null && c.Progress<.45f)yield return null;
                    var hit=Read();
                    Note($"hands {k.name} striking {hit}");
                    Shots("Hands_"+k.name+"_Strike",false);
                    Ok(hit.l3.off<=12 && hit.r3.off<=12,$"{k.name} striking: thumb tips on their hinge (left {hit.l3.off:F0} off, right {hit.r3.off:F0} off)");
                }
                foreach(var _ in Rest())yield return null;
            }
            else
            {
                pad.MoveInput(Vector2.up);
                foreach(var _ in Seconds(1.2f))yield return null;
                float lo=9,hi=-9;
                for(int i=0;i<90;i++){float z=visual.InverseTransformDirection(B("LeftHand").position-B("Hips").position).z;lo=Mathf.Min(lo,z);hi=Mathf.Max(hi,z);yield return null;}
                reads[k.name+".swing"]=new HandRead{curlL=hi-lo};
                Note($"hands {k.name} running left hand swing {hi-lo:F3} m");
                foreach(var _ in Rest())yield return null;
            }
            if(k.free && k.main!=null)
            {
                var o=CastingContext.HandsOf(c);
                Ok(o.offFree && !o.off,$"{k.name}: the contract reports the off hand free ({o})");
                Ok(r.curlL>=20 && r.curlL<=115,$"{k.name}: the empty off hand is relaxed and slightly curled, not gripping (fingers {r.curlL:F0} closed; a grip is about 150, relaxed 20-115)");
                float round=Closed(115,c.Contact?.Model,c.Weapon,false);
                Ok(r.curlR>(round<115?round:r.curlL+30),$"{k.name}: the weapon hand grips ({r.curlR:F0}; this haft asks {round:F0} or more) and the empty hand does not ({r.curlL:F0})");
                float swing=reads[k.name+".swing"].curlL,bare=reads["Unarmed.swing"].curlL;
                Ok(swing>=bare*.5f,$"{k.name}: the empty off hand swings with the run ({swing:F3} m fore and aft; bare-handed {bare:F3} m)");
                Ok(!InView(r.view),$"{k.name}: standing, the first-person view shows no empty fist held up (left wrist at ({r.view.x:F2},{r.view.y:F2}) of the screen)");
                Ok(r.wristL.y<.12f && r.elbowL>130,$"{k.name}: the empty arm hangs (wrist {r.wristL.y:F2} m above the pelvis, elbow {r.elbowL:F0} degrees open)");
            }
        }
        // R3.20: each hand gripping a thin wand (the Ashwood Wand). The thumb stays on its hinge, the hand closes round
        // the shaft, and no finger joint is inside it.
        {
            var wand=Item("Loadout/Conduits/ConduitWand");
            for(int hand=1;hand>=0;hand--)
            {
                Place();
                foreach(var _ in Wield(hand==1?"Loadout/Conduits/ConduitWand":null,null))yield return null;
                if(hand==0)
                {
                    bag.AddItem(wand.Create());
                    int at=bag.items.FindLastIndex(i=>i.definition==wand && !i.equipped);
                    if(at>=0){bag.items[at].offHand=true;for(float until=Time.time+3;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,GearSlot.OffHand);yield return null;}}
                }
                foreach(var _ in Seconds(hand==0?4:1.5f))yield return null;
                string side=hand==1?"Right":"Left",tag=hand==1?"Wand":"WandLeft";
                var r=Read();
                var model=c.Contact!=null?(hand==1?c.Contact.Model:c.Contact.OffModel):null;
                var (near,far,thick,inside)=model?Shaft(model,side):(0,0,0,99);
                var tip=hand==1?r.r3:r.l3;var mid=hand==1?r.r2:r.l2;float curl=hand==1?r.curlR:r.curlL;
                Note($"hands {tag} standing {r}; held model {(model?model.name:"-")}, shaft {thick*1000:F1} mm thick; finger joints {near*1000:F1} to {far*1000:F1} mm from its middle line, {inside} inside it");
                Shots("Hands_"+tag);
                Intact("holding "+tag);
                Ok(model && tip.off<=12 && tip.flex>=-5 && tip.flex<=82 && mid.off<=30,
                    $"{side} hand on the thin wand (R3.20): the thumb tip bends only about its hinge ({tip.flex:F0} closed, {tip.off:F0} off it; at most 12) and its middle joint is {mid.off:F0} off (at most 30)");
                Ok(model && curl>115 && inside==0 && near<.03f,
                    $"{side} hand on the thin wand (R3.20): the hand is closed round it (fingers {curl:F0}; a grip is 115 or more), no finger joint is inside the {thick*1000:F0} mm shaft (the nearest joint's centre is {near*1000:F1} mm from its middle line, the finger's own flesh lying on it)");
                // On the move and in a cast the hold is kept.
                pad.MoveInput(Vector2.up);
                foreach(var _ in Seconds(1.2f))yield return null;
                var run=Read();var runTip=hand==1?run.r3:run.l3;
                var (nearRun,_,_,insideRun)=model?Shaft(model,side):(0,0,0,99);
                Ok(runTip.off<=12 && insideRun==0 && (hand==1?run.curlR:run.curlL)>115,$"{side} hand on the thin wand, running: thumb tip {runTip.off:F0} off its hinge, fingers {(hand==1?run.curlR:run.curlL):F0} closed, no joint inside the shaft (nearest {nearRun*1000:F1} mm)");
                foreach(var _ in Rest())yield return null;
            }
            foreach(var _ in Wield(null,null))yield return null;
        }
        // Occupied off hands keep their hold.
        Ok(reads["SwordShield"].curlL>120,$"a shield is gripped (fingers {reads["SwordShield"].curlL:F0} closed)");
        Ok(reads["SwordTorch"].curlL>80,$"a torch is gripped (fingers {reads["SwordTorch"].curlL:F0} closed)");
        Ok(reads["Greatsword"].curlL>offAsks,$"the off hand grips a two-handed haft (fingers {reads["Greatsword"].curlL:F0} closed; this haft asks {offAsks:F0} or more)");
        // A free-hand cast with a sword: the empty hand does the casting.
        Place();
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        var g=c.CastGesture;
        bool cast=c.BeginCast(.7f,"Palm") && c.SpendMana(5);
        foreach(var _ in Seconds(.45f))yield return null;
        var ready=Read();
        Note($"hands Sword casting ({g.Showing}) {ready}");
        Shots("Hands_Cast_Ready");
        Ok(cast && g.Style==CastPose.Kind.Hand && ready.l3.off<=12 && ready.r3.off<=12,$"casting with the free hand ({g.Showing}): thumb tips on their hinge (left {ready.l3.off:F0} off, right {ready.r3.off:F0} off)");
        c.EndCast(.3f,"Palm");
        foreach(var _ in Frames(5))yield return null;
        Shots("Hands_Cast_Release",false);
        foreach(var _ in Seconds(1.2f))yield return null;
        // With the off hand taken, the cast must not use it.
        foreach(var _ in Wield("Loadout/Wayfarer","Loadout/Ward"))yield return null;
        cast=c.BeginCast(.7f,"Palm") && c.SpendMana(5);
        foreach(var _ in Seconds(.45f))yield return null;
        var held=Read();
        Ok(cast && g.Style!=CastPose.Kind.Hand && held.curlL>120,$"with a shield the cast leaves the shield hand alone ({g.Showing}, shield fingers {held.curlL:F0} closed)");
        c.EndCast(.2f,"Palm");
        foreach(var _ in Seconds(1f))yield return null;
        foreach(var _ in Wield(null,null))yield return null;
        // Every authored hand shape, as data: the thumb tip's hinge in each.
        foreach(var shape in shapes.Keys.OrderBy(k=>k))
        {
            float worst=0;string text="";
            foreach(var side in new[]{"Left","Right"})
            {
                string n=side+"Thumb3";int i=Array.IndexOf(names,n);var keep=B(n).localRotation;
                B(n).localRotation=shapes[shape][i];var t=Thumb(n);B(n).localRotation=keep;
                worst=Mathf.Max(worst,t.off);text+=$" {side} {t.flex:F0}/{t.off:F0}";
            }
            bool live=shape.EndsWith("X") || shape=="Hand_Fist";
            if(live)Ok(worst<=12,$"shape {shape}: thumb tip closed/off-hinge{text}");
            else Note($"shape {shape} (old, carried to its new version at run time): thumb tip closed/off-hinge{text}");
        }
    }

    // ---- lean --------------------------------------------------------------------------------------------------
    // The torso line, hips to neck, in the body's own frame: degrees forward and degrees to its right.
    static Vector2 Torso()
    {
        var u=visual.InverseTransformDirection(B("Neck").position-B("Hips").position);
        return new Vector2(Mathf.Atan2(u.z,u.y),Mathf.Atan2(u.x,u.y))*Mathf.Rad2Deg;
    }
    static Vector3 Segments()
    {
        float Pitch(string a,string b){var u=visual.InverseTransformDirection(B(b).position-B(a).position);return Mathf.Atan2(u.z,u.y)*Mathf.Rad2Deg;}
        return new Vector3(Pitch("Hips","Spine"),Pitch("Spine","Chest"),Pitch("Chest","Neck"));
    }
    static float Sole()
    {
        float floor=p.transform.TransformPoint(shell.center-Vector3.up*shell.height*.5f).y-shell.skinWidth;
        float low=Mathf.Min(B("LeftToes").position.y,B("RightToes").position.y,B("LeftFoot").position.y-.07f,B("RightFoot").position.y-.07f);
        return low-floor;
    }
    sealed class LeanRead{public Vector2 mean,peak;public Vector3 parts;public float speed,rate,sole;}
    static float look1;   // degrees of turn a second for one unit of look input
    static IEnumerable Move(Vector2 stick,bool sprint,float turn,float settle,float span,LeanRead r,Vector2 zero,Vector3 zeroParts)
    {
        pad.MoveInput(stick);pad.SprintInput(sprint);pad.LookInput(new Vector2(look1>0?turn/look1:0,0));
        var last=Torso();
        float t0=Time.time;r.sole=9;
        while(Time.time<t0+settle)
        {
            yield return null;
            var now=Torso();r.rate=Mathf.Max(r.rate,(now-last).magnitude/Mathf.Max(1e-4f,Time.deltaTime));last=now;
            r.peak=Vector2.Max(r.peak,new Vector2(Mathf.Abs(now.x-zero.x),Mathf.Abs(now.y-zero.y)));
        }
        Vector2 sum=default;Vector3 parts=default;float speed=0;int n=0;
        t0=Time.time;
        while(Time.time<t0+span)
        {
            yield return null;
            var now=Torso();r.rate=Mathf.Max(r.rate,(now-last).magnitude/Mathf.Max(1e-4f,Time.deltaTime));last=now;
            sum+=now;parts+=Segments();speed+=Vector3.ProjectOnPlane(shell.velocity,Vector3.up).magnitude;n++;
            r.sole=Mathf.Min(r.sole,Sole());
        }
        r.mean=sum/n-zero;r.parts=parts/n-zeroParts;r.speed=speed/n;
    }
    static IEnumerable Calibrate()
    {
        // What one unit of look input turns the body by here (mouse and stick scale differently).
        foreach(var _ in Rest())yield return null;
        float y0=p.transform.eulerAngles.y;float t0=Time.time;
        pad.LookInput(new Vector2(1,0));
        foreach(var _ in Frames(10))yield return null;
        look1=Mathf.Abs(Mathf.DeltaAngle(y0,p.transform.eulerAngles.y))/Mathf.Max(1e-4f,Time.time-t0);
        pad.LookInput(Vector2.zero);
        Note($"look input: 1 unit turns {look1:F1} degrees a second");
        foreach(var _ in Frames(5))yield return null;
    }
    static IEnumerator LeanRun()
    {
        foreach(var _ in Calibrate())yield return null;
        foreach(var gear in new[]{(string)null,"Loadout/Wayfarer"})
        {
            string tag=gear==null?"unarmed":"sword";
            Place();
            foreach(var _ in Wield(gear,null))yield return null;
            foreach(var _ in Seconds(3.2f))yield return null;
            // Idle: the zero everything else is measured from.
            Vector2 zero=default;Vector3 zeroParts=default;Vector2 lo=new(99,99),hi=new(-99,-99);int n=0;
            for(float end=Time.time+3;Time.time<end;){var now=Torso();zero+=now;zeroParts+=Segments();lo=Vector2.Min(lo,now);hi=Vector2.Max(hi,now);n++;yield return null;}
            zero/=n;zeroParts/=n;
            Note($"lean {tag} idle: torso {zero.x:F1} forward {zero.y:F1} right; breathing moves it {hi.x-lo.x:F2} / {hi.y-lo.y:F2} degrees");
            Ok(hi.x-lo.x<3 && hi.y-lo.y<3 && Mathf.Abs(zero.y)<6,$"{tag} idle is neutral and still breathes ({hi.x-lo.x:F2} degrees of sway)");
            // (name, stick, sprint, turn deg/s, forward range, lateral range (signed to the right))
            var moves=new (string name,Vector2 stick,bool sprint,float turn,Vector2 fwd,Vector2 lat)[]{
                ("walk forward",new Vector2(0,.5f),false,0,new Vector2(3,6),new Vector2(-1.5f,1.5f)),
                ("run forward",new Vector2(0,1),false,0,new Vector2(7,12),new Vector2(-1.5f,1.5f)),
                ("sprint forward",new Vector2(0,1),true,0,new Vector2(15,22),new Vector2(-2,2)),
                ("backpedal",new Vector2(0,-1),false,0,new Vector2(-7,-3),new Vector2(-1.5f,1.5f)),
                ("strafe right",new Vector2(1,0),false,0,new Vector2(-2,2),new Vector2(5,10)),
                ("strafe left",new Vector2(-1,0),false,0,new Vector2(-2,2),new Vector2(-10,-5)),
                ("sprint turn right",new Vector2(0,1),true,90,new Vector2(8,22),new Vector2(8,15)),
                ("sprint turn left",new Vector2(0,1),true,-90,new Vector2(8,22),new Vector2(-15,-8)),
            };
            float worstRate=0;
            foreach(var m in moves)
            {
                Place();
                foreach(var _ in Rest())yield return null;
                foreach(var _ in Seconds(.6f))yield return null;
                var r=new LeanRead();
                foreach(var _ in Move(m.stick,m.sprint,m.turn,1.3f,1.6f,r,zero,zeroParts))yield return null;
                if(m.name=="sprint forward" || m.name=="strafe right" || m.name=="backpedal" || m.name=="sprint turn right")Shots($"Lean_{tag}_{m.name.Replace(' ','_')}",false);
                worstRate=Mathf.Max(worstRate,r.rate);
                float total=r.mean.magnitude;
                Note($"lean {tag} {m.name}: {r.speed:F2} m/s torso {r.mean.x:F1} forward {r.mean.y:F1} right (total {total:F1}); pelvis/spine/chest lines {r.parts.x:F1}/{r.parts.y:F1}/{r.parts.z:F1}; fastest change {r.rate:F0} deg/s; lowest sole {r.sole*100:F1} cm from the floor");
                Ok(r.mean.x>=m.fwd.x && r.mean.x<=m.fwd.y && r.mean.y>=m.lat.x && r.mean.y<=m.lat.y,
                    $"{tag} {m.name}: lean {r.mean.x:F1} forward (wanted {m.fwd.x} to {m.fwd.y}), {r.mean.y:F1} right (wanted {m.lat.x} to {m.lat.y})");
                Ok(total<=24,$"{tag} {m.name}: within the combined limit ({total:F1} of 24 degrees)");
                Ok(r.sole>-.03f,$"{tag} {m.name}: the feet stay on the floor (lowest sole {r.sole*100:F1} cm)");
                // Stop: momentum, then recovery, then stillness.
                var stop=new LeanRead();
                foreach(var _ in Move(Vector2.zero,false,0,1.3f,.5f,stop,zero,zeroParts))yield return null;
                worstRate=Mathf.Max(worstRate,stop.rate);
                Ok(stop.mean.magnitude<1.2f,$"{tag} {m.name}: settles after stopping with no drift ({stop.mean.x:F1}/{stop.mean.y:F1} left over; fastest change {stop.rate:F0} deg/s)");
            }
            // Reversal at a run.
            Place();
            foreach(var _ in Rest())yield return null;
            var a=new LeanRead();var b=new LeanRead();
            foreach(var _ in Move(new Vector2(0,1),true,0,1.2f,.3f,a,zero,zeroParts))yield return null;
            foreach(var _ in Move(new Vector2(0,-1),false,0,1.2f,.3f,b,zero,zeroParts))yield return null;
            worstRate=Mathf.Max(worstRate,b.rate);
            Note($"lean {tag} reversal sprint to backpedal: {a.mean.x:F1} to {b.mean.x:F1} forward, fastest change {b.rate:F0} deg/s");
            Ok(worstRate<160,$"{tag}: the lean never snaps (fastest change in any move, stop or reversal {worstRate:F0} deg/s, limit 160)");
            foreach(var _ in Rest())yield return null;
        }
        // Frame rate: the same sprint at 30 and 120 frames a second.
        Place();
        foreach(var _ in Wield(null,null))yield return null;
        // The standing line the lean is measured from is taken once the body has settled from what went before (after
        // a change of what is carried the standing reference takes about two seconds to come home: 3.9 degrees down to
        // 0.5) and over two whole breaths (the chest rides 0.5 to 1.1 degrees with each, three seconds apiece). Taken
        // after 1.5 s and over 1.5 s, as it was, the first rate tried read a standing line 1.3 degrees further forward
        // and so a sprint lean that much short, whichever rate came first: 30 first gave 16.6 against 18.1, 120 first
        // gave 16.6 at 120 against 18.1 at 30. The lean itself was 18.236 degrees at every rate.
        var seen=new List<(int rate,float lean,float rise)>();var state=new List<float>();
        foreach(int rate in new[]{30,120,60,120,30})
        {
            Time.captureFramerate=rate;
            Place();
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(4f))yield return null;
            Vector2 zero=default;int n=0;
            for(float end=Time.time+6f;Time.time<end;){zero+=Torso();n++;yield return null;}
            zero/=n;
            pad.MoveInput(Vector2.up);pad.SprintInput(true);
            float t0=Time.time,at=-1;var trace=new List<(float t,float x)>();
            while(Time.time<t0+2.6f){yield return null;trace.Add((Time.time-t0,Torso().x-zero.x));}
            float steady=trace.Where(s=>s.t>1.4f).Average(s=>s.x);
            state.Add(Gait.LeanShown.x);
            // Smoothed over a stride so the gait's own bob does not decide the moment.
            for(int i=0;i<trace.Count && at<0;i++){float w=trace.Where(s=>Mathf.Abs(s.t-trace[i].t)<=.12f).Average(s=>s.x);if(w>=steady*.8f)at=trace[i].t;}
            seen.Add((rate,steady,at));
            Note($"lean at {rate} fps: sprint lean {steady:F2} degrees, 80% of it after {at:F2} s; the lean the body is given {Gait.LeanShown.x:F3} degrees; standing line {zero.x:F2}");
            foreach(var _ in Rest())yield return null;
        }
        Time.captureFramerate=60;
        Ok(Mathf.Abs(seen[0].lean-seen[1].lean)<1 && Mathf.Abs(seen[0].rise-seen[1].rise)<.12f,
            $"the lean is the same at 30 and 120 frames a second ({seen[0].lean:F2} against {seen[1].lean:F2} degrees; reached in {seen[0].rise:F2} against {seen[1].rise:F2} s)");
        float spread=seen.Max(s=>s.lean)-seen.Min(s=>s.lean);
        Ok(spread<1f && state.Max()-state.Min()<.02f && seen.Max(s=>s.rise)-seen.Min(s=>s.rise)<.12f,
            $"the sprint lean does not depend on the frame rate or on which rate is tried first: 30, 120, 60, 120 and 30 frames a second read {string.Join(", ",seen.Select(s=>s.lean.ToString("F2")))} degrees (spread {spread:F2}, under 1; the stride under it is sampled differently each run), the lean the body is given is {state.Min():F3} to {state.Max():F3}, and it arrives in {seen.Min(s=>s.rise):F2} to {seen.Max(s=>s.rise):F2} s");
        Intact("after the lean trial");
    }

    // ---- camera ------------------------------------------------------------------------------------------------
    sealed class ViewLog
    {
        public readonly List<string> rows=new(){"t,pitch,yaw,roll,fx,fy,fz,bodyYaw,chestYaw,chestPitch,px,py,pz"};
        public float pitchSpan,yawSpan,roll,eyeShift,chest,travel,pitchLeft,pitchPace;
        float lastPitch,lastTime;
        float p0,y0;Vector3 eye0,start;bool begun;
        public void Add(Camera cam)
        {
            var e=cam.transform.eulerAngles;float pitch=Mathf.DeltaAngle(0,e.x),yaw=e.y,roll=Mathf.DeltaAngle(0,e.z);
            var f=cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).direction;
            var eye=p.transform.InverseTransformPoint(cam.transform.position);
            var chestF=B("Chest").up;   // filled in below against the body
            var ch=visual.InverseTransformDirection(B("RightUpperArm").position-B("LeftUpperArm").position);
            float chestYaw=Mathf.Atan2(-ch.z,ch.x)*Mathf.Rad2Deg;
            float chestPitch=Torso().x;
            if(!begun){begun=true;p0=pitch;y0=yaw;eye0=eye;start=p.transform.position;}
            pitchSpan=Mathf.Max(pitchSpan,Mathf.Abs(Mathf.DeltaAngle(p0,pitch)));
            // How far the view still is from where it began, and the fastest it was moved (degrees a second).
            pitchLeft=Mathf.Abs(Mathf.DeltaAngle(p0,pitch));
            if(lastTime>0 && Time.time>lastTime)pitchPace=Mathf.Max(pitchPace,Mathf.Abs(Mathf.DeltaAngle(lastPitch,pitch))/(Time.time-lastTime));
            lastPitch=pitch;lastTime=Time.time;
            yawSpan=Mathf.Max(yawSpan,Mathf.Abs(Mathf.DeltaAngle(y0,yaw)));
            this.roll=Mathf.Max(this.roll,Mathf.Abs(roll));
            eyeShift=Mathf.Max(eyeShift,(eye-eye0).magnitude);
            chest=Mathf.Max(chest,Mathf.Abs(chestYaw));
            travel=Mathf.Max(travel,(p.transform.position-start).magnitude);
            rows.Add(FormattableString.Invariant($"{Time.time:F3},{pitch:F4},{yaw:F4},{roll:F4},{f.x:F5},{f.y:F5},{f.z:F5},{p.transform.eulerAngles.y:F4},{chestYaw:F2},{chestPitch:F2},{p.transform.position.x:F3},{p.transform.position.y:F3},{p.transform.position.z:F3}"));
        }
        public void Save(string name)=>File.WriteAllLines(Out+name+".csv",rows);
        public string Text=>$"pitch moved {pitchSpan:F4}, yaw {yawSpan:F4}, roll {roll:F4} degrees; eye moved {eyeShift*1000:F2} mm in the body's frame; shoulders turned up to {chest:F1} degrees; body travelled {travel:F2} m";
    }
    static IEnumerator ViewRun()
    {
        var cam=p.playerCamera;
        foreach(var _ in Calibrate())yield return null;
        Note($"camera {cam.name}: parent {(cam.transform.parent?cam.transform.parent.name:"-")}, under the body's bones {cam.transform.IsChildOf(visual)}, follow target {legs.CinemachineCameraTarget.name} (parent {legs.CinemachineCameraTarget.transform.parent.name})");
        Ok(!cam.transform.IsChildOf(visual) && !legs.CinemachineCameraTarget.transform.IsChildOf(visual),"the camera and its pivot are not parented to any animated bone");
        Place();
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        // Looking a little down and to one side, so a forced look-at or a reset would show.
        pad.LookInput(new Vector2(.4f,.25f));
        foreach(var _ in Frames(12))yield return null;
        pad.LookInput(Vector2.zero);
        foreach(var _ in Seconds(.5f))yield return null;
        // 1. A full cast, gather to release to recovery, look input fixed at nothing.
        {
            var log=new ViewLog();
            bool cast=c.BeginCast(.8f,"Palm") && c.SpendMana(5);
            float t0=Time.time;bool let=false,a=false,b=false;
            while(Time.time<t0+2.2f)
            {
                log.Add(cam);
                if(!a && Time.time>t0+.6f){a=true;Shots("View_Cast_Gather",false);}
                if(!let && Time.time>t0+.8f){let=true;c.EndCast(.35f,"Palm");}
                if(let && !b && Time.time>t0+.9f){b=true;Shots("View_Cast_Drive",false);}
                yield return null;
            }
            log.Save("View_Cast");
            Note("view cast: "+log.Text);
            Ok(cast && log.pitchSpan<.01f && log.yawSpan<.01f && log.roll<.01f && log.eyeShift<.002f,"turn-away cast: the camera and reticle do not move ("+log.Text+")");
        }
        foreach(var _ in Rest())yield return null;
        // 2. Sprint turn under a constant look input: the yaw advances by exactly the input, nothing else.
        {
            var log=new ViewLog();
            pad.MoveInput(Vector2.up);pad.SprintInput(true);
            foreach(var _ in Seconds(1))yield return null;
            pad.LookInput(new Vector2(look1>0?120/look1:0,0));
            yield return null;
            var steps=new List<float>();float last=cam.transform.eulerAngles.y;bool shot=false;
            for(int i=0;i<120;i++)
            {
                yield return null;
                log.Add(cam);
                float y=cam.transform.eulerAngles.y;steps.Add(Mathf.DeltaAngle(last,y));last=y;
                if(!shot && i==60){shot=true;Shots("View_SprintTurn",false);}
            }
            pad.LookInput(Vector2.zero);
            log.Save("View_SprintTurn");
            float mid=steps.OrderBy(s=>s).ElementAt(steps.Count/2),dev=steps.Max(s=>Mathf.Abs(s-mid));
            float bodyOff=Mathf.Abs(Mathf.DeltaAngle(cam.transform.eulerAngles.y,p.transform.eulerAngles.y));
            Note($"view sprint turn: {mid/Time.deltaTime:F1} deg/s; yaw step {mid:F4} deg a frame, largest departure {dev:F5}; "+log.Text);
            Ok(dev<.02f && log.pitchSpan<.01f && log.roll<.01f && bodyOff<.01f,$"sprint turn: yaw follows the look input alone (steps differ by at most {dev:F5} degrees), no pitch or roll, lean {Torso().y:F1} degrees to the side in the body");
        }
        foreach(var _ in Rest())yield return null;
        foreach(var _ in Seconds(.6f))yield return null;
        // 3. A heavy blow that staggers and throws the body back.
        {
            var log=new ViewLog();
            var from=new GameObject("Rig attacker").transform;from.position=p.transform.position+p.transform.forward*1.5f;
            float t0=Time.time;bool struck=false,shot=false;int had=hp.CurrentHealth;
            while(Time.time<t0+1.6f)
            {
                log.Add(cam);
                if(!struck && Time.time>t0+.2f){struck=true;hp.ReceiveHit(new CombatImpact(from,p.transform.position+Vector3.up*1.2f,"rig.heavy","trial",40,2,9));}
                if(struck && !shot && Time.time>t0+.38f){shot=true;Shots("View_HeavyHit",false);}
                yield return null;
            }
            log.Save("View_HeavyHit");
            Note($"view heavy hit: took {had-hp.CurrentHealth}, phase went through a stagger; "+log.Text);
            Ok(hp.CurrentHealth<had && log.travel>.15f,$"the heavy blow lands and throws the body ({log.travel:F2} m)");
            Ok(log.pitchSpan<.01f && log.yawSpan<.01f && log.roll<.01f && log.eyeShift<.002f,"heavy impact: the body is moved, the view is not turned, rolled or shaken ("+log.Text+")");
            Object.Destroy(from.gameObject);
        }
        foreach(var _ in Rest())yield return null;
        // 4. An execution on a broken creature.
        {
            Place();
            var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
            var prey=Object.Instantiate(def.prefab,arena+Vector3.forward*3,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
            yield return null;yield return null;
            prey.enabled=false;
            var rules=CombatTuning.Live;
            float room=prey.Size+c.Weapon.reach*.55f;
            int top=prey.Life.maxHealth,low=Mathf.FloorToInt(top*rules.executeHealth);
            prey.transform.SetPositionAndRotation(arena+Vector3.forward*room,Quaternion.Euler(0,180,0));Physics.SyncTransforms();
            foreach(var _ in Seconds(.8f))yield return null;
            prey.Life.ConfigureState(5000,5000,false);
            for(int tries=0;tries<4 && !prey.posture.Broken;tries++)
            {
                prey.posture.Add(prey.posture.maximum-prey.posture.Value-1,prey.transform.position);
                if(c.Request(false)){yield return null;while(c.Attack!=null)yield return null;}
                foreach(var _ in Rest())yield return null;
            }
            prey.Life.ConfigureState(top,low,false);
            prey.transform.SetPositionAndRotation(arena+Vector3.forward*room,Quaternion.Euler(0,180,0));Physics.SyncTransforms();
            Place();
            yield return null;
            var log=new ViewLog();
            bool begun=c.Execute();bool shot=false;float lookDown=c.Form.lookDown;
            var move=c.Attack;
            float t0=Time.time;
            while(Time.time<t0+2f)
            {
                log.Add(cam);
                if(!shot && c.Attack!=null && c.Progress>=c.Attack.active.x){shot=true;Shots("View_Execution",false);}
                yield return null;
            }
            log.Save("View_Execution");
            Note($"view execution: begun {begun} ({(move!=null?move.id:"-")}), creature dead {prey.Life.IsDead}, executions {c.Executions}; "+log.Text);
            Ok(begun && prey.Life.IsDead && c.Executions>=1,"the execution is the real one: it begins, connects and ends the creature");
            // The person's brief of 2026-12-21 asks for the view to be guided softly to the execution point with a slight dip, and given
            // back: that lean and dip are allowed, no more, never as a cut, and nothing of them may be left.
            float allowed=8+lookDown+ExecutionRules.Live.viewDip;
            Ok(log.pitchSpan<=allowed && log.pitchLeft<.05f && log.pitchPace<60 && log.yawSpan<.01f && log.roll<.01f && log.eyeShift<.002f,$"execution: the view leans toward the body and is given back whole ({log.pitchSpan:F1} degrees at most, {log.pitchLeft:F3} left, {log.pitchPace:F0} degrees a second at most), no cut, roll or shake ("+log.Text+")");
            if(prey)Object.Destroy(prey.gameObject);
        }
        foreach(var _ in Rest())yield return null;
        foreach(var _ in Wield(null,null))yield return null;
    }

    // ---- full-body energy --------------------------------------------------------------------------------------
    sealed class Drive{public float sink,turn,pitch,reach;public float windup,total;}
    static IEnumerable Follow(Func<bool> live,Drive d,string shotAt=null,Func<bool> when=null)
    {
        float h0=B("Hips").position.y-p.transform.position.y;bool shot=false;float t0=Time.time;
        Vector3 hand0=visual.InverseTransformDirection(B("RightHand").position-p.transform.position);
        while(live())
        {
            var sh=visual.InverseTransformDirection(B("RightUpperArm").position-B("LeftUpperArm").position);
            var hp_=visual.InverseTransformDirection(B("RightUpperLeg").position-B("LeftUpperLeg").position);
            d.sink=Mathf.Max(d.sink,h0-(B("Hips").position.y-p.transform.position.y));
            d.turn=Mathf.Max(d.turn,Mathf.Abs(Mathf.Atan2(-hp_.z,hp_.x)*Mathf.Rad2Deg));
            d.pitch=Mathf.Max(d.pitch,Torso().x);
            d.reach=Mathf.Max(d.reach,visual.InverseTransformDirection(B("RightHand").position-p.transform.position).z-hand0.z);
            if(shotAt!=null && !shot && when()){shot=true;Shots(shotAt,false);}
            d.total=Time.time-t0;
            yield return null;
        }
    }
    static IEnumerator EnergyRun()
    {
        // Light against heavy, dagger against hammer: the same measurements for each.
        var seen=new Dictionary<string,Drive>();
        foreach(var (name,item) in new[]{("Fists",(string)null),("Sword","Loadout/Wayfarer"),("Dagger","Loadout/Dagger"),("Warhammer","Loadout/Warhammer")})
        {
            Place();
            foreach(var _ in Wield(item,null))yield return null;
            foreach(bool heavy in new[]{false,true})
            {
                foreach(var _ in Rest())yield return null;
                foreach(var _ in Seconds(.8f))yield return null;
                if(!c.Request(heavy)){Note($"energy {name} {(heavy?"heavy":"light")}: refused");continue;}
                yield return null;
                var a=c.Attack;if(a==null)continue;
                var d=seen[name+(heavy?".heavy":".light")]=new Drive();
                float began=Time.time;d.windup=-1;
                string tag=$"Energy_{name}_{(heavy?"Heavy":"Light")}";
                bool wound=false;
                foreach(var _ in Follow(()=>c.Attack==a,d,tag+"_Strike",()=>c.Progress>=a.active.x))
                {
                    if(d.windup<0 && c.Attack==a && c.Progress>=a.active.x)d.windup=Time.time-began;
                    if(!wound && c.Attack==a && c.Progress>=a.active.x*.7f){wound=true;Shots(tag+"_Windup",false);}
                    yield return null;
                }
                Note($"energy {name} {(heavy?"heavy":"light")} ({a.id}): wind-up {d.windup:F2} s of {d.total:F2} s; pelvis sinks {d.sink*100:F1} cm, hips turn {d.turn:F0} deg, torso pitches {d.pitch:F1} deg, hand drives {d.reach:F2} m");
            }
        }
        bool Has(string k)=>seen.ContainsKey(k);
        if(Has("Sword.light") && Has("Sword.heavy"))
            Ok(seen["Sword.heavy"].sink>seen["Sword.light"].sink+.01f && seen["Sword.heavy"].windup>seen["Sword.light"].windup,
                $"a heavy blow plants and loads more than a light one (sword: sinks {seen["Sword.heavy"].sink*100:F1} against {seen["Sword.light"].sink*100:F1} cm, winds up {seen["Sword.heavy"].windup:F2} against {seen["Sword.light"].windup:F2} s)");
        if(Has("Dagger.light") && Has("Warhammer.light"))
            Ok(seen["Warhammer.light"].sink>seen["Dagger.light"].sink+.008f && seen["Warhammer.light"].total>seen["Dagger.light"].total,
                $"weight tells a dagger from a hammer (sinks {seen["Dagger.light"].sink*100:F1} against {seen["Warhammer.light"].sink*100:F1} cm; lasts {seen["Dagger.light"].total:F2} against {seen["Warhammer.light"].total:F2} s)");
        // A powerful cast: gather (lower, hips away, shoulder back), then drive through.
        Place();
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        foreach(var _ in Seconds(.8f))yield return null;
        {
            float h0=B("Hips").position.y-p.transform.position.y;
            float Hips(){var v=visual.InverseTransformDirection(B("RightUpperLeg").position-B("LeftUpperLeg").position);return Mathf.Atan2(-v.z,v.x)*Mathf.Rad2Deg;}
            float Shoulders(){var v=visual.InverseTransformDirection(B("RightUpperArm").position-B("LeftUpperArm").position);return Mathf.Atan2(-v.z,v.x)*Mathf.Rad2Deg;}
            float hip0=Hips(),sh0=Shoulders();
            bool cast=c.BeginCast(.9f,"Palm") && c.SpendMana(5);
            float sink=0,hipAway=0,shAway=0,t0=Time.time;
            while(Time.time<t0+.85f)
            {
                sink=Mathf.Max(sink,h0-(B("Hips").position.y-p.transform.position.y));
                float hd=Mathf.DeltaAngle(hip0,Hips()),sd=Mathf.DeltaAngle(sh0,Shoulders());
                if(Mathf.Abs(hd)>Mathf.Abs(hipAway))hipAway=hd;if(Mathf.Abs(sd)>Mathf.Abs(shAway))shAway=sd;
                yield return null;
            }
            Shots("Energy_Cast_Gather",false);
            c.EndCast(.35f,"Palm");
            float hipDrive=0,shDrive=0;bool shot=false;t0=Time.time;
            while(Time.time<t0+1.2f)
            {
                float hd=Mathf.DeltaAngle(hip0,Hips()),sd=Mathf.DeltaAngle(sh0,Shoulders());
                if(Mathf.Sign(hd)!=Mathf.Sign(hipAway) && Mathf.Abs(hd)>Mathf.Abs(hipDrive))hipDrive=hd;
                if(Mathf.Sign(sd)!=Mathf.Sign(shAway) && Mathf.Abs(sd)>Mathf.Abs(shDrive))shDrive=sd;
                if(!shot && Time.time>t0+.1f){shot=true;Shots("Energy_Cast_Drive",false);}
                yield return null;
            }
            float left=Mathf.Abs(Mathf.DeltaAngle(hip0,Hips()));
            Note($"energy cast: gather sinks {sink*100:F1} cm, hips turn {hipAway:F1} deg away, shoulders {shAway:F1}; drive brings hips {hipDrive:F1} and shoulders {shDrive:F1} past neutral; {left:F1} deg left over after recovery");
            Ok(cast && sink>.02f && Mathf.Abs(hipAway)>4 && Mathf.Abs(shAway)>Mathf.Abs(hipAway),$"a held cast gathers: the stance lowers {sink*100:F1} cm, the hips turn {Mathf.Abs(hipAway):F1} degrees away and the casting shoulder further ({Mathf.Abs(shAway):F1})");
            Ok(Mathf.Abs(shDrive)>2 && left<1.5f,$"and drives back through on release ({Mathf.Abs(shDrive):F1} degrees past neutral at the shoulders), then recovers ({left:F1} left over)");
        }
        // An instant cast is compressed: far less gather than a held one.
        foreach(var _ in Rest())yield return null;
        foreach(var _ in Seconds(1))yield return null;
        {
            float h0=B("Hips").position.y-p.transform.position.y,sink=0;
            bool cast=c.BeginCast(.12f,"Palm") && c.SpendMana(5);
            float t0=Time.time;bool let=false;
            while(Time.time<t0+.9f)
            {
                if(!let && Time.time>t0+.12f){let=true;c.EndCast(.25f,"Palm");}
                sink=Mathf.Max(sink,h0-(B("Hips").position.y-p.transform.position.y));
                yield return null;
            }
            Note($"energy instant cast: sinks {sink*100:F1} cm");
            Ok(cast && sink<.027f,$"an instant cast keeps its anticipation short (sinks {sink*100:F1} cm; a held cast 4.5 or more)");
        }
        foreach(var _ in Rest())yield return null;
        foreach(var _ in Wield(null,null))yield return null;
        Intact("after the energy trial");
    }
}
