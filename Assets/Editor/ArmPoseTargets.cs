using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class ArmPoseTargets
{
    static readonly string[] Channels={" Arm Down-Up"," Arm Front-Back"," Arm Twist In-Out"," Forearm Stretch"};
    public static void Run()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
        var preview=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("DungeonAnimatedCharacter"));
        preview.hideFlags=HideFlags.HideAndDontSave;
        var animator=preview.GetComponent<Animator>();
        var handler=new HumanPoseHandler(animator.avatar,animator.transform);
        var report=new StringBuilder();
        try
        {
            foreach(string name in new[]{"Idle","Walk","Run"})
            {
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/CharacterValidation/Animations/AN_DUNGEON_"+name+".anim");
                Undo.RecordObject(clip,"Correct full arm pose");
                var curves=new AnimationCurve[2,4];var previous=new float[2,4];
                for(int s=0;s<2;s++)for(int c=0;c<4;c++)curves[s,c]=new AnimationCurve();
                float worst=0;
                for(int frame=0;frame<=40;frame++)
                {
                    float phase=frame/40f,time=clip.length*phase;
                    clip.SampleAnimation(preview,time);
                    var pose=new HumanPose();handler.GetHumanPose(ref pose);
                    for(int side=0;side<2;side++)
                    {
                        string prefix=side==0?"Left":"Right";var indices=new int[4];
                        for(int c=0;c<4;c++)
                        {
                            indices[c]=Array.IndexOf(HumanTrait.MuscleName,prefix+Channels[c]);
                            if(frame>0)pose.muscles[indices[c]]=previous[side,c];
                        }
                        var upper=animator.GetBoneTransform(side==0?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
                        var lower=animator.GetBoneTransform(side==0?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
                        var hand=animator.GetBoneTransform(side==0?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                        float swing=name=="Idle"?0:-Mathf.Cos((phase+(side==0?0:.5f))*Mathf.PI*2)*(name=="Run"?.55f:.32f);
                        var outward=preview.transform.right*(side==0?-1:1);
                        var upperTarget=(-preview.transform.up+outward*.20f+preview.transform.forward*swing).normalized;
                        var lowerTarget=(-preview.transform.up+outward*.08f+preview.transform.forward*(swing+(name=="Run"?1.15f:name=="Walk"?.38f:.18f))).normalized;
                        handler.SetHumanPose(ref pose);
                        // Fit the whole arm rather than twisting only the elbow plane.
                        for(float step=.4f;step>=.006f;step*=.5f)
                        for(int sweep=0;sweep<5;sweep++)
                        for(int c=0;c<4;c++)
                        {
                            int index=indices[c];float center=pose.muscles[index],best=center;
                            float error=Error(upper,lower,hand,upperTarget,lowerTarget);
                            foreach(float direction in new[]{-1f,1f})
                            {
                                pose.muscles[index]=Mathf.Clamp(center+direction*step,-1,1);handler.SetHumanPose(ref pose);
                                float candidate=Error(upper,lower,hand,upperTarget,lowerTarget);
                                if(candidate<error){error=candidate;best=pose.muscles[index];}
                            }
                            pose.muscles[index]=best;handler.SetHumanPose(ref pose);
                        }
                        worst=Mathf.Max(worst,Error(upper,lower,hand,upperTarget,lowerTarget));
                        for(int c=0;c<4;c++){previous[side,c]=pose.muscles[indices[c]];curves[side,c].AddKey(time,previous[side,c]);}
                    }
                }
                for(int side=0;side<2;side++)for(int c=0;c<4;c++)
                {
                    var curve=curves[side,c];var end=curve[curve.length-1];end.value=curve[0].value;curve.MoveKey(curve.length-1,end);
                    for(int i=0;i<curve.length;i++)curve.SmoothTangents(i,0);
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Animator),(side==0?"Left":"Right")+Channels[c]),curve);
                }
                EditorUtility.SetDirty(clip);report.AppendLine(name+": combined direction error="+worst.ToString("F5")+" (0=target)");
            }
            AssetDatabase.SaveAssets();Directory.CreateDirectory("Logs");File.WriteAllText("Logs/ArmPoseTargets.txt",report.ToString());Debug.Log(report.ToString());
        }
        finally{handler.Dispose();UnityEngine.Object.DestroyImmediate(preview);}
    }
    static float Error(Transform upper,Transform lower,Transform hand,Vector3 upperTarget,Vector3 lowerTarget)
    {
        return ((lower.position-upper.position).normalized-upperTarget).sqrMagnitude*2+((hand.position-lower.position).normalized-lowerTarget).sqrMagnitude;
    }
}
