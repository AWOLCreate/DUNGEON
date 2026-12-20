"""Directional and contextual strikes for the existing DUNGEON bind.

Same pose space as rush.py: armature-space key poses, distances in Blender units.
Run:  blender -b DungeonVIII.blend --python context.py -- [sheets] [save] [only=Name,Name] [set=evasion]
A set names a move book beside this file; it replaces the strikes below and the output names.
"""
import bpy, os, sys, struct, json
from mathutils import Vector as V, Quaternion as Q, Matrix as M
from math import sin,cos,radians,pi,sqrt
out=os.path.dirname(os.path.abspath(__file__))
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
only=next((a[5:].split(',') for a in args if a.startswith('only=')),None)
sc=bpy.context.scene
rig=bpy.data.objects['DUNGEON_Humanoid']
if rig.animation_data:rig.animation_data.action=None
B=rig.data.bones
P=rig.pose.bones
names=[b.name for b in B if b.use_deform]
def x(a):return Q((1,0,0),radians(a))
def y(a):return Q((0,1,0),radians(a))
def z(a):return Q((0,0,1),radians(a))
def ease(t):
    t=min(1,max(0,t))
    return t*t*(3-2*t)
def mix(a,b,t):return tuple(l+(r-l)*ease(t) for l,r in zip(a,b))
# hip yaw, lean, drop, lead shift, upper pitch/yaw, forearm pitch/yaw, wrist pitch, rear heel
box=(-11,7,.121,.01,-35,4,-136,-20,-130,5)
blade=(-13,6,.107,-.02,-29,-9,-86,7,-67,4)
SQUAT=.537
# Where each family of strikes starts and ends.
stance={
 ('stand',False):box,('stand',True):blade,
 ('crouch',False):(0,26,SQUAT,0,-2,-18,-60,7,-55,0),('crouch',True):(0,26,SQUAT,0,-29,-18,-59,-8,-21,0),
 ('slide',False):(-18,-23,.902,-.105,-34,-17,-89,12,-84,0),('slide',True):(-18,-23,.902,-.105,-37,-31,-63,-14,-24,0),
 ('air',False):(-8,14,.14,0,-35,4,-136,-20,-130,20),('air',True):(-10,12,.14,0,-29,-9,-86,7,-67,20)}
def S(frames,side,prep,roll,*keys,**o):return dict(frames=frames,side=side,prep=prep,roll=roll,keys=keys,**o)
# Five full-body keys per strike: anticipation, acceleration, contact, carry, settle.
moves={
# --- Unarmed, standing lines -------------------------------------------------
'RightHook':S(18,-1,.21,0,
 (-36,14,.27,-.15,-62,-62,-100,-12,-102,0),
 (-4,17,.22,-.02,-84,-55,-93,16,-94,18),
 (34,13,.17,.11,-82,-28,-95,50,-94,36),
 (48,14,.2,.15,-75,22,-112,82,-115,38),
 (20,13,.19,.07,-44,8,-128,34,-134,18)),
'Overhand':S(20,-1,.25,0,
 (-33,2,.2,-.15,-118,-44,-150,-24,-146,0),
 (-2,14,.17,.02,-128,-20,-128,-4,-124,16),
 (34,30,.26,.13,-96,14,-84,24,-80,36),
 (42,38,.36,.16,-62,26,-70,34,-64,38),
 (14,20,.26,.06,-40,6,-124,18,-126,16)),
'BodyShot':S(17,1,.22,0,
 (20,22,.4,.1,-12,34,-72,18,-76,16),
 (2,24,.38,.03,-30,30,-78,-6,-82,10),
 (-34,20,.3,-.1,-58,6,-100,-46,-104,2),
 (-44,17,.27,-.14,-64,-22,-112,-74,-118,0),
 (-22,13,.2,-.07,-42,-6,-130,-34,-134,4)),
# --- Unarmed, repositioning --------------------------------------------------
'RetreatJab':S(13,1,.14,0,
 (-2,2,.15,-.03,-30,10,-141,-19,-133,0),
 (-14,3,.13,0,-60,-2,-112,-11,-106,4),
 (-25,0,.1,.03,-88,-9,-94,-12,-92,6),
 (-22,-2,.12,.02,-74,-8,-108,-14,-106,4),
 (-14,3,.13,0,-40,0,-134,-18,-130,4),
 step=((0,.1,.07),(0,.24,.13)),sway=(0,.13)),
'StepHookL':S(18,1,.2,0,
 (22,12,.25,.13,-66,62,-100,16,-102,12),
 (-4,13,.21,.06,-84,52,-93,-16,-94,8),
 (-36,10,.17,-.04,-82,24,-94,-52,-93,2),
 (-52,8,.19,-.1,-76,-26,-112,-84,-116,0),
 (-26,10,.17,-.05,-44,-10,-128,-36,-134,4),
 step=((.24,0,.13),(.1,-.04,.05)),sway=(.1,0)),
'StepHookR':S(18,-1,.2,0,
 (-38,12,.25,-.17,-64,-64,-100,-14,-102,0),
 (-6,14,.2,-.06,-84,-54,-93,14,-94,14),
 (36,11,.16,.06,-82,-24,-95,52,-93,30),
 (52,10,.19,.1,-76,26,-112,84,-116,32),
 (22,11,.18,.05,-44,10,-128,36,-134,14),
 step=((-.1,.03,.05),(-.24,-.05,.13)),sway=(-.1,0)),
# --- Unarmed, low, sliding and airborne -------------------------------------
'RisingUppercut':S(20,-1,.26,0,
 (-24,34,.62,-.1,4,-16,-70,10,-72,0),
 (-2,24,.42,0,-30,-6,-100,12,-104,6),
 (30,-2,.06,.09,-88,22,-158,28,-154,30),
 (36,-6,.03,.1,-98,26,-164,30,-160,34),
 (12,16,.38,.04,-40,-6,-120,14,-120,8),
 mode='crouch'),
'RisingPower':S(26,1,.3,0,
 (26,36,.66,.12,-8,40,-64,22,-66,0),
 (6,28,.46,.05,-44,42,-88,-4,-90,8),
 (-36,4,.1,-.1,-86,12,-124,-48,-122,24),
 (-50,2,.08,-.15,-80,-30,-128,-86,-128,16),
 (-22,16,.36,-.06,-36,0,-110,-30,-112,4),
 mode='crouch'),
'SlideKick':S(20,0,.3,0,
 (-10,-30,.9,-.09,0,0,0,0,0,0),
 (-22,-33,.9,-.11,0,0,0,0,0,0),
 (-34,-37,.89,-.13,0,0,0,0,0,0),
 (-32,-35,.89,-.13,0,0,0,0,0,0),
 (-22,-27,.9,-.11,0,0,0,0,0,0),
 mode='slide',hand='Loose',kick=((.33,-.46,.6),(.3,-1.3,.5)),
 arms=((34,50,2,38,6),(-48,-26,-104,18,-98))),
'DivePunch':S(20,-1,.24,0,
 (-30,4,.1,-.1,-140,-30,-160,-16,-150,20),
 (-6,22,.14,0,-118,-10,-120,4,-112,24),
 (30,44,.2,.1,-62,14,-58,20,-56,30),
 (36,50,.26,.12,-50,20,-50,26,-48,30),
 (12,28,.2,.04,-38,4,-120,14,-118,20),
 mode='air',air=(((-.34,-.52),(.3,-.72)),((-.3,-.5),(.62,-.6)))),
'AirSmash':S(26,-1,.3,0,
 (-6,-16,.04,0,-158,-10,-176,-6,-170,10),
 (0,6,.1,0,-140,-6,-150,-2,-144,16),
 (4,46,.24,.04,-66,8,-70,10,-66,30),
 (6,56,.32,.06,-44,10,-52,12,-48,30),
 (0,30,.24,0,-36,4,-110,10,-110,20),
 mode='air',both=True,air=(((.3,-.56),(.42,-.5)),((-.3,-.8),(-.12,-.9)))),
'BoxLand':S(12,0,.3,0,
 (-6,22,.36,0,-28,4,-118,-20,-112,0),
 (-4,26,.44,0,-24,4,-110,-20,-104,0),
 (-4,24,.4,0,-26,4,-114,-20,-108,0),
 (-8,16,.28,.01,-30,4,-126,-20,-120,2),
 (-10,10,.17,.01,-34,4,-133,-20,-127,4)),
# --- Sword, standing lines ---------------------------------------------------
'SlashR':S(19,-1,.22,-72,
 (-40,8,.2,-.16,-70,-80,-92,-88,-22,0),
 (-10,12,.18,-.03,-76,-46,-88,-44,-18,12),
 (20,12,.16,.09,-80,2,-86,10,-14,24),
 (46,10,.2,.15,-76,52,-90,86,-20,36),
 (16,10,.17,.05,-46,16,-80,46,-44,20),sword=True),
'SlashL':S(20,-1,.24,-58,
 (40,14,.24,.14,-58,52,-84,84,-20,34),
 (14,13,.2,.04,-70,30,-88,40,-16,22),
 (-14,10,.15,-.06,-80,-2,-90,-8,-14,8),
 (-42,6,.18,-.14,-84,-56,-100,-84,-22,0),
 (-22,8,.16,-.08,-52,-28,-98,-36,-56,0),sword=True),
'Chop':S(20,-1,.25,0,
 (-24,-6,.09,-.1,-132,-22,-160,-16,-150,0),
 (-4,5,.12,0,-116,-10,-134,-4,-112,12),
 (14,16,.19,.07,-84,4,-102,8,-62,24),
 (28,28,.34,.15,-48,10,-62,16,-20,32),
 (6,16,.22,.05,-26,-8,-72,6,-46,16),sword=True,
 # The lead foot steps in under the falling blade, so the weight drops through it (Phase VIII items 53-54).
 step=((.02,-.12,.09),(0,0,0))),
'Undercut':S(21,-1,.25,-110,
 (-38,18,.34,-.16,-14,-40,-40,-50,38,0),
 (-10,16,.26,-.03,-40,-24,-58,-22,14,12),
 (18,10,.16,.08,-76,4,-88,14,-28,24),
 (40,2,.1,.14,-104,34,-124,48,-72,34),
 (12,6,.12,.05,-50,10,-96,24,-70,18),sword=True),
'Stab':S(17,-1,.22,-8,
 (-28,6,.18,-.13,-6,-14,-96,-4,-36,0),
 (-2,12,.17,-.01,-36,-10,-88,6,-18,12),
 (26,16,.17,.11,-78,8,-82,10,-6,28),
 (29,18,.2,.13,-76,10,-82,12,-5,31),
 (8,12,.16,.04,-34,-6,-86,8,-52,16),sword=True,step=((.02,-.13,.08),(0,0,0))),
# --- Sword, repositioning ----------------------------------------------------
'RetreatCut':S(20,-1,.2,-45,
 (-30,0,.16,-.12,-92,-56,-138,-44,-112,0),
 (-6,2,.13,-.02,-88,-30,-110,-18,-70,6),
 (14,2,.11,.05,-78,2,-90,14,-40,10),
 (34,4,.14,.1,-50,42,-66,58,-14,14),
 (8,4,.13,.03,-22,6,-72,36,-48,6),
 sword=True,step=((0,.1,.07),(0,.26,.14)),sway=(0,.14)),
'StepSweepL':S(22,-1,.24,-70,
 (-46,12,.27,-.1,-64,-76,-94,-82,-40,0),
 (-12,15,.23,0,-74,-44,-87,-38,-34,10),
 (22,12,.18,.1,-78,6,-84,16,-30,20),
 (52,12,.24,.17,-74,60,-90,86,-50,34),
 (18,10,.18,.06,-44,16,-78,48,-46,18),
 sword=True,step=((.26,0,.13),(.1,-.04,.05)),sway=(.1,0)),
'StepSweepR':S(22,-1,.25,-56,
 (44,16,.28,.1,-50,56,-80,86,-36,30),
 (14,14,.22,.02,-66,32,-86,42,-30,18),
 (-16,10,.16,-.08,-78,-4,-90,-10,-28,6),
 (-46,6,.2,-.16,-86,-58,-102,-86,-44,0),
 (-24,8,.17,-.08,-54,-28,-100,-36,-60,0),
 sword=True,step=((-.1,.03,.05),(-.26,-.05,.13)),sway=(-.1,0)),
# --- Sword, low, sliding and airborne ---------------------------------------
'LowSweep':S(20,-1,.24,-75,
 (-30,30,.56,-.1,-30,-70,-52,-84,16,0),
 (-8,30,.55,-.02,-36,-40,-50,-40,22,0),
 (18,30,.54,.06,-42,6,-48,12,26,0),
 (38,28,.54,.1,-40,50,-52,80,18,0),
 (12,27,.54,.03,-32,8,-58,30,-8,0),mode='crouch',sword=True),
'RisingCut':S(28,-1,.3,-110,
 (-40,36,.64,-.14,-8,-44,-36,-56,44,0),
 (-12,28,.46,-.02,-36,-26,-56,-24,18,6),
 (20,10,.14,.08,-80,6,-94,16,-34,26),
 (42,0,.05,.13,-112,36,-134,50,-84,32),
 (12,14,.36,.04,-48,6,-90,20,-60,8),mode='crouch',sword=True),
'SlideCut':S(22,-1,.24,-60,
 (-34,-20,.9,-.14,-52,-78,-80,-84,-12,0),
 (-20,-21,.9,-.11,-56,-44,-76,-40,-6,0),
 (-2,-18,.89,-.07,-60,4,-74,14,-2,0),
 (14,-16,.89,-.04,-52,50,-70,76,-8,0),
 (-6,-20,.9,-.08,-40,6,-64,30,-18,0),
 mode='slide',sword=True,off=(26,42,8,33,13)),
'DownStrike':S(21,-1,.25,0,
 (-22,-4,.06,-.08,-138,-24,-166,-18,-158,20),
 (-4,12,.1,0,-118,-10,-138,-4,-116,24),
 (14,34,.18,.06,-70,6,-84,10,-36,30),
 (24,44,.26,.1,-40,10,-52,14,4,30),
 (6,24,.18,.03,-28,-6,-78,6,-50,20),
 mode='air',sword=True,air=(((-.3,-.56),(.34,-.66)),((-.34,-.5),(.56,-.62)))),
'AirCleave':S(28,-1,.3,0,
 (-30,-18,.02,-.12,-150,-34,-178,-28,-172,10),
 (-6,2,.08,0,-132,-14,-150,-8,-132,20),
 (18,40,.2,.08,-64,6,-76,10,-22,30),
 (30,56,.34,.12,-32,12,-44,18,18,30),
 (6,30,.22,.03,-22,-8,-70,6,-44,20),
 mode='air',sword=True,air=(((.28,-.58),(.46,-.46)),((-.4,-.66),(.3,-.8)))),
'SwordLand':S(12,-1,.3,0,
 (-8,22,.36,-.01,-22,-12,-72,4,-40,0),
 (-6,26,.44,-.01,-18,-12,-66,4,-30,0),
 (-6,24,.4,-.01,-20,-12,-68,4,-34,0),
 (-10,15,.27,-.02,-25,-10,-78,6,-52,2),
 (-12,9,.16,-.02,-28,-9,-84,7,-62,4),sword=True)}
label='Context'
book=next((a[4:] for a in args if a.startswith('set=')),None)
if book:exec(compile(open(out+'/'+book+'.py').read(),book+'.py','exec'))
hands={
'Open':(4,9,14,1,0),'Rest':(5,12,17,2,5),'Loose':(47,91,128,3,26),
'Boxing':(78,162,214,1,50),'Grip':(70,148,198,1,44),'Support':(62,134,182,1,38)}
def phase3(o,a,b,t,prep):
    if t<prep:return o.lerp(a,ease(t/prep))
    if t<.46:return a.lerp(b,ease((t-prep)/(.46-prep)))
    if t<.66:return b.copy()
    return b.lerp(o,ease((t-.66)/.34))
def pose(kind,t):
    pitch=2 if kind.startswith('Deep_') else 1 if kind.startswith('Down_') else -1 if kind.startswith('High_') else 0
    if pitch:kind=kind[5:]
    m=moves[kind]
    mode=m.get('mode','stand');sword=m.get('sword',False);active=m['side'];prep=m['prep']
    load,launch,hit,carryKey,settle=m['keys']
    base=stance[(mode,sword)]
    # The idle guard mirrors the yaw of the rear arm; so must the strike that leaves it.
    if (not sword and active==-1 and mode in ('stand','air')) or (active==1 and mode=='crouch'):
        base=base[:5]+(-base[5],base[6],-base[7])+base[8:]
    def at(q):
        # A held pose (a braced guard): the first key throughout, no excursion from the stance.
        if m.get('hold'):return tuple(load)
        # A move entered mid-strike (clash recoil, withdrawn strike) opens on its first key. Opening on the guard
        # made it snap up to 96 degrees at the elbow inside one sample; the game blends in from the strike itself.
        first=load if m.get('thrown') else base
        track=[(0,first),(.52*prep,mix(first,load,.48)),(prep,load),
               (prep+.51*(.46-prep),launch),(.46,hit),(.635,carryKey),(.836,settle),(1,base)]
        # Nonuniform cubic Hermite, with monotonic tangents at direction changes.
        q=max(0,min(1,q))
        i=next(j for j in range(7) if q<=track[j+1][0])
        a,l=track[i];b,r=track[i+1];v=(q-a)/(b-a)
        def slope(j,k):
            if j in (0,7):return 0
            h,p=track[j-1];mm,c=track[j];n,f=track[j+1]
            xx=(c[k]-p[k])/(mm-h);yy=(f[k]-c[k])/(n-mm)
            return 0 if xx*yy<=0 else 2*xx*yy/(xx+yy)
        return tuple(left+(right-left)*ease(v)+(b-a)*v*(1-v)*((1-v)*slope(i,k)-v*slope(i+1,k)) for k,(left,right) in enumerate(zip(l,r)))
    # The pelvis leads by two samples, chest by one, while wrists trail.
    pulse=sin(pi*t)**2
    twist,lean,drop,shift=at(t+.048*pulse)[:4]
    ua,uy,fa,fy,ha,heel=at(t)[4:]
    turn=at(t+.024*pulse)[0]
    ha=at(t-.021*pulse)[8]
    heel=at(t+.039*pulse)[9]
    if mode=='slide':turn*=.78
    if pitch:
        amount=ease(t/.37)*ease((1-t)/.31)
        grounded=mode=='stand'
        if pitch>0:
            if grounded:drop+=.125*amount
            lean+=(12 if grounded else 8)*amount
            ua+=amount*(26 if sword else 37)
            fa+=amount*(33 if sword else 39)
            ha+=amount*(35 if sword else 39)
            if pitch==2:
                drop+=.085*amount
                lean+=8*amount
                ua+=10*amount
                fa+=14*amount
                ha+=17*amount
        else:
            if grounded:drop-=.071*amount
            lean-=(15 if grounded else 9)*amount
            ua-=29*amount
            fa-=29*amount
            ha-=29*amount
    plant=ease((t-.12)/.29)*ease((1-t)/.28)
    lift=ease((t-.07)/.16)*ease((.42-t)/.19)
    late=ease((t-.3)/.16)*ease((.66-t)/.19)
    low=min(1,max(0,drop/SQUAT)) if mode=='crouch' else 0
    sway=m.get('sway',(0,0))
    if mode=='slide':root=V((shift,.109,-drop))
    elif mode=='crouch':root=V((shift,.176*low-shift*.44*(1-low),-drop))
    else:root=V((shift+sway[0]*plant,-shift*.44+sway[1]*plant,-drop))
    # Side lean for steps taken across the body's line.
    tilt=m.get('tilt',0)*plant
    D={'Root':Q(),'Hips':z(twist)@y(shift*22),'Spine':y(.5*tilt)@x(.46*lean)@z(turn*1.1),
       'Chest':y(tilt)@x(lean)@z(1.34*turn),'Neck':x(lean*.59)@z(.4*turn),'Head':x(5+lean*.12)@z(.12*turn)}
    hip=B['Hips'].head_local+root
    for prefix,s in [('Left',1),('Right',-1)]:
        def b(k):return B[prefix+k]
        def put(k,q):D[prefix+k]=q
        lead=s==1
        striking=active==s
        put('Shoulder',D['Chest']@y(-s*(4+6*striking*pulse)))
        u,az,f,bz,h=ua,uy,fa,fy,ha
        if 'arms' in m:
            u,az,f,bz,h=m['arms'][0 if lead else 1]
            # The free arm counters the driving hip.
            u+=(twist-base[0])*s*.5
        elif not striking:
            if m.get('both'):az,bz=-az,-bz
            elif lead and 'off' in m:u,az,f,bz,h=m['off']
            elif not lead and 'rear' in m:u,az,f,bz,h=m['rear']
            elif lead and sword:
                carry=turn*.89
                u,az,f,bz,h=(-23+carry,20+abs(carry)*.62,-84+carry*1.63,-20+carry*1.72,-77+carry*1.66)
                if mode=='crouch':u,f,h=u+14*low,f+18*low,h+30*low
                if mode=='air':u,az,f,bz,h=mix((u,az,f,bz,h),(24,34,-52,26,-48),pulse)
            else:
                u,az,f,bz,h=(-33+twist*s*.27,14*s,-139+abs(twist)*.3,-17*s,-135)
                counter=at(t-.04*pulse)[0]-base[0]
                az+=.22*counter
                u+=.19*counter
                f-=.18*counter
                if mode=='air':u,az,f,bz,h=mix((u,az,f,bz,h),(32,30*s,-38,20*s,-34),pulse)
        rollHand=m['roll']*pulse if striking else 0
        put('UpperArm',z(az)@x(u)@y(s*18+rollHand*.21))
        put('LowerArm',z(bz)@x(f)@y(s*21+rollHand*.58))
        put('Hand',z(bz)@x(h)@y(s*18+rollHand))
        style=(m.get('hands') or (None,None))[0 if lead else 1] or m.get('hand') or ('Grip' if sword and not lead else 'Support' if sword else 'Boxing')
        curl=hands[style]
        for digit in ['Index','Middle','Ring','Little','Thumb']:
            for j in range(1,4):
                if digit=='Thumb':
                    q=z(-s*curl[4]*(.61,.13,0)[j-1])@x(curl[4]*(-.11,1.39,2.1)[j-1])@y(s*curl[4]*(.54,.88,.53)[j-1])
                else:
                    bend=curl[j-1]+curl[3]*(['Index','Middle','Ring','Little'].index(digit)-1)
                    gather={'Index':12,'Middle':4,'Ring':-4,'Little':-16}[digit]
                    if style=='Boxing' and digit=='Index' and j==1:bend-=4
                    q=z(-s*gather*min(.16,bend/510))@y(s*bend)
                    if style in ('Open','Rest'):q=y(s*bend)
                put(digit+str(j),D[prefix+'Hand']@q)
        A=hip+D['Hips']@(b('UpperLeg').head_local-B['Hips'].head_local)
        L=b('UpperLeg').length
        N=b('LowerLeg').length
        pole=V((.29*s,-1,0))
        pivot=V((s*.38,-.288,.102))
        fix=True
        if mode=='slide':
            ankle=V((.39,-1.022,.224)) if lead else V((-.67,.24,.322))
            roll,yaw=(-19,-6) if lead else (23,30)
            if not lead:pole=V((-.85,-1,.3))
            fix=False
            if lead and 'kick' in m:
                chamber,extend=m['kick']
                ankle=phase3(ankle,V(chamber),V(extend),t,prep)
                # Heel leads the strike; the toes pull back out of the way.
                roll=-19-23*ease((t-prep)/(.46-prep))*ease((1-t)/.34)
                pole=V((.5,-.4,1))
        elif mode=='crouch':
            roll,yaw=(0 if lead else heel),s*8
            ankle=V((s*.385,-.046*s,.235))
        elif mode=='air':
            first,second=m['air']
            k=0 if lead else 1
            rest=((-.22,-.74),(.2,-.8))[k]
            reach=phase3(V((*rest,0)),V((*first[k],0)),V((*second[k],0)),t,prep)
            ankle=A+V((s*.03,reach.x*(L+N),reach.y*(L+N)))
            roll,yaw=24+heel*.3,s*6
            fix=False
        else:
            roll=max(0,(-twist-14)*.93) if lead else heel
            yaw=(-6+roll*.62) if lead else (17-roll*.86)
            ankle=V((s*.36,-s*.228,.235))
            dx,dy,dz=m.get('step',((0,0,0),(0,0,0)))[0 if lead else 1]
            # The foot that travels furthest leaves first; the other follows under the hips.
            first=abs(dx)+abs(dy)>=.2
            ankle+=V((dx*plant,dy*plant,dz*(lift if first else late)))
        if fix:
            offset=b('Foot').head_local-pivot
            ankle+=z(yaw)@x(roll)@offset-offset
        axis=(ankle-A).normalized()
        d=min((ankle-A).length,L+N-.002)
        along=(L*L-N*N+d*d)/(2*d)
        knee=A+axis*along+(pole-axis*pole.dot(axis)).normalized()*sqrt(max(0,L*L-along*along))
        for n,v in [('UpperLeg',knee-A),('LowerLeg',A+axis*d-knee)]:
            put(n,(b(n).tail_local-b(n).head_local).rotation_difference(v))
        put('Foot',z(yaw)@x(roll))
        put('Toes',z(yaw))
    return root,D
def solve(kind,t,prev=None):
    """Bone-local bases for one sample, hemisphere-matched to the previous one."""
    offset,delta=pose(kind,t)
    result={}
    for n in names:
        b=B[n]
        rot=b.matrix_local.to_quaternion()
        basis=rot.inverted()@delta[b.parent.name].inverted()@delta[n]@rot
        if prev and n in prev:basis.make_compatible(prev[n])
        result[n]=basis
    return offset,result
def show(kind,t):
    offset,basis=solve(kind,t)
    for n in names:
        p=P[n]
        p.rotation_mode='QUATERNION'
        p.rotation_quaternion=basis[n]
        if n=='Hips':p.location=B[n].matrix_local.to_quaternion().inverted()@offset
    bpy.context.view_layer.update()
chosen=[k for k in moves if not only or k in only]
variants=['','Down_','High_']
def plain(k):return k.endswith('Land') or moves[k].get('plain',False)
cycles=[(d+k,moves[k]['frames'],0,0) for d in variants for k in chosen if not (d and plain(k))]
cycles+=[('Deep_'+k,moves[k]['frames'],0,0) for k in chosen if moves[k].get('mode','stand')=='stand' and not plain(k)]
def unity(q):return (q.x,-q.y,-q.z,q.w)
if not only:
    with open(out+'/'+label.lower()+'.json','w') as f:
        json.dump({k:dict(frames=v['frames'],prep=v['prep'],mode=v.get('mode','stand'),sword=v.get('sword',False)) for k,v in moves.items()},f,indent=1)
    with open(out+'/Dungeon'+label+'.bytes','wb') as file:
        def write(fmt,*data):file.write(struct.pack('<'+fmt,*data))
        write('iii',1,len(names),len(cycles))
        for n in names:
            write('B',len(n))
            file.write(n.encode())
        for kind,count,stride,stance_ in cycles:
            keep='save' in args and kind in moves
            if keep:
                act=bpy.data.actions.new('AN_'+kind)
                act.use_fake_user=True
                rig.animation_data.action=act
            write('B',len(kind))
            file.write(kind.encode())
            # Preserve short contacts between presentation frames in the game sampler.
            density=2
            write('iff',count*density,stride,stance_)
            prev=None
            for i in range(count*density+1):
                offset,basis=solve(kind,i/(count*density),prev)
                prev=basis
                write('fff',-offset.x*.5,offset.z*.5,-offset.y*.5)
                for n in names:
                    b=B[n]
                    rot=b.matrix_local.to_quaternion()
                    if keep:
                        p=P[n]
                        p.rotation_mode='QUATERNION'
                        p.rotation_quaternion=basis[n]
                        p.keyframe_insert('rotation_quaternion',frame=i/density+1,group=n)
                        if n=='Hips':
                            p.location=rot.inverted()@offset
                            p.keyframe_insert('location',frame=i/density+1,group=n)
                    local=b.parent.matrix_local.to_quaternion().inverted()@rot@basis[n]
                    write('ffff',*unity(local))
            if keep:rig.animation_data.action=None
    print(label.upper(),'wrote',len(cycles),'clips',len(names),'bones')
if 'sheets' in args:
    # Six keys per strike: front row below, right profile above.
    os.makedirs(out+'/'+label+'Views',exist_ok=True)
    body=next(o for o in sc.objects if o.type=='MESH' and any(md.type=='ARMATURE' for md in o.modifiers))
    for o in sc.objects:o.hide_render=True
    cam=bpy.data.cameras.new('Sheet');cam.type='ORTHO';cam.ortho_scale=16.4
    eye=bpy.data.objects.new('Sheet',cam);sc.collection.objects.link(eye)
    eye.location=(6.5,-40,4.0);eye.rotation_euler=(radians(90),0,0)
    sc.camera=eye
    sc.render.engine='BLENDER_WORKBENCH'
    sc.render.resolution_x=1920;sc.render.resolution_y=1010;sc.render.resolution_percentage=next((int(a[6:]) for a in args if a.startswith('scale=')),100)
    sc.display.shading.light='STUDIO';sc.display.shading.color_type='OBJECT'
    sc.display.shading.show_cavity=True;sc.display.shading.cavity_type='BOTH'
    sc.render.film_transparent=False
    sc.render.image_settings.file_format='PNG'
    def slab(size,at,color):
        me=bpy.data.meshes.new('slab')
        w,d,h=size
        me.from_pydata([(-w,-d,-h),(w,-d,-h),(w,d,-h),(-w,d,-h),(-w,-d,h),(w,-d,h),(w,d,h),(-w,d,h)],[],
            [(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)])
        ob=bpy.data.objects.new('slab',me);sc.collection.objects.link(ob)
        ob.location=at;ob.color=color
        return ob
    for row in (0,4.25):slab((8.6,1.6,.012),(6.5,0,row-.012),(.2,.21,.24,1))
    grip=B['RightHand']
    hold=grip.head_local+(grip.tail_local-grip.head_local)*.62
    steel=bpy.data.meshes.new('steel')
    steel.from_pydata([(-.03,.24,-.05),(.03,.24,-.05),(.03,.24,.05),(-.03,.24,.05),(-.012,-1.62,-.035),(.012,-1.62,-.035),(.012,-1.62,.035),(-.012,-1.62,.035),
        (-.04,-.02,-.2),(.04,-.02,-.2),(.04,-.02,.2),(-.04,-.02,.2),(-.04,.05,-.2),(.04,.05,-.2),(.04,.05,.2),(-.04,.05,.2)],[],
        [(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0),(8,9,10,11),(15,14,13,12),(8,12,13,9),(9,13,14,10),(10,14,15,11),(11,15,12,8)])
    for kind in chosen:
        m=moves[kind];prep=m['prep']
        made=[]
        for i,t in enumerate([0,prep,prep+.51*(.46-prep),.46,.635,.836]):
            show(kind,t)
            dg=bpy.context.evaluated_depsgraph_get()
            snap=bpy.data.meshes.new_from_object(body.evaluated_get(dg))
            held=rig.matrix_world@P['RightHand'].matrix@grip.matrix_local.inverted()@M.Translation(hold)
            for place in (M.Translation((i*2.6,0,0)),M.Translation((i*2.6,0,4.25))@M.Rotation(radians(90),4,'Z')):
                ob=bpy.data.objects.new('snap',snap);sc.collection.objects.link(ob)
                ob.matrix_world=place@body.matrix_world
                ob.color=(.72,.73,.78,1) if i!=3 else (.86,.72,.6,1)
                made.append(ob)
                if m.get('sword'):
                    sw=bpy.data.objects.new('steel',steel);sc.collection.objects.link(sw)
                    sw.matrix_world=place@held
                    sw.color=(.5,.75,.9,1)
                    made.append(sw)
        sc.render.filepath=out+'/'+label+'Views/'+kind+'.png'
        bpy.ops.render.render(write_still=True)
        for ob in made:bpy.data.objects.remove(ob)
    print(label.upper(),'sheets',len(chosen))
if 'save' in args:
    for o in sc.objects:o.hide_render=False
    bpy.ops.wm.save_as_mainfile(filepath=out+'/Dungeon'+label+'.blend')
