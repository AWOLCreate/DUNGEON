using UnityEditor;
using UnityEngine;
using System.Collections;
using System.Linq;
using Object=UnityEngine.Object;

public static partial class PhaseIIITest
{
    public static void Arena()=>Begin("arena",PhaseIIIBuild.Court);
    public static void Volumes()=>Begin("strikes",PhaseIIIBuild.Court);
    static IEnumerator Strikes()
    {
        // These trials weigh each strike to the point; what a blow may leave behind (poison, a bleed) has its own suite.
        StatusTuning.Live.enabled=false;
        var lab=Object.FindAnyObjectByType<HuntArena>();
        // The three Phase III families that stand in the arena; later families have their own trials.
        foreach(Tribe k in new[]{Tribe.Scavenger,Tribe.Hound,Tribe.Brute})
        {
            var def=Resources.Load<MonsterDefinition>("Hunt/"+k);
            foreach(var move in def.attacks)
            {
                lab.Select((int)k*2);
                for(int i=0;i<3;i++)yield return null;
                mob=Pack().Single();
                var copy=Object.Instantiate(def);
                copy.attacks=new[]{move};
                mob.data=copy;
                // Since Phase IX a Hound shadows first (up to 5 s) and a Brute warns first (2.5 s): the strike comes later, not differently.
                var until=Time.time+6+def.stalkSeconds*(def.stalk>0?1:0)+def.warnSeconds*(def.territory>0?1:0);
                bool ready=false,early=false;
                while(Time.time<until)
                {
                    if(mob.State==HuntState.Prepare)ready=true;
                    if(mob.State==HuntState.Prepare && mob.contacts>0)early=true;
                    if(mob.State==HuntState.Active && mob.contacts>0)
                    {
                        Snap(move.id,k==Tribe.Brute?2.1f:1.31f);
                        while(mob.State==HuntState.Active)yield return null;
                        break;
                    }
                    if(mob.State==HuntState.Recovery)break;
                    yield return null;
                }
                Check(ready && !early && mob.contacts==1 && hp.CurrentHealth==100-move.damage,
                    $"{move.id} {mob.State} hits {mob.contacts} HP {hp.CurrentHealth} separation {Vector3.Distance(mob.transform.position,p.transform.position):F2}");
                for(int i=0;i<21;i++)yield return null;
                Object.Destroy(copy);
            }
        }
        var source=new GameObject("Cargo out");
        source.transform.position=new Vector3(-3,.8f,-11);
        var box=source.AddComponent<BoxCollider>();box.size=new Vector3(2,2,2);box.isTrigger=true;
        var zone=source.AddComponent<CaravanZone>();
        var item=Resources.Load<ItemDefinition>("Hunt/Bone");
        var goods=Object.Instantiate(item.worldPrefab,source.transform.position,Quaternion.identity);
        goods.GetComponent<LootItem>().SetData(item.Create(2));
        for(int i=0;i<16;i++)yield return null;
        var data=zone.CreateSnapshot();
        goods.SetActive(false);
        var next=new GameObject("Cargo in");
        next.transform.position=source.transform.position+Vector3.right*6;
        var bounds=next.AddComponent<BoxCollider>();bounds.size=box.size;bounds.isTrigger=true;
        var restore=next.AddComponent<CaravanZone>();
        var serialized=new UnityEditor.SerializedObject(restore);
        serialized.FindProperty("lootPrefab").objectReferenceValue=Resources.Load<GameObject>("Loadout/OrePickup");
        serialized.ApplyModifiedPropertiesWithoutUndo();
        restore.RestoreCargo(data);restore.RestoreCargo(data);
        for(int i=0;i<15;i++)yield return null;
        var saved=restore.CreateSnapshot();
        Check(saved.Count==1 && saved[0].definition==item && saved[0].quantity==2 && saved[0].TotalValue==70,"caravan stack restored once");
    }
    public static void Dungeon()=>Begin("dungeon","Assets/Scenes/DungeonScene.unity");
    static MonsterBrain[] Pack()=>Object.FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude);
    static LootItem[] Items()=>Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude);
    static IEnumerator Production()
    {
        for(int i=0;i<65;i++)yield return null;
        Debug.Log("III dungeon "+string.Join(" ",Pack().Select(m=>m.name+m.transform.position))+" player "+p.transform.position);
        // Since Phase IV residents wait behind proximity posts instead of standing in every room from the first frame.
        var posts=Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude);
        Check(posts.Length>0 && posts.All(s=>s.monster && s.monster.prefab && s.triggerDistance>0),
            $"{posts.Length} watch posts, each with a resident to send ({string.Join(", ",posts.Select(s=>s.monster?s.monster.title:"none").Distinct())})");
        Check(!Object.FindAnyObjectByType<EnemyAI>(),"no legacy actors");
        Check(Items().Any(x=>x.definition && x.definition.weapon==WeaponClass.Sword),"dungeon sword");
        Debug.Log("III loot "+string.Join(" | ",Items().Select(x=>x.name+x.transform.position)));
        Check(Items().Any(x=>x.definition && x.definition.category==ItemKind.Valuable),"treasure");
        int count=Pack().Length;
        RunManager.Instance.SetEnemiesTemporarilyDisabled(true);
        yield return null;
        Check(Pack().Length==0,"toggle off");
        RunManager.Instance.SetEnemiesTemporarilyDisabled(false);
        yield return null;
        Check(Pack().Length==count,"toggle on");
        var goods=Items().First(x=>x.definition && x.definition.category==ItemKind.Valuable);
        var def=goods.definition;
        int value=goods.TotalValue;
        Check(bag.Collect(goods),"dungeon pickup "+def.displayName);
        var mgr=RunManager.Instance;
        mgr.GoToCamp();
        for(int i=0;i<32;i++)yield return null;
        bag=Object.FindAnyObjectByType<Inventory>();
        Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="CampScene" && bag.items.Any(x=>x.definition==def),"camp persistence");
        if(mgr.currentDay==1)mgr.AdvanceDay();
        mgr.GoToGuild();
        for(int i=0;i<32;i++)yield return null;
        bag=Object.FindAnyObjectByType<Inventory>();
        int index=bag.items.FindIndex(x=>x.definition==def);
        Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="GuildScene" && index>=0,"guild persistence");
        var tray=Object.FindAnyObjectByType<SellZone>();
        var center=tray.GetComponent<Collider>().bounds.center;
        var cc=bag.GetComponent<CharacterController>();
        cc.enabled=false;bag.transform.position=center-Vector3.forward*1.4f-Vector3.up*.47f;cc.enabled=true;
        Physics.SyncTransforms();
        Check(bag.Drop(index,1,center+Vector3.up*.34f),"drop at guild");
        for(int i=0;i<31;i++)yield return null;
        int total=tray.SellLootInZone(),progress=mgr.CurrentQuotaValue,purse=bag.gold;
        mgr.CommitGuildTurnIn(total,bag);
        Check(total==value && mgr.CurrentQuotaValue==progress+value && bag.gold==purse+mgr.GetGuildPayoutEstimate(value),"guild scene sale "+total+" expected "+value);
    }
    public static void AimedArena()=>Begin("aimed",PhaseIIIBuild.Court);
    static IEnumerator Trials()
    {
        // Bleeding and the other afflictions would interrupt the carving and change exact damage: this trial predates them.
        StatusTuning.Live.enabled=false;
        Random.InitState(129);
        var lab=Object.FindAnyObjectByType<HuntArena>();
        Check(!bag.persistRun,"sandbox");
        Check(bag.Collect(Items().First(x=>x.definition && x.definition.weapon==WeaponClass.Sword)) && bag.Equip(0,GearSlot.MainHand),"equip");
        var motor=p.GetComponent<CharacterController>();
        for(int round=0;round<6;round++)
        {
            int entries=bag.items.Count;
            lab.Select(round);
            for(int i=0;i<5;i++)yield return null;
            var pack=Pack();
            Check(pack.Length==new[]{1,3,1,2,1,3}[round] && bag.items.Count==entries,"pack "+(round+1));
            mob=pack[0];
            float end=Time.time+11;
            bool snap=false;
            int peak=0;
            while(Time.time<end && pack.Sum(x=>x.contacts)==0)
            {
                peak=Mathf.Max(peak,pack.Count(m=>m.Committed));
                if(!snap && mob.State==HuntState.Prepare)
                {
                    Snap("Pack"+round,round>=4?2:1.25f);
                    snap=true;
                }
                yield return null;
            }
            Debug.Log("III status "+string.Join(" / ",pack.Select(m=>$"{m.State} {m.transform.position} {m.attempts} attacks"))+" player "+p.transform.position);
            Check(peak<=1 && pack.Sum(x=>x.contacts)==1 && hp.CurrentHealth<100,$"contact round {round+1}, HP {hp.CurrentHealth} {mob.State} {mob.Strike?.id} at {mob.transform.position}");
            if(pack.Length!=1)continue;
            // Since bone-space hurtboxes, stamina and unblockable smashes, a fighter who neither aims nor answers a tell
            // loses to the Hound and the Brute by design. Both arena suites therefore fight the same deliberate way.
            bool aimed=true;
            if(aimed)
            {
                var look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget;
                look.transform.localRotation=Quaternion.Euler(round==2?34:round==4?brutePitch:0,0,0);
            }
            int strikes=0;
            var parts=new System.Collections.Generic.Dictionary<BodyPart,int>();
            c.Hit+=Record;
            void Record(Health target,int amount){strikes++;parts[c.LastPart]=parts.TryGetValue(c.LastPart,out var seen)?seen+1:1;}
            // The Brute has three times the health and an unblockable smash to walk out of: give that fight its time.
            end=Time.time+(mob.data.tribe==Tribe.Brute?25:17);
            Random.InitState(4100+round);
            while(Time.time<end && !mob.Life.IsDead && !hp.IsDead)
            {
                var delta=Vector3.ProjectOnPlane(mob.transform.position-p.transform.position,Vector3.up);
                float ideal=aimed && round==2?1.41f:aimed && round==4?1.24f:mob.data.radius+.564f;
                if(aimed && round==4 && mob.Committed && mob.State!=HuntState.Recovery)
                {
                    // Respond to the tell instead of trading hits through a ground smash.
                    if(!mob.Strike.Eligible(true))
                    {
                        if(delta.magnitude<2.8f)motor.Move(-delta.normalized*.135f);
                    }
                    else if(mob.State==HuntState.Prepare && mob.AttackTime>=mob.Strike.startup-.07f)
                        c.Guard(true);
                    yield return null;
                    continue;
                }
                if(delta.magnitude>ideal)motor.Move(delta.normalized*Mathf.Min(.128f,delta.magnitude-ideal));
                if(delta.magnitude>.02f)p.transform.rotation=Quaternion.LookRotation(delta);
                if(delta.magnitude<ideal+.19f)c.Request(false);
                yield return null;
            }
            c.Hit-=Record;
            Debug.Log($"III arena {mob.data.title}: "+string.Join(", ",System.Linq.Enumerable.Select(parts,x=>x.Key+" "+x.Value)));
            Check(mob.Life.IsDead,"kill "+mob.data.title+" hits "+strikes+" left "+mob.Life.CurrentHealth+$" (last part {c.LastPart}, clashes {c.Clashes}, shrugged {mob.Shrugged}, swings {c.Sequence}, stamina {c.Stamina:F0}, gave ground {mob.Wary}, player HP {hp.CurrentHealth})");
            if(!mob.Life.IsDead)continue;
            for(int i=0;i<48;i++)yield return null;
            Snap("Rest"+round,round==4?2:1.25f);
            var body=mob.GetComponent<Carvable>();
            var expected=mob.data.harvest[0].item;
            Check(body.Begin(p),"begin "+expected.displayName);
            for(int i=0;i<98;i++)yield return null;
            var drop=Items().FirstOrDefault(x=>x.definition==expected);
            float before=bag.currentWeight;
            Check(drop && !mob && bag.Collect(drop) && Mathf.Abs(bag.currentWeight-before-expected.weight)<.001f,"collect "+expected.displayName);
        }
        foreach(var m in Pack())m.gameObject.SetActive(false);
        var relic=Items().First(x=>x.itemName=="Ornate Relic");
        Check(bag.Collect(relic),"treasure");
        motor.enabled=false;
        p.transform.position=new Vector3(0,.14f,-11.8f);
        motor.enabled=true;
        yield return null;
        var tray=new GameObject("Turn-in");
        tray.transform.position=p.transform.position+Vector3.right*1.4f;
        var volume=tray.AddComponent<BoxCollider>();volume.size=new Vector3(1.46f,2.8f,2.65f);volume.isTrigger=true;
        var sell=tray.AddComponent<SellZone>();
        int value=0;
        for(int i=bag.items.Count-1;i>=1;i--)
        {
            int amount=bag.items[i].TotalValue;
            if(bag.Drop(i,bag.items[i].quantity,tray.transform.position+Vector3.up*.91f+Vector3.forward*(i-2.5f)*.52f))value+=amount;
            for(int j=0;j<15;j++)yield return null;
        }
        int total=sell.SellLootInZone();
        var mgr=RunManager.Instance;
        int old=bag.gold,quota=mgr.CurrentQuotaValue;
        int payout=mgr.GetGuildPayoutEstimate(total);
        mgr.CommitGuildTurnIn(total,bag);
        Check(value==total && total==154 && bag.currentWeight==4 && sell.SellLootInZone()==0,"tray "+total+"/"+value+" bag "+bag.currentWeight);
        Check(mgr.CurrentQuotaValue==quota+total && bag.gold==old+payout,"quota and payout "+mgr.CurrentQuotaValue+" "+bag.gold+" predicted "+payout);
    }
}
