using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// How one movement of the Sovereign becomes the next: every link in his book from the outcome that calls for it (a dodge, a
// hit, a guard, a parry), the sword carrying on from where it was, and then strings of his own choosing in both phases.
//   Unity -batchmode -executeMethod PhaseIIITest.Sovereign -flow
public static partial class PhaseIIITest
{
    static IEnumerator SovereignFlow(KistaWorld w,Transform hall)
    {
        var king=w.King;var life=p.GetComponent<Health>();var fight=p.GetComponent<CombatController>();
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");var book=king.Book;
        MonsterStrike S(string id)=>regent.attacks.First(a=>a.id==id);
        float Flat(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        void Watch()=>p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up));
        void Face(float distance)
        {
            var at=king.transform.position+Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized*distance;
            if(NavMesh.SamplePosition(at,out var g,2,NavMesh.AllAreas))at=g.position;
            MoveK(at);Watch();
        }
        IEnumerator Settle()
        {
            king.Onward="";king.Flow=false;king.Puppet=true;
            if(fight.Guarding)fight.Guard(false);
            for(int i=0;i<900 && (king.Act!=null || king.Phase!="Idle" || RoyalHazard.Count>0 || fight.Phase==CombatPhase.Stagger || fight.Phase==CombatPhase.Hit);i++)yield return null;
            life.ConfigureState(5000,5000,false);king.posture.Clear();
            if(NavMesh.SamplePosition(hall.TransformPoint(0,0,3),out var mid,2,NavMesh.AllAreas))king.transform.SetPositionAndRotation(mid.position,Quaternion.LookRotation(-hall.forward));
            for(int i=0;i<3;i++)yield return null;
        }
        MoveK(king.Doorway(0,-4));king.SkipOpening();
        for(int i=0;i<900 && king.Phase!="Idle";i++){life.Invulnerable=true;yield return null;}
        king.Puppet=true;MoveK(hall.TransformPoint(0,0,-6));
        // The blow that opens a clip's action, by the clip.
        string Blow(string clip)=>book.actions.SelectMany(a=>a.beats).Concat(book.links.SelectMany(l=>l.beats)).First(b=>b.clip==clip).strike;
        foreach(int stage in Arg("-stage","1,2").Split(',').Select(int.Parse))
        {
            if(stage==2)
            {
                {var s=Settle();while(s.MoveNext())yield return s.Current;}
                life.Invulnerable=true;king.DevAwaken();for(int i=0;i<1500 && (king.Awakening || king.Stage==1);i++)yield return null;
            }
            foreach(var link in book.links.Where(l=>stage==1?l.phase!=2:l.phase==2))
            {
                string from=Blow(link.after),to=link.beats[0].clip,name=$"{link.after} {link.on} to {to}";
                bool done=false;string seen="";
                for(int attempt=0;attempt<3 && !done;attempt++)
                {
                    {var s=Settle();while(s.MoveNext())yield return s.Current;}
                    var on=link.on==RoyalOutcome.Any?RoyalOutcome.Missed:link.on;
                    Face(link.after=="Procession3"?6:link.after=="AdvanceCut"?7:link.after=="Thronebreaker"?6:on==RoyalOutcome.Missed && link.near>2?link.near+1:2.3f);
                    life.Invulnerable=on==RoyalOutcome.Missed;
                    yield return null;
                    king.Flow=true;king.Onward=to;int linked=king.Linked,caught=king.Catches;
                    king.Command(from);if(on==RoyalOutcome.Blocked)fight.Guard(true);
                    bool raised=false,idle=false;float handed=-1,live=-1,worst=0,stand=0;Vector3 lastTip=default;float lastAt=0;
                    for(int i=0;i<1500 && king.Act!=null;i++)
                    {
                        Watch();
                        var a=king.Attack;
                        if(on==RoyalOutcome.Blocked && handed<0 && !fight.Guarding)fight.Guard(true);
                        if(on==RoyalOutcome.Parried && !raised && a!=null && a.id==from && king.Age>=a.startup-.02f){fight.Guard(true);raised=true;}
                        if(on==RoyalOutcome.Missed && link.near>2 && king.Phase==from && king.Age>a.startup+a.active)Face(link.near+1.2f);
                        var tip=king.transform.InverseTransformPoint(king.Motion.Point("Tip"));
                        if(handed<0 && king.Linked>linked)
                        {
                            handed=Time.time;king.Onward="none";if(fight.Guarding)fight.Guard(false);life.Invulnerable=true;lastAt=0;
                        }
                        // The point never jumps, and steel that is met throws it no faster than the swing it stopped (his cuts pass 70 m/s): what it covers in a frame while one clip takes over from the other.
                        if(handed>=0 && Time.time-handed<.3f && Time.time>handed && lastAt>handed-.0001f)worst=Mathf.Max(worst,(tip-lastTip).magnitude/Mathf.Max(.001f,Time.time-lastAt));
                        if(handed>=0 && live<0 && king.Active && king.Now!=null && king.Now.clip==to)live=Time.time;
                        if(handed<0 && king.Phase=="Idle")idle=true;
                        if(king.Opening)stand+=Time.deltaTime;
                        lastTip=tip;lastAt=Time.time;yield return null;
                    }
                    done=handed>=0;
                    if(!done){seen=$"outcome {king.Outcome} nearest {king.Nearest:F2}";continue;}
                    Debug.Log($"III flow {name}: tell {live-handed:F2}s tip {worst:F0} m/s open {stand:F2}s caught {king.Catches-caught}");
                    Check(!idle && live-handed>=(to=="Shove"?.4f:.45f),$"{name}: read before it lands ({live-handed:F2} s), with no pause between");
                    Check(worst<(link.at<=0?75:38),$"{name}: the sword goes on from where it was ({worst:F0} m/s at the hand-over)");
                    Check(stand>=.55f,$"{name}: and it ends in an opening ({stand:F2} s)");
                    Check(link.caught==(king.Catches>caught),$"{name}: {(link.caught?"the light turns the blade":"his own arm turns the blade")}");
                }
                Check(done,$"{name} happens ({seen})");
            }
            // Left to himself against someone who dodges, guards and stands by turns.
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            var lengths=new List<int>();var strings=new HashSet<string>();var opens=new List<float>();float still=0;
            foreach(int n in Enumerable.Range(0,stage==1?24:30))
            {
                {var s=Settle();while(s.MoveNext())yield return s.Current;}
                Face(2.6f);life.Invulnerable=n%3==0;yield return null;
                king.Flow=true;king.Command(n%2==0?"Decree":"Crownfall");
                var said="";string last="";int blows=0;float open=0;
                for(int i=0;i<2400 && king.Act!=null;i++)
                {
                    Watch();if(n%3==1 && !fight.Guarding)fight.Guard(true);
                    if(king.Now!=null && king.Now.clip!=last){last=king.Now.clip;said+=(said==""?"":" > ")+last;}
                    blows=Mathf.Max(blows,king.Blows);if(king.Opening)open+=Time.deltaTime;
                    yield return null;
                }
                // Turned aside or broken at the last, he stands reeling: that is the opening.
                if(king.Phase is "Recoil" or "Break")open+=king.Motion.Length("Recoil");
                lengths.Add(blows);strings.Add(said);opens.Add(open);
                Debug.Log($"III string {stage}.{n} {(n%3==0?"dodged":n%3==1?"guarded":"struck")}: {said} open {open:F2}s");
            }
            int most=stage==2?book.stringTwo:book.stringOne;
            Check(lengths.Max()<=most && lengths.Average()>(stage==1?1.9f:2.4f),$"phase {stage}: strings of {lengths.Min()} to {lengths.Max()} blows (at most {most}), {lengths.Average():F1} on average");
            Check(strings.Count>=(stage==1?7:14),$"phase {stage}: {strings.Count} different strings in {lengths.Count}");
            Check(opens.Min()>=.55f,$"phase {stage}: every string ends open ({opens.Min():F2} s at least, {opens.Average():F2} s on average)");
        }
        king.Flow=false;king.Onward="";life.Invulnerable=false;
    }
}
