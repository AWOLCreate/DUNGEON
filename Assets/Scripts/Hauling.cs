using System.Collections.Generic;
using UnityEngine;

// Section 7 (R7.26/R7.29): cumbersome treasure or a heavy tool carried in both arms. Carrying is not operating: while a
// load is hauled both hands hold it, the wielded gear is put away, no blow can be started, no hand is free to cast, and the
// gait slows. The grip key sets the load down (gear comes back as it was); the grip key with both hands empty takes up the
// heaviest cumbersome thing in the pack. Runtime state only (nothing on the item's asset, nothing saved).
[DisallowMultipleComponent]
public sealed class Hauling : MonoBehaviour
{
    public const float HaulGait=.6f;
    static readonly Dictionary<CombatController,Hauling> live=new();
    CombatController combat;Inventory bag;
    readonly List<LootItemData> putAway=new();
    public LootItemData Load {get;private set;}
    public bool Active=>Load!=null;

    public static Hauling Of(Component who)
    {
        if(!who)return null;
        var h=who.GetComponent<Hauling>();
        return h?h:who.gameObject.AddComponent<Hauling>();
    }
    public static bool Busy(CombatController c)=>c && live.TryGetValue(c,out var h) && h && h.Active;
    public static float Gait(CombatController c)=>Busy(c)?HaulGait:1;
    void Awake(){combat=GetComponent<CombatController>();bag=GetComponent<Inventory>();}
    void OnDisable(){if(combat)live.Remove(combat);}

    // The heaviest cumbersome thing in the pack, or null.
    public LootItemData Heaviest()
    {
        if(!bag)return null;
        LootItemData best=null;
        foreach(var i in bag.items)if(i?.definition && !i.equipped && Handling.Cumbersome(i.definition) && (best==null || i.definition.weight>best.definition.weight))best=i;
        return best;
    }
    public bool Haul(LootItemData item)
    {
        if(Active || item==null || !item.definition || !Handling.Cumbersome(item.definition) || !bag || !bag.items.Contains(item) || !combat || !combat.CanInteract)return false;
        putAway.Clear();
        foreach(var slot in new[]{GearSlot.MainHand,GearSlot.OffHand})
        {
            var g=bag.Gear(slot);
            if(g!=null && !g.sheathed){g.sheathed=true;putAway.Add(g);}
        }
        Load=item;live[combat]=this;
        bag.Refresh();
        combat.SetGuardInput(false);
        CastingContext.RaiseChanged(combat);
        return true;
    }
    public void SetDown()
    {
        if(!Active)return;
        Load=null;
        foreach(var g in putAway)if(g!=null && g.equipped)g.sheathed=false;
        if(bag)bag.Refresh();
        putAway.Clear();
        if(combat){live.Remove(combat);CastingContext.RaiseChanged(combat);}
    }
    void Update()
    {
        // Dropped, sold or stowed elsewhere: nothing is hauled any more.
        if(Active && (!bag || !bag.items.Contains(Load)))SetDown();
    }
    // The load is seen in the arms: a crate (or the item's own pickup model, without its pickup parts) held against the chest,
    // under the forearms of the closed guard.
    Transform shown,chest;
    void LateUpdate()
    {
        if(!Active){if(shown){Destroy(shown.gameObject);shown=null;}return;}
        if(!shown)shown=Show(Load.definition);
        if(!chest){var a=GetComponentInChildren<Animator>();chest=a&&a.isHuman?a.GetBoneTransform(HumanBodyBones.Chest):transform;}
        var f=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
        shown.SetPositionAndRotation(chest.position+f*.3f+Vector3.down*.12f,Quaternion.LookRotation(f,Vector3.up));
    }
    void OnDestroy(){if(shown)Destroy(shown.gameObject);}
    Transform Show(ItemDefinition d)
    {
        var root=new GameObject("Hauled "+d.displayName).transform;
        Material M(string n)=>Resources.Load<Material>("Art/Materials/"+n);
        void Box(Vector3 at,Vector3 size,string mat)
        {
            var b=GameObject.CreatePrimitive(PrimitiveType.Cube);Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(root,false);b.transform.localPosition=at;b.transform.localScale=size;
            var m=M(mat);if(m)b.GetComponent<Renderer>().sharedMaterial=m;
        }
        // Size from the weight: a 34-weight cargo crate is about half a metre across; lighter loads smaller.
        float s=Mathf.Clamp(.28f+d.weight*.006f,.3f,.5f);
        Box(Vector3.zero,new Vector3(s,s*.7f,s*.75f),"Wood");
        Box(new Vector3(0,0,0),new Vector3(s*1.02f,s*.1f,s*.77f),"Rope");
        Box(new Vector3(0,0,0),new Vector3(s*.1f,s*.72f,s*.77f),"Rope");
        return root;
    }
}
