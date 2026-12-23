using System;using System.Collections;using System.Collections.Generic;using System.Linq;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.AI;using Object=UnityEngine.Object;
// What a room of creatures costs: none, four, eight, awake and hunting, at 1920x1080 in a lit room of Kista. Needs nothing the remade ones brought, so that
// a copy with the old bodies can run the same.   -executeMethod BestiaryPerf.Run     prints "BEASTCOST ..."
[InitializeOnLoad]
public static class BestiaryPerf
{
    const string Key="Bestiary.Cost";static IEnumerator job;static int frame=-1;
    static BestiaryPerf(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run(){SessionState.SetBool(Key,true);SessionState.SetInt("Kista.Seed",7);SessionState.SetInt("Kista.Force",-1);SessionState.SetString("Dungeon.Modifiers.Force","none");EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();}
    static void Tick()
    {
        if(!EditorApplication.isPlaying || frame==Time.frameCount)return;frame=Time.frameCount;
        try{job??=Go();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);Debug.Log("BEASTCOST done");EditorApplication.Exit(0);
    }
    static string Mid(List<double> v){v.Sort();return v.Count==0?"-":$"{v[v.Count/2]:0.00} ms (95th {v[(int)(v.Count*.95)]:0.00})";}
    static IEnumerator Go()
    {
        for(float limit=Time.realtimeSinceStartup+120;!(KistaWorld.Live && DungeonParty.Local<PlayerAttack>());){if(Time.realtimeSinceStartup>limit)throw new TimeoutException();yield return null;}
        for(float t=Time.realtimeSinceStartup+2;Time.realtimeSinceStartup<t;)yield return null;
        var me=DungeonParty.Local<PlayerAttack>();var life=me.GetComponent<Health>();NightProwlers.Enabled=false;
        foreach(var h in Object.FindObjectsByType<HuntSpawner>(FindObjectsInactive.Include,FindObjectsSortMode.None))h.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.DestroyImmediate(m.gameObject);
        if(TrapDirector.Live)foreach(var t in TrapDirector.Live.Placed.ToArray())if(t)t.gameObject.SetActive(false);
        var spot=new Vector3(4.02f,260.08f,430.54f);if(NavMesh.SamplePosition(spot,out var g,3,NavMesh.AllAreas))spot=g.position;
        var main=Camera.main;var eye=new GameObject("eye").AddComponent<Camera>();eye.CopyFrom(main);eye.tag="MainCamera";eye.fieldOfView=70;main.enabled=false;
        var a=UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(main);var b=UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(eye);b.renderPostProcessing=a.renderPostProcessing;b.antialiasing=a.antialiasing;
        float far=0;var face=Quaternion.identity;for(int k=0;k<16;k++){var d=Quaternion.Euler(0,k*22.5f,0);float n=Physics.Raycast(spot+Vector3.up*1.5f,d*Vector3.forward,out var hit,30,~0,QueryTriggerInteraction.Ignore)?hit.distance:30;if(n>far){far=n;face=d;}}
        var body=me.GetComponent<CharacterController>();body.enabled=false;me.transform.SetPositionAndRotation(spot+Vector3.up*.05f,face);body.enabled=true;
        var sheet=new RenderTexture(1920,1080,24);eye.targetTexture=sheet;eye.enabled=false;var one=new Texture2D(1,1,TextureFormat.RGB24,false);eye.enabled=true;
        string[] who={"Hunt/Scavenger","Hunt/Hound","Hunt/Skeleton","Hunt/Knight","Hunt/Brute","Hunt/Spider","Hunt/Bat","World/Hollowdeep/Creatures/Crystalback"};
        var here=new List<MonsterBrain>();
        foreach(int n in new[]{0,4,8})
        {
            while(here.Count<n)
            {
                int i=here.Count;var d=Resources.Load<MonsterDefinition>(who[i]);var at=spot+face*Quaternion.Euler(0,(i%4-1.5f)*22,0)*Vector3.forward*(i<4?3.2f:5.4f);if(NavMesh.SamplePosition(at,out var h,2,NavMesh.AllAreas))at=h.position;
                here.Add(Object.Instantiate(d.prefab,at,Quaternion.LookRotation(-(face*Vector3.forward))).GetComponent<MonsterBrain>());
            }
            foreach(string what in n>0?new[]{"all","no sway","no fire"}:new[]{"all"})
            {
                foreach(var m in here)foreach(var c in m.GetComponentsInChildren<MonoBehaviour>(true)){if(c.GetType().Name=="BeastSway")c.enabled=what!="no sway";if(c.GetType().Name=="BeastFire")c.enabled=what!="no fire";}
                var draw=new List<double>();var whole=new List<double>();double last=0;int seen=0;var w=System.Diagnostics.Stopwatch.StartNew();
                double end=w.Elapsed.TotalSeconds+6;int f=0;
                while(w.Elapsed.TotalSeconds<end)
                {
                    life.ConfigureState(100000,100000,false);me.transform.rotation=face;eye.transform.SetPositionAndRotation(spot+Vector3.up*1.7f-face*Vector3.forward*1.5f,face*Quaternion.Euler(8,0,0));
                    double t=w.Elapsed.TotalMilliseconds;eye.Render();RenderTexture.active=sheet;one.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=null;double now=w.Elapsed.TotalMilliseconds;
                    if(++f>40){draw.Add(now-t);if(last>0)whole.Add(now-last);seen=here.Count(m=>m.GetComponentsInChildren<Renderer>().Any(r=>r.isVisible));}last=now;yield return null;
                }
                long tris=here.Sum(m=>m.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled && r.isVisible && r.sharedMesh).Sum(r=>Enumerable.Range(0,r.sharedMesh.subMeshCount).Sum(k=>(long)r.sharedMesh.GetIndexCount(k)/3)));
                Debug.Log($"BEASTCOST {n} creatures, {what}: drawing {Mid(draw)}, whole frame {Mid(whole)}, {whole.Count} frames, {seen} seen, {tris} triangles in the copies drawn");
            }
        }
        System.IO.Directory.CreateDirectory("Logs/Bestiary");RenderTexture.active=sheet;var pic=new Texture2D(1920,1080,TextureFormat.RGB24,false);pic.ReadPixels(new Rect(0,0,1920,1080),0,0);RenderTexture.active=null;System.IO.File.WriteAllBytes("Logs/Bestiary/room.png",pic.EncodeToPNG());
    }
}
