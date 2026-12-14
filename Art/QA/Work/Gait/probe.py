"""QA probe: runs the original gait maths and reports where the leg cannot reach its target and where the hands travel.
blender -b Bind.blend --python probe.py"""
import bpy, os, sys
here=os.path.dirname(os.path.abspath(__file__))
src=open(os.path.join(here,'motion_original.py'),encoding='utf-8-sig').read()
src=src.split("cycles=[('Idle'")[0]
src=src.replace("dist=min((ankle-A).length,L+M-.001)","dist=min((ankle-A).length,L+M-.001);CLAMP.append(((ankle-A).length-(L+M-.001))*.5)")
CLAMP=[]
exec(compile(src,'motion','exec'))
cycles=[('Walk',30,1.09,.54),('Jog',18,2.10,.31),('Run',15,2.86,.25),('Back',22,1.63,.35),('StrafeLeft',20,1.48,.192)]
for kind,count,stride,stance in cycles:
    n=count*4
    CLAMP.clear()
    hand={'Left':[],'Right':[]}
    for i in range(n+1):
        root,D=pose(kind,i/n,stride,stance)
        for side,s in sides:
            # hand position relative to the shoulder, armature space (X left, -Y forward, Z up), Unity metres
            p=V((0,0,0))
            for k in ('UpperArm','LowerArm'):
                b=B[side+k]
                p+=D[side+k]@(b.tail_local-b.head_local)
            hand[side].append(p*.5)
    over=[c for c in CLAMP if c>0]
    print('QA %-10s stride %.2f  leg target out of reach in %d of %d samples, worst %.1f cm short' % (kind,stride,len(over),len(CLAMP),max(over)*100 if over else 0))
    for side in hand:
        ys=[-p.y for p in hand[side]];zs=[p.z for p in hand[side]]
        print('QA    %-5s hand forward of shoulder %.2f .. %.2f m, height %.2f .. %.2f m' % (side,min(ys),max(ys),min(zs),max(zs)))
