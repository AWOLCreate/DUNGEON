using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using K=UnityEngine.InputSystem.Key;

// Build queue items 3 and 4: every core control rebinds from one table (ControlBindings), and a late feint on the shared
// feint / draw key never sheathes the weapon mid-fight.
//   -executeMethod ControlsCheck.Run   prints "CONTROLS results N checks, M failures"
// Camp first (the table, the Controls page, walking, the pack key, the feint guard with a mace in hand), then the guild and
// a dungeon (a changed key and a changed walking key are still in force after travel), then Reset to defaults.
// The player's own stored keys are set aside first and put back at the end.
[InitializeOnLoad]
public static class ControlsCheck
{
    const string Key="Dungeon.ControlsCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string storeWas,abilitiesWas;
    static Keyboard keys;
    static InputSettings.BackgroundBehavior background;static InputSettings.EditorInputBehaviorInPlayMode editorInput;
    static ControlsCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("CONTROLS FAIL "+what);}else Debug.Log("CONTROLS ok "+what);}
    static void Note(string what)=>Debug.Log("CONTROLS note "+what);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null)
        {
            storeWas=PlayerPrefs.GetString(ControlBindings.Store,null);abilitiesWas=PlayerPrefs.GetString("Dungeon.Controls.Abilities",null);
            background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keys=InputSystem.AddDevice<Keyboard>("Trial keyboard");
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        ControlBindings.SimClear();
        if(keys!=null && keys.added)InputSystem.RemoveDevice(keys);
        InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
        void Restore(string store,string value){if(value==null)PlayerPrefs.DeleteKey(store);else PlayerPrefs.SetString(store,value);}
        Restore(ControlBindings.Store,storeWas);Restore("Dungeon.Controls.Abilities",abilitiesWas);PlayerPrefs.Save();
        ControlBindings.Reload();AbilityBindings.Reload();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"CONTROLS results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerable<object> Frames(int n){for(int i=0;i<n;i++)yield return null;}
    static IEnumerable<object> Player()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>() && DungeonParty.Local<PlayerAttack>(),120f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
    }
    static IEnumerable<object> Tap(K k)
    {
        InputSystem.QueueStateEvent(keys,new KeyboardState(k));yield return null;yield return null;
        InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;yield return null;
    }
    static IEnumerable<object> Press(ControlAction a){ControlBindings.SimPress(a);yield return null;yield return null;ControlBindings.SimRelease(a);yield return null;yield return null;}
    static PlayerInput Input()=>DungeonParty.Local<PlayerAttack>()?.GetComponent<PlayerInput>();
    static string Row(string name){var rows=SkillsPanel.ControlRows();for(int i=0;i<rows.GetLength(0);i++)if(rows[i,0].StartsWith(name))return rows[i,1];return null;}

    static IEnumerator<object> Play()
    {
        foreach(var _ in Player())yield return null;
        ControlBindings.ResetDefaults();AbilityBindings.ResetDefaults();
        var rules=CombatTuning.Live;

        // --- Defaults are today's layout -------------------------------------------------------------------------------
        var today=new Dictionary<ControlAction,KeyCode>{
            {ControlAction.Forward,KeyCode.W},{ControlAction.Back,KeyCode.S},{ControlAction.Left,KeyCode.A},{ControlAction.Right,KeyCode.D},
            {ControlAction.Jump,KeyCode.Space},{ControlAction.Sprint,KeyCode.LeftShift},{ControlAction.Crouch,KeyCode.LeftControl},
            {ControlAction.Dodge,rules.dodgeKey},{ControlAction.Guard,KeyCode.Mouse1},{ControlAction.Feint,rules.feintKey},{ControlAction.Draw,KeyCode.Q},
            {ControlAction.Finish,rules.executeKey},{ControlAction.Use,KeyCode.E},{ControlAction.PickUp,KeyCode.F},{ControlAction.Drop,KeyCode.G},
            {ControlAction.Inventory,KeyCode.I},{ControlAction.Skills,KeyCode.K},{ControlAction.Aim,KeyCode.Mouse1},{ControlAction.DrawBow,KeyCode.Mouse0}};
        var wrong=ControlBindings.All.Where(a=>ControlBindings.Key(a)!=today[a]).ToArray();
        Ok(wrong.Length==0 && ControlBindings.All.Length==today.Count,$"every control starts on today's key ({(wrong.Length==0?"all "+today.Count:string.Join(", ",wrong))})");
        Ok(rules.feintKey==KeyCode.Q && ControlBindings.FeintSharesDraw,"feint and draw / sheathe share Q by default");
        Ok(Row("Move / look")=="W A S D  /  mouse" && Row("Sprint")=="Left Shift" && Row("Crouch")=="Left Ctrl" && Row("Jump")=="Space" && Row("Guard")=="Right mouse" &&
           Row("Dodge")=="Left Alt" && Row("Feint")=="Q" && Row("Draw / sheathe")=="Q" && Row("Pick up")=="F" && Row("Use")=="E" && Row("Drop")=="G" && Row("Inventory")=="I" && Row("Skills & Magic")=="K",
           "the Controls page lists today's layout, feint and draw / sheathe on separate lines");
        Ok(ControlBindings.Effective(Input(),ControlAction.Forward)=="<Keyboard>/w" && ControlBindings.Effective(Input(),ControlAction.Jump)=="<Keyboard>/space",
           $"walking and jumping are on their own keys untouched (forward {ControlBindings.Effective(Input(),ControlAction.Forward)})");

        // --- Rebinding: refused, swapped, never doubled -------------------------------------------------------------------
        string said,ab="";
        Ok(!ControlBindings.Rebind(ControlAction.Use,KeyCode.Mouse0,out said) && !ControlBindings.Rebind(ControlAction.Use,KeyCode.Escape,out _) &&
           !ControlBindings.Rebind(ControlAction.Use,KeyCode.R,out _) && !ControlBindings.Rebind(ControlAction.Use,KeyCode.J,out _) && ControlBindings.Key(ControlAction.Use)==KeyCode.E,
           $"attack, Escape and the fixed shortcuts cannot be taken ({said})");
        Ok(!ControlBindings.Rebind(ControlAction.Use,AbilityBindings.Key(0),out said) && !ControlBindings.Rebind(ControlAction.Use,GripBindings.Key,out _) && ControlBindings.Key(ControlAction.Use)==KeyCode.E,
           $"an ability key and the grip key are refused ({said})");
        Ok(!ControlBindings.Rebind(ControlAction.Forward,rules.high,out said) && ControlBindings.Key(ControlAction.Forward)==KeyCode.W,$"an attack-direction key is refused ({said})");
        Ok(ControlBindings.Rebind(ControlAction.PickUp,KeyCode.E,out said) && ControlBindings.Key(ControlAction.PickUp)==KeyCode.E && ControlBindings.Key(ControlAction.Use)==KeyCode.F,
           $"two controls asking for one key swap ({said})");
        var doubled=ControlBindings.All.Where(a=>ControlBindings.All.Any(b=>b<a && ControlBindings.Key(a)==ControlBindings.Key(b) &&
            !ControlBindings.Shareable(a,b))).ToArray();
        Ok(doubled.Length==0,"no two controls share a key except feint and draw, and guard and aim");
        Ok(ControlBindings.Rebind(ControlAction.Use,KeyCode.P,out said) && ControlBindings.Key(ControlAction.Use)==KeyCode.P && !AbilityBindings.Rebind(0,KeyCode.P,out ab) && ab.Contains("use"),
           $"a rebound control's key is refused for an ability ({ab})");
        Ok(AbilityBindings.Rebind(0,KeyCode.F,out ab) && AbilityBindings.Key(0)==KeyCode.F,$"the key it gave up is free for an ability ({ab})");
        AbilityBindings.ResetDefaults();
        Ok(!AbilityBindings.Rebind(0,KeyCode.W,out ab) && ab.Contains("movement"),$"a walking key is still refused for an ability ({ab})");
        ControlBindings.Reload();
        Ok(ControlBindings.Key(ControlAction.Use)==KeyCode.P && ControlBindings.Key(ControlAction.PickUp)==KeyCode.E,"changed keys are kept between sessions");
        Ok(Row("Use")=="P" && Row("Pick up")=="E","the Controls page shows the changed keys");
        Ok(PlayerPrefs.GetString(ControlBindings.Store,"").Split(',').Length==2,$"only changed keys are stored ({PlayerPrefs.GetString(ControlBindings.Store,"")})");

        // --- A rebound key works in play ----------------------------------------------------------------------------------
        var player=DungeonParty.Local<PlayerAttack>();
        var pack=player.GetComponent<InventoryPanel>();
        Ok(ControlBindings.Rebind(ControlAction.Inventory,KeyCode.L,out said),$"the pack goes on L ({said})");
        foreach(var _ in Tap(K.I))yield return null;
        bool byI=pack && pack.IsOpen;
        foreach(var _ in Tap(K.L))yield return null;
        bool byL=pack && pack.IsOpen;
        foreach(var _ in Tap(K.L))yield return null;
        Ok(!byI && byL && pack && !pack.IsOpen,$"L opens and closes the pack and I no longer does (I {byI}, L {byL})");
        var sa=player.GetComponent<StarterAssets.StarterAssetsInputs>();
        Ok(ControlBindings.Rebind(ControlAction.Forward,KeyCode.Semicolon,out said),$"forward moves off W ({said})");
        var fwd=ControlBindings.Key(ControlAction.Forward);
        string path=ControlBindings.Effective(Input(),ControlAction.Forward);
        Ok(path==GameKeys.Path(fwd),$"the walking action answers to the new key ({path})");
        var fk=K.Semicolon;
        // A batch editor has no keyboard when the player starts, so its PlayerInput pairs none: give it the trial keyboard
        // (and a trial mouse, which the keyboard-and-mouse scheme asks for), as a player's own devices are paired.
        var pi=Input();
        if(pi && pi.devices.Count==0)
        {
            var mouse=Mouse.current??InputSystem.AddDevice<Mouse>("Trial mouse");
            pi.SwitchCurrentControlScheme("KeyboardMouse",keys,mouse);
            foreach(var _ in Frames(2))yield return null;
            Note($"paired the trial keyboard: {string.Join(", ",pi.devices.Select(d=>d.name))}");
        }
        float before=sa?sa.move.y:0;
        InputSystem.QueueStateEvent(keys,new KeyboardState(fk));
        foreach(var _ in Frames(4))yield return null;
        float pressed=sa?sa.move.y:0;
        InputSystem.QueueStateEvent(keys,new KeyboardState(K.W));
        foreach(var _ in Frames(4))yield return null;
        float byW=sa?sa.move.y:0;
        InputSystem.QueueStateEvent(keys,new KeyboardState());
        foreach(var _ in Frames(4))yield return null;
        if(Input() && Input().user.valid)Note($"player input devices: {string.Join(", ",Input().devices.Select(d=>d.name))}");
        Ok(pressed>.5f && byW<.1f,$"the new forward key walks the player and W no longer does (move.y {before:0.##} -> {pressed:0.##}; W {byW:0.##})");

        // --- Item 4: draw / sheathe and the late feint ---------------------------------------------------------------------
        var bag=DungeonParty.Local<Inventory>();var combat=player.GetComponent<CombatController>();var hp=player.GetComponent<Health>();
        var mace=Resources.Load<ItemDefinition>("Loadout/Mace");
        if(!bag.items.Any(i=>i.definition==mace))bag.AddItem(mace.Create());
        int at=bag.items.FindIndex(i=>i.definition==mace);
        for(float until=Time.time+4;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,GearSlot.MainHand);yield return null;}
        LootItemData Hand()=>bag.Gear(GearSlot.MainHand);
        IEnumerable<object> Settle(){for(float until=Time.time+5;(combat.Attack!=null || !combat.CanInteract || combat.Phase!=CombatPhase.Idle && combat.Phase!=CombatPhase.Ready) && Time.time<until;)yield return null;foreach(var _ in Wait(.7f))yield return null;}
        IEnumerable<object> Drawn(bool want){foreach(var _ in Settle())yield return null;if(Hand()!=null && Hand().sheathed==want)bag.ToggleDraw();foreach(var _ in Settle())yield return null;}
        string State()=>$"phase {combat.Phase}, interact {combat.CanInteract}, gear {combat.CanChangeGear}, attack {combat.Attack!=null}, since hit {player.SinceStruck:0.0} s, menu {combat.MenuOpen}, sheathed {Hand()?.sheathed}";
        Ok(Hand()?.definition==mace,"a mace is in hand for the feint trials");
        foreach(var _ in Drawn(true))yield return null;
        foreach(var _ in Press(ControlAction.Draw))yield return null;
        foreach(var _ in Settle())yield return null;
        Ok(Hand()!=null && Hand().sheathed,"Q outside combat sheathes the weapon");
        foreach(var _ in Press(ControlAction.Draw))yield return null;
        foreach(var _ in Settle())yield return null;
        Ok(Hand()!=null && !Hand().sheathed,"Q outside combat draws it again");
        // A late feint: the strike has committed, so feint cannot withdraw it and the press falls through.
        for(float until=Time.time+6;combat.Stamina<99f && Time.time<until;)yield return null;
        combat.Press();combat.Release();
        for(float until=Time.time+2;combat.Phase!=CombatPhase.Active && combat.Phase!=CombatPhase.Recovery && Time.time<until;)yield return null;
        var phase=combat.Phase;int feints=combat.Feints;
        foreach(var _ in Press(ControlAction.Feint))yield return null;
        Ok((phase==CombatPhase.Active || phase==CombatPhase.Recovery) && combat.Feints==feints && Hand()!=null && !Hand().sheathed,$"a late Q in the middle of a swing ({phase}) never sheathes the weapon");
        foreach(var _ in Settle())yield return null;
        // Struck: for half a second the press waits, then it draws and sheathes again.
        hp.ConfigureState(100,Mathf.Max(20,hp.CurrentHealth-10),false);
        foreach(var _ in Frames(2))yield return null;
        foreach(var _ in Press(ControlAction.Draw))yield return null;
        bool keptWhenStruck=Hand()!=null && !Hand().sheathed;
        foreach(var _ in Wait(ControlBindings.StruckGrace+.2f))yield return null;
        Note("after the hit: "+State());
        foreach(var _ in Settle())yield return null;
        foreach(var _ in Press(ControlAction.Draw))yield return null;
        foreach(var _ in Settle())yield return null;
        Ok(keptWhenStruck && Hand()!=null && Hand().sheathed,$"just after a hit Q does nothing; half a second later it sheathes (kept {keptWhenStruck}, then sheathed {Hand()?.sheathed}, health {hp.CurrentHealth}, phase {combat.Phase})");
        Ok(ControlBindings.DrawWaits(CombatPhase.Startup,9) && ControlBindings.DrawWaits(CombatPhase.Active,9) && ControlBindings.DrawWaits(CombatPhase.Recovery,9) &&
           ControlBindings.DrawWaits(CombatPhase.Stagger,9) && ControlBindings.DrawWaits(CombatPhase.Idle,.2f) && !ControlBindings.DrawWaits(CombatPhase.Idle,9) && !ControlBindings.DrawWaits(CombatPhase.Ready,9),
           "the guard covers a strike, its recovery, reeling and half a second after a hit, and nothing else");
        // Feint on its own key: Q is draw and sheathe only, and the feint key never sheathes.
        Ok(ControlBindings.Rebind(ControlAction.Feint,KeyCode.Mouse3,out said) && !ControlBindings.FeintSharesDraw && ControlBindings.Key(ControlAction.Draw)==KeyCode.Q,$"feint moves to a side mouse button ({said})");
        Ok(Row("Feint")=="Mouse 4" && Row("Draw / sheathe")=="Q","the Controls page shows feint and draw / sheathe apart");
        foreach(var _ in Drawn(true))yield return null;
        foreach(var _ in Press(ControlAction.Feint))yield return null;
        foreach(var _ in Settle())yield return null;
        bool feintKept=Hand()!=null && !Hand().sheathed;
        Note("feint on its own key: "+State());
        foreach(var _ in Press(ControlAction.Draw))yield return null;
        foreach(var _ in Settle())yield return null;
        Ok(feintKept && Hand()!=null && Hand().sheathed,"the feint key alone never sheathes; Q alone does");
        for(float until=Time.time+6;combat.Stamina<99f && Time.time<until;)yield return null;
        foreach(var _ in Drawn(true))yield return null;
        combat.Press();
        for(float until=Time.time+2;combat.Phase!=CombatPhase.Startup && combat.Phase!=CombatPhase.Charging && Time.time<until;)yield return null;
        feints=combat.Feints;
        ControlBindings.SimPress(ControlAction.Feint);
        foreach(var _ in Frames(2))yield return null;
        ControlBindings.SimRelease(ControlAction.Feint);combat.Release();
        Ok(combat.Feints==feints+1,$"the feint key withdraws a strike in its wind-up ({combat.Feints-feints} feint)");
        foreach(var _ in Settle())yield return null;
        Ok(ControlBindings.Rebind(ControlAction.Feint,ControlBindings.Key(ControlAction.Draw),out said) && ControlBindings.FeintSharesDraw && ControlBindings.Key(ControlAction.Draw)==KeyCode.Q,
           $"feint goes back to sharing the draw key without a swap ({said})");

        // --- Travel: the guild and a dungeon keep the keys -----------------------------------------------------------------
        foreach(var scene in new[]{"GuildScene","DungeonScene"})
        {
            var old=DungeonParty.Local<PlayerAttack>();
            RunManager.Instance.TravelToScene(scene);
            foreach(var _ in TrialWait.RealUntil(()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().name==scene && DungeonParty.Local<PlayerAttack>() && DungeonParty.Local<PlayerAttack>()!=old,240f))yield return null;
            foreach(var _ in Wait(2))yield return null;
            var here=DungeonParty.Local<PlayerAttack>();
            Ok(here && ControlBindings.Key(ControlAction.Use)==KeyCode.P && ControlBindings.Effective(here.GetComponent<PlayerInput>(),ControlAction.Forward)==GameKeys.Path(fwd),
               $"in {scene} the changed keys are in force, walking included ({(here?ControlBindings.Effective(here.GetComponent<PlayerInput>(),ControlAction.Forward):"no player")})");
            var pk=here?here.GetComponent<InventoryPanel>():null;
            foreach(var _ in Tap(K.L))yield return null;
            bool open=pk && pk.IsOpen;
            foreach(var _ in Tap(K.L))yield return null;
            Ok(open && pk && !pk.IsOpen,$"in {scene} L opens and closes the pack");
        }

        // --- Reset to defaults ----------------------------------------------------------------------------------------------
        ControlBindings.ResetDefaults();
        var back=ControlBindings.All.Where(a=>ControlBindings.Key(a)!=today[a]).ToArray();
        Ok(back.Length==0 && ControlBindings.Effective(Input(),ControlAction.Forward)=="<Keyboard>/w" && PlayerPrefs.GetString(ControlBindings.Store,"")=="",
           $"Reset to defaults brings back today's layout ({(back.Length==0?"all":string.Join(", ",back))}; forward {ControlBindings.Effective(Input(),ControlAction.Forward)})");
    }
}
