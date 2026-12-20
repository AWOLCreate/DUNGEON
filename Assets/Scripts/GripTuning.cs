using System;
using UnityEngine;

// Decision rule 2: the starting values of sections 9 and 13 live in data, tunable in the Inspector
// (Resources/GripTuning.asset). Grips reads them to derive the profiles of items that are not yet authored and the
// migration seeds every item's own profiles from them; afterwards each item's profiles are edited on the item.
[CreateAssetMenu(menuName="Dungeon/Grip Tuning")]
public class GripTuning : ScriptableObject
{
    [Serializable]
    public class Row
    {
        [Tooltip("Matched against the item id (lower case), or a weapon class name such as Mace, Sword, Axe.")]
        public string key;
        [Tooltip("Two-handed relative to one-handed, e.g. 0.15 = +15%.")]
        public float damage, attackSpeed, posture, stamina, guard;
        public Row(){}
        public Row(string k,float d,float s,float p,float st,float g){key=k;damage=d;attackSpeed=s;posture=p;stamina=st;guard=g;}
    }
    [Serializable]
    public class ConduitRow
    {
        public ConduitKind kind;
        [Tooltip("Absolute Magic Conductivity, 1 = 100%. Zero: the grip does not conduct (or does not exist).")]
        public float oneHand, twoHand;
        public ConduitRow(){}
        public ConduitRow(ConduitKind k,float one,float two){kind=k;oneHand=one;twoHand=two;}
    }
    [Header("Section 9: two-handed grip relative to one-handed (first matching key wins)")]
    public Row[] rows=DefaultRows();
    [Header("Section 13: Magic Conductivity per conduit kind")]
    public ConduitRow[] conduits=DefaultConduits();
    [Tooltip("Apprentice staffs: below a standard staff.")]
    public Vector2 apprenticeStaff=new(.85f,1f);
    [Tooltip("Archmage staffs: high magical scaling.")]
    public Vector2 archmageStaff=new(1.15f,1.4f);
    [Tooltip("Share of its conductivity a conduit keeps for magic of the other school.")]
    [Range(0,1)] public float offAffinity=.8f;
    [Tooltip("Conductivity of an empty hand for a spell that needs no conduit.")]
    public float unaided=1f;

    [Serializable]
    public class BraceRow
    {
        [Tooltip("Braced (two-handed) shield guard: multiplies the shield's block share.")]
        public float guard=1.3f;
        [Tooltip("Gait while braced, x the usual allowance (slower).")]
        public float movement=.72f;
        [Tooltip("Posture pressure of the shield charge, x the usual light pressure (with the set's posture scale).")]
        public float charge=1f;
        [Tooltip("Stamina of the charge, x its set's stamina.")]
        public float stamina=1f;
        [Tooltip("Forward speed the charge drives the body at, metres per second (decays over about half a second).")]
        public float rush=6.5f;
        public BraceRow(){}
        public BraceRow(float g,float m,float c,float s,float r){guard=g;movement=m;charge=c;stamina=s;rush=r;}
    }
    [Header("Section 10: shields braced in both hands")]
    [Tooltip("Shields with at least this block share can be braced (medium shields).")]
    public float braceFrom=.08f;
    [Tooltip("From this block share a shield is a tower shield (its own braced row and set).")]
    public float towerFrom=.18f;
    [Tooltip("From this block share a shield is a massive greatshield: two-handed only, always braced.")]
    public float greatFrom=.28f;
    public BraceRow medium=new(1.3f,.72f,1f,1f,6.5f), tower=new(1.45f,.6f,1.35f,1.25f,5.2f), great=new(1.6f,.5f,1.6f,1.4f,4.2f);
    public BraceRow Brace(ItemDefinition item)=>Grips.Great(item)?great:Grips.Tower(item)?tower:medium;
    [Header("Section 14: the orb's limited steering")]
    [Tooltip("Degrees a second an orb's Fireball may turn toward the caster's aim: one hand, both hands.")]
    public Vector2 orbSteer=new(40,60);
    [Header("Section 51D: grip-only Strength allowance")]
    [Tooltip("Effective Strength for handling a compatible weapon held in both hands (requirements only; no damage, stats or unlocks).")]
    public float twoHandStrength=1.25f;
    [Tooltip("How fast a versatile weapon held in both hands gathers a charged blow, against one hand (GripProfile.charge, read by the charge gather).")]
    public float twoHandCharge=1.2f;

    public static Row[] DefaultRows()=>new[]{
        new Row("shortsword",.05f,.05f,.10f,-.05f,.10f),new Row("broadsword",.18f,-.05f,.25f,.10f,.20f),
        new Row("longsword",.15f,.05f,.20f,.05f,.20f),new Row("bastard",.25f,0,.30f,.10f,.25f),
        new Row("katana",.12f,.08f,.18f,-.05f,.15f),new Row("scimitar",.08f,.10f,.10f,-.05f,.05f),new Row("sabre",.08f,.10f,.10f,-.05f,.05f),
        new Row("battleaxe",.20f,-.05f,.30f,.15f,.15f),new Row("warhammer",.25f,-.10f,.40f,.20f,.25f),
        new Row("spear",.12f,.05f,.20f,-.05f,.15f),new Row("staff",.15f,.15f,.25f,-.10f,.30f),
        new Row("Mace",.15f,0,.35f,.10f,.20f),new Row("Sword",.10f,0,.15f,0,.15f),new Row("Axe",.20f,-.05f,.30f,.15f,.15f),
        new Row("Hammer",.25f,-.10f,.40f,.20f,.25f),new Row("Polearm",.12f,.05f,.20f,-.05f,.15f)};
    public static ConduitRow[] DefaultConduits()=>new[]{
        new ConduitRow(ConduitKind.Staff,1f,1.2f),new ConduitRow(ConduitKind.Greatstaff,0,1.45f),new ConduitRow(ConduitKind.Wand,1f,0),
        new ConduitRow(ConduitKind.Grimoire,1f,1.15f),new ConduitRow(ConduitKind.Orb,.95f,1.15f),new ConduitRow(ConduitKind.Seal,1f,0),
        new ConduitRow(ConduitKind.Chime,1f,0),new ConduitRow(ConduitKind.Talisman,.9f,0),new ConduitRow(ConduitKind.Relic,1.05f,0),
        new ConduitRow(ConduitKind.Scepter,.9f,1f),new ConduitRow(ConduitKind.EnchantedBlade,.75f,.85f),
        new ConduitRow(ConduitKind.EnchantedSpear,.8f,.9f),new ConduitRow(ConduitKind.RunicGauntlet,.85f,0)};

    static GripTuning live;
    // The tuning asset, or the built-in starting values if it is missing.
    public static GripTuning Live
    {
        get
        {
            if(live)return live;
            live=Resources.Load<GripTuning>("GripTuning");
            if(!live){live=CreateInstance<GripTuning>();live.hideFlags=HideFlags.HideAndDontSave;}
            return live;
        }
    }
    public Row Find(ItemDefinition item)
    {
        if(!item || rows==null)return null;
        string id=(item.id??"").ToLowerInvariant();
        foreach(var r in rows)if(r!=null && !string.IsNullOrEmpty(r.key) && char.IsLower(r.key[0]) && id.Contains(r.key))return r;
        string cls=item.weapon.ToString();
        foreach(var r in rows)if(r!=null && r.key==cls)return r;
        return null;
    }
    public ConduitRow Conduit(ConduitKind kind)
    {
        if(conduits!=null)foreach(var c in conduits)if(c!=null && c.kind==kind)return c;
        return null;
    }
}
