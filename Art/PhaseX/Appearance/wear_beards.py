from wear_hair import *
def jaw(top,low,h,a0=96,n=49,rows=9,strand=None,deep=.014,drop=None,jag=0.,m='Hair',thick=.05,push=0.):
    """A beard: from ear to ear, between the lines top(a) and low(a) (heights of the unit vector), h off the skin; drop(a) lets it hang."""
    A=np.linspace(-a0,a0,n);P=[]
    s=lambda a:tooth((a+a0)/(2*a0)*strand) if strand else 1.
    for j in range(rows):
        t=j/(rows-1);row=[]
        for a in A:
            z0,z1=top(a),low(a)-jag*s(a);q=head(D(a,mixed(z0,z1,t)),(h(a,t) if callable(h) else h)-deep*(1-s(a))*ease(t*2.5))
            if drop:k=drop(a)*ease((t-.35)/.65);q=q+np.array([-q[0]*.30*k,-push*k,-k-jag*s(a)*2.*ease((t-.6)/.4)])
            row.append(q)
        P.append(row)
    v,f=grid(np.array(P));p=part(v,T.facing(v,f,C),m,'Head');p=solid(p,thick,bevel=.45);p['smooth']=60;return p
# the top of a beard: under the cheeks, up to the hair in front of the ears; a dip in the middle
cheek=lambda mid=-.56,side=-.505,ear=.0:(lambda a:mixed(mixed(mid,side,ease(abs(a)/30)),ear,ease((abs(a)-60)/28)))
taper=lambda h,lo=.012:(lambda a,t:mixed(h,lo,ease((abs(a)-56)/36)))
def full():
    return [jaw(cheek(),lambda a:mixed(-.93,-.42,ease((abs(a)-62)/34)),lambda a,t:mixed(.050+.030*math.sin(math.pi*t),.016,ease((abs(a)-56)/36)),strand=15,deep=.016,drop=lambda a:.18*bump(a,0,34),jag=.035,push=.46)]+tash(.9)
def short():
    return [jaw(cheek(-.58,-.52,-.02),lambda a:mixed(-.90,-.46,ease((abs(a)-60)/34)),taper(.026,.008),strand=None,thick=.034)]
def tash(k=1.,z=-.56):
    out_=[]
    for s in (1,-1):
        P=[head(D(s*0,z),.048),head(D(s*10,z-.012),.066),head(D(s*24,z-.055),.066),head(D(s*36,z-.075),.060)];e=P[-1]+np.array([s*.055*k,-.004,-.012]);out_.append(fall(P+[e],.098*k,.062,11,tip=.08,root=.62,peak=.42))
    return out_
def moustache():
    p=[]
    for s in (1,-1):
        P=[head(D(s*0,-.545),.046),head(D(s*10,-.56),.066),head(D(s*26,-.61),.070),head(D(s*40,-.60),.070)];e=P[-1];P+=[e+np.array([s*.085,.004,.035]),e+np.array([s*.105,.004,.115])];p.append(fall(P,.118,.068,14,tip=.07,root=.6,peak=.38))
    return p
def goatee():
    chin=jaw(lambda a:-.70+.08*ease(abs(a)/22),lambda a:-.93,lambda a,t:.050-.026*ease(abs(a)/24),a0=25,n=17,rows=7,strand=5,deep=.012,drop=lambda a:.15*bump(a,0,13),jag=.03,push=.03,thick=.05);return [chin]+tash(.72,-.56)
def braided():
    p=[jaw(cheek(),lambda a:mixed(-.92,-.42,ease((abs(a)-62)/34)),lambda a,t:mixed(.048+.026*math.sin(math.pi*t),.016,ease((abs(a)-56)/36)),strand=13,deep=.016,drop=lambda a:.07*bump(abs(a),16,16),jag=.02,push=.01)]+tash(.95)
    for s in (1,-1):
        c0=np.array([s*.105,-.375,2.425]);d=unit(np.array([s*.10,-.12,-1.]));
        for k in range(4):
            w=.068-.007*k;q=c0+d*(.062*k);p.append(ball(q,w,n=10,k=6,squash=(1,.9,.72),turn=look(d)))
        e=c0+d*.235;p.append(ring(e,d,.044,.018,'Trim','Head',12));p.append(fall([e+d*.0,e+d*.05,e+d*.115],.095,.075,7,up=(0,-1,0),tip=.06,root=.6,peak=.35))
    return p
BEARDS=dict(Beard_Short=short,Beard_Full=full,Beard_Braided=braided,Beard_Goatee=goatee,Beard_Moustache=moustache)
