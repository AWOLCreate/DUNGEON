using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

// Where each mixer fader's value at game start comes from (the Movement fader read -80 dB in an injury audio trial).
// Reads every bus's stored level (PlayerPrefs "Mix.<Bus>", the store AudioCuePlayer reads in Awake), the mixer asset's
// own snapshot value, and the live fader on the first frames of play. Changes nothing.
//   -executeMethod InjuryMixCheck.Run (with sp.ps1 -AudioMuted: needs a live device)   prints "MIX results N checks, M failures"
[InitializeOnLoad]
public static class InjuryMixCheck
{
    const string Key="Dungeon.InjuryMixCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static InjuryMixCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("MIX FAIL "+what);}else Debug.Log("MIX PASS "+what);}
    static void Note(string s)=>Debug.Log("MIX NOTE "+s);
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Resources/Resonance/Dungeon.mixer");
        var text=System.IO.File.ReadAllText("Assets/Resources/Resonance/Dungeon.mixer");
        Note($"mixer asset: snapshot float overrides {(text.Contains("m_FloatValues: {}")?"none (every group at its 0 dB default)":"present")}");
        foreach(var b in Enum.GetNames(typeof(Bus)))
            Note($"stored before play: Mix.{b} {(PlayerPrefs.HasKey("Mix."+b)?PlayerPrefs.GetFloat("Mix."+b).ToString("0.000"):"absent (default "+(b=="Master"?"0.8":"1")+")")}");
        EditorSceneManager.OpenScene("Assets/Scenes/GuildScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play().GetEnumerator();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"MIX results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Play()
    {
        for(int i=0;i<3;i++)yield return null;
        var mixer=Resources.Load<AudioMixer>("Resonance/Dungeon");
        var rows=new List<string>();bool match=true;string movement="";
        foreach(var b in Enum.GetNames(typeof(Bus)))
        {
            bool stored=PlayerPrefs.HasKey("Mix."+b);
            float level=PlayerPrefs.GetFloat("Mix."+b,b=="Master"?.8f:1);
            float want=20*Mathf.Log10(Mathf.Max(.0001f,level));
            bool got=mixer.GetFloat(b,out var db);
            if(!got || Mathf.Abs(db-want)>.05f)match=false;
            rows.Add($"{b} {db:0.0} dB ({(stored?"stored "+level.ToString("0.000"):"default")})");
            if(b=="Movement")movement=$"{db:0.0} dB from {(stored?$"the stored level Mix.Movement = {level:0.000}":"the default 1")}";
        }
        Ok(match,"every fader at game start is exactly the stored level (or the default when nothing is stored): "+string.Join(", ",rows));
        Note("Movement fader at game start: "+movement);
        Ok(AudioSettings.dspTime>0,$"a live audio device (DSP {AudioSettings.dspTime:0.0} s)");
        // The settings page's way back from a stray zero: the Movement row and 'Reset audio levels'. What was stored
        // (the person's own editor shares these PlayerPrefs) is put back afterwards, exactly.
        var saved=Enum.GetNames(typeof(Bus)).Select(b=>(b,had:PlayerPrefs.HasKey("Mix."+b),v:PlayerPrefs.GetFloat("Mix."+b))).ToList();
        try
        {
            Ok(GameSettings.AudioRows.Any(a=>a.bus==Bus.Movement),"the settings audio page has a Movement row ("+GameSettings.AudioRows.First(a=>a.bus==Bus.Movement).label+")");
            AudioCuePlayer.Level(Bus.Movement,0);mixer.GetFloat("Movement",out var silent);
            GameSettings.ResetAudioLevels();
            mixer.GetFloat("Movement",out var back);mixer.GetFloat("Master",out var master);
            Ok(silent<=-79.9f && Mathf.Abs(back)<.05f && Mathf.Abs(master-20*Mathf.Log10(.8f))<.05f,$"a stored zero ({silent:0.0} dB) is undone by 'Reset audio levels': Movement {back:0.0} dB, Master {master:0.0} dB");
        }
        finally
        {
            foreach(var (b,had,v) in saved){var bus=(Bus)Enum.Parse(typeof(Bus),b);if(had)AudioCuePlayer.Level(bus,v);else{AudioCuePlayer.Level(bus,GameSettings.DefaultLevel(bus));PlayerPrefs.DeleteKey("Mix."+b);}}
            PlayerPrefs.Save();
        }
        bool same=saved.All(s=>PlayerPrefs.HasKey("Mix."+s.b)==s.had && (!s.had || PlayerPrefs.GetFloat("Mix."+s.b)==s.v));
        Ok(same,"every stored Mix level is back as it was before the trial (Movement "+(PlayerPrefs.HasKey("Mix.Movement")?PlayerPrefs.GetFloat("Mix.Movement").ToString("0.000"):"absent")+")");
    }

    // ---- A picture of the settings Audio page (OnGUI is not drawn in batch mode, so the page is drawn by hand into a
    // render texture over the camp view). Shows a stored zero on Movement as "silent", then the page after the reset.
    //   -executeMethod InjuryMixCheck.Page   prints "MIXPAGE results N checks, M failures"; pictures in Dungeon-logs/injury/settings
    const string PageKey="Dungeon.InjuryMixCheck.Page";
    static string Pictures=>System.IO.Path.Combine(InjuryCheck.Captures,"settings");
    public static void Page()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(PageKey,true);
        EditorApplication.EnterPlaymode();
    }
    [InitializeOnLoadMethod] static void PageHook(){if(SessionState.GetBool(PageKey,false))EditorApplication.update+=PageTick;}
    static void PageTick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=PagePlay().GetEnumerator();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SessionState.SetBool(PageKey,false);
        EditorApplication.update-=PageTick;
        Debug.Log($"MIXPAGE results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> PagePlay()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>() && SettingsMenu.Live,90f))yield return null;
        for(float end=Time.realtimeSinceStartup+2;Time.realtimeSinceStartup<end;)yield return null;
        var menu=SettingsMenu.Live;
        Ok(menu,"the settings menu exists");if(!menu)yield break;
        System.IO.Directory.CreateDirectory(Pictures);
        var saved=Enum.GetNames(typeof(Bus)).Select(b=>(b,had:PlayerPrefs.HasKey("Mix."+b),v:PlayerPrefs.GetFloat("Mix."+b))).ToList();
        Note("stored Movement level before the pictures: "+(PlayerPrefs.HasKey("Mix.Movement")?PlayerPrefs.GetFloat("Mix.Movement").ToString("0.000"):"absent"));
        try
        {
            menu.Page=1;
            AudioCuePlayer.Level(Bus.Movement,0);AudioCuePlayer.Level(Bus.Footfalls,.6f);
            Ok(Shoot(menu,"AudioPage_silentMovement.png"),"a picture of the Audio page with Movement at zero");
            GameSettings.ResetAudioLevels();
            Ok(Shoot(menu,"AudioPage_afterReset.png"),"a picture of the Audio page after 'Reset audio levels'");
            menu.Page=0;
            Ok(Shoot(menu,"GraphicsPage.png"),"a picture of the Graphics page (no reset button there)");
            menu.Page=1;
        }
        finally
        {
            foreach(var (b,had,v) in saved){var bus=(Bus)Enum.Parse(typeof(Bus),b);if(had)AudioCuePlayer.Level(bus,v);else{AudioCuePlayer.Level(bus,GameSettings.DefaultLevel(bus));PlayerPrefs.DeleteKey("Mix."+b);}}
            PlayerPrefs.Save();
        }
        Ok(saved.All(s=>PlayerPrefs.HasKey("Mix."+s.b)==s.had && (!s.had || PlayerPrefs.GetFloat("Mix."+s.b)==s.v)),"every stored Mix level is back as it was");
    }
    static bool Shoot(SettingsMenu menu,string file)
    {
        const int W=1280,H=720;
        var rt=new RenderTexture(W,H,24);var was=RenderTexture.active;
        var cam=Camera.main;
        if(cam){var keep=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=keep;}
        RenderTexture.active=rt;
        if(!cam)GL.Clear(true,true,new Color(.1f,.1f,.12f));
        var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static;
        var begin=typeof(GUIUtility).GetMethod("BeginGUI",flags);var finish=typeof(GUIUtility).GetMethod("EndGUI",flags);
        bool drawn=false;
        if(begin==null || finish==null)Debug.LogError("MIXPAGE no GUIUtility.BeginGUI/EndGUI: "+string.Join(", ",typeof(GUIUtility).GetMethods(flags).Select(m=>m.Name).Distinct()));
        else
        {
            Note("BeginGUI("+string.Join(",",begin.GetParameters().Select(p=>p.ParameterType.Name))+"), EndGUI("+string.Join(",",finish.GetParameters().Select(p=>p.ParameterType.Name))+")");
            var keepEvent=Event.current;bool opened=false;
            Event.current=new Event{type=EventType.Repaint};
            try
            {
                // IMGUI only draws inside a GUI pass: open one the way an IMGUIContainer does.
                var depth=typeof(GUIUtility).GetProperty("guiDepth",flags);
                var cont=typeof(GUIUtility).GetMethods(flags).FirstOrDefault(m=>m.Name=="BeginContainer" && m.GetParameters().Length==1);
                if(cont!=null){cont.Invoke(null,new[]{Activator.CreateInstance(cont.GetParameters()[0].ParameterType,true)});opened=true;}
                Note($"guiDepth after BeginContainer {depth?.GetValue(null)}");
                var ps=begin.GetParameters();var args=new object[ps.Length];
                for(int i=0;i<ps.Length;i++)args[i]=ps[i].ParameterType==typeof(int)?0:ps[i].ParameterType.IsInstanceOfType(menu)?menu:(typeof(UnityEngine.Object).GetMethod("GetEntityId")?.ReturnType==ps[i].ParameterType?typeof(UnityEngine.Object).GetMethod("GetEntityId").Invoke(menu,null):Activator.CreateInstance(ps[i].ParameterType));
                begin.Invoke(null,args);
                GL.PushMatrix();GL.LoadPixelMatrix(0,W,H,0);
                menu.DrawMenu(1,W,H);
                GL.PopMatrix();
                drawn=true;
            }
            catch(Exception ex){Debug.LogException(ex);}
            finally
            {
                try{finish.Invoke(null,finish.GetParameters().Length==1?new object[]{0}:new object[finish.GetParameters().Length]);}catch(Exception ex){Debug.LogException(ex);}
                if(opened)try{typeof(GUIUtility).GetMethods(flags).FirstOrDefault(m=>m.Name=="EndContainer" && m.GetParameters().Length==0)?.Invoke(null,null);}catch(Exception ex){Debug.LogException(ex);}
                Event.current=keepEvent;
            }
        }
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,W,H),0,0);tex.Apply();
        RenderTexture.active=was;rt.Release();
        var path=System.IO.Path.Combine(Pictures,file);
        System.IO.File.WriteAllBytes(path,tex.EncodeToPNG());
        Note("picture "+path);
        return drawn;
    }
}
