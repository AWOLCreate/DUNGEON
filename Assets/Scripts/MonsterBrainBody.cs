using UnityEngine;

// One life, another body: a creature that sheds one shape for another (the crab of the High Altar, and what was inside it).
// Everything that hangs on the body changes with it: its clips and sockets, the places a blow can land, the hull it moves in,
// its balance, its feet and its voice. Its health, whoever it hunts and everyone listening to it stay.
public sealed partial class MonsterBrain
{
    public int Bodies {get;private set;}
    public void Become(MonsterDefinition next,GameObject body)
    {
        StopWarning();Strike=null;priorMove=null;overpowered=null;carry=1;reuse.Clear();resolved.Clear();Fresh();
        data=next;visual=body;Bodies++;
        motion=new MonsterMotion(body,next);
        feet=Feet(next,motion);
        lastHeight=new float[feet.Length];trend=new float[feet.Length];footKey=next.Voice+"Step";nextVoice=Time.time+8;
        shape.radius=next.radius;shape.height=next.height;shape.center=Vector3.up*(next.height*.5f);shape.isTrigger=false;
        posture=new EnemyPosture((int)next.Body);
        poise=0;knock=Vector3.zero;parried=heavy=false;resume=immune=0;delay=Time.time+.4f;
        if(TryGetComponent<MonsterVolumes>(out var places))places.Rebind(this,motion);
        UnblockableGlow.Forget(this);
        State=HuntState.Idle;entered=Time.time;
    }
}
