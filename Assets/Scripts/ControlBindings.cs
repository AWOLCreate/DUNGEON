using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Build queue item 3: every core control can be rebound, not only the four ability slots. Built the same way as
// AbilityBindings: one stored string (Dungeon.Controls.Keys), defaults that are today's layout, a conflict check, a swap
// when two controls ask for the same key, and a reset. Only keys that differ from their default are stored, so a player
// who never opens the menu plays with exactly the keys they had before.
// Movement, jump and sprint are Starter Assets Input System actions: their keyboard bindings get an override per key
// (ApplyBindingOverride on the player's own action asset); the gamepad bindings stay as they are.
// Item 4: draw / sheathe is its own control. It shares Q with feint by default (the deliberate overlap); the two are the
// only pair allowed one key. A player who moves feint elsewhere leaves Q as draw and sheathe only.
// Bow controls (2026-12-21): a bow never guards. Aim (right mouse by default, shared with guard: which one answers depends
// on what is in hand) zooms the view and steadies the shot. Draw arrow (left mouse by default, the attack button) is held
// to pull the string, the longer the harder the shot, and released to loose. Both can be rebound like the rest.
public enum ControlAction { Forward, Back, Left, Right, Jump, Sprint, Crouch, Dodge, Guard, Feint, Draw, Finish, Use, PickUp, Drop, Inventory, Skills, Aim, DrawBow }

public static class ControlBindings
{
    public const string Store="Dungeon.Controls.Keys";
    public static readonly ControlAction[] All=(ControlAction[])System.Enum.GetValues(typeof(ControlAction));
    public static string Name(ControlAction a)=>a switch
    {
        ControlAction.Forward=>"Move forward",ControlAction.Back=>"Move back",ControlAction.Left=>"Move left",ControlAction.Right=>"Move right",
        ControlAction.Jump=>"Jump",ControlAction.Sprint=>"Sprint",ControlAction.Crouch=>"Crouch",ControlAction.Dodge=>"Dodge",
        ControlAction.Guard=>"Guard",ControlAction.Feint=>"Feint",ControlAction.Draw=>"Draw / sheathe",ControlAction.Finish=>"Finishing strike",
        ControlAction.Use=>"Use",ControlAction.PickUp=>"Pick up",ControlAction.Drop=>"Drop",ControlAction.Inventory=>"Inventory",
        ControlAction.Skills=>"Skills & Magic",ControlAction.Aim=>"Aim (bow)",ControlAction.DrawBow=>"Draw arrow (bow)",_=>a.ToString()
    };
    // Today's layout. Dodge, feint and the finishing strike come from the combat tuning, as they always have.
    public static KeyCode Default(ControlAction a)
    {
        var r=CombatTuning.Live;
        return a switch
        {
            ControlAction.Forward=>KeyCode.W,ControlAction.Back=>KeyCode.S,ControlAction.Left=>KeyCode.A,ControlAction.Right=>KeyCode.D,
            ControlAction.Jump=>KeyCode.Space,ControlAction.Sprint=>KeyCode.LeftShift,ControlAction.Crouch=>KeyCode.LeftControl,
            ControlAction.Dodge=>r?r.dodgeKey:KeyCode.LeftAlt,ControlAction.Guard=>KeyCode.Mouse1,
            ControlAction.Feint=>r?r.feintKey:KeyCode.Q,ControlAction.Draw=>KeyCode.Q,ControlAction.Finish=>r?r.executeKey:KeyCode.X,
            ControlAction.Use=>KeyCode.E,ControlAction.PickUp=>KeyCode.F,ControlAction.Drop=>KeyCode.G,
            ControlAction.Inventory=>KeyCode.I,ControlAction.Skills=>KeyCode.K,
            ControlAction.Aim=>KeyCode.Mouse1,ControlAction.DrawBow=>KeyCode.Mouse0,_=>KeyCode.None
        };
    }
    // The Starter Assets actions these controls drive, and the default path of the keyboard binding each one replaces.
    static (string action,string part,string path)? Motion(ControlAction a)=>a switch
    {
        ControlAction.Forward=>("Move","up","<Keyboard>/w"),ControlAction.Back=>("Move","down","<Keyboard>/s"),
        ControlAction.Left=>("Move","left","<Keyboard>/a"),ControlAction.Right=>("Move","right","<Keyboard>/d"),
        ControlAction.Jump=>("Jump",null,"<Keyboard>/space"),ControlAction.Sprint=>("Sprint",null,"<Keyboard>/leftShift"),
        _=>null
    };
    public static bool IsMotion(ControlAction a)=>Motion(a).HasValue;

    static Dictionary<ControlAction,KeyCode> saved;
    static Dictionary<ControlAction,KeyCode> Saved
    {
        get
        {
            if(saved!=null)return saved;
            saved=new Dictionary<ControlAction,KeyCode>();
            foreach(var pair in PlayerPrefs.GetString(Store,"").Split(','))
            {
                var kv=pair.Split('=');
                if(kv.Length==2 && System.Enum.TryParse(kv[0],out ControlAction a) && System.Enum.IsDefined(typeof(ControlAction),a) &&
                   int.TryParse(kv[1],out int code) && System.Enum.IsDefined(typeof(KeyCode),code) && Fixed((KeyCode)code)==null)
                    saved[a]=(KeyCode)code;
            }
            // A damaged store must never leave two controls on one key (feint and draw excepted).
            foreach(var a in All)
                if(All.Any(b=>b<a && Key(b)==Key(a) && !Shareable(a,b))){saved.Clear();break;}
            return saved;
        }
    }
    public static KeyCode Key(ControlAction a)=>Saved.TryGetValue(a,out var k)?k:Default(a);
    public static bool Changed=>Saved.Count>0;
    // Feint and draw / sheathe may share a key (item 4); so may guard and aim, since a bow never guards and nothing else aims.
    public static bool Shareable(ControlAction a,ControlAction b)=>Pair(a,b,ControlAction.Feint,ControlAction.Draw) || Pair(a,b,ControlAction.Guard,ControlAction.Aim);
    static bool Pair(ControlAction a,ControlAction b,ControlAction x,ControlAction y)=>a==x && b==y || a==y && b==x;
    public static bool FeintSharesDraw=>Key(ControlAction.Feint)==Key(ControlAction.Draw);
    public static bool AimSharesGuard=>Key(ControlAction.Aim)==Key(ControlAction.Guard);
    // The bow is drawn with the attack button unless its draw was given a key of its own.
    public static bool DrawOnAttack=>Key(ControlAction.DrawBow)==KeyCode.Mouse0;

    // Reads. Menu ownership is GameKeys' as for every other key.
    public static bool Down(ControlAction a)=>GameKeys.Down(Key(a)) || SimDown(a);
    public static bool Held(ControlAction a)=>GameKeys.Held(Key(a)) || SimHeld(a);
    public static bool Up(ControlAction a)=>GameKeys.Up(Key(a)) || SimUp(a);
#if UNITY_EDITOR
    // Trials (ControlsCheck) press a control's key here: it goes through the same reads, behind the same menu ownership,
    // as a real key, which the old input manager gives no way to press. The press is of the key, so every control on that
    // key sees it (feint and draw on a shared Q, as a real Q). A press or release made between frames counts in the first
    // frame that reads it, for every reader of that frame. Editor only: none of this is in a build.
    sealed class Edge{public bool pending;public int frame=-1;}
    static readonly Dictionary<KeyCode,Edge> simDown=new(),simUp=new();
    static readonly HashSet<KeyCode> simHeld=new();
    static Edge E(Dictionary<KeyCode,Edge> d,KeyCode k){if(!d.TryGetValue(k,out var e))d[k]=e=new Edge();return e;}
    public static void SimPress(ControlAction a){var k=Key(a);E(simDown,k).pending=true;simHeld.Add(k);}
    public static void SimRelease(ControlAction a){var k=Key(a);if(simHeld.Remove(k))E(simUp,k).pending=true;}
    public static void SimClear(){simDown.Clear();simUp.Clear();simHeld.Clear();}
    static bool Take(Dictionary<KeyCode,Edge> d,KeyCode k)
    {
        if(GameKeys.Blocked || !d.TryGetValue(k,out var e))return false;
        if(e.pending){e.pending=false;e.frame=Time.frameCount;}
        return e.frame==Time.frameCount;
    }
    static bool SimDown(ControlAction a)=>Take(simDown,Key(a));
    static bool SimUp(ControlAction a)=>Take(simUp,Key(a));
    static bool SimHeld(ControlAction a)=>!GameKeys.Blocked && simHeld.Contains(Key(a));
#else
    static bool SimDown(ControlAction a)=>false;
    static bool SimUp(ControlAction a)=>false;
    static bool SimHeld(ControlAction a)=>false;
#endif
    // The same press read through the Input System device (the menus read their keys this way, and the UI trials press a
    // made keyboard). Falls back to the old input for a key the Input System has no control for.
    public static bool Pressed(ControlAction a)
    {
        var c=Control(Key(a));
        return c!=null?GameKeys.Pressed(c):GameKeys.Down(Key(a));
    }
    public static ButtonControl Control(KeyCode k)
    {
        string path=GameKeys.Path(k);
        if(path==null)return null;
        int slash=path.IndexOf('/');
        string device=path.Substring(0,slash),name=path.Substring(slash+1);
        InputDevice d=device=="<Keyboard>"?Keyboard.current:device=="<Mouse>"?Mouse.current:device=="<Gamepad>"?Gamepad.current:null;
        return d?.TryGetChildControl<ButtonControl>(name);
    }

    // Keys no control in this table may take: they belong to fixed controls (attack, the menus not listed here, the
    // developer and travel shortcuts, the ability arrows). Null when the key is free of them.
    public static string Fixed(KeyCode k)
    {
        if(k==KeyCode.None || k==KeyCode.Escape)return "that key cannot be bound";
        if(k==KeyCode.Mouse0)return "attack";
        if(k==KeyCode.Y)return "spectating";
        if(k==KeyCode.R || k==KeyCode.N)return "the developer shortcuts (restart, next day)";
        if(k==KeyCode.V)return "the third-person view";
        if(k==KeyCode.J)return "the expedition journal";
        if(k==KeyCode.O)return "the mirror (appearance)";
        if(k==KeyCode.U)return "talents and skills";
        if(k==KeyCode.T)return "pickpocket";
        if(k==KeyCode.B)return "smoke";
        if(k==KeyCode.Z)return "caltrops";
        if(k==KeyCode.H)return "remedies";
        if(k==KeyCode.Tab)return "the old ready-up shortcut";
        if(k==KeyCode.Return || k==KeyCode.KeypadEnter || k==KeyCode.LeftBracket || k==KeyCode.RightBracket)return "the developer panel";
        if(k>=KeyCode.F1 && k<=KeyCode.F12)return "the function keys (party, sound, developer tools)";
        if(k>=KeyCode.JoystickButton0)return "the gamepad buttons, which are fixed";
        var r=CombatTuning.Live;
        if(r && (k==r.left || k==r.right || k==r.high || k==r.low || k==r.thrust))return "attack direction";
        return null;
    }
    // The control in this table that has a key, or null.
    public static string Owner(KeyCode k)
    {
        var on=All.Where(a=>Key(a)==k).ToArray();
        if(on.Length==0)return null;
        // The four walking directions answer as "movement" (the ability page and its trial say so).
        return string.Join(" and ",on.Select(a=>a<=ControlAction.Right?"movement ("+Name(a).ToLower()+")":Name(a).ToLower()));
    }

    // Item 4: while feint and draw share a key, a press that could not feint falls through to draw / sheathe. A late feint
    // must not put the weapon away mid-fight, so the fall-through waits while a strike is under way or recovering, while the
    // player is reeling, and for half a second after being struck. Outside a fight the key draws and sheathes as always.
    public const float StruckGrace=.5f;
    public static bool DrawWaits(CombatPhase phase,float sinceStruck)=>sinceStruck<StruckGrace || phase switch
    {
        CombatPhase.Startup or CombatPhase.Charging or CombatPhase.Active or CombatPhase.Recovery or CombatPhase.Feint or
        CombatPhase.Recoil or CombatPhase.Hit or CombatPhase.Stagger or CombatPhase.Parry or CombatPhase.Dodge=>true,
        _=>false
    };

    public static bool Rebind(ControlAction a,KeyCode key,out string message)
    {
        message="";
        // The left mouse button is the attack. Only the bow's draw, which is the attack while a bow is in hand, may take it.
        string used=a==ControlAction.DrawBow && key==KeyCode.Mouse0?null:Fixed(key);
        if(used==null)for(int i=0;i<AbilityBindings.Defaults.Length;i++)if(AbilityBindings.Key(i)==key)used=$"ability {i+1}";
        if(used==null && key==GripBindings.Key)used="switching grip";
        if(used!=null){message=$"{Label(key)} is used for {used}.";return false;}
        if(IsMotion(a) && GameKeys.Path(key)==null){message=$"{Label(key)} cannot be used to move, jump or sprint.";return false;}
        if(Key(a)==key){message=$"{Name(a)} is already on {Label(key)}.";return true;}
        var map=new Dictionary<ControlAction,KeyCode>();
        foreach(var x in All)map[x]=Key(x);
        var old=map[a];
        // Another control on that key gives it up and takes this one's old key; feint and draw may simply share.
        var others=All.Where(x=>x!=a && map[x]==key && !Shareable(a,x)).ToArray();
        foreach(var x in others)
        {
            if(IsMotion(x) && GameKeys.Path(old)==null){message=$"{Name(x)} cannot take {Label(old)} in a swap.";return false;}
            if(old==KeyCode.Mouse0){message=$"{Name(x)} cannot take {Label(old)}, the attack button, in a swap.";return false;}
            map[x]=old;
        }
        map[a]=key;
        // A swap must not leave a third control doubled (draw and feint moved apart and back).
        foreach(var x in All)
            if(All.Any(y=>y<x && map[y]==map[x] && !Shareable(x,y))){message=$"{Label(key)} cannot be given to {Name(a).ToLower()} without doubling a key.";return false;}
        saved=new Dictionary<ControlAction,KeyCode>();
        foreach(var x in All)if(map[x]!=Default(x))saved[x]=map[x];
        message=others.Length>0?$"{Name(a)} and {string.Join(", ",others.Select(o=>Name(o).ToLower()))} swapped keys.":$"{Name(a)} is now on {Label(key)}.";
        Save();
        return true;
    }
    public static void ResetDefaults(){saved=new Dictionary<ControlAction,KeyCode>();Save();}
    public static void Reload(){saved=null;ApplyAll();}
    static void Save()
    {
        PlayerPrefs.SetString(Store,string.Join(",",Saved.Select(p=>p.Key+"="+(int)p.Value)));
        PlayerPrefs.Save();
        ApplyAll();
    }

    // ---- Starter Assets movement actions --------------------------------------------------------------------------------
    // Each player's PlayerInput gets the overrides when it starts (StarterAssetsInputs) and again whenever a key changes.
    public static void ApplyAll()
    {
        foreach(var input in Object.FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))Apply(input);
    }
    public static void Apply(PlayerInput input)
    {
        if(!input || input.actions==null)return;
        foreach(var a in All)
        {
            var m=Motion(a);
            if(!m.HasValue)continue;
            var action=input.actions.FindAction(m.Value.action);
            if(action==null)continue;
            int index=-1;
            for(int i=0;i<action.bindings.Count;i++)
            {
                var b=action.bindings[i];
                if(b.path==m.Value.path && (m.Value.part==null?!b.isPartOfComposite:b.isPartOfComposite && b.name==m.Value.part)){index=i;break;}
            }
            if(index<0)continue;
            var key=Key(a);
            if(key==Default(a))action.RemoveBindingOverride(index);
            else action.ApplyBindingOverride(index,GameKeys.Path(key));
        }
    }
    // The path a Starter Assets action now answers to for one control (trials and the controls list read it).
    public static string Effective(PlayerInput input,ControlAction a)
    {
        var m=Motion(a);
        if(!m.HasValue || !input || input.actions==null)return null;
        var action=input.actions.FindAction(m.Value.action);
        if(action==null)return null;
        foreach(var b in action.bindings)
            if(b.path==m.Value.path && (m.Value.part==null?!b.isPartOfComposite:b.isPartOfComposite && b.name==m.Value.part))return b.effectivePath;
        return null;
    }

    public static string Label(KeyCode k)=>k switch
    {
        KeyCode.Mouse0=>"Left mouse",KeyCode.Mouse1=>"Right mouse",KeyCode.Mouse2=>"Middle mouse",KeyCode.Mouse3=>"Mouse 4",KeyCode.Mouse4=>"Mouse 5",
        KeyCode.LeftAlt=>"Left Alt",KeyCode.RightAlt=>"Right Alt",KeyCode.LeftControl=>"Left Ctrl",KeyCode.RightControl=>"Right Ctrl",
        KeyCode.LeftShift=>"Left Shift",KeyCode.RightShift=>"Right Shift",KeyCode.CapsLock=>"Caps",KeyCode.BackQuote=>"`",
        KeyCode.UpArrow=>"Up arrow",KeyCode.DownArrow=>"Down arrow",KeyCode.LeftArrow=>"Left arrow",KeyCode.RightArrow=>"Right arrow",
        >=KeyCode.Alpha0 and <=KeyCode.Alpha9=>((int)k-(int)KeyCode.Alpha0).ToString(),
        >=KeyCode.Keypad0 and <=KeyCode.Keypad9=>"Num"+((int)k-(int)KeyCode.Keypad0),
        _=>k.ToString()
    };
    public static string Label(ControlAction a)=>Label(Key(a));
}
