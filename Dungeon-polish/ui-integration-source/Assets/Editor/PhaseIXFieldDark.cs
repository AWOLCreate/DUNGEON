using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

// Phase IX M5: which rooms of a generated dungeon are dark, and what that does.
//   Unity -batchmode -executeMethod PhaseIXField.Gloom   (seed 7; Gloom2 seed 11, Gloom3 seed 23)
public static partial class PhaseIXField
{
    public static void Gloom()=>Begin("dark",7);
    public static void Gloom2()=>Begin("dark",11);
    public static void Gloom3()=>Begin("dark",23);
    static IEnumerator GloomRun()
    {
        while(!KistaWorld.Live)yield return null;
        foreach(var _ in Wait(1))yield return null;
        var world=KistaWorld.Live;
        SenseTuning.Live.hearing=false;
        foreach(var den in world.GetComponentsInChildren<HuntSpawner>())den.triggerDistance=.01f;
        var gloom=DungeonDarkness.Live;
        var first=gloom.Dark.OrderBy(i=>i).ToArray();int firstRooms=world.Rooms.Length;
        int nights=0,undone=0;
        void Heard(string text,string trace,LogType kind){if(text.Contains("rolled back"))undone++;}
        Application.logMessageReceived+=Heard;
        for(int night=0;night<3;night++){if(world.Grow())nights++;foreach(var _ in Wait(1.5f))yield return null;}
        Application.logMessageReceived-=Heard;
        foreach(var _ in Wait(1.5f))yield return null;
        var plan=world.plan;var rooms=world.Rooms;
        var dark=gloom.Dark.OrderBy(i=>i).ToArray();
        int eligible=Enumerable.Range(0,plan.rooms.Count).Count(i=>DungeonDarkness.Eligible(plan,i));
        Ok(nights>=2 && undone==0 && dark.Length>=1 && dark.Length<=eligible*.45f,
            $"seed {plan.seed}: {dark.Length} of {rooms.Length} rooms are dark ({string.Join(", ",dark.Select(i=>i+" "+plan.rooms[i].theme))}); the dungeon still grew on {nights} nights");
        Ok(first.SequenceEqual(dark.Where(i=>i<firstRooms)) && dark.All(i=>DungeonDarkness.IsDark(plan,i)),
            $"which rooms are dark is read from the seed: the {first.Length} dark on the first day are still dark after {nights} nights, and no lit room went dark");
        Ok(dark.All(i=>DungeonDarkness.Eligible(plan,i)),"never the entrance or a room opening off it, the boss hall, a vigil or an azure room");
        bool apart=!plan.ways.Any(w=>dark.Contains(w.a) && dark.Contains(w.b));
        Ok(apart,"no dark room opens straight onto another: there is always a lit room behind the party");
        // The royal fires are untouched.
        var embers=world.GetComponentsInChildren<Light>(true).Where(l=>l.name=="Embers").ToArray();
        var royal=world.Flames.Where(f=>f.hue==2).Select(f=>f.at).ToArray();
        int blue=embers.Count(l=>royal.Any(p=>(p-l.transform.position).sqrMagnitude<.01f)),blueLit=embers.Count(l=>l.gameObject.activeInHierarchy && royal.Any(p=>(p-l.transform.position).sqrMagnitude<.01f));
        int cold=embers.Count(l=>!l.gameObject.activeSelf);
        Ok(blue==blueLit && blue==world.AzureSources && cold==gloom.Braziers.Count && cold>=dark.Length,$"all {blue} azure braziers burn; the {cold} cold ones are all ordinary braziers in dark rooms, each one kindleable");

        // How dark, measured where a player would stand; lamps far from the player are switched off by the world, so the player is taken to each room.
        var player=Object.FindAnyObjectByType<PlayerAttack>();
        var body=player.GetComponent<CharacterController>();
        void Put(Vector3 at){body.enabled=false;player.transform.position=at+Vector3.up*.2f;body.enabled=true;Physics.SyncTransforms();}
        float Level(int i)
        {
            // The middle of the room and four points around it.
            var r=plan.rooms[i];float sum=0;
            Vector3[] at={Vector3.zero,new(r.width*.25f,0,0),new(-r.width*.25f,0,0),new(0,0,r.length*.25f),new(0,0,-r.length*.25f)};
            foreach(var a in at)sum+=LightProbe.At(rooms[i].TransformPoint(a)+Vector3.up*1.2f);
            return sum/at.Length;
        }
        var lit=Enumerable.Range(1,rooms.Length-1).Where(i=>!dark.Contains(i) && DungeonDarkness.Eligible(plan,i) && embers.Any(l=>l.gameObject.activeSelf && DungeonDirector.RoomOf(world,rooms,l.transform.position)==i)).Take(3).ToArray();
        float litLevel=0;
        foreach(int i in lit){Put(rooms[i].position);foreach(var _ in Wait(.4f))yield return null;LightProbe.Refresh();litLevel+=Level(i)/lit.Length;}
        int room=dark[0];
        Put(rooms[room].position);
        foreach(var _ in Wait(.4f))yield return null;
        LightProbe.Refresh();
        float gloomLevel=Level(room);
        CombatLabCheck.Capture(player.playerCamera,$"Hunt/Gloom_seed{plan.seed}_dark",rooms[room].position+Vector3.up*1.5f,60,8f);
        Ok(lit.Length>0 && gloomLevel<litLevel-.2f,$"by day, under Kista's open sky, a room with cold braziers is only dimmer: {gloomLevel:F2} against {litLevel:F2} in {lit.Length} lit rooms");
        // Night, as the day clock will bring it: no sun and almost no sky. Now the braziers are all the light there is.
        var suns=Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l=>l.type==LightType.Directional).ToArray();
        foreach(var sun in suns)sun.enabled=false;
        Color sky=RenderSettings.ambientSkyColor,mid=RenderSettings.ambientEquatorColor,ground=RenderSettings.ambientGroundColor;
        RenderSettings.ambientSkyColor=RenderSettings.ambientEquatorColor=RenderSettings.ambientGroundColor=new Color(.012f,.014f,.02f);
        float dayDark=gloomLevel,dayLit=litLevel;
        Put(rooms[lit[0]].position);foreach(var _ in Wait(.4f))yield return null;LightProbe.Refresh();litLevel=Level(lit[0]);
        Put(rooms[room].position);foreach(var _ in Wait(.4f))yield return null;LightProbe.Refresh();gloomLevel=Level(room);
        CombatLabCheck.Capture(player.playerCamera,$"Hunt/Gloom_seed{plan.seed}_night",rooms[room].position+Vector3.up*1.5f,60,8f);
        Ok(gloomLevel<.12f && litLevel>.45f,$"by night the same dark room reads {gloomLevel:F2} and a lit one {litLevel:F2}: there the party needs a light of its own");
        // A creature sees less far in it.
        var hound=Resources.Load<MonsterDefinition>("Hunt/Hound");
        Ok(hound.darkSight<1 && SenseTuning.Live.lightMatters,$"creatures' sight shortens with the light they look into (a Hound keeps {hound.darkSight:P0} of its range in full dark), so the dark hides the party as well as the dungeon");
        // A carried light is what the room now needs.
        var orb=ConjuredLight.Cast(player.transform,LightKind.MageLight);
        foreach(var _ in Wait(.5f))yield return null;
        LightProbe.Refresh();
        float carried=LightProbe.At(player.transform.position+Vector3.up*1.2f);
        Object.Destroy(orb.gameObject);
        yield return null;
        // Kindled, it is a lit room again and stays one.
        var mine=gloom.Braziers.Where(b=>b && b.id.StartsWith(plan.rooms[room].id+".")).ToArray();
        foreach(var b in mine)b.Kindle(true);
        foreach(var _ in Wait(.5f))yield return null;
        LightProbe.Refresh();
        float kindled=Level(room);
        CombatLabCheck.Capture(player.playerCamera,$"Hunt/Gloom_seed{plan.seed}_kindled",rooms[room].position+Vector3.up*1.5f,60,8f);
        Ok(carried>gloomLevel+.3f && mine.Length>0 && kindled>gloomLevel+.15f,$"Mage's Light lifts it to {carried:F2} around the caster; with its {mine.Length} braziers kindled the room reads {kindled:F2}");
        // Blackout, for events: a lit room goes dark for a while and recovers by itself.
        int target=lit[0];
        Put(rooms[target].position);
        foreach(var _ in Wait(.4f))yield return null;
        LightProbe.Refresh();
        float was=Level(target);
        int out_=gloom.Blackout(target,2.5f);
        foreach(var _ in Wait(.4f))yield return null;
        LightProbe.Refresh();
        float during=Level(target);
        foreach(var _ in Wait(3))yield return null;
        LightProbe.Refresh();
        float back=Level(target);
        Ok(out_>0 && during<was-.25f && back>was*.9f,$"a blackout puts out a lit room's {out_} braziers ({was:F2} to {during:F2}) and they catch again by themselves ({back:F2})");
        foreach(var sun in suns)sun.enabled=true;
        RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=mid;RenderSettings.ambientGroundColor=ground;
    }
}
