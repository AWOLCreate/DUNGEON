using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The seated pose at the campfire, as the sitter and as a friend sees it.
//   -executeMethod SeatShot.Run -shotFolder <folder>
[InitializeOnLoad]
public static class SeatShot
{
    const string Key="Dungeon.SeatShot";
    static IEnumerator<object> job;
    static SeatShot(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/CampScene.unity");
        SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);EditorApplication.update-=Tick;Debug.Log("SEATSHOT done");EditorApplication.Exit(0);
    }
    static string folder;
    static void Picture(string name,Camera cam)
    {
        var rt=new RenderTexture(1920,1080,24);var was=cam.targetTexture;cam.targetTexture=rt;for(int k=0;k<3;k++)cam.Render();
        RenderTexture.active=rt;var t=new Texture2D(1920,1080,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,1920,1080),0,0);t.Apply();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),t.EncodeToPNG());
        RenderTexture.active=null;cam.targetTexture=was;Object.Destroy(rt);Object.Destroy(t);
    }
    static IEnumerator<object> Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>() && CampHub.Current,90f))yield return null;
        foreach(var _ in TrialWait.Seconds(2f))yield return null;
        var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-shotFolder");folder=i<0?"Shots":a[i+1];Directory.CreateDirectory(folder);
        var me=DungeonParty.Local<PlayerAttack>();
        if(Array.IndexOf(a,"-fingers")>=0){Meet(LiveCharacterAnimation.Seen(me));yield break;}
        if(Array.IndexOf(a,"-film")>=0){foreach(var _ in Film(me))yield return null;yield break;}
        var seat=CampHub.Current.Seats[1];
        var s=CampfireSeat.For(me);
        Debug.Log("SEATSHOT sat "+s.Sit(seat));
        SeatView.Ensure(s,me.playerCamera);
        foreach(var _ in TrialWait.Seconds(1f))yield return null;
        var cam=new GameObject("Friend").AddComponent<Camera>();cam.CopyFrom(me.playerCamera);cam.enabled=false;cam.nearClipPlane=.05f;
        var f=me.transform;
        void Look(string name,Vector3 at,Vector3 to,float fov=60){cam.fieldOfView=fov;cam.transform.position=f.TransformPoint(at);cam.transform.LookAt(f.TransformPoint(to));Picture(name,cam);}
        Picture("first",me.playerCamera);
        var fire=HubStop.Of(StopKind.Fire).Centre;
        foreach(var (n,lift,shift) in new[]{("fireA",CampfireSeat.ViewLift,CampfireSeat.ViewShift),("fireB",46f,new Vector3(0,-.13f,.25f)),("fireC",46f,new Vector3(0,-.16f,.27f)),("fireD",38f,new Vector3(0,-.15f,.27f))})
        {
            // As it is when the fire is clicked: the eyes on it.
            void Down()=>me.playerCamera.transform.rotation=Quaternion.LookRotation(fire-me.playerCamera.transform.position);
            var (l0,s0)=(CampfireSeat.ViewLift,CampfireSeat.ViewShift);
            CampfireSeat.ViewLift=lift;CampfireSeat.ViewShift=shift;yield return null;yield return null;Down();Picture(n,me.playerCamera);
            (CampfireSeat.ViewLift,CampfireSeat.ViewShift)=(l0,s0);
        }
        yield return null;yield return null;
        Look("friend",new Vector3(1.1f,1.25f,1.7f),new Vector3(0,.75f,.1f),48);
        Look("side",new Vector3(2.1f,.9f,.2f),new Vector3(0,.7f,.15f),45);
        Look("hands",new Vector3(.1f,1.35f,.75f),new Vector3(0,.72f,.25f),42);
        Look("over",new Vector3(.35f,1.6f,-.35f),new Vector3(0,.7f,.3f),50);
        yield return null;yield return null;Look("quill2",new Vector3(.1f,1.35f,.75f),new Vector3(0,.72f,.25f),42);
        Look("under",new Vector3(.75f,.75f,.75f),new Vector3(.05f,.72f,.3f),32);Look("quillside",new Vector3(-.5f,1.1f,.6f),new Vector3(.05f,.72f,.3f),32);
        Debug.Log($"SEATSHOT player {f.position} eye {me.playerCamera.transform.position} fwd {me.playerCamera.transform.forward}");
        s.Up();yield return null;yield return null;
        Debug.Log($"SEATSHOT stood {f.position}");
    }
    // The muscles of thumb, index and middle finger with which their tips meet round a quill, by trying.
    static void Meet(Animator rig)
    {
        var copy=Object.Instantiate(rig.gameObject,new Vector3(0,-50,0),Quaternion.identity);
        foreach(var m in copy.GetComponentsInChildren<MonoBehaviour>())m.enabled=false;
        var an=copy.GetComponent<Animator>();an.enabled=false;
        var h=new HumanPoseHandler(an.avatar,an.transform);var pose=new HumanPose();h.GetHumanPose(ref pose);
        string[] names={"Right Thumb 1 Stretched","Right Thumb 2 Stretched","Right Thumb 3 Stretched","Right Thumb Spread","Right Index 1 Stretched","Right Index 2 Stretched","Right Index 3 Stretched","Right Middle 1 Stretched","Right Middle 2 Stretched","Right Middle 3 Stretched"};
        var at=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(names,n=>Array.IndexOf(HumanTrait.MuscleName,n)));
        Transform B(HumanBodyBones b)=>an.GetBoneTransform(b);
        Vector3 Tip(HumanBodyBones mid,HumanBodyBones end)=>B(end).position+(B(end).position-B(mid).position)*.7f;
        float[] g=(float[])CampfireSeat.Grip.Clone(),start={0,0,0,0,.0f,-.35f,-.25f,-.15f,-.45f,-.35f};
        float Cost(float[] v,bool say=false)
        {
            for(int i=0;i<at.Length;i++)pose.muscles[at[i]]=v[i];
            h.SetHumanPose(ref pose);
            Vector3 t=Tip(HumanBodyBones.RightThumbIntermediate,HumanBodyBones.RightThumbDistal),x=Tip(HumanBodyBones.RightIndexIntermediate,HumanBodyBones.RightIndexDistal),m=Tip(HumanBodyBones.RightMiddleIntermediate,HumanBodyBones.RightMiddleDistal);
            float a=(t-x).magnitude,b=(t-m).magnitude,c=(x-m).magnitude;
            if(say)Debug.Log($"FINGERS thumb-index {a*1000:0} mm, thumb-middle {b*1000:0} mm, index-middle {c*1000:0} mm, index bone {(B(HumanBodyBones.RightIndexDistal).position-B(HumanBodyBones.RightIndexIntermediate).position).magnitude*1000:0} mm");
            float cost=Mathf.Pow((a-.022f)*100,2)+Mathf.Pow((b-.028f)*100,2)+Mathf.Pow((c-.02f)*100,2);
            for(int i=0;i<v.Length;i++)cost+=.12f*(v[i]-start[i])*(v[i]-start[i]);
            return cost;
        }
        Cost(g,true);g=(float[])start.Clone();float best=Cost(g,true);
        for(float step=.3f;step>.01f;step*=.6f)for(int turn=0;turn<12;turn++)for(int i=0;i<g.Length;i++)foreach(var s in new[]{step,-step})
        {
            float had=g[i];g[i]=Mathf.Clamp(had+s,-1,1);float c=Cost(g);
            if(c<best)best=c;else g[i]=had;
        }
        Cost(g,true);
        Debug.Log("FINGERS "+best+" "+string.Join(",",System.Linq.Enumerable.Select(g,v=>v.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+"f")));
    }
    // The whole of it, frame by frame at 30 a second: down, a choice, a page, up; the sitter's eye and a friend's beside it.
    static IEnumerable<object> Film(PlayerAttack me)
    {
        var fire=HubStop.Of(StopKind.Fire);var bag=me.GetComponent<Inventory>();
        string kept=CharacterSkills.StorageKey;CharacterSkills.UseStore("Dungeon.SeatShot.Skills");CharacterSkills.ResetCharacter();StartingArmory.Forget();StartingArmory.Enabled=true;
        CharacterSkills.ChoosePreset(StartingPreset.Knight,bag,out _);StartingArmory.Claim(StartingArmory.Suggest(StartingPreset.Knight),bag,out _);
        Appearance.Preview(Appearance.Look.Fresh());
        var seat=CampHub.Current.Seats[1];
        var body=me.GetComponent<CharacterController>();body.enabled=false;
        var home=seat.position+seat.rotation*new Vector3(.95f,0,.25f);home.y=me.transform.position.y;
        me.transform.SetPositionAndRotation(home,Quaternion.LookRotation(Vector3.ProjectOnPlane(fire.Centre-home,Vector3.up)));body.enabled=true;
        foreach(var _ in TrialWait.Seconds(1.2f))yield return null;
        var cam=new GameObject("Friend").AddComponent<Camera>();cam.CopyFrom(me.playerCamera);cam.enabled=false;cam.nearClipPlane=.05f;cam.fieldOfView=44;
        var look=seat.rotation*Quaternion.Euler(0,180,0);
        cam.transform.position=seat.position+look*new Vector3(1.5f,1.35f,1.75f);cam.transform.LookAt(seat.position+Vector3.up*.75f);
        var s=CampfireSeat.For(me);int was=Time.captureFramerate;Time.captureFramerate=30;
        SeatView.Ensure(s,me.playerCamera);
        var near=new GameObject("Near").AddComponent<Camera>();near.CopyFrom(me.playerCamera);near.enabled=false;near.nearClipPlane=.05f;near.fieldOfView=26;
        near.transform.position=seat.position+look*new Vector3(-.35f,1.35f,.95f);near.transform.LookAt(seat.position+look*new Vector3(.03f,.74f,.27f));
        var rt=new RenderTexture(960,540,24);var t=new Texture2D(960,540,TextureFormat.RGB24,false);
        for(int i=0;i<330;i++)
        {
            if(i==15)Debug.Log("FILM sat "+CampfireSeat.Ask(me));
            if(i==70)s.Write();
            if(i==115)s.Turn();
            if(i==150)s.Write();
            if(i==290)CampfireSeat.Rise(me);
            yield return null;
            if(i%20==5 && i>40 && i<290)Debug.Log($"FILM {i} nib off by {s.Miss*1000:0.0} mm");
            if(i==20)foreach(var r in me.GetComponentsInChildren<Renderer>())if(r.enabled && !r.forceRenderingOff && r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)Debug.Log($"FILM seen {r.name} under {r.transform.parent?.name} {r.GetType().Name}");
            foreach(var (c,n) in new[]{(me.playerCamera,"own"),(cam,"friend"),(near,"near")})
            {
                if(c==me.playerCamera && i>=15 && i<310)c.transform.rotation=Quaternion.LookRotation(fire.Centre-c.transform.position);
                var had=c.targetTexture;c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,960,540),0,0);t.Apply();RenderTexture.active=null;c.targetTexture=had;
                File.WriteAllBytes(Path.Combine(folder,$"{n}_{i:000}.jpg"),t.EncodeToJPG(90));
            }
        }
        Time.captureFramerate=was;CharacterSkills.ResetCharacter();StartingArmory.Forget();CharacterSkills.UseStore(kept);
        Debug.Log($"FILM done lines {s.Lines} turns {s.Turns} busy {s.Busy}");
    }
}
