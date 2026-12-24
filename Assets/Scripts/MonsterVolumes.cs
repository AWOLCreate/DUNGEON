using System.Collections.Generic;
using UnityEngine;

// Bone-space volumes, independent of the upright navigation capsule and trigger queries.
public sealed class MonsterVolumes : MonoBehaviour
{
    public static readonly List<MonsterVolumes> Active=new();
    struct Region
    {
        public string from,to;
        public float t,r;
        public Vector3 center;
        public System.Func<Vector3> at;
        public BodyPart part;
    }
    readonly List<Region> regions=new();
    MonsterMotion pose;
    public Health Life {get;private set;}
    public MonsterBrain Brain {get;private set;}
    int sampled=-1;
    // For a body without a brain (the Sovereign): what each region is worth, and whether its armour gaps are open.
    public System.Func<BodyPart,PartRule> Rules;
    public bool GapsOpen;
    // How far from its root a blow may end and still be looked at: a body with a long arm, or as wide as the crab of the
    // High Altar, lies further out.
    public float reach=5;
    public void Bind(Health life,MonsterMotion motion,System.Func<BodyPart,PartRule> rules)
    {
        Life=life;pose=motion;Rules=rules;regions.Clear();
    }
    public void Span(string a,string b,float t,float radius,BodyPart part)=>regions.Add(new Region{from=a,to=b,t=t,r=radius,part=part});
    // A region placed by its owner each frame, such as a seam in the armour.
    public void Track(string name,System.Func<Vector3> where,float radius,BodyPart part)=>regions.Add(new Region{from=name,to=name,at=where,r=radius,part=part});
    void OnEnable()=>Active.Add(this);
    void OnDisable()=>Active.Remove(this);
    // The body it was made for has been shed for another (MonsterBrain.Become).
    public void Rebind(MonsterBrain brain,MonsterMotion motion){regions.Clear();GapsOpen=false;sampled=-1;Bind(brain,motion);}
    public void Bind(MonsterBrain brain,MonsterMotion motion)
    {
        Life=brain.Life;pose=motion;Brain=brain;
        // The regions are laid out for the size its body was made in: a variant in one of its own is as much larger as its rule says.
        float size=CreatureVariants.Of(brain.data) is VariantDefinition v && CreatureBody.Of(v.id)?v.scale:1;
        Named(brain,motion);
        // The rest of the body. A piece that has been broken off is drawn down to nothing, and what covered it goes with it.
        if(brain.data.flesh!=null)foreach(var f in brain.data.flesh)
        {
            var bone=motion.Joint(f.bone);if(!bone)continue;
            if(!string.IsNullOrEmpty(f.over))
            {
                // One of the named regions, moved onto the flesh of the new body: it stays what it is and where it is counted.
                int i=regions.FindIndex(r=>(r.at!=null || r.from==r.to?r.from:r.from+">"+r.to)==f.over);
                if(i>=0){var had=regions[i];had.at=()=>bone.position+bone.rotation*f.at*brain.transform.lossyScale.y;had.r=f.radius;regions[i]=had;}
                continue;
            }
            Track(f.bone,()=>bone.localScale.x<.1f?Nowhere:bone.position+bone.rotation*f.at*brain.transform.lossyScale.y,f.radius,f.part);
        }
        if(size!=1)for(int i=0;i<regions.Count;i++){var r=regions[i];r.r*=size;regions[i]=r;}
    }
    static readonly Vector3 Nowhere=Vector3.down*10000;
    void Named(MonsterBrain brain,MonsterMotion motion)
    {
        void Add(string a,string b,float t,float radius,BodyPart part=BodyPart.Body)=>regions.Add(new Region{from=a,to=b,t=t,r=radius,part=part});
        // Phase X: the Hollowdeep creatures lay out their own anatomy.
        if(CreatureAnatomy.Bind(this,brain,motion))return;
        // Phase IX: the Mimic has a shell, a mouth and a tongue rather than a head and limbs.
        if(brain.data.Body==Tribe.Mimic){Mimic.Anatomy(this,brain,motion);return;}
        if(brain.data.Body==Tribe.Hound)
        {
            Add("Skull","Muzzle",.26f,.174f,BodyPart.Head);
            Add("Muzzle","Skull",.16f,.085f,BodyPart.Head);
            Add("Nape","Withers",.28f,.212f,BodyPart.Shoulder);
            Add("Withers","Spine",.12f,.17f,BodyPart.Shoulder);
            Add("Spine","Croup",.08f,.135f);
            Add("Croup","Spine",0,.17f,BodyPart.Hind);
            foreach(string s in new[]{"L","R"})
            {
                Add("Shoulder"+s,"Fore"+s,.52f,.09f,BodyPart.Limb);
                Add("Fore"+s,"Paw"+s,.52f,.064f,BodyPart.Limb);
                Add("Haunch"+s,"Calf"+s,.34f,.109f,BodyPart.Hind);
                Add("Calf"+s,"Hock"+s,.52f,.069f,BodyPart.Limb);
            }
            return;
        }
        bool big=brain.data.Body==Tribe.Brute;
        if(big)
        {
            // The Brute's upper chest is considerably wider than its abdomen.
            // Slabs over the upper chest, shoulders and fists turn blows; elbows and knees are bare.
            Add("Chest","Neck",.86f,.373f,BodyPart.Plate);
            foreach(string side in new[]{"L","R"})
            {
                Add("Neck","Arm"+side,.54f,.31f,BodyPart.Plate);
                Add("Chest","Arm"+side,.48f,.282f,BodyPart.Plate);
                Add("Elbow"+side,"Palm"+side,.31f,.227f,BodyPart.Joint);
                Add("Palm"+side,"Knuckle"+side+"1",.84f,.203f,BodyPart.Plate);
                Add("Hip","Thigh"+side,.82f,.19f);
            }
        }
        Add("Head","Neck",big?-.26f:-.72f,big?.287f:.197f,BodyPart.Head);
        Add("Neck","Head",.6f,big?.256f:.135f,BodyPart.Head);
        Add("Chest","Neck",.55f,big?.39f:.16f);
        Add("Hip","Chest",.85f,big?.33f:.135f);
        Add("Hip","Chest",0,big?.338f:.147f);
        foreach(string side in new[]{"L","R"})
        {
            Add("Arm"+side,"Elbow"+side,.28f,big?.238f:.09f,BodyPart.Limb);
            Add("Elbow"+side,"Palm"+side,.55f,big?.195f:.076f,BodyPart.Limb);
            Add("Thigh"+side,"Shin"+side,.4f,big?.209f:.093f,big?BodyPart.Joint:BodyPart.Limb);
            Add("Shin"+side,"Foot"+side,.4f,big?.155f:.07f,BodyPart.Limb);
        }
    }
    void Sample()
    {
        if(sampled==Time.frameCount)return;
        sampled=Time.frameCount;
        for(int i=0;i<regions.Count;i++)
        {
            var v=regions[i];
            v.center=v.at!=null?v.at():Vector3.LerpUnclamped(pose.Point(v.from),pose.Point(v.to),v.t);
            regions[i]=v;
        }
    }
    public bool Touch(Vector3 start,Vector3 end,float r,out Vector3 point)=>Touch(start,end,r,out point,out _);
    // One answer per sweep however many regions it crosses: the one entered deepest.
    public bool Touch(Vector3 start,Vector3 end,float r,out Vector3 point,out BodyPart part)
    {
        point=default;part=BodyPart.Body;
        if((transform.position-end).sqrMagnitude>reach*reach)return false;
        Sample();
        var line=end-start;
        float d=Mathf.Max(line.sqrMagnitude,1e-8f),deepest=0;
        bool any=false;
        foreach(var v in regions)
        {
            var near=start+line*Mathf.Clamp01(Vector3.Dot(v.center-start,line)/d);
            var diff=near-v.center;
            float depth=r+v.r-diff.magnitude;
            if(v.part==BodyPart.Gap && !GapsOpen)continue;
            // An open gap that is reached at all is the cut: it sits inside the plate around it.
            if(depth>=0 && v.part==BodyPart.Gap)depth+=1;
            if(depth<0 || any && depth<=deepest)continue;
            any=true;deepest=depth;part=v.part;
            point=v.center+Vector3.ClampMagnitude(diff,v.r);
        }
        return any;
    }
    public BodyPart PartAt(int region)=>regions[region].part;
    public int Regions=>regions.Count;
    public Vector3 Center(int region){Sample();return regions[region].center;}
    public float Radius(int region)=>regions[region].r;
    public void Draw()
    {
        Sample();
        Gizmos.color=Color.green;
        foreach(var v in regions)Gizmos.DrawWireSphere(v.center,v.r);
    }
}
