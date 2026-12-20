using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Section 41's other trap kinds (and the section 39/42/43 rows that go with them). Batch mode only.
//   Unity -batchmode -executeMethod TrapVariantCheck.Run    (every kind in a test hall, then generated seeds, then the look)
//   Unity -batchmode -executeMethod TrapVariantCheck.Kinds  (the test hall alone)
//   Unity -batchmode -executeMethod TrapVariantCheck.Seeds  (placement over seeds, persistence, pit styles; -trapSeeds N)
//   Unity -batchmode -executeMethod TrapVariantCheck.Look   (luminance of the clues from the doorway sight line; PNGs)
//   Unity -batchmode -executeMethod TrapVariantCheck.Avoid  (clutter identical whoever stands there; creatures path round traps they know)
// Prints "TRAPV PASS/FAIL ...", "TRAPV DATA ..." and "TRAPV results N checks, M failures".
[InitializeOnLoad]
public static class TrapVariantCheck
{
    const string Key="TrapVariantCheck.batch";
    static IEnumerator job;
    static int count,errors,frame=-1;
    static float started;
    static TrapVariantCheck(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"TRAPV PASS ":"TRAPV FAIL ")+label);}
    static void Data(string line)=>Debug.Log("TRAPV DATA "+line);
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    public static void Run()=>Begin("all");
    public static void Kinds()=>Begin("kinds");
    public static void Seeds()=>Begin("seeds");
    public static void Look()=>Begin("look");
    public static void Avoid()=>Begin("avoid");
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("TrapVariantCheck runs in batch mode");
        SessionState.SetString(Key,mode);
        SessionState.SetInt("Kista.Seed",1);
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        try
        {
            Time.captureFramerate=30;
            if(started==0)started=Time.realtimeSinceStartup;
            if(Time.realtimeSinceStartup-started>2400)throw new TimeoutException("TrapVariantCheck ran out of time");
            job??=Suite(mode);
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        Restore();
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        Debug.Log($"TRAPV results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable Wait(float s){float until=Time.time+s;while(Time.time<until)yield return null;}
    static IEnumerable Frames(int n){for(int i=0;i<n;i++)yield return null;}
    static IEnumerable Until(Func<bool> done,float s){float until=Time.time+s;while(Time.time<until && !done())yield return null;}
    // For work that runs in real time beside the frames (a background NavMesh rebuild): seconds on the clock, not game time.
    static IEnumerable UntilReal(Func<bool> done,float s){float until=Time.realtimeSinceStartup+s;while(Time.realtimeSinceStartup<until && !done())yield return null;}

    // ---- The player and helpers ---------------------------------------------------------------------------------------
    static PlayerAttack p;static Health hp;static CharacterController cc;static StarterAssets.FirstPersonController fpc;static Inventory bag;
    static readonly List<(TrapHit hit,float at)> hits=new();
    static int[] attrs,attrsWas;
    static void Put(Vector3 feet){bool was=cc.enabled;cc.enabled=false;p.transform.position=feet;cc.enabled=was;Physics.SyncTransforms();}
    static IEnumerable Stand(Vector3 feet,float s){float until=Time.time+s;while(Time.time<until){Put(feet);yield return null;}}
    static IEnumerable Walk(Vector3 a,Vector3 b,float speed=3.5f)
    {
        int steps=Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude/speed*30));
        for(int i=0;i<=steps;i++){Put(Vector3.Lerp(a,b,(float)i/steps));yield return null;}
    }
    static int On(Component c,string id)=>hits.Count(x=>x.hit.victim && x.hit.victim.gameObject==c.gameObject && x.hit.trapId==id);
    static bool Has(Component c,StatusKind k){var b=StatusBearer.Of(c,false);return b && b.Has(k);}
    static void Clear(Component c){var b=StatusBearer.Of(c,false);if(b)Object.Destroy(b);}
    static MonsterBrain Mon(string tribe,Vector3 at)
    {
        var m=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/"+tribe).prefab,at,Quaternion.identity).GetComponent<MonsterBrain>();
        m.enabled=false;
        if(m.TryGetComponent<NavMeshAgent>(out var a))a.enabled=false;
        m.transform.position=at;
        return m;
    }
    static ItemDefinition heavy;
    static LootItem Item(Vector3 at)
    {
        heavy??=Resources.Load<ItemDefinition>("Loadout/Warhammer")??Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.worldPrefab);
        var it=Object.Instantiate(heavy.worldPrefab,at,Quaternion.identity).GetComponent<LootItem>();it.SetData(heavy.Create());
        return it;
    }
    static void Skill(CharacterStats.Attribute a,int v){attrs[(int)a]=v;}
    static void Restore()
    {
        if(attrs!=null && attrsWas!=null)Array.Copy(attrsWas,attrs,attrs.Length);
        if(bag)bag.currentWeight=0;
    }
    static void Cast(AbilityDefinition a,Vector3 at)
    {
        var f=typeof(AbilityMastery).GetField("Cast",BindingFlags.NonPublic|BindingFlags.Static);
        (f?.GetValue(null) as Action<AbilityDefinition,Vector3>)?.Invoke(a,at);
    }
    static bool Use(TrapHandle h,Vector3 standAt)
    {
        TrapHold.Free(p);Put(standAt);
        return h && h.Use(p);
    }
    static Vector3 Floor(Vector3 v,float y)=>new(v.x,y,v.z);
    static string Clues(TrapVariant t)=>string.Join("+",t.clues.Select(c=>c.name.Substring(5)).Distinct());
    static void ClueCheck(TrapVariant t,string spec,params string[] want)
    {
        var names=t.clues.Select(c=>c.name.Substring(5)).Distinct().ToList();
        bool all=want.All(w=>names.Any(n=>n.Contains(w)));
        Ok(all && names.Count>=2 && t.State==TrapState.Armed,$"{t.Kind}: built Armed with its clues ({spec}): {string.Join("+",names)}");
    }

    static IEnumerator Suite(string mode)
    {
        for(int i=0;i<1800 && (!(p=Object.FindAnyObjectByType<PlayerAttack>()) || !KistaWorld.Live);i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        p=Object.FindAnyObjectByType<PlayerAttack>();hp=p.GetComponent<Health>();cc=p.GetComponent<CharacterController>();fpc=p.GetComponent<StarterAssets.FirstPersonController>();bag=p.GetComponent<Inventory>();
        hp.ConfigureState(90000,90000,false);
        SenseTuning.Live.hearing=false;
        TrapDamage.Struck+=h=>hits.Add((h,Time.time));
        var rec=typeof(CharacterSkills).GetProperty("Data",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
        attrs=(int[])rec.GetType().GetField("attributes").GetValue(rec);attrsWas=(int[])attrs.Clone();
        Data($"variant data source: {string.Join(", ",new[]{"darts","axe","crusher","boulder","debris","net","flame","gas","charge","jaws","chest","reliquary","glyph","bridge"}.Select(k=>k+(Resources.Load<TrapVariantData>("Traps/Variants/"+k)?"=asset":"=defaults")))}");
        if(mode=="all" || mode=="kinds"){var e=Hall();while(e.MoveNext())yield return e.Current;}
        if(mode=="all" || mode=="seeds"){var e=SeedRun(int.Parse(Arg("-trapSeeds","10")),int.Parse(Arg("-trapDays","2")));while(e.MoveNext())yield return e.Current;}
        if(mode=="all" || mode=="look"){var e=LookRun();while(e.MoveNext())yield return e.Current;}
        if(mode=="all" || mode=="avoid"){var e=AvoidRun();while(e.MoveNext())yield return e.Current;}
    }

    // ---- 1. Every kind in a test hall --------------------------------------------------------------------------------
    static readonly Vector3 O=new(2000,0,2000);
    static Transform hall;
    static Vector3 Lane(int k)=>O+new Vector3(0,0,8+k*18);
    static GameObject Block(Vector3 local,Vector3 size)
    {
        var b=GameObject.CreatePrimitive(PrimitiveType.Cube);b.transform.SetParent(hall,false);b.transform.localPosition=local;b.transform.localScale=size;
        return b;
    }
    static Vector3 Away=>O+new Vector3(0,0,-6);
    static IEnumerator Hall()
    {
        hall=new GameObject("Trap test hall").transform;hall.position=O;
        Block(new Vector3(0,-.5f,150),new Vector3(9,1,320));
        Block(new Vector3(-2.69f-.25f,3,150),new Vector3(.5f,6,320));Block(new Vector3(2.69f+.25f,3,150),new Vector3(.5f,6,320));
        Block(new Vector3(0,5.75f+.25f,150),new Vector3(9,.5f,320));
        Physics.SyncTransforms();
        fpc.enabled=false;
        Put(Away);
        foreach(var _ in Frames(3))yield return null;
        var parts=new Func<IEnumerator>[]{Darts,Axe,Crusher,Boulder,Debris,Net,Flame,Gas,Charge,Jaws,Chest,Glyph,Hush,Specialist,Creatures,Bosses,Skills};
        foreach(var part in parts)
        {
            hits.Clear();TrapHold.Free(p);Clear(hp);Put(Away);bag.currentWeight=0;
            var e=part();
            while(true)
            {
                bool more;
                try{more=e.MoveNext();}
                catch(Exception x){Debug.LogException(x);Ok(false,$"{part.Method.Name} threw {x.GetType().Name}: {x.Message}");break;}
                if(!more)break;
                yield return e.Current;
            }
        }
        TrapHold.Free(p);Put(Away);fpc.enabled=true;
    }

    // Pressure plate and wall darts.
    static IEnumerator Darts()
    {
        var at=Lane(0);
        var t=TrapVariant.Spawn<DartTrap>(hall,"hall.darts","hall",at,Quaternion.identity,11,"",x=>x.span=2.69f);
        ClueCheck(t,"uneven slab and holes","proud slab","gap","hole");
        foreach(var _ in Walk(at+new Vector3(-1.5f,0,-3),at+new Vector3(-1.5f,0,3)))yield return null;
        Ok(t.Volleys==0 && t.Live,"darts: walking round the proud slab sets nothing off");
        Put(Away);
        var weight=Item(at+Vector3.up*.6f);
        foreach(var _ in Until(()=>t.Volleys>0,2))yield return null;
        Ok(t.Volleys==1 && t.State==TrapState.Triggered && On(hp,t.id)==0,$"darts: tested remotely, a thing dropped on the slab fires a volley ({TrapWeight.Of(weight):F0} kg, by {t.LastBy}) with nobody in front of it");
        Object.Destroy(weight.gameObject);
        foreach(var _ in Wait(t.data.rearm+.4f))yield return null;
        Ok(t.State==TrapState.Reset && t.LastBy=="timer" && t.Charges==t.data.charges-1,$"darts: re-arms by itself {t.data.rearm} s later (Reset by {t.LastBy}), {t.Charges} volleys left");
        // Obstruct the launcher: anything solid in front of the holes takes the darts.
        var crate=Block(at-O+new Vector3(2.2f,1.05f,0),new Vector3(.3f,.8f,1.2f));Physics.SyncTransforms();
        foreach(var _ in Stand(at,.6f))yield return null;
        Ok(t.Volleys==2 && On(hp,t.id)==0,"darts: with something set in front of the holes, a body on the slab is not struck (the obstruction takes the volley)");
        Object.Destroy(crate);
        Put(Away);
        foreach(var _ in Wait(t.data.rearm+.4f))yield return null;
        int was=hp.CurrentHealth;
        foreach(var _ in Stand(at,.8f))yield return null;
        Ok(t.Volleys==3 && On(hp,t.id)==1 && was-hp.CurrentHealth==t.data.damage && Has(hp,StatusKind.Bleeding),$"darts: on the slab with the holes clear, struck once by the volley ({was-hp.CurrentHealth} damage, bleeding) however many darts reach");
        Put(Away);
        foreach(var _ in Wait(t.data.rearm+1))yield return null;
        Ok(t.Charges==0 && t.State==TrapState.Triggered,"darts: after its last volley it is spent and does not re-arm");
        Ok(!t.Repair("player",out var why) && t.Repair("Scavenger",out _) && t.State==TrapState.Reset,$"darts: a player cannot restock it ({why}); its group can");
        string verb=t.pack.Verb(p);
        bool packed=Use(t.pack,Floor(t.pack.transform.position,at.y));
        foreach(var _ in Stand(at,.8f))yield return null;
        Ok(packed && verb=="Pack the holes" && t.State==TrapState.Disabled && t.Volleys==3,$"darts: packing the holes by hand (\"{verb}\") disables it: the slab does nothing");
        bool cleared=Use(t.pack,Floor(t.pack.transform.position,at.y));
        Ok(cleared && t.State==TrapState.Reset,"darts: clearing the holes makes it live again (to use it on what follows)");
        Put(Away);
        var scav=Mon("Scavenger",at);
        foreach(var _ in Until(()=>t.Volleys>3,2))yield return null;
        bool lastOk=TrapDamage.Last(scav.GetComponent<Health>(),out var lh);
        Ok(t.Volleys==4 && t.LastBy.Contains("Scavenger") && lastOk && lh.kind=="darts" && !TrapDamage.PlayerCredit(lh),$"darts: an unaware Scavenger stepping on the slab sets it off and is struck (by {t.LastBy}); no player credit");
        Object.Destroy(scav.gameObject);
        t.Repair("Scavenger",out _);t.owner="Scavenger";
        var own=Mon("Scavenger",at);
        foreach(var _ in Wait(1))yield return null;
        Ok(t.Volleys==4,"darts: a Scavenger of the group that keeps it steps on its slab without setting it off");
        Object.Destroy(own.gameObject);t.owner="";
    }

    // Swinging axe.
    static IEnumerator Axe()
    {
        var at=Lane(1);
        var t=TrapVariant.Spawn<SwingingAxe>(hall,"hall.axe","hall",at,Quaternion.identity,12,"",x=>{x.halfSpan=2.69f;x.height=5.2f;});
        ClueCheck(t,"scrapes and grooves","groove","scrape","pivot");
        float lo=999,hi=-999;
        for(float s=0;s<t.data.cycle+.1f;s+=Time.deltaTime){lo=Mathf.Min(lo,t.Angle);hi=Mathf.Max(hi,t.Angle);yield return null;}
        Ok(hi-lo>40 && t.Live,$"axe: swings on a fixed {t.data.cycle} s cycle ({lo:F0} to {hi:F0} degrees)");
        // Time the crossing: go when the blade is at the far end of its swing, on the other side.
        foreach(var _ in Until(()=>t.Angle>hi*.92f,4))yield return null;
        foreach(var _ in Walk(at+new Vector3(-1.6f,0,-1.5f),at+new Vector3(-1.6f,0,1.5f),7))yield return null;
        Ok(On(hp,t.id)==0,"axe: crossing on the far side while the blade is at the other end of its swing passes untouched (time traversal)");
        Put(at);hits.Clear();
        foreach(var _ in Stand(at,t.data.cycle))yield return null;
        var mine=hits.Where(h=>h.hit.trapId==t.id && h.hit.victim==hp).Select(h=>h.at).ToList();
        bool spaced=mine.Zip(mine.Skip(1),(a,b)=>b-a).All(d=>d>t.data.cycle*.4f);
        Ok(mine.Count>=1 && mine.Count<=3 && spaced,$"axe: standing in the lane for one cycle, struck once per pass ({mine.Count} blows, apart {string.Join(",",mine.Zip(mine.Skip(1),(a,b)=>(b-a).ToString("F2")))} s)");
        var stand=Floor(t.ratchet.transform.position,at.y);
        string verb=t.ratchet.Verb(p);
        bool jam=Use(t.ratchet,stand);
        foreach(var _ in Wait(1.5f))yield return null;
        hits.Clear();
        foreach(var _ in Stand(at+new Vector3(.8f,0,0),t.data.cycle*1.2f))yield return null;
        Ok(jam && verb=="Jam the ratchet" && t.State==TrapState.Disabled && On(hp,t.id)==0,$"axe: jamming the ratchet (\"{verb}\") parks the blade at one side ({t.Angle:F0} degrees): the lane past it is safe");
        bool free=Use(t.ratchet,stand);
        float a0=t.Angle;foreach(var _ in Wait(.5f))yield return null;
        Ok(free && t.State==TrapState.Reset && Mathf.Abs(t.Angle-a0)>2,"axe: knocking the wedge out sets it swinging again");
        Put(Away);
        var scav=Mon("Scavenger",at);
        foreach(var _ in Wait(t.data.cycle))yield return null;
        Ok(TrapDamage.Last(scav.GetComponent<Health>(),out var lh) && lh.kind=="axe","axe: an unaware Scavenger in the lane is struck");
        Object.Destroy(scav.gameObject);
    }

    // Crushing corridor.
    static IEnumerator Crusher()
    {
        var at=Lane(2);
        var t=TrapVariant.Spawn<CrushingWalls>(hall,"hall.crusher","hall",at,Quaternion.identity,13,"",x=>x.halfSpan=2.68f);
        ClueCheck(t,"seams and grooves","seam","groove","proud slab");
        var plateA=at+new Vector3(0,0,-t.length*.5f-.8f);var plateB=at+new Vector3(0,0,t.length*.5f+.8f);
        foreach(var _ in Stand(plateA,.3f))yield return null;
        bool fired=t.State==TrapState.Triggered;
        float gap=99;
        for(float s=0;s<t.data.delay+1.5f;s+=Time.deltaTime){Put(at+new Vector3(0,0,-5.5f));gap=Mathf.Min(gap,t.Gap);yield return null;}
        Ok(fired && gap<.7f && On(hp,t.id)==0,$"crusher: the flagstone sets the walls moving; retreating out of the stretch escapes them (they close to {gap:F2} m)");
        foreach(var _ in Until(()=>t.State==TrapState.Reset,t.data.rearm+3))yield return null;
        Ok(t.State==TrapState.Reset && t.LastBy=="timer" && t.Gap>5,$"crusher: home in the walls again it re-arms by itself (Reset after {t.data.rearm} s)");
        foreach(var _ in Stand(plateA,.25f))yield return null;
        Put(at);
        foreach(var _ in Wait(t.data.delay+1))yield return null;
        var local=hall.InverseTransformPoint(p.transform.position)-(at-O);
        Ok(On(hp,t.id)==1 && Mathf.Abs(local.z)>t.length*.5f && Mathf.Abs(local.x)<2.4f,$"crusher: a body caught between them takes one blow and is squeezed out of the nearer end (at {local:F1}), never into a wall");
        Put(Away);
        foreach(var _ in Until(()=>t.State==TrapState.Reset,t.data.rearm+4))yield return null;
        // Jam the mechanism: a solid thing in the track.
        var log=Item(at+new Vector3(.2f,.3f,0));
        foreach(var _ in Wait(.8f))yield return null;
        hits.Clear();
        foreach(var _ in Stand(plateB,.25f))yield return null;
        gap=99;
        for(float s=0;s<t.data.delay+1;s+=Time.deltaTime){Put(at+new Vector3(-1.6f,0,0));gap=Mathf.Min(gap,t.Gap);yield return null;}
        Ok(t.Jammed && t.State==TrapState.Disabled && gap>=1.15f && On(hp,t.id)==0,$"crusher: a solid thing lying in the track jams the walls a body's width apart ({gap:F2} m, Disabled): a body beside it is unhurt");
        Object.Destroy(log.gameObject);Put(Away);
        foreach(var _ in Until(()=>t.State==TrapState.Reset,9))yield return null;
        Ok(t.State==TrapState.Reset && !t.Jammed,"crusher: with the thing taken out of the track it is free and live again");
        var stand=Floor(t.wedge.transform.position,at.y);
        bool wedged=Use(t.wedge,stand);int fired0=t.Fired;
        foreach(var _ in Stand(plateA,.8f))yield return null;
        Ok(wedged && t.State==TrapState.Disabled && t.Fired==fired0,"crusher: a wedge driven into the track by hand disables it: the flagstone does nothing");
        bool pulled=Use(t.wedge,stand);
        Ok(pulled && t.State==TrapState.Reset,"crusher: pulling the wedge out makes it live again");
        Put(Away);
        var scav=Mon("Scavenger",plateB);
        foreach(var _ in Wait(.5f))yield return null;
        Ok(t.Fired==fired0+1 && t.LastBy.Contains("Scavenger"),$"crusher: an unaware Scavenger on a flagstone sets it off (by {t.LastBy})");
        Object.Destroy(scav.gameObject);
    }

    // Rolling boulder.
    static IEnumerator Boulder()
    {
        var at=Lane(3);
        var path=Enumerable.Range(0,11).Select(k=>at+new Vector3(0,0,-5+k)).ToArray();
        var t=TrapVariant.Spawn<RollingBoulder>(hall,"hall.boulder","hall",path[0],Quaternion.identity,14,"",x=>x.path=path);
        ClueCheck(t,"the boulder, its chock and grooves","boulder","chock","groove");
        var plate=t.At(t.PlateAt);
        foreach(var _ in Stand(plate,.1f))yield return null;
        bool fired=t.State==TrapState.Triggered;
        foreach(var _ in Stand(plate+new Vector3(2.15f,0,2.5f),3.5f))yield return null;
        var ball=t.transform.Find("Clue boulder");
        Ok(fired && On(hp,t.id)==0 && t.Travelled>9.9f && !ball.GetComponent<Collider>().enabled,"boulder: set off, it rolls down the middle; keeping to the side of the passage escapes it, and it breaks at the bottom leaving nothing in the way");
        foreach(var _ in Wait(1))yield return null;
        bool spentNow=t.State==TrapState.Triggered;bool refused=!t.Repair("player",out var why);
        Ok(spentNow && refused && t.Repair("Scavenger",out _) && t.Travelled<.1f && ball.GetComponent<Collider>().enabled,$"boulder: it rolls once (spent; a player cannot put it back: {why}); its group can");
        Put(path[8]);
        var thrown=Item(plate+Vector3.up*.6f);
        foreach(var _ in Wait(4))yield return null;
        Ok(On(hp,t.id)==1,$"boulder: set off from safety (a thing on its flagstone), a body standing in its path is struck exactly once ({On(hp,t.id)})");
        Object.Destroy(thrown.gameObject);
        t.Repair("Scavenger",out _);
        var standBy=Floor(t.lash.transform.position,at.y);
        bool lashed=Use(t.lash,standBy);int fired0=t.Fired;
        foreach(var _ in Stand(plate,.6f))yield return null;
        Ok(lashed && t.State==TrapState.Disabled && t.Fired==fired0,"boulder: lashing the chock disables it: its flagstone does nothing");
        var scav=Mon("Scavenger",path[8]);
        string verb=t.lash.Verb(p);
        bool sent=Use(t.lash,standBy);
        foreach(var _ in Wait(4))yield return null;
        Ok(sent && verb=="Knock the chock out" && TrapDamage.Last(scav.GetComponent<Health>(),out var lh) && lh.kind=="boulder",$"boulder: knocking a lashed chock out (\"{verb}\") sends it down at a creature below");
        Object.Destroy(scav.gameObject);
    }

    // Falling debris.
    static IEnumerator Debris()
    {
        var at=Lane(4);
        var t=TrapVariant.Spawn<FallingDebris>(hall,"hall.debris","hall",at,Quaternion.identity,15,"",x=>x.ceiling=5.7f);
        ClueCheck(t,"dust, cracks and a failing prop","crack","pebble","split prop");
        bag.currentWeight=0;
        foreach(var _ in Stand(at,1.5f))yield return null;
        Ok(t.Live && t.Load0<t.data.threshold,$"debris: carrying little, a player passes under the cracked roof ({t.Load0:F0} kg of {t.data.threshold})");
        bag.currentWeight=40;
        foreach(var _ in Stand(at,2.5f))yield return null;
        int mine=On(hp,t.id);
        Ok(t.State==TrapState.Triggered && mine==1,$"debris: the same player heavily laden ({75+40} kg) brings it down, struck once ({mine})");
        bag.currentWeight=0;Put(Away);
        Ok(t.Repair("Scavenger",out _) && t.State==TrapState.Reset,"debris: its group can prop it up again (Reset)");
        string verb=t.shore.Verb(p);
        bool shored=Use(t.shore,Floor(t.shore.transform.position,at.y));
        bag.currentWeight=60;
        foreach(var _ in Stand(at,1.5f))yield return null;
        bag.currentWeight=0;
        Ok(shored && t.State==TrapState.Disabled,$"debris: shoring up the prop (\"{verb}\") disables it: even laden, a player passes");
        t.Repair("player",out _);Put(Away);
        var small=Mon("Scavenger",at);
        foreach(var _ in Wait(1))yield return null;
        bool held=t.Live;
        Object.Destroy(small.gameObject);
        var big=Mon("Brute",at);
        foreach(var _ in Wait(2.5f))yield return null;
        Ok(held && t.State==TrapState.Triggered && t.LastBy.Contains("Brute") && TrapDamage.Last(big.GetComponent<Health>(),out var lh) && lh.kind=="debris",$"debris: a light Scavenger passes under; an unaware Brute (190 kg) brings it down on itself (by {t.LastBy})");
        Object.Destroy(big.gameObject);
    }

    // Net.
    static IEnumerator Net()
    {
        var at=Lane(5);
        var t=TrapVariant.Spawn<NetTrap>(hall,"hall.net","hall",at,Quaternion.identity,16,"",x=>{x.wall=2.69f;x.ceiling=5.6f;});
        ClueCheck(t,"overhead rope and bundle","bundle","rope","cleat");
        foreach(var _ in Stand(at,.2f))yield return null;
        foreach(var _ in Wait(1.6f))yield return null;
        bool held=TrapHold.Held(p);
        var was=p.transform.position;
        Put(was+new Vector3(1.5f,0,0));
        foreach(var _ in Frames(2))yield return null;
        bool pinned=Vector3.ProjectOnPlane(p.transform.position-was,Vector3.up).magnitude<.05f;
        Ok(t.State==TrapState.Triggered && held && pinned && On(hp,t.id)==0,"net: stepping on its flagstone drops it: the player is held where they stand (no damage, the view stays theirs)");
        string verb=t.cut.Verb(p);
        bool cut=t.cut.Use(p);
        Ok(cut && verb=="Cut your way out" && !TrapHold.Held(p),$"net: \"{verb}\" frees them");
        Put(Away);
        Ok(t.Repair("Scavenger",out _) && t.State==TrapState.Reset,"net: its group can bundle it up again");
        bool loose=Use(t.cleat,Floor(t.cleat.transform.position,at.y));
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(loose && t.State==TrapState.Triggered && t.held.Count==0 && !TrapHold.Held(p),"net: cutting the rope at the cleat from the side lets it fall on nothing (spent)");
        t.Repair("Scavenger",out _);Put(Away);
        var scav=Mon("Scavenger",at);
        foreach(var _ in Wait(2))yield return null;
        bool caught=TrapHold.Held(scav);
        foreach(var _ in Wait(t.data.holdSeconds+.5f))yield return null;
        Ok(caught && !TrapHold.Held(scav),$"net: an unaware Scavenger is caught and held, and tears free after {t.data.holdSeconds} s");
        Object.Destroy(scav.gameObject);
    }

    // Flame vent.
    static IEnumerator Flame()
    {
        var at=Lane(6);
        var t=TrapVariant.Spawn<FlameVent>(hall,"hall.flame","hall",at,Quaternion.identity,17,"",x=>{x.wall=2.69f;x.ceiling=5.73f;});
        ClueCheck(t,"scorching and an unusual vent","scorch","soot","grate","valve");
        int f0=t.Fired;
        foreach(var _ in Wait(t.data.cycle*2+.3f))yield return null;
        Ok(t.Fired-f0>=2 && t.History.Contains(TrapState.Reset),$"flame: it breathes fire every {t.data.cycle} s by itself ({t.Fired-f0} bursts in {t.data.cycle*2:F0} s), resetting between");
        foreach(var _ in Until(()=>t.Burning,t.data.cycle+1))yield return null;
        foreach(var _ in Until(()=>!t.Burning,3))yield return null;
        foreach(var _ in Walk(at+new Vector3(0,0,-2),at+new Vector3(0,0,2),4))yield return null;
        Ok(On(hp,t.id)==0,"flame: crossing straight after a burst passes unburnt (timing)");
        foreach(var _ in Until(()=>t.Burning,t.data.cycle+1))yield return null;
        foreach(var _ in Stand(at,1.6f))yield return null;
        Ok(On(hp,t.id)==1 && Has(hp,StatusKind.Burning),$"flame: standing in a burst burns once ({On(hp,t.id)} blow) and sets the body burning");
        Clear(hp);
        string verb=t.valve.Verb(p);
        bool shut=Use(t.valve,Floor(t.valve.transform.position,at.y));
        hits.Clear();
        foreach(var _ in Stand(at,t.data.cycle+.5f))yield return null;
        Ok(shut && verb=="Close the valve" && t.State==TrapState.Disabled && On(hp,t.id)==0,"flame: closing the valve that feeds it (the source) disables it");
        bool open=Use(t.valve,Floor(t.valve.transform.position,at.y));
        Ok(open && t.State==TrapState.Reset,"flame: opening the valve again makes it live (to use it on what follows)");
        Put(Away);
        var scav=Mon("Scavenger",at);
        foreach(var _ in Wait(t.data.cycle+.6f))yield return null;
        Ok(TrapDamage.Last(scav.GetComponent<Health>(),out var lh) && lh.kind=="flame","flame: an unaware Scavenger over the grate is burnt");
        Object.Destroy(scav.gameObject);
    }

    // Gas vent.
    static IEnumerator Gas()
    {
        var at=Lane(7);
        var t=TrapVariant.Spawn<GasVent>(hall,"hall.gas","hall",at,Quaternion.identity,18,"",x=>x.wall=2.69f);
        ClueCheck(t,"residue and unusual vents","slot","residue","remains");
        foreach(var _ in Walk(at+new Vector3(-1.5f,0,-3),at+new Vector3(-1.5f,0,3)))yield return null;
        Ok(t.Live,"gas: stepping round the proud flagstone sets nothing off");
        foreach(var _ in Stand(at,.2f))yield return null;
        foreach(var _ in Stand(at+new Vector3(1.3f,0,0),6.5f))yield return null;
        Ok(t.State==TrapState.Triggered && On(hp,t.id)==1 && Has(hp,StatusKind.Poisoned),$"gas: the flagstone releases a cloud; a body in it is poisoned once per release ({On(hp,t.id)})");
        Clear(hp);Put(Away);
        foreach(var _ in Until(()=>t.State==TrapState.Reset,t.data.rearm+2))yield return null;
        Ok(t.State==TrapState.Reset && t.Charges==t.data.charges-1,$"gas: it re-arms {t.data.rearm} s after venting ({t.Charges} of {t.data.charges} releases left)");
        string verb=t.plug.Verb(p);
        bool plugged=Use(t.plug,Floor(t.plug.transform.position,at.y));int f0=t.Fired;
        foreach(var _ in Stand(at,.8f))yield return null;
        Ok(plugged && verb=="Plug the vent" && t.State==TrapState.Disabled && t.Fired==f0,"gas: plugging the vent (the source) disables it");
        Use(t.plug,Floor(t.plug.transform.position,at.y));Put(Away);
        var scav=Mon("Scavenger",at);
        foreach(var _ in Wait(.6f))yield return null;
        Ok(t.Fired==f0+1 && t.Charges==0,$"gas: an unaware Scavenger on the flagstone releases it (by {t.LastBy}); its last release spends it");
        Object.Destroy(scav.gameObject);
    }

    // Explosion.
    static IEnumerator Charge()
    {
        var at=Lane(8);
        var t=TrapVariant.Spawn<PowderCharge>(hall,"hall.charge","hall",at,Quaternion.identity,19,"",x=>x.wall=2.69f);
        ClueCheck(t,"powder residue and scorching","powder","scorch","band");
        foreach(var _ in Stand(at,.2f))yield return null;
        bool lit=t.Lit;
        bool cut=Use(t.fuse,Floor(t.fuse.transform.position,at.y));
        foreach(var _ in Wait(t.data.delay+1))yield return null;
        Ok(lit && cut && !t.Lit && t.State==TrapState.Disabled && On(hp,t.id)==0 && t.kegs.gameObject.activeSelf,"explosion: the flagstone lights the fuse; cutting the fuse while the spark runs disables it before the kegs go");
        Ok(t.Repair("Scavenger",out _) && t.State==TrapState.Reset,"explosion: its group can lay a new fuse");
        Put(Away);
        var scav=Mon("Scavenger",t.kegs.position+new Vector3(-2,0,0));
        var thrown=Item(at+Vector3.up*.6f);
        foreach(var _ in Wait(t.data.delay+1.2f))yield return null;
        Ok(t.State==TrapState.Destroyed && !t.kegs.gameObject.activeSelf && On(hp,t.id)==0 && TrapDamage.Last(scav.GetComponent<Health>(),out var lh) && lh.kind=="charge",$"explosion: set off from safety (a thing on the flagstone), it goes off after its fuse: a creature beside the kegs is struck, the player far off is not; spent (Destroyed)");
        Object.Destroy(thrown.gameObject);Object.Destroy(scav.gameObject);
        var fire=AbilityLibrary.All.FirstOrDefault(a=>a.id!=null && (a.id.Contains("fire") || a.id.Contains("flame") || a.id.Contains("ember") || a.id.Contains("inferno")));
        var t2=TrapVariant.Spawn<PowderCharge>(hall,"hall.charge2","hall",at+new Vector3(0,0,8),Quaternion.identity,20,"",x=>x.wall=2.69f);
        if(fire!=null){Cast(fire,t2.kegs.position+new Vector3(-3,1,0));foreach(var _ in Frames(2))yield return null;}
        Ok(fire!=null && t2.Lit && t2.LastBy=="fire",$"explosion: fire released near the kegs ({(fire!=null?fire.id:"no fire ability")}) lights it");
        foreach(var _ in Wait(t2.data.delay+1))yield return null;
    }

    // Bear trap.
    static IEnumerator Jaws()
    {
        var at=Lane(9);
        var t=TrapVariant.Spawn<BearTrap>(hall,"hall.jaws","hall",at,Quaternion.identity,21);
        ClueCheck(t,"concealed metal, chain and stake","glint","chain","stake");
        var hinge=at+new Vector3(0,0,-1.1f);var jaw=at+new Vector3(0,0,1.1f);
        Put(at);
        foreach(var _ in Wait(.5f))yield return null;
        Ok(t.State==TrapState.Triggered && On(hp,t.id)==1 && TrapHold.Held(p) && t.Holding==hp,$"jaws: stepping in, bitten once ({On(hp,t.id)}) and held");
        string verb=t.hands.Verb(p);
        bool pried=t.hands.Use(p);
        Ok(pried && verb=="Pry the jaws open" && !TrapHold.Held(p) && t.Holding==null,$"jaws: \"{verb}\" frees the leg");
        Put(hinge);
        bool set=Use(t.hands,hinge);
        Ok(set && t.State==TrapState.Reset && !t.Sprung,"jaws: a sprung trap can be set again by hand (Reset)");
        hits.Clear();
        bool wrong=Use(t.hands,jaw);
        Ok(wrong && t.Slips==1 && t.Sprung && On(hp,t.id)==1,"jaws: working the springs from the jaw side, they slip and snap on the hand (the wrong side)");
        Use(t.hands,hinge);
        bool pinned=Use(t.hands,hinge);
        foreach(var _ in Walk(jaw+new Vector3(0,0,1),hinge-new Vector3(0,0,1)))yield return null;
        Ok(pinned && t.State==TrapState.Disabled && !TrapHold.Held(p),"jaws: released safely from the correct side (the chain's, the hinge side) the springs are pinned: walking over it does nothing");
        bool unpin=Use(t.hands,hinge);
        Put(Away);
        var weight=Item(at+Vector3.up*.5f);
        foreach(var _ in Wait(1))yield return null;
        Ok(unpin && t.State==TrapState.Triggered && t.LastBy=="item" && t.Holding==null,$"jaws: a weighted thing dropped on it springs it from safety (by {t.LastBy})");
        Object.Destroy(weight.gameObject);
        Use(t.hands,hinge);Put(Away);
        var scav=Mon("Scavenger",at);
        foreach(var _ in Wait(.5f))yield return null;
        bool caught=TrapHold.Held(scav);
        foreach(var _ in Wait(t.data.holdSeconds+.5f))yield return null;
        Ok(caught && !TrapHold.Held(scav) && TrapDamage.Last(scav.GetComponent<Health>(),out var lh) && lh.kind=="jaws",$"jaws: an unaware Scavenger is bitten and held, tearing free after {t.data.holdSeconds} s");
        Object.Destroy(scav.gameObject);
    }


    // Exotic hazard (51D.4): the hushcap. Root 1.1 m before the hall's east wall (x 2.69), +x towards it.
    static IEnumerator Hush()
    {
        var at=Lane(14);var root=at+new Vector3(1.59f,0,0);
        var t=TrapVariant.Spawn<Hushcap>(hall,"hall.hushcap","hall",root,Quaternion.identity,41,"",x=>x.wall=1.1f);
        var centre=root+new Vector3(t.wall-.35f,0,0);
        ClueCheck(t,"caps that breathe, a fan of spore dust, husks of dead things","cap","dust","husk");
        var cap=t.clues.First(r=>r.name=="Clue cap").transform;var s0=cap.localScale;float most=0;
        for(float until=Time.time+1.5f;Time.time<until;){most=Mathf.Max(most,(cap.localScale-s0).magnitude);yield return null;}
        Ok(most>.004f,$"hushcap: the caps swell and sag as if breathing (by up to {most:F3} m): a tell with no outline or text");
        foreach(var _ in Walk(at+new Vector3(-1.2f,0,-3),at+new Vector3(-1.2f,0,3)))yield return null;
        Ok(t.Live && t.Fired==0,"hushcap: walking by a wall's width away sets nothing off");
        int hp0=hp.CurrentHealth;
        foreach(var _ in Stand(centre+new Vector3(-.7f,0,0),t.data.delay+1.5f))yield return null;
        Ok(t.State==TrapState.Triggered && On(hp,t.id)==1 && Has(hp,StatusKind.Silenced) && StatusBearer.Silenced(p) && Has(hp,StatusKind.Weakened) && hp0-hp.CurrentHealth>0,
            $"hushcap: treading close bursts it after a shiver ({t.data.delay} s); in the spores a body is struck once ({hp0-hp.CurrentHealth} of {t.data.damage}), hushed (no spell) and weakened");
        Clear(hp);Put(Away);
        foreach(var _ in Until(()=>t.State==TrapState.Reset,t.data.rearm+3))yield return null;
        bool capsBack=t.cluster.Cast<Transform>().Where(c=>c.name=="Cap").All(c=>c.gameObject.activeSelf);
        Ok(t.State==TrapState.Reset && capsBack,$"hushcap: the caps grow back {t.data.rearm} s after they burst");
        // A hauled load is set down in the cough.
        var cargo=Resources.LoadAll<ItemDefinition>("").FirstOrDefault(d=>d && Handling.Cumbersome(d));
        bool hauled=false;
        if(cargo){var item=cargo.Create();bag.items.Add(item);hauled=Hauling.Of(p).Haul(item);}
        foreach(var _ in Stand(centre+new Vector3(-.7f,0,0),t.data.delay+1.2f))yield return null;
        Ok(hauled && !Hauling.Of(p).Active && t.Dropped>=1,$"hushcap: someone hauling a load ({(cargo?cargo.displayName:"none found")}) doubles over in the spores and sets it down");
        Hauling.Of(p).SetDown();Clear(hp);Put(Away);
        foreach(var _ in Until(()=>t.State==TrapState.Reset,t.data.rearm+3))yield return null;
        // Burst from safety: a heavy thing dropped on it, the player well outside the cloud.
        int on0=On(hp,t.id),f0=t.Fired;
        var weight=Item(centre+Vector3.up*.5f);
        foreach(var _ in Wait(t.data.delay+2))yield return null;
        Ok(t.Fired==f0+1 && t.LastBy=="item" && On(hp,t.id)==on0,$"hushcap: something dropped on it bursts it from safety (by {t.LastBy}); standing back, the spores never reach");
        Object.Destroy(weight.gameObject);
        foreach(var _ in Until(()=>t.State==TrapState.Reset && !t.Puffing,t.data.rearm+3))yield return null;
        // Pinched off by hand, slowly: Disabled, and treading there does nothing.
        string verb=t.hands.Verb(p);
        bool pinched=Use(t.hands,centre+new Vector3(-1.2f,0,0));int f1=t.Fired;
        foreach(var _ in Stand(centre+new Vector3(-.5f,0,0),1))yield return null;
        Ok(pinched && verb=="Pinch off the caps" && t.State==TrapState.Disabled && t.Fired==f1 && !Has(hp,StatusKind.Silenced),"hushcap: pinching off the caps by hand (held, Dexterity assists) disables it");
        Put(Away);Object.Destroy(t.gameObject);
        // An unaware creature bursts it; the harm is the trap's, not the player's.
        var t2=TrapVariant.Spawn<Hushcap>(hall,"hall.hushcap2","hall",root,Quaternion.identity,42,"",x=>x.wall=1.1f);
        var scav=Mon("Scavenger",centre+new Vector3(-.5f,0,0));
        foreach(var _ in Wait(t2.data.delay+1.2f))yield return null;
        var life=scav.GetComponent<Health>();
        Ok(t2.Fired==1 && Has(scav,StatusKind.Silenced) && TrapDamage.Last(life,out var lh) && lh.kind=="hushcap" && !TrapDamage.PlayerCredit(lh),$"hushcap: an unaware Scavenger bursts it (by {t2.LastBy}), is hushed and struck by the trap, and no player is credited");
        Object.Destroy(scav.gameObject);
        foreach(var _ in Until(()=>t2.State==TrapState.Reset && !t2.Puffing,t2.data.rearm+3))yield return null;
        // Purifying light withers it; fire chars it so it never bursts.
        Cast(new AbilityDefinition{id="purification"},centre);
        Ok(t2.State==TrapState.Disabled && t2.LastBy=="light","hushcap: purifying light withers the caps (Disabled)");
        Object.Destroy(t2.gameObject);
        var t3=TrapVariant.Spawn<Hushcap>(hall,"hall.hushcap3","hall",root,Quaternion.identity,43,"",x=>x.wall=1.1f);
        Cast(new AbilityDefinition{id="fireball"},centre);
        foreach(var _ in Stand(centre+new Vector3(-.5f,0,0),t3.data.delay+1))yield return null;
        Ok(t3.State==TrapState.Destroyed && t3.Fired==0 && !t3.Puffing && On(hp,t3.id)==0,"hushcap: fire chars the caps: Destroyed, and they never burst");
        Put(Away);Object.Destroy(t3.gameObject);
    }

    // ---- Trap specialist talents (R41.9) and player trap recovery, crafting and placement (R51D.3) --------------------
    static System.Collections.Generic.List<string> Ranks()
    {
        var data=typeof(ThiefLedger).GetProperty("Data",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
        return (System.Collections.Generic.List<string>)data.GetType().GetField("ranks").GetValue(data);
    }
    static void Talent(string id,int n){var r=Ranks();r.RemoveAll(x=>x==id);for(int i=0;i<n;i++)r.Add(id);}
    static IEnumerator Specialist()
    {
        var at=Lane(15);
        var ids=new[]{"lightstep","sapper","trapper"};
        var was=ids.ToDictionary(x=>x,ThiefLedger.Talent);
        foreach(var x in ids)Talent(x,0);
        var defs=ids.Select(ThiefLedger.Get).ToList();
        Ok(defs.All(d=>d!=null && d.branch=="Traps") && ids.All(x=>ThiefLedger.StateOf(x)!=ThiefLedger.State.Learned) && ThiefLedger.Get("trapper").after.Contains("sapper"),
            $"trap specialist talents are ordinary talents of the unlock system (branch Traps; discovered from a source, then learned with a point; Trapper after Sapper): {string.Join(", ",defs.Select(d=>d?.name+" ("+ThiefLedger.Needs(d)+")"))}");
        // Light Step.
        bag.currentWeight=20;
        float w0=TrapWeight.Of(hp);Talent("lightstep",3);float w3=TrapWeight.Of(hp);
        float sturdy=TrapTuning.Live.sturdyCover;
        Ok(w0==95 && w3==59 && w0>=sturdy && w3<sturdy,$"Light Step: unlearned the player weighs {w0} kg on a cover (a sturdy cover holds {sturdy}: it breaks); with rank 3, {w3} kg: it holds");
        bag.currentWeight=0;Talent("lightstep",0);
        // Sapper.
        var t=TrapVariant.Spawn<BearTrap>(hall,"hall.spec.jaws","hall",at,Quaternion.identity,61);
        var hinge=at+new Vector3(0,0,-1.1f);var jaw=at+new Vector3(0,0,1.1f);
        float h0=t.HoldFor(t.hands);Talent("sapper",3);float h3=t.HoldFor(t.hands);
        int slips=t.Slips;hits.Clear();
        bool safe=Use(t.hands,jaw);
        Ok(Mathf.Abs(h0/h3-1.45f)<.01f && safe && t.Slips==slips && t.State==TrapState.Disabled && On(hp,t.id)==0,$"Sapper: working a trap by hand is quicker ({h0:F2} s to {h3:F2} s at rank 3) and from the wrong side the hands do not slip: pinned (Disabled)");
        // Trapper: take it up.
        Ok(t.hands.Verb(p)=="Pin the springs" || t.hands.Verb(p)=="Pull the pin","(a disabled jaw trap without Trapper only re-arms)");
        Talent("trapper",1);
        string verb=t.hands.Verb(p);int had=bag.items.Where(i=>i.definition && i.definition.id==BearTrap.JawTrapItem).Sum(i=>i.quantity);
        bool took=Use(t.hands,hinge);
        int have=bag.items.Where(i=>i.definition && i.definition.id==BearTrap.JawTrapItem).Sum(i=>i.quantity);
        Ok(took && verb=="Take up the trap" && have==had+1 && !t.gameObject.activeSelf && TrapLedger.Removed(t.id,"taken"),$"Trapper: \"{verb}\" puts the made-safe jaw trap in the pack ({had} to {have}) and it is gone from the floor");
        var again=TrapVariant.Spawn<BearTrap>(hall,"hall.spec.jaws","hall",at,Quaternion.identity,61);
        Ok(!again.gameObject.activeSelf,"Trapper: the ruins built again do not put a taken trap back (ledger: taken)");
        Object.Destroy(again.gameObject);Object.Destroy(t.gameObject);
        // Set it: Shift+Z.
        Put(at);p.transform.rotation=Quaternion.LookRotation(Vector3.forward);Physics.SyncTransforms();
        int before=BearTraps().Count;
        bool set=ThiefTools.SetJaws(p,out var said);
        var mine=BearTraps().Where(b=>b.owner==TrapMechanism.PlayerOwner).OrderByDescending(b=>b.GetInstanceID()).FirstOrDefault();
        Ok(set && mine && mine.setter==p.transform && mine.Live && BearTraps().Count==before+1 && bag.items.Where(i=>i.definition && i.definition.id==BearTrap.JawTrapItem).Sum(i=>i.quantity)==have-1,
            $"Trapper: Shift+Z sets the jaw trap a stride ahead on the floor, Armed, owned by the player (\"{said}\")");
        Put(Away);
        var scav=Mon("Scavenger",mine.transform.position);
        foreach(var _ in Wait(.5f))yield return null;
        var life=scav.GetComponent<Health>();
        Ok(mine.State==TrapState.Triggered && TrapDamage.Last(life,out var lh) && lh.trapId==mine.id && TrapDamage.PlayerCredit(lh) && KillCredit.Owner(mine.transform)==p.transform,
            "Trapper: a creature caught in a trap the player set is the player's catch (credited, as caltrops are), unlike the ruins' own traps");
        Object.Destroy(scav.gameObject);Object.Destroy(mine.gameObject);
        Talent("trapper",0);
        Ok(!ThiefTools.SetJaws(p,out var refused),$"without Trapper no jaw trap can be set (\"{refused}\")");
        // Crafting.
        var recipe=Professions.Recipes.FirstOrDefault(r=>r.product==BearTrap.JawTrapItem);
        Ok(recipe!=null && recipe.skill=="trapper" && Professions.Item(recipe.product),$"crafting: the guild workbench makes jaw traps for a Trapper ({recipe?.name}: {(recipe!=null?Professions.Cost(recipe):"")})");
        foreach(var kv in was)Talent(kv.Key,kv.Value);
        bag.items.RemoveAll(i=>i.definition && i.definition.id==BearTrap.JawTrapItem);
    }
    static List<BearTrap> BearTraps()=>Object.FindObjectsByType<BearTrap>(FindObjectsSortMode.None).Where(b=>b.gameObject.activeInHierarchy).ToList();

    // ---- Ecology's new creatures on the triggers (R42.4 a Skeleton on a plate, R42.5 a flier over them) --------------
    static IEnumerator Creatures()
    {
        var at=Lane(16);
        var plate=TrapVariant.Spawn<DartTrap>(hall,"hall.cre.darts","hall",at,Quaternion.identity,71,"",x=>x.span=2.69f);
        var jaws=TrapVariant.Spawn<BearTrap>(hall,"hall.cre.jaws","hall",at+new Vector3(-1.2f,0,4),Quaternion.identity,72);
        // A flier first: hovering over the plate and the jaws, it sets neither off.
        var bat=Mon("Bat",at);
        for(float t0=Time.time;Time.time-t0<1.2f;){bat.transform.position=Vector3.Lerp(at,at+new Vector3(-1.2f,0,4),(Time.time-t0)/1.2f);yield return null;}
        foreach(var _ in Wait(.5f))yield return null;
        Ok(bat.Aloft>1 && plate.Volleys==0 && plate.Live && jaws.Live && !TrapHold.Held(bat),$"a flying creature (Gloom Bat, {bat.Aloft:F2} m aloft, {TrapWeight.Of(bat.GetComponent<Health>())} kg) passes over a pressure slab and a jaw trap and sets neither off");
        Object.Destroy(bat.gameObject);
        foreach(var _ in Frames(3))yield return null;
        // A Skeleton is a walker: its weight on the slab looses the darts.
        var sk=Mon("Skeleton",at);
        foreach(var _ in Wait(plate.data.delay+1))yield return null;
        var life=sk.GetComponent<Health>();
        Ok(plate.Volleys>=1 && plate.LastBy.Contains("Skeleton") && TrapDamage.Last(life,out var lh) && lh.kind=="darts" && !TrapDamage.PlayerCredit(lh),$"a Skeleton ({TrapWeight.Of(life)} kg) stepping on a pressure plate sets it off (by {plate.LastBy}) and is struck by the trap, no player credited");
        Object.Destroy(sk.gameObject);Object.Destroy(plate.gameObject);Object.Destroy(jaws.gameObject);
    }
    // Trapped chest and the cursed reliquary.
    static IEnumerator Chest()
    {
        var at=Lane(10);
        var t=TrapVariant.Spawn<TrappedChest>(hall,"hall.chest","hall",at,Quaternion.identity,22,"",x=>x.cursed=false);
        ClueCheck(t,"suspicious hinge and line","new hinge","line","needle hole");
        var front=at+new Vector3(0,0,1.1f);var back=at+new Vector3(0,0,-1.1f);
        bool opened=Use(t.open,front);
        Ok(opened && t.Opened && t.State==TrapState.Triggered && On(hp,t.id)==1 && Has(hp,StatusKind.Poisoned),$"chest: opened from the front while armed, the needle strikes once and poisons");
        Clear(hp);
        bool spilt=t.Spilt;
        Ok(TrapLedger.Removed(t.id,"opened"),$"chest: the ledger records it opened{(spilt?", its loot lying beside it":" (no biome spoils to spill here)")}");
        if(spilt){Object.Destroy(t.Spilt.gameObject);foreach(var _ in Frames(3))yield return null;Ok(TrapLedger.Removed(t.id,"loot"),"chest: once its loot is taken, the ledger records the loot removed (never refilled)");}
        var t2=TrapVariant.Spawn<TrappedChest>(hall,"hall.chest2","hall",at+new Vector3(0,0,6),Quaternion.identity,23,"",x=>x.cursed=false);
        Put(at+new Vector3(0,0,7.1f));
        bool fromFront=t2.line.Usable(p,out _);
        bool fromBack=Use(t2.line,at+new Vector3(0,0,4.9f));
        hits.Clear();
        bool safe=Use(t2.open,at+new Vector3(0,0,7.1f));
        Ok(!fromFront && fromBack && t2.State==TrapState.Disabled && safe && t2.Opened && On(hp,t2.id)==0,"chest: the line can be cut only from behind (the correct side): then it opens safely");
        var r=TrapVariant.Spawn<TrappedChest>(hall,"hall.reliquary","hall",at+new Vector3(0,0,-6),Quaternion.identity,24,"",x=>x.cursed=true);
        ClueCheck(r,"fine inscriptions and residue","inscription","residue");
        var pure=AbilityLibrary.Get("purification")??AbilityLibrary.Get("consecration")??AbilityLibrary.Get("divine_light");
        if(pure!=null)Cast(pure,r.transform.position+new Vector3(0,1,2));
        Ok(pure!=null && r.State==TrapState.Disabled,$"reliquary: purifying magic ({(pure!=null?pure.id:"none")}) cast beside it lifts the curse (Disabled)");
        var r2=TrapVariant.Spawn<TrappedChest>(hall,"hall.reliquary2","hall",at+new Vector3(0,0,-12),Quaternion.identity,25,"",x=>x.cursed=true);
        Use(r2.open,at+new Vector3(0,0,-10.9f));
        Ok(r2.State==TrapState.Triggered && Has(hp,StatusKind.Cursed),"reliquary: opened while armed, it curses whoever opens it");
        Clear(hp);
    }

    // Magical rune.
    static IEnumerator Glyph()
    {
        var at=Lane(11);
        var t=TrapVariant.Spawn<WardGlyph>(hall,"hall.glyph","hall",at,Quaternion.identity,26);
        ClueCheck(t,"fine inscriptions and residue","inscription","residue");
        foreach(var _ in Walk(at+new Vector3(-1.5f,0,-3),at+new Vector3(-1.5f,0,3)))yield return null;
        Ok(t.Live,"glyph: stepping round the inscription (avoiding it) wakes nothing");
        Put(at);
        foreach(var _ in Wait(t.data.delay+.5f))yield return null;
        Ok(t.State==TrapState.Triggered && On(hp,t.id)==1 && Has(hp,StatusKind.Frostbite),$"glyph: stepping inside it wakes it: a hum, then one burst of cold ({On(hp,t.id)} blow, frostbite)");
        Clear(hp);Put(Away);
        foreach(var _ in Until(()=>t.State==TrapState.Reset,t.data.rearm+2))yield return null;
        Ok(t.State==TrapState.Reset && t.Charges==t.data.charges-1,$"glyph: it recharges {t.data.rearm} s later ({t.Charges} of {t.data.charges} left)");
        var arcane=AbilityLibrary.All.FirstOrDefault(a=>a.category==AbilityCategory.Arcane);
        if(arcane!=null)Cast(arcane,at+new Vector3(0,1.4f,3));
        Ok(arcane!=null && t.State==TrapState.Disabled && t.LastBy=="dispelled",$"glyph: dispelled by an existing compatible ability ({(arcane!=null?arcane.id:"no arcane ability")}) cast beside it");
        var t2=TrapVariant.Spawn<WardGlyph>(hall,"hall.glyph2","hall",at+new Vector3(0,0,6),Quaternion.identity,27);
        bool scraped=Use(t2.scrape,Floor(t2.scrape.transform.position,at.y));
        Ok(scraped && t2.State==TrapState.Destroyed,"glyph: scraped out by hand from its edge it is gone for good (Destroyed)");
        var t3=TrapVariant.Spawn<WardGlyph>(hall,"hall.glyph3","hall",at+new Vector3(0,0,-6),Quaternion.identity,28);
        Put(Away);
        var scav=Mon("Scavenger",t3.transform.position);
        foreach(var _ in Wait(t3.data.delay+.5f))yield return null;
        Ok(t3.State==TrapState.Triggered && TrapDamage.Last(scav.GetComponent<Health>(),out var lh) && lh.kind=="glyph","glyph: an unaware Scavenger stepping in wakes it and is struck");
        Object.Destroy(scav.gameObject);
    }

    // Boss rules: the Sovereign never sets off or is struck by a trap; a creature too wide for a pit walks over it (TrapCheck).
    static IEnumerator Bosses()
    {
        var at=Lane(12);
        var king=Mon("Brute",at);
        var crown=king.gameObject.AddComponent<KistaSovereign>();crown.enabled=false;
        var plate=TrapVariant.Spawn<DartTrap>(hall,"hall.boss.darts","hall",at,Quaternion.identity,31,"",x=>x.span=2.69f);
        var jaws=TrapVariant.Spawn<BearTrap>(hall,"hall.boss.jaws","hall",at+new Vector3(0,0,.01f),Quaternion.identity,32);
        var glyph=TrapVariant.Spawn<WardGlyph>(hall,"hall.boss.glyph","hall",at+new Vector3(0,0,.02f),Quaternion.identity,33);
        var axe=TrapVariant.Spawn<SwingingAxe>(hall,"hall.boss.axe","hall",at,Quaternion.identity,34,"",x=>{x.halfSpan=2.69f;x.height=5.2f;});
        foreach(var _ in Wait(3))yield return null;
        var life=king.GetComponent<Health>();
        Ok(plate.Volleys==0 && jaws.Live && glyph.Live && !TrapHold.Held(king) && hits.All(h=>h.hit.victim!=life),$"boss: a Sovereign standing on a dart slab, a bear trap and a glyph, under a swinging axe, sets none off and is never struck ({hits.Count(h=>h.hit.victim==life)} blows)");
        Object.Destroy(king.gameObject);
        foreach(var t in new TrapVariant[]{plate,jaws,glyph,axe})Object.Destroy(t.gameObject);
    }

    // Section 41: skills assist (shorter holds), never required.
    static IEnumerator Skills()
    {
        var kinds=new (string kind,CharacterStats.Attribute want)[]{("jaws",CharacterStats.Attribute.Strength),("axe",CharacterStats.Attribute.Strength),("crusher",CharacterStats.Attribute.Strength),("glyph",CharacterStats.Attribute.Intelligence),("reliquary",CharacterStats.Attribute.Faith),("darts",CharacterStats.Attribute.Dexterity),("chest",CharacterStats.Attribute.Dexterity)};
        var all=TrapMechanism.All.OfType<TrapVariant>().Where(t=>t.id.StartsWith("hall.")).ToList();
        var rows=new List<string>();bool ok=true;
        foreach(var (kind,want) in kinds)
        {
            var t=all.FirstOrDefault(x=>x.Kind==kind);
            var h=t?t.GetComponentsInChildren<TrapHandle>().FirstOrDefault(x=>x.role!="open" && x.role!="free"):null;
            if(!h){ok=false;rows.Add(kind+": no handle");continue;}
            Skill(want,0);float slow=t.HoldFor(h);
            Skill(want,12);float quick=t.HoldFor(h);
            Skill(want,0);
            ok&=t.data.skill==want && quick<slow*.9f && slow>0;
            rows.Add($"{kind} {want} {slow:F2}s->{quick:F2}s");
        }
        Restore();
        Ok(ok,$"skills assist and are never required: Dexterity delicate, Strength heavy, Intelligence magical, Faith cursed (hold at 0 and 12 points: {string.Join("; ",rows)})");
        yield break;
    }

    // ---- 2. Generated seeds ------------------------------------------------------------------------------------------
    static IEnumerator SeedRun(int seeds,int days=2)
    {
        var tune=TrapTuning.Live;
        var kinds=new Dictionary<string,int>();var styles=new Dictionary<string,int>();
        int overCap=0,badSpot=0,blocked=0,rolled=0,total=0,withVariant=0,spots=0,longs=0,slopes=0,tilted=0;
        string bad="";int pickSeed=-1;
        bool bridgeDone=false,chamberDone=false,remainsDone=false;
        Data("seed | day 1 variants | day 2 variants | pit styles | rejections (top)");
        for(int seed=1;seed<=seeds;seed++)
        {
            SessionState.SetInt("Kista.Seed",seed);
            DungeonGenerationDirector.RegenerateDungeon();
            foreach(var _ in Frames(12))yield return null;
            var w=KistaWorld.Live;var dir=TrapDirector.Live;
            if(!w || !dir){Ok(false,$"seed {seed}: no dungeon or no trap director");continue;}
            var d1=dir.Placed.Where(t=>t is TrapVariant).Cast<TrapVariant>().ToList();
            if(d1.Count(t=>!(t is Hushcap))>tune.maxVariantsPerDay)overCap++;
            foreach(var t in d1)
            {
                if(TrapAnchors.Protected(w,t.transform.position,tune.doorClear*.5f,out var why)){badSpot++;bad+=$" {t.id}({why})";}
                // Every pressure flagstone lies flat on the floor (no corner over a step).
                foreach(var pl in t.GetComponentsInChildren<Transform>().Where(c=>c.name.StartsWith("Plate")))
                {
                    // Each corner's floor against the slab's own plane (a boulder's flagstone lies along its grade).
                    var ys=new List<float>();
                    foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1}){var c=pl.position+pl.right*sx*.5f+pl.forward*sz*.45f;if(TrapAnchors.Support(c,out float py,.3f,.4f))ys.Add(py-c.y);}
                    if(ys.Count<4 || ys.Max(Mathf.Abs)>.06f){tilted++;bad+=$" {t.id} plate uneven ({(ys.Count<4?"no floor under a corner":ys.Max(Mathf.Abs).ToString("F2")+" m")})";}
                }
            }
            foreach(var pit in dir.Placed.OfType<SpikePit>())
            {
                string s=pit.style==""?"spikes":pit.style;styles.TryGetValue(s,out int n);styles[s]=n+1;
            }
            // Every room still reachable from the entrance with the new traps in place.
            var rooms=w.Rooms;int cut=0;
            for(int i=1;i<rooms.Length;i++)if(!TrapAnchors.Walk(rooms[0].position,rooms[i].position,2))cut++;
            if(cut>0){blocked++;bad+=$" seed{seed}:{cut} rooms cut off";}
            string top=string.Join("; ",dir.Log.Where(l=>l.StartsWith($"TRAP reject seed {seed} day") && l.Contains("variant")).Select(l=>l.Substring(l.IndexOf(':',l.IndexOf("day"))+2)).Take(3));
            // The pit styles are tried in the world as built (a rebuild of the same seed need not lay every room's clutter the same).
            var styled=dir.Placed.OfType<SpikePit>().ToList();
            if(styled.Any(x=>x.style=="bridge" || x.style=="chamber" || x.style=="remains" && x.Left))foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))m.gameObject.SetActive(false);
            var bp=styled.FirstOrDefault(x=>x.style=="bridge");if(!bridgeDone && bp){bridgeDone=true;var e=BridgeTest(bp,seed);while(e.MoveNext())yield return e.Current;}
            var cp=styled.FirstOrDefault(x=>x.style=="chamber");if(!chamberDone && cp){chamberDone=true;var e=ChamberTest(cp,seed);while(e.MoveNext())yield return e.Current;}
            var rp=styled.FirstOrDefault(x=>x.style=="remains" && x.Left);if(!remainsDone && rp){remainsDone=true;var e=RemainsTest(rp,seed);while(e.MoveNext())yield return e.Current;}
            bool grew=w.Grow();if(!grew)rolled++;
            foreach(var _ in Frames(12))yield return null;
            var d2=dir.Placed.Where(t=>t is TrapVariant && !d1.Contains(t)).Cast<TrapVariant>().ToList();
            spots+=Enumerable.Range(0,w.plan.ways.Count).Sum(k=>{var l=dir.PassageSpots(w,k);longs+=l.Count(s=>s.longLevel);slopes+=l.Count(s=>s.run!=null);return l.Count;});dir.Rejected.Clear();
            if(d2.Count(t=>!(t is Hushcap))>tune.maxVariantsPerDay)overCap++;
            foreach(var t in d1.Concat(d2)){kinds.TryGetValue(t.Kind,out int n);kinds[t.Kind]=n+1;}
            total+=d1.Count+d2.Count;if(d1.Count+d2.Count>0)withVariant++;
            if(pickSeed<0 && d1.Count>=2)pickSeed=seed;
            Data($"seed {seed} | {string.Join(",",d1.Select(t=>t.Kind))} | {string.Join(",",d2.Select(t=>t.Kind))} | {string.Join(",",dir.Placed.OfType<SpikePit>().Select(x=>x.style==""?"spikes":x.style))} | {top}");
        }
        Data($"passage sites over {seeds} seeds (measured after the last night): {spots} valid, {longs} long and level (crusher, net, powder), {slopes} on a falling grade (boulder)");
        Data($"over {seeds} seeds (days 1 to {days}): {total} variant traps: {string.Join(", ",kinds.OrderByDescending(k=>k.Value).Select(k=>k.Key+" "+k.Value))}; pit styles {string.Join(", ",styles.Select(k=>k.Key+" "+k.Value))}");
        var every=new[]{"darts","axe","crusher","boulder","debris","net","flame","gas","charge","jaws","chest","reliquary","glyph"};
        var missing=every.Where(k=>!kinds.ContainsKey(k)).ToList();
        Ok(total>0 && withVariant>=seeds-2,$"ordinary generated runs contain the section 41 variants ({total} over {seeds} seeds, on {withVariant} seeds)");
        Ok(missing.Count<=2,$"the kinds appear across the seeds ({every.Length-missing.Count} of {every.Length}; not generated in this sweep: {string.Join(",",missing)})");
        kinds.TryGetValue("hushcap",out int hush);
        Ok(hush>0,$"the exotic hazard (hushcap) grows in ordinary generated runs, in deep rooms by a wall ({hush} over {seeds} seeds, days 1 to {days}; not counted against the nightly cap)");
        Ok(tilted==0,$"every pressure flagstone of the generated traps lies flat on the floor, no corner over a step ({tilted} uneven)");
        Ok(overCap==0,$"at most {tune.maxVariantsPerDay} variant traps a night");
        Ok(badSpot==0,$"none in the protected rooms or the doorway landing zones{bad}");
        Ok(blocked==0 && rolled==0,$"every room stays reachable from the entrance, and a night still grows the ruins ({blocked} seeds cut a room off, {rolled} rolled back)");
        // -- Pit styles ----------------------------------------------------------------------------------------------
        if(!bridgeDone)Ok(false,"no plank bridge pit in the sweep to test");
        if(!remainsDone)Ok(false,"no pit with remains in the sweep to test");
        if(!chamberDone)Ok(false,"no pit with a hidden chamber in the sweep to test");
        if(pickSeed>0){var e=Persist(pickSeed);while(e.MoveNext())yield return e.Current;}
        else Ok(false,"no seed with two variants to test persistence on");
    }
    // ---- Clutter determinism and trap-aware paths (R41.2 avoiding monsters) --------------------------------------------
    static List<string> ClutterOf(KistaWorld w)=>w.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Clutter ") && t.parent)
        .Select(t=>$"{t.parent.name}|{t.name}|{t.localPosition.x:F2},{t.localPosition.y:F2},{t.localPosition.z:F2}").OrderBy(s=>s).ToList();
    static bool Crosses(NavMeshPath path,TrapMechanism t)
    {
        if(path.corners.Length<2 || !TrapPaths.Footprint(t,out var c,out var rot,out var size))return false;
        var inv=Quaternion.Inverse(rot);
        for(int i=1;i<path.corners.Length;i++)
        {
            var a=path.corners[i-1];var b=path.corners[i];int n=Mathf.Max(1,Mathf.CeilToInt((b-a).magnitude/.1f));
            for(int k=0;k<=n;k++)
            {
                var l=inv*(Vector3.Lerp(a,b,(float)k/n)-c);
                if(Mathf.Abs(l.x)<size.x*.5f-.15f && Mathf.Abs(l.z)<size.z*.5f-.15f)return true;
            }
        }
        return false;
    }
    static float Length(NavMeshPath p){float s=0;for(int i=1;i<p.corners.Length;i++)s+=(p.corners[i]-p.corners[i-1]).magnitude;return s;}
    static IEnumerator AvoidRun()
    {
        // 1. A rebuilt seed lays the same clutter whoever stands in its rooms (creatures and the player are passers-by).
        int same=0,tried=0;string diff="";
        var bodies=new List<GameObject>();
        for(int seed=1;seed<=3;seed++)
        {
            var e=Regenerate(seed);while(e.MoveNext())yield return e.Current;
            var w=KistaWorld.Live;var first=ClutterOf(w);
            // Stand creatures and the player on clutter spots in several rooms, then rebuild the same seed under them.
            var spots=w.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Clutter ")).GroupBy(t=>t.parent).Select(g=>g.First().position).Take(6).ToList();
            for(int i=0;i<spots.Count;i++)
            {
                if(i==0){Put(spots[i]+Vector3.up*.05f);continue;}
                var m=Mon(i%2==0?"Scavenger":"Hound",spots[i]+Vector3.up*.05f);bodies.Add(m.gameObject);
            }
            Physics.SyncTransforms();
            SessionState.SetInt("Kista.Seed",seed);
            Fresh();
            foreach(var _ in Frames(12))yield return null;
            var again=ClutterOf(KistaWorld.Live);
            tried++;
            if(first.SequenceEqual(again))same++;
            else{diff+=$" seed {seed}: {first.Except(again).Count()} moved of {first.Count}";Data($"clutter seed {seed} first-only: {string.Join(" ; ",first.Except(again).Take(4))} || rebuilt-only: {string.Join(" ; ",again.Except(first).Take(4))}; rooms differing: {string.Join(",",first.Except(again).Select(s=>s.Split('|')[0]).Distinct())}");}
            foreach(var b in bodies)if(b)Object.Destroy(b);bodies.Clear();
            Data($"clutter seed {seed}: {first.Count} pieces first build, {again.Count} rebuilt with the player and {spots.Count-1} creatures standing on clutter spots");
        }
        Ok(tried>0 && same==tried,$"a rebuilt seed lays its clutter identically with the player and creatures standing on clutter spots ({same} of {tried} seeds){diff}");

        // 2. Trap floors carry NavMesh areas; a creature plans round the traps its group knows, not round unknown ones.
        {
            var e=Regenerate(1);while(e.MoveNext())yield return e.Current;
            var dir=TrapDirector.Live;
            foreach(var _ in UntilReal(()=>!TrapPaths.Busy,120))yield return null;
            foreach(var _ in Frames(20))yield return null;
            foreach(var _ in UntilReal(()=>!TrapPaths.Busy,120))yield return null;
            int marked=dir.Placed.Count(t=>t && dir.AreaOf(t));
            Ok(marked>0 && marked==dir.Placed.Count(t=>t && t.State!=TrapState.Destroyed),$"every placed trap marks its floor with a NavMesh area ({marked} of {dir.Placed.Count}; background rebuilds {TrapPaths.Rebuilds})");
            var scav=Mon("Scavenger",KistaWorld.Live.Rooms[0].position+Vector3.up*50);
            // A pit with floor on both sides along its length and room to go round it.
            SpikePit pit=null;Vector3 from=default,to=default;var path=new NavMeshPath();
            foreach(var cand in dir.Placed.OfType<SpikePit>().Where(x=>x && x.State==TrapState.Armed && x.owner==""))
            {
                foreach(var axis in new[]{cand.transform.forward,cand.transform.right})
                {
                    float reach=Mathf.Max(cand.half.x,cand.half.y)+1.6f;
                    if(!NavMesh.SamplePosition(cand.transform.position+axis*reach,out var ha,.6f,NavMesh.AllAreas) || !NavMesh.SamplePosition(cand.transform.position-axis*reach,out var hb,.6f,NavMesh.AllAreas))continue;
                    if(!TrapPaths.Path(scav,ha.position,hb.position,path) || path.status!=NavMeshPathStatus.PathComplete || !Crosses(path,cand))continue;
                    pit=cand;from=ha.position;to=hb.position;break;
                }
                if(pit)break;
            }
            if(!pit)Ok(false,"no armed unowned pit with floor on both sides to test paths round");
            else
            {
                Data($"path test on {pit.id}: {from:F1} to {to:F1}, unowned: the Scavenger's way crosses the cover (unaware)");
                pit.owner="Scavenger";
                foreach(var _ in Until(()=>dir.AreaOf(pit) && dir.AreaOf(pit).area==TrapPaths.Area("Scavenger"),10))yield return null;
                foreach(var _ in Frames(3))yield return null;
                foreach(var _ in UntilReal(()=>!TrapPaths.Busy,120))yield return null;
                foreach(var _ in Frames(5))yield return null;
                var v=dir.AreaOf(pit);
                NavMesh.SamplePosition(pit.transform.position,out var hd,.5f,NavMesh.AllAreas);
                Data($"area of {pit.id}: volume {(v?v.area:-9)} (want {TrapPaths.Area("Scavenger")}), parent {(v?v.transform.parent.name:"-")}, sampled mask {hd.mask} at {hd.position:F2} (pit {pit.transform.position:F2}), rebuild done {(TrapPaths.Pending==null?"none":TrapPaths.Pending.isDone.ToString())}, rebuilds {TrapPaths.Rebuilds}");
                bool area=v && v.area==TrapPaths.Area("Scavenger") && NavMesh.SamplePosition(pit.transform.position,out var hc,.5f,NavMesh.AllAreas) && (hc.mask & (1<<TrapPaths.Area("Scavenger")))!=0;
                var own=new NavMeshPath();var other=new NavMeshPath();
                bool a1=TrapPaths.Path(scav,from,to,own) && own.status==NavMeshPathStatus.PathComplete;
                bool a2=NavMesh.CalculatePath(from,to,TrapPaths.Filter("Hound"),other) && other.status==NavMeshPathStatus.PathComplete;
                Ok(area,$"covering {pit.id}, the Scavenger group takes it over: its floor becomes area \"Trap Scavenger\" on the rebaked mesh");
                Ok(a1 && !Crosses(own,pit) && a2 && Crosses(other,pit),$"a Scavenger plans round its own pit ({Length(own):F1} m, not over the cover) while a Hound, unaware, plans straight over it ({Length(other):F1} m)");
            }
            // A wire across a passage cannot be gone round: the Scavenger crosses its own wire without tripping it,
            // and the path cost keeps it to the one way through.
            var wire=dir.Placed.OfType<Tripwire>().FirstOrDefault(x=>x && x.State==TrapState.Armed);
            if(!wire)Ok(false,"no armed wire to test");
            else
            {
                wire.owner="Scavenger";
                foreach(var _ in Until(()=>dir.AreaOf(wire) && dir.AreaOf(wire).area==TrapPaths.Area("Scavenger"),10))yield return null;
                foreach(var _ in Frames(3))yield return null;
                foreach(var _ in UntilReal(()=>!TrapPaths.Busy,120))yield return null;
                var span=Vector3.ProjectOnPlane(wire.b-wire.a,Vector3.up);var across=Vector3.Cross(Vector3.up,span.normalized);
                var mid=(wire.a+wire.b)*.5f;
                NavMesh.SamplePosition(mid+across*3,out var wa,1.5f,NavMesh.AllAreas);NavMesh.SamplePosition(mid-across*3,out var wb,1.5f,NavMesh.AllAreas);
                var wp=new NavMeshPath();bool through=TrapPaths.Path(scav,wa.position,wb.position,wp) && wp.status==NavMeshPathStatus.PathComplete;
                scav.transform.position=wa.position;Physics.SyncTransforms();
                for(int i=0;i<=45;i++){scav.transform.position=Vector3.Lerp(wa.position,wb.position,i/45f);Physics.SyncTransforms();yield return null;}
                var keep=wire.State;
                var hound=Mon("Hound",wa.position);
                for(int i=0;i<=45;i++){hound.transform.position=Vector3.Lerp(wa.position,wb.position,i/45f);Physics.SyncTransforms();yield return null;}
                Ok(through && keep==TrapState.Armed && wire.State==TrapState.Triggered,$"{wire.id}: a Scavenger walks over its own wire without tripping it (state {keep}); a Hound walking the same line trips it ({wire.State})");
                Object.Destroy(hound.gameObject);
                // Home ground: a Hound that settled beside the wire (its own room's doorway) knows it; one from far off does not.
                wire.owner="";bool re=wire.Repair("",out var rwhy);
                var local=Mon("Hound",wa.position);
                var homeDen=Object.FindAnyObjectByType<HuntSpawner>();if(homeDen)local.transform.SetParent(homeDen.transform,true);
                typeof(MonsterBrain).GetField("<Origin>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance)?.SetValue(local,wa.position);
                for(int i=0;i<=45;i++){local.transform.position=Vector3.Lerp(wa.position,wb.position,i/45f);Physics.SyncTransforms();yield return null;}
                var homeState=wire.State;
                Ok(re && local.Origin==wa.position && wire.Home(local) && wire.Live && (homeState==TrapState.Armed || homeState==TrapState.Reset),$"{wire.id} re-armed ({(re?"ok":rwhy)}), unowned: a Hound that settled {Vector3.Distance(local.Origin,wire.Mid):F1} m from it (its home ground) walks over it untripped ({homeState}); the stranger Hound above tripped it");
                Object.Destroy(local.gameObject);
            }
            Object.Destroy(scav.gameObject);
            // A site surveyed while the player stands on it is still clear (bait posts, landings, doorways).
            var feet=KistaWorld.Live.Rooms[1].position;
            if(TrapAnchors.Support(feet+Vector3.up*.5f,out float fy2,.8f,1.5f)){feet.y=fy2;Put(feet);Physics.SyncTransforms();
                Ok(TrapAnchors.Headroom(feet,.35f,1.8f),"a bait or landing site surveyed while the player stands on it is still clear (creatures and the player are passers-by)");}
        }
    }
    static void Fresh()=>DungeonGenerationDirector.RegenerateDungeon();
    static IEnumerator Regenerate(int seed)
    {
        SessionState.SetInt("Kista.Seed",seed);
        Fresh();
        foreach(var _ in Frames(12))yield return null;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))m.gameObject.SetActive(false);
    }
    static IEnumerator BridgeTest(SpikePit pit,int seed)
    {
        fpc.enabled=false;
        bag.currentWeight=0;
        foreach(var _ in Stand(pit.transform.position+Vector3.up*.02f,1.5f))yield return null;
        bool held=pit.Live;
        bag.currentWeight=50;
        foreach(var _ in Stand(pit.transform.position+Vector3.up*.02f,.3f))yield return null;
        fpc.enabled=true;
        foreach(var _ in Wait(pit.crack+2.5f))yield return null;
        bag.currentWeight=0;
        bool fell=pit.Falls>=1 && TrapWeight.Feet(hp)<pit.FloorY-1;
        Ok(held && pit.State==TrapState.Exposed && fell && pit.spikeDamage==0 && pit.clues.Contains("planks"),$"collapsing bridge: the plank span over the cavity holds a lightly laden player ({75} kg) and gives under a heavily laden one ({75+50} kg; reduce carried weight); no stakes below (on seed {seed}, {pit.id})");
        fpc.enabled=false;
        Put(pit.ladder.TopExit+Vector3.up*.05f);fpc.enabled=true;
        foreach(var _ in Wait(.5f))yield return null;
        Ok(TrapAnchors.Walk(pit.ladder.TopExit,KistaWorld.Live.Rooms[0].position,2),"collapsing bridge: the cavity keeps its ladder and its top leads back to the entrance");
    }
    static IEnumerator RemainsTest(SpikePit pit,int seed)
    {
        bool bones=pit.transform.Find("Remains skull") && pit.transform.Find("Clue dropped blade") && pit.clues.Contains("discarded gear");
        var loot=pit.Left;
        Ok(bones && loot,$"previous expedition remains: bones and a helm at the bottom, a dropped blade by the rim (a clue), their gear lying with them (seed {seed}, {pit.id})");
        if(loot)Object.Destroy(loot.gameObject);
        foreach(var _ in Frames(3))yield return null;
        bool gone=TrapLedger.Removed(pit.id,"remains");
        // Laying the same remains again (as a re-entry rebuilds the tile from its record) leaves the gear out.
        string json=TrapLedger.Capture();TrapLedger.Clear();TrapLedger.Restore(json);
        pit.Variant("remains",new System.Random(pit.seed));
        Ok(gone && !pit.Left && TrapLedger.Removed(pit.id,"remains"),"remains: once their gear is taken the ledger records it (and survives a save round-trip); laying the tile again does not put it back");
    }
    static IEnumerator ChamberTest(SpikePit pit,int seed)
    {
        pit.Break("test");
        foreach(var _ in Wait(1.5f))yield return null;
        var inside=pit.alcove?pit.alcove.TransformPoint(0,0,.3f):pit.transform.position;
        bool floorOk=TrapAnchors.Support(inside+Vector3.up*.3f,out float y,.6f,.6f);
        var foot=new Vector3(inside.x,y,inside.z);
        var inWay=Physics.OverlapCapsule(foot+Vector3.up*.33f,foot+Vector3.up*1.05f,.25f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(c=>!c.GetComponentInParent<LootItem>()).Select(c=>c.name+"<"+(c.transform.parent?c.transform.parent.name:"")).ToList();
        bool stand=floorOk && inWay.Count==0;
        if(inWay.Count>0)Data("chamber headroom blocked by "+string.Join(", ",inWay));
        Ok(pit.alcove && stand && pit.Left,$"hidden chamber: an alcove opens off the cavity, with headroom, holding the remains and what they left (seed {seed}, {pit.id}: alcove {(bool)pit.alcove}, floor and headroom {stand}, loot {(bool)pit.Left}, floor y {y-pit.BottomY:+0.00;-0.00} from the cavity floor)");
        TrapHold.Free(p);fpc.enabled=false;Put(new Vector3(inside.x,y+.02f,inside.z));
        foreach(var _ in Frames(3))yield return null;
        // The way out: from the alcove to the foot of the ladder on the cavity floor, then up it.
        float bottom=pit.BottomY,feet=TrapWeight.Feet(hp)-y;
        float toLadder=pit.ladder?Vector3.ProjectOnPlane(pit.ladder.transform.position-inside,Vector3.up).magnitude:99;
        bool clear=pit.ladder && !Physics.Linecast(inside+Vector3.up*.6f,pit.ladder.transform.position+Vector3.up*.6f-pit.ladder.transform.forward*-.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        fpc.enabled=true;
        Ok(Mathf.Abs(feet)<.3f && toLadder<4.5f && Mathf.Abs(y-bottom)<.2f,$"hidden chamber: its floor is the cavity floor ({y-bottom:+0.00;-0.00} m) and the ladder out is {toLadder:F1} m away across the cavity (a body stands there, feet {feet:+0.00;-0.00} m; line to the ladder clear: {clear})");
    }
    static IEnumerator Persist(int seed)
    {
        var e=Regenerate(seed);while(e.MoveNext())yield return null;
        var w=KistaWorld.Live;var dir=TrapDirector.Live;var exp=w.plan.expedition;
        // Passage traps first: their sites do not depend on how a room's clutter happens to be laid.
        var vars=dir.Placed.OfType<TrapVariant>().OrderBy(t=>t.tile.StartsWith("p")?0:1).ToList();
        // Change their states: the first is disabled, the second set off (and broken if it can be).
        var methods=typeof(TrapVariant).GetMethod("Disable",BindingFlags.NonPublic|BindingFlags.Instance);
        var breaker=typeof(TrapVariant).GetMethod("Break",BindingFlags.NonPublic|BindingFlags.Instance);
        methods.Invoke(vars[0],new object[]{"test"});
        breaker.Invoke(vars[1],new object[]{"test"});
        var saved=dir.Placed.Where(t=>t).ToDictionary(t=>t.id,t=>t.State);
        string json=TrapLedger.Capture();
        DungeonGenerationDirector.RegenerateDungeon();KistaWorld.Live.plan.expedition=exp;
        TrapLedger.Clear();TrapLedger.Restore(json);
        foreach(var _ in Frames(12))yield return null;
        var rebuilt=dir.Placed.Where(t=>t).ToList();
        var back=saved.Where(kv=>rebuilt.Any(t=>t.id==kv.Key)).ToList();
        var lost=saved.Keys.Where(k=>!rebuilt.Any(t=>t.id==k)).ToList();
        bool same=back.All(kv=>rebuilt.Count(t=>t.id==kv.Key)==1 && rebuilt.First(t=>t.id==kv.Key).State==kv.Value);
        bool changedBack=rebuilt.Any(t=>t.id==vars[0].id && t.State==TrapState.Disabled) && rebuilt.Any(t=>t.id==vars[1].id && t.State==TrapState.Destroyed);
        Ok(same && changedBack && lost.Count==0,$"re-entering the tiles (rebuilt from the same plan with the saved ledger), every trap comes back once in their saved state ({vars[0].id} Disabled, {vars[1].id} Destroyed): {back.Count} of {saved.Count} rebuilt{(lost.Count>0?$"; NOT rebuilt: {string.Join(",",lost)}":"")}");
        int before=rebuilt.Count;
        bool grew=KistaWorld.Live.Grow();
        foreach(var _ in Frames(12))yield return null;
        var night=dir.Placed.Where(t=>t).ToList();
        bool kept=back.All(kv=>night.Count(t=>t.id==kv.Key)==1 && night.First(t=>t.id==kv.Key).State==kv.Value);
        Ok(grew && kept,$"overnight the old variants keep their states and are not rebuilt; {night.Count-before} new traps in the new tiles");
        var rec=TrapLedger.Get(vars[0].id);
        Ok(rec!=null && rec.seed==vars[0].seed && !string.IsNullOrEmpty(rec.tile) && rec.day>=1 && rec.removed!=null && rec.survivors==-1,$"each record keeps tile identity, seed, state, charges, day, time, removed things and survivors (record {rec?.id}: tile {rec?.tile}, seed {rec?.seed}, state {rec?.State}, charges {rec?.charges})");
        var enc=TrapLedger.Encounter("test.ambush",4242);TrapLedger.Remove("test.ambush","bait");TrapLedger.Survivors("test.ambush",2);
        var round=TrapLedger.Capture();TrapLedger.Clear();TrapLedger.Restore(round);
        var ambush=TrapLedger.Get("test.ambush");
        Ok(ambush!=null && ambush.encounterSeed==4242 && ambush.survivors==2 && TrapLedger.Removed("test.ambush","bait"),"an encounter's seed, survivors and spent bait round-trip through the ledger (section 43; for dungeon-ambushes)");
    }

    // ---- 3. Clues as seen from the doorway ------------------------------------------------------------------------------
    static IEnumerator LookRun()
    {
        string dir="C:/Users/Titan/Documents/Dungeon-logs/TrapLook";Directory.CreateDirectory(dir);
        int seed=int.Parse(Arg("-lookSeed","3"));
        var e=Regenerate(seed);while(e.MoveNext())yield return null;
        var w=KistaWorld.Live;var placed=TrapDirector.Live.Placed.Where(t=>t).ToList();
        fpc.enabled=false;
        var cam=new GameObject("Clue camera").AddComponent<Camera>();cam.fieldOfView=60;cam.nearClipPlane=.1f;cam.farClipPlane=80;
        var rt=new RenderTexture(640,400,24);cam.targetTexture=rt;cam.enabled=false;
        int looked=0,seen=0;var rows=new List<string>();
        foreach(var t in placed)
        {
            var clue=ClueRenderers(t);
            if(clue.Count==0)continue;
            var target=clue.Aggregate(clue[0].bounds,(b,r)=>{b.Encapsulate(r.bounds);return b;}).center;
            if(!SightPoint(w,t,target,out var eye)){rows.Add($"{t.id}: no doorway sight line");continue;}
            // The player stands at the sight point (their own light goes with them); the camera is their eye.
            Put(eye-Vector3.up*1.6f-(target-eye).normalized*.6f);
            cam.transform.position=eye;cam.transform.LookAt(target);
            foreach(var _ in Frames(2))yield return null;
            var on=Shot(cam,rt);
            foreach(var r in clue)r.enabled=false;
            var off=Shot(cam,rt);
            foreach(var r in clue)r.enabled=true;
            // Where the clue is in the frame, and how much it changes the light there (Weber contrast).
            double sumOn=0,sumOff=0;int px=0;float peak=0;
            var diff=new Texture2D(on.width,on.height,TextureFormat.RGB24,false);
            for(int y=0;y<on.height;y++)for(int x=0;x<on.width;x++)
            {
                float a=Lum(on.GetPixel(x,y)),b=Lum(off.GetPixel(x,y));
                float d=Mathf.Abs(a-b);
                diff.SetPixel(x,y,new Color(Mathf.Clamp01(d*8),Mathf.Clamp01(a),Mathf.Clamp01(d*8)));
                if(d>.004f){sumOn+=a;sumOff+=b;px++;peak=Mathf.Max(peak,d);}
            }
            float weber=px>0?(float)((sumOn-sumOff)/Math.Max(1e-4,sumOff)):0;
            float dist=Vector3.Distance(eye,target);
            looked++;
            // Visible: enough pixels change, by a step the eye can see (at least 5% of full scale at its strongest).
            bool visible=px>=12 && peak>=.05f && Mathf.Abs(weber)>=.05f;
            if(visible)seen++;
            string name=t.id.Replace('.','_');
            File.WriteAllBytes($"{dir}/{name}_on.png",on.EncodeToPNG());File.WriteAllBytes($"{dir}/{name}_off.png",off.EncodeToPNG());File.WriteAllBytes($"{dir}/{name}_diff.png",diff.EncodeToPNG());
            rows.Add($"{t.id} ({t.Kind}) from {dist:F1} m: {px} px changed, Weber {weber:+0.00;-0.00}, peak dL {peak:F3}, mean L {(px>0?sumOff/px:0):F3} -> {(px>0?sumOn/px:0):F3} {(visible?"VISIBLE":"faint")}");
            Object.Destroy(on);Object.Destroy(off);Object.Destroy(diff);
        }
        Object.Destroy(cam.gameObject);rt.Release();
        fpc.enabled=true;
        foreach(var r in rows)Data("look "+r);
        Ok(looked>0 && seen>=Mathf.CeilToInt(looked*.75f),$"from the doorway sight line at eye height, with the player's own light, the clues change the image measurably on {seen} of {looked} traps (seed {seed}; PNGs in {dir})");
    }
    static float Lum(Color c)=>.2126f*c.r+.7152f*c.g+.0722f*c.b;
    static Texture2D Shot(Camera cam,RenderTexture rt)
    {
        cam.Render();
        var was=RenderTexture.active;RenderTexture.active=rt;
        var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
        RenderTexture.active=was;
        return tex;
    }
    static List<Renderer> ClueRenderers(TrapMechanism t)
    {
        if(t is TrapVariant v)return v.clues.Where(r=>r && r.enabled && r.gameObject.activeInHierarchy).ToList();
        if(t is Tripwire wire)return new[]{wire.wire?wire.wire.GetComponent<Renderer>():null,wire.anchorA?wire.anchorA.GetComponentInChildren<Renderer>():null,wire.anchorB?wire.anchorB.GetComponentInChildren<Renderer>():null}.Where(r=>r).ToList();
        if(t is SpikePit pit)return pit.GetComponentsInChildren<Renderer>().Where(r=>r.name is "Seam" or "Stain" or "Bone" or "Dust").ToList();
        return new List<Renderer>();
    }
    // The doorway the trap is seen from first: the nearest doorway of its tile (or the passage's ends), stepped toward the
    // trap until it is in plain sight, no nearer than 3 m.
    static bool SightPoint(KistaWorld w,TrapMechanism t,Vector3 target,out Vector3 eye)
    {
        eye=default;
        var doors=w.plan.rooms.SelectMany(r=>r.ports).Where(po=>!string.IsNullOrEmpty(po.link)).Select(po=>w.transform.TransformPoint(po.floor)).ToList();
        foreach(var way in w.plan.ways)if(way.steps.Length>1){doors.Add(w.transform.TransformPoint(way.steps[0]));doors.Add(w.transform.TransformPoint(way.steps[^1]));}
        foreach(var d in doors.OrderBy(d=>(d-target).sqrMagnitude).Take(6))
        {
            if((d-target).magnitude>24)break;
            for(float u=0;u<=.7f;u+=.1f)
            {
                var at=Vector3.Lerp(d,new Vector3(target.x,d.y,target.z),u);
                if(Vector3.ProjectOnPlane(target-at,Vector3.up).magnitude<3)break;
                if(!TrapAnchors.Support(at+Vector3.up*.5f,out float fy,.8f,1.5f))continue;
                var e=new Vector3(at.x,fy+1.6f,at.z);
                if(TrapAnchors.Sight(e,target)){eye=e;return true;}
            }
        }
        return false;
    }
}
