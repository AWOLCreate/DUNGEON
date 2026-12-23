using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// The player's own view of arms and weapons (FirstPersonViewModel), measured on the combat lab's player.
//   -executeMethod FirstPersonCheck.Run      everything (long); the parts on their own:
//   -executeMethod FirstPersonCheck.Combat   the fight is the same with the view, with it switched off and with none at all
//   -executeMethod FirstPersonCheck.Moves    every handling, every blow of its moveset: hands on the weapon, wrists, reach, edge, clear middle, no jumps
//   -executeMethod FirstPersonCheck.Rates    the same picture at 30, 60 and 144 frames a second
//   -executeMethod FirstPersonCheck.Life     death, revival, third person, sheathing, a weapon lost mid-swing, the body unseen by its owner, things done with the hands
//   -executeMethod FirstPersonCheck.Scenes   the scene loaded again in the middle of a blow, and the seat by the campfire
//   -executeMethod FirstPersonCheck.Cost     what a frame of the view costs, in time and in garbage
//        -only A,B   only the weapons whose name holds one of these     -blows   a line for every blow
// Prints "FPCHECK PASS/FAIL ...", "FPCHECK note ..." and "FPCHECK results N checks, M failures".
// Lengths are metres in the view's own space (the eye at zero), before its lens squashes them.
[InitializeOnLoad]
public static class FirstPersonCheck
{
    const string Key="Dungeon.FirstPersonCheck";
    const int Layer=31;
    // The palm lies on the handle; past this it holds air.
    public const float HoldGap=.015f;
    // How far a wrist is bent, as a share of what is easy for it (1: 48 degrees to the palm, 55 to the back, 25 to the thumb, 45 to the little finger): at rest, going into
    // a blow, in it, and as it runs out; a body leans 15 cm into one.
    const float WristMost=1.1f,WristInto=1.3f,WristBlow=1.6f,WristAfter=1.6f,LeanMost=.15f,EdgeMost=35;
    // One frame at 60 a second. The fastest hands there are, a boxer's, go about 9 metres a second: 15 cm. A quick sword is turned about
    // 2700 degrees a second at the wrist: 45 degrees. More than that in one frame is a jump, not a movement.
    // A punch and the hand that lets an arrow go are meant to be quicker than the eye: up to 27 cm (16 metres a second).
    const float StepMost=.15f,StepFast=.27f,TurnMost=45;
    // Thrusts with a staff in one hand and with a mace go in on a slant: neither has a point to lead with.
    const float PointBlunt=40;
    const float RateMost=.02f;

    static Action everyFrame;
    static IEnumerator job;static int frame=-1,checks,fails;
    static PlayerAttack p;static CombatController c;static Inventory bag;static Health hp;static Camera own;
    static StarterAssets.StarterAssetsInputs pad;static StarterAssets.FirstPersonController motor;
    static FirstPersonViewModel view;static ItemDefinition[] all;static Vector3 home;static RenderTexture mask;
    static readonly List<string> thrown=new();
    static FirstPersonCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    public static void Run()=>Begin("combat moves rates life scenes cost");
    public static void Combat()=>Begin("combat");
    public static void Moves()=>Begin("moves");
    public static void Rates()=>Begin("rates");
    public static void Life()=>Begin("life");
    public static void Grips()=>Begin("grips");
    public static void Scenes()=>Begin("scenes");
    public static void Cost()=>Begin("cost");
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || frame==Time.frameCount)return;
        frame=Time.frameCount;
        try{everyFrame?.Invoke();if(job==null){Application.logMessageReceived+=Heard;job=Steps();}if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetString(Key,"");EditorApplication.update-=Tick;Application.logMessageReceived-=Heard;Time.captureDeltaTime=0;Time.timeScale=1;
        Debug.Log($"FPCHECK results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static void Heard(string text,string stack,LogType type){if(type is LogType.Exception or LogType.Assert)thrown.Add(text+" @ "+string.Join(" < ",stack.Split('\n').Where(s=>s.Trim()!="").Take(3)));}
    static void Ok(bool pass,string what){checks++;if(!pass)fails++;Debug.Log((pass?"FPCHECK PASS ":"FPCHECK FAIL ")+what);}
    static void Note(string what)=>Debug.Log("FPCHECK note "+what);
    static string Arg(string name){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:null;}
    static bool Flag(string name)=>Array.IndexOf(Environment.GetCommandLineArgs(),name)>=0;
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static string Cm(float v)=>(v*100).ToString("0.0",CultureInfo.InvariantCulture);

    static IEnumerator Steps()
    {
        string was=CharacterSkills.StorageKey,vault=SaveVault.FolderOverride;bool saves=SaveVault.Enabled;
        SaveVault.FolderOverride=Path.Combine(Path.GetTempPath(),"DungeonFirstPersonCheck");SaveVault.Enabled=false;
        CharacterSkills.UseStore("Dungeon.FirstPersonCheck.Character");CharacterSkills.ResetCharacter();
        for(int i=0;i<12;i++)CharacterSkills.AwardCampaign("first-person-check-"+i,6,out _);
        for(int i=0;i<60;i++){var add=new int[CharacterStats.Count];add[i%add.Length]=1;CharacterSkills.Allocate(add,out _);}
        for(int i=0;i<200;i++){var add=new int[CharacterStats.Count];add[i%2==0?(int)CharacterStats.Attribute.Strength:(int)CharacterStats.Attribute.Dexterity]=1;if(!CharacterSkills.Allocate(add,out _))break;}
        try
        {
            Time.captureDeltaTime=1/60f;
            foreach(var _ in Meet())yield return null;
            string mode=SessionState.GetString(Key,"");
            foreach(var (name,part) in new (string,Func<IEnumerator>)[]{("combat",CombatRun),("moves",MovesRun),("rates",RatesRun),("life",LifeRun),("grips",GripsRun),("scenes",ScenesRun),("cost",CostRun)})
            {
                if(!mode.Contains(name))continue;
                int before=thrown.Count;var run=part();
                while(true)
                {
                    bool more;try{more=run.MoveNext();}catch(Exception e){Debug.LogException(e);Ok(false,$"the {name} part stopped: {e.GetType().Name} {e.Message}");break;}
                    if(!more)break;yield return null;
                }
                var mine=thrown.Skip(before).Distinct().ToArray();
                Ok(mine.Length==0,$"{name}: no exception was thrown ({thrown.Count-before})"+(mine.Length>0?": "+string.Join(" | ",mine.Take(4)):""));
            }
        }
        finally{ControlBindings.SimClear();CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);SaveVault.FolderOverride=vault;SaveVault.Enabled=saves;}
    }
    // Finds the player of the scene that is open and stands them on an open floor.
    static IEnumerable<object> Meet(bool floor=true)
    {
        for(float until=Time.realtimeSinceStartup+90;!(p=Object.FindAnyObjectByType<PlayerAttack>()) && Time.realtimeSinceStartup<until;)yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        foreach(var s in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))s.enabled=false;
        c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();pad=p.GetComponent<StarterAssets.StarterAssetsInputs>();motor=p.GetComponent<StarterAssets.FirstPersonController>();
        own=p.playerCamera?p.playerCamera:Camera.main;view=own.GetComponentInChildren<FirstPersonViewModel>(true);bag.bonusMaxWeight+=500;
        own.aspect=16/9f;
        all=new[]{"Armory","Loadout"}.SelectMany(x=>Resources.LoadAll<ItemDefinition>(x)).Distinct().OrderBy(d=>d.name).ToArray();
        if(!mask)mask=new RenderTexture(320,180,24);
        if(!floor)yield break;
        home=new Vector3(300,.05f,300);
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.transform.position=new Vector3(300,-.5f,300);g.transform.localScale=new Vector3(120,1,120);
        Home();foreach(var _ in Wait(.6f))yield return null;
        for(int i=0;i<60 && view.Arms==null;i++)yield return null;
    }
    static void Home()
    {
        pad.MoveInput(Vector2.zero);pad.SprintInput(false);pad.JumpInput(false);motor.CrouchInput(false);ControlBindings.SimClear();c.SetGuardInput(false);
        var shell=p.GetComponent<CharacterController>();shell.enabled=false;p.transform.SetPositionAndRotation(home,Quaternion.identity);shell.enabled=true;
        motor.NudgeView(0,-motor.ViewPitch);
    }

    // ---- the running game --------------------------------------------------------------------------------------------------
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static void Put(string name,object v)
    {
        var f=typeof(CombatController).GetField(name,Any)??typeof(CombatController).GetField($"<{name}>k__BackingField",Any);
        if(f==null)throw new MissingFieldException("CombatController."+name);
        f.SetValue(c,v);
    }
    static IEnumerable<object> Free(){for(float until=Time.time+4;!c.CanInteract && Time.time<until;)yield return null;c.RestoreStamina(1000);}
    static int Give(ItemDefinition d,int n=1){bag.AddItem(n>1?d.Create(n):d.Create());return bag.items.FindLastIndex(i=>i.definition==d && !i.equipped);}
    static ItemDefinition Def(string name)=>all.FirstOrDefault(x=>x.name==name);
    static IEnumerable<object> Hold(string name)
    {
        var d=Def(name);if(!d){Ok(false,"no item called "+name);yield break;}
        if(!string.IsNullOrEmpty(d.ammo) && all.FirstOrDefault(x=>x.id==d.ammo) is ItemDefinition shot && shot)Give(shot,20);
        var slot=d.slot==GearSlot.OffHand?GearSlot.OffHand:GearSlot.MainHand;int at=Give(d);if(at<0){Ok(false,"could not carry "+name);yield break;}
        if(slot==GearSlot.OffHand)bag.items[at].offHand=true;
        for(float until=Time.time+3;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,slot);yield return null;}
    }
    // One of each handling, and what the other hand may carry beside it. hands: which grip is asked for.
    static readonly (string kit,int hands,string handling)[] Kits=
    {
        ("ArmoryIronSword",1,"sword"),("ArmoryIronRapier",1,"rapier"),("Dirk",1,"dagger"),("Dagger",0,"pair"),("ArmoryIronMace",1,"blunt"),
        ("ArmoryIronLongsword",2,"twosword"),("ArmoryIronGreatsword",2,"great"),("ArmoryIronBattleaxe",2,"haft"),("ArmoryIronSpear",2,"spear"),("ArmoryIronSpear",1,"spearone"),
        ("ArmoryApprenticeStaff",1,"staff"),("ArmoryApprenticeStaff",2,"stafftwo"),("Longbow",0,"bow"),("HeavyCrossbow",0,"crossbow"),("ConduitWand",1,"charm"),("",0,"fists"),("Claws",0,"fists"),
        ("ArmoryIronSword+ArmoryWoodenShield",1,"sword"),("ArmoryIronSword+Torch",1,"sword"),
    };
    static IEnumerable<(string kit,int hands,string handling)> Chosen(string[] few=null)
    {
        var only=Arg("-only")?.Split(',');
        return Kits.Where(k=>only!=null?only.Any(o=>o.Equals(k.handling,StringComparison.OrdinalIgnoreCase) || k.kit!="" && k.kit.IndexOf(o,StringComparison.OrdinalIgnoreCase)>=0):few==null || few.Contains(k.handling));
    }
    static string Named((string kit,int hands,string handling) k)=>(k.kit==""?"bare hands":k.kit.Replace("Armory",""))+$" [{k.handling}]";
    static IEnumerable<object> Kit((string kit,int hands,string handling) k)
    {
        Home();foreach(var _ in Free())yield return null;
        bag.ClearItems();foreach(var _ in Wait(.35f))yield return null;
        foreach(var n in k.kit.Split('+',StringSplitOptions.RemoveEmptyEntries))foreach(var _ in Hold(n))yield return null;
        foreach(var _ in Wait(.5f))yield return null;foreach(var _ in Free())yield return null;
        var e=bag.items.FirstOrDefault(i=>i.equipped && i.definition && i.definition.slot!=GearSlot.OffHand && i.definition.category==ItemKind.Weapon);
        if(e!=null && k.hands>0 && c.HeldTwoHanded!=(k.hands==2)){e.twoHands=k.hands==2;e.gripSet=true;bag.GripCommit();}
        foreach(var _ in Wait(1.2f))yield return null;foreach(var _ in Free())yield return null;
        if(view.Held.name!=k.handling)Ok(false,$"{Named(k)}: is shown as {view.Held.name} (moveset {(c.Style?c.Style.name:"-")}, both hands {c.HeldTwoHanded})");
    }
    static IEnumerable<(string slot,AttackDefinition a)> Of(CombatMoveset m)
    {
        m.Normalize();
        for(int i=0;i<(m.combo?.Length??0);i++)yield return ($"combo{i+1}",m.combo[i]);
        yield return ("heavy",m.heavy);yield return ("rushLight",m.rushLight);yield return ("rushHeavy",m.rushHeavy);
        if(m.moves!=null)foreach(var a in m.moves)yield return (a==null?"":a.context.ToString(),a);
    }
    static bool Real(AttackDefinition a)=>a!=null && !string.IsNullOrEmpty(a.id) && !string.IsNullOrEmpty(a.clip);
    // Starts any blow from where the body stands: an ordinary press is accepted, then exchanged for this one on its first frame.
    static bool Force(AttackDefinition a)
    {
        c.RestoreStamina(1000);if(!c.Request(false))return false;
        Put("Attack",a);Put("Context",AttackContext.Standing);Put("Direction",a.direction);Put("ComboIndex",a.heavy?-1:0);Put("DeepClip","Deep_"+a.clip);Put("AimClip","High_"+a.clip);
        Put("duration",a.duration/Mathf.Clamp(c.Held.speed,.2f,3));Put("momentumLive",false);Put("owed",false);return true;
    }

    // ---- reading the view, for this trial and for others ----------------------------------------------------------------------
    // The view's own copy of something the body holds.
    public static Transform Copy(FirstPersonViewModel v,Transform source)
    {
        if(!v || !source)return null;
        foreach(Transform t in v.transform)if(t.gameObject.activeInHierarchy && t.name==source.name+" (own view)")return t;
        return null;
    }
    // What the view measured of a weapon when it was taken up (kept by FirstPersonGrip, so this only looks it up).
    public static FirstPersonGrip Grip(ItemDefinition d,Transform source)=>FirstPersonGrip.Of(d,source,Vector3.forward,.0175f);
    // The skin of the palm where a handle crosses it, by the bones as they are drawn.
    public static Vector3 Palm(FirstPersonArms arms,int side){var a=arms.Of(side);return arms.Point(a.hand,a.knuckles-a.fingers*.009f-a.back*a.palm);}
    // How far a palm is from a handle's middle line beyond the handle's own half thickness; past: how far beyond the ends of the weapon, 0 when on it.
    public static float Gap(FirstPersonArms arms,int side,Transform copy,FirstPersonGrip g,out float past)
    {
        var q=copy.localRotation;var line=q*Vector3.up;var d=Palm(arms,side)-(copy.localPosition+q*g.On(0));
        float y=Vector3.Dot(d,line);past=Mathf.Max(0,Mathf.Max(g.bottom-y,y-g.top));
        return (d-line*y).magnitude-g.radius;
    }
    public static bool InPicture(Camera cam,Transform t){var v=cam.WorldToViewportPoint(t.position);return v.z>0 && v.x>0 && v.x<1 && v.y>0 && v.y<1;}
    static Renderer[] Parts()=>!view || !view.isActiveAndEnabled?new Renderer[0]:view.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && r is SkinnedMeshRenderer or MeshRenderer).ToArray();
    static string Drawn(){var q=Parts();return q.Length==0?"nothing":string.Join(", ",q.Select(r=>r.name));}
    // The parts of the view in flat colours: the share of the picture, and of its middle fifth each way, that arms and held things cover.
    static (float arms,float held,float armsMid,float heldMid) Cover()
    {
        var parts=Parts();if(parts.Length==0)return default;
        var px=Paint(parts);
        int a=0,h=0,am=0,hm=0,mid=0;
        for(int i=0;i<px.Length;i++)
        {
            float u=(i%mask.width+.5f)/mask.width,v=(i/mask.width+.5f)/mask.height;bool inside=u>.4f && u<.6f && v>.4f && v<.6f;if(inside)mid++;
            if(px[i].r>100){a++;if(inside)am++;}else if(px[i].g>100){h++;if(inside)hm++;}
        }
        return (100f*a/px.Length,100f*h/px.Length,100f*am/mid,100f*hm/mid);
    }
    // Only these, as the player's own camera draws them: what has a skeleton red, the rest green, on black.
    static Color32[] Paint(Renderer[] parts,float lens=0)
    {
        Material Flat(Color k){var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.SetColor("_BaseColor",k);m.SetFloat("_Cull",0);return m;}
        Material red=Flat(Color.red),green=Flat(Color.green);
        var skins=parts.Select(r=>r.sharedMaterials).ToArray();var layers=parts.Select(r=>r.gameObject.layer).ToArray();var data=own.GetUniversalAdditionalCameraData();
        var (m0,f0,b0,post,keep,hdr,fog)=(own.cullingMask,own.clearFlags,own.backgroundColor,data.renderPostProcessing,own.targetTexture,own.allowHDR,RenderSettings.fog);float lensWas=own.fieldOfView;if(lens>0)own.fieldOfView=lens;
        try
        {
            for(int i=0;i<parts.Length;i++){parts[i].gameObject.layer=Layer;parts[i].sharedMaterials=Enumerable.Repeat(parts[i] is SkinnedMeshRenderer?red:green,skins[i].Length).ToArray();}
            own.cullingMask=1<<Layer;own.clearFlags=CameraClearFlags.SolidColor;own.backgroundColor=Color.black;data.renderPostProcessing=false;own.allowHDR=false;own.targetTexture=mask;RenderSettings.fog=false;own.Render();
        }
        finally
        {
            (own.cullingMask,own.clearFlags,own.backgroundColor,data.renderPostProcessing,own.targetTexture,own.allowHDR,RenderSettings.fog)=(m0,f0,b0,post,keep,hdr,fog);own.fieldOfView=lensWas;
            for(int i=0;i<parts.Length;i++){parts[i].sharedMaterials=skins[i];parts[i].gameObject.layer=layers[i];}
        }
        RenderTexture.active=mask;var x=new Texture2D(mask.width,mask.height,TextureFormat.RGB24,false);x.ReadPixels(new Rect(0,0,mask.width,mask.height),0,0);x.Apply();RenderTexture.active=null;
        var px=x.GetPixels32();Object.Destroy(x);Object.Destroy(red);Object.Destroy(green);
        return px;
    }
    // What of the player's body and gear, the view's own arms apart, the own camera draws: which parts, and how much of the picture.
    static (string[] parts,float share) Body(float lens)
    {
        var all=p.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && r is SkinnedMeshRenderer or MeshRenderer && !(view && r.transform.IsChildOf(view.transform))).ToArray();var drawn=new List<string>();
        // Asked last, when everybody has hidden or shown what is theirs for this camera.
        void Ask(UnityEngine.Rendering.ScriptableRenderContext x,Camera cam){if(cam==own)foreach(var r in all)if(!r.forceRenderingOff && r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)drawn.Add(r.name);}
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=Ask;
        try{var px=Paint(all,lens);return (drawn.Distinct().ToArray(),100f*px.Count(x=>x.r>60 || x.g>60)/px.Length);}
        finally{UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=Ask;}
    }

    // ---- one frame's look, and the worst of many ------------------------------------------------------------------------------
    static readonly Dictionary<string,(float v,string at)> worst=new();
    static void W(string key,float v,string at){if(!worst.TryGetValue(key,out var w) || v>w.v)worst[key]=(v,at);}
    static float V(string key)=>worst.TryGetValue(key,out var w)?w.v:0;
    static string At(string key)=>worst.TryGetValue(key,out var w)?w.at:"never seen";
    static readonly List<string> over=new();
    static int lookedAt=-9;static readonly Vector3[] lastWrist=new Vector3[2];static AttackDefinition lastBlow;static bool lastActive;
    static readonly Transform[] lastCopy=new Transform[2];static readonly Quaternion[] lastTurn=new Quaternion[2];static readonly Vector3[] lastTip=new Vector3[2];
    static readonly List<float> edges=new(),points=new();static int joinedSeen,joinedFree;
    // A blade that strikes the floor is thrown back by it: for that moment its edge does not lead, and is not meant to.
    static MeleeContact floorOf;static float floored=-9;static void Floor(Collider what,Vector3 at)=>floored=Time.time;
    static void Look(string where)
    {
        if(floorOf!=c.Contact){if(floorOf!=null)floorOf.Ground-=Floor;floorOf=c.Contact;if(floorOf!=null)floorOf.Ground+=Floor;}
        var arms=view.Arms;
        if(arms==null || !arms.Skin.enabled || !view.isActiveAndEnabled){lookedAt=-9;return;}
        bool runs=lookedAt==Time.frameCount-1;lookedAt=Time.frameCount;
        var a=c.Attack;bool active=a!=null && c.Phase==CombatPhase.Active;
        string at=where+(a!=null?$" {a.clip} {c.Progress:0.00}":c.Phase!=CombatPhase.Ready?" "+c.Phase:"");
        var arts=WeaponArts.Of(c);bool pair=c.Weapon && c.Weapon.paired && arts && arts.Twin && arts.Twin.gameObject.activeInHierarchy;
        var source=new[]{pair?arts.Twin:c.Contact?.OffModel,c.Weapon?c.Contact?.Model:null};var item=new[]{pair?c.Weapon:c.Contact?.OffItem,c.Weapon};
        for(int s=0;s<2;s++)
        {
            var arm=arms.Of(s);string side=s==0?"left":"right";var copy=Copy(view,source[s]);
            bool joined=s==0 && view.Held.joined && !copy && c.Weapon;
            if(joined){joinedSeen++;if(view.OffHandFree){joinedFree++;joined=false;}}
            var on=joined?Copy(view,source[1]):copy;var what=joined?item[1]:item[s];
            var g=on && what?Grip(what,source[joined?1:s]):null;
            // A shield's bar and a lantern's ring are not handles the grip has measured.
            bool fist=g!=null && g.handle && !(s==0 && !joined && !pair && (c.Contact.Shielding || c.Contact.Carried==LightKind.Lantern));
            if(fist)
            {
                float gap=Gap(arms,s,on,g,out float past);
                W(joined?"gap2":"gap",gap,$"{side} {at}");
                if(gap>HoldGap || past>.005f)Over($"{side} palm {Cm(gap)} cm off the handle, {Cm(past)} cm past its end at {at}");
            }
            if(on || InPicture(own,arms.Bones[arm.hand]))
            {
                bool blow=a!=null || where.EndsWith("after");float wrist=!blow?where.StartsWith("into")?WristInto:WristMost:a==null || c.Progress>a.active.y?WristAfter:WristBlow;
                W("bent "+side,arm.strain,at);W(blow?"lean":"lean hold",arm.short_,$"{side} {at}");
                if(arm.strain>wrist && side=="right")Debug.Log($"FPTRACE {(c.Weapon?c.Weapon.name:"")} {at} wrist: {view.Trace}");
                if(arm.strain>wrist)Over($"{side} wrist {arm.strain:0.00} (over {wrist:0.00}) at {at}");
                if(arm.short_>LeanMost)Over($"{side} arm leans in {Cm(arm.short_)} cm at {at}");
            }
            // The arm stops at the shoulder: that end is never to be seen.
            float open=OpenEnd(s);W("open",open,$"{side} {at}");
            if(open>0)Over($"{open*100:0.0}% of the open end of the {side} arm is in the picture at {at}");
            if(runs)
            {
                float step=(arm.wristAt-lastWrist[s]).magnitude;W("step",step,$"{side} {at}");
                bool quick=a!=null && FirstPersonMove.Of(a).kind==FirstPersonMove.Kind.Punch || arts && arts.HoldsBow && where.StartsWith("loosed");
                if(step>(quick?StepFast:StepMost))Over($"{side} hand jumps {Cm(step)} cm at {at}");
            }
            lastWrist[s]=arm.wristAt;
            if(!copy || g==null){lastCopy[s]=null;continue;}
            var q=copy.localRotation;var line=q*Vector3.up;var tip=copy.localPosition+q*g.On(g.top);
            if(runs && lastCopy[s]==copy)
            {
                float turn=Quaternion.Angle(lastTurn[s],q);W("turn",turn,$"{side} {at}");
                if(turn>TurnMost && s==1)Debug.Log($"FPTRACE {(c.Weapon?c.Weapon.name:"")} {at} turn {turn:0}: {view.Trace}");
                if(turn>TurnMost)Over($"{side} weapon turns {turn:0} degrees in a frame at {at}");
                bool strikes=Time.time-floored>.12f && active && lastActive && a==lastBlow && (a.source==StrikeSource.LeftHand)==(s==0) && a.source is StrikeSource.Equipped or StrikeSource.LeftHand;
                if(strikes)
                {
                    var kind=FirstPersonMove.Of(a).kind;var was=lastTurn[s]*Vector3.up;var swept=line-was;float dt=Mathf.Max(1e-4f,Time.deltaTime);
                    // Slower than this the blade is not cutting but stopping, and which way it goes means nothing.
                    if(kind==FirstPersonMove.Kind.Cut && swept.magnitude/dt>2)
                    {
                        float off=Vector3.Angle(q*g.edge+lastTurn[s]*g.edge,swept);edges.Add(off);if(off>EdgeMost && s==1)Debug.Log($"FPTRACE {(c.Weapon?c.Weapon.name:"")} {at} edge {off:0} at {swept.magnitude/dt:0.0}/s, lands {a.active.x:0.00}-{a.active.y:0.00}, {view.Trace}");W("edge",off,at);
                    }
                    if(kind==FirstPersonMove.Kind.Thrust && (tip-lastTip[s]).magnitude/dt>.8f)
                    {
                        float off=Vector3.Angle(line+was,tip-lastTip[s]);points.Add(off);W("point",off,at);
                    }
                }
            }
            lastCopy[s]=copy;lastTurn[s]=q;lastTip[s]=tip;
        }
        lastBlow=a;lastActive=active;
    }
    // The last centimetre and a half of each upper arm at its shoulder, and how much of it is before the lens and inside the picture.
    static readonly (BoneWeight w,Vector3 at)[][] rims=new (BoneWeight,Vector3)[2][];static SkinnedMeshRenderer rimOf;static Matrix4x4[] rimBinds;
    static Vector3 Skinned(BoneWeight w,Vector3 at)
    {
        var bones=view.Arms.Bones;Vector3 P(int b,float k)=>k<=0?Vector3.zero:bones[b].TransformPoint(rimBinds[b].MultiplyPoint3x4(at))*k;
        return P(w.boneIndex0,w.weight0)+P(w.boneIndex1,w.weight1)+P(w.boneIndex2,w.weight2)+P(w.boneIndex3,w.weight3);
    }
    static float OpenEnd(int side)
    {
        var skin=view.Arms.Skin;
        if(rimOf!=skin)
        {
            rimOf=skin;var m=skin.sharedMesh;rimBinds=m.bindposes;var v=m.vertices;var weights=m.boneWeights;
            for(int s=0;s<2;s++)
            {
                var a=view.Arms.Of(s);var up=(a.shoulderAt-a.elbowAt).normalized;
                var arm=Enumerable.Range(0,v.Length).Where(i=>weights[i].boneIndex0==a.upper).Select(i=>(i,h:Vector3.Dot(view.transform.InverseTransformPoint(Skinned(weights[i],v[i])),up))).ToArray();
                float top=arm.Length>0?arm.Max(x=>x.h):0;rims[s]=arm.Where(x=>x.h>top-.015f).Select(x=>(weights[x.i],v[x.i])).ToArray();
            }
            Note($"the shoulder ends of the arms: {rims[0].Length} and {rims[1].Length} vertices");
        }
        var set=rims[side];if(set.Length==0)return 1;
        int seen=0;foreach(var (w,at) in set){var x=own.WorldToViewportPoint(Skinned(w,at));if(x.z>own.nearClipPlane && x.x>0 && x.x<1 && x.y>0 && x.y<1)seen++;}
        return seen/(float)set.Length;
    }
    static void Over(string s){if(over.Count<2000)over.Add(s);}
    static bool Good(string word)=>!over.Any(o=>o.Contains(word));
    // How many frames, and one of each kind: the blow it happens in, once.
    static string Bad(string word)
    {
        var b=over.Where(o=>o.Contains(word)).ToArray();if(b.Length==0)return "";
        var kinds=b.GroupBy(o=>Regex.Replace(o,@"[\d.]+","#")).OrderByDescending(g=>g.Count()).Select(g=>$"{g.OrderByDescending(Size).First()} ({g.Count()} frames)").ToArray();
        return $": {b.Length} frames, {string.Join("; ",kinds.Take(9))}"+(kinds.Length>9?$" and {kinds.Length-9} more":"");
    }
    static float Size(string o){var m=Regex.Match(o,@"[\d.]+");return m.Success && float.TryParse(m.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out var v)?v:0;}
    static IEnumerable<object> Watch(string where,float s){for(float end=Time.time+s;Time.time<end;){Look(where);yield return null;}}

    // ---- every handling, every blow -------------------------------------------------------------------------------------------
    static IEnumerator MovesRun()
    {
        Note($"field of view {own.fieldOfView:0.#}, the arms' lens {GameSettings.ViewLens:0.#}, scale {view.transform.localScale}");
        float bentAll=0;string bentAt="";
        foreach(var k in Chosen())
        {
            foreach(var _ in Kit(k))yield return null;
            string n=Named(k);worst.Clear();over.Clear();joinedSeen=joinedFree=0;lookedAt=-9;
            // Ready. Bare hands are raised by a first blow.
            if(!c.Weapon){c.Request(false);foreach(var _ in Free())yield return null;foreach(var _ in Wait(.5f))yield return null;}
            foreach(var _ in Watch("ready",.8f))yield return null;
            var cover=Cover();
            Ok(cover.armsMid<=0 && cover.arms>0,$"{n}: the middle fifth of the picture is clear of the arms at rest ({cover.armsMid:0.0}% of it; arms cover {cover.arms:0.0}% of the picture; what is held {cover.held:0.0}%, and {cover.heldMid:0.0}% of the middle)");
            var arts=WeaponArts.Of(c);bool bow=arts && arts.HoldsBow;int blows=0;
            if(c.Weapon && !Grip(c.Weapon,c.Contact.Model).handle && !bow)Note($"{n}: has no handle for a fist, so no palm is measured on it");
            if(c.Contact?.OffItem && !Grip(c.Contact.OffItem,c.Contact.OffModel).handle && !c.Contact.Shielding)Note($"{n}: what the other hand carries is taken as something without a handle, so no palm is measured on it");
            if(!bow)
            {
                c.SetGuardInput(true);foreach(var _ in Watch("guard",.7f))yield return null;if(!c.Guarding)Note($"{n}: no guard ({c.LastSignal})");
                c.SetGuardInput(false);foreach(var _ in Watch("guard let down",.5f))yield return null;
            }
            pad.MoveInput(Vector2.up);pad.SprintInput(true);foreach(var _ in Watch("run",1.3f))yield return null;
            pad.MoveInput(Vector2.zero);pad.SprintInput(false);foreach(var _ in Watch("run stopped",.6f))yield return null;
            Home();foreach(var _ in Wait(.5f))yield return null;foreach(var _ in Free())yield return null;
            var table=new List<string>();
            if(bow)
            {
                ControlBindings.SimPress(ControlAction.Aim);foreach(var _ in Watch("aim",.4f))yield return null;
                c.Press();foreach(var _ in Watch("draw",2.4f))yield return null;float drawn=arts.Charge;c.Release();foreach(var _ in Watch("loosed",.4f))yield return null;
                ControlBindings.SimRelease(ControlAction.Aim);foreach(var _ in Watch("aim let go",.5f))yield return null;
                c.Press();foreach(var _ in Watch("draw from the hip",1.2f))yield return null;c.Release();foreach(var _ in Watch("loosed from the hip",.6f))yield return null;
                Ok(drawn>.6f,$"{n}: was drawn to be looked at (draw {drawn:0.00})");blows=arts.Loosed;
            }
            else
            {
                var style=c.Style;var done=new HashSet<string>();var wrong=new List<string>();int cuts=0,thrusts=0;
                foreach(var (slot,a) in Of(style))
                {
                    if(!Real(a) || !done.Add(a.clip+a.source+a.active))continue;
                    foreach(var _ in Free())yield return null;foreach(var _ in Watch("ready",.35f))yield return null;
                    if(!Force(a)){wrong.Add($"{slot} {a.clip} was refused");continue;}
                    edges.Clear();points.Clear();blows++;
                    while(c.Attack==a){Look(slot);yield return null;}
                    foreach(var _ in Watch(slot+" "+a.clip+" after",.3f))yield return null;
                    var kind=FirstPersonMove.Of(a).kind;
                    if(kind is FirstPersonMove.Kind.Cut or FirstPersonMove.Kind.Thrust)
                    {
                        bool cut=kind==FirstPersonMove.Kind.Cut;var l=cut?edges:points;string what=cut?"edge":"point";if(cut)cuts++;else thrusts++;
                        if(l.Count==0)wrong.Add($"{slot} {a.clip}: the {what} was never seen moving while it could land");
                        else{table.Add($"{a.clip} {what} {l.Max():0}");float most=!cut && (k.handling=="staff" || k.handling=="blunt")?PointBlunt:EdgeMost;if(l.Max()>most)wrong.Add($"{slot} {a.clip} {what} {l.Max():0} off (mean {l.Average():0}, {l.Count(e=>e>most)} of {l.Count} frames)");}
                    }
                    // An execution is the body's own movement seen from the eye; it is measured for the rest, not for how its edge lies.
                    else if(kind==FirstPersonMove.Kind.Body && a.context!=AttackContext.Execution)wrong.Add($"{slot} {a.clip}: has no movement of its own in the view");
                    foreach(var _ in Free())yield return null;Home();yield return null;yield return null;lookedAt=-9;
                }
                if(cuts+thrusts>0 || wrong.Count>0)Ok(wrong.Count==0,$"{n}: edge or point leads in {cuts} cuts and {thrusts} thrusts while they can land (worst {Mathf.Max(V("edge"),V("point")):0} degrees: {(V("edge")>=V("point")?At("edge"):At("point"))})"+(wrong.Count>0?": "+string.Join("; ",wrong):""));
                if(Flag("-blows"))Note($"{n} by blow, degrees off: {string.Join(", ",table)}");
                // Out of one thing into the next: a whole string of blows with the heavy at its end, and blows let go for a step, the guard, a feint.
                foreach(var _ in Free())yield return null;foreach(var _ in Wait(.3f))yield return null;
                int reached=0;c.Request(false);
                for(float until=Time.time+8;c.Attack!=null && Time.time<until;)
                {
                    c.RestoreStamina(1000);if(!c.Buffered && c.ComboIndex>=0)c.Request(c.ComboIndex==style.combo.Length-2);
                    reached=Mathf.Max(reached,c.ComboIndex<0?99:c.ComboIndex+1);Look("string");yield return null;
                }
                foreach(var _ in Watch("string ends",.4f))yield return null;
                if(style.combo.Length>1 && reached<2)Note($"{n}: the string of blows did not go on");
                foreach(var (name,at,act) in new (string,float,Func<bool>)[]{("step",.12f,()=>c.Dodge(Vector2.left)),("step late",.2f,()=>c.Dodge(Vector2.down)),("guard",.15f,()=>{c.SetGuardInput(false);c.SetGuardInput(true);return c.Guarding;}),("feint",.18f,()=>c.Feint())})
                {
                    Home();foreach(var _ in Free())yield return null;foreach(var _ in Wait(.5f))yield return null;lookedAt=-9;
                    if(!c.Request(false))continue;bool did=false;
                    for(float until=Time.time+.5f;Time.time<until && !did && c.Attack!=null;){Look("before "+name);if(c.Progress>=at)did=act();yield return null;}
                    if(!did)Note($"{n}: a blow could not be left for {name}");
                    foreach(var _ in Watch("into "+name,.7f))yield return null;c.SetGuardInput(false);foreach(var _ in Watch("out of "+name,.4f))yield return null;
                }
            }
            // Put away and taken out again, and changed for another.
            Home();foreach(var _ in Free())yield return null;foreach(var _ in Wait(.4f))yield return null;lookedAt=-9;
            if(c.Weapon)
            {
                bag.ToggleDraw();foreach(var _ in Watch("put away",.9f))yield return null;foreach(var _ in Free())yield return null;lookedAt=-9;
                bag.ToggleDraw();foreach(var _ in Watch("taken out",.9f))yield return null;foreach(var _ in Free())yield return null;lookedAt=-9;
                bool joinedKit=view.Held.joined;int seen=joinedSeen,free=joinedFree;
                bag.Equip(Give(Def(k.kit.StartsWith("ArmoryIronDagger")?"ArmoryIronMace":"ArmoryIronDagger")),GearSlot.MainHand);foreach(var _ in Watch("changed",.9f))yield return null;
                (joinedSeen,joinedFree)=(seen,free);
                if(joinedKit)Ok(seen>0 && free<seen*.25f,$"{n}: the second hand is on the weapon for nearly all of it ({seen-free} of {seen} frames)");
            }
            if(worst.ContainsKey("gap") || worst.ContainsKey("gap2"))
                Ok(Good("palm"),$"{n}: every hand on a weapon is on its handle (its own hand at most {Cm(V("gap"))} cm beyond the handle"+(worst.ContainsKey("gap2")?$", the second hand {Cm(V("gap2"))} cm, free of it in {joinedFree} of {joinedSeen} frames":"")+")"+Bad("palm"));
            Ok(Good("wrist"),$"{n}: no wrist is strained past {WristMost:0.0} (1: {FirstPersonArms.Little:0} degrees to the little finger, {FirstPersonArms.Thumb:0} to the thumb, {FirstPersonArms.Flex:0} to the palm or {FirstPersonArms.Back:0} back), {WristBlow:0.0} in a blow and {WristAfter:0.00} as it runs out (left {V("bent left"):0.00} at {At("bent left")}; right {V("bent right"):0.00} at {At("bent right")})"+Bad("wrist"));
            Ok(Good("leans in"),$"{n}: the body leans no further than {Cm(LeanMost)} cm into what an arm reaches for (in blows {Cm(V("lean"))} cm: {At("lean")}; otherwise {Cm(V("lean hold"))} cm: {At("lean hold")})"+Bad("leans in"));
            Ok(Good("open end"),$"{n}: the open end of neither arm comes into the picture ({V("open")*100:0}% of its rim at most{(V("open")>0?": "+At("open"):"")})"+Bad("open end"));
            Ok(Good("jumps") && Good("turns"),$"{n}: nothing jumps through {blows} blows, a string of them, steps, guard, feint and changes of weapon (hand {Cm(V("step"))} cm in a frame at most: {At("step")}; weapon {V("turn"):0} degrees: {At("turn")})"+Bad("jumps")+Bad("turns"));
            foreach(var s in new[]{"left","right"})if(V("bent "+s)>bentAll){bentAll=V("bent "+s);bentAt=$"{n} {s} {At("bent "+s)}";}
        }
        Note($"the most any wrist was strained: {bentAll:0.00} ({bentAt})");
    }

    // ---- the fight without the view ----------------------------------------------------------------------------------------------
    struct Beat{public CombatPhase phase;public float progress,stamina;public int life;public string blow;}
    static IEnumerable<object> Fight(MonsterBrain mark,float near,List<Beat> into)
    {
        Home();foreach(var _ in Free())yield return null;foreach(var _ in Wait(1))yield return null;
        mark.transform.SetPositionAndRotation(home+Vector3.forward*(mark.Size+(c.Weapon?Mathf.Min(c.Weapon.reach,3):.9f)*near),Quaternion.Euler(0,180,0));Physics.SyncTransforms();
        // Looked at, or a shot goes over it.
        var box=mark.GetComponentsInChildren<Collider>().Where(x=>x.enabled && !x.isTrigger).Select(x=>x.bounds).Aggregate((x,y)=>{x.Encapsulate(y);return x;});var eye=own.transform.position;
        motor.NudgeView(0,Mathf.Atan2(eye.y-box.center.y,Vector3.ProjectOnPlane(box.center-eye,Vector3.up).magnitude)*Mathf.Rad2Deg-motor.ViewPitch);
        mark.Life.ConfigureState(50000,50000,false);c.RefillReserves();
        UnityEngine.Random.InitState(4711);var arts=WeaponArts.Of(c);if(arts)arts.dice=new System.Random(4711);
        void One()=>into.Add(new Beat{phase=c.Phase,progress=c.Progress,stamina=c.Stamina,life=mark.Life.CurrentHealth,blow=c.Attack?.clip??""});
        IEnumerable<object> For(int n){for(int i=0;i<n;i++){One();yield return null;}}
        if(arts && arts.HoldsBow){c.Press();foreach(var _ in For(90))yield return null;c.Release();foreach(var _ in For(60))yield return null;yield break;}
        c.Request(false);for(int i=0;i<240 && c.Attack!=null;i++){if(!c.Buffered && i%7==0)c.Request(false);One();yield return null;}
        foreach(var _ in For(30))yield return null;
        c.Request(true);foreach(var _ in For(150))yield return null;
        c.SetGuardInput(true);foreach(var _ in For(25))yield return null;
        hp.ReceiveHit(new CombatImpact(mark.transform,p.transform.position+Vector3.up,"fpcheck","trial",10,.3f,0,null,-p.transform.forward));
        foreach(var _ in For(30))yield return null;c.SetGuardInput(false);foreach(var _ in For(15))yield return null;
        c.Request(false);foreach(var _ in For(6))yield return null;c.Dodge(Vector2.left);foreach(var _ in For(60))yield return null;
    }
    static string Compare(List<Beat> a,List<Beat> b,out int late,out float stamina,out int hits)
    {
        late=0;stamina=0;string first="";
        List<(string what,int at)> Turns(List<Beat> l){var t=new List<(string,int)>();for(int i=1;i<l.Count;i++)if(l[i].phase!=l[i-1].phase || l[i].blow!=l[i-1].blow)t.Add((l[i].phase+" "+l[i].blow,i));return t;}
        List<(int at,int hurt)> Blows(List<Beat> l){var t=new List<(int,int)>();for(int i=1;i<l.Count;i++)if(l[i].life!=l[i-1].life)t.Add((i,l[i-1].life-l[i].life));return t;}
        var p1=Turns(a);var p2=Turns(b);var h1=Blows(a);var h2=Blows(b);hits=h1.Count;
        if(p1.Count!=p2.Count){late=99;first+=$" {p1.Count} against {p2.Count} changes of phase;";}
        for(int i=0;i<Mathf.Min(p1.Count,p2.Count);i++)
        {
            if(p1[i].what!=p2[i].what){late=99;first+=$" {p1[i].what} against {p2[i].what};";break;}
            int d=Mathf.Abs(p1[i].at-p2[i].at);if(d>late){late=d;first+=$" {p1[i].what} {d} frames apart;";}
        }
        if(h1.Count!=h2.Count){late=99;first+=$" {h1.Count} against {h2.Count} hits;";}
        for(int i=0;i<Mathf.Min(h1.Count,h2.Count);i++)
        {
            if(h1[i].hurt!=h2[i].hurt){late=99;first+=$" hit {i+1} for {h1[i].hurt} against {h2[i].hurt};";}
            late=Mathf.Max(late,Mathf.Abs(h1[i].at-h2[i].at));
        }
        for(int i=0;i<Mathf.Min(a.Count,b.Count);i++)stamina=Mathf.Max(stamina,Mathf.Abs(a[i].stamina-b[i].stamina));
        return first;
    }
    static IEnumerator CombatRun()
    {
        hp.ConfigureState(50000,50000,false);
        foreach(var k in Chosen())
        {
            foreach(var _ in Kit(k))yield return null;
            var bow=WeaponArts.Of(c) && WeaponArts.Of(c).HoldsBow;
            // Near enough to be hit: how near differs with the weapon.
            float near=.6f;
            // Seen twice, to know how alike two runs are at all; then switched off; then with no view in the game.
            var runs=new List<List<Beat>>();
            foreach(var how in new[]{"seen","seen again","off","none"})
            {
                if(how=="off")view.gameObject.SetActive(false);
                if(how=="none")Object.Destroy(view.gameObject);
                // A new mark each time, that stands like a post: what the last run did to it, and where in its breath it is, would change what is hit.
                var mark=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,home+Vector3.forward*2,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
                foreach(var x in mark.GetComponentsInChildren<Animator>())x.enabled=false;
                yield return null;yield return null;mark.enabled=false;
                // The body's own breath too starts from one place.
                foreach(var x in p.GetComponentsInChildren<Animator>())if(x.isHuman)x.Play(x.GetCurrentAnimatorStateInfo(0).fullPathHash,0,0);
                var beats=new List<Beat>();foreach(var _ in Fight(mark,near,beats))yield return null;
                while(how=="seen" && beats[^1].life==beats[0].life && near>.2f)
                {
                    Note($"{Named(k)}: nothing hit from {near:0.00} of its reach ({c.Contact?.Reason}); again from nearer");near-=.12f;
                    beats.Clear();foreach(var _ in Fight(mark,near,beats))yield return null;
                }
                runs.Add(beats);
                Object.Destroy(mark.gameObject);
                if(how=="off")view.gameObject.SetActive(true);
                if(how=="none"){FirstPersonViewModel.Ensure(own);view=own.GetComponentInChildren<FirstPersonViewModel>(true);foreach(var _ in Wait(.2f))yield return null;}
            }
            var said=new List<string>();bool same=true;int landed=0;
            for(int i=1;i<4;i++)
            {
                string why=Compare(runs[0],runs[i],out int late,out float st,out landed);
                // A timer read off the running clock may fall on either side of one frame; stamina may then differ by what a frame gives back.
                bool good=late<=1 && st<1.2f;same&=good;said.Add($"{new[]{"","seen again","switched off","no view"}[i]} {late} frames, stamina {st:0.00}{(good?"":" !"+why)}");
            }
            Ok(same && landed>0 && runs[0].Count>50,$"{Named(k)}: phases, hits ({landed} for {runs[0][0].life-runs[0][^1].life}) and stamina are the same whatever is shown, over {runs[0].Count} frames; furthest apart: {string.Join("; ",said)}");
            yield return null;
        }
    }

    // ---- frame rates -----------------------------------------------------------------------------------------------------------------
    static IEnumerator RatesRun()
    {
        float most=0;string mostAt="";
        foreach(var k in Chosen(new[]{"sword","pair","twosword","great","haft","spear","stafftwo","fists"}).Where(k=>!k.kit.Contains("+")))
        {
            foreach(var _ in Kit(k))yield return null;
            if(!c.Weapon){c.Request(false);foreach(var _ in Free())yield return null;}
            // When a blade knocks on the floor is for the strike to say, not the view: that knock is left out.
            if(c.Contact!=null)c.Contact.Ground-=(Action<Collider,Vector3>)Delegate.CreateDelegate(typeof(Action<Collider,Vector3>),view,typeof(FirstPersonViewModel).GetMethod("Struck",Any));
            var style=c.Style;var bad=new List<string>();float here=0,exact=0;string hereAt="";
            var tries=new List<(string name,AttackDefinition a)>{(style.combo[0].clip,style.combo[0])};
            if(style.combo.Length>1)tries.Add((style.combo[1].clip,style.combo[1]));
            tries.Add(("heavy "+style.heavy.clip,style.heavy));if(Real(style.rushLight))tries.Add((style.rushLight.clip,style.rushLight));
            tries.Add(("guard",null));
            foreach(var (name,a) in tries)
            {
                var runs=new Dictionary<int,List<(float t,float at,Vector3 l,Vector3 r)>>();var how=new Dictionary<int,List<string>>();
                foreach(int fps in new[]{144,60,30})
                {
                    Time.captureDeltaTime=1/60f;foreach(var _ in Free())yield return null;Home();foreach(var _ in Wait(1.2f))yield return null;c.RestoreStamina(1000);
                    // Bare hands would be let down by now.
                    if(!c.Weapon)Put("readyUntil",Time.time+5);
                    Time.captureDeltaTime=1f/fps;for(int i=0;i<8;i++)yield return null;
                    float zero=Time.time;var took=new List<(float,float,Vector3,Vector3)>();var said=how[fps]=new List<string>();void Add(float t){took.Add((t,Time.time-zero,view.Arms.Left.wristAt,view.Arms.Right.wristAt));said.Add(view.Trace);}
                    if(a==null){float from=Time.time;c.SetGuardInput(true);Add(0);while(Time.time-from<.6f){yield return null;Add(Time.time-from);}c.SetGuardInput(false);}
                    else{if(!Force(a)){bad.Add(name+" refused");break;}while(c.Attack==a){yield return null;if(c.Attack==a)Add(c.Progress);}}
                    runs[fps]=took;
                }
                Time.captureDeltaTime=1/60f;
                if(runs.Count<3)continue;
                var fine=runs[144];
                foreach(int fps in new[]{60,30})
                {
                    float off=0,offT=0,strict=0;int nth=-1;string side="";
                    foreach(var (t,_,l,r) in runs[fps])
                    {
                        nth++;
                        int hi=fine.FindIndex(x=>x.t>=t);if(hi<=0)continue;var (t0,_,l0,r0)=fine[hi-1];var (t1,s1,l1,r1)=fine[hi];float m=Mathf.InverseLerp(t0,t1,t);
                        float d=Mathf.Max((Vector3.Lerp(l0,l1,m)-l).magnitude,(Vector3.Lerp(r0,r1,m)-r).magnitude);strict=Mathf.Max(strict,d);
                        // Thirty pictures a second cannot be finer than one of them: the hand must be where it is at some moment within that one frame.
                        if(fps==30)foreach(var (_,at,l2,r2) in fine)if(Mathf.Abs(at-s1)<=.0334f)d=Mathf.Min(d,Mathf.Max((l2-l).magnitude,(r2-r).magnitude));
                        if(d>off){off=d;offT=t;side=$"left {Cm((Vector3.Lerp(l0,l1,m)-l).magnitude)} right {Cm((Vector3.Lerp(r0,r1,m)-r).magnitude)}: {how[fps][nth]} / at 144 {how[144][hi]}";}
                    }
                    if(strict>exact)exact=strict;
                    if(off>here){here=off;hereAt=$"{name} {offT:0.00} at {fps}";}
                    if(off>RateMost)Debug.Log($"FPTRACE rates {Named(k)} {name} {offT:0.00} at {fps}: {side}");
                    if(off>RateMost && a==null)foreach(int f in new[]{144,fps})Debug.Log($"FPTRACE path {Named(k)} {name} at {f}: "+string.Join(" | ",runs[f].Select((x,i)=>(x.t,i)).Where(x=>x.t<.3f && x.i%(f==144?2:1)==0).Select(x=>{var m=System.Text.RegularExpressions.Regex.Match(how[f][x.i],"rolled (-?\\d+) gave (\\d+).*elbows (-?\\d+) (-?\\d+)");return $"{x.t:0.00} {m.Groups[1].Value} {m.Groups[2].Value} {m.Groups[4].Value}";})));
                    if(off>RateMost && a!=null)foreach(int f in new[]{144,fps})Debug.Log($"FPTRACE path {name} at {f}: "+string.Join(" ",runs[f].Select((x,i)=>(x.t,i)).Where(x=>x.t>offT-.13f && x.t<offT+.01f && x.i%(f==144?2:1)==0).Select(x=>"\n   "+x.t.ToString("0.000")+" "+how[f][x.i])));
                    if(off>RateMost)bad.Add($"{name} {Cm(off)} cm at {offT:0.00}, {fps} a second");
                }
            }
            if(here>most){most=here;mostAt=Named(k)+" "+hereAt;}
            Ok(bad.Count==0,$"{Named(k)}: both hands are where they are at 144 frames a second, at 60 and (give or take one frame) at 30, within {Cm(RateMost)} cm (worst {Cm(here)}: {hereAt}; at the very same instant {Cm(exact)})"+(bad.Count>0?": "+string.Join("; ",bad):""));
        }
        Note($"frame rates: furthest apart {Cm(most)} cm ({mostAt})");
    }

    // ---- the fingers on the handle -------------------------------------------------------------------------------------------------------
    // How far the skin of a finger's last two parts is from what the hand holds, at their nearest (below 0: into it).
    static float Off(FirstPersonArms.Side a,int d,Transform copy,FirstPersonGrip g)
    {
        float half=new[]{.0118f,.0127f,.0137f,.0132f,.0114f}[d],close=1;var q=copy.localRotation;
        var from=view.Arms.Bones[a.joint[d,1]].localPosition;var mid=view.Arms.Bones[a.joint[d,2]].localPosition;var end=view.Arms.Point(a.joint[d,2],a.tip[d]);
        foreach(var s in g.Surface)
        {
            var x=copy.localPosition+q*s;if((x-mid).sqrMagnitude>.01f)continue;
            foreach(var (u,v) in new[]{(Vector3.Lerp(from,mid,.5f),mid),(mid,end)}){var way=v-u;float k=Mathf.Clamp01(Vector3.Dot(x-u,way)/way.sqrMagnitude);close=Mathf.Min(close,(x-u-way*k).sqrMagnitude);}
        }
        return Mathf.Sqrt(close)-half;
    }
    static IEnumerator GripsRun()
    {
        string[] names={"thumb","first","middle","ring","little"};
        foreach(var k in Chosen())
        {
            foreach(var _ in Kit(k))yield return null;foreach(var _ in Wait(.8f))yield return null;
            var model=c.Contact?.Model;var copy=model?Copy(view,model):null;string n=Named(k);
            if(!copy){Note(n+": nothing in the hand");continue;}
            var g=Grip(c.Weapon,model);if(!g.handle){Note(n+": no handle");continue;}
            var h=view.Held;var most=new float[2,5];var at=new string[2,5];var sunk=new float[]{1,1};int under=0,seen=0;float lowest=1;string lowestAt="";var sunkAt=new string[2];for(int i=0;i<10;i++)most[i/5,i%5]=-1;
            void Look(string when)
            {
                if(h.joined && !h.bow)
                {
                    // The second hand's thumb: how high the middle of its last part is over the skin of the handle there.
                    var a=view.Arms.Left;var i=Quaternion.Inverse(copy.localRotation);seen++;float least=1;
                    for(int k=0;k<3;k++)
                    {
                        var x=i*(Vector3.Lerp(view.Arms.Bones[a.joint[0,2]].localPosition,view.Arms.Point(a.joint[0,2],a.tip[0]),k*.5f)-copy.localPosition);
                        var way=new Vector2(x.x-g.core.x,x.z-g.core.z);float thick=0;int n_=0;
                        foreach(var s in g.Surface)if(Mathf.Abs(s.y-x.y)<.006f){var w=new Vector2(s.x-g.core.x,s.z-g.core.z);if(Vector2.Angle(w,way)<18){thick+=w.magnitude;n_++;}}
                        if(n_>0)least=Mathf.Min(least,way.magnitude-thick/n_);
                    }
                    if(least<0)under++;if(least<lowest){lowest=least;lowestAt=when;}
                }
                for(int side=h.joined && !h.bow?0:1;side<2;side++)for(int d=0;d<5;d++)
                {
                    float o=Off(view.Arms.Of(side),d,copy,g);if(o>most[side,d]){most[side,d]=o;var z=view.Arms.Of(side);at[side,d]=when+(o>.004f?$" (bend {z.bend[d,0]:0} {z.bend[d,1]:0} {z.bend[d,2]:0}, want {z.want[d,0]:0} {z.want[d,1]:0} {z.want[d,2]:0}, under {z.under:0.0} want {z.wantUnder:0.0})":"");}
                    if(d==0 && o<sunk[side]){var z=view.Arms.Of(side);sunk[side]=o;sunkAt[side]=when+$" bend {z.bend[0,0]:0} {z.bend[0,1]:0} {z.bend[0,2]:0} {z.spread[0]:0} want {z.want[0,0]:0} {z.want[0,1]:0} {z.want[0,2]:0} {z.wantSpread:0}";}
                }
            }
            Look("ready");var b=view.Arms;
            if(Flag("-dump"))
            {
                // Round the handle at the fist: how far the surface stands out in each of sixteen directions, millimetres; and at five places along it.
                foreach(float dy in new[]{-.05f,-.03f,0,.03f,.05f})
                {
                    var a=b.Right;var at_=Quaternion.Inverse(copy.localRotation)*(a.wristAt+a.handTurn*(a.knuckles-a.wrist)-copy.localPosition);float y=at_.y+dy;
                    var far=new float[16];foreach(var x in g.Surface)if(Mathf.Abs(x.y-y)<.008f){float w=Mathf.Atan2(x.x-g.core.x,x.z-g.core.z)*Mathf.Rad2Deg;int i=Mathf.RoundToInt((w+360)/22.5f)%16;far[i]=Mathf.Max(far[i],new Vector2(x.x-g.core.x,x.z-g.core.z).magnitude);}
                    Note($"dump {n} at {dy*1000:0}: {string.Join(" ",far.Select(x=>(x*1000).ToString("0")))}");
                }
                Note($"dump {n} core {g.core} lo {g.lo:0.000} hi {g.hi:0.000} top {g.top:0.00} edge {Mathf.Atan2(g.edge.x,g.edge.z)*Mathf.Rad2Deg:0} factor {g.Factor:0.00}");
                for(int side=h.joined && !h.bow?0:1;side<2;side++){var a=b.Of(side);var i=Quaternion.Inverse(copy.localRotation);
                    foreach(int d in new[]{0,3,4}){string s="";for(int j=0;j<4;j++){var x=i*((j<3?b.Bones[a.joint[d,j]].localPosition:b.Point(a.joint[d,2],a.tip[d]))-copy.localPosition)-g.core;x.y+=g.core.y;s+=$" ({x.x*1000:0} {x.y*1000:0} {x.z*1000:0})";}Note($"dump {n} side {side} finger {d}:{s}");}}
            }
            for(int side=h.joined && !h.bow?0:1;side<2;side++)
            {
                var a=b.Of(side);string s="";for(int d=0;d<5;d++)s+=$" {names[d]} {Off(a,d,copy,g)*1000:0} ({a.bend[d,0]:0} {a.bend[d,1]:0} {a.bend[d,2]:0})";
                Note($"{n} {(side==0?"left":"right")} thick {g.radius*2000:0} mm, off by mm (bends):{s}");
            }
            // A fist: every finger well bent at its knuckle and all of them about alike, each lying against the next and none in another.
            for(int side=h.joined && !h.bow?0:1;side<2;side++)
            {
                var a=b.Of(side);float least=999,mostBent=0,wide=-1,deep=1;string s="";
                for(int d=1;d<5;d++){least=Mathf.Min(least,a.bend[d,0]);mostBent=Mathf.Max(mostBent,a.bend[d,0]);}
                for(int d=1;d<4;d++)
                {
                    float gap=1;Vector3 At(int f,int j)=>j<3?b.Bones[a.joint[f,j]].localPosition:b.Point(a.joint[f,2],a.tip[f]);
                    for(int j=1;j<3;j++)for(int i=0;i<=8;i++)
                    {
                        var x=Vector3.Lerp(At(d,j),At(d,j+1),i/8f);
                        for(int j2=1;j2<3;j2++){var u=At(d+1,j2);var way=At(d+1,j2+1)-u;gap=Mathf.Min(gap,(x-u-way*Mathf.Clamp01(Vector3.Dot(x-u,way)/way.sqrMagnitude)).magnitude);}
                    }
                    gap-=new[]{0,.0125f,.0135f,.0130f,.0112f}[d]+new[]{0,.0125f,.0135f,.0130f,.0112f}[d+1];wide=Mathf.Max(wide,gap);deep=Mathf.Min(deep,gap);s+=$" {gap*1000:0.0}";
                }
                Ok(least>=45 && mostBent-least<=40 && wide<.004f && deep>-.009f,$"{n}: the {(side==0?"left":"right")} hand is a closed fist (knuckles bent {least:0} to {mostBent:0} degrees; between the fingers, mm:{s})");
            }
            if(!h.bow)foreach(var (name,atk) in Of(c.Style).Take(3))
            {
                if(!Real(atk))continue;foreach(var _ in Free())yield return null;foreach(var _ in Wait(.2f))yield return null;
                if(Force(atk))for(int i=0;c.Attack==atk;i++){if(i%3==0 || h.joined)Look($"{atk.clip} {c.PoseProgress:0.00}");yield return null;}
                Home();
            }
            if(seen>0)Ok(lowest>-.002f,$"{n}: the second hand's thumb lies on the handle and not in it (its middle at least {lowest*1000:0} mm above the surface, at {lowestAt}; under it in {under} of {seen} looks)");
            for(int side=h.joined && !h.bow?0:1;side<2;side++)
            {
                Note($"{n} {(side==0?"left":"right")} thumb at its deepest {sunk[side]*1000:0} mm at {sunkAt[side]}, furthest {most[side,0]*1000:0} at {at[side,0]}");
                float worst=0;string s="";for(int d=1;d<5;d++){worst=Mathf.Max(worst,most[side,d]);s+=$" {names[d]} {most[side,d]*1000:0} at {at[side,d]};";}
                Ok(worst<.004f,$"{n}: every finger of the {(side==0?"left":"right")} hand lies on the handle, within 4 mm:{s}");
            }
        }
    }

    // ---- what it costs --------------------------------------------------------------------------------------------------------------------
    static IEnumerator CostRun()
    {
        // The view's own frame is called here instead of by the engine, with a watch round it, so that nothing else is counted.
        var call=(Action)Delegate.CreateDelegate(typeof(Action),view,typeof(FirstPersonViewModel).GetMethod("LateUpdate",Any));
        var watch=new System.Diagnostics.Stopwatch();var ms=new List<double>();var bytes=new List<long>();
        // How many pieces of garbage a call makes, on this thread only.
        var heap=UnityEngine.Profiling.Recorder.Get("GC.Alloc");heap.enabled=false;heap.FilterToCurrentThread();
        int Pieces(Action what){heap.enabled=true;what();heap.enabled=false;return heap.sampleBlockCount;}
        yield return null;int none=Pieces(()=>{}),known=Pieces(()=>{for(int i=0;i<64;i++)GC.KeepAlive(new byte[100]);});
        bool counts=none==0 && known>=64;Ok(counts,$"garbage can be counted here (64 pieces are read as {known}, none as {none})");
        view.enabled=false;
        Action timed=()=>{watch.Restart();call();watch.Stop();};
        var when=new Dictionary<string,int>();
        void Measure(){if(!view)return;int made=Pieces(timed);bytes.Add(made);ms.Add(watch.Elapsed.TotalMilliseconds);if(made>0){string k=c.Attack==null?$"{c.Phase}":$"{c.Phase} {c.Attack.clip} {c.PoseProgress:0.00}";when[k]=when.GetValueOrDefault(k)+made;}}
        everyFrame=Measure;
        double Mid(List<double> l){var s=l.OrderBy(x=>x).ToList();return s.Count==0?0:s[s.Count/2];}
        // The parts of a first use, each on its own: the weapon measured, its model copied, the fingers closed on it; the rest is what is left.
        string Split()
        {
            var item=c.Weapon;var model=c.Contact?.Model;if(!item || !model)return "";
            // Gathering the surface is a part of measuring.
            var sample=typeof(FirstPersonGrip).GetMethod("Sample",BindingFlags.Static|BindingFlags.NonPublic);double gathered=0;int points=0;
            if(sample!=null && sample.GetParameters().Length==4){var into=new List<Vector3>();var with=new object[]{model,into,.012f,GripSeat.Of(item).core.y};watch.Restart();sample.Invoke(null,with);watch.Stop();gathered=watch.Elapsed.TotalMilliseconds;points=into.Count;}
            FirstPersonGrip.Forget();watch.Restart();var g=Grip(item,model);watch.Stop();double measured=watch.Elapsed.TotalMilliseconds;
            watch.Restart();var copy=Object.Instantiate(model.gameObject);watch.Stop();double copied=watch.Elapsed.TotalMilliseconds;copy.SetActive(false);Object.Destroy(copy);
            double closed=0;if(g.handle){watch.Restart();g.Fingers(view.Arms,view.Arms.Right,view.Held.slant,true);watch.Stop();closed=watch.Elapsed.TotalMilliseconds;}
            return $" (measuring it {measured:0.0}, of which gathering {points} points of its surface {gathered:0.0}; closing one hand on it {closed:0.0}, copying its model {copied:0.0})";
        }
        var swaps=new List<(double ms,string n)>();var typical=new List<double>();var litter=new List<double>();double first=0;string firstAt="";double worstLater=0;string worstLaterAt="";
        try
        {
            foreach(var k in Chosen())
            {
                FirstPersonGrip.Forget();ms.Clear();bytes.Clear();
                foreach(var _ in Kit(k))yield return null;
                double take=ms.Count>0?ms.Max():0;long takeB=bytes.Count>0?bytes.Max():0;string n=Named(k);string split=Split();
                foreach(var _ in Wait(.5f))yield return null;ms.Clear();bytes.Clear();foreach(var _ in Wait(2))yield return null;double calm=Mid(ms),calmMost=ms.Max();double calmB=bytes.Average();
                // Every blow for the first time, when fingers are closed on a place of the handle not held before; then once more.
                var twice=new double[2,3];
                for(int round=0;round<2;round++)
                {
                    ms.Clear();bytes.Clear();when.Clear();
                    if(!(WeaponArts.Of(c) is WeaponArts w && w.HoldsBow))foreach(var (_,a) in Of(c.Style))
                    {
                        if(!Real(a))continue;foreach(var _ in Free())yield return null;foreach(var _ in Wait(.25f))yield return null;
                        if(Force(a))while(c.Attack==a)yield return null;
                    }
                    else{c.Press();foreach(var _ in Wait(1.5f))yield return null;c.Release();foreach(var _ in Wait(.6f))yield return null;}
                    (twice[round,0],twice[round,1],twice[round,2])=(Mid(ms),ms.Max(),bytes.Average());Home();
                }
                // Which step of the view's frame leaves the garbage.
                if(calmB>0)
                {
                    var steps=new List<string>();float dt=Time.deltaTime;FirstPersonPose pose=default;
                    void Step(string name,Type kind,Func<Delegate,Action> with){var m=typeof(FirstPersonViewModel).GetMethod(name,Any,null,kind.GetMethod("Invoke").GetParameters().Select(p=>p.ParameterType).ToArray(),null);if(m==null)return;Delegate d;try{d=Delegate.CreateDelegate(kind,view,m);}catch(ArgumentException){return;}int made=Pieces(with(d));if(made>0)steps.Add($"{name} {made}");}
                    Step("Equip",typeof(Action<bool>),d=>{var f=(Action<bool>)d;return ()=>f(true);});Step("Lens",typeof(Action),d=>(Action)d);Step("Dress",typeof(Action),d=>(Action)d);
                    Step("Compose",typeof(Func<float,FirstPersonPose>),d=>{var f=(Func<float,FirstPersonPose>)d;return ()=>pose=f(dt);});Step("Lay",typeof(Action<FirstPersonPose,float>),d=>{var f=(Action<FirstPersonPose,float>)d;return ()=>f(pose,dt);});
                    Note($"{n}: garbage by step of the frame: {(steps.Count>0?string.Join(", ",steps):"none of Equip, Lens, Dress, Compose, Lay")}");
                }
                if(twice[1,2]>0)Note($"{n}: garbage in blows known already: {string.Join(", ",when.OrderByDescending(x=>x.Value).Take(12).Select(x=>$"{x.Key}: {x.Value}"))}");
                typical.Add(calm);typical.Add(twice[1,0]);litter.Add(calmB);litter.Add(twice[1,2]);
                double early=Math.Max(take,twice[0,1]);if(early>first){first=early;firstAt=n;}double later=Math.Max(calmMost,twice[1,1]);if(later>worstLater){worstLater=later;worstLaterAt=n;}
                Note($"{n}: taken up for the first time {take:0.00} ms ({takeB} pieces of garbage) in its longest frame{split}; held {calm:0.000} ms (longest {calmMost:0.00}), {calmB:0.0} pieces of garbage a frame; all its blows the first time {twice[0,0]:0.000} (longest {twice[0,1]:0.00}), {twice[0,2]:0.0} pieces; again {twice[1,0]:0.000} (longest {twice[1,1]:0.00}), {twice[1,2]:0.0} pieces");
            }
            // Changed straight from another weapon, as a player does it: the old one is lowered first, and the new one measured meanwhile.
            foreach(var k in Chosen().Where(k=>k.kit!="" && k.hands!=1 && !k.kit.Contains("+")))
            {
                string from=k.kit=="ArmoryIronMace"?"ArmoryIronSword":"ArmoryIronMace";
                foreach(var _ in Kit((from,1,from=="ArmoryIronMace"?"blunt":"sword")))yield return null;
                FirstPersonGrip.Forget();ms.Clear();foreach(var _ in Hold(k.kit))yield return null;foreach(var _ in Wait(1.2f))yield return null;
                swaps.Add((ms.Max(),Named(k)));Note($"{Named(k)}: changed to from another weapon, longest frames {string.Join(", ",ms.OrderByDescending(x=>x).Take(3).Select(x=>x.ToString("0.0")))} ms");
            }
        }
        finally{everyFrame=null;if(view)view.enabled=true;}
        // Half a millisecond is 3% of a frame at 60 a second; a first use may take one frame's worth and not two. Measured in the editor, which is slower than the game.
        Ok(typical.Count>0 && typical.Max()<.5,$"the view takes under half a millisecond a frame (median by weapon {typical.DefaultIfEmpty().Min():0.000} to {typical.DefaultIfEmpty().Max():0.000} ms)");
        Ok(first<16.7,$"the first use of a weapon never costs a whole frame ({first:0.0} ms at most: {firstAt}); later frames at most {worstLater:0.0} ms ({worstLaterAt})");
        if(swaps.Count>0){var most=swaps.OrderByDescending(x=>x.ms).First();Ok(most.ms<16.7,$"nor does changing from one weapon to another never held before ({most.ms:0.0} ms at most: {most.n})");}
        Ok(litter.Count>0 && litter.Max()<=0,$"and it leaves no garbage from frame to frame once a weapon is known (at most {litter.DefaultIfEmpty().Max():0.00} pieces a frame on average)");
    }

    // ---- what may happen to it ---------------------------------------------------------------------------------------------------------
    static IEnumerable<object> Plate()
    {
        foreach(var d in all.Where(d=>d.name.StartsWith("ArmoryIronPlate") && d.category==ItemKind.Armor))bag.Outfit(Give(d));
        foreach(var _ in Wait(.6f))yield return null;foreach(var _ in Free())yield return null;
    }
    static IEnumerable<object> Deed(string name,Func<bool> act,bool wanted=true)
    {
        foreach(var _ in Free())yield return null;foreach(var _ in Wait(.9f))yield return null;
        var l=view.Arms.Left.wristAt;var r=view.Arms.Right.wristAt;bool did=act();float gone=0;
        for(int i=0;i<60;i++){yield return null;gone=Mathf.Max(gone,Mathf.Max((view.Arms.Left.wristAt-l).magnitude,(view.Arms.Right.wristAt-r).magnitude));}
        if(wanted)Ok(did && gone>.15f,$"{name}: done ({did}), and a hand is seen doing it (it goes {Cm(gone)} cm)");
        else Ok(!did && gone<.03f,$"{name}: refused ({!did}), and no hand moves for it ({Cm(gone)} cm)");
    }
    static IEnumerator LifeRun()
    {
        var sword=("ArmoryIronSword",1,"sword");
        foreach(var _ in Kit(sword))yield return null;
        // Dressed, so gloves and sleeves are part of it.
        foreach(var _ in Plate())yield return null;
        Note($"drawn with plate on: {Drawn()}");
        // Standing still, and the game stopped.
        {
            var lo=Vector3.one*9;var hi=-lo;for(int i=0;i<300;i++){var w=view.Arms.Right.wristAt;lo=Vector3.Min(lo,w);hi=Vector3.Max(hi,w);yield return null;}
            float idle=(hi-lo).magnitude;Time.timeScale=0;yield return null;yield return null;var held=view.Arms.Right.wristAt;var blade=Copy(view,c.Contact.Model).localRotation;float moved=0,turned=0;
            for(int i=0;i<60;i++){yield return null;moved=Mathf.Max(moved,(view.Arms.Right.wristAt-held).magnitude);turned=Mathf.Max(turned,Quaternion.Angle(blade,Copy(view,c.Contact.Model).localRotation));}
            Time.timeScale=1;yield return null;
            Ok(idle>.0002f && idle<.015f,$"standing still the weapon hand breathes, {idle*1000:0.0} mm in five seconds (under 15)");
            Ok(moved<.0001f && turned<.05f,$"with the game stopped nothing moves ({moved*1000:0.00} mm, {turned:0.00} degrees)");
        }
        // Third person and back.
        var tester=p.GetComponent<ThirdPersonAnimationTest>();
        if(tester)
        {
            tester.SetThirdPerson(true);yield return null;yield return null;
            Ok(Parts().Length==0 && !FirstPersonViewModel.Of(c),$"in third person the arms are not drawn (drawn: {Drawn()})");
            c.Request(false);foreach(var _ in Wait(.25f))yield return null;tester.SetThirdPerson(false);yield return null;yield return null;yield return null;
            Ok(Parts().Length>0 && FirstPersonViewModel.Of(c),"back through the player's own eyes in the middle of a blow, they are there within three frames");
            foreach(var _ in Free())yield return null;foreach(var _ in Wait(1))yield return null;
            Ok(InPicture(own,view.Arms.Bones[view.Arms.Right.hand]) && (view.Shown.grip-view.Held.ready.grip).magnitude<.03f,$"and the weapon comes to rest where it is held ready ({Cm((view.Shown.grip-view.Held.ready.grip).magnitude)} cm from there)");
        }
        else Ok(false,"no third-person view to turn to");
        // Put away.
        bag.ToggleDraw();foreach(var _ in Wait(1))yield return null;for(float until=Time.time+8;c.Phase!=CombatPhase.Idle && Time.time<until;)yield return null;foreach(var _ in Wait(1.2f))yield return null;
        var put=Cover();
        // Empty hands rest with the knuckles at the lower edge, so that the view is not dead: low, small and never in the middle.
        Ok(!c.Weapon && put.arms>0 && put.arms<6 && put.armsMid<=0 && put.held<=0,$"with the weapon put away and nothing to fight the hands are low and out of the way, under 6% of the picture and none of its middle (in hand {(c.Weapon?c.Weapon.name:"nothing")}, phase {c.Phase}; arms {put.arms:0.00}% of the picture and {put.armsMid:0.00}% of its middle, things held {put.held:0.00}%)");
        bag.ToggleDraw();foreach(var _ in Wait(1))yield return null;foreach(var _ in Free())yield return null;
        Ok(c.Weapon && Copy(view,c.Contact.Model),"taken out again the weapon is in the hand");
        // The weapon gone in the middle of a blow.
        c.Request(true);for(float until=Time.time+2;c.Phase!=CombatPhase.Active && Time.time<until;)yield return null;bool mid=c.Phase==CombatPhase.Active;
        lookedAt=-9;worst.Clear();over.Clear();Look("before the loss");yield return null;bag.ClearItems();foreach(var _ in Watch("weapon lost",.8f))yield return null;
        Ok(mid && !c.Weapon && !view.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled) && V("step")<=StepMost,$"a weapon lost in the middle of a blow leaves the view and no hand jumps (mid-blow {mid}, in hand {(c.Weapon?c.Weapon.name:"nothing")}; {Cm(V("step"))} cm in a frame at most: {At("step")}; drawn: {Drawn()})");
        foreach(var _ in Free())yield return null;
        // The body itself, its plates and what it holds are not for its owner's eyes; they still throw shadows, and others see them.
        foreach(var kit in new[]{sword,("Dagger",0,"pair"),("ArmoryIronSword+ArmoryWoodenShield",1,"sword")})
        {
            foreach(var _ in Kit(kit))yield return null;foreach(var _ in Plate())yield return null;
            var found=new HashSet<string>();float share=0;int looks=0;
            void See(){var (parts,s)=Body(90);looks++;share=Mathf.Max(share,s);foreach(var x in parts)found.Add(x);}
            foreach(float down in new[]{89f,50f,0f}){motor.NudgeView(0,down-motor.ViewPitch);foreach(var _ in Wait(.2f))yield return null;See();}
            motor.NudgeView(0,89-motor.ViewPitch);c.Request(false);for(int i=0;c.Attack!=null && i<120;i++){if(i%6==0)See();yield return null;}
            foreach(var _ in Free())yield return null;c.SetGuardInput(true);foreach(var _ in Wait(.4f))yield return null;See();c.SetGuardInput(false);
            pad.MoveInput(Vector2.up);pad.SprintInput(true);for(int i=0;i<60;i++){if(i%8==0)See();yield return null;}
            Home();foreach(var _ in Wait(.3f))yield return null;
            Ok(looks>8 && found.Count==0 && share<=0,$"{Named(kit)} in plate, looking down through a lens of 90 degrees: nothing of the body or its gear is drawn for its owner ({looks} looks standing, striking, guarding, running; at most {share:0.00}% of the picture{(found.Count>0?"; "+string.Join(", ",found):"")})");
        }
        if(tester)
        {
            tester.SetThirdPerson(true);foreach(var _ in Wait(.3f))yield return null;var (parts,s)=Body(0);
            Ok(s>1 && parts.Any(x=>x.Contains("Plate")) && parts.Any(x=>x.Contains("Sword")) && parts.Any(x=>x.Contains("Shield")),$"in third person body, plates, sword and shield are drawn again ({s:0.0}% of the picture: {string.Join(", ",parts)})");
            tester.SetThirdPerson(false);foreach(var _ in Wait(.3f))yield return null;
        }
        // Things done with the hands that have no movement on the body.
        foreach(var _ in Kit(sword))yield return null;
        int Where(string n)=>bag.items.FindIndex(i=>i.definition==Def(n));
        foreach(var n in new[]{"HealingDraught","Caltrops","SmokeBomb","Glowstone"})if(Def(n))Give(Def(n));else Ok(false,"no item called "+n);
        hp.ConfigureState(1000,1000,false);
        hp.RestoreHealth(999999);
        foreach(var _ in Deed("a healing draught when whole",()=>Professions.Use(c,bag,Where("HealingDraught"),out _),false))yield return null;
        hp.TakeDamage(300);foreach(var _ in Wait(.6f))yield return null;
        foreach(var _ in Deed("drinking a healing draught",()=>Professions.Use(c,bag,Where("HealingDraught"),out _)))yield return null;
        foreach(var _ in Deed("scattering caltrops",()=>ThiefTools.SetTrap(p,out _)))yield return null;
        foreach(var _ in Deed("caltrops when there are none",()=>ThiefTools.SetTrap(p,out _),false))yield return null;
        foreach(var _ in Deed("throwing a smoke bomb",()=>ThiefTools.ThrowSmoke(p,out _)))yield return null;
        foreach(var _ in Deed("throwing a glowstone",()=>bag.Drop(Where("Glowstone"),1,p.transform.position+p.transform.forward*1.2f+Vector3.up)))yield return null;
        foreach(var x in Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude))Object.Destroy(x.gameObject);
        // Death and revival, dressed and armed.
        foreach(var _ in Kit(sword))yield return null;foreach(var _ in Plate())yield return null;
        c.Request(false);foreach(var _ in Wait(.15f))yield return null;
        hp.TakeDamage(999999);yield return null;yield return null;yield return null;
        Ok(hp.IsDead && Parts().Length==0,$"dead, nothing of the arms or what they held is drawn (dead {hp.IsDead}; drawn: {Drawn()})");
        {var (parts,s)=Body(0);Ok(parts.Any(x=>x.Contains("Plate")) && parts.Length>2,$"and the body lies there to be seen, plates and all (drawn for the own camera: {string.Join(", ",parts)}; {s:0.0}% of the picture)");}
        foreach(var _ in Wait(1))yield return null;
        var fell=p.GetComponent<PlayerDeathHandler>();if(fell)fell.RevivePlayer();else hp.Revive();
        foreach(var _ in Wait(1.5f))yield return null;foreach(var _ in Free())yield return null;
        Ok(!hp.IsDead && view.Arms.Skin.enabled && FirstPersonViewModel.Of(c),$"revived, the arms are back (drawn: {Drawn()})");
    }
    // Another scene under the player's feet: the same one again, and the camp.
    static IEnumerator ScenesRun()
    {
        var sword=("ArmoryIronSword",1,"sword");
        // The same scene once more: in the middle of a blow, after a death that was undone, and from the floor.
        foreach(var how in new[]{"in the middle of a blow","after death and revival","while dead"})
        {
            foreach(var _ in Kit(sword))yield return null;
            if(how!="in the middle of a blow")
            {
                hp.TakeDamage(999999);foreach(var _ in Wait(1))yield return null;
                if(how=="after death and revival"){var fell=p.GetComponent<PlayerDeathHandler>();if(fell)fell.RevivePlayer();else hp.Revive();foreach(var _ in Wait(1.5f))yield return null;foreach(var _ in Kit(sword))yield return null;}
            }
            if(!hp.IsDead){c.Request(false);foreach(var _ in Wait(.2f))yield return null;}
            // The game never leaves a scene without this (RunManager.LoadLocalScene); without it the next player gets the health of the last save.
            if(RunManager.Instance)typeof(RunManager).GetMethod("SaveSceneState",Any).Invoke(RunManager.Instance,null);
            var gone=view;
            EditorSceneManager.LoadSceneInPlayMode(CombatLabBuild.Scene,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            foreach(var _ in Meet())yield return null;
            Note($"loaded again {how}: {Object.FindObjectsByType<PlayerAttack>(FindObjectsInactive.Include).Length} players, {Object.FindObjectsByType<FirstPersonViewModel>(FindObjectsInactive.Include).Length} views; view {(view?view.isActiveAndEnabled:false)}, arms {view && view.Arms!=null}, phase {c.Phase}, life {hp.CurrentHealth} of {hp.maxHealth}, dead {hp.IsDead}, at {p.transform.position}, free {c.CanInteract}, menu {c.MenuOpen}, combat {c.enabled}, time {Time.timeScale}");
            foreach(var _ in Kit(sword))yield return null;
            Ok(!gone && view && FirstPersonViewModel.Of(c)==view && Copy(view,c.Contact.Model),$"the scene loaded again {how} has arms of its own that hold the sword (drawn: {Drawn()}; phase {c.Phase}, life {hp.CurrentHealth}, dead {hp.IsDead}, in hand {(c.Weapon?c.Weapon.name:"nothing")}, carries {bag.items.Count}, at {p.transform.position}, time {Time.timeScale})");
        }
        // By the campfire.
        EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/CampScene.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
        for(float until=Time.realtimeSinceStartup+60;!(DungeonParty.Local<PlayerAttack>() && CampHub.Current) && Time.realtimeSinceStartup<until;)yield return null;
        if(!CampHub.Current){Ok(false,"the camp did not come up, so the seat by the fire was not tried");yield break;}
        foreach(var _ in Meet(false))yield return null;
        foreach(var _ in Hold("ArmoryIronSword"))yield return null;foreach(var _ in Wait(1))yield return null;
        var seat=CampfireSeat.For(p);bool sat=seat.Sit(CampHub.Current.Seats[1]);SeatView.Ensure(seat,own);
        float bent=0,step=0;var before=new Vector3?[2];int seen=0;
        for(float until=Time.time+5;Time.time<until;)
        {
            yield return null;
            for(int s=0;s<2;s++)
            {
                var a=view.Arms.Of(s);if(before[s] is Vector3 b && Time.time>until-3)step=Mathf.Max(step,(a.wristAt-b).magnitude);before[s]=a.wristAt;
                if(InPicture(own,view.Arms.Bones[a.hand])){seen++;bent=Mathf.Max(bent,a.wristBent);}
            }
        }
        var fire=Cover();
        Ok(sat && seen>0 && fire.arms>.5f,$"seated by the fire (sat {sat}) the hands are in the picture ({seen} times a hand in five seconds, arms {fire.arms:0.0}% of it)");
        Ok(step<StepMost,$"and move without a jump once seated ({Cm(step)} cm in a frame at most)");
        Note($"by the fire the hands follow the seated body's: wrists bent {bent:0} degrees at most");
        seat.Up();foreach(var _ in Wait(3))yield return null;
        var again=c.Weapon?Copy(view,c.Contact.Model):null;
        Ok(view.transform.localPosition.magnitude<.001f && again && again.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled),$"stood up again, the arms are in their place and hold the sword (place {view.transform.localPosition}; drawn: {Drawn()})");
    }
}
