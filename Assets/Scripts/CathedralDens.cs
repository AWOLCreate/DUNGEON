using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Who keeps which room of the Drowned Cathedral. How heavy a den is (0 light, 1 middling, 2 heavy) and how many more than usual
// it sends come from DenRules, as in every destination. What the room is decides who: eels only where a basin is deep enough
// for them, statues among the tombs and behind the glass, the drowned where there is a floor to walk in file, hermit crabs
// where things have been left lying, lights over the water. An eel lies on the floor of its basin and a statue stands against
// a wall like any other statue; the rest have the middle of the room.
// Plain arithmetic on the plan, so the trials can go over thousands of rooms without a scene.
public static class CathedralDens
{
    public struct Keep{public Tribe kind;public int count;public Vector3 at;public float yaw;}
    // Light, middling, heavy. V votive, R Relicback, P Penitent, E Sluice Eel, S Vigil Saint, and how many of each.
    static readonly Dictionary<string,string[]> table=new(){
        {"Tide Porch",new[]{"V1","V1","V2"}},{"Font Court",new[]{"V2","P3","P3 V1"}},{"Tidal Crossing",new[]{"R1","E1","E1 V1"}},
        {"Island Shrine",new[]{"V2","E1 R1","E1 R2"}},{"Bellfall",new[]{"R2","R2","E1 S1"}},{"Drowned Library",new[]{"R1","R2","S1 R1"}},
        {"Sunken Nave",new[]{"V2","E1 V1","E2 V1"}},{"Choir Stalls",new[]{"P2","P3","P4"}},{"Chapter House",new[]{"R1","P3","E1 S1"}},
        {"Causeway",new[]{"V1","E1","E2"}},{"Glass Maze",new[]{"V1","S1","S1 V1"}},{"Runnels",new[]{"R1","E1 R1","P3 E1"}},
        {"Moat Hall",new[]{"R2","E1 R1","E1 S1"}},{"Spiral Vault",new[]{"R1","S1","S1 E1"}},{"Tomb Rows",new[]{"R2","S1","S1 R1"}},{"Pillar Cistern",new[]{"V2","E1 V1","E2 V1"}},
        {"Flooded Crypt",new[]{"R1","P3","E1 P3"}},{"Fallen Belfry",new[]{"V1","P3","S1 P3"}},{"Organ Hall",new[]{"P2","P4","P5"}},{"Rose Chapel",new[]{"V2","S1 V1","S1 E1"}}};
    static Tribe Named(char c)=>c switch{'V'=>Tribe.Votive,'R'=>Tribe.Relicback,'P'=>Tribe.Penitent,'E'=>Tribe.SluiceEel,_=>Tribe.VigilSaint};
    static bool Lone(Tribe t)=>t is Tribe.SluiceEel or Tribe.VigilSaint;
    // The room's keepers, room-local. more: how many beyond the usual the den sends.
    public static List<Keep> Of(KistaPlan plan,int i,int weight,int more=0)
    {
        var keeps=new List<Keep>();var r=plan.rooms[i];if(!table.TryGetValue(r.module??"",out var row))return keeps;
        var s=CathedralPlan.Shape(plan,i);var rng=new System.Random(CathedralPlan.Seed(plan,i,21));var used=new List<Vector3>();bool first=true;
        foreach(var word in row[Mathf.Clamp(weight,0,2)].Split(' '))
        {
            var kind=Named(word[0]);int n=word[1]-'0'+(first?more:0);first=false;
            if(!Lone(kind)){keeps.Add(new Keep{kind=kind,count=Mathf.Min(n,5),at=new Vector3(0,s.middle,0)});continue;}
            // Each of these has a place of its own.
            for(int k=0;k<Mathf.Min(n,2);k++)
            {
                if(!(kind==Tribe.SluiceEel?Basin(s,rng,used,out var at,out float yaw):Niche(s,r,rng,used,out at,out yaw)))break;
                used.Add(at);keeps.Add(new Keep{kind=kind,count=1,at=at,yaw=yaw});
            }
        }
        // Nowhere for them: a room is never left without anybody.
        if(keeps.Count==0)keeps.Add(new Keep{kind=weight>0?Tribe.Penitent:Tribe.Votive,count=weight>0?3:1,at=new Vector3(0,s.middle,0)});
        return keeps;
    }
    // One of the places nobody has yet: of a few drawn, the one farthest from those that are taken.
    static bool Pick(List<(Vector3 at,float yaw)> all,System.Random rng,List<Vector3> used,float apart,out Vector3 at,out float yaw)
    {
        at=default;yaw=0;float best=-1;
        for(int n=0;n<12 && all.Count>0;n++)
        {
            var c=all[rng.Next(all.Count)];float near=99;foreach(var u in used)near=Mathf.Min(near,(u-c.at).magnitude);
            if(near>=apart && near>best){best=near;(at,yaw)=c;}
        }
        return best>=0;
    }
    // On the deepest floor, where it can lie at length.
    static bool Basin(CathedralShape s,System.Random rng,List<Vector3> used,out Vector3 at,out float yaw)
    {
        var all=new List<(Vector3,float)>();
        if(s.cut>.6f)for(float z=-s.hz+1.5f;z<=s.hz-1.5f;z+=.5f)for(float x=-s.hx+1.5f;x<=s.hx-1.5f;x+=.5f)
        {
            var p=new Vector3(x,-s.cut,z);if(CathedralSnares.Open(s,p,Vector3.forward,.75f,.75f,-s.cut,.1f) && CathedralSnares.Quiet(s,p,1.2f,0))all.Add((p,90*rng.Next(4)));
        }
        return Pick(all,rng,used,2.5f,out at,out yaw);
    }
    // Against a wall, looking into the room; failing that beside something, as if it had been set down there.
    static bool Niche(CathedralShape s,KistaPlan.Room r,System.Random rng,List<Vector3> used,out Vector3 at,out float yaw)
    {
        var all=new List<(Vector3,float)>();
        for(int k=0;k<4;k++)
        {
            float deep=k%2==0?s.hz:s.hx,wide=k%2==0?s.hx:s.hz;
            for(float u=-wide+1.5f;u<=wide-1.5f+.01f;u+=.5f)
            {
                var p=CathedralSnares.Turn(k,u,deep-1.15f);
                if(CathedralSnares.Open(s,p,CathedralSnares.Turn(k,1,0),.6f,.6f,0,.1f) && CathedralSnares.Quiet(s,p,1.6f,2.4f) && CathedralSnares.FromDoors(s,r,p)>3.6f)all.Add((p,90*k+180));
            }
        }
        if(Pick(all,rng,used,4,out at,out yaw))return true;
        all.Clear();
        for(float z=-s.hz+1.5f;z<=s.hz-1.5f;z+=.5f)for(float x=-s.hx+1.5f;x<=s.hx-1.5f;x+=.5f)
        {
            var p=new Vector3(x,0,z);
            if(CathedralSnares.Open(s,p,Vector3.forward,.6f,.6f,0,.1f) && CathedralSnares.Taken(s,x,z,1.7f) && CathedralSnares.Quiet(s,p,1.6f,2.4f) && CathedralSnares.FromDoors(s,r,p)>3.4f)all.Add((p,Mathf.Atan2(-x,-z)*Mathf.Rad2Deg));
        }
        return Pick(all,rng,used,4,out at,out yaw);
    }
    // Whether one of its kind may take up its quarters in another room, at night or drawn by the party: not a statue, which goes
    // where it goes by itself, and not an eel, which has no way there over dry floor.
    public static bool Suits(Tribe kind,KistaPlan plan,int room)=>kind is not (Tribe.VigilSaint or Tribe.SluiceEel);
    // Gives a den that has just been placed to whoever keeps this room, with more dens beside it where there is more than one kind.
    public static void Settle(KistaWorld world,HuntSpawner den,KistaPlan plan,int i,int weight,Transform room)
    {
        MonsterDefinition Kind(Tribe t)=>world.biomeResidents.FirstOrDefault(m=>m && m.tribe==t && m.prefab);
        bool taken=false;
        foreach(var k in Of(plan,i,weight,den.count-1))
        {
            var kind=Kind(k.kind);if(!kind)continue;
            var d=taken?HuntSpawner.Place(k.kind,Vector3.zero,world.transform):den;
            d.transform.SetPositionAndRotation(room.TransformPoint(k.at),room.rotation*Quaternion.Euler(0,k.yaw,0));
            // Now and then an old one: the Precentor at the head of a file, the Drowned Elder in a deep basin (CreatureVariants).
            var r=plan.rooms[i];var pick=CreatureVariants.Pick(kind,r.depth,Mathf.Max(1,r.day),CreatureVariants.Stream(plan.seed,Mathf.Max(1,r.day),i*31+(int)k.kind),false,false,out var leader);
            d.monster=pick;d.leader=leader;d.count=k.count;d.maximum=Mathf.Max(d.maximum,k.count);d.triggerDistance=den.triggerDistance;
            if(taken)d.name=$"{plan.rooms[i].id} Watch ({kind.title} {Mathf.RoundToInt(k.at.x*2)} {Mathf.RoundToInt(k.at.z*2)})";
            taken=true;
        }
    }
}
