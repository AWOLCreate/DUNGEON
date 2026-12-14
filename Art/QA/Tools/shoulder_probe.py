"""QA-011 probe and fix. Works on any .blend of the DUNGEON character (rig 'DUNGEON_Humanoid' plus its one mesh).

  blender -b <copy of KistaHands.blend> --python shoulder_probe.py -- <out dir> [fix] [export]

Without 'fix' it only measures and renders. With 'fix' it rebalances the shoulder weights (see fix()) and measures again.
With 'export' it also writes DungeonMotion.fbx to <out dir> using the same call as Art/PhaseVII/hands.py.

Measure: the arm is raised forward 85 degrees (a straight punch). For every skin vertex within reach of the shoulder,
compare its distance from the chest-to-shoulder line before and after posing. A vertex that ends up further out than it
was at rest is a bulge; one pulled inward is a collapse. Reports the worst and the mean of both, per side.
"""
import bpy, sys, os, math
from mathutils import Vector as V, Quaternion as Q, Matrix as M
args=sys.argv[sys.argv.index('--')+1:]
out=args[0];os.makedirs(out,exist_ok=True)
rig=bpy.data.objects['DUNGEON_Humanoid']
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
for o in (rig,mesh):o.hide_set(False);o.hide_render=False
rig.animation_data_clear()
B=rig.data.bones;P=rig.pose.bones
groups={g.index:g.name for g in mesh.vertex_groups}
def rest():
    for pb in P:pb.matrix_basis.identity()
    bpy.context.view_layer.update()
def reach(deg=85,side='both'):
    rest()
    for name,s in (('Left',1),('Right',-1)):
        if side not in ('both',name):continue
        b=B[name+'UpperArm'];pb=P[name+'UpperArm']
        rot=b.matrix_local.to_quaternion()
        # armature space: +X is the character's left, -Y is forward, the arm hangs down -Z at rest.
        # Raise it forward about the left-right axis.
        delta=Q((1,0,0),math.radians(-deg))
        pb.rotation_mode='QUATERNION'
        pb.rotation_quaternion=rot.inverted()@delta@rot
    bpy.context.view_layer.update()
def positions():
    dg=bpy.context.evaluated_depsgraph_get()
    ob=mesh.evaluated_get(dg);me=ob.to_mesh()
    pts=[mesh.matrix_world@v.co for v in me.vertices]
    ob.to_mesh_clear()
    return pts
def measure(tag):
    rest();a=positions()
    reach();b=positions()
    for name in ('Left','Right'):
        joint=rig.matrix_world@B[name+'UpperArm'].head_local
        chest=rig.matrix_world@B[name+'Shoulder'].head_local if name+'Shoulder' in B else rig.matrix_world@B['Chest'].head_local
        near=[i for i,p in enumerate(a) if (p-joint).length<.36 and (p-joint).dot((joint-chest).normalized())<.12]
        # torso-side skin only: the part that should barely move when the arm swings
        worstOut=worstIn=0;sumMove=0
        for i in near:
            move=(b[i]-a[i]).length
            radial=((b[i]-chest).length-(a[i]-chest).length)
            worstOut=max(worstOut,radial);worstIn=min(worstIn,radial);sumMove+=move
        print('QA shoulder %-7s %-5s torso-side verts %4d  mean move %.1f mm  worst outward %.1f mm  worst inward %.1f mm'%(tag,name,len(near),sumMove/max(1,len(near))*500,worstOut*500,worstIn*500))
def weights_report():
    for name in ('Left',):
        joint=B[name+'UpperArm'].head_local
        tally={}
        for v in mesh.data.vertices:
            d=(v.co-joint).length
            if d>.36:continue
            for g in v.groups:
                n=groups[g.group];tally.setdefault(n,[0,0.0]);tally[n][0]+=1;tally[n][1]+=g.weight
        print('QA weights within 18 cm of the left shoulder joint:',', '.join('%s %d verts sum %.0f'%(k,v[0],v[1]) for k,v in sorted(tally.items(),key=lambda it:-it[1][1])[:8]))
        gi=mesh.vertex_groups[name+'UpperArm'].index
        far=0
        for v in mesh.data.vertices:
            for g in v.groups:
                if g.group==gi and g.weight>.15:
                    inward=(joint.x-v.co.x)   # how far toward the spine from the joint
                    far=max(far,inward)
        print('QA upper-arm weight above 0.15 reaches %.1f cm toward the spine from the shoulder joint'%(far*50))
def render(tag):
    sc=bpy.context.scene
    sc.render.engine='BLENDER_WORKBENCH'
    sc.display.shading.light='STUDIO';sc.display.shading.color_type='SINGLE';sc.display.shading.single_color=(.62,.6,.58)
    sc.display.shading.show_cavity=True
    sc.render.resolution_x=720;sc.render.resolution_y=720;sc.render.film_transparent=False
    rig.hide_render=True
    cam=bpy.data.objects.get('QA_Cam')
    if not cam:
        cam=bpy.data.objects.new('QA_Cam',bpy.data.cameras.new('QA_Cam'));sc.collection.objects.link(cam)
    sc.camera=cam;cam.data.lens=70
    joint=rig.matrix_world@B['LeftUpperArm'].head_local
    target=V((0,joint.y,joint.z-.05))
    for view,offset in (('back',V((0,3.4,.5))),('top',V((0,-.6,3.4))),('side',V((3.4,.3,.4))),('front',V((.9,-3.4,.6)))):
        cam.location=target+offset
        cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=os.path.join(out,'shoulder-%s-%s.png'%(tag,view))
        bpy.ops.render.render(write_still=True)
def fix():
    """Blend the shoulder joint over a wider band of skin.

    For skin around each shoulder joint, the split between the arm side (upper arm) and the body side (shoulder, chest,
    upper chest, neck) is recomputed from where the vertex sits along the collar-to-arm axis, with a smooth ramp centred
    on the joint. Weights inside each side keep their proportions. The result is blended with the old weights by distance
    from the joint, so nothing changes more than 15 cm away, and then smoothed once over neighbours.
    """
    me=mesh.data
    import bmesh
    bm=bmesh.new();bm.from_mesh(me);bm.verts.ensure_lookup_table()
    layer=bm.verts.layers.deform.verify()
    idx={g.name:g.index for g in mesh.vertex_groups}
    changed=0
    for name in ('Left','Right'):
        arm={idx[name+'UpperArm']}
        for extra in (name+'LowerArm',):
            if extra in idx:arm.add(idx[extra])
        joint=B[name+'UpperArm'].head_local
        axis=(B[name+'UpperArm'].tail_local-joint).normalized()
        new={}
        for v in bm.verts:
            d=(v.co-joint).length
            if d>REACH:continue
            w=dict(v[layer])
            a=sum(val for k,val in w.items() if k in arm)
            body={k:val for k,val in w.items() if k not in arm}
            b=sum(body.values())
            if a+b<=0 or b<=0 and a<=0:continue
            along=(v.co-joint).dot(axis)
            t=min(1,max(0,(along+BAND*INNER)/BAND))
            want=t*t*(3-2*t)                       # share that should follow the arm
            fade=1-min(1,max(0,(d-REACH*.55)/(REACH*.45)))  # full effect near the joint, none at the edge
            share=a/(a+b)
            target=share+(want-share)*fade
            new[v.index]=(w,a,b,target)
        for i,(w,a,b,target) in new.items():
            v=bm.verts[i]
            res={}
            armKeys=[k for k in w if k in arm] or [idx[name+'UpperArm']]
            bodyKeys=[k for k in w if k not in arm]
            if not bodyKeys:
                # purely arm-weighted skin next to the joint borrows the collar bone
                bodyKeys=[idx[name+'Shoulder'] if name+'Shoulder' in idx else idx['Chest']]
            asum=sum(w.get(k,0) for k in armKeys) or 1;bsum=sum(w.get(k,0) for k in bodyKeys) or 1
            for k in armKeys:res[k]=target*(w.get(k,0)/asum if a>0 else 1/len(armKeys))
            for k in bodyKeys:res[k]=res.get(k,0)+(1-target)*(w.get(k,0)/bsum if b>0 else 1/len(bodyKeys))
            keep=sorted(((k,val) for k,val in res.items() if val>.002),key=lambda it:-it[1])[:4]
            total=sum(val for k,val in keep)
            v[layer].clear()
            for k,val in keep:v[layer][k]=val/total
            changed+=1
        # one neighbour-average pass inside the region to remove steps
        region=[bm.verts[i] for i in new]
        averaged={}
        for v in region:
            acc={}
            ring=[v]+[e.other_vert(v) for e in v.link_edges]
            for r in ring:
                for k,val in r[layer].items():acc[k]=acc.get(k,0)+val*(2 if r is v else 1)
            keep=sorted(acc.items(),key=lambda it:-it[1])[:4]
            total=sum(val for k,val in keep)
            averaged[v.index]={k:val/total for k,val in keep}
        for i,res in averaged.items():
            v=bm.verts[i];v[layer].clear()
            for k,val in res.items():v[layer][k]=val
    assert all(len(v[layer])<=4 and abs(sum(v[layer].values())-1)<.001 for v in bm.verts if len(v[layer]))
    bm.to_mesh(me);bm.free();me.update()
    print('QA shoulder fix: %d vertices reweighted (reach %.0f cm, band %.0f cm, inner %.2f)'%(changed,REACH*50,BAND*50,INNER))
def fix():
    """Supersedes the version above (kept for the record: retargeting by position along the arm is wrong for a
    character bound with the arms down, because torso skin beside the armpit sits 'along' the arm).

    The defect is a hard step in the weights: on the back, skin that follows the arm meets skin that follows the
    chest across one edge loop, which folds into a crease when the arm comes forward. So the weights are relaxed:
    each vertex within REACH of a shoulder joint takes the average of itself and its neighbours, PASSES times,
    faded out toward the edge of the region so the border does not move. Four influences, normalised.
    """
    import bmesh
    me=mesh.data
    bm=bmesh.new();bm.from_mesh(me);bm.verts.ensure_lookup_table()
    layer=bm.verts.layers.deform.verify()
    total=0
    for name in ('Left','Right'):
        joint=B[name+'UpperArm'].head_local
        region=[v for v in bm.verts if (v.co-joint).length<REACH and len(v[layer])]
        fade={v.index:1-min(1,max(0,((v.co-joint).length-REACH*.6)/(REACH*.4))) for v in region}
        for _ in range(PASSES):
            new={}
            for v in region:
                acc={}
                for k,val in v[layer].items():acc[k]=val
                ring=[e.other_vert(v) for e in v.link_edges]
                if not ring:continue
                avg={}
                for r in ring:
                    for k,val in r[layer].items():avg[k]=avg.get(k,0)+val/len(ring)
                f=fade[v.index]*.6
                keys=set(acc)|set(avg)
                res={k:acc.get(k,0)*(1-f)+avg.get(k,0)*f for k in keys}
                keep=sorted(res.items(),key=lambda it:-it[1])[:4]
                s=sum(val for k,val in keep)
                new[v.index]={k:val/s for k,val in keep if val/s>.001}
            for i,res in new.items():
                v=bm.verts[i];v[layer].clear()
                s=sum(res.values())
                for k,val in res.items():v[layer][k]=val/s
        total+=len(region)
    assert all(len(v[layer])<=4 and abs(sum(v[layer].values())-1)<.001 for v in bm.verts if len(v[layer]))
    bm.to_mesh(me);bm.free();me.update()
    print('QA shoulder fix: %d vertices relaxed, %d passes, reach %.0f cm'%(total,PASSES,REACH*50))
opt=dict(a.split('=') for a in args if '=' in a)
PASSES=int(opt.get('passes',10))
REACH=float(opt.get('reach',.34));BAND=float(opt.get('band',.26));INNER=float(opt.get('inner',.5))
print('QA bones near the arm:',[b.name for b in B if any(k in b.name for k in ('Shoulder','Chest','Spine','Neck','UpperArm'))])
weights_report()
measure('before')
if 'render' in args:
    reach();render('before')
if 'fix' in args:
    rest();fix();weights_report();measure('after')
    if 'render' in args:
        reach();render('after')
    rest()
    if 'export' in args:
        bpy.ops.object.select_all(action='DESELECT')
        for o in (mesh,rig):o.hide_set(False);o.select_set(True)
        bpy.context.view_layer.objects.active=rig
        bpy.context.view_layer.update()
        bpy.ops.export_scene.fbx(filepath=os.path.join(out,'DungeonMotion.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
        print('QA exported',os.path.join(out,'DungeonMotion.fbx'))
