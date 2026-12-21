using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Object=UnityEngine.Object;

public static partial class PhaseIIITest
{
    public static void Expedition()=>Begin("expedition","Assets/Scenes/CampScene.unity");
    static System.Collections.Generic.List<float> sound;
    static void RecordFrame()
    {
        if(sound==null)return;
        int n=AudioRenderer.GetSampleCountForCaptureFrame();
        if(n<=0)return;
        using var data=new Unity.Collections.NativeArray<float>(2*n,Unity.Collections.Allocator.Temp);
        if(AudioRenderer.Render(data))sound.AddRange(data.ToArray());
    }
    static IEnumerator ExpeditionRun()
    {
        if(ExpeditionTable.Current)
        {
            ExpeditionTable.Current.Open();
            yield return null;
            Check(ExpeditionTable.Reading,"plan expedition");
            ExpeditionTable.Current.Confirm();
            for(int i=0;i<180 && !KistaWorld.Live;i++)yield return null;
            p=Object.FindAnyObjectByType<PlayerAttack>();
            c=p.GetComponent<CombatController>();hp=p.GetComponent<Health>();bag=p.GetComponent<Inventory>();
            GameObject.Find("OuterDungeonDoor").GetComponentInChildren<DungeonDoorInteractable>().Use(p.gameObject);
        }
        if(AudioRenderer.Start())sound=new List<float>();
        var trace=new List<string>();
        AudioCuePlayer.Played+=(key,bus,s)=>trace.Add(key);
        for(int i=0;i<64;i++)yield return null;
        var run=RunManager.Instance;
        bool Playing(string name)=>Object.FindObjectsByType<AudioSource>().Any(x=>x.isPlaying && x.loop && x.clip.name.StartsWith(name+"_"));
        Debug.Log("IV loops "+string.Join(" ",Object.FindObjectsByType<AudioSource>().Where(x=>x.loop).Select(x=>x.name+" "+x.clip.name+" "+x.isPlaying)));
        Check(Playing("Dungeon"),"cavern");
        var sword=Items().First(x=>x.definition && x.definition.weapon==WeaponClass.Sword);
        PlacePlayer(sword.transform.position-Vector3.forward*.95f+Vector3.up*.2f);
        for(int i=0;i<13;i++)yield return null;
        Check(bag.Collect(sword) && bag.Equip(0,GearSlot.MainHand),"draw");
        var pack=Pack();
        if(KistaWorld.Live)
        {
            PlacePlayer(KistaWorld.Live.Rooms[1].position+new Vector3(0,.15f,-6));
            for(int i=0;i<20;i++)yield return null;
            pack=Pack();
        }
        mob=pack.Where(x=>x.data.tribe==Tribe.Scavenger)
            .OrderByDescending(x=>pack.Where(y=>x!=y).Select(y=>Vector3.Distance(x.transform.position,y.transform.position)).DefaultIfEmpty(0).Min()).First();
        var toward=mob.transform.forward;
        for(int i=0;i<12;i++)
        {
            var offset=Quaternion.Euler(0,i*30,0)*toward*1.87f;
            if(!HuntSpawner.Space(mob.transform.position+offset,.41f,1.89f,out var at) ||
                !mob.Clear(at+Vector3.up*.83f,p.transform))continue;
            PlacePlayer(at+Vector3.up*.14f,Quaternion.LookRotation(-offset).eulerAngles.y);
            break;
        }
        Debug.Log("IV approach "+p.transform.position+" to "+mob.transform.position);
        float end=Time.time+16;
        var cc=p.GetComponent<CharacterController>();
        while(!mob.Life.IsDead && !hp.IsDead && Time.time<end)
        {
            var to=Vector3.ProjectOnPlane(mob.transform.position-p.transform.position,Vector3.up);
            if(to.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(to);
            if(c.Deflections==0 && mob.State==HuntState.Prepare && mob.AttackTime>=mob.Strike.startup-.07f && mob.Strike.Eligible(true))c.Guard(true);
            if(c.Deflections>0 || Time.time>end-10)
            {
                if(to.magnitude>1.02f)cc.Move(to.normalized*.1f);
                else c.Request(false);
            }
            yield return null;
        }
        Check(mob.Life.IsDead,"production kill; parries "+c.Deflections);
        if(!mob.Life.IsDead){Debug.Log("IV failed encounter "+p.transform.position+" "+mob.transform.position+" "+mob.State+" "+string.Join(" ",trace));yield break;}
        for(int i=0;i<49;i++)yield return null;
        var carve=mob.GetComponent<Carvable>();
        Check(carve.Begin(p),"start harvest");
        yield return null;
        hp.TakeDamage(1);
        Check(!Playing("Scrape") && carve.Progress==0,"interrupted loop");
        for(int i=0;i<18;i++)yield return null;
        Check(carve.Begin(p),"resume");
        for(int i=0;i<80;i++)yield return null;
        Check(!mob && !Playing("Scrape") && trace.Count(x=>x=="Harvest")==1 && bag.Collect(Items().First(x=>x.itemName=="Scavenger Ear")),"physical harvest");
        foreach(var reward in Items().Where(x=>x.definition && x.definition.category==ItemKind.Valuable).OrderByDescending(x=>x.TotalValue).Take(3))
        {
            PlacePlayer(reward.transform.position+Vector3.back*.83f+Vector3.up*.19f);
            for(int i=0;i<6;i++)yield return null;
            Check(bag.Collect(reward),"loot "+reward.itemName);
        }
        if(KistaWorld.Live)
        {
            int visited=KistaWorld.Live.plan.rooms.Count;
            var gate=GameObject.Find("InnerDungeonDoor").GetComponentInChildren<DungeonDoorInteractable>();
            PlacePlayer(gate.transform.position+Vector3.forward*1.5f+Vector3.up*.25f);
            gate.Use(p.gameObject);
            Check(Vector3.Distance(p.transform.position,GameObject.Find("OuterDungeonDoor").transform.position)<4,"return via gate");
            var caravan=Object.FindAnyObjectByType<CaravanZone>().GetComponent<Collider>().bounds;
            PlacePlayer(caravan.center);
            for(int i=0;i<12;i++)yield return null;
            run.SelectCaravanDecision(CaravanDecisionAction.StayOvernight);
            Check(run.ExecuteSelectedCaravanDecision(out var campNotice) && KistaWorld.Live.plan.rooms.Count>visited,"overnight "+campNotice);
            for(int i=0;i<18;i++)yield return null;
        }
        var zone=Object.FindAnyObjectByType<CaravanZone>();
        var bounds=zone.GetComponent<Collider>().bounds;
        PlacePlayer(bounds.center);
        for(int i=0;i<12;i++)yield return null;
        run.SelectCaravanDecision(CaravanDecisionAction.ReturnToCamp);
        Check(run.ExecuteSelectedCaravanDecision(out var reason),"caravan "+reason);
        for(int i=0;i<43;i++)yield return null;
        Check(Playing("Camp"),"camp");
        run.GoToGuild();
        for(int i=0;i<40;i++)yield return null;
        Check(Playing("Guild"),"guild");
        bag=Object.FindAnyObjectByType<Inventory>();
        p=bag.GetComponent<PlayerAttack>();
        var tray=Object.FindAnyObjectByType<SellZone>();
        var center=tray.GetComponent<Collider>().bounds.center;
        PlacePlayer(center-Vector3.forward*1.4f-Vector3.up*.47f);
        Physics.SyncTransforms();
        int target=0;
        var sale=Object.FindAnyObjectByType<SellButton>();
        for(int i=bag.items.Count-1;i>=0;i--)
        {
            var item=bag.items[i];
            if(item.equipped)continue;
            bool drop=bag.Drop(i,item.quantity,center+Vector3.up*.34f);
            Check(drop,"drop "+item.itemName);
            if(!drop)continue;
            for(int j=0;j<30;j++)yield return null;
            target+=tray.GetLootValue();
            Check(sale.Press(bag),"turn in");
            yield return null;
        }
        Check(run.CurrentQuotaValue==target && target>=run.quotaTarget && trace.Count(x=>x=="Quota")==1,"quota once "+target+" purse "+bag.gold);
        var desk=Object.FindObjectsByType<GuildUpgradeStation>().First();
        int gold=bag.gold;
        desk.Press(bag);
        int after=bag.gold;
        desk.Press(bag);
        Check(after<gold && after==bag.gold && trace.Count(x=>x=="Buy")==1 && trace.Contains("Denied"),"buy then sold");
        if(sound!=null)
        {
            AudioRenderer.Stop();
            float peak=sound.Max(x=>Mathf.Abs(x));
            Debug.Log("IV gameplay peak "+peak+" samples "+sound.Count);
            Check(peak>0 && peak<1,"expedition mix");
            SaveMix(sound,"Expedition");
            sound=null;
        }
        Debug.Log("IV expedition "+string.Join(" ",trace)+" max voices "+AudioCuePlayer.Peak);
    }
}
