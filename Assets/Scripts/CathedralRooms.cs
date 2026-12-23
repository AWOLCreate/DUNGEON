using System;
using System.Collections.Generic;
using UnityEngine;

// The Drowned Cathedral's room types: sixteen floor plans of its own and the two halls kept for its boss. None is a Kista
// room form or a Hollowdeep module. Each is plain data worked out from the room's size: a height for every half-metre of
// floor, the things that stand on it and where the water lies. CathedralBuilder raises it; the trials walk it.
public sealed class CathedralShape
{
    public const float Cell=.5f,Rise=.175f;
    // Something solid on the floor: a kit piece (or none, for masonry the builder draws itself), its middle at floor height.
    public struct Block{public string key;public Vector3 at;public float yaw,scale,width,depth,height;}
    public string module;
    public float hx,hz;                 // half the room
    public int nx,nz;
    public float[] top;                 // floor height, cell by cell: [i+j*nx], from the west and south walls
    public float cut;                   // how far the deepest floor lies below the doors; 0 for a dry room
    public float middle;                // the floor's height at the middle, where the den and the spoils lie
    public readonly List<Block> blocks=new();
    public readonly List<Vector3> fires=new();
    public Vector3? wheel,chest;
    public bool glass;                  // windows in the walls without doors
    public bool rose;                   // a great round one, in the first wall that has none
    public float At(float x,float z)
    {
        int i=Mathf.Clamp(Mathf.FloorToInt((x+hx)/Cell),0,nx-1),j=Mathf.Clamp(Mathf.FloorToInt((z+hz)/Cell),0,nz-1);
        return top[i+j*nx];
    }
}

// The High Altar as a place to fight in. Measures in metres, from the middle of the room; the altar is at +z.
public static class CathedralHall
{
    // The sunken basin, its eight piers and the two wheels on the dry aisles.
    public const float BasinX=12,South=-21,North=15,Deep=.7f,PierX=7.5f,PierScale=1.4f,PierRadius=1.12f,WheelZ=-3,Dais=12;
    public static readonly float[] PierZ={-16,-7,2,11};
}

public static class CathedralRooms
{
    // region: 0 the Tide Steps, 1 the Sunken Nave, 2 the Reliquary Deep. The first is always the entrance; the last two of
    // the last region are the boss's approach and arena (KistaPlan.Dress).
    public static readonly string[][] Themes={
        new[]{"Tide Porch","Font Court","Tidal Crossing","Island Shrine","Bellfall","Drowned Library"},
        new[]{"Sunken Nave","Choir Stalls","Chapter House","Causeway","Glass Maze","Runnels"},
        new[]{"Moat Hall","Spiral Vault","Tomb Rows","Pillar Cistern","Chapter House","Causeway","Flooded Crypt","Fallen Belfry","Organ Hall","Rose Chapel","Procession","High Altar"}};
    // The floor beside each door is always level with it. North and south landings are wide: the fires, and the sluice wheel, stand there.
    public const float Landing=2,Side=2.5f,Wide=4.5f;

    const float S=CathedralShape.Cell,R=CathedralShape.Rise;
    // A flight going down, d metres past its head: half-metre treads.
    static float Down(float d,float depth)=>d<0?0:-Mathf.Min(depth,R*(Mathf.Floor(d/S+.001f)+1));

    static readonly (string key,float w,float d,float h)[] sizes={
        ("Pew",2.3f,.8f,1.3f),("Font",1.3f,1.3f,1.1f),("Altar",2.9f,1.4f,1.4f),("Bell",2.2f,1.9f,2),("Organ",3.7f,1.6f,4.9f),("Candles",.9f,.7f,1.4f),
        ("Column",3,1.2f,.9f),("Tomb",2.6f,1.3f,1.2f),("Shelf",2.3f,.6f,2.4f),("Coral",1.2f,1,1),("Saint",1.9f,1.8f,4.7f),("Pier",1.5f,1.5f,6),
        ("Ruin",1.5f,1.5f,2.3f),("Glass",2.4f,.5f,3.9f),("MapTable",2,1.2f,1.1f),("Seat",2.2f,2,6.6f),("Bunks",2.3f,1.1f,2.3f),("Talus",2.4f,1.7f,1),
        // The saints a man's size and a little over, off their plinths (MarbleStatue): whole, without a head, broken open, and a heap of one.
        ("SaintBlessing",1.3f,1.25f,2.5f),("SaintPraying",1.3f,1.25f,2.5f),("SaintPointing",1.3f,1.35f,2.5f),("SaintReaching",1.35f,1.35f,2.4f),("SaintHushing",1.3f,1.25f,2.4f),("SaintClutching",1.3f,1.25f,2.35f),
        ("BellFrame",2.4f,1.05f,2.9f),("Ark",2.1f,1.25f,1.8f),("Timbers",3.7f,2,.9f),
        ("SaintHeadless",1.3f,1.25f,2),("SaintOpened",1.4f,1.3f,1.3f),("SaintRubble",2.1f,2.1f,.8f)};

    static CathedralShape.Block Of(string key,float x,float y,float z,float yaw,float scale=1)
    {
        foreach(var s in sizes)if(s.key==key)return new CathedralShape.Block{key=key,at=new Vector3(x,y,z),yaw=yaw,scale=scale,width=s.w*scale,depth=s.d*scale,height=s.h*scale};
        throw new ArgumentException("no such piece: "+key);
    }

    public static CathedralShape Make(string module,float width,float length,int seed)
    {
        float hx=width*.5f,hz=length*.5f;
        var s=new CathedralShape{module=module,hx=hx,hz=hz,nx=Mathf.RoundToInt(width/S),nz=Mathf.RoundToInt(length/S)};
        s.top=new float[s.nx*s.nz];
        var rng=new System.Random(seed);
        int hand=rng.Next(2)==0?-1:1;       // which way round a lopsided room stands
        void Put(string key,float x,float z,float yaw=0,float scale=1)=>s.blocks.Add(Of(key,x,s.At(x,z),z,yaw,scale));
        // Only where all of its foot stands on one level, clear of the doors' landings and of everything already there.
        bool Fits(string key,float x,float z,float yaw=0,float scale=1)
        {
            var b=Of(key,x,0,z,yaw,scale);bool turned=Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(0,yaw))-90)<45;
            float w=(turned?b.depth:b.width)*.5f,d=(turned?b.width:b.depth)*.5f;
            if(Mathf.Abs(x)+w>hx-.4f || Mathf.Abs(z)+d>hz-.4f)return false;
            if(Mathf.Abs(x)-w<Wide+.2f && Mathf.Abs(z)+d>hz-Landing || Mathf.Abs(z)-d<Side && Mathf.Abs(x)+w>hx-Landing-.6f)return false;
            float level=s.At(x,z);
            for(float a=-w;a<=w+.01f;a+=w)for(float c=-d;c<=d+.01f;c+=d)if(Mathf.Abs(s.At(x+a,z+c)-level)>.01f)return false;
            foreach(var o in s.blocks)
            {
                bool t=Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(0,o.yaw))-90)<45;
                if(Mathf.Abs(o.at.x-x)<w+(t?o.depth:o.width)*.5f+.1f && Mathf.Abs(o.at.z-z)<d+(t?o.width:o.depth)*.5f+.1f)return false;
            }
            return true;
        }
        void Try(string key,float x,float z,float yaw=0,float scale=1){if(Fits(key,x,z,yaw,scale))Put(key,x,z,yaw,scale);}
        // Where a room's spoils and its den lie, which nothing may stand on.
        static bool Lies(string key,float x,float z){var b=Of(key,x,0,z,0);float r=Mathf.Sqrt(b.width*b.width+b.depth*b.depth)*.5f+.26f;foreach(float u in new[]{-3f,0,3})if((x-u)*(x-u)+(z-3)*(z-3)<r*r)return true;return x*x+z*z<r*r;}
        // A saint wherever of these places there is room for it first, looking at a place: which of a few ways it stands is the room's own luck.
        bool Saint(string of,(float x,float z)[] at,float tx=0,float tz=0)
        {
            var ways=of.Split(' ');string key="Saint"+ways[rng.Next(ways.Length)];
            foreach(var (x,z) in at)
            {
                // To the nearest eighth of a turn: they were set up with a square, once.
                float yaw=Mathf.Round(Mathf.Atan2(tx-x,tz-z)*Mathf.Rad2Deg/45)*45;if(!Fits(key,x,z,yaw) || Lies(key,x,z))continue;Put(key,x,z,yaw);return true;
            }
            return false;
        }
        (float x,float z)[] Corner(int a,int b,float inx=1.35f,float inz=1.35f)=>new[]{(a*(hx-inx),b*(hz-inz)),(a*(hx-inx),b*(hz-inz-1.2f)),(a*(hx-inx-1.2f),b*(hz-inz)),(a*(hx-inx),b*(hz-inz-2.4f))};
        void Floor(Func<float,float,float> height)
        {
            for(int j=0;j<s.nz;j++)for(int i=0;i<s.nx;i++)
            {
                float x=-hx+(i+.5f)*S,z=-hz+(j+.5f)*S,u=Mathf.Abs(x),v=Mathf.Abs(z);
                bool door=v>hz-Landing && u<Wide || u>hx-Landing && v<Side;
                s.top[i+j*s.nx]=door?0:height(x,z);
            }
        }
        switch(module)
        {
            // ---- The Tide Steps ----------------------------------------------------------------------------------------
            // The way in: tide pools fill the four corners behind a kerb, stepped on their inner side.
            case "Tide Porch":
                Floor((x,z)=>Mathf.Abs(z)>3?Down(Mathf.Abs(x)-(hx-3.5f),.7f):0);
                Try("Saint",-hx+1.6f,-hz+2.8f,45);
                // The first ones anybody meets keep the way in on either side, and there are candles by them for the taking.
                foreach(int a in new[]{-1,1})Saint(a==hand?"Praying":"Blessing",new[]{(a*2.7f,hz-2.75f),(a*3.2f,hz-3.4f)},a*2.7f,-hz);
                foreach(int a in new[]{hand,-hand}){if(!Fits("Candles",a*2.6f,-hz+2.7f))continue;Put("Candles",a*2.6f,-hz+2.7f);break;}
                break;
            // Four small stone basins in a ring round an open court, a font standing in each.
            case "Font Court":
            {
                float cx=Mathf.Max(5,hx*.5f+1),cz=Mathf.Max(5,hz*.5f+.5f);
                Floor((x,z)=>{float a=Mathf.Max(Mathf.Abs(Mathf.Abs(x)-cx),Mathf.Abs(Mathf.Abs(z)-cz));return a<1.5f?Down(1.49f-a,.35f):0;});
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Put("Font",a*cx,b*cz);
                Saint("Praying Blessing",Corner(hand,1));Saint("Praying Reaching",Corner(-hand,-1));Saint("Headless",Corner(-hand,1));
                s.glass=true;break;
            }
            // Two causeways meet in the middle; the sea has the four quarters between them.
            case "Tidal Crossing":
                Floor((x,z)=>Down(Mathf.Min(Mathf.Abs(x)-2.5f,Mathf.Abs(z)-2.5f),.7f));
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})if(a!=hand || b<0)Try("Ruin",a*(hx-2),b*(hz-3.2f));
                // One of them has gone in up to the waist, on its way to somebody.
                {float u=2.5f+(hx-2.5f)*.5f,v=2.5f+(hz-2.5f)*.5f;Saint("Reaching Pointing",new[]{(hand*u,-v),(hand*(u-.6f),-v),(hand*u,-v+.6f)});}
                break;
            // An island ringed by a moat, reached by two narrow bridges.
            case "Island Shrine":
                Floor((x,z)=>{float u=Mathf.Abs(x),v=Mathf.Abs(z);
                    if(u<3.5f && v<3.5f || u<1.5f)return 0;
                    return Down(Mathf.Min(hx-2.5f-u,hz-2.5f-v)-.01f,.7f);});
                foreach(int a in new[]{-1,1})Try("Candles",a*2.8f,-2.8f);
                Saint("Praying",new[]{(hand*2.75f,.5f),(hand*2.75f,1)});Saint("Blessing Clutching",new[]{(-hand*2.75f,.5f),(-hand*2.75f,1)});
                s.glass=true;break;
            // A bell came through the roof here and the floor went with it: a round crater off to one side.
            case "Bellfall":
            {
                float cx=hand*Mathf.Max(5,hx-4.5f),cz=Mathf.Max(5,hz-4.5f);
                Floor((x,z)=>Down(3.8f-Mathf.Sqrt((x-cx)*(x-cx)+(z-cz)*(z-cz)),1.05f));
                Put("Bell",cx,cz,hand*30);
                Try("Talus",-hand*(hx-2.2f),-hz+3.6f,40);Try("Column",-hand*(hx-2.6f),hz-3.4f,0);
                // What the bell did to one of them, and another that was missed.
                Saint("Rubble",new[]{(cx-hand*4.9f,cz-1.5f),(cx-hand*4.9f,cz-3),(-hand*3,cz-3.4f)},cx,cz);Saint("Reaching Hushing",new[]{(-hand*(hx-1.4f),3.6f),(-hand*(hx-1.4f),4.6f),(hand*(hx-1.4f),-hz+3.6f)},cx,cz);break;
            }
            // Book stacks stand in ranks across the hall, each rank broken by lanes at the middle and the walls.
            case "Drowned Library":
                Floor((x,z)=>0);
                for(float v=5.6f;v<hz-2.6f;v+=3)foreach(int b in new[]{-1,1})foreach(int a in new[]{-1,1})
                    for(float u=3.9f;u<hx-2.4f;u+=2.3f)Try("Shelf",a*u,b*v,b>0?180:0);
                Try("MapTable",-hand*(hx-2),-3.6f,90);
                // Quiet, please.
                Saint("Hushing",new[]{(hand*2.6f,3.4f),(hand*2.9f,2.9f),(hand*3.6f,3.4f)},0,-hz);Saint("Hushing Pointing",new[]{(-hand*2.6f,-3.4f),(-hand*2.9f,-2.9f),(-hand*3.6f,-3.4f)},0,hz);break;
            // ---- The Sunken Nave ---------------------------------------------------------------------------------------
            // The whole length of the nave lies under the tide. Steps go down at each end; dry aisles run along both sides behind piers.
            case "Sunken Nave":
            {
                float w=Mathf.Min(hx-3.5f,6);
                Floor((x,z)=>Mathf.Abs(x)<w?Down(hz-2.5f-Mathf.Abs(z)-.01f,1.4f):0);
                for(float v=3.4f;v<hz-2.4f;v+=4)foreach(int b in new[]{-1,1})foreach(int a in new[]{-1,1})Try("Pier",a*(w+.85f),b*v);
                // Between the piers, their backs to the wall, looking at the water.
                if(hx-w>4.4f)foreach(int a in new[]{-1,1})for(float v=5.4f;v<hz-2.8f;v+=8){Saint("Praying Blessing Reaching Headless",new[]{(a*(hx-1.05f),a*hand*v),(a*(hx-1.05f),a*hand*(v+.4f))},0,a*hand*v);}
                s.glass=true;break;
            }
            // Two banks of stalls climb away from a middle aisle, facing each other, with the organ at one end.
            case "Choir Stalls":
                Floor((x,z)=>{float u=Mathf.Abs(x),v=Mathf.Abs(z);return v>3 && v<hz-2.5f && u>4.5f?R*(Mathf.Floor(Mathf.Min(u-4.5f,3.9f)/1f)+1):0;});
                foreach(int a in new[]{-1,1})for(float u=5;u<Mathf.Min(hx-1,8.5f);u+=1)
                    if(Mathf.RoundToInt(u-5)%2==0)for(float v=4.3f;v+1.2f<hz-2.5f;v+=3.7f)foreach(int b in new[]{-1,1})Try("Pew",a*u,b*v,-a*90);
                Saint("Blessing",Corner(hand,1));Saint("Hushing Praying",Corner(-hand,1));
                s.glass=true;break;
            // Eight sides, eight piers and a round pool: where the canons sat in judgement.
            case "Chapter House":
            {
                Floor((x,z)=>{float d=Mathf.Sqrt(x*x+z*z);return d<4.5f?Down(4.49f-d,1.05f):0;});
                const float c=3.5f;
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
                    s.blocks.Add(new CathedralShape.Block{key="Wall",at=new Vector3(a*(hx-c*.5f),0,b*(hz-c*.5f)),yaw=Mathf.Atan2(a,b)*Mathf.Rad2Deg,scale=1,width=c*1.4142f+.3f,depth=.69f,height=1});
                for(int k=0;k<8;k++){float t=(22.5f+45*k)*Mathf.Deg2Rad;Try("Pier",Mathf.Sin(t)*5.9f,Mathf.Cos(t)*5.9f,0,.7f);}
                // The canons sat in judgement; these still do.
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})if(a!=hand || b<0)Saint("Pointing",new[]{(a*(hx-3.1f),b*(hz-3.1f)),(a*(hx-3.5f),b*(hz-3.5f)),(a*5,b*5)});
                break;
            }
            // The floor has gone under. A dry quay along one side joins three of the doors; the fourth stands off across the water.
            case "Causeway":
            {
                Floor((x,z)=>{float v=Mathf.Abs(z);
                    if(x*hand>hx-4.5f)return 0;
                    if(v>hz-3.5f && x*hand>-4.5f && x*hand<hx-2.3f)return 0;
                    // Steps: from the far door's landing, and off the end of the way at the north.
                    float y=-1.4f;
                    // Steps down: from the far door's landing, and from the middle of each end of the way.
                    if(v<Side && x*hand<0)y=Mathf.Max(y,Down(x*hand+hx-Landing,1.4f));
                    if(Mathf.Abs(x)<1.25f && v<hz-3.5f)y=Mathf.Max(y,Down(hz-3.51f-v,1.4f));
                    return y;});
                // On the quay, pointing over the water at the door that stands off by itself.
                Saint("Pointing",new[]{(hand*(hx-1.2f),3.6f),(hand*(hx-1.2f),4.6f),(hand*(hx-1.2f),-3.8f)},-hand*hx,0);Saint("Praying Clutching",new[]{(hand*(hx-1.2f),-5.6f),(hand*(hx-1.2f),-4.4f)},-hand*hx,-5.6f);
                break;
            }
            // Leaded screens as tall as two men stand across the hall by turns, so the way through winds from side to side.
            case "Glass Maze":
                Floor((x,z)=>0);
                for(float v=5.2f,k=0;v<hz-2.4f;v+=3.2f,k++)foreach(int b in new[]{-1,1})
                {
                    int from=(k%2==0?hand:-hand)*b;
                    for(float u=hx-1.6f;u>-(hx-3.8f);u-=2.4f)Try("Glass",from*u,b*v,b>0?180:0);
                    // At the blind end of a lane, where nobody looks until he has gone wrong.
                    if((k+(b>0?0:1))%2==0)Saint("Reaching Clutching Hushing Blessing",new[]{(from*(hx-1.2f),b*(v+1.6f)),(from*(hx-1.6f),b*(v+1.6f))},-from*hx,b*(v+1.6f));
                }
                break;
            // Two stone runnels carry the tide the length of the hall on either side of the middle, stepped at their inner ends.
            case "Runnels":
                Floor((x,z)=>{float u=Mathf.Abs(x),v=Mathf.Abs(z);return u>3 && u<5.5f && v<hz-2?Down(v-Side,.7f):0;});
                if(hx>=10)for(float v=3.8f;v<hz-2.4f;v+=3.4f)foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Try("Tomb",a*(hx-1.2f),b*v,a*-90);
                Saint("Praying",new[]{(hand*2.1f,hz-2.9f),(hand*2.1f,hz-3.6f)},0,-hz);Saint("Praying Headless",new[]{(-hand*2.1f,-hz+2.9f),(-hand*2.1f,-hz+3.6f)},0,hz);
                s.glass=true;break;
            // ---- The Reliquary Deep ------------------------------------------------------------------------------------
            // A deep moat under all four walls and a dry platform in the middle; each door has its bridge.
            // Steps go down beside two of the bridges, along the longer walls.
            case "Moat Hall":
                Floor((x,z)=>{float u=Mathf.Abs(x),v=Mathf.Abs(z);bool a=u>hx-3,b=v>hz-3;
                    if(!a && !b)return 0;
                    if(a && !b && v<Side || b && !a && u<Side)return 0;
                    return Down(hz>=hx?v-Side:u-Wide,1.4f);});
                foreach(int a in new[]{-1,1})Try("Candles",a*(hx-3.8f),-a*(hz-3.9f));
                foreach(int a in new[]{-1,1})Saint("Clutching Reaching Blessing",new[]{(a*(hx-3.9f),a*(hz-3.9f)),(a*(hx-4.3f),a*(hz-4.3f))});
                s.chest=new Vector3(hand*(hx-1.5f),0,hz-1.5f);s.glass=true;break;
            // Down round two sides of a square, then round two more: each turn of the way hides the next.
            case "Spiral Vault":
                Floor((x,z)=>{float X=x*hand,u=Mathf.Abs(x),v=Mathf.Abs(z);
                    if(u>=5 || v>=5)return 0;
                    if(u>=3 || v>=3)return z<-3?Down(X+3,.7f):-.7f;
                    return -.7f+(z>1?Down(X+3,.7f):-.7f);});    // two metres wide: any narrower and a room set askew loses its way down
                if(hx>=10 && hz>=10)foreach(int a in new[]{-1,1})Try("Saint",a*(hx-1.5f),a*(hz-3.4f),-a*90);
                Saint("Pointing Hushing",Corner(-hand,1));Saint("Opened",Corner(hand,-1));
                break;
            // The dead in ranks: long tomb-walls run with the hall and leave narrow walks between them.
            case "Tomb Rows":
                Floor((x,z)=>0);
                for(float u=4.2f;u<hx-1.4f;u+=3)foreach(int a in new[]{-1,1})for(float v=3.8f;v+1.2f<hz-1.6f;v+=2.3f)foreach(int b in new[]{-1,1})Try("Bunks",a*u,b*v,-a*90);
                // One at the head of the walk and one at its foot, for whoever lies here; and one that has been opened from inside.
                Saint("Praying",new[]{(hand*2.2f,hz-2.8f),(hand*2.2f,hz-3.6f)},0,0);Saint("Praying Clutching",new[]{(-hand*2.2f,-hz+2.8f),(-hand*2.2f,-hz+3.6f)},0,0);Saint("Opened Rubble",new[]{(-hand*2.2f,hz-2.9f),(-hand*1.9f,hz-3.7f)},0,0);
                break;
            // The great cistern: a forest of piers standing in the water, with only the doors' landings dry.
            case "Pillar Cistern":
                Floor((x,z)=>{float u=Mathf.Abs(x),v=Mathf.Abs(z);
                    float end=Mathf.Max(u-Wide,hz-Landing-v),side=Mathf.Max(v-Side,hx-Landing-u);
                    return Down(Mathf.Min(end,side),.7f);});
                for(float u=4;u<hx-1.2f;u+=4)for(float v=4;v<hz-1.2f;v+=4)foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Try("Pier",a*u,b*v);
                // Standing in the water between the piers.
                Saint("Reaching",new[]{(hand*5.9f,1.9f),(hand*5.9f,-1.9f),(hand*2,5.9f)});Saint("Headless Hushing",new[]{(-hand*2,-5.9f),(-hand*5.9f,-1.9f)});
                break;
            // The burial floor itself has gone under. The dead lie on their own plinths, by turns, and the way winds between them.
            case "Flooded Crypt":
            {
                float px=1.75f,pz=1;var plinths=new List<Vector2>();
                for(float v=4.5f,k=0;v+pz<hz-Landing-1.9f;v+=3.5f,k++)foreach(int b in new[]{-1,1})
                    for(float u=(k%2==0?3.5f:6.5f)-((b>0)==(hand>0)?0:1);u+px<hx-1.4f;u+=6)foreach(int a in new[]{-1,1})plinths.Add(new Vector2(a*u,b*v));
                Floor((x,z)=>{float u=Mathf.Abs(x),v=Mathf.Abs(z);
                    foreach(var p in plinths)if(Mathf.Abs(x-p.x)<px && Mathf.Abs(z-p.y)<pz)return 0;
                    return Down(Mathf.Min(Mathf.Max(u-Wide,hz-Landing-v),Mathf.Max(v-Side,hx-Landing-u)),.7f);});
                int open=0;foreach(var p in plinths){if(open++%5==4 && Fits("SaintOpened",p.x,p.y))Put("SaintOpened",p.x,p.y,p.x<0?90:-90);else Try("Tomb",p.x,p.y,0);}
                s.glass=true;break;
            }
            // The bell chamber came down through three floors and four of its bells still hang. They keep something shut (ChoirBells).
            case "Fallen Belfry":
                Floor((x,z)=>{float d=Mathf.Max(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z)),(Mathf.Abs(x)+Mathf.Abs(z))*.75f);return Down(3.99f-d,.7f);});
                foreach(int b in new[]{-1,1})foreach(int a in new[]{-1,1})Put("BellFrame",a*(hx-1.9f),b*4.2f,-a*90);
                // The shrine they keep stands in a corner by the way in or the way out, looking across at them all.
                Put("Ark",hand*(hx-1.45f),hz-1.05f,180);
                Try("Timbers",-hand*(hx-2.6f),hz-2.6f,-hand*35);Try("Timbers",-hand*(hx-2.8f),-hz+2.8f,hand*40);
                Saint("Rubble Opened",new[]{(hand*(hx-1.5f),-hz+1.6f),(hand*(hx-1.5f),-hz+2.4f)});
                // Somebody still keeps candles by the shrine, and where the tower was the day comes down (CathedralBuilder).
                Try("Candles",hand*(hx-3.4f),hz-1.4f,180);Try("Candles",-hand*(hx-1.4f),hz-5.6f,0);Try("Candles",-hand*(hx-1.4f),-hz+5.6f,0);
                s.glass=true;break;
            // Three organs on each side with the sea in the channels between them, like the pipes: each shorter than the last.
            case "Organ Hall":
            {
                Floor((x,z)=>{float u=Mathf.Abs(x),v=Mathf.Abs(z)-3;if(v<0 || Mathf.Abs(z)>hz-Landing-1)return 0;
                    int k=(int)(v/3.5f);return v-k*3.5f<2 && u<hx-3-k?Down(u-2.5f,.7f):0;});
                for(float v=5.4f;v+1.9f<hz-1;v+=5)foreach(int b in new[]{-1,1})foreach(int a in new[]{-1,1})Try("Organ",a*(hx-1.3f),b*v,-a*90);
                Try("Candles",hand*2,-hz+3);Saint("Hushing Praying",new[]{(-hand*1.7f,-hz+3),(-hand*2.2f,-hz+3)},0,-hz);
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Try("Candles",a*(hx-1.1f),b*2.4f,-a*90);
                s.glass=true;break;
            }
            // The wall is a rose of glass and the floor is another: six petals of sea about a dry eye.
            case "Rose Chapel":
            {
                float far=Mathf.Min(Mathf.Min(hx,hz)-2.4f,8);
                Floor((x,z)=>{float d=Mathf.Sqrt(x*x+z*z);if(d>far || d<2.4f)return 0;
                    float a=Mathf.Repeat(Mathf.Atan2(x,z)*Mathf.Rad2Deg+30,60)-30,edge=d*Mathf.Sin((30-Mathf.Abs(a))*Mathf.Deg2Rad)-.6f;return Down(Mathf.Min(edge,far-d),.7f);});
                foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Saint("Praying Blessing Reaching",new[]{(a*(hx-1.35f),b*(hz-1.35f)),(a*(hx-1.35f),b*(hz-2.4f)),(a*(hx-2.4f),b*(hz-1.35f))});
                s.rose=true;s.glass=true;break;
            }
            // ---- Kept for the boss: generation places neither until the cathedral has one ------------------------------
            case "Procession":
                Floor((x,z)=>0);
                for(float v=3.6f;v<hz-2.6f;v+=2.8f)foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})Try("Saint",a*(hx-1.5f),b*v,-a*90);
                // Before the great ones stood some of their own size. Something came out of these.
                for(float v=4.4f,k=0;v<hz-3;v+=4.2f,k++)foreach(int b in new[]{-1,1}){int a=((int)k%2==0?hand:-hand)*b;Saint(k%2==0?"Opened":"Rubble Opened",new[]{(a*(hx-4),b*v),(a*(hx-4.4f),b*v)},0,-hz);}
                foreach(int a in new[]{hand,-hand}){if(!Fits("Candles",a*2.6f,-hz+2.8f))continue;Put("Candles",a*2.6f,-hz+2.8f);break;}
                break;
            case "High Altar":
                // A sunken basin to fight in, with eight piers standing in it, dry aisles down both sides and the altar on its steps.
                Floor((x,z)=>{float u=Mathf.Abs(x);
                    if(z>hz-CathedralHall.Dais)return R*Mathf.Min(8,Mathf.Floor((z-(hz-CathedralHall.Dais))/S)+1);
                    return Down(Mathf.Min(CathedralHall.BasinX-u,Mathf.Min(z-CathedralHall.South,CathedralHall.North-z)),CathedralHall.Deep);});
                foreach(float v in CathedralHall.PierZ)foreach(int a in new[]{-1,1})Put("Pier",a*CathedralHall.PierX,v,0,CathedralHall.PierScale);
                Put("Altar",0,hz-5,180,1.8f);Put("Organ",0,hz-1.6f,180,1.7f);
                foreach(int a in new[]{-1,1}){Put("Candles",a*5.6f,hz-6.4f,180,1.4f);Put("Candles",a*9.6f,hz-5.2f,180,1.4f);Put("Saint",a*(hx-2.2f),hz-3.2f,180);}
                s.glass=true;break;
            default:Floor((x,z)=>0);break;
        }
        foreach(float h in s.top)s.cut=Mathf.Max(s.cut,-h);
        s.middle=s.At(.1f,.1f);
        // Where a chest may lie: always under the water, and off the spots the den and the spoils use.
        s.chest=module switch{"Sunken Nave" or "Spiral Vault"=>new Vector3(0,0,-1.1f),"Chapter House"=>new Vector3(0,0,-.75f),
            "Causeway"=>new Vector3(-hand*2,0,-2.4f),"Moat Hall"=>s.chest,_=>null};
        if(s.chest is Vector3 c0)s.chest=new Vector3(c0.x,s.At(c0.x,c0.z),c0.z);
        // Fires on the dry landings north and south; where there is water, the wheel takes one of the four places.
        foreach(int b in new[]{-1,1})foreach(int a in new[]{-1,1})
        {
            var p=new Vector3(a*(module=="High Altar" && b>0?6.4f:3.6f),0,b*(hz-1.1f));p.y=s.At(p.x,p.z);
            // The boss's hall has two wheels of its own (SeaBishopHall).
            if(b<0 && a==hand && s.cut>.4f && module!="High Altar"){p.z-=.35f;s.wheel=p;continue;}   // back against the wall: the landing is only two metres deep
            s.fires.Add(p);
        }
        return s;
    }
}
