using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The small guild as a place, in play mode: the room holds the player and lets them through the door and round the wagon,
// each stop is what one looks at, a full caravan's haul fits on the turn-in floor and counts, the desk turns in once, and
// the chest fills only then.
//   -executeMethod GuildPlaceCheck.Run   prints "GUILDPLACE results N checks, M failures"
[InitializeOnLoad]
public static class GuildPlaceCheck
{
    const string Key="Dungeon.GuildPlaceCheck";
    static int count,errors;static IEnumerator<object> job;
    static GuildPlaceCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("GUILDPLACE FAIL "+what);}else Debug.Log("GUILDPLACE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static string guild;
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){guild=GuildStanding.StorageKey;GuildStanding.StorageKey="Dungeon.Guild.Test";}
        try{job??=Play();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);errors++;}
        GuildStanding.ResetStanding();GuildStanding.StorageKey=guild;
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        Debug.Log($"GUILDPLACE results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static PlayerAttack me;static CharacterController body;
    static void Put(Vector3 at){body.enabled=false;me.transform.position=at+Vector3.up*.1f;body.enabled=true;Physics.SyncTransforms();}
    static IEnumerable<object> Walk(Vector3 dir,int steps){for(int i=0;i<steps;i++){body.Move(dir.normalized*.12f+Vector3.down*.06f);if(i%12==0)yield return null;}yield return null;}
    static string See(Vector3 from,Vector3 at,out Component what)
    {
        what=null;
        if(!Physics.Raycast(from,(at-from).normalized,out var h,3.4f,~0,QueryTriggerInteraction.Ignore))return "nothing";
        what=h.collider.GetComponentInParent<HubStop>();if(!what)what=h.collider.GetComponent<SellButton>();
        return h.collider.name;
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>(),90f))yield return null;
        foreach(var _ in TrialWait.Seconds(2f))yield return null;
        me=DungeonParty.Local<PlayerAttack>();body=me.GetComponent<CharacterController>();
        var hall=GuildHall.Live;var run=RunManager.Instance;
        Ok(hall && GuildHall.Small,"the shop stands");
        var start=me.transform.position;
        Ok(Vector3.ProjectOnPlane(start-GuildHall.PlayerStart,Vector3.up).magnitude<.3f && Vector3.Angle(me.transform.forward,Vector3.forward)<5,$"arriving inside the door, looking in ({start})");
        for(int i=0;i<4;i++)
        {
            var at=start+Vector3.right*.62f*i+Vector3.up*.95f;
            Ok(Physics.OverlapCapsule(at+Vector3.down*.5f,at+Vector3.up*.5f,.3f,~0,QueryTriggerInteraction.Ignore).All(c=>c.transform.IsChildOf(me.transform)),$"room for player {i+1} at x {at.x:F2}");
        }
        // Walls.
        foreach(var (dir,name) in new[]{(Vector3.left,"west"),(Vector3.right,"east"),(Vector3.forward,"north"),(new Vector3(-1,0,-1),"south-west"),(new Vector3(1,0,-1),"south-east")})
        {
            Put(new Vector3(-.5f,0,3));foreach(var _ in Walk(dir,90))yield return null;
            Ok(GuildHall.Indoors(me.transform.position) && me.transform.position.y>-.2f && me.transform.position.y<.6f,$"the {name} wall holds ({me.transform.position})");
        }
        // Through the door, round the wagon, and never out of the yard.
        Put(new Vector3(-.5f,0,1));foreach(var _ in Walk(Vector3.back,24))yield return null;
        Ok(me.transform.position.z<-1.1f,$"the door is open ({me.transform.position})");
        foreach(var x in new[]{-1,1})
        {
            Put(new Vector3(-.5f,0,-1.6f));foreach(var _ in Walk(new Vector3(x,0,0),70))yield return null;
            Ok(x<0?me.transform.position.x<-4.9f:me.transform.position.x>3,$"past the wagon to {(x<0?"the west side":"the guillotine")} ({me.transform.position})");
            foreach(var _ in Walk(new Vector3(x*.3f,0,-1),60))yield return null;
            var p=me.transform.position;
            Ok(p.x>-7.8f && p.x<6.8f && p.z>-6.9f && p.y>-.3f,$"the yard's fence holds ({p})");
        }
        var wagon=CaravanDressing.Live;var zone=Object.FindAnyObjectByType<CaravanZone>();
        Ok(wagon && zone && Vector3.ProjectOnPlane(wagon.transform.position-zone.transform.position,Vector3.up).magnitude<1,"the wagon stands round its cargo zone");
        Put(new Vector3(-4,0,-4.5f));foreach(var _ in Walk(Vector3.right,30))yield return null;
        Ok(me.transform.position.y>.25f && zone.IsPlayerInside(me.gameObject),$"up the step into the wagon ({me.transform.position})");
        var post=Object.FindObjectsByType<TravelButton>(FindObjectsSortMode.None);
        Ok(post.Any(b=>b.GetComponent<Collider>().enabled && b.gameObject.activeInHierarchy),"the way back to camp can be pressed");
        // What one looks at.
        foreach(var (kind,from) in new[]{(StopKind.Counter,new Vector3(-2.7f,1.5f,5.2f)),(StopKind.Smith,new Vector3(-3,1.5f,4)),(StopKind.Mystic,new Vector3(2.3f,1.5f,4))})
        {
            var stop=HubStop.Of(kind);
            Ok(stop,$"{kind} stands");if(!stop)continue;
            var hit=See(from,kind==StopKind.Counter?new Vector3(-2.6f,.8f,7):stop.Centre,out var what);
            Ok(what==stop,$"looking at {stop.Title} from {from} finds it ({hit})");
            var figure=stop.GetComponentInChildren<CoreFigure>();
            hit=See(from,figure.transform.position+Vector3.up*1.45f,out what);
            Ok(what==stop,$"and so does looking at its keeper ({hit})");
            Ok(stop.GetComponentsInChildren<Collider>().All(c=>c.enabled==false || !c.GetComponent<GuildUpgradeStation>()),"its old desks cannot be pressed themselves");
        }
        var desk=Object.FindAnyObjectByType<SellButton>();
        var got=See(new Vector3(-1.22f,1.5f,5.6f),desk.transform.position,out var pressed);
        Ok(pressed==desk,$"the desk's middle is the turn-in itself ({got})");
        // A full haul: as heavy as the caravan can ever carry, laid on the floor.
        var sell=Object.FindAnyObjectByType<SellZone>();
        var kinds=Resources.LoadAll<ItemDefinition>("").Where(d=>d.worldPrefab && d.value>0 && d.weight>0 && d.worldPrefab.GetComponent<LootItem>()).OrderBy(d=>d.name).ToList();
        var dice=new System.Random(4);float weight=0,most=60+35*CaravanWorks.Fittings.First(f=>f.id=="cargo").prices.Length;
        var haul=new List<LootItem>();
        while(weight<most && haul.Count<60)
        {
            var d=kinds[dice.Next(kinds.Count)];
            // A sunflower over the floor's oval, dropped from the hand.
            int i=haul.Count;float r=Mathf.Sqrt((i%30+.5f)/30)*.86f,a=i*2.39996f;
            var at=sell.transform.position+new Vector3(Mathf.Cos(a)*r*1.5f,.55f+.25f*(i/30),Mathf.Sin(a)*r*1.05f);
            haul.Add(Object.Instantiate(d.worldPrefab,at,Quaternion.Euler(0,dice.Next(360),0)).GetComponent<LootItem>());weight+=d.weight;
            yield return null;
        }
        foreach(var _ in TrialWait.Seconds(3f))yield return null;
        foreach(var l in haul.Where(l=>l && Vector3.ProjectOnPlane(l.transform.position-sell.transform.position,Vector3.up).magnitude>1.3f))Debug.Log($"GUILDPLACE far {l.itemName} at {l.transform.position-sell.transform.position}");
        // A round piece can roll off a pile this high. It lies in the hall and rightly does not count: put back, as anyone would.
        for(int turn=0;turn<3;turn++)
        {
            var area=sell.GetComponent<Collider>().bounds;
            var strayed=haul.Where(l=>l && Mathf.Abs(l.transform.position.y)<1.6f && (Mathf.Abs(l.transform.position.x-area.center.x)>area.extents.x || Mathf.Abs(l.transform.position.z-area.center.z)>area.extents.z)).ToList();
            if(strayed.Count==0)break;
            foreach(var l in strayed)
            {
                Debug.Log($"GUILDPLACE rolled off {l.itemName} at {l.transform.position-sell.transform.position}; put back");
                var body=l.GetComponent<Rigidbody>();if(body)body.linearVelocity=body.angularVelocity=Vector3.zero;
                l.transform.position=sell.transform.position+Vector3.up*.9f;Physics.SyncTransforms();if(body)body.WakeUp();
                foreach(var _ in TrialWait.Seconds(1f))yield return null;
            }
        }
        int worth=haul.Where(l=>l).Sum(l=>l.TotalValue);
        var lost=haul.Where(l=>!l || Mathf.Abs(l.transform.position.y)>1.6f || l.transform.position.y<-.1f).ToList();
        Ok(lost.Count==0,$"{haul.Count} pieces, {weight:F0} lb of {kinds.Count} kinds, lie on the floor ({lost.Count} fell away)");
        var inside=(HashSet<LootItem>)typeof(SellZone).GetField("lootInZone",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(sell);
        foreach(var l in haul.Where(l=>l && !inside.Contains(l)))Debug.Log($"GUILDPLACE uncounted {l.itemName} at {l.transform.position-sell.transform.position}, {l.GetComponent<Collider>()?.bounds.size}, body asleep {l.GetComponent<Rigidbody>()?.IsSleeping()}");
        Ok(sell.GetLootCount()==haul.Count && sell.GetLootValue()==worth,$"and every one counts ({sell.GetLootCount()} of {haul.Count}, {sell.GetLootValue()} of {worth})");
        // Turned in once, and the chest follows only then.
        var chest=hall.Chest;float before=chest.Shown;int paid=run.CurrentQuotaValue,gold=me.GetComponent<Inventory>().gold;
        Ok(Mathf.Approximately(before,paid/(float)run.quotaTarget),$"the chest shows what is paid ({before:F2})");
        foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        Ok(chest.Shown==before,"loot on the floor alone moves nothing");
        bool did=desk.Press(me.GetComponent<Inventory>());yield return null;
        int now=run.CurrentQuotaValue;bool again=desk.Press(me.GetComponent<Inventory>());yield return null;
        Ok(did && now==paid+worth && !again && run.CurrentQuotaValue==now,$"turned in once: {paid} to {run.CurrentQuotaValue}, the second press refused");
        Ok(me.GetComponent<Inventory>().gold>gold && haul.All(l=>!l),"paid, and the floor is clear");
        Ok(chest.Shown<now/(float)run.quotaTarget,"the heap rises rather than jumps");
        foreach(var _ in TrialWait.Seconds(1.6f))yield return null;
        float full=now/(float)run.quotaTarget;
        Ok(Mathf.Approximately(chest.Shown,full) && Mathf.Approximately(chest.coins.localScale.y,full>1?Mathf.Lerp(1,QuotaChest.Brim,Mathf.Clamp01((full-1)/.1f)):QuotaChest.Heap(full))
            && Mathf.Approximately(chest.marker.localPosition.y,Mathf.Lerp(QuotaChest.Low,QuotaChest.High,Mathf.Clamp01(full))),$"and stands at {full:P0} (heap {chest.coins.localScale.y:F2}, pointer {chest.marker.localPosition.y:F2})");
        // The keepers live.
        Put(new Vector3(-3,0,5.4f));var smith=HubStop.Of(StopKind.Smith).GetComponentInChildren<CoreFigure>().transform;var q=smith.rotation;var tall=smith.localScale.y;float moved=0;
        foreach(var _ in TrialWait.Seconds(2.5f)){moved=Mathf.Max(moved,Mathf.Abs(smith.localScale.y-tall));yield return null;}
        Ok(Quaternion.Angle(q,smith.rotation)>3 && moved>0,$"the Smith turns to a visitor ({Quaternion.Angle(q,smith.rotation):F0} degrees) and breathes");
    }
}
