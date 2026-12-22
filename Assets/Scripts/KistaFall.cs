using UnityEngine;

// Phase VIII+ item 100: the Sovereign's death and what he leaves.
// The fight ends at once: every hazard in the hall is cleared (on guests too), his attacks stop, the bars in
// the doorways fall and the azure braziers go out (both follow plan.defeated on every machine). The blade falls, he
// goes down onto his knees and folds, the fire in his armour recedes and dies, and the crown tilts. Then the rewards
// appear, once, and what is left of him can be carved for the pieces of his armour and blade.
public sealed partial class KistaSovereign
{
    [Header("Death and rewards")]
    // Dropped beside him: Resources/Kista/Royal<key>.
    public string[] drops={"Diadem","Heart","Signet"};
    [Range(0,1)] public float shardChance=.5f;
    public int RewardsDropped {get;private set;}
    public bool ShardDropped {get;private set;}
    public ItemDefinition SetDropped {get;private set;}
    public bool Fallen {get;private set;}
    public bool LightOut {get;private set;}
    Vector3 Chest=>motion.Point("Core");
    Carvable remains;
    void Remains(MonsterDefinition d)
    {
        remains=gameObject.AddComponent<Carvable>();
        remains.Bind(Life,d,1.2f);
    }
    void Fall()
    {
        float t=Age,length=motion.Length("Death");
        Settle();
        motion.Play("Death",t/length,1,fallen);
        light.Blade(0);
        if(!LightOut)light.Fade(1-Mathf.Clamp01(t/2.4f));
        if(t<length+1)
        {
            // The point finds the floor, and then the knees. All that is heard of it is one piece (KingDeath), made to this clip.
            if(Mark(1.15f)){var tip=motion.Point("Tip");HuntCue.Burst(new Vector3(tip.x,transform.position.y+.1f,tip.z),new(1,.62f,.25f),10,Vector3.up);}
            if(Mark(2.12f))Dust(transform.position,14,.9f);
        }
        if(!LightOut && t>=2.45f)
        {
            LightOut=true;
            if(light.Unbound)
            {
                HuntCue.Burst(Chest,new Color(.4f,.78f,1),30,Vector3.up*.5f);RoyalBloom.Run(transform.position+Vector3.up*.03f,.5f,7,1.4f,.8f,1);
            }
            light.Out();
        }
        if(t<length+1 && Mark(3.1f))Dust(transform.position,11,.7f);
        if(t>length-.2f && !paid){paid=true;Reward();}
    }
    void Reward()
    {
        Fallen=true;
        if(DungeonParty.Guest)return;
        var rng=world.plan.Stream(4100+world.plan.boss);
        var items=new System.Collections.Generic.List<ItemDefinition>();
        foreach(var key in drops)
        {
            var item=Resources.Load<ItemDefinition>("Kista/Royal"+key);
            if(item && item.worldPrefab)items.Add(item);
        }
        // One rare Skill Shard, decided by the plan so it cannot be rerolled.
        if(rng.NextDouble()<shardChance && SkillShards.Pick(rng) is ItemDefinition shard && shard.worldPrefab){items.Add(shard);ShardDropped=true;}
        // Half the time, one piece of the Sovereign set, on dice of its own (EquipmentSets).
        if(EquipmentSets.Boss(world.plan.Stream(4180+world.plan.boss),DestinationDefinition.Active?DestinationDefinition.Active.id:"kista") is ItemDefinition royal){items.Add(royal);SetDropped=royal;}
        for(int i=0;i<items.Count;i++)
        {
            var at=transform.position+Vector3.up+Quaternion.Euler(0,360f*i/items.Count,0)*transform.right*1.6f;
            var loot=Instantiate(items[i].worldPrefab,at,Quaternion.identity);
            loot.GetComponent<LootItem>().SetData(items[i].Create());
            RewardsDropped++;
        }
        // What is left of him can be carved, once.
        hull.height=1.1f;hull.radius=.55f;hull.center=Vector3.up*.55f;hull.enabled=true;
        remains.EnableCarving();
    }
}

public sealed partial class KistaWorld
{
    bool sawFight,sawFall;
    float fallShown;
    void FallNotice(float x,float y,float width)
    {
        if(plan.awake)sawFight=true;
        if(plan.defeated && !sawFall){sawFall=true;if(sawFight)fallShown=Time.time+8;}
        if(Time.time<fallShown)GUI.Box(new(x,y,width,29),FallLine+"    /    The hall is open");
    }
}
