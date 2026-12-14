import bpy as b, math, sys, os, json
from mathutils import Vector as V, Quaternion as Q
from math import sin,cos,pi,radians
b.ops.wm.read_factory_settings(use_empty=True)
name=sys.argv[-1]
folder=os.path.join(os.path.dirname(os.path.abspath(__file__)),name)
os.makedirs(folder,exist_ok=True)
sc=b.context.scene
sc.render.fps=30
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='STUDIO'
sc.display.shading.color_type='MATERIAL'
sc.display.shading.show_cavity=True
sc.display.shading.cavity_type='WORLD'
sc.render.resolution_percentage=100
sc.render.resolution_x=sc.render.resolution_y=360
sc.render.film_transparent=True
palette={}
def mat(label,h):
    m=b.data.materials.new(label)
    m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    palette[label]=m
    return m
skin=mat('Moss','819658')
coal=mat('Ink','251c2b')
rust=mat('RedClay','a14432')
leather=mat('Bark','613c30')
gold=mat('Brass','e89943')
ivory=mat('Chalk','ffe7ad')
eye=mat('Ember','fff05a')
teal=mat('Lichen','41594b')
def select(o):
    b.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    b.context.view_layer.objects.active=o
parts=[]
def geo(tag,verts,faces,m,j=''):
    mesh=b.data.meshes.new(tag)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    ob=b.data.objects.new(tag,mesh)
    sc.collection.objects.link(ob)
    ob.data.materials.append(m)
    if j:ob.vertex_groups.new(name=j).add(list(range(len(verts))),1,'REPLACE')
    parts.append(ob)
    return ob
def tube(path,m=skin,j='',n=12):
    verts=[];faces=[]
    pts=[V(p[:3]) for p in path]
    x=None
    for i,p in enumerate(pts):
        axis=(pts[min(len(pts)-1,i+1)]-pts[max(0,i-1)]).normalized()
        if x is None:x=V((1,0,0)) if abs(axis.x)<.88 else V((0,1,0))
        y=axis.cross(x).normalized()
        x=y.cross(axis)
        a=path[i][3];c=path[i][-1]
        for k in range(n):
            t=k*2*pi/n
            verts.append(p+x*a*cos(t)+y*c*sin(t))
            if i:
                d=i*n+k;e=i*n+(k+1)%n
                faces.append((d-n,e-n,e,d))
    faces.extend([list(reversed(range(n))),list(range(len(verts)-n,len(verts)))])
    return geo(j or 'Form',verts,faces,m,j)
def ball(p,size,m=skin,j='',rot=0,n=14):
    a,d,h=size
    q=Q((0,1,0),radians(rot))
    obj=tube([(0,0,h*sin(t),a*cos(t),d*cos(t)) for t in [-1.52,-1.2,-.85,-.45,0,.45,.85,1.2,1.52]],m,j,n)
    for v in obj.data.vertices:v.co=V(p)+q@v.co
    return obj
def join():
    select(parts[0])
    for ob in parts:ob.select_set(True)
    b.ops.object.join()
    o=b.context.object
    parts[:]=[o]
    return o
bones={}
def bone(k,a,t,parent=''):bones[k]=(V(a),V(t),parent)
def fuse(res):
    global body
    body=join()
    body.data.remesh_voxel_size=res
    b.ops.object.voxel_remesh()
    sm=body.modifiers.new('Relax','SMOOTH');sm.factor=.86;sm.iterations=5
    b.ops.object.modifier_apply(modifier=sm.name)
    mod=body.modifiers.new('Budget','DECIMATE')
    mod.ratio=min(1,6400/len(body.data.vertices))
    b.ops.object.modifier_apply(modifier=mod.name)
    body.name=name
    for p in body.data.polygons:p.use_smooth=True
def weigh(candidates,sigma):
    import numpy as np
    groups={k:body.vertex_groups.new(name=k) for k in bones}
    weights=np.zeros((len(body.data.vertices),len(groups)))
    for v in body.data.vertices:
        pos=v.co
        scores=[]
        for k in candidates(*pos):
            a,t,_=bones[k];d=t-a
            off=pos-a-d*max(0,min(1,(pos-a).dot(d)/d.length_squared))
            scores.append((off.length_squared,k))
        best=sorted(scores)[:4]
        w=[(math.exp((best[0][0]-r)/sigma**2),k) for r,k in best]
        total=sum(a for a,k in w)
        for a,k in w:
            if a>1e-5:weights[v.index,groups[k].index]=a/total
    # Smooth only the continuous skin, keeping rigid trim and facial details intact.
    edges=np.array([e.vertices[:] for e in body.data.edges])
    a,t=np.concatenate([edges,edges[:,::-1]]).T
    length=np.array([v.co[:] for v in body.data.vertices])
    importance=1/np.maximum(.002,np.linalg.norm(length[a]-length[t],axis=1))
    importance/=np.bincount(a,weights=importance)[a]
    for _ in range(10):
        result=.34*weights
        np.add.at(result,a,.66*weights[t]*importance[:,None])
        weights=result
    glist=list(groups.values())
    for i,row in enumerate(weights):
        selected=np.argsort(row)[-4:]
        row=row/row[selected].sum()
        for j in selected:
            if row[j]>.0000001:glist[j].add([i],float(row[j]),'REPLACE')
def rig():
    global arm,mesh
    mesh=join()
    data=b.data.armatures.new(name+' Bones')
    arm=b.data.objects.new('Rig',data);sc.collection.objects.link(arm)
    select(arm);b.ops.object.mode_set(mode='EDIT')
    for k,(a,t,parent) in bones.items():
        bone=data.edit_bones.new(k);bone.head=a;bone.tail=t
        if parent:bone.parent=data.edit_bones[parent]
    b.ops.object.mode_set(mode='OBJECT')
    mesh.parent=arm
    mod=mesh.modifiers.new('Skin','ARMATURE');mod.object=arm
    select(mesh);b.ops.object.mode_set(mode='EDIT')
    b.ops.mesh.select_all(action='SELECT')
    b.ops.uv.smart_project(island_margin=.002)
    b.ops.object.mode_set(mode='OBJECT')
    select(arm)
    arm.animation_data_create()
    print('Skin:',len(mesh.data.vertices),'unweighted',sum(not v.groups for v in mesh.data.vertices), 'max influences',max(len(v.groups) for v in mesh.data.vertices))
def clip(label,frames,keys):
    act=b.data.actions.new(label);act.use_fake_user=True
    arm.animation_data.action=act
    for fraction,pose in keys:
        frame=1+round(frames*fraction)
        for p in arm.pose.bones:
            axes=p.bone.matrix_local.to_quaternion()
            x,y,z=pose.get(p.name,(0,0,0))
            q=axes.inverted()@Q((0,0,1),radians(z))@Q((0,1,0),radians(y))@Q((1,0,0),radians(x))@axes
            if fraction and p.rotation_quaternion.dot(q)<0:q.negate()
            p.rotation_quaternion=q
            p.keyframe_insert('rotation_quaternion',frame=frame)
            if not p.parent:
                p.location=axes.inverted()@V(pose.get('move',(0,0,0)))
                p.keyframe_insert('location',frame=frame)
def finish():
    import numpy as np
    root=next(p for p in arm.pose.bones if not p.parent)
    up=root.bone.matrix_local.to_quaternion().inverted()@V((0,0,1))
    coords=np.empty(len(mesh.data.vertices)*3,dtype=np.float32)
    for act in b.data.actions:
        arm.animation_data.action=act
        keys=[]
        for f in range(1,1+round(act.frame_range.y)):
            sc.frame_set(f)
            surface=mesh.evaluated_get(b.context.evaluated_depsgraph_get()).data
            surface.vertices.foreach_get('co',coords)
            z=float(coords[2::3].min())
            if act.name in ('Lunge','Death','Run'):z=min(z,0)
            keys.append(root.location.copy()-up*z)
        for f,pos in enumerate(keys):
            root.location=pos
            root.keyframe_insert('location',frame=f+1)
    sc.frame_start=1;sc.frame_end=61
    arm.animation_data.action=b.data.actions['Idle']
    sc.frame_set(1)
    select(arm);mesh.select_set(True)
    b.ops.wm.save_as_mainfile(filepath=os.path.join(folder,name+'.blend'))
    b.ops.export_scene.fbx(filepath=os.path.join(folder,name+'.fbx'),use_selection=True,add_leaf_bones=False,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=.45,use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y')
    print('Actions:',list(b.data.actions.keys()))
def scavenger():
    bone('Hip',(0,.02,.49),(0,.04,.66))
    bone('Chest',(0,.04,.66),(0,-.03,.94),'Hip')
    bone('Neck',(0,-.03,.94),(0,-.14,1.05),'Chest')
    bone('Head',(0,-.14,1.05),(0,-.16,1.33),'Neck')
    tube([(0,.03,.42,.09),(0,.04,.51,.185,.13),(0,.04,.67,.145,.13),(0,.01,.83,.21,.145),(0,0,.93,.22,.145),(0,-.04,1,.12),(0,-.15,1.13,.105)])
    ball((0,-.163,1.154),(.229,.193,.202))
    ball((0,-.255,1.073),(.17,.15,.125))
    ball((0,-.337,1.136),(.068,.096,.062))
    for s,k in [(-1,'R'),(1,'L')]:
        a=(s*.107,.04,.52);t=(s*.15,-.055,.294);f=(s*.158,.04,.092)
        bone('Thigh'+k,a,t,'Hip');bone('Shin'+k,t,f,'Thigh'+k);bone('Foot'+k,f,(s*.16,-.126,.048),'Shin'+k)
        tube([(*a,.092),(s*.136,.005,.424,.102),(*t,.071),(s*.16,.012,.2,.075),(*f,.052),(s*.16,.04,.049,.05)])
        ball((s*.16,-.02,.053),(.079,.134,.061))
        a=(s*.18,0,.89);t=(s*.30,.035,.68);f=(s*.365,-.145,.491)
        bone('Arm'+k,a,t,'Chest');bone('Elbow'+k,t,f,'Arm'+k);bone('Palm'+k,f,(s*.38,-.19,.396),'Elbow'+k)
        tube([(s*.111,0,.91,.069),(*a,.104),(s*.24,.02,.81,.099),(*t,.065),(s*.33,-.036,.609,.086),(*f,.052)])
        ball((s*.37,-.178,.456),(.069,.083,.088))
        for i in range(3):
            p=(s*.38,-.224+.046*i,.424)
            bone('Digit'+k+str(i),p,(s*.36,p[1]-.016,.357),'Palm'+k)
            tube([(*p,.026),(s*.38,p[1]-.013,.373,.024),(s*.35,p[1]-.021,.348,.014)])
        ball((s*.326,-.224,.46),(.032,.038,.055),rot=-s*28)
        tube([(s*.142,-.135,1.155,.065),(s*.231,-.11,1.18,.065,.093),(s*.34,-.085,1.236,.039,.062),(s*.46,-.026,1.36,.004)])
    fuse(.014)
    def zones(x,y,z):
        k='L' if x>0 else 'R'
        if z>1 or (z>.92 and y<-.146):return ['Head','Neck'] if z>1.04 else ['Neck','Chest','Head']
        if abs(x)>.235 and z>.30 or abs(x)>.145 and z>.71:
            return ['Arm'+k,'Elbow'+k,'Palm'+k]+(['Chest'] if z>.74 else ['Digit'+k+str(i) for i in range(3)])
        return ['Hip','Chest','Neck'] if z>.57 else ['Thigh'+k,'Shin'+k,'Foot'+k]+(['Hip'] if z>.35 else [])
    weigh(zones,.058)
    for s in [-1,1]:
        ball((s*.101,-.321,1.187),(.084,.042,.059),coal,'Head',-s*22)
        ball((s*.097,-.352,1.183),(.053,.021,.027),eye,'Head',-s*22)
        ball((s*.09,-.371,1.182),(.008,.007,.021),coal,'Head')
        ball((s*.116,-.30,1.244),(.116,.052,.035),skin,'Head',-s*23)
        ball((s*.04,-.413,1.131),(.016,.009,.01),coal,'Head')
        tube([(s*.211,-.167,1.17,.025),(s*.268,-.16,1.206,.016,.046),(s*.411,-.068,1.313,.002)],rust,'Head')
        tube([(s*.101,-.364,1.022,.025),(s*.107,-.383,1.067,.016),(s*.12,-.387,1.098,.001)],ivory,'Head')
    ball((0,-.391,1.056),(.112,.014,.014),coal,'Head')
    tube([(0,.036,.417,.209,.16),(0,.04,.516,.198,.147),(0,.04,.602,.165,.145)],leather,'Hip',18)
    tube([(0,.04,.547,.196,.163),(0,.04,.611,.175,.151)],rust,'Hip',18)
    ball((0,-.118,.576),(.046,.018,.044),gold,'Hip')
    tube([(0,-.018,.877,.239,.199),(0,-.046,.98,.219,.189),(0,-.06,1.013,.132)],rust,'Chest',20)
    tube([(-.365,-.077,.378,.025),(-.37,-.34,.56,.032),(-.39,-.52,.695,.067),(-.395,-.643,.78,.082),(-.395,-.678,.805,.054)],leather,'PalmR',9)
    for d in [.478,.589]:tube([(-.39,-d,.695+(d-.52)*.72,.075),(-.39,-d-.032,.719+(d-.52)*.72,.082)],gold,'PalmR',9)
    bone('Tip',(-.395,-.604,.761),(-.395,-.66,.8),'PalmR')
    rig()
if name=='Scavenger':scavenger()
def action(label,frames,*poses):
    clip(label,frames,[(i/(len(poses)-1),p) if isinstance(p,dict) else p for i,p in enumerate(poses)])
def biped():
    big=name=='Brute'
    def p(spine=0,yaw=0,right=0,bend=0,spread=0,left=0,drop=0,shift=0,lean=0):
        return {'move':(0,-shift,-drop),'Hip':(spine*.25,lean,yaw*.38),'Chest':(spine*.75,0,yaw*.62),'Head':(-spine*.52,-lean,-yaw*.62),
        'ArmR':(right,-spread,0),'ElbowR':(bend,0,0),'ArmL':(left,10 if big else 3,0),'ElbowL':(-15 if big else -9,0,0),
        'ThighL':(-drop*260-shift*130,0,-yaw*.38),'ShinL':(drop*516,0,0),'FootL':(-drop*250+shift*130,0,0),
        'ThighR':(-drop*215-shift*130,0,-yaw*.38),'ShinR':(drop*460,0,0),'FootR':(-drop*245+shift*130,0,0)}
    idle=p();ready=p(-6,-8,-12,-6,7,-18,.018)
    action('Idle',60,idle,p(3,3,4,-5,3,5,.008),idle)
    action('Alert',37,ready,p(4,8,-22,-4,8,-15),ready)
    action('Guard',46,ready,p(-3,-4,-15,-5,9,-21,.024),ready)
    for label,stride,frames in [('Walk',23,38 if big else 26),('Run',39,27 if big else 17)]:
        keys=[]
        for i,(a,knee,other) in enumerate([(1,8,8),(.56,6,34),(0,7,52),(-.64,6,36),(-1,8,8),(-.56,34,6),(0,52,7),(.64,36,6),(1,8,8)]):
            pose=p(-12 if label=='Run' else -5,a*(13 if big else 9),-a*stride*.65,-8,7,a*stride*.78,.018*(i%2),0,a*(6 if big else 2))
            for side,v,u in [('L',a,knee),('R',-a,other)]:
                pose['Thigh'+side]=(-stride*v-u*.5,0,0)
                pose['Shin'+side]=(u,0,0)
                pose['Foot'+side]=(stride*v-u*.28,0,0)
            keys.append(pose)
        action(label,frames,*keys)
    for d,label in [(1,'Left'),(-1,'Right')]:
        action('Turn'+label,19,idle,p(-4,29*d,-8,-3,3,9,.024,0,5*d),idle)
    action('Start',10,idle,p(-14,6,14,-17,10,-28,.045,.035),ready)
    action('Stop',12,ready,p(9,-5,-19,-8,8,19,.032,-.03),idle)
    hurt=p(17,-16,15,-19,22,19,.034,-.042,7)
    recoil=p(26,29,-34,-23,42,-38,.055,-.057,-9)
    dazed=p(-25,-8,28,-8,12,24,.072)
    action('Flinch',11,ready,(.26,hurt),ready)
    action('HeavyHit',20,ready,(.33,recoil),dazed,ready)
    action('Parried',13,ready,(.4,recoil),dazed)
    action('Stunned',22,dazed,p(-31,7,31,-6,12,30,.082),dazed)
    action('Recover',15,dazed,p(6,3,7,-10,6,5,.01),ready)
    down={'Hip':(-88,0,0),'move':(0,.26,-.715 if big else -.36),'ArmR':(0,-35,0),'ArmL':(0,47,0),'ThighL':(4,0,0),'ThighR':(5,0,0),'PalmR':(0,0,0 if big else -69),'Neck':(20,0,0),'Head':(0,0,24)}
    action('Death',39 if big else 29,ready,(.26,hurt),(.62,{'Hip':(-49,0,0),'move':(0,.15,-.345 if big else -.18),'ShinL':(28,0,0),'ArmR':(-25,-36,0)}),(.88,down),down)
    action('Dead',2,down,down)
    if not big:
        a=p(6,-68,-42,-27,40,-26,.045,-.025,-8)
        hit=p(-14,12,-57,12,0,24,.042,.069,4)
        hit['PalmR']=(77,0,0)
        end=p(-16,64,-43,16,-10,34,.052,.04,10)
        action('Swing',32,ready,(.39,a),(.51,hit),(.65,end),(.82,p(-11,37,-7,2,6,16,.036)),ready)
        action('Reverse',30,ready,(.34,end),(.48,hit),(.64,a),ready)
        action('Overhead',46,ready,(.32,p(12,-12,-108,-33,8,-41,.035,-.045)),(.48,p(6,-8,-116,-27,6,-25)),(.585,p(-20,15,-50,12,0,21,.065,.081)),(.69,p(-32,17,8,8,6,31,.091,.056)),ready)
if name=='Scavenger':
    biped()
    finish()
