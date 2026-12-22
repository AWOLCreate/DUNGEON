# The crab's bones and measures, plain numbers: what the shell is built round (build.py) and what the motions turn (acts.py). Metres; it faces -Y.
import numpy as np
from math import *
RIM = 1.98
R = {}                                     # name -> (head, tail, parent)
def bone(k, a, t, up=''): R[k] = (np.asarray(a, float), np.asarray(t, float), up)
def unit(d): d = np.asarray(d, float); return d / np.linalg.norm(d)
def bend(root, goal, a, b, pole):
    d = goal - root; r = min(max(np.linalg.norm(d), abs(a - b) + 1e-3), (a + b) * .999); d = unit(d); x = (a * a - b * b + r * r) / (2 * r); y = sqrt(max(0, a * a - x * x)); pole = np.asarray(pole, float); return root + d * x + unit(pole - d * (pole @ d)) * y
def between(a, b):
    # The turn that carries one direction onto another, as a matrix.
    a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b; K = np.array(((0, -v[2], v[1]), (v[2], 0, -v[0]), (-v[1], v[0], 0))); return np.eye(3) + K + K @ K / (1 + c)
bone('Root', (0, 0, 0), (0, .3, 0)); bone('Body', (0, .1, 1.95), (0, -.5, 1.95), 'Root')
for s, k in ((-1, 'R'), (1, 'L')):
    bone('Shell' + k, (s * 2.12, .05, RIM), (s * 1.2, .05, RIM + .5), 'Body'); bone('Eye' + k, (s * 1.02, -1.26, 2.20), (s * 1.24, -1.70, 2.74), 'Body'); bone('Maw' + k, (s * .24, -1.36, 1.98), (s * .24, -1.5, 1.52), 'Body')
    a = [(s * .70, -1.52, 1.90), (s * 1.02, -2.16, 2.40), (s * 1.70, -2.76, 2.50), (s * 2.55, -3.10, 2.28)]
    for i in range(3): bone(f'Feeler{i}{k}', a[i], a[i + 1], f'Feeler{i - 1}{k}' if i else 'Body')
bone('Maw', (0, -1.52, 1.75), (0, -1.75, 1.72), 'Body')
HORN, HORN_DIR = np.array((0, -.62, 3.06)), unit((0, -.36, .933)); bone('Horn', HORN, HORN + HORN_DIR * 1.1, 'Body')       # the trident's head, stood in the brow like a crown
bone('Chapel', (.55, .42, 3.0), (.55, .42, 4.0), 'ShellL')
BELL_AT, BELL_UP, BELL_SIZE = np.array((-.72, .74, 2.70)), unit((-.30, .36, .885)), 1.12; BELL_TURN = between((0, 0, 1), BELL_UP); bone('Bell', BELL_AT, BELL_AT + BELL_UP * 1.2, 'ShellR')
for i, (a, h) in enumerate(((.17, .4), (.62, .5)), 1): c = BELL_AT + BELL_TURN @ np.array((cos(2 * pi * a) * .8, sin(2 * pi * a) * .8, h)) * BELL_SIZE; bone(f'BellBreak{i}', c, c + BELL_UP * .3, 'Bell')
bone('Clapper', BELL_AT + BELL_UP * .12, BELL_AT + BELL_UP * 1.0, 'Bell'); bone('BellMouth', BELL_AT + BELL_UP * .9, BELL_AT + BELL_UP * 1.3, 'Bell')
# Walking legs, front to back: hip, resting foot.
HIPS = [(1.42, -.86, 1.78), (1.62, -.28, 1.74), (1.58, .34, 1.74), (1.30, .90, 1.78)]; FEET = [(3.15, -1.95, 0), (3.95, -.62, 0), (3.92, .92, 0), (3.02, 2.25, 0)]; LEG = [(1.62, 1.55, 1.0), (1.75, 1.7, 1.08), (1.75, 1.7, 1.08), (1.62, 1.55, 1.0)]; legs = {}
def ankle(hip, foot, l): out = np.array((foot[0] - hip[0], foot[1] - hip[1], 0)); out = unit(out) if np.linalg.norm(out) > 1e-4 else np.array((1., 0, 0)); return foot - unit(out * .30 + (0, 0, -1)) * l, out
for s, k in ((-1, 'R'), (1, 'L')):
    for i in range(4): h, f = np.array(HIPS[i]) * (s, 1, 1), np.array(FEET[i], float) * (s, 1, 1); a, b, c = LEG[i]; an, out = ankle(h, f, c); kn = bend(h, an, a, b, out * .25 + (0, 0, 1)); n = f'{i}{k}'; bone('Thigh' + n, h, kn, 'Body'); bone('Shin' + n, kn, an, 'Thigh' + n); bone('Toe' + n, an, f, 'Shin' + n); legs[n] = (h, kn, an, f)
# Claws: the crusher on its right, the pincer on its left. side -> (wrist, its own axes as columns, size, side sign).
CLAW = {}
for s, k, big in ((-1, 'R', 1.20), (1, 'L', .84)):
    sh, el, wr = np.array((s * 1.18, -1.12, 1.82)), np.array((s * 2.12, -1.72, 1.92)), np.array((s * 2.02, -2.52, 1.62)); d = unit((-s * .42, -.88, -.16)); up = np.array((0, -.18, 1.)); up = unit(up - d * (up @ d)); M3 = np.stack([np.cross(d, up), d, up], 1); CLAW[k] = (wr, M3, big, s); C = lambda x, y, z: wr + M3 @ (np.array((x, y, z)) * big); bone('Arm' + k, sh, el, 'Body'); bone('Fore' + k, el, wr, 'Arm' + k); bone('Palm' + k, wr, C(0, 1.35, 0), 'Fore' + k); bone('Finger' + k, C(0, 1.28, .34), C(0, 2.4, .16), 'Palm' + k); bone('ClawTip' + k, C(0, 2.12, -.05), C(0, 2.4, -.05), 'Palm' + k)
def sway(line, pts, up):
    # A line that TideSway.cs lets hang.
    for i in range(len(pts) - 1): bone(f'Sway_{line}_{i}', pts[i], pts[i + 1], f'Sway_{line}_{i - 1}' if i else up)
    bone('SwayEnd_' + line, pts[-1], np.asarray(pts[-1]) + (0, 0, -.05), f'Sway_{line}_{len(pts) - 2}')
def guard(i, up, a, b): bone(f'Guard_{i}_a', a, np.asarray(a, float) + (0, 0, .05), up); bone(f'Guard_{i}_b', b, np.asarray(b, float) + (0, 0, .05), up)
