# Dust driven out of an old floor: eight puffs, each a lump of rough air seen from the front, for HallDust.shader.
#   <Blender's python> dust.py <Hall_Dust.png>
# Red and green say which way the puff's skin faces (right, up), blue how much light gets into it from all round, alpha how
# thick it is. Four puffs lie beside each other, in two rows.
import sys,zlib,struct
import numpy as np
N=128;D=64
def png(path,a):
    h,w=a.shape[:2];raw=np.concatenate([np.zeros((h,1),np.uint8),a.reshape(h,-1)],1).tobytes()
    def part(t,d):return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+part(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+part(b'IDAT',zlib.compress(raw,9))+part(b'IEND',b''))
def rough(r,p,cells):
    """Gradient noise, about -.5 to .5, on a lattice that is turned at random so that it never shows."""
    m=np.linalg.qr(r.normal(size=(3,3)))[0].astype('f4');q=(p@m.T)*cells+r.uniform(20,60,3).astype('f4');i=np.floor(q).astype(np.int32);f=q-i;u=f*f*f*(f*(f*6-15)+10)
    g=r.normal(size=(4096,3)).astype('f4');g/=np.linalg.norm(g,axis=1,keepdims=True);out=np.zeros(p.shape[:-1],'f4')
    for c in range(8):
        o=np.array([c&1,c>>1&1,c>>2&1],np.int32);j=i+o;h=((j[...,0]*73856093)^(j[...,1]*19349663)^(j[...,2]*83492791))&4095
        w=np.prod(np.where(o==1,u,1-u),-1);out+=w*np.sum(g[h]*(f-o),-1)
    return out
def soft(a,n):
    for k in range(3):
        c=np.cumsum(np.concatenate([np.repeat(np.take(a,[0],k),n+1,k),a,np.repeat(np.take(a,[-1],k),n,k)],k),k);m=a.shape[k];a=(np.take(c,np.arange(m)+2*n+1,k)-np.take(c,np.arange(m),k))/(2*n+1)
    return a
def puff(seed):
    """Seventy soft lumps, most of them small and near the skin, carried apart by turning air."""
    r=np.random.default_rng(seed);z,y,x=np.meshgrid(np.linspace(-1,1,D),np.linspace(1,-1,N),np.linspace(-1,1,N),indexing='ij');p=np.stack([x,y,z],-1).astype('f4')
    q=p+.30*np.stack([rough(r,p,1.7) for _ in range(3)],-1)+.16*np.stack([rough(r,p,4.1) for _ in range(3)],-1)+.07*np.stack([rough(r,p,9.) for _ in range(3)],-1)
    s=np.zeros(p.shape[:-1],'f4')
    for k in range(70):
        way=r.normal(size=3);way/=np.linalg.norm(way);far=.60*r.random()**.45;size=(.37-.36*far)*r.uniform(.7,1.25);at=(way*far*np.array([1.,.86,.9])).astype('f4');s+=r.uniform(.5,1.)*np.exp(-np.sum((q-at)**2,-1)/(size*size)).astype('f4')
    s=np.clip((s-.22)/2.6,0,1)**1.25*np.clip(1.05+1.3*rough(r,q,5.)+.9*rough(r,q,11.),.1,2.2)*np.clip((1-np.sqrt(x*x+y*y))/.22,0,1).astype('f4')
    dz=2/D;k=3.4;seen=np.exp(-k*dz*(np.cumsum(s,0)-s*.5))*s;w=seen.sum(0)+1e-4
    b=soft(s,3);g=np.stack([-np.gradient(b,2/N,axis=2),np.gradient(b,2/N,axis=1),np.gradient(b,2/D,axis=0)],-1);n=(g*seen[...,None]).sum(0)/w[...,None];n/=np.linalg.norm(n,axis=-1,keepdims=True)+.6
    light=(np.exp(-1.5*soft(s,8))*seen).sum(0)/w;light=(light-.30)/.70
    a=1-np.exp(-k*dz*s.sum(0));out=np.stack([n[...,0]*.5+.5,n[...,1]*.5+.5,np.clip(light,0,1),a],-1);big=np.clip(out,0,1)
    # Twice as fine, between the samples.
    for ax in(0,1):m=np.concatenate([np.take(big,range(1,big.shape[ax]),ax),np.take(big,[-1],ax)],ax);big=np.stack([big*.75+np.roll(big,1,ax)*.25,big*.75+m*.25],ax+1).reshape([v*(2 if k==ax else 1) for k,v in enumerate(big.shape)])
    return (np.clip(big,0,1)*255+.5).astype(np.uint8)
if __name__=='__main__':
    p=[puff(40+i) for i in range(8)];sheet=np.concatenate([np.concatenate(p[:4],1),np.concatenate(p[4:],1)],0);png(sys.argv[-1],sheet);print('DUST',sheet.shape,'thickest',[int(q[...,3].max()) for q in p],'mean light',[int(q[...,2][q[...,3]>40].mean()) for q in p])
