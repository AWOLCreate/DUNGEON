"""Render waveform + spectrogram sheets, and simple measures, for listening-free checks.

Usage: python analyse.py <out.png> <label>=<wav> [<label>=<wav> ...]
Each row: label, waveform, log-frequency spectrogram (50 Hz to 20 kHz, 80 dB range).
Also prints per file: duration, spectral centroid, spectral flatness (0 = pure tones, 1 = white noise),
harmonic-peak share (how much energy sits in a few narrow peaks: high = beep-like).
"""
import sys
import zlib
import struct
from pathlib import Path
import numpy as np

sys.path.insert(0, str(Path(__file__).parent))
from dsp import read  # noqa: E402

W, H, LABEL = 900, 150, 8


def font():
    # 5x7 bitmap digits/letters are overkill; labels go in the printed table instead.
    return None


def png(path, img):
    h, w, _ = img.shape
    raw = b''.join(b'\x00' + img[y].astype(np.uint8).tobytes() for y in range(h))

    def chunk(t, d):
        c = struct.pack('>I', len(d)) + t + d
        return c + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    data = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0))
    data += chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    Path(path).write_bytes(data)


def colour(v):
    # Dark blue -> purple -> orange -> pale yellow (perceptually ordered, prints well).
    stops = np.array([[8, 8, 24], [60, 20, 110], [170, 40, 110], [240, 120, 40], [252, 240, 170]], float)
    x = np.clip(v, 0, 1) * (len(stops) - 1)
    i = np.minimum(x.astype(int), len(stops) - 2)
    f = (x - i)[..., None]
    return stops[i] * (1 - f) + stops[i + 1] * f


def measures(x, sr):
    n = 2048
    if len(x) < n:
        x = np.pad(x, (0, n - len(x)))
    frames = np.lib.stride_tricks.sliding_window_view(x, n)[::512] * np.hanning(n)
    mag = np.abs(np.fft.rfft(frames, axis=1)) + 1e-9
    e = (mag ** 2).sum(1)
    keep = e > e.max() * 1e-3
    mag = mag[keep]
    f = np.fft.rfftfreq(n, 1 / sr)
    centroid = float(np.mean((mag * f).sum(1) / mag.sum(1)))
    flat = float(np.mean(np.exp(np.mean(np.log(mag), 1)) / np.mean(mag, 1)))
    p = mag ** 2
    top = np.sort(p, 1)[:, ::-1]
    peak = float(np.mean(top[:, :12].sum(1) / p.sum(1)))
    # Partials: distinct spectral peaks (12 dB over their neighbourhood) in the loudest frame
    # region, counted over the whole sound. A beep has 1 to 5; struck steel has dozens; noise has none.
    avg = (mag ** 2).mean(0)
    db = 10 * np.log10(avg + 1e-12)
    from numpy.lib.stride_tricks import sliding_window_view as sw
    med = np.median(sw(np.pad(db, 20, mode='edge'), 41), 1)
    is_peak = (db > med + 12) & (db >= np.roll(db, 1)) & (db >= np.roll(db, -1)) & (db > db.max() - 50)
    partials = int(is_peak.sum())
    return len(x) / sr, centroid, flat, partials


def sheet(out, items):
    rows = []
    table = []
    for label, path in items:
        x, sr = read(path)
        x = x / (np.abs(x).max() + 1e-9)
        dur, cen, flat, peak = measures(x, sr)
        table.append((label, dur, cen, flat, peak))
        row = np.zeros((H, W, 3))
        # Waveform strip: left 260 px.
        ww = 260
        cols = np.array_split(x, ww)
        for c, seg in enumerate(cols):
            if len(seg) == 0:
                continue
            lo, hi = seg.min(), seg.max()
            y0 = int((1 - (hi + 1) / 2) * (H - 1))
            y1 = int((1 - (lo + 1) / 2) * (H - 1))
            row[y0:y1 + 1, c] = [120, 200, 255]
        row[H // 2, :ww] = np.maximum(row[H // 2, :ww], 40)
        # Spectrogram: the rest, log frequency.
        sw = W - ww - 4
        n = 1024 if len(x) < 0.8 * sr else 2048
        hop = max(1, (len(x) - n) // sw) if len(x) > n else 1
        xx = np.pad(x, (n // 2, n))
        frames = np.array([xx[i * hop:i * hop + n] for i in range(sw)]) * np.hanning(n)
        mag = 20 * np.log10(np.abs(np.fft.rfft(frames, axis=1)) + 1e-7)
        f = np.fft.rfftfreq(n, 1 / sr)
        fy = np.exp(np.linspace(np.log(20000), np.log(50), H))
        idx = np.clip(np.searchsorted(f, fy), 0, len(f) - 1)
        s = mag[:, idx].T
        s = (s - (s.max() - 80)) / 80
        row[:, ww + 4:] = colour(s)
        # Frequency ticks at 100 Hz, 1 kHz, 10 kHz.
        for tick in (100, 1000, 10000):
            yy = int(np.argmin(np.abs(fy - tick)))
            row[yy, ww + 4:ww + 14] = 255
        rows.append(row)
        rows.append(np.full((3, W, 3), 30))
    png(out, np.concatenate(rows))
    print(f'{"cue":28s} {"sec":>5s} {"centroid":>9s} {"flatness":>9s} {"partials":>8s}')
    for label, dur, cen, flat, peak in table:
        print(f'{label:28s} {dur:5.2f} {cen:9.0f} {flat:9.3f} {peak:8d}')
    return table


if __name__ == '__main__':
    out = sys.argv[1]
    items = [a.split('=', 1) for a in sys.argv[2:]]
    sheet(out, items)
