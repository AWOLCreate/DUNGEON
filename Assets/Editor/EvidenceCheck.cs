using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ledger R32.8, R31.4 and R30.17, played in the dungeon (Kista).
//   R32.8  blood on floors, slopes, stair treads, ledges, standing water, moving bodies, and ground that is unloaded (kept or
//          destroyed); scent records follow their anchor, marks follow their ground.
//   R31.4  the combined injured + bleeding state, measured as separable cues: the injury edge (health only), the bleeding
//          runnels (Bleeding only), the heartbeat (health only), the trail (Bleeding only) and the status line (Bleeding
//          only); then all four states told apart from composited pictures by region and colour alone.
//   R30.17 dropped loot within the expedition rules: it stays where it lies while the expedition's dungeon exists (walking
//          away and back, a night at the caravan), is not counted twice by a save, can be picked up again, and is gone with the
//          dungeon when the expedition ends at camp (the world itself is not saved: Continue starts at camp).
//   -executeMethod EvidenceCheck.Run    prints "EVIDENCE results N checks, M failures"
[InitializeOnLoad]
public static class EvidenceCheck
{
    const string Key="Dungeon.EvidenceCheck";
    static int count,errors;
    static IEnumerator<object> job;
    static string settingsWas;
    static EvidenceCheck(){if(SessionState.GetBool(Key,false))EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass){errors++;Debug.LogError("EVIDENCE FAIL "+what);}else Debug.Log("EVIDENCE PASS "+what);}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException();
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        if(job==null){settingsWas=GameSettings.StorageKey;GameSettings.StorageKey="Dungeon.EvidenceCheck.Settings";GameSettings.Forget();}
        try{job??=Play().GetEnumerator();if(job.MoveNext())return;}
        catch(Exception ex){Debug.LogException(ex);errors++;}
        Heartbeat.Override=null;InjuryVignette.Override=null;
        foreach(var k in new[]{"InjuryRed","PulseReduction","Heartbeat"})PlayerPrefs.DeleteKey(GameSettings.StorageKey+"."+k);
        GameSettings.StorageKey=settingsWas;GameSettings.Forget();
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Tick;
        Debug.Log($"EVIDENCE results {count} checks, {errors} failures");
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(errors>0?1:0);
    }
    static IEnumerable<object> Wait(float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end;)yield return null;}
    static IEnumerable<object> Until(Func<bool> done,float s){for(float end=Time.realtimeSinceStartup+s;Time.realtimeSinceStartup<end && !done();)yield return null;}
    static void Put(GameObject who,Vector3 at)
    {
        var body=who.GetComponent<CharacterController>();
        if(body)body.enabled=false;
        who.transform.position=at;
        if(body)body.enabled=true;
        Physics.SyncTransforms();
    }
    static GameObject Slab(Transform parent,string name,Vector3 at,Vector3 size,Quaternion turn)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name=name;o.transform.SetParent(parent,false);
        o.transform.SetPositionAndRotation(at,turn);o.transform.localScale=size;
        return o;
    }
    static ScentRecord Newest=>ScentLedger.All[ScentLedger.All.Count-1];
    // Every corner and edge midpoint of a laid mark rests on a surface within the tolerance of the mark's plane.
    static bool Flat(Transform mark,float tol)
    {
        var up=mark.up;float s=mark.lossyScale.x;
        foreach(var c in new[]{new Vector2(1,1),new(1,-1),new(-1,1),new(-1,-1),new(1,0),new(-1,0),new(0,1),new(0,-1)})
        {
            var p=mark.position-up*.012f+mark.rotation*new Vector3(c.x*s*.5f,0,c.y*s*.5f);
            if(!Physics.Raycast(p+up*.2f,-up,out var hit,.2f+tol+.02f,~0,QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.distance-.2f)>tol+.005f)return false;
        }
        return true;
    }

    static IEnumerable<object> Play()
    {
        for(int i=0;i<1800 && (!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>());i++)yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        var me=DungeonParty.Local<PlayerAttack>();var world=KistaWorld.Live;var run=RunManager.Instance;
        Ok(me && world && run,"the dungeon gives a local player, the Kista world and the run");
        if(!me || !world || !run)yield break;
        var p=me.gameObject;
        InjuryDirector.Ensure();InjuryDirector.Equip(p);
        foreach(var m in MonsterBrain.Living.ToArray())if(m)UnityEngine.Object.Destroy(m.gameObject);
        NightProwlers.Enabled=false;
        var hp=p.GetComponent<Health>();var bag=p.GetComponent<Inventory>();var status=StatusBearer.Of(p.transform);
        var trail=BloodTrail.Of(p.transform);var state=InjuryState.Of(p.transform);
        hp.ConfigureState(100,100,false);status.Cleanse();
        var home=p.transform.position;
        var t=InjuryTuning.Live;

        // ---------------- R32.8 surfaces ----------------
        var lab=new GameObject("Evidence lab").transform;
        var o=home+Vector3.up*60;
        var floor=Slab(lab,"Lab floor",o,new Vector3(14,.4f,14),Quaternion.identity);
        float top=o.y+.2f;
        Physics.SyncTransforms();
        // Floor: full size, flat, aligned, anchored.
        int placed=BloodDecals.Placed,shrunk=trail.Shrunk;
        trail.Deposit(new Vector3(o.x-4,top+.05f,o.z-4),3,true);
        var mark=BloodDecals.Newest;var rec=Newest;
        Ok(BloodDecals.Placed==placed+1 && trail.Shrunk==shrunk && mark && Vector3.Angle(mark.up,Vector3.up)<1 && Flat(mark,t.markFitTolerance) && rec.ground==ScentGround.Floor && rec.anchored,
            $"on a floor a severe pool lies flat at full size ({trail.LastSize:0.00} m), aligned, with a floor record anchored to its ground");
        // Slope: aligned to the surface normal.
        var slope=Slab(lab,"Lab slope",new Vector3(o.x+3,top+.6f,o.z-4),new Vector3(3,.2f,3),Quaternion.Euler(20,0,0));
        Physics.SyncTransforms();
        trail.Deposit(slope.transform.position+Vector3.up*.3f,2,false);
        mark=BloodDecals.Newest;
        Ok(mark && Vector3.Angle(mark.up,slope.transform.up)<2 && Flat(mark,t.markFitTolerance),$"on a 20 degree slope the mark follows the surface ({(mark?Vector3.Angle(mark.up,slope.transform.up):-1):0.0} deg off its normal)");
        // Stairs: six treads 0.30 m deep, 0.175 m rise.
        var stairs=new List<GameObject>();
        for(int k=0;k<6;k++)stairs.Add(Slab(lab,"Lab tread "+k,new Vector3(o.x,top+.0875f+k*.175f,o.z+2+k*.3f),new Vector3(2,.175f+k*.35f,.3f),Quaternion.identity));
        // Each tread a solid block from the floor up: fix their bottoms to the floor.
        for(int k=0;k<6;k++){float h=.175f*(k+1);stairs[k].transform.position=new Vector3(o.x,top+h*.5f,o.z+2+k*.3f);stairs[k].transform.localScale=new Vector3(2,h,.3f);}
        Physics.SyncTransforms();
        int flatMarks=0,laid=0,unfit=trail.Unfit;shrunk=trail.Shrunk;float biggest=0;
        for(int k=0;k<6;k++)
            foreach(float dz in new[]{0f,.12f,-.12f})
            {
                placed=BloodDecals.Placed;
                trail.Deposit(new Vector3(o.x+(k-3)*.2f,top+.175f*(k+1)+.05f,o.z+2+k*.3f+dz),3,true);
                if(BloodDecals.Placed==placed+1){laid++;var mk=BloodDecals.Newest;biggest=Mathf.Max(biggest,mk.lossyScale.x);if(Flat(mk,t.markFitTolerance))flatMarks++;}
            }
        Ok(laid>0 && flatMarks==laid && trail.Shrunk>shrunk && biggest<=.3f*1.415f+.01f,
            $"on stair treads every one of {laid} marks lies on its own tread ({flatMarks} flat; {trail.Shrunk-shrunk} made smaller, largest {biggest:0.00} m; {trail.Unfit-unfit} scent only)");
        Ok(ScentLedger.All.Count(r=>r.ground==ScentGround.Floor && r.position.z>o.z+1.5f && r.position.z<o.z+4)>=18,"every stair drop still leaves its scent record, mark or not");
        // A ledge: a drop at the very edge of the floor does not hang over the drop-off.
        placed=BloodDecals.Placed;unfit=trail.Unfit;
        trail.Deposit(new Vector3(o.x+6.98f,top+.05f,o.z+5.5f),3,true);
        bool ledgeOk=BloodDecals.Placed==placed && trail.Unfit==unfit+1 || BloodDecals.Placed==placed+1 && Flat(BloodDecals.Newest,t.markFitTolerance);
        Ok(ledgeOk,"at a ledge the mark is shrunk onto the floor or left out (scent only); it never hangs over the edge");
        // Standing water.
        var water=StatusZone.Make(lab,"Lab water",new Vector3(o.x-4,top,o.z+4),ZoneKind.Water,1.4f);
        yield return null;
        placed=BloodDecals.Placed;int washed=trail.Washed;
        trail.Deposit(new Vector3(o.x-4,top+.05f,o.z+4),3,false);
        var wet=Newest;
        trail.Deposit(new Vector3(o.x-4,top+.05f,o.z+1.5f),3,false);
        var dry=Newest;
        Ok(BloodDecals.Placed==placed+1 && trail.Washed==washed+1 && wet.ground==ScentGround.Water && dry.ground==ScentGround.Floor,
            "in standing water a drop leaves no mark (it disperses) but a water scent record; beside the water it marks the floor");
        Ok(Mathf.Abs(wet.intensity-dry.intensity*t.waterScentShare)<.01f && Mathf.Abs((wet.expiry-wet.time)-(dry.expiry-dry.time)*t.waterScentLife)<.05f,
            $"water scent is weaker and shorter ({wet.intensity:0.00} for {wet.expiry-wet.time:0} s against {dry.intensity:0.00} for {dry.expiry-dry.time:0} s)");
        // A moving body: the mark rides, the scent stays where it fell.
        var cart=Slab(lab,"Lab cart",new Vector3(o.x+4,top+.3f,o.z+4),new Vector3(1.6f,.2f,1.6f),Quaternion.identity);
        var rb=cart.AddComponent<Rigidbody>();rb.isKinematic=true;
        Physics.SyncTransforms();
        trail.Deposit(cart.transform.position+Vector3.up*.3f,2,false);
        mark=BloodDecals.Newest;var ride=Newest;var markWas=mark.position;
        cart.transform.position+=Vector3.right*2;Physics.SyncTransforms();
        Ok(mark.parent==cart.transform && Mathf.Abs((mark.position-markWas).x-2)<.01f && ride.ground==ScentGround.Moving && Vector3.Distance(ScentLedger.All.First(r=>r.id==ride.id).position,ride.position)<.001f,
            "on a moving body the mark rides with it; the scent record stays where the drop fell");
        // Tile unloading: kept (deactivated) ground hides its marks and keeps its records; destroyed ground loses both.
        var tile=Slab(lab,"Lab tile",new Vector3(o.x-4,top+.3f,o.z-1),new Vector3(2,.2f,2),Quaternion.identity);
        Physics.SyncTransforms();
        trail.Deposit(tile.transform.position+Vector3.up*.3f,2,false);
        var onTile=Newest;int visible=BloodDecals.Visible,hidden=BloodDecals.Hidden;
        var near=new List<ScentRecord>();
        tile.SetActive(false);
        yield return null;yield return null;
        Ok(BloodDecals.Visible==visible-1 && BloodDecals.Hidden==hidden+1 && ScentLedger.Near(onTile.position,.2f,near)==1,
            "a kept tile unloaded (deactivated): its mark is hidden, its scent record stays");
        tile.SetActive(true);
        yield return null;yield return null;
        Ok(BloodDecals.Visible==visible,"loaded again before expiry, the same mark shows again");
        int culled=BloodDecals.Culled,unloaded=ScentLedger.Unloaded,others=ScentLedger.Count-1;
        UnityEngine.Object.Destroy(tile);
        yield return null;yield return null;
        Ok(BloodDecals.Culled==culled+1 && ScentLedger.Near(onTile.position,.2f,near)==0 && ScentLedger.Unloaded==unloaded+1 && ScentLedger.Count==others,
            $"a tile unloaded and not kept (destroyed): its mark and its record go; the other {others} records stay");
        var cell=ScentLedger.TileOf(dry.position);int inCell=ScentLedger.All.Count(r=>r.tile==cell);
        Ok(ScentLedger.UnloadTile(cell,true)==0 && ScentLedger.All.Count(r=>r.tile==cell)==inCell && ScentLedger.UnloadTile(cell,false)==inCell && ScentLedger.All.Count(r=>r.tile==cell)==0,
            $"ScentLedger.UnloadTile: a persisted tile keeps its {inCell} records, an unpersisted one drops them");

        // ---------------- R31.4 the combined state ----------------
        var veil=InjuryDirector.Vignette;var heart=InjuryDirector.Heart;
        InjuryVignette.Override=hp;Heartbeat.Override=hp;
        GameSettings.PulseReduction=1;
        Put(p,new Vector3(o.x-5,top+.1f,o.z-5.5f));
        yield return null;
        string[] names={"healthy","injured","bleeding","injured and bleeding"};
        var cues=new (float ring,float bleed,float bpm,int drops,bool line)[4];
        var pictures=new Texture2D[4];
        Directory.CreateDirectory(InjuryCheck.Captures);
        for(int s=0;s<4;s++)
        {
            bool hurt=s==1 || s==3,bleeding=s>=2;
            status.Cleanse();hp.ConfigureState(100,hurt?20:100,false);
            if(bleeding)status.Give(StatusKind.Bleeding,10);
            state.Settle();
            foreach(var _ in Wait(.3f))yield return null;
            veil.Evaluate();state.Settle();veil.Evaluate();
            float ring=veil.Total,bleed=veil.Bleed;
            foreach(var _ in Until(()=>heart.TargetBpm>0 || !hurt,2))yield return null;
            float bpm=heart.TargetBpm;
            bool line=HurtReadout.Line(status).Contains("Bleeding");
            // Walk 8 m on the lab floor.
            int d0=trail.Drops;
            var cc=p.GetComponent<CharacterController>();
            for(int f=0;f<100;f++){cc.Move(Vector3.forward*.08f);yield return null;}
            int drops=trail.Drops-d0;
            Put(p,new Vector3(o.x-5,top+.1f,o.z-5.5f));yield return null;
            hp.ConfigureState(100,hurt?20:100,false);state.Settle();veil.Evaluate();
            cues[s]=(ring,bleed,bpm,drops,line);
            var pic=new Texture2D(320,180,TextureFormat.RGBA32,false);
            pic.SetPixels(Enumerable.Repeat(new Color(.5f,.5f,.5f,1),320*180).ToArray());pic.Apply();
            veil.Evaluate();veil.Composite(pic);
            pictures[s]=pic;
            File.WriteAllBytes(Path.Combine(InjuryCheck.Captures,"combined_"+names[s].Replace(' ','_')+".png"),pic.EncodeToPNG());
            Debug.Log($"EVIDENCE cue {names[s]}: edge {ring:0.000} runnels {bleed:0.000} heartbeat {bpm:0} bpm, {drops} drops over 8 m, status line {(line?"names Bleeding":"silent")}");
        }
        Ok(Mathf.Abs(cues[0].ring-cues[2].ring)<.01f && Mathf.Abs(cues[1].ring-cues[3].ring)<.01f && cues[1].ring>.3f && cues[0].ring<.02f,
            $"the injury edge follows health only: {cues[1].ring:0.000} injured, {cues[3].ring:0.000} injured and bleeding; {cues[0].ring:0.000} healthy, {cues[2].ring:0.000} bleeding");
        Ok(Mathf.Abs(cues[2].bleed-cues[3].bleed)<.01f && cues[2].bleed>.2f && cues[0].bleed==0 && cues[1].bleed==0,
            $"the bleeding runnels follow Bleeding only: {cues[2].bleed:0.000} at full health, {cues[3].bleed:0.000} at 20%; none without Bleeding");
        Ok(cues[1].bpm>0 && Mathf.Approximately(cues[1].bpm,cues[3].bpm) && cues[0].bpm==0 && cues[2].bpm==0,
            $"the heartbeat follows health only ({cues[1].bpm:0} bpm injured, {cues[3].bpm:0} injured and bleeding, none at full health bleeding)");
        Ok(cues[2].drops>0 && cues[3].drops>0 && cues[0].drops==0 && cues[1].drops==0 && cues[2].line && cues[3].line && !cues[0].line && !cues[1].line,
            $"the trail and the status line follow Bleeding only ({cues[2].drops} and {cues[3].drops} drops bleeding, {cues[1].drops} injured only)");
        // Read the pictures back by region and colour alone.
        (float red,float dark) Read(Texture2D pic)
        {
            float red=0,dark=0;int nr=0,nd=0;
            for(int y=0;y<180;y++)for(int x=0;x<320;x++)
            {
                var c=pic.GetPixel(x,y);
                // The top middle (runnels' region, where the injury ring is weakest).
                if(y>=158 && x>=48 && x<272){red+=c.r-(c.g+c.b)*.5f;nr++;}
                // The lower corners (the ring's region; the runnels never reach below the top quarter).
                if(y<27 && (x<40 || x>=280)){dark+=.5f-(c.r+c.g+c.b)/3;nd++;}
            }
            return (red/nr,dark/nd);
        }
        var read=pictures.Select(Read).ToArray();
        float redCut=(Mathf.Max(read[0].red,read[1].red)+Mathf.Min(read[2].red,read[3].red))*.5f;
        float darkCut=(Mathf.Max(read[0].dark,read[2].dark)+Mathf.Min(read[1].dark,read[3].dark))*.5f;
        bool all=true;
        for(int s=0;s<4;s++)all&=(read[s].red>redCut)==(s>=2) && (read[s].dark>darkCut)==(s==1 || s==3);
        float redGap=Mathf.Min(read[2].red,read[3].red)-Mathf.Max(read[0].red,read[1].red);
        float darkGap=Mathf.Min(read[1].dark,read[3].dark)-Mathf.Max(read[0].dark,read[2].dark);
        Ok(all && redGap>.05f && darkGap>.05f,
            $"from the pictures alone all four states are told apart: top-middle redness {string.Join(" / ",read.Select(r=>r.red.ToString("0.000")))} (gap {redGap:0.000}), corner darkening {string.Join(" / ",read.Select(r=>r.dark.ToString("0.000")))} (gap {darkGap:0.000})");
        float lumRing=(InjuryVignette.Crimson.r+InjuryVignette.Crimson.g+InjuryVignette.Crimson.b)/3,lumBleed=(InjuryVignette.BleedRed.r+InjuryVignette.BleedRed.g+InjuryVignette.BleedRed.b)/3;
        Ok(lumBleed>lumRing*1.5f,$"the two cues differ in colour as well as place (runnels {lumBleed:0.000} against edge {lumRing:0.000} brightness)");
        // A bleed tick flares the runnels on its own rhythm.
        GameSettings.PulseReduction=0;
        status.Cleanse();hp.ConfigureState(100,100,false);status.Give(StatusKind.Bleeding,10);
        float least=9,most=0;
        foreach(var _ in Until(()=>false,2.6f)){veil.Evaluate();least=Mathf.Min(least,veil.Bleed);most=Mathf.Max(most,veil.Bleed);yield return null;}
        Ok(most-least>.2f,$"each bleed tick flares the runnels ({least:0.00} to {most:0.00}); pulse reduction holds them steady");
        GameSettings.PulseReduction=1;
        status.Cleanse();hp.ConfigureState(100,100,false);state.Settle();
        InjuryVignette.Override=null;Heartbeat.Override=null;
        UnityEngine.Object.Destroy(lab.gameObject);
        yield return null;

        // ---------------- R30.17 dropped loot within the expedition ----------------
        Vector3 Floor(Transform room)=>Physics.Raycast(room.position+Vector3.up*1.5f,Vector3.down,out var hit,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?hit.point+Vector3.up*.1f:room.position+Vector3.up*.2f;
        var roomFloor=Floor(world.Rooms[0]);
        Put(p,roomFloor);
        foreach(var _ in Wait(.5f))yield return null;
        bag.ClearItems();bag.AddItem(new LootItemData("Test ingot",4,1f){quantity=5});
        int at=bag.items.FindIndex(i=>i.itemName=="Test ingot");
        bool dropped=bag.DropAny(at,2,p.transform.position+p.transform.forward*1.05f+Vector3.up*.72f);
        foreach(var _ in Wait(1.5f))yield return null;
        var lying=UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).FirstOrDefault(l=>l.Loose && l.itemName=="Test ingot");
        int Pack()=>bag.items.Where(i=>i.itemName=="Test ingot").Sum(i=>i.quantity);
        Ok(dropped && lying && lying.quantity==2 && Pack()==3,$"two of five ingots dropped in the halls lie there as one loose stack ({(lying?lying.quantity:0)}), three stay in the pack");
        if(!lying)yield break;
        var spot=lying.transform.position;
        bool Rests(LootItem l)=>Physics.RaycastAll(l.transform.position+Vector3.up*.3f,Vector3.down,1.5f,~0,QueryTriggerInteraction.Ignore).Any(h=>!h.collider.transform.IsChildOf(l.transform) && !h.collider.GetComponentInParent<Health>());
        // A save counts each ingot once: the pack's three in the campaign, the two on the floor in the world (not saved).
        SaveVault.Gather();
        var saved=typeof(RunManager).GetField("savedItems",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(run) as List<LootItemData>;
        int inSave=saved?.Where(i=>i!=null && i.itemName=="Test ingot").Sum(i=>i.quantity)??-1;
        var capture=SaveVault.Capture();
        Ok(inSave==3 && capture.items.Count==saved.Count && lying,$"a save holds the pack's {inSave} ingots and not the two on the floor; the floor stack is untouched (no duplicate either way)");
        // Walk away and come back.
        var zone=UnityEngine.Object.FindAnyObjectByType<CaravanZone>();
        Put(p,zone?zone.transform.position+Vector3.up*.3f:home);
        foreach(var _ in Wait(3))yield return null;
        float away=Vector3.Distance(p.transform.position,spot);
        Put(p,roomFloor);
        foreach(var _ in Wait(.5f))yield return null;
        Ok(lying && Vector3.Distance(lying.transform.position,spot)<.3f && lying.quantity==2 && lying.Loose && Rests(lying),
            $"after walking {away:0} m away and back the stack lies where it was, on the floor ({(lying?Vector3.Distance(lying.transform.position,spot):-1):0.00} m moved)");
        // A night at the caravan: the dungeon (and what lies in it) is the same dungeon the next day.
        int day=run.currentDay,valueWas=lying.value;
        Put(p,zone?zone.transform.position+Vector3.up*.3f:home);
        yield return null;
        bool stayed=run.StayOvernightAtCaravan();
        foreach(var _ in Wait(1))yield return null;
        Ok(stayed && run.currentDay==day+1 && lying && lying.quantity==2 && lying.value==valueWas && Vector3.Distance(lying.transform.position,spot)<.3f,
            $"after a night at the caravan (day {day} to {run.currentDay}) the dropped stack is still there, unchanged (player-dropped loot does not ripen overnight)");
        // Pick it up again.
        Put(p,roomFloor);
        foreach(var _ in Wait(.3f))yield return null;
        bool got=bag.Collect(lying);
        yield return null;
        Ok(got && Pack()==5 && !UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Any(l=>l.Loose && l.itemName=="Test ingot" && !l.Claimed),
            "picked up again, all five are back in the pack and nothing is left on the floor");
        // The expedition ends at camp: the dungeon, its loose loot and its evidence go with it.
        at=bag.items.FindIndex(i=>i.itemName=="Test ingot");
        bag.DropAny(at,1,p.transform.position+p.transform.forward*1.05f+Vector3.up*.72f);
        status.Give(StatusKind.Bleeding,10);trail.Deposit(p.transform.position,2,false);status.Cleanse();
        foreach(var _ in Wait(.5f))yield return null;
        int packBefore=Pack(),recordsBefore=ScentLedger.Count;
        run.GoToCamp();
        foreach(var _ in Until(()=>SceneManager.GetActiveScene().name=="CampScene",30))yield return null;
        foreach(var _ in Wait(2))yield return null;
        BloodDecals.Tick();
        saved=typeof(RunManager).GetField("savedItems",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(run) as List<LootItemData>;
        int carried=saved?.Where(i=>i!=null && i.itemName=="Test ingot").Sum(i=>i.quantity)??-1;
        Ok(SceneManager.GetActiveScene().name=="CampScene" && !UnityEngine.Object.FindObjectsByType<LootItem>(FindObjectsInactive.Include).Any(l=>l.itemName=="Test ingot" && l.Loose),
            "at camp the expedition's dungeon is gone, and the ingot left lying in it with it");
        Ok(carried==packBefore && packBefore==4,$"the four carried ingots came home in the pack ({carried})");
        Ok(recordsBefore>0 && ScentLedger.Count==0 && BloodDecals.Live==0,$"the dungeon's scent records ({recordsBefore}) and blood marks are cleared with it");
    }
}
