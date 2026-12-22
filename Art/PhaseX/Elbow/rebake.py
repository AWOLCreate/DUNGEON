"""Rewrites the arm rotations of every clip for the lowered elbow, so each hand keeps the place and turn it has now."""
import os,sys,struct,numpy as np,copy
os.environ['ELBOW']='0'
import pose,shape as S
from readbank import Bank
from scipy.spatial.transform import Rotation as Rn
from poses import mini
SRC,OUT=os.environ.get('SRC',''),os.environ.get('OUT','')
if not SRC or not OUT:sys.exit('Set SRC to the folder with the old-elbow banks and OUT to an empty folder. The banks in Assets/Resources are converted already.')
SRC,OUT=os.path.join(SRC,''),os.path.join(OUT,'');os.makedirs(OUT,exist_ok=True)
D=.08;REST=pose.REST;B=pose.B
info={};tilt=[]
for s in('Left','Right'):
    U,L,H=[REST[s+x] for x in('UpperArm','LowerArm','Hand')];y=(L[:3,3]-U[:3,3]);a=np.linalg.norm(y);e=L[:3,3]+y/a*D
    info[s]=(a+D,L[:3,:3].T@(H[:3,3]-e))
HB=Bank(SRC+'DungeonCombat.bytes');SH={k:c['rot'][0] for k,c in HB.clips.items() if k.startswith('Hand_')}
KEEP=('Book','Orb','Brace','Shield','FinishShield','FinishBurst','FinishSeal','FinishRune')
def shape_of(rot,ix,s):
    j=[i for n,i in ix.items() if n.startswith(s) and n[-1] in '123'];return min(SH,key=lambda k:np.degrees(2*np.arccos(np.clip(abs((rot[j]*SH[k][j]).sum(1)),0,1))).sum())[5:]
def unit(v):return v/np.linalg.norm(v)
def straighten(Rl,o,loc,limit):
    '''The hand on its new forearm, with the bend it had; a closed hand is brought nearly into line.'''
    h=Rl@loc;f=unit(Rl@o);y=h[:,1];b=np.degrees(np.arccos(np.clip(f@y,-1,1)))
    if limit is None or b<1e-3:return h
    want=limit*np.tanh(b/limit);ax=unit(np.cross(y,f));return Rn.from_rotvec(ax*np.radians(b-want)).as_matrix()@h
PH=np.radians(np.arange(-40,41,2.))
for f in['DungeonGait','DungeonCombat','DungeonRush','DungeonContext','DungeonEvasion','DungeonClash','DungeonFinish','DungeonGrips']:
    bk=Bank(SRC+f+'.bytes');ix={n:i for i,n in enumerate(bk.names)};raw=open(SRC+f+'.bytes','rb').read();out=bytearray(raw)
    # offsets of each clip's float block, found by its own bytes in order
    pos=0
    for name,c in bk.clips.items():
        blk=np.concatenate([c['centers'],c['rot'].reshape(len(c['rot']),-1)],1).astype('<f4');new=c['rot'].copy();at=raw.index(blk.tobytes(),pos);pos=at+blk.nbytes
        plain=name.split('_',1)[1] if name.split('_')[0] in('Down','High','Deep') else name
        held={}
        for s in info:
            kinds=[shape_of(c['rot'][i],ix,s) for i in range(0,len(new),max(1,len(new)//8))];top=max(set(kinds),key=kinds.count)
            held[s]='keep' if name.startswith('Hand_') or plain.startswith(KEEP) or (s=='Right' and 'Grip' in kinds) else 'fist' if top in('Boxing','Grip','Support','Loose','Rest') else 'open'
        swing={'Left':[],'Right':[]};E2s={}
        for fr in range(len(new)):
            R={}
            for i,n in enumerate(bk.names):x,yy,z,w=c['rot'][fr,i];R[n]=pose.q2m((x,-yy,-z,w)/np.linalg.norm((x,yy,z,w)))
            G=pose.globals_(R,np.zeros(3))
            for s,(a,o) in info.items():
                u,l,h=G[s+'UpperArm'],G[s+'LowerArm'],G[s+'Hand'];P,E,W=u[:3,3],l[:3,3],h[:3,3];b=np.linalg.norm(o)
                v=W-P;dist=np.linalg.norm(v);ax=v/dist;dd=min(dist,a+b-1e-4);al=(a*a-b*b+dd*dd)/(2*dd);pr=E-P;pr=pr-ax*(pr@ax);pr/=np.linalg.norm(pr)
                rad=np.sqrt(max(0,a*a-al*al));qr=np.cross(ax,pr)
                if held[s]=='keep' and not name.startswith('Hand_') and not plain.startswith(KEEP):
                    # a weapon's hand keeps its angle; the elbow swings about the shoulder-wrist line to ease the wrist
                    cand=P+ax*al+rad*(np.cos(PH)[:,None]*pr+np.sin(PH)[:,None]*qr);fd=W-cand;fd/=np.linalg.norm(fd,axis=1,keepdims=True)
                    bd=np.degrees(np.arccos(np.clip(fd@h[:3,1],-1,1)));ph=PH[np.argmin(np.maximum(bd-12,0)**2+.35*np.degrees(PH)**2)];swing[s].append(ph*min(1,rad/.12))
                    E2s.setdefault(s,[]).append((fr,P,ax,al,rad,pr,qr));continue
                E2=P+ax*al+pr*rad;Ru=mini(E-P,E2-P)@u[:3,:3];Rl=mini(l[:3,:3]@o,W-E2)@l[:3,:3]
                par=G[s+'Shoulder'][:3,:3]
                for n,Rloc in((s+'UpperArm',par.T@Ru),(s+'LowerArm',Ru.T@Rl),(s+'Hand',Rl.T@(h[:3,:3] if held[s]=='keep' else straighten(Rl,o,l[:3,:3].T@h[:3,:3],8. if held[s]=='fist' else None)))):
                    x,yy,z,w=Rn.from_matrix(Rloc).as_quat();q=np.array([x,-yy,-z,w]);r=c['rot'][fr,ix[n]]
                    new[fr,ix[n]]=q if q@r>=0 else -q
        for s,L in E2s.items():
            from scipy.ndimage import gaussian_filter1d
            sw=gaussian_filter1d(np.array(swing[s]),max(2,len(new)/14),mode='nearest')
            for (fr,P,ax,al,rad,pr,qr),ph in zip(L,sw):
                R={}
                for i,n in enumerate(bk.names):x,yy,z,w=c['rot'][fr,i];R[n]=pose.q2m((x,-yy,-z,w)/np.linalg.norm((x,yy,z,w)))
                G=pose.globals_(R,np.zeros(3));u,l,h=G[s+'UpperArm'],G[s+'LowerArm'],G[s+'Hand'];o=info[s][1];W=h[:3,3];E=l[:3,3]
                E2=P+ax*al+rad*(np.cos(ph)*pr+np.sin(ph)*qr);Ru=mini(E-P,E2-P)@u[:3,:3];Rl=mini(l[:3,:3]@o,W-E2)@l[:3,:3]
                hh=h[:3,:3]
                if not any(t in plain for t in('Stab','Thrust','Lunge','Plunge','Punish','BackSlash','Finish','Drop','Extend')):
                    fa=unit(W-E2);y=hh[:,1];bb=np.degrees(np.arccos(np.clip(fa@y,-1,1)))
                    if bb>22:hh=Rn.from_rotvec(unit(np.cross(y,fa))*np.radians(18*np.tanh((bb-22-12*np.tanh((bb-22)/12))/18))).as_matrix()@hh
                    tilt.append((18*np.tanh((bb-22-12*np.tanh((bb-22)/12))/18) if bb>22 else 0,name))
                for n,Rloc in((s+'UpperArm',G[s+'Shoulder'][:3,:3].T@Ru),(s+'LowerArm',Ru.T@Rl),(s+'Hand',Rl.T@hh)):
                    x,yy,z,w=Rn.from_matrix(Rloc).as_quat();q=np.array([x,-yy,-z,w]);r=c['rot'][fr,ix[n]];new[fr,ix[n]]=q if q@r>=0 else -q
        nb=np.concatenate([c['centers'],new.reshape(len(new),-1)],1).astype('<f4').tobytes();out[at:at+len(nb)]=nb
    open(OUT+f+'.bytes','wb').write(out);assert len(out)==len(raw)
import shutil;shutil.copy(SRC+'DungeonHands.bytes',OUT)
print('rebaked')

t=np.array([x[0] for x in tilt]);print('blade re-aimed: median %.1f 95%% %.1f worst %.1f deg'%(np.median(t),np.percentile(t,95),t.max()),max(tilt)[1])
