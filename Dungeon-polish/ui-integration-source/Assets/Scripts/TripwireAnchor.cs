using UnityEngine;

// A tripwire's peg: the disarm point. The same held E as every other fixture. A deft hand works it faster.
public sealed class TripwireAnchor : Interactable
{
    public Tripwire wire;
    public bool tensioned;
    public override string Verb(PlayerAttack who)=>wire?wire.Verb(this,who):title;
    public override bool Usable(PlayerAttack who,out string why)
    {
        if(!wire || !wire.Workable){why="";return false;}
        // Dexterity assists (a quicker hand, and past Tripwire.EaseDexterity a tensioned cord can be eased off); never required.
        holdSeconds=1.2f/CharacterStats.AttackSpeed(Tripwire.Dexterity(who));
        return base.Usable(who,out why);
    }
    protected override void Act(PlayerAttack who){if(wire)wire.Worked(this,who);}
    public override int State=>wire?(int)wire.State:0;
}
