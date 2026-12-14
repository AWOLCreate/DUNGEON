using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StarterAssets;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class PhaseReview
{
    const string Key="PhaseReview.active";
    static string Out => "Logs/"+SessionState.GetString(Key,"")+"/";
    static IEnumerator job;
    static int frame=-1, errors;
    static Camera cam,watch;
    static PlayerAttack p;
    static FirstPersonController motor;
    static StarterAssetsInputs input;
    static ThirdPersonAnimationTest tp;
    static CombatController c;
    static Inventory bag;
    static Transform rig;
    static StreamWriter trace;
    static int filmIndex;
    static void Film()
    {
        if(frame%2==0)
            CombatLabCheck.Capture(cam,"../LowII/Film/"+(filmIndex++).ToString("D4"),p.transform.position+Vector3.up*.81f,105,1.05f);
    }
    static PhaseReview(){EditorApplication.update+=Tick;}
    public static void Before()=>Run("BeforeII");
    public static void Low()=>Run("LowII");
    static IEnumerator LowSuite()
    {
        var ctrl=p.GetComponent<CharacterController>();
        float floor=ctrl.center.y-ctrl.height*.5f;
        float eye=cam.transform.localPosition.y;
        var item=Resources.Load<ItemDefinition>("Loadout/Wayfarer");
        void Place(float x,float z,float y=.12f,float yaw=0)
        {
            ctrl.enabled=false;
            p.transform.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0));
            ctrl.enabled=true;
        }
        void Stop()
        {
            input.LookInput(Vector2.zero);
            input.MoveInput(Vector2.zero);
            input.SprintInput(false);
            motor.CrouchInput(false);
        }
        bool FeetFixed()=>Mathf.Abs(ctrl.center.y-ctrl.height*.5f-floor)<.0001f;
        bool CameraClean()=>Mathf.Abs(Mathf.DeltaAngle(0,cam.transform.eulerAngles.z))<.01f;
        Place(0,-11);
        Directory.CreateDirectory(Out+"Film");
        for(int i=0;i<24;i++)yield return null;
        var origin=cam.transform.position;
        input.SprintInput(true);
        motor.CrouchInput(true);
        for(int i=0;i<18;i++)
        {
            yield return null;
            Film();
            if(i%3==0)Snap(i/3,"Lower");
        }
        Check(motor.IsLow&&!motor.Sliding&&FeetFixed()&&!c.Request(false),"stationary ctrl");
        Check(Mathf.Abs(cam.transform.localPosition.y-eye)<.01f && Mathf.Abs(motor.EyeDrop-motor.crouchEyeDrop)<.01f
            && Mathf.Abs(origin.y-cam.transform.position.y-motor.crouchEyeDrop)<.002f,"camera parent height");
        Debug.Log("LOW eye height "+cam.transform.position);
        input.SprintInput(false);
        foreach(int j in Enumerable.Range(0,8))
        {
            float t=j*Mathf.PI/4;
            Vector2 d=new Vector2(Mathf.Sin(t),Mathf.Cos(t));
            input.MoveInput(d);
            for(int i=0;i<30;i++)
            {
                yield return null;
                if(j<3)Film();
                if(j==0&&i%5==0)Snap(i/5,"Sneak");
            }
            var v=p.transform.InverseTransformDirection(ctrl.velocity);
            Check(Vector2.Dot(d,new Vector2(v.x,v.z))>1.75f&&motor.IsLow&&FeetFixed(),"low direction "+j);
        }
        input.MoveInput(Vector2.zero);
        input.LookInput(new Vector2(2,0));
        for(int i=0;i<16;i++)yield return null;
        input.LookInput(Vector2.zero);
        Check(motor.IsLow && Mathf.Abs(Mathf.DeltaAngle(0,p.transform.eulerAngles.y))>.1f,"low turn");
        motor.CrouchInput(false);
        for(int i=0;i<18;i++)
        {
            yield return null;
            if(i%3==0)Snap(i/3,"Stand");
        }
        Check(!motor.LowLocked&&FeetFixed()&&motor.EyeDrop==0,"standing");
        motor.toggleCrouch=true;
        for(int i=0;i<4;i++)
        {
            motor.CrouchInput(true);yield return null;
            motor.CrouchInput(false);
            for(int k=0;k<18;k++)yield return null;
            Check(motor.IsLow==(i%2==0),"toggle "+i);
        }
        motor.toggleCrouch=false;
        Place(-10,-3.8f);
        input.MoveInput(Vector2.up);
        for(int i=0;i<19;i++)yield return null;
        motor.CrouchInput(true);
        yield return null;
        Check(motor.IsLow&&!motor.Sliding,"walk to low");
        for(int i=0;i<75;i++)yield return null;
        Stop();
        for(int i=0;i<20;i++)yield return null;
        Check(motor.HeadBlocked&&motor.IsLow&&!c.Request(false),"ceiling keeps crouch "+p.transform.position);
        Check(bag.AddItem(item.Create())&&bag.Equip(0,GearSlot.MainHand),"equip under ceiling");
        for(int i=0;i<24;i++)yield return null;
        Check(c.Weapon&&motor.HeadBlocked&&c.Contact.Model,"hold sword low");
        input.MoveInput(Vector2.up);
        for(int i=0;i<125;i++)yield return null;
        Stop();
        for(int i=0;i<30;i++)yield return null;
        Check(!motor.LowLocked&&FeetFixed(),"stand after passage");
        float flat=0;
        foreach(string name in new[]{"Flat","Wall","Tunnel","Uphill","Downhill","Turn","Heavy"})
        {
            tp.SetThirdPerson(name!="Flat"&&name!="Turn");
            if(name=="Heavy")Check(bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Cargo").Create()),"carry load");
            if(name=="Wall")Place(11,-5.32f);
            else if(name=="Tunnel")Place(-10,-6.68f);
            else if(name=="Uphill")Place(-6,-5.75f);
            else if(name=="Downhill")Place(-6,2.1f,1.17f,180);
            else Place(0,-12);
            for(int i=0;i<22;i++)yield return null;
            input.MoveInput(Vector2.up);
            input.SprintInput(true);
            for(int i=0;i<(name=="Downhill"?24:40);i++)
            {
                yield return null;
                if(name=="Flat")Film();
            }
            var begin=p.transform.position;
            float initial=Vector3.ProjectOnPlane(ctrl.velocity,Vector3.up).magnitude;
            Debug.Log($"LOW {name} entry={initial:F3} at {begin} ground={ctrl.isGrounded}");
            motor.CrouchInput(true);
            yield return null;
            if(name=="Heavy")
            {
                Check(!motor.Sliding && motor.IsLow && initial<motor.minimumSlideSpeed,"encumbered");
                Stop();break;
            }
            Check(motor.Sliding && motor.SlideVelocity.magnitude<=initial+.12f && !c.Request(false),"inherited "+name);
            float last=initial;
            int frames=0;
            bool stable=true;
            while(motor.Sliding && frames<90)
            {
                float speed=motor.SlideVelocity.magnitude;
                if(speed>motor.slideSpeedLimit+.01f||!CameraClean()||!FeetFixed())stable=false;
                if(name=="Flat"&&speed>last+.001f)stable=false;
                last=speed;
                if(name=="Turn")
                {
                    motor.CrouchInput(frames%4<2);
                    input.LookInput(new Vector2(28,0));
                }
                if(name=="Flat")
                {
                    Film();
                    if(frames<12 && frames%2==0)Snap(frames/2,"SlideEntry");
                    if(frames>=12 && frames<42 && (frames-12)%5==0)Snap((frames-12)/5,"SlideLoop");
                }
                frames++;
                yield return null;
            }
            float dist=Vector3.ProjectOnPlane(p.transform.position-begin,Vector3.up).magnitude;
            Debug.Log($"LOW {name} travel {dist:F3} frames {frames} end {p.transform.position}");
            Check(stable&&frames>0&&frames<80&&!motor.Sliding,"bounded "+name);
            if(name=="Wall")Check(p.transform.position.z<-.58f && dist<flat,"wall contact");
            if(name=="Flat")flat=dist;
            if(name=="Uphill")Check(dist<flat,"uphill drag");
            if(name=="Downhill")Check(dist>flat,"downhill carry");
            if(name=="Turn")Check(p.transform.position.z>begin.z+1 && Mathf.Abs(Mathf.DeltaAngle(0,p.transform.eulerAngles.y))>5,"free look");
            Stop();
            if(name=="Flat")motor.CrouchInput(true);
            if(name=="Uphill"){input.MoveInput(Vector2.up);input.SprintInput(true);}
            for(int i=0;i<35;i++)
            {
                if(name=="Flat")
                {
                    Film();
                    if(i<12&&i%2==0)Snap(i/2,"SlideExit");
                }
                yield return null;
            }
            if(name=="Tunnel")
            {
                Check(dist>2.6f && motor.IsLow&&motor.HeadBlocked,"slide held low inside passage");
                input.MoveInput(Vector2.up);
                for(int i=0;i<150;i++)yield return null;
            }
            if(name=="Flat")Check(motor.IsLow,"slide to crouch");
            if(name=="Uphill")Check(ctrl.velocity.magnitude>4,"slide to run");
            Stop();
            for(int i=0;i<36;i++)yield return null;
            Check(!motor.LowLocked&&FeetFixed(),"recovery "+name);
            if(name=="Flat")
            {
                Check(c.Request(false),"attack after recovery");
                while(c.Attack!=null)yield return null;
                Check(bag.Unequip(0),"unequip after recovery");
                for(int i=0;i<32;i++)yield return null;
            }
        }
        File.WriteAllText(Out+"FrameCount.txt",filmIndex.ToString());
        for(int i=0;i<25;i++)yield return null;
        foreach(bool chase in new[]{true,false})
        {
            Place(11,1.32f);
            tp.SetThirdPerson(chase);
            for(int i=0;i<30;i++)yield return null;
            var rotation=cam.transform.rotation;
            var position=cam.transform.position;
            float lens=cam.fieldOfView;
            bool stable=true;
            c.Request(false);
            while(c.Attack!=null)
            {
                if(Quaternion.Angle(rotation,cam.transform.rotation)>.05f ||
                    (position-cam.transform.position).magnitude>.001f || Mathf.Abs(lens-cam.fieldOfView)>.001f)stable=false;
                yield return null;
            }
            Check(stable,"near-wall camera "+chase);
            input.MoveInput(Vector2.left);
            input.LookInput(new Vector2(28,0));
            c.Request(false);
            while(c.Attack!=null)
            {
                stable &= CameraClean() && Mathf.Abs(lens-cam.fieldOfView)<.001f;
                input.LookInput(new Vector2(28,0));
                yield return null;
            }
            Stop();
            Check(stable && Quaternion.Angle(rotation,cam.transform.rotation)>1,"attack look control "+chase);
            for(int i=0;i<30;i++)yield return null;
        }
    }
    public static void After()
    {
        CombatLabBuild.Extend();
        Run("AfterII");
    }
    static void Run(string name)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Isolated batch only");
        SessionState.SetString(Key,name);
        Directory.CreateDirectory(Out);
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying||EditorApplication.isCompiling||frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(Time.time<.5f)return;
        try
        {
            Time.captureFramerate=60;
            if(Time.time>120)throw new TimeoutException();
            job??=Suite();
            if(job.MoveNext())return;
        }
        catch(Exception ex){Debug.LogException(ex);errors++;}
        trace?.Dispose();
        SessionState.SetString(Key,"");
        Debug.Log("REVIEW failures "+errors);
        EditorApplication.Exit(errors>0?1:0);
    }
    static void Check(bool ok,string name)
    {
        Debug.Log("REVIEW "+(ok?"OK ":"FAIL ")+name);
        if(!ok)errors++;
    }
    const int W=292,H=232;
    static readonly int[] angles={120,180,0,90,-90,999,137};
    static Texture2D sheet;
    static void Snap(int col,string name,bool close=false)
    {
        int rows=close?1:angles.Length;
        if(col==0)sheet=new Texture2D(W*6,H*rows,TextureFormat.RGB24,false);
        for(int i=0;i<rows;i++)
        {
            int angle=close?new[]{90,-90,180,0,140,63}[col]:angles[i];
            Camera view=angle==999?cam:watch;
            if(view==watch)
            {
                watch.orthographicSize=close?.245f:c.Weapon?1.45f:1.06f;
                var center=close?c.Contact.Model.position:p.transform.position+Vector3.up*(c.Weapon?1.16f:.79f);
                watch.transform.rotation=Quaternion.Euler(close?16:4,angle,0);
                watch.transform.position=center-watch.transform.forward*(close?.39f:3.2f);
            }
            var last=RenderTexture.active;
            var old=view.targetTexture;
            var target=RenderTexture.GetTemporary(W,H,24);
            try
            {
                view.targetTexture=target;
                view.Render();
                RenderTexture.active=target;
                sheet.ReadPixels(new Rect(0,0,W,H),col*W,(rows-1-i)*H,false);
            }
            finally
            {
                view.targetTexture=old;
                RenderTexture.active=last;
                RenderTexture.ReleaseTemporary(target);
            }
        }
        if(col==5)
        {
            sheet.Apply();
            File.WriteAllBytes(Out+name+".png",sheet.EncodeToPNG());
            if(!close)
            {
                var small=RenderTexture.GetTemporary(696,644);
                var original=RenderTexture.active;
                Graphics.Blit(sheet,small);
                RenderTexture.active=small;
                var overview=new Texture2D(696,644,TextureFormat.RGB24,false);
                overview.ReadPixels(new Rect(0,0,696,644),0,0);
                overview.Apply();
                File.WriteAllBytes(Out+name+"-overview.png",overview.EncodeToPNG());
                Object.Destroy(overview);
                RenderTexture.active=original;
                RenderTexture.ReleaseTemporary(small);
            }
            Object.Destroy(sheet);
        }
    }
    static IEnumerator Suite()
    {
        p=Object.FindAnyObjectByType<PlayerAttack>();
        cam=p.playerCamera;
        c=p.GetComponent<CombatController>();
        rig=p.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        bag=p.GetComponent<Inventory>();
        motor=p.GetComponent<FirstPersonController>();
        input=p.GetComponent<StarterAssetsInputs>();
        tp=p.GetComponent<ThirdPersonAnimationTest>();
        watch=new GameObject("Review").AddComponent<Camera>();
        watch.orthographic=true;
        watch.nearClipPlane=.015f;
        watch.enabled=false;
        trace=new StreamWriter(Out+"Trace.csv");
        trace.WriteLine("move,third,time,x,y,z,pitch,yaw,roll,fov,tipX,tipY,tipZ,edgeX,edgeY,edgeZ");
        var ctrl=p.GetComponent<CharacterController>();
        if(SessionState.GetString(Key,"")=="LowII")
        {
            var low=LowSuite();
            while(low.MoveNext())yield return null;
            yield break;
        }
        ctrl.enabled=false;
        p.transform.position=new Vector3(0,.1f,-10);
        ctrl.enabled=true;
        for(int i=0;i<25;i++)yield return null;
        foreach(bool sword in new[]{false,true})
        {
            if(sword)
            {
                Check(bag.AddItem(Resources.Load<ItemDefinition>("Loadout/Wayfarer").Create()) && bag.Equip(0,GearSlot.MainHand),"equip");
                for(int i=0;i<40;i++)yield return null;
                var model=c.Contact.Model;
                Debug.Log($"REVIEW Ready X {model.right} Y {model.up} Z {model.forward} hand {model.position}");
                for(int i=0;i<6;i++)Snap(i,"Grip",true);
            }
            foreach(bool third in new[]{true,false})
            {
                tp.SetThirdPerson(third);
                for(int i=0;i<10;i++)yield return null;
                var initial=cam.transform.rotation;
                float fov=cam.fieldOfView;
                var pos=cam.transform.position;
                float drift=0,f=0,angle=0;
                foreach(var move in c.Style.combo.Append(c.Style.heavy).ToArray())
                {
                    var first=c.Style.combo[0];
                    c.Style.combo[0]=move;
                    try{Check(c.Request(move==c.Style.heavy),move.clip+" start");}
                    finally{c.Style.combo[0]=first;}
                    var keys=new[]{.01f,.225f,.345f,.46f,.63f,.91f};
                    int col=0;
                    while(c.Attack!=null)
                    {
                        if(col<6 && c.Progress>=keys[col])Snap(col++,move.clip+(third?"":"FP"));
                        var e=cam.transform.eulerAngles;
                        var a=cam.transform.position;
                        var m=c.Contact.Model;
                        var tip=m?m.TransformPoint(0,.9f,0):Vector3.zero;
                        var edge=m?m.right:Vector3.zero;
                        trace.WriteLine($"{move.clip},{third},{c.Progress},{a.x},{a.y},{a.z},{e.x},{e.y},{e.z},{cam.fieldOfView},{tip.x},{tip.y},{tip.z},{edge.x},{edge.y},{edge.z}");
                        drift=Mathf.Max(drift,(a-pos).magnitude);
                        angle=Mathf.Max(angle,Quaternion.Angle(initial,cam.transform.rotation));
                        f=Mathf.Max(f,Mathf.Abs(fov-cam.fieldOfView));
                        yield return null;
                    }
                    Check(col==6,move.clip+" six poses");
                    for(int i=0;i<24;i++)yield return null;
                }
                Debug.Log($"REVIEW camera sword={sword} third={third}: FOV {f:F5} angle {angle:F5} displacement {drift:F5}");
                if(SessionState.GetString(Key,"")!="BeforeII")Check(drift<.001f && f<.001f && angle<.05f,"no camera kick");
            }
        }
    }
}
