using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

// CastCheck.InputActions (super-prompt 16, "use explicit Input Action transitions where available"): the ability keys are
// Input Actions behind GameKeys. A keyboard and a pad are added to the Input System for the trial and their state
// events are queued, so every press here comes through the same device path, action and transition as a real key.
public static partial class CastCheck
{
    public static void InputActions()=>Begin("input");
    static Keyboard trialKeys;static Gamepad trialPad;
    static string keptBindings;static bool keptHad,keptSet;
    static InputSettings.BackgroundBehavior keptBackground;static InputSettings.EditorInputBehaviorInPlayMode keptEditor;
    const string BindingStore="Dungeon.Controls.Abilities";
    static void InputBegin()
    {
        keptHad=PlayerPrefs.HasKey(BindingStore);keptBindings=PlayerPrefs.GetString(BindingStore,"");keptSet=true;
        keptBackground=InputSystem.settings.backgroundBehavior;keptEditor=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        trialKeys=InputSystem.AddDevice<Keyboard>("Trial keyboard");
        trialPad=InputSystem.AddDevice<Gamepad>("Trial pad");
    }
    // Called from Finish as well: the saved ability keys are put back exactly as they were found.
    static void InputEnd()
    {
        if(!keptSet)return;
        keptSet=false;
        if(keptHad)PlayerPrefs.SetString(BindingStore,keptBindings);else PlayerPrefs.DeleteKey(BindingStore);
        PlayerPrefs.Save();
        AbilityBindings.Reload();
        if(trialKeys!=null && trialKeys.added)InputSystem.RemoveDevice(trialKeys);
        if(trialPad!=null && trialPad.added)InputSystem.RemoveDevice(trialPad);
        trialKeys=null;trialPad=null;
        InputSystem.settings.backgroundBehavior=keptBackground;InputSystem.settings.editorInputBehaviorInPlayMode=keptEditor;
    }
    static void KeyState(params UnityEngine.InputSystem.Key[] down)=>InputSystem.QueueStateEvent(trialKeys,new KeyboardState(down));
    static void PadState(params GamepadButton[] down){var s=new GamepadState();foreach(var b in down)s=s.WithButton(b);InputSystem.QueueStateEvent(trialPad,s);}

    static IEnumerator InputRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        var ids=new[]{"arcane_bolt","soul_drain","power_strike","mage_light"};
        for(int i=0;i<4;i++)CharacterSkills.Equip(i,ids[i],out _);
        var bolt=AbilityLibrary.Get(ids[0]);var drain=AbilityLibrary.Get(ids[1]);var strike=AbilityLibrary.Get(ids[2]);var lamp=AbilityLibrary.Get(ids[3]);
        InputBegin();
        AbilityBindings.ResetDefaults();
        yield return null;
        var foe=Pinned(5);
        foreach(var _ in Frames(5))yield return null;
        Face(foe.Center);

        // --- What each slot listens to ---------------------------------------------------------------------------------
        {
            var want=new[]{"<Keyboard>/1, <Gamepad>/leftShoulder","<Keyboard>/2, <Gamepad>/rightShoulder","<Keyboard>/3, <Gamepad>/buttonWest","<Keyboard>/4, <Gamepad>/buttonNorth"};
            var got=Enumerable.Range(0,4).Select(AbilityBindings.Controls).ToArray();
            Ok(got.SequenceEqual(want),$"each ability slot is one Input Action bound to its key and its pad button: {string.Join("; ",got.Select((g,i)=>$"slot {i+1} [{g}]"))}");
            // The casting files read no key themselves.
            string root=Application.dataPath+"/Scripts/";
            var words=new[]{"Input.GetKey","Input.GetButton","Input.GetMouseButton","Keyboard.current","Gamepad.current","wasPressedThisFrame","new InputAction"};
            var files=new[]{"AbilityBindings.cs","AbilityCaster.cs","AbilityCasterFlow.cs","AbilityAdvanced.cs","CastRules.cs","CombatMagic.cs"};
            var found=files.SelectMany(f=>{string text=File.ReadAllText(root+f);return words.Where(text.Contains).Select(w=>f+": "+w);}).ToList();
            Ok(found.Count==0,$"no casting file reads a key or makes an action itself; all of it is in GameKeys ({files.Length} files searched for {words.Length} kinds of read{(found.Count>0?": "+string.Join(", ",found):"")})");
        }
        var w0=AbilityBindings.Transitions(0);

        // --- A key held for a few frames: one started, one canceled, one cast ----------------------------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();int p0=w0.Presses,r0=w0.Releases;
            int queued=Time.frameCount,seenAt=-1;
            KeyState(UnityEngine.InputSystem.Key.Digit1);
            for(int i=0;i<6;i++){yield return null;if(seenAt<0 && caster.Requested>before[0])seenAt=Time.frameCount;}
            bool heldSeen=AbilityBindings.Held(0);
            KeyState();
            foreach(var _ in Frames(3))yield return null;
            bool heldAfter=AbilityBindings.Held(0);
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(d[0]==1 && d[6]==1 && Ends(d)==1 && w0.Presses-p0==1 && w0.Releases-r0==1 && heldSeen && !heldAfter && seenAt>=0 && seenAt-queued<=2,
                $"key 1 down for six frames through the keyboard device: started {w0.Presses-p0}, canceled {w0.Releases-r0}; the trial sees the request {seenAt-queued} frame(s) after queuing the event (it is processed at the head of the next frame and the caster takes it in that frame's update); one request, one cast ({Show(d)})");
        }
        // --- Down and up inside one frame: both transitions arrive, the tap still casts ------------------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();int p0=w0.Presses,r0=w0.Releases;
            KeyState(UnityEngine.InputSystem.Key.Digit1);KeyState();
            foreach(var _ in Frames(3))yield return null;
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(d[0]==1 && d[6]==1 && w0.Presses-p0==1 && w0.Releases-r0==1,$"down and up inside one frame: started {w0.Presses-p0}, canceled {w0.Releases-r0}, and the tap is one request and one cast ({Show(d)})");
        }
        // --- Let go and pressed again inside one frame: two presses -------------------------------------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();
            KeyState(UnityEngine.InputSystem.Key.Digit1);
            foreach(var _ in Frames(2))yield return null;
            KeyState();KeyState(UnityEngine.InputSystem.Key.Digit1);
            foreach(var _ in Frames(2))yield return null;
            KeyState();
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(d[0]==2 && Ends(d)==2 && d[3]==1,$"a key let go and pressed again inside one frame is two requests, each ended, and one effect ({Show(d)})");
        }
        // --- A hundred taps at four frame rates ---------------------------------------------------------------------------------
        foreach(int rate in new[]{30,60,120,240})
        {
            Time.captureFramerate=rate;
            foreach(var _ in Frames(5))yield return null;
            var before=Counts();
            for(int n=0;n<25;n++)
            {
                Fresh();foreach(var _ in Ready())yield return null;
                KeyState(UnityEngine.InputSystem.Key.Digit1);yield return null;yield return null;KeyState();
                foreach(var _ in Settle())yield return null;
            }
            var d=Since(before);
            Ok(d[0]==25 && d[6]==25 && d[3]==25 && Ends(d)==25,$"{rate} frames a second: 25 key taps through the device, {Show(d)}");
        }
        Time.captureFramerate=60;
        // --- Hold: the channel lasts while the action is held and ends on its canceled transition -------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            var w1=AbilityBindings.Transitions(1);int r0=w1.Releases;
            var before=Counts();
            KeyState(UnityEngine.InputSystem.Key.Digit2);
            bool sustained=false;
            for(float end=Time.time+drain.castTime+1.2f;Time.time<end;){yield return null;sustained|=caster.Stage==CastStage.Sustained;}
            bool stillOn=caster.Stage==CastStage.Sustained;
            KeyState();
            int frames=0;
            while(frames<30 && caster.Stage==CastStage.Sustained){yield return null;frames++;}
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(sustained && stillOn && frames<=3 && w1.Releases-r0==1 && d[0]==1 && Ends(d)==1,
                $"Hold (Soul Drain on key 2): sustained while the key is down ({stillOn}); the trial sees it ended {frames} frame(s) after queuing the release event (processed at the head of the next frame as the action's canceled transition, the channel closes on the caster's update after that) ({Show(d)})");
        }
        // --- Charge: grows while held, strikes on release -------------------------------------------------------------------------
        {
            Unpin();foe=Pinned(1.6f);foreach(var _ in Frames(5))yield return null;Face(foe.Center);
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();int casts=caster.Casts;
            KeyState(UnityEngine.InputSystem.Key.Digit3);
            float top=0;
            for(float end=Time.time+strike.castTime+.7f;Time.time<end;){yield return null;top=Mathf.Max(top,caster.Charge);}
            bool waited=caster.Casts==casts;
            KeyState();
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(top>0 && waited && d[6]==1 && d[3]==1,$"Charge (Power Strike on key 3): held past the wind-up the charge reached {top:P0} and nothing struck; it strikes on the release ({Show(d)})");
            Unpin();foe=Pinned(5);foreach(var _ in Frames(5))yield return null;Face(foe.Center);
        }
        // --- Toggle through the pad button ----------------------------------------------------------------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            PadState(GamepadButton.North);foreach(var _ in Frames(3))yield return null;PadState();
            for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
            bool lit=caster.Sustaining(lamp);
            foreach(var _ in Ready())yield return null;
            PadState(GamepadButton.North);foreach(var _ in Frames(3))yield return null;PadState();
            foreach(var _ in Frames(5))yield return null;
            bool off=!caster.Sustaining(lamp);
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();
            PadState(GamepadButton.LeftShoulder);foreach(var _ in Frames(3))yield return null;PadState();
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(lit && off && d[0]==1 && d[6]==1,$"pad: Y lights Mage's Light ({lit}) and Y again puts it out ({off}); LB casts slot 1 once ({Show(d)})");
        }
        // --- A menu owns the keys ---------------------------------------------------------------------------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            SettingsMenu.Live.Show(true);
            yield return null;
            bool open=SettingsMenu.Live.Open;
            var before=Counts();
            KeyState(UnityEngine.InputSystem.Key.Digit1);
            foreach(var _ in Frames(4))yield return null;
            int inMenu=Since(before)[0];
            SettingsMenu.Live.Show(false);
            foreach(var _ in Frames(6))yield return null;
            int afterClose=Since(before)[0];
            KeyState();
            foreach(var _ in Frames(3))yield return null;
            KeyState(UnityEngine.InputSystem.Key.Digit1);foreach(var _ in Frames(3))yield return null;KeyState();
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(open && inMenu==0 && afterClose==0 && d[0]==1 && d[6]==1,
                $"with the settings menu open a key press reaches nothing ({inMenu} requests); still held when the menu closes it does not fire late ({afterClose}); the next press casts ({Show(d)})");
        }
        // --- Rebinding moves the action ---------------------------------------------------------------------------------------------
        {
            bool ok=AbilityBindings.Rebind(0,KeyCode.Semicolon,out string said);
            yield return null;
            string now=AbilityBindings.Controls(0);
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();
            KeyState(UnityEngine.InputSystem.Key.Digit1);foreach(var _ in Frames(3))yield return null;KeyState();
            foreach(var _ in Frames(6))yield return null;
            int old=Since(before)[0];
            KeyState(UnityEngine.InputSystem.Key.Semicolon);foreach(var _ in Frames(3))yield return null;KeyState();
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            // A key the Input System has no control for is still read, the old way, and still through GameKeys.
            bool odd=AbilityBindings.Rebind(0,KeyCode.Numlock,out string said2);
            string fallback=AbilityBindings.Controls(0);
            AbilityBindings.ResetDefaults();
            yield return null;
            Fresh();foreach(var _ in Ready())yield return null;
            var again=Counts();
            KeyState(UnityEngine.InputSystem.Key.Digit1);foreach(var _ in Frames(3))yield return null;KeyState();
            foreach(var _ in Settle())yield return null;
            var back=Since(again);
            Ok(ok && now.StartsWith("<Keyboard>/semicolon") && old==0 && d[0]==1 && d[6]==1 && back[6]==1,
                $"rebound to ; ('{said}'): the slot's action is now [{now}], the old key 1 gives {old} requests and ; casts once; after 'Reset to 1 2 3 4' key 1 casts again ({back[6]})");
            Ok(!odd || fallback.Contains("old input"),odd?$"a key with no Input System control (Numlock) keeps working through the old read in GameKeys: [{fallback}]":$"Numlock is refused for an ability ('{said2}'), so no key without an Input System control can be bound");
        }
        Unpin();
        hp.Invulnerable=false;
        InputEnd();
    }
}
