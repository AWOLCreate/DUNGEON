using System.Linq;
using UnityEngine;

// Phase VIII+ item 121: the four ability slots can be rebound, are kept between sessions, and have gamepad buttons.
// A key that another control already uses is refused rather than taken away from it; two slots asking for the
// same key swap. Rebinding is done from the Controls tab of the Skills & Magic menu.
public static class AbilityBindings
{
    const string Store="Dungeon.Controls.Abilities";
    public static readonly KeyCode[] Defaults={KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Alpha4};
    // Bumpers and the two upper face buttons on a standard pad; triggers and sticks stay with attack, guard and movement.
    public static readonly KeyCode[] Pad={KeyCode.JoystickButton4,KeyCode.JoystickButton5,KeyCode.JoystickButton2,KeyCode.JoystickButton3};
    public static readonly string[] PadNames={"LB","RB","X","Y"};
    static KeyCode[] keys;
    static KeyCode[] Keys
    {
        get
        {
            if(keys!=null)return keys;
            keys=(KeyCode[])Defaults.Clone();
            var parts=PlayerPrefs.GetString(Store,"").Split(',');
            if(parts.Length==Defaults.Length)
                for(int i=0;i<parts.Length;i++)
                    if(int.TryParse(parts[i],out int code) && System.Enum.IsDefined(typeof(KeyCode),code) && Reserved((KeyCode)code)==null)keys[i]=(KeyCode)code;
            // A saved ability key that is the grip key goes back to its default (keys is set first: GripBindings asks for it).
            var grip=GripBindings.Key;
            for(int i=0;i<keys.Length;i++)if(keys[i]==grip)keys[i]=Defaults[i];
            // A damaged save must not leave two slots on one key.
            if(keys.Distinct().Count()!=keys.Length)keys=(KeyCode[])Defaults.Clone();
            return keys;
        }
    }
    public static KeyCode Key(int slot)=>slot>=0 && slot<Defaults.Length?Keys[slot]:KeyCode.None;
    // Each slot is one Input Action (GameKeys.Watch) bound to its key and its pad button: the press and the release are the
    // action's own started and canceled transitions. A key the Input System has no control for, and a joystick that is
    // not a standard pad, are still read the old way, through GameKeys as well.
    static readonly GameKeys.Watch[] watch=new GameKeys.Watch[4];
    static readonly KeyCode[] watched={KeyCode.None,KeyCode.None,KeyCode.None,KeyCode.None};
    static readonly bool[] oldKey=new bool[4];
    static GameKeys.Watch Action(int slot)
    {
        var k=Keys[slot];
        if(watch[slot]!=null && watched[slot]==k)return watch[slot];
        GameKeys.Drop(watch[slot]);
        string path=GameKeys.Path(k);
        oldKey[slot]=path==null;
        watched[slot]=k;
        return watch[slot]=GameKeys.Make("Ability "+(slot+1),path,GameKeys.Path(Pad[slot]));
    }
    public static string Controls(int slot)=>slot>=0 && slot<Defaults.Length?Action(slot).Paths+(oldKey[slot]?", "+Keys[slot]+" (old input)":""):"";
    public static GameKeys.Watch Transitions(int slot)=>slot>=0 && slot<Defaults.Length?Action(slot):null;
    static bool OldDown(int slot)=>oldKey[slot] && GameKeys.Down(Keys[slot]) || !GameKeys.PadPresent && GameKeys.Down(Pad[slot]);
    static bool OldHeld(int slot)=>oldKey[slot] && GameKeys.Held(Keys[slot]) || !GameKeys.PadPresent && GameKeys.Held(Pad[slot]);
    public static bool Down(int slot)=>slot>=0 && slot<Defaults.Length && (GameKeys.Pressed(Action(slot)) || OldDown(slot) || SimDown(slot));
    // Still down: Hold and Charge abilities read it. While a menu owns the keyboard nothing is held.
    public static bool Held(int slot)=>slot>=0 && slot<Defaults.Length && (GameKeys.Held(Action(slot)) || OldHeld(slot) || SimHeld(slot));
    // Let go this frame (the action's canceled transition). A tap inside one frame is Down and Up together.
    public static bool Up(int slot)=>slot>=0 && slot<Defaults.Length && GameKeys.Released(Action(slot)) && !OldHeld(slot) && !SimHeld(slot);
#if UNITY_EDITOR
    // Trials press the ability keys here (CastCheck), so they go through the same reads, in the same frame order and
    // behind the same menu ownership as a real key. Editor only: none of this is in a build.
    static readonly int[] simDownFrame={-1,-1,-1,-1};
    static readonly bool[] simHeld=new bool[4];
    public static void SimPress(int slot){simDownFrame[slot]=Time.frameCount;simHeld[slot]=true;}
    public static void SimRelease(int slot){simHeld[slot]=false;}
    public static void SimClear(){for(int i=0;i<4;i++){simDownFrame[i]=-1;simHeld[i]=false;}}
    static bool SimDown(int slot)=>!GameKeys.Blocked && simDownFrame[slot]==Time.frameCount;
    static bool SimHeld(int slot)=>!GameKeys.Blocked && simHeld[slot];
#else
    static bool SimDown(int slot)=>false;
    static bool SimHeld(int slot)=>false;
#endif
    public static string Label(int slot)
    {
        var k=Key(slot);
        if(k>=KeyCode.Alpha0 && k<=KeyCode.Alpha9)return ((int)k-(int)KeyCode.Alpha0).ToString();
        if(k>=KeyCode.Keypad0 && k<=KeyCode.Keypad9)return "Num"+((int)k-(int)KeyCode.Keypad0);
        return k switch {KeyCode.Mouse3=>"M4",KeyCode.Mouse4=>"M5",KeyCode.BackQuote=>"`",KeyCode.Tab=>"Tab",KeyCode.CapsLock=>"Caps",_=>k.ToString()};
    }
    // What a key is already used for, or null when it is free for an ability.
    public static string Reserved(KeyCode k)
    {
        var r=CombatTuning.Live;
        if(k==KeyCode.None || k==KeyCode.Escape)return "that key cannot be bound";
        if(k==KeyCode.W || k==KeyCode.A || k==KeyCode.S || k==KeyCode.D)return "movement";
        if(k==KeyCode.Space)return "jump";
        if(k==KeyCode.LeftShift)return "sprint";
        if(k==KeyCode.LeftControl)return "crouch and the travel shortcuts";
        if(k==KeyCode.Mouse0)return "attack";
        if(k==KeyCode.Mouse1)return "guard";
        if(k==KeyCode.Q)return "draw / sheathe"+(r && r.feintKey==KeyCode.Q?" and feint":"");
        if(k==KeyCode.F)return "pick up";
        if(k==KeyCode.E)return "use";
        if(k==KeyCode.G)return "drop";
        if(k==KeyCode.I)return "inventory";
        if(k==KeyCode.K)return "Skills & Magic";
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
        if(r)
        {
            if(k==r.dodgeKey)return "dodge";
            if(k==r.feintKey)return "feint";
            if(k==r.executeKey)return "finishing strike";
            if(k==r.left || k==r.right || k==r.high || k==r.low || k==r.thrust)return "attack direction";
        }
        return null;
    }
    public static bool Rebind(int slot,KeyCode key,out string message)
    {
        message="";
        if(slot<0 || slot>=Defaults.Length){message="No such slot.";return false;}
        // The grip key is kept out here and not in Reserved: GripBindings asks Reserved about its own key.
        string used=Reserved(key)??(key==GripBindings.Key?"switching grip":null);
        if(used!=null){message=$"{key} is used for {used}.";return false;}
        var k=Keys;
        if(k[slot]==key){message=$"Ability {slot+1} is already on {Label(slot)}.";return true;}
        int other=System.Array.IndexOf(k,key);
        if(other>=0){k[other]=k[slot];message=$"Ability {slot+1} and ability {other+1} swapped keys.";}
        k[slot]=key;
        if(message=="")message=$"Ability {slot+1} is now on {Label(slot)}.";
        Save();
        return true;
    }
    public static void ResetDefaults(){keys=(KeyCode[])Defaults.Clone();Save();}
    public static void Reload(){keys=null;}
    static void Save(){PlayerPrefs.SetString(Store,string.Join(",",Keys.Select(k=>((int)k).ToString())));PlayerPrefs.Save();}
}
