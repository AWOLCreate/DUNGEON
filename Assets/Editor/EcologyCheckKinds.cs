using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// EcologyCheck, the creatures of sections 34 and 42 (DungeonScene):
//   -executeMethod EcologyCheck.Kinds   Crypt Skeleton, Vault Spider, Grave Knight and Gloom Bat: each loads, senses as its
//                                       row says, fights, and gives its harvest only under the corpse rule; the Knight's
//                                       round; the Bat over a pressure slab; walking round a standing peer (QC220)
public static partial class EcologyCheck
{
    public static void Kinds()=>Begin("kinds",Dungeon);
    // The widest level room: a floor to try creatures on. Everything else in the dungeon is put away first.
    static int Arena(KistaWorld world,out Vector3 mid,out Vector3 f,out Vector3 r,out float reach)
    {
        var plan=world.plan;int best=-1;float most=0;
        for(int i=1;i<plan.rooms.Count;i++)
        {
            var room=plan.rooms[i];
            if(room.azure || !Level(RoomGraph.Position(i)))continue;
            float least=Mathf.Min(room.width,room.length);
            if(least>most){most=least;best=i;}
        }
        mid=best<0?Vector3.zero:RoomGraph.Position(best);
        f=best<0?Vector3.forward:world.Rooms[best].forward;r=best<0?Vector3.right:world.Rooms[best].right;
        reach=Mathf.Min(10,most*.5f-2.5f);
        return best;
    }
    static void Empty()
    {
        foreach(var den in Object.FindObjectsByType<HuntSpawner>(FindObjectsSortMode.None))den.enabled=false;
        foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None)){m.gameObject.SetActive(false);Object.Destroy(m.gameObject);}
    }
    // A clear standing place near `want` (creatures are set on real floor, never inside anything).
    static MonsterBrain Stand(string kind,Vector3 want,Vector3 facing)
    {
        var def=Resources.Load<MonsterDefinition>("Hunt/"+kind);
        if(!HuntSpawner.Space(want,def.radius,def.height,out var spot))spot=want;
        return Object.Instantiate(def.prefab,spot,Quaternion.LookRotation(Vector3.ProjectOnPlane(facing,Vector3.up))).GetComponent<MonsterBrain>();
    }
    static float Yaw(Vector3 dir)=>Quaternion.LookRotation(Vector3.ProjectOnPlane(dir,Vector3.up)).eulerAngles.y;

    static IEnumerator<object> KindsRun()
    {
        foreach(var _ in FindPlayer(true))yield return null;
        Time.captureFramerate=30;hp.Invulnerable=true;
        for(int i=0;i<900 && !RoomGraph.Ready;i++)yield return null;
        for(int i=0;i<600 && TrapPaths.Busy;i++)yield return null;
        var world=KistaWorld.Live;var plan=world.plan;
        var tuning=Object.Instantiate(EcologyTuning.Live);EcologyTuning.Swap(tuning);
        Empty();
        // The floor is cleared of what is tested elsewhere: traps and den sites would only get in the way of these trials.
        foreach(var t in Object.FindObjectsByType<TrapVariant>(FindObjectsSortMode.None))Object.Destroy(t.gameObject);
        foreach(var t in Object.FindObjectsByType<DungeonTrap>(FindObjectsSortMode.None))Object.Destroy(t.gameObject);
        int room=Arena(world,out var mid,out var f,out var r,out float reach);
        foreach(var s in DenSite.All.ToList())if(s && s.room==room)Object.Destroy(s.gameObject);
        PopulationLedger.Force=SimTier.Full;
        yield return null;yield return null;
        Ok(room>0 && reach>=7.5f,$"a floor to try them on: {plan.rooms[room].id} ({plan.rooms[room].theme}, {plan.rooms[room].width:0} x {plan.rooms[room].length:0} m), {reach:0.0} m clear each way from the middle");
        if(room<=0)yield break;
        var away=RoomGraph.Position(0);
        var kinds=new[]{"Skeleton","Spider","Knight","Bat"};
        var defs=kinds.ToDictionary(k=>k,k=>Resources.Load<MonsterDefinition>("Hunt/"+k));
        Data("KINDS "+string.Join(" | ",kinds.Select(k=>$"{defs[k].title} ({defs[k].tribe}): {defs[k].hp} hp, speed {defs[k].speed}, sight {defs[k].sight} m, hearing {defs[k].hearing}, tremor {defs[k].groundSense}, territory {defs[k].territory} m, attacks {string.Join("/",defs[k].attacks.Select(a=>a.id+" "+a.damage))}, spoils {string.Join("/",defs[k].harvest.Select(h=>h.item?h.item.displayName:"?"))}, row '{tuning.Of(defs[k].tribe).archetype}'")));

        // ===================================================================== Section 34.6: the Skeleton sees and hears
        Put(mid+f*reach*.5f,Yaw(-f));
        var sk=Stand("Skeleton",mid-f*reach*.5f,f);
        yield return null;yield return null;
        for(float until=Time.time+8;Time.time<until && sk.Target!=hp;)yield return null;
        float seenAt=Flat(sk.transform.position,p.transform.position);
        Ok(sk.Target==hp && sk.Seen,$"Skeleton: it sees a player standing in front of it ({reach:0.0} m off when set down; quarry {(sk.Target?sk.Target.name:"none")}, {seenAt:0.0} m apart when it had him)");
        Object.Destroy(sk.gameObject);yield return null;
        Put(mid+f*reach*.9f,Yaw(-f));
        sk=Stand("Skeleton",mid,-f);
        yield return null;yield return null;
        foreach(var _ in Wait(1.5f))yield return null;
        bool blind=!sk.Target;float heard0=sk.HeardTime;
        Stimulus.Emit(p.transform.position,p.transform,NoiseKind.Drop,80);
        for(float until=Time.time+4;Time.time<until && !(sk.HeardTime>heard0);)yield return null;
        var heardState=sk.State;
        for(float until=Time.time+3;Time.time<until && heardState is HuntState.Idle or HuntState.Patrol;){heardState=sk.State;yield return null;}
        Ok(blind && sk.HeardTime>heard0,$"Skeleton: with its back to the player it has no quarry, and it hears a thing dropped {Flat(sk.transform.position,p.transform.position):0.0} m behind it (state {heardState})");
        Object.Destroy(sk.gameObject);yield return null;
        // No scent: a blood trail laid past it, nobody in sight. The Hound set in the same place takes it up.
        Put(away,0);
        var bleeder=Bleeder("Kinds bleeder");
        for(int i=0;i<=Mathf.RoundToInt(reach*1.6f);i++){ScentLedger.Add(bleeder,mid-f*reach*.8f+f*i,1,300,ScentKind.Blood,"trial");}
        sk=Stand("Skeleton",mid-f*reach*.8f-r*2.5f,f);
        yield return null;yield return null;
        bool tracked=false;float strayed=0;var skStart=sk.transform.position;
        for(float until=Time.time+18;Time.time<until;){tracked|=sk.Tracking;strayed=Mathf.Max(strayed,Flat(sk.transform.position,skStart));yield return null;}
        Object.Destroy(sk.gameObject);yield return null;
        var hound=Stand("Hound",mid-f*reach*.8f-r*2.5f,f);
        yield return null;yield return null;
        bool houndTracked=false;
        for(float until=Time.time+25;Time.time<until && !houndTracked;){houndTracked=hound.Tracking;yield return null;}
        Ok(!tracked && houndTracked,$"Skeleton: no scent tracking. Fresh blood laid 2.5 m from it for {reach*1.6f:0} m: in 18 s it never takes the trail (strayed {strayed:0.0} m, its own patrol); a Hound set in the same place is on it ({houndTracked})");
        Object.Destroy(hound.gameObject);yield return null;

        // ===================================================================== Section 34.8: the Spider feels the floor
        Put(mid+f*reach*.95f,Yaw(-f));
        var spider=Stand("Spider",mid-f*1.5f,-f);
        yield return null;yield return null;
        foreach(var _ in Wait(2))yield return null;
        bool unseen=!spider.Target;int felt0=spider.GroundFelt;
        float apart=Flat(spider.transform.position,p.transform.position);
        for(float until=Time.time+5;Time.time<until && spider.Target!=hp;)
        {
            Tremor.Emit(p.transform.position,60,p.transform);
            foreach(var _ in Wait(.4f))yield return null;
        }
        bool byFeel=spider.Target==hp;int felt=spider.GroundFelt-felt0;
        Ok(unseen && byFeel && felt>0,$"Spider: its back turned and the player {apart:0.0} m off (its eyes reach {defs["Spider"].sight} m), it has no quarry; the player's tread through the floor ({felt} felt) makes him its quarry unseen");
        Object.Destroy(spider.gameObject);yield return null;
        sk=Stand("Skeleton",mid-f*reach*.8f,-f);
        yield return null;yield return null;
        foreach(var _ in Wait(1))yield return null;
        for(float until=Time.time+4;Time.time<until;){Tremor.Emit(p.transform.position,60,p.transform);foreach(var _ in Wait(.4f))yield return null;}
        Ok(!sk.Target && sk.GroundFelt==0,$"the same tread does nothing to a Skeleton standing in the Spider's place (felt {sk.GroundFelt}, quarry {(sk.Target?sk.Target.name:"none")})");
        Object.Destroy(sk.gameObject);yield return null;

        // ===================================================================== Each kind fights
        hp.Invulnerable=false;
        foreach(var kind in kinds)
        {
            hp.ConfigureState(9000,9000,false);
            Put(mid+f*2.2f,Yaw(-f));
            var m=Stand(kind,mid-f*2.2f,f);
            yield return null;yield return null;
            string struck="";
            for(float until=Time.time+25;Time.time<until && hp.CurrentHealth>=9000;){if(m.Strike!=null)struck=m.Strike.id;yield return null;}
            Ok(hp.CurrentHealth<9000,$"{defs[kind].title}: it closes with a player and wounds him ({9000-hp.CurrentHealth} damage, {(struck!=""?struck:"a strike")})");
            Object.Destroy(m.gameObject);yield return null;
        }
        hp.Invulnerable=true;hp.ConfigureState(9000,9000,false);

        // ===================================================================== Section 37 on each kind
        foreach(var kind in kinds)
        {
            Put(mid+f*6,Yaw(-f));
            var mine=Stand(kind,mid-r*2,f);
            yield return null;yield return null;
            mine.Life.ReceiveHit(Blow(p.transform,mine,9999));
            foreach(var _ in Wait(3.4f))yield return null;
            var right=KillCredit.Of(mine.Life);bool eligible=right && right.Eligible;
            foreach(var _ in Carve(mine,mid.y))yield return null;
            bool began=carveBegan;int got=carveGot;
            var other=Stand(kind,mid+r*2,f);
            yield return null;yield return null;
            int lootBefore=Loot();
            using(KillCredit.Environment())other.Life.TakeDamage(99999);
            foreach(var _ in Wait(3.4f))yield return null;
            int dropped=Loot()-lootBefore;
            var none=KillCredit.Of(other.Life);
            foreach(var _ in Carve(other,mid.y))yield return null;
            Ok(eligible && began && got>0 && other.Life.IsDead && !(none && none.Eligible) && !carveBegan && carveGot==0 && dropped==0,
                $"{defs[kind].title}: killed by the player it is carved for {got} item(s); one that died untouched by any player lies there and gives nothing (carve refused: {!carveBegan}, items {carveGot}, dropped on death {dropped})");
            if(other)Object.Destroy(other.gameObject);
            foreach(var item in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(Flat(item.transform.position,mid)<reach+3 && !item.Claimed)Object.Destroy(item.gameObject);
            yield return null;
        }

        // ===================================================================== Section 34.9: the Knight's round
        Put(away,0);
        var knight=Stand("Knight",mid,f);
        var gk=knight.GetComponent<GraveKnight>();
        yield return null;yield return null;
        for(float until=Time.time+240;Time.time<until && gk.Rounds<2;)yield return null;
        int stops=gk.route.Count;
        bool inOrder=gk.visited.Count>=stops*2;
        for(int i=0;i<gk.visited.Count;i++)inOrder&=gk.visited[i]==i%stops;
        Ok(stops>=4 && gk.Rounds>=2 && inOrder,$"Knight: it walks a round of {stops} stops about its post ({gk.round} m out, {gk.pause} s at each), the same stops in the same order twice over ({string.Join(",",gk.visited)})");
        Ok(defs["Knight"].territory>0 && tuning.Of(Tribe.Knight).roamRooms==0 && gk.route.All(s=>Flat(s,gk.Post)<=gk.round+1.6f),
            $"Knight: its ground is its own ({defs["Knight"].territory} m guarded, warns for {defs["Knight"].warnSeconds} s, never roams: every stop within {gk.route.Max(s=>Flat(s,gk.Post)):0.0} m of its post)");
        // Something to look at, then back to the stop it left.
        for(float until=Time.time+30;Time.time<until && !(knight.State==HuntState.Idle && Flat(knight.transform.position,gk.route[gk.Stop])<1);)yield return null;
        int left=gk.Stop,drawn=gk.Drawn,resumed=gk.Resumed;
        var noiseAt=gk.Post+(gk.Post-gk.route[left]).normalized*2+r*.5f;
        Stimulus.Emit(noiseAt,bleeder.transform,NoiseKind.Drop,90);
        float went=0;HuntState looked=knight.State;
        for(float until=Time.time+8;Time.time<until && gk.Drawn==drawn;)yield return null;
        for(float until=Time.time+60;Time.time<until && gk.Resumed==resumed;){went=Mathf.Max(went,Flat(knight.transform.position,gk.route[left]));if(knight.State is HuntState.Listen or HuntState.Investigate or HuntState.Search)looked=knight.State;yield return null;}
        for(float until=Time.time+25;Time.time<until && Flat(knight.transform.position,gk.route[left])>1.2f;)yield return null;
        Ok(gk.Drawn>drawn && gk.Resumed>resumed && gk.Stop==left && Flat(knight.transform.position,gk.route[left])<=1.2f,
            $"Knight: a noise draws it off its round (state {looked}, {went:0.0} m from its stop), it looks, and it goes back to the very stop it left (stop {left}; {Flat(knight.transform.position,gk.route[left]):0.0} m from it) before going on");
        // Its guard: what comes at its front is turned by half, what comes at its back is not. (Until pass 5 the prefab
        // carried this as a component that could not be saved, so the Knight had no guard at all in play.)
        {
            knight.Life.ConfigureState(400,400,false);
            var fore=new GameObject("Guard check, front").transform;var aft=new GameObject("Guard check, back").transform;
            fore.position=knight.transform.position+knight.transform.forward*2;aft.position=knight.transform.position-knight.transform.forward*2;
            bool guarding=gk.Guarding(fore.position),open=!gk.Guarding(aft.position);
            int h0=knight.Life.CurrentHealth;knight.Life.ReceiveHit(Blow(aft,knight,40));int back=h0-knight.Life.CurrentHealth;
            // Struck, it reels and its guard is down; the front blow is weighed once it stands again.
            for(float until=Time.time+12;Time.time<until && !gk.Guarding(knight.transform.position+knight.transform.forward*2);)yield return null;
            fore.position=knight.transform.position+knight.transform.forward*2;
            bool up=gk.Guarding(fore.position);int turned=gk.Turned;
            h0=knight.Life.CurrentHealth;knight.Life.ReceiveHit(Blow(fore,knight,40));int front=h0-knight.Life.CurrentHealth;
            Ok(guarding && open && up && back==40 && front==20 && gk.Turned==turned+1 && !knight.GetComponents<MonoBehaviour>().Any(c=>!c),
                $"Knight: its guard is its own and works in play: 40 at its back costs it {back}, 40 at its front {front} (guard {gk.guard}, arc {gk.guardArc}, turned {gk.Turned}); no component of its prefab is missing ({knight.GetComponents<MonoBehaviour>().Count(c=>!c)})");
            Object.Destroy(fore.gameObject);Object.Destroy(aft.gameObject);
        }
        // Heard from afar (DistantCalls) each kind calls with the voice it has: the build log had "Unknown sound: BatIdle".
        {
            var all=Resources.LoadAll<MonsterDefinition>("Hunt");
            var mute=all.Where(d=>!AudioCuePlayer.Has(d.Voice+"Idle") || !AudioCuePlayer.Has(d.Voice+"Alert")).Select(d=>d.tribe+" ("+d.Voice+")").ToList();
            Ok(all.Length>=kinds.Length && mute.Count==0 && AudioCuePlayer.Count>0,$"every kind has an idle and a roused voice in the sound bank for its distant call ({all.Length} kinds, {AudioCuePlayer.Count} sounds; without: {string.Join(", ",mute)}); the new kinds borrow: {string.Join(", ",kinds.Select(k=>k+"="+defs[k].Voice))}");
        }
        // A Skeleton's call brings it: they stand together.
        Object.Destroy(knight.gameObject);yield return null;
        knight=Stand("Knight",mid-f*reach*.7f-r*3,-f);
        sk=Stand("Skeleton",mid,f);
        yield return null;yield return null;
        Put(mid+f*reach*.6f,Yaw(-f));
        for(float until=Time.time+8;Time.time<until && sk.Calls==0;)yield return null;
        bool came=false;
        for(float until=Time.time+6;Time.time<until && !came;){came=knight.Target==hp || knight.State is HuntState.Investigate or HuntState.Pursue or HuntState.Alert;yield return null;}
        Ok(sk.Calls>0 && came && KinTuning.Live.Of(Tribe.Knight,Tribe.Skeleton)==Relation.Allied,
            $"a Skeleton that sees the player calls, and the Grave Knight {Flat(knight.transform.position,sk.transform.position):0.0} m off with its back turned answers (calls {sk.Calls}, Knight {knight.State}; the two are allied)");
        // Pursuit limit against a player: it does not follow him out of its ground.
        for(float until=Time.time+10;Time.time<until && knight.Target!=hp;)yield return null;
        bool chased=knight.Target==hp;var home=knight.Origin;float leash=knight.Leash,furthest=0;
        float way=Along(p.transform.position,away,out var corners);
        float gone=0;
        for(float until=Time.time+60;Time.time<until && way>0 && gone<Mathf.Min(way,leash+25);)
        {
            gone+=3.4f*Time.deltaTime;
            var at=PointAlong(corners,gone,out var dir);
            Put(at,Yaw(dir));
            furthest=Mathf.Max(furthest,Flat(knight.transform.position,home));yield return null;
        }
        for(float until=Time.time+25;Time.time<until && knight.Target;){furthest=Mathf.Max(furthest,Flat(knight.transform.position,home));yield return null;}
        // It may still hold him in mind and go to look where it last had him (Investigate): what it may not do is leave
        // its ground. Watched a further while to see that it does not.
        for(float until=Time.time+12;Time.time<until;){furthest=Mathf.Max(furthest,Flat(knight.transform.position,home));yield return null;}
        bool stood=!knight.Target || knight.State is HuntState.Warn or HuntState.Return or HuntState.Idle or HuntState.Patrol or HuntState.Search or HuntState.Investigate or HuntState.Listen;
        Ok(chased && stood && furthest<=leash+2 && gone>leash*.5f,
            $"pursuit limit: the Knight follows a player who walks away for {furthest:0.0} m from its ground and does not go after him: it stands on its ground (chased {chased}, quarry now {(knight.Target?knight.Target.name:"none")}, state {knight.State}; leash {defs["Knight"].leash} m x pursuit {tuning.Of(Tribe.Knight).pursuit} = {leash:0.0} m; the player had gone {gone:0.0} m along the passage)");
        Object.Destroy(knight.gameObject);Object.Destroy(sk.gameObject);yield return null;

        // ===================================================================== Section 42.5: the Bat is in the air
        Put(away,0);
        var slab=TrapVariant.Spawn<DartTrap>(world.transform,"kinds.darts","kinds",mid,Quaternion.LookRotation(f),31,"");
        yield return null;yield return null;
        var plateTf=slab.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Plate");
        var plateAt=plateTf?plateTf.position:slab.transform.position;
        var bat=Stand("Bat",plateAt-f*3,f);
        yield return null;yield return null;
        var shape=bat.GetComponent<CapsuleCollider>();
        float foot=bat.transform.TransformPoint(shape.center).y-shape.height*.5f-plateAt.y;
        // Over the slab and back, as it would cross a room, and then hanging right above it.
        bat.Station(plateAt+f*3);
        float nearest=99;
        for(float until=Time.time+12;Time.time<until && Flat(bat.transform.position,plateAt+f*3)>.8f;){nearest=Mathf.Min(nearest,Flat(bat.transform.position,plateAt));yield return null;}
        bat.Station(plateAt);
        for(float until=Time.time+10;Time.time<until && Flat(bat.transform.position,plateAt)>.35f;)yield return null;
        foreach(var _ in Wait(3))yield return null;
        nearest=Mathf.Min(nearest,Flat(bat.transform.position,plateAt));
        int overBat=slab.Volleys;
        Ok(foot>1.25f && nearest<.5f && overBat==0,$"Gloom Bat: its body hangs {foot:0.00} m over the floor; it crosses a pressure slab and hangs right over it ({nearest:0.00} m from the middle) for 3 s and the slab never moves (volleys {overBat})");
        Object.Destroy(bat.gameObject);yield return null;
        // The same slab under something that walks on the floor.
        Put(plateAt,Yaw(f));
        for(float until=Time.time+5;Time.time<until && slab.Volleys==0;)yield return null;
        Ok(slab.Volleys>0,$"the same slab under feet on the floor goes off at once (the player stood on it: volleys {slab.Volleys})");
        Put(away,0);
        Object.Destroy(slab.gameObject);yield return null;
        Put(mid+f*6,Yaw(-f));
        bat=Stand("Bat",mid,f);
        yield return null;yield return null;
        bat.Life.ReceiveHit(Blow(p.transform,bat,9999));
        foreach(var _ in Wait(2.5f))yield return null;
        shape=bat.GetComponent<CapsuleCollider>();
        float lies=bat.transform.TransformPoint(shape.center).y-mid.y;
        Ok(bat.Life.IsDead && lies<.6f && bat.GetComponent<GloomBat>().Down,$"brought down, the Bat's body lies on the floor (its collider {lies:0.00} m up, from {Mathf.Max(0,defs["Bat"].aloft):0.00} m in flight)");
        Object.Destroy(bat.gameObject);yield return null;

        // ===================================================================== Section 51D.4: the Brood, an exotic faction
        {
            var brood=Resources.Load<MonsterDefinition>("Hunt/Broodmother");var row=tuning.Of(Tribe.Broodmother);
            var deep=DenRules.HabitatKind("Den",2,out var deepLeader);var shallow=DenRules.HabitatKind("Den",1,out var shallowLeader);
            Ok(brood && brood.tribe==Tribe.Broodmother && row.tribe==Tribe.Broodmother && row.roamRooms==0 && brood.groundSense>=2 && brood.territory>0 &&
               KinTuning.Live.Of(Tribe.Broodmother,Tribe.Spider)==Relation.Allied && KinTuning.Live.Of(Tribe.Spider,Tribe.Broodmother)==Relation.Allied && KinTuning.Live.Of(Tribe.Broodmother,Tribe.Scavenger)==Relation.Territorial &&
               deep && deep.tribe==Tribe.Spider && deepLeader==brood && shallow && shallowLeader==null,
                $"the Brood: {brood.title} ({brood.hp} hp, tremor {brood.groundSense}, guards {brood.territory} m, row '{row.archetype}'), allied with the Vault Spiders, drives Scavengers off, takes Bats; a den room in the deep is hers with her Spiders about her, a shallower one is the Spiders' alone; spoils {string.Join("/",brood.harvest.Select(h=>h.item?h.item.displayName:"?"))}");
            foreach(bool nestStands in new[]{true,false})
            {
                Put(mid+f*7,Yaw(-f));
                var nest=DenSite.Place(DenKind.Nest,"kinds nest "+nestStands,mid-f*5+r*(nestStands?-3:3),Quaternion.LookRotation(f),world.transform,null,room,RoomGraph.Band(room));
                yield return null;
                if(!nestStands && nest)nest.Life.ReceiveHit(new CombatImpact(p.transform,nest.transform.position+Vector3.up*.6f,"Test","Box",999,0,0));
                var mother=Stand("Broodmother",mid-f*2,f);var bm=mother.GetComponent<BroodMother>();
                yield return null;yield return null;
                int spiders=MonsterBrain.Living.Count(m=>m.data.tribe==Tribe.Spider);
                mother.Life.ReceiveHit(Blow(p.transform,mother,mother.Life.maxHealth/4));
                foreach(var _ in Wait(.5f))yield return null;
                bool early=bm.Called;
                mother.Life.ReceiveHit(Blow(p.transform,mother,mother.Life.maxHealth/3));
                foreach(var _ in Wait(1.5f))yield return null;
                int out_=MonsterBrain.Living.Count(m=>m.data.tribe==Tribe.Spider)-spiders;
                bool hunting=false;
                for(float until=Time.time+6;Time.time<until && !hunting && nestStands;){hunting=bm.young.Any(y=>y && y.Target==hp);yield return null;}
                var rec=bm.young.Count>0 && bm.young[0]?PopulationLedger.Record(bm.young[0]):null;
                if(nestStands)Ok(nest && !early && bm.Called && bm.Hatched==2 && out_==2 && hunting && bm.young.All(y=>y.Life.maxHealth<brood.hp/5 && y.transform.localScale.x<.7f),
                    $"Brood Mother: at three quarters of her health she fights alone; under half ({mother.Life.CurrentHealth}/{mother.Life.maxHealth}) she calls once and her nest {Flat(nest.transform.position,mother.transform.position):0.0} m off hatches {bm.Hatched} small Spiders ({bm.Refused}; {(bm.young.Count>0?bm.young[0].Life.maxHealth:0)} hp each) that go for the player she is fighting ({hunting})");
                else Ok(nest && nest.Destroyed && bm.Called && bm.Hatched==0 && bm.young.Count==0 && out_<=0 && bm.Refused.Length>0,
                    $"with her nest destroyed first she calls and nothing answers ({bm.Hatched} hatched, Spiders about {out_:+0;-0;0}, nest {(nest?(nest.Destroyed?"destroyed":"standing"):"missing")}, called {bm.Called}: {bm.Refused}): breaking the nest takes her reinforcements away");
                if(nestStands)
                {
                    // Her body and a hatchling's, under the corpse rule.
                    var one=bm.young[0];
                    using(KillCredit.Environment())one.Life.TakeDamage(9999);
                    mother.Life.ReceiveHit(Blow(p.transform,mother,99999));
                    foreach(var y in bm.young)if(y && !y.Life.IsDead)Object.Destroy(y.gameObject);
                    // The first nest is cleared away whole, so the second pass has only its own (broken) one.
                    if(nest){nest.gameObject.SetActive(false);Object.Destroy(nest.gameObject);}
                    foreach(var _ in Wait(3.6f))yield return null;
                    foreach(var _ in Carve(mother,mid.y))yield return null;
                    bool mBegan=carveBegan;int mGot=carveGot;
                    bool gland=Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None).Any(l=>l.GetData()!=null && l.GetData().definition && l.GetData().definition.name=="SilkGland");
                    foreach(var _ in Carve(one,mid.y))yield return null;
                    Ok(mBegan && mGot>0 && gland && !carveBegan && carveGot==0,$"killed by the player, the Brood Mother is carved for {mGot} item(s), the Silk Gland among them ({gland}); a hatchling the world killed untouched gives nothing (carve refused: {!carveBegan})");
                }
                foreach(var m in MonsterBrain.Living.ToList())Object.Destroy(m.gameObject);
                foreach(var m in Object.FindObjectsByType<MonsterBrain>(FindObjectsSortMode.None))Object.Destroy(m.gameObject);
                if(nest)Object.Destroy(nest.gameObject);
                foreach(var item in Object.FindObjectsByType<LootItem>(FindObjectsSortMode.None))if(Flat(item.transform.position,mid)<reach+3 && !item.Claimed)Object.Destroy(item.gameObject);
                yield return null;
            }
        }
        // ===================================================================== QC220: walking round a standing peer
        Put(away,0);
        foreach(bool slide in new[]{false,true})
        {
            MonsterBrain.PeerSlide=slide;
            var post=Stand("Brute",mid,f);
            var goer=Stand("Scavenger",mid-f*1.7f,f);
            yield return null;yield return null;
            foreach(var _ in Wait(.5f))yield return null;
            int slides=MonsterBrain.Slides;
            var goal=mid+f*Mathf.Min(reach*.8f,6);
            // As in the mine: the one that stays hears the other (CrystalRivalry voices the yield) and comes to look at where it stands.
            Stimulus.Emit(goer.transform.position,goer.transform,NoiseKind.Voice,30);
            goer.Station(goal);
            float t0=Time.time,best=Flat(goer.transform.position,goal),start=best;
            for(float until=Time.time+11;Time.time<until && Flat(goer.transform.position,goal)>.9f;){best=Mathf.Min(best,Flat(goer.transform.position,goal));yield return null;}
            bool arrived=Flat(goer.transform.position,goal)<=.9f;
            float moved=Flat(post.transform.position,mid);
            if(slide)Ok(arrived && MonsterBrain.Slides>slides,$"walking round (the fix): a Scavenger sent {start:0.0} m to a place straight past a Brute standing 1.7 m in front of it gets there in {Time.time-t0:0.0} s (stepped round it {MonsterBrain.Slides-slides} frames; the Brute moved {moved:0.00} m)");
            else Data($"QC220 before the fix (peer push straight back against the way): sent {start:0.0} m past the standing Brute, after 11 s it {(arrived?"had arrived":$"was still {best:0.0} m short")}");
            qc220|=!slide && !arrived;
            Object.Destroy(post.gameObject);Object.Destroy(goer.gameObject);yield return null;
        }
        Data($"QC220 mechanism with this pair: the old push {(qc220?"left the walker pressed against the one in its way":"did not stop the walker here")}");
        MonsterBrain.PeerSlide=true;
        PopulationLedger.Force=null;
    }
    static bool qc220;
}
