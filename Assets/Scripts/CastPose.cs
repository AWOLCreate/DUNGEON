using System.Collections.Generic;
using UnityEngine;

// Casting poses for the arms, authored in Blender on the game's rig (Art/PhaseVIII/cast_pose.py, actions AN_Cast...)
// and exported as local rotations to Resources/DungeonCast.txt. A cast gathers in a ready pose, lets go through a
// release pose and settles back into whatever the body is doing; a broken cast throws the arm wide.
// Which arm casts follows the equipment: a holy symbol or other catalyst in the off hand is held to the heart and
// lifted; a staff or blessed weapon is drawn up and driven forward (with both hands when it is two-handed);
// otherwise the free hand gathers and pushes; with both hands busy the weapon hand does the work.
public sealed class CastPose
{
    public enum Kind { Hand, Symbol, Raise, Both }
    static Dictionary<string,List<(string bone,Quaternion local)>> poses;
    public static int Authored {get{Load();return poses.Count;}}
    public static bool Has(string name){Load();return poses.ContainsKey(name);}
    public static bool Local(string pose,string bone,out Quaternion local)
    {
        Load();local=Quaternion.identity;
        if(!poses.TryGetValue(pose,out var list))return false;
        foreach(var (b,q) in list)if(b==bone){local=q;return true;}
        return false;
    }
    readonly Transform owner;
    readonly Dictionary<string,Transform> bones=new();
    List<(string bone,Quaternion local)> now,before;
    float mix=1,mixRate=8,holdLeft,fadeRate=4;
    bool held;
    public Kind Style {get;private set;}
    public string Showing {get;private set;}="";
    public float Weight {get;private set;}
    public int Begun {get;private set;}
    public int Released {get;private set;}
    public int Broken {get;private set;}
    public CastPose(Transform owner){this.owner=owner;}
    static void Load()
    {
        if(poses!=null)return;
        poses=new();
        var text=Resources.Load<TextAsset>("DungeonCast");
        if(!text)return;
        var c=System.Globalization.CultureInfo.InvariantCulture;
        foreach(var line in text.text.Split('\n'))
        {
            var w=line.Trim().Split(' ');
            if(w.Length<6)continue;
            if(!poses.TryGetValue(w[0],out var list))poses[w[0]]=list=new();
            list.Add((w[1],new Quaternion(float.Parse(w[2],c),float.Parse(w[3],c),float.Parse(w[4],c),float.Parse(w[5],c))));
        }
    }
    public static bool Catalyst(ItemDefinition item)=>item && (item.arcane>0 || item.divine>0);
    // Spells that need a free or catalyst hand: an empty off hand beside a one-handed weapon, or a catalyst in either hand.
    public static bool HandFree(ItemDefinition weapon,ItemDefinition offHand)
        =>!weapon || Catalyst(weapon) || Catalyst(offHand) || !weapon.twoHanded && !offHand;
    // What the caster is carrying decides the gesture.
    public static Kind For(ItemDefinition weapon,ItemDefinition offHand)
    {
        bool blessed=weapon && (weapon.arcane>0 || weapon.divine>0);
        if(offHand && (offHand.arcane>0 || offHand.divine>0))return Kind.Symbol;
        if(blessed)return weapon.twoHanded && !offHand?Kind.Both:Kind.Raise;
        if(!offHand && !(weapon && weapon.twoHanded))return Kind.Hand;
        return Kind.Raise;
    }
    void Show(string name,float seconds)
    {
        Load();
        if(!poses.TryGetValue(name,out var pose))return;
        before=Weight>0?now:null;now=pose;Showing=name;
        mix=before==null?1:0;mixRate=1/Mathf.Max(.03f,seconds);
    }
    public void Begin(Kind kind)
    {
        Style=kind;Begun++;
        Show("Cast"+kind+"Ready",.14f);
        held=true;holdLeft=0;
    }
    public void Release()
    {
        if(now==null || !Showing.EndsWith("Ready"))return;
        Released++;
        Show("Cast"+Style+"Release",.07f);
        held=false;holdLeft=.24f;fadeRate=3.4f;
    }
    public void Break()
    {
        if(now==null || !Showing.EndsWith("Ready"))return;
        Broken++;
        Show(Style==Kind.Raise || Style==Kind.Both?"CastBrokenRaise":"CastBroken",.06f);
        held=false;holdLeft=.26f;fadeRate=3;
    }
    public void Clear(){held=false;holdLeft=0;fadeRate=6;}
    Transform Bone(string name)
    {
        if(!bones.TryGetValue(name,out var t))
        {
            foreach(var x in owner.GetComponentsInChildren<Transform>())if(x.name==name){t=x;break;}
            bones[name]=t;
        }
        return t;
    }
    // Called once the body has its pose for this frame.
    public void Apply(float dt)
    {
        if(now==null)return;
        // A long frame must not swallow the release: time passes for the gesture in steps of a twentieth of a second at most.
        dt=Mathf.Min(dt,.05f);
        bool up=held || holdLeft>0;
        holdLeft-=dt;
        Weight=Mathf.MoveTowards(Weight,up?1:0,dt*(up?9:fadeRate));
        mix=Mathf.MoveTowards(mix,1,dt*mixRate);
        if(Weight<=0){if(!up){now=before=null;Showing="";}return;}
        float ease=Weight*Weight*(3-2*Weight),blend=mix*mix*(3-2*mix);
        // An arm leaving the old pose that the new one does not use lets go as the new one arrives.
        if(before!=null && blend<1)
            foreach(var (bone,local) in before)
            {
                if(bone.EndsWith("Shoulder"))continue;
                var t=Bone(bone);
                if(t)t.localRotation=Quaternion.Slerp(t.localRotation,local,ease*(1-blend));
            }
        foreach(var (bone,local) in now)
        {
            if(bone.EndsWith("Shoulder"))continue;
            var t=Bone(bone);
            if(t)t.localRotation=Quaternion.Slerp(t.localRotation,local,ease*(before==null?1:blend));
        }
    }
}
