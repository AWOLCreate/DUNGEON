using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Art: a look at every playable place as the player sees it, through the game's own camera (its lighting, fog and
// post effects), from a standing player's eye.   -executeMethod ZoneReview.Run [-shotFolder <dir>]
// Title; the Camp and the Guild hall from the spawn, four ways round; Kista's approach and Hollowdeep's adit four ways
// round, then one look into each kind of room and down the first passages. Writes <folder>/<Place>-<View>.png.
[InitializeOnLoad]
public static class ZoneReview
{
    const string Key="Dungeon.ZoneReview";
    static IEnumerator<object> job;
    static int shots;
    static ZoneReview(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    public static void Run()
    {
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-shotFolder");
        SessionState.SetString(Key+".Folder",at>=0?args[at+1]:"Art/PhaseX/Logs/Zones");
        at=Array.IndexOf(args,"-only");SessionState.SetString(Key+".Only",at>=0?args[at+1]:"");
        EditorSceneManager.OpenScene("Assets/Scenes/TitleScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    // The brazier flame material, kept as an asset so the particle shader ships in the build.  -executeMethod ZoneReview.Flame
    public static void Flame()
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")){name="FlameTongue"};
        m.SetColor("_BaseColor",new Color(2.4f,2.4f,2.4f));
        AssetDatabase.CreateAsset(m,"Assets/Resources/FlameTongue.mat");
        AssetDatabase.SaveAssets();
        Debug.Log("ZONES flame material "+m.shader.name);
        EditorApplication.Exit(0);
    }
    // The depth-tested world text material.  -executeMethod ZoneReview.Text
    public static void Text()
    {
        AssetDatabase.ImportAsset("Assets/Resources/WorldText.shader");
        var sh=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/WorldText.shader");
        var m=new Material(sh){name="WorldText"};
        AssetDatabase.CreateAsset(m,"Assets/Resources/WorldText.mat");
        AssetDatabase.SaveAssets();
        Debug.Log("ZONES text material "+(sh?sh.name:"none")+" supported "+(sh && sh.isSupported));
        EditorApplication.Exit(0);
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);}
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"ZONES done, {shots} shots");
        EditorApplication.Exit(0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerable<object> Load(string scene,string dest)
    {
        if(dest!=null)typeof(DestinationDefinition).GetProperty("Selected").SetValue(null,DestinationDefinition.All().FirstOrDefault(d=>d.id==dest));
        Drop();
        var old=KistaWorld.Live;
        SceneManager.LoadScene(scene);
        for(int i=0;i<900;i++){if(SceneManager.GetActiveScene().name==scene && DungeonParty.Local<PlayerAttack>() && (scene!="DungeonScene" || KistaWorld.Live && KistaWorld.Live!=old && KistaWorld.Live.Rooms.Length>0))break;yield return null;}
        foreach(var _ in Wait(2.5f))yield return null;
    }
    // A copy of the game's camera (its lighting, fog and post effects) stands at the eye and becomes the main camera
    // for a few frames, so everything that turns to face the player (signs, labels, boards) turns to it; then it renders.
    static Camera eye;
    static IEnumerable<object> Shot(string name,Vector3 at,Vector3 look)
    {
        var game=Camera.main;
        if(!game && !eye){Debug.Log("ZONES no camera for "+name);yield break;}
        if(!eye)
        {
            eye=new GameObject("Review eye").AddComponent<Camera>();
            eye.CopyFrom(game);
            var from=game.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            var to=eye.GetUniversalAdditionalCameraData();
            if(from){to.renderPostProcessing=from.renderPostProcessing;to.antialiasing=from.antialiasing;to.volumeLayerMask=from.volumeLayerMask;to.renderShadows=from.renderShadows;}
            eye.fieldOfView=Mathf.Max(game.fieldOfView,60);
            game.tag="Untagged";eye.tag="MainCamera";
        }
        string folder=SessionState.GetString(Key+".Folder","Art/PhaseX/Logs/Zones");Directory.CreateDirectory(folder);
        eye.transform.SetPositionAndRotation(at,Quaternion.LookRotation(look.sqrMagnitude>0?look:Vector3.forward));
        for(int i=0;i<4;i++)yield return null;
        var rt=new RenderTexture(1280,720,24);
        eye.targetTexture=rt;eye.Render();eye.Render();
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();RenderTexture.active=null;
        File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
        // What the view is made of: the objects under a 7x4 grid of rays, nearest first, to name what a picture shows.
        var seen=new List<string>();
        for(int y=0;y<4;y++)for(int x=0;x<7;x++)
            if(Physics.Raycast(eye.ViewportPointToRay(new Vector3((x+.5f)/7,(y+.5f)/4)),out var hit,40,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                var o=hit.collider.transform;string n=o.name+(o.parent?"<"+o.parent.name:"");
                if(!seen.Contains(n))seen.Add(n);
            }
        Debug.Log($"ZONES {name}: {string.Join(", ",seen)}");
        // What glows: renderers in view whose centre draws near white or saturated bright (lamps, flames, stray bright parts).
        var planes=GeometryUtility.CalculateFrustumPlanes(eye);var bright=new List<string>();
        foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if(!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer || !GeometryUtility.TestPlanesAABB(planes,r.bounds))continue;
            var v=eye.WorldToViewportPoint(r.bounds.center);if(v.z<=0 || v.x<0 || v.x>1 || v.y<0 || v.y>1 || v.z>30)continue;
            var px=tex.GetPixel((int)(v.x*1279),(int)(v.y*719));
            if(Mathf.Max(px.r,px.g,px.b)<.85f)continue;
            var o=r.transform;bright.Add($"{o.name}<{(o.parent?o.parent.name:"")} [{(r.sharedMaterial?r.sharedMaterial.name:"none")}] {r.bounds.size.x:0.0}x{r.bounds.size.y:0.0}x{r.bounds.size.z:0.0}");
        }
        if(bright.Count>0)Debug.Log($"ZONES {name} bright: {string.Join(" | ",bright.Distinct().Take(12))}");
        eye.targetTexture=null;Object.Destroy(rt);Object.Destroy(tex);shots++;
    }
    // What the player sees through their own camera, view-model arms and held things included (the review eye hides those).
    static IEnumerable<object> View(string name)
    {
        Drop();
        foreach(var _ in Wait(3))yield return null;
        var game=Camera.main;
        if(!game){Debug.Log("ZONES no player camera for "+name);yield break;}
        string folder=SessionState.GetString(Key+".Folder","Art/PhaseX/Logs/Zones");Directory.CreateDirectory(folder);
        var rt=new RenderTexture(1280,720,24);var keep=game.targetTexture;
        game.targetTexture=rt;game.Render();game.Render();
        var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();RenderTexture.active=null;
        File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
        game.targetTexture=keep;Object.Destroy(rt);Object.Destroy(tex);shots++;
        var arms=Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(r=>r.gameObject.name=="FirstPersonViewModel").ToList();
        foreach(var a in arms)Debug.Log($"ZONES view arms {a.name}: material {a.sharedMaterial?.name} colour {(a.sharedMaterial&&a.sharedMaterial.HasProperty("_BaseColor")?a.sharedMaterial.GetColor("_BaseColor").ToString():"-")} texture {(a.sharedMaterial&&a.sharedMaterial.HasProperty("_BaseMap")?a.sharedMaterial.GetTexture("_BaseMap")?.name:"-")}");
    }
    static void Drop(){if(eye)Object.Destroy(eye.gameObject);eye=null;}
    static IEnumerable<object> Round(string place)
    {
        var me=DungeonParty.Local<PlayerAttack>().transform;
        var stand=me.position+Vector3.up*1.65f;
        var f=Vector3.ProjectOnPlane(me.forward,Vector3.up).normalized;
        string[] ways={"Ahead","Right","Behind","Left"};
        for(int i=0;i<4;i++)foreach(var _ in Shot($"{place}-{ways[i]}",stand,Quaternion.Euler(0,90*i,0)*f-Vector3.up*.08f))yield return null;
    }
    // The halls show what is near the player (rooms out of reach are put away), so the player walks there first.
    static IEnumerable<object> Stand(Vector3 floor,float settle=1.2f)
    {
        var me=DungeonParty.Local<PlayerAttack>();var cc=me.GetComponent<CharacterController>();
        if(cc)cc.enabled=false;me.transform.position=floor+Vector3.up*.05f;if(cc)cc.enabled=true;
        foreach(var _ in Wait(settle))yield return null;
    }
    static IEnumerable<object> Halls(string place)
    {
        var world=KistaWorld.Live;var at=world.transform;
        // One look into each kind of room; where rooms carry no module (Kista), the first ten rooms.
        var picks=world.plan.rooms.Where(r=>!string.IsNullOrEmpty(r.module)).GroupBy(r=>r.module).Select(g=>(g.Key,g.First())).Take(14).ToList();
        if(picks.Count<3)picks=world.plan.rooms.Take(Only=="Kista"?16:10).Select((r,i)=>($"Room{i}-{r.theme}",r)).ToList();
        foreach(var (label,r) in picks)
        {
            // From a corner toward the middle; if a pillar or rock stands there, the first clear spot nearer the middle.
            Vector3 from=default,aim=r.Local(r.width*.15f,1.2f,r.length*.15f);
            foreach(float k in new[]{.38f,.3f,.22f,.14f,.06f,0f})
            {
                from=r.Local(-r.width*k,1.65f,-r.length*k-(k==0?r.length*.3f:0));
                if(!Physics.CheckSphere(at.TransformPoint(from),.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))break;
            }
            foreach(var _ in Stand(at.TransformPoint(from)-Vector3.up*1.65f))yield return null;
            foreach(var _ in Shot($"{place}-Room-{label}",at.TransformPoint(from),at.TransformDirection(aim-from)))yield return null;
            // Room dressing: a close look at the floor clutter nearest the middle of the room.
            if(Only=="Kista")
            {
                var mid=at.TransformPoint(r.center);
                var near=at.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Clutter ") && !RoomClutter.Marks.Any(m=>t.name.EndsWith(m)))
                    .OrderBy(t=>(t.position-mid).sqrMagnitude).FirstOrDefault();
                if(near)
                {
                    var eye=near.position+(mid-near.position).normalized*2.4f+Vector3.up*1.5f;eye.y=near.position.y+1.5f;
                    foreach(var _ in Shot($"{place}-Close-{label}",eye,near.position-eye))yield return null;
                }
            }
        }
        foreach(var (way,i) in world.plan.ways.Take(3).Select((w,i)=>(w,i)))
        {
            if(way.steps.Length<2)continue;
            Vector3 a=way.steps[0]+Vector3.up*1.65f,b=way.steps[Mathf.Min(way.steps.Length-1,3)]+Vector3.up*1.5f;
            foreach(var _ in Stand(at.TransformPoint(way.steps[0])))yield return null;
            foreach(var _ in Shot($"{place}-Passage{i}",at.TransformPoint(a),at.TransformDirection(b-a)))yield return null;
        }
    }
    static string Only=>SessionState.GetString(Key+".Only","");
    static IEnumerator<object> Play()
    {
        foreach(var _ in Wait(3))yield return null;
        var title=Camera.main;
        if(title)foreach(var _ in Shot("Title-Screen",title.transform.position,title.transform.forward))yield return null;
        Drop();
        if(Only=="Title")
        {
            foreach(var _ in View("Title-View"))yield return null;
            var back=TitleBackdrop.Live;
            Debug.Log($"ZONES title backdrop {(back?$"{back.Pieces} pieces, {back.Flames} flames":"missing")}");
            yield break;
        }
        if(Only=="Foundry")
        {
            // The Colossus hall's molten channels, from the floor and from across the hall.
            for(int run=0;run<6;run++)
            {
                foreach(var _ in Load("DungeonScene","hollowdeep"))yield return null;
                var world=KistaWorld.Live;if(!world)continue;var at=world.transform;
                var hall=world.plan.rooms.FirstOrDefault(r=>r.module=="Throne" || r.theme=="Throne");if(hall==null)continue;
                foreach(var _ in Stand(at.TransformPoint(hall.center)+Vector3.up*.1f,2))yield return null;
                var bed=at.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Molten channel");
                if(!bed){Debug.Log("ZONES foundry no channel");continue;}
                var c=bed.position;
                foreach(var _ in Shot("Foundry-Channel-Near",c+bed.right*-2.2f+bed.forward*-6+Vector3.up*1.7f,c+bed.forward*3-(c+bed.right*-2.2f+bed.forward*-6+Vector3.up*1.7f)))yield return null;
                var hallMid=at.TransformPoint(hall.center);
                foreach(var _ in Shot("Foundry-Channel-Far",hallMid+Vector3.up*1.7f-(c-hallMid).normalized*4,c-(hallMid+Vector3.up*1.7f-(c-hallMid).normalized*4)))yield return null;
                yield break;
            }
            yield break;
        }
        if(Only=="Strip")
        {
            // Bright flat things in Hollowdeep, over many layouts: every room is visited (rooms build near the player) and
            // every renderer whose material is unlit or emissive and bright, with one thin side and one long one, is logged.
            int runs=int.TryParse(SessionState.GetString(Key+".Runs","32"),out var n)?n:32;
            var tally=new Dictionary<string,int>();
            for(int run=0;run<runs;run++)
            {
                foreach(var _ in Load("DungeonScene","hollowdeep"))yield return null;
                var world=KistaWorld.Live;if(!world)continue;var at=world.transform;
                foreach(var r in world.plan.rooms)
                {
                    foreach(var _ in Stand(at.TransformPoint(r.center)+Vector3.up*.1f,.25f))yield return null;
                    foreach(var rend in at.GetComponentsInChildren<Renderer>())
                    {
                        if(rend is ParticleSystemRenderer || !rend.enabled || !rend.sharedMaterial)continue;
                        var m=rend.sharedMaterial;var sz=rend.bounds.size;
                        float thin=Mathf.Min(sz.x,Mathf.Min(sz.y,sz.z)),longest=Mathf.Max(sz.x,Mathf.Max(sz.y,sz.z));
                        if(thin>.25f || longest<1f)continue;
                        Color c=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.color;
                        Color e=m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor")?m.GetColor("_EmissionColor"):Color.black;
                        bool unlit=m.shader.name.Contains("Unlit");
                        float glow=Mathf.Max(e.r,Mathf.Max(e.g,e.b)),bright=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
                        if(!(glow>.3f || unlit && bright>.6f))continue;
                        var t=rend.transform;string path=t.name;for(var q=t.parent;q && q!=at;q=q.parent)path=q.name+"/"+path;
                        string key=$"{path} [{m.name} | {m.shader.name}] {sz.x:0.0}x{sz.y:0.0}x{sz.z:0.0}";
                        if(!tally.ContainsKey(key))Debug.Log($"ZONES strip run {run} room {r.id} {r.module}: {key} colour {c} emission {e}");
                        tally[key]=tally.GetValueOrDefault(key)+1;
                    }
                }
            }
            foreach(var kv in tally.OrderByDescending(kv=>kv.Value))Debug.Log($"ZONES strip seen {kv.Value}x: {kv.Key}");
            yield break;
        }
        if(Only=="Third")
        {
            // Third person: level, looking up, looking down, and with the back to a wall (the camera pressed in).
            foreach(var _ in Load("DungeonScene","kista"))yield return null;
            var me=DungeonParty.Local<PlayerAttack>();var third=me.GetComponent<ThirdPersonAnimationTest>();
            if(!third){Debug.Log("ZONES no third-person view");yield break;}
            third.SetThirdPerson(true);
            var pitch=typeof(StarterAssets.FirstPersonController).GetField("_cinemachineTargetPitch",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            var fpc=me.GetComponent<StarterAssets.FirstPersonController>();
            var target=fpc?fpc.CinemachineCameraTarget.transform:null;
            foreach(var (label,deg) in new[]{("Level",0f),("Up",-40f),("Down",40f)})
            {
                pitch?.SetValue(fpc,deg);if(target)target.localRotation=Quaternion.Euler(deg,0,0);
                foreach(var _ in View("Third-"+label))yield return null;
            }
            pitch?.SetValue(fpc,0f);if(target)target.localRotation=Quaternion.identity;
            // Back to the nearest wall: the camera is pressed into the head.
            RaycastHit wall=default;bool found=false;
            for(int k=0;k<8 && !found;k++)
            {
                var dir=Quaternion.Euler(0,45*k,0)*Vector3.forward;
                found=Physics.Raycast(me.transform.position+Vector3.up,dir,out wall,25,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && Mathf.Abs(wall.normal.y)<.3f;
            }
            if(found)
            {
                var cc=me.GetComponent<CharacterController>();if(cc)cc.enabled=false;
                me.transform.SetPositionAndRotation(wall.point+wall.normal*.6f-Vector3.up*1,Quaternion.LookRotation(Vector3.ProjectOnPlane(wall.normal,Vector3.up)));if(cc)cc.enabled=true;
                foreach(var _ in View("Third-Wall"))yield return null;
            }
            else Debug.Log("ZONES third no wall found");
            yield break;
        }
        if(Only=="Hands")
        {
            foreach(var _ in Load("CampScene",null))yield return null;
            foreach(var _ in View("Hands-Camp"))yield return null;
            foreach(var _ in Load("DungeonScene","kista"))yield return null;
            foreach(var _ in View("Hands-Kista"))yield return null;
            yield break;
        }
        if(Only==""){
        foreach(var _ in Load("CampScene",null))yield return null;
        foreach(var _ in Round("Camp"))yield return null;
        foreach(var _ in Load("GuildScene",null))yield return null;
        foreach(var _ in Round("Guild"))yield return null;
        }
        // Hollowdeep alone (art passes on the mines): the adit four ways round, each kind of hall and the first passages.
        if(Only=="Hollowdeep")
        {
            foreach(var _ in Load("DungeonScene","hollowdeep"))yield return null;
            foreach(var _ in Round("Hollowdeep"))yield return null;
            foreach(var _ in Halls("Hollowdeep"))yield return null;
            yield break;
        }
        foreach(var _ in Load("DungeonScene","kista"))yield return null;
        foreach(var _ in Round("Kista"))yield return null;
        // The caravan's decision posts, from the side the player works them.
        var post=GameObject.Find("caravan_select_camp");
        if(post)foreach(var _ in Shot("Kista-CaravanPosts",post.transform.TransformPoint(new Vector3(0,1.6f,-3.2f)),post.transform.TransformDirection(new Vector3(0,-.25f,1))))yield return null;
        foreach(var _ in Halls("Kista"))yield return null;
        Debug.Log($"ZONES clutter placed {RoomClutter.Placed}, refused {RoomClutter.Refused}");
        if(Only=="Kista")yield break;
        foreach(var _ in Load("DungeonScene","hollowdeep"))yield return null;
        foreach(var _ in Round("Hollowdeep"))yield return null;
        foreach(var _ in Halls("Hollowdeep"))yield return null;
    }
}
