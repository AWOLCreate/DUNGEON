using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// Build queue item 7: every remade weapon seen in hand. In the combat lab, wields each item, photographs the first-person
// view at rest and through a light swing, plus a turntable from outside, and checks that no part of the model comes
// nearer the eye than the camera's near plane (a weapon inside the near plane is cut open on screen).
//   sp.ps1 ... -Method WeaponLookCheck.Run -Extra '-items','Armory/ArmoryIronSword,Loadout/Dagger' [-shots <abs folder>]
[InitializeOnLoad]
public static class WeaponLookCheck
{
    const string Key="WeaponLookCheck.mode";
    static int count,errors,frames;
    static readonly Queue<(string label,Func<bool> step,int limit)> steps=new();
    static CombatController c;static Inventory bag;static Transform me;
    static string outDir;static readonly HashSet<ItemDefinition> added=new();
    static WeaponLookCheck(){EditorApplication.update+=Tick;}
    static string Arg(string name){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0&&i+1<a.Length?a[i+1]:null;}
    public static void Run()
    {
        SessionState.SetString("WeaponLookCheck.items",Arg("-items")??"");
        SessionState.SetString("WeaponLookCheck.shots",Arg("-shots")??Path.GetFullPath("Logs/WeaponLook"));
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetString(Key,"run");
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"WL PASS ":"WL FAIL ")+label);}
    static void Note(string s)=>Debug.Log("WL note "+s);
    static void Tick()
    {
        var mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling)return;
        if(mode=="run")
        {
            var p=Object.FindAnyObjectByType<PlayerAttack>();
            if(!p){if(TrialWait.Overdue("WeaponLookCheck.load",90f)){Ok(false,"no player");Finish(1);}return;}
            c=p.GetComponent<CombatController>();bag=p.GetComponent<Inventory>();me=p.transform;
            Time.captureFramerate=30;frames=0;
            outDir=SessionState.GetString("WeaponLookCheck.shots","");Directory.CreateDirectory(outDir);
            SessionState.SetString(Key,"run!");
            try{Plan();}catch(Exception e){Ok(false,"setup "+e);Finish(1);return;}
        }
        if(steps.Count==0){Debug.Log($"WL results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}
        var s=steps.Peek();
        bool done;
        try{done=s.step();}catch(Exception e){Ok(false,s.label+" threw "+e);done=true;}
        if(done || ++frames>s.limit){if(!done)Ok(false,s.label+" timed out");steps.Dequeue();frames=0;}
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");EditorApplication.Exit(code);}

    const int W=640,H=360;
    static Texture2D Grab(Camera cam,int w,int h)
    {
        var rt=RenderTexture.GetTemporary(w,h,24);var last=RenderTexture.active;var was=cam.targetTexture;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var t=new Texture2D(w,h,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,w,h),0,0);t.Apply();return t;}
        finally{cam.targetTexture=was;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);}
    }
    static void Plan()
    {
        steps.Enqueue(("settle",()=>frames>20,25));
        foreach(var path in SessionState.GetString("WeaponLookCheck.items","").Split(',').Where(x=>x.Length>0))
        {
            var d0=Resources.Load<ItemDefinition>(path);
            if(!d0){Ok(false,"no item "+path);continue;}
            // the lab character has base attributes: a copy without the strength and dexterity asks (as EquipFiveCheck does)
            var d=Object.Instantiate(d0);d.name=d0.name;d.needStrength=0;d.needDexterity=0;bool off=d.slot==GearSlot.OffHand;Transform Held()=>off?c.Contact.OffModel:c.Contact.Model;
            var shots=new List<Texture2D>();float nearest=float.MaxValue;string nearAt="";
            steps.Enqueue(("wield "+d.name,()=>{
                if(off?bag.Gear(GearSlot.OffHand)?.definition==d:c.Weapon==d)return c.CanInteract && frames>15;
                if(frames==1){for(int k=bag.items.Count-1;k>=0;k--)if(!bag.items[k].equipped && added.Contains(bag.items[k].definition))bag.Remove(k,1);if(!bag.items.Any(i=>i.definition==d)){if(!bag.AddItem(d.Create()))Note("bag refused "+d.name);added.Add(d);}bag.Equip(bag.items.FindIndex(i=>i.definition==d),d.slot);}
                return false;},120));
            void Look(string at)
            {
                var cam=Camera.main;var m=Held();if(!cam||!m)return;
                foreach(var mf in m.GetComponentsInChildren<MeshFilter>())
                {
                    if(!mf.sharedMesh || mf.name=="LOD1")continue;
                    var v=mf.sharedMesh.bounds;
                    // corners of the mesh box, then the tip and pommel: cheap and conservative
                    foreach(var corner in new[]{new Vector3(v.min.x,v.min.y,v.min.z),new Vector3(v.max.x,v.max.y,v.max.z),new Vector3(v.min.x,v.max.y,v.min.z),new Vector3(v.max.x,v.min.y,v.max.z),new Vector3(0,v.max.y,0),new Vector3(0,v.min.y,0)})
                    {
                        var w=mf.transform.TransformPoint(corner);
                        float z=cam.transform.InverseTransformPoint(w).z;
                        var vp=cam.WorldToViewportPoint(w);
                        bool onScreen=vp.x>-.1f&&vp.x<1.1f&&vp.y>-.1f&&vp.y<1.1f;
                        // a point behind the eye is not drawn; what can be cut open is what lies in front of it, on screen
                        if(onScreen && z>0 && z<nearest){nearest=z;nearAt=at;}
                    }
                }
                shots.Add(Grab(cam,W,H));
            }
            steps.Enqueue(("rest "+d.name,()=>{Look("rest");return true;},5));
            bool began=false;int mark=0;float[] marks={.25f,.45f,.65f};
            steps.Enqueue(("swing "+d.name,()=>{
                if(!began){if(c.CanInteract)c.Request(false);began=c.Attack!=null;return false;}
                if(c.Attack==null)return true;
                while(mark<marks.Length && c.PoseProgress>=marks[mark]){Look("swing "+marks[mark]);mark++;}
                return mark>=marks.Length;},150));
            steps.Enqueue(("outside "+d.name,()=>{
                if(c.Attack!=null && frames<60)return false;
                var cam=new GameObject("look").AddComponent<Camera>();cam.enabled=false;
                cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.16f,.17f,.19f);cam.fieldOfView=30;
                var m=Held();var mfc=m.GetComponentsInChildren<MeshFilter>().FirstOrDefault(x=>x.sharedMesh && x.name!="LOD1");var centre=mfc?mfc.transform.TransformPoint(mfc.sharedMesh.bounds.center):m.position;
                foreach(var yaw in new[]{90f,-90f})
                {
                    var dir=Quaternion.AngleAxis(yaw,m.up)*m.forward;
                    cam.transform.position=centre+dir*1.1f;cam.transform.LookAt(centre);
                    shots.Add(Grab(cam,W,H));
                }
                Object.DestroyImmediate(cam.gameObject);
                var sheet=new Texture2D(W*3,H*2,TextureFormat.RGB24,false);
                for(int i=0;i<shots.Count && i<6;i++)sheet.SetPixels((i%3)*W,(1-i/3)*H,W,H,shots[i].GetPixels());
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(outDir,d.name+".png"),sheet.EncodeToPNG());
                float near=Camera.main?Camera.main.nearClipPlane:.01f;
                Note($"{d.name}: nearest on-screen point {nearest:0.000} m ({nearAt}), near plane {near:0.000}; LOD {(Held().GetComponent<LODGroup>()?"yes":"no")}");
                Ok(nearest>near+.005f,$"{d.name} stays outside the near plane ({nearest:0.000} m at {nearAt})");
                Ok(Held().GetComponent<LODGroup>(),$"{d.name} has a distance LOD");
                return true;},90));
        }
    }
}

