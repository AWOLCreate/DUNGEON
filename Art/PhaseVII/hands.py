"""Run on Art/MotionLab/Bind.blend. Preserve the rest matrices, UVs, indices and avatar."""
import bpy, bmesh, math, os
from mathutils import Vector as V
out=os.path.dirname(os.path.abspath(__file__))
rig=bpy.data.objects['DUNGEON_Humanoid']
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
rig.animation_data_clear()
rig.animation_data_create()
for pb in rig.pose.bones:pb.matrix_basis.identity()
bm=bmesh.new()
bm.from_mesh(mesh.data)
layer=bm.verts.layers.deform.active
def ease(x):
    x=max(0,min(1,x))
    return x*x*(3-2*x)
groups=[g.name for g in mesh.vertex_groups]
digits={'Thumb':(.13,.14),'Index':(.34,.29),'Middle':(.36,.33),'Ring':(.35,.32),'Little':(.31,.28)}
for side,s in [('Left',1),('Right',-1)]:
    edits=0
    for v in bm.verts:
        x,y,z=v.co
        if x*s<.57 or z>1.51 or z<1:continue
        w=v[layer]
        influences={groups[i]:a for i,a in w.items()}
        weights={d:sum(influences.get(side+d+str(j),0) for j in (1,2,3)) for d in digits}
        digit=max(weights,key=weights.get)
        a=weights[digit]
        palm=influences.get(side+'Hand',0)
        if not palm and not a:continue
        edits+=1
        # Keep the wrist rim fixed. Build a thenar pad toward the index side.
        center=.734+(.147e1-z)*.31
        pad=math.exp(-((y+.085)/.068)**2-((z-1.36)/.092)**2)
        v.co.x+=s*palm*ease((1.5-z)/.12)*((x*s-center)*.126-.009*pad)
        if a<.05:continue
        joints=[rig.data.bones[side+digit+str(j)] for j in (1,2,3)]
        axis=(joints[2].tail_local-joints[0].head_local).normalized()
        u=(v.co-joints[0].head_local).dot(axis)
        if u<-.02:continue
        # Cross sections follow the digit, not armature scale. Round the tip in 3D.
        centerline=V()
        for bone in joints:
            k=bone.vector.normalized()
            t=max(0,min(bone.length,(v.co-bone.head_local).dot(k)))
            centerline+=(bone.head_local+t*k)*influences.get(bone.name,0)/a
        radial=v.co-centerline
        radial-=axis*radial.dot(axis)*(.98-.65*ease((u-.105)/.055))
        if radial.length>.065:continue
        fullness,width=digits[digit]
        blend=ease((a-.12)/.78)*ease((u+.02)/.065)
        radial*=blend*ease((.065-radial.length)/.025)
        v.co+=V((fullness*radial.x,width*radial.y,width*radial.z))
        if digit!='Thumb':
            tip=ease((u-.065)/.07)
            v.co.y+=.007*tip
            v.co.z+=dict(Middle=-.004,Ring=.003,Index=.002,Little=.012)[digit]*tip
        # Disallow stray neighbouring digit influences beyond the web.
        if u>.03 and a>.72:
            for i in list(w.keys()):
                if any(groups[i].startswith(side+d) for d in digits if d!=digit):del w[i]
            total=sum(w.values())
            for i in list(w.keys()):w[i]/=total
    print(side,edits)
    # Fit rounded ends to the existing terminal loops instead of inflating their
    # original conical profile. Keep the web and wrist topology unchanged.
    for digit,y0,start,radius,lift in (
        ('Index',-.14,1.275,.035,.001),('Middle',-.045,1.29,.037,-.004),
        ('Ring',.05,1.275,.036,.004),('Little',.145,1.245,.032,.012)):
        indices=[groups.index(side+digit+str(j)) for j in (1,2,3)]
        region=[v for v in bm.verts if v.co.x*s>.745 and v.co.z<1.247 and
                sum(v[layer].get(k,0) for k in indices)>.65]
        bottom=min(v.co.z for v in region)
        for v in region:
            x,y,z=v.co
            u=z-bottom
            profile=ease((1.248-z)/.045)
            # The last phalanx turns gently towards the palm.
            dx=.823-(.012*ease((1.19-z)/.08))
            dy=y0-.009*ease((1.21-z)/.093)
            radial=V((x*s-dx,y-dy,0))
            r=radius*(1+.035*ease((z-1.18)/.03))
            if u<r:
                # Round cap, preserving separation between adjacent end loops.
                theta=math.acos(1-max(0,u/r))
                r*=math.sin(theta)
            radial=radial.normalized()*r
            v.co.x+=(s*(dx+radial.x)-x)*profile
            v.co.y+=(dy+radial.y-y)*profile
            if z<1.232:
                b1,b2=[rig.data.bones[side+digit+str(j)].head_local.z for j in [2,3]]
                a=ease((b1+.035-z)/.070)
                b=ease((b2+.027-z)/.054)
                v[layer].clear()
                for k,wt in zip(indices,[1-a,a-b,b]):
                    if wt>0:v[layer][k]=wt
# Relax the terminal loops along their own surface, never across adjacent fingers.
for iteration in range(5):
    changes=[]
    for v in bm.verts:
        if abs(v.co.x)<.645 or not 1.06<v.co.z<1.32:continue
        strength=ease((1.32-v.co.z)/.09)
        near=sum((e.other_vert(v).co for e in v.link_edges),V())/len(v.link_edges)
        changes.append((v,v.co.lerp(near,.42*strength)))
    for v,co in changes:v.co=co
for step in range(5):
    updates=[]
    for v in bm.verts:
        if abs(v.co.x)<.64 or not 1.08<v.co.z<1.42:continue
        weights=dict(v[layer].items())
        for edge in v.link_edges:
            for k,val in edge.other_vert(v)[layer].items():
                weights[k]=weights.get(k,0)+val/len(v.link_edges)
        keep=sorted(weights.items(),key=lambda it:-it[1])[:4]
        updates.append((v,keep))
    for v,keep in updates:
        total=sum(val for k,val in keep)
        v[layer].clear()
        for k,val in keep:v[layer][k]=val/total
bm.normal_update()
assert all(e.is_manifold for e in bm.edges)
assert all(len(v[layer])<=4 and abs(sum(v[layer].values())-1)<.001 for v in bm.verts)
bm.to_mesh(mesh.data);bm.free();mesh.data.update()
bpy.ops.object.select_all(action='DESELECT')
for o in (mesh,rig):o.hide_set(False);o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=out+'/DungeonMotion.fbx',use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
rig.show_in_front=False
rig.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=out+'/KistaHands.blend')
