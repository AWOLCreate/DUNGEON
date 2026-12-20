using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// Pass 6: the first game's generator (no ruins), the only caller of DungeonGenerationDirector.SpawnEnemy.
//   -executeMethod EcologyCheck.Legacy
// Since pass 5 the scene's Enemy template has its NavMeshAgent off and SpawnEnemy switches it on. What this trial found:
// SpawnEnemy cannot be reached while the hunt definitions (Scavenger, Hound, Brute) exist, which is always: the old
// generator too puts the template away and sets dens. So the trial reads what that path builds now: no ruins, the
// template put away with its agent off, dens whose creatures come out and walk, and no agent error.
public static partial class EcologyCheck
{
    public static void Legacy()
    {
        Begin("legacy",Dungeon);
        SessionState.SetBool("Kista.Legacy",true);
    }
    static IEnumerator<object> LegacyRun()
    {
        int failed=0;
        void Heard(string text,string trace,LogType kind){if(text.Contains("Failed to create agent") || text.Contains("can only be called on an active agent"))failed++;}
        Application.logMessageReceived+=Heard;
        foreach(var _ in FindPlayer(false))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        foreach(var _ in Wait(3))yield return null;
        SessionState.EraseBool("Kista.Legacy");
        var old=Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        var template=old.FirstOrDefault();
        var agent=template?template.GetComponent<NavMeshAgent>():null;
        var dens=Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None);
        bool hunt=Resources.Load<MonsterDefinition>("Hunt/Scavenger") && Resources.Load<MonsterDefinition>("Hunt/Hound") && Resources.Load<MonsterDefinition>("Hunt/Brute");
        Ok(!KistaWorld.Live && hunt && old.Length==1 && template && !template.gameObject.activeSelf && agent && !agent.enabled && dens.Length>=3,
            $"the old generator (no ruins: {!KistaWorld.Live}) sends out none of the first game's enemies while the hunt definitions exist ({hunt}): {old.Length} EnemyAI in the scene, the template '{(template?template.name:"none")}' put away (active {(template && template.gameObject.activeSelf)}) with its agent off ({(agent && !agent.enabled)}); {dens.Length} dens set instead");
        // A den near the player sends its creatures, and one comes at him over the old floor.
        var den=dens.OrderBy(d=>Flat(d.transform.position,p.transform.position)).FirstOrDefault();
        float went=0;MonsterBrain walker=null;
        if(den)
        {
            hp.Invulnerable=true;
            if(NavMesh.SamplePosition(den.transform.position+Vector3.forward*4,out var spot,6,NavMesh.AllAreas))Put(spot.position+Vector3.up*.1f,0);
            for(float until=Time.time+20;Time.time<until && !walker;){walker=MonsterBrain.Living.FirstOrDefault(m=>!m.Life.IsDead);yield return null;}
            if(walker){var from=walker.transform.position;foreach(var _ in Wait(5)){went=Mathf.Max(went,Flat(walker.transform.position,from));yield return null;}}
        }
        Application.logMessageReceived-=Heard;
        Ok(walker && (went>.5f || walker.Target==hp) && failed==0,$"a den of the old dungeon sends a creature ({(walker?walker.name:"none")}): it walks {went:0.0} m in 5 s, state {(walker?walker.State.ToString():"-")}, after the player {(walker && walker.Target==hp)}; agent errors logged: {failed}");
    }
}
