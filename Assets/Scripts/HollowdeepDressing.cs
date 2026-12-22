using System.Linq;
using System.Collections.Generic;
using UnityEngine;

// Phase X milestone 3: rooms of a biome with its own architecture are furnished by their module, not by Kista's themes.
// Every prop is placed by rejection against what must stay walkable: the cross through the room centre that joins its
// doors, the strip where loose spoils are dropped, the lamps, the corner props and, in a gallery, the stair shaft.
public sealed partial class KistaWorld
{
    readonly List<(Vector2 at,float r)> taken=new();
    float hx,hz;
    bool gallery;
    System.Random dress;
    // Deposits laid by the dressing, for mining (milestone 7): the room index, the prop and its band.
    public readonly List<(int room,GameObject lode)> deposits=new();
    public readonly List<(int room,GameObject piece,string kind)> fixtures=new();
    public readonly List<(int room,MineTrack track)> tracks=new();

    bool Free(Vector2 p,float r,bool wall=false,bool piers=false)
    {
        if(!wall && (Mathf.Abs(p.x)+r>hx-.6f || Mathf.Abs(p.y)+r>hz-.6f))return false;
        if(wall && (Mathf.Abs(p.x)>hx-.4f || Mathf.Abs(p.y)>hz-.4f))return false;
        if(Mathf.Abs(p.x)<2.4f+r || Mathf.Abs(p.y)<2.4f+r)return false;
        if(Mathf.Abs(p.x)<4.6f+r && p.y>.9f-r && p.y<5.1f+r)return false;
        if(Mathf.Abs(Mathf.Abs(p.x)-3.6f)<.9f+r && Mathf.Abs(Mathf.Abs(p.y)-(hz-1.67f))<.9f+r)return false;
        if(!piers && Mathf.Abs(Mathf.Abs(p.x)-(hx-2.65f))<.9f+r && Mathf.Abs(Mathf.Abs(p.y)-(hz-3))<.9f+r)return false;
        if(gallery && (p.x>-1 || p.y>hz-5.5f))return false;
        foreach(var t in taken)if((t.at-p).sqrMagnitude<(t.r+r)*(t.r+r))return false;
        return true;
    }
    // A free floor spot for something of radius r, or null after a few tries.
    Vector3? Spot(float r,float tries=24)
    {
        for(int i=0;i<tries;i++)
        {
            var p=new Vector2(((float)dress.NextDouble()*2-1)*(hx-r-.6f),((float)dress.NextDouble()*2-1)*(hz-r-.6f));
            if(!Free(p,r))continue;
            taken.Add((p,r));return new Vector3(p.x,0,p.y);
        }
        return null;
    }
    // A spot against any wall, facing into the room. piers: the spot may take in a corner post (a platform stands round it).
    (Vector3 at,float yaw)? Wall(float r,float depth,bool piers=false)
    {
        for(int i=0;i<28;i++)
        {
            bool ends=dress.NextDouble()<.5;float s=dress.NextDouble()<.5?-1:1;
            float along=(float)dress.NextDouble()*2-1;
            var p=ends?new Vector2(along*(hx-r-.6f),s*(hz-.5f-depth)):new Vector2(s*(hx-.5f-depth),along*(hz-r-.6f));
            if(!Free(p,r,true,piers))continue;
            taken.Add((p,r));
            return (new Vector3(p.x,0,p.y),ends?(s>0?180:0):(s>0?-90:90));
        }
        return null;
    }
    // A prop with a hull that matches its mesh, so the NavMesh walks round it.
    GameObject Solid(string key,Vector3 at,float yaw=0,float s=1,bool hull=true)
    {
        if(!kit.ContainsKey(key))return null;
        var o=Piece(key,at,yaw,s,s,s);
        if(!hull)return o;
        var b=kit[key].GetComponent<MeshFilter>().sharedMesh.bounds;
        Box(at+Quaternion.Euler(0,yaw,0)*(b.center*s),b.size*s,yaw);
        return o;
    }
    void Glow(Vector3 at,Color c,float range=7,float power=2.4f)
    {
        var o=new GameObject("Glow");o.transform.SetParent(group,false);o.transform.localPosition=at;
        var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.range=range;l.intensity=power;l.shadows=LightShadows.None;
        o.AddComponent<NearLight>();
    }
    void Scatter(string key,int n,float r,float scale=1,float jitter=.2f)
    {
        for(int i=0;i<n;i++)if(Spot(r)is Vector3 p)Solid(key,p,(float)dress.NextDouble()*360,scale*(1+((float)dress.NextDouble()*2-1)*jitter));
    }
    void Deposit(int index,int n)
    {
        n=Mathf.RoundToInt(n*ExpeditionModifiers.Live.minerals);
        for(int i=0;i<n;i++)
        {
            var w=Wall(1.1f,.55f);if(w==null)continue;var (at,yaw)=w.Value;
            var o=Solid("Lode",at,yaw+(float)dress.NextDouble()*40-20,1,false);
            if(!o)continue;
            o.name="Deposit";deposits.Add((index,o));
            // The face itself is solid and is what the hand works: no separate hull.
            var b=o.GetComponent<MeshFilter>().sharedMesh.bounds;
            var box=o.AddComponent<BoxCollider>();box.center=b.center;box.size=b.size;
            var (mineral,quality)=MineralDefinition.Roll(dress,roomBand,Minerals);
            if(mineral)o.AddComponent<MineralDeposit>().Configure(mineral,quality,$"deposit:{plan.rooms[index].id}:{i}");
        }
    }
    static MineralDefinition[] minerals;
    static MineralDefinition[] Minerals=>minerals!=null && minerals.Length>0?minerals:minerals=MineralDefinition.Library;
    // The first room of each region leaves that region's pickaxe lying about: the works a basic pick, the Hollows a reinforced
    // one, the Foundry the rock breaker. Read from the plan, so a night that is rolled back and rebuilt places it again.
    void Tool(int index)
    {
        var r=plan.rooms[index];
        int tier=System.Array.FindIndex(biome.regions,g=>g.id==r.region);
        if(tier<0 || tier>2)return;
        for(int i=0;i<index;i++)if(plan.rooms[i].region==r.region)return;
        var item=MiningTools.Item(tier);
        if(!item || !item.worldPrefab || Spot(.9f) is not Vector3 p || DungeonParty.Guest)return;
        var drop=Instantiate(item.worldPrefab,group.TransformPoint(p+Vector3.up*.35f),group.rotation*Quaternion.Euler(0,dress.Next(360),0),transform);
        drop.name=r.id+".tool "+item.displayName;
        drop.GetComponent<LootItem>().SetData(item.Create());
    }
    void Stack(int n)
    {
        for(int i=0;i<n;i++)
        {
            if(Spot(1.3f) is not Vector3 p)continue;
            float yaw=(float)dress.NextDouble()*90;
            bool crate=dress.NextDouble()<.6;
            Solid(crate?"Crate":"Barrel",p,yaw);
            if(crate && dress.NextDouble()<.5)Solid("Crate",p+Vector3.up,yaw+12+(float)dress.NextDouble()*20,.9f,false);
            if(dress.NextDouble()<.6)Solid("Barrel",p+Quaternion.Euler(0,yaw,0)*new Vector3(1.05f,0,.1f),0,1);
        }
    }
    void Track(int index,bool cart,float side=0)
    {
        // A run of track along one side wall with a parked cart: a loading line.
        // It runs between the corner piers and the wall, where nothing else stands; a gallery keeps its east side clear.
        float s=side!=0?side:gallery?-1:dress.NextDouble()<.5?-1:1,x=s*(hx-1.3f);
        int n=Mathf.Max(1,Mathf.FloorToInt((2*hz-8)/4));
        float za0=-hz+4,zb0=-hz+4+4*n;
        var strip=new List<Vector2>();
        for(float z=za0+.8f;z<=zb0-.8f;z+=1.6f)strip.Add(new Vector2(x,z));
        foreach(var p in strip)foreach(var t in taken)if((t.at-p).sqrMagnitude<(t.r+.9f)*(t.r+.9f)){if(side==0 && !gallery)Track(index,cart,-s);return;}
        if(gallery && zb0>hz-5.5f){n=Mathf.FloorToInt((hz-5.5f-za0)/4);if(n<1)return;}
        for(int k=0;k<n;k++)
        {
            float v=-hz+4+k*4+2;
            if(Mathf.Abs(v)<2.8f)continue;
            Piece("Rail",new(x,.01f,v));
        }
        foreach(var p in strip)if(p.y<=-hz+4+4*n)taken.Add((p,.9f));
        // The line the carts run on, with a buffer stop at each end so nothing rolls off into a wall.
        float za=-hz+4,zb=-hz+4+4*n;
        var line=new GameObject("Track").AddComponent<MineTrack>();line.transform.SetParent(group,false);
        line.localA=new(x,0,za);line.localB=new(x,0,zb);
        tracks.Add((index,line));
        foreach(float z in new[]{za+.2f,zb-.2f})if(kit.ContainsKey("Crate"))Solid("Crate",new(x,0,z),0,.55f);
        if(cart)
        {
            var c=Solid("Cart",new(x,0,Mathf.Min(hz*.55f,zb-1.7f)),0,1,false);
            if(c)
            {
                c.name="Cart "+plan.rooms[index].id+"."+tracks.Count;fixtures.Add((index,c,"cart"));
                var b=c.GetComponent<MeshFilter>().sharedMesh.bounds;
                var box=c.AddComponent<BoxCollider>();box.center=b.center;box.size=b.size;
                // Carts move, so they stay out of the baked floor: the world holds them, not the room.
                c.transform.SetParent(transform,true);
                c.AddComponent<Minecart>().Setup(line);
            }
        }
    }
    void Wallpiece(string key,float depth,float r,float scale=1,int n=1,float lift=0,string kind=null,int index=-1)
    {
        for(int i=0;i<n;i++)
            {
                var w=Wall(r,depth);if(w==null)continue;var (at,yaw)=w.Value;
                var o=Solid(key,at+Vector3.up*lift,yaw,scale);
                if(o && kind!=null){o.name=kind;fixtures.Add((index,o,kind));}
            }
    }
    // A timber platform against a side wall, with a ladder up its room side and something left on its deck.
    public readonly List<(int room,LadderClimb ladder)> ladders=new();
    public readonly List<(int room,MineLift lift)> lifts=new();
    float roomHeight;int roomBand;
    void Platform(int index,float rise=3)
    {
        float size=1,lx=0;
        // Spec 192: the ladder's foot, where a climber steps off, must be clear of props placed before the platform.
        // A wall slot whose foot is taken is given back and another tried.
        bool FootClear(Vector2 c,float yaw,float side,float sz){var f=c+(Vector2)(Quaternion.Euler(0,0,-yaw)*new Vector2(side,2*sz+1.05f));foreach(var t in taken)if((t.at-f).sqrMagnitude<(t.r+.75f)*(t.r+.75f) && (t.at-c).sqrMagnitude>.01f)return false;return true;}
        (Vector3 at,float yaw)? w=null;
        for(int attempt=0;attempt<6 && w==null;attempt++)
        {
            w=Wall(2.3f,2.0f,true);
            if(w!=null && !FootClear(new Vector2(w.Value.at.x,w.Value.at.z),w.Value.yaw,0,1)){taken.RemoveAt(taken.Count-1);w=null;}
        }
        if(w==null)
        {
            // A small room has no clear wall run: build into a corner instead, round the corner pier and clear of the braziers.
            size=.9f;
            int q0=dress.Next(4);
            for(int k=0;k<4 && w==null;k++)
            {
                int q=(q0+k)%4;float sx=q%2==0?-1:1,sz=q<2?-1:1;
                var c=new Vector2(sx*(hx-1.9f),sz*(hz-1.9f));
                if(Mathf.Abs(c.x)-1.8f<4.1f || Mathf.Abs(c.y)-1.8f<2.6f)continue;
                if(gallery && (c.x>-1 || c.y>hz-5.5f))continue;
                bool clear=true;foreach(var t in taken)if((t.at-c).sqrMagnitude<(t.r+2.4f)*(t.r+2.4f))clear=false;
                if(!clear)continue;
                float yaw=sz>0?180:0;float side=sx*.8f*(sz>0?-1:1);
                if(!FootClear(c,yaw,side,size))continue;
                taken.Add((c,2.4f));
                w=(new Vector3(c.x,0,c.y),yaw);
                lx=side;
                if(!(gallery && sx<0 && sz>0))Box(new(sx*(hx-2.65f),rise+1,sz*(hz-3)),new(1.24f,2,1.24f));
            }
            if(w==null)return;
        }
        var (at,ay)=w.Value;
        var rot=Quaternion.Euler(0,ay,0);
        // Props placed after the platform keep off the ladder's foot too.
        var foot=at+rot*new Vector3(lx,0,2*size+1.05f);taken.Add((new Vector2(foot.x,foot.z),.75f));
        Piece("Scaffold",at,ay,size,rise/3,size);
        Box(at+Vector3.up*(rise/2),new(4*size,rise,4*size),ay);
        Ladder(index,at+rot*new Vector3(lx,0,2*size+.06f),ay,rise,new Vector3(0,rise,-1.4f));
        Cache(at+rot*new Vector3(-lx*.9f,rise+.15f,-.7f*size));
    }
    void Ladder(int index,Vector3 at,float yaw,float rise,Vector3 top)
    {
        if(!kit.ContainsKey("Ladder"))return;
        Piece("Ladder",at,yaw,1,rise/4+.03f,1);
        var o=new GameObject("Ladder");o.transform.SetParent(group,false);o.transform.localPosition=at;o.transform.localRotation=Quaternion.Euler(0,yaw,0);
        var l=o.AddComponent<LadderClimb>();l.height=rise;l.topLocal=top;l.stand=.62f;
        ladders.Add((index,l));
    }
    // A loose piece worth climbing for. The host or solo machine places it; a guest sees it through the snapshot.
    void Cache(Vector3 local)
    {
        if(DungeonParty.Guest || biome.spoils==null || biome.spoils.Length==0)return;
        var item=biome.spoils[Mathf.Clamp(roomBand+1,0,biome.spoils.Length-1)];
        if(!item || !item.worldPrefab)return;
        var drop=Instantiate(item.worldPrefab,group.TransformPoint(local),Quaternion.identity,transform);
        drop.name=group.name+".ledge "+item.displayName;
        drop.GetComponent<LootItem>().SetData(item.Create());
    }
    // A lift beside a tall platform: board at the floor, ride to the deck. The platform's ladder stays as the way down
    // if the lift is ever out of reach, so nothing depends on the lift alone.
    bool LiftRig(int index)
    {
        float rise=Mathf.Clamp(roomHeight-4.4f,3,4.5f);
        for(int tries=0;tries<12;tries++)
        {
            var w=Wall(2.3f,2.0f,true);if(w==null)return false;var (at,yaw)=w.Value;
            var rot=Quaternion.Euler(0,yaw,0);
            float side=dress.NextDouble()<.5?-1:1;
            var cagePos=at+rot*new Vector3(side*3.62f,0,0);
            var c=new Vector2(cagePos.x,cagePos.z);
            var deckSpot=taken[^1];taken.RemoveAt(taken.Count-1);
            if(Mathf.Abs(c.x)+1.5f>hx-.1f || Mathf.Abs(c.y)+1.5f>hz-.1f || !Free(c,1.7f,true))continue;
            // Spec 192: the ladder's foot is kept clear of props, as on a plain platform.
            var foot3=at+rot*new Vector3(0,0,3.11f);var foot=new Vector2(foot3.x,foot3.z);
            if(taken.Any(t=>(t.at-foot).sqrMagnitude<(t.r+.75f)*(t.r+.75f)) || (c-foot).sqrMagnitude<(1.7f+.75f)*(1.7f+.75f))continue;
            taken.Add(deckSpot);taken.Add((c,1.7f));taken.Add((foot,.75f));
            Piece("Scaffold",at,yaw,1,rise/3,1);
            Box(at+Vector3.up*(rise/2),new(4,rise,4),yaw);
            Ladder(index,at+rot*new Vector3(0,0,2.06f),yaw,rise,new Vector3(0,rise,-1.4f));
            Cache(at+rot*new Vector3(-side*.9f,rise+.15f,-.7f));
            var root=new GameObject("Lift").transform;root.SetParent(group,false);root.localPosition=cagePos;root.localRotation=Quaternion.Euler(0,yaw+90,0);
            var cage=Instantiate(kit["LiftCage"],root,false).transform;cage.name="Cage";
            var deck=cage.gameObject.AddComponent<BoxCollider>();deck.center=new(0,.12f,0);deck.size=new(3,.24f,3);
            foreach(int s in new[]{-1,1})
            {
                var rail=new GameObject("Rail").AddComponent<BoxCollider>();rail.transform.SetParent(cage,false);
                rail.center=new(s*1.45f,.7f,0);rail.size=new(.12f,1.2f,3);
            }
            var lift=root.gameObject.AddComponent<MineLift>();lift.cage=cage;lift.rise=rise+.0f;lift.key=$"lift:{plan.rooms[index].id}";
            lifts.Add((index,lift));
            return true;
        }
        return false;
    }
    partial void DressModule(KistaPlan.Room r,int index,float x,float z)
    {
        // A night whose growth was rolled back destroyed its rooms; forget what they held before building again.
        deposits.RemoveAll(d=>d.room>=index);fixtures.RemoveAll(f=>f.room>=index);ladders.RemoveAll(l=>l.room>=index);lifts.RemoveAll(l=>l.room>=index);tracks.RemoveAll(t=>t.room>=index);Foundries.RemoveAll(f=>f.room>=index);
        taken.Clear();hx=x;hz=z;gallery=r.theme=="Gallery";roomHeight=r.height;roomBand=r.band;
        dress=plan.Stream(1300+index);
        if(r.theme=="Throne"){Arena(r,index);return;}
        Color crystal=new(.32f,.78f,1),ember=new(1,.42f,.1f),rune=new(.44f,.94f,.88f);
        Tool(index);
        switch(r.module)
        {
            case "Adit":
                Track(index,true);Stack(2);Scatter("Heap",1,1);
                if(Spot(.5f) is Vector3 pick)Solid("Pick",pick+Vector3.up*.05f,dress.Next(360),1,false).transform.localRotation=Quaternion.Euler(0,dress.Next(360),78);
                break;
            case "Tunnel":
                Track(index,dress.NextDouble()<.6);Deposit(index,1);Stack(1);break;
            case "Shelter":
                for(int i=0;i<3;i++)Wallpiece("Bunks",.65f,1.4f);
                Wallpiece("MapTable",.7f,1.2f);Stack(1);break;
            case "Store":
                Stack(5);Scatter("Heap",1,1);break;
            case "Seam":
                Track(index,true);Deposit(index,3);Scatter("Heap",1,1);break;
            case "CartYard":
                Track(index,true);Track(index,true);Scatter("Heap",2,1);Stack(2);Deposit(index,1);break;
            case "Cavern":
                for(int i=0;i<5;i++)if(Spot(1.1f) is Vector3 p){Solid("Crystal",p,dress.Next(360),.9f+(float)dress.NextDouble()*.9f);if(i<2)Glow(p+Vector3.up*1.6f,crystal);}
                Scatter("Talus",2,1.4f,1.2f);Deposit(index,1);break;
            case "Span":
                Platform(index);Platform(index);
                Scatter("Crystal",2,1.1f);Deposit(index,1);break;
            case "Shaft":
                if(!LiftRig(index))Platform(index);
                if(Spot(2.9f) is Vector3 shaft)Solid("Headframe",shaft,dress.Next(4)*90,Mathf.Min(.9f,(roomHeight-.6f)/10.73f));
                Deposit(index,1);break;
            case "Ledge":
                if(LiftRig(index))Platform(index);else{Platform(index);Platform(index);}
                Scatter("Crystal",2,1.1f);Deposit(index,1);break;
            case "Grotto":
                for(int i=0;i<3;i++)if(Spot(1.1f) is Vector3 p){Solid("Crystal",p,dress.Next(360),.6f);if(i==0)Glow(p+Vector3.up,crystal,6,1.8f);}
                Deposit(index,1);break;
            case "CrystalSeam":
                Track(index,dress.NextDouble()<.5);
                for(int i=0;i<4;i++)if(Spot(1.1f) is Vector3 p){Solid("Crystal",p,dress.Next(360),1.1f+(float)dress.NextDouble()*.6f);if(i<2)Glow(p+Vector3.up*1.6f,crystal);}
                Deposit(index,2);break;
            case "Forge":
                Wallpiece("Furnace",1.4f,1.9f,1,2,0,"Furnace",index);
                Scatter("Anvil",2,.7f);Scatter("Channel",1,2.2f);
                foreach(var f in fixtures)if(f.room==index && f.kind=="Furnace")Glow(f.piece.transform.localPosition+f.piece.transform.localRotation*new Vector3(0,1.1f,1.6f),ember,8,3);
                break;
            case "Workshop":
                Scatter("Anvil",1,.7f);Wallpiece("MapTable",.7f,1.2f);Wallpiece("Bars",.2f,2.1f);Wallpiece("Gear",.5f,1.7f,.8f);Stack(2);break;
            case "GateHall":
                Wallpiece("Gear",.5f,1.7f,1,2);Wallpiece("Pipe",.5f,2.1f);Wallpiece("LeverBase",.4f,.6f,1,1,0,"Lever",index);break;
            case "Walkway":
                Platform(index);Platform(index);Scatter("Channel",2,2.2f);Wallpiece("Pipe",.5f,2.1f);break;
            case "Engine":
                Wallpiece("Gear",.5f,1.7f,1.2f,3);Wallpiece("Pipe",.5f,2.1f,1,2);if(Spot(1.6f) is Vector3 e)Solid("Seat",e,dress.Next(4)*90);
                Wallpiece("LeverBase",.4f,.6f,1,1,0,"Lever",index);break;
            case "Vault":
                Track(index,true);Stack(3);Wallpiece("Bars",.2f,2.1f,1,2);Deposit(index,1);break;
            case "Dig":
                Scatter("Heap",3,1);Deposit(index,2);Platform(index);
                if(Spot(1.2f) is Vector3 m)Solid("Monolith",m+Vector3.down*3.5f,dress.Next(90),1);
                break;
            case "Exposure":
                for(int i=0;i<4;i++)if(Spot(1.2f) is Vector3 p){Solid("Monolith",p+Vector3.down*(float)dress.NextDouble()*2.5f,dress.Next(90));if(i<2)Glow(p+Vector3.up*2.5f,rune,7,2);}
                Deposit(index,1);break;
            case "Pit":
                Track(index,true);Scatter("Talus",2,1.4f,1.3f);Scatter("Heap",2,1);Deposit(index,2);break;
            case "Approach":
                for(int i=0;i<2;i++)if(Spot(1.2f) is Vector3 p){Solid("Monolith",p,dress.Next(90));Glow(p+Vector3.up*3,rune,8,2);}
                Scatter("Channel",1,2.2f);break;
        }
        // Spec 167: the lighting review found every region lit alike by the shared ember lanterns. Each room now also
        // carries its region's own light, high and wide, so the works read amber, the hollows crystal blue, the foundry
        // furnace red and the excavation a cold white.
        var tone=System.Array.Find(biome.regions,g=>g.id==r.region);
        if(tone!=null)for(int k=-1;k<=1;k+=2)
            Glow(new Vector3(k*hx*.45f,Mathf.Clamp(roomHeight-1.2f,2.4f,5),-k*hz*.3f),tone.light,Mathf.Max(hx,hz)*1.4f,r.region=="below"?8:r.region=="hollows"?12:9);
    }
    // Phase X milestone 14 (section 47): the Eternal Foundry, the Iron Colossus's arena, built in the throne hall's
    // footprint (40 x 60, 24 high; the way in at -z). Sized to the fight: an open floor 22 m across between two rows of
    // pillars, raised walkways along both long walls reached by stairs at the entrance end, molten channels between
    // pillars and walkways, chains from the roof, machinery on the walls, and the great furnace the Colossus stands
    // before at the far end. Nothing in it is needed to win.
    public readonly List<(int room,Transform root,BoxCollider[] channels,Transform[] walkways)> Foundries=new();
    void Arena(KistaPlan.Room r,int index)
    {
        var ember=new Color(1,.45f,.12f);
        var white=new Color(1,.86f,.62f);
        var molten=Resources.Load<Material>("World/Hollowdeep/Molten");
        var wrought=Resources.Load<Material>("World/Hollowdeep/Wrought");
        var channels=new List<BoxCollider>();var walks=new List<Transform>();
        // The great furnace and two lesser ones beside it.
        Solid("Furnace",new(0,0,hz-3.4f),180,3.4f);
        Glow(new(0,3.2f,hz-7.5f),ember,30,7);
        foreach(int s in new[]{-1,1})
        {
            Solid("Furnace",new(s*10.5f,0,hz-2.6f),180,2.2f);
            Glow(new(s*10.5f,2,hz-5.4f),ember,14,3.5f);
            if(kit.ContainsKey("Headframe"))Piece("Headframe",new(s*5.6f,0,hz-2.2f),0,1.6f,2.6f,1.6f);
        }
        // Two rows of three pillars framing the open floor; each a pier to the roof.
        foreach(int s in new[]{-1,1})for(int k=0;k<3;k++)
        {
            var at=new Vector3(s*11,0,-14+k*13);
            Piece("Pier",at,0,2.1f,4,2.1f);
            Box(at+Vector3.up*12,new(3.2f,24,3.2f)).gameObject.name="Pillar";
            taken.Add((new Vector2(at.x,at.z),2.2f));
            WorkLamp(at+new Vector3(-s*1.72f,8.2f,0),s,wrought);
            // Chains hanging from the roof beside each pillar.
            Chain(at+new Vector3(-s*2.6f,roomHeight,1.5f),roomHeight-7-k*1.5f,wrought);
        }
        // Three more hang free over the open floor, ended above the reach of a raised hammer.
        foreach(var at in new Vector3[]{new(-4,0,-2),new(4,0,6),new(0,0,14)})Chain(at+Vector3.up*roomHeight,roomHeight-14,wrought);
        // Raised walkways on both long walls, five metres up, with stairs at the entrance end.
        const float deck=5,inner=15.4f;
        foreach(int s in new[]{-1,1})
        {
            float cx=s*(hx+inner)/2,w=hx-inner-.4f;
            var walk=new GameObject("Walkway").transform;walk.SetParent(group,false);
            walks.Add(walk);
            Box(new(cx,deck-.15f,2),new(w,.3f,40));
            for(float z=-17;z<=21;z+=4)
            {
                if(kit.ContainsKey("Plank"))Piece("Plank",new(cx,deck-.05f,z),90,w/2.2f,1,1.9f).transform.SetParent(walk,true);
                if((int)(z+17)%8==0 && kit.ContainsKey("Strut"))Piece("Strut",new(s*(inner+.3f),0,z),0,1.2f,deck/2.4f,1.2f).transform.SetParent(walk,true);
            }
            // A rail along the open edge, solid enough to lean on.
            if(kit.ContainsKey("Pipe"))for(float z=-16;z<=20;z+=6)Piece("Pipe",new(s*(inner+.15f),deck+.55f,z),0,1,1,2.7f).transform.SetParent(walk,true);
            Box(new(s*(inner+.15f),deck+.5f,2),new(.15f,1,40));
            // Stairs: ten treads from the floor by the entrance to the deck, over a ramp the feet and the NavMesh follow.
            var ramp=Box(new(cx,deck*.5f-.2f,-23),new(w,.3f,Mathf.Sqrt(deck*deck+100)));
            ramp.transform.localRotation=Quaternion.Euler(-Mathf.Atan2(deck,10)*Mathf.Rad2Deg,0,0);
            for(int t=0;t<10;t++)
            {
                float z=-27.5f+t*1,y=(t+1)*.5f;
                if(kit.ContainsKey("Plank"))Piece("Plank",new(cx,y-.05f,z),90,w/2.2f,1,.5f).transform.SetParent(walk,true);
            }
            Glow(new(cx,deck+2.2f,-8),white,10,1.6f);Glow(new(cx,deck+2.2f,12),white,10,1.6f);
            // Machinery on the wall above: great gears and pipe runs.
            if(kit.ContainsKey("Gear"))
            {
                Piece("Gear",new(s*(hx-.6f),deck+4.5f,-6),s>0?-90:90,3,3,3);
                Piece("Gear",new(s*(hx-.6f),deck+6,9),s>0?-90:90,2.2f,2.2f,2.2f);
            }
            if(kit.ContainsKey("Pipe"))for(int p=0;p<3;p++)Piece("Pipe",new(s*(hx-.5f),deck+9+p*1.2f,2),90,1,1,6);
            // A molten channel between the pillars and the walkway: it burns whoever stands in it.
            var bed=GameObject.CreatePrimitive(PrimitiveType.Cube);
            ColliderStrip.Strip(bed);
            bed.name="Molten channel";bed.transform.SetParent(group,false);
            bed.transform.localPosition=new(s*13.4f,.03f,2);bed.transform.localScale=new(1.3f,.06f,36);
            if(molten)bed.GetComponent<Renderer>().sharedMaterial=MoltenBed(molten);
            Crust(bed.transform.localPosition,36,index*7+s);
            var heat=Box(new(s*13.4f,.6f,2),new(1.3f,1.2f,36));heat.isTrigger=true;heat.name="Channel heat";
            heat.gameObject.AddComponent<MoltenChannel>();
            channels.Add(heat);
            for(float z=-14;z<=18;z+=8)Glow(new(s*13.4f,.8f,z),ember,7,2.2f);
            if(kit.ContainsKey("Channel"))for(float z=-15;z<=19;z+=17)
            {
                // The trough's own melt burns as dull as the bed beside it.
                var trough=Piece("Channel",new(s*13.4f,0,z),0,1,1,1);
                foreach(var render in trough.GetComponentsInChildren<Renderer>())
                {
                    var mats=render.sharedMaterials;bool hot=false;
                    for(int m=0;m<mats.Length;m++)if(mats[m] && mats[m].name.StartsWith("Molten") && mats[m]!=moltenBed){mats[m]=MoltenBed(mats[m]);hot=true;}
                    if(hot)render.sharedMaterials=mats;
                }
            }
        }
        // The furnace's breath fills the hall.
        var hum=new GameObject("Foundry rumble");hum.transform.SetParent(group,false);hum.transform.localPosition=new(0,4,hz-6);
        var clip=Resources.Load<AudioClip>("Resonance/Colossus/FoundryRumble_0");
        if(clip){var a=hum.AddComponent<AudioSource>();a.clip=clip;a.loop=true;a.spatialBlend=1;a.minDistance=8;a.maxDistance=60;a.volume=.45f;a.playOnAwake=true;a.dopplerLevel=0;}
        Foundries.Add((index,group,channels.ToArray(),walks.ToArray()));
    }
    // The molten channel was one flat box at three times its colour in light: the bloom flattened it into an even yellow
    // slab that read as a stray strip from across the hall (zone review). Its bed now burns duller, and dark crust
    // floats on it in broken plates, so the bright melt shows only in the seams between them.
    static Material moltenBed,crust;
    static Material MoltenBed(Material hot)
    {
        if(moltenBed)return moltenBed;
        moltenBed=new Material(hot){name="Molten bed"};
        if(hot.HasProperty("_EmissionColor"))moltenBed.SetColor("_EmissionColor",hot.GetColor("_EmissionColor")*.55f);
        return moltenBed;
    }
    void Crust(Vector3 centre,float length,int seed)
    {
        if(!crust)
        {
            crust=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Molten crust"};
            crust.SetColor("_BaseColor",new Color(.07f,.045f,.035f));crust.SetFloat("_Smoothness",.15f);
            crust.EnableKeyword("_EMISSION");crust.SetColor("_EmissionColor",new Color(.25f,.06f,.01f));
        }
        var rng=new System.Random(seed);float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
        var root=new GameObject("Molten crust").transform;root.SetParent(group,false);
        for(float z=-length*.5f+.4f;z<length*.5f-.3f;z+=R(.7f,1.3f))
        {
            var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);
            ColliderStrip.Strip(plate);
            plate.name="Crust";plate.transform.SetParent(root,false);
            plate.transform.localPosition=centre+new Vector3(R(-.28f,.28f),.035f+R(0,.02f),z);
            plate.transform.localRotation=Quaternion.Euler(R(-3,3),R(-35,35),R(-3,3));
            plate.transform.localScale=new Vector3(R(.45f,.95f),R(.03f,.06f),R(.4f,.9f));
            var render=plate.GetComponent<Renderer>();render.sharedMaterial=crust;render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
    // A chain of iron links hanging straight down from a point under the roof.
    // A caged lamp on a pillar's inner face, lighting the open floor. The Colossus has no light of his own until he starts
    // again, and what he is about to do has to be read off his body from its feet.
    void WorkLamp(Vector3 at,int side,Material iron)
    {
        GameObject Part(PrimitiveType shape,Vector3 off,Vector3 size,Material m)
        {
            var g=GameObject.CreatePrimitive(shape);ColliderStrip.Strip(g);g.name="Work lamp";g.transform.SetParent(group,false);
            g.transform.localPosition=at+off;g.transform.localScale=size;if(m)g.GetComponent<Renderer>().sharedMaterial=m;return g;
        }
        Part(PrimitiveType.Cube,new(side*.05f,.32f,0),new(.5f,.1f,.6f),iron);
        Part(PrimitiveType.Cube,new(side*.12f,-.3f,0),new(.12f,.7f,.12f),iron);
        Part(PrimitiveType.Sphere,Vector3.zero,Vector3.one*.42f,Resources.Load<Material>("World/Hollowdeep/LampGlow"));
        var o=new GameObject("Work lamp light");o.transform.SetParent(group,false);o.transform.localPosition=at+new Vector3(-side*.8f,-.2f,0);
        var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.8f,.56f);l.range=24;l.intensity=26;l.shadows=LightShadows.None;
        LightLife.Skip.Add(l);
    }
    void Chain(Vector3 top,float length,Material m)
    {
        var root=new GameObject("Chain").transform;root.SetParent(group,false);root.localPosition=top;
        int links=Mathf.Max(3,Mathf.RoundToInt(length/.42f));
        for(int i=0;i<links;i++)
        {
            var link=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ColliderStrip.Strip(link);
            link.transform.SetParent(root,false);
            link.transform.localPosition=Vector3.down*(i*.42f+.21f);
            link.transform.localRotation=Quaternion.Euler(0,i%2*90,0);
            link.transform.localScale=new(.16f,.26f,.06f);
            if(m)link.GetComponent<Renderer>().sharedMaterial=m;
            link.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}

// A decorative light that only renders near the local player: the dressing adds many, the forward renderer wants few.
public sealed class NearLight:MonoBehaviour
{
    [Tooltip("Metres from the camera within which it burns.")] public float within=30;
    Light lamp;float next;
    void Awake(){lamp=GetComponent<Light>();}
    void Update()
    {
        if(Time.time<next)return;next=Time.time+.3f+Random.value*.1f;
        var cam=Camera.main;
        lamp.enabled=cam && (cam.transform.position-transform.position).sqrMagnitude<within*within;
    }
}
