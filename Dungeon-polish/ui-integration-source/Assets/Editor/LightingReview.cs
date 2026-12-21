using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Phase X milestone 32 (spec 167): Hollowdeep lighting review. A generated Hollowdeep grown until every region exists;
// the player stands in two rooms of each region and the review photographs them both ways from eye height with the
// game's own camera settings, counts the lights that reach each room and measures its brightness and colour.
//   -executeMethod LightingReview.Run   writes Art/PhaseX/Lighting/<region>.png and prints "LIGHT ..." lines
[InitializeOnLoad]
public static class LightingReview
{
    const string Key="Dungeon.LightingReview";
    static IEnumerator job;static int fails;
    static LightingReview(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",7);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");
        EditorApplication.update-=Tick;
        Debug.Log($"LIGHT done, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerator Play()
    {
        while(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>())yield return null;
        foreach(var _ in Wait(3))yield return null;
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        UnityEngine.Object.DestroyImmediate(live.gameObject);
        var w=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        foreach(var _ in Wait(2))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        me.GetComponent<Health>().ConfigureState(90000,90000,false);
        foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyAI>())e.gameObject.SetActive(false);
        string[] regions={"works","hollows","foundry","below"};
        for(int n=0;n<12 && regions.Any(r=>w.plan.rooms.Count(x=>x.region==r)<2) && w.Grow();n++)foreach(var _ in Wait(1))yield return null;
        foreach(var _ in Wait(2))yield return null;
        Debug.Log($"LIGHT ambient mode {RenderSettings.ambientMode} sky {RenderSettings.ambientSkyColor} flat {RenderSettings.ambientLight} intensity {RenderSettings.ambientIntensity} fog {RenderSettings.fog} {RenderSettings.fogColor} {RenderSettings.fogMode} {RenderSettings.fogDensity} {RenderSettings.fogStartDistance}-{RenderSettings.fogEndDistance}");
        foreach(var l in UnityEngine.Object.FindObjectsByType<Light>().Where(l=>l.type==LightType.Directional))Debug.Log($"LIGHT sun {l.name} {l.color} {l.intensity} enabled {l.enabled}");
        var rooms=w.Rooms;var main=Camera.main;
        var cam=new GameObject("ReviewCam").AddComponent<Camera>();cam.CopyFrom(main);cam.enabled=false;cam.fieldOfView=70;
        var rt=new RenderTexture(800,450,24);cam.targetTexture=rt;
        var body=me.GetComponent<CharacterController>();
        foreach(var region in regions)
        {
            var picks=Enumerable.Range(0,w.plan.rooms.Count).Where(i=>w.plan.rooms[i].region==region && i<rooms.Length).Take(2).ToList();
            if(picks.Count==0){Debug.LogWarning("LIGHT no room in "+region);continue;}
            var sheet=new Texture2D(1600,450*picks.Count,TextureFormat.RGB24,false);
            for(int k=0;k<picks.Count;k++)
            {
                int i=picks[k];var centre=rooms[i].position;
                if(body)body.enabled=false;me.transform.position=centre+Vector3.up*.2f;if(body)body.enabled=true;
                foreach(var _ in Wait(1.2f))yield return null;
                var eye=centre+Vector3.up*1.8f;
                // Look along the longest open line and the one opposite.
                Vector3 best=Vector3.forward;float far=0;
                for(int a=0;a<16;a++){var d=Quaternion.Euler(0,a*22.5f,0)*Vector3.forward;float r=Physics.Raycast(eye,d,out var hit,60,~0,QueryTriggerInteraction.Ignore)?hit.distance:60;if(r>far){far=r;best=d;}}
                float back=Physics.Raycast(eye,-best,out var bh,60,~0,QueryTriggerInteraction.Ignore)?bh.distance:60;
                var lamps=UnityEngine.Object.FindObjectsByType<Light>().Where(l=>l.enabled && l.type!=LightType.Directional && (l.transform.position-centre).magnitude<l.range+6).ToList();
                for(int v=0;v<2;v++)
                {
                    var dir=v==0?best:-best;
                    cam.transform.SetPositionAndRotation(eye-dir*Mathf.Min(2.5f,(v==0?back:far)-.4f),Quaternion.LookRotation(dir+Vector3.down*.12f));
                    cam.Render();RenderTexture.active=rt;
                    var shot=new Texture2D(800,450,TextureFormat.RGB24,false);shot.ReadPixels(new Rect(0,0,800,450),0,0);shot.Apply();RenderTexture.active=null;
                    var px=shot.GetPixels();float lum=0;Color mean=Color.black;int dark=0;
                    foreach(var p in px){float y=.2126f*p.r+.7152f*p.g+.0722f*p.b;lum+=y;mean+=p;if(y<.04f)dark++;}
                    lum/=px.Length;mean/=px.Length;
                    Debug.Log($"LIGHT {region} room {i} {w.plan.rooms[i].module} view {v}: lum {lum:0.000} mean ({mean.r:0.00},{mean.g:0.00},{mean.b:0.00}) black {100f*dark/px.Length:0}% lights {lamps.Count} [{string.Join(", ",lamps.GroupBy(l=>l.name).Select(g=>g.Key+" "+g.Count()))}]");
                    sheet.SetPixels(v*800,(picks.Count-1-k)*450,800,450,px);
                    UnityEngine.Object.Destroy(shot);
                }
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine("Art/PhaseX/Lighting",region+".png"),sheet.EncodeToPNG());
        }
    }
}
