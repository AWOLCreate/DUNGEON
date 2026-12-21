using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Sections 33-37, 49 and 50 (dungeon-ecology). Play Mode trials on real gameplay events, run in batch mode:
//   -executeMethod EcologyCheck.Lab     CombatLab: senses table, the corpse rule row by row, scent tracking, bounded conflict, tiers
//   -executeMethod EcologyCheck.World   DungeonScene (-ecoSeed N, default 11): roaming between rooms on the mesh, an unattended
//                                       mixed-faction simulation, population over time, the replenishment experiment off and on, the night
//   -executeMethod EcologyCheck.Asset   writes Assets/Resources/Ecology/EcologyTuning.asset with the starting values (once)
// Each prints "ECO PASS/FAIL ..." lines and "ECO results N checks, M failures".
[InitializeOnLoad]
public static partial class EcologyCheck
{
    const string Key="Dungeon.EcologyCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static float started;
    static EcologyCheck()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="")return;
        EditorApplication.update+=Tick;
        // The generated dungeon's first population depends on the save's novice grace (every other den empty on a new character's first day).
        // The world trials take the full population whatever the test copy's save says, so their counts are the same every run.
        MonsterBrain.TrapWary=Arg("-ecoWary","on")!="off";
        // -ecoGrace forced gives the thinned first-day dungeon of a new character instead (every other den empty).
        if(mode!="lab" && mode!="more"){if(Arg("-ecoGrace","off")=="forced")NoviceGrace.Forced=true;else{NoviceGrace.Enabled=false;NoviceGrace.EarlyRamp=false;}}
    }
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log("ECO "+(pass?"PASS ":"FAIL ")+what);}
    static void Data(string what)=>Debug.Log("ECO data "+what);
    const string Dungeon="Assets/Scenes/DungeonScene.unity";
    public static void Lab()=>Begin("lab",CombatLabBuild.Scene);
    public static void World()=>Begin("world",Dungeon);
    public static void More()=>Begin("more",CombatLabBuild.Scene);
    public static void Paths()=>Begin("paths",Dungeon);
    public static void Days()=>Begin("days",Dungeon);
    public static void Perf()=>Begin("perf",Dungeon);
    public static void Spawn()=>Begin("spawn",Dungeon);
    public static void TrapRoute()=>Begin("traproute",Dungeon);
    public static void Vacancy()=>Begin("vacancy",Dungeon);
    public static void Save()=>Begin("save",Dungeon);
    public static void Sites()=>Begin("sites",Dungeon);
    public static void Asset()
    {
        const string path="Assets/Resources/Ecology/EcologyTuning.asset";
        if(!AssetDatabase.IsValidFolder("Assets/Resources/Ecology"))AssetDatabase.CreateFolder("Assets/Resources","Ecology");
        if(!AssetDatabase.LoadAssetAtPath<EcologyTuning>(path))
        {
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<EcologyTuning>(),path);
            AssetDatabase.SaveAssets();
        }
        var made=AssetDatabase.LoadAssetAtPath<EcologyTuning>(path);
        Ok(made && made.senses.Length>=6 && !made.replenish.enabled,$"tuning asset at {path}: {made.senses.Length} species rows, replenishment {(made.replenish.enabled?"ON":"off")}");
        Debug.Log($"ECO results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static void Begin(string mode,string scene)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetString(Key,mode);
        SessionState.SetInt("Kista.Seed",int.Parse(Arg("-ecoSeed","11")));
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene(scene);
        EditorApplication.update-=Tick;EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        try
        {
            if(started==0)started=Time.realtimeSinceStartup;
            if(Time.realtimeSinceStartup-started>2100)throw new TimeoutException("EcologyCheck "+mode+" ran out of time");
            job??=mode=="brute"?BruteRun():mode=="alloc"?AllocRun():mode=="retired"?RetiredRun():mode=="fixquit"?FixQuitRun():mode=="fixresume"?FixResumeRun():mode=="lab"?LabRun():mode=="world"?WorldRun():mode=="more"?MoreRun():mode=="paths"?PathsRun():mode=="days"?DaysRun():mode=="perf"?PerfRun():mode=="spawn"?SpawnRun():mode=="traproute"?TrapRouteRun():mode=="vacancy"?VacancyRun():mode=="kinds"?KindsRun():mode=="save"?SaveRun():mode=="quit"?QuitRun():mode=="resume"?ResumeRun():mode=="sites"?SitesRun():mode=="profile"?ProfileRun():null;
            if(job!=null && job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Time.captureFramerate=0;
        Debug.Log($"ECO results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static PlayerAttack p;static CombatController c;static Inventory bag;static Health hp;
    static IEnumerable<object> FindPlayer(bool dungeon)
    {
        for(int i=0;i<1800 && (!(p=DungeonParty.Local<PlayerAttack>()??Object.FindAnyObjectByType<PlayerAttack>()) || dungeon && !KistaWorld.Live);i++)yield return null;
        foreach(var _ in Wait(2))yield return null;
        p=DungeonParty.Local<PlayerAttack>()??Object.FindAnyObjectByType<PlayerAttack>();
        c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();
    }
    static void Put(Vector3 feet,float yaw=0)
    {
        var cc=p.GetComponent<CharacterController>();bool was=cc.enabled;cc.enabled=false;
        p.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,yaw,0));cc.enabled=was;Physics.SyncTransforms();
    }
    static float Flat(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
    static MonsterBrain Spawn(string tribe,Vector3 at,float yaw=180)=>Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/"+tribe).prefab,at,Quaternion.Euler(0,yaw,0)).GetComponent<MonsterBrain>();
    static CombatImpact Blow(Transform by,MonsterBrain m,int amount)=>new(by,m.Center,"Test","Box",amount,0,0);
    static void Clear()
    {
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsInactive.Include))Object.Destroy(m.gameObject);
        ScentLedger.Clear();
    }
    static int Loot()=>Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Length;
    // The player walks (no teleport: a few centimetres a frame), bleeding or not.
    static IEnumerable<object> Walk(Vector3 to,float speed)
    {
        while(Flat(p.transform.position,to)>.05f)
        {
            var cc=p.GetComponent<CharacterController>();bool was=cc.enabled;cc.enabled=false;
            var next=Vector3.MoveTowards(p.transform.position,new Vector3(to.x,p.transform.position.y,to.z),speed*Time.deltaTime);
            p.transform.SetPositionAndRotation(next,Quaternion.LookRotation(Vector3.ProjectOnPlane(to-next,Vector3.up).sqrMagnitude>.001f?Vector3.ProjectOnPlane(to-next,Vector3.up):p.transform.forward));cc.enabled=was;
            yield return null;
        }
    }
    // Carve through the real interaction: stand beside the body and hold until it is done. Returns items laid.
    static bool carveBegan;static int carveGot;
    static string carveNote="";
    static IEnumerable<object> Carve(MonsterBrain m,float y)
    {
        carveBegan=false;carveGot=0;
        var body=m?m.GetComponent<Carvable>():null;
        if(!body)yield break;
        var to=m.transform.position-m.transform.forward*1.1f;to.y=y;
        var face=m.transform.position-to;face.y=0;
        Put(to,Quaternion.LookRotation(face).eulerAngles.y);
        foreach(var _ in Wait(.4f))yield return null;
        int loot=Loot();
        carveBegan=body.Begin(p);
        float peak=0;var stood=p.transform.position;float moved=0;int refusedWas=KillCredit.Refused,healthWas=hp.CurrentHealth;
        if(carveBegan)foreach(var _ in Wait(m.data.carveSeconds+1.2f)){if(body){peak=Mathf.Max(peak,body.Progress);}moved=Mathf.Max(moved,(p.transform.position-stood).magnitude);yield return null;}
        carveNote=$"carve reached {peak:0.00}, player moved {moved:0.00} m and lost {healthWas-hp.CurrentHealth} health, body {(body?"still there":"gone")}, refusals {KillCredit.Refused-refusedWas}, attack on {p.isActiveAndEnabled}, menu {p.GetComponent<CombatController>().MenuOpen}, may interact {p.GetComponent<CombatController>().CanInteract}, body script on {(body && body.isActiveAndEnabled)}, time scale {Time.timeScale}, players {Object.FindObjectsByType<PlayerAttack>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length}, takes {m.data.carveSeconds} s, cycle {(RunManager.Instance?RunManager.Instance.cycleNumber:-1)}";
        foreach(var _ in Wait(.4f))yield return null;
        carveGot=Loot()-loot;
    }

    static IEnumerator<object> LabRun()
    {
        foreach(var _ in FindPlayer(false))yield return null;
        Time.captureFramerate=30;
        hp.ConfigureState(9000,9000,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        yield return null;
        var arena=new Vector3(0,.12f,-16);
        var eco=EcologyTuning.Live;

        // =========================================================================================== Section 34: the table
        var hound=eco.Of(Tribe.Hound);var scavRow=eco.Of(Tribe.Scavenger);var bruteRow=eco.Of(Tribe.Brute);var blind=eco.Of(Tribe.Burrower);
        var spider=eco.Of(Tribe.Deepcrawler);var guard=eco.Of(Tribe.Sentinel);
        var defs=new Dictionary<Tribe,MonsterDefinition>();
        foreach(var path in new[]{"Hunt/Hound","Hunt/Scavenger","Hunt/Brute","World/Hollowdeep/Creatures/Burrower","World/Hollowdeep/Creatures/Crystalback","World/Hollowdeep/Creatures/Deepcrawler","World/Hollowdeep/Creatures/Sentinel","World/Hollowdeep/Creatures/Colossus","Mimic/Mimic","Hunt/Skeleton","Hunt/Spider","Hunt/Knight","Hunt/Bat"})
            if(Resources.Load<MonsterDefinition>(path) is MonsterDefinition found)defs[found.tribe]=found;
        Data("SENSES "+string.Join(" | ",eco.senses.Select(r=>$"{r.tribe}: sight {(defs.TryGetValue(r.tribe,out var d)?d.sight*r.sight:0):0.#} m, hearing {(d?d.hearing*r.hearing:0):0.##}, tremor {(d?d.groundSense:0):0.#}, smell {r.smell:0.#} m{(r.tracks?" tracks":"")}, memory {(d?d.memory:0):0.#} s, search {r.searchSeconds:0.#} s, confidence -{r.confidenceLoss:0.##}/s, roam {r.roamRooms} rooms, pursuit x{r.pursuit:0.#}")));
        Ok(eco.name!="EcologyTuning (defaults)",$"the tuning is an asset the Inspector can change (Resources/{EcologyTuning.Path}: '{eco.name}')");
        Ok(hound.smell>=12 && hound.tracks && hound.packSearch && defs[Tribe.Hound].hearing>=1.5f && hound.Interest(StimulusClass.Blood)>1,
            $"Hollow Hound: strong smell ({hound.smell} m, tracks, pack search) and hearing ({defs[Tribe.Hound].hearing})");
        var skRow=eco.Of(Tribe.Skeleton);var spRow=eco.Of(Tribe.Spider);var knRow=eco.Of(Tribe.Knight);
        Ok(defs.ContainsKey(Tribe.Skeleton) && skRow.tribe==Tribe.Skeleton && skRow.smell==0 && !skRow.tracks && skRow.Interest(StimulusClass.Blood)==0 && defs[Tribe.Skeleton].sight>0 && defs[Tribe.Skeleton].hearing>0 && defs[Tribe.Skeleton].groundSense==0,
            $"Crypt Skeleton: basic sight {(defs.ContainsKey(Tribe.Skeleton)?defs[Tribe.Skeleton].sight:0)} m and hearing {(defs.ContainsKey(Tribe.Skeleton)?defs[Tribe.Skeleton].hearing:0)}, no scent at all (smell {skRow.smell} m, blood interest {skRow.Interest(StimulusClass.Blood)})");
        Ok(scavRow.smell>0 && scavRow.smell<hound.smell*.5f && !scavRow.tracks && defs[Tribe.Scavenger].sight>=15 && scavRow.seekAllies>0,
            $"Scavenger: good vision ({defs[Tribe.Scavenger].sight} m), hearing {defs[Tribe.Scavenger].hearing}, limited direct tracking (smell {scavRow.smell} m, does not follow a trail), seeks allies within {scavRow.seekAllies} m");
        Ok(defs.ContainsKey(Tribe.Spider) && spRow.tribe==Tribe.Spider && defs[Tribe.Spider].groundSense>=2 && spRow.smell==0 && defs[Tribe.Spider].prefab.GetComponent<GroundSense>() && defs.ContainsKey(Tribe.Deepcrawler) && defs[Tribe.Deepcrawler].groundSense>0 && spider.smell==0,
            $"Vault Spider: movement and vibration (tremor sense {(defs.ContainsKey(Tribe.Spider)?defs[Tribe.Spider].groundSense:0)}: a clear tread is a quarry, unseen), no scent; the Deepcrawler feels the rock too ({(defs.ContainsKey(Tribe.Deepcrawler)?defs[Tribe.Deepcrawler].groundSense:0)})");
        Ok(defs.ContainsKey(Tribe.Knight) && knRow.tribe==Tribe.Knight && knRow.roamRooms==0 && defs[Tribe.Knight].territory>0 && defs[Tribe.Knight].prefab.GetComponent<GraveKnight>() && guard.roamRooms==0 && bruteRow.roamRooms==0,
            $"Grave Knight (the undead knight): guarded territory {(defs.ContainsKey(Tribe.Knight)?defs[Tribe.Knight].territory:0)} m, a fixed round, no roaming, pursuit x{knRow.pursuit}; the Sentinel and the Brute keep their ground as well");
        Ok(defs.ContainsKey(Tribe.Burrower) && blind.smell>=8 && blind.tracks && defs[Tribe.Burrower].sight<=2.5f && defs[Tribe.Burrower].groundSense>=2,
            $"Blind predator (the Burrower): sight {(defs.ContainsKey(Tribe.Burrower)?defs[Tribe.Burrower].sight:0)} m (touch only), scent {blind.smell} m, tremor {(defs.ContainsKey(Tribe.Burrower)?defs[Tribe.Burrower].groundSense:0)}");
        Ok(Enum.GetNames(typeof(StimulusClass)).Length==8 && EcologyTuning.ClassOf(NoiseKind.Mechanism)==StimulusClass.Traps && EcologyTuning.ClassOf(NoiseKind.Drop)==StimulusClass.Equipment &&
            EcologyTuning.ClassOf(NoiseKind.Magic)==StimulusClass.Magic && EcologyTuning.ClassOf(NoiseKind.Landing)==StimulusClass.Impact && EcologyTuning.ClassOf(NoiseKind.Sprint)==StimulusClass.Footsteps,
            "one stimulus vocabulary: blood (scent records), footsteps, combat, equipment, magic, traps, impacts and voices, each with a per-species interest");
        var rel=Enum.GetNames(typeof(Relation));
        Ok(new[]{"Allied","Neutral","Territorial","Hostile","Predator","Fearful","Opportunistic"}.All(rel.Contains) && (int)Relation.Prey==5,
            "the seven relations exist (allied, neutral, territorial, hostile, predator, fearful, opportunistic); old serialized values keep their numbers");
        var rp=eco.replenish;
        Ok(!rp.enabled,"the replenishment experiment is OFF by default");
        Ok(rp.evaluateEvery>=60 && rp.evaluateEvery<=90 && rp.regionCooldown>=480 && rp.regionCooldown<=720 && rp.groupMin==1 && rp.groupMax==3 && rp.playerDistance>=30 && rp.playerDistance<=45 &&
            rp.clearedProtection>=300 && rp.dayBudget>=.2f && rp.dayBudget<=.3f && rp.livingCap>=1 && rp.livingCap<=1.1f && rp.Target(1)==1 && rp.Target(2)==1.1f && rp.Target(3)==1.2f && rp.Target(4)==1.3f && rp.Target(9)==1.3f,
            $"its eight starting values are the spec's: every {rp.evaluateEvery} s, cooldown {rp.regionCooldown/60:0} min, group {rp.groupMin}-{rp.groupMax}, {rp.playerDistance} m from players, cleared {rp.clearedProtection/60:0} min, day budget {rp.dayBudget:P0}, cap {rp.livingCap:P0}, nights 100/110/120/130%");

        // ================================================================================== Section 37: the corpse rule
        SenseTuning.Live.hearing=false;
        Put(arena,0);
        var keep=KinTuning.Live.enabled;KinTuning.Live.enabled=false;   // the rows are dealt blow by blow; no fights of their own
        var den=arena+Vector3.forward*9;
        MonsterBrain scav=null,brute=null;
        IEnumerable<object> Pair()
        {
            Clear();yield return null;
            Put(arena,0);
            brute=Spawn("Brute",den+Vector3.right*40);       // the killer stands well away: only its name is on the blow
            scav=Spawn("Scavenger",den,0);
            yield return null;yield return null;
            scav.Life.ConfigureState(60,60,false);
            // Neither wanders off or picks a fight while the row is set up.
            scav.enabled=false;brute.enabled=false;
        }
        IEnumerable<object> Dead(){scav.enabled=true;foreach(var _ in Wait(3.4f))yield return null;}
        string Row(string label){var r=KillCredit.Of(scav.Life);var b=scav.GetComponent<Carvable>();return $"{label}: player damage {(r?r.playerDamage:0)}, other {(r?r.otherDamage:0)}, life {(r?r.life:1)}, ready {b.Ready}, entitled {b.Entitled}";}

        // Row 1: the player deals the lethal blow.
        foreach(var _ in Pair())yield return null;
        scav.Life.ReceiveHit(Blow(p.transform,scav,999));
        foreach(var _ in Dead())yield return null;
        string row1=Row("player deals lethal damage");
        foreach(var _ in Carve(scav,arena.y))yield return null;
        Ok(carveBegan && carveGot>0,$"{row1}: eligible, carved for {carveGot} items");

        // Row 2: the player damages it, another monster kills it. Then the carve is tried again and again.
        foreach(var _ in Pair())yield return null;
        scav.Life.ReceiveHit(Blow(p.transform,scav,3));
        scav.Life.ReceiveHit(Blow(brute.transform,scav,999));
        foreach(var _ in Dead())yield return null;
        var body2=scav.GetComponent<Carvable>();var right2=KillCredit.Of(scav.Life);
        string row2=Row("player hits it for 3, a Brute kills it");
        bool right2Ok=right2 && right2.playerDamage==3 && !right2.playerKill;
        bool first=false,second=false;
        {
            var to=scav.transform.position-scav.transform.forward*1.1f;to.y=arena.y;
            Put(to,Quaternion.LookRotation(Vector3.ProjectOnPlane(scav.transform.position-to,Vector3.up)).eulerAngles.y);
            foreach(var _ in Wait(.4f))yield return null;
            int loot=Loot();
            first=body2.Begin(p);second=body2.Begin(p);      // two requests at once: one carve
            foreach(var _ in Wait(scav.data.carveSeconds+1.2f))yield return null;
            foreach(var _ in Wait(.4f))yield return null;
            carveGot=Loot()-loot;
        }
        bool again=scav && scav.GetComponent<Carvable>().Begin(p);
        Ok(right2Ok && first && carveGot>0,$"{row2}: eligible, carved for {carveGot} items");
        Ok(!second && !again,$"a second request during the carve is refused ({second}) and so is one after it ({again}): exactly one harvest");

        // Row 3: the player damages it, the environment kills it.
        foreach(var _ in Pair())yield return null;
        scav.Life.ReceiveHit(Blow(p.transform,scav,1));
        scav.Life.TakeDamage(999);
        foreach(var _ in Dead())yield return null;
        string row3=Row("player hits it for 1, the environment kills it");
        foreach(var _ in Carve(scav,arena.y))yield return null;
        Ok(carveBegan && carveGot>0,$"{row3}: eligible, carved for {carveGot} items");

        // Row 4: something the player owns does the damage: a summon, a projectile, a wound that keeps ticking.
        foreach(var _ in Pair())yield return null;
        var ally=new GameObject("Test summon");PlayerOwned.Mark(ally,p.transform);
        scav.Life.ReceiveHit(Blow(ally.transform,scav,4));
        int bySummon=KillCredit.PlayerDamage(scav.Life);
        var shot=new GameObject("Test projectile");shot.transform.SetParent(p.transform,false);
        scav.Life.ReceiveHit(Blow(shot.transform,scav,2));
        int byShot=KillCredit.PlayerDamage(scav.Life)-bySummon;
        Ok(bySummon==4 && byShot==2,$"a player-owned summon ({bySummon}) and a player's projectile ({byShot}) are the player's damage");
        Object.Destroy(ally);Object.Destroy(shot);
        foreach(var _ in Pair())yield return null;
        bool statusWas=StatusTuning.Live.enabled;StatusTuning.Live.enabled=true;
        StatusBearer.Owner=p.transform;
        bool burning;try{burning=StatusBearer.Apply(scav,StatusKind.Burning);}finally{StatusBearer.Owner=null;}
        scav.enabled=true;
        int whole=scav.Life.CurrentHealth;
        for(float until=Time.time+6;Time.time<until && scav.Life.CurrentHealth==whole;)yield return null;
        int byTick=KillCredit.PlayerDamage(scav.Life);
        scav.Life.ReceiveHit(Blow(brute.transform,scav,999));
        foreach(var _ in Dead())yield return null;
        Ok(burning && byTick>0 && scav.GetComponent<Carvable>().CanCarve,$"{Row("only a player's burn ticked on it, a Brute killed it")}: the tick is the player's damage ({byTick}), eligible");
        // The same burn with nobody's name on it (a fire nobody lit) earns nothing.
        foreach(var _ in Pair())yield return null;
        StatusBearer.Apply(scav,StatusKind.Burning);
        scav.enabled=true;whole=scav.Life.CurrentHealth;
        for(float until=Time.time+6;Time.time<until && scav.Life.CurrentHealth==whole;)yield return null;
        int lostToFire=whole-scav.Life.CurrentHealth;
        scav.Life.ReceiveHit(Blow(brute.transform,scav,999));
        foreach(var _ in Dead())yield return null;
        Ok(lostToFire>0 && !scav.GetComponent<Carvable>().CanCarve,$"{Row("an unowned fire burned it, a Brute killed it")}: ineligible");
        StatusTuning.Live.enabled=statusWas;

        // Row 5: monsters kill an untouched monster. Standing near, being its quarry, a blow for nothing: none of it counts.
        foreach(var _ in Pair())yield return null;
        Put(scav.transform.position+scav.transform.forward*2.5f,180);                   // proximity, and it has seen the player
        scav.enabled=true;foreach(var _ in Wait(.6f))yield return null;
        bool aggro=scav.Target==hp;
        scav.Life.ReceiveHit(Blow(p.transform,scav,0));                               // a miss: no damage
        scav.Life.Invulnerable=true;scav.Life.ReceiveHit(Blow(p.transform,scav,50));scav.Life.Invulnerable=false;   // a blow that takes nothing
        int nothing=KillCredit.PlayerDamage(scav.Life);
        scav.Life.ReceiveHit(Blow(brute.transform,scav,999));
        foreach(var _ in Dead())yield return null;
        int refusedBefore=KillCredit.Refused;
        foreach(var _ in Carve(scav,arena.y))yield return null;
        var b5=scav.GetComponent<Carvable>();
        Ok(nothing==0 && b5.Ready && !b5.CanCarve && !carveBegan && carveGot==0 && KillCredit.Refused>refusedBefore,
            $"{Row($"untouched (aggro {aggro}, a miss and a blow for nothing), a Brute kills it")}: the body lies there, the carve is refused at the interaction, {carveGot} items");
        // The reward gate on its own: a carve already under way on a body whose right is gone lays nothing.
        foreach(var _ in Pair())yield return null;
        scav.Life.ReceiveHit(Blow(p.transform,scav,5));scav.Life.ReceiveHit(Blow(brute.transform,scav,999));
        foreach(var _ in Dead())yield return null;
        {
            var body=scav.GetComponent<Carvable>();
            var to=scav.transform.position-scav.transform.forward*1.1f;to.y=arena.y;
            Put(to,Quaternion.LookRotation(Vector3.ProjectOnPlane(scav.transform.position-to,Vector3.up)).eulerAngles.y);
            foreach(var _ in Wait(.4f))yield return null;
            int loot=Loot();refusedBefore=KillCredit.Refused;
            bool began=body.Begin(p);
            KillCredit.Of(scav.Life).playerDamage=0;      // the record is withdrawn while the knife is in
            foreach(var _ in Wait(scav.data.carveSeconds+1))yield return null;
            Ok(began && Loot()==loot && KillCredit.Refused>refusedBefore && scav,$"the reward source asks again at the grant: a carve begun on a body whose right is withdrawn lays {Loot()-loot} items");
        }

        // Row 6: an untouched monster dies in a trap, lured there or not.
        foreach(var _ in Pair())yield return null;
        Put(scav.transform.position+scav.transform.forward*4,180);
        scav.enabled=true;foreach(var _ in Wait(.6f))yield return null;                 // lured: it is after the player
        bool lured=scav.Target==hp;

        // The pit's own damage call (DungeonTrap: health.TakeDamage, no dealer), made inside a player's blow on something else
        // to show the trap scope cannot borrow the player's name.
        using(KillCredit.By(p.transform))using(KillCredit.Environment())scav.Life.TakeDamage(Mathf.Max(scav.Life.CurrentHealth,1));

        foreach(var _ in Dead())yield return null;
        foreach(var _ in Carve(scav,arena.y))yield return null;
        Ok(scav.Life.IsDead && !carveBegan && carveGot==0,$"{Row($"untouched, lured ({lured}) into a trap")}: ineligible, {carveGot} items");
        // The same through the trap system's own blow (TrapDamage.Deal: source the trap, kind "trap"), struck while a player's blow is in scope.
        var wire=Tripwire.Make(null,"eco-wire","eco",den+Vector3.left*6,den+Vector3.left*4,arena.y+3,Tripwire.Payload.Deadfall,false,7);
        foreach(var _ in Pair())yield return null;
        int trapDealt;using(KillCredit.By(p.transform))trapDealt=TrapDamage.Deal(scav.Life,999,wire,scav.Center);
        bool trapKnown=TrapDamage.Last(scav.Life,out var trapHit);
        foreach(var _ in Dead())yield return null;
        string rowTrap=Row("untouched, killed by a deadfall (TrapDamage.Deal)");
        foreach(var _ in Carve(scav,arena.y))yield return null;
        Ok(trapDealt>0 && trapKnown && trapHit.killed && !TrapDamage.PlayerCredit(trapHit) && !carveBegan && carveGot==0,$"{rowTrap}: the trap system and the reward source agree, ineligible, {carveGot} items");
        foreach(var _ in Pair())yield return null;
        scav.Life.ReceiveHit(Blow(p.transform,scav,2));
        TrapDamage.Deal(scav.Life,999,wire,scav.Center);
        foreach(var _ in Dead())yield return null;
        string rowTrap2=Row("player hits it for 2, a deadfall kills it");
        foreach(var _ in Carve(scav,arena.y))yield return null;
        Ok(carveBegan && carveGot>0,$"{rowTrap2}: eligible by the player's own damage, carved for {carveGot} items");
        Object.Destroy(wire.gameObject);

        // Healing in the same life keeps the right; a new life clears it.
        foreach(var _ in Pair())yield return null;
        scav.Life.ReceiveHit(Blow(p.transform,scav,7));
        scav.Life.RestoreHealth(999);scav.Life.RestoreFullHealth();
        bool full=scav.Life.CurrentHealth==scav.Life.maxHealth;
        var healed=KillCredit.Of(scav.Life);
        Ok(full && healed.playerDamage==7 && healed.life==1,$"hurt by the player for 7 then healed to full ({scav.Life.CurrentHealth}/{scav.Life.maxHealth}) in the same life: the record stands (player damage {healed.playerDamage}, life {healed.life})");
        scav.Life.ReceiveHit(Blow(brute.transform,scav,999));
        yield return null;
        bool stillYes=KillCredit.Eligible(scav.Life);
        int cleared=KillCredit.Cleared;
        scav.Life.Revive(1);                                                          // a genuine new life
        yield return null;
        var reborn=KillCredit.Of(scav.Life);
        Ok(stillYes && reborn.life==2 && reborn.playerDamage==0 && !reborn.Eligible && KillCredit.Cleared==cleared+1,
            $"killed by a Brute it was eligible ({stillYes}); risen again, the record is cleared (life {reborn.life}, player damage {reborn.playerDamage})");
        scav.Life.ReceiveHit(Blow(brute.transform,scav,999));
        foreach(var _ in Dead())yield return null;
        Ok(scav.Life.IsDead && !scav.GetComponent<Carvable>().Entitled,$"{Row("its second life ended by a Brute, untouched by the player")}: ineligible");
        // A pooled body switched back on.
        foreach(var _ in Pair())yield return null;
        scav.Life.ReceiveHit(Blow(p.transform,scav,999));
        yield return null;
        scav.gameObject.SetActive(false);scav.Life.ConfigureState(60,60,false);scav.gameObject.SetActive(true);
        yield return null;
        var pooled=KillCredit.Of(scav.Life);
        Ok(pooled && pooled.life==2 && !pooled.Eligible,$"a pooled body reused after death starts clean (life {pooled.life}, player damage {pooled.playerDamage})");

        // ============================================================================ Section 49: tiers keep everything
        foreach(var _ in Pair())yield return null;
        Put(arena,0);
        scav.enabled=true;
        AbilityCaster.Veil(arena,400,600);
        var hand=new GameObject("Test summon");PlayerOwned.Mark(hand,p.transform);
        scav.Life.ReceiveHit(Blow(hand.transform,scav,11));
        foreach(var _ in Wait(EcologyTuning.Live.tiers.linger+1))yield return null;
        var rec=PopulationLedger.Record(scav);
        int actorsBefore=PopulationLedger.Actors.Count,bodies=MonsterBrain.Living.Count,health=scav.Life.CurrentHealth,id=rec.id;
        var tiers=new List<string>();float jump=0;
        foreach(float far in new[]{10f,60f,140f,60f,10f})
        {
            // The creature is carried to the distance by the trial (there is one floor here); what is checked is what the
            // tier change itself does to it afterwards.
            scav.enabled=false;scav.transform.position=arena+Vector3.forward*far;
            var at=scav.transform.position;
            scav.enabled=true;
            foreach(var _ in Wait(1.6f))yield return null;
            jump=Mathf.Max(jump,Flat(scav.transform.position,at));
            tiers.Add($"{far:0} m {scav.Tier}");
        }
        PopulationLedger.Census(true);
        bool order=tiers[0].EndsWith("Full") && tiers[1].EndsWith("Reduced") && tiers[2].EndsWith("Simple") && tiers[3].EndsWith("Reduced") && tiers[4].EndsWith("Full");
        Ok(order,$"fidelity follows the nearest player, not the camera: {string.Join(", ",tiers)}");
        Ok(scav.Life.CurrentHealth==health && KillCredit.PlayerDamage(scav.Life)==11 && rec.playerDamage==11 && rec.id==id && PopulationLedger.Actors.Count==actorsBefore && MonsterBrain.Living.Count==bodies && jump<4,
            $"through five tier changes: health {health}->{scav.Life.CurrentHealth} (no healing), player damage {rec.playerDamage} kept on body and record, one record (id {rec.id}), {MonsterBrain.Living.Count} bodies (no duplicate), moved {jump:0.0} m on its own feet (no teleport)");
        scav.enabled=false;scav.transform.position=arena+Vector3.forward*140;scav.enabled=true;
        foreach(var _ in Wait(1.6f))yield return null;
        var was=scav.Tier;
        scav.Life.TakeDamage(1);
        foreach(var _ in Wait(.6f))yield return null;
        Ok(was==SimTier.Simple && scav.Tier==SimTier.Full,$"a blow far from every player puts it back to full simulation at once ({was} -> {scav.Tier})");
        KinTuning.Live.enabled=keep;

        foreach(var _ in ScentTrials(arena))yield return null;
        foreach(var _ in ConflictTrials(arena))yield return null;
        Clear();
    }
}
