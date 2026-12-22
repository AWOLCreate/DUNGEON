using UnityEngine;

// Section 31: dressing a wound is a short deliberate action. H with a bandage or salve chosen (RemedyBelt) starts it; it
// completes after InjuryTuning.bandageSeconds (salve: salveSeconds) and only then is the item used, through the unchanged
// Professions.Use (which clears Bleeding and starts the slow Mending). It is interrupted, using nothing, by a blow landing
// (status ticks do not count: a bleeding body can bind its own bleed), by attacking, guarding, dodging, a stagger,
// sprinting, opening a menu or death. Consumption, interruption and cleanup are deterministic: exactly one item on
// completion, none otherwise. A finished dressing leaves a faint Dressing scent record where it was done.
[DisallowMultipleComponent]
public sealed class BandageAction : MonoBehaviour
{
    CombatController combat;Inventory bag;Health life;
    public bool Busy {get;private set;}
    public string Item {get;private set;}="";
    public float Started {get;private set;}
    public float Duration {get;private set;}
    public float Progress=>Busy?Mathf.Clamp01((Time.time-Started)/Mathf.Max(.01f,Duration)):0;
    public int Completed {get;private set;}
    public int Interrupted {get;private set;}
    public string LastResult {get;private set;}="";
    public static BandageAction Of(Component who)
    {
        if(!who)return null;
        var c=who.GetComponentInParent<CombatController>();
        if(!c)return null;
        return c.TryGetComponent<BandageAction>(out var a)?a:c.gameObject.AddComponent<BandageAction>();
    }
    public static bool Deliberate(string id)=>id==Professions.Bandage || id==Professions.Salve;
    void Awake(){combat=GetComponent<CombatController>();bag=GetComponent<Inventory>();life=GetComponent<Health>();}
    void OnEnable(){if(!life)life=GetComponent<Health>();if(life)life.DamageTaken+=Struck;}
    void OnDisable(){if(life)life.DamageTaken-=Struck;if(Busy)Stop("interrupted");}
    void Struck(int amount){if(Busy && amount>0 && !StatusBearer.Ticking)Stop("A blow interrupts the dressing.");}
    public bool Begin(string id,out string why)
    {
        why="";
        if(Busy){why="Already dressing a wound.";return false;}
        if(!combat || !bag || !life || life.IsDead){why="Cannot do that now.";return false;}
        if(!bag.items.Exists(i=>i.definition && i.definition.id==id)){why="None in the pack.";return false;}
        var status=StatusBearer.Of(life,false);
        bool hurt=life.CurrentHealth<life.maxHealth,bleeding=status && status.Has(StatusKind.Bleeding),poisoned=status && status.Has(StatusKind.Poisoned);
        if(id==Professions.Bandage && !hurt && !bleeding){why="Nothing to bind.";return false;}
        if(id==Professions.Salve && !hurt && !bleeding && !poisoned){why="Nothing to treat.";return false;}
        if(combat.Attack!=null || combat.Guarding || combat.MenuOpen || combat.Phase is CombatPhase.Stagger or CombatPhase.Dodge or CombatPhase.Disabled){why="Hands are busy.";return false;}
        Busy=true;Item=id;Started=Time.time;
        Duration=id==Professions.Salve?InjuryTuning.Live.salveSeconds:InjuryTuning.Live.bandageSeconds;
        if(Application.isPlaying)AudioCuePlayer.Play("Cloth",transform.position+Vector3.up,Bus.Movement,.3f);
        why=(id==Professions.Salve?"Applying a salve":"Binding the wound")+"...";
        return true;
    }
    public void Stop(string why){if(!Busy)return;Busy=false;Interrupted++;LastResult=why;if(combat && Application.isPlaying)combat.Announce(why);}
    void Update()
    {
        if(!Busy)return;
        if(!life || life.IsDead){Busy=false;Interrupted++;LastResult="died";return;}
        if(combat.MenuOpen){Stop("The dressing is set aside.");return;}
        if(combat.Attack!=null || combat.Guarding || combat.Phase==CombatPhase.Stagger || combat.Phase==CombatPhase.Dodge){Stop("The dressing is interrupted.");return;}
        var motor=GetComponent<StarterAssets.FirstPersonController>();
        var body=GetComponent<CharacterController>();
        if(motor && body && new Vector2(body.velocity.x,body.velocity.z).magnitude>motor.MoveSpeed*1.15f){Stop("Running interrupts the dressing.");return;}
        FxBody.Bandaging(this);
        if(Time.time-Started<Duration)return;
        Busy=false;
        int at=bag.items.FindIndex(i=>i.definition && i.definition.id==Item);
        if(at<0){Interrupted++;LastResult="The dressing is gone.";return;}
        bool ok=Professions.Use(combat,bag,at,out var message);
        LastResult=message;
        if(ok)
        {
            Completed++;Fx.Forget(this);FxBody.Bandaged(this);
            if(!DungeonParty.Guest)ScentLedger.Add(this,transform.position,.2f,InjuryTuning.Live.scentSeconds*.5f,ScentKind.Dressing,Item==Professions.Salve?"salve":"bandage");
        }
        if(Application.isPlaying)combat.Announce(message);
    }
    void OnGUI()
    {
        if(!Busy || Event.current.type!=EventType.Repaint || DungeonParty.Local<CombatController>()!=combat)return;
        float w=220,h=8,x=Screen.width*.5f-w*.5f,y=Screen.height*.62f;
        var keep=GUI.color;
        GUI.color=new Color(0,0,0,.6f);GUI.DrawTexture(new Rect(x-2,y-2,w+4,h+4),Texture2D.whiteTexture);
        GUI.color=new Color(.85f,.82f,.75f,.95f);GUI.DrawTexture(new Rect(x,y,w*Progress,h),Texture2D.whiteTexture);
        GUI.color=keep;
    }
}
