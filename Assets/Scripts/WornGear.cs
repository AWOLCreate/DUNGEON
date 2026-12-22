using UnityEngine;
using UnityEngine.Rendering;

// Shows a chest piece or a helm that is not fitted to the body; every one the game has now is, and WornArmor wears those (this
// starts it). A piece here is rigid and rides the torso: its place and facing are worked out from the shoulders, neck and
// chest each frame, so it needs no rest pose and no skinning.
// A helm sits on the head bone with the same facing. The wearer's own camera does not draw them (they would fill a
// first-person view). Gloves and boots are not drawn on the body.
[DefaultExecutionOrder(10900)]
public sealed class WornGear : MonoBehaviour
{
    public Transform Piece {get;private set;}
    public ItemDefinition Worn {get;private set;}
    public Transform Helm {get;private set;}
    public ItemDefinition HelmWorn {get;private set;}
    Inventory bag;
    Transform chest,neck,head,left,right;
    Renderer[] parts,helmParts;
    Camera own;
    bool bound;
    void OnEnable(){RenderPipelineManager.beginCameraRendering+=Hide;RenderPipelineManager.endCameraRendering+=Show;}
    void OnDisable(){RenderPipelineManager.beginCameraRendering-=Hide;RenderPipelineManager.endCameraRendering-=Show;Unseen(false);}
    void Hide(ScriptableRenderContext context,Camera camera)
    {
        if(own)Unseen(camera==own);
    }
    void Show(ScriptableRenderContext context,Camera camera)=>Unseen(false);
    void Unseen(bool hidden)
    {
        if(parts!=null)foreach(var r in parts)OwnView.Hide(r,hidden);
        if(helmParts!=null)foreach(var r in helmParts)OwnView.Hide(r,hidden);
    }
    bool Bind()
    {
        bag=GetComponent<Inventory>();
        if(!GetComponent<WornArmor>())gameObject.AddComponent<WornArmor>();
        var a=LiveCharacterAnimation.Seen(this);
        if(!bag || !a || !a.isHuman)return false;
        chest=a.GetBoneTransform(HumanBodyBones.Chest)??a.GetBoneTransform(HumanBodyBones.Spine);
        neck=a.GetBoneTransform(HumanBodyBones.Neck)??a.GetBoneTransform(HumanBodyBones.Head);
        head=a.GetBoneTransform(HumanBodyBones.Head)??neck;
        left=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);right=a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var player=GetComponent<PlayerAttack>();
        own=player?player.playerCamera:null;
        return chest && neck && left && right;
    }
    Transform Put(ItemDefinition def,out Renderer[] drawn)
    {
        drawn=null;
        if(!def)return null;
        var t=Instantiate(def.equippedModel,transform).transform;
        t.name="Worn "+def.displayName;
        ColliderStrip.StripAll(t);
        drawn=t.GetComponentsInChildren<Renderer>();
        return t;
    }
    void LateUpdate()
    {
        if(!bound && !(bound=Bind()))return;
        var def=bag.Gear(GearSlot.Chest)?.definition;
        // Fitted armour is worn by WornArmor on the body's own bones.
        if(def && (!def.equippedModel || WornArmor.Piece(def)))def=null;
        if(def!=Worn)
        {
            if(Piece)Destroy(Piece.gameObject);
            Worn=def;Piece=Put(def,out parts);
        }
        var cap=bag.Gear(GearSlot.Head)?.definition;
        if(cap && (!cap.equippedModel || WornArmor.Piece(cap)))cap=null;
        if(cap!=HelmWorn)
        {
            if(Helm)Destroy(Helm.gameObject);
            HelmWorn=cap;Helm=Put(cap,out helmParts);
        }
        if(!Piece && !Helm)return;
        // Shoulder line and spine give the torso's frame; the piece's origin sits between the shoulders, a hand below.
        var mid=(left.position+right.position)*.5f;
        var up=(neck.position-chest.position).normalized;
        var across=(right.position-left.position).normalized;
        var fwd=Vector3.Cross(across,up).normalized;
        if(fwd.sqrMagnitude<.5f)return;
        float width=Vector3.Distance(left.position,right.position);
        // Models are cut for shoulders 0.36 m apart.
        var size=Vector3.one*Mathf.Clamp(width/.36f,.7f,1.5f)/Mathf.Max(.01f,transform.lossyScale.x);
        var facing=Quaternion.LookRotation(fwd,up);
        if(Piece)
        {
            Piece.SetPositionAndRotation(mid+up*Worn.gripOffset.y+fwd*Worn.gripOffset.z,facing);
            Piece.localScale=size;
        }
        if(Helm)
        {
            Helm.SetPositionAndRotation(head.position+up*HelmWorn.gripOffset.y+fwd*HelmWorn.gripOffset.z,facing);
            Helm.localScale=size;
        }
    }
}
