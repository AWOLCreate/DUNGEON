using UnityEngine;

public sealed partial class KistaWorld
{
    public void Gatehouse(Vector3 at)
    {
        var facade=new GameObject("The Processional Gate").transform;
        facade.SetParent(transform.parent,false);facade.position=at;group=facade;
        Piece("Rib",Vector3.zero,0,1.18f,1.24f,1.7f);
        Piece("Seal",new(0,0,.26f),0,1.17f,1.25f);
        foreach(int s in new[]{-1,1})
        {
            for(int j=0;j<3;j++)
            {
                var spot=new Vector3(s*(4.45f+j*4),0,j*.62f);
                Piece("Moss",spot,-s*8,1.06f,1.6f-j*.38f,2);
                Piece("Vines",spot-Vector3.forward,-s*8,1,1.6f-j*.38f);
                Piece("Talus",spot-Vector3.forward*1.8f,0,1.35f,1.6f);
                Piece("Sedge",spot-Vector3.forward*2.9f,0,1.68f,1.5f,2);
                Box(spot+Vector3.up*2,new(4,4,1.2f),-s*8);
            }
            Piece("Pier",new(s*3.36f,0,-.46f),0,1.24f,1.4f,1.2f);
            Piece("Saint",new(s*5.1f,0,-2.8f),180+s*21,1,1.4f);
            Fire(new(s*2.65f,0,-2.6f),0);
        }
    }
    void Floor(float width,float length,float y,float x,float z,bool deep)
    {
        int nx=Mathf.CeilToInt(width/5),nz=Mathf.CeilToInt(length/5);
        float dx=width/nx,dz=length/nz;
        for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
            Piece(deep?"Crypt":"Flags",new(x-width/2+dx*(i+.5f),y,z-length/2+dz*(j+.5f)),0,dx/4,1,dz/4);
        Box(new(x,y-.15f,z),new(width,.3f,length));
    }
    // Where a roofed hall's ceiling has fallen in: the roofed halls of the outer ruins on the entrance level (plan depth
    // 0.3 to 0.45: the intermediate halls), one breach each, well clear of the walls. Room-local centre at ceiling height
    // and half-size. The same for every day of the plan (a room's roof does not move overnight).
    public static bool RoofBreach(KistaPlan plan,int index,bool own,out Vector3 centre,out Vector2 half)
    {
        centre=default;half=default;
        if(plan==null || index<0 || index>=plan.rooms.Count || own || index==plan.boss)return false;
        var r=plan.rooms[index];
        if(r.depth<.3f || r.depth>.45f || r.level!=0 || r.theme=="Throne" || r.theme=="Gallery" || r.width<12 || r.length<12)return false;
        var rng=new System.Random(unchecked(plan.seed*7919+index*104729+17));
        half=new Vector2(1.5f+(float)rng.NextDouble()*1.1f,1.4f+(float)rng.NextDouble()*1.2f);
        float rx=r.width/2-half.x-3.5f,rz=r.length/2-half.y-3.5f;
        centre=new Vector3(((float)rng.NextDouble()*2-1)*rx,r.height+.25f,((float)rng.NextDouble()*2-1)*rz);
        return true;
    }
    void Build(KistaPlan.Room r,int index)
    {
        var rng=plan.Stream(1200+index);
        // A biome with its own architecture key is underground throughout: no roofless courts, and its walls follow the room's module.
        bool own=!string.IsNullOrEmpty(biome.architecture);
        bool court=!own && r.depth<.3f,deep=r.depth>.45f,royal=r.azure,throne=r.theme=="Throne";
        float x=r.width/2,z=r.length/2,h=r.height;
        int hue=royal?2:own?(r.band>=4?1:0):deep?1:0;
        bool seam=own && (r.module=="Seam" || r.module=="CrystalSeam"),damp=own && (r.module=="Grotto" || r.module=="Cavern");
        // The Last Sovereign's hall is a work of its own (ThroneHall).
        if(throne && !own && ThroneHallKit.Live){GrandHall(r);return;}
        // The room's type (KistaRooms) decides its floor plan and its furniture. A room without one is a plain hall.
        var kind=own || throne?null:KistaRooms.Of(r.form);
        string lay=kind?.plan??"Hall",dress=kind?.dress??(!own && r.theme=="Gate"?"Lair":"None");
        bool cavern=lay=="Rock";
        var wall=own?(seam?"Moss":r.band>=2?"Vault":"Court"):cavern?"Moss":deep?"Vault":court?"Moss":"Court";
        bool descent=r.theme=="Gallery" && r.ports.Length>1 && r.ports[1].kind==KistaPlan.StairPort && !string.IsNullOrEmpty(r.ports[1].link);
        bool cathedral=own && CathedralPlan.Here(plan);   // its rooms lay their own floors and furniture (CathedralBuilder)
        if(cathedral){}
        else if(r.theme=="Gallery")Undercroft(x,z,deep,descent,hue);
        else if(lay=="Pit" || lay=="Garden")Pit(x,z,deep,wall,kind.pit,kind.minWidth>0);
        else if(lay=="Basin")Basin(x,z,deep,kind.pit);
        else Floor(r.width,r.length,0,0,0,deep);
        // The roof. A hall of the outer ruins that still has one has lost part of it (section 25: the damaged ceiling
        // daylight falls through): the slab is laid in four round the breach.
        if(!court && RoofBreach(plan,index,own,out var breach,out var breachHalf))
        {
            float x0=breach.x-breachHalf.x,x1=breach.x+breachHalf.x,z0=breach.z-breachHalf.y,z1=breach.z+breachHalf.y,roofY=h+.25f;
            Piece("Crypt",new((x0-x)/2,roofY,0),0,(x0+x)/4,1,z/2);
            Piece("Crypt",new((x1+x)/2,roofY,0),0,(x-x1)/4,1,z/2);
            Piece("Crypt",new(breach.x,roofY,(z0-z)/2),0,breachHalf.x/2,1,(z0+z)/4);
            Piece("Crypt",new(breach.x,roofY,(z1+z)/2),0,breachHalf.x/2,1,(z-z1)/4);
        }
        else if(!court)Piece("Crypt",new(0,h+.25f,0),0,x/2,1,z/2);
        for(int i=0;i<4;i++)
        {
            float angle=90*i,span=i%2==0?x:z,dist=i%2==0?z:x;
            var rot=Quaternion.Euler(0,angle,0);
            Vector3 At(float u,float y,float v=0)=>rot*new Vector3(u,y,dist+v);
            bool seal=index==plan.last && i==0 && plan.day<3;
            // The Gallery's stair door is reached from below (the tunnel off the spiral's foot): its wall stays whole.
            bool opening=!string.IsNullOrEmpty(r.ports[i].link) && !(r.theme=="Gallery" && r.ports[i].kind==KistaPlan.StairPort) || seal || index==0 && i==2;
            float gap=opening?(throne?4:2.3f):0;
            for(int sign=-1;sign<=1;sign+=2)
            {
                float len=span-gap;
                int parts=Mathf.CeilToInt(len/4.6f);
                float step=len/parts;
                for(int j=0;j<parts;j++)
                {
                    float u=sign*(gap+(j+.5f)*step);
                    float top=court?4.1f+(float)rng.NextDouble()*3:h;
                    int rows=Mathf.CeilToInt(top/6);
                    for(int k=0;k<rows;k++)Piece(wall,At(u,k*top/rows),angle,step/4,top/(5*rows));
                    if(!deep && rng.NextDouble()<(own?.2:.82))Piece("Vines",At(u,0,-.47f),angle,step/4,Mathf.Min(1.3f,top/5));
                    // Nothing grows on the thin floor over the tunnel to the lower level (it may give way: TrapDirector.FalseFloor).
                    var reed=At(u,0,-1.15f);
                    bool overTunnel=descent && reed.x>5.4f && reed.z>KistaPlan.UndercroftTunnelZ-TunnelSouth-1.6f && reed.z<KistaPlan.UndercroftTunnelZ+TunnelNorth+1.6f;
                    if((court || damp || !own && r.theme=="Den") && !overTunnel)
                    {
                        Piece("Sedge",At(u,.01f,-1.15f),angle,1.65f,1.4f,1);
                        if(j==parts-1)Piece("Talus",At(u,0,-1.4f),angle,1.45f,2.1f,1.4f);
                    }
                    if(deep && j%2==1)Piece("Pier",At(u,0,-.32f),angle,1,h/6);
                }
                Box(At(sign*(span+gap)/2,h/2),new(len,h,.69f),angle);
            }
            if(!opening)continue;
            float scale=throne?1.8f:1;
            Piece(royal?"Crown":"Rib",At(0,0),angle,scale,scale,scale);
            if(!court)Piece(wall,At(0,5.34f*scale),angle,gap/2,(h-5.34f*scale)/5);
            if(index==0 && i==2)Piece("Seal",At(0,0,.26f),angle,1.16f,1);
            if(seal)
            {
                frontier=Piece("Seal",At(0,0),angle,1.17f);
                var gate=frontier.AddComponent<BoxCollider>();gate.center=Vector3.up*2.75f;gate.size=new(4,5.5f,.5f);
            }
            if(throne)foreach(int s in new[]{-1,1})
            {
                var leaf=Piece("Seal",At(s*2,0,-.58f),angle,1,1.6f);
                leaves.Add(leaf.transform);
            }
        }
        if(cathedral){RaiseCathedral(r,index,hue);return;}
        foreach(int s in new[]{-1,1})
        {
            Fire(new(3.6f*s,0,-z+1.68f),hue);
            if(!throne && r.theme!="Gallery")Fire(new(3.6f*s,0,z-1.65f),hue);
            // A biome with its own architecture furnishes its boss arena itself (HollowdeepDressing.Arena).
            if(throne && own)continue;
            if(throne)
            {
                for(int k=-2;k<=2;k++)
                {
                    Piece("Pier",new(s*13,0,k*10),0,2.25f,4,2.25f);
                    Box(new(s*13,12,k*10),new(3.45f,24,3.45f));
                    Piece("Saint",new(s*18,0,k*10+4),-90*s,2,2.4f,2);
                    Fire(new(s*10,0,k*10),2);
                }
                Fire(new(s*4.25f,2,24),2);
                Piece("Saint",new(s*7,2,26),180+s*18,2,2.75f,2);
                continue;
            }
            float a=s*(x-2.65f);
            foreach(int end in new[]{-1,1})
            {
                if(r.theme=="Gallery" && s<0 && end>0)continue;
                float v=end*(z-3);
                // No pier stands on the floor over the tunnel to the lower level (that floor is thin, and may give way).
                if(r.theme=="Gallery" && s>0 && end>0 && r.ports[1].kind==KistaPlan.StairPort && !string.IsNullOrEmpty(r.ports[1].link) &&
                   v-.62f<KistaPlan.UndercroftTunnelZ+TunnelNorth+.3f)continue;
                bool broken=court && s==end;
                if(lay=="Corners")continue;
                if(cavern)Piece("Talus",new(a,0,v),s*end*35,1.5f,2.6f,1.5f);
                else Piece(broken?"Ruin":"Pier",new(a,0,v),0,1,broken?1:h/6);
                Box(new(a,1,v),new(1.24f,2,1.24f));
            }
        }
        if(throne && !own)
        {
            Floor(20,10,2,0,25,true);
            for(int i=0;i<12;i++)Floor(12,.5f,(i+1)/6f,0,14.25f+i*.5f,true);
            Piece("Seat",new(0,2,25),180,1.45f,.71f,1.45f);
            Box(new(0,3,25),new(3,2,2));
            for(int i=-3;i<=3;i++)Piece("Crown",new(0,0,i*7),0,5.55f,3.82f,1.7f);
            var beacon=new GameObject("High window").AddComponent<Light>();
            beacon.transform.SetParent(group,false);beacon.transform.localPosition=new(0,8,20);
            beacon.range=19;beacon.intensity=21;beacon.color=new(.83f,.89f,1);
        }
        if(r.theme=="Gallery")
        {
            Floor(3.6f,r.length-2,4.2f,0,0,true);
            // Keep a clear landing between the west wall and the first tread.
            float tread=(x-3.45f)/24;
            for(int i=0;i<24;i++)Floor(tread,2.6f,(i+1)*.175f,-1.8f-(23.5f-i)*tread,z-3.6f,true);
            Piece("Rib",new(0,0,-2),0,1,.7f);
            Piece("Rib",new(0,0,3),0,1,.7f);
            Piece("Saint",new(0,4.2f,-z+2));
        }
        if(!own && !throne && r.theme!="Gallery")Furnish(r,lay,dress,kind?.pit??0,x,z,h,court?5:h,hue,wall,rng);
        if(!court && !throne && !cavern)
            for(int k=-1;k<=1;k++)Piece(royal?"Crown":"Rib",new(0,0,k*z*.57f),0,(x-2.4f)/2,h/6);
        if(own)DressModule(r,index,x,z);
    }
    partial void DressModule(KistaPlan.Room r,int index,float x,float z);
    // How far a sunken room's pit lies below its floor, and how far a mezzanine's deck stands above it.
    public const float PitDepth=1.4f;
    public static float DeckHeight(float roomHeight)=>roomHeight>=9?4.2f:3.85f;
    public static Vector2 PitHalf(float x,float z)=>new(Mathf.Min(x-4.5f,5.5f),Mathf.Min(z-4.5f,5.5f));
    // How deep each tread of a pit's or basin's stair is. 0.3 m treads made a stair so steep that a creature's body met the
    // edge two treads up as a wall (Hounds and Brutes set down in a pit could not climb out: StairsCheck -stairCreatureAll,
    // seed 11 r11 Garth and r16 Oubliette). 0.45 m where the pit is wide enough, never less than 0.3 m, a level floor of at
    // least 2.4 m kept at the bottom.
    public static float PitGoing(float half,int treads)=>Mathf.Clamp((half-1.2f)/Mathf.Max(1,treads),.3f,.45f);
    // A stepped pit in the middle of the floor: the floor is laid as a ring around it, with stairs down both flanks.
    void Pit(float x,float z,bool deep,string wall,float depth,bool oneStair)
    {
        var half=PitHalf(x,z);float px=half.x,pz=half.y;
        int t=Mathf.RoundToInt(depth/.175f)-1;
        float go=PitGoing(px,oneStair?t/2:t);
        foreach(int s in new[]{-1,1})
        {
            Floor(x-px,2*z,0,s*(x+px)*.5f,0,deep);
            Floor(2*px,z-pz,0,0,s*(z+pz)*.5f,deep);
            if(s>0 || !oneStair)for(int k=0;k<t;k++)Floor(go,2*pz,-(k+1)*.175f,s*(px-(k+.5f)*go),0,true);
            // The two ends of the pit are sheer.
            Piece(wall,new(0,-depth,s*pz),s>0?0:180,px/2,depth/5);
            Box(new(0,-depth*.5f,s*(pz+.17f)),new(2*px,depth,.34f));
        }
        if(oneStair)
        {
            // A deep pit with a single stair: the far side is sheer as well.
            Piece(wall,new(-px,-depth,0),270,pz/2,depth/5);
            Box(new(-px-.17f,-depth*.5f,0),new(.34f,depth,2*pz));
            Floor(2*px-t*go+.04f,2*pz,-depth,-t*go*.5f,0,true);
        }
        else Floor(2*(px-t*go)+.04f,2*pz,-depth,0,0,true);
    }
    // A balcony along one flank with a stair up beside it and a parapet along its edge.
    void Mezzanine(float x,float z,float h,int s,int hue)
    {
        float deck=DeckHeight(h);
        int treads=Mathf.RoundToInt(deck/.175f);
        float edge=x-3.4f,top=treads*.15f;
        Floor(3.2f,2*z-2,deck,s*(x-1.8f),0,true);
        for(int i=0;i<treads;i++)Floor(2,.3f,(i+1)*deck/treads,s*(edge-1),-top+(i+.5f)*.3f,true);
        // A landing at the head of the stair, level with the deck, wide enough to turn on.
        Floor(2,2,deck,s*(edge-1),top+1,true);
        // The parapet runs beside the stair and leaves the landing open.
        void Rail(float from,float to)
        {
            if(to-from<.4f)return;
            var at=new Vector3(s*edge,deck,(from+to)*.5f);
            Piece("Court",at,s*90,(to-from)/4,.19f);
            Box(at+Vector3.up*.45f,new(.45f,.9f,to-from),0);
        }
        Rail(-z+1,top);Rail(top+2,z-1);
        Fire(new(s*(x-1.8f),deck,-z+2.2f),hue);
    }
    // Rough rock: each corner is cut off by its own amount so the outline is no rectangle, and boulders lie along the walls.
    void Cavern(float x,float z,float h,System.Random rng)
    {
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
        {
            float c=Mathf.Min(3+(float)rng.NextDouble()*1.8f,Mathf.Min(x,z)-3.6f);
            float len=c*1.4142f,yaw=Mathf.Atan2(sx,sz)*Mathf.Rad2Deg;
            var at=new Vector3(sx*(x-c*.5f),0,sz*(z-c*.5f));
            int rows=Mathf.CeilToInt(h/6);
            for(int k=0;k<rows;k++)Piece("Moss",at+Vector3.up*(k*h/rows),yaw,len/4+.08f,h/(5*rows));
            Box(at+Vector3.up*(h/2),new(len+.3f,h,.69f),yaw);
            var inward=new Vector3(-sx,0,-sz).normalized;
            Piece("Talus",at+inward*.9f,yaw+20,1.5f,1.7f,1.3f);
            Piece("Sedge",at+inward*1.9f,yaw,1.7f,1.5f,1.4f);
        }
        // Boulders along the flanks, clear of the doors.
        for(int k=0;k<4;k++)
        {
            int side=k%2==0?1:-1;
            float along=(k<2?1:-1)*(3.4f+(float)rng.NextDouble()*Mathf.Max(.1f,z-7.2f));
            var at=new Vector3(side*(x-1.3f),0,along);
            Piece("Talus",at,(float)rng.NextDouble()*360,1.2f+(float)rng.NextDouble()*.6f,1.4f+(float)rng.NextDouble(),1.2f);
            Box(at+Vector3.up*.6f,new(1.5f,1.2f,1.5f));
        }
    }
    void Undercroft(float x,float z,bool deep,bool descent=false,int hue=0)
    {
        // Cut the shaft out of the floor instead of covering the stairs with a collider.
        Floor(x+2,2*z,0,1-x*.5f,0,deep);
        Floor(x-10,2*z,0,(10+x)*.5f,0,deep);
        foreach(int sign in new[]{-1,1})Floor(8,z-4,0,6,sign*(z+4)*.5f,deep);
        Floor(8,8,-3.6f,6,0,true);
        Vector3 axis=Vector3.right*6;
        for(int i=0;i<4;i++)
        {
            float yaw=i*90;
            var side=axis+Quaternion.Euler(0,yaw,0)*Vector3.forward*4.23f;
            if(i==0 && descent)
            {
                // The north wall opens at its east end, under the stair's highest treads (2.9 m clear below them).
                Piece("Vault",new Vector3(4.35f,-3.6f,4.23f),0,5.1f/3.85f,.72f);
                Box(new Vector3(4.35f,-1.8f,4.23f),new(5.1f,3.6f,.45f),0);
                continue;
            }
            Piece("Vault",side-Vector3.up*3.6f,yaw,2.18f,.72f);
            Box(side-Vector3.up*1.8f,new(8.4f,3.6f,.45f),yaw);
            if(i==0)continue;
            Piece("Court",side,yaw,2.1f,.19f);
            Box(side+Vector3.up*.45f,new(8.4f,.9f,.45f),yaw);
        }
        // A landing at floor level beside the first tread. The stair used to meet the floor along one tread's
        // width, which a NavMesh that climbs only what the player can (0.25 m) could not pass through.
        Floor(1.7f,2.9f,0,4.7f,2.6f,deep);
        Piece("Pier",axis-Vector3.up*3.6f,0,.74f,.83f,.74f);
        Box(axis-Vector3.up*1.15f,new(.94f,4.9f,.94f));
        for(int i=0;i<21;i++)
        {
            float yaw=i*13.5f;
            var tread=axis+Quaternion.Euler(0,yaw,0)*Vector3.forward*2.55f-Vector3.up*(i+1)*3.6f/22;
            Piece("Crypt",tread,yaw,.242f,1,.74f);
            Box(tread-Vector3.up*.13f,new(.974f,.26f,2.96f),yaw);
        }
        Fire(new(8.85f,-3.6f,-2.85f),deep?1:0);
        if(descent)UnderTunnel(x,hue);
    }
    // From the foot of the spiral: through the north wall's doorway and east under the Gallery's floor to its east wall,
    // where the stair passage to the lower level begins (KistaPlan.Descent; its door is at x, UndercroftTunnelZ).
    public const float TunnelSouth=1.6f,TunnelNorth=2.0f;
    void UnderTunnel(float x,int hue)
    {
        // 1.6 m south of the centre line (the undercroft's north wall is just beyond), 2.0 m north: 3.6 m clear, room for
        // a false floor's block of stones over it (TrapDirector.FalseFloor).
        float y=-KistaPlan.UndercroftDepth,zc=KistaPlan.UndercroftTunnelZ,w0=6.9f,half=1.6f,north=TunnelNorth;
        float len=x-w0,mid=(x+w0)*.5f;
        // From under the undercroft's north wall (its floor ends at z 4: no gap at the doorway) to under the north wall.
        float f0=zc-half-.5f,f1=zc+north+.3f;
        Floor(len,f1-f0,y,mid,(f0+f1)*.5f,true);
        // North wall the whole way; south wall from the undercroft's corner to the Gallery's wall; a west end.
        Piece("Vault",new Vector3(mid,y,zc+north+.15f),0,len/3.85f,.72f);
        Box(new Vector3(mid,y*.5f,zc+north+.15f),new(len,-y,.3f),0);
        float s0=10.45f,slen=x-s0;
        Piece("Vault",new Vector3((x+s0)*.5f,y,zc-half-.15f),180,slen/3.85f,.72f);
        Box(new Vector3((x+s0)*.5f,y*.5f,zc-half-.15f),new(slen,-y,.3f),0);
        Piece("Vault",new Vector3(w0-.15f,y,zc+(north-half)*.5f),270,(half+north)/3.85f,.72f);
        Box(new Vector3(w0-.15f,y*.5f,zc+(north-half)*.5f),new(.3f,-y,half+north),0);
        // The stair passage is wider than the tunnel: its mouth is closed round the tunnel, below the Gallery's floor.
        Box(new Vector3(x+.15f,y*.5f,zc-half-1.0f),new(.3f,-y,1.7f),0);
        Box(new Vector3(x+.15f,y*.5f,zc+north+.15f+.85f),new(.3f,-y,1.7f),0);
        Fire(new Vector3(mid,y,zc+north-.35f),hue);
    }
    // A passage follows its steps wherever they turn. Floor and roof are laid between mitred joints, so a curve shows no
    // gap and no overlap; each wall is lengthened on the outside of a turn and shortened on the inside to meet its neighbour.
    void Passage(KistaPlan.Way w)
    {
        var a=plan.rooms[w.a];var b=plan.rooms[w.b];
        var port=System.Array.Find(a.ports,p=>p.link==w.id);
        Begin(w.id+" "+w.style,port.floor,port.yaw);
        bool deep=b.depth>.45f,bridge=w.style=="Bridge",soaked=Soaked(w);
        if(soaked)group.gameObject.AddComponent<SurfaceSound>().material=SurfaceSound.Surface.Water;
        var inv=Quaternion.Inverse(group.localRotation);
        int n=w.steps.Length;
        var pts=new Vector3[n];
        for(int i=0;i<n;i++)pts[i]=inv*(w.steps[i]-port.floor);
        Vector3 Along(int i)
        {
            var d=Vector3.ProjectOnPlane(pts[Mathf.Clamp(i,1,n-1)]-pts[Mathf.Clamp(i,1,n-1)-1],Vector3.up);
            return d.sqrMagnitude>.0001f?d.normalized:Vector3.forward;
        }
        // Signed turn at a joint: positive bears right. The ends meet their rooms square.
        float Turn(int joint)=>joint<=0 || joint>=n-1?0:Vector3.SignedAngle(Along(joint),Along(joint+1),Vector3.up);
        // Half the floor's width across a joint, along the line that halves the turn.
        Vector3 Across(int joint)
        {
            var dir=(Along(joint)+Along(joint+1)).normalized;
            return Vector3.Cross(Vector3.up,dir)*(3.22f/Mathf.Max(.5f,Mathf.Cos(Turn(joint)*.5f*Mathf.Deg2Rad)));
        }
        for(int i=1;i<n;i++)
        {
            var start=pts[i-1];var end=pts[i];
            var v=end-start;var mid=(start+end)*.5f;
            var flat=Vector3.ProjectOnPlane(v,Vector3.up);
            float len=flat.magnitude;
            if(len<.01f)continue;
            var yaw=Vector3.SignedAngle(Vector3.forward,flat,Vector3.up);
            var ahead=flat/len;var right=Vector3.Cross(Vector3.up,ahead);
            Vector3 s0=Across(i-1),s1=Across(i);
            var deck=new Mesh{name="Passage hull"};
            deck.vertices=new[]{start-s0,start+s0,end-s1,end+s1};
            deck.triangles=new[]{0,2,1,1,2,3};deck.RecalculateNormals();generated.Add(deck);
            group.gameObject.AddComponent<MeshCollider>().sharedMesh=deck;
            int cuts=w.style=="Stairs"?Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(v.y)/.17f)):1;
            for(int j=0;j<cuts;j++)
                Lay(deep?"Crypt":"Flags",start,end,s0,s1,(float)j/cuts,(j+1.02f)/cuts,0,cuts>1);
            if(soaked)Weep(start,end,s0,s1,cuts);
            foreach(int s in new[]{-1,1})
            {
                // Outside a turn the wall runs on to the corner; inside, it stops short of it.
                float Reach(float turn){float t=-s*Mathf.Tan(turn*.5f*Mathf.Deg2Rad);return t*(t>0?3.34f:2.68f);}
                float back=Reach(Turn(i-1)),fore=Reach(Turn(i));
                float run=len+back+fore+.06f;
                if(run<.05f)continue;
                var pos=mid+ahead*((fore-back)*.5f)+right*(3*s);
                float height=bridge?1:6.7f+Mathf.Abs(v.y);
                Piece(deep?"Vault":"Court",pos-Vector3.up*(Mathf.Abs(v.y)/2+.24f),yaw+90,run/4,height/5);
                Box(pos+Vector3.up*(bridge?.38f:3),new(.62f,height,run),yaw);
                if(i%4==2 && !bridge)Fire(mid+right*(2.04f*s),w.azure?2:deep?1:0);
            }
            if(!bridge)
            {
                Lay("Crypt",start,end,s0,s1,0,1,6.1f,false);
                if(i%3==2)Piece(w.azure?"Crown":"Rib",mid,yaw,1.18f,.98f);
            }
        }
        Finish();
    }
    // Lays a floor or roof slab over part of one length of a passage, its four corners on the mitred joints.
    void Lay(string key,Vector3 a,Vector3 b,Vector3 sa,Vector3 sb,float from,float to,float lift,bool level)
    {
        var o=Piece(key,Vector3.zero);
        var mesh=o.GetComponent<MeshFilter>().mesh;generated.Add(mesh);
        var bounds=mesh.bounds;var pts=mesh.vertices;
        float tread=Mathf.Lerp(a.y,b.y,(from+to)*.5f);
        for(int k=0;k<pts.Length;k++)
        {
            float u=(pts[k].x-bounds.center.x)/bounds.extents.x;
            float t=Mathf.LerpUnclamped(from,to,(pts[k].z-bounds.min.z)/bounds.size.z);
            var p=Vector3.LerpUnclamped(a,b,t)+Vector3.LerpUnclamped(sa,sb,t)*u;
            p.y=(level?tread:Mathf.LerpUnclamped(a.y,b.y,t))+pts[k].y+lift;
            pts[k]=p;
        }
        mesh.vertices=pts;mesh.RecalculateBounds();mesh.RecalculateNormals();
    }
}
