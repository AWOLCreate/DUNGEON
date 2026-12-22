using System.Collections.Generic;
using UnityEngine;

// Phase X milestone 14 (section 47): a channel of molten metal in the Eternal Foundry's floor.
// It glows, so it is never a surprise; whoever stands in it catches fire, at most once a second.
[RequireComponent(typeof(BoxCollider))]
public sealed class MoltenChannel : MonoBehaviour
{
    public static readonly List<MoltenChannel> All=new();
    public int Burns {get;private set;}
    public float every=1;
    BoxCollider area;
    readonly Dictionary<Health,float> next=new();
    void Awake(){area=GetComponent<BoxCollider>();area.isTrigger=true;}
    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    public bool Inside(Vector3 point)
    {
        var p=transform.InverseTransformPoint(point)-area.center;
        var h=area.size*.5f;
        return Mathf.Abs(p.x)<=h.x && Mathf.Abs(p.z)<=h.z && p.y>=-h.y-.2f && p.y<=h.y;
    }
    void Update()
    {
        FxWorks.Lava(this,area);
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
        {
            if(!p.TryGetComponent<Health>(out var h) || h.IsDead || !Inside(p.transform.position))continue;
            if(next.TryGetValue(h,out var t) && Time.time<t)continue;
            next[h]=Time.time+every;
            StatusBearer.Apply(p,StatusKind.Burning);
            Burns++;
            AudioCuePlayer.Play("Vent",p.transform.position,Bus.World,.25f);
        }
    }
}
