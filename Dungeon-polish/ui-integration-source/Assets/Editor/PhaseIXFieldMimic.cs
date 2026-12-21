using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Phase IX M12: Mimics in generated dungeons, checked in the real scene.
//   Unity -batchmode -executeMethod PhaseIXField.Lurk       seed 7 with every unlocked treasury chest made a Mimic, and one of them met
//   Unity -batchmode -executeMethod PhaseIXField.Lurk2/3    seeds 11 and 23 at the shipped odds: what stands there is what the seed says
public static partial class PhaseIXField
{
    public static void Lurk()=>Begin("mimics",7);
    public static void Lurk2()=>Begin("mimics0",11);
    public static void Lurk3()=>Begin("mimics0",23);
    static IEnumerator LurkRun(bool forced)
    {
        var rules=MimicTuning.Live;
        if(forced){rules.chance=rules.deep=1;rules.minDepth=0;}
        while(!KistaWorld.Live)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var world=KistaWorld.Live;
        SenseTuning.Live.hearing=false;
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
        if(forced)
        {
            // The dungeon was furnished before this suite could change the odds: its fixtures are cleared and laid again.
            var fix=DungeonFixtures.Live;
            foreach(var c in fix.Placed)if(c)Object.Destroy(c.gameObject);
            foreach(var key in Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).Where(l=>l.name.Contains(".key ")))Object.Destroy(key.gameObject);
            fix.Placed.Clear();
            yield return null;
            typeof(DungeonFixtures).GetField("built",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(fix,0);
            foreach(var _ in Wait(1))yield return null;
        }
        int nights=0,undone=0;
        void Heard(string text,string trace,LogType kind){if(text.Contains("rolled back")||text.Contains("IX fixtures skipped"))undone++;}
        Application.logMessageReceived+=Heard;
        for(int night=0;night<3;night++){if(world.Grow())nights++;foreach(var _ in Wait(1.5f))yield return null;}
        foreach(var _ in Wait(2))yield return null;
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
        Application.logMessageReceived-=Heard;
        var plan=world.plan;var rooms=world.Rooms;
        var index=new Dictionary<string,int>();
        for(int i=0;i<plan.rooms.Count;i++)index[plan.rooms[i].id]=i;
        int RoomOf(string name){int cut=name.LastIndexOf('.');return cut>0 && index.TryGetValue(name[..cut],out int i)?i:-1;}
        var placed=DungeonFixtures.Live.Placed.Where(c=>c).ToArray();
        var lures=placed.OfType<MimicLure>().ToArray();
        var chests=placed.OfType<TreasureChest>().Where(c=>RoomOf(c.name)>=0 && plan.rooms[RoomOf(c.name)].theme=="Treasury").ToArray();
        bool Rolled(int room)=>CreatureVariants.Stream(plan.seed,0,room+8642).NextDouble()<Mimic.Odds(plan.rooms[room].depth);
        bool lawful=true;var notes=new List<string>();
        foreach(var l in lures)
        {
            int room=RoomOf(l.name);
            bool ok=room>=0 && plan.rooms[room].theme=="Treasury" && Rolled(room) && !chests.Any(c=>RoomOf(c.name)==room) && l.owner && l.owner.Disguised && !l.owner.GetComponent<MonsterBrain>().isActiveAndEnabled &&
                l.owner.loot.Count+l.owner.forged.Count>=1 && l.needs=="" && NavMesh.SamplePosition(l.transform.position,out _,1.5f,NavMesh.AllAreas);
            lawful&=ok;
            notes.Add($"{l.name} depth {(room>=0?plan.rooms[room].depth:-1):F2} holding {l.owner.loot.Count+l.owner.forged.Count}{(ok?"":" UNLAWFUL")}");
        }
        // A chest stays a chest when it is locked, or when its own roll says so.
        foreach(var c in chests)lawful&=c.needs!="" || !Rolled(RoomOf(c.name));
        int treasuries=plan.rooms.Count(r=>r.theme=="Treasury");
        Ok(nights>=2 && undone==0 && lawful && (!forced || lures.Length>=1),
            $"seed {plan.seed} grown over {nights} nights ({plan.rooms.Count} rooms, {treasuries} treasuries){(forced?", with every unlocked treasury chest made a Mimic":", at the shipped odds")}: {lures.Length} Mimics and {chests.Length} real chests ({chests.Count(c=>c.needs!="")} locked) stand exactly where the seed says; each Mimic sits on walkable floor in a treasury with no chest beside it, holding what the chest would have held and more ({string.Join("; ",notes)})");
        if(!forced){SenseTuning.Live.hearing=true;yield break;}

        // --- One of them is met -----------------------------------------------------------------------------------------
        var player=Object.FindAnyObjectByType<PlayerAttack>();
        var body=player.GetComponent<CharacterController>();
        var life=player.GetComponent<Health>();
        life.ConfigureState(5000,5000,false);
        var lure=lures.FirstOrDefault();
        if(!lure){Ok(false,"no Mimic to meet");yield break;}
        var m=lure.owner;var mind=m.GetComponent<MonsterBrain>();
        var start=rooms[0].position;
        bool way=Walk(start,m.transform.position+m.transform.forward*1.8f);
        NavMesh.SamplePosition(m.transform.position+m.transform.forward*1.8f,out var stand,2,NavMesh.AllAreas);
        body.enabled=false;player.transform.SetPositionAndRotation(stand.position+Vector3.up*.2f,Quaternion.LookRotation(Vector3.ProjectOnPlane(m.transform.position-stand.position,Vector3.up)));body.enabled=true;Physics.SyncTransforms();
        foreach(var _ in Wait(1.2f))yield return null;
        bool waits=m.Disguised && m.Stirred>=1 && m.Reveals==0;
        bool offered=lure.Usable(player,out string why) && lure.Verb(player)=="Open chest";
        int held=m.loot.Count+m.forged.Count,before=life.CurrentHealth;
        bool used=lure.Use(player);
        float until=Time.time+4;
        while(Time.time<until && life.CurrentHealth>=before)yield return null;
        int bitten=before-life.CurrentHealth;
        Ok(way && waits && offered && used && m.Ambushes==1 && !m.Disguised && bitten>0,
            $"{lure.name} can be walked to from the gate; it stirs as the player comes up and offers \"Open chest\"; opened, it bites for {bitten} health");
        mind.Life.TakeDamage(99999);
        foreach(var _ in Wait(.5f))yield return null;
        bool spilled=m.Spilled.Count(l=>l)==held && held>=1 && lure.State==2;
        // The room built again in the same expedition: the Mimic that was killed is not there.
        var again=Mimic.Place(world.transform,lure.id,m.transform.position+m.transform.right*3,m.transform.rotation);
        yield return null;
        DungeonFixtures.Recall(again.lure);
        yield return null;yield return null;
        Ok(spilled && !again,$"killed, it leaves the {held} things it had swallowed on the floor ({string.Join(", ",m.Spilled.Where(l=>l).Select(l=>l.itemName))}); the expedition remembers it is dead");
        SenseTuning.Live.hearing=true;
    }
}
