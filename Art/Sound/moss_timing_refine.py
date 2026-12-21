"""Keep intentional original onset delays in already-installed MOSS one-shots."""
import json, os, shutil
from pathlib import Path
from collections import defaultdict
import numpy as np
import soundfile as sf
from scipy.signal import resample
import moss_production as m

report=m.OUT/'validation.json'
rows=json.loads(report.read_text())
pre=m.OUT/'pre-timing'
staged=m.OUT/'staged'
original=m.OUT/'original'
results=[]
for row in rows:
    rel=row['path']; path=m.ROOT/rel; stage=staged/rel
    # Ambient beds and furnace rumble have no discrete onset event to align.
    if '/Beds/' in rel or 'FoundryRumble' in rel:continue
    d=row['original_onset_ms']-row['onset_ms']
    if d<=50:continue
    assert m.digest(path)==m.digest(stage),rel
    old,sr=sf.read(original/rel); x,s=sf.read(stage)
    n=len(x); old_start=m.onset(old,sr); current=m.onset(x,sr)
    # Retain the whole audible action within the original duration. Shifting alone
    # would clip the strongest sound in some takes, so compress when necessary.
    shift=old_start-current
    available=n-old_start; content=x[current:]
    cropped=x[:n-shift]
    lost=float(np.sum(x[n-shift:]**2)/max(np.sum(x**2),1e-12))
    if lost<=.1:
        y=np.zeros(n);y[shift:]=cropped
    else:
        # Short, band-limited duration adjustment preserves transients rather
        # than discarding the ending. The runtime already varies pitch per take.
        body=resample(content,available)
        y=np.zeros(n);y[old_start:]=body
    f=min(int(sr*.008),n//12);y[-f:]*=np.linspace(1,0,f) if f else 1
    peak=float(np.max(np.abs(y)));y*=.89/max(peak,1e-9)
    if not np.isfinite(y).all() or len(y)!=len(old) or peak<.01:raise ValueError(rel)
    after=m.onset(y,sr)*1000/sr
    if abs(after-row['original_onset_ms'])>=abs(d):raise ValueError('Onset alignment did not improve '+rel)
    dest=pre/rel;dest.parent.mkdir(parents=True,exist_ok=True)
    if not dest.exists():shutil.copy2(stage,dest)
    tmp=stage.with_suffix('.tmp.wav');sf.write(tmp,y,sr,subtype='PCM_16');os.replace(tmp,stage)
    shutil.copy2(stage,path)
    row['onset_ms']=after
    row['peak']=float(np.max(np.abs(sf.read(stage)[0])))
    results.append(dict(path=rel,original_onset_ms=row['original_onset_ms'],before_ms=row['original_onset_ms']-d,after_ms=after,compressed=lost>.1))

# Match Unity's normalized 100 ms playback loudness again after timing adjustment.
old_trims={k:float(v) for k,v in (l.split() for l in (original/'Trims.txt').read_text().splitlines() if l.strip())}
trims=defaultdict(list)
for row in rows:
    rel=row['path'];a,s=sf.read(original/rel);b,t=sf.read(staged/rel)
    assert s==t and len(a)==len(b) and m.digest(m.ROOT/rel)==m.digest(staged/rel)
    name=Path(rel).stem;trims[name].append(float(np.clip(m.loud(a,s)+old_trims.get(name,0)-m.loud(b,t),-12,6)))
(m.BANK/'Trims.txt').write_text(''.join(f'{k} {np.mean(v):.2f}\n' for k,v in sorted(trims.items()) if abs(np.mean(v))>=.2),encoding='utf8')
report.write_text(json.dumps(rows,indent=2),encoding='utf8')
(m.OUT/'timing-refinement.json').write_text(json.dumps(results,indent=2),encoding='utf8')
print('Refined',len(results),'timed one-shots; all',len(rows),'durations and live/staged hashes verified')
