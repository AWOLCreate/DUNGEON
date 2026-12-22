# FxSigns.png: the shapes that say what a thing is (runes, feathers, coins, snow, lightning, circles of power). 2048, 8x8 of 256.
# Run in a scratch folder; copy signs.png to Assets/Resources/Fx/FxSigns.png.  R shade, G hot core, B unused, A shape, as FxBits.
import cairocffi as cairo,numpy as np,cv2,math,random
N=256;S=2;M=N*S
cells=[]
class C:
    # A cell drawn in white on nothing, in units of -1..1, y up.
    def __init__(s): s.s=cairo.ImageSurface(cairo.FORMAT_ARGB32,M,M);c=s.c=cairo.Context(s.s);c.translate(M/2,M/2);c.scale(M/2,-M/2);c.set_line_cap(cairo.LINE_CAP_ROUND);c.set_line_join(cairo.LINE_JOIN_ROUND);s.g(1)
    def g(s,v): s.c.set_source_rgb(0,0,v)      # shade goes in one channel
    def line(s,p,w,close=False):
        s.c.set_line_width(w);s.c.move_to(*p[0]);[s.c.line_to(*q) for q in p[1:]]
        if close:s.c.close_path()
        s.c.stroke()
    def poly(s,p,v=1): s.g(v);s.c.move_to(*p[0]);[s.c.line_to(*q) for q in p[1:]];s.c.close_path();s.c.fill()
    def ring(s,r,w): s.c.set_line_width(w);s.c.new_sub_path();s.c.arc(0,0,r,0,2*math.pi);s.c.stroke()
    def out(s):
        a=np.frombuffer(s.s.get_data(),np.uint8).reshape(M,s.s.get_stride()//4,4)[:,:M].astype(np.float32)/255
        a=cv2.resize(a,(N,N),interpolation=cv2.INTER_AREA);al=a[...,3];return np.where(al>.002,a[...,0]/np.maximum(al,1e-3),0),al
def glow(d,wide=5,strength=.55,core=1):
    # A line of light: white along the middle, its own colour round it.
    _,a=d.out();h=cv2.GaussianBlur(a,(0,0),wide);h2=cv2.GaussianBlur(a,(0,0),wide*3);put(np.ones_like(a),cv2.GaussianBlur(a,(0,0),1)*core,np.clip(a+h*strength+h2*strength*.6,0,1))
def solid(d,core=0): sh,a=d.out();put(sh,np.clip((sh-.75)*4,0,1)*core,a)
yy,xx=np.mgrid[0:N,0:N];X=(xx+.5)/N*2-1;Y=1-(yy+.5)/N*2;R=np.hypot(X,Y);edge=np.clip((1-np.maximum(abs(X),abs(Y)))*16,0,1)
def put(shade,core,a): cells.append(np.dstack([np.clip(shade,0,1),np.clip(core,0,1),np.zeros_like(a),np.clip(a*edge,0,1)]).astype(np.float32))
rnd=random.Random(5)
# 0-7 runes: a stave and what is cut across it
for k in range(8):
    d=C();r=random.Random(40+k);d.line([(0,-.62),(0,.62)] if k%3 else [(-.3,-.6),(-.3,.6)],.085);x0=0 if k%3 else -.3
    for i in range(2+k%2):
        y=r.uniform(-.35,.55);s=r.choice([-1,1]) if k%3 else 1;d.line([(x0,y),(x0+s*r.uniform(.28,.5),y+r.uniform(-.42,.42))]+([(x0,y-r.uniform(.3,.5))] if r.random()<.5 else []),.085)
    if k in(2,5): d.c.set_line_width(.07);d.c.new_sub_path();d.c.arc(0,.1,.3,0,6.3);d.c.stroke()
    glow(d)
# 8 mending cross  9 sunburst  10 skull  11-12 feathers  13-14 leaves  15 petal
d=C();d.line([(0,-.5),(0,.5)],.26);d.line([(-.5,0),(.5,0)],.26);glow(d,7,.5,.9)
d=C()
for i in range(16): a=i/16*2*math.pi;l=.86 if i%2==0 else .5;d.poly([(math.cos(a-.06)*.2,math.sin(a-.06)*.2),(math.cos(a)*l,math.sin(a)*l),(math.cos(a+.06)*.2,math.sin(a+.06)*.2)])
d.c.arc(0,0,.2,0,6.3);d.c.fill();glow(d,6,.4)
d=C();d.g(1);d.c.arc(0,.14,.5,0,6.3);d.c.fill();d.poly([(-.3,-.2),(.3,-.2),(.24,-.62),(-.24,-.62)]);d.c.set_operator(cairo.OPERATOR_CLEAR)
for x in(-.2,.2): d.c.new_sub_path();d.c.arc(x,.08,.14,0,6.3);d.c.fill()
d.poly([(0,-.06),(-.07,-.22),(.07,-.22)]);[d.line([(x,-.42),(x,-.62)],.035) for x in(-.1,0,.1)];glow(d,6,.45,.8)
def feather(bend,seed):
    d=C();r=random.Random(seed)
    for i in range(64):
        t=i/63;y=-.5+t*1.38;x=bend*math.sin(t*2.2)*.3;w=.30*math.sin(min(1,t*1.12+.06)*math.pi)**.6*(1 if r.random()>.06 else .5)
        for sg in(-1,1): d.g(.62+.3*r.random()*(1 if sg>0 else .7));d.line([(x,y-.06),(x+sg*w,y+.13)],.030)
    d.g(.98);d.line([(bend*math.sin(t*2.2)*.3,-.5+t*1.38) for t in np.linspace(-.28,1,20)],.028);solid(d,.2)
feather(1,3);feather(-.6,8)
def leaf(k):
    d=C();pts=[];n=24
    for sg in(1,-1):
        for i in range(n+1): t=i/n if sg>0 else 1-i/n;w=(.42 if k else .3)*math.sin(t*math.pi)**.75*(1+.12*math.sin(t*22)*k);pts.append((sg*w,-.72+t*1.44))
    d.poly(pts,.72);d.poly(pts[:n+1]+[(0,-.72)],.95);d.g(.5);d.line([(0,-.92),(0,.66)],.03)
    for i in range(5): y=-.42+i*.2;d.line([(0,y),(.24,y+.16)],.018);d.line([(0,y),(-.24,y+.16)],.018)
    solid(d)
leaf(0);leaf(1)
a=np.clip((.55-np.hypot(X*1.5,(Y-.05)*(.8+.35*np.clip(-Y,0,1))))*12,0,1);put(.72+.28*np.clip(Y+.4,0,1)-.2*np.exp(-(X/.05)**2),np.zeros_like(a),a)
# 16 coin  17 coin on edge  18 ward cell  19 parchment  20 cloth  21-22 clay  23 shaving
d=C();d.g(.78);d.c.arc(0,0,.62,0,6.3);d.c.fill();d.g(1);d.ring(.55,.07);d.g(.55);d.ring(.44,.03);d.g(1);d.line([(-.16,-.22),(0,.26),(.16,-.22)],.09);d.line([(-.1,-.05),(.1,-.05)],.06);solid(d,.9)
d=C();d.g(.7);d.poly([(-.62,-.10),(.62,-.10),(.62,.10),(-.62,.10)],.75);[d.poly([(x,-.1),(x+.035,-.1),(x+.035,.1),(x,.1)],1) for x in np.arange(-.58,.58,.1)];solid(d,.9)
hx=[(math.cos(i*math.pi/3+math.pi/6)*.78,math.sin(i*math.pi/3+math.pi/6)*.78) for i in range(6)];d=C();d.line(hx,.06,True);_,a=d.out();fill=C();fill.poly(hx);_,f=fill.out();b=cv2.GaussianBlur(a,(0,0),14);put(np.ones_like(a),a,np.clip(a+f*(b*1.1+.10),0,1))
def scrap(seed,k,rough,v0,holes=0):
    d=C();r=random.Random(seed);p=[(math.cos(i/k*6.283)*(.62+r.uniform(-rough,rough)),math.sin(i/k*6.283)*(.5+r.uniform(-rough,rough))) for i in range(k)];d.poly(p,v0)
    q=[(x*.94-.03,y*.94+.04) for x,y in p];d.poly(q,min(1,v0+.22));return d
d=scrap(4,16,.1,.6);d.g(.55);[d.line([(-.36,y),(.3-abs(y)*.3,y)],.022) for y in(-.2,-.06,.08,.22)];solid(d)
d=scrap(9,13,.2,.55);d.g(.6);[d.line([(-.4+i*.16,-.4),(-.3+i*.16,.36)],.014) for i in range(5)];solid(d)
for sd in(2,7):
    r=random.Random(sd);p=[(math.cos(a)*(q),math.sin(a)*q*.72) for a,q in((i/5*6.283+r.uniform(-.3,.3),r.uniform(.55,.85)) for i in range(5))];d=C();d.poly(p,.62);d.poly([(x*.86-.02,y*.8+.07) for x,y in p],.95);solid(d)
d=C();[ (d.g(.55+.45*abs(math.sin(t*5))),d.line([(math.cos(t*4.2)*(.2+t*.42),math.sin(t*4.2)*(.2+t*.42)),(math.cos(t*4.2+.12)*(.2+t*.42),math.sin(t*4.2+.12)*(.2+t*.42))],.12)) for t in np.linspace(0,1,60)];solid(d,1)
# 24-26 snow  27-28 bubbles  29 glass  30 link  31 rivet
for k in range(3):
    d=C();r=random.Random(70+k);br=[(r.uniform(.25,.8),r.uniform(.12,.3)) for _ in range(3)]
    for i in range(6):
        a=i*math.pi/3;q=lambda x,y:(math.cos(a)*x-math.sin(a)*y,math.sin(a)*x+math.cos(a)*y);d.line([(0,0),q(.86,0)],.045)
        for x,l in br: d.line([q(x,0),q(x+l*.7,l)],.034);d.line([q(x,0),q(x+l*.7,-l)],.034)
    glow(d,3,.4,.8)
for e,h in((.72,.9),(.5,.7)):
    r=np.exp(-((R-e)/.045)**2)*.8+.22*np.clip(R/e,0,1)**3*(R<e);hi=np.exp(-(((X+.3*e)/.13)**2+((Y-.42*e)/.09)**2))*h;put(np.clip(.5+.5*Y,0,1),np.clip(hi+.5*np.exp(-((R-e)/.02)**2)*(Y>0),0,1),np.clip(r+hi,0,1))
d=C();d.poly([(-.5,-.66),(.18,.8),(.44,-.2)],.55);d.poly([(-.5,-.66),(.18,.8),(-.02,-.1)],.95);d.g(1);d.line([(-.5,-.66),(.18,.8)],.02);solid(d,1)
d=C();d.g(.6);d.c.save();d.c.scale(.62,1);d.ring(.62,.24);d.g(.98);d.ring(.66,.08);d.c.restore();solid(d,.6)
d=C();d.g(.6);d.c.arc(0,0,.5,0,6.3);d.c.fill();d.g(1);d.c.arc(-.08,.12,.3,0,6.3);d.c.fill();solid(d,.8)
# 32-39 small lightning
for k in range(8):
    d=C();r=random.Random(90+k)
    def run(a,b,w,dep=0):
        p=[a,b]
        for s in range(5):
            q=[p[0]]
            for u,v in zip(p,p[1:]): l=math.hypot(v[0]-u[0],v[1]-u[1]);q+=[((u[0]+v[0])/2+r.uniform(-.24,.24)*l,(u[1]+v[1])/2+r.uniform(-.24,.24)*l),v]
            p=q
        for i in range(len(p)-1): d.line([p[i],p[i+1]],w*(1-.6*i/len(p)))
        if dep<2:
            for _ in range(2): j=r.randrange(4,len(p)-6);an=math.atan2(b[1]-a[1],b[0]-a[0])+r.choice([-1,1])*r.uniform(.4,.9);l=math.hypot(b[0]-a[0],b[1]-a[1])*r.uniform(.3,.5);run(p[j],(p[j][0]+math.cos(an)*l,p[j][1]+math.sin(an)*l),w*.55,dep+1)
    a=r.uniform(0,6.28);run((math.cos(a)*.75,math.sin(a)*.75),(-math.cos(a+r.uniform(-.6,.6))*.75,-math.sin(a+r.uniform(-.6,.6))*.75),.05);glow(d,4,.55)
# 40-47 circles of power: arcane, holy, frost, fire, death, weight, storm, ward
def pol(r,a): return(math.cos(a)*r,math.sin(a)*r)
def base(*rs):
    d=C();[d.ring(r,w) for r,w in rs];return d
def around(d,n,f): [f(i/n*2*math.pi,i) for i in range(n)]
d=base((.9,.022),(.72,.014),(.4,.016));[d.line([pol(.72,a+i*2*math.pi/3+o) for i in range(3)],.014,True) for a,o in((0,math.pi/2),(math.pi,math.pi/2))]
def tick(a,i): r=random.Random(i);p=pol(.81,a);t=a;d.line([pol(.765,a),pol(.855,a+r.uniform(-.05,.05))],.016);d.line([pol(.80,a-.03),pol(.84,a+.04)],.014)
around(d,28,tick);glow(d,4,.5)
d=base((.9,.02),(.84,.012),(.34,.03));around(d,24,lambda a,i:d.poly([pol(.40,a-.05),pol(.80 if i%2==0 else .62,a),pol(.40,a+.05)]));glow(d,4,.45)
d=base((.62,.014),);
def br(a,i):
    d.line([(0,0),pol(.92,a)],.018)
    for x,l in((.3,.18),(.5,.24),(.7,.18)): [d.line([pol(x,a),(pol(x,a)[0]+math.cos(a+s*.9)*l,pol(x,a)[1]+math.sin(a+s*.9)*l)],.014) for s in(-1,1)]
around(d,6,br);d.line([pol(.62,i*math.pi/3+math.pi/6) for i in range(6)],.014,True);glow(d,4,.5)
d=base((.5,.03),(.42,.012));around(d,18,lambda a,i:d.line([pol(.52,a-.10),pol(.66,a-.02),pol(.72+.2*(i%2),a+.12),pol(.62,a+.10),pol(.52,a+.13)],.02,True));glow(d,5,.55)
d=base((.86,.014),(.56,.018));around(d,12,lambda a,i:(d.poly([pol(.58,a-.07),pol(.84 if i%3 else .97,a+.10),pol(.58,a+.05)]),d.line([pol(.56,a),pol(.42,a+.3)],.013)));around(d,3,lambda a,i:d.line([pol(.3,a),pol(.12,a+.5)],.04));glow(d,4,.45)
d=C()
for r0,n,off in((.9,3,.2),(.7,4,.9),(.5,2,.1),(.3,3,.5)):
    for i in range(n): d.c.set_line_width(.03*r0+.008);d.c.new_sub_path();d.c.arc(0,0,r0,off+i*6.283/n,off+(i+.72)*6.283/n);d.c.stroke()
d.c.arc(0,0,.09,0,6.3);d.c.fill();glow(d,5,.5)
d=base((.9,.014),);
for q in(.74,.5): p=[pol(q+(.07 if i%2 else -.07),i/22*6.283) for i in range(22)];d.line(p,.018,True)
glow(d,4,.55)
d=base((.88,.03),(.78,.012),(.2,.03));d.line([pol(.78,i*math.pi/2) for i in range(4)],.016,True);d.line([pol(.78,i*math.pi/2+math.pi/4) for i in range(4)],.016,True);around(d,8,lambda a,i:d.line([pol(.24,a),pol(.5,a)],.012));glow(d,4,.5)
# 48 crescent  49 speed lines  50 claw marks  51 ripple  52 splash crown  53 web  54 spore  55 moth
r1=np.hypot(X,Y+.35);r2=np.hypot(X,Y+.62);a=np.clip((.95-r1)*14,0,1)*np.clip((r2-1.06)*8+.5,0,1)*np.clip((1-np.abs(X)/.9)*4,0,1);put(np.ones_like(a),np.clip((r1-.8)*7,0,1)*a,cv2.GaussianBlur(a.astype(np.float32),(0,0),1.5))
d=C();r=random.Random(3)
for i in range(11): x=-.6+i*.12+r.uniform(-.03,.03);l=r.uniform(.25,.8)*(1-abs(x)*.6);o=r.uniform(-.2,.2);d.poly([(x-.012,o-l),(x,o+l),(x+.012,o-l)])
glow(d,3,.5,.8)
d=C()
for x,l in((-.36,.62),(0,.8),(.36,.62)): d.poly([(x-.02,l),(x+.09,.1),(x+.02,-l),(x-.05,0)])
glow(d,3,.4,.9)
r=np.exp(-((R-.82)/.03)**2)+.55*np.exp(-((R-.62)/.035)**2)+.25*np.exp(-((R-.42)/.04)**2);put(np.clip(.6+.5*Y,0,1),r*.7,r)
d=C();r=random.Random(12);d.g(.75)
for i in range(13): x=-.7+i*.117;h=.25+.6*(1-(x/.8)**2)**.5*r.uniform(.5,1);d.poly([(x*.7-.05,-.6),(x-.012+x*.12,-.6+h),(x*.7+.05,-.6)],r.uniform(.7,1));d.c.arc(x*1.14,-.6+h+.09,.035,0,6.3);d.c.fill()
d.poly([(-.55,-.52),(.55,-.52),(.42,-.68),(-.42,-.68)],.7);solid(d,.5)
d=C();d.g(.9);[d.line([(0,.85),(math.sin(a)*1.3,.85-1.6*math.cos(a))],.012) for a in(-.62,-.3,0,.28,.6)]
for q in(.4,.7,1.0,1.32): d.line([(math.sin(a)*q*(1-.05*(i%2)),.85-q*1.2*math.cos(a)*(1-.04*(i%2))) for i,a in enumerate(np.linspace(-.62,.6,9))],.010)
solid(d)
r=np.random.RandomState(4);an=np.arctan2(Y,X);sp=np.clip((.42+.10*np.sin(an*14)*(R>.2)-R)*8,0,1)+.35*np.clip(1-R/.8,0,1)**2;put(.7+.3*np.clip(Y+X*.4,-1,1),np.exp(-(R/.16)**2),sp)
d=C()
for s in(-1,1): d.poly([(0,.12),(s*.42,.62),(s*.78,.46),(s*.7,.08),(s*.3,-.02)],.9);d.poly([(0,.05),(s*.42,-.02),(s*.5,-.44),(s*.2,-.4)],.68);d.g(.45);d.line([(s*.1,.14),(s*.6,.44)],.03)
d.g(.4);d.line([(0,.26),(0,-.3)],.10);solid(d)
# 56 falling chevrons  57 rising chevrons  58 flame sign  59 eye  60 fang  61 bone  62 scale  63 wisp
for sg in(-1,1): d=C();[d.line([(-.42,sg*(y-.24)),(0,sg*(y)),(.42,sg*(y-.24))],.12) for y in(.55,.2,-.15)];glow(d,5,.5,.8)
d=C();d.c.move_to(0,.82);d.c.curve_to(.1,.4,.52,.2,.42,-.26);d.c.curve_to(.34,-.66,-.34,-.66,-.42,-.26);d.c.curve_to(-.46,.02,-.2,.1,-.18,.36);d.c.curve_to(-.02,.3,.0,.6,0,.82);d.c.fill();_,a=d.out();inn=np.exp(-((X/.18)**2+((Y+.3)/.24)**2));put(np.ones_like(a),inn,np.clip(a*.8+cv2.GaussianBlur(a,(0,0),9)*.5,0,1))
d=C();d.c.move_to(-.8,0);d.c.curve_to(-.4,.52,.4,.52,.8,0);d.c.curve_to(.4,-.52,-.4,-.52,-.8,0);d.c.set_line_width(.07);d.c.stroke();d.c.arc(0,0,.24,0,6.3);d.c.fill();glow(d,6,.55)
d=C();d.poly([(-.22,.7),(.26,.66),(.1,-.1),(-.12,-.85),(-.2,-.1)],.7);d.poly([(-.22,.7),(.06,.68),(-.02,-.1),(-.12,-.85),(-.2,-.1)],1);solid(d,.3)
d=C();d.g(.82);d.line([(0,-.5),(0,.5)],.2);[ (d.c.arc(x,y,.17,0,6.3),d.c.fill()) for x in(-.14,.14) for y in(-.6,.6)];d.g(1);d.line([(-.05,-.5),(-.05,.5)],.06);solid(d)
d=C();p=[(0,-.75),(.5,-.1),(.42,.5),(0,.7),(-.42,.5),(-.5,-.1)];d.poly(p,.6);d.poly([(x*.8-.05,y*.8+.06) for x,y in p],.92);d.g(.6);d.line([(0,-.6),(0,.5)],.03);solid(d,.5)
d=C();[d.line([(math.sin(t*4.4)*.42*(1-t*.55),-.8+t*1.6),(math.sin((t+.02)*4.4)*.42*(1-(t+.02)*.55),-.8+(t+.02)*1.6)],.16*math.sin(min(1,t*1.05)*math.pi)**.7+.01) for t in np.linspace(0,.98,50)];glow(d,9,.7,.6)
assert len(cells)==64,len(cells)
at=np.vstack([np.hstack(cells[i*8:i*8+8]) for i in range(8)]);cv2.imwrite('signs.png',(at*255+.5).astype(np.uint8)[...,[2,1,0,3]])
