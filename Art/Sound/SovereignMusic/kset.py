"""The full set for the Last Sovereign of Kista: python3 kset.py s1 s2 s3 s4 s5 rise turn sw1 sw2 death"""
import king as K; from king import *
B2=[(1,69),(2,77),(1,76),(1.5,72),(.5,67),(1,74),(2,77),(1,76),(2,69),(1,70),(1.5,74),(.5,77),(1,76),(1,74),(1,72),(1,70),(2,74),(1,74),(2,73)]      # the answer to his tune: he remembers better days
BC=[(('F/A',3),),(('C/E',3),),(('Dm',3),),(('Am',3),),(('Bb',3),),(('F',3),),(('Gm',3),),(('As',1),('A',2))]
RIFF=[[(.75,38),(.75,38),(.75,41),(.75,40)],[(1,38),(1,45),(1,43)],[(.75,38),(.75,38),(.75,41),(.75,40)],[(1,38),(1,46),(1,45)]]
D=(('Dm',3),)
def s1():
    p=King('s1',18*BAR1,Q1,True); p.slow=True; ch=[D]+KC+[D]+BC
    for b in(0,15,27,42): p.add('bell',bell(50,1. if b in(0,27) else .8,R(1+b),7.),p.T(b))
    for i,c in enumerate(ch):
        b=i*3; g=(i/8 if i<9 else .55+(i-9)*.055) if i!=9 else .4; p.lute(i,c,.62+.12*g); p.tai(b,.5+.14*g,50,1.4); p.tai(b+1,.36+.2*g,60,1.); i%9>=5 and p.tai(b+2.5,.4+.1*g,64,.8); x=b
        for cc,d in c: p.note('drone',x,d,C[cc][0],.5+.12*g); x+=d
        if i>=3 and i!=9: p.hold(i,c,.34+.3*g,('hs2','alt0','alt1'),(0,0,0))
    p.tune('cel',3,KING[:10],.66,0,.1); p.tune('cel',16.5,KING[10:],.84,0,.06); p.tune('hs',16.5,KING[10:],.62,12,.1); p.tune('horn',16.5,KING[10:],.44,0,.12)
    p.tune('horn',30,B2[:9],.5,0,.06); p.tune('cel',30,B2[:9],.6,-12,.1); p.tune('cel',42,B2[9:],.82,0,.0); p.tune('hs',42,B2[9:],.62,12,-.1)
    p.note('solo',21,3,69,.5); p.note('solo',24,3,74,.55); p.note('solo',39,3,69,.45); p.note('solo',51,3,69,.5); return p
def s2():
    p=King('s2',16*BAR1,Q1,True); p.slow=True; p.low8=-1; ch=KC+BC
    for i,c in enumerate(ch):
        b=i*3; g=i/15; p.lute(i,c,.74+.1*g); v=.68+.2*g
        for o,w,f in((0,1.,50),(1,.95,54),(1.75,.5,62),(2,.6,62),(2.5,.7,58)): p.tai(b+o,w*v,f,1.2 if o<1.5 else .8)
        if i%4==3: [p.tai(b+2+j/4,.4+.12*j,72,.5) for j in range(4)]
        x=0
        for cc,d in c:
            r,tr=C[cc]; p.note('drone',b+x,d,r,.6+.1*g); 
            for j in range(int(d*2)): m=r if r>=36 else r+12; o=x+j/2; w=(1. if o in(0,1) else .66)*(.5+.28*g); [p.add('chug',c_chug(m+u,q1(w),.13,p.k()),p.T(b+o)+.003,.9 if not u else .6,.18-.03*u) for u in(0,12)]
            x+=d
        p.hold(i,c,.5+.2*g,('hs2','alt0','alt1'),(0,0,0)); p.hold(i,c,.5+.25*g)
        if i>=4: [p.note(f'mid{k}',b+o,e,C[c[-1 if o else 0][0]][1][k+1 if k else 0],.36+.26*g) for k in(0,1) for o,e in((0,.9),(1,1.9))]
        if i>=8: p.note('low',b,.9,C[c[0][0]][0],.5+.2*g); p.note('low',b+1,1.9,C[c[-1][0]][0],.55+.2*g)
    p.tune('cel',0,KING,.8,0,.1); p.tune('hs',0,KING,.7,12,.1); p.tune('tune',0,KING,.5,0,.12); p.tune('tune',24,B2,.66,0,.12); p.tune('hs',24,B2,.86,12,.06); p.tune('cel',24,B2,.86,-12,.1)
    for b in(0,12,24,36): p.add('bell',bell(50,.8,R(b),6.),p.T(b))
    p.swell(24*Q1,2.4,.6); p.boom(24*Q1,.6); p.swell(48*Q1,2.6,.7); return p
def riff(p,bar,v,hi=False,men=False):
    x=bar*3
    for d,m in RIFF[bar%4]:
        e=d*.86; p.note('low',x,e,m,v); p.note('mid0',x,e,m+12,v*.96); p.note('mid1',x,e,m+19 if m in(38,43) else m+12,v*.9); p.note('tune',x,e,m+(12 if not hi else 24),v*.96); men and [p.note(f'men{k}',x,e,m+(0,12,12)[k]+(7 if k==2 and m in(38,43) else 0),v*.9) for k in range(3)]; x+=d
def fast(name): return King(name,32*3*Q2,Q2,True)
def common(p,i,c,v,f,court=True): p.groove(i,v,f); p.drive(i,c,v); court and p.court(i,c,v)
def orgn(p,i,c,v=1.):
    e=0
    for cc,d in c: r,tr=C[cc]; [p.note('org',i*3+e,d*.99,m,v) for m in(r,r+12,*tr)]; e+=d
def s3():
    p=fast('s3')
    for i in range(32):
        s=i//4; rf=i<4 or 20<=i<24; c=D if rf else KC[i-4] if i<12 else BC[i-12] if i<20 else KC[i-24]; f=1 if i in(3,11,27) else 2 if i in(19,) else 3 if i in(23,31) else 0; v=.9 if i<20 else .95
        common(p,i,c,v,f,not rf); rf and riff(p,i,.94); 12<=i<20 and p.hold(i,c,.6); i>=24 and p.hold(i,c,.76)
    p.tune('tune',12,KING,.97); p.tune('hs',12,KING,.8,12); p.tune('hi',36,B2,.9); p.tune('tune',36,B2,.94,-12); p.tune('hs',36,B2,.85,12); p.tune('tune',72,KING,1.); p.tune('hi',72,KING,.9,12); p.tune('hs',72,KING,.85,12)
    for b in(0,4,12,20,24): p.boom(p.T(b*3),1.)
    for b in(12,24,32): p.swell(p.T(b*3),1.4,1.)
    p.scale(36,4,69); p.scale(60,8,62); p.scale(72,8,62); p.scale(96,8,50); return p
def s4():                                                   # his dead guard sing; the third part climbs into G minor
    p=fast('s4'); p.heavy=24
    for i in range(32):
        rf=i<8; p.key=5 if 16<=i<24 else 0; c=D if rf else KC[i%8] if i<16 or i>=24 else BC[i-16]; f=1 if i in(3,11,19,27) else 2 if i==7 else 3 if i in(15,23,31) else 0; v=.96 if i<16 else 1.
        common(p,i,c,v,f,not rf); rf and riff(p,i,1.,i>=4,True); not rf and p.hold(i,c,.86); i>=8 and p.hold(i,c,.6 if i<16 else .75,('alt0','alt1'),(-12,-12) if i<16 or i>=24 else (0,0)); i>=16 and orgn(p,i,c)
    p.key=0; p.tune('tune',24,KING,1.02); p.tune('hi',24,KING,.95,12); p.tune('hs',24,KING,.88,12); p.key=5; p.tune('tune',48,B2,1.02,-12); p.tune('hi',48,B2,.98,0); p.tune('hs',48,B2,.9,0); p.key=0
    p.tune('tune',72,KING,1.04); p.tune('hi',72,KING,.98,12); p.tune('top',72,KING,.85,12); p.tune('hs',72,KING,.9,12)
    for b in(0,4,8,12,16,20,24,28): p.boom(p.T(b*3),1.)
    for b in(8,16,24,32): p.swell(p.T(b*3),1.4,1.); p.scale(b*3,8,62,.95)
    p.scale(36,4,69); p.scale(60,4,67); p.scale(84,4,69); return p
def s5():                                                   # the song of Kista first, so nobody can end the fight before hearing it
    p=fast('s5'); p.heavy=8
    for i in range(32):
        c=MC[i] if i<16 else KC[i-16] if i<24 else BC[i-24]; f=1 if i in(3,11,19,27) else 2 if i in(7,23) else 3 if i in(15,31) else 0; v=1.02
        common(p,i,c,v,f); p.hold(i,c,.92); p.hold(i,c,.85,('alt0','alt1'),(-12,-12)); orgn(p,i,c)
    for k,g,u in(('tune',1.05,0),('hi',1.,12),('top',1.,12)): p.tune(k,0,MENU,g,u); p.tune(k,48,KING,g,u)
    p.tune('tune',72,B2,1.06,-12); p.tune('hi',72,B2,1.03); p.tune('top',72,B2,1.); p.tune('hs',0,[(1.5,m) for m in SWIRL],.95); p.tune('hs',48,KING,.95,12); p.tune('hs',72,B2,.98,12)
    for b in range(0,32,2): b%4==0 and p.boom(p.T(b*3),1.05); p.add('bell',bell(62 if b%4 else 50,1.,R(b),5.),p.T(b*3)) if b not in(14,30) else 0
    for b in(8,16,24,32): p.swell(p.T(b*3),1.4,1.); p.scale(b*3,8,62,1.)
    for b in(12,36,60,84): p.scale(b,4,69)
    return p
def rise_():                                                 # .12 lights, 1.3 fingers, 1.95 stands, 2.6 sword, 3.32 step, 4.09 the fight
    p=King('rise',8.09,1.); p.slow=True; p.add('bell',bell(50,.8,R(1),7.),.12); p.note('drone',.3,3.75,38,.5); p.note('cel',1.3,.65,57,.35); p.note('cel',1.95,1.35,62,.55); p.note('cel',3.32,.75,61,.72)
    for m,t in((69,1.95),(76,2.6)): p.note('hs2',t,4.05-t,m,.6)
    p.note('horn',2.6,1.45,57,.42); p.tai(1.95,.5,58,1.2); p.tai(3.32,.9,48,1.5); [p.tai(3.45+j*.08,.25+.07*j,72,.5) for j in range(8)]; p.swell(4.09,2.1,.8); [p.pl(3.32+.257*j,m,.6+.1*j,3.) for j,m in enumerate((57,61,64))]; return p
def sw(name,big):
    p=King(name,6.,1.); p.slow=not big; p.swell(1.,.98,1.5 if big else 1.); [p.tai(.5+j/8*1.,.4+.12*j,(84,72,62,54)[j],.5) for j in range(4)] if big else p.tai(.5,.45,72,.5)
    p.tai(1.,1.05 if big else .9,46,2.); p.tai(1.012,.9 if big else .6,58,1.2); p.boom(1.,1.2 if big else .6,3.6); p.add('iron',c_iron(50,1. if big else .6,4.,0),1.,1,.2)
    if big: [p.tai(1.2344*1+j*.1172,.85-.08*j,(62,72,84)[j%3],.5) for j in range(3)]
    return p
def death():                                                 # one blow; then the first line of the menu theme on the plucked string, slower and slower
    p=King('death',19.,1.); p.slow=True; p.tai(0,1.1,45,2.2); p.tai(.015,.9,57,1.4); p.boom(0,1.,4.); p.add('bell',bell(38,1.,R(3),7.),0)
    for part,m,v in(('low',38,.95),('mid0',57,.85),('mid1',62,.85),('men0',45,.8),('men1',57,.8),('men2',62,.8),('drone',38,.7)): p.note(part,0,1.5 if part!='drone' else 3.2,m,v)
    t=3.2; q=.98
    for d,m in((1.25,62),(.75,69),(.5,70),(.5,69),(1.75,65),(.5,64),(.9,62),(9,57)): p.add('lyre',pluck(m,.62 if m!=57 else .5,R(m+int(t*9)),T=24. if d>3 else 8.,pos=.2,body=Bd2),t,1,-.03); t+=d*q; q*=1.045
    return p
S1=dict(AJ['old']); S5=dict(AJ['crown'])
AJ.update(s1=S1,rise=dict(S1,hs2=0,horn=2,bell=2),s2=dict(S1,lyre=5,cel=-1,hs=2,hs2=-3,men=0,tune=-3,mid=-1,low=-1,chug=-3,drum=1,sub=-3),s3=dict(S5,drum=.5,hs=-1),s4=dict(S5,men=2.5,drum=1),s5=dict(S5),sw1={},sw2={},death=dict(lyre=6,drum=-2,bell=0,low=-1,mid=-2,men=-1,drone=-4))
F={'s1':s1,'s2':s2,'s3':s3,'s4':s4,'s5':s5,'rise':rise_,'sw1':lambda:sw('sw1',0),'sw2':lambda:sw('sw2',1),'death':death,'turn':turn}
if __name__=='__main__':
    for n in sys.argv[1:]:
        build(n,F[n],n in('s3','s4','s5'))
