using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The Sea Bishop: the second half of the fight. He is quick, he keeps his distance, and the water is his. His own library,
// none of it the crab's:
//   Thrust     - three prongs, straight, with a lunge behind them.
//   Reap       - the haft at full length, all the way round the front of him.
//   Harpoon    - he throws it on a line of water; whoever it takes is drawn back to him with it. A pier takes it instead.
//   Breach     - he goes under where it is deep, a shadow and a wake, and comes up beneath somebody. Drain the hall while he is
//                down there and he comes up on a bare floor with nothing to breathe.
//   Font       - the butt goes down and the floor answers: columns of water under whoever keeps still.
//   Crescent   - two standing waves off the prongs, one from each side, to be jumped or let break on a pier.
//   Husk       - he points at the empty shell, and it gets up.
//   The Drowning Hour - the signature: he rings the drowned bell himself, three strokes; the water climbs over the aisles, and
//                on every stroke a wave crosses the whole hall. Behind a pier is dry. After the third he has nothing left.
// With the hall drained he has no Breach, no Font, no Crescent and no Hour, he is slower, and every blow goes deeper.
public sealed partial class SeaBishop
{
    [Header("The Sea Bishop")]
    [Tooltip("Seconds he lies gasping when the hall is drained from under him.")] public float strandSeconds=5.2f;
    [Tooltip("What a blow is worth while he is stranded, spent after the Hour, or merely out of the water.")] public float strandedTakes=1.4f,spentTakes=1.55f,dryTakes=1.15f;
    public static readonly string[] RiteMoves={"BishopThrust","BishopReap","BishopHarpoon","BishopBreach","BishopFont","BishopCrescent","BishopHusk","BishopHour"};
    public float SettledAt {get;private set;}=-1;
    public int Strands {get;private set;}
    public int Harpoons {get;private set;}
    public int Hooked {get;private set;}
    public int Breaches {get;private set;}
    public int Hours {get;private set;}
    public int Waves {get;private set;}
    public bool Under=>under;
    public bool Stranded=>strandUntil>0;
    public bool Spent=>current!=null && current.id=="BishopHour" && Brain.AttackTime>=current.startup+current.active;
    public bool HourRunning=>current!=null && current.id=="BishopHour" && !Spent;
    MonsterStrike column,slam,crescent,flood,barb;bool under;float strandUntil=-1,strandAt,lastHour=-99,basePace;Vector3 diveFrom,diveTo;SeaMark rising;SeaHarpoon spear;Transform trident;bool thrown;
    void RiteBegin()
    {
        column=Rule("BishopFont",18,.6f,4);slam=Rule("BishopBreach",38,1,7);crescent=Rule("BishopCrescent",24,.7f,5);flood=Rule("BishopHour",34,1,9);barb=Rule("BishopHarpoon",22,.6f,0);
        trident=Brain.Motion.Joint("Trident");current=null;basePace=Brain.data.speed;lastHour=Time.time-26;under=false;strandUntil=-1;thrown=false;surface=RiteDepth;rate=.12f;
        // His back and his gills: open whenever he has no water to stand in or no breath left.
        if(volumes){volumes.Track("Gills",()=>Brain.Motion.Point("Neck")+transform.forward*.05f,.42f,BodyPart.Gap);volumes.GapsOpen=false;}
    }
    void Rite()
    {
        HallTick();
        if(manLight)manLight.intensity=Mathf.Lerp(manLight.intensity,HourRunning?4.6f:Stranded?.6f:2.2f,Time.deltaTime*3)*(.96f+.08f*Mathf.PerlinNoise(Time.time*6,3));
        if(Stranded){Gasp();return;}
        if(Brain.Strike!=current)BeginRite(Brain.Strike);
        if(current!=null){Come(current,Brain.AttackTime);PerformRite(current,Brain.AttackTime);Onward(current);}else ChooseRite();
        Brain.data.speed=basePace*(Drained?.7f:1);
        if(volumes)volumes.GapsOpen=Spent || Drained;
        Seek();
        if(Brain.Velocity.sqrMagnitude>.8f && Random.value<Time.deltaTime*12 && DepthAt(transform.position)>.05f)SeaFoam.Splash(Skin(transform.position-transform.forward*Random.Range(.4f,2.6f)),.45f,.4f,4);
    }
    void ChooseRite()
    {
        if(!Brain.Target)return;
        var to=Flat(Brain.Target.transform.position-transform.position);float d=to.magnitude;bool wet=!Drained;bool behind=Vector3.Angle(transform.forward,to)>70;
        Weight("BishopThrust",d<5.8f && !behind?1.3f:0);Weight("BishopReap",d<4.6f?1.2f:0);
        Weight("BishopHarpoon",d>6 && !behind && !spear?1.2f:0);Weight("BishopBreach",wet && DepthAt(transform.position)>.4f?(d>3?1.25f:.5f):0);
        Weight("BishopFont",wet?.85f:0);Weight("BishopCrescent",wet && !behind?(d>3?1.1f:.3f):0);
        Weight("BishopHusk",husk && husk.Ready && d>4?.8f:0);
        Weight("BishopHour",wet && Time.time-SettledAt>18 && Time.time-lastHour>50?3.5f:0);
        Pick(2.9f,Life.HealthPercent<.2f?.15f:.4f,behind?120:26);
    }
    void BeginRite(MonsterStrike m)
    {
        // A blow cut short leaves nothing behind it.
        if(under){under=false;Life.Invulnerable=false;}
        if(current!=null && current.id=="BishopHour")Fill(RiteDepth,.14f);
        Begin(m);rising=null;
        if(m==null)return;
        diveFrom=diveTo=transform.position;
        if(m.id=="BishopHour"){Hours++;lastHour=Time.time;Notice("He begins the Drowning Hour. Get behind stone");}
        if(m.id=="BishopBreach")Breaches++;
    }
    void PerformRite(MonsterStrike m,float t)
    {
        bool struck=t>=m.startup;float into=m.active>0?(t-m.startup)/m.active:0;
        switch(m.id)
        {
            case "BishopThrust":if(struck && stage==0){stage=1;SeaFoam.Splash(Brain.Motion.Point("TineTip"),.4f,.3f,8);}break;
            case "BishopReap":if(struck && into<1 && Random.value<Time.deltaTime*60)SeaFoam.Splash(Brain.Motion.Point("TineTip"),.25f,.2f,3);break;
            case "BishopHarpoon":if(struck && stage==0){stage=1;Throw();}break;
            case "BishopBreach":Breach(m,t);break;
            case "BishopFont":
                if(struck && stage==0)
                {
                    stage=1;var foot=Brain.Motion.Point("TineButt");Tremor.Emit(foot,20,transform);SeaFoam.Splash(Skin(foot),1.1f,1.8f,40);AudioCuePlayer.Play("BishopStrike",foot,Bus.Combat,.8f,false,18);
                    for(int i=0;i<4;i++)Mark(Reachable(transform.position+Quaternion.Euler(0,45+i*90,0)*transform.forward*3.3f),1.45f,.95f,column,3);
                }
                // One under everybody every four tenths, a step ahead of where they are going.
                while(struck && fired<4 && into>=fired*.25f)
                {
                    fired++;
                    foreach(var h in Players().ToArray())if(World.InHall(h.transform.position,0))Mark(Reachable(h.transform.position+Going(h)*.4f),1.6f,.85f,column,3.4f);
                }
                break;
            case "BishopCrescent":
                if(struck && (stage==0 && into>=.16f || stage==1 && into>=.72f || stage==2 && Gilded && into>=.95f))
                {
                    stage++;var at=Brain.Target?Brain.Target.transform.position:transform.position+transform.forward*6;var way=Flat(at-transform.position);way=way.sqrMagnitude>.2f?way.normalized:transform.forward;
                    // The first turns a little outward, the second a little in: between them there is always a side to go to.
                    Waves++;Wave(crescent,transform.position+way*1.7f,Quaternion.Euler(0,stage==1?7:stage==2?-7:0,0)*way,6.4f,1.15f,11.5f,19,.9f);
                }
                break;
            case "BishopHusk":if(struck && stage==0){stage=1;if(husk && Brain.Target)husk.Charge(Brain.Target.transform.position);}break;
            case "BishopHour":Hour(m,t);break;
        }
    }
    static Vector3 Going(Health h)=>h.TryGetComponent<CharacterController>(out var c)?Flat(c.velocity):Vector3.zero;

    // ---- The Harpoon ----
    void Throw()
    {
        Harpoons++;var from=Brain.Motion.Point("Trident");
        var aim=Brain.Target?Brain.Target.transform.position+Vector3.up*1.0f+Going(Brain.Target)*.22f:from+transform.forward*12;var way=(aim-from).normalized;
        if(Vector3.Angle(Flat(way),transform.forward)>32)way=transform.forward;
        thrown=true;AudioCuePlayer.Play("Harpoon",from,Bus.Attacks,.8f,false,16);
        spear=SeaHarpoon.Throw(this,from,way,24);
    }
    internal Vector3 Grip=>Brain.Motion.Point("HandR");
    internal bool Blocks(Vector3 at)=>Solid(at) || !Dry(at);
    internal Vector3 Ground2(Vector3 at)=>Ground(at);
    internal void Took(Health h,Vector3 at){Hooked++;Deal(h,barb,transform.position,at);StatusBearer.Apply(h,StatusKind.Wet);if(h.TryGetComponent<CombatController>(out var c))c.Notice("The line has you");}
    internal void Caught(){if(thrown)caught=true;thrown=false;spear=null;}

    // ---- The Breach ----
    void Breach(MonsterStrike m,float t)
    {
        // On the clip's clock: over the edge by .85, gone by 1.0, up through the floor at 2.15, and the prongs come down at the blow.
        const float over=.85f,gone=1.0f,up=2.16f;
        if(stage==0 && t>=over){stage=1;SeaFoam.Splash(Skin(transform.position+transform.forward*1.2f),1.7f,2.2f,60);AudioCuePlayer.Play("Dive",transform.position,Bus.Combat,.8f,false,18);}
        if(stage==1 && t>=gone){stage=2;under=true;Life.Invulnerable=true;diveFrom=transform.position;}
        if(under)
        {
            // He can only go where the water does.
            if(rising==null && t<1.45f || diveTo==diveFrom)
            {
                var goal=Brain.Target?Brain.Target.transform.position+Going(Brain.Target)*.35f:diveFrom+transform.forward*6;var l=Hall.InverseTransformPoint(goal);
                l.x=Mathf.Clamp(l.x,-CathedralHall.BasinX+1.4f,CathedralHall.BasinX-1.4f);l.z=Mathf.Clamp(l.z,CathedralHall.South+1.6f,CathedralHall.North-1.6f);diveTo=Reachable(Hall.TransformPoint(l),1.5f);
            }
            if(rising==null && t>=1.45f)rising=Mark(diveTo,2.5f,up-t,slam,4.4f);
            float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(gone,up-.1f,t));transform.position=Ground(Vector3.Lerp(diveFrom,diveTo,k));
            // A shadow and a wake.
            if(Random.value<Time.deltaTime*34)SeaFoam.Splash(Skin(transform.position),.5f,.35f,4);
            // The wheel is turned while he is down there: the water goes, and takes him to the floor with it.
            if((Drained || DepthAt(transform.position)<.24f) && t<up-.05f){Strand();return;}
        }
        if(under && t>=up){under=false;Life.Invulnerable=false;transform.position=Ground(diveTo);AudioCuePlayer.Play("BishopRoar",transform.position+Vector3.up*2,Bus.Voices,.7f,false,16);Tremor.Emit(transform.position,26,transform);}
        if(!landed && t>=m.startup+m.active*.6f)
        {
            // And down again, prongs first.
            landed=true;var at=Ground(Brain.Motion.Point("TineTip"));SeaFoam.Splash(Skin(at),1.6f,1.6f,36);Tremor.Emit(at,24,transform);AudioCuePlayer.Play("BishopStrike",at,Bus.Combat,.8f,false,18);
            foreach(var h in Players().ToArray())if(Flat(h.transform.position-at).magnitude<2 && Mathf.Abs(h.transform.position.y-at.y)<1.8f)Deal(h,slam,transform.position,h.transform.position+Vector3.up);
            Wash(at,8,6.5f,.6f,crescent);
        }
    }
    // Drained while he was under it.
    void Strand()
    {
        Strands++;under=false;Life.Invulnerable=false;if(rising)Destroy(rising.gameObject);rising=null;
        Brain.Halt();Begin(null);Brain.enabled=false;strandAt=Time.time;strandUntil=Time.time+strandSeconds;
        if(volumes)volumes.GapsOpen=true;BossVariants.Records.WeakPoint("cathedral","a drained floor");
        SeaFoam.Splash(transform.position,1.4f,.8f,30);AudioCuePlayer.Play("BishopStun",transform.position+Vector3.up,Bus.Voices,.9f,false,12);Notice("He is stranded");
    }
    void Gasp()
    {
        float left=strandUntil-Time.time,up=Brain.Motion.Length("Recover");
        if(left>up){Brain.Motion.Play("Stunned",-1,1.25f);if(Random.value<Time.deltaTime*6)SeaFoam.Splash(transform.position-transform.forward*Random.Range(.5f,3f),.4f,.3f,4);return;}
        if(left>0){Brain.Motion.Play("Recover",1-left/up);return;}
        strandUntil=-1;if(volumes)volumes.GapsOpen=false;Brain.enabled=true;nextPick=Time.time+.3f;Seek();
    }

    // ---- The Drowning Hour ----
    // The strokes, as shares of the blow (acts.py has them at the same places).
    static readonly float[] strokes={.173f,.507f,.840f};
    void Hour(MonsterStrike m,float t)
    {
        if(stage==0 && t>.5f){stage=1;Fill(HourDepth,.26f);AudioCuePlayer.Play("HallFlood",Hall.position+Vector3.up*2,Bus.Environment,.95f,false,10);}
        for(int i=0;i<strokes.Length;i++)
        {
            float at=m.startup+m.active*strokes[i];if(stage!=i+1)continue;
            var line=HourLine(i,out var way);
            // The water draws back to where the wave will stand up.
            if(t>at-1.15f && t<at && Random.value<Time.deltaTime*60)SeaFoam.Splash(line+Hall.right*Random.Range(-floor.hx+1,floor.hx-1),.6f,.5f+1.3f*(1-(at-t)/1.15f),5);
            if(t<at)break;
            stage=i+2;Waves++;var foot=Brain.Motion.Point("TineButt");
            AudioCuePlayer.Play("CrabBell",Hall.TransformPoint(0,9,floor.hz-3),Bus.Combat,1,false,6);AudioCuePlayer.Play("BishopStrike",foot,Bus.Combat,.8f,false,16);Tremor.Emit(foot,40,transform);SeaFoam.Splash(Skin(foot),1.4f,2.2f,40);
            Wave(flood,line,way,floor.hx*2-.6f,1.9f,10.5f+i*.8f,floor.hz*2-6,-1.6f);
            break;
        }
        if(!landed && t>=m.startup+m.active){landed=true;Fill(RiteDepth,.16f);AudioCuePlayer.Play("BishopStun",Brain.Motion.Point("Head"),Bus.Voices,.8f,false,14);}
    }
    // The first two come down from the altar; the third comes back from the doors.
    Vector3 HourLine(int stroke,out Vector3 way)
    {
        bool back=stroke==2;way=back?Hall.forward:-Hall.forward;return Hall.TransformPoint(0,0,back?-floor.hz+1.6f:floor.hz-CathedralHall.Dais-.4f);
    }
    float RiteWeigh(CombatImpact hit)=>Stranded?strandedTakes:Spent?spentTakes:Drained?dryTakes:1;
    void RiteStruck(CombatImpact hit){if(Spent && hit.part==BodyPart.Gap)BossVariants.Records.WeakPoint("cathedral","his gills, after the Hour");}
    void ClearRite()
    {
        if(spear)Destroy(spear.gameObject);spear=null;thrown=false;
        if(under){under=false;if(Life)Life.Invulnerable=false;}
        strandUntil=-1;rising=null;
    }
    // While it is in the air he has empty hands.
    void RiteLate(){if(trident && Now is Phase.Bishop or Phase.Fallen)trident.localScale=thrown?Vector3.one*.001f:Vector3.one;}
    // A variant whose water will not leave.
    public bool Undrained=>Variant!=null && Variant.id=="undrained";
    public bool Gilded=>Variant!=null && Variant.id=="gilded";
    // In the hall that never drains the water goes for whoever stands in it.
    public int Upwell()
    {
        int n=0;if(DungeonParty.Guest || HourRunning)return 0;
        foreach(var h in Players().ToArray())if(World.InHall(h.transform.position,0) && DepthAt(h.transform.position)>.05f){n++;Mark(Reachable(h.transform.position+Going(h)*.3f),1.5f,1.05f,column,2.6f);}
        return n;
    }
}

// His trident in the air, on a line of water. It stops in stone, or in somebody, and comes back to his hand either way.
public sealed class SeaHarpoon : MonoBehaviour
{
    SeaBishop boss;Vector3 from,way;float reach,gone,held,backAt=-1;Health prey;LineRenderer line;const float Pace=29,Home=26;
    public static SeaHarpoon Throw(SeaBishop b,Vector3 from,Vector3 way,float reach)
    {
        var prop=Resources.Load<GameObject>(SeaBishop.Folder+"TridentProp");var o=prop?Instantiate(prop):new GameObject();o.name="Thrown trident";o.transform.SetPositionAndRotation(from,Quaternion.LookRotation(way));
        var h=o.AddComponent<SeaHarpoon>();h.boss=b;h.from=from;h.way=way;h.reach=reach;
        h.line=o.AddComponent<LineRenderer>();h.line.sharedMaterial=SeaFoam.Water();h.line.positionCount=12;h.line.startWidth=.07f;h.line.endWidth=.11f;h.line.useWorldSpace=true;h.line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;h.line.startColor=h.line.endColor=new Color(.6f,.95f,.9f,.7f);return h;
    }
    void Update()
    {
        if(!boss || boss.Life.IsDead){Destroy(gameObject);return;}
        if(backAt<0)
        {
            float step=Pace*Time.deltaTime;var next=transform.position+way*step;gone+=step;transform.position=next;
            foreach(var h in RoyalHazard.Party())
            {
                var chest=h.transform.position+Vector3.up;var d=chest-(next+way*1.1f);float along=Vector3.Dot(d,way);
                if(Mathf.Abs(along)>1.3f+step || (d-way*along).magnitude>.62f)continue;
                if(!DungeonParty.Guest){int before=h.CurrentHealth;boss.Took(h,chest);if(h.CurrentHealth<before && !h.IsDead)prey=h;}
                Turn();break;
            }
            if(backAt<0 && (gone>=reach || boss.Blocks(next+way*1.6f))){HuntCue.Burst(next+way*1.6f,new Color(.8f,.8f,.75f),16,-way);AudioCuePlayer.Play("BishopStrike",next,Bus.Combat,.6f,false,24);SeaFoam.Splash(next+way*1.4f,.4f,.4f,8);held=.35f;Turn();}
        }
        else
        {
            if(held>0){held-=Time.deltaTime;Draw();return;}
            var home=boss.Grip;var to=home-transform.position;float step=Home*Time.deltaTime;
            // Whoever is on it comes too, as far as arm's length.
            if(prey && !prey.IsDead)
            {
                var pull=boss.transform.position+boss.transform.forward*2.7f-prey.transform.position;pull.y=0;float speed=Mathf.Min(13*Time.deltaTime,pull.magnitude);
                if(pull.magnitude>.35f && prey.TryGetComponent<CharacterController>(out var body) && body.enabled)body.Move(pull.normalized*speed+Vector3.down*.02f);
                if(prey.TryGetComponent<NetworkTraveller>(out var n))n.teleport++;
                if(pull.magnitude<=.5f || Time.time-backAt>1.1f)prey=null;
                transform.position=Vector3.MoveTowards(transform.position,(prey?prey.transform.position+Vector3.up:transform.position)-way*.9f,step);
            }
            else transform.position=Vector3.MoveTowards(transform.position,home,step);
            if(!prey && to.magnitude<=step+.4f || Time.time-backAt>2.6f){boss.Caught();Destroy(gameObject);return;}
        }
        Draw();
    }
    void Turn(){backAt=Time.time;}
    void Draw()
    {
        var a=boss.Grip;var b=transform.position-transform.forward*1.2f;float sag=backAt<0?.1f:.35f;
        for(int i=0;i<12;i++){float k=i/11f;line.SetPosition(i,Vector3.Lerp(a,b,k)+Vector3.down*(sag*Mathf.Sin(k*Mathf.PI))+Vector3.up*(.05f*Mathf.Sin(Time.time*22+i*1.4f)));}
    }
    void OnDestroy(){if(boss)boss.Caught();}
}
