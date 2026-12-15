using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// Phase VIII+ items 90-98: the Unbound Sovereign's second-phase abilities and the director that chooses them.
public sealed partial class KistaSovereign
{
    // Configurable without code: how long a planted spectral blade lingers, and how many echoes may stand at once.
    public float bladeLinger=2.5f;
    public int maxEchoes=3;
    // Trials only: when set, he does only what he is told and the director stays quiet.
    [System.NonSerialized] public bool Puppet;
    public readonly BossDirector director=Build();
    public int FallsLeft {get;private set;}
    public int ChainIndex {get;private set;}
    public string Ability {get;private set;}="";
    public int Afterimages {get;private set;}
    public string Status=>$"next {next-Time.time:F2} target {(target?target.name:"none")} host {DungeonParty.Host}";
    float ghostAt;
    static BossDirector Build()
    {
        var d=new BossDirector();
        // Melee from the first phase stays in reach, but is no longer the whole fight.
        d.Add("Reap",2,0,3.4f,4,.8f,.5f);
        d.Add("Crownfall1",2,0,3.4f,10,.7f,.6f);
        d.Add("Procession",2,3,12,8,1.1f,.8f);
        d.Add("WaveHigh",2,4,18,9,1.2f,.9f);
        d.Add("Fall",2,6,20,16,1,1.1f);
        d.Add("Blades",2,0,20,14,1,.8f).hazard=true;
        {var o=d.Add("Echo",2,0,16,16,.9f,.8f);o.hazard=true;o.adds=2;}
        {var o=d.Add("Shatter",2,2,16,13,.9f,.9f);o.hazard=true;o.adds=3;}
        var crown=d.Add("Coronation",2,0,20,26,1.3f,1.6f);crown.ultimate=true;
        return d;
    }
    static bool Unbound2(string id)=>id is "Fall" or "WaveHigh" or "WaveLow" or "WaveRise" or "Blades" or "Coronation" or "Echo" or "Shatter";
    // Starts one Phase II ability with its whole chain, as the director would. Used by the trials.
    public void Unleash(string id){Ability=id;ChainIndex=0;FallsLeft=id=="Fall"?3:0;Command(id);}
    // Chooses and starts the next Phase II ability. False when nothing fits; the caller walks or waits.
    bool Direct(float distance)
    {
        var party=RoyalHazard.Party().ToList();
        var o=director.Choose(2,distance,RoyalHazard.Live.Count(h=>h.Occupies),party.Count);
        if(o==null)return false;
        Ability=o.id;
        var aim=director.Aim(transform.position,party);
        if(aim){target=aim;actor=aim.GetComponent<PlayerAttack>()??actor;}
        if(o.id=="Fall")FallsLeft=3;
        ChainIndex=0;
        Command(o.id);
        return true;
    }
    // Phase II set-up, after Command has faced the target and made the move current.
    void Prepare(string id,MonsterStrike move)
    {
        switch(id)
        {
            case "Fall":
            {
                // Each leap picks its landing when it leaves the ground and does not follow the player after that.
                launch=transform.position;
                var at=target?target.transform.position:transform.position+transform.forward*6;
                Landing=NavMesh.SamplePosition(at,out var ground,2,NavMesh.AllAreas)?ground.position:at;
                Telegraph=RoyalMark.Descent(Landing,move.reach,Strike("FallWave").reach,Landing.y);
                RoyalHazard.Share("descent",id,Landing,move.reach,Strike("FallWave").reach,move.startup);
                LastLanding="";
                break;
            }
            case "Coronation":
                // A charging ring at his feet while the sword is held before the face.
                Telegraph=RoyalMark.Descent(transform.position,1.4f,2.2f,transform.position.y);
                RoyalHazard.Share("descent",id,transform.position,1.4f,2.2f,move.startup);
                AudioCuePlayer.Play("Primed",transform.position,Bus.Voices,.8f);
                break;
            case "Shatter":
            {
                // Up to three marked patches: one under each player (most-aimed first), the rest spread across the hall.
                var spots=RoyalHazard.Party().Select(h=>h.transform.position).Take(3).ToList();
                for(int tries=0;spots.Count<3 && tries<20;tries++)
                {
                    var p=hall.TransformPoint(Random.Range(-8f,8f),0,Random.Range(4f,20f));
                    if(NavMesh.SamplePosition(p,out var g,2,NavMesh.AllAreas) && spots.All(s=>(s-g.position).sqrMagnitude>16))spots.Add(g.position);
                }
                for(int i=0;i<spots.Count;i++)ThroneEruption.Mark(this,move,spots[i],move.startup+.35f*i);
                break;
            }
        }
    }
    (string,float,float) Span(MonsterStrike m)=>m.id switch
    {
        "Crownfall1"=>("Crownfall",0,.38f),
        "Crownfall2"=>("Crownfall",.38f,.62f),
        "Crownfall3"=>("Crownfall",.62f,1),
        "Fall"=>(ChainIndex%2==0?"FallA":"FallB",0,1),
        "Blades" or "Echo"=>("Summon",0,1),
        "Coronation"=>("Channel",0,1),
        "Shatter"=>("Thronebreaker",0,1),
        _=>(m.id,0,1)
    };
    // The Coronation holds its planted pose while the rings go out, longer than the clip itself.
    float Progress(MonsterStrike m)
    {
        if(m.id!="Coronation")return Age/m.Duration;
        if(Age<m.startup)return Age/m.startup*.7f;
        if(Age<m.startup+m.active)return .7f+.2f*(Age-m.startup)/m.active;
        return .9f+.1f*Mathf.Clamp01((Age-m.startup-m.active)/m.recovery);
    }
    // True once per move, on the first frame at or after its startup.
    bool released;
    bool Released(MonsterStrike m){if(released || Age<m.startup)return false;released=true;return true;}
    void Drive(MonsterStrike move,Vector3 pt)
    {
        switch(move.id)
        {
            case "Fall":
                if(!hit)Leap(move);
                if(Active && !hit)Land(move,pt);
                break;
            case "WaveHigh":
            case "WaveLow":
            case "WaveRise":
                if(Released(move))
                {
                    float height=move.id=="WaveHigh"?1.45f:move.id=="WaveLow"?.35f:1.1f;
                    float roll=move.id=="WaveRise"?-38:0;
                    var dir=target?target.transform.position-transform.position:transform.forward;
                    AzureCrescent.Fire(this,move,transform.position+transform.forward*1.3f,dir,height,roll);
                    AudioCuePlayer.Play("Slash",transform.position,Bus.Attacks,.7f);
                }
                break;
            case "Blades":
                if(Released(move))
                {
                    // One blade under each player, then a few more around them, never closer than 3 m apart and
                    // never more than five: the hall always has open floor.
                    var spots=RoyalHazard.Party().Select(h=>h.transform.position).ToList();
                    int want=Mathf.Min(5,2+spots.Count*2);
                    for(int tries=0;spots.Count<want && tries<30;tries++)
                    {
                        var around=spots[Random.Range(0,Mathf.Max(1,spots.Count))]+Quaternion.Euler(0,Random.Range(0,360f),0)*Vector3.forward*Random.Range(3.2f,6f);
                        if(NavMesh.SamplePosition(around,out var g,1.5f,NavMesh.AllAreas) && spots.All(s=>(s-g.position).sqrMagnitude>9))spots.Add(g.position);
                    }
                    for(int i=0;i<spots.Count;i++)FallenBlade.Drop(this,move,spots[i],1.3f+.12f*i,bladeLinger);
                    AudioCuePlayer.Play("Toll",transform.position,Bus.Attacks,.6f);
                }
                break;
            case "Echo":
                if(Released(move))
                {
                    int standing=RoyalHazard.Live.Count(h=>h is KnightEcho);
                    int count=Mathf.Min(3,maxEchoes-standing);
                    var focus=target?target.transform.position:transform.position+transform.forward*4;
                    float start=Random.Range(0,360f);
                    for(int i=0;i<count;i++)
                    {
                        // Spread around the player, each cutting through where they stood, one after another.
                        var at=focus+Quaternion.Euler(0,start+i*(360f/count),0)*Vector3.forward*4.5f;
                        if(!NavMesh.SamplePosition(at,out var g,2,NavMesh.AllAreas))continue;
                        KnightEcho.Summon(this,move,data,g.position,focus,1.3f+.45f*i);
                    }
                }
                break;
            case "Coronation":
                if(Released(move))
                {
                    if(Telegraph)Destroy(Telegraph);
                    // Three rings, each with its gap somewhere else. The last one has no gap: jump or dodge through it.
                    // Gaps always open onto walkable floor at the target's distance: the first near where they stand,
                    // the second well round the circle, so they have to move.
                    float reach=target?Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up).magnitude:5;
                    var to=target?target.transform.position-transform.position:transform.forward;
                    float facing=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg;
                    float a=OpenAngle(facing+Random.Range(-50f,50f),reach);
                    float b=OpenAngle(a+Random.Range(110f,150f)*(Random.value<.5f?1:-1),reach);
                    CoronationRing.Release(this,move,transform.position,0,a,70);
                    CoronationRing.Release(this,move,transform.position,.8f,b,70);
                    CoronationRing.Release(this,move,transform.position,1.6f,a,0);
                    AudioCuePlayer.Play("Break",transform.position,Bus.Attacks,.95f);
                }
                break;
            case "Shatter":
                if(Released(move))AudioCuePlayer.Play("Break",motion.Point("Tip"),Bus.Attacks,.95f);
                break;
        }
    }
    // Phantom Procession: glides in along open floor, leaving pale afterimages; the blade itself is the only thing
    // that hurts. It never passes through a wall and stops short of the player.
    void Glide(MonsterStrike move,Vector3 delta)
    {
        if(Age<.15f || Age>=move.startup)return;
        float room=delta.magnitude-1.9f;
        if(room>.05f)
        {
            var goal=transform.position+delta.normalized*Mathf.Min(9*Time.deltaTime,room);
            if(NavMesh.Raycast(transform.position,goal,out var edge,NavMesh.AllAreas))goal=edge.position;
            if(NavMesh.SamplePosition(goal,out var g,.75f,NavMesh.AllAreas))transform.position=g.position;
        }
        if(Time.time>=ghostAt){ghostAt=Time.time+.09f;Ghost();}
        if(!glow.enabled){glow.enabled=true;glow.intensity=3;}
        glow.transform.position=motion.Point("Tip");
    }
    void Ghost()
    {
        var copy=Instantiate(figure,figure.transform.position,figure.transform.rotation);
        copy.name="Afterimage";
        foreach(var c in copy.GetComponentsInChildren<Collider>())Destroy(c);
        foreach(var l in copy.GetComponentsInChildren<Light>())Destroy(l);
        var source=Resources.Load<Material>("ExpeditionUnlit");
        var ghost=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        ghost.color=new Color(.35f,.6f,1)*.9f;
        foreach(var r in copy.GetComponentsInChildren<Renderer>()){r.sharedMaterials=Enumerable.Repeat(ghost,Mathf.Max(1,r.sharedMaterials.Length)).ToArray();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        Afterimages++;
        Destroy(copy,.45f);
    }
    // The nearest angle to 'wanted' (searching outwards) where the floor at this radius is walkable.
    float OpenAngle(float wanted,float radius)
    {
        for(int step=0;step<=18;step++)
            foreach(int sign in new[]{1,-1})
            {
                float a=wanted+sign*step*10;
                var at=transform.position+Quaternion.Euler(0,a,0)*Vector3.forward*Mathf.Max(2.5f,radius);
                if(NavMesh.SamplePosition(at,out var g,.6f,NavMesh.AllAreas) && !NavMesh.Raycast(transform.position,g.position,out _,NavMesh.AllAreas))return a;
            }
        return wanted;
    }
    // Continues a multi-part ability. True when another part was started.
    bool Chain(MonsterStrike move)
    {
        string next=move.id switch
        {
            "Fall"=>--FallsLeft>0?"Fall":null,
            "WaveHigh"=>"WaveLow",
            "WaveLow"=>"WaveRise",
            "Procession"=>ChainIndex<2?"Procession":null,
            _=>null
        };
        if(next==null)return false;
        ChainIndex++;
        // Between leaps he looks for whoever the director would aim at now; once airborne, he no longer adjusts.
        if(next=="Fall"){var aim=director.Aim(transform.position,RoyalHazard.Party());if(aim)target=aim;}
        Command(next);
        return true;
    }
}
