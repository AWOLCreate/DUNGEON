using System.Collections.Generic;
using UnityEngine;

// The body's side of posture breaks and finishing strikes (the person's brief, 2026-12-21, sections 1 and 3), laid over a
// creature's own clip pose as a small additive offset of its visual root, never written into its state machine:
//  - The posture break is its own moment, felt before it is read: a sharp guard-breaking crack over a deep thud, a
//    brief localized hit-stop on the creature and the player who broke it, a crimson burst, a violent jolt back that
//    collapses into a slump (shoulders dropped, knees buckled) held while the opening lasts, and a short tonal
//    confirmation that it can be finished. A normal stagger has none of this.
//  - Through a finishing strike: drawn in by the grab, straining in the anticipation, recoiling along the blow at the
//    impact and held there through the stop and follow-through, then shoved away to stumble back; a body the blow
//    killed stays on the blade until the shove and only then collapses, with the sound of it hitting the ground.
[DefaultExecutionOrder(10500)]
public sealed class ExecutionBody : MonoBehaviour
{
    sealed class Rec
    {
        public int breaks=-1;
        public float brokeAt=float.NegativeInfinity,toneAt=-1,impactAt=-1,collapseAt=-1,pushUntil=-1,pushFrom;
        public bool written,killed,released;
        public Vector3 wPos,basePos,dir;
        public Quaternion wRot,baseRot;
        public float pitch,sink;   // last offsets shown (trials)
    }
    static ExecutionBody on;
    readonly Dictionary<MonsterBrain,Rec> recs=new();
    readonly List<MonsterBrain> scan=new();
    // For trials.
    public static int BreakMoments {get;private set;}
    public static int Tones {get;private set;}
    public static int Collapses {get;private set;}
    public static float PitchOf(MonsterBrain m)=>on && m && on.recs.TryGetValue(m,out var r)?r.pitch:0;
    public static float SinkOf(MonsterBrain m)=>on && m && on.recs.TryGetValue(m,out var r)?r.sink:0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if(on)return;
        var o=new GameObject("Execution Body");
        DontDestroyOnLoad(o);
        on=o.AddComponent<ExecutionBody>();
    }
    Rec Of(MonsterBrain m){if(!recs.TryGetValue(m,out var r))recs[m]=r=new Rec{breaks=m.posture!=null?m.posture.Breaks:0};return r;}

    // From ExecutionPresence.Impact: the blow arrived.
    public static void Impacted(IExecutable t,CombatController by,bool killed)
    {
        if(!on || t is not MonsterBrain m || !m)return;
        var r=on.Of(m);
        r.impactAt=Time.time;r.killed=killed;r.released=false;r.collapseAt=-1;
        r.dir=by?Vector3.ProjectOnPlane(by.transform.forward,Vector3.up).normalized:-m.transform.forward;
        // The body stays on the blade until it is pushed away (the follow-through), then falls.
        if(killed)m.HoldDeath((ExecutionSequence.Follow-ExecutionSequence.Strike)/ExecutionSequence.Total*ExecutionSequence.Length(by?by.Pace:1)+.06f);
    }

    void LateUpdate()
    {
        ExecutionSequence.TickDuck();
        scan.Clear();
        foreach(var m in MonsterBrain.Living)if(m)scan.Add(m);
        foreach(var m in recs.Keys)if(m && !scan.Contains(m))scan.Add(m);
        float now=Time.time;
        foreach(var m in scan)Show(m,now);
        // Forget bodies that are gone.
        if(recs.Count>64 || Time.frameCount%120==0)
        {
            var gone=new List<MonsterBrain>();
            foreach(var kv in recs)if(!kv.Key || kv.Key.Life && kv.Key.Life.IsDead && kv.Value.impactAt<now-6 && !kv.Key.DeathHeld)gone.Add(kv.Key);
            foreach(var g in gone)recs.Remove(g);
        }
    }

    void Show(MonsterBrain m,float now)
    {
        if(!m.visual || m.posture==null)return;
        var v=m.visual.transform;
        var r=Of(m);
        // Take back last frame's offset, unless something else has written the root since.
        if(r.written)
        {
            if(v.localPosition==r.wPos && v.localRotation==r.wRot){v.localPosition=r.basePos;v.localRotation=r.baseRot;}
            r.written=false;
        }
        r.basePos=v.localPosition;r.baseRot=v.localRotation;
        bool dead=!m.Life || m.Life.IsDead;
        if(r.breaks<0)r.breaks=m.posture.Breaks;
        if(m.posture.Breaks>r.breaks)
        {
            r.breaks=m.posture.Breaks;
            if(!dead)Break(m,r,now);
        }
        if(r.toneAt>0 && now>=r.toneAt)
        {
            r.toneAt=-1;
            // Short, subtle confirmation that the opening can be taken.
            if(!dead && m.Open){Tones++;ExecutionSequence.Cue("Primed",m.Core,Bus.Combat,.2f,70,.78f);}
        }
        float pitch=0,sink=0;var shift=Vector3.zero;
        var holder=ExecutionLedger.Holder(m) as CombatController;
        bool finishing=holder && holder.Victim==(IExecutable)m;
        // The slump of a broken posture, eased in after the jolt and out as it gathers itself.
        if(!dead && m.posture.Broken)
        {
            float age=now-r.brokeAt,left=m.posture.Until-now;
            float a=Mathf.SmoothStep(0,1,(age-.06f)/.22f)*Mathf.Clamp01(left/.3f);
            float jolt=age<.16f?Mathf.Sin(Mathf.Clamp01(age/.16f)*Mathf.PI):0;
            pitch+=10*a-15*jolt;
            sink+=Mathf.Min(.14f,m.data.height*.07f)*a;
        }
        if(finishing)
        {
            float w=ExecutionSequence.Within(holder.Clock,holder.Pace);
            var toward=Vector3.ProjectOnPlane(holder.transform.position-m.transform.position,Vector3.up).normalized;
            switch(holder.Stage)
            {
                case ExecutionStage.Grab:shift+=toward*.07f*Mathf.SmoothStep(0,1,w);pitch+=3*w;break;
                case ExecutionStage.Anticipate:shift+=toward*.07f;pitch+=3+Mathf.Sin(now*63)*1.3f;break;   // straining against the hold
                case ExecutionStage.Strike:shift+=toward*.07f*(1-w);pitch+=3;break;
            }
            if(holder.Stage==ExecutionStage.Withdraw && r.pushUntil<0 && r.impactAt>0)
            {
                r.pushFrom=now;r.pushUntil=now+.32f;
                if(r.killed){m.ReleaseDeath();r.released=true;r.collapseAt=now+.42f;}
            }
        }
        // The blow: a recoil along its line, held through the stop and the follow-through, then shoved away.
        if(r.impactAt>0)
        {
            float s=now-r.impactAt;
            float hold=s<.08f?1:Mathf.Exp(-(s-.08f)*2.2f);
            pitch-=15*hold*Mathf.Clamp01(s/.04f);
            shift+=r.dir*.08f*hold*Mathf.Clamp01(s/.04f);
            if(s>3)r.impactAt=-1;
        }
        if(r.pushUntil>0)
        {
            float u=Mathf.InverseLerp(r.pushFrom,r.pushUntil,now);
            if(u<1)
            {
                // A stumble back under the shove, through the creature's own collision-checked step.
                m.Drift(r.dir*2.3f*(1-u));
                pitch-=8*Mathf.Sin(u*Mathf.PI);
            }
            else r.pushUntil=-1;
        }
        if(r.collapseAt>0 && now>=r.collapseAt)
        {
            r.collapseAt=-1;Collapses++;
            var at=m.transform.position+Vector3.up*.2f;
            ExecutionSequence.Cue("Fall",at,Bus.Combat,.5f,40,.8f);
            ExecutionSequence.Cue("Drop",at,Bus.Combat,.3f,50,.75f);
            if(ExecutionPresence.Armoured(m))ExecutionSequence.Cue("Armor",at,Bus.Combat,.36f,45,.8f);
        }
        r.pitch=pitch;r.sink=sink;
        if(Mathf.Abs(pitch)<.01f && sink<.0005f && shift.sqrMagnitude<1e-6f)return;
        var parent=v.parent;
        var right=parent?parent.InverseTransformDirection(m.transform.right):Vector3.right;
        var local=parent?parent.InverseTransformVector(shift):shift;
        v.localRotation=Quaternion.AngleAxis(pitch,right)*r.baseRot;
        v.localPosition=r.basePos+local-Vector3.up*sink;
        r.wPos=v.localPosition;r.wRot=v.localRotation;r.written=true;
    }

    // The posture break: the moment of opportunity.
    void Break(MonsterBrain m,Rec r,float now)
    {
        BreakMoments++;
        r.brokeAt=now;r.toneAt=now+.17f;
        var at=m.Core;
        // A sharp, unmistakable defensive collapse over a deep, short thud ("Fracture" is played by the posture itself).
        ExecutionSequence.Cue("Break",at,Bus.Combat,.62f,22,.82f);
        ExecutionSequence.Cue("Thud",at,Bus.Combat,.48f,26,.55f);
        if(ExecutionPresence.Armoured(m))ExecutionSequence.Cue("ClashSteel",at,Bus.Combat,.32f,30,.75f);
        // Crimson flecks and a quick crimson flash at the break.
        HuntCue.Burst(at,new Color(.78f,.05f,.05f),24,Vector3.up*.3f);
        SpellVisual.Burst(at,new Color(.7f,.03f,.05f),.5f,.28f);
        // A brief, localized hit-stop: the creature's pose, and the pose of the player who broke it.
        m.Stun(.1f);
        CombatController nearest=null;float best=4.5f*4.5f;
        foreach(var p in LivingPlayers.Bodies)
        {
            if(!p || !p.TryGetComponent<CombatController>(out var c))continue;
            float d=(p.transform.position-m.transform.position).sqrMagnitude;
            if(d<best){best=d;nearest=c;}
        }
        if(nearest)nearest.Stop(.08f);
    }
}
