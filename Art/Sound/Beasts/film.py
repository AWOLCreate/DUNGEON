# The listening film: every creature in turn, its linked attacks timed as the game times them. Writes to /tmp/film; needs ffmpeg.
import os;os.makedirs("/tmp/film",exist_ok=True)
import sys,json,re,os,glob,random,subprocess
import numpy as np,soundfile as sf
from PIL import Image,ImageDraw,ImageFont
os.chdir('/home/user/dungeon');sys.path.insert(0,'Art/Bestiary/beasts');import strings
SR=48000;random.seed(5)
P={os.path.basename(p)[:-4]:p for p in glob.glob('Assets/Resources/Resonance/**/*.wav',recursive=True)}
M=json.load(open('Art/Bestiary/moves.json'))
T={k:{s['id']:(s['startup'],s['active'],s['damage']) for s in v['strikes']} for k,v in M.items()}
A=open('Assets/Resources/World/Hollowdeep/Creatures/Colossus.asset').read()
T['Colossus']={}
for b in re.split(r'\n  - (?=id: )',A)[1:]:
    i=re.match(r'id: Colossus(\w+)',b)
    if i:
        g=lambda n:float(re.search(rf'\n    {n}: ([\d.]+)',b)[1]);T['Colossus'][i[1]]=(g('startup'),g('active'),g('damage'))
print(T['Colossus'])
mix=np.zeros(SR*600);marks=[];t=0.;who='';pic=''
last={}
def put(cue,at,g=1.):
    n=0
    while f'{cue}_{n}' in P:n+=1
    assert n,cue
    k=(last.get(cue,-1)+1)%n;last[cue]=k
    x,r=sf.read(P[f'{cue}_{k}']);assert r==SR
    i=int(at*SR);mix[i:i+len(x)]+=x*g;return len(x)/SR
def putfrom(cue,at,off):
    x,_=sf.read(P[cue+'_0']);x=x[int(max(0,off)*SR):].copy();f=min(480,len(x));x[:f]*=np.linspace(0,1,f);i=int(at*SR);mix[i:i+len(x)]+=x
def mark(l,at=None):marks.append((t if at is None else at,who,pic,l))
def words(s):return re.sub(r'(?<=[a-z])(?=[A-Z])',' ',s).replace(' L',' (left)' if s.endswith('L') else ' L').replace(' R',' (right)' if s.endswith('R') and len(s)>1 and s[-2].islower() else ' R')
def one(cue,label,gap=.45,g=1.):
    global t;mark(label);t+=put(cue,t,g)+gap
def string(k,first,n=3):
    global t
    seq=[(first,None)];L=[l for l in strings.STRINGS[k]['links'] if l['on'] in('any','hit') and l['next'] in T[k]]
    while len(seq)<n:
        c=[l for l in L if l['after']==seq[-1][0] and l['next'] not in [s for s,_ in seq]]
        if not c:break
        l=max(c,key=lambda l:l['weight']);seq.append((l['next'],l['beat']))
    lab='Linked attacks:  '+'  >  '.join(words(s) for s,_ in seq);mark(lab)
    s,a,_=T[k][seq[0][0]];end=t+put(k+seq[0][0],t);land=t+s;end=max(end,land+put(k+seq[0][0]+'Hit',land))
    for id,beat in seq[1:]:
        s,a2,_=T[k][id];hand=land+a;putfrom(k+id,hand,s-beat);land=hand+beat;a=a2;end=max(end,land+put(k+id+'Hit',land))
    t=end+.5
def blow(k,id):
    global t;s=T[k][id][0];mark('Attack:  '+words(id));e=t+put(k+id,t);e=max(e,t+s+put(k+id+'Hit',t+s));t=e+.45
firsts=dict(Hound=('Bite','Lunge'),Scavenger=('Swing','Jab'),Skeleton=('Swing','Thrust'),Knight=('Swing','Boot'),Brute=('Backhand','Gore'),Spider=('Stab','Bite'),Broodmother=('Stab','Lash'))
names=dict(Hound='Hollow Hound')
for k in strings.STRINGS:
    who=names.get(k,k);pic=k.lower()
    one(k+'Idle','Idle');one(k+'Alert','Sees you')
    if k+'Step_0' in P:
        mark('Wingbeats' if k=='Bat' else 'Footsteps')
        for i in range(4):put(k+'Step',t,.6);t+=.3 if k not in('Brute','Sentinel','Crystalback') else .6
        t+=.4
    f=firsts.get(k) or [i for i in dict.fromkeys(l['after'] for l in strings.STRINGS[k]['links']) if i in T[k]][:2]
    for i in f:string(k,i)
    used=' '.join(m[3] for m in marks if m[1]==who)
    heavy=[i for i in sorted(T[k],key=lambda i:-T[k][i][2]) if words(i) not in used][:2]
    for i in heavy:blow(k,i)
    one(k+'Hurt','Hurt');one(k+'Stun','Staggered');one(k+'Death','Dies',.9)
for v,p,n in [('AlphaHound','alpha','Alpha Hound'),('ShadowHound','shadow','Shadow Hound'),('ArmoredScavenger','armored','Armored Scavenger'),('TricksterScavenger','trickster','Trickster Scavenger'),('AncientBrute','ancient','Ancient Brute'),('CursedBrute','cursed','Cursed Brute'),('PrecentorPenitent','','Precentor Penitent'),('ElderSluiceEel','','Elder Sluice Eel')]:
    who,pic=n,p;one(v+'Alert','Sees you (its own voice)');one(v+'Hurt','Hurt');one(v+'Death','Dies',.8)
who,pic='Iron Colossus','';one('ColossusAlert','Sees you')
for i in [i for i in T['Colossus'] if f'Colossus{i}Hit_0' in P]:blow('Colossus',i)
one('ColossusStun','Staggered',1.5)
mix=mix[:int(t*SR)];pk=abs(mix).max();print('len',t,'peak',pk);
g=10**(-3/20);y=mix*g;th=.8;o=abs(y)>th;y[o]=np.sign(y[o])*(th+.18*np.tanh((abs(y[o])-th)/.18));print('softened',o.mean())
sf.write('/tmp/film/a.wav',y,SR)
F=lambda s,b=1:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans%s.ttf'%('-Bold' if b else ''),s)
C=open('/tmp/film/c.txt','w');port={}
order=list(dict.fromkeys(m[1] for m in marks))
for n,(at,w,p,l) in enumerate(marks):
    im=Image.new('RGB',(1280,720),(22,24,27));d=ImageDraw.Draw(im);x0=80
    if p:
        if p not in port:a=Image.open(f'Art/Bestiary/renders/{p}/1_painted.jpg').crop((0,700,800,1400));port[p]=a.resize((640,560))
        im.paste(port[p],(0,80));x0=690
    d.text((x0,96),f'{order.index(w)+1} of {len(order)}',font=F(20,0),fill=(150,154,160));d.text((x0,126),w,font=F(42),fill=(240,236,226))
    mine=[m for m in marks if m[1]==w];y=205
    st=30 if len(mine)>13 else 34
    for m in mine:
        on=m[0]==at;s=m[3];f=F(20,on)
        lines=[s]
        if s.startswith('Linked'):s=s.replace('Linked attacks:  ','')
        d.text((x0,y),s,font=f,fill=(255,190,90) if on else (140,144,150));y+=st-(2 if len(mine)>15 else 0)
    im.save(f'/tmp/film/{n:03}.png');e=marks[n+1][0] if n+1<len(marks) else t
    C.write(f"file '/tmp/film/{n:03}.png'\nduration {e-at:.4f}\n")
C.write(f"file '/tmp/film/{len(marks)-1:03}.png'\n");C.close()
json.dump([(m[0],m[1],m[3]) for m in marks],open('/tmp/film/marks.json','w'))
o='/tmp/film/monster-sounds-sample'
subprocess.run(['ffmpeg','-y','-v','error','-f','concat','-safe','0','-i','/tmp/film/c.txt','-i','/tmp/film/a.wav','-vf','fps=20,format=yuv420p','-c:v','libx264','-preset','veryfast','-tune','stillimage','-crf','22','-c:a','aac','-b:a','256k','-movflags','+faststart','-shortest','/tmp/film/o.mp4'],check=True)
subprocess.run(['cp','/tmp/film/o.mp4',o+'.mp4'],check=True)
