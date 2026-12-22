using System.Collections.Generic;
using StarterAssets;
using UnityEngine;

// Phase X milestone 5: a climbable ladder. Its transform's forward points away from what it leans on, toward the climber.
// Base is where the climber's feet start, on the floor in front of the ladder; Height is the climb to the upper landing;
// TopExit is a standing point on that landing. A player mounts by walking into the ladder face or pressing E at either end.
// In a spike pit (pit set) there is no ladder, only a stretch of broken wall: Jump scrambles up it from inside, by itself,
// and nothing is ever offered at the rim. (Offered there, it carried people down through a cover that was still shut.)
public sealed class LadderClimb:MonoBehaviour
{
    public static readonly List<LadderClimb> All=new();
    [Tooltip("Rise from the floor to the upper landing, metres.")]
    public float height=3;
    [Tooltip("Upper landing point, local to the ladder.")]
    public Vector3 topLocal=new(0,3,-1.1f);
    [Tooltip("How far in front of the ladder the climber's feet are held.")]
    public float stand=.48f;
    [System.NonSerialized] public SpikePit pit;
    public float Height=>height;
    public Vector3 Base=>transform.position+transform.forward*stand;
    public Vector3 BottomExit=>transform.position+transform.forward*(stand+.35f);
    public Vector3 TopExit=>transform.TransformPoint(topLocal);
    public int Climbers {get;private set;}
    FirstPersonController near;
    float reaching=-1;

    void OnEnable()=>All.Add(this);
    void OnDisable()
    {
        All.Remove(this);reaching=-1;
        // The scramble goes up by itself: whoever was on it has their own keys back however it ends.
        if(pit && near && near.Ladder==this)near.ClimbAxisOverride=null;
    }
    public void Mounted(FirstPersonController p){Climbers++;AudioCuePlayer.Play("Climb",p.transform.position,Bus.Environment,.5f);}
    public void Dismounted(FirstPersonController p){Climbers=Mathf.Max(0,Climbers-1);if(pit)p.ClimbAxisOverride=null;}

    void Update()
    {
        if(!near)near=DungeonParty.Local<FirstPersonController>();
        if(!near || near.Climbing || near.Ladder)return;
        if(pit){Scramble();return;}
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
    // ---- Out of a spike pit -------------------------------------------------------------------------------------------
    // Whether the player is down in the pit and free to climb: from anywhere in it, whichever way they look (it is dark).
    public bool Offered=>pit && near && !near.Climbing && pit.Holds(near.transform.position) &&
        near.TryGetComponent<CombatController>(out var c) && c.CanInteract && !c.MenuOpen;
    void Scramble()
    {
        if(!Offered){reaching=-1;return;}
        if(reaching<0)
        {
            if(!ControlBindings.Down(ControlAction.Jump))return;
            // A cover laid again over someone down there gives way from below.
            if(!pit.Open){pit.Break("player");return;}
            reaching=0;
        }
        // Across the pit to the broken wall, then up it.
        if(near.TryGetComponent<StarterAssetsInputs>(out var keys))keys.jump=false;
        reaching+=Time.deltaTime;
        var way=Vector3.ProjectOnPlane(Base-near.transform.position,Vector3.up);
        if(way.magnitude>.12f && reaching<.7f)
        {
            near.GetComponent<CharacterController>().Move(Vector3.ClampMagnitude(way,5*Time.deltaTime));
            return;
        }
        reaching=-1;
        if(near.BeginClimb(this,false))near.ClimbAxisOverride=1;
    }
    void OnGUI()
    {
        if(!near || near.Climbing)return;
        if(pit)
        {
            // Just above the line that offers to break off the stakes.
            if(Offered)GUI.Box(new Rect(Screen.width*.5f-140,Screen.height*.62f-32,280,28),ControlBindings.Label(ControlAction.Jump)+"  Climb out");
            return;
        }
        var p=near.transform.position;
        bool foot=(p-Base).sqrMagnitude<1.4f*1.4f && Mathf.Abs(p.y-Base.y)<.6f;
        bool top=(p-TopExit).sqrMagnitude<1.4f*1.4f && Mathf.Abs(p.y-TopExit.y)<.6f;
        if(foot || top)GUI.Label(new Rect(Screen.width*.5f-110,Screen.height*.62f,220,24),top?ControlBindings.Label(ControlAction.Use)+"  climb down the ladder":ControlBindings.Label(ControlAction.Use)+" or walk into it  climb");
    }
}
