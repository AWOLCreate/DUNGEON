using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class ElbowBendCalibration
{
    [MenuItem("Tools/DUNGEON/Correct Locomotion Elbow Direction %#F9")]
    public static void Run()
    {
        ArmPoseTargets.Run();
    }
    static void RunLegacy()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before correcting clips.");
        var prefab=Resources.Load<GameObject>("DungeonAnimatedCharacter");
        var preview=UnityEngine.Object.Instantiate(prefab);
        preview.hideFlags=HideFlags.HideAndDontSave;
        var animator=preview.GetComponent<Animator>();
        var handler=new HumanPoseHandler(animator.avatar,animator.transform);
        var report=new StringBuilder();
        try
        {
            foreach(string name in new[]{"Idle","Walk","Run"})
            {
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/CharacterValidation/Animations/AN_DUNGEON_"+name+".anim");
                Undo.RecordObject(clip,"Correct elbow direction");
                var curves=new[]{new AnimationCurve(),new AnimationCurve()};
                float before=1,after=1;
                for(int frame=0;frame<=30;frame++)
                {
                    float time=clip.length*frame/30;
                    clip.SampleAnimation(preview,time);
                    var pose=new HumanPose();handler.GetHumanPose(ref pose);
                    for(int side=0;side<2;side++)
                    {
                        string prefix=side==0?"Left":"Right";
                        int index=Array.IndexOf(HumanTrait.MuscleName,prefix+" Arm Twist In-Out");
                        var upper=animator.GetBoneTransform(side==0?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
                        var lower=animator.GetBoneTransform(side==0?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
                        var hand=animator.GetBoneTransform(side==0?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                        float original=pose.muscles[index],best=original,bestScore=-10;
                        before=Mathf.Min(before,Alignment(upper,lower,hand,preview.transform.forward));
                        // Find the upper-arm roll that makes elbow flexion point forward, not sideways.
                        for(int candidate=0;candidate<=80;candidate++)
                        {
                            pose.muscles[index]=-1+candidate*.025f;handler.SetHumanPose(ref pose);
                            float score=Alignment(upper,lower,hand,preview.transform.forward)-.0001f*Mathf.Abs(pose.muscles[index]-original);
                            if(score>bestScore){bestScore=score;best=pose.muscles[index];}
                        }
                        pose.muscles[index]=best;handler.SetHumanPose(ref pose);
                        after=Mathf.Min(after,Alignment(upper,lower,hand,preview.transform.forward));
                        curves[side].AddKey(time,best);
                    }
                }
                for(int side=0;side<2;side++)
                {
                    var curve=curves[side];var end=curve[curve.length-1];end.value=curve[0].value;curve.MoveKey(curve.length-1,end);
                    for(int i=0;i<curve.length;i++)curve.SmoothTangents(i,0);
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),(side==0?"Left":"Right")+" Arm Twist In-Out"),curve);
                }
                EditorUtility.SetDirty(clip);
                report.AppendLine(name+": minimum forward elbow alignment before="+before.ToString("F3")+", after="+after.ToString("F3")+" (1=forward, 0=sideways)");
                float playback=1;
                for(int frame=0;frame<60;frame++)
                {
                    clip.SampleAnimation(preview,clip.length*frame/60);
                    playback=Mathf.Min(playback,Alignment(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm),animator.GetBoneTransform(HumanBodyBones.LeftLowerArm),animator.GetBoneTransform(HumanBodyBones.LeftHand),preview.transform.forward));
                    playback=Mathf.Min(playback,Alignment(animator.GetBoneTransform(HumanBodyBones.RightUpperArm),animator.GetBoneTransform(HumanBodyBones.RightLowerArm),animator.GetBoneTransform(HumanBodyBones.RightHand),preview.transform.forward));
                }
                report.AppendLine("Saved curve playback minimum="+playback.ToString("F3"));
                if(after<.85f)report.AppendLine("REVIEW: avatar bend plane still requires correction.");
            }
            AssetDatabase.SaveAssets();Directory.CreateDirectory("Logs");File.WriteAllText("Logs/ElbowBendCalibration.txt",report.ToString());
            Debug.Log(report.ToString());
        }
        finally{handler.Dispose();UnityEngine.Object.DestroyImmediate(preview);}
    }
    static float Alignment(Transform upper,Transform lower,Transform hand,Vector3 forward)
    {
        var axis=(lower.position-upper.position).normalized;
        var bend=Vector3.ProjectOnPlane(hand.position-lower.position,axis);
        var target=Vector3.ProjectOnPlane(forward,axis);
        if(bend.sqrMagnitude<.000001f||target.sqrMagnitude<.000001f)return 1;
        return Vector3.Dot(bend.normalized,target.normalized);
    }
}
