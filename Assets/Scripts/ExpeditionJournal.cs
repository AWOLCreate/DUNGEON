using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 29: expedition recap, bestiary and archive, in one journal on J (with the guild ledger).
// Everything shown is recorded from play: creatures met, struck, felled and carved; rooms entered; what was carried out;
// reputation and quota that changed. A creature's entry fills in as it is learned: name and habitat when first met, its
// blows as they are seen, materials once carved, weaknesses and resistances after it has been felled three times.
public sealed class ExpeditionJournal:MonoBehaviour
{
    [System.Serializable] public sealed class Beast
    {
        public string id,title,habitat;public int seen,felled,carved;
        public List<string> attacks=new(),materials=new(),variants=new(),places=new();
    }
    [System.Serializable] public sealed class Recap
    {
        public string destination,expedition,outcome;public float minutes;public int days,felled,bosses,rooms,quota,reputation,carried,carriedValue,shards,uncovered,healed,warded;
        public List<string> found=new(),notable=new();
    }
    [System.Serializable] sealed class Store{public List<Beast> beasts=new();public List<string> archive=new();public Recap last;public int expeditions;}
    public static string StorageKey="Dungeon.Journal";
    static Store store;
    static Store Data{get{if(store==null){var j=PlayerPrefs.GetString(StorageKey,"");store=j==""?new Store():JsonUtility.FromJson<Store>(j)??new Store();}return store;}}
    public static void Save()=>PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(Data));
    public static IReadOnlyList<Beast> Beasts=>Data.beasts;
    public static IReadOnlyList<string> Archive=>Data.archive;
    public static Recap Last=>Data.last;
    public static Recap Current {get;private set;}
    public static void ResetJournal(){PlayerPrefs.DeleteKey(StorageKey);store=null;Current=null;}

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Wake()
    {
        if(FindAnyObjectByType<ExpeditionJournal>())return;
        var go=new GameObject("Expedition Journal");DontDestroyOnLoad(go);go.AddComponent<ExpeditionJournal>();
    }

    // --- Recording ----------------------------------------------------------------------------------------------------
    string expedition;float began;int repAtStart,quotaAtStart,healAtStart,wardAtStart;
    readonly HashSet<MonsterBrain> watched=new();
    readonly HashSet<int> rooms=new();
    readonly HashSet<LootItemData> held=new();
    float nextLook;
    void OnEnable()=>Carvable.CarvedOne+=Carved;
    void OnDisable()=>Carvable.CarvedOne-=Carved;
    public static Beast Entry(MonsterDefinition d)
    {
        if(!d)return null;
        string id=d.tribe.ToString();
        var b=Data.beasts.FirstOrDefault(x=>x.id==id);
        if(b==null){b=new Beast{id=id,title=Base(d)};Data.beasts.Add(b);}
        if(d.title!=b.title && !b.variants.Contains(d.title))b.variants.Add(d.title);
        return b;
    }
    static string Base(MonsterDefinition d){var o=Resources.LoadAll<MonsterDefinition>("Hunt").FirstOrDefault(m=>m.tribe==d.tribe);return o?o.title:d.title;}
    void Carved(Carvable c,MonsterDefinition d,List<LootItemData> got)
    {
        var b=Entry(d);if(b==null)return;
        b.carved++;
        foreach(var g in got)if(g?.definition && !b.materials.Contains(g.definition.displayName))b.materials.Add(g.definition.displayName);
        Save();
    }
    void Update()
    {
        if(UnityEngine.InputSystem.Keyboard.current!=null && GameKeys.Pressed(UnityEngine.InputSystem.Keyboard.current.jKey)){if(open)Close();else OpenAt(tab);}
        // QA M4: Escape closes the journal too, like every other panel.
        if(open && UnityEngine.InputSystem.Keyboard.current!=null && GameKeys.Pressed(UnityEngine.InputSystem.Keyboard.current.escapeKey))Close();
        if(Time.time<nextLook)return;
        nextLook=Time.time+.4f;
        var w=KistaWorld.Live;
        if(w && w.plan!=null && (w.plan.expedition!=expedition || Current==null))Begin(w);
        if(!w){if(Current!=null)Finish();return;}
        var me=DungeonParty.Local<PlayerAttack>();
        if(!me)return;
        var at=me.transform.position;
        // Rooms entered.
        if(w.Indoors(at))
        {
            var all=w.Rooms;int best=-1;float near=float.MaxValue;
            for(int i=0;i<all.Length;i++){float d=(all[i].position-at).sqrMagnitude;if(d<near){near=d;best=i;}}
            if(best>=0 && rooms.Add(best))Current.rooms=rooms.Count;
        }
        // Creatures met and their blows seen.
        foreach(var b in MonsterBrain.All)
        {
            if(!b || !b.data || (b.transform.position-at).sqrMagnitude>18*18)continue;
            var e=Entry(b.data);
            if(watched.Add(b))
            {
                e.seen++;
                string place=w.plan.destination=="hollowdeep"?"The Hollowdeep Mines":CathedralPlan.Here(w.plan)?"The Drowned Cathedral":"The Ruins of Kista";
                if(!e.places.Contains(place))e.places.Add(place);
                e.habitat=string.Join(", ",e.places);
                var life=b.Life;var def=b.data;
                if(life)life.Died+=()=>Felled(def);
            }
            if(b.Strike!=null && !string.IsNullOrEmpty(b.Strike.id) && !e.attacks.Contains(b.Strike.id))e.attacks.Add(b.Strike.id);
        }
        // What has come into the pack: kept as discoveries in the archive.
        var bag=me.GetComponent<Inventory>();
        if(bag)foreach(var item in bag.items)
        {
            if(item==null || !item.definition || !held.Add(item))continue;
            if(Time.time-began<2)continue;
            Current.carried++;Current.carriedValue+=item.definition.value;
            if(SkillShards.IsShard(item))Current.shards++;
            string entry=Category(item)+": "+item.definition.displayName;
            if(!Data.archive.Contains(entry)){Data.archive.Add(entry);Current.found.Add(item.definition.displayName);}
        }
        if(w.plan.defeated && Current.bosses==0){Current.bosses=1;Current.notable.Add(w.plan.destination switch{"hollowdeep"=>"The Iron Colossus felled",CathedralPlan.Id=>"The Sea Bishop felled",_=>"The Sovereign felled"});}
        foreach(var m in ExpeditionModifiers.Active.Where(m=>!m.known && ExpeditionModifiers.Discovered(m.id)))
        {
            string entry="Discovery: "+m.name;
            if(!Data.archive.Contains(entry)){Data.archive.Add(entry);Current.uncovered++;}
        }
        Current.days=w.plan.day;
        Current.minutes=(Time.time-began)/60f;
        Current.reputation=GuildStanding.Reputation-repAtStart;
        Current.quota=RunManager.Instance?RunManager.Instance.CurrentQuotaValue-quotaAtStart:0;
        Current.healed=AbilityMastery.HealedTotal-healAtStart;Current.warded=AbilityMastery.WardedTotal-wardAtStart;
        Current.outcome=me.GetComponent<Health>() is Health h && h.IsDead?"Fell in the dungeon":"In the dungeon";
    }
    public static string Category(LootItemData item)=>SkillShards.IsShard(item)?"Skill Shard":
        item.definition.name.StartsWith("Royal")?"Boss reward":
        item.definition.category switch{ItemKind.Weapon or ItemKind.Armor=>"Equipment",ItemKind.Material or ItemKind.Craft=>"Material",ItemKind.Valuable or ItemKind.Loot=>"Artifact",_=>"Find"};
    void Felled(MonsterDefinition d)
    {
        var e=Entry(d);if(e==null)return;
        e.felled++;if(Current!=null)Current.felled++;
        ThiefLedger.Deed("kill"); // QA L3: felling a creature counts toward renown, as the deed table says
        Save();
    }
    void Begin(KistaWorld w)
    {
        if(Current!=null && Current.expedition!=w.plan.expedition)Finish();
        expedition=w.plan.expedition;began=Time.time;
        repAtStart=GuildStanding.Reputation;quotaAtStart=RunManager.Instance?RunManager.Instance.CurrentQuotaValue:0;
        healAtStart=AbilityMastery.HealedTotal;wardAtStart=AbilityMastery.WardedTotal;
        watched.Clear();rooms.Clear();held.Clear();
        var me=DungeonParty.Local<PlayerAttack>();
        if(me && me.GetComponent<Inventory>() is Inventory bag)foreach(var i in bag.items)held.Add(i);
        Current=new Recap{destination=w.plan.destination=="hollowdeep"?"The Hollowdeep Mines":CathedralPlan.Here(w.plan)?"The Drowned Cathedral":"The Ruins of Kista",expedition=expedition,outcome="In the dungeon"};
        foreach(var m in ExpeditionModifiers.Active)Current.notable.Add("Expedition: "+m.name);
    }
    void Finish()
    {
        if(Current==null)return;
        if(Current.outcome=="In the dungeon")Current.outcome="Extracted";
        Data.last=Current;Data.expeditions++;Current=null;expedition=null;
        Save();
        if(GuildTravel.Active)StartCoroutine(AfterArrival());
        else OpenAt(1);
    }
    System.Collections.IEnumerator AfterArrival()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        while(GuildTravel.Active && !open)yield return null;
        if(!open && scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene())OpenAt(1);
    }

    // --- Journal ------------------------------------------------------------------------------------------------------
    bool open;int tab;Vector2 scroll;
    public static bool Open=>live && live.open;
    static ExpeditionJournal live;
    void Awake()=>live=this;
    public static void Show(int page){if(live)live.OpenAt(page);}
    // The camp's pages, and the stop menus' way in and out (HubStop, HubMenu).
    public const int Build=0,Warehouse=1,Trophies=2,Maps=3,Workshop=4,CampTab=5;
    public static int Page=>live?live.tab:0;
    public static int CampPage=>live?live.campPage:0;
    public static void ShowCamp(int page){if(!live)return;live.campPage=page;live.OpenAt(CampTab);}
    public static void Shut(){if(live)live.Close();}
    CursorLockMode savedLock;bool savedVisible;CombatController menuOwner;
    // Opening frees the cursor and holds the fight like any other menu; with no player (between scenes) it only shows.
    void OpenAt(int page)
    {
        tab=page;
        if(open)return;
        var me=DungeonParty.Local<PlayerAttack>();
        menuOwner=me?me.GetComponent<CombatController>():null;
        if(menuOwner && (menuOwner.MenuOpen || !menuOwner.TryOpenMenu()))return;
        if(menuOwner)menuOwner.MenuOpen=true;
        savedLock=Cursor.lockState;savedVisible=Cursor.visible;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        open=true;AudioCuePlayer.UI("PackOpen");
    }
    void Close()
    {
        if(!open)return;
        open=false;
        if(menuOwner)menuOwner.MenuOpen=false;
        Cursor.lockState=savedLock;Cursor.visible=savedVisible;
        AudioCuePlayer.UI("PackClose");
    }
    void OnGUI()
    {
        if(!open)return;
        using var scale=new GuildSheet.Scale(660,552,GameSettings.Scale);
        var box=new Rect(Screen.width*.5f-330,Screen.height*.5f-226,660,500);
        GuildSheet.Header(new Rect(box.x,box.y-44,box.width,box.height+44),"Expedition journal","J   Close");
        var head=new GUIStyle(GUI.skin.label){font=UiGuild.Face,fontSize=20,fontStyle=FontStyle.Bold};
        var body=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=true};
        string[] tabs={"Guild","Last expedition","Bestiary","Archive","Caravan","Camp"};
        for(int i=0;i<tabs.Length;i++)if(GuildSheet.Tab(new Rect(box.x+12+i*106,box.y+8,104,32),tabs[i],tab==i) && tab!=i)
        {
            tab=i;
            scroll=Vector2.zero;
        }
        var inner=new Rect(box.x+50,box.y+52,560,410);
        if(tab==0)GuildStanding.DrawLedger(inner,head,body);
        else if(tab==1)DrawRecap(inner,head,body,Current??Last);
        else if(tab==2)DrawBestiary(inner,head,body);
        else if(tab==3)DrawArchive(inner,head,body);
        else if(tab==4)DrawCaravan(inner,head,body);
        else DrawCamp(inner,head,body);
        if(GUI.Button(new Rect(box.xMax-132,box.yMax-34,110,25),"Close   [J]"))Close();
    }
    void DrawRecap(Rect r,GUIStyle head,GUIStyle body,Recap c)
    {
        if(c==null){GUI.Label(r,"No expedition yet.",body);return;}
        GUI.Label(new Rect(r.x,r.y,r.width,28),$"{c.destination}: {c.outcome}",head);
        string party=$"Shared progress\nQuota turned in: {c.quota}    Reputation earned: {c.reputation}    Days below: {c.days}    Time: {c.minutes:0} min\nRooms explored: {c.rooms}    Creatures felled: {c.felled}    Bosses felled: {c.bosses}";
        string mine=$"Your part\nCarried out: {c.carried} finds worth {c.carriedValue} gold    Skill Shards: {c.shards}\nHealth restored to the wounded: {c.healed}    Blows kept off by wards: {c.warded}    Hidden dangers uncovered: {c.uncovered}";
        GUI.Label(new Rect(r.x,r.y+34,r.width,70),party,body);
        GUI.Label(new Rect(r.x,r.y+110,r.width,70),mine,body);
        var lines=c.notable.Concat(c.found.Select(f=>"First found: "+f)).ToList();
        GUI.Label(new Rect(r.x,r.y+186,r.width,24),"Notable",head);
        GUI.Label(new Rect(r.x,r.y+212,r.width,190),lines.Count==0?"Nothing out of the ordinary.":string.Join("\n",lines.Take(9)),body);
    }
    void DrawBestiary(Rect r,GUIStyle head,GUIStyle body)
    {
        if(Data.beasts.Count==0){GUI.Label(r,"No creature met yet.",body);return;}
        scroll=GUI.BeginScrollView(r,scroll,new Rect(0,0,r.width-20,Data.beasts.Count*150));
        float y=0;
        foreach(var b in Data.beasts)
        {
            GUI.Label(new Rect(0,y,r.width-20,26),b.title,head);
            var def=Known(b.id);
            string weak=b.felled>=3 && def?$"Toughness {def.hp}; turns aside {def.resist:P0} of a blow's posture"+(DamageKinds.Creature(def.tribe) is {Length:>0} kinds?". "+kinds:"")+(b.variants.Count>0?"; variants resist: "+string.Join(", ",b.variants.Select(Resists)):""):"Weaknesses: fell it three times to learn them.";
            GUI.Label(new Rect(0,y+26,r.width-20,120),
                $"Habitat: {b.habitat}\nMet {b.seen}, felled {b.felled}, carved {b.carved}\n"+
                "Blows seen: "+(b.attacks.Count>0?string.Join(", ",b.attacks):"none yet")+"\n"+
                "Carving: "+(b.materials.Count>0?string.Join(", ",b.materials):b.felled>0?"carve one to learn":"unknown")+"\n"+
                (b.variants.Count>0?"Variants seen: "+string.Join(", ",b.variants)+"\n":"")+weak,body);
            y+=150;
        }
        GUI.EndScrollView();
    }
    // Every kind's own data, wherever it is kept: the first dungeon's, the Hollowdeep's, the cathedral's.
    static MonsterDefinition[] beasts;
    static MonsterDefinition Known(string id)
    {
        beasts??=new[]{"Hunt","World/Hollowdeep/Creatures","World/Cathedral/Creatures","Mimic"}.SelectMany(p=>Resources.LoadAll<MonsterDefinition>(p)).ToArray();
        return beasts.FirstOrDefault(m=>m && m.tribe.ToString()==id);
    }
    static string Resists(string title)
    {
        var v=VariantTuning.Live.table.FirstOrDefault(x=>x.title==title);
        return v==null || v.resists.Length==0?title+" (nothing)":title+" ("+string.Join(", ",v.resists.Select(x=>x.kind+(x.keep==0?" immune":" "+(1-x.keep).ToString("P0"))))+")";
    }
    string said="";
    // The caravan's fittings: bought at the guild, used at the dungeon caravan.
    // Phase X 24: build and use the camp's facilities (at the camp only), and look at what they hold.
    Vector2 campScroll;int campPage;
    void DrawCamp(Rect r,GUIStyle head,GUIStyle body)
    {
        var me=DungeonParty.Local<PlayerAttack>();
        var bag=me?me.GetComponent<Inventory>():null;
        bool camp=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="CampScene";
        float y=r.y;
        string[] pages={"Build","Warehouse","Trophies","Maps","Workshop"};
        for(int i=0;i<pages.Length;i++)if(GUI.Toggle(new Rect(r.x+i*110,y,104,24),campPage==i,pages[i],GUI.skin.button))campPage=i;
        y+=30;
        var view=new Rect(r.x,y,r.width,r.yMax-y-24);
        if(campPage==0)
        {
            GUI.Label(new Rect(r.x,y,r.width,22),camp?"Build at the camp":"Build when you are back at the camp",head);y+=26;
            foreach(var f in CampWorks.Facilities)
            {
                int l=CampWorks.Level(f.id);
                GUI.Label(new Rect(r.x,y,320,38),$"{f.name}  {l}/{f.gold.Length}\n{f.text}",body);
                if(camp && l<f.gold.Length && GUI.Button(new Rect(r.x+326,y+4,232,30),CampWorks.Cost(f.id),new GUIStyle(GUI.skin.button){fontSize=11,wordWrap=true}))CampWorks.Build(f.id,bag,out said);
                y+=40;
            }
        }
        else if(campPage==1)
        {
            if(CampWorks.Level("warehouse")==0){GUI.Label(view,"Build the supply warehouse to store things between expeditions.",body);}
            else
            {
                GUI.Label(new Rect(r.x,y,r.width,20),$"Stored {CampWorks.Warehouse.Count}/{CampWorks.WarehouseSlots}. Left: your pack, click to store. Right: the warehouse, click to take.",body);y+=24;
                campScroll=GUI.BeginScrollView(new Rect(r.x,y,r.width,r.yMax-y-24),campScroll,new Rect(0,0,r.width-20,Mathf.Max(bag?bag.items.Count:0,CampWorks.Warehouse.Count)*26));
                if(bag)for(int i=0;i<bag.items.Count;i++){var it=bag.items[i];if(it.definition && GUI.Button(new Rect(0,i*26,262,24),$"{it.definition.displayName} x{it.quantity}"+(it.equipped?" (worn)":""))){if(camp)CampWorks.Deposit(bag,i,out said);else said="Only at the camp.";}}
                for(int i=0;i<CampWorks.Warehouse.Count;i++){var s=CampWorks.Warehouse[i];if(GUI.Button(new Rect(276,i*26,262,24),$"{s.item} x{s.quantity}")){if(camp)CampWorks.Withdraw(bag,i,out said);else said="Only at the camp.";}}
                GUI.EndScrollView();
            }
        }
        else if(campPage==2)
            GUI.Label(view,CampWorks.Level("trophies")==0?"Build the trophy hall to show what you have done.":"Trophy hall\n\n"+(CampWorks.Trophies().Any()?string.Join("\n",CampWorks.Trophies()):"Nothing yet: fell a boss, carve ten of a kind, finish a campaign."),body);
        else if(campPage==3)
            GUI.Label(view,CampWorks.Level("maps")==0?"Build the map archive to keep your charts.":"Map archive\n\n"+string.Join("\n",CampWorks.Maps())+$"\n\nCreatures known: {Beasts.Count}.  Archive entries: {Archive.Count}.\nLayouts are only drawn as they are explored.",body);
        else
        {
            if(CampWorks.Level("workshop")==0){GUI.Label(view,"Build the equipment workshop to change the dye and trim of your gear.",body);}
            else
            {
                var look=Appearance.Saved.Copy();
                GUI.Label(new Rect(r.x,y,r.width,22),$"Dye: {Appearance.Dyes[look.dye].name}   Trim: {Appearance.Trims[look.trim].name}",body);y+=28;
                if(camp && GUI.Button(new Rect(r.x,y,170,28),"Next dye")){look.dye=(look.dye+1)%Appearance.Dyes.Length;Appearance.Keep(look,out said);}
                if(camp && GUI.Button(new Rect(r.x+180,y,170,28),"Next trim")){look.trim=(look.trim+1)%Appearance.Trims.Length;Appearance.Keep(look,out said);}
            }
        }
    }
    void DrawCaravan(Rect r,GUIStyle head,GUIStyle body)
    {
        var me=DungeonParty.Local<PlayerAttack>();
        var bag=me?me.GetComponent<Inventory>():null;
        bool guild=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="GuildScene";
        var zone=FindAnyObjectByType<CaravanZone>();
        bool atCaravan=zone && me && zone.IsPlayerInside(me.gameObject);
        float y=r.y;
        GUI.Label(new Rect(r.x,y,r.width,24),guild?"Fit out the caravan":atCaravan?"At the caravan":"The caravan (fit it out at the guild, use it at the dungeon)",head);y+=28;
        foreach(var f in CaravanWorks.Fittings)
        {
            int l=CaravanWorks.Level(f.id),max=f.prices.Length;
            GUI.Label(new Rect(r.x,y,330,36),$"{f.name}  {l}/{max}\n{f.text}",body);
            if(guild && l<max && GUI.Button(new Rect(r.x+340,y+4,200,28),$"Fit: {CaravanWorks.NextCost(f.id)}"))CaravanWorks.Buy(f.id,bag,out said);
            y+=40;
        }
        if(guild && CaravanWorks.SupplySlots>0)
        {
            GUI.Label(new Rect(r.x,y,r.width,20),$"Supplies packed {CaravanWorks.Packed.Count}/{CaravanWorks.SupplySlots}: {string.Join(", ",CaravanWorks.Packed)}",body);y+=22;
            for(int i=0;i<CaravanWorks.Supplies.Length;i++){var s=CaravanWorks.Supplies[i];if(GUI.Button(new Rect(r.x+i*184,y,178,26),$"{s.name} {s.price} g"))CaravanWorks.Pack(s.id,bag,out said);}
            y+=30;
        }
        if(atCaravan)
        {
            GUI.Label(new Rect(r.x,y,r.width,20),$"Cargo {zone.CargoWeight:0}/{CaravanWorks.Capacity:0} weight.   Treatment left today: {CaravanWorks.TreatmentLeft}",body);y+=22;
            if(GUI.Button(new Rect(r.x,y,134,26),"Treat wounds"))CaravanWorks.Treat(me.GetComponent<Health>(),out said);
            if(GUI.Button(new Rect(r.x+140,y,134,26),"Mend weapon"))CaravanWorks.Mend(bag,out said);
            if(GUI.Button(new Rect(r.x+280,y,134,26),"Brew Glowstone"))CaravanWorks.Brew(bag,null,false,out said);
            if(GUI.Button(new Rect(r.x+420,y,134,26),"Mana draught"))CaravanWorks.Brew(bag,me.GetComponent<CombatController>(),true,out said);
            y+=30;
        }
        GUI.Label(new Rect(r.x,y,r.width,40),said,body);
    }
    void DrawArchive(Rect r,GUIStyle head,GUIStyle body)
    {
        // Boss records (Phase X 132) head the archive.
        var bosses=BossVariants.Records.AllRecords.Select(BossVariants.Describe).ToList();
        if(Data.archive.Count==0 && bosses.Count==0){GUI.Label(r,"Nothing found yet.",body);return;}
        var groups=Data.archive.GroupBy(a=>a.Split(':')[0]).ToList();
        float bossHeight=bosses.Count==0?0:30+bosses.Sum(b=>18*b.Split('\n').Length+6);
        scroll=GUI.BeginScrollView(r,scroll,new Rect(0,0,r.width-20,bossHeight+groups.Sum(g=>30+18*g.Count())));
        float y=0;
        if(bosses.Count>0)
        {
            GUI.Label(new Rect(0,y,r.width-20,26),"Boss records",head);y+=28;
            foreach(var b in bosses){int n=b.Split('\n').Length;GUI.Label(new Rect(8,y,r.width-28,18*n),b,body);y+=18*n+6;}
        }
        foreach(var g in groups)
        {
            GUI.Label(new Rect(0,y,r.width-20,26),$"{g.Key} ({g.Count()})",head);y+=28;
            foreach(var e in g){GUI.Label(new Rect(12,y,r.width-32,18),e.Substring(e.IndexOf(':')+1).Trim(),body);y+=18;}
        }
        GUI.EndScrollView();
    }
}
