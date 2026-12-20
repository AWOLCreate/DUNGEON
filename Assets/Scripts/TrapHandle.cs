using UnityEngine;

// The disarm point of a trap variant: the same held E as every other fixture (section 41: established interaction
// controls). What it does depends on the trap, the role of this point and, for some, the side it is worked from.
// The trap's skill attribute shortens the hold; it is never required.
public sealed class TrapHandle : Interactable
{
    public TrapVariant trap;
    public string role="";
    public override string Verb(PlayerAttack who)=>trap?trap.Verb(this,who):title;
    public override bool Usable(PlayerAttack who,out string why)
    {
        why="";
        if(!trap || !trap.Workable(this,who,out why))return false;
        holdSeconds=trap.HoldFor(this);
        return base.Usable(who,out why);
    }
    protected override void Act(PlayerAttack who){if(trap)trap.Work(this,who);}
    public override int State=>trap?(int)trap.State:0;
}
