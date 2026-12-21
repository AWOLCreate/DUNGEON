using UnityEngine;

// Phase X (section 41): see HollowdeepCreatures.cs for how vibration travels.
// A creature's feet. Takes tremors and the ground share of noises, and passes what it feels to the brain.
[RequireComponent(typeof(MonsterBrain))]
public sealed class GroundSense : MonoBehaviour
{
    public int Felt {get;private set;}
    public float Last {get;private set;}
    public Vector3 LastFrom {get;private set;}
    MonsterBrain brain;
    void Awake()=>brain=GetComponent<MonsterBrain>();
    void OnEnable(){Tremor.Felt+=Rock;Stimulus.Raised+=Air;}
    void OnDisable(){Tremor.Felt-=Rock;Stimulus.Raised-=Air;}
    void Rock(Tremor.Event e)=>Take(e.position,e.strength,e.source);
    void Air(NoiseEvent e){float s=GroundShake.Strength(e);if(s>0)Take(e.position,s,e.source);}
    void Take(Vector3 at,float strength,Transform source)
    {
        if(!this || !brain || !brain.data || brain.Life==null || brain.Life.IsDead || brain.data.groundSense<=0)return;
        if(source && (source==transform || source.IsChildOf(transform)))return;
        // Its own kind's weight is the background it lives in.
        if(source && source.GetComponentInParent<MonsterBrain>() is MonsterBrain other && other.data && other.data.tribe==brain.data.tribe)return;
        float s=GroundShake.Reach(at,strength,transform.position,brain.data.groundSense);
        if(s<.05f)return;
        Felt++;Last=s;LastFrom=at;
        brain.FeelGround(at,source,s);
    }
}
