using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random=System.Random;

[Serializable]
public class KistaPlan
{
    [Serializable]
    public class Port
    {
        public Vector3 floor;
        public float yaw,width=4,clearance=5;
        public string kind="vault",link;
        public bool Accepts(Port other)=>string.IsNullOrEmpty(link) && string.IsNullOrEmpty(other.link) && kind==other.kind &&
            Mathf.Abs(Mathf.DeltaAngle(yaw,other.yaw))>179 && width==other.width && clearance==other.clearance;
    }
    [Serializable]
    public class Room
    {
        public string id,theme;
        // Biome dressing: the depth region this room belongs to and the module chosen from it. Empty where a biome has no architecture key.
        public string region,module;
        // What the room is like inside, apart from its theme: the name of one of the forty room types in KistaRooms; empty for a plain hall.
        public string form;
        // The door index (1 east, 3 west) of the flank the type builds against, or 4 for both; those doors stay shut.
        public int flank=-1;
        public Vector3 center;
        public float width,length,height,yaw,depth;
        public int day;
        public int band;
        // 0 the ruins as walked from the gate; 1 the lower level reached down the Gallery's spiral stair.
        public int level;
        public bool seen,azure;
        public Port[] ports;
        public Vector3 Local(float x,float y,float z)=>center+Quaternion.Euler(0,yaw,0)*new Vector3(x,y,z);
    }
    [Serializable]
    public class Way
    {
        public string id,style;
        public int a,b;
        public bool azure;
        public Vector3[] steps;
    }
    [Serializable]
    public struct Cell
    {
        public Vector3 center,size;
        public float yaw;
        public string id;
        public bool Overlaps(Cell b)
        {
            var delta=b.center-center;
            if(Mathf.Abs(delta.y)*2>=size.y+b.size.y-.02f)return false;
            var x=Quaternion.Euler(0,yaw,0)*Vector3.right;
            var z=Vector3.Cross(x,Vector3.up);
            var u=Quaternion.Euler(0,b.yaw,0)*Vector3.right;
            var v=Vector3.Cross(u,Vector3.up);
            var s=size;
            bool Apart(Vector3 axis)=>2*Mathf.Abs(Vector3.Dot(delta,axis))+.025f>=
                s.x*Mathf.Abs(Vector3.Dot(x,axis))+s.z*Mathf.Abs(Vector3.Dot(z,axis))+
                b.size.x*Mathf.Abs(Vector3.Dot(u,axis))+b.size.z*Mathf.Abs(Vector3.Dot(v,axis));
            return !(Apart(x)||Apart(z)||Apart(u)||Apart(v));
        }
    }
    public int version=3;
    public int descentCount,opportunitySite=-1,placementAttempts;
    public float travel;
    public int seed,day,spine,last=-1,boss=-1,rejected;
    public string destination,expedition;
    public bool defeated,awake;
    public List<Room> rooms=new();
    public List<Way> ways=new();
    public List<Cell> cells=new();
    public KistaPlan(int seed,string id)
    {
        this.seed=seed;destination=id;expedition=Guid.NewGuid().ToString("N");
    }
    public Random Stream(int salt)=>new(unchecked(seed*1900813+day*7211+salt*379));
    // Validate the accepted layout, including deserialized plans, before building geometry.
    public bool ValidLayout(out string fault)
    {
        fault="No entrance or frontier";
        if(rooms.Count==0 || last<0 || last>=rooms.Count || rooms[0].theme!="Gate")return false;
        var links=new HashSet<string>();
        var ends=new Dictionary<string,(string a,string b)>();
        var adjacent=new List<int>[rooms.Count];
        for(int i=0;i<rooms.Count;i++)adjacent[i]=new();
        foreach(var w in ways)
        {
            fault="Invalid passage "+w.id;
            if(!links.Add(w.id) || w.a<0 || w.b<0 || w.a>=rooms.Count || w.b>=rooms.Count ||
               w.a==w.b || w.steps.Length<2)return false;
            var a=Array.Find(rooms[w.a].ports,p=>p.link==w.id);
            var b=Array.Find(rooms[w.b].ports,p=>p.link==w.id);
            if(a==null || b==null || a.width!=b.width || a.kind!=b.kind || Mathf.Min(a.clearance,b.clearance)<3 ||
               Mathf.Abs(Mathf.DeltaAngle(a.yaw,b.yaw+180))>MaxTurn+.5f ||
               Vector3.Distance(a.floor,w.steps[0])>.01f || Vector3.Distance(b.floor,w.steps[^1])>.01f)return false;
            for(int j=1;j<w.steps.Length;j++)
            {
                var d=w.steps[j]-w.steps[j-1];
                float run=new Vector2(d.x,d.z).magnitude;
                if(!float.IsFinite(d.sqrMagnitude) || run<=.01f || Mathf.Abs(d.y)>run*.42f+.002f)return false;
            }
            ends[w.id]=(rooms[w.a].id,rooms[w.b].id);
            adjacent[w.a].Add(w.b);adjacent[w.b].Add(w.a);
        }
        var seen=new HashSet<int>{0};
        var queue=new Queue<int>();
        queue.Enqueue(0);
        while(queue.Count>0)
            foreach(int next in adjacent[queue.Dequeue()])if(seen.Add(next))queue.Enqueue(next);
        // A passage touches the two rooms it joins.
        bool Joined(string x,string y)=>ends.TryGetValue(x,out var e) && (e.a==y || e.b==y) || ends.TryGetValue(y,out e) && (e.a==x || e.b==x);
        fault="Disconnected room";
        if(seen.Count!=rooms.Count)return false;
        for(int i=0;i<cells.Count;i++)
            for(int j=0;j<i;j++)
                if(cells[i].id!=cells[j].id && !Joined(cells[i].id,cells[j].id) && cells[i].Overlaps(cells[j]))
                {fault="Occupied volume "+cells[i].id+" intersects "+cells[j].id;return false;}
        fault=null;
        return true;
    }
    static readonly string[] Themes={"Guard","Cloister","Prison","Shrine","Barracks","Ossuary","Gallery","Chapel","Den","Treasury"};
    int Add(string theme,Vector3 center,float width,float length,float height,float depth,float yaw=0,bool azure=false)
    {
        var r=new Room{id="r"+rooms.Count,theme=theme,center=center,width=width,length=length,height=height,
            depth=depth,yaw=yaw,day=day,azure=azure,ports=new Port[4]};
        float below=theme=="Gallery"?4:0;
        var cell=new Cell{center=center+Vector3.up*((height-below)*.5f),size=new(width,height+below,length),yaw=yaw,id=r.id};
        foreach(var c in cells)if(cell.Overlaps(c)){rejected++;return -1;}
        for(int i=0;i<4;i++)
        {
            var rot=yaw+i*90;
            r.ports[i]=new Port{yaw=rot,floor=center+Quaternion.Euler(0,rot,0)*Vector3.forward*((i%2==0?length:width)*.5f)};
        }
        rooms.Add(r);cells.Add(cell);return rooms.Count-1;
    }
    // The most a passage may turn between the door it leaves and the door it reaches.
    public const float MaxTurn=55;
    static Vector3 Fwd(float yaw)=>Quaternion.Euler(0,yaw,0)*Vector3.forward;
    // A passage leaves one door straight out and arrives square to the other, curving in between. The two doors need
    // not face each other exactly, so rooms can stand at their own angles.
    bool Link(int a,int from,int b,int to,float bow=0,bool bridge=false)
    {
        if(a<0 || b<0)return false;
        var p=rooms[a].ports[from];var q=rooms[b].ports[to];
        if(!string.IsNullOrEmpty(p.link) || !string.IsNullOrEmpty(q.link) || p.kind!=q.kind || p.width!=q.width || p.clearance!=q.clearance)return false;
        float turn=Mathf.DeltaAngle(p.yaw,q.yaw+180);
        if(Mathf.Abs(turn)>MaxTurn)return false;
        var dir=Fwd(p.yaw);var arrive=Fwd(q.yaw+180);
        var chord=Vector3.ProjectOnPlane(q.floor-p.floor,Vector3.up);
        float span=chord.magnitude;
        if(span<6 || Mathf.Abs(q.floor.y-p.floor.y)>span*.42f)return false;
        // The far door must lie ahead of the near one, and the near one behind the far one.
        if(Vector3.Dot(chord,dir)<span*.55f || Vector3.Dot(chord,arrive)<span*.55f)return false;
        var side=Vector3.Cross(Vector3.up,chord/span);
        float lateral=Mathf.Abs(Vector3.Dot(chord,Vector3.Cross(Vector3.up,dir)));
        int n=Mathf.Max(4,Mathf.CeilToInt(span/3)+1);
        // A passage that already turns or sidesteps needs no extra bow; only a straight run is given one.
        bool straight=Mathf.Abs(turn)<8 && lateral<1.5f;
        if(!straight)bow=0;
        var w=new Way{id="p"+ways.Count,a=a,b=b,azure=rooms[b].azure,steps=new Vector3[n+1],
            style=p.floor.y!=q.floor.y?(ways.Count%3==0?"Grade":"Stairs"):bridge?"Bridge":bow==0 && straight && lateral<.5f?"Arcade":"Bend"};
        var batch=new List<Cell>();
        string roomA=rooms[a].id,roomB=rooms[b].id;
        // It steps straight out of one door and straight into the other, and curves only between those two short
        // lengths, so its walls and floor meet each room square.
        const float Stub=1.6f;
        Vector3 p1=p.floor+dir*Stub,q1=q.floor-arrive*Stub;
        float reach=Vector3.ProjectOnPlane(q1-p1,Vector3.up).magnitude;
        Vector3 m0=dir*reach,m1=arrive*reach;
        w.steps[0]=p.floor;w.steps[n]=q.floor;
        for(int i=1;i<n;i++)
        {
            float t=(float)(i-1)/(n-2),t2=t*t,t3=t2*t;
            w.steps[i]=(2*t3-3*t2+1)*p1+(t3-2*t2+t)*m0+(-2*t3+3*t2)*q1+(t3-t2)*m1+side*bow*Mathf.Pow(Mathf.Sin(Mathf.PI*t),2);
        }
        // Height falls evenly along the walked length, so no stretch is steeper than the rest.
        float walked=0,whole=0;
        for(int i=1;i<=n;i++)whole+=Vector3.ProjectOnPlane(w.steps[i]-w.steps[i-1],Vector3.up).magnitude;
        for(int i=1;i<=n;i++)
        {
            var point=w.steps[i];var prev=w.steps[i-1];
            var flat=Vector3.ProjectOnPlane(point-prev,Vector3.up);
            walked+=flat.magnitude;
            point.y=i==n?q.floor.y:Mathf.Lerp(p.floor.y,q.floor.y,walked/whole);
            w.steps[i]=point;
            if(flat.magnitude<.5f || Mathf.Abs(point.y-prev.y)>flat.magnitude*.42f+.001f){rejected++;return false;}
            // No joint may turn so sharply that the walls would pinch the way through.
            if(i>1 && Vector3.Angle(flat,Vector3.ProjectOnPlane(prev-w.steps[i-2],Vector3.up))>24){rejected++;return false;}
            // Each length is bounded square to its own heading, side walls included.
            var cell=new Cell{id=w.id,center=(point+prev)*.5f+Vector3.up*3,
                size=new(6.6f,6+Mathf.Abs(point.y-prev.y),flat.magnitude+.2f),yaw=Mathf.Atan2(flat.x,flat.z)*Mathf.Rad2Deg};
            // Where it meets its own two rooms it may touch them; everywhere else it must keep clear of everything.
            bool mouth=i<=2 || i>=n-1;
            foreach(var old in cells)
                if(!(mouth && (old.id==roomA || old.id==roomB)) && cell.Overlaps(old)){rejected++;return false;}
            batch.Add(cell);
        }
        ways.Add(w);cells.AddRange(batch);p.link=q.link=w.id;return true;
    }
    // How far the main route may swing from the way in, so it wanders without ever doubling back on itself.
    const float Reach=100;
    // The free door of a room that best faces a direction, or -1 when none does.
    int Toward(int room,Vector3 dir)
    {
        dir=Vector3.ProjectOnPlane(dir,Vector3.up).normalized;
        int best=-1;float most=.6f;
        for(int i=0;i<4;i++)
        {
            var port=rooms[room].ports[i];
            float facing=Vector3.Dot(Fwd(port.yaw),dir);
            if(string.IsNullOrEmpty(port.link) && facing>most){most=facing;best=i;}
        }
        return best;
    }
    void Undo(int rc,int wc,int cc)
    {
        for(int j=wc;j<ways.Count;j++)
            foreach(var r in rooms)foreach(var port in r.ports)if(port.link==ways[j].id)port.link=null;
        rooms.RemoveRange(rc,rooms.Count-rc);ways.RemoveRange(wc,ways.Count-wc);cells.RemoveRange(cc,cells.Count-cc);
    }
    // ---- The lower level (R41.16) --------------------------------------------------------------------------------------
    // The Gallery's spiral stair (KistaArchitecture.Undercroft) goes down UndercroftDepth to a square; a tunnel leaves it
    // under the Gallery's floor and comes out through the Gallery's east wall (its door kept for this), where a long stair
    // passage goes on down to a lower level of rooms of its own: a landing hall and the rooms off it, below the ruins.
    public const float UndercroftDepth=3.6f,UndercroftTunnelZ=6f;
    public const string StairPort="stair";
    static readonly string[] LowerThemes={"Prison","Ossuary","Den","Barracks","Guard"};
    // Every Gallery has its spiral stair, so every Gallery gets somewhere for it to go: each one laid out today (day 1, or
    // grown on day 2 or 3) first tries a lower level of its own (a landing hall and rooms off it); where there is no room
    // for one, its stair passage goes down to a free door of a lower level already there (a shared level, reached by more
    // than one stair). A Gallery whose stair can reach neither is built as a Cloister instead (no spiral, no closed square).
    [NonSerialized] public List<string> descentLog=new();
    void Descent()
    {
        int k=0;
        for(int g=0;g<rooms.Count;g++)
        {
            if(rooms[g].theme!="Gallery" || rooms[g].day!=day || rooms[g].level>0)continue;
            var gal=rooms[g];
            // The first Gallery of the first day keeps the stream it always had (its lower level is unchanged for a seed).
            var pick=Stream(11+k*131);k++;
            string how=Descend(g,pick);
            if(how==null)
            {
                gal.theme="Cloister";
                how="none: built as a Cloister";
            }
            (descentLog??=new()).Add($"day {day} {gal.id}: {how}");
        }
    }
    string Descend(int g,Random pick)
    {
        var gal=rooms[g];var port=gal.ports[1];
        if(!string.IsNullOrEmpty(port.link))return null;
        if(gal.width*.5f<11 || gal.length*.5f<UndercroftTunnelZ+2.6f)return null;
        var oldFloor=port.floor;string oldKind=port.kind;
        port.floor=gal.Local(gal.width*.5f,-UndercroftDepth,UndercroftTunnelZ);port.kind=StairPort;
        float deep=Mathf.Clamp(gal.depth+.35f,.62f,1);int band=Mathf.Clamp(gal.band+1,2,5);
        // The first nine sites in the order they always had (a seed keeps its lower level), then farther and deeper ones.
        var sites=new List<(float drop,float gap)>();
        foreach(float drop in new[]{11f,12.5f,9.5f})foreach(float gap in new[]{32f,38f,44f})sites.Add((drop,gap));
        foreach(float drop in new[]{11f,14f,9.5f})foreach(float gap in new[]{26f,50f,58f})sites.Add((drop,gap));
        foreach(var (drop,gap) in sites)foreach(float swing in new[]{0f,-25,25,-45,45})
        {
            int rc=rooms.Count,wc=ways.Count,cc=cells.Count;
            float yaw=Mathf.DeltaAngle(0,port.yaw+swing);
            float w=18+2*pick.Next(3),l=18+2*pick.Next(3);
            var pos=port.floor+Fwd(port.yaw+swing*.5f)*gap+Fwd(yaw)*(l*.5f)+Vector3.down*drop;
            int hall=Add(LowerThemes[pick.Next(LowerThemes.Length)],pos,w,l,9,deep,yaw);
            if(hall<0 || !Roomy()){Undo(rc,wc,cc);continue;}
            rooms[hall].ports[2].kind=StairPort;
            if(!Link(g,1,hall,2)){Undo(rc,wc,cc);continue;}
            ways[^1].style="Stairs";
            // Rooms off the landing hall, on the same level or a little further down.
            int more=0;
            foreach(int door in new[]{0,1,3}.OrderBy(_=>pick.Next()))
                if(more<2 && LowerRoom(hall,door,deep,pick)>=0)more++;
            if(more==0){Undo(rc,wc,cc);continue;}
            for(int i=rc;i<rooms.Count;i++){rooms[i].day=day;rooms[i].level=1;rooms[i].band=band;rooms[i].depth=deep;}
            return $"own lower level {rooms[hall].id} (+{rooms.Count-rc-1} rooms)";
        }
        // A shared level: the stair passage goes down to a free door of a lower room laid out today (a room of an earlier
        // day is already built, its wall whole where a new door would be: KistaWorld builds only the new rooms).
        for(int r=0;r<rooms.Count;r++)
        {
            if(rooms[r].level<=0 || rooms[r].day!=day)continue;
            for(int d=0;d<rooms[r].ports.Length;d++)
            {
                var q=rooms[r].ports[d];
                if(!string.IsNullOrEmpty(q.link) || q.floor.y>port.floor.y-3)continue;
                int wc=ways.Count;string kind=q.kind;q.kind=StairPort;
                if(Link(g,1,r,d)){ways[^1].style="Stairs";return $"shared lower level through {rooms[r].id} door {d}";}
                q.kind=kind;
                for(int j=wc;j<ways.Count;j++)foreach(var x in rooms)foreach(var pp in x.ports)if(pp.link==ways[j].id)pp.link=null;
                if(ways.Count>wc)ways.RemoveRange(wc,ways.Count-wc);
            }
        }
        port.floor=oldFloor;port.kind=oldKind;
        return null;
    }
    // A lower room keeps 2.5 m clear above its roof (an upper room's pit or basin sinks below its floor): the cell just
    // added is raised to cover that, and must still touch nothing.
    bool Roomy()
    {
        var c=cells[^1];c.center.y+=1.25f;c.size.y+=2.5f;
        for(int i=0;i<cells.Count-1;i++)if(cells[i].Overlaps(c)){rejected++;return false;}
        cells[^1]=c;return true;
    }
    int LowerRoom(int from,int door,float deep,Random pick)
    {
        int rc=rooms.Count,wc=ways.Count,cc=cells.Count;
        var gate=rooms[from].ports[door];
        if(!string.IsNullOrEmpty(gate.link))return -1;
        foreach(float skew in new[]{0f,-20,20})
        {
            var away=Fwd(gate.yaw+skew*.5f);
            int turn=pick.Next(4);
            float ww=16+2*pick.Next(4),wl=16+2*pick.Next(4);
            float half=(turn%2==0?wl:ww)*.5f;
            var pos=gate.floor+away*(13+pick.Next(0,8))+Fwd(gate.yaw+skew)*half+Vector3.down*(pick.Next(2)*2);
            int room=Add(LowerThemes[pick.Next(LowerThemes.Length)],pos,ww,wl,8,deep,Mathf.DeltaAngle(0,gate.yaw+skew+turn*90));
            if(room>=0 && Roomy() && Link(from,door,room,(6-turn)%4))return room;
            Undo(rc,wc,cc);
        }
        return -1;
    }
    // force: -1 natural, 0 never, 1..3 exact day, 4 simulate a blocked throne.
    public void Extend(GenerationProfile profile,int force=-1,BiomeDefinition biome=null)
    {
        if(day>=3)return;
        int first=rooms.Count;
        Layout(profile,force);
        Dress(biome,first);
        Shape(biome,first);
    }
    // Structure stays in 'theme' (Gate, Gallery, Treasury, Vigil, Throne ...); what a biome builds there is 'module'.
    // Its own stream, run after layout, so dressing never moves a room.
    void Dress(BiomeDefinition biome,int first)
    {
        if(!biome || string.IsNullOrEmpty(biome.architecture))return;
        var pick=Stream(7);
        for(int i=first;i<rooms.Count;i++)
        {
            var r=rooms[i];
            // The boss arena and its approach always come from the deepest region, at whatever depth the site was found.
            bool court=r.theme=="Throne" || r.theme=="Vigil";
            var region=court && biome.regions.Length>0?biome.regions[^1]:biome.Region(r.band);
            if(region==null || region.themes==null || region.themes.Length==0)continue;
            r.region=region.id;
            int n=region.themes.Length;
            // The entrance is the first module of the first region. The arena and approach are the last two
            // of the deepest region, and ordinary rooms of that region never take those two.
            bool deepest=region==biome.regions[^1] && n>2;
            r.module=i==0?region.themes[0]:r.theme=="Throne"?region.themes[n-1]:r.theme=="Vigil"?region.themes[Mathf.Max(0,n-2)]:
                region.themes[pick.Next(deepest?n-2:n)];
            // In the cathedral no two rooms side by side are the same, as far as it can be helped: a few more draws where they would be.
            if(destination==CathedralPlan.Id && i>0 && !court)for(int again=0;again<6;again++)
            {
                bool twin=false;foreach(var w in ways)if((w.a==i || w.b==i) && rooms[w.a==i?w.b:w.a].module==r.module)twin=true;
                if(!twin)break;r.module=region.themes[pick.Next(deepest?n-2:n)];
            }
        }
    }
    // Rooms differ inside as well as in size. Its own stream, run after layout, so shaping never moves a room.
    // A biome with its own architecture furnishes its rooms by module and keeps them plain here.
    void Shape(BiomeDefinition biome,int first)
    {
        bool own=biome && !string.IsNullOrEmpty(biome.architecture);
        for(int i=first;i<rooms.Count;i++)
        {
            var r=rooms[i];
            if(own || i==0 || r.azure || r.theme=="Gate")continue;
            var mould=Stream(900+i);
            int east=string.IsNullOrEmpty(r.ports[1].link)?1:0,west=string.IsNullOrEmpty(r.ports[3].link)?1:0;
            // Every type of the room's theme that fits it: wide enough, and with the flank walls it needs free.
            var fit=KistaRooms.For(r.theme).Where(k=>k.flanks<=east+west && r.width>=k.minWidth).ToList();
            if(fit.Count==0)continue;
            int lot=mould.Next(fit.Sum(k=>k.weight));
            var kind=fit[0];
            foreach(var k in fit){kind=k;lot-=k.weight;if(lot<0)break;}
            r.form=kind.name;
            int pick=mould.Next(2)==0?1:3;
            if(!string.IsNullOrEmpty(r.ports[pick].link))pick=4-pick;
            r.flank=kind.flanks==2?4:kind.flanks==1?pick:-1;
        }
    }
    void Layout(GenerationProfile profile,int force)
    {
        day++;
        int count=Mathf.Max(2,Mathf.RoundToInt(profile.spine*profile.additions[day-1]));
        var rng=Stream(1);var side=Stream(2);
        var terrain=Stream(4);
        var turns=Stream(5);
        // Its own stream, so choosing a flank leaves every other roll for a seed where it was.
        var flank=Stream(6);
        var wander=Stream(8);
        int priorWest=-1,priorEast=-1;
        var candidates=new List<int>();
        // Every expedition has a temperament of its own, fixed by its seed: which way its route leans, how freely it
        // branches, how grand its rooms run and which halls come first.
        var nature=new Random(unchecked(seed*48271+977));
        float lean=(float)(nature.NextDouble()*2-1)*16;
        float branching=.25f+(float)nature.NextDouble()*.45f;
        float grandeur=(float)nature.NextDouble();
        var opening=(string[])Themes.Clone();
        for(int i=opening.Length-1;i>0;i--){int j=nature.Next(i+1);(opening[i],opening[j])=(opening[j],opening[i]);}
        // The shaft gallery always stands among the first four halls, wherever the shuffle put it.
        int shaft=Array.IndexOf(opening,"Gallery");
        if(shaft>=4){int j=nature.Next(4);(opening[shaft],opening[j])=(opening[j],opening[shaft]);}
        bool climbed=false;
        // A side room off one door of a room, at its own angle and size. Returns -1 when there is no space for it.
        int Wing(int from,int door,string role,float deep,int band)
        {
            int rc=rooms.Count,wc=ways.Count,cc=cells.Count;
            var gate=rooms[from].ports[door];
            if(!string.IsNullOrEmpty(gate.link))return -1;
            float skew=side.Next(-30,31);
            var away=Fwd(gate.yaw+skew*.5f);
            int turn=turns.Next(4);
            float ww=16+2*side.Next(4),wl=16+2*side.Next(4);
            float half=(turn%2==0?wl:ww)*.5f;
            var pos=gate.floor+away*(12+side.Next(0,10))+Fwd(gate.yaw+skew)*half+Vector3.up*(side.Next(-1,2)*2);
            role??=Themes[side.Next(Themes.Length)];
            int wing=Add(role=="Gallery"?"Cloister":role,pos,ww,wl,8,deep,Mathf.DeltaAngle(0,gate.yaw+skew+turn*90));
            // Whichever of the wing's doors faces back takes the passage.
            if(wing<0 || !Link(from,door,wing,(6-turn)%4)){Undo(rc,wc,cc);return -1;}
            rooms[wing].band=band;
            return wing;
        }
        for(int i=0;i<count;i++)
        {
            float floor=last<0?0:rooms[last].center.y;
            float rise=0;
            if(spine==1)rise=-terrain.Next(4,7);
            else if(spine>1)
            {
                // Mostly down, sometimes level, sometimes back up: never two climbs running, and never back to the surface.
                int slope=terrain.Next(8);
                rise=slope<2?(terrain.Next(2)==0?0:-3):slope<6 || climbed || floor+4>-3?-terrain.Next(4,7):terrain.Next(2,5);
            }
            climbed=rise>0;
            string before=last<0?null:rooms[last].theme;
            string theme=spine==0?"Gate":spine<=4?opening[spine-1]:Themes[rng.Next(Themes.Length)];
            // No hall repeats the one before it.
            if(spine>4 && theme==before)theme=Themes[(Array.IndexOf(Themes,theme)+1+rng.Next(Themes.Length-1))%Themes.Length];
            // Rooms run from close chambers to great halls, and a grand expedition runs larger throughout.
            int swell=grandeur>.7f?2:grandeur<.3f?-1:0;
            float w=16+2*Mathf.Clamp(rng.Next(6)+swell,0,7),l=18+2*Mathf.Clamp(rng.Next(5)+swell,0,6);
            bool great=spine>4 && theme!="Gallery" && rng.Next(7)==0;
            if(great){w+=8;l+=6;}
            // Reserve the full east approach beyond the shaft parapet at x = 10.45 m.
            if(theme=="Gallery"){w=30;l=Mathf.Clamp(l,18,24);}
            float depth=Mathf.Clamp01((float)spine/Mathf.Max(1,profile.spine-1));
            int main=-1;
            for(int k=0;k<12;k++)
            {
                int rc=rooms.Count,wc=ways.Count,cc=cells.Count;
                var pos=Vector3.zero;float yaw=0;
                if(last>=0)
                {
                    // The route wanders: each room turns away from the last and drifts to one side, leaning the way
                    // this expedition leans. Retries turn less, and the last two run straight on.
                    var door=rooms[last].ports[0];
                    float swing=k>=10?0:Mathf.Clamp(lean*(k<6?1:.5f)+(float)(wander.NextDouble()*2-1)*(k<6?40:25),-50,50);
                    yaw=Mathf.Clamp(Mathf.DeltaAngle(0,door.yaw+swing),-Reach,Reach);
                    float turned=Mathf.DeltaAngle(door.yaw,yaw);
                    var along=Fwd(door.yaw+turned*.5f);
                    float drift=k>=10?0:wander.Next(-4,5);
                    float gap=16+2*rng.Next(4)+(k==11?8:0);
                    pos=door.floor+along*gap+Vector3.Cross(Vector3.up,along)*drift+Vector3.up*rise+Fwd(yaw)*(l*.5f);
                }
                // Ceilings differ by what the room is: chapels and shrines soar, dens and cells stay low.
                float tall=(theme=="Gallery"?13:theme=="Chapel"?14:theme=="Shrine"?12:theme=="Ossuary"?11:depth>.5f?10:8)+(great?4:0);
                main=Add(theme,pos,w,l,tall,depth,yaw);
                // A straight, level run is bowed to one side or spans a bridge; everything else curves by its own doors.
                float bow=(spine%2==0?1:-1)*(1.8f+spine*37%5*.4f);
                if(main>=0 && (last<0 || Link(last,0,main,2,bow,rise==0 && spine%2==0)))break;
                Undo(rc,wc,cc);main=-1;
            }
            if(main<0)throw new InvalidOperationException("No valid spine at "+spine);
            var room=rooms[main];
            if(last>=0)travel+=Vector3.Distance(room.center,rooms[last].center);
            if(rise<=-2)descentCount++;
            float below=Mathf.Max(0,-room.center.y);
            // A short path to a deep basement must not qualify as the end of an expedition.
            depth=room.depth=Mathf.Clamp01(.4f*Mathf.Clamp01(spine/10f)+.22f*Mathf.Clamp01(travel/400f)+
                .18f*Mathf.Clamp01(descentCount/6f)+.2f*Mathf.Clamp01(below/24f));
            room.band=spine==0?0:spine<4 || below<4 || travel<120?1:
                depth<=.45f?2:depth<.63f?3:depth<.83f?4:5;
            // A climb never returns the route to a shallower band.
            if(last>=0)room.band=Mathf.Max(room.band,rooms[last].band);
            last=main;spine++;
            if(room.band>=2)candidates.Add(main);
            if(i>0 && (i<=2 || side.NextDouble()<branching || i==count-1))
            {
                // Wings open off either flank. The Gallery keeps its east side for the shaft approach.
                bool east=flank.NextDouble()<.5 && theme!="Gallery";
                int wing=Wing(main,east?1:3,i%2==0?"Treasury":null,depth,room.band);
                if(wing>=0)
                {
                    int prior=east?priorEast:priorWest;
                    if(prior>=0)
                    {
                        // Neighbouring wings on one flank join by a bridge where their doors line up, closing a loop.
                        var across=rooms[wing].center-rooms[prior].center;
                        int pa=Toward(prior,across),pb=Toward(wing,-across);
                        if(across.magnitude<60 && pa>=0 && pb>=0)Link(prior,pa,wing,pb,2,true);
                    }
                    if(east)priorEast=wing;else priorWest=wing;
                    // A wing sometimes leads on to a further room, so not every side door is a dead end.
                    if(side.NextDouble()<branching*.7f)
                    {
                        int far=Toward(wing,rooms[wing].center-room.center);
                        if(far>=0)Wing(wing,far,null,depth,room.band);
                    }
                }
                // Now and then the opposite flank opens as well.
                if(theme!="Gallery" && side.NextDouble()<branching*.4f)
                {
                    int other=Wing(main,east?3:1,null,depth,room.band);
                    if(other>=0){if(east)priorWest=other;else priorEast=other;}
                }
            }
        }
        // The Drowned Cathedral uses only rooms of its own, so Kista's stair gallery is never one of them.
        if(CathedralPlan.Here(this))foreach(var r in rooms)if(r.theme=="Gallery")r.theme="Cloister";
        Descent();
        placementAttempts=0;opportunitySite=-1;
        if(boss>=0 || defeated || candidates.Count==0)return;
        var roll=Stream(3);
        // A single weighted site lottery followed by one probability check, not a roll per room.
        int Weight(int i)=>rooms[i].band*rooms[i].band;
        int total=0;
        foreach(int i in candidates)total+=Weight(i);
        int ticket=roll.Next(total);
        foreach(int i in candidates)if((ticket-=Weight(i))<0){opportunitySite=i;break;}
        int band=rooms[opportunitySite].band;
        if(!(force==day || force==4 || force<0 && roll.NextDouble()<profile.Chance(band)*ExpeditionModifiers.Live.royal))return;
        // Sites of the chosen band come first. A forced throne may fall back to any other buried site, deepest first.
        var others=candidates.FindAll(i=>rooms[i].band!=band);
        candidates.RemoveAll(i=>rooms[i].band!=band);
        candidates.Remove(opportunitySite);
        candidates.Insert(0,opportunitySite);
        if(force==day){others.Sort((x,y)=>rooms[y].band.CompareTo(rooms[x].band));candidates.AddRange(others);}
        // The hall opens off either flank of its site, straight out or swung to one side, wherever it finds room.
        foreach(var site in candidates)foreach(int flip in new[]{1,-1})foreach(float swing in new[]{0f,-30,30})
        {
            int port=flip>0?1:3;
            var gate=rooms[site].ports[port];
            if(!string.IsNullOrEmpty(gate.link) || rooms[site].flank==port || rooms[site].flank==4)continue;
            placementAttempts++;
            int rc=rooms.Count,wc=ways.Count,cc=cells.Count;
            float yaw=Mathf.DeltaAngle(0,gate.yaw+swing);
            // The approach curves to the vigil hall's door; hall and throne then stand in one line.
            var door=gate.floor+Fwd(gate.yaw+swing*.5f)*21-Vector3.up*6;
            var hall=Add("Vigil",door+Fwd(yaw)*9,16,18,13,1,yaw,true);
            var throne=Add("Throne",door+Fwd(yaw)*72-Vector3.up*6,40,60,24,1,yaw,true);
            if(Link(site,port,hall,2) && Link(hall,0,throne,2) && force!=4)
            {
                rooms[hall].band=rooms[throne].band=rooms[site].band;
                boss=throne;return;
            }
            Undo(rc,wc,cc);
        }
    }
}
