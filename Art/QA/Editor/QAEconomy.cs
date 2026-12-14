using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// QA agent: inventory integrity in the combat lab.
//   1. Does an item's wear survive being dropped and picked up again?
//   2. Random split / merge / move / drop / pick up / equip operations: nothing may be created or destroyed.
public static class QAEconomy
{
    public static IEnumerator Run()
    {
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        if(!p){QARunner.Fail("economy: no player in the lab");yield break;}
        var bag=p.GetComponent<Inventory>();
        Vector3 Front(float side=0)=>p.transform.position+p.transform.forward*1.05f+p.transform.right*side+Vector3.up*.72f;
        LootItem[] World()=>Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Where(l=>l && !l.Claimed).ToArray();

        // ---- 1. wear across a drop -------------------------------------------------
        var hand=bag.Gear(GearSlot.MainHand);
        if(hand==null)
        {
            var pickup=World().FirstOrDefault(l=>l.definition && l.definition.weapon==WeaponClass.Sword);
            if(pickup && bag.Collect(pickup))
            {
                yield return null;
                int at=bag.items.FindIndex(i=>i.definition && i.definition.weapon==WeaponClass.Sword);
                if(at>=0)bag.Equip(at,GearSlot.MainHand);
                hand=bag.Gear(GearSlot.MainHand);
            }
        }
        if(hand==null || hand.definition.durability<=0)QARunner.Fail("economy: could not obtain a weapon with durability; wear test not run");
        else
        {
            var def=hand.definition;
            // A second, unequipped copy of the same weapon carries the wear, so the test does not depend on
            // the combat state allowing a gear change.
            foreach(var other in World().Where(l=>l.definition==def))other.gameObject.SetActive(false);
            bag.AddItem(def.Create(1));
            var spare=bag.items.Last(i=>i.definition==def && !i.equipped);
            spare.wear=def.durability*.6f;
            float wearBefore=spare.wear;
            int owed=bag.RepairCost(spare);
            bool dropped=bag.Drop(bag.items.IndexOf(spare),1,Front());
            for(int i=0;i<5;i++)yield return null;
            var lying=World().FirstOrDefault(l=>l.definition==def);
            if(!dropped || !lying)QARunner.Fail($"economy: the worn weapon could not be dropped (dropped {dropped}); wear test not run");
            else
            {
                bool taken=bag.Collect(lying);
                var back=bag.items.LastOrDefault(i=>i.definition==def && !i.equipped);
                if(!taken || back==null)QARunner.Fail("economy: the dropped weapon could not be picked up; wear test not run");
                else
                {
                    QARunner.Info($"economy: {def.displayName} durability {def.durability}; wear before drop {wearBefore}, after pick-up {back.wear}; smith's price for it before {owed}g, after {bag.RepairCost(back)}g");
                    QARunner.Check(Mathf.Approximately(back.wear,wearBefore),$"economy: wear survives drop and pick-up (was {wearBefore}, now {back.wear})");
                }
            }
        }
        yield return null;

        // ---- 2. conservation under random operations --------------------------------
        var biome=DestinationDefinition.Active?DestinationDefinition.Active.biome:null;
        var kinds=(biome?biome.spoils:Array.Empty<ItemDefinition>()).Where(d=>d && d.worldPrefab).Distinct().Take(6).ToList();
        if(kinds.Count==0){QARunner.Fail("economy: no item definitions to fuzz with");yield break;}
        foreach(var d in kinds)bag.AddItem(d.Create(Mathf.Min(3,Mathf.Max(1,d.stackLimit))));
        yield return null;
        // Everything that carries one of these names counts, in the pack or lying in the world.
        Dictionary<string,int> Census()
        {
            var total=new Dictionary<string,int>();
            foreach(var i in bag.items){total.TryGetValue(i.itemName,out var n);total[i.itemName]=n+i.quantity;}
            foreach(var l in World()){total.TryGetValue(l.itemName,out var n);total[l.itemName]=n+l.quantity;}
            return total;
        }
        var start=Census();
        var rng=new System.Random(4711);
        var done=new int[6];var tried=new int[6];
        string[] opName={"split","move","drop","pick up","equip/unequip","draw"};
        var history=new Queue<string>();
        int ops=QARunner.Env("QA_OPS",1500),violations=0;
        for(int n=0;n<ops && violations<5;n++)
        {
            int op=rng.Next(6);bool ok=false;string detail="";
            int count=bag.items.Count;
            switch(op)
            {
                case 0:{if(count==0)break;int i=rng.Next(count);int q=rng.Next(1,Mathf.Max(2,bag.items[i].quantity));ok=bag.Split(i,q);detail=$"{i} x{q}";break;}
                case 1:{if(count<2)break;int a=rng.Next(count),b=rng.Next(count);ok=bag.Move(a,b);detail=$"{a}>{b}";break;}
                case 2:{if(count==0)break;int i=rng.Next(count);int q=rng.Next(1,bag.items[i].quantity+1);ok=bag.Drop(i,q,Front((float)rng.NextDouble()*1.6f-.8f));detail=$"{i} x{q}";break;}
                case 3:{var w=World();if(w.Length==0)break;var l=w[rng.Next(w.Length)];detail=l.itemName+" x"+l.quantity;ok=bag.Collect(l);break;}
                case 4:{if(count==0)break;int i=rng.Next(count);var it=bag.items[i];ok=it.equipped?bag.Unequip(i):it.definition && bag.Equip(i,it.definition.slot);detail=i.ToString();break;}
                case 5:ok=bag.ToggleDraw();break;
            }
            tried[op]++;if(ok)done[op]++;
            history.Enqueue($"{opName[op]} {detail} -> {ok}");if(history.Count>8)history.Dequeue();
            var now=Census();
            string fault=null;
            foreach(var key in start.Keys.Union(now.Keys))
            {
                start.TryGetValue(key,out var a);now.TryGetValue(key,out var b);
                if(a!=b){fault=$"{key}: {a} at the start, {b} now";break;}
            }
            float weight=bag.items.Sum(i=>i.TotalWeight);
            if(fault==null && Mathf.Abs(weight-bag.currentWeight)>.01f)fault=$"carried weight {bag.currentWeight} but the items weigh {weight}";
            if(fault==null && bag.items.Count>bag.capacity)fault=$"{bag.items.Count} stacks in {bag.capacity} slots";
            if(fault==null && bag.items.Any(i=>i.quantity<1 || i.quantity>i.Limit))fault="a stack is empty or over its limit";
            if(fault==null && bag.items.Count(i=>i.equipped && i.definition && i.definition.slot==GearSlot.MainHand)>1)fault="two items equipped in the main hand";
            if(fault!=null)
            {
                violations++;
                QARunner.Fail($"economy: after operation {n+1} ({opName[op]} {detail}): {fault}. Last operations: {string.Join(" | ",history)}");
                start=now;
            }
            if(n%3==0)yield return null;
        }
        QARunner.Info("economy: operations accepted/tried: "+string.Join(", ",opName.Select((s,i)=>$"{s} {done[i]}/{tried[i]}")));
        QARunner.Check(violations==0,$"economy: {ops} random inventory operations created or destroyed nothing ({violations} violations)");
    }
}
