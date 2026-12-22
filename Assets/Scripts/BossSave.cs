using System;
using UnityEngine;

// Save overhaul, test E: the boss of an expedition left in the middle (kept in ExpeditionSave's book, laid by its Settle).
// The dungeon is built again from its seed, throne and all, so without this a King already beaten sat there once more.
//
// Kept: that he fell, where the body lies, whether his rewards were laid (an ordinary boss's and a variant's), the corpse
// rule's record of the body, and which variant he was (the lottery for it reads defeats and spent contracts, which have
// changed since). What he dropped is loot lying about, which ExpeditionSave keeps. Rewards not yet laid when the game was
// closed (it happened as he fell) are laid once after the resume.
// A fight that was not finished is not kept: he waits on his throne at full health, as when the hall is left empty.
// "Fallen" is set only after every day has been grown again, so it cannot change what the plan lays out.
public static class BossSave
{
    [Serializable] public sealed class State
    {
        public bool known,fallen,paid,variantPaid,body;
        public string variant="";
        public Vector3 at;public float yaw;
        public bool right,playerKill,granted;
        public int life=1,playerDamage,otherDamage;
        public string firstBy="",lastBy="";
    }
    public static int Laid {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()=>Laid=0;

    static GameObject Of(KistaWorld world)=>world.Bishop?world.Bishop.gameObject:world.Colossus?world.Colossus.gameObject:world.King?world.King.gameObject:null;
    public static State Take(KistaWorld world)
    {
        var s=new State();
        if(!world || world.plan==null || world.plan.boss<0)return s;
        GameObject boss=Of(world);
        s.known=boss || world.plan.defeated;s.fallen=world.plan.defeated;s.body=boss && boss.activeInHierarchy;
        if(!boss){s.paid=s.variantPaid=true;return s;}
        s.at=boss.transform.position;s.yaw=boss.transform.eulerAngles.y;
        s.paid=!world.King || world.King.Paid;
        var extra=boss.GetComponent<BossVariant>();
        s.variant=extra && extra.Variant!=null?extra.Variant.id:"";
        s.variantPaid=!extra || extra.Rewarded;
        if(boss.TryGetComponent<HarvestRight>(out var r))
        {
            s.right=true;s.life=r.life;s.playerDamage=r.playerDamage;s.otherDamage=r.otherDamage;
            s.firstBy=r.firstBy;s.lastBy=r.lastBy;s.playerKill=r.playerKill;s.granted=r.granted;
        }
        return s;
    }
    public static bool Lay(KistaWorld world,State s)
    {
        if(s==null || !s.fallen || !world || world.plan==null || world.plan.boss<0)return false;
        world.plan.defeated=true;world.plan.awake=false;
        GameObject boss=Of(world);
        if(boss)
        {
            if(s.right)
            {
                if(!boss.TryGetComponent<HarvestRight>(out var r))r=boss.AddComponent<HarvestRight>();
                r.Restore(s.life,s.playerDamage,s.otherDamage,s.firstBy,s.lastBy,s.playerKill,s.granted,true);
            }
            if(boss.TryGetComponent<BossVariant>(out var extra))extra.Lay(s.variantPaid);
            if(world.Bishop)world.Bishop.Lay(s);else if(world.Colossus)world.Colossus.Lay(s);else world.King.Lay(s);
        }
        Laid++;
        return true;
    }
}

public sealed partial class KistaSovereign
{
    public bool Paid=>paid;
    internal void Lay(BossSave.State s)
    {
        transform.SetPositionAndRotation(s.at,Quaternion.Euler(0,s.yaw,0));
        Life.Invulnerable=false;Life.ConfigureState(data.hp,0,false);
        bound.Clear();invited=false;
        Enter("Death");since=Time.time-60;LightOut=true;light.Out();
        hull.enabled=false;Volumes.enabled=false;
        // Not paid yet: Fall lays the rewards on the next frame, as it would have.
        paid=s.paid;
        if(!paid)return;
        Fallen=true;
        hull.height=1.1f;hull.radius=.55f;hull.center=Vector3.up*.55f;hull.enabled=true;
        if(!s.granted)remains.EnableCarving();
    }
}

public sealed partial class IronColossus
{
    internal void Lay(BossSave.State s)
    {
        Now=Phase.Fallen;FellAt=Time.time-60;bound.Clear();
        if(furnace)furnace.intensity=0;
        // Carved already: nothing is left of it.
        if(!s.body || s.granted){gameObject.SetActive(false);return;}
        transform.SetPositionAndRotation(s.at,Quaternion.Euler(0,s.yaw,0));
        Brain.Life.Invulnerable=false;Brain.Life.ConfigureState(Brain.Life.maxHealth,0,false);
        Brain.enabled=true;Brain.LieDead();
    }
}

public sealed partial class SeaBishop
{
    internal void Lay(BossSave.State s)
    {
        Now=Phase.Fallen;FellAt=Time.time-60;sunk=true;bound.Clear();
        // Carved already: nothing is left of him.
        if(!s.body || s.granted){gameObject.SetActive(false);return;}
        transform.SetPositionAndRotation(s.at,Quaternion.Euler(0,s.yaw,0));Shed();
        Life.Invulnerable=false;Life.ConfigureState(Life.maxHealth,0,false);Brain.enabled=true;Brain.LieDead();
    }
}

public sealed partial class MonsterBrain
{
    // Dead since before the game was closed: the body as it lay, without dying a second time.
    internal void LieDead()
    {
        StopWarning();Strike=null;
        State=HuntState.Dead;entered=Time.time-60;
        Die();
    }
}
