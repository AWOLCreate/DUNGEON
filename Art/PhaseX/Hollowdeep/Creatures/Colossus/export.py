# Colossus.fbx: the supplied body with every clip under its final name. The visor, the furnace and each stack get material
# slots of their own (same textures), so the restart can light them one after another.
import bpy,os
import numpy as np
def slots(body,textures):
    me=body.data;names=[g.name for g in body.vertex_groups]
    im=bpy.data.images.load(os.path.join(textures,'ColossusBody_Emission.jpg'));W,H=im.size
    px=np.empty(W*H*4,dtype=np.float32);im.pixels.foreach_get(px);px=px.reshape(H,W,4)[:,:,:3].max(axis=2)
    base=next(i for i,m in enumerate(me.materials) if m.name.startswith('ColossusBody'))
    slot={}
    for n in('ColossusVisor','ColossusFurnace','ColossusStackL','ColossusStackR'):
        m=me.materials[base].copy();m.name=n;me.materials.append(m);slot[n]=len(me.materials)-1
    lead=np.zeros(len(me.vertices),dtype=np.int32)
    for v in me.vertices:lead[v.index]=max(v.groups,key=lambda g:g.weight).group if v.groups else -1
    uv=me.uv_layers.active.data;count={};lost={}
    for p in me.polygons:
        if p.material_index!=base:continue
        lit=0
        pts=[uv[i].uv for i in p.loop_indices];mid=(sum(u.x for u in pts)/len(pts),sum(u.y for u in pts)/len(pts))
        for u in [(q.x,q.y) for q in pts]+[mid]:lit=max(lit,px[int(u[1]%1*H)%H,int(u[0]%1*W)%W])
        bone=names[np.bincount([max(0,lead[i]) for i in p.vertices]).argmax()]
        if lit<.06:continue
        where={'Head':'ColossusVisor','Neck':'ColossusVisor','StackL':'ColossusStackL','StackR':'ColossusStackR'}.get(bone,'ColossusFurnace')
        p.material_index=slot[where];count[where]=count.get(where,0)+1;lost[bone]=lost.get(bone,0)+1
    print('SLOTS',count,'by bone',lost)
def run(arm,body,clips,write,here):
    tex=os.environ.get('COLOSSUS_TEX') or os.path.join(here,'source')
    slag(body);slots(body,tex)
    for n,(poses,_) in clips.items():write(n,poses)
    s=bpy.context.scene;s.render.fps=30;s.render.fps_base=1
    for p in arm.pose.bones:p.matrix_basis.identity()
    arm.animation_data.action=bpy.data.actions['Idle'];s.frame_start=0;s.frame_end=240;s.frame_set(0)
    for o in bpy.context.selected_objects:o.select_set(False)
    arm.select_set(True);body.select_set(True);bpy.context.view_layer.objects.active=arm
    out=os.path.join(here,'Colossus.fbx')
    bpy.ops.export_scene.fbx(filepath=out,use_selection=True,add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,
        bake_anim_step=1,bake_anim_simplify_factor=.05,use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE')
    print('EXPORTED',os.path.getsize(out),len(bpy.data.actions))
def slag(body):
    # The slag is drawn by its own shader and needs only a flat map of itself, seen from above.
    me=body.data;k=next(i for i,m in enumerate(me.materials) if m.name.startswith('ColossusSlag'));uv=me.uv_layers.active.data
    for p in me.polygons:
        if p.material_index==k:
            for l in p.loop_indices:c=me.vertices[me.loops[l].vertex_index].co;uv[l].uv=(c.x*.18+.5,(c.y+c.z)*.18+.5)
