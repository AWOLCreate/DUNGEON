using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Every link of the Walking Chapel's flow and of the Sea Bishop's, one by one, and then both left to themselves for a while.
// The blow a link grows out of is thrown, and missed, taken, held or turned as it asks; the quarry stands where it wants them.
public static partial class CathedralTrial
{
    [UnityEditor.MenuItem("Dungeon/Drowned Cathedral/Try how its blows flow")] public static void Flow()=>Begin("flow");
    // Only the second body, or only the first: they can be tried side by side.
    public static void FlowCrab()=>Begin("flowcrab");
    public static void FlowBishop()=>Begin("flowbishop");
    static CombatController hand;
    static string Arg(){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-links");return i>=0 && i+1<a.Length?a[i+1]:"";}
    static IEnumerable Flows(string mode)
    {
        for(int n=0;n<12 && world.plan.boss<0 && world.plan.day<4;n++){world.Grow();foreach(var _ in Wait(.7f))yield return null;}
        if(world.plan.boss<0){Ok(false,"no High Altar");yield break;}
        foreach(var _ in Wait(1.5f))yield return null;
        hall=world.Rooms[world.plan.boss];var boss=world.Bishop;Clear();StatusTuning.Live.enabled=false;hand=me.GetComponent<CombatController>();
        foreach(var l in boss.Flow.links)
        {
            var m=Resources.LoadAll<MonsterDefinition>("World/Cathedral/Creatures").SelectMany(d=>d.attacks).FirstOrDefault(a=>a.id==l.to);
            if(m==null)Ok(false,"no blow called "+l.to);else if(l.Warning(m)<(m.blockable?.6f:.7f) && !(l.to=="CrabShutter"))Ok(false,$"{l.after} to {l.to} gives only {l.Warning(m):0.00} s");
        }
        Put(Ground(world.HallDoor(0,-7)),boss.transform.position);
        foreach(var _ in Until(()=>boss.Now==SeaBishop.Phase.Chapel,14))yield return null;
        // A sword in the hand: a perfect guard needs something to turn a blow with.
        var bag=me.GetComponent<Inventory>();var def=Resources.Load<ItemDefinition>("Armory/ArmoryIronShortsword");
        if(hand.Weapon!=def){int worn=bag.items.FindIndex(x=>x.equipped && x.definition && x.definition==hand.Weapon);if(worn>=0)bag.Unequip(worn);foreach(var _ in Until(()=>hand.CanChangeGear,3))yield return null;var off=bag.Gear(GearSlot.OffHand);if(off!=null)bag.Unequip(bag.items.IndexOf(off));foreach(var _ in Until(()=>hand.CanChangeGear,3))yield return null;bag.AddItem(def.Create());bag.Equip(bag.items.FindLastIndex(x=>x.definition==def),GearSlot.MainHand);foreach(var _ in Until(()=>hand.Weapon==def,3))yield return null;}
        Ok(hand.Weapon==def,"armed");
        if(mode!="flowbishop"){foreach(var _ in Links(boss,SeaBishop.ChapelMoves))yield return null;foreach(var _ in Loose(boss,60))yield return null;}
        if(mode=="flowcrab")yield break;
        life.Invulnerable=true;boss.Only("CrabPincer");
        for(int n=0;n<200 && boss.Now==SeaBishop.Phase.Chapel;n++){boss.Life.ReceiveHit(Blow(boss.transform.position+Vector3.up*2,600));yield return null;}
        foreach(var _ in Until(()=>boss.Now==SeaBishop.Phase.Bishop,30))yield return null;
        Ok(boss.Now==SeaBishop.Phase.Bishop,"the Sea Bishop stands");
        foreach(var _ in Links(boss,SeaBishop.RiteMoves))yield return null;foreach(var _ in Loose(boss,60))yield return null;
    }
    static void Look(SeaBishop boss){var to=boss.transform.position-me.transform.position;to.y=0;if(to.sqrMagnitude>.01f)me.transform.rotation=Quaternion.LookRotation(to);}
    static void Whole(SeaBishop boss,float share){life.ConfigureState(100000,100000,false);boss.Brain.posture.Clear();boss.Life.ConfigureState(boss.Life.maxHealth,Mathf.CeilToInt(boss.Life.maxHealth*share),false);}
    // In the middle of the hall, looking at the doors, with somebody right before it.
    static void Stand(SeaBishop boss,float far)
    {
        boss.transform.SetPositionAndRotation(Ground(hall.TransformPoint(0,0,2),4),Quaternion.LookRotation(-hall.forward));Physics.SyncTransforms();
        Put(Ground(boss.transform.TransformPoint(0,0,far),4),boss.transform.position);
    }
    static IEnumerable Links(SeaBishop boss,string[] ids)
    {
        var lands=new Dictionary<string,float>();float share=ids[0].StartsWith("Crab")?1:.5f;string now="";
        life.Invulnerable=false;
        void Hit(CombatImpact h){if(h.strike!=null && h.strike.id==now && boss.Brain.Strike!=null && boss.Brain.Strike.id==now && !lands.ContainsKey(now))lands[now]=boss.Brain.AttackTime;}
        life.Impact+=Hit;
        MonsterStrike M(string id)=>boss.Brain.data.attacks.First(a=>a.id==id);
        float Far(string id)=>id switch{"CrabScuttle"=>9,"CrabFroth"=>7,"CrabToll"=>7,"CrabBrood"=>7,"CrabShutter"=>3.6f,"CrabPincer"=>4.9f,"BishopHarpoon"=>8,"BishopCrescent"=>7,"BishopHusk"=>7,"BishopBreach"=>7,"BishopReap"=>3,_=>3.6f};
        IEnumerable Free(){boss.Only("");hand.Guard(false);foreach(var _ in Until(()=>boss.Brain.Strike==null && !boss.Felled && !boss.Stranded && !boss.Drained && hand.Phase!=CombatPhase.Stagger && hand.Phase!=CombatPhase.Hit,20))yield return null;Clear();}
        var only=Arg();foreach(var id in boss.Flow.links.Where(l=>only=="" || only.Contains(l.after+">"+l.to)).Select(l=>l.after).Distinct().Where(ids.Contains).ToArray())
        {
            foreach(var _ in Free())yield return null;
            Whole(boss,share);Stand(boss,Far(id));now=id;boss.Only(id);bool begun=false;
            foreach(var _ in Until(()=>{Look(boss);begun|=boss.Brain.Strike!=null;return begun && boss.Brain.Strike==null;},30))yield return null;
            if(!lands.ContainsKey(id))lands[id]=M(id).startup+.05f;
        }
        Debug.Log("CATHEDRAL note lands "+string.Join(", ",lands.Select(l=>$"{l.Key} {l.Value:0.00}")));
        now="";
        string felt="";Vector3 reachAt=default;life.Impact+=h=>{var p=boss.transform.InverseTransformPoint(me.transform.position);felt+=$"{h.id} at {boss.Brain.AttackTime:0.00} ({p.x:0.0},{p.z:0.0}), ";};
        foreach(var l in boss.Flow.links.Where(l=>ids.Contains(l.after) && (only=="" || only.Contains(l.after+">"+l.to))).ToArray())
        {
            var on=l.on==RoyalOutcome.Any?RoyalOutcome.Missed:l.on;string got="";bool went=false;var from=M(l.after);var to=M(l.to);
            for(int go=0;go<3 && !went;go++)
            {
                foreach(var _ in Free())yield return null;
                Whole(boss,share);Stand(boss,Far(l.after));typeof(CombatController).GetProperty("MenuOpen").GetSetMethod(true).Invoke(hand,new object[]{false});hand.RefillReserves();foreach(var _ in Until(()=>hand.Phase!=CombatPhase.Parry,2))yield return null;
                if(l.to=="BishopBreach")foreach(var _ in Until(()=>boss.DepthAt(boss.transform.position)>.45f,25))yield return null;
                Stand(boss,Far(l.after));
                boss.Flowing=true;boss.Flow.Only=l.to;boss.Flow.restraint=0;boss.Only(l.after);
                felt="";reachAt=default;bool raised=false,linked=false,done=false,said=false;float over=-1,ended=-1;
                float mid=l.left>l.right?180:Mathf.Clamp(30,l.left,l.right),d=Mathf.Clamp((l.near+Mathf.Min(l.far,l.near+5))*.5f,2.6f,Mathf.Max(2.6f,l.far-.4f));
                foreach(var _ in Until(()=>
                {
                    var s=boss.Brain.Strike;float t=boss.Brain.AttackTime;
                    // It walks up to them while it chooses: they keep their distance until the blow is well under way.
                    if(!done || s!=null && !linked && !raised && s.id==l.after && t<Mathf.Min(s.startup,lands[l.after])-.65f)
                    {var gap=me.transform.position-boss.transform.TransformPoint(0,0,Far(l.after));gap.y=0;if(gap.magnitude>.4f)Put(Ground(boss.transform.TransformPoint(0,0,Far(l.after)),4));Look(boss);}
                    // It has walked off after them, and may end against a pier: back to the middle.
                    if(!done && s==null && boss.Brain.Strike==null){var off=boss.transform.position-Ground(hall.TransformPoint(0,0,2),4);off.y=0;if(off.magnitude>2.5f)Stand(boss,Far(l.after));}
                    if(s==null)return done;
                    if(s.id==l.after && !linked)
                    {
                        if(boss.Brain.State==HuntState.Active && went==false && l.after is "CrabPincer" or "CrabShear"){var c=boss.transform.InverseTransformPoint(boss.Brain.StrikeAt);if(c.z>reachAt.z)reachAt=c;}
                        done=true;float spent=s.startup+s.active;
                        if(!said && t>=s.startup){said=true;var p=boss.transform.InverseTransformPoint(me.transform.position);felt+=$"[strike at ({p.x:0.0},{p.z:0.0}) {hand.Phase}] ";}

                        if(on is RoyalOutcome.Blocked or RoyalOutcome.Parried && !raised && t>=lands[l.after]-(on==RoyalOutcome.Blocked?.6f:.09f)){raised=true;Look(boss);hand.Guard(true);}
                        // Missed: gone while it lands, back where the link looks for them. What is thrown is let past to one side.
                        bool wait=on==RoyalOutcome.Missed && t>=s.startup-.2f && t<spent-.02f;
                        if(wait)Put(Ground(boss.transform.position+Quaternion.Euler(0,115,0)*boss.transform.forward*11,5));
                        else if(t>=spent-.02f && !(l.after=="BishopHarpoon" && on==RoyalOutcome.Struck) && boss.Flow.Pending==null)Put(Ground(boss.transform.position+Quaternion.Euler(0,mid,0)*boss.transform.forward*d,3));
                        return false;
                    }
                    if(!linked){linked=true;hand.Guard(false);got=boss.Flow.Last==null?s.id+" by itself":$"{boss.Flow.Last.after} {boss.Flow.Last.to} {boss.Flow.Last.on}";went=boss.Flow.Last==l;boss.Only("");}
                    if(t<=s.startup+s.active)over=Time.time;ended=Time.time;
                    return false;
                },40))yield return null;
                boss.Flowing=false;
                if(went && over>0 && ended-over<to.recovery-.2f && !boss.Felled && boss.Brain.State is not (HuntState.Stagger or HuntState.Flinch))Ok(false,$"{l.after} to {l.to}: the opening is {ended-over:0.00} of {to.recovery:0.00} s");
                if(!linked)got="nothing";
            }
            Ok(went,$"{l.after} {l.on.ToString().ToLower()}: {l.to} follows{(went?"":" (got "+got+"; "+felt+$" claw as far as {reachAt:0.0}"+")")}");
        }
        life.Impact-=Hit;boss.Flow.Only="";boss.Flow.restraint=.8f;boss.Only(null);hand.Guard(false);
    }
    // Left to itself, with somebody walking round it who guards about half of the time.
    static IEnumerable Loose(SeaBishop boss,float seconds)
    {
        boss.Flowing=false;boss.Only(null);var share=boss.Now==SeaBishop.Phase.Chapel?.6f:.25f;life.Invulnerable=true;
        var rng=new System.Random(3);float next=0,far=4,side=0;int blows=0,strings=0,linked0=boss.Flow.Linked,most=0;MonsterStrike was=null;float still=0,longest=0;
        var answers0=boss.Flow.Answers.ToDictionary(a=>a.Key,a=>a.Value);
        for(float until=Time.time+seconds;Time.time<until && boss.InFight;)
        {
            Whole(boss,share);hand.RefillReserves();
            if(Time.time>next){next=Time.time+1.2f+(float)rng.NextDouble()*2;far=2.8f+(float)rng.NextDouble()*8;side=(float)rng.NextDouble()*160-80;hand.Guard(rng.Next(2)==0);}
            var goal=boss.transform.position+Quaternion.Euler(0,side,0)*boss.transform.forward*far;var way=goal-me.transform.position;way.y=0;
            if(way.magnitude>.4f)me.GetComponent<CharacterController>().Move(way.normalized*Mathf.Min(way.magnitude,4.4f*Time.deltaTime)+Vector3.down*2*Time.deltaTime);
            Look(boss);
            var s=boss.Brain.Strike;if(s!=null && s!=was){blows++;if(boss.Flow.Last==null)strings++;}
            was=s;most=Mathf.Max(most,boss.Flow.Blows);still=s==null?still+Time.deltaTime:0;longest=Mathf.Max(longest,still);
            yield return null;
        }
        hand.Guard(false);int links=boss.Flow.Linked-linked0;
        Ok(links>=3 && most<=(boss.Now==SeaBishop.Phase.Chapel?3:4),$"left to itself for {seconds:0} s: {blows} blows, {links} of them grown out of another, {most} in the longest string, {longest:0.0} s the longest pause ({string.Join(", ",boss.Flow.Answers.Select(a=>a.Key+" "+(a.Value-(answers0.TryGetValue(a.Key,out var n)?n:0))))})");
    }
}
