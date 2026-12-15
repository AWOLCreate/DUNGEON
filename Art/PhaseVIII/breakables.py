"""Breakable props: a crate, a barrel, an urn and a jar, each made of the pieces it breaks into.

Built the way the room kit is (Art/PhaseVI/kit.py): low, hewn shapes with flat colours. Every prop is modelled as its
own pieces first (planks, staves, hoops, lid boards, pottery shards with jagged shared edges), so the whole prop and
its broken pieces are exactly the same geometry. Each FBX holds "Whole" (origin at the foot) and P00, P01, ... (each
with its origin at its own centre, ready to be thrown by physics).
Run:  blender -b -P Art/PhaseVIII/breakables.py -- Breakables
"""
import os,random
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
random.seed(1215)
R=random.uniform
out=os.path.abspath(os.path.join(here,'../../Assets/Models/Breakables'))
os.makedirs(out,exist_ok=True)
plank=mat('Plank','8a6142')
board=mat('Board','6e4a32')
iron=mat('Iron','3c3d46')
clay=mat('Clay','b2643f')
glaze=mat('Glaze','2f6f86')
pale=mat('Slip','d9c39a')
pieces=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0,tag='Cut'):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)
    verts=[V((x,y,z))+q@V((a*w*.5,b*d*.5,c*h*.5)) for c in (-1,1) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo(tag,verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def keep(o):
    parts.remove(o);pieces.append(o);return o
def plank_split(x,y,z,w,d,h,m,rot=0,along='x'):
    # A board that snaps somewhere along its length: two pieces with a slanted, splintered break between them.
    L=w if along=='x' else h
    cut=R(.35,.65);gap=.006
    a=L*cut-gap;bL=L*(1-cut)-gap
    if along=='x':
        keep(box(x-L/2+a/2,y,z,a,d,h,m,0,rot) if rot==0 else box(x+(-L/2+a/2)*cos(rot),y+(-L/2+a/2)*sin(rot),z,a,d,h,m,0,rot))
        keep(box(x+L/2-bL/2,y,z,bL,d,h,m,0,rot) if rot==0 else box(x+(L/2-bL/2)*cos(rot),y+(L/2-bL/2)*sin(rot),z,bL,d,h,m,0,rot))
    else:
        keep(box(x,y,z-L/2+a/2,w,d,a,m,0,rot));keep(box(x,y,z+L/2-bL/2,w,d,bL,m,0,rot))
def shell(profile,cols,bands,m,thick,rough=.06,twist=0,band_mats=None):
    # A surface of revolution cut into shards. Boundaries wander, and neighbours share them exactly.
    zs=[p[0] for p in profile]
    def radius(z):
        for (z0,r0),(z1,r1) in zip(profile,profile[1:]):
            if z0<=z<=z1:return r0+(r1-r0)*(z-z0)/max(1e-6,z1-z0)
        return profile[-1][1]
    lo,hi=zs[0],zs[-1]
    seeds=[[R(-1,1) for _ in range(9)] for _ in range(cols+bands+4)]
    def wob(k,t):  # a smooth wander along a boundary
        s=seeds[k];return sum(s[i]*sin((i+1)*t*pi+s[i+4]) for i in range(3))/3
    def zb(j,a):
        if j==0:return lo
        if j==bands:return hi
        return lo+(hi-lo)*(j+rough*1.6*wob(cols+j,a/(2*pi)*4))/bands
    def ab(c,z):
        return (c+rough*2.2*wob(c%cols,(z-lo)/(hi-lo)*2))*2*pi/cols+twist*(z-lo)
    n=4
    for j in range(bands):
        for c in range(cols):
            outer=[];inner=[]
            for v in range(n+1):
                for u in range(n+1):
                    t=u/n;s=v/n
                    a0=ab(c,lo+(hi-lo)*(j+s)/bands);a1=ab(c+1,lo+(hi-lo)*(j+s)/bands)
                    a=a0+(a1-a0)*t
                    z=zb(j,a)+(zb(j+1,a)-zb(j,a))*s
                    r=radius(z)
                    outer.append(V((r*cos(a),r*sin(a),z)))
                    inner.append(V(((r-thick)*cos(a),(r-thick)*sin(a),z)))
            verts=outer+inner;N=(n+1)**2
            idx=lambda u,v:v*(n+1)+u
            faces=[]
            for v in range(n):
                for u in range(n):
                    faces.append((idx(u,v),idx(u+1,v),idx(u+1,v+1),idx(u,v+1)))
                    faces.append((N+idx(u,v+1),N+idx(u+1,v+1),N+idx(u+1,v),N+idx(u,v)))
            for u in range(n):  # rims, bottom and top
                faces.append((idx(u+1,0),idx(u,0),N+idx(u,0),N+idx(u+1,0)))
                faces.append((idx(u,n),idx(u+1,n),N+idx(u+1,n),N+idx(u,n)))
            for v in range(n):  # the two side edges
                faces.append((idx(0,v),idx(0,v+1),N+idx(0,v+1),N+idx(0,v)))
                faces.append((idx(n,v+1),idx(n,v),N+idx(n,v),N+idx(n,v+1)))
            mm=band_mats[j] if band_mats else m
            keep(geo('Shard',[tuple(p) for p in verts],faces,mm))
def disc(z,r,m,cuts=3,h=.04):
    # A round lid or base cut into boards (straight chords), each its own piece.
    edges=[-r+2*r*(i+R(.3,.7))/cuts if 0<i<cuts else (-r if i==0 else r) for i in range(cuts+1)]
    for x0,x1 in zip(edges,edges[1:]):
        pts=[]
        for k in range(9):
            x=x0+(x1-x0)*k/8;y=(max(0,r*r-x*x))**.5;pts.append((x,y))
        top=[(x,y) for x,y in pts]+[(x,-y) for x,y in reversed(pts)]
        verts=[(x,y,z-h/2) for x,y in top]+[(x,y,z+h/2) for x,y in top]
        k=len(top)
        faces=[list(reversed(range(k))),list(range(k,2*k))]+[(i,(i+1)%k,k+(i+1)%k,k+i) for i in range(k)]
        keep(geo('Lid',verts,faces,m))
def hoop(z,profile_r,m,arcs=2,h=.05,t=.014):
    cut=[i*2*pi/arcs+R(-.3,.3) for i in range(arcs)]+[2*pi]
    cut[0]=R(0,.4);cut[-1]=cut[0]+2*pi
    for a0,a1 in zip(cut,cut[1:]):
        steps=10;verts=[];faces=[]
        for i in range(steps+1):
            a=a0+(a1-a0)*i/steps-.02*(i==steps)+.02*(i==0)
            for rr,zz in [(profile_r+t,z-h/2),(profile_r+t,z+h/2),(profile_r,z+h/2),(profile_r,z-h/2)]:
                verts.append((rr*cos(a),rr*sin(a),zz))
            if i:
                o=4*i
                for k in range(4):faces.append((o-4+k,o-4+(k+1)%4,o+(k+1)%4,o+k))
        faces+= [(3,2,1,0),(len(verts)-4,len(verts)-3,len(verts)-2,len(verts)-1)]
        keep(geo('Hoop',verts,faces,m))
def staves(profile,count,m,thick=.035):
    # Barrel staves: the bulging shell split straight down, one board each, with hairline gaps.
    shell(profile,count,1,m,thick,rough=0)
def export(label):
    # Whole = a joined copy of every piece; pieces keep their own centres.
    import bmesh
    for o in pieces:
        select(o);b.ops.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS')
        o.data.validate()
    copies=[]
    for o in pieces:
        c=o.copy();c.data=o.data.copy();sc.collection.objects.link(c);copies.append(c)
    select(copies[0])
    for c in copies:c.select_set(True)
    b.ops.object.join();whole=b.context.object
    whole.name='Whole';whole.data.name=label+'Whole'
    sc.cursor.location=(0,0,0);select(whole);b.ops.object.origin_set(type='ORIGIN_CURSOR')
    for i,o in enumerate(pieces):o.name='P%02d'%i;o.data.name=label+'P%02d'%i
    for o in [whole]+pieces:
        select(o)
        b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
        b.ops.mesh.normals_make_consistent(inside=False)
        b.ops.mesh.quads_convert_to_tris(quad_method="BEAUTY",ngon_method="BEAUTY")
        b.ops.uv.cube_project(cube_size=1)
        b.ops.object.mode_set(mode='OBJECT')
        for f in o.data.polygons:f.use_smooth=False
    b.ops.object.select_all(action='DESELECT')
    for o in [whole]+pieces:o.select_set(True)
    b.ops.export_scene.fbx(filepath=out+'/'+label+'.fbx',use_selection=True,object_types={'MESH'},bake_space_transform=True,
        add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
    print('BREAKABLE',label,len(pieces),'pieces')
    # Move this prop aside for the review render, then start the next.
    shift=V((len(done_labels)*1.6,0,0));done_labels.append(label)
    for o in [whole]+pieces:o.location+=shift
    for o in pieces:o.hide_render=True
    for o in [whole]+pieces:o.name=label+'_'+o.name
    pieces.clear()
done_labels=[]
# ---- Crate: plank sides on four corner posts, a plank lid, a diagonal brace on two faces.
S=.78;T=.045
for side in range(4):
    rot=side*pi/2
    for k in range(3):
        z=.06+(k+.5)*(S-.12)/3
        cx,cy=(S/2-T/2)*cos(rot+pi/2),(S/2-T/2)*sin(rot+pi/2)
        plank_split(cx,cy,z,S-.1,T,(S-.12)/3-.012,plank,rot)
for k in range(3):
    keep(box((k-1)*(S-.04)/3,0,S-.02,(S-.04)/3-.01,S-.04,T,board))
for a in range(4):
    keep(box((S/2-.03)*(1 if a%3==0 else -1),(S/2-.03)*(1 if a<2 else -1),S/2,.06,.06,S,board))
for side in (0,2):
    rot=side*pi/2;cx,cy=(S/2+.012)*cos(rot+pi/2),(S/2+.012)*sin(rot+pi/2)
    keep(box(cx,cy,S/2,S*1.18,.03,.07,board,.82*(1 if side==0 else -1),rot))
export('Crate')
# ---- Barrel: bulging staves, two iron hoops that spring apart, a lid of three boards.
prof=[(0,.29),(.2,.335),(.45,.355),(.7,.335),(.9,.29)]
staves(prof,13,plank)
for z in (.17,.73):hoop(z,.338 if z<.5 else .338,iron,2)
disc(.86,.27,board,3)
export('Barrel')
# ---- Urn: a tall fired pot with a pale band and a blue glazed shoulder; breaks into a scatter of shards.
prof=[(0,.15),(.05,.2),(.3,.3),(.52,.31),(.7,.24),(.82,.14),(.9,.12),(.96,.16)]
shell(prof,7,4,clay,.03,band_mats=[clay,pale,glaze,clay])
disc(.015,.15,clay,2,.03)
export('Urn')
# ---- Jar: a small squat storage jar, fewer and smaller shards.
prof=[(0,.1),(.04,.15),(.18,.2),(.32,.18),(.4,.1),(.45,.11)]
shell(prof,5,3,clay,.022,band_mats=[clay,glaze,clay])
disc(.012,.1,clay,2,.024)
export('Jar')
b.ops.wm.save_as_mainfile(filepath=here+'/Breakables.blend')
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=6
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(2.4,-6,3.2);obj.rotation_euler=(V((2.4,0,.4))-obj.location).to_track_quat('-Z','Y').to_euler()
sc.render.resolution_x=1100;sc.render.resolution_y=500;sc.render.filepath=here+'/Breakables.png'
b.ops.render.render(write_still=True)
