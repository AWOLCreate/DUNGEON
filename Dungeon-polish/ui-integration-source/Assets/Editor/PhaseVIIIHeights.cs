using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 59, vertical attack adaptation: ordinary aimed strikes against a low creature, a creature above and below,
// on a slope, on stairs, and against one that has been broken. Solo play, real controller and hurt volumes, no crouching.
// Rising, low, sliding and airborne strikes are measured in the Context suites.
public static partial class PhaseIIITest
{
    public static void Heights()=>Begin("ixheights",CombatLabBuild.Scene);

    static float GroundAt(float x,float z)
    {
        float top=0;
        foreach(var hit in Physics.RaycastAll(new Vector3(x,6,z),Vector3.down,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(hit.collider.name.StartsWith("Height") || hit.collider.name=="Court")top=Mathf.Max(top,hit.point.y);
        return top;
    }
    static GameObject Slab(string name,Vector3 centre,Vector3 size,float tilt=0)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=name;g.transform.SetPositionAndRotation(centre,Quaternion.Euler(tilt,0,0));g.transform.localScale=size;
        return g;
    }
    static IEnumerator HeightsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=false;
        var look=p.playerCamera.transform.parent;
        var motor=p.GetComponent<StarterAssets.FirstPersonController>();
        motor.enabled=false;
        // Open floor in the south-west of the court.
        float x0=-15;
        var block=Slab("Height block",new Vector3(x0,.35f,-10),new Vector3(3,.7f,3));
        var ramp=Slab("Height ramp",new Vector3(x0+6,.55f,-10),new Vector3(3,.2f,7),-17);
        var steps=new List<GameObject>();
        for(int i=0;i<5;i++)steps.Add(Slab("Height step "+i,new Vector3(x0+12,.1f+i*.2f,-12+i*.45f+1),new Vector3(3,.2f,.45f+ (4-i)*.0f)));
        // Each step is a full block down to the floor so nothing stands on air.
        for(int i=0;i<5;i++){steps[i].transform.position=new Vector3(x0+12,(i+1)*.1f,-12+i*.45f);steps[i].transform.localScale=new Vector3(3,(i+1)*.2f,.45f);}
        Physics.SyncTransforms();
        yield return null;

        var lines=new List<string>();bool all=true;
        IEnumerable Try(string what,Tribe tribe,Vector3 me,Vector3 it,float pitch,bool blade,bool broken=false)
        {
            if(c.Weapon!=null!=blade)
            {
                foreach(var _ in Run(Arm(blade)))yield return null;
                motor.enabled=false;
            }
            me.y=GroundAt(me.x,me.z)+.12f;it.y=GroundAt(it.x,it.z);
            var face=Vector3.ProjectOnPlane(it-me,Vector3.up);
            var foe=Var(tribe,"",it,Quaternion.LookRotation(-face).eulerAngles.y);
            foe.Life.maxHealth=4000;foe.Life.ConfigureState(4000,4000,false);
            yield return null;yield return null;
            if(broken)
            {
                foe.posture.Add(foe.posture.maximum-1,it+Vector3.up);
                foe.Life.ReceiveHit(new CombatImpact(p.transform,it+Vector3.up*.6f,"test","Blow",1,0,0));
                foreach(var _ in Wait(.7f))yield return null;
            }
            else foe.enabled=false;
            foe.transform.position=it;
            PlacePlayer(me,Quaternion.LookRotation(face).eulerAngles.y);
            Physics.SyncTransforms();
            int had=foe.Life.CurrentHealth;bool down=broken && foe.posture.Broken;string clipName="",why="nothing touched";
            for(int tries=0;tries<3 && foe.Life.CurrentHealth==had;tries++)
            {
                look.localRotation=Quaternion.Euler(pitch,0,0);
                yield return null;
                if(!c.Request(false)){foreach(var _ in Wait(.3f))yield return null;continue;}
                yield return null;
                var thrown=c.Attack;int seq=c.Sequence;clipName=thrown?.clip+"/"+c.AimClip;
                while(c.Attack==thrown && c.Sequence==seq && thrown!=null){look.localRotation=Quaternion.Euler(pitch,0,0);if(c.Contact.Reason!="No overlap")why=c.Contact.Reason;yield return null;}
                foreach(var _ in Wait(.35f))yield return null;
            }
            int dealt=had-foe.Life.CurrentHealth;
            bool ok=dealt>0 && (!broken || down);
            all&=ok;
            lines.Add($"{what} ({(blade?"sword":"fist")}, {(pitch>0?"aimed "+pitch+" down":pitch<0?"aimed "+(-pitch)+" up":"level")}, target {it.y-(me.y-.12f):+0.00;-0.00} m): {(ok?dealt+" damage":"MISSED")}, {Vector3.ProjectOnPlane(foe.transform.position-p.transform.position,Vector3.up).magnitude:F2} m apart");
            Object.Destroy(foe.gameObject);
            look.localRotation=Quaternion.identity;
            yield return null;
        }
        Vector3 flat=new Vector3(x0,0,-16);
        // A Hollow Hound on level ground, standing strikes only.
        foreach(var _ in Try("Hound on level ground",Tribe.Hound,flat,flat+Vector3.forward*1.65f,30,true))yield return null;
        foreach(var _ in Try("Hound on level ground",Tribe.Hound,flat,flat+Vector3.forward*1.26f,34,false))yield return null;
        bool crouched=p.GetComponent<CharacterController>().height<1.5f;
        Check(all && !crouched,"a Hound is hit by ordinary standing strikes aimed down at it, no crouch: "+string.Join("; ",lines));
        lines.Clear();all=true;
        // Above and below.
        foreach(var _ in Try("Scavenger on a ledge above",Tribe.Scavenger,new Vector3(x0,0,-11.9f),new Vector3(x0,0,-11.15f)+Vector3.forward*.3f,-22,true))yield return null;
        foreach(var _ in Try("Scavenger below a ledge",Tribe.Scavenger,new Vector3(x0,0,-11.15f),new Vector3(x0,0,-12.2f),38,true))yield return null;
        Check(all,"across a 0.7 m ledge: "+string.Join("; ",lines));
        lines.Clear();all=true;
        // On a slope, both ways.
        foreach(var _ in Try("Scavenger up a 17 degree slope",Tribe.Scavenger,new Vector3(x0+6,0,-11),new Vector3(x0+6,0,-9.95f),-14,true))yield return null;
        foreach(var _ in Try("Scavenger down the slope",Tribe.Scavenger,new Vector3(x0+6,0,-9.2f),new Vector3(x0+6,0,-10.25f),22,true))yield return null;
        foreach(var _ in Try("Hound down the slope",Tribe.Hound,new Vector3(x0+6,0,-9.2f),new Vector3(x0+6,0,-10.15f),38,true))yield return null;
        Check(all,"on a slope: "+string.Join("; ",lines));
        lines.Clear();all=true;
        // On stairs: steps 0.2 m high and 0.45 m deep.
        foreach(var _ in Try("Scavenger two steps up",Tribe.Scavenger,new Vector3(x0+12,0,-12),new Vector3(x0+12,0,-11.1f)+Vector3.forward*.1f,-20,true))yield return null;
        foreach(var _ in Try("Scavenger two steps down",Tribe.Scavenger,new Vector3(x0+12,0,-10.2f),new Vector3(x0+12,0,-11.1f)-Vector3.forward*.1f,30,true))yield return null;
        Check(all,"on stairs: "+string.Join("; ",lines));
        lines.Clear();all=true;
        // A broken creature, sagging in its stagger.
        foreach(var _ in Try("Hound broken",Tribe.Hound,flat,flat+Vector3.forward*1.6f,32,true,true))yield return null;
        foreach(var _ in Try("Scavenger broken",Tribe.Scavenger,flat,flat+Vector3.forward*1.1f,12,true,true))yield return null;
        Check(all,"against a posture-broken creature: "+string.Join("; ",lines));
        StatusTuning.Live.enabled=true;
    }
}
