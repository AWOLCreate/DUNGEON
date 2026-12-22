using UnityEngine;

// Section 39/41: the tunable data of one trap variant (Decision rule 2: starting values live in the Inspector).
// One asset per kind under Resources/Traps/Variants/<kind>.asset; a kind without an asset uses Defaults(kind).
// Repeat triggers and reset times are explicit here:
//   charges  how many times it can fire before it is spent (0 = it never runs out, a continuous or cycling mechanism)
//   rearm    seconds after firing before it is live again by itself (negative = it never re-arms on its own: only a
//            physical repair, TrapMechanism.Repair, makes it live again)
//   cycle    seconds between bursts for a mechanism that runs on its own (a swinging axe, a breathing flame vent)
[CreateAssetMenu(menuName="Dungeon/Trap variant")]
public sealed class TrapVariantData : ScriptableObject
{
    public string kind="";
    public bool generate=true;
    [Range(0,1)] public float chance=.25f;
    [Min(0)] public int damage=14;
    public bool applies;
    public StatusKind status=StatusKind.Bleeding;
    [Min(0)] public float statusScale=1;
    [Min(0)] public int charges=1;
    public float rearm=-1;
    [Min(0)] public float cycle;
    // Warning before the payload (a creak, a hiss, a hum, a burning fuse).
    [Min(0)] public float delay=.3f;
    [Min(.1f)] public float radius=1.2f;
    // Supported weight that sets it off (kg; TrapWeight: a player is 75 plus what they carry).
    [Min(0)] public float threshold=20;
    // The attribute that assists working it by hand (section 41): a quicker hand, never a requirement.
    public CharacterStats.Attribute skill=CharacterStats.Attribute.Dexterity;
    [Min(.1f)] public float hold=1.5f;
    // How long a body is held (jaws, a net), seconds.
    [Min(0)] public float holdSeconds;

    static readonly System.Collections.Generic.Dictionary<string,TrapVariantData> cache=new();
    public static TrapVariantData For(string kind)
    {
        if(cache.TryGetValue(kind,out var d) && d)return d;
        d=Resources.Load<TrapVariantData>("Traps/Variants/"+kind);
        if(!d){d=CreateInstance<TrapVariantData>();Defaults(kind,d);}
        cache[kind]=d;
        return d;
    }
    public static void Forget()=>cache.Clear();
    // The starting values of every kind (also what TrapVariantCheck.MakeAssets writes).
    public static void Defaults(string kind,TrapVariantData d)
    {
        d.kind=kind;d.name=kind;
        var A=CharacterStats.Attribute.Dexterity;
        switch(kind)
        {
            case "darts":   Set(d,.3f,9,true,StatusKind.Bleeding,.5f,3,3,0,.15f,.7f,15,A,1.4f,0);break;
            case "axe":     Set(d,.25f,22,true,StatusKind.Bleeding,1,0,-1,2.6f,0,.6f,0,CharacterStats.Attribute.Strength,2,0);break;
            case "crusher": Set(d,.2f,26,false,StatusKind.Bleeding,1,0,7,0,2.6f,1,15,CharacterStats.Attribute.Strength,2.4f,0);break;
            case "boulder": Set(d,.5f,30,false,StatusKind.Bleeding,1,1,-1,0,.6f,1.05f,15,CharacterStats.Attribute.Strength,2,0);break;
            case "debris":  Set(d,.25f,20,false,StatusKind.Bleeding,1,1,-1,0,.5f,1.6f,105,CharacterStats.Attribute.Strength,2.2f,0);break;
            case "net":     Set(d,.25f,0,false,StatusKind.Bleeding,1,1,-1,0,.25f,1.9f,15,A,1.6f,7);break;
            case "flame":   Set(d,.25f,12,true,StatusKind.Burning,1,0,-1,5,.7f,1.1f,0,CharacterStats.Attribute.Strength,1.8f,0);break;
            case "gas":     Set(d,.25f,4,true,StatusKind.Poisoned,1.2f,2,20,0,.4f,3,15,A,1.6f,0);break;
            case "charge":  Set(d,.2f,30,true,StatusKind.Burning,.6f,1,-1,0,2.2f,3.6f,15,A,1.2f,0);break;
            case "jaws":    Set(d,.3f,16,true,StatusKind.Bleeding,1,1,-1,0,0,.42f,10,CharacterStats.Attribute.Strength,1.8f,8);break;
            case "chest":   Set(d,.5f,10,true,StatusKind.Poisoned,1,1,-1,0,0,.6f,0,A,1.6f,0);break;
            case "reliquary":Set(d,.5f,12,true,StatusKind.Cursed,1,1,-1,0,0,.6f,0,CharacterStats.Attribute.Faith,2.2f,0);break;
            case "glyph":   Set(d,.25f,18,true,StatusKind.Frostbite,1,3,25,0,.55f,1.8f,0,CharacterStats.Attribute.Intelligence,3,0);break;
            case "bridge":  Set(d,.35f,0,false,StatusKind.Bleeding,1,1,-1,0,.5f,1,110,CharacterStats.Attribute.Strength,2,0);break;
            // Exotic (51D.4): grows back on its own (no charges spent), hushes rather than wounds.
            case "hushcap": Set(d,.35f,3,true,StatusKind.Silenced,1,0,30,0,.5f,1f,4,A,2.4f,0);break;
            // The Drowned Cathedral's own. floodgate: set again by the tide, not by a clock. tollwire: held is how long its room stays
            // under water. undertow: held is how long it pulls, threshold what must lie on it to stop it. censer: never runs down.
            case "floodgate":Set(d,.3f,14,true,StatusKind.Wet,1,0,-1,0,.9f,1.3f,15,CharacterStats.Attribute.Strength,2.2f,0);break;
            case "tollwire":Set(d,.3f,0,false,StatusKind.Wet,1,1,-1,0,0,1.6f,0,A,1.7f,26);break;
            case "undertow":Set(d,.3f,5,true,StatusKind.Wet,1,0,9,0,.45f,2.6f,12,CharacterStats.Attribute.Strength,2.6f,3.4f);break;
            case "censer":  Set(d,.25f,16,false,StatusKind.Silenced,.6f,0,-1,0,0,1.2f,0,CharacterStats.Attribute.Strength,1.8f,0);break;
            case "shatterglass":Set(d,.3f,22,true,StatusKind.Bleeding,1,1,-1,0,.25f,4.2f,0,A,2,0);break;
            default:        Set(d,.25f,12,false,StatusKind.Bleeding,1,1,-1,0,.3f,1.2f,20,A,1.5f,0);break;
        }
    }
    static void Set(TrapVariantData d,float chance,int damage,bool applies,StatusKind status,float scale,int charges,float rearm,float cycle,float delay,float radius,float threshold,CharacterStats.Attribute skill,float hold,float held)
    {
        d.chance=chance;d.damage=damage;d.applies=applies;d.status=status;d.statusScale=scale;d.charges=charges;d.rearm=rearm;d.cycle=cycle;
        d.delay=delay;d.radius=radius;d.threshold=threshold;d.skill=skill;d.hold=hold;d.holdSeconds=held;
    }
}
