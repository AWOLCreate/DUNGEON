# The Last Sovereign of Kista: turns the supplied DUNGEON_Forsaken_King.blend into the game's derived rig.
#   blender -b DUNGEON_Forsaken_King.blend --python king.py -- <out folder> [sheet Clip,Clip...]
# The supplied file is never written. What changes on the derived copy:
#  - bones take the names the game reads (MAP) and gain Crown, PauldL/R (shoulder shells that follow half the arm),
#    Guard and Tip (the blade's two ends, for the swept weapon path), Core (the sapphire) and Visor;
#  - meshes are joined by what moves or changes apart: Harness, Cape (live cloth in the game), Cloth, Greatsword, Sapphire, Gaze.
import bpy, math
from mathutils import Vector as V, Matrix as M, Quaternion as Q

MAP={'Root':'Base','Hips':'Root','Spine':'Spine','Chest':'Chest','Head':'Mask',
 'UpperArm.R':'ArmR','Forearm.R':'ForeR','Hand.R':'HandR','Sword':'Sword',
 'UpperArm.L':'ArmL','Forearm.L':'ForeL','Hand.L':'HandL',
 'Cape.01':'Mantle','Cape.02':'Mantle2','Cape.03':'Mantle3',
 'Thigh.R':'ThighR','Shin.R':'ShinR','Foot.R':'FootR','Thigh.L':'ThighL','Shin.L':'ShinL','Foot.L':'FootL',
 'Tabard':'Tabard','Tabard hem':'Hem'}
TIP=V((-1.7109,-1.1555,.0117));POMMEL=V((-1.2629,-.8384,3.8518));GRIP=V((-1.301,-.864,3.35))
GUARD=V((-1.375,-.917,2.90))

def build():
    o=bpy.data.objects
    arm=o['Forsaken King']
    arm.animation_data_clear()
    for p in arm.pose.bones:
        p.matrix_basis=M.Identity(4);p.rotation_mode='QUATERNION'
    for x in list(o):
        if x.type in('LIGHT','CAMERA') or x.name=='Slate floor':o.remove(x)
    for a in list(bpy.data.actions):bpy.data.actions.remove(a)
    for a,b in MAP.items():arm.data.bones[a].name='~'+b
    for b in MAP.values():arm.data.bones['~'+b].name=b
    for m in o:
        if m.type!='MESH':continue
        for g in m.vertex_groups:
            if g.name.startswith('~'):g.name=g.name[1:]
    bpy.context.view_layer.objects.active=arm
    for x in bpy.context.selected_objects:x.select_set(False)
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    e=arm.data.edit_bones
    def add(n,a,b,parent,like=None):
        k=e.new(n);k.head=a;k.tail=b;k.parent=e[parent]
        if like:k.roll=e[like].roll
        k.use_deform=True
    add('Crown',(0,0,4.9),(0,0,5.3),'Mask')
    for s,k in((-1,'R'),(1,'L')):add('Pauld'+k,(s*.893,0,4.159),(s*1.05,0,4.4),'Chest')
    add('Guard',GUARD,GUARD+(TIP-GUARD).normalized()*.2,'Sword')
    add('Tip',TIP,TIP+(TIP-GUARD).normalized()*.1,'Sword')
    add('Core',(0,-.66,3.98),(0,-.9,3.98),'Chest')
    add('Visor',(0,-.3,4.795),(0,-.5,4.795),'Mask')
    for b in e:b.use_connect=False
    bpy.ops.object.mode_set(mode='OBJECT')
    def regroup(name,new):
        m=o[name]
        for g in list(m.vertex_groups):m.vertex_groups.remove(g)
        m.vertex_groups.new(name=new).add(range(len(m.data.vertices)),1,'REPLACE')
    regroup('Broken diadem','Crown')
    regroup('Royal pauldron.R','PauldR');regroup('Royal pauldron.L','PauldL')
    # Glowing parts leave their plates.
    def split(name,mats,new):
        m=o[name]
        for x in bpy.context.selected_objects:x.select_set(False)
        bpy.context.view_layer.objects.active=m;m.select_set(True)
        idx=[i for i,t in enumerate(m.data.materials) if t.name in mats]
        for p in m.data.polygons:p.select=p.material_index in idx
        for v in m.data.vertices:v.select=False
        for ed in m.data.edges:ed.select=False
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_mode(type='FACE')
        bpy.ops.mesh.separate(type='SELECTED');bpy.ops.object.mode_set(mode='OBJECT')
        got=[x for x in bpy.context.selected_objects if x is not m][0];got.name=new
        return got
    split('Reliquary',('14 | Sapphire','15 | Azure facets','20 | Fracture'),'Sapphire')
    split('The blind helm',('16 | Spectral gaze',),'Gaze')
    def join(names,new):
        for x in bpy.context.selected_objects:x.select_set(False)
        for n in names:o[n].select_set(True)
        bpy.context.view_layer.objects.active=o[names[0]]
        if len(names)>1:bpy.ops.object.join()
        o[names[0]].name=new;o[new].data.name=new
    o['Royal mantle'].shape_key_clear()
    join(['Royal mantle'],'Cape');join(['Heraldic fall'],'Cloth')
    join(['Kings greatsword'],'Greatsword')
    rest=[x.name for x in o if x.type=='MESH' and x.name not in('Cape','Cloth','Greatsword','Sapphire','Gaze')]
    join(rest,'Harness')
    socket(arm)
    # One slot per material, unused ones dropped.
    for x in o:
        if x.type!='MESH':continue
        used=sorted({p.material_index for p in x.data.polygons})
        names=[x.data.materials[i] for i in used]
        order=[];
        for t in names:
            if t not in order:order.append(t)
        idx=[order.index(x.data.materials[p.material_index]) for p in x.data.polygons]
        x.data.materials.clear()
        for t in order:x.data.materials.append(t)
        x.data.polygons.foreach_set('material_index',idx)
    return arm

def rigid(name,verts,faces,mat,bone,arm):
    me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.scene.collection.objects.link(ob)
    me.uv_layers.new(name='Material tiles');me.materials.append(mat)
    ob.vertex_groups.new(name=bone).add(range(len(verts)),1,'REPLACE')
    ob.parent=arm;a=ob.modifiers.new('Harness','ARMATURE');a.object=arm
    return ob

# What the sapphire leaves behind: a recessed dark diamond with a small jagged ember in it. Hidden until it shatters.
# And the longer spectral edge the blade carries in Phase II.
def socket(arm):
    dark=bpy.data.materials['08 | Visor']
    ring=[(0,4.27),(.15,3.99),(0,3.72),(-.15,3.99)]
    v=[(x,-.612,z) for x,z in ring]+[(x*.55,-.50,3.99+(z-3.99)*.55) for x,z in ring]
    f=[(i,(i+1)%4,4+(i+1)%4,4+i) for i in range(4)]+[(4,5,6,7)]
    rigid('Socket',v,f,dark,'Chest',arm)
    glow=bpy.data.materials['16 | Spectral gaze']
    v=[(0,-.585,4.16),(.05,-.60,4.03),(.085,-.57,3.97),(.03,-.61,3.93),(0,-.58,3.81),(-.045,-.605,3.94),(-.08,-.57,4.0),(-.03,-.61,4.05),(0,-.655,3.99),(0,-.52,3.99)]
    f=[]
    for i in range(8):f+=[(i,(i+1)%8,8),((i+1)%8,i,9)]
    rigid('Ember',v,f,glow,'Chest',arm)
    # Spectral edge: a long thin diamond section over the steel, past the point by .55 m.
    d=(TIP-GUARD).normalized();g=V((1,0,0));g=(g-d*g.dot(d)).normalized();n=d.cross(g)
    v=[];f=[];L=(TIP-GUARD).length
    path=[(.05,.10),(.18,.30),(L*.55,.27),(L*.82,.23),(L*.97,.15),(L+.55,.004)]
    for t,w in path:
        c=GUARD+d*t
        for a,b in((1,0),(0,.32),(-1,0),(0,-.32)):v.append(c+g*w*a+n*w*b)
    for i in range(len(path)-1):
        for k in range(4):a=i*4+k;b=i*4+(k+1)%4;f.append((a,b,b+4,a+4))
    rigid('Edge',[tuple(x) for x in v],f,glow,'Sword',arm)
