using UnityEngine;
using System.Collections;
using System.Linq;
using System.Reflection;
using StarterAssets;

// Milestone 8: quicksteps, perfect dodges, strikes out of a step, feints, morphs, charged heavies and cancel windows.
// Everything goes through the real controller and motor in Play Mode; hits on the player are real CombatImpacts.
public static partial class PhaseIIITest
{
    public static void Evasion()=>Begin("evasion",CombatLabBuild.Scene);
    public static void EvasionBlade()=>Begin("evasionblade",CombatLabBuild.Scene);
    public static void Commit()=>Begin("commit",CombatLabBuild.Scene);
    public static void CommitBlade()=>Begin("commitblade",CombatLabBuild.Scene);
    static readonly MethodInfo refill=typeof(CombatController).GetMethod("ResetReserves",BindingFlags.NonPublic|BindingFlags.Instance);
    static readonly Vector3 arena=new(0,.12f,-16);
    static readonly Vector3 torso=new(.72f,1.34f,.34f);
    // Test time is short: put the reserves back rather than wait for them.
    static IEnumerator Rest()
    {
        pad.MoveInput(Vector2.zero);
        pad.SprintInput(false);
        c.SetGuardInput(false);
        c.Release();
        while(c.Attack!=null || !c.CanInteract)yield return null;
        refill.Invoke(c,null);
        while(!c.CanDodge)yield return null;
    }
    static void Shot(string name,float height=1)
    {
        var center=p.transform.position+Vector3.up*height;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Evs_"+name,center,112,1.45f);
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Evs_"+name+"_Front",center,160,1.45f);
    }
    static IEnumerator Arm(bool blade)
    {
        p.GetComponent<ThirdPersonAnimationTest>().SetThirdPerson(true);
        pad=p.GetComponent<StarterAssetsInputs>();
        legs=p.GetComponent<FirstPersonController>();
        shell=p.GetComponent<CharacterController>();
        if(!blade)yield break;
        var sword=Object.FindObjectsByType<LootItem>().First(x=>x.definition && x.definition.weapon==WeaponClass.Sword);
        // By item, not by slot: the pack may already hold other things.
        var kind=sword.definition;
        bool got=bag.Collect(sword);
        int at=bag.items.FindLastIndex(i=>i.definition==kind);
        Check(got && at>=0 && bag.Equip(at,GearSlot.MainHand),"sword equipped");
        while(!c.Weapon || !c.CanInteract)yield return null;
    }
    // Follows the strike in progress to its end: exactly one contact for exactly the expected damage.
    static IEnumerator Land(string name,Health target,int expected,Vector3? chase=null,bool shot=true)
    {
        var attack=c.Attack;
        if(attack==null){Check(false,name+" did not start");yield break;}
        int start=c.Confirmed,sequence=c.Sequence;
        bool taken=false;
        while(c.Attack==attack && c.Sequence==sequence)
        {
            if(chase.HasValue)
            {
                target.transform.SetPositionAndRotation(p.transform.TransformPoint(chase.Value),p.transform.rotation);
                Physics.SyncTransforms();
            }
            if(shot && !taken && c.Progress>=.46f){taken=true;Shot(name);}
            yield return null;
        }
        int dealt=1000-target.CurrentHealth;
        Check(c.Confirmed==start+1 && dealt==expected,$"{name} one contact for {dealt}, expected {expected}");
        target.gameObject.SetActive(false);
    }
    static IEnumerator EvasionRun(bool blade)
    {
        foreach(var _ in Run(Arm(blade)))yield return null;
        var rules=CombatTuning.Live;
        var style=c.Style;
        string family=blade?"Sword":"Box";
        float reach=blade?1.21f:.75f;
        float total=rules.dodgeSeconds+rules.dodgeRecovery;
        var evasive=style.moves.Where(m=>m.context==AttackContext.Evasive).ToArray();
        var counter=style.Resolve(AttackContext.PerfectDodge,false);
        Check(evasive.Length==4 && evasive.All(m=>m.Valid) && evasive.Select(m=>m.direction).Distinct().Count()==4 && counter!=null && counter.Valid,
            "four strikes out of a step and one counter, all with authored clips");
        Check(new[]{"F","B","L","R"}.All(s=>DungeonGait.HasPose(family+"Dodge"+s)) && DungeonGait.HasPose(family+"Feint") &&
            DungeonGait.HasPose(style.heavy.clip+"Charge"),"step, feint and charge clips present");
        Check(rules.dodgeInvulnerable.y-rules.dodgeInvulnerable.x>=.1f && rules.dodgeInvulnerable.y-rules.dodgeInvulnerable.x<=.16f &&
            rules.dodgeInvulnerable.y<rules.dodgeSeconds && rules.perfectDodge>=.12f && rules.perfectDodge<=.18f,"windows inside the suggested ranges");

        // --- Displacement through the motor --------------------------------
        var sticks=new (string name,Vector2 stick,string clip)[]{("forward",Vector2.up,"F"),("back",Vector2.down,"B"),("left",Vector2.left,"L"),
            ("right",Vector2.right,"R"),("forward-right",new Vector2(1,1),"F"),("back-left",new Vector2(-1,-1),"B"),("neutral",Vector2.zero,"B")};
        foreach(var (name,stick,clip) in sticks)
        {
            foreach(var _ in Run(Rest()))yield return null;
            PlacePlayer(arena);
            for(int i=0;i<3;i++)yield return null;
            var from=p.transform.position;
            float before=c.Stamina,open=0,longest=0,top=0;
            bool began=c.Dodge(stick);
            Check(began && c.Phase==CombatPhase.Dodge && Mathf.Approximately(c.Stamina,before-rules.dodgeCost) && c.ExtraPose==family+"Dodge"+clip,
                $"step {name} accepted, charged once, plays {family}Dodge{clip}");
            float started=Time.time;
            bool taken=false,jumped=false;
            pad.JumpInput(true);
            while(c.Phase==CombatPhase.Dodge)
            {
                if(c.Invulnerable)open+=Time.deltaTime;
                var prior=p.transform.position;
                yield return null;
                top=Mathf.Max(top,Vector3.ProjectOnPlane(p.transform.position-prior,Vector3.up).magnitude);
                jumped|=p.transform.position.y>from.y+.2f;
                if(!taken && Time.time-started>=.12f && (name=="left" || name=="back" || name=="forward")){taken=true;Shot("Dodge"+clip);}
            }
            pad.JumpInput(false);
            longest=Time.time-started;
            var moved=p.transform.InverseTransformVector(p.transform.position-from);
            var want=stick.sqrMagnitude<.01f?Vector2.down:stick.normalized;
            float length=Mathf.Lerp(rules.dodgeDistance,rules.dodgeBack,Mathf.Clamp01(-want.y));
            float off=Vector2.Angle(new Vector2(moved.x,moved.z),want);
            Check(Mathf.Abs(new Vector2(moved.x,moved.z).magnitude-length)<.2f && off<6 && Mathf.Abs(moved.y)<.05f && !jumped,
                $"step {name} travelled {new Vector2(moved.x,moved.z).magnitude:F2} m of {length:F2}, {off:F1} deg off line, feet stayed down");
            Check(open>=.09f && open<=.17f && open<longest*.5f && Mathf.Abs(longest-total)<.07f && top<.75f,
                $"step {name} lasts {longest:F2}s, passes hits for {open:F2}s of it, longest frame move {top:F2} m");
        }

        // --- Obstacles ------------------------------------------------------
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=arena+new Vector3(0,1,1.2f);
        wall.transform.localScale=new Vector3(4,3,.3f);
        var body=new GameObject("Evasion bystander").AddComponent<Health>();
        body.transform.position=arena+new Vector3(-1.3f,.95f,0);
        body.gameObject.AddComponent<BoxCollider>().size=new Vector3(.5f,1.9f,.5f);
        Physics.SyncTransforms();
        for(int i=0;i<3;i++)yield return null;
        c.Dodge(Vector2.up);
        while(c.Phase==CombatPhase.Dodge)yield return null;
        Check(p.transform.position.z<arena.z+1.05f-shell.radius+.08f && p.transform.position.z>arena.z+.3f,
            $"a wall 1.05 m ahead stops the step at {p.transform.position.z-arena.z:F2} m (body radius {shell.radius:F2})");
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        for(int i=0;i<3;i++)yield return null;
        c.Dodge(Vector2.left);
        while(c.Phase==CombatPhase.Dodge)yield return null;
        Check(p.transform.position.x>arena.x-1.05f+shell.radius-.08f && p.transform.position.x<arena.x-.2f,$"a body 1.05 m to the side stops the step at {arena.x-p.transform.position.x:F2} m");
        wall.SetActive(false);body.gameObject.SetActive(false);

        // --- No chaining, no steps from the air, a crouch or an empty tank -----
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        for(int i=0;i<3;i++)yield return null;
        c.Dodge(Vector2.right);
        bool during=c.Dodge(Vector2.left);
        while(c.Phase==CombatPhase.Dodge)yield return null;
        bool after=c.Dodge(Vector2.left);
        float waited=Time.time;
        while(!c.CanDodge)yield return null;
        Check(!during && !after && Time.time-waited>=rules.dodgeCooldown-.07f && c.Dodges==sticks.Length+3,
            $"no second step during or straight after one; next allowed {Time.time-waited:F2}s later");
        foreach(var _ in Run(Rest()))yield return null;
        pad.JumpInput(true);
        for(int i=0;i<6;i++)yield return null;
        pad.JumpInput(false);
        bool flying=c.Airborne && !c.Dodge(Vector2.left);
        while(c.Airborne)yield return null;
        legs.CrouchInput(true);
        while(legs.Posture<.99f)yield return null;
        bool crouched=!c.Dodge(Vector2.left);
        legs.CrouchInput(false);
        while(legs.IsLow)yield return null;
        foreach(var _ in Run(Rest()))yield return null;
        for(int i=0;i<50;i++)c.SprintStep(.25f);
        bool empty=c.Stamina<rules.dodgeCost && !c.Dodge(Vector2.left);
        Check(flying && crouched && empty,"refused in the air, in a crouch and without stamina");

        // --- What passes through and what earns the reward ------------------
        var actor=new GameObject("Evasion attacker").transform;
        var strike=new MonsterStrike{damage=9,id="test"};
        void Hit()=>hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,strike.id,"trial",9,0,0,strike,-p.transform.forward));
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        actor.position=arena+Vector3.forward*2;
        for(int i=0;i<3;i++)yield return null;
        int health=hp.CurrentHealth,slips=c.PerfectDodges;
        Hit();
        Check(hp.CurrentHealth<health,"a hit lands on a player who is not stepping");
        foreach(var _ in Run(Rest()))yield return null;
        health=hp.CurrentHealth;
        c.Dodge(Vector2.left);
        yield return null;yield return null;
        bool open2=c.Invulnerable;
        Hit();Hit();
        Check(open2 && hp.CurrentHealth==health && c.PerfectDodges==slips+1 && c.CounterUntil>Time.time && c.Evaded>=2,
            "a strike inside the window passes through and is rewarded once");
        // The counter is offered, never thrown for the player.
        var prey=Target(new Vector3(0,.96f,reach),torso);
        while(c.Phase==CombatPhase.Dodge)yield return null;
        for(int i=0;i<3;i++)yield return null;
        Check(c.Attack==null && prey.CurrentHealth==1000,"no counter without a press");
        float bank=c.Stamina;
        Check(c.Request(false) && c.Attack==counter && c.Context==AttackContext.PerfectDodge && Mathf.Approximately(c.Stamina,bank-counter.stamina) &&
            counter.stamina<style.combo[0].stamina && counter.damageScale>style.combo[0].damageScale && c.CounterUntil==0,
            $"a deliberate press inside the window throws {counter.clip}: cheaper and harder than the opener, and the window is spent");
        health=hp.CurrentHealth;
        Hit();
        Check(hp.CurrentHealth<health,"the counter itself can be hit");
        foreach(var _ in Run(Rest()))yield return null;
        prey.gameObject.SetActive(false);
        prey=Target(new Vector3(0,.96f,reach),torso);
        c.Dodge(Vector2.right);
        yield return null;yield return null;
        Hit();
        c.Press();c.Release();
        while(c.Phase==CombatPhase.Dodge)yield return null;
        Check(c.Attack==counter,"a press during the step is held until the step lets go, then becomes the counter");
        foreach(var _ in Run(Land(counter.clip,prey,Mathf.RoundToInt(Power*counter.damageScale),new Vector3(0,.96f,reach))))yield return null;

        // Too late: the window has closed although the step is still under way.
        foreach(var _ in Run(Rest()))yield return null;
        health=hp.CurrentHealth;slips=c.PerfectDodges;
        c.Dodge(Vector2.left);
        for(int i=0;i<7;i++)yield return null;
        bool closed=c.Phase==CombatPhase.Dodge && !c.Invulnerable;
        Hit();
        Check(closed && hp.CurrentHealth<health && c.PerfectDodges==slips && c.Phase==CombatPhase.Hit,
            "a strike after the window lands and interrupts the step");
        // Nothing came: no reward, and a press gives the ordinary strike out of the step.
        foreach(var _ in Run(Rest()))yield return null;
        slips=c.PerfectDodges;
        c.Dodge(Vector2.left);
        yield return null;yield return null;
        health=hp.CurrentHealth;
        hp.ReceiveHit(7,actor.position);
        Check(hp.CurrentHealth==health && c.PerfectDodges==slips && c.CounterUntil==0,"a trap or contact hazard passes through but earns nothing");
        while(c.Phase==CombatPhase.Dodge)yield return null;
        Check(c.PerfectDodges==slips && c.CounterUntil==0 && c.Request(false) && c.Context==AttackContext.Evasive,
            "stepping with nothing to avoid earns no counter");
        foreach(var _ in Run(Rest()))yield return null;

        // --- Strikes out of a step -----------------------------------------
        var routes=new (Vector2 stick,AttackDirection line)[]{(Vector2.left,AttackDirection.Left),(Vector2.right,AttackDirection.Right),
            (Vector2.down,AttackDirection.Low),(Vector2.up,AttackDirection.Thrust)};
        foreach(var (stick,line) in routes)
        {
            foreach(var _ in Run(Rest()))yield return null;
            PlacePlayer(arena);
            for(int i=0;i<3;i++)yield return null;
            var want=evasive.First(m=>m.direction==line);
            var dummy=Target(new Vector3(0,.96f,reach),torso);
            float started=Time.time,had=c.Stamina;
            c.Dodge(stick);
            c.Press();c.Release();
            bool early=c.Attack==null;
            while(c.Phase==CombatPhase.Dodge)
            {
                dummy.transform.SetPositionAndRotation(p.transform.TransformPoint(new Vector3(0,.96f,reach)),p.transform.rotation);
                yield return null;
            }
            float left=Time.time-started;
            Check(early && c.Attack==want && c.Context==AttackContext.Evasive && !c.Invulnerable && left>=rules.evasiveFrom*total-.04f && left<total &&
                Mathf.Approximately(c.Stamina,had-rules.dodgeCost-want.stamina),
                $"step {line} then press throws {want.clip} {left:F2}s into the step, charged once, with no protection carried over");
            foreach(var _ in Run(Land(want.clip,dummy,Mathf.RoundToInt(Power*want.damageScale),new Vector3(0,.96f,reach))))yield return null;
        }
        foreach(var _ in Run(Rest()))yield return null;
        c.Dodge(Vector2.left);
        while(c.Phase==CombatPhase.Dodge)yield return null;
        float gone=Time.time+rules.evasiveWindow+.07f;
        while(Time.time<gone)yield return null;
        Check(c.Request(false) && c.Attack==style.combo[0] && c.Context==AttackContext.Standing,"after the window a press is an ordinary opener");
        foreach(var _ in Run(Rest()))yield return null;
        c.Dodge(Vector2.left);
        c.Press();
        while(c.Phase==CombatPhase.Dodge)yield return null;
        health=hp.CurrentHealth;
        Hit();
        Check(hp.CurrentHealth<health,"a strike out of a step can be hit");
        c.Release();

        // --- Leaving the world ---------------------------------------------
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        for(int i=0;i<20;i++)yield return null;
        var stoodAt=p.transform.position;
        var nowhere=arena+new Vector3(400,3,400);
        bool bottomless=!Physics.Raycast(nowhere,Vector3.down,500);
        health=hp.CurrentHealth;
        PlacePlayer(nowhere);
        float fellAt=Time.time,lowest=nowhere.y;
        while(Time.time<fellAt+6 && (p.transform.position-stoodAt).sqrMagnitude>1)
        {
            lowest=Mathf.Min(lowest,p.transform.position.y);
            yield return null;
        }
        float fellFor=Time.time-fellAt;
        for(int i=0;i<10;i++)yield return null;
        Check(bottomless && (p.transform.position-stoodAt).magnitude<.5f && lowest<stoodAt.y-CombatTuning.Live.rescueDepth+1 && hp.CurrentHealth==health && shell.isGrounded,
            $"a body that falls out of the level is put back where it last stood: fell {stoodAt.y-lowest:F1} m in {fellFor:F1}s, back within {(p.transform.position-stoodAt).magnitude:F2} m, unhurt");

        // --- A real attack from a real monster -----------------------------
        foreach(var _ in Run(Rest()))yield return null;
        hp.ConfigureState(600,600,false);
        PlacePlayer(arena);
        Random.InitState(8);
        mob=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,arena+Vector3.forward*2.4f,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        yield return null;
        int tracked=-1,touched=0,slipped=0,vitals=0,earned=0,missed=0,struck=0,answered=0;
        bool stepped=false,snapped=false;
        float limit=Time.time+16;
        while(Time.time<limit && !(earned>0 && answered>0 && c.Attack==null) && !mob.Life.IsDead)
        {
            var toward=Vector3.ProjectOnPlane(mob.transform.position-p.transform.position,Vector3.up);
            if(c.Attack==null && toward.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(toward);
            if(c.Phase!=CombatPhase.Dodge && c.Attack==null)refill.Invoke(c,null);
            if(mob.Committed && tracked!=mob.attempts)
            {
                tracked=mob.attempts;touched=mob.contacts;slipped=c.PerfectDodges;vitals=hp.CurrentHealth;stepped=false;
            }
            if(mob.Committed && !stepped && mob.State==HuntState.Prepare && mob.AttackTime>=mob.Strike.startup-.035f && c.CanDodge)
                stepped=c.Dodge(Vector2.up);
            if(c.PerfectDodges>slipped && tracked==mob.attempts && earned==0)
            {
                // The strike reached the body inside the window: no damage, and the counter is there to take.
                earned+=mob.contacts>touched && hp.CurrentHealth==vitals?1:0;
                slipped=c.PerfectDodges;
                c.Press();c.Release();
                if(!snapped){snapped=true;Snap("Evs_PerfectDodge");}
            }
            if(c.Attack==counter && answered==0){answered=1;Snap("Evs_Counter");}
            if(!mob.Committed && tracked==mob.attempts && tracked>=0)
            {
                if(stepped && mob.contacts==touched && c.PerfectDodges==slipped)missed++;
                if(mob.contacts>touched && hp.CurrentHealth<vitals)struck++;
                tracked=-2;
            }
            yield return null;
        }
        Debug.Log($"III monster strikes: {earned} slipped inside the window, {missed} stepped clear with no reward, {struck} landed; counter thrown {answered}; monster at {mob.Life.CurrentHealth}");
        Check(earned>=1 && answered==1,"a monster's real strike, stepped into at the last moment, passes through and opens the counter");
        mob.gameObject.SetActive(false);
        hp.ConfigureState(100,100,false);
    }
    static float activeAt,pressure;
    static IEnumerator Track(string name,Health target,int expected)
    {
        activeAt=-1;pressure=0;
        var attack=c.Attack;
        if(attack==null){Check(false,name+" did not start");yield break;}
        int start=c.Confirmed,sequence=c.Sequence;
        bool taken=false;
        while(c.Attack==attack && c.Sequence==sequence)
        {
            if(c.Phase==CombatPhase.Active)
            {
                if(activeAt<0)activeAt=Time.time;
                pressure=Mathf.Max(pressure,c.PostureScale);
            }
            if(!taken && c.Progress>=.46f){taken=true;Shot(name);}
            yield return null;
        }
        int dealt=1000-target.CurrentHealth;
        Check(c.Confirmed==start+1 && dealt==expected,$"{name} one contact for {dealt}, expected {expected}");
        target.gameObject.SetActive(false);
    }
    static IEnumerator CommitRun(bool blade)
    {
        foreach(var _ in Run(Arm(blade)))yield return null;
        var rules=CombatTuning.Live;
        var style=c.Style;
        string family=blade?"Sword":"Box";
        float reach=blade?1.21f:.75f;
        float pace=c.Weapon?c.Weapon.speed:1;
        var at=new Vector3(0,.96f,reach);
        string[] lines=blade?new[]{"SlashL","SlashR","Chop","Undercut","Stab"}:new[]{"LeadHook","RightHook","Overhand","BodyShot","Straight"};
        AttackDefinition Line(int i)=>style.Find("dungeon."+lines[i]);
        bool Open(AttackDirection side){c.Aim(side);return c.Request(false);}
        void Tap(AttackDirection side){c.Aim(side);c.Press();c.Release();}
        void Drain(){for(int i=0;i<300 && c.Stamina>0;i++)c.SprintStep(.1f);}
        var actor=new GameObject("Commit attacker").transform;
        var blow=new MonsterStrike{damage=9,id="test"};
        void Hit()=>hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,blow.id,"trial",9,0,0,blow,-p.transform.forward));
        IEnumerable Ready()
        {
            foreach(var _ in Run(Rest()))yield return null;
            PlacePlayer(arena);
            actor.position=arena+Vector3.forward*2;
            for(int i=0;i<3;i++)yield return null;
        }
        IEnumerable Wait(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        var committed=new[]{style.rushLight,style.rushHeavy}.Concat(style.moves.Where(m=>m.context==AttackContext.Air || m.context==AttackContext.Slide));
        Check(committed.All(m=>(m.interrupt&(Interrupt.Feint|Interrupt.Morph|Interrupt.Dodge|Interrupt.Block))==0) &&
            (style.heavy.interrupt&(Interrupt.Dodge|Interrupt.Block))==0 && (style.heavy.interrupt&Interrupt.Feint)!=0 && style.heavy.charge &&
            style.combo.All(m=>(m.interrupt&(Interrupt.Feint|Interrupt.Morph|Interrupt.Dodge|Interrupt.Block))!=0) &&
            !style.rushHeavy.charge && style.moves.All(m=>!m.charge),
            "rush, slide and air strikes cannot be left; the heavy only by a feint or a morph; light strikes by all four; only the standing heavy charges");

        // --- Feints ---------------------------------------------------------
        foreach(var _ in Ready())yield return null;
        var dummy=Target(at,torso);
        float had=c.Stamina;
        int landed=c.Confirmed;
        Open(AttackDirection.Left);
        yield return null;yield return null;
        var first=c.Attack;
        bool early=c.Progress<first.Commit && c.Progress>0;
        bool feinted=c.Feint();
        Check(early && feinted && c.Attack==null && c.Phase==CombatPhase.Feint && c.ExtraPose==family+"Feint" && c.Feints==1 &&
            Mathf.Approximately(c.Stamina,had-first.stamina-rules.feintCost),$"{first.clip} withdrawn before its commitment point for the strike's cost plus {rules.feintCost}");
        yield return null;yield return null;
        Shot("Feint");
        float back=Time.time;
        while(c.Phase==CombatPhase.Feint)yield return null;
        back=Time.time-back+2f/30;
        foreach(var _ in Wait(.8f))yield return null;
        Check(dummy.CurrentHealth==1000 && c.Confirmed==landed && Mathf.Abs(back-rules.feintRecovery)<.08f,
            $"nothing lands after a feint; recovery {back:F2}s");
        Open(AttackDirection.Left);
        while(c.Progress<c.Attack.Commit)yield return null;
        Check(!c.Feint() && c.Attack==first,"a committed strike cannot be withdrawn");
        foreach(var _ in Run(Land(first.clip,dummy,Mathf.RoundToInt(Power*first.damageScale),null,false)))yield return null;
        foreach(var _ in Ready())yield return null;
        Open(AttackDirection.Left);
        yield return null;yield return null;
        c.Feint();
        c.SetGuardInput(true);
        Check(c.Guarding && c.ExtraPose==null,"a feint returns straight to the guard");
        c.SetGuardInput(false);
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        Open(AttackDirection.Left);
        yield return null;yield return null;
        c.Feint();
        Tap(AttackDirection.Right);
        bool waiting=c.Attack==null && c.Phase==CombatPhase.Feint;
        while(c.Phase==CombatPhase.Feint)yield return null;
        yield return null;
        Check(waiting && c.Attack==Line(1) && c.Direction==AttackDirection.Right,$"a press during the recovery becomes {lines[1]} on the new line when it ends");
        foreach(var _ in Run(Land(lines[1],dummy,Mathf.RoundToInt(Power*Line(1).damageScale),null,false)))yield return null;
        foreach(var _ in Ready())yield return null;
        Open(AttackDirection.Left);
        yield return null;
        Drain();
        Check(c.Stamina<rules.feintCost && !c.Feint() && c.Attack==first,"no feint without the stamina for it");

        // --- Morphs ---------------------------------------------------------
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        had=c.Stamina;
        Open(AttackDirection.Left);
        yield return null;yield return null;
        int sequence=c.Sequence;
        float turned=Time.time;
        Tap(AttackDirection.Low);
        var to=Line(3);
        float entry=first.morphEntry*to.Commit;
        Check(c.Attack==to && c.Morphs==1 && c.Morphed && c.Sequence==sequence+1 && c.Phase==CombatPhase.Startup && Mathf.Approximately(c.Progress,entry) &&
            Mathf.Approximately(c.Stamina,had-first.stamina-rules.morphCost-Mathf.Max(0,to.stamina-first.stamina)),
            $"{first.clip} turned into {to.clip} before commitment, resuming at {entry:F2} of the new strike for {rules.morphCost} extra");
        yield return null;
        Tap(AttackDirection.High);
        Check(c.Attack==to && c.Morphs==1,"one turn per sequence");
        foreach(var _ in Run(Track(to.clip+"Morph",dummy,Mathf.RoundToInt(Power*to.damageScale))))yield return null;
        float needed=(to.active.x-entry)*to.duration/pace;
        Check(activeAt-turned>=needed-.07f,$"the turned strike still winds up: active {activeAt-turned:F2}s after the turn, at least {needed:F2}s");
        foreach(var _ in Ready())yield return null;
        Open(AttackDirection.Left);
        while(c.Progress<c.Attack.Commit)yield return null;
        Tap(AttackDirection.Low);
        Check(c.Attack==first && c.Morphs==1,"no turn after the commitment point");
        foreach(var _ in Ready())yield return null;
        Open(AttackDirection.Left);
        yield return null;yield return null;
        Tap(AttackDirection.Left);
        Check(c.Attack==first && c.Morphs==1,"the same line is not a turn");
        foreach(var _ in Ready())yield return null;
        Open(AttackDirection.Left);
        yield return null;yield return null;
        Drain();
        Tap(AttackDirection.Low);
        Check(c.Attack==first && c.Morphs==1,"no turn without the stamina for it");
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        c.Request(true);
        for(int i=0;i<3;i++)yield return null;
        Tap(AttackDirection.High);
        bool refused=c.Attack==style.heavy && c.Morphs==1;
        Tap(AttackDirection.Low);
        Check(refused && c.Attack==to && c.ComboIndex==0 && c.Morphs==2,$"the heavy turns only into the strikes it lists: {lines[2]} refused, {to.clip} accepted");
        foreach(var _ in Run(Land(to.clip,dummy,Mathf.RoundToInt(Power*to.damageScale),null,false)))yield return null;

        // --- Charged heavies ----------------------------------------------
        var heavy=style.heavy;
        IEnumerable Hold()
        {
            c.Press();
            float until=Time.time+2;
            while(c.Phase!=CombatPhase.Charging && Time.time<until)yield return null;
        }
        foreach(var level in new[]{1,2})
        {
            foreach(var _ in Ready())yield return null;
            dummy=Target(at,torso);
            had=c.Stamina;
            foreach(var _ in Hold())yield return null;
            float frozen=c.Progress,spent=c.Stamina;
            for(int i=0;i<3;i++)yield return null;
            bool held=c.Phase==CombatPhase.Charging && c.Attack==heavy && Mathf.Approximately(c.Progress,frozen) && frozen<heavy.Commit &&
                c.Movement<=rules.chargeMovement+.001f && c.Stamina<spent && spent<had-heavy.stamina+.001f;
            while(c.ChargeLevel<level && c.Phase==CombatPhase.Charging)yield return null;
            float gathered=c.Charge;
            Shot("Charge"+level);
            c.Release();
            var scale=level==2?rules.full:rules.partial;
            Check(held && c.ChargeLevel==level && gathered>=(level==2?rules.chargeFull:rules.chargePartial) && gathered<rules.chargeLimit,
                $"held heavy waits at {frozen:F2}, slows the feet, drains stamina and reaches level {level} after {gathered:F2}s");
            foreach(var _ in Run(Track(heavy.clip+"Charged"+level,dummy,Mathf.RoundToInt(Power*heavy.damageScale*scale.x))))yield return null;
            Check(Mathf.Abs(pressure-(heavy.postureScale>0?heavy.postureScale:1)*scale.y)<.001f,$"posture scale {pressure:F2} at level {level}");
        }
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        c.Press();
        while(c.Attack!=heavy)yield return null;
        c.Release();
        bool never=true;
        var plain=c.Attack;
        int hits=c.Confirmed;
        while(c.Attack==plain){never&=c.Phase!=CombatPhase.Charging;yield return null;}
        Check(never && c.Confirmed==hits+1 && 1000-dummy.CurrentHealth==Mathf.RoundToInt(Power*heavy.damageScale),
            $"released before the wind-up finishes: an ordinary heavy for {1000-dummy.CurrentHealth}");
        dummy.gameObject.SetActive(false);
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        foreach(var _ in Hold())yield return null;
        float longest=0;
        while(c.Phase==CombatPhase.Charging){longest=c.Charge;yield return null;}
        Check(longest<=rules.chargeLimit+.001f && longest>rules.chargeLimit-.08f && c.Attack==heavy && c.ChargeLevel==2,
            $"held to the limit it goes by itself after {longest:F2}s");
        foreach(var _ in Run(Track(heavy.clip+"Limit",dummy,Mathf.RoundToInt(Power*heavy.damageScale*rules.full.x))))yield return null;
        c.Release();
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        foreach(var _ in Hold())yield return null;
        while(c.Stamina>2)c.SprintStep(.1f);
        while(c.Phase==CombatPhase.Charging)yield return null;
        int reached=c.ChargeLevel;
        Check(c.Attack==heavy && c.Stamina<.5f && reached<2,$"out of breath the charge lets go at level {reached}");
        var breath=reached==1?rules.partial:Vector2.one;
        foreach(var _ in Run(Land(heavy.clip,dummy,Mathf.RoundToInt(Power*heavy.damageScale*breath.x),null,false)))yield return null;
        c.Release();
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        foreach(var _ in Hold())yield return null;
        for(int i=0;i<12;i++)yield return null;
        Hit();
        bool broken=c.Attack==null && c.Phase==CombatPhase.Hit && c.ChargeLevel==0 && c.Charge==0;
        foreach(var _ in Wait(.9f))yield return null;
        c.Release();
        yield return null;
        Check(broken && dummy.CurrentHealth==1000 && c.Attack==null,"a hit breaks the charge and nothing is thrown");
        foreach(var _ in Ready())yield return null;
        foreach(var _ in Hold())yield return null;
        for(int i=0;i<12;i++)yield return null;
        had=c.Stamina;
        Check(c.Feint() && c.Phase==CombatPhase.Feint && Mathf.Approximately(c.Stamina,had-rules.feintCost) && c.Charge==0,"a charge can be withdrawn like any wind-up");
        foreach(var _ in Wait(.8f))yield return null;
        Check(dummy.CurrentHealth==1000,"and nothing lands afterwards");
        dummy.gameObject.SetActive(false);
        if(blade)
        {
            foreach(var _ in Ready())yield return null;
            foreach(var _ in Hold())yield return null;
            bool changed=bag.ToggleDraw();
            Check(!changed && c.Phase==CombatPhase.Charging && c.Weapon,"the weapon cannot be put away while it is being charged");
            c.Release();
        }
        foreach(var _ in Ready())yield return null;
        pad.SprintInput(true);pad.MoveInput(Vector2.up);
        for(int i=0;i<16;i++)yield return null;
        c.Press();
        float patience=Time.time+1;
        while(c.Attack==null && Time.time<patience)yield return null;
        var rush=c.Attack;
        bool carried=rush==style.rushHeavy && c.Momentum>0;
        never=true;
        while(c.Attack==rush){never&=c.Phase!=CombatPhase.Charging && c.ChargeLevel==0;yield return null;}
        Check(carried && never,"a sprinting heavy carries momentum and never gathers a charge on top of it");
        c.Release();

        // --- Cancel windows -------------------------------------------------
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        Open(AttackDirection.Left);
        yield return null;yield return null;
        Check(c.Dodge(Vector2.left) && c.Attack==null && c.Phase==CombatPhase.Dodge,"a light wind-up can be stepped out of");
        foreach(var _ in Wait(.8f))yield return null;
        Check(dummy.CurrentHealth==1000,"and the abandoned strike never lands");
        dummy.gameObject.SetActive(false);
        foreach(var _ in Ready())yield return null;
        Open(AttackDirection.Left);
        while(c.Phase!=CombatPhase.Active)yield return null;
        bool mid=!c.Dodge(Vector2.left);
        c.SetGuardInput(true);
        mid&=!c.Guarding && c.Attack==first;
        c.SetGuardInput(false);
        while(c.Progress<first.chain.x)yield return null;
        Check(mid && c.Dodge(Vector2.down),"not during the swing; again once the recovery opens");
        foreach(var _ in Ready())yield return null;
        c.Request(true);
        for(int i=0;i<3;i++)yield return null;
        bool locked=!c.Dodge(Vector2.left);
        c.SetGuardInput(true);
        locked&=!c.Guarding && c.Attack==heavy;
        c.SetGuardInput(false);
        Check(locked,"a heavy cannot be stepped or guarded out of");
        foreach(var _ in Ready())yield return null;
        dummy=Target(at,torso);
        Open(AttackDirection.Left);
        yield return null;yield return null;
        had=c.Stamina;
        c.SetGuardInput(true);
        Check(c.Guarding && c.Attack==null && Mathf.Approximately(c.Stamina,had-rules.feintCost),"guarding out of a wind-up costs what a feint costs");
        foreach(var _ in Wait(.7f))yield return null;
        c.SetGuardInput(false);
        Check(dummy.CurrentHealth==1000,"and the strike never lands");
        dummy.gameObject.SetActive(false);
        foreach(var _ in Ready())yield return null;
        Open(AttackDirection.Left);
        while(c.Progress<first.chain.x)yield return null;
        had=c.Stamina;
        c.SetGuardInput(true);
        Check(c.Guarding && Mathf.Approximately(c.Stamina,had),"late recovery flows into the guard for free");
        c.SetGuardInput(false);

        // --- Monsters watch the wind-up -------------------------------------
        foreach(var _ in Ready())yield return null;
        hp.ConfigureState(900,900,false);
        Random.InitState(31);
        mob=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,arena+Vector3.forward*2.2f,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        yield return null;
        int shown=0,wait=0;
        bool taken=false;
        float limit=Time.time+11;
        while(Time.time<limit && !mob.Life.IsDead)
        {
            var toward=Vector3.ProjectOnPlane(mob.transform.position-p.transform.position,Vector3.up);
            if(c.Attack==null && toward.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(toward);
            if(c.Attack==null)refill.Invoke(c,null);
            if(c.Attack!=null && ++wait>=2)
            {
                c.Feint();
                if(!taken && mob.Wary>0 && mob.State==HuntState.Retreat){taken=true;Snap("Evs_Wary");}
            }
            else if(c.CanInteract && toward.magnitude<2.7f && !mob.Committed && mob.State!=HuntState.Retreat && Open(AttackDirection.Left)){shown++;wait=0;}
            yield return null;
        }
        Debug.Log($"III wind-ups shown {shown}, monster gave ground {mob.Wary} times, fooled {mob.Fooled} times");
        Check(shown>=6 && mob.Wary>=1 && mob.Wary<shown && mob.Fooled>=1 && mob.Fooled<=mob.Wary,
            "a wary monster gives ground to some wind-ups, not all, and counts the ones that never came");
        mob.gameObject.SetActive(false);

        // --- Death ends everything ------------------------------------------
        foreach(var _ in Ready())yield return null;
        Open(AttackDirection.Left);
        yield return null;
        hp.TakeDamage(100000);
        yield return null;
        Check(c.Phase==CombatPhase.Disabled && c.Attack==null && !c.Dodge(Vector2.left) && !c.Feint(),"death clears the strike and refuses every action");
    }
}
