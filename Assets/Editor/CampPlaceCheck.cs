using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// The small camp as a place, in play mode, with nothing bought and with everything bought: the fence holds, each stop is what
// one looks at, a player can walk between all of them, every facility shows, and what fights in the pen stays there.
//   -executeMethod CampPlaceCheck.Run   prints "CAMPPLACE results N checks, M failures" and "CAMPPLACE lane ..."
[InitializeOnLoad]
public static class CampPlaceCheck
{
    const string Key="Dungeon.CampPlaceCheck";
    static int count,errors;static IEnumerator<object> job;static string works;
    static CampPlaceCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("CAMPPLACE FAIL "+what);}else Debug.Log("CAMPPLACE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){works=CampWorks.StorageKey;CampWorks.StorageKey="Dungeon.Camp.Test";CampWorks.ResetCamp();CampWorks.Show();}
        try{job??=Play();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);errors++;}
        CampWorks.ResetCamp();CampWorks.StorageKey=works;
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        Debug.Log($"CAMPPLACE results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    // Everything bought, in this check's own store.
    public static void BuyAll()
    {
        foreach(var f in CampWorks.Facilities)PlayerPrefs.SetInt(CampWorks.StorageKey+".Level."+f.id,f.gold.Length);
        CampWorks.Show();
    }
    static PlayerAttack me;static CharacterController body;
    static void Put(Vector3 at){body.enabled=false;me.transform.position=at+Vector3.up*.1f;body.enabled=true;Physics.SyncTransforms();}
    static IEnumerable<object> Walk(Vector3 dir,int steps){for(int i=0;i<steps;i++){body.Move(dir.normalized*.12f+Vector3.down*.06f);if(i%12==0)yield return null;}yield return null;}
    static bool Free(Vector3 at,float r)
    {
        foreach(var c in Physics.OverlapCapsule(at+Vector3.up*(r+.3f),at+Vector3.up*Mathf.Max(r+.3f,1.75f-r),r,~0,QueryTriggerInteraction.Ignore))
            if(!c.transform.IsChildOf(me.transform))return false;
        return true;
    }
    // The widest body that still gets from one place to another, and where it is tightest: a flood fill over a 10 cm grid.
    const float X0=-7,Z0=-5.6f,Cell=.1f;const int W=150,H=140;
    static float[] room;
    static void Measure()
    {
        room=new float[W*H];
        for(int z=0;z<H;z++)for(int x=0;x<W;x++)
        {
            var at=new Vector3(X0+x*Cell,0,Z0+z*Cell);float r=0;
            for(float t=.2f;t<=1.01f;t+=.05f){if(!Free(at,t))break;r=t;}
            room[z*W+x]=r;
        }
    }
    static (float wide,Vector3 at) Lane(Vector3 a,Vector3 b)
    {
        // Widest path (a maximum-bottleneck search): always step on from the roomiest cell reached so far.
        int I(Vector3 p)=>Mathf.RoundToInt((p.z-Z0)/Cell)*W+Mathf.RoundToInt((p.x-X0)/Cell);
        int from=I(a),to=I(b);
        var open=new SortedSet<(float r,int i)>(Comparer<(float r,int i)>.Create((p,q)=>p.r!=q.r?q.r.CompareTo(p.r):p.i.CompareTo(q.i)));
        var best=new Dictionary<int,(float r,int tight)>{[from]=(room[from],from)};open.Add((room[from],from));
        while(open.Count>0)
        {
            var (r,i)=open.Min;open.Remove(open.Min);
            if(i==to)break;
            foreach(int d in new[]{-1,1,-W,W})
            {
                int n=i+d;if(n<0 || n>=room.Length || room[n]<=0)continue;
                var w=room[n]<r?(room[n],n):(r,best[i].tight);
                if(best.TryGetValue(n,out var had) && had.r>=w.Item1)continue;
                best[n]=w;open.Add((w.Item1,n));
            }
        }
        if(!best.TryGetValue(to,out var end))return (0,default);
        return (end.r*2,new Vector3(X0+end.tight%W*Cell,0,Z0+end.tight/W*Cell));
    }
    static IEnumerable<object> Lanes(string when)
    {
        Measure();yield return null;
        var start=new Vector3(0,0,0);float least=99;
        foreach(var (name,at) in new[]{("the map table",new Vector3(-4,0,-1.7f)),("a stand before the stores",new Vector3(-.2f,0,-2.3f)),("the wagon's step",new Vector3(-.3f,0,-3.6f)),("the lane north of the wagon",new Vector3(3,0,-.2f)),("the training pen",new Vector3(-1.6f,0,3))})
        {
            var l=Lane(start,at);least=Mathf.Min(least,l.wide);
            Debug.Log($"CAMPPLACE lane {when}: to {name} {l.wide:F2} m, tightest at {l.at.x:F1}, {l.at.z:F1}");
            // A player is one metre across.
            Ok(l.wide>=1,$"{when}: a player gets to {name} ({l.wide:F2} m)");
        }
        // All the way round the fire.
        var around=new[]{new Vector3(-2,0,-.4f),new Vector3(-3.8f,0,-2.2f),new Vector3(-2,0,-4),new Vector3(-.3f,0,-2.2f)};
        for(int i=0;i<4;i++){var l=Lane(around[i],around[(i+1)%4]);Debug.Log($"CAMPPLACE lane {when}: round the fire {around[i]} to {around[(i+1)%4]} {l.wide:F2} m at {l.at}");}
    }
    static Component See(Vector3 from,Vector3 at,out string name)
    {
        name="nothing";
        if(!Physics.Raycast(from,(at-from).normalized,out var h,3.4f,~0,QueryTriggerInteraction.Ignore))return null;
        name=h.collider.name;return h.collider.GetComponentInParent<HubStop>();
    }
    static IEnumerable<object> Holds(string when)
    {
        foreach(var from in new[]{new Vector3(-.2f,0,0),new Vector3(-4,0,-.2f),new Vector3(4.5f,0,-.1f)})
        foreach(var dir in new[]{Vector3.left,Vector3.right,Vector3.back,Vector3.forward,new Vector3(-1,0,-1),new Vector3(1,0,-1),new Vector3(1,0,1)})
        {
            Put(from);foreach(var _ in Walk(dir,130))yield return null;
            var p=me.transform.position;
            if(p.x>-6.7f && p.x<7.5f && p.z>-5.2f && p.z<8.2f && p.y>-.2f && p.y<1.6f)continue;
            Ok(false,$"{when}: from {from} toward {dir} one gets out, to {p}");yield break;
        }
        Ok(true,$"{when}: the fence holds from three places in seven directions");
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>() && CampHub.Current,90f))yield return null;
        foreach(var _ in TrialWait.Seconds(2f))yield return null;
        me=DungeonParty.Local<PlayerAttack>();body=me.GetComponent<CharacterController>();
        var hub=CampHub.Current;
        Ok(CampHub.Small && hub.Seats.Count==4,"the small camp stands, with four seats");
        Ok(!Object.FindObjectsByType<TravelButton>(FindObjectsSortMode.None).Any(b=>b.isActiveAndEnabled),"the caravan's two posts are put away");
        Ok(CampWorks.Pieces==0,"nothing bought, nothing shown");
        var home=me.transform.position;
        for(int i=0;i<4;i++){var at=home+Vector3.right*.75f*i;at.y=0;Ok(Free(at,.3f),$"room for player {i+1} at {at}");}
        foreach(var _ in Holds("nothing bought"))yield return null;
        foreach(var _ in Lanes("nothing bought"))yield return null;
        // Every facility at every level: one step at a time, and then all.
        foreach(var f in CampWorks.Facilities)for(int l=1;l<=f.gold.Length;l++)
        {
            int had=CampWorks.Pieces;PlayerPrefs.SetInt(CampWorks.StorageKey+".Level."+f.id,l);CampWorks.Show();yield return null;
            Ok(CampWorks.Pieces==had+1,$"{f.name} {l} adds one piece");
        }
        Physics.SyncTransforms();
        var shown=GameObject.Find("Camp facilities").GetComponentsInChildren<Renderer>();
        foreach(var r in shown)Ok(r.bounds.min.x>-7 && r.bounds.max.x<7.6f && r.bounds.min.z>-5.4f && r.bounds.max.z<1.1f && r.bounds.min.y>-.1f,$"{r.name} stands inside ({r.bounds.min} to {r.bounds.max})");
        foreach(var _ in Holds("everything bought"))yield return null;
        foreach(var _ in Lanes("everything bought"))yield return null;
        foreach(var (kind,from) in new[]{(StopKind.Fire,new Vector3(-.4f,1.5f,-.6f)),(StopKind.Fire,new Vector3(-3.7f,1.5f,-3.8f)),(StopKind.Table,new Vector3(-3.6f,1.5f,-2)),(StopKind.Caravan,new Vector3(-.2f,1.5f,-2.3f))})
        {
            var stop=HubStop.Of(kind);Ok(stop,$"{kind} stands");if(!stop)continue;
            var what=See(from,stop.Centre,out var hit);
            Ok(what==stop,$"looking at {stop.Title} from {from} finds it ({hit})");
        }
        // The pen: every partner has a floor there, and no way out.
        var pen=CampHub.YardCentre;
        foreach(var id in new[]{"Hunt/Scavenger","Hunt/Hound","Hunt/Brute"}.Concat(new[]{Tribe.Crystalback,Tribe.Burrower,Tribe.Sentinel,Tribe.Deepcrawler}.Select(t=>"World/Hollowdeep/Creatures/"+t)))
        {
            var def=Resources.Load<MonsterDefinition>(id);if(!def || !def.prefab){Ok(false,id+" is missing");continue;}
            var agent=def.prefab.GetComponent<NavMeshAgent>();float r=agent?agent.radius*def.prefab.transform.localScale.x:.5f;
            Ok(NavMesh.SamplePosition(pen,out var g,1,NavMesh.AllAreas) && Free(g.position+Vector3.up*.05f,Mathf.Min(r,1)),$"{id} fits in the pen (radius {r:F2} m)");
        }
        NavMesh.SamplePosition(pen,out var floor,1,NavMesh.AllAreas);
        foreach(var at in new[]{new Vector3(0,0,0),new Vector3(-4,0,-3),new Vector3(4,0,-.1f),new Vector3(5,0,6)})
        {
            var path=new NavMeshPath();bool on=NavMesh.SamplePosition(at,out var g,.6f,NavMesh.AllAreas);
            Ok(!on || !NavMesh.CalculatePath(floor.position,g.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete,$"no path leads from the pen to {at}");
        }
        // A bout: the bar goes up, the partner stays in, no strike passes the bar, and leaving ends it.
        Put(new Vector3(.2f,0,3));me.GetComponent<Health>().RestoreFullHealth();yield return null;
        Ok(!hub.Bar.activeSelf,"the gate is open before a bout");
        Ok(hub.Ring() && hub.BoutActive,$"the bell starts a bout ({hub.LastBout})");
        yield return null;yield return null;
        Ok(hub.Bar.activeSelf,"the bar goes across the gate");
        Ok(Physics.Linecast(new Vector3(-1.6f,1.2f,-.3f),new Vector3(-1.6f,1.2f,2.4f),~0,QueryTriggerInteraction.Ignore),"and nothing is struck through it");
        Put(new Vector3(-1.6f,0,2.2f));foreach(var _ in Walk(Vector3.back,40))yield return null;
        Ok(me.transform.position.z>1,$"nor walked through ({me.transform.position})");
        var foe=hub.Pack.FirstOrDefault();bool stays=true;
        Put(new Vector3(-1.6f,0,-1));
        float began=Time.time;
        foreach(var _ in TrialWait.Seconds(5f)){if(foe){var p=foe.transform.position;stays&=p.x>-6.8f && p.x<1.6f && p.z>.9f && p.z<8.3f;}if(!hub.BoutActive)break;yield return null;}
        Ok(stays,"the partner never leaves the pen");
        Ok(!hub.BoutActive,$"with nobody in the pen the bout ends ({Time.time-began:F1} s, {hub.LastBout})");
        yield return null;yield return null;
        Ok(!hub.Bar.activeSelf,"and the gate opens again");
    }
}
