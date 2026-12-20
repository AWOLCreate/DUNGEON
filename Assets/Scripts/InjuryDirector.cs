using UnityEngine;

// Installs the injury pieces on every player body at runtime (no prefab or scene edits), ages the blood marks, and owns
// the local player's heartbeat and vignette. Players: anything with a PlayerAttack (local and remote copies alike; the
// heartbeat and vignette only ever follow DungeonParty.Local).
public sealed class InjuryDirector : MonoBehaviour
{
    static InjuryDirector live;
    float nextScan;
    public static Heartbeat Heart=>live?live.heart:null;
    public static InjuryVignette Vignette=>live?live.vignette:null;
    Heartbeat heart;InjuryVignette vignette;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(live)return;
        var o=new GameObject("Injury Director");
        DontDestroyOnLoad(o);
        live=o.AddComponent<InjuryDirector>();
    }
    public static InjuryDirector Ensure(){if(!live)Install();return live;}
    void Awake()
    {
        heart=gameObject.AddComponent<Heartbeat>();
        vignette=gameObject.AddComponent<InjuryVignette>();
    }
    public static void Equip(GameObject player)
    {
        if(!player)return;
        if(!player.GetComponent<Health>())return;
        InjuryState.Of(player.transform);
        BloodTrail.Of(player.transform);
        if(player.GetComponent<CombatController>())HitReaction.Of(player.GetComponent<CombatController>());
        if(!player.GetComponent<InjuryPosture>())player.AddComponent<InjuryPosture>();
    }
    void Update()
    {
        BloodDecals.Tick();
        if(Time.unscaledTime<nextScan)return;
        nextScan=Time.unscaledTime+.5f;
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsInactive.Exclude))Equip(p.gameObject);
    }
}
