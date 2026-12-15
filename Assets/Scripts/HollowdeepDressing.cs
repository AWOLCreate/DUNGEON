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

    bool Free(Vector2 p,float r,bool wall=false)
    {
        if(!wall && Mathf.Abs(p.x)+r>hx-.6f || Mathf.Abs(p.y)+r>hz-.6f)return false;
        if(Mathf.Abs(p.x)<2.7f+r || Mathf.Abs(p.y)<2.7f+r)return false;
        if(Mathf.Abs(p.x)<4.6f+r && p.y>.9f-r && p.y<5.1f+r)return false;
        if(Mathf.Abs(Mathf.Abs(p.x)-3.6f)<.9f+r && Mathf.Abs(Mathf.Abs(p.y)-(hz-1.67f))<.9f+r)return false;
        if(Mathf.Abs(Mathf.Abs(p.x)-(hx-2.65f))<.9f+r && Mathf.Abs(Mathf.Abs(p.y)-(hz-3))<.9f+r)return false;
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
    // A spot against a side wall (x = +-hx), facing into the room.
    (Vector3 at,float yaw)? Wall(float r,float depth)
    {
        for(int i=0;i<20;i++)
        {
            float s=dress.NextDouble()<.5?-1:1;
            var p=new Vector2(s*(hx-.5f-depth),((float)dress.NextDouble()*2-1)*(hz-r-1));
            if(!Free(p,r,true))continue;
            taken.Add((p,r));return (new Vector3(p.x,0,p.y),s>0?-90:90);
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
        for(int i=0;i<n;i++)
        {
            var w=Wall(1.1f,.55f);if(w==null)continue;var (at,yaw)=w.Value;
            var o=Solid("Lode",at,yaw+(float)dress.NextDouble()*40-20,1);
            if(o){o.name="Deposit";deposits.Add((index,o));}
        }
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
    void Track(int index,bool cart)
    {
        // A run of track along one side wall with a parked cart: a loading line.
        float s=dress.NextDouble()<.5?-1:1,x=s*(hx-2.2f);
        if(!Free(new Vector2(x,hz*.55f),1) || !Free(new Vector2(x,-hz*.55f),1))return;
        int n=Mathf.Max(1,Mathf.FloorToInt((2*hz-8)/4));
        for(int k=0;k<n;k++)
        {
            float v=-hz+4+k*4+2;
            if(Mathf.Abs(v)<2.8f)continue;
            Piece("Rail",new(x,.01f,v));
        }
        taken.Add((new Vector2(x,hz*.55f),1.1f));taken.Add((new Vector2(x,-hz*.55f),1.1f));
        if(cart)
        {
            var c=Solid("Cart",new(x,0,hz*.55f),0);
            if(c){c.name="Cart";fixtures.Add((index,c,"cart"));}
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
    partial void DressModule(KistaPlan.Room r,int index,float x,float z)
    {
        taken.Clear();hx=x;hz=z;gallery=r.theme=="Gallery";
        dress=plan.Stream(1300+index);
        if(r.theme=="Throne"){Arena(r,index);return;}
        Color crystal=new(.32f,.78f,1),ember=new(1,.42f,.1f),rune=new(.44f,.94f,.88f);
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
                for(int i=0;i<2;i++)Wallpiece("Scaffold",2.1f,2.9f);
                Scatter("Crystal",2,1.1f);Deposit(index,1);break;
            case "Shaft":
                if(Spot(2.9f) is Vector3 shaft)Solid("Headframe",shaft,dress.Next(4)*90,.9f);
                Wallpiece("Scaffold",2.1f,2.9f);Deposit(index,1);break;
            case "Ledge":
                Wallpiece("Scaffold",2.1f,2.9f,1,2);Scatter("Crystal",2,1.1f);Deposit(index,1);break;
            case "Grotto":
                for(int i=0;i<3;i++)if(Spot(1.1f) is Vector3 p){Solid("Crystal",p,dress.Next(360),.6f);if(i==0)Glow(p+Vector3.up,crystal,6,1.8f);}
                Deposit(index,1);break;
            case "CrystalSeam":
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
                Wallpiece("Scaffold",2.1f,2.9f,1,2);Scatter("Channel",2,2.2f);Wallpiece("Pipe",.5f,2.1f);break;
            case "Engine":
                Wallpiece("Gear",.5f,1.7f,1.2f,3);Wallpiece("Pipe",.5f,2.1f,1,2);if(Spot(1.6f) is Vector3 e)Solid("Seat",e,dress.Next(4)*90);
                Wallpiece("LeverBase",.4f,.6f,1,1,0,"Lever",index);break;
            case "Vault":
                Stack(3);Wallpiece("Bars",.2f,2.1f,1,2);Deposit(index,1);break;
            case "Dig":
                Scatter("Heap",3,1);Deposit(index,2);Wallpiece("Scaffold",2.1f,2.9f);
                if(Spot(1.2f) is Vector3 m)Solid("Monolith",m+Vector3.down*3.5f,dress.Next(90),1);
                break;
            case "Exposure":
                for(int i=0;i<4;i++)if(Spot(1.2f) is Vector3 p){Solid("Monolith",p+Vector3.down*(float)dress.NextDouble()*2.5f,dress.Next(90));if(i<2)Glow(p+Vector3.up*2.5f,rune,7,2);}
                Deposit(index,1);break;
            case "Pit":
                Scatter("Talus",2,1.4f,1.3f);Scatter("Heap",2,1);Deposit(index,2);break;
            case "Approach":
                for(int i=0;i<2;i++)if(Spot(1.2f) is Vector3 p){Solid("Monolith",p,dress.Next(90));Glow(p+Vector3.up*3,rune,8,2);}
                Scatter("Channel",1,2.2f);break;
        }
    }
    // The boss arena keeps the throne builder's shape (it is replaced by the Eternal Foundry in milestone 14); this lines it with furnaces.
    void Arena(KistaPlan.Room r,int index)
    {
        foreach(int s in new[]{-1,1})
        {
            var f=Solid("Furnace",new(s*(hx-2.2f),0,-hz+6),s>0?-90:90,1.4f);
            if(f)Glow(new(s*(hx-4),1.4f,-hz+6),new(1,.42f,.1f),12,3);
        }
    }
}

// A decorative light that only renders near the local player: the dressing adds many, the forward renderer wants few.
public sealed class NearLight:MonoBehaviour
{
    Light lamp;float next;
    void Awake(){lamp=GetComponent<Light>();}
    void Update()
    {
        if(Time.time<next)return;next=Time.time+.3f+Random.value*.1f;
        var cam=Camera.main;
        lamp.enabled=cam && (cam.transform.position-transform.position).sqrMagnitude<30*30;
    }
}
