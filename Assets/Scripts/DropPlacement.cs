using UnityEngine;

// Section 30: dropped items land on reachable ground, never inside walls or through floors. Tries the requested point, then
// a ring of points around the dropper (ahead first), then at the feet. A point qualifies when the dropper can see it from
// the chest, solid ground lies under it within a step of the dropper's own floor height, and the item's box fits there.
// The item is placed resting on that ground (a hair above), so its rigidbody never starts inside or under a floor.
public static class DropPlacement
{
    static readonly RaycastHit[] hits=new RaycastHit[12];
    static readonly Collider[] overlaps=new Collider[16];
    static readonly float[] Ring={0,40,-40,80,-80,120,-120,160,-160};
    public static int Searches {get;private set;}
    public static int Fallbacks {get;private set;}

    static bool Mine(Transform t,Transform owner,Transform item)=>t.IsChildOf(owner) || item && t.IsChildOf(item);
    static bool Floor(Vector3 above,Transform owner,Transform item,out RaycastHit floor)
    {
        floor=default;
        int n=Physics.RaycastNonAlloc(above,Vector3.down,hits,2.6f,~0,QueryTriggerInteraction.Ignore);
        float best=float.MaxValue;bool found=false;
        for(int i=0;i<n;i++)
        {
            var h=hits[i];
            if(Mine(h.collider.transform,owner,item) || h.collider.GetComponentInParent<Health>() || h.collider.attachedRigidbody && !h.collider.attachedRigidbody.isKinematic)continue;
            if(h.normal.y<.55f)continue;     // too steep to rest on
            if(h.distance<best){best=h.distance;floor=h;found=true;}
        }
        return found;
    }
    static bool Seen(Vector3 from,Vector3 to,Transform owner,Transform item)
    {
        var d=to-from;
        int n=Physics.RaycastNonAlloc(from,d.normalized,hits,d.magnitude,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(!Mine(hits[i].collider.transform,owner,item))return false;
        return true;
    }
    static bool Fits(Vector3 centre,Vector3 extents,Transform owner,Transform item)
    {
        int n=Physics.OverlapBoxNonAlloc(centre,extents*.98f,overlaps,Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(!Mine(overlaps[i].transform,owner,item))return false;
        return true;
    }
    // extents: half size of the item's collider box. Returns the centre to put the item at.
    public static bool Find(Transform owner,Vector3 desired,Vector3 extents,Transform item,out Vector3 placed)
    {
        Searches++;
        placed=desired;
        var eye=owner.position+Vector3.up*.95f;
        float feet=owner.position.y;
        var ahead=Vector3.ProjectOnPlane(owner.forward,Vector3.up).normalized;
        if(ahead.sqrMagnitude<.01f)ahead=Vector3.forward;
        for(int k=0;k<11;k++)
        {
            Vector3 c;
            if(k==0)c=desired;
            else if(k<10)c=owner.position+Quaternion.AngleAxis(Ring[k-1],Vector3.up)*ahead*.85f+Vector3.up*.6f;
            else c=owner.position+ahead*.25f+Vector3.up*.6f;
            if(!Seen(eye,c,owner,item))continue;
            if(!Floor(c+Vector3.up*.4f,owner,item,out var floor))continue;
            if(Mathf.Abs(floor.point.y-feet)>1.1f)continue;
            var centre=floor.point+Vector3.up*(extents.y+.02f);
            if(!Fits(centre,extents,owner,item))continue;
            placed=centre;
            if(k>0)Fallbacks++;
            return true;
        }
        return false;
    }
}
