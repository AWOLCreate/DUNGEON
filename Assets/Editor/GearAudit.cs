using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Visual audit (phase-x): the chosen look (hair, face, hood or helm, cloak, accessory) worn together with fitted armour,
// front and back, on the player's own body through GearPreview, so look pieces and armour pieces can be seen against
// each other. StarterArtCheck measures armour against the skin; this is for armour against the look's own pieces.
// Also measures, for each look piece, how much of it lies inside the worn armour (vertices inside an armour piece's
// closed surface by ray parity), and logs it as AUDIT lines. Picture: Art/PhaseX/Logs/Gear/Looks.png
//   xw run GearAudit.Run
[InitializeOnLoad]
public static class GearAudit
{
    const string Key="Dungeon.GearAudit";
    static IEnumerator job;
    static GearAudit(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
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
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log("AUDIT done");
        EditorApplication.Exit(0);
    }
    static ItemDefinition Def(string model,GearSlot slot,ItemKind kind)
    {
        var m=Resources.Load<GameObject>("Starter/"+model+"Model");
        if(!m)return null;
        var d=ScriptableObject.CreateInstance<ItemDefinition>();
        d.name=model;d.displayName=model;d.slot=slot;d.category=kind;d.equippedModel=m;
        return d;
    }
    static Texture2D Read(Texture t)
    {
        var rt=(RenderTexture)t;RenderTexture.active=rt;
        var x=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);x.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);x.Apply();RenderTexture.active=null;
        return x;
    }
    public static readonly (string name,Appearance.Look look)[] Looks=
    {
        ("Plain",new Appearance.Look{hair="Hair_Crop",face="Face_Brows"}),
        ("Mantle",new Appearance.Look{hair="Hair_Long",face="Face_Beard",cloak="Cloak_Mantle",extra="Acc_Pauldron"}),
        ("Cowl",new Appearance.Look{hair="Hair_Braid",face="Face_Eyes",head="Hood_Cowl",cloak="Cloak_Long",extra="Acc_Scarf"}),
        ("Helm",new Appearance.Look{hair="Hair_Topknot",face="Face_Beard",head="Helm_Crested",cloak="Cloak_Short",extra="Acc_Pouch"}),
    };
    public static readonly string[] Sets={"Traveler","Leather","Chainmail","IronPlate"};
    static IEnumerator Play()
    {
        PlayerAttack p=null;
        while(!(p=UnityEngine.Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        for(float end=Time.time+2;Time.time<end;)yield return null;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        Directory.CreateDirectory("Art/PhaseX/Logs/Gear");
        const int W=260,H=360;
        var sheet=new Texture2D(W*Sets.Length*2,H*Looks.Length,TextureFormat.RGB24,false);
        for(int li=0;li<Looks.Length;li++)
        {
            var (lookName,look)=Looks[li];
            Appearance.Preview(look);
            if(!p.GetComponent<WornLook>())p.gameObject.AddComponent<WornLook>();
            // The preview figure is a copy of the body made when first asked: let the old one go, dress, then ask again.
            for(float end=Time.unscaledTime+4.6f;Time.unscaledTime<end;)yield return null;
            for(int si=0;si<Sets.Length;si++)
            {
                var set=Sets[si];
                var kit=StarterArtBuild.Slots.Select(x=>Def(set+x.name,x.slot,ItemKind.Armor)).Where(d=>d).ToList();
                foreach(var (turn,col) in new[]{(0f,0),(180f,1)})
                {
                    GearPreview.Turn=turn;
                    for(int k=0;k<5;k++){GearPreview.Body(p.gameObject,kit,W,H);yield return null;}
                    yield return new WaitForEndOfFrame();
                    var x=Read(GearPreview.Body(p.gameObject,kit,W,H));
                    sheet.SetPixels((si*2+col)*W,sheet.height-(li+1)*H,W,H,x.GetPixels());UnityEngine.Object.Destroy(x);
                }
                Measure(lookName,set);
            }
        }
        Appearance.EndPreview();
        sheet.Apply();File.WriteAllBytes("Art/PhaseX/Logs/Gear/Looks.png",sheet.EncodeToPNG());
    }
    // For each look piece on the preview figure: the share of its vertices inside any worn armour piece.
    static void Measure(string lookName,string set)
    {
        var stage=GameObject.Find("Gear preview");if(!stage)return;
        var armour=stage.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name.StartsWith("Armour ") && r.enabled && r.gameObject.activeInHierarchy).ToList();
        var shells=new List<(string name,Mesh mesh,Matrix4x4 m)>();
        foreach(var a in armour){var baked=new Mesh();a.BakeMesh(baked,true);shells.Add((a.name,baked,a.transform.localToWorldMatrix));}
        var colliders=new List<MeshCollider>();
        var probe=new GameObject("Audit probe");
        foreach(var s in shells){var c=new GameObject(s.name).AddComponent<MeshCollider>();c.transform.SetParent(probe.transform,false);c.transform.position=s.m.GetColumn(3);c.transform.rotation=s.m.rotation;c.transform.localScale=s.m.lossyScale;c.sharedMesh=s.mesh;colliders.Add(c);}
        Physics.SyncTransforms();Physics.queriesHitBackfaces=true;
        foreach(var piece in stage.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Look ") && t.gameObject.activeInHierarchy))
        {
            foreach(var r in piece.GetComponentsInChildren<Renderer>())
            {
                Mesh mesh;Matrix4x4 m=r.transform.localToWorldMatrix;
                if(r is SkinnedMeshRenderer sk){mesh=new Mesh();sk.BakeMesh(mesh,true);}
                else{var f=r.GetComponent<MeshFilter>();if(!f)continue;mesh=f.sharedMesh;}
                var v=mesh.vertices;int inside=0;string worst="";var per=new Dictionary<string,int>();
                for(int i=0;i<v.Length;i+=Math.Max(1,v.Length/600))
                {
                    var w=m.MultiplyPoint3x4(v[i]);
                    foreach(var c in colliders)if(Inside(c,w)){inside++;per[c.name]=per.GetValueOrDefault(c.name)+1;break;}
                }
                int tested=(v.Length+Math.Max(1,v.Length/600)-1)/Math.Max(1,v.Length/600);
                if(per.Count>0)worst=per.OrderByDescending(kv=>kv.Value).First().Key;
                Debug.Log($"AUDIT {lookName} {set} {piece.name}: {inside*100f/Math.Max(1,tested):0.0}% inside armour {worst}");
            }
        }
        Physics.queriesHitBackfaces=false;UnityEngine.Object.Destroy(probe);
        foreach(var s in shells)UnityEngine.Object.Destroy(s.mesh);
    }
    // A point is inside a closed shell when a ray from it crosses the shell an odd number of times (both faces counted).
    static bool Inside(MeshCollider c,Vector3 p)
    {
        if(!c.bounds.Contains(p))return false;
        int n=0;var dir=new Vector3(.31f,.92f,.23f).normalized;var from=p;
        for(int k=0;k<12;k++){if(!c.Raycast(new Ray(from,dir),out var hit,20))break;n++;from=hit.point+dir*1e-4f;}
        int back=0;var to=p+dir*20;from=to;
        for(int k=0;k<12;k++){if(!c.Raycast(new Ray(from,-dir),out var hit,(from-p).magnitude))break;back++;from=hit.point-dir*1e-4f;}
        return n%2==1 && back%2==1;
    }
}
