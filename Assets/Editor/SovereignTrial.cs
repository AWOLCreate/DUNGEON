using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// The Last Sovereign, Phase I: the sealed hall, his six attacks, posture, armour, weak points and the awakening, run in the
// real throne hall against the real player.
//   Unity -batchmode -executeMethod PhaseIIITest.Sovereign
public static partial class PhaseIIITest
{
    public static void Sovereign()
    {
        SessionState.SetInt("Kista.Seed",212);
        SessionState.SetInt("Kista.Force",2);
        Begin("sovereign","Assets/Scenes/CampScene.unity");
    }
    static IEnumerator SovereignRun(KistaWorld w,Transform hall)
    {
        var king=w.King;
        var life=p.GetComponent<Health>();
        var fight=p.GetComponent<CombatController>();
        void Fresh()=>life.ConfigureState(life.BaseMaxHealth,life.BaseMaxHealth,false);
        float Flat(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        // Place the player a set distance in front of the Sovereign, on the hall floor, facing him.
        void Face(float distance,float side=0)
        {
            var f=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;
            var r=Vector3.Cross(Vector3.up,f);
            var at=king.transform.position+f*distance+r*side;
            if(UnityEngine.AI.NavMesh.SamplePosition(at,out var g,2,UnityEngine.AI.NavMesh.AllAreas))at=g.position;
            MoveK(at);
            p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-at,Vector3.up));
        }
        bool centred=false;
        IEnumerator Settle()
        {
            for(int i=0;i<900 && (king.Phase!="Idle" || RoyalHazard.Count>0 || fight.Phase==CombatPhase.Stagger || fight.Phase==CombatPhase.Hit);i++)yield return null;
            for(int i=0;i<3;i++)yield return null;
            if(fight.Guarding)fight.Guard(false);
            king.posture.Clear();
            Fresh();
            // Every trial starts from the middle of the floor: a wall behind the player is its own trial.
            if(centred && king.Puppet && king.Phase=="Idle" && NavMesh.SamplePosition(hall.TransformPoint(0,0,4),out var mid,2,NavMesh.AllAreas))
            {king.transform.SetPositionAndRotation(mid.position,Quaternion.LookRotation(-hall.forward));yield return null;}
        }
        void Watch()=>p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up));
        // Runs whatever he is doing to its end, calling 'each' every frame.
        IEnumerator Out(System.Action each=null){for(int i=0;i<900 && king.Act!=null;i++){Watch();each?.Invoke();yield return null;}}
        // ---- The sealed hall: walking in is the challenge, the doorways bar, and only a Passage Stone lets one out.
        Debug.Log($"III seal start phase {king.Phase} doors {king.Doorways} inside {king.Inside(p.transform.position,king.sealMargin)}");
        if(king.Phase=="Throne")
        {
            MoveK(king.Doorway(0,3));
            for(int i=0;i<6;i++)yield return null;
            Check(king.Phase=="Throne" && !king.Sealed && king.Veils==0,"outside the hall nothing is sealed");
            Check(!w.Boss.shown,"no boss banner before the hall is entered");
            MoveK(king.Doorway(0,-4));
            for(int i=0;i<40 && king.Phase=="Throne";i++)yield return null;
            Check(king.Phase!="Throne","walking in wakes the King without a prompt");
        }
        for(int i=0;i<600 && king.Phase=="Rise";i++)yield return null;
        Check(king.Phase!="Throne" && king.Phase!="Rise","Sovereign awake for the trials");
        if(System.Environment.GetCommandLineArgs().Contains("-flow")){var g=SovereignFlow(w,hall);while(g.MoveNext())yield return g.Current;yield break;}
        if(System.Environment.GetCommandLineArgs().Contains("-guards")){var g=SovereignGuards(w,hall);while(g.MoveNext())yield return g.Current;yield break;}
        if(System.Environment.GetCommandLineArgs().Contains("-places")){var g=SovereignPlaces(w,hall);while(g.MoveNext())yield return g.Current;yield break;}
        {
            yield return null;
            var seat=p.GetComponent<Health>();
            {var v=w.Boss;Check(v.shown && v.stage==1 && v.title.Length>0 && v.health>.99f,"the banner appears with the fight: name, health, posture, phase I");}
            Check(king.Sealed && king.Doorways>0 && king.Veils==king.Doorways && king.Bound(seat),"the hall seals with whoever is inside");
            var inner=hall.InverseTransformPoint(king.Doorway(0,-6));var door=hall.InverseTransformPoint(king.Doorway(0,0));
            Shot("Seal",hall,inner+Vector3.up*2.4f,door+Vector3.up*2);
            int turned=king.Turned;
            MoveK(king.Doorway(0,2.5f));
            for(int i=0;i<4;i++)yield return null;
            Debug.Log($"III seal held turned {king.Turned-turned} inside {king.Inside(p.transform.position,.3f)} doors {king.Doorways}");
            Check(king.Turned>turned && king.Inside(p.transform.position,.3f),"nobody inside can leave");
            var pack=p.GetComponent<Inventory>();
            var stone=Resources.Load<ItemDefinition>("Loadout/PassageStone");
            Check(stone && stone.id==KistaSovereign.WritId && GearShop.Stock.Contains(stone) && pack.AddItem(stone.Create()),"the Passage Stone exists and the rack sells it");
            MoveK(king.Doorway(0,2.5f));
            for(int i=0;i<4;i++)yield return null;
            Check(king.WritsSpent==1 && !king.Bound(seat) && !king.Inside(p.transform.position,0) && !pack.items.Any(i=>i.definition==stone),"a Passage Stone lets its bearer out, once");
            MoveK(king.Doorway(0,-4));
            for(int i=0;i<4;i++)yield return null;
            Check(king.Bound(seat),"anyone may walk in, and is then held as well");
        }
        king.Puppet=true;
        MoveK(hall.TransformPoint(0,0,8));
        for(int i=0;i<3;i++)yield return null;
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");
        MonsterStrike S(string id)=>regent.attacks.First(a=>a.id==id);
        Check(Resources.Load<MonsterDefinition>("Kista/Regent").clips.Select(c=>c.name.Split('|')[^1]).Count(n=>new[]{"Descent","AdvanceCut","Thronebreaker","Reprisal","Counter"}.Contains(n))==5,
            "new animations on the Regent");


        // Down off his dais first: the stairs are no place to come down on, and he knows it.
        life.Invulnerable=true;MoveK(hall.TransformPoint(0,0,-6));
        for(int i=0;i<900 && hall.InverseTransformPoint(king.transform.position).z>4;i++)yield return null;
        life.Invulnerable=false;centred=true;
        // ---- 1 Sovereign's Descent: the mark is fixed when he leaves the floor; the point, then the wave, never both.
        foreach(string where in new[]{"Direct","Wave","Clear"})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(8.5f);yield return null;
            int hp=life.CurrentHealth;var start=p.transform.position;
            king.Command("Descent");
            Check(king.Act!=null && king.Act.id=="Descent","descent begins");
            for(int i=0;i<90 && !king.Telegraph;i++)yield return null;
            float marked=Time.time;var landing=king.Landing;
            Check(king.Telegraph && Flat(landing,start)<1.2f,"descent marks the ground where the player stood");
            var away=Vector3.ProjectOnPlane(landing-king.transform.position,Vector3.up).normalized;
            if(where!="Direct"){MoveK(landing+away*(where=="Wave"?4f:9f));if(!NavMesh.SamplePosition(p.transform.position,out _,1,NavMesh.AllAreas))MoveK(landing+Quaternion.Euler(0,90,0)*away*(where=="Wave"?4f:9f));}
            var before=p.transform.position;
            float peak=0,landed=-1,open=0;bool moved=false;
            {
                var run=Out(()=>{
                    peak=Mathf.Max(peak,king.transform.position.y-landing.y);moved|=(king.Landing-landing).sqrMagnitude>.001f;
                    if(landed<0 && king.Active)landed=Time.time;
                    if(king.Opening)open+=Time.deltaTime;});
                while(run.MoveNext())yield return run.Current;
            }
            int taken=hp-life.CurrentHealth;float pushed=Flat(p.transform.position,landing)-Flat(before,landing);
            Debug.Log($"III sovereign descent {where}: peak {peak:F2} warning {landed-marked:F2}s landing {king.LastLanding} taken {taken} pushed {pushed:F2} opening {open:F2}s root {Flat(king.transform.position,landing):F2} from the mark");
            Check(!moved,"a committed leap does not follow the player");
            if(where=="Direct")
            {
                Check(peak>3,"descent leaves the ground");
                Check(landed-marked>=.85f,"the landing mark stands at least 0.85 s");
                Check(king.LastLanding=="Direct" && taken>0 && taken<=S("Descent").damage,"direct strike hurts once, never strike plus wave");
                Check(open>=1.6f,"the buried sword leaves at least 1.6 s");
                Check(!Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(m=>m.GetType().Name.Contains("Shake")),"no camera shake component");
            }
            if(where=="Wave")
            {
                Check(king.LastLanding=="Wave" && taken>0 && taken<=S("DescentWave").damage,"the wave hurts less than the strike");
                Check(pushed>.3f,"the wave knocks the player away");
                var cap=p.GetComponent<CharacterController>();
                var c0=p.transform.position+cap.center+Vector3.up*(cap.height*.5f-cap.radius+.15f);var c1=p.transform.position+cap.center-Vector3.up*(cap.height*.5f-cap.radius-.15f);
                var inside=Physics.OverlapCapsule(c0,c1,cap.radius*.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(x=>!x.transform.IsChildOf(p.transform) && !x.GetComponentInParent<KistaSovereign>()).Select(x=>x.name).ToArray();
                Check(inside.Length==0,"knockback leaves the player outside walls "+string.Join(",",inside));
            }
            if(where=="Clear")Check(taken==0,"clear of the wave is safe");
        }
        // A perfect dodge carries through the wave.
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(8.5f);yield return null;king.Command("Descent");
            for(int i=0;i<90 && !king.Telegraph;i++)yield return null;
            var to=king.Landing;MoveK(to+Vector3.ProjectOnPlane(to-king.transform.position,Vector3.up).normalized*4.4f);
            int hp=life.CurrentHealth;bool went=false;
            var run=Out(()=>{var ring=RoyalHazard.Live.OfType<ShockRing>().FirstOrDefault();if(!went && ring && Flat(p.transform.position,ring.transform.position)-ring.Radius<.95f)went=fight.Dodge(new Vector2(0,1));});
            while(run.MoveNext())yield return run.Current;
            Debug.Log($"III sovereign wave dodge {went} hp {hp}->{life.CurrentHealth}");
            Check(went && life.CurrentHealth==hp,"a timed dodge crosses the wave");
        }

        // ---- 2 Royal Decree: a cut, a held breath, and the cut back; each parried on its own.
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(2.6f);yield return null;
            int hp=life.CurrentHealth,after=-1;float first=-1,second=-1,open=0;
            king.Command("Decree");
            var run=Out(()=>{
                if(king.Attack!=null && king.Active){if(king.Attack.id=="Reap" && first<0)first=Time.time;if(king.Attack.id=="Return" && second<0){second=Time.time;after=life.CurrentHealth;}}
                if(king.Opening)open+=Time.deltaTime;});
            while(run.MoveNext())yield return run.Current;
            Debug.Log($"III sovereign decree gap {second-first:F2}s hp {hp}->{after}->{life.CurrentHealth} opening {open:F2}s");
            Check(second-first>.85f && second-first<1.25f,"the return is held back");
            Check(hp>after && after>life.CurrentHealth,"cut and return each resolve their own damage");
            Check(open>=.95f,"the decree leaves an opening");
        }
        IEnumerator Parry(string action,string from,System.Func<string,bool> which)
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(2.6f);yield return null;
            king.Command(action);string raised="";
            for(int i=0;i<900 && king.Act!=null;i++)
            {
                Watch();
                var a=king.Attack;
                if(a!=null && which(a.id) && raised!=a.id && king.Age>=a.startup+(a.id=="Reap"?.07f:0)){if(fight.Guarding)fight.Guard(false);fight.Guard(true);raised=a.id;}
                else if(fight.Guarding && (a==null || king.Age>a.startup+a.active))fight.Guard(false);
                yield return null;
            }
        }
        {
            int hp=0,checks=king.Checks;bool wound=false;string end="";
            var run=Parry("Decree","Reap",_=>true);
            while(run.MoveNext()){if(hp==0 && king.Act!=null)hp=life.CurrentHealth;wound|=king.Playing=="Rewind";if(king.Act!=null)end=king.Attack!=null?king.Attack.id:end;yield return run.Current;}
            Debug.Log($"III sovereign decree parried checks {king.Checks-checks} rewind {wound} ended in {king.Phase} posture {king.posture.Value:F0} hp {hp}->{life.CurrentHealth}");
            Check(king.Checks-checks==2 && wound,"both cuts of the decree can be parried, and the first winds him into the second");
            Check(king.posture.Value>=80,"two perfect guards build real posture");
        }

        // ---- 4 Thronebreaker: a seam of light, then the floor breaks along it.
        foreach(bool aside in new[]{true,false})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(6);yield return null;
            int hp=life.CurrentHealth;king.Command("Thronebreaker");
            ThroneFracture seen=null;float lead=0,gap=99;
            if(!aside)fight.Guard(true);
            var run=Out(()=>{
                var f=RoyalHazard.Live.OfType<ThroneFracture>().FirstOrDefault();
                if(f && !seen){seen=f;if(aside)MoveK(f.Origin+f.Heading*3.5f+Vector3.Cross(Vector3.up,f.Heading)*(S("Thronebreaker").radius+.65f));}
                if(f && f.Seam<f.Length-.1f && f.Front>.1f)gap=Mathf.Min(gap,(f.Seam-f.Front)/king.Book.seamSpeed);});
            while(run.MoveNext())yield return run.Current;
            int taken=hp-life.CurrentHealth;
            Debug.Log($"III sovereign fracture aside {aside} length {(seen?seen.Length:0):F1} lead {gap:F2}s taken {taken}");
            Check(seen && seen.Length>6,"the fracture runs down the hall");
            if(aside)Check(taken==0,"a step off the line is safe");
            else Check(taken>=S("Thronebreaker").damage*.5f && taken<=S("Thronebreaker").damage,"inside the line it lands through a guard, once");
        }

        // ---- 3 King's Advance.
        foreach(string how in new[]{"open","guard","aside"})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(8);yield return null;
            int hp=life.CurrentHealth;float from=Flat(king.transform.position,p.transform.position),nearest=from;king.Command("Advance");
            if(how=="guard")fight.Guard(true);
            bool stepped=false,turnedAfter=false;Vector3 line=default;float open=0;
            for(int i=0;i<900 && king.Act!=null;i++)
            {
                Watch();nearest=Mathf.Min(nearest,Flat(king.transform.position,p.transform.position));
                if(king.Now!=null && king.Now.motion==RoyalMotion.Rush){if(line==default)line=king.transform.forward;}
                if(line!=default)turnedAfter|=Vector3.Angle(line,king.transform.forward)>1;
                if(how=="aside" && !stepped && king.Attack!=null && king.Attack.id=="Advance"){stepped=true;MoveK(king.transform.position+king.transform.forward*2.2f+king.transform.right*-3.4f);}
                if(king.Opening)open+=Time.deltaTime;
                yield return null;
            }
            int taken=hp-life.CurrentHealth;
            Debug.Log($"III sovereign advance {how} closed {from:F2}->{nearest:F2} sparks {king.Sparks} taken {taken} opening {open:F2}s");
            Check(from-nearest>3.5f && king.Sparks>=8 && !turnedAfter,"the advance drags sparks and closes in one straight line ("+how+")");
            if(how=="open")Check(taken>0,"the advancing cut lands on an open player");
            if(how=="guard")Check(taken<S("Advance").damage,"the advancing cut can be guarded");
            if(how=="aside")Check(taken==0 && open>1,"a sidestep leaves him past the player and open");
        }

        // ---- 5 Royal Reprisal: the first true cut to his front, and nothing else.
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(2.8f);yield return null;
            king.Command("Reprisal");
            for(int i=0;i<90 && !king.InStance;i++)yield return null;
            Check(king.InStance && king.Attack==null,"the guard is raised and held");
            var chest=king.transform.position+Vector3.up*2;int counters=king.Counters;
            king.Life.ReceiveHit(new CombatImpact(p.transform,chest,"dungeon.Arrow","Arrow",4,0,0));
            Check(king.Counters==counters && king.InStance,"an arrow does not provoke it");
            var place=p.transform.position;MoveK(king.transform.position-king.transform.forward*2.4f);
            king.Life.ReceiveHit(new CombatImpact(p.transform,chest,"Test","Sword",4,0,0));
            Check(king.Counters==counters && king.InStance,"nor a blow from behind");
            MoveK(place);Watch();
            int full=king.Life.CurrentHealth;
            king.Life.ReceiveHit(new CombatImpact(p.transform,chest,"Test","Sword",20,0,0));
            Check(king.Counters==counters+1 && king.Attack!=null && king.Attack.id=="Counter","a cut to his guard is answered");
            Check(full-king.Life.CurrentHealth<=6,"and the guard takes most of it");
            float asked=Time.time,came=-1;int hp=life.CurrentHealth;
            king.Life.ReceiveHit(new CombatImpact(p.transform,chest,"Test","Sword",1,0,0));
            Check(king.Counters==counters+1,"a second touch of the same flurry does not answer twice");
            var run=Out(()=>{if(came<0 && king.Active)came=Time.time;});while(run.MoveNext())yield return run.Current;
            Debug.Log($"III sovereign counter after {came-asked:F2}s taken {hp-life.CurrentHealth}");
            Check(came-asked>=.95f && S("Counter").blockable,"the answer is held back long enough to be read, and can be guarded");
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(2.8f);king.Command("Reprisal");
            var idle=Out();while(idle.MoveNext())yield return idle.Current;
            Check(king.Counters==counters+1 && !king.InStance,"left alone, the guard comes down by itself");
        }

        // ---- 6 Crownfall Combination: cut, cut, hold, crash.
        foreach(bool guard in new[]{false,true})
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            Face(2.6f);yield return null;
            var times=new System.Collections.Generic.Dictionary<string,float>();var lost=new System.Collections.Generic.Dictionary<string,int>();float open=0;int last=life.CurrentHealth;float glowed=0;
            king.Command("Crownfall");if(guard)fight.Guard(true);
            var run=Out(()=>{
                if(guard && !fight.Guarding)fight.Guard(true);
                if(king.Attack!=null){if(king.Active && !times.ContainsKey(king.Attack.id))times[king.Attack.id]=Time.time;if(life.CurrentHealth<last){lost[king.Attack.id]=last-life.CurrentHealth;last=life.CurrentHealth;}
                    if(king.Attack.id=="Crownfall3")glowed=Mathf.Max(glowed,UnblockableGlow.LevelOf(king));else if(king.Attack.id=="Crownfall1" && UnblockableGlow.LevelOf(king)>0)glowed=-99;}
                if(king.Opening)open+=Time.deltaTime;});
            while(run.MoveNext())yield return run.Current;
            Debug.Log($"III sovereign crownfall guard={guard} at {string.Join(" ",times.Select(k=>k.Key+"+"+(k.Value-times.Values.First()).ToString("F2")))} lost {string.Join(" ",lost.Select(k=>k.Key+"="+k.Value))} opening {open:F2}s glow {glowed:F2}");
            Check(times.Count==3,"crownfall runs its three beats");
            if(!guard)
            {
                Check(lost.Count==3,"each crownfall blow lands on its own");
                Check(times["Crownfall3"]-times["Crownfall2"]>1.4f*(times["Crownfall2"]-times["Crownfall1"]),"the overhead is held back");
                Check(open>=1.5f,"the overhead leaves at least 1.5 s");
                Check(glowed>.5f,"only the overhead glows crimson");
            }
            else Check(lost.ContainsKey("Crownfall3") && (!lost.ContainsKey("Crownfall1") || lost["Crownfall1"]<S("Crownfall1").damage),"the cuts can be guarded, the overhead cannot");
        }

        // ---- Reach: what each cut covers in front of him, measured from the blade itself.
        foreach(var id in new[]{"Reap","Return","Crownfall1","Crownfall2","Crownfall3","Counter","Advance","Reverse","Execute","Backhand","Shove","Riposte","DragCut","Tear","StumbleCut","FloatCut","FloatFall","FalseCrown","Judge"})
        {
            var got=new System.Collections.Generic.List<float>();
            foreach(float d in new[]{1.3f,2.2f,3.2f,4.2f})
            {
                {var s=Settle();while(s.MoveNext())yield return s.Current;}
                Face(id=="Advance"?d+2.6f:d);yield return null;int hp=life.CurrentHealth;king.Command(id);
                for(int i=0;i<200 && (king.Attack==null || king.Attack.id!=id);i++)yield return null;
                var a=king.Attack;if(a==null)continue;
                for(int i=0;i<200 && king.Attack==a && king.Age<a.startup+a.active+.05f;i++)yield return null;
                if(life.CurrentHealth<hp)got.Add(d);
                Debug.Log($"III reach {id} at {d}: nearest {king.Nearest:F2} after {king.NearestAt:F2}s of {a.startup:F2} player {Flat(p.transform.position,king.transform.position):F2} from him, {p.transform.position.y-king.transform.position.y:F2} up");
            }
            Debug.Log($"III sovereign reach {id}: lands from {string.Join(", ",got)} m");
            Check(got.Count>=2,"there is a danger zone in front of "+id+" ("+string.Join(", ",got)+" m)");
        }

        // ---- Range choice: he uses the gap closers on his own.
        {
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            king.Puppet=false;king.SkipOpening();life.Invulnerable=true;
            Face(11);string chose="";
            for(int i=0;i<900 && chose=="";i++){if(king.Act!=null)chose=king.Act.id;yield return null;}
            king.Puppet=true;
            Debug.Log($"III sovereign at range chose {chose} phase {king.Phase} gap {Flat(p.transform.position,king.transform.position):F1} {king.Status}");
            Check(chose is "Descent" or "Advance" or "Thronebreaker","at range he closes or strikes at distance");
            {var s=Settle();while(s.MoveNext())yield return s.Current;}
            life.Invulnerable=false;
        }

        // ---- 99 Boss posture, hyperarmour and weak points (with 45 and 46 for the Sovereign).
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        {
            var vol=king.Volumes;
            Check(vol && vol.enabled && vol.Rules!=null && vol.Regions>=20,"the Sovereign is struck through body regions");
            float widest=0;for(int i=0;i<vol.Regions;i++)widest=Mathf.Max(widest,vol.Radius(i));
            Check(widest<=.7f,"no oversized regions ("+widest.ToString("F2")+" m widest)");
            // Sweep straight through each kind of region from the front and see what is reported.
            var fwd=Vector3.ProjectOnPlane(king.transform.forward,Vector3.up).normalized;
            BodyPart Probe(BodyPart kind)
            {
                for(int i=0;i<vol.Regions;i++)
                    if(vol.PartAt(i)==kind && vol.Touch(vol.Center(i)+fwd*1.2f,vol.Center(i),.05f,out _,out var got))return got;
                return BodyPart.Body;
            }
            var helm=Probe(BodyPart.Head);var gap=Probe(BodyPart.Joint);var plate=Probe(BodyPart.Plate);var seamClosed=Probe(BodyPart.Gap);
            Debug.Log($"III sovereign regions helm {helm} joint {gap} plate {plate} seam {seamClosed} widest {widest:F2}");
            Debug.Log("III sovereign region heights "+string.Join(" ",Enumerable.Range(0,vol.Regions).Select(i=>vol.PartAt(i)+":"+king.transform.InverseTransformPoint(vol.Center(i)).ToString("F2"))));
            Check(helm==BodyPart.Head && gap==BodyPart.Joint && plate==BodyPart.Plate,"helm, armour gaps and plate are told apart");
            Check(seamClosed!=BodyPart.Gap && !vol.GapsOpen,"the seams are closed plate in Phase I");
            Check(vol.Rules(BodyPart.Head).health>1 && vol.Rules(BodyPart.Joint).health>1 && vol.Rules(BodyPart.Plate).health<1,"helm and gaps hurt more, plate less");
            // A real swing lands through the regions, not the hull.
            int regionHealthBefore=king.Life.CurrentHealth;
            king.Life.ConfigureState(king.Life.BaseMaxHealth,king.Life.BaseMaxHealth,false);
            // Supply the melee weapon this region-contact trial requires. Camp starts unarmed.
            var contactBag=p.GetComponent<Inventory>();
            var contactSword=Resources.Load<ItemDefinition>("Armory/ArmoryIronShortsword");
            var contactItem=contactSword?contactSword.Create():null;
            fight.Guard(false);
            for(int ready=0;ready<90 && !fight.CanChangeGear;ready++)yield return null;
            bool armed=contactItem!=null && contactBag.AddItem(contactItem);
            Debug.Log($"III contact setup definition {(contactSword?contactSword.name:"missing")} added {armed} phase {fight.Phase} canChange {fight.CanChangeGear} menu {fight.MenuOpen} count {contactBag.items.Count}");
            if(armed)armed=contactBag.Equip(contactBag.items.FindLastIndex(item=>item.definition==contactSword && !item.equipped),GearSlot.MainHand);
            for(int ready=0;ready<20 && fight.Weapon!=contactSword;ready++)yield return null;
            Check(armed && fight.Weapon==contactSword,$"region-contact trial equips its sword (equip {armed}, held {(fight.Weapon?fight.Weapon.name:"none")})");
            for(int ready=0;ready<90 && !fight.CanInteract;ready++)yield return null;
            int struckAt;
            {
                // From the floor a short sword reaches his legs: aim at the nearer shin.
                int body=Enumerable.Range(0,vol.Regions).Where(i=>vol.PartAt(i)==BodyPart.Plate && vol.Center(i).y-king.transform.position.y is >1.1f and <1.7f).OrderByDescending(i=>king.transform.InverseTransformPoint(vol.Center(i)).z).First();
                struckAt=body;var k=vol.Center(body);var stand=k+fwd*1.1f;stand.y=king.transform.position.y;
                MoveK(stand);
                p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(k-stand,Vector3.up));
            }
            yield return null;
            float swingFrom=Flat(p.transform.position,king.transform.position);
            int kingHp=king.Life.CurrentHealth;
            var aimRoot=p.playerCamera.transform.parent;
            var aimBefore=aimRoot.localRotation;
            {var eye=p.playerCamera.transform.position;var k=vol.Center(struckAt);aimRoot.localRotation=Quaternion.Euler(-25,0,0);}
            fight.Aim(AttackDirection.Thrust);
            Check(fight.Request(false),"region-contact swing is accepted after equipping");
            var pts=new Vector3[8];float closest=99;string near="";
            for(int i=0;i<90 && king.Life.CurrentHealth==kingHp;i++)
            {
                if(fight.Attack!=null && fight.Phase==CombatPhase.Active)
                {
                    int n=fight.Contact.Points(fight.Attack,fight.Weapon,pts);
                    for(int k=0;k<n;k++)for(int j=0;j<king.Volumes.Regions;j++)
                    {
                        float apart=Vector3.Distance(pts[k],king.Volumes.Center(j))-king.Volumes.Radius(j);
                        if(apart<closest){closest=apart;near=king.Volumes.PartAt(j)+" "+king.transform.InverseTransformPoint(pts[k]).ToString("F2");}
                    }
                }
                yield return null;
            }
            aimRoot.localRotation=aimBefore;
            Debug.Log($"III sovereign swing closest {closest:F2} to {near}");
            Debug.Log($"III sovereign real swing {kingHp}->{king.Life.CurrentHealth} part {fight.LastPart} reason {fight.Contact.Reason} weapon {(fight.Weapon?fight.Weapon.name+" reach "+fight.Weapon.reach:"none")} from {swingFrom:F2} king {king.Phase}");
            Check(king.Life.CurrentHealth<kingHp && king.LastPart==fight.LastPart,"a real swing lands on a region");
            // And without any care: a level cut from either side, looking straight ahead, at an ordinary fighting distance.
            int landed=0;var ways=new[]{AttackDirection.Left,AttackDirection.Right};var tried="";
            foreach(float far in new[]{1.3f,1.7f})foreach(var way in ways)
            {
                for(int i=0;i<200 && (fight.Attack!=null || !fight.CanChangeGear);i++)yield return null;
                Face(far);yield return null;yield return null;
                int had=king.Life.CurrentHealth;fight.Aim(way);fight.Request(false);
                float off=99;string at="";
                for(int i=0;i<90 && king.Life.CurrentHealth==had;i++)
                {
                    if(fight.Attack!=null && fight.Phase==CombatPhase.Active)
                    {
                        int n=fight.Contact.Points(fight.Attack,fight.Weapon,pts);
                        for(int k=0;k<n;k++)for(int j=0;j<king.Volumes.Regions;j++)
                        {float apart=Vector3.Distance(pts[k],king.Volumes.Center(j))-king.Volumes.Radius(j);if(apart<off){off=apart;at=king.transform.InverseTransformPoint(pts[k]).ToString("F2")+" from "+Flat(p.transform.position,king.transform.position).ToString("F2");}}
                    }
                    yield return null;
                }
                bool hit=king.Life.CurrentHealth<had;if(hit)landed++;
                tried+=$" {way}@{far}:{(hit?king.LastPart.ToString():"missed "+fight.Contact.Reason+$" by {off:F2} at {at}")}";
            }
            Debug.Log("III sovereign plain cuts"+tried);
            Check(landed>=3,"plain level cuts from the front land ("+landed+" of 4)");
            for(int ready=0;ready<90 && !fight.CanChangeGear;ready++)yield return null;
            Check(contactBag.Unequip(contactBag.items.FindIndex(item=>item.definition==contactSword && item.equipped)),"region-contact fixture releases its sword");
            king.Life.ConfigureState(king.Life.BaseMaxHealth,regionHealthBefore,false);
            for(int i=0;i<200 && fight.Attack!=null;i++)yield return null;
        }
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        {
            life.Invulnerable=true;
            Face(3);
            var at=king.transform.position+Vector3.up*3;
            king.posture.Clear();
            Check(S("Thronebreaker").armor>0 && S("Reap").armor==0 && S("Coronation").armor>S("Thronebreaker").armor,"armour belongs to committed attacks only");
            king.Command("Thronebreaker");
            bool early=king.Armored;
            for(int i=0;i<300 && !king.Armored;i++)yield return null;
            Check(!early && king.Armored && king.ArmorShown>=1,"armour comes on part-way through the wind-up, announced");
            int shrugged=king.Shrugged;
            king.Life.ReceiveHit(new CombatImpact(p.transform,at,"Test","Sword",12,.2f,0));
            Check(king.Shrugged==shrugged+1 && king.Attack!=null && king.Attack.id=="Thronebreaker","an ordinary blow is shrugged off");
            king.posture.Clear();
            int cut=king.Interrupts;
            king.Life.ReceiveHit(new CombatImpact(p.transform,at,"Test","Sword",40,2,0));
            Check(king.Interrupts==cut+1 && king.Phase=="Hit","a blow heavier than the armour still stops him");
            float stopped=Time.time;
            {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
            while(Time.time<stopped+king.interruptRest+.1f)yield return null;
            Face(3);
            king.posture.Clear();
            king.Command("Reap");
            yield return null;
            king.Life.ReceiveHit(new CombatImpact(p.transform,at,"Test","Sword",12,.2f,0));
            Check(king.Attack!=null && king.Attack.id=="Reap","a light blow does not stop an unarmoured wind-up");
            king.posture.Clear();
            king.Life.ReceiveHit(new CombatImpact(p.transform,at,"Test","Sword",24,1,0));
            Check(king.Interrupts==cut+2 && king.Phase=="Hit","a heavy blow cuts an unarmoured wind-up short");
            {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
            Face(3);
            king.posture.Clear();
            king.Command("Reap");
            yield return null;
            king.Life.ReceiveHit(new CombatImpact(p.transform,at,"Test","Sword",24,1,0));
            Check(king.Interrupts==cut+2 && king.Attack!=null,"but not again straight away: he cannot be locked down");
            life.Invulnerable=false;
        }
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        {
            // A posture break is a real opening: blows land harder, heavy ones hardest.
            Face(2.6f);
            king.posture.Clear();
            king.posture.Add(king.posture.maximum-1,king.transform.position+Vector3.up*2);
            king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position+Vector3.up*2,"Test","Sword",1,0,0));
            yield return null;
            var at=king.transform.position+Vector3.up*2;
            Check(king.posture.Broken && king.Phase=="Break","posture broken for the opening test");
            for(int i=0;i<60;i++)yield return null;
            {var core=king.Core-king.transform.position;Debug.Log($"III sovereign broken core at {king.transform.InverseTransformPoint(king.Core):F2}");Check(king.Open && core.y<2.4f,$"on his knee the core hangs in reach ({core.y:F2} m up)");}
            {var k=hall.InverseTransformPoint(king.transform.position);Shot("Broken",hall,k+new Vector3(4,2,-5),k+Vector3.up*1.6f);}
            fight.Request(false);
            yield return null;
            int kingBefore=king.Life.CurrentHealth;
            king.Life.ReceiveHit(new CombatImpact(p.transform,at,fight.Attack.id,"Sword",10,0,0));
            int light=kingBefore-king.Life.CurrentHealth;
            for(int i=0;i<200 && fight.Attack!=null;i++)yield return null;
            fight.Request(true);
            yield return null;
            kingBefore=king.Life.CurrentHealth;
            king.Life.ReceiveHit(new CombatImpact(p.transform,at,fight.Attack.id,"Sword",10,0,0));
            int heavy=kingBefore-king.Life.CurrentHealth;
            Debug.Log($"III sovereign broken light {light} heavy {heavy} crushing {king.Crushing}");
            Check(light==15 && heavy==20 && king.Crushing>=1,"broken: light blows x1.5, heavy x2");
            for(int i=0;i<200 && fight.Attack!=null;i++)yield return null;
        }
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        {
            // A riposte after a perfect guard is worth more.
            Face(2.6f);
            king.posture.Clear();
            fight.Guard(true);
            yield return null;
            var reap=S("Reap");
            life.ReceiveHit(new CombatImpact(king.transform,p.transform.position+Vector3.up*1.2f,"Reap","Sovereign",reap.damage,reap.stagger,0,reap,p.transform.position-king.transform.position));
            bool deflected=fight.RiposteUntil>Time.time;
            fight.Guard(false);
            int ripostes=king.Ripostes;
            for(int i=0;i<40 && (fight.Attack==null || fight.Attack.context!=AttackContext.Riposte) && fight.RiposteUntil>Time.time;i++){fight.Request(false);yield return null;}
            var ctx=fight.Attack?.context;
            if(fight.Attack!=null)king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position+Vector3.up*2,fight.Attack.id,"Sword",10,0,0));
            Debug.Log($"III sovereign riposte deflected {deflected} context {ctx} ripostes {king.Ripostes}");
            Check(deflected && ctx==AttackContext.Riposte && king.Ripostes==ripostes+1,"a riposte after a perfect guard is weighted");
            for(int i=0;i<200 && fight.Attack!=null;i++)yield return null;
        }
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}

        // ---- 89 The King's Awakening: once, at the threshold, protected and announced, into a new look.
        Face(4);
        yield return null;
        var hallWorld=w;
        float lightBefore=hallWorld.RoyalLight;
        Check(king.Stage==1 && !king.Unbound && king.awakeningThreshold==.5f,"phase I until half health");
        int max=king.Life.BaseMaxHealth;
        king.Life.TakeDamage(king.Life.CurrentHealth-Mathf.FloorToInt(max*.49f));
        yield return null;
        Check(king.Stage==2 && king.Awakenings==1 && king.Phase=="Kneel" && king.Life.Invulnerable && king.posture.Value==0,"awakening starts at the threshold");
        int guarded=king.Life.CurrentHealth;
        king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position+Vector3.up*2,"Test","Sword",60,0,0));
        Check(king.Life.CurrentHealth==guarded && king.posture.Value==0 && king.Phase=="Kneel","no damage or posture during the transition");
        float hushPeak=0;bool sawRise=false,shotKneel=false,hurt=false;int whole=life.CurrentHealth;
        var phases=new System.Collections.Generic.List<string>();
        for(int i=0;i<900 && king.Awakening;i++)
        {
            if(phases.Count==0 || phases[^1]!=king.Phase)phases.Add(king.Phase);
            hushPeak=Mathf.Max(hushPeak,AudioCuePlayer.Hush);
            sawRise|=king.Playing=="Awaken";hurt|=life.CurrentHealth<whole;
            if(!shotKneel && king.Phase=="Awaken" && king.Age>.6f){shotKneel=true;var k=hall.InverseTransformPoint(king.transform.position);Shot("P2Kneel",hall,k+new Vector3(4,2.4f,-5),k+Vector3.up*1.6f);}
            yield return null;
        }
        for(int i=0;i<5;i++)yield return null;
        float lightAfter=hallWorld.RoyalLight;
        Debug.Log($"III sovereign awakening {string.Join(">",phases)} hush {hushPeak:F2} azure light {lightBefore:F2}->{lightAfter:F2} vents {king.Light.Vents} now {king.Phase}/{king.Playing}");
        Check(string.Join(">",phases)=="Kneel>Awaken" && sawRise,"kneel, quiet, then the rise");
        Check(!hurt,"nothing in the awakening hurts anyone");
        Check(hushPeak>.9f && AudioCuePlayer.Hush==0,"the hall falls quiet and the sound comes back");
        Check(lightAfter>lightBefore*1.6f,"the azure braziers flare");
        Check(king.Unbound && king.Light.Vents>=6 && king.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Edge" && r.enabled) && !king.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Sapphire" && r.enabled),
            "the sapphire is gone, fire burns in the joints and the edge is lit");
        Check(!king.Life.Invulnerable,"protection ends with the rise");
        {var k=hall.InverseTransformPoint(king.transform.position);Shot("P2Unbound",hall,k+new Vector3(4,2.6f,-5.5f),k+Vector3.up*1.8f);}
        int hpNow=king.Life.CurrentHealth;
        king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position+Vector3.up*2,"Test","Sword",5,0,0));
        Check(king.Life.CurrentHealth<hpNow,"he can be hurt again");
        king.Life.TakeDamage(king.Life.CurrentHealth-Mathf.FloorToInt(max*.3f));
        for(int i=0;i<10;i++)yield return null;
        Check(king.Awakenings==1 && !king.Awakening,"the awakening happens only once");
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(12);
        bool stance=false,stride=false;
        for(int i=0;i<300 && !(stance && stride);i++){stance|=king.Playing=="Unbound";stride|=king.Playing=="Stride";yield return null;}
        Check(stride || stance,"phase II moves in its own stance");
    }
}
