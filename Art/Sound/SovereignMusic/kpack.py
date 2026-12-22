"""Master every piece to a full-peak file, print the volume that puts it back in proportion, and check loops and growth."""
import os,json,numpy as np,soundfile as sf,pyloudnorm as pl
from scipy.signal import stft
from mix import limit,bands
SR=48000; mt=pl.Meter(SR); O='/root/w/kout/'; os.makedirs(O,exist_ok=True)
NM=dict(rise='Rise',s1='Stage1_ForgottenKing',s2='Stage2_OldBlade',turn='Awakening',s3='Stage3_Unbound',s4='Stage4_DeadGuard',s5='Stage5_Coronation',sw1='Switch_Old',sw2='Switch_Unbound',death='Death')
LU=dict(rise=-20,s1=-19.2,s2=-16.2,turn=-11.8,s3=-13.,s4=-11.6,s5=-10.2,sw1=-20,sw2=-15,death=-17); V={}
def flux(m):
    _,_,Z=stft(m,SR,nperseg=1024,noverlap=784); return np.maximum(0,np.diff(np.log1p(200*np.abs(Z)),axis=1)).sum(0).mean()
def tail(x,f): f=int(f*SR); x[-f:]*=np.cos(np.linspace(0,np.pi/2,f))[:,None]**2; return x
if __name__=='__main__':
    for k,n in NM.items():
        x=np.load(f'/root/w/k_{k}.npy').astype('f8'); ref=x[int(2.35*SR):int(4.49*SR)] if k=='turn' else x[:int(3*SR)] if k in('death','sw1','sw2') else x
        if k in('s3','s4'):      # stages open as strong as they go on
            u=np.arange(len(x))/67500; x*=10**(np.interp(u,[0,7.5,8.2,31.5,32],[1.6,1.2,0,0,1.6] if k=='s4' else [1.,1.,.6,0,1.])/20)[:,None]
        x=np.tanh(x*10**((LU[k]-mt.integrated_loudness(ref))/20)*1.2)/1.2; x=limit(x,.82)
        if k[0]!='s' or k[:2]=='sw': x=tail(x,{'death':4,'rise':2.5,'turn':2.5}.get(k,2)); x[:96]*=np.linspace(0,1,96)[:,None]
        pk=np.abs(x).max(); V[k]=pk/.82*{'sw1':.65,'sw2':.68}.get(k,1); y=x*.82/pk; sf.write(O+n+'.wav',y,SR,subtype='PCM_16'); m=x.mean(1); loop=k in('s1','s2','s3','s4','s5')
        st=np.abs(np.diff(y,axis=0)).max(1); q=len(m)//4; print(n,len(x),len(x)/SR,'LUFS %.1f'%mt.integrated_loudness(x),'vol %.2f'%V[k],('seam step %.3f, 99.9%% of steps under %.3f, bars %g'%(np.abs(y[0]-y[-1]).max(),np.quantile(st,.999),len(x)/(135000 if k in('s1','s2') else 67500)) if loop else ''),'flux %.1f'%flux(m),'quarters',[round(float(mt.integrated_loudness(x[i*q:(i+1)*q])),1) for i in range(4)] if loop else '','\n   ',[float(b) for b in bands(x)])
    M=max(V.values()); V={k:round(v/M,2) for k,v in V.items()}; print(V); json.dump(V,open(O+'vol.json','w'))
