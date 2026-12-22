using UnityEngine;

// The first eight are the Kista's. Hollowdeep's eight (Phase X milestone 32, spec 166) are appended: saved responses
// index by this number.
public enum SpaceTone { Outside,Passage,Garden,Cave,Crimson,Timber,Vigil,Throne,
    Tunnel,Chamber,Crystal,Shaft,Foundry,Machine,Excavation,Arena }
[System.Serializable]
public class StoneResponse
{
    public float decay,early,tail,damping,delay;
    public StoneResponse(float seconds,float first,float late,float hf,float time)
    {decay=seconds;early=first;tail=late;damping=hf;delay=time;}
    public static StoneResponse[] Defaults()=>new StoneResponse[]{
        new(.12f,-4800,-5600,.5f,.009f),new(.36f,-1840,-2450,.74f,.011f),
        new(.53f,-2210,-2690,.55f,.021f),new(1.05f,-1720,-2210,.57f,.044f),
        new(.92f,-1590,-2080,.79f,.025f),new(.26f,-2370,-3020,.46f,.013f),
        new(1.14f,-1630,-2100,.72f,.033f),new(1.88f,-1460,-1910,.78f,.06f)};
    // Hollowdeep, in SpaceTone order from Tunnel. Kept dry enough that the direct sound stays clear:
    //   Tunnel      narrow mining tunnel: short, close flutter, dull (timber and rubble soak the highs)
    //   Chamber     shored wooden chamber: short and warm
    //   Crystal     large crystal cavern: long and bright, the crystals ring
    //   Shaft       vertical shaft: long, late tail from far above, little early sound
    //   Foundry     industrial foundry: big hard iron hall, mid-long, metallic
    //   Machine     mechanical chamber: medium, hard close reflections off iron
    //   Excavation  deep excavation: very large open dig, long dark tail
    //   Arena       monumental boss arena: the longest and largest
    public static StoneResponse[] Hollowdeep()=>new StoneResponse[]{
        new(.42f,-1500,-2600,.42f,.007f),new(.48f,-2000,-2500,.5f,.012f),
        new(2.3f,-1700,-1650,.92f,.038f),new(2.6f,-2600,-1750,.6f,.075f),
        new(1.55f,-1450,-1850,.7f,.03f),new(.85f,-1250,-2150,.66f,.016f),
        new(2.9f,-2100,-1700,.48f,.06f),new(3.4f,-1550,-1600,.74f,.07f)};
    // The Drowned Cathedral, in the order of the first eight: high stone vaults over standing water. Longer than anything above
    // ground, and brighter than the mines; the corridors ring, the High Altar goes on for the better part of four seconds.
    public static StoneResponse[] Cathedral()=>new StoneResponse[]{
        new(.12f,-4800,-5600,.5f,.009f),new(1.1f,-1750,-2300,.64f,.012f),
        new(2.4f,-1850,-1980,.66f,.032f),new(2.0f,-1750,-2020,.58f,.04f),
        new(2.9f,-1750,-1880,.60f,.04f),new(1.8f,-1850,-2060,.55f,.026f),
        new(3.1f,-1700,-1820,.62f,.045f),new(3.7f,-1600,-1720,.66f,.065f)};
    public static StoneResponse For(StoneResponse[] saved,SpaceTone tone)
    {
        int i=(int)tone;
        if(saved!=null && i<saved.Length)return saved[i];
        if(tone>=SpaceTone.Tunnel)return Hollowdeep()[i-(int)SpaceTone.Tunnel];
        return Defaults()[Mathf.Clamp(i,0,7)];
    }
}
public sealed partial class KistaWorld
{
    public static bool Dry;
    public BiomeDefinition Biome=>biome;
    SpaceTone sourceTone,listenerTone;
    string cue;
    bool blocked;
    float ambience;
    public SpaceTone Region(Vector3 position)
    {
        var p=transform.InverseTransformPoint(position);
        for(int i=0;i<rooms.Count;i++)
        {
            var r=plan.rooms[i];var v=rooms[i].InverseTransformPoint(position);
            if(HollowRegion(r.region))
            {
                if(Mathf.Abs(v.x)>r.width/2 || Mathf.Abs(v.z)>r.length/2 || v.y<-.48f || v.y>Mathf.Max(r.height,LiftRise(i)))continue;
                return HollowTone(i);
            }
            if(r.theme=="Gallery" && v.y<-.2f && v.y>=-4 && Mathf.Abs(v.x-6)<4 && Mathf.Abs(v.z)<4)
                return SpaceTone.Cave;
            if(Mathf.Abs(v.x)>r.width/2 || Mathf.Abs(v.z)>r.length/2 || v.y<-.48f || v.y>r.height)continue;
            return r.theme switch{
                "Throne"=>SpaceTone.Throne,"Vigil"=>SpaceTone.Vigil,"Den"=>SpaceTone.Cave,
                "Barracks"=>SpaceTone.Timber,"Gallery" when v.y>4 && Mathf.Abs(v.x)<2=>SpaceTone.Passage,
                _=>r.depth>.45f?SpaceTone.Crimson:SpaceTone.Garden};
        }
        foreach(var way in plan.ways)
        {
            for(int i=1;i<way.steps.Length;i++)
            {
                var start=way.steps[i-1];var dir=way.steps[i]-start;
                float t=Vector3.Dot(Vector3.ProjectOnPlane(p-start,Vector3.up),dir)/(dir.x*dir.x+dir.z*dir.z);
                var rel=p-(start+dir*Mathf.Clamp01(t));
                if(rel.y<-.48f || rel.y>6 || rel.x*rel.x+rel.z*rel.z>11)continue;
                if(hollow)return SpaceTone.Tunnel;
                return way.azure?SpaceTone.Vigil:way.style=="Bridge"?SpaceTone.Outside:SpaceTone.Passage;
            }
        }
        return SpaceTone.Outside;
    }
    // 0 to 1: how blue the fires around a point are, for the ambience crossfade (the person's design: as the red torches
    // give way to blue, the Overgrown Arches bed gives way to Blue Torch Halls, so danger is felt before it is seen).
    // Lit fires within 30 m, nearer ones counting more; the royal halls themselves are fully blue, the crimson deep a little.
    public float Blueness(Vector3 p)
    {
        float least=Region(p) switch{SpaceTone.Vigil or SpaceTone.Throne=>1f,SpaceTone.Crimson=>.25f,_=>0f};
        float all=0,blue=0;
        foreach(var f in fires)
        {
            if(!f.lamp || !f.lamp.gameObject.activeInHierarchy)continue;   // put-out fires only: far lamps are switched off for speed
            float d2=(f.lamp.transform.position-p).sqrMagnitude;
            if(d2>900)continue;
            float k=1/(1+d2/36);
            all+=k;if(f.hue==2)blue+=k;
        }
        return Mathf.Max(least,all>0?blue/all:0);
    }
    public void Reflections(AudioReverbFilter fx,Vector3 p,Vector3 ear,string name,bool wall)
    {
        cue=name;blocked=wall;sourceTone=Region(p);listenerTone=Region(ear);
        if(Dry || sourceTone==SpaceTone.Outside)return;
        var data=StoneResponse.For(biome.responses,sourceTone);
        fx.reverbPreset=AudioReverbPreset.User;
        fx.dryLevel=0;fx.room=-440;fx.roomHF=-395;fx.decayTime=data.decay;fx.decayHFRatio=data.damping;
        fx.reflectionsLevel=data.early;fx.reflectionsDelay=data.delay;
        fx.reverbLevel=data.tail-(wall?300:0);fx.reverbDelay=data.delay*.64f;
        fx.enabled=true;
    }
    // Hollowdeep rooms take their sound from what is in them: the boss's arena, a lift shaft, an engine's chamber, or
    // otherwise the depth region (shored works, crystal hollows, foundry, excavation). Worked out once per room.
    static bool HollowRegion(string region)=>region is "works" or "hollows" or "foundry" or "below";
    bool hollow=>plan.rooms.Count>0 && HollowRegion(plan.rooms[0].region) || plan.rooms.Exists(r=>HollowRegion(r.region));
    readonly System.Collections.Generic.Dictionary<int,SpaceTone> hollowTones=new();
    readonly System.Collections.Generic.Dictionary<int,float> shaftRise=new();
    float LiftRise(int room){HollowTone(room);return shaftRise.TryGetValue(room,out var h)?h:0;}
    public SpaceTone HollowTone(int room)
    {
        if(hollowTones.TryGetValue(room,out var known))return known;
        var r=plan.rooms[room];var t=rooms[room];
        bool Inside(Vector3 w){var v=t.InverseTransformPoint(w);return Mathf.Abs(v.x)<=r.width/2+.5f && Mathf.Abs(v.z)<=r.length/2+.5f && v.y>-30 && v.y<30;}
        SpaceTone tone;
        if(room==plan.boss)tone=SpaceTone.Arena;
        else if(MineLift.All.Exists(l=>l && Inside(l.transform.position))){tone=SpaceTone.Shaft;shaftRise[room]=r.height+12;}
        else if(System.Array.Exists(FindObjectsByType<MineEngine>(),e=>Inside(e.transform.position)) ||
                System.Array.Exists(FindObjectsByType<MineLever>(),e=>Inside(e.transform.position)))tone=SpaceTone.Machine;
        else tone=r.region switch{"hollows"=>SpaceTone.Crystal,"foundry"=>SpaceTone.Foundry,"below"=>SpaceTone.Excavation,_=>SpaceTone.Chamber};
        // Rooms are furnished a moment after they are laid; do not remember a guess made before then.
        if(Time.timeSinceLevelLoad>2)hollowTones[room]=tone;
        return tone;
    }
    void Air(Vector3 p)
    {
        if(Time.time<ambience)return;
        ambience=Time.time+8+Mathf.Repeat(Time.time*1.24f,8);
        var region=Region(p);
        // While the Sovereign is on his feet there is no bell in his hall but his own.
        if(region==SpaceTone.Outside || region==SpaceTone.Throne && plan.awake && !plan.defeated)return;
        var source=p+Quaternion.Euler(0,Time.time*37,0)*Vector3.forward*5+Vector3.up*2;
        string key=(region==SpaceTone.Throne || region==SpaceTone.Vigil) && !plan.defeated?"Toll":
            region==SpaceTone.Garden?"Draft":"Dust";
        // Under the sea it is water finding its way in, the roof taking the weight, and a bell nobody rings.
        if(CathedralPlan.Here(plan) && AudioCuePlayer.Has("CathedralDrip"))key=(region==SpaceTone.Throne || region==SpaceTone.Vigil) && !plan.defeated?"CathedralBell":Mathf.Repeat(Time.time*.37f,1)<.7f?"CathedralDrip":"CathedralGroan";
        AudioCuePlayer.Play(key,source,Bus.Environment,.15f);
    }
}
