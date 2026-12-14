using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// QA: authored animation and anatomy review, edit mode.
// Reads the same pose banks DungeonGait reads and poses the shipped character prefab from them,
// so what is measured and drawn here is the authored clip, before runtime blending and foot planting.
public static class QAAnimation
{
    sealed class Clip
    {
        public string name,bank;
        public int frames;
        public float stride,stance;
        public Vector3[] centers;
        public Quaternion[] rot;
    }
    static string[] names;
    static Transform[] joints;
    static bool[] finger,leg;
    static Transform hips,visual,sword;
    static Vector3 bind;
    static Quaternion[] bindPose;
    static readonly List<Clip> clips=new();
    static readonly Dictionary<string,Clip> byName=new();
    static SkinnedMeshRenderer[] skins;
    static Transform[] proxies;
    static Mesh[] baked;
    static float floorY;
    static Camera cam;
    static string Out=>Path.Combine(QARunner.Evidence,"Anim");
    static readonly CultureInfo inv=CultureInfo.InvariantCulture;

    static void Load(string bank)
    {
        var data=Resources.Load<TextAsset>(bank);
        if(!data){QARunner.Fail("pose bank missing: "+bank);return;}
        using var r=new BinaryReader(new MemoryStream(data.bytes));
        if(r.ReadInt32()!=1)throw new InvalidDataException(bank+" version");
        var n=new string[r.ReadInt32()];
        int total=r.ReadInt32();
        for(int i=0;i<n.Length;i++)n[i]=r.ReadString();
        if(names==null)names=n;
        else if(!names.SequenceEqual(n))throw new InvalidDataException(bank+" uses a different bind");
        for(int c=0;c<total;c++)
        {
            var clip=new Clip{name=r.ReadString(),bank=bank,frames=r.ReadInt32(),stride=r.ReadSingle(),stance=r.ReadSingle()};
            clip.centers=new Vector3[clip.frames+1];
            clip.rot=new Quaternion[(clip.frames+1)*n.Length];
            for(int f=0;f<=clip.frames;f++)
            {
                clip.centers[f]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                for(int i=0;i<n.Length;i++)clip.rot[f*n.Length+i]=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            }
            clips.Add(clip);
            byName[clip.name]=clip; // later banks override, as in DungeonGait.HasPose
        }
    }
    static Transform J(string n)=>joints[Array.IndexOf(names,n)];
    static void Frame(Clip c,int f)
    {
        f=Mathf.Clamp(f,0,c.frames);
        hips.localPosition=bind+hips.parent.InverseTransformVector(visual.rotation*c.centers[f]);
        for(int i=0;i<joints.Length;i++)joints[i].localRotation=c.rot[f*joints.Length+i];
    }
    static void Pose(Clip c,float t)
    {
        float f=Mathf.Clamp01(t)*c.frames;
        int a=Mathf.Min(c.frames-1,(int)f);
        float k=f-a;
        hips.localPosition=bind+hips.parent.InverseTransformVector(visual.rotation*Vector3.Lerp(c.centers[a],c.centers[a+1],k));
        int o=a*joints.Length;
        for(int i=0;i<joints.Length;i++)joints[i].localRotation=Quaternion.Slerp(c.rot[o+i],c.rot[o+i+joints.Length],k);
    }
    static void Fingers(Clip hand)
    {
        for(int i=0;i<joints.Length;i++)if(finger[i])joints[i].localRotation=hand.rot[i];
    }
    static void Bind()
    {
        hips.localPosition=bind;
        for(int i=0;i<joints.Length;i++)joints[i].localRotation=bindPose[i];
    }
    static Vector3[] Baked(SkinnedMeshRenderer skin)
    {
        var mesh=new Mesh();
        skin.BakeMesh(mesh);
        var v=mesh.vertices;
        Object.DestroyImmediate(mesh);
        // Same convention as LiveCharacterAnimation.AlignFeet.
        for(int i=0;i<v.Length;i++)v[i]=skin.transform.position+skin.transform.rotation*v[i];
        return v;
    }
    static void Shot(Texture2D sheet,int x,int y,int w,int h,Vector3 center,float yaw,float pitch,float size,bool slab=false)
    {
        for(int i=0;i<skins.Length;i++)
        {
            skins[i].BakeMesh(baked[i]);
            baked[i].RecalculateBounds();
            proxies[i].SetPositionAndRotation(skins[i].transform.position,skins[i].transform.rotation);
        }
        cam.orthographicSize=size;
        cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        float back=slab?1f:6f;
        cam.transform.position=center-cam.transform.forward*back;
        cam.nearClipPlane=slab?.72f:.1f;
        cam.farClipPlane=slab?1.6f:30f;
        var last=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(w,h,24);
        try
        {
            cam.targetTexture=rt;
            cam.Render();
            RenderTexture.active=rt;
            sheet.ReadPixels(new Rect(0,0,w,h),x,y);
        }
        finally
        {
            cam.targetTexture=null;
            RenderTexture.active=last;
            RenderTexture.ReleaseTemporary(rt);
        }
    }
    static void Save(Texture2D sheet,string folder,string name)
    {
        sheet.Apply();
        Directory.CreateDirectory(Path.Combine(Out,folder));
        File.WriteAllBytes(Path.Combine(Out,folder,name+".png"),sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
    }
    static string Base(string clip)
    {
        foreach(var p in new[]{"Down_","High_","Deep_"})if(clip.StartsWith(p))return clip.Substring(p.Length);
        return clip;
    }
    static string F(float v,string f="F1")=>float.IsNaN(v)?"":v.ToString(f,inv);

    public static void Sheets()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("QA suites are batch only");
        try{Run();}
        catch(Exception e){Debug.LogException(e);QARunner.Fail("animation review threw "+e.GetType().Name+": "+e.Message);}
        QARunner.Finish();
    }

    static void Run()
    {
        Directory.CreateDirectory(Out);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.46f,.46f,.5f);
        var key=new GameObject("Key").AddComponent<Light>();
        key.type=LightType.Directional;key.intensity=1.15f;key.shadows=LightShadows.Soft;
        key.transform.rotation=Quaternion.Euler(42,232,0);
        var fill=new GameObject("Fill").AddComponent<Light>();
        fill.type=LightType.Directional;fill.intensity=.45f;fill.shadows=LightShadows.None;
        fill.transform.rotation=Quaternion.Euler(25,40,0);
        cam=new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled=false;cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.17f,.18f,.21f);

        foreach(var b in new[]{"DungeonGait","DungeonCombat","DungeonRush","DungeonContext","DungeonEvasion","DungeonClash"})Load(b);
        QARunner.Info($"pose banks: {clips.Count} clips, {names.Length} bones");

        var prefab=Resources.Load<GameObject>("DungeonAnimatedCharacter");
        if(!prefab){QARunner.Fail("DungeonAnimatedCharacter prefab missing");return;}
        visual=Object.Instantiate(prefab).transform;
        visual.position=Vector3.zero;visual.rotation=Quaternion.identity;
        foreach(var a in visual.GetComponentsInChildren<Animator>())a.enabled=false;
        var all=visual.GetComponentsInChildren<Transform>();
        joints=new Transform[names.Length];finger=new bool[names.Length];leg=new bool[names.Length];
        for(int i=0;i<names.Length;i++)
        {
            joints[i]=Array.Find(all,t=>t.name==names[i]);
            if(!joints[i]){QARunner.Fail("bone missing on prefab: "+names[i]);return;}
            finger[i]=char.IsDigit(names[i][names[i].Length-1]);
            leg[i]=names[i].Contains("Leg")||names[i].Contains("Foot")||names[i].Contains("Toes");
        }
        hips=J("Hips");bind=hips.localPosition;
        bindPose=joints.Select(j=>j.localRotation).ToArray();
        skins=visual.GetComponentsInChildren<SkinnedMeshRenderer>();
        // Manual renders do not refresh skinned bounds, so a small view of an outstretched hand would cull the body.
        // Manual edit-mode renders neither re-skin nor refresh bounds, so each shot draws a freshly baked copy instead.
        proxies=new Transform[skins.Length];baked=new Mesh[skins.Length];
        for(int i=0;i<skins.Length;i++)
        {
            skins[i].forceRenderingOff=true;
            var go=new GameObject("Baked "+skins[i].name);
            baked[i]=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            go.AddComponent<MeshFilter>().sharedMesh=baked[i];
            go.AddComponent<MeshRenderer>().sharedMaterials=skins[i].sharedMaterials;
            proxies[i]=go.transform;
        }

        // Sole probes, the same three per foot that DungeonGait uses, fixed at bind.
        var soleBone=new List<Transform>();var soleLocal=new List<Vector3>();
        foreach(var side in new[]{"Left","Right"})
        {
            var foot=J(side+"Foot");var toe=J(side+"Toes");
            soleBone.Add(foot);soleLocal.Add(foot.InverseTransformVector(new Vector3(0,-.099f,-.022f)));
            soleBone.Add(toe);soleLocal.Add(toe.InverseTransformVector(new Vector3(0,-.033f,0)));
            soleBone.Add(toe);soleLocal.Add(toe.InverseTransformVector(new Vector3(0,-.032f,.057f)));
        }
        Vector3 Sole(int i)=>soleBone[i].TransformPoint(soleLocal[i]);

        // ---------- anatomy numbers at bind ----------
        var report=new StringBuilder();
        Anatomy(report);

        // Floor where the game puts it: lowest skinned vertex of the idle pose.
        Frame(byName["Idle"],0);
        floorY=float.PositiveInfinity;
        foreach(var s in skins)foreach(var v in Baked(s))floorY=Mathf.Min(floorY,v.y);
        float soleFloor=float.PositiveInfinity;
        for(int i=0;i<6;i++)soleFloor=Mathf.Min(soleFloor,Sole(i).y);
        report.AppendLine($"floor: lowest idle vertex y={floorY:F4}, lowest idle sole probe y={soleFloor:F4}");
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.localScale=new Vector3(9,.02f,9);
        floor.transform.position=new Vector3(0,floorY-.01f,0);
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        if(lit){var m=new Material(lit);m.color=new Color(.33f,.34f,.36f);floor.GetComponent<Renderer>().sharedMaterial=m;}

        // Sword in the right hand, attached the way MeleeContact attaches it.
        var item=Resources.Load<ItemDefinition>("Loadout/Wayfarer");
        if(item && item.equippedModel)
        {
            var hand=J("RightHand");
            var socket=new GameObject("RightGrip").transform;
            socket.SetParent(hand,false);
            socket.localScale=Vector3.one/Mathf.Abs(hand.lossyScale.x);
            sword=Object.Instantiate(item.equippedModel,socket,false).transform;
            sword.localPosition=item.gripOffset;
            sword.localRotation=Quaternion.Euler(item.gripEuler)*Quaternion.AngleAxis(item.gripRoll,Vector3.up);
            sword.gameObject.SetActive(false);
        }
        else QARunner.Info("Wayfarer model not found; armed clips are drawn without the sword");

        var defs=new Dictionary<string,AttackDefinition>();
        var armedClips=new HashSet<string>{"Draw","CleaveCharge","SwordParry","SwordLand","SwordRecoil","SwordFeint"};
        foreach(var style in new[]{"Boxing","Sword"})
        {
            var set=Resources.Load<CombatMoveset>("Loadout/"+style);
            if(!set){QARunner.Info("moveset missing: "+style);continue;}
            var list=new List<AttackDefinition>();
            if(set.combo!=null)list.AddRange(set.combo);
            list.Add(set.heavy);list.Add(set.rushLight);list.Add(set.rushHeavy);
            if(set.moves!=null)list.AddRange(set.moves);
            foreach(var d in list)
            {
                if(d==null||string.IsNullOrEmpty(d.clip))continue;
                defs[d.clip]=d;
                if(style=="Sword")armedClips.Add(d.clip);
                if(!byName.ContainsKey(d.clip))QARunner.Fail($"{style} move {d.id} names clip {d.clip}, which no pose bank holds");
            }
            if(style=="Sword"){armedClips.Add(set.stance);armedClips.Add(set.guard);}
        }
        bool Armed(string clip){var b=Base(clip);return armedClips.Contains(b)||b.StartsWith("Sword")||b.StartsWith("Armed")||b=="Hand_Grip";}

        // Fist closure: distal joint to wrist distance, relative to the open hand at bind.
        string[] four={"Index","Middle","Ring","Little"};
        var open=new Dictionary<string,float>();
        Bind();
        foreach(var side in new[]{"Left","Right"})foreach(var d in four)
            open[side+d]=Vector3.Distance(J(side+d+"3").position,J(side+"Hand").position);
        float Closure(string side)
        {
            float s=0;
            foreach(var d in four)s+=Vector3.Distance(J(side+d+"3").position,J(side+"Hand").position)/open[side+d];
            return s/4;
        }

        // ---------- per clip measurements ----------
        var csv=new StringBuilder("bank,clip,frames,armed,move,fullBody,source,activeFrom,activeTo,stride_m,hipsRange_cm,legRange_deg,footTravel_cm,maxStep_deg,maxStepJoint,maxStepFrame,loopGap_deg,loopCenter_cm,soleMin_cm,slideL_cm,slideR_cm,slidePct,usedStride_m,impliedStride_m,closeL_min,closeL_max,closeR_min,closeR_max,closeL_active,closeR_active\n");
        int n=names.Length;
        foreach(var c in byName.Values.OrderBy(v=>v.bank).ThenBy(v=>v.name))
        {
            defs.TryGetValue(Base(c.name),out var def);
            var lo=Vector3.positiveInfinity;var hi=Vector3.negativeInfinity;
            float legRange=0,maxStep=0,soleMin=float.PositiveInfinity;int stepJoint=0,stepFrame=0;
            var footLo=new[]{Vector3.positiveInfinity,Vector3.positiveInfinity};var footHi=new[]{Vector3.negativeInfinity,Vector3.negativeInfinity};
            float cl0=9,cl1=0,cr0=9,cr1=0,clA=float.NaN,crA=float.NaN;
            var soles=new Vector3[c.frames+1,2];var heights=new float[c.frames+1,2];var probes=new Vector3[c.frames+1,6];
            int activeFrame=def!=null?Mathf.RoundToInt((def.active.x+def.active.y)*.5f*c.frames):-1;
            for(int f=0;f<=c.frames;f++)
            {
                Frame(c,f);
                lo=Vector3.Min(lo,c.centers[f]);hi=Vector3.Max(hi,c.centers[f]);
                for(int i=0;i<n;i++)
                {
                    if(finger[i])continue;
                    if(leg[i])legRange=Mathf.Max(legRange,Quaternion.Angle(c.rot[i],c.rot[f*n+i]));
                    if(f<c.frames)
                    {
                        float step=Quaternion.Angle(c.rot[f*n+i],c.rot[(f+1)*n+i]);
                        if(step>maxStep){maxStep=step;stepJoint=i;stepFrame=f;}
                    }
                }
                for(int s=0;s<2;s++)
                {
                    float h=float.PositiveInfinity;Vector3 p=Vector3.zero;
                    for(int k=0;k<3;k++){var q=Sole(3*s+k);probes[f,3*s+k]=q;if(q.y<h){h=q.y;}}
                    p=Sole(3*s); // heel probe carries the slide measurement
                    soles[f,s]=p;heights[f,s]=h;
                    soleMin=Mathf.Min(soleMin,h);
                    var fp=J((s==0?"Left":"Right")+"Foot").position;
                    footLo[s]=Vector3.Min(footLo[s],fp);footHi[s]=Vector3.Max(footHi[s],fp);
                }
                float l=Closure("Left"),r=Closure("Right");
                cl0=Mathf.Min(cl0,l);cl1=Mathf.Max(cl1,l);cr0=Mathf.Min(cr0,r);cr1=Mathf.Max(cr1,r);
                if(f==activeFrame){clA=l;crA=r;}
            }
            float loop=0;
            for(int i=0;i<n;i++)if(!finger[i])loop=Mathf.Max(loop,Quaternion.Angle(c.rot[i],c.rot[c.frames*n+i]));
            float loopCenter=Vector3.Distance(c.centers[0],c.centers[c.frames])*100;
            // Authored slide of a planted foot over one cycle, for the cycles that drive travel.
            float slideL=float.NaN,slideR=float.NaN,pct=float.NaN,implied=float.NaN;
            Vector2 travel=Vector2.zero;float distance=c.stride;
            string b=c.name.Replace("Armed","");
            if(c.name=="Walk"||c.name=="Jog"||c.name=="Run"||b=="LowForward")travel=Vector2.up;
            else if(c.name=="Back"||b=="LowBack")travel=Vector2.down;
            else if(c.name=="StrafeLeft"||b=="LowLeft")travel=Vector2.left;
            else if(c.name=="StrafeRight"||b=="LowRight")travel=Vector2.right;
            if(b.StartsWith("Low"))distance=.85f; // DungeonGait advances the low cycles 0.85 m per loop
            if(travel!=Vector2.zero && distance>0)
            {
                // Raw sole tracks, so the stance threshold can be varied afterwards.
                var track=new StringBuilder("frame,foot,probe,x,y,z\n");
                for(int f=0;f<=c.frames;f++)for(int j=0;j<6;j++)
                    track.Append(f).Append(',').Append(j<3?"L":"R").Append(',').Append(j%3).Append(',').Append(F(probes[f,j].x,"F4")).Append(',').Append(F(probes[f,j].y-soleFloor,"F4")).Append(',').Append(F(probes[f,j].z,"F4")).Append('\n');
                Directory.CreateDirectory(Path.Combine(Out,"Tracks"));
                File.WriteAllText(Path.Combine(Out,"Tracks",c.name+".csv"),track.ToString());
                var slide=new float[2];
                float carried=0;int planted=0;
                for(int s=0;s<2;s++)
                {
                    float min=float.PositiveInfinity;
                    for(int f=0;f<=c.frames;f++)min=Mathf.Min(min,heights[f,s]);
                    for(int f=0;f<c.frames;f++)
                    {
                        // Follow whichever probe (heel, ball, toe) is on the floor, so heel-off is not counted as slide.
                        int k=0;
                        for(int j=1;j<3;j++)if(probes[f,3*s+j].y<probes[f,3*s+k].y)k=j;
                        if(probes[f,3*s+k].y>min+.02f||probes[f+1,3*s+k].y>min+.02f)continue;
                        var d=probes[f+1,3*s+k]-probes[f,3*s+k];
                        var local=new Vector2(d.x,d.z);
                        slide[s]+=(local+travel*distance/c.frames).magnitude;
                        carried-=Vector2.Dot(local,travel);planted++;
                    }
                }
                // Distance per cycle at which the planted feet would not slide.
                if(planted>0)implied=carried/planted*c.frames;
                slideL=slide[0]*100;slideR=slide[1]*100;pct=Mathf.Max(slide[0],slide[1])/distance*100;
            }
            float footTravel=Mathf.Max((footHi[0]-footLo[0]).magnitude,(footHi[1]-footLo[1]).magnitude)*100;
            csv.Append(string.Join(",",c.bank,c.name,c.frames.ToString(),Armed(c.name)?"1":"0",def?.id??"",def!=null&&def.fullBody?"1":"0",def!=null?def.source.ToString():"",
                def!=null?F(def.active.x,"F2"):"",def!=null?F(def.active.y,"F2"):"",F(c.stride,"F3"),F((hi-lo).magnitude*100),F(legRange),F(footTravel),F(maxStep),names[stepJoint],stepFrame.ToString(),
                F(loop),F(loopCenter),F((soleMin-soleFloor)*100),F(slideL),F(slideR),F(pct),F(distance,"F3"),F(implied,"F3"),F(cl0,"F2"),F(cl1,"F2"),F(cr0,"F2"),F(cr1,"F2"),F(clA,"F2"),F(crA,"F2")));
            csv.Append('\n');
        }
        File.WriteAllText(Path.Combine(Out,"metrics.csv"),csv.ToString());
        QARunner.Pass($"measured {byName.Count} clips");

        // ---------- contact sheets: base clips only, two views, eight frames ----------
        const int W=240,H=300,Cols=8;
        var centre=new Vector3(0,floorY+.98f,0);
        int drawn=0;
        foreach(var c in byName.Values)
        {
            if(c.name!=Base(c.name)||c.name.StartsWith("Hand_"))continue;
            if(sword)sword.gameObject.SetActive(Armed(c.name));
            bool cycle=c.stride>0||c.name.Contains("Idle")||c.name=="SwordReady"||c.name=="BoxGuard";
            var sheet=new Texture2D(W*Cols,H*2,TextureFormat.RGB24,false);
            for(int i=0;i<Cols;i++)
            {
                Pose(c,cycle?i/(float)Cols:i/(float)(Cols-1));
                Shot(sheet,i*W,H,W,H,centre,270,4,1.32f);   // from the character's right
                Shot(sheet,i*W,0,W,H,centre,205,8,1.32f);   // three-quarter front
            }
            Save(sheet,"Sheets",c.name);
            drawn++;
        }
        QARunner.Pass($"drew {drawn} contact sheets");

        // ---------- anatomy sheets ----------
        if(sword)sword.gameObject.SetActive(false);
        const int TW=300,TH=420;
        foreach(var which in new[]{"Bind","Idle"})
        {
            if(which=="Bind")Bind();else{Frame(byName["Idle"],0);if(byName.TryGetValue("Hand_Rest",out var rest))Fingers(rest);}
            var sheet=new Texture2D(TW*8,TH,TextureFormat.RGB24,false);
            for(int i=0;i<8;i++)Shot(sheet,i*TW,0,TW,TH,new Vector3(0,floorY+1.0f,0),180+i*45,4,1.12f);
            Save(sheet,"Anatomy","Turnaround_"+which);
        }
        // Upper body close: face, shoulders, chest.
        {
            Frame(byName["Idle"],0);
            var head=J("Head").position;
            var sheet=new Texture2D(420*4,420,TextureFormat.RGB24,false);
            for(int i=0;i<4;i++)Shot(sheet,i*420,0,420,420,new Vector3(0,head.y-.12f,0),180+i*90,3,.52f);
            Save(sheet,"Anatomy","UpperBody");
        }
        // Hands: six views of each hand shape, body clipped away around the hand.
        var rows=new List<(string label,string side,Action set,bool blade)>
        {
            ("Bind","Right",()=>Bind(),false),
            ("Rest","Right",()=>{Frame(byName["Idle"],0);Fingers(byName["Hand_Rest"]);},false),
            ("Open","Right",()=>{Frame(byName["Idle"],0);Fingers(byName["Hand_Open"]);},false),
            ("Boxing","Right",()=>{Frame(byName["Idle"],0);Fingers(byName["Hand_Boxing"]);},false),
            ("JabImpactLeft","Left",()=>Pose(byName["Jab"],.46f),false),
            ("CrossImpactRight","Right",()=>Pose(byName["Cross"],.46f),false),
            ("GripNoBlade","Right",()=>{Frame(byName["Idle"],0);Fingers(byName["Hand_Grip"]);},false),
            ("GripBlade","Right",()=>Pose(byName["SwordReady"],0),true),
            ("CutImpact","Right",()=>Pose(byName["Cut"],.46f),true),
            ("Carry","Right",()=>{Frame(byName["Idle"],0);Fingers(byName["Hand_Carry"]);},false),
        };
        const int HW=280;
        var hands=new Texture2D(HW*6,HW*rows.Count,TextureFormat.RGB24,false);
        var order=new StringBuilder();
        for(int r=0;r<rows.Count;r++)
        {
            var row=rows[r];
            try{row.set();}catch(Exception e){QARunner.Info("hand row "+row.label+" skipped: "+e.Message);continue;}
            if(sword)sword.gameObject.SetActive(row.blade);
            var mid=J(row.side+"Middle1").position;
            var wrist=J(row.side+"Hand").position;
            var at=Vector3.Lerp(wrist,mid,.75f);
            int y=(rows.Count-1-r)*HW;
            float[] yaws={0,90,180,270};
            for(int i=0;i<4;i++)Shot(hands,i*HW,y,HW,HW,at,yaws[i],6,.15f,true);
            Shot(hands,4*HW,y,HW,HW,at,0,89,.15f,true);
            Shot(hands,5*HW,y,HW,HW,at,0,-89,.15f,true);
            order.AppendLine($"row {r+1}: {row.label} ({row.side} hand)");
        }
        if(sword)sword.gameObject.SetActive(false);
        Save(hands,"Anatomy","Hands");
        report.AppendLine().AppendLine("Hands.png rows, top to bottom; columns are views along +z, +x, -z, -x, from above, from below:").Append(order);
        // How far each hand shape differs from the open hand, and whether a shape changes over its frames.
        report.AppendLine().AppendLine("Hand shapes: largest finger-joint angle from Hand_Open (deg), left / right, and fist closure (1 = open at bind):");
        var openHand=byName["Hand_Open"];
        foreach(var c in byName.Values.Where(v=>v.name.StartsWith("Hand_")))
        {
            float l=0,r=0;
            for(int i=0;i<names.Length;i++)
            {
                if(!finger[i])continue;
                float a=Quaternion.Angle(openHand.rot[i],c.rot[i]);
                if(names[i].StartsWith("Left"))l=Mathf.Max(l,a);else r=Mathf.Max(r,a);
            }
            Frame(byName["Idle"],0);Fingers(c);
            report.AppendLine($"  {c.name,-14} {l,5:F1} / {r,5:F1}   closure {Closure("Left"):F2} / {Closure("Right"):F2}");
        }
        File.WriteAllText(Path.Combine(Out,"anatomy.txt"),report.ToString());
        QARunner.Pass("anatomy sheets and measurements written");
    }

    static void Anatomy(StringBuilder report)
    {
        Bind();
        var owned=new Dictionary<string,List<Vector3>>();
        float minY=float.PositiveInfinity,maxY=float.NegativeInfinity;
        int verts=0,tris=0;
        foreach(var skin in skins)
        {
            var mesh=skin.sharedMesh;
            var weights=mesh.boneWeights;
            var baked=Baked(skin);
            verts+=baked.Length;tris+=mesh.triangles.Length/3;
            for(int i=0;i<baked.Length;i++)
            {
                minY=Mathf.Min(minY,baked[i].y);maxY=Mathf.Max(maxY,baked[i].y);
                if(i>=weights.Length)continue;
                var bone=skin.bones[weights[i].boneIndex0];
                if(!bone)continue;
                if(!owned.TryGetValue(bone.name,out var list))owned[bone.name]=list=new List<Vector3>();
                list.Add(baked[i]);
            }
        }
        float height=maxY-minY;
        report.AppendLine($"skinned meshes: {skins.Length}, vertices {verts}, triangles {tris}");
        report.AppendLine($"standing height at bind: {height:F3} m");
        if(owned.TryGetValue("Head",out var hv))
        {
            float h=hv.Max(v=>v.y)-hv.Min(v=>v.y);
            report.AppendLine($"head (vertices weighted mostly to Head): {h:F3} m tall, {hv.Max(v=>v.x)-hv.Min(v=>v.x):F3} m wide -> {height/h:F2} heads tall");
        }
        float Span(string a,string b)=>Vector3.Distance(J(a).position,J(b).position);
        report.AppendLine($"upper arm {Span("LeftUpperArm","LeftLowerArm"):F3}, forearm {Span("LeftLowerArm","LeftHand"):F3}, thigh {Span("LeftUpperLeg","LeftLowerLeg"):F3}, shin {Span("LeftLowerLeg","LeftFoot"):F3}, shoulder width {Span("LeftUpperArm","RightUpperArm"):F3}, hip width {Span("LeftUpperLeg","RightUpperLeg"):F3} (m)");
        foreach(var side in new[]{"Left","Right"})
        {
            report.AppendLine().AppendLine(side+" hand (mm):");
            float palm=Span(side+"Hand",side+"Middle1")*1000,across=Span(side+"Index1",side+"Little1")*1000;
            float middle=0;
            foreach(var d in new[]{"Thumb","Index","Middle","Ring","Little"})
            {
                var seg=new float[3];var dia=new float[3];var count=new int[3];
                for(int k=1;k<=3;k++)
                {
                    var bone=J(side+d+k);
                    Vector3 axis;float len;
                    owned.TryGetValue(bone.name,out var list);
                    if(k<3){var next=J(side+d+(k+1)).position;axis=(next-bone.position).normalized;len=Vector3.Distance(next,bone.position);}
                    else
                    {
                        axis=(bone.position-J(side+d+"2").position).normalized;
                        len=list!=null&&list.Count>0?list.Max(v=>Vector3.Dot(v-bone.position,axis)):0;
                    }
                    seg[k-1]=len*1000;
                    if(list!=null&&list.Count>0)
                    {
                        // Mean distance of the surface from the bone axis, doubled, over the middle of the segment.
                        float sum=0;int used=0;
                        foreach(var v in list)
                        {
                            float along=Vector3.Dot(v-bone.position,axis);
                            if(along<len*.15f||along>len*.85f)continue;
                            sum+=(v-bone.position-axis*along).magnitude;used++;
                        }
                        if(used>0)dia[k-1]=sum/used*2000;
                        count[k-1]=used;
                    }
                }
                float total=seg.Sum();
                if(d=="Middle")middle=total;
                float mean=dia.Where(v=>v>0).DefaultIfEmpty(0).Average();
                report.AppendLine($"  {d,-7} segments {seg[0]:F0}/{seg[1]:F0}/{seg[2]:F0} = {total:F0} long; thickness {dia[0]:F0}/{dia[1]:F0}/{dia[2]:F0} (samples {count[0]}/{count[1]}/{count[2]}); length to thickness {(mean>0?total/mean:0):F1}");
            }
            report.AppendLine($"  palm wrist-to-knuckle {palm:F0}, knuckle row index-to-little {across:F0}, hand length (wrist to middle tip) {palm+middle:F0} = {(palm+middle)/1000/height*100:F1}% of height");
        }
        report.AppendLine().AppendLine("Reference for an adult hand: hand length about 10.8% of height; index finger about 4.2 to 4.8 times as long as it is thick; thumb about 2.8 to 3.3.");
        report.AppendLine();
    }
}
