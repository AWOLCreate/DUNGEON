using UnityEngine;
using UnityEngine.InputSystem.Controls;

// Every key and button the game reads goes through here, so that one menu can own the keyboard. While the Escape
// (settings) menu is open nothing else answers: no other menu opens or closes, no debug key, no attack, use or ability.
// The frame the settings menu closes is blocked too, so the Escape that closed it does not reach anything else.
public static class GameKeys
{
    static int closedFrame=-1;
    public static void SettingsClosed()=>closedFrame=Time.frameCount;
    public static bool Blocked=>SettingsMenu.Live && SettingsMenu.Live.Open || Time.frameCount==closedFrame;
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
}
