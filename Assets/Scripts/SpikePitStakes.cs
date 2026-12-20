using UnityEngine;

// The stakes at the bottom of an open spike pit: someone down there can break them off (held E), so the pit only
// costs a fall from then on. Not offered while the cover is in place, so it can never give a hidden pit away.
public sealed class SpikePitStakes : Interactable
{
    public SpikePit pit;
    public override string Verb(PlayerAttack who)=>"Break off the stakes";
    public override bool Usable(PlayerAttack who,out string why)
    {
        why="";
        if(!pit || pit.State!=TrapState.Exposed || !who || who.transform.position.y>pit.FloorY-1)return false;
        return base.Usable(who,out why);
    }
    protected override void Act(PlayerAttack who){if(pit)pit.StakesBroken(who);}
    public override int State=>pit?(int)pit.State:0;
}
