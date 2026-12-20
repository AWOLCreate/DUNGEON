using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Section 24 (R24.13-R24.17, R24.19): the depth gradient as the eye sees it. -executeMethod LightCheck.Gradient [-lightSeeds 11,3,7]
// Per seed: twenty eye-level views at even steps of the walked route from the entrance to the deepest room, at 13:00,
// looking the way the route goes, written as one contact sheet (Logs/LightCheck/gradient-seed<N>.png in the Unity copy,
// four across, five down, in walking order from the top left) with each stop's place, depth, shade and brightness in the log.
// Judged: the light of the place (what WorldMood sets: ambient) never comes back up on the way in, and no single step
// between two stops carries most of the whole darkening (the darkness arrives over the route, not at one doorway).
public static partial class LightCheck
{
    const int GradCols=4,GradRows=5,GradW=320,GradH=180;
    static IEnumerator<object> GradientRun()
    {
        var list=SessionState.GetString(Key+".Seeds","11").Split(',').Select(int.Parse).ToArray();
        int bossSeed=SessionState.GetInt(Key+".Boss",212);
        KistaWorld old=null;
        for(int si=0;si<list.Length;si++)
        {
            int seed=list[si];
            if(si>0){Seed(seed,seed==bossSeed);old=KistaWorld.Live;SceneManager.LoadScene("DungeonScene");}
            foreach(var _ in FindWorld(old))yield return null;
            var g=GradientSeed(seed);
            while(g.MoveNext())yield return g.Current;
        }
    }
    static IEnumerator<object> GradientSeed(int seed)
    {
        paced=false;Time.captureFramerate=30;
        var w=KistaWorld.Live;var plan=w.plan;var mood=WorldMood.Live;
        var corners=Route(w,out int target,out float total);
        Ok(corners!=null,$"seed {seed} gradient: a complete path from the entrance to the deepest room (room {target}, {total:F0} m)");
        if(corners==null)yield break;
        for(int i=0;i<plan.rooms.Count;i++)
            Data($"seed {seed} gradient room {i} {plan.rooms[i].theme} band {plan.rooms[i].band} plan depth {plan.rooms[i].depth:F2} ({(plan.rooms[i].depth<.3f?"roofless court":"roofed")}) mood {w.RoomMood(i)} light depth {w.RoomDepth(i):F2} shade {w.RoomShade(i):F2}");
        WorldMood.ForceHour=13;WorldMood.BlendSeconds=0;
        var cc=p.GetComponent<CharacterController>();cc.enabled=false;
        int n=GradCols*GradRows;
        var sheet=new Texture2D(GradCols*GradW,GradRows*GradH,TextureFormat.RGB24,false);
        var rt=new RenderTexture(GradW,GradH,24,RenderTextureFormat.ARGB32);var tile=new Texture2D(GradW,GradH,TextureFormat.RGB24,false);
        var amb=new float[n];var seen=new float[n];var place=new float[n];var shade=new float[n];
        for(int k=0;k<n;k++)
        {
            float d=total*k/(n-1);
            // A stop with the eye in open air: a step back or on where the route's straight line cuts through stone.
            Vector3 pos=default;float yaw=0;bool clear=false;
            foreach(float nudge in new[]{0f,-1.5f,1.5f,-3f,3f,-5f,5f})
            {
                float at=Mathf.Clamp(d+nudge,0,total);
                pos=Floor(Along(corners,at));
                var ahead=Along(corners,Mathf.Min(total,at+2))-Along(corners,Mathf.Max(0,Mathf.Min(total,at+2)-2));ahead.y=0;
                yaw=ahead.sqrMagnitude>1e-4f?Quaternion.LookRotation(ahead).eulerAngles.y:yaw;
                Put(pos,yaw);cc.enabled=false;
                yield return null;
                var eye=Camera.main;
                if(eye && !InStone(eye.transform.position)){clear=true;d=at;break;}
            }
            foreach(var _ in Wait(1.2f))yield return null;
            var cam=Camera.main;if(!cam)continue;
            var oldTarget=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=oldTarget;
            var prev=RenderTexture.active;RenderTexture.active=rt;tile.ReadPixels(new Rect(0,0,GradW,GradH),0,0);tile.Apply();RenderTexture.active=prev;
            var px=tile.GetPixels32();double sum=0;foreach(var q in px)sum+=q.r*.3+q.g*.59+q.b*.11;
            seen[k]=(float)(sum/px.Length/255);
            sheet.SetPixels32(k%GradCols*GradW,(GradRows-1-k/GradCols)*GradH,GradW,GradH,px);
            place[k]=SmallSeen(cam,true);
            amb[k]=Lum(RenderSettings.ambientSkyColor);shade[k]=mood.Shade;
            w.LightAt(pos+Vector3.up*.9f,out var s);
            int near=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l=>l.isActiveAndEnabled && l.type!=LightType.Directional && l.name!="NearSight" && l.intensity>.05f && (l.transform.position-pos).sqrMagnitude<20*20);
            Data($"seed {seed} gradient stop {k+1:00} (row {k/GradCols+1}, column {k%GradCols+1}) at {d:F0} m{(clear?"":" (eye in stone)")}: {mood.Place}, {(s.room>=0?$"room {s.room}":$"passage {s.from}->{s.to}")}, light depth {s.depth:F2}, shade {mood.Shade:F2}, sky {mood.Sky:F2}; view mean {seen[k]:F3}, light of the place {place[k]:F3} (fires and lamps off, less its brightest tenth), ambient {amb[k]:F4}, key light {(RenderSettings.sun?RenderSettings.sun.intensity:0):F3}, fog density {RenderSettings.fogDensity:F4}; {near} fires and lamps lit within 20 m");
        }
        sheet.Apply();
        Directory.CreateDirectory("Logs/LightCheck");
        File.WriteAllBytes($"Logs/LightCheck/gradient-seed{seed}.png",sheet.EncodeToPNG());
        Object.Destroy(sheet);Object.Destroy(tile);rt.Release();
        // No reversal on the way in, and the darkening spread over the route.
        int rises=0;float worstRise=0,biggest=0;int biggestAt=0;
        float whole=Mathf.Log(Mathf.Max(1e-5f,amb[0])/Mathf.Max(1e-5f,amb.Min()));
        for(int k=1;k<n;k++)
        {
            float rise=amb[k]/Mathf.Max(1e-5f,amb[k-1])-1;
            if(rise>.05f)rises++;worstRise=Mathf.Max(worstRise,rise);
            float step=Mathf.Log(Mathf.Max(1e-5f,amb[k-1])/Mathf.Max(1e-5f,amb[k]));
            if(step>biggest){biggest=step;biggestAt=k;}
        }
        int steps=Enumerable.Range(1,n-1).Count(k=>Mathf.Log(Mathf.Max(1e-5f,amb[k-1])/Mathf.Max(1e-5f,amb[k]))>whole*.05f);
        Data($"seed {seed} gradient: ambient {string.Join(" ",amb.Select(a=>a.ToString("F3")))}");
        Data($"seed {seed} gradient: shade {string.Join(" ",shade.Select(a=>a.ToString("F2")))}");
        Data($"seed {seed} gradient: light of the place as rendered {string.Join(" ",place.Select(a=>a.ToString("F3")))}");
        Data($"seed {seed} gradient: view mean {string.Join(" ",seen.Select(a=>a.ToString("F3")))}");
        Ok(rises==0,$"seed {seed} gradient: the light of the place never comes back up on the way in ({rises} rises over 5% between stops, largest {worstRise*100:F1}%)");
        Ok(whole>0 && biggest<=whole*.5f && steps>=4,$"seed {seed} gradient: the darkness arrives over the route, not at one doorway: the largest step between two stops ({total/(n-1):F0} m apart) carries {(whole>0?biggest/whole*100:0):F0}% of the whole darkening (stop {biggestAt} to {biggestAt+1}; at most 50%), and {steps} of the {n-1} steps each carry over 5% of it (at least 4)");
        cc.enabled=true;WorldMood.ForceHour=-1;WorldMood.BlendSeconds=2.2f;
    }
}
