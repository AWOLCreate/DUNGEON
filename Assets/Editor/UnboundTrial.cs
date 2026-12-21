using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// The Last Sovereign, Phase II: the Unbound King's attacks and the director, in the real throne hall.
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
        if(SessionState.GetInt("Kista.Finish",0)==1){SessionState.EraseInt("Kista.Finish");var fin=SovereignFinishRun(w,hall);while(fin.MoveNext())yield return fin.Current;yield break;}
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
                if(Mathf.Abs(local.x)>14 || local.z<-24 || local.z>14)continue;
                if(NavMesh.SamplePosition(at,out var g,1,NavMesh.AllAreas) && Flat(g.position,king.transform.position)>3)return g.position;
            }
            return from;
        }
        IEnumerator Settle()
        {
            for(int i=0;i<600 && (king.Awakening || fight.Phase==CombatPhase.Stagger || fight.Phase==CombatPhase.Hit || king.Phase!="Idle" || RoyalHazard.Count>0);i++)yield return null;
            for(int i=0;i<3;i++)yield return null;
            if(fight.Guarding)fight.Guard(false);
            king.posture.Clear();Fresh();
            if(king.Puppet && king.Phase=="Idle" && NavMesh.SamplePosition(hall.TransformPoint(0,0,4),out var mid,2,NavMesh.AllAreas))
            {king.transform.SetPositionAndRotation(mid.position,Quaternion.LookRotation(-hall.forward));yield return null;}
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

        void Watch()=>p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up));
        // Runs an action to its end, and whatever it left in the hall.
        IEnumerator Out(System.Action each=null){for(int i=0;i<1500 && (king.Act!=null || RoyalHazard.Count>0);i++){Watch();each?.Invoke();yield return null;}}

        // ---- 7 Falling Kingdom: two short leaps and a high one, each marked, none following once he has left the floor.
        foreach(bool answer in new[]{true,false})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(9);yield return null;
            int hp=life.CurrentHealth;king.Command("Fall");
            var marks=new List<(Vector3 at,float from,float hit,string id)>();LandingMark seen=null;bool followed=false;float high=0,open=0;bool jumpedClear=false;
            var run=Out(()=>{
                if(king.Telegraph && king.Telegraph!=seen || king.Telegraph && king.Telegraph.Remaining>0 && marks.Count>0 && marks[^1].hit>0){seen=king.Telegraph;marks.Add((king.Landing,Time.time,0,king.Attack.id));jumpedClear=false;}
                if(marks.Count>0)
                {
                    var m=marks[^1];
                    if(m.hit==0 && king.Active)marks[^1]=(m.at,m.from,Time.time,m.id);
                    if(m.hit==0)followed|=(king.Landing-m.at).sqrMagnitude>.001f;
                    if(answer && m.hit==0 && !jumpedClear && Time.time>m.from+.25f){jumpedClear=true;MoveK(Away(m.at,m.id=="FallLast"?9:6.6f));}
                }
                high=Mathf.Max(high,king.transform.position.y-hall.position.y);if(king.Opening)open+=Time.deltaTime;});
            while(run.MoveNext())yield return run.Current;
            Debug.Log($"III unbound falls answered {answer}: {string.Join(" ",marks.Select(m=>$"{m.id} warned {m.hit-m.from:F2}s"))} high {high:F1} opening {open:F2}s hp {hp}->{life.CurrentHealth}");
            Check(marks.Count==3 && marks[2].id=="FallLast" && marks.All(m=>m.hit-m.from>=.55f),"three leaps, each marked at least 0.55 s before it lands");
            Check(!followed,"a committed leap does not follow the player");
            Check(open>=2,"the last landing leaves at least 2 s");
            if(answer)Check(life.CurrentHealth==hp,"running clear of each mark takes no damage");
            else Check(life.CurrentHealth<hp,"standing under them hurts");
        }

        // ---- 8 Azure Judgment: one, two or three crescents off the blade; the first and last can be guarded, the low one jumped.
        foreach(string act in new[]{"Azure","AzureThree"})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(8);yield return null;
            int hp=life.CurrentHealth,last=hp;king.Command(act);
            var seen=new Dictionary<string,(Vector3 start,float y,bool moved)>();var hurt=new List<int>();
            var run=Out(()=>{
                foreach(var c in RoyalHazard.Live.OfType<AzureCrescent>())
                {
                    string id=c.GetInstanceID()+(king.Attack!=null?king.Attack.id:"");
                    if(king.Attack==null || king.Age<king.Attack.startup)continue;id=king.Attack.id;
                    if(!seen.ContainsKey(id) && Flat(c.transform.position,king.transform.position)<4)seen[id]=(c.transform.position,c.transform.position.y-king.transform.position.y,false);
                    foreach(var k in seen.Keys.ToList())if(Flat(c.transform.position,seen[k].start)>2)seen[k]=(seen[k].start,seen[k].y,true);
                }
                if(life.CurrentHealth<last){hurt.Add(last-life.CurrentHealth);last=life.CurrentHealth;}});
            while(run.MoveNext())yield return run.Current;
            Debug.Log($"III unbound {act} {string.Join(", ",seen.Select(k=>$"{k.Key} y={k.Value.y:F2} moved={k.Value.moved}"))} hits {string.Join(",",hurt)}");
            Check(seen.Count==(act=="Azure"?1:3) && seen.Values.All(v=>v.moved && Flat(v.start,p.transform.position)>4),act+": each crescent leaves him and travels");
            Check(hurt.Count==seen.Count && hurt.All(h=>h<=20),act+": each strikes once");
        }
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(8);yield return null;int hp=life.CurrentHealth,dodges=0;bool ok=true;king.Command("AzureThree");var answered=new HashSet<int>();
            var run=Out(()=>{foreach(var c in RoyalHazard.Live.OfType<AzureCrescent>().ToList()){int key=king.Beat;if(!answered.Contains(key) && Flat(c.transform.position,p.transform.position)<2.4f){answered.Add(key);ok&=fight.Dodge(new Vector2(dodges%2==0?1:-1,0));dodges++;}}});
            while(run.MoveNext())yield return run.Current;
            Debug.Log($"III unbound crescent dodges {dodges} {ok} hp {hp}->{life.CurrentHealth}");
            Check(dodges==3 && ok && life.CurrentHealth==hp,"dodging carries the player through every crescent");
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(8);yield return null;hp=life.CurrentHealth;king.Command("WaveLow");
            // Off the floor by the height of the player's own jump as the low one passes.
            bool up=false;
            for(int i=0;i<400 && (king.Attack!=null && king.Attack.id=="WaveLow" || RoyalHazard.Live.OfType<AzureCrescent>().Any(c=>c.transform.position.y-king.transform.position.y<.8f));i++)
            {
                var c=RoyalHazard.Live.OfType<AzureCrescent>().FirstOrDefault();
                if(c && Flat(c.transform.position,p.transform.position)<2.6f && Vector3.Dot(p.transform.position-c.transform.position,c.transform.forward)>-1.2f){up=true;var at=p.transform.position;at.y=king.transform.position.y+.95f;MoveK(at-Vector3.up*.18f);}
                yield return null;
            }
            Debug.Log($"III unbound low crescent jumped {up} hp {hp}->{life.CurrentHealth}");
            Check(up && life.CurrentHealth==hp,"the low crescent passes under a jump");
        }

        // ---- 9 Blades of the Fallen.
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(6);yield return null;int hp=life.CurrentHealth;king.Command("Blades");
            for(int i=0;i<300 && !RoyalHazard.Live.Any(h=>h is FallenBlade);i++)yield return null;
            float born=Time.time,first=0;
            var blades=RoyalHazard.Live.OfType<FallenBlade>().ToList();
            float gap=float.MaxValue;
            for(int a=0;a<blades.Count;a++)for(int b=a+1;b<blades.Count;b++)gap=Mathf.Min(gap,Flat(blades[a].transform.position,blades[b].transform.position));
            bool under=blades.Any(b=>Flat(b.transform.position,p.transform.position)<.6f);
            for(int i=0;i<15;i++)yield return null;
            {var k=hall.InverseTransformPoint(p.transform.position);Shot("P2Blades",hall,k+new Vector3(5,4,-6),k+Vector3.up);}
            Check(blades.Count==3 && under && gap>S("Blades").reach*2+.6f,"three marks for a lone player, one of them under him, with a way between ("+gap.ToString("F1")+" m apart)");
            var safe=p.transform.position;
            for(float r=2f;r<9 && safe==p.transform.position;r+=.5f)for(int k=0;k<24;k++)
            {
                var at=p.transform.position+Quaternion.Euler(0,k*15,0)*Vector3.forward*r;
                if(NavMesh.SamplePosition(at,out var g,.8f,NavMesh.AllAreas) && blades.All(b=>Flat(b.transform.position,g.position)>S("Blades").reach+.7f)){safe=g.position;break;}
            }
            MoveK(safe);
            for(int i=0;i<600 && blades.Any(b=>!b.Landed);i++){if(first==0 && blades.Any(b=>b.Landed))first=Time.time;yield return null;}
            Debug.Log($"III unbound blades warned {first-born:F2}s hp {hp}->{life.CurrentHealth} step {Flat(safe,blades[0].transform.position):F1}");
            Check(first-born>=1.1f,"at least 1.1 s of warning");
            Check(life.CurrentHealth==hp,"open floor between the marks is safe");
            var run=Out();while(run.MoveNext())yield return run.Current;
            Check(!blades.Any(b=>b.gameObject.activeSelf),"the planted blades go away");
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(6);yield return null;hp=life.CurrentHealth;king.Command("Blades");
            run=Out();while(run.MoveNext())yield return run.Current;
            Check(hp-life.CurrentHealth>=S("Blades").damage,"standing on a mark is punished");
        }

        // ---- 10 Phantom Procession: a cut, an empty pass, and a held thrust.
        foreach(string how in new[]{"open","parry","aside"})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(6);yield return null;
            int hp=life.CurrentHealth,last=hp,made=king.Afterimages,checks=king.Checks;float from=Flat(king.transform.position,p.transform.position),near=from,open=0,cut=0,thrust=0;bool feintHurt=false,touch=false,stepped=false;string raised="";
            king.Command("Procession");
            var run=Out(()=>{
                near=Mathf.Min(near,Flat(king.transform.position,p.transform.position));
                if(king.Active && king.Attack!=null){if(king.Attack.id=="Procession" && cut==0)cut=Time.time;if(king.Attack.id=="Thrust" && thrust==0)thrust=Time.time;}
                if(life.CurrentHealth<last){feintHurt|=king.Now!=null && king.Now.motion==RoyalMotion.Feint;last=life.CurrentHealth;}
                foreach(var g in Object.FindObjectsByType<RoyalShade>(FindObjectsSortMode.None))touch|=g.GetComponentInChildren<Collider>() || g.GetComponentInChildren<Health>();
                if(how=="parry" && king.Attack!=null && raised!=king.Attack.id && king.Age>=king.Attack.startup-(king.Attack.id=="Thrust"?.05f:0)){if(fight.Guarding)fight.Guard(false);fight.Guard(true);raised=king.Attack.id;}
                else if(how=="parry" && fight.Guarding && (king.Attack==null || king.Age>king.Attack.startup+king.Attack.active))fight.Guard(false);
                if(how=="aside" && !stepped && king.Attack!=null && king.Attack.id=="Thrust" && king.Age>king.Attack.startup-.18f){stepped=true;MoveK(p.transform.position+king.transform.right*2.6f);}
                if(king.Opening)open+=Time.deltaTime;});
            while(run.MoveNext())yield return run.Current;
            Debug.Log($"III unbound procession {how} gap {from:F1}->{near:F1} cut to thrust {thrust-cut:F2}s hp {hp}->{life.CurrentHealth} checks {king.Checks-checks} afterimages {king.Afterimages-made} opening {open:F2}s nearest {king.Nearest:F2}");
            Check(king.Afterimages-made>=4 && !touch && !feintHurt,"he leaves shapes behind that hurt nobody, and the empty pass is harmless ("+how+")");
            if(how=="open")Check(life.CurrentHealth<hp && near<from-1.5f,"the true blows land");
            if(how=="parry")Check(king.Checks-checks==2,"cut and thrust can both be parried");
            if(how=="aside")Check(open>=1.2f,"a missed thrust leaves him open at least 1.2 s");
        }

        // ---- 11 The Final Coronation: three rings, each broken somewhere; walk to each break.
        foreach(bool answer in new[]{true,false})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(5);yield return null;
            int hp=life.CurrentHealth;var centre=king.transform.position;king.Command("Coronation");
            for(int i=0;i<600 && !RoyalHazard.Live.Any(h=>h is CoronationRing);i++)yield return null;
            var rings=RoyalHazard.Live.OfType<CoronationRing>().ToList();
            Check(rings.Count==3 && rings.All(r=>r.GapWidth>=20),"three rings, each with a break");
            float walked=0,most=0,open=0;var gone=new List<float>();
            var run=Out(()=>{
                if(king.Opening)open+=Time.deltaTime;
                while(gone.Count<3 && rings.Count(r=>r.Released)>gone.Count)gone.Add(Time.time);
                if(!answer)return;
                float d=Flat(p.transform.position,centre);
                var next=rings.FirstOrDefault(r=>r.gameObject.activeSelf && (!r.Released || r.Radius<d+.6f));
                if(!next)return;
                var way=Vector3.ProjectOnPlane(p.transform.position-centre,Vector3.up);
                float off=Mathf.DeltaAngle(Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg,next.GapAt);
                if(Mathf.Abs(off)<4){most=Mathf.Max(most,walked);walked=0;return;}
                // At his own walking pace, along the circle he stands on.
                float step=Mathf.Min(Mathf.Abs(off),4*Time.deltaTime/d*Mathf.Rad2Deg)*Mathf.Sign(off);walked+=Mathf.Abs(step)*Mathf.Deg2Rad*d;
                MoveK(centre+Quaternion.Euler(0,step,0)*way-Vector3.up*.18f+Vector3.up*(centre.y-p.transform.position.y>.5f?.2f:0));});
            while(run.MoveNext())yield return run.Current;
            Debug.Log($"III unbound coronation answered {answer} rings at {string.Join("/",gone.Select(g=>(g-gone[0]).ToString("F2")))} longest walk {most:F1} m opening {open:F2}s hp {hp}->{life.CurrentHealth}");
            if(answer){Check(life.CurrentHealth==hp,"walking to each break in turn takes no damage");Check(open>=1.8f,"he gutters for at least 1.8 s after it");}
            else Check(life.CurrentHealth<hp,"standing still in the rings hurts");
        }

        // ---- 12 Echoes of Kista.
        foreach(bool answer in new[]{true,false})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(6);yield return null;int hp=life.CurrentHealth;king.Command("Echo");
            for(int i=0;i<300 && !RoyalHazard.Live.Any(h=>h is KnightEcho);i++)yield return null;
            float born=Time.time,charge=0;var knights=RoyalHazard.Live.OfType<KnightEcho>().ToList();
            for(int i=0;i<18;i++)yield return null;
            if(answer){var k=hall.InverseTransformPoint(p.transform.position);Shot("P2Echoes",hall,k+new Vector3(5,5,-7),k+Vector3.up);}
            Check(knights.Count==2 && knights.All(e=>!e.GetComponentInChildren<Health>() && !e.GetComponentInChildren<Collider>()),"two knights of light, hazards and not creatures");
            Check(Vector3.Dot(knights[0].Heading,knights[1].Heading)<-.3f,"from opposite sides");
            float InLane(KnightEcho e,Vector3 at)=>Mathf.Abs(Vector3.Cross(e.Heading,Vector3.ProjectOnPlane(at-e.transform.position,Vector3.up)).y);
            if(answer)
            {
                var safe=p.transform.position;
                for(float r=1.5f;r<7 && safe==p.transform.position;r+=.5f)for(int k=0;k<24;k++)
                {var at=p.transform.position+Quaternion.Euler(0,k*15,0)*Vector3.forward*r;if(NavMesh.SamplePosition(at,out var g,.5f,NavMesh.AllAreas) && knights.All(e=>InLane(e,g.position)>S("Echo").radius+.6f)){safe=g.position;break;}}
                Debug.Log($"III unbound echoes step aside {Flat(safe,p.transform.position):F1} m");
                Check(Flat(safe,p.transform.position) is >0 and <4.5f,"open floor is a short walk away");
                MoveK(safe);
            }
            var run=Out(()=>{if(charge==0 && knights.Any(e=>e.Charging))charge=Time.time;});while(run.MoveNext())yield return run.Current;
            Debug.Log($"III unbound echoes answered {answer} warned {charge-born:F2}s hp {hp}->{life.CurrentHealth}");
            Check(charge-born>=1.15f,"the charge is announced for at least 1.15 s");
            if(answer)Check(life.CurrentHealth==hp,"out of the lanes is safe");else Check(hp-life.CurrentHealth==S("Echo").damage,"standing in them is punished once");
        }

        // ---- 13 Shattered Throne.
        foreach(bool answer in new[]{true,false})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(6);yield return null;int hp=life.CurrentHealth;king.Command("Shatter");
            for(int i=0;i<300 && !RoyalHazard.Live.Any(h=>h is ThroneEruption);i++)yield return null;
            float born=Time.time;var marks=RoyalHazard.Live.OfType<ThroneEruption>().ToList();
            float r=S("Shatter").reach;bool on=marks.Any(m=>{var l=m.transform.InverseTransformPoint(p.transform.position);return Mathf.Abs(l.x)<r && Mathf.Abs(l.z)<r;});
            float apart=99;foreach(var a in marks)foreach(var b in marks)if(a!=b){var l=a.transform.InverseTransformPoint(b.transform.position);apart=Mathf.Min(apart,Mathf.Max(Mathf.Abs(l.x),Mathf.Abs(l.z))-2*r);}
            for(int i=0;i<20;i++)yield return null;
            if(answer){var k=hall.InverseTransformPoint(p.transform.position);Shot("P2Shatter",hall,k+new Vector3(5,6,-7),k);}
            Check(marks.Count>=5 && on && apart>.9f,$"{marks.Count} marked panels, one underfoot, with floor between every two ({apart:F1} m)");
            if(answer)
            {
                var safe=p.transform.position;
                for(float d=.5f;d<6 && safe==p.transform.position;d+=.25f)for(int k=0;k<24;k++)
                {var at=p.transform.position+Quaternion.Euler(0,k*15,0)*Vector3.forward*d;if(NavMesh.SamplePosition(at,out var g,.3f,NavMesh.AllAreas) && marks.All(m=>{var l=m.transform.InverseTransformPoint(g.position);return Mathf.Max(Mathf.Abs(l.x),Mathf.Abs(l.z))>r+.35f;})){safe=g.position;break;}}
                Check(Flat(safe,p.transform.position) is >0 and <3,"safe stone is a step or two away");MoveK(safe);
            }
            var times=new List<float>();
            var run=Out(()=>{while(times.Count<marks.Count(m=>m.Erupted) && times.Count<marks.Count)times.Add(Time.time-born);});while(run.MoveNext())yield return run.Current;
            Debug.Log($"III unbound shatter answered {answer} marks {marks.Count} at {string.Join("/",times.Select(t=>t.ToString("F2")))} hp {hp}->{life.CurrentHealth}");
            Check(times.Count==marks.Count && times[0]>=1 && times[^1]-times[0]>.5f,"they break in turn, a second or more after they are marked");
            if(answer)Check(life.CurrentHealth==hp,"unmarked stone is safe");else Check(life.CurrentHealth<hp,"marked stone is not");
            Check(!Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None).Any(o=>KistaWorld.Live.InHall(o.transform.position,-1)) && marks.All(m=>!m.gameObject.activeSelf && m.GetComponentsInChildren<Collider>(true).Length==0),"nothing is left that blocks the floor");
        }
        Debug.Log($"III unbound hazards built {RoyalHazard.Built}");

        // ---- The director, live: he chooses for himself for a while, first above a quarter of his health and then below it.
        king.Life.ConfigureState(king.Life.BaseMaxHealth,Mathf.FloorToInt(king.Life.BaseMaxHealth*.45f),false);
        {var s=Settle();while(s.MoveNext())yield return s.Current;}
        king.Puppet=false;life.Invulnerable=true;Face(7);
        var picks=new List<(string id,bool low)>();int peakHazards=0;float idleSince=Time.time;var rests=new List<float>();string current=null;
        float lowKing=99,lowMe=99;bool strayed=false,clashing=false;float until=Time.time+75;bool low=false;
        while(Time.time<until && picks.Count<26)
        {
            if(!low && picks.Count>=13){low=true;king.Life.ConfigureState(king.Life.BaseMaxHealth,Mathf.FloorToInt(king.Life.BaseMaxHealth*.2f),false);}
            if(king.Act!=null && current==null)
            {
                current=king.Act.id;picks.Add((current,low));rests.Add(Time.time-idleSince);
                clashing|=king.Act.major && RoyalHazard.Dangerous;
            }
            if(king.Act==null && current!=null){current=null;idleSince=Time.time;}
            peakHazards=Mathf.Max(peakHazards,RoyalHazard.Live.Count(h=>h.Occupies));
            lowKing=Mathf.Min(lowKing,hall.InverseTransformPoint(king.transform.position).y);lowMe=Mathf.Min(lowMe,hall.InverseTransformPoint(p.transform.position).y);
            strayed|=!KistaWorld.Live.InHall(king.transform.position,0) || !KistaWorld.Live.InHall(p.transform.position,0);
            if(Random.value<.006f)MoveK(Away(king.transform.position,Random.Range(3f,12f)));
            yield return null;
        }
        life.Invulnerable=false;
        var chosen=picks.Select(x=>x.id).ToList();
        Debug.Log($"III unbound director {string.Join(" ",chosen)} hazards peak {peakHazards} rests {string.Join(",",rests.Skip(1).Select(r=>r.ToString("F2")))}");
        var second=king.Book.actions.Where(a=>a.phase==2).Select(a=>a.id).ToList();
        Check(chosen.Distinct().Count()>=6,"he uses many of his attacks ("+chosen.Distinct().Count()+")");
        bool repeats=false;for(int i=1;i<chosen.Count;i++)repeats|=chosen[i]==chosen[i-1];
        Check(!repeats,"no attack straight after itself");
        Check(!clashing,"he starts nothing that fills the hall while something else still does");
        Check(picks.Where(x=>x.id=="Coronation").All(x=>x.low),"the Final Coronation waits for his last quarter");
        Check(!chosen.Contains("Descent") && !chosen.Contains("Reprisal"),"the Descent and the Reprisal belong to Phase I");
        Check(chosen.Count(second.Contains)*5>=chosen.Count*2,$"{chosen.Count(second.Contains)} of {chosen.Count} chosen attacks are new to Phase II");
        Check(rests.Skip(1).All(r=>r>=.25f),"he recovers between attacks");
        Check(lowKing>-.3f && lowMe>-.3f && !strayed,$"nobody sinks or leaves the hall (King {lowKing:F2} m, player {lowMe:F2} m)");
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
            Check(DevConsole.Do("Ability: Azure",out _),"an ability is accepted by name");
            yield return null;
            Check(king.Act!=null && king.Act.id=="Azure","and he performs it");
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(5);
            for(int i=0;i<5;i++)yield return null;
            var shovedFrom=p.transform.position;
            Check(DevConsole.Do("Test knockback on me",out _),"knockback test runs");
            float shoved=0;
            for(int i=0;i<25;i++){shoved=Mathf.Max(shoved,Flat(p.transform.position,shovedFrom));yield return null;}
            Check(shoved>.25f,$"it pushes the player ({shoved:F2} m)");
            Check(DevConsole.Do("Test arena hazards (Blades, Coronation, Echoes)",out _),"arena hazard test runs");
            for(int i=0;i<600 && RoyalHazard.Live.Count==0;i++)yield return null;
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
            for(int i=0;i<600 && RoyalHazard.Live.Count==0;i++)yield return null;
            int hazardsBefore=RoyalHazard.Live.Count;
            Check(king.Sealed && hazardsBefore>0,"hazards and the seal are up before the last blow");
            {var v=w.Boss;Check(v.shown && v.stage==2,"the banner marks Phase II");}
            LootItem[] Royal()=>Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l.definition && l.definition.id.StartsWith("kista.")).ToArray();
            int lootBefore=Royal().Length;
            using(KillCredit.By(p.transform))king.Life.TakeDamage(99999);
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
