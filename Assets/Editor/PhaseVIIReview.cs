using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

// Called from the live combat lab, not the clip importer. Rows are original then revised.
public static class PhaseVIIReview
{
    const int Width=226,Height=264;
    static readonly Dictionary<string,int> columns=new();
    static readonly Dictionary<string,Texture2D> sheets=new();
    static readonly float[] times={0,.095f,.20f,.34f,.465f,.59f,.704f};
    public static void Frame(PlayerAttack player,CombatController c)
    {
        if(!Application.isBatchMode || c.Attack==null || Time.timeScale!=1)return;
        var key=c.Attack.clip;
        columns.TryGetValue(key,out var i);
        if(i>=times.Length || c.Progress<times[i])return;
        bool revised=DungeonGait.HasPose("Hand_Rest");
        // Inside the running project's own Logs folder: test copies sit beside the main checkout, and "../Art" made every batch
        // run rewrite the person's checkout (and fail when an image there was open).
        string folder=Path.GetFullPath("Logs/PhaseVII/Review/");
        Directory.CreateDirectory(folder);
        var filename=folder+key+".png";
        if(i==0)
        {
            var sheet=new Texture2D(Width*times.Length,Height*2,TextureFormat.RGB24,false);
            if(revised && File.Exists(filename))sheet.LoadImage(File.ReadAllBytes(filename));
            sheets[key]=sheet;
        }
        var view=new GameObject("Performance inspection").AddComponent<Camera>();
        view.enabled=false;view.orthographic=true;
        view.orthographicSize=c.Weapon?1.48f:1.09f;
        view.transform.rotation=Quaternion.Euler(6,128,0);
        var actor=player.transform;
        view.transform.position=actor.position+Vector3.up*(c.Weapon?1.1f:.89f)+actor.forward*(c.Weapon?.28f:.1f)-view.transform.forward*4;
        var last=RenderTexture.active;
        var target=RenderTexture.GetTemporary(Width,Height,24);
        try
        {
            view.targetTexture=target;
            view.Render();
            RenderTexture.active=target;
            var sheet=sheets[key];
            sheet.ReadPixels(new Rect(0,0,Width,Height),i*Width,revised?0:Height);
            sheet.Apply();
            columns[key]=i+1;
            if(i==times.Length-1 || c.Progress>.65f)
                File.WriteAllBytes(filename,sheet.EncodeToPNG());
        }
        finally
        {
            view.targetTexture=null;
            RenderTexture.active=last;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(view.gameObject);
        }
    }
}
