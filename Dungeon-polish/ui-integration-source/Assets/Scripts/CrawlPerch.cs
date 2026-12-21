using System.Collections.Generic;
using UnityEngine;

// Phase X milestone 13 (section 43): the Deepcrawler's own traversal architecture.
// A perch is a validated place on a ceiling, with everything a Deepcrawler needs to use it laid out and checked:
//   Foot:     walkable floor under the perch, where it lands when it drops and where it starts to climb.
//   WallBase: the foot of the seam, a strip of wall checked to be solid from floor to ceiling.
//   Ceiling:  the ceiling point over the foot, with a clear drop column between the two.
// Perches of one network share a room and a continuous ceiling, so crawling between them never passes through rock.
// The seam is drawn on the wall (a dark mineral vein with faint amber glints) so a player can learn to read it.
public sealed class CrawlPerch : MonoBehaviour
{
    public static readonly List<CrawlPerch> All=new();
    public int network,room;
    public Vector3 Foot,WallBase,Ceiling,Normal;
    public float Height=>Ceiling.y-Foot.y;
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
}
