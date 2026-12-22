# Between two keys grip and blade go the straight way, and now and then that asks for a wrist nobody has. This finds a small
# detour for each such moment and writes them all to detours.py; it never touches the time in which a blade is live.
#   blender -b --factory-startup --python ease.py -- [part=0/3] [limit=5] [Clip ...]     prints one line per detour
#   ... cut=1 [Clip ...]    the same for the moments in which his own sword would pass through him; keeps what detours.py has
import bpy,sys,os,math
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));sys.dont_write_bytecode=True
import numpy as np,rig,pose
from moves import CLIPS
a=sys.argv[sys.argv.index('--')+1:];opt={x.split('=')[0]:x.split('=')[1] for x in a if '=' in x};names=[x for x in a if '=' not in x] or list(CLIPS)
i,n=[int(x) for x in opt.get('part','0/1').split('/')];lim=float(opt.get('limit',.12 if opt.get('cut')=='1' else 5));TURN,MOVE=(90,.36) if opt.get('cut')=='1' else (60,.24)
cut=opt.get('cut')=='1'
if cut:
    import clash;arm=rig.build(skip=('cape','roll','tabard','edge','socket','ember'));king=pose.King(arm);steel=clash.Steel(king);king.nudges={k:[[*x[:2],list(x[2]),list(x[3])] for x in v] for k,v in king.nudges.items()}
else:
    for o in list(bpy.data.objects):bpy.data.objects.remove(o)
    king=pose.King(rig.armature());king.nudges={}
def cost(c,C):
    sol,_=king.run(c,C['keys'],loop=C.get('loop',False),travel=C.get('travel'),cape=False);R,L=king.cost['R'],king.cost['L'];x=np.maximum(R,L);far=0
    if cut:
        inside=np.array([sum((l+.05)*(1 if kind=='steel' else 1.5) for kind,k,l in steel.frame(W,P)) for W,P in sol]);m=C.get('mark')
        x=inside;far=float(inside.sum())*30
    return far+float((np.clip(R-2,0,None)**1.3).sum()+(np.clip(L-2,0,None)**1.3).sum())+.05*sum(sum(map(abs,t))/12+sum(map(abs,m))/.06 for _,_,t,m in king.nudges.get(c,())),x
for c in names[i::n]:
    C=CLIPS[c]
    if callable(C['keys']):continue
    T=C['keys'][-1][0];m=C.get('mark');live=(m[0]-.03,m[0]+m[1]+.03) if m else (9e9,9e9);best,x=cost(c,C);first=best,x.max();tried=[]
    for _ in range(5):
        free=np.array([not live[0]-.05<f/45<live[1]+.05 and .06<f/45<T-.06 and all(abs(f/45-t)>.12 for t in tried) for f in range(len(x))]);y=np.where(free,x,0)
        if y.max()<lim:break
        at=float(y.argmax())/45;room=min(at,T-at,abs(at-live[0]) if at<live[0] else 9,abs(at-live[1]) if at>live[1] else 9);half=round(min(.34 if cut else .30,room),3);tried.append(at)
        if half<.07:continue
        q=[round(at,3),half,[0,0,0],[0,0,0]];mine=king.nudges.setdefault(c,[]);mine.append(q);was=best
        if cut:
            # Start from the best of a few bold ways round.
            for turn in([0,75,0],[0,-75,0],[75,0,0],[-75,0,0],[0,0,60],[0,0,-60],[45,45,0],[45,-45,0],[0,0,0]):
                for go in([0,.12,.24],[0,.24,0],[.12,.12,0],[0,.12,-.18]):
                    old=q[2],q[3];q[2],q[3]=list(turn),list(go);v,z=cost(c,C)
                    if v<best-.3:best,x=v,z
                    else:q[2],q[3]=old
        for size in((30,.12),(15,.06)):
            for _ in range(2):
                moved=False
                for which,k in((2,0),(2,1),(2,2),(3,0),(3,1),(3,2)):
                    d=size[which-2]
                    for sg in(1,-1):
                        old=q[which][k];q[which][k]=round(old+sg*d,3)
                        if abs(q[which][k])>(TURN,MOVE)[which-2]:q[which][k]=old;continue
                        v,z=cost(c,C)
                        if v<best-.3:best,x=v,z;moved=True;break
                        q[which][k]=old
                if not moved:break
        if best>was*.93:mine.remove(q);best,x=cost(c,C)
    if king.nudges.get(c):print("DETOUR '%s':%s,  # %.0f worst %.1f -> %.0f worst %.1f"%(c,[tuple([q[0],q[1],tuple(q[2]),tuple(q[3])]) for q in king.nudges[c]],*first,best,x.max()),flush=True)
    elif first[1]>lim:print('# %s keeps %.1f'%(c,first[1]),flush=True)
