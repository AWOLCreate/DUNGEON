# Writes Assets/Resources/Fx/FxBook.json, the effect book Assets/Scripts/Fx.cs plays. Change a number, run it, press Play.
# count, life (s), size (m), speed (m/s) are ranges; fade = rise until, hold until, most opacity; grow = size at birth, at death.
import json,os,sys
sys.modules['recipes']=sys.modules[__name__]
BOOK=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../../Assets/Resources/Fx/FxBook.json')
L=[]
def fx(name,*layers): L.append(dict(name=name,layers=list(layers)))
def ly(sheet,look,count,life,size,speed,**k):
    d=dict(sheet=sheet,look=look,count=count,life=life,size=size,speed=speed,cell=0,cells=1,spread=180.,lift=0.,along=0.,gravity=0.,drag=0.,grow=[1.,1.],fade=[.0,.6,1.],color=[1,1,1],tinted=1.,gain=1.,add=0.,stretch=0.,spin=0.,jitter=0.,flat=0,delay=0.,wander=0.,stand=0.,max=96,up=0)
    for a in k: assert a in d,a
    d.update(k); L_=d; return L_
# shorthand
dot=dict(cell=0); 
def flash(size,life=.09,gain=6,**k): return ly('bits','glow',[1,1],[life,life*1.3],[size,size*1.15],[0,0],cell=2,fade=[0,.1,1],grow=[.6,1.2],gain=gain,add=1,max=24,**k)
def halo(size,life=.16,gain=1.6,**k): return ly('bits','glow',[1,1],[life,life*1.3],[size,size*1.1],[0,0],cell=0,fade=[0,.05,.8],grow=[.7,1.1],gain=gain,add=1,max=24,**k)
def sparks(n,speed,life=[.25,.6],size=[.012,.026],gain=7,**k):
    d=dict(cell=0,stretch=.035,gravity=1.3,drag=1.1,fade=[0,.55,1],grow=[1,.25],gain=gain,add=1,max=256,wander=0.);d.update(k);return ly('bits','glow',n,life,size,speed,**d)
def dust(n,size,life=[.6,1.2],speed=[.3,.9],**k):
    d=dict(cell=0,drag=2.6,lift=.25,gravity=-.02,grow=[.45,1.35],fade=[.06,.22,.55],spin=25,max=96,jitter=.06);d.update(k);return ly('smoke','lit',n,life,size,speed,**d)
def ring(size,life=.28,gain=2.2,**k):
    d=dict(cell=3,fade=[0,.1,.7],grow=[.15,1],gain=gain,add=1,max=24);d.update(k);return ly('bits','glow',[1,1],[life,life],[size,size],[0,0],**d)
ST=[.60,.55,.48]
# ---- what a blow meets
fx('metal',flash(.42,.07,8),halo(.55,.1,1.1,color=[1,.72,.4],tinted=0),sparks([10,16],[2.2,6.5],along=1.4,color=[1,.62,.22],tinted=0),sparks([4,7],[.6,2.4],[.4,.9],[.010,.018],color=[1,.42,.1],tinted=0,gravity=1.6),dust([1,1],[.16,.24],[.3,.5],[.1,.3],color=[.45,.43,.42],tinted=0,fade=[.05,.2,.25]))
fx('parry',flash(.95,.10,11),halo(1.3,.14,1.4,color=[1,.8,.5],tinted=0),ring(1.1,.2,2.4,color=[1,.82,.55],tinted=0),sparks([30,42],[2.6,8.5],[.25,.7],[.012,.028],9,color=[1,.66,.26],tinted=0,along=.6,lift=.6),sparks([10,16],[.5,2.5],[.6,1.2],[.010,.018],8,color=[1,.4,.1],tinted=0,gravity=1.7,lift=1))
fx('stone',flash(.26,.06,4,color=[1,.86,.66],tinted=0),dust([3,4],[.40,.70],[.6,1.2],[.5,1.3],along=.8,fade=[.05,.25,.7]),ly('bits','lit',[9,14],[.5,1.0],[.035,.095],[1.2,3.8],cell=4,cells=4,gravity=1.5,drag=.4,along=1.2,lift=1,spin=540,fade=[0,.8,1],max=160),sparks([4,7],[1.5,4.2],[.12,.28],[.008,.015],6,color=[1,.75,.45],tinted=0,along=1.2))
fx('dust',dust([3,4],[.36,.62],[.7,1.4],[.35,1.0],along=.6,jitter=.10),ly('bits','lit',[4,7],[.4,.8],[.018,.045],[.8,2.2],cell=4,cells=4,gravity=1.5,along=.8,lift=.8,spin=500,fade=[0,.8,1],max=160))
fx('wood',dust([1,2],[.22,.36],[.4,.7],color=[.62,.50,.36],tinted=0,along=.5),ly('bits','lit',[7,11],[.5,1.0],[.05,.13],[1.2,3.6],cell=8,cells=2,gravity=1.35,drag=.5,along=1.1,lift=.8,spin=620,color=[.80,.56,.33],tinted=0,fade=[0,.8,1],max=128))
fx('flesh',ly('bits','wet',[13,19],[.35,.75],[.045,.12],[1.0,3.8],cell=12,cells=2,gravity=1.7,drag=.5,along=1.3,lift=.7,stretch=.034,color=[.66,.035,.045],tinted=0,fade=[0,.75,1],max=224),ly('smoke','wet',[2,3],[.26,.45],[.30,.52],[.4,1.1],drag=3,along=.9,grow=[.4,1.3],fade=[.03,.18,.8],color=[.56,.03,.04],tinted=0,spin=40,max=48),flash(.30,.06,3.5,color=[1,.72,.5],tinted=0))
fx('gore',ly('bits','wet',[20,30],[.4,1.0],[.05,.14],[1.3,4.8],cell=12,cells=2,gravity=1.7,drag=.4,along=1.2,lift=1,stretch=.034,color=[.62,.03,.04],tinted=0,fade=[0,.75,1],max=224),ly('smoke','wet',[3,4],[.32,.65],[.42,.75],[.5,1.4],drag=3,along=.9,grow=[.4,1.4],fade=[.03,.18,.8],color=[.50,.025,.035],tinted=0,spin=40,max=48))
fx('bone',ly('bits','lit',[6,10],[.5,1.0],[.03,.085],[1.0,3.2],cell=8,cells=2,gravity=1.5,along=1.1,lift=.8,spin=560,color=[.88,.82,.68],tinted=0,fade=[0,.8,1],max=128),dust([2,3],[.22,.38],[.4,.8],color=[.72,.68,.58],tinted=0,along=.6),halo(.30,.07,.9,color=[1,.85,.6],tinted=0))
fx('crystal',flash(.36,.08,6),ly('bits','ice',[7,12],[.5,1.0],[.04,.11],[1.2,3.8],cell=10,cells=2,gravity=1.4,along=1,lift=.8,spin=480,fade=[0,.8,1],gain=1.8,max=160),sparks([5,9],[1,3],[.3,.7],[.008,.018],5,gravity=.6))
fx('kill',flash(.8,.12,7,color=[1,.86,.55],tinted=0),sparks([12,18],[1.0,3.6],[.5,1.1],[.012,.024],7,color=[1,.70,.30],tinted=0,gravity=.25,lift=.8,drag=1.8,wander=.8))
fx('glint',flash(.34,.22,4),ly('bits','glow',[3,5],[.5,1.1],[.02,.05],[.1,.5],cell=15,gravity=-.05,drag=1,fade=[.15,.5,1],gain=4,add=1,wander=.3,max=96))
fx('flash',flash(.46,.10,6),sparks([4,7],[.8,2.4],[.15,.35],[.010,.018],5,gravity=.5))
fx('hot',halo(.4,.10,1.1),sparks([8,13],[1.0,3.8],[.3,.8],[.012,.026],7,along=1,lift=.6,wander=.5),dust([1,1],[.20,.34],[.4,.7],[.1,.4],color=[.30,.28,.27],tinted=0,fade=[.1,.2,.3]))
fx('mote',halo(.38,.14,.9),ly('bits','glow',[6,10],[.45,1.1],[.025,.06],[.4,1.6],cell=15,gravity=-.06,drag=1.8,along=.8,lift=.3,fade=[.08,.45,1],gain=3.6,add=1,wander=.9,max=192),sparks([3,6],[1,3],[.15,.35],[.008,.016],5,gravity=.1,along=.8))
# ---- bodies and ground
fx('step',dust([1,2],[.16,.30],[.45,.85],[.10,.35],fade=[.08,.2,.30],lift=.15,jitter=.05))
fx('land',dust([7,9],[.35,.60],[.7,1.3],[1.2,2.0],spread=90,lift=.10,drag=3.4,fade=[.05,.2,.5],jitter=.12),ly('bits','lit',[4,7],[.35,.7],[.015,.035],[.8,2],cell=4,cells=4,gravity=1.5,lift=1.1,spin=500,fade=[0,.8,1],max=160))
fx('fall',dust([8,11],[.55,.95],[1.0,2.0],[.8,1.7],spread=90,lift=.18,drag=2.6,fade=[.06,.22,.48],jitter=.35))
fx('slam',dust([14,18],[.9,1.6],[1.0,2.1],[2.2,4.2],spread=90,lift=.34,drag=2.8,fade=[.04,.25,.75],jitter=.3),dust([4,5],[.8,1.3],[1.0,1.8],[.3,.8],lift=1.0,fade=[.05,.2,.55],jitter=.25),ly('bits','lit',[14,20],[.6,1.3],[.04,.13],[2,5.5],cell=4,cells=4,gravity=1.5,lift=2.4,spin=460,fade=[0,.85,1],max=160))
# ---- schools
fx('burst_fire',flash(1.0,.06,5,color=[1,.75,.4],tinted=0),halo(1.9,.22,1.5),ly('blast','fire',[4,5],[.6,.95],[1.35,1.9],[.15,.55],drag=2,lift=.35,grow=[.55,1.2],fade=[0,.42,1],gain=2.0,spin=20,jitter=.26,max=48),ly('flame','fire',[5,7],[.25,.5],[.5,.9],[.6,1.5],drag=2,lift=.8,grow=[1,.5],fade=[.05,.4,.9],gain=3.4,add=.8,jitter=.35,max=64),sparks([18,26],[1.6,5.2],[.5,1.4],[.012,.03],8,gravity=.35,lift=1,wander=1.2,drag=1.4),dust([3,4],[.8,1.2],[1.2,2.2],[.2,.6],color=[.13,.12,.12],tinted=0,lift=.7,delay=.12,fade=[.15,.3,.55],jitter=.2))
fx('burst_frost',flash(.9,.09,6),halo(1.6,.2,1.0),ly('bits','ice',[14,20],[.5,1.1],[.09,.24],[1.4,4.4],cell=10,cells=2,gravity=1.2,drag=.8,lift=1,spin=420,fade=[0,.8,1],gain=1.7,max=160),ly('smoke','aura',[5,7],[.9,1.8],[.8,1.4],[.5,1.4],drag=2.6,lift=.1,gravity=.01,grow=[.45,1.35],fade=[.06,.3,.42],gain=.75,add=.25,spin=25,jitter=.25,max=96),ly('bits','glow',[10,16],[.7,1.7],[.012,.028],[.4,1.8],cell=2,gravity=.10,drag=1.6,fade=[.1,.5,1],gain=5,add=1,wander=.6,max=192))
fx('burst_storm',flash(1.2,.07,11),halo(2.0,.12,1.7),sparks([20,30],[3,9],[.10,.30],[.012,.024],10,gravity=.4,drag=2.2),sparks([8,12],[.6,2.2],[.4,.9],[.010,.018],8,gravity=1.2),dust([2,3],[.5,.8],[.6,1.1],[.2,.6],color=[.40,.42,.48],tinted=0,fade=[.1,.2,.3]))
fx('burst_arcane',flash(.8,.09,7),halo(1.5,.2,1.2),ring(1.7,.3,2.2),ly('bits','glow',[14,20],[.5,1.3],[.03,.075],[.8,3.0],cell=15,gravity=-.05,drag=2.2,fade=[.02,.4,1],gain=4.2,add=1,wander=1.4,max=192),ly('blast','aura',[2,2],[.35,.55],[.8,1.15],[0,.2],grow=[.6,1.2],fade=[0,.5,.55],gain=2.2,add=.9,max=32))
fx('burst_holy',flash(1.5,.18,6),halo(1.9,.32,1.1),ly('bits','glow',[14,20],[.9,2.0],[.025,.06],[.3,1.3],cell=15,gravity=-.10,drag=1.6,lift=.6,fade=[.1,.5,1],gain=3.8,add=1,wander=.5,jitter=.35,max=192),ly('bits','glow',[5,8],[.4,.8],[.12,.24],[.2,.7],cell=2,gravity=-.05,fade=[.2,.4,1],gain=3.4,add=1,jitter=.5,max=64))
fx('burst_death',halo(1.5,.25,.9),ly('smoke','aura',[5,7],[.7,1.4],[.6,1.05],[.3,1.0],drag=2,lift=.5,grow=[.5,1.3],fade=[.08,.3,.55],gain=1.1,add=.5,spin=50,jitter=.2,max=64),ly('bits','glow',[10,15],[.7,1.6],[.025,.055],[.4,1.6],cell=15,gravity=-.12,drag=1.6,fade=[.05,.4,1],gain=3.2,add=1,wander=1.6,max=192))
fx('burst_grave',flash(.7,.10,5),halo(1.6,.25,1.0),ring(1.9,.32,1.9),ly('bits','lit',[10,14],[.7,1.4],[.04,.11],[.8,2.4],cell=4,cells=4,gravity=-.12,drag=1.4,lift=.5,spin=260,color=[.42,.38,.46],tinted=0,fade=[.02,.7,1],max=160),ly('smoke','aura',[3,5],[.6,1.1],[.7,1.1],[.2,.8],drag=2,grow=[1.3,.5],fade=[.1,.4,.6],gain=.8,add=.35,spin=140,max=64))
fx('burst_shadow',ly('smoke','lit',[8,11],[.8,1.7],[.7,1.3],[.6,1.8],drag=2.4,lift=.25,grow=[.4,1.4],fade=[.05,.3,.8],color=[.09,.08,.11],tinted=0,spin=45,jitter=.25,max=96),ly('bits','glow',[5,8],[.5,1.1],[.02,.045],[.4,1.4],cell=15,drag=1.8,fade=[.05,.4,.8],gain=2,add=1,wander=1,max=192))
fx('burst_force',flash(.6,.08,5),ring(1.5,.24,1.6),sparks([9,14],[1.4,4.4],[.18,.45],[.010,.022],6,gravity=.6),dust([3,4],[.4,.7],[.5,1.0],[.5,1.3],color=[.56,.52,.47],tinted=0,fade=[.05,.2,.36]))
fx('burst_royal',flash(1.1,.12,7),halo(1.9,.26,1.3),ring(1.9,.34,2.2),ly('flame','fire',[5,7],[.35,.7],[.5,.95],[.4,1.2],drag=2,lift=.7,grow=[1,.5],fade=[.05,.4,.85],gain=3.2,add=.85,jitter=.35,max=64),sparks([14,20],[1.4,4.4],[.5,1.3],[.012,.026],8,gravity=.1,wander=1.2,lift=.6,drag=1.4))
fx('spike',ly('bits','ice',[1,1],[.75,1.25],[.75,1.25],[0,0],cell=10,cells=2,stand=20.,grow=[.25,1.],fade=[.03,.72,.95],gain=1.5,max=96),ly('smoke','aura',[0,1],[.6,1.1],[.4,.7],[.1,.4],drag=2,grow=[.5,1.3],fade=[.1,.3,.35],gain=.7,add=.25,max=96))
# what trails behind a thing in flight (once every so many centimetres), and what a hand gathers
fx('tail_fire',ly('flame','fire',[1,1],[.22,.42],[.30,.50],[.1,.5],lift=.35,grow=[1,.35],fade=[0,.3,.9],gain=3.4,add=.85,jitter=.07,max=160),sparks([1,2],[.3,1.4],[.4,1.0],[.010,.022],7,gravity=.5,wander=.9),dust([1,1],[.22,.36],[.5,1.0],[.05,.2],color=[.12,.11,.11],tinted=0,fade=[.2,.35,.35],jitter=.05))
fx('tail_frost',dust([1,1],[.20,.34],[.4,.9],[.05,.2],color=[.75,.9,1],tinted=0,lift=-.1,fade=[.1,.25,.30]),ly('bits','ice',[0,1],[.3,.6],[.03,.07],[.2,.8],cell=10,cells=2,gravity=1,spin=400,fade=[0,.7,1],gain=1.8,max=96),ly('bits','glow',[1,2],[.4,.9],[.010,.022],[.1,.5],cell=2,gravity=.15,fade=[.05,.4,1],gain=5,add=1,jitter=.08,max=192))
fx('tail_magic',ly('bits','glow',[1,3],[.3,.8],[.018,.05],[.1,.7],cell=15,drag=1.5,fade=[0,.35,1],gain=3.8,add=1,wander=1.2,jitter=.06,max=256))
fx('gather',ly('bits','glow',[2,3],[.22,.36],[.012,.03],[-1.4,-.8],cell=15,fade=[.3,.8,1],gain=4.2,add=1,jitter=.34,max=128))
# standing ground, a few a second
fx('zone_fire',ly('flame','fire',[1,2],[.45,.85],[.55,1.05],[.05,.2],lift=.35,grow=[.9,.6],fade=[.15,.5,.9],gain=3.2,add=.8,max=160),sparks([0,1],[.2,.8],[.8,1.7],[.010,.02],7,gravity=-.10,lift=.9,wander=1.2))
fx('zone_frost',dust([1,1],[.8,1.4],[1.2,2.2],[.1,.4],color=[.78,.9,1],tinted=0,lift=.05,fade=[.2,.4,.24]),ly('bits','glow',[2,4],[.8,1.6],[.012,.03],[.8,2.2],cell=2,gravity=.3,lift=1.4,fade=[.1,.5,1],gain=4,add=1,wander=1.8,max=256))
fx('zone_storm',sparks([2,4],[1,4],[.08,.22],[.010,.018],9,gravity=.2,lift=1.2),halo(.5,.07,.9))
fx('zone_holy',ly('bits','glow',[2,3],[1.2,2.4],[.025,.06],[.02,.15],cell=15,gravity=-.04,lift=.45,fade=[.2,.6,1],gain=3.4,add=1,wander=.3,max=256))
fx('zone_magic',ly('bits','glow',[1,3],[.7,1.5],[.018,.05],[.1,.5],cell=15,gravity=-.06,lift=.4,fade=[.15,.5,1],gain=3.6,add=1,wander=.9,max=256))
fx('zone_grave',ly('bits','lit',[1,2],[.8,1.6],[.03,.08],[.1,.4],cell=4,cells=4,gravity=-.14,spin=220,color=[.42,.38,.46],tinted=0,fade=[.1,.7,1],max=160),ly('bits','glow',[1,2],[.5,1.0],[.02,.045],[.1,.4],cell=15,fade=[.1,.4,1],gain=3,add=1,wander=1,max=256))
fx('zone_shadow',ly('smoke','lit',[1,2],[1.6,2.8],[1.3,2.2],[.1,.3],lift=.12,grow=[.6,1.25],fade=[.2,.6,.9],color=[.17,.16,.20],tinted=0,spin=22,max=140))
# ---- fire that stands
fx('ember',sparks([1,1],[.05,.3],[1.0,2.2],[.010,.020],7,gravity=-.12,lift=.7,wander=1.1,stretch=.02,drag=.4,fade=[.02,.6,1]))
fx('plume',dust([1,1],[.55,.85],[2.2,3.6],[.02,.12],color=[.16,.15,.15],tinted=0,lift=.75,gravity=-.03,drag=.35,grow=[.5,2.0],fade=[.22,.4,.26],spin=16,jitter=.05,max=64))
# ---- creatures (FxBeast.cs): what comes off a body, and how each one ends
GOO=dict(cell=12,cells=2,gravity=1.5,drag=.6,stretch=.034,fade=[0,.75,1],max=224)
fx('ichor',ly('bits','wet',[14,20],[.45,.95],[.045,.13],[.9,3.4],along=1.2,lift=.8,**GOO),ly('smoke','wet',[2,3],[.35,.6],[.30,.55],[.3,.9],drag=3,along=.8,grow=[.4,1.35],fade=[.03,.2,.65],spin=40,max=48),flash(.26,.06,2.5))
fx('chitin',ly('bits','lit',[7,11],[.5,1.0],[.04,.10],[1.1,3.4],cell=4,cells=4,gravity=1.5,along=1.1,lift=.8,spin=560,color=[.42,.34,.30],tinted=0,fade=[0,.8,1],max=128),ly('bits','wet',[8,12],[.4,.8],[.04,.10],[.9,3.0],along=1.2,lift=.6,**GOO),flash(.28,.06,3.5,color=[1,.86,.6],tinted=0))
fx('shatter',flash(.9,.12,7),ring(1.2,.26,1.8),sparks([12,18],[1.4,4.6],[.25,.6],[.010,.022],8,gravity=.7,lift=.6),dust([2,3],[.4,.7],[.4,.8],color=[.62,.57,.50],tinted=0,fade=[.05,.2,.4]))
fx('glare',flash(.42,.20,6),halo(.34,.26,1.2))
fx('breath',ly('smoke','lit',[1,2],[.7,1.25],[.30,.52],[.05,.18],drag=2.4,along=5.,lift=.14,grow=[.3,1.5],fade=[.10,.3,.34],spin=30,jitter=.02,max=96))
fx('drip',ly('bits','wet',[1,1],[.5,.9],[.022,.040],[0,.06],cell=12,cells=2,gravity=.95,stretch=.05,fade=[0,.9,1],max=96))
fx('venom',ly('bits','glow',[1,1],[.6,1.0],[.030,.052],[0,.08],cell=0,gravity=.85,stretch=.05,fade=[0,.85,1],gain=2.6,add=.5,max=96),ly('smoke','aura',[0,1],[.5,.9],[.14,.24],[0,.06],lift=.05,grow=[.5,1.5],fade=[.1,.35,.22],gain=.8,add=.5,max=48))
fx('spit',ly('bits','wet',[6,10],[.3,.6],[.018,.045],[.5,1.8],along=1.6,lift=.3,**GOO),ly('smoke','lit',[1,1],[.3,.5],[.2,.34],[.1,.3],along=2.,drag=3,grow=[.4,1.4],fade=[.05,.2,.22],color=[.8,.8,.8],tinted=0,max=48))
fx('soul',ly('bits','glow',[1,2],[.9,1.8],[.030,.065],[.04,.25],cell=15,gravity=-.05,lift=.35,fade=[.12,.45,1],gain=3.4,add=1,wander=.8,jitter=.08,max=256),ly('smoke','aura',[0,1],[.8,1.5],[.28,.55],[.02,.12],lift=.45,grow=[.5,1.3],fade=[.18,.4,.34],gain=.9,add=.7,spin=40,jitter=.05,max=96))
fx('chill',ly('smoke','lit',[1,1],[1.1,1.9],[.55,.95],[.05,.22],lift=.02,drag=1,grow=[.6,1.4],fade=[.2,.45,.30],spin=16,max=96))
fx('rage',ly('flame','fire',[1,1],[.35,.65],[.34,.62],[.02,.12],lift=.7,grow=[1,.45],fade=[.08,.35,.8],gain=2.6,add=.85,max=96),sparks([1,2],[.1,.7],[.6,1.4],[.018,.036],9,gravity=-.08,lift=.8,wander=1))
fx('shard',ly('bits','ice',[1,1],[.5,1.0],[.025,.06],[.1,.5],cell=10,cells=2,gravity=.7,spin=300,fade=[0,.7,1],gain=2,max=96),ly('bits','glow',[0,1],[.25,.5],[.06,.13],[0,.05],cell=2,fade=[.3,.5,1],gain=4,add=1,jitter=.12,max=64))
fx('gust',dust([2,3],[.30,.50],[.4,.7],[.5,1.0],spread=90,lift=-.5,drag=2.4,fade=[.08,.25,.26],jitter=.12))
fx('crumb',ly('bits','lit',[1,3],[.4,.8],[.018,.05],[.1,.6],cell=4,cells=4,gravity=1.3,spin=400,fade=[0,.85,1],max=160))
fx('scrape',sparks([3,6],[.8,2.8],[.10,.26],[.008,.014],7,gravity=1.2,along=.8,lift=.5))
fx('steam',ly('smoke','lit',[7,10],[.8,1.6],[.55,1.0],[.4,1.2],drag=2.2,along=1.8,lift=1.1,grow=[.35,1.6],fade=[.05,.25,.55],spin=35,jitter=.1,max=96))
fx('crumble',ly('bits','lit',[18,26],[.8,1.5],[.10,.26],[.5,2.4],cell=8,cells=2,gravity=1.35,lift=1.1,spin=480,fade=[0,.85,1],jitter=.35,max=160),ly('bits','lit',[8,12],[.7,1.3],[.05,.12],[.4,2.0],cell=4,cells=4,gravity=1.35,lift=1,spin=480,fade=[0,.85,1],jitter=.35,max=160),dust([4,6],[.5,.9],[.8,1.5],[.3,.9],color=[.70,.66,.58],tinted=0,jitter=.3,fade=[.06,.25,.5]))
fx('eruption',ly('bits','lit',[22,32],[.8,1.5],[.04,.15],[1.2,3.6],cell=4,cells=4,gravity=1.5,lift=4.6,spin=460,fade=[0,.85,1],jitter=.35,max=192),dust([9,12],[.8,1.4],[1.0,2.0],[.5,1.7],lift=1.9,drag=2.2,jitter=.3,fade=[.04,.25,.75]),dust([7,9],[.7,1.2],[1.0,1.9],[1.6,3.0],spread=90,lift=.2,drag=2.8,fade=[.04,.2,.55],jitter=.2))
# ---- air
fx('air_mote',ly('bits','lit',[1,1],[5,9],[.012,.028],[.01,.05],cell=0,fade=[.25,.7,.85],wander=.12,max=220))
fx('air_ash',ly('bits','lit',[1,1],[4,8],[.022,.05],[.05,.2],cell=14,gravity=.012,spin=70,color=[.35,.33,.32],tinted=0,fade=[.15,.8,.9],wander=.35,max=160))
fx('air_ember',sparks([1,1],[.05,.3],[3,6],[.020,.040],12,gravity=-.02,lift=.25,wander=.7,stretch=.015,drag=.2,fade=[.1,.7,1],max=120))
fx('air_firefly',ly('bits','glow',[1,1],[3,6],[.03,.055],[.05,.25],cell=15,fade=[.35,.55,1],gain=4,add=1,wander=.55,max=48))
fx('air_snow',ly('bits','glow',[1,1],[4,7],[.018,.036],[.03,.12],cell=15,gravity=.010,fade=[.2,.7,1],gain=1.8,add=1,wander=.3,max=160))
fx('air_mist',dust([1,1],[2.6,4.2],[7,11],[.04,.14],lift=.02,gravity=0,drag=0,grow=[.8,1.3],fade=[.35,.6,.075],spin=5,jitter=.2,max=40))
# The sixty-six above, by what they belong to; the rest are in areas.py.
WHERE=dict(Magic='burst_ tail_ zone_ spike gather mote',Weapon='metal parry stone dust wood flesh gore bone crystal kill glint flash hot ichor chitin',Enemy='shatter glare breath drip venom spit soul chill rage shard gust crumb scrape steam crumble eruption',Character='step land fall slam',Dungeon='ember plume',Ambience='air_')
AT=dict(Magic='chest',Weapon='foe',Enemy='body',Character='ground',Dungeon='air',Ambience='air')
for x in L:
    x['area']=next(a for a,w in WHERE.items() if any(x['name']==k or k[-1]=='_' and x['name'].startswith(k) for k in w.split()));x.update(at=AT[x['area']] if not x['name'].startswith('zone_') and x['name'] not in('slam','spike','eruption','crumble') else 'ground',tint=[1,1,1])
TINTS=dict(fire=(1,.45,.15),frost=(.6,.9,1),storm=(.7,.85,1),arcane=(.55,.6,1),holy=(1,.93,.6),death=(.45,.95,.7),grave=(.55,.35,.9),shadow=(.55,.5,.62),force=(1,.72,.3),royal=(.4,.75,1),magic=(.55,.6,1),ember=(1,.45,.15),ichor=(.45,.8,.2),venom=(.52,.95,.16),soul=(.36,1,.62),rage=(1,.26,.07),crystal=(.5,1,.92),shard=(.5,1,.92),glare=(1,.4,.1),dust=(.6,.56,.5),stone=(.6,.56,.5),step=(.6,.56,.5),land=(.6,.56,.5),slam=(.6,.56,.5),fall=(.6,.56,.5),gust=(.6,.56,.5),crumb=(.46,.38,.3),eruption=(.5,.42,.34),crumble=(.88,.82,.68),spike=(.6,.9,1),gather=(.55,.6,1),mote=(.55,.6,1),firefly=(.75,1,.32),snow=(.4,.85,1),mist=(.65,.75,1),hot=(1,.5,.15),drip=(.75,.78,.76),spit=(.6,.1,.1),chill=(.66,.64,.86),shatter=(1,.72,.3),glint=(1,.85,.5),kill=(1,.8,.4))
for x in L: x['tint']=list(TINTS.get(x['name'],TINTS.get(x['name'].split('_')[-1],(1,1,1))))
sys.dont_write_bytecode=True;import areas   # adds the rest to L
names=[x['name'] for x in L];assert len(set(names))==len(names),[n for n in names if names.count(n)>1]
# Numbers that belong to a particle system are brought to the nearest of a few, so that layers of different effects can share one
# (Fx.Key): nobody can tell a gain of 2.2 from 2.4, and it is the difference between five hundred systems and two hundred.
STEPS=dict(gain=[.7,1,1.6,2.4,3.2,5,7.5,10],gravity=[-.18,-.1,-.05,-.01,0,.02,.05,.4,.9,1.2,1.5],drag=[0,.5,1.6,2.4,3.2],spin=[0,25,60,120,240,480],wander=[0,.4,.9,1.6],stretch=[0,.034,.07],add=[0,.5,.9,1])
near=lambda v,st:min(st,key=lambda q:abs(q-abs(v)))*(-1 if v<0 and min(st)>=0 else 1)
for x in L[66:]:
    for l in x['layers']:
        for k,st in STEPS.items(): l[k]=near(l[k],st) if min(st)>=0 else min(st,key=lambda q:abs(q-l[k]))
        l['spin']=abs(l['spin'])
        big=max(l['grow']);l['size']=[round(v*big,4) for v in l['size']];l['grow']=[near(v/big,[.1,.35,.6,.8,1]) for v in l['grow']]
        l['fade']=[near(l['fade'][0],[0,.05,.12,.3]),near(l['fade'][1],[.25,.5,.65,.8]),l['fade'][2]]
KEY='sheet look cell cells flat gain add gravity drag stretch spin wander grow fade'.split()
systems={tuple(map(str,[l[k] for k in KEY[:-1]]+[l['fade'][:2]]))+(l['stand']>0,) for x in L for l in x['layers']}
s=json.dumps(dict(effects=L),separators=(',',':')).replace('{"name"','\n{"name"').replace('{"sheet"','\n  {"sheet"')
open(BOOK,'w',newline='\n').write(s+'\n')
from collections import Counter
print(len(L),'effects',sum(len(x['layers']) for x in L),'layers',len(systems),'particle systems at most',dict(Counter(x['area'] for x in L)))
# The list of them all, for people.
rows=['# The effects, by area','','Made by `recipes.py`; do not edit. "Place" is where on a body or in a room it belongs; "a second" is for those that last.','']
for a in('Ambience','Dungeon','Character','Enemy','Weapon','Magic'):
    some=sorted((x for x in L if x['area']==a),key=lambda x:x['name']);rows+=[f'## {a} ({len(some)})','','| Name | Place | A second | Places |','|---|---|---|---|']+[f"| `{x['name']}` | {x['at']} | {x.get('rate') or ''} | {(x.get('places') or '').replace(',',', ')}{' ('+x['when']+')' if x.get('when') else ''} |" for x in some]+['']
open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'EFFECTS.md'),'w',newline='\n').write('\n'.join(rows))
