using System.Collections.Generic;
using UnityEngine;

// Section 24: how deep a place is, for its light. Inspector-style tuning (one live copy, like DarknessTuning).
[System.Serializable]
public sealed class DepthLightTuning
{
    public static DepthLightTuning Live=new();
    [Tooltip("Graph depth (metres walked from the entrance, plus stair weighting) at which a place counts as fully deep.")]
    public float deepMetres=360;
    [Tooltip("Extra depth for each metre of stair or grade walked down on the way in.")]
    public float perDrop=4;
    [Tooltip("Extra depth for each metre climbed: a climb never makes a place shallower.")]
    public float perClimb=1;
    [Tooltip("Light depth (0..1) over which the reclaimed outer halls fade from open ruin to dim hall.")]
    [Range(.05f,1)] public float outerSpan=.45f;
    [Tooltip("Underground shade reached at the deep end of the outer halls (0 open air, 1 the full dark of the deep).")]
    [Range(0,1)] public float outerShade=.35f;
    [Tooltip("Share of the open sky still seen at the deep end of the outer halls.")]
    [Range(0,1)] public float outerSky=.5f;
    [Tooltip("Shade at the top of the intermediate (buried) halls; it deepens to 1 over buriedSpan of light depth.")]
    [Range(0,1)] public float buriedShade=.7f;
    [Tooltip("Roofed halls of the outer ruins (the intermediate halls): light depth at which a roof begins to tell. Past it the hall's shade rises from the open ruin's toward buriedShade and its share of open sky falls to none, over hallSpan of light depth. Roofless courts stay open to the sky.")]
    [Range(0,1)] public float hallFrom=.25f;
    [Range(.05f,1)] public float hallSpan=.3f;
    [Range(0,1)] public float buriedFrom=.2f;
    [Range(.05f,1)] public float buriedSpan=.5f;
    [Tooltip("Half width of a passage, in metres, inside which a point is read along the passage.")]
    public float passageReach=4.5f;
    [Tooltip("Metres the change of light begins inside each room before its door (blend across doorways). Only into a room at least as new as the passage, so a night's new passage never relights a visited room.")]
    [Range(0,10)] public float doorBlend=5;
    [Header("Trap clues (section 41 readability in the dark)")]
    [Tooltip("Brightness of the small light at a trap clue at full shade (ClueLights); none in open ruins.")]
    [Range(0,4)] public float clueIntensity=.32f;
    [Tooltip("Reach of a clue light beyond the clue itself, metres.")]
    [Range(.3f,2)] public float clueRange=.7f;
    [Tooltip("Shade from which clues get a light (0 open air .. 1 the deep).")]
    [Range(0,1)] public float clueFrom=.3f;
    [Tooltip("Clue lights at most, nearest first, and how far from the camera.")]
    [Range(0,16)] public int clueLights=6;
    public float clueReach=22;
    // Changes whenever a value is tuned, so the room table is recomputed (Inspector edits while playing).
    public int Stamp=>(deepMetres,perDrop,perClimb,outerSpan,outerShade,outerSky,buriedShade,buriedFrom,buriedSpan,doorBlend,hallFrom,hallSpan).GetHashCode();
}

// The light depth of every room, from the generated connection graph, and a continuous reading at any point:
// inside a room its own value; along a passage a smooth blend from one room's value to the other's, so nothing changes
// in one step at a doorway. A room's depth is measured on the graph as it stood the day the room was built, so rooms and
// passages added on later nights never change the light of a room already visited. Computed on each client from its own
// copy of the plan; WorldMood reads it at the local player's position only (light stays local per player).
public sealed partial class KistaWorld
{
    public struct LightSample
    {
        public string from,to;     // mood names of the two ends ("day" outside); equal inside a room
        public float blend;        // 0 at 'from', 1 at 'to'
        public float sky,shade,depth;
        public int room;           // the room the point is in, -1 in a passage or outside
        public string Place=>blend<.5f?from:to;
    }
    struct RoomLight{public float metres,depth,sky,shade;public string mood;public bool roofed;}
    RoomLight[] roomLight=System.Array.Empty<RoomLight>();
    KistaPlan lightPlan;int lightRoomCount=-1;
    readonly List<(Vector3[] at,float[] run,int a,int b,float da,float db)> lightWays=new();
    int lightStamp;

    public float RoomDepth(int i){Refresh();return i>=0 && i<roomLight.Length?roomLight[i].depth:0;}
    public float RoomMetres(int i){Refresh();return i>=0 && i<roomLight.Length?roomLight[i].metres:0;}
    public float RoomShade(int i){Refresh();return i>=0 && i<roomLight.Length?roomLight[i].shade:0;}

    // The mood name for one room: the throne hall's, or the region of the room's depth band.
    // The shade at a share f of a passage's walked length so that what the eye sees darkens by the same proportion each
    // metre. WorldMood dims the place's light by about 1-(1-D)s^2 at shade s (colour toward its dark floor, times the
    // Darkness factor D, both by s), so an even change of shade would put most of the darkening in the deep half (seed 11
    // p6: 8.6% in one metre); this interpolates that brightness geometrically and returns the shade that gives it.
    public static float EvenDark(float a,float b,float f)
    {
        float k=1-WorldMood.Darkness;
        float la=Mathf.Max(1e-3f,1-k*a*a),lb=Mathf.Max(1e-3f,1-k*b*b);
        float l=Mathf.Exp(Mathf.Lerp(Mathf.Log(la),Mathf.Log(lb),f));
        return Mathf.Clamp01(Mathf.Sqrt(Mathf.Max(0,(1-l)/Mathf.Max(1e-4f,k))));
    }
    public string RoomMood(int i)
    {
        if(plan==null || i<0 || i>=plan.rooms.Count)return "";
        if(i==plan.boss && biome)return biome.name=="Fortress"?"throne":biome.name=="HollowdeepBiome"?"eternal":biome.name=="CathedralBiome"?"altar":plan.rooms[i].region??"";
        var room=plan.rooms[i];
        if(!string.IsNullOrEmpty(room.region))return room.region;
        return biome?biome.Region(room.band)?.id??"":"";
    }
    // Order of a mood among this biome's depth regions, or -1.
    public int RegionOrder(string id)
    {
        if(!biome || biome.regions==null)return -1;
        for(int i=0;i<biome.regions.Length;i++)if(biome.regions[i]!=null && biome.regions[i].id==id)return i;
        // The throne hall is not on the depth ladder: its approach turns straight from the hall before it to the cold blue.
        return -1;
    }
    public string RegionAt(int order)=>biome && biome.regions!=null && order>=0 && order<biome.regions.Length?biome.regions[order].id:"";

    void Refresh()
    {
        if(plan==null){roomLight=System.Array.Empty<RoomLight>();lightWays.Clear();return;}
        if(plan==lightPlan && plan.rooms.Count==lightRoomCount && lightWays.Count==plan.ways.Count && lightStamp==DepthLightTuning.Live.Stamp)return;
        lightPlan=plan;lightRoomCount=plan.rooms.Count;lightStamp=DepthLightTuning.Live.Stamp;
        var t=DepthLightTuning.Live;
        int n=plan.rooms.Count;
        roomLight=new RoomLight[n];
        // Directed cost of walking a passage from one room's middle to the other's.
        var edges=new List<(int a,int b,float ab,float ba,int day)>();
        foreach(var w in plan.ways)
        {
            if(w.a<0 || w.b<0 || w.a>=n || w.b>=n || w.steps==null || w.steps.Length<2)continue;
            float walk=0;for(int k=1;k<w.steps.Length;k++)walk+=Vector3.Distance(w.steps[k-1],w.steps[k]);
            var ra=plan.rooms[w.a];var rb=plan.rooms[w.b];
            walk+=Vector3.Distance(ra.center,w.steps[0])+Vector3.Distance(w.steps[^1],rb.center);
            float rise=rb.center.y-ra.center.y;
            float ab=walk+t.perDrop*Mathf.Max(0,-rise)+t.perClimb*Mathf.Max(0,rise);
            float ba=walk+t.perDrop*Mathf.Max(0,rise)+t.perClimb*Mathf.Max(0,-rise);
            edges.Add((w.a,w.b,ab,ba,Mathf.Max(ra.day,rb.day)));
        }
        // One shortest-path pass per day the dungeon grew, over the rooms and passages that day had: each room keeps the
        // value from its own day, so a later loop or shortcut can never relight it.
        var days=new SortedSet<int>();foreach(var r in plan.rooms)days.Add(r.day);
        var dist=new float[n];
        foreach(int day in days)
        {
            for(int i=0;i<n;i++)dist[i]=float.MaxValue;
            dist[0]=0;
            var done=new bool[n];
            for(;;)
            {
                int u=-1;float best=float.MaxValue;
                for(int i=0;i<n;i++)if(!done[i] && dist[i]<best && plan.rooms[i].day<=day){best=dist[i];u=i;}
                if(u<0)break;
                done[u]=true;
                foreach(var e in edges)
                {
                    if(e.day>day)continue;
                    if(e.a==u && dist[u]+e.ab<dist[e.b])dist[e.b]=dist[u]+e.ab;
                    else if(e.b==u && dist[u]+e.ba<dist[e.a])dist[e.a]=dist[u]+e.ba;
                }
            }
            for(int i=0;i<n;i++)if(plan.rooms[i].day==day)roomLight[i].metres=dist[i]==float.MaxValue?t.deepMetres:dist[i];
        }
        for(int i=0;i<n;i++)
        {
            ref var r=ref roomLight[i];
            r.mood=RoomMood(i);
            r.depth=Mathf.Clamp01(r.metres/Mathf.Max(1,t.deepMetres));
            r.roofed=Roofed(i);
            Zone(r.mood,r.depth,r.roofed,out r.sky,out r.shade);
        }
        lightWays.Clear();
        foreach(var w in plan.ways)
        {
            var at=new Vector3[w.steps.Length];var run=new float[w.steps.Length];
            for(int k=0;k<at.Length;k++){at[k]=transform.TransformPoint(w.steps[k]);run[k]=k==0?0:run[k-1]+Vector3.Distance(at[k-1],at[k]);}
            // A passage dates from the newer of its rooms: it reaches into a room only when that room is at least as new.
            int da=w.a<plan.rooms.Count?plan.rooms[w.a].day:0,db=w.b<plan.rooms.Count?plan.rooms[w.b].day:0,made=Mathf.Max(da,db);
            float blend=t.doorBlend;
            lightWays.Add((at,run,w.a,w.b,da>=made?blend:0,db>=made?blend:0));
        }
    }
    // Whether a room has a roof over it: Kista's shallow rooms are roofless courts (KistaArchitecture: plan depth under
    // 0.3); a biome with its own architecture is underground throughout.
    public bool Roofed(int i)=>plan!=null && i>=0 && i<plan.rooms.Count && (biome && !string.IsNullOrEmpty(biome.architecture) || plan.rooms[i].depth>=.3f);
    // The spec's zone table, as open sky and underground shade by mood and light depth.
    //   reclaimed ruins     gate and roofless outer courts: open sky, a light shade that grows with depth
    //   intermediate halls  roofed outer halls and the buried halls: one curve of shade over light depth, so a roofed hall
    //                       at a given depth is as dark whichever band the plan gave it. (An outer hall kept the courts'
    //                       light whatever its depth, and the passage on to a buried hall of the same depth carried the
    //                       whole difference: seed 3 room 5 at 0.35 against room 14 at 0.89, an 8.8% darkening in a metre.)
    //   deep chambers       the full dark; the throne's cold blue is its mood, not a shade
    public static void Zone(string mood,float depth,bool roofed,out float sky,out float shade)
    {
        var t=DepthLightTuning.Live;
        switch(mood)
        {
            case "day":case "gate":sky=1;shade=0;return;
            case "outer":
            {
                float f=Mathf.Clamp01(depth/t.outerSpan);sky=Mathf.Lerp(1,t.outerSky,f);shade=t.outerShade*f;
                if(roofed)
                {
                    float g=Mathf.Clamp01((depth-t.hallFrom)/t.hallSpan),b=Mathf.Clamp01((depth-t.buriedFrom)/t.buriedSpan);
                    shade=Mathf.Lerp(shade,Mathf.Lerp(t.buriedShade,1,b),g);sky*=1-g;
                }
                return;
            }
            case "buried":{float f=Mathf.Clamp01((depth-t.buriedFrom)/t.buriedSpan);sky=0;shade=Mathf.Lerp(t.buriedShade,1,f);return;}
            default:sky=0;shade=1;return;
        }
    }
    // The light reading at a world point. False when there is no plan.
    public bool LightAt(Vector3 point,out LightSample s)
    {
        s=default;
        Refresh();
        int n=Mathf.Min(rooms.Count,roomLight.Length);
        if(n==0)return false;
        for(int i=0;i<n;i++)
        {
            if(!rooms[i])continue;
            var r=plan.rooms[i];var pt=rooms[i].InverseTransformPoint(point);
            if(Mathf.Abs(pt.x)<r.width/2+.3f && Mathf.Abs(pt.z)<r.length/2+.3f && pt.y>-5 && pt.y<r.height+2)
            {
                Room(i,ref s);
                // Near a door the passage's change of light has already begun (blend across the doorway).
                int bw=-1;float bu=0,bd=float.MaxValue;
                for(int w=0;w<lightWays.Count;w++)
                {
                    var (at,run,a,b,ea,eb)=lightWays[w];float whole=run[^1];if(whole<=0)continue;
                    if(a==i && ea>0){var d=Flat(point,at[0]);if(d<ea && d<bd){bd=d;bw=w;bu=(ea-d)/(whole+ea+eb);}}
                    if(b==i && eb>0){var d=Flat(point,at[^1]);if(d<eb && d<bd){bd=d;bw=w;bu=(ea+whole+d)/(whole+ea+eb);}}
                }
                if(bw>=0)Blend(bw,bu,ref s);
                return true;
            }
        }
        float reach=DepthLightTuning.Live.passageReach,bestD=float.MaxValue;int bestW=-1;float bestF=0;
        for(int w=0;w<lightWays.Count;w++)
        {
            var (at,run,_,_,_,_)=lightWays[w];
            float whole=run[^1];if(whole<=0)continue;
            for(int k=1;k<at.Length;k++)
            {
                Vector3 a=at[k-1],b=at[k];
                var ab=new Vector2(b.x-a.x,b.z-a.z);var ap=new Vector2(point.x-a.x,point.z-a.z);
                float u=Mathf.Clamp01(Vector2.Dot(ap,ab)/Mathf.Max(1e-5f,ab.sqrMagnitude));
                float dh=(ap-ab*u).magnitude;
                float dy=point.y-Mathf.Lerp(a.y,b.y,u);
                if(dh>reach || dy<-2.5f || dy>7 || dh>=bestD)continue;
                var (_,_,_,_,ea,eb)=lightWays[w];
                bestD=dh;bestW=w;bestF=(ea+Mathf.Lerp(run[k-1],run[k],u))/(whole+ea+eb);
            }
        }
        if(bestW>=0)
        {
            if(Blend(bestW,bestF,ref s)){s.room=-1;return true;}
        }
        if(!Indoors(point)){s.from=s.to="day";s.sky=1;s.room=-1;return true;}
        // Inside the walls but in no room or passage (behind a wall, under a stair): the nearest room.
        int near=-1;float best=float.MaxValue;
        for(int i=0;i<n;i++)
        {
            if(!rooms[i])continue;
            var r=plan.rooms[i];var pt=rooms[i].InverseTransformPoint(point);
            float dx=Mathf.Max(0,Mathf.Abs(pt.x)-r.width/2),dz=Mathf.Max(0,Mathf.Abs(pt.z)-r.length/2),dy=pt.y<-2.5f?-2.5f-pt.y:pt.y>r.height+2?pt.y-r.height-2:0;
            float d=dx*dx+dz*dz+dy*dy*4;
            if(d<best){best=d;near=i;}
        }
        if(near<0)return false;
        Room(near,ref s);return true;
    }
    // For tests: how a point was read (nearest passage in plan and height, nearest room box).
    public string Explain(Vector3 point)
    {
        Refresh();
        float bd=float.MaxValue,by=0;int bw=-1;
        for(int w=0;w<lightWays.Count;w++)
        {
            var (at,_,_,_,_,_)=lightWays[w];
            for(int k=1;k<at.Length;k++)
            {
                Vector3 a=at[k-1],b=at[k];var ab=new Vector2(b.x-a.x,b.z-a.z);var ap=new Vector2(point.x-a.x,point.z-a.z);
                float u=Mathf.Clamp01(Vector2.Dot(ap,ab)/Mathf.Max(1e-5f,ab.sqrMagnitude));float dh=(ap-ab*u).magnitude;
                if(dh<bd){bd=dh;bw=w;by=point.y-Mathf.Lerp(a.y,b.y,u);}
            }
        }
        int near=-1;float best=float.MaxValue;Vector3 local=default;
        for(int i=0;i<Mathf.Min(rooms.Count,plan.rooms.Count);i++)
        {
            if(!rooms[i])continue;var r=plan.rooms[i];var pt=rooms[i].InverseTransformPoint(point);
            float d=new Vector2(Mathf.Max(0,Mathf.Abs(pt.x)-r.width/2),Mathf.Max(0,Mathf.Abs(pt.z)-r.length/2)).magnitude;
            if(d<best){best=d;near=i;local=pt;}
        }
        return $"passage {(bw>=0?$"p{bw} {lightWays[bw].a}-{lightWays[bw].b}":"none")} {bd:F1} m across, {by:F1} m up; room {near} box {best:F1} m away (local {local.x:F1},{local.y:F1},{local.z:F1} of {(near>=0?$"{plan.rooms[near].width}x{plan.rooms[near].length} h{plan.rooms[near].height}":"")}); indoors {Indoors(point)}";
    }
    static float Flat(Vector3 a,Vector3 b){a.y=b.y=0;return Vector3.Distance(a,b);}
    // The light at share f of passage w's blend (its walked length plus the stretch it reaches into each room).
    bool Blend(int w,float share,ref LightSample s)
    {
        var (_,_,a,b,_,_)=lightWays[w];
            if(a<roomLight.Length && b<roomLight.Length)
            {
                var ra=roomLight[a];var rb=roomLight[b];
                // Even along the walked length: each metre of passage darkens the view by the same proportion (EvenDark), so a short
                // passage between a lit ruin and the deep never concentrates it in its middle (seed 11 p6, 22.7 m: SmoothStep
                // put 0.043 of shade in one metre there, a 9.4% darkening of the view; an even shade change still gave 8.6%).
                float f=share;
                float shadeHere=EvenDark(ra.shade,rb.shade,f);
                if(Mathf.Abs(rb.shade-ra.shade)>1e-4f)f=Mathf.Clamp01((shadeHere-ra.shade)/(rb.shade-ra.shade));
                s.from=ra.mood;s.to=rb.mood;s.blend=f;
                s.sky=Mathf.Lerp(ra.sky,rb.sky,f);s.shade=shadeHere;s.depth=Mathf.Lerp(ra.depth,rb.depth,f);
                return true;
            }
        return false;
    }
    void Room(int i,ref LightSample s)
    {
        var r=roomLight[i];
        s.from=s.to=r.mood;s.blend=0;s.room=i;s.sky=r.sky;s.shade=r.shade;s.depth=r.depth;
    }
}
