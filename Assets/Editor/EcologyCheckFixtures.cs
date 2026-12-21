using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Pass 6: fixtures across a quit and a resume, other than chests (EcologyCheck.Quit / Resume have those).
//   -executeMethod EcologyCheck.FixQuit   [-destination hollowdeep] [-ecoResume <folder>]
//   -executeMethod EcologyCheck.FixResume [-ecoResume <folder>]        (no -destination: the save must say where)
// The first run sets one fixture of every kind the dungeon has to a state other than the one it was built in, by its own
// action where it has one a player can take (a gate opened, a lever pulled, a cache found, a shrine knelt at, a brazier
// lit, an engine started, a mimic killed) and by its state where it has not (a deposit worked down), then closes the
// game by its own closing path. The second run starts at the title screen, continues, and reads every one of them.
public static partial class EcologyCheck
{
    public static void FixQuit()
    {
        string folder=FixFolder;
        if(Directory.Exists(folder))Directory.Delete(folder,true);
        Directory.CreateDirectory(folder);
        Begin("fixquit",Dungeon);
        // -ecoWant mimic: the first seed whose plan, within three days, rolls a mimic into a treasury (read from the
        // plan alone, as the fixtures will roll it); the nights needed are spent at the caravan before anything is set.
        SessionState.SetInt("Eco.FixNights",int.Parse(Arg("-ecoNights","0")));
        if(Arg("-ecoWant","")=="mimic")
        {
            var profile=Resources.Load<GenerationProfile>("Kista/Strata");
            for(int days=1;days<=3;days++)for(int seed=1;seed<=120;seed++)
            {
                var plan=new KistaPlan(seed,"kista");
                for(int d=0;d<days;d++)plan.Extend(profile,-1);
                int room=plan.rooms.FindIndex(x=>x.theme=="Treasury" && CreatureVariants.Stream(plan.seed,0,plan.rooms.IndexOf(x)+8642).NextDouble()<Mimic.Odds(x.depth));
                if(room<0)continue;
                Debug.Log($"ECOFIX mimic wanted: seed {seed} rolls one into {plan.rooms[room].id} (depth {plan.rooms[room].depth:0.00}) by day {days}");
                SessionState.SetInt("Kista.Seed",seed);SessionState.SetInt("Eco.FixNights",days-1);
                return;
            }
            Debug.Log("ECOFIX mimic wanted: no seed of 120 rolls one within three days");
        }
    }
    public static void FixResume()
    {
        Begin("fixresume",Title);
        SessionState.SetInt("Kista.Seed",int.Parse(Arg("-ecoSeed","11"))+500);
    }
    static string FixFolder=>Arg("-ecoResume",Path.Combine(Path.GetTempPath(),"DungeonEcologyFixtures"));
    [Serializable] sealed class FixSeen
    {
        public string destination="",expedition="",rooms="";public int seed,day;
        public List<string> id=new(),kind=new(),how=new();public List<int> was=new(),now=new();
        public List<string> absent=new();
        public List<string> cartId=new(),cartThing=new();public List<Vector3> cartStart=new(),cartAt=new();public List<float> cartYaw=new(),cartLoad=new();public List<bool> cartRails=new();public List<int> cartPieces=new();
    }
    // Trap parts follow their traps (TrapSave); chests are in the other trial.
    static bool FixSkip(Interactable t)=>t is TrapHandle or TripwireAnchor or SpikePitStakes or TreasureChest;
    static readonly MethodInfo act=typeof(Interactable).GetMethod("Act",BindingFlags.Instance|BindingFlags.NonPublic);
    static IEnumerator<object> FixQuitRun()
    {
        string folder=FixFolder;
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        ExpeditionSave.Clear();CreatureSave.Clear();
        SaveVault.FolderOverride=Path.Combine(folder,"Saves");SaveVault.Enabled=true;
        var world=KistaWorld.Live;var plan=world.plan;
        KinTuning.Live.enabled=false;
        // Nothing comes at him while he works the fixtures (a trial condition).
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!m.GetComponent<Mimic>())m.enabled=false;
        for(int night=SessionState.GetInt("Eco.FixNights",0);night>0;night--)
        {
            bool slept=RunManager.Instance.StayOvernightAtCaravan();
            foreach(var _ in Wait(3))yield return null;
            for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
            Debug.Log($"ECOFIX a night at the caravan: {slept}, day {world.plan.day}");
        }
        plan=world.plan;
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!m.GetComponent<Mimic>())m.enabled=false;
        var seen=new FixSeen{destination=plan.destination,expedition=plan.expedition,seed=plan.seed,day=plan.day};
        var all=world.GetComponentsInChildren<Interactable>().Where(t=>t.id!="" && !FixSkip(t)).ToList();
        var outside=Object.FindObjectsByType<Interactable>(FindObjectsSortMode.None).Where(t=>t.id!="" && !FixSkip(t) && !t.transform.IsChildOf(world.transform)).Select(t=>t.GetType().Name+" "+t.id).ToList();
        Debug.Log($"ECOFIX {plan.destination}: fixtures with a name under the dungeon: {string.Join(", ",all.GroupBy(t=>t.GetType().Name).Select(g=>g.Key+" x"+g.Count()))}; not under it: {(outside.Count==0?"none":string.Join(", ",outside.Take(12)))}");
        foreach(var group in all.GroupBy(t=>t.GetType()))
        {
            // A gate that only a mechanism moves is left to its lever; a locked or keyed thing has its need taken away.
            var thing=group.FirstOrDefault(t=>!(t is DungeonGate g && (g.mechanismOnly || g.state!=GateState.Closed)) && !(t is MimicLure l && !l.owner))??group.First();
            int was=thing.State;string how="its own action";
            Put(thing.Point+Vector3.up*.1f-thing.transform.forward*1.4f,Yaw(thing.transform.forward));
            yield return null;
            if(thing is MimicLure lure && lure.owner)
            {
                how="the mimic killed by the player";
                var life=lure.owner.GetComponent<Health>();
                life.ReceiveHit(new CombatImpact(p.transform,lure.owner.transform.position+Vector3.up*.5f,"Test","Box",999999,0,0));
                foreach(var _ in Wait(1.5f))yield return null;
            }
            else if(thing is Minecart)
            {
                // The first cart is loaded by hand and towed along its rail; a second is pulled off its rails and dragged.
                how="loaded from the pack and towed along its rail";
                var ore=Resources.LoadAll<ItemDefinition>("").Where(d=>d.worldPrefab && d.category==ItemKind.Material && d.weight>0).OrderBy(d=>d.name).FirstOrDefault();
                int nth=0;
                foreach(var cart in group.Cast<Minecart>().Take(2))
                {
                    var start=cart.transform.position;
                    Put(cart.transform.position-cart.transform.forward*2.2f+Vector3.up*.1f,Yaw(cart.transform.forward));
                    yield return null;
                    int pieces=nth==0?3:1;
                    if(ore && bag.AddItem(ore.Create(pieces)))cart.LoadFrom(bag,bag.items.FindLastIndex(i=>i.definition==ore));
                    cart.Take(p);
                    var line=cart.track;
                    if(nth==0 && line)
                    {
                        float to=cart.RailAt<line.Length*.5f?cart.RailAt+4:cart.RailAt-4;
                        var stand=line.At(to);stand.y=p.transform.position.y;
                        Put(stand,Yaw(line.Axis));
                        foreach(var _ in Wait(4))yield return null;
                    }
                    else if(line)
                    {
                        var side=Vector3.Cross(Vector3.up,line.Axis);
                        foreach(float sign in new[]{1f,-1f})
                        {
                            var stand=cart.transform.position+side*sign*3.4f;
                            if(Physics.Raycast(stand+Vector3.up*1.5f,Vector3.down,out var floor,4,~0,QueryTriggerInteraction.Ignore) && !Physics.CheckSphere(floor.point+Vector3.up*1.1f,.45f,~0,QueryTriggerInteraction.Ignore))
                            {
                                Put(floor.point+Vector3.up*.1f,Yaw(-side*sign));
                                foreach(var _ in Wait(4))yield return null;
                                if(!cart.OnTrack)break;
                            }
                        }
                        if(cart.OnTrack)cart.Derail();
                        foreach(var _ in Wait(1))yield return null;
                    }
                    cart.LetGo();
                    foreach(var _ in Wait(2))yield return null;
                    seen.cartId.Add(cart.id);seen.cartStart.Add(start);seen.cartAt.Add(cart.transform.position);seen.cartYaw.Add(cart.transform.eulerAngles.y);
                    seen.cartRails.Add(cart.OnTrack);seen.cartPieces.Add(cart.cargo.Sum(x=>x.quantity));seen.cartLoad.Add(cart.Load);seen.cartThing.Add(cart.cargo.Count>0?cart.cargo[0].itemName:"");
                    nth++;
                }
            }
            else if(thing is MineralDeposit)
            {
                how="worked down by two pieces (its state set)";
                thing.Restore(Mathf.Max(0,was-2));
            }
            else
            {
                thing.needs="";
                try{act.Invoke(thing,new object[]{p});}catch(Exception e){how="its action failed ("+(e.InnerException??e).GetType().Name+")";}
                foreach(var _ in Wait(2.5f))yield return null;
                if(thing.State==was){how="its state set (its action changed nothing)";thing.Restore(was==0?1:0);}
            }
            foreach(var _ in Wait(.5f))yield return null;
            seen.id.Add(thing.id);seen.kind.Add(group.Key.Name);seen.how.Add(how);seen.was.Add(was);seen.now.Add(thing.State);
        }
        foreach(string need in plan.destination=="hollowdeep"?new[]{"MineralDeposit","MineEngine","MineLever","Minecart"}:new[]{"DungeonGate","DungeonLever","SecretCache","Shrine","MimicLure","ColdBrazier"})
            if(!seen.kind.Contains(need))seen.absent.Add(need);
        int changed=Enumerable.Range(0,seen.id.Count).Count(i=>seen.was[i]!=seen.now[i]);
        Ok(seen.id.Count>=3 && changed>=seen.id.Count-1,
            $"{plan.destination} seed {plan.seed}: one fixture of each of {seen.id.Count} kinds set to another state ({changed} changed): {string.Join("; ",seen.id.Select((id,i)=>$"{seen.kind[i]} {id} {seen.was[i]}->{seen.now[i]} by {seen.how[i]}"))}; kinds this dungeon does not have: {(seen.absent.Count==0?"none":string.Join(", ",seen.absent))}");
        seen.rooms=ExpeditionSave.Fingerprint(plan);
        Put(world.Rooms[0].position+Vector3.up*.2f,0);
        foreach(var _ in Wait(1))yield return null;
        int saves=SaveVault.Saves;
        SaveVault.Quit();
        PlayerPrefs.Save();
        var book=ExpeditionSave.Read();
        Ok(SaveVault.Saves==saves+1 && book!=null && seen.id.All(id=>book.fixtures.Contains(id)) && Enumerable.Range(0,seen.id.Count).All(i=>book.fixtureState[book.fixtures.IndexOf(seen.id[i])]==seen.now[i]),
            $"closing the game writes them down ({SaveVault.LastResult}): {book?.fixtures.Count} fixture states on record, each of the {seen.id.Count} as it was left");
        File.WriteAllText(Path.Combine(folder,"fixtures.json"),JsonUtility.ToJson(seen,true));
        if(book!=null)File.WriteAllText(Path.Combine(folder,"book.json"),JsonUtility.ToJson(book));
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;
    }
    static IEnumerator<object> FixResumeRun()
    {
        string folder=FixFolder;
        string seenPath=Path.Combine(folder,"fixtures.json");
        if(!File.Exists(seenPath)){Ok(false,"EcologyCheck.FixQuit must be run first (no "+seenPath+")");yield break;}
        var seen=JsonUtility.FromJson<FixSeen>(File.ReadAllText(seenPath));
        Time.captureFramerate=30;
        for(int i=0;i<300 && SceneManager.GetActiveScene().name!=TitleScreen.SceneName;i++)yield return null;
        ExpeditionSave.Clear();CreatureSave.Clear();
        SaveVault.FolderOverride=Path.Combine(folder,"Saves");SaveVault.Enabled=true;
        string selectedWas=DestinationDefinition.Selected?DestinationDefinition.Selected.id:"nothing";
        bool loaded=SaveVault.Load();
        TitleScreen.Continue();
        for(int i=0;i<3600 && (SceneManager.GetActiveScene().name!="DungeonScene" || !KistaWorld.Live || !ExpeditionSave.Settled);i++)yield return null;
        foreach(var _ in FindPlayer(true))yield return null;
        hp.Invulnerable=true;
        var world=KistaWorld.Live;var plan=world?world.plan:null;
        Ok(loaded && plan!=null && ExpeditionSave.Resumes==1 && ExpeditionSave.Refused==0 && plan.destination==seen.destination && plan.seed==seen.seed && plan.expedition==seen.expedition && ExpeditionSave.Fingerprint(plan)==seen.rooms,
            $"Continue opens {seen.destination} again (selected at the title screen: {selectedWas}; the trial asked for seed {SessionState.GetInt("Kista.Seed",0)}): {ExpeditionSave.LastResult}");
        if(plan==null)yield break;
        foreach(var _ in Wait(1))yield return null;
        var all=world.GetComponentsInChildren<Interactable>().Where(t=>t.id!="").ToList();
        int same=0;string line="";
        for(int i=0;i<seen.id.Count;i++)
        {
            var thing=all.FirstOrDefault(t=>t.id==seen.id[i] && t.GetType().Name==seen.kind[i]);
            bool ok=thing && thing.State==seen.now[i];
            string more="";
            if(thing is DungeonGate gate){more=$", open {gate.IsOpen}";ok&=gate.IsOpen==(seen.now[i]==(int)GateState.Open);}
            if(thing is SecretCache cache){bool usable=cache.Usable(p,out _);more=$", gives again {usable}, {cache.loot.Count} things in it";ok&=!usable && cache.loot.Count==0;}
            if(thing is Shrine shrine){bool usable=shrine.Usable(p,out _);more=$", can be knelt at again {usable}";ok&=!usable;}
            if(seen.kind[i]=="MimicLure" && seen.now[i]==2)
            {
                // Killed before the game was closed: the one in its disguise is not built again, and its body lies there, the killer's to carve.
                var body=Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).FirstOrDefault(m=>m.data && m.data.tribe==Tribe.Mimic && m.Life.IsDead);
                var right=body?KillCredit.Of(body.Life):null;
                bool alive=Object.FindObjectsByType<Mimic>(FindObjectsSortMode.None).Any(m=>!m.Slain);
                more=$", a mimic alive there {alive}, its body there {(bool)body}, the player's to carve {(right && right.Eligible)}";
                ok=!alive && body && right && right.Eligible;
            }
            if(thing is MineralDeposit ore){more=$", {ore.Clue}";}
            if(ok)same++;
            line+=$"{seen.kind[i]} {seen.id[i]}: {(thing?thing.State.ToString():"not there")} (left at {seen.now[i]}, built at {seen.was[i]}){more}; ";
        }
        Ok(same==seen.id.Count && seen.id.Count>=3,$"every fixture is as it was left ({same} of {seen.id.Count}; {ExpeditionSave.FixturesSet} set by the resume): {line}");
        // Minecarts: where each stood, which way it faced, on or off its rails, and what it carried.
        if(seen.cartId.Count>0)
        {
            int right=0;string carts="";
            var live=world.GetComponentsInChildren<Minecart>();
            for(int i=0;i<seen.cartId.Count;i++)
            {
                var cart=live.FirstOrDefault(x=>x.id==seen.cartId[i]);
                float off=cart?Vector3.Distance(cart.transform.position,seen.cartAt[i]):99,turn=cart?Mathf.Abs(Mathf.DeltaAngle(cart.transform.eulerAngles.y,seen.cartYaw[i])):180;
                int pieces=cart?cart.cargo.Sum(x=>x.quantity):-1;
                bool kind=cart && (seen.cartThing[i]=="" || cart.cargo.Count>0 && cart.cargo[0].itemName==seen.cartThing[i] && cart.cargo[0].definition);
                bool ok=cart && off<.15f && turn<3 && cart.OnTrack==seen.cartRails[i] && pieces==seen.cartPieces[i] && Mathf.Abs(cart.Load-seen.cartLoad[i])<.01f && kind && !cart.Tow;
                if(ok)right++;
                carts+=$"{seen.cartId[i]}: {off:0.00} m from where it was left (it had been moved {Vector3.Distance(seen.cartStart[i],seen.cartAt[i]):0.0} m from where the mine put it), turned {turn:0.0} deg, on its rails {(cart && cart.OnTrack)} (left {seen.cartRails[i]}), {pieces} piece(s) of {seen.cartThing[i]} weighing {(cart?cart.Load:0):0.0} kg (left {seen.cartPieces[i]}, {seen.cartLoad[i]:0.0} kg); ";
            }
            Ok(right==seen.cartId.Count,$"every minecart is as it was left ({right} of {seen.cartId.Count}; {ExpeditionSave.CartsSet} put back by the resume): {carts}");
        }
        // And the rest of them were not disturbed: a second save reads the same states as the first.
        ExpeditionSave.Store();
        var again=ExpeditionSave.Read();
        var first=JsonUtility.FromJson<ExpeditionSave.Book>(File.ReadAllText(Path.Combine(folder,"book.json")));
        int differ=0;string which="";
        if(again!=null && first!=null)for(int i=0;i<first.fixtures.Count;i++)
        {
            int at=again.fixtures.IndexOf(first.fixtures[i]);
            if(at<0 || again.fixtureState[at]!=first.fixtureState[i]){differ++;if(differ<=6)which+=$" {first.fixtures[i]} {first.fixtureState[i]}->{(at<0?"gone":again.fixtureState[at].ToString())}";}
        }
        Ok(again!=null && first!=null && differ==0 && again.fixtures.Count==first.fixtures.Count,$"saved again straight away, all {first?.fixtures.Count} fixture states read as they were saved ({differ} differ:{which})");
        if(again!=null && first!=null && seen.cartId.Count>0)
        {
            int same2=0;
            foreach(var was in first.carts){var now=again.carts.Find(x=>x.id==was.id);if(now!=null && Vector3.Distance(now.at,was.at)<.15f && now.rails==was.rails && now.cargo.Count==was.cargo.Count && now.cargo.Zip(was.cargo,(a,b)=>a.def==b.def && a.data.quantity==b.data.quantity).All(x=>x))same2++;}
            Ok(first.carts.Count>0 && same2==first.carts.Count && again.carts.Count==first.carts.Count,$"and all {first.carts.Count} minecarts read as they were saved ({same2} the same)");
        }
        if(seen.cartId.Count>0)
        {
            var live=world.GetComponentsInChildren<Minecart>();
            // And it is still a cart: what it carries comes out into the pack, and on its rails it rolls when towed.
            var first1=live.FirstOrDefault(x=>x.id==seen.cartId[0]);
            if(first1)
            {
                int had=first1.cargo.Sum(x=>x.quantity),inPack=bag.items.Where(x=>x.itemName==seen.cartThing[0]).Sum(x=>x.quantity);
                Put(first1.transform.position-first1.transform.forward*2.2f+Vector3.up*.1f,Yaw(first1.transform.forward));
                yield return null;
                bool took=first1.Unload(bag);
                int packNow=bag.items.Where(x=>x.itemName==seen.cartThing[0]).Sum(x=>x.quantity);
                var from=first1.transform.position;float rolled=0;
                if(first1.OnTrack)
                {
                    first1.Take(p);
                    var rail=first1.track;
                    float to=first1.RailAt<rail.Length*.5f?first1.RailAt+4:first1.RailAt-4;
                    var stand=rail.At(to);stand.y=p.transform.position.y;
                    Put(stand,Yaw(rail.Axis));
                    foreach(var _ in Wait(3)){rolled=Mathf.Max(rolled,Vector3.Distance(first1.transform.position,from));yield return null;}
                    first1.LetGo();
                }
                Ok(took && first1.cargo.Sum(x=>x.quantity)==0 && packNow==inPack+had && (!seen.cartRails[0] || rolled>.5f),
                    $"the cart put back still works: its {had} piece(s) come out into the pack ({inPack} -> {packNow}, {first1.cargo.Count} left in it), and towed along its rail it rolls {rolled:0.0} m");
            }
        }
        SaveVault.FolderOverride=null;SaveVault.Enabled=false;
    }
}
