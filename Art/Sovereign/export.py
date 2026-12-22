# Writes him for the game: Sovereign.fbx (the harness, its skeleton and every clip), Shade.fbx (one light mesh for everything
# spectral), the small tiling surfaces (skin.py), Body.bytes (what his cloth lies on, body.py) and Authored.json (what the
# game must know about each clip). The looks of his materials live in the game: Assets/Editor/SovereignImport.cs.
import bpy,os,json,math
import numpy as np
from mathutils import Vector as V
import rig,bake as paint,skin,body
from moves import CLIPS
PARTS=['Harness','Cape','Cloth','Greatsword','Sapphire','Gaze','Socket','Ember','Edge']

# How much each part of him is handled, struck and scraped: hairlines gather there and nowhere else.
HANDLED=[('shell',1.),('finger',1.),('handL',.85),('handR',.85),('foot',.70),('lm',.65),('leg',.42),('disc',.40),('arm',.34),('tasset',.34),('sword',.50),('hips',.22),('pauldron',.20),('strap',.6),('lame',.10),('torso',.04),('heart',.0),('collar',.03),('helm',.03),('crown',.0)]
def tone(o):
    """A second set of texture coordinates that is none: u how much a part is handled, v a number of its own for every plate."""
    me=o.data;kinds=json.loads(me['plates']);n=len(me.vertices);g=np.empty(n,np.int32);me.attributes['plate'].data.foreach_get('value',g);r=np.random.RandomState(77).rand(g.max()+1)
    much=np.array([next((v for k,v in HANDLED if k in kinds.get(str(i),'').split(':')[0].split(' ')[-1]),.15) for i in range(g.max()+1)]);at=np.empty(len(me.loops),np.int32);me.loops.foreach_get('vertex_index',at)
    P=np.empty(n*3,np.float32);me.vertices.foreach_get('co',P);z=P.reshape(-1,3)[:,2]
    h=much[g]
    # The greaves are scraped from the ankle up, the blade most of all towards its point.
    if o.name=='Harness':h=np.maximum(h,np.clip(1-(z-.15)/1.1,0,1)*.6)
    lay=me.uv_layers.new(name='Tone');lay.data.foreach_set('uv',np.stack([h,r[g]],1)[at].astype(np.float32).ravel())
def save(arm,names,path,anim):
    for x in bpy.context.selected_objects:x.select_set(False)
    arm.select_set(True)
    for n in names:bpy.data.objects[n].select_set(True)
    bpy.context.view_layer.objects.active=arm
    bpy.ops.export_scene.fbx(filepath=path,use_selection=True,add_leaf_bones=False,bake_anim=anim,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_step=1,bake_anim_simplify_factor=.12,use_mesh_modifiers=False,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',colors_type='LINEAR')

# One light mesh for everything spectral: his afterimages, and the guard who still answers him.
def light(arm,name,parts,ratio,drop=()):
    import bmesh
    got=[]
    for n in parts:
        c=bpy.data.objects[n].copy();c.data=c.data.copy();bpy.context.scene.collection.objects.link(c);got.append(c);gone={g.index for g in c.vertex_groups if g.name in drop}
        for m in list(c.modifiers):
            if m.type!='ARMATURE':c.modifiers.remove(m)
        # What lies under a plate is not seen through a figure of light: mail, straps, rivets and linings go.
        keep={i for i,m in enumerate(c.data.materials) if m.name[6:] in('Steel','Gold','Cloth','Blade','Dark')};small=json.loads(c.data['plates']);tiny={int(k) for k,v in small.items() if v.split(':')[0].split(' ')[0] in('rivet','rib','cords','sweep','crisp','signs','stone','setting')}
        bm=bmesh.new();bm.from_mesh(c.data);lay=bm.verts.layers.deform.active;plate=bm.verts.layers.int.get('plate')
        bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.material_index not in keep or f.verts[0][plate] in tiny],context='FACES')
        bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces or any(k in gone and w>.5 for k,w in v[lay].items())],context='VERTS')
        bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.0005);bm.to_mesh(c.data);bm.free()
        c.data.calc_loop_triangles();d=c.modifiers.new('Budget','DECIMATE');d.ratio=min(1,ratio[n]/max(1,len(c.data.loop_triangles)));c.modifiers.move(len(c.modifiers)-1,0)
        for x in bpy.context.selected_objects:x.select_set(False)
        c.select_set(True);bpy.context.view_layer.objects.active=c;bpy.ops.object.modifier_apply(modifier='Budget')
    for c in got:c.select_set(True)
    bpy.context.view_layer.objects.active=got[0]
    if len(got)>1:bpy.ops.object.join()
    o=got[0];o.name=name;o.data.name=name;plain(o)
    o.data.calc_loop_triangles();print('LIGHT',name,len(o.data.loop_triangles));return o
def plain(o):
    mat=bpy.data.materials.get('Shade') or bpy.data.materials.new('Shade');o.data.materials.clear();o.data.materials.append(mat);o.data.polygons.foreach_set('material_index',[0]*len(o.data.polygons))
    for k in[a.name for a in o.data.color_attributes]:o.data.color_attributes.remove(o.data.color_attributes[k])
def lance(arm):
    d=(rig.TIP-rig.GUARD).normalized();s=d.orthogonal().normalized();t=d.cross(s)
    v=[];f=[];N=6
    prof=[(-1.5,.02),(-1.45,.06),(-.2,.055),(.32,.06),(.36,.22),(.42,.20),(1.0,.085),(3.0,.05),(3.02,.13),(3.35,.10),(3.95,.004)]
    for z,r in prof:
        for k in range(N):a=k*math.tau/N;v.append(rig.GRIP+d*z+s*r*math.cos(a)+t*r*math.sin(a))
    for i in range(len(prof)-1):
        for k in range(N):a=i*N+k;b=i*N+(k+1)%N;f.append((a,b,b+N,a+N))
    me=bpy.data.meshes.new('Lance');me.from_pydata([tuple(x) for x in v],[],f);me.update();o=bpy.data.objects.new('Lance',me);bpy.context.scene.collection.objects.link(o);g=o.vertex_groups.new(name='Sword');g.add(range(len(v)),1,'REPLACE')
    o.parent=arm;k=o.modifiers.new('Harness','ARMATURE');k.object=arm;plain(o);return o

def run(arm,king,bake,out):
    out=out.replace('\\','/');deep=out+'/Sovereign';os.makedirs(deep,exist_ok=True)
    s=bpy.context.scene;s.render.fps=45;s.render.fps_base=1
    arm.name='Sovereign';arm.data.name='Sovereign'
    objs=[bpy.data.objects[n] for n in PARTS];paint.run(objs);body.write(deep+'/Body.bytes')
    # Gold on cloth is thread, not metal: it wears another surface.
    for n in('Cape','Cloth'):
        for i,m in enumerate(bpy.data.objects[n].data.materials):
            if m.name=='Royal Gold':bpy.data.objects[n].data.materials[i]=bpy.data.materials.get('Royal Thread') or bpy.data.materials.new('Royal Thread')
    for o in objs:tone(o)
    acts=bake();s.frame_start=1;s.frame_end=max(int(a.frame_range[1]) for a in acts.values())
    clips=[]
    for n,c in CLIPS.items():
        a=acts[n];mk=c.get('mark',(0,0,0));mv=getattr(c.get('travel'),'moves',())
        clips.append(dict(name=n,length=(a.frame_range[1]-1)/45,loop=bool(c.get('loop')),startup=mk[0],active=mk[1],recovery=mk[2],lift=c['air'][0] if 'air' in c else 0,
            steps=[dict(start=m[0],end=m[1],forward=m[2],right=m[3] if len(m)>3 else 0) for m in mv]))
    json.dump(dict(clips=clips),open(deep+'/Authored.json','w',newline='\n'),indent=1)
    arm.animation_data.action=acts['Idle'];s.frame_set(1)
    save(arm,PARTS,out+'/Sovereign.fbx',True)
    arm.animation_data_clear()
    for p in arm.pose.bones:p.matrix_basis.identity()
    light(arm,'Shade',['Harness','Cape','Cloth','Greatsword'],dict(Harness=13000,Cape=1500,Cloth=300,Greatsword=1300))
    light(arm,'Guard',['Harness'],dict(Harness=12000),drop=('Crown',))
    lance(arm);save(arm,['Shade','Guard','Lance'],deep+'/Shade.fbx',False)
    for f in('forge','mail','weave','leather','blade','crystal'):getattr(skin,f)(deep)
