using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Relicback: a hermit crab the size of a dog, in a chalice, a censer or a reliquary. What it wants is things: it carries
// off whatever is left on the floor (the brain's own thieving), and a better vessel if it finds one. Alone and calm, it draws
// itself in when somebody comes near and is a piece of church plate until they bend down to it. Hurt, it shuts itself in and
// waits. Its vessel can be broken off it: then it is soft, quick and frightened, and the first thing of value it comes to it
// climbs into; kill it and you have your property back. The young of the thing in the High Altar, which calls them by name.
[RequireComponent(typeof(MonsterBrain))]
public sealed class Relicback : MonoBehaviour
{
    public static readonly List<Relicback> All=new();
    [Tooltip("What its vessel takes before it breaks.")] public float vesselHealth=55;
    [Tooltip("Share of a blow that gets into the vessel while it is shut.")] [Range(0,1)] public float shutKeeps=.1f;
    [Tooltip("It draws itself in when somebody comes this near: further than it can see (its sight is 10), or it would be up and after them first; it comes out at the second distance.")] public float wary=13,spring=1.9f;
    public bool Hiding=>hideUntil>Time.time;
    public bool Bare {get;private set;}
    public int Hides {get;private set;}
    public int Sprung {get;private set;}
    public int Rehoused {get;private set;}
    public SeaBishop Lord {get;private set;}
    MonsterBrain brain;Transform vessel;float wear,hideUntil=-1,calmAt,look,baseSpeed;bool ready,shutOnce,posing;LootItemData wears;MonsterDefinition own;
    void Awake(){brain=GetComponent<MonsterBrain>();All.Add(this);}
    void OnDestroy(){All.Remove(this);if(brain && brain.Life!=null){brain.Life.Impact-=Struck;brain.Life.Died-=Fallen;}}
    void Init()
    {
        if(brain.Motion==null)return;
        ready=true;vessel=brain.Motion.Joint("Vessel");own=Instantiate(brain.data);own.name=brain.data.name;brain.data=own;baseSpeed=own.speed;
        var weigh=brain.Life.Scale;brain.Life.Scale=(hit,amount)=>{int a=weigh!=null?weigh(hit,amount):amount;return Hiding && !Bare?Mathf.Max(1,Mathf.RoundToInt(a*shutKeeps)):Bare?Mathf.RoundToInt(a*1.45f):a;};
        brain.Life.Impact+=Struck;brain.Life.Died+=Fallen;calmAt=Time.time+2;
        if(brain.visual.GetComponentInChildren<TideSway>() is TideSway sway && sway)sway.Bind(brain.visual);
    }
    public static int Following(SeaBishop b)=>All.Count(r=>r && r.Lord==b && r.brain && !r.brain.Life.IsDead);
    public void Answer(SeaBishop b){Lord=b;calmAt=float.PositiveInfinity;}
    // Draws itself in for so long. In its vessel nothing about it moves.
    public void Hide(float seconds)
    {
        if(!ready || Bare || brain.Life.IsDead || brain.Committed)return;
        if(!Hiding){Hides++;brain.enabled=false;AudioCuePlayer.Play("RelicbackHide",transform.position,Bus.World,.4f);}
        hideUntil=Mathf.Max(hideUntil,Time.time+seconds);
    }
    void Come(Health prey)
    {
        hideUntil=-1;posing=false;brain.enabled=true;calmAt=Time.time+9;
        if(prey)brain.Quarry(prey,prey.transform.position);
    }
    void Update()
    {
        if(!ready){Init();return;}
        // The brain plays the death, and may have been asleep for it.
        if(brain.Life.IsDead){if(!brain.enabled)brain.enabled=true;return;}
        if(brain.enabled && Hiding==false && hideUntil>0)hideUntil=-1;
        if(hideUntil>0)
        {
            brain.Motion.Play("Hide",-1);
            var near=Nearest(out float d);
            // Somebody bends down to it.
            if(posing && near && d<spring){Sprung++;AudioCuePlayer.Play("RelicbackAlert",transform.position,Bus.Voices,.7f);Come(near);return;}
            // Whoever passed by has gone; or it has got its breath back.
            if(posing?(!near || d>wary*1.7f):Time.time>=hideUntil){Come(posing?null:near && d<8?near:null);calmAt=Time.time+(posing?3:9);}
            else if(posing)hideUntil=Time.time+1;
            return;
        }
        if(Time.time<look)return;look=Time.time+(Bare?.6f:.25f);
        if(Bare){Seek();return;}
        // Unnoticed, with somebody coming: it becomes an ornament.
        if(Time.time<calmAt || brain.Target || brain.State is not (HuntState.Idle or HuntState.Patrol or HuntState.Listen) || Lord)return;
        if(Nearest(out float far) && far<wary && far>spring+1.2f){posing=true;Hide(1);}
    }
    Health Nearest(out float d)
    {
        Health best=null;d=float.MaxValue;
        foreach(var h in RoyalHazard.Party()){var v=h.transform.position-transform.position;if(Mathf.Abs(v.y)>3)continue;float m=v.magnitude;if(m<d){d=m;best=h;}}
        return best;
    }
    void Struck(CombatImpact hit)
    {
        if(brain.Life.IsDead)return;
        if(!Bare && (hit.part==BodyPart.Plate || Hiding) && vessel)
        {
            wear+=hit.damage*(hit.stagger>=1?1.6f:1);HuntCue.Burst(hit.point,new Color(1,.85f,.5f),6);
            if(wear>=vesselHealth){Smash();return;}
        }
        if(Hiding){posing=false;hideUntil=Mathf.Max(hideUntil,Time.time+1.2f);return;}
        // Once, when it has had enough.
        if(!Bare && !shutOnce && brain.Life.HealthPercent<.55f){shutOnce=true;brain.Halt();posing=false;Hide(3.4f);}
    }
    public void Smash()
    {
        if(Bare)return;
        Bare=true;hideUntil=-1;posing=false;brain.enabled=true;wears=null;
        var at=vessel?vessel.position:transform.position+Vector3.up*.4f;AudioCuePlayer.Play("RelicbackBreak",at,Bus.Combat,.75f,false,40);HuntCue.Burst(at,new Color(1,.85f,.5f),26,Vector3.up);Stimulus.Emit(at,transform,NoiseKind.Drop,34);
        // Out of its shell: quick, soft, and gone.
        own.speed=baseSpeed*1.35f;own.fleeAt=1;own.fleeSeconds=7;own.poise*=.5f;
    }
    // The nearest thing of value nobody is standing over.
    void Seek()
    {
        if(brain.Committed)return;
        LootItem best=null;float near=16*16;
        foreach(var l in FindObjectsByType<LootItem>(FindObjectsSortMode.None))
        {
            if(!l || l.Claimed || l.TotalValue<8 || Mathf.Abs(l.transform.position.y-transform.position.y)>1.5f)continue;
            float d=(l.transform.position-transform.position).sqrMagnitude;if(d<near){near=d;best=l;}
        }
        if(!best)return;
        if(near>1.3f*1.3f){if(!brain.Target)brain.Inspect(best.transform.position);return;}
        wears=best.GetData();best.Pickup();Bare=false;wear=0;Rehoused++;shutOnce=false;
        own.speed=baseSpeed;own.fleeAt=.2f;own.poise*=2;AudioCuePlayer.Play("RelicbackHide",transform.position,Bus.World,.6f);HuntCue.Burst(transform.position+Vector3.up*.4f,new Color(1,.9f,.6f),10);
    }
    // What it was wearing falls out of it.
    void Fallen()
    {
        if(wears==null || DungeonParty.Guest || !wears.definition || !wears.definition.worldPrefab)return;
        var drop=Instantiate(wears.definition.worldPrefab,transform.position+Vector3.up*.5f,Random.rotation);drop.GetComponent<LootItem>().SetData(wears);wears=null;
    }
    void LateUpdate(){if(ready && vessel)vessel.localScale=Bare?Vector3.one*.001f:Vector3.one;}
}
