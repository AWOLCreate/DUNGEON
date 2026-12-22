# Where the Sovereign's joints are at rest, in metres. He faces -Y, his left is +X. The rest pose is the same on both
# sides: arms hanging a little out and forward, both fists closed, the sword level in the right one, pointing ahead.
# Measured against the first model: shoulders 6% narrower, arms 8% longer, legs 7% longer (most of it in the thigh), the
# neck 3 cm longer, and the waist bends at the waist (the two spine joints sit among the abdominal lames, not above them).
import math
import numpy as np
v3=lambda *v:np.array(v,float)
def unit(v,axis=-1):v=np.asarray(v,float);return v/np.maximum(np.linalg.norm(v,axis=axis,keepdims=True),1e-12)

UP=unit((.34,0,-.94))          # his left upper arm, shoulder to elbow
FORE=unit((.16,-.34,-.927))    # and forearm, elbow to wrist
UPPER,LOWER,PALM=.702,.753,.210
SHOULDER=v3(.84,0,4.354);ELBOW=SHOULDER+UP*UPPER;WRIST=ELBOW+FORE*LOWER;GRASP=WRIST+FORE*PALM
HIP=v3(.36,0,3.015);KNEE=v3(.525,-.091,1.785);ANKLE=v3(.72,.034,.33)
BALL=v3(.757,-.418,.075)        # the ball of the foot, where the toes bend
NECK=v3(0,.01,4.665)
HEAD=1.06;HEAD_AT=v3(0,.01,4.69)          # helm and crown are drawn at life size and worn six hundredths larger
up=lambda x,y,z:tuple(HEAD_AT+(v3(x,y,z)-HEAD_AT)*HEAD)
# The blade lies level and ahead in the right fist; its edges are above and below.
BLADE=v3(0,-1,0);EDGE=v3(0,0,-1)
def right(p):return v3(-p[0],p[1],p[2])
GRIP=right(GRASP);TIP=GRIP+BLADE*3.376;GUARD=GRIP+BLADE*.459;POMMEL=GRIP-BLADE*.62

BONES=[('Base',None,(0,0,0)),('Root','Base',(0,0,2.905)),('Spine','Root',(0,-.06,3.27)),('Chest','Spine',(0,-.08,3.48)),('Mask','Chest',tuple(NECK)),
 ('Crown','Mask',up(0,0,5.26)),('Visor','Mask',up(0,-.32,5.09)),('Core','Chest',(0,-.70,4.085)),
 ('Mantle','Chest',(0,.40,4.56)),('Mantle2','Mantle',(0,.70,3.05)),('Mantle3','Mantle2',(0,1.0,1.60)),
 ('Tabard','Root',(0,-.63,3.00)),('Hem','Tabard',(0,-.64,2.28))]
SIDE=[('Pauld','Chest',SHOULDER),('Arm','Chest',SHOULDER),('Elbow','Arm',ELBOW),('Fore','Arm',ELBOW),('Cuff','Fore',WRIST),('Hand','Fore',WRIST),
 ('Thigh','Root',HIP),('Tasset','Root',v3(.37,-.40,2.93)),('Knee','Thigh',KNEE),('Shin','Thigh',KNEE),('Foot','Shin',ANKLE),('Toe','Foot',BALL)]

# The hand's own frame at the grasp: X out through the knuckles, Y along the handle towards the blade, Z out of the back.
def hand():
    y=BLADE.copy();f=unit(FORE-y*np.dot(FORE,y));z=np.cross(y,f);a=math.radians(28)
    x=f*math.cos(a)+z*math.sin(a);return x,y,unit(np.cross(y,x)),f
HX_,HY_,HZ_,HF_=hand()
