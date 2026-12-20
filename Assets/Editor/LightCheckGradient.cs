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
    static readonly Dictionary<string,float> shaftRim=new();
    static IEnumerator<object> GradientRun()
    {
        var list=SessionState.GetString(Key+".Seeds","11").Split(',').Select(int.Parse).ToArray();
        bool shaftsOnly=SessionState.GetString(Key,"")=="shafts";
        int bossSeed=SessionState.GetInt(Key+".Boss",212);
        KistaWorld old=null;
        for(int si=0;si<list.Length;si++)
        {
            int seed=list[si];
            if(si>0){Seed(seed,seed==bossSeed);old=KistaWorld.Live;SceneManager.LoadScene("DungeonScene");}
            foreach(var _ in FindWorld(old))yield return null;

            if(!shaftsOnly){var g=GradientSeed(seed);while(g.MoveNext())yield return g.Current;}
            foreach(int tier in new[]{2,3}){var s=ShaftViews(seed,tier);while(s.MoveNext())yield return s.Current;}
        }
    }
    // Section 25 (R25.6): the shafts as the eye sees them, from the side, at 13:00: the entrance arch, a court shaft and
    // (boss seed) the throne's high window, volumetric light on and off, at the geometry tier and the ray-marched tier.
    // Logs/LightCheck/shaft-seed<N>-tier<T>-<view>-on.png / -off.png, with the brightness each adds in the log.
    static IEnumerator<object> ShaftViews(int seed,int tier)
    {
        paced=false;Time.captureFramerate=30;
        var w=KistaWorld.Live;var plan=w.plan;var rooms=RoomsOf(w);var vol=VolumetricShafts.Live;var tune=VolumetricTuning.Live;
        if(!vol)yield break;
        tune.quality=tier;tune.enabled=true;WorldMood.ForceHour=13;WorldMood.BlendSeconds=0;
        var cc=p.GetComponent<CharacterController>();cc.enabled=false;
        var view=p.GetComponent<StarterAssets.FirstPersonController>().CinemachineCameraTarget.transform;
        var stands=new List<(string name,Vector3 feet,Vector3 look)>();
        {
            // The entrance: from inside the gate court, to one side of the arch the party came in by.
            var t=rooms[0];var r=plan.rooms[0];
            var aim=t.TransformPoint(new Vector3(0,.2f,-r.length*.5f+5));
            stands.Add(("entrance",t.TransformPoint(new Vector3(Mathf.Min(7,r.width*.3f),0,-r.length*.5f+11)),aim+Vector3.up*1.6f));
        }
        Put(rooms[Mathf.Min(1,rooms.Count-1)].position+Vector3.up*.15f,0);
        foreach(var _ in Wait(1.5f))yield return null;
        var sun=RenderSettings.sun?RenderSettings.sun.transform.forward:Vector3.down;
        foreach(var (kind,length,origin) in vol.Lit().Where(x=>x.kind==0).Take(2))
        {
            var aim=origin+sun*(length-1);
            var side=Vector3.Cross(Vector3.up,new Vector3(sun.x,0,sun.z)).normalized;
            foreach(float sign in new[]{1f,-1f})
            {
                if(!UnityEngine.AI.NavMesh.SamplePosition(aim+side*sign*9,out var hit,2,UnityEngine.AI.NavMesh.AllAreas))continue;
                if(Physics.Linecast(hit.position+Vector3.up*1.6f,aim+Vector3.up*2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                stands.Add(($"court{stands.Count}",hit.position,aim+Vector3.up*2.5f));break;
            }
        }
        // A roofed hall with a fallen-in ceiling (R25.6): from across the hall, looking at the light coming down.
        bool ownWalls=w.Biome && !string.IsNullOrEmpty(w.Biome.architecture);int breaches=0,open=0;
        for(int i=0;i<plan.rooms.Count && i<rooms.Count;i++)
        {
            if(!rooms[i] || !KistaWorld.RoofBreach(plan,i,ownWalls,out var hole,out var gap))continue;
            breaches++;
            var t=rooms[i];var r=plan.rooms[i];
            // Nothing stands over the breach: the sky is seen from below it, along the sun and straight up.
            var above=t.TransformPoint(hole+Vector3.up*.6f);
            if(!Physics.Raycast(above,-sun,80,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !Physics.Raycast(above,Vector3.up,80,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))open++;
            if(breaches>1)continue;
            var back=new Vector3(-hole.x,0,-hole.z);if(back.sqrMagnitude<1)back=Vector3.back;back.Normalize();
            var stand=new Vector3(Mathf.Clamp(hole.x+back.x*8,-r.width/2+2,r.width/2-2),0,Mathf.Clamp(hole.z+back.z*8,-r.length/2+2,r.length/2-2));
            Data($"seed {seed} room {i} ({r.theme}, plan depth {r.depth:F2}, shade {w.RoomShade(i):F2}): roof breach {gap.x*2:F1} m by {gap.y*2:F1} m at {hole.x:F1}, {hole.z:F1} of a {r.width:F0} by {r.length:F0} m hall {r.height:F1} m high");
            // Looking at the middle of the beam: from the breach, half way down along the sun.
            stands.Add(("breach",t.TransformPoint(stand),t.TransformPoint(hole)+sun*(r.height*.5f/Mathf.Max(.2f,-sun.y))));
        }
        if(tier==2)Ok(open==breaches,$"seed {seed}: every roof breach is open to the sky ({open} of {breaches} roofed outer halls with a fallen ceiling)");
        if(plan.boss>=0 && plan.boss<rooms.Count && rooms[plan.boss])
        {
            var t=rooms[plan.boss];var r=plan.rooms[plan.boss];
            stands.Add(("throne",t.position-t.forward*(r.length*.4f)+t.right*3,t.TransformPoint(new Vector3(0,5,8))));
        }
        foreach(var (name,feet,look) in stands)
        {
            var flat=look-feet;flat.y=0;
            Put(feet+Vector3.up*.1f,Quaternion.LookRotation(flat).eulerAngles.y);cc.enabled=false;
            yield return null;
            var to=look-view.position;view.localRotation=Quaternion.Euler(Mathf.Atan2(-to.y,new Vector2(to.x,to.z).magnitude)*Mathf.Rad2Deg,0,0);
            foreach(var _ in Wait(2.5f))yield return null;
            float off=Seen(false,$"shaft-seed{seed}-tier{tier}-{name}-off"),offCentre=centre,on=Seen(true,$"shaft-seed{seed}-tier{tier}-{name}-on");
            float rim=(on*960*540-centre*288*162)/(960*540-288*162),rimOff=(off*960*540-offCentre*288*162)/(960*540-288*162);
            Data($"seed {seed} shaft view {name} at tier {tier} ({(vol.Marching?"ray-marched":"geometry")}): {vol.ShaftsLit} shafts lit, {vol.Glows} lights; view mean {off:F4} off, {on:F4} on ({on-off:+0.0000;-0.0000}); centre of view {offCentre:F4} off, {centre:F4} on ({centre-offCentre:+0.0000;-0.0000}); the rest of the view {rimOff:F4} off, {rim:F4} on ({rim-rimOff:+0.0000;-0.0000})");
            // A shaft, not a fog (R25.6, R25.10): the light in the air shows where the shaft is aimed at, and the view round
            // it is not greyed over. (The ray-marched tier once added 0.13 to the whole of an open court: an even haze.)
            if(name=="breach")Ok(vol.Lit().Any(x=>x.kind==3),$"seed {seed} breach at tier {tier}: the shaft through the fallen roof is lit at 13:00");
            if(tier==2)shaftRim[$"{seed} {name}"]=rim-rimOff;
            else if(name!="throne" && name!="breach" && shaftRim.TryGetValue($"{seed} {name}",out float cone))Ok(rim-rimOff-cone<=.03f,$"seed {seed} {name} at tier {tier}: the march leaves open air clear (outside the centre of view it adds {rim-rimOff-cone:F4} over the shaft cones' own {cone:F4}, at most 0.03)");
            Ok(centre-offCentre>=(name=="throne"?.004f:.012f) && centre-offCentre>rim-rimOff,$"seed {seed} {name} at tier {tier}: the shaft shows where it stands (centre of view brightens by {centre-offCentre:F4}, more than the rest of the view's {rim-rimOff:F4})");
            view.localRotation=Quaternion.identity;
        }
        cc.enabled=true;tune.quality=-1;WorldMood.ForceHour=-1;WorldMood.BlendSeconds=2.2f;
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
        var amb=new float[n];var seen=new float[n];var place=new float[n];var shade=new float[n];var moods=new string[n];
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
            amb[k]=Lum(RenderSettings.ambientSkyColor);shade[k]=mood.Shade;moods[k]=mood.Place;
            w.LightAt(pos+Vector3.up*.9f,out var s);
            int near=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l=>l.isActiveAndEnabled && l.type!=LightType.Directional && l.name!="NearSight" && l.intensity>.05f && (l.transform.position-pos).sqrMagnitude<20*20);
            Data($"seed {seed} gradient stop {k+1:00} (row {k/GradCols+1}, column {k%GradCols+1}) at {d:F0} m{(clear?"":" (eye in stone)")}: {mood.Place}, {(s.room>=0?$"room {s.room}":$"passage {s.from}->{s.to}")}, light depth {s.depth:F2}, shade {mood.Shade:F2}, sky {mood.Sky:F2}; view mean {seen[k]:F3}, light of the place {place[k]:F3} (fires and lamps off, less its brightest tenth), ambient {amb[k]:F4}, key light {(RenderSettings.sun?RenderSettings.sun.intensity:0):F3}, fog density {RenderSettings.fogDensity:F4}; {near} fires and lamps lit within 20 m");
        }
        sheet.Apply();
        Directory.CreateDirectory("Logs/LightCheck");
        File.WriteAllBytes($"Logs/LightCheck/gradient-seed{seed}.png",sheet.EncodeToPNG());
        Object.Destroy(sheet);Object.Destroy(tile);rt.Release();
        // No reversal on the way in, and the darkening spread over the route.
        int rises=0,lighter=0;float worstRise=0,biggest=0,blueRise=0;int biggestAt=0;
        float whole=Mathf.Log(Mathf.Max(1e-5f,amb[0])/Mathf.Max(1e-5f,amb.Min()));
        for(int k=1;k<n;k++)
        {
            float rise=amb[k]/Mathf.Max(1e-5f,amb[k-1])-1;
            // The boss approach turns from the deep's red to a cold blue: a change of colour that reads a little brighter,
            // under the same full shade. It is bounded on its own; everywhere else the light only falls.
            if(moods[k]=="throne")blueRise=Mathf.Max(blueRise,amb[k]/Mathf.Max(1e-5f,amb.Take(k).Min())-1);
            else{if(rise>.05f)rises++;worstRise=Mathf.Max(worstRise,rise);}
            if(shade[k]<shade[k-1]-.02f)lighter++;
            float step=Mathf.Log(Mathf.Max(1e-5f,amb[k-1])/Mathf.Max(1e-5f,amb[k]));
            if(step>biggest){biggest=step;biggestAt=k;}
        }
        int steps=Enumerable.Range(1,n-1).Count(k=>Mathf.Log(Mathf.Max(1e-5f,amb[k-1])/Mathf.Max(1e-5f,amb[k]))>whole*.05f);
        Data($"seed {seed} gradient: ambient {string.Join(" ",amb.Select(a=>a.ToString("F3")))}");
        Data($"seed {seed} gradient: shade {string.Join(" ",shade.Select(a=>a.ToString("F2")))}");
        Data($"seed {seed} gradient: light of the place as rendered {string.Join(" ",place.Select(a=>a.ToString("F3")))}");
        Data($"seed {seed} gradient: view mean {string.Join(" ",seen.Select(a=>a.ToString("F3")))}");
        Ok(rises==0 && lighter==0 && blueRise<=.2f,$"seed {seed} gradient: the light of the place never comes back up on the way in ({rises} rises over 5% between stops, largest {worstRise*100:F1}%; the shade falls back at {lighter} stops; the boss approach's cold blue reads {blueRise*100:F0}% over the darkest red before it, at most 20%)");
        Ok(whole>0 && biggest<=whole*.5f && steps>=4,$"seed {seed} gradient: the darkness arrives over the route, not at one doorway: the largest step between two stops ({total/(n-1):F0} m apart) carries {(whole>0?biggest/whole*100:0):F0}% of the whole darkening (stop {biggestAt} to {biggestAt+1}; at most 50%), and {steps} of the {n-1} steps each carry over 5% of it (at least 4)");
        cc.enabled=true;WorldMood.ForceHour=-1;WorldMood.BlendSeconds=2.2f;
    }
}
