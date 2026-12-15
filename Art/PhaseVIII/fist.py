"""A closed fist for the existing DUNGEON bind (Phase VIII item 56).

The Phase VII fist (performance.py, 'Boxing') stopped the fingers short of the palm and left the thumb
standing out from the side of the hand. Here the fingers close further and the thumb folds across the
front of the index and middle fingers, as a fist is made. Inspected in Blender from the knuckles, the
palm, both sides, above and below before export.

Writes Assets/Resources/DungeonHands.bytes (same bank format and bind as DungeonCombat.bytes) with one clip, Hand_Fist.
In game every finger that a clip holds in the old fist is carried to this one (DungeonGait).
Run:  blender -b ../PhaseVII/DungeonVII.blend --python fist.py
"""
import bpy, os, struct
from mathutils import Quaternion as Q
from math import radians
out=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Assets','Resources')
rig=bpy.data.objects['DUNGEON_Humanoid']
B=rig.data.bones
names=[b.name for b in B if b.use_deform]
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
# Cumulative flexion of the three finger joints, the stagger from index to little, and thumb curl.
curl=(88,182,238,1,50)
# Thumb: swing across the palm (z), fold over the fingers (x), roll (y), per joint.
thumb=((1.0,.13,0),(.9,1.39,2.1),(.54,.88,.53))
gather={'Index':12,'Middle':4,'Ring':-4,'Little':-16}
D={}
for prefix,s in [('Left',1),('Right',-1)]:
    for digit in ['Index','Middle','Ring','Little','Thumb']:
        for j in range(1,4):
            if digit=='Thumb':
                a=curl[4]
                q=z(-s*a*thumb[0][j-1])@x(a*thumb[1][j-1])@y(s*a*thumb[2][j-1])
            else:
                bend=curl[j-1]+curl[3]*(['Index','Middle','Ring','Little'].index(digit)-1)
                if digit=='Index' and j==1:bend-=4
                q=z(-s*gather[digit]*min(.16,bend/510))@y(s*bend)
            D[prefix+digit+str(j)]=q
def unity(q):return (q.x,-q.y,-q.z,q.w)
with open(out+'/DungeonHands.bytes','wb') as f:
    def write(fmt,*data):f.write(struct.pack('<'+fmt,*data))
    write('iii',1,len(names),1)
    for n in names:
        write('B',len(n));f.write(n.encode())
    kind='Hand_Fist'
    write('B',len(kind));f.write(kind.encode())
    write('iff',2,0,0)
    for i in range(3):
        write('fff',0,0,0)
        for n in names:
            b=B[n]
            rot=b.matrix_local.to_quaternion()
            parent=b.parent.matrix_local.to_quaternion() if b.parent else Q()
            delta=D.get(n,Q());up=D.get(b.parent.name,Q()) if b.parent else Q()
            local=parent.inverted()@up.inverted()@delta@rot
            write('ffff',*unity(local))
print('wrote',out+'/DungeonHands.bytes')
