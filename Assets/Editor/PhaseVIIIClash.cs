using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using StarterAssets;

// Milestone 9: answers to a perfect guard, finishing strikes, regions of a body, contact quality, localized hit-stop,
// armoured blows, weapons meeting, and equipment wear with guild repair. Real controller, real hurt volumes, Play Mode.
public static partial class PhaseIIITest
{
    public static void Clash()=>Begin("clash",CombatLabBuild.Scene);
    public static void ClashBlade()=>Begin("clashblade",CombatLabBuild.Scene);
    public static void Finish()=>Begin("finish",CombatLabBuild.Scene);
    public static void FinishBlade()=>Begin("finishblade",CombatLabBuild.Scene);


    static MonsterBrain Spawn(string tribe,Vector3 at,bool awake)
    {
        var m=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/"+tribe).prefab,at,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        m.gameObject.name="Clash "+tribe;
        return m;
    }
    static void Tap(){c.Press();c.Release();}
    static IEnumerable Strike(bool heavy=false)
    {
        // Follows one strike from request to the end.
        if(!c.Request(heavy))yield break;
        yield return null;
        var attack=c.Attack;int sequence=c.Sequence;
        while(c.Attack==attack && c.Sequence==sequence && attack!=null)yield return null;
    }
    static IEnumerator ClashRun(bool blade)
    {
        ThiefArts.Roll=()=>.99f;   // no chance criticals or grazes: these trials measure the exchange itself
        foreach(var _ in Run(Arm(blade)))yield return null;
        var rules=CombatTuning.Live;
        var style=c.Style;
        string family=blade?"Sword":"Box";
        float reach=blade?1.21f:.75f;
        float pace=c.Weapon?c.Weapon.speed:1;
        var riposte=style.Resolve(AttackContext.Riposte,false);
        var finisher=style.Resolve(AttackContext.Execution,false);
        Check(riposte!=null && riposte.Valid && finisher!=null && finisher.Valid && DungeonGait.HasPose(riposte.clip) && DungeonGait.HasPose(finisher.clip) &&
            DungeonGait.HasPose(family+"Recoil") && finisher.ClashStrength==0 && style.moves.Length==20,
            "riposte, finishing strike and recoil exist with authored clips; the finishing strike never clashes");
        float quick=riposte.duration*riposte.active.x,usual=style.heavy.duration*style.heavy.active.x;
        Check(quick<usual && riposte.damageScale>style.combo[0].damageScale && finisher.duration>style.heavy.duration*.9f && finisher.duration<=1 &&
            finisher.duration*finisher.active.y/pace<=1,$"the riposte hits harder than a light and arrives in {quick:F2}s against a heavy's {usual:F2}s; the finishing strike lands inside a second");
        var actor=new GameObject("Clash attacker").transform;
        var blow=new MonsterStrike{damage=9,id="test",defense=Defense.Either};
        void Hit()=>hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,blow.id,"trial",9,0,0,blow,-p.transform.forward));
        IEnumerable Ready()
        {
            foreach(var _ in Run(Rest()))yield return null;
            PlacePlayer(arena);
            actor.position=arena+Vector3.forward*2;
            for(int i=0;i<3;i++)yield return null;
        }
        IEnumerable Wait(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        hp.ConfigureState(600,600,false);

        // --- Riposte -----------------------------------------------------------
        foreach(var _ in Ready())yield return null;
        var at=new Vector3(0,.96f,reach);
        var dummy=Target(at,torso);
        Tap();
        yield return null;
        var ordinary=c.Attack;
        Check(ordinary!=null && ordinary.context!=AttackContext.Riposte && c.Ripostes==0,"without a perfect guard a press throws the ordinary opener");
        while(c.Attack!=null)yield return null;
        dummy.gameObject.SetActive(false);
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        int vitals=hp.CurrentHealth,parries=c.Deflections;
        float spent=c.Stamina;
        c.SetGuardInput(true);
        yield return null;yield return null;
        Hit();
        bool turned=c.Deflections==parries+1 && hp.CurrentHealth==vitals && c.Phase==CombatPhase.Parry && c.RiposteUntil>Time.time;
        Check(turned,"a perfect guard opens the answer");
        float parriedAt=Time.time;
        c.SetGuardInput(false);
        Tap();
        Check(c.Attack==null && c.Phase==CombatPhase.Parry,"the answer is asked for, never thrown by itself, and waits for the arms");
        while(c.Attack==null && Time.time<parriedAt+1)yield return null;
        float waited=Time.time-parriedAt;
        Check(c.Attack==riposte && c.Ripostes==1 && waited<=style.successRecovery+.07f && waited>=style.successRecovery*rules.riposteFrom-.04f,
            $"one press during the parry throws {riposte.clip} {waited:F2}s after contact");
        foreach(var _ in Run(Track(family+"Riposte",dummy,Mathf.RoundToInt(Power*riposte.damageScale))))yield return null;
        Check(pressure>=1.49f && Mathf.Approximately(riposte.postureScale,1.5f),$"the answer presses posture at {pressure:F2}");
        foreach(var _ in Ready())yield return null;
        Tap();
        yield return null;
        Check(c.Attack!=null && c.Attack!=riposte && c.Ripostes==1,"the answer is spent by use: the next press is ordinary again");
        while(c.Attack!=null)yield return null;
        // Left unused, it lapses.
        foreach(var _ in Ready())yield return null;
        foreach(var _ in Wait(style.parryInterval+.1f))yield return null;
        c.SetGuardInput(true);
        yield return null;yield return null;
        Hit();
        bool again=c.Deflections==parries+2;
        c.SetGuardInput(false);
        foreach(var _ in Wait(rules.riposteWindow+.1f))yield return null;
        Tap();
        yield return null;
        Check(again && c.Attack!=null && c.Attack!=riposte && c.Ripostes==1,"an unused answer lapses after its window");
        while(c.Attack!=null)yield return null;

        // --- Hit-stop --------------------------------------------------------------
        foreach(var _ in Ready())yield return null;
        var lens=p.playerCamera;
        float fov=lens.fieldOfView;
        var look=lens.transform.localRotation;
        c.Aim(AttackDirection.Left);
        c.Request(false);
        yield return null;
        var whiff=c.Attack;float began=Time.time;
        while(c.Attack==whiff)yield return null;
        float free=Time.time-began;
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        int stops=c.Stops;
        c.Aim(AttackDirection.Left);
        c.Request(false);
        yield return null;
        began=Time.time;
        float held=0,slowest=1,frozen=-1,drift=0;
        bool taken=false;
        while(c.Attack==whiff)
        {
            slowest=Mathf.Min(slowest,Time.timeScale);
            if(c.StopLeft>0)
            {
                held+=Time.deltaTime;
                if(frozen<0)frozen=c.PoseProgress;
                drift=Mathf.Max(drift,Mathf.Abs(c.PoseProgress-frozen));
                if(!taken){taken=true;Shot(family+"HitStop");}
            }
            yield return null;
        }
        float struck=Time.time-began;
        Check(c.Stops==stops+1 && held>0 && held<=rules.stopLimit+.04f && drift<1e-4f,$"a landed strike holds its pose for {held:F3}s and no longer than the cap");
        Check(Mathf.Abs(struck-free)<=.04f && slowest==1 && Time.timeScale==1,$"the strike takes the same time landed ({struck:F2}s) as missed ({free:F2}s); the clock never changes");
        Check(Mathf.Abs(lens.fieldOfView-fov)<.01f && Quaternion.Angle(look,lens.transform.localRotation)<.1f,"the camera is not moved by impacts");
        dummy.gameObject.SetActive(false);
        rules.hitStop=false;
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        stops=c.Stops;
        foreach(var _ in Strike())yield return null;
        Check(c.Stops==stops && dummy.CurrentHealth<1000,"with hit-stop switched off the hit lands and nothing is held");
        rules.hitStop=true;
        dummy.gameObject.SetActive(false);

        // --- Regions of a body -----------------------------------------------------
        var arrival=Vector3.zero;
        foreach(var tribe in new[]{"Scavenger","Hound","Brute"})
        {
            foreach(var _ in Ready())yield return null;
            var body=Spawn(tribe,arena+Vector3.forward*3,false);
            yield return null;yield return null;
            body.enabled=false;
            mob=body;
            var volumes=body.GetComponent<MonsterVolumes>();
            var named=new HashSet<BodyPart>();
            for(int i=0;i<volumes.Regions;i++)named.Add(volumes.PartAt(i));
            bool every=true;
            for(int i=0;i<volumes.Regions;i++)
            {
                // A probe through the middle of each region names that region, or a deeper one it sits inside.
                var mid=volumes.Center(i);
                every&=volumes.Touch(mid+Vector3.up*.01f,mid,.01f,out _,out var part) && named.Contains(part);
            }
            var rule=body.data;
            var weak=named.Where(x=>rule.Rule(x).health>1.05f).ToArray();
            var hard=named.Where(x=>rule.Rule(x).health<.95f).ToArray();
            Check(every && named.Contains(BodyPart.Head) && weak.Length>=1 && named.Count>=3 && (tribe!="Brute" || hard.Contains(BodyPart.Plate) && weak.Contains(BodyPart.Joint)) &&
                (tribe!="Hound" || named.Contains(BodyPart.Shoulder) && named.Contains(BodyPart.Hind)),
                $"{tribe}: {volumes.Regions} hurt volumes name {named.Count} regions ({string.Join(", ",named)}); weak {string.Join("/",weak)}; hardened {string.Join("/",hard)}");
            var seen=new Dictionary<BodyPart,(int dealt,int expected,float posture,float want)>();
            float size=body.Size;
            var first=style.combo[0];
            // Each named region in turn is put where the strike arrives.
            var home=arena+Vector3.forward*3;
            body.transform.SetPositionAndRotation(home,Quaternion.Euler(0,180,0));
            Physics.SyncTransforms();
            yield return null;
            // Where this strike's volume is as its window opens, measured on a strike thrown at nothing.
            if(arrival==Vector3.zero)
            {
                body.transform.position=home+Vector3.forward*6;
                Physics.SyncTransforms();
                foreach(var _ in Run(Rest()))yield return null;
                PlacePlayer(arena);
                yield return null;
                c.Aim(AttackDirection.Thrust);
                c.Request(false);
                yield return null;
                var probe=c.Attack;
                var tips=new Vector3[4];
                while(c.Attack==probe && c.Phase!=CombatPhase.Active)yield return null;
                yield return null;
                int n=c.Contact.Points(probe,c.Weapon,tips);
                arrival=n>0?tips[n-1]-arena:new Vector3(0,1.3f,reach);
                while(c.Attack==probe)yield return null;
                body.transform.position=home;
                Physics.SyncTransforms();
                yield return null;
            }
            var aims=new List<(BodyPart part,Vector3 offset)>();
            for(int i=0;i<volumes.Regions;i++)aims.Add((volumes.PartAt(i),volumes.Center(i)-home));
            foreach(var aim in aims.OrderByDescending(x=>x.offset.y))
            {
                if(Time.time>80 || seen.ContainsKey(aim.part))continue;
                foreach(var _ in Run(Rest()))yield return null;
                PlacePlayer(arena);
                var mark=arena+arrival+Vector3.forward*.05f;
                body.transform.SetPositionAndRotation(mark-aim.offset,Quaternion.Euler(0,180,0));
                body.Life.ConfigureState(1000,1000,false);
                Physics.SyncTransforms();
                yield return null;
                float before=body.posture.Value;
                int landed=c.Confirmed;
                c.Aim(AttackDirection.Thrust);
                c.Request(false);
                yield return null;
                var thrown=c.Attack;
                float scale=c.PostureScale;
                while(c.Attack==thrown && thrown!=null)yield return null;
                Debug.Log($"III region {tribe} aimed {aim.part}: landed {c.Confirmed-landed} part {c.LastPart} dealt {1000-body.Life.CurrentHealth}");
                if(c.Confirmed==landed || thrown==null || body.posture.Broken)continue;
                var zone=rule.Rule(c.LastPart);
                int expected=Mathf.Max(1,Mathf.RoundToInt(Power*thrown.damageScale*zone.health*c.LastQuality));
                if(!seen.ContainsKey(c.LastPart))seen[c.LastPart]=(1000-body.Life.CurrentHealth,expected,body.posture.Value-before,body.posture.light*scale*zone.posture);
            }
            bool right=seen.Count>0 && seen.All(s=>s.Value.dealt==s.Value.expected && Mathf.Abs(s.Value.posture-s.Value.want)<.02f);
            Check(right && seen.Count>=2,$"{tribe}: real strikes reached {string.Join(", ",seen.Select(s=>$"{s.Key} {s.Value.dealt}hp/{s.Value.posture:F1}p"))}; each paid exactly its region's rate");
            if(tribe=="Scavenger")
            {
                // One sweep through several volumes is still one hit.
                foreach(var _ in Run(Rest()))yield return null;
                PlacePlayer(arena);
                body.transform.SetPositionAndRotation(arena+Vector3.forward*(size+reach*.5f),Quaternion.Euler(0,180,0));
                body.Life.ConfigureState(1000,1000,false);
                Physics.SyncTransforms();
                int landed=c.Confirmed;
                foreach(var _ in Strike(true))yield return null;
                Check(c.Confirmed==landed+1,"a heavy sweep through several regions is one hit on one region: "+c.LastPart);
                Snap("Clash_"+family+"Region");
            }
            Object.Destroy(body.gameObject);
        }

        // --- Contact quality (blades) ----------------------------------------------
        if(blade)
        {
            foreach(var _ in Ready())yield return null;
            var far=Target(new Vector3(0,.96f,reach),torso);
            c.Aim(AttackDirection.Left);
            foreach(var _ in Strike())yield return null;
            float clean=c.LastQuality;int full=1000-far.CurrentHealth;
            far.gameObject.SetActive(false);
            // A post so close that only the inner quarter of the blade can touch it; the rest swings past.
            float best=1;int shallow=0;
            foreach(float z in new[]{.3f,.38f,.46f})
            foreach(float x in new[]{-.25f,0f,.25f})
            {
                if(best<1)break;
                foreach(var _ in Ready())yield return null;
                var post=new GameObject("Post");
                var life=post.AddComponent<Health>();
                life.ConfigureState(1000,1000,false);
                post.transform.SetPositionAndRotation(p.transform.TransformPoint(new Vector3(x,1.05f,z)),p.transform.rotation);
                post.AddComponent<SphereCollider>().radius=.07f;
                Physics.SyncTransforms();
                int landed=c.Confirmed;
                c.Aim(AttackDirection.Left);
                foreach(var _ in Strike())yield return null;
                if(c.Confirmed>landed && c.LastQuality<1){best=c.LastQuality;shallow=1000-life.CurrentHealth;}
                post.SetActive(false);
            }
            Check(clean==1 && best==rules.forteScale && shallow==Mathf.Max(1,Mathf.RoundToInt(full*rules.forteScale)),
                $"the outer blade cuts for {full}; only the inner quarter reaching the target cuts for {shallow} ({best:F2})");
        }
        else
        {
            foreach(var _ in Ready())yield return null;
            var near=Target(new Vector3(0,.96f,.2f),torso);
            foreach(var _ in Strike())yield return null;
            Check(c.LastQuality==1 && near.CurrentHealth<1000,"fists have no shallow part: a close hit is a full hit");
            near.gameObject.SetActive(false);
        }

        hp.ConfigureState(100,100,false);
    }
    static IEnumerator FinishRun(bool blade)
    {
        ThiefArts.Roll=()=>.99f;   // no chance criticals or grazes: these trials measure the exchange itself
        foreach(var _ in Run(Arm(blade)))yield return null;
        var rules=CombatTuning.Live;
        var style=c.Style;
        string family=blade?"Sword":"Box";
        float reach=blade?1.21f:.75f;
        float pace=c.Weapon?c.Weapon.speed:1;
        var riposte=style.Resolve(AttackContext.Riposte,false);
        var finisher=style.Resolve(AttackContext.Execution,false);
        var actor=new GameObject("Clash attacker").transform;
        var blow=new MonsterStrike{damage=9,id="test",defense=Defense.Either};
        void Hit()=>hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,blow.id,"trial",9,0,0,blow,-p.transform.forward));
        IEnumerable Ready()
        {
            foreach(var _ in Run(Rest()))yield return null;
            PlacePlayer(arena);
            actor.position=arena+Vector3.forward*2;
            for(int i=0;i<3;i++)yield return null;
        }
        IEnumerable Wait(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        hp.ConfigureState(600,600,false);
        var lens=p.playerCamera;
        int vitals;
        float began;
        // --- Finishing strike ------------------------------------------------------
        foreach(var _ in Ready())yield return null;
        var prey=Spawn("Scavenger",arena+Vector3.forward*3,false);
        yield return null;yield return null;
        prey.enabled=false;
        mob=prey;
        float room=prey.Size+reach*.7f;
        int top=prey.Life.maxHealth;
        void Stand(float distance,float turn=0)
        {
            PlacePlayer(arena,turn);
            prey.transform.SetPositionAndRotation(arena+Vector3.forward*distance,Quaternion.Euler(0,180,0));
            Physics.SyncTransforms();
        }
        IEnumerable Break(int life)
        {
            // Through the real path: an ordinary hit that fills the meter.
            foreach(var _ in Run(Rest()))yield return null;
            Stand(room);
            while(prey.posture.Broken)yield return null;
            // A creature that has just recovered cannot be broken again at once.
            foreach(var _ in Wait(.75f))yield return null;
            prey.Life.ConfigureState(5000,5000,false);
            for(int tries=0;tries<3 && !prey.posture.Broken;tries++)
            {
                prey.posture.Add(prey.posture.maximum-prey.posture.Value-1,prey.transform.position);
                foreach(var _ in Strike())yield return null;
                foreach(var _ in Run(Rest()))yield return null;
            }
            prey.Life.ConfigureState(top,life,false);
        }
        // Sections 19-20 (super pass): a broken body can be finished at any health. The finishing strike deals critical
        // damage once at impact and kills only through that damage; the player is immune to hits from commitment to the
        // end of the strike; the step in is along the line faced and never turns the view.
        int low=Mathf.FloorToInt(top*rules.executeHealth);
        bool IsFinisher()=>c.Attack!=null && c.Attack.context==AttackContext.Execution && c.Attack.id==finisher.id;
        Stand(room);
        prey.Life.ConfigureState(top,low,false);
        Check(!prey.posture.Broken && c.Finishable()==null && !c.Execute() && c.Attack==null,"nearly dead but standing firm: no finishing strike");
        foreach(var _ in Break(top))yield return null;
        Check(prey.posture.Broken && prey.State==HuntState.Stagger && c.Finishable()==prey && c.CanExecute,"broken at full health: the finishing strike is offered (no health line)");
        prey.Life.ConfigureState(top,low,false);
        Check(c.Finishable()==prey && c.CanExecute,"broken and nearly dead, in front and in reach: the finishing strike is offered");
        Stand(room,180);
        bool behind=c.Finishable()==null;
        Stand(prey.Size+rules.executeRange+c.ExecuteApproach(prey)+.5f);
        bool distant=c.Finishable()==null && !c.Execute();
        Stand(room);
        var slab=GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.transform.position=arena+Vector3.forward*(room*.5f)+Vector3.up*1.2f;
        slab.transform.localScale=new Vector3(2,2.4f,.04f);
        Physics.SyncTransforms();
        bool hidden=c.Finishable()==null;
        Object.DestroyImmediate(slab);
        Physics.SyncTransforms();
        prey.data.executable=false;
        bool exempt=c.Finishable()==null && !c.Execute();
        prey.data.executable=true;
        Check(behind && distant && hidden && exempt,$"not offered from behind the player ({behind}), out of reach ({distant}), through a wall ({hidden}) or against a creature marked as not finishable ({exempt})");
        // Committed: hits are refused through the ordinary damage path, and the view is left alone.
        foreach(var _ in Run(Rest()))yield return null;
        Stand(room);
        if(!prey.posture.Broken)foreach(var _ in Break(top))yield return null;
        prey.Life.ConfigureState(1000,1000,false);
        Stand(room);
        yield return null;
        var stood=p.transform.position;
        var gaze=lens.transform.rotation;
        float had=c.Stamina,opens=prey.posture.Until;
        bool begun=c.Execute();
        Check(begun && IsFinisher() && c.Victim==prey && Mathf.Approximately(c.Stamina,had-finisher.stamina*c.Held.stamina) && (p.transform.position-stood).magnitude<.02f &&
            Quaternion.Angle(gaze,lens.transform.rotation)<.1f && prey.posture.Until-Mathf.Max(opens,Time.time)<=rules.executeHold+.01f,
            "the finishing strike starts from where the player stands, costs stamina, leaves the camera alone and holds the break only briefly");
        yield return null;yield return null;
        vitals=hp.CurrentHealth;
        int refused=c.ImmuneRefused;
        Hit();
        yield return null;
        Check(c.ExecutionImmune && hp.CurrentHealth==vitals && IsFinisher() && c.Victim==prey && c.ImmuneRefused==refused+1 && c.Phase!=CombatPhase.Hit,
            "a hit during the finishing strike is refused: no damage, no flinch, the strike carries on");
        began=Time.time;
        while(IsFinisher() && Time.time-began<3)
        {
            if(Quaternion.Angle(gaze,lens.transform.rotation)>.1f)gaze=Quaternion.identity;
            yield return null;
        }
        bool viewKept=gaze!=Quaternion.identity;
        Check(c.Executions==1 && !prey.Life.IsDead && c.LastExecutionDamage>0 && prey.Life.CurrentHealth==1000-c.LastExecutionDamage && c.Victim==null && viewKept,
            $"a healthy creature survives its finishing strike: {c.LastExecutionDamage} critical damage once, {prey.Life.CurrentHealth}/1000 left, view never turned");
        vitals=hp.CurrentHealth;
        Hit();
        yield return null;
        Check(!c.ExecutionImmune && hp.CurrentHealth<vitals,"after the strike completes the player can be hurt again");
        // A finishing strike that does not reach does nothing.
        foreach(var _ in Break(low))yield return null;
        Stand(room);
        yield return null;
        begun=c.Execute();
        yield return null;
        prey.transform.position=arena+Vector3.forward*6;
        Physics.SyncTransforms();
        while(c.Attack!=null && c.Attack.context==AttackContext.Execution)yield return null;
        Check(begun && !prey.Life.IsDead && c.Executions==1 && c.Victim==null && c.LastEnd==ExecutionEnd.Misaligned,"the creature is never pulled in: a finishing strike that does not reach deals nothing and lets go");
        // And the one that reaches a nearly dead creature: it dies of the damage.
        foreach(var _ in Break(low))yield return null;
        Stand(room);
        yield return null;
        int confirmed=c.Confirmed;
        begun=c.Execute();
        Debug.Log($"III finish begun {begun} broken {prey.posture.Broken} life {prey.Life.CurrentHealth}/{prey.Life.maxHealth} can {c.CanExecute} t {Time.time:F1}");
        bool shot=false;
        float longest=0;
        began=Time.time;
        int before=prey.Life.CurrentHealth;
        while(c.Attack!=null && c.Attack.context==AttackContext.Execution)
        {
            if(!shot && c.Progress>=c.Attack.active.x){shot=true;Shot(family+"Finisher");Snap("Clash_"+family+"Finisher");}
            longest=Time.time-began;
            yield return null;
        }
        Check(begun && c.Executions==2 && c.Confirmed==confirmed+1 && c.Victim==null && longest<=1.25f && prey.Life.IsDead==(c.LastExecutionDamage>=before) && prey.Life.IsDead,
            $"the finishing strike that connects deals its damage once ({c.LastExecutionDamage} against {before}) and the creature dies of it: {longest:F2}s");
        yield return null;
        Check(c.Finishable()==null && !c.Execute(),"nothing is left to finish");
        Object.Destroy(prey.gameObject);
        hp.ConfigureState(100,100,false);
    }
}
