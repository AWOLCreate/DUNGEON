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
# Joint limits (the person's spec): knuckle (MCP) 90, middle joint (PIP) 100, tip joint (DIP) 80 degrees of flexion,
# none past straight; sideways at the knuckle only, at most SPREAD. The thumb: base (CMC) THUMB_LIMIT[0] from rest,
# its middle joint THUMB_LIMIT[1] and its tip joint THUMB_LIMIT[2] relative to the bone before.
LIMIT=(90,100,80);SPREAD=15;THUMB_LIMIT=(80,65,85)
def graded(base,step):
    # Index to little finger, each a little more closed than the last, as a relaxed hand falls (per-joint flexion).
    return {d:tuple(v+step*k for v in base) for k,d in enumerate(('Index','Middle','Ring','Little'))}
GATHER={'Index':6,'Middle':2,'Ring':-2,'Little':-6}
REST_GATHER={'Index':3,'Middle':1,'Ring':-1,'Little':-4}
# Each finger's flexion per joint (knuckle, middle, tip), never all at their limits together: a fist closes the knuckle
# and middle joints most and the tip joints about two thirds as far.
# Thumbs from hand_wall.py thumb (an opposing digit within THUMB_LIMIT, wrapped over the curled fingers for the
# closed hands); the closed hands' fingers 5% short of where they meet the palm, for a margin.
STYLES={
 # Each finger closed until it meets the palm (hand_wall.py close): these fingers are long for the palm, so they stop
 # about three quarters of the way to the joint limits, fingertips against the palm.
 'Fist':dict(flex={'Index': (56, 67, 41), 'Middle': (57, 68, 42), 'Ring': (59, 69, 42), 'Little': (58, 64, 41)},gather=GATHER,thumb=(1,((78.3, 33.9, 20.7), (-6.6, 24.9, 70.9), (4.1, -24.1, 31.8)))),
 'Open':dict(flex=graded((3,4,3),.5),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(1,((5.4, 1.2, 0), (1.2, 6.0, 7.2), (1.8, 2.4, 1.8)))),
 'Rest':dict(flex=graded((10,18,13),2),gather=REST_GATHER,thumb=(1,((12.6, 2.8, 0), (2.8, 14.0, 16.8), (4.2, 5.6, 4.2)))),
 'Defend':dict(flex=graded((12,20,14),2),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(1,((10.8, 2.4, 0), (2.4, 12.0, 14.4), (3.6, 4.8, 3.6)))),
 'Interact':dict(flex=graded((20,28,20),2),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(1,((19.5, 4.4, 0.7), (4.0, 20.0, 23.8), (6.0, 8.0, 6.0)))),
 'Parry':dict(flex=graded((30,40,28),3),gather={'Index':4,'Middle':0,'Ring':-2,'Little':-4},thumb=(1,((24.9, 5.6, -0.1), (5.2, 26.1, 31.1), (14.5, 10.4, 7.8)))),
 'Pickup':dict(flex=graded((30,44,32),4),gather={'Index':2,'Middle':2,'Ring':-2,'Little':-4},thumb=(1,((42.8, -9.5, -0.4), (34.5, 42.0, 30.7), (17.3, 29.0, 8.5)))),
 'Carry':dict(flex={'Index': (46, 59, 40), 'Middle': (49, 63, 44), 'Ring': (53, 66, 48), 'Little': (51, 63, 46)},gather={'Index':0,'Middle':0,'Ring':-2,'Little':-2},thumb=(1,((31.3, 8.0, 23.5), (39.7, 23.2, 62.4), (30.6, 67.6, 2.3)))),
 'Support':dict(flex={'Index': (49, 62, 41), 'Middle': (53, 65, 45), 'Ring': (56, 68, 48), 'Little': (54, 65, 46)},gather={'Index':2,'Middle':0,'Ring':-2,'Little':-4},thumb=(1,((27.5, 14.4, 26.1), (25.3, 45.0, 59.5), (69.7, 25.7, -8.3)))),
 'Grip':dict(flex={'Index': (49, 63, 41), 'Middle': (53, 66, 44), 'Ring': (56, 68, 47), 'Little': (53, 64, 44)},gather={'Index':2,'Middle':0,'Ring':-2,'Little':-4},thumb=(1,((47.2, 1.8, -2.3), (24.2, 15.1, 76.4), (52.2, 22.1, -22.4)))),
 'Loose':dict(flex={'Index': (43, 65, 41), 'Middle': (47, 68, 45), 'Ring': (50, 72, 48), 'Little': (49, 68, 47)},gather=REST_GATHER,thumb=(1,((32.1, 44.1, 38.8), (10.4, 40.5, 50.7), (48.3, 24.5, 0.4)))),
}
over=os.environ.get('FIST_SCALE')
def clamp_flex(f):
    return tuple(max(0,min(LIMIT[j],v)) for j,v in enumerate(f))
def table(B,style=None):
    style=style or os.environ.get('HAND_STYLE','Fist')
    S=STYLES[style];D={}
    for prefix,s in [('Left',1),('Right',-1)]:
        K=(B[prefix+'Index1'].head_local-B[prefix+'Little1'].head_local).normalized()
        F=(B[prefix+'Middle2'].head_local-B[prefix+'Middle1'].head_local).normalized()
        N=K.cross(F).normalized()
        for d,flex in S['flex'].items():
            flex=clamp_flex(tuple(v*(float(over) if over else 1) for v in flex))
            for j in (1,2,3):
                k=sum(flex[:j])
                g=max(-SPREAD,min(SPREAD,S['gather'][d]))*(1 if j==1 else 0)
                # The left hand is the mirror of the right: K (index minus little) is mirrored with it, so the same turn
                # about it bends the other way. Left fingers turn by -k, or they curl back over the hand (the person saw it).
                D[prefix+d+str(j)]=Q(N,radians(g))@Q(K,radians(-k if prefix=='Left' else k))
        a,t=S['thumb']
        for j in (1,2,3):
            D[prefix+'Thumb'+str(j)]=z(-s*a*t[0][j-1])@x(a*t[1][j-1])@y(s*a*t[2][j-1])
    return D
