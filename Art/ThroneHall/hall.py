# The throne hall of Kista, piece by piece. make() returns the pieces that were asked for; PLACES says where each one stands:
# name, foot, turn about the upright, mirrored in x.
import importlib,math
MODULES=dict(Floor='floor',Pier='piers',PierEnd='piers',Arcade='bays',Vault='bays',Rib='bays',Aisle='bays',Wall='bays',North='ends',South='ends',Doorway='ends',AisleEnd='ends',Dais='dais',Throne='throne',Brazier='brazier',Leaf='door',Ward='statues',Judge='statues',Broken='statues',Banner='dressing',BannerTorn='dressing',Chandelier='dressing',Rubble='dressing',RubbleSmall='dressing')
BAYS=[k*10+5 for k in range(-3,3)];PI=math.pi
PLACES=[('Floor',(0,0,0),0,False)]+[('Pier',(s*13,k*10,0),(k%4)*PI/2,False) for s in(-1,1) for k in range(-2,3)]+[('PierEnd',(s*13,e*30,0),0 if e<0 else PI,False) for s in(-1,1) for e in(-1,1)]
PLACES+=[(n,(0,b,0),0,s<0) for n in('Arcade','Wall') for b in BAYS for s in(-1,1)]+[('Vault',(0,b,0),0,False) for b in BAYS]+[('Rib',(0,k*10,0),0,False) for k in range(-3,4)]
PLACES+=[('Aisle',(s*16.6,b,0),0,False) for b in BAYS for s in(-1,1)]+[('North',(0,0,0),0,False),('South',(0,0,0),0,False),('Doorway',(0,0,0),0,False),('AisleEnd',(0,0,0),0,False),('AisleEnd',(0,0,0),0,True),('AisleEnd',(0,0,0),PI,False),('AisleEnd',(0,0,0),PI,True)]
PLACES+=[('Dais',(0,0,0),0,False),('Throne',(0,23.93,2),0,False)]
FIRES=[(3.6,-28.32,0)]+[(10,k*10,0) for k in range(-2,3)]+[(4.25,24,2)]
PLACES+=[('Brazier',(s*x,y,z),0,False) for x,y,z in FIRES for s in(-1,1)]+[('Leaf',(2,-29.42,0),0,False),('Leaf',(-2,-29.42,0),0,True)]
# Twelve kings in the niches, two by the throne. One is broken; what fell from him lies at his feet.
KINGS=dict(zip([(s,b) for b in BAYS for s in(-1,1)],['Ward','Judge','Judge','Ward','Broken','Ward','Ward','Judge','Judge','Broken','Ward','Ward']))
PLACES+=[(n,(s*19.86,b,0),-s*PI/2,False) for (s,b),n in KINGS.items()]+[('Judge',(s*7.3,28.35,2),0,s<0) for s in(-1,1)]
PLACES+=[('BannerTorn' if (s,k) in((-1,0),(1,-2),(1,2)) else 'Banner',(s*11.30,k*10,8.55),-s*PI/2,s<0) for s in(-1,1) for k in range(-2,3)]
PLACES+=[('Chandelier',(0,b,14.6),b*.7,False) for b in(-15,-5,5,15)]
HEAPS=[('Rubble',(-18.75,-3.1,0),PI/2),('Rubble',(18.75,13.3,0),-PI/2),('RubbleSmall',(-18.9,7.6,0),PI/2),('RubbleSmall',(18.9,-13.2,0),-PI/2),('Rubble',(-18.6,-28.75,0),PI),('RubbleSmall',(18.7,-28.9,0),PI),('Rubble',(18.4,28.8,0),0),('RubbleSmall',(-15.4,28.9,0),0),('RubbleSmall',(14.95,-6.6,0),PI/2),('RubbleSmall',(-15.0,16.2,0),-PI/2)]
PLACES+=[(n,p,t,False) for n,p,t in HEAPS]
def make(names=None):
    out={}
    for n,m in MODULES.items():
        if names and n not in names:continue
        try:k=importlib.import_module(m)
        except ModuleNotFoundError as e:
            if e.name!=m:raise
            continue
        y=(getattr(k,'make_'+n.lower(),None) or k.make)();y.name=n;out[n]=y
    return out
