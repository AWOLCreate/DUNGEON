using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A Thief's notoriety and talents, kept with the character (beside CharacterSkills' own record).
// Deeds earn notoriety: every Per points is a talent point, spent in three branches of three ranks.
public static class ThiefLedger
{
    public const int Per=10, Ranks=3;
    public static readonly (string id,string branch,string name,string text)[] Talents={
        ("shadow","Shadow","Deeper Shade","Hidden, eyes reach you from a further 8% less far per rank."),
        ("evasion","Shadow","Slippery","Another 5% of blows only graze, per rank."),
        ("blade","Blade","Keen Edge","Critical hits 3% more likely, per rank."),
        ("venom","Blade","Venom","Poisoned Blade lasts longer and stings harder, per rank."),
        ("fingers","Larceny","Light Fingers","Pockets give a third more, and picks are a little easier, per rank."),
        ("fence","Larceny","Fence's Friend","Valuables sell for 5% more at the guild, per rank.")};
    public static readonly Dictionary<string,int> Worth=new(){{"backstab",2},{"critical",1},{"pick",3},{"lock",3},{"trap",1},{"kill",1}};
    [System.Serializable] sealed class Record {public int notoriety;public List<string> ranks=new();}
    static Record record;static string loaded;
    static string Key=>CharacterSkills.StorageKey+".Thief";
    static Record Data
    {
        get
        {
            if(record!=null && loaded==Key)return record;
            loaded=Key;
            var json=PlayerPrefs.GetString(Key,"");
            record=string.IsNullOrEmpty(json)?new Record():JsonUtility.FromJson<Record>(json)??new Record();
            record.ranks??=new();
            record.ranks.RemoveAll(r=>!Talents.Any(t=>t.id==r));
            return record;
        }
    }
    static void Save(){PlayerPrefs.SetString(Key,JsonUtility.ToJson(Data));PlayerPrefs.Save();Changed?.Invoke();}
    public static event System.Action Changed;
    public static void Reset(){PlayerPrefs.DeleteKey(Key);record=null;}
    public static int Notoriety=>Data.notoriety;
    public static int Earned=>Data.notoriety/Per;
    public static int Spent=>Data.ranks.Count;
    public static int Unspent=>Mathf.Max(0,Earned-Spent);
    public static int Talent(string id)=>ThiefArts.Active?Data.ranks.Count(r=>r==id):0;
    public static void Deed(string what)
    {
        if(!ThiefArts.Active || string.IsNullOrEmpty(what) || !Worth.TryGetValue(what,out int n))return;
        Data.notoriety+=n;Save();
    }
    public static bool Spend(string id,out string message)
    {
        var t=Talents.FirstOrDefault(x=>x.id==id);
        if(t.id==null){message="No such talent.";return false;}
        if(!ThiefArts.Active){message="Only a Thief learns these.";return false;}
        if(Unspent<=0){message="No talent points: earn notoriety with backstabs, picked pockets and locks.";return false;}
        if(Data.ranks.Count(r=>r==id)>=Ranks){message=t.name+" is already at its last rank.";return false;}
        Data.ranks.Add(id);Save();
        message=t.name+" rank "+Data.ranks.Count(r=>r==id)+".";
        return true;
    }
}
