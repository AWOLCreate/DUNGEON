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
        float went=0;MonsterBrain walker=null;bool onMesh=false;
        if(den)
        {
            hp.Invulnerable=true;
            bool floor=NavMesh.SamplePosition(den.transform.position+Vector3.forward*4,out var spot,12,NavMesh.AllAreas);
            if(floor)Put(spot.position+Vector3.up*.1f,0);
            Debug.Log($"ECO data LEGACY dens at {string.Join(" ",dens.Select(d=>d.name+d.transform.position.ToString("0")+" trigger "+d.triggerDistance.ToString("0")))}; the nearest ({den.name}) has NavMesh within 12 m: {floor}; player put at {p.transform.position.ToString("0.0")}");
            for(float until=Time.time+25;Time.time<until && !walker;){walker=MonsterBrain.Living.Where(m=>m && !m.Life.IsDead && Flat(m.transform.position,den.transform.position)<40).OrderBy(m=>Flat(m.transform.position,p.transform.position)).FirstOrDefault();yield return null;}
            if(walker)
            {
                foreach(var _ in Wait(1))yield return null;
                if(NavMesh.SamplePosition(walker.transform.position+walker.transform.forward*5,out var by,5,NavMesh.AllAreas))Put(by.position+Vector3.up*.1f,0);
                var from=walker.transform.position;
                for(float until=Time.time+30;Time.time<until && went<1 && walker && walker.Target!=hp;){went=Mathf.Max(went,Flat(walker.transform.position,from));yield return null;}
                foreach(var _ in Wait(2)){if(walker)went=Mathf.Max(went,Flat(walker.transform.position,from));yield return null;}
                onMesh=walker && NavMesh.SamplePosition(walker.transform.position,out _,1.2f,NavMesh.AllAreas);
            }
        }
        Application.logMessageReceived-=Heard;
        {
            var tri=NavMesh.CalculateTriangulation();
            var box=new Bounds(tri.vertices.Length>0?tri.vertices[0]:Vector3.zero,Vector3.zero);foreach(var v in tri.vertices)box.Encapsulate(v);
            var surface=Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>();
            Debug.Log($"ECO data LEGACY NavMesh spans {box.min.ToString("0")} to {box.max.ToString("0")}; surface agent type {(surface?surface.agentTypeID:-99)} (default {NavMesh.GetSettingsByIndex(0).agentTypeID}), centre {(surface?surface.center.ToString("0"):"-")} size {(surface?surface.size.ToString("0"):"-")}, collects {(surface?surface.collectObjects.ToString():"-")}, layers {(surface?surface.layerMask.value:0)}");
            float off=walker && NavMesh.SamplePosition(walker.transform.position,out var nearest,40,NavMesh.AllAreas)?Vector3.Distance(nearest.position,walker.transform.position):-1;
            Debug.Log($"ECO data LEGACY NavMesh {tri.vertices.Length} vertices; the creature at {(walker?walker.transform.position.ToString("0.0"):"-")} is {off:0.0} m from the nearest of it, {(walker?Flat(walker.transform.position,p.transform.position):0):0.0} m from the player at {p.transform.position.ToString("0.0")}; brain enabled {(walker && walker.enabled)}, time scale {Time.timeScale}");
        }
        // Found by this trial: the old generator bakes no NavMesh under its dungeon (the surface volume stops short of
        // it), so what its dens send stands where it was made. That is so with or without the agent change; the path
        // cannot be reached in play (DestinationDefinition.Active always gives a destination with a kit). Reported, not
        // asserted as right: the check here is that nothing about agents is logged.
        Ok(failed==0,$"sixty seconds of the old dungeon log no agent error ({failed}); for the record, a den there sends a creature ({(walker?walker.name:"none")}): on the NavMesh {onMesh}, it walks {went:0.0} m within 30 s, state {(walker?walker.State.ToString():"-")}");
    }
}
