using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Every solid thing takes part in the light: it throws a shadow, shadows fall on it, and its side away from the light is dark.
//   -executeMethod ShadowCheck.Prefabs                                        every prefab the game loads (seconds, no play)
//   -executeMethod ShadowCheck.Run -place kista,hollow,cathedral,camp,guild,throne [-shadowShots <folder>] [-shadowCost]
//        plays those places in turn: every renderer in it, the lights that cast, a body between a fire and the eye, and with
//        -shadowCost the frame time by number of lights casting
// Prints "SHADOW results N checks, M failures". A new solid thing that throws no shadow fails here by name; if it is truly
// not solid (a glow, a mark on the floor), name it in Excused with the reason.
[InitializeOnLoad]
public static class ShadowCheck
{
    const string Key="Dungeon.ShadowCheck";
    // Not solid, though drawn like something that is. Part of an object's or a parent's name, and why.
    static readonly (string part,string why)[] Excused=
    {
        ("FirstPersonViewModel","the bearer's own view of the hands: the body behind it throws the shadow"),
        ("Gaze","glowing eyes"),("Ember","glowing embers"),("Edge","light along a blade"),("Flame","fire"),("Focus","a crystal of light"),
        ("Coals","glowing coals"),("ShardPickup","a shard of light"),("Shade","the king's phantom"),("Outer ground","the far ground, under everything"),("Approach hills","the far hills, nothing stands behind them"),("Husk","the dark behind the throne hall's walls"),
    };
    static int count,errors,frame=-1;
    static IEnumerator<object> job;
    static ShadowCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"SHADOW ok ":"SHADOW FAIL ")+what);}
    static void Note(string s)=>Debug.Log("SHADOW note "+s);
    static string Arg(string name,string other=""){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static bool Has(string name)=>Array.IndexOf(Environment.GetCommandLineArgs(),name)>=0;

    // ---- What is wrong with a renderer ("" nothing: it is sound, or not solid).
    // Materials that are not solid, or whose shadows are laid in another way.
    static readonly (string part,string why)[] ExcusedInk=
    {
        ("Hall stone","the throne hall's own stones: their shadows are in its measured light"),("ClutterFlame","a candle's flame"),("Royal Heart","a stone lit from inside"),
        ("Slag","glowing slag"),("Furnace","the fire inside the Colossus"),("Molten","glowing metal"),("Immured_Lava","the fire in the Immured, laid over its own solid body"),
    };
    static bool Lit(Material m)=>m && m.renderQueue<=2500 && !ExcusedInk.Any(x=>m.name.Contains(x.part)) && !m.shader.name.Contains("ForgeSlag") && m.shader && !m.shader.name.Contains("Unlit") && !m.shader.name.StartsWith("Sprites/") && !m.shader.name.StartsWith("Hidden/") && !m.shader.name.StartsWith("Skybox") && !m.shader.name.Contains("TextMeshPro");
    // By the pass's own tag: a material's FindPass answers no for a shader that has not been drawn yet.
    static readonly Dictionary<Shader,bool> casts=new();
    static bool Casts(Material m)
    {
        if(casts.TryGetValue(m.shader,out bool yes))return yes;
        var mode=new ShaderTagId("LightMode");var want=new ShaderTagId("ShadowCaster");
        for(int s=0;s<m.shader.subshaderCount && !yes;s++)for(int i=0;i<m.shader.GetPassCountInSubshader(s) && !yes;i++)yes=m.shader.FindPassTagValue(s,i,mode)==want;
        return casts[m.shader]=yes;
    }
    public static string Fault(Renderer r)
    {
        if(!(r is MeshRenderer || r is SkinnedMeshRenderer) || r.GetComponent<TextMesh>())return "";
        var mesh=r is SkinnedMeshRenderer s?s.sharedMesh:r.GetComponent<MeshFilter>()?.sharedMesh;
        if(!mesh)return "";
        var solid=r.sharedMaterials.Where(Lit).ToArray();
        if(solid.Length==0)return "";
        var size=Vector3.Scale(mesh.bounds.size,r.transform.lossyScale);
        float thin=Mathf.Min(Mathf.Abs(size.x),Mathf.Abs(size.y),Mathf.Abs(size.z)),wide=Mathf.Max(Mathf.Abs(size.x),Mathf.Abs(size.y),Mathf.Abs(size.z));
        bool mark=thin<.025f && r is MeshRenderer;   // a stain, a puddle, a painted sign: nothing stands up from it
        for(var t=r.transform;t;t=t.parent)foreach(var x in Excused)if(t.name.Contains(x.part))return "";
        var bad=new List<string>();
        if(!mark && wide>.06f)
        {
            if(r.shadowCastingMode==ShadowCastingMode.Off)bad.Add("throws no shadow");
            else if(solid.Any(m=>!Casts(m)))bad.Add("its shader "+solid.First(m=>!Casts(m)).shader.name+" has no shadow pass");
            else if(solid.Any(m=>!m.GetShaderPassEnabled("ShadowCaster")))bad.Add("its material has the shadow pass switched off");
        }
        if(!r.receiveShadows || solid.Any(m=>m.IsKeywordEnabled("_RECEIVE_SHADOWS_OFF")))bad.Add("no shadow falls on it");
        return string.Join(" and ",bad);
    }
    static string PathOf(Transform t){var s=t.name;for(t=t.parent;t;t=t.parent)s=t.name+"/"+s;return s;}
    static void Census(IEnumerable<Renderer> all,string where)
    {
        var bad=new Dictionary<string,int>();int seen=0,soft=0;
        foreach(var r in all)
        {
            seen++;
            if(r is ParticleSystemRenderer or LineRenderer or TrailRenderer)
            {
                // Fire and smoke are not solid: a flame that throws a shadow puts out its own light.
                if(r.shadowCastingMode!=ShadowCastingMode.Off){soft++;var k="fire, smoke or a trail throws a shadow: "+string.Join("/",PathOf(r.transform).Split('/').TakeLast(3));bad[k]=bad.TryGetValue(k,out int n)?n+1:1;}
                continue;
            }
            var f=Fault(r);if(f=="")continue;
            var key=f+": "+string.Join("/",PathOf(r.transform).Split('/').TakeLast(3))+" ("+string.Join(",",r.sharedMaterials.Where(m=>m).Select(m=>m.name).Distinct())+")";
            bad[key]=bad.TryGetValue(key,out int c)?c+1:1;
        }
        foreach(var b in bad.OrderByDescending(b=>b.Value).Take(80))Note($"{where} x{b.Value} {b.Key}");
        Ok(seen>0 && bad.Count==0,$"{where}: {seen} renderers looked at, every solid one throws and takes shadows and no fire does ({bad.Count} kinds do not)");
    }
    public static void Prefabs()
    {
        count=errors=0;
        Kit();
        Debug.Log($"SHADOW results {count} checks, {errors} failures");
        if(Application.isBatchMode)EditorApplication.Exit(errors>0?1:0);
    }
    static void Kit()
    {
        var paths=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources"}).Select(AssetDatabase.GUIDToAssetPath).ToList();
        var all=new List<Renderer>();
        foreach(var p in paths){var o=AssetDatabase.LoadAssetAtPath<GameObject>(p);if(o)all.AddRange(o.GetComponentsInChildren<Renderer>(true));}
        Note($"{paths.Count} prefabs");
        Census(all,"prefabs");
    }

    // The throne hall's measured surroundings (the picture its polished stones mirror), as 24 directions, four to a face, in
    // the hall's own axes: the numbers ThroneHall.cs lights bodies with. Prints them, then takes ThroneHallLook's pictures.
    public static void Around()
    {
        var cube=(Cubemap)ThroneHallKit.Live.stone.GetTexture("_Round");int n=cube.width;
        Note($"around: {cube.name} {n} px {cube.format}, {cube.mipmapCount} mips");
        int mip=0;while((n>>mip)>64)mip++;n>>=mip;
        var ways=new List<string>();var fires=new List<string>();var windows=new List<string>();
        for(int f=0;f<6;f++)
        {
            var ask=AsyncGPUReadback.Request(cube,mip,0,n,0,n,f,1,TextureFormat.RGBAFloat);ask.WaitForCompletion();var px=ask.GetData<Vector4>();
            for(int q=0;q<4;q++)
            {
                double r=0,g=0,all=0;Vector3 way=Vector3.zero;int h=n/2;
                for(int y=0;y<h;y++)for(int x=0;x<h;x++)
                {
                    int X=x+(q&1)*h,Y=y+(q>>1)*h;float u=2*(X+.5f)/n-1,v=2*(Y+.5f)/n-1;
                    var d=f switch{0=>new Vector3(1,-v,-u),1=>new Vector3(-1,-v,u),2=>new Vector3(u,1,v),3=>new Vector3(u,-1,-v),4=>new Vector3(u,-v,1),_=>new Vector3(-u,-v,-1)};
                    double w=1/System.Math.Pow(1+u*u+v*v,1.5);var p=px[Y*n+X];r+=p.x*w;g+=p.y*w;all+=w;way+=d.normalized*(float)w;
                }
                way.Normalize();ways.Add($"new({way.x:0.###}f,{way.y:0.###}f,{way.z:0.###}f)");fires.Add($"{r/all:0.#####}f");windows.Add($"{g/all:0.#####}f");
            }
        }
        Note("around ways "+string.Join(",",ways));Note("around fires "+string.Join(",",fires));Note("around windows "+string.Join(",",windows));
        ThroneHallLook.Shoot();
    }

    // ---- In play.
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        string place=Arg("-place","kista").Split(',')[0];
        SessionState.SetInt("Kista.Seed",3);
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/"+Scene(place)+".unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static string Scene(string place)=>place=="camp"?"CampScene":place=="guild"?"GuildScene":"DungeonScene";
    static void Tick()
    {
        if(!EditorApplication.isPlaying || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(job==null)
        {
            var folder=Path.Combine(Path.GetTempPath(),"DungeonShadowCheck");Directory.CreateDirectory(folder);
            SaveVault.FolderOverride=folder;SaveVault.Enabled=false;
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.SetInt("Kista.Force",-1);SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"SHADOW results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    const int W=1280,H=720;
    static Camera eye;static RenderTexture sheet;static Texture2D page;static string shots;
    static Color[] Take(string name=null)
    {
        eye.targetTexture=sheet;eye.Render();
        RenderTexture.active=sheet;page.ReadPixels(new Rect(0,0,W,H),0,0);page.Apply();RenderTexture.active=null;
        if(name!=null && shots!="")File.WriteAllBytes(Path.Combine(shots,name+".png"),page.EncodeToPNG());
        return page.GetPixels();
    }
    // By its brightest colour: the red fires of the deep would count for nothing by the eye's own weights.
    static float Lum(Color c)=>Mathf.Max(c.r,c.g,c.b);
    static bool[] covered;
    // The mean brightness of a body's own pixels from where the eye is.
    static float Of(Renderer[] body,out int pixels)
    {
        var plain=Take();
        var ink=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(1,0,1)};
        var old=body.Select(r=>r.sharedMaterials).ToArray();
        foreach(var r in body)r.sharedMaterials=r.sharedMaterials.Select(_=>ink).ToArray();
        var data=eye.GetUniversalAdditionalCameraData();bool post=data.renderPostProcessing,fog=RenderSettings.fog;data.renderPostProcessing=false;RenderSettings.fog=false;
        var mask=Take();data.renderPostProcessing=post;RenderSettings.fog=fog;
        for(int i=0;i<body.Length;i++)body[i].sharedMaterials=old[i];
        Object.DestroyImmediate(ink);
        float sum=0;pixels=0;covered=new bool[mask.Length];
        for(int i=0;i<mask.Length;i++)if(mask[i].r>.8f && mask[i].b>.8f && mask[i].g<.25f){sum+=Lum(plain[i]);pixels++;covered[i]=true;}
        return pixels>0?sum/pixels:0;
    }
    static void Look(Vector3 from,Vector3 at){eye.transform.position=from;eye.transform.LookAt(at);}
    static IEnumerator<object> Play()
    {
        shots=Arg("-shadowShots");if(shots!="")Directory.CreateDirectory(shots);
        Kit();
        var places=Arg("-place","kista").Split(',');
        for(int i=0;i<places.Length;i++)
        {
            SessionState.SetInt("Kista.Seed",places[i] is "hollow" or "cathedral"?7:3);SessionState.SetInt("Kista.Force",places[i] is "hollow" or "cathedral"?2:-1);
            if(i>0){Time.captureFramerate=0;SceneManager.LoadScene(Scene(places[i]));foreach(var _ in TrialWait.Frames(10))yield return null;}
            var one=Place(places[i]);while(one.MoveNext())yield return null;
        }
    }
    static IEnumerator<object> Place(string place)
    {
        Time.captureFramerate=30;WorldMood.ForceHour=13;
        bool dungeon=place is "kista" or "hollow" or "cathedral";
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<PlayerAttack>() && (!dungeon || KistaWorld.Live && KistaWorld.Live.Rooms.Length>0),120f))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();
        Ok(me,"a player in "+place);if(!me)yield break;
        KistaWorld w=KistaWorld.Live;IronColossus boss=null;
        if(place is "hollow" or "cathedral")
        {
            var root=w.transform.parent;var at=w.transform.position;Object.DestroyImmediate(w.gameObject);
            w=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>(place=="hollow"?"World/Hollowdeep":"World/Cathedral"));
            foreach(var _ in TrialWait.Frames(4))yield return null;
            for(int i=0;i<180 && w.plan.boss<0;i++){if(w.plan.day<3 && i%20==1)w.Grow();yield return null;}
            boss=w.Colossus;
        }
        foreach(var _ in TrialWait.Frames(60))yield return null;
        me.GetComponent<Health>().ConfigureState(90000,90000,false);
        GameSettings.ResetAll();
        Census(Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(r=>r.enabled),place);
        // By night outside: it is the fires that are looked at.
        WorldMood.ForceHour=23;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!boss || m!=boss.Brain)Object.DestroyImmediate(m.gameObject);
        foreach(var h in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))h.enabled=false;
        var lamps=Object.FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None).ToList();
        foreach(var g in lamps.GroupBy(l=>$"{l.name} {l.type} range {l.range:0.#}"))Note($"light {g.Key}: {g.Count()}, intensity {g.Max(l=>l.intensity):0.##}, casting {g.Count(l=>l.shadows!=LightShadows.None)}");
        eye=new GameObject("Shadow eye").AddComponent<Camera>();eye.CopyFrom(Camera.main);eye.enabled=false;eye.fieldOfView=60;eye.cullingMask=~0;
        eye.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        sheet=new RenderTexture(W,H,24);page=new Texture2D(W,H,TextureFormat.RGB24,false);
        Camera.main.cullingMask=0;   // the player's own view draws nothing while this looks
        // The fires to stand by: real, lit, fixed, on open floor.
        var stands=new List<(Light fire,Vector3 stand,Vector3 away)>();
        var cc=me.GetComponent<CharacterController>();int tried=0,asleep=0,walled=0,outshone=0;
        foreach(var l in lamps.Where(l=>l && l.type==LightType.Point && (l.range>=7 && l.intensity>1 || l.name=="Embers") && !ShadowBudget.Fill.Contains(l) && !l.GetComponentInParent<Health>(true) && !l.GetComponentInParent<ThroneHall>(true) && !PathOf(l.transform).Contains("Throne/FireCup")).OrderBy(l=>l.transform.position.x*7.3f+l.transform.position.z).ToList())
        {
            if(stands.Count>=3 || tried>40)break;
            if(!l || stands.Any(s=>(s.fire.transform.position-l.transform.position).magnitude<9))continue;
            // Rooms far from everyone are asleep: go there.
            tried++;cc.enabled=false;me.transform.position=l.transform.position+Vector3.down*.8f;Camera.main.transform.position=me.transform.position+Vector3.up*1.6f;
            foreach(var _ in TrialWait.Frames(12))yield return null;
            if(!l || !l.isActiveAndEnabled || l.range<7 || l.intensity<1 || ThroneHall.Lends || l.name=="Embers" && WorldMood.Dying(l.transform.position.z)){if(asleep++%7==0)Note($"out (in the hall: {ThroneHall.Lends}): {(l?$"{PathOf(l.transform)} on {l.isActiveAndEnabled} range {l.range} power {l.intensity}, me {(me.transform.position-l.transform.position).magnitude:0.0} m off":"gone")}");continue;}
            me.transform.position+=Vector3.up*30;Physics.SyncTransforms();walled++;
            // How much of another light there is.
            float Gives(Light o,Vector3 at)=>o.isActiveAndEnabled && o.type==LightType.Point && o.range>(o.transform.position-at).magnitude?o.intensity*o.color.maxColorComponent/Mathf.Max(.5f,(o.transform.position-at).sqrMagnitude):0;
            var near=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(o=>o!=l && !o.GetComponentInParent<Health>()).ToArray();
            for(int a=0;a<16;a++)
            {
                var d=Quaternion.Euler(0,a*22.5f,0)*Vector3.forward;var from=l.transform.position;
                if(Physics.SphereCast(from+d*.9f,.3f,d,out _,5.2f,~0,QueryTriggerInteraction.Ignore))continue;
                if(!Physics.Raycast(from+d*2.6f,Vector3.down,out var ground,9,~0,QueryTriggerInteraction.Ignore) || !Physics.Raycast(from+d*4.6f,Vector3.down,out var g2,9,~0,QueryTriggerInteraction.Ignore) || Mathf.Abs(g2.point.y-ground.point.y)>.3f)continue;
                var mid=ground.point+Vector3.up;
                // Both places it is looked at from have to be open too.
                var beside=Vector3.Cross(Vector3.up,d);
                if(Physics.Linecast(mid,ground.point+d*4.6f+beside*.9f+Vector3.up*2.2f,~0,QueryTriggerInteraction.Ignore) || Physics.Linecast(mid,ground.point-d*1.6f+beside*4.6f+Vector3.up*2.2f,~0,QueryTriggerInteraction.Ignore))continue;
                if(l.transform.position.y-ground.point.y>3.2f)continue;   // a lamp overhead lights both sides alike
                if(near.Sum(o=>Gives(o,mid))>Gives(l,mid)*.6f){outshone++;continue;}
                stands.Add((l,ground.point,d));walled--;break;
            }
        }
        Note($"{tried} fires tried: {asleep} out, {walled} without room, {outshone} spots with as much other light");
        if(dungeon)Ok(stands.Count>0,$"{stands.Count} fires with room to stand by");
        else foreach(var _ in Yard(place,me,cc))yield return null;
        var kinds=place=="cathedral"?new[]{"World/Cathedral/Creatures/Penitent","World/Cathedral/Creatures/Relicback","World/Cathedral/Creatures/Immured"}:place=="hollow"?new[]{"World/Hollowdeep/Creatures/Sentinel","World/Hollowdeep/Creatures/Deepcrawler","World/Hollowdeep/Creatures/Crystalback"}:new[]{"Hunt/Brute","Hunt/Hound","Hunt/Scavenger"};
        for(int n=0;n<stands.Count;n++)
        {
            var (fire,stand,away)=stands[n];
            // Under the open sky the sun or the moon outshines a fire: then it is that light the body turns its back to.
            var sun=RenderSettings.sun;me.transform.position=stand;Camera.main.transform.position=stand+Vector3.up*1.6f;
            foreach(var _ in TrialWait.Frames(40))yield return null;
            Physics.SyncTransforms();
            bool open=place!="guild" && sun && sun.intensity>.3f && !Physics.Raycast(stand+away*.8f+Vector3.up*2,-sun.transform.forward,80,~0,QueryTriggerInteraction.Ignore);
            if(open)
            {
                var from=Vector3.ProjectOnPlane(sun.transform.forward,Vector3.up).normalized;var beside=Vector3.Cross(Vector3.up,from);var mid=stand+Vector3.up;
                bool Free(Vector3 to)=>!Physics.Linecast(mid,to,~0,QueryTriggerInteraction.Ignore);
                if(!Free(stand+from*4.6f+beside*.9f+Vector3.up*2.2f) || !Free(stand-from*4.6f+beside*.9f+Vector3.up*2.2f)){Note($"{place}: no room to look along the sun by {fire.name}");continue;}
                away=from;fire=sun;
            }
            var side=Vector3.Cross(Vector3.up,away);
            cc.enabled=false;me.transform.SetPositionAndRotation(stand+away*6+side*1.5f,Quaternion.LookRotation(-away));
            GameObject body=null;Renderer[] skin;string who;
            if(n==2){who="player";me.transform.SetPositionAndRotation(stand+Vector3.up*.1f,Quaternion.LookRotation(away));Physics.SyncTransforms();cc.enabled=true;me.GetComponent<ThirdPersonAnimationTest>()?.SetThirdPerson(true);}
            else
            {
                var def=Resources.Load<MonsterDefinition>(kinds[n]);who=def.name;
                body=Object.Instantiate(def.prefab,stand,Quaternion.LookRotation(away));
                foreach(var b in body.GetComponentsInChildren<MonoBehaviour>())b.enabled=false;
                foreach(var b in body.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>())b.enabled=false;
            }
            // The lights that cast are chosen by the player's own view, from a list read again once a second of real time.
            float lift=0;if(!body){cc.enabled=false;yield return null;yield return null;lift=Lift(me);}
            int read=LightRoster.Stamp;double by=EditorApplication.timeSinceStartup+4;
            for(int f=0;f<75 || LightRoster.Stamp<read+2 && EditorApplication.timeSinceStartup<by;f++){if(!body)me.transform.position=stand+Vector3.up*lift;/* nothing carries them off */Camera.main.transform.position=stand+away*4+Vector3.up*1.7f;Camera.main.transform.LookAt(stand+Vector3.up);yield return null;}
            skin=(body?body:me.gameObject).GetComponentsInChildren<Renderer>().Where(r=>(r is SkinnedMeshRenderer || r is MeshRenderer) && r.enabled && !PathOf(r.transform).Contains("FirstPersonViewModel")).ToArray();
            var box=skin[0].bounds;foreach(var r in skin)box.Encapsulate(r.bounds);
            float tall=Mathf.Max(1.2f,box.size.y);
            // From the dark side: the body stands between the eye and the fire.
            Look(stand+away*(2.2f+tall)+side*.9f+Vector3.up*(tall*.75f+.5f),stand+Vector3.up*tall*.4f);
            var with=Take($"{place}{n}-{who}-front");float front=Of(skin,out int fp);
            // The same picture without the body: what is brighter there, beside where it stood, was in its shadow.
            foreach(var r in skin)r.forceRenderingOff=true;
            var none=Take();foreach(var r in skin)r.forceRenderingOff=false;
            int fell=0;for(int i=0;i<with.Length;i++)if(!covered[i] && Lum(none[i])>.03f && Lum(with[i])<Lum(none[i])*.85f)fell++;
            if(fell<with.Length*.004f)Note($"faint: {fire.name} at {fire.transform.position}, body at {stand}, strength {fire.shadowStrength:0.00}, near {fire.shadowNearPlane}, power {fire.intensity:0.0}, tier {fire.GetComponent<UniversalAdditionalLightData>()?.additionalLightsShadowResolutionTier}, atlas {GameSettings.Pipeline.additionalLightsShadowmapResolution}; casting: "+string.Join(", ",Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.isActiveAndEnabled && l.shadows!=LightShadows.None).Select(l=>$"{l.name} {(l.transform.position-stand).magnitude:0.0} m {l.shadowStrength:0.00}")));
            Look(open?stand-away*(2.2f+tall)+side*.9f+Vector3.up*(tall*.75f+.5f):stand-away*1.6f+side*(2.2f+tall)+Vector3.up*(tall*.75f+.5f),stand+Vector3.up*tall*.4f);
            Take($"{place}{n}-{who}-side");float back=Of(skin,out int bp);
            Note($"{place} {who} by {fire.name}: facing the eye {front:0.000} ({fp} px), lit side {back:0.000} ({bp} px), floor in its shadow {100f*fell/with.Length:0.0}% of the picture; {ShadowBudget.Casting} lights cast, this one {fire.shadows}");
            Ok(fell>with.Length*.004f,$"{place}: the {who} by the {fire.name} throws a shadow the eye can see");
            // What is low down is lit from above on both sides; there the difference is less.
            if(fp<1500 || bp<1500)Note($"{place} {who}: something stands before the eye, its two sides are not compared");
            else Ok(front<back*(open || box.size.y<1.5f?1:.8f)   /* under the sky the campfire burns on its dark side */,$"{place}: the {who}'s side away from the fire is darker ({front:0.000} against {back:0.000})");
            if(body)Object.DestroyImmediate(body);else me.GetComponent<ThirdPersonAnimationTest>()?.SetThirdPerson(false);
        }
        if(boss)
        {
            var hall=w.Rooms[w.plan.boss];
            me.transform.position=hall.TransformPoint(0,.1f,-8);boss.Wake(me.GetComponent<Health>());
            foreach(var _ in TrialWait.Until(()=>boss.Now==IronColossus.Phase.Fighting,10f))yield return null;
            boss.Puppet=true;
            var to=me.transform.position-boss.transform.position;to.y=0;to.Normalize();
            Camera.main.transform.position=boss.transform.position+to*9+Vector3.up*1.7f;
            foreach(var _ in TrialWait.Frames(60))yield return null;
            to=boss.transform.forward;var skin=boss.GetComponentsInChildren<Renderer>().Where(r=>(r is SkinnedMeshRenderer || r is MeshRenderer) && r.enabled).ToArray();
            foreach(var (name,d) in new[]{("front",to),("side",boss.transform.right),("back",-to)})
            {
                Camera.main.transform.position=boss.transform.position+d*9+Vector3.up*1.7f;Camera.main.transform.LookAt(boss.transform.position+Vector3.up*4);
                yield return null;yield return null;
                Look(boss.transform.position+d*12+Vector3.up*3,boss.transform.position+Vector3.up*3.4f);Take("hollow-Colossus-"+name);
                Note($"Colossus {name}: {Of(skin,out int px):0.000} ({px} px), {ShadowBudget.Casting} lights cast");
            }
        }
        if(Has("-shadowCost") && stands.Count>0)foreach(var _ in Cost(stands))yield return null;
        // The place as it is seen on the way in.
        WorldMood.ForceHour=-1;Time.captureFramerate=0;
    }
    // How far the soles are below the player's own origin.
    static float Lift(PlayerAttack me)
    {
        var skin=me.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled && !PathOf(r.transform).Contains("FirstPersonViewModel")).ToArray();
        return skin.Length==0?0:Mathf.Clamp(me.transform.position.y-skin.Min(r=>r.bounds.min.y),0,1.5f);
    }
    // The camp and the guild are small and full: the player is looked at from fixed places in them, day and night.
    static IEnumerable<object> Yard(string place,PlayerAttack me,CharacterController cc)
    {
        var views=new List<(string name,Vector3 stand,Vector3 eye)>();
        if(place=="camp")
        {
            Vector3 fire;
            fire=CampHub.Fire;
            views.Add(("fire-north",fire+new Vector3(.5f,0,1.7f),fire+new Vector3(-1.4f,1.9f,3.4f)));
            views.Add(("fire-west",fire+new Vector3(-1.2f,0,1.2f),fire+new Vector3(1.6f,2,2.6f)));

        }
        else
        {
            views.Add(("shop",new Vector3(-.5f,0,3.4f),new Vector3(.8f,1.9f,6.2f)));
            views.Add(("smith",new Vector3(-3.4f,0,4),new Vector3(-.6f,1.8f,5)));
            views.Add(("door",new Vector3(-.5f,0,1),new Vector3(-1.4f,1.9f,-3.4f)));
            views.Add(("yard",new Vector3(-1.5f,0,-4),new Vector3(1.6f,2.1f,-2.2f)));
        }
        me.GetComponent<ThirdPersonAnimationTest>()?.SetThirdPerson(true);
        foreach(int hour in new[]{13,23})
        {
            WorldMood.ForceHour=hour;
            foreach(var (name,stand,from) in views)
            {
                var at=stand;if(Physics.Raycast(stand+Vector3.up*2,Vector3.down,out var g,4,~0,QueryTriggerInteraction.Ignore) && g.collider.transform.root!=me.transform.root)at.y=g.point.y;
                var facing=Vector3.ProjectOnPlane(from-at,Vector3.up);
                cc.enabled=false;me.transform.position=at;yield return null;yield return null;float lift=Lift(me);
                int read=LightRoster.Stamp;double by=EditorApplication.timeSinceStartup+4;
                for(int f=0;f<75 || LightRoster.Stamp<read+2 && EditorApplication.timeSinceStartup<by;f++)
                {cc.enabled=false;me.transform.SetPositionAndRotation(at+Vector3.up*.05f,Quaternion.LookRotation(facing));me.transform.position+=Vector3.up*lift;Camera.main.transform.position=from;Camera.main.transform.LookAt(at+Vector3.up);yield return null;}
                var skin=me.GetComponentsInChildren<Renderer>().Where(r=>(r is SkinnedMeshRenderer || r is MeshRenderer) && r.enabled && !PathOf(r.transform).Contains("FirstPersonViewModel")).ToArray();
                Look(from,at+Vector3.up*.8f);var with=Take($"{place}-{name}-{hour}");float lum=Of(skin,out int px);
                foreach(var r in skin)r.forceRenderingOff=true;
                var none=Take();foreach(var r in skin)r.forceRenderingOff=false;
                int fell=0;for(int i=0;i<with.Length;i++)if(!covered[i] && Lum(none[i])>.03f && Lum(with[i])<Lum(none[i])*.88f)fell++;
                float whole=0;foreach(var c in none)whole+=Lum(c);
                Note($"{place} {name} at {hour}: the place {whole/none.Length:0.000}, the player {lum:0.000} ({px} px), floor in the player's shadow {100f*fell/with.Length:0.00}%, {ShadowBudget.Casting} lights cast");
                if(px>1500)Ok(fell>with.Length*.001f,$"{place} {name} at {hour}: the player throws a shadow");
            }
        }
        me.GetComponent<ThirdPersonAnimationTest>()?.SetThirdPerson(false);cc.enabled=true;WorldMood.ForceHour=23;
    }
    static IEnumerable<object> Cost(List<(Light fire,Vector3 stand,Vector3 away)> stands)
    {
        var limit=typeof(ShadowBudget).GetField("Limit");
        var steps=limit!=null?new[]{0,2,4,6,8}:new[]{-1};
        var one=new Texture2D(1,1,TextureFormat.RGB24,false);
        foreach(var (fire,stand,away) in stands)
        {
            Camera.main.transform.position=stand+away*4+Vector3.up*1.7f;Look(stand+away*5+Vector3.up*1.7f,stand+Vector3.up);
            var ms=steps.ToDictionary(s=>s,_=>new List<double>());
            for(int round=0;round<6;round++)foreach(int s in steps)
            {
                limit?.SetValue(null,s);
                foreach(var _ in TrialWait.Frames(18))yield return null;
                eye.targetTexture=sheet;
                for(int i=0;i<14;i++)
                {
                    var t=System.Diagnostics.Stopwatch.StartNew();
                    eye.Render();RenderTexture.active=sheet;one.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=null;   // waits for the graphics card
                    if(i>3)ms[s].Add(t.Elapsed.TotalMilliseconds);
                }
            }
            limit?.SetValue(null,-1);
            Note($"cost by {fire.name} at {stand}: "+string.Join("; ",steps.Select(s=>{var v=ms[s].OrderBy(x=>x).ToList();return $"{(s<0?"as set":s+" lights")} {v[v.Count/2]:0.00} ms (95th {v[(int)(v.Count*.95f)]:0.00})";})));
        }
    }
}
