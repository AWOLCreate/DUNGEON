using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// The Iron Colossus's fight, played in his own hall against the real player.
//   Unity -batchmode -executeMethod ColossusTrial.Run [-only moves,locks,...]     every trial, or only those (ColossusTrials.cs)
//   Unity -batchmode -executeMethod ColossusTrial.Look [-look Rush,Hammer,...] [-frames 12] [-at 1.2,1.3]   pictures, to
//        Logs/Combat/Colossus/<name>.png: a row from beside him, a row through the player's eyes
[InitializeOnLoad]
public static partial class ColossusTrial
{
    const string Key="Dungeon.colossusTrial";
    static int count,errors,lastFrame=-1;
    static readonly Stack<IEnumerator> stack=new();
    static KistaWorld world;static PlayerAttack me;static Health life;static CombatController fight;
    static IronColossus boss;static Transform hall;
    static readonly List<string> said=new();static readonly List<(float at,string what)> log=new();
    static ColossusTrial(){EditorApplication.update+=Tick;}
    public static void Run()=>Open("run");
    public static void Look()=>Open("look");
    static void Open(string what)
    {
        SessionState.SetString(Key,what);SessionState.SetInt("Kista.Seed",7);SessionState.SetInt("Kista.Force",2);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    static string Arg(string name,string other){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"X PASS ":"X FAIL ")+label);}
    static void Note(string what)=>Debug.Log("X note "+what);
    static void Tick()
    {
        var mode=SessionState.GetString(Key,"");
        if(mode=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount==lastFrame)return;
        lastFrame=Time.frameCount;
        if(stack.Count==0)
        {
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("ColossusTrial.load",90)){Debug.Log("X FAIL no world or player");Finish(1);}return;}
            stack.Push(Whole(mode));
        }
        // Nested trials run as one, a frame at a time.
        for(int guard=0;guard<200;guard++)
        {
            var top=stack.Peek();bool more;
            try{more=top.MoveNext();}catch(Exception e){Ok(false,"threw "+e);more=false;stack.Clear();}
            if(!more){if(stack.Count>0)stack.Pop();if(stack.Count==0){Debug.Log($"X results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}continue;}
            if(top.Current is IEnumerator inner){stack.Push(inner);continue;}
            return;
        }
    }
    static void Finish(int code){Time.captureFramerate=0;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.SetInt("Kista.Force",-1);EditorApplication.Exit(code);}
    static IEnumerator Whole(string mode)
    {
        yield return Raise();
        if(mode=="look")yield return Pictures();
        else yield return Trials();
    }
    static IEnumerator Wait(int frames){for(int i=0;i<frames;i++)yield return null;}
    static IEnumerator For(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
    static IEnumerator Until(Func<bool> done,float seconds,string label)
    {
        float until=Time.time+seconds;
        while(!done()){if(Time.time>until){Ok(false,label+" timed out");yield break;}yield return null;}
    }
    // A fresh hall with him asleep in it, and nothing else alive.
    static IEnumerator Raise()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("World/Hollowdeep"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();fight=me.GetComponent<CombatController>();
        Time.captureFramerate=int.Parse(Arg("-fps","30"));
        yield return Wait(4);
        for(int i=0;i<180 && world.plan.boss<0;i++){if(world.plan.day<3 && i%20==1)world.Grow();yield return null;}
        yield return Wait(20);
        hall=world.Rooms[world.plan.boss];boss=world.Colossus;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))if(m!=boss.Brain)Object.DestroyImmediate(m.gameObject);
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;
        boss.Said+=w=>{said.Add(w);log.Add((Time.time,w));};
        Heal();
        yield return null;
    }
    static void Heal(){life.ConfigureState(100000,100000,false);boss.Brain.posture.Clear();}
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    static Vector3 Ground(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,2.5f,NavMesh.AllAreas)?hit.position:at;
    static void Put(Vector3 p)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=Ground(p)+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();
    }
    static void Face(){var to=Flat(boss.transform.position-me.transform.position);if(to.sqrMagnitude>.01f)me.transform.rotation=Quaternion.LookRotation(to);}
    // A place by him: metres to his right and ahead of him.
    static Vector3 At(float right,float ahead)=>boss.transform.TransformPoint(new Vector3(right,0,ahead));
    static Vector3 Local(Vector3 p)=>boss.transform.InverseTransformPoint(p);
    // Awake, in the first or the second half, doing only what he is told.
    static IEnumerator Awake(int phase)
    {
        // There is no way back from the restart.
        if(phase==1 && boss.Breached || boss.Brain.Life.IsDead)yield return Raise();
        if(boss.Now==IronColossus.Phase.Dormant){Put(hall.TransformPoint(0,0,-8));boss.Wake(life);}
        if(boss.Now==IronColossus.Phase.Rising)yield return Until(()=>boss.Now==IronColossus.Phase.Fighting,8,"rising");
        boss.Puppet=true;
        if(phase==2 && boss.Now!=IronColossus.Phase.Uncontained)
        {
            var hp=boss.Brain.Life;hp.ConfigureState(hp.maxHealth,Mathf.RoundToInt(hp.maxHealth*.49f),false);
            yield return Until(()=>boss.Now==IronColossus.Phase.Uncontained,20,"restart");
        }
        yield return Rest();
    }
    // Done with whatever he was at, whole again, in the middle of the floor looking down the hall.
    static IEnumerator Rest(float z=6,float x=0)
    {
        yield return Until(()=>boss.Act==null && boss.Brain.State is not (HuntState.Stagger or HuntState.Flinch) && RoyalHazard.Count==0,20,"rest");
        for(int i=0;i<90 && fight.Phase is CombatPhase.Stagger or CombatPhase.Hit;i++)yield return null;
        if(fight.Guarding)fight.Guard(false);
        boss.transform.SetPositionAndRotation(Ground(hall.TransformPoint(x,0,z)),Quaternion.LookRotation(-hall.forward));
        var hp=boss.Brain.Life;if(boss.Now==IronColossus.Phase.Fighting)hp.ConfigureState(hp.maxHealth,hp.maxHealth,false);
        else if(boss.Now==IronColossus.Phase.Uncontained)hp.ConfigureState(hp.maxHealth,Mathf.RoundToInt(hp.maxHealth*.49f),false);
        if(fight.MenuOpen)typeof(CombatController).GetProperty("MenuOpen").GetSetMethod(true).Invoke(fight,new object[]{false});
        Heal();fight.RestoreStamina(999);said.Clear();log.Clear();yield return null;
    }

    // ---- Pictures ----
    static int LW=480,LH=360,Cols=6;
    static Texture2D page;static int shots;
    static void Grab(Camera cam,int x,int y)
    {
        var rt=RenderTexture.GetTemporary(LW,LH,24,RenderTextureFormat.ARGB32);var keep=cam.targetTexture;var last=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;page.ReadPixels(new Rect(0,0,LW,LH),x*LW,page.height-(y+1)*LH);}
        finally{cam.targetTexture=keep;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);}
    }
    static void Watch()
    {
        var eye=me.playerCamera.transform;var to=boss.Bone("Core")-eye.position;
        me.transform.rotation=Quaternion.LookRotation(Flat(to));
        eye.parent.localRotation=Quaternion.Euler(-Mathf.Asin(to.normalized.y)*Mathf.Rad2Deg*.8f,0,0);
    }
    static void Frame(int k,Vector3 eye,Vector3 look)
    {
        var cam=new GameObject("Observer").AddComponent<Camera>();
        cam.CopyFrom(me.playerCamera);cam.fieldOfView=55;cam.enabled=false;cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
        Grab(cam,k%Cols,k/Cols*2);Object.DestroyImmediate(cam.gameObject);
        Grab(me.playerCamera,k%Cols,k/Cols*2+1);
    }
    static IEnumerator Film(string name,float[] times,Func<(Vector3 eye,Vector3 look)> from,Action each=null)
    {
        page=new Texture2D(LW*Cols,LH*2*Mathf.CeilToInt(times.Length/(float)Cols),TextureFormat.RGB24,false);
        float began=Time.time;int k=0;
        while(k<times.Length)
        {
            each?.Invoke();Watch();
            if(Time.time-began>=times[k]-.002f){var (eye,look)=from();Frame(k++,eye,look);}
            yield return null;
        }
        page.Apply();Directory.CreateDirectory("Logs/Combat/Colossus");
        File.WriteAllBytes("Logs/Combat/Colossus/"+name+".png",page.EncodeToPNG());Object.DestroyImmediate(page);Note("look "+name);
    }
    static float[] Spread(float seconds,int n)=>Enumerable.Range(0,n).Select(i=>seconds*i/(n-1)).ToArray();
    static IEnumerator Pictures()
    {
        life.Invulnerable=true;
        int n=int.Parse(Arg("-frames","12"));
        if(Arg("-wide","")!=""){LW=int.Parse(Arg("-wide",""));LH=LW*3/4;Cols=int.Parse(Arg("-cols","3"));}
        var exact=Arg("-at","");
        float[] Times(float s)=>exact!=""?exact.Split(',').Select(x=>float.Parse(x,System.Globalization.CultureInfo.InvariantCulture)).ToArray():Spread(s,n);
        // Fixed where he stood when the picture began, off his hammer side and a little ahead.
        Func<(Vector3,Vector3)> Beside(float side=9,float ahead=6,float up=2.4f,float mid=2)
        {
            Vector3 eye=At(side,ahead)+Vector3.up*up,look=At(0,mid)+Vector3.up*2.9f;
            var l=hall.InverseTransformPoint(eye);l.x=Mathf.Clamp(l.x,-10.5f,10.5f);eye=hall.TransformPoint(l);
            return ()=>(eye,look);
        }
        foreach(var id in Arg("-look","Dormant,Rise,Idle,Walk,Hammer,Sweep,Rake,Stomp,Fault,Haul,Restart,HotIdle,HotWalk,Rush,Hook,Piston,Crosscut,Vault,Backdraft,LastShift,Fold,Death").Split(','))
        {
            var a=boss.Now==IronColossus.Phase.Dormant && id is "Dormant" or "Rise"?null:ColossusMoves.Live.Action(id);
            switch(id)
            {
                case "Dormant":Put(At(1,7));yield return null;yield return Film(id,Times(4),Beside(7,5));continue;
                case "Rise":Put(At(0,9));boss.Wake(life);yield return Film(id,Times(6.6f),Beside(9,6));continue;
                case "Idle":case "Walk":yield return Awake(1);boss.Puppet=id=="Idle";Put(At(0,id=="Idle"?7:20));if(id=="Walk")boss.Only("none");yield return Film(id,Times(id=="Idle"?3:4.8f),Beside(9,4,2.4f,id=="Walk"?3:1));boss.Only(null);boss.Puppet=true;continue;
                case "HotIdle":case "HotWalk":yield return Awake(2);boss.Puppet=id=="HotIdle";Put(At(0,id=="HotIdle"?7:20));if(id=="HotWalk")boss.Only("none");yield return Film(id,Times(id=="HotIdle"?2:4),Beside(9,4,2.4f,id=="HotWalk"?3:1));boss.Only(null);boss.Puppet=true;continue;
                case "Restart":
                    yield return Awake(1);Put(At(0,8));yield return null;
                    boss.Brain.Life.ConfigureState(2600,1280,false);yield return Until(()=>boss.Now==IronColossus.Phase.Breaching,3,"restart begins");
                    yield return Film(id,Times(8),Beside(9,7,1.8f,0));continue;
                case "Fold":
                    yield return Awake(2);Put(At(0,4));yield return null;boss.Brain.posture.Press(9999,boss.transform.position);boss.Brain.Deflected(.1f,1,boss.transform.position);
                    yield return Film(id,Times(4.8f),Beside(6,5,1.7f,1));continue;
                case "Death":
                    yield return Awake(2);Put(At(0,6));life.Invulnerable=true;boss.Brain.Life.TakeDamage(99999);yield return Film(id,Times(5),Beside(8,6));continue;
            }
            if(a==null){Ok(false,"no move called "+id);continue;}
            yield return Awake(a.phase);yield return Rest(a.phase==2?9:4);
            float d=id switch{"Hammer"=>3.9f,"Sweep"=>5,"Rake"=>4.5f,"Stomp"=>2,"Fault"=>8,"Haul"=>8,"Rush"=>9,"LastShift"=>9,"Piston"=>3.9f,"Crosscut"=>5,"Vault"=>10,"Backdraft"=>2.6f,_=>5};
            float side=id switch{"Rake"=>-1.5f,"Stomp"=>-1.7f,"Hook"=>5,_=>0};
            Put(At(side,id=="Hook"?1:id=="Stomp"?.8f:d));yield return null;yield return null;
            if(a.below>0)boss.Brain.Life.ConfigureState(2600,500,false);
            Ok(boss.Command(id),id+" begins");
            float all=a.beats.Take(id=="Stomp"?1:99).Sum(b=>b.cut>0?b.cut:b.length>0?b.length:ColossusMoves.Live.Clip(b.clip).length+b.hold);
            var eye=Beside(9,id is "Rush" or "Vault" or "LastShift"?9:5,2.6f,id is "Rush" or "Vault" or "LastShift"?7:2);
            yield return Film(id,Times(all),eye);
            foreach(var (at,what) in log)Note($"{id} {at-log[0].at:0.00} {what}");
        }
    }
}
