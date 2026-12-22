using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Section 37.13: the creatures of the expedition in progress, saved and loaded. For every den: how many it has sent and
// whether its site still stands. For every creature that has left a den: where it is, where its home is, its health, and
// the corpse rule's own record (HarvestRight: this life's damage from players and from everything else, who drew first
// blood, who struck last, whether the body has given its harvest) with the population record beside it (how it died, to
// whom, where). A body that was never touched by a player comes back as untouched as it was; one that was comes back
// harvestable; one already carved stays carved.
//
// Capture/Restore write and read the book as JSON; Store/Load keep it in PlayerPrefs under StorageKey, which SaveVault
// saves with the other stores. Restore lays the book over a world built again from the same seed (the same rooms and dens):
// it takes back the expedition id, so everything else keyed by it (AmbushLedger, the applied nights) still matches.
//
// What this does not do: the game has no way to take an expedition up again in the middle (Continue opens the camp, and a
// fresh plan is made on leaving it). This is the creature half of one. The plan, the loot on the floor and the traps'
// states (TrapLedger, in memory only) would have to be kept the same way before such a resume could be offered.
public static class CreatureSave
{
    public const string StorageKey="Dungeon.Creatures";
    public static bool Persist=true;
    [Serializable] public sealed class DenState
    {
        public string name="",kind="",leader="";
        public Vector3 at;
        public int count,sent,maximum;
        public bool addition,closed;
        public float trigger;
    }
    [Serializable] public sealed class SiteState{public string id="";public bool destroyed;public int health;}
    [Serializable] public sealed class Body
    {
        public string name="",den="",kind="";
        public int tribe;
        public Vector3 at,origin;
        public float yaw;
        public int health,maxHealth;
        public bool present,dead,harvested,addition,unique;
        // HarvestRight.
        public bool right;
        public int life=1,playerDamage,otherDamage;
        public string firstBy="",lastBy="";
        public bool playerKill,granted;
        // Population record.
        public string cause="",killedBy="",diedIn="";
        public bool killedByCreature;
        public int band,homeRoom=-1,room=-1;
    }
    [Serializable] public sealed class Book
    {
        public int version=1,seed,day;
        public string expedition="",destination="";
        public int feudDeaths,otherDeaths;
        public List<string> nights=new();
        public List<DenState> dens=new();
        public List<SiteState> sites=new();
        public List<Body> bodies=new();
    }
    public struct Report
    {
        public bool ok;public string why;
        public int dens,madeDens,living,corpses,records,eligible,skipped,sites,traps;
        public override string ToString()=>ok?$"{dens} dens ({madeDens} made again), {living} living and {corpses} dead bodies, {records} records without a body, {eligible} with a harvest right, {sites} sites destroyed, {skipped} skipped":"refused: "+why;
    }
    public static Report Last {get;private set;}
    static readonly string[] Folders={"Hunt/","World/Hollowdeep/Creatures/","World/Cathedral/Creatures/","Mimic/","Kista/"};
    // "Scavenger" or "Scavenger <variant id>".
    static MonsterDefinition Kind(string name)
    {
        if(string.IsNullOrEmpty(name))return null;
        int cut=name.IndexOf(' ');
        string root=cut<0?name:name.Substring(0,cut);
        MonsterDefinition def=null;
        foreach(var f in Folders){def=Resources.Load<MonsterDefinition>(f+root);if(def)break;}
        return def && cut>=0?CreatureVariants.Make(def,name.Substring(cut+1)):def;
    }
    public static Book Take(KistaWorld world)
    {
        var book=new Book();
        if(!world || world.plan==null)return book;
        PopulationLedger.Census(true);
        book.seed=world.plan.seed;book.day=world.plan.day;book.expedition=world.plan.expedition??"";book.destination=world.plan.destination??"";
        book.feudDeaths=PopulationLedger.FeudDeaths;book.otherDeaths=PopulationLedger.OtherDeaths;
        foreach(var n in PopulationLedger.AppliedNights)book.nights.Add(n);
        foreach(var den in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!den.monster)continue;
            book.dens.Add(new DenState{name=den.name,kind=den.monster.name,leader=den.leader?den.leader.name:"",at=den.transform.position,
                count=den.Closed?den.count+den.Cancelled:den.count,sent=den.Sent,maximum=den.maximum,addition=den.addition,closed=den.Closed,trigger=den.triggerDistance});
        }
        foreach(var s in DenSite.All)if(s)book.sites.Add(new SiteState{id=s.id,destroyed=s.Destroyed,health=s.Life?s.Life.CurrentHealth:0});
        foreach(var rec in PopulationLedger.Actors)
        {
            var b=rec.actor;
            var body=new Body{name=rec.name,den=rec.groupName,tribe=(int)rec.tribe,kind=b && b.data?b.data.name:rec.tribe.ToString(),present=b,
                at=b?b.transform.position:rec.position,origin=b?b.Origin:rec.den,yaw=b?b.transform.eulerAngles.y:0,
                health=b?b.Life.CurrentHealth:rec.health,maxHealth=b?b.Life.maxHealth:rec.maxHealth,
                dead=rec.dead || b && b.Life.IsDead,harvested=rec.harvested,addition=rec.addition,unique=rec.unique,
                cause=rec.cause,killedBy=rec.killedBy,diedIn=rec.diedIn,killedByCreature=rec.killedByCreature,band=rec.band,homeRoom=rec.homeRoom,room=rec.room,
                playerDamage=rec.playerDamage,life=rec.life};
            var right=b?KillCredit.Of(b.Life):null;
            if(right)
            {
                body.right=true;body.life=right.life;body.playerDamage=right.playerDamage;body.otherDamage=right.otherDamage;
                body.firstBy=right.firstBy;body.lastBy=right.lastBy;body.playerKill=right.playerKill;body.granted=right.granted;
            }
            book.bodies.Add(body);
        }
        return book;
    }
    public static string Capture(KistaWorld world)=>JsonUtility.ToJson(Take(world));
    public static void Store(KistaWorld world){if(!Persist || !Application.isPlaying || !world || world.plan==null || ExpeditionSave.Resuming)return;PlayerPrefs.SetString(StorageKey,Capture(world));}
    public static bool Stored=>PlayerPrefs.HasKey(StorageKey) && PlayerPrefs.GetString(StorageKey).Length>2;
    public static void Clear(){PlayerPrefs.DeleteKey(StorageKey);}
    public static Report Load(KistaWorld world)=>Stored?Restore(world,PlayerPrefs.GetString(StorageKey)):new Report{why="nothing stored"};

    // Lays a saved book over a world built again from the same seed. The world's own first creatures are put away (they are
    // the ones the book describes), every den is told what it had sent, and each saved creature stands where it stood with
    // the health and the record it had.
    public static Report Restore(KistaWorld world,string json)
    {
        var report=new Report();
        Book book=null;
        try{book=JsonUtility.FromJson<Book>(json);}catch(Exception){}
        if(book==null || book.version!=1){report.why="unreadable";return Last=report;}
        if(!world || world.plan==null){report.why="no dungeon";return Last=report;}
        if(book.seed!=world.plan.seed || book.destination!=(world.plan.destination??"") || book.day!=world.plan.day)
        {report.why=$"another dungeon (saved seed {book.seed} day {book.day} {book.destination}; this is seed {world.plan.seed} day {world.plan.day} {world.plan.destination})";return Last=report;}
        // The books are opened again under the saved expedition's name, on the dens as the plan made them.
        world.plan.expedition=book.expedition;
        foreach(var m in UnityEngine.Object.FindObjectsByType<MonsterBrain>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!m.data || !m.data.executable && m.data.hp>=500 || m.data.tribe is Tribe.Colossus or Tribe.SeaBishop || m.data.tribe==Tribe.Mimic)continue;
            m.gameObject.SetActive(false);UnityEngine.Object.Destroy(m.gameObject);
        }
        PopulationLedger.Census(true);
        var dens=new Dictionary<string,HuntSpawner>();
        foreach(var den in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(!dens.ContainsKey(den.name))dens[den.name]=den;
        foreach(var s in book.dens)
        {
            if(!dens.TryGetValue(s.name,out var den))
            {
                var kind=Kind(s.kind);
                if(!kind){report.skipped++;continue;}
                den=HuntSpawner.Place(kind.tribe,s.at,world.transform);
                den.monster=kind;den.leader=Kind(s.leader);den.name=s.name;den.addition=s.addition;den.delay=.4f;
                dens[s.name]=den;report.madeDens++;
            }
            den.count=s.count;den.maximum=Mathf.Max(den.maximum,s.maximum);den.triggerDistance=s.trigger;
            den.Resume(s.sent,false);
            report.dens++;
        }
        PopulationLedger.Census(true);
        foreach(var s in book.sites)
        {
            var site=DenSite.Find(s.id);
            if(!site)continue;
            if(s.destroyed){site.Ruin(false);report.sites++;}
            else if(site.Life && s.health>0)site.Life.ConfigureState(site.Life.maxHealth,s.health,false);
        }
        foreach(var s in book.dens)if(s.closed && dens.TryGetValue(s.name,out var den))den.Resume(s.sent,true);
        var settle=new List<(MonsterBrain brain,Body body)>();
        foreach(var b in book.bodies)
        {
            dens.TryGetValue(b.den,out var den);
            var saved=new ActorRecord{name=b.name,tribe=(Tribe)b.tribe,group=den?den.GetInstanceID():0,groupName=b.den,band=b.band,homeRoom=b.homeRoom,room=b.room,den=b.origin,
                position=b.at,health=b.health,maxHealth=b.maxHealth,addition=b.addition,unique=b.unique,dead=b.dead,harvested=b.harvested,
                killedBy=b.killedBy,killedByCreature=b.killedByCreature,cause=b.cause,diedIn=b.diedIn,playerDamage=b.playerDamage,life=b.life};
            // The one of a kind that leaves a body to carve where its fixture stood: a mimic the player killed. The
            // rebuilt one in its disguise is taken away by its lure (MimicLure.Restore); this is the body.
            bool mimicBody=b.unique && b.dead && b.present && (Tribe)b.tribe==Tribe.Mimic;
            if(b.unique && !mimicBody){report.skipped++;continue;}
            if(!b.present){PopulationLedger.Restore(saved,null);report.records++;continue;}
            var kind=Kind(b.kind);
            if(!kind || !kind.prefab){report.skipped++;continue;}
            var brain=CreatureVariants.Spawn(kind,b.at,Quaternion.Euler(0,b.yaw,0),den?den.transform:world.transform);
            if(!brain){report.skipped++;continue;}
            brain.name=b.name;
            // Before its first frame: it wakes with the health it had, or dead.
            brain.Life.ConfigureState(Mathf.Max(1,b.maxHealth),b.dead?0:Mathf.Max(1,b.health),false);
            if(b.right)
            {
                if(!brain.TryGetComponent<HarvestRight>(out var right))right=brain.gameObject.AddComponent<HarvestRight>();
                right.Restore(b.life,b.playerDamage,b.otherDamage,b.firstBy,b.lastBy,b.playerKill,b.granted,b.dead);
                if(right.Eligible)report.eligible++;
            }
            if(den)den.Adopt(brain);
            PopulationLedger.Restore(saved,brain);
            if(b.dead)report.corpses++;else report.living++;
            settle.Add((brain,b));
        }
        PopulationLedger.RestoreCounters(book.feudDeaths,book.otherDeaths,book.nights);
        world.StartCoroutine(Settle(settle));
        report.ok=true;
        // The traps of the same expedition, as they were left (TrapSave, beside this save).
        report.traps=TrapSave.Load(world);
        Debug.Log("Creature save restored: "+report);
        return Last=report;
    }
    // After each body's first frame (which takes where it stands as its home): its real home, to walk back to.
    static IEnumerator Settle(List<(MonsterBrain brain,Body body)> list)
    {
        yield return null;yield return null;
        foreach(var (brain,body) in list)
        {
            if(!brain || body.dead)continue;
            if((brain.Origin-body.origin).sqrMagnitude>.04f)brain.Station(body.origin);
        }
        Settled++;
    }
    public static int Settled {get;private set;}
}
