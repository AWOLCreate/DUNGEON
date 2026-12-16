using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Phase IX Hound scent trail (MonsterHound.cs), measured with the behaviour on and off: the player is hidden in a smoke cloud and walks an L-shaped path away; a Hound that follows the scent
//     ends nearer the player than one that searches round the last place it saw them.
//   Unity -batchmode -executeMethod PhaseIIITest.Hound     prints "III results N checks, M failures"
public static partial class PhaseIIITest
{
    public static void Hound()=>Begin("hound",CombatLabBuild.Scene);

    static IEnumerator HoundRun()
    {
        StatusTuning.Live.enabled=false;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var arena=new Vector3(0,.12f,-12);
        var d=Resources.Load<MonsterDefinition>("Hunt/Hound");
        bool wasScent=MonsterBrain.Scenting;

        // --- 1. Scent trail ---------------------------------------------------------------------------------------------
        var result=new Dictionary<bool,(float end,int steps)>();
        foreach(bool on in new[]{true,false})
        {
            MonsterBrain.Scenting=on;MonsterBrain.ScentSteps=0;
            hp.ConfigureState(9000,9000,false);
            PlacePlayer(arena,0);
            var hound=Object.Instantiate(d.prefab,p.transform.position+p.transform.forward*6,Quaternion.LookRotation(-p.transform.forward)).GetComponent<MonsterBrain>();
            for(int i=0;i<3;i++)yield return null;
            var w=hound.transform.position+Vector3.up*hound.Size;
            hound.Life.ReceiveHit(new CombatImpact(p.transform,w,"Wake","trial",1,0,0,null,(w-p.transform.position).normalized));
            for(float t=Time.time+1;Time.time<t;)yield return null;
            // Hidden: the whole arena is one smoke cloud, and the player walks away 7 m, then 7 m to the side.
            AbilityCaster.Veil(arena,60,30);
            var start=p.transform.position;
            var corner=start-p.transform.forward*7;
            var goal=corner+p.transform.right*7;
            for(float t=0;t<4;t+=Time.deltaTime)
            {
                p.transform.position=t<2?Vector3.Lerp(start,corner,t/2):Vector3.Lerp(corner,goal,(t-2)/2);
                hp.ConfigureState(9000,9000,false);
                yield return null;
            }
            for(float t=Time.time+8;Time.time<t;){hp.ConfigureState(9000,9000,false);yield return null;}
            float end=hound?Vector3.ProjectOnPlane(hound.transform.position-p.transform.position,Vector3.up).magnitude:99;
            result[on]=(end,MonsterBrain.ScentSteps);
            if(hound)Object.Destroy(hound.gameObject);
            for(float t=Time.time+.5f;Time.time<t;)yield return null;
        }
        Check(result[true].steps>0 && result[true].end<result[false].end,
            $"out of sight, a Hound follows the scent: it ends {result[true].end:0.0} m from the player ({result[true].steps} scent steps), without the scent {result[false].end:0.0} m");

        MonsterBrain.Scenting=wasScent;
    }
}
