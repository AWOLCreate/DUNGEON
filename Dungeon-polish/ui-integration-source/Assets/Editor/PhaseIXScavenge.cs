using UnityEngine;
using System.Collections;
using System.Linq;

// Phase IX, the opportunist: theft of unattended valuables, the den, recovery, calling kin, and running when badly hurt.
public static partial class PhaseIIITest
{
    public static void Scavenge()=>Begin("scavenge",CombatLabBuild.Scene);
    static LootItem Trinket(Vector3 at)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name="Test goblet";
        o.transform.localScale=Vector3.one*.18f;
        o.transform.position=at+Vector3.up*.2f;
        o.AddComponent<Rigidbody>();
        var item=o.AddComponent<LootItem>();
        item.itemName="Silver Goblet";item.value=30;item.weight=2;item.Loose=true;
        Physics.SyncTransforms();
        return item;
    }
    static IEnumerator ScavengeRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        var scav=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        Check(scav.thief && scav.callRange>0 && scav.fleeAt>0 && !Resources.Load<MonsterDefinition>("Hunt/Hound").thief && !Resources.Load<MonsterDefinition>("Hunt/Brute").thief &&
            Resources.Load<MonsterDefinition>("Hunt/Brute").fleeAt==0,"only the Scavenger steals, calls and runs; the Brute never runs");
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        var screen=GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.transform.position=arena+Vector3.forward*1.2f+Vector3.up*1.5f;
        screen.transform.localScale=new Vector3(30,3,.2f);
        Physics.SyncTransforms();
        SenseTuning.Live.hearing=false;
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}

        // --- Theft and the den ---------------------------------------------------------------
        Random.InitState(5);
        var den=arena+Vector3.forward*10;
        mob=Spawn("Scavenger",den,true);
        yield return null;yield return null;
        var goblet=Trinket(den+new Vector3(4,0,-1));
        var lay=goblet.transform.position;
        bool went=false,carried=false,moved=false,shot=false;
        float until=Time.time+22;
        while(Time.time<until && !(carried && mob.State!=HuntState.Carry))
        {
            went|=mob.State==HuntState.Forage;
            if(mob.State==HuntState.Carry)
            {
                carried=true;
                moved|=mob.Carrying==goblet && Vector3.Distance(goblet.transform.position,mob.transform.position)<1.5f && Vector3.Distance(goblet.transform.position,lay)>1;
                if(moved && !shot){shot=true;CombatLabCheck.Capture(p.playerCamera,"Hunt/Scavenge_Carry",mob.transform.position+Vector3.up*.7f,130,2f);}
            }
            yield return null;
        }
        foreach(var _ in Hold(.6f))yield return null;
        bool home=goblet && Vector3.ProjectOnPlane(goblet.transform.position-den,Vector3.up).magnitude<1.3f && goblet.GetComponent<Collider>().enabled &&
            !goblet.GetComponent<Rigidbody>().isKinematic && !goblet.Claimed && !mob.Carrying;
        Check(went && carried && moved && home && mob.Thefts==1,
            $"a goblet left 4 m from a Scavenger is walked to, picked up, carried (it travels with the creature) and set down at the den: the same object, solid again, unclaimed");
        foreach(var _ in Hold(4))yield return null;
        Check(mob.Thefts==1 && mob.State!=HuntState.Forage && !mob.Target,"it does not steal from its own den");
        // The owner takes it back.
        mob.gameObject.SetActive(false);
        int before=bag.items.Count;
        bool back=bag.Collect(goblet);
        Check(back && bag.items.Count==before+1 && bag.items.Any(i=>i.itemName=="Silver Goblet"),"the stolen goblet is picked up again from the den like any other loot");
        Object.Destroy(mob.gameObject);
        yield return null;

        // --- Knocked out of its hands ---------------------------------------------------------
        mob=Spawn("Scavenger",den,true);
        yield return null;yield return null;
        var idol=Trinket(den+new Vector3(-4,0,-1));
        until=Time.time+16;
        while(Time.time<until && mob.State!=HuntState.Carry)yield return null;
        foreach(var _ in Hold(.5f))yield return null;
        bool had=mob.Carrying==idol;
        var where=mob.transform.position;
        mob.Life.ReceiveHit(new CombatImpact(p.transform,mob.transform.position+Vector3.up,"test","Box",9999,0,0));
        yield return null;yield return null;
        foreach(var _ in Hold(.8f))yield return null;
        bool dropped=idol && !mob.Carrying && mob.Life.IsDead && idol.GetComponent<Collider>().enabled && !idol.GetComponent<Rigidbody>().isKinematic &&
            Vector3.ProjectOnPlane(idol.transform.position-where,Vector3.up).magnitude<1.6f && Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Count(i=>i.itemName=="Silver Goblet")==1;
        Check(had && dropped && bag.Collect(idol),"killed while carrying, it drops the item where it fell: one object, never duplicated, never deleted, and it can be picked up");
        Object.Destroy(mob.gameObject);
        yield return null;

        // --- Calling kin ---------------------------------------------------------------------------
        scav.thief=false;
        mob=Spawn("Scavenger",arena+Vector3.forward*8,true);
        var kin=Spawn("Scavenger",arena+new Vector3(7,0,12),true);
        yield return null;yield return null;
        kin.transform.rotation=Quaternion.identity;
        foreach(var _ in Hold(.8f))yield return null;
        bool quiet=!mob.Target && !kin.Target && mob.Calls==0;
        screen.SetActive(false);
        Physics.SyncTransforms();
        until=Time.time+2;
        bool told=false,knewOnlyPlace=false;
        while(Time.time<until && !told)
        {
            mob.transform.rotation=Quaternion.Euler(0,180,0);
            kin.transform.rotation=Quaternion.identity;
            if(mob.Calls>0){told=kin.State==HuntState.Investigate;knewOnlyPlace=!kin.Target && Vector3.Distance(kin.HeardAt,p.transform.position)<1.5f;}
            yield return null;
        }
        Check(quiet && mob.Target==hp && told && knewOnlyPlace && mob.Calls==1,"the one that sees the intruder calls once; its kin, facing away, is told the place and sets off to look, with no target of its own yet");
        Object.Destroy(kin.gameObject);

        // --- Running when badly hurt ---------------------------------------------------------------
        yield return null;
        until=Time.time+6;
        while(Time.time<until && Vector3.Distance(mob.transform.position,p.transform.position)>3.5f)yield return null;
        float full=Vector3.Distance(mob.transform.position,p.transform.position);
        bool stood=mob.Flights==0 && mob.State!=HuntState.Flee;
        mob.Life.ConfigureState(mob.Life.maxHealth,Mathf.FloorToInt(mob.Life.maxHealth*scav.fleeAt),false);
        float far=full;bool ran=false;
        until=Time.time+scav.fleeSeconds+1;
        float pace=0;
        while(Time.time<until && (mob.State==HuntState.Flee || !ran))
        {
            ran|=mob.State==HuntState.Flee;
            if(mob.State==HuntState.Flee)pace=Mathf.Max(pace,mob.Velocity.magnitude);
            far=Mathf.Max(far,Vector3.Distance(mob.transform.position,p.transform.position));
            yield return null;
        }
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Scavenge_Flee",(mob.transform.position+p.transform.position)*.5f+Vector3.up,100,5f);
        foreach(var _ in Hold(3))yield return null;
        Check(stood && ran && far>full+2 && mob.Flights==1 && mob.State!=HuntState.Flee && pace<=scav.speed*1.05f+.6f,
            $"at {scav.fleeAt:P0} health it breaks off once, opening the distance from {full:F1} to {far:F1} m at no more than its own running pace, then comes back; it does not run a second time");
        Object.Destroy(mob.gameObject);
        scav.thief=true;
        SenseTuning.Live.hearing=true;
        Object.Destroy(screen);
        hp.ConfigureState(100,100,false);
    }
}
