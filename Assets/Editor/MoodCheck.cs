using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Dynamic lighting: checks the mood system and photographs it from the player's own camera.
//   -executeMethod MoodCheck.Run -moodScene camp|guild|kista|hollowdeep [-destination hollowdeep] [-shotFolder <folder>]
//   prints "MOOD results N checks, M failures" and writes <scene>-<what>.png (960x540)
[InitializeOnLoad]
public static class MoodCheck
{
    const string Key="Dungeon.MoodCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static MoodCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("MOOD FAIL "+what);}else Debug.Log("MOOD ok "+what);}
    static string Arg(string name,string fallback){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:fallback;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        string scene=Arg("-moodScene","camp");
        SessionState.SetString(Key+".Scene",scene);
        SessionState.SetString(Key+".Folder",Arg("-shotFolder","Art/PhaseX/Lighting/Shots"));
        SessionState.SetInt("Kista.Seed",11);
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene(scene switch{"guild"=>"Assets/Scenes/GuildScene.unity","camp"=>"Assets/Scenes/CampScene.unity",_=>"Assets/Scenes/DungeonScene.unity"});
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        WorldMood.ForceHour=-1;WorldMood.ForcePlace="";WorldMood.BlendSeconds=2.2f;
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"MOOD results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static string folder,scene;
    static void Shoot(string what)
    {
        var cam=Camera.main;if(!cam){Debug.LogWarning("MOOD no camera for "+what);return;}
        var rt=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);
        var old=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=old;
        var prev=RenderTexture.active;RenderTexture.active=rt;
        var t=new Texture2D(960,540,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,960,540),0,0);t.Apply();RenderTexture.active=prev;
        File.WriteAllBytes(Path.Combine(folder,$"{scene}-{what}.png"),t.EncodeToPNG());
        var px=t.GetPixels();float lum=px.Average(c=>c.r*.3f+c.g*.59f+c.b*.11f);
        Debug.Log($"MOOD shot {scene}-{what} mean brightness {lum:F3}");
        Object.Destroy(t);rt.Release();
    }
    static float Ambient=>(RenderSettings.ambientSkyColor.r+RenderSettings.ambientSkyColor.g+RenderSettings.ambientSkyColor.b)/3;
    static IEnumerator<object> Play()
    {
        scene=SessionState.GetString(Key+".Scene","camp");folder=SessionState.GetString(Key+".Folder","");
        Directory.CreateDirectory(folder);
        bool dungeon=scene is "kista" or "hollowdeep";
        for(int i=0;i<900 && (!DungeonParty.Local<PlayerAttack>() || dungeon && !KistaWorld.Live);i++)yield return null;
        foreach(var _ in Wait(3))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        var mood=WorldMood.Live;
        Ok(mood,"the scene has a mood");
        if(!mood)yield break;
        WorldMood.BlendSeconds=0;
        // ---- The day, in numbers ----
        var dawn=WorldMood.OutdoorAt(6.4f);var noon=WorldMood.OutdoorAt(13);var dusk=WorldMood.OutdoorAt(19.4f);var night=WorldMood.OutdoorAt(1);
        WorldMood.SunAt(13,out bool noonMoon);WorldMood.SunAt(1,out bool nightMoon);
        Ok(!noonMoon && nightMoon && WorldMood.SunAt(13,out _).eulerAngles.x>WorldMood.SunAt(7,out _).eulerAngles.x,"the sun climbs to midday; the moon lights the night");
        Ok(noon.sunPower>dawn.sunPower && dawn.sunPower>night.sunPower,"noon is brightest, then dawn, then night");
        Ok(dusk.sun.r>dusk.sun.b*2 && dawn.sun.r>dawn.sun.b*1.3f && night.sun.b>night.sun.r,"dawn and dusk are warm, night is blue");
        Ok(WorldMood.Regions.Values.All(m=>(m.sky.r+m.sky.g+m.sky.b)/3 is >.09f and <.26f),"underground ambient stays in the range creatures see by");
        // ---- Living light ----
        Ok(LightLife.Classify(new Color(1,.62f,.28f))==LightLife.Kind.Flame && LightLife.Classify(new Color(.32f,.78f,1))==LightLife.Kind.Crystal
           && LightLife.Classify(new Color(1,.05f,.02f))==LightLife.Kind.Lava && LightLife.Classify(new Color(.8f,.85f,1))==LightLife.Kind.Steady
           && LightLife.Classify(new Color(.6f,.2f,1))==LightLife.Kind.Magic,"lights are read by colour: flame, crystal, lava, magic, steady");
        float lo=9,hi=0,sum=0;for(int i=0;i<600;i++){float f=LightLife.Factor(LightLife.Kind.Flame,i*.05f,3.3f);lo=Mathf.Min(lo,f);hi=Mathf.Max(hi,f);sum+=f;}
        Ok(hi-lo>.15f && lo>.45f && Mathf.Abs(sum/600-1)<.08f,$"a flame flickers ({lo:F2} to {hi:F2}, mean {sum/600:F2}) without changing its average");
        var probe=new GameObject("Probe torch").AddComponent<Light>();probe.type=LightType.Point;probe.color=new Color(1,.6f,.25f);probe.intensity=2;
        probe.transform.position=Camera.main.transform.position+Camera.main.transform.forward*2;
        foreach(var _ in Wait(2.6f))yield return null;
        var seen=new List<float>();for(int i=0;i<20;i++){seen.Add(probe.intensity);foreach(var _ in Wait(.08f))yield return null;}
        probe.intensity=4;foreach(var _ in Wait(.1f))yield return null;
        float after=probe.intensity;
        Ok(seen.Max()-seen.Min()>.01f && seen.Average() is >1.5f and <2.5f && after is >2.6f and <5.6f,$"a torch in the scene flickers about its owner's value and follows a new one ({seen.Min():F2}-{seen.Max():F2}, then {after:F2})");
        Object.Destroy(probe.gameObject);
        // ---- Photographs ----
        var cc=me.GetComponent<CharacterController>();
        void Put(Vector3 feet,float yaw){cc.enabled=false;me.transform.position=feet;me.transform.rotation=Quaternion.Euler(0,yaw,0);cc.enabled=true;}
        if(scene is "camp" or "guild")
        {
            float yaw=me.transform.eulerAngles.y;
            foreach(var (h,name) in new[]{(6.4f,"dawn"),(10f,"morning"),(13.5f,"noon"),(17.2f,"afternoon"),(19.4f,"dusk"),(21f,"twilight"),(23.5f,"night")})
            {
                WorldMood.ForceHour=h;yield return null;yield return null;
                if(name=="noon")Ok(mood.Place==(scene=="guild"?"guild":"day"),$"{scene} is lit as {mood.Place}");
                Shoot(name);
                if(name=="dusk" || name=="noon"){Put(me.transform.position,yaw+150);foreach(var _ in Wait(.4f))yield return null;Shoot(name+"-back");Put(me.transform.position,yaw);foreach(var _ in Wait(.3f))yield return null;}
            }
            WorldMood.ForceHour=-1;
            if(scene=="camp")
            {
                WorldMood.CampHour=21.5f;yield return null;yield return null;
                Ok(Mathf.Approximately(mood.Hour,21.5f) && mood.Current.sunPower<.6f,"camp keeps the hour the party came home at (evening here)");
                WorldMood.CampHour=10;
            }
            yield break;
        }
        var w=KistaWorld.Live;var plan=w.plan;
        // Outside at the caravan, through the day.
        var zone=Object.FindAnyObjectByType<CaravanZone>();
        if(zone)
        {
            var at=zone.transform.position;var gate=w.transform.TransformPoint(Vector3.zero);
            var look=gate-at;look.y=0;float yaw=look.sqrMagnitude>1?Quaternion.LookRotation(look).eulerAngles.y:0;
            Put(at+Vector3.up*.2f,yaw);foreach(var _ in Wait(1.5f))yield return null;
            Ok(mood.Place=="day","at the caravan it is outdoors");
            foreach(var (h,name) in new[]{(6.4f,"dawn"),(13.5f,"noon"),(19.4f,"dusk"),(21f,"twilight"),(23.5f,"night")}){WorldMood.ForceHour=h;yield return null;yield return null;Shoot("surface-"+name);}
            WorldMood.ForceHour=-1;
        }
        // Underground, each region in its largest room, standing at one end and looking along it.
        var tr0=typeof(KistaWorld).GetField("rooms",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(w) as List<Transform>;
        var regions=plan.rooms.Select((r,i)=>(r,i)).Where(x=>x.i>0 && x.i<tr0.Count && tr0[x.i] && x.i!=plan.boss).GroupBy(x=>w.MoodAt(tr0[x.i].position+Vector3.up)).Where(g=>g.Key!="");
        int shots=0;
        foreach(var g in regions)
        {
            var best=g.OrderByDescending(x=>x.r.width*x.r.length).First();
            var room=best.r;var centre=w.transform.TransformPoint(Vector3.zero);
            var tr=typeof(KistaWorld).GetField("rooms",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(w) as List<Transform>;
            var t=tr[best.i];
            var along=t.forward;var feet=t.position-along*(room.length*.4f)+Vector3.up*.15f;
            Put(feet,Quaternion.LookRotation(along).eulerAngles.y);
            foreach(var _ in Wait(1.6f))yield return null;
            string want=g.Key;
            Ok(mood.Place==want,$"{g.Key} room {best.i} is lit as {mood.Place}");
            Ok(WorldMood.OpenSky(want) || Ambient is >.09f and <.26f,$"{g.Key}: ambient {Ambient:F3} stays in the creatures' range");
            Shoot($"{shots:00}-{g.Key}");shots++;
            WorldMood.ForceHour=23;yield return null;yield return null;
            if(!WorldMood.OpenSky(want))Ok(mood.Place==want && Mathf.Abs(mood.Current.fogDensity-WorldMood.Regions.GetValueOrDefault(want,mood.Current).fogDensity)<.0001f,$"{g.Key}: underground the hour does not change the mood");
            else {Ok(mood.Current.sunPower<WorldMood.Regions[want].sunPower,$"{g.Key}: open to the sky, night darkens it");Shoot($"{shots-1:00}-{g.Key}-night");}
            WorldMood.ForceHour=-1;
        }
        if(plan.boss>=0 && w.Biome && w.Biome.name=="Fortress")
        {
            var tr=typeof(KistaWorld).GetField("rooms",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(w) as List<Transform>;
            if(plan.boss<tr.Count && tr[plan.boss]){var t=tr[plan.boss];Put(t.position-t.forward*(plan.rooms[plan.boss].length*.4f)+Vector3.up*.15f,t.eulerAngles.y);foreach(var _ in Wait(1.6f))yield return null;Ok(mood.Place=="throne","the throne hall has its own mood");Shoot("throne");}
        }
        // Atmosphere off: the grade goes, the light stays.
        GameSettings.Atmosphere=false;yield return null;yield return null;
        var data=UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(Camera.main);
        Ok(!data.renderPostProcessing && RenderSettings.fog,"with atmosphere effects off the post effects stop and the fog stays");
        Shoot("atmosphere-off");
        GameSettings.Atmosphere=true;
    }
}
