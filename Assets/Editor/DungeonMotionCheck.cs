using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using StarterAssets;
using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class DungeonMotionCheck
{
    const string Key="DungeonMotionCheck.active";
    const string Out="Logs/Gait/";
    static readonly string[] steps={"Idle","Walk","Jog","Run","Back","StrafeLeft","StrafeRight","Turn","Attack","FirstPerson","Jump","Stop","Death","Revive"};
    static int frame=-1,stage,pass;
    static float time;
    static bool attack,jump,entered;
    static readonly StringBuilder trace=new StringBuilder("pass,step,t,speed,yaw,ground,phase,hipY,kneeX,kneeY,kneeZ,ankleX,ankleY,ankleZ,toeX,toeY,toeZ,elbowX,elbowY,elbowZ,wristX,wristY,wristZ,soleY,third,attack,ragdoll,cameraDistance\n");
    static Mesh baked;
    static int kneeSamples, inverted;
    static float minimum=float.PositiveInfinity;
    static DungeonMotionCheck(){ EditorApplication.update+=Tick; }

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use a separate batch project");
        Directory.CreateDirectory(Out);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position=Vector3.down*.5f;
        floor.transform.localScale=new Vector3(250,1,250);
        floor.GetComponent<Renderer>().sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.28f,.23f,.2f)};
        var light=new GameObject("Sun").AddComponent<Light>();
        light.type=LightType.Directional;
        light.intensity=1.5f;
        light.shadows=LightShadows.Soft;
        light.transform.rotation=Quaternion.Euler(45,33,0);
        var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayerHumanoid.prefab"));
        player.name="Motion Player";
        player.transform.position=Vector3.up*.15f;
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Capture(Camera source,string name,Vector3 center,float angle)
    {
        var view=source;
        if(angle!=999)
        {
            view=new GameObject("Observation").AddComponent<Camera>();
            view.enabled=false;
            view.orthographic=true;
            view.orthographicSize=1.05f;
            view.transform.rotation=Quaternion.Euler(3,angle,0);
            view.transform.position=center-view.transform.forward*4;
        }
        var last=RenderTexture.active;
        var old=view.targetTexture;
        var target=RenderTexture.GetTemporary(432,480,24);
        var tex=new Texture2D(432,480,TextureFormat.RGB24,false);
        try
        {
            view.targetTexture=target;
            view.Render();
            RenderTexture.active=target;
            tex.ReadPixels(new Rect(0,0,432,480),0,0);
            tex.Apply();
            File.WriteAllBytes(Out+name+".png",tex.EncodeToPNG());
        }
        finally
        {
            view.targetTexture=old;
            RenderTexture.active=last;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(tex);
            if(view!=source)Object.Destroy(view.gameObject);
        }
    }
    static void End(int status)
    {
        File.WriteAllText(Out+"trace.csv",trace.ToString());
        File.WriteAllText(Out+"knees.txt",$"Live knee samples: {kneeSamples}; inverted: {inverted}; minimum anterior projection: {minimum*1000:F3} mm.");
        if(inverted>0 || kneeSamples==0)status=1;
        SessionState.SetBool(Key,false);
        EditorApplication.Exit(status);
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||frame==Time.frameCount)return;
        try
        {
            frame=Time.frameCount;
            var p=GameObject.Find("Motion Player");
            if(!p || Time.time<.3f)return;
            Time.captureFramerate=30;
            var live=p.GetComponent<LiveCharacterAnimation>();
            var ctrl=p.GetComponent<CharacterController>();
            var view=p.GetComponent<ThirdPersonAnimationTest>();
            var input=p.GetComponent<StarterAssetsInputs>();
            var inv=p.GetComponent<Inventory>();
            var health=p.GetComponent<Health>();
            var playerAttack=p.GetComponent<PlayerAttack>();
            var cam=playerAttack.playerCamera;
            var a=p.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual").GetComponent<Animator>();
            var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();
            var step=steps[stage];
            if(!entered)
            {
                entered=true;
                time=0;
                view.SetThirdPerson(step!="FirstPerson");
                inv.currentWeight=inv.MaxWeight*(step=="Walk"?.85f:step=="Back"?.55f:0);
                if(step=="Death")health.TakeDamage(health.maxHealth+1);
                if(step=="Revive")health.RestoreFullHealth();
                Debug.Log("GAIT "+pass+" "+step);
            }
            float prev=time;
            time+=Time.deltaTime;
            input.MoveInput(step switch {
                "Walk" or "Jog" or "Run" or "Attack" or "FirstPerson" or "Jump"=>Vector2.up,
                "Back"=>Vector2.down,"StrafeLeft"=>Vector2.left,"StrafeRight"=>Vector2.right,
                "Turn"=>time<.35f?Vector2.left:time<.7f?Vector2.right:Vector2.up,
                _=>Vector2.zero});
            input.LookInput(step=="Turn"?new Vector2(55,0):Vector2.zero);
            input.SprintInput(step=="Run");
            if(step=="Attack" && !attack && time>.2f){attack=true;playerAttack.SendMessage("Attack");}
            if(step=="Jump" && !jump && time>.22f){jump=true;input.JumpInput(true);}
            if(!baked)baked=new Mesh();
            float sole=float.NaN;
            if(frame%3==0)
            {
                skin.BakeMesh(baked);
                var rot=skin.transform.rotation;
                float min=float.PositiveInfinity;
                foreach(var v in baked.vertices)min=Mathf.Min(min,(rot*v).y);
                sole=skin.transform.position.y+min;
                if(step=="Death" && time>1.25f)
                {
                    var verts=baked.vertices;
                    int id=Array.FindIndex(verts,v=>(rot*v).y<=min+.00001f);
                    Debug.Log($"GAIT lowest: {skin.bones[skin.sharedMesh.boneWeights[id].boneIndex0].name} {sole:F4}");
                }
            }
            Vector3 At(HumanBodyBones id)=>a.GetBoneTransform(id).position;
            void CheckKnee(HumanBodyBones hip,HumanBodyBones knee,HumanBodyBones foot)
            {
                // Free locomotion turns the model independently of the camera rig.
                var front=Vector3.ProjectOnPlane(a.transform.forward,At(foot)-At(hip)).normalized;
                float d=Vector3.Dot(At(knee)-At(hip),front);
                kneeSamples++;
                minimum=Mathf.Min(minimum,d);
                if(d<0)inverted++;
            }
            if(!live.IsRagdoll && step!="Revive")
            {
                CheckKnee(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot);
                CheckKnee(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot);
            }
            var speed=ctrl.enabled?ctrl.velocity:Vector3.zero;
            trace.Append(pass+","+step);
            void F(float n){trace.Append(',').Append(n.ToString("F5",CultureInfo.InvariantCulture));}
            F(time);F(new Vector2(speed.x,speed.z).magnitude);F(p.transform.eulerAngles.y);F(ctrl.isGrounded?1:0);F(live.GaitPhase);F(At(HumanBodyBones.Hips).y);
            foreach(var id in new[]{HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.LeftToes,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand})
            {
                var v=At(id);
                F(v.x);F(v.y);F(v.z);
            }
            F(sole);F(view.IsThirdPerson?1:0);F(p.GetComponent<CombatController>()?.Attack!=null?1:0);
            F(live.IsRagdoll?1:0);F(Vector3.Distance(cam.transform.position,p.transform.position));
            trace.AppendLine();
            if(pass==0 && prev<.64f && time>=.64f)
            {
                var center=p.transform.position+Vector3.up*.79f;
                Capture(cam,step+"Game",center,999);
                foreach(int angle in new[]{0,90,-90,180,138})
                    Capture(cam,step+angle,center,angle+p.transform.eulerAngles.y);
            }
            if(time< (step=="Idle"?3.1f:step=="Jump"?1.75f:1.45f))return;
            stage++;entered=false;
            if(stage==steps.Length || (pass>0 && stage==12))
            {
                if(++pass==3){End(0);return;}
                Time.timeScale=pass==1?.5f:.25f;
                stage=0;attack=jump=false;
            }
        }
        catch(Exception e){ Debug.LogException(e);End(1); }
    }
}
