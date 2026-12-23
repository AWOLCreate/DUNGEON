using System.Collections.Generic;
using UnityEngine;

// Where gear that is put away sits on the body (MeleeContact.Place, every frame after the pose). The places were tried with every weapon
// in the game over the standing, walking, running and crouching poses of this body; those before were for narrower hips and a smaller head.
//   Hip    swords and maces: between the hip and the arm, sloping back, edge down.
//   Back   long things: across the shoulder blades, clear of the head, never in the ground. Shields stand upright.
//   Belt   small things: behind the hip, foot out a little. A torch lies across the small of the back, a lantern hangs by its ring.
// Each thing is seated by its own measure, so a new one needs nothing here, and with its model's own turn (GripSeat), so an edge lies down
// and a shield's face out as they do in the hand. side is 1 for the main hand's thing and -1 for the other's.
public static class StowSeat
{
    public static void Put(Transform m,ItemDefinition item,float side,Transform body,Transform hips,Transform chest)
    {
        Lay(m,item,side,body,hips,chest);
        // What was laid is the model as it is seated; the model itself is turned, and moved to its held line, inside that.
        var seat=GripSeat.Of(item);
        m.localRotation*=seat.turn;m.localPosition-=m.localRotation*Line(seat);
    }
    static Vector3 Line(GripSeat.Seat seat)=>seat.line?new Vector3(seat.core.x,0,seat.core.z):Vector3.zero;
    static void Lay(Transform m,ItemDefinition item,float side,Transform body,Transform hips,Transform chest)
    {
        var size=Size(item);
        var p=Stows.Point(item);
        // What is long for a belt is slung on the back, and what is short for a sheath hangs at the belt.
        if(p==StowPoint.Belt && item.category==ItemKind.Weapon && size.max.y>.6f)p=StowPoint.Back;
        if(p==StowPoint.Hip && size.size.y<.45f)p=StowPoint.Belt;
        if(p==StowPoint.Back && !chest)p=StowPoint.Hip;
        if(p==StowPoint.Back){Back(m,item,side,size,body,chest);return;}
        if(m.parent!=hips)m.SetParent(hips,false);
        if(p==StowPoint.Hip)
        {
            m.localPosition=new Vector3(.225f*side,.09f,-.03f);
            m.localRotation=Quaternion.Euler(235,0,0)*Quaternion.Euler(0,-90,0);
            return;
        }
        bool torch=item.light==LightKind.Torch,lantern=item.light==LightKind.Lantern;
        var turn=torch?Quaternion.Euler(0,0,112*side):lantern?Quaternion.identity:Quaternion.Euler(200,0,0)*Quaternion.Euler(0,size.size.x<size.size.z-1e-4f?90:0,0);
        var box=Turned(size,turn);
        // Its upper end at the belt, its near face just off the back of the hip.
        m.localRotation=turn;
        m.localPosition=new Vector3((torch?0:.1f*side)-box.center.x,(torch?.13f:.1f)-box.max.y,-(torch?.15f:lantern?.165f:.142f)-box.max.z);
    }
    // Set from the body's own facing, so a twist of the chest never swings a slung staff through it.
    static void Back(Transform m,ItemDefinition item,float side,Bounds size,Transform body,Transform chest)
    {
        if(m.parent!=chest)m.SetParent(chest,true);
        Vector3 r=body.right,u=body.up,f=body.forward;
        bool shield=item.category==ItemKind.Armor,headUp=Stows.HeadUp(item),bow=headUp && size.size.y<.8f;
        float way=shield || headUp?1:-1;                                        // which way its own up goes
        // Staffs and bows stand steeper; blades, axes and hammers pass below the head; a crossbow hangs low, for its bow is wide.
        var dir=(u-r*(side*(shield?0:headUp?.6f:.95f))).normalized*way;
        // A shield as tall as the trunk stands further off, clear of the back of the head.
        float gap=shield && size.size.y>.8f?.21f:.155f;
        var at=chest.position+u*(shield?0:bow?-.2f:headUp?0:.09f)-f*(gap-size.min.z)-dir*size.center.y;
        float low=Vector3.Dot(at+dir*(way>0?size.min.y:size.max.y)-body.position,u);
        if(!shield && low<.1f)at+=dir*(way*(.1f-low)/Mathf.Abs(Vector3.Dot(dir,u)));
        m.SetPositionAndRotation(at,Quaternion.LookRotation(Vector3.ProjectOnPlane(-f,dir).normalized,dir));
    }
    // The boxes of the models that have a turn of their own, as they are once turned: their meshes cannot be read in the game, and a
    // turned box would be far larger than the thing in it.
    static readonly Dictionary<string,Bounds> turned=new()
    {
        ["IronHalberdModel"]=Box(-.434f,-.6499f,-.1154f,.3587f,1.6991f,.0488f),
        ["IronKatanaModel"]=Box(-.0379f,-.174f,-.0366f,.0384f,.85f,.0347f),
        ["IronScimitarModel"]=Box(-.0751f,-.0951f,-.0298f,.0784f,.7746f,.0287f),
        ["BoneScytheModel"]=Box(-.0837f,-.177f,-.0453f,.6054f,1.5905f,.0436f),
        ["RelicModel"]=Box(-.1009f,-.1181f,-.0171f,-.0165f,.2363f,.0639f),
        ["GreatshieldModel"]=Box(-.3659f,-.6179f,.051f,.3794f,.6197f,.1174f),
        ["GrimoireModel"]=Box(-.0212f,-.0528f,-.0245f,.0362f,.1538f,.1365f),
        ["WoodenShieldModel"]=Box(-.2617f,-.276f,-.0954f,.2968f,.2758f,.0252f),
        ["MirroredBucklerModel"]=Box(-.1993f,-.1723f,-.1881f,.1157f,.1522f,-.0038f),
        ["WardModel"]=Box(-.2792f,-.2813f,-.1027f,.2786f,.2802f,.0328f),
    };
    static Bounds Box(float x,float y,float z,float X,float Y,float Z)=>new(new Vector3(x+X,y+Y,z+Z)*.5f,new Vector3(X-x,Y-y,Z-z));
    // The box a model fills in its own space, as it is seated, measured once.
    static readonly Dictionary<GameObject,Bounds> sizes=new();
    static Bounds Size(ItemDefinition item)
    {
        var model=item.equippedModel;
        if(sizes.TryGetValue(model,out var box))return box;
        if(turned.TryGetValue(model.name,out box))return sizes[model]=box;
        bool any=false;var root=model.transform.worldToLocalMatrix;
        foreach(var part in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!part.sharedMesh)continue;
            var to=root*part.transform.localToWorldMatrix;var b=part.sharedMesh.bounds;
            for(int i=0;i<8;i++)
            {
                var p=to.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                if(any)box.Encapsulate(p);else{box=new Bounds(p,Vector3.zero);any=true;}
            }
        }
        box.center-=Line(GripSeat.Of(item));
        return sizes[model]=box;
    }
    static Bounds Turned(Bounds b,Quaternion q)
    {
        Vector3 x=q*new Vector3(b.extents.x,0,0),y=q*new Vector3(0,b.extents.y,0),z=q*new Vector3(0,0,b.extents.z);
        return new Bounds(q*b.center,2*new Vector3(Mathf.Abs(x.x)+Mathf.Abs(y.x)+Mathf.Abs(z.x),Mathf.Abs(x.y)+Mathf.Abs(y.y)+Mathf.Abs(z.y),Mathf.Abs(x.z)+Mathf.Abs(y.z)+Mathf.Abs(z.z)));
    }
}
