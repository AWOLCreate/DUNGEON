using UnityEngine;

// What a finishing strike sounds and looks like, stage by stage (the person's brief, 2026-12-21, sections 6 and 3):
// layered, synchronized cues from the existing banks (footwork, cloth and armour, the weapon moving, the material
// transient, a deep short thud, the body's breath, the withdrawal's friction, the collapse), blood and material flecks
// from the contact point, and the surroundings sinking for a breath at the impact. Presentation only.
public static class ExecutionPresence
{
    // For trials: cues played by this layer, and the last stage entered.
    public static int Layers {get;private set;}
    public static ExecutionStage Last {get;private set;}
    public static int Impacts {get;private set;}
    static void Play(string key,Vector3 at,Bus bus,float gain,int priority=40,float pitch=1){if(ExecutionSequence.Cue(key,at,bus,gain,priority,pitch))Layers++;}
    public static bool Armoured(IExecutable t)=>t is MonsterBrain m && (m.data.Body is Tribe.Sentinel or Tribe.Colossus or Tribe.Knight || m.data.tribe is Tribe.Knight);
    static string Voice(IExecutable t)=>t is MonsterBrain m?m.data.Voice:null;
    public static void Enter(CombatController c,IExecutable t,ExecutionStage stage)
    {
        Last=stage;
        if(c==null || t==null || !t.Root)return;
        var feet=c.transform.position+Vector3.up*.1f;
        var body=t.Core;
        switch(stage)
        {
            case ExecutionStage.Engage:
                // A heavy forward step and the ground's friction under it.
                Play("Land",feet,Bus.Footfalls,.32f,50,.82f);
                Play("Scuff",feet,Bus.Footfalls,.4f,50,.9f);
                break;
            case ExecutionStage.Grab:
                // Fabric pulled tight, armour shifting, and the body's breath caught as it is taken hold of.
                Play("Cloth",body,Bus.Movement,.42f,52,.9f);
                if(Armoured(t))Play("Armor",body,Bus.Combat,.24f,52,.85f);
                Play(Voice(t)+"Hurt",body,Bus.Voices,.26f,60,.92f);
                break;
            case ExecutionStage.Anticipate:
                Play("Cloth",c.transform.position+Vector3.up*1.2f,Bus.Movement,.22f,60,.78f);
                break;
            case ExecutionStage.Follow:
                // The weapon meets resistance in the body.
                Play("Scrape",body,Bus.Combat,.3f,50,.7f);
                break;
            case ExecutionStage.Withdraw:
                // Pulled free with friction, and the free hand's shove.
                Play("Scrape",body,Bus.Combat,.34f,50,1.15f);
                if(c.Weapon)Play("Draw",body,Bus.Combat,.22f,60,.85f);
                Play("Palm",body,Bus.Combat,.3f,55,.8f);
                Play("Scuff",feet,Bus.Footfalls,.22f,60,1.05f);
                break;
            case ExecutionStage.Recover:
                Play("Cloth",c.transform.position+Vector3.up*1.2f,Bus.Movement,.18f,70,1.05f);
                break;
        }
    }
    public static void Impact(CombatController c,IExecutable t,Vector3 point,bool killed)
    {
        Impacts++;
        var rules=ExecutionRules.Live;
        // Material transient (the wound cue is played by the strike), then a deep, short, low thud for the weight.
        Play("Thud",point,Bus.Combat,.62f,18,.62f);
        Play("Heavy",point,Bus.Combat,.38f,24,.7f);
        if(Armoured(t))Play("Steel",point,Bus.Combat,.3f,30,.8f);
        if(!killed)Play(Voice(t)+"Stun",point,Bus.Voices,.4f,40,.95f);
        ExecutionSequence.Duck(rules.impactDuck);
        // Blood from the contact point along the force, and the body's own material.
        var force=(c?c.transform.forward:Vector3.forward)*.7f+Vector3.up*.25f;
        HuntCue.Burst(point,new Color(.42f,.02f,.03f),22,force);
        HuntCue.Burst(point,new Color(.25f,.01f,.02f),10,force*.5f+Vector3.down*.2f);
        if(t is MonsterBrain m)
        {
            var flecks=Material(m.data.Body);
            if(flecks.a>0)HuntCue.Burst(point,flecks,12,force);
            if(Armoured(t))HuntCue.ParrySparks(point);
        }
        ExecutionBody.Impacted(t,c,killed);
    }
    // The colour of what a body is made of, where it is not flesh (alpha 0: flesh only).
    public static Color Material(Tribe body)=>body switch
    {
        Tribe.Brute or Tribe.Colossus=>new Color(.55f,.52f,.48f),
        Tribe.Crystalback=>new Color(.6f,.85f,1f),
        Tribe.Skeleton or Tribe.Deepcrawler=>new Color(.9f,.86f,.74f),
        Tribe.Sentinel or Tribe.Knight=>new Color(.7f,.72f,.76f),
        Tribe.Mimic=>new Color(.45f,.3f,.16f),
        _=>new Color(0,0,0,0)
    };
}
