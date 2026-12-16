"""Phase X milestone 23: the character's appearance pieces, modelled on the DUNGEON body itself.

Every piece is built in the body's own coordinates (Assets/CharacterValidation/DungeonMotion.fbx: Z up, -Y forward,
head an ellipsoid about (0,-.035,2.94) with radii .431, .42, .436; shoulders at z 2.27; back of the torso at y .24),
so in the game it rides its bone exactly as the skin weighted to that bone does. Rounded, smooth and simple, like the
body: no segmented or boxy pieces. Exported the way the body is (-Z forward, Y up).
Materials named Hair, Cloth, Trim, Leather, Metal, Ink are recoloured in the game (hair colour, dyes).
Run:  blender -b -P Art/PhaseX/Appearance/cosmetics.py
"""
import bpy,bmesh,math,os
from mathutils import Vector as V
from math import sin,cos,pi
here=os.path.dirname(os.path.abspath(__file__))
out=os.path.abspath(os.path.join(here,'../../../Assets/Models/Appearance'))
os.makedirs(out,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
C=V((0,-.035,2.94));RX,RY,RZ=.431,.42,.436
mats={}
def mat(name,hexc):
    m=bpy.data.materials.new(name);m.diffuse_color=tuple((int(hexc[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,);mats[name]=m;return m
for n,h in [('Hair','5a3b28'),('Cloth','5d6f8a'),('Trim','c9a45a'),('Leather','6b4630'),('Metal','9aa3ad'),('Ink','262230')]:mat(n,h)
made=[]
def obj(name,bm,m,thick=0,smooth=True,bone='Head'):
    me=bpy.data.meshes.new(name);bm.to_mesh(me);bm.free()
    o=bpy.data.objects.new(name,me);sc.collection.objects.link(o);me.materials.append(mats[m])
    o['bone']=bone
    if thick:
        mod=o.modifiers.new('Thick','SOLIDIFY');mod.thickness=thick;mod.offset=1;mod.use_even_offset=True
    if smooth:
        mod=o.modifiers.new('Soft','SUBSURF');mod.levels=1;mod.render_levels=1
        for p in me.polygons:p.use_smooth=True
    made.append(o);return o
def shell(name,m,scale,keep,thick=.03,nu=40,nv=24,bone='Head',centre=None,radii=None):
    # A section of an ellipsoid a little larger than the head, keeping the faces where keep(direction) holds.
    c=centre or C;rx,ry,rz=radii or (RX,RY,RZ)
    bm=bmesh.new();grid={}
    for j in range(nv+1):
        t=-pi/2+pi*j/nv
        for i in range(nu):
            a=2*pi*i/nu
            d=V((cos(t)*cos(a),cos(t)*sin(a),sin(t)))
            grid[i,j]=(d,c+V((d.x*rx*scale,d.y*ry*scale,d.z*rz*scale)))
    verts={}
    def vert(i,j):
        k=(i%nu,j)
        if k not in verts:verts[k]=bm.verts.new(grid[k][1])
        return verts[k]
    for j in range(nv):
        for i in range(nu):
            mid=(grid[i,j][0]+grid[(i+1)%nu,j][0]+grid[(i+1)%nu,j+1][0]+grid[i,j+1][0]).normalized()
            if keep(mid):
                try:bm.faces.new((vert(i,j),vert(i+1,j),vert(i+1,j+1),vert(i,j+1)))
                except ValueError:pass
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    return obj(name,bm,m,thick,bone=bone)
def blob(name,m,centre,radii,bone='Head',n=16):
    bm=bmesh.new();bmesh.ops.create_uvsphere(bm,u_segments=n,v_segments=n//2+2,radius=1)
    for v in bm.verts:v.co=V((centre[0]+v.co.x*radii[0],centre[1]+v.co.y*radii[1],centre[2]+v.co.z*radii[2]))
    return obj(name,bm,m,bone=bone)
def tube(name,m,path,bone='Head',n=10):
    # Rings along a path of (x,y,z,r).
    bm=bmesh.new();rings=[]
    for k,p in enumerate(path):
        a=V(path[min(k+1,len(path)-1)][:3])-V(path[max(k-1,0)][:3]);a.normalize()
        x=V((1,0,0)) if abs(a.x)<.9 else V((0,1,0));y=a.cross(x).normalized();x=y.cross(a)
        rings.append([bm.verts.new(V(p[:3])+(x*cos(2*pi*i/n)+y*sin(2*pi*i/n))*p[3]) for i in range(n)])
    for r0,r1 in zip(rings,rings[1:]):
        for i in range(n):bm.faces.new((r0[i],r0[(i+1)%n],r1[(i+1)%n],r1[i]))
    bm.faces.new(list(reversed(rings[0])));bm.faces.new(rings[-1])
    return obj(name,bm,m,bone=bone)
def sheet(name,m,rows,thick=.03,bone='Chest'):
    # A cloth panel through rows of points (each row left to right).
    bm=bmesh.new();vs=[[bm.verts.new(V(p)) for p in row] for row in rows]
    for r0,r1 in zip(vs,vs[1:]):
        for i in range(len(r0)-1):bm.faces.new((r0[i],r0[i+1],r1[i+1],r1[i]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    return obj(name,bm,m,thick,bone=bone)
def join(name,parts):
    for o in parts:
        bpy.context.view_layer.objects.active=o
        for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bone=parts[0]['bone']
    bpy.ops.object.join();o=bpy.context.object;o.name=name;o.data.name=name;o['bone']=bone
    def alive(p):
        try:return p.name in bpy.data.objects
        except ReferenceError:return False
    made[:]=[p for p in made if alive(p)]
    if o not in made:made.append(o)
    return o
front=lambda d:-d.y  # +1 straight ahead
# ---- Hair: a cap over the crown and back, the hairline above the brow and behind the ears.
def cap(d,low=-.05,brow=.25):return d.z>low and not (front(d)>.55 and d.z<brow) and not (abs(d.x)>.8 and d.z<.15)
shell('Hair_Crop','Hair',1.05,lambda d:cap(d,.0,.35),.035)
join('Hair_Topknot',[shell('Hair_Topknot','Hair',1.05,lambda d:cap(d,.0,.35),.035),blob('Knot','Hair',(0,.12,3.42),(.13,.13,.12)),blob('Tie','Trim',(0,.1,3.35),(.08,.08,.04))])
join('Hair_Long',[shell('Hair_Long','Hair',1.06,lambda d:cap(d,-.55,.35) and (d.z>-.05 or front(d)<-.2),.04),
    sheet('Fall','Hair',[[(x,.36-abs(x)*.25,2.75-k*.12-abs(x)*.05*k) for x in (-.33,-.16,0,.16,.33)] for k in range(4)],.05,'Head')])
join('Hair_Spikes',[shell('Hair_Spikes','Hair',1.05,lambda d:cap(d,.05,.4),.035)]+
    [tube('Spike%d'%i,'Hair',[(C.x+.42*sin(a)*cos(e),C.y+.42*cos(a)*cos(e),C.z+.43*sin(e),.09),(C.x+.62*sin(a)*cos(e),C.y+.62*cos(a)*cos(e),C.z+.62*sin(e),.01)],'Head',8)
     for i,(a,e) in enumerate([(0,1.2),(.9,.9),(-.9,.9),(2.2,.7),(-2.2,.7),(pi,.8),(pi,.3),(1.6,.35),(-1.6,.35)])])
join('Hair_Braid',[shell('Hair_Braid','Hair',1.05,lambda d:cap(d,-.1,.35),.035)]+
    [blob('Plait%d'%k,'Hair',(0,.42+k*.02,2.86-k*.11),(.075,.07,.07)) for k in range(6)]+[blob('BraidTie','Trim',(0,.49,2.2),(.05,.05,.035))])
# ---- Face: eyes, brows, a beard. Laid on the face, which is the front of the head ellipsoid.
def onface(x,z,out=0):
    # the head surface point in front at (x,z), pushed out a little
    u=(x/RX)**2+((z-C.z)/RZ)**2
    y=C.y-RY*max(0,1-u)**.5
    return (x,y-out,z)
eyes=[blob('Eye%d'%s,'Ink',onface(s*.15,2.95,.0),(.045,.03,.07)) for s in (-1,1)]
join('Face_Eyes',eyes)
join('Face_Brows',[blob('EyeB%d'%s,'Ink',onface(s*.15,2.95),(.045,.03,.07)) for s in (-1,1)]+
    [tube('Brow%d'%s,'Hair',[onface(s*.08,3.06,.015)+(.024,),onface(s*.2,3.08,.015)+(.02,),onface(s*.27,3.05,.01)+(.012,)],'Head',8) for s in (-1,1)])
join('Face_Beard',[blob('EyeC%d'%s,'Ink',onface(s*.15,2.95),(.045,.03,.07)) for s in (-1,1)]+
    [shell('Beard','Hair',1.05,lambda d:front(d)>.3 and d.z<-.3 and d.z>-.9,.04)])
# ---- Hoods: cloth over the head with the face left open, falling onto the shoulders.
def hood(d):return not (front(d)>.45 and abs(d.x)<.62 and d.z<.62 and d.z>-.55) and d.z>-.75
join('Hood_Cowl',[shell('Hood_Cowl','Cloth',1.13,hood,.04),
    sheet('Drape','Cloth',[[(x*(1+k*.18),.16+k*.06-abs(x)*.2,2.55-k*.1) for x in (-.46,-.3,-.15,0,.15,.3,.46)] for k in range(3)],.04,'Head')])
join('Hood_Peaked',[shell('Hood_Peaked','Cloth',1.13,hood,.04),
    tube('Peak','Cloth',[(0,.18,3.25,.2),(0,.36,3.3,.12),(0,.55,3.22,.05),(0,.66,3.1,.01)],'Head',10),
    sheet('DrapeP','Cloth',[[(x*(1+k*.18),.16+k*.06-abs(x)*.2,2.55-k*.1) for x in (-.46,-.3,-.15,0,.15,.3,.46)] for k in range(3)],.04,'Head')])
# ---- Helmets.
join('Helm_Kettle',[shell('Helm_Kettle','Metal',1.12,lambda d:d.z>.12,.045),
    shell('BrimRing','Metal',1.4,lambda d:abs(d.z)<.07,.02,64,40,'Head',V((C.x,C.y,C.z+.04)),(RX,RY,.3))])
join('Helm_Nasal',[shell('Helm_Nasal','Metal',1.12,lambda d:d.z>.0,.045),
    shell('Band','Trim',1.15,lambda d:abs(d.z-.08)<.07,.02),
    tube('Nasal','Metal',[onface(0,3.02,.06)+(.03,),onface(0,2.88,.07)+(.026,)],'Head',6)]+
    [shell('Cheek%d'%s,'Metal',1.12,(lambda s:lambda d:d.z<.05 and d.z>-.5 and d.x*s>.55 and front(d)>-.2)(s),.04) for s in (-1,1)])
join('Helm_Crested',[shell('Helm_Crested','Metal',1.12,lambda d:d.z>.05,.045),
    sheet('Crest','Cloth',[[(0,y,C.z+((.47**2-(y-C.y)**2)**.5 if abs(y-C.y)<.47 else 0)+h) for y in [C.y-.3+.12*i for i in range(6)]] for h in (.02,.2)],.05,'Head')])
# ---- Cloaks: hung from the shoulders down the back.
def cape(length,flare,name,collar=False):
    # Cloth, not a board: it wraps forward over the shoulders, falls in soft pleats that deepen toward the hem, and the
    # hem lifts a little at the sides; a trim cord runs along the hem.
    rows=[];N=16;cols=[-1+2*i/24 for i in range(25)];folds=3.5+length*1.5
    for k in range(N+1):
        t=k/N;z=2.31-t*length;w=.47+flare*t
        row=[]
        for x in cols:
            y=.26+.06*t+.08*t*t+.06*(1-abs(x))*t
            y-=.2*abs(x)**2.2*(1-t)**3                        # over the shoulders
            y+=.045*max(0,1-t/.45)*(1-abs(x)**2)              # clear of a breastplate's back
            y+=(.004+.03*t**1.2)*math.cos(x*pi*folds)*(1-.35*abs(x))  # pleats
            row.append((x*w*(1-.04*math.cos(x*pi*folds)*t),y,z+.07*abs(x)**2*t))
        rows.append(row)
    parts=[sheet(name,'Cloth',rows,.028)]
    hem=rows[-1];parts.append(tube(name+'Hem','Trim',[(p[0],p[1]+.012,p[2]+.008,.016) for p in hem],'Chest',6))
    parts+=[blob(name+'Clasp%d'%s,'Trim',(s*.3,-.17,2.3),(.05,.035,.05),'Chest') for s in (-1,1)]
    if collar:parts.append(sheet(name+'Collar','Trim',[[(x*.5,.0+.2*abs(x)**2,2.32) for x in (-1,-.5,0,.5,1)],[(x*.55,.1+.2*abs(x)**2,2.5) for x in (-1,-.5,0,.5,1)]],.03))
    return join(name,parts)
cape(.75,.15,'Cloak_Short')
cape(1.45,.45,'Cloak_Long')
cape(1.1,.3,'Cloak_Mantle',True)
# ---- Accessories.
join('Acc_Pouch',[blob('Pouch','Leather',(.33,-.12,1.42),(.11,.07,.12),'Hips'),blob('Flap','Leather',(.33,-.18,1.5),(.11,.03,.06),'Hips'),
    tube('Belt','Leather',[(-.47*cos(a),-.29*sin(a)+.02,1.5,.03) for a in [i*pi/8 for i in range(17)]],'Hips',6)])
join('Acc_Scarf',[tube('Scarf','Cloth',[(.26*cos(a),-.04+.25*sin(a),2.38,.07) for a in [i*pi/8 for i in range(17)]],'Chest',8),
    tube('Tail','Cloth',[(.12,-.27,2.36,.06),(.16,-.31,2.2,.05),(.18,-.3,2.0,.04)],'Chest',8)])
join('Acc_Pauldron',[shell('Pauldron','Metal',1.0,lambda d:d.z>-.1,.035,24,14,'LeftUpperArm',V((.5,0,2.25)),(.2,.2,.16)),
    shell('Rim','Trim',1.08,lambda d:abs(d.z+.05)<.12,.02,24,14,'LeftUpperArm',V((.5,0,2.25)),(.2,.2,.16))])
# Export: one object per piece; its bone is in the name list written beside it.
for o in made:
    bpy.context.view_layer.objects.active=o
    for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
bpy.ops.object.select_all(action='DESELECT')
for o in made:o.select_set(True)
bpy.ops.export_scene.fbx(filepath=out+'/Appearance.fbx',use_selection=True,object_types={'MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
with open(out+'/Appearance.bones.txt','w') as f:
    for o in sorted(made,key=lambda o:o.name):f.write(o.name+' '+o['bone']+'\n')
print('APPEARANCE',len(made),'pieces:',' '.join(sorted(o.name for o in made)))
# Review: the body with a few pieces, front and three-quarter.
bpy.ops.import_scene.fbx(filepath=os.path.abspath(os.path.join(here,'../../../Assets/CharacterValidation/DungeonMotion.fbx')))
body=[o for o in bpy.data.objects if o.type=='MESH' and o not in made][0]
clay=mat('Clay','a6b3ba');body.data.materials.clear();body.data.materials.append(clay)
sc.render.engine='BLENDER_WORKBENCH';sc.display.shading.light='STUDIO';sc.display.shading.color_type='MATERIAL'
sc.render.resolution_x=1600;sc.render.resolution_y=900;sc.render.film_transparent=False
cam=bpy.data.cameras.new('R');cam.type='ORTHO';cam.ortho_scale=3.6
camo=bpy.data.objects.new('R',cam);sc.collection.objects.link(camo);sc.camera=camo
looks=[('Hair_Crop','Face_Eyes'),('Hair_Topknot','Face_Brows','Acc_Scarf'),('Hair_Long','Face_Beard','Cloak_Long'),('Hood_Cowl','Face_Eyes','Cloak_Mantle'),
       ('Hood_Peaked','Cloak_Short','Acc_Pouch'),('Helm_Kettle','Face_Brows','Acc_Pauldron'),('Helm_Nasal','Face_Beard','Cloak_Mantle'),('Helm_Crested','Face_Eyes','Cloak_Long'),
       ('Hair_Spikes','Face_Brows','Acc_Pouch'),('Hair_Braid','Face_Eyes','Acc_Scarf')]
for k,look in enumerate(looks):
    for o in made:o.hide_render=o.name not in look
    for view,(loc,rot) in enumerate([((2.4,-5.2,2.75),(1.5708,0,.43)),((0,8,2.75),(1.5708,0,3.1416))]):
        camo.location=loc;camo.rotation_euler=rot
        sc.render.filepath=os.path.join(here,'Review','Look%02d_%s.png'%(k,'front' if view==0 else 'back'))
        bpy.ops.render.render(write_still=True)
