using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LiveCharacterValidation
{
    public static void Run()
    {
        var originalSimulationMode=Physics.simulationMode;
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position=new Vector3(0,-.25f,0);
            floor.transform.localScale=new Vector3(20,.5f,20);
            var player=new GameObject("Ragdoll test player");
            var controller=player.AddComponent<CharacterController>();
            controller.height=1.8f;controller.center=Vector3.up*.9f;
            var health=player.AddComponent<Health>();
            health.ConfigureState(100,100,false);
            LiveCharacterAnimation.Install(player);
            var live=player.GetComponent<LiveCharacterAnimation>();
            Require(live!=null,"Runtime character installed");
            var animator=player.GetComponentInChildren<Animator>();
            animator.Rebind();animator.Update(0);
            live.Initialize();
            Require(live.BodyCount==14,"14 physical body segments");
            var bodies=player.GetComponentsInChildren<Rigidbody>();
            Require(bodies.All(b=>b.isKinematic),"Animation owns living body");
            var rootPosition=player.transform.position;
            var rootRotation=player.transform.rotation;
            player.SendMessage("Die",SendMessageOptions.DontRequireReceiver);
            Require(live.IsRagdoll && !animator.enabled && !controller.enabled,"Death switches control to physics");
            Require(bodies.All(b=>!b.isKinematic),"All ragdoll bodies dynamic");
            Physics.simulationMode=SimulationMode.Script;
            Physics.SyncTransforms();
            for(int i=0;i<180;i++)Physics.Simulate(1f/60);
            Require(bodies.All(b=>float.IsFinite(b.position.x)&&float.IsFinite(b.position.y)&&float.IsFinite(b.position.z)),"Physics remains finite after three seconds");
            Require(bodies.All(b=>b.position.y>-.5f && b.position.magnitude<10),"Body remains above floor and bounded");
            Require(player.transform.position==rootPosition && player.transform.rotation==rootRotation,"Player and camera root stay unchanged");
            health.RestoreFullHealth();
            Require(!live.IsRagdoll && animator.enabled && controller.enabled,"Health revival restores animation and controller");
            Require(bodies.All(b=>b.isKinematic),"Revived body is kinematic");
            Require(player.GetComponentsInChildren<CapsuleCollider>().All(c=>!c.enabled),"Ragdoll collision disabled after revival");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/LiveCharacterValidation.txt","PASS: runtime install, 14 bodies, death physics, 180 simulation steps, floor containment, stable root, health revival, collider cleanup.\n");
            Physics.simulationMode=originalSimulationMode;
            EditorApplication.Exit(0);
        }
        catch(Exception e){Physics.simulationMode=originalSimulationMode;Debug.LogException(e);EditorApplication.Exit(1);}
    }
    static void Require(bool condition,string label)
    {
        if(!condition)throw new Exception("FAIL: "+label);
        Debug.Log("PASS: "+label);
    }
}
