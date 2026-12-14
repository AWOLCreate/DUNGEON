using UnityEngine;

public enum SpaceTone { Outside,Passage,Garden,Cave,Crimson,Timber,Vigil,Throne }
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
}
public sealed partial class KistaWorld
{
    public static bool Dry;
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
                return way.azure?SpaceTone.Vigil:way.style=="Bridge"?SpaceTone.Outside:SpaceTone.Passage;
            }
        }
        return SpaceTone.Outside;
    }
    public void Reflections(AudioReverbFilter fx,Vector3 p,Vector3 ear,string name,bool wall)
    {
        cue=name;blocked=wall;sourceTone=Region(p);listenerTone=Region(ear);
        if(Dry || sourceTone==SpaceTone.Outside)return;
        var data=biome.responses[(int)sourceTone];
        fx.reverbPreset=AudioReverbPreset.User;
        fx.dryLevel=0;fx.room=-440;fx.roomHF=-395;fx.decayTime=data.decay;fx.decayHFRatio=data.damping;
        fx.reflectionsLevel=data.early;fx.reflectionsDelay=data.delay;
        fx.reverbLevel=data.tail-(wall?300:0);fx.reverbDelay=data.delay*.64f;
        fx.enabled=true;
    }
    void Air(Vector3 p)
    {
        if(Time.time<ambience)return;
        ambience=Time.time+8+Mathf.Repeat(Time.time*1.24f,8);
        var region=Region(p);
        if(region==SpaceTone.Outside)return;
        var source=p+Quaternion.Euler(0,Time.time*37,0)*Vector3.forward*5+Vector3.up*2;
        string key=(region==SpaceTone.Throne || region==SpaceTone.Vigil) && !plan.defeated?"Toll":
            region==SpaceTone.Garden?"Draft":"Dust";
        AudioCuePlayer.Play(key,source,Bus.Environment,.19f);
    }
}
