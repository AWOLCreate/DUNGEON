using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Every creature against the standard the Hound and the Brute set: it notices and comes for you, winds up where you can see
// and hear it, a perfect guard turns a blow that can be blocked, posture builds and breaks, a hit makes it flinch or stagger,
// it dies and leaves a body, and every hit shows its number. Real controller and real creatures, in the combat lab.
//   -executeMethod PhaseIIITest.Enemies     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Enemies()=>Begin("enemies",CombatLabBuild.Scene);
    // Blows whose animation cannot reach a standing player. Reported on every run, never counted as passing.
    static readonly HashSet<string> AnimationGaps=new();

    static readonly string[] Roster={"Hunt/Hound","Hunt/Brute","Hunt/Scavenger","Mimic/Mimic",
        "World/Hollowdeep/Creatures/Crystalback","World/Hollowdeep/Creatures/Burrower","World/Hollowdeep/Creatures/Sentinel",
        "World/Hollowdeep/Creatures/Deepcrawler"};
    // The Iron Colossus only fights in its own hall: ColossusTrial meets its blows and turns them there.

    static IEnumerator EnemiesRun()
    {
        foreach(var nest in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))nest.enabled=false;
        foreach(var actor in Object.FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude))Object.Destroy(actor.gameObject);
        NightProwlers.Enabled=false;
        NoParryHint();
        yield return null;
        var sword=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).First(x=>x.definition && x.definition.weapon==WeaponClass.Sword);
        Check(bag.Collect(sword) && bag.Equip(0,GearSlot.MainHand),"sword in hand");
        while(!c.Weapon || !c.CanInteract)yield return null;
        string only=System.Environment.GetCommandLineArgs().SkipWhile(a=>a!="-enemy").Skip(1).FirstOrDefault();
        foreach(var path in Roster.Where(r=>only==null || r.EndsWith("/"+only)))
        {
            var run=EnemyOne(path);
            while(run.MoveNext())yield return run.Current;
        }
    }

    // Over a creature: health and posture. No wind-up bar and no words tell the player when or how to guard.
    static void NoParryHint()
    {
        var src=System.IO.File.ReadAllText("Assets/Scripts/MonsterBrain.cs");
        int gui=src.IndexOf("void OnGUI(");
        // The overlay a player sees, up to the developer view (which shows timings on purpose, behind the debug key).
        var overlay=gui<0?"":src.Substring(gui);int dev=overlay.IndexOf("if(debug)");if(dev>0)overlay=overlay.Substring(0,dev);
        Check(gui>=0 && !overlay.Contains("Perfect guard") && !overlay.Contains("Block or move") && !overlay.Contains("WindUp") && !overlay.Contains("AttackTime") && overlay.Contains("posture.Meter("),
            "over a creature: its health and posture bars, and nothing that shows when or how to guard (no wind-up bar, no parry hint)");
    }
    static IEnumerator EnemyOne(string path)
    {
        var d=Resources.Load<MonsterDefinition>(path);
        string name=path.Substring(path.LastIndexOf('/')+1);
        if(!d){Check(false,name+": definition found");yield break;}
        var arena=new Vector3(0,.12f,-12);
        PlacePlayer(arena,0);
        hp.ConfigureState(5000,5000,false);
        c.Guard(false);
        for(int i=0;i<3;i++)yield return null;
        MonsterBrain m;
        if(d.tribe==Tribe.Mimic)
        {
            var mimic=Mimic.Place(null,"audit",arena+Vector3.forward*3.2f,Quaternion.Euler(0,180,0));
            yield return null;yield return null;
            mimic.Reveal("Audit",hp,false);
            m=mimic.GetComponent<MonsterBrain>();
        }
        else m=Object.Instantiate(d.prefab,arena+Vector3.forward*(3.2f+d.radius),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        m.name="Audit "+name;
        // A light blow wakes what sleeps or hides (a Sentinel at its post, a Burrower under the floor), as it would in play.
        yield return null;yield return null;
        if(d.tribe!=Tribe.Mimic){var at0=m.transform.position+Vector3.up*m.Size;m.Life.ReceiveHit(new CombatImpact(p.transform,at0,"Audit","trial",1,0,0,null,(at0-p.transform.position).normalized));}
        int numbers0=DamageNumbers.Shown,warned0=GuardWarning.Warned+GuardWarning.Cautioned;
        float aggro=-1,start=Time.time;
        int prepares=0,turnable=0,guarded=0,turned=0,staggeredAfter=0,landed=0,silent=0,quick=0;
        int showers=HuntCue.Showers;
        var seen=new HashSet<string>();
        MonsterStrike last=null;float lastBegan=-1;bool guardedThis=false;int before=m.parries;
        int contacts0=m.contacts;MonsterStrike s0=null;var late=new List<(string id,float at)>();int strikeContacts=0,strikeShocks=0,missedTurn=0;float lastRange=0,gapMin=99;var whiffs=new List<string>();var unturned=new List<string>();
        string guardedId="",lastState="";string only=System.Environment.GetCommandLineArgs().SkipWhile(a=>a!="-enemy").Skip(1).FirstOrDefault();
        float until=Time.time+(d.tribe==Tribe.Colossus?26:16);
        if(only!=null)until=Time.time+40;
        while(Time.time<until && !m.Life.IsDead && !(turned>=2 && prepares>=3 && only==null))
        {
            if(aggro<0 && m.Target==hp)aggro=Time.time-start;
            // Face the creature, as a player would.
            var to=Vector3.ProjectOnPlane(m.transform.position-p.transform.position,Vector3.up);
            if(to.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(to);
            var s=m.Strike;
            if(s!=null && (m.State==HuntState.Prepare || m.State==HuntState.Active))
            {
                float began=Time.time-m.AttackTime;
                if(s!=last || Mathf.Abs(began-lastBegan)>.05f)
                {
                    int shocks=m.TryGetComponent<IronColossus>(out var one)?one.RingHits:0;
                    if(last!=null && m.contacts==strikeContacts && shocks==strikeShocks && lastRange<=last.reach && AnimationGaps.Contains(last.id))Debug.Log($"III gap {name} {last.id}: known animation gap, its arm passes over a standing player");
                    else if(last!=null && m.contacts==strikeContacts && shocks==strikeShocks && lastRange<=last.reach){whiffs.Add(last.id);Debug.Log($"III trace {name} {last.id} fell short: thrown at {lastRange:F2} m (reach {last.reach:F2}, minimum {last.minimum:F2}), its edge came within {gapMin:F2} m of the body");}
                    gapMin=99;
                    last=s;lastBegan=began;guardedThis=false;prepares++;seen.Add(s.id);strikeContacts=m.contacts;strikeShocks=shocks;lastRange=Vector3.Distance(m.transform.position,p.transform.position);
                    if(s.startup<.25f)quick++;
                    if(!s.cue && !AudioCuePlayer.Has(s.id))silent++;
                    if(s.blockable && s.Eligible(true))turnable++;
                }
                if(!guardedThis && m.State==HuntState.Prepare && s.blockable && s.Eligible(true) && m.AttackTime>=s.startup-.072f)
                {
                    guardedThis=c.Guard(true);
                    if(guardedThis){guarded++;guardedId=s.id;}
                }
            }
            if(m.contacts>contacts0 && s0!=null){late.Add((s0.id,m.AttackTime-s0.startup));Debug.Log($"III trace {name} {s0.id} contact at {m.AttackTime-s0.startup:+0.00;-0.00} s from the end of its wind-up (active {s0.active:F2})");}
            contacts0=m.contacts;s0=m.Strike;
            if(m.State==HuntState.Active && m.Strike!=null){var sp=m.StrikeAt;var pp=p.transform.position;var near=new Vector3(pp.x,Mathf.Clamp(sp.y,pp.y+.1f,pp.y+1.7f),pp.z);gapMin=Mathf.Min(gapMin,Vector3.Distance(sp,near)-.35f-m.Strike.radius);}
            if(only!=null && Time.frameCount%15==0)Debug.Log($"III trace {name} pos {m.transform.position} desired {m.Desired} vel {m.Velocity} state {m.State} goal {m.Goal} enabled {m.enabled}");
            if(only!=null && m.State==HuntState.Active)Debug.Log($"III trace {name} {m.Strike?.id} t {m.AttackTime:F2} local {m.transform.InverseTransformPoint(m.StrikeAt)} socket {Vector3.Distance(m.StrikeAt,p.transform.position+Vector3.up):F2} m from chest, height {m.StrikeAt.y-p.transform.position.y:F2}, contacts {m.contacts}, deflecting {c.Deflecting}");
            if(m.State.ToString()!=lastState){lastState=m.State.ToString();if(only!=null)Debug.Log($"III trace {name} {lastState} {m.Strike?.id} at {Vector3.Distance(m.transform.position,p.transform.position):F1} m");}
            if(m.parries>before)
            {
                before=m.parries;turned++;Debug.Log($"III trace {name} turned {guardedId}");
                yield return null;
                if(m.State==HuntState.Stagger)staggeredAfter++;
                c.Guard(false);guardedThis=false;
            }
            else if(guardedThis && (m.State==HuntState.Recovery || m.State==HuntState.Position || m.State==HuntState.Retreat))
            {
                Debug.Log($"III trace {name} NOT turned {guardedId}: {m.State}, guard {c.Phase}, health {hp.CurrentHealth}, deflections {c.Deflections}");if(m.contacts>strikeContacts){missedTurn++;unturned.Add(guardedId);}
                c.Guard(false);guardedThis=false;
            }
            yield return null;
        }
        c.Guard(false);
        Debug.Log($"III note {name}: aggro {aggro:F1}s, wind-ups {prepares} ({string.Join(",",seen)}), turnable {turnable}, guarded {guarded}, turned {turned}, staggered after {staggeredAfter}, warnings {GuardWarning.Warned+GuardWarning.Cautioned-warned0}");
        Check(aggro>=0 && aggro<6,$"{name} notices the player and comes for them ({(aggro<0?"never":aggro.ToString("F1")+" s")})");
        Check(prepares>=2 && quick==0 && silent==0,$"{name} winds up where it can be seen and heard ({prepares} wind-ups, {quick} under a quarter second, {silent} without a sound)");
        Check(turnable>0 && turned>0 && missedTurn==0 && staggeredAfter==turned,
            $"{name}: a perfect guard turns every blow it meets and staggers it ({turned} turned, {staggeredAfter} staggered{(missedTurn>0?"; landed through the guard: "+string.Join(", ",unturned.Distinct()):"")})");
        Check(HuntCue.Showers-showers>=turned && turned>0,$"{name}: every parry throws sparks ({HuntCue.Showers-showers} showers for {turned} parries)");
        Check(whiffs.Count==0,$"{name}: blows thrown in reach reach the player ({(whiffs.Count==0?"none fell short":"fell short: "+string.Join(", ",whiffs.Distinct()))})");
        // The blow arrives as its wind-up ends, as the Hound's and the Brute's do: a guard timed to what is seen and heard is in time.
        float inTime=c.Style.parryWindow-.072f+.035f;
        var slow=late.Where(x=>x.at>inTime || x.at<-.035f).Select(x=>$"{x.id} {x.at:+0.00;-0.00} s").Distinct().ToList();
        Check(late.Count>0 && slow.Count==0,$"{name}: each blow lands as its wind-up ends ({late.Count} landed{(slow.Count>0?"; late: "+string.Join(", ",slow):"")})");
        // A flank blow (a tail, a turning body) is for someone beside or behind it: stand there, and it lands.
        foreach(var flank in d.attacks.Where(a=>a.flank))
        {
            bool thrown=false,hit=false;
            for(int tries=0;tries<3 && !hit && !m.Life.IsDead;tries++)
            {
                var hold=Time.time+3;
                while(m.Committed && Time.time<hold)yield return null;
                var beside=m.transform.position+(m.transform.right-m.transform.forward).normalized*(m.Size+.9f);
                PlacePlayer(new Vector3(beside.x,arena.y,beside.z),0);
                int c0=m.contacts;
                for(float end=Time.time+3;Time.time<end && !hit;)
                {
                    if(m.Strike!=null && m.Strike.id==flank.id){thrown=true;if(m.contacts>c0)hit=true;}
                    else if(!m.Committed)
                    {
                        // Keep beside it while it waits: it does not turn to face a flank.
                        beside=m.transform.position+(m.transform.right-m.transform.forward).normalized*(m.Size+.9f);
                        PlacePlayer(new Vector3(beside.x,arena.y,beside.z),0);
                    }
                    yield return null;
                }
            }
            Check(thrown && hit,$"{name}: its {flank.id} catches someone standing beside it ({(thrown?hit?"lands":"thrown, falls short":"never thrown")})");
        }
        // Every blow in its book that can be parried is parried, not only those it chose above: each is called up
        // in front of the player, in the middle of its reach, and met with a guard raised as its wind-up ends.
        {
            var reuseField=typeof(MonsterBrain).GetField("reuse",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            var failed=new List<string>();int forced=0;
            // The Colossus is left out: its blows run through its phase scripts, and ColossusTrial meets each of them.
            foreach(var s in d.attacks.Where(a=>a.blockable && a.Eligible(true) && !a.flank && d.tribe!=Tribe.Colossus))
            {
                if(m.Life.IsDead)break;
                bool ok=false;string why="never thrown";
                for(int tries=0;tries<3 && !ok;tries++)
                {
                    for(float hold=Time.time+4;(m.Committed || m.State is HuntState.Stagger or HuntState.Flinch) && Time.time<hold;)yield return null;
                    hp.ConfigureState(5000,5000,false);c.Guard(false);
                    float r=Mathf.Clamp(Mathf.Max(s.minimum+.3f,m.Size+.6f),0,Mathf.Max(s.minimum,s.reach-.4f));
                    var home=m.transform.position;var ahead=Vector3.ProjectOnPlane(m.transform.forward,Vector3.up).normalized;
                    PlacePlayer(new Vector3(home.x,arena.y,home.z)+ahead*r,0);
                    p.transform.rotation=Quaternion.LookRotation(-ahead);
                    Physics.SyncTransforms();
                    (reuseField.GetValue(m) as System.Collections.IDictionary)?.Clear();
                    yield return null;
                    int parries0=m.parries;float health0=hp.CurrentHealth;
                    if(!m.Ambush(hp,s.id)){why="refused";continue;}
                    bool raised=false;
                    while(m.Committed && m.Strike!=null && m.Strike.id==s.id)
                    {
                        var face=Vector3.ProjectOnPlane(m.transform.position-p.transform.position,Vector3.up);
                        if(face.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(face);
                        if(!raised && m.State==HuntState.Prepare && m.AttackTime>=s.startup-.072f)raised=c.Guard(true);
                        if(m.parries>parries0){ok=true;break;}
                        yield return null;
                    }
                    ok|=m.parries>parries0;
                    if(!ok)why=hp.CurrentHealth<health0?"landed through the guard":"never reached the guard";
                    c.Guard(false);
                    Debug.Log($"III trace {name} called up {s.id} at {r:F1} m: {(ok?"turned":why)}");
                }
                forced++;
                if(!ok)failed.Add($"{s.id} ({why})");
            }
            if(d.tribe!=Tribe.Colossus)Check(forced>0 && failed.Count==0,$"{name}: every blow it can be parried on is turned by a timed guard ({forced} called up{(failed.Count>0?"; not turned: "+string.Join(", ",failed):"")})");
            hp.ConfigureState(5000,5000,false);
        }
        // Posture, flinch and the number on every hit.
        if(m.Life.IsDead){Check(false,name+" died before it could be struck");yield break;}
        var wait=Time.time+3;
        while(Time.time<wait && m.Committed)yield return null;
        // A break from the parries above leaves a short guard on its posture; let it pass, as a player would.
        for(float hold=Time.time+8;(m.posture.Broken || m.State is HuntState.Stagger) && Time.time<hold;)yield return null;
        for(float hold=Time.time+.8f;Time.time<hold;)yield return null;
        float posture=m.posture.Value;int breaks=m.posture.Breaks;
        bool flinched=false;int health=m.Life.CurrentHealth;
        for(int k=0;k<14 && !m.Life.IsDead && !flinched;k++)
        {
            var at=m.transform.position+Vector3.up*m.Size;
            m.Life.ReceiveHit(new CombatImpact(p.transform,at,"Audit","trial",Mathf.Max(4,m.Life.maxHealth/20),.4f,1,null,(at-p.transform.position).normalized));
            for(int f=0;f<4;f++){yield return null;flinched|=m.State is HuntState.Flinch or HuntState.Stagger;}
        }
        Check(m.Life.CurrentHealth<health && (m.posture.Value>posture || m.posture.Breaks>breaks) && flinched,
            $"{name}: hits take health, build posture and make it flinch or stagger (posture {posture:F0} to {m.posture.Value:F0}, breaks {m.posture.Breaks-breaks})");
        Check(DamageNumbers.Shown>numbers0,$"{name}: every hit shows its number ({DamageNumbers.Shown-numbers0} shown)");
        m.Life.ReceiveHit(new CombatImpact(p.transform,m.transform.position+Vector3.up,"Audit","trial",m.Life.CurrentHealth+10,0,0,null,p.transform.forward));
        for(int f=0;f<20;f++)yield return null;
        Check(m.Life.IsDead && m.State==HuntState.Dead && !m.Committed,$"{name} dies and stops fighting");
        if(m)Object.Destroy(m.gameObject);
        for(int f=0;f<5;f++)yield return null;
    }
}

// Measures every blow of one creature at a spread of distances: where it connects and how long after its wind-up.
//   -executeMethod PhaseIIITest.EnemyReach -enemy Mimic     prints "III reach <move> <range> <hit|short> <offset>"
public static partial class PhaseIIITest
{
    public static void EnemyReach()=>Begin("enemyreach",CombatLabBuild.Scene);
    static IEnumerator EnemyReachRun()
    {
        foreach(var nest in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Exclude))nest.enabled=false;
        foreach(var actor in Object.FindObjectsByType<MonsterBrain>(FindObjectsInactive.Exclude))Object.Destroy(actor.gameObject);
        NightProwlers.Enabled=false;
        string only=System.Environment.GetCommandLineArgs().SkipWhile(a=>a!="-enemy").Skip(1).FirstOrDefault();
        string path=Roster.First(r=>r.EndsWith("/"+only));
        var d=Resources.Load<MonsterDefinition>(path);
        var arena=new Vector3(0,.12f,-12);
        hp.ConfigureState(50000,50000,false);
        var reuse=typeof(MonsterBrain).GetField("reuse",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        MonsterBrain m;
        if(d.tribe==Tribe.Mimic){var mimic=Mimic.Place(null,"probe",arena+Vector3.forward*3,Quaternion.Euler(0,180,0));yield return null;yield return null;mimic.Reveal("Probe",hp,false);m=mimic.GetComponent<MonsterBrain>();}
        else m=Object.Instantiate(d.prefab,arena+Vector3.forward*3,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        for(int i=0;i<30;i++)yield return null;
        foreach(var s in d.attacks)
        {
            for(float r=Mathf.Max(.5f,s.minimum);r<=s.reach+.31f;r+=.3f)
            {
                while(m.Committed)yield return null;
                PlacePlayer(arena,0);
                m.transform.SetPositionAndRotation(arena+Vector3.forward*(r),Quaternion.Euler(0,180,0));
                Physics.SyncTransforms();
                (reuse.GetValue(m) as System.Collections.IDictionary)?.Clear();
                yield return null;
                m.transform.SetPositionAndRotation(arena+Vector3.forward*(r),Quaternion.Euler(0,180,0));
                int before=m.contacts;float at=-1;
                if(!m.Ambush(hp,s.id)){Debug.Log($"III reach {s.id} {r:F1} refused");continue;}
                float fwd=-99,side=0,high=0,far=0;
                while(m.Committed && m.Strike==s){if(m.contacts>before && at<0)at=m.AttackTime-s.startup;if(m.State==HuntState.Active){var l=m.transform.InverseTransformPoint(m.StrikeAt);if(l.z>fwd){fwd=l.z;side=l.x;high=l.y;}far=Mathf.Max(far,new Vector2(l.x,l.z).magnitude);}yield return null;}
                Debug.Log($"III reach {d.name} {s.id} {r:F1} {(at>=0?"hit":"short")} {(at>=0?at.ToString("+0.00;-0.00"):"")} (minimum {s.minimum:F1} reach {s.reach:F1} startup {s.startup:F2} active {s.active:F2}; socket {s.socket} furthest forward {fwd:F2} m at side {side:F2} height {high:F2}, furthest out {far:F2})");
            }
        }
        Object.Destroy(m.gameObject);
    }
}
