using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase X milestone 20 (sections 83-94): every advanced ability cast for real on a test character in the combat lab,
// and the shards that let them be found.
//   DisciplineShards.Make       adds the Skill Shard of every ability that has none (run once; existing shards untouched)
//   PhaseIIITest.Disciplines    the casting suite
public static class DisciplineShards
{
    const string Dir="Assets/Resources/Loadout/Shards/";
    public static void Make()
    {
        AssetDatabase.Refresh();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"ShardPickup.prefab");
        int made=0;
        foreach(var a in AbilityLibrary.All)
        {
            string path=Dir+"Shard_"+a.id+".asset";
            if(a.unavailable!=null || a.price<=0 || AssetDatabase.LoadAssetAtPath<ItemDefinition>(path))continue;
            var d=ScriptableObject.CreateInstance<ItemDefinition>();
            d.id="dungeon.shard."+a.id;
            d.displayName=a.displayName+" Shard";
            d.description=$"A Skill Shard of {a.School}. Carry it out of the dungeon and redeem it at the guild to learn {a.displayName}.";
            d.rarity=a.lectern?"Rare":"Epic";d.category=ItemKind.Valuable;
            d.icon=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+a.category+"ShardIcon.asset");
            d.weight=.5f;d.value=Mathf.RoundToInt(a.price*.35f);d.stackLimit=1;d.teaches=a.id;d.worldPrefab=prefab;
            AssetDatabase.CreateAsset(d,path);made++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"SHARDS {made} new shard definition(s)");
        if(Application.isBatchMode)EditorApplication.Exit(0);
    }
}

public static partial class PhaseIIITest
{
    // Two runs, each inside the lab's time limit: the first six schools, then the last four.
    public static void Disciplines()=>Begin("ixdisc",CombatLabBuild.Scene);
    public static void Disciplines2()=>Begin("ixdisc2",CombatLabBuild.Scene);

    static IEnumerator DisciplinesRun(int part)
    {
        const string store="Dungeon.Character.Skills.Test.Disciplines";
        CharacterSkills.StorageKey=store;
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        SenseTuning.Live.hearing=false;
        var caster=p.GetComponent<AbilityCaster>();
        var look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        var staff=Resources.Load<ItemDefinition>("Loadout/Staff");
        var all=AbilityLibrary.All;
        var added=all.Skip(20).ToList();

        // --- The library ---------------------------------------------------------------------------------------------
        string[] first={"shield_bash","whirlwind","power_strike","phantom_step","iron_guard","piercing_thrust","arcane_bolt","fireball","frost_nova","chain_lightning","gravity_well","blink","healing_light","consecration","divine_barrier","mass_heal","purification","resurrection","mage_light","divine_light"};
        var schools=added.GroupBy(a=>a.discipline).ToDictionary(g=>g.Key,g=>g.Count());
        Check(all.Take(20).Select(a=>a.id).SequenceEqual(first) && added.Count==36 && all.Select(a=>a.id).Distinct().Count()==all.Count && schools.Count==12 && schools.Values.All(n=>n==3),
            $"the first twenty abilities keep their places, and thirty-six more follow, three in each of twelve disciplines: {string.Join(", ",schools.Select(s=>s.Key+" "+s.Value))}");
        var badPose=added.Where(a=>a.pose!=null && !DungeonGait.HasPose(a.pose)).Select(a=>a.id+":"+a.pose).ToList();
        bool complete=added.All(a=>a.cost>0 && a.cooldown>0 && a.castTime>0 && !string.IsNullOrEmpty(a.scaling) && !string.IsNullOrEmpty(a.castCue) && !string.IsNullOrEmpty(a.impactCue) && !string.IsNullOrEmpty(a.description) && a.price>0 &&
            (a.resource==AbilityResource.Stamina)==(a.category==AbilityCategory.Martial));
        Check(complete && badPose.Count==0 && all.All(a=>AbilityMastery.Options(a).Length>=2),
            $"each new ability has a cost, cooldown, cast time, requirement, scaling, sounds, a pose the body knows, a price and at least two specializations{(badPose.Count>0?"; unknown poses: "+string.Join(", ",badPose):"")}");
        var found=added.Where(a=>!a.lectern).Select(a=>a.displayName).ToList();
        var shardless=added.Where(a=>SkillShards.For(a.id)==null).Select(a=>a.id).ToList();
        Check(found.Count>=8 && shardless.Count==0 && added.Where(a=>a.lectern).Any(a=>a.rank>GuildRank.F),
            $"none is given away: {found.Count} are found only as Skill Shards ({string.Join(", ",found)}), some are taught at the lectern only from a higher rank, and every one has a shard that caches, shrines, bosses, treasure and contracts can hold{(shardless.Count>0?"; missing: "+string.Join(", ",shardless):"")}");

        foreach(var a in added)CharacterSkills.Learn(a.id,out _);
        Check(added.All(a=>CharacterSkills.Knows(a.id)),"a shard (or the lectern) teaches each one, and any mix can be known at once");

        Vector3 spot=new Vector3(-14,.12f,-12);
        IEnumerable Hold(ItemDefinition d)
        {
            while(c.Attack!=null)yield return null;
            if(d==null)
            {
                for(float end=Time.time+2;Time.time<end && c.Weapon;){var i=bag.items.FindIndex(x=>x.equipped && x.definition==c.Weapon);if(i>=0)bag.Unequip(i);yield return null;}
            }
            else
            {
                if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
                if(bag.Gear(GearSlot.MainHand)==null || bag.Gear(GearSlot.MainHand).definition!=d)bag.Equip(bag.items.FindIndex(i=>i.definition==d),GearSlot.MainHand);
            }
            for(float until=Time.time+3;Time.time<until && !(c.CanInteract && c.Weapon==d);)
            {
                if(d!=null && c.Weapon!=d && c.CanChangeGear){int k=bag.items.FindIndex(i=>i.definition==d);if(k>=0)bag.Equip(k,GearSlot.MainHand);}
                yield return null;
            }
            foreach(var _ in Wait(.3f))yield return null;
        }
        for(float end=Time.time+2;Time.time<end && bag.Gear(GearSlot.OffHand)!=null;){bag.Unequip(bag.items.FindIndex(i=>i==bag.Gear(GearSlot.OffHand)));yield return null;}
        foreach(var _ in Hold(staff))yield return null;
        var made=new List<MonsterBrain>();
        MonsterBrain Post(Vector3 at,float yaw=180)
        {
            var m=Var(Tribe.Scavenger,"",at,yaw);
            m.Life.maxHealth=9000;m.Life.ConfigureState(9000,9000,false);
            made.Add(m);
            return m;
        }
        var pins=new List<(MonsterBrain m,Vector3 at)>();
        void Pin(){foreach(var x in pins)if(x.m){x.m.transform.position=x.at;}Physics.SyncTransforms();}
        IEnumerable Still(params MonsterBrain[] list)
        {
            yield return null;yield return null;
            pins.Clear();
            foreach(var m in list)pins.Add((m,m.transform.position));
            yield return null;
        }
        void Clean(){foreach(var m in made)if(m)Object.Destroy(m.gameObject);made.Clear();pins.Clear();}
        int Lost(MonsterBrain m)=>9000-m.Life.CurrentHealth;
        string said="";
        // Turn and tilt until the eye itself looks at the point, then cast the ability from slot one.
        IEnumerable Cast(string id,float wait,Vector3? at=null,bool pin=true)
        {
            CharacterSkills.Equip(0,id,out _);
            caster.ResetCooldowns();c.RefillReserves();c.RestoreMana(999);
            look.localRotation=Quaternion.identity;
            float tilt=0;
            for(int k=0;k<60 && at!=null;k++)
            {
                var eye=Camera.main.transform;var d=at.Value-eye.position;
                float yaw=Vector3.SignedAngle(Vector3.ProjectOnPlane(eye.forward,Vector3.up),Vector3.ProjectOnPlane(d,Vector3.up),Vector3.up);
                float want=Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,have=Mathf.Asin(Mathf.Clamp(-eye.forward.y,-1,1))*Mathf.Rad2Deg;
                if(k%3==0){tilt=Mathf.Clamp(tilt+(want-have)*.6f,-70,70);PlacePlayer(p.transform.position,p.transform.eulerAngles.y+yaw*.6f);}
                look.localRotation=Quaternion.Euler(tilt,0,0);
                if(pin)Pin();
                yield return null;
            }
            yield return null;
            int done=caster.Casts;
            for(float until=Time.time+5;Time.time<until && caster.Casts==done;)
            {
                if(caster.Pending==null)caster.TryCast(0);
                if(pin)Pin();
                yield return null;
            }
            said=caster.Casts>done?"cast":"not cast: "+caster.LastResult;
            for(float end=Time.time+wait;Time.time<end;){if(pin)Pin();yield return null;}
        }
        bool Has(MonsterBrain m,StatusKind k){var b=StatusBearer.Of(m,false);return b && b.Has(k);}

        if(part==2)goto Second;
        // --- Pyromancy ----------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var f1=Post(spot+Vector3.forward*8);
        foreach(var _ in Still(f1))yield return null;
        foreach(var _ in Cast("meteor",.3f,f1.Center))yield return null;
        int early=Lost(f1);
        foreach(var _ in Wait(1.3f)){Pin();yield return null;}
        Check(early==0 && Lost(f1)>0 && Has(f1,StatusKind.Burning),$"Meteor ({said}): its mark shows first and nothing is hurt yet ({early}); then it lands on the Scavenger 8 m ahead ({Lost(f1)}) and sets it burning");
        Clean();yield return null;
        PlacePlayer(spot,0);
        int zones=StatusZone.All.Count(z=>z && z.name=="Flame Wall");
        foreach(var _ in Cast("flame_wall",.4f,spot+Vector3.forward*6))yield return null;
        var walls=StatusZone.All.Where(z=>z && z.name=="Flame Wall").ToList();
        Check(walls.Count-zones>=3 && walls.All(z=>z.kind==ZoneKind.Fire && z.seconds<=AbilityLibrary.Get("flame_wall").duration+.01f),
            $"Flame Wall ({said}) lays {walls.Count-zones} patches of fire across the floor 6 m ahead, each going out after {AbilityLibrary.Get("flame_wall").duration:0} s");
        foreach(var z in walls)Object.Destroy(z.gameObject);
        PlacePlayer(spot,0);
        var f2=Post(spot+Vector3.forward*1.3f);
        foreach(var _ in Still(f2))yield return null;
        foreach(var _ in Cast("fire_infusion",.3f))yield return null;
        bool infused=caster.Infused;
        foreach(var _ in Wait(.5f)){Pin();yield return null;}
        for(int k=0;k<3 && Lost(f2)==0;k++){foreach(var _ in Strike())yield return null;foreach(var _ in Wait(.5f)){Pin();yield return null;}}
        Check(infused && Lost(f2)>0 && Has(f2,StatusKind.Burning),$"Fire Infusion ({said}): the next blow of the staff lands ({Lost(f2)}) and sets the Scavenger burning");
        Clean();yield return null;

        // --- Cryomancy ----------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var i1=Post(spot+Vector3.forward*10);
        foreach(var _ in Still(i1))yield return null;
        i1.enabled=false;pins.Clear();
        foreach(var _ in Cast("ice_lance",.8f,i1.Center))yield return null;
        Check(Lost(i1)>0 && Has(i1,StatusKind.Frostbite),$"Ice Lance ({said}) flies 10 m to the Scavenger ({Lost(i1)}) and leaves frostbite");
        Clean();yield return null;
        PlacePlayer(spot,0);
        var blocker=Post(spot+Vector3.forward*1.8f);
        foreach(var _ in Still(blocker))yield return null;
        foreach(var _ in Cast("frozen_barrier",.2f))yield return null;
        string refused=said;
        Clean();yield return null;
        foreach(var _ in Cast("frozen_barrier",.3f))yield return null;
        var slab=GameObject.Find("Frozen Barrier");
        bool stops=slab && Physics.Raycast(spot+Vector3.up*1.2f,Vector3.forward,out var wallHit,4) && wallHit.collider.gameObject==slab;
        Check(refused.Contains("No room") && stops,$"Frozen Barrier is refused where a creature stands ({refused}); on open floor ({said}) it raises a slab that stops what comes at the caster");
        if(slab)Object.Destroy(slab);
        PlacePlayer(spot,0);
        var b1=Post(spot+Vector3.forward*8);var b2=Post(spot+Vector3.forward*8+Vector3.right*7);
        foreach(var _ in Still(b1,b2))yield return null;
        foreach(var _ in Cast("blizzard",2.2f,b1.transform.position))yield return null;
        Check(Lost(b1)>0 && b1.Chilled && b1.Chill>.5f && Lost(b2)==0 && Has(b1,StatusKind.Frostbite),$"Blizzard ({said}) hurts, slows (to {b1.Chill:P0}, never to a standstill) and frostbites the Scavenger inside ({Lost(b1)}) and not the one 7 m away ({Lost(b2)})");
        Clean();yield return null;

        // --- Storm Magic --------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var s1=Post(spot+Vector3.forward*9);
        foreach(var _ in Still(s1))yield return null;
        StatusBearer.Apply(s1,StatusKind.Wet);
        foreach(var _ in Cast("thunderstrike",1.1f,s1.Center))yield return null;
        var sb=StatusBearer.Of(s1,false);
        Check(Lost(s1)>0 && sb && (sb.Has(StatusKind.Shocked) || sb.LastReaction=="Conducted"),$"Thunderstrike ({said}) falls on the wet Scavenger after its warning ({Lost(s1)} damage, {(sb?sb.LastReaction:"no reaction")})");
        Clean();yield return null;
        PlacePlayer(spot,0);
        var s2=Post(spot+Vector3.forward*7);
        foreach(var _ in Still(s2))yield return null;
        foreach(var _ in Cast("storm_field",2.2f,s2.transform.position))yield return null;
        Check(Lost(s2)>0 && Has(s2,StatusKind.Shocked),$"Storm Field ({said}) strikes and shocks the Scavenger standing in it ({Lost(s2)})");
        Clean();yield return null;
        PlacePlayer(spot,0);
        var s3=Post(spot+Vector3.forward*2.5f+Vector3.right*.9f);
        foreach(var _ in Still(s3))yield return null;
        var before=p.transform.position;
        foreach(var _ in Cast("lightning_dash",.5f,spot+Vector3.forward*6+Vector3.up*1.4f))yield return null;
        float went=Vector3.ProjectOnPlane(p.transform.position-before,Vector3.up).magnitude;
        Check(went>2 && went<5.5f && Lost(s3)>0,$"Lightning Dash ({said}) carries the caster {went:F1} m and shocks the Scavenger beside the path ({Lost(s3)})");
        Clean();yield return null;
        PlacePlayer(spot,180);
        var wall=Physics.Raycast(spot+Vector3.up,Vector3.back,out var back,30)?back.distance:30;
        foreach(var _ in Cast("lightning_dash",.5f,spot+Vector3.back*6+Vector3.up*1.4f))yield return null;
        Check(Vector3.Distance(p.transform.position,spot)<=wall+.1f,$"and no dash leaves the room: with a wall {wall:F1} m behind, the caster ends {Vector3.Distance(p.transform.position,spot):F1} m from the start ({said})");

        // --- Gravity Magic ------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var g1=Post(spot+Vector3.forward*6);
        foreach(var _ in Still(g1))yield return null;
        float posture=g1.posture.Value;
        foreach(var _ in Cast("gravity_crush",.5f,g1.Center))yield return null;
        Check(Lost(g1)>0 && g1.posture.Value-posture>g1.posture.heavy,$"Gravity Crush ({said}) presses the Scavenger aimed at ({Lost(g1)} damage, {g1.posture.Value-posture:F0} posture)");
        Clean();yield return null;
        PlacePlayer(spot,0);
        var g2=Post(spot+Vector3.forward*2);
        foreach(var _ in Still(g2))yield return null;
        g2.enabled=true;pins.Clear();
        foreach(var _ in Cast("repulsion",1,null,false))yield return null;
        float pushed=Vector3.Distance(g2.transform.position,spot);
        Check(pushed>3,$"Repulsion ({said}) throws the Scavenger 2 m away out to {pushed:F1} m along the floor");
        Clean();yield return null;
        PlacePlayer(spot,0);
        var g3=Post(spot+Vector3.forward*9);
        foreach(var _ in Still(g3))yield return null;
        g3.enabled=true;pins.Clear();
        var centre=spot+Vector3.forward*6;
        float far=Vector3.Distance(g3.transform.position,centre);
        var foesOf=typeof(AbilityCaster).GetMethod("Foes",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        int seenAt=((IEnumerable<MonsterBrain>)foesOf.Invoke(caster,new object[]{centre,4.5f,1.2f})).Count();
        bool clearTo=caster.Clear(centre+Vector3.up*.6f,g3.Center,g3.transform);
        pins.Add((g3,g3.transform.position));
        foreach(var _ in Cast("singularity",.3f,centre))yield return null;
        pins.Clear();far=Vector3.Distance(g3.transform.position,centre);
        foreach(var _ in Wait(2.5f))yield return null;
        float near=Vector3.Distance(g3.transform.position,centre);
        var well=Object.FindObjectsByType<SpellEffect>(FindObjectsSortMode.None).FirstOrDefault(e=>e && e.name=="Singularity");
        string between=well?string.Join(", ",Physics.RaycastAll(well.transform.position+Vector3.up*.6f,(g3.Center-well.transform.position-Vector3.up*.6f).normalized,Vector3.Distance(g3.Center,well.transform.position+Vector3.up*.6f),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Select(h=>h.collider.name+"@"+h.distance.ToString("F1"))):"";
        Check(near<far-1 && Lost(g3)>0 && Mathf.Abs(g3.transform.position.y-spot.y)<.6f,$"Singularity ({said}) drags the Scavenger from {far:F1} m to {near:F1} m of its heart along the floor, and grinds it ({Lost(g3)}; the star stands {(well?Vector3.Distance(well.transform.position,centre).ToString("F1")+" m from where it was aimed":"nowhere")}; between: {between}; before the cast the caster finds {seenAt} there, line clear {clearTo}, centre y {centre.y:F2} creature y {g3.transform.position.y:F2} size {g3.Size:F2} living {MonsterBrain.Living.Count}; creature at {(g3.transform.position-(well?well.transform.position:centre)).ToString("F1")})");
        Clean();yield return null;

        // --- Necromancy ---------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var n1=Post(spot+Vector3.forward*6);
        foreach(var _ in Still(n1))yield return null;
        foreach(var _ in Cast("summon_wraith",4))yield return null;
        var w=caster.Wraith;
        int strikes=w?w.Strikes:0;
        foreach(var _ in Cast("summon_wraith",.3f))yield return null;
        int wraiths=Object.FindObjectsByType<WraithAlly>(FindObjectsSortMode.None).Count(x=>x);
        Check(strikes>0 && Lost(n1)>0 && wraiths==1,$"Summon Wraith ({said}): the wraith goes to the Scavenger 6 m away and strikes it {strikes} times ({Lost(n1)}); calling again leaves still one wraith ({wraiths})");
        if(caster.Wraith)Object.Destroy(caster.Wraith.gameObject);
        Clean();yield return null;
        PlacePlayer(spot,0);
        var n2=Post(spot+Vector3.forward*6);
        foreach(var _ in Still(n2))yield return null;
        hp.ConfigureState(9000,8000,false);
        float had=hp.CurrentHealth;
        foreach(var _ in Cast("soul_drain",.4f,n2.Center))yield return null;
        Check(Lost(n2)>0 && hp.CurrentHealth>had && hp.CurrentHealth-had<=Lost(n2)/2+1,$"Soul Drain ({said}) takes {Lost(n2)} from the Scavenger and gives the caster {hp.CurrentHealth-had:F0}");
        hp.ConfigureState(9000,9000,false);
        Clean();yield return null;
        foreach(var _ in Cast("bone_armor",.3f))yield return null;
        Check(c.Barrier>=AbilityLibrary.Get("bone_armor").amount-.1f,$"Bone Armor ({said}) holds {c.Barrier:F0} damage off the caster");

        // --- Divine Magic -------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        hp.ConfigureState(9000,8000,false);had=hp.CurrentHealth;
        foreach(var _ in Cast("sanctuary",2.3f,spot+Vector3.forward*.6f))yield return null;
        Check(hp.CurrentHealth>had,$"Sanctuary ({said}) mends the caster standing in it ({had:F0} to {hp.CurrentHealth:F0})");
        hp.ConfigureState(9000,9000,false);
        foreach(var _ in Cast("guardian_spirit",.3f))yield return null;
        Check(c.Barrier>=AbilityLibrary.Get("guardian_spirit").amount-.1f,$"Guardian Spirit ({said}) stands over the caster with no companion in sight ({c.Barrier:F0})");
        PlacePlayer(spot,0);
        var d1=Post(spot+Vector3.forward*1.4f);
        foreach(var _ in Still(d1))yield return null;
        foreach(var _ in Cast("divine_smite",.5f))yield return null;
        Check(Lost(d1)>=AbilityLibrary.Get("divine_smite").amount*.5f,$"Divine Smite ({said}) lands on the Scavenger in front ({Lost(d1)})");
        Clean();yield return null;

        // --- Martial Arts -------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var m1=Post(spot+Vector3.forward*1.2f);
        foreach(var _ in Still(m1))yield return null;
        foreach(var _ in Cast("iron_fist",.3f))yield return null;
        string armed=said;
        foreach(var _ in Hold(null))yield return null;
        foreach(var _ in Cast("iron_fist",.5f))yield return null;
        Check(armed.Contains("weapon") && Lost(m1)>0,$"Iron Fist is refused with a staff in hand ({armed}) and lands from an empty hand ({said}, {Lost(m1)})");
        int lostBefore=Lost(m1);
        foreach(var _ in Cast("rising_dragon",.6f))yield return null;
        Check(Lost(m1)>lostBefore,$"Rising Dragon ({said}) lifts through the Scavenger in front ({Lost(m1)-lostBefore})");
        foreach(var _ in Cast("counter_stance",.2f))yield return null;
        lostBefore=Lost(m1);float healthBefore=hp.CurrentHealth;
        hp.ReceiveHit(new CombatImpact(m1.transform,p.transform.position+Vector3.up,"test","Strike",20,0,0,null,Vector3.back,BodyPart.Body,0));
        int countered=caster.Counters;
        foreach(var _ in Wait(.2f)){Pin();yield return null;}
        Check(countered==1 && Lost(m1)>lostBefore && hp.CurrentHealth<healthBefore,$"Counter Stance ({said}): struck in it, the caster still takes some of the blow ({healthBefore-hp.CurrentHealth:F0} of 20) and strikes back at once ({Lost(m1)-lostBefore})");
        Clean();yield return null;
        foreach(var _ in Hold(staff))yield return null;

        if(part==1)goto Done;
        Second:
        // --- Weapon Arts --------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var w1=Post(spot+Vector3.forward*1.5f);
        foreach(var _ in Still(w1))yield return null;
        int hits=0;w1.Life.Impact+=_=>hits++;
        foreach(var _ in Cast("blade_tempest",1))yield return null;
        Check(hits>=3,$"Blade Tempest ({said}) cuts the Scavenger three times ({hits} hits, {Lost(w1)})");
        Clean();yield return null;
        PlacePlayer(spot,0);
        var e1=Post(spot+Vector3.forward*3.6f);var e2=Post(spot+Vector3.right*3);
        foreach(var _ in Still(e1,e2))yield return null;
        foreach(var _ in Cast("earthshatter",.6f))yield return null;
        Check(Lost(e1)>0 && Lost(e2)==0,$"Earthshatter ({said}) breaks the ground under the Scavenger 3.6 m ahead ({Lost(e1)}) and not the one to the side ({Lost(e2)})");
        Clean();yield return null;
        PlacePlayer(spot,0);
        var a1=Post(spot+Vector3.forward*4.5f);
        foreach(var _ in Still(a1))yield return null;
        before=p.transform.position;
        foreach(var _ in Cast("piercing_assault",.5f))yield return null;
        went=Vector3.ProjectOnPlane(p.transform.position-before,Vector3.up).magnitude;
        Check(went>1.5f && Lost(a1)>0 && Vector3.Distance(p.transform.position,a1.transform.position)>a1.Size,$"Piercing Assault ({said}) rushes {went:F1} m, stops short of the Scavenger and runs it through ({Lost(a1)})");
        Clean();yield return null;

        // --- Shadow Arts --------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var h1=Post(spot+Vector3.forward*5,180);
        foreach(var _ in Still(h1))yield return null;
        foreach(var _ in Cast("shadow_step",.4f,h1.Center))yield return null;
        var rel=p.transform.position-h1.transform.position;
        Check(Vector3.Dot(Vector3.ProjectOnPlane(rel,Vector3.up).normalized,Vector3.ProjectOnPlane(spot-h1.transform.position,Vector3.up).normalized)<-.5f && Mathf.Abs(rel.y)<.5f,$"Shadow Step ({said}) puts the caster behind the Scavenger ({rel.magnitude:F1} m, on the same floor)");
        Clean();yield return null;
        PlacePlayer(spot,0);
        foreach(var _ in Cast("smoke_veil",.2f))yield return null;
        float inside=AbilityCaster.Veiled(spot),outside=AbilityCaster.Veiled(spot+Vector3.forward*8);
        Check(inside<.5f && outside==1,$"Smoke Veil ({said}): eyes beyond arm's reach see the caster inside the cloud at {inside:P0} of their range, and at full range 8 m away");
        foreach(var _ in Wait(AbilityLibrary.Get("smoke_veil").duration))yield return null;
        PlacePlayer(spot,0);
        var u1=Post(spot+Vector3.forward*1.3f,0);
        foreach(var _ in Still(u1))yield return null;
        foreach(var _ in Cast("ambush",.4f))yield return null;
        int unseen=Lost(u1);
        Clean();yield return null;
        PlacePlayer(spot,0);
        var u2=Post(spot+Vector3.forward*1.3f,180);
        foreach(var _ in Still(u2))yield return null;
        u2.enabled=true;
        for(float end=Time.time+2;Time.time<end && !(u2.Target && !AbilityCaster.Unaware(u2));){Pin();yield return null;}
        bool aware=!AbilityCaster.Unaware(u2);
        u2.Life.ConfigureState(9000,9000,false);
        foreach(var _ in Cast("ambush",.4f))yield return null;
        int seen=Lost(u2);
        Check(unseen>seen*2 && seen>0,$"Ambush ({said}) from behind an unaware Scavenger deals {unseen}; against one facing and hunting the caster ({(aware?"aware":"not yet aware")}), {seen}");
        Clean();yield return null;

        // --- Utility Magic ------------------------------------------------------------------------------------------
        PlacePlayer(spot,0);
        var hide=Resources.LoadAll<ItemDefinition>("").First(d=>d.worldPrefab && d.worldPrefab.GetComponent<LootItem>() && d.category!=ItemKind.Valuable && d.weight<5);
        var drop=Object.Instantiate(hide.worldPrefab,spot+Vector3.forward*8+Vector3.up*.3f,Quaternion.identity);
        foreach(var _ in Wait(1))yield return null;
        foreach(var _ in Cast("telekinesis",.6f,drop.transform.position))yield return null;
        float came=Vector3.Distance(drop.transform.position,p.transform.position);
        Check(came<2.5f,$"Telekinesis ({said}) brings the {hide.displayName} from 8 m to {came:F1} m");
        var drop2=Object.Instantiate(hide.worldPrefab,spot+Vector3.right*6+Vector3.up*.3f,Quaternion.identity);
        foreach(var _ in Wait(.6f))yield return null;
        foreach(var _ in Cast("detect_treasure",.3f))yield return null;
        Check(caster.Detected>=2 && caster.Detected<=6,$"Detect Treasure ({said}) shows {caster.Detected} things of value nearby, never more than six");
        Object.Destroy(drop);Object.Destroy(drop2);
        PlacePlayer(spot,0);
        foreach(var _ in Cast("recall",.2f))yield return null;
        var mark=caster.RecallMark;
        PlacePlayer(spot+Vector3.forward*6+Vector3.right*2,90);
        var r1=Post(spot+Vector3.forward*6+Vector3.right*4.5f,270);
        foreach(var _ in Still(r1))yield return null;
        r1.enabled=true;pins.Clear();
        for(float end=Time.time+3;Time.time<end && r1.Target!=hp;)yield return null;
        bool hunted=r1.Target==hp;
        // One press while hunted: refused for that reason, and the mark is kept.
        CharacterSkills.Equip(0,"recall",out _);caster.ResetCooldowns();c.RestoreMana(999);
        for(float end=Time.time+3;Time.time<end && !c.CanCast;)yield return null;
        bool returned=caster.TryCast(0);said=returned?"cast":"not cast: "+caster.LastResult;if(caster.RecallMark==null)said+=" (mark lost)";
        string blocked=said;
        Clean();yield return null;
        // Nothing left to strike the caster: a blow would interrupt the 2.5 s return, as it should in play.
        foreach(var m in MonsterBrain.Living.ToList())if(m)Object.Destroy(m.gameObject);
        if(p.TryGetComponent<StatusBearer>(out var ailing))foreach(StatusKind k in System.Enum.GetValues(typeof(StatusKind)))ailing.Clear(k);
        foreach(var _ in Wait(1.5f))yield return null;
        PlacePlayer(spot+Vector3.forward*6+Vector3.right*2,90);
        foreach(var _ in Cast("recall",.3f))yield return null;
        Check(mark!=null && (!hunted || blocked.Contains("hunting")) && Vector3.Distance(p.transform.position,mark.Value)<.6f,
            $"Recall: the first cast sets a mark; with a creature hunting close by the return is refused ({(hunted?blocked:"the creature never turned to hunt")}); after a {AbilityLibrary.Get("recall").castTime:0.#} s cast it returns the caster to the mark ({said})");

        Done:
        foreach(var _ in Hold(c.Weapon?c.Weapon:staff))yield return null;
        CharacterSkills.ResetCharacter();
        CharacterSkills.StorageKey=CharacterSkills.ProductionKey;
        AbilityCaster.AnyScene=false;
    }
}
