# The Relicback's bones, in the great crab's own measure (its young, after all): everything here is drawn S times too large
# and shrunk at the end, so the parent's shell, claws and way of walking fit it. It faces -Y; metres after the shrinking.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'crab'))
import numpy as np
from math import *
S = .29
R = {}
def bone(k, a, t, up=''): R[k] = (np.asarray(a, float), np.asarray(t, float), up)
def unit(d): d = np.asarray(d, float); return d / np.linalg.norm(d)
def bend(root, goal, a, b, pole):
    d = goal - root; r = min(max(np.linalg.norm(d), abs(a - b) + 1e-3), (a + b) * .999); d = unit(d); x = (a * a - b * b + r * r) / (2 * r); y = sqrt(max(0, a * a - x * x)); pole = np.asarray(pole, float); return root + d * x + unit(pole - d * (pole @ d)) * y
BODY = np.array((0, .10, 1.25))
bone('Root', (0, 0, 0), (0, .3, 0)); bone('Body', BODY, (0, -.5, 1.25), 'Root')
# The vessel: MOUTH is the middle of its lip, AXIS runs from there to its foot, up and behind.
MOUTH, AXIS = np.array((0, .20, 1.62)), unit((0, .72, .69)); bone('Vessel', MOUTH, MOUTH + AXIS * 1.2, 'Body')
for s, k in ((-1, 'R'), (1, 'L')):
    bone('Eye' + k, (s * .20, -1.02, 1.62), (s * .34, -1.42, 2.20), 'Body'); bone('Maw' + k, (s * .16, -1.16, 1.36), (s * .13, -1.32, .92), 'Body')
    a = [(s * .30, -1.14, 1.46), (s * .52, -1.72, 1.86), (s * .98, -2.30, 1.98), (s * 1.62, -2.66, 1.70)]
    for i in range(3): bone(f'Feeler{i}{k}', a[i], a[i + 1], f'Feeler{i - 1}{k}' if i else 'Body')
# Three pairs to walk on, and a small pair behind that keeps hold of the vessel.
HIPS = [(.52, -.66, 1.12), (.66, -.30, 1.10), (.66, .08, 1.10), (.50, .36, 1.16)]; FEET = [(1.62, -1.62, 0), (2.18, -.62, 0), (2.10, .52, 0), (1.40, 1.32, 0)]; LEG = [(1.02, 1.00, .78), (1.16, 1.12, .84), (1.16, 1.12, .84), (.92, .90, .62)]; legs = {}
def ankle(hip, foot, l): out = np.array((foot[0] - hip[0], foot[1] - hip[1], 0)); out = unit(out) if np.linalg.norm(out) > 1e-4 else np.array((1., 0, 0)); return foot - unit(out * .30 + (0, 0, -1)) * l, out
for s, k in ((-1, 'R'), (1, 'L')):
    for i in range(4): h, f = np.array(HIPS[i]) * (s, 1, 1), np.array(FEET[i], float) * (s, 1, 1); a, b, c = LEG[i]; an, out = ankle(h, f, c); kn = bend(h, an, a, b, out * .25 + (0, 0, 1)); n = f'{i}{k}'; bone('Thigh' + n, h, kn, 'Body'); bone('Shin' + n, kn, an, 'Thigh' + n); bone('Toe' + n, an, f, 'Shin' + n); legs[n] = (h, kn, an, f)
CLAW = {}
for s, k, big in ((-1, 'R', .66), (1, 'L', .44)):
    sh, el, wr = np.array((s * .46, -.92, 1.18)), np.array((s * 1.12, -1.30, 1.34)), np.array((s * 1.12, -1.92, 1.02)); d = unit((-s * .42, -.88, -.16)); up = np.array((0, -.18, 1.)); up = unit(up - d * (up @ d)); M3 = np.stack([np.cross(d, up), d, up], 1); CLAW[k] = (wr, M3, big, s); C = lambda x, y, z: wr + M3 @ (np.array((x, y, z)) * big); bone('Arm' + k, sh, el, 'Body'); bone('Fore' + k, el, wr, 'Arm' + k); bone('Palm' + k, wr, C(0, 1.35, 0), 'Fore' + k); bone('Finger' + k, C(0, 1.28, .34), C(0, 2.4, .16), 'Palm' + k); bone('ClawTip' + k, C(0, 2.12, -.05), C(0, 2.4, -.05), 'Palm' + k)
