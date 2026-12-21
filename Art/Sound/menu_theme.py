"""The main menu theme (2026-12-21): the person's own track "One More Night in Kista".

Source: DUNGEON_One_More_Night_in_Kista_Loop.wav (112 s, 48 kHz, 24-bit stereo, loop-ready), uploaded to the project
and kept outside the repository (C:/Users/Titan/Downloads on this PC); the full song is kept in Art/Sound/Sources.
Only the word size changes (24 -> 16-bit, level untouched); the meta turns Unity's normalise off so the level holds.
AudioCuePlayer plays it as the title scene's bed and fades it out when a game starts.

Run with Blender's Python:  python -I Art/Sound/menu_theme.py [source folder]
"""
import sys
import wave
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from kista_beds import read, BEDS

SRC = Path(sys.argv[1]) if len(sys.argv) > 1 else Path.home() / 'Downloads'

x, sr = read(SRC / 'DUNGEON_One_More_Night_in_Kista_Loop.wav')
d = np.abs(np.diff(x, axis=0)).max(1)
print(f'peak {20 * np.log10(np.abs(x).max()):.1f} dBFS, seam step {np.abs(x[0] - x[-1]).max():.4f} (p99 step {np.percentile(d, 99):.4f}, p99.9 {np.percentile(d, 99.9):.4f})')
with wave.open(str(BEDS / 'MenuTheme_0.wav'), 'wb') as w:
    w.setparams((x.shape[1], 2, sr, 0, 'NONE', 'not compressed'))
    w.writeframes((np.clip(x, -1, 1) * 32767).round().astype('<i2').tobytes())
