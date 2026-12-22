using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// What is heard in the Last Sovereign's fight, tried in his own hall against the real player. All of it needs the sound card's
// clock (sp.ps1 -AudioMuted): the music keeps to it, and a sound that is taken back has to be playing first.
//   Unity -batchmode -executeMethod SovereignTrials.Run -only moves    every blow: its loudest moment against the blade, the horns, broken-off blows
//                                                       -only scenes   his rising, awakening, a break, his death: cues, loops, music that hands over
//                                                       -only music    stages, bar lines, dips, leaving the hall, a held game, a lost and a won fight
//                                                       -only mix      a real fight at five stages, written to Logs/Combat/King/mix.txt for
//                                                                      Art/Sound/SovereignMusic/fightmix.py, which measures what can be heard
//                                                       -only film     the whole fight with pictures, for a film of it (Art/Sound/SovereignMusic/film.py)
[InitializeOnLoad]
public static class SovereignTrials
{
    const string Key="Dungeon.sovereignTrials",Folder="Logs/Combat/King/";
    static int count,errors,lastFrame=-1;
    static readonly Stack<IEnumerator> stack=new();
    static KistaWorld world;static PlayerAttack me;static Health life;static CombatController fight;
    static KistaSovereign king;static Transform hall;
    static readonly CultureInfo inv=CultureInfo.InvariantCulture;
    static SovereignTrials(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        SessionState.SetString(Key,"run");SessionState.SetInt("Kista.Seed",212);SessionState.SetInt("Kista.Force",2);
        EditorSceneManager.OpenScene("Assets/Scenes/DungeonScene.unity");EditorApplication.EnterPlaymode();
    }
    static string Arg(string name,string other){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i>=0 && i+1<a.Length?a[i+1]:other;}
    static void Ok(bool pass,string label){count++;if(!pass)errors++;Debug.Log((pass?"III PASS ":"III FAIL ")+label);}
    static void Note(string what)=>Debug.Log("III note "+what);
    static void Tick()
    {
        if(SessionState.GetString(Key,"")=="" || !EditorApplication.isPlaying || EditorApplication.isCompiling || Time.frameCount==lastFrame)return;
        lastFrame=Time.frameCount;
        if(stack.Count==0)
        {
            if(!KistaWorld.Live || !DungeonParty.Local<PlayerAttack>()){if(TrialWait.Overdue("SovereignTrials.load",90)){Debug.Log("III FAIL no world or player");Finish(1);}return;}
            stack.Push(All());
        }
        // Nested trials run as one, a frame at a time.
        for(int guard=0;guard<200;guard++)
        {
            var top=stack.Peek();bool more;
            try{more=top.MoveNext();}catch(Exception e){Ok(false,"threw "+e);more=false;stack.Clear();}
            if(!more){if(stack.Count>0)stack.Pop();if(stack.Count==0){Debug.Log($"III results {count} checks, {errors} failures");Finish(errors>0?1:0);return;}continue;}
            if(top.Current is IEnumerator inner){stack.Push(inner);continue;}
            return;
        }
    }
    static void Finish(int code){Time.captureFramerate=0;Time.timeScale=1;SessionState.SetString(Key,"");SessionState.EraseInt("Kista.Seed");SessionState.SetInt("Kista.Force",-1);EditorApplication.Exit(code);}
    static IEnumerator All()
    {
        StatusTuning.Live.enabled=false;Application.targetFrameRate=60;Directory.CreateDirectory(Folder);
        double clock=AudioSettings.dspTime;yield return new WaitForSecondsRealtime(.6f);yield return Real(.3);
        Ok(AudioSettings.dspTime>clock+.2,"the sound card's clock runs in this trial");
        foreach(var id in Arg("-only","moves,scenes,music").Split(','))
        {
            Note("trial "+id);int had=errors;
            yield return id switch{"moves"=>Moves(),"scenes"=>Scenes(),"music"=>Music(),"mix"=>Mix(),"film"=>Film(),"duel"=>Trial(),"leaps"=>Leaps(),_=>throw new Exception("no trial called "+id)};
            Time.timeScale=1;Note($"trial {id} done, {errors-had} failures");
        }
    }
    // ---- The hall ----
    static IEnumerator Wait(int frames){for(int i=0;i<frames;i++)yield return null;}
    static IEnumerator Real(double seconds){double until=AudioSettings.dspTime+seconds;while(AudioSettings.dspTime<until)yield return null;}
    static IEnumerator Until(Func<bool> done,float seconds,string label)
    {
        float until=Time.unscaledTime+seconds;
        while(!done()){if(Time.unscaledTime>until){Ok(false,label+" timed out");yield break;}yield return null;}
    }
    // A fresh hall with him on his throne, and nothing else alive.
    static IEnumerator Raise()
    {
        var live=KistaWorld.Live;var root=live.transform.parent;var at=live.transform.position;
        Object.DestroyImmediate(live.gameObject);
        world=KistaWorld.Create(root,at,Resources.Load<DestinationDefinition>("Kista/Ruins"));
        me=DungeonParty.Local<PlayerAttack>();life=me.GetComponent<Health>();fight=me.GetComponent<CombatController>();
        yield return Wait(4);
        for(int i=0;i<180 && world.plan.boss<0;i++){if(world.plan.day<3 && i%20==1)world.Grow();yield return null;}
        yield return Wait(20);
        hall=world.Rooms[world.plan.boss];king=world.King;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.DestroyImmediate(m.gameObject);
        foreach(var h in world.GetComponentsInChildren<HuntSpawner>(true))h.enabled=false;
        life.ConfigureState(100000,100000,false);life.Invulnerable=true;yield return null;
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    static Vector3 Ground(Vector3 at)=>NavMesh.SamplePosition(at,out var hit,2.5f,NavMesh.AllAreas)?hit.position:at;
    static void Put(Vector3 p)
    {
        var cc=me.GetComponent<CharacterController>();
        cc.enabled=false;me.transform.position=Ground(p)+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();
    }
    static void Watch()
    {
        var eye=me.playerCamera.transform;var to=king.Core-eye.position;if(Flat(to).sqrMagnitude<.01f)return;
        me.transform.rotation=Quaternion.LookRotation(Flat(to));
        eye.parent.localRotation=Quaternion.Euler(-Mathf.Asin(to.normalized.y)*Mathf.Rad2Deg*.8f,0,0);
    }
    static Vector3 At(float right,float ahead)=>king.transform.TransformPoint(new Vector3(right,0,ahead));
    static void Share(float share){var h=king.Life;h.ConfigureState(h.BaseMaxHealth,Mathf.CeilToInt(h.BaseMaxHealth*share),false);}
    // On his feet, in the first or the second half, doing only what he is told.
    static IEnumerator Awake(int stage)
    {
        if(king.Phase=="Throne"){Put(hall.TransformPoint(0,0,8));yield return Wait(9);king.Challenge();yield return Wait(2);}
        yield return Until(()=>king.Phase is not ("Throne" or "Rise"),12,"rising");
        king.Puppet=true;king.SkipOpening();
        if(stage==2 && king.Stage==1){yield return Still();king.DevAwaken();yield return Wait(2);yield return Until(()=>!king.Awakening,12,"awakening");}
        yield return Still();
    }
    static IEnumerator Still(float z=4)
    {
        king.Puppet=true;
        yield return Until(()=>king.Act==null && king.Phase=="Idle" && RoyalHazard.Count==0,20,"rest ("+king.Phase+")");
        king.posture.Clear();life.ConfigureState(100000,100000,false);life.Invulnerable=true;
        king.transform.SetPositionAndRotation(Ground(hall.TransformPoint(0,0,z)),Quaternion.LookRotation(-hall.forward));yield return Wait(3);
    }

    // ---- What was played ----
    sealed class Note1{public string cue,clip,wall="";public AudioSource source;public AudioClip take;public float at,age,volume,pitch,into,far;public double real;public string phase,beat;}
    static readonly List<Note1> heard=new();static readonly List<Note1> fresh=new();
    static void Heard(string key,Bus bus,AudioSource s)
    {
        fresh.Add(new Note1{cue=key,source=s,take=s.clip,clip=s.clip.name,at=Time.time,real=Time.realtimeSinceStartupAsDouble,age=king?king.Age:0,phase=king?king.Phase:"",beat=king && king.Now!=null?king.Now.clip:"",wall=s.spatialBlend>0?Behind(s.transform.position):""});
        if(key is "Toll" or "Fall" && trace)Note(key+" is played by "+string.Join(" < ",Environment.StackTrace.Split('\n').Skip(5).Take(4).Select(l=>l.Trim())));
    }
    static bool trace=true;
    // What stands between the ear and the sound, by the same rule that muffles it (AudioCuePlayer.Emit).
    static string Behind(Vector3 p)
    {
        var ear=Camera.main.transform.position;var dir=p-ear;if(dir.magnitude<1.6f)return "";
        return string.Join("+",Physics.RaycastAll(ear,dir,dir.magnitude-.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.GetComponentInParent<Health>() && !h.collider.GetComponentInParent<LootItem>() && !h.collider.attachedRigidbody).OrderBy(h=>h.distance).Select(h=>$"{h.collider.name}@{h.distance:0.0}"));
    }
    // A cue is told of as it starts; how far into it he began, and at what pitch, is settled by the end of that frame.
    static void Settle(){foreach(var n in fresh){n.volume=n.source.volume;n.pitch=n.source.pitch;n.into=n.source.clip==n.take?Mathf.Max(0,n.source.time-(Time.time-n.at)*n.source.pitch):0;n.far=Vector3.Distance(n.source.transform.position,me.playerCamera.transform.position);heard.Add(n);}fresh.Clear();}
    static bool Playing(Note1 n)=>n.source.clip==n.take && n.source.isPlaying && n.source.volume>.001f;
    static void Listen(bool on){heard.Clear();fresh.Clear();AudioCuePlayer.Played-=Heard;if(on)AudioCuePlayer.Played+=Heard;}

    // 1. Every action of both halves: the loudest moment of each cut where the blade really is fastest, a horn for each blow no guard
    // stops and none for the others, everything he does named in a table (Logs/Combat/King/heard.txt).
    static IEnumerator Moves()
    {
        var w=new StringBuilder();yield return Raise();
        float worst=0;string where="";int cuts=0,horns=0,all=0,behind=0;var walls=new List<string>();var cape=new List<float>();var idle=new List<float>();
        for(int stage=1;stage<=2;stage++)
        {
            yield return Awake(stage);
            var asked=king.Book.actions.Where(a=>stage==1?a.phase!=2:a.phase==2).Select(a=>a.id).Concat(king.Book.links.Where(l=>stage==1?l.phase!=2:l.phase==2).Select(l=>l.beats[0].clip)).Distinct().Where(n=>Arg("-look","")=="" || Arg("-look","").Split(',').Contains(n)).ToList();
            foreach(var id in asked)
            {
                yield return Still(id is "Coronation" or "Echo"?0:4);
                Put(At(0,id is "Advance" or "Thronebreaker" or "Azure" or "AzureThree" or "AzurePair" or "Descent" or "Fall"?7:id=="Procession"?6:3.2f));Watch();yield return Wait(2);
                Listen(true);king.Command(id);
                var tips=new List<(float t,float v,string clip,float age)>();var beats=new List<(string clip,MonsterStrike blow,float from)>();RoyalBeat last=null;var was=king.Motion.Point("Tip");float low=9;
                float until=Time.time+16;int warned=king.Warnings;
                while((king.Act!=null || RoyalHazard.Count>0) && Time.time<until)
                {
                    yield return null;Settle();Watch();
                    if(Time.deltaTime<=0)continue;
                    var tip=king.Motion.Point("Tip");float v=(tip-was).magnitude/Time.deltaTime;was=tip;
                    if(king.Now!=null && king.Now!=last){last=king.Now;beats.Add((last.clip,king.Attack,Time.time-king.Age));v=0;}
                    if(king.Now!=null)tips.Add((Time.time-Time.deltaTime*.5f,v,king.Now.clip,king.Age));
                    if(king.Cape)cape.Add(king.Cape.Speed);
                    if(!king.Airborne)low=Mathf.Min(low,tip.y-king.transform.position.y);
                    w.AppendLine(string.Format(inv,"F {0} {1} {2:0.000} {3:0.0} {4:0.000} {5:0.00} {6:0.000} {7:0.000} {8:0.0}",id,king.Now?.clip??"-",king.Age,v,tip.y-king.transform.position.y,king.Cape?king.Cape.Speed:0,king.FireHeard,king.DragHeard,king.Music.Dipped));
                }
                yield return null;Settle();
                foreach(var n in heard)w.AppendLine(string.Format(inv,"E {0} {1} {2:0.000} {3} {4} {5:0.000} {6:0.000} {7:0.000} {8:0.00}",id,n.beat==""?"-":n.beat,n.age,n.cue,n.clip,n.volume,n.pitch,n.into,n.far));
                foreach(var b in beats)
                {
                    if(b.blow==null)continue;
                    var clip=king.Book.Clip(b.clip);
                    // The blade's own fastest moment while it can strike, as it really went.
                    var span=tips.Where(t=>t.clip==b.clip && t.t>=b.from+b.blow.startup-.14f && t.t<=b.from+b.blow.startup+b.blow.active+.12f).ToList();
                    var cut=heard.LastOrDefault(n=>n.cue is "KingSwing" or "KingCleave" or "KingThrust" && n.volume>.5f && n.at>=b.from-.02f && n.at<b.from+b.blow.startup+b.blow.active);
                    if(cut!=null && span.Count>0)
                    {
                        float loud=cut.at+(RoyalVoice.Lead(cut.cue)-cut.into)/cut.pitch;float top=span.Max(t=>t.v);
                        // Two swings of one blow may be equally fast: whichever is nearer.
                        float off=span.Where(t=>t.v>top*.86f).Min(t=>Mathf.Abs(t.t-loud));cuts++;if(off>worst){worst=off;where=$"{b.clip} {top:0} m/s";}
                        if(off>.07f)Note($"{b.clip}: loudest {loud-b.from:0.00}, fastest {span.OrderByDescending(t=>t.v).First().t-b.from:0.00} s");
                    }
                    var horn=heard.Where(n=>n.cue.StartsWith("KingWarn") && n.at>=b.from-.02f && n.at<b.from+b.blow.startup).ToList();
                    float ends=horn.Count==1?horn[0].at-b.from+(horn[0].cue=="KingWarnLong"?1.75f:horn[0].cue=="KingWarnMid"?1.3f:.95f)-horn[0].into:0;
                    if(b.blow.blockable)Ok(horn.Count==0,$"{b.clip}: can be guarded, and no horn blows");
                    else{horns++;Ok(horn.Count==1 && ends<=b.blow.startup+.03f && ends>=b.blow.startup-.1f && horn[0].at-b.from<=b.blow.startup-.7f && horn[0].far<1.7f && horn[0].wall=="",$"{b.clip}: the horn blows from {(horn.Count>0?horn[0].at-b.from:-1):0.00} to {ends:0.00}, the blow lands at {b.blow.startup:0.00}, heard from {(horn.Count>0?horn[0].far:0):0.0} m");}
                }
                Ok(heard.All(n=>!n.cue.StartsWith("Sovereign") && n.cue is not ("Sweep" or "Decree" or "Toll" or "Arise" or "Break" or "Funeral" or "Scrape" or "Slash")),$"{id}: nothing of his old sounds is left ({string.Join(" ",heard.Select(n=>n.cue).Distinct())})");
                w.AppendLine(string.Format(inv,"L {0} {1:0.000}",id,low));foreach(var n in heard)if(n.cue.StartsWith("King")){all++;if(n.wall!=""){behind++;walls.Add($"{id} {n.cue} {n.wall}");}}
            }
            Listen(false);
        }
        Ok(cuts>=20 && worst<.08f,$"{cuts} cuts, each loudest where the blade is fastest (at most {worst*1000:0} ms off, {where})");
        Ok(horns>=8,$"{horns} blows that no guard stops, each with its horn");
        Ok(behind<=all*.03f,$"{behind} of {all} of his sounds came from behind something ({string.Join("; ",walls.Take(8))})");
        cape.Sort();if(cape.Count>50)Note($"cape m/s: median {cape[cape.Count/2]:0.0}, 80% {cape[cape.Count*8/10]:0.0}, 95% {cape[cape.Count*95/100]:0.0}, 99% {cape[cape.Count*99/100]:0.0}");
        File.WriteAllText(Folder+"heard.txt",w.ToString());
    }

    // 2. What he does besides attacking.
    static IEnumerator Scenes()
    {
        yield return Raise();Listen(true);
        Ok(king.FireHeard==0 && king.DragHeard==0 && king.Music.Loudness==0 && king.Music.Playing=="","on his throne he makes no sound, and there is no music");
        Put(hall.TransformPoint(0,0,8));yield return Wait(9);king.Challenge();
        float began=Time.time;double clock=AudioSettings.dspTime;bool piece=false;float early=0;
        while(king.Phase is "Throne" or "Rise"){yield return null;Settle();Watch();piece|=king.Music.Playing=="Rise" && king.Music.Loudness>.05f;if(king.Phase=="Rise" && king.Age<3.9f)early=Mathf.Max(early,king.Music.Stage);if(Time.time-began>9)break;}
        double stood=AudioSettings.dspTime;Say("rise",began);
        Ok(Has("KingRise") && Has("KingDraw") && heard.Count(n=>n.cue=="KingStep")==2,"he rises: the breath, the sword out of the stone, two boots");
        yield return Until(()=>king.Music.Stage==1,1,"stage 1");
        Ok(piece && early==0 && king.Music.Stage==1 && Math.Abs(king.Music.Clock-(AudioSettings.dspTime-stood))<.09,$"to a piece of its own, and the first stage comes in as he stands ({(king.Music.Clock-(AudioSettings.dspTime-stood))*1000:0} ms from it)");
        king.Puppet=true;king.SkipOpening();
        // A blow that is stopped before it lands.
        foreach(var id in new[]{"Decree","Thronebreaker"})
        {
            yield return Still();Put(At(0,3));Watch();Listen(true);king.Command(id);
            // Just after the swing has begun to sound, well before it is loudest.
            float until=Time.time+3;while(!heard.Any(n=>n.cue is "KingSwing" or "KingThrust" or "KingCleave" && n.volume>.4f) && Time.time<until){yield return null;Settle();}
            var swing=heard.LastOrDefault(n=>n.cue is "KingSwing" or "KingThrust" or "KingCleave");var horn=heard.LastOrDefault(n=>n.cue.StartsWith("KingWarn"));
            bool was=swing!=null && Playing(swing),blew=horn!=null && Playing(horn);
            king.posture.Add(999,king.Core);typeof(KistaSovereign).GetMethod("Break",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(king,null);
            yield return Wait(12);Settle();
            bool gone=!Playing(swing),quiet=horn==null || !Playing(horn);yield return Real(.4);Settle();
            Ok(was && gone,$"{id} is broken off, and the cut that never came is not heard");
            if(id=="Thronebreaker")Ok(blew && quiet,"nor does its horn blow on");
            Ok(Has("KingBreak"),"but his fall to one knee is ("+string.Join(" ",heard.Select(n=>n.cue))+")");
            yield return Until(()=>king.Phase=="Idle",12,"up again");
        }
        // Struck.
        yield return Still();Put(At(0,2.6f));Listen(true);
        king.Life.Invulnerable=false;king.Life.ReceiveHit(new CombatImpact(me.transform,king.transform.position+Vector3.up*1.4f,"Cut","Player",20,1,0,null,me.transform.forward));yield return Wait(2);Settle();
        Ok(Has("KingHurt"),"a blow that costs him something is heard");
        // The turn.
        yield return Still();Share(.52f);yield return Wait(2);Listen(true);began=Time.time;king.DevAwaken();yield return null;yield return null;
        bool mine=false,other=false;float fire=0,deep=0;
        while(king.Awakening){yield return null;Settle();Watch();if(king.Phase=="Kneel" && king.Age>.3f){mine|=king.Music.Playing=="Awakening";other|=king.Music.Stage>0 || king.Music.Sources.Any(a=>a.loop && Sounds(a));}deep=Mathf.Max(deep,king.Music.Dipped);if(king.Phase=="Awaken" && king.Age<.95f)fire=Mathf.Max(fire,king.FireHeard);if(Time.time-began>9)break;}
        stood=AudioSettings.dspTime;Say("turn",began);
        Ok(Has("KingBell") && Has("KingPlant") && Has("KingKneel") && Has("KingCrawl") && Has("KingIgnite") && Has("KingDraw"),"the turn: the bell, the sword in the stone, the knee, the light in the cracks, the fire, the sword out");
        yield return Until(()=>king.Music.Stage==3,1,"stage 3");
        Ok(mine && !other && deep<.01f && Math.Abs(king.Music.Clock-(AudioSettings.dspTime-stood))<.09,$"only its own piece plays through it, and the third stage comes in as he stands ({mine} {!other} {deep:0.0} dB, {(king.Music.Clock-(AudioSettings.dspTime-stood))*1000:0} ms from it)");
        king.Puppet=true;yield return Real(1.5);
        Ok(fire==0 && king.FireHeard>.05f && king.FireHeard<.2f,$"his blade burns from then on, low while it is still ({king.FireHeard:0.00})");
        yield return Still();Put(At(0,8));Watch();king.Command("Advance");float drag=0,hot=0;while(king.Act!=null){yield return null;drag=Mathf.Max(drag,king.DragHeard);hot=Mathf.Max(hot,king.FireHeard);}
        yield return Real(1);
        Ok(drag>.3f && king.DragHeard==0 && hot>.3f,$"the point is heard along the floor as he comes ({drag:0.00}), and the fire as the blade flies ({hot:0.00})");
        // His end.
        yield return Still();Share(.02f);UnityEditorInternal.ProfilerDriver.ClearAllFrames();UnityEditorInternal.ProfilerDriver.enabled=true;UnityEngine.Profiling.Profiler.enabled=true;yield return Wait(5);
        Listen(true);began=Time.time;king.Life.Invulnerable=false;king.Life.ReceiveHit(new CombatImpact(me.transform,king.transform.position+Vector3.up*1.4f,"Cut","Player",9999,1,0,null,me.transform.forward));
        float longest=0,apart=0;for(int i=0;i<70;i++){yield return null;Settle();longest=Mathf.Max(longest,Time.unscaledDeltaTime);var d=heard.FirstOrDefault(n=>n.cue=="KingDeath");if(d!=null && i>3)apart=Mathf.Max(apart,Mathf.Abs(d.source.time-king.Age));}
        UnityEngine.Profiling.Profiler.enabled=false;UnityEditorInternal.ProfilerDriver.enabled=false;Spent("his death",120);Say("death",began);
        Ok(apart<.14f,$"the sound of his end stays with him (at most {apart*1000:0} ms apart, the longest frame {longest*1000:0} ms)");
        Ok(king.Life.IsDead && Has("KingDeath") && king.Music.Playing=="Death" && king.Music.Sources.Count(Sounds)==1,$"dead: one sound for all of it, and his last piece ({king.Music.Playing}, {king.Music.Loudness:0.00})");
        yield return Real(3);Ok(king.FireHeard==0,"the fire goes out with him");
        yield return Real(16.5);Ok(king.Music.Loudness==0 && king.Music.Playing=="" && !king.Music.Sources.Any(a=>a.isPlaying),"and then there is no music at all");
        Listen(false);
    }
    // One that is only waiting for its moment says that it is playing, too.
    static bool Sounds(AudioSource a)=>a.isPlaying && a.timeSamples>0 && a.volume>0;
    // What a long frame was spent on, by the editor's own profiler.
    static void Spent(string what,float over)
    {
        for(int i=UnityEditorInternal.ProfilerDriver.lastFrameIndex;i>=UnityEditorInternal.ProfilerDriver.firstFrameIndex && i>=0;i--)
            using(var v=UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(i,0,UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime,false))
                if(v.valid && v.frameTimeMs>over){Note($"{what}: a frame of {v.frameTimeMs:0} ms");Walk(v,v.GetRootItemID(),1,over*.12f);}
    }
    static void Walk(UnityEditor.Profiling.HierarchyFrameDataView v,int id,int deep,float least)
    {
        var kids=new List<int>();v.GetItemChildren(id,kids);
        foreach(int k in kids)
        {
            float ms=v.GetItemColumnDataAsSingle(k,UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime);if(ms<least)continue;
            Note(new string(' ',deep*2)+$"{v.GetItemName(k)} {ms:0} ms, itself {v.GetItemColumnDataAsSingle(k,UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime):0}");if(deep<16)Walk(v,k,deep+1,least);
        }
    }
    static bool Has(string cue)=>heard.Any(n=>n.cue==cue);
    static void Say(string what,float from)=>Note(what+": "+string.Join(", ",heard.Select(n=>$"{n.cue} {n.at-from:0.00}{(n.into>.01f?$" from {n.into:0.00}":"")} ({n.volume:0.00} at {n.far:0} m{(n.wall==""?"":" behind "+n.wall)})")));

    // 3. The music, on the sound card's clock.
    static IEnumerator Stage(int n,double most)
    {
        var m=king.Music;double until=AudioSettings.dspTime+most;while(m.Stage!=n && AudioSettings.dspTime<until)yield return null;
        yield return Real(.5);
        var s=m.Sources.FirstOrDefault(a=>a.isPlaying && a.loop && a.volume>0);
        Ok(m.Stage==n && s && s.clip.name.StartsWith("Stage"+n) && m.Sources.Count(a=>a.isPlaying && a.loop)==1,$"stage {n} plays, alone ({m.Playing}, {m.Loudness:0.00})");
    }
    static IEnumerator Music()
    {
        yield return Raise();var tune=king.Music;
        Ok(tune && tune.Whole && king.GetComponentsInChildren<AudioSource>().Count(a=>a.name.StartsWith("Sound of") && a.clip && a.clip.frequency==48000)==2,"two running sounds and ten pieces of music are there");
        int Of(float h,bool second)=>SovereignMusic.StageOf(h,.5f,second);
        Ok(Of(1,false)==1 && Of(.76f,false)==1 && Of(.74f,false)==2 && Of(.51f,false)==2 && Of(.5f,true)==3 && Of(.36f,true)==3 && Of(.34f,true)==4 && Of(.19f,true)==4 && Of(.17f,true)==5,"his life picks the stage");
        // The game held in the middle of his rising: the piece waits, and the stage still comes in with him.
        Put(hall.TransformPoint(0,0,8));yield return Wait(9);king.Challenge();yield return Until(()=>king.Phase=="Rise" && king.Age>1.5f,5,"rising");
        Time.timeScale=0;yield return Real(.2);bool silent=!tune.Sources.Any(a=>a.isPlaying) && tune.Playing=="Rise";yield return Real(1);silent&=!tune.Sources.Any(a=>a.isPlaying) && tune.Stage==0;Time.timeScale=1;
        yield return Until(()=>king.Phase!="Rise",6,"up");double stood=AudioSettings.dspTime;king.Puppet=true;king.SkipOpening();yield return Until(()=>tune.Stage==1,1,"stage 1");
        Ok(silent && Math.Abs(tune.Clock-(AudioSettings.dspTime-stood))<.12,$"with the game held his piece waits, and then ends with him ({(tune.Clock-(AudioSettings.dspTime-stood))*1000:0} ms from it)");
        yield return Stage(1,1);
        float full=tune.level*AudioCuePlayer.MusicLevel;Ok(Mathf.Abs(tune.Loudness-full*tune.stageLevel[0])<.01f,$"at its own loudness ({tune.Loudness:0.000})");
        // The first change on a bar line.
        king.Life.Invulnerable=true;Share(.7f);yield return Wait(2);Ok(tune.Waiting==2 && tune.Stage==1,"at 70% the second stage waits for the bar");
        bool struck=false;while(tune.Stage==1){struck|=tune.Sources[2].isPlaying && tune.Sources[2].volume>.1f;yield return null;}
        yield return Stage(2,1);Ok(struck && tune.OffBar<.0005,$"it came in on a bar line, under a stroke of iron ({tune.OffBar*1000:0.000} ms off)");
        var loop=tune.Sources.First(a=>a.isPlaying && a.loop);double slip=tune.Clock-loop.timeSamples/(double)loop.clip.frequency;Ok(Math.Abs(slip)<.06,$"and the loop is where the count is ({slip*1000:0} ms)");
        Share(.95f);yield return Real(.8);Ok(tune.Waiting==0 && tune.Stage==2,"it never goes back");
        // What it steps back for.
        yield return Still();Put(At(0,3));Watch();king.Command("Thronebreaker");float most=0,low=1,warned=0,fired=0;while(king.Act!=null){yield return null;most=Mathf.Max(most,tune.Dipped);warned=Mathf.Max(warned,tune.Warned);low=Mathf.Min(low,tune.Loudness);}
        Ok(most>.95f*tune.warning.depth && low<full*tune.stageLevel[1]*.4f,$"the music steps back for his horn ({most:0.0} dB, down to {low:0.000})");
        yield return Real(1);Ok(tune.Dipped<.01f,"and comes back");
        king.Command("Decree");most=0;while(king.Act!=null){yield return null;most=Mathf.Max(most,tune.Dipped);}Ok(most<.01f,"a light cut leaves it alone");
        // Outside, and back.
        yield return Away(full*tune.stageLevel[1],2);
        // A change is waiting as he kneels: it never comes.
        yield return Raise();yield return Awake(1);tune=king.Music;king.Life.Invulnerable=true;yield return Until(()=>tune.Stage==1,2,"stage 1");Share(.6f);yield return Wait(2);bool waited=tune.Waiting==2;
        king.DevAwaken();yield return Wait(3);yield return Real(.3);Ok(waited && tune.Stage==0 && tune.Waiting==3 && tune.Playing=="Awakening" && !tune.Sources[2].isPlaying && tune.Sources.Count(Sounds)==1,$"the turn cancels a change that was waiting; only its own piece plays ({tune.Playing}, waiting {tune.Waiting})");
        yield return Until(()=>!king.Awakening,9,"awakening");king.Puppet=true;Share(.45f);yield return Stage(3,1);
        king.Life.Invulnerable=true;Share(.3f);yield return Stage(4,4);Ok(tune.OffBar<.0005,$"on a bar line ({tune.OffBar*1000:0.000} ms off)");
        Share(.1f);yield return Stage(5,4);Ok(tune.OffBar<.0005,$"on a bar line ({tune.OffBar*1000:0.000} ms off)");
        // The blue fire draws in with the music while he warns.
        yield return Still();Put(At(0,4));Watch();king.Command("Shatter");fired=0;while(king.Act!=null){yield return null;if(tune.Warned>.99f)fired=king.FireHeard;}Ok(fired<.5f*king.fireLevel.y+.02f,$"his fire draws in while the horn blows ({fired:0.00})");
        float slider=AudioCuePlayer.MusicLevel;yield return Real(1.2);AudioCuePlayer.MusicLevel=.5f;yield return Wait(2);float half=tune.Loudness*Mathf.Pow(10,tune.Dipped/20);AudioCuePlayer.MusicLevel=slider;Ok(Mathf.Abs(half-.5f*tune.level*tune.stageLevel[4])<.02f,$"the music slider is followed ({half:0.00})");
        // Nobody left: he sits again, and it stops.
        yield return Still();Put(king.Doorway(0,7));yield return Wait(2);king.ResetEncounter();yield return Real(1.6);Ok(king.Phase=="Throne" && tune.Loudness==0 && tune.Stage==0,$"he sits again, and it is silent ({king.Phase}, {tune.Loudness:0.00}, {tune.Playing})");
        yield return Awake(1);yield return Until(()=>tune.Stage==1,2,"stage 1");Ok(tune.Stage==1,"and he rises to the first stage once more");
        // A great loss of life goes straight to where he is.
        yield return Awake(2);king.Life.Invulnerable=true;Share(.45f);yield return Stage(3,2);int changes=tune.Changes;Share(.1f);yield return Stage(5,4);Ok(tune.Changes==changes+1,"a great loss of life goes straight to the last stage");
        // The player falls: no music under the end of the expedition.
        life.Invulnerable=false;life.ConfigureState(100000,0,false);yield return Real(1.5);Ok(life.IsDead && tune.Loudness==0,$"the player is dead: no music ({tune.Loudness:0.00})");
    }
    static IEnumerator Away(float full,int stage)
    {
        var tune=king.Music;var bag=me.GetComponent<Inventory>();
        bag.items.Add(Resources.Load<ItemDefinition>("Loadout/PassageStone").Create());var from=me.transform.position;
        Put(king.Doorway(0,7));yield return Real(1.6);
        Ok(!king.Inside(me.transform.position,-2) && tune.Loudness==0 && tune.Stage>=stage,$"outside there is no music, and it runs on ({tune.Loudness:0.00}, stage {tune.Stage})");
        Put(from);yield return Real(1.2);Ok(tune.Stage==stage && tune.Loudness*Mathf.Pow(10,tune.Dipped/20)>.95f*full,$"back inside, the stage he is in ({tune.Playing}, {tune.Loudness:0.00})");
    }

    // ---- A fight written down ----
    // Everything that is heard in it, so that it can be put together again and measured (Art/Sound/SovereignMusic/fightmix.py): each
    // cue as it was played, where every voice is and how loud, the running parts, and what he was doing.
    static float R(float a,float b)=>UnityEngine.Random.Range(a,b);
    static StringBuilder log;static double t0;static int serial;static readonly List<(int id,Note1 n)> live=new();static AudioSource[] running;
    static double Clock=>Time.realtimeSinceStartupAsDouble-t0;
    static void Begin(int stage)
    {
        t0=Time.realtimeSinceStartupAsDouble;log.AppendLine("S "+stage);Listen(true);live.Clear();
        running=king.GetComponentsInChildren<AudioSource>().Where(a=>a.name.StartsWith("Sound of")).Concat(king.Music.Sources).ToArray();
    }
    static void Write()
    {
        double t=Clock;int before=heard.Count;Settle();var ear=me.playerCamera.transform;
        for(int i=before;i<heard.Count;i++){var n=heard[i];live.Add((serial,n));log.AppendLine(string.Format(inv,"E {0} {1:0.0000} {2} {3} {4:0.0000} {5:0.000} {6} {7}",serial++,n.real-t0,n.cue,n.clip,n.pitch,n.into,n.source.spatialBlend>0?1:0,n.phase==""?"-":n.phase));}
        log.Append(string.Format(inv,"F {0:0.0000}",t));
        foreach(var s in running)log.Append(s?string.Format(inv," {0}|{1:0.0000}|{2}|{3:0.00}|{4:0.000}",s.clip?s.clip.name:"-",s.isPlaying?s.volume:0,s.clip?s.timeSamples:0,s.spatialBlend>0?Vector3.Distance(s.transform.position,ear.position):0,s.pitch):" -|0|0|0|1");
        log.AppendLine();log.Append(string.Format(inv,"V {0:0.0000}",t));
        for(int i=live.Count-1;i>=0;i--)
        {
            var (id,n)=live[i];if(!Playing(n)){live.RemoveAt(i);continue;}
            var d=ear.InverseTransformPoint(n.source.transform.position);log.Append(string.Format(inv," {0}|{1:0.0000}|{2:0.00}|{3:0.00}",id,n.source.volume,d.magnitude,n.source.spatialBlend>0?d.x/Mathf.Max(.3f,d.magnitude):0));
        }
        log.AppendLine();
        if(king)log.AppendLine(string.Format(inv,"K {0:0.0000} {1} {2} {3:0.00} {4:0.000} {5:0.0} {6:0.00} {7} {8:0.0}",t,king.Phase,king.Now?.clip??"-",king.Age,king.Motion.Point("Tip").y-king.transform.position.y,king.Quick,king.Cape?king.Cape.Speed:0,king.Music.Stage,king.Music.Dipped));
    }
    static void Peaks()
    {
        foreach(var c in Resources.LoadAll<AudioClip>("Resonance").Where(c=>c.name.StartsWith("KingWarn"))){var d=new float[c.samples*c.channels];c.GetData(d,0);log.AppendLine(string.Format(inv,"P {0} {1:0.0000}",c.name,d.Max(Mathf.Abs)));}
    }

    // Someone who can fight him: guards, turns the blade aside, steps out of what cannot be stopped, and strikes when he is open.
    static RoyalBeat met;static int answer;static bool done;static float side=1,turnAt;static bool finishing;
    static void Duel()
    {
        // A menu that opened itself while the hall was being built would hold the player still.
        if(fight.MenuOpen)typeof(CombatController).GetProperty("MenuOpen").GetSetMethod(true).Invoke(fight,new object[]{false});
        var a=king.Attack;var to=Flat(king.transform.position-me.transform.position);float far=to.magnitude;var way=to/Mathf.Max(.01f,far);
        if(king.Now!=met)
        {
            met=king.Now;done=false;
            if(met!=null)answer=a==null || a.damage<=0?0:!a.blockable?3:R(0,1)<.45f?1:R(0,1)<.6f?2:3;
        }
        if(Time.time>turnAt){turnAt=Time.time+R(1.5f,4);side=R(0,1)<.5f?-1:1;}
        bool threat=a!=null && a.damage>0 && king.Age<a.startup+a.active+.08f;float left=a!=null?a.startup-king.Age:9;
        if(threat && !done && (answer==1 && left<.3f || answer==2 && left<.05f)){done=Try(0,fight.Guard(true));}
        else if(threat && !done && answer==3 && left<.08f && far<7){if(fight.Guarding)fight.Guard(false);done=Try(1,fight.Dodge(new Vector2(side,R(0,1)<.35f?-1:.2f)));}
        if(fight.Guarding && !threat)fight.Guard(false);
        // Into his guard once, to hear what it answers.
        if(king.Now?.clip=="Reprisal" && king.Age>.8f && king.Age<1.3f && far<3.4f)Try(2,fight.Request(false));
        bool open=king.Opening || king.Phase is "Break" or "Recoil";
        if(finishing && king.Open && far<2.7f && king.Age>1.2f && fight.Victim==null)Try(4,fight.Execute());
        else if(!finishing && open && !threat && far<3.3f && !fight.Guarding){bool heavy=fight.Attack==null && R(0,1)<.25f;Try(heavy?3:2,fight.Request(heavy));}
        if(fight.Victim!=null)return;
        float want=open || finishing?2.2f:threat && far<6?3.2f:3.6f;
        var step=way*Mathf.Clamp((far-want)*1.5f,-1,1)+Vector3.Cross(Vector3.up,way)*(open?0:side*.45f);var mid=Flat(hall.TransformPoint(0,0,-3)-me.transform.position);if(centre)step=mid.normalized*Mathf.Min(1,mid.magnitude);else if(mid.magnitude>5)step+=mid.normalized*.6f;step=Vector3.ClampMagnitude(step,1);
        // Not over the edge of the hall, nor up the steps of the throne.
        var l=hall.InverseTransformPoint(me.transform.position+step);if(Mathf.Abs(l.x)>10.5f || l.z<-25 || l.z>17)step=Flat(hall.position-me.transform.position).normalized*.6f;
        if(fight.Phase!=CombatPhase.Dodge)me.GetComponent<CharacterController>().Move((step*(far>6?5.2f:3.4f)+Vector3.down*3)*Time.deltaTime);
        fight.RestoreStamina(30*Time.deltaTime);
    }
    static bool centre;
    static readonly System.Reflection.MethodInfo landable=typeof(KistaSovereign).GetMethod("Landable",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    static bool Lands(string id){var beat=king.Book.Action(id).beats[0];return beat.motion!=RoyalMotion.Leap || (bool)landable.Invoke(king,new object[]{beat,null,null});}
    // Where in the hall he can come down on someone, from eight sides: 0 to 9 on a map of the floor, and what is in the way elsewhere.
    static IEnumerator Leaps()
    {
        yield return Raise();yield return Awake(1);king.enabled=false;life.Invulnerable=true;yield return null;
        var beat=king.Book.Action("Descent").beats[0];var plant=king.Book.Clip(beat.clip).plant;var why=new Dictionary<string,int>();int all=0,good=0;var map=new StringBuilder("he can come down:\n");
        void Says(string s){why.TryGetValue(s,out int c);why[s]=c+1;}
        bool Floor(Vector3 p,float r,out NavMeshHit g)=>NavMesh.SamplePosition(p,out g,r,NavMesh.AllAreas);
        for(float z=20;z>=-26;z-=2)
        {
            map.Append($"{z,4:0} ");
            for(float x=-12;x<=12;x+=1.5f)
            {
                int n=0,ok=0;var p=hall.TransformPoint(x,0,z);
                if(Floor(p,3,out var g) && Flat(g.position-p).magnitude<.6f)for(int i=0;i<8;i++)
                {
                    var k=g.position+Quaternion.Euler(0,i*45,0)*Vector3.forward*3.4f;if(!Floor(k,.6f,out var h) || Mathf.Abs(h.position.y-g.position.y)>1.5f)continue;
                    Put(g.position);king.transform.SetPositionAndRotation(h.position,Quaternion.LookRotation(Flat(g.position-h.position)));Physics.SyncTransforms();n++;all++;
                    if(Lands("Descent")){ok++;good++;continue;}
                    var way=Flat(g.position-h.position).normalized;var feet=g.position-way*plant.z-Vector3.Cross(Vector3.up,way)*plant.x;
                    if(!Floor(me.transform.position,1.5f,out _)){Says("the player stands off the map");continue;}
                    if(!Floor(feet,.7f,out var f) || Mathf.Abs(f.position.y-g.position.y)>.3f){Says("no level place for his feet");continue;}
                    bool ring=true;for(int j=0;j<6;j++)if(!Floor(g.position+Quaternion.Euler(0,j*60,0)*Vector3.forward*1.3f,.5f,out var r) || Mathf.Abs(r.position.y-g.position.y)>.35f)ring=false;
                    if(!ring){Says("the floor round the mark is not level");continue;}
                    string what="the way there";
                    for(int j=1;j<8;j++){float u=j/8f;var at=Vector3.Lerp(h.position,f.position,u)+Vector3.up*(king.Book.leapHeight*(u<.42f?1-Mathf.Pow(1-u/.42f,2.2f):u<.66f?1:1-Mathf.Pow((u-.66f)/.34f,1.7f))+2.6f);
                        foreach(var c in Physics.OverlapSphere(at,.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(!c.GetComponentInParent<Health>() && !c.GetComponentInParent<CharacterController>())what="in the way: "+c.name;}
                    Says(what);
                }
                map.Append(n==0?" .":" "+Mathf.RoundToInt(9f*ok/n));
            }
            map.Append("\n");
        }
        king.enabled=true;foreach(var line in map.ToString().Split('\n'))Note(line);foreach(var w in why.OrderByDescending(w=>w.Value))Note($"{w.Value} of {all}: {w.Key}");
        Ok(good>.4f*all,$"he can leap from {100f*good/Mathf.Max(1,all):0} of a hundred places");
    }
    static readonly int[] tried=new int[5],took=new int[5];
    static bool Try(int what,bool done){tried[what]++;if(done)took[what]++;return done;}
    static void Tally()=>Note("the player: "+string.Join(", ",new[]{"guards","dodges","light cuts","heavy cuts","finishers"}.Select((n,i)=>$"{n} {took[i]} of {tried[i]}")));
    static IEnumerator Trial()
    {
        log=new StringBuilder();yield return Raise();yield return Arm("ArmoryIronLongsword");yield return Awake(1);Put(At(0,5));Watch();yield return Real(.5);
        life.Invulnerable=false;king.Puppet=false;king.Flow=true;finishing=false;float until=Time.time+14;int hp=life.CurrentHealth;string state="";
        while(Time.time<until){Share(.9f);Duel();Look(20);string s=$"{fight.Phase} {fight.Attack?.clip} menu {fight.MenuOpen} on {me.enabled} {fight.isActiveAndEnabled} free {fight.CanInteract} stamina {fight.Stamina:0}";if(s.Split(' ')[0]!=state){state=s.Split(' ')[0];Note($"{king.Phase} {king.Age:0.00}: {s}, lost {hp-life.CurrentHealth}");}yield return null;}
        Tally();
    }
    static float yaw,tilt;
    static void Look(float quick=9)
    {
        var eye=me.playerCamera.transform;var to=king.Core+Vector3.up*(king.Airborne?0:.25f)-eye.position;float k=1-Mathf.Exp(-Time.deltaTime*quick);
        yaw=Mathf.LerpAngle(yaw,Quaternion.LookRotation(Flat(to)).eulerAngles.y,k);tilt=Mathf.Lerp(tilt,-Mathf.Asin(Mathf.Clamp(to.normalized.y,-1,1))*Mathf.Rad2Deg*.8f,k);
        me.transform.rotation=Quaternion.Euler(0,yaw,0);eye.parent.localRotation=Quaternion.Euler(tilt,0,0);
    }
    static IEnumerator Arm(string id)
    {
        var bag=me.GetComponent<Inventory>();var def=Resources.Load<ItemDefinition>("Armory/"+id);
        for(int i=0;i<200 && !fight.CanChangeGear;i++)yield return null;
        bag.AddItem(def.Create());bag.Equip(bag.items.FindLastIndex(x=>x.definition==def),GearSlot.MainHand);
        for(int i=0;i<90 && fight.Weapon!=def;i++)yield return null;
        Note($"in hand: {(fight.Weapon?fight.Weapon.name:"nothing")}; {fight.Phase}, menu {fight.MenuOpen}, on {me.enabled} {fight.isActiveAndEnabled}, free {fight.CanInteract}, stamina {fight.Stamina:0}");
    }

    // 4. A real fight at each stage, for the measurements.
    static IEnumerator Mix()
    {
        log=new StringBuilder();serial=0;yield return Raise();yield return Arm("ArmoryIronLongsword");Peaks();
        foreach(int want in Arg("-stages","1,2,3,4,5").Split(',').Select(int.Parse))
        {
            yield return Awake(want>2?2:1);float share=want switch{1=>.95f,2=>.6f,3=>.45f,4=>.28f,_=>.1f};Share(share);Put(At(0,5));Watch();
            yield return Until(()=>king.Music.Stage==want,8,"stage "+want);yield return Real(.6);
            life.Invulnerable=false;king.Puppet=false;king.Flow=true;finishing=false;Begin(want);
            while(Clock<double.Parse(Arg("-mix","24"),inv)){Share(share);Duel();Look(20);Write();yield return null;}
            Listen(false);king.Puppet=true;fight.Guard(false);
            yield return Until(()=>king.Act==null,12,"done");
        }
        File.WriteAllText(Folder+"mix.txt",log.ToString());Ok(log.Length>1000,"the fight is written down");
    }

    // 5. The same, from his throne to his end, with a picture of it every thirtieth of a second (-shots folder), for a film.
    static RenderTexture screen;static readonly List<double> shots=new();static int saving;static string album;static double nextShot;
    // Seen from behind the player's shoulder, and without the player's own arms, so that he is in the picture whole. What is heard is
    // heard from where the player stands.
    static Vector3 stand,aim,standing,aiming;static double seen=-1;static readonly System.Collections.Concurrent.ConcurrentBag<byte[]> plates=new();
    static void Shoot()
    {
        double t=Clock;
        var cam=me.playerCamera;var eye=cam.transform;var core=king.Core;var way=Flat(core-eye.position);float far=way.magnitude;way/=Mathf.Max(.1f,far);
        // Further back when they are close, and never through the wall of the hall.
        float back=Mathf.Lerp(3.4f,1.6f,Mathf.InverseLerp(2,8,far));var to=eye.position-way*back+Vector3.Cross(Vector3.up,way)*.75f+Vector3.up*.25f;
        if(Physics.Linecast(eye.position,to,out var wall,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !wall.collider.GetComponentInParent<Health>())to=wall.point+wall.normal*.3f;
        var at=Vector3.Lerp(core,king.transform.position+Vector3.up*1.2f,.35f);
        if(seen<0 || t-seen>1 || t<seen){stand=to;aim=at;standing=aiming=Vector3.zero;}
        else{float dt=(float)(t-seen);if(dt>0){stand=Vector3.SmoothDamp(stand,to,ref standing,.32f,99,dt);aim=Vector3.SmoothDamp(aim,at,ref aiming,.14f,99,dt);}}
        seen=t;
        if(t<nextShot || saving>40)return;nextShot=Math.Max(nextShot+1/30.0,t-.02);
        var keep=cam.targetTexture;var place=(eye.position,eye.rotation);float angle=cam.fieldOfView;var shown=me.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && !r.forceRenderingOff).ToArray();
        foreach(var r in shown)r.forceRenderingOff=true;
        // The view of one's own arms puts itself back for every picture from this camera, so it rests while this one is taken.
        var arms=cam.GetComponentInChildren<FirstPersonViewModel>();if(arms)arms.enabled=false;
        eye.SetPositionAndRotation(stand,Quaternion.LookRotation(aim-stand));cam.fieldOfView=58;cam.targetTexture=screen;cam.Render();
        cam.targetTexture=keep;cam.fieldOfView=angle;eye.SetPositionAndRotation(place.Item1,place.Item2);foreach(var r in shown)r.forceRenderingOff=false;if(arms)arms.enabled=true;
        string file=$"{album}/f{shots.Count:00000}.jpg";shots.Add(t);System.Threading.Interlocked.Increment(ref saving);
        UnityEngine.Rendering.AsyncGPUReadback.Request(screen,0,TextureFormat.RGBA32,r=>
        {
            if(r.hasError){System.Threading.Interlocked.Decrement(ref saving);return;}
            int w=screen.width,h=screen.height;if(!plates.TryTake(out var data) || data.Length!=w*h*4)data=new byte[w*h*4];
            r.GetData<byte>().CopyTo(data);
            System.Threading.Tasks.Task.Run(()=>{try{File.WriteAllBytes(file,ImageConversion.EncodeArrayToJPG(data,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_SRGB,(uint)w,(uint)h,0,93));}finally{plates.Add(data);System.Threading.Interlocked.Decrement(ref saving);}});
        });
    }
    static void Roll(bool duel){if(duel)Duel();Look();Write();Shoot();}
    // He does what the list says, and whatever grows out of it. A stage lasts as long as its list, and at least until its music is there.
    static IEnumerator Round(float share,int stage,params string[] list)
    {
        Share(share);var todo=new Queue<string>(list);float last=Time.time,begun=0;double from=Clock;string asked="";int again=0;
        while(Clock<from+45)
        {
            if(king.Life.IsDead || stage==5 && king.Phase=="Break")yield break;
            Share(share);
            bool idle=king.Phase=="Idle" && king.Act==null;
            if(!idle)last=Time.time;
            else if(Time.time-last>.45f)
            {
                if(asked!="" && Time.time-begun<1.6f && again++<3){Note(asked+" was called off, asked again");king.Command(asked);begun=last=Time.time;continue;}
                if(todo.Count==0 && king.Music.Stage==stage)yield break;
                if(todo.Count>0 && Clock<from+38 && !Lands(todo.Peek())){centre=true;Roll(true);yield return null;continue;}
                if(todo.Count>0){string id=todo.Dequeue();asked=id;again=0;begun=Time.time;king.Command(id);if(king.Act==null)Note(id+" was refused");last=Time.time;}
            }
            // While he gathers himself to leap, they back away over the open floor.
            centre=king.Now!=null && king.Now.motion==RoyalMotion.Leap && king.Age<1;
            Roll(true);yield return null;
        }
        Note("the stage took too long: "+string.Join(",",todo));
    }
    // Broken, and finished by the player's own hand.
    static IEnumerator Finish(float share,Func<bool> end)
    {
        centre=false;for(double until=Clock+6;Clock<until && king.Phase!="Idle" && !king.Open;){Roll(true);yield return null;}
        Share(share);finishing=true;
        for(double until=Clock+8;Clock<until && !king.Open && !king.Life.IsDead;)
        {
            king.posture.Clear();king.posture.Add(king.posture.maximum-1,king.transform.position+Vector3.up*2);
            king.Life.ReceiveHit(new CombatImpact(me.transform,king.transform.position+Vector3.up*1.4f,"Cut","Player",2,1,0,null,me.transform.forward));
            for(double next=Clock+.4;Clock<next && !king.Open;){Roll(true);yield return null;}
        }
        Note($"broken: {king.Phase}, open {king.Open}");double from=Clock;bool struck=false;
        for(double until=Clock+9;Clock<until && !end();){if(!struck && fight.Victim!=null){struck=true;Note($"the finishing strike begins after {Clock-from:0.0} s");}Roll(true);yield return null;}
        Ok(struck,"he is finished by the player's own hand");finishing=false;
    }
    static IEnumerator Film()
    {
        seen=-1;album=Path.GetFullPath(Arg("-shots","Logs/Combat/King/Film"));Directory.CreateDirectory(album);foreach(var old in Directory.GetFiles(album,"f*.jpg"))File.Delete(old);
        var size=Arg("-size","1280,720").Split(',').Select(int.Parse).ToArray();screen=new RenderTexture(size[0],size[1],24,RenderTextureFormat.ARGB32);
        log=new StringBuilder();serial=0;yield return Raise();yield return Arm("ArmoryIronLongsword");Peaks();
        yield return Real(3);life.Invulnerable=false;
        // He sees someone come in, and gets up. The first pictures are slow to make, and are thrown away; and the computer may be
        // busy with other things, so the fight waits for an even second or two.
        var door=me.transform.position;yaw=Quaternion.LookRotation(hall.forward).eulerAngles.y;tilt=-6;t0=Time.realtimeSinceStartupAsDouble;king.enabled=false;Put(hall.TransformPoint(0,0,11));
        for(int i=0;i<30;i++){nextShot=0;Look();Shoot();yield return null;}
        Put(door);yield return null;king.enabled=true;
        var process=System.Diagnostics.Process.GetCurrentProcess();var usual=process.PriorityClass;process.PriorityClass=System.Diagnostics.ProcessPriorityClass.AboveNormal;
        double even=0,waiting=Clock;while(even<2 && Clock-waiting<60){double was=Clock;Look();yield return null;even=Clock-was<.03?even+Clock-was:0;}
        Note($"waited {Clock-waiting:0.0} s for an even run");for(int i=0;i<600 && saving>0;i++)yield return null;
        shots.Clear();nextShot=0;seen=-1;Put(hall.TransformPoint(0,0,11));yaw=Quaternion.LookRotation(hall.forward).eulerAngles.y;tilt=-6;Ok(king.Phase=="Throne","he still sits when the film begins");Begin(0);
        for(double until=Clock+1.2;Clock<until && king.Phase=="Throne";){Look();Write();Shoot();yield return null;}
        while(king.Phase is "Throne" or "Rise"){if(king.Phase=="Throne")king.Challenge();Look();Write();Shoot();yield return null;}
        king.Puppet=king.Flow=true;
        yield return Round(.97f,1,"Decree","Advance","Thronebreaker");
        yield return Round(.70f,2,"Crownfall","Reprisal","Descent");
        yield return Finish(.53f,()=>king.Awakening || king.Stage==2);
        for(double until=Clock+4;Clock<until && !king.Awakening && king.Stage==1;){Roll(false);yield return null;}
        if(king.Stage==1 && !king.Awakening)king.DevAwaken();
        while(king.Awakening){Roll(false);yield return null;}
        yield return Round(.46f,3,"AzureThree","Procession","Blades");
        yield return Round(.30f,4,"Echo","Fall","Shatter");
        yield return Round(.12f,5,"Coronation","AzurePair","Decree");
        yield return Finish(.02f,()=>king.Life.IsDead);
        if(!king.Life.IsDead){king.Life.Invulnerable=false;king.Life.ReceiveHit(new CombatImpact(me.transform,king.transform.position+Vector3.up*1.4f,"Cut","Player",9999,1,0,null,me.transform.forward));}
        for(double until=Clock+15;Clock<until;){Look(3);Write();Shoot();yield return null;}
        process.PriorityClass=usual;Tally();Listen(false);for(int i=0;i<600 && saving>0;i++)yield return null;
        File.WriteAllText(Folder+"film.txt",log.ToString());File.WriteAllText(album+"/times.txt",string.Join("\n",shots.Select(t=>t.ToString("0.0000",inv))));
        Ok(shots.Count>1000,$"{shots.Count} pictures of {Clock:0} s, {shots.Zip(shots.Skip(1),(x,y)=>y-x).Count(g=>g>.07)} gaps longer than .07 s");
    }
}
