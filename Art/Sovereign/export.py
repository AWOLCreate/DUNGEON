import bpy,os,json,math
from mathutils import Vector as V
import rig
from moves import CLIPS

def pbr(m):
    n=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');i=n.inputs
    img=lambda s:next((l.from_node.image.name for l in m.node_tree.links if l.to_socket.name==s and l.from_node.type=='TEX_IMAGE' and l.to_node.type==('BSDF_PRINCIPLED' if s=='Base Color' else 'NORMAL_MAP')),'')
    nm=next((x for x in m.node_tree.nodes if x.type=='NORMAL_MAP'),None)
    return dict(name=m.name,color=[round(c,4) for c in i['Base Color'].default_value[:3]],metallic=i['Metallic'].default_value,smoothness=1-i['Roughness'].default_value,
        emission=[round(c*i['Emission Strength'].default_value,4) for c in i['Emission Color'].default_value[:3]],texture=img('Base Color'),normal=img('Color'),bump=nm.inputs['Strength'].default_value if nm else 0)

def save(arm,names,path,anim):
    for x in bpy.context.selected_objects:x.select_set(False)
    arm.select_set(True)
    for n in names:bpy.data.objects[n].select_set(True)
    bpy.context.view_layer.objects.active=arm
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,add_leaf_bones=False,bake_anim=anim,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_step=1,bake_anim_simplify_factor=.12,use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE')

# One light mesh for everything spectral: his afterimages, and the guard who still answers him.
def light(arm,name,parts,ratio,drop=()):
    got=[]
    for x in bpy.context.selected_objects:x.select_set(False)
    for n in parts:
        c=bpy.data.objects[n].copy();c.data=c.data.copy();bpy.context.scene.collection.objects.link(c);got.append(c)
        gone={g.index for g in c.vertex_groups if g.name in drop}
        if gone:
            import bmesh
            bm=bmesh.new();bm.from_mesh(c.data);lay=bm.verts.layers.deform.active
            bmesh.ops.delete(bm,geom=[v for v in bm.verts if any(k in gone and w>.5 for k,w in v[lay].items())],context='VERTS');bm.to_mesh(c.data);bm.free()
        for m in list(c.modifiers):
            if m.type!='ARMATURE':c.modifiers.remove(m)
        d=c.modifiers.new('Budget','DECIMATE');d.ratio=ratio[n];c.modifiers.move(len(c.modifiers)-1,0)
        for x in bpy.context.selected_objects:x.select_set(False)
        c.select_set(True);bpy.context.view_layer.objects.active=c;bpy.ops.object.modifier_apply(modifier='Budget')
    for c in got:c.select_set(True)
    bpy.context.view_layer.objects.active=got[0]
    if len(got)>1:bpy.ops.object.join()
    o=got[0];o.name=name;o.data.name=name
    mat=bpy.data.materials.get('Shade') or bpy.data.materials.new('Shade');o.data.materials.clear();o.data.materials.append(mat)
    o.data.polygons.foreach_set('material_index',[0]*len(o.data.polygons))
    o.data.calc_loop_triangles();print('LIGHT',name,len(o.data.loop_triangles));return o

def lance(arm):
    d=(rig.TIP-rig.GUARD).normalized();s=d.orthogonal().normalized();t=d.cross(s)
    v=[];f=[];N=6
    prof=[(-1.5,.02),(-1.45,.06),(-.2,.055),(.32,.06),(.36,.22),(.42,.20),(1.0,.085),(3.0,.05),(3.02,.13),(3.35,.10),(3.95,.004)]
    for z,r in prof:
        for k in range(N):a=k*math.tau/N;v.append(rig.GRIP+d*z+s*r*math.cos(a)+t*r*math.sin(a))
    for i in range(len(prof)-1):
        for k in range(N):a=i*N+k;b=i*N+(k+1)%N;f.append((a,b,b+N,a+N))
    mat=bpy.data.materials.get('Shade') or bpy.data.materials.new('Shade')
    return rig.rigid('Lance',[tuple(x) for x in v],f,mat,'Sword',arm)

def run(arm,king,bake,out):
    out=out.replace('\\','/');deep=out+'/Sovereign';os.makedirs(deep,exist_ok=True)
    s=bpy.context.scene;s.render.fps=45;s.render.fps_base=1
    arm.name='Sovereign';arm.data.name='Sovereign'
    acts=bake()
    s.frame_start=1;s.frame_end=max(int(a.frame_range[1]) for a in acts.values())
    main=['Harness','Cape','Cloth','Greatsword','Sapphire','Gaze','Socket','Ember','Edge']
    mats=[]
    for n in main:
        for m in bpy.data.objects[n].data.materials:
            if m not in mats:mats.append(m)
    table=[pbr(m) for m in mats]
    for im in {x for t in table for x in(t['texture'],t['normal']) if x}:
        i=bpy.data.images[im];i.filepath_raw=deep+'/'+im;i.file_format='PNG';i.save()
    clips=[]
    for n,c in CLIPS.items():
        a=acts[n];mk=c.get('mark',(0,0,0));mv=getattr(c.get('travel'),'moves',())
        clips.append(dict(name=n,length=(a.frame_range[1]-1)/45,loop=bool(c.get('loop')),startup=mk[0],active=mk[1],recovery=mk[2],lift=c['air'][0] if 'air' in c else 0,
            steps=[dict(start=m[0],end=m[1],forward=m[2],right=m[3] if len(m)>3 else 0) for m in mv]))
    json.dump(dict(materials=table,clips=clips),open(deep+'/Authored.json','w',newline='\n'),indent=1)
    arm.animation_data.action=acts['Idle'];s.frame_set(1)
    save(arm,main,out+'/Sovereign.fbx',True)
    arm.animation_data_clear()
    for p in arm.pose.bones:p.matrix_basis.identity()
    light(arm,'Shade',['Harness','Cape','Cloth','Greatsword'],{'Harness':.075,'Cape':.05,'Cloth':.05,'Greatsword':.2})
    g=light(arm,'Guard',['Harness'],{'Harness':.075},drop=('Crown',))
    l=lance(arm)
    save(arm,['Shade','Guard','Lance'],deep+'/Shade.fbx',False)
