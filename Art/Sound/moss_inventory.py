"""Record the existing cue files and durations before redesigning the sound bank."""
import json
from pathlib import Path
import soundfile as sf

root = Path(__file__).resolve().parents[2]
bank = root / 'Assets' / 'Resources' / 'Resonance'
cues = {}
for path in sorted(bank.rglob('*.wav')):
    key, _, take = path.stem.rpartition('_')
    if not take.isdigit():
        key = path.stem
    info = sf.info(path)
    cues.setdefault(key, []).append({
        'path': path.relative_to(root).as_posix(),
        'seconds': round(info.duration, 4),
        'sample_rate': info.samplerate,
        'channels': info.channels,
    })
output = Path(__file__).with_name('moss_inventory.json')
output.write_text(json.dumps(cues, indent=2) + '\n', encoding='utf-8')
print(f'{len(cues)} cues, {sum(map(len, cues.values()))} takes: {output}')
