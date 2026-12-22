import sys,os,glob,numpy as np,soundfile as sf,pyloudnorm as pyln
from concurrent.futures import ThreadPoolExecutor
from scipy.ndimage import maximum_filter1d,uniform_filter1d
from scipy import fft as sfft
from engine import SR,hall,eq
#        dB   pan  width wet(dB) hp   lp    bells
M={'horn':(0,-.22,.8,-5,70,9000,((350,-1.5,.7),(2600,-1,.6))),'horn2':(-5,-.3,.9,-4,110,7000,((350,-2,.7),)),'tbn':(-2,.25,.7,-7,60,9000,((2800,-2,.6),)),'tpt':(-3.5,.12,.7,-5,160,7500,((3200,-4,.6),(1200,-1,.5))),'tuba':(0.5,.12,.5,-8,38,5000,((200,-1.5,.6),)),
'horn_st':(-2.0,-.22,.8,-7,80,9000,()),'tbn_st':(-1.0,.25,.7,-9,60,9000,((2800,-2,.6),)),'tpt_st':(-5.0,.12,.7,-6,160,7500,((3200,-3,.6),)),'tuba_st':(0.5,.1,.5,-10,36,5000,()),
'vn':(-3.0,-.35,.9,-4,180,9000,((3200,-3.5,.6),(1000,-1,.6))),'va':(-4,.05,.9,-5,140,9000,((3000,-3,.6),)),'vc':(-3,.3,.8,-6,60,9000,((300,-1.5,.7),)),'cb':(2.0,.3,.5,-10,34,5000,((160,-1.5,.6),)),
'vn_tr':(-10,-.35,1,-3,220,7500,((3200,-3,.6),)),'va_tr':(-9,.05,1,-4,150,7500,()),
'vc_sp':(0.0,.3,.8,-9,60,8500,((300,-1,.7),)),'cb_sp':(2.5,.25,.5,-11,34,6000,()),'va_sp':(-6,-.05,1,-8,150,8500,((3000,-2,.6),)),'vn_sp':(-9,-.35,1,-7,200,8500,((3200,-3,.6),)),
'cb_pz':(1.0,.25,.5,-8,34,6000,()),'vc_pz':(-1.0,.3,.8,-6,60,8000,()),'harp':(-4,-.4,.9,-3,70,9000,()),'ob':(-4.0,.0,.6,-4,200,8000,((3000,-3,.6),)),'bsn':(-5.0,.1,.6,-6,70,7000,()),
'bd':(2.0,0,.8,-9,28,6000,()),'giant':(-1.0,-.1,.9,-8,35,6000,((300,-2,.8),)),'tenor':(-5.0,.15,.9,-7,70,7000,((400,-2,.8),)),'timp':(0.0,-.12,.8,-7,38,6000,()),'timproll':(-3.0,-.12,.8,-6,38,5000,()),'anvil':(-13.0,.35,.7,-4,150,5000,((3200,-5,.7),)),
'crash':(-9.0,.2,1,-6,200,8500,((3500,-4,.8),)),'gong':(-7.0,-.3,1,-5,60,6000,()),'swell':(-9.0,.2,1,-6,200,8000,((3500,-4,.8),)),'bell':(-8.0,-.35,.8,-2,120,6000,((3000,-3,.7),)),
'choir':(-2.5,0,1,-1,130,8000,((2800,-2,.6),)),'women':(-2.5,-.12,.9,-1,220,8000,((2800,-2.5,.6),)),'men':(0,.12,.9,-2,80,8000,()),'organ':(-7.0,0,1,-3,90,6000,((2500,-3,.7),)),'pedal':(-2.0,0,.7,-6,32,3000,())}
FULL={}
def stem(f):
    part=os.path.basename(f)[:-4].split('_',1)[1]; g,pan,w,wet,hp,lp,b=M[part]; x=np.load(f); m=x.mean(1,keepdims=True); x=m+(x-m)*w; x=x*np.array([np.cos((pan+1)*np.pi/4),np.sin((pan+1)*np.pi/4)],'f4')*2**.5
    X=sfft.rfft(x.astype('f4'),axis=0,workers=1); H=eq(len(x),hp,lp,b)*10**(g/20); return part,(X*H).astype('c8'),10**(wet/20)
def master(x,target,thr=-17,ratio=1.8,ceil=.82):
    N=len(x); k=np.sqrt(uniform_filter1d((x**2).mean(1),int(.08*SR),mode='wrap')); x=x*(10**(target/20)/np.sqrt((x**2).mean())); k=np.sqrt(uniform_filter1d((x**2).mean(1),int(.08*SR),mode='wrap')); L=20*np.log10(k+1e-6)
    gr=np.minimum(0,(thr-L)*(1-1/ratio)); gr=uniform_filter1d(gr,int(.15*SR),mode='wrap'); x=x*10**(gr/20)[:,None]; x*=10**(target/20)/np.sqrt((x**2).mean())
    return limit(x,ceil),float(gr.min())
def limit(x,c):
    p=maximum_filter1d(np.abs(x).max(1),481,mode='wrap'); g=np.minimum(1,c/np.maximum(p,1e-9)); g=uniform_filter1d(g,241,mode='wrap'); return x*g[:,None]
def bands(x):
    m=x.mean(1); n=len(m)//8192*8192; P=(np.abs(np.fft.rfft(m[:n].reshape(-1,8192)*np.hanning(8192)))**2).mean(0); fr=np.fft.rfftfreq(8192,1/SR)
    return [round(float(10*np.log10(P[(fr>=a)&(fr<b)].sum()/P.sum())),1) for a,b in ((30,80),(80,160),(160,320),(320,640),(640,1250),(1250,2500),(2500,5000),(5000,10000),(10000,20000))]
def narrow(x,N):
    f=np.fft.rfftfreq(N,1/SR); m=x.mean(1); d=(x[:,0]-x[:,1])/2; d=sfft.irfft(sfft.rfft(d)*(.72-.55/(1+(f/150)**4)),N); return np.stack([m+d,m-d],1).astype('f8')
def piece(p):
    fs=sorted(glob.glob(f'/root/w/stems/{p}_*.npy')); N=len(np.load(fs[0],mmap_mode='r')); IR=hall(N); dry=0; wet=0; meter=pyln.Meter(SR); lv={}
    with ThreadPoolExecutor(3) as ex:
        for part,X,w in ex.map(stem,fs):
            dry=dry+X; wet=wet+X*w
            y=sfft.irfft(X,N,axis=0,workers=1); lv[part]=round(meter.integrated_loudness(y),1)
    out=sfft.irfft((dry+wet*IR.astype('c8'))*eq(N,*((58,15000,((3300,-1,.7),(95,-4.5,.6),(720,-1.5,.35),(240,1.,.5))) if p[0]!='o' and p not in('shift','last') else (30,15000,((3300,-1,.7),)))),N,axis=0,workers=2); return narrow(out,N),lv
if __name__=='__main__':
    p=sys.argv[1]; x,lv=piece(p); print(p,'stem LUFS',dict(sorted(lv.items(),key=lambda z:-z[1]))); np.save(f'/root/w/mix_{p}.npy',x.astype('f4')); print(p,'bands',bands(x))
