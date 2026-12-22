# The close surfaces of the hall as tiling pictures: tooled ashlar, trodden paving, polished basalt, cast bronze; and the
# cloth of the banners. Blocks, edges, wear and shade are in the mesh; these carry only what is smaller than a finger.
#   blender -b --factory-startup --python grain.py -- <folder> [dressed,paved,polished,cast,banner]
# Every picture: red and green lean of the surface, blue its height (half is level), alpha a slow mottling.
import sys,os,math
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HERE,os.path.join(HERE,'..','Sovereign')];sys.dont_write_bytecode=True
from skin import smooth,lattice,fbm,level,even,blur,save
PI=math.pi
def lean(h,mm,gain=1.):
    """h: height in millimetres; mm: millimetres across one pixel. Y up."""
    k=gain/(2*mm);dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*k;l=np.sqrt(dx*dx+dy*dy+1);return -dx/l*.5+.5,-dy/l*.5+.5
def strokes(n,count,seed,long,wide,way,spread,ragged=.0,field=None):
    """Tool marks: each a shallow groove that starts hard and runs out. Depth 0..1."""
    r=np.random.RandomState(seed);out=np.zeros((n,n))
    for _ in range(count):
        L=r.uniform(*long);x,y=r.rand(2)*n;a=way+r.normal()*spread+(0 if field is None else field[int(y),int(x)]);w=r.uniform(*wide);k=int(L*1.3)+2;t=np.linspace(0,1,k);c=r.normal()*.10
        px=x+np.cos(a+c*t)*t*L;py=y+np.sin(a+c*t)*t*L;d0=np.minimum(1,t*7)*(1-t)**.55*r.uniform(.45,1.);R=int(math.ceil(w+1))
        for ox in range(-R,R+1):
            for oy in range(-R,R+1):
                ix=np.floor(px).astype(int)+ox;iy=np.floor(py).astype(int)+oy;q=np.hypot(px-ix-.5,py-iy-.5)/w;v=d0*np.clip(1-q*q,0,1);np.maximum.at(out,(iy%n,ix%n),v)
    return out
def pits(n,count,seed,size,p=2.2):
    """Small holes where grains have fallen out; most are tiny."""
    r=np.random.RandomState(seed);out=np.zeros((n,n))
    for _ in range(count):
        x,y=r.rand(2)*n;R=size[0]+(size[1]-size[0])*r.rand()**p;k=int(R*1.6)+2;yy,xx=np.mgrid[-k:k+1,-k:k+1];a=r.uniform(0,PI);e=r.uniform(.6,1);ph=r.uniform(0,6,2);u=(xx*math.cos(a)+yy*math.sin(a));v=(-xx*math.sin(a)+yy*math.cos(a))/e;th=np.arctan2(v,u);q=np.hypot(u,v)/(R*(1+.22*np.sin(th*3+ph[0])+.12*np.sin(th*5+ph[1])));d=R*np.clip(1-q**2.4,0,1)
        iy=(int(y)+yy)%n;ix=(int(x)+xx)%n;np.maximum.at(out,(iy,ix),d)
    return out
def cracks(n,count,seed,length,turn=.35,wide=1.1):
    """Hair cracks that wander and fork."""
    r=np.random.RandomState(seed);out=np.zeros((n,n))
    def run(x,y,a,L,w,deep):
        px=[];py=[];b=a
        for i in range(int(L)):
            b+=r.normal()*turn*.35;b+=(a-b)*.03;x+=math.cos(b);y+=math.sin(b);px.append(x);py.append(y)
            if r.rand()<.004 and deep<2:run(x,y,b+r.choice([-1,1])*r.uniform(.4,1.),L*r.uniform(.2,.5)*(1-i/L),w*.8,deep+1)
        px=np.array(px);py=np.array(py);t=np.linspace(0,1,len(px));s=np.minimum(1,(1-t)*3)*np.minimum(1,t*8+.3)
        for ox in range(-2,3):
            for oy in range(-2,3):
                ix=np.floor(px).astype(int)+ox;iy=np.floor(py).astype(int)+oy;q=np.hypot(px-ix-.5,py-iy-.5);np.maximum.at(out,(iy%n,ix%n),s*np.clip(1.25-q/w,0,1))
    for _ in range(count):run(*(r.rand(2)*n),r.uniform(0,2*PI),r.uniform(*length),wide,0)
    return out
def pack(path,h,mm,mottle,gain=1.,local=9,span=1.6):
    x,y=lean(h,mm,gain);save(path,np.stack([x,y,np.clip(.5+(h-blur(h,local))/span*.5,0,1),mottle],-1))
def dressed(out,n=1024):
    """1.3 m of a wall: struck off with a toothed chisel, the marks half weathered away."""
    mm=1300/n;f=(fbm(n,3,7,2)-.5)*1.1;a=strokes(n,3300,1,(46,120),(1.7,2.9),.62,.07,field=f);b=strokes(n,900,2,(18,50),(2.2,4.),-.35,.25)
    keep=smooth(level(even(fbm(n,5,11,4)),.18,.75));p=pits(n,900,3,(.8,5.5),3.2);c=cracks(n,3,24,(240,620))
    h=-(a*.95*(.18+.82*keep)+b*.7*(1-keep)*.8)+(even(fbm(n,7,5,5,.55))-.5)*1.5+(fbm(n,90,13,3,.75)-.5)*.75-p*.42-c*1.5
    bed=np.repeat(lattice(n,16,31)[:,:1],n,1)*.0+fbm(n,4,33,5,.6);pack(out+'/Hall_Dressed.png',h,mm,even(bed),1.25)
def paved(out,n=1024):
    """1.6 m of floor: centuries of feet. The high places shine a little, the low ones keep their tooling and their dirt."""
    mm=1600/n;low=even(fbm(n,5,51,5,.52));a=strokes(n,1700,52,(40,110),(1.6,2.6),.9,.10);p=pits(n,1500,53,(.8,6.5),3.);s=strokes(n,170,54,(60,300),(.6,.95),0,1.6);c=cracks(n,4,60,(260,700))
    keep=smooth(level(1-low,.45,.95));h=(low-.5)*2.4-a*.8*keep-p*.45*(.4+.6*keep)-s*.28*(1-keep*.6)-c*1.7+(fbm(n,80,55,3,.7)-.5)*.5*(.35+.65*keep)
    pack(out+'/Hall_Paved.png',h,mm,np.clip(1-keep*.75-p/3.-c*.8+(even(fbm(n,9,57,4))-.5)*.35-.12,0,1),1.1,11,1.9)
def polished(out,n=1024):
    """1.6 m of black basalt, once like glass: hair cracks, tiny bubbles, a haze of fine scratches where people walked."""
    mm=1600/n;p=pits(n,420,71,(.7,3.6),4.);s=strokes(n,520,72,(40,260),(.5,.8),0,1.6);c=cracks(n,5,73,(300,900),.30,.95);h=(even(fbm(n,4,74,3))-.5)*.7-p*.40-s*.10-c*1.3+(fbm(n,120,75,2,.8)-.5)*.10
    pack(out+'/Hall_Polished.png',h,mm,np.clip(even(fbm(n,5,76,5,.55))*.75+.25-s*.25-c*.7-p*.2,0,1),1.,9,1.2)
def cast(out,n=1024):
    """0.8 m of bronze: poured, chased with a small hammer, handled, then left alone. Alpha: where the green has crept."""
    mm=800/n;r=np.random.RandomState(81);k=26;q=(np.stack(np.meshgrid(np.arange(k),np.arange(k)),-1).reshape(-1,2)+r.rand(k*k,2)*.95)/k;y,x=np.mgrid[0:n,0:n]/n;best=np.full((n,n),9.)
    for a,b in q:
        dx=np.abs(x-a);dx=np.minimum(dx,1-dx);dy=np.abs(y-b);dy=np.minimum(dy,1-dy);best=np.minimum(best,dx*dx+dy*dy)
    dish=blur(np.sqrt(best)*k,4);p=pits(n,700,82,(.7,3.4),3.);s=strokes(n,260,83,(30,160),(.5,.9),.4,1.);h=dish*.55+(fbm(n,40,84,4,.6)-.5)*.7-p*.35-s*.12
    pack(out+'/Hall_Cast.png',h,mm,np.clip(even(fbm(n,6,85,5,.6))*.8+(p>0)*.25,0,1),1.,8,.9)
def inside(poly,x,y):
    """How much of each pixel an outline covers (its edge softened over one pixel)."""
    P=np.asarray(poly,float);n=len(P);w=np.zeros(x.shape,bool);d=np.full(x.shape,1e9)
    for i in range(n):
        a,b=P[i],P[(i+1)%n];e=b-a;t=np.clip(((x-a[0])*e[0]+(y-a[1])*e[1])/max(e@e,1e-12),0,1);d=np.minimum(d,np.hypot(x-a[0]-t*e[0],y-a[1]-t*e[1]))
        c=((a[1]>y)!=(b[1]>y))&(x<(b[0]-a[0])*(y-a[1])/((b[1]-a[1]) if b[1]!=a[1] else 1e-12)+a[0]);w^=c
    return w,d
def banner(out,n=512,m=1536):
    """The cloth of a banner, 1.5 m by 5.4 m, from its rod (top row) down: the crown and its twelve rays in gold thread, a border,
    a pattern of small crowns woven into the ground. Blue: gold thread; alpha: the woven pattern."""
    from floor import crown
    W,H=1.52,5.4;x,y=np.meshgrid((np.arange(n)+.5)/n*W-W/2,(np.arange(m)+.5)/m*H);px=W/n;gold=np.zeros((m,n));lift=np.zeros((m,n))
    def put(w,d,h=1.,soft=.012):
        nonlocal gold,lift
        s=np.where(w,1,-1)*d;g=np.clip(s/px+.5,0,1);gold=np.maximum(gold,g);lift=np.maximum(lift,np.where(w,np.minimum(1,.35+d/soft*.65),0)*h)
    def poly(q,**k):put(*inside(q,x,y),**k)
    # The border: two lines with a row of lozenges between them, along the sides and over the hem.
    e=np.minimum(W/2-np.abs(x),H-y);e2=np.minimum(e,y-.02)
    for a,b in((.045,.062),(.150,.167)):s=np.minimum(e2-a,b-e2);put(s>0,np.abs(s),soft=.006)
    for s in(-1,1):
        for i in range(54):
            c=.115+i*.10
            if c<H-.12:put((np.abs(x-s*(W/2-.106))/.026+np.abs(y-c)/.040)<1,np.abs(1-(np.abs(x-s*(W/2-.106))/.026+np.abs(y-c)/.040))*.02,soft=.010)
    # The crown, twelve rays over it, a sword under it.
    cy=1.62;K=crown((0,0),.40)
    for g in K:poly(np.asarray(g)*[1,-1]+[0,cy])
    for i in range(12):
        a=math.radians(-82.5+i*15);r0,r1=.60,(1.02 if i%2 else .88);d=np.array([math.sin(a),-math.cos(a)]);s=np.array([-d[1],d[0]]);c=np.array([0,cy+.10]);poly([c+d*r0-s*.012,c+d*(r0+.10)-s*.026,c+d*r1,c+d*(r0+.10)+s*.026,c+d*r0+s*.012])
    top=cy+.42;poly([(-.045,top+.62),(-.038,top+2.02),(0,top+2.20),(.038,top+2.02),(.045,top+.62)]);poly([(-.36,top+.50),(-.33,top+.62),(-.05,top+.60),(.05,top+.60),(.33,top+.62),(.36,top+.50),(.20,top+.545),(-.20,top+.545)]);poly([(-.030,top+.10),(-.030,top+.56),(.030,top+.56),(.030,top+.10)]);t=np.arange(20)*PI/10;poly(np.stack([.058*np.cos(t),top+.055+.058*np.sin(t)],1))
    for s in(-1,1):
        for i in range(5):
            c=np.array([s*(.20+.05*math.sin(i*1.1)),top+.86+i*.25]);t=np.linspace(0,1,9);l=.17;w=.045*np.sin(t*PI)**.8;q=np.stack([s*t*l*.75,-t*l],1);v=np.array([.8,.6*s]);poly(np.concatenate([c+q+v*w[:,None],(c+q-v*w[:,None])[::-1]]))
    # The woven ground: small crowns in lozenges.
    u=(x/.19)%1-.5;v=(y/.27+.5*(np.floor(x/.19)%2))%1-.5;damask=np.maximum(np.clip((.055-np.abs(np.abs(u)+np.abs(v)-.46))*22,0,1),np.clip((np.minimum(.16-np.abs(u),np.minimum(v+.02,.13-v))+np.where(np.abs(np.abs(u)-.08)<.05,.0,.0))*24,0,1));damask=np.maximum(damask,np.clip((.16-np.abs(u)-np.maximum(0,-v-.0)*0)*30,0,1)*np.clip((v+.16+.10*np.abs(np.sin(u*PI*6.2)))*30,0,1)*np.clip((.02-v)*30,0,1));damask*=1-np.clip(gold*2,0,1)*1.
    # Gold thread is laid side by side and couched down; the nap of the ground is finer.
    st=.5+.5*np.sin((x*.8+y*.6)/.0065*2*PI*.5);h=lift*(2.2+.5*st*(gold>.5))+damask*.35;r=np.random.RandomState(5);g=blur_rect(r.rand(m,n),1.);h=h+(g-.5)*.8
    a,b=lean(h,px*1000,1.);save(out+'/Hall_Banner.png',np.stack([a,b,gold,damask],-1)[::-1])
def blur_rect(x,s):
    fx=np.fft.fftfreq(x.shape[1]);fy=np.fft.fftfreq(x.shape[0]);g=np.exp(-2*(PI*s)**2*(fy[:,None]**2+fx[None]**2));return np.real(np.fft.ifft2(np.fft.fft2(x)*g))
def show(out):
    """Each picture lit from low on one side, two tiles across, to judge it by."""
    import bpy
    for f in sorted(os.listdir(out)):
        if not f.startswith('Hall_') or not f.endswith('.png'):continue
        im=bpy.data.images.load(out+'/'+f);im.colorspace_settings.name='Non-Color';w,h=im.size;q=np.empty(w*h*4,np.float32);im.pixels.foreach_get(q);q=q.reshape(h,w,4);nx,ny=q[...,0]*2-1,q[...,1]*2-1;nz=np.sqrt(np.clip(1-nx*nx-ny*ny,0,1));L=np.array([-.75,.45,.48]);L/=np.linalg.norm(L);s=np.clip(nx*L[0]+ny*L[1]+nz*L[2],0,1);c=s*(.75+.3*(q[...,2]-.5)+.25*(q[...,3]-.5))
        if 'Banner' in f:c=c*(1+1.2*q[...,2]);c=c[::2,::2]
        else:c=np.tile(c,(1,2))[:h]
        o=np.ones((*c.shape,4),np.float32);o[...,:3]=np.clip(c*1.15,0,1)[...,None]**(1/2.2);k=bpy.data.images.new('v',c.shape[1],c.shape[0]);k.colorspace_settings.name='Non-Color';k.pixels.foreach_set(o.ravel());os.makedirs(out+'/look',exist_ok=True);k.filepath_raw=out+'/look/'+f[5:];k.file_format='PNG';k.save()
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:];os.makedirs(a[0],exist_ok=True)
    for k in (a[1] if len(a)>1 else 'dressed,paved,polished,cast,banner').split(','):globals()[k](a[0])
    show(a[0])
