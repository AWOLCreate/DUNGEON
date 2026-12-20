using System.Collections.Generic;
using UnityEngine;

// Section 51D.4, an exotic faction: the Brood. A Brood Mother keeps a den of Vault Spiders and a nest of eggs (DenSite,
// kind Nest). She guards the ground about it and feels every tread on it. Brought to half her health she shrieks, once,
// and the nest hatches: her brood come out of it beside her and go for whoever she is fighting. If the nest has been
// destroyed first there is nothing to hatch, so the nest is worth breaking before she is woken (section 51D.2).
// Hatchlings are small Vault Spiders of the nest's own den: counted on the population books as that den's creatures,
// and harvestable under the corpse rule like any other.
[RequireComponent(typeof(MonsterBrain))]
public sealed class BroodMother : MonoBehaviour
{
    [Tooltip("Hatchlings the nest gives when she calls.")] [Min(0)] public int brood=2;
    [Tooltip("Metres within which a standing nest answers her.")] [Min(0)] public float nestRange=14;
    [Tooltip("Share of her health at which she calls.")] [Range(0,1)] public float callAt=.5f;
    [Min(.1f)] public float hatchlingScale=.55f;
    [Min(1)] public int hatchlingHealth=22;
    public bool Called {get;private set;}
    public int Hatched {get;private set;}
    public string Refused {get;private set;}="";
    public DenSite Nest {get;private set;}
    public static int Calls,Hatchlings;
    public readonly List<MonsterBrain> young=new();
    MonsterBrain brain;
    float rouse=-1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){Calls=Hatchlings=0;}
    void Awake()=>brain=GetComponent<MonsterBrain>();
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    void Update()
    {
        if(brain.Life==null || DungeonParty.Guest)return;
        if(rouse>=0 && Time.time>=rouse)
        {
            // Her brood take up her quarrel once they are on their feet.
            rouse=-1;
            if(brain.Target && !brain.Life.IsDead)foreach(var y in young)if(y && !y.Life.IsDead && !y.Target)y.Alert(brain.Target.transform,brain.Target.transform.position);
        }
        if(Called || brain.Life.IsDead || brain.Life.CurrentHealth>brain.Life.maxHealth*callAt)return;
        Called=true;Calls++;
        Stimulus.Emit(brain.Center,transform,NoiseKind.Shout);
        float best=nestRange*nestRange;
        foreach(var s in DenSite.All)
        {
            if(!s || s.kind!=DenKind.Nest || s.Destroyed)continue;
            float d=(s.transform.position-transform.position).sqrMagnitude;
            if(d<best){best=d;Nest=s;}
        }
        if(!Nest){Refused="no nest standing within "+nestRange+" m";return;}
        var def=Resources.Load<MonsterDefinition>("Hunt/Spider");
        if(!def || !def.prefab){Refused="no Vault Spider to hatch";return;}
        for(int i=0;i<brood;i++)
        {
            var at=Nest.transform.position+Quaternion.Euler(0,i*140+40,0)*Vector3.forward*1.7f;
            if(!HuntSpawner.Space(at,def.radius*hatchlingScale,def.height*hatchlingScale,out var spot))
            {
                // No clear floor found by the den's own probe: the nearest walkable point beside the nest will do.
                if(!UnityEngine.AI.NavMesh.SamplePosition(at,out var mesh,2.5f,UnityEngine.AI.NavMesh.AllAreas)){Refused="no floor by the nest";continue;}
                spot=mesh.position;
            }
            var face=Flat(transform.position-spot);
            var one=CreatureVariants.Spawn(def,spot,face.sqrMagnitude>.01f?Quaternion.LookRotation(face):Quaternion.identity,Nest.den?Nest.den.transform:transform.parent);
            if(!one){Refused="the hatchling could not be made";continue;}
            one.name="Hatchling";one.transform.localScale*=hatchlingScale;
            one.Life.ConfigureState(hatchlingHealth,hatchlingHealth,false);
            if(Nest.den)Nest.den.Adopt(one);
            young.Add(one);Hatched++;Hatchlings++;
        }
        rouse=Time.time+.4f;
        Debug.Log($"Brood Mother at {brain.Life.CurrentHealth}/{brain.Life.maxHealth} calls: {Hatched} hatch from {Nest.id}");
    }
}
