import os;os.environ['ELBOW']='0'
import numpy as np,pose
from collections import OrderedDict,Counter
from poses import mini
from scipy.spatial.transform import Rotation as Rn
from rebake import info,SRC,OUT
for f in('DungeonHold.txt','DungeonCast.txt'):
    raw=open(SRC+f,'rb').read().decode('utf-8-sig');nl='\r\n' if '\r\n' in raw else '\n';L=raw.split(nl);g=OrderedDict()
    for i,l in enumerate(L):
        t=l.split()
        if len(t)==6:g.setdefault(t[0],{})[t[1]]=(i,np.array(t[2:],float))
        elif l.strip():print(f,'other line',l[:80])
    n=0;w=0
    for k,b in g.items():
        for s,(a,o) in info.items():
            if not all(s+x in b for x in('UpperArm','LowerArm','Hand')):
                if any(s+x in b for x in('UpperArm','LowerArm','Hand')):print('partial',f,k,s)
                continue
            R={m:pose.q2m((q[0],-q[1],-q[2],q[3])/np.linalg.norm(q)) for m,(_,q) in b.items()};G=pose.globals_(R,np.zeros(3))
            u,l,h=G[s+'UpperArm'],G[s+'LowerArm'],G[s+'Hand'];P,E,W=u[:3,3],l[:3,3],h[:3,3];c=np.linalg.norm(o);v=W-P;d=np.linalg.norm(v);ax=v/d;dd=min(d,a+c-1e-4);al=(a*a-c*c+dd*dd)/(2*dd);p=E-P;p-=ax*(p@ax);p/=np.linalg.norm(p)
            E2=P+ax*al+p*np.sqrt(max(0,a*a-al*al));Ru=mini(E-P,E2-P)@u[:3,:3];Rl=mini(l[:3,:3]@o,W-E2)@l[:3,:3];w=max(w,np.linalg.norm(E2+Rl@o-W)*500);n+=1
            for m,M in((s+'UpperArm',G[s+'Shoulder'][:3,:3].T@Ru),(s+'LowerArm',Ru.T@Rl),(s+'Hand',Rl.T@h[:3,:3])):
                x,y,z,t=Rn.from_matrix(M).as_quat();q=np.array([x,-y,-z,t]);i,r=b[m];q=q if q@r>=0 else -q;L[i]=f'{k} {m} '+' '.join('%g'%round(j,5) for j in q)
    open(OUT+f,'w',newline='').write(nl.join(L));print(f,'arms',n,'worst mm %.2f'%w)
