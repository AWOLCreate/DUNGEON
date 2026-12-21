using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GearPreview (progression spec sections 41 and 42): every starter weapon and armour piece drawn as an item preview,
// and the player's body dressed in each armour set with a weapon (and shield where one fits). Each picture must show
// its subject (enough of the frame differs from the backdrop), the figure must wear exactly the kit's pieces, and the
// stage must stay out of the game camera's sight. Pictures: Art/PhaseXII/Preview/Items.png and Bodies.png.
//   -executeMethod GearPreviewCheck.Run
[InitializeOnLoad]
public static class GearPreviewCheck
{
    const string Key="Dungeon.GearPreviewCheck";
    static IEnumerator job;static int fails,checks;
    static GearPreviewCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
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
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"PREVIEW results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }
    static void Check(bool ok,string what){checks++;if(!ok){fails++;Debug.LogError("PREVIEW FAIL "+what);}}
    static ItemDefinition Def(string model,GearSlot slot,ItemKind kind,ItemDefinition like=null)
    {
        var m=Resources.Load<GameObject>("Starter/"+model+"Model");
        if(!m)return null;
        var d=like?UnityEngine.Object.Instantiate(like):ScriptableObject.CreateInstance<ItemDefinition>();
        d.name=model;d.displayName=model;d.slot=slot;d.category=kind;d.equippedModel=m;
        return d;
    }
    static Texture2D Read(Texture t)
    {
        var rt=(RenderTexture)t;RenderTexture.active=rt;
        var x=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);x.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);x.Apply();RenderTexture.active=null;
        return x;
    }
    // How much of the frame the subject spans: the larger side of the box around everything that is not backdrop.
    static float Shown(Texture2D x)
    {
        var back=x.GetPixel(1,1);var px=x.GetPixels32();int w=x.width;
        int x0=w,x1=-1,y0=x.height,y1=-1;
        for(int i=0;i<px.Length;i++)
        {
            var p=px[i];
            if(Mathf.Abs(p.r/255f-back.r)+Mathf.Abs(p.g/255f-back.g)+Mathf.Abs(p.b/255f-back.b)<=.06f)continue;
            int cx=i%w,cy=i/w;x0=Mathf.Min(x0,cx);x1=Mathf.Max(x1,cx);y0=Mathf.Min(y0,cy);y1=Mathf.Max(y1,cy);
        }
        if(x1<0)return 0;
        return Mathf.Max((x1-x0+1)/(float)w,(y1-y0+1)/(float)x.height);
    }
    static IEnumerator Play()
    {
        PlayerAttack p=null;
        while(!(p=UnityEngine.Object.FindAnyObjectByType<PlayerAttack>()))yield return null;
        for(float end=Time.time+2;Time.time<end;)yield return null;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        Directory.CreateDirectory("Art/PhaseXII/Preview");
        var grips=GripsFromNotes();

        // Items.
        var names=StarterArtBuild.Pieces.ToList();
        var items=new List<ItemDefinition>();
        foreach(var n in names){var d=Def(n,n=="WoodenShield"?GearSlot.OffHand:GearSlot.MainHand,n=="WoodenShield"?ItemKind.Armor:ItemKind.Weapon);if(d)items.Add(d);}
        foreach(var set in StarterArtBuild.Sets)foreach(var (slotName,slot) in StarterArtBuild.Slots){var d=Def(set+slotName,slot,ItemKind.Armor);if(d)items.Add(d);}
        Check(items.Count==22+28,$"{items.Count} of 50 items found");
        const int T=160;int cols=10;
        var sheet=new Texture2D(T*cols,T*Mathf.CeilToInt(items.Count/(float)cols),TextureFormat.RGB24,false);
        for(int i=0;i<items.Count;i+=10)
        {
            var batch=items.Skip(i).Take(10).ToList();
            for(int k=0;k<3;k++){foreach(var d in batch)GearPreview.Item(d,T);yield return null;}
            yield return new WaitForEndOfFrame();
            foreach(var (d,k) in batch.Select((d,k)=>(d,k)))
            {
                var x=Read(GearPreview.Item(d,T));
                float s=Shown(x);
                Check(s>.42f,$"item {d.name} shows {s:P1} of its frame");
                int j=i+k;sheet.SetPixels(j%cols*T,sheet.height-(j/cols+1)*T,T,T,x.GetPixels());UnityEngine.Object.Destroy(x);
            }
        }
        sheet.Apply();File.WriteAllBytes("Art/PhaseXII/Preview/Items.png",sheet.EncodeToPNG());

        // Bodies: each set with a weapon in hand, the first two with a staff and a scepter, the rest with sword and shield.
        var weapon=Resources.Load<ItemDefinition>("Loadout/Wayfarer");
        var kits=new List<(string,List<ItemDefinition>)>();
        foreach(var set in StarterArtBuild.Sets)
        {
            var kit=StarterArtBuild.Slots.Select(x=>Def(set+x.name,x.slot,ItemKind.Armor)).Where(d=>d).ToList();
            string w=set switch{"Traveler"=>"IronSpear","Apprentice"=>"ApprenticeStaff","Leather"=>"IronDagger","Padded"=>"IronMace","Chainmail"=>"IronSword",_=>"IronLongsword"};
            var wd=Def(w,GearSlot.MainHand,ItemKind.Weapon,weapon);
            if(wd && grips.TryGetValue(w,out var g)){wd.gripOffset=g.o;wd.gripEuler=g.e;wd.gripRoll=g.r;}
            kit.Add(wd);
            if(set is "Padded" or "Chainmail"){var sh=Def("WoodenShield",GearSlot.OffHand,ItemKind.Armor);if(sh && grips.TryGetValue("WoodenShield",out var gs)){sh.gripOffset=gs.o;sh.gripEuler=gs.e;sh.gripRoll=gs.r;}kit.Add(sh);}
            kits.Add((set,kit));
        }
        const int W=240,H=330;
        var bodies=new Texture2D(W*kits.Count,H*2,TextureFormat.RGB24,false);
        for(int i=0;i<kits.Count;i++)
        {
            var (set,kit)=kits[i];
            foreach(var (turn,row) in new[]{(0f,0),(150f,1)})
            {
                GearPreview.Turn=turn;
                for(int k=0;k<4;k++){GearPreview.Body(p.gameObject,kit,W,H);yield return null;}
                yield return new WaitForEndOfFrame();
                var x=Read(GearPreview.Body(p.gameObject,kit,W,H));
                float s=Shown(x);
                Check(s>.6f,$"body {set} turn {turn} shows {s:P1}");
                bodies.SetPixels(i*W,bodies.height-(row+1)*H,W,H,x.GetPixels());UnityEngine.Object.Destroy(x);
            }
            // The figure wears exactly the kit's armour and holds its weapons.
            var stage=GameObject.Find("Gear preview");
            var worn=stage?stage.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r=>r.name.StartsWith("Armour ")):-1;
            int want=kit.Count(d=>WornArmor.Piece(d));
            Check(worn==want,$"{set}: figure wears {worn} of {want} pieces");
            var held=stage?stage.GetComponentsInChildren<Transform>(true).Where(t=>t.name is "RightGrip" or "LeftGrip").Sum(t=>t.childCount):-1;
            Check(held==kit.Count(d=>d.slot is GearSlot.MainHand or GearSlot.OffHand),$"{set}: figure holds {held}");
        }
        bodies.Apply();File.WriteAllBytes("Art/PhaseXII/Preview/Bodies.png",bodies.EncodeToPNG());

        // Out of the game's sight: the stage is beyond the game camera's far plane and on its own layer.
        var cam=p.playerCamera?p.playerCamera:Camera.main;
        var stageAt=GameObject.Find("Gear preview")?.GetComponentsInChildren<Renderer>(true).FirstOrDefault()?.bounds.center??Vector3.zero;
        Check(cam && ((stageAt-cam.transform.position).magnitude>cam.farClipPlane || (cam.cullingMask & 1<<GearPreview.Layer)==0),$"stage {(stageAt-cam.transform.position).magnitude:0} m away, far plane {cam.farClipPlane}, layer drawn {(cam.cullingMask & 1<<GearPreview.Layer)!=0}");
        // Nothing left behind once the screen stops asking.
        for(float end=Time.unscaledTime+5;Time.unscaledTime<end;)yield return null;
        Check(!GameObject.Find("Gear preview"),"preview stage cleared after the screen closed");
    }
    // Grip numbers as written in Art/PhaseXII/Grips.md (name | offset | euler | roll).
    static Dictionary<string,(Vector3 o,Vector3 e,float r)> GripsFromNotes()
    {
        var map=new Dictionary<string,(Vector3,Vector3,float)>();
        if(!File.Exists("Art/PhaseXII/Grips.md"))return map;
        foreach(var line in File.ReadAllLines("Art/PhaseXII/Grips.md"))
        {
            var c=line.Split('|').Select(x=>x.Trim()).ToArray();
            if(c.Length<5)continue;
            var inv=System.Globalization.CultureInfo.InvariantCulture;var any=System.Globalization.NumberStyles.Float;
            Vector3 V(string s,Vector3 standard){if(s=="same")return standard;var n=s.Trim('(',')',' ').Split(',');return n.Length==3 && float.TryParse(n[0],any,inv,out var a) && float.TryParse(n[1],any,inv,out var b) && float.TryParse(n[2],any,inv,out var d)?new Vector3(a,b,d):standard;}
            if(!float.TryParse(c[4],any,inv,out var roll))continue;
            map[c[1]]=(V(c[2],new Vector3(-.029f,.082f,.003f)),V(c[3],new Vector3(77,180,0)),roll);
        }
        return map;
    }
}
