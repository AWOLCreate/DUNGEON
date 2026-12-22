using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The enemy combat audit for the Sovereign: each sword blow he can be guarded against must be turned by a perfect guard
// raised as its wind-up ends, every blow is heard as it is drawn back, and hits on him show their numbers and build posture.
//   Unity -batchmode -executeMethod PhaseIIITest.Sovereign -guards
public static partial class PhaseIIITest
{
    static readonly string[] SwordBlows={"Reap","Return","Advance","Counter","Crownfall1","Crownfall2","Procession","Thrust","Reverse","Backhand","Riposte","DragCut","Tear","StumbleCut","FloatCut","FloatFall","FalseCrown"};
    static IEnumerator SovereignGuards(KistaWorld w,Transform hall)
    {
        var king=w.King;
        var life=p.GetComponent<Health>();
        var fight=p.GetComponent<CombatController>();
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");
        void Fresh()=>life.ConfigureState(5000,5000,false);
        void Face(float distance)
        {
            var f=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;
            var at=king.transform.position+f*distance;
            if(UnityEngine.AI.NavMesh.SamplePosition(at,out var g,2,UnityEngine.AI.NavMesh.AllAreas))at=g.position;
            MoveK(at);
            p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-at,Vector3.up));
        }
        IEnumerator Settle()
        {
            if(fight.Guarding)fight.Guard(false);
            for(int i=0;i<400 && (king.Awakening || fight.Phase==CombatPhase.Stagger || fight.Phase==CombatPhase.Hit || king.Attack!=null || king.InStance
                || king.Phase=="Hit" || king.Phase=="Recoil" || king.Phase=="Break" || king.Act!=null);i++)yield return null;
            for(int i=0;i<3;i++)yield return null;
            Fresh();king.posture.Clear();
            if(king.Phase=="Idle" && UnityEngine.AI.NavMesh.SamplePosition(hall.TransformPoint(0,0,4),out var mid,2,UnityEngine.AI.NavMesh.AllAreas))
            {king.Puppet=true;king.transform.SetPositionAndRotation(mid.position,Quaternion.LookRotation(-hall.forward));yield return null;}
        }
        Fresh();
        var unheard=new List<string>();
        foreach(var id in SwordBlows)
        {
            var move=regent.attacks.FirstOrDefault(a=>a.id==id);
            if(move==null){Check(false,$"Sovereign: {id} is in his book of moves");continue;}
            // A blow with time to draw back is heard in his plates, one that no guard stops has its horn, and the rest is in the cut itself
            // (KistaSovereign.Sounding; SovereignTrials measures when). Needs the sound on (-AudioMuted).
            if(!AudioCuePlayer.Has(!move.blockable?"KingWarnShort":move.startup>=.5f?"KingPlates":"KingSwing"))unheard.Add(id);
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            bool turned=false,broken=false;int turnedAt=0;float landedAfter=-1;
            for(int attempt=0;attempt<3 && !turned;attempt++)
            {
                {var s=Settle();while(s.MoveNext())yield return s.Current;}
                king.SkipOpening();
                Face(id=="Advance"?7:id=="Thrust"?3.2f:2.2f);
                yield return null;
                float before=life.CurrentHealth;
                turnedAt=king.Checks;king.Command(id);
                for(int i=0;i<200 && king.Attack!=move;i++)yield return null;
                float begun=Time.time-king.Age;life.Invulnerable=false;
                bool raised=false;
                while(king.Attack==move || king.Phase==id)
                {
                    p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up));
                    if(!raised && Time.time-begun>=move.startup-.02f){fight.Guard(true);raised=true;}
                    if(life.CurrentHealth<before && landedAfter<0)landedAfter=Time.time-begun-move.startup;
                    yield return null;
                    if(Time.time-begun>move.Duration+1)break;
                }
                for(int i=0;i<3;i++)
                {
                    if(king.Checks>turnedAt && life.CurrentHealth>=before){turned=true;broken=king.Phase=="Break";}
                    yield return null;
                }
                if(fight.Guarding)fight.Guard(false);
                Debug.Log($"III sovereign guard {id} attempt {attempt}: phase {king.Phase} turned {turned} lost {before-life.CurrentHealth} nearest {king.Nearest:F2} landed {(landedAfter<0?"never":$"{landedAfter:+0.00;-0.00} s")}");
            }
            Check(turned,$"Sovereign: a perfect guard raised as {id}'s wind-up ends turns it{(turned?broken?" and breaks his posture":"":landedAfter<0?" (it never landed)":$" (it landed {landedAfter:+0.00;-0.00} s from the wind-up's end)")}");
        }
        Check(unheard.Count==0,$"Sovereign: every sword blow is heard as it is drawn back{(unheard.Count>0?" (silent: "+string.Join(", ",unheard)+")":"")}");
        // His posture and the numbers on him.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        king.SkipOpening();Face(1.8f);
        int shown=DamageNumbers.Shown;float kingBefore=king.Life.CurrentHealth;
        var sword=p.GetComponent<PlayerAttack>();
        for(int i=0;i<4;i++)
        {
            king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position+Vector3.up*1.6f,"Cut","Player",30,.3f,0,null,p.transform.forward));
            for(int k=0;k<20;k++)yield return null;
        }
        Check(king.Life.CurrentHealth<kingBefore && DamageNumbers.Shown>shown,$"Sovereign: blows on him take health and show their numbers ({kingBefore-king.Life.CurrentHealth:0} taken, {DamageNumbers.Shown-shown} numbers)");
        Check(king.posture.Value>0 || king.Phase=="Break","Sovereign: blows on him build his posture");
    }
}
