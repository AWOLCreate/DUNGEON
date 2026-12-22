using UnityEngine;

// Phase VIII+ item 99 (with the Sovereign's share of 45 and 46): boss posture, hyperarmour and weak points.
// He is struck through real regions of his body, not his upright hull. Committed attacks carry armour from
// part-way through the wind-up; a light blow is shrugged off with a cue, a blow heavier than the armour still
// cuts the attack short. Unarmoured wind-ups give way to a real blow, but not again for a few seconds.
// A posture break leaves him open: blows land harder, heavy ones hardest, and ripostes after a perfect guard too.
public sealed partial class KistaSovereign
{
    [Header("Hyperarmour and openings")]
    // Damage + 10 x stagger a blow needs to cut short an unarmoured wind-up.
    [Min(0)] public float interrupt=28;
    // Seconds after being cut short before it can happen again.
    [Min(0)] public float interruptRest=3.5f;
    [Min(1)] public float brokenScale=1.5f;
    [Min(1)] public float brokenHeavyScale=2;
    [Min(1)] public float riposteScale=1.35f;

    public int Shrugged {get;private set;}
    public int Interrupts {get;private set;}
    public int ArmorShown {get;private set;}
    public int Crushing {get;private set;}
    public int Ripostes {get;private set;}
    public int Guarded {get;private set;}
    public BodyPart LastPart {get;private set;}
    public MonsterVolumes Volumes {get;private set;}
    public bool Armored=>Attack!=null && Attack.armor>0 && Age>=Attack.startup*Attack.armorFrom && Age<Attack.startup+Attack.active;
    float steadyUntil;
    bool armorShown;

    static readonly PartRule[] anatomy=
    {
        new(BodyPart.Head,1.3f,1.25f,1.2f),     // the helm
        new(BodyPart.Joint,1.25f,1.3f,1.25f),   // elbows, knees, the neck: gaps in the plate
        new(BodyPart.Plate,.85f,.9f,.7f),       // breastplate, pauldrons, vambraces, greaves
        new(BodyPart.Limb,.9f,.9f,.9f),
    };
    static readonly PartRule seam=new(BodyPart.Gap,1.6f,1.5f,1.4f);
    PartRule Rule(BodyPart part)
    {
        if(part==BodyPart.Gap)return seam;
        foreach(var r in anatomy)if(r.part==part)return r;
        return PartRule.Even;
    }
    // Regions follow the bones of the Sovereign rig (Art/Sovereign/joints.py). At rest the hips stand at 2.9 m, the breast
    // at 4.1 m and the helm at 5.1 m, so a man on foot reaches the legs, the tassets, the forearms and the low sweep of
    // his arms; the chest and helm come down to him when he kneels, plants the sword, or is broken.
    void Shape()
    {
        Volumes=gameObject.AddComponent<MonsterVolumes>();
        Volumes.Bind(Life,motion,Rule);
        Volumes.Span("Mask","Crown",.70f,.42f,BodyPart.Head);
        Volumes.Span("Chest","Mask",.94f,.24f,BodyPart.Joint);
        Volumes.Span("Chest","Mask",.48f,.66f,BodyPart.Plate);
        Volumes.Span("Spine","Chest",.4f,.6f,BodyPart.Plate);
        Volumes.Span("Root","Spine",.25f,.58f,BodyPart.Body);
        // The mail skirt and the tabard hang between his thighs almost to the knee: a cut there meets cloth and mail, not
        // the air between his legs.
        foreach(float down in new[]{.35f,.8f,1.2f})
        {
            float t=down/1.2f;
            Volumes.Track("Skirt",()=>Vector3.Lerp(motion.Point("Root"),(motion.Point("ShinL")+motion.Point("ShinR"))*.5f,t)-Vector3.up*(t*.4f)+transform.forward*(.12f+.14f*t),.44f,BodyPart.Body);
        }
        foreach(string s in new[]{"L","R"})
        {
            Volumes.Span("Pauld"+s,"Arm"+s,.5f,.46f,BodyPart.Plate);
            Volumes.Span("Arm"+s,"Fore"+s,.6f,.29f,BodyPart.Limb);
            Volumes.Span("Fore"+s,"Fore"+s,0,.27f,BodyPart.Joint);
            Volumes.Span("Fore"+s,"Hand"+s,.55f,.29f,BodyPart.Plate);
            Volumes.Span("Hand"+s,"Hand"+s,0,.28f,BodyPart.Limb);
            Volumes.Span("Thigh"+s,"Shin"+s,.25f,.42f,BodyPart.Plate);
            Volumes.Span("Thigh"+s,"Shin"+s,.65f,.38f,BodyPart.Plate);
            Volumes.Span("Shin"+s,"Shin"+s,0,.3f,BodyPart.Joint);
            Volumes.Span("Shin"+s,"Foot"+s,.3f,.42f,BodyPart.Plate);
            Volumes.Span("Shin"+s,"Foot"+s,.7f,.4f,BodyPart.Plate);
            Volumes.Span("Foot"+s,"Foot"+s,0,.32f,BodyPart.Limb);
        }
        // What stands open once he has awakened, or while his posture is broken: the core, the visor, and the joints the
        // azure fire breaks through.
        Volumes.Track("Core gap",()=>motion.Point("Core"),.32f,BodyPart.Gap);
        Volumes.Track("Visor gap",()=>motion.Point("Visor"),.17f,BodyPart.Gap);
        foreach(string s in new[]{"L","R"})
        {
            string shin="Shin"+s,fore="Fore"+s;
            Volumes.Track(shin+" gap",()=>motion.Point(shin),.17f,BodyPart.Gap);
            Volumes.Track(fore+" gap",()=>motion.Point(fore),.17f,BodyPart.Gap);
        }
        Volumes.enabled=false;
        Life.Scale=Weigh;
    }
    // A broken king, and a riposte, are worth more. Applied to blows from fighters only.
    int Weigh(CombatImpact hit,int amount)
    {
        var by=hit.source?hit.source.GetComponent<CombatController>():null;
        if(!by)return amount;
        LastPart=hit.part;
        // Into the guard: the steel takes most of it.
        if(InStance && Provokes(hit)){Guarded++;return Mathf.RoundToInt(amount*book.guardLeak);}
        float scale=1;
        if(posture.Broken && by.Victim==null)
        {
            bool heavy=by.ComboIndex<0;
            scale*=heavy?brokenHeavyScale:brokenScale;
            if(heavy){Crushing++;by.Notice("Crushing blow");}
        }
        if(by.Attack!=null && by.Attack.context==AttackContext.Riposte){scale*=riposteScale;Ripostes++;by.Notice("Royal riposte");}
        return Mathf.RoundToInt(amount*scale);
    }
    // Called from React for a blow that did not break his posture while he is attacking.
    void Withstand(CombatImpact hit)
    {
        var by=hit.source?hit.source.GetComponent<CombatController>():null;
        if(!by || Attack==null || Airborne)return;
        float force=hit.damage+hit.stagger*10;
        if(Armored)
        {
            if(force<Attack.armor)
            {
                Shrugged++;spared=Time.time;
                RoyalVoice.Say("KingArmor",hit.point,.76f*Weight,Bus.Combat,40);
                HuntCue.Burst(hit.point,new Color(.72f,.76f,.84f),7);
                by.Notice("Armored");
                return;
            }
        }
        else if(Age>=Attack.startup || force<interrupt)return;
        if(Time.time<steadyUntil)return;
        Interrupts++;steadyUntil=Time.time+interruptRest;
        HuntCue.Burst(hit.point,new Color(1,.85f,.55f),10);
        by.Notice("Interrupted");
        Enter("Hit");next=Time.time+1;
    }
    // The moment a committed attack can no longer be flinched out of is announced.
    void ShowArmor()
    {
        Volumes.GapsOpen=Stage==2 || posture.Broken;
        if(armorShown || !Armored)return;
        armorShown=true;ArmorShown++;
        var at=motion.Point("Guard");
        RoyalVoice.Say("KingArmor",at,.55f*Weight,Bus.Attacks,60);
        HuntCue.Burst(at,new Color(.72f,.76f,.84f),12,Vector3.up*.3f);
    }
}
