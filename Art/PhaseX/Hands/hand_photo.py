"""Close-up photos of one hand style on the game body, the hand cut free of the arm so nothing hides it:
back, palm, thumb side, little-finger side and knuckles-on, left hand on the top row and right hand below.
Skin that goes into the palm or another finger (hand_wall.py's measure) is painted red.
  blender -b -P Art/PhaseX/Hands/hand_photo.py -- <out.png> <Style or A>B@t>
Views: back, palm, thumb side, little-finger side, knuckles-on (front), three-quarter.
"""
import bpy,os,sys,numpy as np
args=sys.argv[sys.argv.index('--')+1:]
out,style=args[0],(args[1] if len(args)>1 else 'Fist')
here=os.path.dirname(os.path.abspath(__file__))
rows=[]
for side in ('Left','Right'):
    os.environ['HAND_SIDE']=side
    sys.argv=[sys.argv[0],'--','none']
    exec(open(os.path.join(here,'hand_wall.py')).read().split("args=sys.argv")[0].replace("os.path.dirname(os.path.abspath(__file__))",repr(here)))
    # "Open>Fist@0.5" is the hand half-way from one shape to the other, as the game blends them.
    if '>' in style:
        a,rest_=style.split('>');b,t=rest_.split('@');Da,Db=pose.table(B,a),pose.table(B,b);t=float(t)
        D={k:Da.get(k,Q()).slerp(Db.get(k,Q()),t) for k in set(Da)|set(Db)}
    else:D=pose.table(B,style)
    apply(D)
    # Which vertices are inside something.
    dg=bpy.context.evaluated_depsgraph_get();me=mesh.evaluated_get(dg).to_mesh();co=[V(v.co) for v in me.vertices]
    bad=set()
    for d in DIG:
        for name,pol in targets[d].items():
            if not pol:continue
            tree=BVHTree.FromPolygons(co,pol)
            for i in mine[d]:
                p,nn,_,dd=tree.find_nearest(co[i],.03)
                if p is not None and dd>.001 and (co[i]-p).dot(nn)<-.9*dd:bad.add(i)
    mesh.evaluated_get(dg).to_mesh_clear()
    hand=mesh.vertex_groups.new(name='Only')
    keep=[v.index for v in mesh.data.vertices if sum(e.weight for e in v.groups if g[e.group].startswith(side) and (g[e.group]==side+'Hand' or g[e.group][-1].isdigit()))>.3]
    hand.add(keep,1,'REPLACE')
    mk=mesh.modifiers.new('M','MASK');mk.vertex_group='Only'
    col=mesh.data.color_attributes.new('C','FLOAT_COLOR','POINT');mesh.data.color_attributes.active_color=col
    for v in mesh.data.vertices:col.data[v.index].color=(.85,.12,.1,1) if v.index in bad else (.66,.7,.74,1)
    sc=bpy.context.scene
    sc.render.engine='BLENDER_WORKBENCH';sc.display.shading.light='STUDIO';sc.display.shading.color_type='VERTEX';mesh.data.color_attributes.active_color_name='C' if 'C' in mesh.data.color_attributes else None;sc.display.shading.show_cavity=True
    sc.render.resolution_x=300;sc.render.resolution_y=300;sc.render.film_transparent=False
    cam=bpy.data.cameras.new('C');cam.type='ORTHO';cam.ortho_scale=.42
    co_=bpy.data.objects.new('C',cam);sc.collection.objects.link(co_);sc.camera=co_
    hm=rig.matrix_world@rig.pose.bones[side+'Hand'].matrix
    K=(rig.matrix_world@rig.pose.bones[side+'Index1'].head-rig.matrix_world@rig.pose.bones[side+'Little1'].head).normalized()
    F=(rig.matrix_world@rig.pose.bones[side+'Middle1'].head-hm.translation).normalized()
    # The palm faces the body's middle in the bind; turned with the hand.
    P0=V((-1 if side=='Left' else 1,0,0));P=(hm.to_3x3()@(rig.data.bones[side+'Hand'].matrix_local.to_3x3().inverted()@P0));P=(P-P.dot(F)*F).normalized()
    c=(hm.translation+rig.matrix_world@rig.pose.bones[side+'Middle2'].head)/2
    shots=[]
    for name,d,up in (('back',-P,F),('palm',P,F),('thumb',K,F),('little',-K,F),('knuckles',F,P),('three-quarter',(-P+K*.8+F*.5).normalized(),F)):
        co_.location=c+d*3.0;cam.clip_start=2.7;cam.clip_end=3.3
        # Fingers point up in every photo: the camera looks along -d with F (or P for the knuckles) up.
        Z=d.normalized();Y=(up-up.dot(Z)*Z).normalized();X=Y.cross(Z)
        from mathutils import Matrix
        co_.matrix_world=Matrix.Translation(c+d*3.0)@Matrix((X,Y,Z)).transposed().to_4x4()
        p=os.path.join(os.path.dirname(out),'_%s_%s.png'%(side,name));sc.render.filepath=p;bpy.ops.render.render(write_still=True);shots.append(p)
    imgs=[]
    for p in shots:
        im=bpy.data.images.load(p);imgs.append(np.array(im.pixels[:]).reshape(im.size[1],im.size[0],4));os.remove(p)
    rows.append(np.concatenate(imgs,1))
    print('PHOTO',side,style,'inside',len(bad))
sheet=np.concatenate(rows[::-1],0)
img=bpy.data.images.new('S',sheet.shape[1],sheet.shape[0]);img.pixels[:]=sheet.ravel();img.filepath_raw=out;img.file_format='PNG';img.save()
