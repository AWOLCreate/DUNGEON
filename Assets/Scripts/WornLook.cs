using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Puts the chosen look (Appearance.Shown) on a player body. Each piece was modelled in the body's model space, so its
// place on its bone is the bone's bind pose applied to that space: bindpose x (skin in model root)^-1 x (piece in
// its own model root). It then follows the bone through every animation and the ragdoll, like the skin around it.
// The wearer's own camera does not draw the pieces (a hood would fill a first-person view).
[DefaultExecutionOrder(10950)]
public sealed class WornLook : MonoBehaviour
{
    public SkinnedMeshRenderer Skin {get;private set;}
    public readonly List<GameObject> Worn=new();
    readonly List<Renderer> parts=new();
    Camera own;
    int shown=-1;
    Color clay;bool clayRead;
    void OnEnable()=>RenderPipelineManager.beginCameraRendering+=Hide;
    void OnDisable()=>RenderPipelineManager.beginCameraRendering-=Hide;
    void Hide(ScriptableRenderContext context,Camera camera)
    {
        if(!own)return;
        foreach(var r in parts)if(r)r.forceRenderingOff=camera==own;
    }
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
        foreach(var w in Worn)if(w)Destroy(w);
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
                }
            }
        }
        // Skin: the first tone is the body's own clay, left as it is.
        var body=Skin.material;
        if(!clayRead){clay=body.HasProperty("_BaseColor")?body.GetColor("_BaseColor"):Color.white;clayRead=true;}
        Paint(body,look.skin==0?clay:Appearance.Skins[look.skin].colour);
        foreach(var arms in FindObjectsByType<FirstPersonViewModel>())
            if(arms.TryGetComponent<SkinnedMeshRenderer>(out var a) && a.sharedMesh)
                a.sharedMaterial=body;
        GetComponent<Health>()?.RefreshDamageFlashBaseline();
    }
    static void Paint(Material m,Color c){if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);if(m.HasProperty("_Color"))m.SetColor("_Color",c);}
    GameObject Attach(AppearanceParts set,string id)
    {
        var source=set.transform.Find(id);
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
        foreach(var c in go.GetComponentsInChildren<Collider>())Destroy(c);
        return go;
    }
}
