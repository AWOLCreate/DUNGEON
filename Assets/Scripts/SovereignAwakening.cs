using System.Collections.Generic;
using UnityEngine;

// The King's Awakening. Once, the first time he survives half his health: he fails onto one knee and drives the sword into
// the floor, the hall falls silent and its braziers draw in, a thin blue line crawls from the crack in his sapphire along
// the gilded ribs; then the stone shatters, the fires leap up, the pieces are drawn to the blade, the dead of his guard
// kneel behind him, and he tears the sword free and rises hunting. He cannot be harmed while it lasts, and a shell of light
// says so. Nothing in it hurts anyone, the player keeps the camera, and it is one health bar from first to last.
public sealed partial class KistaSovereign
{
    [Range(.1f,.9f)] public float awakeningThreshold=.5f;
    public int Stage {get;private set;}=1;
    public int Awakenings {get;private set;}
    public bool Awakening=>Phase=="Kneel" || Phase=="Awaken";
    public bool Unbound=>light && light.Unbound;
    SpellVisual shell;
    readonly List<RoyalShade> court=new();
    void Awaken()
    {
        RoyalHazard.ClearAll();
        awaiting=false;Stage=2;Awakenings++;
        Enter("Kneel");cue=0;openUntil=0;
        posture.Clear();flurry=0;
        Life.Invulnerable=true;
        shell=SpellVisual.Zone(transform.position+Vector3.up*.03f,new Color(.09f,.22f,.42f),2.1f);
        if(shell)shell.Follow(transform,Vector3.up*.03f);
        RoyalHazard.Share("shell","",transform.position,4.5f);
        AudioCuePlayer.Play("Toll",transform.position,Bus.Voices,.9f);
    }
    void Unshell()
    {
        if(shell)shell.End();shell=null;
        foreach(var s in court)if(s)s.Fade(.8f);
        court.Clear();
    }
    void Transition()
    {
        Life.Invulnerable=true;
        light.Tick(this);
        if(Phase=="Kneel")
        {
            float length=motion.Length("Kneel");
            motion.Play("Kneel",Age/length,1,.25f);
            float hush=Mathf.Clamp01((Age-.3f)/.7f);
            AudioCuePlayer.Quiet(hush);KistaWorld.RoyalSurge=-.62f*hush;
            if(Mark(1.02f))
            {
                var tip=motion.Point("Tip");tip.y=transform.position.y;
                AudioCuePlayer.Play("Break",tip,Bus.Attacks,.9f);
                Dust(tip,14,.8f);Dust(transform.position,10,.5f);
            }
            if(Age>=length){Enter("Awaken");cue=0;}
            return;
        }
        float full=motion.Length("Awaken");
        motion.Play("Awaken",Age/full,1,.05f);
        if(Age<1.05f)
        {
            AudioCuePlayer.Quiet(1);KistaWorld.RoyalSurge=-.62f-.2f*Age;
            light.Crawl(Mathf.Clamp01(Age/.95f));
            return;
        }
        if(Mark(1.06f))
        {
            light.Ignite(true);Volumes.GapsOpen=true;
            RoyalHazard.Share("surge","",transform.position,1);
            AudioCuePlayer.Play("Fracture",motion.Point("Core"),Bus.Attacks,.9f);
            AudioCuePlayer.Play("Arise",transform.position,Bus.Voices,.96f);
            for(int i=0;i<5;i++)HuntCue.Burst(motion.Point("Core"),new(.4f,.75f,1),8,Quaternion.Euler(-20,i*40-80,0)*transform.forward*2.4f);
            SpellVisual.Wave(transform.position+Vector3.up*.05f,new Color(.16f,.36f,.7f),11,1.2f);
        }
        AudioCuePlayer.Quiet(1-Mathf.Clamp01((Age-1.3f)/1.1f));
        KistaWorld.RoyalSurge=Mathf.Lerp(-.8f,1,Mathf.Clamp01((Age-1.05f)/.25f));
        if(Mark(1.3f))Court();
        if(Mark(2.2f))
        {
            var tip=motion.Point("Tip");
            AudioCuePlayer.Play("Scrape",tip,Bus.Attacks,.8f);
            HuntCue.Burst(new Vector3(tip.x,transform.position.y+.1f,tip.z),new(.4f,.75f,1),16,Vector3.up);
            Dust(new Vector3(tip.x,transform.position.y,tip.z),10,1);
        }
        if(Age>=full)
        {
            AudioCuePlayer.Quiet(0);KistaWorld.RoyalSurge=1;
            Life.Invulnerable=false;Unshell();
            Enter("Idle");aimed=false;next=Time.time+.35f;nextTarget=0;
        }
    }
    // His dead guard, kneeling behind him for a breath. Light only: they stand on nothing and can touch nothing.
    void Court()
    {
        for(int i=0;i<6;i++)
        {
            float side=(i%2==0?-1:1)*(1.7f+1.5f*(i/2));
            var at=transform.position-transform.forward*(2.1f+.7f*(i/2))+transform.right*side;
            if(!UnityEngine.AI.NavMesh.SamplePosition(at,out var g,1.2f,UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(g.position.y-transform.position.y)>1.2f)continue;
            var s=RoyalShade.Stand(true,g.position,transform.rotation,.4f,.34f);
            if(!s)continue;
            s.Hold("Kneel",1);court.Add(s);
        }
    }
    void Die()
    {
        KistaWorld.RoyalSurge=0;AudioCuePlayer.Quiet(0);
        RoyalHazard.Share("surge","",transform.position,0);
        RoyalHazard.ClearAll();Unshell();
        Life.Invulnerable=false;awaiting=false;openUntil=0;
        // He falls from wherever the last blow found him: from his knee if he was already down.
        fallen=Phase=="Break"?.05f:.35f;
        Enter("Death");cue=0;world.plan.defeated=true;world.plan.awake=false;hull.enabled=false;Volumes.enabled=false;
        AudioCuePlayer.Play("Funeral",transform.position,Bus.Voices,.94f);
    }
    float fallen;
}
