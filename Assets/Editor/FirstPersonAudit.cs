using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Visual audit (phase-x): every starter weapon in the player's own first-person view, at rest, in a light swing and
// guarding, so weapon, hands and arms can be seen at the skin tone and lighting the game draws them in. Also logs, per
// weapon and pose, whether the held weapon comes inside the camera's near plane (a blade cutting through the view)
// and how much of the screen it covers. Picture: Art/PhaseX/Logs/Gear/FirstPerson.png
//   xw run FirstPersonAudit.Run
[InitializeOnLoad]
public static class FirstPersonAudit
{
    const string Key="Dungeon.FirstPersonAudit";
    static IEnumerator job;
    static FirstPersonAudit(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene(CombatLabBuild.Scene);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Steps();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log("FPAUDIT done");
        EditorApplication.Exit(0);
    }
    static IEnumerator Steps()
    {
        string was=CharacterSkills.StorageKey;
        CharacterSkills.UseStore("Dungeon.FirstPersonAudit.Character");CharacterSkills.ResetCharacter();
        CharacterSkills.AwardCampaign("fp-audit",6,out _);
        var add=new int[CharacterStats.Count];add[(int)CharacterStats.Attribute.Strength]=3;add[(int)CharacterStats.Attribute.Dexterity]=3;CharacterSkills.Allocate(add,out _);
        try{var run=Play();while(run.MoveNext())yield return run.Current;}
        finally{CharacterSkills.ResetCharacter();CharacterSkills.UseStore(was);}
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.time+s;Time.time<end;)yield return null;}
    static IEnumerator Play()
    {
        PlayerAttack p=null;
        while(!(p=UnityEngine.Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        foreach(var _ in Wait(2))yield return null;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var bag=p.GetComponent<Inventory>();var c=p.GetComponent<CombatController>();
        bag.bonusMaxWeight+=500;
        var cam=p.playerCamera?p.playerCamera:Camera.main;
        var weapons=Resources.LoadAll<ItemDefinition>("Armory").Where(d=>d.category==ItemKind.Weapon).OrderBy(d=>d.name).ToArray();
        Directory.CreateDirectory("Art/PhaseX/Logs/Gear");
        const int W=384,H=216;string[] poses={"Rest","Swing","Guard"};
        var sheet=new Texture2D(W*poses.Length*2,H*Mathf.CeilToInt(weapons.Length/2f),TextureFormat.RGB24,false);
        var rt=new RenderTexture(W,H,24){antiAliasing=4};
        for(int wi=0;wi<weapons.Length;wi++)
        {
            var w=weapons[wi];
            if(!bag.items.Any(i=>i.definition==w))bag.AddItem(w.Create());
            int at=bag.items.FindIndex(i=>i.definition==w);
            for(float until=Time.time+4;c.Weapon!=w && Time.time<until;){bag.Equip(at,GearSlot.MainHand);yield return null;}
            foreach(var _ in Wait(.8f))yield return null;
            for(int pi=0;pi<poses.Length;pi++)
            {
                if(poses[pi]=="Swing"){for(float until=Time.time+2;!c.Request(false) && Time.time<until;)yield return null;foreach(var _ in Wait(.22f))yield return null;}
                if(poses[pi]=="Guard"){foreach(var _ in Wait(1.2f))yield return null;c.SetGuardInput(true);foreach(var _ in Wait(.5f))yield return null;}
                yield return new WaitForEndOfFrame();
                var keep=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=keep;
                RenderTexture.active=rt;var x=new Texture2D(W,H,TextureFormat.RGB24,false);x.ReadPixels(new Rect(0,0,W,H),0,0);x.Apply();RenderTexture.active=null;
                int col=(wi%2)*poses.Length+pi,row=wi/2;
                sheet.SetPixels(col*W,sheet.height-(row+1)*H,W,H,x.GetPixels());UnityEngine.Object.Destroy(x);
                Report(w,poses[pi],cam);
                if(poses[pi]=="Guard")c.SetGuardInput(false);
            }
            foreach(var _ in Wait(.6f))yield return null;
        }
        sheet.Apply();File.WriteAllBytes("Art/PhaseX/Logs/Gear/FirstPerson.png",sheet.EncodeToPNG());
        rt.Release();
        // Third person: sword and shield at rest, guarding and swinging, seen from the front-left and the left.
        var sword=weapons.FirstOrDefault(d=>d.name.EndsWith("IronSword"));
        var shield=Resources.Load<ItemDefinition>("Armory/ArmoryWoodenShield");
        if(!sword || !shield)yield break;
        { int at=bag.items.FindIndex(i=>i.definition==sword);for(float until=Time.time+4;c.Weapon!=sword && Time.time<until;){bag.Equip(at,GearSlot.MainHand);yield return null;} }
        bag.AddItem(shield.Create());
        { int si=bag.items.FindIndex(i=>i.definition==shield);for(float until=Time.time+4;!bag.items[si].equipped && Time.time<until;){bag.Equip(si,GearSlot.OffHand);yield return null;} }
        foreach(var _ in Wait(1))yield return null;
        var eye=new GameObject("Audit eye").AddComponent<Camera>();eye.enabled=false;eye.fieldOfView=35;eye.nearClipPlane=.05f;
        const int TW=420,TH=480;var trt=new RenderTexture(TW,TH,24){antiAliasing=4};eye.targetTexture=trt;
        var shots=new Texture2D(TW*6,TH,TextureFormat.RGB24,false);int n=0;
        foreach(var pose in new[]{"Rest","Guard","Swing"})
        {
            if(pose=="Guard"){c.SetGuardInput(true);foreach(var _ in Wait(.5f))yield return null;}
            if(pose=="Swing"){c.SetGuardInput(false);foreach(var _ in Wait(.8f))yield return null;for(float until=Time.time+2;!c.Request(false) && Time.time<until;)yield return null;foreach(var _ in Wait(.3f))yield return null;}
            foreach(var yaw in new[]{-35f,-90f})
            {
                yield return new WaitForEndOfFrame();
                var root=p.transform;var mid=root.position+Vector3.up*1.1f;
                var dir=Quaternion.AngleAxis(yaw,Vector3.up)*root.forward;
                eye.transform.position=mid+dir*2.6f+Vector3.up*.2f;eye.transform.LookAt(mid);
                {
                    var mc=c.Contact;var sm=mc!=null?mc.OffModel:null;var fore=sm?sm.parent.parent.parent:null;
                    if(fore){var q=Quaternion.Inverse(fore.rotation)*sm.rotation;Debug.Log($"FPAUDIT shield {pose}: from forearm {fore.name} euler {q.eulerAngles} quat ({q.x:0.0000},{q.y:0.0000},{q.z:0.0000},{q.w:0.0000}) up {sm.up} fwd {sm.forward}");}
                }
                eye.Render();RenderTexture.active=trt;var x=new Texture2D(TW,TH,TextureFormat.RGB24,false);x.ReadPixels(new Rect(0,0,TW,TH),0,0);x.Apply();RenderTexture.active=null;
                shots.SetPixels(n++*TW,0,TW,TH,x.GetPixels());UnityEngine.Object.Destroy(x);
            }
        }
        c.SetGuardInput(false);
        shots.Apply();File.WriteAllBytes("Art/PhaseX/Logs/Gear/ThirdPerson.png",shots.EncodeToPNG());
    }
    // What the camera draws of the held weapon (the view model's copy when there is one): nearest point and screen share.
    static void Report(ItemDefinition w,string pose,Camera cam)
    {
        var vm=UnityEngine.Object.FindObjectsByType<FirstPersonViewModel>(FindObjectsSortMode.None).FirstOrDefault();
        var rs=(vm?vm.GetComponentsInChildren<MeshRenderer>(true):new MeshRenderer[0]).Where(r=>r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy).ToList();
        float near=float.MaxValue;var box=Rect.MinMaxRect(1,1,0,0);
        foreach(var r in rs)
        {
            var f=r.GetComponent<MeshFilter>();if(!f || !f.sharedMesh)continue;
            var v=f.sharedMesh.vertices;var m=r.transform.localToWorldMatrix;
            for(int i=0;i<v.Length;i+=Math.Max(1,v.Length/400))
            {
                var at=m.MultiplyPoint3x4(v[i]);var s=cam.WorldToViewportPoint(at);
                near=Mathf.Min(near,s.z);
                if(s.z>0){box.xMin=Mathf.Min(box.xMin,s.x);box.xMax=Mathf.Max(box.xMax,s.x);box.yMin=Mathf.Min(box.yMin,s.y);box.yMax=Mathf.Max(box.yMax,s.y);}
            }
        }
        float share=box.xMax>box.xMin?Mathf.Clamp01(box.xMax)-Mathf.Clamp01(box.xMin):0;
        Debug.Log($"FPAUDIT {w.name} {pose}: {rs.Count} parts, nearest {(near==float.MaxValue?-1:near):0.000} m (near plane {cam.nearClipPlane:0.000}), screen x {Mathf.Clamp01(box.xMin):0.00}-{Mathf.Clamp01(box.xMax):0.00} y {Mathf.Clamp01(box.yMin):0.00}-{Mathf.Clamp01(box.yMax):0.00}");
    }
}
