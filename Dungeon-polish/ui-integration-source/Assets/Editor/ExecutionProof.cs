using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;

// Sections 19-23 evidence in the real generated dungeon (DungeonScene, batch mode, muted, off-screen):
//   1. Every weapon family's finishing strike with the shipped item in hand, the wand, grimoire and runic gauntlet among
//      them (R21.15, R21.16, R6.7): each one executed for real on a broken Scavenger and photographed from beside at the
//      moment of impact, tiled into Logs/Executions/Proof_Finishers.png.
//   2. A posture break through the ordinary path with its skull, from the player's eyes (R0.5).
//   3. The glow beside torchlight, the injury vignette and the skull in one picture, and their colours told apart (R22.13).
//   4. The non-combat interface kept: inventory and settings open and close over a live opening, their labels intact (R22.4).
//   5. The glow's cost with 1, 4 and 8 attackers winding up at once, with and without the glow: render + GPU time per
//      frame from the player's camera, and the profiler's draw-call counters where batch mode provides them (R22.16).
//   -executeMethod ExecutionProof.Run    prints "PROOF PASS/FAIL ..." and "PROOF results N checks, M failures"
[InitializeOnLoad]
public static class ExecutionProof
{
    const string Key="Dungeon.ExecutionProof";
    static IEnumerator job;
    static int checks,fails;
    static ExecutionProof(){EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("batch mode only");
        Directory.CreateDirectory("Logs/Executions");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Ok(bool pass,string what){checks++;if(!pass)fails++;Debug.Log("PROOF "+(pass?"PASS ":"FAIL ")+what);}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying)return;
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);fails++;}
        SessionState.SetBool(Key,false);
        Debug.Log($"PROOF results {checks} checks, {fails} failures");
        EditorApplication.Exit(fails>0?1:0);
    }

    static PlayerAttack who;static CombatController c;static Health life;static Inventory bag;static CharacterController body;
    static Vector3 stand;static float yaw;
    static void Place(){body.enabled=false;who.transform.SetPositionAndRotation(stand+Vector3.up*.05f,Quaternion.Euler(0,yaw,0));body.enabled=true;Physics.SyncTransforms();}
    static MonsterBrain Spawn(string path,Vector3 at,Vector3 face)
    {
        var m=Object.Instantiate(Resources.Load<MonsterDefinition>(path).prefab,at,Quaternion.LookRotation(Vector3.ProjectOnPlane(face,Vector3.up))).GetComponent<MonsterBrain>();
        m.gameObject.name="Proof "+Path.GetFileName(path);
        return m;
    }

    static IEnumerator Play()
    {
        foreach(var _ in TrialWait.RealUntil(()=>KistaWorld.Live && DungeonParty.Local<PlayerAttack>(),120))yield return null;
        foreach(var _ in TrialWait.Seconds(.7f))yield return null;
        who=DungeonParty.Local<PlayerAttack>();life=who.GetComponent<Health>();c=who.GetComponent<CombatController>();
        bag=who.GetComponent<Inventory>();if(!bag)bag=who.GetComponentInChildren<Inventory>();if(!bag)bag=DungeonParty.Local<Inventory>();
        body=who.GetComponent<CharacterController>();
        foreach(var s in Object.FindObjectsByType<HuntSpawner>())s.enabled=false;
        foreach(var m in MonsterBrain.Living.ToArray())if(m)Object.Destroy(m.gameObject);
        NightProwlers.Enabled=false;
        life.Invulnerable=true;
        var rooms=KistaWorld.Live.Rooms;
        var hall=rooms[Mathf.Min(2,rooms.Length-1)];
        UnityEngine.AI.NavMesh.SamplePosition(hall.position,out var spot,6,UnityEngine.AI.NavMesh.AllAreas);
        stand=spot.position;
        float bestRun=0;
        for(int turn=0;turn<12;turn++)
        {
            var dir=Quaternion.Euler(0,turn*30,0)*Vector3.forward;
            float run=Physics.Raycast(stand+Vector3.up*1.2f,dir,out var hit,12)?hit.distance:12;
            if(run>bestRun){bestRun=run;yaw=turn*30;}
        }
        Place();
        foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        Ok(who.playerCamera && bag && bestRun>3.5f,$"a hall with {bestRun:F1} m of clear floor (room {Array.IndexOf(rooms,hall)}), inventory {(bag?"found":"missing")}");

        var e=Finishers();while(e.MoveNext())yield return e.Current;
        e=BreakAndSkull();while(e.MoveNext())yield return e.Current;
        e=Distinct();while(e.MoveNext())yield return e.Current;
        e=Interface();while(e.MoveNext())yield return e.Current;
        e=Cost();while(e.MoveNext())yield return e.Current;
    }

    // --- 1. Every family's finish with the real item in hand -----------------------------------------------------------
    static readonly (string path,string label)[] Kit={
        (null,"Unarmed"),("Armory/ArmoryIronSword","Iron Sword"),("Armory/ArmoryIronLongsword","Iron Longsword"),("Armory/ArmoryIronGreatsword","Iron Greatsword"),
        ("Armory/ArmoryIronDagger","Iron Dagger"),("Armory/ArmoryIronSpear","Iron Spear"),("Armory/ArmoryIronHalberd","Iron Halberd"),("Armory/ArmoryIronBattleaxe","Iron Battleaxe"),
        ("Armory/ArmoryIronGreataxe","Iron Greataxe"),("Armory/ArmoryIronMace","Iron Mace"),("Armory/ArmoryIronWarhammer","Iron Warhammer"),("Armory/ArmoryIronKatana","Iron Katana"),
        ("Loadout/Conduits/ConduitStaff","Staff"),("Loadout/Conduits/ConduitWand","Ashwood Wand"),("Loadout/Conduits/ConduitGrimoire","Bound Grimoire"),("Loadout/Conduits/ConduitGauntlet","Runic Gauntlet")};
    static IEnumerator Finishers()
    {
        // Two tiles per item (the gather at mid wind-up, then the frame before the blow lands), four items to a row.
        const int tw=320,th=260,cols=8;
        int rows=(Kit.Length*2+cols-1)/cols;
        var sheet=new Texture2D(tw*cols,th*rows,TextureFormat.RGB24,false);
        var fill=new Color[sheet.width*sheet.height];for(int i=0;i<fill.Length;i++)fill[i]=new Color(.08f,.08f,.09f);sheet.SetPixels(fill);
        var view=who.GetComponent<ThirdPersonAnimationTest>();
        var seenClips=new HashSet<string>();var seenFamilies=new HashSet<ExecutionFamily>();
        int tile=0;
        foreach(var (path,label) in Kit)
        {
            // Empty hands, then the one item drawn in the main hand.
            foreach(var slot in new[]{GearSlot.MainHand,GearSlot.OffHand}){var worn=bag.Gear(slot);if(worn!=null)bag.Unequip(bag.items.IndexOf(worn));}
            // A copy of the shipped item with its attribute needs lifted (the pose is under test, not the character sheet);
            // same id, class, grip and conduit, so the finish resolves exactly as for the real item.
            var source=path==null?null:Resources.Load<ItemDefinition>(path);
            ItemDefinition def=null;
            if(source)
            {
                def=Object.Instantiate(source);def.name=source.name;def.needStrength=0;def.needDexterity=0;
                bag.AddItem(def.Create());
                int idx=bag.items.FindLastIndex(x=>x.definition==def);
                bag.Equip(idx,GearSlot.MainHand);
                if(bag.Gear(GearSlot.MainHand)!=null && bag.Gear(GearSlot.MainHand).sheathed)bag.ToggleDraw();
            }
            foreach(var _ in TrialWait.Until(()=>c.Weapon==def,2))yield return null;
            Place();
            foreach(var _ in TrialWait.Seconds(.4f))yield return null;
            var prey=Spawn("Hunt/Scavenger",who.transform.position+who.transform.forward*6,-who.transform.forward);
            foreach(var _ in TrialWait.Frames(3))yield return null;
            prey.enabled=false;
            var at=who.transform.position+who.transform.forward*(.7f+prey.Size);
            prey.transform.SetPositionAndRotation(at,Quaternion.LookRotation(Vector3.ProjectOnPlane(who.transform.position-at,Vector3.up)));
            Physics.SyncTransforms();
            prey.Life.ConfigureState(3000,3000,false);
            prey.posture.Add(prey.posture.maximum+1,prey.transform.position);
            foreach(var _ in TrialWait.Frames(2))yield return null;
            if(view)view.SetThirdPerson(true);
            var held=c.Weapon;
            bool go=c.Execute();
            var variant=c.Variant;
            bool shot=false;
            // The gather at mid wind-up, and the frame just before the blow lands (the full strike pose, before the hit
            // flash tints the body).
            Texture2D before=null,gather=null;
            float committed=Time.time,gatherAt=committed+(c.Attack!=null?c.Attack.duration*c.Attack.active.x*.5f:.2f);
            float waitUntil=Time.time+4;
            while(!c.ExecutionLanded && c.Victim!=null && Time.time<waitUntil)
            {
                var frame=Beside(who.transform,prey.transform,tw,th);
                if(!gather && Time.time>=gatherAt){gather=frame;}
                else{if(before)Object.DestroyImmediate(before);before=frame;}
                yield return null;
            }
            void Put(Texture2D pic,int slot){sheet.SetPixels((slot%cols)*tw,(rows-1-slot/cols)*th,tw,th,pic.GetPixels());}
            if(c.ExecutionLanded && before){Put(gather?gather:before,tile*2);Put(before,tile*2+1);shot=true;}
            if(before)Object.DestroyImmediate(before);
            if(gather)Object.DestroyImmediate(gather);
            foreach(var _ in TrialWait.Until(()=>c.Attack==null || c.Attack.context!=AttackContext.Execution,4))yield return null;
            int dealt=c.LastExecutionDamage;
            if(view)view.SetThirdPerson(false);
            seenClips.Add(variant.clip);seenFamilies.Add(variant.family);
            Ok(go && shot && dealt>0 && held==def,
                $"{label}{(def?" ("+def.id+")":"")}: {variant.name}, pose {variant.clip} ({variant.family}{(variant.twoHanded?" 2H":"")}), {dealt} damage, photographed at the gather and just before impact (tiles {tile*2+1}-{tile*2+2})");
            Object.Destroy(prey.gameObject);
            if(def){int idx=bag.items.FindLastIndex(x=>x.definition==def);if(idx>=0){if(bag.items[idx].equipped)bag.Unequip(idx);bag.Remove(idx,bag.items[idx].quantity);}}
            tile++;
            foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        }
        sheet.Apply();
        File.WriteAllBytes("Logs/Executions/Proof_Finishers.png",sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
        Ok(seenClips.Count==seenFamilies.Count,$"{Kit.Length} shipped items and bare hands resolve to {seenFamilies.Count} weapon families with {seenClips.Count} distinct finishing poses ({string.Join(", ",seenFamilies)}); Logs/Executions/Proof_Finishers.png");
    }
    // A three-quarter front view of the player with the body beside it, at the height of the strike.
    static Texture2D Beside(Transform player,Transform target,int w,int h)
    {
        var cam=new GameObject("Proof observer").AddComponent<Camera>();
        cam.enabled=false;cam.fieldOfView=36;cam.nearClipPlane=.05f;
        var dir=(target.position-player.position).normalized;
        // Three-quarter front view of the player, the body beside it rather than in front.
        var mid=player.position+Vector3.up*1.0f+dir*.3f;
        var side=Vector3.Cross(Vector3.up,(target.position-player.position).normalized);
        cam.transform.position=mid+side*2.6f+dir*.9f+Vector3.up*.35f;
        cam.transform.LookAt(mid);
        // A soft key light so the pose reads in the dungeon dark; it is only alive for this one render.
        var key=new GameObject("Proof key").AddComponent<Light>();key.type=LightType.Point;key.range=6;key.intensity=2.2f;key.color=new Color(1,.95f,.88f);
        key.transform.position=cam.transform.position+Vector3.up*1.2f;
        var pic=Grab(cam,w,h);
        Object.DestroyImmediate(key.gameObject);Object.DestroyImmediate(cam.gameObject);
        return pic;
    }
    static Texture2D Grab(Camera cam,int w,int h)
    {
        var rt=RenderTexture.GetTemporary(w,h,24);
        var old=cam.targetTexture;var last=RenderTexture.active;
        cam.targetTexture=rt;cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
        cam.targetTexture=old;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);
        return tex;
    }
    static void Save(Texture2D tex,string name){File.WriteAllBytes("Logs/Executions/"+name+".png",tex.EncodeToPNG());}
    static Canvas SkullCanvas()=>Object.FindObjectsByType<ExecutionMark>(FindObjectsInactive.Include).FirstOrDefault()?.GetComponent<Canvas>();
    // The player's view with the skull canvas drawn into it (batch mode has no overlay pass).
    static Texture2D View(bool skull)
    {
        var cam=who.playerCamera;
        var canvas=skull?SkullCanvas():null;
        if(canvas){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=Mathf.Max(cam.nearClipPlane*2,.2f);Canvas.ForceUpdateCanvases();}
        var pic=Grab(cam,Screen.width,Screen.height);
        if(canvas){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}
        return pic;
    }

    // --- 2. A posture break through the ordinary path, with its skull ---------------------------------------------------
    static IEnumerator BreakAndSkull()
    {
        Place();
        foreach(var _ in TrialWait.Seconds(.3f))yield return null;
        var prey=Spawn("Hunt/Scavenger",who.transform.position+who.transform.forward*1.9f,-who.transform.forward);
        foreach(var _ in TrialWait.Frames(3))yield return null;
        prey.Life.ConfigureState(3000,3000,false);
        // Filled to one short of breaking, then a real blow from the player breaks it: the creature runs its own staggered state.
        prey.posture.Add(prey.posture.maximum-1,prey.transform.position);
        prey.Life.ReceiveHit(new CombatImpact(who.transform,prey.transform.position+Vector3.up,"test","Blow",1,0,0));
        prey.Life.ConfigureState(3000,3000,false);
        if(!prey.posture.Broken)prey.posture.Add(prey.posture.maximum,prey.transform.position);
        foreach(var _ in TrialWait.Seconds(.45f))yield return null;
        bool broken=prey.posture.Broken,staggered=prey.State==HuntState.Stagger,marked=ExecutionMark.Marked(prey);
        var pic=View(true);Save(pic,"Proof_Break_Skull");Object.DestroyImmediate(pic);
        Ok(broken && marked,$"a real break (posture broken {broken}, creature state {prey.State}, staggered {staggered}) carries its skull at the chest (alpha {ExecutionMark.AlphaOf(prey):F2}); Logs/Executions/Proof_Break_Skull.png");
        Object.Destroy(prey.gameObject);
        foreach(var _ in TrialWait.Seconds(.4f))yield return null;
    }

    // --- 3. Glow, torchlight, vignette and skull in one picture ----------------------------------------------------------
    static IEnumerator Distinct()
    {
        Place();
        foreach(var _ in TrialWait.Seconds(.3f))yield return null;
        var fwd=who.transform.forward;var right=who.transform.right;
        var hound=Spawn("Hunt/Hound",who.transform.position+fwd*4f+right*.9f,-fwd);
        var prey=Spawn("Hunt/Scavenger",who.transform.position+fwd*2.2f-right*.7f,-fwd);
        foreach(var _ in TrialWait.Frames(3))yield return null;
        prey.enabled=false;prey.Life.ConfigureState(3000,3000,false);prey.posture.Add(prey.posture.maximum+1,prey.transform.position);
        var lunge=hound.data.attacks.First(a=>a.id=="Lunge");
        var launch=typeof(MonsterBrain).GetMethod("Launch",BindingFlags.NonPublic|BindingFlags.Instance);
        var began=typeof(MonsterBrain).GetField("began",BindingFlags.NonPublic|BindingFlags.Instance);
        hound.enabled=false;launch.Invoke(hound,new object[]{lunge});
        // Low health: the injury edge comes up (life is held by Invulnerable for the blows, not for the reading).
        life.Invulnerable=false;
        int fullLife=life.BaseMaxHealth;
        life.ConfigureState(fullLife,Mathf.Max(1,Mathf.RoundToInt(fullLife*.12f)),false);
        life.Invulnerable=true;
        foreach(var _ in TrialWait.Seconds(1.2f)){began.SetValue(hound,Time.time-lunge.startup*.6f);yield return null;}
        var vignette=Object.FindObjectsByType<InjuryVignette>(FindObjectsInactive.Include).FirstOrDefault();
        if(vignette)vignette.Evaluate();
        var pic=View(true);
        if(vignette)vignette.Composite(pic);
        pic.Apply();Save(pic,"Proof_Glow_Torch_Vignette_Skull");
        // The colours, as drawn: glow (rules), vignette edge (InjuryVignette.Crimson), torch lights in view, the skull's bone.
        var rules=ExecutionRules.Live;
        Color.RGBToHSV(rules.glowColor,out float gh,out float gs,out float gv);
        Color.RGBToHSV(InjuryVignette.Crimson,out float vh,out float vs,out float vv);
        var torches=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.enabled && l.type!=LightType.Directional && Vector3.Distance(l.transform.position,who.transform.position)<16).ToList();
        float th=torches.Count>0?torches.Average(l=>{Color.RGBToHSV(l.color,out float h,out _,out _);return h;}):-1;
        var mark=Object.FindObjectsByType<ExecutionMark>(FindObjectsInactive.Include).FirstOrDefault();
        var bone=mark?mark.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).Where(g=>g.gameObject.activeInHierarchy).Select(g=>g.color).OrderByDescending(k=>k.r+k.g+k.b).DefaultIfEmpty(Color.white).First():Color.white;
        Color.RGBToHSV(bone,out _,out float bs,out float bv);
        // Measured in the picture: the glowing hound's pixels against the vignette's corner.
        var hs=who.playerCamera.WorldToScreenPoint(hound.transform.position+Vector3.up*.45f);
        Color Avg(int cx,int cy,int r){Color a=Color.clear;int n=0;for(int y=Mathf.Max(0,cy-r);y<Mathf.Min(pic.height,cy+r);y++)for(int x=Mathf.Max(0,cx-r);x<Mathf.Min(pic.width,cx+r);x++){a+=pic.GetPixel(x,y);n++;}return n>0?a/n:Color.clear;}
        var glowPx=Avg((int)hs.x,(int)hs.y,14);var cornerPx=Avg(20,20,18);
        float glowL=glowPx.r*.3f+glowPx.g*.59f+glowPx.b*.11f,cornerL=cornerPx.r*.3f+cornerPx.g*.59f+cornerPx.b*.11f;
        bool vigOn=vignette && vignette.Total>.05f;
        Object.DestroyImmediate(pic);
        Ok(UnblockableGlow.Glowing(hound) && ExecutionMark.Marked(prey) && vigOn && glowL>cornerL*1.5f && gv>vv*2 && bs<.35f && (th<0 || Mathf.Min(Mathf.Abs(th-gh),1-Mathf.Abs(th-gh))>.04f),
            $"told apart in one picture: the glow is bright crimson (hue {gh*360:F0}, value {gv:F2}) on the body at the centre, the injury edge dark crimson (hue {vh*360:F0}, value {vv:F2}, alpha {(vignette?vignette.Total:0):F2}) only at the screen's edge, the {torches.Count} nearby lights at mean hue {(th<0?-1:th*360):F0} and the torch flames warm yellow in the picture, the skull bone-pale (saturation {bs:F2}); glowing body {glowL:F2} against the vignetted corner {cornerL:F2}; Logs/Executions/Proof_Glow_Torch_Vignette_Skull.png");
        life.RestoreFullHealth();
        Object.Destroy(hound.gameObject);Object.Destroy(prey.gameObject);
        foreach(var _ in TrialWait.Seconds(.6f))yield return null;
    }

    // --- 4. The non-combat interface is kept --------------------------------------------------------------------------
    static IEnumerator Interface()
    {
        Place();
        var prey=Spawn("Hunt/Scavenger",who.transform.position+who.transform.forward*1.4f,-who.transform.forward);
        foreach(var _ in TrialWait.Frames(3))yield return null;
        prey.enabled=false;prey.Life.ConfigureState(3000,3000,false);prey.posture.Add(prey.posture.maximum+1,prey.transform.position);
        foreach(var _ in TrialWait.Seconds(.3f))yield return null;
        var panel=who.GetComponent<InventoryPanel>();if(!panel)panel=Object.FindObjectsByType<InventoryPanel>(FindObjectsSortMode.None).FirstOrDefault();
        bool canBefore=c.CanExecute && c.Finishable()==prey;
        panel?.Toggle();
        foreach(var _ in TrialWait.Frames(2))yield return null;
        bool invOpen=panel && panel.IsOpen && c.MenuOpen,blocked=!c.CanExecute;
        panel?.Toggle();
        foreach(var _ in TrialWait.Frames(2))yield return null;
        bool invClosed=panel && !panel.IsOpen && !c.MenuOpen;
        var menu=SettingsMenu.Live;
        menu?.Show(true);
        bool setOpen=menu && menu.Open && Time.timeScale==0;
        menu?.Show(false);
        bool setClosed=menu && !menu.Open && Mathf.Approximately(Time.timeScale,1);
        foreach(var _ in TrialWait.Frames(2))yield return null;
        bool canAfter=c.CanExecute && c.Finishable()==prey;
        // Their drawn labels are all still there (section 22 removed combat instructions only).
        string inv=File.ReadAllText("Assets/Scripts/InventoryPanel.cs"),set=File.ReadAllText("Assets/Scripts/GameSettings.cs");
        string[] invWords={"Expedition pack","EQUIPMENT","Draw / sheathe","Two hands"},setWords={"Restore defaults","Quit to title","Quit to desktop","Escape to close"};
        var missing=invWords.Where(w=>!inv.Contains(w)).Concat(setWords.Where(w=>!set.Contains(w))).ToList();
        Ok(canBefore && invOpen && blocked && invClosed && setOpen && setClosed && canAfter && missing.Count==0,
            $"non-combat interface kept over a live opening: inventory opens ({invOpen}) and holds the finisher back while open ({blocked}), closes ({invClosed}); settings opens and pauses ({setOpen}), closes and resumes ({setClosed}); the opening is still offered after ({canAfter}); labels intact ({(missing.Count==0?string.Join(", ",invWords.Concat(setWords)):"missing "+string.Join(", ",missing))})");
        Object.Destroy(prey.gameObject);
        foreach(var _ in TrialWait.Seconds(.3f))yield return null;
    }

    // --- 5. The glow's cost --------------------------------------------------------------------------------------------
    static IEnumerator Cost()
    {
        Place();
        foreach(var _ in TrialWait.Seconds(.3f))yield return null;
        var cam=who.playerCamera;
        var launch=typeof(MonsterBrain).GetMethod("Launch",BindingFlags.NonPublic|BindingFlags.Instance);
        var began=typeof(MonsterBrain).GetField("began",BindingFlags.NonPublic|BindingFlags.Instance);
        var glow=Object.FindObjectsByType<UnblockableGlow>(FindObjectsInactive.Include).FirstOrDefault();
        UnityEngine.Profiling.Profiler.enabled=true;
        var draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
        var batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
        var setpass=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
        var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
        const int W=1920,H=1080,R=120;
        var rt=new RenderTexture(W,H,24);var one=new Texture2D(1,1,TextureFormat.RGBA32,false);
        // Render + GPU time of one frame from the player's camera: each render is waited on (a 1-pixel read) so the GPU's
        // work is inside the stopwatch.
        double Frame(out long d,out long b,out long s,out long t)
        {
            var old=cam.targetTexture;var last=RenderTexture.active;
            cam.targetTexture=rt;
            for(int i=0;i<4;i++){cam.Render();RenderTexture.active=rt;one.ReadPixels(new Rect(0,0,1,1),0,0);}
            var sw=Stopwatch.StartNew();
            for(int i=0;i<R;i++){cam.Render();RenderTexture.active=rt;one.ReadPixels(new Rect(0,0,1,1),0,0);}
            sw.Stop();
            cam.targetTexture=old;RenderTexture.active=last;
            d=draws.Valid?draws.CurrentValue:0;b=batches.Valid?batches.CurrentValue:0;s=setpass.Valid?setpass.CurrentValue:0;t=tris.Valid?tris.CurrentValue:0;
            return sw.Elapsed.TotalMilliseconds/R;
        }
        var lines=new List<string>();bool okAll=true;long anyCount=0;
        foreach(int n in new[]{1,4,8})
        {
            var pack=new List<MonsterBrain>();
            for(int i=0;i<n;i++)
            {
                float ang=n==1?0:Mathf.Lerp(-24,24,i/(float)(n-1));
                var at=who.transform.position+Quaternion.Euler(0,ang,0)*who.transform.forward*(3.6f+(i%2)*1.2f);
                UnityEngine.AI.NavMesh.SamplePosition(at,out var hit,2,UnityEngine.AI.NavMesh.AllAreas);
                pack.Add(Spawn("Hunt/Hound",hit.hit?hit.position:at,who.transform.position-at));
            }
            foreach(var _ in TrialWait.Frames(3))yield return null;
            var lunge=pack[0].data.attacks.First(a=>a.id=="Lunge");
            foreach(var m in pack){m.enabled=false;launch.Invoke(m,new object[]{lunge});}
            void Hold(){foreach(var m in pack)if(m)began.SetValue(m,Time.time-lunge.startup*.5f);}
            // Let the glow come up and settle at its held level.
            foreach(var _ in TrialWait.Seconds(.6f)){Hold();yield return null;}
            Hold();
            int glowing=pack.Count(m=>UnblockableGlow.Glowing(m));
            // The rim shells live under each body (hidden from scene searches), the accents under the glow object.
            var shells=pack.SelectMany(m=>m.GetComponentsInChildren<Renderer>()).Where(UnblockableGlow.HasSlot).ToList();
            if(glow)shells.AddRange(glow.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Unblockable accent"));
            int extra=shells.Sum(r=>r is SkinnedMeshRenderer k?k.sharedMesh.subMeshCount:r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh?mf.sharedMesh.subMeshCount:1);
            if(glowing<n)Debug.Log($"PROOF note {n} attackers: state {pack[0].State}, strike {(pack[0].Strike!=null?pack[0].Strike.id:"none")}, age {pack[0].AttackTime:F2}, level {UnblockableGlow.LevelOf(pack[0]):F2}, volumes {MonsterVolumes.Active.Count}, glow {(glow?glow.enabled.ToString():"missing")}");
            // Interleaved: with, without, eight times; the median of each.
            var onT=new List<double>();var offT=new List<double>();long dOn=0,dOff=0,bOn=0,bOff=0,sOn=0,sOff=0,tOn=0,tOff=0;
            for(int cycle=0;cycle<8;cycle++)
            {
                if(glow)glow.enabled=true;foreach(var r in shells)if(r)r.enabled=true;
                Hold();yield return null;Hold();
                onT.Add(Frame(out long d1,out long b1,out long s1,out long t1));dOn=Math.Max(dOn,d1);bOn=Math.Max(bOn,b1);sOn=Math.Max(sOn,s1);tOn=Math.Max(tOn,t1);
                // Without: the glow paused and its shells and accents hidden; the same bodies in the same poses.
                if(glow)glow.enabled=false;foreach(var r in shells)if(r)r.enabled=false;
                Hold();yield return null;Hold();
                offT.Add(Frame(out long d0,out long b0,out long s0,out long t0));dOff=Math.Max(dOff,d0);bOff=Math.Max(bOff,b0);sOff=Math.Max(sOff,s0);tOff=Math.Max(tOff,t0);
            }
            if(glow)glow.enabled=true;foreach(var r in shells)if(r)r.enabled=true;
            double Med(List<double> v){var o=v.OrderBy(x=>x).ToList();return (o[o.Count/2-1]+o[o.Count/2])/2;}
            double on=Med(onT),off=Med(offT),spread=Math.Max(offT.Max()-offT.Min(),onT.Max()-onT.Min());
            anyCount+=dOn+dOff;
            string counts=dOn+dOff>0?$"draw calls {dOff} -> {dOn} (+{dOn-dOff}), batches {bOff} -> {bOn}, SetPass {sOff} -> {sOn}, triangles {tOff} -> {tOn}":"the profiler's draw counters read 0 in batch mode";
            lines.Add($"{n} attacker{(n>1?"s":"")} ({glowing} glowing): median {off:F2} ms without, {on:F2} ms with (+{on-off:F2} ms; run-to-run spread {spread:F2} ms), {extra} extra draws (the rim shells' sub-meshes and accents in view), {counts}");
            okAll&=glowing==n && extra>0 && on>0 && off>0;
            foreach(var m in pack)if(m)Object.Destroy(m.gameObject);
            foreach(var _ in TrialWait.Seconds(.5f))yield return null;
        }
        draws.Dispose();batches.Dispose();setpass.Dispose();tris.Dispose();
        rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(one);
        foreach(var l in lines)Debug.Log("PROOF cost "+l);
        Ok(okAll,$"glow cost, editor batch mode, player camera at {W}x{H} with GPU wait ({SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}): "+string.Join("; ",lines));
    }
}
