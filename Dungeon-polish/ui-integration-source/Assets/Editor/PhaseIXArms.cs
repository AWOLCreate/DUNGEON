using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase IX M9: the six weapon families, each measured against the sword on the same target.
//   Unity -batchmode -executeMethod PhaseIIITest.Arms
public static partial class PhaseIIITest
{
    static IEnumerator ArmsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(900,900,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=true;
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        var keys=DungeonFixtures.Armory;
        var defs=keys.ToDictionary(k=>k,k=>Resources.Load<ItemDefinition>("Loadout/"+k));
        var sword=c.Weapon;
        var arrowDef=Resources.Load<ItemDefinition>("Loadout/Arrow");
        IEnumerable<AttackDefinition> Every(CombatMoveset m){foreach(var a in m.combo)yield return a;yield return m.heavy;if(m.rushLight!=null && m.rushLight.Valid)yield return m.rushLight;if(m.rushHeavy!=null && m.rushHeavy.Valid)yield return m.rushHeavy;foreach(var a in m.moves)yield return a;}
        string Line(CombatMoveset m)=>string.Join(">",m.combo.Select(a=>a.clip));
        bool whole=defs.Values.All(d=>d && d.category==ItemKind.Weapon && d.twoHanded && d.equippedModel && d.worldPrefab && d.icon && d.moveset && d.moveset.Valid && d.durability>0 && d.weight>0 && d.description.Length>40 &&
            Every(d.moveset).All(a=>a.Valid) && Every(d.moveset).Select(a=>a.id).Distinct().Count()==Every(d.moveset).Count());
        bool own=defs.Values.Select(d=>d.moveset).Distinct().Count()==6 && defs.Values.All(d=>d.moveset!=sword.moveset) &&
            defs.Where(k=>k.Key!="Longbow").All(k=>Line(k.Value.moveset)!=Line(sword.moveset)) && defs.Where(k=>k.Key!="Longbow").Select(k=>Line(k.Value.moveset)).Distinct().Count()==5;
        Check(whole && own && arrowDef && arrowDef.stackLimit==30 && arrowDef.worldPrefab,
            "six families exist as items with a model, pickup, icon, weight, durability and a moveset of their own; no two share a combination and none has the sword's: "+
            string.Join(", ",defs.Where(k=>k.Key!="Longbow").Select(k=>k.Key+" "+Line(k.Value.moveset))));

        // One sleeping target, hard to kill, that everything is measured on.
        PlacePlayer(arena);
        var post0=new GameObject("Arms target");
        var dum=post0.AddComponent<Health>();dum.ConfigureState(9000,9000,false);
        post0.AddComponent<BoxCollider>().size=new Vector3(.72f,1.34f,.3f);
        yield return null;
        var arts=(WeaponArts)null;
        int dmg=0;float post=0,took=0,cost=0;string id="";StrikeSource src=default;bool began=false;
        void Stand(float far)
        {
            post0.transform.position=arena+Vector3.forward*far+Vector3.up*.96f;
            PlacePlayer(arena);
            Physics.SyncTransforms();
        }
        IEnumerable Swing(bool heavy)
        {
            foreach(var _ in Run(Rest()))yield return null;
            int h=dum.CurrentHealth;float v=0,s=c.Stamina,low=s,peak=0,t=Time.time;
            began=c.Request(heavy);id=began && c.Attack!=null?c.Attack.id:"";src=began && c.Attack!=null?c.Attack.source:default;
            while(c.Attack!=null){low=Mathf.Min(low,c.Stamina);if(c.Attack!=null && c.Phase==CombatPhase.Active)peak=Mathf.Max(peak,c.PostureScale*(c.ComboIndex<0?2:1));yield return null;}
            took=Time.time-t;dmg=h-dum.CurrentHealth;post=peak-v;cost=s-low;
        }
        IEnumerable Wield(string key)
        {
            foreach(var _ in Run(Rest()))yield return null;
            var d=defs[key];
            if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
            bag.Equip(bag.items.FindIndex(i=>i.definition==d),GearSlot.MainHand);
            float until=Time.time+3;
            while((c.Weapon!=d || !c.CanInteract) && Time.time<until)yield return null;
            arts=WeaponArts.Of(c);
        }
        // The sword, for comparison.
        Stand(1.3f);
        foreach(var _ in Swing(false))yield return null;
        int swordDmg=dmg;float swordPost=post,swordTook=took,swordCost=cost;
        Check(swordDmg>0 && swordPost>0,$"the sword's opening cut on this target: {swordDmg} damage, posture pressure {swordPost:F2}, {swordTook:F2}s, {swordCost:F0} stamina");

        // Greatsword.
        foreach(var _ in Wield("Greatsword"))yield return null;
        Stand(1.7f);
        foreach(var _ in Swing(false))yield return null;
        int gsDmg=dmg;float gsPost=post,gsTook=took,gsCost=cost;
        Check(c.Weapon==defs["Greatsword"] && gsDmg>swordDmg*1.4f && gsTook>swordTook*1.3f && gsCost>swordCost*1.3f && gsPost>swordPost*1.2f && c.Style.heavy.charge && c.Style.mitigation>sword.moveset.mitigation,
            $"greatsword from 1.7 m: {gsDmg} damage and posture pressure {gsPost:F2} a sweep, but {gsTook:F2}s and {gsCost:F0} stamina; its heavy can be charged and it guards better than the sword");

        // Spear: reach, and a wall.
        foreach(var _ in Wield("Spear"))yield return null;
        Stand(2.35f);
        foreach(var _ in Swing(false))yield return null;
        int far=dmg;string thrust=id;
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name="Test wall";wall.transform.position=arena+Vector3.forward*1.45f+Vector3.up;wall.transform.localScale=new Vector3(3,2.4f,.12f);
        Physics.SyncTransforms();
        foreach(var _ in Swing(false))yield return null;
        int through=dmg;
        Object.Destroy(wall);
        yield return null;
        Check(far>0 && thrust=="spear.Stab" && through==0 && c.Style.combo.All(a=>a.clip=="Stab" || a.clip=="LungeThrust") && c.Style.heavy.charge && c.Style.heavy.clip=="Lunge",
            $"spear: a thrust reaches a target 2.35 m away for {far}; the same thrust with a wall between does nothing; its combination is three thrusts and its heavy a charged lunge");

        // Warhammer.
        foreach(var _ in Wield("Warhammer"))yield return null;
        Stand(1.5f);
        foreach(var _ in Swing(false))yield return null;
        int whDmg=dmg;float whPost=post,whTook=took,whCost=cost;
        c.SetGuardInput(true,GuardSector.Front);
        yield return null;yield return null;
        bool parrying=c.Phase==CombatPhase.Parry;
        c.SetGuardInput(false);
        Check(whDmg>0 && whPost>gsPost*1.25f && whPost>swordPost*1.9f && whTook>gsTook && whCost>gsCost && !c.Style.allowParry && !parrying && c.Style.combo.Length==2 && !Every(c.Style).Any(a=>a.direction==AttackDirection.Thrust),
            $"warhammer: posture pressure {whPost:F2} a blow (greatsword {gsPost:F2}, sword {swordPost:F2}) for {whDmg} damage, the slowest and dearest swing here ({whTook:F2}s, {whCost:F0} stamina); two blows only, no thrust, and raising it never parries");

        // Battleaxe: hurts more than the greatsword, and one wound in three bleeds.
        foreach(var _ in Wield("Battleaxe"))yield return null;
        Stand(1.5f);
        System.Random Dice(bool under,double chance){for(int seed=1;;seed++){if(new System.Random(seed).NextDouble()<chance==under)return new System.Random(seed);}}
        var bleeder=StatusBearer.Of(dum);
        arts.dice=Dice(false,.35);
        foreach(var _ in Swing(false))yield return null;
        int axeDmg=dmg;float axePost=post,axeTook=took;bool dry=!bleeder.Has(StatusKind.Bleeding);
        arts.dice=Dice(true,.35);
        foreach(var _ in Swing(false))yield return null;
        bool bleeds=bleeder.Has(StatusKind.Bleeding);
        bleeder.Cleanse();arts.dice=null;
        Check(axeDmg>0 && dry && bleeds && axePost<whPost && axeTook<whTook && c.Style.mitigation<defs["Greatsword"].moveset.mitigation && axeDmg/axeTook>gsDmg/gsTook,
            $"battleaxe: {axeDmg} damage a sweep with posture pressure {axePost:F2} in {axeTook:F2}s; a wound bleeds when the dice say so and not otherwise; it does more damage a second than the greatsword ({axeDmg/axeTook:F0} against {gsDmg/gsTook:F0}), guards worse, and breaks posture less than the hammer");

        // Dual daggers: two hands by turns, one wound per strike.
        foreach(var _ in Wield("Dagger"))yield return null;
        Stand(.8f);
        var twin=arts?arts.Twin:null;
        bool paired=twin && twin.parent && twin.parent.name=="LeftGrip" && twin.gameObject.activeInHierarchy;
        foreach(var _ in Run(Rest()))yield return null;
        int landed=c.Confirmed,life=dum.CurrentHealth;float began2=Time.time;
        var order=new List<StrikeSource>();var hurt=new List<int>();var why=new List<string>();bool shotLeft=false;
        // Keep asking; note each strike as it begins and what the target lost by the time the next one began.
        int last=-1;float limit=Time.time+6;
        while(order.Count<4 && Time.time<limit)
        {
            c.Request(false);
            if(c.Attack!=null && c.Sequence!=last)
            {
                if(last>=0){hurt.Add(life-dum.CurrentHealth);life=dum.CurrentHealth;}
                last=c.Sequence;order.Add(c.Attack.source);why.Add(c.Attack.clip);
            }
            if(order.Count==2 && c.Phase==CombatPhase.Active && !shotLeft){shotLeft=true;CombatLabCheck.Capture(p.playerCamera,"Hunt/Arms_DaggerLeft",p.transform.position+Vector3.up*1.2f,60,1.6f);}
            yield return null;
        }
        while(c.Attack!=null && c.Sequence==last)yield return null;
        hurt.Add(life-dum.CurrentHealth);
        foreach(var _ in Run(Rest()))yield return null;
        float four=Time.time-began2;
        int hits=c.Confirmed-landed;
        foreach(var _ in Swing(false))yield return null;
        Check(paired && hits==4 && hurt.Count==4 && hurt.All(x=>x>0) && order.Count==4 && order[0]==StrikeSource.Equipped && order[1]==StrikeSource.LeftHand && order[2]==StrikeSource.Equipped && order[3]==StrikeSource.LeftHand &&
            four<swordTook*4 && took<swordTook*.8f && cost<swordCost && post<swordPost && c.Style.mitigation<sword.moveset.mitigation,
            $"daggers: a second dagger is in the left hand; four strikes go right, left, right, left in {four:F2}s and wound {hits} times ({string.Join("/",hurt)}; {string.Join(", ",why)}), never twice for one strike; each is quicker ({took:F2}s) and cheaper ({cost:F0}) than a sword cut, with less posture and a thinner guard");
        Stand(2.35f);
        foreach(var _ in Swing(false))yield return null;
        Check(dmg==0,"a dagger does not reach the target the spear reached at 2.35 m");
        foreach(var _ in Wield("Greatsword"))yield return null;
        yield return null;
        Check(!twin,"putting the daggers away takes the second one out of the left hand");

        // --- Longbow ------------------------------------------------------------------------------------------------
        Object.Destroy(post0);
        yield return null;
        BowTuning.Live.keep=1;
        foreach(var _ in Wield("Longbow"))yield return null;
        var butt=new GameObject("Archery butt");butt.transform.position=arena+Vector3.forward*12+Vector3.up;
        var mark=butt.AddComponent<Health>();mark.ConfigureState(9000,9000,false);
        butt.AddComponent<BoxCollider>().size=new Vector3(1,2,.4f);
        Vector3 centre=butt.transform.position;
        PlacePlayer(arena);
        Physics.SyncTransforms();
        yield return null;
        var pace=StatusBearer.Of(p);
        c.Press();
        yield return null;
        bool empty=!arts.Drawing && arts.LastNotice=="No arrows" && c.Attack==null;
        c.Release();
        bag.AddItem(arrowDef.Create(4));
        c.Press();
        foreach(var _ in Hold(.15f))yield return null;
        bool nocking=arts.Drawing && arts.Charge==0;
        c.Release();
        yield return null;
        bool kept=arts.Arrows==4 && arts.Loosed==0 && c.Attack==null;
        // A full draw.
        float breath=c.Stamina;
        c.Press();
        float paid=breath-c.Stamina;
        foreach(var _ in Hold(.9f))yield return null;
        float half=arts.Charge,halfString=arts.StringDraw;
        foreach(var _ in Hold(.8f))yield return null;
        bool full=arts.Drawing && arts.Charge>=1 && Mathf.Approximately(pace.Hinder,BowTuning.Live.slow) && arts.StringDraw>halfString && halfString>.05f && half>.3f && half<.7f && paid>=5;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Arms_BowDrawn",p.transform.position+Vector3.up*1.2f,70,2.2f);
        int markLife=mark.CurrentHealth;
        // The archer looks at the mark: the arrow goes where the middle of the screen is.
        p.playerCamera.transform.LookAt(centre);
        c.Release();
        var shot=arts.Last;
        bool flying=shot && !shot.Done && arts.Arrows==3 && mark.CurrentHealth==markLife && Mathf.Approximately(pace.Hinder,1);
        float flightStart=Time.time;
        while(shot && !shot.Done && Time.time<flightStart+3)yield return null;
        float flight=Time.time-flightStart;
        int struck=markLife-mark.CurrentHealth;
        Check(empty && nocking && kept && full && flying && shot.Victim==mark && struck>0 && struck==shot.Dealt && flight>.1f && shot.Travelled>9,
            $"longbow: no arrows, no draw; a press let go early looses nothing and keeps the arrow; a held draw fills ({half:P0} at 0.9s, full at 1.7s), pulls the string back, slows the archer to {BowTuning.Live.slow:P0} pace; the arrow is in the air for {flight:F2}s over {shot.Travelled:F1} m before it wounds for {struck}, and nothing is hurt until it arrives");
        // The same line with a wall in it: the arrow stops at the wall and can be picked up.
        var screen=GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.name="Test screen";screen.transform.position=arena+Vector3.forward*6+Vector3.up*1.5f;screen.transform.localScale=new Vector3(4,3,.2f);
        Physics.SyncTransforms();
        markLife=mark.CurrentHealth;
        var from=p.transform.position+Vector3.up*1.5f;
        var blocked=arts.Fire(from+Vector3.forward*.4f,Vector3.forward,1);
        flightStart=Time.time;
        while(!blocked.Done && Time.time<flightStart+3)yield return null;
        bool stopped=blocked.Stopped==screen.GetComponent<Collider>() && mark.CurrentHealth==markLife && blocked.Left && Mathf.Abs(blocked.End.z-(arena.z+5.9f))<.25f;
        int had=arts.Arrows;
        bool back=blocked.Left && bag.Collect(blocked.Left) && arts.Arrows==had+1;
        Object.Destroy(screen);
        yield return null;
        // A weak draw against a full one, along the same line.
        markLife=mark.CurrentHealth;
        var weak=arts.Fire(from+Vector3.forward*.4f,(centre-from).normalized,.25f);
        float weakSpeed=weak.Speed;
        flightStart=Time.time;
        while(!weak.Done && Time.time<flightStart+4)yield return null;
        float weakTime=Time.time-flightStart;int weakHurt=weak.Dealt;float sag=from.y-weak.End.y;
        var strong=arts.Fire(from+Vector3.forward*.4f,(centre-from).normalized,1);
        float strongSpeed=strong.Speed;
        flightStart=Time.time;
        while(!strong.Done && Time.time<flightStart+4)yield return null;
        float strongTime=Time.time-flightStart;
        Check(stopped && back && weakSpeed<strongSpeed*.5f && weakTime>strongTime*1.8f && strong.Dealt>0 && (weak.Victim==null || weakHurt<strong.Dealt*.5f),
            $"an arrow loosed at a wall stops in the wall, hurts nothing behind it and can be picked up again; a weak draw flies at {weakSpeed:F0} m/s against {strongSpeed:F0}, takes {weakTime:F2}s against {strongTime:F2}s, drops {sag:F1} m over the distance and does {weakHurt} against {strong.Dealt}");
        // A blow breaks the draw; the bow never swings; an archer is not safe.
        c.Press();
        foreach(var _ in Hold(.6f))yield return null;
        bool drawing=arts.Drawing;
        int quiver=arts.Arrows;
        hp.TakeDamage(5);
        yield return null;
        bool broken=drawing && !arts.Drawing && arts.LastNotice=="The draw is broken" && Mathf.Approximately(pace.Hinder,1);
        c.Release();
        yield return null;
        Check(broken && arts.Arrows==quiver && c.Attack==null && c.Style.mitigation<=.2f && !c.Style.allowParry,
            "being struck breaks a draw and the arrow is kept; the attack button never swings the bow; it guards a fifth of a blow and cannot parry");
        Object.Destroy(butt);
        BowTuning.Live.keep=.7f;
        SenseTuning.Live.hearing=true;
        hp.ConfigureState(100,100,false);
    }
}
