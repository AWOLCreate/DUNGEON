using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Wears the armour a body has equipped in its Head, Chest, Hands (arms), Legs and Feet slots. Each piece is skinned to
// the body's own bones with the body's own bind poses, so it moves exactly as the skin beneath it does through every
// animation and the ragdoll; plate pieces are weighted to one bone per plate and stay rigid. Pieces can be mixed
// freely and swapped without touching the body or its rig. The wearer's own camera does not draw the head piece
// (it would fill a first-person view). While a head piece is worn, hair and hoods from the chosen look are hidden.
[DefaultExecutionOrder(10960)]
public sealed class WornArmor : MonoBehaviour
{
    public static readonly GearSlot[] Slots={GearSlot.Head,GearSlot.Chest,GearSlot.Hands,GearSlot.Legs,GearSlot.Feet};
    public SkinnedMeshRenderer Skin {get;private set;}
    public readonly Dictionary<GearSlot,SkinnedMeshRenderer> Worn=new();
    readonly Dictionary<GearSlot,ItemDefinition> wearing=new();
    Inventory bag;Camera own;WornLook look;
    Dictionary<string,Transform> boneByName;Dictionary<string,Matrix4x4> bindByName;
    static readonly Dictionary<Mesh,Mesh> fitted=new();

    void OnEnable()=>RenderPipelineManager.beginCameraRendering+=Hide;
    void OnDisable()=>RenderPipelineManager.beginCameraRendering-=Hide;
    void Hide(ScriptableRenderContext context,Camera camera)
    {
        if(!own)return;
        if(Worn.TryGetValue(GearSlot.Head,out var h) && h)h.forceRenderingOff=camera==own;
    }
    // A piece's model, if the item has one made for the body.
    public static ArmorPiece Piece(ItemDefinition def)=>def && def.equippedModel?def.equippedModel.GetComponent<ArmorPiece>():null;

    bool manual;
    // A body dressed by hand (GearPreview's figure): pieces come and go only through Wear.
    public void Manual(SkinnedMeshRenderer skin){manual=true;Skin=skin;Map();}
    bool Bind()
    {
        bag=GetComponent<Inventory>();
        var visual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        Skin=visual?visual.GetComponentInChildren<SkinnedMeshRenderer>():GetComponentInChildren<SkinnedMeshRenderer>();
        if(!Skin || !Skin.sharedMesh)return false;
        Map();
        var player=GetComponent<PlayerAttack>();own=player?player.playerCamera:null;
        look=GetComponent<WornLook>();
        return true;
    }
    void Map()
    {
        boneByName=new();bindByName=new();
        var binds=Skin.sharedMesh.bindposes;
        for(int i=0;i<Skin.bones.Length;i++)
        {
            var b=Skin.bones[i];if(!b)continue;
            boneByName[b.name]=b;if(i<binds.Length)bindByName[b.name]=binds[i];
        }
    }
    void LateUpdate()
    {
        if(manual)return;
        if(!Skin && !Bind())return;
        // RR-010: gear changes are looked for every few frames, and the hair/helm check runs only when a helm comes or goes.
        if(((Time.frameCount+GetInstanceID())&3)!=0)return;
        foreach(var slot in Slots)
        {
            var def=bag?bag.Gear(slot)?.definition:null;
            if(!Piece(def))def=null;
            wearing.TryGetValue(slot,out var now);
            if(def==now)continue;
            Wear(slot,def);
        }
        // Hair and hoods stay under a helm.
        if(look)
        {
            bool helm=Worn.ContainsKey(GearSlot.Head);
            if(helm==lastHelm && look.Worn.Count==lastWorn && (Time.frameCount&31)>3)return;
            lastHelm=helm;lastWorn=look.Worn.Count;
            foreach(var w in look.Worn)if(w && (w.name.StartsWith("Look Hair")||w.name.StartsWith("Look Hood")||w.name.StartsWith("Look Helm")))w.SetActive(!helm);
        }
    }
    bool lastHelm;int lastWorn=-1;
    public void Wear(GearSlot slot,ItemDefinition def)
    {
        if(Worn.TryGetValue(slot,out var old) && old)Destroy(old.gameObject);
        Worn.Remove(slot);wearing[slot]=def;
        var piece=Piece(def);
        if(manual)HideHair(Skin.transform.parent);
        if(!piece)return;
        var go=Instantiate(def.equippedModel,Skin.transform.parent,false);
        go.name="Armour "+def.displayName;
        var smr=go.GetComponent<SkinnedMeshRenderer>();
        smr.sharedMesh=Fit(smr.sharedMesh,piece.bones);
        var bones=new Transform[piece.bones.Length];
        for(int i=0;i<bones.Length;i++)bones[i]=boneByName.TryGetValue(piece.bones[i],out var t)?t:Skin.rootBone;
        smr.bones=bones;smr.rootBone=Skin.rootBone;
        go.transform.SetLocalPositionAndRotation(Skin.transform.localPosition,Skin.transform.localRotation);
        go.transform.localScale=Skin.transform.localScale;
        smr.localBounds=Skin.localBounds;smr.updateWhenOffscreen=Skin.updateWhenOffscreen;
        smr.shadowCastingMode=Skin.shadowCastingMode;
        Worn[slot]=smr;
    }
    // Hair and hoods of the chosen look stay under a helm (on a figure dressed by hand).
    void HideHair(Transform root)
    {
        bool helm=Worn.ContainsKey(GearSlot.Head) || wearing.TryGetValue(GearSlot.Head,out var d) && Piece(d);
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
            if(t.name.StartsWith("Look Hair")||t.name.StartsWith("Look Hood")||t.name.StartsWith("Look Helm"))t.gameObject.SetActive(!helm);
    }
    // The piece's mesh with the body's own bind poses for its bones (shared by every wearer).
    Mesh Fit(Mesh mesh,string[] names)
    {
        if(fitted.TryGetValue(mesh,out var done) && done)return done;
        var m=Instantiate(mesh);m.name=mesh.name;
        var binds=new Matrix4x4[names.Length];var own=mesh.bindposes;
        for(int i=0;i<names.Length;i++)binds[i]=bindByName.TryGetValue(names[i],out var b)?b:(i<own.Length?own[i]:Matrix4x4.identity);
        m.bindposes=binds;
        fitted[mesh]=m;
        return m;
    }
}
