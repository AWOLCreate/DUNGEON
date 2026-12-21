using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Balance (play safe, Agent 2's handoff): creatures punish a lone over-commit.
//  1. A heavy blow that reaches nobody leaves an opening (CombatController.OpenAfterWhiff), and a creature in reach takes it
//     at once (MonsterBrain.Punish). Measured with the behaviour on and off: a Scavenger in front, the player swinging
//     heavy blows into the air beside it.
//  2. While a packmate keeps the target busy, a Hound works round to the target's back (MonsterBrain.Busy). Measured on
//     and off: two Hounds, the player guarding towards the first.
//   Unity -batchmode -executeMethod PhaseIIITest.Punish     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Punish()=>Begin("punish",CombatLabBuild.Scene);

    static IEnumerator PunishRun()
    {
        bag.bonusMaxWeight+=50;
        var sword=Resources.Load<ItemDefinition>("Armory/ArmoryIronSword");
        bag.AddItem(sword.Create());
        int at=bag.items.FindIndex(i=>i.definition==sword);
        for(float t=Time.time+3;!bag.items[at].equipped && Time.time<t;){bag.Equip(at,sword.slot);yield return null;}
        StatusTuning.Live.enabled=false;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var arena=new Vector3(0,.12f,-12);
        bool wasPunishing=MonsterBrain.Punishing,wasCircling=MonsterBrain.Circling;

        // --- 1. A whiffed heavy blow is punished ---------------------------------------------------------------------
        var openings=new Dictionary<bool,(int open,int taken,int punished)>();
        foreach(bool on in new[]{true,false})
        {
            MonsterBrain.Punishing=on;MonsterBrain.Punished=0;
            hp.ConfigureState(9000,9000,false);
            PlacePlayer(arena,0);
            var d=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
            var foe=Object.Instantiate(d.prefab,p.transform.position+p.transform.forward*2.2f,Quaternion.LookRotation(-p.transform.forward)).GetComponent<MonsterBrain>();
            for(int i=0;i<3;i++)yield return null;
            var wake=foe.transform.position+Vector3.up*foe.Size;
            foe.Life.ReceiveHit(new CombatImpact(p.transform,wake,"Wake","trial",1,0,0,null,(wake-p.transform.position).normalized));
            int open=0,taken=0;bool wasOpen=false;float window=-1;
            System.Action<CombatImpact> onHit=h=>{if(Time.time<=window)taken++;};
            hp.Impact+=onHit;
            for(float end=Time.time+15;Time.time<end && foe && !foe.Life.IsDead;)
            {
                // Face 70 degrees off the creature, so a heavy blow cuts the air beside it.
                var to=Vector3.ProjectOnPlane(foe.transform.position-p.transform.position,Vector3.up);
                if(to.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(Quaternion.Euler(0,70,0)*to);
                if(c.Attack==null && c.Stamina>20)c.Request(true);
                bool now=c.OpenAfterWhiff;
                if(now && !wasOpen){open++;window=Time.time+1.2f;}
                wasOpen=now;
                yield return null;
            }
            hp.Impact-=onHit;
            openings[on]=(open,taken,MonsterBrain.Punished);
            if(foe)Object.Destroy(foe.gameObject);
            for(float t=Time.time+.5f;Time.time<t;)yield return null;
        }
        var y=openings[true];var n=openings[false];
        Check(y.open>=3 && y.punished>0 && y.taken>n.taken,
            $"a heavy blow into the air is punished: with the behaviour {y.taken} blows land within 1.2 s of {y.open} openings ({y.punished} taken at once), without it {n.taken} of {n.open}");

        // --- 2. A Hound circles behind a busy target ---------------------------------------------------------------
        var behind=new Dictionary<bool,(float most,float share)>();
        foreach(bool on in new[]{true,false})
        {
            MonsterBrain.Circling=on;MonsterBrain.Punishing=false;
            hp.ConfigureState(9000,9000,false);
            PlacePlayer(arena,0);
            var d=Resources.Load<MonsterDefinition>("Hunt/Hound");
            var pack=new List<MonsterBrain>();
            for(int i=0;i<2;i++)
                pack.Add(Object.Instantiate(d.prefab,p.transform.position+p.transform.forward*(5+i)+p.transform.right*(i==0?0:2),Quaternion.LookRotation(-p.transform.forward)).GetComponent<MonsterBrain>());
            for(int i=0;i<3;i++)yield return null;
            foreach(var m in pack){var w=m.transform.position+Vector3.up*m.Size;m.Life.ReceiveHit(new CombatImpact(p.transform,w,"Wake","trial",1,0,0,null,(w-p.transform.position).normalized));}
            float most=0;int frames=0,back=0;
            for(float end=Time.time+10;Time.time<end;)
            {
                var first=pack[0];
                var to=Vector3.ProjectOnPlane(first.transform.position-p.transform.position,Vector3.up);
                if(to.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(to);
                c.Guard(true);
                var off=Vector3.ProjectOnPlane(pack[1].transform.position-p.transform.position,Vector3.up);
                float angle=Vector3.Angle(p.transform.forward,off);
                most=Mathf.Max(most,angle);frames++;if(angle>110)back++;
                yield return null;
            }
            c.Guard(false);
            behind[on]=(most,back/(float)Mathf.Max(1,frames));
            foreach(var m in pack)if(m)Object.Destroy(m.gameObject);
            for(float t=Time.time+.5f;Time.time<t;)yield return null;
        }
        Check(behind[true].most>110 && behind[true].share>behind[false].share,
            $"a second Hound works round behind a guarding target: with the behaviour it reaches {behind[true].most:0} degrees off the guard and stays behind {behind[true].share:P0} of the time, without it {behind[false].most:0} degrees and {behind[false].share:P0}");
        MonsterBrain.Punishing=wasPunishing;MonsterBrain.Circling=wasCircling;
    }
}
