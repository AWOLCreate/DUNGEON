using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// RigCheck, second part (the corrective pass): the hand that is free on either side, in a crouch, a slide, a landing and
// a strike; lean on a slope, in the air and crouched; a body profile for each school and kind of cast; a held charge,
// a deflection; the limp, the injured carriage and the whole-body part of a hit reaction, with the camera logged.
public static partial class RigCheck
{
    static DungeonGait Gait=>p.GetComponent<LiveCharacterAnimation>().Gait;
    static float Apart(string a,string b)=>Vector3.Distance(B(a).position,B(b).position);
    static Vector3 FromHips(string n)=>visual.InverseTransformDirection(B(n).position-B("Hips").position);
    static IEnumerator MoreRun()
    {
        HandSetup();
        var g=Gait;
        // ---- the thumb's middle joint in a weapon grip, by the same hinge measure as the tip (R3.17) --------------
        Place();
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        foreach(var _ in Seconds(1))yield return null;
        var grip=Read();
        Note($"more thumb in a sword grip: right middle joint {grip.r2.flex:F0} closed / {grip.r2.off:F0} off its hinge, tip {grip.r3.flex:F0} / {grip.r3.off:F0}");
        Ok(grip.r2.off<=30,$"the weapon hand's thumb middle joint turns {grip.r2.off:F0} degrees off its hinge (45 before; at most 30)");
        Shots("More_Grip");
        // ---- a free main hand beside a weapon carried in the off hand (R3.10) ----------------------------------------
        foreach(var _ in Wield(null,null))yield return null;
        var staffDef=Item("Loadout/Staff");
        bag.AddItem(staffDef.Create());
        int at=bag.items.FindLastIndex(i=>i.definition==staffDef && !i.equipped);
        if(at>=0){bag.items[at].offHand=true;for(float until=Time.time+3;!bag.items[at].equipped && Time.time<until;){bag.Equip(at,GearSlot.OffHand);yield return null;}}
        foreach(var _ in Seconds(4))yield return null;
        var left=CastingContext.HandsOf(c);
        var lr=Read();
        Note($"more staff carried in the off hand: equipped {(at>=0 && bag.items[at].equipped)}, contract [{left}] mainEmpty {left.mainEmpty} offEmpty {left.offEmpty}, active weapon {(c.Weapon?c.Weapon.displayName:"-")}, off model {(c.Contact!=null && c.Contact.OffModel?c.Contact.OffModel.name:"-")} hold weight {(c.Contact!=null?c.Contact.Held:-1):F2}, free main hand asked {DungeonGait.FreeMainHand(c)} shown {g.FreeMain:F2}; right fingers {lr.curlR:F0} closed, left {lr.curlL:F0}");
        {
            // R3.10: a catalyst in the off hand beside an empty main hand is a loadout of its own: the off hand holds
            // it upright in a closed hand, the main hand is free (relaxed; the bare hand's fist in a fight), spells go
            // offCaster it and the body still strikes.
            var haft=c.Contact!=null?c.Contact.OffModel:null;
            float haftTilt=haft?Vector3.Angle(haft.up,Vector3.up):90;haftTilt=Mathf.Min(haftTilt,180-haftTilt);
            float offWrist=FromHips("LeftHand").y;
            Note($"more off-hand staff held: left fingers {lr.curlL:F0} closed, offWrist {offWrist:F2} m above the pelvis, haft {haftTilt:F0} degrees from upright; main hand fingers {lr.curlR:F0}");
            float asks=Closed(115,haft,staffDef,true);
            Ok(haft && lr.curlL>asks && offWrist>.15f && haftTilt<40,$"a staff carried only in the off hand is held: closed hand ({lr.curlL:F0}; this haft asks {asks:F0} or more), raised ({offWrist:F2} m above the pelvis), upright within {haftTilt:F0} degrees");
            Ok(lr.curlR<=115,$"and the main hand beside it is free and relaxed (fingers {lr.curlR:F0} closed)");
            Shots("More_OffHandStaff");
            AbilityCaster.AnyScene=true;
            var offCaster=c.GetComponent<AbilityCaster>();
            if(offCaster)
            {
                CharacterSkills.UseStore("Dungeon.Character.Skills.Test.Rig");
                CharacterSkills.Learn("arcane_bolt",out _);
                offCaster.ResetCooldowns();c.RefillReserves();
                int boltHad=offCaster.Casts;bool boltBegan=offCaster.CastFor(AbilityLibrary.Get("arcane_bolt"));
                for(float end=Time.time+2;Time.time<end && offCaster.Casts==boltHad;)yield return null;
                Ok(boltBegan && offCaster.Casts>boltHad,$"a spell is cast through the off-hand staff with the main hand empty (began {boltBegan}: {offCaster.LastResult})");
                foreach(var _ in Rest())yield return null;
                foreach(var _ in Seconds(.8f))yield return null;
            }
            var mainRest=FromHips("RightHand");var offRest=FromHips("LeftHand");float mainReach=0,offReach=0,offGrip=999;string blow="-";
            if(c.Request(false))while(c.Attack!=null){blow=c.Attack.clip;mainReach=Mathf.Max(mainReach,(FromHips("RightHand")-mainRest).magnitude);offReach=Mathf.Max(offReach,(FromHips("LeftHand")-offRest).magnitude);offGrip=Mathf.Min(offGrip,Curl("Left"));yield return null;}
            // With the off hand holding something the bare-handed combination opens with the free main hand.
            Note($"more strike with an off-hand staff ({blow}): main hand travels {mainReach:F2} m, staff hand {offReach:F2} m, staff hand fingers never under {offGrip:F0}");
            Ok(blow!="Jab" && mainReach>.2f && mainReach>offReach && offGrip>asks,$"the first blow comes from the free main hand ({blow}: it travels {mainReach:F2} m, the staff hand {offReach:F2} m) and the off hand keeps its hold (fingers never under {offGrip:F0})");
            // And it goes on with the main hand: the second blow of the combination.
            string second="-";float secondReach=0,secondOff=0;
            if(c.Request(false))
            {
                while(c.Attack!=null && c.Progress<c.Attack.buffer.x+.02f)yield return null;
                c.Request(false);string first=c.Attack!=null?c.Attack.clip:"-";
                while(c.Attack!=null){if(c.Attack.clip!=first){second=c.Attack.clip;secondReach=Mathf.Max(secondReach,(FromHips("RightHand")-mainRest).magnitude);secondOff=Mathf.Max(secondOff,(FromHips("LeftHand")-offRest).magnitude);}yield return null;}
            }
            Note($"more second blow with an off-hand staff: {second}, main hand {secondReach:F2} m, staff hand {secondOff:F2} m");
            Ok(second!="-" && second!="Jab" && second!="Hook" && secondReach>secondOff,$"the combination goes on with the main hand ({second}: {secondReach:F2} m against {secondOff:F2} m)");
            foreach(var _ in Rest())yield return null;
        }
        // ---- crouch and slide with a free off hand (R3.12) ------------------------------------------------------------
        Place();
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        legs.CrouchInput(true);
        foreach(var _ in Seconds(1.2f))yield return null;
        var low=Read();float lowApart=Apart("LeftHand","RightHand");
        Shots("More_Crouch",false);
        DungeonGait.GripFreeHand=true;
        foreach(var _ in Seconds(.6f))yield return null;
        var lowOld=Read();float lowApartOld=Apart("LeftHand","RightHand");
        DungeonGait.GripFreeHand=false;
        Note($"more crouch with a sword: left fingers {low.curlL:F0} closed, hands {lowApart:F2} m apart (old pose: {lowOld.curlL:F0}, {lowApartOld:F2} m)");
        Ok(low.curlL<=115 && lowApart>.25f,$"crouched, the empty hand is relaxed ({low.curlL:F0}) and away from the weapon ({lowApart:F2} m; the armed crouch clips already kept it so: {lowApartOld:F2} m)");
        legs.CrouchInput(false);
        foreach(var _ in Seconds(.8f))yield return null;
        pad.MoveInput(Vector2.up);pad.SprintInput(true);
        foreach(var _ in Seconds(1.1f))yield return null;
        legs.CrouchInput(true);
        float slideCurl=999,slideSeen=0;
        for(float end=Time.time+.9f;Time.time<end;){if(legs.Sliding){slideSeen+=Time.deltaTime;slideCurl=Mathf.Min(slideCurl,Curl("Left"));if(slideSeen>.2f && slideSeen<.25f)Shots("More_Slide",false);}yield return null;}
        legs.CrouchInput(false);
        foreach(var _ in Rest())yield return null;
        Note($"more slide with a sword: sliding for {slideSeen:F2} s, left fingers {slideCurl:F0} closed at their loosest");
        Ok(slideSeen>.1f && slideCurl<=115,$"sliding, the empty hand is relaxed (fingers {slideCurl:F0} closed over {slideSeen:F2} s of slide)");
        foreach(var _ in Seconds(1))yield return null;
        // ---- the free hand through a jump and a landing, and in a strike (R3.6, R3.7) --------------------------------
        Place();
        foreach(var _ in Seconds(1))yield return null;
        var hang=FromHips("LeftHand");float lo=9,hi=-9;bool flew=false;
        pad.JumpInput(true);
        for(float end=Time.time+1.4f;Time.time<end;)
        {
            if(!shell.isGrounded)flew=true;
            float y=FromHips("LeftHand").y;lo=Mathf.Min(lo,y);hi=Mathf.Max(hi,y);
            yield return null;pad.JumpInput(false);
        }
        Note($"more jump with a sword: left the ground {flew}; the empty hand moved between {lo:F2} and {hi:F2} m above the pelvis (hanging {hang.y:F2})");
        Ok(flew && hi-lo>.06f,$"the empty hand reacts to the jump and the landing (moves {hi-lo:F2} m against the body)");
        foreach(var _ in Rest())yield return null;
        foreach(var _ in Seconds(.6f))yield return null;
        hang=FromHips("LeftHand");float away=0;
        if(c.Request(true))while(c.Attack!=null){away=Mathf.Max(away,(FromHips("LeftHand")-hang).magnitude);yield return null;}
        Note($"more heavy strike with a sword: the empty hand travels {away:F2} m from where it hung");
        Ok(away>.1f,$"the empty arm takes part in a strike, balancing it (travels {away:F2} m)");
        foreach(var _ in Rest())yield return null;
        // ---- lean: a slope, the air, a crouch; the hands on a two-handed weapon (R4.7, R4.8, R4.12) -------------------
        foreach(var _ in Wield(null,null))yield return null;
        var ramp=GameObject.CreatePrimitive(PrimitiveType.Cube);ramp.name="Rig ramp";ramp.layer=GameObject.Find("Rig floor").layer;
        ramp.transform.SetPositionAndRotation(arena+new Vector3(40,.9f,10),Quaternion.Euler(-12,0,0));ramp.transform.localScale=new Vector3(6,.5f,30);
        Physics.SyncTransforms();
        Place();
        foreach(var _ in Seconds(2.5f))yield return null;
        Vector2 zero=default;int n=0;
        for(float end=Time.time+1.5f;Time.time<end;){zero+=Torso();n++;yield return null;}
        zero/=n;
        float Mean(List<float> l)=>l.Count>0?l.Average():0;
        var flatWalk=new List<float>();
        pad.MoveInput(new Vector2(0,.5f));
        foreach(var _ in Seconds(1.2f))yield return null;
        for(float end=Time.time+1.5f;Time.time<end;){flatWalk.Add(Torso().x-zero.x);yield return null;}
        foreach(var _ in Rest())yield return null;
        shell.enabled=false;p.transform.SetPositionAndRotation(arena+new Vector3(40,.3f,3.2f),Quaternion.identity);shell.enabled=true;Physics.SyncTransforms();
        foreach(var _ in Seconds(.8f))yield return null;
        var hill=new List<float>();float y0=p.transform.position.y;
        pad.MoveInput(new Vector2(0,.5f));
        foreach(var _ in Seconds(1.6f))yield return null;
        float climbFrom=p.transform.position.y;
        for(float end=Time.time+1.5f;Time.time<end;){hill.Add(Torso().x-zero.x);yield return null;}
        float climbed=p.transform.position.y-climbFrom;
        Shots("More_Slope",false);
        foreach(var _ in Rest())yield return null;
        Note($"more lean at a walk: flat {Mean(flatWalk):F1} degrees forward, up a 12 degree slope {Mean(hill):F1} (climbed {climbed:F2} m while measured)");
        Ok(climbed>.2f && Mean(hill)>Mean(flatWalk)+1 && Mean(hill)<12,$"walking up a slope the body leans further into it ({Mean(hill):F1} against {Mean(flatWalk):F1} on the flat)");
        Place();
        foreach(var _ in Seconds(.8f))yield return null;
        pad.MoveInput(Vector2.up);
        foreach(var _ in Seconds(1.4f))yield return null;
        var ground=new List<float>();var air=new List<float>();float fastest=0;var last=Torso();
        for(float end=Time.time+.5f;Time.time<end;){ground.Add(Torso().x-zero.x);yield return null;}
        pad.JumpInput(true);last=Torso();
        for(float end=Time.time+1.3f;Time.time<end;)
        {
            yield return null;pad.JumpInput(false);
            var now=Torso();fastest=Mathf.Max(fastest,(now-last).magnitude/Mathf.Max(1e-4f,Time.deltaTime));last=now;
            if(!shell.isGrounded)air.Add(now.x-zero.x);
        }
        foreach(var _ in Rest())yield return null;
        Note($"more lean in a running jump: {Mean(ground):F1} degrees on the ground, {Mean(air):F1} in the air over {air.Count} frames, fastest change through take-off and landing {fastest:F0} deg/s; the lean added in the air is {g.LeanShown.x:F1} at the end");
        Ok(air.Count>5 && fastest<260,$"a jump at a run changes the lean without a snap (fastest change {fastest:F0} deg/s through take-off and landing)");
        legs.CrouchInput(true);
        foreach(var _ in Seconds(1))yield return null;
        Vector2 lowZero=default;n=0;
        for(float end=Time.time+1;Time.time<end;){lowZero+=Torso();n++;yield return null;}
        lowZero/=n;
        pad.MoveInput(Vector2.up);
        foreach(var _ in Seconds(1.2f))yield return null;
        var creep=new List<float>();float creepSpeed=0;
        for(float end=Time.time+1.2f;Time.time<end;){creep.Add(Torso().x-lowZero.x);creepSpeed=Vector3.ProjectOnPlane(shell.velocity,Vector3.up).magnitude;yield return null;}
        legs.CrouchInput(false);
        foreach(var _ in Rest())yield return null;
        Note($"more lean crouched: {Mean(creep):F1} degrees forward at {creepSpeed:F1} m/s (the pose writer adds {RigTuning.Live.leanCrouch:P0} of the standing lean)");
        Ok(Mathf.Abs(Mean(creep))<8,$"crouch-walking keeps the crouch's own body ({Mean(creep):F1} degrees from the still crouch)");
        foreach(var _ in Seconds(.6f))yield return null;
        foreach(var _ in Wield("Loadout/Greatsword",null))yield return null;
        Place();
        foreach(var _ in Seconds(1))yield return null;
        float held=Apart("LeftHand","RightHand"),worst=0;
        pad.MoveInput(Vector2.up);pad.SprintInput(true);
        for(float end=Time.time+2.2f;Time.time<end;){worst=Mathf.Max(worst,Mathf.Abs(Apart("LeftHand","RightHand")-held));yield return null;}
        Shots("More_Greatsword_Sprint",false);
        foreach(var _ in Rest())yield return null;
        Note($"more two-handed sprint: hands {held:F3} m apart standing, at most {worst*100:F1} cm different through the sprint and its lean");
        Ok(worst<.03f,$"both hands stay on a two-handed weapon through the lean (hand spacing changes by at most {worst*100:F1} cm)");
        // ---- a body profile for each school and kind of cast (R6.13-R6.26) -------------------------------------------
        AbilityCaster.AnyScene=true;
        var caster=c.GetComponent<AbilityCaster>();
        var seen=new Dictionary<string,(string id,float sink,float hip,float pitch,float drive,float peak)>();
        if(!caster)Note("more casts: no AbilityCaster on the player here");
        else
        {
            CharacterSkills.UseStore("Dungeon.Character.Skills.Test.Rig");   // the trial's own record, not the character's
            foreach(var a in AbilityLibrary.All)if(a.unavailable==null)CharacterSkills.Learn(a.id,out _);
            Place();
            // A conduit, so that spells are valid (the staff in the main hand).
            foreach(var _ in Wield("Loadout/Staff",null))yield return null;
            var picked=new Dictionary<string,List<AbilityDefinition>>();
            foreach(var a in AbilityLibrary.All)
            {
                if(a.unavailable!=null || a.resource!=AbilityResource.Mana)continue;
                string name=DungeonGait.CastBody.For(a).name;
                if(!picked.ContainsKey(name))picked[name]=new();
                picked[name].Add(a);
            }
            // Something to aim at, for the spells that need a target.
            var mark=UnityEngine.Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,arena+Vector3.forward*3.5f,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
            yield return null;yield return null;
            mark.enabled=false;mark.Life.ConfigureState(50000,50000,false);
            var armRows=new Dictionary<string,ArmMeasure>();
            foreach(var (name,list) in picked.OrderBy(k=>k.Key))
            {
                AbilityDefinition a=null;bool began=false;
                // A living creature in the line of sight for the spells that are aimed; it is only awake for those.
                bool aimed=name.Contains("channel");
                mark.enabled=aimed;
                if(aimed){Place();mark.transform.SetPositionAndRotation(arena+Vector3.forward*7,Quaternion.Euler(0,180,0));Physics.SyncTransforms();yield return null;}
                foreach(var option in list.OrderByDescending(o=>o.castTime))
                {
                    foreach(var _ in Rest())yield return null;
                    caster.ResetCooldowns();c.RefillReserves();hp.RestoreFullHealth();
                    foreach(var _ in Seconds(.5f))yield return null;
                    if(aimed){mark.transform.SetPositionAndRotation(p.transform.position+p.transform.forward*7,Quaternion.Euler(0,180,0));Physics.SyncTransforms();yield return null;}
                    a=option;
                    // A held spell is held through its key, as a player holds it; the rest are a tap.
                    if(aimed){CharacterSkills.Equip(0,a.id,out _);yield return null;int was0=caster.Casts;HoldKey(0);for(float until=Time.time+1.5f;Time.time<until && caster.Pending==null;)yield return null;began=caster.Pending!=null || caster.Casts>was0;}
                    else began=caster.CastFor(a);
                    if(began)break;
                }
                float sink=0,hip=0,pitch=0,drive=0,peak=0,sustained=0,workLo=9,workHi=-9;string shown="";float t0=Time.time;bool shot=false;
                var track=new List<ArmSample>();int strip=0;bool letGo=false;
                while(Time.time<t0+(aimed?3:Mathf.Max(1.6f,a.castTime+1.4f)))
                {
                    var d=g.DriveShown;
                    // The arms, by school (R6.16-R6.26): both hands against their shoulders, in arm lengths, in the chest's frame.
                    var sa=g.SchoolArms;
                    if(sa!=null && sa.Weight>0)
                    {
                        track.Add(ArmNow(sa,Time.time-t0));
                        // Five frames of the motion for the eye: the gather begun, the gather held, and the release a third,
                        // two thirds and all the way along. Effects, lights and other bodies are hidden.
                        if(aimed && !letGo && sustained>1.2f){letGo=true;AbilityBindings.SimRelease(0);}
                        int due=!sa.Released?(sa.Weight>.45f && strip==0?1:(g.CastDrive<-.7f*(name.Contains("toggle")?.6f:1) || sustained>.6f || Time.time>t0+a.castTime*.8f && g.CastDrive<-.3f) && strip<=1?2:0):sa.Along>=.999f && strip<=4?5:sa.Along>=.62f && strip<=3?4:sa.Along>=.3f && strip<=2?3:0;
                        if(due>strip)
                        {
                            strip=due;
                            var veil=Bare();
                            CombatLabCheck.Capture(p.playerCamera,$"Rig/Motion_{name.Replace(' ','_')}_{due}",p.transform.position+Vector3.up*.62f,p.transform.eulerAngles.y+150,.82f);
                            CombatLabCheck.Capture(p.playerCamera,$"Rig/MotionSide_{name.Replace(' ','_')}_{due}",p.transform.position+Vector3.up*.62f,p.transform.eulerAngles.y+90,.82f);
                            Unbare(veil);
                        }
                    }
                    if(g.CastDrive<0){if(d.w>sink)sink=d.w;if(Mathf.Abs(d.y)>Mathf.Abs(hip))hip=d.y;if(Mathf.Abs(d.x)>Mathf.Abs(pitch))pitch=d.x;}
                    else if(Mathf.Abs(d.x)>Mathf.Abs(drive))drive=d.x;
                    peak=Mathf.Max(peak,Mathf.Abs(g.CastDrive));
                    if(caster.Stage==CastStage.Sustained){sustained+=Time.deltaTime;workLo=Mathf.Min(workLo,d.w);workHi=Mathf.Max(workHi,d.w);}
                    if(g.CastDrive<-.5f)shown=g.CastProfile;
                    else if(shown=="" && g.CastDrive!=0)shown=g.CastProfile;
                    // Every profile at the height of its gather, with every effect, light and other body hidden for the
                    // capture: what a teammate would see of the body alone (R6.15).
                    if(!shot && (g.CastDrive<-.7f*(name.Contains("toggle")?.6f:1) || sustained>.6f || Time.time>t0+a.castTime*.8f && g.CastDrive<-.3f))
                    {
                        shot=true;
                        var hidden=Bare();
                        Shots("School_"+name.Replace(' ','_'),false);
                        Unbare(hidden);
                    }
                    yield return null;
                }
                if(aimed)AbilityBindings.SimRelease(0);
                if(track.Count>4)
                {
                    var m=ArmMeasure.Of(track);armRows[name]=m;
                    Note($"more arms {name} ({a.id}): {m.Text}");
                }
                seen[name]=(a.id,sink,hip,pitch,drive,peak);
                Note($"more cast {name} ({a.id}, {a.discipline}, {CastRules.Mode(a)}, wind-up {a.castTime:F2} s): began {began} ({caster.LastResult}); profile shown '{shown}'; gather lowers {sink*100:F1} cm, hips {hip:F1} deg, pitch {pitch:F1}; release pitch {drive:F1}; drive reached {peak:F2}{(sustained>0?$"; sustained for {sustained:F2} s with the stance working between {workLo*100:F1} and {workHi*100:F1} cm":"")}");
                if(name.Contains("channel"))Ok(began && sustained>.2f && workLo>.005f,$"a channel holds its effort: the gather stays down while it is sustained ({sustained:F2} s, pelvis {workLo*100:F1} to {workHi*100:F1} cm low)");
                if(name.Contains("toggle") && seen.TryGetValue(name.Replace(" toggle",""),out var full))Ok(sink<full.sink*.75f,$"a toggle is a brief activation: it lowers {sink*100:F1} cm against {full.sink*100:F1} for a full cast of its school");
                if(caster.Pending!=null){caster.CastFor(a);foreach(var _ in Seconds(.3f))yield return null;}
            }
            // A charge held for real (R6 charge build-up): the key is held past the wind-up and the stance deepens.
            foreach(var id in new[]{"divine_smite","power_strike"})
            {
                var spell=AbilityLibrary.Get(id);if(spell==null)continue;
                foreach(var _ in Rest())yield return null;
                caster.ResetCooldowns();c.RefillReserves();hp.RestoreFullHealth();
                CharacterSkills.Equip(0,id,out _);
                foreach(var _ in Seconds(.6f))yield return null;
                int chargeHad=caster.Casts;HoldKey(0);
                float chargeEarly=0,chargeFull=0,chargeTop=0,pitchEarly=0,pitchFull=0,heldFor=0;bool chargeShot=false;string chargeProfile="";
                var chargeTrack=new List<ArmSample>();float chargeT0=Time.time;
                for(float end=Time.time+3.5f;Time.time<end;)
                {
                    yield return null;
                    if(g.SchoolArms!=null && g.SchoolArms.Weight>0)chargeTrack.Add(ArmNow(g.SchoolArms,Time.time-chargeT0));
                    if(caster.Pending==null){if(heldFor>0)break;continue;}
                    heldFor+=Time.deltaTime;
                    float chNow=caster.Charge;chargeTop=Mathf.Max(chargeTop,chNow);var drv=g.DriveShown;chargeProfile=g.CastProfile;
                    if(chNow<.25f && caster.Stage==CastStage.Windup){chargeEarly=Mathf.Max(chargeEarly,drv.w);pitchEarly=Mathf.Max(pitchEarly,Mathf.Abs(drv.x));}
                    if(chNow>.9f){chargeFull=Mathf.Max(chargeFull,drv.w);pitchFull=Mathf.Max(pitchFull,Mathf.Abs(drv.x));if(!chargeShot){chargeShot=true;var veil=Bare();Shots("School_"+id+"_charged",false);Unbare(veil);}}
                    if(chNow>=.999f && heldFor>spell.castTime+1.3f)AbilityBindings.SimRelease(0);
                }
                AbilityBindings.SimRelease(0);
                for(float end=Time.time+1.5f;Time.time<end && caster.Casts==chargeHad;){yield return null;if(g.SchoolArms!=null && g.SchoolArms.Weight>0)chargeTrack.Add(ArmNow(g.SchoolArms,Time.time-chargeT0));}
                if(chargeTrack.Count>4 && id=="divine_smite"){armRows["Divine charge held"]=ArmMeasure.Of(chargeTrack);Note($"more arms Divine charge held ({id}): {armRows["Divine charge held"].Text}");}
                Note($"more charge {id} ({CastRules.Mode(spell)}, profile '{chargeProfile}'): held {heldFor:F2} s, charge reached {chargeTop:F2}, cast {caster.Casts>chargeHad} ({caster.LastResult}); stance {chargeEarly*100:F1} cm low while the charge is under a quarter, {chargeFull*100:F1} cm at the full; pitch {pitchEarly:F1} to {pitchFull:F1} degrees");
                if(id=="power_strike")Ok(chargeTop>.9f && caster.Casts>chargeHad && chargeFull>chargeEarly+.008f,$"a charged weapon art loads the body too: the stance goes from {chargeEarly*100:F1} to {chargeFull*100:F1} cm low as Power Strike charges to {chargeTop:F2}");
                if(id=="divine_smite")Ok(chargeTop>.9f && caster.Casts>chargeHad && chargeFull>chargeEarly+.008f,$"a held charge builds in the body: the stance goes from {chargeEarly*100:F1} to {chargeFull*100:F1} cm low as Divine Smite charges to {chargeTop:F2}, and it is cast on release");
            }
            UnityEngine.Object.Destroy(mark.gameObject);
            int moved=seen.Count(k=>k.Value.peak>.3f);
            Ok(seen.Count>=8 && moved>=seen.Count-2,$"{seen.Count} cast profiles were played through the game's own caster and {moved} of them moved the body");
            // Told apart without the effect: every pair of full-length profiles differs in what the body does.
            var rows=seen.Where(k=>k.Value.peak>.6f).ToList();int alike=0;string twins="";
            for(int i=0;i<rows.Count;i++)for(int j=i+1;j<rows.Count;j++)
            {
                var x=rows[i].Value;var y=rows[j].Value;
                float apart=Mathf.Abs(x.sink-y.sink)*100+Mathf.Abs(x.hip-y.hip)+Mathf.Abs(x.pitch-y.pitch)+Mathf.Abs(x.drive-y.drive);
                if(rows[i].Key.Split(' ')[0]==rows[j].Key.Split(' ')[0])continue;   // one school in two modes
                if(apart<3){alike++;twins+=$" {rows[i].Key}/{rows[j].Key}";}
            }
            Ok(rows.Count>=5 && alike==0,$"{rows.Count} fully gathered profiles all differ in stance, turn or pitch (pairs too alike:{(twins==""?" none":twins)})");
            SchoolChecks(armRows,seen.ToDictionary(k=>k.Key,k=>k.Value.sink));
            foreach(var _ in Rest())yield return null;
        }
        // ---- a held charge and a deflection (R6.5, R6.6) ---------------------------------------------------------------
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        Place();
        foreach(var _ in Seconds(.8f))yield return null;
        c.Press();
        float chargeSink=0,chargeSeen=0,early=0;
        for(float end=Time.time+2.4f;Time.time<end;)
        {
            if(c.Phase==CombatPhase.Charging){chargeSeen=Mathf.Max(chargeSeen,c.ChargeShown);if(c.ChargeShown<.3f)early=Mathf.Max(early,g.DriveShown.w);chargeSink=Mathf.Max(chargeSink,g.DriveShown.w);if(c.ChargeShown>.9f && chargeSeen<2){chargeSeen=2;Shots("More_Charge",false);}}
            yield return null;
        }
        c.Release();
        foreach(var _ in Rest())yield return null;
        Note($"more held heavy: charge shown reached {(chargeSeen>=2?1:chargeSeen):F2}; the pelvis is lowered a further {early*100:F1} cm early in the charge and {chargeSink*100:F1} cm at its fullest");
        Ok(chargeSeen>.5f && chargeSink>early+.01f,$"a held charge builds tension: the stance sinks further as it gathers ({early*100:F1} to {chargeSink*100:F1} cm beyond the clip)");
        foreach(var _ in Seconds(.6f))yield return null;
        int before=c.Deflections;
        c.SetGuardInput(true);
        yield return null;yield return null;
        var foe=new GameObject("Rig striker").transform;foe.position=p.transform.position+p.transform.forward*1.4f;
        var strikes=Resources.Load<MonsterDefinition>("Hunt/Scavenger").attacks;
        var strike=strikes.FirstOrDefault(k=>k.blockable)??strikes[0];
        bool turned=false;
        for(int tries=0;tries<14 && !turned;tries++)
        {
            turned=c.Deflect(new CombatImpact(foe,p.transform.position+Vector3.up*1.2f,"rig.parry","trial",10,1,2,strike));
            if(!turned){c.SetGuardInput(false);yield return null;c.SetGuardInput(true);yield return null;}
        }
        float parry=0,parryTurn=0;
        for(float end=Time.time+.7f;Time.time<end;){parry=Mathf.Max(parry,g.ParryShown);parryTurn=Mathf.Max(parryTurn,Mathf.Abs(g.DriveShown.z));if(parry>.8f && parryTurn>0 && end-Time.time>.55f)Shots("More_Parry",false);yield return null;}
        c.SetGuardInput(false);
        UnityEngine.Object.Destroy(foe.gameObject);
        foreach(var _ in Rest())yield return null;
        Note($"more deflection: accepted {turned}, deflections {before} to {c.Deflections}; the torso's turn reached {parryTurn:F1} degrees (weight {parry:F2})");
        Ok(c.Deflections>before && parry>.5f && parryTurn>5,$"a deflection turns the torso with the weapon and braces ({parryTurn:F1} degrees at the chest)");
        // ---- injury: the limp, the carriage and a blow, with the camera logged (R4.9, R5.4, section 27) ---------------
        var state=InjuryState.Of(c);var react=HitReaction.Of(c);
        Place();
        foreach(var _ in Seconds(.8f))yield return null;
        var live=p.GetComponent<LiveCharacterAnimation>();
        float RightHandHeight(){return FromHips("RightHand").y;}
        int hurtSide=p.GetComponentInChildren<InjuryPosture>()?p.GetComponentInChildren<InjuryPosture>().Side:1;
        string hurtFoot=hurtSide>0?"RightFoot":"LeftFoot",soundFoot=hurtSide>0?"LeftFoot":"RightFoot";
        // Seconds each foot is the planted one (the lower by a centimetre), over whole strides only.
        IEnumerable Stance(float seconds,float[] into,Action each)
        {
            float a=0,b=0,lastPhase=live.GaitPhase;bool started=false;
            float[] lo={9,9},hi={-9,-9};Vector3 lastPlant=default;string lastFoot="";float slid=0,planted=0;
            for(float end=Time.time+seconds;Time.time<end;)
            {
                float ph=live.GaitPhase;
                if(ph<lastPhase-.5f)
                {
                    if(started){into[0]+=a;into[1]+=b;into[2]+=hi[0]-lo[0];into[3]+=hi[1]-lo[1];into[4]+=1;into[5]+=slid;into[6]+=planted;}
                    started=true;a=b=slid=planted=0;lo[0]=lo[1]=9;hi[0]=hi[1]=-9;
                }
                // How far each foot ranges ahead of and behind the pelvis along the way the body faces, and how far
                // the planted foot (the lower one) slides over the ground.
                for(int f=0;f<2;f++){float z=FromHips(f==0?hurtFoot:soundFoot).z;lo[f]=Mathf.Min(lo[f],z);hi[f]=Mathf.Max(hi[f],z);}
                {
                    float up=B(hurtFoot).position.y-B(soundFoot).position.y;
                    string foot=up<-.02f?hurtFoot:up>.02f?soundFoot:"";
                    if(foot!="" && foot==lastFoot){slid+=Vector3.ProjectOnPlane(B(foot).position-lastPlant,Vector3.up).magnitude;planted+=Time.deltaTime;}
                    lastFoot=foot;if(foot!="")lastPlant=B(foot).position;
                }
                lastPhase=ph;
                float gap=B(hurtFoot).position.y-B(soundFoot).position.y;
                if(gap<-.01f)a+=Time.deltaTime;else if(gap>.01f)b+=Time.deltaTime;
                each();
                yield return null;
            }
        }
        pad.MoveInput(new Vector2(0,.5f));
        foreach(var _ in Seconds(1.2f))yield return null;
        var well=new List<float>();var wellHips=new List<float>();var wellA=new List<float>();var wellB=new List<float>();
        var wellStance=new float[7];var sickStance=new float[7];
        foreach(var _ in Stance(3.2f,wellStance,()=>{well.Add(RightHandHeight());float h=B("Hips").position.y-p.transform.position.y;wellHips.Add(h);(B(hurtFoot).position.y<B(soundFoot).position.y?wellA:wellB).Add(h);}))yield return null;
        foreach(var _ in Rest())yield return null;
        bool was=hp.Invulnerable;hp.Invulnerable=false;
        int take=Mathf.RoundToInt(hp.CurrentHealth-hp.maxHealth*.12f);
        if(take>0)hp.TakeDamage(take);
        state.Settle();
        foreach(var _ in Seconds(1.2f))yield return null;
        foreach(var _ in Rest())yield return null;
        Note($"more injury: health {hp.CurrentHealth}/{hp.maxHealth}, band {state.Band}, limp {state.Limp:F2}, guard {state.Guard:F2}");
        var view=new ViewLog();var cam=p.playerCamera;
        pad.MoveInput(new Vector2(0,.5f));
        foreach(var _ in Seconds(1.2f))yield return null;
        var sick=new List<float>();var sickHips=new List<float>();var sickA=new List<float>();var sickB=new List<float>();float limp=0,carriage=0;bool limpShot=false;
        foreach(var _ in Stance(3.2f,sickStance,()=>{sick.Add(RightHandHeight());float h=B("Hips").position.y-p.transform.position.y;sickHips.Add(h);(B(hurtFoot).position.y<B(soundFoot).position.y?sickA:sickB).Add(h);limp=Mathf.Max(limp,g.LimpShown);carriage=Mathf.Max(carriage,g.CarriageShown);view.Add(cam);if(g.LimpShown>.5f && !limpShot){limpShot=true;Shots("More_Limp",false);}}))yield return null;
        float dropWell=Mean(wellB)-Mean(wellA),dropSick=Mean(sickB)-Mean(sickA);
        float shareWell=wellStance[0]/Mathf.Max(1e-4f,wellStance[0]+wellStance[1]),shareSick=sickStance[0]/Mathf.Max(1e-4f,sickStance[0]+sickStance[1]);
        Note($"more limp timing ({hurtFoot} is the hurt one): it is the planted foot for {shareSick:P0} of the stride ({sickStance[0]:F2} s against {sickStance[1]:F2} s on the sound foot); healthy {shareWell:P0} ({wellStance[0]:F2}/{wellStance[1]:F2})");
        Ok(shareSick<shareWell-.04f,$"the hurt leg bears the weight for less of the stride ({shareSick:P0} against {shareWell:P0} healthy)");
        float wn=Mathf.Max(1,wellStance[4]),sn=Mathf.Max(1,sickStance[4]);
        float stepHurt=sickStance[2]/sn,stepSound=sickStance[3]/sn,stepWellA=wellStance[2]/wn,stepWellB=wellStance[3]/wn;
        float slideWell=wellStance[5]/Mathf.Max(.01f,wellStance[6]),slideSick=sickStance[5]/Mathf.Max(.01f,sickStance[6]);
        Note($"more limp step length: the hurt foot ranges {stepHurt*100:F1} cm fore and aft under the body a stride, the sound foot {stepSound*100:F1} (healthy {stepWellA*100:F1} / {stepWellB*100:F1}); the planted foot slides {slideSick:F2} m/s over the ground (healthy {slideWell:F2})");
        Ok(stepHurt<stepSound*.88f && stepHurt<stepWellA*.93f,$"the hurt leg takes the shorter step ({stepHurt*100:F1} cm against {stepSound*100:F1} on the sound leg and {stepWellA*100:F1} when healthy)");
        Ok(slideSick<slideWell+.25f,$"and its foot does not skate for it (planted foot {slideSick:F2} m/s over the ground against {slideWell:F2} healthy)");
        Note($"more limp at a walk: limp shown {limp:F2}, carriage {carriage:F2}; the pelvis rides {dropSick*100:F1} cm lower over the hurt leg than over the sound one (healthy {dropWell*100:F1}); the sword hand rides {Mean(sick):F3} m above the pelvis (healthy {Mean(well):F3})");
        Ok(state.Limp>.5f && limp>.3f && dropSick>dropWell+.008f,$"a badly hurt body limps: the pelvis drops over the hurt leg ({dropSick*100:F1} cm lower than over the sound leg; healthy {dropWell*100:F1})");
        Ok(Mean(sick)<Mean(well)-.015f,$"and lets its sword down as it travels (hand {(Mean(well)-Mean(sick))*100:F1} cm lower than when healthy)");
        foreach(var _ in Rest())yield return null;
        // The blows are judged on a whole body, so that they are heavy and not fatal.
        hp.RestoreFullHealth();state.Settle();
        foreach(var _ in Seconds(1.5f))yield return null;
        var tilt=new Dictionary<string,Vector4>();
        foreach(var (name,dir) in new[]{("front",Vector3.forward),("rear",Vector3.back),("left",Vector3.left),("right",Vector3.right)})
        {
            react.Judge(Mathf.RoundToInt(hp.maxHealth*.3f),0,false,dir);
            Vector4 most=default;Vector3 hips0=FromHipsRoot();float moved=0;Vector3 at0=default;float tall=0,far=0;Vector3 atFar=default;
            for(float end=Time.time+.7f;Time.time<end;)
            {
                var d=g.DriveShown;if(Mathf.Abs(d.y)>Mathf.Abs(most.y))most.y=d.y;if(d.w>most.w)most.w=d.w;
                // Where the pelvis is furthest over the ground from where the blow found it; its height is told apart.
                var now=FromHipsRoot()-hips0;float flat=new Vector2(now.x,now.z).magnitude;if(flat>moved){moved=flat;at0=now;}
                if(Mathf.Abs(now.y)>Mathf.Abs(tall))tall=now.y;
                // The earlier measure, kept in the note: the frame furthest in all three directions, height included.
                if(now.magnitude>far){far=now.magnitude;atFar=now;}
                view.Add(cam);
                if(end-Time.time<.6f && end-Time.time>.58f)Shots("More_Hit_"+name,false);
                yield return null;
            }
            most.x=at0.x;most.z=at0.z;tilt[name]=most;
            Note($"more blow from the {name} ({react.Last}, side {react.LastSide}): pelvis gives {at0.x*100:F1} cm right, {at0.z*100:F1} cm ahead, lowers {most.w*100:F1} cm (pelvis height changes {tall*100:F1} cm at most; in the frame furthest in every direction, height included, it is {atFar.x*100:F1} cm right, {atFar.z*100:F1} ahead, {atFar.y*100:F1} up), hips turn {most.y:F1} deg");
            foreach(var _ in Seconds(.5f))yield return null;
        }
        Ok(tilt["front"].z<-.005f && tilt["rear"].z>.005f && tilt["left"].x>.005f && tilt["right"].x<-.005f,
            $"a blow moves the body away from where it came from (front {tilt["front"].z*100:F1} cm, rear {tilt["rear"].z*100:F1} cm ahead; left {tilt["left"].x*100:F1}, right {tilt["right"].x*100:F1} cm to the right)");
        Ok(Mathf.Sign(tilt["left"].y)!=Mathf.Sign(tilt["right"].y) && Mathf.Abs(tilt["right"].y)>1,$"and a blow to one side turns it that way ({tilt["left"].y:F1} against {tilt["right"].y:F1} degrees)");
        view.Save("View_injury");
        Note("view injured walk and four blows: "+view.Text);
        foreach(var _ in Seconds(.2f))yield return null;
        Ok(view.pitchSpan<.01f && view.yawSpan<.01f && view.roll<.01f && view.eyeShift<.001f,$"the limp, the carriage and the blows leave the view alone (pitch {view.pitchSpan:F4}, yaw {view.yawSpan:F4}, roll {view.roll:F4} degrees; eye {view.eyeShift*1000:F2} mm)");
        hp.RestoreFullHealth();state.Settle();hp.Invulnerable=was;
        foreach(var _ in Seconds(1.5f))yield return null;
        Ok(state.Limp<.05f && g.LimpShown<.01f,$"healed, the limp is gone (limp {state.Limp:F2})");
        // ---- joint ranges through the layered poses (R2.6, R2.7) ------------------------------------------------------
        // Interior angle at each elbow and knee, the chest's bend against the pelvis and the head's against the chest,
        // through a sprint, a heavy strike, a crouch, a gathered cast and a heavy blow while badly hurt.
        var span=new Dictionary<string,Vector2>();
        void Span(string k,float v){span[k]=span.TryGetValue(k,out var r)?new Vector2(Mathf.Min(r.x,v),Mathf.Max(r.y,v)):new Vector2(v,v);}
        float Inner(string a,string b,string d)=>Vector3.Angle(B(a).position-B(b).position,B(d).position-B(b).position);
        void Ranges()
        {
            foreach(var side in new[]{"Left","Right"})
            {
                Span("elbow",Inner(side+"UpperArm",side+"LowerArm",side+"Hand"));
                Span("knee",Inner(side+"UpperLeg",side+"LowerLeg",side+"Foot"));
                // Frame by frame (R51B.16): the arm keeps its length (reach is never stretched) and no foot goes under the floor.
                Span("arm"+side,Apart(side+"UpperArm",side+"LowerArm")+Apart(side+"LowerArm",side+"Hand"));
                Span("sole",B(side+"Foot").position.y-p.transform.position.y);
            }
            Span("trunk",Quaternion.Angle(B("Hips").rotation,B("Chest").rotation));
            Span("neck",Quaternion.Angle(B("Chest").rotation,B("Head").rotation));
        }
        Place();
        foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
        foreach(var _ in Seconds(.6f))yield return null;
        Vector2 trunkRest=default;Ranges();trunkRest=new Vector2(span["trunk"].y,span["neck"].y);span.Clear();
        pad.MoveInput(Vector2.up);pad.SprintInput(true);
        for(float end=Time.time+1.8f;Time.time<end;){Ranges();yield return null;}
        foreach(var _ in Rest())yield return null;
        if(c.Request(true))while(c.Attack!=null){Ranges();yield return null;}
        legs.CrouchInput(true);
        for(float end=Time.time+1;Time.time<end;){Ranges();yield return null;}
        legs.CrouchInput(false);
        foreach(var _ in Seconds(.6f))yield return null;
        hp.Invulnerable=false;
        take=Mathf.RoundToInt(hp.CurrentHealth-hp.maxHealth*.3f);if(take>0)hp.TakeDamage(take);state.Settle();
        pad.MoveInput(new Vector2(0,.5f));
        for(float end=Time.time+1.2f;Time.time<end;){Ranges();yield return null;}
        react.Judge(Mathf.RoundToInt(hp.maxHealth*.3f),0,false,Vector3.forward);
        for(float end=Time.time+.8f;Time.time<end;){Ranges();yield return null;}
        foreach(var _ in Rest())yield return null;
        hp.RestoreFullHealth();state.Settle();hp.Invulnerable=was;
        foreach(var _ in Seconds(1))yield return null;
        Note($"more joint ranges (sprint, heavy strike, crouch, injured walk, heavy blow): elbows {span["elbow"].x:F0}-{span["elbow"].y:F0} degrees inside, knees {span["knee"].x:F0}-{span["knee"].y:F0}; chest against pelvis up to {span["trunk"].y:F0} (standing {trunkRest.x:F0}), head against chest up to {span["neck"].y:F0} (standing {trunkRest.y:F0})");
        Ok(span["elbow"].x>=20 && span["knee"].x>=35,$"no elbow or knee folds past a living joint (elbows no tighter than {span["elbow"].x:F0}, knees {span["knee"].x:F0} degrees inside)");
        Ok(span["trunk"].y<=65 && span["neck"].y<=55,$"the layered leans, drives and reactions keep the spine and neck within range (chest against pelvis {span["trunk"].y:F0}, head against chest {span["neck"].y:F0} degrees at most)");
        float stretch=Mathf.Max(span["armLeft"].y-span["armLeft"].x,span["armRight"].y-span["armRight"].x);
        Ok(stretch<.002f && span["sole"].x>-.03f,$"frame by frame through the sprint, the strike, the crouch and the blow no arm changes length ({stretch*1000:F2} mm at most) and no ankle goes under the floor (lowest {span["sole"].x*100:F1} cm above it)");
        Intact("after the corrective trial");
        var clipsRun=ClipsRun();while(clipsRun.MoveNext())yield return null;
    }
    // A trial stepped from EditorApplication.update sits between frames, so the key goes down in the frame about to run
    // (AbilityBindings reads its simulated press by frame number).
    static void HoldKey(int slot)
    {
        AbilityBindings.SimPress(slot);
        var f=typeof(AbilityBindings).GetField("simDownFrame",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
        if(f?.GetValue(null) is int[] frames)frames[slot]=Time.frameCount+1;
    }
    // The asset the Inspector edits (Decision rule 2): made once with the defaults the code carries.
    public static void Tuning()
    {
        const string path="Assets/Resources/Loadout/RigTuning.asset";
        if(!UnityEditor.AssetDatabase.LoadAssetAtPath<RigTuning>(path))
        {
            UnityEditor.AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<RigTuning>(),path);
            UnityEditor.AssetDatabase.SaveAssets();
        }
        Debug.Log("RIG tuning asset at "+path+": "+(UnityEditor.AssetDatabase.LoadAssetAtPath<RigTuning>(path)!=null));
        UnityEditor.EditorApplication.Exit(0);
    }
    // Hides every effect, light and other body for a capture of the player's body alone; Unbare puts them back.
    // ---- R6.16-R6.26: what the arms do in a cast, measured ----------------------------------------------------------
    struct ArmSample { public float t,along;public bool released;public Vector3 lead,other;public float apart,leadHigh,otherHigh; }
    static ArmSample ArmNow(CastSchoolArms sa,float t)
    {
        var chest=B("Chest");int side=sa.Side;
        Vector3 Rel(int which)
        {
            string n=which==0?"Left":"Right";
            var up=B(n+"UpperArm");var fore=B(n+"LowerArm");var hand=B(n+"Hand");
            float len=Vector3.Distance(up.position,fore.position)+Vector3.Distance(fore.position,hand.position);
            var v=Quaternion.Inverse(chest.rotation)*(hand.position-up.position)/len;
            if(which==0)v.x=-v.x;
            return v;
        }
        return new ArmSample{t=t,along=sa.Along,released=sa.Released,lead=Rel(side),other=Rel(1-side),apart=Vector3.Distance(B("LeftHand").position,B("RightHand").position),
            leadHigh=B(side==0?"LeftHand":"RightHand").position.y-p.transform.position.y,otherHigh=B(side==0?"RightHand":"LeftHand").position.y-p.transform.position.y};
    }
    sealed class ArmMeasure
    {
        // sweep: degrees the leading hand goes round the shoulder in the level plane on release. circle: degrees it goes
        // round in the plane facing the watcher, gather and release together. quick: seconds for nine tenths of the
        // release path. speed: fastest, arm lengths a second. bent: path length over the straight line. reach: furthest
        // from the shoulder. travel: straight-line length of the release. drop: how far it comes down on release.
        // ahead: how far forward it goes on release. apart0/apart1: metres between the hands at the gather's end and the
        // release's end. low: the higher hand's height above the floor at its lowest. lead0, other0, lead1, other1: where the hands are at
        // the end of the gather and of the release.
        public float sweep,circle,circleRelease,quick,speed,bent,reach,travel,drop,ahead,apart0,apart1,still,otherAhead,over,held,size,whole;
        public Vector3 lead0,other0,lead1,other1,leadMid,otherMid;public int samples;
        public string Text=>$"gathered at lead ({lead0.x:F2},{lead0.y:F2},{lead0.z:F2}) other ({other0.x:F2},{other0.y:F2},{other0.z:F2}); released to lead ({lead1.x:F2},{lead1.y:F2},{lead1.z:F2}) other ({other1.x:F2},{other1.y:F2},{other1.z:F2}); sweep {sweep:F0} deg, circle {circle:F0} deg ({circleRelease:F0} on release), nine tenths of the release in {quick:F2} s, fastest {speed:F1} arm lengths/s, path {bent:F2} x the straight line, reach {reach:F2}, travel {travel:F2}, drop {drop:F2}, ahead {ahead:F2}, hands {apart0*100:F0} then {apart1*100:F0} cm apart, overshoot {over:F3}, {samples} samples";
        static float Turned(List<Vector2> pts)
        {
            if(pts.Count<3)return 0;
            var mid=new Vector2(pts.Average(q=>q.x),pts.Average(q=>q.y));float sum=0;
            for(int i=1;i<pts.Count;i++)
            {
                var a=pts[i-1]-mid;var b=pts[i]-mid;
                if(a.sqrMagnitude<1e-5f || b.sqrMagnitude<1e-5f)continue;
                sum+=Vector2.SignedAngle(a,b);
            }
            return Mathf.Abs(sum);
        }
        public static ArmMeasure Of(List<ArmSample> all)
        {
            var m=new ArmMeasure{samples=all.Count};
            var gather=all.Where(s=>!s.released).ToList();var rel=all.Where(s=>s.released && s.along<1).ToList();
            var after=all.Where(s=>s.released).ToList();
            if(gather.Count==0)gather.Add(all[0]);
            if(rel.Count==0)rel.Add(after.Count>0?after[0]:all[all.Count-1]);
            var g1=gather[gather.Count-1];var r1=after.Count>0?after.FirstOrDefault(s=>s.along>=1).t>0?after.First(s=>s.along>=1):after[after.Count-1]:g1;
            m.lead0=g1.lead;m.other0=g1.other;m.lead1=r1.lead;m.other1=r1.other;m.apart0=g1.apart;m.apart1=r1.apart;
            var midS=rel[rel.Count/2];m.leadMid=midS.lead;m.otherMid=midS.other;
            var path=new List<ArmSample>{g1};path.AddRange(rel);path.Add(r1);
            float az=0,len=0;
            for(int i=1;i<path.Count;i++)
            {
                var a=new Vector2(path[i-1].lead.x,path[i-1].lead.z);var b=new Vector2(path[i].lead.x,path[i].lead.z);
                if(a.sqrMagnitude>.01f && b.sqrMagnitude>.01f)az+=Vector2.SignedAngle(a,b);
                float step=Vector3.Distance(path[i-1].lead,path[i].lead);len+=step;
                float dt=path[i].t-path[i-1].t;if(dt>1e-4f)m.speed=Mathf.Max(m.speed,step/dt);
            }
            m.sweep=Mathf.Abs(az);
            m.travel=Vector3.Distance(g1.lead,r1.lead);m.bent=m.travel>.02f?len/m.travel:1;
            m.circle=Turned(gather.Concat(rel).Select(s=>new Vector2(s.lead.x,s.lead.y)).ToList());
            m.circleRelease=Turned(path.Select(s=>new Vector2(s.lead.x,s.lead.y)).ToList());
            m.quick=0;
            foreach(var s in path)if(Vector3.Distance(s.lead,r1.lead)<=m.travel*.1f){m.quick=s.t-g1.t;break;}
            // held: seconds the arms stay gathered before the release. size: how far the hand goes from where the cast
            // gesture alone had it (the first sample) at the most. whole: seconds from the first movement to the last.
            m.held=gather[gather.Count-1].t-gather[0].t;m.size=all.Max(s=>Vector3.Distance(s.lead,all[0].lead));m.whole=all[all.Count-1].t-all[0].t;
            m.reach=all.Where(s=>!s.released || s.along<1).DefaultIfEmpty(all[0]).Max(s=>s.lead.magnitude);
            m.drop=g1.lead.y-r1.lead.y;m.ahead=r1.lead.z-g1.lead.z;m.otherAhead=r1.other.z-g1.other.z;
            // Past its resting place along the line of the release.
            var line=(r1.lead-g1.lead).normalized;
            m.over=m.travel>.02f?Mathf.Max(0,path.Max(s=>Vector3.Dot(s.lead-g1.lead,line))-m.travel):0;
            // How far the hands move while the release is held, for a guard.
            m.still=rel.Count>1?rel.Max(s=>Vector3.Distance(s.lead,r1.lead)):0;
            return m;
        }
    }
    static void SchoolChecks(Dictionary<string,ArmMeasure> arms,Dictionary<string,float> sinks)
    {
        ArmMeasure M(string n)=>arms.TryGetValue(n,out var m)?m:null;
        string Miss(string n)=>$"{n}: no cast of that school was played";
        var fire=M("Fire");var bolt=M("Lightning");var ice=M("Ice");var arc=M("Arcane");var holy=M("Divine");var heal=M("Healing");
        var dark=M("Dark")??M("Dark channel");var earth=M("Earth");var wind=M("Wind");var call=M("Summoning");var ward=M("Defence");var grav=M("Gravity");
        if(fire==null)Ok(false,Miss("Fire"));
        else Ok(fire.sweep>=120 && fire.travel>.8f,$"Fire is a sweeping release (R6.16): the casting hand is carried {fire.sweep:F0} degrees round the shoulder in one flat arc (120 or more), {fire.travel:F2} arm lengths from where it gathered");
        if(bolt==null)Ok(false,Miss("Lightning"));
        else
        {
            float next=arms.Where(k=>k.Value!=bolt && !k.Key.Contains("toggle")).Max(k=>k.Value.speed);
            Ok(bolt.quick<=.15f && bolt.speed>next*1.5f,$"Lightning is a sharp snap (R6.17): nine tenths of its release is over in {bolt.quick:F2} s (0.15 or less) at {bolt.speed:F1} arm lengths a second, against {next:F1} for the next fastest school");
        }
        if(ice==null)Ok(false,Miss("Ice"));
        else Ok(ice.bent<1.1f && ice.quick>=.35f && ice.over<.02f && ice.ahead>.4f,$"Ice is a controlled extension (R6.18): the hand goes out {ice.ahead:F2} arm lengths along one line (path {ice.bent:F2} x the straight line, under 1.1), taking {ice.quick:F2} s (0.35 or more), and passes its end by {ice.over:F3} (no overshoot)");
        if(arc==null)Ok(false,Miss("Arcane"));
        else Ok(arc.circle>=360,$"Arcane is a rotational gesture (R6.19): the hand draws {arc.circle:F0} degrees of circle in front of the chest (a whole turn or more)");
        if(holy==null)Ok(false,Miss("Divine"));
        else Ok(holy.lead0.y>.25f && holy.other0.y>.25f && holy.lead0.x>.4f && holy.other0.x>.4f && holy.apart1>holy.apart0,$"Divine is an open posture (R6.20): both hands are lifted above the shoulders ({holy.lead0.y:F2} and {holy.other0.y:F2} arm lengths up) and spread to the sides ({holy.lead0.x:F2} and {holy.other0.x:F2} out), {holy.apart0*100:F0} cm apart, opening to {holy.apart1*100:F0}");
        if(heal==null)Ok(false,Miss("Healing"));
        else Ok(heal.apart0<heal.apart1*.6f && heal.lead0.x<0 && heal.other0.x<0,$"Healing is a gathering (R6.21): the hands are drawn together in front of the heart ({heal.apart0*100:F0} cm apart, both inside the shoulders) and then opened to give ({heal.apart1*100:F0} cm)");
        if(dark==null)Ok(false,Miss("Dark"));
        else
        {
            var thrown=new[]{fire,bolt,ice,earth,wind}.Where(x=>x!=null).ToList();
            float least=thrown.Count>0?thrown.Min(x=>x.travel):0;
            Ok(dark.lead0.magnitude<.5f && dark.travel<.3f && dark.travel<least*.6f && dark.reach<.62f,$"Dark is restrained tension (R6.22): the hand is held in at {dark.lead0.magnitude:F2} of the arm's length, lets go only {dark.travel:F2} (the schools that throw let go {least:F2} or more) and never reaches past {dark.reach:F2}");
        }
        if(earth==null)Ok(false,Miss("Earth"));
        else
        {
            float deepest=sinks.Where(k=>k.Key!="Earth").Max(k=>k.Value);sinks.TryGetValue("Earth",out float own);
            Ok(earth.lead0.y<-.4f && earth.other0.y<-.4f && earth.ahead>.6f && earth.otherAhead>.6f && earth.lead1.y<-.2f && own>deepest,$"Earth is a grounded push (R6.23): both hands start low at the hips ({earth.lead0.y:F2} and {earth.other0.y:F2} arm lengths below the shoulders), drive {earth.ahead:F2} and {earth.otherAhead:F2} ahead and stay low ({earth.lead1.y:F2}); the stance is the lowest of any school ({own*100:F1} cm against {deepest*100:F1})");
        }
        if(wind==null)Ok(false,Miss("Wind"));
        else Ok(wind.circleRelease>=300,$"Wind is a circular follow-through (R6.24): after the release the hand is carried {wind.circleRelease:F0} degrees round a circle in front of the body (300 or more) before it runs out ahead");
        if(call==null)Ok(false,Miss("Summoning"));
        else Ok(call.drop>.4f && call.quick>=.45f && Mathf.Abs(call.ahead)<.15f,$"Summoning is a deliberate placement (R6.25): the hand is lowered {call.drop:F2} arm lengths onto one spot (it moves {Mathf.Abs(call.ahead):F2} forward or back) over {call.quick:F2} s (0.45 or more)");
        if(ward==null)Ok(false,Miss("Defence"));
        else Ok(ward.lead0.x<-.15f && ward.other0.x<-.15f && ward.lead0.z>.3f && ward.other0.z>.3f && ward.travel<.2f,$"Defence is a braced guard (R6.26): both forearms are raised across the body (hands {-ward.lead0.x:F2} and {-ward.other0.x:F2} arm lengths inside their shoulders, {ward.lead0.z:F2} and {ward.other0.z:F2} ahead) and held there (they move {ward.travel:F2} on release)");
        // R6.15: press, channel, toggle and charge are told apart by the body alone.
        var press=M("Arcane");var toggle=M("Arcane toggle");var channel=M("Dark channel");var charge=M("Divine charge held");
        if(press==null || toggle==null || channel==null || charge==null)Ok(false,$"press, channel, toggle and charge were not all played (press {press!=null}, toggle {toggle!=null}, channel {channel!=null}, charge {charge!=null})");
        else Ok(toggle.size<press.size*.85f && channel.held>press.held+.6f && charge.held>press.held+.6f,
            $"press, channel, toggle and charge are told apart by the arms (R6.15): a press gathers for {press.held:F2} s and lets go; a toggle is the same gesture made small ({toggle.size:F2} of an arm's length against {press.size:F2}); a channel holds its gather for {channel.held:F2} s until the key is let go; a charge holds and deepens for {charge.held:F2} s before the blow");
        // Every pair of schools is told apart by the arms alone at the end of the gather or half way through the release.
        var full=arms.Where(k=>!k.Key.Contains("toggle") && !k.Key.Contains("Plain") && !k.Key.Contains("Utility") && !k.Key.Contains("charge")).ToList();
        float closest=9;string pair="";
        for(int i=0;i<full.Count;i++)for(int j=i+1;j<full.Count;j++)
        {
            if(full[i].Key.Split(' ')[0]==full[j].Key.Split(' ')[0])continue;
            var x=full[i].Value;var y=full[j].Value;
            float apart=Mathf.Max(Mathf.Max(Vector3.Distance(x.lead0,y.lead0),Vector3.Distance(x.other0,y.other0)),Mathf.Max(Vector3.Distance(x.leadMid,y.leadMid),Vector3.Distance(x.lead1,y.lead1)));
            if(apart<closest){closest=apart;pair=full[i].Key+" and "+full[j].Key;}
        }
        Ok(full.Count>=11 && closest>.3f,$"{full.Count} schools are told apart by the arms alone: the two most alike ({pair}) still differ by {closest:F2} of an arm's length in where a hand is at the gather, half way through the release or at its end (0.3 or more)");
    }
    static List<(Behaviour light,Renderer r)> Bare()
    {
        var list=new List<(Behaviour,Renderer)>();
        var floor=GameObject.Find("Rig floor");
        foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if(!r.enabled || r.forceRenderingOff)continue;
            bool body=r.transform.IsChildOf(visual) && (r is SkinnedMeshRenderer || r is MeshRenderer && (c.Contact.Model && r.transform.IsChildOf(c.Contact.Model) || c.Contact.OffModel && r.transform.IsChildOf(c.Contact.OffModel)));
            if(body || floor && r.transform.IsChildOf(floor.transform))continue;
            r.forceRenderingOff=true;list.Add((null,r));
        }
        foreach(var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(l.enabled && l.type!=LightType.Directional){l.enabled=false;list.Add((l,null));}
        return list;
    }
    static void Unbare(List<(Behaviour light,Renderer r)> list)
    {
        foreach(var (l,r) in list){if(l)l.enabled=true;if(r)r.forceRenderingOff=false;}
    }
    // Section 3 over the clips added since the first pass (the finishing strikes and the two-handed and staff grip
    // book): every frame's fingers are put on the body the way the game does (the fist carried to the new shapes,
    // the joint limits), and each thumb joint is measured against its hinge. The older strike clips are measured the
    // same way beside them.
    static IEnumerator ClipsRun()
    {
        HandSetup();
        Place();
        yield return null;
        var keep=jointBones.Select(t=>t?t.localRotation:Quaternion.identity).ToArray();
        var finger=names.Select(n=>char.IsDigit(n[n.Length-1])).ToArray();
        var sides=new[]{"Left","Right"}.Select(sd=>Enumerable.Range(0,names.Length).Where(i=>finger[i] && names[i].StartsWith(sd)).ToArray()).ToArray();
        var worst=new Dictionary<string,(float tipOff,float midOff,float tipBack,float midBack,string at)>();
        var byShape=new List<string>();
        foreach(var kv in shapes.Where(k=>k.Key.EndsWith("X") || k.Key=="Hand_Fist").OrderBy(k=>k.Key))
        {
            for(int i=0;i<jointBones.Length;i++)if(finger[i] && jointBones[i])jointBones[i].localRotation=kv.Value[i];
            joints.Apply(jointBones);
            byShape.Add($"{kv.Key.Substring(5)} L{Thumb("LeftThumb2").off:F0} R{Thumb("RightThumb2").off:F0}");
        }
        Note("clips hand shapes, thumb middle joint off its hinge: "+string.Join(", ",byShape));
        int frames=0;
        foreach(var (clip,frame,rot) in DungeonGait.AllPoses())
        {
            if(clip.StartsWith("Hand_"))continue;
            string plain=clip.Substring(clip.IndexOf('_')+1);
            bool finish=plain.StartsWith("Finish"),grips=plain.StartsWith("Two") || plain.StartsWith("Staff");
            string group=finish?"finishing strikes":grips?"two-handed and staff book":"older clips";
            for(int i=0;i<jointBones.Length;i++)if(finger[i] && jointBones[i])jointBones[i].localRotation=rot[i];
            for(int sd=0;sd<2;sd++)DungeonGait.CarryFist(jointBones,sides[sd]);
            joints.Apply(jointBones);
            frames++;
            var w=worst.TryGetValue(group,out var was)?was:(0,0,0,0,"");
            foreach(var side in new[]{"Left","Right"})
            {
                var mid=Thumb(side+"Thumb2");var tip=Thumb(side+"Thumb3");
                if(tip.off>w.Item1){w.Item1=tip.off;w.Item5=clip+" "+frame+" "+side;}
                if(mid.off>w.Item2){w.Item2=mid.off;if(w.Item1<=0)w.Item5=clip+" "+frame+" "+side;}
                w.Item3=Mathf.Max(w.Item3,-tip.flex);w.Item4=Mathf.Max(w.Item4,-mid.flex);
            }
            worst[group]=w;
            if(frames%4000==0)yield return null;
        }
        for(int i=0;i<jointBones.Length;i++)if(jointBones[i])jointBones[i].localRotation=keep[i];
        foreach(var kv in worst)
            Note($"clips {kv.Key}: thumb tip at most {kv.Value.tipOff:F1} degrees off its hinge and {kv.Value.tipBack:F1} bent back; middle joint at most {kv.Value.midOff:F1} off its hinge and {kv.Value.midBack:F1} bent back (worst at {kv.Value.at})");
        Note($"clips: {frames} frames measured");
        foreach(var group in new[]{"finishing strikes","two-handed and staff book"})
        {
            if(!worst.TryGetValue(group,out var w)){Ok(false,group+": no clips found");continue;}
            Ok(w.tipOff<=1 && w.tipBack<=1,$"{group}: no thumb tip leaves its hinge or folds back ({w.tipOff:F1} off, {w.tipBack:F1} back at most)");
            float older=worst.TryGetValue("older clips",out var o)?o.midOff:45;
            Ok(w.midOff<=Mathf.Max(30,older+1) && w.midBack<=Mathf.Max(5,o.midBack+1),$"{group}: the thumb's middle joint stays as near its hinge as in the older clips ({w.midOff:F1} off against {older:F1}; bent back {w.midBack:F1} against {o.midBack:F1})");
        }
    }
    // Both hands on a two-handed staff from the first-person eye (the arms of FirstPersonViewModel).
    static IEnumerator TwoRun()
    {
        HandSetup();
        var cam=p.playerCamera;
        foreach(var (label,path) in new[]{("Staff","Loadout/Staff"),("Greatstaff","Loadout/Conduits/ConduitGreatstaff"),("Greatsword","Loadout/Greatsword")})
        {
            Place();
            foreach(var _ in Wield(null,null))yield return null;
            foreach(var _ in Wield(path,null))yield return null;
            var grip=HandGrip.Of(c);
            if(!c.HeldTwoHanded && grip){grip.Request(HandGrip.Hand.Main);for(float end=Time.time+3;Time.time<end && (grip.Busy || !c.HeldTwoHanded);)yield return null;}
            foreach(var _ in Seconds(1.5f))yield return null;
            var haft=c.Contact!=null?c.Contact.Model:null;
            var vm=cam.GetComponentInChildren<FirstPersonViewModel>();var arms=vm?vm.Arms:null;var shown=FirstPersonCheck.Copy(vm,haft);
            if(!haft || arms==null || !shown){Note($"two {label}: weapon model {(bool)haft}, arms {arms!=null}, shown {(bool)shown}, two-handed {c.HeldTwoHanded}");Ok(false,label+": nothing to measure");continue;}
            // How far each palm is from the handle the eye sees, past the handle's own thickness, and whether both wrists are inside the picture.
            var held=FirstPersonCheck.Grip(c.Weapon,haft);
            float Off(int side){float gap=FirstPersonCheck.Gap(arms,side,shown,held,out float past);return Mathf.Max(gap,past);}
            Vector3 Seen(int side)=>cam.WorldToViewportPoint(arms.Bones[arms.Of(side).hand].position);
            var vl=Seen(0);var vr=Seen(1);
            // The lower hand on a long weapon at rest is below the picture by design; on guard with a greatsword it is raised into it.
            bool In(Vector3 v)=>v.z>0 && v.x>0 && v.x<1 && v.y>0 && v.y<1;
            Note($"two {label} (style {(c.Style?c.Style.name:"-")}, shown as {vm.Held.name}, two-handed {c.HeldTwoHanded}, joined {WeaponHold.Joined(c)}): palms {Off(0)*100:F1} and {Off(1)*100:F1} cm off the handle (left, right; {held.radius*200:F1} cm thick); left wrist seen at ({vl.x:F2},{vl.y:F2}), right at ({vr.x:F2},{vr.y:F2}); wrists {(arms.Left.wristAt-arms.Right.wristAt).magnitude*100:F0} cm apart, the body's {Apart("LeftHand","RightHand")*100:F0} cm");
            Ok(c.HeldTwoHanded && !vm.OffHandFree && Off(0)<FirstPersonCheck.HoldGap && Off(1)<FirstPersonCheck.HoldGap && In(vr),$"{label} in both hands: from the eye both hands are on the handle and the upper one is in the picture (wrists at ({vl.x:F2},{vl.y:F2}) and ({vr.x:F2},{vr.y:F2}) of it; palms {Off(0)*100:F1} and {Off(1)*100:F1} cm off it, under {FirstPersonCheck.HoldGap*100:F1})");
            Shots("Two_"+label,false);
            c.SetGuardInput(true);foreach(var _ in Seconds(.7f))yield return null;
            {float worst=Mathf.Max(Off(0),Off(1));vl=Seen(0);vr=Seen(1);bool sword=label=="Greatsword";
            Ok(c.Guarding && worst<FirstPersonCheck.HoldGap && In(vr) && (!sword || In(vl)),$"{label}: and on guard ({worst*100:F1} cm off it at most){(sword?", both in the picture":"")} (wrists at ({vl.x:F2},{vl.y:F2}) and ({vr.x:F2},{vr.y:F2}), guarding {c.Guarding})");}
            c.SetGuardInput(false);foreach(var _ in Rest())yield return null;foreach(var _ in Seconds(.5f))yield return null;
            pad.MoveInput(Vector2.up);
            float run=0;for(float end=Time.time+1.2f;Time.time<end;){run=Mathf.Max(run,Mathf.Max(Off(0),Off(1)));yield return null;}
            Ok(run<FirstPersonCheck.HoldGap && !vm.OffHandFree,$"{label}: and they stay on it at a run ({run*100:F1} cm at most)");
            Shots("Two_"+label+"_Run",false);
            foreach(var _ in Rest())yield return null;
        }
        foreach(var _ in Wield(null,null))yield return null;
    }
    // R51B.16: the planted foot through every standing attack, frame by frame. A foot counts as planted while its ankle
    // is within 2 cm of its standing height; what it travels over the ground then is slide.
    // Ground contact of the feet. The contact is the ball of the foot (the clips turn and roll the foot over it: a pivot,
    // not a slide), so what is measured is how far each ball travels over the ground while it is down.
    sealed class FootMeter
    {
        readonly Transform[] balls={B("LeftToes"),B("RightToes")},ankles={B("LeftFoot"),B("RightFoot")};
        readonly float[] stand;readonly Vector3[] last,lastAnkle;readonly bool[] was={true,true};
        public float slide,ankle,peak,time,planted,along;public string peakAt="";
        public Vector3 way;   // the way the body travels, for the signed slip of a planted foot along it
        readonly float band;
        // ground: each foot is measured against the ground under its own ball (a ray down onto the floor or the ramp),
        // and its slide is taken along that ground, so a walk up, down or across a slope is measured as on the flat.
        readonly bool ground;readonly int floors;
        public float highest,lowest=9;public int misses;
        public FootMeter(float[] standing=null,float band=.02f,bool ground=false)
        {
            this.band=band;this.ground=ground;floors=1<<GameObject.Find("Rig floor").layer;
            stand=standing??balls.Select(f=>f.position.y-p.transform.position.y).ToArray();
            last=balls.Select(f=>f.position).ToArray();lastAnkle=ankles.Select(f=>f.position).ToArray();
        }
        public float[] Standing=>stand;
        // Each ball's height over the ground under it, standing: what "down" is measured from on a slope.
        public static float[] GroundStand()
        {
            int floors=1<<GameObject.Find("Rig floor").layer;
            return new[]{B("LeftToes"),B("RightToes")}.Select(b=>Physics.Raycast(b.position+Vector3.up*.5f,Vector3.down,out var under,2f,floors,QueryTriggerInteraction.Ignore)?b.position.y-under.point.y:0).ToArray();
        }
        public void Sample()
        {
            float dt=Mathf.Max(1e-4f,Time.deltaTime);time+=dt;
            for(int f=0;f<2;f++)
            {
                bool down=balls[f].position.y-p.transform.position.y<stand[f]+band;var level=Vector3.up;
                if(ground)
                {
                    down=false;
                    if(Physics.Raycast(balls[f].position+Vector3.up*.5f,Vector3.down,out var under,2f,floors,QueryTriggerInteraction.Ignore))
                    {
                        float over=balls[f].position.y-under.point.y;
                        down=over<stand[f]+band;level=under.normal;highest=Mathf.Max(highest,over-stand[f]);lowest=Mathf.Min(lowest,over-stand[f]);
                    }
                    else misses++;
                }
                if(down && was[f])
                {
                    float d=Vector3.ProjectOnPlane(balls[f].position-last[f],level).magnitude;
                    planted+=dt;along+=Vector3.Dot(balls[f].position-last[f],way);
                    slide+=d;ankle+=Vector3.ProjectOnPlane(ankles[f].position-lastAnkle[f],Vector3.up).magnitude;
                    if(d/dt>peak){peak=d/dt;peakAt=$"{time:F2} s in, {(f==0?"left":"right")} foot {d*1000:F1} mm in {dt*1000:F1} ms{(c.Attack!=null?$" at {c.Progress:F2} of the strike":"")}";}
                }
                was[f]=down;last[f]=balls[f].position;lastAnkle[f]=ankles[f].position;
            }
        }
        public string Text=>$"the balls of the planted feet slide {slide*100:F1} cm in all (the ankles turn over them {ankle*100:F1} cm), fastest {peak:F2} m/s ({peakAt})";
    }
    // Props built at run time must not push a character they appear inside. A primitive comes with a collider; one that is
    // only destroyed (gone at the end of the frame) is solid for that frame, and the character controller moves the
    // character out of it. Each builder that can be reached is made to build inside the player's capsule here.
    static IEnumerator AfterPhysics(Action act){yield return new WaitForFixedUpdate();act();}
    static IEnumerator PropsRun()
    {
        foreach(var _ in Wield(null,null))yield return null;
        var rows=new List<(string name,float moved,bool counted,string note)>();var solids=new List<int>();
        var holder=new GameObject("Rig props").transform;
        var caster=c.GetComponent<AbilityCaster>();
        const System.Reflection.BindingFlags any=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.FlattenHierarchy;
        // Half in and half out of the capsule's side, as the light's orb was: that is where the controller pushes from.
        Vector3 Chest()=>p.transform.position+Vector3.up*1.2f+p.transform.forward*(shell.radius+.08f);
        // Calls a builder by name with the body's own middle as the place and half a metre as the size.
        object Call(Type type,string method,Func<System.Reflection.ParameterInfo,object> special=null)
        {
            var m=type.GetMethods(any|System.Reflection.BindingFlags.DeclaredOnly).FirstOrDefault(x=>x.Name==method);
            if(m==null)throw new MissingMethodException(type.Name,method);
            var args=m.GetParameters().Select(q=>
            {
                var given=special?.Invoke(q);
                if(given!=null)return given;
                if(q.ParameterType==typeof(Transform))return holder;
                if(q.ParameterType==typeof(PrimitiveType))return PrimitiveType.Sphere;
                if(q.ParameterType==typeof(Vector3))return q.Name.Contains("size")||q.Name.Contains("cale")?Vector3.one*.4f:q.Name.Contains("euler")?Vector3.zero:(object)Chest();
                if(q.ParameterType==typeof(Quaternion))return Quaternion.identity;
                if(q.ParameterType==typeof(string))return q.Name.Contains("material")?"Stone":"Rig prop";
                if(q.ParameterType==typeof(bool))return q.Name.Contains("remove");
                if(q.ParameterType==typeof(float))return q.HasDefaultValue?q.DefaultValue:1f;
                if(q.ParameterType==typeof(AbilityCaster))return caster;
                return q.HasDefaultValue?q.DefaultValue:q.ParameterType.IsValueType?Activator.CreateInstance(q.ParameterType):null;
            }).ToArray();
            return m.Invoke(null,args);
        }
        var spells=AbilityLibrary.All.ToDictionary(a=>a.id);
        var cases=new List<(string name,bool counted,Func<object> make)>
        {
            ("the old way, as a control (a sphere whose collider is only destroyed)",false,()=>{var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.transform.position=Chest();g.transform.localScale=Vector3.one*.4f;UnityEngine.Object.Destroy(g.GetComponent<Collider>());return g;}),
            ("ColliderStrip on the same sphere",true,()=>{var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.transform.position=Chest();g.transform.localScale=Vector3.one*.4f;ColliderStrip.Strip(g);return g;}),
            ("Mage's Light",true,()=>ConjuredLight.Cast(p.transform,LightKind.MageLight)),
            ("Divine Light",true,()=>ConjuredLight.Cast(p.transform,LightKind.DivineLight)),
            ("a spell's projectile",true,()=>{SpellEffect.Projectile(caster,spells["fireball"],Chest(),p.transform.forward);return null;}),
            ("a dungeon fixture part",true,()=>Call(typeof(DungeonFixtures),"Part")),
            ("a world fixture block",true,()=>Call(typeof(Interactable),"Block")),
            ("a trap mechanism part",true,()=>Call(typeof(TrapMechanism),"Part")),
            ("a service prop part",true,()=>Call(typeof(ServiceProps),"Part")),
            ("a generated module's primitive child",true,()=>Call(typeof(DungeonGenerationDirector),"CreatePrimitiveChild")),
            ("a status zone (file held by another worker, not swept)",false,()=>Call(typeof(StatusZone),"Make",q=>q.ParameterType==typeof(Vector3)?p.transform.position:null)),
            ("an ambush sign part (file held by another worker, not swept)",false,()=>Call(typeof(AmbushSigns),"Prim")),
            ("scattered caltrops (file held by another worker, not swept)",false,()=>Call(typeof(ThiefTools),"Scatter",q=>q.ParameterType==typeof(Vector3)?p.transform.position:null)),
        };
        foreach(var (name,counted,make) in cases)
        {
            Place();
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Frames(20))yield return null;
            var from=p.transform.position;float moved=0;string note="";object made=null;
            int solid=0;
            // Built inside the game's own frame, after its physics step and ahead of every Update (so ahead of the
            // controller's move), the way a spell or a builder does it in play. A trial stepped from the editor's update
            // sits between frames, where a deferred Destroy has already gone by the time the controller moves.
            bool built=false;
            Action build=()=>
            {
                try{made=make();}
                catch(Exception e){note="could not be built here: "+(e.InnerException??e).GetType().Name+" "+(e.InnerException??e).Message;}
                Physics.SyncTransforms();
                solid=Physics.OverlapCapsule(p.transform.position+Vector3.up*.4f,p.transform.position+Vector3.up*1.4f,shell.radius,~0,QueryTriggerInteraction.Ignore).Count(k=>k && !k.transform.IsChildOf(p.transform) && k.gameObject.name!="Rig floor");
                built=true;
            };
            c.StartCoroutine(AfterPhysics(build));
            for(int f=0;f<200 && !built;f++)yield return null;
            for(int f=0;f<6;f++){yield return null;moved=Mathf.Max(moved,Vector3.ProjectOnPlane(p.transform.position-from,Vector3.up).magnitude);}
            if(made is Component comp && comp)UnityEngine.Object.Destroy(comp.gameObject);
            else if(made is GameObject go && go)UnityEngine.Object.Destroy(go);
            foreach(Transform child in holder)UnityEngine.Object.Destroy(child.gameObject);
            foreach(var light in UnityEngine.Object.FindObjectsByType<ConjuredLight>(FindObjectsSortMode.None))UnityEngine.Object.Destroy(light.gameObject);
            yield return null;
            rows.Add((name,moved,counted && note=="",note));solids.Add(solid);
            Note($"props {name}: the player moves {moved*1000:F1} mm{(note!=""?" ("+note+")":"")}; solid colliders inside the capsule on the frame it was built: {solid}");
        }
        UnityEngine.Object.Destroy(holder.gameObject);
        var control=rows[0];
        var swept=rows.Where(r=>r.counted).ToList();
        int sweptSolid=0;for(int i=0;i<rows.Count;i++)if(rows[i].counted)sweptSolid=Mathf.Max(sweptSolid,solids[i]);
        Ok(solids[0]>0 && control.moved>.01f,$"the trial can see the fault: a sphere built the old way in the side of the player's capsule is solid there on the frame it is built ({solids[0]} collider; the player moves {control.moved*1000:F1} mm)");
        Ok(swept.Count>=7 && swept.All(r=>r.moved<.001f) && sweptSolid==0,$"{swept.Count} kinds of run-time prop built in the side of the player's capsule leave nothing solid there and move the player 0 mm (largest {(swept.Count>0?swept.Max(r=>r.moved)*1000:-1):F1} mm): {string.Join(", ",swept.Select(r=>r.name))}");
        var held=rows.Select((r,i)=>(r,i)).Where(x=>x.r.name.Contains("held by another")).ToList();
        if(held.Count>0)Note($"props not swept (files held by other workers), solid colliders left in the capsule for a frame: {string.Join("; ",held.Select(x=>$"{x.r.name.Split('(')[0].Trim()} {solids[x.i]} ({x.r.moved*1000:F1} mm{(x.r.note!=""?", "+x.r.note:"")})"))}");
        Place();
    }
    // Every way of travelling, at the ball of the planted foot: how fast it moves over the ground while it is down
    // (it should not), and which way (with the travel: the stride is too short for the speed; against it: too long).
    sealed class GaitRow{public string name;public float speed,rate,slip,share,peak;}
    static IEnumerable GaitCase(string name,Vector2 stick,bool sprint,List<GaitRow> into,float[] standing,float seconds=2.6f,bool ground=false)
    {
        pad.MoveInput(stick);pad.SprintInput(sprint);
        foreach(var _ in Seconds(1.2f))yield return null;
        var m=new FootMeter(standing,.012f,ground);float speed=0;int n=0;float rise=p.transform.position.y;
        for(float end=Time.time+seconds;Time.time<end;)
        {
            yield return null;
            var v=Vector3.ProjectOnPlane(shell.velocity,Vector3.up);
            m.way=v.sqrMagnitude>1e-4f?v.normalized:Vector3.zero;
            m.Sample();speed+=v.magnitude;n++;
        }
        var row=new GaitRow{name=name,speed=speed/Mathf.Max(1,n),rate=m.slide/Mathf.Max(.01f,m.planted),slip=m.along/Mathf.Max(.01f,m.planted),share=m.planted/Mathf.Max(.01f,2*m.time),peak=m.peak};
        into.Add(row);
        if(ground)Note($"gait {name}: climbed {p.transform.position.y-rise:+0.00;-0.00} m while measured; a ball is from {m.lowest*100:F1} to {m.highest*100:F1} cm above its standing height over the ground under it ({m.misses} rays found no ground; standing {standing[0]*100:F1}/{standing[1]*100:F1} cm)");
        Note($"gait {name}: {row.speed:F2} m/s; a planted ball moves {row.rate*100:F0} cm a second over the ground ({row.slip*100:+0;-0} along the travel), fastest {row.peak:F2} m/s; a foot is down {row.share:P0} of the time");
    }
    const float GaitMost=.15f;
    static IEnumerator GaitRun()
    {
        HandSetup();
        foreach(var _ in Wield(null,null))yield return null;
        var state=InjuryState.Of(c);
        float lockWas=RigTuning.Live.gaitLock;
        var kept=new List<GaitRow>();var loose=new List<GaitRow>();
        var keptHill=new List<GaitRow>();var looseHill=new List<GaitRow>();
        foreach(var lockNow in new[]{0f,lockWas})
        {
            RigTuning.Live.gaitLock=lockNow;RigTuning.Live.footGround=lockNow>0?1:0;
            var rows=lockNow>0?kept:loose;
            Place();
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(1))yield return null;
            var standing=new FootMeter().Standing;var standingOver=FootMeter.GroundStand();
            foreach(var (name,stick,sprint) in new[]{("walk",new Vector2(0,.5f),false),("jog",new Vector2(0,1),false),("run",new Vector2(0,1),true),
                ("strafe left",new Vector2(-1,0),false),("strafe right",new Vector2(1,0),false),("strafe right slow",new Vector2(.5f,0),false),
                ("backpedal",new Vector2(0,-1),false),("backpedal slow",new Vector2(0,-.5f),false),("diagonal",new Vector2(.7f,.7f),false)})
            {
                Place();
                foreach(var _ in GaitCase((lockNow>0?"kept ":"free ")+name,stick,sprint,rows,standing))yield return null;
                foreach(var _ in Rest())yield return null;
                foreach(var _ in Seconds(.5f))yield return null;
            }
            // Crouched.
            Place();
            legs.CrouchInput(true);
            foreach(var _ in Seconds(1.2f))yield return null;
            var low=new FootMeter().Standing;
            foreach(var (name,stick) in new[]{("crouch-walk",new Vector2(0,1)),("crouch-walk sideways",new Vector2(1,0)),("crouch-walk back",new Vector2(0,-1))})
            {
                foreach(var _ in GaitCase((lockNow>0?"kept ":"free ")+name,stick,false,rows,low))yield return null;
                pad.MoveInput(Vector2.zero);
                foreach(var _ in Seconds(.6f))yield return null;
            }
            legs.CrouchInput(false);
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(1))yield return null;
            // Limping.
            bool was=hp.Invulnerable;hp.Invulnerable=false;
            int take=Mathf.RoundToInt(hp.CurrentHealth-hp.maxHealth*.12f);
            if(take>0)hp.TakeDamage(take);
            state.Settle();
            foreach(var _ in Seconds(1.2f))yield return null;
            foreach(var (name,stick) in new[]{("limp walk",new Vector2(0,.5f)),("limp jog",new Vector2(0,1))})
            {
                Place();
                foreach(var _ in GaitCase((lockNow>0?"kept ":"free ")+name+$" (limp {state.Limp:F2})",stick,false,rows,standing))yield return null;
                foreach(var _ in Rest())yield return null;
                foreach(var _ in Seconds(.5f))yield return null;
            }
            hp.RestoreFullHealth();state.Settle();hp.Invulnerable=was;
            foreach(var _ in Seconds(1.2f))yield return null;
            // On a 12 degree slope: up it, down it and across it, each foot against the ground under its own ball.
            {
                var ramp=GameObject.Find("Rig ramp");
                if(!ramp)
                {
                    ramp=GameObject.CreatePrimitive(PrimitiveType.Cube);ramp.name="Rig ramp";ramp.layer=GameObject.Find("Rig floor").layer;
                    ramp.transform.SetPositionAndRotation(arena+new Vector3(40,.9f,10),Quaternion.Euler(-12,0,0));ramp.transform.localScale=new Vector3(6,.5f,30);
                    Physics.SyncTransforms();
                }
                var hill=lockNow>0?keptHill:looseHill;
                foreach(var (name,at,yaw,stick,time) in new[]{("walk up a slope",new Vector3(40,.8f,3.2f),0f,new Vector2(0,.5f),2.6f),("jog up a slope",new Vector3(40,.8f,3.2f),0f,new Vector2(0,1),2.2f),
                    ("walk down a slope",new Vector3(40,4.2f,19),180f,new Vector2(0,.5f),2.6f),("jog down a slope",new Vector3(40,4.2f,19),180f,new Vector2(0,1),2.2f),
                    ("walk across a slope",new Vector3(38f,2.6f,12),90f,new Vector2(0,.5f),.9f),("strafe up a slope",new Vector3(40,.8f,3.2f),-90f,new Vector2(1,0),2.2f)})
                {
                    foreach(var _ in Rest())yield return null;
                    shell.enabled=false;p.transform.SetPositionAndRotation(arena+at,Quaternion.Euler(0,yaw,0));shell.enabled=true;Physics.SyncTransforms();
                    foreach(var _ in Seconds(1.4f))yield return null;
                    foreach(var _ in GaitCase((lockNow>0?"kept ":"free ")+name,stick,false,hill,standingOver,time,true))yield return null;
                    if(lockNow>0 && name=="walk down a slope")CombatLabCheck.Capture(p.playerCamera,"Rig/Slope_WalkDown_Side",p.transform.position+Vector3.up*.5f,p.transform.eulerAngles.y+90,.75f);
                    if(lockNow>0 && name=="walk up a slope")CombatLabCheck.Capture(p.playerCamera,"Rig/Slope_WalkUp_Side",p.transform.position+Vector3.up*.5f,p.transform.eulerAngles.y+90,.75f);
                    foreach(var _ in Rest())yield return null;
                    foreach(var _ in Seconds(.4f))yield return null;
                }
                Place();
                foreach(var _ in Seconds(.6f))yield return null;
            }
        }
        RigTuning.Live.gaitLock=lockWas;RigTuning.Live.footGround=1;
        Place();
        if(keptHill.Count>0)
        {
            var worst=keptHill.OrderByDescending(r=>r.rate).First();
            Note($"gait on a slope, planted-ball speed along the ground, cm a second, kept against free: {string.Join("; ",keptHill.Select((r,i)=>$"{r.name.Substring(5)} {r.rate*100:F0} (was {(i<looseHill.Count?looseHill[i].rate*100:-1):F0}; down {r.share:P0} of the time)"))}");
            Ok(keptHill.Count>=6 && worst.rate<GaitMost && keptHill.All(r=>r.share>.1f),$"on a 12 degree slope, {keptHill.Count} ways of travelling (up, down, across, sideways), each foot measured against the ground under its own ball: the ball of a planted foot moves under {GaitMost*100:F0} cm a second along the ground (worst {worst.name.Substring(5)}: {worst.rate*100:F0} cm a second at {worst.speed:F2} m/s), and a foot is down at least {keptHill.Min(r=>r.share):P0} of the time");
        }
        if(kept.Count>0)
        {
            var worst=kept.OrderByDescending(r=>r.rate).First();
            Note($"gait planted-ball speed over the ground, cm a second, kept against free: {string.Join("; ",kept.Select((r,i)=>$"{r.name.Substring(5)} {r.rate*100:F0} (was {(i<loose.Count?loose[i].rate*100:-1):F0})"))}");
            Ok(kept.Count>=14 && worst.rate<GaitMost,$"in {kept.Count} ways of travelling the ball of a planted foot moves under {GaitMost*100:F0} cm a second over the ground (worst {worst.name.Substring(5)}: {worst.rate*100:F0} cm a second at {worst.speed:F2} m/s)");
        }
    }
    const float FeetMost=.05f;
    static IEnumerator FeetRun()
    {
        HandSetup();
        var rows=new List<(string name,float slide)>();
        var others=new List<(string name,float slide)>();
        var moving=new List<(string name,float rate,float walk)>();
        var loose=new Dictionary<string,float>();
        var toggledFree=new List<float>();var toggledHeld=new List<float>();float shoved=0;
        var channelFree=new List<float>();var channelHeld=new List<float>();
        float holdWas=RigTuning.Live.footHold,strideWas=RigTuning.Live.strideKeep,lockWas=RigTuning.Live.gaitLock;
        AbilityCaster.AnyScene=true;
        var caster=c.GetComponent<AbilityCaster>();
        foreach(var holdNow in new[]{0f,holdWas})
        {
            string mode=holdNow>0?"held":"free";
            RigTuning.Live.footHold=holdNow;RigTuning.Live.strideKeep=holdNow>0?strideWas:0;RigTuning.Live.gaitLock=holdNow>0?lockWas:0;
            // ---- standing strikes ------------------------------------------------------------------------------------
            foreach(var (label,path,two) in new[]{("Fists",(string)null,false),("Sword","Loadout/Wayfarer",false),("Greatsword","Loadout/Greatsword",true),("Staff two-handed","Loadout/Staff",true)})
            {
                Place();
                foreach(var _ in Wield(null,null))yield return null;
                if(path!=null)foreach(var _ in Wield(path,null))yield return null;
                var grip=HandGrip.Of(c);
                if(two && !c.HeldTwoHanded && grip){grip.Request(HandGrip.Hand.Main);for(float end=Time.time+3;Time.time<end && (grip.Busy || !c.HeldTwoHanded);)yield return null;}
                foreach(var heavy in new[]{false,true})
                {
                    foreach(var _ in Rest())yield return null;
                    foreach(var _ in Seconds(1))yield return null;
                    c.RefillReserves();
                    var m=new FootMeter();Vector3 from=p.transform.position;string clip="-";
                    if(!c.Request(heavy)){Note($"feet {label} {(heavy?"heavy":"light")}: not started");continue;}
                    while(c.Attack!=null){clip=c.Attack.clip;yield return null;m.Sample();}
                    // And the moment after: what the strike leaves is put right in view too.
                    for(float end=Time.time+.6f;Time.time<end;){yield return null;m.Sample();}
                    float root=Vector3.ProjectOnPlane(p.transform.position-from,Vector3.up).magnitude;
                    if(holdNow>0)rows.Add(($"{label} {(heavy?"heavy":"light")} ({clip})",m.slide));
                    Note($"feet {mode} {label} {(heavy?"heavy":"light")} ({clip}): {m.Text}; the body itself travels {root*100:F1} cm");
                }
            }
            // ---- a guard raised and a deflection ---------------------------------------------------------------------
            foreach(var _ in Wield(null,null))yield return null;
            foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
            Place();
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(1))yield return null;
            {
                var m=new FootMeter();
                var foe=new GameObject("Rig striker").transform;foe.position=p.transform.position+p.transform.forward*1.4f;
                var strikes=Resources.Load<MonsterDefinition>("Hunt/Scavenger").attacks;
                var strike=strikes.FirstOrDefault(k=>k.blockable)??strikes[0];
                c.SetGuardInput(true);
                yield return null;m.Sample();yield return null;m.Sample();
                bool turned=false;
                for(int tries=0;tries<14 && !turned;tries++)
                {
                    turned=c.Deflect(new CombatImpact(foe,p.transform.position+Vector3.up*1.2f,"rig.parry","trial",10,1,2,strike));
                    if(!turned){c.SetGuardInput(false);yield return null;m.Sample();c.SetGuardInput(true);yield return null;m.Sample();}
                }
                for(float end=Time.time+.9f;Time.time<end;){yield return null;m.Sample();}
                c.SetGuardInput(false);
                for(float end=Time.time+.6f;Time.time<end;){yield return null;m.Sample();}
                UnityEngine.Object.Destroy(foe.gameObject);
                if(holdNow>0)others.Add(("guard and deflection",m.slide));
                Note($"feet {mode} guard and deflection (deflected {turned}): {m.Text}");
            }
            // ---- casts, a few schools --------------------------------------------------------------------------------
            if(caster)
            {
                CharacterSkills.UseStore("Dungeon.Character.Skills.Test.Rig");
                foreach(var a in AbilityLibrary.All)if(a.unavailable==null)CharacterSkills.Learn(a.id,out _);
                foreach(var _ in Wield(null,null))yield return null;
                foreach(var _ in Wield("Loadout/Staff",null))yield return null;
                Place();
                var schools=new[]{AbilityDiscipline.Pyromancy,AbilityDiscipline.Cryomancy,AbilityDiscipline.DivineMagic,AbilityDiscipline.Necromancy,AbilityDiscipline.Arcana};
                foreach(var school in schools)
                {
                    bool began=false;AbilityDefinition spell=null;FootMeter m=null;
                    foreach(var a in AbilityLibrary.All.Where(a=>a.unavailable==null && a.resource==AbilityResource.Mana && a.discipline==school && CastRules.Mode(a)==CastMode.Press).OrderByDescending(a=>a.castTime))
                    {
                        foreach(var _ in Rest())yield return null;
                        caster.ResetCooldowns();c.RefillReserves();hp.RestoreFullHealth();
                        foreach(var _ in Seconds(.8f))yield return null;
                        m=new FootMeter();spell=a;
                        began=caster.CastFor(a);
                        if(began)break;
                    }
                    if(!began){Note($"feet {mode} cast {school}: no press spell began");continue;}
                    for(float end=Time.time+Mathf.Max(1.6f,spell.castTime+1.4f);Time.time<end;){yield return null;m.Sample();}
                    if(caster.Pending!=null){caster.CastFor(spell);foreach(var _ in Seconds(.3f))yield return null;}
                    if(holdNow>0)others.Add(($"cast {spell.id}",m.slide));
                    Note($"feet {mode} cast {school} ({spell.id}, wind-up {spell.castTime:F2} s, profile '{DungeonGait.CastBody.For(spell).name}'): {m.Text}");
                }
                // A held charge.
                {
                    var spell=AbilityLibrary.All.FirstOrDefault(a=>a.id=="divine_smite");
                    if(spell!=null)
                    {
                        foreach(var _ in Rest())yield return null;
                        caster.ResetCooldowns();c.RefillReserves();hp.RestoreFullHealth();
                        CharacterSkills.Equip(0,spell.id,out _);
                        foreach(var _ in Seconds(.8f))yield return null;
                        var m=new FootMeter();
                        HoldKey(0);
                        for(float end=Time.time+1.6f;Time.time<end;){yield return null;m.Sample();}
                        AbilityBindings.SimRelease(0);
                        for(float end=Time.time+1.4f;Time.time<end;){yield return null;m.Sample();}
                        if(holdNow>0)others.Add(("charged divine_smite",m.slide));
                        Note($"feet {mode} charged cast (divine_smite, {caster.LastResult}): {m.Text}");
                    }
                }
            }
            // ---- a channelled and a toggled cast --------------------------------------------------------------------
            if(caster)
            {
                foreach(var _ in Wield(null,null))yield return null;
                foreach(var _ in Wield("Loadout/Staff",null))yield return null;
                Place();
                var held=AbilityLibrary.All.Where(a=>a.unavailable==null && a.resource==AbilityResource.Mana && CastRules.Mode(a)==CastMode.Hold).OrderByDescending(a=>a.castTime).ToList();
                var mark=UnityEngine.Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,arena+Vector3.forward*7,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();
                yield return null;yield return null;
                mark.Life.ConfigureState(50000,50000,false);
                bool channelled=false;
                foreach(var a in held)
                {
                    foreach(var _ in Rest())yield return null;
                    caster.ResetCooldowns();c.RefillReserves();hp.RestoreFullHealth();
                    Place();mark.transform.SetPositionAndRotation(p.transform.position+p.transform.forward*7,Quaternion.Euler(0,180,0));Physics.SyncTransforms();
                    CharacterSkills.Equip(0,a.id,out _);
                    foreach(var _ in Seconds(.8f))yield return null;
                    var m=new FootMeter();float sustained=0;
                    // The creature the channel is aimed at is kept where it stands for the cast. Left to itself it walked up
                    // and struck the caster about two seconds in, and the knock-back of its blow (4.6 cm of the caster's
                    // whole body, a mechanic of its own) was being read as the cast's footwork.
                    var markAt=mark.transform.position;mark.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var walker);
                    void Keep(){if(walker && walker.enabled && walker.isOnNavMesh)walker.Warp(markAt);else mark.transform.position=markAt;}
                    HoldKey(0);
                    bool struck=false;var rootFrom=p.transform.position;float rootMoved=0;
                    for(float end=Time.time+2.6f;Time.time<end;){yield return null;Keep();m.Sample();if(caster.Stage==CastStage.Sustained)sustained+=Time.deltaTime;struck|=c.Phase==CombatPhase.Stagger;rootMoved=Mathf.Max(rootMoved,Vector3.ProjectOnPlane(p.transform.position-rootFrom,Vector3.up).magnitude);}
                    AbilityBindings.SimRelease(0);
                    for(float end=Time.time+1f;Time.time<end;){yield return null;Keep();m.Sample();struck|=c.Phase==CombatPhase.Stagger;rootMoved=Mathf.Max(rootMoved,Vector3.ProjectOnPlane(p.transform.position-rootFrom,Vector3.up).magnitude);}
                    if(sustained<.2f)continue;
                    channelled=true;
                    if(holdNow>0)others.Add(($"channel {a.id}",m.slide));
                    Note($"feet {mode} channelled cast ({a.id}, sustained {sustained:F2} s, struck meanwhile {struck}, the caster's own position moves {rootMoved*1000:F1} mm): {m.Text}");
                    if(!struck)(holdNow>0?channelHeld:channelFree).Add(m.slide);
                    break;
                }
                if(!channelled)Note($"feet {mode} channelled cast: none could be sustained here");
                UnityEngine.Object.Destroy(mark.gameObject);
                var toggle=AbilityLibrary.All.FirstOrDefault(a=>a.unavailable==null && a.resource==AbilityResource.Mana && CastRules.Mode(a)==CastMode.Toggle);
                if(toggle!=null)
                {
                    // Five times over: the pose under a toggle must not move the feet at all, with the holds off as well.
                    for(int round=0;round<5;round++)
                    {
                        foreach(var _ in Rest())yield return null;
                        caster.ResetCooldowns();c.RefillReserves();hp.RestoreFullHealth();
                        Place();
                        foreach(var _ in Seconds(.8f))yield return null;
                        var m=new FootMeter();
                        bool on=caster.CastFor(toggle);
                        Vector3 castFrom=p.transform.position;
                        for(float end=Time.time+1.8f;Time.time<end;){yield return null;m.Sample();shoved=Mathf.Max(shoved,Vector3.ProjectOnPlane(p.transform.position-castFrom,Vector3.up).magnitude);}
                        caster.CastFor(toggle);
                        for(float end=Time.time+1f;Time.time<end;){yield return null;m.Sample();}
                        if(on)(holdNow>0?toggledHeld:toggledFree).Add(m.slide);
                        if(holdNow>0 && on && round==0)others.Add(($"toggle {toggle.id}",m.slide));
                        Note($"feet {mode} toggled cast {round+1} of 5 ({toggle.id}, began {on}, {caster.LastResult}): {m.Text}");
                    }
                }
                else Note($"feet {mode} toggled cast: no toggle spell in the library");
            }
            // ---- a crouched strike, a landing, and a strike on a slope -----------------------------------------------
            foreach(var _ in Wield(null,null))yield return null;
            foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
            Place();
            foreach(var _ in Rest())yield return null;
            legs.CrouchInput(true);
            foreach(var _ in Seconds(1.4f))yield return null;
            c.RefillReserves();
            {
                var m=new FootMeter();string clip="-";
                if(c.Request(false))
                {
                    while(c.Attack!=null){clip=c.Attack.clip;yield return null;m.Sample();}
                    for(float end=Time.time+.6f;Time.time<end;){yield return null;m.Sample();}
                    if(holdNow>0)others.Add(($"crouched strike {clip}",m.slide));
                    Note($"feet {mode} crouched strike ({clip}): {m.Text}");
                }
                else Note($"feet {mode} crouched strike: not started");
            }
            legs.CrouchInput(false);
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(1.2f))yield return null;
            {
                // A jump on the spot: from the frame the body is on the ground again.
                var standing=new FootMeter().Standing;
                pad.JumpInput(true);
                yield return null;pad.JumpInput(false);
                float left=0;bool flew=false;
                for(float end=Time.time+2;Time.time<end && !(flew && shell.isGrounded);){yield return null;if(!shell.isGrounded){flew=true;left+=Time.deltaTime;}}
                var m=new FootMeter(standing);
                for(float end=Time.time+1.2f;Time.time<end;){yield return null;m.Sample();}
                if(holdNow>0 && flew)others.Add(("landing from a jump",m.slide));
                Note($"feet {mode} landing from a jump on the spot (in the air {left:F2} s): {m.Text}");
            }
            {
                var ramp=GameObject.Find("Rig ramp");
                if(!ramp)
                {
                    ramp=GameObject.CreatePrimitive(PrimitiveType.Cube);ramp.name="Rig ramp";ramp.layer=GameObject.Find("Rig floor").layer;
                    ramp.transform.SetPositionAndRotation(arena+new Vector3(40,.9f,10),Quaternion.Euler(-12,0,0));ramp.transform.localScale=new Vector3(6,.5f,30);
                    Physics.SyncTransforms();
                }
                foreach(var _ in Rest())yield return null;
                shell.enabled=false;p.transform.SetPositionAndRotation(arena+new Vector3(40,1.6f,8),Quaternion.identity);shell.enabled=true;Physics.SyncTransforms();
                foreach(var _ in Seconds(1.6f))yield return null;
                c.RefillReserves();
                float height=p.transform.position.y-arena.y;
                foreach(var heavy in new[]{false,true})
                {
                    foreach(var _ in Rest())yield return null;
                    foreach(var _ in Seconds(.8f))yield return null;
                    var m=new FootMeter(null,.03f);string clip="-";
                    if(!c.Request(heavy)){Note($"feet {mode} slope strike: not started");continue;}
                    while(c.Attack!=null){clip=c.Attack.clip;yield return null;m.Sample();}
                    for(float end=Time.time+.6f;Time.time<end;){yield return null;m.Sample();}
                    if(holdNow>0)others.Add(($"slope {clip}",m.slide));
                    Note($"feet {mode} strike standing on a 12 degree slope ({clip}, {height:F2} m up it): {m.Text}");
                }
                Place();
                foreach(var _ in Seconds(.6f))yield return null;
            }
            // ---- strikes on the move ---------------------------------------------------------------------------------
            foreach(var (label,path,two) in new[]{("Fists",(string)null,false),("Sword","Loadout/Wayfarer",false),("Greatsword","Loadout/Greatsword",true)})
            {
                foreach(var _ in Wield(null,null))yield return null;
                if(path!=null)foreach(var _ in Wield(path,null))yield return null;
                var grip=HandGrip.Of(c);
                if(two && !c.HeldTwoHanded && grip){grip.Request(HandGrip.Hand.Main);for(float end=Time.time+3;Time.time<end && (grip.Busy || !c.HeldTwoHanded);)yield return null;}
                foreach(var stick in new[]{new Vector2(0,1),new Vector2(1,0),new Vector2(0,-1)})
                {
                    Place();
                    foreach(var _ in Rest())yield return null;
                    foreach(var _ in Seconds(.6f))yield return null;
                    c.RefillReserves();
                    var standing=new FootMeter().Standing;
                    pad.MoveInput(stick);
                    foreach(var _ in Seconds(.9f))yield return null;
                    var walk=new FootMeter(standing,.012f);float walkSpeed=0;int n=0;
                    for(float end=Time.time+1.2f;Time.time<end;){yield return null;walk.Sample();walkSpeed+=Vector3.ProjectOnPlane(shell.velocity,Vector3.up).magnitude;n++;}
                    walkSpeed/=Mathf.Max(1,n);
                    var m=new FootMeter(standing,.012f);float speed=0;n=0;string clip="-";
                    if(!c.Request(false)){pad.MoveInput(Vector2.zero);Note($"feet {label} moving: not started");continue;}
                    while(c.Attack!=null){clip=c.Attack.clip;yield return null;m.Sample();speed+=Vector3.ProjectOnPlane(shell.velocity,Vector3.up).magnitude;n++;}
                    speed/=Mathf.Max(1,n);
                    pad.MoveInput(Vector2.zero);
                    string way=stick.y>0?"forward":stick.y<0?"backward":"sideways";
                    if(holdNow>0)moving.Add(($"{label} {way} ({clip})",m.slide/Mathf.Max(.01f,m.time),walk.slide/Mathf.Max(.01f,walk.time)));
                    else loose[$"{label} {way} ({clip})"]=m.slide/Mathf.Max(.01f,m.time);
                    Note($"feet {mode} {label} striking while walking {way} ({clip}, {speed:F2} m/s; walking alone {walkSpeed:F2} m/s): planted balls slide {m.slide/Mathf.Max(.01f,m.time)*100:F1} cm a second through the strike ({m.slide*100:F1} cm in {m.time:F2} s, fastest {m.peak:F2} m/s, {m.peakAt}) against {walk.slide/Mathf.Max(.01f,walk.time)*100:F1} cm a second walking alone");
                    foreach(var _ in Seconds(.5f))yield return null;
                }
            }
        }
        RigTuning.Live.footHold=holdWas;RigTuning.Live.strideKeep=strideWas;RigTuning.Live.gaitLock=lockWas;
        foreach(var _ in Wield(null,null))yield return null;
        float worst=rows.Count>0?rows.Max(r=>r.slide):9;
        Ok(rows.Count>=8 && worst<FeetMost,$"through {rows.Count} standing attacks, and the moment after each, the ball of no planted foot slides more than {FeetMost*100:F0} cm in all (worst {worst*100:F1} cm: {(rows.Count>0?rows.OrderByDescending(r=>r.slide).First().name:"-")})");
        float worstOther=others.Count>0?others.Max(r=>r.slide):9;
        Ok(others.Count>=11 && worstOther<FeetMost,$"through {others.Count} other standing actions ({string.Join(", ",others.Select(o=>o.name))}) the ball of no planted foot slides more than {FeetMost*100:F0} cm in all (worst {worstOther*100:F1} cm: {(others.Count>0?others.OrderByDescending(r=>r.slide).First().name:"-")})");
        Ok(toggledFree.Count==5 && toggledHeld.Count==5 && toggledFree.Max()<.02f && toggledHeld.Max()<.02f && shoved<.005f,
            $"a toggled cast leaves the feet where they are, five times over: the ball of a planted foot slides at most {(toggledHeld.Count>0?toggledHeld.Max()*100:-1):F1} cm in all, and {(toggledFree.Count>0?toggledFree.Max()*100:-1):F1} cm with the foot holds switched off (the pose itself; each under 2 cm); the caster's own position moves {shoved*1000:F1} mm as the light appears");
        Ok(channelFree.Count==1 && channelHeld.Count==1 && channelFree[0]<.02f && channelHeld[0]<.02f,
            $"a channelled cast leaves the feet where they are: the ball of a planted foot slides {(channelHeld.Count>0?channelHeld[0]*100:-1):F1} cm in all, and {(channelFree.Count>0?channelFree[0]*100:-1):F1} cm with the foot holds switched off (each under 2 cm, the caster not struck meanwhile)");
        if(moving.Count>0)
        {
            var bad=moving.OrderByDescending(r=>r.rate-r.walk).First();
            float least=1;string leastAt="-";
            foreach(var r in moving)if(loose.TryGetValue(r.name,out float was) && was>0 && 1-r.rate/was<least){least=1-r.rate/was;leastAt=r.name;}
            Note($"feet moving strikes, slide a second with the stride kept against planted legs: {string.Join("; ",moving.Select(r=>$"{r.name} {r.rate*100:F0} (was {(loose.TryGetValue(r.name,out float w)?w*100:-1):F0}, walking alone {r.walk*100:F0})"))}");
            Ok(moving.Count>=9 && bad.rate<bad.walk+.2f && least>.4f,$"a strike thrown on the move leaves the legs their stride: in {moving.Count} cases the planted feet slide at most {(bad.rate-bad.walk)*100:F0} cm a second more than walking alone ({bad.name}), and at least {least:P0} less than with the legs planted ({leastAt})");
        }
        // Strips of frames for the eye: a slow turn on the spot, a strafe, and the stepping strikes over walking legs.
        {
            void Frame(string name,int k,float yaw,float height=.5f,float zoom=.75f)=>CombatLabCheck.Capture(p.playerCamera,$"Rig/Strip_{name}_{k}",p.transform.position+Vector3.up*height,yaw,zoom);
            foreach(var _ in Wield(null,null))yield return null;
            foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
            if(look1<=0)foreach(var _ in Calibrate())yield return null;
            Place();
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Seconds(1))yield return null;
            {
                var m=new FootMeter();
                pad.LookInput(new Vector2(look1>0?45/look1:0,0));
                float y0=p.transform.eulerAngles.y,t0=Time.time;
                for(int k=0;k<8;k++){for(int f=0;f<14;f++){yield return null;m.Sample();}Frame("SlowTurn",k,180,.5f,.75f);}
                float turned=Mathf.Abs(Mathf.DeltaAngle(y0,p.transform.eulerAngles.y));
                pad.LookInput(Vector2.zero);
                for(float end=Time.time+.8f;Time.time<end;){yield return null;m.Sample();}
                Note($"feet turning slowly on the spot ({turned:F0} degrees in {Time.time-t0-.8f:F1} s): {m.Text}");
            }
            Place();
            foreach(var _ in Rest())yield return null;
            pad.MoveInput(new Vector2(1,0));
            foreach(var _ in Seconds(1))yield return null;
            for(int k=0;k<8;k++){foreach(var _ in Frames(3))yield return null;Frame("Strafe",k,p.transform.eulerAngles.y+180);}
            foreach(var (name,stick,yaw) in new[]{("StepSide",new Vector2(1,0),180f),("StepBack",new Vector2(0,-1),90f)})
            {
                Place();
                foreach(var _ in Rest())yield return null;
                c.RefillReserves();
                pad.MoveInput(stick);
                foreach(var _ in Seconds(.9f))yield return null;
                if(c.Request(false))
                {
                    string clip=c.Attack!=null?c.Attack.clip:"-";
                    for(int k=0;k<8 && c.Attack!=null;k++){Frame(name,k,p.transform.eulerAngles.y+yaw,.8f,1f);foreach(var _ in Frames(5))yield return null;}
                    Note($"feet strip {name}: {clip}");
                }
            }
            foreach(var _ in Rest())yield return null;
        }
        // One capture of a strike on the move, for the eye.
        {
            foreach(var _ in Wield(null,null))yield return null;
            foreach(var _ in Wield("Loadout/Wayfarer",null))yield return null;
            Place();
            foreach(var _ in Rest())yield return null;
            pad.MoveInput(new Vector2(0,1));
            foreach(var _ in Seconds(.9f))yield return null;
            if(c.Request(false))
            {
                while(c.Attack!=null && c.Progress<.45f)yield return null;
                Shots("Feet_MovingCut",false);
            }
            pad.MoveInput(Vector2.zero);
            foreach(var _ in Rest())yield return null;
            foreach(var _ in Wield(null,null))yield return null;
            Place();
            foreach(var _ in Seconds(1))yield return null;
            if(c.Request(false))
            {
                while(c.Attack!=null && c.Progress<.12f)yield return null;
                Shots("Feet_FirstJabStep",false);
                while(c.Attack!=null)yield return null;
            }
            foreach(var _ in Rest())yield return null;
        }
    }
    static Vector3 FromHipsRoot()=>visual.InverseTransformPoint(B("Hips").position);
}
