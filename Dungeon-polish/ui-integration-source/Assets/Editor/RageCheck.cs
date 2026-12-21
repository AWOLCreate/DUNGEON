using System.Collections;
using System.Linq;
using UnityEngine;

// Phase IX section 16: the Grave Brute's rage and its hoard (MonsterRage).
//   Unity -batchmode -executeMethod PhaseIIITest.Rage     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Rage()=>Begin("rage",CombatLabBuild.Scene);
    static IEnumerator RageSteps()
    {
        var d=Resources.Load<MonsterDefinition>("Hunt/Brute");
        hp.Invulnerable=true;
        var arena=new Vector3(0,.12f,-12);
        PlacePlayer(arena,0);
        // ---- Rage. ----
        var brute=Object.Instantiate(d.prefab,p.transform.position+p.transform.forward*4,Quaternion.LookRotation(-p.transform.forward)).GetComponent<MonsterBrain>();
        for(int i=0;i<3;i++)yield return null;
        var at=brute.transform.position+Vector3.up*brute.Size;
        brute.Life.ReceiveHit(new CombatImpact(p.transform,at,"Wake","trial",1,0,0,null,(at-p.transform.position).normalized));
        for(float t=Time.time+1;Time.time<t;)yield return null;
        Check(!brute.Enraged,"a Brute above 30% health is not enraged");
        int cut=brute.Life.CurrentHealth-Mathf.FloorToInt(brute.Life.maxHealth*MonsterBrain.RageAt);
        brute.Life.ReceiveHit(new CombatImpact(p.transform,at,"Cut","trial",cut,0,0,null,(at-p.transform.position).normalized));
        yield return null;yield return null;
        Check(brute.Enraged && brute.Rages==1,$"at {brute.Life.CurrentHealth} of {brute.Life.maxHealth} health it enrages, once");
        bool struck=false;
        for(float t=brute.EnragedAt+MonsterBrain.RageRoar-.1f;Time.time<t;){struck|=brute.State==HuntState.Prepare || brute.State==HuntState.Active;yield return null;}
        Check(!struck,$"for the roar ({MonsterBrain.RageRoar} s) it starts no blow, an opening to step back");
        int swings=0;MonsterStrike last=null;float began=-1;
        for(float t=Time.time+12;Time.time<t && !brute.Life.IsDead;)
        {
            if(brute.Strike!=null && brute.State==HuntState.Prepare && (brute.Strike!=last || Time.time-began>.6f)){swings++;last=brute.Strike;began=Time.time;}
            yield return null;
        }
        brute.Life.ReceiveHit(new CombatImpact(p.transform,at,"Cut","trial",1,0,0,null,(at-p.transform.position).normalized));
        Check(brute.Rages==1,"a second blow below the line does not enrage it again");
        Debug.Log($"III rage: {swings} wind-ups in 12 s after the roar");
        Check(swings>=2,$"then it keeps striking ({swings} wind-ups in 12 s)");
        Object.Destroy(brute.gameObject);
        for(int i=0;i<5;i++)yield return null;

        // ---- The hoard. ----
        PlacePlayer(arena,0);
        var spot=p.transform.position+p.transform.forward*16;
        var relic=Resources.LoadAll<ItemDefinition>("Hunt").FirstOrDefault(x=>x.worldPrefab && x.displayName=="Ornate Relic")??Resources.LoadAll<ItemDefinition>("Hunt").First(x=>x.worldPrefab);
        var hoard=Object.Instantiate(relic.worldPrefab,spot+p.transform.right*1.5f+Vector3.up*.4f,Quaternion.identity).GetComponent<LootItem>();hoard.SetData(relic.Create());
        var keeper=Object.Instantiate(d.prefab,spot,Quaternion.LookRotation(-p.transform.forward)).GetComponent<MonsterBrain>();
        keeper.Hoard=hoard;
        for(float t=Time.time+2;Time.time<t;)yield return null;
        Check(keeper.Target!=hp || keeper.State!=HuntState.Pursue,$"left alone, its hoard keeps it on its ground ({keeper.State})");
        // Taken: the player slips up beside it, lifts the hoard and runs back the way they came.

        var motor=p.GetComponent<CharacterController>();
        motor.enabled=false;p.transform.position=spot+p.transform.right*3+Vector3.up*.05f;motor.enabled=true;Physics.SyncTransforms();
        int warned=keeper.Warnings;
        hoard.Pickup();
        for(float t=Time.time+1;Time.time<t && keeper.HoardsTaken==0;)yield return null;
        Check(keeper.HoardsTaken==1 && keeper.Target==hp && keeper.Provoked && keeper.Warnings==warned,$"taking the hoard brings the Brute at once, with no warning ({keeper.State}, target {(keeper.Target?keeper.Target.name:"none")})");
        var away=(arena-spot);away.y=0;away.Normalize();
        for(float t=Time.time+11;Time.time<t;){motor.Move(away*3.2f*Time.deltaTime+Vector3.down*.1f);yield return null;}
        float chased=Vector3.Distance(Vector3.ProjectOnPlane(keeper.transform.position-spot,Vector3.up),Vector3.zero);
        Check(chased>d.territory && keeper.Target==hp,$"and follows the thief off its ground ({chased:F1} m from its den, ground {d.territory} m)");
        Object.Destroy(keeper.gameObject);if(hoard)Object.Destroy(hoard.gameObject);
        hp.Invulnerable=false;
    }
}
