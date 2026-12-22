import sys; sys.argv=['x','--','none']; sys.path[:0]=[r'C:\Users\Titan\Documents\Dungeon\Art\FirstPerson\Gear',r'C:\Users\Titan\Documents\Dungeon\Art\FirstPerson']
import numpy as np, pieces as X
print('flip',X.B.flip)
def vol(V,F):
    s=0; c=V.mean(0)
    for f in F:
        for i in range(1,len(f)-1): s+=np.dot(V[f[0]]-c,np.cross(V[f[i]]-c,V[f[i+1]]-c))
    return s/6
for n in ('IronPlateArms','ChainmailArms'):
    p=X.ALL[n]()
    for q in p.parts:
        F=q.F; m=max(1,len(F)//3); c=[]
        for f in F[:m]:
            v=q.V[list(f)]; g=np.cross(v[1]-v[0],v[2]-v[0]); mid=v.mean(0); o=mid-np.array([0,0,mid[2]]); c.append(g@o>0)
        print(n,q.name,q.mat,'out %.2f'%np.mean(c),'vol %.0f'%vol(q.V,q.F))
