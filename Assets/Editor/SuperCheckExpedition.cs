using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Super-prompt section 51A (dungeon-qa): the two-day expedition as one continuous solo session, as far as batch automation
// allows. It starts at the camp on a test store, enters the recorded Kista seed (default 3, the documented Golden Bait seed),
// plays day one, stays the night at the caravan, reloads, plays day two, extracts, then dies once and respawns.
// Every step goes through the game's own entry points (camp flow, Inventory, HandGrip, AbilityCaster, CombatController,
// trap anchors, BandageAction, RunManager); the player is placed by teleport between steps and walks with the real
// controller inside a step. A line is tagged with its 51A step ([A5] and so on).
//   -executeMethod SuperCheck.Expedition [-superSeed N]     prints "SUPER results N checks, M failures"
public static partial class SuperCheck
{
    static StarterAssets.StarterAssetsInputs pad;static StarterAssets.FirstPersonController fpc;static CharacterController cc;
    static readonly Dictionary<string,string> exWas=new();
    static string exFolder;
    // Every store the expedition writes goes to a test key, restored at the end (the CampaignCheck pattern).
    static void ExKeys(bool test)
    {
        void K(string name,Func<string> get,Action<string> set){if(test){exWas[name]=get();set("Dungeon.SuperExpedition."+name);}else if(exWas.TryGetValue(name,out var v))set(v);}
        K("Skills",()=>CharacterSkills.StorageKey,v=>CharacterSkills.StorageKey=v);
        K("Guild",()=>GuildStanding.StorageKey,v=>GuildStanding.StorageKey=v);
        K("Journal",()=>ExpeditionJournal.StorageKey,v=>{ExpeditionJournal.StorageKey=v;ExpeditionJournal.ResetJournal();});
        K("Caravan",()=>CaravanWorks.StorageKey,v=>CaravanWorks.StorageKey=v);
        K("Bosses",()=>BossVariants.StorageKey,v=>BossVariants.StorageKey=v);
        K("Contracts",()=>GuildContracts.StorageKey,v=>{GuildContracts.StorageKey=v;GuildContracts.Reload();});
        K("Look",()=>Appearance.StorageKey,v=>Appearance.StorageKey=v);
        K("Settings",()=>GameSettings.StorageKey,v=>{GameSettings.StorageKey=v;GameSettings.Forget();});
    }
    static void ExpeditionEnd()
    {
        foreach(var (k,_) in SaveVault.Stores())if(k.StartsWith("Dungeon.SuperExpedition"))PlayerPrefs.DeleteKey(k);
        ExKeys(false);
        SaveVault.Enabled=false;SaveVault.FolderOverride=null;
        if(exFolder!=null && Directory.Exists(exFolder))Directory.Delete(exFolder,true);
        Heartbeat.Override=null;InjuryVignette.Override=null;
        AmbushLedger.Clear(true);
    }
    static void Grab()
    {
        p=DungeonParty.Local<PlayerAttack>()??Object.FindAnyObjectByType<PlayerAttack>();
        c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();hp=p.GetComponent<Health>();
        pad=p.GetComponent<StarterAssets.StarterAssetsInputs>();fpc=p.GetComponent<StarterAssets.FirstPersonController>();cc=p.GetComponent<CharacterController>();
        body=p.GetComponentInChildren<Animator>();skinCache=null;
    }
    static void Feet(Vector3 at){bool was=cc.enabled;cc.enabled=false;p.transform.position=at;cc.enabled=was;Physics.SyncTransforms();}
    static Vector3 Ground(Vector3 at,float r=4)=>NavMesh.SamplePosition(at,out var h,r,NavMesh.AllAreas)?h.position+Vector3.up*.05f:at;
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    static void Still(){pad.MoveInput(Vector2.zero);pad.SprintInput(false);pad.LookInput(Vector2.zero);pad.JumpInput(false);fpc.CrouchInput(false);}
    // A step of the expedition: its own enumerator, so a fault in one step is logged and the walk goes on.
    static IEnumerable<object> Step(string name,IEnumerator<object> e)
    {
        Data($"---- {name} ----");
        while(true)
        {
            bool more;
            try{more=e.MoveNext();}
            catch(Exception x){Ok(false,$"{name}: the step threw {x.GetType().Name}: {x.Message}");Debug.LogException(x);if(p)Still();yield break;}
            if(!more)yield break;
            yield return e.Current;
        }
    }
    static Vector3 CaravanSpot()
    {
        var zone=Object.FindAnyObjectByType<CaravanZone>();
        var w=KistaWorld.Live;
        var at=zone?(zone.GetComponent<Collider>()?zone.GetComponent<Collider>().bounds.center:zone.transform.position):w.Rooms[0].position-w.Rooms[0].forward*30;
        return TrapAnchors.Support(at+Vector3.up*1.2f,out float y,1.5f,3f)?new Vector3(at.x,y+.05f,at.z):Ground(at,8);
    }
    static MonsterBrain Make(string tribe,Vector3 at,Vector3 face)
    {
        var m=Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/"+tribe).prefab,at,Quaternion.LookRotation(Flat(face).sqrMagnitude>.01f?Flat(face):Vector3.forward)).GetComponent<MonsterBrain>();
        return m;
    }
    static string Cam()
    {
        var cam=p.playerCamera?p.playerCamera.transform:null;
        return cam?$"cam roll {Mathf.DeltaAngle(0,cam.eulerAngles.z):F2}":"no camera";
    }

    static int exSeed;
    static IEnumerator<object> ExpeditionRun()
    {
        exSeed=SessionState.GetInt("Kista.Seed",3);
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<Inventory>() || Object.FindAnyObjectByType<PlayerAttack>(),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Grab();
        ExKeys(true);
        foreach(var (k,_) in SaveVault.Stores())if(k.StartsWith("Dungeon.SuperExpedition"))PlayerPrefs.DeleteKey(k);
        GuildStanding.ResetStanding();ExpeditionJournal.ResetJournal();GuildContracts.Forget();
        exFolder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Library","SuperExpedition"));
        SaveVault.FolderOverride=exFolder;SaveVault.Enabled=true;
        Time.captureFramerate=30;
        Data($"EXPEDITION seed {exSeed} (Kista.Seed), test stores Dungeon.SuperExpedition.*, saves in {exFolder}");
        foreach(var x in Step("camp",ExCamp()))yield return x;
        foreach(var x in Step("enter",ExEnter()))yield return x;
        if(!KistaWorld.Live){Ok(false,"[A4] the expedition never reached the ruins; the rest cannot run");yield break;}
        foreach(var x in Step("movement",ExMove()))yield return x;
        foreach(var x in Step("grip on the move",ExGripMoving()))yield return x;
        foreach(var x in Step("casting",ExCast()))yield return x;
        foreach(var x in Step("fights",ExFights()))yield return x;
        foreach(var x in Step("stairs and branches",ExStairs()))yield return x;
        foreach(var x in Step("light",ExLight()))yield return x;
        foreach(var x in Step("tripwires",ExWires()))yield return x;
        foreach(var x in Step("spike pit",ExPit()))yield return x;
        foreach(var x in Step("roaming",ExRoam()))yield return x;
        foreach(var x in Step("harvest rule",ExHarvest()))yield return x;
        foreach(var x in Step("wounds",ExWounds()))yield return x;
        foreach(var x in Step("night",ExNight()))yield return x;
        foreach(var x in Step("archway",ExArch()))yield return x;
        foreach(var x in Step("extract",ExExtract()))yield return x;
        foreach(var x in Step("death",ExDeath()))yield return x;
    }

    // ---- A1, A2: camp ------------------------------------------------------------------------------------------------
    static ItemDefinition exSword,exStaff;
    static IEnumerator<object> ExCamp()
    {
        Ok(SceneManager.GetActiveScene().name=="CampScene","[A1] the campaign starts at the camp");
        CharacterSkills.ResetCharacter();
        StartingArmory.Enabled=true;
        bool kit=CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out var said);
        var suggest=StartingArmory.Suggest(StartingPreset.Knight);
        bool armory=StartingArmory.Claim(suggest,bag,out var took);
        Ok(kit && armory && bag.items.Count>0,$"[A1] a starting kit is chosen through the camp flow ({said}) and starter equipment claimed from the Armory ({took}; {bag.items.Count} items)");
        // Hand calibration while the hands are empty (the fist shows which side is the palm).
        foreach(var slot in new[]{GearSlot.OffHand,GearSlot.MainHand})if(bag.Gear(slot)!=null){foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;bag.Unequip(bag.items.FindIndex(x=>x==bag.Gear(slot)));foreach(var _ in Wait(.4f))yield return null;}
        c.SetGuardInput(true);foreach(var _ in Wait(.9f))yield return null;
        PalmCalibrate(true);PalmCalibrate(false);
        c.SetGuardInput(false);foreach(var _ in Wait(.5f))yield return null;
        exSword=Resources.Load<ItemDefinition>("Armory/ArmoryIronSword");exStaff=Resources.Load<ItemDefinition>("Loadout/Staff");
        foreach(var d in new[]{exSword,exStaff})if(d && !bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
        foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
        bool main=bag.Equip(bag.items.FindIndex(i=>i.definition==exSword),GearSlot.MainHand);
        foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
        bool off=bag.Equip(bag.items.FindIndex(i=>i.definition==exStaff),GearSlot.OffHand);
        foreach(var _ in TrialWait.Until(()=>!HandGrip.Of(p).Busy,3f))yield return null;
        // Test spells through the real unlock path: campaign points, then Learn and Equip at the camp (loadouts lock in the ruins).
        CharacterSkills.AwardCampaign("super-expedition",6,out _);
        bool fire=CharacterSkills.Learn("fireball",out var fs) || CharacterSkills.Knows("fireball");
        bool bolt=CharacterSkills.Learn("arcane_bolt",out var bs) || CharacterSkills.Knows("arcane_bolt");
        bool s0=CharacterSkills.Equip(0,"fireball",out var e0),s1=CharacterSkills.Equip(1,"arcane_bolt",out var e1);
        Ok(main && off && c.Weapon==exSword,$"[A2] sword in the main hand ({main}) and staff in the off hand ({off}) through Inventory.Equip; hands [{CastingContext.HandsOf(c)}]");
        Ok(fire && bolt && s0 && s1 && CharacterSkills.Slot(0)=="fireball",$"[A2] test spells learnt with campaign points and slotted at the camp (fireball: {fs} {e0}; arcane bolt: {bs} {e1})");
    }

    // ---- A4: the recorded seed ----------------------------------------------------------------------------------------
    static IEnumerator<object> ExEnter()
    {
        var rm=RunManager.Instance;
        rm.TravelToScene("DungeonScene");
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name=="DungeonScene" && KistaWorld.Live && DungeonParty.Local<PlayerAttack>(),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        if(!KistaWorld.Live)yield break;
        Grab();
        var w=KistaWorld.Live;
        Ok(w.plan.seed==exSeed && w.plan.day==1,$"[A4] the expedition enters the recorded Kista seed {exSeed} on day 1 (plan seed {w.plan.seed}, day {w.plan.day}, expedition {w.plan.expedition}, {w.plan.rooms.Count} rooms, {w.plan.ways.Count} ways, destination {w.plan.destination})");
        Ok(c.Weapon==exSword && CharacterSkills.Slot(0)=="fireball",$"[A2] the camp loadout came along (weapon {(c.Weapon?c.Weapon.name:"none")}, slot 0 {CharacterSkills.Slot(0)})");
        hp.ConfigureState(400,400,false);
        NightProwlers.Enabled=false;
    }

    // ---- A5: movement with both hands and thumb tips watched ---------------------------------------------------------
    static Vector3 OpenFloor(out float yaw)
    {
        var w=KistaWorld.Live;var rooms=w.Rooms;
        Vector3 best=Ground(rooms[0].position);float bestRun=0;yaw=0;
        foreach(var r in rooms.Take(6))
        {
            var at=Ground(r.position);
            for(int t=0;t<12;t++)
            {
                var dir=Quaternion.Euler(0,t*30,0)*Vector3.forward;
                float run=Physics.Raycast(at+Vector3.up*1.2f,dir,out var hit,20)?hit.distance:20;
                float back=Physics.Raycast(at+Vector3.up*1.2f,-dir,out var hb,20)?hb.distance:20;
                if(Mathf.Min(run,back)>bestRun){bestRun=Mathf.Min(run,back);best=at;yaw=t*30;}
            }
        }
        return best;
    }
    static IEnumerator<object> ExMove()
    {
        foreach(var m in MonsterBrain.Living.ToList())if(m && (m.transform.position-p.transform.position).sqrMagnitude<900)m.gameObject.SetActive(false);
        var at=OpenFloor(out float yaw);
        Feet(at);p.transform.rotation=Quaternion.Euler(0,yaw,0);
        foreach(var _ in Wait(.6f))yield return null;
        var view=p.GetComponent<ThirdPersonAnimationTest>();if(view)view.SetThirdPerson(true);
        var lines=new List<string>();int bentBack=0,clipped=0,samples=0;float maxRoll=0;
        var speeds=new Dictionary<string,float>();
        IEnumerable<object> Do(string name,Vector2 stick,bool sprint,float secs,Action extra=null)
        {
            var from=p.transform.position;
            pad.MoveInput(stick);pad.SprintInput(sprint);extra?.Invoke();
            float t0=Time.time;
            for(float end=Time.time+secs;Time.time<end;)
            {
                yield return null;
                var l=Thumb(true);var r=Thumb(false);samples++;
                if(l.curl<-.1f || r.curl<-.1f)bentBack++;
                var hl=B(HumanBodyBones.LeftHand);
                if(hl && SegDist(hl.position,B(HumanBodyBones.Hips).position,(B(HumanBodyBones.Neck)??B(HumanBodyBones.Head)).position)<.05f)clipped++;
                if(p.playerCamera)maxRoll=Mathf.Max(maxRoll,Mathf.Abs(Mathf.DeltaAngle(0,p.playerCamera.transform.eulerAngles.z)));
            }
            speeds[name]=Flat(p.transform.position-from).magnitude/Mathf.Max(.01f,Time.time-t0);
            var lt=Thumb(true);var rt=Thumb(false);
            lines.Add($"{name}: {speeds[name]:F2} m/s, posture {fpc.PostureName}, grounded {fpc.Grounded}, left thumb curl {lt.curl:+0.00;-0.00}, right {rt.curl:+0.00;-0.00}");
            Still();
        }
        foreach(var x in Do("walk",new Vector2(0,1),false,1.5f))yield return x;
        foreach(var x in Do("sprint",new Vector2(0,1),true,1.5f))yield return x;
        foreach(var x in Do("reverse",new Vector2(0,-1),false,1.2f))yield return x;
        foreach(var x in Do("strafe right",new Vector2(1,0),false,1.0f))yield return x;
        foreach(var x in Do("strafe left",new Vector2(-1,0),false,1.0f))yield return x;
        bool low=false;
        foreach(var x in Do("crouch walk",new Vector2(0,1),false,1.2f,()=>fpc.CrouchInput(true))){low|=fpc.IsLow;yield return x;}
        fpc.CrouchInput(false);foreach(var _ in Wait(.6f))yield return null;
        // Slide: sprint to speed, then crouch.
        pad.MoveInput(new Vector2(0,1));pad.SprintInput(true);foreach(var _ in Wait(1.2f))yield return null;
        bool slid=false;fpc.CrouchInput(true);
        for(float end=Time.time+1.2f;Time.time<end;){slid|=fpc.Sliding;yield return null;}
        Still();foreach(var _ in Wait(.8f))yield return null;
        // Jump and land.
        float y0=p.transform.position.y,peak=y0;bool left=false,landed=false;
        pad.JumpInput(true);
        for(float end=Time.time+2f;Time.time<end;){peak=Mathf.Max(peak,p.transform.position.y);left|=!fpc.Grounded;if(left && fpc.Grounded){landed=true;break;}yield return null;}
        pad.JumpInput(false);
        foreach(var l in lines)Data("MOVE "+l);
        Data($"MOVE slide seen {slid}, crouch low {low}, jump {peak-y0:F2} m, landed {landed}; thumb samples {samples}, bent back {bentBack}, left hand in the torso {clipped}; max camera roll {maxRoll:F2} deg");
        Ok(speeds["sprint"]>speeds["walk"]*1.2f && speeds["reverse"]>.5f && speeds["strafe right"]>.5f && speeds["strafe left"]>.5f,$"[A5] walk {speeds["walk"]:F2}, sprint {speeds["sprint"]:F2}, reverse {speeds["reverse"]:F2}, strafe {speeds["strafe right"]:F2}/{speeds["strafe left"]:F2} m/s with the real controller");
        Ok(low && slid && left && landed && peak-y0>.3f,$"[A5] crouch (low {low}), slide (seen {slid}), jump ({peak-y0:F2} m) and land ({landed})");
        Ok(bentBack==0 && clipped==0,$"[A5] both thumb tips never bend back toward the back of the hand ({bentBack} of {samples} frames) and the left hand never sinks into the torso ({clipped})");
        Ok(maxRoll<.5f,$"[A5] the first-person camera never rolls while moving (max {maxRoll:F2} deg)");
        if(view)view.SetThirdPerson(false);
    }

    // ---- A8: grip transitions while moving ---------------------------------------------------------------------------
    static IEnumerator<object> ExGripMoving()
    {
        var grip=HandGrip.Of(p);
        // The staff goes to the pack so the sword can be taken in two hands; it comes back after.
        foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
        int si=bag.items.FindIndex(i=>i.definition==exStaff && i.equipped);
        if(si>=0)bag.Unequip(si);
        foreach(var _ in Wait(.6f))yield return null;
        var at=OpenFloor(out float yaw);Feet(at);p.transform.rotation=Quaternion.Euler(0,yaw,0);
        int sw=grip.Switches,rf=grip.Refused;
        var results=new List<string>();
        pad.MoveInput(new Vector2(0,1));
        foreach(bool sprint in new[]{false,true})
        {
            pad.SprintInput(sprint);
            foreach(var _ in Wait(.5f))yield return null;
            for(int k=0;k<2;k++)
            {
                bool asked=grip.Request(HandGrip.Hand.Main);
                foreach(var _ in TrialWait.Until(()=>!grip.Busy,3f))yield return null;
                results.Add($"{(sprint?"sprint":"walk")} {(asked?"accepted":"refused")} -> {grip.LastResult} [{CastingContext.HandsOf(c)}]");
                foreach(var _ in Wait(.3f))yield return null;
            }
        }
        Still();
        foreach(var r in results)Data("GRIP "+r);
        Ok(grip.Switches-sw==4 && grip.Refused==rf,$"[A8] four grip changes while walking and sprinting, none refused ({grip.Switches-sw} switches, {grip.Refused-rf} refused)");
        foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
        si=bag.items.FindIndex(i=>i.definition==exStaff);
        if(si>=0)bag.Equip(si,GearSlot.OffHand);
        foreach(var _ in TrialWait.Until(()=>!grip.Busy,3f))yield return null;
    }

    // ---- A11: grip modifiers, manifestations, zero double billing -----------------------------------------------------
    static IEnumerator<object> ExCast()
    {
        var caster=p.GetComponent<AbilityCaster>();var fire=AbilityLibrary.Get("fireball");
        var at=OpenFloor(out float yaw);Feet(at);p.transform.rotation=Quaternion.Euler(0,yaw,0);
        var mob=Make("Scavenger",at+p.transform.forward*7,-p.transform.forward);
        yield return null;yield return null;
        mob.enabled=false;mob.Life.ConfigureState(900000,900000,false);
        var look=fpc.CinemachineCameraTarget.transform;
        void Face(){var d=mob.Center-look.position;float flat=new Vector2(d.x,d.z).magnitude;look.localRotation=Quaternion.Euler(Mathf.Atan2(-d.y,flat)*Mathf.Rad2Deg,0,0);}
        var grip=HandGrip.Of(p);var lines=new List<string>();int doubles=0,good=0,tries=0;
        var seen=new HashSet<string>();
        foreach(bool two in new[]{false,true})
        {
            if(two)
            {
                // Two hands on the staff: the sword is stowed by the grip change itself.
                grip.Request(HandGrip.Hand.Off);
                foreach(var _ in TrialWait.Until(()=>!grip.Busy,3f))yield return null;
            }
            var ctx=CastingContext.For(c,fire);
            seen.Add(ctx.manifestation+(ctx.twoHanded?" two":" one"));
            for(int n=0;n<3;n++)
            {
                caster.ResetCooldowns();c.RestoreMana(c.MaxMana);
                foreach(var _ in TrialWait.Until(()=>caster.Pending==null && caster.Unusable(fire)==null,4f))yield return null;
                Face();
                float before=c.Mana;int casts=caster.Casts;int life=mob.Life.CurrentHealth;float lowest=before;
                tries++;
                bool ok=caster.TryCast(0);
                for(float end=Time.time+fire.castTime+2f;Time.time<end;){lowest=Mathf.Min(lowest,c.Mana);if(caster.Casts>casts && mob.Life.CurrentHealth<life)break;yield return null;}
                lowest=Mathf.Min(lowest,c.Mana);
                float paid=before-lowest;
                if(caster.Casts>casts+1 || paid>caster.Cost(fire)+.6f)doubles++;
                if(ok && caster.Casts==casts+1 && Mathf.Abs(paid-caster.Cost(fire))<.6f)good++;
                lines.Add($"{(two?"two hands":"one hand")}: press {ok} ({caster.LastResult}), committed {caster.Casts-casts}, paid {paid:F1} of {caster.Cost(fire):F1}, hit {mob.Life.CurrentHealth<life}, manifestation {ctx.manifestation}, conductivity {ctx.conductivity:P0}, hand {ctx.hand}");
            }
        }
        foreach(var l in lines)Data("CAST "+l);
        Ok(good==tries && doubles==0,$"[A11] six Fireballs through the staff, one- and two-handed: each billed exactly once ({good}/{tries}, {doubles} double)");
        Ok(seen.Count>=2,$"[A11] the grip changes the cast ({string.Join(", ",seen)})");
        grip.Request(HandGrip.Hand.Off);foreach(var _ in TrialWait.Until(()=>!grip.Busy,3f))yield return null;
        foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
        if(c.Weapon!=exSword){int i=bag.items.FindIndex(x=>x.definition==exSword);if(i>=0)bag.Equip(i,GearSlot.MainHand);foreach(var _ in TrialWait.Until(()=>!grip.Busy,3f))yield return null;}
        Object.Destroy(mob.gameObject);
    }

    // ---- A12-A15: fights, telegraphs, posture, an execution ---------------------------------------------------------
    static readonly MethodInfo launch=typeof(MonsterBrain).GetMethod("Launch",BindingFlags.NonPublic|BindingFlags.Instance);
    static IEnumerator<object> ExFights()
    {
        var at=OpenFloor(out float yaw);Feet(at);p.transform.rotation=Quaternion.Euler(0,yaw,0);
        foreach(var _ in Wait(.4f))yield return null;
        // A12: a low target and a larger one, struck by the player's own swings.
        var report=new List<string>();bool lowHit=false,bigHit=false;
        foreach(var tribe in new[]{"Hound","Brute"})
        {
            var m=Make(tribe,p.transform.position+p.transform.forward*1.4f,-p.transform.forward);
            yield return null;yield return null;
            m.enabled=false;m.Life.ConfigureState(5000,5000,false);
            m.transform.position=p.transform.position+p.transform.forward*(m.Size+.55f);Physics.SyncTransforms();
            foreach(var _ in Wait(.3f))yield return null;
            int life=m.Life.CurrentHealth,swings=0;
            for(int k=0;k<3;k++)
            {
                foreach(var _ in TrialWait.Until(()=>c.CanInteract,2f))yield return null;
                if(c.Request(false))swings++;
                foreach(var _ in Wait(.9f))yield return null;
            }
            bool hit=m.Life.CurrentHealth<life && KillCredit.PlayerDamage(m)>0;
            report.Add($"{tribe} (size {m.Size:F2}): {swings} swings, {life-m.Life.CurrentHealth} damage, player damage on record {KillCredit.PlayerDamage(m)}");
            if(tribe=="Hound")lowHit=hit;else bigHit=hit;
            Object.Destroy(m.gameObject);
            foreach(var _ in Wait(.3f))yield return null;
        }
        foreach(var r in report)Data("FIGHT "+r);
        Ok(lowHit,"[A12] the sword's swings land on a low target (Hollow Hound): "+report[0]);
        Ok(bigHit,"[A12] and on a larger opponent (Brute): "+report[1]);
        // A13: one blockable heavy and one unblockable wind-up.
        var brute=Make("Brute",p.transform.position+p.transform.forward*3f,-p.transform.forward);
        var hound=Make("Hound",p.transform.position+p.transform.forward*3f+p.transform.right*2.5f,-p.transform.forward);
        yield return null;yield return null;yield return null;
        var heavy=brute.data.attacks.Where(a=>a.defense!=Defense.None).OrderByDescending(a=>a.damage).First();
        Data("FIGHT Brute attacks: "+string.Join(", ",brute.data.attacks.Select(a=>a.id+" "+a.damage+" "+a.defense)));
        var lunge=hound.data.attacks.FirstOrDefault(a=>a.id=="Lunge")??hound.data.attacks.First();
        bool heavyGlow=false,lungeGlow=false;
        brute.enabled=false;launch.Invoke(brute,new object[]{heavy});brute.enabled=true;
        for(float end=Time.time+heavy.startup*.8f;Time.time<end;){heavyGlow|=UnblockableGlow.Glowing(brute);yield return null;}
        Object.Destroy(brute.gameObject);
        hound.enabled=false;launch.Invoke(hound,new object[]{lunge});hound.enabled=true;
        for(float end=Time.time+lunge.startup*.8f;Time.time<end;){lungeGlow|=UnblockableGlow.Glowing(hound);yield return null;}
        Object.Destroy(hound.gameObject);
        Ok(!heavyGlow && lungeGlow,$"[A13] the Brute's heavy '{heavy.id}' reads as blockable (no crimson, {heavyGlow}); the Hound's '{lunge.id}' wind-up glows crimson ({lungeGlow})");
        foreach(var _ in Wait(.5f))yield return null;
        // A14: break posture and let one opening expire.
        var scav=Make("Scavenger",p.transform.position+p.transform.forward*1.8f,-p.transform.forward);
        yield return null;yield return null;
        scav.enabled=false;scav.Life.ConfigureState(3000,3000,false);
        scav.posture.Add(scav.posture.maximum+1,scav.transform.position);
        foreach(var _ in Wait(.3f))yield return null;
        bool broke=scav.posture.Broken,marked=ExecutionMark.Marked(scav);float until=scav.posture.Until;
        foreach(var _ in TrialWait.Until(()=>!scav.posture.Broken,Mathf.Max(1,until-Time.time)+3))yield return null;
        foreach(var _ in Wait(.3f))yield return null;
        bool expired=!scav.posture.Broken && !ExecutionMark.Marked(scav) && c.Finishable()==null;
        Ok(broke && marked && expired,$"[A14] posture breaks (skull {marked}) and the opening expires untaken ({(expired?"closed":"still open")} after {until:F1})");
        Object.Destroy(scav.gameObject);
        // A15: execute a creature healthy enough to survive.
        var tough=Make("Scavenger",p.transform.position+p.transform.forward*(.55f+.6f),-p.transform.forward);
        yield return null;yield return null;
        tough.enabled=false;tough.Life.ConfigureState(4000,4000,false);
        tough.transform.position=p.transform.position+p.transform.forward*(.55f+tough.Size);Physics.SyncTransforms();
        tough.posture.Add(tough.posture.maximum+1,tough.transform.position);
        foreach(var _ in Wait(.3f))yield return null;
        bool skull=ExecutionMark.Marked(tough);
        // As a player would: press once the opening is offered and the hands are free (the previous step can leave a recovery).
        foreach(var _ in TrialWait.Until(()=>c.CanInteract && c.Finishable()!=null,2f))yield return null;
        Data($"EXEC offered {(c.Finishable()!=null)}, can act {c.CanInteract}, phase {c.Phase}, distance {Vector3.Distance(p.transform.position,tough.transform.position):F2}");
        bool begun=c.Execute();
        float from=c.ImmuneFrom;bool immuneDuring=c.ExecutionImmune;
        foreach(var _ in TrialWait.Until(()=>c.Attack==null || c.Attack.context!=AttackContext.Execution,6f))yield return null;
        float window=c.ImmuneTo-from;
        var variant=ExecutionVariants.For(c.Weapon,c.HeldTwoHanded,c.Shielded,tough.Physique);
        float done=Time.time;
        foreach(var _ in TrialWait.Until(()=>c.CanInteract,3f))yield return null;
        float ready=Time.time-done;
        bool back=c.CanInteract && !c.ExecutionImmune && ExecutionLedger.Holder(tough)==null;
        Data($"EXEC back to combat {ready:F2} s after the strike ended (phase {c.Phase})");
        Ok(skull && begun && c.LastEnd==ExecutionEnd.Completed && c.ExecutionLanded && !tough.Life.IsDead && c.LastExecutionDamage>0,$"[A15] the skull shows ({skull}); begun {begun}; the execution completes on a survivor: {c.LastExecutionDamage} critical damage, {tough.Life.CurrentHealth}/4000 left");
        Ok(immuneDuring && window>0 && window<4 && back,$"[A15] immunity exactly while executing ({window:F2} s, from commitment to completion), then back to combat (can act {c.CanInteract}, immune {c.ExecutionImmune}); variant for the sword: {variant}");
        Object.Destroy(tough.gameObject);
        // R1.26: a low target executed as well (the Hollow Hound).
        foreach(var _ in Wait(.5f))yield return null;
        var low=Make("Hound",p.transform.position+p.transform.forward*1.2f,-p.transform.forward);
        yield return null;yield return null;
        low.enabled=false;low.Life.ConfigureState(4000,4000,false);
        low.transform.position=p.transform.position+p.transform.forward*(.55f+low.Size);Physics.SyncTransforms();
        low.posture.Add(low.posture.maximum+1,low.transform.position);
        foreach(var _ in Wait(.3f))yield return null;
        foreach(var _ in TrialWait.Until(()=>c.CanInteract && c.Finishable()!=null,2f))yield return null;
        bool lowSkull=ExecutionMark.Marked(low),lowBegun=c.Execute();
        foreach(var _ in TrialWait.Until(()=>c.Attack==null || c.Attack.context!=AttackContext.Execution,6f))yield return null;
        var lowVariant=ExecutionVariants.For(c.Weapon,c.HeldTwoHanded,c.Shielded,low.Physique);
        Ok(lowSkull && lowBegun && c.LastEnd==ExecutionEnd.Completed && c.ExecutionLanded && c.LastExecutionDamage>0,$"[A15][R1.26] a low target (Hollow Hound, size {low.Size:F2}) is executed too: skull {lowSkull}, begun {lowBegun}, landed {c.ExecutionLanded}, {c.LastEnd}, {c.LastExecutionDamage} damage, variant {lowVariant}");
        Object.Destroy(low.gameObject);
    }

    // ---- A16: a stair, a branch, backtracking, boss territory; the stair report -------------------------------------
    static IEnumerator<object> ExStairs()
    {
        var w=KistaWorld.Live;var plan=w.plan;var rooms=w.Rooms;
        int Degree(int i)=>plan.ways.Count(x=>x.a==i || x.b==i);
        var descents=plan.ways.Select((x,i)=>(x,i)).Where(t=>Mathf.Abs(plan.rooms[t.x.a].center.y-plan.rooms[t.x.b].center.y)>=1.5f).ToList();
        int complete=0,onward=0;var lines=new List<string>();
        foreach(var (x,_) in descents)
        {
            int hi=plan.rooms[x.a].center.y>plan.rooms[x.b].center.y?x.a:x.b,lo=hi==x.a?x.b:x.a;
            var path=new NavMeshPath();
            bool ok=NavMesh.CalculatePath(Ground(rooms[hi].position),Ground(rooms[lo].position),NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
            if(ok)complete++;
            if(Degree(lo)>1)onward++;
            lines.Add($"{x.id} {x.style}: {plan.rooms[hi].id} ({plan.rooms[hi].center.y:F1}) -> {plan.rooms[lo].id} ({plan.rooms[lo].center.y:F1}), path {(ok?"complete":path.status.ToString())}, lower room has {Degree(lo)} ways");
        }
        foreach(var l in lines)Data("STAIR "+l);
        Ok(descents.Count>0 && complete==descents.Count,$"[A16] every change of level between rooms has a complete walkable way ({complete}/{descents.Count}; {onward} lead on to further ways)");
        // Walk one descent with the real controller, corner to corner.
        float Rise(KistaPlan.Way x)=>Mathf.Abs(plan.rooms[x.a].center.y-plan.rooms[x.b].center.y);
        var walk=descents.Where(t=>t.x.style=="Stairs").Select(t=>t.x).OrderByDescending(Rise).FirstOrDefault()??descents.Select(t=>t.x).OrderByDescending(Rise).FirstOrDefault();
        if(walk!=null)
        {
            int hi=plan.rooms[walk.a].center.y>plan.rooms[walk.b].center.y?walk.a:walk.b,lo=hi==walk.a?walk.b:walk.a;
            var path=new NavMeshPath();NavMesh.CalculatePath(Ground(rooms[hi].position),Ground(rooms[lo].position),NavMesh.AllAreas,path);
            Feet(path.corners.Length>0?path.corners[0]+Vector3.up*.05f:Ground(rooms[hi].position));
            float y0=p.transform.position.y;int k=1;float stuck=0;var last=p.transform.position;
            for(float end=Time.time+60;Time.time<end && k<path.corners.Length;)
            {
                var to=Flat(path.corners[k]-p.transform.position);
                if(to.magnitude<.6f){k++;continue;}
                p.transform.rotation=Quaternion.LookRotation(to.normalized);
                pad.MoveInput(new Vector2(0,1));
                yield return null;
                if(Flat(p.transform.position-last).magnitude<.002f)stuck+=Time.deltaTime;else stuck=0;
                last=p.transform.position;
                if(stuck>3)break;
            }
            Still();
            float drop=y0-p.transform.position.y;
            float planned=path.corners.Length>1?path.corners[0].y-path.corners[^1].y:0;
            Ok(k>=path.corners.Length && drop>1.2f && drop>planned-.5f,$"[A16] the player walks the {walk.style} way {walk.id} ({plan.rooms[hi].id} to {plan.rooms[lo].id}) down on foot with the real controller ({k}/{path.corners.Length} corners, {drop:F2} m lower of {planned:F2} planned, stuck {stuck:F1} s)");
        }
        // A branch, backtracking and boss territory.
        int branch=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>Degree(i)>=3).DefaultIfEmpty(-1).First();
        bool there=false,backAgain=false;
        if(branch>=0)
        {
            var p1=new NavMeshPath();var p2=new NavMeshPath();
            there=NavMesh.CalculatePath(Ground(rooms[0].position),Ground(rooms[branch].position),NavMesh.AllAreas,p1) && p1.status==NavMeshPathStatus.PathComplete;
            backAgain=NavMesh.CalculatePath(Ground(rooms[branch].position),Ground(rooms[0].position),NavMesh.AllAreas,p2) && p2.status==NavMeshPathStatus.PathComplete;
        }
        Ok(branch>=0 && there && backAgain,$"[A16] a branching room ({(branch>=0?plan.rooms[branch].id+" with "+Degree(branch)+" ways":"none")}) is reached from the entrance and the way back is open");
        int deepest=Enumerable.Range(0,plan.rooms.Count).OrderByDescending(i=>plan.rooms[i].depth).First();
        int bossRoom=plan.boss>=0?plan.boss:deepest;
        var pb=new NavMeshPath();
        bool boss=NavMesh.CalculatePath(Ground(rooms[0].position),Ground(rooms[bossRoom].position),NavMesh.AllAreas,pb) && pb.status==NavMeshPathStatus.PathComplete;
        Ok(boss,$"[A16] boss territory is reachable on foot ({(plan.boss>=0?"boss room":"deepest room")} {plan.rooms[bossRoom].id}, depth {plan.rooms[bossRoom].depth:F2}, {plan.rooms[bossRoom].center.y:F1} m)");
        // The stair the person reported: the Gallery's spiral stair. Where does it go?
        var galleries=Enumerable.Range(0,plan.rooms.Count).Where(i=>plan.rooms[i].theme=="Gallery").ToList();
        foreach(int g in galleries)
        {
            var room=rooms[g];
            // The undercroft floor sits 3.6 m under the gallery floor, 6 m along the room's x axis.
            var bottom=room.TransformPoint(new Vector3(6,-3.6f,0));
            bool onMesh=NavMesh.SamplePosition(bottom,out var bh,1.5f,NavMesh.AllAreas);
            var up=new NavMeshPath();
            bool fromGallery=onMesh && NavMesh.CalculatePath(Ground(room.position),bh.position,NavMesh.AllAreas,up) && up.status==NavMeshPathStatus.PathComplete;
            int elsewhere=0;
            for(int r=0;r<plan.rooms.Count;r++)
            {
                if(r==g)continue;
                var q=new NavMeshPath();
                if(onMesh && NavMesh.CalculatePath(bh.position,Ground(rooms[r].position),NavMesh.AllAreas,q) && q.status==NavMeshPathStatus.PathComplete)
                {
                    // Count only ways that do not climb back through the gallery itself.
                    bool viaGallery=q.corners.Any(cn=>(cn-room.position).sqrMagnitude<(plan.rooms[g].width*plan.rooms[g].width+plan.rooms[g].length*plan.rooms[g].length)*.25f && cn.y>bottom.y+2);
                    if(!viaGallery)elsewhere++;
                }
            }
            var shard=w.GetComponentsInChildren<LootItem>(true).FirstOrDefault(l=>l.name.StartsWith(plan.rooms[g].id+".hidden.shard"));
            Data($"STAIR spiral in {plan.rooms[g].id} (Gallery, depth {plan.rooms[g].depth:F2}): bottom on the walkable mesh {onMesh}, reachable down the spiral {fromGallery}, rooms reachable from the bottom without climbing back {elsewhere}, cache {(shard?shard.name:"none")}");
            Ok(onMesh && fromGallery && elsewhere>0,$"[A16] the Gallery's spiral stair in {plan.rooms[g].id} leads to a deeper level with a way on (reached {fromGallery}; onward rooms {elsewhere}): the person reports it ends in a closed square");
        }
        if(galleries.Count==0)Data("STAIR no Gallery (spiral stair) on this seed's day-1 plan");
    }

    // ---- A17: light along the route ----------------------------------------------------------------------------------
    static IEnumerator<object> ExLight()
    {
        var w=KistaWorld.Live;var plan=w.plan;var rooms=w.Rooms;
        int deepest=Enumerable.Range(0,plan.rooms.Count).OrderByDescending(i=>plan.rooms[i].depth).First();
        var path=new NavMeshPath();
        NavMesh.CalculatePath(Ground(rooms[0].position),Ground(rooms[deepest].position),NavMesh.AllAreas,path);
        var pts=new List<Vector3>();
        for(int i=1;i<path.corners.Length;i++){var a=path.corners[i-1];var b=path.corners[i];int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/6));for(int k=0;k<n;k++)pts.Add(Vector3.Lerp(a,b,(float)k/n));}
        var lum=new List<float>();float worst=1;int at=-1;
        for(int i=0;i<pts.Count;i++)
        {
            Feet(pts[i]+Vector3.up*.05f);
            var next=i+1<pts.Count?pts[i+1]:rooms[deepest].position;
            var dir=Flat(next-pts[i]);if(dir.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(dir);
            yield return null;yield return null;
            lum.Add(Seen(p.playerCamera));
            if(i>0 && lum[i-1]>.01f){float ratio=lum[i]/lum[i-1];if(ratio<worst){worst=ratio;at=i;}}
        }
        Data($"LIGHT route of {pts.Count} samples to {plan.rooms[deepest].id}: {string.Join(" ",lum.Select(v=>v.ToString("F3")))}");
        var lights=Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        Data($"LIGHT {lights.Length} lights, {lights.Count(l=>l.shadows!=LightShadows.None)} casting shadows, ambient {RenderSettings.ambientIntensity:F2}, fog {RenderSettings.fog}");
        Ok(pts.Count>3 && worst>.5f,$"[A17] light changes gradually along the route: the largest drop between samples 6 m apart keeps {worst:P0} of the light (sample {at}); lighting sections 24-25");
        var vol=VolumetricShafts.Live;int shafts=vol?vol.Shafts:0,lit=vol?vol.ShaftsLit:0;
        Data($"LIGHT volumetric: {(vol?"live, enabled "+vol.enabled:"absent")}, {shafts} shafts built, {lit} lit now, {(vol?vol.Glows:0)} glows, hour {DayClock.Hour:F1}");
        Ok(shafts>0,$"[A17] volumetric light shafts present in the generated ruins ({shafts}); section 25");
    }

    // ---- A18: tripwires -----------------------------------------------------------------------------------------------
    static IEnumerable<object> Across(Tripwire t,float from,float to,float lift)
    {
        float floor=t.WireY-TrapTuning.Live.wireHeight;
        int steps=Mathf.CeilToInt(Mathf.Abs(to-from)/.1f);
        fpc.enabled=false;
        for(int i=0;i<=steps;i++){var at=Vector3.Lerp(t.a,t.b,.5f)+t.Normal*Mathf.Lerp(from,to,(float)i/steps);at.y=floor+lift;Feet(at);yield return null;}
        fpc.enabled=true;
    }
    static IEnumerator<object> ExWires()
    {
        var dir=TrapDirector.Live;
        var wires=dir?dir.Placed.OfType<Tripwire>().Where(t=>t && t.Live).OrderBy(t=>t.id).ToList():new List<Tripwire>();
        Data($"TRAPS day 1: {(dir?dir.Placed.Count:0)} placed ({string.Join(", ",dir?dir.Placed.Where(t=>t).GroupBy(t=>t.Kind).Select(g=>g.Key+" "+g.Count()):new string[0])})");
        Ok(wires.Count>=2,$"[A18] ordinary generation armed at least two tripwires on seed {exSeed} ({wires.Count})");
        if(wires.Count==0)yield break;
        var first=wires[0];
        // Spot it: the glinting cord is in view from the passage before the player is on it.
        var stand=Vector3.Lerp(first.a,first.b,.5f)-first.Normal*3+Vector3.down*TrapTuning.Live.wireHeight;
        Feet(stand);p.transform.rotation=Quaternion.LookRotation(Flat(first.Mid-stand));
        yield return null;yield return null;
        // The player looks down at it as anyone would (the cord lies near the floor; on a slope or stair it can be below a
        // level view's lower edge): the camera is turned on the cord for the reading only and put back the same frame.
        var cam=p.playerCamera;bool inView=false;float down=0;
        if(cam){var keep=cam.transform.rotation;var look=first.Mid-cam.transform.position;down=Vector3.Angle(Flat(look),look);
            cam.transform.rotation=Quaternion.LookRotation(look);var vp=cam.WorldToViewportPoint(first.Mid);cam.transform.rotation=keep;
            inView=vp.z>0 && vp.x>0 && vp.x<1 && vp.y>0 && vp.y<1 && down<70 && TrapAnchors.Sight(cam.transform.position,first.Mid);}
        Data($"WIRE {first.id}: looked {down:F0} degrees down at it from 3 m, line of sight {(cam && TrapAnchors.Sight(cam.transform.position,first.Mid))}, eye {(cam?cam.transform.position:Vector3.zero):F2}, cord {first.Mid:F2}");
        Feet(first.Slack.transform.position-first.Along*(first.Slack==first.anchorA?-1:1)*.9f+Vector3.down*TrapTuning.Live.wireHeight);
        string verb=first.Slack.Verb(p);bool off=first.Slack.Use(p);
        foreach(var x in Across(first,-1.6f,1.6f,.02f))yield return x;
        Ok(inView && off && first.State==TrapState.Disabled && first.Trips==0 && first.Discovered,$"[A18] {first.id}: the cord is in view from 3 m ({inView}), disarmed at its slack peg (\"{verb}\"), discovered ({first.Discovered}), and walking through does nothing");
        if(wires.Count<2)yield break;
        var second=wires[1];
        hp.ConfigureState(400,400,false);int before=hp.CurrentHealth;
        foreach(var x in Across(second,-1.6f,.4f,.02f))yield return x;
        var drop=new Vector3(second.Drop.x,second.WireY-TrapTuning.Live.wireHeight+.02f,second.Drop.z);
        for(float t=0;t<3;t+=Time.deltaTime){Feet(drop);yield return null;}
        Ok(second.State==TrapState.Triggered && second.TrippedBy=="player",$"[A18] {second.id} ({second.payload}): walked into deliberately, it trips (by {second.TrippedBy}); {before-hp.CurrentHealth} damage taken");
    }

    // ---- A19: a concealed spike pit -----------------------------------------------------------------------------------
    static IEnumerator<object> ExPit()
    {
        var dir=TrapDirector.Live;
        var pits=dir?dir.Placed.OfType<SpikePit>().Where(t=>t && t.Live).OrderBy(t=>t.id).ToList():new List<SpikePit>();
        Data($"PIT live pits: {string.Join(", ",pits.Select(t=>t.id+(t.ladder?" (ladder)":" (no ladder)")))}");
        var pit=pits.FirstOrDefault(t=>t.ladder);
        Ok(pit,$"[A19] ordinary generation placed a concealed spike pit on seed {exSeed} ({(pit?pit.id+", clues "+string.Join("+",pit.clues):"none")})");
        if(!pit)yield break;
        var top=pit.transform.position;
        // Expose it with what the player carries: a heavy thing set down on the cover from the rim.
        var def=exStaff.worldPrefab?exStaff:Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.worldPrefab);
        Feet(pit.ladder.TopExit+(pit.ladder.TopExit-top).normalized*1.2f);
        var weight=Object.Instantiate(def.worldPrefab,top+Vector3.up*.5f,Quaternion.identity).GetComponent<LootItem>();weight.SetData(def.Create());
        weight.quantity=Mathf.Max(1,Mathf.CeilToInt(pit.threshold/Mathf.Max(.1f,weight.weight*TrapWeight.ItemScale))+1);
        foreach(var _ in Wait(pit.crack+2))yield return null;
        Ok(pit.State==TrapState.Exposed && pit.LastBy=="item",$"[A19] a thing set down on the cover from the rim exposes {pit.id} (state {pit.State}, by {pit.LastBy})");
        Object.Destroy(weight.gameObject);
        // A survivable fall and the way out: its group re-covers it, the player steps on it.
        dir.CoverPit(pit,"Scavenger",out _);pit.owner="";pit.threshold=TrapTuning.Live.weakCover;
        hp.ConfigureState(100,100,false);
        Feet(top+Vector3.up*.05f);
        foreach(var _ in Wait(pit.crack+2.5f))yield return null;
        float feet=TrapWeight.Feet(hp);
        bool fell=feet<pit.FloorY-1;bool alive=!hp.IsDead;
        bool climb=fpc.BeginClimb(pit.ladder,false);fpc.ClimbAxisOverride=1;
        for(float t=0;t<8 && fpc.Climbing;t+=Time.deltaTime)yield return null;
        fpc.ClimbAxisOverride=null;
        foreach(var _ in Frames(5))yield return null;
        bool outside=TrapWeight.Feet(hp)>pit.FloorY-.15f && TrapAnchors.Walk(p.transform.position,pit.transform.parent.position,2);
        Ok(fell && alive && climb && outside,$"[A19] the player falls in ({feet-pit.FloorY:F2} m), survives ({hp.CurrentHealth}/100) and climbs out by the ladder onto walkable floor ({outside})");
        hp.ConfigureState(400,400,false);
    }

    // ---- A20: roaming -------------------------------------------------------------------------------------------------
    static IEnumerator<object> ExRoam()
    {
        var w=KistaWorld.Live;var rooms=w.Rooms;
        Feet(CaravanSpot());
        int Room(Vector3 x){int best=-1;float d=float.MaxValue;for(int i=0;i<rooms.Length;i++){float e=(rooms[i].position-x).sqrMagnitude;if(e<d){d=e;best=i;}}return best;}
        var start=new Dictionary<MonsterBrain,int>();
        foreach(var m in MonsterBrain.Living)if(m && m.isActiveAndEnabled && !m.Life.IsDead)start[m]=Room(m.transform.position);
        var moved=new HashSet<MonsterBrain>();var crossings=new List<string>();
        for(float end=Time.time+90;Time.time<end && moved.Count<2;)
        {
            foreach(var kv in start)if(kv.Key && !kv.Key.Life.IsDead){int now=Room(kv.Key.transform.position);if(now!=kv.Value && moved.Add(kv.Key))crossings.Add($"{kv.Key.data.name} {w.plan.rooms[kv.Value].id}->{w.plan.rooms[now].id}");}
            yield return null;
        }
        Ok(start.Count>0 && moved.Count>0,$"[A20] with the player at the caravan, creatures roam between rooms ({moved.Count} of {start.Count} crossed in 90 s: {string.Join(", ",crossings)})");
    }

    // ---- A21, A22: the harvest rule -----------------------------------------------------------------------------------
    static IEnumerator<object> ExHarvest()
    {
        var at=OpenFloor(out float yaw);
        var results=new List<string>();bool okA=false,okB=false;
        // The rule is tested on a quiet floor: by now (after A20's night) roaming creatures can reach the open floor and hit the
        // player mid-carve, which breaks the carve off (QC408 seed 3). The bystanders are stilled for the test and woken after.
        var hushed=Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None).Where(m=>m && m.enabled && (m.transform.position-at).sqrMagnitude<50*50).ToList();
        foreach(var m in hushed)m.enabled=false;
        Data($"HARVEST {hushed.Count} bystanders within 50 m stilled for the test");
        foreach(bool playerFirst in new[]{false,true})
        {
            float hp0=hp.CurrentHealth;
            Feet(at);p.transform.rotation=Quaternion.Euler(0,yaw,0);
            var brute=Make("Brute",at+p.transform.forward*8,-p.transform.forward);
            var prey=Make("Scavenger",at+p.transform.forward*5,p.transform.forward);
            yield return null;yield return null;
            brute.enabled=false;prey.Life.ConfigureState(24,24,false);
            if(playerFirst)prey.Life.ReceiveHit(new CombatImpact(p.transform,prey.Center,"Test","Box",3,0,0));
            yield return null;
            // The prey's own brain stays on: its death (and the body it leaves) is its own code's work.
            prey.Life.ReceiveHit(new CombatImpact(brute.transform,prey.Center,"Bite","Strike",prey.Life.CurrentHealth+5,0,0));
            foreach(var _ in Wait(3.2f))yield return null;
            var carve=prey.GetComponent<Carvable>();bool can=carve && carve.CanCarve;
            int credited=KillCredit.Credited;var right0=KillCredit.Of(prey);bool elig=right0 && right0.Eligible;int pdmg=right0?right0.playerDamage:0;
            int loot=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Length;
            bool began=false,again=false;
            if(carve)
            {
                Feet(Ground(prey.transform.position-prey.transform.forward*1.1f));
                p.transform.rotation=Quaternion.LookRotation(Flat(prey.transform.position-p.transform.position));
                foreach(var _ in Wait(.4f))yield return null;
                began=carve.Begin(p);
                for(float until=Time.time+prey.data.carveSeconds+1.5f;Time.time<until && carve && carve.CanCarve;)yield return null;
                foreach(var _ in Wait(.3f))yield return null;
                again=carve && carve.Begin(p);
            }
            int gained=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Length-loot;
            var right=KillCredit.Of(prey);
            results.Add($"{(playerFirst?"player hit first":"untouched")}: eligible before the carve {elig}, player damage {pdmg}, after {(right?right.playerDamage+(right.Eligible?" eligible":" spent"):"no record")}, CanCarve {can}, carved {began}, items {gained}, second carve {again}, player hurt meanwhile {hp0-hp.CurrentHealth:0}");
            if(playerFirst)okB=elig && pdmg>0 && can && began && gained>0 && !again;else okA=!elig && !can && !began && gained==0;
            Object.Destroy(brute.gameObject);if(prey)Object.Destroy(prey.gameObject);
            foreach(var l in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(l && (l.transform.position-at).sqrMagnitude<400 && !bag.items.Any(i=>i==l.GetData()))Object.Destroy(l.gameObject);
            foreach(var _ in Wait(.5f))yield return null;
        }
        foreach(var m in hushed)if(m)m.enabled=true;
        foreach(var r in results)Data("HARVEST "+r);
        Ok(okA,"[A21] a monster kills an untouched creature: no harvest, so nothing that could count toward the quota: "+results[0]);
        Ok(okB,"[A22] after player damage, the harvest happens exactly once (the second carve is refused): "+results[1]);
    }

    // ---- A23-A26: a wound, heavy loot, critical health, the Hound, the bandage ---------------------------------------
    static IEnumerator<object> ExWounds()
    {
        InjuryDirector.Ensure();InjuryDirector.Equip(p.gameObject);
        var status=StatusBearer.Of(p.transform);var trail=BloodTrail.Of(p.transform);var state=InjuryState.Of(p.transform);
        var at=OpenFloor(out float yaw);
        hp.ConfigureState(100,100,false);status.Cleanse();
        IEnumerable<object> Walk(float secs,List<float> into,float turn=0)
        {
            Feet(at);p.transform.rotation=Quaternion.Euler(0,yaw+turn,0);
            foreach(var _ in Wait(.3f))yield return null;
            var a=p.transform.position;float t0=Time.time;pad.MoveInput(new Vector2(0,1));
            for(float end=Time.time+secs;Time.time<end;)yield return null;
            into.Add(Flat(p.transform.position-a).magnitude/Mathf.Max(.01f,Time.time-t0));Still();
        }
        var sp=new List<float>();
        // Speeds at full health: light, then loaded (the load penalty alone).
        foreach(var x in Walk(1.2f,sp))yield return x;float light=sp[^1];
        var heavyDef=Resources.LoadAll<ItemDefinition>("Loadout").Where(d=>d.weight>=2 && d.stackLimit<=1).OrderByDescending(d=>d.weight).FirstOrDefault();
        var added=new List<ItemDefinition>();
        while(heavyDef && bag.currentWeight+heavyDef.weight<=bag.MaxWeight && added.Count<30){if(!bag.AddItem(heavyDef.Create()))break;added.Add(heavyDef);}
        foreach(var x in Walk(1.2f,sp))yield return x;float loaded=sp[^1];
        // A23: a wound that leaves evidence.
        status.Give(StatusKind.Bleeding,10);status.Give(StatusKind.Bleeding,10);
        int drops0=trail.Drops,recs0=ScentLedger.All.Count;
        foreach(var x in Walk(2.5f,sp))yield return x;
        Ok(trail.Drops>drops0 && ScentLedger.All.Count>recs0,$"[A23] a bleeding wound leaves blood and scent as the player moves ({trail.Drops-drops0} drops, {ScentLedger.All.Count-recs0} scent records)");
        // Critical health with the load still on (the bleeding is stopped first so it cannot finish the player).
        status.Clear(StatusKind.Bleeding);
        hp.ConfigureState(100,8,false);
        foreach(var _ in Wait(1.5f))yield return null;
        state.Evaluate();
        var hb=Object.FindAnyObjectByType<Heartbeat>();var vig=Object.FindAnyObjectByType<InjuryVignette>();
        float roll=0;
        Feet(at);p.transform.rotation=Quaternion.Euler(0,yaw,0);
        var a0=p.transform.position;float t1=Time.time;pad.MoveInput(new Vector2(0,1));
        for(float end=Time.time+1.5f;Time.time<end;){if(p.playerCamera)roll=Mathf.Max(roll,Mathf.Abs(Mathf.DeltaAngle(0,p.playerCamera.transform.eulerAngles.z)));yield return null;}
        float hurt=Flat(p.transform.position-a0).magnitude/Mathf.Max(.01f,Time.time-t1);
        Still();
        var hands=CastingContext.HandsOf(c);
        Data($"WOUND speeds at full health: light {light:F2}, loaded {loaded:F2} m/s (weight {bag.currentWeight:F0}/{bag.MaxWeight:F0}, {added.Count} x {(heavyDef?heavyDef.name:"none")}); critical and loaded {hurt:F2} m/s; health {hp.CurrentHealth}/100, band {state.Band}, limp {state.Limp:F2}, guard {state.Guard:F2}, red {state.Red:F2}, move factor {state.MoveFactor:F2}; heartbeat {(hb?hb.State+" "+hb.TargetBpm.ToString("F0")+" bpm":"none")}; vignette {(vig?vig.Total.ToString("F2"):"none")}; {Cam()}; hands [{hands}]");
        Ok((bag.currentWeight>=bag.MaxWeight*.8f || heavyDef && bag.currentWeight+heavyDef.weight>bag.MaxWeight) && !hp.IsDead && hp.HealthPercent<=.1f && state.Band!=InjuryBand.Healthy,$"[A23] heavy loot carried ({bag.currentWeight:F0}/{bag.MaxWeight:F0}) and critical health entered ({hp.CurrentHealth}/100, band {state.Band})");
        Ok(state.Limp>0 && loaded<light && hurt<loaded,$"[A24] the limp ({state.Limp:F2}) and the load penalty stack: light {light:F2}, loaded {loaded:F2}, loaded and critical {hurt:F2} m/s");
        Ok(hb && hb.State==Heartbeat.Mode.Beating && hb.TargetBpm>=125,$"[A24] the heartbeat runs at the critical rate ({(hb?hb.State+" "+hb.TargetBpm.ToString("F0"):"none")} bpm)");
        Ok(vig && vig.Total>0,$"[A24] the peripheral red is up ({(vig?vig.Total:0):F2})");
        Ok(roll<.5f,$"[A24] the camera stays level while wounded and loaded (max roll {roll:F2} deg)");
        Ok(state.Guard>0,$"[A24] hand use changes under injury: the free-hand guard is {state.Guard:F2} (hands [{hands}])");
        // A25: a Hound investigates the trail.
        hp.ConfigureState(9000,9000,false);
        status.Give(StatusKind.Bleeding,10);status.Give(StatusKind.Bleeding,10);status.Give(StatusKind.Bleeding,10);
        bool scentWas=MonsterBrain.Scenting;MonsterBrain.Scenting=true;MonsterBrain.ScentSteps=0;
        Feet(at);p.transform.rotation=Quaternion.Euler(0,yaw,0);
        var hound=Make("Hound",p.transform.position+p.transform.forward*6,-p.transform.forward);
        for(int i=0;i<3;i++)yield return null;
        var wake=hound.transform.position+Vector3.up*hound.Size;
        hound.Life.ReceiveHit(new CombatImpact(p.transform,wake,"Wake","trial",1,0,0,null,(wake-p.transform.position).normalized));
        for(float t=Time.time+1;Time.time<t;)yield return null;
        AbilityCaster.Veil(p.transform.position,60,30);
        var start=p.transform.position;var corner=start-p.transform.forward*7;var goal=corner+p.transform.right*7;
        for(float t=0;t<4;t+=Time.deltaTime){p.transform.position=t<2?Vector3.Lerp(start,corner,t/2):Vector3.Lerp(corner,goal,(t-2)/2);hp.ConfigureState(9000,9000,false);yield return null;}
        for(float t=Time.time+8;Time.time<t;){hp.ConfigureState(9000,9000,false);yield return null;}
        float houndEnd=hound?Flat(hound.transform.position-p.transform.position).magnitude:99;
        Ok(MonsterBrain.ScentSteps>0,$"[A25] a Hound investigates the blood trail out of sight ({MonsterBrain.ScentSteps} scent steps, ends {houndEnd:F1} m away)");
        if(hound)Object.Destroy(hound.gameObject);
        // A26: bandage (a hand must be free: the staff goes to the pack), change route, shed the stack.
        foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
        int si=bag.items.FindIndex(i=>i.definition==exStaff && i.equipped);if(si>=0)bag.Unequip(si);
        foreach(var _ in TrialWait.Until(()=>!HandGrip.Of(p).Busy && c.CanInteract,3f))yield return null;
        hp.ConfigureState(100,40,false);
        bag.AddItem(Professions.Item(Professions.Bandage).Create(1));
        var dress=BandageAction.Of(c);
        bool began=dress.Begin(Professions.Bandage,out var said);
        foreach(var _ in Wait(InjuryTuning.Live.bandageSeconds+.6f))yield return null;
        int recsBefore=ScentLedger.All.Count;int dropsBefore=trail.Drops;
        foreach(var x in Walk(2f,sp,90))yield return x;
        bool stopped=trail.Drops==dropsBefore && !status.Has(StatusKind.Bleeding);
        bool kept=ScentLedger.All.Count>=recsBefore;
        Ok(began && dress.Completed>=1 && stopped && kept,$"[A26] the bandage ({said}) stops the bleeding: fresh deposits stop ({trail.Drops-dropsBefore} new), old evidence remains ({ScentLedger.All.Count}/{recsBefore} records)");
        hp.ConfigureState(100,100,false);foreach(var _ in Wait(1))yield return null;
        foreach(var x in Walk(1.2f,sp))yield return x;float before=sp[^1];
        foreach(var d in added){int i=bag.items.FindLastIndex(x=>x.definition==d && !x.equipped);if(i>=0)bag.Remove(i,1);}
        foreach(var x in Walk(1.2f,sp))yield return x;float shed=sp[^1];
        Ok(shed>before,$"[A26] shedding the heavy stack restores speed at the same health ({before:F2} -> {shed:F2} m/s; {bag.currentWeight:F0}/{bag.MaxWeight:F0} now)");
        // The predator can lose the trail: a fresh Hound where the old trail is, the player clean and gone another way.
        MonsterBrain.ScentSteps=0;
        var late=Make("Hound",at-Vector3.forward*10,Vector3.forward);
        for(int i=0;i<3;i++)yield return null;
        var wake2=late.transform.position+Vector3.up*late.Size;
        late.Life.ReceiveHit(new CombatImpact(p.transform,wake2,"Wake","trial",1,0,0,null,(wake2-p.transform.position).normalized));
        Feet(Ground(at+Quaternion.Euler(0,yaw+90,0)*Vector3.forward*25,10));
        for(float t=Time.time+8;Time.time<t;)yield return null;
        float lost=late?Flat(late.transform.position-p.transform.position).magnitude:99;
        Ok(lost>6,$"[A26] with no fresh blood the Hound does not find the player who changed route ({lost:F1} m away after 8 s)");
        if(late)Object.Destroy(late.gameObject);
        MonsterBrain.Scenting=scentWas;
        foreach(var _ in TrialWait.Until(()=>c.CanChangeGear,5f))yield return null;
        si=bag.items.FindIndex(i=>i.definition==exStaff);if(si>=0)bag.Equip(si,GearSlot.OffHand);
        foreach(var _ in TrialWait.Until(()=>!HandGrip.Of(p).Busy,3f))yield return null;
        hp.ConfigureState(400,400,false);
    }

    // ---- A27-A29: the night ------------------------------------------------------------------------------------------
    static int exDanger0,exQuota0;
    static IEnumerator<object> ExNight()
    {
        var w=KistaWorld.Live;var rm=RunManager.Instance;
        Feet(CaravanSpot());foreach(var _ in Wait(1))yield return null;
        int day0=rm.currentDay;exDanger0=rm.ExpeditionDangerLevel;exQuota0=rm.quotaTarget;
        int rooms0=w.plan.rooms.Count,ways0=w.plan.ways.Count;
        int alive0=MonsterBrain.Living.Count(m=>m && !m.Life.IsDead);
        var traps0=TrapMechanism.All.Where(t=>t).ToDictionary(t=>t.id,t=>t.State);
        hp.ConfigureState(400,200,false);int hp0=hp.CurrentHealth;
        if(AmbushDirector.Live==null){Ok(false,"[A27] no AmbushDirector in the ruins");yield break;}
        int n0=AmbushDirector.Live.NightsApplied;
        bool stayed=rm.StayOvernightAtCaravan();
        foreach(var _ in TrialWait.RealUntil(()=>AmbushDirector.Live && AmbushDirector.Live.NightsApplied>n0,60f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        for(float end=Time.time+75;Time.time<end && Object.FindObjectsByType<AmbushErrand>(FindObjectsInactive.Exclude).Length>0;)yield return null;
        w=KistaWorld.Live;Grab();
        string id=AmbushLedger.NightId(w.plan.expedition,w.plan.day);
        var rec=AmbushLedger.Get(id);
        int alive1=MonsterBrain.Living.Count(m=>m && !m.Life.IsDead);
        var changed=TrapMechanism.All.Where(t=>t && traps0.TryGetValue(t.id,out var s) && s!=t.State).Select(t=>t.id+" "+traps0[t.id]+"->"+t.State).ToList();
        if(rec!=null){Data("NIGHT before: "+rec.before);Data("NIGHT after:  "+rec.after);foreach(var l in rec.lines.Take(40))Data("NIGHT "+l);}
        Data($"NIGHT day {day0}->{rm.currentDay}, rooms {rooms0}->{w.plan.rooms.Count}, ways {ways0}->{w.plan.ways.Count}, living creatures {alive0}->{alive1}, danger {exDanger0}->{rm.ExpeditionDangerLevel}, health {hp0}->{hp.CurrentHealth}, trap states changed: {(changed.Count==0?"none":string.Join(", ",changed))}");
        Ok(stayed && rec!=null && rec.before.day==1 && rec.after.day==2,$"[A27] the overnight stay at the caravan records the night {id} with its before/after (day, survivors, graph, population, budget, traps): {rec?.before} / {rec?.after}");
        Ok(rm.currentDay==day0+1 && w.plan.rooms.Count>rooms0 && w.plan.rooms.Count(r=>r.day==2)>0,$"[A28] one extension: day {day0}->{rm.currentDay}, {w.plan.rooms.Count-rooms0} rooms added on day 2");
        Ok(hp.CurrentHealth>hp0 && rm.ExpeditionDangerLevel==exDanger0+1 && rm.quotaTarget==exQuota0,$"[A28] the caravan's recovery still applies ({hp0}->{hp.CurrentHealth}), danger rises one step ({exDanger0}->{rm.ExpeditionDangerLevel}), quota unchanged");
        // A29: reload the ledgers: the night is not applied again.
        int baits=GoldenBait.All.Count(x=>x),traps=TrapMechanism.All.Count(t=>t),rooms1=w.plan.rooms.Count;
        AmbushLedger.Store();AmbushLedger.Clear();AmbushLedger.Begin(w.plan.expedition);
        string again=AmbushDirector.Live.ApplyNight(w,w.plan.day,false);
        bool popAgain=PopulationLedger.Night(w);
        foreach(var _ in Frames(5))yield return null;
        Ok(again=="already applied" && !popAgain && GoldenBait.All.Count(x=>x)==baits && TrapMechanism.All.Count(t=>t)==traps && w.plan.rooms.Count==rooms1,$"[A29] after a reload of the night book the same night is refused ({again}; population {popAgain}): no new bait, traps or rooms");
        hp.ConfigureState(400,400,false);
    }

    // ---- A30-A33: the archway ----------------------------------------------------------------------------------------
    static readonly FieldInfo pitchF=typeof(StarterAssets.FirstPersonController).GetField("_cinemachineTargetPitch",BindingFlags.NonPublic|BindingFlags.Instance);
    static void Aim(Vector3 dir)
    {
        var flat=Flat(dir);if(flat.sqrMagnitude>.0001f)p.transform.rotation=Quaternion.LookRotation(flat.normalized,Vector3.up);
        float pitch=-Mathf.Atan2(dir.y,Mathf.Max(.001f,flat.magnitude))*Mathf.Rad2Deg;
        pitchF?.SetValue(fpc,pitch);
        if(fpc.CinemachineCameraTarget)fpc.CinemachineCameraTarget.transform.localRotation=Quaternion.Euler(pitch,0,0);
    }
    static IEnumerator<object> ExArch()
    {
        var w=KistaWorld.Live;
        var gb=GoldenBait.All.FirstOrDefault(x=>x && !x.id.StartsWith("fixture"));
        Ok(gb,$"[A30] ordinary generation set a Golden Bait archway overnight on seed {exSeed} ({(gb?gb.tile+" "+gb.id:"none")})");
        if(!gb)yield break;
        var site=gb.Site;
        var signs=gb.GetComponentsInChildren<Transform>().Count(x=>x.name.StartsWith("Sign"));
        Ok(signs>0 && gb.Dust,$"[A30] returning to a familiar area there is fresh evidence at the archway ({signs} signs, dust {(bool)gb.Dust})");
        var hider=gb.hiders.FirstOrDefault();
        if(!hider){Ok(false,"[A31] the archway has no hider");yield break;}
        // A33 first, from the room side: approached in reverse, the hider is in plain view.
        var roomSide=Ground(site.door+site.inward*8,3);
        bool plain=TrapAnchors.Sight(roomSide+Vector3.up*1.6f,hider.Head);
        Data($"ARCH {gb.id}: door {site.door:F1}, hiders {gb.hiders.Count}, flankers {gb.flankers.Count}, bait '{gb.BaitName}'");
        Ok(plain,"[A33] approached in reverse from the room side, the hider on the beam is in plain view; a teammate arriving first is multiplayer (on hold, UNVERIFIED)");
        // A31: walk into it once, looking ahead.
        hp.ConfigureState(900,900,false);
        var start=Ground(site.door-site.inward*5,3);Feet(start);Aim(site.inward);
        for(int f=0;f<30*14;f++)
        {
            var to=Flat(gb.BaitSpot-p.transform.position);
            Aim(to.sqrMagnitude>.01f?to:site.inward);
            if(to.magnitude>.6f && hider.Waiting)cc.Move(to.normalized*3f*Time.deltaTime+Vector3.down*.05f);
            if(hider.Now==AmbushPerch.Phase.Released && f>30)break;
            if(!hider || hider.Brain.Life.IsDead)break;
            yield return null;
        }
        Ok(gb.Drops>=1,$"[A31] walking in to the bait springs the drop ({gb.Now}, drops {gb.Drops}, hider {hider.Now})");
        // A32: disrupt, collect the genuine bait, leave and come back.
        string baitName=gb.BaitName;var baitObj=gb.Bait;
        bool took=baitObj && bag.Collect(baitObj);
        foreach(var _ in Frames(3))yield return null;
        foreach(var h in gb.hiders)if(h && !h.Brain.Life.IsDead)h.Brain.Life.TakeDamage(h.Brain.Life.CurrentHealth);
        foreach(var f in gb.flankers)if(f && f.Brain && !f.Brain.Life.IsDead)f.Brain.Life.TakeDamage(f.Brain.Life.CurrentHealth);
        foreach(var _ in Wait(1))yield return null;
        int scavBefore=w.GetComponentsInChildren<MonsterBrain>(true).Count(b=>b.data && b.data.tribe==Tribe.Scavenger && !b.Life.IsDead);
        Feet(CaravanSpot());foreach(var _ in Wait(4))yield return null;
        Feet(Ground(site.door+site.inward*3,3));foreach(var _ in Wait(3))yield return null;
        int scavAfter=w.GetComponentsInChildren<MonsterBrain>(true).Count(b=>b.data && b.data.tribe==Tribe.Scavenger && !b.Life.IsDead);
        var enc=AmbushLedger.Find(gb.id);
        Ok(took && enc!=null && enc.baitTaken && w.GetComponentsInChildren<LootItem>(true).Count(l=>l.name==baitName)==0 && scavAfter<=scavBefore,
            $"[A32] the ambush is disrupted and the genuine bait '{baitName}' is in the pack ({took}, ledger {enc?.state}); on re-entry no loot or ambusher respawns (Scavengers {scavBefore}->{scavAfter})");
        Data("[A31] the replay from the saved seed with an early look up is AmbushCheck.Run's walkthrough on the same documented seed (AM47): not repeated here");
        hp.ConfigureState(400,400,false);
    }

    // ---- A34: extraction ---------------------------------------------------------------------------------------------
    static IEnumerator<object> ExExtract()
    {
        var rm=RunManager.Instance;
        // Leave one thing behind on purpose: it must not come home.
        var dropDef=Resources.Load<ItemDefinition>("Loadout/Warhammer")??Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.worldPrefab && d.stackLimit<=1);
        bag.AddItem(dropDef.Create());
        int di=bag.items.FindLastIndex(i=>i.definition==dropDef && !i.equipped);int had=bag.items.Count(i=>i.definition==dropDef);
        bool dropped=di>=0 && bag.Drop(di,1,p.transform.position+p.transform.forward);
        var carried=bag.items.Where(i=>!i.equipped).Select(i=>i.itemName).ToList();
        int quota0=rm.CurrentQuotaValue,rep=GuildStanding.Reputation;
        Feet(CaravanSpot());
        rm.TravelToScene("CampScene");
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name=="CampScene" && DungeonParty.Local<PlayerAttack>(),120f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Grab();
        var recap=ExpeditionJournal.Last;
        var home=bag.items.Select(i=>i.itemName).ToList();
        Ok(recap!=null && recap.outcome=="Extracted" && recap.days>=2,$"[A34] extracted: the recap records the expedition ({recap?.outcome}, {recap?.days} days, {recap?.rooms} rooms, {recap?.felled} felled)");
        Ok(carried.All(home.Contains) && dropped && bag.items.Count(i=>i.definition==dropDef)==had-1,$"[A34] inventory kept ({carried.Count} carried items home), the dropped {dropDef.name} stayed behind ({dropped})");
        int value=bag.items.Where(i=>!i.equipped).Sum(i=>Mathf.Max(0,i.value)*Mathf.Max(1,i.quantity));
        rm.CommitGuildTurnIn(value,bag);
        Ok(rm.CurrentQuotaValue==quota0+value,$"[A34] the turn-in counts toward the quota ({quota0} + {value} = {rm.CurrentQuotaValue} of {rm.quotaTarget})");
        bool saved=SaveVault.Save("super expedition");
        var file=saved?JsonUtility.FromJson<SaveVault.SaveFile>(File.ReadAllText(SaveVault.MainPath)):null;
        Ok(saved && file.prefs.Any(e=>e.key==ExpeditionJournal.StorageKey) && file.prefs.Any(e=>e.key==CharacterSkills.StorageKey),$"[A34] camp persistence: journal and character in the save ({SaveVault.MainPath}); guild reputation {rep}->{GuildStanding.Reputation}");
    }

    // ---- A35, A36: death, respawn, nothing stuck ---------------------------------------------------------------------
    static IEnumerator<object> ExDeath()
    {
        var rm=RunManager.Instance;
        // Fixture (logged): the two-day expedition ended on the cycle's last day, which refuses another trip; a new day 1.
        if(rm.currentDay>=rm.maxDays){Data($"DEATH fixture: run day {rm.currentDay}/{rm.maxDays} refuses another trip; set to day 1 for the death regression");rm.currentDay=1;}
        rm.TravelToScene("DungeonScene");
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name=="DungeonScene" && KistaWorld.Live && DungeonParty.Local<PlayerAttack>(),120f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        Grab();
        if(SceneManager.GetActiveScene().name!="DungeonScene"){Ok(false,$"[A35] could not return to the ruins for the death regression ({SceneManager.GetActiveScene().name})");yield break;}
        InjuryDirector.Ensure();InjuryDirector.Equip(p.gameObject);
        // Leave as much state running as the game allows at the moment of death: a grip change, a cast, bleeding, low health.
        StatusBearer.Of(p.transform).Give(StatusKind.Bleeding,10);
        hp.ConfigureState(100,6,false);
        foreach(var _ in Wait(1))yield return null;
        HandGrip.Of(p).Request(HandGrip.Hand.Main);
        p.GetComponent<AbilityCaster>().TryCast(0);
        yield return null;
        int day=rm.currentDay;
        hp.TakeDamage(99999);
        foreach(var _ in TrialWait.Until(()=>DeathScreen.Showing,4f,scaled:false))yield return null;
        bool screen=DeathScreen.Showing;
        foreach(var _ in TrialWait.Until(()=>false,DeathScreen.Delay+.3f,scaled:false))yield return null;
        DeathScreen.Confirm();
        int before=p.GetInstanceID();
        foreach(var _ in TrialWait.RealUntil(()=>SceneManager.GetActiveScene().name=="CampScene" && DungeonParty.Local<PlayerAttack>(),120f))yield return null;
        var seenHp=new List<string>();
        for(float t0=Time.realtimeSinceStartup;Time.realtimeSinceStartup<t0+5;)
        {
            var who=DungeonParty.Local<Health>();
            if(seenHp.Count<10 && Time.realtimeSinceStartup-t0>seenHp.Count*.5f)seenHp.Add($"{Time.realtimeSinceStartup-t0:F1}s {(who?who.CurrentHealth+"/"+who.maxHealth+(who.IsDead?" dead":""):"none")}");
            yield return null;
        }
        Grab();
        Data($"DEATH player before {before}, after {p.GetInstanceID()} ({Object.FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None).Length} players), timeScale {Time.timeScale}, health over 5 s: {string.Join(", ",seenHp)}; grip '{HandGrip.Of(p).LastResult}' busy {HandGrip.Of(p).Busy}");
        Ok(screen && SceneManager.GetActiveScene().name=="CampScene" && !hp.IsDead && hp.CurrentHealth>=hp.maxHealth-1,$"[A35] death shows the screen ({screen}), confirming returns to camp at full health ({hp.CurrentHealth}/{hp.maxHealth}); day {day}->{rm.currentDay}");
        var hb=Object.FindAnyObjectByType<Heartbeat>();var vig=Object.FindAnyObjectByType<InjuryVignette>();
        var caster=p.GetComponent<AbilityCaster>();var grip=HandGrip.Of(p);
        string stuck=$"immune {c.ExecutionImmune} (to {c.ImmuneTo:F1}, now {Time.time:F1}), grip busy {grip.Busy}, cast pending {caster.Pending!=null}, casting {c.Casting}, bleeding {StatusBearer.Of(p.transform).Has(StatusKind.Bleeding)}, vignette {(vig?vig.Total:0):F2}, heartbeat {(hb?hb.State.ToString():"none")}, victim {(c.Victim!=null)}";
        Ok(!c.ExecutionImmune && !grip.Busy && caster.Pending==null && !c.Casting && !StatusBearer.Of(p.transform).Has(StatusKind.Bleeding) && (!vig || vig.Total<.01f) && (!hb || hb.State!=Heartbeat.Mode.Beating) && c.Victim==null,
            "[A36] nothing survives death: "+stuck);
    }
}
