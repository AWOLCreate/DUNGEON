import json,os,numpy as np,soundfile as sf,pyloudnorm as pl
SR=48000; mt=pl.Meter(SR); os.makedirs('/root/w/out3',exist_ok=True)
NM=dict(s1='Stage1_ColdIron',s2='Stage2_TheMen',s3='Stage3_FullMarch',s4='Stage4_FurnaceLit',s5='Stage5_Overrun',s6='Stage6_LastHeat',sw1='Switch_Cold',sw2='Switch_Hot',restart='Restart',death='Death')
W=dict(s1=-18.,s2=-17,s3=-14.5,s4=-13,s5=-12.2,s6=-11.4,sw1=-19.5,sw2=-16,restart=-15.5,death=-12.5); T={}
for k,n in NM.items():
    x,_=sf.read(f'/root/w/f_{k}.wav'); L={'sw1':6,'sw2':6,'restart':9,'death':14}.get(k)
    if L: x=x[:L*SR]; f=2*SR; x[-f:]*=np.cos(np.linspace(0,np.pi/2,f))[:,None]**2
    x*=.82/np.abs(x).max(); T[k]=10**((W[k]-mt.integrated_loudness(x))/20); sf.write(f'/root/w/out3/{n}.wav',x,SR,subtype='PCM_16'); print(n,len(x),len(x)%(48000*(8 if k in('s1','s2','s3') else 6)) if not L else '')
m=T['s6']; T={k:round(float(v/m),2) for k,v in T.items()}; json.dump(T,open('/root/w/out3/trim.json','w')); print(T)
