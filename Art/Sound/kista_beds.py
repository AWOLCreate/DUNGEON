"""Bring the person's two Kista ambience loops into the bank (2026-12-21).

Sources (the person's own procedural designs, uploaded to the project): Kista_Overgrown_Arches.wav and
Kista_Blue_Torch_Halls.wav, 120 s, 48 kHz, 24-bit stereo, loop-ready. Kept outside the repository (project files,
and C:/Users/Titan/Downloads on this PC).

This only changes level and word size: each loop is scaled so its A-weighted loudness matches the Kista bed it
replaces (Beds/Dungeon_0.wav as the game plays it, peak-normalised), then written as 16-bit stereo. Their metas
turn Unity's normalise OFF so that level holds. AudioCuePlayer plays both and crossfades by how blue the torches
around the player are (KistaWorld.Blueness).

Run with Blender's Python:  python -I Art/Sound/kista_beds.py [source folder]
"""
import sys
import wave
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
BEDS = HERE.parents[1] / 'Assets/Resources/Resonance/Beds'
SRC = Path(sys.argv[1]) if len(sys.argv) > 1 else Path.home() / 'Downloads'
PAIRS = [('Kista_Overgrown_Arches.wav', 'KistaArches_0.wav'), ('Kista_Blue_Torch_Halls.wav', 'KistaBlue_0.wav')]


def read(path):
    with wave.open(str(path), 'rb') as w:
        sr, ch, sw, n = w.getframerate(), w.getnchannels(), w.getsampwidth(), w.getnframes()
        d = w.readframes(n)
    if sw == 2:
        x = np.frombuffer(d, '<i2') / 32768.0
    elif sw == 3:
        b = np.frombuffer(d, np.uint8).reshape(-1, 3).astype(np.int32)
        v = b[:, 0] | (b[:, 1] << 8) | (b[:, 2] << 16)
        x = np.where(v >= 1 << 23, v - (1 << 24), v) / 8388608.0
    else:
        raise SystemExit(f'{path}: {8 * sw}-bit not handled')
    return x.reshape(-1, ch), sr


def a_weight(f):
    f2 = f * f
    ra = 12194 ** 2 * f2 * f2 / ((f2 + 20.6 ** 2) * np.sqrt((f2 + 107.7 ** 2) * (f2 + 737.9 ** 2)) * (f2 + 12194 ** 2))
    return ra / 0.7943


def loudness(mono, sr):
    X = np.abs(np.fft.rfft(mono)) ** 2 * a_weight(np.fft.rfftfreq(len(mono), 1 / sr)) ** 2
    return 10 * np.log10(X.sum() / len(mono) ** 2 * 2 + 1e-20)


def main():
    ref, rsr = read(BEDS / 'Dungeon_0.wav')
    ref = ref.mean(1)
    target = loudness(ref / np.abs(ref).max(), rsr)
    for src, dst in PAIRS:
        x, sr = read(SRC / src)
        gain = 10 ** ((target - loudness(x.mean(1), sr)) / 20)
        y = x * gain
        peak = np.abs(y).max()
        if peak > 0.97:
            raise SystemExit(f'{src}: would clip at gain {gain:.2f}')
        seam = np.abs(y[0] - y[-1]).max()
        with wave.open(str(BEDS / dst), 'wb') as w:
            w.setparams((x.shape[1], 2, sr, 0, 'NONE', 'not compressed'))
            w.writeframes((np.clip(y, -1, 1) * 32767).round().astype('<i2').tobytes())
        print(f'{dst}: gain {20 * np.log10(gain):+.1f} dB, peak {20 * np.log10(peak):.1f} dBFS, loop seam step {seam:.4f}')


if __name__ == '__main__':
    main()
