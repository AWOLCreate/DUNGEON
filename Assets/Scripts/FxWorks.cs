using System;
using System.Collections.Generic;
using UnityEngine;

// What the place itself does: its traps as they go off and as they are made safe, its doors, chests, shrines and ore, its fires
// caught and put out, its machines, its roof coming down, and the yard outside where things are forged, sold and bought.
// Nothing here says where a hidden thing is: a trap is seen when it has gone off, never before.
public sealed class FxWorks : MonoBehaviour
{
    static FxWorks live;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin(){if(live)return;var o=new GameObject("Fx works");DontDestroyOnLoad(o);live=o.AddComponent<FxWorks>();}
    void OnEnable(){TrapLedger.Changed+=Trap;TrapDamage.Struck+=Struck;AudioCuePlayer.Played+=Heard;SellZone.Delivered+=Sold;GuildContracts.Paid+=Paid;}
    void OnDisable(){TrapLedger.Changed-=Trap;TrapDamage.Struck-=Struck;AudioCuePlayer.Played-=Heard;SellZone.Delivered-=Sold;GuildContracts.Paid-=Paid;}
    static readonly Color Stone=new(.60f,.56f,.50f),Iron=new(1,.8f,.5f);
    // The roof over a point, or as high as one would be.
    public static Vector3 Roof(Vector3 at,float most=12)=>Physics.Raycast(at+Vector3.up*.4f,Vector3.up,out var hit,most,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?hit.point+Vector3.down*.06f:at+Vector3.up*3.2f;

    // ---- Traps
    static void Trap(TrapMechanism t,TrapState was,TrapState now,string by)
    {
        if(!Fx.On || !t || was==now)return;
        var at=t.transform.position;
        if(now==TrapState.Triggered || now==TrapState.Exposed && was!=TrapState.Triggered)
        {
            // The blade never rests: it is seen when it cuts (Struck).
            if(t.Kind=="axe")return;
            var e=Fx.Get("trap_"+t.Kind.Replace(' ','_'));if(e==null)return;
            Fx.Play(e.name,e.at=="roof"?Roof(at):e.at is "air" or "front"?at+Vector3.up*.7f:e.at=="wall"?at+Vector3.up*1.1f:at+Vector3.up*.08f,e.Tint,e.at is "front" or "wall"?t.transform.forward:Vector3.up*.4f);
        }
        else if(now==TrapState.Disabled)Fx.Play("trap_safe",at+Vector3.up*.5f,new Color(.5f,1,.7f));
        else if(now==TrapState.Destroyed)Fx.Play("trap_smashed",at+Vector3.up*.4f,new Color(.8f,.76f,.7f));
    }
    static void Struck(TrapHit hit){if(hit.kind=="axe")Fx.Play("trap_axe",hit.point,new Color(1,.9f,.8f));}
    public static void Rune(Vector3 at,bool burst)=>Fx.Play(burst?"rune_burst":"rune_charge",at+Vector3.up*.05f,RuneTrap.Hue);
    public static void Bell(Vector3 at)=>Fx.Play("bell_rings",at+Vector3.up*.18f,new Color(1,.82f,.45f));

    // ---- Things that announce themselves by a sound of their own and nothing else: the sound is the moment.
    static void Heard(string key,Bus bus,AudioSource from)
    {
        if(!Fx.On || !from || bus is Bus.UI or Bus.Ambience or Bus.Master)return;
        var at=from.transform.position;
        switch(key)
        {
            case "Buy":Fx.Play("bought",at+Vector3.up*1.0f,new Color(1,.86f,.5f));break;
            case "Vent":Fx.Play("steam_jet",at+Vector3.up*.2f,new Color(.75f,.76f,.78f),Vector3.up);break;
            case "CartBump":Fx.Play("cart_bumps",at+Vector3.up*.15f,Iron);break;
            case "Climb":Fx.Play("climb",at+Vector3.up*1.2f,Stone);break;
            case "Lever":Fx.Play("lever",at,Iron);break;
            case "EngineStart":Fx.Play("machine_wakes",at,Iron);break;
        }
    }

    // ---- What opens and what breaks
    public static bool Broke(string prop,Vector3 at,bool clay,Vector3 push)
    {
        string kind=prop.StartsWith("Crate")?"Crate":prop.StartsWith("Barrel")?"Barrel":prop.StartsWith("Urn")?"Urn":clay?"Jar":"Crate";
        return Fx.Play("break_"+kind,at,Fx.Get("break_"+kind)?.Tint??Stone,push*.8f+Vector3.up*.3f);
    }
    public static void Door(Transform t,bool gate)=>Fx.Play(gate?"door_gate":"door_wood",t.position+Vector3.up*.08f,Stone);
    public static void Pulled(Vector3 at)=>Fx.Play("lever",at,Iron);
    public static void Pressed(Vector3 at)=>Fx.Play("plate_down",at+Vector3.up*.06f,Stone);
    public static void Chest(Transform t,bool prize){Fx.Play("chest_open",t.position+Vector3.up*.55f,new Color(1,.82f,.4f));if(prize)Fx.After(.25f,"chest_prize",t.position+Vector3.up*.75f,new Color(1,.7f,.25f));}
    public static void Cache(Transform t)=>Fx.Play("cache_open",t.position+Vector3.up*.45f+t.forward*.2f,Stone,t.forward);
    public static void Travelled(Vector3 to,Vector3 facing)=>Fx.Play("door_travel",to+Vector3.up*1.1f+facing*.8f,new Color(.7f,.75f,1));

    // ---- Shrines
    public static void Shrine(Shrine s)
    {
        if(s.Spent || !Close(s.transform.position,16))return;
        var e=Fx.Get("shrine_"+s.kind);if(e==null)return;
        for(int n=Fx.Owed(s,e.rate*(s.Awake?2.4f:1));n>0;n--)Fx.Play(e.name,s.transform.position+Vector3.up*.7f,e.Tint);
    }
    public static void Knelt(Shrine s,Component who,bool takes)
    {
        string name=takes?"shrine_takes":"gift_"+s.kind;
        Fx.Play(name,FxCast.At("body",who)+Vector3.down*.3f,takes?new Color(.9f,.12f,.12f):Fx.Get(name)?.Tint??Color.white);
    }
    public static void Woke(Transform s,Color tint)=>Fx.Play("shrine_wakes",s.position+Vector3.up*.9f,tint);

    // ---- Ore
    public static bool Mined(MineralDefinition m,Vector3 face,Vector3 way,int tier)=>m && Fx.Play("mine_"+m.id,face,m.vein,way,1+.12f*tier,1+.2f*tier);
    public static void Freed(Vector3 face,Vector3 way)=>Fx.Play("ore_freed",face,new Color(1,.9f,.7f),way);
    public static void Spent(Vector3 face)=>Fx.Play("ore_spent",face,Stone);

    // ---- Fire
    public static void Lit(Vector3 at,Color hue){if(Time.timeSinceLevelLoad>3)Fx.Play("fire_catches",at,hue);}
    public static void Dies(Vector3 at)=>Fx.Play("fire_dies",at,new Color(.5f,.48f,.46f));
    // Its last seconds: it spits and smokes.
    public static void Gutters(object who,Vector3 at,Color hue){if(Fx.On)for(int n=Fx.Owed(who,2.5f);n>0;n--)Fx.Play("fire_gutters",at,hue);}
    public static void LightOut(Vector3 at,Color hue)=>Fx.Play("light_out",at,hue);
    // Molten metal in its channel.
    public static void Lava(MoltenChannel c,BoxCollider area)
    {
        if(!Fx.On || !area || !Close(c.transform.position,24))return;
        var e=Fx.Get("lava");if(e==null)return;
        var size=Vector3.Scale(area.size,c.transform.lossyScale);float wide=Mathf.Abs(size.x*size.z);
        Vector3 Any()=>c.transform.TransformPoint(area.center+new Vector3(Fx.R(-.48f,.48f)*area.size.x,area.size.y*.5f,Fx.R(-.48f,.48f)*area.size.z));
        for(int n=Fx.Owed(c,Mathf.Clamp(wide*1.1f,2,16));n>0;n--){var p=Any();p.y=Mathf.Min(p.y,c.transform.position.y+.12f);Fx.Play(Fx.R01()<.05f?"lava_spits":"lava",p,e.Tint);}
    }

    // ---- Machines: each frame that they run.
    static void Run(string name,object who,Vector3 at,float share=1,float reach=20)
    {
        var e=Fx.On && Close(at,reach)?Fx.Get(name):null;if(e==null)return;
        for(int n=Fx.Owed(who,e.rate*share);n>0;n--)Fx.Play(e.name,at,e.Tint);
    }
    public static void Engine(object who,Vector3 at)=>Run("machine_runs",who,at);
    public static void Lift(object who,Transform cage){float s=Fx.R01()<.5f?-1.3f:1.3f;Run("lift_moves",who,cage.position+cage.right*s+Vector3.up*Fx.R(.2f,2.4f));}
    public static void Cart(object who,Transform cart,float speed){if(speed>.8f)Run("cart_rolls",who,cart.position+cart.right*(Fx.R01()<.5f?-.42f:.42f)+cart.forward*Fx.R(-.5f,.5f)+Vector3.up*.06f,Mathf.Clamp01(speed/3));}

    // ---- The roof, and what the dungeon does of its own accord
    public static bool Strains(Vector3 at)=>Fx.Play("roof_strains",at,new Color(.55f,.5f,.44f));
    public static bool Falls(Vector3 at)=>Fx.Play("roof_falls",at,new Color(.58f,.54f,.48f));
    public static void Event(DungeonEventKind kind,Vector3 at){var e=Fx.Get("event_"+kind);if(e!=null)Fx.Play(e.name,at,e.Tint);}
    // Something has set out after the party. It is far off; the sign of it opens on the floor before whoever is hunted.
    public static void Omen(){var me=DungeonParty.Local<PlayerAttack>();if(me)Event(DungeonEventKind.Hunt,me.transform.position+FxCast.Flat(me.transform.forward)*2.6f+Vector3.up*.5f);}

    // ---- The yard
    static void Sold(LootItem l){if(l)Fx.Play("coins_paid",l.transform.position+Vector3.up*.3f,new Color(1,.8f,.32f));}
    static void Paid(Contract c){var me=DungeonParty.Local<PlayerAttack>();if(me)Fx.Play("coins_paid",FxCast.At("front",me),new Color(1,.8f,.32f));}
    public static void Forged(Component who)
    {
        if(!who)return;var at=FxCast.At("front",who);
        for(int i=0;i<3;i++)Fx.After(i*.32f,"forge_blow",at,new Color(1,.6f,.2f));
    }
    public static bool Close(Vector3 at,float m){var cam=Camera.main;return cam && (cam.transform.position-at).sqrMagnitude<m*m;}
}
