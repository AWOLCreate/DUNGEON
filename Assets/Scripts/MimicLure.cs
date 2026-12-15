using UnityEngine;

// The chest it pretends to be: the same prompt, the same reach, the same time to open as the real thing.
public sealed class MimicLure : Interactable
{
    public Mimic owner;
    public override string Verb(PlayerAttack who)=>"Open "+title;
    public override bool Usable(PlayerAttack who,out string why)
    {
        why="";
        if(!owner || !owner.Disguised)return false;
        return base.Usable(who,out why);
    }
    protected override void Act(PlayerAttack who)
    {
        if(owner)owner.Reveal("Opened",who?who.GetComponent<Health>():null,true);
    }
    // 0 waiting, 1 has shown itself, 2 dead.
    public override int State=>!owner || owner.Slain?2:owner.Reveals>0?1:0;
    public override void Restore(int saved)
    {
        // Killed on an earlier visit: nothing is left of it. Seen but not killed: it has gone back to waiting.
        if(saved==2 && owner)Destroy(owner.gameObject);
    }
}
