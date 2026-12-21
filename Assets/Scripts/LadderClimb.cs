using System.Collections.Generic;
using StarterAssets;
using UnityEngine;

// Phase X milestone 5: a climbable ladder. Its transform's forward points away from what it leans on, toward the climber.
// Base is where the climber's feet start, on the floor in front of the ladder; Height is the climb to the upper landing;
// TopExit is a standing point on that landing. A player mounts by walking into the ladder face or pressing E at either end.
public sealed class LadderClimb:MonoBehaviour
{
    public static readonly List<LadderClimb> All=new();
    [Tooltip("Rise from the floor to the upper landing, metres.")]
    public float height=3;
    [Tooltip("Upper landing point, local to the ladder.")]
    public Vector3 topLocal=new(0,3,-1.1f);
    [Tooltip("How far in front of the ladder the climber's feet are held.")]
    public float stand=.48f;
    public float Height=>height;
    public Vector3 Base=>transform.position+transform.forward*stand;
    public Vector3 BottomExit=>transform.position+transform.forward*(stand+.35f);
    public Vector3 TopExit=>transform.TransformPoint(topLocal);
    public int Climbers {get;private set;}
    FirstPersonController near;

    void OnEnable()=>All.Add(this);
    void OnDisable()=>All.Remove(this);
    public void Mounted(FirstPersonController p){Climbers++;AudioCuePlayer.Play("Climb",p.transform.position,Bus.Environment,.5f);}
    public void Dismounted(FirstPersonController p){Climbers=Mathf.Max(0,Climbers-1);}

    void Update()
    {
        if(!near)near=DungeonParty.Local<FirstPersonController>();
        if(!near || near.Climbing || near.Ladder)return;
        var p=near.transform.position;
        // Bottom: E within reach, or walking into the face while looking at it.
        var flat=Vector3.ProjectOnPlane(p-Base,Vector3.up);
        bool atFoot=Mathf.Abs(p.y-Base.y)<.6f && flat.magnitude<.9f;
        bool facing=Vector3.Dot(near.transform.forward,-transform.forward)>.6f;
        bool pushing=ControlBindings.Held(ControlAction.Forward) && facing && flat.magnitude<.55f;
        if(atFoot && (pushing || ControlBindings.Down(ControlAction.Use) && facing)){near.BeginClimb(this,false);return;}
        // Top: E standing at the landing edge, facing the drop.
        if((p-TopExit).sqrMagnitude<1.2f*1.2f && Mathf.Abs(p.y-TopExit.y)<.6f && ControlBindings.Down(ControlAction.Use))near.BeginClimb(this,true);
    }
    void OnGUI()
    {
        if(!near || near.Climbing)return;
        var p=near.transform.position;
        bool foot=(p-Base).sqrMagnitude<1.4f*1.4f && Mathf.Abs(p.y-Base.y)<.6f;
        bool top=(p-TopExit).sqrMagnitude<1.4f*1.4f && Mathf.Abs(p.y-TopExit.y)<.6f;
        if(foot || top)GUI.Label(new Rect(Screen.width*.5f-110,Screen.height*.62f,220,24),top?ControlBindings.Label(ControlAction.Use)+"  climb down the ladder":ControlBindings.Label(ControlAction.Use)+" or walk into it  climb");
    }
}
