"""A closed fist for the existing DUNGEON bind (Phase VIII item 56).

The Phase VII fist (performance.py, 'Boxing') stopped the fingers short of the palm and left the thumb
standing out from the side of the hand. Here the fingers close further and the thumb folds across the
front of the index and middle fingers, as a fist is made. Inspected in Blender from the knuckles, the
palm, both sides, above and below before export.

Writes Assets/Resources/DungeonHands.bytes (same bank format and bind as DungeonCombat.bytes) with Hand_Fist and the other player hand shapes (Hand_RestX, Hand_LooseX, ...).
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
# Phase X milestone 32 / M10 follow-up: the earlier fist bent every finger about one fixed axis, so the index and little
# fingers closed sideways of the palm and stopped about 4 cm short of it (a claw), and the thumb stood off. The pose is
# now Art/PhaseX/Hands/fist_pose.py: each finger closes about the knuckle line straight into the palm, the thumb folds
# across the index and middle fingers. Measured and photographed on the game body by Art/PhaseX/Hands/fist_review.py.
import importlib.util
spec=importlib.util.spec_from_file_location('fist_pose',os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','PhaseX','Hands','fist_pose.py'))
fist_pose=importlib.util.module_from_spec(spec);spec.loader.exec_module(fist_pose)
def unity(q):return (q.x,-q.y,-q.z,q.w)
# Phase X, the person's "the hand must look perfect in every animation": every hand shape of the player is written here
# with the same knuckle-line closing. Hand_Fist replaces the old fist; Hand_<shape>X replaces the Phase VII Hand_<shape>.
clips=[('Hand_Fist','Fist')]+[('Hand_'+k+'X',k) for k in fist_pose.STYLES if k!='Fist' and not k.startswith('Try')]
# Review only: FIST_TRIES="g|c|a;g|c|a;..." adds Hand_FistTry1.. for side-by-side review in game (HandSweep FIST_TRY).
for n,t in enumerate(filter(None,os.environ.get('FIST_TRIES','').split(';'))):
    f=t.split('|');g=[float(v) for v in f[0].split(',')];c=[float(v) for v in f[1].split(',')];a=f[2]
    th=tuple(tuple(float(v) for v in part.split(',')) for part in f[3].split('/')) if len(f)>3 else fist_pose.FIST_THUMB
    fist_pose.STYLES['Try%d'%(n+1)]=dict(curl=fist_pose.graded(tuple(c),1.5),gather=dict(zip(('Index','Middle','Ring','Little'),g)),thumb=(float(a),th))
    clips.append(('Hand_FistTry%d'%(n+1),'Try%d'%(n+1)))
with open(out+'/DungeonHands.bytes','wb') as f:
    def write(fmt,*data):f.write(struct.pack('<'+fmt,*data))
    write('iii',1,len(names),len(clips))
    for n in names:
        write('B',len(n));f.write(n.encode())
    for kind,style in clips:
        D=fist_pose.table(B,style)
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
