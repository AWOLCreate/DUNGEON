# The Last Sovereign's skeleton, built from joints.py, with the harness hung on it. The supplied DUNGEON_Forsaken_King.blend
# is his reference and is never opened or written here: every plate is made by armour.py, head.py, blade.py and cloth.py.
# Meshes are kept apart by what moves or changes: Harness, Cape (live cloth in the game), Cloth, Greatsword, Sapphire,
# Gaze, and what appears later: Socket, Ember, Edge.
import bpy, math
import numpy as np
from mathutils import Vector as V
import joints as J
from joints import v3,unit,right
TIP,POMMEL,GRIP,GUARD=[V(x.tolist()) for x in(J.TIP,J.POMMEL,J.GRIP,J.GUARD)]
MAIN=['Harness','Cape','Cloth','Greatsword','Sapphire','Gaze','Socket','Ember','Edge']

def skeleton():
    """name, parent, head, tail. The tails only matter for the few bones whose direction the game reads."""
    import armour as A
    out=[];tail=dict(Core=(0,-.24,0),Visor=(0,-.2,0),Crown=(0,0,.4))
    for n,p,h in J.BONES:out.append((n,p,v3(*h),v3(*h)+v3(*tail.get(n,(0,0,.25)))))
    way=dict(Pauld=(.157,0,.241),Arm=J.UP*.3,Elbow=(0,0,.15),Fore=J.FORE*.3,Cuff=J.FORE*.12,Hand=J.FORE*.2,Thigh=(0,0,-.4),Tasset=(0,-.2,0),Knee=(0,-.2,0),Shin=(0,0,-.4),Foot=(0,-.3,0),Toe=(0,-.15,0))
    K_,B0=A.KNUCKLE,A.BENDS[0];side=[(n,p,v3(*h),v3(*way[n])) for n,p,h in J.SIDE]
    for f,y in(('A',.075),('B',-.075)):
        side+=[('Fing%s1'%f,'Hand',A.h1(K_[0],y,K_[1]),J.HX_*.08),('Fing%s2'%f,'Fing%s1'%f,A.h1(B0[0],y,B0[1]),J.HX_*.08)]
    side+=[('Thumb1','Hand',A.h1(*A.THUMB[1]),J.HX_*.08),('Thumb2','Thumb1',A.h1(*A.THUMB[2]),J.HX_*.08)]
    names={x[0] for x in side}
    for k in 'LR':
        m=(lambda v:v) if k=='L' else right
        for n,p,h,t in side:out.append((n+k,p+k if p in names else p,m(h),m(h+t)))
    b=J.BLADE;out+=[('Sword','HandR',J.GRIP,J.GRIP+b*.3),('Guard','Sword',J.GUARD,J.GUARD+b*.2),('Tip','Sword',J.TIP,J.TIP+b*.1)]
    return out

def armature():
    d=bpy.data.armatures.new('Sovereign');arm=bpy.data.objects.new('Sovereign',d);bpy.context.scene.collection.objects.link(arm)
    for x in bpy.context.selected_objects:x.select_set(False)
    bpy.context.view_layer.objects.active=arm;arm.select_set(True);bpy.ops.object.mode_set(mode='EDIT');e=d.edit_bones
    for n,p,h,t in skeleton():
        b=e.new(n);b.head=h.tolist();b.tail=t.tolist();b.use_deform=True
        if p:b.parent=e[p];b.use_connect=False
    bpy.ops.object.mode_set(mode='OBJECT')
    for p in arm.pose.bones:p.rotation_mode='QUATERNION'
    return arm

def build(skip=(),shaded=True):
    """An empty scene, his skeleton, and everything he wears weighted to it."""
    import armour,head,blade,cloth,forge
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    arm=armature();made=armour.make(arm=arm,skip=skip)
    if shaded:
        for o in made:forge.shade(o)
    return arm

def rigid(name,verts,faces,mat,bone,arm):
    me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(ob)
    me.uv_layers.new(name='UV');me.materials.append(mat)
    ob.vertex_groups.new(name=bone).add(range(len(verts)),1,'REPLACE')
    ob.parent=arm;a=ob.modifiers.new('Harness','ARMATURE');a.object=arm
    return ob
