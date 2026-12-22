# How a Votive moves: it hangs, and pulses. Every clip is the same breath at another pace, and its sting is the breath held.
import sys, os
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(OWN, '..'))
import importlib.util
_s = importlib.util.spec_from_file_location('votive_build', os.path.join(OWN, 'build.py')); build = importlib.util.module_from_spec(_s); _s.loader.exec_module(build); build.votive()
from anatomy import *
import anatomy
anatomy.dry({k: v for k, v in build.R.items() if not k.startswith('Sway')}); name = 'Votive'; N = build.PETALS; living({}, None)
def breath(x, close=26, open_=16):
    # One pulse: it shuts in a third of the time it takes to open. Returns how far the rim is turned out (degrees) and how far it has risen.
    x %= 1; k = sin(pi * min(1, x / .30) / 2) if x < .30 else .5 + .5 * cos(pi * (x - .30) / .70); return open_ - (open_ + close) * k, .055 * (k - .5)
def P(rim=6, wave=0, turn=0, pitch=0, roll=0, up=0, fwd=0, lamp=0, twist=0):
    p = {'move': (0, -fwd, up), 'Body': (pitch, roll, turn), 'Bell': (0, 0, twist), 'Lamp': (lamp, 0, 0)}
    for i in range(N): a = 2 * pi * i / N; r = rim + wave * cos(a * 2 + 1); p[f'Rim{i}'] = (r * sin(a), -r * cos(a), 0)
    return p
def pulsing(rate=1, close=26, open_=16, ph=0, ripple=.05):
    def go(p, t, sec):
        for i in range(N): a = 2 * pi * i / N; r, _ = breath(t * rate + ph + ripple * sin(a), close, open_); q = p[f'Rim{i}']; p[f'Rim{i}'] = (q[0] + r * sin(a), q[1] - r * cos(a), 0)
        _, u = breath(t * rate + ph, close, open_); m = p['move']; p['move'] = (m[0], m[1], m[2] + u); l = p['Lamp']; p['Lamp'] = (l[0] + 6 * sin(2 * pi * t), l[1] + 5 * cos(2 * pi * t), 0)
    return go
clip('Idle', 3.2, P(0), P(0, 0, 14, 3, 3), P(0, 0, 0, 0, -3), P(0), loop=True, also=pulsing(1))
clip('Alert', .9, P(0), (.3, P(22, 0, 0, -10, 0, .06)), (.6, P(-14, 0, 0, 6, 0, .12)), P(0))
clip('Guard', 2.0, P(0), P(0, 4, 10, 4), P(0), loop=True, also=pulsing(2, 20, 14))
for label, s in (('TurnLeft', 1), ('TurnRight', -1)): clip(label, .8, P(0), P(0, 0, s * 8, 0, s * 10), P(0), loop=True, also=pulsing(1, 20, 14))
clip('Start', .35, P(0), P(-8, 0, 0, 10, 0, .02), P(4, 0, 0, 14)); clip('Stop', .5, P(4, 0, 0, 14), P(12, 0, 0, -10), P(0))
clip('Walk', 1.6, P(0, 0, 0, 14), P(0, 0, 0, 18), P(0, 0, 0, 14), loop=True, also=pulsing(1)); clip('Run', .8, P(0, 0, 0, 26), P(0, 0, 0, 32), P(0, 0, 0, 26), loop=True, also=pulsing(1, 34, 18))
clip('Flinch', .4, P(0), (.25, P(-34, 8, -14, -20, 8, -.05, -.10)), P(0)); clip('HeavyHit', .8, P(0), (.2, P(-38, 12, -30, -34, 16, -.10, -.22)), (.5, P(24, -10, 20, 14, -12, -.02, -.10)), P(0))
limp = P(-12, 6, 10, 16, 12, -.22); clip('Parried', .6, P(-10), (.35, P(30, 14, -40, -38, 0, .02, -.3)), limp); clip('Stunned', 2.0, limp, P(-8, -6, -10, 10, -14, -.26), limp, loop=True); clip('Recover', .7, limp, (.5, P(18, 0, 0, -6, 0, .04)), P(0))
# The sting: it draws itself in as small as it goes, holds, and is flung open.
D, K = beats('VotiveShock')
clip('VotiveShock', D, P(0), (K(0, .35), P(-30, 0, 20, 0, 0, .08)), (K(0, .9), P(-40, 0, 46, 0, 0, .14, 0, 0, 20)), (K(1, .3), P(44, 0, 10, 0, 0, -.03, 0, 0, -16)), (K(1, 1), P(34, 6, 4, 0, 0, -.02)), (K(2, .4), P(-10, 0, 0, 0, 0, .03)), P(0))
sunk = P(48, 10, 26, 24, 34, -1.16); clip('Death', 1.6, P(0), (.12, P(-38, 0, 0, 0, 0, .05)), (.24, P(52, 12, 20, 10, 8, -.05)), (.55, P(30, -10, 20, 20, 22, -.62)), (.80, P(50, 10, 26, 26, 36, -1.17)), sunk); clip('Dead', .2, sunk, sunk)
if __name__ == '__main__': strikes(name)
