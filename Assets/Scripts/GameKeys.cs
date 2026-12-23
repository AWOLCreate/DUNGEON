using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Every key and button the game reads goes through here, so that one menu can own the keyboard. While the Escape
// (settings) menu is open nothing else answers: no other menu opens or closes, no debug key, no attack, use or ability.
// The frame the settings menu closes is blocked too, so the Escape that closed it does not reach anything else.
public static class GameKeys
{
    static int closedFrame=-1;
    public static void SettingsClosed()=>closedFrame=Time.frameCount;
    public static bool Blocked=>SettingsMenu.Live && SettingsMenu.Live.Open || Time.frameCount==closedFrame || Cheats.Blocking;
    public static bool Down(KeyCode k)=>!Blocked && Input.GetKeyDown(k);
    public static bool Held(KeyCode k)=>!Blocked && Input.GetKey(k);
    public static bool Up(KeyCode k)=>!Blocked && Input.GetKeyUp(k);
    public static bool Down(string k)=>!Blocked && Input.GetKeyDown(k);
    public static bool Held(string k)=>!Blocked && Input.GetKey(k);
    public static bool MouseDown(int b)=>!Blocked && Input.GetMouseButtonDown(b);
    public static bool Mouse(int b)=>!Blocked && Input.GetMouseButton(b);
    public static bool MouseUp(int b)=>!Blocked && Input.GetMouseButtonUp(b);
    public static bool ButtonDown(string b)=>!Blocked && Input.GetButtonDown(b);
    public static bool Button(string b)=>!Blocked && Input.GetButton(b);
    public static bool ButtonUp(string b)=>!Blocked && Input.GetButtonUp(b);
    // Input System controls (keys, mouse and pad buttons).
    public static bool Pressed(ButtonControl b)=>!Blocked && b!=null && b.wasPressedThisFrame;
    public static bool Released(ButtonControl b)=>!Blocked && b!=null && b.wasReleasedThisFrame;
    public static bool Held(ButtonControl b)=>!Blocked && b!=null && b.isPressed;

    // Input Action transitions (super-prompt 16: "use explicit Input Action transitions where available"). A Watch is one
    // button action; its press and release edges come from the action's own started and canceled callbacks and are
    // stamped with the frame they arrived in, so a tap that goes down and up inside one frame still gives both edges and
    // a key that was already down when the action was made gives none. Menu ownership is the same as for every other read.
    public sealed class Watch
    {
        internal InputAction action;
        internal int downFrame=-1,upFrame=-1;
        internal bool held;
        public int Presses{get;internal set;}
        public int Releases{get;internal set;}
        public string Paths=>string.Join(", ",action.bindings.Select(b=>b.path));
    }
    public static Watch Make(string name,params string[] paths)
    {
        var w=new Watch{action=new InputAction(name,InputActionType.Button)};
        foreach(var p in paths)if(!string.IsNullOrEmpty(p))w.action.AddBinding(p);
        w.action.started+=_=>{w.downFrame=Time.frameCount;w.held=true;w.Presses++;};
        w.action.canceled+=_=>{w.upFrame=Time.frameCount;w.held=false;w.Releases++;};
        w.action.Enable();
        return w;
    }
    public static void Drop(Watch w){if(w==null)return;w.action.Disable();w.action.Dispose();w.held=false;}
    public static bool Pressed(Watch w)=>!Blocked && w!=null && w.downFrame==Time.frameCount;
    public static bool Released(Watch w)=>!Blocked && w!=null && w.upFrame==Time.frameCount;
    public static bool Held(Watch w)=>!Blocked && w!=null && w.held;
    // The Input System control a KeyCode names, or null when it has none (then the key is read the old way).
    public static string Path(KeyCode k)
    {
        if(k>=KeyCode.A && k<=KeyCode.Z)return "<Keyboard>/"+(char)('a'+(k-KeyCode.A));
        if(k>=KeyCode.Alpha0 && k<=KeyCode.Alpha9)return "<Keyboard>/"+(k-KeyCode.Alpha0);
        if(k>=KeyCode.Keypad0 && k<=KeyCode.Keypad9)return "<Keyboard>/numpad"+(k-KeyCode.Keypad0);
        if(k>=KeyCode.F1 && k<=KeyCode.F12)return "<Keyboard>/f"+(k-KeyCode.F1+1);
        return k switch
        {
            KeyCode.Mouse0=>"<Mouse>/leftButton",KeyCode.Mouse1=>"<Mouse>/rightButton",KeyCode.Mouse2=>"<Mouse>/middleButton",
            KeyCode.Mouse3=>"<Mouse>/backButton",KeyCode.Mouse4=>"<Mouse>/forwardButton",
            KeyCode.BackQuote=>"<Keyboard>/backquote",KeyCode.Tab=>"<Keyboard>/tab",KeyCode.CapsLock=>"<Keyboard>/capsLock",
            KeyCode.Space=>"<Keyboard>/space",KeyCode.Backspace=>"<Keyboard>/backspace",KeyCode.Return=>"<Keyboard>/enter",
            KeyCode.LeftShift=>"<Keyboard>/leftShift",KeyCode.RightShift=>"<Keyboard>/rightShift",
            KeyCode.LeftControl=>"<Keyboard>/leftCtrl",KeyCode.RightControl=>"<Keyboard>/rightCtrl",
            KeyCode.LeftAlt=>"<Keyboard>/leftAlt",KeyCode.RightAlt=>"<Keyboard>/rightAlt",
            KeyCode.Minus=>"<Keyboard>/minus",KeyCode.Equals=>"<Keyboard>/equals",KeyCode.Comma=>"<Keyboard>/comma",
            KeyCode.Period=>"<Keyboard>/period",KeyCode.Slash=>"<Keyboard>/slash",KeyCode.Semicolon=>"<Keyboard>/semicolon",
            KeyCode.Quote=>"<Keyboard>/quote",KeyCode.Backslash=>"<Keyboard>/backslash",
            KeyCode.LeftBracket=>"<Keyboard>/leftBracket",KeyCode.RightBracket=>"<Keyboard>/rightBracket",
            KeyCode.Insert=>"<Keyboard>/insert",KeyCode.Delete=>"<Keyboard>/delete",KeyCode.Home=>"<Keyboard>/home",KeyCode.End=>"<Keyboard>/end",
            KeyCode.PageUp=>"<Keyboard>/pageUp",KeyCode.PageDown=>"<Keyboard>/pageDown",
            KeyCode.UpArrow=>"<Keyboard>/upArrow",KeyCode.DownArrow=>"<Keyboard>/downArrow",KeyCode.LeftArrow=>"<Keyboard>/leftArrow",KeyCode.RightArrow=>"<Keyboard>/rightArrow",
            // A standard pad as the old input manager numbers it on Windows.
            KeyCode.JoystickButton0=>"<Gamepad>/buttonSouth",KeyCode.JoystickButton1=>"<Gamepad>/buttonEast",KeyCode.JoystickButton2=>"<Gamepad>/buttonWest",
            KeyCode.JoystickButton3=>"<Gamepad>/buttonNorth",KeyCode.JoystickButton4=>"<Gamepad>/leftShoulder",KeyCode.JoystickButton5=>"<Gamepad>/rightShoulder",
            _=>null
        };
    }
    public static bool PadPresent=>Gamepad.current!=null;
}
