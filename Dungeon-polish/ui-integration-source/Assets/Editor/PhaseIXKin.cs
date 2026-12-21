using UnityEngine;
using System.Collections;

// Phase IX suites added after the first pass. One dispatcher for all of them: modes begin with "ix".
public static partial class PhaseIIITest
{
    public static void Kin()=>Begin("ixkin",CombatLabBuild.Scene);
    public static void Roam()=>Begin("ixroam",CombatLabBuild.Scene);
    public static void Fixtures()=>Begin("ixfix",CombatLabBuild.Scene);
    public static void Traps()=>Begin("ixtrap",CombatLabBuild.Scene);
    public static void Dark()=>Begin("ixdark",CombatLabBuild.Scene);
    public static void Status()=>Begin("ixstatus",CombatLabBuild.Scene);
    public static void Arms()=>Begin("ixarms",CombatLabBuild.Scene);
    public static void Gear()=>Begin("ixgear",CombatLabBuild.Scene);
    public static void Variants()=>Begin("ixvar",CombatLabBuild.Scene);
    public static void Variants2()=>Begin("ixvar2",CombatLabBuild.Scene);
    public static void Mimics()=>Begin("ixmimic",CombatLabBuild.Scene);
    public static void Mimics2()=>Begin("ixmimic2",CombatLabBuild.Scene);
    static IEnumerator IXRun(string mode)
    {
        IEnumerator run=mode switch
        {
            "ixkin"=>KinRun(),
            "ixroam"=>RoamRun(),
            "ixfix"=>FixRun(),
            "ixtrap"=>TrapRun(),
            "ixdark"=>DarkRun(),
            "ixstatus"=>StatusRun(),
            "ixarms"=>ArmsRun(),
            "ixgear"=>GearRun(),
            "ixvar"=>VariantsRun(),
            "ixvar2"=>Variants2Run(),
            "ixmimic"=>MimicsRun(),
            "ixmimic2"=>Mimics2Run(),
            "ixposture"=>PostureRun(),
            "ixbeasts"=>BeastsRun(),
            "ixbounds"=>BoundsRun(),
            "ixheights"=>HeightsRun(),
            "ixstart"=>StartArmsRun(),
            "ixguards"=>GuardsRun(),
            "ixmoves"=>MovesRun(),
            "ixreach"=>ReachRun(),
            "ixbalance"=>BalanceRun(),
            "ixgrips"=>GripsRun(),
            "ixdisc"=>DisciplinesRun(1),
            "ixdisc2"=>DisciplinesRun(2),
            _=>IXMore(mode)
        };
        while(run.MoveNext())yield return run.Current;
    }
    static IEnumerable Wait(float seconds){float until=Time.time+seconds;while(Time.time<until)yield return null;}
    static GameObject Wall(Vector3 at,Vector3 size)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name="Test wall";
        o.transform.position=at;o.transform.localScale=size;
        Physics.SyncTransforms();
        return o;
    }
    static float Flat(Vector3 a,Vector3 b)=>Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;

    // Factions: territory, predator and prey, self-defence, and adventurers first.
    static IEnumerator KinRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        foreach(var _ in Run(Rest()))yield return null;
        SenseTuning.Live.hearing=false;
        var kin=KinTuning.Live;
        Check(kin.Of(Tribe.Hound,Tribe.Scavenger)==Relation.Predator && kin.Of(Tribe.Scavenger,Tribe.Hound)==Relation.Prey &&
            kin.Of(Tribe.Brute,Tribe.Scavenger)==Relation.Territorial && kin.Of(Tribe.Brute,Tribe.Hound)==Relation.Territorial &&
            kin.Of(Tribe.Scavenger,Tribe.Brute)==Relation.Neutral && kin.Of(Tribe.Hound,Tribe.Hound)==Relation.Allied,
            "relations are data: Hounds prey on Scavengers, a Brute holds its ground against both, each kind is allied to itself");
        PlacePlayer(arena);
        var screen=Wall(arena+Vector3.forward*1.2f+Vector3.up*1.5f,new Vector3(40,3,.2f));

        // --- A Brute and a trespasser ---------------------------------------------------------------
        Random.InitState(11);
        var den=arena+Vector3.forward*14;
        var brute=Spawn("Brute",den,true);
        var scav=Spawn("Scavenger",den+new Vector3(2,0,-5),true);
        scav.transform.rotation=Quaternion.identity;
        yield return null;yield return null;
        scav.Life.ConfigureState(24,24,false);
        bool feud=false,back=false,shot=false;
        float until=Time.time+30;
        while(Time.time<until && !scav.Life.IsDead)
        {
            feud|=brute.Feud && brute.Target==scav.Life;
            back|=scav.Feud && scav.Target==brute.Life || scav.State==HuntState.Flee;
            if(brute.Committed && !shot){shot=true;CombatLabCheck.Capture(p.playerCamera,"Hunt/Kin_Brute",(brute.transform.position+scav.transform.position)*.5f+Vector3.up,120,3.2f);}
            yield return null;
        }
        Check(feud && brute.Feuds>=1 && brute.Warnings>=1,$"a Scavenger inside a Brute's ground is warned and then attacked (feuds {brute.Feuds} warnings {brute.Warnings} attempts {brute.attempts} scav hp {scav.Life.CurrentHealth} state {brute.State}/{scav.State} fled {scav.Flights})");
        Check(scav.Life.IsDead && brute.contacts>0,$"the Brute's ordinary strikes kill it ({brute.contacts} landed)");
        foreach(var _ in Wait(3.2f))yield return null;
        var corpse=scav.GetComponent<Carvable>();
        Check(scav && scav.gameObject.activeInHierarchy && scav.State==HuntState.Dead && corpse.Ready && !corpse.CanCarve && corpse.RemainingCarves==corpse.maxCarves && brute.Prey==1 && !brute.Target,
            // Master spec section 37 (was: "can be carved exactly as if a player had killed it"): a body no player hurt gives no harvest.
            "the corpse stays where it fell but gives no harvest: no player hurt it in that life (section 37); the Brute goes back to its own business");
        Check(hp.CurrentHealth==900 && brute.Target!=hp,"none of it involved the player behind the wall");
        Object.Destroy(scav.gameObject);
        yield return null;

        // --- An intruder that leaves is let go --------------------------------------------------------
        until=Time.time+14;
        while(Time.time<until && brute.State!=HuntState.Idle && brute.State!=HuntState.Patrol)yield return null;
        scav=Spawn("Scavenger",brute.transform.position+brute.transform.forward*6,true);
        yield return null;yield return null;
        scav.Life.ConfigureState(900,900,false);
        until=Time.time+10;
        while(Time.time<until && !brute.Feud)yield return null;
        bool again=brute.Feud;
        scav.transform.position=den+new Vector3(-15,0,0);
        Physics.SyncTransforms();
        foreach(var _ in Wait(1))yield return null;
        Check(again && !brute.Target && !brute.Feud && scav.Life.CurrentHealth==900,"once the trespasser is off its ground, unhurt and having hurt nothing, the Brute lets it go");

        // --- Adventurers come first -----------------------------------------------------------------------
        until=Time.time+14;
        while(Time.time<until && brute.State!=HuntState.Idle && brute.State!=HuntState.Patrol)yield return null;
        scav.transform.position=brute.transform.position+brute.transform.forward*6;
        Physics.SyncTransforms();
        until=Time.time+10;
        while(Time.time<until && !brute.Feud)yield return null;
        again=brute.Feud;
        PlacePlayer(brute.transform.position+brute.transform.forward*8+brute.transform.right*3);
        until=Time.time+2.5f;
        while(Time.time<until && brute.Target!=hp)yield return null;
        Check(again && brute.Target==hp && !brute.Feud,"a player who walks into view of a squabble becomes the quarry at once");
        Object.Destroy(brute.gameObject);Object.Destroy(scav.gameObject);
        PlacePlayer(arena);
        yield return null;

        // --- Hound and Scavenger: hunter and hunted --------------------------------------------------------
        Random.InitState(4);
        den=arena+Vector3.forward*15+Vector3.right*6;
        var hound=Spawn("Hound",den,true);
        scav=Spawn("Scavenger",den+Vector3.back*7,true);
        scav.transform.rotation=Quaternion.identity;
        yield return null;yield return null;
        scav.Life.ConfigureState(30,30,false);
        var from=scav.transform.position;
        bool hunted=false,ran=false;float fled=0;
        until=Time.time+26;
        while(Time.time<until && !scav.Life.IsDead)
        {
            hunted|=hound.Feud && hound.Target==scav.Life;
            if(scav.State==HuntState.Flee && !scav.Target){ran=true;fled=Mathf.Max(fled,Flat(scav.transform.position,from));}
            yield return null;
        }
        foreach(var _ in Wait(2.5f))yield return null;
        Check(hunted && hound.Feuds==1 && hound.Stalks==1,"a Hound that sees a Scavenger within range takes it for prey, stalking it first as it would a player");
        Check(ran && fled>1.5f,$"the Scavenger sees it coming and gives ground ({fled:F1} m)");
        Check(scav.Life.IsDead && hound.Prey==1,$"the Hound brings it down (attempts {hound.attempts} contacts {hound.contacts} hp {scav.Life.CurrentHealth} states {hound.State}/{scav.State} feuds {hound.Feuds} stalks {hound.Stalks})");
        var second=Spawn("Scavenger",hound.transform.position+hound.transform.forward*5,true);
        yield return null;
        foreach(var _ in Wait(3))yield return null;
        Check(hound.Feuds==1 && !hound.Target && second.Life.CurrentHealth==second.Life.maxHealth,"having fed, it leaves the next Scavenger alone");
        Object.Destroy(screen);
    }

    // Migration, lying in wait, and the pack.
    static IEnumerator RoamRun()
    {
        foreach(var _ in Run(Arm(false)))yield return null;
        hp.ConfigureState(900,900,false);
        foreach(var _ in Run(Rest()))yield return null;
        SenseTuning.Live.hearing=false;
        PlacePlayer(arena);
        var screen=Wall(arena+Vector3.forward*1.2f+Vector3.up*1.5f,new Vector3(40,3,.2f));
        var scav=Resources.Load<MonsterDefinition>("Hunt/Scavenger");
        Check(scav.ambush>0 && Resources.Load<MonsterDefinition>("Hunt/Hound").ambush==0 && Resources.Load<MonsterDefinition>("Hunt/Brute").ambush==0,"only the Scavenger lies in wait");

        // --- A new den ---------------------------------------------------------------------------------
        Random.InitState(2);
        var den=arena+Vector3.forward*10;
        mob=Spawn("Scavenger",den,true);
        yield return null;yield return null;
        var goal=den+new Vector3(-11,0,3);
        bool refused=mob.Resettle(arena+Vector3.up*40);
        bool ok=mob.Resettle(goal);
        bool second=mob.Resettle(den);
        bool walked=false;
        float until=Time.time+16;
        while(Time.time<until && mob.Migrating){walked|=mob.State==HuntState.Migrate;yield return null;}
        float arrived=Flat(mob.transform.position,goal);
        Check(!refused && ok && !second && walked && !mob.Migrating && arrived<1.3f && Flat(mob.Origin,goal)<.6f && mob.Moves==1,
            $"told to resettle 11 m away, a living creature walks there and makes it its den (stopped {arrived:F1} m from it); a place with no floor is refused, and it takes one road at a time");
        float strayed=0;
        until=Time.time+5;
        while(Time.time<until){strayed=Mathf.Max(strayed,Flat(mob.transform.position,goal));yield return null;}
        Check(strayed<scav.patrol+1.2f && Flat(mob.transform.position,den)>6,$"it now wanders round the new den, not the old one (strayed {strayed:F1} m)");
        mob.Life.TakeDamage(9999);
        yield return null;
        var lay=mob.transform.position;
        bool dead=mob.Resettle(den);
        foreach(var _ in Wait(1))yield return null;
        Check(mob.Life.IsDead && !dead && Flat(mob.transform.position,lay)<.05f && mob.Moves==1,"a dead creature is never moved");
        Object.Destroy(mob.gameObject);
        Object.Destroy(screen);
        yield return null;

        // --- Lying in wait ---------------------------------------------------------------------------------
        Random.InitState(6);
        var spot=arena+Vector3.forward*12;
        var cover=Wall(spot+new Vector3(3.5f,1.5f,-1.6f),new Vector3(4,3,.6f));
        PlacePlayer(arena,180);
        mob=Spawn("Scavenger",spot,true);
        yield return null;
        bool lurked=false,shot=false;
        until=Time.time+5;
        while(Time.time<until){lurked|=mob.State==HuntState.Ambush;yield return null;}
        var eye=mob.transform.position+Vector3.up*scav.height*.73f;
        bool hidden=Physics.Linecast(eye,p.transform.position+Vector3.up*1.2f,out var hit) && hit.collider.gameObject==cover;
        CombatLabCheck.Capture(p.playerCamera,"Hunt/Kin_Lurk",mob.transform.position+Vector3.up*.7f,150,2.6f);
        Check(lurked && mob.State==HuntState.Ambush && mob.Ambushes==1 && hidden && !mob.Seen && mob.Sprung==0 && hp.CurrentHealth==900,
            "seeing a player 12 m off with their back turned, the Scavenger slips behind the nearest wall and waits there, out of sight");
        // The player walks up along the open side of the wall.
        PlacePlayer(spot+new Vector3(0,0,-2.6f),0);
        until=Time.time+5;
        while(Time.time<until && mob.attempts==0)
        {
            if(mob.Sprung>0 && !shot){shot=true;CombatLabCheck.Capture(p.playerCamera,"Hunt/Kin_Spring",mob.transform.position+Vector3.up*.7f,150,2.6f);}
            yield return null;
        }
        Check(mob.Sprung==1 && mob.attempts>0 && mob.State!=HuntState.Ambush,"when the player comes within 5 m and into its view it springs and attacks");
        Object.Destroy(mob.gameObject);Object.Destroy(cover);
        yield return null;
        foreach(var _ in Run(Rest()))yield return null;

        // --- The pack ---------------------------------------------------------------------------------------
        Random.InitState(9);
        hp.ConfigureState(900,900,false);
        PlacePlayer(arena);
        var a=Spawn("Hound",arena+new Vector3(-2.5f,0,11),true);
        var b=Spawn("Hound",arena+new Vector3(2.5f,0,11),true);
        yield return null;
        bool both=false,opposite=false;
        until=Time.time+12;
        while(Time.time<until && !(a.Stalks>0 && b.Stalks>0 && a.State!=HuntState.Stalk && b.State!=HuntState.Stalk))
        {
            var mid=(a.transform.position+b.transform.position)*.5f;
            var d=Vector3.ProjectOnPlane(mid-p.transform.position,Vector3.up);
            if(d.sqrMagnitude>.01f)p.transform.rotation=Quaternion.LookRotation(d);
            if(a.State==HuntState.Stalk && b.State==HuntState.Stalk){both=true;opposite|=a.Side*b.Side<0;}
            yield return null;
        }
        Check(both && opposite,"two Hounds stalking the same player circle in opposite directions");
        // One is badly hurt while its pack mate is still there.
        until=Time.time+10;
        while(Time.time<until && (a.Committed || a.attempts==0 || Flat(a.transform.position,p.transform.position)>3.5f))yield return null;
        a.Life.TakeDamage(Mathf.RoundToInt(a.Life.maxHealth*.6f));
        float near=Flat(a.transform.position,p.transform.position),far=near;
        bool backed=false;
        until=Time.time+2.2f;
        while(Time.time<until)
        {
            backed|=a.State==HuntState.Stalk && a.Regroups==1;
            far=Mathf.Max(far,Flat(a.transform.position,p.transform.position));
            yield return null;
        }
        Check(backed && a.Regroups==1 && b.Regroups==0 && far>near+.5f,$"hurt past half with its pack mate near, a Hound breaks off once ({near:F1} m to {far:F1} m) instead of fighting on alone");
        foreach(var _ in Wait(6))yield return null;
        Check(a.Life.IsDead || a.Regroups==1 && a.State!=HuntState.Stalk,"it comes back in with the pack and does not break off a second time");
        Object.Destroy(a.gameObject);Object.Destroy(b.gameObject);
    }
    static IEnumerator IXMore(string mode){Check(false,"unknown suite "+mode);yield break;}
}
