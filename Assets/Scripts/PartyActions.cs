using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class DungeonParty
{
    [Serializable] class Command
    {
        public string action;
        public int a,b,c,d,revision;
    }
    [Serializable] class InputFrame
    {
        public int hello,epoch,warp,preset;
        public string name;
        public float clock,yaw,pitch,low,slide;
        public bool ready,loading,hold,guard,sprinting;
        public int[] stats,kit;
        public GuardSector sector;
        public Vector3 pos;
        public Command[] actions;
    }
    readonly List<Command> commands=new();
    int teleport,revision;

    public static bool Order(string key,int a=0,int b=0,int c=0,int d=0)
    {
        if(!Guest || live.commands.Count>=10 || live.frozen)return false;
        live.commands.Add(new Command{action=key,a=a,b=b,c=c,d=d,revision=live.revision});
        return true;
    }
    public static void Controls(PlayerAttack player)
    {
        var combat=player.GetComponent<CombatController>();
        if(GameKeys.MouseUp(0))Order("up",(int)combat.ReadDirection());
        if(combat.MenuOpen || Menu)return;
        
        if(ControlBindings.Down(ControlAction.Dodge))
        {
            var stick=player.GetComponent<StarterAssets.StarterAssetsInputs>()?.move??Vector2.zero;
            // Heading in whole degrees, clockwise from straight ahead; 360 means no direction was held.
            if(combat.PredictDodge(stick))
                Order("dodge",stick.sqrMagnitude<.04f?360:Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(stick.x,stick.y)*Mathf.Rad2Deg,360)));
        }
        if(ControlBindings.Down(ControlAction.Finish))Order("finish");
        bool winding=combat.Attack!=null && combat.Progress<combat.Attack.Commit;
        if(ControlBindings.Down(ControlAction.Feint) && winding)Order("feint");
        else if(ControlBindings.Down(ControlAction.Draw) && !(ControlBindings.FeintSharesDraw && ControlBindings.DrawWaits(combat.Phase,9)))Order("draw");
        if(ControlBindings.Down(ControlAction.Drop))Order("last");
        if(ControlBindings.Down(ControlAction.Use) && !BodyPanel.TryOpen(player))Order("use");
        if(ControlBindings.Down(ControlAction.PickUp) && player.TryGetCenterHit(out var hit))
        {
            var item=hit.collider.GetComponentInParent<LootItem>();
            if(item)foreach(var pair in live.objects)
                if(pair.Value.obj==item.gameObject){Order("take",pair.Key);break;}
        }
        if(GameKeys.MouseDown(0))Order("down",(int)combat.ReadDirection());
    }
#if DEVELOPMENT_BUILD
    float testGuardUntil;
    int rehearsalCasts;
    bool RehearsingGuard=>Now<testGuardUntil;
#else
    bool RehearsingGuard=>false;
#endif
    InputFrame MakeInput()
    {
        SendPendingKit();
        var motor=local.GetComponent<StarterAssets.FirstPersonController>();
        bool active=!menu && !local.GetComponent<CombatController>().MenuOpen;
        return new InputFrame{epoch=epoch,ready=ready,preset=(int)CharacterSkills.Preset,clock=Now,loading=frozen,warp=teleport,
            pos=local.transform.position,yaw=local.transform.eulerAngles.y,
            pitch=local.playerCamera?Mathf.DeltaAngle(0,local.playerCamera.transform.eulerAngles.x):0,
            low=motor?motor.Posture:0,slide=motor?motor.SlideBlend:0,
            guard=active && (ControlBindings.Held(ControlAction.Guard) || RehearsingGuard),
            sprinting=active && local.GetComponent<StarterAssets.StarterAssetsInputs>().sprint,
            sector=local.GetComponent<CombatController>().ReadGuard(),hold=active && ControlBindings.Held(ControlAction.Use),actions=commands.ToArray(),
            stats=Enumerable.Range(0,CharacterStats.Count).Select(CharacterProgress.Allocated).ToArray(),
            kit=Enumerable.Range(0,CharacterSkills.Slots).Select(i=>{var a=AbilityLibrary.Get(CharacterSkills.Slot(i));return a==null?-1:AbilityCaster.IndexOf(a);}).ToArray()};
    }
    void Drive(PartyLink link,InputFrame f)
    {
        var p=link.pawn;
        if(p.life.IsDead || p.teleport!=f.warp)return;
        var delta=f.pos-p.transform.position;
        if(!float.IsFinite(delta.sqrMagnitude+f.yaw+f.pitch+f.low+f.slide))throw new FormatException();
        float dt=Mathf.Clamp(Time.time-p.lastMove,0,.25f);
        p.lastMove=Time.time;
        p.credit=Mathf.Min(1.8f,p.credit+dt*10);
        p.yaw=f.yaw;p.pitch=Mathf.Clamp(f.pitch,-85,85);
        p.Stance(f.low,f.slide);
        p.skidTime=p.slide>0?p.skidTime+dt:0;
        p.transform.rotation=Quaternion.Euler(0,p.yaw,0);
        // A guest sitting at the camp fire is kept on the seat the host gave them.
        if(p.TryGetComponent<CampfireSeat>(out var sitting) && sitting.Busy){p.velocity=Vector3.zero;p.grounded=true;p.holding=false;return;}
        var before=p.transform.position;
        var move=Vector3.ClampMagnitude(delta,p.credit);
        float load=p.bag.currentWeight/Mathf.Max(1,p.bag.MaxWeight);
        float walk=load<.4f?4:load<.75f?2.8f:1.6f;
        bool running=f.sprinting && p.fight.CanSprint && p.slide<=0 && p.low<=0 &&
            (p.fight.Movement>=1 || p.fight.Rushing);
        float top=running?(load<.4f?6:load<.75f?4:2.2f):walk;
        if(p.fight.Rushing)top*=p.fight.Movement;
        // A quickstep the host accepted may move as fast as the step itself, and no faster.
        top=Mathf.Max(top,p.fight.DodgeSpeed);
        if(p.slide<=0)
            move=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(move,Vector3.up),top*dt)+Vector3.up*move.y;
        p.credit-=move.magnitude;
        p.motor.Move(move+p.fight.ConsumeImpulse(dt));
        if(dt>.001f)p.velocity=(p.transform.position-before)/dt;
        // A pawn is carried by its owner's reported position and has no gravity of its own, so its controller
        // rarely reports ground contact. Probe the floor instead; otherwise a standing guest counts as falling.
        p.grounded=Footed(p);
        p.fight.MeasureMotion(p.velocity,running,p.grounded,dt);
        if(p.fight.Fallen(out var solid))
        {
            p.motor.enabled=false;p.transform.position=solid;p.motor.enabled=true;
            p.velocity=Vector3.zero;p.teleport++;
        }
        if(dt>0 && p.grounded && p.slide<=0 && Vector3.ProjectOnPlane(p.velocity,Vector3.up).magnitude>walk+.05f)
            p.fight.SprintStep(dt);
        if(CharacterStats.Valid(f.stats))
        {
            if(!p.TryGetComponent<CharacterStats>(out var stats))stats=p.gameObject.AddComponent<CharacterStats>();
            stats.Report(f.stats);
        }
        // The loadout is fixed at the dungeon door, as it is for the player's own menu: later claims are ignored until the party is out.
        if(f.kit!=null && f.kit.Length==CharacterSkills.Slots && (p.kit==null || scene!=Dungeon))p.kit=f.kit;
        p.holding=f.hold;
        p.fight.SetGuardInput(f.guard && p.low<.01f && p.slide<.05f && (uint)f.sector<=(uint)GuardSector.Low,f.sector);
        if(f.actions!=null && f.actions.Length<=10)
            foreach(var op in f.actions)Execute(p,op);
        if(!p.holding || !p.fight.CanInteract || !p.door || !p.door.CanUse ||
            (p.transform.position-p.door.transform.position).sqrMagnitude>16)p.door=null;
        if(p.door && Time.time-p.doorStart>=p.door.HoldDuration)
        {
            p.door.Use(p.gameObject);p.door=null;p.teleport++;
        }
    }
    static readonly RaycastHit[] underfoot=new RaycastHit[8];
    static bool Footed(NetworkTraveller p)
    {
        if(p.motor.isGrounded)return true;
        float r=p.motor.radius*.9f;
        int n=Physics.SphereCastNonAlloc(p.transform.position+Vector3.up*(r+.3f),r,Vector3.down,underfoot,.44f,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)
        {
            var c=underfoot[i].collider;
            if(!c.transform.IsChildOf(p.transform) && !c.GetComponentInParent<Health>())return true;
        }
        return false;
    }
    Collider Aim(NetworkTraveller p)
    {
        var dir=Quaternion.Euler(p.pitch,p.yaw,0)*Vector3.forward;
        var eye=p.transform.position+Vector3.up*(eyeHeight-p.low*Mathf.Lerp(.33f,.52f,p.slide));
        foreach(var h in Physics.RaycastAll(eye,dir,3f).OrderBy(hit=>hit.distance))
            if(!h.collider.GetComponentInParent<PlayerAttack>())return h.collider;
        return null;
    }
    float eyeHeight=1.5f;
    // A guest chose a service in a guild stop's menu (HubMenu). The host owns the money, the loot and the stock, so it is done
    // here, by the calls a click on the old desks made. The guest's pawn must stand at the stop.
    public static readonly string[] Desks={"turnin","broker","quartermaster","provisioner","surgeon",RunManager.Smith};
    void Desk(NetworkTraveller p,Inventory bag,int which)
    {
        if(live.scene!=Guild || (uint)which>=(uint)Desks.Length || !p.TryGetComponent<Health>(out var life) || life.IsDead)return;
        var kind=Desks[which]==RunManager.Smith?StopKind.Smith:Desks[which]=="surgeon"?StopKind.Mystic:StopKind.Counter;
        var at=p.transform.position+Vector3.up;
        if(!HubStop.All.Any(s=>s && s.kind==kind && s.Away(at)<=HubMenu.Reach)){p.Say("Too far away.");return;}
        if(which==0){var desk=FindAnyObjectByType<SellButton>();p.Say(desk && desk.Press(bag)?"Turned in.":"Nothing was turned in.");return;}
        RunManager.Instance.TryPurchaseGuildStation(Desks[which],bag,out var said);
        p.Say(said);
    }
    void Execute(NetworkTraveller p,Command op)
    {
        var c=p.fight;var bag=p.bag;
        // The pawn's line of attack is the last one its owner reported.
        if(op.action=="up" || op.action=="down")c.Aim((AttackDirection)Mathf.Clamp(op.a,0,(int)AttackDirection.Thrust));
        if(op.action=="up"){c.Release();return;}
        if(op.action=="dodge")
        {
            float heading=Mathf.Clamp(op.a,0,360)*Mathf.Deg2Rad;
            c.Dodge(op.a>=360?Vector2.zero:new Vector2(Mathf.Sin(heading),Mathf.Cos(heading)));
            return;
        }
        if(op.action=="feint"){c.Feint();return;}
        if(Trade(p,bag,op))return;
        if(op.action=="buy")
        {
            // A guest buys at the Armourer's Rack: the host owns the purse and the pack, so the sale happens here.
            var stock=GearShop.Stock;
            if(live.scene!=Guild || (uint)op.a>=(uint)stock.Count){p.Say("Gear is sold at the guild.");return;}
            GearShop.Buy(bag,stock[op.a],out var sold);
            p.Say(sold);
            return;
        }
        if(op.action=="desk"){Desk(p,bag,op.a);return;}
        if(op.action=="seat"){CampfireSeat.Ordered(p.GetComponent<PlayerAttack>(),op.a);return;}
        if(op.action=="wrote"){CampfireSeat.WroteFor(p.GetComponent<PlayerAttack>());return;}
        if(op.action=="train"){if(live.scene==Camp && CampHub.Current)CampHub.Current.Ring();return;}
        if(op.action=="finish"){c.Execute();return;}
        if(op.action=="cast")
        {
            // The guest's own machine holds its character. The host checks what it can see: the loadout carried in, scene, mana, weapon, cooldown.
            var all=AbilityLibrary.All;
            if((uint)op.a>=(uint)all.Count)return;
            if(!p.TryGetComponent<AbilityCaster>(out var caster))caster=p.gameObject.AddComponent<AbilityCaster>();
            if(p.kit==null || System.Array.IndexOf(p.kit,op.a)<0)
            {
                p.Say("Not in your loadout");
#if DEVELOPMENT_BUILD
                Debug.Log($"CREW host refused cast for slot={p.slot} {all[op.a].id}: not in the loadout carried in");
#endif
                return;
            }
            bool cast=caster.CastFor(all[op.a]);
            if(!cast)p.Say(caster.LastResult);
#if DEVELOPMENT_BUILD
            Debug.Log($"CREW host cast for slot={p.slot} {all[op.a].id} ok={cast} said={caster.LastResult} mana={c.Mana:0}");
            if(cast)rehearsalCasts++;
#endif
            return;
        }
        if(p.slide>.05f && op.action!="down")return;
        if(op.action=="down")
        {
            var other=c.CanInteract && p.slide<=.05f && p.low<=.01f?Aim(p):null;
            if(other && other.TryGetComponent<SellButton>(out var sale)){sale.Press(bag);return;}
            if(other && other.TryGetComponent<GuildUpgradeStation>(out var desk)){desk.Press(bag);return;}
            c.Press();return;
        }
        
        if(!c.CanInteract)return;
        if(op.action=="use")
        {
            var hit=Aim(p);
            if(hit && hit.TryGetComponent<Carvable>(out var corpse))corpse.Begin(p.GetComponent<PlayerAttack>(),true);
            else if(hit && hit.TryGetComponent<DungeonDoorInteractable>(out var door) && door.CanUse)
            {p.door=door;p.doorStart=Time.time;}
            else if(KistaWorld.Live && KistaWorld.Live.King)KistaWorld.Live.King.Invite(p.GetComponent<PlayerAttack>());
            return;
        }
        // What a guest's hand has held the key on for long enough, and may work itself (Interactable.Shared).
        if(op.action=="hand")
        {
            var hit=Aim(p);var thing=hit?hit.GetComponentInParent<Interactable>():null;
            if(thing && thing.Shared && !thing.Use(p.GetComponent<PlayerAttack>()))p.Say("Not now");
            return;
        }
        if(op.action=="loot"){TakeFromBody(p,op);return;}
        if(op.action=="take")
        {
            var hit=Aim(p);
#if DEVELOPMENT_BUILD
            if(debug || ForceThrone)
                if(Debug.isDebugBuild)Debug.Log($"Party claim slot={p.slot} id={op.a} hit={hit?.name} facing={p.yaw} pitch={p.pitch}");
#endif
            if(hit && hit.TryGetComponent<LootItem>(out var item) && item.gameObject.GetInstanceID()==op.a && bag.Collect(item))
                p.GetComponent<LiveCharacterAnimation>().PlayAction("Pickup");
            return;
        }
        if(op.revision!=bag.Revision)return;
        var drop=p.transform.position+p.transform.forward*1.05f+Vector3.up*.72f;
        switch(op.action)
        {
            case "last":bag.DropLastItem(drop);break;
            case "draw":bag.ToggleDraw();break;
            case "drop":bag.Drop(op.a,op.b,drop);break;
            case "equip":bag.Equip(op.a,(GearSlot)op.b);break;
            case "off":bag.Unequip(op.a);break;
            case "move":bag.Move(op.a,op.b);break;
            case "split":bag.Split(op.a,op.b);break;
        }
    }
    public static PlayerAttack Nearest(Vector3 at)
    {
        PlayerAttack best=null;float min=float.PositiveInfinity;
        foreach(var p in FindObjectsByType<PlayerAttack>())
        {
            if(!p.enabled || !p.TryGetComponent<Health>(out var hp) || hp.IsDead)continue;
            var d=(at-p.transform.position).sqrMagnitude;
            if(d<min){best=p;min=d;}
        }
        return best;
    }
    public static void LeaveBehind()
    {
        if(!Host)return;
        var zone=FindAnyObjectByType<CaravanZone>();
        if(!zone)return;
        foreach(var peer in live.peers)
            if(peer.pawn && !zone.IsPlayerInside(peer.pawn.gameObject))
                peer.pawn.life.TakeDamage(peer.pawn.life.maxHealth);
    }
}
