"""Hair under a hat, and beards inside a hood: the same pieces, pressed down and cut where the headwear covers them."""
from wear_heads import *
def off(v):
    """How far points stand off the skin of the head, and the way out."""
    d=unit((v-C)/R);s=C+R*unit((v-C)/R)*1.;k=np.linalg.norm((v-C)/R,axis=1);n=out(v);return (k-1)*((R*d)*n).sum(1),n,d
def show(kind,v):
    """Above 0 where the hair still shows under that kind of headwear."""
    if kind=='Brim':return (3.350+math.tan(math.radians(6))*v[:,1])-v[:,2]
    if kind=='Kettle':r=np.hypot(v[:,0],v[:,1]+.033);return 3.085-.055*ease((r-.56)/.10)-v[:,2]
    if kind=='Band':d=unit((v-C)/R);a=np.degrees(np.arctan2(d[:,0],-d[:,1]));return np.array([bandana_line(x) for x in a])+.030-d[:,2]
    if kind=='Hood':return -opening(v,-.004)
    if kind=='Front':return .06-v[:,1]
def press(kind,v):
    """The band holds the hair down where it crosses it."""
    if kind!='Band':return v
    h,n,d=off(v);s=show(kind,v)-.030;top=.034+.80*np.maximum(0,s-.02);near=(v[:,2]>2.45);k=np.where(near,np.maximum(0,h-top),0);return v-n*k[:,None]
def under(parts,kind):
    out_=[]
    for p in parts:
        h,_,_=off(p['v']);k=show(kind,p['v'])
        if len(parts)>1 and len(p['v'])<400 and k[h.argmin()]<=0:continue      # a lock, curl or spike that grows from under the hat goes with it
        p=dict(p,v=press(kind,p['v']));k=show(kind,p['v'])
        if k.max()<=.004:continue
        if k.min()>=0:out_.append(p);continue
        q=T.trimmed(p,k)
        if len(q['f']):q['smooth']=p.get('smooth',60);out_.append(q)
    return out_
SUIT=dict(Hat_Pointed='Brim',Hat_Wide='Brim',Hat_Bandana='Band',Helm_Kettle='Kettle')
