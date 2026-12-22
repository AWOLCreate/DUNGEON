# Forward and two-bone inverse kinematics for the Iron Colossus rig, outside Blender's own evaluation: fast and exact.
import json
import numpy as np
from mathutils import Matrix, Quaternion, Vector

class Rig:
    def __init__(self, arm):
        self.names=[b.name for b in arm.data.bones]          # parents come first
        order=[];seen=set()
        def add(b):
            if b.name in seen:return
            if b.parent:add(b.parent)
            seen.add(b.name);order.append(b.name)
        for b in arm.data.bones:add(b)
        self.names=order
        self.parent={b.name:(b.parent.name if b.parent else None) for b in arm.data.bones}
        self.rest={b.name:b.matrix_local.copy() for b in arm.data.bones}
        self.rel={n:(self.rest[self.parent[n]].inverted()@self.rest[n] if self.parent[n] else self.rest[n]) for n in self.names}
        self.length={b.name:b.length for b in arm.data.bones}
    def world(self,pose):
        """pose: name -> (Quaternion, Vector). Returns name -> 4x4 in armature space."""
        m={}
        for n in self.names:
            q,p=pose.get(n,(Quaternion(),Vector()))
            local=Matrix.Translation(p)@q.to_matrix().to_4x4()
            m[n]=(m[self.parent[n]] if self.parent[n] else Matrix())@self.rel[n]@local
        return m
    def local(self,world,n):
        base=(world[self.parent[n]] if self.parent[n] else Matrix())@self.rel[n]
        l=base.inverted()@world[n]
        return l.to_quaternion(),l.to_translation()
    def reach(self,pose,upper,lower,end,target,keep=True):
        """Bends upper and lower so that the end bone keeps the world matrix 'target'. The elbow stays on its own side."""
        w=self.world(pose)
        a=w[upper].to_translation();e=w[lower].to_translation();h=w[end].to_translation();t=target.to_translation()
        l1=(e-a).length;l2=(h-e).length
        d=t-a;D=min(d.length,(l1+l2)*.9995);D=max(D,abs(l1-l2)*1.001+1e-4);dn=d.normalized()
        bend=(e-a)-dn*(e-a).dot(dn)
        if bend.length<1e-4:bend=w[upper].to_3x3()@Vector((0,0,1));bend-=dn*bend.dot(dn)
        bend.normalize()
        x=(l1*l1-l2*l2+D*D)/(2*D);y=max(0,l1*l1-x*x)**.5
        e2=a+dn*x+bend*y;t2=a+dn*D
        turn=(e-a).rotation_difference(e2-a)
        wu=Matrix.Translation(a)@(turn@w[upper].to_quaternion()).to_matrix().to_4x4()
        w2=dict(w);w2[upper]=wu
        q,_=self.local(w2,upper);pose[upper]=(q,pose.get(upper,(None,Vector()))[1])
        w=self.world(pose)
        e3=w[lower].to_translation();h3=w[end].to_translation()
        turn=(h3-e3).rotation_difference(t2-e3)
        w[lower]=Matrix.Translation(e3)@(turn@w[lower].to_quaternion()).to_matrix().to_4x4()
        q,_=self.local(w,lower);pose[lower]=(q,pose.get(lower,(None,Vector()))[1])
        w=self.world(pose)
        if keep:
            p=w[end].to_translation();w[end]=Matrix.Translation(p)@target.to_quaternion().to_matrix().to_4x4()
            q,_=self.local(w,end);pose[end]=(q,pose.get(end,(None,Vector()))[1])
        return (t-t2).length

def load(path):
    book=json.load(open(path,encoding='utf-8'));out={}
    for name,c in book['clips'].items():
        keys=[]
        for k in c['keys']:
            keys.append((k['frame'],{b:(Quaternion(v[:4]),Vector(v[4:7]) if len(v)>4 else Vector()) for b,v in k['bones'].items()}))
        out[name]=dict(frames=c['frames'],loop=c.get('loop',False),root=c['root'],socket=c.get('socket'),keys=keys,
                       marks={k['frame']:k['pose'] for k in c['keys'] if k.get('pose')})
    return out

def mix(a,b,u):
    out={}
    for n in set(a)|set(b):
        qa,pa=a.get(n,(Quaternion(),Vector()));qb,pb=b.get(n,(Quaternion(),Vector()))
        qb=qb.copy()
        if qa.dot(qb)<0:qb.negate()
        out[n]=(qa.slerp(qb,u),pa.lerp(pb,u))
    return out

def sample(clip,f):
    ks=clip['keys']
    if clip['loop'] and f>=ks[-1][0]:
        a,b=ks[-1],(clip['frames'],ks[0][1])
        if b[0]<=a[0]:return dict(b[1])
        return mix(a[1],b[1],(f-a[0])/(b[0]-a[0]))
    if f<=ks[0][0]:return dict(ks[0][1])
    for a,b in zip(ks,ks[1:]):
        if f<=b[0]:return mix(a[1],b[1],(f-a[0])/(b[0]-a[0]))
    return dict(ks[-1][1])

def curve(kind,u,seconds):
    u=max(0,min(1,u))
    if kind=='ease':return u*u*(3-2*u)
    if kind=='brake':return 1-(1-u)**2
    up={'burn':.1,'burst':.08}[kind]/seconds;down=(.10/seconds) if kind=='burst' else 0
    area=1-up/2-down/2
    if u<up:return u*u/(2*up)/area
    if u<=1-down:return (up/2+u-up)/area
    r=1-u;return 1-r*r/(2*down)/area
def root(clip,t):
    """forward, right (metres in game scale) and yaw at t seconds."""
    f=r=y=0
    for s in clip['root']:
        a,b=s.get('from',s.get('start')),s.get('to',s.get('end'))
        u=curve(s.get('curve','ease'),(t-a)/(b-a),b-a)
        f+=s.get('forward',0)*u;r+=s.get('right',0)*u;y+=s.get('yaw',0)*u
    return f,r,y
