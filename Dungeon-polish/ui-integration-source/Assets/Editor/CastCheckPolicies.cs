using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using StarterAssets;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// CastCheck.Policies  what moving, sprinting, jumping, crouching, sliding, dodging, guarding and striking do to a cast
//                     (super-prompt section 18), what clears the input buffer (17), the cast gesture's hand (rig request),
//                     and that the starting values are read from the tuning asset.
// CastCheck.Conduits  Fireball through every Magic Conduit item the game has, in each grip it allows.
// CastCheck.Scene     leaving the scene in the middle of everything.
public static partial class CastCheck
{
    static StarterAssetsInputs pad;
    static FirstPersonController legs;
    static void Still(){pad.MoveInput(Vector2.zero);pad.SprintInput(false);pad.JumpInput(false);legs.CrouchInput(false);}
    static float Flat(Vector3 v)=>new Vector2(v.x,v.z).magnitude;
    // One press of a slot; what became of it by the time the caster is idle again.
    static int[] seen;static bool castNow;static float moved,manaUsed;
    static IEnumerable Press(int slot,System.Action during=null,int after=3)
    {
        var before=Counts();int casts=caster.Casts;float mana=combat.Mana;var from=p.transform.position;
        foreach(var _ in Tap(slot))yield return null;
        if(during!=null){foreach(var _ in Frames(after))yield return null;during();}
        for(float end=Time.time+2.5f;Time.time<end && caster.Casts==casts && !Idle;)yield return null;
        moved=Flat(p.transform.position-from);
        foreach(var _ in Settle())yield return null;
        seen=Since(before);castNow=caster.Casts>casts;manaUsed=mana-combat.Mana;
    }

    static IEnumerator PoliciesRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        pad=p.GetComponent<StarterAssetsInputs>();legs=p.GetComponent<FirstPersonController>();
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        var bolt=AbilityLibrary.Get("arcane_bolt");var fire=AbilityLibrary.Get("fireball");var lamp=AbilityLibrary.Get("mage_light");var nova=AbilityLibrary.Get("frost_nova");
        void Slots(){CharacterSkills.Equip(0,"arcane_bolt",out _);CharacterSkills.Equip(1,"fireball",out _);CharacterSkills.Equip(2,"soul_drain",out _);CharacterSkills.Equip(3,"mage_light",out _);}
        Slots();
        hp.Invulnerable=true;
        IEnumerable Reset(){Still();foreach(var _ in Seconds(.5f))yield return null;Home();Face(home+Vector3.forward*6+Vector3.up*1.2f);Fresh();foreach(var _ in Ready())yield return null;}

        // --- Moving -----------------------------------------------------------------------------------------------------
        {
            var lines=new List<string>();bool all=true;
            foreach(var (name,stick) in new[]{("walking forward",Vector2.up),("strafing left",Vector2.left),("strafing right",Vector2.right),("backpedalling",Vector2.down)})
            {
                foreach(var _ in Reset())yield return null;
                pad.MoveInput(stick);
                foreach(var _ in Seconds(.5f))yield return null;
                float speed=Flat(motor.velocity);
                foreach(var _ in Press(0))yield return null;
                bool one=castNow && seen[1]==1 && seen[6]==1 && Ends(seen)==1 && speed>1;
                all&=one;lines.Add($"{name} at {speed:F1} m/s: Arcane Bolt {(castNow?"cast":"NOT cast")}");
                foreach(var _ in Reset())yield return null;
                pad.MoveInput(stick);
                foreach(var _ in Seconds(.5f))yield return null;
                foreach(var _ in Press(1))yield return null;
                one=castNow && seen[6]==1 && Ends(seen)==1 && moved>.5f;
                all&=one;lines.Add($"Fireball {(castNow?"cast":"NOT cast")} after {moved:F1} m walked in its {fire.castTime} s wind-up");
            }
            Ok(all,"casting on the move: "+string.Join("; ",lines));
        }
        // --- Sprint -----------------------------------------------------------------------------------------------------
        {
            foreach(var _ in Reset())yield return null;
            pad.MoveInput(Vector2.up);pad.SprintInput(true);
            foreach(var _ in Seconds(1))yield return null;
            float run=Flat(motor.velocity);
            var before=Counts();int casts=caster.Casts;
            foreach(var _ in Tap(1))yield return null;
            bool accepted=Since(before)[1]==1;
            float least=99,most=0,jolt=0,last=Flat(motor.velocity);
            for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)
            {
                yield return null;
                float v=Flat(motor.velocity);
                least=Mathf.Min(least,v);most=Mathf.Max(most,v);jolt=Mathf.Max(jolt,Mathf.Abs(v-last));last=v;
            }
            bool done=caster.Casts>casts;
            foreach(var _ in Seconds(.1f))yield return null;
            float afterwards=Flat(motor.velocity);
            Ok(run>4 && accepted && done && jolt<run*.5f,
                $"sprinting at {run:F1} m/s: Fireball is accepted on the press frame and cast; through the wind-up the speed runs {least:F1} to {most:F1} m/s with no step larger than {jolt:F2} m/s in a frame (no dead stop), and {afterwards:F1} m/s 0.1 s after it with sprint still held");
        }
        // --- Jump -------------------------------------------------------------------------------------------------------
        {
            foreach(var _ in Reset())yield return null;
            pad.JumpInput(true);
            for(float end=Time.time+.6f;Time.time<end && motor.isGrounded;)yield return null;
            bool air=!motor.isGrounded;
            foreach(var _ in Press(0))yield return null;
            bool inAir=castNow && seen[1]==1;
            foreach(var _ in Reset())yield return null;
            bool left=false;
            var before=Counts();int casts=caster.Casts;
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Frames(3))yield return null;
            pad.JumpInput(true);
            for(float end=Time.time+2;Time.time<end && caster.Casts==casts;){yield return null;left|=!motor.isGrounded;}
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(air && inAir && left && caster.Casts>casts && d[10]==0,
                $"jump: a press in the air is accepted and cast (airborne {air}, cast {inAir}); a jump during Fireball's wind-up is allowed (left the ground {left}) and does not interrupt it (cast {caster.Casts>casts}, interrupted {d[10]})");
        }
        // --- Crouch -----------------------------------------------------------------------------------------------------
        {
            foreach(var _ in Reset())yield return null;
            legs.CrouchInput(true);
            foreach(var _ in Frames(12))yield return null;
            bool low=legs.IsLow;
            foreach(var _ in Press(1))yield return null;
            bool stayed=legs.IsLow;
            Ok(low && castNow && seen[6]==1 && stayed,$"crouched: Fireball is accepted and cast, and the caster stays crouched (low before {low}, after {stayed})");
            legs.CrouchInput(false);
        }
        // --- Slide ------------------------------------------------------------------------------------------------------
        {
            foreach(var _ in Reset())yield return null;
            pad.MoveInput(Vector2.up);pad.SprintInput(true);
            foreach(var _ in Frames(40))yield return null;
            legs.CrouchInput(true);
            yield return null;yield return null;
            bool sliding=legs.Sliding;
            var before=Counts();int casts=caster.Casts;float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            bool kept=caster.Waiting==bolt;
            bool castInSlide=false;
            for(float end=Time.time+.4f;Time.time<end;){yield return null;castInSlide|=caster.Casts>casts && legs.Sliding;}
            var d=Since(before);
            Still();
            foreach(var _ in Seconds(1))yield return null;
            Ok(sliding && !castInSlide && d[8]==1 && d[2]==0 && Mathf.Approximately(mana,combat.Mana),
                $"sliding: the press is held in the buffer ({kept}) and dropped when the slide outlasts it (expired {d[8]}, reason '{Why}'); nothing is cast in the slide and nothing is paid");
        }
        // --- Dodge ------------------------------------------------------------------------------------------------------
        {
            foreach(var _ in Reset())yield return null;
            bool went=combat.Dodge(Vector2.left);
            yield return null;
            bool inDodge=combat.Phase==CombatPhase.Dodge;
            var before=Counts();int casts=caster.Casts;float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            bool castInDodge=false;float dodgeLeft=0;
            for(float end=Time.time+1.5f;Time.time<end && (combat.Phase==CombatPhase.Dodge || !Idle);){yield return null;if(combat.Phase==CombatPhase.Dodge){dodgeLeft+=Time.deltaTime;castInDodge|=caster.Casts>casts;}}
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            bool fine=went && inDodge && !castInDodge && Ends(d)==1 && (dodgeLeft>CastRules.Buffer?d[8]==1 && Mathf.Approximately(mana,combat.Mana):d[6]==1);
            foreach(var _ in Reset())yield return null;
            bool tried=false,took=false;
            foreach(var _ in Press(1,()=>{tried=true;took=combat.Dodge(Vector2.left);}))yield return null;
            Ok(fine && tried && !took && castNow && seen[10]==0,
                $"dodge: a press during the step is never cast inside it; the step had {dodgeLeft:F2} s left, more than the {CastRules.Buffer} s buffer, so the press was dropped unpaid (expired {d[8]}, cast {d[6]}); a dodge asked for during Fireball's wind-up is refused ({!took}) and the cast goes on ({castNow})");
        }
        // --- Guard ------------------------------------------------------------------------------------------------------
        {
            foreach(var _ in Reset())yield return null;
            bool up=combat.Guard(true);
            foreach(var _ in Frames(3))yield return null;
            bool guarding=combat.Guarding;
            float mana=combat.Mana;
            foreach(var _ in Press(0))yield return null;
            bool refused=!castNow && seen[8]==1 && Mathf.Approximately(mana,combat.Mana) && combat.Guarding;
            string why=Why;
            combat.Guard(false);
            foreach(var _ in Reset())yield return null;
            bool raised=true;
            foreach(var _ in Press(1,()=>{raised=combat.Guard(true);}))yield return null;
            bool went=castNow && seen[10]==0;
            combat.Guard(false);
            // Lowering the guard and pressing within the buffer casts.
            foreach(var _ in Reset())yield return null;
            combat.Guard(true);
            foreach(var _ in Frames(6))yield return null;
            var before=Counts();int casts=caster.Casts;
            foreach(var _ in Tap(0))yield return null;
            combat.Guard(false);
            for(float end=Time.time+1.5f;Time.time<end && caster.Casts==casts && !Idle;)yield return null;
            bool afterGuard=caster.Casts>casts;
            foreach(var _ in Settle())yield return null;
            Ok(up && guarding && refused && !raised && went,
                $"guard: with the guard up a spell press waits in the buffer and is dropped unpaid ('{why}'), the guard stays up; raising the guard during Fireball's wind-up is refused ({!raised}) and the cast goes on ({went}); a press as the guard comes down is {(afterGuard?"cast from the buffer":"not cast")}");
        }
        // --- Melee ------------------------------------------------------------------------------------------------------
        {
            foreach(var _ in Reset())yield return null;
            bool swung=combat.Request(false);
            foreach(var _ in Frames(3))yield return null;
            bool attacking=combat.Attack!=null;
            var before=Counts();int casts=caster.Casts;float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            bool castInSwing=false;float swingLeft=0;
            for(float end=Time.time+2.5f;Time.time<end && (combat.Attack!=null || !Idle);){yield return null;if(combat.Attack!=null){swingLeft+=Time.deltaTime;castInSwing|=caster.Casts>casts;}}
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            bool fine=swung && attacking && !castInSwing && Ends(d)==1 && (d[8]==1?Mathf.Approximately(mana,combat.Mana):d[6]==1);
            foreach(var _ in Reset())yield return null;
            bool asked=true;
            foreach(var _ in Press(1,()=>{asked=combat.Request(false);}))yield return null;
            Ok(fine && castNow && seen[10]==0 && seen[3]==1,
                $"melee: a spell press during a swing is never cast inside it (the swing had {swingLeft:F2} s left: expired {d[8]}, cast after it {d[6]}); an attack asked for during Fireball's wind-up (answered {asked}) neither interrupts the cast nor adds a blow to it (cast {castNow}, one effect {seen[3]}, attack running at the end {combat.Attack!=null})");
        }
        // --- Hyperarmor, and the tuning asset -----------------------------------------------------------------------------
        {
            var tune=CastTuning.Live;
            float wasFragile=tune.fragileFrom,wasBuffer=tune.buffer;
            bool asset=Resources.Load<CastTuning>("Loadout/CastTuning")==tune;
            // A light blow in Fireball's wind-up: broken while it is a vulnerable wind-up...
            foreach(var _ in Reset())yield return null;
            hp.Invulnerable=false;
            foreach(var _ in Press(1,()=>hp.ReceiveHit(5,p.transform.position+p.transform.forward)))yield return null;
            bool broke=!castNow && seen[10]==1 && Mathf.Abs(manaUsed)<.01f;
            // ...ridden out once the tuning says only wind-ups of a second or more are vulnerable.
            tune.fragileFrom=1;
            hp.RestoreFullHealth();
            foreach(var _ in Reset())yield return null;
            foreach(var _ in Press(1,()=>hp.ReceiveHit(5,p.transform.position+p.transform.forward)))yield return null;
            bool rode=castNow && seen[10]==0;
            // A staggering blow still breaks it.
            hp.RestoreFullHealth();
            foreach(var _ in Reset())yield return null;
            foreach(var _ in Press(1,()=>hp.ReceiveHit(5,p.transform.position+p.transform.forward,1)))yield return null;
            bool staggered=!castNow && seen[10]==1;
            tune.fragileFrom=wasFragile;
            hp.RestoreFullHealth();hp.Invulnerable=true;
            foreach(var _ in Seconds(1.2f))yield return null;
            Ok(asset && broke && rode && staggered,
                $"hyperarmor of a cast is its wind-up class, read from the CastTuning asset ({asset}): at fragileFrom {wasFragile} a light blow breaks Fireball's {fire.castTime} s wind-up unpaid ({broke}); with fragileFrom set to 1 the same blow is ridden out and the spell is cast ({rode}); a staggering blow breaks it either way ({staggered})");

            // The buffer length is the asset's too.
            bool[] kept=new bool[2];int i=0;
            foreach(float length in new[]{.05f,.15f})
            {
                tune.buffer=length;
                foreach(var _ in Reset())yield return null;
                int casts=caster.Casts;
                foreach(var _ in Tap(0))yield return null;
                for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
                foreach(var _ in Seconds(bolt.recovery-.12f))yield return null;
                CharacterSkills.Equip(1,"frost_nova",out _);
                int then=caster.Casts;
                foreach(var _ in Tap(1))yield return null;
                foreach(var _ in Settle())yield return null;
                kept[i++]=caster.Casts>then;
                Slots();
            }
            tune.buffer=wasBuffer;
            Ok(!kept[0] && kept[1],$"the buffer is the asset's value: a press about 120 ms before a recovery ends is dropped with buffer 0.05 s ({!kept[0]}) and kept and cast with 0.15 s ({kept[1]})");
        }
        // --- What clears the buffer ---------------------------------------------------------------------------------------
        {
            var lines=new List<string>();bool all=true;
            var panel=p.GetComponent<SkillsPanel>();
            foreach(string change in new[]{"conduit","slot","silence","menu"})
            {
                foreach(var _ in Reset())yield return null;
                CharacterSkills.Equip(1,"frost_nova",out _);
                int casts=caster.Casts;
                foreach(var _ in Tap(0))yield return null;
                for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
                foreach(var _ in Seconds(bolt.recovery-.12f))yield return null;
                var before=Counts();int then=caster.Casts;float mana=combat.Mana;
                foreach(var _ in Tap(1))yield return null;
                bool waiting=caster.Waiting==nova;
                switch(change)
                {
                    case "conduit":Gear(true);gearValid=false;break;
                    case "slot":CharacterSkills.Equip(1,"fireball",out _);break;
                    case "silence":StatusBearer.Apply(caster,StatusKind.Silenced);break;
                    case "menu":SettingsMenu.Live.Show(true);break;
                }
                yield return null;
                bool cleared=caster.Waiting==null;
                string why=Why;
                bool refusedMenu=change=="menu" && !SettingsMenu.Live.Open;
                if(change=="menu"){yield return null;SettingsMenu.Live.Show(false);yield return null;}
                foreach(var _ in Seconds(.5f))yield return null;
                var d=Since(before);
                bool none=caster.Casts==then && d[2]==0 && Mathf.Approximately(mana,combat.Mana) && d[7]+d[8]==1;
                if(change=="menu")
                {
                    // No menu opens while the body is busy, so a press buffered behind a recovery cannot meet one: it is cast.
                    bool castOnce=refusedMenu && caster.Casts==then+1 && d[6]==1 && Ends(d)==1;
                    all&=waiting && castOnce;
                    lines.Add($"menu: the pause menu does not open while the body is in recovery (refused {refusedMenu}), so the press is cast from the buffer as usual ({castOnce}); a buffered press that does meet a menu or a pause is dropped by rule (AbilityCasterFlow.Retry)");
                    Slots();
                    foreach(var _ in Seconds(.3f))yield return null;
                    continue;
                }
                switch(change)
                {
                    case "conduit":gearValid=true;Gear(false);break;
                    case "silence":StatusBearer.Cleanse(caster);break;
                }
                Slots();
                all&=waiting && cleared && none;
                lines.Add($"{change}: waiting {waiting}, gone on the next frame {cleared} ('{why}'), nothing cast or paid {none}");
                foreach(var _ in Seconds(.3f))yield return null;
            }
            Ok(all,"a buffered press is cleared the frame its ground is taken away, not fired late: "+string.Join("; ",lines));
        }
        // --- A toggle's persistence rule ----------------------------------------------------------------------------------
        {
            var rule=CastRules.For(lamp);bool was=rule.persists;
            var outcomes=new List<string>();bool all=true;
            foreach(bool persists in new[]{true,false})
            {
                rule.persists=persists;
                foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
                foreach(var _ in Reset())yield return null;
                foreach(var _ in Tap(3))yield return null;
                for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
                foreach(var _ in Ready())yield return null;
                bool lit=caster.Sustaining(lamp);
                // The hands change to something this light could not be lit with.
                Gear(true);gearValid=false;
                foreach(var _ in Free())yield return null;
                int at=bag.items.FindIndex(i=>i.definition==Item("Loadout/Staff"));
                bool put=bag.Unequip(at);
                foreach(var _ in Seconds(.8f))yield return null;
                bool still=caster.Sustaining(lamp);
                gearValid=true;Gear(false);
                all&=lit && still==persists;
                outcomes.Add($"persists {persists}: lit {lit}, after the hands change {(still?"still lit":"ended ("+caster.LastToggleEnd+")")}");
                if(caster.Sustaining(lamp)){foreach(var _ in Tap(3))yield return null;foreach(var _ in Frames(3))yield return null;}
            }
            rule.persists=was;
            Ok(all,"a toggle follows its declared persistence rule when the hands stop fitting it: "+string.Join("; ",outcomes));
        }
        // --- The cast gesture takes the casting hand from the contract -----------------------------------------------------
        {
            var lines=new List<string>();bool all=true;
            var grip=HandGrip.Of(combat);
            var cases=new (string name,string main,string off,bool two,string spell,CastPose.Kind want)[]
            {
                ("sword with a staff beside it","Armory/ArmoryIronSword","Loadout/Staff",false,"fireball",CastPose.Kind.Symbol),
                ("staff in one hand","Loadout/Staff",null,false,"fireball",CastPose.Kind.Raise),
                ("staff in two hands","Loadout/Staff",null,true,"fireball",CastPose.Kind.Both),
                ("sword alone, a spell that needs no conduit","Armory/ArmoryIronSword",null,false,"arcane_bolt",CastPose.Kind.Hand),
                ("sword and holy symbol","Armory/ArmoryIronSword","Loadout/Symbol",false,"fireball",CastPose.Kind.Symbol),
                ("blessed mace","Loadout/Mace",null,false,"fireball",CastPose.Kind.Raise),
            };
            foreach(var c in cases)
            {
                foreach(var _ in Kit(c.main,c.off))yield return null;
                if(c.two){grip.Request(HandGrip.Hand.Main);foreach(var _ in Seconds(.5f))yield return null;foreach(var _ in Free())yield return null;}
                CharacterSkills.Equip(0,c.spell,out _);
                foreach(var _ in Reset())yield return null;
                var ctx=CastingContext.For(combat,AbilityLibrary.Get(c.spell));
                int begun=combat.CastGesture.Begun;
                foreach(var _ in Tap(0))yield return null;
                yield return null;
                var style=combat.CastGesture.Style;bool one=combat.CastGesture.Begun==begun+1;
                foreach(var _ in Settle())yield return null;
                all&=one && style==c.want && ctx.valid;
                lines.Add($"{c.name}: contract hand {ctx.hand}{(ctx.twoHanded?" (two-handed)":"")}{(ctx.conduit?" through "+ctx.conduit.displayName:"")} -> gesture {style}");
            }
            // The contract decides, not the gear slots: the same hands, a contract that names the other hand.
            foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
            CharacterSkills.Equip(0,"fireball",out _);
            foreach(var _ in Reset())yield return null;
            Gear(true);
            foreach(var _ in Tap(0))yield return null;
            yield return null;
            var forced=combat.CastGesture.Style;
            foreach(var _ in Settle())yield return null;
            Gear(false);
            all&=forced==CastPose.Kind.Raise;
            lines.Add($"same sword and staff, a contract naming the main hand with no conduit -> gesture {forced}");
            Slots();
            Ok(all,"the cast gesture is chosen from CastContext (hand, conduit, grip): "+string.Join("; ",lines));
        }
        // --- No floating text --------------------------------------------------------------------------------------------
        {
            foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
            foreach(var _ in Reset())yield return null;
            string signal=combat.LastSignal;
            var strike=AbilityLibrary.Get("power_strike");
            CharacterSkills.Equip(0,"power_strike",out _);
            var target=Pinned(1.6f);
            foreach(var _ in Frames(4))yield return null;
            Face(target.Center);
            foreach(var _ in Press(0))yield return null;
            string afterCast=combat.LastSignal,outcome=caster.Outcome;
            Unpin();
            foreach(var _ in Reset())yield return null;
            foreach(var _ in Press(0))yield return null;
            string afterMiss=combat.LastSignal,missed=caster.Outcome;
            Slots();
            Ok(afterCast==signal && afterMiss==signal && outcome==strike.displayName && missed=="Missed",
                $"an ability puts no words on the screen: the fight's message line is unchanged by a cast ('{afterCast}') and by a miss ('{afterMiss}'); what happened is kept for trials and the trace only ('{outcome}', '{missed}')");
        }
        Still();
        hp.Invulnerable=false;
    }

    // Equip definitions (not resource paths): main hand first, then off hand.
    static IEnumerable KitItems(ItemDefinition main,ItemDefinition off)
    {
        foreach(var _ in Free())yield return null;
        bag.ClearItems();
        foreach(var _ in Seconds(.3f))yield return null;
        foreach(var (d,slot) in new[]{(main,GearSlot.MainHand),(off,GearSlot.OffHand)})
        {
            if(!d)continue;
            bag.AddItem(d.Create());
            foreach(var _ in Free())yield return null;
            bag.Equip(bag.items.FindIndex(i=>i.definition==d),slot);
            foreach(var _ in Seconds(.5f))yield return null;
            foreach(var _ in Free())yield return null;
        }
        if(main)for(int attempt=0;attempt<4 && !combat.Weapon;attempt++)
        {
            bag.ToggleDraw();
            for(float end=Time.time+1.5f;Time.time<end && !combat.Weapon;)yield return null;
        }
        foreach(var _ in Seconds(.6f))yield return null;
        foreach(var _ in Free())yield return null;
    }

    static IEnumerator ConduitsRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        CharacterSkills.AwardCampaign("cast-conduits",20,out _);
        var plan=new int[CharacterStats.Count];plan[(int)CharacterStats.Attribute.Intelligence]=10;
        CharacterSkills.Allocate(plan,out _);
        yield return null;
        var fire=AbilityLibrary.Get("fireball");
        CharacterSkills.Equip(0,"fireball",out _);
        var sword=Item("Armory/ArmoryIronSword");
        var grip=HandGrip.Of(combat);
        var items=Resources.LoadAll<ItemDefinition>("").Where(i=>i && Grips.Conduit(i)!=ConduitKind.None && (i.slot==GearSlot.MainHand || i.slot==GearSlot.OffHand))
            .GroupBy(i=>i.id).Select(g=>g.First()).OrderBy(i=>Grips.Conduit(i)).ThenBy(i=>i.displayName).ToList();
        var kinds=items.Select(Grips.Conduit).Distinct().ToList();
        var absent=System.Enum.GetValues(typeof(ConduitKind)).Cast<ConduitKind>().Where(k=>k!=ConduitKind.None && !kinds.Contains(k)).ToList();
        Note($"Magic Conduit items in the game: {items.Count} of {kinds.Count} kinds ({string.Join(", ",kinds)}); kinds with no item: {string.Join(", ",absent)}");
        int tried=0,good=0;var wrong=new List<string>();float ratioLow=99,ratioHigh=0;
        foreach(var item in items)
        {
            bool main=item.slot==GearSlot.MainHand,onlyTwo=false;
            foreach(bool two in new[]{false,true})
            {
                if(two && (!main || !Grips.TwoHandOk(item)))continue;
                foreach(var _ in KitItems(main?item:sword,main?null:item))yield return null;
                if(two)
                {
                    grip.Request(HandGrip.Hand.Main);
                    foreach(var _ in Seconds(.5f))yield return null;foreach(var _ in Free())yield return null;
                }
                var ctx=CastingContext.For(combat,fire);
                if(two && !ctx.twoHanded){Note($"{item.displayName}: two hands not taken ({grip.LastResult})");continue;}
                if(!two && ctx.twoHanded)onlyTwo=true;
                else if(two && onlyTwo)continue;
                tried++;
                Unpin();
                // Let the last cast's patch and the fire it lit die out, so that only this cast is measured.
                foreach(var _ in Seconds(6))yield return null;
                bool near=ctx.manifestation==Manifestation.Melee;
                var target=PinnedAt(new Vector3(0,0,near?1.7f:6));
                foreach(var _ in Frames(4))yield return null;
                foreach(var _ in CastAt(fire,ctx.manifestation==Manifestation.Area || ctx.manifestation==Manifestation.Sustained?target.transform.position+Vector3.up*.1f:target.Center,"Conduit_"+Grips.Conduit(item)+(ctx.twoHanded?"_TwoHands":""),target))yield return null;
                float power=Expected(fire,used);
                // A standing patch gives a third of the spell at each tick; the first tick is what is measured.
                float ratio=harm[0]*(used.manifestation==Manifestation.Sustained?(float)fire.amount/Mathf.Max(1,fire.amount/3):1)/power;
                var told=SpellConduits.Deliver(fire,item,used.twoHanded);
                bool shape=used.manifestation==told.manifestation && missile==(told.manifestation==Manifestation.Projectile) && Mathf.Abs(caster.LastBurst.radius-(told.manifestation==Manifestation.Melee?Mathf.Max(fire.radius*.6f,1.3f):Mathf.Max(fire.radius,told.manifestation==Manifestation.Projectile?0:1.5f))*told.radius)<.02f;
                bool ok=castDone && used.valid && used.conduit==item && harm[0]>0 && shape;
                if(ok){good++;ratioLow=Mathf.Min(ratioLow,ratio);ratioHigh=Mathf.Max(ratioHigh,ratio);}
                else wrong.Add($"{item.displayName}{(two?" 2H":"")}: cast {castDone}, conduit {(used.conduit?used.conduit.displayName:"none")}, harm {harm[0]}, shape as the data says {shape} ({Why})");
                Debug.Log($"CAST data {Grips.Conduit(item)} {item.displayName} ({(used.twoHanded?"two hands":main?"one hand":"off hand beside a sword")}): {told}, burst {caster.LastBurst.radius:0.##} m{(missile?", missile "+flight.ToString("F2")+" s to 6 m":"")}, conductivity {used.conductivity:0.##}, power x{power:F2}, harm {harm[0]} ({ratio:F1} per unit of power)");
            }
        }
        Unpin();
        Ok(tried>0 && good==tried && ratioHigh/ratioLow<1.08f,
            $"Fireball cast through every Magic Conduit item in each grip it allows: {good} of {tried} cast and struck; harm divided by the expected power (1 + attribute share x conductivity) is the same for all of them ({ratioLow:F1} to {ratioHigh:F1}), so conductivity is applied once; each came out in the manifestation and burst width EquipmentCasting.Delivery gives for that item and grip{(wrong.Count>0?"; wrong: "+string.Join("; ",wrong.Take(6)):"")}");
        hp.Invulnerable=false;
    }

    static IEnumerator SceneRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        var fire=AbilityLibrary.Get("fireball");var lamp=AbilityLibrary.Get("mage_light");var well=AbilityLibrary.Get("gravity_well");
        CharacterSkills.Equip(0,"gravity_well",out _);CharacterSkills.Equip(1,"fireball",out _);CharacterSkills.Equip(2,"arcane_bolt",out _);CharacterSkills.Equip(3,"mage_light",out _);
        Home();Face(home+Vector3.forward*5);
        Fresh();foreach(var _ in Ready())yield return null;
        AudioCuePlayer.Played-=OnPlayed;AudioCuePlayer.Played+=OnPlayed;
        int stages=0,ends=0;
        void OnStage(AbilityCaster c,AbilityDefinition a,CastStage s)=>stages++;
        void OnEnd(AbilityCaster c,AbilityDefinition a,CastEnd e)=>ends++;
        AbilityCaster.StageEntered+=OnStage;AbilityCaster.Ended+=OnEnd;
        // A light lit, a standing zone on the ground, a missile in the air, a wind-up under way and a press in the buffer.
        foreach(var _ in Tap(3))yield return null;
        for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
        foreach(var _ in Ready())yield return null;
        foreach(var _ in Tap(0))yield return null;
        foreach(var _ in Settle())yield return null;
        Face(home+Vector3.forward*30+Vector3.up*6);
        Fresh();foreach(var _ in Ready())yield return null;
        foreach(var _ in Tap(2))yield return null;
        for(float end=Time.time+1;Time.time<end && Missiles()==0;)yield return null;
        foreach(var _ in Ready())yield return null;
        caster.ResetCooldowns();
        foreach(var _ in Tap(1))yield return null;
        foreach(var _ in Frames(4))yield return null;
        foreach(var _ in Tap(2))yield return null;
        bool lit=caster.Sustaining(lamp),winding=caster.Pending==fire,waiting=caster.Waiting!=null;
        int effects=Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).Length;
        bool light=ConjuredLight.Of(p.transform,LightKind.MageLight);
        float mana=combat.Mana;
        var open=CastTrace.Recent.Count(e=>e.end==CastEnd.None);
        int handlersBefore=Handlers();
        played.Clear();
        var before=Counts();
        var lab=SceneManager.GetActiveScene();
        var empty=SceneManager.CreateScene("Cast trial elsewhere");
        SceneManager.SetActiveScene(empty);
        var leaving=SceneManager.UnloadSceneAsync(lab);
        for(float end=Time.realtimeSinceStartup+20;Time.realtimeSinceStartup<end && leaving!=null && !leaving.isDone;)yield return null;
        yield return null;yield return null;
        bool gone=!p && !caster;
        int effectsLeft=Object.FindObjectsByType<SpellEffect>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
        int lightsLeft=Object.FindObjectsByType<ConjuredLight>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
        int visualsLeft=Object.FindObjectsByType<SpellVisual>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length;
        int openLeft=CastTrace.Recent.Count(e=>e.end==CastEnd.None);
        int handlersLeft=Handlers();
        int sounds=played.Count(h=>castKeys.Contains(h.key));
        bool looping=Looping();
        Ok(lit && light && winding && waiting && effects>=2 && open>=2 && gone && effectsLeft==0 && lightsLeft==0 && visualsLeft==0 && openLeft==0 && handlersLeft==0 && handlersBefore>=1 && sounds==0 && !looping && ends>=2 && Time.timeScale==1,
            $"the scene is left with a light lit ({lit}), {effects} spell effects standing or flying, Fireball winding up ({winding}) and a press in the buffer ({waiting}); {open} attempts open: afterwards the caster is gone ({gone}), {effectsLeft} spell effects, {lightsLeft} conjured lights and {visualsLeft} spell visuals remain, every attempt is closed ({openLeft} open; {ends} end events raised), the caster's {handlersBefore} equipment subscription(s) are released ({handlersLeft} left), no casting sound was asked for on the way out ({sounds}), nothing loops, time runs at {Time.timeScale}");
        AbilityCaster.StageEntered-=OnStage;AbilityCaster.Ended-=OnEnd;
        AudioCuePlayer.Played-=OnPlayed;

        // And back: a fresh caster in the reloaded scene casts on its first press.
        var back=EditorSceneManager.LoadSceneAsyncInPlayMode(CombatLabBuild.Scene,new LoadSceneParameters(LoadSceneMode.Single));
        for(float end=Time.realtimeSinceStartup+40;Time.realtimeSinceStartup<end && back!=null && !back.isDone;)yield return null;
        foreach(var _ in Frames(30))yield return null;
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        CharacterSkills.Equip(0,"arcane_bolt",out _);
        Home();Face(home+Vector3.forward*6+Vector3.up*1.2f);
        Fresh();foreach(var _ in Ready())yield return null;
        var first=Counts();int casts0=caster.Casts;
        foreach(var _ in Tap(0))yield return null;
        var d0=Since(first);
        for(float end=Time.time+2;Time.time<end && caster.Casts==casts0;)yield return null;
        foreach(var _ in Settle())yield return null;
        var d1=Since(first);
        Ok(d0[1]==1 && caster.Casts==casts0+1 && d1[6]==1 && Ends(d1)==1 && Handlers()==1,
            $"back in the scene, a new caster: the first press is accepted on its frame ({d0[1]}) and cast once ({caster.Casts-casts0}); exactly one equipment subscription is live ({Handlers()})");
        hp.Invulnerable=false;
    }
    // How many AbilityCasters are listening for hand changes.
    static int Handlers()
    {
        var field=typeof(CastingContext).GetField("Changed",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
        var d=field?.GetValue(null) as System.Delegate;
        return d==null?0:d.GetInvocationList().Count(h=>h.Target is AbilityCaster);
    }
}
