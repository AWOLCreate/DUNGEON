using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class LiveCharacterPlayTest
{
    const string Key="DungeonLivePlayTest";
    static double started;
    static int stage;
    static LiveCharacterPlayTest(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position=new Vector3(0,-.5f,0);floor.transform.localScale=new Vector3(30,1,30);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerHumanoid.prefab");
        var player=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.name="LiveGameplayTestPlayer";player.transform.position=Vector3.up*.1f;
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try
        {
            if(started==0){started=EditorApplication.timeSinceStartup;return;}
            if(EditorApplication.timeSinceStartup-started<2)return;
            var player=GameObject.Find("LiveGameplayTestPlayer");
            var live=player.GetComponent<LiveCharacterAnimation>();
            var health=player.GetComponent<Health>();
            var attack=player.GetComponent<PlayerAttack>();
            var cc=player.GetComponent<CharacterController>();
            if(stage==0)
            {
                Check(live && live.BodyCount==14,"Real player bootstraps animated ragdoll");
                var animator=player.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").GetComponent<Animator>();
                animator.SetFloat("Speed",1);
                animator.Play("Locomotion",0,0);animator.Update(.05f);
                var leg=animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                var before=leg.localRotation;
                animator.Update(.25f);
                Check(Quaternion.Angle(before,leg.localRotation)>.1f,"Walk animation actually moves leg bones");
                animator.SetFloat("Speed",0);animator.Play("Locomotion",0,0);animator.Update(0);
                live.AlignFeet();
                var skin=animator.GetComponentInChildren<SkinnedMeshRenderer>();
                var mesh=new Mesh();skin.BakeMesh(mesh);
                float sole=mesh.vertices.Min(v=>(skin.transform.position+skin.transform.rotation*v).y);
                UnityEngine.Object.Destroy(mesh);
                float bottom=player.transform.TransformPoint(cc.center-Vector3.up*cc.height*.5f).y;
                Check(Mathf.Abs(sole-bottom+cc.skinWidth-.002f)<.01f,"Animated soles match contact surface");
                player.GetComponent<ThirdPersonAnimationTest>().SetThirdPerson(true);
                live.PlayAction("Attack");
            }
            if(stage==1)
            {
                Check(player.GetComponent<ThirdPersonAnimationTest>().IsThirdPerson,"Third-person mode enabled");
                foreach(var component in attack.playerCamera.GetComponents<Behaviour>())
                    if(component.GetType().Name=="CinemachineBrain")Check(!component.enabled,"Cinemachine yields camera to third-person test");
                Check(player.GetComponentsInChildren<SkinnedMeshRenderer>().All(s=>s.enabled && !s.forceRenderingOff),"Character renderers enabled in third person");
                Check(Vector3.Distance(attack.playerCamera.transform.position,player.transform.position)>1.5f,"Test camera pulled outside character");
                health.TakeDamage(health.maxHealth+1);
                Check(live.IsRagdoll,"Lethal gameplay damage activates ragdoll");
            }
            if(stage==2)
            {
                Check(!attack.enabled && !cc.enabled,"Death handler disables input and movement");
                Check(player.GetComponentsInChildren<Rigidbody>().All(b=>b.position.y>-.5f),"Live ragdoll rests above ground");
                health.RestoreFullHealth();
            }
            if(stage==3)
            {
                Check(!live.IsRagdoll && attack.enabled && cc.enabled,"Camp-style full revival restores gameplay");
                File.WriteAllText("Logs/LiveCharacterPlayTest.txt","PASS: real PlayerHumanoid prefab, runtime initialization, lethal Health damage, physics fall, disabled controls, full-health revival, restored controls.\n");
                SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
            }
            stage++;started=EditorApplication.timeSinceStartup;
        }
        catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);Debug.Log("PASS: "+message);}
}
