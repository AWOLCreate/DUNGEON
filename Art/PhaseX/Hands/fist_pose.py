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
# closed hands); 'tip' is the tip joint's flexion about its hinge (hand_wall.py tip / thumbtip: the earlier search turned
# the tip joint freely, which bent it sideways and back by up to 74 degrees; the fist's base and middle joint were
# searched again with the hinged tip, the base kept (hand_wall.py thumbtip with TIP_BASE_FIXED). The weapon grip's
# middle joint is a hinge as well ('mid', TIP_MID=1): it had been turned 42-45 degrees off its hinge, which stood the
# thumb 33 mm off the fingers and hooked the tip 64 degrees; with both joints hinged the base has to roll 11 degrees
# (and swing 7) for the thumb to lie 18 mm from the fingers: with the base fixed it stands 49-55 mm off); the closed hands' fingers 5% short of where they meet the palm, for a margin.
STYLES={
 # Each finger closed until it meets the palm (hand_wall.py close): these fingers are long for the palm, so they stop
 # about three quarters of the way to the joint limits, fingertips against the palm.
 'Fist':dict(flex={'Index': (56, 67, 41), 'Middle': (57, 68, 42), 'Ring': (59, 69, 42), 'Little': (58, 64, 41)},gather=GATHER,thumb=(1,((78.3, 22.9, 20.7), (-6.6, 26.1, 70.9), (4.1, -2.1, 31.8))),tip=27),
 'Open':dict(flex=graded((3,4,3),.5),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(1,((5.4, 1.2, 0), (1.2, 6.0, 7.2), (1.8, 2.4, 1.8))),tip=2),
 'Rest':dict(flex=graded((10,18,13),2),gather=REST_GATHER,thumb=(1,((12.6, 2.8, 0), (2.8, 14.0, 16.8), (4.2, 5.6, 4.2))),tip=4),
 'Defend':dict(flex=graded((12,20,14),2),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(1,((10.8, 2.4, 0), (2.4, 12.0, 14.4), (3.6, 4.8, 3.6))),tip=3),
 'Interact':dict(flex=graded((20,28,20),2),gather={'Index':2,'Middle':0,'Ring':-1,'Little':-3},thumb=(1,((19.5, 4.4, 0.7), (4.0, 20.0, 23.8), (6.0, 8.0, 6.0))),tip=5),
 'Parry':dict(flex=graded((30,40,28),3),gather={'Index':4,'Middle':0,'Ring':-2,'Little':-4},thumb=(1,((24.9, 5.6, -0.1), (5.2, 26.1, 31.1), (14.5, 10.4, 7.8))),tip=6),
 'Pickup':dict(flex=graded((30,44,32),4),gather={'Index':2,'Middle':2,'Ring':-2,'Little':-4},thumb=(1,((37.9, -9.5, -0.4), (32.4, 42.0, 30.7), (17.3, 29.0, 8.5))),mid=8,tip=0),
 'Carry':dict(flex={'Index': (46, 59, 40), 'Middle': (49, 63, 44), 'Ring': (53, 66, 48), 'Little': (51, 63, 46)},gather={'Index':0,'Middle':0,'Ring':-2,'Little':-2},thumb=(1,((29.4, 8.0, 23.5), (26.9, 23.2, 62.4), (31.8, 67.6, 2.3))),mid=12,tip=71),
 'Support':dict(flex={'Index': (49, 62, 41), 'Middle': (53, 65, 45), 'Ring': (56, 68, 48), 'Little': (54, 65, 46)},gather={'Index':2,'Middle':0,'Ring':-2,'Little':-4},thumb=(1,((45.8, 14.4, 26.1), (38.9, 45.0, 59.5), (46.8, 25.7, -8.3))),mid=37,tip=5),
 'Grip':dict(flex={'Index': (49, 63, 41), 'Middle': (53, 66, 44), 'Ring': (56, 68, 47), 'Little': (53, 64, 44)},gather={'Index':2,'Middle':0,'Ring':-2,'Little':-4},thumb=(1,((53.9, 1.8, -2.3), (25.9, 15.1, 76.4), (41.2, 22.1, -22.4))),mid=11,tip=40),
 'Loose':dict(flex={'Index': (43, 65, 41), 'Middle': (47, 68, 45), 'Ring': (50, 72, 48), 'Little': (49, 68, 47)},gather=REST_GATHER,thumb=(1,((46.4, 44.1, 38.8), (24.4, 40.5, 50.7), (31.7, 24.5, 0.4))),mid=14,tip=27),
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
        # The thumb's tip joint is a hinge (super-prompt section 3): it only closes about its own axis, carried by the
        # joint below. 'tip' is that flexion in degrees; the third column of 'thumb' is then not used.
        # The middle joint closes about its own hinge too where a style gives 'mid' (degrees): the weapon grips, whose
        # searched middle joint had been turned 42-45 degrees any other way and stood the thumb off the handle.
        if S.get('mid') is not None and not os.environ.get('HAND_TIP_OFF'):
            D[prefix+'Thumb2']=D[prefix+'Thumb1']@Q(tip_hinge(B,prefix,MID_HINGE),radians(max(0,min(THUMB_LIMIT[1],S['mid']))))
        tip=os.environ.get('HAND_TIP') if style==os.environ.get('HAND_TIP_STYLE',style) else None
        tip=float(tip) if tip not in (None,'') else S.get('tip')
        if tip is not None and not os.environ.get('HAND_TIP_OFF'):
            D[prefix+'Thumb3']=D[prefix+'Thumb2']@Q(tip_hinge(B,prefix),radians(max(0,min(THUMB_LIMIT[2],tip))))
    return D
# The tip joint's hinge in armature space, from joint positions alone so that it is the same on any import of the body:
# measured from the hand's first authored shapes (the imported hand's own thumb bends, which all close about one axis),
# it lies 23 degrees from the palm's normal. Coordinates along the thumb (T), the palm normal made square to it, and
# their cross; the right hand's is the mirror image.
TIP_HINGE=(-.211,.897,.389)
MID_HINGE=(-.717,.696,.022)
def tip_hinge(B,prefix,H=None):
    H=H or TIP_HINGE
    K=(B[prefix+'Index1'].head_local-B[prefix+'Little1'].head_local).normalized()
    F=(B[prefix+'Middle2'].head_local-B[prefix+'Middle1'].head_local).normalized()
    N=K.cross(F).normalized()
    T=(B[prefix+'Thumb3'].head_local-B[prefix+'Thumb2'].head_local).normalized()
    n=(N-T*N.dot(T)).normalized();c=T.cross(n)
    m=1 if prefix=='Left' else -1
    return (T*(H[0]*m)+n*H[1]+c*(H[2]*m)).normalized()
# How far a style's own third column closes the tip about that hinge, and how far it turns it any other way.
def tip_now(B,style,prefix='Right'):
    from math import degrees,atan2
    S=STYLES[style];a,t=S['thumb'];s=1 if prefix=='Left' else -1
    T=[z(-s*a*t[0][j])@x(a*t[1][j])@y(s*a*t[2][j]) for j in (1,2)]
    r=T[0].inverted()@T[1]
    if r.w<0:r=-r
    h=tip_hinge(B,prefix);v=r.x*h.x+r.y*h.y+r.z*h.z
    tw=Q((r.w,h.x*v,h.y*v,h.z*v)).normalized();sw=r@tw.inverted()
    return degrees(2*atan2(v,r.w)),degrees(sw.angle)
