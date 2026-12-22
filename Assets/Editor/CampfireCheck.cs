using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Sitting at the camp fire, in play mode: who may have which seat, what the menu can do meanwhile, every way of being
// interrupted, and what is left in the hands afterwards.
//   -executeMethod CampfireCheck.Run   prints "SEAT results N checks, M failures"
[InitializeOnLoad]
public static class CampfireCheck
{
    const string Key="Dungeon.CampfireCheck",Store="Dungeon.CampfireCheck.Skills";
    static int count,errors;static IEnumerator<object> job;static string was;static bool still;
    static CampfireCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("SEAT FAIL "+what);}else Debug.Log("SEAT ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){was=CharacterSkills.StorageKey;CharacterSkills.UseStore(Store);CharacterSkills.ResetCharacter();StartingArmory.Forget();StartingArmory.Enabled=true;still=GameSettings.ReducedMotion;}
        try{job??=Play();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);errors++;}
        CharacterSkills.ResetCharacter();StartingArmory.Forget();CharacterSkills.UseStore(was);GameSettings.ReducedMotion=still;
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
        Debug.Log($"SEAT results {count} checks, {errors} failures");EditorApplication.Exit(errors>0?1:0);
    }
    static PlayerAttack me;static CombatController fight;static CharacterController body;static HubMenu menu;static HubStop fire;static StarterAssets.FirstPersonController motor;
    static CampfireSeat Mine=>me.TryGetComponent<CampfireSeat>(out var s)?s:null;
    static bool Sitting=>Mine && Mine.Index>=0;
    static void Put(Vector3 at){body.enabled=false;me.transform.position=at;body.enabled=true;Physics.SyncTransforms();}
    static float EyeY=>motor.CinemachineCameraTarget.transform.localPosition.y;
    static IEnumerable<object> Wait(float s)=>TrialWait.Seconds(s);
    static int Shown(Transform t)=>t?t.GetComponentsInChildren<Renderer>().Count(r=>r.enabled):0;
    static bool Props=>GameObject.Find("Journal") || GameObject.Find("Quill") || CampHub.Current.Seats.Any(s=>s.Find("InkPot"));
    static int Marks(string name){var b=GameObject.Find("Journal");return b?b.GetComponentsInChildren<Transform>().Count(t=>t.name==name):0;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>() && CampHub.Current,90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        me=DungeonParty.Local<PlayerAttack>();fight=me.GetComponent<CombatController>();body=me.GetComponent<CharacterController>();
        motor=me.GetComponent<StarterAssets.FirstPersonController>();menu=HubMenu.For(me);fire=HubStop.Of(StopKind.Fire);
        var hub=CampHub.Current;var bag=me.GetComponent<Inventory>();var hp=me.GetComponent<Health>();
        Ok(CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out var kit) && StartingArmory.Claim(StartingArmory.Suggest(StartingPreset.Knight),bag,out kit),"a knight with their first gear: "+kit);
        // A sword in the hand, to be put by and given back.
        var sword=bag.Gear(GearSlot.MainHand);
        var home=fire.transform.position+new Vector3(.2f,.1f,2.6f);
        Put(home);foreach(var _ in Wait(.5f))yield return null;
        float eye=EyeY;int weapon=Shown(fight.Contact.Model);
        Ok(hub.Seats.Count==4,"four seats round the fire");
        Ok(weapon>0,"a weapon is in the hand before sitting");
        IEnumerable<object> Up(){menu.Leave();foreach(var _ in Wait(.6f))yield return null;Put(home);foreach(var _ in Wait(.4f))yield return null;}

        // Sitting down with the menu.
        int near=Enumerable.Range(0,4).OrderBy(i=>(hub.Seats[i].position-me.transform.position).sqrMagnitude).First();
        Ok(menu.Open(fire),"the fire's menu opens");
        Ok(menu.IsOpen && menu.Rows.Any(r=>r.why==""),"and can be used in the same frame");
        Ok(Sitting && Mine.Index==near,$"on the nearest free seat ({(Mine?Mine.Index:-1)} of {near})");
        yield return null;
        Ok(!Mine.Settled && Mine.Weight<.5f,$"sitting down is a movement ({Mine.Weight:0.00} of the way after a frame or two)");
        float began=Time.time;foreach(var _ in TrialWait.Until(()=>Mine.Settled,3f))yield return null;
        Ok(Mine.Settled && Time.time-began is >.5f and <1.3f,$"and the book is open after about a second ({Time.time-began:0.00})");
        foreach(var _ in Wait(.1f))yield return null;
        var a=me.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").GetComponentInChildren<Animator>();
        Vector3 B(HumanBodyBones b)=>a.GetBoneTransform(b).position;
        var seat=hub.Seats[near].position;
        Ok(Vector3.ProjectOnPlane(B(HumanBodyBones.Hips)-seat,Vector3.up).magnitude<.15f && B(HumanBodyBones.Hips).y-seat.y is >.46f and <.68f,$"the body sits on the log ({B(HumanBodyBones.Hips)-seat})");
        Ok(new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}.All(f=>B(f).y-seat.y is >.02f and <.18f),"both feet are on the ground");
        var book=GameObject.Find("Journal");var quill=GameObject.Find("Quill");
        Ok(book && quill && hub.Seats[near].Find("InkPot"),"journal, quill and ink pot are out");
        Ok(book && Vector3.Distance(B(HumanBodyBones.LeftHand),book.transform.position)<.3f && Vector3.Distance(B(HumanBodyBones.RightHand),book.transform.position)<.3f,"both hands are at the book");
        Ok(quill && Vector3.Distance(quill.transform.position,B(HumanBodyBones.RightIndexDistal))<.12f,"the quill is in the main hand");
        Ok(Mine.Opened>.999f,"the cover lies open");
        Ok(Vector3.Distance(B(HumanBodyBones.RightThumbDistal),B(HumanBodyBones.RightIndexDistal))<.05f && Mine.Miss<.004f,$"thumb and finger hold the quill and its nib is at the page (off by {Mine.Miss*1000:0.0} mm)");
        Ok(Shown(fight.Contact.Model)==0,"the weapon is put by");
        Ok(EyeY<eye-.3f && EyeY>eye-.6f,$"the eye has come down with the body ({eye:0.00} to {EyeY:0.00})");
        Ok(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.enabled && c.targetTexture==null)==1,"and it is still the player's own camera");

        // Screens opened from the menu, and choices written down.
        int wrote=Mine.Wrote;
        var skills=me.GetComponent<SkillsPanel>();
        Ok(menu.Choose("skills") && skills.IsOpen && Sitting,"Skills opens from the seat");
        Ok(Mine.Wrote==wrote+1,"a confirmed choice is written down once");
        int lines=Mine.Lines,marks=Marks("Ink");float worst=0;for(float t=Time.time;Time.time<t+.8f;){worst=Mathf.Max(worst,Mine.Miss);yield return null;}
        Ok(Mine.Lines==lines+1 && Marks("Ink")>=marks+2,$"as one quick line on the page ({Marks("Ink")-marks} words)");
        Ok(worst<.004f,$"with the nib on the paper all along (off by {worst*1000:0.0} mm at most)");
        skills.Close();foreach(var _ in Wait(.5f))yield return null;
        Ok(menu.IsOpen && Sitting,"closing it comes back to the menu, still seated");
        // Another page of the menu turns one of the book's.
        int turns=Mine.Turns;Mine.Turn();yield return null;foreach(var _ in Wait(.2f))yield return null;
        var leaf=book.transform.Cast<Transform>().Where(t=>t.name=="JournalPage hinge").Select(t=>t.localEulerAngles.z).Max();
        Ok(Mine.Turns==turns+1 && leaf is >10 and <170,$"a page turns over ({leaf:0} degrees on the way)");
        foreach(var _ in Wait(.35f))yield return null;
        Ok(book.transform.Cast<Transform>().Last(t=>t.name=="JournalPage hinge").Find("Ink")==null && book.transform.Cast<Transform>().Any(t=>t.name=="JournalPage hinge" && Mathf.Abs(t.localEulerAngles.z-180)<.5f),"lies on the left, and the new one is blank");
        menu.Close();
        Ok(!Sitting && Mine.Rising && Props,"closing the menu frees the seat at once and the player begins to get up");
        began=Time.time;foreach(var _ in TrialWait.Until(()=>!Mine.Busy,2f))yield return null;
        Ok(Time.time-began<.6f,$"standing in under .6 s ({Time.time-began:0.00})");
        yield return null;yield return null;
        Ok(!Sitting && !Props && Shown(fight.Contact.Model)==weapon && bag.items.Contains(sword) && sword.equipped && !sword.sheathed,"closing the menu: up, hands empty, weapon back as it was");
        Ok(motor.enabled && Mathf.Abs(EyeY-eye)<.02f,$"the player can walk and sees from their full height ({EyeY:0.00})");
        Ok(body.isGrounded && !Physics.OverlapCapsule(me.transform.position+Vector3.up*.6f,me.transform.position+Vector3.up*1.4f,.4f,~0,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(me.transform)),$"and stands clear of everything ({me.transform.position-fire.transform.position})");

        // Skills by its key: no seat, no book.
        skills.Toggle();foreach(var _ in Wait(.3f))yield return null;
        Ok(skills.IsOpen && !Sitting && !Props,"K opens Skills at once, standing and without the book");
        skills.Close();foreach(var _ in Wait(.5f))yield return null;

        // From every side of the fire one can sit and get up again, clear of the furniture.
        foreach(var from in new[]{new Vector3(-2.2f,.1f,0),new Vector3(2.2f,.1f,.2f),new Vector3(0,.1f,2.4f),new Vector3(1.2f,.1f,-.1f)})
        {
            Put(fire.transform.position+from);foreach(var _ in Wait(.3f))yield return null;
            if(!menu.Open(fire)){Ok(false,$"the menu opens from {from}");continue;}
            yield return null;yield return null;int on=Mine.Index;
            menu.Close();foreach(var _ in Wait(.6f))yield return null;
            var at=me.transform.position+body.center;var half=Vector3.up*(body.height*.5f-body.radius);
            var hits=Physics.OverlapCapsule(at-half+Vector3.up*.1f,at+half,body.radius*.9f,~0,QueryTriggerInteraction.Ignore).Where(c=>!c.transform.IsChildOf(me.transform)).Select(c=>c.name).ToArray();
            Ok(on>=0 && hits.Length==0,$"from {from}: seat {on}, up again at {me.transform.position-fire.transform.position} {string.Join(",",hits)}");
        }

        // Interruptions.
        foreach(var _ in Up())yield return null;
        menu.Open(fire);foreach(var _ in Wait(.3f))yield return null;
        Ok(Sitting,"seated again");
        hp.TakeDamage(1);
        Ok(!Sitting && !menu.Visiting,"a blow: up in the same frame, menu gone");yield return null;yield return null;
        Ok(!Props && Shown(fight.Contact.Model)==weapon && motor.enabled,"with nothing left in the hands");
        foreach(var _ in Wait(.8f))yield return null;foreach(var _ in Up())yield return null;
        // Hit while getting up.
        menu.Open(fire);foreach(var _ in Wait(1.2f))yield return null;
        menu.Close();foreach(var _ in Wait(.1f))yield return null;
        bool rose=Mine.Rising;hp.TakeDamage(1);bool gone=!Mine.Busy;yield return null;yield return null;
        Ok(rose && gone && !Props && Shown(fight.Contact.Model)==weapon && motor.enabled && Mathf.Abs(EyeY-eye)<.02f,"a blow while getting up: up in the same frame, hands empty");
        foreach(var _ in Wait(.8f))yield return null;foreach(var _ in Up())yield return null;
        // Opened again while getting up.
        menu.Open(fire);foreach(var _ in Wait(1.2f))yield return null;menu.Close();foreach(var _ in Wait(.1f))yield return null;
        menu.Open(fire);yield return null;
        Ok(Sitting && !Mine.Rising && hub.Seats.Count(s=>s.Find("InkPot"))==1,"opened again while getting up: seated again, with one book");
        foreach(var _ in Up())yield return null;
        Ok(!Props && Shown(fight.Contact.Model)==weapon,"and nothing is left of either");
        // A key skips to the seat.
        var set=UnityEngine.InputSystem.InputSystem.settings;var (behind,inEditor)=(set.backgroundBehavior,set.editorInputBehaviorInPlayMode);
        set.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;set.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keys=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();yield return null;
        menu.Open(fire);foreach(var _ in Wait(.15f))yield return null;bool early=!Mine.Settled;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.F9));
        yield return null;yield return null;
        Ok(early && Sitting && Mine.Settled && Mine.Weight>=1 && Mine.Opened>=1,"any key puts the player in the seat with the book open");
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;
        UnityEngine.InputSystem.InputSystem.RemoveDevice(keys);set.backgroundBehavior=behind;set.editorInputBehaviorInPlayMode=inEditor;foreach(var _ in Up())yield return null;
        menu.Open(fire);foreach(var _ in Wait(.3f))yield return null;
        bool was2=Sitting;var far=fire.transform.position+new Vector3(5,.1f,0);Put(far);yield return null;yield return null;
        Ok(was2 && !Sitting && Vector3.ProjectOnPlane(me.transform.position-far,Vector3.up).magnitude<.3f,"carried off while seated: up, and left where they were put");
        foreach(var _ in Up())yield return null;
        menu.Open(fire);foreach(var _ in Wait(.3f))yield return null;
        was2=Sitting;fire.gameObject.SetActive(false);yield return null;yield return null;
        Ok(was2 && !Sitting && !menu.Visiting && !Props,"the fire is gone: up");
        fire.gameObject.SetActive(true);foreach(var _ in Up())yield return null;

        // Reduced motion: seated, with the book open.
        GameSettings.ReducedMotion=true;menu.Open(fire);foreach(var _ in Wait(.3f))yield return null;
        Ok(Sitting && Mine.Settled && Mine.Opened>=1 && GameObject.Find("Journal"),"with reduced motion one is seated with the book open");
        lines=Mine.Lines;turns=Mine.Turns;Mine.Write();Mine.Turn();foreach(var _ in Wait(6.5f))yield return null;
        Ok(Mine.Lines==lines && Mine.Turns==turns && Marks("Ink")==0,"and nothing is written and no page turns");
        menu.Close();Ok(!Mine.Busy,"and up at once");
        foreach(var _ in Up())yield return null;GameSettings.ReducedMotion=still;

        // Another body at the fire. The host's rules, asked directly: no network is part of this check.
        var spawn=Type.GetType("NetworkTraveller, Assembly-CSharp").GetMethod("Spawn",BindingFlags.Static|BindingFlags.NonPublic);
        var pawns=new List<PlayerAttack>();
        for(int i=0;i<4;i++)pawns.Add(((Component)spawn.Invoke(null,new object[]{i+1,me,fire.transform.position+new Vector3(-1+i*.6f,.1f,2.4f)})).GetComponent<PlayerAttack>());
        foreach(var _ in Wait(.5f))yield return null;
        CampfireSeat Of(int i)=>pawns[i].TryGetComponent<CampfireSeat>(out var s)?s:null;
        CampfireSeat.Ordered(pawns[0],near+1);
        Ok(Of(0) && Of(0).Index==near,"another player is given the seat they ask for");
        CampfireSeat.Ordered(pawns[1],near+1);
        Ok(!Of(1) || Of(1).Index<0,"a second player asking for the same seat is refused");
        menu.Open(fire);yield return null;
        Ok(Sitting && Mine.Index!=near,$"and one's own menu takes the next nearest ({Mine.Index})");
        CampfireSeat.Ordered(pawns[1],Mine.Index+1);
        Ok(!Of(1) || Of(1).Index<0,"the host's own seat cannot be taken either");
        pawns[1].transform.position=fire.transform.position+new Vector3(12,.1f,0);
        int open=Enumerable.Range(0,4).First(i=>!CampfireSeat.On(i));
        CampfireSeat.Ordered(pawns[1],open+1);
        Ok(!Of(1) || Of(1).Index<0,"nor a seat from across the camp");
        CampfireSeat.Ordered(pawns[1],99);Ok(!Of(1) || Of(1).Index<0,"nor one that does not exist");
        foreach(var _ in Up())yield return null;
        for(int i=1;i<4;i++){pawns[i].GetComponent<CharacterController>().enabled=false;pawns[i].transform.position=fire.transform.position+new Vector3(-1+i*.6f,.1f,2.4f);pawns[i].GetComponent<CharacterController>().enabled=true;CampfireSeat.Ordered(pawns[i],Enumerable.Range(0,4).First(k=>!CampfireSeat.On(k))+1);}
        yield return null;
        Ok(Enumerable.Range(0,4).All(i=>CampfireSeat.On(i)) && Enumerable.Range(0,4).Select(i=>Of(i).Index).Distinct().Count()==4,"four players, four seats");
        Ok(menu.Open(fire) && !Sitting,"with every seat taken the menu opens standing");
        yield return null;Ok(menu.Rows.Any(r=>r.why==""),"and works as it does seated");
        menu.Close();foreach(var _ in Wait(.6f))yield return null;
        CampfireSeat.Ordered(pawns[2],0);
        Ok(Of(2).Index<0,"a player who stands up frees the seat");
        menu.Open(fire);yield return null;Ok(Sitting,"which can be sat on again");
        Object.Destroy(pawns[3].gameObject);yield return null;yield return null;
        Ok(Enumerable.Range(0,4).Count(i=>!CampfireSeat.On(i))==1,"a player who leaves the party frees theirs");
        hp.TakeDamage(hp.CurrentHealth+hp.maxHealth*3);yield return null;yield return null;
        Ok(hp.IsDead && !Sitting && !menu.Visiting && GameObject.Find("Quill")!=null==(Of(0).Index>=0 || Of(1).Index>=0),"death: up at once");
    }
}
