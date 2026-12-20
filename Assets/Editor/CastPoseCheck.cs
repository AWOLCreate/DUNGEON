using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Casting poses (CastPose), played in the combat lab.
//   -executeMethod CastPoseCheck.Run    prints "CAST results N checks, M failures"; photographs to Logs/Combat/Hunt/Cast*.png
[InitializeOnLoad]
public static class CastPoseCheck
{
    const string Key="Dungeon.CastPoseCheck";
    static IEnumerator job;
    static int checks,fails;
    static CastPoseCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass){fails++;Debug.LogError("CAST FAIL "+what);}else Debug.Log("CAST ok "+what);}
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"CAST results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable Wait(float seconds){for(float end=Time.time+seconds;Time.time<end;)yield return null;}
    static Transform Find(Transform root,string name)=>root.Find("CharacterGroundOffset/AnimatedCharacterVisual").GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name==name);
    static IEnumerator Play()
    {
        while(!DungeonParty.Local<PlayerAttack>())yield return null;
        for(int i=0;i<30;i++)yield return null;
        var who=DungeonParty.Local<PlayerAttack>();var combat=who.GetComponent<CombatController>();var life=who.GetComponent<Health>();
        foreach(var m in MonsterBrain.Living.ToArray())if(m)UnityEngine.Object.Destroy(m.gameObject);
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.enabled=false;
        string[] names={"CastHandReady","CastHandRelease","CastSymbolReady","CastSymbolRelease","CastRaiseReady","CastRaiseRelease","CastBothReady","CastBothRelease","CastBroken","CastBrokenRaise"};
        Ok(CastPose.Authored==12 && names.All(CastPose.Has) && CastPose.Has("ClimbLeftHigh") && CastPose.Has("ClimbRightHigh"),$"twelve authored poses load, ten casting and two climbing ({CastPose.Authored})");
        Ok(CastPose.Local("CastHandReady","LeftIndex2",out _) && CastPose.Local("CastBothReady","RightLowerArm",out _) && CastPose.Local("CastBothReady","LeftThumb1",out _) && !CastPose.Local("CastRaiseReady","RightIndex1",out _),
            "free-hand poses carry the fingers; the weapon hand keeps its grip");
        // Equipment decides the gesture.
        var sword=ScriptableObject.CreateInstance<ItemDefinition>();
        var staff=ScriptableObject.CreateInstance<ItemDefinition>();staff.arcane=.2f;staff.twoHanded=true;
        var mace=ScriptableObject.CreateInstance<ItemDefinition>();mace.divine=.1f;
        var symbol=ScriptableObject.CreateInstance<ItemDefinition>();symbol.divine=.2f;
        var shield=ScriptableObject.CreateInstance<ItemDefinition>();
        Ok(CastPose.For(null,null)==CastPose.Kind.Hand && CastPose.For(sword,null)==CastPose.Kind.Hand && CastPose.For(staff,null)==CastPose.Kind.Both && CastPose.For(mace,null)==CastPose.Kind.Raise
            && CastPose.For(mace,symbol)==CastPose.Kind.Symbol && CastPose.For(sword,symbol)==CastPose.Kind.Symbol && CastPose.For(sword,shield)==CastPose.Kind.Raise,
            "bare or sword: free hand; staff: both hands; blessed mace: weapon hand; holy symbol: the symbol; sword and shield: weapon hand");
        var great=ScriptableObject.CreateInstance<ItemDefinition>();great.twoHanded=true;
        Ok(CastPose.HandFree(null,null) && CastPose.HandFree(sword,null) && !CastPose.HandFree(sword,shield) && !CastPose.HandFree(great,null) && CastPose.HandFree(staff,null) && CastPose.HandFree(sword,symbol) && CastPose.HandFree(mace,shield) && CastPose.HandFree(null,shield),
            "free-hand spells: allowed bare, with a one-handed weapon, a staff, a blessed mace or a holy symbol; refused with sword and shield or a plain two-handed weapon");
        var g=combat.CastGesture;
        // A stamina skill is not a spell.
        Ok(combat.BeginCast(.3f,"Palm") && combat.SpendStamina(1) && g.Begun==0,"a skill paid in stamina makes no casting gesture");
        combat.EndCast(.05f,"Palm");
        foreach(var _ in Wait(.3f))yield return null;
        // A spell: ready, release, settle.
        var cam=new GameObject("Cast camera").AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=34;
        void Shot(string name)
        {
            var at=who.transform.position+Vector3.up*1.25f;
            cam.transform.position=at+who.transform.forward*2.6f+who.transform.right*1.5f+Vector3.up*.25f;
            cam.transform.rotation=Quaternion.LookRotation(at-cam.transform.position);
            CombatLabCheck.Capture(cam,"Hunt/"+name,at,999,1);
        }
        bool cast=combat.BeginCast(.6f,"Palm") && combat.SpendMana(5);
        string kind=g.Style.ToString();
        string arm=g.Style==CastPose.Kind.Hand || g.Style==CastPose.Kind.Symbol?"Left":"Right";
        var lower=Find(who.transform,arm+"LowerArm");var hand=Find(who.transform,arm+"Hand");
        Ok(cast && g.Begun==1 && g.Showing=="Cast"+kind+"Ready" && lower && hand,$"a spell begins the {kind} gesture ({g.Showing})");
        foreach(var _ in Wait(.4f))yield return null;
        CastPose.Local(g.Showing,arm+"LowerArm",out var want);
        float off=Quaternion.Angle(lower.localRotation,want);
        Ok(g.Weight>.99f && off<2,$"the arm reaches the authored ready pose ({off:F1} degrees off, weight {g.Weight:F2})");
        float readyReach=Vector3.Dot(hand.position-who.transform.position,who.transform.forward),readyHeight=hand.position.y-who.transform.position.y;
        Shot("CastReady");
        combat.EndCast(.3f,"Palm");
        Ok(g.Released==1 && g.Showing=="Cast"+kind+"Release","letting go switches to the release pose");
        // The furthest the hand gets while the release is held, so a slow frame cannot hide it.
        float reach=-9;
        // By time, not by frames (twelve frames were 20 ms at 600 frames a second), and not only while the release is
        // still shown: the capture above makes one long frame, and the whole release can pass inside it.
        void Reach(){reach=Mathf.Max(reach,Vector3.Dot(hand.position-who.transform.position,who.transform.forward));}
        foreach(var _ in TrialWait.Sample(.3f,Reach))yield return null;
        Reach();
        Ok(reach>readyReach+.08f,$"the hand drives forward on release ({readyReach:F2} m to {reach:F2} m ahead, height {readyHeight:F2} to {hand.position.y-who.transform.position.y:F2})");
        Shot("CastRelease");
        foreach(var _ in Wait(1.1f))yield return null;
        Ok(g.Weight==0 && g.Showing=="","the gesture settles back into the body's own pose");
        // Interrupted by a hit.
        cast=combat.BeginCast(.8f,"Palm") && combat.SpendMana(5);
        foreach(var _ in Wait(.25f))yield return null;
        life.TakeDamage(3);
        foreach(var _ in Wait(.1f))yield return null;
        Ok(cast && g.Broken==1 && g.Showing.StartsWith("CastBroken") && !combat.Casting,$"a hit during the cast breaks the gesture ({g.Showing})");
        Shot("CastBroken");
        combat.ClearCast();
        foreach(var _ in Wait(1f))yield return null;
        Ok(g.Broken==1 && g.Weight==0,"a broken cast is counted once and clears");
    }
}
