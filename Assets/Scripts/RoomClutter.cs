using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Room dressing (phase-x): the small things on a Kista hall's floor that say what the room was for. Bones in an
// ossuary, straw and a bucket in a cell block, candles in a shrine, coins in a treasury, broken arms in a guard post, and
// flat marks on the flagstones (stains, blood, puddles, moss). Visual only: no colliders, nothing to pick up, nothing that
// blocks a way. Pieces come from Resources/Kista/Clutter (Art/PhaseX/Clutter/clutter.py, ClutterBuild).
// Each room uses its own random numbers, seeded from its id, so the same room is dressed the same way every time it is built.
public static class RoomClutter
{
    // Things that stand on the floor, and flat marks on it, by the room's theme.
    static readonly Dictionary<string,(string[] props,string[] marks)> Themes=new(){
        {"Guard",(new[]{"BrokenSword","Shield","Rubble","Straw","Crockery"},new[]{"Stain","Blood"})},
        {"Barracks",(new[]{"Straw","Crockery","Bucket","Shards","Crockery"},new[]{"Stain","Puddle"})},
        {"Prison",(new[]{"Chain","Bucket","Straw","Bones","Chain","Skull"},new[]{"Blood","Stain","Puddle"})},
        {"Ossuary",(new[]{"Skull","Bones","Ribcage","Candles","Skull","Bones"},new[]{"Stain","Moss"})},
        {"Shrine",(new[]{"Candles","Candles","Tomes","Shards"},new[]{"Moss","Stain"})},
        {"Chapel",(new[]{"Candles","Tomes","Candles","Rubble"},new[]{"Stain","Puddle"})},
        {"Cloister",(new[]{"Rubble","Shards","Tomes","Rubble"},new[]{"Moss","Puddle","Moss"})},
        {"Den",(new[]{"Bones","Skull","Ribcage","Straw","Bones"},new[]{"Blood","Blood","Stain"})},
        {"Treasury",(new[]{"Coins","Coins","Chain","Tomes","Shards"},new[]{"Stain"})},
    };
    static readonly (string[] props,string[] marks) Plain=(new[]{"Rubble","Shards","Rubble","Bones"},new[]{"Moss","Puddle","Stain"});
    // A room type can add its own: a mess hall has crockery, a lair bones.
    static readonly Dictionary<string,string[]> ByDress=new(){
        {"Tables",new[]{"Crockery","Crockery"}},{"Counting",new[]{"Coins","Tomes"}},{"Lair",new[]{"Bones","Ribcage"}},
        {"Tombs",new[]{"Skull","Candles"}},{"Niches",new[]{"Skull"}},{"Cells",new[]{"Chain","Bucket"}},{"Racks",new[]{"BrokenSword","Shield"}},
        {"Saints",new[]{"Candles"}},{"Ruin",new[]{"Rubble","Rubble"}},{"Boulders",new[]{"Rubble"}},{"Hermit",new[]{"Candles","Tomes"}}};
    public static readonly string[] Marks={"Stain","Blood","Puddle","Moss"};
    static Dictionary<string,GameObject> pieces;
    public static IReadOnlyDictionary<string,GameObject> Pieces=>pieces??=Resources.LoadAll<GameObject>("Kista/Clutter").Where(g=>g.GetComponent<MeshFilter>()).ToDictionary(g=>g.name);   // the prefabs, not the model file they share
    public static int Placed,Refused;
    public static (string[] props,string[] marks) For(string theme,string dress)
    {
        var set=theme!=null && Themes.TryGetValue(theme,out var t)?t:Plain;
        if(dress!=null && ByDress.TryGetValue(dress,out var extra))set.props=set.props.Concat(extra).ToArray();
        return set;
    }
    // A creature or the player (anything with Health, or a character controller): not part of the room.
    public static bool Passerby(Collider c)=>c && (c.GetComponentInParent<Health>() || c.GetComponentInParent<CharacterController>());
    static readonly Collider[] near=new Collider[32];
    // Only the dungeon being built counts (its hulls, breakables and clutter): creatures, the player, loose loot and anything
    // else lying about are not read, so a seed lays the same clutter whatever stands there.
    public static bool Part(Collider c,Transform root)=>c && c.transform.IsChildOf(root) && !Passerby(c) && !c.GetComponentInParent<LootItem>();
    static bool Occupied(Vector3 at,float radius,Transform root)
    {
        int n=Physics.OverlapSphereNonAlloc(at,radius,near,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<n;i++)if(Part(near[i],root))return true;
        return false;
    }
    public static bool Ground(Vector3 top,float reach,out RaycastHit ground,Transform root)
    {
        ground=default;float best=float.MaxValue;
        foreach(var h in Physics.RaycastAll(top,Vector3.down,reach,~0,QueryTriggerInteraction.Ignore))
            if(h.distance<best && Part(h.collider,root)){best=h.distance;ground=h;}
        return best<float.MaxValue;
    }
    public static int Furnish(Transform room,string id,string theme,string dress,float x,float z,float pit)
    {
        if(Pieces.Count==0)return 0;
        uint h=2166136261;foreach(char ch in "clutter"+id)h=(h^ch)*16777619;
        var rng=new System.Random((int)(h&0x7fffffff));
        float Rand()=>(float)rng.NextDouble();
        var set=For(theme,dress);
        // As many as the floor is large: a wide court gets more than a narrow hall. Props come in little groups, so each
        // reads as a scene (a skull by its bones, a bucket by the straw) rather than specks scattered at random.
        float area=4*x*z;
        int props=Mathf.Clamp(Mathf.RoundToInt(area/22f)+rng.Next(3),4,24),marks=Mathf.Clamp(Mathf.RoundToInt(area/60f)+rng.Next(2),2,10),placed=0;
        Vector3 anchor=default;int group=0;
        Physics.SyncTransforms();
        for(int tries=0;tries<120 && (props>0 || marks>0);tries++)
        {
            bool mark=marks>0 && (props==0 || rng.Next(3)==0);
            var key=mark?set.marks[rng.Next(set.marks.Length)]:set.props[rng.Next(set.props.Length)];
            if(!Pieces.TryGetValue(key,out var prefab)){Refused++;continue;}
            // Anywhere on the floor but the ways through each door; props keep near the walls, marks can lie anywhere.
            float lx,lz;
            if(!mark && group>0){lx=anchor.x+(Rand()*2-1)*.9f;lz=anchor.z+(Rand()*2-1)*.9f;group--;}
            else if(mark){lx=(Rand()*2-1)*(x-1.4f);lz=(Rand()*2-1)*(z-1.4f);}
            else if(rng.Next(2)==0){lx=(rng.Next(2)*2-1)*(x-1-Rand()*2.2f);lz=(Rand()*2-1)*(z-1.4f);}
            else{lx=(Rand()*2-1)*(x-1.4f);lz=(rng.Next(2)*2-1)*(z-1-Rand()*2.2f);}
            if(Mathf.Abs(lx)<2.4f && Mathf.Abs(lz)>z-3.4f || Mathf.Abs(lz)<2.4f && Mathf.Abs(lx)>x-3.4f){Refused++;continue;}
            var top=room.TransformPoint(new Vector3(lx,2.2f,lz));
            // Creatures and the player are passers-by: the floor and the free space are read without them, so the same
            // seed lays the same clutter whoever happens to stand in the room (a rebuilt tile matches its first build).
            if(!Ground(top,3.4f+pit,out var ground,room.root) || ground.normal.y<.9f){Refused++;continue;}
            float y=room.InverseTransformPoint(ground.point).y;
            if(y>.35f || y<-pit-.3f){Refused++;continue;}
            // Not under or inside anything that stands there (a hull, a breakable, a creature).
            if(Occupied(ground.point+Vector3.up*.45f,.35f,room.root)){Refused++;continue;}
            var o=Object.Instantiate(prefab,room,true);
            o.name="Clutter "+key;
            o.transform.SetPositionAndRotation(ground.point+Vector3.up*(mark?.006f+placed%8*.0015f:.002f),room.rotation*Quaternion.Euler(0,Rand()*360,0));
            if(mark){float s=.8f+Rand()*.6f;o.transform.localScale=new Vector3(s,1,s);marks--;}
            else{props--;if(group==0){anchor=new Vector3(lx,0,lz);group=1+rng.Next(2);}}
            placed++;Placed++;
        }
        return placed;
    }
}
