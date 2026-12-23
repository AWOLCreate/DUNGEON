#if DUNGEON_CHEATS || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// What the cheats do (Cheats.cs says when they exist). Each deed answers with a line saying what came of it.
public static class CheatDeeds
{
    public const string Dungeon="DungeonScene",Camp="CampScene",Guild="GuildScene";
    public static PlayerAttack Me=>DungeonParty.Local<PlayerAttack>();
    public static T Mine<T>() where T:Component{var me=Me;return me?me.GetComponent<T>():null;}
    public static string Scene=>SceneManager.GetActiveScene().name;
    public static bool Below=>Scene==Dungeon && KistaWorld.Live && KistaWorld.Live.plan!=null && Me;
    static MonoBehaviour Host=>CheatMenu.Live;
    public static bool Busy {get;private set;}
    public static string Said {get;private set;}="";
    public static float SaidAt {get;private set;}=-99;
    public static void Say(string line){Said=line;SaidAt=Time.unscaledTime;if(!string.IsNullOrEmpty(line))Debug.Log("Cheat: "+line);}

    // ---- Going places ------------------------------------------------------------------------------------------------
    public static readonly (string id,string name,string boss)[] Places={("kista","The Ruins of Kista","The Last Sovereign"),("hollowdeep","The Hollowdeep Mines","The Iron Colossus"),("cathedral","The Drowned Cathedral","The Sea Bishop")};
    static readonly WaitForSecondsRealtime moment=new(.25f);
    static bool Alone(){if(DungeonParty.Guest || DungeonParty.Host){Say("Cheats are for playing alone.");return false;}return true;}
    public static void Go(string scene)
    {
        if(Busy || !Me || !Alone())return;
        Host.StartCoroutine(Travel(scene));
    }
    static IEnumerator Travel(string scene)
    {
        Busy=true;
        try{RunManager.Instance.CheatTravel(scene);yield return Arrive(scene);Say(Scene==scene?"You are there.":"It did not load.");}
        finally{Busy=false;}
    }
    static IEnumerator Arrive(string scene)
    {
        // The old scene has to go first: it may bear the same name.
        yield return null;
        for(float until=Time.realtimeSinceStartup+10;LoadingVeil.Busy && Time.realtimeSinceStartup<until;)yield return null;
        for(float until=Time.realtimeSinceStartup+90;Time.realtimeSinceStartup<until;)
        {
            if(Scene==scene && Me && (scene!=Dungeon || KistaWorld.Live && KistaWorld.Live.plan!=null && KistaWorld.Live.plan.day>0))break;
            yield return null;
        }
        yield return moment;
    }
    // A new expedition: to its first, second or third day, and up to its boss's door if asked.
    public static void Expedition(string place,int day,bool boss)
    {
        if(Busy || !Me || !Alone())return;
        Host.StartCoroutine(Setting(place,day,boss));
    }
    static IEnumerator Setting(string place,int day,bool boss)
    {
        Busy=true;
        try
        {
            var to=DestinationDefinition.All().FirstOrDefault(d=>d.id==place);
            if(!to || !to.Built){Say("There is no such place.");yield break;}
            // Not every layout has room for the boss's hall: then another dungeon is tried.
            for(int again=0;again<(boss?5:1);again++)
            {
                DestinationDefinition.Selected=to;
                DevConsole.ForceBoss=boss?day:-1;
                RunManager.Instance.CheatTravel(Dungeon);
                yield return Arrive(Dungeon);
                if(!Below){Say("The dungeon did not load.");yield break;}
                while(Below && KistaWorld.Live.plan.day<day)
                {
                    if(!Night()){Say("The dungeon could not grow further than day "+KistaWorld.Live.plan.day+".");break;}
                    yield return moment;
                }
                if(!boss || Below && KistaWorld.Live.plan.boss>=0)break;
            }
            if(!boss){Say($"{to.title}, day {KistaWorld.Live.plan.day}.");yield break;}
            yield return moment;
            Say(BossDoor());
        }
        finally{DevConsole.ForceBoss=-1;Busy=false;}
    }
    static bool Night()
    {
        int was=KistaWorld.Live.plan.day;
        RunManager.Instance.StayOvernightAtCaravan();
        return KistaWorld.Live && KistaWorld.Live.plan.day>was;
    }
    public static string NextNight()
    {
        if(!Below || !Alone())return "Only in a dungeon.";
        if(KistaWorld.Live.plan.day>=3)return "This is already the last day.";
        return Night()?"Day "+KistaWorld.Live.plan.day+": the dungeon has grown.":"The dungeon could not grow.";
    }
    public static string CampaignDay(int day){RunManager.Instance.CheatDay(day);return "Campaign day "+day+".";}
    public static string Quota(){RunManager.Instance.CheatQuota();return "The guild's quota is met.";}

    // ---- Standing somewhere else ---------------------------------------------------------------------------------------
    public static void Put(Vector3 at,Vector3? toward=null)
    {
        var me=Me;if(!me)return;
        var body=me.GetComponent<CharacterController>();bool was=body && body.enabled;
        if(body)body.enabled=false;
        me.transform.position=at+Vector3.up*.08f;
        if(toward is Vector3 to){var way=to-at;way.y=0;if(way.sqrMagnitude>.01f)me.transform.rotation=Quaternion.LookRotation(way);}
        if(body)body.enabled=was;
        Physics.SyncTransforms();
    }
    static bool Floor(Vector3 near,float within,out Vector3 at)
    {
        bool found=NavMesh.SamplePosition(near,out var hit,within,NavMesh.AllAreas);
        at=found?hit.position:near;return found;
    }
    public static string BossDoor()
    {
        if(!Below)return "Only in a dungeon.";
        var w=KistaWorld.Live;
        if(w.plan.boss<0 || w.HallDoors==0)return "This dungeon has no boss tonight. Use a boss button on the Travel page.";
        if(w.HallSealed)return "The hall is sealed while the fight is on.";
        Floor(w.HallDoor(0,3.5f),4,out var at);
        Put(at,w.HallDoor(0,-6));
        return "At the boss's door. Walk in to begin.";
    }
    public static string Entrance()
    {
        if(!Below)return "Only in a dungeon.";
        var at=KistaWorld.Live.Threshold(out var facing);Floor(at,4,out var floor);Put(floor,floor-facing*4);
        return "At the entrance.";
    }
    public static string RoomName(int i)
    {
        var r=KistaWorld.Live.plan.rooms[i];
        string name=!string.IsNullOrEmpty(r.module)?r.module:!string.IsNullOrEmpty(r.form)?r.theme+", "+r.form:r.theme;
        return i==KistaWorld.Live.plan.boss?name+" (boss)":name;
    }
    public static string ToRoom(int i)
    {
        if(!Below)return "Only in a dungeon.";
        var w=KistaWorld.Live;
        if(i<0 || i>=w.Rooms.Length)return "No such room.";
        if(i==w.plan.boss)return BossDoor();
        // Just inside one of its doors, looking in: the middle may be a pit or deep water.
        var r=w.plan.rooms[i];var middle=w.Rooms[i].position;
        foreach(var p in r.ports)
        {
            if(string.IsNullOrEmpty(p.link))continue;
            var door=w.transform.TransformPoint(p.floor);var way=middle-door;way.y=0;
            if(Floor(door+way.normalized*1.4f,2.5f,out var at)){Put(at,middle);return RoomName(i)+".";}
        }
        if(!Floor(middle,8,out var any))return "No floor to stand on there.";
        Put(any);return RoomName(i)+".";
    }
    public static string ToLook()
    {
        var eye=Camera.main;if(!Me || !eye)return "";
        foreach(var hit in Physics.RaycastAll(eye.transform.position,eye.transform.forward,90,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
        {
            if(hit.collider.transform.root==Me.transform.root)continue;
            var at=hit.point+hit.normal*.6f;
            if(hit.normal.y<.6f && Physics.Raycast(at,Vector3.down,out var floor,30,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))at=floor.point;
            else if(hit.normal.y>=.6f)at=hit.point;
            Put(at);return "Moved to where you looked.";
        }
        return "Nothing to land on there.";
    }

    // ---- The player ------------------------------------------------------------------------------------------------------
    public static string Mend()
    {
        var life=Mine<Health>();if(!life)return "";
        if(life.IsDead)
        {
            var fall=Mine<PlayerDeathHandler>();if(!fall)return "";
            if(DeathScreen.Showing)return "Too late: use the death screen, then travel again.";
            fall.RevivePlayer();
        }
        life.RestoreFullHealth();
        Mine<CombatController>()?.RefillReserves();Mine<AbilityCaster>()?.ResetCooldowns();
        return "Healed, rested, abilities ready.";
    }
    public static string Gold(int n){var bag=Mine<Inventory>();if(!bag)return "";bag.AddGold(n);return $"{bag.gold} gold.";}
    public static string AttributePoints(int n){CharacterSkills.AwardCampaign("cheat:"+Guid.NewGuid().ToString("N"),n,out _);return CharacterSkills.UnspentPoints+" attribute points to spend (Character page).";}
    public static string Renown(){ThiefLedger.Grant(ThiefLedger.Per*10);return ThiefLedger.Unspent+" talent points to spend.";}
    public static string Rank(){GuildStanding.Award("cheat:"+Guid.NewGuid().ToString("N"),1000,"Test build");return "Guild rank "+GuildStanding.Current+".";}
    public static string Learn()
    {
        if(CharacterSkills.Preset==StartingPreset.None)return "Choose your character at the camp first.";
        int n=0;foreach(var a in AbilityLibrary.All)if(CharacterSkills.Learn(a.id,out _))n++;
        return $"{n} abilities learned. Put them on your four keys on the Skills page (here also inside a dungeon).";
    }

    // ---- Things ------------------------------------------------------------------------------------------------------------
    static List<ItemDefinition> things;
    public static List<ItemDefinition> Things=>things??=Resources.LoadAll<ItemDefinition>("").Where(d=>d && !string.IsNullOrEmpty(d.displayName))
        .GroupBy(d=>d.name+"/"+d.displayName).Select(g=>g.First()).OrderBy(d=>d.category).ThenBy(d=>d.displayName).ToList();
    public static bool Wearable(ItemDefinition d)=>d && d.slot!=GearSlot.None;
    public static string Give(ItemDefinition d,int n=1)
    {
        var bag=Mine<Inventory>();if(!bag || !d)return "";
        n=Wearable(d)?1:n;
        if(bag.AddItem(d.Create(n)))return $"{d.displayName}{(n>1?" x"+n:"")} is in your pack.";
        if(!d.worldPrefab)return "Your pack is full. Turn on Bottomless pack.";
        var drop=UnityEngine.Object.Instantiate(d.worldPrefab,Me.transform.position+Me.transform.forward*1.2f+Vector3.up*.8f,Quaternion.identity);
        if(drop.TryGetComponent<LootItem>(out var loot))loot.SetData(d.Create(n));
        return $"Your pack is full: {d.displayName} lies in front of you.";
    }
    public static string Wear(ItemDefinition d)
    {
        var bag=Mine<Inventory>();if(!bag || !d)return "";
        int at=bag.items.FindIndex(i=>i.definition==d && !i.equipped);
        if(at<0)
        {
            if(!bag.AddItem(d.Create()))return "Your pack is full. Turn on Bottomless pack.";
            at=bag.items.FindLastIndex(i=>i.definition==d && !i.equipped);
        }
        var piece=at>=0?bag.items[at]:null;if(piece==null)return "It could not be added.";
        // A piece still being swapped does not hold up the next one (a set goes on in one click); a blow does.
        var c=Mine<CombatController>();
        if(c && !c.CanChangeGear && c.Phase!=CombatPhase.Switching)return $"{d.displayName} is in your pack: finish what you are doing, then put it on.";
        void Off(Predicate<LootItemData> which){foreach(var i in bag.items)if(i.equipped && which(i))i.equipped=i.sheathed=i.offHand=i.twoHands=false;}
        Off(i=>Inventory.SlotOf(i)==d.slot);
        if(d.slot==GearSlot.MainHand && Grips.Reserves(d,Grips.Strength()))Off(i=>Inventory.SlotOf(i)==GearSlot.OffHand);
        if(d.slot==GearSlot.OffHand)Off(i=>Inventory.SlotOf(i)==GearSlot.MainHand && Grips.Reserves(i.definition,Grips.Strength()));
        int k=bag.items.IndexOf(piece);
        return bag.Outfit(k) || bag.Equip(k,d.slot)?$"{d.displayName} is on.":$"{d.displayName} is in your pack; put it on from there.";
    }
    public static string WearSet(string id)
    {
        var set=EquipmentSets.For(id);if(set==null)return "No such set.";
        foreach(var d in EquipmentSets.Pieces(set).ToList())Wear(d);
        return $"{set.name}: {EquipmentSets.Worn(Mine<Inventory>(),set)} of 4 worn.";
    }
    public static string Pack(bool on)
    {
        Cheats.LightPack=on;var bag=Mine<Inventory>();if(bag)bag.capacity=on?Mathf.Max(bag.capacity,240):24;
        return on?"Your pack holds anything.":"Your pack is as it was.";
    }
    public static string Mended(){var bag=Mine<Inventory>();if(!bag)return "";foreach(var i in bag.items)i.wear=0;bag.Refresh();return "Everything you carry is like new.";}

    // ---- Creatures and bosses ------------------------------------------------------------------------------------------------
    public sealed class Kind{public string name;public Func<MonsterDefinition> make;}
    static List<Kind> kinds;
    static readonly Tribe[] bosses={Tribe.SeaBishop,Tribe.Colossus,Tribe.Mimic};   // they need a hall, or a chest, of their own
    public static List<Kind> Kinds
    {
        get
        {
            if(kinds!=null)return kinds;
            kinds=new();
            foreach(var d in Resources.LoadAll<MonsterDefinition>("").Where(d=>d.prefab && d.prefab.GetComponent<MonsterBrain>() && !bosses.Contains(d.tribe) && d.name!="Regent").OrderBy(d=>d.title))
            {
                var kind=d;kinds.Add(new Kind{name=string.IsNullOrEmpty(d.title)?d.name:d.title,make=()=>kind});
            }
            foreach(var v in VariantTuning.Live.table)
            {
                var rule=v;kinds.Add(new Kind{name=v.title,make=()=>CreatureVariants.Make(rule.tribe,rule.id)});
            }
            return kinds;
        }
    }
    public static string Bring(Kind k)
    {
        if(!Below)return "Creatures only live in a dungeon.";
        var d=k.make();if(!d || !d.prefab)return k.name+" cannot be brought here.";
        var me=Me.transform;
        Vector3 at=default;bool found=false;
        foreach(float far in new[]{6f,4f,8f,2.5f})
            foreach(float turn in new[]{0f,35,-35,80,-80,180})
                if(!found && Floor(me.position+Quaternion.Euler(0,turn,0)*me.forward*far,1.6f,out at) && (at-me.position).sqrMagnitude>3)found=true;
        if(!found)return "No room for it here.";
        var way=me.position-at;way.y=0;
        var m=CreatureVariants.Spawn(d,at,Quaternion.LookRotation(way.normalized),KistaWorld.Live.transform);
        return m?k.name+" is here.":"It did not come.";
    }
    public static string Slay(float within)
    {
        int n=0;var me=Me;if(!me)return "";
        foreach(var m in MonsterBrain.Living.ToArray())
        {
            if(!m || !m.Life || m.Life.IsDead || m.GetComponent<SeaBishop>() || m.GetComponent<IronColossus>() || (m.transform.position-me.transform.position).sqrMagnitude>within*within)continue;
            Hurt(m.Life,m.Life.CurrentHealth+1);n++;
        }
        return n==0?"Nothing near.":n+" felled.";
    }
    static void Hurt(Health h,int amount)
    {
        var last=Health.Dealer;Health.Dealer=Me?Me.transform:null;
        try{h.Invulnerable=false;h.TakeDamage(amount);}finally{Health.Dealer=last;}
    }
    public static Health Boss
    {
        get
        {
            var w=KistaWorld.Live;if(!w)return null;
            if(w.King)return w.King.Life;
            if(IronColossus.Live && IronColossus.Live.Brain)return IronColossus.Live.Brain.Life;
            return SeaBishop.Live?SeaBishop.Live.Life:null;
        }
    }
    static bool Fighting=>KistaWorld.Live && KistaWorld.Live.HallSealed;
    // A share of what it has at most: it still goes through its phases as in any fight.
    public static string BossTo(float share)
    {
        var b=Boss;if(!b)return "No boss in this dungeon.";
        if(b.IsDead)return "It has already fallen.";
        if(!Fighting)return "Walk into its hall first: it has not woken.";
        int want=Mathf.Max(share<=0?0:1,Mathf.FloorToInt(b.maxHealth*share));
        if(b.CurrentHealth<=want)return "It has less than that already.";
        if(b.Invulnerable)return "It cannot be hurt just now. Try again in a moment.";
        Hurt(b,b.CurrentHealth-want);
        return b.IsDead?"The boss falls.":$"The boss has {b.CurrentHealth} of {b.maxHealth}.";
    }
    public static string Empty(){var r=RunManager.Instance;r.SetEnemiesTemporarilyDisabled(!r.enemiesTemporarilyDisabled);return r.enemiesTemporarilyDisabled?"Creatures are taken away.":"Creatures are back.";}

    // ---- The world ----------------------------------------------------------------------------------------------------------
    public static string Hour(float h)
    {
        if(Scene==Dungeon)DayClock.SetHour(h);else WorldMood.CampHour=h;
        return DayClock.Reading(h)+".";
    }
    public static string Tide(float level){CathedralTide.Force=level;return level<0?"The tide follows the clock.":level>=1?"The sea comes in and stays.":level<=0?"The sea goes out and stays out.":"The sea stands half way.";}
    public static string Happen(DungeonEventKind kind)
    {
        if(!Below || !DungeonEvents.Live)return "Only in a dungeon.";
        string title=EventTuning.Live.For(kind)?.title??kind.ToString();
        return DungeonEvents.Live.Begin(kind)!=null?title+" has begun.":title+" cannot happen here now (wrong dungeon, too close to you, or it has happened as often as it may).";
    }
    // Every frame: what stays on as long as it is switched on.
    static bool swift;
    public static void Hold()
    {
        var me=Me;if(!me)return;
        if(Cheats.Endless)me.GetComponent<CombatController>()?.CheatFill();
        if(Cheats.Endless)me.GetComponent<AbilityCaster>()?.ResetCooldowns();
        if(Cheats.LightPack && me.TryGetComponent<Inventory>(out var bag) && bag.capacity<240)bag.capacity=240;
        if(Cheats.Swift || swift)
        {
            if(Cheats.Swift){if(me.TryGetComponent<StarterAssets.FirstPersonController>(out var legs))legs.SpeedScale=2.5f;}
            else me.GetComponent<CharacterStats>()?.Apply();
            swift=Cheats.Swift;
        }
    }
}
public sealed partial class CombatController
{
    internal void CheatFill(){ResetReserves();if(Mana<MaxMana)Mana=MaxMana;}
}
public partial class RunManager
{
    // Straight there, with none of what travelling costs: no day spent, nothing lost or paid, no quota asked for.
    internal void CheatTravel(string scene)
    {
        if(LoadingVeil.Busy || DungeonParty.Guest)return;
        CancelSoloDeath();fellThisExpedition=false;
        var life=FindPlayerHealth();if(life)life.RestoreFullHealth();
        SaveSceneState();
        ExpeditionSave.Discard();
        highStakesLive=false;DeathRules.Reset();
        savedTemporaryDungeonDamageBonus=0;expeditionDangerLevel=0;
        if(scene==DungeonSceneName)currentDay=1;
        LoadingVeil.Load(scene);
    }
    internal void CheatDay(int day)=>currentDay=Mathf.Clamp(day,1,maxDays);
    internal void CheatQuota()=>currentQuotaValue=Mathf.Max(currentQuotaValue,quotaTarget);
}
#endif
