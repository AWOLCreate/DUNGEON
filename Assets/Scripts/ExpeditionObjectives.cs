using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 26 (sections 133-136): optional objectives that span the nights of an expedition.
// Some expeditions (not all, and only when another night remains to supply what they need) hold one:
//   A sealed mechanism: found on the first night, it wants brass cogs that turn up only in the halls the dungeon grows
//   overnight. Brought back to it, they open a sealed chamber: an ancient relic, a skill shard, rare materials.
//   A lost survey: three carved markers, the later ones only in new halls. The last one points to the survey's cache.
// Clues found, cogs recovered, the mechanism restored and the reward given are kept per expedition across nights and
// reloads, and never reset overnight; the reward is given once (its own guild transaction). The party may ignore an
// objective and extract whenever they like.
public static class ExpeditionObjectives
{
    [System.Serializable] public sealed class Piece{public string room;public bool taken;}
    [System.Serializable] public sealed class Record
    {
        public string kind,destination,expedition,room;
        public int startDay,needed;
        public List<Piece> pieces=new();
        public bool restored,rewarded;
        public int Found=>pieces.Count(p=>p.taken);
        public int Placed=>pieces.Count;
    }
    public static string StorageKey="Dungeon.Objective";
    public static Record Live {get;private set;}
    public static event System.Action<Record,string> Changed;
    public static ItemDefinition Cog=>Resources.Load<ItemDefinition>("Objectives/VaultCog");
    public static ItemDefinition Relic=>Resources.Load<ItemDefinition>("Objectives/AncientRelic");
    static string Key(string destination,string expedition)=>$"{StorageKey}.{destination}.{expedition}";
    public static Record Load(string destination,string expedition)
    {
        var json=PlayerPrefs.GetString(Key(destination,expedition),"");
        return string.IsNullOrEmpty(json)?null:JsonUtility.FromJson<Record>(json);
    }
    public static void Save(Record r){if(r==null)return;PlayerPrefs.SetString(Key(r.destination,r.expedition),JsonUtility.ToJson(r));PlayerPrefs.Save();}
    public static string Describe(Record r)
    {
        if(r==null)return "";
        if(r.kind=="mechanism")
            return r.rewarded?"The sealed chamber stands open.":$"A sealed mechanism wants {r.needed} brass cogs ({Mathf.Min(r.Found,r.needed)} recovered). New halls may hold them.";
        return r.rewarded?"The survey's cache is found.":$"A lost survey: {r.Found} of {r.needed} markers found. The rest lie in halls not yet grown.";
    }

    // Called when an expedition's world is staged for the night.
    public static void Attach(KistaWorld w)
    {
        if(!w || w.plan==null)return;
        var host=w.GetComponent<ObjectiveSite>()??w.gameObject.AddComponent<ObjectiveSite>();
        host.world=w;
        host.Prepare();
    }
    // Whether this expedition holds an objective, and which. Decided on its first night only.
    public static Record Decide(KistaPlan plan,int day,int maxDays)
    {
        var r=Load(plan.destination,plan.expedition);
        string force="";
#if UNITY_EDITOR
        force=UnityEditor.SessionState.GetString("Dungeon.Objective.Force","");
#endif
        if(r!=null || force=="none")return Live=r;
        if(day>1 && force=="")return Live=null;
        if(day>=maxDays)return Live=null;      // no later night could supply what it needs
        var rng=new System.Random(plan.seed*31+7);
        float chance=.45f*ExpeditionModifiers.Live.royal;
        if(force=="" && rng.NextDouble()>=chance){PlayerPrefs.SetString(Key(plan.destination,plan.expedition),"");return Live=null;}
        string kind=force!=""?force:rng.NextDouble()<.55?"mechanism":"survey";
        r=new Record{kind=kind,destination=plan.destination,expedition=plan.expedition,startDay=day,needed=kind=="mechanism"?2+rng.Next(2):3};
        Save(r);
        return Live=r;
    }
    public static void Taken(Record r,Piece p,Inventory bag)
    {
        if(p.taken)return;
        p.taken=true;Save(r);
        if(r.kind=="mechanism")Changed?.Invoke(r,$"A brass cog ({r.Found} of {r.needed}).");
        else if(r.Found>=r.needed)Changed?.Invoke(r,"The last survey marker points to a cache.");
        else Changed?.Invoke(r,$"A survey marker ({r.Found} of {r.needed}). It points deeper.");
    }
    // The reward is one guild transaction: a reload, a second visit or a second player cannot draw it twice.
    public static bool Reward(Record r,Vector3 at,System.Action<ItemDefinition,Vector3> drop)
    {
        if(r==null || r.rewarded)return false;
        if(!GuildStanding.Award($"objective:{r.destination}:{r.expedition}",r.kind=="mechanism"?40:25,r.kind=="mechanism"?"Restored a sealed mechanism":"Found a lost survey's cache"))return false;
        r.rewarded=true;Save(r);
        var rng=new System.Random(r.expedition.GetHashCode());
        var drops=new List<ItemDefinition>();
        if(r.kind=="mechanism")drops.Add(Relic);
        drops.Add(SkillShards.Pick(rng));
        if(r.destination=="hollowdeep")foreach(var id in new[]{"hollowsteel","azure","gold"}.Take(r.kind=="mechanism"?3:2))drops.Add(CampWorks.Mineral(id));
        else if(r.kind=="survey")drops.Add(Relic);
        int i=0;foreach(var d in drops.Where(d=>d))drop(d,at+Quaternion.Euler(0,i++*60,0)*Vector3.forward*1.2f+Vector3.up*.5f);
        var cur=ExpeditionJournal.Current;
        if(cur!=null)cur.notable.Add(r.kind=="mechanism"?"Restored a sealed mechanism and opened its chamber":"Followed a lost survey to its cache");
        Changed?.Invoke(r,r.kind=="mechanism"?"The mechanism turns. A sealed chamber opens.":"The survey's cache.");
        return true;
    }
    public static void Forget(string destination,string expedition){PlayerPrefs.DeleteKey(Key(destination,expedition));Live=null;}
}

// The objective's presence in the dungeon on a night: the mechanism, and the pieces in this night's halls.
public sealed class ObjectiveSite:MonoBehaviour
{
    public KistaWorld world;
    public ExpeditionObjectives.Record Record {get;private set;}
    public Transform Mechanism {get;private set;}
    public readonly List<(ExpeditionObjectives.Piece piece,Transform at)> Pieces=new();
    public string Said {get;private set;}="";
    // The world grows in place overnight and stages again: each staging lays out that night's pieces afresh.
    public int Day {get;private set;}
    public void Prepare()
    {
        StopAllCoroutines();
        ExpeditionObjectives.Changed-=Heard;
        if(Mechanism)Destroy(Mechanism.gameObject);
        foreach(var (_,t) in Pieces)if(t)Destroy(t.gameObject);
        Pieces.Clear();Record=null;Day=0;
        StartCoroutine(Lay());
    }
    IEnumerator Lay()
    {
        yield return null;
        for(int i=0;i<600 && (!world || world.Rooms.Length==0 || world.Rooms.Length<world.plan.rooms.Count);i++)yield return null;
        yield return new WaitForSeconds(.5f);
        if(!world || DungeonParty.Guest)yield break;
        var rm=RunManager.Instance;
        Record=ExpeditionObjectives.Decide(world.plan,world.plan.day,rm?rm.maxDays:3);
        if(Record==null)yield break;
        ExpeditionObjectives.Changed+=Heard;
        var rooms=world.Rooms;var plan=world.plan.rooms;
        var rng=new System.Random(world.plan.seed*17+world.plan.day);
        // The mechanism (or the first marker) in a hall of the first night, away from the entrance.
        if(string.IsNullOrEmpty(Record.room))
        {
            var first=Enumerable.Range(1,rooms.Length-1).Where(i=>plan[i].day<=Record.startDay && i!=world.plan.boss).ToList();
            if(first.Count==0)yield break;
            int pick=first[first.Count/2+rng.Next(Mathf.Max(1,first.Count/2))%first.Count];
            // A hall with level floor for the vault, the first such from there on.
            if(Record.kind=="mechanism"){int from=first.IndexOf(pick);for(int k=0;k<first.Count;k++){int c=first[(from+k)%first.Count];if(Place(c,out _)>=1.5f){pick=c;break;}}}
            Record.room=plan[pick].id;
            if(Record.kind=="survey")Record.pieces.Add(new ExpeditionObjectives.Piece{room=plan[pick].id});
            ExpeditionObjectives.Save(Record);
        }
        // Pieces only in halls grown after the objective began (one or two a night).
        if(!Record.rewarded && world.plan.day>Record.startDay && Record.Placed<Record.needed)
        {
            var fresh=Enumerable.Range(1,rooms.Length-1).Where(i=>plan[i].day==world.plan.day && plan[i].day>Record.startDay && i!=world.plan.boss).OrderBy(_=>rng.Next()).ToList();
            int nightsLeft=Mathf.Max(1,(rm?rm.maxDays:3)-world.plan.day+1);
            int want=Mathf.Min(fresh.Count,Mathf.CeilToInt((Record.needed-Record.Placed)/(float)nightsLeft));
            if(world.plan.day>=(rm?rm.maxDays:3))want=Mathf.Min(fresh.Count,Record.needed-Record.Placed);
            foreach(var i in fresh.Take(want))Record.pieces.Add(new ExpeditionObjectives.Piece{room=plan[i].id});
            ExpeditionObjectives.Save(Record);
        }
        int Index(string id){for(int i=0;i<plan.Count;i++)if(plan[i].id==id)return i;return -1;}
        Vector3 Spot(int i,float off)
        {
            var at=rooms[i].position+Quaternion.Euler(0,off,0)*Vector3.forward*Mathf.Min(2.5f,plan[i].width*.25f);
            if(UnityEngine.AI.NavMesh.SamplePosition(at,out var g,4,UnityEngine.AI.NavMesh.AllAreas))at=g.position;
            return at;
        }
        if(Record.kind=="mechanism")
        {
            int m=Index(Record.room);
            if(m>=0)Mechanism=Stand(m);
        }
        foreach(var p in Record.pieces.Where(p=>!p.taken))
        {
            int i=Index(p.room);if(i<0)continue;
            var t=Record.kind=="mechanism"?Loose(Spot(i,200))
                                         :Build("Survey marker",Spot(i,120),new Color(.7f,.7f,.62f),PrimitiveType.Cube,new Vector3(.4f,1.2f,.25f));
            Pieces.Add((p,t));
        }
        Day=world.plan.day;
        Debug.Log($"OBJECTIVE {Record.kind} day {world.plan.day}: {ExpeditionObjectives.Describe(Record)} ({Pieces.Count} here)");
    }
    public SealedVault Vault {get;private set;}
    // The vault takes nearly two metres of floor: level, where the hall is widest near its middle, so it blocks no way and stands in
    // no pillar and on no step. How good the best place is, or below 1 where there is none.
    float Place(int i,out Vector3 best)
    {
        var middle=world.Rooms[i].position;float wide=Mathf.Min(world.plan.rooms[i].width,world.plan.rooms[i].length);best=middle;float room=-9;
        for(int ring=1;ring<=6 && room<2.5f;ring++)for(int k=0;k<12;k++)
        {
            var at=middle+Quaternion.Euler(0,45+k*30,0)*Vector3.forward*Mathf.Min(1+ring*.8f,wide*.38f);
            if(!UnityEngine.AI.NavMesh.SamplePosition(at,out var g,1.5f,UnityEngine.AI.NavMesh.AllAreas) || !UnityEngine.AI.NavMesh.FindClosestEdge(g.position,out var edge,UnityEngine.AI.NavMesh.AllAreas))continue;
            float free=Mathf.Min(edge.distance,2.6f);
            if(Physics.CheckCapsule(g.position+Vector3.up*1.2f,g.position+Vector3.up*1.5f,1.05f,~0,QueryTriggerInteraction.Ignore))free-=3;
            float low=float.MaxValue,high=float.MinValue;
            for(int n=0;n<17;n++)
            {
                var foot=g.position+(n==16?Vector3.zero:Quaternion.Euler(0,n*45,0)*Vector3.forward*(n<8?.95f:1.6f));
                float y=Physics.Raycast(foot+Vector3.up*1.4f,Vector3.down,out var hit,3,~0,QueryTriggerInteraction.Ignore)?hit.point.y:g.position.y-9;low=Mathf.Min(low,y);high=Mathf.Max(high,y);
            }
            if(high-low>.12f)free-=3;
            if(free>room+.05f){room=free;best=new Vector3(g.position.x,high-low<=.12f?high:g.position.y,g.position.z);}
        }
        return room;
    }
    // With its spindles towards the middle, where people come from.
    Transform Stand(int i)
    {
        Place(i,out var best);var middle=world.Rooms[i].position;
        var prefab=Resources.Load<GameObject>("Objectives/Vault/SealedVault");
        var way=middle-best;way.y=0;var o=Instantiate(prefab,best,way.sqrMagnitude>.2f?Quaternion.LookRotation(way):Quaternion.identity,transform);o.name="Sealed mechanism";
        Vault=o.GetComponent<SealedVault>();Vault.Set(Record.needed,Record.restored);return o.transform;
    }
    // A lost cog, turning where it hangs, with a little light of its own to be found by.
    Transform Loose(Vector3 at)
    {
        var o=Instantiate(Resources.Load<GameObject>("Objectives/Vault/VaultCogModel"),at+Vector3.up*.75f,Quaternion.identity,transform);o.name="Brass cog";
        var glow=new GameObject("Glow").AddComponent<Light>();glow.transform.SetParent(o.transform,false);glow.transform.localPosition=new Vector3(0,.45f,0);glow.color=new Color(1,.74f,.38f);glow.range=3.5f;glow.intensity=1.3f;
        return o.transform;
    }
    void OnDestroy(){ExpeditionObjectives.Changed-=Heard;}
    void Heard(ExpeditionObjectives.Record r,string what){Said=what;RunManager.Instance?.Notify(what);}
    Transform Build(string name,Vector3 at,Color colour,PrimitiveType shape,Vector3 size,float lift=0)
    {
        var go=GameObject.CreatePrimitive(shape);go.name=name;
        ColliderStrip.Strip(go);
        go.transform.SetParent(transform,true);
        go.transform.position=at+Vector3.up*(size.y+lift);go.transform.localScale=size;
        var src=Resources.Load<Material>("ExpeditionUnlit");
        var m=src?new Material(src):new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.color=colour;go.GetComponent<Renderer>().sharedMaterial=m;
        var glow=new GameObject("Glow").AddComponent<Light>();glow.transform.SetParent(go.transform,false);glow.transform.localPosition=Vector3.up;
        glow.color=colour;glow.range=4;glow.intensity=1.2f;
        return go.transform;
    }
    void Update()
    {
        if(Record==null)return;
        var me=DungeonParty.Local<PlayerAttack>();if(!me)return;
        var bag=me.GetComponent<Inventory>();
        Vector3 at=me.transform.position;
        for(int i=Pieces.Count-1;i>=0;i--)
        {
            var (p,t)=Pieces[i];
            if(!t){Pieces.RemoveAt(i);continue;}
            t.Rotate(0,40*Time.deltaTime,0);
            if((t.position-at).sqrMagnitude>2.2f*2.2f)continue;
            if(Record.kind=="mechanism"){var cog=ExpeditionObjectives.Cog.Create();if(!bag || !bag.AddItem(cog))continue;}
            ExpeditionObjectives.Taken(Record,p,bag);
            Pieces.RemoveAt(i);
            if(Record.kind=="survey" && Record.Found>=Record.needed)ExpeditionObjectives.Reward(Record,t.position,Drop);
            Destroy(t.gameObject);
        }
        // What it kept is given when it stands open. Left half way (a night passed, the game closed), it is found open and gives it then.
        if(Record.kind=="mechanism" && Vault && Record.restored && !Record.rewarded && Vault.Open)
            ExpeditionObjectives.Reward(Record,Mechanism.position,Drop);
        if(Record.kind=="mechanism" && Mechanism && !Record.restored && (Mechanism.position-at).sqrMagnitude<3f*3f)
        {
            int have=bag?bag.items.Where(x=>x.definition==ExpeditionObjectives.Cog).Sum(x=>x.quantity):0;
            if(have>=Record.needed)
            {
                int left=Record.needed;
                while(left>0){var it=bag.items.First(x=>x.definition==ExpeditionObjectives.Cog);int k=Mathf.Min(left,it.quantity);bag.Remove(bag.items.IndexOf(it),k);left-=k;}
                Record.restored=true;ExpeditionObjectives.Save(Record);
                Vault.Restore(at+Vector3.up*1.1f);
            }
            else if(Time.frameCount%240==0)RunManager.Instance?.Notify(ExpeditionObjectives.Describe(Record));
        }
    }
    public int Drops {get;private set;}
    void Drop(ItemDefinition item,Vector3 at)
    {
        if(!item || !item.worldPrefab)return;
        // Beside the open vault, never inside it.
        if(Vault && Record.kind=="mechanism")at=Mechanism.position+Quaternion.Euler(0,(Drops%5-2)*24,0)*Mechanism.forward*1.75f+Vector3.up*.6f;
        var loot=Instantiate(item.worldPrefab,at,Quaternion.identity);
        loot.GetComponent<LootItem>().SetData(item.Create());
        // The relic lies in the cradle that rose with it, to be taken from there.
        if(Vault && Vault.Open && item==ExpeditionObjectives.Relic)
        {
            if(loot.TryGetComponent<Rigidbody>(out var body))body.isKinematic=true;
            loot.transform.SetPositionAndRotation(Vault.seat.position-Vector3.up*.13f,Mechanism.rotation);
        }
        Drops++;
    }
}
