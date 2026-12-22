using System.Collections.Generic;
using UnityEngine;

// The throne hall is not a choice. Walking into it wakes the King and seals it: bars of azure light stand in
// every doorway. Anyone may still come in through them, but whoever has stood inside is held there until the
// King falls. The one way out is a Passage Stone, spent as its bearer crosses a doorway.
// The host decides who is held (below, on the King). Every machine draws the bars and the notice from the
// shared plan (KistaWorld, further down), so guests see them too.
public sealed partial class KistaSovereign
{
    public const string WritId="kista.Passage";
    [Header("Sealed hall")]
    // How far inside the walls counts as having entered.
    [Min(.6f)] public float sealMargin=1.6f;
    readonly HashSet<Health> bound=new();
    public bool Sealed=>world && world.HallSealed && !Life.IsDead;
    public bool Bound(Health who)=>bound.Contains(who);
    public int Veils=>world?world.SealBars:0;
    public int Doorways=>world.HallDoors;
    public Vector3 Doorway(int index,float outward)=>world.HallDoor(index,outward);
    public bool Inside(Vector3 point,float margin)=>world.InHall(point,margin);
    public int Turned {get;private set;}
    public int WritsSpent {get;private set;}
    void Seal()
    {
        if(!world || world.plan.boss<0)return;
        if(world.plan.defeated || Life.IsDead){bound.Clear();return;}
        if(DungeonParty.Guest)return;
        // Walking in is the challenge.
        if(Phase=="Throne")
            foreach(var h in RoyalHazard.Party())
            {
                if(!Inside(h.transform.position,sealMargin) || !h.TryGetComponent<PlayerAttack>(out var who))continue;
                Invite(who);
                if(Phase!="Throne")break;
            }
        if(!Sealed)return;
        bound.RemoveWhere(h=>!h || h.IsDead);
        foreach(var h in RoyalHazard.Party())
        {
            var at=h.transform.position;
            if(Inside(at,sealMargin)){bound.Add(h);continue;}
            // Not yet inside, or standing in the band by the wall: nothing to do.
            if(!bound.Contains(h) || Inside(at,.3f))continue;
            if(Spend(h)){bound.Remove(h);WritsSpent++;continue;}
            Hold(h);
        }
    }
    bool Spend(Health who)
    {
        if(!who.TryGetComponent<Inventory>(out var bag))return false;
        int index=bag.items.FindIndex(i=>i!=null && i.definition && i.definition.id==WritId && !i.equipped);
        if(index<0 || !bag.Remove(index,1))return false;
        AudioCuePlayer.Play("Decree",who.transform.position,Bus.World,.6f);
        HuntCue.Burst(who.transform.position+Vector3.up,new Color(.4f,.75f,1),14);
        if(who.TryGetComponent<CombatController>(out var c))c.Notice("Passage Stone spent");
        return true;
    }
    // Put someone who tried to leave back on the hall side of the wall.
    void Hold(Health who)
    {
        var back=world.HallClamp(who.transform.position,.7f);
        var motor=who.GetComponent<CharacterController>();
        if(motor)motor.enabled=false;
        who.transform.position=back;
        if(motor)motor.enabled=true;
        if(who.TryGetComponent<NetworkTraveller>(out var n))n.teleport++;
        Turned++;
        if(who.TryGetComponent<CombatController>(out var c))c.Notice("The hall is sealed");
    }
}

public sealed partial class KistaWorld
{
    readonly List<GameObject> sealBars=new();
    readonly List<Vector3> hallDoors=new();
    int doorsFor=-1,doorsLinks=-1;
    float sealShown;
    public int SealBars=>sealBars.Count;
    public bool HallSealed=>plan!=null && plan.boss>=0 && plan.awake && !plan.defeated;
    KistaPlan.Room HallPlan=>plan.rooms[plan.boss];
    Transform HallRoom=>rooms[plan.boss];
    public bool InHall(Vector3 point,float margin)
    {
        var r=HallPlan;var pt=HallRoom.InverseTransformPoint(point);
        return Mathf.Abs(pt.x)<r.width/2-margin && Mathf.Abs(pt.z)<r.length/2-margin && pt.y>-1.5f && pt.y<r.height+1;
    }
    public Vector3 HallClamp(Vector3 point,float margin)
    {
        var r=HallPlan;var pt=HallRoom.InverseTransformPoint(point);
        pt.x=Mathf.Clamp(pt.x,-r.width/2+margin,r.width/2-margin);
        pt.z=Mathf.Clamp(pt.z,-r.length/2+margin,r.length/2-margin);
        return HallRoom.TransformPoint(pt);
    }
    void FindDoors()
    {
        var r=HallPlan;
        int links=0;
        if(r.ports!=null)foreach(var port in r.ports)if(!string.IsNullOrEmpty(port.link))links++;
        if(doorsFor==plan.boss && doorsLinks==links)return;
        doorsFor=plan.boss;doorsLinks=links;
        hallDoors.Clear();
        if(r.ports!=null)
            foreach(var port in r.ports)
                if(!string.IsNullOrEmpty(port.link))hallDoors.Add(transform.TransformPoint(port.floor));
    }
    public int HallDoors{get{FindDoors();return hallDoors.Count;}}
    // A point in a doorway of the hall, pushed outwards (positive) or inwards (negative).
    public Vector3 HallDoor(int index,float outward)
    {
        FindDoors();
        var r=HallPlan;
        var at=HallRoom.InverseTransformPoint(hallDoors[index%hallDoors.Count]);
        bool along=Mathf.Abs(at.z)/(r.length/2)>=Mathf.Abs(at.x)/(r.width/2);
        if(along)at.z=Mathf.Sign(at.z)*(r.length/2+outward);else at.x=Mathf.Sign(at.x)*(r.width/2+outward);
        return HallRoom.TransformPoint(at);
    }
    // Every frame, on every machine: bars up while the fight is on, down when it is over.
    void SealHall()
    {
        if(plan==null || plan.boss<0 || plan.boss>=rooms.Count)return;
        if(!HallSealed)
        {
            if(sealBars.Count==0)return;
            foreach(var v in sealBars)if(v)Destroy(v);
            sealBars.Clear();
            return;
        }
        if(sealBars.Count>0)return;
        FindDoors();
        sealShown=Time.time+7;
        var source=Resources.Load<Material>("ExpeditionUnlit");
        var azure=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        azure.color=HallTint*1.8f;
        var r=HallPlan;
        for(int d=0;d<hallDoors.Count;d++)
        {
            var at=HallRoom.InverseTransformPoint(HallDoor(d,0));
            bool along=Mathf.Abs(Mathf.Abs(at.z)-r.length/2)<.01f;
            var veil=new GameObject("Hall seal "+d);
            veil.transform.SetParent(HallRoom,false);
            veil.transform.localPosition=at;
            veil.transform.localRotation=along?Quaternion.identity:Quaternion.Euler(0,90,0);
            float width=4,height=5;
            foreach(var port in r.ports)if((transform.TransformPoint(port.floor)-hallDoors[d]).sqrMagnitude<.01f){width=port.width;height=port.clearance;}
            int bars=Mathf.Max(3,Mathf.RoundToInt(width/.55f));
            for(int i=0;i<bars;i++)
            {
                var bar=GameObject.CreatePrimitive(PrimitiveType.Cube);
                DestroyImmediate(bar.GetComponent<Collider>());
                bar.name="Bar";bar.transform.SetParent(veil.transform,false);
                bar.transform.localPosition=new Vector3(-width/2+width*(i+.5f)/bars,height/2,0);
                bar.transform.localScale=new Vector3(.07f,height,.07f);
                var rend=bar.GetComponent<Renderer>();rend.sharedMaterial=azure;rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var glow=new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(veil.transform,false);glow.transform.localPosition=Vector3.up*2;
            glow.type=LightType.Point;glow.color=HallTint;glow.range=6;glow.intensity=2;glow.shadows=LightShadows.None;
            sealBars.Add(veil);
        }
        if(hallDoors.Count>0)AudioCuePlayer.Play("Toll",HallDoor(0,0),Bus.World,.7f);
    }
    // The seal when it falls, and a hint to whoever stands at the bars.
    void SealNotice()
    {
        if(plan==null || plan.boss<0 || plan.boss>=rooms.Count)return;
        var me=DungeonParty.Local<PlayerAttack>();
        if(!me)return;
        float width=Mathf.Min(Screen.width*.6f,540),x=(Screen.width-width)/2,y=BossBar.Above(Screen.height-118-64,29);
        FallNotice(x,y,width);
        if(!HallSealed)return;
        bool atBars=!InHall(me.transform.position,1.3f) && InHall(me.transform.position,-2.5f);
        if(atBars)GUI.Box(new(x,y,width,29),$"SEALED    /    None inside may leave until {HallFoe} falls    /    A Passage Stone opens the way");
        else if(Time.time<sealShown && InHall(me.transform.position,0))GUI.Box(new(x,y,width,29),$"THE HALL IS SEALED    /    None may leave until {HallFoe} falls");
    }
}
