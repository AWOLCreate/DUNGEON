using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Phase X milestone 18 (sections 73-78): the guild's contract board. Contracts are drawn up for the current campaign from
// the destinations a player may travel to, the creatures and goods found there, and the player's guild rank. They are
// accepted at a board in the guild hall, tracked from what really happens on an expedition, and paid at the board.
// Contracts pay beside the quota; they never stand in for it.
public enum ContractKind{Hunting,EliteHunting,ResourceCollection,Exploration,ArtifactRecovery,Rescue,BossContract,Investigation,Mastery,Survival}

[Serializable]
public sealed class Contract
{
    public string id,title,description,destination,target,targetTitle,reward;
    public ContractKind kind;
    public int needed=1,progress,difficulty=1,gold,reputation;
    public GuildRank rank;
    public int issued,expires;
    // A party contract is shared by whoever has joined it; a personal one counts only its owner's deeds.
    public bool party;
    public string owner="";
    public bool complete,paid;
    // Each thing counted once: a creature, a stone, a delivered item.
    public List<string> counted=new();
    public List<string> members=new();
    public List<int> joinedAt=new();
    public string Objective=>kind switch
    {
        ContractKind.Hunting=>$"Defeat {needed} {targetTitle}",
        ContractKind.EliteHunting=>$"Defeat {needed} rare {targetTitle}",
        ContractKind.ResourceCollection=>$"Bring {needed} {targetTitle} back to the guild",
        ContractKind.Exploration=>$"Uncover {needed} hidden cache{(needed>1?"s":"")}",
        ContractKind.ArtifactRecovery=>$"Recover {targetTitle} and hand it in at the guild",
        ContractKind.Rescue=>$"Find the lost supplies ({targetTitle})",
        ContractKind.BossContract=>$"Fell the {targetTitle}",
        ContractKind.Investigation=>"Find the source of a hidden disturbance",
        ContractKind.Mastery=>$"Break the guard of {needed} creatures",
        ContractKind.Survival=>"Return to the guild from an expedition without falling",
        _=>""
    };
    public string Category=>kind switch{ContractKind.EliteHunting=>"Elite Hunting",ContractKind.ResourceCollection=>"Resource Collection",ContractKind.ArtifactRecovery=>"Artifact Recovery",ContractKind.BossContract=>"Boss Contract",_=>kind.ToString()};
    public string State=>paid?"Paid":complete?"Complete: hand in at the board":progress>0?$"{progress} of {needed}":"Not started";
}

[Serializable]
public sealed class ContractRules
{
    public static ContractRules Live=new();
    public int offers=5,maxTaken=3,lastFor=1;
    // Gold and reputation for a contract of difficulty 1; both grow with difficulty.
    public int goldBase=30,goldStep=25,reputationBase=6,reputationStep=3;
    // A member who joins a party contract once it is this far along shares no reward.
    [Range(0,1)] public float lateJoin=.5f;
}

public static class GuildContracts
{
    [Serializable] sealed class Book{public List<Contract> offers=new(),taken=new();public List<string> done=new();public int cycle=-1,serial;}
    public const string IntroHollowdeep="intro.hollowdeep";
    public static string StorageKey="Dungeon.Contracts";
    static Book book;
    static Book Data{get{if(book!=null)return book;var json=PlayerPrefs.GetString(StorageKey,"");book=string.IsNullOrEmpty(json)?new Book():JsonUtility.FromJson<Book>(json)??new Book();return book;}}
    static void Save(){PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(Data));PlayerPrefs.Save();}
    public static IReadOnlyList<Contract> Offers=>Data.offers;
    public static IReadOnlyList<Contract> Taken=>Data.taken;
    public static bool Done(string id)=>Data.done.Contains(id);
    public static int Completed=>Data.done.Count;
    public static event Action<Contract> Progressed,Paid;
    public static string Me=>"local";
    public static void Forget(){PlayerPrefs.DeleteKey(StorageKey);book=null;}
    // Reload from what is stored, as a new session would.
    public static void Reload(){book=null;}

    public static int Campaign=>RunManager.Instance?RunManager.Instance.cycleNumber:1;
    // Draws up a fresh set of offers when the campaign has moved on; taken contracts outlive their campaign by lastFor more.
    public static void Refresh(bool force=false)
    {
        int now=Campaign;
        if(!force && Data.cycle==now && Data.offers.Count>0)return;
        Data.taken.RemoveAll(c=>!c.complete && c.expires<now);
        Data.cycle=now;
        Data.offers=Draw(now,new System.Random(now*7919+Data.serial*31+Data.done.Count));
        Save();
    }

    // --- Drawing up contracts ---------------------------------------------------------------------------------------
    static readonly ContractKind[] General={ContractKind.Mastery,ContractKind.Survival};
    public static bool Allowed(DestinationDefinition d,ContractKind k)=>d.contracts==null || d.contracts.Length==0 || General.Contains(k) || d.contracts.Any(s=>s.Replace(" ","")==k.ToString() || s=="Boss Contract" && k==ContractKind.BossContract || s=="Elite Hunting" && k==ContractKind.EliteHunting || s=="Resource Collection" && k==ContractKind.ResourceCollection || s=="Artifact Recovery" && k==ContractKind.ArtifactRecovery);
    // Places a contract may send a player: charted, open to this player, or opened by an introduction contract.
    public static List<DestinationDefinition> Reachable()=>DestinationDefinition.Charted().Where(d=>d.Available(out _)).ToList();
    public static List<Contract> Draw(int cycle,System.Random rng)
    {
        var all=new List<Contract>();
        foreach(var d in Reachable())
            foreach(ContractKind k in Enum.GetValues(typeof(ContractKind)))
                if(Allowed(d,k) && Make(d,k,rng,cycle) is Contract c)all.Add(c);
        // An introduction that opens the mines to a guild member not yet ranked for them.
        var mines=DestinationDefinition.Charted().FirstOrDefault(d=>d.unlockContract==IntroHollowdeep);
        var home=Reachable().FirstOrDefault();
        if(mines && home && !Done(IntroHollowdeep) && GuildStanding.Current<mines.requiredRank && !Data.taken.Any(t=>t.id==IntroHollowdeep))
        {
            var intro=Make(home,ContractKind.Hunting,rng,cycle,true);
            if(intro!=null){intro.id=IntroHollowdeep;intro.title="Letter to the Hollowdeep";intro.description=$"The mine-wardens want proof of steel before they open their lifts. {intro.Objective} in {home.title}; the Hollowdeep opens to you whatever your rank.";all.Insert(0,intro);}
        }
        var picked=new List<Contract>();
        if(all.Count>0 && all[0].id==IntroHollowdeep){picked.Add(all[0]);all.RemoveAt(0);}
        // One of each kind first, so the board offers a choice of work rather than five hunts.
        foreach(var g in all.GroupBy(c=>c.kind).OrderBy(_=>rng.Next()))
        {
            if(picked.Count>=ContractRules.Live.offers)break;
            var list=g.ToList();picked.Add(list[rng.Next(list.Count)]);
        }
        foreach(var c in picked.Where(c=>c.id!=IntroHollowdeep))c.id=$"c{cycle}.{++Data.serial}";
        return picked;
    }
    static Contract Make(DestinationDefinition d,ContractKind k,System.Random rng,int cycle,bool intro=false)
    {
        var b=d.biome;
        int diff=Mathf.Clamp(d.difficultyMin+rng.Next(0,d.difficultyMax-d.difficultyMin+1),1,10);
        var c=new Contract{kind=k,destination=d.id,difficulty=diff,rank=d.requiredRank,issued=cycle,expires=cycle+ContractRules.Live.lastFor,party=true,owner=Me};
        var foes=b.residents.Where(m=>m && m.tribe!=Tribe.Mimic && m.tribe is not (Tribe.Colossus or Tribe.SeaBishop)).Distinct().ToList();
        switch(k)
        {
            case ContractKind.Hunting:
            {
                if(foes.Count==0)return null;
                var m=foes[rng.Next(foes.Count)];
                c.target=m.tribe.ToString();c.targetTitle=Plural(m.title??m.tribe.ToString());c.needed=m.tribe==Tribe.Brute?1:2+rng.Next(0,2);
                c.title=$"Cull the {c.targetTitle}";c.description=$"The {c.targetTitle} of {d.title} have been troubling the guild's crews.";
                if(c.needed==1){c.targetTitle=m.title??m.tribe.ToString();c.title=$"Bring down a {c.targetTitle}";}
                break;
            }
            case ContractKind.EliteHunting:
            {
                var rare=VariantTuning.Live.table.Where(v=>foes.Any(f=>f.tribe==v.tribe)).ToList();
                if(!VariantTuning.Live.enabled || rare.Count==0)return null;
                var tribe=rare[rng.Next(rare.Count)].tribe;
                c.target=tribe.ToString();c.targetTitle=Plural(tribe.ToString());c.needed=1;c.difficulty=Mathf.Min(10,diff+1);
                c.title=$"A rare {tribe}";c.description=$"Scouts swear one of the {c.targetTitle} below is not like the rest. Any rare kind will do.";
                c.targetTitle=tribe.ToString();
                break;
            }
            case ContractKind.ResourceCollection:
            {
                var goods=Minerals(d).Concat(b.spoils.Where(s=>s)).Distinct().ToList();
                if(goods.Count==0)return null;
                var g=goods[rng.Next(goods.Count)];
                c.target=g.name;c.targetTitle=g.displayName;c.needed=2+rng.Next(0,3);
                c.title=$"Wanted: {g.displayName}";c.description=$"The guild has a buyer for {g.displayName} from {d.title}. Bring them home and hand them in at the counter.";
                break;
            }
            case ContractKind.ArtifactRecovery:
            {
                var relic=b.spoils.Where(s=>s).OrderByDescending(s=>s.value).FirstOrDefault();
                if(!relic)return null;
                c.target=relic.name;c.targetTitle=relic.displayName;c.needed=1;
                c.title=$"Recover the {relic.displayName}";c.description=$"A collector will pay for a {relic.displayName} out of {d.title}, delivered whole at the guild.";
                break;
            }
            case ContractKind.Exploration:
                if(!(b.generation))return null;
                c.needed=1;c.title="Behind the loose stone";c.description=$"Old crews left caches walled up in {d.title}. Find one.";
                break;
            case ContractKind.BossContract:
                if(!b.boss)return null;
                c.target=b.boss.tribe.ToString();c.targetTitle=Bare(b.boss.title??b.boss.name);c.needed=1;c.difficulty=Mathf.Min(10,d.difficultyMax+1);c.rank=d.requiredRank;
                c.title=$"The {c.targetTitle}";c.description=$"The guild will pay well to see the {c.targetTitle} of {d.title} put down.";
                break;
            case ContractKind.Investigation:
            {
                var hidden=ExpeditionModifiers.All.Where(m=>!m.known && (d.modifiers==null || d.modifiers.Length==0 || d.modifiers.Contains(m.id))).ToList();
                if(hidden.Count==0)return null;
                c.needed=1;c.title="Something is wrong down there";c.description=$"Crews come back from {d.title} uneasy. Find out what is behind it: uncover a hidden condition of the expedition.";
                break;
            }
            case ContractKind.Mastery:
                c.needed=2+rng.Next(0,2);c.party=false;c.title="Proof of skill";c.description=$"The guild's masters want to see a fighter, not a brawler. In {d.title}, break the guard of creatures and see them fall.";
                break;
            case ContractKind.Survival:
                c.needed=1;c.party=false;c.title="Come home";c.description=$"Go down into {d.title} and walk back into this hall on your own feet.";
                break;
            default:return null; // Rescue: no lost supplies are placed in any expedition yet.
        }
        c.gold=ContractRules.Live.goldBase+ContractRules.Live.goldStep*(c.difficulty-1)+(k==ContractKind.BossContract?60:0);
        c.reputation=ContractRules.Live.reputationBase+ContractRules.Live.reputationStep*(c.difficulty-1);
        c.reward=k is ContractKind.BossContract or ContractKind.EliteHunting?"a Skill Shard":k is ContractKind.ArtifactRecovery or ContractKind.Exploration?"a Healing Draught":"";
        if(!string.IsNullOrEmpty(c.reward) && !RewardItem(c))c.reward="";
        if(intro){c.gold/=2;c.reward="";}
        return c;
    }
    static string Bare(string s)=>s!=null && s.StartsWith("The ")?s[4..]:s;
    static string Plural(string s)=>string.IsNullOrEmpty(s)?s:s.EndsWith("s")?s:s.EndsWith("y")?s[..^1]+"ies":s+"s";
    static IEnumerable<ItemDefinition> Minerals(DestinationDefinition d)
    {
        if(d.id!="hollowdeep")yield break;
        foreach(var m in Resources.LoadAll<MineralDefinition>(""))if(m && m.item)yield return m.item;
    }
    static ItemDefinition RewardItem(Contract c)
    {
        if(c.reward=="a Skill Shard")return SkillShards.All.FirstOrDefault();
        return Resources.LoadAll<ItemDefinition>("Loadout").Where(d=>d.category==ItemKind.Consumable).OrderBy(d=>d.value).FirstOrDefault();
    }

    // --- Taking and handing in ---------------------------------------------------------------------------------------
    public static bool Accept(string id,out string message,string who=null)
    {
        who??=Me;message="";
        Refresh();
        var c=Data.offers.FirstOrDefault(o=>o.id==id);
        if(c==null){message="That contract is no longer offered.";return false;}
        if(Data.taken.Count(t=>!t.paid)>=ContractRules.Live.maxTaken){message=$"You already hold {ContractRules.Live.maxTaken} contracts.";return false;}
        Data.offers.Remove(c);
        c.owner=who;c.members.Clear();c.joinedAt.Clear();c.members.Add(who);c.joinedAt.Add(0);
        Data.taken.Add(c);Save();
        message=$"Accepted: {c.title}.";
        return true;
    }
    public static bool Abandon(string id,out string message)
    {
        var c=Data.taken.FirstOrDefault(t=>t.id==id);
        message=c==null?"Not held.":$"Abandoned: {c.title}.";
        if(c==null || c.paid)return false;
        Data.taken.Remove(c);Save();return true;
    }
    // A companion joining a party contract; progress at the moment of joining decides whether they share the reward.
    public static bool Join(string id,string who)
    {
        var c=Data.taken.FirstOrDefault(t=>t.id==id);
        if(c==null || !c.party || c.members.Contains(who))return false;
        c.members.Add(who);c.joinedAt.Add(c.progress);Save();return true;
    }
    public static bool Shares(Contract c,string who)
    {
        int i=c.members.IndexOf(who);
        return i>=0 && (i==0 || c.joinedAt[i]<c.needed*ContractRules.Live.lateJoin);
    }
    // Pays every finished contract this player shares in. Only at the guild.
    public static int HandIn(Inventory bag,out string message,string who=null)
    {
        who??=Me;message="";
        if(!bag){message="No pack.";return 0;}
        int paid=0;var parts=new List<string>();
        foreach(var c in Data.taken.Where(t=>t.complete && !t.paid).ToList())
        {
            if(!Shares(c,who)){parts.Add($"{c.title}: joined too late to share in it");continue;}
            // Phase X 160: the payment is a transaction of its own, so a stale or reloaded copy of a finished contract
            // can never be paid twice. The board is saved before the gold changes hands.
            c.paid=true;
            if(!GuildStanding.Transaction("contract-paid:"+c.id+":"+who)){Data.taken.Remove(c);if(!Data.done.Contains(c.id))Data.done.Add(c.id);Save();parts.Add($"{c.title}: already paid");continue;}
            Save();
            paid++;
            bag.AddGold(c.gold);
            GuildStanding.Award("contract:"+c.id,c.reputation,"Contract: "+c.title);
            string extra="";
            if(!string.IsNullOrEmpty(c.reward) && RewardItem(c) is ItemDefinition item)
            {
                var given=c.reward=="a Skill Shard"?SkillShards.Pick(new System.Random(c.id.GetHashCode())):item;
                if(given && bag.AddItem(given.Create()))extra=", "+given.displayName;
            }
            if(!Data.done.Contains(c.id))Data.done.Add(c.id);
            Data.taken.Remove(c);
            parts.Add($"{c.title}: {c.gold} gold, {c.reputation} reputation{extra}");
            Paid?.Invoke(c);
        }
        Save();
        message=paid==0 && parts.Count==0?"Nothing finished to hand in.":string.Join(". ",parts)+".";
        if(paid>0)AudioCuePlayer.UI("Confirm");
        return paid;
    }

    // --- What counts --------------------------------------------------------------------------------------------------
    // One thing that happened, said once per thing (key). Only real expeditions call this.
    public static int Record(ContractKind kind,string destination,string target,string key,string who=null)
    {
        who??=Me;int moved=0;
        foreach(var c in Data.taken)
        {
            if(c.kind!=kind || c.complete || c.paid)continue;
            if(!string.IsNullOrEmpty(c.destination) && c.destination!=destination)continue;
            if(!string.IsNullOrEmpty(c.target) && c.target!=target)continue;
            if(!c.party && c.owner!=who || c.party && !c.members.Contains(who))continue;
            if(c.counted.Contains(key))continue;
            c.counted.Add(key);c.progress++;moved++;
            if(c.progress>=c.needed){c.complete=true;DayClock.Warn($"Contract complete: {c.title}. Hand it in at the guild's board.");AudioCuePlayer.UI("Rest",.5f);}
            Progressed?.Invoke(c);
        }
        if(moved>0)Save();
        return moved;
    }
}

// Follows the expedition being played and turns what really happened into contract progress.
public sealed class ContractTracker : MonoBehaviour
{
    public static ContractTracker Live {get;private set;}
    // Creatures the player has struck this expedition. A death counts only for these.
    readonly Dictionary<Health,MonsterBrain> struck=new();
    readonly Dictionary<MonsterBrain,int> breaks=new();
    CombatController watched;Health life;
    string expedition,destination;bool fell,away;
    float nextLook;
    public bool show=true;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        DestinationDefinition.ContractDone=GuildContracts.Done;
        if(Live)return;
        var go=new GameObject("Guild Contracts");DontDestroyOnLoad(go);Live=go.AddComponent<ContractTracker>();
        SceneManager.sceneLoaded+=(s,_)=>Live.Arrived(s);
        SellZone.Delivered+=Live.Delivered;
        Live.Arrived(SceneManager.GetActiveScene());
    }
    void Arrived(Scene s)
    {
        if(s.name!="GuildScene")return;
        ContractBoard.Ensure();
        Debug.Log($"Contracts: back at the guild (away {away}, fell {fell}, from {destination}, expedition {expedition})");
        // Home on one's own feet from a real expedition; counted before the board moves on to a new campaign.
        if(away && !fell)GuildContracts.Record(ContractKind.Survival,destination,"",expedition);
        away=false;fell=false;expedition=null;
        Forget();
        GuildContracts.Refresh();
    }
    void Forget(){foreach(var h in struck.Keys.ToList())if(h)h.Died-=Killed;struck.Clear();breaks.Clear();}
    void Hit(Health h,int amount)
    {
        if(!h || struck.ContainsKey(h) || !h.TryGetComponent<MonsterBrain>(out var b) || CampHub.Sparring)return;
        struck[h]=b;
        h.Died+=Killed;
        if(h.IsDead)Killed();
    }
    // A creature the player struck has died: look at once, before it is cleared away.
    void Killed(){if(KistaWorld.Live && KistaWorld.Live.plan!=null && !string.IsNullOrEmpty(KistaWorld.Live.plan.expedition))Look(KistaWorld.Live);}
    void Fell(){if(away)fell=true;}
    void Delivered(LootItem loot)
    {
        var data=loot?loot.GetData():null;
        if(data==null || !data.definition)return;
        string key="delivered:"+loot.GetInstanceID();
        string from=destination??DestinationDefinition.Active.id;
        GuildContracts.Record(ContractKind.ResourceCollection,from,data.definition.name,key);
        GuildContracts.Record(ContractKind.ArtifactRecovery,from,data.definition.name,key);
    }
    void Update()
    {
        if(Time.unscaledTime<nextLook)return;
        nextLook=Time.unscaledTime+.25f;
        var w=KistaWorld.Live;
        if(!w || w.plan==null || string.IsNullOrEmpty(w.plan.expedition) || CampHub.Current)return;
        var me=DungeonParty.Local<PlayerAttack>();
        if(!me)return;
        var c=me.GetComponent<CombatController>();
        if(c!=watched){if(watched)watched.Hit-=Hit;watched=c;if(c)c.Hit+=Hit;Forget();}
        var h=me.GetComponent<Health>();
        if(h!=life){if(life)life.Died-=Fell;life=h;if(h)h.Died+=Fell;}
        if(expedition!=w.plan.expedition){Forget();expedition=w.plan.expedition;destination=w.plan.destination;fell=h && h.IsDead;}
        away=true;
        Look(w);
    }
    // Everything that may have happened since the last look.
    public void Look(KistaWorld w)
    {
        string exp=w.plan.expedition,dest=w.plan.destination;
        foreach(var (h,b) in struck.ToList())
        {
            if(!h || !b || !b.data)continue;
            int now=b.posture!=null?b.posture.Breaks:0;
            breaks.TryGetValue(b,out int was);
            for(int i=was;i<now;i++)GuildContracts.Record(ContractKind.Mastery,dest,"",$"break:{exp}:{b.GetInstanceID()}:{i}");
            breaks[b]=now;
            if(!h.IsDead)continue;
            string key=$"kill:{exp}:{b.GetInstanceID()}";
            GuildContracts.Record(ContractKind.Hunting,dest,b.data.tribe.ToString(),key);
            if(b.GetComponent<CreatureVariant>())GuildContracts.Record(ContractKind.EliteHunting,dest,b.data.tribe.ToString(),key);
        }
        if(w.plan.defeated)
        {
            // The place one is in. Looking for it among all of them reads every place and every creature there is, which held the game
            // still for a second or more just as the boss fell.
            var here=DestinationDefinition.Active;if(!here || here.id!=dest)here=DestinationDefinition.All().FirstOrDefault(d=>d.id==dest);
            var boss=here?here.biome?.boss:null;
            GuildContracts.Record(ContractKind.BossContract,dest,boss?boss.tribe.ToString():"","boss:"+exp);
        }
        foreach(var s in Interactable.All.OfType<SecretCache>())
            if(s && s.Found)GuildContracts.Record(ContractKind.Exploration,dest,"",$"cache:{exp}:{Vector3Int.RoundToInt(s.transform.position*2)}");
        foreach(var m in ExpeditionModifiers.Active)
            if(!m.known && ExpeditionModifiers.Discovered(m.id))GuildContracts.Record(ContractKind.Investigation,dest,"",$"found:{exp}:{m.id}");
    }
    // The contracts held, small in a corner, while away from the guild.
    void OnGUI()
    {
        if(!show || GuildContracts.Taken.Count==0 || SceneManager.GetActiveScene().name=="GuildScene" || !KistaWorld.Live)return;
        var style=new GUIStyle(GUI.skin.label){fontSize=13,alignment=TextAnchor.UpperRight};
        float y=Screen.height*.32f;
        GUI.Label(new Rect(Screen.width-340,y,320,20),"Contracts",new GUIStyle(style){fontStyle=FontStyle.Bold});y+=18;
        foreach(var c in GuildContracts.Taken){GUI.Label(new Rect(Screen.width-340,y,320,20),$"{c.title}   {(c.complete?"done":c.progress+"/"+c.needed)}",style);y+=17;}
    }
}

// The board in the guild hall. Hold E to read it.
public sealed class ContractBoard : Interactable
{
    public const string Title="Contract Board";
    public override string Verb(PlayerAttack who)=>"Read the contract board";
    protected override void Act(PlayerAttack who)
    {
        if(!who)return;
        if(!who.TryGetComponent<ContractPanel>(out var panel))panel=who.gameObject.AddComponent<ContractPanel>();
        panel.Open();
    }
    public static ContractBoard Ensure()
    {
        if(SceneManager.GetActiveScene().name!="GuildScene")return null;
        var found=Object.FindAnyObjectByType<ContractBoard>();
        if(found)return found;
        var sell=Object.FindAnyObjectByType<SellZone>();
        var anchor=sell?sell.transform.position:new Vector3(-.5f,0,4.5f);anchor.y=0;
        var root=new GameObject(Title,typeof(BoxCollider));
        root.transform.SetPositionAndRotation(anchor+new Vector3(3.6f,0,3.4f),Quaternion.identity);
        var box=root.GetComponent<BoxCollider>();box.size=new Vector3(1.7f,2f,.3f);box.center=new Vector3(0,1.1f,0);
        var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
        void Part(string name,Vector3 at,Vector3 size,Color tint,float tilt=0)
        {
            var p=GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name=name;ColliderStrip.Strip(p);
            p.transform.SetParent(root.transform,false);p.transform.localPosition=at;p.transform.localScale=size;p.transform.localRotation=Quaternion.Euler(0,0,tilt);
            p.GetComponent<Renderer>().sharedMaterial=new Material(shader){color=tint};
        }
        var wood=new Color(.3f,.2f,.12f);var cork=new Color(.5f,.36f,.22f);var paper=new Color(.86f,.8f,.66f);
        Part("Post L",new Vector3(-.8f,1,0),new Vector3(.09f,2,.09f),wood);Part("Post R",new Vector3(.8f,1,0),new Vector3(.09f,2,.09f),wood);
        Part("Board",new Vector3(0,1.3f,0),new Vector3(1.5f,1,.05f),cork);Part("Roof",new Vector3(0,1.9f,0),new Vector3(1.8f,.08f,.3f),wood);
        for(int i=0;i<5;i++)Part("Notice "+i,new Vector3(-.55f+i*.27f,1.3f+(i%2==0?.18f:-.16f),-.035f),new Vector3(.2f,.27f,.01f),paper,(i-2)*3);
        var label=new GameObject("Header").AddComponent<TextMesh>();
        label.transform.SetParent(root.transform,false);label.transform.localPosition=new Vector3(0,2.15f,0);
        label.text=Title;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
        label.fontSize=40;label.characterSize=.05f;label.color=new Color(.95f,.9f,.8f);label.fontStyle=FontStyle.Bold;
        var board=root.AddComponent<ContractBoard>();board.title=Title;board.range=3.4f;board.holdSeconds=.25f;
        return board;
    }
}

public sealed class ContractPanel : MonoBehaviour
{
    bool open,savedVisible;CursorLockMode savedLock;
    CombatController combat;Inventory bag;string notice="";Vector2 scroll;
    public bool IsOpen=>open;
    void Awake(){combat=GetComponent<CombatController>();bag=GetComponent<Inventory>();}
    void OnDisable()=>Close();
    public bool Open()
    {
        if(open)return true;
        if(!combat || combat.MenuOpen || !combat.TryOpenMenu())return false;
        GuildContracts.Refresh();
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        open=true;combat.MenuOpen=true;notice="";
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        AudioCuePlayer.UI("PackOpen");
        return true;
    }
    public void Close()
    {
        if(!open)return;
        open=false;if(combat)combat.MenuOpen=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        AudioCuePlayer.UI("PackClose");
    }
    void Update(){if(open && (GameKeys.Down(KeyCode.Escape) || SceneManager.GetActiveScene().name!="GuildScene"))Close();}
    static string Where(string id)=>DestinationDefinition.All().FirstOrDefault(d=>d.id==id)?.title??id;
    void Card(Contract c,bool offered)
    {
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label($"<b>{c.title}</b>   <i>{c.Category}, {(c.party?"party":"personal")}</i>");
        GUILayout.Label(c.description);
        GUILayout.Label($"{Where(c.destination)}.  {c.Objective}.  Difficulty {c.difficulty}, rank {c.rank} recommended{(GuildStanding.Current<c.rank?" (above yours)":"")}.");
        GUILayout.Label($"Reward: {c.gold} gold, {c.reputation} reputation{(string.IsNullOrEmpty(c.reward)?"":", "+c.reward)}.  {(c.expires>GuildContracts.Campaign?$"Open until the end of campaign {c.expires}":"Ends with this campaign")}.");
        GUILayout.BeginHorizontal();
        GUILayout.Label(offered?"Offered":c.State+(c.party?$".  {c.members.Count} in it":""));
        GUILayout.FlexibleSpace();
        if(offered && GUILayout.Button("Accept",GUILayout.Width(110)))GuildContracts.Accept(c.id,out notice);
        if(!offered && !c.complete && GUILayout.Button("Abandon",GUILayout.Width(110)))GuildContracts.Abandon(c.id,out notice);
        GUILayout.EndHorizontal();
        GUILayout.EndVertical();
    }
    void OnGUI()
    {
        if(!open)return;
        var r=new Rect((Screen.width-720)/2,(Screen.height-560)/2,720,560);
        using var sheet=new GuildSheet.Scale(r.width,r.height,GameSettings.Scale);
        GuildSheet.Header(r,ContractBoard.Title,$"Campaign {GuildContracts.Campaign}    Rank {GuildStanding.Current}    {GuildContracts.Completed} completed");
        GUILayout.BeginArea(new Rect(r.x+18,r.y+50,r.width-36,r.height-62));
        scroll=GUILayout.BeginScrollView(scroll);
        GUILayout.Label("<b>Held</b>");
        if(GuildContracts.Taken.Count==0)GUILayout.Label("None. Contracts pay beside the quota; they do not count toward it.");
        foreach(var c in GuildContracts.Taken.ToList())Card(c,false);
        GUILayout.Space(6);GUILayout.Label("<b>Offered this campaign</b>");
        if(GuildContracts.Offers.Count==0)GUILayout.Label("Nothing more is posted until the next campaign.");
        foreach(var c in GuildContracts.Offers.ToList())Card(c,true);
        GUILayout.EndScrollView();
        GUILayout.Label(notice);
        GUILayout.BeginHorizontal();
        GUI.enabled=GuildContracts.Taken.Any(c=>c.complete);
        if(GUILayout.Button("Hand in finished contracts"))GuildContracts.HandIn(bag,out notice);
        GUI.enabled=true;
        if(GUILayout.Button("Close   [Esc]"))Close();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }
}
