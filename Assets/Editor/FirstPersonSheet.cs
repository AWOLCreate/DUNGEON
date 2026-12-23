using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The first-person view, photographed: what the player's own camera shows of the arms, hands and weapons, at rest, on guard, moving
// and through every frame of a blow, with how much of the screen they cover. On the combat lab's player, on an open lit floor, with a
// grey post as tall as a man (1.8 m) three metres straight ahead and another at six metres a step to the right.
//   sp.ps1 -Method FirstPersonSheet.Run -Extra '-group','key','-tag','before'
//     -kits A+B,C    exactly these hands: main hand+other hand
//     -only A,B      items whose name contains one of these        -group key   the short representative list (default: everything)
//     -states a,b    idle walk sprint crouch guard light light2 light3 heavy charge air parry draw aim sheathe lookdown lookup
//     -armour Set    wear that set (IronPlate, Leather, Chainmail) -fov N       the camera's field of view
//     -size WxH      the picture (1280x720)                        -outside     the view's own arms from outside, for grips and anatomy (-close: at every moment, close about both hands)
//     -measure       log screen share, middle share and tip        -singles     also each picture on its own, full size
// Sheets: Logs/FirstPerson/<tag>_<group>_<n>.png, cells labelled. FirstPersonSheet.Attacks writes the attack tables (below).
[InitializeOnLoad]
public static partial class FirstPersonSheet
{
    const string Key="Dungeon.FirstPersonSheet",Out="Logs/FirstPerson/";
    const int Cw=400,Columns=4,Rows=7,Layer=31;static int Ch=225;
    static IEnumerator job;static int frame=-1;
    static PlayerAttack p;static CombatController c;static Inventory bag;static Camera own,eye;static Animator body;
    static StarterAssets.StarterAssetsInputs pad;static StarterAssets.FirstPersonController motor;
    static Vector3 home;static Quaternion facing;static float lens;
    static RenderTexture full,small,cell,mask;static Material red,green,blue;
    static bool measure,outside,singles;static string tag,group,armour;
    static ItemDefinition[] all;
    static readonly List<List<Texture2D>> page=new(),item=new(),around=new();static readonly List<string> onPage=new();static int pages;
    static FirstPersonSheet(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    public static void Run()=>Begin("sheet");
    // attacks.csv (every attack of every moveset, from the data) and attack_paths.csv (the body's own weapon through each clip, measured).
    public static void Attacks(){Table();Begin("paths");}
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || frame==Time.frameCount)return;
        frame=Time.frameCount;
        try{if(wrists)See();job??=Steps();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetString(Key,"");EditorApplication.update-=Tick;Time.captureDeltaTime=0;
        Debug.Log($"FPSHEET done in {Time.realtimeSinceStartup:0} s");EditorApplication.Exit(0);
    }
    static string Arg(string name,string or=null){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:or;}
    static bool Flag(string name)=>Array.IndexOf(Environment.GetCommandLineArgs(),name)>=0;
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static IEnumerator Steps()
    {
        string was=CharacterSkills.StorageKey;
        CharacterSkills.UseStore("Dungeon.FirstPersonSheet.Character");CharacterSkills.ResetCharacter();
        for(int i=0;i<12;i++)CharacterSkills.AwardCampaign("first-person-sheet-"+i,6,out _);
        for(int i=0;i<60;i++){var add=new int[CharacterStats.Count];add[i%add.Length]=1;CharacterSkills.Allocate(add,out _);}
        for(int i=0;i<200;i++){var add=new int[CharacterStats.Count];add[i%2==0?(int)CharacterStats.Attribute.Strength:(int)CharacterStats.Attribute.Dexterity]=1;if(!CharacterSkills.Allocate(add,out _))break;}
        try{var run=Play();while(run.MoveNext())yield return run.Current;}
        finally{ControlBindings.SimClear();CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);}
    }

    // ---- the running game: state the trial reaches into ---------------------------------------------------------------------
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
    static void Put(string name,object v)
    {
        var f=typeof(CombatController).GetField(name,Any)??typeof(CombatController).GetField($"<{name}>k__BackingField",Any);
        if(f==null)throw new MissingFieldException("CombatController."+name);
        f.SetValue(c,v);
    }
    static IEnumerable<object> Free(){for(float until=Time.time+3;!c.CanInteract && Time.time<until;)yield return null;c.RestoreStamina(1000);}
    static int Give(ItemDefinition d,int n=1){bag.AddItem(n>1?d.Create(n):d.Create());return bag.items.FindLastIndex(i=>i.definition==d && !i.equipped);}
    static IEnumerable<object> Hold(ItemDefinition d,GearSlot slot)
    {
        int at=Give(d);if(at<0){Debug.Log($"FPSHEET could not carry {d.name}");yield break;}
        if(slot==GearSlot.OffHand)bag.items[at].offHand=true;
        for(float until=Time.time+3;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,slot);yield return null;}
        if(!bag.items[at].equipped)Debug.Log($"FPSHEET could not equip {d.name}");
    }
    static void Home()
    {
        pad.MoveInput(Vector2.zero);pad.SprintInput(false);pad.JumpInput(false);motor.CrouchInput(false);ControlBindings.SimClear();c.SetGuardInput(false);
        var shell=p.GetComponent<CharacterController>();shell.enabled=false;p.transform.SetPositionAndRotation(home,facing);shell.enabled=true;
        motor.NudgeView(0,-motor.ViewPitch);
    }
    static string SetOf(ItemDefinition d){string n=d.equippedModel.name;foreach(var s in new[]{"Model","Head","Chest","Legs","Hands","Feet"})n=n.Replace(s,"");return n;}
    // Empties the pack, then puts these in the hands (and the armour on), and waits until they are held and ready.
    static string[] worn;
    static IEnumerable<object> Kit(string[] names)
    {
        worn=names;
        Home();bag.ClearItems();foreach(var _ in Wait(.35f))yield return null;
        if(armour!=null)
        {
            var set=all.Where(d=>d.equippedModel && d.category==ItemKind.Armor && d.slot is GearSlot.Head or GearSlot.Chest or GearSlot.Legs or GearSlot.Hands or GearSlot.Feet).Where(d=>d.equippedModel && SetOf(d).IndexOf(armour,StringComparison.OrdinalIgnoreCase)>=0).GroupBy(d=>d.slot).Select(g=>g.First()).ToArray();
            if(set.Length==0)Debug.Log($"FPSHEET no armour set like {armour}; sets: "+string.Join(", ",all.Where(d=>d.equippedModel && d.category==ItemKind.Armor).Select(SetOf).Distinct()));
            foreach(var d in set)bag.Outfit(Give(d));
        }
        foreach(var n in names)
        {
            var d=all.FirstOrDefault(x=>x.name==n);if(!d){Debug.Log($"FPSHEET no item {n}");continue;}
            if(!string.IsNullOrEmpty(d.ammo) && all.FirstOrDefault(x=>x.id==d.ammo) is ItemDefinition shot && shot)Give(shot,10);
            foreach(var _ in Hold(d,d.slot==GearSlot.OffHand?GearSlot.OffHand:GearSlot.MainHand))yield return null;
        }
        foreach(var _ in Wait(1.2f))yield return null;foreach(var _ in Free())yield return null;
    }

    static IEnumerator Play()
    {
        while(!(p=UnityEngine.Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        Time.captureDeltaTime=1/60f;
        foreach(var _ in Wait(1.5f))yield return null;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        bag=p.GetComponent<Inventory>();c=p.GetComponent<CombatController>();bag.bonusMaxWeight+=500;
        pad=p.GetComponent<StarterAssets.StarterAssetsInputs>();motor=p.GetComponent<StarterAssets.FirstPersonController>();
        own=p.playerCamera?p.playerCamera:Camera.main;body=p.GetComponentInChildren<Animator>();
        if(Arg("-fov") is string f)own.fieldOfView=float.Parse(f,CultureInfo.InvariantCulture);
        lens=own.fieldOfView;armour=Arg("-armour")??Arg("-armor");
        all=new[]{"Armory","Loadout","World/Hollowdeep/Tools"}.SelectMany(x=>Resources.LoadAll<ItemDefinition>(x)).Distinct().OrderBy(d=>d.name).ToArray();
        // Out in the open, with the sun ahead and to the left behind the eye, as in HoldSheet.
        var sun=UnityEngine.Object.FindObjectsByType<Light>().FirstOrDefault(l=>l.type==LightType.Directional);
        var to=sun?Vector3.ProjectOnPlane(-sun.transform.forward,Vector3.up):Vector3.back;
        home=new Vector3(300,.05f,300);facing=Quaternion.LookRotation(-to)*Quaternion.Euler(0,40,0);
        GameObject Block(Vector3 at,Vector3 size,Color tint){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.transform.SetPositionAndRotation(at,facing);g.transform.localScale=size;g.GetComponent<Renderer>().material.color=tint;return g;}
        Block(new Vector3(300,-.5f,300),new Vector3(80,1,80),new Color(.42f,.44f,.47f));
        foreach(var (x,z) in new[]{(0f,3f),(.9f,6f)})UnityEngine.Object.Destroy(Block(home+facing*new Vector3(x,.85f,z),new Vector3(.34f,1.8f,.24f),new Color(.6f,.6f,.6f)).GetComponent<Collider>());
        Home();foreach(var _ in Wait(.6f))yield return null;
        if(SessionState.GetString(Key,"")=="paths"){var paths=Paths();while(paths.MoveNext())yield return null;yield break;}
        var run=Sheets();while(run.MoveNext())yield return null;
    }

    // ---- the sheets ---------------------------------------------------------------------------------------------------------
    static readonly string[] KeyKits={"ArmoryIronSword","ArmoryIronGreatsword","ArmoryIronDagger","Dagger","ArmoryIronKatana","ArmoryIronSpear","ArmoryIronHalberd","ArmoryIronBattleaxe",
        "ArmoryIronMace","ArmoryIronWarhammer","ArmoryApprenticeStaff","Longbow","HeavyCrossbow","Claws","Cestus","ArmoryIronSword+ArmoryWoodenShield","ArmoryIronSword+Torch","ConduitGrimoire","ConduitOrb",""};
    static IEnumerator Sheets()
    {
        Directory.CreateDirectory(Out);
        tag=Arg("-tag","sheet");measure=Flag("-measure");outside=Flag("-outside");singles=Flag("-singles");
        var only=Arg("-only")?.Split(',');group=Arg("-group",only!=null?"only":"all");
        int W=1280,H=720;if(Arg("-size") is string sz){var a=sz.Split('x');W=int.Parse(a[0]);H=int.Parse(a[1]);}
        own.aspect=W/(float)H;Ch=Mathf.RoundToInt(Cw*H/(float)W);
        Debug.Log($"FPSHEET field of view {own.fieldOfView:0.#}, near plane {own.nearClipPlane:0.###}, picture {W}x{H}, armour {armour??"none"}");
        full=new RenderTexture(W,H,24){antiAliasing=4};small=new RenderTexture(W,H,0){useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
        cell=new RenderTexture(Cw,Ch,0);mask=new RenderTexture(320,Mathf.RoundToInt(320f*H/W),24);
        Material Flat(Color k){var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.SetColor("_BaseColor",k);m.SetFloat("_Cull",0);return m;}
        red=Flat(Color.red);green=Flat(Color.green);blue=Flat(Color.blue);
        eye=new GameObject("Outside eye").AddComponent<Camera>();eye.enabled=false;eye.nearClipPlane=.02f;eye.cullingMask=1<<Layer;eye.fieldOfView=30;
        eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.5f,.53f,.57f);eye.aspect=Cw/(float)Ch;eye.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        IEnumerable<string> kits=group=="key"?KeyKits:all.Where(d=>d.equippedModel && (d.category==ItemKind.Weapon || d.slot==GearSlot.OffHand) && (only!=null || !d.name.StartsWith("Pick")))
            .Select(d=>d.slot==GearSlot.OffHand?"ArmoryIronSword+"+d.name:d.name).Append("");
        if(only!=null)kits=kits.Where(k=>only.Any(o=>k==""?o.Equals("bare",StringComparison.OrdinalIgnoreCase):k.Split('+')[^1].IndexOf(o,StringComparison.OrdinalIgnoreCase)>=0));
        if(Arg("-kits") is string own2)kits=own2.Split(',');
        if(SessionState.GetString(Key,"")=="wrists"){foreach(var _ in Wrists(kits.ToArray()))yield return null;yield break;}
        var states=Arg("-states","idle,guard,light,heavy").Split(',');
        // Pictures on their own first, then the strips.
        var order=states.OrderBy(s=>s is "idle" or "crouch" or "guard" or "lookdown" or "lookup" or "aim"?0:1).ToArray();
        foreach(var kit in kits.ToArray())
        {
            foreach(var _ in Kit(kit.Split('+',StringSplitOptions.RemoveEmptyEntries)))yield return null;
            string name=kit==""?"BareHands":kit.Replace("Armory","").Replace("Conduit","");
            var arts=WeaponArts.Of(c);bool bow=arts && arts.HoldsBow;
            var mine=bow?order.Select(s=>s=="light"?"draw":s=="heavy"?"aim":s).Where(s=>s!="guard" && s!="parry").Distinct().OrderBy(s=>s=="draw" || s=="walk" || s=="sprint"?1:0).ToArray():order;
            foreach(var state in mine)
            {
                foreach(var _ in State(name,state,bow?arts:null))yield return null;
                Home();foreach(var _ in Free())yield return null;foreach(var _ in Wait(state is "idle"?0:.25f))yield return null;
            }
            FlushItem(name);
        }
        FlushPage();
    }
    static IEnumerable<object> State(string name,string state,WeaponArts bow)
    {
        void One(string note=""){Take(name,state+note,false,true);}
        switch(state)
        {
            // Bare hands stay up for a while after anything they did: wait until they are let down.
            case "idle":for(float until=Time.time+4;!c.Weapon && c.Phase!=CombatPhase.Idle && Time.time<until;)yield return null;if(!c.Weapon)foreach(var _ in Wait(.5f))yield return null;One();break;
            case "guard":c.SetGuardInput(true);foreach(var _ in Wait(.5f))yield return null;One(c.Guarding?"":" REFUSED");break;
            case "crouch":motor.CrouchInput(true);foreach(var _ in Wait(.5f))yield return null;One();motor.CrouchInput(false);foreach(var _ in Wait(.4f))yield return null;break;
            case "lookdown":motor.NudgeView(0,45);foreach(var _ in Wait(.3f))yield return null;One();break;
            case "lookup":motor.NudgeView(0,-45);foreach(var _ in Wait(.3f))yield return null;One();break;
            case "walk":case "sprint":
                pad.MoveInput(Vector2.up);pad.SprintInput(state=="sprint");foreach(var _ in Wait(1))yield return null;
                for(int i=0;i<4;i++){Take(name,$"{state} {i+1}",true,i==0);foreach(var _ in Wait(state=="sprint"?.15f:.22f))yield return null;}
                pad.MoveInput(Vector2.zero);foreach(var _ in Wait(.3f))yield return null;break;
            case "light":case "heavy":
                if(!c.Request(state=="heavy")){Debug.Log($"FPSHEET {name} {state}: refused");break;}
                foreach(var _ in Strip(name,state))yield return null;break;
            case "light2":case "light3":case "light4":
                int stop=state[^1]-'1';if(!c.Request(false)){Debug.Log($"FPSHEET {name} {state}: refused");break;}
                while(c.Attack!=null && c.ComboIndex<stop){if(!c.Buffered)c.Request(false);yield return null;}
                if(c.Attack==null)Debug.Log($"FPSHEET {name} {state}: no such blow in its string");
                foreach(var _ in Strip(name,state))yield return null;break;
            case "charge":
                c.Press();for(float until=Time.time+1.5f;c.Phase!=CombatPhase.Charging && Time.time<until;)yield return null;
                bool gathers=c.Phase==CombatPhase.Charging;
                for(int i=0;i<4 && gathers;i++){Take(name,$"charge held {i+1}",true,i==3);foreach(var _ in Wait(.2f))yield return null;}
                c.Release();foreach(var _ in Strip(name,"charge",gathers?new[]{.4f,.5f,.65f,.9f}:null))yield return null;break;
            case "air":
                pad.JumpInput(true);for(float until=Time.time+1;!c.Airborne && Time.time<until;)yield return null;pad.JumpInput(false);
                if(!c.Request(false))Debug.Log($"FPSHEET {name} air: refused");
                foreach(var _ in Strip(name,"air"))yield return null;break;
            case "parry":
                c.SetGuardInput(true);foreach(var _ in Wait(.12f))yield return null;
                typeof(CombatController).GetMethod("Timed",Any).Invoke(c,new object[]{CombatPhase.Parry,c.Style.successRecovery,c.Weapon?"SwordParry":"BoxParry"});Put("parryContact",Time.time);
                for(int i=0;i<4;i++){yield return null;yield return null;Take(name,$"parry {i+1}",true,i==0);}
                break;
            case "aim":
                if(!bow){Debug.Log($"FPSHEET {name} aim: not a bow");break;}
                ControlBindings.SimPress(ControlAction.Aim);foreach(var _ in Wait(.5f))yield return null;One();
                c.Press();for(float until=Time.time+4;bow.Charge<.99f && Time.time<until;)yield return null;One(" drawn");
                c.Release();foreach(var _ in Wait(.12f))yield return null;One(" loosed");ControlBindings.SimRelease(ControlAction.Aim);foreach(var _ in Wait(.6f))yield return null;break;
            case "draw" when bow:
                c.Press();int k=0;for(float until=Time.time+4;k<4 && Time.time<until;){if(bow.Charge>=new[]{0,.33f,.66f,.99f}[k]){Take(name,$"string {bow.Charge:0.00}",true,k==3);k++;}yield return null;}
                c.Release();foreach(var _ in Wait(.4f))yield return null;break;
            case "draw":case "sheathe":
                if(state=="draw"){bag.ToggleDraw();foreach(var _ in Wait(1))yield return null;foreach(var _ in Free())yield return null;}
                bag.ToggleDraw();for(int i=0;i<4;i++){foreach(var _ in Wait(.09f))yield return null;Take(name,$"{state} {i+1}",true,false);}
                foreach(var _ in Wait(.6f))yield return null;foreach(var _ in Free())yield return null;
                if(state=="sheathe")bag.ToggleDraw();foreach(var _ in Wait(.8f))yield return null;break;
            case "acts":
            {
                // What the hands do besides fighting, each by the name the body plays it under, at a quarter, a half and three quarters.
                var hands=UnityEngine.Object.FindAnyObjectByType<FirstPersonViewModel>();
                foreach(var act in new[]{"Pickup","Grab","OpenDoor","Drink","Throw","Carve"})
                {
                    hands.Act(act);float length=act=="Drink"?.85f:act=="Carve"?1.2f:act=="Throw"?.4f:.5f;
                    foreach(float at in new[]{.3f,.6f}){for(float until=Time.time+length*.3f;Time.time<until;)yield return null;Take(name,$"{act} {at:0.0}",true,false);}
                    foreach(var _ in Wait(length*.4f+.4f))yield return null;
                }
                break;
            }
            case "casts":
            {
                var caster=p.GetComponent<AbilityCaster>();AbilityCaster.AnyScene=true;
                foreach(var id in new[]{"arcane_bolt","fireball","frost_nova","healing_light","divine_barrier","chain_lightning"})
                {
                    if(AbilityLibrary.Get(id)==null){Debug.Log($"FPSHEET no ability {id}");continue;}
                    CharacterSkills.Learn(id,out _);CharacterSkills.Equip(0,id,out _);caster.ResetCooldowns();c.RefillReserves();
                    foreach(var _ in Free())yield return null;yield return null;
                    if(!caster.TryCast(0)){Debug.Log($"FPSHEET {id} not cast: {caster.LastResult}");continue;}
                    float length=Mathf.Max(.15f,AbilityLibrary.Get(id).castTime);
                    foreach(var _ in Wait(length*.75f))yield return null;Take(name,$"{id} gathered",true,false);if(measure)Near(id);
                    foreach(var _ in Wait(length*.25f+.09f))yield return null;Take(name,$"{id} given",true,false);
                    foreach(var _ in Wait(1))yield return null;
                }
                break;
            }
            // Everything that has a model for the arms, one after another on the same weapon: a hold, a guard, an open hand.
            case "suits":
                foreach(var made in Resources.LoadAll<GameObject>("FirstPerson/Gear").Select(x=>x.name).Where(x=>!x.StartsWith("Fist_")).OrderBy(x=>x))
                {
                    if(made.StartsWith("Outfit_")){armour=null;Appearance.Preview(new Appearance.Look{face="Face_Drawn",outfit=made,dye=2,dye2=4});}
                    else{armour=made.Replace("Arms","").Replace("Hands","").Replace("Chest","");Appearance.EndPreview();}
                    foreach(var _ in Kit(worn))yield return null;
                    Take(name,made,true,false);
                    c.SetGuardInput(true);foreach(var _ in Wait(.5f))yield return null;Take(name,made+" guard",true,false);c.SetGuardInput(false);
                    foreach(var _ in Wait(.4f))yield return null;FirstPersonViewModel.Of(c)?.Act("Grab");foreach(var _ in Wait(.28f))yield return null;Take(name,made+" reach",true,true);
                    foreach(var _ in Wait(.5f))yield return null;
                }
                Appearance.EndPreview();break;
            // The blows a string does not hold: out of a run, a dodge, a crouch, and the finishing one. Started as the trials start them.
            case "special":
            {
                var m=c.Style;m.Normalize();var seen=new HashSet<string>();
                var some=new List<AttackDefinition>{m.rushLight,m.rushHeavy};if(m.moves!=null)some.AddRange(m.moves);
                foreach(var a in some)
                {
                    if(a==null || string.IsNullOrEmpty(a.clip) || !seen.Add(a.clip))continue;
                    foreach(var _ in Free())yield return null;c.RestoreStamina(1000);foreach(var _ in Wait(.3f))yield return null;if(!c.Request(false))continue;
                    Put("Attack",a);Put("Context",a.context==AttackContext.Execution?AttackContext.Execution:AttackContext.Standing);Put("Direction",a.direction);Put("ComboIndex",a.heavy?-1:0);Put("DeepClip","Deep_"+a.clip);Put("AimClip","High_"+a.clip);
                    Put("duration",a.duration/Mathf.Clamp(c.Held.speed,.2f,3));Put("momentumLive",false);Put("owed",false);
                    foreach(var _ in Strip(name,a.context.ToString()))yield return null;
                }
                break;
            }
            // Taking a blow: in the open, on the guard, and one that breaks it.
            case "hurt":
                foreach(var (what,guard,hard) in new[]{("hit",false,18f),("held",true,12f),("knocked",false,40f),("broken",true,60f)})
                {
                    c.RestoreStamina(1000);if(guard){c.SetGuardInput(true);foreach(var _ in Wait(.5f))yield return null;}
                    var life=p.GetComponent<Health>();var foe=new GameObject("foe").transform;foe.position=p.transform.position+p.transform.forward*1.4f;
                    life.ReceiveHit(new CombatImpact(foe,p.transform.position+Vector3.up,"fpsheet","trial",(int)hard,hard>30?3:.2f,.6f,null,-p.transform.forward));Debug.Log($"FPSHEET {what}: {c.Phase} after, {HitReaction.Of(c).Last}");
                    for(int i=0;i<4;i++){foreach(var _ in Wait(.055f))yield return null;Take(name,$"{what} {i+1}",true,i==1);}
                    c.SetGuardInput(false);foreach(var _ in Wait(1.2f))yield return null;life.HealToAtLeastPercent(1);UnityEngine.Object.Destroy(foe.gameObject);
                }
                break;
            case "dodge":
                c.Dodge(new Vector2(1,0));for(int i=0;i<4;i++){foreach(var _ in Wait(.07f))yield return null;Take(name,$"dodge {i+1}",true,false);}
                foreach(var _ in Wait(.6f))yield return null;Home();break;
            default:Debug.Log($"FPSHEET no state called {state}");break;
        }
    }
    // What burns within two steps of the eye.
    static void Near(string id)
    {
        var eye=own.transform;
        foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if(!r.enabled || r.bounds.SqrDistance(eye.position)>2.2f || !(r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || r.GetComponentInParent<SpellVisual>()))continue;
            var v=eye.InverseTransformPoint(r.bounds.center);int count=r.TryGetComponent<ParticleSystem>(out var ps)?ps.particleCount:-1;if(count==0)continue;
            Debug.Log($"FPSHEET near {id}: {r.transform.root.name}/{r.name} at {v.x:0.00} {v.y:0.00} {v.z:0.00} size {r.bounds.size.magnitude:0.00} count {count}");
        }
    }
    // A blow as a strip: eight pictures over its progress, one of them in the middle of the window where it hurts (marked with *).
    static IEnumerable<object> Strip(string name,string state,float[] marks=null)
    {
        var a=c.Attack;if(a==null)yield break;
        marks??=new[]{.04f,.17f,.3f,.43f,.56f,.69f,.82f,.95f};
        float mid=(a.active.x+a.active.y)*.5f;int near=Enumerable.Range(0,marks.Length).OrderBy(i=>Mathf.Abs(marks[i]-mid)).First();marks[near]=mid;
        Time.captureDeltaTime=1/120f;
        for(int i=0;c.Attack==a && i<marks.Length;)
        {
            if(c.Progress>=marks[i]){Take(name,$"{state} {a.clip} {c.Progress:0.00}{(c.Progress>=a.active.x && c.Progress<=a.active.y?"*":"")}",true,i==near);i++;}
            yield return null;
        }
        Time.captureDeltaTime=1/60f;
        while(c.Attack==a)yield return null;
    }
    // One picture of what the player sees, into the item's rows; strips get rows of their own.
    static void Take(string name,string what,bool strip,bool showOutside)
    {
        if(wrists)return;
        var keep=own.targetTexture;own.targetTexture=full;own.Render();own.targetTexture=keep;
        Graphics.Blit(full,small);Graphics.Blit(small,cell);
        if(singles)
        {
            var x=Read(full);File.WriteAllBytes($"{Out}{tag}_{name.Replace("+","_")}_{what.Replace(' ','_').Replace("*","").Replace('.','_')}.png",x.EncodeToPNG());UnityEngine.Object.Destroy(x);
        }
        // -strain: how far each wrist is bent, to the palm (+) or back, and toward the thumb (+) or the little finger.
        if(Flag("-strain") && Vm && Vm.Arms!=null)
        {
            string line="";
            for(int h=1;h>=0;h--){var a=Vm.Arms.Of(h);float s=FirstPersonArms.Strain(a,a.wristAt-a.elbowAt,a.handTurn,out var f,out var d);var e=a.elbowAt;var w=a.wristAt;line+=string.Format(CultureInfo.InvariantCulture," {0}{1:0.0} {2:0} {3:0}",h==1?"R":"L",s,f,d);if(h==1)Debug.Log(string.Format(CultureInfo.InvariantCulture,"FPSTRAIN {0} {1}: {2:0.0} flex {3:0} side {4:0} roll {5:0} elbow {6:0.00} {7:0.00} {8:0.00} wrist {9:0.00} {10:0.00} {11:0.00} arm {12:0.000} {13:0.000}",name,what,s,f,d,a.rolled,e.x,e.y,e.z,w.x,w.y,w.z,a.upperLength,a.foreLength)+" "+Vm.Trace);}
            what+=line;
        }
        Add(Label(Read(cell),(strip?"":name+" ")+what),strip?"strip "+what.Split(' ')[0]:"one");
        if(measure)Measure(name,what);
        if(outside && (showOutside || Flag("-close")))Outside(name,what);
    }
    static string last;
    static void Add(Texture2D t,string kind)
    {
        if(item.Count==0 || item[^1].Count==Columns || kind!=last)item.Add(new());
        item[^1].Add(t);last=kind;
    }
    static void FlushItem(string name)
    {
        last=null;item.AddRange(around);around.Clear();if(item.Count==0)return;
        if(page.Count>0 && page.Count+item.Count>Rows)FlushPage();
        // An item with more rows than a page holds runs on over the next.
        while(item.Count>Rows){page.AddRange(item.GetRange(0,Rows));item.RemoveRange(0,Rows);onPage.Add(name);FlushPage();}
        // Items with a single picture or two share a row.
        if(item.Count==1 && page.Count>0 && page[^1].Count+item[0].Count<=Columns)page[^1].AddRange(item[0]);else page.AddRange(item);
        onPage.Add(name);item.Clear();
    }
    static void FlushPage()
    {
        if(page.Count==0)return;
        var sheet=new Texture2D(Cw*Columns,Ch*page.Count,TextureFormat.RGB24,false);sheet.SetPixels32(new Color32[sheet.width*sheet.height]);
        for(int r=0;r<page.Count;r++)for(int k=0;k<page[r].Count;k++){sheet.SetPixels32(k*Cw,(page.Count-1-r)*Ch,Cw,Ch,page[r][k].GetPixels32());UnityEngine.Object.Destroy(page[r][k]);}
        string file=$"{Out}{tag}_{group}_{++pages}.png";File.WriteAllBytes(file,sheet.EncodeToPNG());UnityEngine.Object.Destroy(sheet);
        Debug.Log($"FPSHEET page {file}: {string.Join(" | ",onPage)}");page.Clear();onPage.Clear();
    }
    static Texture2D Read(RenderTexture rt)
    {
        RenderTexture.active=rt;var x=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);x.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);x.Apply();RenderTexture.active=null;return x;
    }

    // ---- the view's own arms and weapons ------------------------------------------------------------------------------------
    static FirstPersonViewModel Vm=>UnityEngine.Object.FindAnyObjectByType<FirstPersonViewModel>();
    static Renderer[] Parts()=>Vm?Vm.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && r is not ParticleSystemRenderer).ToArray():new Renderer[0];
    static Transform Weapon()
    {
        var m=c.Contact!=null && c.Weapon?c.Contact.Model:null;if(!m || !Vm)return null;
        // The view's copy is named after the body's own weapon.
        return Vm.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name.StartsWith(m.name));
    }
    static void ShowOutside(ScriptableRenderContext _,Camera cam){if(eye && cam==eye)foreach(var r in Parts())r.forceRenderingOff=false;}
    static void Alone(Renderer[] parts,Action shoot)
    {
        var layers=parts.Select(r=>r.gameObject.layer).ToArray();foreach(var r in parts)r.gameObject.layer=Layer;
        bool fog=RenderSettings.fog;RenderSettings.fog=false;
        try{shoot();}
        finally{RenderSettings.fog=fog;for(int i=0;i<parts.Length;i++)parts[i].gameObject.layer=layers[i];}
    }
    // The view alone, in flat colours: arms red, the weapon green, whatever else is held blue.
    static void Measure(string name,string what)
    {
        var parts=Parts();var weapon=Weapon();
        if(parts.Length==0){Debug.Log($"FPSHOT {name} | {what} | nothing drawn");return;}
        var skins=parts.Select(r=>r.sharedMaterials).ToArray();var data=own.GetUniversalAdditionalCameraData();
        var (m,f,b,post,keep,hdr)=(own.cullingMask,own.clearFlags,own.backgroundColor,data.renderPostProcessing,own.targetTexture,own.allowHDR);
        try
        {
            for(int i=0;i<parts.Length;i++)
            {
                var flat=weapon && parts[i].transform.IsChildOf(weapon)?green:parts[i] is SkinnedMeshRenderer?red:blue;
                parts[i].sharedMaterials=Enumerable.Repeat(flat,skins[i].Length).ToArray();
            }
            own.cullingMask=1<<Layer;own.clearFlags=CameraClearFlags.SolidColor;own.backgroundColor=Color.black;data.renderPostProcessing=false;own.allowHDR=false;own.targetTexture=mask;
            Alone(parts,()=>own.Render());
        }
        finally
        {
            (own.cullingMask,own.clearFlags,own.backgroundColor,data.renderPostProcessing,own.targetTexture,own.allowHDR)=(m,f,b,post,keep,hdr);
            for(int i=0;i<parts.Length;i++)parts[i].sharedMaterials=skins[i];
        }
        var x=Read(mask);var px=x.GetPixels32();UnityEngine.Object.Destroy(x);int w=mask.width,h=mask.height,arm=0,blade=0,other=0,mid=0,area=0;
        for(int i=0;i<px.Length;i++)
        {
            var q=px[i];bool r=q.r>100,g=q.g>100,l=q.b>100;float u=(i%w+.5f)/w,v=(i/w+.5f)/h;
            bool inside=u>.35f && u<.65f && v>.3f && v<.7f;if(inside)area++;
            if(!(r||g||l))continue;
            if(g)blade++;else if(l)other++;else arm++;
            if(inside)mid++;
        }
        float share=100f/px.Length;
        Debug.Log(string.Format(CultureInfo.InvariantCulture,"FPSHOT {0} | {1} | {2} | screen {3:0.0}% (arms {4:0.0} weapon {5:0.0} other {6:0.0}) | middle {7:0.0}% | {8} | speed {9:0.0}",
            name,what,c.Weapon?c.Weapon.paired?"pair":c.HeldTwoHanded?"two hands":"one hand":"no weapon",(arm+blade+other)*share,arm*share,blade*share,other*share,100f*mid/area,Tip(weapon),Vector3.ProjectOnPlane(p.GetComponent<CharacterController>().velocity,Vector3.up).magnitude));
    }
    // Whether the far end of the weapon (its last eighth: the point, or the head) is inside the picture, and how near the lens the weapon comes.
    static string Tip(Transform weapon)
    {
        if(!weapon)return "tip -";
        var points=new List<(float along,Vector3 at)>();
        foreach(var f in weapon.GetComponentsInChildren<MeshFilter>())
        {
            if(!f.sharedMesh || !f.TryGetComponent<MeshRenderer>(out _))continue;
            var v=f.sharedMesh.vertices;for(int i=0;i<v.Length;i+=Math.Max(1,v.Length/600)){var at=f.transform.TransformPoint(v[i]);points.Add((weapon.InverseTransformPoint(at).y,at));}
        }
        if(points.Count==0)return "tip -";
        float lo=points.Min(q=>q.along),hi=points.Max(q=>q.along),near=float.MaxValue;int inside=0,count=0;Vector2 mean=default;
        foreach(var (along,at) in points)
        {
            var s=own.WorldToViewportPoint(at);bool seen=s.z>own.nearClipPlane && s.x>0 && s.x<1 && s.y>0 && s.y<1;
            if(s.x>0 && s.x<1 && s.y>0 && s.y<1 && s.z>0)near=Mathf.Min(near,s.z);
            if(along<hi-(hi-lo)*.125f)continue;
            count++;if(seen)inside++;mean+=(Vector2)s;
        }
        mean/=count;
        return string.Format(CultureInfo.InvariantCulture,"tip {0} ({1:0}% in frame, at {2:0.00},{3:0.00}) | nearest {4}",inside>0?"IN":"OUT",100f*inside/count,mean.x,mean.y,near<9?near.ToString("0.00",CultureInfo.InvariantCulture)+" m":"-");
    }
    // The same arms from the left, from ahead and to the right, from above, and the weapon hand close up.
    static void Outside(string name,string what)
    {
        var parts=Parts();var vm=Vm;if(parts.Length==0)return;
        var toAll=typeof(FirstPersonViewModel).GetField("ShowToAll",Any);object was=null;if(toAll!=null && toAll.IsStatic){was=toAll.GetValue(null);toAll.SetValue(null,true);}
        Transform Bone(string n)=>vm.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name==n || t.name.EndsWith(":"+n));
        var r=Bone(body.GetBoneTransform(HumanBodyBones.RightHand).name);var l=Bone(body.GetBoneTransform(HumanBodyBones.LeftHand).name);
        var right=r?r.position:own.transform.position+own.transform.forward*.5f;var left=l?l.position:right;
        var middle=(right+left)*.5f;if((left-right).magnitude>.7f)middle=right;
        var basis=Quaternion.Euler(0,own.transform.eulerAngles.y,0);
        // Subscribed last, so it has the last word after the view hides itself from every camera but the player's.
        RenderPipelineManager.beginCameraRendering+=ShowOutside;var row=new List<Texture2D>();around.Add(row);
        try{Alone(parts,()=>
        {
            foreach(var (n,dir,at,far) in new[]{("left",new Vector3(-1,.12f,.1f),middle,1.7f),("front right",new Vector3(.75f,.25f,1),middle,1.7f),("above",new Vector3(.02f,1,-.12f),middle,1.7f),("hand",new Vector3(-.55f,.35f,.8f),right,.62f)}.Select(v=>Flag("-close")?(v.Item1,v.Item2,middle,.5f):v))
            {
                eye.transform.position=at+basis*dir.normalized*far;eye.transform.LookAt(at,n=="above"?basis*Vector3.forward:Vector3.up);
                var rt=RenderTexture.GetTemporary(Cw,Ch,24,RenderTextureFormat.Default,RenderTextureReadWrite.Default,4);eye.targetTexture=rt;eye.Render();eye.targetTexture=null;
                Graphics.Blit(rt,cell);RenderTexture.ReleaseTemporary(rt);
                row.Add(Label(Read(cell),what+" from "+n));
            }
        });}
        finally{RenderPipelineManager.beginCameraRendering-=ShowOutside;}
        if(toAll!=null && toAll.IsStatic)toAll.SetValue(null,was);
    }

    // ---- lettering ----------------------------------------------------------------------------------------------------------
    // Three dots wide and five high, by rows from the top.
    const string Glyphs="A010101111101101B110101110101110C011100100100011D110101101101110E111100110100111F111100110100100G011100101101011H101101111101101I111010010010111J001001001101010K101101110101101L100100100100111M101111111101101N110101101101101O010101101101010P110101110100100Q010101101110011R110101110101101S011100010001110T111010010010010U101101101101111V101101101101010W101101111111101X101101010101101Y101101010010010Z111001010100111"+
        "0111101101101111"+"1010110010010111"+"2110001010100111"+"3110001010001110"+"4101101111001001"+"5111100110001110"+"6011100111101111"+"7111001010010010"+"8111101111101111"+"9111101111001110"+".000000000000010"+"*000101010101000"+"+000010111010000";
    static readonly Dictionary<char,string> font=Enumerable.Range(0,Glyphs.Length/16).ToDictionary(i=>Glyphs[i*16],i=>Glyphs.Substring(i*16+1,15));
    static Texture2D Label(Texture2D t,string text)
    {
        const int S=2;text=text.ToUpperInvariant();int wide=Mathf.Min(t.width,text.Length*4*S+6),tall=5*S+6,top=t.height-1;var px=t.GetPixels32();
        for(int y=0;y<tall;y++)for(int x=0;x<wide;x++)px[(top-y)*t.width+x]=new Color32(12,12,14,255);
        for(int i=0;i<text.Length;i++)
        {
            if(!font.TryGetValue(text[i],out var g))continue;
            for(int k=0;k<15;k++)if(g[k]=='1')for(int a=0;a<S;a++)for(int b=0;b<S;b++)
            {
                int x=4+(i*4+k%3)*S+a,y=3+(k/3)*S+b;if(x<t.width)px[(top-y)*t.width+x]=new Color32(255,236,170,255);
            }
        }
        t.SetPixels32(px);t.Apply();return t;
    }

    // ---- the attack tables --------------------------------------------------------------------------------------------------
    const string Tables="Art/FirstPerson/";
    static IEnumerable<(string slot,AttackDefinition a)> Of(CombatMoveset m)
    {
        m.Normalize();
        for(int i=0;i<(m.combo?.Length??0);i++)yield return ($"combo{i+1}",m.combo[i]);
        yield return ("heavy",m.heavy);yield return ("rushLight",m.rushLight);yield return ("rushHeavy",m.rushHeavy);
        if(m.moves!=null)foreach(var a in m.moves)yield return ("move",a);
    }
    static bool Real(AttackDefinition a)=>a!=null && !string.IsNullOrEmpty(a.id) && !string.IsNullOrEmpty(a.clip);
    static string N(float v)=>v.ToString("0.###",CultureInfo.InvariantCulture);
    static CombatMoveset[] Movesets()=>AssetDatabase.FindAssets("t:CombatMoveset",new[]{"Assets/Resources/Loadout"}).Select(g=>AssetDatabase.LoadAssetAtPath<CombatMoveset>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(m=>m.name).ToArray();
    static void Table()
    {
        Directory.CreateDirectory(Tables);var s=new StringBuilder("moveset,stance,guard,slot,id,clip,context,direction,heavy,source,duration,active_from,active_to,chain_from,chain_to,charge,charge_at,full_body,rises\n");int n=0;
        foreach(var m in Movesets())foreach(var (slot,a) in Of(m))
        {
            if(!Real(a))continue;n++;
            s.AppendLine(string.Join(",",m.name,m.stance,m.guard,slot,a.id,a.clip,a.context,a.direction,a.heavy,a.source,N(a.duration),N(a.active.x),N(a.active.y),N(a.chain.x),N(a.chain.y),a.charge,a.charge?N(a.ChargePoint):"",a.fullBody,a.rises));
        }
        File.WriteAllText(Tables+"attacks.csv",s.ToString());Debug.Log($"FPSHEET attacks.csv: {n} attacks in {Movesets().Length} movesets");
    }
    // Starts any attack, whatever the body is doing: an ordinary press is accepted, then the strike is exchanged for this one on its first frame.
    static bool Force(AttackDefinition a)
    {
        c.RestoreStamina(1000);if(!c.Request(false))return false;
        Put("Attack",a);Put("Context",AttackContext.Standing);Put("Direction",a.direction);Put("ComboIndex",a.heavy?-1:0);Put("DeepClip","Deep_"+a.clip);Put("AimClip","High_"+a.clip);
        Put("duration",a.duration);Put("momentumLive",false);Put("owed",false);return true;
    }
    static IEnumerator Paths()
    {
        var s=new StringBuilder("clip,hands,weapon,moveset,id,source,progress,blade_x,blade_y,blade_z,edge_x,edge_y,edge_z,grip_x,grip_y,grip_z,right_hand_x,right_hand_y,right_hand_z,left_hand_x,left_hand_y,left_hand_z\n");
        var done=new HashSet<string>();var styles=new HashSet<string>();var refused=new List<string>();int rows=0;
        var r=body.GetBoneTransform(HumanBodyBones.RightHand);var l=body.GetBoneTransform(HumanBodyBones.LeftHand);var rf=body.GetBoneTransform(HumanBodyBones.RightLowerArm);var lf=body.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        var kits=new List<(string item,int hands)>{("",0)};
        // The representative arms first, then the plain iron ones: they stand for their kind.
        foreach(var d in all.Where(d=>d.equippedModel && d.category==ItemKind.Weapon && !d.name.StartsWith("Pick")).OrderBy(d=>Array.IndexOf(KeyKits,d.name) is var at && at>=0 && d.name.StartsWith("Armory")?at:d.name.StartsWith("ArmoryIron")?100:101))
        {
            if(!Grips.MustTwoHand(d))kits.Add((d.name,1));
            if(Grips.MustTwoHand(d) || Grips.TwoHandOk(d))kits.Add((d.name,2));
        }
        foreach(var d in all.Where(d=>d.equippedModel && Grips.Braceable(d)))kits.Add((d.name,2));
        foreach(var (name,hands) in kits)
        {
            var def=all.FirstOrDefault(d=>d.name==name);
            foreach(var _ in Kit(name==""?new string[0]:new[]{name}))yield return null;
            var entry=bag.items.FirstOrDefault(i=>i.definition==def && i.equipped);
            if(entry!=null && !def.paired && entry.twoHands!=(hands==2)){entry.twoHands=hands==2;entry.gripSet=true;bag.GripCommit();foreach(var _ in Wait(.8f))yield return null;foreach(var _ in Free())yield return null;}
            var style=c.Style;string hold=!c.Weapon?c.Braced?"braced shield":"fists":c.Weapon.paired?"pair":c.HeldTwoHanded?"two":"one";
            if(name!="" && !c.Weapon && !c.Braced){refused.Add($"{name} ({hands}): not in hand");continue;}
            styles.Add(style.name);
            // Fists are measured from the raised stance, not from hanging arms.
            if(hold=="fists"){c.Request(false);foreach(var _ in Free())yield return null;}
            var twin=c.Weapon && c.Weapon.paired && WeaponArts.Of(c)?WeaponArts.Of(c).Twin:null;
            foreach(var (slot,a) in Of(style))
            {
                if(!Real(a) || !done.Add(a.clip+"/"+hold))continue;
                foreach(var _ in Free())yield return null;
                if(!Force(a)){refused.Add($"{style.name} {a.clip} ({hold})");done.Remove(a.clip+"/"+hold);continue;}
                var took=new List<(float t,Vector3[] v)>();
                var yaw=Quaternion.Inverse(Quaternion.Euler(0,p.transform.eulerAngles.y,0));
                void Note(float t)
                {
                    var from=own.transform.position;bool leftHand=a.source is StrikeSource.LeftHand;
                    // The thing that strikes: the blade in that hand, else the fist with its forearm's direction.
                    var m=c.Contact==null?null:c.Braced?c.Contact.OffModel:leftHand?twin:c.Weapon?c.Contact.Model:null;
                    var dir=m?m.up:leftHand?(l.position-lf.position).normalized:(r.position-rf.position).normalized;var face=m?m.forward:Vector3.zero;var grip=m?m.position:leftHand?l.position:r.position;
                    took.Add((t,new[]{yaw*dir,yaw*face,yaw*(grip-from),yaw*(r.position-from),yaw*(l.position-from)}));
                }
                Note(0);
                while(c.Attack==a){yield return null;if(c.Attack==a)Note(c.Progress);}
                if(took.Count<4){refused.Add($"{style.name} {a.clip} ({hold}): cut short after {took.Count} frames");continue;}
                for(int k=0;k<=10;k++)
                {
                    float t=k*.1f;int hi=took.FindIndex(q=>q.t>=t);if(hi<0)hi=took.Count-1;int lo=Mathf.Max(0,hi-1);
                    float mix=hi==lo?0:Mathf.InverseLerp(took[lo].t,took[hi].t,t);
                    var v=Enumerable.Range(0,5).Select(i=>Vector3.Lerp(took[lo].v[i],took[hi].v[i],mix)).ToArray();v[0].Normalize();v[1].Normalize();
                    s.AppendLine(string.Join(",",new[]{a.clip,hold,name==""?"BareHands":name,style.name,a.id,a.source.ToString(),N(t)}.Concat(v.SelectMany(q=>new[]{N(q.x),N(q.y),N(q.z)}))));rows++;
                }
            }
        }
        Directory.CreateDirectory(Tables);File.WriteAllText(Tables+"attack_paths.csv",s.ToString());
        Debug.Log($"FPSHEET attack_paths.csv: {done.Count} clips by hold, {rows} rows, movesets reached: {string.Join(" ",styles.OrderBy(x=>x))}");
        Debug.Log("FPSHEET movesets not reached: "+string.Join(" ",Movesets().Select(m=>m.name).Where(m=>!styles.Contains(m))));
        var seen=done.Select(d=>d.Split('/')[0]).ToHashSet();
        Debug.Log("FPSHEET clips not measured: "+string.Join(" ",Movesets().SelectMany(m=>Of(m).Where(x=>Real(x.a) && !seen.Contains(x.a.clip)).Select(x=>m.name+":"+x.a.clip)).Distinct()));
        Debug.Log("FPSHEET refused: "+(refused.Count==0?"none":string.Join("; ",refused)));
    }
}
