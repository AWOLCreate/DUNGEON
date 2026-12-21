using System.Linq;
using UnityEngine;

// Phase VIII+ item 144/152: the encounter can end without a death. If nobody living is left in the hall
// (everyone inside fell, or the last one left by a Passage Stone), the King goes back to his throne restored
// and the hall opens. The developer panel uses the same reset.
public sealed partial class KistaSovereign
{
    [Header("Encounter reset")]
    public float emptyHallReset=8;
    public int Resets {get;private set;}
    public float EmptyFor=>emptySince<0?0:Time.time-emptySince;
    Vector3 seatAt;
    Quaternion seatFacing;
    bool seated;
    float emptySince=-1;
    void Seat(){seatAt=transform.position;seatFacing=transform.rotation;seated=true;}
    void Wipe()
    {
        if(DungeonParty.Guest || Puppet || Phase=="Throne" || Phase=="Rise" || Life.IsDead || world.plan.defeated){emptySince=-1;return;}
        // Whoever the seal holds is inside by definition; the wider test catches someone standing in the band by the wall.
        bound.RemoveWhere(h=>!h || h.IsDead);
        bool anyone=bound.Count>0;
        if(!anyone)foreach(var h in RoyalHazard.Party())if(Inside(h.transform.position,.3f)){anyone=true;break;}
        if(anyone){emptySince=-1;return;}
        if(emptySince<0)emptySince=Time.time;
        else if(Time.time-emptySince>=emptyHallReset && ResetEncounter())Debug.Log($"Kista: nobody left in the hall for {emptyHallReset} s, the King returns to his throne (party {RoyalHazard.Party().Count()})");
    }
    public bool ResetEncounter()
    {
        if(DungeonParty.Guest || !seated || Life.IsDead || world.plan.defeated)return false;
        RoyalHazard.ClearAll();
        KistaWorld.RoyalSurge=0;AudioCuePlayer.Quiet(0);
        RoyalHazard.Share("surge","",transform.position,0);
        if(aura){Destroy(aura);aura=null;}
        seams.Clear();
        Volumes.GapsOpen=false;
        Stage=1;
        Life.Invulnerable=false;
        Life.RestoreFullHealth();
        posture.Clear();
        bound.Clear();
        invited=false;provoked=false;flurry=0;released=false;armorShown=false;
        Ability="";ChainIndex=0;FallsLeft=0;
        emptySince=-1;
        Enter("Throne");Attack=null;
        transform.SetPositionAndRotation(seatAt,seatFacing);
        hull.enabled=false;Volumes.enabled=false;glow.enabled=false;
        world.plan.awake=false;
        for(int i=0;i<7;i++)motion.Play("Throne",0);
        AudioCuePlayer.Play("Toll",transform.position,Bus.World,.5f);
        Resets++;
        return true;
    }
    // Developer panel only.
    public bool DevAwaken(){if(DungeonParty.Guest || Stage!=1 || Phase=="Throne" || Phase=="Rise" || Life.IsDead)return false;Awaken();return true;}
    public string[] AttackIds=>System.Array.ConvertAll(data.attacks,a=>a.id);
}
