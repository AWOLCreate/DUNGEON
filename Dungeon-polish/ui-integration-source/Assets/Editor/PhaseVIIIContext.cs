using UnityEngine;
using System.Collections;
using System.Linq;
using StarterAssets;

// Milestone 7: directional and contextual strikes, driven through the real motor in Play Mode.
public static partial class PhaseIIITest
{
    public static void Context()=>Begin("context",CombatLabBuild.Scene);
    public static void ContextBlade()=>Begin("contextblade",CombatLabBuild.Scene);
    static StarterAssetsInputs pad;
    static FirstPersonController legs;
    static CharacterController shell;
    static float shortest,tallest,rise,peak;
    static int slid;
    static bool landing;
    static IEnumerable Run(IEnumerator job){while(job.MoveNext())yield return null;}
    static IEnumerator Settle(float stamina=70)
    {
        pad.MoveInput(Vector2.zero);
        while(c.Attack!=null || !c.CanInteract)yield return null;
        while(c.Stamina<stamina)yield return null;
    }
    static Health Target(Vector3 local,Vector3 size)
    {
        var dummy=new GameObject("Context target");
        var life=dummy.AddComponent<Health>();
        life.ConfigureState(1000,1000,false);
        // Never start inside the player's own capsule.
        local.z=Mathf.Max(local.z,shell.radius+size.z*.5f+.03f);
        dummy.transform.SetPositionAndRotation(p.transform.TransformPoint(local),p.transform.rotation);
        dummy.AddComponent<BoxCollider>().size=size;
        Physics.SyncTransforms();
        return life;
    }
    static int Power=>(c.Weapon?c.Weapon.damage:11)+p.RunBonus+bag.DamageBonus;
    // Follows the strike in progress to its end and judges what it touched.
    static IEnumerator Follow(string name,Health target,Vector3? chase=null,bool shot=true)
    {
        var attack=c.Attack;
        if(attack==null){Check(false,name+" did not start");yield break;}
        int start=c.Confirmed;
        bool taken=false;
        float floor=p.transform.position.y;
        shortest=tallest=shell.height;rise=peak=0;slid=0;
        var limit=CombatTuning.Live.Limit(attack);
        while(c.Attack==attack)
        {
            if(c.Phase==CombatPhase.Active)peak=Mathf.Max(peak,c.Momentum);
            shortest=Mathf.Min(shortest,shell.height);tallest=Mathf.Max(tallest,shell.height);
            rise=Mathf.Max(rise,p.transform.position.y-floor);
            if(legs.Sliding)slid++;
            if(chase.HasValue && target)
            {
                target.transform.SetPositionAndRotation(p.transform.TransformPoint(chase.Value),p.transform.rotation);
                Physics.SyncTransforms();
            }
            if(shot && !taken && c.Progress>=.46f)
            {
                taken=true;
                var center=p.transform.position+Vector3.up*(attack.context==AttackContext.Slide?.6f:attack.context==AttackContext.Crouch?.8f:1.0f);
                CombatLabCheck.Capture(p.playerCamera,"Hunt/Ctx_"+name,center,112,1.45f);
                CombatLabCheck.Capture(p.playerCamera,"Hunt/Ctx_"+name+"_Front",center,160,1.45f);
            }
            yield return null;
        }
        landing=false;
        for(int i=0;i<3;i++){landing|=c.Phase==CombatPhase.Landing;if(!landing)yield return null;}
        if(!target)yield break;
        int dealt=1000-target.CurrentHealth;
        int low=Mathf.RoundToInt(Power*attack.damageScale),high=Mathf.RoundToInt(Power*attack.damageScale*(1+limit.x));
        Check(c.Confirmed==start+1 && dealt>=low && dealt<=high && peak<=1,
            $"{name} one contact along its path, damage {dealt} within {low}-{high}, momentum {peak:F2}");
        target.gameObject.SetActive(false);
    }
    static IEnumerator ContextRun(bool blade)
    {
        p.GetComponent<ThirdPersonAnimationTest>().SetThirdPerson(true);
        pad=p.GetComponent<StarterAssetsInputs>();
        legs=p.GetComponent<FirstPersonController>();
        shell=p.GetComponent<CharacterController>();
        var rules=CombatTuning.Live;
        var origin=new Vector3(0,.12f,-16);
        var body=new Vector3(.72f,1.34f,.34f);
        float reach=blade?1.21f:.75f;
        if(blade)
        {
            var sword=Object.FindObjectsByType<LootItem>().First(x=>x.definition && x.definition.weapon==WeaponClass.Sword);
            Check(bag.Collect(sword) && bag.Equip(0,GearSlot.MainHand),"sword equipped");
            while(!c.Weapon || !c.CanInteract)yield return null;
        }
        else
        {
            // Stable sector choice.
            Check(CombatTuning.Sector(new Vector2(.2f,.1f),AttackDirection.None,.5f,14)==AttackDirection.None,"dead zone selects nothing");
            Check(CombatTuning.Sector(Vector2.right,AttackDirection.None,.5f,14)==AttackDirection.Right &&
                  CombatTuning.Sector(Vector2.left,AttackDirection.None,.5f,14)==AttackDirection.Left &&
                  CombatTuning.Sector(Vector2.up,AttackDirection.None,.5f,14)==AttackDirection.High &&
                  CombatTuning.Sector(Vector2.down,AttackDirection.None,.5f,14)==AttackDirection.Low,"four sectors");
            var drift=new Vector2(Mathf.Cos(55*Mathf.Deg2Rad),Mathf.Sin(55*Mathf.Deg2Rad));
            var past=new Vector2(Mathf.Cos(64*Mathf.Deg2Rad),Mathf.Sin(64*Mathf.Deg2Rad));
            Check(CombatTuning.Sector(drift,AttackDirection.Right,.5f,14)==AttackDirection.Right &&
                  CombatTuning.Sector(drift,AttackDirection.None,.5f,14)==AttackDirection.High &&
                  CombatTuning.Sector(past,AttackDirection.Right,.5f,14)==AttackDirection.High,"hysteresis holds a chosen side, then lets go");
            Check(rules.priority.Length==12 && rules.priority.Distinct().Count()==12 &&
                System.Array.IndexOf(rules.priority,AttackContext.Slide)<System.Array.IndexOf(rules.priority,AttackContext.Air) &&
                System.Array.IndexOf(rules.priority,AttackContext.Sprint)<System.Array.IndexOf(rules.priority,AttackContext.Backpedal),"configured priority order");
        }
        var style=c.Style;
        Check(style.moves!=null && style.moves.Length==20 && style.moves.All(m=>m.Valid) && style.moves.Select(m=>m.id).Distinct().Count()==20,"twenty valid contextual strikes");
        Check(style.moves.All(m=>DungeonGait.HasPose("Down_"+m.clip) && DungeonGait.HasPose("High_"+m.clip)) &&
              style.moves.All(m=>style.Find(m.id)==m),"aim variants and lookup by id");
        // --- Standing lines -------------------------------------------------
        PlacePlayer(origin);
        for(int i=0;i<4;i++)yield return null;
        Check(c.Request(false) && c.Attack.id==(blade?"dungeon.Cut":"dungeon.Jab") && c.Direction==AttackDirection.None && c.Context==AttackContext.Standing,"neutral press opens the combination");
        foreach(var _ in Run(Settle()))yield return null;
        string[] lines=blade?new[]{"SlashL","SlashR","Chop","Undercut","Stab"}:new[]{"LeadHook","RightHook","Overhand","BodyShot","Straight"};
        for(int i=0;i<lines.Length;i++)
        {
            var side=(AttackDirection)(i+1);
            foreach(var _ in Run(Settle(60)))yield return null;
            PlacePlayer(origin);
            yield return null;
            var target=Target(new Vector3(0,.96f,reach),body);
            float before=c.Stamina;
            c.Aim(side);
            bool began=c.Request(false);
            Check(began && c.Attack.id=="dungeon."+lines[i] && c.Direction==side && c.ComboIndex==0 &&
                Mathf.Approximately(c.Stamina,before-c.Attack.stamina),$"direction {side} selects {lines[i]} and is charged once");
            foreach(var _ in Run(Follow(lines[i],target)))yield return null;
        }
        // A buffered continuation may change its line but keeps its place in the combination.
        foreach(var _ in Run(Settle()))yield return null;
        Check(c.Request(false),"opener");
        while(c.Attack!=null && c.Progress<.3f)yield return null;
        c.Aim(AttackDirection.High);
        var opener=c.Attack;
        Check(c.Request(false) && c.Buffered,"direction buffered");
        while(c.Attack==opener)yield return null;
        Check(c.Attack!=null && c.Attack.id==(blade?"dungeon.Chop":"dungeon.Overhand") && c.ComboIndex==1,"continuation takes the buffered line");
        foreach(var _ in Run(Settle()))yield return null;
        // --- Repositioning --------------------------------------------------
        var steps=new (Vector2 stick,string box,string edge,string label)[]{
            (Vector2.down,"RetreatJab","RetreatCut","backpedal"),
            (Vector2.left,"StepHookL","StepSweepL","strafe left"),
            (Vector2.right,"StepHookR","StepSweepR","strafe right"),
            (new Vector2(-1,-1).normalized,"RetreatJab","RetreatCut","back diagonal"),
            (new Vector2(1,1).normalized,"StepHookR","StepSweepR","forward diagonal"),
            (Vector2.up,"Jab","Cut","walking forward")};
        foreach(var step in steps)
        {
            foreach(var _ in Run(Settle(60)))yield return null;
            PlacePlayer(origin);
            pad.MoveInput(step.stick);
            for(int i=0;i<16;i++)yield return null;
            string expected=blade?step.edge:step.box;
            var chase=new Vector3(0,.96f,reach-.08f);
            var target=step.stick==Vector2.up?null:Target(chase,body);
            Check(c.Request(false) && c.Attack.clip==expected && !c.Rushing,$"{step.label} selects {expected} at {shell.velocity.magnitude:F1} m/s");
            var held=c.Attack;
            if(step.stick==Vector2.left)
            {
                // The accepted strike is not re-read when the feet change their mind.
                pad.MoveInput(Vector2.right);
                for(int i=0;i<5;i++)yield return null;
                Check(c.Attack==held,"context held after acceptance");
            }
            foreach(var _ in Run(Follow(expected,target,chase,step.stick.x==0 || step.stick.y==0)))yield return null;
        }
        // Carried weight only matters through the speed it actually leaves.
        foreach(var _ in Run(Settle(60)))yield return null;
        float carried=bag.currentWeight;
        bag.currentWeight=bag.MaxWeight*.9f;
        PlacePlayer(origin);
        pad.SprintInput(true);pad.MoveInput(Vector2.up);
        for(int i=0;i<24;i++)yield return null;
        Check(shell.velocity.magnitude<3 && c.Request(false) && !c.Rushing && c.Momentum==0,$"overloaded sprint at {shell.velocity.magnitude:F1} m/s earns no rush");
        bag.currentWeight=carried;
        pad.SprintInput(false);
        foreach(var _ in Run(Settle(80)))yield return null;
        for(int i=0;i<3;i++)yield return null;
        // --- Crouch ---------------------------------------------------------
        PlacePlayer(origin);
        float standing=shell.height;
        legs.CrouchInput(true);
        while(legs.Posture<1)yield return null;
        float crouched=shell.height;
        string lowLight=blade?"LowSweep":"RisingUppercut",lowHeavy=blade?"RisingCut":"RisingPower";
        var lowTarget=blade?Target(new Vector3(0,.3f,1.15f),new Vector3(.6f,.6f,.8f)):Target(new Vector3(0,.96f,.58f),new Vector3(.72f,1.34f,.3f));
        float spent=c.Stamina;
        Check(c.Request(false) && c.Attack.clip==lowLight && c.Context==AttackContext.Crouch && c.HoldLow &&
            Mathf.Approximately(c.Stamina,spent-c.Attack.stamina),"crouch selects "+lowLight);
        Check(!c.Request(false),"no standing combination out of a low strike");
        legs.CrouchInput(false);
        foreach(var _ in Run(Follow(lowLight,lowTarget)))yield return null;
        Check(crouched<standing-.2f && Mathf.Approximately(shortest,crouched) && Mathf.Approximately(tallest,crouched),"collider stays low for the whole strike");
        for(int i=0;i<12;i++)yield return null;
        Check(!legs.IsLow,"stands once the strike has finished");
        foreach(var _ in Run(Settle()))yield return null;
        legs.CrouchInput(true);
        while(legs.Posture<1)yield return null;
        lowTarget=Target(new Vector3(0,.96f,blade?1.1f:.58f),new Vector3(.72f,1.34f,.3f));
        Check(c.Request(true) && c.Attack.clip==lowHeavy && c.ComboIndex<0,"crouch heavy selects "+lowHeavy);
        foreach(var _ in Run(Follow(lowHeavy,lowTarget)))yield return null;
        foreach(var _ in Run(Settle()))yield return null;
        // Overhead clearance.
        var lintel=GameObject.CreatePrimitive(PrimitiveType.Cube);
        lintel.transform.position=p.transform.position+Vector3.up*(crouched+.16f);
        lintel.transform.localScale=new Vector3(2.4f,.2f,2.4f);
        Physics.SyncTransforms();
        yield return null;
        spent=c.Stamina;
        if(blade)
        {
            Check(!legs.Headroom && c.Request(true) && c.Attack.clip=="LowSweep" && c.ComboIndex==0,"without headroom the rising cut gives way to the low sweep");
            foreach(var _ in Run(Follow("LowSweepLintel",null,null,false)))yield return null;
        }
        else Check(!legs.Headroom && !c.Request(false) && !c.Request(true) && c.Attack==null && Mathf.Approximately(c.Stamina,spent),$"rising punches refused without headroom, nothing charged (low {legs.IsLow} headroom {legs.Headroom} height {shell.height:F2}/{standing:F2} clip {c.Attack?.clip} stamina {spent:F1}>{c.Stamina:F1})");
        legs.CrouchInput(false);
        for(int i=0;i<10;i++)yield return null;
        Check(legs.IsLow && legs.HeadBlocked,$"still held low under the lintel (low {legs.IsLow} blocked {legs.HeadBlocked} at {p.transform.position} lintel {lintel.transform.position})");
        lintel.SetActive(false);
        Physics.SyncTransforms();
        while(legs.IsLow || legs.Posture>0)yield return null;
        // --- Slide ----------------------------------------------------------
        string slide=blade?"SlideCut":"SlideKick";
        for(int pass=0;pass<2;pass++)
        {
            foreach(var _ in Run(Settle(80)))yield return null;
            PlacePlayer(origin);
            pad.SprintInput(true);pad.MoveInput(Vector2.up);
            for(int i=0;i<22;i++)yield return null;
            legs.CrouchInput(true);
            yield return null;yield return null;
            Check(legs.Sliding,"slide entered at "+shell.velocity.magnitude.ToString("F1")+" m/s");
            var target=pass==0?null:Target(new Vector3(0,.5f,2.67f),new Vector3(.72f,1,.34f));
            spent=c.Stamina;
            bool began=pass==0?c.Request(false):c.Request(true);
            Check(began && c.Attack.clip==slide && c.Context==AttackContext.Slide && !c.Rushing && c.ComboIndex==0 &&
                Mathf.Approximately(c.Stamina,spent-c.Attack.stamina),(pass==0?"slide selects ":"held press in a slide still throws ")+slide);
            Check(c.Momentum>0 && c.Momentum<=1 && c.PostureScale<=1+rules.slide.y+.001f,$"slide momentum {c.Momentum:F2} bounded, posture x{c.PostureScale:F2}");
            legs.CrouchInput(false);
            foreach(var _ in Run(Follow(slide,target,null,pass==1)))yield return null;
            Check(slid>=3 && Mathf.Approximately(tallest,crouched),$"slide kept for {slid} frames and collider stayed low");
            pad.SprintInput(false);
            foreach(var _ in Run(Settle()))yield return null;
            while(legs.IsLow || legs.Posture>0)yield return null;
        }
        // --- Air ------------------------------------------------------------
        string airLight=blade?"DownStrike":"DivePunch",airHeavy=blade?"AirCleave":"AirSmash";
        foreach(var _ in Run(Settle(90)))yield return null;
        PlacePlayer(origin);
        for(int i=0;i<4;i++)yield return null;
        var high=Target(new Vector3(0,.9f,blade?1.05f:.72f),new Vector3(.9f,1.7f,.5f));
        pad.JumpInput(true);
        while(shell.isGrounded)yield return null;
        while(shell.velocity.y>1.5f)yield return null;
        spent=c.Stamina;
        Check(c.Airborne && c.Request(false) && c.Attack.clip==airLight && c.Context==AttackContext.Air &&
            Mathf.Approximately(c.Stamina,spent-c.Attack.stamina),"airborne press selects "+airLight);
        Check(!c.Request(false),"no second strike queued in the air");
        foreach(var _ in Run(Follow(airLight,high)))yield return null;
        bool paid=landing;
        for(int i=0;i<20 && !paid;i++){paid|=c.Phase==CombatPhase.Landing;yield return null;}
        Check(rise<.2f && shell.isGrounded && paid,$"gravity kept (rose {rise:F2} m after the press) and landing recovery paid");
        Check(c.Movement<1 || c.Phase!=CombatPhase.Landing,"landing slows the feet");
        foreach(var _ in Run(Settle(90)))yield return null;
        // A long fall: one strike only, and the bonus stops at its limit.
        PlacePlayer(origin+Vector3.up*14);
        for(int i=0;i<5;i++)yield return null;
        spent=c.Stamina;
        Check(c.Airborne && c.Request(true) && c.Attack.clip==airHeavy && c.ComboIndex<0,"falling heavy press selects "+airHeavy);
        var first=c.Attack;
        float cost=first!=null?first.stamina:0;
        float top=0;
        while(c.Attack==first && first!=null){top=Mathf.Max(top,c.Momentum);yield return null;}
        bool still=!shell.isGrounded;
        float left=c.Stamina;
        bool again=c.Request(false) || c.Request(true);
        Check(still && !again && c.Attack==null && Mathf.Approximately(c.Stamina,left) && left>=spent-cost && left<=spent-cost+5,$"one aerial strike per fall, nothing more charged (airborne {still} again {again} clip {c.Attack?.clip} stamina {spent:F1}>{left:F1}>{c.Stamina:F1} y {p.transform.position.y:F2})");
        Check(top>0 && top<=1,$"falling speed converts to at most the configured bonus ({top:F2} of {rules.aerial.x:P0})");
        while(!shell.isGrounded)yield return null;
        paid=false;
        for(int i=0;i<20 && !paid;i++){paid|=c.Phase==CombatPhase.Landing;yield return null;}
        Check(paid,"landing recovery paid after a strike that ended in the air");
        foreach(var _ in Run(Settle(60)))yield return null;
        for(int i=0;i<8;i++)yield return null;
        Check(c.Request(false) && c.Context==AttackContext.Standing,"ordinary strikes return on the ground");
        foreach(var _ in Run(Settle(90)))yield return null;
        // Falling heavy against a target: damage stays inside the aerial limit.
        PlacePlayer(origin);
        for(int i=0;i<4;i++)yield return null;
        high=Target(new Vector3(0,.9f,blade?1.05f:.72f),new Vector3(.9f,1.7f,.5f));
        pad.JumpInput(true);
        while(shell.isGrounded)yield return null;
        while(shell.velocity.y>4.2f)yield return null;
        Check(c.Request(true) && c.Attack.clip==airHeavy,"jumping heavy selects "+airHeavy);
        foreach(var _ in Run(Follow(airHeavy,high)))yield return null;
        foreach(var _ in Run(Settle()))yield return null;
    }
}
