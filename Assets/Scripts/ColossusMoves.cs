using System;
using UnityEngine;

// The Iron Colossus's fight as data (written by PhaseXCreatures.Colossus into Resources/World/Hollowdeep/Creatures).
// An action is a list of beats; a beat is one clip with at most one blow. Metres, seconds, degrees; right is his right.
public enum ColossusCurve { Ease, Burn, Brake, Burst }
// What a beat does beyond playing its clip and moving his root by the clip's table.
public enum ColossusWork { None, Cap, Sweep, Rake, Stomp, Fault, Haul, Rush, Hook, Piston, Dash, Crosscut, Vault, Backdraft, Vent, Jam, Knock, Slump, Recover }

[Serializable] public sealed class ColossusStep
{
    public float start,end,forward,right,yaw;
    public ColossusCurve curve;
    // Share of the step done at a moment of the clip. A burn is at full speed within a tenth of a second.
    public float Done(float t)
    {
        float s=Mathf.Max(.001f,end-start),u=Mathf.Clamp01((t-start)/s);
        if(curve==ColossusCurve.Ease)return u*u*(3-2*u);
        if(curve==ColossusCurve.Brake)return 1-(1-u)*(1-u);
        float up=(curve==ColossusCurve.Burn?.1f:.08f)/s,down=curve==ColossusCurve.Burst?.1f/s:0,area=1-up/2-down/2;
        if(u<up)return u*u/(2*up)/area;
        if(u<=1-down)return (up/2+u-up)/area;
        float r=1-u;return 1-r*r/(2*down)/area;
    }
}
[Serializable] public sealed class ColossusClip { public string name;public float length;public bool loop;public ColossusStep[] root; }
[Serializable] public sealed class ColossusBurn
{
    public float start,end;
    [Tooltip("Shutters that slam shut when it ends.")] public int spends=4;
}
[Serializable] public sealed class ColossusBeat
{
    public string clip="",strike="";
    public ColossusWork work;
    [Tooltip("Degrees a second he turns onto his aim, until the lock.")] public float track;
    [Tooltip("The moment his aim is fixed.")] public float lockAt;
    [Tooltip("How far to his right the blow lands: he aims that much off, so it is the blow that comes down on them.")] public float aim;
    [Tooltip("How much nearer to him than the striking point the blow is judged from.")] public float inset;
    [Tooltip("The shutters snap wide: direction chosen.")] public float snapAt=-1;
    [Tooltip("The clip waits here for so many seconds; everything after it comes later by as much.")] public float holdAt,hold;
    [Tooltip("Length in seconds when it is not the clip's own: an opening. Played from this moment of the clip.")] public float length,from;
    [Tooltip("The beat ends here however much of the clip is left.")] public float cut;
    public ColossusBurn[] burns=Array.Empty<ColossusBurn>();
    [Tooltip("A perfect guard stops the blow. Otherwise it only costs him posture.")] public bool stops=true;
    [Tooltip("What a perfect guard is worth, as a multiple of the usual.")] public float pressure=1;
    [Tooltip("Seconds he is stuck after the blow (the Opening column), for the report and the trials.")] public float opening;
    // Set on a beat he is carried into from another blow (IronColossusFlow.cs): how far into its clip he comes in, and how long the body takes to get there.
    [NonSerialized] public float enter,blend;
}
[Serializable] public sealed class ColossusAction
{
    public string id,title;
    public int phase=1;
    public float near,far=99,cooldown=5,weight=1;
    [Tooltip("Only below this share of his health.")] public float below;
    public bool ultimate;
    [Tooltip("Degrees off his facing at which he will still begin it.")] public float angle=20;
    public int burns;
    public ColossusBeat[] beats;
}

public sealed class ColossusMoves:ScriptableObject
{
    public ColossusClip[] clips=Array.Empty<ColossusClip>();
    public ColossusAction[] actions=Array.Empty<ColossusAction>();
    [Header("Pace")]
    public float turnCold=40,turnHot=75,speedCold=1.45f,speedHot=1.8f;
    [Tooltip("Rest between two cold actions, and after every second one.")] public float rest=.9f,breath=1.7f;
    [Tooltip("Between two burning strings.")] public Vector2 reposition=new(.3f,.5f);
    [Tooltip("A target this far off for this long draws the Rush: its weight is multiplied.")] public float farFrom=7,farFor=.6f,farLean=3;
    [Tooltip("The first Rush after the restart holds its wind-up this much longer.")] public float firstHold=.45f;
    [Header("Blows")]
    [Tooltip("Half the thickness of a man, added to every blow.")] public float body=.35f;
    public float bootRadius=1.5f,bootPush=6,dragBy=1.5f,throwBy=3,wallSlump=2;
    public float ringFrom=1.5f,ringSpeed=9,seamSpeed=15,seamLead=.65f,seamAt=1.1f,vaultShort=5.36f,vaultMark=1.3f;
    [Tooltip("Someone behind him for this long is slid back onto, this far at most.")] public float behindFor=2.5f,slideBack=1.2f;
    public float backdraftClear=5,dashGap=5;
    [Header("Finish")]
    public Vector2 finishShare=new(.13f,.24f);

    static ColossusMoves live;
    public static ColossusMoves Live=>live?live:live=Resources.Load<ColossusMoves>("World/Hollowdeep/Creatures/ColossusMoves");
    public ColossusAction Action(string id)=>Array.Find(actions,a=>a.id==id);
    public ColossusClip Clip(string name)=>Array.Find(clips,c=>c.name==name);
}
