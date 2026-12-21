using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// R51B.37 (section 51B, multiplayer readiness tested locally): one authority for executions, loot, traps and the night.
// Multiplayer itself is on hold (network play UNVERIFIED); this checks the single-writer rules a host relies on, in solo.
//   SuperCheck.Authority   (CombatLab scene)
public static partial class SuperCheck
{
    public static void Authority()=>Begin("authority",CombatLabBuild.Scene);

    static IEnumerator<object> AuthorityRun()
    {
        foreach(var _ in FindPlayer(false))yield return null;
        Time.captureFramerate=30;
        hp.ConfigureState(900,900,false);
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        var arena=new Vector3(0,.12f,-16);
        Put(arena,0);
        Physics.SyncTransforms();
        yield return null;
        MonsterBrain Spawn(string tribe,Vector3 at)=>Object.Instantiate(Resources.Load<MonsterDefinition>("Hunt/"+tribe).prefab,at,Quaternion.Euler(0,180,0)).GetComponent<MonsterBrain>();

        // 1. Executions: one reservation per body. A second claimant is refused while the first holds it; freed, it is open.
        var body=Spawn("Scavenger",arena+Vector3.forward*2);
        yield return null;yield return null;
        body.enabled=false;
        var first=new GameObject("claimant A");var second=new GameObject("claimant B");
        int refused0=ExecutionLedger.Refused;
        bool a=ExecutionLedger.Reserve(body,first),aAgain=ExecutionLedger.Reserve(body,first),b=ExecutionLedger.Reserve(body,second);
        var holder=ExecutionLedger.Holder(body);
        ExecutionLedger.Free(body,second);var stillA=ExecutionLedger.Holder(body);
        ExecutionLedger.Free(body,first);bool bAfter=ExecutionLedger.Reserve(body,second);
        ExecutionLedger.FreeAll(second);
        Ok(a && aAgain && !b && holder==first && stillA==first && bAfter && ExecutionLedger.Refused==refused0+1 && ExecutionLedger.Holder(body)==null,
            $"[R51B.37] executions: one holder per body: A takes it ({a}, again {aAgain}), B is refused ({!b}, refusals +{ExecutionLedger.Refused-refused0}), B cannot free A's hold ({stillA==first}), after A frees it B may take it ({bAfter}); none left held");
        Object.Destroy(first);Object.Destroy(second);Object.Destroy(body.gameObject);
        yield return null;

        // 2. Loot: a thing on the floor is collected once. A second Collect of the same item (a double press, a second
        //    player's press arriving late) adds nothing.
        var bag=p.GetComponent<Inventory>();
        var def=Resources.LoadAll<ItemDefinition>("Loadout").First(d=>d.worldPrefab && d.weight<=2);
        var loot=Object.Instantiate(def.worldPrefab,arena+Vector3.forward+Vector3.up*.3f,Quaternion.identity).GetComponent<LootItem>();
        loot.SetData(def.Create());
        yield return null;
        int have0=bag.items.Where(i=>i.definition==def).Sum(i=>i.quantity);
        bool got=bag.Collect(loot),gotAgain=bag.Collect(loot);
        yield return null;
        bool gotAfter=loot && bag.Collect(loot);
        int have1=bag.items.Where(i=>i.definition==def).Sum(i=>i.quantity);
        Ok(got && !gotAgain && !gotAfter && have1==have0+1,$"[R51B.37] loot: one pickup per item: first Collect {got}, the same frame again {gotAgain}, next frame {gotAfter}; {def.name} in the pack {have0} -> {have1}");

        // 3. Traps: a tripwire fires once; a second trip of the spent wire changes nothing.
        var wire=Tripwire.Make(null,"auth-wire","auth",arena+new Vector3(-6,0,6),arena+new Vector3(-4,0,6),arena.y+3,Tripwire.Payload.Alarm,false,7);
        yield return null;yield return null;
        int fired0=wire.Fired;
        wire.Trip("player");var state1=wire.State;int fired1=wire.Fired;
        wire.Trip("Scavenger");int fired2=wire.Fired;
        Ok(state1==TrapState.Triggered && fired1==fired0+1 && fired2==fired1 && wire.TrippedBy=="player",$"[R51B.37] traps: one state change per trigger: tripped by the player ({state1}, fired {fired0}->{fired1}); a second trip of the spent wire does nothing (fired {fired2}, still by '{wire.TrippedBy}')");
        Object.Destroy(wire.gameObject);
        yield return null;

        // 4. Host gates: the trap and loot writers refuse when this machine is a guest. In solo DungeonParty.Guest is false;
        //    the gates are read from the code paths above (Collect and Trip both begin with the guest test).
        Data($"AUTHORITY DungeonParty.Guest {DungeonParty.Guest}, TrapMechanism.Host {TrapMechanism.Host} (network play on hold, UNVERIFIED)");
        Ok(!DungeonParty.Guest && TrapMechanism.Host,"[R51B.37] solo is its own host: the trap and loot writers run here and nowhere else (guest paths not exercised: multiplayer on hold)");
    }
}
