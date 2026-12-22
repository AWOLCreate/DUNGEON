using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Three stops 6A in play, on a scratch character: for every step of the first loop the one marker stands over the right
// thing with the right glyph; it hides in menus, at the title and after a blow; no box of instructions is drawn in
// Markers mode; each key cap comes once.
//   -executeMethod GuideCheck.Run   prints "GUIDE results N checks, M failures"
[InitializeOnLoad]
public static class GuideCheck
{
    const string Key="Dungeon.GuideCheck",Store="Dungeon.GuideCheck.Skills";
    static int count,errors,guidance;
    static IEnumerator<object> job;
    static string was,guildWas;
    static bool still;
    static GuideCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("GUIDE FAIL "+what);}else Debug.Log("GUIDE ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null)
        {
            was=CharacterSkills.StorageKey;CharacterSkills.UseStore(Store);guildWas=GuildStanding.StorageKey;GuildStanding.StorageKey=Key+".Guild";GuildStanding.ResetStanding();
            CharacterSkills.ResetCharacter();StartingArmory.Forget();FirstSteps.Reset();StartingArmory.Enabled=true;
            guidance=(int)GameSettings.Guidance;still=GameSettings.ReducedMotion;GameSettings.Guidance=GameSettings.Guide.Markers;
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        CharacterSkills.ResetCharacter();StartingArmory.Forget();FirstSteps.Reset();GuildStanding.ResetStanding();
        CharacterSkills.UseStore(was);GuildStanding.StorageKey=guildWas;GameSettings.Guidance=(GameSettings.Guide)guidance;GameSettings.ReducedMotion=still;
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"GUIDE results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerable<object> Until(Func<bool> done,float s=30){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end && !done();)yield return null;}
    static GameObject Me=>DungeonParty.Local<PlayerAttack>().gameObject;
    static void Put(Vector3 at)
    {
        var body=Me.GetComponent<CharacterController>();body.enabled=false;Me.transform.position=at;body.enabled=true;Physics.SyncTransforms();
    }
    static void Face(Vector3 at)
    {
        var p=Me.GetComponent<PlayerAttack>();var to=at-p.playerCamera.transform.position;to.y=0;
        Me.transform.rotation=Quaternion.LookRotation(to);
    }
    // The row holds: the target's glyph, its place, and the marker drawing that and nothing else.
    static IEnumerable<object> Row(string step,string glyph,Func<Vector3> place,float within=1.2f)
    {
        GuideMarker.LastBlow=-99;
        var t=FirstSteps.Target();
        var at=place();var flat=new Vector2(t.at.x-at.x,t.at.z-at.z);
        Ok(t.glyph==glyph && flat.magnitude<within,$"{step}: {t.glyph??"none"} for {glyph}, {flat.magnitude:0.00} m from the thing");
        if(t.glyph==null)yield break;
        bool near=Vector2.Distance(new(Me.transform.position.x,Me.transform.position.z),new(t.at.x,t.at.z))<GuideMarker.Near;
        Face(t.at);
        foreach(var _ in Wait(.7f)){Face(t.at);yield return null;}
        var g=GuideMarker.Live;
        if(near)Ok(g.Glyph=="",$"{step}: within {GuideMarker.Near} m the mark is gone");
        else Ok(g.Glyph==glyph && g.Strength>.3f && (g.OnEdge || g.Pixels>=40*GameSettings.Scale-.1f && g.Pixels<=110*GameSettings.Scale+.1f && g.Mark.gameObject.activeSelf),$"{step}: drawn, strength {g.Strength:0.00}, {(g.OnEdge?"on the edge":g.Pixels.ToString("0")+" px")}{(g.Glyph==glyph?"":Why())}");
        One();
    }
    static string Why()
    {
        var c=Me.GetComponent<CombatController>();var h=Me.GetComponent<Health>();var run=RunManager.Instance;
        return $" [menu {c.MenuOpen}, victim {c.Victim!=null}, dead {h.IsDead} {h.CurrentHealth}, over {run.IsGameOver}, travel {GuildTravel.Active}, veil {LoadingVeil.Showing}, death {DeathScreen.Showing}, journal {ExpeditionJournal.Open}, table {ExpeditionTable.Reading}, party {DungeonParty.Menu}, blow {Time.unscaledTime-GuideMarker.LastBlow:0.0} s ago, target {FirstSteps.Target().glyph}, eye {(bool)Me.GetComponent<PlayerAttack>().playerCamera}, me {Me.transform.position}]";
    }
    static void One()
    {
        int n=UnityEngine.Object.FindObjectsByType<GuideMarker>(FindObjectsSortMode.None).Length;
        if(n!=1 || GuideMarker.Live.GetComponentsInChildren<Collider>(true).Length>0)Ok(false,$"one marker, no collider ({n})");
    }
    static IEnumerable<object> Go(string scene)
    {
        SceneManager.LoadScene(scene);
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name==scene && DungeonParty.Local<Inventory>(),60))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        foreach(var _ in Until(()=>!GuildTravel.Active && !LoadingVeil.Showing,10))yield return null;
        // The night's reckoning opens by itself on the return to camp: read and closed.
        if(ExpeditionJournal.Open){ExpeditionJournal.Shut();foreach(var _ in Wait(.2f))yield return null;}
    }
    static Vector3 Stop(StopKind k)=>HubStop.Of(k).Centre;
    static IEnumerator<object> Play()
    {
        foreach(var _ in Until(()=>DungeonParty.Local<Inventory>() && HubStop.Of(StopKind.Fire)))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var g=GuideMarker.Live;var run=RunManager.Instance;var bag=DungeonParty.Local<Inventory>();
        int boxes=FirstSteps.Boxes,day=run.currentDay;
        Ok(GameSettings.Guidance==GameSettings.Guide.Markers,"Guidance is Markers");
        foreach(var _ in Row("no kit","glyph_journal",()=>Stop(StopKind.Fire)))yield return null;
        Ok(!FirstSteps.Taught(GuideMarker.Lesson.Move) && g.Showing==null,"no key is taught before the kit is chosen");
        CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out _);
        foreach(var _ in Row("first gear not chosen","glyph_journal",()=>Stop(StopKind.Fire)))yield return null;
        Ok(StartingArmory.Claim(StartingArmory.Suggest(StartingPreset.Knight),bag,out _),"the gear is taken");
        foreach(var _ in Until(()=>FirstSteps.Reached==FirstSteps.Stage.SetOut,2))yield return null;
        Ok(FirstSteps.Reached==FirstSteps.Stage.SetOut,"the first step moves on by itself, with no words drawn");
        foreach(var _ in Row("set out","glyph_expedition",()=>Stop(StopKind.Table)))yield return null;

        // The key caps: move comes once, and goes when its key is pressed.
        foreach(var _ in Until(()=>g.Showing==GuideMarker.Lesson.Move,3))yield return null;
        Ok(g.Showing==GuideMarker.Lesson.Move && FirstSteps.Taught(GuideMarker.Lesson.Move),"the move keys are shown: "+GuideMarker.Key(GuideMarker.Lesson.Move));
        ControlBindings.SimPress(ControlAction.Forward);
        foreach(var _ in Wait(.3f))yield return null;
        ControlBindings.SimRelease(ControlAction.Forward);ControlBindings.SimClear();
        Ok(g.Showing==null,"pressed, they go");
        foreach(var _ in Wait(1))yield return null;
        Ok(g.Showing==null,"and do not come back");

        // Hiding.
        var stop=HubStop.Of(StopKind.Caravan);var menu=HubMenu.For(Me.GetComponent<PlayerAttack>());
        bool open=menu.Open(stop);
        foreach(var _ in Wait(.3f))yield return null;
        Ok(open && g.Glyph=="" && g.Strength==0,"nothing while a stop's menu is open");
        menu.Leave();menu.Close();
        foreach(var _ in Wait(.8f))yield return null;
        Ok(g.Glyph=="glyph_expedition","back when it closes");
        var life=Me.GetComponent<Health>();life.TakeDamage(1);
        foreach(var _ in Wait(.3f))yield return null;
        Ok(g.Glyph=="","hidden after a blow is taken");
        GuideMarker.LastBlow=Time.unscaledTime-GuideMarker.Hush-.1f;
        foreach(var _ in Wait(.6f))yield return null;
        Ok(g.Glyph=="glyph_expedition","and back four seconds later");
        // Off the screen: the arrow, inside the HUD's margins, turned to the right side.
        var table=Stop(StopKind.Table);Face(table);Me.transform.Rotate(0,-100,0);
        foreach(var _ in Wait(.4f))yield return null;
        Ok(g.OnEdge && !g.Mark.gameObject.activeSelf,"turned away, the edge arrow stands in for the mark");
        bool inside=true;for(int i=0;i<36;i++){var c=GuideMarker.Ring(i*Mathf.PI/18,1920,1080);if(c.x<150 || c.x>1770 || c.y<130 || c.y>950 || c.x<390 && c.y<210)inside=false;}
        Ok(inside,"its ellipse keeps inside the HUD's margins");
        Ok(Mathf.Approximately(GuideMarker.Height(1,60),110) && Mathf.Approximately(GuideMarker.Height(60,60),40),"40 to 110 pixels tall at 1080");
        // The settings.
        GameSettings.Guidance=GameSettings.Guide.Off;
        foreach(var _ in Wait(.3f))yield return null;
        Ok(FirstSteps.Target().glyph==null && g.Glyph=="" && FirstSteps.Objective()=="","Off shows neither mark nor words");
        PlayerPrefs.DeleteKey(GameSettings.StorageKey+".Guidance");PlayerPrefs.SetInt(GameSettings.StorageKey+".Objectives",0);GameSettings.Forget();
        Ok(GameSettings.Guidance==GameSettings.Guide.Off,"whoever had the line off keeps it off");
        PlayerPrefs.DeleteKey(GameSettings.StorageKey+".Objectives");GameSettings.Forget();
        Ok(GameSettings.Guidance==GameSettings.Guide.Markers,"everyone else has Markers");
        GameSettings.Guidance=GameSettings.Guide.Words;
        Ok(FirstSteps.Objective().StartsWith("Go to the expedition table"),"Markers and words keeps the words: "+FirstSteps.Objective());
        GameSettings.Guidance=GameSettings.Guide.Markers;

        // Under the ground.
        foreach(var _ in Go("DungeonScene"))yield return null;
        g=GuideMarker.Live;bag=DungeonParty.Local<Inventory>();
        Me.GetComponent<Health>().enabled=true;
        Ok(FirstSteps.Reached==FirstSteps.Stage.Carve,"in the dungeon, the step is to carve");
        foreach(var m in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))m.enabled=false;
        var home=Me.transform.position;
        Ok(FirstSteps.Target().glyph==null,"with no body near there is no mark");
        var beast=UnityEngine.Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/Scavenger").prefab,home+Me.transform.forward*6,Quaternion.identity).GetComponent<MonsterBrain>();
        if(beast)
        {
            foreach(var _ in Wait(.4f))yield return null;
            beast.Life.ReceiveHit(new CombatImpact(Me.transform,beast.transform.position+Vector3.up,"check","slash",9999,0,0));
            foreach(var _ in Until(()=>beast.TryGetComponent<Carvable>(out var c) && c.CanCarve,6))yield return null;
            foreach(var _ in Row("carve","glyph_carve",()=>beast.transform.position,1.5f))yield return null;
        }
        else Ok(false,"a creature could be made for the carve row");
        bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Dagger").Create());
        foreach(var _ in Until(()=>FirstSteps.Reached==FirstSteps.Stage.Extract,2))yield return null;
        var wagon=UnityEngine.Object.FindAnyObjectByType<CaravanZone>();
        var box=wagon.GetComponent<Collider>().bounds;
        // On foot: a body that is lifted out never tells the wagon it has left.
        for(int i=0;i<60 && Me.transform.position.z<box.max.z+6;i++){Me.GetComponent<CharacterController>().Move(new Vector3(0,-.02f,.2f));yield return null;}
        foreach(var _ in Wait(.2f))yield return null;
        Debug.Log($"GUIDE wagon {box}, me {Me.transform.position}, inside {wagon.IsPlayerInside(Me)}, body {Me.GetComponent<Collider>().bounds}");
        foreach(var _ in Row("leaving, outdoors","glyph_caravan",()=>box.center,1.5f))yield return null;
        Put(home);
        foreach(var _ in Wait(.3f))yield return null;
        if(!wagon.IsPlayerInside(Me)){Put(new Vector3(box.center.x,home.y,box.center.z));foreach(var _ in Wait(.3f))yield return null;}
        foreach(var _ in Row("inside the caravan","glyph_bell",()=>Stop(StopKind.Leave)))yield return null;
        var door=UnityEngine.Object.FindObjectsByType<DungeonDoorInteractable>(FindObjectsSortMode.None).First(d=>d.Out);
        Put(door.transform.position+KistaWorld.Live.transform.forward*8+Vector3.up*.3f);
        foreach(var _ in Wait(.4f))yield return null;
        Ok(FirstSteps.Underground(Me.transform.position) && FirstSteps.Target().glyph==null,"leaving, indoors: no mark at first");
        FirstSteps.Astray=FirstSteps.AstrayFor;
        foreach(var _ in Row("stuck indoors for 45 s","glyph_leave",()=>door.transform.position,1.5f))yield return null;

        // Back at camp, then the guild.
        foreach(var _ in Go("CampScene"))yield return null;
        run=RunManager.Instance;bag=DungeonParty.Local<Inventory>();
        run.currentDay=1;
        foreach(var _ in Row("camp, day 1","glyph_expedition",()=>Stop(StopKind.Table)))yield return null;
        run.currentDay=2;
        foreach(var _ in Row("camp, guild open","glyph_guild",()=>Stop(StopKind.Table)))yield return null;
        foreach(var _ in Go("GuildScene"))yield return null;
        bag=DungeonParty.Local<Inventory>();
        if(!bag.items.Any(i=>!i.equipped && i.value>0))bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Dagger").Create());
        var floor=UnityEngine.Object.FindAnyObjectByType<SellZone>();
        foreach(var _ in Row("guild, loot carried","glyph_deliver",()=>floor.GetComponent<Collider>().bounds.center))yield return null;
        var spot=floor.GetComponent<Collider>().bounds.center;
        Put(new Vector3(spot.x,Me.transform.position.y,spot.z-1.9f));foreach(var _ in Wait(.2f))yield return null;
        bag.Drop(bag.items.FindIndex(i=>!i.equipped && i.value>0),1,spot);
        foreach(var _ in Until(()=>floor.HasLoot(),3))yield return null;
        foreach(var _ in Row("guild, loot on the floor","glyph_pay",()=>Stop(StopKind.Counter)))yield return null;

        // After the first turn-in.
        FirstSteps.TurnedIn();FirstSteps.Still=0;run.currentDay=2;
        Ok(FirstSteps.Target().glyph==null && !FirstSteps.Teaching,"after the first turn-in nothing is shown, nor any key");
        FirstSteps.Still=FirstSteps.StillFor;
        Ok(FirstSteps.Target().glyph=="glyph_pay","until a player has stood about for 30 s");
        foreach(var _ in Go("CampScene"))yield return null;
        run=RunManager.Instance;FirstSteps.Still=0;run.currentDay=2;
        Ok(FirstSteps.Target().glyph==null,"at camp too");
        run.currentDay=run.maxDays;
        Ok(run.GetRemainingQuotaValue()>0 && FirstSteps.Target().glyph=="glyph_guild","the last day with the quota owed points to the guild at once");
        run.currentDay=day;
        Ok(FirstSteps.Boxes==boxes,"no box of instructions was drawn in Markers mode");
        foreach(var _ in Bare(TitleScreen.SceneName))yield return null;
        Ok(GuideMarker.Live.Glyph=="" && GuideMarker.Live.Showing==null && FirstSteps.Objective()=="","nothing at the title");
    }
    static IEnumerable<object> Bare(string scene)
    {
        SceneManager.LoadScene(scene);
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name==scene,30))yield return null;
        foreach(var _ in Wait(1))yield return null;
    }
}
