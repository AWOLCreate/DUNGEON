using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Phase IX M11: creature variants in a real generated dungeon grown over several nights.
//   Unity -batchmode -executeMethod PhaseIXField.Dens     (Dens2, Dens3 for other seeds)
public static partial class PhaseIXField
{
    public static void Dens()=>Begin("dens",7);
    public static void Dens2()=>Begin("dens",11);
    public static void Dens3()=>Begin("dens",23);
    static IEnumerator DensRun()
    {
        while(!KistaWorld.Live)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var world=KistaWorld.Live;
        SenseTuning.Live.hearing=false;
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
        int nights=0;
        for(int night=0;night<3;night++){if(world.Grow())nights++;foreach(var _ in Wait(1.5f))yield return null;}
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
        var plan=world.plan;
        var index=new Dictionary<string,int>();
        for(int i=0;i<plan.rooms.Count;i++)index[plan.rooms[i].id]=i;
        var dens=world.GetComponentsInChildren<HuntSpawner>().Where(d=>d.monster).ToArray();
        bool lawful=true;int varied=0,led=0,unplaced=0;var names=new List<string>();HuntSpawner chosen=null;
        foreach(var den in dens)
        {
            var v=CreatureVariants.Of(den.leader)??CreatureVariants.Of(den.monster);
            if(v==null)continue;
            if(den.leader)led++;else varied++;
            string id=den.name.Split(' ')[0];
            if(!index.TryGetValue(id,out int room)){unplaced++;continue;}
            var r=plan.rooms[room];
            bool night=den.name.Contains("Night");
            // The day a den was chosen is the day its room was built, or the night it arrived.
            int day=night?int.Parse(den.name.Split(' ').Last()):r.day;
            bool ok=r.depth>=v.fromDepth && day>=v.fromDay && (!v.darkOnly || DungeonDarkness.IsDark(plan,room)) && v.tribe==den.monster.tribe && (v.leads?CreatureVariants.Of(den.monster)==null:!den.leader);
            lawful&=ok;
            names.Add($"{v.id}@{id} depth {r.depth:F2} day {day}{(ok?"":" UNLAWFUL")}");
            if(!chosen && !v.leads)chosen=den;
        }
        Ok(nights>=2 && lawful && unplaced==0 && varied+led>0 && varied+led<dens.Length,
            $"a dungeon grown over {nights} nights (seed {plan.seed}, {plan.rooms.Count} rooms, {dens.Length} dens): {varied} dens hold a variant and {led} are led by an Alpha, each deep enough and late enough for what it is, and a Shadow Hound only where the room is dark: {string.Join("; ",names)}");
        // One of them wakes when the player comes.
        var player=Object.FindAnyObjectByType<PlayerAttack>();
        var body=player.GetComponent<CharacterController>();
        player.GetComponent<Health>().ConfigureState(5000,5000,false);
        MonsterBrain met=null;
        if(chosen)
        {
            chosen.triggerDistance=40;
            NavMesh.SamplePosition(chosen.transform.position+Vector3.right*4,out var stand,6,NavMesh.AllAreas);
            body.enabled=false;player.transform.position=stand.position+Vector3.up*.2f;body.enabled=true;Physics.SyncTransforms();
            float until=Time.time+6;
            while(Time.time<until && !met){met=chosen.GetComponentsInChildren<MonsterBrain>().FirstOrDefault();yield return null;}
            foreach(var _ in Wait(.5f))yield return null;
        }
        var worn=met?met.GetComponent<CreatureVariant>():null;
        Ok(met && worn && worn.rule==CreatureVariants.Of(chosen.monster) && worn.Pieces==(worn.Own?0:worn.rule.pieces.Length) && !met.Life.IsDead && met.Life.maxHealth==chosen.monster.hp && NavMesh.SamplePosition(met.transform.position,out _,1.5f,NavMesh.AllAreas),
            met?$"the den at {chosen.name} wakes as the player comes: a {met.data.title} with {met.Life.maxHealth} hp, wearing its {worn?.Pieces} pieces, standing on walkable floor":"no variant den woke");
        SenseTuning.Live.hearing=true;
    }
}
