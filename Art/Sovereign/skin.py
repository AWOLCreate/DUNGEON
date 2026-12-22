# The small surfaces of his harness as tiling pictures: hammered and polished steel, riveted mail, woven velvet, leather. The
# big forms, the edges, the borders and the damage are all in the mesh; what is worn, dirty or shaded is painted on its points
# (forge.py, bake.py). So these stay quiet: they are only seen from close by.
#   blender -b --factory-startup --python skin.py -- <Assets/Resources/Kista/Sovereign> [forge,mail,weave,leather,blade,crystal]
import sys,os,math
import numpy as np
PI=math.pi
def smooth(x):x=np.clip(x,0,1);return x*x*(3-2*x)
def lattice(n,f,seed,p=2):
    """Even noise that tiles: n pixels, f cells across."""
    g=np.random.RandomState(seed).rand(f,f);x=(np.arange(n)+.5)/n*f;i=np.floor(x).astype(int);t=x-i;t=t*t*t*(t*(t*6-15)+10);i0=i%f;i1=(i+1)%f
    a=g[i0][:,i0];b=g[i0][:,i1];c=g[i1][:,i0];d=g[i1][:,i1];ty=t[:,None];tx=t[None];return (a*(1-tx)+b*tx)*(1-ty)+(c*(1-tx)+d*tx)*ty
def fbm(n,f,seed,o=5,gain=.5):
    s=0;a=1;m=0
    for k in range(o):s=s+lattice(n,f*2**k,seed+k*17)*a;m+=a;a*=gain
    return s/m
def level(x,a,b):return np.clip((x-a)/(b-a),0,1)
def even(x):
    """Spread to use the whole range the same way everywhere."""
    r=np.argsort(np.argsort(x.ravel(),kind='stable'),kind='stable').reshape(x.shape);return r/(x.size-1)
def blur(x,s):
    n=x.shape[0];f=np.fft.fftfreq(n)*n;g=np.exp(-2*(PI*s/n)**2*(f[:,None]**2+f[None]**2));return np.real(np.fft.ifft2(np.fft.fft2(x)*g))
def normal(h,per):
    """h in pixels of height; per scales how steep it reads. Y up, the way Unity wants it."""
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5*per;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5*per;z=np.ones_like(h);l=np.sqrt(dx*dx+dy*dy+1);return np.stack([-dx/l,-dy/l,z/l],-1)*.5+.5
def lines(n,count,seed,long=(.05,.35),wide=(.5,1.2),bend=.10,way=None,spread=.35):
    """Hairlines: thin arcs laid across the tile, each fading at its ends."""
    r=np.random.RandomState(seed);out=np.zeros((n,n))
    for _ in range(count):
        L=r.uniform(*long)**1.0*n;a=r.uniform(0,PI) if way is None else way+r.normal()*spread;x,y=r.rand(2)*n;k=int(L*1.6)+2;t=np.linspace(-.5,.5,k);c=r.normal()*bend
        px=x+np.cos(a+c*t)*t*L;py=y+np.sin(a+c*t)*t*L;w=r.uniform(*wide);s=(1-np.abs(t*2)**3)*r.uniform(.25,1)**1.6
        for ox in range(-1,2):
            for oy in range(-1,2):
                ix=np.floor(px).astype(int)+ox;iy=np.floor(py).astype(int)+oy;d=np.hypot(px-ix-.5,py-iy-.5);v=s*np.clip(1.1-d/w,0,1);np.maximum.at(out,(iy%n,ix%n),v)
    return out
def save(path,a):
    import bpy
    a=np.clip(np.asarray(a,float),0,1);n,m=a.shape[:2];q=np.ones((n,m,4));q[...,:a.shape[2]]=a;q[...,3]=np.maximum(q[...,3],.02)
    im=bpy.data.images.new(os.path.basename(path),m,n,alpha=True,float_buffer=False);im.colorspace_settings.name='Non-Color';im.alpha_mode='CHANNEL_PACKED';im.pixels.foreach_set(q.astype(np.float32).ravel());im.filepath_raw=path;im.file_format='PNG';im.save();bpy.data.images.remove(im);print('SKIN',os.path.basename(path),m,n)

# ---------------------------------------------------------------- plate: r hairlines, g slow drift of the polish, b what breaks an edge up, a grain
def forge(out,n=1024):
    hair=np.maximum(lines(n,210,1,(.04,.30),(.5,.95)),.55*lines(n,520,2,(.02,.09),(.5,.8)))
    drift=even(blur(fbm(n,3,5,3),14));crumb=even(fbm(n,14,9,5,.62));grain=even(fbm(n,96,13,3,.7))
    save(out+'/Royal_Forge.png',np.stack([hair,drift,crumb,grain],-1))
    # Planished: shallow dishes where the hammer fell, run together and polished over.
    r=np.random.RandomState(3);k=11;p=(np.stack(np.meshgrid(np.arange(k),np.arange(k)),-1).reshape(-1,2)+r.rand(k*k,2)*.95)/k;y,x=np.mgrid[0:n,0:n]/n;best=np.full((n,n),9.)
    for a,b in p:
        dx=np.abs(x-a);dx=np.minimum(dx,1-dx);dy=np.abs(y-b);dy=np.minimum(dy,1-dy);best=np.minimum(best,dx*dx+dy*dy)
    dish=blur(np.sqrt(best)*k,9);h=dish*7.5+blur(fbm(n,6,21,3),5)*7-hair*.34+grain*.05
    save(out+'/Royal_Forge_N.png',normal(h,1.))
# ---------------------------------------------------------------- mail: every ring its own, four through each
def mail(out,n=1024,c=10,rows=10):
    """c rings across. r how much metal, g shade between the rings, b the brightness of each ring, a height."""
    px=n/c;R=px*.60;r=px*.118;H=np.full((n,n),-1e9);who=np.zeros((n,n));yy,xx=np.mgrid[0:n,0:n]+.5;rng=np.random.RandomState(8);vs=n/rows
    for j in range(rows):
        lean=1 if j%2 else -1
        for i in range(c):
            cx=(i+.5*(j%2))*px+rng.normal()*px*.012;cy=(j+.5)*vs+rng.normal()*px*.012;dx=(xx-cx+n/2)%n-n/2;dy=(yy-cy+n/2)%n-n/2;m=(np.abs(dx)<R+r+2)&(np.abs(dy)<R+r+2)
            d=np.hypot(dx[m],dy[m]*1.02);t=r*r-(d-R)**2;k=t>0;z=np.where(k,np.sqrt(np.maximum(t,0)),-1e9)+dx[m]*0+lean*dy[m]*.36+dx[m]*.10
            # the rivet, on the lap of the ring
            a=np.arctan2(dy[m],dx[m]);l=np.exp(-((a-(-PI/2))/.20)**2);z=np.where(k,z+l*r*.45,z)
            h=H[m];w=z>h;h[w]=z[w];H[m]=h;q=who[m];q[w]=rng.rand();who[m]=q
    metal=H>-1e8;base=-R*.55;h=np.where(metal,H,base);ao=smooth(level(h-blur(h,px*.22),-r*2.2,r*.9))*.8+.2;ao=np.where(metal,ao,ao*.25)
    save(out+'/Royal_Mail.png',np.stack([blur(metal*1.,.7),ao,who,level(h,base,H.max())],-1));save(out+'/Royal_Mail_N.png',normal(blur(h,.8),.55))
# ---------------------------------------------------------------- velvet over a twill: r thread brightness, g shade between threads, b nap, a slubs
def weave(out,n=1024,c=48):
    y,x=np.mgrid[0:n,0:n]/n*c;i=np.floor(x).astype(int);j=np.floor(y).astype(int);fx=x-i-.5;fy=y-j-.5
    over=((i+j)%4)<2;r=np.random.RandomState(4);wx=r.rand(c);wy=r.rand(c)
    # warp runs up, weft across; a thread dives under where the other rides over it
    u=((i+j)%4+fy+.5)/2;v=((i+j)%4+fx+.5-2)/2;warp=np.where(over,np.sqrt(np.clip(1-(fx*1.9)**2,0,1))*(.45+.55*np.sin(PI*np.clip(((j+i)%4+.5+fy*.0)/2,0,1))),0);weft=np.where(~over,np.sqrt(np.clip(1-(fy*1.9)**2,0,1))*(.45+.55*np.sin(PI*np.clip((((j+i)%4)-2+.5)/2,0,1))),0)
    h=np.maximum(warp,weft);twist=.10*np.sin((x+y*1.0)*2*PI*2.0)*over+.10*np.sin((x*1.0-y)*2*PI*2.0)*~over;h=h+twist*h;h=blur(h,1.6);h=(h-h.min())/(h.max()-h.min())
    slub=even(fbm(n,8,31,4))
    tone=np.where(over,wx[i],wy[j])*.5+.5*slub;nap=even(fbm(n,64,41,3,.7))
    save(out+'/Royal_Weave.png',np.stack([tone,.35+.65*smooth(h*1.15),nap,slub],-1));save(out+'/Royal_Weave_N.png',normal(h*5.5+blur(slub,3)*5,.55))
def leather(out,n=512):
    r=np.random.RandomState(6);k=26;p=(np.stack(np.meshgrid(np.arange(k),np.arange(k)),-1).reshape(-1,2)+r.rand(k*k,2))/k;y,x=np.mgrid[0:n,0:n]/n;a=np.full((n,n),9.);b=a.copy()
    for q in p:
        dx=np.abs(x-q[0]);dx=np.minimum(dx,1-dx);dy=np.abs(y-q[1]);dy=np.minimum(dy,1-dy);d=np.sqrt(dx*dx+dy*dy)*k;b=np.where(d<a,a,np.minimum(b,d));a=np.minimum(a,d)
    grain=smooth(level(b-a,.0,.30));fold=lines(n,34,12,(.10,.45),(1.2,2.4),.5);h=blur(grain,.8)*2.0-fold*2.2+fbm(n,5,14,3)*5
    save(out+'/Royal_Leather.png',np.stack([even(fbm(n,7,15,4)),.55+.45*grain*(1-fold*.7),fold,even(fbm(n,60,16,2))],-1));save(out+'/Royal_Leather_N.png',normal(h,.8))
# ---------------------------------------------------------------- the blade: stoned along its length, then polished
def blade(out,n=512):
    r=np.random.RandomState(9);x=np.arange(n)/n;q=sum(np.interp(x,np.arange(k+1)/k,np.append(v:=r.rand(k),v[0]))*a for k,a in((9,.5),(41,.35),(170,.4),(512,.35)));q=np.tile(q[:,None],(1,n));run=lines(n,150,10,(.15,.7),(.5,.9),.02,0,.02);q=even(q+.25*fbm(n,6,19,3));nick=lines(n,26,11,(.02,.06),(.6,1.1),.1)
    q,run,nick=q.T,run.T,nick.T     # v runs along the blade, and so does the stone
    save(out+'/Royal_Blade.png',np.stack([np.maximum(run*.7,nick),q,even(fbm(n,12,20,4)),even(fbm(n,5,22,3))],-1));save(out+'/Royal_Blade_N.png',normal(q*.55-run*.3-nick*.8+blur(fbm(n,3,23,2),8)*5,1.))
# ---------------------------------------------------------------- inside the sapphire: r cracks, g clouds, b specks, a the wide faces of old breaks
def crystal(out,n=1024):
    r=np.random.RandomState(27);y,x=np.mgrid[0:n,0:n]/n;w1=(fbm(n,3,51,4)-.5)*.16;w2=(fbm(n,3,52,4)-.5)*.16;X=(x+w1)%1;Y=(y+w2)%1
    def cells(k,seed):
        q=np.random.RandomState(seed);p=(np.stack(np.meshgrid(np.arange(k),np.arange(k)),-1).reshape(-1,2)+q.rand(k*k,2))/k;t=q.rand(k*k);a=np.full((n,n),9.);b=a.copy();who=np.zeros((n,n))
        for i,c in enumerate(p):
            dx=np.abs(X-c[0]);dx=np.minimum(dx,1-dx);dy=np.abs(Y-c[1]);dy=np.minimum(dy,1-dy);d=np.sqrt(dx*dx+dy*dy)*k;m=d<a;b=np.where(m,a,np.minimum(b,d));who=np.where(m,t[i],who);a=np.minimum(a,d)
        return b-a,who
    e,_=cells(3,28);f,tone=cells(6,29);keep=smooth(level(fbm(n,4,53,3),.40,.58));crack=np.maximum(1-smooth(level(e,0,.030)),(1-smooth(level(f,0,.030)))*keep*.8)*(.45+.55*fbm(n,20,54,3)/.6)
    cloud=even(blur(fbm(n,3,55,5,.55),2));speck=np.zeros((n,n));k=260;px=r.randint(0,n,k);py=r.randint(0,n,k);speck[py,px]=r.rand(k)**2;speck=blur(speck,1.6);speck/=speck.max()
    save(out+'/Royal_Crystal.png',np.stack([np.clip(crack,0,1),cloud,speck,tone],-1))
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:];os.makedirs(a[0],exist_ok=True)
    for f in (a[1].split(',') if len(a)>1 else ['forge','mail','weave','leather','blade','crystal']):globals()[f](a[0])
