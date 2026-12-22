import struct,numpy as np,sys
class Bank:
    def __init__(s,path):
        d=open(path,'rb').read();p=0
        def i():
            nonlocal p;v=struct.unpack_from('<i',d,p)[0];p+=4;return v
        def st():
            nonlocal p;n=0;sh=0
            while True:
                b=d[p];p+=1;n|=(b&127)<<sh;sh+=7
                if not b&128:break
            v=d[p:p+n].decode();p+=n;return v
        ver=i();nb=i();tot=i();s.names=[st() for _ in range(nb)];s.clips={}
        for _ in range(tot):
            nm=st();fr=i();stride,stance=struct.unpack_from('<ff',d,p);p+=8
            a=np.frombuffer(d,'<f4',(fr+1)*(3+4*nb),p).reshape(fr+1,-1);p+=a.nbytes
            s.clips[nm]=dict(frames=fr,stride=stride,stance=stance,centers=a[:,:3],rot=a[:,3:].reshape(fr+1,nb,4))
        s.left=len(d)-p
if __name__=='__main__':
    import os;R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../Assets/Resources/')
    for f in ['DungeonGait','DungeonCombat','DungeonRush','DungeonContext','DungeonEvasion','DungeonClash','DungeonFinish','DungeonHands','DungeonGrips']:
        b=Bank(R+f+'.bytes');print(f,len(b.names),len(b.clips),'left',b.left,list(b.clips)[:200])
    print(b.names)
