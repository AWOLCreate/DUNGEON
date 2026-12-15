# The proposed fist as a table of armature-space turns per bone (fist.py writes the same table).
# Flexion about the knuckle line; gather about the palm normal; the thumb as before (z swing, x fold, y roll).
import os
from mathutils import Quaternion as Q
from math import radians
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
CURL={'Index':(100,228,305),'Middle':(98,226,305),'Ring':(96,226,308),'Little':(100,232,312)}
GATHER={'Index':-6,'Middle':-2,'Ring':-4,'Little':8}
THUMB=(70,((1.2,.13,0),(.9,1.7,2.1),(.54,.6,.53)))
over=os.environ.get('FIST_SCALE')
def table(B):
    D={}
    for prefix,s in [('Left',1),('Right',-1)]:
        K=(B[prefix+'Index1'].head_local-B[prefix+'Little1'].head_local).normalized()
        F=(B[prefix+'Middle2'].head_local-B[prefix+'Middle1'].head_local).normalized()
        N=K.cross(F).normalized()
        for d,cum in CURL.items():
            for j in (1,2,3):
                k=cum[j-1]*(float(over) if over else 1)
                D[prefix+d+str(j)]=Q(N,radians(GATHER[d]*min(.16,k/510)))@Q(K,radians(k))
        a,t=THUMB
        for j in (1,2,3):
            D[prefix+'Thumb'+str(j)]=z(-s*a*t[0][j-1])@x(a*t[1][j-1])@y(s*a*t[2][j-1])
    return D
