using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

// Phase X sections 185-186: graphics, audio, controls and accessibility settings.
//   -executeMethod SettingsCheck.Run   prints "SETTINGS results N checks, M failures"
[InitializeOnLoad]
public static class SettingsCheck
{
    const string Key="Dungeon.SettingsCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string was;
    // The Mix levels live in the editor-wide PlayerPrefs the person's own editor shares: put back exactly what was stored.
    static List<(string bus,bool had,float level)> mix;
    static void RestoreMix(){if(mix==null)return;foreach(var (b,had,v) in mix){var bus=(Bus)Enum.Parse(typeof(Bus),b);if(had)AudioCuePlayer.Level(bus,v);else{AudioCuePlayer.Level(bus,GameSettings.DefaultLevel(bus));PlayerPrefs.DeleteKey("Mix."+b);}}PlayerPrefs.Save();}
    static SettingsCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("SETTINGS FAIL "+what);}else Debug.Log("SETTINGS ok "+what);}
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
        if(job==null){was=GameSettings.StorageKey;GameSettings.StorageKey="Dungeon.SettingsTest";GameSettings.ResetAll();mix=Enum.GetNames(typeof(Bus)).Select(b=>(b,PlayerPrefs.HasKey("Mix."+b),PlayerPrefs.GetFloat("Mix."+b))).ToList();}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        GameSettings.ResetAll();GameSettings.StorageKey=was;RestoreMix();
        if(mix!=null)Ok(mix.All(m=>PlayerPrefs.HasKey("Mix."+m.bus)==m.had && (!m.had || PlayerPrefs.GetFloat("Mix."+m.bus)==m.level)),"every stored Mix level is put back as it was ("+string.Join(", ",mix.Where(m=>m.had).Select(m=>m.bus+" "+m.level.ToString("0.00")))+")");
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"SETTINGS results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>(),90f))yield return null;
        foreach(var _ in Wait(1))yield return null;
        var source=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GetAssetPath(GraphicsSettings.defaultRenderPipeline));
        float sourceScale=source?source.renderScale:-1,sourceShadow=source?source.shadowDistance:-1;
        // ---- Graphics ----
        GameSettings.VSync=false;GameSettings.FrameLimit=2;
        Ok(QualitySettings.vSyncCount==0 && Application.targetFrameRate==90,$"vertical sync off and a 90 fps limit ({QualitySettings.vSyncCount}, {Application.targetFrameRate})");
        GameSettings.VSync=true;
        Ok(QualitySettings.vSyncCount==1 && Application.targetFrameRate==-1,"vertical sync on leaves the frame rate to the display");
        GameSettings.Textures=1;
        Ok(QualitySettings.globalTextureMipmapLimit==1,"texture quality halves texture resolution");
        GameSettings.Shadows=0;GameSettings.RenderScale=.7f;GameSettings.AA=2;GameSettings.Lighting=0;
        var p=QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        Ok(p && p==GameSettings.Pipeline && p.shadowDistance==0 && Mathf.Approximately(p.renderScale,.7f) && p.msaaSampleCount==4 && p.maxAdditionalLightsCount==2,
            $"shadows off, render scale 70%, MSAA 4x and fewer lights reach the renderer ({p?.shadowDistance}, {p?.renderScale}, {p?.msaaSampleCount}, {p?.maxAdditionalLightsCount})");
        Ok(source && Mathf.Approximately(source.renderScale,sourceScale) && Mathf.Approximately(source.shadowDistance,sourceShadow),"the project's own pipeline asset is untouched");
        GameSettings.Shadows=3;
        Ok(p.shadowDistance==80 && p.shadowCascadeCount==4,"high shadows: 80 m, four cascades");
        Ok(PlayerPrefs.GetFloat(GameSettings.StorageKey+".RenderScale")==.7f && PlayerPrefs.GetInt(GameSettings.StorageKey+".Shadows")==3,"settings are saved");
        // ---- Audio ----
        float master=AudioCuePlayer.Level(Bus.Master);
        AudioCuePlayer.Level(Bus.Monsters,.5f);
        var mixer=Resources.Load<UnityEngine.Audio.AudioMixer>("Resonance/Dungeon");
        mixer.GetFloat("Monsters",out float db);
        Ok(Mathf.Approximately(AudioCuePlayer.Level(Bus.Monsters),.5f) && Mathf.Abs(db-20*Mathf.Log10(.5f))<.5f,$"the creature volume reaches the mixer ({db:0.0} dB)");
        AudioCuePlayer.Level(Bus.Monsters,1);AudioCuePlayer.Level(Bus.Master,master);
        // The four buses the page lacked (a stray stored zero on Movement silenced the player's gear with no way back
        // short of the F9 board), and the reset button. Every stored Mix level is put back when the trial ends.
        var rows=GameSettings.AudioRows.Select(a=>a.bus).ToList();
        Ok(new[]{Bus.Movement,Bus.Footfalls,Bus.Attacks,Bus.Voices}.All(rows.Contains) && rows.Distinct().Count()==rows.Count,$"the audio page lists Movement, Footfalls, Attacks and creature voices ({string.Join(", ",GameSettings.AudioRows.Select(a=>a.label))})");
        Ok(Enum.GetValues(typeof(Bus)).Cast<Bus>().All(b=>rows.Contains(b) || b==Bus.SFX || b==Bus.Environment),"every bus but SFX and Environment has a row (those two ride under the reset)");
        foreach(var b in new[]{Bus.Movement,Bus.Footfalls,Bus.Attacks,Bus.Voices})
        {
            AudioCuePlayer.Level(b,.25f);mixer.GetFloat(b.ToString(),out float d);
            Ok(Mathf.Abs(d-20*Mathf.Log10(.25f))<.5f && Mathf.Approximately(PlayerPrefs.GetFloat("Mix."+b),.25f),$"the {b} row reaches the mixer and is saved ({d:0.0} dB)");
        }
        AudioCuePlayer.Level(Bus.Movement,0);mixer.GetFloat("Movement",out float zero);
        Ok(zero<=-79.9f && AudioCuePlayer.Level(Bus.Movement)==0,$"a zero Movement level silences its fader ({zero:0.0} dB)");
        AudioCuePlayer.Level(Bus.Movement,AudioCuePlayer.Level(Bus.Movement)+.05f);mixer.GetFloat("Movement",out float up);
        Ok(Mathf.Approximately(AudioCuePlayer.Level(Bus.Movement),.05f) && up>-27,$"and one press of '>' raises it again ({up:0.0} dB)");
        AudioCuePlayer.Level(Bus.Master,.3f);AudioCuePlayer.Level(Bus.Ambience,0);GameSettings.HeartbeatVolume=.5f;
        GameSettings.ResetAudioLevels();
        var off=new List<string>();
        foreach(Bus b in Enum.GetValues(typeof(Bus)))
        {
            mixer.GetFloat(b.ToString(),out float d);float want=GameSettings.DefaultLevel(b);
            bool hushable=b==Bus.Ambience||b==Bus.World||b==Bus.Environment;
            if(!Mathf.Approximately(AudioCuePlayer.Level(b),want) || !Mathf.Approximately(PlayerPrefs.GetFloat("Mix."+b,-1),want) || (hushable?d>20*Mathf.Log10(want)+.05f:Mathf.Abs(d-20*Mathf.Log10(want))>.05f))off.Add($"{b} {AudioCuePlayer.Level(b):0.00} {d:0.0} dB");
        }
        Ok(off.Count==0,"'Reset audio levels' puts every bus back (Master 80%, the rest 100%) and the mixer follows"+(off.Count>0?": "+string.Join(", ",off):""));
        Ok(Mathf.Approximately(GameSettings.HeartbeatVolume,.5f),"and leaves the other settings (here the heartbeat volume) alone");GameSettings.HeartbeatVolume=.8f;
        // ---- Controls ----
        var fpc=Object.FindAnyObjectByType<StarterAssets.FirstPersonController>();
        if(fpc)
        {
            foreach(var _ in Wait(.2f))yield return null;
            float before=fpc.RotationSpeed;
            GameSettings.MouseLook=2;GameSettings.PadLook=1.5f;
            string scheme=fpc.GetComponent<UnityEngine.InputSystem.PlayerInput>()?.currentControlScheme;float want=scheme==null||scheme=="KeyboardMouse"?2:1.5f;
            foreach(var _ in Wait(.2f))yield return null;
            Ok(Mathf.Approximately(fpc.RotationSpeed,before*want),$"look sensitivity follows the device in use ({scheme}: {before} to {fpc.RotationSpeed})");
            GameSettings.MouseLook=1;GameSettings.PadLook=1;
            foreach(var _ in Wait(.2f))yield return null;
            Ok(Mathf.Approximately(fpc.RotationSpeed,before),"and back");
        }
        else Ok(false,"a first-person controller to tune");
        // ---- Accessibility ----
        GameSettings.HitStop=false;
        Ok(!CombatTuning.Live.HitStopOn && CombatTuning.Live.hitStop,"hit-stop can be turned off without changing the combat tuning asset");
        GameSettings.HitStop=true;
        Ok(GameSettings.HudScale>=GameSettings.Scale,"on-screen warnings grow with the text size setting");
        // ---- The first-person view: field of view, the arms' lens, sway and bob ----
        {
            var kept=new (string key,Func<float> get,Action<float> set,float usual,float least,float most,float inside)[]{
                ("WorldView",()=>GameSettings.WorldView,v=>GameSettings.WorldView=v,50,40,80,62),("ViewLens",()=>GameSettings.ViewLens,v=>GameSettings.ViewLens=v,54,44,70,60),
                ("ViewSway",()=>GameSettings.ViewSway,v=>GameSettings.ViewSway=v,1,0,1,.4f),("ViewBob",()=>GameSettings.ViewBob,v=>GameSettings.ViewBob=v,1,0,1,.3f)};
            foreach(var (key,get,set,usual,least,most,inside) in kept)
            {
                float first=get();set(-1000);float lo=get();set(1000);float hi=get();set(inside);
                float stored=PlayerPrefs.GetFloat(GameSettings.StorageKey+"."+key,-1);
                Ok(Mathf.Approximately(first,usual) && Mathf.Approximately(lo,least) && Mathf.Approximately(hi,most) && Mathf.Approximately(get(),inside) && Mathf.Approximately(stored,inside),
                    $"{key} starts at {first:0.##}, stays within {lo:0.##} to {hi:0.##} and is saved ({stored:0.##})");
            }
            var cam=Camera.main;var arms=Object.FindAnyObjectByType<FirstPersonViewModel>();
            foreach(var _ in Wait(.3f))yield return null;
            if(cam && arms && arms.isActiveAndEnabled)
            {
                Ok(Mathf.Abs(cam.fieldOfView-62)<.01f,$"the field of view reaches the player's camera ({cam.fieldOfView:0.0})");
                // The arms are drawn as their own lens would draw them: the squash across the view is the ratio of the two lenses.
                float want=Mathf.Tan(31*Mathf.Deg2Rad)/Mathf.Tan(30*Mathf.Deg2Rad),had=arms.transform.localScale.x/arms.transform.localScale.z;
                Ok(Mathf.Abs(want-had)<.001f,$"and the arms keep a lens of their own under it (squash {had:0.000}, asked {want:0.000})");
            }
            else Ok(false,"no first-person view in the scene to set");
            GameSettings.ResetAll();foreach(var _ in Wait(.3f))yield return null;
            Ok(kept.All(k=>Mathf.Approximately(k.get(),k.usual)) && (!cam || Mathf.Abs(cam.fieldOfView-50)<.01f),$"restore defaults puts all four back, and the camera with them ({(cam?cam.fieldOfView:0):0.0})");
        }
        // ---- RR-010: presets and the shadow budget ----
        GameSettings.ResetAll();
        Ok(GameSettings.Preset==1,"the default settings are the Medium preset");
        GameSettings.Preset=0;
        Ok(GameSettings.Preset==0 && GameSettings.Shadows==1 && Mathf.Approximately(GameSettings.RenderScale,.75f) && GameSettings.Lighting==0 && GameSettings.Pipeline.additionalLightsShadowmapResolution==ShadowBudget.Atlas[1] && Mathf.Approximately(GameSettings.Pipeline.renderScale,.75f),"Low sets low shadows, 75% render scale and fewer lights together");
        GameSettings.Preset=2;
        Ok(GameSettings.Preset==2 && GameSettings.Shadows==3,"High raises them");
        GameSettings.Lighting=0;
        Ok(GameSettings.Preset==3,"a change of one setting shows as Custom");
        GameSettings.Preset=1;
        var eye=Camera.main;var torches=new List<Light>();
        for(int i=0;i<6;i++){var l=new GameObject("budget torch "+i).AddComponent<Light>();l.type=LightType.Point;l.shadows=LightShadows.Soft;l.range=6;l.transform.position=(eye?eye.transform.position:Vector3.zero)+new Vector3(i*1.5f-4,1,3+i);torches.Add(l);}
        foreach(var _ in Wait(1.6f))yield return null;
        int casting=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l=>(l.type==LightType.Point || l.type==LightType.Spot) && l.shadows!=LightShadows.None && l.isActiveAndEnabled);
        Ok(ShadowBudget.TierSet && ShadowBudget.Allowed==4 && casting<=4 && casting>0,$"at Medium at most {ShadowBudget.Allowed} point lights cast shadows, with 6 more torches lit ({casting} do)");
        GameSettings.Shadows=0;
        foreach(var _ in Wait(.6f))yield return null;
        Ok(torches.All(l=>l.shadows==LightShadows.None),"with shadows off, none do");
        foreach(var l in torches)Object.Destroy(l.gameObject);
        GameSettings.ResetAll();
        // ---- The menu ----
        var me=DungeonParty.Local<CombatController>();
        SettingsMenu.Live.Show(true);
        Ok(SettingsMenu.Live.Open && me.MenuOpen && Cursor.lockState==CursorLockMode.None,"the settings open as a menu and free the cursor");
        SettingsMenu.Live.Show(false);
        Ok(!SettingsMenu.Live.Open && !me.MenuOpen,"and close again");
        GameSettings.ResetAll();
        Ok(GameSettings.Shadows==2 && GameSettings.VSync && Mathf.Approximately(GameSettings.RenderScale,1),"restore defaults");
    }
}
