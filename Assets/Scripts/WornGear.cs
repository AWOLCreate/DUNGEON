using UnityEngine;
using UnityEngine.Rendering;

// Shows the chest piece a body has equipped. The piece is rigid and rides the torso: its place and facing are
// worked out from the shoulders, neck and chest each frame, so it needs no rest pose and no skinning.
// The wearer's own camera does not draw it (it would fill a first-person view).
[DefaultExecutionOrder(10900)]
public sealed class WornGear : MonoBehaviour
{
    public Transform Piece {get;private set;}
    public ItemDefinition Worn {get;private set;}
    Inventory bag;
    Transform chest,neck,left,right;
    Renderer[] parts;
    Camera own;
    bool bound;
    void OnEnable()=>RenderPipelineManager.beginCameraRendering+=Hide;
    void OnDisable()=>RenderPipelineManager.beginCameraRendering-=Hide;
    void Hide(ScriptableRenderContext context,Camera camera)
    {
        if(parts==null || !own)return;
        foreach(var r in parts)if(r)r.forceRenderingOff=camera==own;
    }
    bool Bind()
    {
        bag=GetComponent<Inventory>();
        var a=GetComponentInChildren<Animator>();
        if(!bag || !a || !a.isHuman)return false;
        chest=a.GetBoneTransform(HumanBodyBones.Chest)??a.GetBoneTransform(HumanBodyBones.Spine);
        neck=a.GetBoneTransform(HumanBodyBones.Neck)??a.GetBoneTransform(HumanBodyBones.Head);
        left=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);right=a.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var player=GetComponent<PlayerAttack>();
        own=player?player.playerCamera:null;
        return chest && neck && left && right;
    }
    void LateUpdate()
    {
        if(!bound && !(bound=Bind()))return;
        var def=bag.Gear(GearSlot.Chest)?.definition;
        if(def && !def.equippedModel)def=null;
        if(def!=Worn)
        {
            if(Piece)Destroy(Piece.gameObject);
            Worn=def;Piece=null;parts=null;
            if(def)
            {
                Piece=Instantiate(def.equippedModel,transform).transform;
                Piece.name="Worn "+def.displayName;
                foreach(var c in Piece.GetComponentsInChildren<Collider>())Destroy(c);
                parts=Piece.GetComponentsInChildren<Renderer>();
            }
        }
        if(!Piece)return;
        // Shoulder line and spine give the torso's frame; the piece's origin sits between the shoulders, a hand below.
        var mid=(left.position+right.position)*.5f;
        var up=(neck.position-chest.position).normalized;
        var across=(right.position-left.position).normalized;
        var fwd=Vector3.Cross(across,up).normalized;
        if(fwd.sqrMagnitude<.5f)return;
        Piece.SetPositionAndRotation(mid+up*Worn.gripOffset.y+fwd*Worn.gripOffset.z,Quaternion.LookRotation(fwd,up));
        float width=Vector3.Distance(left.position,right.position);
        // Models are cut for shoulders 0.36 m apart.
        Piece.localScale=Vector3.one*Mathf.Clamp(width/.36f,.7f,1.5f)/Mathf.Max(.01f,transform.lossyScale.x);
    }
}
