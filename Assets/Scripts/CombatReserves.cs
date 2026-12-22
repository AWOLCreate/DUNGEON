using UnityEngine;

public sealed partial class CombatController
{
    public float Stamina {get; private set;}=100;
    // Endurance raises it above the base 100. Posture stays on a 0-100 scale.
    public float StaminaBonus {get; set;}
    public float MaxStamina=>100+Mathf.Max(0,StaminaBonus);
    public float Posture {get; private set;}
    public bool CanSprint=>!winded && Stamina>0;
    bool winded;
    float restAt, steadyAt, brokenUntil;
    public bool Broken=>Time.time<brokenUntil;
    // Which sound the last broken guard made: "Fracture" for posture, "Break" for exhaustion.
    public string LastBreak {get;private set;}="";
    // Developer tools only: full stamina and mana, posture cleared.
    public void RefillReserves(){if(!DungeonParty.Guest){FxBody.Refreshed(this);ResetReserves();RestoreMana(MaxMana);}}
    void ResetReserves()
    {
        Stamina=MaxStamina;Posture=restAt=steadyAt=brokenUntil=0;
        winded=false;
    }
    internal void ReceiveReserves(float stamina,float posture,bool broken,GuardSector sector)
    {
        if(!DungeonParty.Guest)return;
        Stamina=stamina;Posture=posture;Sector=sector;
        brokenUntil=broken?Time.time+.25f:0;
        winded=stamina<=0 || winded && stamina<15;
    }
    bool Spend(float cost)
    {
        // Armor asks a little more of every action, by its class (ItemDefinition.effort).
        cost*=GearEffects.Effort(this)*(1+(bag?bag.Effort:0));
        if(DungeonParty.Guest || !float.IsFinite(cost) || cost<0 || cost>Stamina)return false;
        Stamina-=cost;
        winded|=Stamina<=0;
        restAt=Mathf.Max(restAt,Time.time+.8f);
        return true;
    }
    public void RestoreStamina(float amount){if(!DungeonParty.Guest && amount>0 && float.IsFinite(amount))Stamina=Mathf.Min(MaxStamina,Stamina+amount);}
    public void SprintStep(float dt)
    {
        if(DungeonParty.Guest || dt<=0 || !CanSprint)return;
        Spend(Mathf.Min(Stamina,8*dt));
        restAt=Time.time+1;
    }
    void RecoverReserves()
    {
        if(Time.time>=restAt)Stamina=Mathf.Min(MaxStamina,Stamina+18*Time.deltaTime);
        if(Stamina>=15)winded=false;
        if(Time.time>=steadyAt)Posture=Mathf.Max(0,Posture-15*Time.deltaTime);
    }
    bool StrainGuard(int damage,float stagger)
    {
        if(Broken)return true;
        float cost=Mathf.Max(1,damage*Style.blockEffort);
        bool paid=Spend(cost);
        if(!paid)Spend(Stamina);
        Posture=Mathf.Min(100,Posture+damage*Style.blockPressure+8*Mathf.Max(0,stagger));
        steadyAt=Time.time+2;
        if(paid && Posture<100)return false;
        bool fracture=Posture>=100;
        if(fracture)Posture=0;
        blocking=false;
        float seconds=fracture?1:.6f;
        brokenUntil=Time.time+seconds;
        Timed(CombatPhase.Stagger,seconds,"Stagger");
        Signal(fracture?"Posture broken":"Exhausted");
        // Out of breath and broken are different things and do not sound alike.
        AudioCuePlayer.Play(fracture?"Fracture":"Break",transform.position+Vector3.up,Bus.Combat,fracture?.7f:.5f);
        LastBreak=fracture?"Fracture":"Break";
        return true;
    }
    void DrawReserves()
    {
        if(GuildHud.Showing)return;
        if(MenuOpen || Phase==CombatPhase.Disabled || DungeonParty.Menu)return;
        var saved=GUI.color;var unscaled=GUI.matrix;
        // Laid out for 1080 lines; grows from the bottom centre with the ability bar and mana above it (AbilityCaster).
        GUIUtility.ScaleAroundPivot(Vector2.one*GameSettings.HudScale,new Vector2(Screen.width*.5f,Screen.height));
        void Meter(float value,string label,int y,Color ink,float full=100)
        {
            float x=Screen.width*.5f-98;
            GUI.color=new Color(.09f,.075f,.06f,.88f);
            GUI.DrawTexture(new Rect(x,y,196,20),Texture2D.whiteTexture);
            GUI.color=ink;
            GUI.DrawTexture(new Rect(x+2,y+16,192*Mathf.Clamp01(value/full),3),Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(new Rect(x+8,y-3,180,22),label+"   "+Mathf.CeilToInt(value));
        }
        if(Stamina<MaxStamina)Meter(Stamina,"Stamina",Screen.height-49,new Color(.55f,.94f,.65f),MaxStamina);
        if(Posture>0 || Broken)Meter(Posture,Broken?"Guard broken":"Posture",Screen.height-72,new Color(1,.7f,.24f));
        GUI.color=saved;GUI.matrix=unscaled;
    }
}
