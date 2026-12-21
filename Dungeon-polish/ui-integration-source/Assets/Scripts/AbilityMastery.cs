using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 21: ability mastery and specialization. Each learned ability grows from level 1 to 5 through legitimate
// use only: damage dealt to a real creature (never a camp sparring partner or a dummy, at most a few times on one creature),
// health actually restored to someone who was missing it, damage a ward actually prevented, and utility used in a room of
// the dungeon not used in before. At level 3 the player picks one specialization from a mutually exclusive group; levels
// 4 and 5 trim the cost a little and mark the ability as mastered. Growth is specialization, not raw power.
public static class AbilityMastery
{
    // Points needed for levels 2 to 5. Configurable.
    public static int[] Needs={15,40,80,140};
    public const int SpecializeAt=3;
    // Phase X 24: the camp's arcane laboratory halves the price.
    public static int BaseRespecPrice=40;
    public static int RespecPrice=>CampWorks.Respec(BaseRespecPrice);

    public enum Kind{Damage,Healing,Defence,Utility}
    public static Kind KindOf(AbilityDefinition a)=>
        a.Heals || a.id=="consecration" || a.id=="resurrection" || a.id=="purification"?Kind.Healing:
        a.id=="iron_guard" || a.id=="divine_barrier"?Kind.Defence:
        a.amount>0 && !a.Heals?Kind.Damage:Kind.Utility;

    public sealed class Spec{public string id,name,text;public float cost=1,damage=1,posture=1,heal=1,cooldown=1;}
    static readonly Spec[] DamageSpecs=
    {
        new Spec{id="efficient",name="Efficient",text="Costs a quarter less.",cost=.75f},
        new Spec{id="concussive",name="Concussive",text="Half again the posture pressure, a tenth less damage.",posture=1.5f,damage=.9f},
        new Spec{id="empowered",name="Empowered",text="A fifth more damage, but a quarter dearer and slower to return.",damage=1.2f,cost=1.25f,cooldown=1.15f},
    };
    static readonly Spec[] HealingSpecs=
    {
        new Spec{id="efficient",name="Efficient",text="Costs a quarter less.",cost=.75f},
        new Spec{id="generous",name="Generous",text="A quarter more healing, a fifth dearer.",heal=1.25f,cost=1.2f},
    };
    static readonly Spec[] OtherSpecs=
    {
        new Spec{id="efficient",name="Efficient",text="Costs a quarter less.",cost=.75f},
        new Spec{id="quick",name="Quick",text="Ready again a quarter sooner.",cooldown=.75f},
    };
    public static Spec[] Options(AbilityDefinition a)=>KindOf(a) switch{Kind.Damage=>DamageSpecs,Kind.Healing=>HealingSpecs,_=>OtherSpecs};

    static string Key(string id,string what)=>CharacterSkills.StorageKey+".Mastery."+id+"."+what;
    public static float Points(string id)=>PlayerPrefs.GetFloat(Key(id,"points"),0);
    public static int Level(string id){float p=Points(id);int l=1;foreach(int n in Needs)if(p>=n)l++;return l;}
    public static float Progress(string id){int l=Level(id);if(l>=5)return 1;float lo=l==1?0:Needs[l-2],hi=Needs[l-1];return Mathf.InverseLerp(lo,hi,Points(id));}
    public static Spec Chosen(AbilityDefinition a){var s=PlayerPrefs.GetString(Key(a.id,"spec"),"");return Options(a).FirstOrDefault(o=>o.id==s);}
    public static bool Mastered(string id)=>Level(id)>=5;
    public static event System.Action<string,int> LevelRaised;

    // What the ability does now.
    static float Trim(AbilityDefinition a){int l=Level(a.id);return l>=5?.9f:l>=4?.95f:1;}
    public static float Cost(AbilityDefinition a)=>a.cost*(Chosen(a)?.cost??1)*Trim(a);
    public static float Cooldown(AbilityDefinition a)=>a.cooldown*(Chosen(a)?.cooldown??1);
    public static float Damage(AbilityDefinition a)=>Chosen(a)?.damage??1;
    public static float Posture(AbilityDefinition a)=>Chosen(a)?.posture??1;
    public static float Heal(AbilityDefinition a)=>Chosen(a)?.heal??1;

    public static bool Specialize(AbilityDefinition a,string spec,out string message)
    {
        if(!CharacterSkills.Knows(a.id)){message="Not learned.";return false;}
        if(Level(a.id)<SpecializeAt){message=$"Needs mastery {SpecializeAt}.";return false;}
        if(Chosen(a)!=null){message="Already specialized: change it at the guild.";return false;}
        var o=Options(a).FirstOrDefault(x=>x.id==spec);
        if(o==null){message="No such specialization.";return false;}
        PlayerPrefs.SetString(Key(a.id,"spec"),o.id);PlayerPrefs.Save();
        message=$"{a.displayName}: {o.name}.";return true;
    }
    public static bool Respecialize(AbilityDefinition a,Inventory bag,out string message)
    {
        if(Chosen(a)==null){message="Nothing to change.";return false;}
        if(!bag || !bag.SpendGold(RespecPrice)){message=$"Needs {RespecPrice} gold.";return false;}
        PlayerPrefs.DeleteKey(Key(a.id,"spec"));PlayerPrefs.Save();
        message=$"{a.displayName} may be specialized afresh.";return true;
    }
    public static void Forget(string id){PlayerPrefs.DeleteKey(Key(id,"points"));PlayerPrefs.DeleteKey(Key(id,"spec"));}

    // Only the local player's own casts and wards count.
    public static bool Mine(Component c){var me=DungeonParty.Local<PlayerAttack>();return c && me && c.transform.root==me.transform.root;}
    // --- Earning -------------------------------------------------------------------------------------------------------
    static readonly Dictionary<string,int> perTarget=new();
    static readonly HashSet<string> rooms=new();
    public static int Refused {get;private set;}
    // Health given back to the wounded and harm kept off by wards, all told (the expedition recap reads these).
    public static int HealedTotal {get;private set;}
    public static int WardedTotal {get;private set;}
    static bool Practice=>CampHub.Sparring;
    static void Earn(AbilityDefinition a,float points)
    {
        if(a==null || points<=0 || !CharacterSkills.Knows(a.id))return;
        int before=Level(a.id);
        PlayerPrefs.SetFloat(Key(a.id,"points"),Points(a.id)+points);
        int after=Level(a.id);
        if(after>before)
        {
            LevelRaised?.Invoke(a.id,after);
            DayClock.Warn($"{a.displayName}: mastery {after}"+(after==SpecializeAt?". A specialization may be chosen in Skills & Magic.":after==5?". Mastered.":"."));
        }
    }
    // A blow from the ability that hurt a living creature in earnest.
    public static void Struck(AbilityDefinition a,MonsterBrain m,int amount)
    {
        if(a==null || !m || amount<=0 || Practice || !CharacterSkills.Knows(a.id)){Refused++;return;}
        string k=a.id+":"+m.GetInstanceID();
        perTarget.TryGetValue(k,out int n);
        if(n>=3){Refused++;return;}
        perTarget[k]=n+1;
        Earn(a,1);
    }
    // Health actually given back: nothing for healing someone already whole.
    public static void Restored(AbilityDefinition a,int missingRestored)
    {
        if(missingRestored<=0 || Practice){Refused++;return;}
        HealedTotal+=missingRestored;
        Earn(a,Mathf.Min(3,missingRestored/10f));
    }
    // Damage a ward actually kept off.
    public static void Prevented(string id,int amount)
    {
        if(amount<=0 || Practice){Refused++;return;}
        WardedTotal+=amount;
        Earn(AbilityLibrary.Get(id),Mathf.Min(3,amount/8f));
    }
    // Utility counts once for each room of a dungeon it is used in.
    // Raised for every ability the local player releases (boss variants listen for purifying magic).
    public static event System.Action<AbilityDefinition,Vector3> Cast;
    public static void Used(AbilityDefinition a,Vector3 at)
    {
        Cast?.Invoke(a,at);
        if(KindOf(a)!=Kind.Utility)return;
        var w=KistaWorld.Live;
        if(!w || !w.Indoors(at) || Practice){Refused++;return;}
        int best=-1;float near=float.MaxValue;var all=w.Rooms;
        for(int i=0;i<all.Length;i++){float d=(all[i].position-at).sqrMagnitude;if(d<near){near=d;best=i;}}
        if(best<0 || !rooms.Add(w.plan.expedition+":"+a.id+":"+best)){Refused++;return;}
        Earn(a,2);
    }
    public static void ResetSession(){perTarget.Clear();rooms.Clear();Refused=0;}
}
