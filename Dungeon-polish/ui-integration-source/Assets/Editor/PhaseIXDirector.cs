using UnityEngine;
using System.Collections;
using System.Linq;

// Phase IX, the threat director: what the number is made of, how it moves, and that a fight is followed by relief.
public static partial class PhaseIIITest
{
    public static void Director()=>Begin("director",CombatLabBuild.Scene);
    static IEnumerator DirectorRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        var r=DirectorTuning.Live;
        var d=DungeonDirector.Live;
        Check(d && DungeonDirector.Activity>0,"a director exists without being placed in a scene");
        float Score(float depth,int day,float minutes,float noise,float spread=0)=>DungeonDirector.Score(new DirectorInputs{depth=depth,day=day,minutes=minutes,noise=noise,spread=spread});
        Check(Score(0,1,0,0)==0 && Mathf.Approximately(Score(1,1,0,0),r.depth) && Mathf.Approximately(Score(0,3,0,0),2*r.perDay) && Score(0,40,0,0)==r.dayCap &&
            Score(0,1,600,0)==r.timeCap && Score(0,1,0,1000)==r.noiseCap && Score(0,1,0,0,30)==r.apart && Score(0,1,0,0,5)==0 &&
            Score(1,40,600,1000,30)==100 && Score(.5f,2,5,20)>Score(.5f,1,5,20) && Score(.5f,2,5,20)>Score(.2f,2,5,20),
            "threat is depth + day + time + recent noise + separation, each capped, the sum clamped to 100");
        var input=new DirectorInputs{depth=0,day=1};
        d.Source=()=>input;
        d.Restart();
        IEnumerable Hold(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
        foreach(var _ in Hold(1))yield return null;
        bool calm=d.Mood==Mood.Calm && d.Threat==0 && Mathf.Approximately(DungeonDirector.Activity,r.quiet);
        input=new DirectorInputs{depth=.9f,day=2,minutes=4,noise=40};
        float want=DungeonDirector.Score(input);
        foreach(var _ in Hold(.6f))yield return null;
        float early=d.Threat;
        foreach(var _ in Hold(want/r.rise+.6f))yield return null;
        bool risen=Mathf.Abs(d.Threat-want)<.5f && early>0 && early<want && d.Mood==(want>=r.hunting?Mood.Hunting:want>=r.active?Mood.Active:Mood.Uneasy);
        float busy=DungeonDirector.Activity;
        Check(calm && risen && busy>1,$"a quiet first day at the gate is calm ({r.quiet} activity); deep on day two after four noisy minutes the threat settles at {want:F0} ({d.Mood}, activity {busy:F2}) over time, not at once");
        // Noise dies away and the threat follows, slowly.
        input.noise=0;
        float lower=DungeonDirector.Score(input);
        foreach(var _ in Hold(1))yield return null;
        float falling=d.Threat;
        Check(falling<want && falling>lower && r.fall<r.rise,$"when the noise stops the threat eases from {want:F0} toward {lower:F0} more slowly than it rose ({falling:F0} after a second)");
        // A glance is not a fight.
        input.fighting=1;
        foreach(var _ in Hold(1))yield return null;
        bool intense=d.Mood==Mood.Intense;
        input.fighting=0;
        foreach(var _ in Hold(.6f))yield return null;
        bool noBreak=d.ReliefLeft==0 && d.Fights==0 && d.Mood!=Mood.Relief;
        // A real one is followed by a breather.
        input.fighting=2;
        foreach(var _ in Hold(r.minimumFight+.6f))yield return null;
        input.fighting=0;
        foreach(var _ in Hold(.6f))yield return null;
        bool relief=d.Mood==Mood.Relief && d.Fights==1 && d.ReliefLeft>r.reliefSeconds-2 && Mathf.Approximately(DungeonDirector.Activity,r.resting) && Mathf.Approximately(d.Target,lower*r.reliefShare);
        Check(intense && noBreak && relief,$"a one-second sighting earns nothing; a fight of {r.minimumFight}s is followed by {r.reliefSeconds}s of relief with activity {r.resting} and the threat held to {r.reliefShare:P0}");
        // Relief ends by itself, and a new fight interrupts it.
        float kept=r.reliefSeconds;
        r.reliefSeconds=2;
        input.fighting=1;
        foreach(var _ in Hold(r.minimumFight+.6f))yield return null;
        bool again=d.Mood==Mood.Intense;
        input.fighting=0;
        foreach(var _ in Hold(3))yield return null;
        Check(again && d.Mood!=Mood.Relief && d.Mood!=Mood.Intense && DungeonDirector.Activity>r.resting,"relief is interrupted by a new fight and ends by itself afterwards; the threat does not climb for ever nor stay down for ever");
        r.reliefSeconds=kept;
        // What it is allowed to touch.
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        var screen=GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.transform.position=arena+Vector3.forward*1.2f+Vector3.up*1.5f;
        screen.transform.localScale=new Vector3(30,3,.2f);
        Physics.SyncTransforms();
        var def=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        int[] patrols=new int[2];
        float[] speed=new float[2];
        int[] hpSeen=new int[2];
        for(int pass=0;pass<2;pass++)
        {
            input=pass==0?new DirectorInputs{depth=0,day=1}:new DirectorInputs{depth=1,day=5,minutes=20,noise=100};
            d.Restart();
            foreach(var _ in Hold(pass==0?.5f:8))yield return null;
            Random.InitState(77);
            mob=Spawn("Scavenger",arena+Vector3.forward*9,true);
            yield return null;
            var last=HuntState.Idle;
            float until=Time.time+14;
            while(Time.time<until)
            {
                if(mob.State==HuntState.Patrol && last!=HuntState.Patrol)patrols[pass]++;
                last=mob.State;
                speed[pass]=Mathf.Max(speed[pass],mob.Velocity.magnitude);
                yield return null;
            }
            hpSeen[pass]=mob.Life.maxHealth;
            Object.Destroy(mob.gameObject);
            yield return null;
        }
        Check(patrols[1]>patrols[0] && hpSeen[0]==hpSeen[1] && speed[1]<=def.speed*.37f+.4f && speed[0]<=def.speed*.37f+.4f,
            $"at full threat an undisturbed Scavenger sets off to wander {patrols[1]} times in 14 s against {patrols[0]} when calm; its health ({hpSeen[1]}) and walking pace are untouched");
        Object.Destroy(screen);
        d.Source=null;
        d.Restart();
    }
}
