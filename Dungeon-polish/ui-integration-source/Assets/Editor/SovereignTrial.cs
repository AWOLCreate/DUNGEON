using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase VIII+ items 82, 84, 85, 86: the Sovereign's Descent, King's Advance, Thronebreaker and Royal Reprisal,
// run in the real throne hall against the real player.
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
        IEnumerator Settle()
        {
            for(int i=0;i<400 && (king.Awakening || fight.Phase==CombatPhase.Stagger || fight.Phase==CombatPhase.Hit || king.Attack!=null || king.InStance || king.Phase=="Hit" || king.Phase=="Recoil");i++)yield return null;
            for(int i=0;i<3;i++)yield return null;
            if(fight.Guarding)fight.Guard(false);
            Fresh();
        }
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
        if(System.Environment.GetCommandLineArgs().Contains("-guards")){var g=SovereignGuards(w,hall);while(g.MoveNext())yield return g.Current;yield break;}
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
        MoveK(hall.TransformPoint(0,0,8));
        for(int i=0;i<3;i++)yield return null;
        var regent=Resources.Load<MonsterDefinition>("Kista/Regent");
        MonsterStrike S(string id)=>regent.attacks.First(a=>a.id==id);
        Check(Resources.Load<MonsterDefinition>("Kista/Regent").clips.Select(c=>c.name.Split('|')[^1]).Count(n=>new[]{"Descent","Advance","Thronebreaker","Reprisal","Counter"}.Contains(n))==5,
            "new animations on the Regent");

        // ---- 82 Sovereign's Descent: direct strike.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(9);
        yield return null;
        int hp=life.CurrentHealth;
        var start=p.transform.position;
        king.Command("Descent");
        float marked=Time.time;
        var landing=king.Landing;
        Check(king.Telegraph && king.Telegraph.name=="Descent mark" && Flat(landing,start)<1.2f,"descent marks the ground where the player stood");
        float peak=0,landed=-1;
        for(int i=0;i<600 && king.Attack!=null && king.Attack.id=="Descent";i++)
        {
            peak=Mathf.Max(peak,king.transform.position.y-landing.y);
            if(landed<0 && king.LastLanding!="")landed=Time.time;
            yield return null;
        }
        Debug.Log($"III sovereign descent peak {peak:F2} warning {landed-marked:F2}s landing {king.LastLanding} hp {hp}->{life.CurrentHealth} moved {Flat(p.transform.position,landing):F2}");
        Check(peak>1.5f,"descent leaves the ground");
        Check(landed-marked>=1.4f,"landing mark shows at least 1.4 s before impact");
        Check(king.LastLanding=="Direct" && hp-life.CurrentHealth>0 && hp-life.CurrentHealth<=S("Descent").damage,"direct strike hurts once, never strike plus wave");
        Check(Flat(king.transform.position,landing)<.3f,"he comes down on the mark");
        Check(!Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(m=>m.GetType().Name.Contains("Shake")),"no camera shake component");

        // ---- Descent: dodge out of the disc into the shockwave ring.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(9);
        yield return null;
        hp=life.CurrentHealth;
        king.Command("Descent");
        landing=king.Landing;
        for(int i=0;i<20;i++)yield return null;
        var away=Vector3.ProjectOnPlane(p.transform.position-king.transform.position,Vector3.up).normalized;
        MoveK(landing+away*4.6f);
        var before=p.transform.position;
        for(int i=0;i<600 && king.LastLanding=="";i++)yield return null;
        for(int i=0;i<20;i++)yield return null;
        int taken=hp-life.CurrentHealth;
        float pushed=Flat(p.transform.position,landing)-Flat(before,landing);
        Debug.Log($"III sovereign wave landing {king.LastLanding} taken {taken} pushed {pushed:F2}");
        Check(king.LastLanding=="Wave" && taken>0 && taken<=S("DescentWave").damage,"shockwave ring hurts less than the strike");
        Check(S("DescentWave").damage<S("Descent").damage && S("DescentWave").push>S("Descent").push,"wave is weaker but pushes harder");
        Check(pushed>.3f,"shockwave knocks the player away");
        var cap=p.GetComponent<CharacterController>();
        var c0=p.transform.position+cap.center+Vector3.up*(cap.height*.5f-cap.radius);
        var c1=p.transform.position+cap.center-Vector3.up*(cap.height*.5f-cap.radius);
        var inside=Physics.OverlapCapsule(c0+Vector3.up*.15f,c1+Vector3.up*.15f,cap.radius*.9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(x=>!x.transform.IsChildOf(p.transform) && !x.GetComponentInParent<KistaSovereign>()).Select(x=>x.name+"@"+(x.transform.parent?x.transform.parent.name:"-")).ToArray();
        if(inside.Length>0)Debug.Log("III sovereign overlapping "+string.Join(",",inside));
        Check(inside.Length==0,
            "knockback leaves the player outside walls");

        // ---- Descent: fully clear.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(9);
        yield return null;
        hp=life.CurrentHealth;
        king.Command("Descent");
        landing=king.Landing;
        for(int i=0;i<20;i++)yield return null;
        MoveK(landing+away*9.5f);
        for(int i=0;i<600 && king.LastLanding=="";i++)yield return null;
        Check(king.LastLanding=="Clear" && life.CurrentHealth==hp,"clear of the ring is safe");

        // ---- 85 Thronebreaker: step off the line.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(5);
        yield return null;
        hp=life.CurrentHealth;
        king.Command("Thronebreaker");
        Check(king.Telegraph && king.Telegraph.name=="Thronebreaker mark" && king.FractureLength>4,"fracture line is marked before it breaks");
        for(int i=0;i<10;i++)yield return null;
        Face(5,3.2f);
        for(int i=0;i<600 && king.Attack!=null;i++)yield return null;
        Debug.Log($"III sovereign fracture length {king.FractureLength:F2} front {king.FractureFront:F2} hp {hp}->{life.CurrentHealth}");
        Check(king.FractureFront>=king.FractureLength-.01f && life.CurrentHealth==hp,"beside the fracture is safe");
        // Inside the line, guarding does not help.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(5);
        yield return null;
        hp=life.CurrentHealth;
        king.Command("Thronebreaker");
        fight.Guard(true);
        for(int i=0;i<600 && king.Attack!=null;i++)
        {
            p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up));
            yield return null;
        }
        taken=hp-life.CurrentHealth;
        Debug.Log($"III sovereign fracture guarded taken {taken}");
        Check(taken>=S("Thronebreaker").damage*.5f && taken<=S("Thronebreaker").damage,"inside the line it lands through a guard, once");

        // ---- 84 King's Advance: drag, sparks, rush, guardable slash.
        foreach(bool guard in new[]{false,true})
        {
            {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
            Face(7.5f);
            yield return null;
            hp=life.CurrentHealth;
            float from=Flat(king.transform.position,p.transform.position);
            king.Command("Advance");
            if(guard)fight.Guard(true);
            float nearest=from;
            for(int i=0;i<600 && king.Attack!=null && king.Attack.id=="Advance";i++)
            {
                nearest=Mathf.Min(nearest,Flat(king.transform.position,p.transform.position));
                p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up));
                yield return null;
            }
            taken=hp-life.CurrentHealth;
            Debug.Log($"III sovereign advance guard={guard} closed {from:F2}->{nearest:F2} sparks {king.Sparks} taken {taken}");
            Check(from-nearest>3 && king.Sparks>=5,"advance drags sparks and closes "+(guard?"(guarded)":"(open)"));
            if(!guard)Check(taken>0,"advance slash lands on an open player");
            else Check(taken<S("Advance").damage,"advance slash can be guarded");
        }

        // ---- 86 Royal Reprisal: only reckless blows are countered.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(2.6f);
        yield return null;
        king.Command("Reprisal");
        for(int i=0;i<12;i++)yield return null;
        var glow=king.GetComponentsInChildren<Light>().FirstOrDefault(l=>l.name=="Reprisal glow");
        Check(king.InStance && glow && glow.enabled,"reprisal stance is lit and held");
        var chest=king.transform.position+Vector3.up*2;
        fight.Request(false);
        yield return null;
        Check(fight.Attack!=null && !fight.Attack.heavy,"player swings light");
        king.Life.ReceiveHit(new CombatImpact(p.transform,chest,fight.Attack.id,"Sword",4,0,0));
        Check(king.Counters==0 && king.InStance,"light blow is not countered");
        for(int i=0;i<200 && fight.Attack!=null;i++)yield return null;
        fight.Request(true);
        yield return null;
        Check(fight.Attack!=null && fight.Attack.heavy,"player swings heavy");
        king.Life.ReceiveHit(new CombatImpact(p.transform,chest,fight.Attack.id,"Sword",4,0,0));
        Check(king.Counters==1 && king.Attack!=null && king.Attack.id=="Counter" && !king.InStance,"heavy blow is countered");
        Check(S("Counter").blockable,"the counter can be guarded");
        for(int i=0;i<200 && fight.Attack!=null;i++)yield return null;
        // Stance times out on its own when nobody takes the bait.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(2.6f);
        king.Command("Reprisal");
        for(int i=0;i<900 && king.InStance;i++)yield return null;
        Check(!king.InStance && king.Counters==1,"unanswered stance ends by itself");
        // A flurry provokes it.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(2.6f);
        for(int i=0;i<3;i++){king.Life.ReceiveHit(new CombatImpact(p.transform,chest,"Test","Box",1,0,0));yield return null;}
        bool stood=false;
        for(int i=0;i<900 && !stood;i++){stood=king.InStance;yield return null;}
        Check(stood,"a flurry provokes the stance");

        // ---- 83 Royal Decree: sweep, a held pause, then the reverse strike; each lands on its own.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(2.6f);
        yield return null;
        hp=life.CurrentHealth;
        king.Command("Reap");
        for(int i=0;i<600 && king.Phase=="Reap";i++)yield return null;
        int afterSweep=life.CurrentHealth;
        bool held=king.Phase=="Decree";
        for(int i=0;i<600 && king.Phase=="Decree";i++)yield return null;
        bool reverse=king.Attack!=null && king.Attack.id=="Return";
        for(int i=0;i<600 && king.Attack!=null && king.Attack.id=="Return";i++)yield return null;
        Debug.Log($"III sovereign decree hold {king.DecreeHold:F2} baited {king.DecreeBaited} hp {hp}->{afterSweep}->{life.CurrentHealth}");
        Check(held && reverse && king.DecreeHold>=.3f && !king.DecreeBaited,"decree holds before the reverse strike");
        Check(hp>afterSweep && afterSweep>life.CurrentHealth,"sweep and reverse strike each resolve their own damage");
        // Swinging into the pause is punished at once.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(2.6f);
        yield return null;
        king.Command("Reap");
        fight.Guard(true);
        for(int i=0;i<600 && king.Phase=="Reap";i++)
        {
            p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up));
            yield return null;
        }
        fight.Guard(false);
        bool swung=fight.Request(false);
        for(int i=0;i<30 && king.Phase=="Decree";i++)yield return null;
        Debug.Log($"III sovereign decree eager swung {swung} hold {king.DecreeHold:F2} baited {king.DecreeBaited}");
        Check(swung && king.DecreeBaited && king.DecreeHold<.15f && king.Attack!=null && king.Attack.id=="Return","attacking into the pause draws the reverse strike early");
        for(int i=0;i<200 && fight.Attack!=null;i++)yield return null;

        // ---- 87 Crownfall: three strikes, varied timing, each defended on its own, then an opening.
        foreach(bool guard in new[]{false,true})
        {
            {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
            Face(2.6f);
            yield return null;
            hp=life.CurrentHealth;
            king.Command("Crownfall1");
            if(guard)Debug.Log("III sovereign crownfall guard request "+fight.Guard(true)+" guarding "+fight.Guarding+" phase "+fight.Phase);
            var seen=new System.Collections.Generic.List<string>();
            var lost=new System.Collections.Generic.List<int>();
            int mark=life.CurrentHealth;
            bool oneClip=true;
            for(int i=0;i<900 && king.Attack!=null && king.Attack.id.StartsWith("Crownfall");i++)
            {
                if(seen.Count==0 || seen[^1]!=king.Attack.id)
                {
                    if(seen.Count>0){lost.Add(mark-life.CurrentHealth);mark=life.CurrentHealth;}
                    seen.Add(king.Attack.id);
                    if(guard)Debug.Log("III sovereign crownfall "+king.Attack.id+" guarding "+fight.Guarding+" phase "+fight.Phase);
                }
                if(i>0)oneClip&=king.Playing=="Crownfall";
                if(guard){if(!fight.Guarding)fight.Guard(true);p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(king.transform.position-p.transform.position,Vector3.up));}
                yield return null;
            }
            lost.Add(mark-life.CurrentHealth);
            bool open=king.Opening;
            float openFrom=Time.time;
            while(king.Opening && king.Attack==null)yield return null;
            float window=Time.time-openFrom;
            Debug.Log($"III sovereign crownfall guard={guard} {string.Join(">",seen)} lost {string.Join("/",lost)} opening {window:F2}s");
            Check(string.Join(">",seen)=="Crownfall1>Crownfall2>Crownfall3" && oneClip,"crownfall runs its three beats on one clip "+(guard?"(guarded)":"(open)"));
            if(!guard)
            {
                Check(lost.Count==3 && lost.All(x=>x>0),"each crownfall strike resolves separately");
                Check(new[]{S("Crownfall1").startup,S("Crownfall2").startup,S("Crownfall3").startup}.Distinct().Count()==3,"crownfall timing varies between strikes");
                Check(open && window>=1.2f,"the overhead leaves an opening of at least 1.2 s");
            }
            else Check(lost.Sum()<S("Crownfall1").damage+S("Crownfall2").damage+S("Crownfall3").damage,"crownfall strikes can be guarded");
            if(fight.Guarding)fight.Guard(false);
        }

        // ---- Range choice: he uses the gap closers on his own.
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        king.SkipOpening();
        Face(11);
        string chose="";
        for(int i=0;i<900 && chose=="";i++)
        {
            if(king.Attack!=null)chose=king.Attack.id;
            yield return null;
        }
        Debug.Log("III sovereign at range chose "+chose);
        Check(chose=="Descent" || chose=="Advance","at range he closes with Descent or King's Advance");
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}

        // ---- 99 Boss posture, hyperarmour and weak points (with 45 and 46 for the Sovereign).
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        {
            var vol=king.Volumes;
            Check(vol && vol.enabled && vol.Rules!=null && vol.Regions>=20,"the Sovereign is struck through body regions");
            float widest=0;for(int i=0;i<vol.Regions;i++)widest=Mathf.Max(widest,vol.Radius(i));
            Check(widest<=.65f,"no oversized regions ("+widest.ToString("F2")+" m widest)");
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
            Check(seamClosed!=BodyPart.Gap && vol.Rules(BodyPart.Gap).health<1,"the seams are closed plate in Phase I");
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
            {
                // Aim at the torso region, above the leg's moving armour plates.
                int body=Enumerable.Range(0,vol.Regions).First(i=>vol.PartAt(i)==BodyPart.Body);
                var k=vol.Center(body);var stand=k+fwd*1.1f;stand.y=king.transform.position.y;
                MoveK(stand);
                p.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(k-stand,Vector3.up));
            }
            yield return null;
            float swingFrom=Flat(p.transform.position,king.transform.position);
            int kingHp=king.Life.CurrentHealth;
            var aimRoot=p.playerCamera.transform.parent;
            var aimBefore=aimRoot.localRotation;
            aimRoot.localRotation=Quaternion.Euler(-25,0,0);
            fight.Aim(AttackDirection.Thrust);
            Check(fight.Request(false),"region-contact swing is accepted after equipping");
            aimRoot.localRotation=aimBefore;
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
            Debug.Log($"III sovereign swing closest {closest:F2} to {near}");
            Debug.Log($"III sovereign real swing {kingHp}->{king.Life.CurrentHealth} part {fight.LastPart} reason {fight.Contact.Reason} weapon {(fight.Weapon?fight.Weapon.name+" reach "+fight.Weapon.reach:"none")} from {swingFrom:F2} king {king.Phase}");
            Check(king.Life.CurrentHealth<kingHp && king.LastPart==fight.LastPart,"a real swing lands on a region");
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
            Check(S("Judgment").armor>0 && S("Reap").armor==0 && S("Coronation").armor>S("Judgment").armor,"armour belongs to committed attacks only");
            king.Command("Judgment");
            bool early=king.Armored;
            for(int i=0;i<300 && !king.Armored;i++)yield return null;
            Check(!early && king.Armored && king.ArmorShown>=1,"armour comes on part-way through the wind-up, announced");
            int shrugged=king.Shrugged;
            king.Life.ReceiveHit(new CombatImpact(p.transform,at,"Test","Sword",12,.2f,0));
            Check(king.Shrugged==shrugged+1 && king.Attack!=null && king.Attack.id=="Judgment","an ordinary blow is shrugged off");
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
            king.posture.Add(1000,king.transform.position+Vector3.up*2);
            yield return null;
            var at=king.transform.position+Vector3.up*2;
            Check(king.posture.Broken,"posture broken for the opening test");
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
        float hushPeak=0;bool sawRise=false,shotKneel=false;
        var phases=new System.Collections.Generic.List<string>();
        for(int i=0;i<900 && king.Awakening;i++)
        {
            if(phases.Count==0 || phases[^1]!=king.Phase)phases.Add(king.Phase);
            hushPeak=Mathf.Max(hushPeak,AudioCuePlayer.Hush);
            sawRise|=king.Playing=="Awaken";
            if(!shotKneel && king.Phase=="Hush" && king.Age>.6f){shotKneel=true;var k=hall.InverseTransformPoint(king.transform.position);Shot("P2Kneel",hall,k+new Vector3(4,2.4f,-5),k+Vector3.up*1.6f);}
            yield return null;
        }
        for(int i=0;i<5;i++)yield return null;
        float lightAfter=hallWorld.RoyalLight;
        Debug.Log($"III sovereign awakening {string.Join(">",phases)} hush {hushPeak:F2} azure light {lightBefore:F2}->{lightAfter:F2} seams {king.GetComponentsInChildren<Renderer>().Count(r=>r.name.StartsWith("Seam"))} now {king.Phase}/{king.Playing}");
        Check(string.Join(">",phases)=="Kneel>Hush>Awaken" && sawRise,"kneel, quiet, then the rise");
        Check(hushPeak>.9f && AudioCuePlayer.Hush==0,"the hall falls quiet and the sound comes back");
        Check(lightAfter>lightBefore*1.6f,"the azure braziers flare");
        Check(king.Unbound && king.GetComponentsInChildren<Renderer>().Count(r=>r.name.StartsWith("Seam"))>=5 && king.GetComponentsInChildren<Light>().Any(l=>l.name=="Unbound heart"),
            "azure light shows through the armour");
        Check(!king.Life.Invulnerable,"protection ends with the rise");
        {var k=hall.InverseTransformPoint(king.transform.position);Shot("P2Unbound",hall,k+new Vector3(4,2.6f,-5.5f),k+Vector3.up*1.8f);}
        hp=king.Life.CurrentHealth;
        king.Life.ReceiveHit(new CombatImpact(p.transform,king.transform.position+Vector3.up*2,"Test","Sword",5,0,0));
        Check(king.Life.CurrentHealth<hp,"he can be hurt again");
        king.Life.TakeDamage(king.Life.CurrentHealth-Mathf.FloorToInt(max*.3f));
        for(int i=0;i<10;i++)yield return null;
        Check(king.Awakenings==1 && !king.Awakening,"the awakening happens only once");
        {var settle=Settle();while(settle.MoveNext())yield return settle.Current;}
        Face(12);
        bool stance=false,stride=false;
        for(int i=0;i<300 && !(stance && stride);i++)
        {
            stance|=king.Playing=="Unbound";stride|=king.Playing=="Stride";
            yield return null;
        }
        Check(stride || stance,"phase II moves in its own stance");
    }
}
