using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 19: guild reputation and ranks. Reputation comes from accomplishments, each paid once under its own id
// (a quota campaign, a boss felled on one expedition, a hidden danger uncovered, a first meeting with a creature), never from
// repeating the same act. The rank follows from the total and opens destinations through DestinationDefinition.Standing.
// Kept in PlayerPrefs alongside the character. Press J for the guild ledger.
public sealed class GuildStanding:MonoBehaviour
{
    public struct Rank{public GuildRank rank;public string title,identity;public int needs;}
    // Hollowdeep (rank D) after about four good campaigns; S is a long road.
    public static readonly Rank[] Ranks=
    {
        new Rank{rank=GuildRank.F,title="Initiate",identity="Basic adventurer",needs=0},
        new Rank{rank=GuildRank.E,title="Adventurer",identity="Established guild member",needs=40},
        new Rank{rank=GuildRank.D,title="Explorer",identity="Experienced expedition participant",needs=100},
        new Rank{rank=GuildRank.C,title="Veteran",identity="Dangerous expedition specialist",needs=220},
        new Rank{rank=GuildRank.B,title="Elite",identity="Advanced adventurer",needs=400},
        new Rank{rank=GuildRank.A,title="Champion",identity="High-risk expedition specialist",needs=650},
        new Rank{rank=GuildRank.S,title="Legend",identity="Exceptional endgame adventurer",needs=1000},
    };
    // What each accomplishment is worth.
    public const int Campaign=20,BossFelled=40,FirstOfBoss=30,DangerPerPoint=10,Uncovered=4,FirstMeeting=3,ContractDone=15;

    public static string StorageKey="Dungeon.Guild";
    public static int Reputation=>PlayerPrefs.GetInt(StorageKey+".Reputation",0);
    public static GuildRank Current=>RankFor(Reputation).rank;
    public static Rank RankFor(int rep)=>Ranks.Last(r=>rep>=r.needs);
    public static Rank? Next=>Ranks.FirstOrDefault(r=>r.needs>Reputation) is var n && n.title!=null?n:null;
    static HashSet<string> done;
    static HashSet<string> Done=>done??=new HashSet<string>((PlayerPrefs.GetString(StorageKey+".Done","")).Split('|').Where(s=>s!=""));
    public static bool Has(string id)=>Done.Contains(id);
    public static readonly List<(string what,int amount)> Recent=new();
    public static event System.Action<Rank> Promoted;
    public static string LastPromotion="";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        DestinationDefinition.Standing=()=>Current;
        if(FindAnyObjectByType<GuildStanding>())return;
        var go=new GameObject("Guild Standing");DontDestroyOnLoad(go);go.AddComponent<GuildStanding>();
    }
    // Pays an accomplishment once. False when it was already paid or is worth nothing.
    public static bool Award(string id,int amount,string what)
    {
        if(string.IsNullOrEmpty(id) || amount<=0 || Done.Contains(id))return false;
        var before=RankFor(Reputation);
        Done.Add(id);
        PlayerPrefs.SetString(StorageKey+".Done",string.Join("|",Done));
        PlayerPrefs.SetInt(StorageKey+".Reputation",Reputation+amount);
        PlayerPrefs.Save();
        Recent.Insert(0,(what,amount));if(Recent.Count>8)Recent.RemoveAt(8);
        var after=RankFor(Reputation);
        if(after.rank!=before.rank)
        {
            LastPromotion=$"Guild rank raised: {after.rank}, {after.title}";
            DayClock.Warn(LastPromotion+". "+Unlocks(after.rank));
            AudioCuePlayer.UI("Rest",.6f);
            Promoted?.Invoke(after);
        }
        return true;
    }
    // A successful quota campaign, plus the danger of the expedition's modifiers.
    public static void CampaignWon(string token)
    {
        Award("campaign:"+token,Campaign,"Quota campaign completed");
        int danger=ExpeditionModifiers.Live.reputation;
        if(danger>0)Award("danger:"+token,danger*DangerPerPoint,"Dangerous expedition: "+string.Join(", ",ExpeditionModifiers.Active.Where(m=>m.apply!=null && ExpeditionModifiers.Combine(new[]{m}).reputation>0).Select(m=>m.name)));
    }
    public static string Unlocks(GuildRank rank)
    {
        var places=Resources.LoadAll<DestinationDefinition>("World").Concat(Resources.LoadAll<DestinationDefinition>("Kista"))
            .Where(d=>d.requiredRank==rank && d.Built).Select(d=>d.title).Distinct().ToList();
        return places.Count==0?"":"Now open: "+string.Join(", ",places)+".";
    }
    public static void ResetStanding()
    {
        PlayerPrefs.DeleteKey(StorageKey+".Reputation");PlayerPrefs.DeleteKey(StorageKey+".Done");
        done=null;Recent.Clear();LastPromotion="";
    }

    bool open;
    float nextLook;
    void Update()
    {
        if(UnityEngine.InputSystem.Keyboard.current!=null && UnityEngine.InputSystem.Keyboard.current.jKey.wasPressedThisFrame)open=!open;
        if(Time.time<nextLook)return;
        nextLook=Time.time+1;
        // Bosses felled and hidden dangers uncovered on the expedition being played.
        var w=KistaWorld.Live;
        if(!w || w.plan==null)return;
        if(w.plan.defeated)
        {
            string who=w.plan.destination=="hollowdeep"?"Iron Colossus":"Sovereign";
            Award("boss:"+w.plan.expedition,BossFelled,who+" felled");
            Award("first:"+w.plan.destination,FirstOfBoss,"First to fell the "+who);
        }
        foreach(var m in ExpeditionModifiers.Active.Where(m=>!m.known && ExpeditionModifiers.Discovered(m.id)))
            Award("uncovered:"+w.plan.expedition+":"+m.id,Uncovered,m.name+" uncovered");
        var me=DungeonParty.Local<PlayerAttack>();
        if(me)foreach(var b in MonsterBrain.All)
        {
            if(!b || !b.data || (b.transform.position-me.transform.position).sqrMagnitude>14*14)continue;
            Award("met:"+b.data.name,FirstMeeting,"First sighting: "+b.data.name);
        }
    }
    void OnGUI()
    {
        if(!open)return;
        var box=new Rect(Screen.width*.5f-260,Screen.height*.5f-230,520,460);
        GUI.Box(box,GUIContent.none);GUI.Box(box,GUIContent.none);
        var head=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold};
        var body=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};
        float x=box.x+20,y=box.y+14;
        var cur=RankFor(Reputation);
        GUI.Label(new Rect(x,y,480,30),$"Guild rank {cur.rank}: {cur.title}",head);y+=32;
        GUI.Label(new Rect(x,y,480,22),$"{cur.identity}.   Reputation {Reputation}",body);y+=26;
        var next=Next;
        GUI.Label(new Rect(x,y,480,40),next==null?"The highest rank there is.":$"Next: {next.Value.rank}, {next.Value.title}, at {next.Value.needs} reputation ({next.Value.needs-Reputation} to go). {Unlocks(next.Value.rank)}",body);y+=44;
        GUI.Label(new Rect(x,y,480,22),"Recently earned",head);y+=28;
        foreach(var r in Recent.Take(5)){GUI.Label(new Rect(x,y,480,20),$"+{r.amount}   {r.what}",body);y+=20;}
        if(Recent.Count==0){GUI.Label(new Rect(x,y,480,20),"Nothing yet this session.",body);y+=20;}
        y+=8;
        GUI.Label(new Rect(x,y,480,22),"Accomplishments",head);y+=28;
        int campaigns=Done.Count(d=>d.StartsWith("campaign:")),bosses=Done.Count(d=>d.StartsWith("boss:")),found=Done.Count(d=>d.StartsWith("uncovered:")),met=Done.Count(d=>d.StartsWith("met:"));
        GUI.Label(new Rect(x,y,480,80),$"Quota campaigns won: {campaigns}\nBosses felled: {bosses}\nHidden dangers uncovered: {found}\nKinds of creature seen: {met}",body);
        GUI.Label(new Rect(x,box.yMax-26,480,20),"J to close",body);
    }
}
