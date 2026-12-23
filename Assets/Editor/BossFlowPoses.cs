using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Where one blow leaves a boss, and how far that is from where each other blow begins: the measure behind the links of
// SeaBishopFlow.cs and IronColossusFlow.cs. For the pose at a moment of one clip it looks through the wind-up of every
// other clip for the moment that lies nearest, and says how near (root mean square of the joints, in metres).
//   Unity -batchmode -executeMethod BossFlowPoses.Run
public static class BossFlowPoses
{
    public static void Run()
    {
        foreach(var (path,ids) in new[]{
            ("World/Cathedral/Creatures/Crab",SeaBishop.ChapelMoves),("World/Cathedral/Creatures/SeaBishop",SeaBishop.RiteMoves),
            ("World/Hollowdeep/Creatures/Colossus",new[]{"ColossusHammer","ColossusSweep","ColossusRake","ColossusStompL","ColossusStompR","ColossusFaultline","ColossusAdvance"}),
            ("World/Hollowdeep/Creatures/Colossus",new[]{"ColossusCharge","ColossusHook","ColossusPiston","ColossusCrosscutStep","ColossusCrosscut","ColossusVault","ColossusBackdraft","Vent"})})
            Measure(Resources.Load<MonsterDefinition>(path),ids);
        EditorApplication.Exit(0);
    }
    static void Measure(MonsterDefinition d,string[] ids)
    {
        if(!d || !d.prefab){Debug.Log("FLOW FAIL no definition");return;}
        var body=Object.Instantiate(d.prefab.GetComponent<MonsterBrain>().visual,Vector3.zero,Quaternion.identity);
        var m=new MonsterMotion(body,d);
        // The bones that show: no jiggle, no single finger, nothing at the end of a chain of cloth.
        var joints=body.GetComponentsInChildren<Transform>().Where(t=>t!=body.transform && !t.GetComponent<Renderer>() && !new[]{"Sway","Guard","Finger","Thumb","Candle","Hair","Beard","Fan"}.Any(t.name.Contains)).ToArray();
        // A pose, in his own space.
        // Straight from the clip: outside play a blend never gets anywhere, since no time passes.
        var clips=d.clips.ToDictionary(c=>c.name.Split('|')[^1]);
        Vector3[] Pose(string clip,float at){clips[clip].SampleAnimation(body,Mathf.Clamp(at,0,clips[clip].length));return joints.Select(t=>body.transform.InverseTransformPoint(t.position)).ToArray();}
        static float Off(Vector3[] a,Vector3[] b){float s=0;for(int i=0;i<a.Length;i++)s+=(a[i]-b[i]).sqrMagnitude;return Mathf.Sqrt(s/a.Length);}
        var strikes=ids.ToDictionary(i=>i,i=>d.attacks.FirstOrDefault(a=>a.id==i));
        var ways=new Dictionary<string,List<(float at,Vector3[] pose)>>();
        foreach(var id in ids){var l=new List<(float,Vector3[])>();float start=strikes[id]?.startup??m.Length(id)*.5f;for(float t=0;t<=start-.45f;t+=.05f)l.Add((t,Pose(id,t)));ways[id]=l;}
        var idle=Pose("Idle",0);
        Debug.Log($"FLOW {d.name}: {joints.Length} joints");
        foreach(var from in ids)
        {
            var s=strikes[from];float land=s!=null?s.startup+s.active:m.Length(from);
            foreach(float late in new[]{0,.2f,.45f,.8f})
            {
                float at=land+late;if(at>m.Length(from))break;
                var here=Pose(from,at);
                Debug.Log($"FLOW {from} at {at:0.00} (landed +{late:0.00}, rest {Off(here,idle):0.00}): "+string.Join("  ",ids.Where(x=>x!=from && ways[x].Count>0).Select(x=>{var best=ways[x].OrderBy(w=>Off(w.pose,here)).First();return $"{x}@{best.at:0.00}={Off(best.pose,here):0.00}/{Off(ways[x][0].pose,here):0.00}";})));
            }
        }
        Object.DestroyImmediate(body);
    }
}
