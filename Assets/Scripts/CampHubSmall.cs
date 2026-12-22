using System.Collections.Generic;
using UnityEngine;

// Three stops, December 22, 2026: the camp is one fenced place of 14 by 6 metres, with the map table to the west, the fire in the
// middle and the wagon to the east. The training pen lies outside, through the gate in the north side.
// Positions: Art/CorePass/LAYOUT.json, "camp".
public sealed partial class CampHub
{
    const float West=-6.6f,East=7.4f,South=-5.1f,North=.9f,PenEast=1.4f,PenSouth=1.3f,PenNorth=8.1f,GateX=-1.6f;
    public static readonly Vector3 TableSpot=new(-5.2f,0,-2.1f),Lens=new(-5.7f,2.35f,.05f);
    // One leaf of rails across the pen's gate while a bout is on: what fights in the pen stays in it.
    public GameObject Bar {get;private set;}
    public readonly List<Transform> Seats=new();
    readonly List<HubStop> stops=new();
    float emptySince=-1;

    void BuildSmall()
    {
        var ground=Part(transform,"Ground",PrimitiveType.Cube,new Vector3(Centre.x,-.26f,Centre.z),new Vector3(90,.5f,90),Earth,default,true);
        var soil=Resources.Load<Material>("Art/Materials/Ground");
        if(soil)ground.GetComponent<Renderer>().sharedMaterial=soil;
        if(GameObject.Find("Plane") is {} plane && plane.TryGetComponent<Renderer>(out var pr))pr.enabled=false;
        KistaApproach.Planks();

        // Four sides; the north one is open where the pen's gate stands.
        const float t=.5f,h=3.2f;float gate=1;
        Barrier("Palisade N",new((West+GateX-gate)/2-t/4,h/2,North),new(GateX-gate-West+t/2,h,t));
        Barrier("Palisade N",new((GateX+gate+East)/2+t/4,h/2,North),new(East-GateX-gate+t/2,h,t));Walls--;
        Barrier("Palisade S",new((West+East)/2,h/2,South),new(East-West+t,h,t));
        Barrier("Palisade E",new(East,h/2,(South+North)/2),new(t+.1f,h,North-South+t));
        Barrier("Palisade W",new(West,h/2,(South+North)/2),new(t,h,North-South+t));
        var fence=new GameObject("Palisade logs").transform;fence.SetParent(transform,false);
        CoreSet.Fence(fence,new(West,0,North),new(GateX-gate,0,North),180,1);
        CoreSet.Fence(fence,new(GateX+gate,0,North),new(East,0,North),180,2);
        CoreSet.Fence(fence,new(West,0,South),new(East,0,South),0,4);
        CoreSet.Fence(fence,new(West,0,South),new(West,0,North),90,2);
        CoreSet.Place("CampGate",fence,new(East,0,(South+North)/2),-90,new Vector3(.91f,1,1));
        CoreSet.Place("PenGate",fence,new(GateX,0,North));
        CoreSet.Write(fence,"Training pen",new(GateX,1.86f,North-.055f),.03f);

        // The fire and its four seats.
        var fire=Stop(StopKind.Fire,Fire,0,new(0,.36f,0),new(1.5f,.72f,1.5f),.6f);
        Kindle(fire.transform);
        for(int i=0;i<4;i++)
        {
            float yaw=45+90*i;
            var seat=new GameObject("Seat "+(i+1)).transform;seat.SetParent(fire.transform,false);
            seat.SetLocalPositionAndRotation(Quaternion.Euler(0,yaw,0)*Vector3.forward*1.35f,Quaternion.Euler(0,yaw,0));
            CoreSet.Place("LogSeat1",seat);
            CoreSet.Box(seat,"Seat",new(0,.23f,0),new(.82f,.46f,.42f));
            Seats.Add(seat);
        }
        // The caravan's stores, beside the wagon's step.
        var stores=Stop(StopKind.Caravan,new(-1.6f,0,-4.6f),180,new(-.4f,.44f,0),new(1.14f,.88f,.68f),.7f);
        CoreSet.Place("CaravanStores",stores.transform);
        CoreSet.Box(stores.transform,"Gear stand",new(.68f,.9f,0),new(.5f,1.8f,.5f));
        // The board behind the map table, with the party's roll on its slate.
        var board=new GameObject("Camp Board").transform;board.SetParent(transform,false);
        board.SetPositionAndRotation(new(-6.2f,0,-2.1f),Quaternion.Euler(0,-90,0));
        CoreSet.Place("CampBoard",board);
        CoreSet.Box(board,"Board",new(0,1.2f,0),new(2.6f,2.4f,.2f));
        roll=CoreSet.Write(board,"",new(-.62f,1.5f,-.05f),.0125f);

        CaravanDressing.Dress();
        // The map table sends the party on its way now: the caravan's own two posts are put away.
        foreach(var b in FindObjectsByType<TravelButton>(FindObjectsSortMode.None))
            b.gameObject.SetActive(false);
        Pen();
        // The old places, kept as the services their stops call.
        Station(CampPost.Muster,"Muster Roll",Fire,0,Vector3.one,1);
        Station(CampPost.Tome,"Campaign Tome",Fire,0,Vector3.one,1);
        Station(CampPost.Quartermaster,"Quartermaster's Chest",stores.transform.position,0,Vector3.one,1);
        Station(CampPost.Bell,"Muster Bell",TableSpot,0,Vector3.one,1);
        foreach(var p in FindObjectsByType<PlayerAttack>(FindObjectsSortMode.None))
            if(!p.TryGetComponent<NetworkTraveller>(out _) && Vector3.ProjectOnPlane(p.transform.position,Vector3.up).magnitude<3)
                p.transform.rotation=Quaternion.Euler(0,-118,0);
    }
    // The map table is set down by its own script when the scene has loaded; its stop is this camp's.
    void Start()
    {
        if(!Small)return;
        HubStop table=null;
        if(ExpeditionTable.Current)
        {
            var o=ExpeditionTable.Current.gameObject;
            table=o.AddComponent<HubStop>();table.kind=StopKind.Table;stops.Add(table);
        }
        HubStop At(StopKind k)=>stops.Find(s=>s.kind==k);
        foreach(var s in Stations)
        {
            var to=At(s.kind switch{CampPost.Muster=>StopKind.Fire,CampPost.Tome=>StopKind.Fire,CampPost.Quartermaster=>StopKind.Caravan,CampPost.Bell=>StopKind.Table,_=>StopKind.Leave});
            if(to)to.Adopt(s);
        }
    }
    HubStop Stop(StopKind kind,Vector3 at,float yaw,Vector3 centre,Vector3 size,float looked)
    {
        var s=HubStop.Put(kind,transform,centre,size);
        s.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        var f=new GameObject("Looked at").transform;f.SetParent(s.transform,false);f.localPosition=new(0,looked,0);
        s.focus=f;stops.Add(s);
        return s;
    }
    void Pen()
    {
        var yard=new GameObject("Training Yard").transform;yard.SetParent(transform,false);
        Rail(yard,new(West,0,PenSouth),new(West,0,PenNorth));
        Rail(yard,new(West,0,PenNorth),new(PenEast,0,PenNorth));
        Rail(yard,new(PenEast,0,PenSouth),new(PenEast,0,PenNorth));
        var spar=Station(CampPost.Sparring,"Sparring Bell",new(-3.1f,0,1.9f),0,new(.7f,2,.7f),2.35f);
        Prop(spar,"SparBell");
        PutDummy(yard,new(-5.4f,0,7));
        // The bar across the gate. It is down when the ground is measured, so no path leads out of the pen.
        Bar=new GameObject("Pen bar",typeof(BoxCollider));Bar.transform.SetParent(yard,false);
        Bar.transform.position=new(GateX,0,North+.2f);
        var b=Bar.GetComponent<BoxCollider>();b.center=Vector3.up*1.6f;b.size=new(2,3.2f,.3f);
        foreach(float y in new[]{.45f,.95f,1.45f})Prop(Bar.transform,"FenceRail",Vector3.up*y,90,new(1,1,2));
        Walkable();
        Bar.SetActive(false);
    }
    void Watch()
    {
        if(!Bar)return;
        if(Bar.activeSelf!=Sparring){Bar.SetActive(Sparring);if(Sparring)AudioCuePlayer.Play("Latch",Bar.transform.position+Vector3.up,Bus.World,.35f);}
        if(DungeonParty.Guest || !BoutActive){emptySince=-1;return;}
        // Nobody left in the pen: the bout is over.
        bool any=false;
        foreach(var h in stake.Keys)
            if(h && !h.IsDead){var at=h.transform.position;any|=at.x>West && at.x<PenEast && at.z>North-.3f && at.z<PenNorth;}
        if(any)emptySince=-1;
        else if(emptySince<0)emptySince=Time.time;
        else if(Time.time-emptySince>3){emptySince=-1;EndBout("The pen is empty. The bout is over.");}
    }
}
