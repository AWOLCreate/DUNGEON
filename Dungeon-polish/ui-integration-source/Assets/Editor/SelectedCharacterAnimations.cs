using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class SelectedCharacterAnimations
{
    const string Folder="Assets/CharacterValidation/Animations";
    static readonly (string, float)[] Actions = {
        ("Idle",3f),("Walk",1f),("Run",.65f),("Jump",1.1f),("Attack",.8f),("Grab",1.2f),
        ("Pickup",1.1f),("Drop",.8f),("Carve",1.2f),("OpenDoor",1.1f),
        ("CarryIdle",2.4f),("CarryWalk",1.25f),("HitReact",.5f),("Death",1.5f),
        ("Revive",1.5f),("Land",.45f),("TurnLeft",.7f),("TurnRight",.7f),
        ("GuildPurchase",1f),("DepositLoot",1.1f),("CaravanConfirm",.75f),("Rest",3f)
    };
    static bool IsLoop(string action) => new[]{"Idle","Walk","Run","CarryIdle","CarryWalk","Carve","Rest"}.Contains(action);
    static string FingerProperty(string name)
    {
        foreach(var side in new[]{"Left","Right"})
        foreach(var digit in new[]{"Thumb","Index","Middle","Ring","Little"})
        {
            string prefix=side+" "+digit;
            if(name.StartsWith(prefix)) return side+"Hand."+digit+"."+name.Substring(prefix.Length).TrimStart();
        }
        return name;
    }
    public static void Run()
    {
        try { Build(); EditorApplication.Exit(0); }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
    static float Envelope(float t,float start,float peak,float end)
    {
        if(t<start||t>end)return 0;
        return t<peak?Mathf.SmoothStep(0,1,(t-start)/(peak-start)):Mathf.SmoothStep(1,0,(t-peak)/(end-peak));
    }
    static float Offset(string action,string name,float t)
    {
        float wave=Mathf.Sin(t*Mathf.PI*2), side=name.StartsWith("Left")?1:-1;
        float pulse=Envelope(t,0,.45f,1);
        if(action=="CarryIdle"||action=="CarryWalk")
        {
            float locomotion=Offset(action=="CarryWalk"?"Walk":"Idle",name,t)*.65f;
            if(name.EndsWith("Arm Front-Back"))return .28f+wave*.015f;
            if(name.EndsWith("Forearm Stretch"))return -.45f;
            if(name.Contains("Stretched"))return -.35f;
            return locomotion;
        }
        if(action=="Pickup"||action=="DepositLoot"||action=="Drop")
        {
            if(name=="Spine Front-Back")return pulse*(action=="Drop"?.12f:.3f);
            if(name.EndsWith("Lower Leg Stretch"))return -.25f*pulse;
            if(name=="Right Arm Front-Back")return .5f*pulse;
            if(name.StartsWith("Right")&&name.Contains("Stretched"))return -.45f*Envelope(t,.2f,.6f,1);
        }
        if(action=="OpenDoor"||action=="GuildPurchase"||action=="CaravanConfirm")
        {
            if(name=="Right Arm Front-Back")return .55f*pulse;
            if(name=="Right Forearm Stretch")return -.3f*pulse;
            if(name=="Right Hand In-Out")return .15f*pulse;
        }
        if(action=="Carve")
        {
            if(name=="Spine Front-Back")return .2f+wave*.02f;
            if(name=="Right Arm Front-Back")return .3f+wave*.12f;
            if(name=="Right Forearm Stretch")return -.3f-wave*.2f;
            if(name.EndsWith("Lower Leg Stretch"))return -.2f;
        }
        if(action=="HitReact")
        {
            float hit=Envelope(t,0,.18f,1);
            if(name=="Chest Front-Back")return -.25f*hit;
            if(name=="Head Nod Down-Up")return .15f*hit;
            if(name.EndsWith("Arm Front-Back"))return -.15f*hit;
        }
        if(action=="Death"||action=="Revive")
        {
            float collapse=Mathf.SmoothStep(0,1,action=="Death"?t:1-t);
            if(name.EndsWith("Upper Leg Front-Back"))return .5f*collapse;
            if(name.EndsWith("Lower Leg Stretch"))return -.85f*collapse;
            if(name=="Spine Front-Back")return .4f*collapse;
            if(name=="Head Nod Down-Up")return -.35f*collapse;
            if(name.EndsWith("Arm Front-Back"))return .2f*collapse;
        }
        if(action=="Land")
        {
            if(name.EndsWith("Upper Leg Front-Back"))return .2f*pulse;
            if(name.EndsWith("Lower Leg Stretch"))return -.45f*pulse;
            if(name=="Spine Front-Back")return .15f*pulse;
        }
        if(action=="TurnLeft"||action=="TurnRight")
        {
            float direction=action=="TurnLeft"?1:-1;
            if(name=="Spine Twist Left-Right")return direction*.18f*pulse;
            if(name=="Head Turn Left-Right")return direction*.25f*pulse;
            if(name.EndsWith("Upper Leg Front-Back"))return side*direction*.12f*wave;
        }
        if(action=="Rest")
        {
            if(name=="Head Nod Down-Up")return -.1f+wave*.02f;
            if(name=="Chest Front-Back")return .08f+wave*.03f;
        }
        if(action=="Idle")
        {
            if(name=="Chest Front-Back")return wave*.025f;
            if(name=="Spine Left-Right")return wave*.015f;
        }
        if(action=="Walk"||action=="Run")
        {
            float strength=action=="Run"?1.55f:1;
            if(name.EndsWith("Upper Leg Front-Back"))return side*wave*.32f*strength;
            if(name.EndsWith("Lower Leg Stretch"))return -Mathf.Max(0,-side*wave)*.45f*strength;
            if(name.EndsWith("Foot Up-Down"))return side*wave*.12f;
            if(name.EndsWith("Arm Front-Back"))return -side*wave*.2f*strength;
            if(name.EndsWith("Forearm Stretch"))return action=="Run"?-.35f:-.08f;
            if(name=="Spine Twist Left-Right")return wave*.035f;
            if(name=="Chest Front-Back")return action=="Run"?.10f:.02f;
        }
        if(action=="Jump")
        {
            float crouch=Envelope(t,0,.18f,.38f)+Envelope(t,.72f,.85f,1);
            float flight=Envelope(t,.2f,.45f,.85f);
            if(name.EndsWith("Upper Leg Front-Back"))return .35f*crouch+.15f*flight;
            if(name.EndsWith("Lower Leg Stretch"))return -.65f*crouch-.3f*flight;
            if(name.EndsWith("Arm Front-Back"))return .5f*flight-.15f*crouch;
            if(name=="Spine Front-Back")return .12f*crouch;
        }
        if(action=="Attack")
        {
            float wind=Envelope(t,0,.25f,.45f),strike=Envelope(t,.25f,.43f,.9f);
            if(name=="Right Arm Front-Back")return -.3f*wind+.75f*strike;
            if(name=="Right Forearm Stretch")return -.5f*wind+.3f*strike;
            if(name=="Chest Twist Left-Right")return -.15f*wind+.2f*strike;
            if(name.StartsWith("Right")&&name.Contains("Stretched"))return -.55f*Mathf.Max(wind,strike);
        }
        if(action=="Grab")
        {
            float reach=Envelope(t,0,.4f,1),grip=Envelope(t,.3f,.6f,.95f);
            if(name=="Right Arm Front-Back")return .65f*reach;
            if(name=="Right Forearm Stretch")return -.2f*reach;
            if(name.StartsWith("Right")&&name.Contains("Stretched"))return -.7f*grip;
        }
        return 0;
    }
    static void Build()
    {
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CharacterValidation/DUNGEON_SelectedCharacter.prefab");
        var go=UnityEngine.Object.Instantiate(prefab);var animator=go.GetComponent<Animator>();
        var handler=new HumanPoseHandler(animator.avatar,go.transform);var pose=new HumanPose();handler.GetHumanPose(ref pose);handler.Dispose();
        var clips=new Dictionary<string,AnimationClip>();
        foreach(var item in Actions)
        {
            var clip=new AnimationClip{name="AN_DUNGEON_"+item.Item1,frameRate=30};
            for(int muscle=0;muscle<HumanTrait.MuscleCount;muscle++)
            {
                string name=HumanTrait.MuscleName[muscle];var curve=new AnimationCurve();
                int frames=Mathf.CeilToInt(item.Item2*30);
                for(int f=0;f<=frames;f++)
                {
                    float t=(float)f/frames;
                    curve.AddKey(t*item.Item2,Mathf.Clamp(pose.muscles[muscle]+Offset(item.Item1,name,t),-1,1));
                }
                for(int k=0;k<curve.length;k++)curve.SmoothTangents(k,0);
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),FingerProperty(name)),curve);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=IsLoop(item.Item1);
            settings.loopBlend=settings.loopTime;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            string path=Folder+"/"+clip.name+".anim";
            var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(old){EditorUtility.CopySerialized(clip,old);UnityEngine.Object.DestroyImmediate(clip);clip=old;}else AssetDatabase.CreateAsset(clip,path);
            clips[item.Item1]=clip;
        }
        string controllerPath=Folder+"/DUNGEON_Actions.controller";
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(controller)
        {
            foreach(var state in controller.layers[0].stateMachine.states)controller.layers[0].stateMachine.RemoveState(state.state);
            controller.parameters=new AnimatorControllerParameter[0];
        }
        else controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
        var machine=controller.layers[0].stateMachine;
        var locomotion=machine.AddState("Locomotion");machine.defaultState=locomotion;
        var tree=new BlendTree{name="Idle Walk Run",blendParameter="Speed",useAutomaticThresholds=false};
        AssetDatabase.AddObjectToAsset(tree,controller);tree.AddChild(clips["Idle"],0);tree.AddChild(clips["Walk"],1);tree.AddChild(clips["Run"],2);locomotion.motion=tree;
        controller.AddParameter("CancelAction",AnimatorControllerParameterType.Trigger);
        foreach(string action in Actions.Select(a=>a.Item1).Where(a=>a!="Idle"&&a!="Walk"&&a!="Run"))
        {
            controller.AddParameter(action,AnimatorControllerParameterType.Trigger);
            var state=machine.AddState(action);state.motion=clips[action];
            var transition=machine.AddAnyStateTransition(state);transition.hasExitTime=false;transition.duration=.08f;transition.canTransitionToSelf=false;transition.AddCondition(AnimatorConditionMode.If,0,action);
            if(action!="Death")
            {
                var back=state.AddTransition(locomotion);back.duration=.12f;
                if(IsLoop(action)){back.hasExitTime=false;back.AddCondition(AnimatorConditionMode.If,0,"CancelAction");}
                else {back.hasExitTime=true;back.exitTime=1;}
            }
        }
        animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
        PrefabUtility.SaveAsPrefabAsset(go,"Assets/CharacterValidation/DUNGEON_Animated.prefab");
        LocomotionRefinement.Rebuild();
        var report=new List<string>{"In-place prototype clips. Jump/turn/death require controller root movement. No gameplay effects or live-player wiring. Death is a kneeling slump, not a ragdoll. Loop actions exit via CancelAction."};
        foreach(var entry in clips)
        {
            // Exercise the serialized clip with Unity's animation sampler and skinning.
            var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();
            entry.Value.SampleAnimation(go,0);var first=new Mesh();skin.BakeMesh(first);
            float maxDelta=0;
            for(int i=1;i<=8;i++)
            {
                entry.Value.SampleAnimation(go,entry.Value.length*i/8);var baked=new Mesh();skin.BakeMesh(baked);
                var vertices=baked.vertices;var initial=first.vertices;
                for(int v=0;v<vertices.Length;v++)
                {
                    if(float.IsNaN(vertices[v].sqrMagnitude)||float.IsInfinity(vertices[v].sqrMagnitude))throw new Exception(entry.Key+": invalid deformation");
                    maxDelta=Mathf.Max(maxDelta,(vertices[v]-initial[v]).magnitude);
                }
                UnityEngine.Object.DestroyImmediate(baked);
            }
            UnityEngine.Object.DestroyImmediate(first);
            if(maxDelta<.00001f)throw new Exception(entry.Key+": no visible vertex movement");
            report.Add(entry.Key+": "+entry.Value.length+"s, skin displacement="+maxDelta);
        }
        File.WriteAllLines("Art/UniversalBody/ChibiFresh/SelectedCharacter/AnimationTests.txt",report);
        AssetDatabase.SaveAssets();UnityEngine.Object.DestroyImmediate(go);
        Debug.Log("ANIMATION_TESTS_PASS\n"+string.Join("\n",report));
    }
}
