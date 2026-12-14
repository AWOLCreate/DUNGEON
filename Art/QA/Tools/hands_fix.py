"""QA-009: closes the fist and the sword grips in every pose bank, and nothing else.

  blender -b <bind .blend> --python hands_fix.py -- <out dir> <bank.bytes> [<bank.bytes> ...] [Boxing=a,b,c,d,e] [Grip=..] [Support=..]

Why it can be done after the fact: the bank scripts (Art/PhaseVII/performance.py, Art/PhaseVIII/rush.py, context.py)
store each finger joint relative to its parent, and build it from a five-number hand shape only. So a finger joint's
stored rotation is one constant per (shape, side, digit, joint), whatever the arm is doing. This tool recomputes those
constants with the scripts' own formula, finds every stored value that equals an old constant, and writes the new one.
Body, arm, hand and root data are copied through byte for byte. Values that match no known shape are left alone and counted.

The old fist flexed the three joints to 53/118/150 degrees (cumulative). A closed hand needs roughly 80/170/240, so the
fingertips stopped well short of the palm: an open claw in every punch, and fingers standing off the hilt.
"""
import bpy, sys, os, struct
from mathutils import Quaternion as Q
from math import radians
args=sys.argv[sys.argv.index('--')+1:]
out=args[0]
banks=[a for a in args[1:] if '=' not in a]
B=bpy.data.objects['DUNGEON_Humanoid'].data.bones
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
OLD={
'Open':(4,9,14,1,0),'Rest':(5,12,17,2,5),'Loose':(47,91,128,3,26),
'Boxing':(53,118,150,1,42),'Grip':(51,105,132,1,37),'Support':(42,90,112,1,31),
'Defend':(16,27,37,0,14),'Parry':(32,54,70,2,21),'Pickup':(28,69,106,4,30),
'Carry':(48,98,122,1,41),'Interact':(21,42,66,3,16)}
NEW=dict(OLD)
NEW.update({'Boxing':(80,170,238,1,50),'Grip':(72,152,208,1,44),'Support':(64,138,190,1,38)})
for a in args[1:]:
    if '=' in a:
        k,v=a.split('=');NEW[k]=tuple(float(n) for n in v.split(','))
digits=['Index','Middle','Ring','Little','Thumb']
def finger(table,style,digit,j,s):
    # Armature-space rotation of the joint relative to the hand, exactly as the bank scripts build it.
    curl=table[style]
    if digit=='Thumb':
        return z(-s*curl[4]*(.61,.13,0)[j-1])@x(curl[4]*(-.11,1.39,2.1)[j-1])@y(s*curl[4]*(.54,.88,.53)[j-1])
    bend=curl[j-1]+curl[3]*(digits.index(digit)-1)
    gather={'Index':12,'Middle':4,'Ring':-4,'Little':-16}[digit]
    if style=='Boxing' and digit=='Index' and j==1:bend-=4
    if style in ('Open','Rest'):return y(s*bend)
    return z(-s*gather*min(.16,bend/510))@y(s*bend)
def basis(table,style,side,s,digit,j):
    n=side+digit+str(j)
    rot=B[n].matrix_local.to_quaternion()
    parent=finger(table,style,digit,j-1,s) if j>1 else Q()
    pose=rot.inverted()@parent.inverted()@finger(table,style,digit,j,s)@rot
    # What the scripts write: the joint's full local rotation, parent rest to own rest to pose.
    return B[n].parent.matrix_local.to_quaternion().inverted()@rot@pose
def unity(q):return (q.x,-q.y,-q.z,q.w)
# bone -> list of (style, old stored value, new stored value)
table={}
for side,s in (('Left',1),('Right',-1)):
    for digit in digits:
        for j in (1,2,3):
            n=side+digit+str(j)
            table[n]=[(st,unity(basis(OLD,st,side,s,digit,j)),unity(basis(NEW,st,side,s,digit,j))) for st in OLD]
def dot(a,b):return sum(p*q for p,q in zip(a,b))
os.makedirs(out,exist_ok=True)
for path in banks:
    data=open(path,'rb').read()
    buf=bytearray(data)
    pos=0
    def take(fmt):
        global pos
        v=struct.unpack_from('<'+fmt,data,pos);pos+=struct.calcsize('<'+fmt);return v
    def text():
        global pos
        n=data[pos];pos+=1;v=data[pos:pos+n].decode();pos+=n;return v
    version,bones,clips=take('iii')
    names=[text() for _ in range(bones)]
    stat={};unknown=0;changed=0;total=0;worst=0
    for c in range(clips):
        clip=text()
        frames,stride,stance=take('iff')
        last={}
        for f in range(frames+1):
            pos+=12
            for bi,n in enumerate(names):
                at=pos;q=take('ffff')
                if n not in table:continue
                total+=1
                best=max(table[n],key=lambda e:abs(dot(e[1],q)))
                d=abs(dot(best[1],q))
                if d<0.9999:           # more than about 1.6 degrees from every known shape
                    unknown+=1;worst=max(worst,1-d);continue
                stat[best[0]]=stat.get(best[0],0)+1
                new=best[2]
                if best[1]==new or OLD[best[0]]==NEW[best[0]]:
                    continue
                # Keep the sign continuous with what was there, as the scripts do with make_compatible.
                ref=last.get(n,q)
                if dot(new,ref)<0:new=tuple(-v for v in new)
                last[n]=new
                struct.pack_into('<ffff',buf,at,*new);changed+=1
    assert pos==len(data),(pos,len(data))
    name=os.path.basename(path)
    open(os.path.join(out,name),'wb').write(buf)
    print('QA hands %-22s clips %3d finger values %7d rewritten %7d unmatched %d (worst 1-dot %.2g) shapes %s'%(name,clips,total,changed,unknown,worst,dict(sorted(stat.items()))))
print('QA hands new shapes',{k:NEW[k] for k in ('Boxing','Grip','Support')})
