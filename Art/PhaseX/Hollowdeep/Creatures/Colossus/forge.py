# blender -b IronColossus.blend --python forge.py -- <out folder> <base size> [shape]
# Takes the supplied body, puts the new parts on it (parts.py), sorts every piece by what it is made of and what has been
# done to it, and bakes that into the textures the game uses. Writes ColossusForged.blend and the maps into <out folder>.
import bpy,sys,os,math,random,collections
import numpy as np
from mathutils import Vector,Matrix
HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE)
import parts as P
a=sys.argv[sys.argv.index('--')+1:];OUT=a[0];SIZE=int(a[1]);SHAPE='shape' in a
TEX=os.environ.get('COLOSSUS_TEX') or os.path.join(HERE,'source')
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE');body=next(o for o in bpy.data.objects if o.type=='MESH');me=body.data
arm.data.pose_position='REST';S=bpy.context.scene
for o in list(bpy.data.objects):
    if o not in(arm,body):bpy.data.objects.remove(o)
names=[g.name for g in body.vertex_groups];B=arm.data.bones
# ---- What the supplied body is made of ----
n=len(me.vertices);nb=[[] for _ in range(n)]
for e in me.edges:p,q=e.vertices;nb[p].append(q);nb[q].append(p)
root=-np.ones(n,'i')
for i in range(n):
    if root[i]<0:
        st=[i];root[i]=i
        while st:
            for y in nb[st.pop()]:
                if root[y]<0:root[y]=i;st.append(y)
co=np.array([v.co for v in me.vertices]);lead=np.array([max(v.groups,key=lambda g:g.weight).group for v in me.vertices])
def image(name,data=False):
    i=bpy.data.images.load(os.path.join(TEX,name));i.colorspace_settings.name='Non-Color' if data else 'sRGB';return i
def pixels(i):
    p=np.empty(i.size[0]*i.size[1]*4,'f');i.pixels.foreach_get(p);return p.reshape(i.size[1],i.size[0],4)
mats=[m.name.split('.')[0] for m in me.materials];maps={m:dict(base=image(m+'_BaseColor.jpg'),ms=image(m+'_MetallicSmoothness.png',True),nm=image(m+'_Normal.jpg',True)) for m in mats}
px={m:pixels(maps[m]['base'])[::4,::4,:3] for m in mats}
uv=np.empty(len(me.loops)*2,'f');me.uv_layers.active.data.foreach_get('uv',uv);uv=uv.reshape(-1,2)
faces=collections.defaultdict(list)
for f in me.polygons:faces[root[f.vertices[0]]].append(f)
T=np.array(B['HammerTip'].head_local);J=np.array(B['HammerJet'].head_local);AX=(T-J)/np.linalg.norm(T-J)
att={k:np.zeros((n,4),'f') for k in('tint','surf','hist','more')};avg=np.ones(n,'f');gone=set();count=collections.Counter()
G=lambda x:x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4
def put(m,tint,metal,smooth,rust,edge,hist=(0,0,0,0),more=(0,0,0,0),mix=.85):
    att['tint'][m]=(*tint,mix);att['surf'][m]=(metal,smooth,rust,edge);att['hist'][m]=hist;att['more'][m]=more
rnd=random.Random(4);sm=lambda x,a,b:np.clip((x-a)/(b-a),0,1)**2*(3-2*np.clip((x-a)/(b-a),0,1))
for r,fs in faces.items():
    m=np.nonzero(root==r)[0];c=co[m];lo,hi=c.min(0),c.max(0);size=(hi-lo).max();b=names[lead[r]];mt=mats[fs[0].material_index]
    im=px[mt];h=im.shape[0];u=np.array([uv[list(f.loop_indices)].mean(0) for f in fs]);col=im[(u[:,1]%1*h).astype(int)%h,(u[:,0]%1*h).astype(int)%h].mean(0)
    lum=max(G(col[0])*.3+G(col[1])*.59+G(col[2])*.11,.004);avg[m]=lum;z=c[:,2];v=c-T;ax=v@AX;rad=np.linalg.norm(v-np.outer(ax,AX),axis=1)
    brass=col[0]>.32 and col[1]>.6*col[0] and col[2]<.55*col[0] and len(fs)>14 and size>.10
    left=c[:,0].mean()>0
    if b=='Hammer' and ax.min()>-.45 and rad.max()<.99 and ax.max()>-.05:gone.add(r);count['old face']+=1;continue
    if b=='Core':gone.add(r);count['old furnace']+=1;continue
    if brass:k='brass';put(m,(.36,.23,.075),1,.56,.0,.9,(.35,0,.3,0),(.5,.2,0,0),.45)
    elif b.startswith(('Chain','Loop')):k='chain';put(m,(.035,.034,.036),1,.34,.35,1.6,(.1,0,0,.15),(.2,.7,0,0))
    elif size<.16 or len(fs)<=20 and size<.24:k='rivet';put(m,(.040,.040,.047),1,.42,.12,1.0,(.15,0,.15,0),(0,.2,0,0),.9)
    elif b.startswith('Stack'):
        k='pipe';t=sm(z,6.6,8.4);put(m,(.17,.155,.14),1,.5,.05,.8,(0,0,0,0),(.3,.3,0,0),.8);att['hist'][m,1]=.25+.75*t;att['hist'][m,0]=.15+.85*sm(z,7.6,8.5)
    elif b.startswith('Claw'):k='claw';put(m,(.16,.155,.15),1,.5,.12,1.4,(.05,0,0,.1),(1,.3,0,0),.8);tip=np.linalg.norm(c-np.array(B[b[:5]+'C'].tail_local),axis=1);att['tint'][m,:3]*=(1+1.3*(1-sm(tip,.1,1.2)))[:,None]
    elif b.startswith('Foot'):k='boot';put(m,(.085,.08,.076),1,.33,.45,1.3,(.1,0,0,0),(1.1,1,0,0),.8);att['hist'][m,3]=.95-.65*sm(z,.1,1.5)
    elif b.startswith('Shin') and size>1.5 or b.startswith('Shoulder') and len(fs) in(77,80,108,96):k='rod';put(m,(.24,.235,.225),1,.74,.05,.4,(.05,0,.85,0),(.4,0,0,0),.92)
    elif b=='ShoulderL' and len(fs)>=260:k='hose';put(m,(.21,.10,.06) if r%2 else (.07,.066,.062),1,.5,.05,.6,(.25,.12,.3,0),(.1,.3,0,0),.85)
    elif b.startswith(('Thigh','Shin')) and size<1.6 or b in('Neck','Waist') or b.startswith(('Shoulder','Fore')) and len(fs)<=80:k='joint';put(m,(.062,.06,.06),1,.5,.18,1.0,(.1,0,.75,0),(.3,.3,0,0))
    elif b.startswith('Gate'):
        k='gate';d=np.hypot(c[:,0]*.7,(z-4.75)*1.1);put(m,(.12,.115,.11),1,.42,.12,.9,(0,0,0,0),(.4,.6,0,0),.85);att['hist'][m,1]=1.0-.55*sm(d,.2,1.0);att['hist'][m,0]=.5*sm(z,5.0,5.5)
    elif b.startswith('Plate') or b=='Head':
        k='cast';put(m,(.040,.041,.045),1,.38,.22,1.25,(.12,0,0,.05),(.7,.9,0,0),.85)
        near=sm(np.hypot(np.hypot(c[:,0],c[:,1]+1.0),z-4.8),.9,1.7)
        if b in('PlateC','Head'):att['hist'][m,1]=.8*(1-near);att['hist'][m,0]=.6*(1-sm(z,5.6,6.6)) if b=='Head' else .35*sm(z,5.2,5.6)
        if b in('PlateL','PlateR','PlateB') and size>.5:
            q=rnd.random()
            if q<.16:k='replaced';put(m,(.095,.098,.10),1,.40,.6,1,(.05,0,0,.1),(1,.5,0,0),.92)
            elif q<.24:k='primed';put(m,(.052,.024,.018),.35,.3,.6,1.3,(.15,0,0,.15),(1.2,.4,0,0),.88)
        if b in('PlateL','PlateR'):att['hist'][m,3]=.45*sm(z,6.4,7.1)
    elif b=='Hammer':
        k='drum';put(m,(.105,.105,.112),1,.46,.12,1.2,(.05,0,.05,0),(.9,.5,0,0),.85);hot=sm(-ax,2.2,3.1);att['hist'][m,1]=.95*hot;att['hist'][m,0]=.55*sm(-ax,2.9,3.4)
    elif b.startswith('Petal'):k='petal';put(m,(.16,.15,.14),1,.42,.0,1.0,(.45,.9,0,0),(.4,.5,0,0),.85)
    elif b.startswith(('Hand','Fore')):k='gauntlet';put(m,(.07,.07,.074),1,.4,.22,1.3,(.08,0,.12,.05),(.9,.6,0,0),.85)
    else:
        k='frame';put(m,(.085,.084,.086),1,.44,.2,1.0,(.15,0,.12,0),(.4,.5,0,0),.85);near=sm(np.hypot(np.hypot(c[:,0],c[:,1]+.9),z-4.8),1.1,1.9);att['hist'][m,1]=.75*(1-near)
    count[k]+=1
print('MADE OF',dict(count))
import bmesh
for k in att:
    x=me.attributes.new(k,'FLOAT_COLOR','POINT');x.data.foreach_set('color',att[k].ravel())
x=me.attributes.new('avg','FLOAT','POINT');x.data.foreach_set('value',avg)
bm=bmesh.new();bm.from_mesh(me);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=[bm.verts[i] for i in range(n) if root[i] in gone],context='VERTS');bm.to_mesh(me);bm.free()
# ---- The new parts ----
K,bones=P.everything(arm)
bpy.context.view_layer.objects.active=arm;arm.select_set(True);bpy.ops.object.mode_set(mode='EDIT')
for name,parent,h,t in bones:
    e=arm.data.edit_bones.new(name);e.head=h;e.tail=t;e.parent=arm.data.edit_bones[parent];e.use_connect=False
bpy.ops.object.mode_set(mode='OBJECT')
km=bpy.data.meshes.new('Kit');km.from_pydata(K.v,[],K.f);kit=bpy.data.objects.new('Kit',km);S.collection.objects.link(kit)
slots=['Forge','Coals','Slag']
new={s:bpy.data.materials.new('Colossus'+s) for s in slots}
for s in slots:new[s].use_nodes=True;km.materials.append(new[s])
km.polygons.foreach_set('material_index',[slots.index(s) for s in K.slot])
N=len(K.v);at={k:np.zeros((N,4),'f') for k in('tint','surf','hist','more')};seed=np.zeros(N,'f')
for i,(s,(glow,heat,sd)) in enumerate(zip(K.stuff,K.extra)):
    t,me_,sm_,ru,ed,h,mo=P.STUFF[s];h=list(h);mo=list(mo)
    if heat is not None:h[1]=heat
    if glow is not None:mo[2]=glow
    at['tint'][i]=(*t,1);at['surf'][i]=(me_,sm_,ru,ed);at['hist'][i]=h;at['more'][i]=mo;seed[i]=sd or 0
for k in at:x=km.attributes.new(k,'FLOAT_COLOR','POINT');x.data.foreach_set('color',at[k].ravel())
x=km.attributes.new('avg','FLOAT','POINT');x.data.foreach_set('value',np.zeros(N,'f'))
# How far each point of the struck face is from its middle: the lathe's marks follow it.
inv,_=K.turned;x=km.attributes.new('turn','FLOAT','POINT');x.data.foreach_set('value',np.array([(inv@v).to_2d().length if s=='plate' else 0 for v,s in zip(K.v,K.stuff)],'f'))
for b in sorted(set(K.bone)):kit.vertex_groups.new(name=b).add([i for i in range(N) if K.bone[i]==b],1,'REPLACE')
bm=bmesh.new();bm.from_mesh(km);bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
for f in bm.faces:f.smooth=True
for e in bm.edges:e.smooth=len(e.link_faces)==2 and e.calc_face_angle(0)<math.radians(38)
bm.to_mesh(km);bm.free()
print('KIT',N,'verts',sum(len(f)-2 for f in K.f),'tris; body',sum(len(p.vertices)-2 for p in me.polygons),collections.Counter(K.slot))
bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=kit;kit.select_set(True)
km.uv_layers.new(name='UVMap');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(55),island_margin=0,area_weight=.3,scale_to_bounds=False)
bpy.ops.object.mode_set(mode='OBJECT')
ku=np.empty(len(km.loops)*2,'f');km.uv_layers.active.data.foreach_get('uv',ku);ku=ku.reshape(-1,2)
for f,s in zip(km.polygons,K.groups):
    if s!=1:ku[list(f.loop_indices)]*=s
km.uv_layers.active.data.foreach_set('uv',ku.ravel())
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.select_all(action='SELECT');bpy.ops.uv.pack_islands(rotate=True,scale=True,margin_method='FRACTION',margin=.0012);bpy.ops.object.mode_set(mode='OBJECT')
# ---- The paint ----
class W:
    def __init__(s,m):s.t=m.node_tree;s.t.nodes.clear();s.l=s.t.links
    def n(s,k,**kw):
        x=s.t.nodes.new(k)
        for a,b in kw.items():setattr(x,a,b)
        return x
    def set(s,i,v):
        if hasattr(v,'links') or isinstance(v,bpy.types.NodeSocket):s.l.new(v,i)
        elif isinstance(v,(tuple,list)) and len(v)==3 and len(i.default_value)==4:i.default_value=(*v,1)
        else:i.default_value=v
    def m(s,op,*v,clamp=False):
        x=s.n('ShaderNodeMath',operation=op,use_clamp=clamp)
        for i,q in enumerate(v):s.set(x.inputs[i],q)
        return x.outputs[0]
    def mix(s,f,a,b,mode='MIX'):
        x=s.n('ShaderNodeMix',data_type='RGBA',blend_type=mode);s.set(x.inputs[0],f);s.set(x.inputs[6],a);s.set(x.inputs[7],b);return x.outputs[2]
    def fm(s,f,a,b):
        x=s.n('ShaderNodeMix',data_type='FLOAT');s.set(x.inputs[0],f);s.set(x.inputs[2],a);s.set(x.inputs[3],b);return x.outputs[0]
    def st(s,v,a,b,lo=0,hi=1):
        x=s.n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP')
        for i,q in enumerate((v,a,b,lo,hi)):s.set(x.inputs[i],q)
        return x.outputs[0]
    def sep(s,c):x=s.n('ShaderNodeSeparateColor');s.l.new(c,x.inputs[0]);return x.outputs
    def at(s,k):
        x=s.n('ShaderNodeAttribute',attribute_name=k);r=s.sep(x.outputs['Color']);return r[0],r[1],r[2],x.outputs['Alpha'],x.outputs['Color'],x.outputs['Fac']
    def noise(s,scale,detail=4,rough=.55,vec=None,warp=0):
        x=s.n('ShaderNodeTexNoise');s.set(x.inputs['Vector'],vec or s.pos);s.set(x.inputs['Scale'],scale);s.set(x.inputs['Detail'],detail);s.set(x.inputs['Roughness'],rough);s.set(x.inputs['Distortion'],warp);return x.outputs[0]
def paint(mat,src=None):
    w=W(mat);w.pos=w.n('ShaderNodeTexCoord').outputs['Object'];m=w.m
    tint=w.at('tint');surf=w.at('surf');hist=w.at('hist');more=w.at('more');avg=w.at('avg')[5]
    big=w.noise(1.3,3);mid=w.noise(5,5);fine=w.noise(26,5,.65);grit=w.noise(95,3)
    if src:
        b=w.n('ShaderNodeTexImage',image=src['base']);o=w.sep(b.outputs[0]);lum=m('ADD',m('MULTIPLY',o[0],.3),m('ADD',m('MULTIPLY',o[1],.59),m('MULTIPLY',o[2],.11)))
        detail=m('MINIMUM',m('MAXIMUM',m('POWER',m('DIVIDE',lum,avg),.6),.45),1.9);base=w.mix(tint[3],b.outputs[0],w.mix(1,tint[4],w.n('ShaderNodeCombineColor').outputs[0],'MULTIPLY'))
        cc=w.n('ShaderNodeCombineColor');[w.l.new(detail,cc.inputs[i]) for i in range(3)];base=w.mix(tint[3],b.outputs[0],w.mix(1,tint[4],cc.outputs[0],'MULTIPLY'))
        ms=w.n('ShaderNodeTexImage',image=src['ms']);old=w.st(m('DIVIDE',m('SUBTRACT',o[0],o[2]),m('ADD',o[0],.004)),.55,.8)
        nm=w.n('ShaderNodeNormalMap');nm.inputs[0].default_value=1;w.l.new(w.n('ShaderNodeTexImage',image=src['nm']).outputs[0],nm.inputs[1]);N0=nm.outputs[0]
        smooth=m('ADD',surf[1],m('MULTIPLY',m('SUBTRACT',ms.outputs[1],.45),.45))
    else:
        base=w.mix(1,tint[4],w.mix(mid,(.72,.72,.72),(1.25,1.25,1.25)),'MULTIPLY');old=w.st(m('ADD',fine,m('MULTIPLY',big,.5)),.78,.95);N0=None;smooth=surf[1]
    smooth=m('ADD',smooth,m('MULTIPLY',m('SUBTRACT',fine,.5),.28));metal=surf[0]
    # rust stays where water has stood, not everywhere
    ru=m('MULTIPLY',m('MULTIPLY',old,surf[2]),w.st(big,.42,.62),clamp=True);base=w.mix(ru,base,w.mix(fine,(.05,.018,.008),(.20,.075,.03)));metal=w.fm(ru,metal,.1);smooth=w.fm(ru,smooth,.12)
    # what the edges say: chipped back to bright metal
    ge=w.n('ShaderNodeNewGeometry');be=w.n('ShaderNodeBevel',samples=6);be.inputs[0].default_value=.028;d=w.n('ShaderNodeVectorMath',operation='DOT_PRODUCT');w.l.new(be.outputs[0],d.inputs[0]);w.l.new(ge.outputs['True Normal'] if False else ge.outputs['Normal'],d.inputs[1])
    e=w.st(m('SUBTRACT',1,d.outputs['Value']),.03,.22);e=m('MULTIPLY',m('MULTIPLY',e,surf[3]),w.st(m('ADD',mid,m('MULTIPLY',fine,.5)),.62,.86),clamp=True)
    base=w.mix(e,base,w.mix(.55,(.40,.385,.36),tint[4]));metal=m('MAXIMUM',metal,e);smooth=w.fm(e,smooth,.62)
    turned=None
    if not src:
        r=w.at('turn')[5];on=m('GREATER_THAN',r,.0005);ring=m('ADD',.5,m('MULTIPLY',.5,m('SINE',m('MULTIPLY',m('ADD',r,m('MULTIPLY',fine,.0025)),330))));kept=w.st(m('ADD',big,m('MULTIPLY',mid,.4)),.52,.80)
        turned=m('MULTIPLY',m('MULTIPLY',ring,on),kept)
        base=w.mix(turned,base,(.12,.118,.118));dirt=m('MULTIPLY',on,w.st(m('ADD',m('MULTIPLY',mid,.6),m('ADD',m('MULTIPLY',big,.55),m('MULTIPLY',fine,.55))),.86,1.02));base=w.mix(m('MULTIPLY',dirt,.8),base,(.045,.038,.034));smooth=w.fm(m('MULTIPLY',dirt,.8),smooth,.3)
        worn=m('MULTIPLY',on,w.st(m('ADD',r,m('MULTIPLY',mid,.5)),.62,.35));base=w.mix(m('MULTIPLY',worn,.55),base,(.42,.41,.395));smooth=w.fm(m('MULTIPLY',worn,.55),smooth,.80)
        rim=m('MULTIPLY',on,w.st(r,.70,.88));base=w.mix(m('MULTIPLY',rim,w.st(fine,.4,.62)),base,(.05,.045,.045))
    # scratches, two ways
    sc=None
    for rot,seed in(((.3,.7,.2),0),((1.2,-.5,.9),7)):
        mp=w.n('ShaderNodeMapping');mp.inputs['Rotation'].default_value=rot;mp.inputs['Scale'].default_value=(1.6,34,34);mp.inputs['Location'].default_value=(seed,seed,0);w.l.new(w.pos,mp.inputs[0])
        q=w.st(w.noise(1.0,2,.5,mp.outputs[0],.4),.70,.755);sc=q if sc is None else m('MAXIMUM',sc,q)
    sc=m('MULTIPLY',m('MULTIPLY',sc,more[0]),w.st(big,.35,.6),clamp=True);base=w.mix(m('MULTIPLY',sc,.6),base,(.30,.29,.275));smooth=w.fm(m('MULTIPLY',sc,.6),smooth,.6)
    # heat: straw, bronze, purple, blue, scale
    t=m('ADD',hist[1],m('MULTIPLY',m('SUBTRACT',w.noise(3.2,4),.5),.45));rp=w.n('ShaderNodeValToRGB');w.l.new(t,rp.inputs[0]);cr=rp.color_ramp
    for i,(p,c) in enumerate(((.15,(.20,.17,.11)),(.34,(.33,.20,.065)),(.48,(.24,.085,.04)),(.62,(.10,.045,.12)),(.76,(.04,.075,.17)),(.95,(.045,.04,.038)))):
        x=cr.elements[i] if i<2 else cr.elements.new(p);x.position=p;x.color=(*c,1)
    base=w.mix(m('MULTIPLY',w.st(m('MULTIPLY',hist[1],m('ADD',.6,mid)),.12,.45),.62),base,w.mix(.25,rp.outputs[0],base))
    ao=w.n('ShaderNodeAmbientOcclusion',samples=8);ao.inputs['Distance'].default_value=.22;occ=m('SUBTRACT',1,ao.outputs['AO'])
    # grease lives in the joints, soot above the fire, dust and grit on the boots
    gr=m('MULTIPLY',hist[2],w.st(m('ADD',m('MULTIPLY',occ,.7),mid),.42,.85),clamp=True);base=w.mix(m('MULTIPLY',gr,.8),base,(.010,.007,.004));smooth=w.fm(gr,smooth,.80);metal=w.fm(gr,metal,.35)
    so=m('MULTIPLY',hist[0],w.st(m('ADD',m('MULTIPLY',occ,.5),w.noise(2.3,5,.6)),.38,.72),clamp=True);base=w.mix(m('MULTIPLY',so,.92),base,(.006,.0055,.005));smooth=w.fm(so,smooth,.10);metal=w.fm(so,metal,.05)
    du=m('MULTIPLY',hist[3],w.st(m('ADD',m('MULTIPLY',occ,.55),m('ADD',m('MULTIPLY',mid,.7),m('MULTIPLY',grit,.35))),.55,.95),clamp=True);base=w.mix(m('MULTIPLY',du,.85),base,w.mix(grit,(.075,.062,.05),(.20,.175,.145)));smooth=w.fm(du,smooth,.10);metal=w.fm(du,metal,.05)
    base=w.mix(w.st(occ,.35,.95,0,.7),base,(.008,.006,.005))
    # glow: cracks in coal and lining, for the emission map
    vo=w.n('ShaderNodeTexVoronoi',feature='DISTANCE_TO_EDGE');vo.inputs['Scale'].default_value=11;ws=w.n('ShaderNodeVectorMath',operation='ADD');nz=w.n('ShaderNodeTexNoise');nz.inputs['Scale'].default_value=7;w.l.new(w.pos,nz.inputs['Vector']);sv=w.n('ShaderNodeVectorMath',operation='SCALE');sv.inputs[3].default_value=.16;w.l.new(nz.outputs[1],sv.inputs[0]);w.l.new(w.pos,ws.inputs[0]);w.l.new(sv.outputs[0],ws.inputs[1]);w.l.new(ws.outputs[0],vo.inputs[0])
    crack=w.st(vo.outputs[0],.11,.0);ash=w.st(w.noise(4,4),.52,.74)
    g=m('ADD',m('MULTIPLY',crack,m('ADD',.25,more[2])),m('MULTIPLY',ash,m('MULTIPLY',more[2],.75)));g=m('MULTIPLY',m('MULTIPLY',g,w.st(more[2],.0,.18)),m('ADD',.35,m('MULTIPLY',occ,.9)),clamp=True)
    gp=w.n('ShaderNodeValToRGB');w.l.new(g,gp.inputs[0])
    for i,(p,c) in enumerate(((0,(0,0,0)),(.25,(.16,.012,.0)),(.5,(.75,.12,.008)),(.75,(1,.38,.05)),(1,(1,.78,.32)))):
        x=gp.color_ramp.elements[i] if i<2 else gp.color_ramp.elements.new(p);x.position=p;x.color=(*c,1)
    base=w.mix(w.st(more[2],.2,.5,0,.0),base,(.012,.011,.011))
    # relief
    hgt=m('ADD',m('MULTIPLY',m('ADD',m('MULTIPLY',w.noise(38,3),.8),m('MULTIPLY',mid,1.4)),more[1]),m('ADD',m('MULTIPLY',sc,-.5),m('MULTIPLY',crack,m('MULTIPLY',more[2],-1.6))))
    if turned:hgt=m('ADD',hgt,m('MULTIPLY',turned,-.7))
    bu=w.n('ShaderNodeBump');bu.inputs['Strength'].default_value=.55;bu.inputs['Distance'].default_value=.012;w.l.new(hgt,bu.inputs['Height'])
    if N0:w.l.new(N0,bu.inputs['Normal'])
    comb=w.n('ShaderNodeCombineColor');w.set(comb.inputs[0],m('MAXIMUM',metal,0,clamp=True));w.set(comb.inputs[1],m('MAXIMUM',smooth,.04,clamp=True));w.l.new(ao.outputs['AO'],comb.inputs[2])
    em=w.n('ShaderNodeEmission');out=w.n('ShaderNodeOutputMaterial');bs=w.n('ShaderNodeBsdfPrincipled');w.l.new(bu.outputs[0],bs.inputs['Normal']);w.l.new(base,bs.inputs['Base Color']);w.l.new(comb.outputs[0],w.n('ShaderNodeSeparateColor').inputs[0])
    return w,dict(base=base,ms=comb.outputs[0],glow=gp.outputs[0],nm=bs),em,out
work={}
for i,mm in enumerate(mats):
    me.materials[i].name=mm;work[mm]=paint(me.materials[i],maps[mm])
work['ColossusForge']=paint(new['Forge']);work['ColossusCoals']=paint(new['Coals'])
S.render.engine='CYCLES';pr=bpy.context.preferences.addons['cycles'].preferences;pr.compute_device_type='HIP';pr.get_devices()
for d in pr.devices:d.use=d.type=='HIP' and '9070' in d.name
S.cycles.device='GPU';S.render.bake.margin=6;S.render.bake.use_clear=True
def bake(obj,ids,what,size,samples,kind='EMIT'):
    S.cycles.samples=samples;im={}
    for k in ids:
        w,o,em,out=work[k];key='ColossusForge' if k=='ColossusCoals' else k
        if key not in im:im[key]=bpy.data.images.new(f'{key}_{what}',size,size,float_buffer=True);im[key].colorspace_settings.name='Non-Color' if what!='base' else 'Linear Rec.709'
        tn=w.n('ShaderNodeTexImage',image=im[key]);w.t.nodes.active=tn;tn.select=True
        if kind=='EMIT':w.l.new(o[what],em.inputs[0]);w.l.new(em.outputs[0],out.inputs[0])
        else:w.l.new(o['nm'].outputs[0],out.inputs[0])
    if obj==kit:
        t=new['Slag'].node_tree;x=t.nodes.new('ShaderNodeTexImage');x.image=bpy.data.images.new('junk',16,16);t.nodes.active=x
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.object.bake(type=kind,margin=6)
    return {k:pixels(i) for k,i in im.items()}
def save(name,arr,srgb,alpha=False,q=93):
    h,w_=arr.shape[:2];i=bpy.data.images.new(name,w_,h,alpha=True,float_buffer=False);i.colorspace_settings.name='sRGB' if srgb else 'Non-Color'
    if srgb:arr=arr.copy();c=np.clip(arr[:,:,:3],0,1);arr[:,:,:3]=np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)
    if not alpha:arr=arr.copy();arr[:,:,3]=1
    i.alpha_mode='CHANNEL_PACKED';i.pixels.foreach_set(arr.astype('f').ravel());i.filepath_raw=os.path.join(OUT,name);i.file_format='PNG' if name.endswith('png') else 'JPEG';S.render.image_settings.quality=q;i.save(quality=q)
    print('SAVED',name)
if not SHAPE:
    for obj,ids in((body,mats),(kit,['ColossusForge','ColossusCoals'])):
        r=bake(obj,ids,'base',SIZE,12)
        for k,v in r.items():save(k+'_BaseColor.jpg',v,True)
        r=bake(obj,ids,'ms',SIZE//2,24)
        for k,v in r.items():
            q=np.ones_like(v);q[:,:,0]=q[:,:,1]=q[:,:,2]=v[:,:,0];q[:,:,3]=v[:,:,1];save(k+'_MetallicSmoothness.png',q,False,True)
            q=np.ones_like(v);q[:,:,:3]=np.clip(v[:,:,2:3]*1.02,0,1)
            if obj==kit:save(k+'_Occlusion.jpg',q,False)
        r=bake(obj,ids,'nm',SIZE,4,'NORMAL')
        for k,v in r.items():save(k+'_Normal.jpg',v,False)
        if obj==kit:
            for k,v in bake(obj,ids,'glow',SIZE//2,12).items():save(k+'_Emission.jpg',v,True)
# ---- One body again ----
for k in list(work)+['ColossusSlag']:
    w=W(bpy.data.materials[k]);bs=w.n('ShaderNodeBsdfPrincipled');o=w.n('ShaderNodeOutputMaterial');w.l.new(bs.outputs[0],o.inputs[0])
    if k=='ColossusSlag' or SHAPE:
        if SHAPE:
            v=w.n('ShaderNodeAttribute',attribute_name='tint');g=w.n('ShaderNodeGamma');g.inputs[1].default_value=.6;w.l.new(v.outputs[0],g.inputs[0]);w.l.new(g.outputs[0],bs.inputs[0]);bs.inputs['Metallic'].default_value=.4;bs.inputs['Roughness'].default_value=.45
        if k=='ColossusSlag':bs.inputs['Emission Color'].default_value=(1,.3,.04,1);bs.inputs['Emission Strength'].default_value=2
        continue
    key='ColossusForge' if k=='ColossusCoals' else k
    def tx(f,data):i=w.n('ShaderNodeTexImage',image=bpy.data.images.load(f,check_existing=True));i.image.colorspace_settings.name='Non-Color' if data else 'sRGB';return i
    w.l.new(tx(os.path.join(OUT,key+'_BaseColor.jpg'),0).outputs[0],bs.inputs[0]);x=tx(os.path.join(OUT,key+'_MetallicSmoothness.png'),1);w.l.new(x.outputs[0],bs.inputs['Metallic']);w.l.new(w.m('SUBTRACT',1,x.outputs[1]),bs.inputs['Roughness'])
    nn=w.n('ShaderNodeNormalMap');w.l.new(tx(os.path.join(OUT,key+'_Normal.jpg'),1).outputs[0],nn.inputs[1]);w.l.new(nn.outputs[0],bs.inputs['Normal'])
    f=os.path.join(OUT if key=='ColossusForge' else TEX,key+'_Emission.jpg');w.l.new(tx(f,0).outputs[0],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=2.2 if k=='ColossusCoals' else (.0 if key=='ColossusForge' else .6)
if not SHAPE:
    for m_ in(me,km):
        for k in('tint','surf','hist','more','avg','turn'):
            if k in m_.attributes:m_.attributes.remove(m_.attributes[k])
bpy.ops.object.select_all(action='DESELECT');kit.select_set(True);body.select_set(True);bpy.context.view_layer.objects.active=body
bpy.ops.object.join()
arm.data.pose_position='POSE';bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'ColossusForged.blend'),compress=True)
print('DONE',len(body.data.polygons),[m.name for m in body.data.materials],len(arm.data.bones))
