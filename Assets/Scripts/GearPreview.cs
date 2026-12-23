using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Model and character previews for the creation and Starting Armory screens (progression spec sections 41 and 42).
//   GearPreview.Item(d)            a turning picture of one item's own game model
//   GearPreview.Body(player,kit)   the player's own body, in its own look and pose this moment, wearing the kit: the
//                                  same fitted armour WornArmor puts on in play and the weapons in the same grips
// Both are drawn on demand into textures on a stage far below the world on a layer no game camera draws, lit by their
// own lights, and cleared away a few seconds after the screen stops asking. Draw them with GUI.DrawTexture.
[DefaultExecutionOrder(11000)]
public sealed class GearPreview : MonoBehaviour
{
    public const int Layer=30;
    static readonly Vector3 Stage=new(0,-12000,0);
    static GearPreview host;
    static GearPreview Host
    {
        get
        {
            if(host)return host;
            host=new GameObject("Gear preview"){hideFlags=HideFlags.DontSave}.AddComponent<GearPreview>();
            DontDestroyOnLoad(host.gameObject);
            return host;
        }
    }

    // ---- One item.
    sealed class Shot{public ItemDefinition def;public GameObject model;public Camera cam;public RenderTexture rt;public float asked;public Bounds bounds;}
    readonly Dictionary<ItemDefinition,Shot> shots=new();
    int nextSlot;
    public static Texture Item(ItemDefinition d,int size=256)
    {
        if(!d || !d.equippedModel)return d?d.icon:null;
        var h=Host;
        if(!h.shots.TryGetValue(d,out var s))h.shots[d]=s=h.Make(d,size);
        s.asked=Time.unscaledTime;
        return s.rt;
    }
    Shot Make(ItemDefinition d,int size)
    {
        var at=Stage+Vector3.right*(12*(++nextSlot));
        var root=new GameObject("Preview "+d.displayName);root.transform.SetParent(transform,false);root.transform.position=at;
        var model=Instantiate(d.equippedModel,root.transform,false);
        Strip(model);
        // A fitted armour piece is shown as it sits on the body at rest.
        var piece=model.GetComponent<ArmorPiece>();
        if(piece)
        {
            var smr=model.GetComponent<SkinnedMeshRenderer>();
            var mesh=smr.sharedMesh;var mats=smr.sharedMaterials;
            DestroyImmediate(smr);
            model.AddComponent<MeshFilter>().sharedMesh=mesh;model.AddComponent<MeshRenderer>().sharedMaterials=mats;
            // Placed as the armour file itself places it (the body's import turn and scale), seen from the front.
            foreach(var file in new[]{"Starter/StarterArmour","Loadout/SpecialArmour"})
            {
                var kit=Resources.Load<GameObject>(file);
                var src=kit?kit.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.sharedMesh==mesh):null;
                if(!src)continue;
                var rel=kit.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
                model.transform.localRotation=Quaternion.Euler(0,180,0)*rel.rotation;model.transform.localScale=rel.lossyScale;
                break;
            }
        }
        // A held item lies across the frame, so a long blade or haft fills it.
        else model.transform.localRotation=Quaternion.Euler(0,0,-38);
        SetLayer(root);
        var b=Measure(model);
        var s=new Shot{def=d,model=model,bounds=b};
        s.rt=new RenderTexture(size,size,24){name="Preview "+d.displayName,antiAliasing=4};
        s.cam=Lens(root.transform,s.rt);
        Lights(root.transform);
        return s;
    }

    // ---- The body.
    sealed class Figure
    {
        public GameObject clone;public Transform[] from,to;public Camera cam;public RenderTexture rt;public float asked;
        public WornArmor worn;public Transform right,left;public string kitKey;public Transform source;public float yaw;
        public ItemDefinition shield;
    }
    Figure figure;
    public static float Turn;
    public static Texture Body(GameObject player,IEnumerable<ItemDefinition> kit,int width=320,int height=440)
    {
        if(!player)return null;
        var h=Host;
        var visual=player.transform.Find("CharacterGroundOffset/AnimatedCharacterVisual");
        if(!visual)return null;
        if(h.figure!=null && (h.figure.source!=visual || h.figure.rt.width!=width || h.figure.rt.height!=height)){h.Drop(h.figure);h.figure=null;}
        h.figure??=h.MakeFigure(visual,width,height);
        var f=h.figure;f.asked=Time.unscaledTime;
        var list=kit?.Where(d=>d).ToList()??new List<ItemDefinition>();
        var key=string.Join("|",list.Select(d=>d.name));
        if(key!=f.kitKey){f.kitKey=key;h.Dress(f,list);}
        return f.rt;
    }
    Figure MakeFigure(Transform visual,int width,int height)
    {
        var root=new GameObject("Preview body");root.transform.SetParent(transform,false);root.transform.position=Stage;
        var clone=Instantiate(visual.gameObject,root.transform,false);
        LookLayers.Copied(visual,clone.transform);
        clone.transform.localPosition=Vector3.zero;clone.transform.localRotation=Quaternion.identity;
        var f=new Figure{clone=clone,source=visual};
        // Every bone of the clone follows the same bone of the player, so the figure stands as the player does.
        var srcSkin=visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.sharedMesh && !r.name.StartsWith("Armour ") && !r.name.StartsWith("Look "));
        var cloneSkin=clone.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r=>r.sharedMesh && !r.name.StartsWith("Armour ") && !r.name.StartsWith("Look "));
        f.from=srcSkin?srcSkin.bones:new Transform[0];f.to=cloneSkin?cloneSkin.bones:new Transform[0];
        var all=clone.GetComponentsInChildren<Transform>(true);
        foreach(var b in clone.GetComponentsInChildren<Behaviour>(true))
            b.enabled=false;
        foreach(var a in clone.GetComponentsInChildren<Animator>(true))a.enabled=false;
        // What the player is carrying and wearing now is not the kit: take it off the figure.
        foreach(var t in all.Where(t=>t && (t.name.StartsWith("Armour ")||t.name=="Cut trace")).ToList())Destroy(t.gameObject);
        f.right=all.FirstOrDefault(t=>t && t.name=="RightGrip");f.left=all.FirstOrDefault(t=>t && t.name=="LeftGrip");
        foreach(var g in new[]{f.right,f.left})if(g)foreach(Transform c in g)Destroy(c.gameObject);
        foreach(var t in all)if(t && (t.name=="HipCarry" || t.name=="BackCarry"))foreach(Transform c in t)Destroy(c.gameObject);
        Strip(clone);
        var skin=cloneSkin;
        // The figure is drawn in full, never with its head hidden as the wearer's own camera has it.
        foreach(var r in clone.GetComponentsInChildren<Renderer>(true)){r.forceRenderingOff=false;r.enabled=true;}
        f.worn=root.AddComponent<WornArmor>();f.worn.Manual(skin);
        SetLayer(root);
        f.rt=new RenderTexture(width,height,24){name="Preview body",antiAliasing=4};
        f.cam=Lens(root.transform,f.rt);f.cam.fieldOfView=24;
        Lights(root.transform);
        return f;
    }
    void Dress(Figure f,List<ItemDefinition> kit)
    {
        foreach(var slot in WornArmor.Slots)f.worn.Wear(slot,kit.FirstOrDefault(d=>d.slot==slot && WornArmor.Piece(d)));
        void Hold(Transform socket,ItemDefinition d,bool offHand)
        {
            if(!socket)return;
            foreach(Transform c in socket)Destroy(c.gameObject);
            if(!d || !d.equippedModel)return;
            var m=Instantiate(d.equippedModel,socket,false).transform;Strip(m.gameObject);
            // The same placement as MeleeContact.Attach and AttachOff.
            GripSeat.Sit(m,d,offHand,offHand?GripSeat.Left(d):GripSeat.Right(d));
            SetLayer(m.gameObject);
        }
        var fists=kit.FirstOrDefault(d=>d.slot==GearSlot.MainHand && d.equippedLeft);
        Hold(f.right,kit.FirstOrDefault(d=>d.slot==GearSlot.MainHand),false);
        Hold(f.left,kit.FirstOrDefault(d=>d.slot==GearSlot.OffHand),true);
        if(fists && f.left && !kit.Any(d=>d.slot==GearSlot.OffHand)){var m=Instantiate(fists.equippedLeft,f.left,false);Strip(m);SetLayer(m);}
        var offItem=kit.FirstOrDefault(d=>d.slot==GearSlot.OffHand);
        f.shield=offItem && offItem.light==LightKind.None && offItem.category==ItemKind.Armor?offItem:null;
        foreach(var r in f.clone.GetComponentsInChildren<Renderer>(true))r.gameObject.layer=Layer;
    }

    // ---- Shared.
    static void Strip(GameObject g)
    {
        ColliderStrip.StripAll(g,true);
        foreach(var r in g.GetComponentsInChildren<Rigidbody>(true))Destroy(r);
        foreach(var l in g.GetComponentsInChildren<Light>(true))l.enabled=false;
        foreach(var a in g.GetComponentsInChildren<AudioSource>(true))a.enabled=false;
        foreach(var p in g.GetComponentsInChildren<ParticleSystem>(true))p.gameObject.SetActive(false);
    }
    static void SetLayer(GameObject g){foreach(var t in g.GetComponentsInChildren<Transform>(true))t.gameObject.layer=Layer;}
    static Bounds Measure(GameObject g)
    {
        var rs=g.GetComponentsInChildren<Renderer>(true);
        if(rs.Length==0)return new Bounds(g.transform.position,Vector3.one*.5f);
        var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;
    }
    static Camera Lens(Transform root,RenderTexture rt)
    {
        var cam=new GameObject("Lens").AddComponent<Camera>();cam.transform.SetParent(root,false);
        cam.enabled=false;cam.cullingMask=1<<Layer;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.06f,.09f,.11f,1);
        cam.targetTexture=rt;cam.fieldOfView=28;cam.nearClipPlane=.02f;cam.farClipPlane=40;cam.allowHDR=false;
        return cam;
    }
    static void Lights(Transform root)
    {
        // A warm key and a cool fill, close by and short-ranged, so nothing in the world is lit by them.
        foreach(var (at,c,i) in new[]{(new Vector3(-1.6f,2.6f,-2.2f),new Color(1,.9f,.78f),9f),(new Vector3(2f,1.4f,-1.2f),new Color(.6f,.72f,.9f),4f),(new Vector3(0,2.2f,2.4f),new Color(.9f,.85f,.8f),5f)})
        {
            var l=new GameObject("Light").AddComponent<Light>();l.transform.SetParent(root,false);l.transform.localPosition=at;
            l.type=LightType.Point;l.range=7;l.intensity=i;l.color=c;l.shadows=LightShadows.None;l.cullingMask=1<<Layer;
        }
    }
    void LateUpdate()
    {
        float now=Time.unscaledTime;
        // No game camera draws the stage's layer, however far it can see.
        foreach(var c in Camera.allCameras)if(c.targetTexture==null || !c.name.StartsWith("Lens"))c.cullingMask&=~(1<<Layer);
        foreach(var s in shots.Values.Where(s=>now-s.asked>4).ToList()){Destroy(s.model.transform.parent.gameObject);s.rt.Release();Destroy(s.rt);shots.Remove(s.def);}
        foreach(var s in shots.Values)
        {
            // Turned slowly so every side is seen; framed on its own size.
            var c=s.bounds.center;float r=Mathf.Max(1e-4f,s.bounds.extents.magnitude);
            s.cam.nearClipPlane=r*.05f;s.cam.farClipPlane=r*8;
            s.model.transform.parent.rotation=Quaternion.identity;
            float yaw=now*35;
            var dir=Quaternion.Euler(14,yaw,0)*Vector3.back;
            s.cam.transform.position=c-dir*(r/Mathf.Sin(s.cam.fieldOfView*.5f*Mathf.Deg2Rad))*1.05f;
            s.cam.transform.rotation=Quaternion.LookRotation(dir);
            s.cam.Render();
        }
        if(figure!=null)
        {
            if(now-figure.asked>4 || !figure.source){Drop(figure);figure=null;return;}
            var f=figure;
            int n=Mathf.Min(f.from.Length,f.to.Length);
            for(int i=0;i<n;i++)
            {
                if(!f.from[i] || !f.to[i])continue;
                f.to[i].SetLocalPositionAndRotation(f.from[i].localPosition,f.from[i].localRotation);
                f.to[i].localScale=f.from[i].localScale;
            }
            var root=f.clone.transform.parent;
            // A shield is on the arm as the player's own is: the figure copies the player's hands, and a hand with a shield in it is
            // already closed on the handle (WeaponHold.Bear). Without one it hangs on the arm (MeleeContact.Strapped).
            if(f.shield && f.left && f.left.childCount>0)
            {
                var mine=f.source?f.source.GetComponentInParent<CombatController>():null;
                var worn=mine && mine.Contact!=null && mine.Contact.Shielding?mine.Contact.OffModel:null;
                if(worn)f.left.GetChild(0).SetLocalPositionAndRotation(worn.localPosition,worn.localRotation);
                else GripSeat.Set(f.left.GetChild(0),f.shield,f.left.TransformPoint(GripSeat.Point(f.shield,true)),MeleeContact.Strapped(f.left,f.shield,root));
            }
            var skin=f.worn.Skin;
            var b=skin?skin.bounds:new Bounds(root.position+Vector3.up,Vector3.one*2);
            float height=Mathf.Max(1,b.size.y);
            var aim=new Vector3(root.position.x,b.center.y,root.position.z);
            var dir=Quaternion.Euler(6,180+Turn,0)*Vector3.back;
            f.cam.transform.position=aim-dir*(height*.62f/Mathf.Tan(f.cam.fieldOfView*.5f*Mathf.Deg2Rad));
            f.cam.transform.rotation=Quaternion.LookRotation(dir);
            f.cam.Render();
        }
        if(shots.Count==0 && figure==null){host=null;Destroy(gameObject);}
    }
    void Drop(Figure f){if(f.clone)Destroy(f.clone.transform.parent.gameObject);if(f.rt){f.rt.Release();Destroy(f.rt);}}
    void OnDestroy()
    {
        foreach(var s in shots.Values)if(s.rt){s.rt.Release();Destroy(s.rt);}
        if(figure?.rt){figure.rt.Release();Destroy(figure.rt);}
        if(host==this)host=null;
    }
}
