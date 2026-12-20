using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// CastCheck.Delivery: every way a spell is delivered (super-prompt section 14), cast for real through the gear that
// changes it, with the geometry, the scaling and the walls checked, and one picture of each from the caster's eyes.
public static partial class CastCheck
{
    static MonsterBrain PinnedAt(Vector3 offset,string kind="Hunt/Scavenger")
    {
        var m=Mob(0,kind);
        m.transform.position=home+new Vector3(offset.x,-.14f,offset.z);
        pinned.Add((m,m.transform.position));
        return m;
    }
    static int Missiles()=>Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).Count(e=>e.GetComponent<TrailRenderer>());
    // One cast of slot 0 at a point; what came of it.
    static float flight;static bool missile,castDone;static int[] harm=new int[4];static CastContext used;
    static IEnumerable CastAt(AbilityDefinition a,Vector3 at,string shot,params MonsterBrain[] watch)
    {
        Home();
        foreach(var _ in Seconds(.6f))yield return null;
        Face(at);Fresh();foreach(var _ in Ready())yield return null;
        Face(at);yield return null;
        used=CastingContext.For(combat,a);
        var life=watch.Select(m=>m?m.Life.CurrentHealth:0).ToArray();
        int casts=caster.Casts,fails=caster.SpawnFailures+caster.Cancelled+caster.Rejected+caster.Interrupted;
        foreach(var _ in Tap(0))yield return null;
        for(float end=Time.time+a.castTime+2;Time.time<end && caster.Casts==casts && caster.SpawnFailures+caster.Cancelled+caster.Rejected+caster.Interrupted==fails;)yield return null;
        castDone=caster.Casts>casts;
        float t0=Time.time;
        missile=Missiles()>0;
        yield return null;
        missile|=Missiles()>0;
        bool Hurt()=>watch.Length>0 && watch[0] && watch[0].Life.CurrentHealth<life[0];
        float hitAt=Hurt()?Time.time:-1;
        if(shot!=null)
        {
            // Pictured a moment after it is let go: a missile in the air, a burst or a ring opened out.
            foreach(var _ in Frames(missile?7:used.manifestation==Manifestation.Self?14:5)){yield return null;if(hitAt<0 && Hurt())hitAt=Time.time;}
            Shot(shot,true,false);
        }
        for(float end=Time.time+2.5f;Time.time<end && hitAt<0;){yield return null;if(Hurt())hitAt=Time.time;}
        flight=(hitAt<0?Time.time:hitAt)-t0;
        foreach(var _ in Seconds(.25f))yield return null;
        for(int i=0;i<harm.Length;i++)harm[i]=i<watch.Length && watch[i]?life[i]-watch[i].Life.CurrentHealth:0;
        Debug.Log($"CAST data {a.displayName} {used.manifestation}: caster {p.transform.position-home} yaw {p.transform.eulerAngles.y:0.#}, burst at {caster.LastBurst.point-home} r {caster.LastBurst.radius:0.##}, watched {string.Join(" / ",watch.Select(m=>m?(m.transform.position-home).ToString():"-"))}, size {(watch.Length>0 && watch[0]?watch[0].Size:0):0.##}, harm {string.Join(",",harm)}, flight {flight:F2}");
        foreach(var _ in Settle())yield return null;
    }
    static float Expected(AbilityDefinition a,CastContext c)=>EquipmentStats.SpellPower(CharacterStats.AbilityPower(a.category)-1,c.conductivity,EquipmentStats.WornBonus(bag,a.category));

    static IEnumerator DeliveryRun()
    {
        foreach(var _ in Arm(StartingPreset.Knight))yield return null;
        Time.captureFramerate=60;
        hp.Invulnerable=true;
        // Intelligence and Faith, so that conductivity has something to act on.
        CharacterSkills.AwardCampaign("cast-delivery",20,out _);
        var plan=new int[CharacterStats.Count];plan[(int)CharacterStats.Attribute.Intelligence]=10;
        CharacterSkills.Allocate(plan,out _);
        yield return null;
        var fire=AbilityLibrary.Get("fireball");var lance=AbilityLibrary.Get("ice_lance");
        CharacterSkills.Equip(0,"fireball",out _);
        var grip=HandGrip.Of(combat);
        var staff=Item("Loadout/Staff");var symbol=Item("Loadout/Symbol");var scepter=Item("Armory/ArmoryPilgrimScepter");var mace=Item("Loadout/Mace");

        // What the data says, for every conduit in the game and both grips.
        foreach(var (item,name) in new[]{(staff,"staff"),(symbol,"seal"),(scepter,"scepter"),(mace,"blessed mace")})
            Debug.Log($"CAST data Fireball through the {name} ({Grips.Conduit(item)}): one hand {SpellConduits.Deliver(fire,item,false)}, conductivity {Grips.Conductivity(item,false,fire.category):0.##}; two hands {SpellConduits.Deliver(fire,item,true)}, conductivity {Grips.Conductivity(item,true,fire.category):0.##}");
        var conduits=Resources.LoadAll<ItemDefinition>("").Where(i=>i && Grips.Conduit(i)!=ConduitKind.None).ToArray();
        var overridden=AbilityLibrary.All.Where(a=>a.unavailable==null && conduits.Any(i=>SpellConduits.Deliver(a,i,false).source!="spell" || SpellConduits.Deliver(a,i,true).source!="spell")).Select(a=>a.id).ToList();
        Ok(overridden.Count==1 && overridden[0]=="fireball",$"spells with an item-and-grip override on any of the {conduits.Length} conduit items: {string.Join(", ",overridden)}");

        // The ground plan: A straight ahead at 8 m, B 2.9 m to its right, C 4.3 m to its right.
        MonsterBrain A=null,B=null,C=null;
        void Field(){Unpin();A=PinnedAt(new Vector3(0,0,8));B=PinnedAt(new Vector3(2.9f,0,8));C=PinnedAt(new Vector3(4.3f,0,8));}
        var seen=new Dictionary<string,(float power,int harm)>();

        // --- Staff, one hand: the spell's own missile ------------------------------------------------------------
        foreach(var _ in Kit("Loadout/Staff",null))yield return null;
        Field();foreach(var _ in Frames(4))yield return null;
        foreach(var _ in CastAt(fire,A.Center,"Delivery_Staff_OneHand_Projectile",A,B,C))yield return null;
        float flyStaff=flight;
        seen["staff one hand"]=(Expected(fire,used),harm[0]);
        Ok(castDone && used.manifestation==Manifestation.Projectile && missile && harm[0]>0 && harm[1]>0 && harm[2]==0 && harm[1]==harm[0],
            $"staff in one hand: a missile ({flight:F2} s to 8 m) that bursts {fire.radius:0.#} m wide: A {harm[0]}, B at 2.9 m {harm[1]}, C at 4.3 m {harm[2]}");

        // --- Staff, two hands: set down at once, half as wide again ---------------------------------------------------
        grip.Request(HandGrip.Hand.Main);
        foreach(var _ in Seconds(.4f))yield return null;foreach(var _ in Free())yield return null;
        Field();foreach(var _ in Frames(4))yield return null;
        foreach(var _ in CastAt(fire,A.transform.position+Vector3.up*.1f,"Delivery_Staff_TwoHands_Area",A,B,C))yield return null;
        seen["staff two hands"]=(Expected(fire,used),harm[0]);
        Ok(castDone && used.twoHanded && used.manifestation==Manifestation.Area && !missile && flight<.1f && harm[0]>0 && harm[1]>0 && harm[2]>0,
            $"staff braced in two hands: no missile, lands at once ({flight:F2} s) and {fire.radius*1.5f:0.#} m wide: A {harm[0]}, B {harm[1]}, C at 4.3 m {harm[2]}");
        // A wall between: the blast is set down on this side and does not reach through.
        {
            Field();
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Trial wall";
            wall.transform.position=home+new Vector3(2,1.5f,6.6f);wall.transform.localScale=new Vector3(14,4,.3f);
            Physics.SyncTransforms();
            foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(fire,home+new Vector3(0,.3f,6.4f),null,A,B,C))yield return null;
            Ok(castDone && harm[0]==0 && harm[1]==0 && harm[2]==0,$"aimed at the foot of a wall 1.4 m in front of them, the wide blast hurts nobody behind it (A {harm[0]}, B {harm[1]}, C {harm[2]})");
            Object.Destroy(wall);
        }

        // --- Seal (the holy symbol) beside a sword: a quick, tight spark --------------------------------------------------
        foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Symbol"))yield return null;
        Field();foreach(var _ in Frames(4))yield return null;
        foreach(var _ in CastAt(fire,A.Center,"Delivery_Seal_FastProjectile",A,B,C))yield return null;
        seen["seal"]=(Expected(fire,used),harm[0]);
        Ok(castDone && used.conduit==symbol && used.manifestation==Manifestation.Projectile && missile && harm[0]>0 && harm[1]==0 && harm[2]==0 && flight<flyStaff*.8f && flight>flyStaff*.5f,
            $"seal: a missile half as fast again ({flight:F2} s against the staff's {flyStaff:F2} s) with a tighter burst ({fire.radius*.7f:0.#} m): A {harm[0]}, B at 2.9 m {harm[1]}");

        // --- Scepter: set down, a little wider, and it lingers 3 s ------------------------------------------------------------
        foreach(var _ in Kit("Armory/ArmoryPilgrimScepter",null))yield return null;
        Field();foreach(var _ in Frames(4))yield return null;
        {
            int ticks=caster.LingerTicks,lingered=caster.LingerHarm;int lifeA=A.Life.CurrentHealth,lifeB=B.Life.CurrentHealth,lifeC=C.Life.CurrentHealth;
            foreach(var _ in CastAt(fire,A.transform.position+Vector3.up*.1f,"Delivery_Scepter_LingeringArea",A,B,C))yield return null;
            int first=harm[0];
            seen["scepter"]=(Expected(fire,used),first);
            bool area=castDone && used.conduit==scepter && used.manifestation==Manifestation.Area && !missile && first>0 && harm[1]>0 && harm[2]==0;
            foreach(var _ in Seconds(1.2f))yield return null;
            Shot("Delivery_Scepter_Linger_Tick",true,false);
            foreach(var _ in Seconds(2.6f))yield return null;
            int total=lifeA-A.Life.CurrentHealth,after=caster.LingerHarm-lingered,n=caster.LingerTicks-ticks;
            int each=Mathf.RoundToInt(first*(Mathf.Max(1,fire.amount/3)/(float)fire.amount));
            int late=caster.LingerHarm;
            foreach(var _ in Seconds(1.5f))yield return null;
            Ok(area && n==3 && Mathf.Abs(after-2*3*each)<=6 && caster.LingerHarm==late && caster.LingerTicks-ticks==3 && lifeC==C.Life.CurrentHealth,
                $"scepter: set down at once {fire.radius*1.2f:0.#} m wide (A {first}, B {harm[1]}, C at 4.3 m {harm[2]}), then a patch that ticks {n} times in 3 s for {after} more to the two standing in it (six of about {each}; the fire it lit burns besides: A lost {total} in all) and then stops");
        }

        // --- Blessed mace: let go at arm's length ---------------------------------------------------------------------
        foreach(var _ in Kit("Loadout/Mace",null))yield return null;
        Unpin();
        {
            var near=PinnedAt(new Vector3(0,0,1.7f));var far=PinnedAt(new Vector3(0,0,6));
            foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(fire,near.Center,"Delivery_Mace_MeleeBurst",near,far))yield return null;
            seen["blessed mace"]=(Expected(fire,used),harm[0]);
            int burst=harm[0];
            // Section 13: one input gives the spell's hit and not a weapon blow as well.
            Ok(castDone && used.conduit==mace && used.manifestation==Manifestation.Melee && !missile && burst>0 && harm[1]==0 && combat.Attack==null,
                $"blessed mace: no missile; a burst at arm's length hurts the creature at 1.7 m ({burst}) and not the one at 6 m ({harm[1]}); no weapon swing rides along with it");
            // A wall nearer than the arm: it bursts on this side.
            Unpin();
            var behind=PinnedAt(new Vector3(0,0,1.7f));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Trial wall";
            wall.transform.position=home+new Vector3(0,1.5f,.85f);wall.transform.localScale=new Vector3(8,4,.3f);
            Physics.SyncTransforms();
            foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(fire,behind.Center,null,behind))yield return null;
            Ok(castDone && harm[0]==0,$"with a wall 0.7 m in front, the burst stays on this side: the creature 1.7 m away behind it takes {harm[0]}");
            Object.Destroy(wall);Unpin();
            // A spell with no override keeps its own delivery through the same mace.
            CharacterSkills.Learn("ice_lance",out _);CharacterSkills.Equip(0,"ice_lance",out _);
            var target=PinnedAt(new Vector3(0,0,7));
            foreach(var _ in Frames(4))yield return null;
            foreach(var _ in CastAt(lance,target.Center,null,target))yield return null;
            Ok(castDone && used.manifestation==Manifestation.Projectile && missile && harm[0]>0,$"Ice Lance through the mace is still its own missile ({used.manifestation}, {harm[0]} harm)");
            CharacterSkills.Equip(0,"fireball",out _);
        }

        // --- Scaling, once: harm follows 1 + attribute share x conductivity -------------------------------------------------
        {
            var basis=seen["staff two hands"];
            var lines=new List<string>();bool right=true;
            foreach(var kv in seen)
            {
                float want=kv.Value.power/basis.power,got=kv.Value.harm/(float)basis.harm;
                right&=Mathf.Abs(want-got)<.05f;
                lines.Add($"{kv.Key} x{got:F2} (power {kv.Value.power:F2}, expected x{want:F2})");
            }
            Ok(right && seen.Values.Select(v=>v.power).Distinct().Count()>=3,$"harm to the creature in the middle, against the braced staff: {string.Join("; ",lines)}");
        }

        // --- The deliveries no item gives Fireball: by the contract, with a stand-in for the hands ------------------------
        foreach(var _ in Kit("Loadout/Staff",null))yield return null;
        Gear(true);
        {
            Field();foreach(var _ in Frames(4))yield return null;
            gearForm=Manifestation.Beam;
            foreach(var _ in CastAt(fire,A.Center,"Delivery_Beam",A,B,C))yield return null;
            Ok(castDone && !missile && flight<.1f && harm[0]>0 && harm[1]>0 && harm[2]==0,$"beam: at once along the aim, bursting where it ends (A {harm[0]}, B {harm[1]}, C {harm[2]})");
            Unpin();
            var by=PinnedAt(new Vector3(1.2f,0,.6f));var off=PinnedAt(new Vector3(0,0,7));
            foreach(var _ in Frames(4))yield return null;
            gearForm=Manifestation.Self;
            foreach(var _ in CastAt(fire,off.Center,"Delivery_Self",by,off))yield return null;
            Ok(castDone && !missile && harm[0]>0 && harm[1]==0,$"self: bursts around the caster whatever is aimed at (beside {harm[0]}, the one aimed at 7 m away {harm[1]})");
            gearForm=Manifestation.Default;
        }
        Gear(false);

        // --- One spell of each delivery, as the catalogue has them --------------------------------------------------------
        {
            foreach(var _ in Kit("Armory/ArmoryIronSword","Loadout/Staff"))yield return null;
            var each=new (string id,Manifestation form)[]{("arcane_bolt",Manifestation.Projectile),("chain_lightning",Manifestation.Beam),("frost_nova",Manifestation.Area),("gravity_well",Manifestation.Sustained),("power_strike",Manifestation.Melee),("divine_barrier",Manifestation.Self)};
            foreach(var (id,form) in each)
            {
                var a=AbilityLibrary.Get(id);
                CharacterSkills.Learn(id,out _);CharacterSkills.Equip(0,id,out _);
                Unpin();
                bool close=form==Manifestation.Melee || form==Manifestation.Area;
                var target=PinnedAt(new Vector3(0,0,close?1.6f:5));
                foreach(var _ in Frames(4))yield return null;
                float barrier=combat.Barrier;
                foreach(var _ in CastAt(a,form==Manifestation.Sustained?target.transform.position:target.Center,"Delivery_"+form+"_"+a.displayName.Replace(" ","").Replace("'",""),target))yield return null;
                int at1=harm[0];
                if(form==Manifestation.Sustained)
                {
                    // It goes on hurting while it stands.
                    int life=target.Life.CurrentHealth;
                    foreach(var _ in Seconds(2.2f))yield return null;
                    at1+=life-target.Life.CurrentHealth;
                    Ok(castDone && used.manifestation==form && life>target.Life.CurrentHealth,$"{a.displayName} is {used.manifestation}: it goes on hurting what stands in it ({at1} in all so far)");
                }
                else if(form==Manifestation.Self)Ok(castDone && used.manifestation==form && combat.Barrier>barrier,$"{a.displayName} is {used.manifestation}: the caster's own barrier rises ({barrier:0} -> {combat.Barrier:0})");
                else Ok(castDone && used.manifestation==form && at1>0 && missile==(form==Manifestation.Projectile),$"{a.displayName} is {used.manifestation}: {(missile?"a missile":"no missile")}, {at1} harm");
            }
        }
        Unpin();
        hp.Invulnerable=false;
    }
}
