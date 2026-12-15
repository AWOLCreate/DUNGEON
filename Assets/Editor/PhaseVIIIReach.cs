using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 58, hit detection for the starting gear other than the sword: where a mace, a staff, a Shield Bash,
// a bolt and a burst of cold do and do not reach. Each cast is the real one, on a test character. Solo play.
public static partial class PhaseIIITest
{
    public static void Lengths()=>Begin("ixreach",CombatLabBuild.Scene);

    static IEnumerator ReachRun()
    {
        const string store="Dungeon.Character.Skills.Test.Reach";
        CharacterSkills.StorageKey=store;
        CharacterSkills.ResetCharacter();
        AbilityCaster.AnyScene=true;
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=false;
        var caster=p.GetComponent<AbilityCaster>();
        var look=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        var sword=c.Weapon;
        var mace=Resources.Load<ItemDefinition>("Loadout/Mace");
        var staff=Resources.Load<ItemDefinition>("Loadout/Staff");
        var ward=Resources.Load<ItemDefinition>("Loadout/Ward");
        bool learned=CharacterSkills.Learn("shield_bash",out _) & CharacterSkills.Learn("arcane_bolt",out _) & CharacterSkills.Learn("frost_nova",out _);
        CharacterSkills.Equip(0,"shield_bash",out _);CharacterSkills.Equip(1,"arcane_bolt",out _);CharacterSkills.Equip(2,"frost_nova",out _);
        Vector3 spot=new Vector3(-14,.12f,-12);

        IEnumerable Hold(ItemDefinition d,GearSlot slot)
        {
            while(c.Attack!=null)yield return null;
            if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
            if(bag.Gear(slot)==null || bag.Gear(slot).definition!=d)bag.Equip(bag.items.FindIndex(i=>i.definition==d),slot);
            float until=Time.time+3;
            while(Time.time<until && !(c.CanInteract && (slot!=GearSlot.MainHand || c.Weapon==d)))yield return null;
            foreach(var _ in Wait(.3f))yield return null;
        }
        MonsterBrain Post(Vector3 at)
        {
            var m=Var(Tribe.Scavenger,"",at,180);
            m.Life.maxHealth=9000;m.Life.ConfigureState(9000,9000,false);
            return m;
        }
        // Abilities only see creatures that are awake, so these are held in place instead of being switched off.
        var pins=new List<(MonsterBrain m,Vector3 at)>();
        void Pin(){foreach(var x in pins)if(x.m){x.m.transform.position=x.at;}Physics.SyncTransforms();}
        IEnumerable Still(params MonsterBrain[] all)
        {
            yield return null;yield return null;
            pins.Clear();
            foreach(var m in all)pins.Add((m,m.transform.position));
            yield return null;
        }
        int Lost(MonsterBrain m)=>9000-m.Life.CurrentHealth;
        string said="";
        IEnumerable Cast(int slot,float wait,MonsterBrain at=null)
        {
            caster.ResetCooldowns();c.RefillReserves();
            look.localRotation=Quaternion.identity;
            // The view may sit off the shoulder: turn and tilt until the eye itself looks at the target's chest.
            float tilt=0;
            for(int k=0;k<60 && at;k++)
            {
                // The camera follows the view with a delay and from behind the shoulder, so the tilt is corrected by what the eye still misses.
                var eye=Camera.main.transform;var d=at.Center-eye.position;
                float yaw=Vector3.SignedAngle(Vector3.ProjectOnPlane(eye.forward,Vector3.up),Vector3.ProjectOnPlane(d,Vector3.up),Vector3.up);
                float want=Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,have=Mathf.Asin(Mathf.Clamp(-eye.forward.y,-1,1))*Mathf.Rad2Deg;
                if(k%3==0){tilt=Mathf.Clamp(tilt+(want-have)*.6f,-60,60);PlacePlayer(p.transform.position,p.transform.eulerAngles.y+yaw*.6f);}
                look.localRotation=Quaternion.Euler(tilt,0,0);
                yield return null;
            }
            yield return null;
            int done=caster.Casts;
            for(float until=Time.time+5;Time.time<until && caster.Casts==done;)
            {
                if(caster.Pending==null)caster.TryCast(slot);
                Pin();
                yield return null;
            }
            said=caster.Casts>done?"cast":"not cast: "+caster.LastResult;
            for(float end=Time.time+wait;Time.time<end;){Pin();yield return null;}
        }
        // Two cuts, light then heavy, at whatever stands in front.
        IEnumerable Cuts()
        {
            foreach(var _ in Strike())yield return null;
            foreach(var _ in Wait(.35f))yield return null;
            foreach(var _ in Strike(true))yield return null;
            foreach(var _ in Wait(.35f))yield return null;
        }

        // --- Mace and staff: the weapon's own length ------------------------------------------------------------------
        PlacePlayer(spot,0);
        var nearPost=Post(spot+Vector3.forward*1.25f);
        foreach(var _ in Still(nearPost))yield return null;
        nearPost.enabled=false;pins.Clear();
        foreach(var _ in Hold(mace,GearSlot.MainHand))yield return null;
        foreach(var _ in Cuts())yield return null;
        int maceNear=Lost(nearPost);
        nearPost.transform.position=spot+Vector3.forward*1.72f;Physics.SyncTransforms();
        nearPost.Life.ConfigureState(9000,9000,false);
        yield return null;
        foreach(var _ in Cuts())yield return null;
        int maceFar=Lost(nearPost);
        foreach(var _ in Hold(staff,GearSlot.MainHand))yield return null;
        foreach(var _ in Strike())yield return null;
        foreach(var _ in Wait(.35f))yield return null;
        int staffFar=Lost(nearPost)-maceFar;
        nearPost.transform.position=spot+Vector3.forward*2.45f;Physics.SyncTransforms();
        nearPost.Life.ConfigureState(9000,9000,false);
        yield return null;
        foreach(var _ in Cuts())yield return null;
        int staffBeyond=Lost(nearPost);
        Check(maceNear>0 && maceFar==0 && staffFar>0 && staffBeyond==0,
            $"a weapon reaches as far as it is long: the mace hits a Scavenger at 1.25 m ({maceNear}) and not at 1.72 m ({maceFar}); the staff hits at 1.72 m ({staffFar}) and not at 2.45 m ({staffBeyond})");
        Object.Destroy(nearPost.gameObject);
        yield return null;

        // --- Shield Bash: what is in front of the shield, and close ---------------------------------------------------
        foreach(var _ in Hold(sword,GearSlot.MainHand))yield return null;
        foreach(var _ in Hold(ward,GearSlot.OffHand))yield return null;
        var bash=AbilityLibrary.Get("shield_bash");
        PlacePlayer(spot,0);
        var front=Post(spot+Vector3.forward*1.3f);
        var beside=Post(spot+Quaternion.Euler(0,55,0)*Vector3.forward*1.3f);
        var beyond=Post(spot+Vector3.forward*(bash.range+1.1f));
        foreach(var _ in Still(front,beside,beyond))yield return null;
        float pressed=front.posture.Value;
        foreach(var _ in Cast(0,.9f))yield return null;
        pressed=front.posture.Value-pressed;
        Check(learned && c.Shielded && Lost(front)>0 && pressed>front.posture.heavy && Lost(beside)==0 && Lost(beyond)==0,
            $"Shield Bash strikes the Scavenger in front at 1.3 m ({Lost(front)} damage, {pressed:F0} posture) and neither the one 55 degrees to the side at the same distance ({Lost(beside)}) nor the one {bash.range+1.1f:F1} m ahead ({Lost(beyond)}); its reach is {bash.range:F1} m over a {bash.radius:F0} degree front");
        Object.Destroy(front.gameObject);Object.Destroy(beside.gameObject);Object.Destroy(beyond.gameObject);
        yield return null;

        // --- A bolt goes where it is thrown ---------------------------------------------------------------------------
        foreach(var _ in Hold(staff,GearSlot.MainHand))yield return null;
        for(float end=Time.time+2;Time.time<end && bag.Gear(GearSlot.OffHand)!=null;){bag.Unequip(bag.items.FindIndex(i=>i.definition==ward));yield return null;}
        string offhand=bag.Gear(GearSlot.OffHand)!=null?bag.Gear(GearSlot.OffHand).definition.name:"empty";
        PlacePlayer(spot,0);
        var aimed=Post(spot+Vector3.forward*7);
        var bystander=Post(spot+Vector3.forward*4+Vector3.right*1.3f);
        foreach(var _ in Still(aimed,bystander))yield return null;
        // A bolt strikes whatever body it meets, so these two can stand switched off.
        aimed.enabled=bystander.enabled=false;pins.Clear();
        Vector3 flew0=default,flew1=default;bool seen=false;
        foreach(var _ in Cast(1,1.3f,aimed))
        {
            var fx=Object.FindAnyObjectByType<SpellEffect>();
            if(fx){if(!seen){flew0=fx.transform.position;seen=true;}flew1=fx.transform.position;}
            yield return null;
        }
        var view=p.GetComponent<ThirdPersonAnimationTest>();
        bool behind=view && view.IsThirdPerson;
        float leaves=Vector3.ProjectOnPlane(flew0-p.transform.position,Vector3.up).magnitude;
        Check(Lost(aimed)>0 && Lost(bystander)==0 && seen && leaves<1.2f,
            $"an Arcane Bolt aimed at its chest hits the Scavenger 7 m down its line ({Lost(aimed)}) and not the one standing 1.3 m beside that line ({Lost(bystander)}); seen {(behind?"from behind the shoulder":"through the eyes")}, it leaves {leaves:F2} m from the caster and not from the camera {Vector3.Distance(Camera.main.transform.position,p.transform.position+Vector3.up*1.35f):F1} m away");
        Object.Destroy(aimed.gameObject);Object.Destroy(bystander.gameObject);
        yield return null;

        // --- A burst reaches its radius and no further ----------------------------------------------------------------
        var nova=AbilityLibrary.Get("frost_nova");
        PlacePlayer(spot,0);
        var inside=Post(spot+Vector3.back*(nova.radius-.6f));
        var outside=Post(spot+Vector3.right*(nova.radius+1.4f));
        foreach(var _ in Still(inside,outside))yield return null;
        foreach(var _ in Cast(2,1.1f))yield return null;
        Check(Lost(inside)>0 && Lost(outside)==0,
            $"Frost Nova ({nova.radius:F1} m) hurts the Scavenger {nova.radius-.6f:F1} m behind the caster ({Lost(inside)}) and not the one {nova.radius+1.4f:F1} m to the side ({Lost(outside)})");
        Object.Destroy(inside.gameObject);Object.Destroy(outside.gameObject);
        foreach(var _ in Hold(sword,GearSlot.MainHand))yield return null;
        CharacterSkills.ResetCharacter();
        CharacterSkills.StorageKey=CharacterSkills.ProductionKey;
        AbilityCaster.AnyScene=false;
        StatusTuning.Live.enabled=true;
    }
}
