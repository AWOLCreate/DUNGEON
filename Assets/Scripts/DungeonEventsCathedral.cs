using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

// What can happen to an expedition in the Drowned Cathedral and nowhere else.
//   The Sluice Fails - the gate under a basin near the party gives way. It fills in seconds whatever the hour, with whatever
//                      lives in the drains behind it, stands full for a minute and goes back to the tide's own hours. Its wheel
//                      does nothing while it lasts.
//   The Procession   - a file of the drowned leaves its round and goes from hall to hall, singing, through the room the party is in
//                      and on. They are heard long before they are seen, and they want only to be let by.
public sealed partial class DungeonEvents
{
    bool Sluice(DungeonEventInstance e,System.Random rng)
    {
        var tide=CathedralTide.Live;var plan=world.plan;if(!tide || !CathedralPlan.Here(plan))return false;
        var rooms=world.Rooms;var g=DungeonDirector.Graph(plan);var party=Occupied(rooms);
        var low=tide.Pools.Where(p=>p.floor && p.sluice && p.cut>.6f && p.room!=plan.boss && p.hold==null && p.surface<p.At(.5f) && Hops(g,p.room,party)<=1).OrderBy(p=>p.room).ToList();
        if(low.Count==0)return false;
        var pool=low[rng.Next(low.Count)];e.basin=pool;e.room=pool.room;e.subject=plan.rooms[pool.room].id+" sluice";
        pool.hold=-CathedralPlan.Clearance;pool.rate=.30f;
        var at=pool.sluice.transform.position;AudioCuePlayer.Play("Portcullis",at+Vector3.up,Bus.Environment,.9f);AudioCuePlayer.Play("HallFlood",pool.floor.position+Vector3.up,Bus.Environment,.95f,false,14);
        Stimulus.Emit(at+Vector3.up,pool.sluice.transform,NoiseKind.Mechanism);Tremor.Emit(pool.floor.position,16,pool.sluice.transform);
        SeaFoam.Splash(at+pool.sluice.transform.forward*.8f+Vector3.up*.3f,1.2f,2.4f,50);SeaRing.Send(pool.floor.TransformPoint(0,pool.surface,0)+Vector3.up*.05f,7,9,.05f,new Color(.8f,.95f,.92f,.5f));
        return true;
    }
    bool Procession(DungeonEventInstance e,System.Random rng)
    {
        var plan=world.plan;if(!CathedralPlan.Here(plan))return false;
        var rooms=world.Rooms;var g=DungeonDirector.Graph(plan);var party=Occupied(rooms);if(party.Count==0)return false;
        int goal=party.OrderBy(p=>p).First();
        Penitent best=null;int from=-1,least=int.MaxValue;
        foreach(var p in Penitent.All)
        {
            if(!p || p.Head!=p || p.Now!=Penitent.Mood.Walking || p.Pilgrim || p.Following<1 || !Clear(p.transform.position))continue;
            int room=DungeonDirector.RoomOf(world,rooms,p.transform.position);if(room<0 || room==goal)continue;
            if(DungeonDirector.Toward(g,room,goal,out int hops)<0 || hops>4 || hops>=least)continue;
            best=p;from=room;least=hops;
        }
        if(!best)return false;
        // From hall to hall to where the party is, and then on, by a door they have not come through.
        var way=new List<int>{from};for(int n=0;n<6 && way[^1]!=goal;n++){int next=DungeonDirector.Toward(g,way[^1],goal,out _);if(next<0)return false;way.Add(next);}
        for(int n=0;n<2;n++){var on=g[way[^1]].Where(r=>!way.Contains(r) && r!=0 && r!=plan.boss && !plan.rooms[r].azure).OrderBy(r=>r).ToList();if(on.Count==0)break;way.Add(on[rng.Next(on.Count)]);}
        var stops=new List<Vector3>();var last=best.transform.position;var path=new NavMeshPath();
        foreach(int i in way.Skip(1))
        {
            var middle=rooms[i].TransformPoint(0,CathedralPlan.Shape(plan,i).middle,0);if(!NavMesh.SamplePosition(middle,out var spot,2.5f,NavMesh.AllAreas))continue;
            if(!NavMesh.CalculatePath(last,spot.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)break;
            stops.Add(spot.position);last=spot.position;
        }
        if(stops.Count<2 || !best.Go(stops))return false;
        e.leader=best;e.room=from;e.subject=string.Join(" > ",way.Select(i=>plan.rooms[i].id));
        return true;
    }
    void Drowned(DungeonEventInstance e)
    {
        if(e.basin!=null)
        {
            if(Time.time<e.ends)return;
            e.basin.hold=null;e.Over=true;
            if(e.basin.floor)AudioCuePlayer.Play("HallDrain",e.basin.floor.position+Vector3.up,Bus.Environment,.7f);
            return;
        }
        // Arrived, disturbed or gone.
        if(!e.leader.Pilgrim || Time.time>=e.ends){e.Over=true;return;}
        if(Time.time>=e.nextStep){e.nextStep=Time.time+2;e.room=DungeonDirector.RoomOf(world,world.Rooms,e.leader.transform.position);}
    }
}
