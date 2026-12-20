using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// The catalogue of room types. A room's theme says what it was for (and so who lives there and what it holds);
// its type says how it is laid out inside: the shape of its floor and what stands on it. Forty types, a few to each theme.
public static class KistaRooms
{
    public sealed class Kind
    {
        public string name,theme;
        // The floor plan: Hall (flat), Pit, Garden, Basin, Deck, Twin, Terrace, Dais, Corners, Idol, Rock, Undercroft.
        public string plan;
        // What stands on it.
        public string dress;
        // The heart of the room lies this far below the doors, or this far above them.
        public float pit,rise;
        // Flank doors the plan needs shut: a balcony, a terrace or a colossus stands against that wall.
        public int flanks;
        public float minWidth;
        // How often the type is chosen among those of its theme. Balconied rooms count double: they need a free flank wall, so they would otherwise be rare.
        public int weight=>plan=="Deck" || plan=="Twin"?2:1;
    }
    public const float Terrace=1.05f,Dais=.7f;
    static Kind K(string name,string theme,string plan,string dress,float pit=0,float rise=0,int flanks=0,float minWidth=0)=>
        new Kind{name=name,theme=theme,plan=plan,dress=dress,pit=pit,rise=rise,flanks=flanks,minWidth=minWidth};
    public static readonly Kind[] All=
    {
        K("Guard Post","Guard","Hall","Bunks"),
        K("Armoury","Guard","Hall","Racks"),
        K("Drill Yard","Guard","Pit","Racks",pit:1.4f),
        K("Watch Loft","Guard","Deck","Bunks",flanks:1),

        K("Dormitory","Barracks","Hall","Dorm"),
        K("Mess Hall","Barracks","Hall","Tables"),
        K("Muster Hall","Barracks","Dais","Colonnade",rise:Dais),
        K("Quartermaster's Store","Barracks","Hall","Alcoves"),

        K("Cell Block","Prison","Hall","Cells"),
        K("Oubliette","Prison","Pit","None",pit:1.75f,minWidth:20),
        K("Stocks Yard","Prison","Dais","Cage",rise:Dais),
        K("Warden's Walk","Prison","Deck","Cells",flanks:1),

        K("Bone Vault","Ossuary","Hall","Niches"),
        K("Tomb Hall","Ossuary","Hall","Tombs"),
        K("Charnel Pit","Ossuary","Pit","Boulders",pit:1.4f),
        K("Catacomb","Ossuary","Rock","Tombs"),

        K("Wayside Shrine","Shrine","Hall","Saints"),
        K("Idol Hall","Shrine","Idol","Saints",flanks:1),
        K("Votive Ring","Shrine","Hall","Ring"),
        K("Sunken Sanctum","Shrine","Basin","Saints",pit:.7f),
        K("Hermit's Grotto","Shrine","Rock","Hermit"),

        K("Chapel","Chapel","Hall","Avenue"),
        K("Nave","Chapel","Hall","Colonnade"),
        K("Choir Loft","Chapel","Deck","Saints",flanks:1),
        K("Chancel","Chapel","Terrace","Seat",flanks:1),
        K("Baptistery","Chapel","Basin","Colonnade",pit:.7f),

        K("Cloister Walk","Cloister","Hall","Arcade"),
        K("Garth","Cloister","Garden","Lair",pit:.7f),
        K("Collapsed Cloister","Cloister","Hall","Ruin"),
        K("Twin Galleries","Cloister","Twin","None",flanks:2,minWidth:20),
        K("Refectory","Cloister","Terrace","Tables",flanks:1),

        K("Lair","Den","Hall","Lair"),
        K("Burrow","Den","Rock","Lair"),
        K("Wallow","Den","Pit","Lair",pit:1.4f),
        K("Rockfall","Den","Hall","Boulders"),

        K("Treasury","Treasury","Hall","Vault"),
        K("Counting House","Treasury","Hall","Counting"),
        K("Strongroom","Treasury","Dais","Slabs",rise:Dais),
        K("Reliquary","Treasury","Corners","None"),

        K("Gallery","Gallery","Undercroft","None"),
    };
    static readonly Dictionary<string,Kind> byName=All.ToDictionary(k=>k.name);
    public static Kind Of(string name)=>!string.IsNullOrEmpty(name) && byName.TryGetValue(name,out var k)?k:null;
    public static IEnumerable<Kind> For(string theme)=>All.Where(k=>k.theme==theme);
    // Whether the room has a raised deck along a flank that can be climbed: a balcony or a terrace.
    public static bool Decked(Kind k)=>k!=null && (k.plan=="Deck" || k.plan=="Twin" || k.plan=="Terrace");
}

public sealed partial class KistaWorld
{
    // A solid block of masonry standing on the floor: plinths, tombs, partitions and the bodies of raised floors.
    void Block(Vector3 at,float yaw,float length,float height,float thick,string wall)
    {
        Piece(wall,at,yaw,length/4,height/5,thick/.69f);
        Box(at+Vector3.up*(height*.5f),new(length,height,thick),yaw);
    }
    // A raised terrace along one flank, six rises up, with steps along its whole inner edge.
    void Terraced(float x,float z,int s,string wall,int hue)
    {
        float tw=Mathf.Min(x-3.2f,4.6f),len=2*z-7.5f,top=KistaRooms.Terrace,edge=x-tw;
        Block(new(s*(x-tw*.5f),0,0),0,tw,top-.02f,len,wall);
        Floor(tw,len,top,s*(x-tw*.5f),0,true);
        for(int i=0;i<5;i++)Floor(.3f,len,(i+1)*.175f,s*(edge-(4.5f-i)*.3f),0,true);
        Fire(new(s*(x-1.2f),top,-len*.5f+1.2f),hue);
    }
    // A low platform in the middle of the floor, stepped on all four sides so the room can be crossed over it as well as round it.
    void Platform(float x,float z,string wall)
    {
        var half=DaisHalf(x,z);float hx=half.x,hz=half.y,top=KistaRooms.Dais;
        Block(Vector3.zero,0,2*hx,top-.02f,2*hz,wall);
        Floor(2*hx,2*hz,top,0,0,true);
        foreach(int s in new[]{-1,1})
            for(int i=0;i<3;i++)
            {
                Floor(.3f,2*(hz+(3-i)*.3f),(i+1)*.175f,s*(hx+(2.5f-i)*.3f),0,true);
                Floor(2*(hx+(3-i)*.3f),.3f,(i+1)*.175f,0,s*(hz+(2.5f-i)*.3f),true);
            }
    }
    public static Vector2 DaisHalf(float x,float z)=>new(Mathf.Min(x-5.4f,3.6f),Mathf.Min(z-5.4f,3.6f));
    // Four small platforms, one to a quarter of the floor, each stepped on the side facing the middle.
    void Corners(float x,float z,string wall,int hue)
    {
        float cx=Mathf.Max(4.6f,x*.5f),cz=Mathf.Max(5.6f,z*.55f),top=KistaRooms.Dais;
        foreach(int sx in new[]{-1,1})foreach(int sz in new[]{-1,1})
        {
            var at=new Vector3(sx*cx,0,sz*cz);
            Block(at,0,2.6f,top-.02f,2.6f,wall);
            Floor(2.6f,2.6f,top,at.x,at.z,true);
            for(int i=0;i<3;i++)Floor(.3f,2.6f,(i+1)*.175f,sx*(cx-1.3f-(2.5f-i)*.3f),at.z,true);
            if(sx*sz>0)
            {
                Piece("Saint",at+Vector3.up*top,sx>0?-90:90,.55f,.55f,.55f);
                Box(at+Vector3.up*(top+1.1f),new(.9f,2.2f,.9f));
            }
            else Fire(at+Vector3.up*top,hue);
        }
    }
    // A colossus on a plinth against one flank wall, between two fires.
    void Idol(float x,float z,float h,int s,string wall,int hue)
    {
        var at=new Vector3(s*(x-2),0,0);
        float scale=Mathf.Clamp((h-1.8f)/4,1.4f,2.3f);
        Block(at,0,3,1,3,wall);
        Piece("Saint",at+Vector3.up,-90*s,scale,scale,scale);
        Box(at+Vector3.up*(1+scale*2),new(2.4f,scale*4,2.4f));
        foreach(int e in new[]{-1,1})Fire(new(s*(x-2.2f),0,e*3.4f),hue);
    }
    // A basin: the floor steps down on all four sides to a level heart.
    void Basin(float x,float z,bool deep,float depth)
    {
        var half=PitHalf(x,z);float px=half.x,pz=half.y;
        int t=Mathf.RoundToInt(depth/.175f)-1;
        // Treads deep enough for a creature to climb out (KistaWorld.PitGoing).
        float go=PitGoing(Mathf.Min(px,pz),t);
        foreach(int s in new[]{-1,1})
        {
            Floor(x-px,2*z,0,s*(x+px)*.5f,0,deep);
            Floor(2*px,z-pz,0,0,s*(z+pz)*.5f,deep);
            for(int k=1;k<=t;k++)
            {
                float y=-k*.175f;
                Floor(go,2*(pz-(k-1)*go),y,s*(px-(k-.5f)*go),0,true);
                Floor(2*(px-k*go),go,y,0,s*(pz-(k-.5f)*go),true);
            }
        }
        Floor(2*(px-t*go)+.04f,2*(pz-t*go)+.04f,-depth,0,0,true);
    }
    // Everything inside a room that its type decides: the structures of its plan, then its furniture.
    void Furnish(KistaPlan.Room r,string lay,string dress,float pit,float x,float z,float h,float rock,int hue,string wall,System.Random rng)
    {
        bool Taken(int s)=>r.flank==4 || r.flank==(s>0?1:3);
        int side=r.flank==3?-1:1;
        // The middle of the floor is level and bare, so things may stand out in it.
        bool flat=lay is "Hall" or "Rock" or "Deck" or "Twin" or "Terrace" or "Idol";
        float Rand()=>(float)rng.NextDouble();
        switch(lay)
        {
            case "Deck":Mezzanine(x,z,h,side,hue);break;
            case "Twin":Mezzanine(x,z,h,1,hue);Mezzanine(x,z,h,-1,hue);break;
            case "Terrace":Terraced(x,z,side,wall,hue);break;
            case "Dais":Platform(x,z,wall);break;
            case "Corners":Corners(x,z,wall,hue);break;
            case "Idol":Idol(x,z,h,side,wall,hue);break;
            case "Rock":Cavern(x,z,rock,rng);break;
            case "Garden":
                // The garth: growth and a stone or two down in the hollow.
                foreach(int e in new[]{-1,1})
                {
                    Piece("Sedge",new(e*1.1f,-pit,e*2.2f),e*40,1.8f,1.5f,1.6f);
                    Piece("Sedge",new(-e*.9f,-pit,e*.6f),e*110,1.5f,1.3f,1.5f);
                }
                break;
        }
        void Table(Vector3 at){Piece("MapTable",at,90);Box(at+Vector3.up*.47f,new(1.13f,.94f,2));}
        void Statue(Vector3 at,float yaw){Piece("Saint",at,yaw);Box(at+Vector3.up*2,new(1.3f,4,1.3f));}
        void Slabs(int s){foreach(int e in new[]{-1,1})Piece("Seal",new(s*(x-.42f),0,e*4.9f),s*90,.9f,.8f);}
        // Rows that run the length of the room stop short of the end walls and leave the flank doors' way clear.
        IEnumerable<float> Row(float step,float margin)
        {
            int n=Mathf.Max(1,Mathf.FloorToInt((z-margin-2.6f)/step)+1);
            for(int e=-1;e<=1;e+=2)for(int k=0;k<n;k++)yield return e*(2.6f+k*step);
        }
        foreach(int s in new[]{-1,1})
        {
            if(Taken(s))continue;
            float a=s*(x-2.65f),aisle=s*(flat?Mathf.Max(4.4f,x*.5f):x-1.7f);
            switch(dress)
            {
                case "Bunks":
                    for(int k=0;k<3;k++)Piece("Bunks",new(s*(x-1.15f),0,-4-k*1.75f),90);
                    Box(new(s*(x-1.15f),1,-5.7f),new(1.15f,2,6));
                    if(flat)Table(new(s*4.6f,0,3));
                    break;
                case "Dorm":
                    foreach(int e in new[]{-1,1})
                    {
                        for(int k=0;k<3;k++)Piece("Bunks",new(s*(x-1.15f),0,e*(4+k*1.75f)),90);
                        Box(new(s*(x-1.15f),1,e*5.7f),new(1.15f,2,6));
                    }
                    break;
                case "Cells":
                    foreach(int e in new[]{-1,1})
                    {
                        float v=e*4.9f;
                        Piece("Bars",new(s*(x-3.5f),0,v),90);Box(new(s*(x-3.5f),1.7f,v),new(.16f,3.4f,4));
                        Piece("Bunks",new(s*(x-1.4f),0,v),90);
                    }
                    break;
                case "Racks":
                    foreach(int e in new[]{-1,1})
                    {
                        Piece("Bars",new(s*(x-.8f),0,e*4.9f),90);Box(new(s*(x-.8f),1.7f,e*4.9f),new(.16f,3.4f,4));
                    }
                    if(flat)Table(new(s*4.6f,0,-3));
                    break;
                case "Tables":case "Counting":
                    foreach(float v in Row(2.7f,3.4f))if(flat || Mathf.Abs(v)>3)Table(new(aisle,0,v));
                    if(dress=="Counting")Slabs(s);
                    break;
                case "Alcoves":case "Niches":
                    foreach(int e in new[]{-1,1})
                    {
                        Block(new(s*(x-1.7f),0,e*2.9f),0,2.7f,2.6f,.5f,wall);
                        if(z>=10.5f)Block(new(s*(x-1.7f),0,e*6.6f),0,2.7f,2.6f,.5f,wall);
                        var nook=new Vector3(s*(x-1.3f),0,e*4.75f);
                        if(dress=="Alcoves")Table(nook);
                        else{Piece("Talus",nook,Rand()*360,1.1f,1.2f,1.1f);Box(nook+Vector3.up*.5f,new(1.3f,1,1.3f));}
                    }
                    break;
                case "Saints":
                    if(flat && !Taken(-s)){Statue(new(s*4.8f,0,4.5f),180+s*32);Fire(new(s*4,0,3),hue);}
                    else foreach(int e in new[]{-1,1})Statue(new(s*(x-1.9f),0,e*3.3f),-90*s);
                    break;
                case "Vault":
                    Statue(new(s*4.8f,0,4.5f),180+s*32);
                    Table(new(a,0,-3));
                    break;
                case "Avenue":
                    foreach(float v in Row(3.6f,2.6f))if(Mathf.Abs(v)>2.4f)Statue(new(s*(x-1.9f),0,v),-90*s);
                    break;
                case "Colonnade":
                {
                    float cx=lay=="Hall"?Mathf.Max(4.4f,x*.55f):x-2.65f;
                    foreach(float v in Row(4.2f,5.2f))
                    {
                        Piece("Pier",new(s*cx,0,v),0,1,h/6);Box(new(s*cx,1,v),new(1.24f,2,1.24f));
                    }
                    break;
                }
                case "Arcade":
                    for(int k=-2;k<=2;k++)
                    {
                        float v=k*4.6f;
                        if(Mathf.Abs(v)>z-3.4f)continue;
                        Piece("Rib",new(s*(x-3.2f),0,v),90,1,.82f);
                        foreach(int e in new[]{-1,1})Box(new(s*(x-3.2f),1.2f,v+e*2.3f),new(.7f,2.4f,.7f));
                    }
                    break;
                case "Ruin":
                    foreach(int e in new[]{-1,1})
                    {
                        var at=new Vector3(s*Mathf.Max(4.6f,x*.55f),0,e*Mathf.Max(5.4f,z*.5f));
                        Piece("Ruin",at,Rand()*360);Box(at+Vector3.up,new(1.24f,2,1.24f));
                        Piece("Talus",at+new Vector3(s*1.3f,0,e*.6f),Rand()*360,1.3f,1.2f,1.3f);
                        Piece("Sedge",new(s*(x-1.6f),0,e*3.1f),Rand()*360,1.7f,1.5f,1.5f);
                    }
                    break;
                case "Boulders":
                    foreach(int e in new[]{-1,1})for(int k=0;k<2;k++)
                    {
                        float bx=flat?2.6f+Rand()*(x-4.4f):x-1.4f-Rand()*1.1f;
                        var at=new Vector3(s*bx,0,e*(4.9f+Rand()*Mathf.Max(.1f,z-7.6f)));
                        Piece("Talus",at,Rand()*360,1.2f+Rand()*.7f,1.3f+Rand()*1.1f,1.2f+Rand()*.5f);
                        Box(at+Vector3.up*.6f,new(1.5f,1.2f,1.5f));
                    }
                    break;
                case "Lair":case "Hermit":
                    Piece("Talus",new(a,0,4),45,1.8f,2,1.7f);
                    Piece("Sedge",new(a,0,2),8,2,1.8f,1.6f);
                    break;
                case "Tombs":
                    foreach(float v in Row(3.4f,3.6f))
                    {
                        Block(new(aisle,0,v),90,2.3f,.8f,1.1f,"Vault");
                        Piece("Crypt",new(aisle,.82f,v),0,.3f,1,.61f);
                    }
                    break;
                case "Slabs":Slabs(s);break;
            }
        }
        // What belongs to the room as a whole.
        switch(dress)
        {
            case "Ring":
            {
                float ring=Mathf.Min(x,z)-3.6f;
                for(int k=0;k<6;k++)
                {
                    float turn=30+k*60;
                    Statue(Quaternion.Euler(0,turn,0)*Vector3.forward*ring,turn+180);
                }
                break;
            }
            case "Cage":
            {
                var half=DaisHalf(x,z);
                foreach(int e in new[]{-1,1})
                {
                    var at=new Vector3(0,KistaRooms.Dais,e*(half.y-.3f));
                    Piece("Bars",at,0);Box(at+Vector3.up*1.7f,new(4,3.4f,.16f));
                }
                break;
            }
            case "Seat":
            {
                var at=new Vector3(side*(x-1.5f),KistaRooms.Terrace,0);
                Piece("Seat",at,-90*side,.8f,.5f,.8f);Box(at+Vector3.up*.8f,new(1.3f,1.6f,1.7f));
                foreach(int e in new[]{-1,1})Statue(new(-side*(x-1.9f),0,e*3.3f),90*side);
                break;
            }
            case "Hermit":
                Statue(new(-(x-2.2f),0,-z*.45f),70);
                Fire(new(-(x-3.6f),0,-z*.45f+1.3f),hue);
                break;
        }
        // Breakable crates, barrels and pots along the walls (Breakable.cs, phase-x); its own random numbers.
        Breakable.Furnish(group,r.id,dress,x,z,pit);
        // Small things on the floor and marks on it that say what the room was for (RoomClutter.cs, phase-x); visual only.
        RoomClutter.Furnish(group,r.id,r.theme,dress,x,z,pit);
    }
}
