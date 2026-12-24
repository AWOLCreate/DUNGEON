using System;using System.Collections.Generic;using System.IO;using System.Linq;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.AI;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using Object=UnityEngine.Object;
// Looks into every room of the Drowned Cathedral that has water, at low, half and full tide, with a camera that keeps the picture
// unclamped, and counts the pixels that are not a number, endless or blinding. One of them is enough: bloom spreads it over the view.
//   -executeMethod WaterGlareCheck.Run     (add -force-d3d12: the built game runs on it) prints WATERGLARE lines, pictures in Logs/WaterGlare
[InitializeOnLoad] public static class WaterGlareCheck
{
    const string K="WaterGlare.Run";static IEnumerator<object> job;static int frame=-1;static float began;static int checks,fails;static float white;
    static WaterGlareCheck(){EditorApplication.update+=Tick;}
    static void L(string s)=>Debug.Log("WATERGLARE "+s);
    public static void Run()=>Begin(false);
    //   -executeMethod WaterGlareCheck.Boss    the same in the High Altar while the Walking Chapel and then the Sea Bishop fight
    public static void Boss()=>Begin(true);
    static void Begin(bool boss){SessionState.SetBool(K,true);SessionState.SetBool(K+".Boss",boss);SessionState.SetInt("Kista.Force",boss?2:-1);SessionState.SetInt("Kista.Seed",7);SessionState.SetString("Dungeon.Modifiers.Force","none");EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();}
    static void Tick()
    {
        if(!SessionState.GetBool(K,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;frame=Time.frameCount;
        try{Time.captureFramerate=30;if(began==0)began=Time.realtimeSinceStartup;if(Time.realtimeSinceStartup-began>420)throw new Exception("time");job??=Play();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(K,false);EditorApplication.Exit(fails>0 || checks==0?1:0);
    }
    static IEnumerable<object> Wait(float s){float u=Time.time+s;while(Time.time<u)yield return null;}
    // The picture before any effect, and the same view as the player gets it.
    static (int bad,int blind,float top) Look(string name,Vector3 eye,Vector3 look,bool keep)
    {
        var cam=new GameObject("Eye").AddComponent<Camera>();if(Camera.main)cam.CopyFrom(Camera.main);cam.enabled=false;cam.allowHDR=true;cam.fieldOfView=75;cam.nearClipPlane=.05f;cam.cullingMask=~0;
        cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));var data=cam.GetUniversalAdditionalCameraData();
        // With all the player's own camera has: its effects are what turn one broken pixel into a wall of white.
        if(Camera.main && Camera.main.TryGetComponent<UniversalAdditionalCameraData>(out var his))EditorUtility.CopySerialized(his,data);data.volumeLayerMask=~0;data.renderType=CameraRenderType.Base;data.cameraStack?.Clear();
        var rt=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGBFloat);cam.targetTexture=rt;int bad=0,blind=0;float top=0;
        data.renderPostProcessing=false;cam.Render();RenderTexture.active=rt;var t=new Texture2D(W,H,TextureFormat.RGBAFloat,false);t.ReadPixels(new Rect(0,0,W,H),0,0);
        foreach(var c in t.GetRawTextureData<Vector4>()){float v=c.x+c.y+c.z;if(float.IsNaN(v) || float.IsInfinity(v))bad++;else{top=Mathf.Max(top,v);if(v>300)blind++;}}
        Object.DestroyImmediate(t);cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
        if(keep || bad>0)
        {
            var show=RenderTexture.GetTemporary(W,H,24,RenderTextureFormat.ARGBFloat);cam.targetTexture=show;data.renderPostProcessing=true;cam.Render();RenderTexture.active=show;t=new Texture2D(W,H,TextureFormat.RGBAFloat,false);t.ReadPixels(new Rect(0,0,W,H),0,0);
            var seen=t.GetPixels();white=Mathf.Max(white,seen.Count(c=>c.r+c.g+c.b>2.7f)*100f/seen.Length);
            var u=new Texture2D(W,H,TextureFormat.RGB24,false);u.SetPixels(seen.Select(c=>new Color(Mathf.Clamp01(c.r),Mathf.Clamp01(c.g),Mathf.Clamp01(c.b)).gamma).ToArray());
            Directory.CreateDirectory("Logs/WaterGlare");File.WriteAllBytes($"Logs/WaterGlare/{name}.png",u.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(show);Object.DestroyImmediate(t);Object.DestroyImmediate(u);
        }
        Object.DestroyImmediate(cam.gameObject);return(bad,blind,top);
    }
    static void End(){checks++;bool ok=white<8;if(!ok)fails++;L($"{(ok?"PASS":"FAIL")} as the player sees it, at most {white:0.0}% of a view is white");L($"results {checks} checks, {fails} failures");}
    const int W=960,H=540;
    static IEnumerator<object> Play()
    {
        for(float lim=Time.realtimeSinceStartup+120;!(KistaWorld.Live && DungeonParty.Local<PlayerAttack>());){if(Time.realtimeSinceStartup>lim){L("no world");yield break;}yield return null;}
        ShaderUtil.allowAsyncCompilation=false;   // a shader still being compiled is left out of the picture, and so are its faults
        L($"graphics {SystemInfo.graphicsDeviceType}");
        // The glow that spreads a broken pixel, on whatever this computer's settings say: the pictures are to show what a player would see.
        var glow=new GameObject("Glow").AddComponent<Volume>();glow.isGlobal=true;glow.priority=1000;glow.profile=ScriptableObject.CreateInstance<VolumeProfile>();var bloom=glow.profile.Add<Bloom>(true);bloom.threshold.Override(1.05f);bloom.scatter.Override(.68f);bloom.intensity.Override(.6f);
        L($"atmosphere setting {GameSettings.Atmosphere}, player's post {(Camera.main?Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing:false)}");
        var old=KistaWorld.Live;var root=old.transform.parent;var at=old.transform.position;Object.DestroyImmediate(old.gameObject);
        var w=KistaWorld.Create(root,at,Resources.LoadAll<DestinationDefinition>("World").First(d=>d.id=="cathedral"));var me=DungeonParty.Local<PlayerAttack>();me.GetComponent<Health>().Invulnerable=true;
        foreach(var _ in Wait(1.5f))yield return null;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.DestroyImmediate(m.gameObject);
        me.GetComponent<CharacterController>().enabled=false;foreach(var r in me.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
        if(SessionState.GetBool(K+".Boss",false)){foreach(var _ in Fight(w,me))yield return null;End();yield break;}
        var rooms=Enumerable.Range(0,w.Rooms.Length).Where(i=>CathedralTide.Live.Pools.Any(q=>q.room==i)).ToArray();
        L($"{rooms.Length} of {w.Rooms.Length} rooms have water");
        foreach(float tide in new[]{0f,.5f,1f})
        {
            CathedralTide.Force=tide;foreach(var q in CathedralTide.Live.Pools)q.surface=q.At(tide);
            foreach(int i in rooms)
            {
                var o=w.Rooms[i].position;me.transform.position=o+Vector3.up*.1f;foreach(var _ in Wait(.12f))yield return null;
                int bad=0,blind=0;float top=0;
                for(int k=0;k<4;k++){var way=Quaternion.Euler(0,k*90+20,0)*Vector3.forward;var r=Look($"{tide*10:00}-{i:00}-{w.plan.rooms[i].module.Replace(' ','_')}-{k}",o+Vector3.up*1.6f-way*2,o+way*3+Vector3.up*.6f,k==0);bad+=r.bad;blind+=r.blind;top=Mathf.Max(top,r.top);}
                string rest="";int own=0;
                if(bad+blind>0)
                {
                    // The same views without the water's light on the stone: whose are they?
                    foreach(var q in CathedralTide.Live.Pools)if(q.light)q.light.forceRenderingOff=true;int b2=0,l2=0;
                    for(int k=0;k<4;k++){var way=Quaternion.Euler(0,k*90+20,0)*Vector3.forward;var r=Look("control",o+Vector3.up*1.6f-way*2,o+way*3+Vector3.up*.6f,false);b2+=r.bad;l2+=r.blind;}
                    foreach(var q in CathedralTide.Live.Pools)if(q.light)q.light.forceRenderingOff=false;own=l2;rest=$" (without the water's light {b2} and {l2})";
                }
                checks++;bool ok=bad==0 && blind<=own+3;if(!ok)fails++;L($"{(ok?"PASS":"FAIL")} {w.plan.rooms[i].module} at tide {tide}: {bad} broken pixels, {blind} blinding, brightest {top:0.0}{rest}");
            }
        }
        End();
    }
    static IEnumerable<object> Fight(KistaWorld w,PlayerAttack me)
    {
        for(int n=0;n<12 && w.plan.boss<0 && w.plan.day<4;n++){w.Grow();foreach(var _ in Wait(.7f))yield return null;}
        if(w.plan.boss<0){L("no High Altar");yield break;}foreach(var _ in Wait(1))yield return null;
        var hall=w.Rooms[w.plan.boss];var boss=w.Bishop;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!m.GetComponent<SeaBishop>())Object.DestroyImmediate(m.gameObject);
        var body=me.GetComponent<CharacterController>();var spot=NavMesh.SamplePosition(w.HallDoor(0,-7),out var hit,3,NavMesh.AllAreas)?hit.position:w.HallDoor(0,-7);
        body.enabled=false;me.transform.position=spot+Vector3.up*.05f;body.enabled=true;Physics.SyncTransforms();
        foreach(var part in new[]{SeaBishop.Phase.Chapel,SeaBishop.Phase.Bishop})
        {
            if(part==SeaBishop.Phase.Bishop)for(int n=0;n<40 && boss.Now==SeaBishop.Phase.Chapel;n++){boss.Life.ReceiveHit(new CombatImpact(me.transform,boss.transform.position+Vector3.up*2,"Test","Blunt",400,0,0,null,Vector3.forward,BodyPart.Body,1));foreach(var _ in Wait(.2f))yield return null;}
            for(float until=Time.time+16;boss.Now!=part && Time.time<until;)yield return null;
            int bad=0,views=0,worst=0;var seen=new HashSet<string>();float began=Time.time;
            while(Time.time<began+18 && boss.Now==part)
            {
                foreach(var _ in Wait(.45f))yield return null;if(boss.Brain.Strike!=null)seen.Add(boss.Brain.Strike.id);
                var eye=me.transform.position+Vector3.up*1.5f;var r=Look($"boss-{part}-{views:00}",eye,boss.transform.position+Vector3.up*1.2f,views%8==4);bad+=r.bad;worst=Mathf.Max(worst,r.blind);views++;
            }
            checks++;bool ok=views>10 && bad==0;if(!ok)fails++;L($"{(ok?"PASS":"FAIL")} {hall.name} in the {part} fight: {bad} broken pixels in {views} views, at most {worst} blinding, blows {string.Join(" ",seen)}");
        }
    }
}
