using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Wears the armour a body has equipped in its Head, Chest, Hands (arms), Legs and Feet slots. Each piece is skinned to
// the body's own bones with the body's own bind poses, so it moves exactly as the skin beneath it does through every
// animation and the ragdoll; plate pieces are weighted to one bone per plate and stay rigid. Pieces can be mixed
// freely and swapped without touching the body or its rig. The wearer's own camera does not draw the head piece
// (it would fill a first-person view). What of the chosen look still shows beside the armour is settled by LookLayers.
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

    void OnEnable(){RenderPipelineManager.beginCameraRendering+=Hide;RenderPipelineManager.endCameraRendering+=Show;}
    void OnDisable(){RenderPipelineManager.beginCameraRendering-=Hide;RenderPipelineManager.endCameraRendering-=Show;Unseen(false);}
    void Hide(ScriptableRenderContext context,Camera camera)
    {
        if(own)Unseen(camera==own);
    }
    void Show(ScriptableRenderContext context,Camera camera)=>Unseen(false);
    // In first person the body itself is not drawn for its owner (LiveCharacterAnimation), who sees arms and gear of their own
    // (FirstPersonViewModel): its plates would hang in the air there. They still throw their shadows. Dead or seen from outside, only the helm is hidden.
    ThirdPersonAnimationTest outside;Health life;
    void Unseen(bool hidden)
    {
        if(hidden){if(!life)life=GetComponent<Health>();if(!outside)outside=GetComponentInChildren<ThirdPersonAnimationTest>();}
        bool whole=!hidden || !(life && life.IsDead) && !(outside && outside.IsThirdPerson);
        foreach(var w in Worn)if(whole || w.Key==GearSlot.Head)OwnView.Hide(w.Value,hidden);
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
        // RR-010: gear changes are looked for every few frames.
        if(((Time.frameCount+GetInstanceID())&3)==0)
        {
            foreach(var slot in Slots)
            {
                var def=bag?bag.Gear(slot)?.definition:null;
                if(!Piece(def))def=null;
                wearing.TryGetValue(slot,out var now);
                if(def==now)continue;
                Wear(slot,def);
            }
            if(!look)look=GetComponent<WornLook>();     // the mirror's scan may add it after this
        }
        // Hair stays under a helm, a beard inside a coif, clothes under armour: settled in the same frame that either changes.
        if(!look || changes==settled && look.Dressed==dressed)return;
        settled=changes;dressed=look.Dressed;
        LookLayers.Settle(Skin.transform.parent,Model);
    }
    int changes,settled=-1,dressed=-1;
    // The item whose fitted armour is on the body in a slot, or null.
    public ItemDefinition Wearing(GearSlot slot)=>wearing.TryGetValue(slot,out var d) && Worn.TryGetValue(slot,out var on) && on?d:null;
    // The model of the armour worn in a slot, by name, or null.
    string Model(GearSlot slot)=>wearing.TryGetValue(slot,out var d) && Piece(d)?d.equippedModel.name:null;
    public void Wear(GearSlot slot,ItemDefinition def)
    {
        if(Worn.TryGetValue(slot,out var old) && old)Destroy(old.gameObject);
        Worn.Remove(slot);wearing[slot]=def;changes++;
        var piece=Piece(def);
        if(manual)LookLayers.Settle(Skin.transform.parent,Model);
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
