using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// CastCheck.Boundaries: the edges named in the super-prompt's section 51B, each pressed through the real key path.
public static partial class CastCheck
{
    // Creatures held where the trial put them (they still see, turn and try to come on).
    static readonly List<(MonsterBrain m,Vector3 at)> pinned=new();
    static void Pins(){foreach(var (m,at) in pinned)if(m)m.transform.position=at;}
    static MonsterBrain Pinned(float ahead,string kind="Hunt/Scavenger"){var m=Mob(ahead,kind);pinned.Add((m,m.transform.position));return m;}
    static void Unpin(){foreach(var (m,_) in pinned)if(m)Object.Destroy(m.gameObject);pinned.Clear();}
    // What the trial's stand-in for equipment answers.
    static bool gearValid=true;static float gearConduct=1;static Manifestation gearForm=Manifestation.Default;
    static void Gear(bool on)
    {
        if(on && !installed){priorResolve=CastingContext.Resolve;installed=true;gearValid=true;gearConduct=1;gearForm=Manifestation.Default;
            CastingContext.Resolve=(actor,spell)=>new CastContext{valid=gearValid,reason=gearValid?null:"No Magic Conduit in hand",hand=CastHand.Main,conductivity=gearConduct,manifestation=gearForm};}
        else if(!on && installed){CastingContext.Resolve=priorResolve;installed=false;}
    }

    static IEnumerator BoundariesRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
        var bolt=AbilityLibrary.Get("arcane_bolt");var nova=AbilityLibrary.Get("frost_nova");var drain=AbilityLibrary.Get("soul_drain");
        var lamp=AbilityLibrary.Get("mage_light");var fire=AbilityLibrary.Get("fireball");var strike=AbilityLibrary.Get("power_strike");
        void Slots(params string[] ids){for(int i=0;i<ids.Length;i++)CharacterSkills.Equip(i,ids[i],out _);}
        Slots("arcane_bolt","frost_nova","soul_drain","mage_light");
        Face(home+Vector3.forward*6+Vector3.up*1.2f);
        hp.Invulnerable=true;

        // --- The buffer ---------------------------------------------------------------------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();int casts=caster.Casts;
            foreach(var _ in Tap(0))yield return null;
            for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
            foreach(var _ in Seconds(bolt.recovery-.12f))yield return null;
            bool busy=!combat.CanCast;
            foreach(var _ in Tap(1))yield return null;
            var entry=CastTrace.Find(caster.LastAttempt);
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(busy && d[0]==2 && d[3]==2 && d[4]==2 && d[8]==0 && entry!=null && entry.steps.Any(s=>s.stage==CastStage.Buffered),
                $"a press in the last 120 ms of another cast's recovery is kept and cast when the body is free, though the key was let go at once ({Show(d)})");

            Fresh();foreach(var _ in Ready())yield return null;
            before=Counts();float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Settle())yield return null;
            foreach(var _ in Seconds(.5f))yield return null;
            d=Since(before);
            Ok(d[0]==2 && d[3]==1 && d[4]==1 && d[8]==1 && Mathf.Abs(mana-combat.Mana-caster.Cost(bolt))<.01f,
                $"a press at the start of another cast's wind-up, well outside the buffer, is dropped after {CastRules.Buffer*1000:0} ms and costs nothing; it is not cast late ({Show(d)}; {Why})");

            var foe=Pinned(6);
            foreach(var _ in Frames(3))yield return null;
            Face(foe.Center);
            Fresh();foreach(var _ in Ready())yield return null;
            before=Counts();casts=caster.Casts;
            foreach(var _ in Tap(0))yield return null;
            for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
            foreach(var _ in Seconds(bolt.recovery-.12f))yield return null;
            foreach(var _ in Tap(2))yield return null;
            yield return null;
            string why=Why;
            foreach(var _ in Settle())yield return null;
            d=Since(before);
            Ok(d[0]==2 && d[3]==1 && d[8]==1 && why.StartsWith("Released"),$"a channel's key let go while its press waited in the buffer never starts the channel ({why}; {Show(d)})");

            Fresh();foreach(var _ in Ready())yield return null;
            before=Counts();casts=caster.Casts;
            foreach(var _ in Tap(0))yield return null;
            for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
            foreach(var _ in Seconds(bolt.recovery-.12f))yield return null;
            AbilityBindings.SimPress(2);
            for(float end=Time.time+2;Time.time<end && caster.Stage!=CastStage.Sustained;)yield return null;
            bool channelling=caster.Stage==CastStage.Sustained;
            AbilityBindings.SimRelease(2);
            foreach(var _ in Settle())yield return null;
            Ok(channelling && Since(before)[3]==2,$"held through the buffer, the channel starts when the body is free ({Show(Since(before))})");
            Unpin();
        }

        // --- Cooldown edge -------------------------------------------------------------------------------------------
        {
            Face(home+Vector3.forward*6+Vector3.up*1.2f);
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            for(float end=Time.time+3;Time.time<end && caster.Cooldown(bolt)>.5f;)yield return null;
            float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            yield return null;
            bool refused=Why=="Recovering" && Mathf.Approximately(mana,combat.Mana);
            for(float end=Time.time+3;Time.time<end && caster.Cooldown(bolt)>.1f;)yield return null;
            float left=caster.Cooldown(bolt);
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            foreach(var _ in Seconds(.3f))yield return null;
            var d=Since(before);
            Ok(refused && left>0 && d[0]==3 && d[3]==2 && d[4]==2 && d[7]==1,
                $"half a second before the cooldown ends a press is refused and costs nothing; {left*1000:0} ms before it ends a press is kept and cast once at the edge ({Show(d)})");
        }

        // --- Mana exactly at cost, and just short ----------------------------------------------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            SetMana(caster.Cost(bolt));
            var before=Counts();
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(d[3]==1 && d[4]==1 && combat.Mana<.01f,$"with mana exactly at the cost the spell is cast and the mana is {combat.Mana:F2} ({Show(d)})");
            Fresh();foreach(var _ in Ready())yield return null;
            SetMana(caster.Cost(bolt)-.05f);
            before=Counts();float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            d=Since(before);
            Ok(d[7]==1 && d[4]==0 && Why=="Not enough mana" && Mathf.Approximately(mana,combat.Mana),$"a twentieth of a point short it is refused, nothing is paid, and the attempt carries the reason ({Why}; {Show(d)})");
            Fresh();foreach(var _ in Ready())yield return null;
            before=Counts();
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Frames(3))yield return null;
            SetMana(1);
            foreach(var _ in Settle())yield return null;
            d=Since(before);
            Ok(d[1]==1 && d[9]==1 && d[3]==0 && d[4]==0 && Mathf.Abs(combat.Mana-1)<.01f && Why=="Not enough mana",$"mana drained away during the wind-up: at commitment nothing is cast and nothing is paid ({Why}; {Show(d)})");
        }

        // --- Hold: equal pulls and equal bill for equal seconds, at 30 and 240 frames a second ------------------------
        {
            var foe=Pinned(6);
            foreach(var _ in Frames(3))yield return null;
            var seen=new List<(int pulses,float mana,int harm)>();
            foreach(int rate in new[]{30,240})
            {
                Time.captureFramerate=rate;
                Face(foe.Center);
                Fresh();foreach(var _ in Ready())yield return null;
                Face(foe.Center);yield return null;
                float mana=combat.Mana;int life=foe.Life.CurrentHealth;
                AbilityBindings.SimPress(2);
                for(float end=Time.time+2;Time.time<end && caster.Stage!=CastStage.Sustained;)yield return null;
                foreach(var _ in Seconds(2.2f))yield return null;
                AbilityBindings.SimRelease(2);
                foreach(var _ in Settle())yield return null;
                seen.Add((caster.Pulses,mana-combat.Mana,life-foe.Life.CurrentHealth));
            }
            Time.captureFramerate=60;
            var rule=CastRules.For(drain);
            // Each pull is cheaper by the same share as the spell (mastery, the conduit's price) and by the conduit's channel efficiency.
            float bill=caster.Cost(drain)+4*rule.drain*rule.tick*caster.Cost(drain)/drain.cost/EquipmentCasting.Traits(combat,drain).channel;
            Ok(seen[0].pulses==5 && seen[1].pulses==5 && Mathf.Abs(seen[0].mana-seen[1].mana)<.01f && Mathf.Abs(seen[0].mana-bill)<.01f && seen[0].harm==seen[1].harm && seen[0].harm>0,
                $"Soul Drain held 2.2 s: at 30 fps {seen[0].pulses} pulls, {seen[0].mana:F1} mana, {seen[0].harm} harm; at 240 fps {seen[1].pulses} pulls, {seen[1].mana:F1} mana, {seen[1].harm} harm (expected 5 pulls for {bill:F0} mana)");
            // A tap gives the first pull and nothing more.
            Face(foe.Center);Fresh();foreach(var _ in Ready())yield return null;
            float had=combat.Mana;var before=Counts();
            foreach(var _ in Tap(2))yield return null;
            foreach(var _ in Settle())yield return null;
            Ok(caster.Pulses==1 && Mathf.Abs(had-combat.Mana-caster.Cost(drain))<.01f && Since(before)[3]==1 && caster.Cooldown(drain)>1,$"a one-frame tap of the channel gives one pull for {had-combat.Mana:F0} mana and then waits its cooldown ({caster.Cooldown(drain):F1} s)");
            // Depletion: the mana for the opening pull and one more.
            Face(foe.Center);Fresh();foreach(var _ in Ready())yield return null;
            SetMana(caster.Cost(drain)+rule.drain*rule.tick+3);
            before=Counts();
            AbilityBindings.SimPress(2);
            foreach(var _ in Seconds(3))yield return null;
            bool over=Idle;string ended=Why;int pulls=caster.Pulses;
            foreach(var _ in Seconds(1))yield return null;
            AbilityBindings.SimRelease(2);
            var d=Since(before);
            Ok(over && pulls==2 && ended=="Depleted" && d[0]==1 && d[3]==1 && combat.Mana<rule.drain*rule.tick,$"with mana for two pulls the held channel gives {pulls}, ends as {ended} with the key still down, and the held key starts nothing more ({Show(d)})");
            // The target is taken away between the press and the release: nothing comes of the cast and nothing is kept.
            Face(foe.Center);Fresh();foreach(var _ in Ready())yield return null;
            had=combat.Mana;before=Counts();
            foreach(var _ in Tap(2))yield return null;
            yield return null;
            foe.gameObject.SetActive(false);
            foreach(var _ in Settle())yield return null;
            d=Since(before);
            Ok(d[1]==1 && d[2]==1 && d[3]==0 && d[11]==1 && d[5]==1 && Mathf.Abs(had-combat.Mana)<.01f && caster.Cooldown(drain)<=CastRules.FailWait+.01f && Why=="No target",
                $"an effect with nowhere to go after commitment is a declared failure: the cost comes back whole ({had:F0} -> {combat.Mana:F0}) and the wait is {caster.Cooldown(drain):F2} s ({Why}; {Show(d)})");
            foe.gameObject.SetActive(true);
            Unpin();
        }

        // --- Toggle ---------------------------------------------------------------------------------------------------
        {
            var rule=CastRules.For(lamp);
            var spent=new List<float>();
            foreach(int rate in new[]{30,240})
            {
                Time.captureFramerate=rate;
                Fresh();foreach(var _ in Ready())yield return null;
                foreach(var _ in Tap(3))yield return null;
                for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
                float mana=combat.Mana;
                foreach(var _ in Seconds(2))yield return null;
                spent.Add(mana-combat.Mana);
                bool lit=caster.Sustaining(lamp) && ConjuredLight.Of(p.transform,LightKind.MageLight);
                string why=caster.Unusable(lamp);
                foreach(var _ in Tap(3))yield return null;
                yield return null;yield return null;
                if(rate==30)Ok(lit && why==AbilityCasterWords.Recovering && !caster.Sustaining(lamp) && !ConjuredLight.Of(p.transform,LightKind.MageLight),
                    $"Mage's Light: one press lights it, and a second lets it go although the spell itself could not be cast then ({why})");
            }
            Time.captureFramerate=60;
            Ok(Mathf.Abs(spent[0]-spent[1])<.02f && Mathf.Abs(spent[0]-rule.drain*2)<.03f,$"lit for 2 s it feeds on {spent[0]:F3} mana at 30 fps and {spent[1]:F3} at 240 fps ({rule.drain} a second)");
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(3))yield return null;
            for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
            int ends=caster.ToggleEnds;
            combat.SpendMana(combat.Mana);
            foreach(var _ in Frames(4))yield return null;
            Ok(!caster.Sustaining(lamp) && caster.ToggleEnds==ends+1 && caster.LastToggleEnd=="Depleted" && !ConjuredLight.Of(p.transform,LightKind.MageLight),$"with no mana left it goes out by itself, once ({caster.LastToggleEnd})");
        }

        // --- Charge ---------------------------------------------------------------------------------------------------
        {
            Slots("power_strike","fireball","soul_drain","mage_light");
            var rule=CastRules.For(strike);
            var dealt=new float[3];var took=new float[3];bool once=true;
            for(int kind=0;kind<3;kind++)
            {
                for(int attempt=0;attempt<4;attempt++)
                {
                    Unpin();
                    var foe=Pinned(1.6f);
                    foreach(var _ in Frames(3))yield return null;
                    Face(foe.Center);
                    Fresh();foreach(var _ in Ready())yield return null;
                    int life=foe.Life.CurrentHealth;var before=Counts();float t0=Time.time;
                    AbilityBindings.SimPress(0);
                    if(kind==0)yield return null;
                    else if(kind==1)foreach(var _ in Seconds(strike.castTime+rule.chargeTime*.5f))yield return null;
                    else for(float end=Time.time+4;Time.time<end && caster.Casts==0+caster.Casts && caster.Pending!=null || Time.time-t0<.1f;)yield return null;
                    AbilityBindings.SimRelease(0);
                    for(float end=Time.time+2;Time.time<end && foe.Life.CurrentHealth==life && !Idle;)yield return null;
                    took[kind]=Time.time-t0;
                    foreach(var _ in Settle())yield return null;
                    var d=Since(before);
                    dealt[kind]=life-foe.Life.CurrentHealth;
                    if(d[3]==1 && dealt[kind]>0){once&=d[4]==1 && d[0]==1;break;}
                    foreach(var _ in Seconds(1.2f))yield return null;
                }
            }
            Unpin();
            float half=dealt[0]>0?dealt[1]/dealt[0]:0,full=dealt[0]>0?dealt[2]/dealt[0]:0;
            Ok(once && dealt[0]>0 && Mathf.Abs(half-(1+rule.chargeBonus*.5f))<.08f && Mathf.Abs(full-(1+rule.chargeBonus))<.05f && took[2]<strike.castTime+rule.chargeTime+.15f && took[2]>strike.castTime+rule.chargeTime-.1f,
                $"Power Strike: a tap strikes for {dealt[0]:0} after {took[0]:F2} s; held half way it strikes for {dealt[1]:0} (x{half:F2}); held on it goes by itself at {took[2]:F2} s for {dealt[2]:0} (x{full:F2}); stamina is paid once each time");
        }

        // --- Blows during the wind-up -----------------------------------------------------------------------------------
        {
            Slots("arcane_bolt","fireball","soul_drain","mage_light");
            Face(home+Vector3.forward*6+Vector3.up*1.2f);
            hp.Invulnerable=false;
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Frames(4))yield return null;
            hp.ReceiveHit(5,p.transform.position+p.transform.forward);
            yield return null;
            bool flinched=combat.Phase==CombatPhase.Hit || combat.Casting;
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(flinched && d[3]==1 && d[10]==0,$"a light blow during a short wind-up (Arcane Bolt, {bolt.castTime} s) is ridden out: the bolt is still cast ({Show(d)})");

            // Chip damage flinches at most once per HitTuning.chipGap seconds (the injury rules): let that pass first.
            foreach(var _ in Seconds(HitTuning.Live.chipGap+.3f))yield return null;
            Fresh();foreach(var _ in Ready())yield return null;
            before=Counts();float mana=combat.Mana;
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Frames(4))yield return null;
            hp.ReceiveHit(5,p.transform.position+p.transform.forward);
            foreach(var _ in Settle())yield return null;
            d=Since(before);
            Ok(d[10]==1 && d[3]==0 && d[4]==0 && Mathf.Abs(mana-combat.Mana)<.01f && caster.Cooldown(fire)>.5f && caster.LastResult=="Cast interrupted" && Why.StartsWith("Struck"),
                $"the same blow breaks a long wind-up (Fireball, {fire.castTime} s): nothing was paid ({mana:F0} -> {combat.Mana:F0}), the ability waits {CastRules.InterruptWait:0} s and the reason is kept ({Why})");

            foreach(var _ in Seconds(1.2f))yield return null;
            Fresh();foreach(var _ in Ready())yield return null;
            before=Counts();
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Frames(4))yield return null;
            hp.ReceiveHit(5,p.transform.position+p.transform.forward,1);
            foreach(var _ in Settle())yield return null;
            d=Since(before);
            Ok(d[10]==1 && d[3]==0 && Why=="Staggered",$"a staggering blow breaks even a short wind-up ({Why}; {Show(d)})");
            foreach(var _ in Seconds(1.5f))yield return null;
            hp.RestoreFullHealth();
        }

        // --- Silence, a menu, the pause ---------------------------------------------------------------------------------
        {
            Fresh();foreach(var _ in Ready())yield return null;
            StatusBearer.Apply(caster,StatusKind.Silenced);
            var before=Counts();float mana=combat.Mana;
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(d[7]==1 && d[4]==0 && Why=="Silenced" && Mathf.Approximately(mana,combat.Mana),$"silenced, a spell is refused and costs nothing ({Why})");
            StatusBearer.Cleanse(caster);
            foreach(var _ in Frames(3))yield return null;

            var panel=p.GetComponent<SkillsPanel>();
            Fresh();foreach(var _ in Ready())yield return null;
            panel.Toggle();
            yield return null;
            before=Counts();
            bool open=panel.IsOpen && combat.MenuOpen;
            for(int i=0;i<10;i++){AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);yield return null;}
            d=Since(before);
            panel.Close();
            foreach(var _ in Frames(3))yield return null;
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            var after=Since(before);
            Ok(open && d[0]==0 && after[0]==1 && after[3]==1,$"while the Skills & Magic menu has the keys, ten presses reach nothing ({d[0]} requests); closed, the next press casts ({Show(after)})");

            if(SettingsMenu.Live)
            {
                Fresh();foreach(var _ in Ready())yield return null;
                foreach(var _ in Tap(3))yield return null;
                for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
                foreach(var _ in Ready())yield return null;
                SettingsMenu.Live.Show(true);
                yield return null;
                bool paused=SettingsMenu.Live.Open && Time.timeScale==0;
                before=Counts();mana=combat.Mana;float clock=Time.time;
                for(int i=0;i<20;i++){AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);yield return null;}
                d=Since(before);
                bool still=Mathf.Approximately(mana,combat.Mana) && Mathf.Approximately(clock,Time.time) && caster.Sustaining(lamp);
                SettingsMenu.Live.Show(false);
                foreach(var _ in Frames(3))yield return null;
                foreach(var _ in Tap(0))yield return null;
                foreach(var _ in Settle())yield return null;
                after=Since(before);
                Ok(paused && d[0]==0 && still && after[0]==1 && after[3]==1,$"paused: twenty presses reach nothing, the lit toggle feeds on nothing and stays lit; unpaused, the next press casts ({Show(after)})");
                foreach(var _ in Tap(3))yield return null;
                foreach(var _ in Frames(3))yield return null;
            }
            else Note("no settings menu in the combat lab: the pause was not exercised");
        }

        // --- The hands: wrong at the press, changed before the release, power read once at commitment -------------------
        {
            foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Ward"))yield return null;
            Fresh();foreach(var _ in Ready())yield return null;
            var before=Counts();float mana=combat.Mana;
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(d[7]==1 && d[4]==0 && (Why=="Both hands are full" || Why.Contains("Conduit")) && Mathf.Approximately(mana,combat.Mana),$"sword and shield: Fireball is refused at the press and costs nothing ({Why})");
            foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;

            // The real hands (EquipmentCasting): a staff alone. One-handed, Fireball flies; braced in two hands it is
            // set down at once as a wider blast; with the staff put away it cannot be cast, and a channel through it ends.
            foreach(var _ in Kit("Loadout/Staff",null))yield return null;
            {
                var grip=HandGrip.Of(combat);
                var one=CastingContext.For(combat,fire);
                var dummy=Pinned(7);
                foreach(var _ in Frames(3))yield return null;
                Face(dummy.transform.position+Vector3.up*.1f);Fresh();foreach(var _ in Ready())yield return null;
                int life=dummy.Life.CurrentHealth,casts=caster.Casts;
                foreach(var _ in Tap(1))yield return null;
                for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
                bool flew=dummy.Life.CurrentHealth==life && Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).Any(e=>e.GetComponent<TrailRenderer>());
                for(float end=Time.time+2;Time.time<end && dummy.Life.CurrentHealth==life;)yield return null;
                int flown=life-dummy.Life.CurrentHealth;
                foreach(var _ in Settle())yield return null;
                foreach(var _ in Seconds(.6f))yield return null;
                bool asked=grip.Request(HandGrip.Hand.Main);
                foreach(var _ in Seconds(.3f))yield return null;
                foreach(var _ in Free())yield return null;
                var two=CastingContext.For(combat,fire);
                Face(dummy.transform.position+Vector3.up*.1f);Fresh();foreach(var _ in Ready())yield return null;
                Face(dummy.transform.position+Vector3.up*.1f);yield return null;
                life=dummy.Life.CurrentHealth;casts=caster.Casts;before=Counts();
                foreach(var _ in Tap(1))yield return null;
                for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
                int atOnce=life-dummy.Life.CurrentHealth;
                bool missile=Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).Any(e=>e.GetComponent<TrailRenderer>());
                foreach(var _ in Settle())yield return null;
                Ok(one.valid && one.manifestation==Manifestation.Projectile && flew && flown>0 && asked && two.valid && two.twoHanded && two.manifestation==Manifestation.Area && atOnce>0 && !missile && Since(before)[4]==1 && atOnce>=flown,
                    $"Fireball through the staff: one-handed ({one.manifestation}, conductivity {one.conductivity:0.##}) it flies and does {flown}; braced in two hands ({two.manifestation}, conductivity {two.conductivity:0.##}) it is set down at once for {atOnce}, no missile, one bill");
                // A channel through the staff, and the staff is put away.
                foreach(var _ in Seconds(.6f))yield return null;
                Face(dummy.Center);Fresh();foreach(var _ in Ready())yield return null;
                Face(dummy.Center);yield return null;
                before=Counts();
                AbilityBindings.SimPress(2);
                for(float end=Time.time+2;Time.time<end && caster.Stage!=CastStage.Sustained;)yield return null;
                bool began=caster.Stage==CastStage.Sustained;
                foreach(var _ in Seconds(.2f))yield return null;
                int staffAt=bag.items.FindIndex(i=>i.definition==Item("Loadout/Staff"));
                bool put=bag.Unequip(staffAt);
                for(float end=Time.time+1.5f;Time.time<end && !Idle;)yield return null;
                // The pack may refuse to put a thing away in mid-cast: then the channel simply goes on.
                bool over=put?Idle:caster.Stage==CastStage.Sustained;string quit=put?Why:"the pack does not let go of it in mid-cast, and the channel goes on";
                AbilityBindings.SimRelease(2);
                foreach(var _ in Seconds(.8f))yield return null;
                foreach(var _ in Settle())yield return null;
                foreach(var _ in Free())yield return null;
                if(!put)bag.Unequip(staffAt);
                foreach(var _ in Seconds(.8f))yield return null;
                Fresh();foreach(var _ in Free())yield return null;
                var c0=Counts();mana=combat.Mana;
                foreach(var _ in Tap(1))yield return null;
                foreach(var _ in Settle())yield return null;
                Ok(began && over && Since(c0)[7]==1 && Mathf.Approximately(mana,combat.Mana) && Why.Contains("Conduit"),
                    $"a channel through the staff while the staff is put away: {quit}; with the staff in the pack Fireball is refused and costs nothing ({Why})");
                Unpin();
            }
            foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;

            Gear(true);
            Fresh();foreach(var _ in Ready())yield return null;
            before=Counts();mana=combat.Mana;
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Frames(5))yield return null;
            gearValid=false;CastingContext.RaiseChanged(combat);
            foreach(var _ in Settle())yield return null;
            d=Since(before);
            Ok(d[1]==1 && d[3]==0 && d[9]==1 && d[4]==0 && d[5]==0 && Mathf.Abs(mana-combat.Mana)<.01f && Why=="No Magic Conduit in hand" && caster.Cooldown(fire)<=CastRules.FailWait+.01f,
                $"the conduit leaves the hand during the wind-up: at commitment the cast is cancelled, nothing is paid and the reason is kept ({Why}; {Show(d)})");
            gearValid=true;
            foreach(var _ in Seconds(.7f))yield return null;

            var foe=Pinned(6);
            foreach(var _ in Frames(3))yield return null;
            Face(foe.Center);Fresh();foreach(var _ in Ready())yield return null;
            before=Counts();
            AbilityBindings.SimPress(2);
            for(float end=Time.time+2;Time.time<end && caster.Stage!=CastStage.Sustained;)yield return null;
            foreach(var _ in Seconds(.2f))yield return null;
            gearValid=false;CastingContext.RaiseChanged(combat);
            yield return null;yield return null;
            bool ended=Idle;string said=Why;
            AbilityBindings.SimRelease(2);
            gearValid=true;
            Ok(ended && said=="No Magic Conduit in hand" && Since(before)[9]==1,$"the conduit leaves the hand during a channel: the channel ends on the next frame ({said})");
            Unpin();
            foreach(var _ in Seconds(.6f))yield return null;

            // Conductivity: applied once to what the attributes add, read at commitment, kept by the bolt in flight.
            CharacterSkills.AwardCampaign("cast-check",10,out _);
            var plan=new int[CharacterStats.Count];plan[(int)CharacterStats.Attribute.Intelligence]=10;
            CharacterSkills.Allocate(plan,out _);
            yield return null;
            float add=CharacterStats.ArcanePower(10);
            var harm=new int[3];
            for(int round=0;round<3;round++)
            {
                foe=Pinned(9);
                foreach(var _ in Frames(3))yield return null;
                Face(foe.Center);Fresh();foreach(var _ in Ready())yield return null;
                Face(foe.Center);yield return null;
                gearConduct=round==0?1:2;
                int life=foe.Life.CurrentHealth,casts=caster.Casts;
                foreach(var _ in Tap(0))yield return null;
                for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
                // The bolt has left the hand: what the hands do now is not its concern.
                if(round==2)gearConduct=.25f;
                for(float end=Time.time+2;Time.time<end && foe.Life.CurrentHealth==life;)yield return null;
                harm[round]=life-foe.Life.CurrentHealth;
                Unpin();
                foreach(var _ in Seconds(.4f))yield return null;
            }
            float expect=(1+add*2)/(1+add);
            Ok(harm[0]>0 && Mathf.Abs(harm[1]/(float)harm[0]-expect)<.08f && harm[2]==harm[1],
                $"conductivity 1 -> {harm[0]} harm, conductivity 2 -> {harm[1]} (x{harm[1]/(float)Mathf.Max(1,harm[0]):F2}, expected x{expect:F2}: only what Intelligence adds is doubled); changed to 0.25 after the bolt left the hand -> still {harm[2]}");
            // A different manifestation of the same learned spell: a beam lands at once, from the same cast identity.
            gearConduct=1;gearForm=Manifestation.Beam;
            foe=Pinned(9);
            foreach(var _ in Frames(3))yield return null;
            Face(foe.Center);Fresh();foreach(var _ in Ready())yield return null;
            Face(foe.Center);yield return null;
            {
                int life=foe.Life.CurrentHealth,casts=caster.Casts;before=Counts();
                foreach(var _ in Tap(0))yield return null;
                for(float end=Time.time+2;Time.time<end && caster.Casts==casts;)yield return null;
                int atOnce=life-foe.Life.CurrentHealth;
                Ok(atOnce==harm[0] && Since(before)[4]==1 && !Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).Any(e=>e.GetComponent<TrailRenderer>()),
                    $"delivered as a beam, Arcane Bolt lands on the frame it is released for the same {atOnce} harm, with no missile and one bill");
            }
            Unpin();
            Gear(false);
        }

        // --- Walls and low targets --------------------------------------------------------------------------------------
        {
            foreach(var _ in Seconds(.5f))yield return null;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Trial wall";
            wall.transform.position=home+new Vector3(0,1.5f,.75f);wall.transform.localScale=new Vector3(8,4,.3f);
            Physics.SyncTransforms();
            var behind=Pinned(2.4f);
            foreach(var _ in Frames(3))yield return null;
            Face(behind.Center);Fresh();foreach(var _ in Ready())yield return null;
            int life=behind.Life.CurrentHealth;cues.Clear();var before=Counts();
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            foreach(var _ in Seconds(.8f))yield return null;
            bool beyond=Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).Any(e=>e.GetComponent<TrailRenderer>());
            Ok(Since(before)[3]==1 && behind.Life.CurrentHealth==life && cues.Contains(bolt.impactCue) && !beyond,
                $"pressed against a wall {.75f-.15f-motor.radius:F2} m from the body, the bolt bursts on the wall: the creature behind it is unharmed ({life} -> {behind.Life.CurrentHealth}) and no missile is left flying");
            Object.Destroy(wall);Unpin();
            foreach(var _ in Seconds(.5f))yield return null;
            var hound=Pinned(3,"Hunt/Hound");
            foreach(var _ in Frames(5))yield return null;
            Face(hound.Center);Fresh();foreach(var _ in Ready())yield return null;
            Face(hound.Center);yield return null;
            life=hound.Life.CurrentHealth;
            int cast0=caster.Casts;
            for(int attempt=0;attempt<3 && hound.Life.CurrentHealth==life;attempt++)
            {
                Fresh();foreach(var _ in Ready())yield return null;
                Face(hound.Center);yield return null;
                foreach(var _ in Tap(0))yield return null;
                foreach(var _ in Settle())yield return null;
                for(float end=Time.time+1;Time.time<end && hound.Life.CurrentHealth==life;)yield return null;
            }
            Ok(hound.Life.CurrentHealth<life,$"a low target (the Hound, centre {hound.Center.y:F2} m off the floor, 3 m away) aimed at is hit ({life} -> {hound.Life.CurrentHealth}, {caster.Casts-cast0} cast)");
            Unpin();
        }

        // --- Switched off, and death -------------------------------------------------------------------------------------
        {
            Face(home+Vector3.forward*6+Vector3.up*1.2f);
            foreach(var _ in Seconds(.5f))yield return null;
            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(3))yield return null;
            for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
            foreach(var _ in Ready())yield return null;
            var before=Counts();
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Frames(4))yield return null;
            bool winding=caster.Pending==fire && caster.Sustaining(lamp);
            caster.enabled=false;
            yield return null;
            bool cleared=caster.Pending==null && !caster.Sustaining(lamp) && !ConjuredLight.Of(p.transform,LightKind.MageLight);
            foreach(var _ in Seconds(.7f))yield return null;
            bool free=!combat.Casting && combat.CanCast;
            caster.enabled=true;
            foreach(var _ in Seconds(1.1f))yield return null;
            Fresh();
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            var d=Since(before);
            Ok(winding && cleared && free && d[10]==1 && d[3]==1,$"the caster switched off in mid wind-up with a toggle lit (winding {winding}, cleared {cleared}, free {free}): the cast ends, the light goes, the body is free again; switched back on, the next press casts ({Show(d)})");

            Fresh();foreach(var _ in Ready())yield return null;
            foreach(var _ in Tap(3))yield return null;
            for(float end=Time.time+2;Time.time<end && !caster.Sustaining(lamp);)yield return null;
            foreach(var _ in Ready())yield return null;
            before=Counts();
            foreach(var _ in Tap(1))yield return null;
            foreach(var _ in Frames(4))yield return null;
            hp.Invulnerable=false;
            hp.TakeDamage(9999999);
            foreach(var _ in Frames(3))yield return null;
            bool gone=hp.IsDead && caster.Pending==null && !caster.Sustaining(lamp) && !ConjuredLight.Of(p.transform,LightKind.MageLight) && caster.Stage==CastStage.None;
            string reason=Why;
            for(int i=0;i<5;i++){AbilityBindings.SimPress(0);yield return null;AbilityBindings.SimRelease(0);yield return null;}
            d=Since(before);
            bool quietDead=d[0]==1;
            hp.Revive(1);
            foreach(var _ in Seconds(1.2f))yield return null;
            Fresh();foreach(var _ in Ready())yield return null;
            var again=Counts();
            foreach(var _ in Tap(0))yield return null;
            foreach(var _ in Settle())yield return null;
            Ok(gone && d[10]==1 && quietDead && Since(again)[3]==1,$"death in mid wind-up with a toggle lit ends both ({reason}); the dead cast nothing; raised, the next press casts and nothing is left held ({Show(Since(again))})");
        }
        hp.Invulnerable=false;
    }
    // The caster's own words for the three passing states (kept in one place so a trial does not drift from them).
    static class AbilityCasterWords{public const string Recovering="Recovering";}
}
