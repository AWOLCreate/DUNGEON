# Progression spec Part VIII, sections 33, 34 and 40: the six starter armour sets as separate pieces (head, chest,
# arms, legs, feet), each fitted to the player's own body and skinned to its own skeleton. Run:
#   blender -b -P starter_armour.py -- <DungeonMotion.fbx> <output folder>
# Writes StarterArmour.fbx (the body's armature and one mesh per piece, in the body mesh's own space so the game can
# give each piece the body's bones and bind poses), StarterArmour.json (pieces, triangles, materials) and review
# renders <Set>.png (front, back, side, three-quarter).
#
# How a piece is made: the body's skin over the piece's region is copied, simplified, smoothed a little and lifted
# off the skin by the piece's offset, then given thickness with a rim of its trim material. Its weights come from the
# skin directly beneath each vertex, so soft pieces (cloth, leather, padding, mail) bend exactly as the skin does.
# Rigid pieces (plate) are cut into plates where the skin under them changes bone, and each plate rides one bone only:
# it never bends like cloth.
import bpy,bmesh,sys,os,math,json
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from math import radians,sin,cos,pi
argv=sys.argv[sys.argv.index('--')+1:]
src,out=argv[0],os.path.abspath(argv[1]);os.makedirs(out,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
sc=bpy.context.scene
body=[o for o in sc.objects if o.type=='MESH'][0]
rig=[o for o in sc.objects if o.type=='ARMATURE'][0]
names=[g.name for g in body.vertex_groups]
me=body.data
W=[{names[g.group]:g.weight for g in v.groups if g.weight>.001} for v in me.vertices]
MW=body.matrix_world.copy();MWI=MW.inverted()
# Everything is worked in world space (z up, the body facing -Y); each piece goes back into the body mesh's own
# space at the end, so its vertices sit in the same frame as the body's in the game.
CO=[MW@v.co for v in me.vertices]
DOM=[max(w,key=w.get) if w else '' for w in W]
bvh=BVHTree.FromPolygons(CO,[p.vertices[:] for p in me.polygons])
POLY=[p.vertices[:] for p in me.polygons]

def mat(label,h,metal=0.,rough=.7):
    m=bpy.data.materials.get(label)
    if m:return m
    m=bpy.data.materials.new(label);c=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))
    m.diffuse_color=c+(1,);m.metallic=metal;m.roughness=rough;return m
M=dict(
    Linen=mat('ArmourLinen','b9ab8a'),Wool=mat('ArmourWool','5b5446'),Leather=mat('ArmourLeather','6b4529'),DarkLeather=mat('ArmourDarkLeather','3b281b'),
    Robe=mat('ArmourRobe','4d5a6e'),RobeTrim=mat('ArmourRobeTrim','8b7f62'),Rope=mat('ArmourRope','a08f6a'),
    Padded=mat('ArmourPadded','a89a78'),PaddedSeam=mat('ArmourPaddedSeam','7d715a'),
    Chain=mat('ArmourChain','6b6e73',.8,.5),Plate=mat('ArmourPlate','8d9095',.8,.35),PlateEdge=mat('ArmourPlateEdge','5a5c61',.7,.45),Iron=mat('ArmourIron','4d4f54',.6,.5))

def side(name):
    return 'Left' if name.startswith('Left') else 'Right' if name.startswith('Right') else ''

# Region tests take (vertex index) and see the body vertex's position and its dominant bone.
def has(*bones):
    return lambda i:any(DOM[i]==b or DOM[i]=='Left'+b or DOM[i]=='Right'+b for b in bones)
def z_in(lo,hi):return lambda i:lo<=CO[i].z<=hi
def AND(*f):return lambda i:all(g(i) for g in f)
def OR(*f):return lambda i:any(g(i) for g in f)
def NOT(f):return lambda i:not f(i)

def patch(region):
    keep=[i for i in range(len(CO)) if region(i)]
    ks=set(keep)
    bm=bmesh.new();vmap={}
    for i in keep:vmap[i]=bm.verts.new(CO[i])
    for p in POLY:
        if all(v in ks for v in p):
            try:bm.faces.new([vmap[v] for v in p])
            except ValueError:pass
    for v in [v for v in bm.verts if not v.link_faces]:bm.verts.remove(v)
    m=bpy.data.meshes.new('patch');bm.to_mesh(m);bm.free()
    o=bpy.data.objects.new('patch',m);sc.collection.objects.link(o)
    return o
# Simplify to about target faces, then drop slivers and stray islands of a few faces.
def simplify(o,target):
    m=o.data
    if len(m.polygons)>target:
        d=o.modifiers.new('d','DECIMATE');d.ratio=max(.02,target/len(m.polygons));d.use_collapse_triangulate=True
        apply(o)
    bm=bmesh.new();bm.from_mesh(o.data)
    bmesh.ops.dissolve_degenerate(bm,dist=.004,edges=bm.edges[:])
    bm.faces.ensure_lookup_table()
    seen=set();islands=[]
    for f in bm.faces:
        if f in seen:continue
        stack=[f];isl=[]
        while stack:
            g=stack.pop()
            if g in seen:continue
            seen.add(g);isl.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h not in seen:stack.append(h)
        islands.append(isl)
    for isl in islands:
        if len(isl)<12:bmesh.ops.delete(bm,geom=isl,context='FACES')
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(o.data);bm.free()

def apply(o):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    for md in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)

def skin_weights(p):
    # The skin straight beneath p: barycentric blend of the nearest body face's vertex weights.
    loc,n,fi,d=bvh.find_nearest(p)
    vs=POLY[fi];pts=[CO[v] for v in vs]
    # Inverse-distance blend over the face's corners (faces may be quads).
    ws=[1/max(1e-6,(loc-q).length) for q in pts];s=sum(ws)
    acc={}
    for v,k in zip(vs,ws):
        for g,w in W[v].items():acc[g]=acc.get(g,0)+w*k/s
    return acc

def owner(p):
    w=skin_weights(p);return max(w,key=w.get)

made={}
def seat(o):
    o.data.transform(MWI);o.matrix_world=MW
    o.parent=rig;o.matrix_parent_inverse=rig.matrix_world.inverted()@MW@MW.inverted()
    o.matrix_world=MW
    mod=o.modifiers.new('Armature','ARMATURE');mod.object=rig
def piece(name,region,offset,thick,m,rim,target=2500,rigid=False,smooth=3,extra=None,owners=None):
    o=patch(region)
    # Smooth and lift at the skin's full detail, where the normals are sound; simplify only after.
    if smooth:
        sm=o.modifiers.new('s','SMOOTH');sm.factor=.5;sm.iterations=smooth;apply(o)
    me2=o.data;me2.update()
    # Lift along a smoothed normal: the skin's sculpted detail would otherwise be magnified by the offset.
    bm=bmesh.new();bm.from_mesh(me2);bm.verts.ensure_lookup_table();bm.normal_update()
    nrm=[v.normal.copy() for v in bm.verts]
    nb=[[e.other_vert(v).index for e in v.link_edges] for v in bm.verts]
    for _ in range(25):
        nrm=[(nrm[i]*2+sum((nrm[j] for j in nb[i]),V((0,0,0)))).normalized() for i in range(len(nrm))]
    for v in bm.verts:v.co=v.co+nrm[v.index]*offset(v.co)
    bm.to_mesh(me2);bm.free();me2.update()
    sm=o.modifiers.new('s','SMOOTH');sm.factor=.5;sm.iterations=6;apply(o)
    simplify(o,target);me2=o.data
    if rigid:
        # Plates: cut where the skin beneath changes bone, so each plate rides one bone.
        own=[owner(v.co) for v in me2.vertices]
        if owners:own=[owners.get(x,x) for x in own]
        bm=bmesh.new();bm.from_mesh(me2);bm.verts.ensure_lookup_table()
        bad=[f for f in bm.faces if len({own[v.index] for v in f.verts})>1]
        bmesh.ops.delete(bm,geom=bad,context='FACES');bm.to_mesh(me2);bm.free()
        simplify(o,10**9);me2=o.data
    if extra:extra(o)
    me2.materials.clear();me2.materials.append(m);me2.materials.append(rim)
    so=o.modifiers.new('t','SOLIDIFY');so.thickness=thick;so.offset=1;so.use_rim=True;so.use_even_offset=False;so.use_quality_normals=True;so.material_offset_rim=1;so.material_offset=0
    apply(o)
    for p in o.data.polygons:p.use_smooth=True
    # Weights from the skin beneath.
    for g in names:o.vertex_groups.new(name=g)
    for v in o.data.vertices:
        # Measure from the inner face: back along the normal toward the skin.
        w=skin_weights(v.co)
        if rigid:
            k=max(w,key=w.get)
            if owners:k=owners.get(k,k)
            w={k:1.}
        else:
            tot=sum(w.values());w={g:x/tot for g,x in w.items() if x/tot>.01}
            tot=sum(w.values());w={g:x/tot for g,x in w.items()}
        for g,x in w.items():o.vertex_groups[g].add([v.index],x,'REPLACE')
    o.name=name;o.data.name=name
    seat(o)
    made[name]=dict(tris=sum(len(p.vertices)-2 for p in o.data.polygons),materials=[x.name for x in o.data.materials],rigid=rigid)
    print('ARMOUR',name,json.dumps(made[name]),flush=True)
    return o

def join(name,objs):
    rigid=any(made.get(o.name,{}).get('rigid') for o in objs)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join()
    o=bpy.context.object;o.name=name;o.data.name=name
    made[name]=dict(tris=sum(len(p.vertices)-2 for p in o.data.polygons),materials=[x.name for x in o.data.materials],rigid=rigid)
    for k in list(made):
        if k.startswith(name+'~'):made.pop(k)
    print('ARMOUR',name,json.dumps(made[name]),flush=True)
    return o

def const(d):return lambda p:d
def quilt(d,a,f=48.):return lambda p:d+a*abs(sin(p.z*f))
SH=lambda i:True

# A skirt: two hanging halves from the waist down, wider as they fall, split front and back with the left half
# lapping over the right as a wrapped robe does. Each half rides the hips at the waist and its own thigh below, so a
# leg stepping out, lifting into a sprint or folding into a crouch carries its half with it and the slits open
# instead of the leg pushing through the cloth.
def skirt(name,z0,z1,m,rim,flare=.12,thick=.012,front=-.3,back=.34,rings=12,n=26,lap=8):
    bm=bmesh.new();halves=[]
    for side in (1,-1):
        rows=[]
        for r in range(rings+1):
            z=z0+(z1-z0)*r/rings;t=(z0-z)/(z0-z1)
            k=min(1,t/.3)*(2-min(1,t/.3));d=flare*max(0,z0-z-.08)
            grow=1.0 if side==1 else .97
            rx=(.46+.09*k+d*1.2)*grow;fy=(.27+.08*k+d*.6)*grow;by=(.3+.08*k+d*.6)*grow
            row=[]
            for j in range(n+1):
                a=radians(-90-lap+(180+2*lap)*j/n)
                x=side*rx*cos(a);y=(by if sin(a)>0 else fy)*sin(a)
                row.append(bm.verts.new((x,y,z)))
            rows.append(row)
        for r in range(rings):
            for j in range(n):
                f=[rows[r][j],rows[r][j+1],rows[r+1][j+1],rows[r+1][j]]
                bm.faces.new(f if side==1 else f[::-1])
        halves.append(rows)
    m2=bpy.data.meshes.new(name);bm.to_mesh(m2);bm.free()
    o=bpy.data.objects.new(name,m2);sc.collection.objects.link(o)
    m2.materials.append(m);m2.materials.append(rim)
    so=o.modifiers.new('t','SOLIDIFY');so.thickness=thick;so.offset=1;so.use_rim=True;so.material_offset_rim=1;apply(o)
    for p in o.data.polygons:p.use_smooth=True
    for g in names:o.vertex_groups.new(name=g)
    for v in o.data.vertices:
        t=min(1,max(0,(z0-v.co.z)/(z0-z1)))
        leg=min(1,t*3);leg=leg*leg*(3-2*leg)
        g='LeftUpperLeg' if v.co.x>0 else 'RightUpperLeg'
        if 1-leg>.001:o.vertex_groups['Hips'].add([v.index],1-leg,'REPLACE')
        if leg>.001:o.vertex_groups[g].add([v.index],leg,'REPLACE')
    seat(o)
    return o

TORSO=OR(has('Spine','Chest','Shoulder'),AND(has('Neck'),z_in(0,2.4)))
def torso(lo,arm):return OR(TORSO,AND(has('Hips'),z_in(lo,9)),AND(has('UpperArm'),z_in(arm,9)))
UPPER=has('UpperArm');LOWER=has('LowerArm');THIGH=has('UpperLeg');SHIN=has('LowerLeg');FOOT=has('Foot','Toes');HEAD=has('Head')
SEAT=AND(has('Hips'),z_in(0,1.47))
def legs(lo):return OR(THIGH,SEAT,AND(SHIN,z_in(lo,9)))
def feet(hi):return OR(FOOT,AND(SHIN,z_in(0,hi)))
FACE=lambda i:CO[i].y<-.12 and 2.62<CO[i].z<3.12 and abs(CO[i].x)<.3
def belt(name,z0,z1,d,m,rim,thick=.012):
    return piece(name,AND(OR(has('Spine','Hips')),z_in(z0,z1)),const(d),thick,m,rim,target=600,smooth=2)

sets=[]
# ---- Traveler's Clothing: linen tunic and a belt, rolled sleeves with wrist wraps, wool trousers, soft boots.
p=[piece('TravelerChest~a',torso(1.33,2.05),const(.014),.008,M['Linen'],M['Wool']),belt('TravelerChest~b',1.5,1.565,.03,M['Leather'],M['DarkLeather'])]
join('TravelerChest',p)
p=[piece('TravelerArms~a',OR(AND(UPPER,z_in(0,2.1)),AND(LOWER,z_in(1.66,9))),const(.019),.008,M['Linen'],M['Wool']),
   piece('TravelerArms~b',AND(LOWER,z_in(1.49,1.6)),const(.022),.008,M['Leather'],M['DarkLeather'],target=600)]
join('TravelerArms',p)
piece('TravelerLegs',legs(.4),const(.011),.008,M['Wool'],M['DarkLeather'])
piece('TravelerFeet',feet(.5),const(.02),.012,M['Leather'],M['DarkLeather'],target=2000)
sets.append(('Traveler',['TravelerChest','TravelerArms','TravelerLegs','TravelerFeet']))

# ---- Apprentice Robes: a long robe with a rope belt, wide sleeves, plain trousers, cloth shoes.
p=[piece('ApprenticeChest~a',torso(1.33,2.05),const(.016),.008,M['Robe'],M['RobeTrim']),skirt('ApprenticeChest~s',1.5,1.06,M['Robe'],M['RobeTrim'],flare=.1),
   belt('ApprenticeChest~b',1.5,1.55,.034,M['Rope'],M['Rope'])]
join('ApprenticeChest',p)
piece('ApprenticeArms',OR(AND(UPPER,z_in(0,2.1)),AND(LOWER,z_in(1.5,9))),lambda q:.02+.05*min(1,max(0,(1.85-q.z)/.35)),.008,M['Robe'],M['RobeTrim'])
piece('ApprenticeLegs',legs(.35),const(.011),.008,M['Wool'],M['Wool'])
piece('ApprenticeFeet',feet(.32),const(.016),.01,M['Wool'],M['DarkLeather'],target=1800)
sets.append(('Apprentice',['ApprenticeChest','ApprenticeArms','ApprenticeLegs','ApprenticeFeet']))

# ---- Leather Armor: a hardened leather cap, a jerkin with a belt, bracers, leggings, tall boots.
piece('LeatherHead',AND(HEAD,lambda i:CO[i].z>3.0 or (CO[i].y>.1 and CO[i].z>2.82)),const(.022),.016,M['Leather'],M['DarkLeather'],target=1500)
p=[piece('LeatherChest~a',torso(1.3,2.17),const(.024),.014,M['Leather'],M['DarkLeather']),belt('LeatherChest~b',1.49,1.56,.045,M['DarkLeather'],M['Iron'])]
join('LeatherChest',p)
piece('LeatherArms',AND(LOWER,z_in(1.5,1.84)),const(.03),.014,M['Leather'],M['DarkLeather'],target=1200)
piece('LeatherLegs',legs(.5),const(.02),.012,M['Leather'],M['DarkLeather'])
piece('LeatherFeet',feet(.56),const(.03),.014,M['DarkLeather'],M['Iron'],target=2200)
sets.append(('Leather',['LeatherHead','LeatherChest','LeatherArms','LeatherLegs','LeatherFeet']))

# ---- Padded Armor: a quilted coif, a quilted gambeson to the hips, quilted sleeves and chausses, boots.
piece('PaddedHead',OR(AND(HEAD,NOT(FACE),lambda i:CO[i].z>2.62),AND(has('Neck'),z_in(2.38,9))),quilt(.03,.01,40),.014,M['Padded'],M['PaddedSeam'])
p=[piece('PaddedChest~a',torso(1.33,1.98),quilt(.032,.012),.014,M['Padded'],M['PaddedSeam']),skirt('PaddedChest~s',1.5,1.12,M['Padded'],M['PaddedSeam'],flare=.08,thick=.016)]
join('PaddedChest',p)
piece('PaddedArms',OR(AND(UPPER,z_in(0,2.03)),AND(LOWER,z_in(1.5,9))),quilt(.038,.012),.014,M['Padded'],M['PaddedSeam'])
piece('PaddedLegs',legs(.42),quilt(.026,.01),.012,M['Padded'],M['PaddedSeam'])
piece('PaddedFeet',feet(.48),const(.028),.014,M['DarkLeather'],M['Leather'],target=2000)
sets.append(('Padded',['PaddedHead','PaddedChest','PaddedArms','PaddedLegs','PaddedFeet']))

# ---- Chainmail Armor: a mail coif, a hauberk to mid-thigh with a belt, mail sleeves and chausses, boots.
piece('ChainmailHead',OR(AND(HEAD,NOT(FACE),lambda i:CO[i].z>2.62),AND(has('Neck'),z_in(2.38,9))),const(.04),.016,M['Chain'],M['Iron'])
p=[piece('ChainmailChest~a',torso(1.33,1.95),const(.04),.016,M['Chain'],M['Iron']),skirt('ChainmailChest~s',1.5,1.08,M['Chain'],M['Iron'],flare=.09,thick=.016),
   belt('ChainmailChest~b',1.49,1.56,.06,M['DarkLeather'],M['Iron'])]
join('ChainmailChest',p)
piece('ChainmailArms',OR(AND(UPPER,z_in(0,1.99)),AND(LOWER,z_in(1.5,9))),const(.045),.016,M['Chain'],M['Iron'])
piece('ChainmailLegs',legs(.4),const(.03),.014,M['Chain'],M['Iron'])
piece('ChainmailFeet',feet(.5),const(.034),.014,M['DarkLeather'],M['Iron'],target=2000)
sets.append(('Chainmail',['ChainmailHead','ChainmailChest','ChainmailArms','ChainmailLegs','ChainmailFeet']))

# ---- Iron Plate Armor: a rounded helm, breast and back plates with faulds and pauldrons, rerebraces and vambraces,
# cuisses and greaves, sabatons. Every plate is rigid on one bone; mail beneath (shirt, sleeves, chausses) bends with the skin.
piece('IronPlateHead',AND(HEAD,lambda i:CO[i].z>2.95 or (CO[i].y>-.05 and CO[i].z>2.7)),const(.05),.022,M['Plate'],M['PlateEdge'],target=1800,rigid=True,smooth=4)
p=[piece('IronPlateChest~a',OR(has('Chest'),AND(has('Spine'),z_in(1.62,9))),const(.055),.022,M['Plate'],M['PlateEdge'],rigid=True,smooth=5,owners={'Spine':'Chest','Neck':'Chest','LeftShoulder':'Chest','RightShoulder':'Chest'}),
   piece('IronPlateChest~f',AND(OR(has('Hips'),has('Spine')),z_in(1.36,1.6)),const(.06),.018,M['Plate'],M['PlateEdge'],rigid=True,smooth=4,owners={'Spine':'Hips','LeftUpperLeg':'Hips','RightUpperLeg':'Hips'}),
   # Spaulders ride the collarbone and cap the shoulder; the arm lame beneath rides the upper arm and slides under
   # them, so lifting the arm opens no gap and drives no plate into the body.
   piece('IronPlateChest~p',AND(has('Shoulder'),lambda i:abs(CO[i].x)>.2,z_in(2.2,9)),const(.09),.02,M['Plate'],M['PlateEdge'],rigid=True,smooth=4,owners={'LeftUpperArm':'LeftShoulder','RightUpperArm':'RightShoulder','Chest':'Chest'}),
   piece('IronPlateChest~q',AND(UPPER,z_in(2.08,9)),const(.065),.018,M['Plate'],M['PlateEdge'],rigid=True,smooth=4,target=1200),
   # A mail shirt under the plates, so the waist and the gaps between plates show mail, not skin (gear audit).
   piece('IronPlateChest~m',torso(1.3,1.95),const(.03),.012,M['Chain'],M['Iron'])]
join('IronPlateChest',p)
p=[piece('IronPlateArms~u',AND(UPPER,z_in(1.98,2.1)),const(.06),.02,M['Plate'],M['PlateEdge'],rigid=True,smooth=4,target=1200),
   piece('IronPlateArms~l',AND(LOWER,z_in(1.52,1.86)),const(.05),.02,M['Plate'],M['PlateEdge'],rigid=True,smooth=4,target=1400),
   piece('IronPlateArms~m',OR(AND(UPPER,z_in(0,1.99)),AND(LOWER,z_in(1.5,9))),const(.03),.012,M['Chain'],M['Iron'])]
join('IronPlateArms',p)
p=[piece('IronPlateLegs~u',AND(THIGH,z_in(1.0,1.4)),const(.05),.02,M['Plate'],M['PlateEdge'],rigid=True,smooth=5),
   piece('IronPlateLegs~l',AND(SHIN,z_in(.42,.8)),const(.05),.02,M['Plate'],M['PlateEdge'],rigid=True,smooth=5),
   piece('IronPlateLegs~m',legs(.36),const(.026),.012,M['Chain'],M['Iron'])]
join('IronPlateLegs',p)
# Sabatons: an ankle cuff rides the shin, the foot plate the foot, and a toe cap the toes, lapping over it, so the
# ankle and toes bend in the stride.
TOE=lambda i:any(k.endswith('Toes') and w>.02 for k,w in W[i].items())
p=[piece('IronPlateFeet~f',AND(OR(FOOT,AND(SHIN,z_in(0,.38))),NOT(has('Toes'))),const(.045),.018,M['Plate'],M['PlateEdge'],rigid=True,smooth=4,target=1500,owners={'LeftToes':'LeftFoot','RightToes':'RightFoot'}),
   piece('IronPlateFeet~t',TOE,const(.06),.016,M['Plate'],M['PlateEdge'],rigid=True,smooth=3,target=700,owners={'LeftFoot':'LeftToes','RightFoot':'RightToes'})]
join('IronPlateFeet',p)
sets.append(('IronPlate',['IronPlateHead','IronPlateChest','IronPlateArms','IronPlateLegs','IronPlateFeet']))

# ---- export
pieces=[n for _,ps in sets for n in ps]
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
for n in pieces:bpy.data.objects[n].select_set(True)
body.hide_set(False)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=os.path.join(out,'StarterArmour.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},use_armature_deform_only=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y')
json.dump(dict(sets=sets,pieces=made),open(os.path.join(out,'StarterArmour.json'),'w'),indent=1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'StarterArmour.blend'))

# ---- review: each set on the body from four sides
sc.render.engine='BLENDER_WORKBENCH';sc.display.shading.light='STUDIO';sc.display.shading.color_type='MATERIAL'
sc.display.shading.show_cavity=True
cam=bpy.data.cameras.new('c');cam.type='ORTHO';cam.ortho_scale=3.7;co=bpy.data.objects.new('c',cam);sc.collection.objects.link(co);sc.camera=co
sc.render.resolution_x=700;sc.render.resolution_y=1000
views=(('front',V((0,-1,0))),('back',V((0,1,0))),('side',V((1,0,0))),('three',V((.7,-.7,.25)).normalized()))
for sname,ps in sets:
    for n in pieces:bpy.data.objects[n].hide_render=n not in ps
    for vname,d in views:
        c=V((0,0,1.7));co.location=c+d*8;co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=os.path.join(out,'%s_%s.png'%(sname,vname));bpy.ops.render.render(write_still=True)
print('ARMOUR done',len(pieces),'pieces')
