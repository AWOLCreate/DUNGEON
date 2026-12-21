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
        if(part==BodyPart.Gap)return Stage==2?seam:anatomy[2];
        foreach(var r in anatomy)if(r.part==part)return r;
        return PartRule.Even;
    }
    // Regions follow the bones of the Sovereign rig (king.py): bone heads are Root 2.0, Spine 2.41, Mask 3.56 m.
    void Shape()
    {
        Volumes=gameObject.AddComponent<MonsterVolumes>();
        Volumes.Bind(Life,motion,Rule);
        // The rig also has a mesh named Spine, so regions hang from Root and Mask only.
        Volumes.Span("Root","Mask",1.37f,.44f,BodyPart.Head);
        Volumes.Span("Root","Mask",1.04f,.2f,BodyPart.Joint);
        Volumes.Span("Root","Mask",.68f,.62f,BodyPart.Plate);
        Volumes.Span("Root","Mask",.28f,.55f,BodyPart.Plate);
        Volumes.Span("Root","Spine",0,.5f,BodyPart.Body);
        foreach(string s in new[]{"L","R"})
        {
            Volumes.Span("Arm"+s,"Fore"+s,.05f,.48f,BodyPart.Plate);
            Volumes.Span("Arm"+s,"Fore"+s,.6f,.27f,BodyPart.Limb);
            Volumes.Span("Fore"+s,"Fore"+s,0,.26f,BodyPart.Joint);
            Volumes.Span("Fore"+s,"Hand"+s,.5f,.3f,BodyPart.Plate);
            Volumes.Span("Hand"+s,"Hand"+s,0,.26f,BodyPart.Limb);
            Volumes.Span("Thigh"+s,"Shin"+s,.4f,.4f,BodyPart.Plate);
            Volumes.Span("Shin"+s,"Shin"+s,0,.27f,BodyPart.Joint);
            Volumes.Span("Shin"+s,"Foot"+s,.5f,.32f,BodyPart.Plate);
            Volumes.Span("Foot"+s,"Foot"+s,0,.28f,BodyPart.Limb);
        }
        // Phase II: the seams the azure light breaks through. Closed (plate) until he awakens.
        foreach(var spot in Seams)if(spot.weak>0)Volumes.Track("Seam "+spot.joint,()=>spot.Where(motion,transform),spot.weak,BodyPart.Gap);
        Volumes.enabled=false;
        Life.Scale=Weigh;
    }
    // A broken king, and a riposte, are worth more. Applied to blows from fighters only.
    int Weigh(CombatImpact hit,int amount)
    {
        var by=hit.source?hit.source.GetComponent<CombatController>():null;
        if(!by)return amount;
        LastPart=hit.part;
        float scale=1;
        if(posture.Broken)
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
        if(!by || Attack==null)return;
        float force=hit.damage+hit.stagger*10;
        if(Armored)
        {
            if(force<Attack.armor)
            {
                Shrugged++;
                AudioCuePlayer.Play("Armor",hit.point,Bus.Combat,.5f,false,40);
                HuntCue.Burst(hit.point,new Color(.72f,.76f,.84f),7);
                by.Notice("Armored");
                return;
            }
        }
        else if(Age>=Attack.startup || force<interrupt)return;
        if(Time.time<steadyUntil)return;
        Interrupts++;steadyUntil=Time.time+interruptRest;
        FallsLeft=0;ChainIndex=0;
        HuntCue.Burst(hit.point,new Color(1,.85f,.55f),10);
        by.Notice("Interrupted");
        Enter("Hit");next=Time.time+1;
    }
    // A seam of light: a bone, how far along it, and an offset in the King's own space (bones carry the import
    // scale, so nothing is placed in bone space). weak is the radius of the weak point it opens; 0 for none.
    sealed class Seam
    {
        public string joint;public float along,weak;public Vector3 outward,size;
        public Seam(string j,float a,Vector3 o,Vector3 s,float w){joint=j;along=a;outward=o;size=s;weak=w;}
        public Transform Bone(MonsterMotion m)=>joint=="Spine"?m.Joint("Mask")?.parent:m.Joint(joint);
        public Vector3 Where(MonsterMotion m,Transform king)
        {
            var b=Bone(m);
            return b?b.position+b.up*along+king.TransformDirection(outward):king.position;
        }
    }
    static readonly Seam[] Seams=
    {
        new("Spine",.62f,new(0,0,.6f),new(.5f,.06f,.06f),.3f),
        new("Spine",.62f,new(0,0,.6f),new(.06f,.5f,.06f),0),
        new("Mask",.47f,new(0,0,.44f),new(.3f,.04f,.04f),.15f),
        new("ArmL",.32f,new(-.27f,0,0),new(.05f,.32f,.05f),.16f),
        new("ArmR",.32f,new(.27f,0,0),new(.05f,.32f,.05f),.16f),
        new("ThighL",.42f,new(0,0,.38f),new(.05f,.36f,.05f),.17f),
        new("ThighR",.42f,new(0,0,.38f),new(.05f,.36f,.05f),.17f),
    };
    void PlaceSeams()
    {
        for(int i=0;i<seams.Count && i<Seams.Length;i++)
        {
            var s=Seams[i];var b=s.Bone(motion);
            if(!b || !seams[i])continue;
            var face=transform.TransformDirection(s.outward).normalized;
            seams[i].transform.SetPositionAndRotation(s.Where(motion,transform),Quaternion.LookRotation(Vector3.ProjectOnPlane(face,b.up).sqrMagnitude>.001f?Vector3.ProjectOnPlane(face,b.up):face,b.up));
        }
    }
    void LateUpdate(){if(aura)PlaceSeams();}
    // The moment a committed attack can no longer be flinched out of is announced.
    void ShowArmor()
    {
        if(armorShown || !Armored)return;
        armorShown=true;ArmorShown++;
        var at=transform.position+Vector3.up*3.2f;
        AudioCuePlayer.Play("Armor",at,Bus.Attacks,.46f,false,26);
        HuntCue.Burst(at,new Color(.72f,.76f,.84f),12,Vector3.up*.3f);
    }
}
