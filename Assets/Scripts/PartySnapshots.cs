using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class DungeonParty
{
    [Serializable] class Item
    {
        public string key,label;
        public int count,value;
        public float weight,wear;
        public bool worn,away;
        public Item(LootItemData d)
        {
            key=d.definition?d.definition.name:"";label=d.itemName;
            count=d.quantity;value=d.value;weight=d.weight;worn=d.equipped;away=d.sheathed;wear=d.wear;
        }
        public LootItemData Read(Dictionary<string,ItemDefinition> defs)
        {
            defs.TryGetValue(key??"",out var def);
            return new LootItemData(label,value,weight){definition=def,quantity=count,equipped=worn,sheathed=away,wear=wear};
        }
    }
    [Serializable] class Actor
    {
        public int id,warp,hp,max,gold,revision,combo,sequence,hits,parries,slips,saidCount,seat,wrote;
        public float charge;
        public Vector3 pos,velocity;
        public float yaw,low,slide,pitch,t,blend,extra,bonus,energy,strain,mana,manaMax;
        public bool floor,strike,rush;
        public CombatPhase phase;
        public GuardSector sector;
        public bool broken;
        public string pose,move,said;
        public Item[] items;
    }
    [Serializable] class Entity
    {
        public int id,hp,max,target;
        public Vector3 pos;
        public Quaternion rot;
        public string monster,clip,state;
        public float progress,posture,limit,carve;
        public Item item;
    }
    [Serializable] internal class Sound
    {
        public string cue;
        // A spectacle to draw rather than a sound to play: see RoyalHazard.Replay.
        public string fx;
        public Vector3 pos;
        public Bus bus;
        public float gain;
        public int id;
    }
    [Serializable] class Snapshot
    {
        public int you,epoch,tick,cycle,day,quota,goal;
        public string error,scene,roster,plan,reward;
        // The player id behind each roster line, in order.
        public int[] members;
        public GuildStationStockState[] stock;
        public bool loading,open,awake,dead;
        public float echo;
        public Actor[] players;
        public Entity[] entities;
        public Sound[] sounds;
    }
    int eventId,confirmed,parried,slipped,heard;
    readonly List<Sound> events=new();
    // Boss marks and hazards, drawn on guests without their damage.
    public static void Spectacle(string fx)
    {
        if(!Host || live.peers.Count==0 || live.events.Count>=64)return;
        live.events.Add(new Sound{cue="",fx=fx,id=++live.eventId});
    }
    public static void Broadcast(string key,Vector3 pos,Bus bus,float gain)
    {
        if(bus==Bus.Movement || bus==Bus.Footfalls || !Host || live.peers.Count==0 || bus==Bus.UI || bus==Bus.Ambience || live.events.Count>=64)return;
        live.events.Add(new Sound{cue=key,pos=pos,bus=bus,gain=gain,id=++live.eventId});
    }
    void PlayEvents(Snapshot s)
    {
        foreach(var e in s.sounds)
        {
            eventId=e.id;
            if(!string.IsNullOrEmpty(e.fx)){RoyalHazard.Replay(e.fx);continue;}
            if((e.pos-local.transform.position).sqrMagnitude<.5f && (e.bus==Bus.Footfalls || e.bus==Bus.Movement))continue;
            AudioCuePlayer.Play(e.cue,e.pos,e.bus,e.gain);
            if(e.cue=="Fracture")HuntCue.Burst(e.pos,new Color(1,.67f,.12f),13);
        }
    }
    Actor PlayerState(PlayerAttack player,NetworkTraveller p)
    {
        var hp=player.GetComponent<Health>();
        var bag=player.GetComponent<Inventory>();
        var cc=player.GetComponent<CharacterController>();
        var c=player.GetComponent<CombatController>();
        var motor=player.GetComponent<StarterAssets.FirstPersonController>();
        player.TryGetComponent<CampfireSeat>(out var sitting);
        return new Actor{seat=sitting?sitting.Index+1:0,wrote=sitting?sitting.Wrote:0,id=p?p.slot:0,warp=p?p.teleport:0,pos=player.transform.position,
            yaw=player.transform.eulerAngles.y,velocity=p?p.velocity:cc.velocity,floor=p?p.grounded:cc.isGrounded,
            low=p?p.low:motor?motor.Posture:0,slide=p?p.slide:motor?motor.SlideBlend:0,
            hp=hp.CurrentHealth,max=hp.maxHealth,gold=bag.gold,bonus=bag.bonusMaxWeight,revision=bag.Revision,
            items=bag.items.Select(x=>new Item(x)).ToArray(),phase=c.Phase,sector=c.Sector,broken=c.Broken,combo=c.ComboIndex,energy=c.Stamina,strain=c.Posture,mana=c.Mana,manaMax=c.MaxMana,
            strike=c.Attack!=null,move=c.MoveId,rush=c.Momentum>0 || c.Rushing,t=c.Progress,blend=c.Blend,extra=c.ExtraTime,pose=c.ExtraPose,pitch=c.Pitch,sequence=c.Sequence,hits=c.Confirmed,parries=c.Deflections,slips=c.PerfectDodges,charge=c.ChargeShown,said=p?p.said:"",saidCount=p?p.saidCount:0};
    }
    Entity Beast(Transform t,string key,Health hp,EnemyPosture posture,MonsterMotion motion,string state,Health target)
    {
        var carver=t.GetComponent<Carvable>();
        return new Entity{id=t.gameObject.GetInstanceID(),pos=t.position,rot=t.rotation,monster=key,
            hp=hp.CurrentHealth,max=hp.maxHealth,posture=posture.Value,limit=posture.maximum,
            target=target?target.GetComponent<NetworkTraveller>()?.slot??0:-1,state=state,
            clip=motion?.Clip,progress=motion?.Sample??0,carve=carver && carver.CanCarve?carver.Progress:-1};
    }
    Snapshot Capture()
    {
        var run=RunManager.Instance;
        var w=KistaWorld.Live;
        var players=new List<Actor>{PlayerState(local,null)};
        if(local.playerCamera && !(local.GetComponent<ThirdPersonAnimationTest>()?.IsThirdPerson??false))
            eyeHeight=Mathf.Clamp(local.playerCamera.transform.position.y-local.transform.position.y+
                (local.GetComponent<StarterAssets.FirstPersonController>()?.EyeDrop??0),1.2f,1.8f);
        foreach(var p in peers)if(p.pawn)players.Add(PlayerState(p.pawn.GetComponent<PlayerAttack>(),p.pawn));
        var entities=new List<Entity>();
        foreach(var b in FindObjectsByType<MonsterBrain>())
            if((b.enabled || CathedralEcology.Shown(b)) && b.data && !b.TryGetComponent<SeaBishop>(out _))entities.Add(Beast(b.transform,b.data.name,b.Life,b.posture,b.Motion,b.TryGetComponent<VigilSaint>(out var vigil)?vigil.Wire:b.State.ToString(),b.Target));
        // The Sea Bishop is one life in two bodies: a guest is shown each as a thing of its own.
        if(SeaBishop.Live)foreach(var (body,kind,move,how) in SeaBishop.Live.Bodies())
        {
            var b=SeaBishop.Live.Brain;var e=Beast(body,kind,b.Life,b.posture,move,how,b.Target);var carver=b.GetComponent<Carvable>();
            if(how!=SeaBishop.Hornless && carver && carver.CanCarve)e.carve=carver.Progress;
            entities.Add(e);
        }
        if(w && w.King)
        {
            var k=w.King;
            entities.Add(Beast(k.transform,"@king",k.Life,k.posture,k.Motion,k.Wire,null));
        }
        foreach(var x in FindObjectsByType<LootItem>())
            if(!x.Claimed)entities.Add(new Entity{id=x.gameObject.GetInstanceID(),pos=x.transform.position,rot=x.transform.rotation,item=new Item(x.GetData()),
                // For a thing on the floor this field says whether it is burning.
                hp=x.TryGetComponent<LightSource>(out var glow) && glow.Lit?1:0});
        return new Snapshot{epoch=epoch,scene=scene,tick=++serial,roster=Members(),members=MemberIds(),loading=frozen,cycle=run.cycleNumber,
            day=run.currentDay,quota=run.CurrentQuotaValue,goal=run.quotaTarget,stock=run.PartyStock,reward=run.RewardToken,
            open=w && w.GateOpen,awake=w && w.plan.awake,dead=w && w.plan.defeated,
            players=players.ToArray(),entities=entities.ToArray(),sounds=events.ToArray()};
    }

    class Copy
    {
        public GameObject obj;
        public MonsterMotion motion;
        public Entity state;
        // A statue that may come apart, and the fire in what is inside.
        public VigilSaint saint;
        public LavaGlow fire;
        // The Unbound light on a guest's copy of the King.
        public GameObject glow;
        public List<GameObject> seams;
    }
    readonly Dictionary<int,Copy> objects=new();
    readonly Dictionary<int,int> versions=new();
    readonly Dictionary<string,ItemDefinition> defs=new();
    readonly Dictionary<string,MonsterDefinition> creatures=new();
    void ClearWorld()
    {
        objects.Clear();versions.Clear();
        events.Clear();commands.Clear();
    }
    void Apply(Snapshot s)
    {
        if(KistaWorld.Live)foreach(var d in KistaWorld.Live.biomeResidents)creatures[d.name]=d;
        if(defs.Count==0)
        {
            foreach(var d in Resources.LoadAll<ItemDefinition>(""))defs[d.name]=d;
            foreach(var d in Resources.LoadAll<MonsterDefinition>(""))creatures[d.name]=d;
            creatures["@king"]=Resources.Load<MonsterDefinition>("Kista/Regent");

        }
        serial=s.tick;
        RunManager.Instance.PartyProgress(s.cycle,s.day,s.quota,s.goal,s.stock);
        // Each machine keeps its own character: a guest takes the campaign reward here, once per campaign token.
        // A campaign that was already over when this guest joined is not theirs.
        staleReward??=s.reward??"";
        if(!string.IsNullOrEmpty(s.reward) && s.reward!=staleReward && CharacterSkills.AwardCampaign(s.reward,CharacterProgress.CampaignReward,out var earned)){RewardNotice=earned;rewardUntil=Time.unscaledTime+9;AudioCuePlayer.UI("Confirm");}
        if(KistaWorld.Live)
        {
            KistaWorld.Live.GateOpen=s.open;
            KistaWorld.Live.plan.awake=s.awake;KistaWorld.Live.plan.defeated=s.dead;
        }
        foreach(var id in replicas.Keys.Where(id=>!s.players.Any(a=>a.id==id)).ToArray())
        {
            Destroy(replicas[id].gameObject);replicas.Remove(id);versions.Remove(id);
        }
        foreach(var a in s.players)
        {
            GameObject obj=local.gameObject;
            if(a.id==own)
            {
                float slack=local.GetComponent<CombatController>().Slack;
                if(teleport!=a.warp || !(local.TryGetComponent<CampfireSeat>(out var sat) && sat.Busy) && (a.pos-local.transform.position).sqrMagnitude>slack*slack)
                {
                    var cc=local.GetComponent<CharacterController>();
                    bool active=cc.enabled;cc.enabled=false;local.transform.position=a.pos;
                    if(teleport!=a.warp)local.transform.rotation=Quaternion.Euler(0,a.yaw,0);
                    cc.enabled=active;teleport=a.warp;
                }
                if(versions.ContainsKey(a.id))
                {
                    if(a.hits>confirmed){CombatFeedbackUI.ShowHitMarker();local.GetComponent<CombatController>().Stop(CombatTuning.Live.stopLight);}
                    if(a.parries>parried)HuntCue.Ring(local.transform.position+Vector3.up+local.transform.forward,local.GetComponent<Inventory>().ActiveWeapon);
                }
                if(versions.ContainsKey(a.id) && a.slips>slipped)local.GetComponent<CombatController>().Notice("Perfect dodge");
                // What the host said to this player about their last order (a refused cast, a purchase).
                if(versions.ContainsKey(a.id) && a.saidCount!=heard && !string.IsNullOrEmpty(a.said))
                {
                    var lines=a.said.Split('\n');
                    int fresh=a.saidCount>heard?a.saidCount-heard:lines.Length;
                    for(int k=Mathf.Max(0,lines.Length-fresh);k<lines.Length;k++)Heard(lines[k]);
                }
                heard=a.saidCount;
                confirmed=a.hits;parried=a.parries;slipped=a.slips;
                revision=a.revision;
            }
            else
            {
                if(!replicas.TryGetValue(a.id,out var p))replicas[a.id]=p=NetworkTraveller.Spawn(a.id,local,a.pos);
                obj=p.gameObject;p.goal=a.pos;p.yaw=a.yaw;p.velocity=a.velocity;p.grounded=a.floor;
                p.Stance(a.low,a.slide);p.skidTime=a.slide>0?p.skidTime+.05f:0;
            }
            var bag=obj.GetComponent<Inventory>();
            bag.persistRun=false;
            if(!versions.TryGetValue(a.id,out var prev) || prev!=a.revision || bag.gold!=a.gold || bag.bonusMaxWeight!=a.bonus)
            {
                bag.LoadSnapshot(a.items.Select(i=>i.Read(defs)).ToList(),a.gold,a.bonus);
                versions[a.id]=a.revision;
            }
            CampfireSeat.Told(obj.GetComponent<PlayerAttack>(),a.seat,a.wrote);
            obj.GetComponent<Health>().Replica(a.max,a.hp);
            obj.GetComponent<CombatController>().ReceiveReserves(a.energy,a.strain,a.broken,a.sector);
            obj.GetComponent<CombatController>().ReceiveMana(a.mana,a.manaMax);
            obj.GetComponent<CombatController>().Replica(a.phase,a.strike,a.rush,a.combo,a.t,a.pitch,a.blend,a.pose,a.extra,a.sequence,a.move,a.charge);
        }
        var keep=new HashSet<int>();
        foreach(var e in s.entities)
        {
            keep.Add(e.id);
            // The same life in another body: the statue is gone, and what was in it stands there.
            if(objects.TryGetValue(e.id,out var former) && former.obj && former.motion!=null && former.state.monster!=e.monster && !string.IsNullOrEmpty(e.monster)){Destroy(former.obj);objects.Remove(e.id);}
            if(!objects.TryGetValue(e.id,out var x) || !x.obj)
            {
                x=new Copy();
                if(!string.IsNullOrEmpty(e.monster))
                {
                    if(!creatures.TryGetValue(e.monster,out var d) || !d){Debug.LogError("Missing party monster "+e.monster);continue;}
                    x.obj=Instantiate(d.prefab,e.pos,e.rot);
                    var b=x.obj.GetComponent<MonsterBrain>();
                    if(b)b.enabled=false;
                    x.motion=new MonsterMotion(b?b.visual:x.obj,d);
                    if(b && b.visual && b.visual.TryGetComponent<TideSway>(out var sway))sway.Bind(b.visual);
                    x.obj.TryGetComponent(out x.saint);if(b && b.visual)b.visual.TryGetComponent(out x.fire);
                }
                else
                {
                    var item=e.item.Read(defs);
                    var prefab=item.definition?item.definition.worldPrefab:local.GetComponent<Inventory>().lootPrefab;
                    if(!prefab)continue;
                    x.obj=Instantiate(prefab,e.pos,e.rot);
                    if(x.obj.TryGetComponent<Rigidbody>(out var rb))rb.isKinematic=true;
                }
                objects[e.id]=x;
            }
            x.state=e;
            if(x.motion==null)
            {
                x.obj.GetComponent<LootItem>().SetData(e.item.Read(defs));
                if(x.obj.TryGetComponent<LightSource>(out var glow))glow.Set(e.hp==1);
            }
        }
        foreach(var id in objects.Keys.Where(i=>!keep.Contains(i)).ToArray())
        {Destroy(objects[id].obj);objects.Remove(id);}
    }
    void LateUpdate()
    {
        if(!Guest)return;
        foreach(var x in objects.Values)
        {
            if(!x.obj)continue;
            var t=x.obj.transform;var e=x.state;
            float ease=1-Mathf.Exp(-23*Time.deltaTime);
            t.position=Vector3.Lerp(t.position,e.pos,ease);
            t.rotation=Quaternion.Slerp(t.rotation,e.rot,ease);
            if(!string.IsNullOrEmpty(e.clip))x.motion?.Play(e.clip,e.progress);
            if(x.saint)x.saint.Mirror(e.state,e.clip);
            if(x.fire){if(e.hp<=0)x.fire.Die(4.5f);else x.fire.Flare=Mathf.MoveTowards(x.fire.Flare,e.clip!=null && e.clip.StartsWith("Immured")?.8f:.1f,Time.deltaTime*4);}
            if(e.monster=="@king")DressKing(x);
            if(e.monster=="Crab")SeaBishop.Unhorn(x.motion,e.state==SeaBishop.Hornless);
        }
    }
    void Meters()
    {
        if(!Guest || !local.playerCamera)return;
        foreach(var x in objects.Values)
        {
            if(x.motion==null || !x.obj || (x.state.pos-local.transform.position).sqrMagnitude>144)continue;
            var e=x.state;
            var screen=local.playerCamera.WorldToScreenPoint(e.pos+Vector3.up*1.9f);
            if(screen.z<=0)continue;
            var r=new Rect(screen.x-85,Screen.height-screen.y,170,27);
            if(e.hp>0){if(e.monster!="@king" && e.state!=SeaBishop.Hornless)GUI.Box(r,$"{e.hp}/{e.max}   |   {e.posture:0}/{e.limit:0}");}
            else if(e.carve>=0)GUI.Box(r,$"Hold {ControlBindings.Label(ControlAction.Use)}   {e.carve:P0}");
        }
    }
}
