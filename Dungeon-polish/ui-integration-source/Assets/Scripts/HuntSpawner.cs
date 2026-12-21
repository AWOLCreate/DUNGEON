using System.Collections.Generic;
using UnityEngine;

public sealed class HuntSpawner : MonoBehaviour
{
    public MonsterDefinition monster;
    // Takes the first place in the den when set: a pack leader among its ordinary pack.
    public MonsterDefinition leader;
    [Min(1)] public int count=1,maximum=3;
    public float delay,triggerDistance;
    public bool respawn;
    public float resetAfter=12;
    // The spoil the first creature from this den guards (MonsterRage: a Brute comes for whoever takes it).
    public LootItem hoard;
    readonly List<MonsterBrain> actors=new();
    float next;
    int sent;
    public bool Complete=>sent>=count && actors.Count==0;
    // Section 49: a den that has not sent yet is the abstract record of its creatures. The population ledger reads these.
    public int Sent=>sent;
    public int Pending=>enabled && monster?Mathf.Max(0,count-sent):0;
    // Came after the day's first population (a night arrival, a reinforcement): counted, but not part of the initial figure.
    public bool addition;
    // Section 51D: its den site (a nest, a crypt, an altar) has been destroyed. What it had not sent never comes, and it
    // does not fill again. The creatures already out are unaffected.
    public bool Closed {get;private set;}
    public int Cancelled {get;private set;}
    public void Close(){if(Closed)return;Closed=true;Cancelled=Mathf.Max(0,count-sent);count=sent;respawn=false;}
    // Section 37.13, a saved expedition taken up again: the den has already sent this many, and these are its creatures.
    public void Resume(int already,bool closed){sent=Mathf.Clamp(already,0,count);if(closed)Close();}
    public void Adopt(MonsterBrain actor){if(actor && !actors.Contains(actor))actors.Add(actor);}
    void Start(){next=Time.time+delay;}
    void Update()
    {
        if(!monster || !monster.prefab || Time.time<next)return;
        actors.RemoveAll(a=>!a || a.Life.IsDead);
        if(actors.Count>=maximum)return;
        if(Complete)
        {
            if(!respawn){enabled=false;return;}
            sent=0;next=Time.time+resetAfter;return;
        }
        if(sent>=count || RunManager.Instance && RunManager.Instance.EnemiesTemporarilyDisabled)return;
        if(DungeonParty.Guest)return;
        var player=DungeonParty.Nearest(transform.position);
        if(triggerDistance>0 && (!player || Vector3.Distance(player.transform.position,transform.position)>triggerDistance)){next=Time.time+.3f;return;} // RR-010: an idle den looks again a few times a second, not every frame
        if(!Space(transform.position,monster.radius,monster.height,out var spot)){next=Time.time+1;return;}
        var rot=transform.rotation;
        if(player)
        {
            var dir=Vector3.ProjectOnPlane(player.transform.position-spot,Vector3.up);
            if(dir.magnitude>.1f)rot=Quaternion.LookRotation(dir);
        }
        var actor=CreatureVariants.Spawn(leader && sent==0?leader:monster,spot,rot,transform);
        if(hoard && sent==0 && actor && actor.GetComponent<MonsterBrain>() is MonsterBrain keeper)keeper.Hoard=hoard;
        actors.Add(actor);sent++;
        next=Time.time+delay;
    }
    // Section 45: the den sends one of its own places straight to an ambush post (overnight). It is the same creature the den
    // would have sent: counted once, a child of this den on the population books, and the den sends one fewer later.
    public MonsterBrain SendTo(Vector3 at,Quaternion rot)
    {
        if(!monster || !monster.prefab || sent>=count)return null;
        var actor=CreatureVariants.Spawn(leader && sent==0?leader:monster,at,rot,transform);
        if(actor){actors.Add(actor);sent++;}
        return actor;
    }
    public static bool Space(Vector3 center,float radius,float height,out Vector3 spot)
    {
        for(int i=0;i<60;i++)
        {
            var probe=center+Vector3.up*.6f+Quaternion.Euler(0,i*137,0)*Vector3.forward*(.092f*i);
            if(!Physics.Raycast(probe,Vector3.down,out var h,1.65f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
               h.normal.y<.83f || h.collider.GetComponentInParent<Health>() || h.collider.GetComponentInParent<LootItem>() ||
               h.collider.GetComponentInParent<DungeonTrap>())continue;
            spot=h.point;
            // A body wider than it is tall (a spider) is one sphere resting on the floor, not a capsule sunk into it.
            if(!Physics.CheckCapsule(spot+Vector3.up*(radius+.06f),spot+Vector3.up*Mathf.Max(height-radius,radius+.06f),radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
        }
        spot=center;return false;
    }
    public static HuntSpawner Place(Tribe tribe,Vector3 position,Transform parent)
    {
        var spawner=new GameObject(tribe+" den").AddComponent<HuntSpawner>();
        spawner.transform.SetParent(parent,false);
        spawner.transform.position=position;
        spawner.monster=Resources.Load<MonsterDefinition>("Hunt/"+tribe);
        return spawner;
    }
}
