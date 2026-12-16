# The player's hand shapes as tables of armature-space turns per bone (fist.py writes them into DungeonHands.bytes).
# Every finger closes about the knuckle line, so it folds straight toward the palm; gather turns it about the palm's
# normal; the thumb is a swing (z), a fold (x) and a roll (y) scaled by one amount a.
import os
from mathutils import Quaternion as Q
from math import radians
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
FIST_THUMB=((1.6,.2,0),(1.2,1.5,1.1),(.3,.4,.3))
# The fist's thumb as measured by thumb_tune.py (swing, fold and roll in degrees per joint, base to tip): no skin inside
# the fingers or palm, the pad resting on the front of the index and middle fingers.
FIST_THUMB_FOUND=((70.8,25.0,15.0),(-10.0,70.0,57.0),(40.0,-27.5,18.8))
# A relaxed thumb lies along the side of the index finger, bending only a little at each joint.
EASY_THUMB=((.9,.2,0),(.2,1.0,1.2),(.3,.4,.3))
def graded(base,step):
    # Index to little finger, each a little more closed than the last, as a relaxed hand falls.
    return {d:tuple(v+step*k*(1+j*.5) for j,v in enumerate(base)) for k,d in enumerate(('Index','Middle','Ring','Little'))}
STYLES={
 # Chosen in game from trial fists side by side (HandSweep HAND_TRIES): fingers gathered together so the closed hand is
 # one block, the last joints not curled back on themselves, the thumb lying across the fingers instead of hooking over.
 'Fist':dict(curl=graded((95,205,265),1.5),gather={'Index':20,'Middle':7,'Ring':-7,'Little':-20},thumb=(1,FIST_THUMB_FOUND)),
 'Open':dict(curl=graded((4,8,11),1),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(6,EASY_THUMB)),
 'Rest':dict(curl=graded((14,32,46),3),gather={'Index':3,'Middle':1,'Ring':-1,'Little':-4},thumb=(14,EASY_THUMB)),
 'Defend':dict(curl=graded((16,34,48),3),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(12,EASY_THUMB)),
 'Interact':dict(curl=graded((22,48,70),3),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(20,EASY_THUMB)),
 'Parry':dict(curl=graded((34,72,100),4),gather={'Index':2,'Middle':0,'Ring':-2,'Little':-4},thumb=(26,EASY_THUMB)),
 'Pickup':dict(curl=graded((32,74,110),4),gather={'Index':2,'Middle':0,'Ring':-2,'Little':-4},thumb=(34,FIST_THUMB)),
 'Carry':dict(curl=graded((50,108,150),4),gather={'Index':0,'Middle':0,'Ring':-2,'Little':-2},thumb=(40,FIST_THUMB)),
 'Loose':dict(curl=graded((62,136,186),4),gather={'Index':-2,'Middle':0,'Ring':-2,'Little':4},thumb=(46,FIST_THUMB)),
}
over=os.environ.get('FIST_SCALE')
# Review only: FIST_TRY="i,m,r,l|c1,c2,c3|a" overrides the fist's gathers, a common curl and the thumb amount.
if os.environ.get('FIST_TRY'):
    g,c,a=os.environ['FIST_TRY'].split('|')
    g=[float(v) for v in g.split(',')];c=[float(v) for v in c.split(',')]
    STYLES['Fist']=dict(curl=graded(tuple(c),1.5),gather=dict(zip(('Index','Middle','Ring','Little'),g)),thumb=(float(a),FIST_THUMB))
def table(B,style=None):
    style=style or os.environ.get('HAND_STYLE','Fist')
    S=STYLES[style];D={}
    for prefix,s in [('Left',1),('Right',-1)]:
        K=(B[prefix+'Index1'].head_local-B[prefix+'Little1'].head_local).normalized()
        F=(B[prefix+'Middle2'].head_local-B[prefix+'Middle1'].head_local).normalized()
        N=K.cross(F).normalized()
        for d,cum in S['curl'].items():
            for j in (1,2,3):
                k=cum[j-1]*(float(over) if over else 1)
                g=S['gather'][d]*(1 if j==1 else 0)
                D[prefix+d+str(j)]=Q(N,radians(g))@Q(K,radians(k))
        a,t=S['thumb']
        for j in (1,2,3):
            D[prefix+'Thumb'+str(j)]=z(-s*a*t[0][j-1])@x(a*t[1][j-1])@y(s*a*t[2][j-1])
    return D
