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
        if(job==null){was=GameSettings.StorageKey;GameSettings.StorageKey="Dungeon.SettingsTest";GameSettings.ResetAll();}
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        GameSettings.ResetAll();GameSettings.StorageKey=was;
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
        GameSettings.Captions=true;
        var cam=Camera.main;
        AudioCuePlayer.Play("Warning",cam.transform.position+cam.transform.right*6,Bus.Environment);
        foreach(var _ in Wait(.1f))yield return null;
        var said=SettingsMenu.Live.Captions.Select(c=>c.text).ToList();
        Ok(said.Any(c=>c.Contains("Warning") && c.Contains("right")),$"a warning sound is captioned with its side ({string.Join(", ",said)})");
        AudioCuePlayer.Play("HoundAlert",cam.transform.position-cam.transform.right*6,Bus.Voices,.5f);
        AudioCuePlayer.Play("Lunge",cam.transform.position+cam.transform.forward*6,Bus.Attacks,.5f);
        AudioCuePlayer.Play("Door",cam.transform.position-cam.transform.forward*6,Bus.Environment,.5f);
        foreach(var _ in Wait(.1f))yield return null;
        said=SettingsMenu.Live.Captions.Select(c=>c.text).ToList();
        Ok(said.Any(c=>c.Contains("hound") && c.Contains("left")),$"a creature's voice is captioned by kind and side ({string.Join(", ",said)})");
        Ok(said.Any(c=>c.Contains("Attack: lunge") && c.Contains("ahead")),"a creature's attack is captioned");
        Ok(said.Any(c=>c.Contains("A door") && c.Contains("behind")),"a door is named, not just 'a sound'");
        Ok(SoundCaptions.Describe("Swing",Bus.Combat)==null && SoundCaptions.Describe("HoundStep",Bus.Footfalls)==null,"the player's own swings and creature steps get no caption");
        Ok(GameSettings.HudScale>=GameSettings.Scale,"on-screen warnings grow with the text size setting");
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
        Ok(ShadowBudget.TierSet && ShadowBudget.Allowed==2 && casting<=2 && casting>0,$"at Medium at most {ShadowBudget.Allowed} point lights cast shadows, with 6 more torches lit ({casting} do)");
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
