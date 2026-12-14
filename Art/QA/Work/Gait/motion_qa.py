"""QA revision of Art/MotionLab/motion.py (which is left untouched).

  blender -b Bind.blend --python motion_qa.py -- [probe] [K=<deg>] [E=<deg>] [D=<bu>]

Unpatched, motion_original.py reproduces Assets/Resources/DungeonGait.bytes byte for byte (checked 2026-12-13).
The patches below are the whole difference:

  1. Run and jog arm carriage (QA-010). The swing was centred well ahead of the body: hands travelled from 11 cm
     behind the shoulder to 29 cm in front, so neither hand ever passed the hip. K moves the centre of the swing
     back and E folds the elbow further, scaled by how much of a run the gait is. Walk, back and strafe are unchanged.
  2. Fingers in the run (QA-010). They were held half open and read as splayed; they now close to a loose fist.
  3. Leg reach (QA-012). At full stride the ankle target was up to 3.7 cm beyond a straight leg in the run
     and 2.2 cm in the jog, so the foot fell short of where the ground was. D lowers the pelvis by that much.

Writes DungeonGait.bytes beside this file. 'probe' prints the measurements and writes nothing.
"""
import bpy, os, sys
here=os.path.dirname(os.path.abspath(__file__))
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
opt=dict(a.split('=') for a in args if '=' in a)
K=float(opt.get('K',14));E=float(opt.get('E',10));D=float(opt.get('D',.05))
src=open(os.path.join(here,'motion_original.py'),encoding='utf-8-sig').read()
def patch(old,new):
    global src
    assert src.count(old)==1,old
    src=src.replace(old,new)
patch("arm=(18+run*22)*pump*lag+6+run*5 + (2*sin(a)*s if idle else 0)",
      "arm=(18+run*22)*pump*lag+6+run*5+run*QA_K + (2*sin(a)*s if idle else 0)")
patch("elbow=16+run*53-(5+run*7)*pump*step",
      "elbow=16+run*53+run*QA_E-(5+run*7)*pump*step")
patch("curl=(4+12*run+(wind+extend)*15)*j if digit!='Thumb' else 0",
      "curl=(4+30*run+(wind+extend)*15)*j if digit!='Thumb' else 14*run*j")
patch("down=.062+.061*cos(2*a-.15) if not run else .121+.065*cos(2*a-1.37)",
      "down=.062+.061*cos(2*a-.15) if not run else .121+QA_D*run+.065*cos(2*a-1.37)")
patch("dist=min((ankle-A).length,L+M-.001)",
      "dist=min((ankle-A).length,L+M-.001);CLAMP.append(((ankle-A).length-(L+M-.001))*.5)")
CLAMP=[];QA_K=K;QA_E=E;QA_D=D
head,tail=src.split("cycles=[('Idle'")
tail="cycles=[('Idle'"+tail
if 'probe' in args:
    exec(compile(head,'motion','exec'))
    for kind,count,stride,stance in [('Walk',30,1.09,.54),('Jog',18,2.10,.31),('Run',15,2.86,.25),('Back',22,1.63,.35),('StrafeLeft',20,1.48,.192)]:
        n=count*4;CLAMP.clear();hand=[]
        for i in range(n+1):
            root,pose_=pose(kind,i/n,stride,stance)
            p=V((0,0,0))
            for k in ('UpperArm','LowerArm'):
                b=B['Left'+k];p+=pose_['Left'+k]@(b.tail_local-b.head_local)
            hand.append(p*.5)
        over=[c for c in CLAMP if c>0]
        ys=[-p.y for p in hand];zs=[p.z for p in hand]
        print('QA %-10s leg short in %2d of %3d, worst %.1f cm | hand forward of shoulder %+.2f .. %+.2f m, height %+.2f .. %+.2f m' %
              (kind,len(over),len(CLAMP),max(over)*100 if over else 0,min(ys),max(ys),min(zs),max(zs)))
else:
    src=(head+tail).replace("out=os.path.dirname(os.path.abspath(__file__))","out=QA_OUT")
    QA_OUT=here
    exec(compile(src,'motion','exec'))
    print('QA wrote',os.path.join(here,'DungeonGait.bytes'),'K',K,'E',E,'D',D)
