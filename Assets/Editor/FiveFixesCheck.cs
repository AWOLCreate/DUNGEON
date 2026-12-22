using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

// The person's five reports of 2026-12-22, each where it shows (the pits have TrapCheck).
//   -executeMethod FiveFixesCheck.Run -fix way|fall|helm|menu [-boss king|colossus] [-waySeeds N]
//   way   the boss falls, the arch rises in his hall and leads to the front door; then N further seeds, each with its arch placed
//   fall  every creature variant moves by baked poses (all a build has), and an alpha killed lies down
//   helm  the Sovereign's helm on the player: hidden from his own eyes, seen in the third-person view
//   menu  the Skills & magic page, painted by its own OnGUI
// Pictures to Logs/Five/. Prints "FIVE results N checks, M failures".
[InitializeOnLoad]
public static class FiveFixesCheck
{
    const string Key="Dungeon.FiveFixesCheck";
    static int count,errors,last=-1;static float started;
    static readonly Stack<IEnumerator> stack=new();
    static FiveFixesCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static string Arg(string name,string other){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static string Fix=>Arg("-fix","way");
    static bool Iron=>Arg("-boss","king")=="colossus";
    static bool Sea=>Arg("-boss","king")=="bishop";
    static MonsterBrain Beast=>w.Colossus?w.Colossus.Brain:w.Bishop?w.Bishop.Brain:null;
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log("FIVE "+(pass?"PASS ":"FAIL ")+what);}
    public static void Run()
    {
        SessionState.SetBool(Key,true);SessionState.SetInt("Kista.Seed",Iron || Sea?7:212);SessionState.SetInt("Kista.Force",2);SessionState.SetString(BossVariants.Force,"standard");
        EditorSceneManager.OpenScene(Fix=="menu"?"Assets/Scenes/CampScene.unity":"Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount==last)return;
        last=Time.frameCount;
        if(started==0)started=Time.realtimeSinceStartup;
        bool over=Time.realtimeSinceStartup-started>1500;
        if(stack.Count==0)
        {
            if(!over && (Fix!="menu" && !KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()))return;
            stack.Push(Play());
        }
        try
        {
            if(over)throw new TimeoutException();
            for(int guard=0;guard<200;guard++)
            {
                var top=stack.Peek();
                if(!top.MoveNext()){stack.Pop();if(stack.Count==0)break;continue;}
                if(top.Current is IEnumerator inner){stack.Push(inner);continue;}
                return;
            }
        }
        catch(Exception e){Debug.LogException(e);errors++;}
        Time.captureFramerate=0;SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.EraseInt("Kista.Force");SessionState.EraseString(BossVariants.Force);
        Debug.Log($"FIVE results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerator For(float s){float until=Time.time+s;while(Time.time<until)yield return null;}
    static PlayerAttack me;static Health life;static KistaWorld w;
    static void Put(Vector3 at,bool snap=true)
    {
        if(snap && UnityEngine.AI.NavMesh.SamplePosition(at,out var g,3,UnityEngine.AI.NavMesh.AllAreas))at=g.position;
        var cc=me.GetComponent<CharacterController>();cc.enabled=false;me.transform.position=at+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();
    }
    static void Look(Vector3 at)
    {
        var eye=me.playerCamera.transform;var to=at-eye.position;
        me.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(to,Vector3.up));
        eye.parent.localRotation=Quaternion.Euler(-Mathf.Asin(to.normalized.y)*Mathf.Rad2Deg,0,0);
    }
    static void Shot(string name,Camera cam,int W=1600,int H=900)
    {
        var rt=new RenderTexture(W,H,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var keep=cam.targetTexture;cam.targetTexture=rt;cam.Render();cam.targetTexture=keep;
        Save(name,rt);rt.Release();Object.DestroyImmediate(rt);
    }
    static void Save(string name,RenderTexture rt)
    {
        RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();RenderTexture.active=null;
        Directory.CreateDirectory("Logs/Five");File.WriteAllBytes($"Logs/Five/{name}.png",t.EncodeToPNG());Object.DestroyImmediate(t);
    }
    static Camera Eye(Vector3 at,Vector3 to)
    {
        var o=new GameObject("Trial eye");var c=o.AddComponent<Camera>();c.CopyFrom(me.playerCamera);c.enabled=false;c.cullingMask=me.playerCamera.cullingMask;c.fieldOfView=55;
        o.transform.SetPositionAndRotation(at,Quaternion.LookRotation(to-at));return c;
    }
    static void Quiet()
    {
        foreach(var h in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))h.enabled=false;
        NightProwlers.Enabled=false;
    }
    static IEnumerator Play()
    {
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();life.Invulnerable=true;w=KistaWorld.Live;
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);CharacterSkills.ResetCharacter();
        if(Fix=="menu"){yield return Menu();yield break;}
        Time.captureFramerate=30;Quiet();yield return For(1);
        if(Fix=="fall")yield return Fall();
        else if(Fix=="helm")yield return Helm();
        else if(Fix=="pit")yield return Pit();
        else yield return Way();
    }
    // ---- The arch ---------------------------------------------------------------------------------------------------------
    static IEnumerator Way()
    {
        if(Iron || Sea)
        {
            var root=w.transform.parent;var at=w.transform.position;Object.DestroyImmediate(w.gameObject);
            w=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>(Sea?"World/Cathedral":"World/Hollowdeep"));
        }
        for(int i=0;i<300 && w.plan.boss<0;i++){if(w.plan.day<3 && i%20==5)w.Grow();yield return null;}
        yield return For(1);Quiet();
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!Beast || m!=Beast)Object.DestroyImmediate(m.gameObject);
        var hall=w.Rooms[w.plan.boss];var boss=Beast?Beast.transform:w.King.transform;var his=Beast?Beast.Life:w.King.Life;
        var toward=Vector3.ProjectOnPlane(boss.position-hall.position,Vector3.up).normalized;
        Put(hall.position-toward*2);yield return For(1);if(w.Colossus)Put(hall.position-toward*.8f);
        for(int i=0;i<900 && !(w.Bishop?w.Bishop.Now==SeaBishop.Phase.Chapel:w.Colossus?w.Colossus.Now==IronColossus.Phase.Fighting:w.King.Phase!="Throne" && w.King.Phase!="Rise");i++)yield return null;
        Ok(w.HallSealed && !w.Waygate,"the fight is on, the hall is sealed and there is no arch");
        for(int i=0;i<1200 && !w.plan.defeated;i++)
        {
            his.Invulnerable=false;his.ReceiveHit(new CombatImpact(me.transform,boss.position+Vector3.up*1.5f,"Cut","Strike",99999,0,0,null,me.transform.forward,BodyPart.Body));yield return null;
        }
        Ok(w.plan.defeated,"the boss falls");
        float fell=Time.time;
        for(int i=0;i<900 && !(w.Waygate && w.Waygate.Standing);i++)yield return null;
        var gate=w.Waygate;
        Ok(gate && gate.Standing && Time.time-fell<10,$"the arch stands {Time.time-fell:F1} s after he fell");
        if(!gate)yield break;
        yield return For(2);
        Placed(gate,"in the hall he fell in");
        // Used by hand: aimed at from two metres, Use held.
        var stand=gate.transform.position+gate.transform.forward*2;
        Put(stand);yield return For(.4f);Shut();yield return null;
        for(int i=0;i<6;i++){Look(gate.transform.position+Vector3.up*1.4f);yield return null;}
        me.TryGetCenterHit(out var hit);
        Ok(hit.collider && hit.collider.GetComponentInParent<BossWaygate>()==gate,$"a player in front of it aims at it ({(hit.collider?hit.collider.name:"nothing")}, menu {me.GetComponent<CombatController>().MenuOpen}, range {me.attackRange}, {(me.playerCamera.transform.position-gate.transform.position).magnitude:F1} m, looking {Vector3.Angle(me.playerCamera.transform.forward,gate.transform.position+Vector3.up*1.4f-me.playerCamera.transform.position):F0} degrees off)");
        Shot("way_"+Arg("-boss","king")+"_near",me.playerCamera);
        var far=Eye(hall.position-toward*(w.plan.rooms[w.plan.boss].length*.36f)+Vector3.up*2.6f,gate.transform.position+Vector3.up*1.3f);
        Shot("way_"+Arg("-boss","king")+"_hall",far);
        ControlBindings.SimPress(ControlAction.Use);
        for(int i=0;i<90 && gate.Uses==0;i++){Look(gate.transform.position+Vector3.up*1.4f);yield return null;}
        ControlBindings.SimRelease(ControlAction.Use);
        yield return For(1);
        var front=w.Rooms[0].InverseTransformPoint(me.transform.position);var room=w.plan.rooms[0];
        Ok(gate.Uses==1 && Mathf.Abs(front.x)<1.5f && front.z<-room.length/2+4.5f && front.z>-room.length/2+1 && Mathf.Abs(front.y)<1.6f,$"Use, held, puts the player at the front of the dungeon (in the entrance room at {front:F1}, its door at z {-room.length/2:F1})");
        Ok(TrapAnchors.Walk(me.transform.position,w.Rooms[0].position,2) && me.GetComponent<CharacterController>().enabled,"standing on open floor and free to walk");
        Shot("way_"+Arg("-boss","king")+"_front",me.playerCamera);
        yield return Sweep(int.Parse(Arg("-waySeeds","12")));
    }
    static void Placed(BossWaygate g,string where)
    {
        var at=g.transform.position;var world=g.World;
        bool walk=TrapAnchors.Walk(at+g.transform.forward*1.9f,world.Rooms[0].position,2);
        float door=float.MaxValue;for(int d=0;d<world.HallDoors;d++)door=Mathf.Min(door,Vector3.ProjectOnPlane(world.HallDoor(d,0)-at,Vector3.up).magnitude);
        var near=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(x=>!x.Claimed && Vector3.Distance(x.transform.position,at)<1.2f).ToList();
        bool clear=!Physics.OverlapBox(at+Vector3.up*1.75f,new Vector3(1.5f,1.5f,.7f),g.transform.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(g.transform) && !c.GetComponentInParent<Health>() && !c.GetComponentInParent<LootItem>());
        Ok(world.InHall(at,1.4f) && walk && door>2.9f && near.Count==0 && clear,$"arch {where}: seed {world.plan.seed}, inside {world.InHall(at,1.4f)}, walk to the entrance {walk}, {door:F1} m from a doorway, {near.Count} things under it, clear {clear}");
    }
    static IEnumerator Sweep(int seeds)
    {
        var route=Resources.Load<DestinationDefinition>(Iron?"World/Hollowdeep":Sea?"World/Cathedral":"World/Kista");
        if(!route)route=DestinationDefinition.Active;
        var root=w.transform.parent;var origin=w.transform.position;
        for(int s=0;s<seeds;s++)
        {
            SessionState.SetInt("Kista.Seed",1000+s*37);
            Object.DestroyImmediate(w.gameObject);
            w=KistaWorld.Create(root,origin,route);
            for(int i=0;i<200 && w.plan.boss<0;i++){if(w.plan.day<4 && i%20==5)w.Grow();yield return null;}
            Quiet();
            if(w.plan.boss<0){Ok(false,$"seed {w.plan.seed} never had a boss");continue;}
            yield return For(.5f);
            // As a save that finds him dead leaves it: no fight seen, the arch simply stands there.
            w.plan.defeated=true;w.plan.awake=false;
            for(int i=0;i<120 && !(w.Waygate && w.Waygate.Standing);i++)yield return null;
            if(w.Waygate)Placed(w.Waygate,"where he was already dead");else Ok(false,$"seed {w.plan.seed}: no arch");
        }
    }
    // Whatever panel a trial's start left open is named and shut: with one open nothing can be aimed at or used.
    static void Shut()
    {
        var c=me.GetComponent<CombatController>();if(!c.MenuOpen)return;
        var open=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m=>m.GetType().Assembly==typeof(SkillsPanel).Assembly && new[]{"IsOpen","Open","Shown","Reading"}.Any(n=>m.GetType().GetProperty(n)?.PropertyType==typeof(bool) && (bool)m.GetType().GetProperty(n).GetValue(m.GetType().GetProperty(n).GetMethod.IsStatic?null:m))).Select(m=>m.GetType().Name);
        Debug.Log("FIVE a menu was open: "+string.Join(", ",open)+(DungeonParty.Menu?" party":""));
        me.GetComponent<SkillsPanel>()?.Close();typeof(CombatController).GetProperty("MenuOpen").GetSetMethod(true).Invoke(c,new object[]{false});
    }
    // ---- A pit from inside ----------------------------------------------------------------------------------------------------
    static IEnumerator Pit()
    {
        PlayModeWindow.SetCustomRenderingResolution(1280,720,"Trial view");
        var pit=TrapDirector.Live.Placed.OfType<SpikePit>().First(x=>x.style=="");
        yield return For(.5f);Shut();
        Put(pit.ladder.TopExit,false);yield return For(.6f);
        Look(pit.transform.position);var glow=new GameObject("Trial lamp").AddComponent<Light>();glow.transform.position=pit.transform.position+Vector3.up*1.6f;glow.range=9;glow.intensity=7;
        yield return null;Shut();
        Page(pit.ladder,"pit_rim_covered",Vector2.one*-9,me.playerCamera);
        pit.Break("test");yield return For(1.5f);
        var above=Eye(pit.transform.position-pit.ladder.transform.forward*-1.7f+Vector3.up*1.7f,pit.ladder.transform.position+Vector3.up*pit.depth*.45f);
        Shot("pit_open",above,1280,720);
        glow.transform.position=pit.transform.position+Vector3.down*.5f;glow.intensity=4;
        Put(pit.transform.TransformPoint(0,.05f-pit.depth,0),false);yield return For(.5f);Shut();yield return null;
        Look(pit.ladder.transform.position+Vector3.up*1.2f);yield return null;yield return null;
        Ok(pit.ladder.Offered,"at the bottom the way out is offered");
        Page(pit.ladder,"pit_inside",Vector2.one*-9,me.playerCamera);
    }
    // ---- Variants fall ------------------------------------------------------------------------------------------------------
    static IEnumerator Fall()
    {
        var motionOf=typeof(MonsterBrain).GetProperty("Motion",BindingFlags.NonPublic|BindingFlags.Instance);
        var bakedOf=typeof(MonsterMotion).GetProperty("Baked",BindingFlags.NonPublic|BindingFlags.Instance);
        var spot=w.Rooms[0].position+Vector3.forward*1.5f;
        if(UnityEngine.AI.NavMesh.SamplePosition(spot,out var floor,3,UnityEngine.AI.NavMesh.AllAreas))spot=floor.position;
        Put(spot-Vector3.forward*4);me.transform.rotation=Quaternion.LookRotation(Vector3.back);
        var glow=new GameObject("Trial lamp").AddComponent<Light>();glow.transform.position=spot+new Vector3(2,3,2);glow.range=14;glow.intensity=16;
        yield return For(1);
        foreach(var v in VariantTuning.Live.table.Append(new VariantDefinition{id="plain",title="Plain hound",tribe=Tribe.Hound}))
        {
            var d=v.id=="plain"?Resources.Load<MonsterDefinition>("Hunt/Hound"):CreatureVariants.Make(v.tribe,v.id);
            var m=CreatureVariants.Spawn(d,spot,Quaternion.identity);
            yield return null;yield return null;
            bool baked=(bool)bakedOf.GetValue(motionOf.GetValue(m));
            foreach(var b in m.GetComponentsInChildren<Renderer>())if(b is SkinnedMeshRenderer)b.updateWhenOffscreen(true);
            float Tall()=>m.GetComponentsInChildren<SkinnedMeshRenderer>().Max(r=>r.bounds.max.y)-spot.y;
            float up=Tall();
            var side=Eye(spot+new Vector3(3.4f,1.7f,2.2f),spot+Vector3.up*.6f);
            if(v.id=="alpha"){yield return For(.3f);Shot("fall_alpha_alive",side);}
            m.Life.ReceiveHit(new CombatImpact(me.transform,m.transform.position+Vector3.up*.6f,"Cut","Strike",99999,0,0,null,Vector3.forward,BodyPart.Body));
            yield return For(3);
            float down=Tall();
            // How far the lowest of its body hangs over the floor.
            float low=float.MaxValue;foreach(var r in m.GetComponentsInChildren<SkinnedMeshRenderer>()){var mesh=new Mesh();r.BakeMesh(mesh,true);foreach(var q in mesh.vertices)low=Mathf.Min(low,r.transform.TransformPoint(q).y);Object.DestroyImmediate(mesh);}
            Debug.Log($"FIVE {v.title} lies {low-spot.y:F2} m over the floor");
            if(v.id=="alpha"){side.transform.position=m.transform.position+new Vector3(3.4f,1.7f,2.2f);side.transform.LookAt(m.transform.position+Vector3.up*.3f);Shot("fall_alpha_dead",side);}
            Ok(baked && m.Life.IsDead && down<up*.75f,$"{v.title}: baked poses {baked}, {up:F2} m tall alive, {down:F2} m dead");
            Object.DestroyImmediate(m.gameObject);Object.DestroyImmediate(side.gameObject);
        }
    }
    static void updateWhenOffscreen(this Renderer r,bool on){((SkinnedMeshRenderer)r).updateWhenOffscreen=on;}
    // ---- The helm -----------------------------------------------------------------------------------------------------------
    static IEnumerator Helm()
    {
        Put(w.Rooms[0].position);
        // The look a new character starts with (the trial's own profile may have none).
        Appearance.Preview(Appearance.Look.Fresh());
        var glow=new GameObject("Trial lamp").AddComponent<Light>();glow.transform.position=me.transform.position+me.transform.forward*2.2f+me.transform.right*2+Vector3.up*3;glow.range=14;glow.intensity=14;
        var glow2=new GameObject("Trial lamp").AddComponent<Light>();glow2.transform.position=me.transform.position-me.transform.forward*3+me.transform.right*2+Vector3.up*3;glow2.range=14;glow2.intensity=12;
        yield return For(1);
        var bag=me.GetComponent<Inventory>();
        foreach(string part in new[]{"Head","Chest","Hands","Feet"})
        {
            var def=Resources.Load<ItemDefinition>("Loadout/Sets/Sovereign"+part);
            bag.AddItem(def.Create());bag.Equip(bag.items.Count-1,def.slot);
        }
        yield return For(1);
        var worn=me.GetComponent<WornArmor>();
        worn.Worn.TryGetValue(GearSlot.Head,out var helm);
        Ok(helm,"the Sovereign's helm is on the head");
        if(!helm)yield break;
        bool drawn=false;
        void Watch(UnityEngine.Rendering.ScriptableRenderContext c,Camera cam){if(cam==me.playerCamera)drawn=helm.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly && !helm.forceRenderingOff && helm.enabled;}
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering+=Watch;
        Shot("helm_eyes",me.playerCamera);
        Ok(!drawn,"in first person the helm stays out of its wearer's eyes");
        var third=me.GetComponent<ThirdPersonAnimationTest>();third.SetThirdPerson(true);
        yield return For(1.2f);
        Debug.Log("FIVE look: face '"+Appearance.Shown.face+"' hair '"+Appearance.Shown.hair+"' pieces "+string.Join(", ",me.GetComponentsInChildren<Renderer>(true).Where(r=>r.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name.Contains("Face_"))).Select(r=>$"{r.name} active {r.gameObject.activeInHierarchy} enabled {r.enabled} off {r.forceRenderingOff} mode {r.shadowCastingMode} size {r.bounds.size:F2} at {r.transform.position-me.transform.position:F2} mats {r.sharedMaterials.Length}")));
        OwnView.Outside=false;Shot("helm_before",me.playerCamera);yield return null;yield return null;
        Shot("helm_after",me.playerCamera);
        Ok(drawn,"in the third-person view it is drawn");
        var front=Eye(me.transform.position+me.transform.forward*1.5f+Vector3.up*1.75f,me.transform.position+Vector3.up*1.55f);front.fieldOfView=35;
        Shot("helm_front",front);
        third.SetThirdPerson(false);yield return null;
        Shot("helm_eyes2",me.playerCamera);
        Ok(!drawn,"back in first person it is hidden again");
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering-=Watch;
    }
    // ---- The page -----------------------------------------------------------------------------------------------------------
    static IEnumerator Menu()
    {
        StartingArmory.Enabled=false;
        CharacterSkills.ChoosePreset(StartingPreset.Mage,me.GetComponent<Inventory>(),out _);
        foreach(string id in new[]{"arcane_bolt","healing_light","whirlwind","fireball","frost_nova"})CharacterSkills.Learn(id,out _);
        CharacterSkills.Equip(0,"arcane_bolt",out _);CharacterSkills.Equip(1,"healing_light",out _);CharacterSkills.Equip(2,null,out _);CharacterSkills.Equip(3,null,out _);
        yield return null;yield return null;
        var page=me.GetComponent<SkillsPanel>();
        PlayModeWindow.SetCustomRenderingResolution(1280,800,"Trial page");
        yield return For(1.5f);var fight=me.GetComponent<CombatController>();
        Ok(page.OpenAt(0),$"the page opens (menu open {fight.MenuOpen}, phase {fight.Phase})");
        yield return null;
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var picked=typeof(SkillsPanel).GetField("selected",flags);
        int At(string id)=>AbilityLibrary.All.ToList().FindIndex(a=>a.id==id);
        picked.SetValue(page,At("arcane_bolt"));Page(page,"menu_equipped",Vector2.one*-9);
        picked.SetValue(page,At("whirlwind"));typeof(SkillsPanel).GetField("slot",flags)?.SetValue(page,2);Page(page,"menu_equip",Vector2.one*-9);
        foreach(int tab in new[]{1,2}){typeof(SkillsPanel).GetField("tab",flags).SetValue(page,tab);Page(page,"menu_tab"+tab,Vector2.one*-9);}
        page.Close();
    }
    // Runs the page's own OnGUI against a picture: a batch run has no window for it to be drawn in.
    static void Page(MonoBehaviour page,string name,Vector2 mouse,Camera behind=null)
    {
        const BindingFlags any=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        var begin=typeof(GUIUtility).GetMethod("BeginGUI",any);var end=typeof(GUIUtility).GetMethod("EndGUI",any);
        var state=Activator.CreateInstance(typeof(GUIUtility).Assembly.GetType("UnityEngine.ObjectGUIState"),true);
        var open=typeof(GUIUtility).GetMethod("BeginContainer",any);var close=typeof(GUIUtility).GetMethod("Internal_EndContainer",any)??typeof(GUIUtility).GetMethod("EndContainer",any);
        int k=Mathf.Max(1,Mathf.CeilToInt(1280f/Screen.width));
        var rt=new RenderTexture(Screen.width*k,Screen.height*k,24,RenderTextureFormat.ARGB32,behind?RenderTextureReadWrite.sRGB:RenderTextureReadWrite.Linear);
        var held=Event.current;
        foreach(var type in new[]{EventType.Layout,EventType.Repaint})
        {
            RenderTexture.active=rt;
            if(type==EventType.Repaint && behind){var keep=behind.targetTexture;behind.targetTexture=rt;behind.Render();behind.targetTexture=keep;RenderTexture.active=rt;}
            else if(type==EventType.Repaint)GL.Clear(true,true,new Color(.03f,.03f,.04f));
            GL.PushMatrix();GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            Event.current=new Event{type=type,mousePosition=mouse};
            open.Invoke(null,new[]{state});
            begin.Invoke(null,new object[]{0,page.GetEntityId(),1});
            GUI.color=GUI.contentColor=GUI.backgroundColor=Color.white;
            try{page.GetType().GetMethod("OnGUI",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(page,null);}
            finally{end.Invoke(null,new object[]{0});close?.Invoke(null,null);GL.PopMatrix();}
        }
        Event.current=held;
        Save(name,rt);Debug.Log($"FIVE page {name} at {rt.width}x{rt.height}, screen {Screen.width}x{Screen.height}");
        rt.Release();Object.DestroyImmediate(rt);
    }
}
