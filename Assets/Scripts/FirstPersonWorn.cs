using System.Collections.Generic;
using UnityEngine;

// What the player wears on hands and arms, on the player's own view of them: gloves, gauntlets, bracers and sleeves. Each is a model
// of its own on the arms' bones (Resources/FirstPerson/Gear), named for what it belongs to: a Hands piece by its worn model
// ("IronPlateArms", "SovereignHands"), a sleeve by the chest piece or the outfit it comes from ("LeatherChest", "Outfit_Tunic").
// It follows what the body wears the frame it changes. What has no model here is simply not shown.
public sealed partial class FirstPersonViewModel
{
    public const string Gear="FirstPerson/Gear/";
    sealed class Layer{public string name="";public SkinnedMeshRenderer skin;public Color tint;}
    readonly Layer gloves=new(),sleeves=new(),fist=new(),fistL=new();
    // A weapon worn on the fist is a piece of the arm here, not a thing held: its name, or nothing.
    static readonly Dictionary<ItemDefinition,string> fists=new();
    static string FistPiece(ItemDefinition d){if(!d)return "";if(!fists.TryGetValue(d,out var n)){n="Fist_"+Named(d)+"_Right";fists[d]=n=Piece(n)?n:"";}return n;}
    // The same on the other fist, while that hand holds nothing.
    static readonly Dictionary<string,string> lefts=new(){[""]=""};
    static string OtherPiece(string right){if(!lefts.TryGetValue(right,out var n))lefts[right]=n=right[..^"Right".Length]+"Left";return n;}
    WornArmor armour;WornLook dressed;int dressedAt=-1;
    static readonly Dictionary<string,GameObject> gear=new();
    static GameObject Piece(string name)
    {
        if(name=="")return null;
        if(!gear.TryGetValue(name,out var g))gear[name]=g=Resources.Load<GameObject>(Gear+name);
        return g;
    }
    static readonly Dictionary<ItemDefinition,string> names=new();
    static string Named(ItemDefinition d)
    {
        if(!d)return "";
        if(!names.TryGetValue(d,out var known))names[d]=known=Name(d);
        return known;
    }
    static string Name(ItemDefinition d)
    {
        string n=d.equippedModel?d.equippedModel.name:d.name;
        return n.EndsWith("Model")?n[..^5]:n;
    }
    void HideGear(){if(gloves.skin)gloves.skin.enabled=false;if(sleeves.skin)sleeves.skin.enabled=false;if(fist.skin)fist.skin.enabled=false;if(fistL.skin)fistL.skin.enabled=false;}
    partial void HideWorn(bool hide)
    {
        if(gloves.skin)gloves.skin.forceRenderingOff=hide;
        if(sleeves.skin)sleeves.skin.forceRenderingOff=hide;
        if(fist.skin)fist.skin.forceRenderingOff=hide;
        if(fistL.skin)fistL.skin.forceRenderingOff=hide;
    }
    partial void Dress()
    {
        if(!armour)armour=combat.GetComponentInChildren<WornArmor>();
        if(!dressed)dressed=combat.GetComponentInChildren<WornLook>();
        ItemDefinition hands=armour?armour.Wearing(GearSlot.Hands):null,chest=armour?armour.Wearing(GearSlot.Chest):null;
        Wear(gloves,Named(hands));
        // Sleeves are part of what is worn on the hands; without it the outfit's are there, as on the body (LookLayers).
        string sleeve=Named(chest);
        if(sleeve=="" || !Piece(sleeve))sleeve=hands?"":Outfit();
        Wear(sleeves,sleeve);
        if(gloves.name!=coveredFor){coveredFor=gloves.name;Cover(gloves.skin && (!gloves.skin.sharedMesh.isReadable || Fingered(gloves.skin)));}
        Wear(fist,main.source && !main.shown?FistPiece(main.item):"");if(fist.skin)fist.skin.enabled=true;
        Wear(fistL,off.source?"":OtherPiece(fist.name));if(fistL.skin)fistL.skin.enabled=true;
        if(gloves.skin)gloves.skin.enabled=true;if(sleeves.skin)sleeves.skin.enabled=true;
        if(sleeves.skin && dressed && dressedAt!=dressed.Dressed){dressedAt=dressed.Dressed;Colour(sleeves.skin);}
    }
    // Under a glove the bare hand is drawn a little in, so that no bent finger or thumb comes through the leather.
    // A glove without fingers leaves them as they are.
    Mesh bare,covered;
    bool Fingered(SkinnedMeshRenderer glove)
    {
        var distal=new bool[glove.bones.Length];for(int i=0;i<distal.Length;i++)distal[i]=glove.bones[i].name.Contains("LittleDistal");
        foreach(var w in glove.sharedMesh.boneWeights)if(w.weight0>.5f && distal[w.boneIndex0])return true;
        return false;
    }
    void Cover(bool on)
    {
        var skin=arms.Skin;if(!bare)bare=skin.sharedMesh;
        if(on && !covered && bare.isReadable)
        {
            covered=Instantiate(bare);covered.name=bare.name+" (gloved)";
            var v=bare.vertices;var n=bare.normals;var w=bare.boneWeights;var hand=new bool[skin.bones.Length];
            for(int i=0;i<hand.Length;i++){string b=skin.bones[i].name;hand[i]=b.Contains("Hand") || b.Contains("WristHelp");foreach(var d in FirstPersonArms.Digits)hand[i]|=b.Contains(d);}
            float Of(int bone,float weight)=>hand[bone]?weight:0;
            for(int i=0;i<v.Length;i++)v[i]-=n[i]*(.0032f*(Of(w[i].boneIndex0,w[i].weight0)+Of(w[i].boneIndex1,w[i].weight1)+Of(w[i].boneIndex2,w[i].weight2)+Of(w[i].boneIndex3,w[i].weight3)));
            covered.vertices=v;
            // What lies wholly under the glove is not drawn at all: at a wide spread the skin of the thumb's web would come through.
            var under=new bool[v.Length];
            bool Deep(int bone){string b=skin.bones[bone].name;return hand[bone] && !b.Contains("WristHelp");}
            for(int i=0;i<v.Length;i++)under[i]=(Deep(w[i].boneIndex0)?w[i].weight0:0)+(Deep(w[i].boneIndex1)?w[i].weight1:0)+(Deep(w[i].boneIndex2)?w[i].weight2:0)+(Deep(w[i].boneIndex3)?w[i].weight3:0)>.97f;
            for(int s=0;s<covered.subMeshCount;s++)
            {
                var all=bare.GetTriangles(s);var left=new List<int>(all.Length/2);
                for(int i=0;i<all.Length;i+=3)if(!(under[all[i]] && under[all[i+1]] && under[all[i+2]])){left.Add(all[i]);left.Add(all[i+1]);left.Add(all[i+2]);}
                covered.SetTriangles(left,s,false);
            }
        }
        var wanted=on && covered?covered:bare;if(skin.sharedMesh!=wanted)skin.sharedMesh=wanted;
    }
    string outfit="",coveredFor="-";int outfitAt=-1;
    // The outfit part shown on the body's arms or top.
    string Outfit()
    {
        if(!dressed)return "";
        if(outfitAt==dressed.Dressed)return outfit;
        outfitAt=dressed.Dressed;outfit="";
        if(Piece(Appearance.Shown.outfit))outfit=Appearance.Shown.outfit;
        return outfit;
    }
    void Wear(Layer l,string name)
    {
        if(l.name==name)return;
        l.name=name;
        if(l.skin)Destroy(l.skin.gameObject);l.skin=null;
        var piece=Piece(name);var from=piece?piece.GetComponentInChildren<SkinnedMeshRenderer>():null;
        if(!from)return;
        var bones=new Transform[from.bones.Length];
        for(int i=0;i<bones.Length;i++){int b=from.bones[i]?arms.Index(from.bones[i].name):-1;bones[i]=b>=0?arms.Bones[b]:transform;}
        var o=new GameObject(name);o.transform.SetParent(transform,false);
        l.skin=o.AddComponent<SkinnedMeshRenderer>();l.skin.sharedMesh=from.sharedMesh;l.skin.bones=bones;l.skin.rootBone=transform;l.skin.sharedMaterials=Stuff(name,from.sharedMaterials);
        l.skin.updateWhenOffscreen=true;l.skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        if(l==sleeves)dressedAt=-1;
    }
    // Each piece's own materials lie beside it, by the name of the slot or of the piece.
    static Material[] Stuff(string name,Material[] slots)
    {
        for(int i=0;i<slots.Length;i++)
        {
            string slot=slots[i]?slots[i].name:"";
            var own=slot!=""?Resources.Load<Material>(Gear+"Maps/"+slot):null;if(!own)own=Resources.Load<Material>(Gear+"Maps/"+name);
            if(own)slots[i]=own;
        }
        return slots;
    }
    // An outfit's cloth takes its dye.
    static void Colour(SkinnedMeshRenderer s)
    {
        var look=Appearance.Shown;
        foreach(var m in s.materials)
        {
            string n=m.name;if(!m.HasProperty("_BaseColor"))continue;
            if(n.StartsWith("Cloth"))m.SetColor("_BaseColor",Appearance.Dyes[look.dye].colour);
            else if(n.StartsWith("Trim"))m.SetColor("_BaseColor",Appearance.Trims[look.trim].colour);
            else if(n.StartsWith("Wear"))m.SetColor("_BaseColor",Appearance.Dyes[look.dye2].colour);
        }
    }
}
