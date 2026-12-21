using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase VIII+ items 90-98: the Unbound Sovereign's abilities and the director, in the real throne hall.
//   Unity -batchmode -executeMethod PhaseIIITest.Unbound
public static partial class PhaseIIITest
{
    public static void Unbound()
    {
        SessionState.SetInt("Kista.Seed",212);
        SessionState.SetInt("Kista.Force",2);
        Begin("unbound","Assets/Scenes/CampScene.unity");
    }
    static IEnumerator UnboundRun(KistaWorld w,Transform hall)
    {
        if(SessionState.GetInt("Kista.Sheet",0)==1){SessionState.EraseInt("Kista.Sheet");var sheet=BossSheetRun(w,hall);while(sheet.MoveNext())yield return sheet.Current;yield break;}
        var king=w.King;
        var life=p.GetComponent<Health>();
        var fight=p.GetComponent<CombatController>();
        void Fresh()=>life.ConfigureState(life.BaseMaxHealth,life.BaseMaxHealth,false);
        float Flat(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        void Face(float distance,float side=0)
        {
            var f=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;
            var r=Vector3.Cross(Vector3.up,f);
            var at=king.transform.position+f*distance+r*side;
            if(NavMesh.SamplePosition(at,out var g,2,NavMesh.AllAreas))at=g.position;
            MoveK(at);
            p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-at,Vector3.up));
        }
        // Somewhere on the hall floor this far from a point and away from the boss.
        Vector3 Away(Vector3 from,float distance)
        {
            for(int i=0;i<24;i++)
            {
                var at=from+Quaternion.Euler(0,i*15,0)*Vector3.forward*distance;
                var local=hall.InverseTransformPoint(at);
                if(Mathf.Abs(local.x)>9 || local.z<3 || local.z>22)continue;
                if(NavMesh.SamplePosition(at,out var g,1,NavMesh.AllAreas) && Flat(g.position,king.transform.position)>3)return g.position;
            }
            return from;
        }
        IEnumerator Settle()
        {
            for(int i=0;i<600 && (king.Awakening || fight.Phase==CombatPhase.Stagger || fight.Phase==CombatPhase.Hit || king.Attack!=null || RoyalHazard.Count>0 || king.Phase=="Hit" || king.Phase=="Recoil");i++)yield return null;
            for(int i=0;i<3;i++)yield return null;
            if(fight.Guarding)fight.Guard(false);
            Fresh();
        }
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");
        MonsterStrike S(string id)=>regent.attacks.First(a=>a.id==id);
        MoveK(hall.TransformPoint(0,0,8));
        for(int i=0;i<9;i++)yield return null;
        king.Challenge();
        for(int i=0;i<600 && king.Phase=="Rise";i++)yield return null;
        king.Life.TakeDamage(king.Life.CurrentHealth-Mathf.FloorToInt(king.Life.BaseMaxHealth*.49f));
        for(int i=0;i<900 && (king.Stage==1 || king.Awakening);i++)yield return null;
        Check(king.Stage==2 && !king.Awakening,"Unbound for the trials");
        king.Puppet=true;
        {
            // 99: Phase II opens the seams the light breaks through: a reachable weak point, not a hidden one.
            var vol=king.Volumes;
            var fwd=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;
            var seams=Enumerable.Range(0,vol.Regions).Where(i=>vol.PartAt(i)==BodyPart.Gap).ToList();
            var hits=seams.Select(i=>vol.Touch(vol.Center(i)+fwd*1.2f,vol.Center(i),.05f,out _,out var got)?got:BodyPart.Body).ToList();
            Debug.Log("III unbound seams "+string.Join(",",hits)+" radii "+string.Join(",",seams.Select(i=>vol.Radius(i).ToString("F2"))));
            Check(vol.GapsOpen && seams.Count>=4 && hits.Count(h=>h==BodyPart.Gap)>=seams.Count-1 && vol.Rules(BodyPart.Gap).health>1.4f,"phase II seams are open weak points");
        }
        // Keep the Sovereign alive through all of it.
        king.Life.ConfigureState(king.Life.BaseMaxHealth,king.Life.BaseMaxHealth/2,false);

        // ---- 91 Falling Kingdom: three leaps, each landing marked when it leaves the ground, no tracking after.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(10);
        yield return null;
        int hp=life.CurrentHealth;
        king.Unleash("Fall");
        var landings=new List<Vector3>();var clips=new List<string>();var results=new List<string>();
        bool tracked=false;
        for(int leap=0;leap<3;leap++)
        {
            for(int i=0;i<300 && !(king.Attack!=null && king.Attack.id=="Fall" && king.LastLanding=="");i++)yield return null;
            var marked=king.Landing;
            bool shown=king.Telegraph && king.Telegraph.name=="Descent mark";
            landings.Add(marked);
            for(int i=0;i<3;i++)yield return null;
            clips.Add(king.Playing);
            // Second leap: the player runs well clear after it has committed.
            if(leap==1)MoveK(Away(marked,8.5f));
            for(int i=0;i<300 && king.LastLanding=="";i++)
            {
                tracked|=(king.Landing-marked).sqrMagnitude>.001f;
                yield return null;
            }
            results.Add(king.LastLanding+(shown?"":"(unmarked)"));
            Check(Flat(king.transform.position,marked)<.3f,"leap "+(leap+1)+" lands on its mark");
            if(leap<2)Face(8);
        }
        for(int i=0;i<300 && king.Attack!=null;i++)yield return null;
        Debug.Log($"III unbound falls {string.Join(",",results)} clips {string.Join(",",clips)} hp {hp}->{life.CurrentHealth}");
        Check(results.Count==3 && results.All(r=>!r.Contains("unmarked")),"each of three landings is marked first");
        Check(results[1]=="Clear" && !tracked,"a committed leap does not follow the player");
        Check(clips.Distinct().Count()==2,"two different leap animations");
        Check(S("FallWave").damage<S("Fall").damage,"shockwave weaker than the blade");

        // ---- 92 Azure Judgment: three real crescents that travel from him, at three heights.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(8);
        yield return null;
        hp=life.CurrentHealth;
        king.Unleash("WaveHigh");
        var seen=new Dictionary<string,(Vector3 start,float y,bool moved)>();
        var dmg=new Dictionary<string,int>();
        int mark=life.CurrentHealth;
        for(int i=0;i<900 && (king.Attack!=null || RoyalHazard.Live.Any(h=>h is AzureCrescent));i++)
        {
            foreach(var c in RoyalHazard.Live.OfType<AzureCrescent>())
            {
                if(!seen.ContainsKey(c.name))seen[c.name]=(c.transform.position,c.transform.position.y-king.transform.position.y,false);
                else if(Flat(c.transform.position,seen[c.name].start)>1)seen[c.name]=(seen[c.name].start,seen[c.name].y,true);
            }
            if(life.CurrentHealth<mark){var last=RoyalHazard.Live.OfType<AzureCrescent>().OrderBy(c=>Flat(c.transform.position,p.transform.position)).FirstOrDefault();dmg[last?last.name:"?"]=mark-life.CurrentHealth;mark=life.CurrentHealth;}
            yield return null;
        }
        Debug.Log("III unbound crescents "+string.Join(", ",seen.Select(k=>$"{k.Key} y={k.Value.y:F2} from {Flat(k.Value.start,king.transform.position):F1}m moved={k.Value.moved}"))+" hits "+string.Join(",",dmg.Select(k=>k.Key+"="+k.Value)));
        Check(seen.Count==3 && seen.Values.All(v=>v.moved),"three crescents, each travelling");
        Check(seen.Values.Select(v=>Mathf.Round(v.y*10)).Distinct().Count()==3,"high, low and rising crescents differ");
        Check(seen.Values.All(v=>Flat(v.start,p.transform.position)>4),"crescents start at the Sovereign, not at the player");
        Check(life.CurrentHealth<hp,"a crescent that reaches the player hurts");
        // Dodging through one: a fresh high crescent, dodged as it arrives.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(8);
        yield return null;
        hp=life.CurrentHealth;
        king.Unleash("WaveHigh");
        bool dodged=true;int dodges=0;
        var answered=new HashSet<AzureCrescent>();
        for(int i=0;i<900 && (king.Attack!=null || RoyalHazard.Live.Any(h=>h is AzureCrescent));i++)
        {
            foreach(var c in RoyalHazard.Live.OfType<AzureCrescent>().ToList())
                if(!answered.Contains(c) && Flat(c.transform.position,p.transform.position)<2.2f)
                {answered.Add(c);bool ok=fight.Dodge(new Vector2(dodges%2==0?1:-1,0));dodged&=ok;dodges++;}
            yield return null;
        }
        Debug.Log($"III unbound crescent dodges {dodges} all accepted {dodged} hp {hp}->{life.CurrentHealth}");
        Check(dodges==3 && dodged && life.CurrentHealth==hp,"dodging carries the player through every crescent");

        // ---- 93 Blades of the Fallen.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(6);
        yield return null;
        hp=life.CurrentHealth;
        king.Unleash("Blades");
        for(int i=0;i<300 && !RoyalHazard.Live.Any(h=>h is FallenBlade);i++)yield return null;
        var blades=RoyalHazard.Live.OfType<FallenBlade>().ToList();
        {var k=hall.InverseTransformPoint(p.transform.position);Shot("P2Blades",hall,k+new Vector3(5,4,-6),k+Vector3.up);}
        float gap=float.MaxValue;
        for(int a=0;a<blades.Count;a++)for(int b=a+1;b<blades.Count;b++)gap=Mathf.Min(gap,Flat(blades[a].transform.position,blades[b].transform.position));
        bool under=blades.Any(b=>Flat(b.transform.position,p.transform.position)<.6f);
        Check(blades.Count>=2 && blades.Count<=5 && gap>=3 && under && blades.All(b=>!b.Landed),"marked circles appear before any blade falls, at most five, 3 m apart");
        // Step to open floor: nearest point at least 2.5 m from every circle.
        var safe=p.transform.position;
        for(float r=2.5f;r<9;r+=.5f)
        {
            bool found=false;
            for(int k=0;k<24 && !found;k++)
            {
                var at=p.transform.position+Quaternion.Euler(0,k*15,0)*Vector3.forward*r;
                if(NavMesh.SamplePosition(at,out var g,.8f,NavMesh.AllAreas) && blades.All(b=>Flat(b.transform.position,g.position)>S("Blades").reach+1) && Flat(g.position,king.transform.position)>3)
                {safe=g.position;found=true;}
            }
            if(found)break;
        }
        MoveK(safe);
        for(int i=0;i<600 && blades.Any(b=>b && !b.Landed);i++)yield return null;
        for(int i=0;i<20;i++)yield return null;
        bool lingering=blades.Any(b=>b);
        Debug.Log($"III unbound blades {blades.Count} gap {gap:F2} hp {hp}->{life.CurrentHealth} lingering {lingering}");
        Check(life.CurrentHealth==hp,"open floor between the circles is safe");
        Check(lingering,"planted blades linger");
        for(int i=0;i<900 && blades.Any(b=>b);i++)yield return null;
        Check(!blades.Any(b=>b),"planted blades go away");

        // ---- 94 Phantom Procession.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(9);
        yield return null;
        float startGap=Flat(king.transform.position,p.transform.position);
        king.Unleash("Procession");
        float closest=startGap;int ghostsMax=0;bool overlapped=false;
        for(int i=0;i<900 && king.Attack!=null && king.Attack.id=="Procession";i++)
        {
            closest=Mathf.Min(closest,Flat(king.transform.position,p.transform.position));
            var ghosts=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name.StartsWith("Afterimage")).ToList();
            ghostsMax=Mathf.Max(ghostsMax,ghosts.Count);
            overlapped|=ghosts.Any(g=>g.GetComponentInChildren<Collider>() || g.GetComponentInChildren<Health>());
            yield return null;
        }
        Debug.Log($"III unbound procession gap {startGap:F2}->{closest:F2} chain {king.ChainIndex} afterimages {king.Afterimages} (max {ghostsMax} at once)");
        Check(king.ChainIndex==2 && king.Afterimages>=6,"three gliding strikes leave afterimages");
        Check(!overlapped,"afterimages cannot hurt or be hit");
        Check(closest>=1.5f && startGap-closest>3,"he closes in but never into the player");

        // ---- 95 The Final Coronation: three rings; the gaps and a dodge get the player through untouched.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(5);
        yield return null;
        life.Invulnerable=false;
        hp=life.CurrentHealth;
        var centre=king.transform.position;
        king.Unleash("Coronation");
        for(int i=0;i<600 && !RoyalHazard.Live.Any(h=>h is CoronationRing);i++)yield return null;
        var rings=RoyalHazard.Live.OfType<CoronationRing>().ToList();
        for(int i=0;i<16;i++)yield return null;
        {var k=hall.InverseTransformPoint(king.transform.position);Shot("P2Coronation",hall,k+new Vector3(0,9,-7),k);}
        Check(rings.Count==3 && rings.Count(r=>r.GapWidth>0)==2,"three rings, two with gaps");
        bool ringDodge=false;
        var ringHits=new Dictionary<CoronationRing,int>();
        for(int i=0;i<1200 && rings.Any(r=>r);i++)
        {
            var next=rings.Where(r=>r && (!r.Released || r.Radius<Flat(p.transform.position,centre)+1f)).OrderBy(r=>r.Released?0:1).ThenBy(r=>-r.Radius).FirstOrDefault();
            if(next && next.GapWidth>0 && !next.InGap(p.transform.position))
            {
                // Walk around to the gap at the same distance.
                float d=Flat(p.transform.position,centre);
                var at=centre+Quaternion.Euler(0,next.GapAt,0)*Vector3.forward*d;
                if(NavMesh.SamplePosition(at,out var g,1,NavMesh.AllAreas))MoveK(g.position);
            }
            foreach(var r in rings)if(r)ringHits[r]=r.Hits;
            if(next && next.GapWidth==0 && next.Released && !ringDodge && next.Radius>Flat(p.transform.position,centre)-.55f){p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(centre-p.transform.position,Vector3.up));ringDodge=fight.Dodge(new Vector2(0,1));}
            yield return null;
        }
        Debug.Log($"III unbound coronation rings {rings.Count} hits {string.Join("/",ringHits.Values)} dodge {ringDodge} hp {hp}->{life.CurrentHealth}");
        Check(ringDodge && life.CurrentHealth==hp,"gaps and a dodge carry the player through all three rings");
        // Standing still with no answer is punished.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(5);
        yield return null;
        hp=life.CurrentHealth;
        king.Unleash("Coronation");
        for(int i=0;i<1200 && (king.Attack!=null || RoyalHazard.Live.Any(h=>h is CoronationRing));i++)yield return null;
        Debug.Log($"III unbound coronation still hp {hp}->{life.CurrentHealth}");
        Check(life.CurrentHealth<hp,"standing still in the rings hurts");

        // ---- 96 Echoes of Kista.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(5);
        yield return null;
        hp=life.CurrentHealth;
        king.Unleash("Echo");
        for(int i=0;i<300 && !RoyalHazard.Live.Any(h=>h is KnightEcho);i++)yield return null;
        var echoes=RoyalHazard.Live.OfType<KnightEcho>().ToList();
        for(int i=0;i<20;i++)yield return null;
        {var k=hall.InverseTransformPoint(p.transform.position);Shot("P2Echoes",hall,k+new Vector3(5,4,-6),k+Vector3.up);}
        Check(echoes.Count>=1 && echoes.Count<=king.maxEchoes,"a few knights at most");
        Check(echoes.All(e=>!e.GetComponentInChildren<Health>() && !e.GetComponentInChildren<Collider>()),"knights are hazards, not creatures");
        Check(echoes.All(e=>e.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).All(m=>m && m.color.g>m.color.b && m.color.g>m.color.r)),"knights are a different colour from the Sovereign's azure");
        var cuts=new List<float>();
        for(int i=0;i<900 && echoes.Any(e=>e);i++)
        {
            foreach(var e in echoes)if(e && e.Struck && cuts.Count<echoes.Count(x=>!x || x.Struck))cuts.Add(Time.time);
            yield return null;
        }
        Debug.Log($"III unbound echoes {echoes.Count} cuts {string.Join(",",cuts.Select(c=>c.ToString("F2")))} hp {hp}->{life.CurrentHealth}");
        Check(cuts.Count==echoes.Count && (cuts.Count<2 || cuts.Max()-cuts.Min()>.3f),"each knight cuts in turn, then all are gone");
        Check(life.CurrentHealth<hp,"standing where they aimed is punished");

        // ---- 97 Shattered Throne.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        Face(6);
        yield return null;
        hp=life.CurrentHealth;
        king.Unleash("Shatter");
        var eruptions=RoyalHazard.Live.OfType<ThroneEruption>().ToList();
        Check(eruptions.All(e=>e.GetComponentsInChildren<Collider>().Length==0),"eruption marks have no colliders");
        bool onMe=eruptions.Any(e=>Flat(e.transform.position,p.transform.position)<.5f);
        {
            var clear=p.transform.position;
            for(float r=3;r<10 && clear==p.transform.position;r+=.5f)
                for(int k=0;k<24;k++)
                {
                    var at=p.transform.position+Quaternion.Euler(0,k*15,0)*Vector3.forward*r;
                    if(NavMesh.SamplePosition(at,out var g,.8f,NavMesh.AllAreas) && eruptions.All(e=>Flat(e.transform.position,g.position)>S("Shatter").reach+1) && Flat(g.position,king.transform.position)>3){clear=g.position;break;}
                }
            MoveK(clear);
        }
        var times=new List<float>();
        for(int i=0;i<900 && eruptions.Any(e=>e);i++)
        {
            int done=eruptions.Count(e=>!e || e.Erupted);
            while(times.Count<done)times.Add(Time.time);
            yield return null;
        }
        var path=new NavMeshPath();
        NavMesh.SamplePosition(p.transform.position,out var fromHit,2,NavMesh.AllAreas);NavMesh.SamplePosition(king.transform.position,out var toHit,2,NavMesh.AllAreas);
        bool open=NavMesh.CalculatePath(fromHit.position,toHit.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
        Debug.Log($"III unbound shatter marks {eruptions.Count} on player {onMe} times {string.Join(",",times.Select(t=>t.ToString("F2")))} hp {hp}->{life.CurrentHealth} path {open}");
        Check(eruptions.Count==3 && onMe,"three marked patches, one under the player");
        Check(times.Count==3 && times.Max()-times.Min()>.5f,"they erupt one after another");
        Check(life.CurrentHealth==hp,"stepping off the cracked ground is safe");
        Check(eruptions.All(e=>!e) && !Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None).Any(o=>KistaWorld.Live.InHall(o.transform.position,-1)) && !Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t=>t.name=="Throne eruption"),"eruptions leave nothing that blocks the floor");

        // ---- 98 The director, live: the Sovereign chooses for himself for a while.
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        king.Puppet=false;
        life.Invulnerable=true;
        Face(7);
        var picks=new List<string>();int peakHazards=0;float idleSince=Time.time;var rests=new List<float>();
        string current=null;
        float lowKing=99,lowMe=99;bool strayed=false;
        float until=Time.time+40;
        while(Time.time<until && picks.Count<12)
        {
            if(king.Attack!=null && current==null){current=king.Ability;picks.Add(king.Ability+"@"+king.Attack.id);rests.Add(Time.time-idleSince);}
            if(king.Attack==null && current!=null && !king.Awakening){current=null;idleSince=Time.time;}
            peakHazards=Mathf.Max(peakHazards,RoyalHazard.Live.Count(h=>h.Occupies));
            lowKing=Mathf.Min(lowKing,hall.InverseTransformPoint(king.transform.position).y);lowMe=Mathf.Min(lowMe,hall.InverseTransformPoint(p.transform.position).y);
            strayed|=!KistaWorld.Live.InHall(king.transform.position,0) || !KistaWorld.Live.InHall(p.transform.position,0);
            // Wander so range changes.
            if(Random.value<.004f)MoveK(Away(king.transform.position,Random.Range(3f,12f)));
            yield return null;
        }
        life.Invulnerable=false;
        var chosen=picks.Select(x=>x.Split('@')[0]).ToList();
        Debug.Log($"III unbound director {string.Join(" ",chosen)} hazards peak {peakHazards} rests {string.Join(",",rests.Skip(1).Select(r=>r.ToString("F2")))}");
        Check(chosen.Distinct().Count()>=4,"the director uses several abilities");
        bool repeats=false;for(int i=1;i<chosen.Count;i++)repeats|=chosen[i]==chosen[i-1] && chosen[i]!="Reap";
        Check(!repeats,"no ability straight after itself");
        Check(!Enumerable.Range(1,Mathf.Max(0,chosen.Count-1)).Any(i=>chosen[i]=="Coronation" && chosen[i-1]=="Coronation"),"no ultimate twice in a row");
        Check(peakHazards<=king.director.maxHazards,"hazards stay under the cap");
        var second=king.director.options.Where(o=>o.phase==2).Select(o=>o.id).Distinct().ToList();// Phase I's moves are fixed in KistaSovereign; two of them (the Decree and Crownfall) are kept in Phase II on purpose.
        var first=new List<string>{"Descent","Thronebreaker","Advance","Reap","Return","Crownfall1","Crownfall2","Crownfall3","Edict","Reprisal"};var fresh=second.Except(first).ToList();int freshPicks=chosen.Count(fresh.Contains);
        Debug.Log($"III unbound library phase I [{string.Join(" ",first)}] phase II [{string.Join(" ",second)}] low king {lowKing:F2} player {lowMe:F2} strayed {strayed}");
        Check(fresh.Count>=6 && fresh.Count*3>=second.Count*2 && chosen.All(second.Contains) && freshPicks*5>=chosen.Count*2 && chosen.Where(fresh.Contains).Distinct().Count()>=3,$"Phase II fights from a largely new library: {fresh.Count} of its {second.Count} abilities do not exist in Phase I ({string.Join(", ",fresh)}), and {freshPicks} of {chosen.Count} moves he chose were new ones");
        Check(lowKing>-.3f && lowMe>-.3f,$"nobody sinks through the floor in a free fight (lowest: King {lowKing:F2} m, player {lowMe:F2} m)");
        Check(!strayed,"neither the King nor the player leaves the hall's walls in a free fight");
        Check(rests.Skip(1).All(r=>r>=.3f),"he recovers between abilities");
        // Aim spreads across players: two stand-ins at equal distance are each aimed at.
        var a1=new GameObject("Stand-in A").AddComponent<Health>();var a2=new GameObject("Stand-in B").AddComponent<Health>();
        a1.ConfigureState(100,100,false);a2.ConfigureState(100,100,false);
        a1.transform.position=king.transform.position+Vector3.right*5;a2.transform.position=king.transform.position+Vector3.left*5;
        var aims=new BossDirector();
        for(int i=0;i<6;i++)aims.Aim(king.transform.position,new[]{a1,a2});
        Check(aims.AimedAt(a1)==3 && aims.AimedAt(a2)==3,"aim alternates between players");
        Object.Destroy(a1.gameObject);Object.Destroy(a2.gameObject);
        {var s=Settle();while(s.MoveNext())yield return s.Current;}

        // ---- 150-152 developer panel, and the empty-hall reset (144).
        {
            if(life.IsDead || fight.Phase==CombatPhase.Disabled){life.Revive(1);yield return null;}
            Fresh();life.Invulnerable=true;
            king.Puppet=true;
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            string combatText=DevConsole.CombatText(p.GetComponent<PlayerAttack>()),dungeonText=DevConsole.DungeonText(w);
            Debug.Log("III dev combat\n"+combatText);Debug.Log("III dev dungeon\n"+dungeonText);
            Check(DevConsole.Allowed && new[]{"State","Attack","Direction","Velocity","Momentum","Charge","Clash","Active window","Feint window","Morph window","Perfect guard","Perfect dodge","Stamina","mana","posture","Enemy","Hyperarmour","Weak points","Durability","Authority"}.All(combatText.Contains),"the combat page lists every required reading");
            Check(dungeonText.Contains("Seed "+w.plan.seed) && dungeonText.Contains("THRONE") && dungeonText.Contains("Expansion sockets") && dungeonText.Contains("Boss candidates") && dungeonText.Split('\n').Length>w.plan.rooms.Count+6,"the dungeon page lists seed, rooms, sockets, stairs and boss placement");
            Check(DevConsole.Do("Boss generation: force none",out _) && DevConsole.ForceBoss==0 && DevConsole.Do("Boss generation: force in tonight's expansion",out _) && DevConsole.ForceBoss==Mathf.Clamp(w.plan.day+1,1,3) &&
                DevConsole.Do("Boss generation: natural odds",out _) && DevConsole.ForceBoss==-1,"boss generation can be forced on, off and back to natural odds");
            int full=king.Life.maxHealth;
            king.Life.TakeDamage(40);
            Check(DevConsole.Do("Reset boss health",out _) && king.Life.CurrentHealth==full,"reset boss health");
            Check(DevConsole.Do("Reset boss posture",out _) && king.posture.Value==0,"reset boss posture");
            Check(DevConsole.Do("Ability: Judgment",out _),"an ability is accepted by name");
            yield return null;
            Check(king.Attack!=null && king.Attack.id=="Judgment","and he performs it");
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(5);
            for(int i=0;i<5;i++)yield return null;
            var shovedFrom=p.transform.position;
            Check(DevConsole.Do("Test knockback on me",out _),"knockback test runs");
            float shoved=0;
            for(int i=0;i<25;i++){shoved=Mathf.Max(shoved,Flat(p.transform.position,shovedFrom));yield return null;}
            Check(shoved>.25f,$"it pushes the player ({shoved:F2} m)");
            Check(DevConsole.Do("Test arena hazards (Blades, Coronation, Echoes)",out _),"arena hazard test runs");
            for(int i=0;i<300 && RoyalHazard.Live.Count==0;i++)yield return null;
            Check(RoyalHazard.Live.Count>0,"and hazards appear");
            bool reset=DevConsole.Do("Reset encounter",out var why);
            Check(reset && king.Phase=="Throne" && king.Stage==1 && !king.Unbound && !w.plan.awake && !king.Sealed && RoyalHazard.Live.Count(h=>h)==0 && king.Life.CurrentHealth==full,
                $"reset encounter: on the throne, whole, Phase I, hall open ({why} {king.Phase} {king.Stage})");
            Check(!w.Boss.shown,"the banner goes away with the reset");
            // He wakes again for whoever is inside.
            Face(8);
            for(int i=0;i<900 && (king.Phase=="Throne" || king.Phase=="Rise");i++)yield return null;
            Check(king.Phase!="Throne" && w.plan.awake && king.Sealed,"the fight starts again after a reset");
            Check(DevConsole.Do("Trigger Phase II",out _),"Phase II can be triggered");
            for(int i=0;i<900 && (king.Stage<2 || king.Awakening);i++)yield return null;
            Check(king.Stage==2 && king.Unbound && !king.Awakening,"and the awakening runs to the end");
            // Nobody left inside: a Passage Stone takes the last player out, and the King sits down again.
            king.Puppet=false;
            p.GetComponent<Inventory>().AddItem(Resources.Load<ItemDefinition>("Loadout/PassageStone").Create());
            int resets=king.Resets;
            MoveK(king.Doorway(0,3));
            for(int i=0;i<420 && king.Resets==resets;i++)yield return null;
            Check(king.Resets==resets+1 && king.Phase=="Throne" && !w.plan.awake && king.Stage==1 && king.Life.CurrentHealth==full,$"with nobody left inside, the King returns to his throne after {king.emptyHallReset} s");
            king.Puppet=true;
            MoveK(king.Doorway(0,-5));
            for(int i=0;i<900 && (king.Phase=="Throne" || king.Phase=="Rise");i++)yield return null;
            DevConsole.Do("Trigger Phase II",out _);
            for(int i=0;i<900 && (king.Stage<2 || king.Awakening);i++)yield return null;
            Check(king.Stage==2 && king.Sealed,"and can be fought again");
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
        }

        // ---- 100 Boss death and rewards.
        {
            // An earlier stand-still check may have killed the test player: bring them properly back first.
            if(life.IsDead || fight.Phase==CombatPhase.Disabled){life.Revive(1);yield return null;}
            Fresh();life.Invulnerable=true;
            king.Puppet=true;
            Face(6);
            king.Unleash("Blades");
            for(int i=0;i<300 && RoyalHazard.Live.Count==0;i++)yield return null;
            int hazardsBefore=RoyalHazard.Live.Count;
            Check(king.Sealed && hazardsBefore>0,"hazards and the seal are up before the last blow");
            {var v=w.Boss;Check(v.shown && v.stage==2,"the banner marks Phase II");}
            LootItem[] Royal()=>Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l.definition && l.definition.id.StartsWith("kista.")).ToArray();
            int lootBefore=Royal().Length;
            king.Life.TakeDamage(99999);
            yield return null;yield return null;
            Check(king.Life.IsDead && w.plan.defeated && !w.plan.awake && king.Attack==null,"the encounter ends with him");
            Check(!w.Boss.shown,"the banner goes with him");
            Check(RoyalHazard.Live.Count(h=>h)==0,"remaining hazards are cleared ("+hazardsBefore+" before)");
            Check(!king.Sealed && king.Veils==0,"the doorways open");
            Check(king.RewardsDropped==0 && !king.LightOut,"rewards wait for the fall");
            for(int i=0;i<40;i++)yield return null;
            {var k=hall.InverseTransformPoint(king.transform.position);Shot("Fall",hall,k+new Vector3(4,3,-5),k+Vector3.up);}
            for(int i=0;i<900 && !king.Fallen;i++)yield return null;
            for(int i=0;i<30;i++)yield return null;
            var got=Royal().Select(l=>l.definition.id).OrderBy(s=>s).ToList();
            Debug.Log($"III fall rewards {king.RewardsDropped} shard {king.ShardDropped} royal {string.Join(",",got)} light out {king.LightOut} azure {w.RoyalLight:F2}");
            Check(king.LightOut && !king.Unbound,"the light in his armour goes out");
            Check(got.Count-lootBefore==3 && got.Count(s=>s=="kista.Diadem")==1 && got.Count(s=>s=="kista.Heart")==1 && got.Count(s=>s=="kista.Seal")==1,"crown fragment, relic and royal seal drop once each");
            Check(king.RewardsDropped==3+(king.ShardDropped?1:0)+(king.SetDropped?1:0),"a Skill Shard and a Sovereign set piece are the only extra rewards");
            Check(w.RoyalLight<1,"the azure braziers go out");
            king.Life.TakeDamage(99999);
            for(int i=0;i<60;i++)yield return null;
            Check(Royal().Length==got.Count && king.RewardsDropped==3+(king.ShardDropped?1:0)+(king.SetDropped?1:0),"rewards are not duplicated");
            // Carving what is left of him.
            life.Invulnerable=false;
            Check(fight.CanInteract,"the player is free to act after the fight ("+fight.Phase+")");
            var remains=king.GetComponent<Carvable>();
            Check(remains && remains.CanCarve,"his remains can be carved");
            // As a player would: step round him until there is a clear place to kneel.
            bool began=false;int side=0;
            for(;side<8 && !began;side++)
            {
                MoveK(king.transform.position+Quaternion.Euler(0,side*45,0)*king.transform.forward*1.5f);
                for(int i=0;i<5;i++)yield return null;
                began=remains.Begin(p.GetComponent<PlayerAttack>());
            }
            Debug.Log("III fall carve side "+side);
            for(int i=0;i<1200 && remains.CanCarve;i++)yield return null;
            for(int i=0;i<5;i++)yield return null;
            var after=Royal().Select(l=>l.definition.id).ToList();
            Debug.Log($"III fall carve reach {p.GetComponent<PlayerAttack>().attackRange} dist {Vector3.Distance(king.transform.position,p.transform.position):F2} interact {fight.CanInteract} phase {fight.Phase} dead {life.IsDead}");
            Debug.Log($"III fall carve began {began} royal {string.Join(",",after.OrderBy(s=>s))}");
            Check(began && !remains.CanCarve && after.Count(s=>s=="kista.Plate")==1 && after.Count(s=>s=="kista.Blade")==1,"carving gives the armour and blade fragments, once");
            Check(king && !remains.Begin(p.GetComponent<PlayerAttack>()),"he cannot be carved twice, and his body stays");
            foreach(var l in Royal())Check(l.definition.worldPrefab && l.GetComponentInChildren<MeshFilter>() && l.GetComponentInChildren<MeshFilter>().sharedMesh,"reward "+l.definition.displayName+" has a model");
            {var k=hall.InverseTransformPoint(king.transform.position);Shot("Rewards",hall,k+new Vector3(3,3.5f,-4),k+Vector3.up*.4f);}
            // And the way out is open.
            MoveK(king.Doorway(0,2.5f));
            for(int i=0;i<5;i++)yield return null;
            Check(!king.Inside(p.transform.position,0),"the party can leave");
        }
    }
}
