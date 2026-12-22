import json,numpy as np,soundfile as sf
from kpack import NM,O,SR
from mix import limit
V=json.load(open(O+'vol.json')); mu={k:sf.read(O+n+'.wav')[0]/.82*V[k] for k,n in NM.items()}; M=np.zeros((200*SR,2)); mk=[]; B1=135000; B2=67500
def put(k,i,n=None,fo=0,fi=.0):
    x=mu[k]; n=n or len(x); f=int(fo*SR); y=x[np.arange(n+f)%len(x)].copy() if (f or n>len(x)) else x[:n].copy()
    if f: y[-f:]*=np.cos(np.linspace(0,np.pi/2,f))[:,None]
    if fi: a=int(fi*SR); y[:a]*=np.linspace(0,1,a)[:,None]
    M[i:i+len(y)]+=y; mk.append((round(i/SR,2),k))
put('rise',0); i=round(4.09*SR); put('s1',i,12*B1,.4); i+=12*B1; put('sw1',i-SR); put('s2',i,10*B1+30000,.12,.03); i+=10*B1+30000; put('turn',i); i+=round(4.49*SR)
put('s3',i,16*B2,.4); i+=16*B2; put('sw2',i-SR); put('s4',i,16*B2,.4,.03); i+=16*B2; put('sw2',i-SR); put('s5',i,24*B2+20000,.3,.03); i+=24*B2+20000; put('death',i); M=M[:i+int(17.5*SR)]
f=3*SR; M[-f:]*=np.cos(np.linspace(0,np.pi/2,f))[:,None]; M=limit(M,.9); sf.write('/root/w/kfight.wav',M,SR); mk.sort(); print(mk,len(M)/SR)
r=lambda a,b:round(float(20*np.log10(np.sqrt((M[int(a*SR):int(b*SR)]**2).mean())+1e-9)),1)
for t,k in mk[1:]: k[:2]!='sw' and print(k,t,'before',r(t-3,t-1.2),'hit',r(t-.05,t+.3),'after',r(t+1,t+4))
d=mk[-1][0]; print('death per s',[r(d+j,d+j+1) for j in range(17)])
