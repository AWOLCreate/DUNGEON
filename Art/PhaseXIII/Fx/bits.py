# FxBits.png and FxMarks.png: the small shapes and the marks on the floor. Run in a scratch folder; copy the two PNGs to Assets/Resources/Fx.
# FxBits (512x512, 4x4 of 128): R shade, G hot core, B unused, A shape.  FxMarks (1024, 2x2 of 512): R tone, G glow, A shape.
import cairocffi as cairo,numpy as np,cv2,math,random
def surf(n): 
    s=cairo.ImageSurface(cairo.FORMAT_ARGB32,n,n);c=cairo.Context(s);return s,c
def arr(s,n): return np.frombuffer(s.get_data(),np.uint8).reshape(n,s.get_stride()//4,4)[:,:n].astype(np.float32)/255
n=128;yy,xx=np.mgrid[0:n,0:n];X=(xx+.5)/n*2-1;Y=1-(yy+.5)/n*2;R=np.hypot(X,Y)
cells=[]
def cell(shade,core,a): cells.append(np.dstack([np.clip(shade,0,1),np.clip(core,0,1),np.zeros_like(a),np.clip(a,0,1)]))
g=np.clip(1-R,0,1)
cell(np.ones_like(g),g**3,g*g*(3-2*g))                                             #0 soft dot
s=np.clip(1-np.abs(X)/(.16*np.clip(1-np.abs(Y),0,1)**.7+1e-3),0,1)*(np.abs(Y)<.98); cell(np.ones_like(g),s**1.6,np.clip(s*2.2,0,1))      #1 spark: a needle (y along)
st=np.clip(.022/(np.abs(X)+.012)*(1-np.abs(Y))**2+.022/(np.abs(Y)+.012)*(1-np.abs(X))**2,0,3); D=(np.abs(X-Y)/1.41,np.abs(X+Y)/1.41)
st+=np.clip(.010/(D[0]+.012)*np.clip(1-R*1.5,0,1)**2+.010/(D[1]+.012)*np.clip(1-R*1.5,0,1)**2,0,2); st=np.clip(st*(1-R).clip(0,1)**.3,0,1); cell(np.ones_like(g),st**1.5,st)  #2 star
r=np.exp(-((R-.8)/.055)**2)+.35*np.clip((R-.25)/.55,0,1)**3*(R<.8); cell(np.ones_like(g),np.exp(-((R-.8)/.03)**2),r*(R<.98))   #3 shock ring
def facet(seed,k,squash=1,long=1,ice=False):
    rnd=random.Random(seed);S=2;m=n*S;s,c=surf(m);c.translate(m/2,m/2)
    pts=[]
    for i in range(k):
        a=(i+rnd.uniform(-.28,.28))/k*2*math.pi;q=rnd.uniform(.62,.88);pts.append((math.cos(a)*q*squash*m/2,math.sin(a)*q*long*m/2))
    cx,cy=rnd.uniform(-.18,.12)*m/2*squash,rnd.uniform(-.25,.0)*m/2
    for i in range(k):
        a,b=pts[i],pts[(i+1)%k];nx,ny=(a[0]+b[0])/2-cx,(a[1]+b[1])/2-cy;l=math.hypot(nx,ny)+1e-6
        v=.52+.42*(-ny/l*.85-nx/l*.5); 
        if ice: v=.55+.45*(-ny/l*.6-nx/l*.8)*(1 if i%2 else .4)
        c.move_to(cx,cy);c.line_to(*a);c.line_to(*b);c.close_path();c.set_source_rgb(v,v if ice else 0,0);c.fill_preserve();c.set_line_width(1.6);c.stroke()
    a=arr(s,m);a=cv2.resize(a,(n,n),interpolation=cv2.INTER_AREA);al=a[...,3];sh=np.where(al>0,a[...,2]/np.maximum(al,1e-3),0)
    core=np.clip((sh-.75)*4,0,1)*(1 if ice else 0);cell(sh,core,al)
for sd in (3,8,21,34): facet(sd,6 if sd%2 else 5)           #4-7 stone chips
facet(5,5,.20,1.05);facet(9,6,.15,1.08)                    #8-9 splinters
facet(12,5,.36,1.08,True);facet(17,6,.28,1.08,True)        #10-11 ice shards
def blob(seed,tail):
    rnd=np.random.RandomState(seed);an=np.arctan2(X,Y);e=.46+.035*np.sin(an*2+rnd.rand()*6)+.02*np.sin(an*5+rnd.rand()*6)
    q=np.hypot(X,np.where(Y>0,Y/(1+tail),Y)*1.05);a=np.clip((e*(1-.32*np.clip(Y,0,1)*tail)-q)*18,0,1)
    hi=np.exp(-(((X+.14)/.10)**2+((Y+.05)/.16)**2)); cell(.62+.3*np.clip(-Y,-1,1)*-1*.4+.4*hi,hi**2,a)
blob(1,.9);blob(4,.35)                                     #12-13 drops
fl=np.clip((.42-np.abs(X+.10*np.sin(Y*6))-.22*np.abs(Y))*9,0,1)*(np.abs(Y)<.85);cell(.6+.4*np.clip(X*2+.5,0,1),np.zeros_like(g),fl)  #14 ash flake
cell(np.ones_like(g),np.exp(-(R/.16)**2),np.clip(np.exp(-(R/.15)**2)+.42*np.clip(1-R,0,1)**2.4,0,1))     #15 mote with a halo
at=np.vstack([np.hstack(cells[i*4:i*4+4]) for i in range(4)]);im=(at*255+.5).astype(np.uint8);cv2.imwrite('bits.png',im[...,[2,1,0,3]])
# ---- marks
M=512
def noise(seed,f,oct=4,m=M):
    rnd=np.random.RandomState(seed);o=np.zeros((m,m),np.float32);w=.5;t=0
    for k in range(oct):
        g0=rnd.rand(f+3,f+3).astype(np.float32);o+=w*cv2.resize(g0,(m,m),interpolation=cv2.INTER_CUBIC);t+=w;w*=.5;f*=2
    return o/t
y,x=np.mgrid[0:M,0:M];u=(x+.5)/M*2-1;v=(y+.5)/M*2-1;r=np.hypot(u,v);an=np.arctan2(v,u)
def cracks(seed,n0,w0):
    rnd=random.Random(seed);S=2;s,c=surf(M*S);c.scale(S,S);c.translate(M/2,M/2);c.set_line_cap(cairo.LINE_CAP_ROUND);c.set_source_rgb(1,1,1)
    def run(px,py,a,L,w,d):
        while L>0 and w>.5:
            st=rnd.uniform(12,30);a2=a+rnd.uniform(-.55,.55);qx,qy=px+math.cos(a2)*st,py+math.sin(a2)*st
            nx,ny=-math.sin(a2),math.cos(a2);w2=w*.86
            c.move_to(px+nx*w/2,py+ny*w/2);c.line_to(qx+nx*w2/2,qy+ny*w2/2);c.line_to(qx-nx*w2/2,qy-ny*w2/2);c.line_to(px-nx*w/2,py-ny*w/2);c.close_path();c.fill()
            if rnd.random()<.33 and d<3: run(qx,qy,a2+rnd.choice([-1,1])*rnd.uniform(.5,1.1),L*.55,w*.6,d+1)
            px,py,w,L=qx,qy,w2,L-st
    for i in range(n0): run(0,0,i/n0*2*math.pi+rnd.uniform(-.3,.3),rnd.uniform(130,225),w0*rnd.uniform(.7,1.2),0)
    return cv2.resize(arr(s,M*S)[...,3],(M,M),interpolation=cv2.INTER_AREA)
ne=noise(3,7,5);nf=noise(9,14,4)
rays=noise(5,9,3);ang=cv2.remap(rays,((np.cos(an)*.32+.5)*(M-1)).astype(np.float32),((np.sin(an)*.32+.5)*(M-1)).astype(np.float32),cv2.INTER_LINEAR)
def tile(shade,glow,a): return np.dstack([np.clip(shade,0,1),np.clip(glow,0,1),np.zeros_like(a),np.clip(a,0,1)])
a=np.clip((.92+.35*(ang-.5)*2-r-(ne-.5)*.9)*2.0,0,1)*np.clip((1-r)*8,0,1);vein=np.clip(1-np.abs(nf-.5)*16,0,1)*np.clip((.75-r)*2.5,0,1)+.35*np.clip(.35-r,0,1)
scorch=tile(.10+.35*np.clip(r-.35,0,1)+.2*(nf-.5),vein,a*.96)
S_,c=surf(M);c.translate(M/2,M/2);rnd=random.Random(2);c.set_source_rgb(1,1,1);c.set_line_cap(cairo.LINE_CAP_ROUND)
def fern(px,py,a,L,w,d):
    k=max(3,int(L/(20 if d==0 else 13)))
    for i in range(k):
        qx,qy=px+math.cos(a)*L/k,py+math.sin(a)*L/k;c.set_line_width(max(.7,w*(1-i/k)));c.move_to(px,py);c.line_to(qx,qy);c.stroke()
        if d<2 and i>0:
            for sg in(-1,1): fern(qx,qy,a+sg*1.05,L*.40*(1-i/k)+5,w*.55,d+1)
        px,py=qx,qy
for i in range(9):
    a0=i/9*6.283+rnd.uniform(-.2,.2);fern(math.cos(a0)*26,math.sin(a0)*26,a0,rnd.uniform(135,212),5,0)
fr=arr(S_,M)[...,3];base=np.clip((.86-r-(ne-.5)*.7)*2.2,0,1)
frost=tile(.70+.3*fr+.2*(nf-.5),fr*.7,np.clip(base*.50*(.55+nf*.6)+fr*np.clip((1-r)*5,0,1)*.9,0,1))
ck=cracks(11,9,13);soft=cv2.GaussianBlur(ck,(0,0),7)
crack=tile(.10+.5*np.clip(soft-ck,0,1),ck,np.clip(ck+soft*.75*np.clip(1-r,0,1),0,1)*np.clip((1-r)*7,0,1))
sl=np.clip(1-np.abs(v+.10*np.sin(u*2.1)+(ne-.5)*.05)/(.045*np.clip(1-np.abs(u)/.93,0,1)**.6+1e-4),0,1);sb=cv2.GaussianBlur(sl.astype(np.float32),(0,0),5)
gouge=tile(.12+.75*np.clip(np.roll(sl,5,0)-sl,0,1)+.1,sl,np.clip(sl*1.5+sb*.5,0,1))
mk=np.vstack([np.hstack([scorch,frost]),np.hstack([crack,gouge])]);cv2.imwrite('marks.png',(mk*255+.5).astype(np.uint8)[...,[2,1,0,3]])
