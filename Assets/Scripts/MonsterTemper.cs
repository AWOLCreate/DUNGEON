using UnityEngine;

// Phase IX: temperament. A stalker shadows what it has seen before committing; a territorial creature warns before it charges
// and does not leave its ground. Both are decisions about when to start a fight, never changes to how hard it hits.
public sealed partial class MonsterBrain
{
    public int Stalks {get;private set;}
    public int Warnings {get;private set;}
    public bool Provoked {get;private set;}
    public float Shadowed {get;private set;}
    public float Exposed {get;private set;}
    // Seconds a stalk has been held off by a Divine Light.
    public float Deterred {get;private set;}
    // Hurt by this quarry: ground no longer holds it back, only its leash.
    bool stalked,warned,stung,wary,regrouped;
    float regroupUntil;
    public int Regroups {get;private set;}
    bool PackNear()
    {
        foreach(var peer in group)
            if(peer!=this && !peer.Life.IsDead && peer.data.tribe==data.tribe && (peer.Pos-Pos).sqrMagnitude<=data.callRange*data.callRange)return true;
        return false;
    }
    float held,unwatched,lastLife=-1,warnAt;
    // The quarry is doing something about it: swinging, or has hurt it.
    bool Challenged(float range)
    {
        if(lastLife<0)lastLife=Life.CurrentHealth;
        bool hurt=Life.CurrentHealth<lastLife;
        lastLife=Life.CurrentHealth;
        if(hurt){stung=true;return true;}
        return Target && Target.TryGetComponent<CombatController>(out var foe) && foe.Attack!=null && range<data.stalk+2;
    }
    void Calm(){stalked=warned=stung=Provoked=regrouped=ambushed=false;unwatched=0;lastLife=-1;}
    // Keeps its distance and circles until the quarry looks away, comes for it, another of its pack commits, or patience runs out.
    bool Stalk(Vector3 diff,float range)
    {
        if(data.stalk<=0)return false;
        if(State!=HuntState.Stalk)
        {
            // Badly hurt with its pack about, it breaks off once to come in again with them.
            bool again=stalked && !regrouped && !Committed && data.callRange>0 && Life.CurrentHealth<=Life.maxHealth*.5f && PackNear();
            if(!again && (stalked || Committed || range<data.stalk*.6f || Challenged(range)))return false;
            if(!again && State!=HuntState.Alert && State!=HuntState.Pursue && State!=HuntState.Position)return false;
            if(again){regrouped=true;Regroups++;regroupUntil=Time.time+1.6f;}
            // Pack mates take opposite sides of the same quarry.
            foreach(var peer in group)
                if(peer!=this && peer.Target==Target && peer.State==HuntState.Stalk && !peer.Life.IsDead){side=-peer.side;break;}
            stalked=true;Stalks++;unwatched=0;wary=false;held=0;
            Enter(HuntState.Stalk);
        }
        var dir=diff.normalized;
        bool pack=false;
        foreach(var peer in group)
            pack|=peer!=this && peer.Target==Target && !peer.Life.IsDead && (peer.Committed || peer.State==HuntState.Pursue && (peer.Pos-Target.transform.position).sqrMagnitude<9);
        // Its back is turned.
        bool away=Vector3.Dot(Flat(Target.transform.forward).normalized,-dir)<.2f;
        // Standing in someone's light it knows it is seen, whichever way they face.
        var lamp=data.lightShy>0?LightSource.Nearest(Pos,99):null;
        bool lit=lamp && (lamp.Point-Eye).magnitude<lamp.Range*.85f && LightProbe.At(Eye)>.02f;
        // Once caught in it, it keeps the wider berth for the rest of this stalk.
        if(lit){Exposed+=Time.deltaTime;away=false;wary=true;}
        // A divine radiance does more than expose it: while it stands in one, its patience does not run down.
        if(lit && lamp.kind==LightKind.DivineLight){held+=Time.deltaTime;Deterred+=Time.deltaTime;}
        unwatched=away?unwatched+Time.deltaTime:0;
        bool fresh=Time.time<regroupUntil,pressed=Challenged(range);
        if(Age-held>data.stalkSeconds || !fresh && (range<data.stalk*.6f || pack || unwatched>.7f || pressed)){Provoked=true;Enter(HuntState.Pursue);return false;}
        Shadowed+=Time.deltaTime;
        // Round the quarry at the chosen distance.
        var ring=Target.transform.position-dir*(data.stalk+(wary?data.lightShy*3:0));
        var step=Vector3.Cross(Vector3.up,dir)*side*2.2f;
        Turn(dir,data.turnSpeed);
        Go(ring+step,data.speed*(fresh?.9f:.45f),false);
        return true;
    }
    // On its own ground it faces the intruder and makes itself heard first. Off its ground it does not follow.
    bool Guard(Vector3 diff,float range)
    {
        if(data.territory<=0)return false;
        var dir=diff.normalized;
        bool inside=Flat(Target.transform.position-Origin).magnitude<=data.territory;
        if(Challenged(range))Provoked=true;
        if(!inside && !Committed)
        {
            // Stands at the edge and watches. A blow from out there still brings it on, as far as its leash.
            if(stung)return false;
            if(State!=HuntState.Warn)Enter(HuntState.Warn);
            Turn(dir,data.turnSpeed);
            if(Flat(Origin-Pos).magnitude>data.territory*.6f)Go(Origin,data.speed*.4f,false);else Go(Pos,0,false);
            return true;
        }
        if(Provoked)return false;
        if(!warned)
        {
            if(range<data.warnRange*.6f){Provoked=true;return false;}
            warned=true;Warnings++;warnAt=Time.time;
            if(State!=HuntState.Warn)Enter(HuntState.Warn);
            Voice("Alert",.5f);
            Stimulus.Emit(Eye,transform,NoiseKind.Shout);
        }
        if(Time.time-warnAt>data.warnSeconds || range<data.warnRange*.6f || State!=HuntState.Warn){Provoked=true;Enter(HuntState.Pursue);return false;}
        Turn(dir,data.turnSpeed);
        Go(Pos,0,false);
        return true;
    }
}
