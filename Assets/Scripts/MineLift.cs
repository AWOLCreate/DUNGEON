using System.Collections.Generic;
using StarterAssets;
using UnityEngine;

// Phase X milestone 5: a mining lift. A cage rides between its floor landing (0) and its upper landing (rise).
// Board it and stand still for a moment: it carries you to the other landing. Stand at a landing while it is at the
// other end and it comes to you. It never leaves with someone half aboard, it waits at a landing for anyone in its path,
// and if it is ever blocked it goes back to the landing it came from, so it never strands a player.
// Single player: the local player rides; state also registers with WorldSync for a later network hook.
[DefaultExecutionOrder(-60)]
public sealed class MineLift:MonoBehaviour,IWorldSynced
{
    public static readonly List<MineLift> All=new();
    public float rise=4.5f,speed=1.6f,dwell=1.2f;
    public Transform cage;
    public string key;
    public float Position {get;private set;}      // 0 floor, 1 top
    public int Target {get;private set;}          // 0 or 1
    public bool Moving=>!Mathf.Approximately(Position,Target);
    public int Trips {get;private set;}
    public string SyncKey=>key;
    float boarded,waiting,stuck;
    FirstPersonController rider;
    Vector3 last;

    void OnEnable(){All.Add(this);WorldSync.Register(this);}
    void OnDisable(){All.Remove(this);WorldSync.Unregister(this);}
    Vector3 Deck=>cage.position+Vector3.up*.24f;
    bool Aboard(Transform t)
    {
        var l=cage.InverseTransformPoint(t.position);
        return Mathf.Abs(l.x)<1.42f && Mathf.Abs(l.z)<1.42f && l.y>-.3f && l.y<.75f;
    }
    bool AtLanding(Transform t,int which)
    {
        var floor=transform.position+Vector3.up*(which*rise);
        var l=transform.InverseTransformPoint(t.position);
        return Mathf.Abs(t.position.y-floor.y)<.7f && Mathf.Abs(l.x)<3 && Mathf.Abs(l.z)<3.4f && !Aboard(t);
    }
    public void Call(int landing){if(!Moving && Position!=landing){Target=landing;Trips++;}}
    public void Request(int player,string verb,int a,int b){if(verb=="call")Call(Mathf.Clamp(a,0,1));}
    public string SaveState()=>Position.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture)+";"+Target;
    public void LoadState(string s)
    {
        var p=s.Split(';');
        if(p.Length==2 && float.TryParse(p[0],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var at)){Position=at;Target=p[1]=="1"?1:0;}
    }
    void Update()
    {
        if(!rider)rider=DungeonParty.Local<FirstPersonController>();
        bool on=rider && !rider.Climbing && Aboard(rider.transform);
        float dt=Time.deltaTime;
        if(WorldSync.Authority && !Moving)
        {
            // Board and stand still: go to the other landing.
            boarded=on && rider.DesiredVelocity.sqrMagnitude<.05f?boarded+dt:0;
            if(boarded>dwell){boarded=0;Call(Target==0?1:0);}
            // Called from the landing it is not at.
            for(int w=0;w<2;w++)if(rider && w!=Target && AtLanding(rider.transform,w)){waiting+=dt;if(waiting>.6f){waiting=0;Call(w);}}
        }
        float before=Position;
        if(Moving)
        {
            FxWorks.Lift(this,cage);
            float step=speed/rise*dt;
            float next=Mathf.MoveTowards(Position,Target,step);
            // Never crush: a body under a descending cage or over a rising one stops it, then it goes back to the floor.
            var probe=cage.position+Vector3.up*(next>Position?2.9f:-.05f);
            if(Physics.CheckBox(probe+Vector3.up*(next>Position?.1f:-.1f),new Vector3(1.35f,.12f,1.35f),cage.rotation,~0,QueryTriggerInteraction.Collide) &&
               BlockedByBody(probe))
            {
                stuck+=dt;
                // Blocked for 3 s: go back where it came from. Rising, that is the floor; sinking, the top landing. (It used to
                // always head for the floor, so a body under a sinking cage, such as a Hound idling in the shaft, held it
                // stopped mid-shaft for good: Target was already the floor. QA 2026-12-19, PhaseXVertical seed 27.)
                if(stuck>3){stuck=0;Target=next>Position?0:1;}
            }
            else{stuck=0;Position=next;}
        }
        float delta=(Position-before)*rise;
        // Carry the local player with the deck, before their own movement runs this frame: rising, the body moves
        // first and the deck follows; sinking, the deck moves first.
        var cc=on?rider.GetComponent<CharacterController>():null;
        bool carry=cc && cc.enabled && Mathf.Abs(delta)>0;
        if(carry && delta>0)cc.Move(Vector3.up*delta);
        cage.localPosition=Vector3.up*(Position*rise);
        if(carry && delta<0)cc.Move(Vector3.up*delta+Vector3.down*.01f);
        if(Moving && Mathf.Approximately(before,Target==1?0:1))AudioCuePlayer.Play("LiftWinch",cage.position,Bus.Environment,.55f);
    }
    bool BlockedByBody(Vector3 probe)
    {
        foreach(var c in Physics.OverlapBox(probe,new Vector3(1.35f,.25f,1.35f),cage.rotation,~0,QueryTriggerInteraction.Collide))
            if(c.GetComponentInParent<CharacterController>() || c.GetComponentInParent<MonsterBrain>())
                if(!(rider && c.transform.IsChildOf(rider.transform) && Aboard(rider.transform)))return true;
        return false;
    }
    void OnGUI()
    {
        if(!rider)return;
        if(Aboard(rider.transform) && !Moving)GUI.Label(new Rect(Screen.width*.5f-110,Screen.height*.62f,220,24),"Lift: stand still to ride");
    }
}
