using System.Collections;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// QA agent: one night at the caravan in the real dungeon scene.
//   - Does an item the player has just put down outside the caravan gain value overnight? (QA-002)
//   - Does a night add rooms, keep the old ones, and leave collected loot collected?
public static class QAOvernight
{
    public static IEnumerator Run()
    {
        for(int i=0;i<300 && !KistaWorld.Live;i++)yield return null;
        var world=KistaWorld.Live;
        var p=Object.FindAnyObjectByType<PlayerAttack>();
        var zone=Object.FindAnyObjectByType<CaravanZone>();
        if(!world || !p || !zone){QARunner.Fail($"overnight: scene not ready (world {(bool)world}, player {(bool)p}, caravan {(bool)zone})");yield break;}
        var bag=p.GetComponent<Inventory>();
        var motor=p.GetComponent<CharacterController>();
        var def=DestinationDefinition.Active.biome.spoils.First(d=>d && d.worldPrefab);
        for(int i=0;i<20;i++)yield return null;

        // Collect one piece of the dungeon's own loot so we can see whether the night brings it back.
        var native=world.GetComponentsInChildren<LootItem>().FirstOrDefault(l=>!l.Claimed);
        string nativeName=native?native.name:null;
        bool collected=native && bag.Collect(native);
        yield return null;

        // Put one item down the way a player does, from a spot outside the caravan's cargo zone.
        bag.AddItem(def.Create(1));
        var home=p.transform.position;
        var bounds=zone.GetComponent<Collider>().bounds;
        LootItem put=null;
        foreach(var dir in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left})
        {
            var spot=bounds.center+Vector3.Scale(dir,bounds.extents)+dir*3.5f;
            if(!Physics.Raycast(spot+Vector3.up*3,Vector3.down,out var ground,8,~0,QueryTriggerInteraction.Ignore))continue;
            motor.enabled=false;p.transform.SetPositionAndRotation(ground.point+Vector3.up*.1f,Quaternion.LookRotation(dir));motor.enabled=true;
            Physics.SyncTransforms();
            yield return null;
            int index=bag.items.FindLastIndex(i=>i.definition==def && !i.equipped);
            var before=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude);
            if(!bag.Drop(index,1,p.transform.position+p.transform.forward*1.05f+Vector3.up*.72f))continue;
            yield return null;
            put=Object.FindObjectsByType<LootItem>(FindObjectsInactive.Exclude).FirstOrDefault(l=>!before.Contains(l) && l.definition==def);
            if(put)break;
        }
        if(!put){QARunner.Fail("overnight: could not put an item down outside the caravan; value test not run");yield break;}
        for(int i=0;i<40;i++)yield return null;
        bool outside=!zone.ContainsLoot(put);
        float distance=Vector3.Distance(put.transform.position,bounds.ClosestPoint(put.transform.position));
        int valueBefore=put.value;
        QARunner.Info($"overnight: put down {put.itemName} worth {valueBefore}, {distance:F1} m from the caravan zone, outside it: {outside}, marked as player-dropped: {put.Loose}");

        motor.enabled=false;p.transform.position=home;motor.enabled=true;
        Physics.SyncTransforms();
        yield return null;
        int rooms=world.Rooms.Length,day=RunManager.Instance.currentDay;
        var firstRoom=world.Rooms[0];
        bool slept=RunManager.Instance.StayOvernightAtCaravan();
        for(int i=0;i<5;i++)yield return null;
        QARunner.Check(slept && RunManager.Instance.currentDay==day+1,"overnight: the night was spent and the day advanced");
        QARunner.Check(world.Rooms.Length>rooms && world.Rooms[0]==firstRoom && world.Unreachable==0,
            $"overnight: the night added rooms ({rooms} to {world.Rooms.Length}), kept the first room, and left nothing unreachable");
        if(collected)QARunner.Check(!world.GetComponentsInChildren<LootItem>().Any(l=>l.name==nativeName),"overnight: loot collected yesterday did not come back");
        else QARunner.Info("overnight: no dungeon loot could be collected beforehand, so the come-back check was not run");
        if(!put){QARunner.Fail("overnight: the item put down vanished during the night");yield break;}
        int valueAfter=put.value;
        bool taken=bag.Collect(put);
        QARunner.Info($"overnight: value {valueBefore} before the night, {valueAfter} after; picked up again: {taken}");
        QARunner.Check(!outside || valueAfter==valueBefore,$"overnight: an item the player put down beside the caravan does not gain value while they sleep ({valueBefore} to {valueAfter})");
    }
}
