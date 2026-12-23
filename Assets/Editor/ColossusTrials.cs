using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// The trials themselves (ColossusTrial.cs runs them). Each can be run by itself: -only moves,dodges,locks,...
public static partial class ColossusTrial
{
    static readonly Dictionary<string,Func<IEnumerator>> book=new()
    {
        ["moves"]=EveryMove,["dodges"]=Dodges,["locks"]=Locks,["leads"]=Leads,["order"]=Order,["feet"]=Feet,["rate"]=Rate,["walls"]=Walls,
        ["restart"]=Restarts,["breaks"]=Breaks,["fair1"]=()=>Fair(1),["fair2"]=()=>Fair(2),["elbow"]=Elbow,["ends"]=Ends,["two"]=Two,["armour"]=Armour,["guard"]=Guards,["works"]=Works,["cost"]=Cost,["flow1"]=()=>Flows(1),["flow2"]=()=>Flows(2),["mix"]=Mix,["sound"]=Sounds
    };
    static readonly string[] Cold={"Hammer","Sweep","Rake","Stomp","Fault","Haul"},Warm={"Rush","Hook","Piston","Crosscut","Vault","Backdraft"};
    static readonly (bool heavy,string[] half)[] Halves={(false,Cold),(true,Cold),(false,Warm),(true,Warm)};
    static readonly List<string> marks=new();
    static bool counting;
    static IEnumerator Trials()
    {
        StatusTuning.Live.enabled=false;
        foreach(var id in Arg("-only",string.Join(",",book.Keys.Where(k=>k!="mix"))).Split(','))
        {
            Note("trial "+id);int had=errors;
            if(!counting){counting=true;life.Impact+=h=>marks.Add(h.id);}
            if(!book.TryGetValue(id,out var t)){Ok(false,"no trial called "+id);continue;}
            yield return t();
            Time.captureFramerate=int.Parse(Arg("-fps","30"));life.Invulnerable=false;boss.Puppet=true;
            Note($"trial {id} done, {errors-had} failures");
        }
    }
    static ColossusAction Act(string id)=>ColossusMoves.Live.Action(id);
    static int Hits(string strike)=>marks.Count(m=>m==strike);
    static bool Main(ColossusBeat b)=>b!=null && b.strike!="";
    // The place, by him, in the middle of what each move strikes: right of him, ahead of him.
    static Vector2 Centre(string id)=>id switch
    {
        "Hammer"=>new(.62f,3.91f),"Sweep"=>new(0,5),"Rake"=>new(-1.2f,4.6f),"Stomp"=>new(-1.83f,.9f),"Fault"=>new(0,9),"Haul"=>new(0,8),
        "Rush"=>new(2.14f,9),"Hook"=>new(5.7f,-.4f),"Piston"=>new(.63f,3.91f),"Crosscut"=>new(0,5),"Vault"=>new(.28f,10),"Backdraft"=>new(-.9f,2.7f),_=>new(0,6)
    };
    // The way out each move is meant to be answered with, in his own directions.
    static Vector2 Way(string id)=>id switch
    {
        "Sweep" or "Crosscut"=>new(0,-1),"Hook"=>new(-1,0),"Rake" or "Stomp"=>new(-1,0),"Backdraft"=>new(1,.5f),_=>new(1,0)
    };
    static float Margin(string id)=>id switch
    {
        "Hammer"=>.32f,"Sweep"=>.38f,"Rake"=>.23f,"Stomp"=>.21f,"Fault"=>.90f,"Haul"=>.33f,"Rush"=>.32f,"Hook"=>.69f,"Piston"=>.34f,"Crosscut"=>.39f,"Vault"=>.80f,_=>.31f
    };
    static IEnumerator Ready(string id,float z=float.NaN)
    {
        yield return Awake(Act(id).phase);
        yield return Rest(!float.IsNaN(z)?z:id is "Rush" or "Vault" or "Fault" or "Haul"?14:id=="Crosscut"?9:6);
        for(int i=0;i<60 && !fight.CanDodge;i++)yield return null;
        marks.Clear();
    }
    // Until his string is over; each frame as wanted.
    static IEnumerator Play(Action each=null,float most=12)
    {
        float until=Time.time+most;
        while(boss.Act!=null && Time.time<until){each?.Invoke();yield return null;}
        Ok(boss.Act==null,"the string came to its end");
    }
    static void Load(bool heavy)
    {
        var bag=me.GetComponent<Inventory>();
        bag.items.RemoveAll(i=>i!=null && i.itemName=="Trial ballast");
        if(heavy)bag.items.Add(new LootItemData("Trial ballast",0,bag.MaxWeight*1.6f){quantity=1});
    }

    // 1. Every move, from every place it would be begun at, light and overloaded: once, and only once.
    static IEnumerator EveryMove()
    {
        foreach(var (heavy,half) in Halves)
        {
            Load(heavy);yield return Wait(5);
            foreach(var id in half)
            {
                var a=Act(id);
                var from=new (string name,Vector2 at)[]{("centre",Centre(id)),("close",new(0,2.9f)),("side",new(4.4f,1.6f)),("aslant",new(1.1f,4.4f)),("edge",new(-.7f,5.8f)),("rear",new(-1.5f,-2.4f)),("right boot",new(1.6f,1.9f)),("ranged",new(1.5f,11)),("middle",new(-1,7.4f))};
                int begun=0;
                foreach(var (name,at) in from)
                {
                    yield return Ready(id);
                    Put(At(at.x,at.y));yield return Wait(2);Face();
                    if(!boss.Would(id)){if(name=="centre")Ok(false,id+" would be begun from its own place");continue;}
                    float reach=Flat(me.transform.position-boss.transform.position).magnitude;
                    begun++;
                    if(!boss.Command(id)){Ok(false,$"{id} begins from {name}");continue;}
                    float lockedAt=-1,hitAt=-1,began=Time.time;string strike=null;bool past=false;int n=0;
                    yield return Play(()=>
                    {
                        if(past)return;
                        if(strike==null && Main(boss.Beat))strike=boss.Beat.strike;
                        if(strike!=null && boss.Beat?.strike!=strike){past=true;n=Hits(strike);return;}
                        if(strike!=null && lockedAt<0 && boss.Locked)lockedAt=boss.BeatTime;
                        if(strike!=null && hitAt<0 && Hits(strike)>0)hitAt=boss.BeatTime;
                    });
                    if(!past)n=Hits(strike??"");
                    int boots=id=="Rush"?Hits("ColossusBoots"):0,ring=id=="Piston"?Hits("ColossusRing"):0;
                    bool under=id=="Hook" && reach<4.8f;
                    Ok(under?n==0:n+(name=="centre"?0:boots+ring)==1,$"{id} from {name}{(heavy?", overloaded":"")}: struck {n} time{(n==1?"":"s")}{(boots+ring>0?$" (boots {boots}, ring {ring})":"")}, lock {lockedAt:0.00}, landed {hitAt:0.00}{(n==0?$", nearest {boss.Nearest:0.00}, stood {Local(me.transform.position):0.0}":"")}");
                    if(strike==null)Note("  "+string.Join(" / ",said));
                    if(id=="Piston")Ok(n+ring==1,$"{id} from {name}: cap or ring, never both");
                }
                Ok(begun>=(id=="Hook"?1:2),$"{id} is begun from {begun} of the {from.Length} places");
            }
        }
        Load(false);
    }
    // 1. A quickstep the right way, begun anywhere in the margin, is not hit.
    static IEnumerator Dodges()
    {
        foreach(var (heavy,half) in Halves)
        {
            Load(heavy);yield return Wait(5);
            foreach(var id in half)foreach(float share in new[]{0,.5f,1})
            {
                yield return Ready(id);
                var c=Centre(id);Put(At(c.x,c.y));yield return Wait(2);Face();
                var way=Way(id);bool went=false;string strike=null;float at=share*(Margin(id)-.034f),did=-1;
                if(!boss.Command(id)){Ok(false,id+" begins");continue;}
                int n=-1;
                yield return Play(()=>
                {
                    if(strike==null && Main(boss.Beat))strike=boss.Beat.strike;
                    if(strike==null)return;
                    if(boss.Beat?.strike!=strike){if(n<0)n=Hits(strike);return;}
                    if(!went && boss.Locked && boss.BeatTime>=boss.LockTime(boss.Beat)+at-.001f)
                    {
                        var to=boss.transform.TransformDirection(new Vector3(way.x,0,way.y));
                        // Toward him, from wherever he has turned to.
                        if(id is "Hook" or "Sweep" or "Crosscut")to=Flat(boss.transform.position-me.transform.position).normalized;
                        var l=me.transform.InverseTransformDirection(to);
                        went=fight.Dodge(new Vector2(l.x,l.z));did=boss.BeatTime-boss.LockTime(boss.Beat);
                    }
                });
                if(n<0)n=Hits(strike);
                if(!went)Note($"  why: can {fight.CanDodge} phase {fight.Phase} stamina {fight.Stamina:0} broken {fight.Broken} grounded {fight.GroundedNow} menu {fight.MenuOpen} door {me.UsingDoor} on {me.enabled}/{fight.isActiveAndEnabled}");
                if(strike==null)Note("  "+string.Join(" / ",said));
                Ok(went && n==0,$"{id}: a quickstep {did:0.00} s after the lock is clear of it{(heavy?", overloaded":"")} (margin {Margin(id):0.00}{(went?"":", never went")}, hits {n})");
            }
        }
        Load(false);
    }
    // 2. Once the aim is fixed nothing they do turns him, beyond what the blow itself turns.
    static IEnumerator Locks()
    {
        life.Invulnerable=true;
        foreach(var id in Cold.Concat(Warm))foreach(int side in new[]{-1,1})
        {
            yield return Ready(id);
            var c=Centre(id);Put(At(c.x,c.y));yield return Wait(2);
            if(!boss.Command(id)){Ok(false,id+" begins");continue;}
            string strike=null;float held=0,worst=0;bool moved=false,over=false;Vector3 mark=default;float drift=0;
            yield return Play(()=>
            {
                if(over)return;
                if(strike==null && Main(boss.Beat))strike=boss.Beat.strike;
                if(strike==null)return;
                if(boss.Beat?.strike!=strike){over=true;return;}
                if(!boss.Locked)return;
                var clip=ColossusMoves.Live.Clip(boss.Beat.clip);
                float own=clip.root.Sum(s=>s.yaw*(s.Done(boss.ClipTime)-s.Done(boss.LockTime(boss.Beat))));
                if(!moved){moved=true;held=boss.transform.eulerAngles.y-own;mark=boss.Mark;Put(me.transform.position+Vector3.Cross(Vector3.up,Flat(me.transform.position-boss.transform.position).normalized)*5*side);return;}
                worst=Mathf.Max(worst,Mathf.Abs(Mathf.DeltaAngle(held+own,boss.transform.eulerAngles.y)));
                if(mark!=default)drift=Mathf.Max(drift,(boss.Mark-mark).magnitude);
            });
            Ok(moved && worst<1 && drift<.01f,$"{id}: five metres to the {(side<0?"left":"right")} just after the lock turns him {worst:0.00} degrees{(mark!=default?$", and his mark moves {drift:0.00} m":"")}");
        }
    }
    // 3. The hammer leads: on every burning frame the head goes the way it points, and the flame the other way.
    static IEnumerator Leads()
    {
        life.Invulnerable=true;Time.captureFramerate=60;
        foreach(var id in Warm)
        {
            yield return Ready(id);
            var c=Centre(id);Put(At(c.x,c.y));yield return Wait(2);
            if(!boss.Command(id)){Ok(false,id+" begins");continue;}
            Vector3 Head()=>(boss.Bone("HammerTip")+boss.Bone("HammerJet"))*.5f;
            var before=Head();bool was=false;float worst=1,flame=-1,quick=0;int n=0,burn0=boss.Burns;float at=0;
            yield return null;
            // Read after he has moved: his bones are where the last frame left them.
            yield return Play(()=>
            {
                var now=Head();var v=(now-before)/Time.deltaTime;before=now;
                if(boss.Burning && was && v.magnitude>1)
                {
                    n++;float d=Vector3.Dot(v.normalized,boss.StrikeAxis);if(d<worst){worst=d;at=boss.ClipTime;}
                    flame=Mathf.Max(flame,Vector3.Dot(boss.Exhaust,boss.StrikeAxis));quick=Mathf.Max(quick,v.magnitude);
                }
                was=boss.Burning;
            });
            Ok(n>0 && worst>=.8f && flame<-.9f,$"{id}: the head goes where the cap points on all {n} burning frames (worst {worst:0.00} at {at:0.00}, peak {quick:0} m/s), the flame the other way ({flame:0.00}), {boss.Burns-burn0} burns");
        }
    }
    // 4. The order of the force: the burning hammer pulls the body, the cold body throws the hammer.
    static IEnumerator Order()
    {
        life.Invulnerable=true;Time.captureFramerate=60;
        foreach(var (id,chain,from,to) in new[]{("Rush",new[]{"HammerTip","ShoulderR","Pelvis","FootR"},.8f,1.2f),("Hammer",new[]{"FootR","Pelvis","ShoulderR","HammerTip"},0f,1.3f)})
        {
            yield return Ready(id);
            var c=Centre(id);Put(At(c.x,c.y));yield return Wait(2);
            if(!boss.Command(id)){Ok(false,id+" begins");continue;}
            var before=chain.Select(b=>boss.Bone(b)).ToArray();var peak=new float[4];var when=new float[4];var track=new List<float[]>();
            yield return Play(()=>
            {
                float t=boss.BeatTime;if(boss.Beat==null || !Main(boss.Beat) || boss.BeatIndex>0)return;
                var v=new float[5];v[4]=t;
                for(int i=0;i<4;i++){var p=boss.Bone(chain[i]);v[i]=(p-before[i]).magnitude/Time.deltaTime;before[i]=p;}
                if(t>=from && t<=to){track.Add(v);for(int i=0;i<4;i++)if(v[i]>peak[i]){peak[i]=v[i];when[i]=t;}}
            });
            // Half its own peak: the moment each part is properly under way.
            var half=Enumerable.Range(0,4).Select(i=>track.First(v=>v[i]>=peak[i]*.5f)[4]).ToArray();
            Note($"{id} "+string.Join(", ",chain.Select((b,i)=>$"{b} peak {peak[i]:0.0} m/s at {when[i]:0.00} (half at {half[i]:0.00})")));
            bool inOrder=when[0]<=when[1]+.001f && when[1]<=when[2]+.001f && when[2]<=when[3]+.001f && when[0]<when[3];
            Ok(inOrder,$"{id}: the force runs {string.Join(", ",chain)}");
        }
    }
    // 5. Planted things stay planted, and every loop plays on.
    static IEnumerator Feet()
    {
        life.Invulnerable=true;Time.captureFramerate=60;
        yield return Awake(1);yield return Rest(16);
        Put(At(0,24));boss.Puppet=false;boss.Only("none");
        yield return Until(()=>boss.Going=="Walk",12,"he walks");yield return For(2.4f);
        Note($"{boss.Going} at {hall.InverseTransformPoint(boss.transform.position):0.0} target {boss.Brain.Target} me {hall.InverseTransformPoint(me.transform.position):0.0} act {boss.Act?.id} {string.Join(" / ",said)}");
        // What bears his weight in each part of the limp: the drum from when it has settled on its side.
        var spans=new[]{("HammerTip",.72f,1.4f),("FootL",.05f,1.15f),("FootR",1.25f,2.35f)};
        var slide=new float[3];var when=new float[3];var first=new Vector3?[3];var start=boss.transform.position;float walked=0,t0=Time.time;var last=boss.transform.position;
        float was=0;int read=0;
        while(Time.time-t0<6)
        {
            yield return null;
            walked+=Flat(boss.transform.position-last).magnitude;last=boss.transform.position;
            if(boss.Going!="Walk")continue;
            float g=boss.GaitAt;if(g<was)for(int i=0;i<3;i++)first[i]=null;was=g;
            for(int i=0;i<3;i++)
            {
                var (bone,a,b)=spans[i];if(g<a || g>b)continue;read++;
                var p=boss.Bone(bone);
                first[i]??=p;float s=Flat(p-first[i].Value).magnitude;if(s>slide[i]){slide[i]=s;when[i]=g;}
            }
        }
        for(int i=0;i<3;i++)Ok(slide[i]<.05f,$"in the limp the planted {spans[i].Item1} slides {slide[i]*100:0.0} cm (most at {when[i]:0.00})");
        Ok(walked/6 is >1.25f and <1.65f && read>200,$"he limps at {walked/6:0.00} m/s");
        boss.Only(null);boss.Puppet=true;
        yield return Ready("Hook");
        var c=Centre("Hook");Put(At(c.x,c.y));yield return Wait(2);
        var spot=boss.transform.position;float off=0;
        Ok(boss.Command("Hook"),"Hook begins");
        yield return Play(()=>off=Mathf.Max(off,Flat(boss.transform.position-spot).magnitude));
        Ok(off<.1f,$"through a Hook Turn his root stays within {off*100:0.0} cm of its spot");
        // Loops: the pose at a third and at two thirds of each clip differ from its first frame.

        // (Dormant is the one still thing about him: a wreck, but for its stirs.)
        foreach(var loop in new[]{"Idle","Walk","TurnLeft","TurnRight","BreachIdle","BreachWalk","BreachTurnLeft","BreachTurnRight","Vent","Stunned"})
        {
            float length=boss.ClipLength(loop),most=0;var names=new[]{"HammerTip","ClawTip","Head","FootL","FootR","Chest"};
            boss.enabled=false;boss.PlayClip(loop,0,1,.0001f);yield return null;boss.PlayClip(loop,0,1,.0001f);yield return null;yield return null;
            Vector3[] Pose()=>names.Select(n=>boss.transform.InverseTransformPoint(boss.Bone(n))).ToArray();
            var a=Pose();
            for(float t=0;t<length*1.6f;t+=Time.deltaTime)
            {
                boss.PlayClip(loop,-1,1,.05f);yield return null;
                if(t>length*1.1f)most=Mathf.Max(most,Pose().Zip(a,(x,y)=>(x-y).magnitude).Max());
            }
            boss.enabled=true;
            Ok(most>.01f,$"{loop} ({length:0.0} s) is still moving on its second time round ({most*100:0} cm)");
        }
    }
    // 6. The same distance however fast the game runs.
    static IEnumerator Rate()
    {
        life.Invulnerable=true;var ran=new List<float>();
        foreach(int fps in new[]{30,60,144})
        {
            Time.captureFramerate=fps;
            yield return Ready("Rush",14);
            Put(At(-4,12));yield return Wait(2);
            boss.transform.rotation=Quaternion.LookRotation(-hall.forward);
            Ok(boss.Command("Rush"),"Rush begins");
            Vector3 from=default;float d=0;
            yield return Play(()=>{if(boss.Beat?.strike!="ColossusCharge")return;if(!boss.Locked)from=boss.transform.position;d=Flat(boss.transform.position-from).magnitude;});
            ran.Add(d);Note($"Rush at {fps} frames a second: {d:0.000} m");
        }
        Ok(ran.Max()/ran.Min()<1.03f && ran.Min()>10,$"a Rush covers {string.Join(", ",ran.Select(r=>r.ToString("0.00")))} m at 30, 60 and 144 frames a second");
    }
    // 7. The cap stops outside whatever it meets, he crumples once, and nothing follows.
    static IEnumerator Walls()
    {
        life.Invulnerable=true;
        var half=world.plan.rooms[world.plan.boss].length*.5f;
        var goals=new List<(string,Vector3 from,Vector3 at,bool jam)>();
        foreach(int s in new[]{-1,1})for(int k=0;k<3;k++){float z=-14+k*13;goals.Add(($"pillar {(s<0?"left":"right")} {k+1}",new(-s*4.5f,0,z-1),new(s*9,0,z),true));}
        goals.Add(("the furnace",new(0,0,12.5f),new(0,0,half-7.6f),true));
        goals.Add(("the end wall by the door",new(4,0,-half+15),new(4,0,-half+2.4f),true));
        foreach(int s in new[]{-1,1})goals.Add(($"the foot of the {(s<0?"left":"right")} stair",new(s*2,0,-half+13),new(s*16,0,-half+3),false));
        var near=new Collider[24];
        foreach(var (name,from,at,jam) in goals)
        {
            yield return Ready("Rush");
            boss.transform.SetPositionAndRotation(Ground(hall.TransformPoint(from)),Quaternion.LookRotation(hall.TransformDirection(at-from)));
            Put(hall.TransformPoint(at));yield return Wait(2);
            // Already turned so that the cap runs at them.
            float d=Flat(me.transform.position-boss.transform.position).magnitude;
            boss.transform.rotation=Quaternion.LookRotation(Flat(me.transform.position-boss.transform.position))*Quaternion.Euler(0,-Mathf.Asin(2.14f/d)*Mathf.Rad2Deg,0);
            int jams=boss.Jams,burns=boss.Burns;said.Clear();
            Ok(boss.Command("Rush"),"Rush begins");
            string inside="";float jammedAt=-1;
            yield return Play(()=>
            {
                if(boss.Beat?.strike=="ColossusCharge" && boss.Locked)
                {
                    int n=Physics.OverlapSphereNonAlloc(boss.Bone("HammerTip"),.6f,near,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    for(int i=0;i<n;i++){var h=near[i];if(h.transform.IsChildOf(boss.transform) || h.GetComponentInParent<Health>() || h.GetComponentInParent<LootItem>() || h is CharacterController)continue;
                        if(h.bounds.max.y<boss.transform.position.y+.5f)continue;inside=h.name;}
                }
                if(boss.Jams>jams && jammedAt<0)jammedAt=Time.time;
            });
            bool alone=!said.SkipWhile(x=>x!="jam").Skip(1).Any(x=>x.StartsWith("burn") || x=="hit" || x.StartsWith("beat") && x!="beat Jam");
            Ok(inside=="",$"{name}: the cap stays outside it{(inside==""?"":" (in "+inside+")")}");
            if(jam)Ok(boss.Jams==jams+1 && alone && boss.Burns==burns+1,$"{name}: he crumples once ({boss.Jams-jams}) and nothing follows ({string.Join(" / ",said.Skip(2))})");
            else Ok(boss.Jams<=jams+1 && alone,$"{name}: {(boss.Jams>jams?"he crumples once":"he brakes where his floor ends")} and nothing follows a crumple");
        }
        // Cold, the same with a shoulder.
        yield return Raise();life.Invulnerable=true;
        yield return Ready("Haul");
        boss.transform.SetPositionAndRotation(Ground(hall.TransformPoint(1.2f,0,-1.6f)),Quaternion.LookRotation(hall.right));Put(hall.TransformPoint(8.9f,0,-1));yield return Wait(2);
        int leaned=boss.Slumps;Ok(boss.Command("Haul"),"Haul begins");yield return Play();
        Ok(boss.Slumps==leaned+1,$"a Broken Haul into a pillar: he leans on it once ({boss.Slumps-leaned}), root at {hall.InverseTransformPoint(boss.transform.position):0.0}");
    }
    static void Hurt(int damage,float stagger=0,BodyPart part=BodyPart.Body)=>boss.Brain.Life.ReceiveHit(new CombatImpact(me.transform,boss.Bone("Chest"),"Test","Blunt",damage,stagger,0,null,Flat(boss.transform.position-me.transform.position).normalized,part,1));
    static void Health(float share){var h=boss.Brain.Life;h.ConfigureState(h.maxHealth,Mathf.CeilToInt(h.maxHealth*share),false);}
    static IEnumerator Arm(string id)
    {
        var bag=me.GetComponent<Inventory>();
        for(int i=0;i<200 && !fight.CanChangeGear;i++)yield return null;
        var def=Resources.Load<ItemDefinition>("Armory/"+id);
        if(fight.Weapon==def)yield break;
        int worn=bag.items.FindIndex(x=>x.equipped && x.definition && x.definition==fight.Weapon);
        if(worn>=0)bag.Unequip(worn);
        for(int i=0;i<60 && !fight.CanChangeGear;i++)yield return null;
        var off=bag.Gear(GearSlot.OffHand);if(off!=null)bag.Unequip(bag.items.IndexOf(off));
        for(int i=0;i<60 && !fight.CanChangeGear;i++)yield return null;
        bag.AddItem(def.Create());bag.Equip(bag.items.FindLastIndex(x=>x.definition==def),GearSlot.MainHand);
        for(int i=0;i<60 && fight.Weapon!=def;i++)yield return null;
        Ok(fight.Weapon==def,"armed with "+id);
    }
    static void Fold()
    {
        var p=boss.Brain.posture;bool safe=boss.Brain.Life.Invulnerable;boss.Brain.Life.Invulnerable=false;
        p.Add(p.maximum-1,boss.transform.position+Vector3.up*2);Hurt(1,1);boss.Brain.Life.Invulnerable=safe;
    }
    static void AimAt(Vector3 at)
    {
        var root=me.playerCamera.transform.parent;var to=at-me.playerCamera.transform.position;
        me.transform.rotation=Quaternion.LookRotation(Flat(to));root.localRotation=Quaternion.Euler(-Mathf.Atan2(to.y,Flat(to).magnitude)*Mathf.Rad2Deg,0,0);
    }
    // The finishing strike, from in front of the fold. Says what it took.
    static int took;static bool offered,struckHome,refused;
    static IEnumerator Finisher()
    {
        took=0;offered=struckHome=refused=false;
        for(int i=0;i<45;i++){Put(At(0,Flat(boss.Brain.Core-boss.transform.position).magnitude+1.3f));AimAt(boss.Brain.Core);yield return null;}
        offered=(object)fight.Finishable()==boss.Brain;
        int hp=boss.Brain.Life.CurrentHealth;
        if(!fight.Execute())yield break;
        refused=!ExecutionLedger.FreeFor(boss.Brain,boss.Brain.gameObject);
        for(int i=0;i<200 && fight.Victim!=null;i++){AimAt(boss.Brain.Core);yield return null;}
        took=hp-boss.Brain.Life.CurrentHealth;struckHome=fight.LastEnd==ExecutionEnd.Completed;
    }
    // 8. The restart, however it is reached: once, harmless, and never in the way of a death.
    static IEnumerator Restarts()
    {
        foreach(var how in new[]{"a light hit","a finishing strike","harm over time","harm during a break","harm during a blow"})
        {
            yield return Raise();
            yield return Awake(1);Health(.52f);Put(At(0,7));yield return null;
            float brokenAt=-1;bool early=false;
            switch(how)
            {
                case "a light hit":Hurt(Mathf.CeilToInt(2600*.03f));break;
                case "harm over time":for(int i=0;i<40;i++){boss.Brain.Life.TakeDamage(4);yield return null;}break;
                case "harm during a break":Fold();yield return Wait(10);brokenAt=Time.time;Hurt(120);for(int i=0;i<30;i++){early|=boss.Breached;yield return null;}Ok(!early && boss.Due,"during a break he waits until it is over");break;
                case "harm during a blow":Put(At(.6f,3.9f));life.Invulnerable=true;Ok(boss.Command("Hammer"),"Hammer begins");yield return For(.5f);Hurt(120);while(boss.Beat!=null){early|=boss.Breached;yield return null;}Ok(!early && boss.Due,"a blow under way is finished first");life.Invulnerable=false;break;
                case "a finishing strike":
                    yield return Arm("ArmoryIronShortsword");Health(.52f);Fold();yield return Finisher();
                    Ok(offered && struckHome && refused,$"the fold offers one finishing strike, and it goes home for {took}");
                    Ok(boss.Brain.Life.CurrentHealth>=boss.Brain.Life.maxHealth*.5f-1 && !boss.Brain.Life.IsDead,$"in the cold half it takes him only to the line ({boss.Brain.Life.CurrentHealth} left)");
                    break;
            }
            yield return Until(()=>boss.Now==IronColossus.Phase.Breaching,8,how+" starts the restart");
            float began=boss.BreachedAt;int hp=boss.Brain.Life.CurrentHealth,mine=life.CurrentHealth;marks.Clear();float hush=0;bool standing=true;
            Put(At(1,3));
            while(boss.Now==IronColossus.Phase.Breaching && Time.time-began<10)
            {
                if(Time.frameCount%40==0){Hurt(200);}
                hush=Mathf.Max(hush,AudioCuePlayer.Hush);standing&=!boss.Brain.posture.Broken;yield return null;
            }
            Ok(boss.Now==IronColossus.Phase.Uncontained && boss.Breaches==1 && Mathf.Abs(Time.time-began-8)<.15f,$"{how}: he starts again once, in {Time.time-began:0.0} s");
            Ok(boss.Brain.Life.CurrentHealth==hp && life.CurrentHealth==mine && marks.Count==0 && standing,$"{how}: nobody is hurt in it, him included ({hp}, {mine-life.CurrentHealth} lost by the player)");
            Ok(hush>=.99f && AudioCuePlayer.Hush==0,"the hall falls silent once, and is heard again");
            for(int i=0;i<60;i++){if(i%10==0)Hurt(5);yield return null;}
            Ok(boss.Breaches==1 && boss.Now==IronColossus.Phase.Uncontained,"crossing the line again starts nothing");
        }
        yield return Raise();yield return Awake(1);Health(.52f);Put(At(0,7));yield return null;
        Hurt(99999);yield return Wait(3);
        Ok(boss.Now==IronColossus.Phase.Fallen && boss.Breaches==0,"a lethal blow at the line kills him: no restart");
    }
    // 9. Broken in the middle of a burn, of the air, of the spin and of the haul.
    static IEnumerator Breaks()
    {
        foreach(var (id,at,label) in new[]{("Rush",1.1f,"mid-burn"),("Vault",1.5f,"mid-air"),("Hook",1.0f,"mid-Hook"),("Piston",.95f,"under the raised hammer"),("Haul",1.35f,"mid-haul"),("Fault",1.5f,"with the seam running")})
        {
            if(id=="Haul"){yield return Raise();marks.Clear();}
            yield return Ready(id);yield return Arm("ArmoryIronShortsword");yield return Ready(id);
            var c=Centre(id);Put(At(c.x,c.y+(id is "Rush" or "Haul"?3:0)));yield return Wait(2);
            if(!boss.Command(id)){Ok(false,id+" begins");continue;}
            yield return Until(()=>boss.BeatTime>=at,4,id+" "+label);
            life.Invulnerable=true;marks.Clear();said.Clear();
            Fold();yield return Wait(2);
            bool dark=!boss.Burning,flat=RoyalHazard.Count==0;float broke=Time.time,stopped=-1;var spot=boss.transform.position;bool burned=false;
            float bottom=99;
            while(Time.time-broke<1)
            {
                burned|=boss.Burning;if(boss.Speed.magnitude>.05f)stopped=Time.time-broke;
                bottom=Mathf.Min(bottom,boss.Bone("Head").y-boss.transform.position.y);yield return null;
            }
            Ok(dark && !burned && flat && marks.Count==0 && !said.Contains("hit"),$"{id} broken {label}: the jet is out, the marks are gone and nothing lands late ({string.Join(" / ",said)})");
            Ok(stopped<.35f && boss.Brain.posture.Broken,$"{id} broken {label}: he stops within {Mathf.Max(0,stopped)+.07f:0.00} s, {Flat(boss.transform.position-spot).magnitude:0.0} m on, and folds (head at {bottom:0.0} m)");
            // The last of the fall in the air is his folding, not a hop.
            Health(Act(id).phase==2?.49f:1);
            yield return Finisher();
            Ok(offered && struckHome && refused && took>=2600*.12f,$"{id} broken {label}: one finishing strike is offered, taken alone, and goes home for {took}");
            yield return Until(()=>boss.Act==null && !boss.Brain.posture.Broken && boss.Brain.State!=HuntState.Stagger,9,"he gets up");
            life.Invulnerable=false;
        }
    }
    // 10. Ten minutes in each half against someone who keeps moving about.
    static IEnumerator Fair(int phase)
    {
        yield return Awake(phase);life.Invulnerable=true;yield return Rest(6);boss.Puppet=false;boss.Restarted();
        var seen=new Dictionary<string,int>();var burns=new Dictionary<string,int>();float opening=99,ventAt=-1;string string_="";int most=0,mostLow=0,links=0;int strings=0;float idle=Time.time,longest=0;
        var gaps=new List<(float at,bool guardable)>();float guardGap=99;float lastHit=-9;bool lastGuard=false;int jams=0,cuts=0;var short_="";int burned0=boss.Burns;int wasBurns=0;
        void Hear(string w)
        {
            if(w.StartsWith("action ")){string_=w[7..];seen[string_]=seen.TryGetValue(string_,out var n)?n+1:1;strings++;longest=Mathf.Max(longest,Time.time-idle);wasBurns=0;}
            else if(w=="burn"){wasBurns++;if(string_!="LastShift"){if(boss.Brain.Life.HealthPercent<.3f)mostLow=Mathf.Max(mostLow,wasBurns);else most=Mathf.Max(most,wasBurns);}}
            else if(w.StartsWith("link ")){links++;var to=w.Split(' ')[2];seen[to]=seen.TryGetValue(to,out var n)?n+1:1;}
            else if(w.StartsWith("cut"))cuts++;
            else if(w=="jam")jams++;
            else if(w=="beat Vent")ventAt=Time.time;
            else if(w=="beat ColossusHook" && boss.Flow.Last?.to!="Hook")seen["Hook"]=seen.TryGetValue("Hook",out var n)?n+1:1;
            else if(w=="rest"){idle=Time.time;if(ventAt>0){float o=Time.time-ventAt;if(o<opening){opening=o;short_=string_;}ventAt=-1;}}
        }
        boss.Said+=Hear;
        life.Impact+=h=>{if(h.strike==null)return;bool g=h.strike.blockable;if(g && lastGuard && Time.time-lastHit>.01f)guardGap=Mathf.Min(guardGap,Time.time-lastHit);lastHit=Time.time;lastGuard=g;};
        var rng=new System.Random(5);float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
        float began=Time.time,next=0;Vector3 goal=me.transform.position;var agent=me.GetComponent<CharacterController>();float stuckOut=0;float outside=0;
        float seconds=float.Parse(Arg("-seconds","600")),told=0,facing=0,faced=0;var wanted=phase==1?Cold:Warm.Append("LastShift").ToArray();
        while(Time.time-began<seconds)
        {
            // He is kept alive, and brought low for the last third so that the Last Shift has its turn.
            var hp=boss.Brain.Life;int want=Mathf.RoundToInt(hp.maxHealth*(phase==1?1:Time.time-began>seconds*.6f?.2f:.48f));if(hp.CurrentHealth!=want)hp.ConfigureState(hp.maxHealth,want,false);
            boss.Brain.posture.Clear();
            if(Time.time>next)
            {
                next=Time.time+R(.8f,3.5f);
                // Pressed close, at his side, behind him, or away down the hall.
                float a=R(-170,170),d=rng.Next(4) switch{0=>R(2,3.4f),1=>R(3.5f,6),2=>R(6,9),_=>R(9,13)};
                goal=Ground(boss.transform.position+Quaternion.Euler(0,a,0)*boss.transform.forward*d);
                var l=hall.InverseTransformPoint(goal);l.x=Mathf.Clamp(l.x,-9,9);l.z=Mathf.Clamp(l.z,-24,20);goal=hall.TransformPoint(l);
            }
            var to=Flat(goal-me.transform.position);
            if(to.magnitude>.3f)agent.Move(to.normalized*Mathf.Min(to.magnitude,4.2f*Time.deltaTime)+Vector3.down*2*Time.deltaTime);
            Face();
            // Whoever keeps going round him close in out-turns him, as he is meant to be out-turned: what counts is a wait with them before him.
            bool ahead=boss.Act==null && Vector3.Angle(boss.transform.forward,Flat(me.transform.position-boss.transform.position))<30;
            if(boss.Act!=null)facing=0;else if(ahead){facing+=Time.deltaTime;faced=Mathf.Max(faced,facing);}
            if(boss.Act==null && Time.time-idle>5 && Time.time>told){told=Time.time+1;Note($"idle {Time.time-idle:0.0} s: {boss.Going}, {boss.Brain.State}, at {hall.InverseTransformPoint(boss.transform.position):0.0}, them {Local(me.transform.position):0.0}, fits {string.Join(",",wanted.Where(boss.Would))}");}
            var r=hall.InverseTransformPoint(boss.transform.position);outside=Mathf.Max(outside,Mathf.Abs(r.x));
            yield return null;
        }
        boss.Said-=Hear;
        Note($"{strings} strings in {seconds:0} s: "+string.Join(", ",seen.OrderByDescending(s=>s.Value).Select(s=>s.Key+" "+s.Value))+$"; {jams} jams, {cuts} cut short, {boss.Slumps} slumps");
        Ok(wanted.All(w=>seen.TryGetValue(w,out var n) && n>0),$"every move of half {phase} is seen{(wanted.All(seen.ContainsKey)?"":": missing "+string.Join(", ",wanted.Where(w=>!seen.ContainsKey(w))))}");
        if(phase==2){Ok(most<=2 && mostLow<=3,$"never more than {most} burns in a string outside the Last Shift, {mostLow} when he is nearly done");Ok(opening>=1.68f,$"no opening is shorter than {opening:0.00} s ({short_})");}
        else Ok(boss.Burns==burned0,"nothing burns in the cold half");
        Ok(seen.Values.Max()<strings*.5f,$"no move is more than half of what he does ({seen.Values.Max()*100/strings}%)");
        Ok(guardGap>=.64f,$"no two blows to be guarded come within {(guardGap>90?-1:guardGap):0.00} s");
        Ok(links>strings*.2f && boss.Flow.Longest<=(phase==1?3:3),$"{links} of his blows grew out of another in {strings} strings, {boss.Flow.Longest} in the longest ({string.Join(", ",boss.Flow.Answers.Select(a=>a.Key+" "+a.Value))})");
        Ok(outside<=boss.floorHalfWidth+.6f,$"he keeps to the open floor ({outside:0.0} m from the middle line at most)");
        Ok(faced<6,$"he never has them before him for longer than {faced:0.0} s without a blow (longest wait of any kind {longest:0.0} s, being circled)");
    }
    // 11. Pressed against the front of his left boot.
    static IEnumerator Elbow()
    {
        foreach(var (id,safe) in new[]{("Hammer",true),("Sweep",true),("Fault",true),("Rake",false),("Stomp",false),("Piston",true),("Backdraft",false)})
        {
            yield return Ready(id);
            Vector3 Nook(){var f=boss.transform.InverseTransformPoint(boss.Bone("FootL"));return At(f.x,f.z+1.95f);}
            Put(Nook());yield return Wait(2);marks.Clear();float near=99;
            if(!boss.Command(id)){Ok(false,id+" begins");continue;}
            yield return Play(()=>{near=Mathf.Min(near,boss.Nearest);if(!boss.Locked && boss.BeatIndex==0){var n=Nook();if(Flat(n-me.transform.position).magnitude>.25f)Put(n);}});
            int cap=marks.Count(m=>m!="ColossusRing" && m!="ColossusBoots");
            Ok(safe?cap==0:cap==1,$"under the elbow, {id} {(cap==0?"misses":"finds them")} ({string.Join(", ",marks)}, nearest {near:0.00}, stood {Local(me.transform.position):0.0})");
        }
    }
    // 12. However it ends, nothing of his is left behind.
    static IEnumerator Ends()
    {
        // He falls in the middle of a burn, and with a mark on the floor.
        foreach(var (id,at) in new[]{("Rush",1.1f),("Vault",1.4f)})
        {
            yield return Raise();life.Invulnerable=true;yield return Ready(id);var c=Centre(id);Put(At(c.x,c.y));yield return Wait(2);
            Ok(boss.Command(id),id+" begins");yield return Until(()=>boss.BeatTime>=at,4,id);
            said.Clear();boss.Brain.Life.Invulnerable=false;Hurt(99999);yield return null;yield return null;
            Ok(boss.Now==IronColossus.Phase.Fallen && !boss.Burning && RoyalHazard.Count==0 && said.Count==0,$"he falls in a {id}: on the next frame no burn, no mark and no blow is left ({RoyalHazard.Count}, {string.Join(" / ",said)})");
            if(id!="Vault")continue;
            yield return For(6);
            Ok(boss.FireOut && boss.FurnaceGlow<.5f,$"his fire is out ({boss.FurnaceGlow:0.0})");
            var carve=boss.GetComponent<Carvable>();Note($"carve {carve.CanCarve} left {carve.RemainingCarves} dead {boss.Brain.Life.IsDead}");yield return Until(()=>carve.CanCarve,8,"he can be carved");
            Ok(carve.RemainingCarves==1 && boss.Brain.data.harvest.Where(h=>h.guaranteed).Select(h=>h.item.id).OrderBy(x=>x).SequenceEqual(new[]{"hollowdeep.colossus.core","hollowdeep.colossus.heart"}),"he is carved once, and the core and the heart are certain");
            string[] want={"hollowdeep.colossus.core","hollowdeep.colossus.heart","hollowdeep.colossus.plate","hollowdeep.colossus.joint","hollowdeep.colossus.emberstone","hollowdeep.colossus.alloy"};
            Ok(want.All(w=>boss.Brain.data.harvest.Any(h=>h.item && h.item.id==w && h.item.worldPrefab)),"with all six of his spoils");
            int site=world.plan.boss;world.Grow();yield return Wait(3);
            Ok(world.plan.defeated && world.plan.boss==site,"and he stays fallen when the world grows");
        }
        // The party is gone in the middle of a string.
        yield return Raise();life.Invulnerable=true;yield return Ready("Rush");Put(At(2.1f,9));yield return Wait(2);
        Ok(boss.Command("Rush"),"Rush begins");yield return Until(()=>boss.BeatTime>=1.1f,4,"Rush");
        me.enabled=false;yield return For(5);
        Ok(!boss.Burning && RoyalHazard.Count==0 && boss.Act==null,"with nobody left he finishes, vents and stands: nothing burns and nothing is marked");
        me.enabled=true;
        // The world is torn down in the middle of the restart, and in the air.
        foreach(bool restart in new[]{true,false})
        {
            yield return Raise();life.Invulnerable=true;
            if(restart){yield return Awake(1);Health(.49f);yield return Until(()=>boss.BreachTime>2.2f,6,"the silence");}
            else{yield return Ready("Vault");Put(At(.3f,10));yield return Wait(2);Ok(boss.Command("Vault"),"Vault begins");yield return Until(()=>boss.BeatTime>1.4f,4,"in the air");}
            var lights=hall.GetComponentsInChildren<Light>().Where(l=>!l.transform.IsChildOf(boss.transform)).ToArray();
            var rumble=hall.GetComponentsInChildren<AudioSource>().First(a=>a.clip && a.clip.name.StartsWith("FoundryRumble"));
            float low=lights.Sum(l=>l.intensity);
            Object.Destroy(boss.gameObject);yield return Wait(3);
            Ok(RoyalHazard.Count==0 && AudioCuePlayer.Hush==0 && rumble.volume>.4f && Mathf.Abs(rumble.pitch-1)<.01f && (!restart || lights.Sum(l=>l.intensity)>low*2),
                $"torn down {(restart?"in the silence of the restart":"in the air")}: {RoyalHazard.Count} marks, hush {AudioCuePlayer.Hush}, pitch {rumble.pitch:0.00}, sound and light as they were (rumble {rumble.volume:0.00}, light {low:0} to {lights.Sum(l=>l.intensity):0})");
        }
        yield return Raise();
    }
    // 13. A second body, crossing the first's path.
    static IEnumerator Two()
    {
        var o=new GameObject("Second traveller");var cc=o.AddComponent<CharacterController>();cc.height=1.8f;cc.center=Vector3.up*.9f;cc.radius=.3f;
        var other=o.AddComponent<Health>();other.ConfigureState(100000,100000,false);
        PlayerAttack stand=null;try{stand=o.AddComponent<PlayerAttack>();}catch(Exception e){Note("second body: "+e.Message);}
        var theirs=new List<string>();other.Impact+=h=>theirs.Add(h.id);
        void Set(Vector3 at){cc.enabled=false;o.transform.position=Ground(at)+Vector3.up*.05f;cc.enabled=true;Physics.SyncTransforms();}
        Ok(RoyalHazard.Party().Contains(other),"he counts two of them");
        foreach(var id in Cold.Concat(Warm).Where(x=>x!="Fault"))
        {
            var a=Act(id);
            if(boss.Now==IronColossus.Phase.Dormant)Set(hall.TransformPoint(1,0,-10));
            yield return Ready(id);theirs.Clear();
            var c=Centre(id);Put(At(c.x,c.y));Set(At(c.x+.8f,c.y+.3f));yield return Wait(2);
            if(!boss.Command(id)){Ok(false,id+" begins");continue;}
            var quarry=boss.Brain.Target;bool swapped=false,held=true;string strike=null;int mine=-1,yours=-1;
            yield return Play(()=>
            {
                if(strike==null && Main(boss.Beat))strike=boss.Beat.strike;
                if(strike!=null && boss.Beat?.strike!=strike && mine<0){mine=Hits(strike);yours=theirs.Count(x=>x==strike);}
                held&=boss.Brain.Target==quarry;
                // They change places while he winds up, before the lock.
                if(!swapped && boss.BeatTime>.12f){swapped=true;var p=me.transform.position;var q=o.transform.position;Put(q);Set(p);}
            });
            if(mine<0){mine=Hits(strike);yours=theirs.Count(x=>x==strike);}
            Ok(held && mine<=1 && yours<=1 && mine+yours>=1,$"{id} with two crossing: he keeps one quarry, and strikes neither twice ({mine} and {yours})");
        }
        Object.Destroy(o);yield return null;
    }
    // The plates: carried over from the old trials, which described them well.
    static IEnumerator Guards()
    {
        yield return Awake(1);yield return Arm("ArmoryIronShortsword");
        foreach(var (id,stops) in new[]{("Sweep",true),("Rake",true),("Haul",false),("Hook",true),("Crosscut",true),("Backdraft",false)})
        {
            float lands=-1;
            // Once to learn when it lands, once held, once turned as it lands.
            foreach(var way in new[]{"taken","held","turned"})
            {
                yield return Ready(id);var c=Centre(id);Put(At(c.x,c.y));yield return Wait(2);Face();
                for(int i=0;i<60 && way=="turned" && fight.Phase==CombatPhase.Parry;i++)yield return null;
                life.Invulnerable=false;fight.RefillReserves();
                string strike=null;bool raised=false,staggered=false,on=false;int turned0=fight.Deflections,hp0=life.CurrentHealth;float push=0;boss.Brain.posture.Clear();
                if(!boss.Command(id)){Ok(false,id+" begins");continue;}
                yield return Play(()=>
                {
                    if(strike==null && Main(boss.Beat))strike=boss.Beat.strike;
                    if(strike==null)return;
                    bool same=boss.Beat?.strike==strike;
                    if(way=="taken"){if(lands<0 && Hits(strike)>0)lands=boss.BeatTime;return;}
                    if(!raised && same && boss.BeatTime>=lands-(way=="held"?.6f:.09f)){raised=true;Face();fight.Guard(true);}
                    if(fight.Deflections>turned0){push=Mathf.Max(push,boss.Brain.posture.Value);staggered|=boss.Brain.State is HuntState.Stagger or HuntState.Flinch;on|=same && !staggered;}
                });
                fight.Guard(false);int lost=hp0-life.CurrentHealth;
                if(way=="taken"){Ok(lands>0 && lost>0,$"{id} unguarded costs {lost}");continue;}
                if(way=="held")Ok(fight.Deflections==turned0 && lost<Act(id).beats.Where(Main).Select(b=>boss.Brain.data.attacks.First(m=>m.id==b.strike).damage).First(),$"{id} against a held guard costs only {lost}");
                else Ok(fight.Deflections==turned0+1 && lost==0 && push>0 && staggered==stops,$"{id} turned by a perfect guard: nothing lost ({lost}), posture {push:0}, and he {(staggered?"is stopped":"carries on")}");
                Heal();
            }
        }
    }
    static IEnumerator Armour()
    {
        yield return Raise();life.Invulnerable=true;yield return Awake(1);
        void Knock(int plate,int damage,float stagger=0)=>boss.Brain.Life.ReceiveHit(new CombatImpact(me.transform,boss.PlateCentre(plate),"Test","Blunt",damage,stagger,0,null,Vector3.forward,BodyPart.Plate,1));
        float poise=boss.Brain.data.poise;int n=0,drop=0;bool cracked=false,dark=false;Health(1);
        while(!boss.broken[1] && n<14)
        {
            int hp=boss.Brain.Life.CurrentHealth;Knock(1,50);drop=hp-boss.Brain.Life.CurrentHealth;n++;
            if(!boss.broken[1] && boss.cracked[1] && !cracked){cracked=true;dark=boss.FurnaceGlow<.1f;}
            Health(1);yield return Wait(6);
        }
        Ok(cracked && dark && boss.broken[1] && n>2,$"a plate cracks, dark, then breaks off once its own durability is spent ({n} blows of 50 against {boss.plateHealth})");
        Ok(boss.plateWear[0]==0 && boss.plateWear[2]==0 && boss.Brain.data.poise<poise,$"only that plate wears, and without it he staggers more easily (poise {poise:0} to {boss.Brain.data.poise:0})");
        Ok(boss.Shed.Count==1 && boss.Shed[0] && boss.Shed[0].name.StartsWith("hollowdeep.colossus.plate"),"it lies on the floor as hollowsteel, once");
        yield return Awake(2);
        Ok(boss.broken[1] && boss.broken[2] && boss.broken[3] && !boss.broken[0] && boss.Shed.Count==3,$"the restart blows off the two that were left behind and on his shoulder, each dropped once ({boss.Shed.Count})");
        int bonus=boss.CoreBonusHits;Put(At(0,9));yield return Wait(2);Put(At(2.1f,9));Ok(boss.Command("Piston"),"Piston begins");
        yield return Until(()=>boss.Exhausted,4,"he is spent");yield return null;
        boss.Brain.Life.ReceiveHit(new CombatImpact(me.transform,boss.Bone("Core"),"Test","Blunt",40,0,0,null,Vector3.forward,BodyPart.Gap,1));yield return null;
        Ok(boss.CoreBare && boss.CoreBonusHits==bonus+1,$"his open furnace is worth more while he is spent (bare {boss.CoreBare}, spent {boss.Exhausted}, {boss.CoreBonusHits-bonus}, {boss.Beat?.clip} {boss.Brain.State})");
        yield return Play();
    }
    // What a frame of him costs, and what he leaves the collector.
    // His machinery and his fire: what moves by itself holds together, flames stand where they come from and go out, and
    // what the whole of it costs to draw.
    static IEnumerator Works()
    {
        for(int half=1;half<=2;half++)
        {
            yield return Awake(half);life.Invulnerable=true;float gap=0,sunk=0;string worst="";int let=boss.Releases;
            foreach(var id in half==1?new[]{"Hammer","Sweep","Stomp","Haul"}:new[]{"Rush","Piston","Vault","Backdraft"})
            {
                yield return Rest();var c=Centre(id);Put(At(c.x+6,c.y+4));boss.Command(id);float from=Time.time;bool out_=false,stray=false;float reach=0;
                while(Time.time-from<9 && (boss.Act!=null || Time.time-from<.3f))
                {
                    if(boss.StrutGap>gap){gap=boss.StrutGap;worst=$"{id} {Time.time-from:0.00}";}
                    sunk=Mathf.Max(sunk,boss.CollarSunk);if(boss.Burning)reach=Mathf.Max(reach,boss.JetReach);else if(half==1 && !boss.FireOut)stray=true;
                    out_|=boss.transform.Find("Hammer jet").GetComponentsInChildren<Renderer>(true).Any(UnblockableGlow.HasSlot);yield return null;
                }
                Ok(!out_ && !stray,$"{id}: no outline is drawn round a flame, and none burns in the cold half");
                if(half==2)Ok(reach>.8f || boss.Burns==0,$"{id}: the jet comes out at full length ({reach:0.00})");
            }
            Ok(gap<.46f,$"half {half}: every strut stays in its barrel (longest change {gap*100:0}% at {worst})");
            Ok(sunk>.02f && sunk<=.171f,$"half {half}: the collars sink on their springs when a boot lands ({sunk*100:0} cm)");
            if(half==1)continue;
            yield return Rest();yield return For(6);Ok(boss.Releases>let,$"the pressure is let go now and then ({boss.Releases-let})");
            Ok(boss.JetReach<.05f && !boss.FireOut,"between burns the hammer is out and the furnace is not");
            // Full screen, five metres from the furnace, with all of it and without.
            Put(At(0,7));Watch();var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.DefaultHDR);var px=new Texture2D(1,1,TextureFormat.RGBAHalf,false);var cam=me.playerCamera;var keep=cam.targetTexture;
            double Draw(){double best=1e9;for(int r=0;r<3;r++){var w=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<20;i++){cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;px.ReadPixels(new Rect(0,0,1,1),0,0);}best=Math.Min(best,w.Elapsed.TotalMilliseconds/20);}return best;}
            var body=boss.GetComponentsInChildren<Transform>().First(t=>t.name=="Body");
            var fire=boss.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && !r.transform.IsChildOf(body)).ToArray();var lights=boss.GetComponentsInChildren<Light>().Where(l=>l.enabled).ToArray();
            Draw();double all=Draw();foreach(var r in fire)r.enabled=false;double unlit=Draw();foreach(var l in lights)l.enabled=false;double bare=Draw();
            var skin=body.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();foreach(var r in skin)r.enabled=false;double empty=Draw();
            foreach(var r in fire.Concat(skin))r.enabled=true;foreach(var l in lights)l.enabled=true;cam.targetTexture=keep;RenderTexture.active=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(px);
            Note($"a 1080p frame with him filling it: {all:0.00} ms; without flames and smoke {unlit:0.00}; without his lights either {bare:0.00}; without him {empty:0.00}");
            Ok(all-bare<4,$"his fire and lights cost {all-bare:0.00} ms of a 1080p frame on this machine");
        }
    }
    // What is heard, and when: the loudness of each running part and of the music, read off the sources. In real time, for
    // the music keeps to the sound card's clock and not to frames.
    static IEnumerator Real(double seconds){double until=AudioSettings.dspTime+seconds;while(AudioSettings.dspTime<until)yield return null;}
    static IEnumerator Stage(int n,double most)
    {
        var m=boss.Music;double until=AudioSettings.dspTime+most;while(m.Stage!=n && AudioSettings.dspTime<until)yield return null;
        yield return Real(.5);
        var s=m.Sources.FirstOrDefault(a=>a.isPlaying && a.loop && a.volume>0);
        Ok(m.Stage==n && s && s.clip.name.StartsWith("Stage"+n) && m.Sources.Count(a=>a.isPlaying && a.loop)==1,$"stage {n} plays, alone ({m.Playing}, {m.Loudness:0.00})");
    }
    static IEnumerator Sounds()
    {
        string[] parts={"slow engine","fast engine","fire","jet","weights"};string Say(float[] v)=>string.Join(", ",parts.Select((n,i)=>$"{n} {v[i]:0.00}"));
        yield return Raise();yield return For(1);Time.captureFramerate=0;Application.targetFrameRate=60;
        double clock0=AudioSettings.dspTime;yield return new WaitForSecondsRealtime(1);yield return null;Ok(AudioSettings.dspTime>clock0+.5,"the sound card's clock runs in this trial");
        var tune=boss.Music;
        Ok(tune && tune.Whole && boss.GetComponentsInChildren<AudioSource>().Count(a=>a.name.StartsWith("Sound of") && a.clip && a.clip.frequency==48000)==5,"five running sounds and ten pieces of music are there");
        Ok(boss.Running.Sum()==0 && tune.Loudness==0 && tune.Playing=="","asleep he makes no sound, and there is no music");
        Ok(IronColossusMusic.StageOf(1,.5f,false)==1 && IronColossusMusic.StageOf(.83f,.5f,false)==2 && IronColossusMusic.StageOf(.66f,.5f,false)==3 && IronColossusMusic.StageOf(.5f,.5f,true)==4 && IronColossusMusic.StageOf(.35f,.5f,true)==5 && IronColossusMusic.StageOf(.21f,.5f,true)==6
            && IronColossusMusic.StageOf(.89f,.65f,false)==1 && IronColossusMusic.StageOf(.88f,.65f,false)==2 && IronColossusMusic.StageOf(.76f,.65f,false)==3,"his life picks the stage, for the overheated one too");
        Put(hall.TransformPoint(0,0,-8));boss.Wake(life);yield return For(3);Ok(tune.Loudness==0,"none while he gets up");
        yield return Awake(1);boss.Puppet=true;Put(At(0,7));life.Invulnerable=true;yield return For(4);
        var r=boss.Running;Ok(r[0]>.3f && r[1]==0 && r[2]==0 && r[3]==0 && r[4]>0,"first half: "+Say(r));
        yield return Stage(1,1);
        float full=tune.level*AudioCuePlayer.MusicLevel;Ok(Mathf.Abs(tune.Loudness-full*tune.stageLevel[0])<.01f,$"at its own loudness ({tune.Loudness:0.000})");
        // Each change on a bar line, with the engine undisturbed.
        int jumps=boss.Jumps;
        foreach(var (share,to) in new[]{(.8f,2),(.6f,3)})
        {
            Health(share);yield return null;yield return null;Ok(tune.Waiting==to && tune.Stage==to-1,$"at {share:P0} stage {to} waits for the bar");
            yield return Stage(to,6);Ok(tune.OffBar<.0005,$"it came in on a bar line ({tune.OffBar*1000:0.000} ms off)");
            var s=tune.Sources.First(a=>a.isPlaying && a.loop);double slip=(tune.Clock%4-s.timeSamples/(double)s.clip.frequency%4+6)%4-2;Ok(Math.Abs(slip)<.06,$"and the loop is where the count is ({slip*1000:0} ms)");
        }
        Health(.95f);yield return Real(1);Ok(tune.Waiting==0 && tune.Stage==3,"it never goes back");
        yield return Real(4);Ok(boss.Jumps==jumps,$"the engine was not moved by any of it ({boss.Jumps-jumps})");
        // Outside, and back.
        yield return Away(full*tune.stageLevel[2],3);
        // Down, held for a moment, and up.
        Health(.52f);yield return null;Hurt(Mathf.CeilToInt(2600*.03f));yield return Until(()=>boss.Now==IronColossus.Phase.Breaching,8,"the restart begins");
        float loud=0;bool held=false,early=false;double landed=-1,came=-1;float quiet=1,dip=0;
        while(boss.Now==IronColossus.Phase.Breaching)
        {
            float t=boss.BreachTime;if(t>1.4f && t<3.5f)quiet=Mathf.Min(quiet,1-boss.Running.Sum());
            if(t<6.75f){early|=tune.Stage>0;dip=Mathf.Max(dip,tune.Dipped);if(t>.7f)Ok2(ref held,t);}
            if(t>.8f && t<6.7f)loud=Mathf.Max(loud,tune.Loudness);
            if(t>=6.8f && landed<0)landed=AudioSettings.dspTime;if(tune.Stage>=4 && came<0)came=AudioSettings.dspTime;
            if(t>2 && !paused)
            {
                paused=true;var piece=tune.Sources[3];yield return Real(.1);int at=piece.timeSamples;Time.timeScale=0;yield return Real(.3);int a=piece.timeSamples;yield return Real(1);int b=piece.timeSamples;Time.timeScale=1;yield return Real(.3);
                Ok(tune.Playing=="Restart" && a==b && piece.isPlaying && piece.timeSamples>b,$"with the game held, the restart's piece waits too ({at}, {a}, {b}, {piece.timeSamples})");
            }
            yield return null;
        }
        Ok(quiet==1 && loud>.5f*full*tune.restartLevel && !early && dip<.01f,$"on his knees his engine is dead, and only the restart's piece plays ({loud:0.00}, dip {dip:0.0})");
        Ok(came>=0 && Math.Abs(came-landed)<.05,$"stage 4 begins as his boots come down ({(came-landed)*1000:0} ms)");
        yield return Stage(4,2);
        boss.Puppet=true;yield return For(2);r=boss.Running;Ok(r[0]==0 && r[1]>.05f && r[2]>.2f && r[3]<.05f && r[4]>0,"second half: "+Say(r));
        foreach(var id in new[]{"Rush"})
        {
            yield return Rest();var c=Centre(id);Put(At(c.x+6,c.y));boss.Command(id);float with=0,without=0,from=Time.time,deep=0,low=1;
            while(Time.time-from<8 && (boss.Act!=null || Time.time-from<.3f)){if(boss.Burning)with=Mathf.Max(with,boss.Running[3]);else if(boss.FireOut || boss.JetReach<.01f)without=Mathf.Max(without,boss.Running[3]);deep=Mathf.Max(deep,tune.Dipped);low=Mathf.Min(low,tune.Loudness);yield return null;}
            Ok(with>.6f,$"the jet is heard while it burns ({with:0.00}, {without:0.00} with no flame)");
            Ok(deep>.95f*tune.warning.depth && low<full*tune.stageLevel[3]*Mathf.Pow(10,-.9f*tune.warning.depth/20),$"the music steps back for his warning and his blow ({deep:0.0} dB, down to {low:0.00})");
            yield return Rest();yield return Real(2);Ok(tune.Dipped<.01f || boss.Releases>0 && tune.Dipped<=tune.open.depth+.01f,$"and comes back ({tune.Dipped:0.0} dB)");
        }
        int missed=boss.Misses;yield return For(14);Ok(boss.Misses>missed,$"the engine misses now and then ({boss.Misses-missed} in 14 s)");
        jumps=boss.Jumps;Ok(tune.Stage==4,"stage 4 stays while his life does");
        Health(.3f);yield return Stage(5,4);Ok(tune.OffBar<.0005,$"on a bar line ({tune.OffBar*1000:0.000} ms off)");
        Health(.15f);yield return Stage(6,4);Ok(tune.OffBar<.0005,$"on a bar line ({tune.OffBar*1000:0.000} ms off)");
        yield return Real(6.5);Ok(boss.Jumps==jumps,$"the engine was not moved by any of it ({boss.Jumps-jumps})");
        yield return Away(full,6);
        // Settings: the music slider.
        float slider=AudioCuePlayer.MusicLevel;AudioCuePlayer.MusicLevel=.5f;yield return null;yield return null;float half=tune.Loudness*Mathf.Pow(10,tune.Dipped/20);AudioCuePlayer.MusicLevel=slider;Ok(Mathf.Abs(half-.5f*tune.level)<.02f,$"the music slider is followed ({half:0.00})");
        Hurt(99999);yield return Real(1);Ok(tune.Playing=="Death" && tune.Sources.Count(a=>a.isPlaying)==1,$"dead: his last piece, and nothing else ({tune.Playing}; {string.Join(", ",tune.Sources.Where(a=>a.isPlaying).Select(a=>$"{a.clip.name} {a.volume:0.00} at {a.time:0.0}"))}; {boss.Now})");
        yield return Real(4.5);Ok(boss.Running.Sum()==0,$"his engine is silent ({Say(boss.Running)})");
        yield return Real(10);Ok(tune.Loudness==0 && tune.Playing=="" && !tune.Sources.Any(a=>a.isPlaying),"and then no music at all");
        // Again: a change that was waiting when he fell to his knees never comes; and a great loss of life skips a stage.
        yield return Raise();Time.captureFramerate=0;yield return null;Ok(!tune && Object.FindObjectsByType<IronColossusMusic>(FindObjectsSortMode.None).Length==1 && boss.Music.Loudness==0,"a new hall is silent, and nothing is left of the last one");
        tune=boss.Music;yield return Awake(1);life.Invulnerable=true;Put(At(0,7));yield return Stage(1,1);
        Health(.8f);yield return null;yield return null;bool waited=tune.Waiting==2;Health(.505f);yield return null;yield return null;int then=tune.Waiting;Hurt(60);
        yield return Until(()=>boss.Now==IronColossus.Phase.Breaching,8,"the restart begins");yield return null;yield return null;
        Ok(waited && then==3 && tune.Waiting==0 && tune.Stage==0,$"what comes in at the bar is where he is by then ({then}), and the restart cancels it");
        yield return Real(1.2);Ok(tune.Playing=="Restart" && !tune.Sources.Any(a=>a.loop && a.isPlaying),"only the restart's piece is left");
        yield return Until(()=>boss.Now==IronColossus.Phase.Uncontained,10,"up again");yield return Stage(4,2);
        Health(.15f);yield return Stage(6,4);Ok(tune.Changes==1,"a great loss of life goes straight to the last stage");
        // The player falls: no music under the end of the expedition.
        life.Invulnerable=false;life.ConfigureState(100000,0,false);yield return Real(1.5);Ok(life.IsDead && tune.Loudness==0,$"the player is dead: no music ({tune.Loudness:0.00})");
        Application.targetFrameRate=-1;
    }
    static bool paused;
    static void Ok2(ref bool seen,float t){if(seen)return;seen=true;Ok(boss.Music.Playing=="Restart" && boss.Music.Sources.Count(a=>a.isPlaying)==1,$"the stage is gone {t:0.0} s after he falls");}
    static IEnumerator Away(float full,int stage)
    {
        var tune=boss.Music;var bag=me.GetComponent<Inventory>();
        var stone=Resources.Load<ItemDefinition>("Loadout/PassageStone");
        bag.items.Add(stone.Create());int spent=boss.WritsSpent;var from=me.transform.position;
        Put(hall.TransformPoint(0,0,-world.plan.rooms[world.plan.boss].length/2-6));yield return Real(2);
        Ok(boss.WritsSpent==spent+1 && !world.InHall(me.transform.position,-2),"out of the hall by a Passage Stone");
        Ok(tune.Loudness==0 && tune.Stage>=stage,$"outside there is no music ({tune.Loudness:0.00})");
        Put(from);yield return Real(1.5);Ok(tune.Stage==stage && tune.Loudness*Mathf.Pow(10,tune.Dipped/20)>.95f*full,$"back inside, the stage he is in ({tune.Playing}, {tune.Loudness:0.00})");
    }
    // Everything that is heard in a real fight, written down so that it can be put together again and measured
    // (Art/Sound/ColossusMusic/fightmix.py): each cue as it was played, and every frame how loud the running parts were.
    static IEnumerator Mix()
    {
        var w=new System.Text.StringBuilder();var inv=System.Globalization.CultureInfo.InvariantCulture;double t0=0;
        void Heard(string key,Bus bus,AudioSource s)=>w.AppendLine(string.Format(inv,"E {0:0.0000} {1} {2} {3:0.0000} {4:0.0000} {5:0.00} {6} {7} {8}",AudioSettings.dspTime-t0,key,s.clip.name,s.volume,s.pitch,Vector3.Distance(s.transform.position,me.playerCamera.transform.position),s.spatialBlend>0?1:0,bus,boss.Act?.id??"-"));
        foreach(var cue in new[]{"ColossusWhine","ColossusImpact","ColossusSteam","ColossusStep","Warning"})foreach(var c in Resources.LoadAll<AudioClip>("Resonance").Where(c=>c.name.StartsWith(cue+"_"))){var d=new float[c.samples*c.channels];c.GetData(d,0);w.AppendLine(string.Format(inv,"P {0} {1:0.0000}",c.name,d.Max(Mathf.Abs)));}
        yield return Raise();Application.targetFrameRate=60;
        foreach(var (half,share) in new[]{(1,.95f),(1,.75f),(1,.58f),(2,.45f),(2,.3f),(2,.15f)})
        {
            yield return Awake(half);Time.captureFramerate=0;life.Invulnerable=true;Health(share);boss.Brain.Life.Invulnerable=true;Put(At(0,5));
            int want=IronColossusMusic.StageOf(share,boss.breachAt,half==2);yield return Stage(want,8);
            t0=AudioSettings.dspTime;w.AppendLine("S "+want);boss.Puppet=false;AudioCuePlayer.Played+=Heard;
            var loops=boss.GetComponentsInChildren<AudioSource>().Where(a=>a.name.StartsWith("Sound of")).Concat(boss.Music.Sources).ToArray();float turn=0;var goal=me.transform.position;boss.Restarted();
            while(AudioSettings.dspTime-t0<double.Parse(Arg("-mix","40"),inv))
            {
                // Someone fighting him: close, at his side, or away down the hall, always facing him.
                boss.Brain.posture.Clear();
                if(Time.time>turn)
                {
                    turn=Time.time+R(1.2f,3.5f);goal=Ground(boss.transform.position+Quaternion.Euler(0,R(-120,120),0)*boss.transform.forward*(R(0,1)<.6f?R(3,6):R(6,12)));
                    var l=hall.InverseTransformPoint(goal);l.x=Mathf.Clamp(l.x,-9,9);l.z=Mathf.Clamp(l.z,-24,20);goal=hall.TransformPoint(l);
                }
                var to=Flat(goal-me.transform.position);if(to.magnitude>.3f)me.GetComponent<CharacterController>().Move(to.normalized*Mathf.Min(to.magnitude,4.2f*Time.deltaTime)+Vector3.down*2*Time.deltaTime);
                Face();
                w.Append(string.Format(inv,"F {0:0.0000}",AudioSettings.dspTime-t0));
                foreach(var s in loops)w.Append(string.Format(inv," {0}|{1:0.0000}|{2}|{3:0.00}|{4:0.000}",s.clip?s.clip.name:"-",s.isPlaying?s.volume:0,s.timeSamples,s.spatialBlend>0?Vector3.Distance(s.transform.position,me.playerCamera.transform.position):0,s.pitch));
                w.AppendLine();yield return null;
            }
            AudioCuePlayer.Played-=Heard;boss.Puppet=true;boss.Brain.Life.Invulnerable=false;
        }
        System.IO.Directory.CreateDirectory("Logs/Combat/Colossus");System.IO.File.WriteAllText("Logs/Combat/Colossus/mix.txt",w.ToString());Application.targetFrameRate=-1;
        Ok(w.Length>1000,"the fight is written down");
    }
    static float R(float a,float b)=>UnityEngine.Random.Range(a,b);
    static IEnumerator Cost()
    {
        life.Invulnerable=true;
        foreach(int phase in new[]{1,2})
        {
            yield return Awake(phase);Put(At(0,8));boss.Puppet=false;yield return For(3);
            var clock=new System.Diagnostics.Stopwatch();var step=typeof(IronColossus).GetMethod("Update",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            var late=typeof(IronColossus).GetMethod("LateUpdate",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            double all=0,worst=0;int n=0;
            for(float t=0;t<20;t+=Time.deltaTime)
            {
                boss.enabled=false;yield return null;boss.enabled=true;
                clock.Restart();step.Invoke(boss,null);late?.Invoke(boss,null);clock.Stop();double ms=clock.Elapsed.TotalMilliseconds;all+=ms;worst=Math.Max(worst,ms);n++;
                boss.enabled=false;
            }
            boss.enabled=true;boss.Puppet=true;
            Ok(all/n<1,$"half {phase}: his own scripts take {all/n:0.000} ms a frame on this machine (worst {worst:0.0})");
        }
    }
}
