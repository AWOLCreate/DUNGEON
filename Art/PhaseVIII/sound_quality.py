"""Phase VIII item 137: measures every game sound under Assets/Resources/Resonance.

Reports format, peak, loudest 50 ms, clipping, DC offset, clicks at the ends, late starts, brightness
(spectral centroid, a muffled source sits low), decay to -30 dB (baked-in reverb shows as a long tail)
and how many takes each key has. Run with any Python that has numpy (Blender's works):
  python sound_quality.py  > SoundQuality.txt
"""
import wave,os,glob,re,collections,numpy as np
root=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Assets','Resources','Resonance')
rows=[];keys=collections.defaultdict(list)
for p in sorted(glob.glob(root+'/**/*.wav',recursive=True)):
    w=wave.open(p,'rb');n=w.getnframes();ch=w.getnchannels();sw=w.getsampwidth();sr=w.getframerate();raw=w.readframes(n);w.close()
    rel=os.path.relpath(p,root).replace('\\','/')
    if sw!=2:rows.append(dict(f=rel,bad=f'{sw*8} bit'));continue
    a=np.frombuffer(raw,np.int16).astype(np.float32)/32768
    if ch>1:a=a.reshape(-1,ch).mean(1)
    keys[re.sub(r'_\d+\.wav$','',rel)].append(rel)
    peak=float(np.abs(a).max());win=int(sr*.05)
    short=float(np.sqrt(np.convolve(a**2,np.ones(win)/win,'valid').max())) if len(a)>win else peak
    nz=np.nonzero(np.abs(a)>peak*.05)[0]
    spec=np.abs(np.fft.rfft(a*np.hanning(len(a))));f=np.fft.rfftfreq(len(a),1/sr)
    w2=int(sr*.02);db=10*np.log10(np.convolve(a**2,np.ones(w2)/w2,'same')+1e-12);top=int(db.argmax())
    after=np.nonzero(db[top:]<db[top]-30)[0]
    rows.append(dict(f=rel,fmt=(sr,ch,sw*8),peak=20*np.log10(peak+1e-9),short=20*np.log10(short+1e-9),clip=int((np.abs(a)>.999).sum()),
        dc=float(a.mean()),edge=float(max(abs(a[0]),abs(a[-1]))),lead=float(nz[0]/sr) if len(nz) else 0,
        cent=float((spec*f).sum()/(spec.sum()+1e-12)),tail=float(after[0]/sr) if len(after) else float((len(a)-top)/sr)))
good=[r for r in rows if 'bad' not in r]
print(f'{len(rows)} clips, {len(keys)} keys')
print('formats:',dict(collections.Counter(r['fmt'] for r in good)),' other:',[r for r in rows if 'bad' in r])
print('clipped samples:',sum(r['clip'] for r in good),' |DC|>1%:',[r['f'] for r in good if abs(r['dc'])>.01],' clicks at the ends:',[r['f'] for r in good if r['edge']>.05])
print('starting later than 40 ms:',[(r['f'],round(r['lead'],2)) for r in good if r['lead']>.04])
print('keys with one take:',[k for k,v in keys.items() if len(v)<2])
print()
print(f"{'folder':12} {'n':>3}  peak max  loudest 50 ms min/median/max   centroid Hz min/median   decay to -30 dB median/max")
cat=collections.defaultdict(list)
for r in good:cat[r['f'].split('/')[0]].append(r)
for k,v in sorted(cat.items()):
    s=sorted(r['short'] for r in v);c=sorted(r['cent'] for r in v);t=sorted(r['tail'] for r in v)
    print(f"{k:12} {len(v):3}  {max(r['peak'] for r in v):6.1f}   {s[0]:6.1f} {s[len(s)//2]:6.1f} {s[-1]:6.1f}          {c[0]:6.0f} {c[len(c)//2]:6.0f}            {t[len(t)//2]:5.2f} {t[-1]:5.2f} s")
# Every literal key the game's code asks AudioCuePlayer for must have at least one clip.
scripts=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Assets','Scripts')
asked=set()
for p in glob.glob(scripts+'/**/*.cs',recursive=True):
    for call in re.findall(r'AudioCuePlayer\.(?:Play|UI)\(([^;]*)',open(p,encoding='utf-8',errors='ignore').read()):
        first=re.sub(r'\.\w+\("[^"]*"\)','',call.split(',')[0])
        if '+' in first:continue
        asked.update(re.findall(r'"([A-Za-z0-9]+)"',first))
names={k.split('/')[-1] for k in keys}
print()
print(f'keys asked for by the code: {len(asked)}, without a clip: {sorted(asked-names)}')
