using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// What an expedition's modifiers put in the dungeon that no other system already owns, and how a hidden modifier is found.
// Arcane Disturbance: drifting violet motes in some rooms that restore mana when walked through.
// Territorial Conflict: creatures of different kinds that come near each other while idle fall to fighting.
// Discovery: a hidden modifier becomes known the first time the player meets its sign.
public sealed class ModifierSigns:MonoBehaviour
{
    public static int Motes {get;private set;}
    public static int Rivalries {get;private set;}
    public static string LastFound="";
    readonly List<GameObject> motes=new();
    readonly HashSet<MonsterBrain> started=new();
    KistaWorld world;
    int dressed;
    float nextLook;

    public static void Attach(KistaWorld w)
    {
        var s=w.GetComponent<ModifierSigns>()??w.gameObject.AddComponent<ModifierSigns>();
        s.world=w;
    }
    void Update()
    {
        if(!world)world=KistaWorld.Live;
        // Phase X 30: the tier's share of creatures' blows against the party.
        ExpeditionDifficulty.Guard(DungeonParty.Local<Health>());
        if(!world)return;
        var rooms=world.Rooms;
        if(dressed<rooms.Length){Dress(rooms);dressed=rooms.Length;}
        if(Time.time<nextLook)return;
        nextLook=Time.time+.5f;
        var who=DungeonParty.Local<PlayerAttack>();
        if(!who)return;
        var at=who.transform.position;
        // Arcane motes: walking through one restores a quarter of mana.
        foreach(var m in motes)
        {
            if(!m || !m.activeSelf || (m.transform.position-at).sqrMagnitude>1.6f*1.6f)continue;
            var cc=who.GetComponent<CombatController>();
            if(cc)cc.RestoreMana(cc.MaxMana*.25f);
            m.SetActive(false);
            Found("arcane");
        }
        Rivalry();
        // Signs of the hidden ones.
        if(ExpeditionModifiers.Active.Any(m=>m.id=="forsaken") && world.Cold>0 && world.Indoors(at) && !world.Flames.Any(f=>(f.at-at).sqrMagnitude<14*14))Found("forsaken");
        foreach(var b in MonsterBrain.All)
        {
            if(!b || !b.data || (b.transform.position-at).sqrMagnitude>16*16)continue;
            string n=b.data.name.ToLowerInvariant();
            if(n.Contains("cursed"))Found("cursed");
            if(n.Contains("shadow") || n.Contains("ancient"))Found("haunted");
            if(b.Feud)Found("territorial");
        }
        if(world.plan.boss>=0 && (rooms[world.plan.boss].position-at).sqrMagnitude<60*60)Found("royal");
    }
    static void Found(string id)
    {
        if(ExpeditionModifiers.Discover(id))
        {
            LastFound=ExpeditionModifiers.Get(id).name;
            DayClock.Warn(LastFound+": "+ExpeditionModifiers.Get(id).description);
        }
    }
    void Dress(Transform[] rooms)
    {
        if(ExpeditionModifiers.Live.arcane<=0)return;
        var rng=new System.Random(world.plan.seed*131+dressed);
        for(int i=Mathf.Max(1,dressed);i<rooms.Length;i++)
        {
            if(rng.NextDouble()>.3f*ExpeditionModifiers.Live.arcane)continue;
            var r=world.plan.rooms[i];
            var p=rooms[i].TransformPoint(new Vector3(((float)rng.NextDouble()-.5f)*r.width*.4f,1.3f,-((float)rng.NextDouble())*r.length*.3f));
            if(!UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,2.5f,UnityEngine.AI.NavMesh.AllAreas))continue;
            var mote=new GameObject("Arcane Mote "+r.id);
            mote.transform.SetParent(world.transform,false);
            mote.transform.position=hit.position+Vector3.up*1.3f;
            var lamp=mote.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(.66f,.42f,1);lamp.range=6;lamp.intensity=2.2f;lamp.shadows=LightShadows.None;
            var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(ball.GetComponent<Collider>());
            ball.transform.SetParent(mote.transform,false);ball.transform.localScale=Vector3.one*.28f;
            var mat=new Material(Resources.Load<Material>("ExpeditionUnlit"));mat.color=new Color(.8f,.55f,1)*2.5f;
            ball.GetComponent<Renderer>().sharedMaterial=mat;
            mote.AddComponent<MoteDrift>();
            motes.Add(mote);Motes++;
        }
    }
    // Two idle creatures of different kinds within a few paces of each other: under Territorial Conflict one may go for the other.
    void Rivalry()
    {
        float odds=ExpeditionModifiers.Live.rivalry-1;
        if(odds<=0)return;
        var awake=MonsterBrain.All.Where(b=>b && b.Life && !b.Life.IsDead && b.data && !started.Contains(b)).ToList();
        foreach(var a in awake)
        {
            var b=awake.FirstOrDefault(x=>x!=a && x.data.tribe!=a.data.tribe && (x.transform.position-a.transform.position).sqrMagnitude<10*10);
            if(!b || Random.value>odds*.25f)continue;
            a.Quarry(b.Life,b.transform.position);
            started.Add(a);started.Add(b);Rivalries++;
            return;
        }
    }
    public static void Reset(){Motes=0;Rivalries=0;LastFound="";}
}

public sealed class MoteDrift:MonoBehaviour
{
    Vector3 home;float phase;
    void Start(){home=transform.position;phase=Random.value*10;}
    void Update(){transform.position=home+new Vector3(Mathf.Sin(Time.time*.7f+phase)*.4f,Mathf.Sin(Time.time*1.3f+phase)*.18f,Mathf.Cos(Time.time*.5f+phase)*.4f);}
}
