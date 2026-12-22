using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// 2026-12-21, the person: "When I have a shield equipped I don't guard with the shield ... I guard with my sword", and a bow
// must not guard: "the right mouse button should aim and hold left click to pull arrow back and the force it shoots with is
// how long you hold left click, then release to fire", with the keys rebindable.
//   Unity -batchmode -executeMethod GuardBowCheck.Run     prints "GUARDBOW results N checks, M failures"
// On the combat lab's player. Pictures in Logs/Combat/GuardBow (the Unity copy): sword guard, shield guard (front, side,
// first person), bow at rest and aimed (first person).
[InitializeOnLoad]
public static class GuardBowCheck
{
    const string Key="GuardBow.batch";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static string storeWas;
    static GuardBowCheck(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,"run");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=30;
            if(Time.time>240)throw new TimeoutException();
            if(job==null){storeWas=PlayerPrefs.GetString(ControlBindings.Store,null);ControlBindings.ResetDefaults();}
            job??=Steps();
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        ControlBindings.SimClear();
        if(storeWas==null)PlayerPrefs.DeleteKey(ControlBindings.Store);else PlayerPrefs.SetString(ControlBindings.Store,storeWas);
        PlayerPrefs.Save();ControlBindings.Reload();
        SessionState.SetString(Key,"");
        Debug.Log($"GUARDBOW results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static void Check(bool ok,string what){count++;if(!ok)errors++;Debug.Log("GUARDBOW "+(ok?"PASS ":"FAIL ")+what);}
    static ItemDefinition Def(string path){var d=Resources.Load<ItemDefinition>(path);if(!d)throw new Exception("missing "+path);return d;}
    static readonly Vector3 arena=new(0,.12f,-16);

    static IEnumerator Steps()
    {
        EquipmentCasting.Install();
        foreach(var n in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))n.enabled=false;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var c=p.GetComponent<CombatController>();var bag=p.GetComponent<Inventory>();var hp=p.GetComponent<Health>();
        hp.ConfigureState(5000,5000,false);
        var sword=Def("Armory/ArmoryIronSword");var shield=Def("Armory/ArmoryWoodenShield");var bow=Def("Loadout/Longbow");var arrow=Def("Loadout/Arrow");
        void Place(){var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.SetPositionAndRotation(arena,Quaternion.identity);cc.enabled=true;Physics.SyncTransforms();}
        float t;
        IEnumerable Free(){t=0;while(!c.CanInteract && t<4){t+=Time.deltaTime;yield return null;}}
        IEnumerable Frames(int n){for(int i=0;i<n;i++)yield return null;}
        IEnumerable Seconds(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
        int Index(ItemDefinition d)=>bag.items.FindIndex(i=>i.definition==d && !i.equipped);
        bool Worn(ItemDefinition d)=>bag.items.Any(i=>i.definition==d && i.equipped);
        // Gear changes wait until the hands are free to change (CanChangeGear); asked again each frame for a few seconds.
        IEnumerable Equip(ItemDefinition d,GearSlot s){for(float until=Time.time+5;!Worn(d) && Time.time<until;){if(Index(d)>=0)bag.Equip(Index(d),s);yield return null;}foreach(var _ in Seconds(.6f))yield return null;}
        IEnumerable Unequip(ItemDefinition d){for(float until=Time.time+5;Worn(d) && Time.time<until;){bag.Unequip(bag.items.FindIndex(i=>i.definition==d && i.equipped));yield return null;}foreach(var _ in Seconds(.4f))yield return null;}
        bag.ClearItems();
        foreach(var d in new[]{sword,shield,bow})bag.AddItem(d.Create());
        bag.AddItem(arrow.Create(30));
        Place();
        foreach(var _ in Free())yield return null;
        foreach(var _ in Equip(sword,GearSlot.MainHand))yield return null;

        var anim=p.GetComponentInChildren<Animator>();
        Transform Bone(HumanBodyBones b)=>anim?anim.GetBoneTransform(b):null;
        var chest=Bone(HumanBodyBones.Chest)??Bone(HumanBodyBones.Spine);var lHand=Bone(HumanBodyBones.LeftHand);var rHand=Bone(HumanBodyBones.RightHand);
        Vector3 Local(Transform b)=>p.transform.InverseTransformPoint(b.position)-p.transform.InverseTransformPoint(chest.position);
        System.IO.Directory.CreateDirectory("Logs/Combat/GuardBow");
        IEnumerable Shots(string name,bool sides=true)
        {
            foreach(var _ in Frames(12))yield return null;
            var centre=p.transform.position+Vector3.up*1.0f;float yaw=p.transform.eulerAngles.y;
            if(sides)
            {
                CombatLabCheck.Capture(p.playerCamera,$"GuardBow/{name}_front",centre,yaw+155,1.1f);
                CombatLabCheck.Capture(p.playerCamera,$"GuardBow/{name}_side",centre,yaw-90,1.1f);
            }
            CombatLabCheck.Capture(p.playerCamera,$"GuardBow/{name}_first",centre,999);
        }

        // --- Sword alone: the sword is the guard (unchanged). ---------------------------------------------------------------
        foreach(var _ in Shots("sword_stance"))yield return null;
        var swordRest=Local(rHand);
        c.SetGuardInput(true);foreach(var _ in Shots("sword_guard"))yield return null;
        var swordUp=Local(rHand);bool swordGuarded=c.Guarding && !c.ShieldGuarding;
        c.SetGuardInput(false);foreach(var _ in Seconds(.4f))yield return null;
        Check(swordGuarded && (swordUp-swordRest).magnitude>.05f,$"with a sword alone the sword is raised to guard (weapon hand moved {(swordUp-swordRest).magnitude:0.00} m)");

        // --- Sword and shield: the shield is the guard. ----------------------------------------------------------------------
        foreach(var _ in Equip(shield,GearSlot.OffHand))yield return null;
        Check(CombatController.IsShield(shield) && CombatController.IsShield(Def("Loadout/Exotic/MirroredBuckler")) && CombatController.IsShield(Def("Loadout/Ward")) && !CombatController.IsShield(Def("Loadout/Symbol")),"the Wooden Shield, the buckler and the Ward count as shields; a holy symbol does not");
        Check(c.Shielded && !c.Braced && c.Weapon==sword,$"sword in hand and the Wooden Shield on the off arm (shielded {c.Shielded}, braced {c.Braced})");
        foreach(var _ in Shots("shield_stance"))yield return null;
        var offRest=Local(lHand);var mainRest=Local(rHand);
        c.SetGuardInput(true);foreach(var _ in Shots("shield_guard"))yield return null;
        var offUp=Local(lHand);var mainUp=Local(rHand);
        Check(c.Guarding && c.ShieldGuarding,"guarding with a shield worn is a shield guard");
        var live=p.GetComponentInChildren<LiveCharacterAnimation>();
        Debug.Log($"GUARDBOW note gait shield guard {(live!=null && live.Gait!=null?live.Gait.ShieldGuardShown:-1)} blend {c.Blend} anim {anim?.name} lHand {lHand?.name} {lHand.position} frame {Time.frameCount}");
        Check(offUp.y-offRest.y>.08f && offUp.z>=offRest.z-.02f,$"the shield hand comes up in front to guard (rise {offUp.y-offRest.y:0.00} m, forward {offUp.z-offRest.z:0.00} m)");
        // Since the Halfway body the sword is drawn back to the side of the raised shield (its hilt stood in the board): it may go
        // back and down, not up or forward as a guard does.
        Check(mainUp.z<mainRest.z+.05f && mainUp.y<mainRest.y+.05f,
            $"the sword stays in its ready stance instead of blocking (sword hand up {mainUp.y-mainRest.y:0.00} m, forward {mainUp.z-mainRest.z:0.00} m, against {(swordUp-swordRest).magnitude:0.00} m for a sword guard)");
        // The blow lands on the shield: the shield wears, the sword does not.
        var actor=new GameObject("GuardBow attacker").transform;
        actor.position=p.transform.position+p.transform.forward*2;
        var sh=bag.Gear(GearSlot.OffHand);var sw=bag.Gear(GearSlot.MainHand);
        float shieldWas=bag.Condition(sh),swordWas=bag.Condition(sw);int hpWas=hp.CurrentHealth;
        hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,"guardbow-test","trial",30,.3f,0,null,-p.transform.forward));
        foreach(var _ in Frames(2))yield return null;
        Check(hpWas-hp.CurrentHealth<30 && bag.Condition(sh)<shieldWas && Mathf.Approximately(bag.Condition(sw),swordWas),
            $"a blocked blow is taken on the shield: {hpWas-hp.CurrentHealth} of 30 through, shield {shieldWas:P0} -> {bag.Condition(sh):P0}, sword {swordWas:P0} -> {bag.Condition(sw):P0}");
        c.SetGuardInput(false);foreach(var _ in Free())yield return null;foreach(var _ in Seconds(.5f))yield return null;

        // --- The bow: no guard; aim, draw, loose. --------------------------------------------------------------------------
        foreach(var _ in Unequip(shield))yield return null;foreach(var _ in Equip(bow,GearSlot.MainHand))yield return null;
        var arts=WeaponArts.Of(c);
        Check(c.Weapon==bow && arts && arts.HoldsBow && c.CannotGuard,$"the longbow is in hand ({c.Weapon?.name})");
        if(!arts || c.Weapon!=bow)yield break;
        c.SetGuardInput(true);foreach(var _ in Frames(4))yield return null;
        bool guardedBow=c.Guarding;c.SetGuardInput(false);
        ControlBindings.SimPress(ControlAction.Guard);foreach(var _ in Frames(4))yield return null;
        bool guardedKey=c.Guarding;
        Check(!guardedBow && !guardedKey,$"a bow cannot guard, by the guard call or the guard key (guarding {guardedBow}/{guardedKey})");
        Check(ControlBindings.Key(ControlAction.Aim)==KeyCode.Mouse1 && ControlBindings.AimSharesGuard && arts.Aiming,
            $"the guard key (right mouse) aims the bow instead (aiming {arts.Aiming})");
        foreach(var _ in Shots("bow_rest",false))yield return null;
        float fov0=-1;
        ControlBindings.SimRelease(ControlAction.Guard);foreach(var _ in Seconds(.5f))yield return null;
        fov0=p.playerCamera.fieldOfView;
        foreach(var _ in Shots("bow_idle",false))yield return null;
        Check(!arts.Aiming && arts.AimShown==0,$"letting go of right mouse stops aiming (fov {fov0:0.0})");
        // The world's field of view is a setting now (GameSettings.WorldView), and the arms' own view keeps the camera at it.
        Check(Mathf.Abs(fov0-GameSettings.WorldView)<.01f,$"with no aim the world is seen at the player's own field of view ({fov0:0.0}, set to {GameSettings.WorldView:0.0})");
        ControlBindings.SimPress(ControlAction.Aim);foreach(var _ in Seconds(.5f))yield return null;
        float fovAim=p.playerCamera.fieldOfView;
        Check(arts.Aiming && fovAim<fov0*.8f && Mathf.Abs(fovAim-fov0*BowTuning.Live.aimZoom)<.05f,$"aiming narrows the view ({fov0:0.0} -> {fovAim:0.0} degrees, {BowTuning.Live.aimZoom:0.00} of it)");
        foreach(var _ in Shots("bow_aim",false))yield return null;
        // Draw time sets the force: a short draw and a full draw (the attack button, which is the draw by default).
        int loosed=arts.Loosed;
        c.Press();foreach(var _ in Seconds(.75f))yield return null;float shortCharge=arts.Charge;bool drawing=arts.Drawing;c.Release();
        var shortArrow=arts.Last;float shortSpeed=shortArrow?Speed(shortArrow):0;
        foreach(var _ in Seconds(.4f))yield return null;
        c.Press();foreach(var _ in Seconds(1.7f))yield return null;foreach(var _ in Shots("bow_draw_aimed",false))yield return null;float fullCharge=arts.Charge;c.Release();
        var fullArrow=arts.Last;var fullAlong=fullArrow?Vel(fullArrow).normalized:Vector3.zero;var eye=p.playerCamera.transform.forward;
        float fullSpeed=fullArrow?Speed(fullArrow):0;
        Check(drawing && arts.Loosed==loosed+2 && shortSpeed>0 && fullSpeed>0,$"holding the attack button draws and letting go looses ({arts.Loosed-loosed} arrows)");
        Check(shortCharge>0 && shortCharge<.6f && fullCharge>=.99f && fullSpeed>shortSpeed*1.4f,
            $"the longer the draw, the harder the shot (charge {shortCharge:0.00} -> {fullSpeed:0.0} m/s at {fullCharge:0.00}, against {shortSpeed:0.0} m/s)");
        // An aimed arrow flies true: along the middle of the screen.
        Check(fullArrow && Vector3.Angle(fullAlong,eye)<6,$"the aimed arrow flies toward the middle of the screen ({Vector3.Angle(fullAlong,eye):0.0} degrees off the view)");
        ControlBindings.SimRelease(ControlAction.Aim);foreach(var _ in Seconds(.5f))yield return null;
        Check(!arts.Aiming && Mathf.Abs(p.playerCamera.fieldOfView-fov0)<.01f,$"the view is given back exactly ({p.playerCamera.fieldOfView:0.00} degrees)");

        // --- Rebinding: aim and draw are in the Controls tab and move to keys of their own. --------------------------------
        var rows=SkillsPanel.ControlRows();string row=null;
        for(int i=0;i<rows.GetLength(0);i++)if(rows[i,0].StartsWith("Bow"))row=rows[i,1];
        Check(row=="Right mouse  /  Left mouse",$"the Controls tab lists the bow's aim and draw keys ({row})");
        Check(!ControlBindings.Rebind(ControlAction.DrawBow,KeyCode.E,out var refused) && ControlBindings.Key(ControlAction.Use)==KeyCode.E && ControlBindings.DrawOnAttack,$"a swap that would push use onto the attack button is refused ({refused})");
        Check(ControlBindings.Rebind(ControlAction.Aim,KeyCode.Mouse3,out var said) && ControlBindings.Key(ControlAction.Aim)==KeyCode.Mouse3 && ControlBindings.Key(ControlAction.Guard)==KeyCode.Mouse1,
            $"aim moves to Mouse 4 and guard stays on right mouse ({said})");
        Check(ControlBindings.Rebind(ControlAction.DrawBow,KeyCode.Mouse4,out said) && !ControlBindings.DrawOnAttack,$"the draw moves to Mouse 5 ({said})");
        Check(!ControlBindings.Rebind(ControlAction.Aim,KeyCode.Mouse0,out refused),$"no other control can take the attack button ({refused})");
        loosed=arts.Loosed;
        c.Press();foreach(var _ in Seconds(.8f))yield return null;bool attackDraws=arts.Drawing;c.Release();
        ControlBindings.SimPress(ControlAction.DrawBow);foreach(var _ in Seconds(1.0f))yield return null;bool keyDraws=arts.Drawing;
        ControlBindings.SimRelease(ControlAction.DrawBow);foreach(var _ in Frames(4))yield return null;
        Check(!attackDraws && keyDraws && arts.Loosed==loosed+1,$"on its own key the draw follows that key and the attack button no longer draws (attack {attackDraws}, key {keyDraws}, loosed {arts.Loosed-loosed})");
        ControlBindings.SimPress(ControlAction.Aim);foreach(var _ in Frames(4))yield return null;bool aimMoved=arts.Aiming;ControlBindings.SimRelease(ControlAction.Aim);
        ControlBindings.SimPress(ControlAction.Guard);foreach(var _ in Frames(4))yield return null;bool rightAims=arts.Aiming;ControlBindings.SimRelease(ControlAction.Guard);
        Check(aimMoved && !rightAims,$"aim follows its new key and right mouse no longer aims ({aimMoved}/{rightAims})");
        Check(ControlBindings.Rebind(ControlAction.DrawBow,KeyCode.Mouse0,out said) && ControlBindings.DrawOnAttack,$"the draw can go back to the attack button ({said})");
        ControlBindings.ResetDefaults();
        Check(ControlBindings.Key(ControlAction.Aim)==KeyCode.Mouse1 && ControlBindings.DrawOnAttack && PlayerPrefs.GetString(ControlBindings.Store,"")=="","reset brings back right mouse to aim and left mouse to draw");

        // --- Back to the sword and shield: right mouse guards with the shield again. ---------------------------------------
        foreach(var _ in Equip(sword,GearSlot.MainHand))yield return null;
        foreach(var _ in Equip(shield,GearSlot.OffHand))yield return null;
        ControlBindings.SimPress(ControlAction.Guard);foreach(var _ in Frames(6))yield return null;
        Check(c.Guarding && c.ShieldGuarding && !arts.Aiming,$"with the sword and shield back in hand, right mouse guards with the shield (guarding {c.Guarding}, shield {c.ShieldGuarding})");
        ControlBindings.SimRelease(ControlAction.Guard);foreach(var _ in Frames(4))yield return null;
        Object.Destroy(actor.gameObject);
    }
    static Vector3 Vel(Arrow a)
    {
        var f=typeof(Arrow).GetField("velocity",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public);
        return f!=null?(Vector3)f.GetValue(a):Vector3.zero;
    }
    static float Speed(Arrow a)=>Vel(a).magnitude;
}
