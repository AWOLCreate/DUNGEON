using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// His four plates (breast, both pauldrons, back) wear by themselves, crack, and break off, each leaving a piece on the
// floor once, baring a weak point and costing him poise. Wearing a plate never adds harm: the hit that wore it has
// already counted. The restart blows off the three outer ones; the breastplate stays, and carries the furnace gate.
public sealed partial class IronColossus
{
    public static readonly string[] PlateBones={"PlateC","PlateL","PlateR","PlateB"};
    public const int Plates=4;
    public const string ShedPlate="World/Hollowdeep/Creatures/HollowsteelPlate";
    [Header("Armour")]
    public float plateHealth=260,plateReach=1.4f;
    public readonly float[] plateWear=new float[Plates];
    public readonly bool[] broken=new bool[Plates];
    public readonly bool[] cracked=new bool[Plates];
    public readonly List<LootItem> Shed=new();
    public int Ruptures {get;private set;}
    public int Broken=>broken.Count(b=>b);
    public int Cracked=>cracked.Count(c=>c);
    MonsterVolumes volumes;
    Transform[] plates;
    readonly List<GameObject>[] seams={new(),new(),new(),new()};
    float basePoise,flare;
    Material molten;
    void ArmourAwake()
    {
        // Its own copy of its definition: broken plates cost it poise and the restart changes its pace.
        var own=Instantiate(Brain.data);own.name=Brain.data.name;Brain.data=own;
        basePoise=own.poise;
        molten=Resources.Load<Material>("World/Hollowdeep/Molten");
    }
    void ArmourReady()
    {
        volumes=GetComponent<MonsterVolumes>();
        plates=PlateBones.Select(n=>Brain.Motion.Joint(n)).ToArray();
        Brain.Life.Impact+=Struck;
    }
    static Vector3 Flat(Vector3 v){v.y=0;return v;}
    public Vector3 PlateCentre(int i)=>plates[i].position+(i==0?transform.forward*.1f:i==3?Vector3.zero:Vector3.up*.15f);
    void Struck(CombatImpact hit)
    {
        if(Brain.Life.IsDead || plates==null)return;
        // Crossing the line only marks him: what is under way is played out first (Fight).
        if(Now==Phase.Fighting && Breaches==0 && Brain.Life.HealthPercent<=breachAt)due=true;
        // Spent, with the furnace open: a blow into it takes half as much again. The bonus is its own hit, not a repeat of this one.
        if(CoreBare && spent && (hit.part==BodyPart.Gap || (hit.point-Brain.Motion.Point("Core")).magnitude<1.6f))
        {
            CoreBonusHits++;
            Brain.Life.ReceiveHit(Mathf.Max(1,Mathf.RoundToInt(hit.damage*coreBonus)),hit.point);
            HuntCue.Burst(hit.point,new Color(1,.7f,.3f),16,Vector3.up);
        }
        if(hit.part is BodyPart.Gap or BodyPart.Joint)return;
        int best=-1;float near=plateReach*plateReach;
        for(int i=0;i<Plates;i++)
        {
            if(broken[i] || !plates[i])continue;
            float d=(PlateCentre(i)-hit.point).sqrMagnitude;
            if(d<near){near=d;best=i;}
        }
        if(best<0)return;
        plateWear[best]+=hit.damage*(hit.stagger>=1?1.5f:1);
        HuntCue.Burst(hit.point,new Color(1,.8f,.45f),6,(hit.point-PlateCentre(best)).normalized+Vector3.up*.3f);
        if(!cracked[best] && plateWear[best]>=plateHealth*.5f)Crack(best);
        if(plateWear[best]>=plateHealth)Break(best);
    }
    void Crack(int i)
    {
        cracked[i]=true;
        AudioCuePlayer.Play("ColossusPlateBreak",PlateCentre(i),Bus.Combat,.35f,false,40);
        // Seams open across the plate: black until there is a fire behind them.
        for(int k=0;k<3;k++)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name="Plate seam";ColliderStrip.Strip(g);
            g.transform.SetParent(plates[i],false);
            g.transform.localPosition=new Vector3((k-1)*.22f,.05f*k,.32f);
            g.transform.localRotation=Quaternion.Euler(0,0,25+k*40);
            g.transform.localScale=new Vector3(.05f,.42f,.05f);
            seams[i].Add(g);LightSeam(g);
        }
    }
    void LightSeam(GameObject g)
    {
        if(!g)return;
        var m=Lit?molten:Resources.Load<Material>("World/Hollowdeep/Soot");
        if(m)g.GetComponent<Renderer>().sharedMaterial=m;
    }
    public void Break(int i)
    {
        if(broken[i])return;
        broken[i]=true;cracked[i]=true;
        var at=PlateCentre(i);
        foreach(var g in seams[i])if(g)Destroy(g);
        seams[i].Clear();
        AudioCuePlayer.Play("ColossusPlateBreak",at,Bus.Combat,.8f,false,30);
        HuntCue.Burst(at,Lit?new Color(1,.55f,.2f):new Color(.6f,.56f,.5f),26,(at-transform.position-Vector3.up*3).normalized*2+Vector3.up);
        Tremor.Emit(at,10,transform);
        var item=Resources.Load<ItemDefinition>(ShedPlate);
        if(item && item.worldPrefab)
        {
            var piece=Instantiate(item.worldPrefab,at+(at-transform.position-Vector3.up*(at.y-transform.position.y)).normalized*.8f,Random.rotation);
            piece.name=item.id+" (shed)";
            var loot=piece.GetComponent<LootItem>();loot.SetData(item.Create());Shed.Add(loot);
            if(piece.TryGetComponent<Rigidbody>(out var rb))rb.linearVelocity=Flat(at-transform.position).normalized*3+Vector3.up*2;
        }
        // The machinery beneath is bare: a weak point that takes more from every blow, and less poise to stagger it.
        if(volumes)
        {
            int k=i;
            volumes.Track(PlateBones[i]+"Bare",()=>PlateCentre(k),i==0?.6f:.5f,BodyPart.Gap);
            volumes.GapsOpen=true;
        }
        Brain.data.poise=basePoise*(1-.15f*Broken);
        if(i==0 && Lit)flare=3;
    }
    void LateUpdate()
    {
        FurnaceLate();
        if(plates==null)return;
        for(int i=0;i<Plates;i++)
        {
            if(!plates[i])continue;
            if(broken[i])plates[i].localScale=Vector3.zero;
            else if(cracked[i])plates[i].localScale=Vector3.one*.94f;
        }
        WorksLate(!Brain.Life.IsDead);SoundLate(!Brain.Life.IsDead);
    }
}
