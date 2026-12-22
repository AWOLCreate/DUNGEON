using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Tools any character may use (Art/PhaseX/Thief/PLAN.md); some ask for a talent (ThiefLedger):
//   T  pick the pocket of a creature that has not noticed you, close by (Light Fingers talent; once per creature)
//   B  throw a smoke bomb where you look: eyes inside or through the cloud lose you
//   Z  scatter caltrops at your feet: what walks in bleeds and is slowed
//   Lockpicks open what wants a key with the Lockpicking talent (see Interactable.Usable); some picks snap.
// Dagger blows sometimes poison (ThiefArts.Strike).
public sealed class ThiefTools : MonoBehaviour
{
    public const string Picks="dungeon.Lockpicks", Smoke="dungeon.SmokeBomb", Caltrops="dungeon.Caltrops";
    public const float PocketReach=2.2f, PickBreak=.34f, SmokeRadius=3.5f, SmokeSeconds=8, TrapRadius=1.6f, TrapSeconds=30;
    public static ThiefTools Live {get;private set;}
    static readonly HashSet<MonsterBrain> picked=new();
    static readonly List<(Vector3 at,float until)> traps=new();
    // Who scattered each one (same order as traps): what it does to a creature is that player's doing (section 37).
    static readonly List<Transform> setters=new();
    public static IReadOnlyList<(Vector3 at,float until)> Traps=>traps;
    public static System.Func<float> Roll=()=>Random.value;
    float nextTrapTick;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if(Live)return;
        var go=new GameObject("ThiefTools");
        DontDestroyOnLoad(go);
        Live=go.AddComponent<ThiefTools>();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded+=(_,_)=>Forget();
    }
    static PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    static bool Free(PlayerAttack me)=>me && me.TryGetComponent<CombatController>(out var c) && !c.MenuOpen && me.TryGetComponent<Health>(out var h) && !h.IsDead;
    static void Say(PlayerAttack me,string text){if(me && me.TryGetComponent<CombatController>(out var c))c.Announce(text);}
    static int Count(Inventory bag,string id)=>bag?bag.items.Where(i=>i.definition && i.definition.id==id).Sum(i=>i.quantity):0;
    static bool Spend(Inventory bag,string id)
    {
        int at=bag?bag.items.FindIndex(i=>i.definition && i.definition.id==id):-1;
        return at>=0 && bag.Remove(at,1);
    }

    void Update()
    {
        TickTraps();
        if(DungeonParty.Guest)return;
        var me=Me;
        if(!Free(me))return;
        if(GameKeys.Down(KeyCode.T))Pocket(me,out _);
        if(GameKeys.Down(KeyCode.B))ThrowSmoke(me,out _);
        if(GameKeys.Down(KeyCode.Z)){if(GameKeys.Held(KeyCode.LeftShift) || GameKeys.Held(KeyCode.RightShift))SetJaws(me,out _);else SetTrap(me,out _);}
    }

    // The nearest creature close behind that has not noticed you.
    public static MonsterBrain Mark(PlayerAttack me)
    {
        if(!me)return null;
        return Object.FindObjectsByType<MonsterBrain>().Where(m=>m.Life && !m.Life.IsDead && !picked.Contains(m)
            && (m.transform.position-me.transform.position).sqrMagnitude<PocketReach*PocketReach && AbilityCaster.Unaware(m))
            .OrderBy(m=>(m.transform.position-me.transform.position).sqrMagnitude).FirstOrDefault();
    }
    public static bool Pocket(PlayerAttack me,out string message)
    {
        message="";
        var bag=me?me.GetComponent<Inventory>():null;
        var mark=Mark(me);
        if(ThiefArts.Rank("fingers")<=0){message="Picking pockets takes the Light Fingers talent (U).";Say(me,message);return false;}
        if(!bag || !mark){message="Nobody unaware close enough to rob.";Say(me,message);return false;}
        picked.Add(mark);
        // Hidden thieves are surer; Light Fingers too.
        float chance=(ThiefArts.Hidden(me)?.9f:.7f)+ThiefArts.Rank("fingers")*.04f;
        if(Roll()>=chance)
        {
            Stimulus.Emit(me.transform.position,me.transform,NoiseKind.Voice);
            message="Caught! It turns on you.";Say(me,message);return false;
        }
        int gold=Mathf.RoundToInt(Random.Range(6,15)*(1+ThiefArts.Rank("fingers")/3f)*Mathf.Max(1,mark.Life.BaseMaxHealth/60f));
        bag.AddGold(gold);
        ThiefLedger.Deed("pick");
        message=$"Lifted {gold} gold.";Say(me,message);FirstPersonViewModel.Of(me)?.Act("Grab");
        return true;
    }
    public static bool ThrowSmoke(PlayerAttack me,out string message)
    {
        var bag=me?me.GetComponent<Inventory>():null;
        if(!Spend(bag,Smoke)){message="No smoke bombs.";Say(me,message);return false;}
        var eye=me.playerCamera?me.playerCamera.transform:me.transform;
        var at=Physics.Raycast(eye.position,eye.forward,out var hit,9,~0,QueryTriggerInteraction.Ignore)?hit.point:eye.position+eye.forward*9;
        if(Physics.Raycast(at+Vector3.up*.5f,Vector3.down,out var floor,6,~0,QueryTriggerInteraction.Ignore))at=floor.point;
        AbilityCaster.Veil(at,SmokeRadius,SmokeSeconds);
        SmokeCloud(at,SmokeRadius,SmokeSeconds);
        FxCast.Stand("smoke_veil",at,SmokeRadius,SmokeSeconds,new Color(.55f,.5f,.62f));
        AudioCuePlayer.Play("Draft",at);
        Stimulus.Emit(at,me.transform,NoiseKind.Drop,18);
        message="Smoke.";FirstPersonViewModel.Of(me)?.Act("Throw");
        return true;
    }
    public static bool SetTrap(PlayerAttack me,out string message)
    {
        var bag=me?me.GetComponent<Inventory>():null;
        if(!Spend(bag,Caltrops)){message="No caltrops.";Say(me,message);return false;}
        var at=me.transform.position;
        traps.Add((at,Time.time+TrapSeconds));setters.Add(me.transform);
        Scatter(at);
        message="Caltrops scattered.";Say(me,message);FirstPersonViewModel.Of(me)?.Act("Pickup");
        return true;
    }
    // Trapper (R51D.3): Shift+Z sets a jaw trap from the pack a stride ahead, on the floor; it is the setter's.
    public static bool SetJaws(PlayerAttack me,out string message)
    {
        var bag=me?me.GetComponent<Inventory>():null;
        if(ThiefArts.Rank("trapper")<=0){message="You do not know how to set a jaw trap.";Say(me,message);return false;}
        var ahead=Vector3.ProjectOnPlane(me.transform.forward,Vector3.up).normalized;
        var at=me.transform.position+ahead*1.3f;
        if(!Physics.Raycast(at+Vector3.up*1,Vector3.down,out var floor,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || floor.normal.y<.85f)
        {message="No level floor there for the trap.";Say(me,message);return false;}
        if(!Spend(bag,BearTrap.JawTrapItem)){message="No jaw trap.";Say(me,message);return false;}
        BearTrap.SetBy(me,floor.point,Quaternion.LookRotation(ahead));
        message="Jaw trap set.";Say(me,message);FirstPersonViewModel.Of(me)?.Act("Pickup");
        return true;
    }
    // Locks: a Thief with picks may try what wants a key. Returns true when the lock gives.
    public static bool CanPick(PlayerAttack who)=>ThiefArts.Rank("lockpicking")>0 && who && who==Me && Count(who.GetComponent<Inventory>(),Picks)>0;
    public static bool Pick(PlayerAttack who)
    {
        var bag=who.GetComponent<Inventory>();
        if(Roll()<PickBreak-(ThiefArts.Rank("lockpicking")-1)*.1f){Spend(bag,Picks);Say(who,"The pick snaps.");AudioCuePlayer.Play("Drop",who.transform.position);return false;}
        ThiefLedger.Deed("lock");
        Say(who,"Picked.");
        return true;
    }
    void TickTraps()
    {
        if(Time.time<nextTrapTick)return;
        nextTrapTick=Time.time+.25f;
        for(int i=traps.Count-1;i>=0;i--)
        {
            var t=traps[i];
            if(Time.time>=t.until){traps.RemoveAt(i);setters.RemoveAt(i);continue;}
            foreach(var m in Object.FindObjectsByType<MonsterBrain>())
            {
                if(!m.Life || m.Life.IsDead)continue;
                var d=m.transform.position-t.at;d.y=0;
                if(d.magnitude>TrapRadius || Mathf.Abs(m.transform.position.y-t.at.y)>1.5f)continue;
                var outer=StatusBearer.Owner;StatusBearer.Owner=setters[i];
                try{StatusBearer.Apply(m,StatusKind.Bleeding);}finally{StatusBearer.Owner=outer;}
                m.Slow(.45f,3);
                setters.RemoveAt(i);
                traps.RemoveAt(i);
                ThiefLedger.Deed("trap");
                break;
            }
        }
    }
    public static void Forget(){picked.Clear();traps.Clear();setters.Clear();}

    // Looks: a grey ball of smoke that thins away, and a scatter of dark iron points.
    static void SmokeCloud(Vector3 at,float radius,float seconds)
    {
        var go=new GameObject("SmokeBomb");go.transform.position=at+Vector3.up*.4f;
        var ps=go.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.duration=seconds;main.loop=false;main.startLifetime=3.5f;main.startSpeed=.6f;main.startSize=new ParticleSystem.MinMaxCurve(1.6f,2.6f);
        main.startColor=new Color(.45f,.45f,.47f,.55f);main.maxParticles=260;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var em=ps.emission;em.rateOverTime=new ParticleSystem.MinMaxCurve(60);
        var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Sphere;sh.radius=radius*.7f;
        var col=ps.colorOverLifetime;col.enabled=true;
        var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.2f),new GradientAlphaKey(0,1)});
        col.color=g;
        var r=go.GetComponent<ParticleSystemRenderer>();
        var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if(shader){r.material=new Material(shader);r.material.SetFloat("_Surface",1);r.material.color=new Color(.5f,.5f,.52f,.5f);}
        ps.Play();
        Destroy(go,seconds+4);
    }
    static void Scatter(Vector3 at)
    {
        var root=new GameObject("Caltrops");root.transform.position=at;
        for(int i=0;i<9;i++)
        {
            var p=GameObject.CreatePrimitive(PrimitiveType.Cube);
            ColliderStrip.Strip(p);
            p.transform.SetParent(root.transform,false);
            var o=Random.insideUnitCircle*TrapRadius*.7f;
            p.transform.localPosition=new Vector3(o.x,.03f,o.y);
            p.transform.localRotation=Random.rotation;
            p.transform.localScale=Vector3.one*.07f;
            var mr=p.GetComponent<MeshRenderer>();
            mr.material.color=new Color(.12f,.12f,.13f);
        }
        Destroy(root,TrapSeconds);
    }
}
