using UnityEngine;

// The Gloom Bat flies: its body, and the collider that is its body, hang MonsterDefinition.aloft above the floor it
// travels over, so nothing set in the floor (a pressure slab, a wire at the ankle) finds it. When it dies it comes down,
// and the collider comes down with it so the body can be reached where it lies.
[RequireComponent(typeof(MonsterBrain))]
public sealed class GloomBat : MonoBehaviour
{
    MonsterBrain brain;
    CapsuleCollider shape;
    float fall=-1,from;
    public bool Down {get;private set;}
    void Awake(){brain=GetComponent<MonsterBrain>();shape=GetComponent<CapsuleCollider>();}
    void Update()
    {
        if(Down || brain.Life==null || !brain.Life.IsDead)return;
        if(fall<0){fall=0;from=shape.center.y;}
        fall+=Time.deltaTime/.9f;
        float low=shape.radius+.02f;
        var c=shape.center;c.y=Mathf.Lerp(from,low,Mathf.Clamp01(fall*fall));shape.center=c;
        if(fall>=1)Down=true;
    }
}
