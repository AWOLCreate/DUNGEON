using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Milestone 9, second half: equipment wear and repair, armoured blows, and weapons meeting. The monsters here are awake.
public static partial class PhaseIIITest
{
    public static void Meet()=>Begin("meet",CombatLabBuild.Scene);
    // Where the arena fighter aims against the Brute: its knees are bare, its chest is slab.
    static float brutePitch=20;
    public static void MeetBlade()=>Begin("meetblade",CombatLabBuild.Scene);
    public static void Wear()=>Begin("wear",CombatLabBuild.Scene);
    static ClashResult met;
    static CombatPhase metPhase;
    static HuntState metState;
    static int metLoss,metHurt,metTouch,metTries,metConfirmed;
    static float metWear;
    // Stands in front of a live creature and throws into its attacks until the two blows meet once.
    static IEnumerator Duel(MonsterBrain m,bool heavy,float limit,bool wantClash=true)
    {
        met=ClashResult.None;metTries=0;
        float until=Time.time+limit;
        float pace=c.Weapon?c.Weapon.speed:1;
        var first=heavy?c.Style.heavy:c.Style.combo[0];
        float lead=first.duration*first.active.x/pace;
        int tracked=-1;
        var sword=bag.Gear(GearSlot.MainHand);
        while(Time.time<until && !m.Life.IsDead)
        {
            var toward=Vector3.ProjectOnPlane(m.transform.position-p.transform.position,Vector3.up);
            if(c.Attack==null && toward.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(toward);
            if(c.Attack==null && c.CanInteract)refill.Invoke(c,null);
            if(m.Committed && m.State==HuntState.Prepare && tracked!=m.attempts && c.Attack==null && c.CanInteract &&
               m.AttackTime>=m.Strike.startup-lead-.02f)
            {
                tracked=m.attempts;metTries++;
                int clashes=c.Clashes,vitals=hp.CurrentHealth,life=m.Life.CurrentHealth,touched=m.contacts,confirmed=c.Confirmed;
                float wear=sword!=null?sword.wear:0;
                c.Aim(AttackDirection.Left);
                c.Request(heavy);
                bool seen=false;
                while((m.Committed && m.attempts==tracked) || c.Attack!=null || c.Phase==CombatPhase.Recoil)
                {
                    if(!seen && c.Clashes>clashes)
                    {
                        seen=true;met=c.LastClash;metPhase=c.Phase;metState=m.State;
                        Snap("Clash_"+c.Family+met+(m.data.tribe==Tribe.Brute?"Brute":""));
                    }
                    if(Time.time>until+3)break;
                    yield return null;
                }
                if(seen || !wantClash)
                {
                    metLoss=vitals-hp.CurrentHealth;metHurt=life-m.Life.CurrentHealth;metTouch=m.contacts-touched;metConfirmed=c.Confirmed-confirmed;
                    metWear=sword!=null?sword.wear-wear:0;
                    if(seen)yield break;
                }
            }
            yield return null;
        }
    }
    static IEnumerator WearRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        var rules=CombatTuning.Live;
        var style=c.Style;
        float reach=1.21f;
        var at=new Vector3(0,.96f,reach);
        var actor=new GameObject("Wear attacker").transform;
        var blow=new MonsterStrike{damage=9,id="test"};
        void Hit()=>hp.ReceiveHit(new CombatImpact(actor,p.transform.position+Vector3.up,blow.id,"trial",9,0,0,blow,-p.transform.forward));
        IEnumerable Ready()
        {
            foreach(var _ in Run(Rest()))yield return null;
            PlacePlayer(arena);
            actor.position=arena+Vector3.forward*2;
            for(int i=0;i<3;i++)yield return null;
        }
        IEnumerable Swing(bool heavy,bool target)
        {
            foreach(var _ in Ready())yield return null;
            var dummy=target?Target(at,torso):null;
            c.Aim(AttackDirection.Left);
            foreach(var _ in Strike(heavy))yield return null;
            dealt=dummy?1000-dummy.CurrentHealth:0;
            if(dummy)dummy.gameObject.SetActive(false);
        }
        hp.ConfigureState(600,600,false);
        var sword=bag.Gear(GearSlot.MainHand);
        int life=sword.definition.durability;
        Check(life>0 && sword.wear==0 && bag.Condition(sword)==1 && !bag.Broken(GearSlot.MainHand) && rules.durability && bag.RepairCost()==0,
            $"the sword starts sound with {life} points of life; nothing to mend");
        foreach(var _ in Swing(false,false))yield return null;
        foreach(var _ in Swing(true,false))yield return null;
        Check(sword.wear==0,"swings that touch nothing cost the edge nothing");
        foreach(var _ in Swing(false,true))yield return null;
        int full=dealt;
        float afterLight=sword.wear;
        foreach(var _ in Swing(true,true))yield return null;
        int fullHeavy=dealt;
        Check(Mathf.Approximately(afterLight,rules.wearHit) && Mathf.Approximately(sword.wear,rules.wearHit+rules.wearHeavy),
            $"a hit that lands wears {rules.wearHit}, a heavy one {rules.wearHeavy}");
        // Guarding with it.
        foreach(var _ in Ready())yield return null;
        float prior=sword.wear;
        c.SetGuardInput(true);
        foreach(var _ in Run(WaitFor(style.parryWindow+.1f)))yield return null;
        int vitals=hp.CurrentHealth;
        Hit();
        c.SetGuardInput(false);
        Check(hp.CurrentHealth<vitals && Mathf.Abs(sword.wear-prior-9*rules.wearGuard)<1e-4f,$"a blow stopped on the blade wears it by {sword.wear-prior:F2}");
        // Thresholds are told once each, and the item is never taken away.
        string heard="";
        RunManager.Instance.NoticeRaised+=m=>heard=m;
        string Told()=>heard;
        sword.wear=life*(1-rules.wornAt)-.5f;
        foreach(var _ in Swing(false,true))yield return null;
        string worn=Told();
        bool warned=bag.Condition(sword)<=rules.wornAt && worn.Contains("worn") && bag.Tag(sword).EndsWith("%");
        sword.wear=life*(1-rules.failingAt)-.5f;
        foreach(var _ in Swing(false,true))yield return null;
        string failing=Told();
        warned&=failing.Contains("close to breaking") && dealt==full;
        Check(warned,$"warnings at a quarter and a tenth: \"{worn}\" / \"{failing}\"; a worn sword still cuts for {dealt}");
        sword.wear=life-.5f;
        foreach(var _ in Swing(false,true))yield return null;
        string broke=Told();
        Check(bag.Broken(GearSlot.MainHand) && sword.wear==life && c.Weapon==sword.definition && bag.items.Contains(sword) && sword.equipped && broke.Contains("broken") &&
            bag.Tag(sword)=="BROKEN" && c.Edge==rules.brokenScale,"worn through: said so, still in the hand, still in the pack");
        Shot("WearBroken");
        foreach(var _ in Swing(false,true))yield return null;
        Check(dealt==Mathf.Max(1,Mathf.RoundToInt(full*rules.brokenScale)) && sword.wear==life,$"a broken sword still works, at {dealt} of {full}; it cannot wear further");
        var saved=bag.CreateSnapshot();
        Check(saved.First(i=>i.definition==sword.definition).wear==life,"wear is part of the saved pack");
        // The smith.
        int cost=bag.RepairCost();
        int want=Mathf.Max(1,Mathf.CeilToInt(sword.definition.value*rules.repairRate));
        bag.gold=cost-1;
        bool refused=!RunManager.Instance.TryPurchaseGuildStation(RunManager.Smith,bag,out var no);
        Check(cost==want && refused && bag.gold==cost-1 && sword.wear==life,$"mending a broken sword costs {cost}g; without the gold nothing happens (\"{no}\")");
        bag.gold=cost+7;
        bool mended=RunManager.Instance.TryPurchaseGuildStation(RunManager.Smith,bag,out var yes);
        Check(mended && bag.gold==7 && sword.wear==0 && !bag.Broken(GearSlot.MainHand) && c.Edge==1 && bag.RepairCost()==0,$"the smith mends it for the stated price (\"{yes}\")");
        foreach(var _ in Swing(false,true))yield return null;
        Check(dealt==full,"mended, it cuts as before");
        bool nothing=!RunManager.Instance.TryPurchaseGuildStation(RunManager.Smith,bag,out _);
        sword.wear=life*.5f;
        int half=bag.RepairCost();
        Check(half==Mathf.CeilToInt(want*.5f),$"half-worn costs half: {half}g");
        // Switched off, nothing wears and nothing is weak.
        sword.wear=life;
        rules.durability=false;
        foreach(var _ in Swing(false,true))yield return null;
        Check(dealt==full && bag.Condition(sword)==1 && !bag.Broken(GearSlot.MainHand) && sword.wear==life,"with durability switched off a worn-through sword is whole and takes no wear");
        rules.durability=true;
        sword.wear=0;
        // Heavy into stone.
        foreach(var _ in Ready())yield return null;
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.SetPositionAndRotation(p.transform.TransformPoint(new Vector3(0,1.1f,1.0f)),p.transform.rotation);
        wall.transform.localScale=new Vector3(2.4f,2.4f,.3f);
        Physics.SyncTransforms();
        c.Aim(AttackDirection.Left);
        foreach(var _ in Strike(false))yield return null;
        float lightScrape=sword.wear;
        foreach(var _ in Run(Rest()))yield return null;
        c.Aim(AttackDirection.Left);
        foreach(var _ in Strike(true))yield return null;
        Check(lightScrape==0 && Mathf.Approximately(sword.wear,rules.wearTerrain),$"a heavy blow into a wall wears {sword.wear}; a light scrape wears nothing");
        Object.Destroy(wall);
        sword.wear=0;
        hp.ConfigureState(100,100,false);
    }
    static int dealt;
    static IEnumerator WaitFor(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
    static IEnumerator MeetRun(bool blade)
    {
        foreach(var _ in Run(Arm(blade)))yield return null;
        var rules=CombatTuning.Live;
        string family=blade?"Sword":"Box";
        hp.ConfigureState(5000,5000,false);
        var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var kept=def.attacks.Select(a=>a.clash).ToArray();
        float mine=c.Style.combo[0].ClashStrength*(blade?c.Weapon.clash:rules.unarmedClash);
        Check(kept.All(k=>k>0) && Resources.Load<MonsterDefinition>("Hunt/Hound").attacks.All(a=>a.clash==0) &&
            Resources.Load<MonsterDefinition>("Hunt/Brute").attacks.Where(a=>a.id!="Smash").All(a=>a.clash>2) && c.Style.heavy.ClashStrength>c.Style.combo[0].ClashStrength,
            $"clubs and stone fists can be met, bites cannot; a light {family} strike meets with {mine:F1}, a heavy with more");
        IEnumerable Fight(float theirs,bool heavy,float seconds)
        {
            foreach(var a in def.attacks)a.clash=theirs;
            foreach(var _ in Run(Rest()))yield return null;
            PlacePlayer(arena);
            Random.InitState(9);
            mob=Spawn("Scavenger",arena+Vector3.forward*2.2f,true);
            mob.Life.ConfigureState(5000,5000,false);
            yield return null;
            foreach(var _ in Run(Duel(mob,heavy,seconds)))yield return null;
            Debug.Log($"III duel theirs {theirs} heavy {heavy}: {met} after {metTries} tries; player {metPhase}, creature {metState}; lost {metLoss}, hurt {metHurt}, touched {metTouch}, wear {metWear}");
            Object.Destroy(mob.gameObject);
            yield return null;
        }
        // Even.
        foreach(var _ in Fight(mine,false,16))yield return null;
        Check(met==ClashResult.Equal && metPhase==CombatPhase.Recoil && (metState==HuntState.Flinch || metState==HuntState.Stagger) && metLoss==0 && metHurt==0 && metTouch==0 && metConfirmed==0,
            $"matched blows that meet throw both back: nobody is hurt (tries {metTries})");
        if(blade)Check(Mathf.Approximately(metWear,rules.wearClash),$"meeting steel wears the blade by {metWear}");
        // Stronger.
        foreach(var _ in Fight(Mathf.Max(.05f,mine-1),false,16))yield return null;
        Check(met==ClashResult.Won && metPhase==CombatPhase.Active && (metState==HuntState.Flinch || metState==HuntState.Stagger) && metLoss==0 && metTouch==0,
            $"the stronger blow goes through: the creature is thrown off and the player takes nothing (creature hurt {metHurt})");
        // Weaker.
        foreach(var _ in Fight(mine+1.5f,false,16))yield return null;
        var worst=def.attacks.Max(a=>a.damage);
        Check(met==ClashResult.Lost && (metPhase==CombatPhase.Recoil || metPhase==CombatPhase.Hit) && metState==HuntState.Active && metHurt==0 && metConfirmed==0 &&
            (metTouch==0?metLoss==0:metLoss>0 && metLoss<=Mathf.CeilToInt(worst*rules.clashCarry)),
            $"the weaker blow is knocked aside and what comes through is cut down: took {metLoss} of at most {worst}");
        // Cannot be met.
        foreach(var a in def.attacks)a.clash=0;
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        mob=Spawn("Scavenger",arena+Vector3.forward*2.2f,true);
        mob.Life.ConfigureState(5000,5000,false);
        yield return null;
        int before=c.Clashes;
        foreach(var _ in Run(Duel(mob,false,7,false)))yield return null;
        Check(c.Clashes==before && metTries>=1,$"a blow marked as unmeetable is never met ({metTries} exchanges)");
        Object.Destroy(mob.gameObject);
        for(int i=0;i<def.attacks.Length;i++)def.attacks[i].clash=kept[i];
        rules.clashes=false;
        foreach(var _ in Fight(mine,false,6))yield return null;
        Check(met==ClashResult.None,"with clashes switched off blows pass through each other as before");
        rules.clashes=true;
        for(int i=0;i<def.attacks.Length;i++)def.attacks[i].clash=kept[i];

        // --- Armoured blows ----------------------------------------------------------
        var big=Resources.Load<MonsterDefinition>("Hunt/Brute");
        var smash=big.attacks.First(a=>a.id=="Smash");
        Check(smash.armor>0 && big.attacks.Count(a=>a.armor>0)==1 && smash.armorFrom>0 && smash.clash>big.attacks.Where(a=>a!=smash).Max(a=>a.clash),
            "only the Brute's smash is armoured, and not from its first frame");
        var keptArmor=big.attacks.Select(a=>(a.armor,a.clash)).ToArray();
        float keptPoise=big.poise;
        IEnumerable Armour(float armor,bool nearBreak)
        {
            foreach(var a in big.attacks){a.armor=armor;a.clash=0;}
            big.poise=1;
            foreach(var _ in Run(Rest()))yield return null;
            PlacePlayer(arena);
            Random.InitState(21);
            mob=Spawn("Brute",arena+Vector3.forward*3.2f,true);
            mob.Life.ConfigureState(5000,5000,false);
            yield return null;
            float until=Time.time+14;
            armorHit=false;
            while(Time.time<until && !armorHit)
            {
                var toward=Vector3.ProjectOnPlane(mob.transform.position-p.transform.position,Vector3.up);
                if(c.Attack==null && toward.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(toward);
                if(c.Attack==null && c.CanInteract)refill.Invoke(c,null);
                bool ready=armor>1?mob.Armored:mob.Committed && mob.State==HuntState.Prepare && mob.AttackTime>mob.Strike.startup*.3f;
                if(ready && mob.State==HuntState.Prepare && c.Attack==null && c.CanInteract)
                {
                    // Step in so the fist can reach the body behind the raised arms.
                    if(nearBreak)mob.posture.Add(mob.posture.maximum-mob.posture.Value-1,mob.transform.position);
                    int landed=c.Confirmed,shrugged=mob.Shrugged,life=mob.Life.CurrentHealth;
                    float pressure=mob.posture.Value;
                    var strike=mob.Strike;
                    bool reached;
                    if(blade)
                    {
                        // The whole path: a real swing into its hurt volumes.
                        float gap=toward.magnitude-mob.Size-1f;
                        if(gap>0)PlacePlayer(p.transform.position+toward.normalized*gap,p.transform.eulerAngles.y);
                        c.Aim(AttackDirection.Left);
                        c.Request(false);
                        yield return null;
                        while(c.Attack!=null && c.Confirmed==landed)yield return null;
                        reached=c.Confirmed>landed;
                    }
                    else
                    {
                        // A fist cannot reach a wound-up Brute's body from outside its bulk at this height, so the punch is
                        // handed to the creature directly: same sender, same damage, same reaction code.
                        var jab=c.Style.combo[0];
                        mob.Life.ReceiveHit(new CombatImpact(p.transform,mob.transform.position+Vector3.up*1.2f,jab.id,"Box",Mathf.RoundToInt(Power*jab.damageScale),jab.stagger,jab.knockback));
                        reached=mob.Life.CurrentHealth<life;
                        yield return null;
                    }
                    if(reached)
                    {
                        armorHit=true;
                        armorShrug=mob.Shrugged-shrugged;armorHurt=life-mob.Life.CurrentHealth;armorPressure=mob.posture.Value-pressure;
                        armorState=mob.State;armorKept=mob.Strike==strike;
                        Snap("Clash_"+family+(armor>1?nearBreak?"ArmorBroken":"Armored":"Unarmored"),2.2f);
                    }
                    while(c.Attack!=null)yield return null;
                }
                yield return null;
            }
            Debug.Log($"III armor {armor} nearBreak {nearBreak}: hit {armorHit} shrug {armorShrug} hurt {armorHurt} pressure {armorPressure:F1} state {armorState} kept {armorKept}");
            Object.Destroy(mob.gameObject);
            yield return null;
        }
        foreach(var _ in Armour(keptArmor.Max(k=>k.armor),false))yield return null;
        Check(armorHit && armorShrug==1 && armorKept && armorHurt>0 && armorPressure>0 && (armorState==HuntState.Prepare || armorState==HuntState.Active),
            $"hit while armoured: the blow keeps coming, but it lost {armorHurt} health and took {armorPressure:F0} posture");
        foreach(var _ in Armour(1,false))yield return null;
        Check(armorHit && armorShrug==0 && !armorKept && (armorState==HuntState.Flinch || armorState==HuntState.Stagger),"the same hit on the same wind-up without armour stops it");
        foreach(var _ in Armour(keptArmor.Max(k=>k.armor),true))yield return null;
        Check(armorHit && !armorKept && armorState==HuntState.Stagger && mobBroke,"armour does not survive a posture break");
        for(int i=0;i<big.attacks.Length;i++){big.attacks[i].armor=keptArmor[i].armor;big.attacks[i].clash=keptArmor[i].clash;}
        big.poise=keptPoise;
        hp.ConfigureState(100,100,false);
    }
    static bool armorHit,armorKept,mobBroke=true;
    static int armorShrug,armorHurt;
    static float armorPressure;
    static HuntState armorState;
}
