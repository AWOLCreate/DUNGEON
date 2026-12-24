using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// The Drowned Cathedral's fight, its creatures and its traps, in Play Mode. Nobody plays: the player is set down where each
// thing should happen, cannot be killed, and what happens is looked at.
//   Dungeon > Drowned Cathedral > Try the boss | Try the creatures and traps      (batch: -executeMethod CathedralTrial.Boss / .Beasts / .All)
// Prints "CATHEDRAL PASS/FAIL ..." and "CATHEDRAL trial N checks, M failures". Pictures go where CombatLabCheck puts them.
[InitializeOnLoad]
public static partial class CathedralTrial
{
    const string Key="Cathedral.Tried";
    static IEnumerator job;static int count,errors,frame=-1;static float started;
    static KistaWorld world;static PlayerAttack me;static Health life;static Transform hall;
    static CathedralTrial(){EditorApplication.update+=Tick;}
    static void Ok(bool pass,string what){count++;if(!pass)errors++;Debug.Log((pass?"CATHEDRAL PASS ":"CATHEDRAL FAIL ")+what);}
    [MenuItem("Dungeon/Drowned Cathedral/Try the boss")] public static void Boss()=>Begin("boss");
    [MenuItem("Dungeon/Drowned Cathedral/Try the creatures and traps")] public static void Beasts()=>Begin("beasts");
    public static void All()=>Begin("all");
    // Many dungeons, each grown to its last night (-seeds N): every room must be reachable. A room that is not is drawn in the log.
    public static void Growth()=>Begin("growth");
    static void Begin(string mode)
    {
        SessionState.SetString(Key,mode);SessionState.SetInt("Kista.Seed",7);SessionState.SetInt("Kista.Force",mode is "beasts" or "growth" or "saint"?-1:2);SessionState.SetString("Dungeon.Modifiers.Force","none");
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        string mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || frame==Time.frameCount)return;
        frame=Time.frameCount;
        try
        {
            Time.captureFramerate=30;if(started==0)started=Time.realtimeSinceStartup;
            if(Time.realtimeSinceStartup-started>2700)throw new TimeoutException("the trial ran out of time");
            job??=Trial(mode);if(job.MoveNext())return;
        }
        catch(Exception e){Debug.LogException(e);Ok(false,"the trial threw "+e.Message);}
        Time.captureFramerate=0;CathedralTide.Force=-1;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.SetInt("Kista.Force",-1);SessionState.EraseString("Dungeon.Modifiers.Force");
        job=null;started=0;Debug.Log($"CATHEDRAL trial {count} checks, {errors} failures");int bad=errors;count=errors=0;
        if(Application.isBatchMode)EditorApplication.Exit(bad>0?1:0);else EditorApplication.ExitPlaymode();
    }

    // ---- Hands ------------------------------------------------------------------------------------------------------------
    static IEnumerable Wait(float s){float until=Time.time+s;while(Time.time<until)yield return null;}
    static IEnumerable Until(Func<bool> done,float s){float until=Time.time+s;while(Time.time<until && !done())yield return null;}
    static Vector3 Ground(Vector3 at,float within=3)=>NavMesh.SamplePosition(at,out var hit,within,NavMesh.AllAreas)?hit.position:at;
    static void Put(Vector3 p,Vector3? look=null)
    {
        var body=me.GetComponent<CharacterController>();body.enabled=false;me.transform.position=p+Vector3.up*.05f;
        if(look is Vector3 l){var way=l-p;way.y=0;if(way.sqrMagnitude>.01f)me.transform.rotation=Quaternion.LookRotation(way);}
        body.enabled=true;Physics.SyncTransforms();
    }
    // Whoever takes a picture has to be there: rooms and lamps far from the player are switched off.
    static IEnumerable Near(Transform of,Vector3 at){Put(Ground(of.TransformPoint(at),4),of.position);foreach(var _ in Wait(1))yield return null;}
    static CombatImpact Blow(Vector3 at,int damage,BodyPart part=BodyPart.Body,float stun=0)=>new(me.transform,at,"Test","Blunt",damage,stun,0,null,Vector3.forward,part,1);
    static KistaWorld Raise()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;Object.DestroyImmediate(live.gameObject);
        return KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Cathedral"));
    }
    // Nobody but whom the trial brings.
    static void Clear()
    {
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(!m.GetComponent<SeaBishop>())Object.DestroyImmediate(m.gameObject);
        if(TrapDirector.Live)foreach(var t in TrapDirector.Live.Placed.ToArray())if(t)t.gameObject.SetActive(false);
    }
    static void Shot(string name,Transform of,Vector3 at,Vector3 look,float wide=58)
    {
        System.IO.Directory.CreateDirectory("Logs/Combat/Cathedral");
        var cam=new GameObject("Observer").AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=wide;cam.farClipPlane=200;
        cam.transform.SetPositionAndRotation(of.TransformPoint(at),Quaternion.LookRotation(of.TransformDirection(look-at)));
        var target=RenderTexture.GetTemporary(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);var last=RenderTexture.active;
        cam.targetTexture=target;cam.Render();RenderTexture.active=target;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();System.IO.File.WriteAllBytes("Logs/Combat/Cathedral/"+name+".png",tex.EncodeToPNG());
        RenderTexture.active=last;cam.targetTexture=null;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(tex);Object.DestroyImmediate(cam.gameObject);
    }
    static IEnumerator Trial(string mode)
    {
        for(float limit=Time.realtimeSinceStartup+90;!(KistaWorld.Live && DungeonParty.Local<PlayerAttack>());){if(Time.realtimeSinceStartup>limit){Ok(false,"no world or no player");yield break;}yield return null;}
        var place=Resources.Load<DestinationDefinition>("World/Cathedral");
        Ok(place && place.Raisable && place.biome.boss && place.biome.boss.tribe==Tribe.SeaBishop,"the cathedral, its creatures and its boss have been imported (Import kit, Import creatures)");
        if(errors>0)yield break;
        if(mode=="growth"){foreach(var _ in Growths())yield return null;yield break;}
        world=Raise();me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();life.Invulnerable=true;CathedralTide.Force=0;
        foreach(var _ in Wait(1))yield return null;
        if(mode=="saint"){foreach(var _ in Statue())yield return null;life.Invulnerable=false;yield break;}
        if(mode.StartsWith("flow")){foreach(var _ in Flows(mode))yield return null;life.Invulnerable=false;yield break;}
        if(mode!="beasts")foreach(var _ in Fight())yield return null;
        if(mode!="boss")foreach(var _ in Lives())yield return null;
        life.Invulnerable=false;
    }

    static IEnumerable Growths()
    {
        var args=Environment.GetCommandLineArgs();int k=Array.IndexOf(args,"-seeds"),seeds=k>=0?int.Parse(args[k+1]):24;
        KistaWorld.CutOff=Draw;int whole=0;var bad=new List<string>();
        for(int seed=1;seed<=seeds;seed++)
        {
            SessionState.SetInt("Kista.Seed",seed);world=Raise();yield return null;
            while(world.plan.day<3){if(!world.Grow()){bad.Add($"{seed} after day {world.plan.day}");break;}yield return null;yield return null;}
            if(world.plan.day>=3)whole++;
        }
        KistaWorld.CutOff=null;Ok(whole==seeds,$"{whole} of {seeds} dungeons grow to their last night, every room reachable ({string.Join(", ",bad)})");
    }
    // The floor from above, north up: '#' no floor to walk on, '.' reached from the entrance, 'x' not, lower case letters for a floor below the doors'.
    static void Draw(KistaWorld w,int i,Vector3 home)
    {
        var r=w.plan.rooms[i];var at=w.Rooms[i];var text=new System.Text.StringBuilder($"CUT OFF seed {w.plan.seed} day {w.plan.day} r{i} {r.module} {r.width:0.0}x{r.length:0.0} yaw {r.yaw:0} azure {r.azure}\n");
        for(float z=r.length*.5f+3;z>=-r.length*.5f-3;z-=.5f)
        {
            for(float x=-r.width*.5f-3;x<=r.width*.5f+3;x+=.5f)
            {
                if(!NavMesh.SamplePosition(at.TransformPoint(x,-.7f,z),out var hit,1.1f,NavMesh.AllAreas) || new Vector2(hit.position.x-at.TransformPoint(x,0,z).x,hit.position.z-at.TransformPoint(x,0,z).z).magnitude>.3f){text.Append('#');continue;}
                var path=new NavMeshPath();bool come=NavMesh.CalculatePath(home,hit.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
                bool low=at.InverseTransformPoint(hit.position).y<-.1f;text.Append(come?low?'o':'.':low?'w':'x');
            }
            text.Append('\n');
        }
        Debug.LogWarning(text.ToString());
    }

    // ---- The High Altar ---------------------------------------------------------------------------------------------------------
    static IEnumerable Fight()
    {
        for(int n=0;n<12 && world.plan.boss<0 && world.plan.day<4;n++){world.Grow();foreach(var _ in Wait(.7f))yield return null;}
        Ok(world.plan.boss>=0,$"the High Altar is found (day {world.plan.day})");if(world.plan.boss<0)yield break;
        foreach(var _ in Wait(1.5f))yield return null;
        var r=world.plan.rooms[world.plan.boss];hall=world.Rooms[world.plan.boss];var boss=world.Bishop;
        Ok(r.module=="High Altar" && boss && !world.King && !world.Colossus,$"it is the High Altar and only the Walking Chapel is in it ({r.module})");if(!boss)yield break;
        Clear();
        Ok(boss.Now==SeaBishop.Phase.Dormant && !boss.Brain.enabled && Vector3.Dot(boss.transform.forward,-hall.forward)>.95f,"it sleeps before the altar, facing the doors");
        Ok(boss.Piers.Count==8 && boss.Wheels.Count==2,$"eight piers to stand behind and two wheels to turn ({boss.Piers.Count}, {boss.Wheels.Count})");
        bool stand=boss.Wheels.All(w=>NavMesh.SamplePosition(w.transform.position+w.transform.forward*1.2f,out var _,1,NavMesh.AllAreas));Ok(stand,"both wheels can be reached");
        // From the doorway.
        Put(Ground(world.HallDoor(0,2.5f)),boss.transform.position);int full=boss.Life.CurrentHealth;boss.Life.ReceiveHit(Blow(boss.transform.position+Vector3.up*2,400));
        foreach(var _ in Wait(9))yield return null;
        Ok(boss.Now==SeaBishop.Phase.Dormant && boss.Life.CurrentHealth==full && boss.Stirs>0,$"it can be looked at from the doors, and shot at, and it only stirs ({boss.Stirs} times)");
        Shot("Boss1-Asleep",hall,new Vector3(0,2.2f,-24),new Vector3(0,1.6f,8));
        Put(Ground(world.HallDoor(0,-7)),boss.transform.position);
        foreach(var _ in Until(()=>boss.Now==SeaBishop.Phase.Rising,3))yield return null;
        Ok(boss.Now==SeaBishop.Phase.Rising && world.HallSealed,"whoever walks in wakes it, and the hall is sealed");
        foreach(var _ in Until(()=>boss.Now==SeaBishop.Phase.Chapel,9))yield return null;
        Ok(boss.Now==SeaBishop.Phase.Chapel && boss.Brain.enabled && !boss.Life.Invulnerable,$"it is on its feet after {boss.FightAt-boss.RoseAt:0.0} s");
        Shot("Boss2-Risen",hall,new Vector3(4,1.7f,-9),new Vector3(0,2.4f,8));
        var sway=boss.GetComponentInChildren<TideSway>();Ok(sway && sway.Count>0,"what hangs from it swings");
        Put(Ground(world.HallDoor(0,3)));foreach(var _ in Wait(.3f))yield return null;
        Ok(boss.Turned>0 && world.InHall(me.transform.position,0),"nobody who has stood inside may leave");
        foreach(var _ in Blows(boss,SeaBishop.ChapelMoves))yield return null;
        Ok(boss.Tolls>0 && boss.Bubbles>0 && boss.Called>0,$"the bell has rung, the froth has flown and its young have come ({boss.Tolls}, {boss.Bubbles}, {boss.Called})");
        Clear();
        // Its legs.
        for(int n=0;n<8 && boss.Fells==0;n++){boss.Life.ReceiveHit(Blow(boss.GetComponentsInChildren<Transform>().First(t=>t.name=="Shin1L").position,60,BodyPart.Joint,1));yield return null;}
        Ok(boss.Fells>0 && boss.Felled && boss.legGone.Any(g=>g),"a pair of legs can be broken, and it goes down on its belly");
        foreach(var _ in Until(()=>!boss.Felled,12))yield return null;
        Ok(!boss.Felled && boss.Brain.enabled,"and it gets up again");
        // The wheels.
        boss.Only("CrabPincer");boss.Drain();foreach(var _ in Wait(5))yield return null;
        Ok(boss.Drained && boss.Surface<SeaBishop.EbbDepth+.05f,$"a wheel lets the water out ({boss.Surface:0.00} m)");
        foreach(var _ in Until(()=>!boss.Drained,30))yield return null;foreach(var _ in Wait(7))yield return null;
        Ok(boss.Surface>SeaBishop.ChapelDepth-.05f,$"and it comes back ({boss.Surface:0.00} m)");

        // The molt.
        for(int n=0;n<60 && boss.Now==SeaBishop.Phase.Chapel;n++){boss.Life.ReceiveHit(Blow(boss.transform.position+Vector3.up*2,600));yield return null;}
        float left=boss.Life.HealthPercent;Ok(boss.Now==SeaBishop.Phase.Molting && left>boss.moltAt-.02f && boss.Molts==1,$"at half its life it goes down, and no blow carries it past that ({left:P0})");
        var seen=new HashSet<int>();bool safe=true;int shot=0;var eye=me.playerCamera;
        for(float until=Time.time+22;Time.time<until && boss.Now==SeaBishop.Phase.Molting;)
        {
            if(boss.Scene)seen.Add(boss.Scene.ShotNow);safe&=boss.Life.Invulnerable;float t=boss.MoltTime;
            if(shot==0 && t>3.8f){shot++;Shot("Boss3-Seam",boss.transform,new Vector3(1.2f,1.5f,6),new Vector3(0,1.7f,1));}
            if(shot==1 && t>6.6f){shot++;Shot("Boss4-Molt",boss.transform,new Vector3(2.8f,1.5f,7.8f),new Vector3(0,2.4f,0));}
            if(shot==2 && t>12.1f){shot++;Shot("Boss5-Struck",boss.transform,new Vector3(0,1.3f,9.6f),new Vector3(0,2.4f,0));}
            yield return null;
        }
        Ok(Enumerable.Range(0,7).All(seen.Contains) && safe,$"the scene runs through its seven shots and nobody can touch him in it ({string.Join(",",seen.Where(s=>s>=0).OrderBy(s=>s))})");
        Ok(boss.Now==SeaBishop.Phase.Bishop && boss.Brain.data.name=="SeaBishop" && boss.Brain.Bodies==1,"and the Sea Bishop stands before the shell he came out of");
        Ok(boss.Husk && boss.Husk.Now==SeaHusk.State.Lying && !boss.Life.Invulnerable && Mathf.Abs(boss.Life.HealthPercent-left)<.001f,"the shell is empty and the life in him is the same one");
        foreach(var _ in Wait(.8f))yield return null;
        Ok(eye && eye.enabled && !me.GetComponent<CombatController>().MenuOpen,"the player has his eyes and hands back");
        sway=boss.Brain.visual.GetComponent<TideSway>();Ok(sway && sway.Count>=18,$"his hair, beard and stole hang free ({(sway?sway.Count:0)} lines)");
        Shot("Boss6-Bishop",boss.transform,new Vector3(1.6f,1.7f,5.2f),new Vector3(0,2,0));

        // His own.
        int hooked=boss.Harpoons,under=boss.Breaches,runs=boss.Husk?boss.Husk.Runs:0,waves=boss.Waves;float inside=0;int looks=0,deep=0;
        foreach(var _ in Blows(boss,SeaBishop.RiteMoves)){if(sway){inside=Mathf.Max(inside,sway.Worst);looks++;if(sway.Worst>.05f)deep++;}yield return null;}
        Ok(boss.Harpoons>hooked && boss.Breaches>under && boss.Hours>0 && boss.Waves>=waves+5,$"the harpoon is thrown, he goes under, the Hour strikes three times ({boss.Harpoons-hooked}, {boss.Breaches-under}, {boss.Hours}; {boss.Waves-waves} waves)");
        Ok(!boss.Husk || boss.Husk.Runs>runs,"the shell gets up when he points at it");
        // A thrash of the whole body may press a lock in for an instant; it may not lie there.
        Ok(deep<looks*.02f,$"what hangs from him stays out of him: over 5 cm inside in {deep} of {looks} looks, {inside*100:0.0} cm at worst");
        // Drained from under him.
        foreach(var _ in Until(()=>!boss.Drained && boss.Brain.Strike==null,30))yield return null;
        boss.Only("BishopBreach");for(float until=Time.time+40;Time.time<until && !boss.Under;){if(Time.frameCount%25==0 && boss.Brain.Strike==null)Before(boss,7);yield return null;}
        bool dived=boss.Under;if(dived)boss.Drain();foreach(var _ in Until(()=>boss.Stranded,2))yield return null;
        Ok(dived && boss.Stranded && boss.Strands>0,"turn a wheel while he is under and he lies on a bare floor");
        foreach(var _ in Wait(1.6f))yield return null;
        Shot("Boss7-Stranded",boss.transform,new Vector3(2.4f,1.7f,4.6f),new Vector3(0,.8f,0));
        foreach(var _ in Until(()=>!boss.Stranded,9))yield return null;Ok(!boss.Stranded && boss.Brain.enabled,"he gets his breath back");
        // The end of him.
        boss.Only(null);boss.Life.ReceiveHit(Blow(boss.transform.position+Vector3.up*2,99999));
        var carve=boss.GetComponent<Carvable>();foreach(var _ in Until(()=>carve.CanCarve,12))yield return null;
        Ok(boss.Now==SeaBishop.Phase.Fallen && world.plan.defeated && !world.HallSealed,"when he falls the hall opens");
        Ok(carve.CanCarve && boss.Brain.data.harvest.Count(h=>h.guaranteed && h.item)>=2,"and what he leaves can be taken");
        foreach(var _ in Wait(5))yield return null;Shot("Boss8-Fallen",boss.transform,new Vector3(2.8f,2,4),new Vector3(0,.4f,-.6f));
        Shot("Boss9-FallenSide",boss.transform,new Vector3(4.2f,.7f,0),new Vector3(0,.5f,0));
        // Where his flesh is, over the floor he lies on: the skin as it is posed now.
        var skins=boss.Brain.visual.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled).ToArray();float low=float.MaxValue,high=float.MinValue;
        // Straight from the bones: a baked mesh comes out in a scale of its own.
        string deepest="";
        foreach(var s in skins)
        {
            var mesh=s.sharedMesh;var v=mesh.vertices;var w=mesh.boneWeights;var pose=s.bones.Select((b,i)=>b?b.localToWorldMatrix*mesh.bindposes[i]:Matrix4x4.identity).ToArray();
            for(int i=0;i<v.Length;i+=7)
            {
                var k=w[i];float y=pose[k.boneIndex0].MultiplyPoint3x4(v[i]).y*k.weight0+pose[k.boneIndex1].MultiplyPoint3x4(v[i]).y*k.weight1+pose[k.boneIndex2].MultiplyPoint3x4(v[i]).y*k.weight2+pose[k.boneIndex3].MultiplyPoint3x4(v[i]).y*k.weight3;
                // The fan of his tail stands upright: its lower half goes into the floor he lies on.
                if(y<low && !(s.bones[k.boneIndex0] && s.bones[k.boneIndex0].name.StartsWith("Fan"))){low=y;deepest=s.name+" at "+s.bones[k.boneIndex0]?.name;}high=Mathf.Max(high,y);
            }
        }
        float under0=NavMesh.SamplePosition(boss.transform.position,out var bed,4,NavMesh.AllAreas)?bed.position.y:boss.transform.position.y;Ok(low-under0<.12f && low-under0>-.35f,$"he lies on the floor, not over it ({low-under0:0.00} to {high-under0:0.00} m, his own place {boss.transform.position.y-under0:0.00}, lowest {deepest})");
        Ok(world.SealBars==0 && boss.Surface<SeaBishop.EbbDepth+.1f,"the bars are gone and the water with them");
    }
    // Sets the player down in front of it, inside the hall.
    static void Before(SeaBishop boss,float far)
    {
        var here=hall.InverseTransformPoint(boss.transform.position);var way=hall.InverseTransformDirection(boss.transform.forward);var to=here+way*far;
        if(Mathf.Abs(to.x)>15 || to.z<-26 || to.z>15){var mid=new Vector3(0,0,-3)-here;mid.y=0;to=here+(mid.sqrMagnitude>1?mid.normalized:Vector3.back)*far;}
        Put(Ground(hall.TransformPoint(to),4),boss.transform.position);
    }
    static IEnumerable Blows(SeaBishop boss,string[] ids)
    {
        foreach(var id in ids)
        {
            var m=boss.Brain.data.attacks.FirstOrDefault(a=>a.id==id);if(m==null){Ok(false,id+" is not among its blows");continue;}
            foreach(var _ in Until(()=>boss.Brain.Strike==null,16))yield return null;
            boss.Only(id);float far=Mathf.Clamp(m.minimum+1.6f,3.6f,Mathf.Max(3.7f,m.reach-.6f));bool thrown=false,shown=false;int n=0;
            for(float until=Time.time+34;Time.time<until;n++)
            {
                var s=boss.Brain.Strike;
                if(s!=null && s.id==id){thrown=true;shown|=boss.Playing==id;}
                else if(thrown)break;else if(n%25==0)Before(boss,far);
                yield return null;
            }
            Ok(thrown && shown && boss.InFight,$"{id} is thrown and seen ({m.Duration:0.0} s)");
        }
        boss.Only(null);
    }

    // ---- What else lives there --------------------------------------------------------------------------------------------------------
    static MonsterBrain Bring(string kind,Vector3 at,Vector3 look)
    {
        var d=Resources.Load<MonsterDefinition>(SeaBishop.Folder+kind);var way=look-at;way.y=0;
        return Object.Instantiate(d.prefab,Ground(at),way.sqrMagnitude>.01f?Quaternion.LookRotation(way):Quaternion.identity,world.transform).GetComponent<MonsterBrain>();
    }
    static void Tide(float level){CathedralTide.Force=level;foreach(var p in CathedralTide.Live.Pools)p.surface=p.At(level);}
    static Vector3 Deep(CathedralTide.Pool p)
    {
        var best=p.floor.position;float low=float.MaxValue;
        for(float x=-p.half.x+1;x<p.half.x-1;x+=.75f)for(float z=-p.half.y+1;z<p.half.y-1;z+=.75f)
            if(NavMesh.SamplePosition(p.floor.TransformPoint(x,-p.cut,z),out var hit,.4f,NavMesh.AllAreas) && hit.position.y<low-.02f){low=hit.position.y;best=hit.position;}
        return best;
    }
    static IEnumerable Lives()
    {
        CathedralTide.Force=0;for(int n=0;n<4 && world.plan.day<3;n++){world.Grow();foreach(var _ in Wait(.7f))yield return null;}
        foreach(var _ in Wait(2))yield return null;
        var plan=world.plan;var tide=CathedralTide.Live;
        // As it was laid out.
        var dens=world.GetComponentsInChildren<HuntSpawner>(true).Where(h=>h.monster).ToArray();var kinds=dens.GroupBy(d=>d.monster.tribe).ToDictionary(g=>g.Key,g=>g.Sum(d=>d.count));
        Ok(CathedralEcology.Kinds.Where(t=>t!=Tribe.Immured).All(kinds.ContainsKey) && kinds.Keys.All(CathedralEcology.Native),"its rooms are kept by its own ("+string.Join(", ",kinds.Select(k=>$"{k.Key} {k.Value}"))+")");
        var laid=TrapDirector.Live.Placed.Where(t=>t).GroupBy(t=>t.Kind).ToDictionary(g=>g.Key,g=>g.Count());
        Ok(laid.Count>0 && CathedralSnares.Kinds.Any(laid.ContainsKey) && TrapDirector.Live.Placed.Where(t=>t && !CathedralSnares.Kinds.Contains(t.Kind)).All(t=>plan.ways.Any(w=>t.id.StartsWith(w.id))),"the traps in its rooms are its own, and those of its passages what any passage has ("+string.Join(", ",laid.Select(t=>$"{t.Key} {t.Value}"))+")");
        Clear();
        // A dry floor to work on, and a basin.
        int dry=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>!plan.rooms[i].azure && CathedralPlan.Shape(plan,i).cut<.01f).OrderByDescending(i=>plan.rooms[i].module=="Choir Stalls"?99:plan.rooms[i].width*plan.rooms[i].length/1000).FirstOrDefault();
        var basin=tide.Pools.Where(p=>p.room!=plan.boss && p.cut>=1 && p.sluice).OrderByDescending(p=>p.cut).FirstOrDefault();
        Ok(dry>0 && basin!=null,"there is a dry hall and a deep basin to try them in");if(dry<=0 || basin==null)yield break;
        var floor=world.Rooms[dry];Vector3 At(float x,float z)=>Ground(floor.TransformPoint(x,0,z));

        // The Penitents.
        Put(At(0,-plan.rooms[dry].length*.5f+2),floor.position);
        var file=Enumerable.Range(0,3).Select(k=>Bring("Penitent",floor.TransformPoint(0,0,3-k*1.6f),floor.TransformPoint(0,0,9)).GetComponent<Penitent>()).ToArray();
        foreach(var _ in Wait(1))yield return null;
        var first=file.FirstOrDefault(p=>p.Head==p);Ok(first && file.All(p=>p.Head==first),"three of the drowned make one file");
        var track=new List<Vector3>();float walked=0;var last=first?first.transform.position:default;
        for(float until=Time.time+8;first && Time.time<until;){walked+=(first.transform.position-last).magnitude;last=first.transform.position;yield return null;}
        Ok(walked>2.5f && file.All(p=>p.Now==Penitent.Mood.Walking) && file.Where(p=>p!=first).All(p=>(p.transform.position-first.transform.position).magnitude<7),$"they walk their round together and mind nobody ({walked:0.0} m in 8 s)");
        Shot("Life1-Procession",first.transform,new Vector3(2.6f,1.5f,3.4f),new Vector3(0,1,-1.4f));
        Tide(1);foreach(var _ in Wait(1))yield return null;Ok(file.All(p=>p.Now==Penitent.Mood.Singing) && Penitent.Sung(first.transform.position),"at the flood they stop and sing");Shot("Life2-Song",first.transform,new Vector3(1.2f,1.4f,2.6f),new Vector3(0,1.3f,0));Tide(0);
        foreach(var _ in Wait(1))yield return null;
        for(float until=Time.time+5;Time.time<until && file.Any(p=>p.Now!=Penitent.Mood.Roused);){Put(Ground(first.transform.position+first.transform.forward*.8f,1),first.transform.position);yield return null;}
        Ok(file.All(p=>p.Now==Penitent.Mood.Roused) && file.All(p=>p.GetComponent<MonsterBrain>().enabled),"stand in their way and all of them turn at once");
        var one=file[1].GetComponent<MonsterBrain>();one.Life.ReceiveHit(Blow(one.transform.position+Vector3.up,9999));foreach(var _ in Wait(2.4f))yield return null;
        Ok(one.State==HuntState.Dead && !file[1].Lit,"a struck one falls and its candle goes out");Clear();

        // The Vigil Saint.
        Put(At(0,-7),At(0,4));var saint=Bring("VigilSaint",At(0,4),At(0,-7)).GetComponent<VigilSaint>();foreach(var _ in Wait(1))yield return null;
        var stood=saint.transform.position;foreach(var _ in Wait(3))yield return null;Ok(saint.Watched && (saint.transform.position-stood).magnitude<.01f,"a statue somebody is looking at is a statue");
        Shot("Life3-Saint",saint.transform,new Vector3(1.4f,1.6f,3.2f),new Vector3(0,1.2f,0));
        Put(At(0,-7),At(0,-20));foreach(var _ in Wait(1.7f))yield return null;float come=(saint.transform.position-stood).magnitude;Put(At(0,-7),saint.transform.position);foreach(var _ in Wait(.3f))yield return null;
        stood=saint.transform.position;foreach(var _ in Wait(1.5f))yield return null;Ok(come>1.5f && saint.Steps>0 && (saint.transform.position-stood).magnitude<.01f,$"look away and it is {come:0.0} m nearer; look back and it stands");
        // How near it comes, and that it breaks open there by itself: CathedralSaintTrial.cs.
        // A candle at its feet keeps watch for whoever lit it.
        var hand=me.GetComponent<PlayerAttack>();var pack=me.GetComponent<Inventory>();Put(Ground(saint.transform.position+saint.transform.forward*1.7f,1),saint.transform.position);foreach(var _ in Wait(.3f))yield return null;
        bool none=!saint.Candle.Usable(hand,out var why) && why.Contains("Candle");pack.AddItem(SaintCandle.Item.Create());bool lit=saint.Candle.Use(hand);foreach(var _ in Wait(.6f))yield return null;
        Ok(none && lit && saint.Kept && Interactable.Find(hand,SaintCandle.Wax)<0,"a candle can be lit at its feet by whoever has one, and is used up");Shot("Life3-Candle",saint.transform,new Vector3(1.1f,1.1f,2.6f),new Vector3(0,.8f,0));
        stood=saint.transform.position;Put(At(0,-7),At(0,-20));foreach(var _ in Wait(6))yield return null;Ok((saint.transform.position-stood).magnitude<.01f && saint.Kept,"while it burns the statue does not move, whoever looks away");
        // It stands right behind whoever it struck: they have gone on, or it has nowhere to go.
        Put(At(0,5),At(0,20));foreach(var _ in Wait(.3f))yield return null;stood=saint.transform.position;saint.Candle.Light(.4f);foreach(var _ in Wait(1.3f))yield return null;Ok(!saint.Kept && (saint.transform.position-stood).magnitude>1,$"and when it is out, it does ({(saint.transform.position-stood).magnitude:0.0} m)");
        // Strike it.
        int thrown=StoneFall.Thrown;Put(At(0,-7),saint.transform.position);foreach(var _ in Wait(.3f))yield return null;var self=saint.GetComponent<MonsterBrain>();self.Life.ReceiveHit(Blow(saint.transform.position+Vector3.up*1.4f,12));
        foreach(var _ in Wait(.4f))yield return null;Ok(saint.Now==VigilSaint.Phase.Breaking && !self.Life.IsDead && saint.Pose=="StanceHold","one blow, and it holds its own breast shut");Shot("Life3-Hold",saint.transform,new Vector3(-1.4f,1.7f,3),new Vector3(0,1.3f,0));
        foreach(var _ in Wait(1.7f))yield return null;Ok(saint.Pose=="StanceBreach","an arm comes out through it");Shot("Life3-Arm",saint.transform,new Vector3(-1.3f,1.7f,2.6f),new Vector3(0,1.3f,0));
        foreach(var _ in Until(()=>StoneFall.Thrown-thrown>60,5))yield return null;Ok(StoneFall.Thrown-thrown>60,$"and then it is in {StoneFall.Thrown-thrown} pieces");foreach(var _ in Wait(.35f))yield return null;Shot("Life3-Out",self.transform,new Vector3(-1.8f,1.6f,3.6f),new Vector3(0,1,0));
        foreach(var _ in Until(()=>self.data.tribe==Tribe.Immured,8))yield return null;foreach(var _ in Wait(.2f))yield return null;
        Ok(self.data.tribe==Tribe.Immured && self.enabled && self.TryGetComponent<Immured>(out var _) && !self.GetComponent<VigilSaint>() && self.Life.CurrentHealth>=self.data.hp && StoneFall.Thrown-thrown>82,$"all of the statue is on the floor, and what was in it has a life of its own ({self.data.tribe}, awake {self.enabled}, {self.Life.CurrentHealth} of {self.data.hp}, {StoneFall.Thrown-thrown} pieces)");
        Shot("Life3-Immured",self.transform,new Vector3(1.6f,1.1f,2.8f),new Vector3(0,.6f,0));foreach(var _ in Until(()=>self.Strike!=null,9))yield return null;Ok(self.Strike!=null && self.Target,"it hunts whoever let it out");
        var glow=self.GetComponent<Immured>().Fire;float hot=glow?glow.Heat:0;self.Life.ReceiveHit(Blow(self.transform.position+Vector3.up*.6f,9999));foreach(var _ in Wait(5.2f))yield return null;Ok(self.State==HuntState.Dead && glow && hot>.9f && glow.Heat<.05f,$"dead, it goes cold ({self.State}, {self.Life.CurrentHealth} left, heat {hot:0.00} to {(glow?glow.Heat:-1):0.00})");Shot("Life3-Cold",self.transform,new Vector3(1.6f,1.6f,2.2f),new Vector3(0,.2f,0));Clear();
        // And one that was only ever a statue.
        var stone=Object.Instantiate(Resources.Load<GameObject>(MarbleStatue.Folder+"SaintPraying"),At(0,2),Quaternion.Euler(0,180,0),world.transform);foreach(var _ in Wait(.4f))yield return null;Shot("Life3-Prop",stone.transform,new Vector3(1.2f,1.5f,3),new Vector3(0,1.2f,0));
        thrown=StoneFall.Thrown;var knock=stone.GetComponent<Breakable>();var face=stone.transform.position+Vector3.up*1.4f;Put(At(0,-2),stone.transform.position);knock.Break(face,Vector3.forward);knock.Break(face,Vector3.forward);bool held=!knock.IsBroken;knock.Break(face,Vector3.forward);
        foreach(var _ in Wait(.3f))yield return null;Ok(held && knock.IsBroken && StoneFall.Thrown-thrown>40,$"a saint that is only stone takes three blows, and falls in {StoneFall.Thrown-thrown} pieces");foreach(var _ in Wait(2.5f))yield return null;Shot("Life3-Fallen",floor,floor.InverseTransformPoint(face)+new Vector3(1.8f,.4f,-3),floor.InverseTransformPoint(face)+Vector3.down*1.1f);
        Object.Destroy(stone);Clear();

        // The Relicback.
        // It has the hall to itself, and then somebody comes in at the far end.
        float half=plan.rooms[dry].length*.5f;Put(Ground(world.Rooms[0].position),floor.position);var crab=Bring("Relicback",At(0,half-3),At(0,-7)).GetComponent<Relicback>();foreach(var _ in Wait(2.6f))yield return null;
        {var to=At(0,-half+2)-crab.transform.position;Put(Ground(crab.transform.position+to.normalized*Mathf.Min(to.magnitude,11.5f)),crab.transform.position);}foreach(var _ in Until(()=>crab.Hiding,9))yield return null;
        bool hid=crab.Hiding;Shot("Life4-Vessel",crab.transform,new Vector3(.8f,.7f,1.5f),new Vector3(0,.3f,0));Ok(hid && crab.Hides>0,"a Relicback nobody has noticed is a piece of plate");
        Put(Ground(crab.transform.position+Vector3.forward*1.3f,1),crab.transform.position);foreach(var _ in Until(()=>crab.Sprung>0,3))yield return null;Ok(crab.Sprung>0 && !crab.Hiding,"until somebody bends down to it");
        Put(At(0,-plan.rooms[dry].length*.5f+2));crab.Smash();foreach(var l in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if((l.transform.position-crab.transform.position).magnitude<20)Object.Destroy(l.gameObject);   // it would take whichever is nearest
        var glass=Resources.Load<ItemDefinition>(SeaBishop.Folder+"RelicCup");var bait=Object.Instantiate(glass.worldPrefab,Ground(crab.transform.position+crab.transform.right*2.5f)+Vector3.up*.3f,Quaternion.identity,world.transform);bait.GetComponent<LootItem>().SetData(glass.Create());
        foreach(var _ in Until(()=>crab.Rehoused>0,22))yield return null;Ok(crab.Rehoused>0 && !crab.Bare && !bait,$"out of its shell it moves into the next thing of value it finds (moved in {crab.Rehoused} times, bare {crab.Bare}, {(bait?(bait.transform.position-crab.transform.position).magnitude:0):0.0} m from it, {crab.GetComponent<MonsterBrain>().State}, target {crab.GetComponent<MonsterBrain>().Target})");
        // Struck while it poses, the shell breaks and nothing is left of it: leave it alone until it goes about again.
        Put(Ground(world.Rooms[0].position));foreach(var _ in Until(()=>!crab.Hiding,6))yield return null;
        crab.GetComponent<Health>().ReceiveHit(Blow(crab.transform.position+Vector3.up*.3f,9999));foreach(var _ in Wait(.6f))yield return null;
        var cups=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Where(l=>l.GetData()?.definition==glass).Select(l=>l.transform.position-crab.transform.position).OrderBy(v=>v.magnitude).ToArray();
        Ok(cups.Length>0 && cups[0].magnitude<3,$"and drops it when it dies (dead {crab.GetComponent<Health>().IsDead}, shell broken {crab.Bare}, posing {crab.Hiding}, cups lie at {string.Join(" ",cups)})");Clear();

        // The Sluice Eel and the Votive, in a basin of their own.
        Tide(0);var deep=Deep(basin);var walk=Ground(basin.sluice.transform.position+basin.sluice.transform.forward*1.2f);Put(walk,deep);
        var eel=Bring("SluiceEel",deep,walk).GetComponent<SluiceEel>();foreach(var _ in Wait(1))yield return null;
        Ok(eel.Away && eel.GetComponentsInChildren<SkinnedMeshRenderer>().All(s=>!s.enabled),"at the ebb there is no eel");
        Tide(1);foreach(var _ in Until(()=>!eel.Away,4))yield return null;foreach(var _ in Wait(1))yield return null;Ok(!eel.Away && eel.Submerged,"it comes in with the sea, and stays under");
        bool wet=true;Put(Ground(deep+(walk-deep).normalized*1.5f),eel.transform.position);
        for(float until=Time.time+14;Time.time<until && eel.Rises==0;){wet&=CathedralEcology.Depth(eel.transform.position)>.2f;yield return null;}
        Ok(eel.Rises>0,"it rises to bite whoever wades");Put(walk,deep);
        for(float until=Time.time+5;Time.time<until;){wet&=CathedralEcology.Depth(eel.transform.position)>.2f;yield return null;}
        Ok(wet,"and never leaves the water");
        var light=Bring("Votive",eel.transform.position,walk).GetComponent<Votive>();foreach(var _ in Wait(1))yield return null;Shot("Life5-Votive",light.transform,new Vector3(1.1f,1.5f,1.9f),new Vector3(0,1.3f,0));
        light.GetComponent<Health>().ReceiveHit(Blow(light.transform.position+Vector3.up*1.4f,999));foreach(var _ in Wait(.5f))yield return null;
        Ok(light.Burst && light.Conducted>0 && StatusBearer.Of(eel.GetComponent<Health>(),false) is StatusBearer shocked && shocked.Has(StatusKind.Shocked),$"a votive burst over the water stuns what is in it ({light.Conducted})");
        foreach(var _ in Wait(4))yield return null;basin.sluice.Restore(1);foreach(var _ in Until(()=>eel.Stranded || eel.Away,20))yield return null;Ok(eel.Stranded && eel.Strands>0,"open the sluice on it and it lies on the bare floor");Shot("Life6-Stranded",eel.transform,new Vector3(1.8f,1.3f,1.8f),new Vector3(0,.2f,-.4f));basin.sluice.Restore(0);Clear();

        // What can happen here and nowhere else.
        Tide(0);Put(walk,deep);yield return null;var ev=DungeonEvents.Live;var fails=ev.Begin(DungeonEventKind.Sluice);
        Ok(fails!=null && fails.basin!=null,"a sluice near the party can fail");
        if(fails?.basin!=null)
        {
            foreach(var _ in Wait(6))yield return null;Ok(fails.basin.surface>-.3f && tide.Pools.Where(p=>p!=fails.basin && p.hold==null).All(p=>p.surface<-.1f),$"its basin fills at the ebb, and no other ({fails.basin.surface:0.00} m)");
            fails.ends=Time.time;foreach(var _ in Wait(.5f))yield return null;Ok(fails.Over && fails.basin.hold==null,"and goes back to the tide's own hours");
        }
        int here=DungeonDirector.RoomOf(world,world.Rooms,me.transform.position);int off=Enumerable.Range(1,plan.rooms.Count-1).Where(i=>i!=here && !plan.rooms[i].azure && (world.Rooms[i].position-me.transform.position).magnitude is >22 and <90).OrderBy(i=>(world.Rooms[i].position-me.transform.position).sqrMagnitude).FirstOrDefault();
        var start=world.Rooms[off].TransformPoint(0,CathedralPlan.Shape(plan,off).middle,0);var pilgrims=Enumerable.Range(0,3).Select(k=>Bring("Penitent",start+world.Rooms[off].forward*(1.6f-k*1.6f),start+world.Rooms[off].forward*9).GetComponent<Penitent>()).ToArray();
        foreach(var _ in Wait(1.5f))yield return null;var goes=ev.Begin(DungeonEventKind.Procession);Ok(goes!=null && goes.leader && goes.leader.Pilgrim,"a file of the drowned can leave its round for the party's hall"+(goes!=null?" ("+goes.subject+")":""));
        if(goes!=null && goes.leader){var set=goes.leader.transform.position;foreach(var _ in Wait(18))yield return null;Ok((goes.leader.transform.position-set).magnitude>7 && pilgrims.All(p=>(p.transform.position-goes.leader.transform.position).magnitude<9),$"and goes there together on foot ({(goes.leader.transform.position-set).magnitude:0.0} m in 18 s)");}
        Clear();

        foreach(var _ in Snares())yield return null;
    }

    // ---- What waits in it ------------------------------------------------------------------------------------------------------------------
    static T Lay<T>(string kind,Action<T,CathedralSnares.Site> set,out int room) where T:TrapVariant
    {
        var plan=world.plan;room=-1;
        for(int i=1;i<plan.rooms.Count;i++)
        {
            if(plan.rooms[i].azure || i==plan.boss)continue;
            foreach(var s in CathedralSnares.Sites(CathedralPlan.Shape(plan,i),plan.rooms[i]).Where(x=>x.kind==kind).Take(1))
            {
                var r=world.Rooms[i];room=i;return TrapVariant.Spawn<T>(r,"trial."+kind,plan.rooms[i].id,r.TransformPoint(s.at),r.rotation*Quaternion.Euler(0,s.yaw,0),7,"",t=>set?.Invoke(t,s));
            }
        }
        return null;
    }
    static IEnumerable Snares()
    {
        Tide(0);life.Invulnerable=false;
        void Whole(){life.RestoreFullHealth();}
        var gate=Lay<Floodgate>("floodgate",(t,s)=>{t.reach=s.reach;t.half=s.half;},out int _);
        if(gate)
        {
            foreach(var _ in Near(gate.transform,new Vector3(1.6f,0,7.5f)))yield return null;Shot("Trap1-Floodgate",gate.transform,new Vector3(1.6f,1.7f,6),new Vector3(0,.8f,0));Put(Ground(gate.plate.position,1),gate.transform.position);foreach(var _ in Until(()=>gate.Swept>0,5)){Whole();yield return null;}
            Ok(gate.Events>0 && gate.Swept>0,"a floodgate lets go when its stone is stepped on, and takes whoever stepped on it");foreach(var _ in Wait(2)){Whole();yield return null;}
            Ok(gate.State==TrapState.Triggered,"and is spent until the tide has stood behind it");gate.gameObject.SetActive(false);
        }
        else Ok(false,"nowhere for a floodgate");
        var toll=Lay<TollWire>("tollwire",(t,s)=>t.half=s.half,out int _);
        if(toll)
        {
            foreach(var _ in Near(toll.transform,new Vector3(.8f,0,-4.5f)))yield return null;var pool=CathedralEcology.PoolOf(toll.transform.position);Shot("Trap2-TollWire",toll.transform,new Vector3(.8f,1.4f,-2.4f),new Vector3(0,.7f,0));Put(toll.transform.position-toll.transform.forward*.1f);foreach(var _ in Until(()=>toll.Tolls>=3,7))yield return null;
            Ok(toll.Tolls>=3 && toll.Flooding && pool!=null && pool.hold.HasValue,$"a toll wire rings three times and calls the water ({toll.Tolls})");toll.gameObject.SetActive(false);Ok(pool==null || !pool.hold.HasValue,"which goes back to its own hours");
        }
        else Ok(false,"nowhere for a toll wire");
        var drain=Lay<Undertow>("undertow",null,out int _);
        if(drain)
        {
            Tide(1);foreach(var _ in Near(drain.transform,new Vector3(3.5f,0,-7)))yield return null;Shot("Trap3-Undertow",drain.transform,new Vector3(1.6f,2.6f,-2.6f),new Vector3(0,1,0));
            for(float until=Time.time+9;Time.time<until && drain.Bites==0;){Whole();if(!drain.Pulling)Put(Ground(drain.transform.position+Vector3.right*1.1f,1));yield return null;}
            Ok(drain.Events>0 && drain.Bites>0,$"an undertow draws a wader down and holds him ({drain.Bites})");drain.gameObject.SetActive(false);Tide(0);
        }
        else Ok(false,"nowhere for an undertow");
        int where=-1;var censer=Lay<SwingingCenser>("censer",(t,s)=>{t.height=5.4f;t.halfSpan=s.half;},out where);
        if(censer)
        {
            foreach(var _ in Near(censer.transform,new Vector3(1,0,-7)))yield return null;Shot("Trap4-Censer",censer.transform,new Vector3(.6f,1.7f,-4.6f),new Vector3(0,1.9f,0));bool quiet=false;
            for(float until=Time.time+9;Time.time<until && !(censer.Fired>0 && quiet);){Whole();if(Time.frameCount%30==0)Put(Ground(censer.transform.position,1));quiet|=SwingingCenser.Soothes(censer.transform.position);yield return null;}
            Ok(censer.Fired>0 && quiet,"a censer strikes whoever stands in its swing and trails its smoke");Put(Ground(censer.stand.transform.position+Vector3.back,2));censer.Work(censer.stand,me);foreach(var _ in Wait(1.6f)){Whole();yield return null;}
            Ok(censer.State==TrapState.Destroyed && censer.bowl.position.y<censer.transform.position.y+.7f,"let its chain go and it comes down");censer.gameObject.SetActive(false);
        }
        else Ok(false,"nowhere for a censer");
        var pane=Lay<Shatterglass>("shatterglass",null,out int _);
        if(pane)
        {
            foreach(var _ in Near(pane.transform,new Vector3(2.4f,0,7)))yield return null;Shot("Trap5-Shatterglass",pane.transform,new Vector3(1.4f,1.6f,4.2f),new Vector3(0,1.3f,0));Put(Ground(pane.transform.position+pane.transform.forward*2.6f,1));
            Stimulus.Emit(pane.transform.position+pane.transform.forward,me.transform,NoiseKind.Drop,20);foreach(var _ in Wait(1))yield return null;bool whole=pane.Live;
            for(int n=0;n<6 && pane.Live;n++){Stimulus.Emit(pane.transform.position+pane.transform.forward*1.5f+Vector3.up,me.transform,NoiseKind.Mechanism,95);foreach(var _ in Wait(.2f)){Whole();yield return null;}}
            foreach(var _ in Wait(1.5f)){Whole();yield return null;}
            Ok(whole && pane.State==TrapState.Destroyed,"a strained window takes a small sound and bursts at a great one");pane.gameObject.SetActive(false);
        }
        else Ok(false,"nowhere for a strained window");
        Whole();life.Invulnerable=true;CathedralTide.Force=-1;
    }
}
