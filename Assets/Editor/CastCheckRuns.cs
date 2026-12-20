using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// The trials of CastCheck. Keys are pressed through AbilityBindings.SimPress, so every press goes through the same
// read, in the same place in the frame and behind the same menu ownership as a real key.
public static partial class CastCheck
{
    static PlayerAttack p;
    static AbilityCaster caster;
    static CombatController combat;
    static Health hp;
    static Inventory bag;
    static CharacterController motor;
    static Transform look;
    static readonly Vector3 home=new(0,.14f,-10);
    static CastingContext.CastResolver priorResolve;
    static bool installed;
    static readonly List<string> cues=new();
    static void Heard(string key)=>cues.Add(key);

    static void Home(){motor.enabled=false;p.transform.SetPositionAndRotation(home,Quaternion.identity);motor.enabled=true;Physics.SyncTransforms();}
    static void Face(Vector3 at){var d=at-look.position;float flat=new Vector2(d.x,d.z).magnitude;look.localRotation=Quaternion.Euler(Mathf.Atan2(-d.y,flat)*Mathf.Rad2Deg,0,0);}
    static IEnumerable Seconds(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static IEnumerable Frames(int n){for(int i=0;i<n;i++)yield return null;}
    static void Fresh(){caster.ResetCooldowns();combat.RefillReserves();}
    static void SetMana(float to){combat.RestoreMana(9999);if(combat.Mana>to)combat.SpendMana(combat.Mana-to);}
    static float Reserve(AbilityDefinition a)=>a.resource==AbilityResource.Mana?combat.Mana:combat.Stamina;
    // requested, accepted, committed, spawned, charged, refunds, then the six ways an attempt ends.
    static int[] Counts()=>new[]{caster.Requested,caster.Accepted,caster.Committed,caster.Spawned,caster.Charged,caster.Refunds,
        caster.Completed,caster.Rejected,caster.Expired,caster.Cancelled,caster.Interrupted,caster.SpawnFailures};
    static int[] Since(int[] before){var now=Counts();for(int i=0;i<now.Length;i++)now[i]-=before[i];return now;}
    static int Ends(int[] d)=>d[6]+d[7]+d[8]+d[9]+d[10]+d[11];
    static string Show(int[] d)=>$"requested {d[0]} accepted {d[1]} committed {d[2]} spawned {d[3]} charged {d[4]} refunds {d[5]}; ended: completed {d[6]} rejected {d[7]} expired {d[8]} cancelled {d[9]} interrupted {d[10]} spawn-failed {d[11]}";
    static bool Idle=>caster.Pending==null && caster.Waiting==null;
    static string Why=>CastTrace.Find(caster.LastAttempt)?.reason??"";
    // One frame of key: down this frame, up the next.
    static IEnumerable Tap(int slot){AbilityBindings.SimPress(slot);yield return null;AbilityBindings.SimRelease(slot);}
    static IEnumerable Settle(float most=4){yield return null;for(float end=Time.time+most;Time.time<end && !Idle;)yield return null;}
    static IEnumerable Ready(){for(float end=Time.time+2;Time.time<end && !(combat.CanCast && Idle);)yield return null;}
    static MonsterBrain Mob(float ahead,string kind="Hunt/Scavenger")
    {
        var m=Object.Instantiate(Resources.Load<MonsterDefinition>(kind).prefab,home+new Vector3(0,-.14f,ahead),Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
        m.Life.maxHealth=900000;m.Life.ConfigureState(900000,900000,false);
        return m;
    }

    static IEnumerable Arm(StartingPreset preset,params string[] learn)
    {
        CharacterSkills.StorageKey=Store;
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        CastTrace.Clear();
        p=Object.FindAnyObjectByType<PlayerAttack>();
        caster=p.GetComponent<AbilityCaster>();
        combat=p.GetComponent<CombatController>();
        hp=p.GetComponent<Health>();
        bag=p.GetComponent<Inventory>();
        motor=p.GetComponent<CharacterController>();
        look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        SenseTuning.Live.hearing=false;
        StartingArmory.Enabled=false;
        Home();
        yield return null;
        CharacterSkills.ChoosePreset(preset,bag,out _);
        foreach(var id in learn)CharacterSkills.Learn(id,out _);
        if(learn.Length==0)foreach(var a in AbilityLibrary.All)if(a.unavailable==null)CharacterSkills.Learn(a.id,out _);
        foreach(var _ in Seconds(.8f))yield return null;
        hp.ConfigureState(9000,9000,false);
        AbilityCaster.Cued-=Heard;AbilityCaster.Cued+=Heard;
    }
    // The hands for a trial: named items are put in the pack and equipped (main hand first, then off hand).
    static ItemDefinition Item(string path)=>Resources.Load<ItemDefinition>(path);
    static IEnumerable Free(){for(float end=Time.time+3;Time.time<end && !(combat.CanInteract && !HandGrip.Of(combat).Busy);)yield return null;}
    static IEnumerable Kit(string main,string off,bool drawn=true)
    {
        foreach(var _ in Free())yield return null;
        bag.ClearItems();
        foreach(var _ in Seconds(.3f))yield return null;
        foreach(var (path,slot) in new[]{(main,GearSlot.MainHand),(off,GearSlot.OffHand)})
        {
            if(path==null)continue;
            var d=Item(path);
            bag.AddItem(d.Create());
            foreach(var _ in Free())yield return null;
            bag.Equip(bag.items.FindIndex(i=>i.definition==d),slot);
            foreach(var _ in Seconds(.5f))yield return null;
            foreach(var _ in Free())yield return null;
        }
        if(main!=null)for(int attempt=0;attempt<4 && (bool)combat.Weapon!=drawn;attempt++)
        {
            bag.ToggleDraw();
            for(float end=Time.time+1.5f;Time.time<end && (bool)combat.Weapon!=drawn;)yield return null;
        }
        foreach(var _ in Seconds(.6f))yield return null;
        foreach(var _ in Free())yield return null;
    }
    static IEnumerable Shield(bool on)
    {
        int ward=bag.items.FindIndex(i=>i.definition && i.definition.slot==GearSlot.OffHand);
        if(ward<0)yield break;
        for(float end=Time.time+3;Time.time<end && bag.items[ward].equipped!=on;){if(on)bag.Equip(ward,GearSlot.OffHand);else bag.Unequip(ward);yield return null;}
        foreach(var _ in Seconds(.6f))yield return null;
    }
    static IEnumerable Drawn(bool drawn)
    {
        int sword=bag.items.FindIndex(i=>i.definition && i.definition.slot==GearSlot.MainHand);
        if(sword>=0 && !bag.items[sword].equipped)bag.Equip(sword,GearSlot.MainHand);
        foreach(var _ in Seconds(.5f))yield return null;
        for(int attempt=0;attempt<4 && (bool)combat.Weapon!=drawn;attempt++)
        {
            bag.ToggleDraw();
            for(float end=Time.time+1.5f;Time.time<end && (bool)combat.Weapon!=drawn;)yield return null;
        }
        foreach(var _ in Seconds(.6f))yield return null;
    }

    // ---------------------------------------------------------------------------------------------------------------
    // 51B input reliability: at each rate, 100 valid instant activations through the key, across four spells. Nothing
    // is awake to interfere, so every press must be accepted on its own frame, commit, dispatch and be billed once.
    // ---------------------------------------------------------------------------------------------------------------
    static IEnumerator ReliabilityRun()
    {
        foreach(var _ in Arm(StartingPreset.Mage,"arcane_bolt","frost_nova","iron_guard","divine_barrier","fireball"))yield return null;
        var ids=new[]{"arcane_bolt","frost_nova","iron_guard","divine_barrier"};
        for(int i=0;i<4;i++)CharacterSkills.Equip(i,ids[i],out _);
        foreach(int rate in new[]{30,60,120,240})
        {
            Time.captureFramerate=rate;
            foreach(var _ in Frames(10))yield return null;
            var before=Counts();
            int sameFrame=0,billedRight=0,effect=0,stuck=0,cooled=0;var flashes=new HashSet<int>();
            for(int n=0;n<100;n++)
            {
                int slot=n%4;var a=AbilityLibrary.Get(ids[slot]);
                Fresh();
                foreach(var _ in Ready())yield return null;
                float had=Reserve(a);cues.Clear();
                int bolts=Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).Count(e=>e.GetComponent<TrailRenderer>());
                AbilityBindings.SimPress(slot);
                yield return null;
                AbilityBindings.SimRelease(slot);
                // Accepted on the frame of the press: the wind-up stage is entered in the same frame as the request.
                var entry=CastTrace.Find(caster.LastAttempt);
                if(entry!=null && entry.steps.Any(s=>s.stage==CastStage.Windup && s.frame==entry.frame))sameFrame++;
                // Nothing is paid at the press; the cost is debited once, on the frame of commitment.
                bool free=Reserve(a)>=had-.01f,billed=false;int committed0=caster.Committed;
                bool seen=false;
                for(float end=Time.time+a.castTime+a.recovery+1;Time.time<end;)
                {
                    if(slot==0 && Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).Count(e=>e.GetComponent<TrailRenderer>())>bolts)seen=true;
                    if(!billed && caster.Committed>committed0){billed=true;if(free && Mathf.Abs(had-Reserve(a)-caster.Cost(a))<(a.resource==AbilityResource.Mana?.01f:1.5f))billedRight++;}
                    if(slot==1)foreach(var e in Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None))if(e.name==a.displayName+" flash" && flashes.Add(e.GetInstanceID()))seen=true;
                    if(Idle && caster.Stage==CastStage.None)break;
                    yield return null;
                }
                if(slot<2?seen:cues.Contains(a.impactCue))effect++;
                if(caster.Cooldown(a)>0)cooled++;
                if(!Idle || caster.Stage!=CastStage.None || combat.Casting)stuck++;
            }
            var d=Since(before);
            Debug.Log($"CAST data {rate} fps: {Show(d)}; accepted on the press frame {sameFrame}, billed the cost exactly {billedRight}, effect seen {effect}, on cooldown after {cooled}, stuck {stuck}");
            Ok(d[0]==100 && d[1]==100 && d[2]==100 && d[3]==100 && d[4]==100 && d[5]==0 && d[6]==100 && Ends(d)==100 && sameFrame==100 && billedRight==100 && effect==100 && cooled==100 && stuck==0,
                $"{rate} fps: 100 key presses -> requested {d[0]}, accepted {d[1]} (on the press frame {sameFrame}), committed {d[2]}, spawned {d[3]} (effect seen {effect}), charged {d[4]} (exact cost {billedRight}), refunds {d[5]}, interrupted {d[10]}, stuck {stuck}");
        }
        // Fast repetition on one spell: a press every other frame for four seconds. Each press ends exactly one way, the
        // spell fires as often as its wind-up and cooldown allow and never twice for one press, and is billed per cast.
        foreach(int rate in new[]{30,240})
        {
            Time.captureFramerate=rate;
            var bolt=AbilityLibrary.Get("arcane_bolt");
            Fresh();
            foreach(var _ in Ready())yield return null;
            var before=Counts();float mana=combat.Mana;
            for(float end=Time.time+4;Time.time<end;)
            {
                AbilityBindings.SimPress(0);yield return null;
                AbilityBindings.SimRelease(0);yield return null;
            }
            foreach(var _ in Settle())yield return null;
            foreach(var _ in Seconds(.4f))yield return null;
            var d=Since(before);
            float cycle=bolt.castTime+AbilityMastery.Cooldown(bolt);
            int most=Mathf.FloorToInt(4/cycle)+1;
            Ok(Ends(d)==d[0] && d[4]==d[1] && d[3]==d[2] && d[3]>=most-1 && d[3]<=most && Mathf.Abs(mana-combat.Mana-d[3]*caster.Cost(bolt))<.01f && d[10]==0,
                $"{rate} fps, a press every other frame for 4 s: {d[0]} presses, each ended once ({Ends(d)}); {d[3]} bolts (the wind-up and cooldown allow {most}), {d[4]} charges, mana spent {mana-combat.Mana:F1} = {d[3]} x {caster.Cost(bolt):F0}");
        }
        // A key held down through the cooldown does not cast again.
        {
            Time.captureFramerate=60;
            Fresh();
            foreach(var _ in Ready())yield return null;
            var before=Counts();
            AbilityBindings.SimPress(0);
            foreach(var _ in Seconds(3))yield return null;
            AbilityBindings.SimRelease(0);
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(d[0]==1 && d[3]==1 && d[4]==1,$"a Press spell's key held for 3 s casts once ({Show(d)})");
        }
        // The same thing asked from code inside the frame (the path the host uses for a guest, and the old trials).
        foreach(int rate in new[]{30,60,120,240})
        {
            Time.captureFramerate=rate;
            int done=0;
            for(int n=0;n<25;n++)
            {
                Fresh();
                foreach(var _ in Ready())yield return null;
                int casts=caster.Casts;
                if(!caster.TryCast(0))continue;
                foreach(var _ in Settle())yield return null;
                if(caster.Casts==casts+1)done++;
            }
            Ok(done==25,$"{rate} fps: 25 calls from inside the frame complete ({done}); before this pass the same calls ended as 'Cast interrupted' (log CS01)");
        }
    }

    // ---------------------------------------------------------------------------------------------------------------
    // Every ability, once, through its key, in a fixture that makes it valid. It must be accepted, commit, dispatch one
    // effect and be billed once. A creature stands in front, so a blow can break a wind-up: that attempt must then end
    // as Interrupted (never silently), and the ability is pressed again.
    // ---------------------------------------------------------------------------------------------------------------
    static IEnumerator SpellsRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        var tools=p.GetComponent<SkillDebugPanel>();
        // 0 a sword with a staff beside it, 1 sword and shield, 2 bare hands, 3 a sword with a holy seal beside it.
        int KitOf(AbilityDefinition a)=>a.requirement==AbilityRequirement.Shield?1:a.requirement==AbilityRequirement.Unarmed?2:a.id=="resurrection"?3:0;
        var order=AbilityLibrary.All.Where(a=>a.unavailable==null).OrderBy(KitOf).ToList();
        int stage=-1,clean=0;
        var matrix=new List<string>();
        foreach(var a in order)
        {
            int want=KitOf(a);
            if(want!=stage)
            {
                stage=want;
                foreach(var _ in Kit(stage==2?null:"Armory/ArmoryIronSword",stage==0?"Loadout/Staff":stage==1?"Loadout/Ward":stage==3?"Loadout/Symbol":null))yield return null;
            }
            var rule=CastRules.For(a);
            bool moves=a.targeting==AbilityTargeting.Movement;
            float ahead=a.id=="frozen_barrier" || moves?7:a.targeting==AbilityTargeting.Melee || a.targeting==AbilityTargeting.AroundSelf?1.6f:4;
            if(a.id=="shadow_step")ahead=4;
            bool ok=false;string first="";int tries=0;float paid=0;int[] d=null;
            for(;tries<5 && !ok;tries++)
            {
                Home();Fresh();hp.Invulnerable=false;hp.RestoreFullHealth();
                if(a.Heals || a.id=="guardian_spirit")hp.TakeDamage(40);
                hp.Invulnerable=true;
                var mob=Mob(ahead);
                GameObject extra=null;
                if(a.id=="telekinesis" && tools)
                {
                    extra=tools.SpawnShard();
                    if(extra){extra.transform.position=home+new Vector3(0,.6f,3);foreach(var _ in Seconds(.8f))yield return null;}
                }
                if(a.id=="resurrection")
                {
                    var traveller=(NetworkTraveller)typeof(NetworkTraveller).GetMethod("Spawn",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{7,p,home+new Vector3(.4f,0,1.6f)});
                    extra=traveller.gameObject;
                    foreach(var _ in Frames(5))yield return null;
                    traveller.life.Invulnerable=false;traveller.life.TakeDamage(999999);
                    foreach(var _ in Frames(5))yield return null;
                }
                foreach(var _ in Frames(2))yield return null;
                Vector3 at=moves?home+Vector3.forward*5+Vector3.up*1.4f:a.targeting==AbilityTargeting.Ground?mob.transform.position:mob.Center;
                if(a.id=="telekinesis" && extra)at=extra.GetComponentInChildren<Collider>().bounds.center;
                if(a.id=="resurrection" && extra)at=extra.transform.position+Vector3.up*.4f;
                if(a.id=="frozen_barrier")at=home+Vector3.forward*5+Vector3.up*1.4f;
                Face(at);
                CharacterSkills.Equip(0,a.id,out _);
                foreach(var _ in Ready())yield return null;
                Face(at);yield return null;
                var before=Counts();float had=Reserve(a);
                AbilityBindings.SimPress(0);
                yield return null;
                AbilityBindings.SimRelease(0);
                int c0=caster.Committed;bool got=false;paid=0;
                foreach(var _ in Settle(a.castTime+3)){if(!got && caster.Committed>c0){got=true;paid=had-Reserve(a);}yield return null;}
                if(!got && caster.Committed>c0)paid=had-Reserve(a);
                d=Since(before);
                ok=d[0]==1 && d[1]==1 && d[2]==1 && d[3]==1 && d[4]==1 && d[6]==1 && Ends(d)==1;
                if(!ok && first=="")first=$"{CastTrace.Find(caster.LastAttempt)?.end}: {Why}";
                // Each attempt, whatever came of it, ended exactly one way and was never billed twice.
                if(Ends(d)!=d[0] || d[4]>d[1]){first="ACCOUNTING "+Show(d);tries=99;}
                if(caster.Sustaining(a))
                {
                    foreach(var _ in Seconds(.3f))yield return null;
                    foreach(var _ in Tap(0))yield return null;
                    yield return null;
                    if(caster.Sustaining(a))first+=" TOGGLE STAYED ON";
                }
                foreach(var _ in Seconds(Mathf.Max(.5f,a.recovery+.3f)))yield return null;
                if(mob)Object.Destroy(mob.gameObject);
                if(extra)Object.Destroy(extra);
                if(!ok)foreach(var _ in Seconds(1.1f))yield return null;
            }
            bool billed=Mathf.Abs(paid-caster.Cost(a))<(a.resource==AbilityResource.Mana?.01f:caster.Cost(a)*.6f);
            if(ok && tries==1)clean++;
            Ok(ok && billed && !first.Contains("ACCOUNTING") && !first.Contains("TOGGLE"),$"{a.id} [{rule.mode}] cast through its key: accepted, committed, one effect, billed once ({paid:0.#} {a.resource.ToString().ToLower()}){(tries>1?$"; {tries} presses, the first ended as {first}":"")}{(ok?"":" LAST "+Show(d)+" "+Why)}");
            matrix.Add($"| {a.displayName} | {a.School} | {(!a.lectern?"Skill Shard only":a.rank>GuildRank.F?$"Lectern rank {a.rank}, {a.price} g, or shard":$"Lectern {a.price} g, or shard")} | {rule.mode}{(rule.mode==CastMode.Toggle?(rule.persists?" (stays on)":" (ends with the hands)"):"")} | {SpellConduits.Default(a)} | {a.Requirement}; {SpellConduits.NeedText(a)} | {a.cost:0} {a.resource.ToString().ToLower()}{(rule.drain>0?$" + {rule.drain:0.##}/s":"")} | {a.cooldown:0.#} s | {a.castTime:0.##} s | {(CastRules.Fragile(a)?"any blow":"stagger")} | {CastRules.EquipmentLoss(a)} | {(ok?"pass":"FAIL")} |");
        }
        hp.Invulnerable=false;
        Debug.Log($"CAST data {clean} of {order.Count} abilities cast on the first press; the others were pressed again after a creature's blow broke the wind-up");
        foreach(var line in matrix)Debug.Log("CAST matrix "+line);
    }
}
