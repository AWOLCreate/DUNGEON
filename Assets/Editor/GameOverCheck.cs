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
        try{job??=(SessionState.GetString("GameOverCheck.Shots","")!=""?Pictures(SessionState.GetString("GameOverCheck.Shots","")):Play());if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SaveVault.FolderOverride=null;SaveVault.Enabled=wasEnabled;PlayerPrefs.SetInt(GameOver.SeenKey,seen);
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"GAMEOVER results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static void Picture(string folder,string name)
    {
        var cam=GameOver.StageCamera;if(!cam)return;
        var keep=cam.targetTexture;var rt=new RenderTexture(1600,900,24){antiAliasing=4};
        bool was=cam.enabled;cam.enabled=true;cam.targetTexture=rt;cam.Render();cam.Render();
        var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();RenderTexture.active=null;
        cam.targetTexture=keep;cam.enabled=was;rt.Release();
        Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
        Debug.Log("GAMEOVER shot "+Path.Combine(folder,name+".png"));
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
        GameOver.Play(people,"Pictures");
        foreach(var _ in Wait(GameOver.FadeIn+1.5f))yield return null;
        Picture(folder,"1-raised");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now==GameOver.Phase.Drop,15f))yield return null;
        foreach(var _ in Wait(.25f))yield return null;
        Picture(folder,"2-falling");
        // The last frame before the cut: step the drop by hand to just above the cut line.
        Ok(GameOver.Now==GameOver.Phase.Drop,"still falling when the second picture was taken");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now>=GameOver.Phase.Black,5f))yield return null;
        Ok(GameOver.Figures==3 && GameOver.LowestShown>GameOver.ContactTop,$"three figures, lowest blade shown {GameOver.LowestShown:F3} m");
        var c=GameOver.StageCamera;
        if(c){c.transform.position=new Vector3(1.7f+2.2f,1.3f,1.6f);c.transform.LookAt(new Vector3(1.7f,1.0f,-.5f));}
        GameOver.Reveal(); // the stage as it stood at the cut, for the picture only
        Picture(folder,"3-side");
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
        Ok(rm.IsGameOver && GameOver.Staging && GameOver.Now==GameOver.Phase.Hold,"leaving the guild unpaid plays the scene");
        Ok(party>=1 && GameOver.Figures==party && GameOver.Guillotines==party,$"every player in the party is on a guillotine of their own ({party} in the party, {GameOver.Figures} figures, {GameOver.Guillotines} guillotines)");
        foreach(var _ in Wait(.5f))yield return null;
        Ok(!SceneManager.GetActiveScene().name.EndsWith("Scene") && SceneManager.sceneCount==1,$"the scene stands alone ({SceneManager.GetActiveScene().name}, {SceneManager.sceneCount} loaded)");
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.Now==GameOver.Phase.Drop,15f))yield return null;
        float dropFrom=GameOver.LowestShown;
        foreach(var _ in TrialWait.RealUntil(()=>GameOver.ScreenShowing,15f))yield return null;
        Ok(GameOver.Cut && GameOver.ScreenShowing,"the blades drop and the screen cuts to Game Over");
        Ok(GameOver.LowestShown>GameOver.ContactTop && GameOver.LowestShown<dropFrom-1f,$"the cut comes before a blade reaches any player (lowest blade shown {GameOver.LowestShown:F3} m, highest player point in its path {GameOver.ContactTop:F3} m, raised at {dropFrom:F2} m)");
        Ok(GameOver.SkipAllowed,"once seen, the scene can be skipped");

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

        // ---- Start over: a fresh profile, the old save set aside. ----
        foreach(var _ in Wait(1.4f))yield return null;
        GameOver.StartOver();
        foreach(var _ in TrialWait.RealUntil(()=>In("CampScene") && RunManager.Instance,90f))yield return null;
        foreach(var _ in Wait(2))yield return null;
        var fresh=RunManager.Instance;
        Ok(fresh && !fresh.IsGameOver && fresh.cycleNumber==1 && !GameOver.Running,$"Start over begins a fresh campaign at camp (cycle {(fresh?fresh.cycleNumber:0)})");
        Ok(TitleScreen.SetAsideTo!="" && File.Exists(TitleScreen.SetAsideTo),"the lost save is set aside, not deleted: "+TitleScreen.SetAsideTo);
    }
}
