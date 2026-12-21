using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// UI overhaul C01, the pack (dungeon-ui-art-director).
//   -executeMethod UiCheck.Inventory [-uiShots <folder>]   prints "UI results N checks, M failures"
// Plays the dungeon on a fixed seed, stands the player half way up a staircase and tries the pack's logic: what is offered
// for each kind of item, one command one result, the focus the nearest item inherits, the load a drop would leave, refusals
// that name their reason and keep the selection (and agree with what the Inventory really does), pages, hover that changes
// nothing, input ownership and the cursor given back, the layout at five screen shapes and two text sizes. It also paints
// the pack over the player's own view into images (UiGuild's render-texture backend; IMGUI is not drawn in batch mode):
// these are for looking at while designing, the real captures come from the player build (UiShots).
[InitializeOnLoad]
public static partial class UiCheck
{
    const string Key="Dungeon.UiCheck";
    static int count,errors,frame=-1;
    static IEnumerator<object> job;
    static UiCheck(){if(SessionState.GetString(Key,"")!="")EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("UI FAIL "+what);}else Debug.Log("UI ok "+what);}
    public static void Inventory()=>Begin("inventory");
    static void Begin(string mode)
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("UiCheck runs in batch mode");
        SessionState.SetString(Key,mode);
        SessionState.SetInt("Kista.Seed",int.Parse(Arg("-uiSeed","3")));
        SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        try{job??=PackTrial();if(job.MoveNext())return;}
        catch(Exception e){Debug.LogException(e);errors++;}
        try{Restore();}catch(Exception e){Debug.LogException(e);}
        SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"UI results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }

    static PlayerAttack p;static global::Inventory bag;static InventoryPanel pack;static CombatController combat;
    static string shots;static bool reducedWas;static float scaleWas,maxWas;static int capacityWas;
    static void Restore()
    {
        UiGuild.ThawClock();UiGuild.StagePointer(null);KeysEnd();
        GameSettings.ReducedMotion=reducedWas;GameSettings.Scale=scaleWas;
        if(bag){bag.baseMaxWeight=maxWas;bag.capacity=capacityWas;}
    }
    static ItemDefinition Def(string name)=>Resources.Load<ItemDefinition>("Loadout/"+name);
    static int Add(ItemDefinition d,int n=1){if(!d)return -1;bag.AddItem(d.Create(n));return bag.items.FindLastIndex(i=>i.definition==d);}
    static IEnumerable<object> Ready(){for(int i=0;i<150 && !combat.CanChangeGear;i++)yield return null;}
    static void Fresh(){if(pack.IsOpen)pack.Close();bag.ClearItems();}
    // The pack over the player's own view, as an image.
    static void Shot(string name,int W=1920,int H=1080,bool panel=true,Vector2? pointer=null)
    {
        if(string.IsNullOrEmpty(shots))return;
        var cam=p.playerCamera;
        var last=RenderTexture.active;var old=cam.targetTexture;
        var rt=RenderTexture.GetTemporary(W,H,24);
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        try
        {
            cam.targetTexture=rt;cam.Render();cam.targetTexture=old;
            if(panel)
            {
                UiGuild.Begin(rt);
                try{UiGuild.StagePointer(pointer);pack.Paint(W,H);}
                finally{UiGuild.End();UiGuild.Alpha=1;UiGuild.Dry=false;}
            }
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,W,H),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(shots,name+".png"),tex.EncodeToPNG());
        }
        finally{cam.targetTexture=old;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);}
    }
    // The pack alone on a clear page: which pixels it touches (for "the middle stays open" and "no dimmer").
    static Color32[] Footprint(int W,int H)
    {
        var last=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(W,H,0,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(W,H,TextureFormat.RGBA32,false);
        try
        {
            RenderTexture.active=rt;GL.Clear(true,true,new Color(1,0,1,1));
            UiGuild.Begin(rt);
            try{pack.Paint(W,H);}finally{UiGuild.End();UiGuild.Alpha=1;UiGuild.Dry=false;}
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,W,H),0,0);tex.Apply();
            return tex.GetPixels32();
        }
        finally{RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);}
    }
    static bool Untouched(Color32 c)=>c.r>250 && c.g<5 && c.b>250;
    static int settles;
    // Holds the presentation clock still at a later moment each time, so every earlier animation and flash has ended.
    static void Settle(){UiGuild.FreezeClock(Time.unscaledTime+30*++settles);}

    static IEnumerator<object> PackTrial()
    {
        Time.captureFramerate=30;
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<InventoryPanel>() && KistaWorld.Live && KistaWorld.Live.Rooms.Length>0,120f))yield return null;
        for(int i=0;i<45;i++)yield return null;
        p=DungeonParty.Local<PlayerAttack>();pack=DungeonParty.Local<InventoryPanel>();
        Ok(p && pack,"the player has a pack panel in the dungeon");
        if(!p || !pack)yield break;
        bag=p.GetComponent<global::Inventory>();combat=p.GetComponent<CombatController>();
        shots=Arg("-uiShots","");if(shots!="")Directory.CreateDirectory(shots);
        reducedWas=GameSettings.ReducedMotion;scaleWas=GameSettings.Scale;maxWas=bag.baseMaxWeight;capacityWas=bag.capacity;
        GameSettings.ReducedMotion=false;GameSettings.Scale=1;
        SaveVault.Enabled=false;NoviceGrace.Enabled=false;StartingArmory.Enabled=false;
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);CharacterSkills.ResetCharacter();
        p.GetComponent<Health>().Invulnerable=true;
        foreach(var s in UnityEngine.Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))s.gameObject.SetActive(false);
        foreach(var m in MonsterBrain.Living.ToArray())if(m)m.gameObject.SetActive(false);
        DayClock.SetHour(13);
        // Half way up a staircase of the fixed seed, looking up it.
        var w=KistaWorld.Live;
        bool stairs=Arg("-uiWay","flat")=="stairs";
        // A level stretch of corridor by default (the game refuses to set long things down on a slope: DropPlacement); the stairs on request.
        var way=w.plan.ways.Where(x=>(x.style=="Stairs")==stairs && x.steps!=null && x.steps.Length>4).OrderBy(x=>Mathf.Abs(x.steps[x.steps.Length/2+1].y-x.steps[x.steps.Length/2-1].y)).ThenByDescending(x=>x.steps.Length).FirstOrDefault()??w.plan.ways.First(x=>x.steps!=null && x.steps.Length>2);
        Debug.Log($"UI DATA standing in way {w.plan.ways.IndexOf(way)} style {way.style??"plain"} with {way.steps.Length} steps, rise here {way.steps[way.steps.Length/2+1].y-way.steps[way.steps.Length/2-1].y:0.00} m");
        int mid=way.steps.Length/2;
        var a=w.transform.TransformPoint(way.steps[mid]);var b=w.transform.TransformPoint(way.steps[mid+1]);var c=w.transform.TransformPoint(way.steps[mid-1]);
        if(UnityEngine.AI.NavMesh.SamplePosition(a,out var hit,3,UnityEngine.AI.NavMesh.AllAreas))a=hit.position;
        var up=b.y>=c.y?b:c;var dir=Vector3.ProjectOnPlane(up-a,Vector3.up);
        var cc=p.GetComponent<CharacterController>();
        cc.enabled=false;p.transform.SetPositionAndRotation(a+Vector3.up*.05f,Quaternion.LookRotation(dir));cc.enabled=true;
        var input=p.GetComponent<StarterAssets.StarterAssetsInputs>();if(input){input.cursorInputForLook=false;input.look=Vector2.zero;}
        for(int i=0;i<60;i++)yield return null;
        var cam=p.playerCamera.transform;

        ItemDefinition sword=Def("Mace"),ward=Def("Ward"),hauberk=Def("Hauberk"),arrow=Def("Arrow"),ore=Def("Ore"),staff=Def("Staff"),great=Def("Greatsword"),torch=Def("Torch"),dagger=Def("Dagger");
        var all=Resources.LoadAll<ItemDefinition>("");
        var stack=new[]{arrow,ore}.Concat(all).FirstOrDefault(d=>d && d.slot==GearSlot.None && d.stackLimit>=6 && d.worldPrefab && d.worldPrefab.TryGetComponent<LootItem>(out _) && d.worldPrefab.TryGetComponent<Collider>(out _));
        // What the game will not put down (no loot body): the panel must say so instead of offering it.
        var fixedThing=all.FirstOrDefault(d=>d.worldPrefab && !(d.worldPrefab.TryGetComponent<LootItem>(out _) && d.worldPrefab.TryGetComponent<Collider>(out _)));
        Debug.Log($"UI DATA cannot be dropped (prefab without a loot body): {string.Join(", ",all.Where(d=>d.worldPrefab && !(d.worldPrefab.TryGetComponent<LootItem>(out _) && d.worldPrefab.TryGetComponent<Collider>(out _))).Select(d=>d.name))}");
        Ok(sword && ward && hauberk && stack,$"the catalogue has a one-handed weapon, a shield, a hauberk and a stackable ({(stack?stack.displayName:"none")}); {all.Length} definitions, {all.Count(d=>!d.icon)} without a picture of their own ({string.Join(", ",all.Where(d=>!d.icon).Select(d=>d.name).Take(40))})");
        Debug.Log($"UI DATA pictures that are entirely clear (drawn as unknown, with the name): {string.Join(", ",all.Where(d=>d.icon && UiGuild.Blank(d.icon)).Select(d=>d.name))}");
        Ok(UiGuild.MissingMarks==0,$"every guild mark the pack asks for is an asset ({UiGuild.MissingMarks} missing)");
        bag.baseMaxWeight=400;
        // Which stackable things the game really puts down from here (Inventory.DropAny, the same call the old panel made).
        {
            var at=p.transform.position+Vector3.up*.72f+p.transform.forward*1.05f;var fellList=new List<string>();ItemDefinition good=null;
            var some=new[]{arrow,ore}.Concat(all.Where(x=>x.slot==GearSlot.None && x.stackLimit>=6 && x.worldPrefab)).Distinct().Take(8).ToList();
            foreach(var d in some.Concat(some))
            {
                if(!d)continue;
                bag.ClearItems();bag.AddItem(d.Create(2));
                bool fell=bag.DropAny(0,1,at);
                fellList.Add($"{d.name} {(fell?"drops":"refused")} (box {(d.worldPrefab.TryGetComponent<Collider>(out var col)?col.bounds.size.ToString("0.00"):"none")})");
                if(fell && !good)good=d;
                yield return null;
                foreach(var l in UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(l.Loose)UnityEngine.Object.Destroy(l.gameObject);
                yield return null;
            }
            Debug.Log($"UI DATA dropping one of a stack straight through the Inventory, standing here: {string.Join(", ",fellList)}");
            if(good)stack=good;
        }

        // ---- input ownership and the cursor ----------------------------------------------------------------------------
        Fresh();Add(sword);Add(stack,5);
        foreach(var _ in Ready())yield return null;
        Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        var lockWas=Cursor.lockState;bool visibleWas=Cursor.visible;
        var pos0=cam.position;var rot0=cam.rotation;float fov0=p.playerCamera.fieldOfView;
        Shot("closed",1920,1080,false);
        pack.Toggle();yield return null;
        Ok(pack.IsOpen && combat.MenuOpen,"I opens the pack and the pack owns the menu");
        Ok(Cursor.lockState==CursorLockMode.None && Cursor.visible,"open: the pointer is free and shown");
        pack.Close();yield return null;
        Ok(!pack.IsOpen && !combat.MenuOpen && Cursor.lockState==lockWas && Cursor.visible==visibleWas,$"closed: the menu is released and the cursor is as it was ({Cursor.lockState}, visible {Cursor.visible}; before {lockWas}, {visibleWas})");
        int opened=0;
        for(int i=0;i<20;i++){pack.Toggle();if(pack.IsOpen)opened++;if(i%3==0)yield return null;pack.Toggle();if(i%2==0)yield return null;}
        yield return null;
        Ok(opened==20 && !pack.IsOpen && !combat.MenuOpen && Cursor.lockState==lockWas && Cursor.visible==visibleWas,$"20 rapid open and close: opened {opened} times, ends closed, menu released, cursor as before");
        Ok((cam.position-pos0).magnitude<.002f && Quaternion.Angle(cam.rotation,rot0)<.05f && Mathf.Approximately(p.playerCamera.fieldOfView,fov0),
            $"the view did not move through all of it (moved {(cam.position-pos0).magnitude:0.0000} m, turned {Quaternion.Angle(cam.rotation,rot0):0.000} deg, field of view {p.playerCamera.fieldOfView:0.0})");
        pack.Toggle();pack.Toggle();pack.Toggle();yield return null;
        Ok(pack.IsOpen,"three toggles inside one frame leave it open (each press is one result)");
        pack.Close();

        // ---- empty, one item, last item removed ----------------------------------------------------------------------------
        Fresh();pack.Toggle();Settle();yield return null;
        Ok(pack.Chosen==null && pack.Rows().Count==0 && pack.Selected==0,"empty pack: nothing chosen and no action offered");
        Ok(!pack.Do(PackAct.DropAll) && !pack.Do(PackAct.Equip),"empty pack: a command does nothing");
        Shot("empty");
        pack.Close();Add(stack,1);pack.Toggle();Settle();yield return null;
        var only=pack.Rows();
        Ok(pack.Chosen==bag.items[0] && only.Count==1 && only[0].act==PackAct.DropAll && only[0].danger,$"one plain item: only Drop is offered ({string.Join(", ",only.Select(r=>r.label))})");
        Shot("one_item");
        int rev=bag.Revision;
        Ok(pack.Do(PackAct.DropAll) && bag.items.Count==0 && pack.Chosen==null && pack.Rows().Count==0 && pack.FocusZone==0,$"last item dropped: the pack is empty, nothing is chosen, the focus is back on the grid ({pack.Notice})");
        foreach(var l in UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(l.Loose)UnityEngine.Object.Destroy(l.gameObject);
        pack.Close();

        // ---- an odd stack: split, merge, drop with the load shown first ------------------------------------------------------
        Fresh();int si=Add(stack,5);Add(torch?torch:sword);pack.Toggle();Settle();pack.Select(si);yield return null;
        var rows=pack.Rows();
        var split=rows.FirstOrDefault(r=>r.act==PackAct.Split);
        Ok(split.act==PackAct.Split && split.note=="3 + 2" && split.why==null,$"odd stack of 5: Split half says what it makes ({split.note})");
        Ok(rows.Count(r=>r.danger)==3 && rows.Where(r=>r.danger).All(r=>rows.IndexOf(r)>rows.FindLastIndex(x=>!x.danger)),"the three drops come after every harmless action (they are drawn apart)");
        float wBefore=bag.currentWeight;rev=bag.Revision;int n0=bag.items.Count;
        Ok(pack.Do(PackAct.Split) && bag.items.Count==n0+1 && bag.items[si].quantity==3 && bag.items[^1].quantity==2 && Mathf.Approximately(bag.currentWeight,wBefore) && bag.Revision==rev+1 && pack.Chosen==bag.items[si],
            $"split: 3 and 2, weight unchanged ({bag.currentWeight:0.##}), counted once (revision +{bag.Revision-rev}), the stack stays chosen");
        Ok(pack.Do(PackAct.Move) && pack.Moving,"Move / merge takes the stack up");
        rev=bag.Revision;
        Ok(pack.MoveTo(bag.items.Count-1) && !pack.Moving && bag.items.Count==n0 && pack.Chosen.quantity==5 && bag.Revision==rev+1 && Mathf.Approximately(bag.currentWeight,wBefore),
            $"merge: one stack of {pack.Chosen.quantity} again, counted once, the merged stack is chosen");
        pack.Select(bag.items.FindIndex(i=>i.definition==stack));pack.Focus(1,pack.Rows().FindIndex(r=>r.act==PackAct.DropHalf));
        var half=pack.Rows().First(r=>r.act==PackAct.DropHalf);
        Ok(Mathf.Approximately(half.loadAfter,bag.currentWeight-stack.weight*2) && half.note=="2",$"Drop half shows the load it would leave before it is pressed ({bag.currentWeight:0.#} to {half.loadAfter:0.#} lb for {half.note})");
        Shot("stack_drop_preview");
        float expect=half.loadAfter;rev=bag.Revision;
        Ok(pack.Do(PackAct.DropHalf) && Mathf.Abs(bag.currentWeight-expect)<.001f && pack.Chosen!=null && pack.Chosen.quantity==3,$"and leaves exactly that ({bag.currentWeight:0.##} lb), 3 still chosen ({pack.Notice})");
        // Hover spends nothing.
        rev=bag.Revision;int goldWas=bag.gold;
        for(int k=0;k<Enum.GetValues(typeof(PackAct)).Length+InventoryPanel.PerPage;k++)
        {
            var at=k<InventoryPanel.PerPage?pack.Cell(k,1920,1080).center:new Vector2(pack.RightField.center.x,pack.RightField.y+40+k*22);

            UiGuild.StagePointer(at);Footprint(1920,1080);UiGuild.StagePointer(null);
        }
        Ok(bag.Revision==rev && bag.gold==goldWas,"pointing at every slot and every action changes nothing");
        foreach(var l in UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(l.Loose)UnityEngine.Object.Destroy(l.gameObject);
        pack.Close();

        // ---- the nearest item inherits the focus -----------------------------------------------------------------------------
        Fresh();Add(stack,2);Add(torch?torch:sword);Add(dagger?dagger:ward);pack.Toggle();Settle();yield return null;
        var third=bag.items[2];var first=bag.items[0];
        pack.Select(1);
        Ok(pack.Do(PackAct.DropAll) && pack.Selected==1 && pack.Chosen==third,"the middle item goes: the one that slid into its place is chosen");
        yield return null;
        foreach(var l in UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(l.Loose)UnityEngine.Object.Destroy(l.gameObject);
        yield return null;
        bool lastWent=pack.Do(PackAct.DropAll);
        Ok(lastWent && pack.Selected==0 && pack.Chosen==first,$"the last item goes: the one before it is chosen (dropped {lastWent}, selected {pack.Selected}, \"{pack.Notice}\")");
        Ok(InventoryPanel.Inherit(5,3)==2 && InventoryPanel.Inherit(0,0)==0 && InventoryPanel.Inherit(1,4)==1,"focus inheritance holds at the ends");
        foreach(var l in UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(l.Loose)UnityEngine.Object.Destroy(l.gameObject);
        pack.Close();

        if(fixedThing)
        {
            Fresh();int fi=Add(fixedThing,Mathf.Min(2,fixedThing.stackLimit));pack.Toggle();Settle();pack.Select(fi);yield return null;
            var dropRow=pack.Rows().Last();int had=bag.items[fi].quantity;
            Ok(dropRow.danger && dropRow.why!=null && !pack.Do(dropRow.act) && bag.items.Count==1 && bag.items[0].quantity==had && pack.NoticeRefused,$"{fixedThing.displayName} has no body to become on the ground: its Drop is shown unavailable with the reason (\"{dropRow.why}\") and pressing it changes nothing");
            pack.Focus(1,pack.Rows().Count-1);Shot("cannot_drop");
            pack.Close();
        }

        // ---- equipped, stowed, an invalid hand ------------------------------------------------------------------------------
        Fresh();int sw=Add(sword);int wa=Add(ward);int ha=Add(hauberk);Add(stack,4);
        foreach(var _ in Ready())yield return null;
        pack.Toggle();Settle();pack.Select(sw);yield return null;
        rev=bag.Revision;
        var firstRow=pack.Rows()[0];bool equipped=pack.Do(firstRow.act);
        Ok(firstRow.act is PackAct.Equip or PackAct.MainHand && equipped && bag.items[sw].equipped && bag.Gear(GearSlot.MainHand)==bag.items[sw],$"the first action ({firstRow.label}) puts the weapon in the main hand ({string.Join(", ",pack.Rows().Select(r=>r.label))}; {pack.Notice})");
        foreach(var _ in Ready())yield return null;
        Ok(pack.Rows().Any(r=>r.act==PackAct.Unequip) && pack.Rows().Any(r=>r.act==PackAct.Draw && r.label=="Sheathe") && !pack.Rows().Any(r=>r.act==PackAct.Equip),"an equipped weapon offers Unequip and Sheathe, not Equip");
        UiGuild.FreezeClock(pack.SealAt+.3f);Shot("equipped_seal");Settle();
        Ok(pack.Do(PackAct.Draw) && bag.items[sw].sheathed && bag.items[sw].equipped,"Sheathe stows it: still equipped, put away");
        foreach(var _ in Ready())yield return null;
        Ok(pack.Rows().Any(r=>r.act==PackAct.Draw && r.label=="Draw"),"a stowed weapon offers Draw");
        Shot("stowed");
        Ok(pack.Do(PackAct.Draw) && !bag.items[sw].sheathed,"Draw brings it back");
        foreach(var _ in Ready())yield return null;
        // The hauberk dragged onto the main hand.
        pack.Select(ha);pack.DragBegin(ha);
        Ok(pack.Dragging && !pack.Fits(bag.items[ha],GearSlot.MainHand) && pack.Fits(bag.items[wa],GearSlot.OffHand),"dragging: the hands say beforehand which of them would take the item");
        Shot("dragging",1920,1080,true,pack.HandRect(GearSlot.OffHand).center+new Vector2(40,6));
        rev=bag.Revision;
        bool onHand=pack.DragOnHand(GearSlot.MainHand);
        Ok(!onHand && pack.NoticeRefused && pack.Notice.Contains("not the main hand") && pack.Chosen==bag.items[ha] && !bag.items[ha].equipped && bag.Revision==rev && !pack.Dragging,
            $"an invalid hand refuses, says why and keeps the selection: \"{pack.Notice}\"");
        UiGuild.FreezeClock(UiGuild.Now+.2f);Shot("rejected");Settle();
        pack.DragBegin(ha);pack.DragCancel();
        Ok(!pack.Dragging && bag.Revision==rev && pack.Chosen==bag.items[ha],"a drag released outside every target does nothing");
        pack.DragBegin(wa);
        Ok(pack.DragOnHand(GearSlot.OffHand) && bag.items[wa].equipped && !pack.NoticeRefused,"the shield dragged to the off hand is equipped");
        foreach(var _ in Ready())yield return null;
        pack.Select(ha);Ok(pack.Do(PackAct.Equip) && bag.items[ha].equipped,"the hauberk is put on from its own action");
        foreach(var _ in Ready())yield return null;
        pack.Select(sw);pack.Focus(0);
        Shot("open");
        Shot("open_1280x720",1280,720);Shot("open_2560x1440",2560,1440);Shot("open_1920x1200",1920,1200);Shot("open_3440x1440",3440,1440);
        // Middle open, no dimmer: the pixels the pack touches.
        {
            var px=Footprint(1920,1080);
            int touchedMid=0,mid0=(int)(1920*.36f),mid1=(int)(1920*.70f);
            for(int y=0;y<1080;y+=4)for(int x=mid0;x<mid1;x+=4)if(!Untouched(px[y*1920+x]))touchedMid++;
            bool corners=Untouched(px[5*1920+5]) && Untouched(px[5*1920+1914]) && Untouched(px[1074*1920+5]) && Untouched(px[1074*1920+960]) && Untouched(px[540*1920+960]);
            Ok(touchedMid==0 && corners,$"1920x1080: the middle of the screen (36% to 70% of its width) is untouched by the pack ({touchedMid} pixels), and nothing dims the corners or the centre");
        }
        GameSettings.ReducedMotion=true;UiGuild.ThawClock();
        Ok(UiGuild.Go(UiGuild.Now,1)==1 && UiGuild.Go(UiGuild.Now-.2f,.3f,true)==1,"reduced motion: a movement arrives at once and a fade keeps a third of its time");
        GameSettings.ReducedMotion=false;Settle();
        // A two-handed weapon with the shield on.
        if(great)
        {
            int gi=Add(great);pack.Select(gi);
            string why=pack.WhyNotEquip(gi,GearSlot.MainHand);
            bool did=bag.Equip(gi,GearSlot.MainHand);
            Ok((why==null)==did,$"the greatsword with a shield on: the panel's reason agrees with the Inventory ({(why??"allowed")}; equipped {did})");
            if(why!=null){pack.Focus(1,0);Shot("needs_both_hands");}
            foreach(var _ in Ready())yield return null;
        }
        pack.Close();

        // ---- every refusal agrees with the Inventory ----------------------------------------------------------------------------
        int agree=0,tried=0;var odd=new List<string>();
        var kinds=all.Where(d=>d.slot!=GearSlot.None).GroupBy(d=>(d.category,d.slot,Grips.Rule(d),Grips.IsConduit(d),d.light!=LightKind.None,global::Inventory.MeetsNeeds(d))).Select(g=>g.First()).ToList();
        foreach(var d in kinds)
            for(int scene=0;scene<2;scene++)
                foreach(var slot in new[]{d.slot,GearSlot.MainHand,GearSlot.OffHand}.Distinct())
                {
                    bag.ClearItems();
                    if(scene==1){int s=Add(ward);bag.Outfit(s);}
                    int i=Add(d);if(i<0)continue;
                    foreach(var _ in Ready())yield return null;
                    string why=pack.WhyNotEquip(i,slot);
                    bool did=bag.Equip(i,slot);
                    tried++;if((why==null)==did)agree++;else odd.Add($"{d.name} to {slot} with {(scene==1?"a shield on":"empty hands")}: panel \"{why??"allowed"}\", inventory {did}");
                }
        Ok(agree==tried && tried>20,$"{tried} equip attempts over {kinds.Count} kinds of gear: the panel's stated reason agrees with the Inventory every time ({string.Join("; ",odd.Take(6))})");
        foreach(var _ in Ready())yield return null;

        // ---- a full page, a second page, an item carried between pages ----------------------------------------------------------
        Fresh();bag.capacity=48;
        var plain=all.Where(d=>UiGuild.Picture(d) && d.worldPrefab).OrderBy(d=>d.name).Take(30).ToList();
        foreach(var d in plain.Take(24))bag.AddItem(d.Create(d.slot==GearSlot.None?Mathf.Min(d.stackLimit,7):1));
        pack.Toggle();Settle();yield return null;
        Ok(bag.items.Count==24 && pack.PageCount==2 && pack.Page==0,$"a full first page: {bag.items.Count} items, {pack.PageCount} pages for {bag.capacity} slots");
        Shot("full_page");
        // More of what is already there makes new stacks (unstackable things take a slot each).
        foreach(var d in plain.Where(x=>x.slot!=GearSlot.None).Take(8))bag.AddItem(d.Create());
        int n=bag.items.Count;
        Ok(n>24,$"an extra page holds the rest ({n} items)");
        pack.Select(n-1);
        Ok(pack.Page==1,"choosing an item on the second page shows that page");
        Shot("second_page");
        pack.Turn(-1);
        Ok(pack.Page==0 && pack.Selected<24,"turning back a page takes the selection with it");
        pack.Select(2);var carried=pack.Chosen;
        pack.Do(PackAct.Move);pack.Turn(1);
        Ok(pack.Moving && pack.Page==1 && pack.Chosen==carried,"an item being moved stays chosen while the page turns");
        Shot("moving_across_pages");
        Ok(pack.MoveTo(n-1) && pack.Chosen==carried && pack.Selected==n-1 && pack.Page==1 && !pack.Moving,"set down on the second page: it is there, chosen and in view");
        rev=bag.Revision;pack.Do(PackAct.Move);
        Ok(!pack.MoveTo(40) && !pack.Moving && bag.Revision==rev && !pack.NoticeRefused && pack.Notice.Length>0,$"an empty slot is not a place: nothing moves and the panel says why without a knock (\"{pack.Notice}\")");
        pack.Close();

        // ---- long names, a thing with no definition, worn and broken gear --------------------------------------------------------
        Fresh();bag.capacity=24;
        int li=Add(sword);bag.items[li].itemName="Oathkeeper's Reforged Sovereign Longsword of the Azure Depths";bag.items[li].grade=2;
        bag.items.Add(new LootItemData("Unidentified waterlogged reliquary fragment",40,3.5f){quantity=3});
        int wi=Add(ward),hi=Add(hauberk);
        bag.items[li].wear=sword.durability*.85f;
        if(hauberk.durability>0)bag.items[hi].wear=hauberk.durability;
        bag.Refresh();
        pack.Toggle();Settle();pack.Select(li);yield return null;
        float u=InventoryPanel.UnitFor(1920,1080);
        Ok(UiGuild.Lines(bag.items[li].itemName,27*u,true,(440-52-84)*u,2).Count==2 && UiGuild.Width(UiGuild.Fit(bag.items[1].itemName,13*u,false,76*u),13*u)<=76*u+1,"a long name wraps to two lines beside its picture and is cut cleanly under a slot");
        Shot("long_name");
        pack.Select(1);
        var unknownRows=pack.Rows();
        Ok(unknownRows.All(r=>r.act!=PackAct.Equip) && unknownRows.Any(r=>r.act==PackAct.Split),"a thing with no definition can be split, moved and dropped, never equipped");
        Shot("unknown_item");
        pack.Select(hi);
        Ok(CombatTuning.Live.durability?bag.Condition(bag.items[hi])<=0 && bag.Condition(bag.items[li])<=CombatTuning.Live.wornAt:true,$"worn and broken gear is in the pack for the capture (weapon {bag.Condition(bag.items[li]):P0}, hauberk {bag.Condition(bag.items[hi]):P0})");
        Shot("worn_broken");
        GameSettings.Scale=1.6f;
        Shot("large_text_160");Shot("large_text_160_1280x720",1280,720);
        foreach(var size in new[]{(1280,720),(1920,1080),(2560,1440),(1920,1200),(3440,1440),(1280,1024)})
            foreach(float scale in new[]{1f,1.6f})
            {
                GameSettings.Scale=scale;
                Footprint(size.Item1,size.Item2);
                Rect lf=pack.LeftField,rf=pack.RightField;
                bool inside=lf.x>=0 && rf.xMax<=size.Item1 && lf.y>=0 && lf.yMax<=size.Item2 && rf.y>=0 && rf.yMax<=size.Item2+1;
                float gap=(rf.x-lf.xMax)/size.Item1;
                Ok(inside && gap>=.2f,$"{size.Item1}x{size.Item2} at text {scale:P0}: both fields on screen, pack {lf.width/size.Item1:P0} wide, hands {rf.width/size.Item1:P0}, open middle {gap:P0} (right field ends at {rf.yMax:0} of {size.Item2})");
            }
        GameSettings.Scale=1;
        Footprint(1920,1080);
        Ok(pack.LeftField.width/1920f is >=.30f and <=.36f && pack.RightField.width/1920f is >=.21f and <=.26f,$"1920x1080: the pack is {pack.LeftField.width/1920f:P1} wide and the hands {pack.RightField.width/1920f:P1} (brief: 30-36% and 21-26%)");
        foreach(var _ in PackKeys())yield return null;
        pack.Close();
        // The old panel is gone: no stock IMGUI control or full-screen fill is left in the pack's source.
        string src=File.ReadAllText("Assets/Scripts/InventoryPanel.cs")+File.ReadAllText("Assets/Scripts/InventoryPanelView.cs");
        Ok(!src.Contains("GUI.Button(") && !src.Contains("GUI.Label(") && !src.Contains("new Rect(0,0,Screen.width,Screen.height)") && src.Split(new[]{"GUI.Box("},StringSplitOptions.None).Length==2,
            "the pack's source has no stock button, label or full-screen fill left (one debug box remains, behind the developer view)");
        yield return null;
    }
}
