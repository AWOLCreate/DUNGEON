using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Save overhaul, spec sections 9 and 11: the player's own condition in an expedition left in the middle, and the pause
// that follows taking it up again.
//
// Kept beside ExpeditionSave (through its Saving and Resumed events, so ExpeditionSave.cs did not change): stamina, mana
// and every status the player carries with the time it has left (bleeding, poison, blessings...). Health, the pack and
// the purchased bonuses already travel with RunManager; injury is worked out again from health; position and facing are
// ExpeditionSave's own. What was spent stays spent: nothing here refunds mana, stamina or a consumed potion, and a status
// comes back with only the time it had left.
//
// The gate: from the moment a resumed dungeon starts building until the player presses a key, the player cannot be hurt,
// and once everything stands the game holds still (time scale 0) under a quiet "Press any key to resume". Then every
// threat that was there carries on from where it was.
public static class ExpeditionPlayerSave
{
    public const string StorageKey="Dungeon.ExpeditionPlayer";
    [Serializable] public sealed class Record{public float stamina=-1,mana=-1;public List<Status> statuses=new();public string expedition="";}
    [Serializable] public sealed class Status{public StatusKind kind;public float left;public int stacks;}
    public static Record Last {get;private set;}
    public static int Applied {get;private set;}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        ExpeditionSave.Saving-=Capture;ExpeditionSave.Saving+=Capture;
        ExpeditionSave.Resumed-=Restore;ExpeditionSave.Resumed+=Restore;
        if(!UnityEngine.Object.FindAnyObjectByType<ResumeGate>()){var go=new GameObject("Resume gate");go.hideFlags=HideFlags.HideInHierarchy;UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<ResumeGate>();}
    }
    static void Capture(KistaWorld world)
    {
        var me=DungeonParty.Local<CombatController>();
        if(!me || !world || world.plan==null)return;
        var r=new Record{expedition=world.plan.expedition};
        r.stamina=me.Stamina;
        r.mana=me.Mana;
        var bearer=StatusBearer.Of(me,false);
        if(bearer)foreach(var k in bearer.All)r.statuses.Add(new Status{kind=k,left=bearer.Left(k),stacks=bearer.Stacks(k)});
        PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(r));
    }
    static void Set(object o,string prop,float v)
    {
        var p=o.GetType().GetProperty(prop,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        p?.GetSetMethod(true)?.Invoke(o,new object[]{v});
    }
    static void Restore(KistaWorld world)
    {
        Last=null;
        if(!PlayerPrefs.HasKey(StorageKey) || !world || world.plan==null)return;
        Record r;try{r=JsonUtility.FromJson<Record>(PlayerPrefs.GetString(StorageKey));}catch{return;}
        if(r==null || r.expedition!=world.plan.expedition)return;
        var me=DungeonParty.Local<CombatController>();
        if(!me)return;
        if(r.stamina>=0)Set(me,"Stamina",Mathf.Min(r.stamina,me.MaxStamina));
        if(r.mana>=0)Set(me,"Mana",Mathf.Min(r.mana,me.MaxMana));
        foreach(var s in r.statuses)
        {
            var rule=StatusTuning.Live.For(s.kind);
            if(rule==null || s.left<=.05f || rule.seconds<=0)continue;
            var bearer=StatusBearer.Of(me);
            // Given again for only the time it had left; stacks as they were.
            for(int i=0;i<Mathf.Max(1,s.stacks);i++)bearer.Give(s.kind,s.left/rule.seconds);
        }
        Last=r;Applied++;
    }
    // Out of the dungeon the record means nothing; SaveVault carries it only while an expedition is in progress.
    public static void Clear()=>PlayerPrefs.DeleteKey(StorageKey);
}

public sealed class ResumeGate : MonoBehaviour
{
    public static bool Holding {get;private set;}
    public static bool Shielding {get;private set;}
    public static int Gates {get;private set;}
    // Trials: let go on the next frame. Unset, batch runs (every automated trial) let go at once; true or false overrides.
    public static bool? AutoRelease;
    Health shielded;bool wasInvulnerable;float heldScale=1;bool waiting;
    void OnEnable(){ExpeditionSave.Resumed+=Hold;}
    void OnDisable(){ExpeditionSave.Resumed-=Hold;}
    void Update()
    {
        // While the dungeon is being built again, nothing hurts the player.
        if(ExpeditionSave.Resuming && !Shielding){var me=DungeonParty.Local<Health>();if(me){shielded=me;wasInvulnerable=me.Invulnerable;me.Invulnerable=true;Shielding=true;}}
        if(Holding)
        {
            Time.timeScale=0;
            if(waiting){waiting=false;return;} // not the key press that may have opened the game
            if((AutoRelease??Application.isBatchMode) || AnyKey())Release();
        }
        else if(Shielding && !ExpeditionSave.Resuming && !waiting){/* the resume was given up: let go */Unshield();}
    }
    static bool AnyKey()
    {
        var kb=UnityEngine.InputSystem.Keyboard.current;var pad=UnityEngine.InputSystem.Gamepad.current;var mouse=UnityEngine.InputSystem.Mouse.current;
        if(kb!=null && kb.anyKey.wasPressedThisFrame)return true;
        if(mouse!=null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))return true;
        if(pad!=null)foreach(var c in pad.allControls)if(c is UnityEngine.InputSystem.Controls.ButtonControl b && b.wasPressedThisFrame)return true;
        return false;
    }
    void Hold(KistaWorld world)
    {
        if(DungeonParty.Guest || DungeonParty.Host)return; // a party session keeps running for everyone
        heldScale=Time.timeScale>0?Time.timeScale:1;
        Holding=true;waiting=true;Gates++;
        if(!Shielding){var me=DungeonParty.Local<Health>();if(me){shielded=me;wasInvulnerable=me.Invulnerable;me.Invulnerable=true;Shielding=true;}}
    }
    void Release()
    {
        Holding=false;
        Time.timeScale=heldScale;
        Unshield();
    }
    void Unshield()
    {
        if(shielded)shielded.Invulnerable=wasInvulnerable;
        shielded=null;Shielding=false;
    }
    void OnGUI()
    {
        if(!Holding || Event.current.type!=EventType.Repaint)return;
        float u=Mathf.Min(Screen.height/900f,Screen.width/1440f);
        UiGuild.Fill(new Rect(0,0,Screen.width,Screen.height),UiGuild.A(UiGuild.Ink,.35f));
        float pulse=.65f+.35f*Mathf.Sin(Time.unscaledTime*2.2f);
        UiGuild.Text(Screen.width*.5f,Screen.height*.78f,"Press any key to resume",26*u,UiGuild.A(UiGuild.Bone,pulse),true,0);
    }
}
