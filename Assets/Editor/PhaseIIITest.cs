using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Linq;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static partial class PhaseIIITest
{
    const string Key="Hunt.batch";
    static IEnumerator job;
    static int frame=-1,count,errors;
    static PlayerAttack p;
    static Health hp;
    static CombatController c;
    static Inventory bag;
    static MonsterBrain mob;
    static PhaseIIITest(){EditorApplication.update+=Tick;}
    static void Begin(string mode,string scene)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        Directory.CreateDirectory("Logs/Combat/Hunt");
        EditorSceneManager.OpenScene(scene);
        SessionState.SetString(Key,mode);
        EditorApplication.EnterPlaymode();
    }
    public static void Proof()=>Begin("proof",CombatLabBuild.Scene);
    public static void Rush()=>Begin("rush",CombatLabBuild.Scene);
    public static void Reserves()=>Begin("reserves",CombatLabBuild.Scene);
    public static void Movie()
    {
        Directory.CreateDirectory("Logs/Combat/Hunt/Frames");
        Begin("movie",PhaseIIIBuild.Court);
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.55f)return;
        try
        {
            Time.captureFramerate=30;
            if(Time.time>(mode=="unbound" || mode=="sovereign" || mode=="kinglook"?420:mode=="novice"?14000:mode=="enemies" || mode=="enemyreach"?600:95))throw new TimeoutException();
            RecordFrame();
            job??=Suite(mode);
            if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        SessionState.SetString(Key,"");
        Debug.Log($"III results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static void Check(bool ok,string what)
    {
        count++;
        if(!ok)errors++;
        Debug.Log("III "+(ok?"PASS ":"FAIL ")+what);
    }
    static void Snap(string key,float height=1.25f)
    {
        var center=(p.transform.position+mob.transform.position)*.5f+Vector3.up*(height*.67f);
        CombatLabCheck.Capture(p.playerCamera,"Hunt/"+key,center,112,height);
    }
    static IEnumerator Suite(string mode)
    {
        p=Object.FindAnyObjectByType<PlayerAttack>();c=p.GetComponent<CombatController>();
        hp=p.GetComponent<Health>();bag=p.GetComponent<Inventory>();
        bool movie=mode=="movie";
        int captured=0;
        if(mode.StartsWith("meet") || mode=="wear"){var run=mode=="wear"?WearRun():MeetRun(mode.EndsWith("blade"));while(run.MoveNext())yield return run.Current;yield break;}
        if(mode.StartsWith("ix")){var run=IXRun(mode);while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="enemyreach"){var run=EnemyReachRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="enemies"){var run=EnemiesRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="scaling"){var run=ScalingRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="catalog"){var run=CatalogRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="armory"){var run=ArmoryRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="persist"){var run=PersistRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="rage"){var run=RageSteps();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="novice"){var run=NoviceRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="punish"){var run=PunishRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="hound"){var run=HoundRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="director"){var run=DirectorRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="scavenge"){var run=ScavengeRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="temper"){var run=TemperRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="lights"){var run=LightsRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode.StartsWith("reach")){var run=ReachRun(mode=="reachblade");while(run.MoveNext())yield return run.Current;yield break;}
        if(mode.StartsWith("kit")){var run=KitRun(mode=="kitblade");while(run.MoveNext())yield return run.Current;yield break;}
        if(mode=="senses"){var run=SensesRun();while(run.MoveNext())yield return run.Current;yield break;}
        if(mode.StartsWith("finish")){var run=FinishRun(mode.EndsWith("blade"));while(run.MoveNext())yield return run.Current;yield break;}
        if(mode.StartsWith("clash")){var run=ClashRun(mode.EndsWith("blade"));while(run.MoveNext())yield return run.Current;yield break;}
        if(mode.StartsWith("evasion") || mode.StartsWith("commit"))
        {
            var run=mode.StartsWith("evasion")?EvasionRun(mode.EndsWith("blade")):CommitRun(mode.EndsWith("blade"));
            while(run.MoveNext())yield return run.Current;
            yield break;
        }
        if(mode=="reserves" || mode=="rush" || mode.StartsWith("context"))
        {
            var test=mode=="rush"?RushChecks():mode=="context"?ContextRun(false):mode=="contextblade"?ContextRun(true):ResourceChecks();
            while(test.MoveNext())yield return test.Current;
            yield break;
        }
        if(mode!="proof" && !movie)
        {
            var other=mode=="strata"?StrataRun():mode=="kista" || mode=="kinglook" || mode=="sovereign" || mode=="unbound"?KistaRun():mode=="expedition"?ExpeditionRun():mode=="sound"?SoundRun():mode=="angles"?AngleRun():mode=="elevation"?ElevationRun():mode=="dungeon"?Production():mode=="rules"?Rules():mode=="strikes"?Strikes():Trials();
            while(other.MoveNext())yield return other.Current;
            yield break;
        }
        var motor=p.GetComponent<CharacterController>();
        motor.enabled=false;
        if(movie)
        {
            foreach(var actor in Pack())actor.gameObject.SetActive(false);
            foreach(var nest in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))nest.enabled=false;
        }
        p.transform.SetPositionAndRotation(new Vector3(0,.14f,movie?-5:-10),Quaternion.identity);
        motor.enabled=true;
        var weapon=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).First(h=>h.definition && h.definition.weapon==WeaponClass.Sword);
        Check(bag.Collect(weapon),"pickup");
        UnityEngine.Random.InitState(476);
        mob=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,new Vector3(0,0,movie?-1:-6),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        void Film()
        {
            if(!movie)return;
            CombatLabCheck.Capture(p.playerCamera,"Hunt/Frames/"+(captured++).ToString("D4"),new Vector3(0,1.06f,-3.97f),109,1.24f);
        }
        yield return null;
        Check(mob.Life.CurrentHealth==60,"HP");
        int deflect=0;
        bool jab=false,equip=false;
        string state="";
        float end=Time.time+21;
        while(!mob.Life.IsDead && Time.time<end)
        {
            Film();
            var delta=mob.transform.position-p.transform.position;
            float distance=delta.magnitude;
            if(state!=mob.State.ToString())
            {
                state=mob.State.ToString();
                Debug.Log($"III {state} {mob.Strike?.id} {distance:F2} HP {hp.CurrentHealth} enemy {mob.Life.CurrentHealth} contacts {mob.contacts} facing {Vector3.Angle(Vector3.forward,delta)}");
            }
            if(mob.State==HuntState.Prepare && mob.AttackTime>=mob.Strike.startup-.072f && mob.Strike.Eligible(c.Weapon) && c.Guard(true))
            {
                Check(!c.Guard(true),"repeat rejected");
                Snap("Wind"+deflect);
            }
            if(mob.parries>deflect)
            {
                deflect=mob.parries;
                Check(mob.State==HuntState.Stagger && mob.parries==c.Deflections,"parry "+deflect);
                Snap("Deflect"+deflect);
            }
            if(deflect>=1 && distance>.84f && mob.State==HuntState.Stagger)
                motor.Move(Vector3.ProjectOnPlane(delta,Vector3.up).normalized*.115f);
            if(c.CanInteract && deflect==1 && !jab){jab=c.Request(false);}
            else if(c.CanInteract && deflect==1 && jab && !equip) equip=bag.Equip(0,GearSlot.MainHand);
            else if(deflect>=2 && c.Weapon)c.Request(false);
            yield return null;
        }
        Check(deflect>=2 && equip && jab,"both defensive styles");
        Check(mob.Life.IsDead,"live kill");
        for(int i=0;i<43;i++){Film();yield return null;}
        Check(mob.GetComponent<Carvable>().CanCarve,"corpse");
        Snap("Corpse");
        var body=mob.GetComponent<Carvable>();
        Check(body.Begin(p) && !body.Begin(p),"claim");
        yield return null;
        hp.TakeDamage(1);
        Check(body.Progress==0 && body.CanCarve,"interrupt");
        for(int i=0;i<14;i++)yield return null;
        Check(body.Begin(p),"restart");
        for(int i=0;i<65;i++){Film();yield return null;}
        if(movie)File.WriteAllText("Logs/Combat/Hunt/FrameCount.txt",captured.ToString());
        var ear=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).FirstOrDefault(a=>a.itemName=="Scavenger Ear");
        Check(!mob && ear && bag.Collect(ear) && !bag.Collect(ear) && Mathf.Approximately(bag.currentWeight,4.3f),"physical ear");
        if(!ear)yield break;
        Check(bag.Drop(1,1,p.transform.position+new Vector3(1,.8f,0)),"drop");
        yield return null;
        var goods=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).First(a=>a.itemName=="Scavenger Ear");
        var tray=new GameObject("Guild tray").AddComponent<SellZone>();
        tray.SendMessage("OnTriggerEnter",goods.GetComponent<Collider>());
        var mgr=RunManager.Instance;
        int before=mgr.CurrentQuotaValue,gold=bag.gold,total=tray.SellLootInZone();
        mgr.CommitGuildTurnIn(total,bag);
        Check(total==5 && mgr.CurrentQuotaValue==before+5 && bag.gold==gold+mgr.GetGuildPayoutEstimate(total),"guild");
    }
}
