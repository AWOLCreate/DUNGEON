using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// How every weapon sits in the hand, seen from outside and through the character's own eyes. For each weapon one sheet of
// pictures (at rest and on guard: front, three-quarter, right side, rear, the hand close up, first person) and the numbers
// a wrong grip shows in: which way the striking end points, where the edge or head faces, and how far the grip is from the palm.
public static partial class PhaseIIITest
{
    public static void Grips()=>Begin("ixgrips",CombatLabBuild.Scene);

    const int GW=300,GH=340,GCols=7;
    static void GripShot(Texture2D sheet,int x,int y,Vector3 at,Vector3 from,float size,Camera use=null)
    {
        var cam=use;
        GameObject made=null;
        if(!cam)
        {
            made=new GameObject("Grip view");cam=made.AddComponent<Camera>();
            cam.enabled=false;cam.orthographic=true;cam.orthographicSize=size;cam.nearClipPlane=.05f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.2f,.21f,.24f);
            cam.transform.position=at+from;cam.transform.rotation=Quaternion.LookRotation(-from.normalized,Vector3.up);
        }
        var rt=RenderTexture.GetTemporary(GW,GH,24);var keep=cam.targetTexture;var last=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,GW,GH),x*GW,sheet.height-(y+1)*GH);sheet.Apply();}
        finally{cam.targetTexture=keep;RenderTexture.active=last;RenderTexture.ReleaseTemporary(rt);if(made)Object.DestroyImmediate(made);}
    }

    static IEnumerator GripsRun()
    {
        foreach(var _ in Run(Arm(true)))yield return null;
        hp.ConfigureState(9000,9000,false);
        StatusTuning.Live.enabled=false;
        foreach(var m in MonsterBrain.Living.ToList())m.gameObject.SetActive(false);
        PlacePlayer(new Vector3(-14,.12f,-12),0);
        var view=p.GetComponent<ThirdPersonAnimationTest>();
        var body=p.GetComponentInChildren<Animator>();
        var me=p.transform;
        string folder=System.IO.Path.Combine(Directory.GetCurrentDirectory(),"Art","PhaseIX","Logs");
        Directory.CreateDirectory(folder);   // run logs are not committed, so a fresh checkout has no such folder
        var names=new[]{"Wayfarer","Wayfarer+Ward","Mace","Mace+Symbol","Wayfarer+Torch","Wayfarer+Lantern","Staff","Greatsword","Spear","Warhammer","Dagger","Battleaxe","Longbow"};
        var only=System.Environment.GetEnvironmentVariable("GRIPS_ONLY");
        if(!string.IsNullOrEmpty(only))names=only.Split(',');
        var ward=Resources.Load<ItemDefinition>("Loadout/Ward");

        IEnumerable Hold(ItemDefinition d,GearSlot slot)
        {
            while(c.Attack!=null)yield return null;
            if(!bag.items.Any(i=>i.definition==d))bag.AddItem(d.Create());
            if(bag.Gear(slot)==null || bag.Gear(slot).definition!=d)bag.Equip(bag.items.FindIndex(i=>i.definition==d),slot);
            float until=Time.time+3;
            while(Time.time<until && !(c.CanInteract && (slot!=GearSlot.MainHand || c.Weapon==d)))yield return null;
            foreach(var _ in Wait(.8f))yield return null;
        }
        // The weapon's own shape: which of its axes is long, which is wide and which is thin, and where its bulk sits.
        (Vector3 size,Vector3 centre) Shape(Transform model)
        {
            var b=new Bounds();bool any=false;
            foreach(var f in model.GetComponentsInChildren<MeshFilter>())
            {
                if(!f.sharedMesh)continue;
                var mb=f.sharedMesh.bounds;
                for(int i=0;i<8;i++)
                {
                    var corner=mb.center+Vector3.Scale(mb.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    var local=model.InverseTransformPoint(f.transform.TransformPoint(corner));
                    if(!any){b=new Bounds(local,Vector3.zero);any=true;}else b.Encapsulate(local);
                }
            }
            return (b.size,b.center);
        }
        string V(Vector3 v)=>$"({v.x:+0.00;-0.00},{v.y:+0.00;-0.00},{v.z:+0.00;-0.00})";

        foreach(string name in names)
        {
            var parts=name.Split('+');
            var d=Resources.Load<ItemDefinition>("Loadout/"+parts[0]);
            var offDef=parts.Length>1?Resources.Load<ItemDefinition>("Loadout/"+parts[1]):null;
            if(!d){Check(false,"no weapon called "+name);continue;}
            if(bag.Gear(GearSlot.OffHand)!=null){bag.Unequip(bag.items.FindIndex(i=>i.definition==bag.Gear(GearSlot.OffHand).definition));yield return null;}
            foreach(var _ in Hold(d,GearSlot.MainHand))yield return null;
            if(offDef){foreach(var _ in Hold(offDef,GearSlot.OffHand))yield return null;}
            bool shield=false;
            var sheet=new Texture2D(GW*GCols,GH*(shield?3:2),TextureFormat.RGB24,false);
            for(int row=0;row<(shield?3:2);row++)
            {
                c.SetGuardInput(row>=1);
                if(view)view.SetThirdPerson(true);
                foreach(var _ in Wait(.9f))yield return null;
                var handR=body.GetBoneTransform(HumanBodyBones.RightHand);var handL=body.GetBoneTransform(HumanBodyBones.LeftHand);
                var mid=me.position+Vector3.up*1.0f;
                Vector3 Round(float angle,float pitch=.1f)=>(Quaternion.Euler(0,angle,0)*me.forward+Vector3.up*pitch).normalized*6;
                GripShot(sheet,0,row,mid,Round(0),1.15f);
                GripShot(sheet,1,row,mid,Round(50),1.15f);
                GripShot(sheet,2,row,mid,Round(90),1.15f);
                GripShot(sheet,3,row,mid,Round(180),1.15f);
                var focus=offDef?handL:handR;float close=offDef?.42f:.22f;
                GripShot(sheet,4,row,focus.position,Round(offDef?-60:60,.25f).normalized*1.6f,close);
                GripShot(sheet,5,row,focus.position,Round(offDef?-150:150,.5f).normalized*1.6f,close);
                var model=c.Contact!=null?c.Contact.Model:null;
                if(row==0 && model)
                {
                    var (size,centre)=Shape(model);
                    var local=Quaternion.Inverse(me.rotation);
                    var fore=(handR.position-body.GetBoneTransform(HumanBodyBones.RightLowerArm).position).normalized;
                    var knuckle=(body.GetBoneTransform(HumanBodyBones.RightMiddleProximal).position-handR.position).normalized;
                    // The striking end is carried up or ahead, never back at the wielder; a one-sided head leads with its working side.
                    var ahead=local*model.up;float side=centre.x*Vector3.Dot(local*model.right,Vector3.forward);
                    int lead=parts[0]=="Battleaxe"?1:parts[0]=="Warhammer"?-1:0;
                    if(offDef==null)Check((ahead.z>.2f || ahead.y>.5f) && ahead.z>-.2f && (lead==0 || side*lead>0) && Vector3.Distance(model.position,handR.position)<.6f,
                        $"{name} is held the right way round: its striking end points {V(ahead)} in the body's frame"+(lead!=0?", and its "+(parts[0]=="Battleaxe"?"blade":"hammer face")+" leads":""));
                    Debug.Log($"GRIP {name}: size {V(size)} centre {V(centre)}; in the body's frame (x right, y up, z forward) its length points {V(local*model.up)}, its x {V(local*model.right)}, its z {V(local*model.forward)}; "+
                        $"knuckles point {V(local*knuckle)}; forearm {V(local*fore)}; length against forearm {Vector3.Angle(model.up,fore):F0} deg; grip {Vector3.Distance(model.position,handR.position)*100:F1} cm from the wrist; parent {model.parent.name}");
                }
                var offModel=c.Contact!=null?c.Contact.OffModel:null;
                if(offDef && offModel)
                {
                    var local=Quaternion.Inverse(me.rotation);
                    var need=(Quaternion.Inverse(offModel.parent.rotation)*Quaternion.LookRotation(me.forward,Vector3.up)).eulerAngles;
                    Debug.Log($"GRIP {name} {(row==0?"rest":"guard")}: off-hand model up {V(local*offModel.up)} forward {V(local*offModel.forward)} right {V(local*offModel.right)}; {Vector3.Distance(offModel.position,handL.position)*100:F1} cm from the wrist; to face forward its grip turn would be ({need.x:F0},{-need.y:F0},{-need.z:F0})");
                }
                else if(offDef)Debug.Log($"GRIP {name}: NOTHING in the off hand");
                if(offDef && row==1)
                {
                    bool faces=offDef.light!=LightKind.None || offModel && Vector3.Dot(offModel.forward,me.forward)>.8f && offModel.up.y>.8f;
                    Check(offModel && offModel.gameObject.activeInHierarchy && faces,$"{offDef.displayName} is shown in the off hand"+(offDef.light==LightKind.None?", upright and facing forward on guard":""));
                }
                // Through the character's own eyes.
                if(view)view.SetThirdPerson(false);
                foreach(var _ in Wait(.7f))yield return null;
                GripShot(sheet,6,row,Vector3.zero,Vector3.zero,0,p.playerCamera?p.playerCamera:Camera.main);
            }
            c.SetGuardInput(false);
            File.WriteAllBytes(System.IO.Path.Combine(folder,"Grips-"+name+".png"),sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Check(true,"sheet written for "+name);
            foreach(var _ in Wait(.3f))yield return null;
        }
        StatusTuning.Live.enabled=true;
    }
}
