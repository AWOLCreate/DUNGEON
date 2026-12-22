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
        Flourish(c,t,stage,body,feet);
    }
    // The execution's identity in sound and light, stage by stage (ExecutionStyles: section 7's weapons, 8's breaks).
    public static int Flourishes {get;private set;}
    static void Mark(){Flourishes++;}
    static readonly Color arcane=new(.35f,.55f,1f),divine=new(1f,.82f,.4f);
    static void Flourish(CombatController c,IExecutable t,ExecutionStage stage,Vector3 body,Vector3 feet)
    {
        var f=c.Form;
        var hand=c.transform.position+Vector3.up*1.25f+c.transform.forward*.45f;
        switch(f.flourish)
        {
            case ExecutionFlourish.ShieldBash when stage==ExecutionStage.Grab:
                Play("Block",body,Bus.Combat,.55f,30,.8f);Play("Heavy",body,Bus.Combat,.3f,40,.95f);Mark();break;
            case ExecutionFlourish.Knee when stage==ExecutionStage.Anticipate:
                Play("Thud",body,Bus.Combat,.42f,35,.9f);Play(Voice(t)+"Hurt",body,Bus.Voices,.3f,55,.85f);Mark();break;
            case ExecutionFlourish.Draw when stage==ExecutionStage.Engage:
                Play("Draw",hand,Bus.Combat,.42f,35,1.15f);Mark();break;                                  // the rapid draw
            case ExecutionFlourish.Draw when stage==ExecutionStage.Recover:
                Play("Draw",hand,Bus.Combat,.22f,60,.8f);break;                                           // and the blade put back
            case ExecutionFlourish.ForceDown when stage==ExecutionStage.Grab:
                Play("Crush",body,Bus.Combat,.3f,40,.75f);Mark();break;
            case ExecutionFlourish.Discharge or ExecutionFlourish.Divine when stage==ExecutionStage.Anticipate:
                // Power gathered at point-blank range before it is released into the body.
                Play("Gather",hand,Bus.Combat,.45f,35,f.flourish==ExecutionFlourish.Divine?1.15f:.9f);
                SpellVisual.Gather(c.transform,hand,f.flourish==ExecutionFlourish.Divine?divine:arcane,ExecutionSequence.ImpactTime(c.Pace)-c.Clock);
                Mark();break;
            case ExecutionFlourish.Counter when stage==ExecutionStage.Engage:
                Play("ClashSteel",body,Bus.Combat,.34f,30,1.05f);Mark();break;                             // straight back in off the clash
        }
        if(f.creature==ExecutionFlourish.Gap && stage==ExecutionStage.Grab)
        {
            // The weapon forced aside, the plate wrenched open.
            Play("ClashSteel",body,Bus.Combat,.3f,35,.85f);Play("Armor",body,Bus.Combat,.3f,40,.75f);Mark();
        }
        if(stage==ExecutionStage.Withdraw)
            switch(f.push)
            {
                case ExecutionPush.Kick:Play("Thud",body,Bus.Combat,.4f,45,.95f);Play("Scuff",feet,Bus.Footfalls,.3f,55,.8f);break;
                case ExecutionPush.Bash:Play("Block",body,Bus.Combat,.38f,45,.9f);break;
                case ExecutionPush.Crash:Play("Crash",body,Bus.Combat,.45f,30,.8f);Play("Dust",body,Bus.Combat,.3f,50,.9f);break;
            }
    }
    static void ImpactFlourish(CombatController c,IExecutable t,Vector3 point)
    {
        if(!c)return;
        var f=c.Form;
        var toward=-c.transform.forward;
        switch(f.flourish)
        {
            case ExecutionFlourish.Discharge:
                SpellVisual.Burst(point,arcane,.6f,.35f,toward);SpellVisual.Impact(point,toward,arcane,1.2f);Play("Release",point,Bus.Combat,.45f,25,.85f);Mark();break;
            case ExecutionFlourish.Divine:
                SpellVisual.Burst(point,divine,.75f,.4f,toward);SpellVisual.Impact(point,toward,divine,1.3f);Play("Release",point,Bus.Combat,.45f,25,1.1f);Mark();break;
            case ExecutionFlourish.ForceDown:
                Play("Crush",point,Bus.Combat,.45f,25,.7f);break;
            case ExecutionFlourish.Draw:
                Play("Slash",point,Bus.Combat,.4f,25,1.1f);break;
        }
        // Section 9: what the body is.
        var force=c.transform.forward*.8f+Vector3.up*.6f;
        switch(f.creature)
        {
            case ExecutionFlourish.Scatter:
                // A skeleton's bones fly apart from the blow: a whole scatter when it is finished, a few chips when it is not.
                bool done=t.Life && t.Life.IsDead;
                Play("Bone",point,Bus.Combat,.5f,25,done?.85f:1.05f);
                Bones(point,force,done?11:3);Mark();break;
            case ExecutionFlourish.Gap:
                Play("PlateBreak",point,Bus.Combat,.32f,30,.9f);break;
            case ExecutionFlourish.Boss:
                // The boss crashes down under it: a whole phase of its health goes with this blow.
                Play("Crash",point,Bus.Combat,.5f,20,.7f);
                HuntCue.Burst(t.Root.position+Vector3.up*.2f,new Color(.42f,.38f,.33f),26,Vector3.up*.5f);
                Mark();break;
        }
    }
    // Loose bones from a skeleton: small pieces of its own colour, thrown along the blow, gone after a few seconds. They
    // sit on the Ignore Raycast layer, so sight lines and blows pass through them.
    public static int BonesScattered {get;private set;}
    static readonly Color bone=new(.9f,.86f,.74f);
    static MaterialPropertyBlock tint;
    static void Bones(Vector3 at,Vector3 force,int n)
    {
        tint??=new MaterialPropertyBlock();
        tint.SetColor("_BaseColor",bone);tint.SetColor("_Color",bone);
        for(int i=0;i<n;i++)
        {
            var b=GameObject.CreatePrimitive(i%3==0?PrimitiveType.Cube:PrimitiveType.Capsule);
            b.name="Scattered Bone";
            b.layer=2;
            float len=Random.Range(.08f,.2f);
            b.transform.SetPositionAndRotation(at+Random.insideUnitSphere*.12f,Random.rotation);
            b.transform.localScale=i%3==0?new Vector3(.06f,.05f,.07f):new Vector3(.035f,len*.5f,.035f);
            if(b.TryGetComponent<Renderer>(out var r)){r.SetPropertyBlock(tint);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
            var rb=b.AddComponent<Rigidbody>();
            rb.mass=.15f;
            rb.AddForce(force*Random.Range(1.2f,2.6f)+Random.insideUnitSphere*1.1f,ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere*.4f,ForceMode.Impulse);
            Object.Destroy(b,Random.Range(3.5f,5f));
            BonesScattered++;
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
        ImpactFlourish(c,t,point);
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
        Tribe.Relicback=>new Color(.85f,.55f,.35f),
        Tribe.VigilSaint=>new Color(.86f,.85f,.8f),
        Tribe.Immured=>new Color(1,.45f,.12f),
        Tribe.Votive=>new Color(.6f,.95f,.9f),
        _=>new Color(0,0,0,0)
    };
}
