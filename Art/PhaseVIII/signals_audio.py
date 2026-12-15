"""Interface signal the game asked for but never had (Phase VIII item 136).

"Confirm" is played on ready-up, on an armourer purchase and on a campaign reward, but no clip of that
name existed, so those moments were silent and logged "Unknown sound". Made with the same recipe as the
other signals in PhaseIV/foley.py: a rising fifth, brighter than Enter and shorter than Buy.
Run with Blender's numpy-enabled interpreter:  python.exe Art/PhaseVIII/signals_audio.py
"""
from pathlib import Path
source=Path(__file__).resolve().parents[1]/'PhaseIV'/'foley.py'
head=source.read_text().split('\nfor m in ')[0]
head=head.replace('sr=24000','sr=48000')
exec(compile(head,str(source),'exec'))
root=Path(__file__).resolve().parents[2]/'Assets/Resources/Resonance'
for name,notes in dict(Confirm=[523,784]).items():
    emit('Signals',name,.29*len(notes),lambda t:sum(np.roll(chime(t,f,.15),j*2050) for j,f in enumerate(notes))+.18*thud(t,206),1)
