using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Build queue item 2, game over on a missed quota, in play: leaving the guild with the quota paid goes on as before;
// leaving it unpaid writes the loss to the save first, then plays the scene with every player of the party on a
// guillotine; the cut to black comes before any blade reaches a neck (also across a long frame); a relaunch lands on
// Game Over; the scene can be skipped once seen; Start over gives a fresh profile and sets the old save aside.
// The 2D cutaway (Dec 21): the shots play before the stage, the cut-in shatters only a frame already shown, Enter skips the shots too.
// Saves go to a scratch folder.
//   -executeMethod GameOverCheck.Run   prints "GAMEOVER results N checks, M failures"
[InitializeOnLoad]
public static class GameOverCheck
{
    const string Key="Dungeon.GameOverCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string folder;static bool wasEnabled;static int seen;
    static GameOverCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("GAMEOVER FAIL "+what);}else Debug.Log("GAMEOVER ok "+what);}
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static void Set(object o,string f,object v)=>o.GetType().GetField(f,Any).SetValue(o,v);
    static T Get<T>(object o,string f)=>(T)o.GetType().GetField(f,Any).GetValue(o);
    // -executeMethod GameOverCheck.Shots -shotFolder <dir>   pictures of the stage (raised, falling, the last frame before the cut)
    public static void Shots()
    {
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-shotFolder");
        SessionState.SetString("GameOverCheck.Shots",at>=0 && at+1<args.Length?args[at+1]:Path.GetFullPath("Logs/GameOver"));
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    // -executeMethod GameOverCheck.Layout   the Game Over screen at six resolutions: overlap checks and a picture of each
    public static void Layout()
    {
        SessionState.SetString("GameOverCheck.Shots","layout");
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.EraseString("GameOverCheck.Shots");
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null)
        {
            folder=Path.Combine(Path.GetTempPath(),"DungeonGameOverCheck");if(Directory.Exists(folder))Directory.Delete(folder,true);Directory.CreateDirectory(folder);
            SaveVault.FolderOverride=folder;wasEnabled=SaveVault.Enabled;SaveVault.Enabled=true;
            seen=PlayerPrefs.GetInt(GameOver.SeenKey,0);PlayerPrefs.DeleteKey(GameOver.SeenKey);
        }
        try{var shots=SessionState.GetString("GameOverCheck.Shots","");job??=(shots=="layout"?LayoutPictures():shots!=""?Pictures(shots):Play());if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SaveVault.FolderOverride=null;SaveVault.Enabled=wasEnabled;PlayerPrefs.SetInt(GameOver.SeenKey,seen);
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"GAMEOVER results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    // The scene as the player sees it at time `at` (2D shots, stage, cut-in, screen), painted through UiGuild's offscreen backend.
    static void Frame(string folder,string name,float at,int w=1600,int h=900)
    {
        var rt=new RenderTexture(w,h,24){antiAliasing=1};
        GameOver.PaintTo(rt,at);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();RenderTexture.active=null;
        rt.Release();
        Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
        Debug.Log("GAMEOVER shot "+Path.Combine(folder,name+".png"));
    }
    // Batch mode draws no camera by itself: the trial draws the stage camera into the stage texture while it is on, as the
    // player would. (Only while the camera is on: after the cut nothing draws the stage again.)
    static void RenderStage(){var c=GameOver.StageCamera;if(c && c.enabled)c.Render();}
    static readonly Vector2Int[] Sizes={new(1920,1080),new(2560,1440),new(1280,720),new(3440,1440),new(1280,800),new(1024,768)};
    const string LongSummary="The guild was owed 1,240 and received 85 after a long campaign of twelve expeditions into the Hollowdeep and the Ruins of Kista. Campaign 7, day 3.";
    // The Game Over screen's layout at every size: nothing overlaps, nothing leaves the screen.
    static void LayoutChecks(string summary,string what)
    {
        foreach(var z in Sizes)
        {
            var bad=GameOverCutaway.Problems(GameOverCutaway.Measure(z.x,z.y,summary));
            Ok(bad.Count==0,$"Game Over screen at {z.x}x{z.y} ({what}): no text or button overlaps or leaves the screen"+(bad.Count>0?": "+string.Join("; ",bad):""));
        }
    }
    static IEnumerator<object> LayoutPictures()
    {
        foreach(var _ in TrialWait.RealUntil(()=>In("GuildScene"),90f))yield return null;
        foreach(var _ in Wait(1))yield return null;
        string folder=Path.GetFullPath("Logs/GameOverLayout");
        GameOver.Screen("The guild was owed 140 and received 0. Campaign 2, day 2.");
        foreach(var _ in Wait(1.6f))yield return null;
        LayoutChecks("The guild was owed 140 and received 0. Campaign 2, day 2.","the usual summary");
        LayoutChecks(LongSummary,"a long summary");
        float at=GameOver.ShownAt+1.6f;
        foreach(var z in Sizes)Frame(folder,$"screen-{z.x}x{z.y}",at,z.x,z.y);
        Frame(folder,"screen-1920x1080-slamming",GameOver.ShownAt+.12f,1920,1080);
        Ok(GameOver.Focus==0,"Start over has the focus by default");
    }
    static IEnumerator<object> Pictures(string folder)
    {
        foreach(var _ in TrialWait.RealUntil(()=>In("GuildScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var me=DungeonParty.Local<PlayerAttack>().gameObject;
        var people=new List<GameObject>{me};
        for(int i=0;i<2;i++)
        {
            var stand=new GameObject("Party member "+i);
            var offset=new GameObject("CharacterGroundOffset");offset.transform.SetParent(stand.transform,false);
            var visual=UnityEngine.Object.Instantiate(me.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").gameObject,offset.transform,false);
            visual.name="AnimatedCharacterVisual";people.Add(stand);
        }
        GameOver.Play(people,"You owed the guild 400g and paid 120g.");
        foreach(var _ in Wait(.3f))yield return null;
        float s=GameOver.StartedAt;
        Frame(folder,"1-shot1",s+1.25f);
        Frame(folder,"1b-shot1-start",s+.3f);
        Frame(folder,"2a-shot2-slamming",s+GameOverCutaway.Shot1+.33f);
        Frame(folder,"2-shot2",s+GameOverCutaway.Shot1+1.2f);
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now==GameOver.Phase.Hold,15f))yield return null;
        for(float end=Time.realtimeSinceStartup+1.6f;Time.realtimeSinceStartup<end;){RenderStage();yield return null;}
        RenderStage();
        Frame(folder,"3-stage",Time.unscaledTime);
        while(GameOver.Now<GameOver.Phase.Black){RenderStage();yield return null;}
        float c=GameOver.CutAt;
        Ok(GameOver.Shattered,"the cut shattered the last frame shown");
        Frame(folder,"4a-cut-break",c+.02f);
        Frame(folder,"4-shatter-midway",c+.13f);
        Frame(folder,"4b-band-landed",c+.45f);
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.ScreenShowing,5f))yield return null;
        Frame(folder,"5a-screen-slamming",GameOver.ShownAt+.12f);
        Frame(folder,"5-game-over-screen",GameOver.ShownAt+1.5f);
        Ok(GameOver.LowestShown>GameOver.ContactTop,$"lowest blade shown {GameOver.LowestShown:F3} m");
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static bool In(string scene)=>SceneManager.GetActiveScene().name==scene && DungeonParty.Local<Health>() && !LoadingVeil.Busy;
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>In("GuildScene"),90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var rm=RunManager.Instance;
        Ok(rm && RunManager.Solo && !rm.IsGameOver,"a solo player at the guild");
        int goal=rm.GetRemainingQuotaValue()+Get<int>(rm,"currentQuotaValue");
        Ok(rm.GetGuildResolutionSummary(0).Contains("ends the game"),"the guild warns that leaving without the quota ends the game: "+rm.GetGuildResolutionSummary(0));

        // ---- Paid: leaving works as it does now. ----
        int cycle=rm.cycleNumber;
        Set(rm,"currentQuotaValue",goal);
        rm.GoToCamp();
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene"),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Ok(In("CampScene") && !rm.IsGameOver && !GameOver.Running && rm.cycleNumber==cycle+1,$"with the quota paid the party is back at camp in the next campaign ({cycle} to {rm.cycleNumber})");

        // ---- Unpaid. ----
        rm.currentDay=2;
        rm.GoToGuild();
        foreach(var _ in TrialWait.RealUntil(()=>In("GuildScene"),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        Set(rm,"currentQuotaValue",0);
        int party=GameOver.Party().Count;
        rm.GoToCamp();
        var saved=File.Exists(SaveVault.MainPath)?File.ReadAllText(SaveVault.MainPath):"";
        Ok(saved.Contains("gameOver\\\":true") || saved.Contains("\"gameOver\":true"),"the loss is in the save before the scene starts");
        Ok(rm.IsGameOver && GameOver.Staging && GameOver.Now==GameOver.Phase.Intro,"leaving the guild unpaid plays the scene");
        Ok(party>=1 && GameOver.Figures==party && GameOver.Guillotines==party,$"every player in the party is on a guillotine of their own ({party} in the party, {GameOver.Figures} figures, {GameOver.Guillotines} guillotines)");
        foreach(var _ in Wait(.5f))yield return null;
        Ok(!SceneManager.GetActiveScene().name.EndsWith("Scene") && SceneManager.sceneCount==1,$"the scene stands alone ({SceneManager.GetActiveScene().name}, {SceneManager.sceneCount} loaded)");
        Ok(GameOver.ArtLoaded==GameOverCutaway.Layers.Length,$"the cutaway's 2D layers load ({GameOver.ArtLoaded} of {GameOverCutaway.Layers.Length})");
        var missing=new[]{"GoWalkOut","GoPanelSlam","GoHeadsmanCreak","GoStageBed","GoBladeRelease","GoShatter","GoBandSlam","GoDrone","GoUiSlam","GoTick"}.Where(k=>!AudioCuePlayer.Has(k)).ToList();
        // The MOSS takes are made in batches (Art/GameOverCutaway/review/audio/RESUME.md): a cue without files is skipped silently.
        Ok(AudioCuePlayer.Has("GoPanelSlam") && AudioCuePlayer.Has("GoShatter"),"the cutaway's MOSS sound cues are in the bank"+(missing.Count>0?" (not made yet, skipped silently: "+string.Join(", ",missing)+")":""));
        Ok(GameOver.Now==GameOver.Phase.Intro && GameOver.StageCamera && !GameOver.StageCamera.enabled,"the 2D shots play first; the stage camera waits");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now!=GameOver.Phase.Intro,15f))yield return null;
        float introFor=GameOver.StageAt-GameOver.StartedAt;
        Ok(GameOver.Now==GameOver.Phase.Hold && Mathf.Abs(introFor-GameOver.Intro)<.15f,$"shots 1 and 2 last {introFor:F2} s (planned {GameOver.Intro:F2} s), then the stage");
        Ok(GameOver.StageCamera && GameOver.StageCamera.enabled,"shot 2 cuts hard into the 3D stage: its camera draws from the first frame after the shots");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now==GameOver.Phase.Drop,15f))yield return null;
        float dropFrom=GameOver.LowestShown;
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now>=GameOver.Phase.Black,15f))yield return null;
        Ok(GameOver.Shattered && GameOver.ShatteredBlade>GameOver.CutLine,$"the cut-in shatters the last frame shown, whose blades stood above the cut line ({GameOver.ShatteredBlade:F3} m, cut line {GameOver.CutLine:F3} m)");
        Ok(GameOver.StageCamera && !GameOver.StageCamera.enabled && !GameObject.Find("Stage"),"after the cut the stage is never drawn again: camera off, stage hidden");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.ScreenShowing,15f))yield return null;
        Ok(GameOver.Cut && GameOver.ScreenShowing,"the blades drop and the screen cuts to Game Over");
        Ok(GameOver.LowestShown>GameOver.ContactTop && GameOver.LowestShown<dropFrom-1f,$"the cut comes before a blade reaches any player (lowest blade shown {GameOver.LowestShown:F3} m, highest player point in its path {GameOver.ContactTop:F3} m, raised at {dropFrom:F2} m)");
        Ok(GameOver.SkipAllowed,"once seen, the scene can be skipped");
        LayoutChecks(rm.GameOverSummary,"this run's summary");
        LayoutChecks(LongSummary,"a long summary");

        // ---- Closed mid-scene: the next start lands on Game Over. ----
        UnityEngine.Object.Destroy(UnityEngine.Object.FindAnyObjectByType<GameOver>().gameObject);
        foreach(var _ in Wait(.2f))yield return null;
        SceneManager.LoadScene("CampScene");
        foreach(var _ in Wait(2.5f))yield return null;
        Ok(GameOver.ScreenShowing && SceneManager.sceneCount==1 && SceneManager.GetActiveScene().name.StartsWith("GameOver"),$"a relaunch returns to Game Over ({SceneManager.GetActiveScene().name})");
        var json=File.Exists(SaveVault.MainPath)?File.ReadAllText(SaveVault.MainPath):"";
        Ok(json.Contains("gameOver") && rm.GameOverSummary.Contains("owed"),"the save still holds the loss: "+rm.GameOverSummary);

        // ---- A party of three, and a long frame during the drop. ----
        UnityEngine.Object.Destroy(UnityEngine.Object.FindAnyObjectByType<GameOver>().gameObject);
        Set(rm,"gameOver",false);
        foreach(var _ in Wait(.2f))yield return null;
        SceneManager.LoadScene("GuildScene");
        foreach(var _ in TrialWait.RealUntil(()=>In("GuildScene"),90f))yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var me=DungeonParty.Local<PlayerAttack>().gameObject;
        var people=new List<GameObject>{me};
        for(int i=0;i<2;i++)
        {
            var stand=new GameObject("Party member "+i);
            var offset=new GameObject("CharacterGroundOffset");offset.transform.SetParent(stand.transform,false);
            var visual=UnityEngine.Object.Instantiate(me.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").gameObject,offset.transform,false);
            visual.name="AnimatedCharacterVisual";
            people.Add(stand);
        }
        Set(rm,"gameOver",true);
        GameOver.Play(people,"Trial party");
        Ok(GameOver.Figures==3 && GameOver.Guillotines==3,$"a party of three: three guillotines, three figures ({GameOver.Figures})");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now==GameOver.Phase.Drop,15f))yield return null;
        foreach(var _ in Wait(.1f))yield return null;
        System.Threading.Thread.Sleep(600); // a long frame: the blade would be far past the necks by the next one
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now>=GameOver.Phase.Black,5f))yield return null;
        Ok(GameOver.Cut && GameOver.LowestShown>GameOver.ContactTop,$"a long frame never shows a blade lower (lowest {GameOver.LowestShown:F3} m)");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.ScreenShowing,5f))yield return null;

        // ---- Seen once: Enter during the 2D shots skips them too, straight to the cut-in (nothing 3D to shatter). ----
        UnityEngine.Object.Destroy(UnityEngine.Object.FindAnyObjectByType<GameOver>().gameObject);
        foreach(var _ in Wait(.2f))yield return null;
        GameOver.Play(new List<GameObject>(),"Skip trial");
        foreach(var _ in Wait(.6f))yield return null;
        Ok(GameOver.Now==GameOver.Phase.Intro,"the 2D shots play again");
        GameOver.RequestSkip();
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now>=GameOver.Phase.Black,3f))yield return null;
        Ok(GameOver.Now>=GameOver.Phase.Black && GameOver.Cut && !GameOver.Shattered && GameOver.LowestShown==float.MaxValue,"Enter skips the 2D shots to the cut-in; no stage frame was ever shown");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.ScreenShowing,3f))yield return null;
        Ok(GameOver.ScreenShowing && GameOver.ShownAt-GameOver.CutAt<.4f,$"a skip reaches the screen quickly ({GameOver.ShownAt-GameOver.CutAt:F2} s)");

        // ---- Start over: the save overhaul keeps the company; a failed campaign begins a new attempt at campaign 1. ----
        foreach(var _ in Wait(1.4f))yield return null;
        string companyBefore=SaveVault.ActiveId;int failedBefore=SaveVault.History.campaignsFailed;
        GameOver.StartOver();
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene") && RunManager.Instance,90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var fresh=RunManager.Instance;
        Ok(fresh && !fresh.IsGameOver && fresh.cycleNumber==1 && !GameOver.Running,$"Start over begins a fresh campaign at camp (cycle {(fresh?fresh.cycleNumber:0)})");
        Ok(SaveVault.ActiveId==companyBefore && SaveVault.History.campaignsFailed==failedBefore && failedBefore>=1,$"the company is kept and the failure is on its record once (company {(companyBefore==""?"legacy":companyBefore[..6])}, failed {SaveVault.History.campaignsFailed})");
    }
}
