# The simulated fire (flame.py) as a flipbook: 8 x 8 frames that join end to start. Red: how thick the flame is seen from the
# front, green: its hot heart; blue and alpha the same from the side. One frame shows 1.24 m by 2.2 m, coals at its foot.
import numpy as np,zlib,struct,sys
W,H,D,FOLD=1.24,2.2,2.5,16                          # the frame, the height of the simulated air, frames folded over
def png(path,a):
    a=np.clip(a*255+.5,0,255).astype(np.uint8);h,w,c=a.shape;raw=np.concatenate([np.zeros((h,1),np.uint8),a.reshape(h,-1)],1).tobytes();k=lambda t,d:struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+k(b'IHDR',struct.pack('>IIBBBBB',w,h,8,{3:2,4:6}[c],0,0,0))+k(b'IDAT',zlib.compress(raw,9))+k(b'IEND',b''))
def pick(X,w,h,cell):
    """One frame at w x h, its foot on the coals."""
    n,m=X.shape[:2];z=(.155+(np.arange(h)+.5)/h*H)/cell-.5;x=((np.arange(w)+.5)/w-.5)*W/cell+m/2-.5;i=np.clip(np.floor(z).astype(int),0,n-2);j=np.clip(np.floor(x).astype(int),0,m-2);a=np.clip(z-i,0,1)[:,None,None];b=np.clip(x-j,0,1)[None,:,None]
    return (X[i][:,j]*(1-b)+X[i][:,j+1]*b)*(1-a)+(X[i+1][:,j]*(1-b)+X[i+1][:,j+1]*b)*a
def flip(src,out,w=128,h=256):
    Z=np.load(src);F=[]
    for X in(Z['A'].astype(float),Z['B'].astype(float)):
        n=X.shape[0]-FOLD;t=(np.arange(FOLD)/FOLD)[:,None,None,None];t=t*t*(3-2*t);Y=X[:n].copy();Y[:FOLD]=X[n:n+FOLD]*(1-t)+X[:FOLD]*t;cell=D/X.shape[1];Y=np.stack([pick(y,w,h,cell) for y in Y])*cell/.026
        T=1-np.exp(-Y[...,0]*.15);K=1-np.exp(-Y[...,1]*.30)
        # Nothing may touch the frame's edge, or neighbours would show.
        u=(np.arange(w)+.5)/w;v=(np.arange(h)+.5)/h;e=np.clip(np.minimum(u,1-u)*14,0,1)[None,None]*np.clip((1-v)*10,0,1)[None,:,None];F+=[T*e,K*e]
    F=np.stack(F,-1);n=F.shape[0];big=np.zeros((h*8,w*8,4))
    for i in range(min(64,n)):r,c=divmod(i,8);big[r*h:(r+1)*h,c*w:(c+1)*w]=F[i][::-1]   # first frame top left, its foot down
    big[...,3]=np.maximum(big[...,3],1/255);png(out,big);print('FLIP',out,n,'frames, thickest',F.max((0,1,2)).round(2),'mean',F.mean((0,1,2)).round(3))
if __name__=='__main__':flip(sys.argv[1],sys.argv[2])
