using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Section 37.13 in play: an expedition left in the middle (the game closed, or lost power, underground) is taken up again
// where it was. Until now Continue always opened the camp and the next descent was a new dungeon, so everything the
// creature store kept (CreatureSave) had nothing to be laid over.
//
// What is kept, under StorageKey in the save file with the other stores: which dungeon (destination, seed, expedition
// name), how many days of it had grown, the hour, where the player stood, and a fingerprint of the rooms. The dungeon
// itself is not stored: it is built again from its seed, one day at a time as it grew, and checked against the
// fingerprint. Then the creature store is laid over it (dens, den sites, bodies, harvest rights), and whoever else keeps
// state for the expedition in progress (traps, ambushes) is told through Resumed.
//
// Written whenever the save file is (SaveVault.Capture calls Store): on closing, every two minutes, on scene changes.
// Away from the dungeon the record is cleared, so a return to camp ends the expedition for good.
// Order of a resume: TitleScreen.Continue asks Scene(); KistaWorld.Create asks Seed() and Adopt() before the first day
// is built and Regrow() after it; the rest happens over the next frames (Settle).
public static class ExpeditionSave
{
    public const string StorageKey="Dungeon.Expedition";
    public const string DungeonScene="DungeonScene";
    [Serializable] public sealed class Book
    {
        public int version=1;
        public string destination="",expedition="",rooms="",savedAt="";
        public int seed,day,runDay;
        public float hour;
        public bool placed;public Vector3 at;public float yaw;
        // What the dungeon laid out and is still there (anything else was taken), chests opened, crates and urns broken.
        public bool things;
        public System.Collections.Generic.List<string> loot=new();public System.Collections.Generic.List<Vector3> lootAt=new();
        public System.Collections.Generic.List<string> chests=new();public System.Collections.Generic.List<Vector3> broken=new();
        // Pass 5: everything lying about, with what it is. lootKept goes with loot (the dungeon's own things, in case one
        // is not laid out again); lying is what the dungeon will not lay out by itself: things the player put down, a
        // carved body's spoils, what an opened chest, a found cache or a shrine set out and nobody has picked up yet.
        public System.Collections.Generic.List<Kept> lootKept=new(),lying=new();
        public System.Collections.Generic.List<string> fixtures=new();public System.Collections.Generic.List<int> fixtureState=new();
        // Pass 7: minecarts, where each stands and what it carries.
        public System.Collections.Generic.List<Cart> carts=new();
        // The boss: fallen or not, and what was left of him (BossSave).
        public BossSave.State boss=new();
    }
    [Serializable] public sealed class Cart
    {
        public string id="";public Vector3 at;public float yaw;public bool rails;
        public System.Collections.Generic.List<Kept> cargo=new();
    }
    [Serializable] public sealed class Kept
    {
        public string def="";public LootItemData data;public Vector3 at;public Quaternion rot=Quaternion.identity;public bool loose;
    }
    public static bool Persist=true;
    // Told just before the expedition is written, and once a resumed dungeon stands with its creatures back.
    public static event Action<KistaWorld> Saving,Resumed;
    public static string LastResult {get;private set;}="";
    public static int Resumes {get;private set;}
    public static int Refused {get;private set;}
    public static bool Resuming=>pending!=null;
    public static bool Settled {get;private set;}=true;
    public static CreatureSave.Report Creatures {get;private set;}
    static Book pending;
    // The boss of the dungeon being built again: the variant he was, instead of a new lottery (BossVariants.Pick).
    public static BossSave.State Boss=>pending!=null && pending.boss!=null && pending.boss.known?pending.boss:null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){restored.Clear();gone.Clear();kinds=null;plain=null;pending=null;Settled=true;LastResult="";Resumes=Refused=0;Saving=null;Resumed=null;}

    // The rooms as the plan made them: enough to know a dungeon built again is the same one.
    public static string Fingerprint(KistaPlan plan)
    {
        if(plan==null)return "";
        uint h=2166136261;
        void Mix(int v){h^=(uint)v;h*=16777619;}
        foreach(var r in plan.rooms){foreach(char c in r.id+r.theme)Mix(c);Mix(Mathf.RoundToInt(r.center.x*10));Mix(Mathf.RoundToInt(r.center.y*10));Mix(Mathf.RoundToInt(r.center.z*10));}
        Mix(plan.ways.Count);
        return plan.rooms.Count+":"+h.ToString("x8");
    }
    public static bool Stored=>PlayerPrefs.HasKey(StorageKey) && PlayerPrefs.GetString(StorageKey).Length>2;
    public static Book Read()
    {
        if(!Stored)return null;
        try{var b=JsonUtility.FromJson<Book>(PlayerPrefs.GetString(StorageKey));return b!=null && b.version==1 && b.day>=1 && b.expedition!=""?b:null;}
        catch(Exception){return null;}
    }
    public static void Clear(){PlayerPrefs.DeleteKey(StorageKey);}
    // The expedition under way is thrown away for another, with no camp between (the test build's cheats).
    internal static void Discard(){gone.Clear();Clear();CreatureSave.Clear();}

    // Called as the save file is gathered.
    public static void Store()
    {
        if(!Persist || !Application.isPlaying || DungeonParty.Guest)return;
        // A resume that has not finished must not be written over by the half-built dungeon.
        if(pending!=null || !Settled)return;
        string scene=SceneManager.GetActiveScene().name;
        if(scene==TitleScreen.SceneName)return;
        var world=KistaWorld.Live;
        if(scene!=DungeonScene || !world || world.plan==null || world.plan.day<1)
        {
            // Out of the dungeon: the expedition is over, and so is everything kept for it.
            gone.Clear();
            if(Stored){Clear();CreatureSave.Clear();}
            return;
        }
        var book=new Book
        {
            destination=world.plan.destination??"",expedition=world.plan.expedition,seed=world.plan.seed,day=world.plan.day,
            rooms=Fingerprint(world.plan),savedAt=DateTime.UtcNow.ToString("o"),hour=DayClock.Hour,
            runDay=RunManager.Instance?RunManager.Instance.currentDay:1
        };
        var me=DungeonParty.Local<PlayerAttack>();
        if(me){book.placed=true;book.at=me.transform.position;book.yaw=me.transform.eulerAngles.y;}
        Things(world,book);
        try{Saving?.Invoke(world);}catch(Exception e){Debug.LogException(e);}
        book.boss=BossSave.Take(world);
        CreatureSave.Store(world);
        PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(book));
    }

    // Continue: the scene to open. The dungeon when an expedition was left in the middle, otherwise the usual one.
    public static string Scene(string usual)
    {
        pending=null;
        if(!Persist || DungeonParty.Guest)return usual;
        var book=Read();
        if(book==null)return usual;
        // Fallen (or abandoned) before the game closed: that expedition is over. Taking it up again would undo the fall; the
        // camp applies it instead (RunManager.ApplyPendingSoloDeath).
        if(RunManager.Instance && RunManager.Instance.SoloDeathPending)
        {
            Clear();CreatureSave.Clear();
            LastResult="not resumed: the expedition ended in a fall";
            return usual;
        }
        // The place it was in: after a restart nothing is selected, and the camp's table would send him to the ruins.
        var place=DestinationDefinition.All().FirstOrDefault(d=>d.id==book.destination);
        if(book.destination!="" && (!place || !place.Built)){Give($"the save is of {book.destination}, which this game does not have");return usual;}
        if(place)DestinationDefinition.Selected=place;
        pending=book;Settled=false;
        Debug.Log($"Expedition resume: {book.destination} seed {book.seed} day {book.day}, saved {book.savedAt}");
        return DungeonScene;
    }
    // KistaWorld.Create, before the plan is made: the seed of the dungeon being taken up again.
    public static int Seed(string destination,int usual)
    {
        if(pending==null)return usual;
        if(pending.destination!=(destination??"")){Give($"the save is of {pending.destination}, this is {destination}");return usual;}
        return pending.seed;
    }
    // ... and its name, before anything is keyed by it (difficulty, modifiers, the population books).
    public static void Adopt(KistaPlan plan)
    {
        if(pending==null || plan==null)return;
        if(plan.seed!=pending.seed){Give("the dungeon was built from another seed");return;}
        plan.expedition=pending.expedition;
    }
    // ... and after its first day stands: the later days, grown as the nights grew them, then the rest over a few frames.
    public static void Regrow(KistaWorld world)
    {
        if(pending==null || !world)return;
        world.StartCoroutine(Settle(world,pending));
    }
    // What furnishes a day's rooms after they are built (fixtures, traps, the trap paths) does so on the frames after,
    // and reads the plan's day as it does: each day is left to finish before the next is grown, as a night would leave it.
    static IEnumerator Furnished()
    {
        for(int i=0;i<4;i++)yield return null;
        for(int i=0;i<900 && TrapPaths.Busy;i++)yield return null;
    }
    // Section 37.13, the loot side of a resume. The dungeon built again lays out everything it first laid out: what the
    // player had already taken, opened or broken must not be there to take twice, and what lay about that the dungeon
    // would not lay out by itself must lie there again. Kept: the dungeon's own things still lying, every other thing
    // lying about with what it is (put down by the player, carved from a body, set out by a chest, cache or shrine,
    // dropped by anything else), the state of every fixture that has one (chests, caches, shrines, gates, levers,
    // braziers), and where a crate or urn still stood. The caravan's cargo is the run's own and is not kept twice.
    static readonly System.Collections.Generic.HashSet<LootItem> restored=new();
    static readonly System.Collections.Generic.Dictionary<string,int> gone=new();
    static Kept Keep(LootItem item)
    {
        var data=item.GetData().Clone();
        string def=data.definition?data.definition.name:"";
        data.definition=null;data.hasLocalTransform=false;
        return new Kept{def=def,data=data,at=item.transform.position,rot=item.transform.rotation,loose=item.Loose};
    }
    static void Things(KistaWorld world,Book book)
    {
        book.things=true;
        restored.RemoveWhere(i=>!i);
        var set=new System.Collections.Generic.HashSet<LootItem>();
        foreach(var chest in world.GetComponentsInChildren<TreasureChest>())set.UnionWith(chest.Spilled);
        foreach(var cache in world.GetComponentsInChildren<SecretCache>())set.UnionWith(cache.Spilled);
        foreach(var shrine in world.GetComponentsInChildren<Shrine>())if(shrine.Given)set.Add(shrine.Given);
        var cargo=UnityEngine.Object.FindObjectsByType<CaravanZone>(FindObjectsSortMode.None);
        foreach(var item in UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))
        {
            if(!item || item.Claimed || !item.gameObject.activeInHierarchy)continue;
            if(cargo.Any(z=>z && z.ContainsLoot(item)))continue;
            bool own=item.transform.IsChildOf(world.transform) && !item.Loose && !set.Contains(item) && !restored.Contains(item);
            if(own){book.loot.Add(item.itemName);book.lootAt.Add(item.transform.position);book.lootKept.Add(Keep(item));}
            else book.lying.Add(Keep(item));
        }
        foreach(var thing in world.GetComponentsInChildren<Interactable>())
        {
            // Every state, the resting one too: a deposit worked out or a lever pushed back reads 0.
            if(thing.id=="")continue;
            if(thing is TreasureChest chest){if(chest.Opened)book.chests.Add(chest.id);continue;}
            book.fixtures.Add(thing.id);book.fixtureState.Add(thing.State);
        }
        foreach(var cart in world.GetComponentsInChildren<Minecart>())
        {
            if(cart.id=="")continue;
            var kept=new Cart{id=cart.id,at=cart.transform.position,yaw=cart.transform.eulerAngles.y,rails=cart.OnTrack};
            foreach(var item in cart.cargo)
            {
                var data=item.Clone();string def=data.definition?data.definition.name:"";data.definition=null;data.hasLocalTransform=false;
                kept.cargo.Add(new Kept{def=def,data=data});
            }
            book.carts.Add(kept);
        }
        // A fixture the resume took away for good (a mimic killed before the game was closed) stays on record, or the
        // next resume would build it again alive.
        foreach(var kv in gone)if(!book.fixtures.Contains(kv.Key)){book.fixtures.Add(kv.Key);book.fixtureState.Add(kv.Value);}
        // A broken prop is gone from the world: what is left to compare is the ones still standing.
        foreach(var prop in Breakable.All)if(prop && !prop.IsBroken)book.broken.Add(prop.transform.position);
    }
    static System.Collections.Generic.Dictionary<string,ItemDefinition> kinds;
    static GameObject plain;
    // The kind a kept thing was, found again by name.
    static bool Named(Kept kept)
    {
        if(kept==null || kept.data==null)return false;
        if(kept.def!="")
        {
            if(kinds==null){kinds=new();foreach(var d in Resources.LoadAll<ItemDefinition>(""))kinds[d.name]=d;}
            kinds.TryGetValue(kept.def,out kept.data.definition);
        }
        return true;
    }
    public static int CartsSet {get;private set;}
    // A kept thing, made again where it lay. An item whose kind no longer exists keeps its name, value and weight.
    static bool Lay(Kept kept)
    {
        if(kept==null || kept.data==null)return false;
        if(kept.def!="")
        {
            if(kinds==null){kinds=new();foreach(var d in Resources.LoadAll<ItemDefinition>(""))kinds[d.name]=d;}
            kinds.TryGetValue(kept.def,out kept.data.definition);
        }
        if(!plain){var me=DungeonParty.Local<PlayerAttack>();var bag=me?me.GetComponent<Inventory>():null;plain=bag?bag.lootPrefab:null;}
        var prefab=kept.data.definition && kept.data.definition.worldPrefab?kept.data.definition.worldPrefab:plain;
        if(!prefab || !prefab.TryGetComponent<LootItem>(out _))return false;
        var made=UnityEngine.Object.Instantiate(prefab,kept.at,kept.rot);
        var item=made.GetComponent<LootItem>();
        item.SetData(kept.data);item.Loose=kept.loose;
        if(made.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;}
        // A light a player put down burns where it lies.
        if(kept.loose && made.TryGetComponent<LightSource>(out var glow))glow.Set(true);
        restored.Add(item);
        return true;
    }
    public static int LootLaid {get;private set;}
    public static int FixturesSet {get;private set;}
    public static int LootRemoved {get;private set;}
    public static int LootMoved {get;private set;}
    public static int ChestsEmptied {get;private set;}
    public static int PropsRemoved {get;private set;}
    static string Strip(KistaWorld world,Book book)
    {
        LootRemoved=ChestsEmptied=PropsRemoved=LootLaid=FixturesSet=0;
        // Carts before the other fixtures: put back with its load, a cart reads the state it was saved with.
        CartsSet=0;
        foreach(var cart in world.GetComponentsInChildren<Minecart>())
        {
            var kept=book.carts.Find(c=>c.id==cart.id);
            if(kept==null)continue;
            var load=new System.Collections.Generic.List<LootItemData>();
            foreach(var k in kept.cargo)if(Named(k))load.Add(k.data);
            cart.Restore(kept.at,kept.yaw,kept.rails,load);CartsSet++;
        }
        // Fixtures first: a cache already found must not set its things out again.
        var met=new System.Collections.Generic.HashSet<string>();
        foreach(var thing in world.GetComponentsInChildren<Interactable>())
        {
            int at=thing.id=="" || thing is TreasureChest?-1:book.fixtures.IndexOf(thing.id);
            if(at>=0 && at<book.fixtureState.Count){met.Add(thing.id);if(thing is MimicLure && book.fixtureState[at]==2)gone[thing.id]=2;}
            if(at<0 || at>=book.fixtureState.Count || thing.State==book.fixtureState[at])continue;
            try{thing.Restore(book.fixtureState[at]);if(thing is SecretCache cache)cache.forged.Clear();FixturesSet++;}
            catch(Exception e){Debug.LogException(e);}
        }
        for(int i=0;i<book.fixtures.Count && i<book.fixtureState.Count;i++)if(!met.Contains(book.fixtures[i]))gone[book.fixtures[i]]=book.fixtureState[i];
        var open=typeof(TreasureChest).GetProperty("Opened");
        foreach(var chest in world.GetComponentsInChildren<TreasureChest>())
        {
            if(!book.chests.Contains(chest.id))continue;
            chest.loot.Clear();chest.forged.Clear();open?.SetValue(chest,true);chest.needs="";
            if(chest.lid)chest.lid.localRotation=Quaternion.Euler(-70,0,0);
            ChestsEmptied++;
        }
        string detail="";var strays=new System.Collections.Generic.List<LootItem>();LootMoved=0;
        var left=new bool[book.loot.Count];
        foreach(var item in world.GetComponentsInChildren<LootItem>())
        {
            if(item.Claimed || item.Loose)continue;
            int best=-1;float near=2.25f;
            for(int i=0;i<book.loot.Count;i++)
            {
                if(left[i] || book.loot[i]!=item.itemName)continue;
                float d=(book.lootAt[i]-item.transform.position).sqrMagnitude;
                if(d<near){near=d;best=i;}
            }
            if(best>=0){left[best]=true;continue;}
            strays.Add(item);
        }
        // A thing that lay somewhere else when the game was closed (a creature carried it, it was knocked about): the
        // dungeon's own copy of it is put where it lay. What is left over had been taken.
        foreach(var item in strays)
        {
            int to=-1;float near=float.MaxValue;
            for(int i=0;i<book.loot.Count;i++)
            {
                if(left[i] || book.loot[i]!=item.itemName)continue;
                float d=(book.lootAt[i]-item.transform.position).sqrMagnitude;
                if(d<near){near=d;to=i;}
            }
            if(to>=0)
            {
                left[to]=true;LootMoved++;
                if(item.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic){body.position=book.lootAt[to];body.linearVelocity=Vector3.zero;}
                item.transform.position=book.lootAt[to];
                continue;
            }
            detail+=$" -{item.itemName}@{item.transform.position:0.0}";
            item.gameObject.SetActive(false);UnityEngine.Object.Destroy(item.gameObject);LootRemoved++;
        }
        foreach(var prop in Breakable.All.ToArray())
        {
            if(!prop || prop.IsBroken || !prop.transform.IsChildOf(world.transform))continue;
            bool stood=false;
            foreach(var at in book.broken)if((at-prop.transform.position).sqrMagnitude<1){stood=true;break;}
            if(stood)continue;
            prop.gameObject.SetActive(false);UnityEngine.Object.Destroy(prop.gameObject);PropsRemoved++;
        }
        // One of the dungeon's own things that it did not lay out again (something made it while the expedition ran):
        // made again from what was kept of it. Then everything else that lay about.
        for(int i=0;i<left.Length;i++)
        {
            if(left[i])continue;
            if(i<book.lootKept.Count && Lay(book.lootKept[i])){LootLaid++;continue;}
            detail+=$" ?{book.loot[i]}@{book.lootAt[i]:0.0}";
        }
        foreach(var kept in book.lying){if(Lay(kept))LootLaid++;else detail+=$" ?{(kept.data!=null?kept.data.itemName:"nothing")}@{kept.at:0.0}";}
        if(detail!="")Debug.Log("Expedition resume, loot (- removed, ? saved but not found):"+detail);
        return $"{LootRemoved} thing(s) already taken removed, {LootMoved} put back where it lay, {LootLaid} lying thing(s) laid again, {ChestsEmptied} chest(s) left open and empty, {FixturesSet} fixture(s) set as left, {PropsRemoved} broken prop(s) cleared";
    }
    static void Give(string why)
    {
        // Nothing is half-applied: the player is in a fresh dungeon (or the camp), and the stale record is dropped.
        Refused++;pending=null;Settled=true;LastResult="not resumed: "+why;
        Clear();CreatureSave.Clear();
        Debug.LogWarning("Expedition resume: "+LastResult);
    }
    static IEnumerator Settle(KistaWorld world,Book book)
    {
        // The scene's own start-up first (the player is set down at the caravan, the day clock starts a new day), and the
        // first day's furnishing; then the later days, one at a time.
        var furnish=Furnished();while(furnish.MoveNext())yield return furnish.Current;
        for(int guard=0;world && world.plan.day<book.day && guard<4;guard++)
        {
            if(!world.Grow()){Give($"day {world.plan.day+1} could not be built again");yield break;}
            world.plan.expedition=book.expedition;
            furnish=Furnished();while(furnish.MoveNext())yield return furnish.Current;
        }
        if(!world){pending=null;Settled=true;yield break;}
        if(world.plan.day!=book.day){Give($"the dungeon stands at day {world.plan.day}, the save at day {book.day}");yield break;}
        if(Fingerprint(world.plan)!=book.rooms){Give($"the dungeon built again is not the one saved (rooms {Fingerprint(world.plan)}, saved {book.rooms})");yield break;}
        Creatures=CreatureSave.Stored?CreatureSave.Load(world):new CreatureSave.Report{why="nothing stored"};
        DayClock.SetHour(book.hour);
        var rm=RunManager.Instance;
        if(rm && rm.currentDay!=book.runDay)rm.currentDay=book.runDay;
        var me=DungeonParty.Local<PlayerAttack>();
        bool placed=false;
        if(me && book.placed && UnityEngine.AI.NavMesh.SamplePosition(book.at,out var floor,1.5f,UnityEngine.AI.NavMesh.AllAreas))
        {
            // Where he stood, if there is still floor there; otherwise he stays at the caravan.
            var body=me.GetComponent<CharacterController>();
            if(body)body.enabled=false;
            me.transform.SetPositionAndRotation(new Vector3(book.at.x,Mathf.Max(book.at.y,floor.position.y),book.at.z),Quaternion.Euler(0,book.yaw,0));
            if(body)body.enabled=true;
            Physics.SyncTransforms();placed=true;
        }
        bool fallen=BossSave.Lay(world,book.boss);
        string things=book.things?Strip(world,book):"loot as the dungeon laid it";
        try{Resumed?.Invoke(world);}catch(Exception e){Debug.LogException(e);}
        Resumes++;pending=null;Settled=true;
        LastResult=$"resumed {book.destination} seed {book.seed} day {book.day} at {DayClock.Reading(book.hour)}: creatures {(Creatures.ok?Creatures.ToString():"not restored ("+Creatures.why+")")}; player {(placed?"where he stood":"at the caravan")}; {(fallen?"the boss lies where he fell; ":"")}{things}";
        Debug.Log("Expedition resume: "+LastResult);
    }
}
