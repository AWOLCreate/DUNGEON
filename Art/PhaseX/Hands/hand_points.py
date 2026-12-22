# The points of the body's hands in the arms' own space.   blender -b -P hand_points.py -- <DungeonMotion.fbx> <out dir>
import sys
SRC=sys.argv[sys.argv.index('--')+1];OUT=sys.argv[sys.argv.index('--')+2]
OUT_=OUT;sys.argv=[sys.argv[0],"--","x"]
import bpy,sys,math,json,os
import numpy as np
from mathutils import Vector,Matrix
sys.path.insert(0,'C:/Users/Titan/Documents/Dungeon/Art/FirstPerson')
OUT=sys.argv[sys.argv.index('--')+1]
def names(third):
    if third: return dict(hand='RightHand',fore='RightLowerArm',f=lambda d,i:f'Right{d}{i}')
    return dict(hand='RightHand',fore='RightLowerArm',f=lambda d,i:'Right'+d+{1:'Proximal',2:'Intermediate',3:'Distal'}[i])
def load(path,third):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    A=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
    ms=[o for o in bpy.data.objects if o.type=='MESH'];M=max(ms,key=lambda o:len(o.data.vertices))
    A.data.pose_position='REST';bpy.context.view_layer.update()
    n=names(third);bones={b.name:b for b in A.data.bones}
    if n['f']('Index',1) not in bones: n['f']=(lambda d,i:'Right'+d+{1:'Proximal',2:'Intermediate',3:'Distal'}[i]) if third else n['f']
    J=lambda b:A.matrix_world@bones[b].head_local
    w=J(n['hand']);e=J(n['fore'])
    k={d:[J(n['f'](d,i)) for i in (1,2,3)] for d in ('Thumb','Index','Middle','Ring','Little')}
    V=np.array([M.matrix_world@v.co for v in M.data.vertices])
    gi={g.index:g.name for g in M.vertex_groups}
    own=[];arm=[]
    for v in M.data.vertices:
        s=0;a=0
        for g in v.groups:
            nm=gi[g.group]
            if nm.startswith('Right') and any(x in nm for x in('Hand','Thumb','Index','Middle','Ring','Little')): s+=g.weight
            if nm.startswith('Right') and any(x in nm for x in('LowerArm','Forearm','WristHelp')): a+=g.weight
        own.append(s);arm.append(s+a)
    return M,V,np.array(own),np.array(arm),w,e,k
def frame(w,k):
    y=(k['Middle'][0]-w).normalized();x=(k['Index'][0]-k['Little'][0]);x=(x-y*x.dot(y)).normalized();z=x.cross(y);return x,y,z
def do(path,third,tag):
    M,V,own,arm,w,e,k=load(path,third)
    x,y,z=frame(w,k)
    R=np.array([x,y,z]);P=(V-np.array(w))@R.T
    # keep the hand and part of the forearm
    L=(k['Middle'][0]-w).length
    tris=0;handtris=0;keep=[]
    for f in M.data.polygons:
        if all(arm[i]>.5 for i in f.vertices) and min(P[i][1] for i in f.vertices)>-1.6*L: keep.append(tuple(f.vertices))
        if all(own[i]>.5 for i in f.vertices): handtris+=len(f.vertices)-2
    H=own>.5
    # tips
    def loc(p): return np.array(p-w)@R.T
    r={'hand_tris':handtris}
    fingers={}
    for d in k:
        base=loc(k[d][0]);dirv=loc(k[d][2])-loc(k[d][1]);dirv/=np.linalg.norm(dirv)
        c=loc(k[d][2]);sel=[i for i in np.where(H)[0] if np.linalg.norm(np.cross(P[i]-c,dirv))<.35*L*.5 and (P[i]-c)@dirv>-.02*L]
        tip=max(((P[i]-c)@dirv for i in sel),default=0)
        ln=np.linalg.norm(loc(k[d][1])-base)+np.linalg.norm(c-loc(k[d][1]))+tip
        # width at the middle bone's middle
        m=(loc(k[d][1])+c)/2;ax=(c-loc(k[d][1]));ax/=np.linalg.norm(ax)
        near=[P[i]-m for i in np.where(H)[0] if abs((P[i]-m)@ax)<.05*L and np.linalg.norm(P[i]-m)<.32*L]
        wd=0
        if near:
            q=np.array(near);q=q-np.outer(q@ax,ax);side=np.cross(ax,[0,0,1]);side/=np.linalg.norm(side);wd=np.ptp(q@side)
        fingers[d]=(ln*1000,wd*1000)
    r['fingers_len_width_mm']={d:[round(a,1) for a in v] for d,v in fingers.items()}
    r['hand_length_mm']=round((L+fingers['Middle'][0]/1000)*1000,1);r['palm_mm']=round(L*1000,1)
    pal=P[(H)&(np.abs(P[:,1]-.8*L)<.06*L)&(np.abs(P[:,2])<.6*L)];nt=pal[pal[:,0]>-1*L]
    r['palm_width_mm']=round(float(np.ptp(nt[:,0]))*1000,1);r['palm_thick_mm']=round(float(np.ptp(nt[:,2]))*1000,1)
    wr=P[(arm>.5)&(np.abs(P[:,1])<.06*L)];r['wrist_w_t_mm']=[round(float(np.ptp(wr[:,0]))*1000,1),round(float(np.ptp(wr[:,2]))*1000,1)]
    r['forearm_len_mm']=round((w-e).length*1000,1)
    print('RES',tag,json.dumps(r,default=float))
    used=sorted({i for f in keep for i in f});ix={a:b for b,a in enumerate(used)}
    s=1/r['hand_length_mm']*1000*.19   # both drawn at the same hand length
    return [tuple(P[i]*s) for i in used],[tuple(ix[i] for i in f) for f in keep],r

A_=[]
for side in ('Right','Left'):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=SRC)
    A=[o for o in bpy.data.objects if o.type=='ARMATURE'][0];M=max([o for o in bpy.data.objects if o.type=='MESH'],key=lambda o:len(o.data.vertices))
    A.data.pose_position='REST';bpy.context.view_layer.update()
    J=lambda b:np.array(A.matrix_world@A.data.bones[b].head_local)
    E=lambda b:np.array(A.matrix_world@A.data.bones[b].tail_local)
    w=J(side+'Hand');k={d:[J(side+d+str(i)) for i in(1,2,3)]+[E(side+d+'3')] for d in('Thumb','Index','Middle','Ring','Little')}
    y=k['Middle'][0]-w;y/=np.linalg.norm(y);x=k['Little'][0]-k['Index'][0];x-=y*(x@y);x/=np.linalg.norm(x);b=np.cross(y,x)*(1 if side=='Right' else -1)
    R=np.array([x,b,y]);V=np.array([M.matrix_world@v.co for v in M.data.vertices]);P=(V-w)@R.T*500   # game millimetres: +x little, +y back, +z fingers
    gi={g.index:g.name for g in M.vertex_groups};names=sorted(gi.values());W=np.zeros((len(V),len(names)))
    for v in M.data.vertices:
        for g in v.groups: W[v.index,names.index(gi[g.group])]=g.weight
    jo={d:((np.array(q)-w)@R.T*500) for d,q in k.items()}
    for b_ in('LowerArm','UpperArm'):jo[b_]=((J(side+b_)-w)@R.T*500)[None]
    print('J',side,{d:np.round(q,0).tolist() for d,q in jo.items()})
    c,t=jo['Little'][2],jo['Little'][3];
    if side=='Right' or True:
        dom=np.array([names[i] for i in W.argmax(1)]);sel=np.where(dom==side+'Little3')[0]
        ax=c-jo['Little'][1];ax/=np.linalg.norm(ax)
        for i in sel:
            q=P[i]-c;a=q@ax;print('L3',side,i,'along',round(a,1),'off',round(float(np.linalg.norm(q-a*ax)),1),np.round(P[i],1).tolist())
    F=[list(f.vertices) for f in M.data.polygons]
    np.savez(OUT_+'/body_'+side+'.npz',P=P,W=W,names=np.array(names),F=np.array([f+[f[-1]]*(4-len(f)) for f in F]),**{'j_'+d:q for d,q in jo.items()})
