using UnityEngine;
using System.Collections;
using System.Linq;

// Phase IX M8: status effects, reactions, resistances and floor zones.
//   Unity -batchmode -executeMethod PhaseIIITest.Status
public static partial class PhaseIIITest
{
    static IEnumerator StatusRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        CharacterSkills.StorageKey="IXStatus.test";
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        SenseTuning.Live.hearing=false;
        var rules=StatusTuning.Live;
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        var kinds=(StatusKind[])System.Enum.GetValues(typeof(StatusKind));
        Check(kinds.Length==14 && kinds.All(k=>rules.For(k)!=null && rules.For(k).name!="" && rules.For(k).seconds>0) && rules.defs.Select(d=>d.mark).Distinct().Count()==14 &&
            rules.defs.Select(d=>d.colour).Distinct().Count()==14 && rules.defs.Count(d=>d.harmful)==8,
            "fourteen statuses are defined as data, each with its own name, mark and colour: eight harmful, four helpful, two conditions (wet, oiled)");

        // --- On a creature -------------------------------------------------------------------------------------
        // A Brute far from the player, patrol off, so nothing but the statuses touches it.
        PlacePlayer(arena+Vector3.back*20);
        var bruteDef=Resources.Load<MonsterDefinition>("Hunt/Brute");var scavDef=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        float wander=bruteDef.patrol,wanderS=scavDef.patrol;bruteDef.patrol=0;scavDef.patrol=0;
        var screen=GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.transform.position=arena+Vector3.back*8+Vector3.up*2;screen.transform.localScale=new Vector3(60,4,.3f);
        Physics.SyncTransforms();
        mob=Spawn("Scavenger",arena+Vector3.forward*8,true);
        mob.Life.ConfigureState(400,400,false);
        yield return null;
        var s=StatusBearer.Of(mob);
        int h0=mob.Life.CurrentHealth;
        s.Give(StatusKind.Burning);
        foreach(var _ in Hold(2.2f))yield return null;
        int one=h0-mob.Life.CurrentHealth;
        s.Give(StatusKind.Burning);s.Give(StatusKind.Burning);s.Give(StatusKind.Burning);
        int stacks=s.Stacks(StatusKind.Burning);
        int h1=mob.Life.CurrentHealth;
        foreach(var _ in Hold(2.2f))yield return null;
        int three=h1-mob.Life.CurrentHealth;
        foreach(var _ in Hold(rules.For(StatusKind.Burning).seconds))yield return null;
        int h2=mob.Life.CurrentHealth;
        foreach(var _ in Hold(1.5f))yield return null;
        Check(one==6 && stacks==3 && three==18 && !s.Has(StatusKind.Burning) && mob.Life.CurrentHealth==h2,
            $"Burning takes 3 a second ({one} in two ticks), deepens to three stacks and no further ({three} in two ticks), and ends when its time is up");
        // Frostbite slows; a heavy blow shatters it for extra posture.
        s.Give(StatusKind.Frostbite);
        yield return null;yield return null;
        bool slowed=mob.Chilled && Mathf.Approximately(mob.Chill,rules.For(StatusKind.Frostbite).move);
        Vector3 at=mob.Center;
        CombatImpact Blow(float pressure)=>new CombatImpact(p.transform,at,"test","Magic",1,0,0,null,Vector3.forward,BodyPart.Body,pressure);
        float v0=mob.posture.Value;
        mob.Life.ReceiveHit(Blow(1));
        float light=mob.posture.Value-v0;bool kept=s.Has(StatusKind.Frostbite);
        foreach(var _ in Hold(.3f))yield return null;
        v0=mob.posture.Value;
        mob.Life.ReceiveHit(Blow(2));
        float heavy=mob.posture.Value-v0;
        Check(slowed && kept && light>0 && heavy>light*2*1.3f && !s.Has(StatusKind.Frostbite) && s.LastReaction=="Shattered" && !mob.Chilled,
            $"Frostbite slows a creature to {rules.For(StatusKind.Frostbite).move:P0}; a light blow leaves it ({light:F1} posture), a heavy one shatters it for half as much again ({heavy:F1} against {light*2:F1}) and the frost is gone");
        foreach(var _ in Hold(4))yield return null;
        // Shocked: every blow costs more posture.
        v0=mob.posture.Value;mob.Life.ReceiveHit(Blow(1));float plain=mob.posture.Value-v0;
        foreach(var _ in Hold(.3f))yield return null;
        s.Give(StatusKind.Shocked);
        v0=mob.posture.Value;mob.Life.ReceiveHit(Blow(1));float shocked=mob.posture.Value-v0;
        Check(plain>0 && Mathf.Abs(shocked-plain*rules.For(StatusKind.Shocked).postureTaken)<plain*.12f,$"Shocked, the same blow costs {shocked:F1} posture instead of {plain:F1}");
        s.Clear(StatusKind.Shocked);
        // Reactions: one each, and they never set off another.
        int before=s.Reactions;
        s.Give(StatusKind.Wet);s.Give(StatusKind.Shocked);
        float longer=s.Left(StatusKind.Shocked);bool dried=!s.Has(StatusKind.Wet);int r1=s.Reactions-before;string n1=s.LastReaction;
        s.Clear(StatusKind.Shocked);
        s.Give(StatusKind.Oiled);s.Give(StatusKind.Burning);
        float blaze=s.Left(StatusKind.Burning);int flames=s.Stacks(StatusKind.Burning);bool clean=!s.Has(StatusKind.Oiled);string n2=s.LastReaction;
        s.Give(StatusKind.Wet);
        bool doused=!s.Has(StatusKind.Burning) && !s.Has(StatusKind.Wet);string n3=s.LastReaction;
        s.Give(StatusKind.Frostbite);s.Give(StatusKind.Burning);
        bool thawed=!s.Has(StatusKind.Frostbite) && !s.Has(StatusKind.Burning);
        Check(r1==1 && dried && longer>rules.For(StatusKind.Shocked).seconds*1.8f && n1=="Conducted" && clean && flames==2 && blaze>rules.For(StatusKind.Burning).seconds*1.4f && n2=="Ignited" && doused && n3=="Doused" && thawed && s.Reactions-before==4 && s.Count==0,
            $"wet and lightning: shock lasts {longer:F0}s and the water is used up; oil and fire: two stacks for {blaze:F0}s; water douses a burn; fire thaws frost. Four applications, four reactions, nothing left over");
        Object.Destroy(mob.gameObject);
        yield return null;
        // Resistance: the Brute's hide halves a bleed; something that is neither creature nor player (a boss) keeps 40% and cannot be silenced.
        mob=Spawn("Brute",arena+Vector3.forward*8,true);
        yield return null;
        var b=StatusBearer.Of(mob);
        b.Give(StatusKind.Bleeding);b.Give(StatusKind.Burning);
        float bleed=b.Left(StatusKind.Bleeding),burn=b.Left(StatusKind.Burning);
        b.Give(StatusKind.Weakened);
        float dealt=StatusBearer.DealtBy(mob);
        var idol=new GameObject("Boss stand-in");idol.transform.position=arena+new Vector3(-20,0,10);
        var idolLife=idol.AddComponent<Health>();idolLife.ConfigureState(500,500,false);
        var boss=StatusBearer.Of(idolLife);
        bool mute=!boss.Give(StatusKind.Silenced);boss.Give(StatusKind.Poisoned);boss.Give(StatusKind.Regeneration);
        float bossPoison=boss.Left(StatusKind.Poisoned),bossHelp=boss.Left(StatusKind.Regeneration);
        Check(Mathf.Abs(bleed-rules.For(StatusKind.Bleeding).seconds*.5f)<.2f && Mathf.Abs(burn-rules.For(StatusKind.Burning).seconds)<.2f && b.Resisted>=1 && Mathf.Approximately(dealt,.7f) &&
            mute && Mathf.Abs(bossPoison-rules.For(StatusKind.Poisoned).seconds*rules.bossKeep)<.3f && Mathf.Abs(bossHelp-rules.For(StatusKind.Regeneration).seconds)<.3f,
            $"a Brute bleeds for {bleed:F1}s where others bleed {rules.For(StatusKind.Bleeding).seconds}s but burns as long as anything ({burn:F1}s); weakened it deals {dealt:P0}; a boss cannot be silenced and keeps {bossPoison:F1}s of a {rules.For(StatusKind.Poisoned).seconds}s poison");
        Object.Destroy(idol);Object.Destroy(mob.gameObject);
        yield return null;

        // --- On a player -----------------------------------------------------------------------------------------
        PlacePlayer(arena);
        hp.ConfigureState(200,200,false);
        var me=StatusBearer.Of(p);
        // The Scavenger above sometimes got round the screen and landed a blow, and one blow in four poisons: start clean.
        me.Cleanse();
        var feet=p.GetComponent<WeightMovement>();
        var caster=p.GetComponent<AbilityCaster>();
        CharacterSkills.Learn("mage_light",out _);CharacterSkills.Learn("phantom_step",out _);CharacterSkills.Learn("frost_nova",out _);CharacterSkills.Learn("purification",out _);
        hp.TakeDamage(100);
        foreach(var _ in Hold(1))yield return null;
        int idle=hp.CurrentHealth;
        foreach(var _ in Hold(3))yield return null;
        int drift=idle-hp.CurrentHealth;
        int ph=hp.CurrentHealth;
        me.Give(StatusKind.Poisoned);
        foreach(var _ in Hold(4.3f))yield return null;
        int poisoned=ph-hp.CurrentHealth;
        me.Clear(StatusKind.Poisoned);
        ph=hp.CurrentHealth;
        me.Give(StatusKind.Regeneration);
        foreach(var _ in Hold(3.3f))yield return null;
        int healed=hp.CurrentHealth-ph;
        me.Clear(StatusKind.Regeneration);
        Check(poisoned==4 && healed==9 && drift==0,$"on a player (drift {drift}, stacks {me.Stacks(StatusKind.Poisoned)}) Poison takes 2 every two seconds ({poisoned} in four) and Regeneration gives back 3 a second ({healed} in three)");
        float mana=c.Mana;
        me.Give(StatusKind.Cursed);
        foreach(var _ in Hold(2))yield return null;
        float drained=mana-c.Mana;
        me.Give(StatusKind.Silenced);
        string magic=caster.Unusable(AbilityLibrary.Get("mage_light")),martial=caster.Unusable(AbilityLibrary.Get("phantom_step"));
        me.Give(StatusKind.Blessed);
        float speed=feet.normalMoveSpeed;
        me.Give(StatusKind.Haste);
        float quick=feet.normalMoveSpeed;
        me.Give(StatusKind.Frostbite);
        float both=me.Move;
        // Purification, cast for real.
        me.Clear(StatusKind.Silenced);
        caster.ResetCooldowns();
        bool cast=caster.CastFor(AbilityLibrary.Get("purification"));
        foreach(var _ in Hold(1.2f))yield return null;
        bool pure=!me.Has(StatusKind.Cursed) && !me.Has(StatusKind.Frostbite) && me.Has(StatusKind.Blessed) && me.Has(StatusKind.Haste);
        me.Clear(StatusKind.Haste);me.Clear(StatusKind.Blessed);
        Check(drained>4 && magic=="Silenced" && martial!="Silenced" && Mathf.Approximately(quick,speed*1.25f) && both<1 && cast && pure && Mathf.Approximately(feet.normalMoveSpeed,speed) && me.Count==0,
            $"a curse drains mana ({drained:F1} in 2s); silence stops a spell and not a stamina ability; haste lifts walking speed from {speed} to {quick} and is gone after; Purification, cast, removes curse and frostbite and leaves the blessing and the haste");
        // Frost Nova, cast for real, leaves Frostbite; a creature's blow can leave its own mark.
        // Super-prompt section 12: Frost Nova is cast through a Magic Conduit, so a staff is put in the hand first.
        {
            var pack=p.GetComponent<Inventory>();var staff=Resources.Load<ItemDefinition>("Loadout/Staff");
            pack.AddItem(staff.Create());
            for(float end=Time.time+3;Time.time<end && !pack.Equip(pack.items.FindIndex(i=>i.definition==staff),GearSlot.MainHand);)yield return null;
            foreach(var _ in Hold(.6f))yield return null;
            if(!c.Weapon)pack.ToggleDraw();
            foreach(var _ in Hold(1.2f))yield return null;
        }
        mob=Spawn("Scavenger",arena+Vector3.forward*2.5f,true);
        mob.Life.ConfigureState(400,400,false);
        yield return null;
        caster.ResetCooldowns();
        bool nova=caster.CastFor(AbilityLibrary.Get("frost_nova"));
        foreach(var _ in Hold(1))yield return null;
        bool frozen=StatusBearer.Of(mob,false) && StatusBearer.Of(mob).Has(StatusKind.Frostbite);
        // Dice that roll under the Scavenger's one in four, and dice that do not.
        System.Random Dice(bool under){for(int seed=1;;seed++){if(new System.Random(seed).NextDouble()<.25==under)return new System.Random(seed);}}
        StatusBearer.Bitten(mob,hp,Dice(false));bool spared=!me.Has(StatusKind.Poisoned);
        StatusBearer.Bitten(mob,hp,Dice(true));bool bitten=me.Has(StatusKind.Poisoned);
        Check(nova && frozen && spared && bitten,"Frost Nova leaves Frostbite on what it hurts; a Scavenger's blow poisons one time in four");
        me.Cleanse();
        Object.Destroy(mob.gameObject);
        yield return null;

        // --- Floors ----------------------------------------------------------------------------------------------
        hp.ConfigureState(900,900,false);
        var spot=arena+new Vector3(14,0,4);
        var pool=StatusZone.Make(null,"lab.water",spot,ZoneKind.Water,2);
        var slick=StatusZone.Make(null,"lab.oil",spot+Vector3.right*8,ZoneKind.Oil,1.6f);
        PlacePlayer(spot);
        foreach(var _ in Hold(.6f))yield return null;
        bool wet=me.Has(StatusKind.Wet);
        PlacePlayer(spot+Vector3.right*8);
        foreach(var _ in Hold(.6f))yield return null;
        bool oiled=me.Has(StatusKind.Oiled) && slick.kind==ZoneKind.Oil;
        // A fire spell landing beside it.
        int lit=StatusZone.Kindle(spot+Vector3.right*9.5f,3);
        foreach(var _ in Hold(.6f))yield return null;
        bool ablaze=slick.kind==ZoneKind.Fire && lit==1 && me.Has(StatusKind.Burning) && me.Stacks(StatusKind.Burning)==2 && !me.Has(StatusKind.Oiled) && StatusZone.Kindle(spot+Vector3.right*8,3)==0;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Status_OilFire",spot+Vector3.right*8+Vector3.up,60,4f);
        PlacePlayer(spot);
        foreach(var _ in Hold(.6f))yield return null;
        bool out_=!me.Has(StatusKind.Burning);
        // A burning thing walking into oil.
        var second=StatusZone.Make(null,"lab.oil2",spot+Vector3.forward*8,ZoneKind.Oil,1.6f);
        PlacePlayer(spot+Vector3.forward*14);
        me.Cleanse();me.Clear(StatusKind.Wet);
        yield return null;
        me.Give(StatusKind.Burning);
        PlacePlayer(spot+Vector3.forward*8);
        foreach(var _ in Hold(.6f))yield return null;
        bool carried=second.kind==ZoneKind.Fire && second.Ignitions==1;
        PlacePlayer(arena);
        foreach(var _ in Hold(8.5f))yield return null;
        Check(wet && oiled && ablaze && out_ && carried && !slick && !second && pool,
            "a puddle wets and spilt oil clings; a fire spell landing by the oil sets it alight once, and someone oiled standing in it burns twice as deep; stepping into water puts them out; a burning body walking into oil lights it; the fire burns out and the oil is gone, the water stays");
        Object.Destroy(pool.gameObject);
        // Death ends everything.
        hp.ConfigureState(30,30,false);
        me.Cleanse();me.Give(StatusKind.Regeneration);me.Give(StatusKind.Bleeding);me.Give(StatusKind.Bleeding);me.Give(StatusKind.Bleeding);me.Clear(StatusKind.Regeneration);
        hp.TakeDamage(26);
        foreach(var _ in Hold(2.5f))yield return null;
        bool died=hp.IsDead;
        yield return null;
        Check(died && me.Count==0,"a bleed can finish someone already nearly dead, and the dead carry no statuses");
        Object.Destroy(screen);
        bruteDef.patrol=wander;scavDef.patrol=wanderS;
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }
}
