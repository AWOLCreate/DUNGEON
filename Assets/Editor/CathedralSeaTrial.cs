using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// What was added to the Drowned Cathedral after its first showing, tried in play and photographed (Logs/Combat/Cathedral/Sea-*.png):
// sea gates, floating reliquaries, the surge, the Fallen Belfry's bells, the new rooms, the Precentor and the Elder, the chest, the
// Mimic and the rune stone, the Tidewarden's bell and the forge.      -executeMethod CathedralSeaTrial.Run
[InitializeOnLoad]
public static class CathedralSeaTrial
{
    const string Key="Cathedral.SeaTrial";
    static IEnumerator<object> job;static int count,errors,frame=-1;static float started;static KistaWorld world;static PlayerAttack me;static readonly HashSet<string> faults=new();
    static CathedralSeaTrial(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"CATHEDRAL PASS ":"CATHEDRAL FAIL ")+what);}
    [MenuItem("Dungeon/Drowned Cathedral/Try the sea's additions")]
    public static void Run()
    {
        SessionState.SetBool(Key,true);SessionState.SetInt("Kista.Seed",Seed());SessionState.SetInt("Kista.Force",2);SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    // A seed whose three days have both kinds of gate, a berth and all four new rooms.
    static int Seed()
    {
        var biome=Resources.Load<DestinationDefinition>("World/Cathedral").biome;
        for(int s=1;s<400;s++)
        {
            var p=new KistaPlan(s,CathedralPlan.Id);try{for(int d=0;d<3;d++)p.Extend(biome.generation,2,biome);}catch(Exception){continue;}
            var g=CathedralWays.Of(p);if(!g.Any(x=>x.high) || !g.Any(x=>!x.high))continue;
            if(!Rooms.All(n=>p.rooms.Any(r=>r.module==n)))continue;
            if(!Enumerable.Range(0,p.rooms.Count).Any(i=>CathedralWays.Berth(p,i,out _,out _)))continue;
            SessionState.SetString("Kista.Expedition",p.expedition);Debug.Log($"CATHEDRAL sea trial takes seed {s}");return s;
        }
        return 7;
    }
    static readonly string[] Rooms={"Flooded Crypt","Fallen Belfry","Organ Hall","Rose Chapel"};
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;frame=Time.frameCount;
        try
        {
            Time.captureFramerate=30;if(started==0){started=Time.realtimeSinceStartup;Application.logMessageReceived+=Heard;}
            if(Time.realtimeSinceStartup-started>900)throw new TimeoutException("the trial ran out of time");
            job??=Trial();if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);Ok(false,"the trial threw "+e.Message);}
        Application.logMessageReceived-=Heard;Ok(faults.Count==0,"nothing went wrong in the log ("+string.Join("; ",faults)+")");
        Time.captureFramerate=0;CathedralTide.Force=-1;CathedralTide.Surging=null;SessionState.EraseBool(Key);SessionState.EraseInt("Kista.Seed");SessionState.EraseString("Kista.Expedition");SessionState.SetInt("Kista.Force",-1);SessionState.EraseString("Dungeon.Modifiers.Force");
        job=null;started=0;Debug.Log($"CATHEDRAL sea results {count} checks, {errors} failures");int bad=errors;count=errors=0;
        if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);else EditorApplication.ExitPlaymode();
    }
    static void Heard(string text,string stack,LogType kind)
    {
        if((kind==LogType.Exception || kind==LogType.Error || text.StartsWith("Tide skipped")) && !stack.Contains("UnityEditor.Search") && !text.StartsWith("CATHEDRAL") && !(text.StartsWith("ArgumentOutOfRange") && !stack.Contains("Assets/")))faults.Add(text.Length>160?text[..160]:text);
    }
    static IEnumerable<object> Wait(float s){float u=Time.time+s;while(Time.time<u)yield return null;}
    static IEnumerable<object> Tide(float level){CathedralTide.Force=level;foreach(var p in CathedralTide.Live.Pools)p.surface=p.hold??p.At(p.Drained?0:level);foreach(var _ in Wait(.3f))yield return null;}
    static Vector3 Ground(Vector3 at,float within=4)=>NavMesh.SamplePosition(at,out var hit,within,NavMesh.AllAreas)?hit.position:at;
    static void Put(Vector3 p,Vector3 look)
    {
        var body=me.GetComponent<CharacterController>();body.enabled=false;me.transform.position=p+Vector3.up*.05f;var way=look-p;way.y=0;if(way.sqrMagnitude>.01f)me.transform.rotation=Quaternion.LookRotation(way);body.enabled=true;Physics.SyncTransforms();
    }
    // lamp: a torch in the watcher's hand, as a player would carry.
    static void Shot(string name,Vector3 eye,Vector3 look,float wide=62,float lamp=1.5f)
    {
        System.IO.Directory.CreateDirectory("Logs/Combat/Cathedral");
        var cam=new GameObject("Observer").AddComponent<Camera>();if(Camera.main)cam.CopyFrom(Camera.main);cam.enabled=false;cam.fieldOfView=wide;cam.farClipPlane=200;cam.cullingMask=~0;cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
        var torch=new GameObject("Torch").AddComponent<Light>();torch.type=LightType.Point;torch.range=12;torch.intensity=lamp;torch.color=new Color(1,.7f,.42f);torch.transform.position=eye+cam.transform.right*.4f+cam.transform.forward*.5f;torch.enabled=lamp>0;
        var target=RenderTexture.GetTemporary(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);var last=RenderTexture.active;
        cam.targetTexture=target;cam.Render();RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();System.IO.File.WriteAllBytes("Logs/Combat/Cathedral/Sea-"+name+".png",tex.EncodeToPNG());
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(tex);Object.DestroyImmediate(cam.gameObject);Object.DestroyImmediate(torch.gameObject);
    }
    static void Show(bool on){foreach(var r in me.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=!on;}
    static IEnumerator<object> Trial()
    {
        for(float lim=Time.realtimeSinceStartup+90;!(KistaWorld.Live && DungeonParty.Local<PlayerAttack>());){if(Time.realtimeSinceStartup>lim){Ok(false,"no world or no player");yield break;}yield return null;}
        var old=KistaWorld.Live;var root=old.transform.parent;var at0=old.transform.position;Object.DestroyImmediate(old.gameObject);
        world=KistaWorld.Create(root,at0,Resources.Load<DestinationDefinition>("World/Cathedral"));me=DungeonParty.Local<PlayerAttack>();me.GetComponent<Health>().Invulnerable=true;CathedralTide.Force=0;
        foreach(var _ in Wait(1.5f))yield return null;
        for(int d=1;d<3;d++){Ok(world.Grow(),$"night {d} joins on, every room reachable");foreach(var _ in Wait(1.5f))yield return null;}
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.DestroyImmediate(m.gameObject);
        if(TrapDirector.Live)foreach(var t in TrapDirector.Live.Placed.ToArray())if(t)t.gameObject.SetActive(false);
        var tide=CathedralTide.Live;var plan=world.plan;Show(false);

        // ---- Gates
        var ways=CathedralWays.Of(plan);Ok(tide.Gates.Count==ways.Count && ways.Count>1,$"every gate of the plan stands ({tide.Gates.Count} of {ways.Count})");
        foreach(var _ in Wait(4))yield return null;
        Ok(tide.Gates.Values.All(g=>g.gate.IsOpen==!g.high),"at the ebb the low gates are open and the high ones shut");
        var highs=tide.Gates.Values.First(g=>g.high);var lows=tide.Gates.Values.First(g=>!g.high);
        // A look from inside the room, on a slant, player near so that the lamps burn.
        foreach(var (g,name) in new[]{(highs,"GateHigh"),(lows,"GateLow")}){var inside=g.transform.TransformPoint(new Vector3(-1.2f,1.65f,-5.2f));Put(Ground(inside+Vector3.down*1.6f),g.transform.position);foreach(var _ in Wait(.8f))yield return null;Shot(name+"-ebb",inside,g.transform.TransformPoint(new Vector3(-.5f,1.7f,0)));}
        foreach(var _ in Tide(1))yield return null;foreach(var _ in Wait(4))yield return null;
        Ok(tide.Gates.Values.All(g=>g.gate.IsOpen==g.high),"at the flood they have changed over");
        foreach(var (g,name) in new[]{(highs,"GateHigh"),(lows,"GateLow")}){var inside=g.transform.TransformPoint(new Vector3(-1.2f,1.65f,-5.2f));Put(Ground(inside+Vector3.down*1.6f),g.transform.position);foreach(var _ in Wait(.8f))yield return null;Shot(name+"-flood",inside,g.transform.TransformPoint(new Vector3(-.5f,1.7f,0)));}

        // ---- Floating reliquaries
        Ok(TideBier.All.Count>0,$"reliquaries are moored ({TideBier.All.Count})");var bier=TideBier.All.FirstOrDefault();
        string why="";if(bier)
        {
            var front=bier.transform.position+Vector3.ProjectOnPlane(bier.transform.forward,Vector3.up).normalized*2;var stand=Ground(front,1.5f);Put(stand,bier.transform.position);foreach(var _ in Wait(.8f))yield return null;
            Ok(new Vector2(stand.x-front.x,stand.z-front.z).magnitude<1.2f && Mathf.Abs(stand.y-bier.pool.floor.position.y)<.3f,"there is dry floor to reach it from");
            Shot("Bier-flood",stand+Vector3.up*1.7f+bier.transform.right*1.6f,bier.transform.position+Vector3.up*.3f);
            foreach(var _ in Tide(0))yield return null;foreach(var _ in Wait(.5f))yield return null;
            Ok(!bier.Afloat && !bier.chest.Usable(me,out why) && why.Contains("chain"),$"at the ebb it lies on the bottom, chained ({why})");
            Shot("Bier-ebb",stand+Vector3.up*1.7f+bier.transform.right*1.6f,bier.transform.position+Vector3.up*.3f);
            foreach(var _ in Tide(1))yield return null;foreach(var _ in Wait(.5f))yield return null;
            int held=bier.chest.loot.Count;bool can=bier.chest.Usable(me,out why);Ok(can && bier.chest.Use(me) && bier.chest.Spilled.Count>=held && held>0,$"at the flood it floats and opens ({why}; {held} things in it)");
            foreach(var _ in Wait(1.5f))yield return null;Shot("Bier-open",stand+Vector3.up*1.7f+bier.transform.right*1.6f,bier.transform.position+Vector3.up*.3f);
            Ok(bier.chest.Spilled.Where(l=>l).All(l=>NavMesh.SamplePosition(l.transform.position,out _,1.2f,NavMesh.AllAreas)),"what was in it lies where it can be picked up");
        }

        // ---- The surge
        string[] broad={"Causeway","Sunken Nave","Pillar Cistern","Flooded Crypt","Moat Hall"};var pool=tide.Pools.Where(p=>p.room!=plan.boss && p.cut>.6f).OrderBy(p=>{int k=Array.IndexOf(broad,plan.rooms[p.room].module);return k<0?99:k;}).First();
        Put(Ground(pool.floor.TransformPoint(0,0,-pool.half.y+1)),pool.floor.position);foreach(var _ in Tide(.6f))yield return null;foreach(var p in tide.Pools)p.surge=0;
        int sent=TideBore.Sent;var bore=TideBore.Send(pool,pool.shape,.45f,3.2f,true);foreach(var _ in Wait(pool.shape.hz*1.35f/3.2f))yield return null;
        Shot("Surge",pool.floor.TransformPoint(-pool.half.x*.3f,1.8f,pool.half.y-1f),pool.floor.TransformPoint(0,-.3f,pool.half.y*.2f),68);Ok(TideBore.Sent>sent,"a surge runs in over the water");foreach(var _ in Wait(pool.shape.hz*2/3.2f+.8f))yield return null;Ok(!bore,"and is gone when it has broken");

        // ---- The new rooms
        foreach(var name in Rooms)
        {
            int i=plan.rooms.FindIndex(r=>r.module==name);if(i<0){Ok(false,"no "+name);continue;}
            var r0=plan.rooms[i];var c=world.Rooms[i];var way=c.TransformPoint(-r0.width*.28f,0,-r0.length*.5f+1.4f);Put(Ground(way),c.position);
            foreach(int t in new[]{0,1}){foreach(var _ in Tide(t))yield return null;foreach(var _ in Wait(.7f))yield return null;Shot(name.Replace(" ","")+(t==0?"-ebb":"-flood"),way+Vector3.up*1.75f,c.TransformPoint(r0.width*.12f,1.4f,r0.length*.2f),72);}
        }
        foreach(var _ in Tide(0))yield return null;

        // ---- The bells
        var choir=ChoirBells.All.FirstOrDefault();Ok(choir && choir.Bells.Count==4 && choir.Bells.Select(b=>b.note).Distinct().Count()==4,"four bells hang in the belfry, no two alike");
        if(choir)
        {
            var before=choir.ark.transform.TransformPoint(0,0,1.7f);Put(Ground(before,2),choir.ark.transform.position);foreach(var _ in Wait(.5f))yield return null;
            bool reach=choir.shrine.Usable(me,out why);Ok(reach && !choir.ark.Usable(me,out _),$"the shrine can be asked and not opened ({why})");
            foreach(var b in choir.Bells){var to=b.transform.position;bool near=Enumerable.Range(0,8).Select(k=>to+Quaternion.Euler(0,k*45,0)*Vector3.forward*1.7f).Any(p=>NavMesh.SamplePosition(p,out var h,.6f,NavMesh.AllAreas) && Mathf.Abs(h.position.y-to.y)<1);Ok(near,$"bell {b.note} can be walked up to");}
            Shot("Bells-shut",choir.ark.transform.TransformPoint(-1.6f,1.7f,4.4f),choir.ark.transform.TransformPoint(0,.9f,0));
            Ok(choir.shrine.Use(me) && choir.Sounding,"it answers with its phrase");foreach(var _ in Wait(.9f))yield return null;
            var first=choir.Bells.First(b=>b.note==choir.Phrase[0]);Shot("Bells-sounding",first.transform.TransformPoint(1.2f,1.7f,3.6f),first.transform.TransformPoint(0,1.6f,0));
            foreach(var _ in Wait(5.5f))yield return null;Ok(!choir.Sounding && choir.Bells.Sum(b=>b.Strokes)==4,"four strokes and then silence");
            void Ring(int note){var b=choir.Bells.First(x=>x.note==note);var p=Ground(b.transform.TransformPoint(0,0,1.5f),2);Put(p,b.transform.position);b.Use(me);}
            Ring(choir.Phrase[0]);foreach(var _ in Wait(.3f))yield return null;Ok(choir.Done==1,"the first right stroke lights a lamp");
            Ring((choir.Phrase[1]+1)%4==choir.Phrase[0]?(choir.Phrase[1]+2)%4==choir.Phrase[0]?(choir.Phrase[1]+3)%4:(choir.Phrase[1]+2)%4:(choir.Phrase[1]+1)%4);foreach(var _ in Wait(.3f))yield return null;
            Ok(choir.Done==0 && choir.Wrong==1 && !choir.Solved,"a wrong one puts them out");
            foreach(int n in choir.Phrase){Ring(n);foreach(var _ in Wait(.4f))yield return null;}
            Ok(choir.Solved,"the phrase in its order opens the shrine");foreach(var _ in Wait(3))yield return null;
            Shot("Bells-open",choir.ark.transform.TransformPoint(-1.6f,1.7f,4.4f),choir.ark.transform.TransformPoint(0,.9f,0));
            Put(Ground(before,2),choir.ark.transform.position);Ok(choir.ark.forged.Any(f=>f.definition.set=="tidewarden"),"a piece of the Tidewarden's harness is in it");
            Ok(choir.ark.Usable(me,out why) && choir.ark.Use(me) && choir.ark.Spilled.Count>=5,$"and it can be emptied ({why}; {choir.ark.Spilled.Count})");
            choir.shrine.gameObject.SetActive(true);choir.shrine.Restore(1);Ok(choir.Solved && !choir.shrine.gameObject.activeSelf,"it is open for good");
        }

        // ---- The two rare ones, the chest, the Mimic, the rune stone: on a dry floor.
        int hall=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>i!=plan.boss && !plan.rooms[i].azure && CathedralPlan.Shape(plan,i).cut<=0).OrderByDescending(i=>plan.rooms[i].width*plan.rooms[i].length).DefaultIfEmpty(0).First();
        var spot=world.Rooms[hall];var clear=Ground(spot.position,6);var ahead=spot.forward;Put(Ground(clear-ahead*3,3),clear);foreach(var _ in Wait(1))yield return null;
        {
            var chest=DungeonFixtures.Chest(world.transform,"trial.chest",clear-spot.right*1.1f,Quaternion.LookRotation(-ahead));var mimic=Mimic.Place(world.transform,"trial.mimic",clear+spot.right*1.1f,Quaternion.LookRotation(-ahead));
            foreach(var _ in Wait(1))yield return null;Shot("Chests-shut",clear-ahead*2.9f+Vector3.up*1.35f,clear+Vector3.up*.35f,55);
            chest.loot.Clear();chest.Restore(1);foreach(var _ in Wait(1.2f))yield return null;Shot("Chest-open",clear-ahead*2.2f-spot.right*.2f+Vector3.up*1.5f,clear-spot.right*1.1f+Vector3.up*.4f,55);
            mimic.Reveal("Trial");foreach(var _ in Wait(1.4f))yield return null;Shot("Mimic-awake",mimic.transform.position-ahead*3.2f-spot.right*1.2f+Vector3.up*1.3f,mimic.transform.position+Vector3.up*.6f,55);
            Object.DestroyImmediate(chest.gameObject);Object.DestroyImmediate(mimic.gameObject);
        }
        {
            var rune=DungeonFixtures.Rune(world.transform,"trial.rune",clear);foreach(var _ in Wait(.3f))yield return null;Shot("Rune",clear-ahead*3+Vector3.up*2.1f,clear,55);
            rune.Drive(true);foreach(var _ in Wait(.3f))yield return null;Shot("Rune-out",clear-ahead*3+Vector3.up*2.1f,clear,55);Object.DestroyImmediate(rune.gameObject);
        }
        foreach(var (tribe,id,high,far) in new[]{(Tribe.Penitent,"precentor",1.25f,3.4f),(Tribe.SluiceEel,"elder",.5f,4.2f)})
        {
            // The eel in a basin, and then the basin let out from under it.
            var bed=clear;if(id=="elder"){foreach(var _ in Tide(1))yield return null;var h=pool.floor.position;bed=h;for(int k=0;k<200;k++){var q=pool.floor.TransformPoint(new Vector3((k%14-6.5f)/7f*(pool.half.x-1.5f),-pool.cut,(k/14-6.5f)/7f*(pool.half.y-1.5f)));if(NavMesh.SamplePosition(q,out var n,.6f,NavMesh.AllAreas) && n.position.y<h.y-pool.cut+.2f && (bed==h || (n.position-h).sqrMagnitude<(bed-h).sqrMagnitude))bed=n.position;}
                Put(Ground(pool.floor.TransformPoint(0,0,-pool.half.y+1)),bed);foreach(var _ in Wait(.5f))yield return null;}
            var make=CreatureVariants.Make(tribe,id);var b=CreatureVariants.Spawn(make,bed,Quaternion.LookRotation(-ahead));foreach(var _ in Wait(.7f))yield return null;
            var v=b?b.GetComponent<CreatureVariant>():null;int want=VariantTuning.Live.For(id).pieces.Length;Ok(v && v.Pieces>=want,$"{make.title} stands in all it wears ({(v?v.Pieces:0)} of {want}; {make.hp} life)");
            if(!b)continue;var o=b.transform;
            if(id=="elder"){foreach(var _ in Wait(1.5f))yield return null;Shot("elder-water",o.position+o.forward*4+o.right*2.5f+Vector3.up*2.4f,o.position+Vector3.up*.6f,50);foreach(var (n,way) in new[]{("front",o.forward),("side",o.right),("back",o.right-o.forward)})Shot("elder-"+n,o.position+way.normalized*3+Vector3.up*1.7f,o.position+Vector3.up*.55f,58,3.5f);foreach(var _ in Tide(0))yield return null;foreach(var _ in Wait(1.6f))yield return null;Ok(b.GetComponent<SluiceEel>().Stranded || b.GetComponent<SluiceEel>().Strands>0 || b.GetComponent<SluiceEel>().Away,"the Elder keeps an eel's ways when the water goes");
                b.enabled=false;}else{Shot(id+"-front",o.position+o.forward*far+o.right*far*.35f+Vector3.up*(high+.3f),o.position+Vector3.up*high,50);Shot(id+"-side",o.position+o.right*far+Vector3.up*(high+.2f),o.position+Vector3.up*high,50);Shot(id+"-back",o.position-o.forward*far*.8f+o.right*far*.5f+Vector3.up*(high+.7f),o.position+Vector3.up*high,50);}
            if(id=="precentor")
            {
                // The Tidewarden's bell, on somebody.
                var bag=me.GetComponent<Inventory>();var kept=bag.items.ToList();bag.ClearItems();foreach(var d in EquipmentSets.Pieces(EquipmentSets.For("tidewarden"))){bag.AddItem(d.Create());bag.Outfit(bag.items.Count-1);}
                Put(Ground(o.position-ahead*2.5f),o.position);b.enabled=true;yield return null;var gear=GearEffects.Of(bag);
                typeof(GearEffects).GetMethod("Defended",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(gear,new object[]{true});yield return null;
                Ok(gear.Knells==1 && StatusBearer.Of(b.Life,false)?.Has(StatusKind.Wet)==true,"the Tidewarden's perfect guard rings and drenches who is near");
                Show(true);foreach(var _ in Wait(.4f))yield return null;var p=me.transform;foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))m.gameObject.SetActive(false);
                Shot("Armour-front",p.position+p.forward*2.6f+p.right*.7f+Vector3.up*1.3f,p.position+Vector3.up*.95f,48,2.2f);Shot("Armour-back",p.position-p.forward*2.6f+p.right*.9f+Vector3.up*1.4f,p.position+Vector3.up*.95f,48,2.2f);Show(false);
                bag.ClearItems();foreach(var it in kept)bag.AddItem(it);
            }
            Object.DestroyImmediate(b.gameObject);
        }
        // ---- Three of the file and the Precentor at their head.
        {
            var first=CreatureVariants.Spawn(CreatureVariants.Make(Tribe.Penitent,"precentor"),clear,Quaternion.LookRotation(-ahead));foreach(var _ in Wait(.4f))yield return null;
            var rest=new List<MonsterBrain>();for(int k=1;k<4;k++)rest.Add(CreatureVariants.Spawn(CreatureVariants.Base(Tribe.Penitent),Ground(clear+Quaternion.Euler(0,k*80,0)*ahead*1.6f),Quaternion.LookRotation(-ahead)));
            foreach(var _ in Wait(1))yield return null;var lead=first.GetComponent<Penitent>();Ok(lead.Head==lead && rest.All(x=>x.GetComponent<Penitent>().Head==lead),"the Precentor walks at the head of the file");
            first.Life.ReceiveHit(new CombatImpact(me.transform,first.transform.position+Vector3.up,"Test","Blunt",99999,0,0,null,Vector3.forward,BodyPart.Body,1));foreach(var _ in Wait(1))yield return null;
            Ok(first.Life.IsDead && rest.All(x=>x.GetComponent<Penitent>().Now!=Penitent.Mood.Walking),$"and when it falls they break ({string.Join(", ",rest.Select(x=>x.GetComponent<Penitent>().Now))})");
            Object.DestroyImmediate(first.gameObject);foreach(var x in rest)if(x)Object.DestroyImmediate(x.gameObject);
        }
        // ---- The forge
        var tideWorks=GuildForge.Recipes.Where(r=>r.id.StartsWith("tide.") || r.id is "knell" or "tideglass").ToArray();
        Ok(tideWorks.Length==6 && tideWorks.All(r=>r.inputs.All(n=>GuildForge.Mineral(n.Item1))),$"the forge knows six works of bronze, glass and pearl ({tideWorks.Length}; missing {string.Join(",",tideWorks.SelectMany(r=>r.inputs).Where(n=>!GuildForge.Mineral(n.Item1)).Select(n=>n.Item1))})");
        Show(true);me.GetComponent<Health>().Invulnerable=false;
    }
}
