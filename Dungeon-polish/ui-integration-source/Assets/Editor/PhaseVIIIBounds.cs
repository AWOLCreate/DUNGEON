using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Phase VIII item 60, environmental collision: nothing in a fight passes through the lab's solid wall, and each of the same
// things does land in the open, so a pass here is not a miss for some other reason. Solo play.
// Steps, rushes, headroom and wear against walls are measured in the Evasion, Rush, Context and Wear suites.
public static partial class PhaseIIITest
{
    public static void Bounds()=>Begin("ixbounds",CombatLabBuild.Scene);

    static IEnumerator BoundsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        SenseTuning.Live.hearing=false;
        StatusTuning.Live.enabled=false;
        var caster=p.GetComponent<AbilityCaster>();
        var bolt=AbilityLibrary.Get("arcane_bolt");
        // The lab wall stands at x 5, from z 1 to z 7, two metres high and a hand thick.
        var wall=GameObject.Find("Wall");
        var wb=wall.GetComponent<Collider>().bounds;
        Vector3 near=new Vector3(wb.min.x-.62f,.12f,wb.center.z),beyond=new Vector3(wb.max.x+.34f,.12f,wb.center.z);
        Vector3 open=new Vector3(-14,.12f,-14);
        float gap=beyond.x-near.x;
        var results=new Dictionary<string,(bool blocked,bool lands)>();

        for(int pass=0;pass<2;pass++)
        {
            bool walled=pass==0;
            Vector3 me=walled?near:open,it=me+Vector3.right*gap;
            PlacePlayer(me,90);
            yield return null;
            var foe=Var(Tribe.Scavenger,"",it,270);
            foe.Life.maxHealth=4000;foe.Life.ConfigureState(4000,4000,false);
            yield return null;yield return null;
            foe.enabled=false;
            foe.transform.SetPositionAndRotation(it,Quaternion.Euler(0,270,0));
            Physics.SyncTransforms();
            yield return null;

            // A light and a heavy cut.
            int had=foe.Life.CurrentHealth;
            foreach(var _ in Strike())yield return null;
            foreach(var _ in Wait(.3f))yield return null;
            foreach(var _ in Strike(true))yield return null;
            foreach(var _ in Wait(.3f))yield return null;
            Note("cut",walled,foe.Life.CurrentHealth<had);

            // A spell thrown from the hand.
            had=foe.Life.CurrentHealth;
            Vector3 hand=me+Vector3.up*1.2f+Vector3.right*.3f;
            SpellEffect.Projectile(caster,bolt,hand,it+Vector3.up*.9f-hand);
            foreach(var _ in Wait(1.2f,()=>foe.Life.CurrentHealth<had))yield return null;
            Note("bolt",walled,foe.Life.CurrentHealth<had);

            // A finishing strike on a broken, nearly dead creature.
            foe.enabled=true;
            foe.Life.ConfigureState(4000,60,false);
            foe.posture.Add(foe.posture.maximum-1,it+Vector3.up);
            foe.Life.ReceiveHit(new CombatImpact(p.transform,it+Vector3.up,"test","Blow",1,0,0));
            yield return null;
            bool ready=foe.posture.Broken && foe.Life.CurrentHealth<=foe.Life.maxHealth*CombatTuning.Live.executeHealth;
            // A finishing strike reaches less far than a cut: both stand as close to the wall as their bodies allow.
            Vector3 close=me+Vector3.right*.27f,closeIt=close+Vector3.right*.89f;
            foe.transform.SetPositionAndRotation(closeIt,Quaternion.Euler(0,270,0));
            Physics.SyncTransforms();
            PlacePlayer(close,90);
            yield return null;yield return null;
            bool offered=ready && c.Finishable()==foe;
            Note("finish",walled,offered);
            if(!ready)Check(false,"the creature could not be made ready for a finishing strike");

            // The creature's own blow at the player.
            while(foe.posture.Broken)yield return null;
            foe.posture.Clear();
            foe.Life.ConfigureState(4000,4000,false);
            foreach(var _ in Wait(.9f))yield return null;
            foe.transform.SetPositionAndRotation(it,Quaternion.Euler(0,270,0));
            PlacePlayer(me,90);
            Physics.SyncTransforms();
            yield return null;
            int mine=hp.CurrentHealth;
            float limit=Time.time+3;
            while(Time.time<limit && !foe.Ambush(hp,"Swing"))yield return null;
            while(foe.Committed)yield return null;
            Note("claw",walled,hp.CurrentHealth<mine);
            Object.Destroy(foe.gameObject);
            hp.ConfigureState(9000,9000,false);
            yield return null;
        }
        void Note(string what,bool walled,bool landed)
        {
            results.TryGetValue(what,out var r);
            results[what]=walled?(!landed,r.lands):(r.blocked,landed);
        }
        string Say(string what)=>results.TryGetValue(what,out var r)?$"{(r.blocked?"stopped":"NOT stopped")} by the wall, {(r.lands?"lands":"does NOT land")} in the open":"not tried";
        bool Good(string what)=>results.TryGetValue(what,out var r) && r.blocked && r.lands;
        Check(Good("cut"),$"a light and a heavy sword cut at a Scavenger {gap:F2} m away: {Say("cut")}");
        Check(Good("bolt"),$"an Arcane Bolt thrown at it: {Say("bolt")}");
        Check(Good("finish"),$"a finishing strike on it, broken and nearly dead: offered in the open, not through the wall ({Say("finish")})");
        Check(Good("claw"),$"the Scavenger's own Swing at the player: {Say("claw")}");
        StatusTuning.Live.enabled=true;
    }
}
