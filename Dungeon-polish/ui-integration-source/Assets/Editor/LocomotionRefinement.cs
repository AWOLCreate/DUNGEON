using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class LocomotionRefinement
{
    const string Folder="Assets/CharacterValidation/Animations/";
    [MenuItem("Tools/DUNGEON/Rebuild Walk and Run")]
    public static void Rebuild()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before rebuilding clips.");
        var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"AN_DUNGEON_Idle.anim");
        if(!idle)throw new InvalidOperationException("Idle reference is missing.");
        var report=new StringBuilder();
        foreach(var name in new[]{"Walk","Run"})
        {
            bool run=name=="Run";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"AN_DUNGEON_"+name+".anim");
            if(!clip)throw new InvalidOperationException(name+" clip missing");
            Undo.RecordObject(clip,"Refine "+name);
            clip.ClearCurves();clip.frameRate=60;
            float duration=run?.62f:.9f;
            foreach(var binding in AnimationUtility.GetCurveBindings(idle))
            {
                float rest=AnimationUtility.GetEditorCurve(idle,binding).Evaluate(0);
                var curve=new AnimationCurve();
                for(int i=0;i<=60;i++)
                {
                    float phase=(float)i/60;
                    float p=phase+(binding.propertyName.StartsWith("Right")?.5f:0);
                    float stride=Mathf.Cos(2*Mathf.PI*p);
                    float swing=Mathf.Max(0,-Mathf.Sin(2*Mathf.PI*p));
                    float value=rest;
                    string muscle=binding.propertyName;
                    if(muscle.EndsWith("Upper Leg Front-Back"))value=rest+stride*(run?.38f:.25f);
                    else if(muscle.EndsWith("Lower Leg Stretch"))value=.96f-(run?1.2f:.65f)*swing*swing;
                    else if(muscle.EndsWith("Foot Up-Down"))value=rest-stride*.10f+swing*.12f;
                    else if(muscle.EndsWith("Arm Front-Back"))value=rest-stride*(run?.32f:.22f);
                    else if(muscle.EndsWith("Arm Down-Up"))value=rest-.45f;
                    else if(muscle.EndsWith("Forearm Stretch"))value=(run?.05f:.55f)-swing*(run?.16f:.12f);
                    else if(muscle=="Spine Twist Left-Right")value=rest+Mathf.Cos(phase*2*Mathf.PI)*.045f;
                    else if(muscle=="Chest Twist Left-Right")value=rest-Mathf.Cos(phase*2*Mathf.PI)*.035f;
                    else if(muscle=="Chest Front-Back")value=rest+(run?.08f:.015f);
                    curve.AddKey(phase*duration,Mathf.Clamp(value,-1,1));
                }
                for(int i=0;i<curve.length;i++)curve.SmoothTangents(i,0);
                var first=curve[0];var last=curve[curve.length-1];
                float slope=(curve[1].value-curve[curve.length-2].value)/(2*duration/60);
                first.inTangent=first.outTangent=slope;last.inTangent=last.outTangent=slope;
                curve.MoveKey(0,first);curve.MoveKey(curve.length-1,last);
                AnimationUtility.SetEditorCurve(clip,binding,curve);
                if(Mathf.Abs(first.value-last.value)>.0001f)throw new Exception("Loop seam: "+name+" "+binding.propertyName);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=true;settings.loopBlend=true;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            EditorUtility.SetDirty(clip);report.AppendLine(name+": loop values and tangents matched, duration "+duration);
        }
        AssetDatabase.SaveAssets();Directory.CreateDirectory("Logs");File.WriteAllText("Logs/LocomotionClipChecks.txt",report.ToString());
        Debug.Log(report.ToString());
        ElbowBendCalibration.Run();
    }
}
