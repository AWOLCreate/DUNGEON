using System.Collections.Generic;
using UnityEngine;

// How one blow of a boss becomes the next. The Last Sovereign has his own (SovereignMoves.links); this is the same idea for
// the bosses whose blows are clips of a MonsterDefinition: the Walking Chapel and the Sea Bishop (SeaBishopFlow.cs) and the
// Iron Colossus (IronColossusFlow.cs).
// A link says: after this blow, if it went so (missed, landed, guarded, turned aside), and they stand there, go on to that
// one, and begin it not at its first pose but at the moment of its wind-up that lies nearest to where this blow has left the
// body (measured by Editor/BossFlowPoses.cs). The last blow of a string always plays out its whole recovery: that is the opening.
public sealed class BossLink
{
    public string after,to;
    public RoyalOutcome on;
    // Seconds after the blow has spent itself (the end of its active time) at which it may take over. Below zero: only when
    // the boss says so (something he threw is back in his hand).
    public float at;
    // Where in the next clip he comes in, and how long the body takes to get there.
    public float enter,blend=.2f;
    public float near,far=99,weight=1;
    // Where they stand, in degrees off his facing, right positive.
    public float left=-75,right=75;
    // Degrees a second he may come round onto them before the blow is fixed.
    public float turn=60;
    // 1 or 2: only in that half of his fight. 0: both.
    public int phase;
    // Waits for the blow's own cooldown: the great ones, that must stay rare.
    public bool rare;
    // Seconds from here until the blow lands.
    public float Warning(MonsterStrike s)=>s.startup-enter;
}

public sealed class BossFlow
{
    public readonly List<BossLink> links=new();
    // Weight of not going on, against the weights of the links.
    public float restraint=1;
    readonly HashSet<string> used=new();
    // How long after its moment a link may still be taken up, by somebody who only then steps to where it wants them. It is weighed once.
    const float Open=.4f;
    readonly HashSet<BossLink> weighed=new();
    // Blows in the string under way, and what became of the last.
    public int Blows {get;private set;}
    public string Now {get;private set;}="";
    public RoyalOutcome Outcome {get;private set;}
    public BossLink Last {get;private set;}
    // Turned aside, and going on regardless: taken up on the next frame.
    public BossLink Pending;
    // For the trials.
    public int Linked {get;private set;}
    public int Longest {get;private set;}
    public readonly Dictionary<RoyalOutcome,int> Answers=new();
    public string Only="";
    public BossLink Add(string after,RoyalOutcome on,string to,float at,float enter,float weight,float near=0,float far=99,float blend=.2f,float turn=60,int phase=0,bool rare=false,float left=-75,float right=75)
    {
        var l=new BossLink{after=after,on=on,to=to,at=at,enter=enter,weight=weight,near=near,far=far,blend=blend,turn=turn,phase=phase,rare=rare,left=left,right=right};
        links.Add(l);return l;
    }
    // A string begins with a blow he chose, and grows by the ones he is carried into.
    public void Begin(string id){used.Clear();weighed.Clear();used.Add(id);Blows=1;Now=id;Outcome=RoyalOutcome.Missed;Last=null;Pending=null;}
    public void Take(BossLink l)
    {
        used.Add(l.to);weighed.Clear();Blows++;Linked++;Longest=Mathf.Max(Longest,Blows);Answers[Outcome]=Answers.TryGetValue(Outcome,out int n)?n+1:1;
        Now=l.to;Last=l;Outcome=RoyalOutcome.Missed;Pending=null;
    }
    // A follow-up written into the string by hand.
    public void Step(string id){used.Add(id);weighed.Clear();Blows++;Linked++;Longest=Mathf.Max(Longest,Blows);Now=id;Outcome=RoyalOutcome.Missed;Last=null;Pending=null;}
    // What the party makes of his blows, told by the party itself: whoever is touched says whether it was on a raised guard.
    readonly Dictionary<Health,System.Action<CombatImpact>> ears=new();
    public void Listen(IEnumerable<Health> party,Transform mine,System.Func<MonsterStrike,bool> counts)
    {
        foreach(var h in party)
        {
            if(!h || ears.ContainsKey(h))continue;
            h.TryGetComponent<CombatController>(out var guard);
            System.Action<CombatImpact> ear=hit=>
            {
                if(Blows==0 || hit.strike==null || !hit.source || !mine || !hit.source.IsChildOf(mine) || !counts(hit.strike))return;
                Note(guard && guard.BlockedAt==Time.time?RoyalOutcome.Blocked:RoyalOutcome.Struck);
            };
            h.Impact+=ear;ears[h]=ear;
        }
    }
    public void Deafen(){foreach(var e in ears)if(e.Key)e.Key.Impact-=e.Value;ears.Clear();}
    public void End(){used.Clear();weighed.Clear();Blows=0;Now="";Last=null;Pending=null;Outcome=RoyalOutcome.Missed;}
    // What became of the blow. A parry outweighs a guard, and either outweighs a touch of somebody else.
    public void Note(RoyalOutcome what){if(what>Outcome)Outcome=what;}
    // Weighs what could grow out of this moment against letting the blow end as it was begun. from and to: the frame, in seconds
    // after the blow has spent itself. Turned aside he answers at once or not at all.
    public BossLink Weigh(float from,float to,int most,int phase,Vector3 way,Vector3 facing,System.Func<BossLink,bool> can,bool called=false,bool turned=false)
    {
        if(Now=="" || Blows>=most || Pending!=null)return null;
        way.y=0;float d=way.magnitude,side=Vector3.SignedAngle(facing,way,Vector3.up),sum=0;
        bool May(BossLink l)
        {
            if(l.after!=Now || l.phase!=0 && l.phase!=phase || used.Contains(l.to) || d<l.near || d>l.far || Only!="" && l.to!=Only)return false;
            if(turned?l.on!=RoyalOutcome.Parried:l.on==RoyalOutcome.Parried || l.on!=RoyalOutcome.Any && l.on!=Outcome)return false;
            if(!turned && (called?l.at>=0:l.at<0 || l.at>to || from>l.at+Open || weighed.Contains(l)))return false;
            // An arc that runs through his back is written with its left side beyond its right.
            if(l.left<=l.right?side<l.left || side>l.right:side<l.left && side>l.right)return false;
            return can(l);
        }
        foreach(var l in links)if(May(l))sum+=l.weight;
        if(sum<=0)return null;
        float roll=Random.value*(sum+(Only!=""?0:restraint));
        BossLink taken=null;
        foreach(var l in links)if(May(l)){if(taken==null && (roll-=l.weight)<=0)taken=l;weighed.Add(l);}
        return taken;
    }
}

// Leads the body over from where one blow has left it into the middle of another. What parts the two poses is measured once, joint
// by joint and in the space of the body, and lost along the way: joint against joint it would not do, for the wrist and what it
// holds turn against each other within a clip, and would no longer cancel out. (Blending from a held pose towards a moving one
// changes its mind about the way round when a joint has half a turn to go: the hammer was on the other side of the Colossus in a
// single frame.)
public sealed class BossEase
{
    public readonly MonsterMotion motion;
    readonly Transform root;readonly Transform[] joints;readonly Quaternion[] turn;readonly Vector3[] shift;
    // What was last laid on each joint, and what the clip had there: a clip that does not speak of a joint leaves it as it was laid.
    readonly Quaternion[] laid,plain,want;readonly Vector3[] put,bare;
    string clip="";float began,span;bool fresh;
    public BossEase(MonsterMotion m,GameObject visual)
    {
        motion=m;root=visual.transform;joints=visual.GetComponentsInChildren<Transform>();turn=new Quaternion[joints.Length];shift=new Vector3[joints.Length];laid=new Quaternion[joints.Length];plain=new Quaternion[joints.Length];want=new Quaternion[joints.Length];put=new Vector3[joints.Length];bare=new Vector3[joints.Length];
        m.Settled+=Lay;
    }
    // A long thing in the hand, and the shoulder it hangs from: on the way over its end is kept above the floor.
    Transform tip,shoulder;float low;Vector3 lift;
    public void Hold(string end,string arm){tip=System.Array.Find(joints,j=>j && j.name==end);shoulder=System.Array.Find(joints,j=>j && j.name==arm);}
    public void Begin(string id,float over)
    {
        for(int i=0;i<joints.Length;i++)if(joints[i]){turn[i]=Quaternion.Inverse(root.rotation)*joints[i].rotation;shift[i]=joints[i].localPosition;}
        low=tip?Mathf.Min(0,tip.position.y-root.position.y):0;lift=Vector3.zero;clip=id;span=Mathf.Max(.01f,over);began=Time.time;fresh=true;
    }
    void Lay()
    {
        if(clip=="")return;
        float u=(Time.time-began)/span;
        if(motion.Clip!=clip || u>=1){clip="";return;}
        float left=1-u*u*u*(10-15*u+6*u*u);var stand=root.rotation;var back=Quaternion.Inverse(stand);
        for(int i=0;i<joints.Length;i++)
        {
            var j=joints[i];if(!j || j==root)continue;
            if(!fresh && j.localRotation.Equals(laid[i]))j.localRotation=plain[i];
            if(!fresh && j.localPosition.Equals(put[i]))j.localPosition=bare[i];
            plain[i]=j.localRotation;bare[i]=j.localPosition;
        }
        // Where the clip wants every joint, before any of them is touched: a parent comes before its children.
        for(int i=0;i<joints.Length;i++)if(joints[i])want[i]=back*joints[i].rotation;
        // No higher than the clip has it, nor than where it began: a hammer with its head in the floor is drawn out, not thrown out.
        float floor=tip?Mathf.Min(root.position.y+.05f,tip.position.y,root.position.y+low+u*1.5f):0;
        for(int i=0;i<joints.Length;i++)
        {
            var j=joints[i];if(!j || j==root)continue;
            if(fresh)
            {
                var q=turn[i]*Quaternion.Inverse(want[i]);if(q.w<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                turn[i]=q;shift[i]-=j.localPosition;
            }
            j.rotation=stand*Quaternion.Slerp(Quaternion.identity,turn[i],left)*want[i];j.localPosition+=shift[i]*left;
            laid[i]=j.localRotation;put[i]=j.localPosition;
        }
        if(tip && shoulder)
        {
            var hung=shoulder.rotation;
            // Out towards where it is. Straight under the shoulder there is no saying which way is up: there it is let through a little,
            // sooner than flung from one side to the other.
            for(int n=0;n<3;n++)
            {
                var d=tip.position-shoulder.position;d.y=0;float need=floor-tip.position.y;if(need<=0)break;
                var by=Vector3.Cross(d,Vector3.up)*(need/(d.sqrMagnitude+2.5f));float a=by.magnitude;
                if(a>1e-5f)shoulder.rotation=Quaternion.AngleAxis(a*Mathf.Rad2Deg,by/a)*shoulder.rotation;
            }
            // And never faster than an arm can be lifted.
            (shoulder.rotation*Quaternion.Inverse(hung)).ToAngleAxis(out float by_,out var axis);if(by_>180)by_-=360;
            lift=Vector3.MoveTowards(lift,Mathf.Abs(by_)>.01f?back*axis*by_:Vector3.zero,620*Time.deltaTime);
            shoulder.rotation=lift.sqrMagnitude>1e-4f?Quaternion.AngleAxis(lift.magnitude,stand*lift.normalized)*hung:hung;
            int k=System.Array.IndexOf(joints,shoulder);laid[k]=shoulder.localRotation;
        }
        fresh=false;
    }
}

// The brain's part in it: straight from the blow under way into another, with the string's own quarry, already so far into its
// wind-up. A brain that nobody tells to do this never does.
public sealed partial class MonsterBrain
{
    internal bool Carry(MonsterStrike next,float enter,float blend)
    {
        if(next==null || next==Strike || !enabled || !Life || Life.IsDead || !Target || Strike==null || State is not (HuntState.Active or HuntState.Recovery))return false;
        StopWarning();Enter(HuntState.Prepare);Strike=priorMove=next;attempts++;
        began=Time.time-enter;resolved.Clear();reuse[next]=began+next.Duration+next.cooldown;
        // The blow is already so far into its wind-up, and so is its sound: heard from the start it would warn late.
        warning=SoundWindUp(next,enter);
        if(warning && warning.clip)warning.time=Mathf.Clamp(enter,0,warning.clip.length-.05f);
        if(next.defense==Defense.None)AudioCuePlayer.Play("Warning",Eye,Bus.Attacks,.41f,false,27);
        if(!Owned){Ease(next.id,blend);motion.Play(next.id,enter/next.Duration,1,.0001f);previous=motion.Point(next.socket);}
        return true;
    }
    BossEase ease;
    internal void Ease(string clip,float over,string end=null,string arm=null)
    {
        if(ease==null || ease.motion!=motion){ease=new BossEase(motion,visual);ease.Hold(end,arm);}
        ease.Begin(clip,over);
    }
    // A blow thrown by its owner is already so far into its wind-up.
    internal void Ahead(float seconds)=>began-=seconds;
}
