using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Searching a fallen player (FallenBody, BodyPanel), alone, with stand-in party members (the bodies a party's host makes for
// its guests, without a connection). A stand-in falls, the player walks up, presses use, sees its pack and takes things; every
// step counts the things on both sides. Then the host's side of a guest's order: a stand-in takes from the player's own body.
//   -executeMethod BodyLootCheck.Run [-bodyShots <folder>]   prints "BODY results N checks, M failures"
[InitializeOnLoad]
public static class BodyLootCheck
{
    const string Key="Dungeon.BodyLootCheck";
    static int count,errors,frame=-1;
    static IEnumerator<object> job;
    static BodyLootCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("BODY FAIL "+what);}else Debug.Log("BODY ok "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        SessionState.SetInt("Kista.Seed",3);SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying || frame==Time.frameCount)return;
        frame=Time.frameCount;
        if(job==null)
        {
            // Nothing here may touch a real save: a scratch folder, and saving off.
            var folder=Path.Combine(Path.GetTempPath(),"DungeonBodyLootCheck");Directory.CreateDirectory(folder);
            SaveVault.FolderOverride=folder;SaveVault.Enabled=false;
        }
        try{job??=Play();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        ControlBindings.SimClear();
        SessionState.SetBool(Key,false);SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Dungeon.Modifiers.Force");
        EditorApplication.update-=Tick;
        Debug.Log($"BODY results {count} checks, {errors} failures");
        EditorApplication.Exit(errors>0?1:0);
    }
    static ItemDefinition Def(string name)=>Resources.Load<ItemDefinition>("Loadout/"+name);
    static int Many(Inventory bag,string name)=>bag.items.Where(i=>i.itemName==name).Sum(i=>i.quantity);
    static NetworkTraveller Join(int id,PlayerAttack host,Vector3 where)=>(NetworkTraveller)typeof(NetworkTraveller).GetMethod("Spawn",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{id,host,where});
    static int All(params Inventory[] bags)=>bags.Sum(b=>b.items.Sum(i=>i.quantity));
    static bool Tidy(Inventory bag)=>bag.items.All(i=>i.quantity>0) && Mathf.Abs(bag.currentWeight-bag.items.Sum(i=>i.TotalWeight))<.01f;
    static int At(Inventory bag,string name)=>bag.items.FindIndex(i=>i.itemName==name);
    static IEnumerable<object> Tap(ControlAction a)
    {
        ControlBindings.SimPress(a);
        for(int i=0;i<3;i++)yield return null;
        ControlBindings.SimRelease(a);
        for(int i=0;i<3;i++)yield return null;
    }
    static void Shot(string folder,string name,Camera cam,BodyPanel panel)
    {
        if(folder=="")return;
        const int W=1920,H=1080;
        var last=RenderTexture.active;var old=cam.targetTexture;
        var rt=RenderTexture.GetTemporary(W,H,24);var tex=new Texture2D(W,H,TextureFormat.RGB24,false);
        cam.targetTexture=rt;cam.Render();cam.targetTexture=old;
        if(panel){UiGuild.Begin(rt);try{panel.Paint(W,H);}finally{UiGuild.End();UiGuild.Alpha=1;}}
        RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,W,H),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
        RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);
    }
    static IEnumerator<object> Play()
    {
        Time.captureFramerate=30;
        foreach(var _ in TrialWait.RealUntil(()=>DungeonParty.Local<InventoryPanel>() && KistaWorld.Live && KistaWorld.Live.Rooms.Length>0,120f))yield return null;
        foreach(var _ in TrialWait.Frames(45))yield return null;
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-bodyShots");
        string shots=at>=0 && at+1<args.Length?args[at+1]:"";if(shots!="")Directory.CreateDirectory(shots);
        NoviceGrace.Enabled=false;StartingArmory.Enabled=false;
        CharacterSkills.UseStore(CharacterSkills.SandboxKey);CharacterSkills.ResetCharacter();
        foreach(var b in UnityEngine.Object.FindObjectsByType<MonsterBrain>())b.gameObject.SetActive(false);
        var me=DungeonParty.Local<PlayerAttack>();var bag=me.GetComponent<Inventory>();var combat=me.GetComponent<CombatController>();
        var life=me.GetComponent<Health>();var cam=me.playerCamera;var motor=me.GetComponent<StarterAssets.FirstPersonController>();
        life.Invulnerable=true;
        bag.ClearItems();bag.capacity=24;bag.baseMaxWeight=200;
        ItemDefinition mace=Def("Mace"),arrow=Def("Arrow"),ore=Def("Ore"),hauberk=Def("Hauberk");
        string Mace=mace.Create().itemName,Arrow=arrow.Create().itemName,Ore=ore.Create().itemName,Mail=hauberk.Create().itemName;

        // ---- a party member falls ------------------------------------------------------------------------------------------
        var spot=me.transform.position+me.transform.forward*1.3f;
        var mate=Join(1,me,spot);
        foreach(var _ in TrialWait.Frames(10))yield return null;
        var their=mate.bag;their.baseMaxWeight=500;
        their.AddItem(mace.Create());their.AddItem(hauberk.Create());their.AddItem(arrow.Create(7));their.AddItem(ore.Create(3));
        their.items[At(their,Mace)].wear=5;
        Ok(their.Outfit(At(their,Mace)) && their.Outfit(At(their,Mail)),"the stand-in wears a mace and mail");
        int total=All(bag,their);
        var body=mate.GetComponent<PlayerAttack>();
        Ok(!FallenBody.Lying(body,me) && !FallenBody.InReach(me,body),"a living party member cannot be searched");
        Ok((me.GetComponent<BodyPanel>()??me.gameObject.AddComponent<BodyPanel>()) is var panel && !panel.Open(body) && !combat.MenuOpen,"nor does the panel open on one");
        mate.life.TakeDamage(9999);
        foreach(var _ in TrialWait.Seconds(3))yield return null;
        Ok(mate.life.IsDead && All(their)==12,$"falling takes nothing from the pack ({All(their)} things)");

        // ---- looking at it, and the use key ----------------------------------------------------------------------------------
        motor.enabled=false;
        me.transform.position+=Vector3.zero;
        void Aim(){cam.transform.LookAt(FallenBody.Where(body));}
        Aim();yield return null;Aim();
        bool sees=me.TryGetCenterHit(out var hit);
        string prompt=sees?BodyPanel.Prompt(hit.collider,me):null;
        Ok(prompt!=null && prompt.Contains("Search"),$"the prompt offers a search (\"{prompt}\", looking at {(sees?hit.collider.name:"nothing")}, {(FallenBody.Where(body)-me.transform.position).magnitude:F1} m away)");
        foreach(var _ in TrialWait.Until(()=>combat.CanInteract,4))yield return null;
        Aim();
        Shot(shots,"1-body",cam,null);
        foreach(var _ in Tap(ControlAction.Use)){if(!panel.IsOpen)Aim();yield return null;}
        Ok(panel.IsOpen && panel.Body==body && combat.MenuOpen,"use opens the fallen player's pack");
        foreach(var _ in TrialWait.Frames(12))yield return null;
        Shot(shots,"2-panel",cam,panel);

        // ---- taking ------------------------------------------------------------------------------------------------------------
        panel.Select(At(their,Arrow));
        Ok(panel.Do(BodyPanel.Act.TakeOne) && Many(bag,Arrow)==1 && Many(their,Arrow)==6 && All(bag,their)==total,"take one: one arrow moves, six stay");
        Ok(panel.Do(BodyPanel.Act.Take) && Many(bag,Arrow)==7 && Many(their,Arrow)==0 && bag.items.Count(i=>i.itemName==Arrow)==1 && All(bag,their)==total,"take the stack: the rest join them in one stack");
        // Too heavy for all of it: as many as fit, the rest stays on the body.
        float one=their.items[At(their,Ore)].weight;
        bag.baseMaxWeight=0;bag.baseMaxWeight=bag.currentWeight+one*2.5f-bag.MaxWeight;
        panel.Select(At(their,Ore));
        Ok(panel.Do(BodyPanel.Act.Take) && Many(bag,Ore)==2 && Many(their,Ore)==1 && All(bag,their)==total,$"a stack too heavy to carry whole: two of three ({panel.Notice})");
        Ok(!panel.Do(BodyPanel.Act.Take) && Many(their,Ore)==1 && All(bag,their)==total && panel.Notice.Contains("heavy"),$"too heavy: nothing moves and it says so ({panel.Notice})");
        Shot(shots,"3-heavy",cam,panel);
        bag.baseMaxWeight=200;bag.Refresh();
        int slots=bag.capacity;bag.capacity=bag.items.Count;
        panel.Select(At(their,Mace));
        Ok(!panel.Do(BodyPanel.Act.Take) && Many(their,Mace)==1 && All(bag,their)==total && panel.Notice.Contains("slots"),$"no free slot: nothing moves and it says so ({panel.Notice})");
        bag.capacity=slots;
        // Everything loose, and what is worn stays until it is asked for.
        Ok(panel.Do(BodyPanel.Act.TakeAll) && Many(their,Ore)==0 && their.items.Count==2 && their.items.All(i=>i.equipped) && All(bag,their)==total,"take all leaves what they wear");
        panel.Select(At(their,Mace));
        Ok(panel.Do(BodyPanel.Act.Take),"a worn weapon can be taken");
        var got=bag.items.FirstOrDefault(i=>i.itemName==Mace);
        Ok(got!=null && !got.equipped && !got.twoHands && Mathf.Approximately(got.wear,5) && their.Gear(GearSlot.MainHand)==null && All(bag,their)==total,"it arrives unworn, with its wear, and has left their hand");
        Ok(bag.Equip(bag.items.IndexOf(got),GearSlot.MainHand),"and can be wielded");
        foreach(var _ in TrialWait.Frames(3))yield return null;
        Ok(mate.fight.Weapon==null && Tidy(bag) && Tidy(their),"the body's hand is empty and both packs add up");
        var saved=(List<LootItemData>)typeof(RunManager).GetField("savedItems",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(RunManager.Instance);
        Ok(saved.Sum(i=>i.quantity)==All(bag),"the run's own record of the taker's pack agrees");

        // ---- closing -------------------------------------------------------------------------------------------------------------
        foreach(var _ in TrialWait.Until(()=>combat.CanInteract,4))yield return null;
        foreach(var _ in Tap(ControlAction.Use)){Aim();yield return null;}
        Ok(!panel.IsOpen && !combat.MenuOpen,"use closes it, and the same press does not open it again");
        Ok(panel.Open(body),"it opens again");
        var stood=me.transform.position;var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=stood-me.transform.forward*8;
        yield return null;yield return null;
        Ok(!panel.IsOpen && !combat.MenuOpen && !FallenBody.InReach(me,body),"stepping away closes it");
        me.transform.position=stood;cc.enabled=true;yield return null;
        Ok(panel.Open(body),"and back in reach it opens");
        mate.life.Revive(.5f);
        yield return null;yield return null;
        Ok(!panel.IsOpen && !combat.MenuOpen && !mate.life.IsDead,"getting up closes it");
        Ok(their.items.Count==1 && their.items[0].itemName==Mail && their.items[0].equipped && All(bag,their)==total,"the one who got up has what was left on them");
        var trip=their.CreateSnapshot();DeathRules.Reset();DeathRules.Apply(trip);
        Ok(trip.Count==0,"and the camp return takes what was left, as from anyone who fell");

        // ---- the host's side of a guest's order: a second stand-in takes from the player's body ------------------------------------
        var guest=Join(2,me,stood+me.transform.right*.9f);
        foreach(var _ in TrialWait.Frames(10))yield return null;
        guest.bag.baseMaxWeight=500;
        typeof(PlayerDeathHandler).GetField("deathHandled",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(me.GetComponent<PlayerDeathHandler>(),true); // no solo death screen: this is a party
        life.Invulnerable=false;life.TakeDamage(99999);
        foreach(var _ in TrialWait.Seconds(2))yield return null;
        var party=UnityEngine.Object.FindAnyObjectByType<DungeonParty>();
        var kind=typeof(DungeonParty).GetNestedType("Command",BindingFlags.NonPublic);
        void Ask(int index,int n,int seen)
        {
            var op=Activator.CreateInstance(kind);
            void Set(string f,object v)=>kind.GetField(f).SetValue(op,v);
            Set("action","loot");Set("a",0);Set("b",index);Set("c",n);Set("d",seen);
            typeof(DungeonParty).GetMethod("Execute",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(party,new object[]{guest,op});
        }
        total=All(bag,guest.bag);
        int first=bag.Revision;
        foreach(var _ in TrialWait.Until(()=>guest.fight.CanInteract,4))yield return null;
        Ask(At(bag,Arrow),3,first);
        Ok(Many(guest.bag,Arrow)==3 && Many(bag,Arrow)==4 && All(bag,guest.bag)==total,$"the host gives a guest three arrows from the player's body ({guest.said})");
        Ask(At(bag,Arrow),3,first);
        Ok(Many(guest.bag,Arrow)==3 && All(bag,guest.bag)==total && guest.said.Contains("changed"),"a second order made against the old list takes nothing");
        Ask(99,1,bag.Revision);Ask(0,-5,bag.Revision);
        Ok(All(bag,guest.bag)==total && Tidy(bag) && Tidy(guest.bag),"an order for a thing that is not there, or a senseless count, makes nothing");
        var near=guest.transform.position;
        guest.motor.enabled=false;guest.transform.position=near+Vector3.right*20;
        int before=All(guest.bag);Ask(-1,1,bag.Revision);
        Ok(All(guest.bag)==before && guest.said.Contains("out of reach"),"an order from across the dungeon is refused");
        guest.transform.position=near;guest.motor.enabled=true;
        Ask(-1,1,bag.Revision);
        Ok(bag.items.All(i=>i.equipped) && All(bag,guest.bag)==total,"take all from the host's body leaves what the host wears");
        Ok(((List<LootItemData>)typeof(RunManager).GetField("savedItems",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(RunManager.Instance)).Sum(i=>i.quantity)==All(bag),"and the host's saved pack no longer holds what was taken");
        guest.life.TakeDamage(9999);yield return null;
        before=All(guest.bag);Ask(-1,1,bag.Revision);
        Ok(!FallenBody.InReach(guest.GetComponent<PlayerAttack>(),me),"the fallen cannot search the fallen");
    }
}
