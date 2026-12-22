using UnityEngine;

// Section 8: two-hand the main-hand item or the off-hand item and come back to the pair, without the inventory.
// Main-hand grip key (default C) and Shift + the key for the off hand, rebindable (GripBindings); the shifted chord only
// ever fires the off hand. A grip changes the item flags once, at the moment it is accepted (Inventory.GripCommit):
// that is the single swap point. The body then spends the usual change-of-gear moment (CombatPhase.Switching) blending
// between holds, during which nothing can strike, guard or cast, so no frame ever has both profiles.
// A switch is only accepted from a free body (CombatController.CanInteract) with no cast pending: never out of a strike's
// recovery, a stagger, an execution or a cast. Pressed while busy it waits a moment (buffer) and is then dropped.
// Nothing about cooldowns, stamina, health or items is touched: flags only, so nothing can be gained or duplicated.
public sealed class HandGrip : MonoBehaviour
{
    public enum Hand { Main, Off }
    public const float BufferSeconds=.35f;
    CombatController combat;Inventory bag;AbilityCaster caster;
    bool waiting;Hand waitingFor;float waitUntil;
    // The main weapon's sheathed state before the off-hand item took both hands, given back on return.
    bool restoreSheathed;LootItemData restoreFor;
    public string LastResult {get;private set;}="";
    public int Switches {get;private set;}
    public int Refused {get;private set;}
    public int Dropped {get;private set;}
    string notice;float noticeUntil;

    public static HandGrip Of(Component c)
    {
        if(!c)return null;
        var g=c.GetComponent<HandGrip>();
        if(!g && c.GetComponent<CombatController>())g=c.gameObject.AddComponent<HandGrip>();
        return g;
    }
    void Awake(){combat=GetComponent<CombatController>();bag=GetComponent<Inventory>();caster=GetComponent<AbilityCaster>();EquipmentCasting.Install();}
    bool Local=>!GetComponent<NetworkTraveller>() && !DungeonParty.Guest;

    void Update()
    {
        if(!combat || !bag)return;
        if(Local && !combat.MenuOpen && !DungeonParty.Menu && !ExpeditionTable.Reading)
        {
            bool shift=GameKeys.Held(KeyCode.LeftShift) || GameKeys.Held(KeyCode.RightShift);
            var pad=UnityEngine.InputSystem.Gamepad.current;
            // Ctrl + the grip key: the explicit casting hand (R12.10) - best conduit in hand, then the main hand, then the off
            // hand. Crouch is Ctrl too, so a grip key pressed while crouched sets the casting hand instead of the grip.
            bool ctrl=GameKeys.Held(KeyCode.LeftControl) || GameKeys.Held(KeyCode.RightControl);
            if(ctrl && GameKeys.Down(GripBindings.Key))
            {
                var next=EquipmentCasting.CycleHand(combat);
                Say("Casting hand: "+(next==CastHand.None?"best Magic Conduit in hand":next==CastHand.Main?"main hand":"off hand"));
            }
            else if(GameKeys.Down(GripBindings.Key) && !shift && Haul())
            {
            }
            else
            {
                var hand=Route(GameKeys.Down(GripBindings.Key),shift,pad!=null && GameKeys.Pressed(GripBindings.PadControl(pad,false)),pad!=null && GameKeys.Pressed(GripBindings.PadControl(pad,true)));
                if(hand.HasValue)Request(hand.Value);
            }
        }
        if(waiting)
        {
            if(!Busy){waiting=false;Apply(waitingFor);}
            else if(Time.time>waitUntil){waiting=false;Dropped++;Say("Busy");}
        }
    }
    // The grip key and a hauled load (Handling, R7.26/R7.29): it sets the load down; with both hands empty it takes up the
    // heaviest cumbersome thing in the pack in both arms. True when the press was used for that.
    bool Haul()
    {
        var h=Hauling.Of(this);
        if(h.Active){string n=h.Load.definition.displayName;h.SetDown();Say($"Set down {n}");return true;}
        if(bag.Gear(GearSlot.MainHand)!=null || bag.Gear(GearSlot.OffHand)!=null)return false;
        var load=h.Heaviest();
        if(load==null || !h.Haul(load))return false;
        Say($"Carrying {load.definition.displayName} in both arms (grip key sets it down)");
        return true;
    }
    // One press, one grip: the key alone is the main hand, Shift + key the off hand (never both); on a gamepad the two
    // grip buttons. Pressed together on one frame the off hand wins and the main is not also taken.
    public static Hand? Route(bool keyDown,bool shift,bool padMain,bool padOff)
    {
        if(padOff || keyDown && shift)return Hand.Off;
        if(padMain || keyDown)return Hand.Main;
        return null;
    }
    // What stops a switch right now (timing, not validity).
    public bool Busy
    {
        get
        {
            if(!caster)caster=GetComponent<AbilityCaster>();
            // Walking and sprinting allow it; a slide, a strike, a stagger or a cast do not.
            return !combat || !combat.CanInteract || !combat.CanChangeGear || combat.Casting || caster && caster.Pending!=null || combat.MenuOpen;
        }
    }
    // Asked from the keys or a test. Accepted at once, buffered while the body is busy, or refused if it could never be.
    public bool Request(Hand hand)
    {
        string why=Invalid(hand);
        if(why!=null){Refused++;Say(why);return false;}
        if(Busy){waiting=true;waitingFor=hand;waitUntil=Time.time+BufferSeconds;LastResult="Buffered";return false;}
        return Apply(hand);
    }
    // Why a grip can never be taken with what is carried (independent of timing), or null.
    public string Invalid(Hand hand)
    {
        if(!bag || DungeonParty.Guest)return "Not now";
        var main=bag.Gear(GearSlot.MainHand);var off=bag.Gear(GearSlot.OffHand);
        if(hand==Hand.Main)
        {
            if(main==null)return "No weapon in the main hand";
            if(Grips.MustTwoHand(main.definition) || off!=null && off.twoHands && Grips.Braceable(off.definition) && Grips.Reserves(off.definition,Grips.Strength()))
                return main.definition.paired?$"{main.definition.displayName} is held one in each hand":Grips.MustTwoHand(main.definition)?$"{main.definition.displayName} always takes both hands":$"{off.definition.displayName} takes both hands";
            if(!Grips.TwoHandOk(main.definition))return $"{main.definition.displayName} is too small for two hands";
            // Section 51D: handled only through the two-handed Strength allowance, it stays in both hands.
            if(main.twoHands && Grips.AllowanceOnly(main.definition,Grips.Strength()))return $"{main.definition.displayName} is too heavy for one hand at your Strength";
            return null;
        }
        if(off==null)return "Nothing in the off hand";
        // A massive greatshield is always braced (section 7: two-handed only).
        if(Grips.Braceable(off.definition) && off.twoHands && Grips.Reserves(off.definition,Grips.Strength()))return $"{off.definition.displayName} always takes both hands";
        // A medium or tower shield is braced in both hands (section 10); a small one, a seal or a light is held in one hand.
        if(Grips.Braceable(off.definition))return Grips.TwoHandOk(off.definition)?null:$"{off.definition.displayName} is held in one hand";
        if(off.definition.category!=ItemKind.Weapon || !Grips.TwoHandOk(off.definition) || !off.definition.moveset)return $"{off.definition.displayName} is held in one hand";
        return null;
    }
    // The switch itself: flags change here and are committed once.
    bool Apply(Hand hand)
    {
        string why=Invalid(hand);
        if(why!=null){Refused++;Say(why);return false;}
        var main=bag.Gear(GearSlot.MainHand);var off=bag.Gear(GearSlot.OffHand);
        string done;
        if(hand==Hand.Main)
        {
            if(off!=null && off.twoHands)
            {
                // Braced staff to two-handed sword: the staff goes away, the sword comes out in both hands.
                off.twoHands=false;off.sheathed=true;
                main.sheathed=false;main.twoHands=true;
                done=$"{main.itemName} in both hands";
            }
            else if(main.twoHands)
            {
                // Back to the pair: whatever was stowed returns to the off hand, if it is still carried.
                main.twoHands=false;
                if(off!=null)off.sheathed=false;
                done=off!=null?$"{main.itemName} and {off.itemName}":main.itemName+" in one hand";
            }
            else
            {
                main.sheathed=false;main.twoHands=true;
                if(off!=null)off.sheathed=true;
                done=$"{main.itemName} in both hands";
            }
        }
        else
        {
            if(off.twoHands)
            {
                off.twoHands=false;
                if(main!=null)main.sheathed=restoreFor==main?restoreSheathed:false;
                restoreFor=null;
                done=main!=null?$"{main.itemName} and {off.itemName}":off.itemName+" in one hand";
            }
            else
            {
                if(main!=null)
                {
                    // Leaving a two-handed main grip for the off-hand item goes through the pair's state.
                    if(!main.twoHands){restoreFor=main;restoreSheathed=main.sheathed;}
                    else{restoreFor=main;restoreSheathed=false;}
                    main.twoHands=false;main.sheathed=true;
                }
                off.sheathed=false;off.twoHands=true;
                done=$"{off.itemName} in both hands";
            }
        }
        if(main!=null)main.gripSet=true;
        if(!bag.GripCommit()){Refused++;Say("Not now");return false;}
        Switches++;
        LastResult=done;
        AudioCuePlayer.UI("Equip");
        return true;
    }
    void Say(string text){LastResult=text;notice=text;noticeUntil=Time.time+1.6f;AudioCuePlayer.UI("Denied");}
    public string Notice=>Time.time<noticeUntil?notice:"";
    void OnGUI()
    {
        if(!Local || Time.time>=noticeUntil || combat && combat.MenuOpen)return;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.RoundToInt(Screen.height*.018f*GameSettings.HudScale)};
        GUI.Label(new Rect(Screen.width*.5f-200,BossBar.Above(Screen.height*.8f,24),400,24),notice,style);
    }
}

// The grip key, rebindable and kept between sessions like the ability keys. Shift + the key is the off hand.
// G (the spec's suggestion) already drops an item in this game, so the default is the free C.
public static class GripBindings
{
    const string Store="Dungeon.Controls.Grip";
    public const KeyCode Default=KeyCode.C;
    static KeyCode? key;
    public static KeyCode Key
    {
        get
        {
            if(key.HasValue)return key.Value;
            int code=PlayerPrefs.GetInt(Store,(int)Default);
            key=System.Enum.IsDefined(typeof(KeyCode),code) && Free((KeyCode)code)==null?(KeyCode)code:Default;
            return key.Value;
        }
    }
    // What a key is already used for, or null.
    public static string Free(KeyCode k)
    {
        if(k==KeyCode.LeftShift || k==KeyCode.RightShift)return "the off-hand modifier";
        string used=AbilityBindings.Reserved(k);
        if(used!=null)return used;
        for(int i=0;i<4;i++)if(AbilityBindings.Key(i)==k)return $"ability {i+1}";
        return null;
    }
    public static bool Rebind(KeyCode k,out string message)
    {
        string used=Free(k);
        if(used!=null){message=$"{k} is used for {used}.";return false;}
        key=k;PlayerPrefs.SetInt(Store,(int)k);PlayerPrefs.Save();
        message=$"Grip is now on {k} (Shift+{k} for the off hand).";
        return true;
    }
    public static void ResetDefault(){key=Default;PlayerPrefs.DeleteKey(Store);pad=null;PlayerPrefs.DeleteKey(PadStore);}
    // Gamepad: one d-pad direction for the main hand, its opposite for the off hand (the d-pad is otherwise unused;
    // the shoulder and face buttons are the ability slots). The pair can be turned (up/down or left/right) and is kept.
    public enum PadPair { UpDown, DownUp, LeftRight, RightLeft }
    const string PadStore="Dungeon.Controls.GripPad";
    static PadPair? pad;
    public static PadPair Pad {get{pad??=(PadPair)Mathf.Clamp(PlayerPrefs.GetInt(PadStore,0),0,3);return pad.Value;}}
    public static void RebindPad(PadPair p){pad=p;PlayerPrefs.SetInt(PadStore,(int)p);PlayerPrefs.Save();}
    public static string PadName(bool off)=>(Pad,off) switch{(PadPair.UpDown,false) or (PadPair.DownUp,true)=>"D-pad up",(PadPair.UpDown,true) or (PadPair.DownUp,false)=>"D-pad down",
        (PadPair.LeftRight,false) or (PadPair.RightLeft,true)=>"D-pad left",_=>"D-pad right"};
    public static UnityEngine.InputSystem.Controls.ButtonControl PadControl(UnityEngine.InputSystem.Gamepad g,bool off)=>g==null?null:PadName(off) switch{
        "D-pad up"=>g.dpad.up,"D-pad down"=>g.dpad.down,"D-pad left"=>g.dpad.left,_=>g.dpad.right};
}
