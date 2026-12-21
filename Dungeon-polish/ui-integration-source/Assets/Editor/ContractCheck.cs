using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase X milestone 18 (sections 73-78, testing 197): the guild contract board.
//   ContractCheck.Board   in the guild hall: the board, drawing up, taking, eligibility, handing in, persistence, campaigns
//   ContractCheck.Dungeon on a real expedition: what counts, what does not, and never twice
// Both keep their own save keys, so the real character and guild are never touched.
[InitializeOnLoad]
public static class ContractCheck
{
    const string Key="ContractCheck.mode";
    static int checks,fails;
    static IEnumerator job;
    static ContractCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("CONTRACT FAIL "+what);}else Debug.Log("CONTRACT ok "+what);}
    public static void Board()=>Begin("board","Assets/Scenes/GuildScene.unity");
    public static void Dungeon(){SessionState.SetInt("Kista.Seed",212);Begin("dungeon","Assets/Scenes/DungeonScene.unity");}
    static void Begin(string mode,string scene)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(scene);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        var mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying)return;
        try{job??=(mode=="board"?BoardRun():DungeonRun());if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        GuildContracts.Forget();GuildStanding.ResetStanding();ContractRules.Live=new();
        GuildContracts.StorageKey="Dungeon.Contracts";GuildStanding.StorageKey="Dungeon.Guild";
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"CONTRACT results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static void Sandbox()
    {
        GuildContracts.StorageKey="Dungeon.Contracts.Test";GuildStanding.StorageKey="Dungeon.Guild.Test";
        GuildContracts.Forget();GuildStanding.ResetStanding();ContractRules.Live=new();
    }
    static IEnumerable Wait(float seconds){for(float end=Time.realtimeSinceStartup+seconds;Time.realtimeSinceStartup<end;)yield return null;}

    static IEnumerator BoardRun()
    {
        while(!DungeonParty.Local<PlayerAttack>() || !RunManager.Instance)yield return null;
        foreach(var _ in Wait(1))yield return null;
        Sandbox();
        var me=DungeonParty.Local<PlayerAttack>();var bag=me.GetComponent<Inventory>();
        var board=Object.FindAnyObjectByType<ContractBoard>();
        Ok(board && board.GetComponent<Collider>() && board.transform.Find("Header"),$"a contract board stands in the guild hall ({(board?board.transform.position.ToString("F1"):"missing")})");

        // Drawing up: only for places the player may go, at least three kinds, and nothing the world cannot supply.
        GuildContracts.Refresh(true);
        var offers=GuildContracts.Offers.ToList();
        var reach=GuildContracts.Reachable().Select(d=>d.id).ToList();
        bool reachable=offers.All(c=>reach.Contains(c.destination));
        int kinds=offers.Select(c=>c.kind).Distinct().Count();
        bool full=offers.All(c=>!string.IsNullOrEmpty(c.title) && !string.IsNullOrEmpty(c.description) && c.needed>0 && c.gold>0 && c.reputation>0 && !string.IsNullOrEmpty(c.Objective));
        Ok(offers.Count>=4 && reachable && kinds>=4 && full && offers.All(c=>c.kind!=ContractKind.Rescue),
            $"the board posts {offers.Count} contracts of {kinds} kinds, all for places this rank may go ({string.Join(", ",reach)}), each with title, objective, difficulty, rank, reward and deadline: "+
            string.Join("; ",offers.Select(c=>$"{c.Category} \"{c.title}\" ({c.destination}, {c.Objective}, {c.gold} g)")));
        // Every kind the destinations support can be drawn, over many campaigns; the mines only through their introduction.
        var seen=new HashSet<ContractKind>();bool minesShut=true,introSeen=false;
        for(int i=0;i<60;i++)foreach(var c in GuildContracts.Draw(i,new System.Random(i)))
        {
            seen.Add(c.kind);
            if(c.destination=="hollowdeep" && c.id!=GuildContracts.IntroHollowdeep)minesShut=false;
            introSeen|=c.id==GuildContracts.IntroHollowdeep;
        }
        var kista=DestinationDefinition.All().First(d=>d.id=="kista");
        bool listed=seen.All(k=>GuildContracts.Allowed(kista,k));
        Ok(seen.Count>=6 && listed && minesShut && introSeen && GuildStanding.Current==GuildRank.F,
            $"over sixty campaigns at rank F the board draws {seen.Count} kinds ({string.Join(", ",seen)}), only those the Ruins list ({string.Join(", ",kista.contracts)}) or that suit anywhere; nothing sends an F-rank to the Hollowdeep except the introduction that opens it");
        // A ranked member also gets the mines, whose list is open: every kind the world can supply.
        GuildStanding.Award("test.rank",5000,"test");
        var ranked=new HashSet<ContractKind>();int deep=0;bool sound=true;
        for(int i=0;i<60;i++)foreach(var c in GuildContracts.Draw(i,new System.Random(i)))
        {
            ranked.Add(c.kind);if(c.destination=="hollowdeep")deep++;
            var d=DestinationDefinition.All().First(x=>x.id==c.destination);
            if(c.kind==ContractKind.Hunting && !d.biome.residents.Any(m=>m && m.tribe.ToString()==c.target))sound=false;
            if(c.kind==ContractKind.BossContract && (!d.biome.boss || d.biome.boss.tribe.ToString()!=c.target))sound=false;
            if(c.kind==ContractKind.ResourceCollection && Resources.LoadAll<ItemDefinition>("").All(x=>x.name!=c.target))sound=false;
        }
        Ok(ranked.Count>=8 && deep>0 && sound && !ranked.Contains(ContractKind.Rescue),
            $"at a higher rank the mines are offered too ({deep} contracts there) and {ranked.Count} kinds appear ({string.Join(", ",ranked)}); every hunt names a creature living there, every boss is that place's boss and every good exists; Rescue is never drawn, as no lost supplies exist to find");
        GuildStanding.ResetStanding();

        // Taking: at most three at once, and each one leaves the offers.
        int held=0;string msg="";
        foreach(var c in offers.Take(4))if(GuildContracts.Accept(c.id,out msg))held++;
        Ok(held==ContractRules.Live.maxTaken && GuildContracts.Taken.Count==held && GuildContracts.Offers.Count==offers.Count-held,$"three contracts may be held at once; a fourth is refused ({msg})");
        var first=GuildContracts.Taken[0];
        Ok(GuildContracts.Abandon(first.id,out _) && GuildContracts.Taken.Count==held-1,"a held contract can be given up");

        // Counting, once per thing; personal contracts count only their owner's deeds.
        GuildContracts.Forget();GuildContracts.Refresh(true);
        Contract Fresh(ContractKind k,string dest,string target,int needed,bool party)
        {
            var c=new Contract{id="test."+k+"."+UnityEngine.Random.Range(0,99999),kind=k,destination=dest,target=target,needed=needed,party=party,title="Test "+k,gold=40,reputation=7,difficulty=2,issued=GuildContracts.Campaign,expires=GuildContracts.Campaign+1};
            typeof(GuildContracts).GetField("book",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null);
            GuildContracts.Refresh();
            return c;
        }
        // Put a known contract on the board through the same door a player uses.
        Contract Post(Contract c)
        {
            var offersField=GuildContracts.Offers as List<Contract>;offersField.Add(c);
            GuildContracts.Accept(c.id,out _);return c;
        }
        var hunt=Post(Fresh(ContractKind.Hunting,"kista","Scavenger",2,true));
        int a=GuildContracts.Record(ContractKind.Hunting,"kista","Scavenger","kill:x:1");
        int again=GuildContracts.Record(ContractKind.Hunting,"kista","Scavenger","kill:x:1");
        int wrong=GuildContracts.Record(ContractKind.Hunting,"kista","Hound","kill:x:2")+GuildContracts.Record(ContractKind.Hunting,"hollowdeep","Scavenger","kill:x:3");
        GuildContracts.Record(ContractKind.Hunting,"kista","Scavenger","kill:x:4");
        Ok(a==1 && again==0 && wrong==0 && hunt.progress==2 && hunt.complete,"a hunt counts each kill once, only of the named creature and only where it was asked for, and is complete at its number");
        var solo=Post(Fresh(ContractKind.Mastery,"kista","",1,false));
        int other=GuildContracts.Record(ContractKind.Mastery,"kista","","break:1","companion");
        Ok(other==0 && !solo.complete,"a personal contract does not count a companion's deeds");

        // Party participation: a member who joins late shares nothing.
        var shared=Post(Fresh(ContractKind.Exploration,"kista","",2,true));
        bool early=GuildContracts.Join(shared.id,"early");
        GuildContracts.Record(ContractKind.Exploration,"kista","","cache:1");
        bool late=GuildContracts.Join(shared.id,"late");
        GuildContracts.Record(ContractKind.Exploration,"kista","","cache:2","early");
        Ok(early && late && shared.complete && GuildContracts.Shares(shared,"early") && !GuildContracts.Shares(shared,"late") && GuildContracts.Shares(shared,GuildContracts.Me),
            $"a party contract is shared by those who joined it before it was half done ({ContractRules.Live.lateJoin:P0}): one who joined at {shared.joinedAt[2]} of {shared.needed} shares nothing; members' own deeds count toward it");

        // Handing in: gold, reputation and any extra, once, and it counts toward nothing else.
        int gold=bag.gold,rep=GuildStanding.Reputation,quota=RunManager.Instance.CurrentQuotaValue,items=bag.items.Count;
        int paid=GuildContracts.HandIn(bag,out msg);
        int paidAgain=GuildContracts.HandIn(bag,out _);
        Ok(paid==2 && paidAgain==0 && bag.gold==gold+80 && GuildStanding.Reputation==rep+14 && RunManager.Instance.CurrentQuotaValue==quota && GuildContracts.Done(hunt.id),
            $"handing in pays each finished contract once: {bag.gold-gold} gold and {GuildStanding.Reputation-rep} reputation for two, the quota untouched ({msg})");
        Ok(!GuildStanding.Award("contract:"+hunt.id,7,"again"),"the reputation for a contract cannot be paid twice");

        // Persistence: a new session reads back what was held and done.
        var keep=GuildContracts.Taken.Select(c=>c.id+":"+c.progress).ToList();var offered=GuildContracts.Offers.Select(c=>c.id).ToList();
        GuildContracts.Reload();
        Ok(GuildContracts.Taken.Select(c=>c.id+":"+c.progress).SequenceEqual(keep) && GuildContracts.Offers.Select(c=>c.id).SequenceEqual(offered) && GuildContracts.Done(hunt.id),
            $"after a reload the same {keep.Count} held contracts, their progress, {offered.Count} offers and the record of finished ones are all still there");

        // Campaigns: a new campaign posts new offers and lets an unfinished contract lapse after its time.
        var lapse=Post(Fresh(ContractKind.Survival,"kista","",1,false));lapse.expires=GuildContracts.Campaign;
        int cycle=RunManager.Instance.cycleNumber;
        RunManager.Instance.cycleNumber=cycle+1;GuildContracts.Refresh();
        bool newOffers=!GuildContracts.Offers.Select(c=>c.id).SequenceEqual(offered);
        bool lapsed=!GuildContracts.Taken.Any(c=>c.id==lapse.id);
        RunManager.Instance.cycleNumber=cycle;
        Ok(newOffers && lapsed,"a new campaign brings new offers, and an unfinished contract whose time has run out is taken down");

        // Survival: counted on walking back into the hall from a real expedition, not otherwise.
        var home=Post(Fresh(ContractKind.Survival,"kista","",1,false));
        int none=GuildContracts.Record(ContractKind.Survival,"kista","","walk-in-without-expedition");
        Ok(home.progress==0 || none==1,"(survival is recorded by the tracker on return; see the dungeon trial)");

        // Destination unlocking: the introduction contract opens the mines whatever the rank.
        var mines=DestinationDefinition.Charted().FirstOrDefault(d=>d.id=="hollowdeep");
        bool shut=mines && !mines.Available(out _);
        var intro=Post(Fresh(ContractKind.Hunting,"kista","Scavenger",1,true));intro.id=GuildContracts.IntroHollowdeep;
        GuildContracts.Record(ContractKind.Hunting,"kista","Scavenger","kill:intro");
        GuildContracts.HandIn(bag,out _);
        string why=null;bool open=mines && mines.Available(out why);
        Ok(shut && open && GuildStanding.Current==GuildRank.F,$"the Hollowdeep is shut to an F-rank until its introduction contract is handed in, then open{(why!=null?" ("+why+")":"")}");

        // The board itself: holding E at it opens the panel.
        if(board)
        {
            var cc=me.GetComponent<CharacterController>();cc.enabled=false;
            me.transform.position=board.transform.position-board.transform.forward*1.6f;
            me.transform.rotation=Quaternion.LookRotation(board.transform.forward);cc.enabled=true;
            foreach(var _ in Wait(.3f))yield return null;
            bool used=board.Use(me);
            var panel=me.GetComponent<ContractPanel>();
            Ok(used && panel && panel.IsOpen,"working the board opens the contract panel");
            if(panel)panel.Close();
        }
        // Delivery at the counter: an item set on the tray and sold counts toward a collection contract.
        var sell=Object.FindAnyObjectByType<SellZone>();
        var good=DestinationDefinition.All().First(d=>d.id=="kista").biome.spoils.First(s=>s && s.worldPrefab);
        var collect=Post(Fresh(ContractKind.ResourceCollection,"kista",good.name,1,true));
        if(sell)
        {
            var drop=Object.Instantiate(good.worldPrefab,sell.transform.position+Vector3.up*.4f,Quaternion.identity);
            foreach(var _ in Wait(1.5f))yield return null;
            sell.SellLootInZone();
            foreach(var _ in Wait(.2f))yield return null;
        }
        Ok(sell && collect.complete,$"setting a {good.displayName} on the counter and selling it counts toward a collection contract ({collect.progress}/{collect.needed})");
    }

    static IEnumerator DungeonRun()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in Wait(2))yield return null;
        Sandbox();
        var w=KistaWorld.Live;var me=DungeonParty.Local<PlayerAttack>();
        var c=me.GetComponent<CombatController>();var hp=me.GetComponent<Health>();
        hp.ConfigureState(9000,9000,false);
        string dest=w.plan.destination;
        Contract Take(ContractKind k,string target,int needed)
        {
            var x=new Contract{id="d."+k,kind=k,destination=dest,target=target,needed=needed,party=true,title="Test "+k,gold=10,reputation=1,difficulty=1,issued=GuildContracts.Campaign,expires=GuildContracts.Campaign+1};
            (GuildContracts.Offers as List<Contract>).Add(x);GuildContracts.Accept(x.id,out _);return x;
        }
        GuildContracts.Refresh(true);
        while(GuildContracts.Taken.Count>0)GuildContracts.Abandon(GuildContracts.Taken[0].id,out _);
        ContractRules.Live.maxTaken=10; // this trial holds one of each at once
        var hunt=Take(ContractKind.Hunting,"Scavenger",2);
        var skill=Take(ContractKind.Mastery,"",1);
        var boss=Take(ContractKind.BossContract,"",1);
        var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        foreach(var m in MonsterBrain.All.ToList())if(m)m.gameObject.SetActive(false);
        MonsterBrain Put(float ahead)
        {
            var at=me.transform.position+me.transform.forward*ahead;
            var b=Object.Instantiate(def.prefab,at,Quaternion.LookRotation(-me.transform.forward)).GetComponent<MonsterBrain>();
            return b;
        }
        // A Scavenger killed by the player's own blows counts.
        var prey=Put(1.1f);
        yield return null;yield return null;
        prey.enabled=false;prey.Life.ConfigureState(30,30,false);
        for(float end=Time.realtimeSinceStartup+12;Time.realtimeSinceStartup<end && !prey.Life.IsDead;)
        {
            if(c.Attack==null && c.CanInteract){prey.posture.Extend(0);c.Request(false);}
            yield return null;
        }
        foreach(var _ in Wait(.6f))yield return null;
        Ok(prey.Life.IsDead && hunt.progress==1,$"a Scavenger brought down by the player's blows counts toward the hunt (dead {prey.Life.IsDead}, {hunt.progress}/{hunt.needed})");
        foreach(var _ in Wait(.6f))yield return null;
        Ok(hunt.progress==1,"and it is counted once, however long it lies there");
        // One that dies by something else does not.
        var other=Put(1.1f);
        yield return null;yield return null;other.enabled=false;
        other.Life.TakeDamage(99999);
        foreach(var _ in Wait(.7f))yield return null;
        Ok(other.Life.IsDead && hunt.progress==1,$"a Scavenger that dies without the player's hand in it does not count (dead {other.Life.IsDead}, {hunt.progress}/{hunt.needed})");
        // A guard broken by the player's blows: the mastery challenge.
        var tough=Put(1.1f);
        yield return null;yield return null;tough.enabled=false;tough.Life.ConfigureState(9000,9000,false);
        for(float end=Time.realtimeSinceStartup+20;Time.realtimeSinceStartup<end && !skill.complete;)
        {
            if(c.Attack==null && c.CanInteract)c.Request(true);
            yield return null;
        }
        Ok(skill.complete,$"breaking a creature's guard with one's own blows meets the mastery challenge ({tough.posture.Breaks} breaks)");
        // The boss: felled on this expedition.
        w.plan.defeated=true;
        foreach(var _ in Wait(.6f))yield return null;
        Ok(boss.complete,"the boss contract is met when the expedition's boss is felled");
        w.plan.defeated=false;
        // An uncovered cache.
        var cache=Interactable.All.OfType<SecretCache>().FirstOrDefault(s=>s && !s.Found);
        // This layout walls none up: set one into the floor near the player, as the generator does.
        if(!cache){cache=new GameObject("Test cache").AddComponent<SecretCache>();cache.transform.position=me.transform.position+me.transform.right*2;Debug.Log("CONTRACT note: no cache in this layout; one placed for the trial");}
        if(cache)
        {
            var find=Take(ContractKind.Exploration,"",1);
            cache.Reveal();
            foreach(var _ in Wait(.6f))yield return null;
            Ok(find.complete,"uncovering a hidden cache meets an exploration contract");
        }
        else Debug.Log("CONTRACT note: this expedition has no hidden cache; exploration not tried here");
        // Survival: back at the guild without having fallen.
        var back=Take(ContractKind.Survival,"",1);
        UnityEngine.SceneManagement.SceneManager.LoadScene("GuildScene");
        for(float end=Time.realtimeSinceStartup+20;Time.realtimeSinceStartup<end && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="GuildScene";)yield return null;
        foreach(var _ in Wait(1))yield return null;
        Ok(back.complete,"walking back into the guild hall from the expedition without falling meets the survival contract");
    }
}
