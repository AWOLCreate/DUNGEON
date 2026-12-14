using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using StarterAssets;

// Phase IX, perception: game noise, hearing through air, round corners and through doors, sight that depends on light
// and on what the body is doing, memory of a last known place, and investigation that ends without a fight.
public static partial class PhaseIIITest
{
    public static void Senses()=>Begin("senses",CombatLabBuild.Scene);
    static IEnumerator SensesRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        var rules=SenseTuning.Live;
        hp.ConfigureState(900,900,false);
        var scav=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        var hound=Resources.Load<MonsterDefinition>("Hunt/Hound");
        var brute=Resources.Load<MonsterDefinition>("Hunt/Brute");
        float L(NoiseKind k)=>rules.loudness[(int)k];
        Check(L(NoiseKind.Sneak)==5 && L(NoiseKind.Footstep)==15 && L(NoiseKind.Whisper)==20 && L(NoiseKind.Voice)==35 && L(NoiseKind.Sprint)==45 &&
            L(NoiseKind.Drop)==55 && L(NoiseKind.Shout)==70 && L(NoiseKind.Combat)==75 && L(NoiseKind.Magic)==90,"the noise table holds the specified starting values");
        Check(hound.hearing>scav.hearing && scav.hearing>brute.hearing && brute.hearing>0 && hound.darkSight>scav.darkSight && brute.reachOut<1,
            $"ears differ by creature: Hound {hound.hearing}, Scavenger {scav.hearing}, Brute {brute.hearing}; the Brute cares less beyond its ground");

        // --- Carry through air, round stone, through a door ---------------------------------
        var ear=arena+Vector3.up*1.2f;
        NoiseEvent At(float metres,NoiseKind k)=>new NoiseEvent{position=ear+Vector3.forward*metres,kind=k,intensity=L(k),time=Time.time};
        Check(Stimulus.Reach(At(2,NoiseKind.Footstep),ear,1)>0 && Stimulus.Reach(At(4,NoiseKind.Footstep),ear,1)==0 &&
            Stimulus.Reach(At(4,NoiseKind.Footstep),ear,hound.hearing)>0 && Stimulus.Reach(At(.8f,NoiseKind.Sneak),ear,1)>0 && Stimulus.Reach(At(1.5f,NoiseKind.Sneak),ear,1)==0 &&
            Stimulus.Reach(At(12,NoiseKind.Combat),ear,1)>0 && Stimulus.Reach(At(16,NoiseKind.Combat),ear,1)==0 && Stimulus.Reach(At(12,NoiseKind.Combat),ear,brute.hearing)==0,
            "walking carries about 3 m, creeping 1 m, a fight 15 m; a Hound hears steps a Scavenger cannot and a Brute misses a fight a Scavenger hears");
        float open=Stimulus.Reach(At(8,NoiseKind.Combat),ear,1,out float direct);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=ear+Vector3.forward*4;
        wall.transform.localScale=new Vector3(3,3,.3f);
        Physics.SyncTransforms();
        float round=Stimulus.Reach(At(8,NoiseKind.Combat),ear,1,out float bent);
        wall.AddComponent<SoundBarrier>();
        float shut=Stimulus.Reach(At(8,NoiseKind.Combat),ear,1,out float through);
        wall.GetComponent<SoundBarrier>().open=true;
        float ajar=Stimulus.Reach(At(8,NoiseKind.Combat),ear,1);
        bool mesh=UnityEngine.AI.NavMesh.SamplePosition(ear,out _,2,UnityEngine.AI.NavMesh.AllAreas);
        Debug.Log($"III carry: navmesh here {mesh}, direct {direct:F1}, bent {bent:F1}");
        Check(open>round && (mesh?round>0 && bent>=direct*rules.cornerLoss-.01f:Mathf.Abs(bent-direct*rules.stoneLoss)<.01f) && Mathf.Abs(through-direct-rules.doorLoss)<.01f && shut<open && Mathf.Approximately(ajar,open) &&
            Stimulus.Reach(At(8,NoiseKind.Voice),ear,1)==0,
            $"the same fight 8 m away: {open:F2} in the open, {round:F2} round stone, {shut:F2} through a shut door, {ajar:F2} through an open one; talk at 8 m is not heard at all");
        Object.DestroyImmediate(wall);

        // --- Feet make noise by what they are doing -----------------------------------------
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        var heardKinds=new List<NoiseKind>();
        void Log(NoiseEvent e){if(e.source==p.transform)heardKinds.Add(e.kind);}
        Stimulus.Raised+=Log;
        for(int i=0;i<30;i++)yield return null;
        bool silent=heardKinds.Count==0;
        pad.MoveInput(Vector2.up);
        for(int i=0;i<50;i++)yield return null;
        bool walked=heardKinds.Count>0 && heardKinds.All(k=>k==NoiseKind.Footstep);
        int steps=heardKinds.Count;
        heardKinds.Clear();
        PlacePlayer(arena);
        pad.SprintInput(true);
        for(int i=0;i<50;i++)yield return null;
        pad.SprintInput(false);
        bool ran=heardKinds.Contains(NoiseKind.Sprint);
        heardKinds.Clear();
        pad.MoveInput(Vector2.zero);
        PlacePlayer(arena);
        // Let the run die away first: crouching out of a sprint is a slide, and a slide is loud.
        for(int i=0;i<30;i++)yield return null;
        legs.CrouchInput(true);
        for(int i=0;i<15;i++)yield return null;
        heardKinds.Clear();
        pad.MoveInput(Vector2.up);
        for(int i=0;i<70;i++)yield return null;
        bool crept=heardKinds.Count>0 && heardKinds.All(k=>k==NoiseKind.Sneak);
        Debug.Log($"III creep: low {c.Low} speed {c.GroundSpeed:F2} kinds {string.Join(",",heardKinds)}");
        pad.MoveInput(Vector2.zero);
        legs.CrouchInput(false);
        for(int i=0;i<12;i++)yield return null;
        Check(silent && walked && ran && crept,$"standing still is silent ({silent}); walking makes footsteps ({steps} in 1.7 s), sprinting is louder ({ran}), creeping is the quietest ({crept})");
        Stimulus.Raised-=Log;

        // --- A sound is investigated, not attacked ---------------------------------------------
        foreach(var _ in Run(Rest()))yield return null;
        PlacePlayer(arena);
        // The player stands behind a screen: nothing here can be seen by anything beyond it.
        var screen=GameObject.CreatePrimitive(PrimitiveType.Cube);
        screen.transform.position=arena+Vector3.forward*1.2f+Vector3.up*1.5f;
        screen.transform.localScale=new Vector3(30,3,.2f);
        Physics.SyncTransforms();
        Random.InitState(31);
        mob=Spawn("Scavenger",arena+Vector3.forward*9,true);
        mob.transform.rotation=Quaternion.identity;
        yield return null;yield return null;
        var home=mob.transform.position;
        // A creeping step well out of earshot.
        Stimulus.Emit(home+new Vector3(6,0,0),null,NoiseKind.Sneak);
        yield return null;
        bool deaf=mob.Heard==0;
        // One footstep nearby: it turns its head and settles.
        var beside=home+new Vector3(2.2f,0,0);
        Stimulus.Emit(beside,null,NoiseKind.Footstep);
        yield return null;
        bool pricked=mob.Heard==1 && mob.State==HuntState.Listen && !mob.Target;
        float facing0=Vector3.Angle(mob.transform.forward,beside-mob.transform.position);
        float until=Time.time+2.5f;
        float facing=facing0;
        while(Time.time<until && mob.State==HuntState.Listen){facing=Mathf.Min(facing,Vector3.Angle(mob.transform.forward,Vector3.ProjectOnPlane(mob.HeardAt-mob.transform.position,Vector3.up)));yield return null;}
        Check(deaf && pricked && facing<facing0-20 && mob.State!=HuntState.Investigate && !mob.Target && mob.Searches==0,
            $"a faint step out of earshot is not heard; one nearby turns its head ({facing0:F0} to {facing:F0} degrees) and nothing more");
        // A fight somewhere close: it goes to look.
        while(mob.State!=HuntState.Idle && mob.State!=HuntState.Patrol)yield return null;
        var noisy=home+new Vector3(-5,0,1);
        Stimulus.Emit(noisy,null,NoiseKind.Combat);
        yield return null;
        bool listened=mob.State==HuntState.Listen;
        var placed=mob.HeardAt;
        float closest=99;bool walkedThere=false,searched=false,wentHome=false,everTarget=false;
        until=Time.time+26;
        bool shot=false;
        while(Time.time<until && !wentHome)
        {
            walkedThere|=mob.State==HuntState.Investigate;
            searched|=mob.State==HuntState.Search;
            everTarget|=mob.Target;
            closest=Mathf.Min(closest,Vector3.ProjectOnPlane(mob.transform.position-placed,Vector3.up).magnitude);
            if(searched && !shot){shot=true;CombatLabCheck.Capture(p.playerCamera,"Hunt/Senses_Search",mob.transform.position+Vector3.up*.8f,140,2.2f);}
            wentHome=searched && (mob.State==HuntState.Return || mob.State==HuntState.Idle || mob.State==HuntState.Patrol);
            yield return null;
        }
        Check(listened && walkedThere && searched && wentHome && !everTarget && closest<.8f && mob.Searches==1 && Vector3.Distance(placed,noisy)<2.6f,
            $"a fight nearby: it listens, walks to within {closest:F1} m of where it placed the sound, looks around, finds nobody and goes home without ever having a target");

        // --- Sight, and the memory of it ---------------------------------------------------------
        while(mob.State!=HuntState.Idle && mob.State!=HuntState.Patrol)yield return null;
        mob.transform.SetPositionAndRotation(arena+Vector3.forward*9,Quaternion.Euler(0,180,0));
        yield return null;
        float waited=Time.time+1;
        while(Time.time<waited)yield return null;
        bool blind=!mob.Target;
        screen.SetActive(false);
        Physics.SyncTransforms();
        waited=Time.time+1.2f;
        while(Time.time<waited && !mob.Target){mob.transform.rotation=Quaternion.Euler(0,180,0);yield return null;}
        bool saw=mob.Target==hp;
        float lit=LightProbe.At(p.transform.position+Vector3.up);
        float sightLit=mob.SightNow;
        var seenAt=p.transform.position;
        // The screen goes back and the player slips away sideways without a sound.
        yield return null;yield return null;
        screen.SetActive(true);
        Physics.SyncTransforms();
        rules.hearing=false;
        PlacePlayer(arena+new Vector3(9,0,-3));
        float near=99,nearPlayer=99;bool trailed=false;
        until=Time.time+scav.memory+12;
        while(Time.time<until && (mob.Target || mob.State==HuntState.Investigate))
        {
            trailed|=mob.State==HuntState.Investigate && !mob.Seen;
            near=Mathf.Min(near,Vector3.ProjectOnPlane(mob.LastKnown-seenAt,Vector3.up).magnitude);
            nearPlayer=Mathf.Min(nearPlayer,Vector3.ProjectOnPlane(mob.transform.position-p.transform.position,Vector3.up).magnitude);
            yield return null;
        }
        rules.hearing=true;
        Check(blind && saw && trailed && !mob.Target && near<1 && nearPlayer>4,
            $"hidden it sees nothing; uncovered it sees the player; covered again it works from where it last saw them (never within {nearPlayer:F1} m of where they really went) and gives up");
        Object.Destroy(mob.gameObject);
        screen.SetActive(false);
        yield return null;

        // --- Light ---------------------------------------------------------------------------------
        PlacePlayer(arena);
        var suns=Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude);
        var sky=RenderSettings.ambientLight;float skyGain=RenderSettings.ambientIntensity;
        foreach(var s in suns)s.enabled=false;
        RenderSettings.ambientLight=Color.black;
        for(int i=0;i<35;i++)yield return null;
        float dark=LightProbe.At(p.transform.position+Vector3.up);
        mob=Spawn("Scavenger",arena+Vector3.forward*11,true);
        yield return null;
        waited=Time.time+1.5f;
        while(Time.time<waited){mob.transform.rotation=Quaternion.Euler(0,180,0);yield return null;}
        bool unseen=!mob.Target;
        float sightDark=mob.SightNow;
        var torch=new GameObject("Test torch").AddComponent<Light>();
        torch.type=LightType.Point;torch.range=7;torch.intensity=1.6f;
        torch.transform.position=p.transform.position+new Vector3(.4f,1.6f,.3f);
        for(int i=0;i<35 && !mob.Target;i++){mob.transform.rotation=Quaternion.Euler(0,180,0);yield return null;}
        float carried=LightProbe.At(p.transform.position+Vector3.up);
        bool betrayed=mob.Target==hp;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Senses_Torch",(p.transform.position+mob.transform.position)*.5f+Vector3.up,90,7f);
        Check(lit>.8f && dark<.05f && unseen && betrayed && carried>.5f && sightDark<11 && sightLit>12,
            $"light {lit:F2} by day, {dark:F2} with the lights out, {carried:F2} beside a torch; at 11 m the Scavenger sees {sightDark:F1} m in the dark and misses the player, then finds the one holding a light");
        Object.Destroy(torch.gameObject);
        Object.Destroy(mob.gameObject);
        foreach(var s in suns)s.enabled=true;
        RenderSettings.ambientLight=sky;RenderSettings.ambientIntensity=skyGain;
        hp.ConfigureState(100,100,false);
    }
}
