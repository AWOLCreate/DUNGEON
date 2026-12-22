using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// What the Unbound Sovereign calls up: crescents off the blade, the swords and lances of his dead, rings of light, the
// floor of his own hall, and the shapes he leaves behind him. The marks a hazard shows are the ground it will hurt.
public sealed partial class KistaSovereign
{
    readonly List<Vector3> spots=new();
    RoyalShade[] trail;
    // One-handed and two-handed callings. 'at' is the authored moment of the clip.
    void Cast(RoyalBeat beat,float at)
    {
        switch(Attack.id)
        {
            case "WaveHigh":case "WaveLow":case "WaveRise":Judgment();break;
            case "Blades":Blades();break;
            case "Echo":Echoes();break;
            case "Shatter":Shattered();break;
            case "Beckon":Beckon();break;
        }
    }
    // Azure Judgment: the edge draws into the steel as he winds, and leaves it at the release.
    void Judgment()
    {
        light.Blade(Age<Attack.startup?Mathf.Clamp01(Age/Attack.startup):0);
        if(!Moment(1,Attack.startup+.03f))return;
        bool low=Attack.id=="WaveLow",rise=Attack.id=="WaveRise";
        AzureCrescent.Fire(this,Attack,transform.position+transform.forward*1.2f,transform.forward,low?.42f:rise?1.35f:1.35f,rise?-42:0,book.crescentSpeed);
        if(low){Sparks=0;Streak(8);}
    }
    // Blades of the Fallen: the open hand calls them, the closing fist lets them go one after another.
    void Blades()
    {
        if(!Moment(1,Attack.startup*.45f))return;
        spots.Clear();
        var party=RoyalHazard.Party().OrderBy(h=>director.AimedAt(h)).ToList();
        int want=Mathf.Min(book.bladesMost,book.bladesSolo+(party.Count-1));
        foreach(var h in party)if(spots.Count<want && Ground(h.transform.position,out var g))spots.Add(g);
        // The rest go beside and behind where they stood, never touching: there is always a way out between two marks.
        float turn=Random.Range(0,360f),apart=Attack.reach*2+.9f;
        for(int i=0;spots.Count<want && i<40;i++)
        {
            var from=party.Count>0?party[i%party.Count].transform.position:transform.position;
            if(Ground(from+Quaternion.Euler(0,turn+i*77,0)*Vector3.forward*Random.Range(apart,apart+1.8f),out var g) && spots.All(s=>(s-g).sqrMagnitude>apart*apart))spots.Add(g);
        }
        for(int i=0;i<spots.Count;i++)
            FallenBlade.Drop(this,Attack,spots[i],Mathf.Max(book.bladeWarning,1.45f*Attack.startup-Age)+book.bladeGap*i,book.bladeLinger);
        RoyalVoice.Say("KingBell",RoyalVoice.Near(motion.Point("Core"),8),.8f,Bus.Attacks,50);
    }
    bool Ground(Vector3 at,out Vector3 floor)
    {
        floor=at;
        if(!NavMesh.SamplePosition(at,out var g,1.2f,NavMesh.AllAreas))return false;
        var pt=hall.InverseTransformPoint(g.position);
        if(Mathf.Abs(pt.x)>18.5f || Mathf.Abs(pt.z)>28.5f)return false;
        floor=g.position;return true;
    }
    // Echoes of Kista: two of his guard on opposite sides, one crossing charge, and open floor everywhere else.
    void Echoes()
    {
        if(!Moment(1,Attack.startup*.8f))return;
        var focus=target?target.transform.position:transform.position+transform.forward*6;
        var across=Vector3.Cross(Vector3.up,Flat(focus-transform.position).normalized);
        if(across.sqrMagnitude<.1f)across=transform.right;
        var pair=new HashSet<Health>();
        // Their lines cross where the target stood, at a slant, so the ground ahead of him and behind stays open.
        for(int attempt=0,placed=0;attempt<4 && placed==0;attempt++)
        {
            float slant=new[]{28f,14f,52f,75f}[attempt];
            var a=KnightEcho.Lane(focus,Quaternion.Euler(0,slant,0)*across,book.echoLane);
            var b=KnightEcho.Lane(focus,Quaternion.Euler(0,-slant,0)*-across,book.echoLane);
            if(attempt<3 && (a.length<7 || b.length<7))continue;
            foreach(var lane in new[]{a,b})
                if(lane.length>=4){KnightEcho.Summon(this,Attack,lane.from,lane.heading,lane.length,book.echoWarning,book.echoSpeed,pair);placed++;}
        }
    }
    // One of his guard, sent by the empty hand while the sword is still coming back: a single charge across the target.
    void Beckon()
    {
        light.Blade(.2f);
        if(!Moment(1,Attack.startup))return;
        var focus=target?target.transform.position:transform.position+transform.forward*5;
        var across=Vector3.Cross(Vector3.up,Flat(focus-transform.position).normalized)*(Random.value<.5f?1:-1);
        foreach(float slant in new[]{20f,-20f,48f,-48f})
        {
            var lane=KnightEcho.Lane(focus,Quaternion.Euler(0,slant,0)*across,book.echoLane);
            if(lane.length<7)continue;
            KnightEcho.Summon(this,Attack,lane.from,lane.heading,lane.length,book.echoWarning,book.echoSpeed,null);break;
        }
    }
    // Shattered Throne: light runs through the floor, and marked panels of it split in turn. No two marked panels touch,
    // so the unmarked stone is one connected floor.
    void Shattered()
    {
        if(!Moment(1,Attack.startup))return;
        var tip=motion.Point("Tip");tip.y=transform.position.y;
        RoyalVoice.Say("KingPlant",tip,1,Bus.Attacks,12);Dust(tip,16,1);
        RoyalBloom.Run(tip+Vector3.up*.03f,.4f,13,1.15f,.5f,.8f);
        const float grid=3.2f;
        var cells=new List<Vector2Int>();spots.Clear();
        var focus=target?hall.InverseTransformPoint(target.transform.position):hall.InverseTransformPoint(transform.position);
        var here=new Vector2Int(Mathf.RoundToInt(focus.x/grid),Mathf.RoundToInt(focus.z/grid));
        var order=new List<Vector2Int>();
        for(int x=-4;x<=4;x++)for(int z=-4;z<=4;z++)order.Add(here+new Vector2Int(x,z));
        // Nearest the target first, then outwards, in no fixed pattern.
        foreach(var c in order.OrderBy(c=>c==here?0:(c-here).magnitude+Random.Range(0,2.2f)))
        {
            if(spots.Count>=book.panels)break;
            if(cells.Any(o=>Mathf.Abs(o.x-c.x)<=1 && Mathf.Abs(o.y-c.y)<=1))continue;
            if(!Ground(hall.TransformPoint(c.x*grid,focus.y,c.y*grid),out var g) || Flat(g-hall.TransformPoint(c.x*grid,0,c.y*grid)).magnitude>.35f)continue;
            if(Flat(g-transform.position).magnitude<2.2f)continue;
            cells.Add(c);spots.Add(g);
        }
        for(int i=0;i<spots.Count;i++)ThroneEruption.Mark(this,Attack,spots[i],hall.rotation,book.panelWarning+book.panelGap*i,book.panelStand);
    }
    // The Final Coronation: he stands and the light goes out from him, three times, each ring broken somewhere else.
    void Channel()
    {
        float rate=Attack.startup/1.7f;
        light.Blade(Age<Attack.startup+Attack.active?1:0);
        // Bands of light narrow around the hilt, each heard as it takes, over the crown of voices that gathers (Sounding).
        for(int i=0;i<3;i++)
            if(Moment(i+1,(.35f+.42f*i)*rate))
            {
                RoyalVoice.Say("KingMark",motion.Point("Guard"),.35f+.1f*i,Bus.Voices,45);
                RoyalHoop.Run(()=>motion.Point("Guard"),2.3f-.5f*i,.22f,.55f);
            }
        if(Moment(4,Attack.startup))
        {
            float reach=target?Mathf.Clamp(Flat(target.transform.position-transform.position).magnitude,2.5f,15):6;
            var to=target?target.transform.position-transform.position:transform.forward;
            float facing=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg,sign=Random.value<.5f?1:-1;
            // The next break is never further round than a walk can cover between two rings, at the distance they stand.
            float last=OpenAngle(facing+Random.Range(-24f,24f),reach);
            for(int i=0;i<book.ringOffsets.Length;i++)
            {
                if(i>0)
                {
                    float seconds=book.ringOffsets[i]-book.ringOffsets[i-1];
                    float most=Mathf.Min(120,Mathf.Rad2Deg*seconds*4*.62f/reach+book.ringGap*.3f);
                    last=OpenAngle(last+sign*Random.Range(most*.7f,most),reach);
                    if(Random.value<.35f)sign=-sign;
                }
                CoronationRing.Release(this,Attack,transform.position,book.ringOffsets[i],last,Mathf.Max(book.ringGap,Mathf.Rad2Deg*2.6f/reach),book.ringSpeed);
            }
        }
        for(int i=0;i<book.ringOffsets.Length;i++)
            if(Moment(5+i,Attack.startup+book.ringOffsets[i]))
            {
                // What is heard of a ring goes out with it (CoronationRing); under it the stone gives, a little more each time.
                var tip=motion.Point("Tip");tip.y=transform.position.y;
                RoyalVoice.Say("KingStone",tip,.6f+.1f*i,Bus.Attacks,24);Dust(transform.position,10,.8f);
            }
        // The flames gutter after the last of them and his chest stands open.
        if(Age>=Attack.startup+Attack.active)
        {
            openUntil=Mathf.Max(openUntil,since+Attack.startup+Attack.active+book.gutter);
            if(Opening)light.Fade(.3f);
        }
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
    // Phantom Procession: he crosses the floor in three steps and leaves himself behind at each. Only the king moves the
    // dust, only his sabatons ring, and only his blade is lit; the pale ones hold still and can hurt nobody.
    float shadeAt,stepAt;
    void Procession(bool empty)
    {
        bool moving=book.Clip(Now.clip).steps.Any(s=>ClipTime(book.Clip(Now.clip),Age)>=s.start && ClipTime(book.Clip(Now.clip),Age)<=s.end);
        if(moving && Time.time>=shadeAt)
        {
            shadeAt=Time.time+.1f;
            var s=RoyalShade.Stand(false,transform.position,transform.rotation,.02f,.4f);
            if(s){s.Copy(motion);s.LateFade(.35f,.55f);Afterimages++;}
        }
        if(moving && Time.time>=stepAt){stepAt=Time.time+.26f;RoyalVoice.Say("KingShade",transform.position,.5f,Bus.Attacks,60);Dust(transform.position,11,.7f);}
        if(empty)light.Blade(.1f);
    }
}
