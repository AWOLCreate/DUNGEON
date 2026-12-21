using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// EcologyCheck (DungeonScene):
//   -executeMethod EcologyCheck.Save    section 37.13: creatures and who earned each body, through the save vault and back
//   -executeMethod EcologyCheck.Sites   section 51D: dens, nests, crypts and altars reducing reinforcements; habitat dens;
//                                       50.16 each arrival exclusion on its own; 50.17 path validation; 37.15 quota credit
public static partial class EcologyCheck
{
    static MonsterBrain Named(string name)=>Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).FirstOrDefault(m=>m.name==name);
    static void Quiet(Vector3 mid)
    {
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))if(Flat(den.transform.position,mid)<48)den.enabled=false;
    }
    sealed class Was{public bool dead,eligible;public int health,player,other,life;public string first="";public Vector3 at,origin;}
    static string Why(MonsterBrain m)
    {
        if(!m)return "no body";
        var c=m.GetComponent<Carvable>();var cc=p.GetComponent<CombatController>();
        return $"carvable {(bool)c}, ready {c && c.Ready}, entitled {c && c.Entitled}, left {(c?c.RemainingCarves:-1)}, state {m.State}, player may interact {cc && cc.CanInteract}, player alive {!hp.IsDead}, harvest rows {m.data.harvest.Length}";
    }
    static Was Note(MonsterBrain m)
    {
        var r=KillCredit.Of(m.Life);
        return new Was{dead=m.Life.IsDead,health=m.Life.CurrentHealth,eligible=r && r.Eligible,player=r?r.playerDamage:0,other=r?r.otherDamage:0,life=r?r.life:1,first=r?r.firstBy:"",at=m.transform.position,origin=m.Origin};
    }
    static IEnumerator<object> SaveRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        int seed=plan.seed;string expedition=plan.expedition;
        KinTuning.Live.enabled=false;
        PopulationLedger.Force=SimTier.Full;
        foreach(var t in Object.FindObjectsByType<TrapVariant>(FindObjectsSortMode.None))Object.Destroy(t.gameObject);
        foreach(var t in Object.FindObjectsByType<DungeonTrap>(FindObjectsSortMode.None))Object.Destroy(t.gameObject);
        int room=Arena(world,out var mid,out var f,out var r,out float reach);
        var away=RoomGraph.Position(0);
        Quiet(mid);
        yield return null;
        Vector3 P(int i)=>mid+r*(i-2.5f)*2.4f-f*1.5f;
        // d: killed by the player and carved before the save.
        Put(mid+f*6,Yaw(-f));
        var d=Place(world,"Scavenger",P(3));d.name="Save carved";
        yield return null;yield return null;
        d.Life.ReceiveHit(Blow(p.transform,d,9999));
        foreach(var _ in Wait(3.4f))yield return null;
        foreach(var _ in Carve(d,mid.y))yield return null;
        int carvedFor=carveGot;
        foreach(var item in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(Flat(item.transform.position,mid)<reach+3 && !item.Claimed)Object.Destroy(item.gameObject);
        Put(away,0);
        yield return null;
        // a: killed by the player, left lying. b: wounded by the player, alive. c: dead untouched. e: a den's own creature,
        // untouched, away from where it started. f: hurt by another creature only.
        var a=Place(world,"Scavenger",P(0));a.name="Save killed";
        var b=Place(world,"Hound",P(1));b.name="Save wounded";
        var c0=Place(world,"Scavenger",P(2));c0.name="Save untouched dead";
        var den=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Where(x=>x.name.Contains("Watch") && !x.addition && x.monster && x.count>x.Sent).OrderBy(x=>Flat(x.transform.position,mid)).FirstOrDefault();
        int pendingBefore=den?den.count-den.Sent:0;string denName=den?den.name:"";
        var e=den?den.SendTo(P(4),Quaternion.LookRotation(f)):null;if(e)e.name="Save den creature";
        var g=Place(world,"Brute",P(5));g.name="Save bitten";
        yield return null;yield return null;
        b.Life.ConfigureState(200,200,false);g.Life.ConfigureState(400,400,false);
        a.Life.ReceiveHit(Blow(p.transform,a,9999));
        b.Life.ReceiveHit(Blow(p.transform,b,30));
        using(KillCredit.Environment())c0.Life.TakeDamage(99999);
        g.Life.ReceiveHit(Blow(b.transform,g,25));
        if(e)e.Station(P(4)+f*4);
        foreach(var _ in Wait(4))yield return null;
        // A den site is destroyed, and a night passes.
        var site=DenSite.All.Where(s=>s && s.den && s.den!=den && !s.Destroyed).OrderBy(s=>s.id).FirstOrDefault();
        string siteId=site?site.id:"";string siteDen=site?site.den.name:"";
        if(site)site.Life.TakeDamage(99999);
        bool night=PopulationLedger.Night(world);string nightId=PopulationLedger.NightId(world);
        yield return null;
        PopulationLedger.Census(true);
        var was=new Dictionary<string,Was>{{"a",Note(a)},{"b",Note(b)},{"c",Note(c0)},{"g",Note(g)}};
        if(e)was["e"]=Note(e);
        int living=PopulationLedger.Living,dead=PopulationLedger.Dead,initial=PopulationLedger.Initial,sent=den?den.Sent:0,pending=den?den.count-den.Sent:0;
        var carvedRecord=PopulationLedger.Actors.FirstOrDefault(x=>x.name=="Save carved");
        Ok(e && site && night && carvedFor>0 && was["a"].dead && was["a"].eligible && !was["b"].dead && was["b"].player>0 && was["c"].dead && !was["c"].eligible && was["g"].other>0 && was["g"].player==0 && carvedRecord!=null && carvedRecord.harvested,
            $"before the save: one body killed by the player ({was["a"].player} of his damage), one creature wounded by him and alive ({was["b"].player} damage, {was["b"].health} health), one dead untouched ({was["c"].other} from the world), one bitten by a Hound only ({was["g"].other}), one carved already ({carvedFor} items), a den's own creature sent out ({(den?den.name:"no den")}: sent {sent}, {pending} to come), the site {siteId} destroyed, night {nightId} applied; books {living} living, {dead} dead of {initial}");
        // Through the vault: the store is written to the save file with the others and read back from the file.
        CreatureSave.Store(world);
        string folder=Path.Combine(Path.GetTempPath(),"DungeonEcologySave");
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        Directory.CreateDirectory(folder);
        bool wasOn=SaveVault.Enabled;SaveVault.FolderOverride=folder;SaveVault.Enabled=true;
        // PlayerPrefs is one store for every Unity copy of this project on the machine: another worker's trial can write its
        // own dungeon's book between the two lines below. The trial writes again until the file holds this dungeon's book.
        bool saved=false;SaveVault.SaveFile file=null;SaveVault.Entry entry=null;int tries=0;
        for(;tries<6;)
        {
            tries++;
            CreatureSave.Store(world);
            saved=SaveVault.Save("ecology check");
            file=saved && File.Exists(SaveVault.MainPath)?JsonUtility.FromJson<SaveVault.SaveFile>(File.ReadAllText(SaveVault.MainPath)):null;
            entry=file?.prefs.FirstOrDefault(x=>x.key==CreatureSave.StorageKey);
            if(entry!=null && entry.value.Contains(expedition))break;
        }
        if(tries>1)Debug.Log($"ECO data the creature store was overwritten from outside this editor {tries-1} time(s) while saving; written again");
        long size=saved?new FileInfo(SaveVault.MainPath).Length:0;
        SaveVault.FolderOverride=null;SaveVault.Enabled=wasOn;
        string json=entry?.value??"";
        var book=json.Length>0?JsonUtility.FromJson<CreatureSave.Book>(json):null;
        Ok(saved && book!=null && book.expedition==expedition && book.bodies.Count>=6 && book.dens.Count>0,
            $"the save vault writes the creature store with the rest ({SaveVault.LastResult}; file {size} bytes; the store {json.Length} characters: {(book!=null?book.bodies.Count:0)} creatures, {(book!=null?book.dens.Count:0)} dens, {(book!=null?book.sites.Count:0)} sites)");
        CreatureSave.Clear();
        if(book==null)yield break;
        // The dungeon is torn down and built again from the same seed.
        SceneManager.LoadScene("DungeonScene");
        yield return null;yield return null;
        foreach(var _ in FindPlayer(true))yield return null;
        hp.Invulnerable=true;
        for(int i=0;i<900 && (!RoomGraph.Ready || KistaWorld.Live==world);i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        var again=KistaWorld.Live;
        foreach(var t in Object.FindObjectsByType<TrapVariant>(FindObjectsSortMode.None))Object.Destroy(t.gameObject);
        foreach(var t in Object.FindObjectsByType<DungeonTrap>(FindObjectsSortMode.None))Object.Destroy(t.gameObject);
        KinTuning.Live.enabled=false;PopulationLedger.Force=SimTier.Full;
        Quiet(mid);
        Put(away,0);
        Ok(again && again!=world && again.plan.seed==seed && again.plan.expedition!=expedition && !Named("Save killed") && !Named("Save wounded"),
            $"the dungeon is torn down and built again from seed {seed}: a new world with none of those creatures in it (its own expedition id until the save is laid over it)");
        var other=CreatureSave.Restore(again,json.Replace("\"seed\":"+seed,"\"seed\":"+(seed+1)));
        Ok(!other.ok && again.plan.expedition!=expedition,$"a save of another dungeon is refused and changes nothing ({other})");
        var report=CreatureSave.Restore(again,json);
        yield return null;yield return null;yield return null;
        foreach(var _ in Wait(1))yield return null;
        PopulationLedger.Census(true);
        var den2=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).FirstOrDefault(x=>denName!="" && x.name==denName);
        Ok(report.ok && again.plan.expedition==expedition && PopulationLedger.Applied(nightId) && PopulationLedger.Living==living && PopulationLedger.Dead==dead && PopulationLedger.Initial==initial,
            $"loaded: {report}; the expedition is the saved one, its night is not applied twice ({PopulationLedger.Applied(nightId)}), and the books read as they did ({PopulationLedger.Living} living, {PopulationLedger.Dead} dead of {PopulationLedger.Initial}; before {living}, {dead} of {initial})");
        Ok(den2 && den2.Sent==sent && den2.count-den2.Sent==pending && Named("Save den creature") && Named("Save den creature").transform.parent==den2.transform,
            $"the den has still sent {(den2?den2.Sent:-1)} and has {(den2?den2.count-den2.Sent:-1)} to come (before: {sent} and {pending}; {pendingBefore} at the start): its creature is not made twice");
        var site2=DenSite.Find(siteId);var siteDen2=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).FirstOrDefault(x=>x.name==siteDen);
        Ok(site2 && site2.Destroyed && siteDen2 && siteDen2.Closed && siteDen2.Pending==0,$"the destroyed site {siteId} is still destroyed and its den still sends nothing ({(siteDen2?siteDen2.Pending:-1)} to come)");
        // The living, with the player nowhere near.
        var b2=Named("Save wounded");var e2=Named("Save den creature");var g2=Named("Save bitten");
        var nb=b2?Note(b2):new Was();var ne=e2?Note(e2):new Was();var ng=g2?Note(g2):new Was();
        Ok(b2 && !nb.dead && nb.health==was["b"].health && nb.player==was["b"].player && nb.first==was["b"].first && nb.life==was["b"].life && Flat(nb.at,was["b"].at)<6,
            $"the wounded Hound is alive about where it was (it has wandered {Flat(nb.at,was["b"].at):0.0} m off) with {nb.health} health and the player's {nb.player} damage on its record, first blood '{nb.first}' (saved: {was["b"].health}, {was["b"].player}, '{was["b"].first}')");
        Ok(e2 && !ne.dead && ne.health==was["e"].health && !ne.eligible && Flat(e2.Origin,was["e"].origin)<.5f,
            $"the den's untouched creature is alive with {ne.health} health, no right on it, and its home is where it was ({Flat(e2?e2.Origin:Vector3.zero,was["e"].origin):0.0} m off; it stands {Flat(ne.at,was["e"].at):0.0} m from where it was saved)");
        Ok(g2 && !ng.dead && ng.health==was["g"].health && ng.other==was["g"].other && ng.player==0 && !ng.eligible,
            $"the Brute a Hound bit keeps that on its record as nobody's ({ng.other} from others, {ng.player} from players; health {ng.health}): no right");
        // Killed after the load by the world alone: what the player did before the save still counts, and only that.
        using(KillCredit.Environment()){if(b2)b2.Life.TakeDamage(99999);if(e2)e2.Life.TakeDamage(99999);}
        if(g2)Object.Destroy(g2.gameObject);
        foreach(var _ in Wait(3.6f))yield return null;
        var a2=Named("Save killed");var c2=Named("Save untouched dead");
        var na=a2?Note(a2):new Was();var nc=c2?Note(c2):new Was();
        Put(mid+f*6,Yaw(-f));
        // The scene was loaded again under the trial, and a panel is left open over the player by that; it would hold any carve.
        var cc2=p.GetComponent<CombatController>();bool panel=cc2.MenuOpen;
        if(panel)typeof(CombatController).GetProperty("MenuOpen").GetSetMethod(true).Invoke(cc2,new object[]{false});
        Debug.Log($"ECO data after the reload a menu was open over the player: {panel} (journal open {Object.FindObjectsByType<ExpeditionJournal>(FindObjectsSortMode.None).Length})");
        string whyA=Why(a2);bool aThere=a2;
        foreach(var _ in Carve(a2,mid.y))yield return null;
        bool aBegan=carveBegan;int aGot=carveGot;
        Ok(aThere && na.dead && na.eligible && na.player==was["a"].player && aBegan && aGot>0,$"37.13 killed by the player before the save: its body lies there after the load, still his ({na.player} damage on record), and is carved for {aGot} item(s) (began {aBegan}; {whyA}; {carveNote})");
        foreach(var _ in Carve(c2,mid.y))yield return null;
        Ok(c2 && nc.dead && !nc.eligible && nc.other==was["c"].other && !carveBegan && carveGot==0,$"37.13 dead untouched before the save: after the load it still gives nothing (carve refused: {!carveBegan}, items {carveGot}; {nc.other} from the world on record)");
        string whyB=Why(b2);bool bDead=b2 && b2.Life.IsDead;
        foreach(var _ in Carve(b2,mid.y))yield return null;
        Ok(bDead && carveBegan && carveGot>0,$"37.13 wounded by the player before the save and killed by the world after the load: harvestable, for {carveGot} item(s) (this life's damage came back with it; began {carveBegan}; {whyB}; {carveNote})");
        foreach(var _ in Carve(e2,mid.y))yield return null;
        Ok(e2 && e2.Life.IsDead && !carveBegan && carveGot==0,$"37.13 untouched before the save and killed by the world after the load: nothing (carve refused: {!carveBegan})");
        var carved2=PopulationLedger.Actors.Where(x=>x.name=="Save carved").ToList();
        Ok(!Named("Save carved") && carved2.Count==1 && carved2[0].dead && carved2[0].harvested && carved2[0].playerDamage>0,
            $"37.13 carved before the save: no body comes back to be carved twice; its record stays on the books as harvested (records {carved2.Count}, harvested {(carved2.Count>0 && carved2[0].harvested)})");
        Put(away,0);
        PopulationLedger.Force=null;KinTuning.Live.enabled=true;
    }

    static IEnumerator<object> SitesRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        var original=EcologyTuning.Live;var tuning=Object.Instantiate(original);EcologyTuning.Swap(tuning);
        var away=RoomGraph.Position(0);
        PopulationLedger.Census(true);
        // ---- Habitat: who keeps which room.
        var dens=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None).Where(x=>x.name.Contains("Watch") && x.monster).ToList();
        var fresh=new[]{Tribe.Skeleton,Tribe.Spider,Tribe.Knight,Tribe.Bat};
        var kept=dens.Where(x=>fresh.Contains(x.monster.tribe)).ToList();
        Data($"SITES seed {plan.seed}: themes {string.Join(", ",plan.rooms.Skip(1).GroupBy(x=>x.theme).Select(x=>x.Key+" "+x.Count()))}");
        foreach(var line in DenRules.HabitatLog)Data("SITES habitat "+line);
        Data($"SITES dens by kind: {string.Join(", ",dens.GroupBy(x=>x.monster.title).Select(x=>x.Key+" "+x.Sum(y=>y.count)))}; sites: {string.Join(", ",DenSite.All.GroupBy(x=>x.Title).Select(x=>x.Key+" "+x.Count()))}");
        Ok(kept.Count==DenRules.Habitats && kept.Count>0,
            $"habitat: {kept.Count} of {dens.Count} room dens are kept by the kind the room calls for ({string.Join(", ",kept.Select(x=>x.name+": "+x.count+" "+x.monster.title+(x.leader?" under a "+x.leader.title:"")))})");
        var sites=DenSite.All.Where(s=>s && s.den).OrderBy(s=>s.kind==DenKind.Crypt || s.kind==DenKind.Nest?0:1).ThenBy(s=>s.id).ToList();
        Ok(sites.Count>0 && sites.Count==DenRules.Sites && sites.All(s=>s.Life && !s.Life.IsDead && Flat(s.transform.position,s.den.transform.position)<7),
            $"den sites: {sites.Count} stand beside their dens ({string.Join(", ",sites.GroupBy(s=>s.Title).Select(x=>x.Count()+" "+x.Key))}), each with {tuning.spawn.siteHealth} health");
        if(sites.Count==0)yield break;
        // ---- Its own den.
        var site=sites[0];var den=site.den;int band=site.band;
        int pendingAll=PopulationLedger.Pending,initial=PopulationLedger.Initial,denPending=den.Pending,total=DenSite.Total(band);
        bool entrance=PopulationLedger.Entrance(plan,site.room);
        Put(site.transform.position+site.transform.forward*2.2f,Yaw(-site.transform.forward));
        den.enabled=false;   // the player is beside it for the blows: its creatures are counted, not fought
        yield return null;
        site.Life.ReceiveHit(new CombatImpact(p.transform,site.transform.position+Vector3.up*.6f,"Test","Box",tuning.spawn.siteHealth-20,0,0));
        yield return null;
        bool stood=!site.Destroyed && site.Life.CurrentHealth==20;
        site.Life.ReceiveHit(new CombatImpact(p.transform,site.transform.position+Vector3.up*.6f,"Test","Box",40,0,0));
        yield return null;yield return null;
        den.enabled=true;
        PopulationLedger.Census(true);
        Ok(stood && site.Destroyed && den.Closed && den.Pending==0 && den.Cancelled==denPending && PopulationLedger.Pending==pendingAll-denPending && PopulationLedger.Initial==initial,
            $"51D: the {site.Title} at {plan.rooms[site.room].id} stands a blow ({tuning.spawn.siteHealth-20} of {tuning.spawn.siteHealth}) and falls to the next; its den, which had {denPending} still to send, sends none of them (cancelled {den.Cancelled}); creatures yet to come in the dungeon {pendingAll} -> {PopulationLedger.Pending}, the day's initial figure unchanged ({initial})");
        foreach(var _ in Wait(3))yield return null;
        int came=den.Sent;
        var standing=sites.FirstOrDefault(s=>!s.Destroyed && s.den.Pending>0 && s.den.triggerDistance>0 && s.band!=band);string denState="";
        int cameThere=0;
        if(standing)
        {
            Put(standing.den.transform.position+standing.transform.forward*5,0);
            for(float until=Time.time+20;Time.time<until && cameThere==0;){cameThere=standing.den.Sent;yield return null;}
            denState=$"{standing.den.name}: enabled {standing.den.enabled}, count {standing.den.count}, sent {standing.den.Sent}, trigger {standing.den.triggerDistance}, delay {standing.den.delay}, enemies off {(RunManager.Instance && RunManager.Instance.EnemiesTemporarilyDisabled)}";
        }
        Ok(came==0 && cameThere>0,$"51D: the player stands 2 m from the fallen {site.Title} for 3 s and nothing comes out of its den ({came}); beside a den whose site stands, its creatures come ({cameThere}; {denState})");
        Put(away,0);
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None)){m.gameObject.SetActive(false);Object.Destroy(m.gameObject);}
        yield return null;
        // ---- The region.
        float share=DenSite.Share(band);
        bool wayIn=plan.rooms[site.room].theme is "Ossuary" or "Den" && site.room!=plan.last;
        Ok(Mathf.Abs(share-(1-tuning.replenish.siteShare/total))<.001f && (!wayIn || entrance && !PopulationLedger.Entrance(plan,site.room)),
            $"51D: band {band} keeps {DenSite.Standing(band)} of {total} sites, so its reinforcements fall to {share:0.00} of what they were (siteShare {tuning.replenish.siteShare}); the room was a way in for reinforcements: {entrance}, and is now: {PopulationLedger.Entrance(plan,site.room)}");
        foreach(var s in sites.Where(s=>s.band==band && !s.Destroyed).ToList())s.Life.TakeDamage(99999);
        yield return null;
        tuning.replenish.enabled=true;tuning.replenish.regionCooldown=0;tuning.replenish.clearedProtection=0;
        PopulationLedger.Census(true);
        var region=PopulationLedger.Region(band);
        int have=region.living+region.pending,full=PopulationLedger.Target(region.initial,plan.day),cut=Mathf.FloorToInt(full*DenSite.Share(band)+.001f);
        int sentBefore=region.dayAdded+region.nightAdded;
        PopulationLedger.Evaluate(world);
        string with=region.lastVerdict;int sentWith=region.dayAdded+region.nightAdded-sentBefore;
        tuning.replenish.siteShare=0;
        PopulationLedger.Evaluate(world);
        string without=region.lastVerdict;int sentWithout=region.dayAdded+region.nightAdded-sentBefore-sentWith;
        tuning.replenish.siteShare=original.replenish.siteShare;tuning.replenish.enabled=false;
        Ok(have<full && (have>=cut?with=="at target" && sentWith==0:true) && without!="at target",
            $"51D with the replenishment experiment switched on: every site in band {band} destroyed, the region has {have} of an initial {region.initial}; it is filled back up to {cut} (not {full}), verdict '{with}' ({sentWith} sent to it). The same region with the sites not counted: '{without}' ({sentWithout} sent to it)");

        // ---- Section 50.16: each exclusion on its own; 50.17: the path check.
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None)){m.gameObject.SetActive(false);Object.Destroy(m.gameObject);}
        foreach(var x in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))x.enabled=false;
        yield return null;
        int room=-1;Vector3 at=default,clearDir=default;
        for(int i=plan.rooms.Count-1;i>0 && room<0;i--)
        {
            if(plan.rooms[i].azure || !Level(RoomGraph.Position(i)) || Flat(RoomGraph.Position(i),away)<60)continue;
            Put(away,0);PopulationLedger.Census(true);
            if(PopulationLedger.Refusal(world,i,out _,out _)!="")continue;
            var centre=world.Rooms[i].position;
            foreach(var dir in new[]{world.Rooms[i].forward,-world.Rooms[i].forward,world.Rooms[i].right,-world.Rooms[i].right})
                if(Level(centre+dir*7) && !Physics.Linecast(centre+dir*7+Vector3.up*1.6f,centre+Vector3.up*1.2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){room=i;at=centre;clearDir=dir;break;}
        }
        Ok(room>0,room>0?$"a room nothing rules out with everyone away: {plan.rooms[room].id} ({plan.rooms[room].theme}), {Flat(at,away):0} m from the player":"no room clear of every exclusion");
        if(room<=0)yield break;
        int checkedBefore=PopulationLedger.PathsChecked;
        string clear=PopulationLedger.Refusal(world,room,out var kind,out var spot);
        float walk=Along(spot,away,out _);
        Ok(clear=="" && PopulationLedger.PathsChecked==checkedBefore+1 && walk>0 && !PopulationLedger.Walkable(spot+Vector3.up*40,away) && PopulationLedger.PathsRefused>0,
            $"50.17: an arrival is allowed only after a complete walk from the spot to the gate is found ({walk:0} m here, checked {PopulationLedger.PathsChecked-checkedBefore} time(s)); a spot with no floor under it is refused ({PopulationLedger.PathsRefused} refused)");
        // Behind a stationary player.
        Put(at+clearDir*7,Yaw(clearDir));
        foreach(var _ in Wait(1.5f))yield return null;
        PopulationLedger.Census(true);
        string behind=PopulationLedger.Refusal(world,room,out _,out _);
        Ok(behind.StartsWith("a player within"),$"50.16 behind a stationary player: he stands still 7 m from the spot with his back to it: '{behind}'");
        tuning.replenish.playerDistance=3;
        string seen=PopulationLedger.Refusal(world,room,out _,out _);
        Put(at+clearDir*7,Yaw(-clearDir));PopulationLedger.Census(true);
        string seenFacing=PopulationLedger.Refusal(world,room,out _,out _);
        Ok(seen=="entrance in a player's sight" && seenFacing==seen,$"50.16 in sight: with the distance rule shrunk to 3 m, a clear line from his eyes still rules it out, facing it or facing away ('{seenFacing}', '{seen}')");
        tuning.replenish.playerDistance=original.replenish.playerDistance;
        Put(away,0);PopulationLedger.Census(true);
        // Inside geometry.
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.name="Sites block";
        block.transform.position=at+Vector3.up*1.6f;block.transform.localScale=new Vector3(13,3,13);
        Physics.SyncTransforms();yield return null;
        string solid=PopulationLedger.Refusal(world,room,out _,out _);
        Object.Destroy(block);yield return null;Physics.SyncTransforms();
        Ok(solid=="no clear floor at the entrance",$"50.16 in geometry: the spot filled with stone: '{solid}'");
        // Safe areas.
        var zone=Object.FindAnyObjectByType<CaravanZone>();bool made=!zone;
        if(made)zone=new GameObject("Sites caravan").AddComponent<CaravanZone>();
        var zoneWas=zone.transform.position;zone.transform.position=at+clearDir*3;
        string safe=PopulationLedger.Refusal(world,room,out _,out _);
        zone.transform.position=zoneWas;if(made)Object.Destroy(zone.gameObject);
        Ok(safe=="entrance by the caravan",$"50.16 safe areas: the caravan standing 3 m from the spot: '{safe}' (kept clear for {NightProwlers.CaravanClear} m)");
        // An active encounter.
        var fighter=Place(world,"Scavenger",at+clearDir*2);
        yield return null;yield return null;
        fighter.Alert(p.transform,at);
        yield return null;
        PopulationLedger.Census(true);
        bool hunting=fighter.Target;
        string busy=PopulationLedger.Refusal(world,room,out _,out _);
        Ok(hunting && busy=="an encounter at the entrance",$"50.16 active encounter: a Scavenger in the room with a quarry (the player, {Flat(p.transform.position,at):0} m away and out of sight): '{busy}'");
        Object.Destroy(fighter.gameObject);yield return null;
        PopulationLedger.Census(true);
        string after=PopulationLedger.Refusal(world,room,out _,out _);
        Ok(after=="",$"with each of those gone the same spot is allowed again ('{after}')");

        // ---- Section 37.15: no quota credit for a body nobody earned.
        var tracker=Object.FindAnyObjectByType<ContractTracker>();
        var struck=tracker?(System.Collections.IDictionary)typeof(ContractTracker).GetField("struck",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(tracker):null;
        var hit=typeof(ContractTracker).GetMethod("Hit",BindingFlags.NonPublic|BindingFlags.Instance);
        var trapped=Place(world,"Scavenger",at+clearDir*2);var slain=Place(world,"Scavenger",at-clearDir*2);
        yield return null;yield return null;
        int lootBefore=Loot();
        using(KillCredit.Environment())trapped.Life.TakeDamage(99999);
        // The player's blow as his weapon reports it (CombatController.Hit is what the contract tracker listens to).
        slain.Life.ReceiveHit(Blow(p.transform,slain,9999));
        if(tracker && hit!=null)hit.Invoke(tracker,new object[]{slain.Life,9999});
        foreach(var _ in Wait(3.6f))yield return null;
        bool counted=struck!=null && struck.Contains(slain.Life),uncounted=struck!=null && !struck.Contains(trapped.Life);
        int laid=Loot()-lootBefore;
        Put(at+clearDir*5,Yaw(-clearDir));
        foreach(var _ in Carve(trapped,at.y))yield return null;
        Ok(tracker && counted && uncounted && laid==0 && !carveBegan && carveGot==0 && !KillCredit.Eligible(trapped.Life),
            $"37.15: a creature the world killed untouched lays nothing when it dies ({laid} items: nothing to carry to the quota), is refused at the carve ({carveGot} items), and is not on the contract tracker's list of kills to credit (the player's kill beside it is: {counted})");
        Put(away,0);
        EcologyTuning.Swap(original);
    }
}
