using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using StarterAssets;

[InitializeOnLoad]
public static class ThirdPersonLocomotionCheck
{
    const string Key="DungeonThirdPersonLocomotionCheck";
    static double start;
    static int lastStage=-1;
    static Vector3 origin;
    static readonly HumanBodyBones[] joints={HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg};
    static Quaternion[] initial;
    static float[] ranges;
    static StringBuilder report;
    static bool captured;
    static ThirdPersonLocomotionCheck(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/DUNGEON/Test Walk and Run in Third Person %#F8")]
    public static void Run()
    {
        start=0;lastStage=-1;report=new StringBuilder();
        SessionState.SetBool(Key,true);
        if(!EditorApplication.isPlaying)EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isPaused)return;
        var live=UnityEngine.Object.FindFirstObjectByType<LiveCharacterAnimation>();
        if(!live)return;
        var input=live.GetComponent<StarterAssetsInputs>();
        var controller=live.GetComponent<CharacterController>();
        var visual=live.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        if(!input||!visual)return;
        var animator=visual.GetComponent<Animator>();
        if(start==0)
        {
            start=EditorApplication.timeSinceStartup;report=new StringBuilder();lastStage=-1;
            live.transform.Rotate(0,90,0);
        }
        float elapsed=(float)(EditorApplication.timeSinceStartup-start);
        if(elapsed<1)return;
        int stage=elapsed<5?0:elapsed<9?1:2;
        if(stage!=lastStage)
        {
            if(lastStage>=0)
            {
                float distance=Vector3.Distance(origin,live.transform.position);
                bool passed=distance>.5f;
                report.AppendLine((lastStage==0?"WALK":"RUN")+" travelled="+distance.ToString("F2")+"m blend="+animator.GetFloat("Speed").ToString("F2"));
                for(int i=0;i<joints.Length;i++){report.AppendLine(joints[i]+" excursion="+ranges[i].ToString("F1")+"deg");passed &= ranges[i]>3;}
                report.AppendLine(passed?"PASS":"FAIL: insufficient movement or limb excursion");
            }
            if(stage==2)
            {
                input.MoveInput(Vector2.zero);input.SprintInput(false);
                Directory.CreateDirectory("Logs");File.WriteAllText("Logs/ThirdPersonLocomotionCheck.txt",report.ToString());
                Debug.Log(report.ToString());SessionState.SetBool(Key,false);return;
            }
            origin=live.transform.position;initial=new Quaternion[joints.Length];ranges=new float[joints.Length];
            for(int i=0;i<joints.Length;i++)initial[i]=animator.GetBoneTransform(joints[i]).localRotation;
            lastStage=stage;captured=false;
            live.GetComponent<ThirdPersonAnimationTest>().SetThirdPerson(true);
        }
        input.MoveInput(Vector2.up);input.SprintInput(stage==1);input.LookInput(Vector2.zero);
        live.GetComponent<ThirdPersonAnimationTest>().SetThirdPerson(true);
        for(int i=0;i<joints.Length;i++)ranges[i]=Mathf.Max(ranges[i],Quaternion.Angle(initial[i],animator.GetBoneTransform(joints[i]).localRotation));
        if(!captured && elapsed>(stage==0?3:7))
        {
            Directory.CreateDirectory("Logs");ScreenCapture.CaptureScreenshot("Logs/ThirdPerson"+(stage==0?"Walk":"Run")+".png");captured=true;
        }
    }
}
