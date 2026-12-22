using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Puts the chosen look (Appearance.Shown) on a player body. Each piece was modelled in the body's model space, so its
// place on its bone is the bone's bind pose applied to that space: bindpose x (skin in model root)^-1 x (piece in
// its own model root). It then follows the bone through every animation and the ragdoll, like the skin around it.
// Cloaks, hoods, long hair and clothes bend: they are skinned meshes on the body's own bones and bind poses, as fitted armour is.
// The wearer's own camera does not draw the pieces (a hood would fill a first-person view).
[DefaultExecutionOrder(10950)]
public sealed class WornLook : MonoBehaviour
{
    public SkinnedMeshRenderer Skin {get;private set;}
    public readonly List<GameObject> Worn=new();
    readonly List<Renderer> parts=new();
    Camera own;
    int shown=-1;
    // Counts the times the body was dressed, so WornArmor knows when to settle again what shows (LookLayers).
    public int Dressed {get;private set;}
    void OnEnable(){RenderPipelineManager.beginCameraRendering+=Hide;RenderPipelineManager.endCameraRendering+=Show;}
    void OnDisable(){RenderPipelineManager.beginCameraRendering-=Hide;RenderPipelineManager.endCameraRendering-=Show;Unseen(false);}
    void Hide(ScriptableRenderContext context,Camera camera)
    {
        if(own)Unseen(camera==own);
    }
    void Show(ScriptableRenderContext context,Camera camera)=>Unseen(false);
    void Unseen(bool hidden){foreach(var r in parts)OwnView.Hide(r,hidden);}
    bool Bind()
    {
        var visual=transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        Skin=visual?visual.GetComponentInChildren<SkinnedMeshRenderer>():null;
        var player=GetComponent<PlayerAttack>();
        own=player?player.playerCamera:null;
        return Skin && Skin.sharedMesh && AppearanceParts.Set;
    }
    void LateUpdate()
    {
        if(shown==Appearance.Version && Skin)return;
        if(!Skin && !Bind())return;
        shown=Appearance.Version;
        Dress(Appearance.Shown);
    }
    public void Dress(Appearance.Look look)
    {
        // Destroyed at the end of the frame: renamed, so that LookLayers does not count the old pieces with the new.
        foreach(var w in Worn)if(w){w.name="Taken off";Destroy(w);}
        Worn.Clear();parts.Clear();
        var set=AppearanceParts.Set;
        foreach(var id in Appearance.WornIds(look))
        {
            var piece=Attach(set,id);
            if(!piece)continue;
            Worn.Add(piece);
            foreach(var r in piece.GetComponentsInChildren<Renderer>())
            {
                parts.Add(r);
                foreach(var m in r.materials)
                {
                    string n=m.name;
                    if(n.StartsWith("Hair"))Paint(m,Appearance.HairColours[look.hairColour].colour);
                    else if(n.StartsWith("Cloth"))Paint(m,Appearance.Dyes[look.dye].colour);
                    else if(n.StartsWith("Trim"))Paint(m,Appearance.Trims[look.trim].colour);
                    else if(n.StartsWith("Wear"))Paint(m,Appearance.Dyes[look.dye2].colour);
                }
            }
        }
        // Skin: every tone, the default included, is painted (Appearance.Skins).
        var body=Skin.material;
        Paint(body,Appearance.Skins[look.skin].colour);
        foreach(var arms in FindObjectsByType<FirstPersonViewModel>())
            if(arms.TryGetComponent<SkinnedMeshRenderer>(out var a) && a.sharedMesh)
                a.sharedMaterial=body;
        EyeActor.Wear(this,look);
        Dressed++;
        // Shows one cut of each piece. A body that wears armour has this done again by WornArmor, a moment later in the same frame.
        LookLayers.Settle(Skin.transform.parent,_=>null);
        GetComponent<Health>()?.RefreshDamageFlashBaseline();
    }
    static void Paint(Material m,Color c){if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);if(m.HasProperty("_Color"))m.SetColor("_Color",c);}
    GameObject Attach(AppearanceParts set,string id)
    {
        var source=set.transform.Find(id);
        if(source && source.TryGetComponent<LookPiece>(out var soft))return AttachSoft(soft,id);
        string boneName=set.Bone(id);
        if(!source || boneName==null)return null;
        var bones=Skin.bones;int b=-1;
        for(int i=0;i<bones.Length;i++)if(bones[i] && bones[i].name==boneName){b=i;break;}
        if(b<0)return null;
        var root=Skin.transform.parent;
        var skinInRoot=root.worldToLocalMatrix*Skin.transform.localToWorldMatrix;
        var pieceInRoot=Matrix4x4.TRS(source.localPosition,source.localRotation,source.localScale);
        var m=Skin.sharedMesh.bindposes[b]*skinInRoot.inverse*pieceInRoot;
        var go=Instantiate(source.gameObject,bones[b],false);
        go.name="Look "+id;
        go.transform.localPosition=m.GetColumn(3);
        go.transform.localRotation=m.rotation;
        go.transform.localScale=m.lossyScale;
        go.layer=Skin.gameObject.layer;
        ColliderStrip.StripAll(go);
        return go;
    }
    // A piece that bends: its mesh with the body's own bind poses, on the body's own bones (compare WornArmor.Wear).
    static readonly Dictionary<Mesh,Mesh> fitted=new();
    GameObject AttachSoft(LookPiece soft,string id)
    {
        var body=Skin.bones;var binds=Skin.sharedMesh.bindposes;
        var at=new Dictionary<string,int>();
        for(int i=0;i<body.Length;i++)if(body[i] && i<binds.Length)at[body[i].name]=i;
        var go=Instantiate(soft.gameObject,Skin.transform.parent,false);
        go.name="Look "+id;
        var smr=go.GetComponent<SkinnedMeshRenderer>();var mesh=smr.sharedMesh;
        if(!fitted.TryGetValue(mesh,out var fit) || !fit)
        {
            fit=Instantiate(mesh);fit.name=mesh.name;
            var own=mesh.bindposes;var laid=new Matrix4x4[soft.bones.Length];
            for(int i=0;i<laid.Length;i++)laid[i]=at.TryGetValue(soft.bones[i],out int b)?binds[b]:i<own.Length?own[i]:Matrix4x4.identity;
            fit.bindposes=laid;fitted[mesh]=fit;
        }
        smr.sharedMesh=fit;
        var bones=new Transform[soft.bones.Length];
        for(int i=0;i<bones.Length;i++)bones[i]=at.TryGetValue(soft.bones[i],out int b)?body[b]:Skin.rootBone;
        smr.bones=bones;smr.rootBone=Skin.rootBone;
        go.transform.SetLocalPositionAndRotation(Skin.transform.localPosition,Skin.transform.localRotation);
        go.transform.localScale=Skin.transform.localScale;
        smr.localBounds=Skin.localBounds;smr.updateWhenOffscreen=Skin.updateWhenOffscreen;
        go.layer=Skin.gameObject.layer;
        ColliderStrip.StripAll(go);
        return go;
    }
}
