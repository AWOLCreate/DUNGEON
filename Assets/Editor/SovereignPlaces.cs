#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// The King left to his own choices while the player stands where the hall is awkward: on the stairs, against a wall, in a
// corner, behind the throne and by the doors. -executeMethod PhaseIIITest.Sovereign -places
public static partial class PhaseIIITest
{
    static IEnumerator SovereignPlaces(KistaWorld w,Transform hall)
    {
        var king=w.King;var life=p.GetComponent<Health>();var fight=p.GetComponent<CombatController>();
        life.Invulnerable=true;king.SkipOpening();
        Vector3 On(float x,float z)=>NavMesh.SamplePosition(hall.TransformPoint(x,0,z),out var g,4,NavMesh.AllAreas)?g.position:hall.TransformPoint(x,0,z);
        // The stairs: the first place up the middle of the hall that is neither the floor nor the dais.
        float floor=On(0,0).y,dais=On(0,king.transform.parent?22:22).y;var stairs=On(0,14);
        for(float z=4;z<26;z+=.25f){var s=On(0,z);if(s.y>floor+(dais-floor)*.35f && s.y<floor+(dais-floor)*.7f){stairs=s;break;}}
        Debug.Log($"III places floor {floor:F2} dais {dais:F2} stairs {hall.InverseTransformPoint(stairs)}");
        // Only ground that can be walked to counts: there is floor marked inside the great pillars that nobody can reach.
        var way=new NavMeshPath();
        bool Reach(Vector3 q)=>NavMesh.CalculatePath(On(0,0),q,NavMesh.AllAreas,way) && way.status==NavMeshPathStatus.PathComplete && !Physics.CheckSphere(q+Vector3.up*1.1f,.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        Vector3 wall=On(0,0),pillar=On(0,0);
        for(float x=8;x<20;x+=.25f){var q=On(x,-3);if(Reach(q) && hall.InverseTransformPoint(q).x>hall.InverseTransformPoint(wall).x)wall=q;}
        for(float x=8;x<20;x+=.25f){var q=On(x,1);if(Reach(q) && Physics.Linecast(On(0,1)+Vector3.up*1.5f,q+Vector3.up*1.5f)){pillar=q;break;}}
        Debug.Log($"III places wall {hall.InverseTransformPoint(wall)} pillar {hall.InverseTransformPoint(pillar)}");
        var spots=new List<(string,Vector3)>{("on the stairs",stairs),("against the side wall",wall),("behind a pillar",pillar),("in a corner",On(-12.5f,-25)),("beside the throne",On(7,24)),("by the doors",On(0,-25)),("in the mouth of the doorway",king.Doorway(0,-.6f))};
        for(int stage=1;stage<=2;stage++)
        {
            if(stage==2)
            {
                for(int i=0;i<1500 && king.Act!=null;i++)yield return null;
                king.DevAwaken();for(int i=0;i<1500 && (king.Awakening || king.Stage==1);i++)yield return null;
                Check(king.Stage==2,"awake for the second half of the places");
            }
            foreach(var (name,at) in spots)
            {
                var used=new HashSet<string>();float worst=0,drop=0,near=99;int landed=king.AttackCount;bool outside=false,bad=false;float still=0,longest=0;var last=king.transform.position;
                for(float began=Time.time;Time.time-began<16;)
                {
                    // Knocked away or pushed, the player walks back; between blows only.
                    if((fight.Phase is CombatPhase.Ready or CombatPhase.Idle) && Vector3.Distance(p.transform.position,at)>1.5f)MoveK(at);
                    p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up)+Vector3.forward*.001f);
                    life.ConfigureState(life.BaseMaxHealth,life.BaseMaxHealth,false);
                    if(king.Act!=null)used.Add(king.Act.id);
                    var feet=king.transform.position;var local=hall.InverseTransformPoint(feet);
                    outside|=Mathf.Abs(local.x)>19.8f || local.z<-30.5f || local.z>29.5f;
                    bad|=float.IsNaN(feet.x);
                    bool airborne=king.Now!=null && king.Now.motion==RoyalMotion.Leap;
                    if(!airborne)
                    {
                        if(NavMesh.SamplePosition(feet,out var g,3,NavMesh.AllAreas)){worst=Mathf.Max(worst,Vector3.ProjectOnPlane(g.position-feet,Vector3.up).magnitude);drop=Mathf.Max(drop,Mathf.Abs(g.position.y-feet.y));}
                        else worst=3;
                    }
                    near=Mathf.Min(near,Vector3.ProjectOnPlane(feet-p.transform.position,Vector3.up).magnitude);
                    if(king.Act==null && king.Phase=="Idle" && (feet-last).magnitude<.002f)still+=Time.deltaTime;else still=0;
                    longest=Mathf.Max(longest,still);last=feet;
                    yield return null;
                }
                Debug.Log($"III places phase {stage} {name}: {string.Join(",",used)} | off the ground {worst:F2}/{drop:F2} m, nearest {near:F2} m, longest idle {longest:F1} s, player {fight.Phase} at {hall.InverseTransformPoint(p.transform.position)} king {hall.InverseTransformPoint(king.transform.position)} {king.Status} {king.Playing} sees {(!Physics.Linecast(king.transform.position+Vector3.up*1.7f,p.transform.position+Vector3.up,out var seen) || seen.collider.GetComponentInParent<Health>()==life?"yes":seen.collider.name+" "+hall.InverseTransformPoint(seen.point)+" "+seen.collider.bounds.size)} puppet {king.Puppet}");
                Check(!bad && !outside && worst<.6f && drop<.7f,$"phase {stage}, player {name}: he keeps to the floor and inside the hall");
                Check(used.Count>0,$"phase {stage}, player {name}: he still fights ({used.Count} different actions in 16 s)");
                Check(longest<4,$"phase {stage}, player {name}: he never stands lost");
            }
        }
        for(int i=0;i<1500 && king.Act!=null;i++)yield return null;
        // A bow and a spell from across the hall.
        MoveK(On(0,-20));yield return null;king.Puppet=true;
        for(int i=0;i<900 && king.Phase!="Idle";i++)yield return null;
        {
            float had=king.Life.CurrentHealth;king.Life.ReceiveHit(new CombatImpact(p.transform,king.Motion.Point("Core"),"dungeon.Arrow","Arrow",4,0,0));
            Check(king.Life.CurrentHealth<had,$"an arrow wounds him from range ({had-king.Life.CurrentHealth:F1})");
        }
        // What the cloth costs: many frames' worth in one go.
        {
            var step=typeof(SovereignCape).GetMethod("LateUpdate",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            var clock=System.Diagnostics.Stopwatch.StartNew();const int n=300;
            for(int i=0;i<n;i++)step.Invoke(king.Cape,null);
            float ms=(float)clock.Elapsed.TotalMilliseconds/n;
            Check(ms<1.6f,$"the mantle costs {ms:F3} ms a frame of {Time.deltaTime*1000:F1} ms, in the editor");
        }
        king.Puppet=false;life.Invulnerable=false;
    }
}
#endif
