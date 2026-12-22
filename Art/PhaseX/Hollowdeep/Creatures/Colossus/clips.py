# The Iron Colossus's movement. The supplied key poses (key_poses.json) hold the timing, arcs and reach that were measured
# for the fight; this file animates over them and writes every clip under its final name.
#   weight     a planted boot or a landed cap jolts the body, and the jolt dies away; hands and boots stay where they are
#   order      cold, the body leads and the hammer follows; hot, the hammer leads and the boots come last
#   settling   every slack stretch is eased by the distance the hammer really travels, so nothing whips round
#   chains     hang and swing with the true motion of the body, the root's travel included
# Then the clips the pack leaves out: the turns, recoveries, recoils, flinches, sleep and death.
import math
from mathutils import Matrix,Quaternion,Vector
import rigmath as R
K=.84
PI=math.pi
def smooth(u):u=max(0,min(1,u));return u*u*(3-2*u)
def bump(u):u=max(0,min(1,u));return math.sin(PI*u)**2

# Slack stretches, in frames: eased by distance travelled. Never a stretch where the root moves or a blow is live.
SLACK={'ColossusHammer':[(0,10),(70,90)],'ColossusSweep':[(0,15),(63,81)],'ColossusRake':[(0,12),(32,60)],'ColossusRakeJam':[(24,36)],
 'ColossusStompL':[(0,8),(38,60)],'ColossusStompR':[(0,8),(38,60)],'ColossusFaultline':[(0,14),(14,24),(74,96)],'ColossusAdvance':[(0,14),(63,102)],
 'ColossusCharge':[(0,16)],'ColossusHook':[(0,9)],'ColossusPiston':[(0,10),(10,24),(72,90)],'ColossusCrosscutStep':[(0,15)],
 'ColossusVault':[(0,24),(96,121)],'ColossusBackdraft':[(0,15)],'Vent':[(0,14),(46,60)],'Jam':[(40,63)],'Breach':[(202,210),(210,219),(219,240)]}
# frame, drop of the hips (rig metres), pitch of the chest (degrees), oscillations a second, how fast it dies away
JOLT={'ColossusHammer':[(8,.05,1.5,2.4,6),(38,.16,5,2.6,5),(60,-.05,-4,1.2,3),(66,-.05,-4,1.2,3)],'ColossusSweep':[(49,.06,2,1.7,3.5),(15,.03,1,2,6)],
 'ColossusRake':[(6,.05,1.5,2.4,6),(32,.04,-2,2.2,5)],'ColossusRakeJam':[(8,.06,3,2.4,5),(24,-.05,-3,2,4)],'ColossusStompL':[(26,.15,3,2.6,6),(8,.02,.6,5,10),(15,.02,.6,5,10)],
 'ColossusStompR':[(26,.15,3,2.6,6),(8,.02,.6,5,10),(15,.02,.6,5,10)],'ColossusFaultline':[(24,.09,3,2.4,5),(33,.04,2,3,5),(52,.03,1.2,3,6),(62,.03,-1.5,2,4)],
 'ColossusAdvance':[(30,.09,2,2.6,6),(33,.05,3,3,6),(61,.07,3,2,4)],'ColossusPiston':[(36,.2,6,2.8,5),(58,-.05,-4,1.2,3),(65,-.05,-4,1.2,3)],
 'ColossusVault':[(60,.2,5,2.6,4.5),(82,-.04,-2,1.2,3)],'Jam':[(4,.08,4,3,5),(22,-.04,-3,1.6,4),(40,-.05,-3,2,4)],'Vent':[(14,.08,2,2,4)],
 'Breach':[(27,.12,4,2.6,6),(210,.17,4,2.6,6)],'Walk':[(15,.03,.8,3,8),(36,.06,1.4,2.8,7),(44,.05,2.4,3,8)],'Knock':[]}
# Breathing: hips (rig metres), chest (degrees), breaths in the clip.
BREATH={'Idle':(.025,1.1,2),'BreachIdle':(.03,1.3,2),'Stunned':(.02,1.2,1),'Vent':(.03,1.6,2)}

class Maker:
    def __init__(self,arm,book):
        self.rig=R.Rig(arm);self.book=book;self.cache={}
    # ---- The blocking, with its slack stretches re-timed.
    def warp(self,name,f):
        for a,b in SLACK.get(name,()):
            if a<f<b:
                key=(name,a,b)
                if key not in self.cache:
                    n=max(24,(b-a)*4);pts=[self.rig.world(R.sample(self.book[name],a+(b-a)*i/n)) for i in range(n+1)];cost=[0]
                    for p,q in zip(pts,pts[1:]):cost.append(cost[-1]+1e-4+max((q[k].to_translation()-p[k].to_translation()).length for k in('HammerTip','HammerJet','Hammer','Core','ForeL','ForeR'))+.3*(q['HandL'].to_translation()-p['HandL'].to_translation()).length)
                    self.cache[key]=[c/cost[-1] for c in cost]
                cost=self.cache[key];want=smooth((f-a)/(b-a));n=len(cost)-1
                for i in range(n):
                    if want<=cost[i+1]:return a+(b-a)*(i+(want-cost[i])/max(1e-9,cost[i+1]-cost[i]))/n
        return f
    def base(self,name,f):
        c=self.book[name]
        f=f%c['frames'] if c['loop'] else max(0,min(c['frames'],f))
        return R.sample(c,self.warp(name,f))
    def ground(self,name,f):
        c=self.book[name];turns=0
        if c['loop']:turns,f=divmod(f,c['frames'])
        else:f=max(0,min(c['frames'],f))
        a=R.root(c,f/30)
        if turns:e=R.root(c,c['frames']/30);a=tuple(x+y*turns for x,y in zip(a,e))
        return Matrix.Translation(Vector((-a[1]/K,-a[0]/K,0)))@Matrix.Rotation(-a[2]*PI/180,4,'Z')
    # ---- Moving the body under hands and boots that stay where they are.
    def pin(self,pose,targets):
        for end,m in targets.items():
            up,low={'HandR':('ShoulderR','ForeR'),'HandL':('ShoulderL','ForeL'),'FootR':('ThighR','ShinR'),'FootL':('ThighL','ShinL')}[end]
            self.rig.reach(pose,up,low,end,m)
        return pose
    def shift(self,pose,dz=0,pitch=0,dx=0,dy=0,roll=0,yaw=0,head=0,hold=('HandR','HandL','FootR','FootL')):
        w=self.rig.world(pose);keep={k:w[k].copy() for k in hold}
        w2=dict(w);w2['Pelvis']=Matrix.Translation(Vector((dx,dy,-dz)))@w['Pelvis'];pose['Pelvis']=self.rig.local(w2,'Pelvis')
        w=self.rig.world(pose)
        if pitch or roll or yaw:
            c=w['Chest'].to_translation();q=Matrix.Rotation(yaw*PI/180,4,'Z')@Matrix.Rotation(roll*PI/180,4,'Y')@Matrix.Rotation(pitch*PI/180,4,'X')
            w2=dict(w);w2['Chest']=Matrix.Translation(c)@q@Matrix.Translation(-c)@w['Chest'];pose['Chest']=self.rig.local(w2,'Chest')
        if head:
            w=self.rig.world(pose);c=w['Head'].to_translation();w2=dict(w);w2['Head']=Matrix.Translation(c)@Matrix.Rotation(head*PI/180,4,'X')@Matrix.Translation(-c)@w['Head'];pose['Head']=self.rig.local(w2,'Head')
        return self.pin(pose,keep)
    # ---- Order of force: parts of the body read the same movement a little earlier or later.
    LEAD={'ColossusHammer':(8,28,dict(hip=2.6,chest=1.6,hand=-.8)),'ColossusSweep':(4,21,dict(hip=2.2,chest=1.4,hand=-.4)),
          'ColossusCharge':(22,33,dict(hip=-1.3,chest=-.7,foot=-1.6))}
    def led(self,name,f):
        pose=self.base(name,f)
        if name not in self.LEAD:return pose
        a,b,off=self.LEAD[name]
        w=smooth((f-a)/3)*smooth((b-f)/3)
        if w<=0:return pose
        here=self.ground(name,f).inverted()
        def world(o):g=f+o*w;return g,self.base(name,g)
        def at(bone,o):
            g,p=world(o);return here@self.ground(name,g)@self.rig.world(p)[bone]
        hands={k:at(k,off.get('hand',0)) for k in('HandR','HandL')};feet={k:at(k,off.get('foot',0)) for k in('FootR','FootL')}
        fingers=world(off.get('hand',0))[1]
        for k in ('Hammer',):pose[k]=fingers[k]
        hip=at('Pelvis',off.get('hip',0));pose['Pelvis']=self.rig.local({'Pelvis':hip},'Pelvis')
        pose['Waist']=world(off.get('hip',0))[1]['Waist'];pose['Chest']=world(off.get('chest',0))[1]['Chest']
        return self.pin(pose,{**hands,**feet})
    def frame(self,name,f):
        pose=self.led(name,f);dz=pitch=0;t=f/30
        for at,drop,deg,hz,fade in JOLT.get(name,()):
            for turn in ((0,self.book[name]['frames']) if self.book[name]['loop'] else (0,)):
                s=(f+turn-at)/30
                if s>0:
                    k=math.exp(-fade*s)*math.sin(2*PI*hz*s)
                    if name=='Walk':k*=smooth(1-s/1.2)
                    dz+=drop*k;pitch+=deg*k
        end=self.book[name]['frames']
        if not self.book[name]['loop']:k=smooth((end-f)/8);dz*=k;pitch*=k
        head=0
        if name in BREATH:
            a,b,n=BREATH[name];p=2*PI*n*f/end;env=1 if self.book[name]['loop'] else smooth(f/14)*smooth((end-f)/14)
            dz+=a*math.sin(p)*env;pitch+=b*math.sin(p-.7)*env;head=-.6*b*math.sin(p-1.3)*env
        if abs(dz)+abs(pitch)+abs(head)>1e-5:pose=self.shift(pose,dz,pitch,head=head)
        if name=='Rise':pose=self.slump(pose,self.waking(t))
        return pose
    # ---- Slack iron: each link is a pendulum in the hall, not in the clip.
    CHAINS=[('ChainA0','ChainA1','ChainA2'),('ChainB0','ChainB1'),('ChainC0','ChainC1','ChainC2'),('ChainD0','ChainD1','ChainD2'),('ChainE0','ChainE1','ChainE2'),('ChainF0','ChainF1'),('LoopA',),('LoopB',),('LoopL',),('LoopR',),('TabardF',),('TabardB',)]
    def hang(self,poses,grounds,loop):
        rig=self.rig;state={};n=len(poses);passes=3 if loop else 1;SUB=4;dt=1/30/SUB
        worlds=[rig.world(p) for p in poses]
        def step(i,j,u,travel,write):
            for chain in self.CHAINS:
                stiff=chain[0].startswith('Tabard')
                top=None
                for b in chain:
                    par=rig.parent[b]
                    if top is None:
                        ma=grounds[i]@worlds[i][par]@rig.rel[b];mb=grounds[j]@worlds[j][par]@rig.rel[b]
                        m0=ma.lerp(mb,u) if i!=j else ma;head=m0.to_translation()+travel;carry=m0.to_quaternion()
                    else:head=top[0];carry=top[1]@rig.rel[b].to_quaternion()
                    L=rig.length[b];own=(carry@Vector((0,1,0))).normalized()
                    if b not in state:state[b]=[head+Vector((0,0,-L)),Vector()]
                    p,v=state[b]
                    v=v*(1-(5.5 if stiff else 2.6)*dt)+Vector((0,0,-9.8/K))*dt
                    q=p+v*dt;d=(q-head)
                    d.normalize()
                    lim=math.radians(48 if stiff else 75);ang=own.angle(d,0)
                    if ang>lim:d=(own.rotation_difference(d).slerp(Quaternion(),1-lim/ang) if False else own.lerp(d,lim/ang)).normalized()
                    q=head+d*L;state[b]=[q,(q-p)/dt]
                    turn=own.rotation_difference(d);world=turn@carry
                    top=(q,world)
                    if write is not None:write[b]=(carry.inverted()@world,Vector())
        still=Vector()
        for k in range(160):step(0,0,0,still,None)
        for v in state.values():v[1]=Vector()
        for k in range(120):step(0,0,0,still,None)
        offset=Vector()
        for r in range(passes):
            for i in range(n):
                out={};j=min(i+1,n-1)
                step(i,i,0,offset,out)
                if r==passes-1:
                    for b,v in out.items():poses[i][b]=v
                if i<n-1:
                    for s in range(1,SUB):step(i,j,s/SUB,offset,None)
            if loop and r<passes-1:offset=offset+(grounds[-1].to_translation()-grounds[0].to_translation())
        if loop:
            for b in {b for c in self.CHAINS for b in c}:poses[-1][b]=poses[0][b]
        return poses
    def make(self,name):
        c=self.book[name];n=c['frames']
        poses=[self.frame(name,f) for f in range(n+1)]
        if c['loop']:poses[-1]={k:(v[0].copy(),v[1].copy()) for k,v in poses[0].items()}
        return self.hang(poses,[self.ground(name,f) for f in range(n)]+[self.ground(name,n)],c['loop'])
    # ---- What the pack leaves out.
    def idle(self,hot=False):return self.frame('BreachIdle' if hot else 'Idle',0)
    def finish(self,poses,loop=False):return self.hang(poses,[Matrix() for _ in poses],loop)
    # The turns: clip, way, frames, shuffles, degrees, and in each shuffle when the root, the first boot, the second boot,
    # the hammer and the claw go round (shares of the shuffle). Cold the hammer is dragged after him; hot it goes first.
    TURNS={'TurnRight':(1,45,3,60,False),'TurnLeft':(-1,45,3,60,False),'BreachTurnRight':(1,24,2,60,True),'BreachTurnLeft':(-1,24,2,60,True)}
    ROUND={False:dict(root=(.1,.72),first=(0,.42),second=(.45,.9),claw=(.3,.95)),True:dict(root=(.2,.85),first=(.3,.68),second=(.55,.97),claw=(.3,.95),hammer=(0,.55))}
    def turn(self,name):
        """In place: the root turns under him in shoves; boots step round one after the other."""
        way,frames,shuffles,deg,hot=self.TURNS[name];part=self.ROUND[hot]
        out=[];rest=self.idle(hot);w=self.rig.world(rest);step=deg/shuffles;s=frames/shuffles
        def go(f,span):a,b=span;return sum(step*smooth((f-i*s-a*s)/((b-a)*s)) for i in range(shuffles))
        for f in range(frames+1):
            root=go(f,part['root']);first,second=('FootR','FootL') if way>0 else ('FootL','FootR')
            pose={k:(v[0].copy(),v[1].copy()) for k,v in rest.items()}
            yaw={first:go(f,part['first']),second:go(f,part['second']),'HandR':go(f,part['hammer']) if hot else deg*smooth((f-5)/(frames-7)),'HandL':go(f,part['claw'])}
            u=(f%s)/s if f<frames else 1
            lift=lambda k,h:h*bump((u-part[k][0])/(part[k][1]-part[k][0]))
            up={first:lift('first',.10 if hot else .16),second:lift('second',.05),'HandR':0,'HandL':lift('claw',.1 if hot else .35)}
            keep={k:Matrix.Translation((0,0,up[k]))@Matrix.Rotation(-way*(yaw[k]-root)*PI/180,4,'Z')@w[k] for k in yaw}
            body=self.shift(pose,dz=.05*bump((u-.35)/.5),pitch=2.5*bump(u),roll=way*2*bump(u),yaw=way*(4 if hot else -2.5)*bump(u/.8),hold=())
            out.append(self.pin(body,keep))
        out[-1]={k:(v[0].copy(),v[1].copy()) for k,v in out[0].items()}
        return self.finish(out,True)
    def turns(self,name):
        way,frames,shuffles,deg,hot=self.TURNS[name];a,b=self.ROUND[hot]['root'];s=frames/shuffles/30
        return [dict(start=i*s+a*s,end=i*s+b*s,forward=0,right=0,yaw=way*deg/shuffles,curve='ease') for i in range(shuffles)]
    def between(self,a,b,frames,jolts=(),lift=0):
        """From one stance to another with the boots set down where the second one wants them."""
        out=[];wa=self.rig.world(a);wb=self.rig.world(b)
        for f in range(frames+1):
            u=smooth(f/frames);p=R.mix(a,b,u);keep={}
            for k,s in (('FootR',.12),('FootL',.42)):
                v=smooth((f/frames-s)/.4);m=wa[k].lerp(wb[k],v);keep[k]=Matrix.Translation((0,0,.12*bump((f/frames-s)/.4)*min(1,(wa[k].to_translation()-wb[k].to_translation()).length*2)))@m
            for k in('HandR','HandL'):keep[k]=Matrix.Translation((0,0,lift*bump(f/frames)))@wa[k].lerp(wb[k],u)
            self.pin(p,keep)
            dz=pitch=0
            for at,d,g,hz,fade in jolts:
                s=(f-at)/30
                if s>0:e=math.exp(-fade*s)*math.sin(2*PI*hz*s)*smooth((frames-f)/6);dz+=d*e;pitch+=g*e
            out.append(self.shift(p,dz,pitch) if abs(dz)+abs(pitch)>1e-5 else p)
        return self.finish(out)
    def knocked(self,hot,frames,back,drop,arm=0,swing=0):
        """Struck out of it: the body is thrown and comes back; the boots, and the hammer unless 'arm', hold their ground."""
        out=[];rest=self.idle(hot);w=self.rig.world(rest)
        for f in range(frames+1):
            t=f/30;env=math.sin(PI*min(1,(f/frames)**.45))*smooth((frames-f)/(frames*.6))
            pose={k:(v[0].copy(),v[1].copy()) for k,v in rest.items()}
            keep={k:w[k].copy() for k in('HandR','HandL','FootR','FootL')}
            if arm:
                keep['HandR']=Matrix.Rotation(-swing*env*PI/180,4,'Z')@Matrix.Translation((-.1*env,arm*.7*env,arm*env))@keep['HandR']
                keep['HandL']=Matrix.Translation((.3*env,.2*env,.35*env))@keep['HandL']
            body=self.shift(pose,dz=drop*env,pitch=-back*env,dy=.12*back/10*env,yaw=swing*.3*env,head=-back*.5*env,hold=())
            out.append(self.pin(body,keep))
        return self.finish(out)
    # A wreck slumped over the haft; waking, the claw pushes him up, he sinks back, and the shoulder heaves him the rest of the way.
    def slump(self,pose,k):
        return self.shift(pose,dz=.6*k,pitch=17*k,roll=-7*k,head=22*k) if k>1e-4 else pose
    def waking(self,t):
        return 1-.45*smooth((t-.7)/.9)+.2*smooth((t-1.75)/.5)-.75*smooth((t-2.45)/.75)-.06*math.sin(PI*max(0,min(1,(t-3.0)/.7)))
    def asleep(self,frames,stir=0,listen=0):
        out=[];rest=self.slump(self.base('Rise',0),1);w=self.rig.world(rest)
        for f in range(frames+1):
            u=f/frames;pose={k:(v[0].copy(),v[1].copy()) for k,v in rest.items()}
            dz=pitch=roll=0;keep={k:w[k].copy() for k in('HandR','HandL','FootR','FootL')}
            if stir:
                roll=2.2*bump((u-.1)/.45);dz=.05*bump((u-.15)/.5);pitch=-1.5*bump((u-.35)/.5)
                keep['HandL']=Matrix.Translation((.12*bump((u-.45)/.4),0,.16*bump((u-.45)/.4)))@keep['HandL']
            if listen:
                # The claw comes off the stone, sets down again flat, and nothing moves after that.
                keep['HandL']=Matrix.Translation((0,-.25*smooth(u/.45),.30*bump(u/.6)-.14*smooth((u-.3)/.3)))@keep['HandL']
                pitch=1.2*smooth(u/.5)
            body=self.shift(pose,dz=dz,pitch=pitch,roll=roll,head=4*smooth(u/.5) if listen else 0,hold=())
            out.append(self.pin(body,keep))
        return self.finish(out,not listen)
    def fallen(self):
        p=self.frame('Stunned',0);w=self.rig.world(p)
        hl=Matrix.Translation((.35,-.15,-.05))@w['HandL'];hr=Matrix.Translation((-.25,-.25,-.35))@w['HandR']
        p=self.shift(p,dz=.42,pitch=24,roll=5,dy=-.25,head=16,hold=('FootR','FootL'))
        return self.pin(p,{'HandL':hl,'HandR':hr})
    def death(self,frames=120):
        a=self.idle(False);k=self.frame('Stunned',0);z=self.fallen();out=[]
        for f in range(frames+1):
            u=f/frames
            # The knees go, he hangs on the handle, and then the weight of the boiler takes the rest of him down.
            if u<.3:p=R.mix(a,k,smooth(u/.3)**1.3)
            else:
                v=max(0,(u-.52)/.26);v=min(1,v*v*1.0) if v<1 else 1
                p=R.mix(k,z,.08*smooth((u-.3)/.22)*(1-v)+v)
            j=0;g=0
            for at,d,deg in((36,.10,4),(94,.07,3)):
                s=(f-at)/30
                if s>0:e=math.exp(-6*s)*math.sin(2*PI*2.6*s);j+=d*e;g+=deg*e
            out.append(self.shift(p,j,g) if abs(j)>1e-5 else p)
        return self.finish(out)
    def everything(self):
        clips={n:(self.make(n),self.book[n]['loop']) for n in self.book}
        fold=self.frame('Stunned',0);cold=self.idle();hot=self.idle(True)
        for n in self.TURNS:clips[n]=(self.turn(n),True)
        clips['Recover']=(self.between(fold,cold,30,[(24,.06,2,2.4,6)]),False);clips['BreachRecover']=(self.between(fold,hot,30,[(24,.06,2,2.4,6)],.3),False)
        clips['Recoil']=(self.knocked(False,16,11,.06,.35,12),False);clips['BreachRecoil']=(self.knocked(True,16,12,.04,.45,14),False)
        clips['Flinch']=(self.knocked(False,12,5,.05),False);clips['BreachFlinch']=(self.knocked(True,12,5,.05),False)
        clips['HeavyHit']=(self.knocked(False,18,10,.10),False);clips['BreachHeavyHit']=(self.knocked(True,18,10,.10),False)
        clips['Dormant']=(self.asleep(60),True);clips['Stir']=(self.asleep(72,stir=1),True);clips['Listen']=(self.asleep(45,listen=1),False)
        end=self.death();clips['Death']=(end,False);clips['Dead']=([end[-1],end[-1],end[-1]],False)
        return clips
