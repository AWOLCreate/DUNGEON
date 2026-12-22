# How the Sluice Eel moves: one wave from neck to tail, laid over everything it does.     python3 acts.py
import sys, os
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(OWN, '..'))
import importlib.util
_s = importlib.util.spec_from_file_location('eel_build', os.path.join(OWN, 'build.py')); build = importlib.util.module_from_spec(_s); _s.loader.exec_module(build); build.eel()
from anatomy import *
import anatomy
anatomy.dry({k: v for k, v in build.R.items() if not k.startswith('Sway')}); name = 'SluiceEel'; N = build.N


def life(p, t, sec, at, loop):
    # It never shuts its mouth for long: that is how it breathes. The side fins feel the water.
    w = lambda hz, ph=0: sin(2 * pi * (max(1, round(sec * hz)) if loop else sec * hz) * t + ph); live = 1 - p.get('still', 0); j = p.get('Jaw', (0, 0, 0)); p['Jaw'] = (j[0] + (4 + 4 * w(.8)) * live, j[1], j[2])
    for s, k in ((-1, 'R'), (1, 'L')): f = V(p.get('Fin' + k, (0, 0, 0))); p['Fin' + k] = tuple(f + V((8 * w(1.2, s), s * 14 * w(1.2, s * .7), s * 8 * w(.6))) * live)
living({}, life)
def P(yaw=0, pitch=0, roll=0, up=0, fwd=0, side=0, neck=(0, 0), skull=(0, 0), jaw=0, bend=0, lift=0, **k):
    # bend, lift: how each coil turns from the one before it, sideways and upward (one number for all, or nine).
    b = [bend] * N if isinstance(bend, (int, float)) else list(bend); l = [lift] * N if isinstance(lift, (int, float)) else list(lift); p = {'move': (side, -fwd, up), 'Body': (pitch, roll, yaw), 'Neck': (neck[0], 0, neck[1]), 'Skull': (skull[0], 0, skull[1]), 'Jaw': (jaw, 0, 0)}
    for i in range(N): p[f'Coil{i}'] = (l[i], 0, b[i])
    p.update(k); return p
def swim(turn=17, rate=1, long=7., head=.55, heave=0):
    # The wave runs backward and grows as it goes; the head leans against it, so the eyes stay on you.
    def go(p, t, sec):
        for i in range(N): a = 2 * pi * (t * rate - i / long); q = p[f'Coil{i}']; p[f'Coil{i}'] = (q[0] + heave * cos(a + .6), q[1], q[2] + turn * (.30 + .70 * i / (N - 1)) * cos(a))
        a = 2 * pi * (t * rate + .10); n = p['Neck']; p['Neck'] = (n[0], n[1], n[2] - turn * head * .5 * cos(a)); q = p['Skull']; p['Skull'] = (q[0], q[1], q[2] + turn * head * .5 * cos(a + .5)); b = p['Body']; p['Body'] = (b[0], b[1], b[2] + turn * .22 * cos(a - .5)); m = p['move']; p['move'] = (m[0] + .035 * turn / 17 * sin(a), m[1], m[2])
    return go
S_ = [14, 22, 10, -16, -30, -22, 4, 20, 22]; guard = P(0, -4, 0, .06, -.15, neck=(-26, -6), skull=(24, 4), jaw=8, bend=S_, lift=[4, 0, 0, 0, 0, 0, 0, 0, 0])
clip('Idle', 3.4, P(bend=5), P(bend=-5, neck=(-6, 8), skull=(4, 4)), P(bend=5), loop=True, also=swim(9, 1, 8))
clip('Alert', .8, P(), (.35, P(0, -14, 0, .16, -.1, neck=(-44, 0), skull=(34, 0), jaw=40, bend=S_)), (.7, P(0, -10, 0, .12, -.1, neck=(-38, 8), skull=(30, -6), jaw=24, bend=S_)), guard)
clip('Guard', 2.2, guard, dict(guard, Neck=(-22, 0, 10), Skull=(20, 0, -8)), dict(guard, Neck=(-30, 0, -12), Skull=(28, 0, 8)), guard, loop=True, also=swim(5, 1, 8))
for label, s in (('TurnLeft', 1), ('TurnRight', -1)): clip(label, .8, guard, P(s * 6, -4, 0, .06, 0, neck=(-22, s * 26), skull=(20, s * 8), jaw=8, bend=[-s * 16] * 5 + [-s * 6] * 4), guard, loop=True, also=swim(7, 1, 8))
glide = P(0, 0, 0, .04, 0, neck=(-6, 0), skull=(6, 0)); dart = P(0, 2, 0, .05, .05, neck=(-3, 0), skull=(2, 0), jaw=3)
clip('Start', .35, P(), P(0, -4, 0, .05, -.10, neck=(-10, 0), skull=(8, 0), bend=[10, 14, -8, -18, -16, 4, 14, 16, 10]), glide); clip('Stop', .5, glide, P(0, -10, 0, .08, -.05, neck=(-24, 0), skull=(18, 0), bend=[8, 12, 6, -10, -18, -12, 2, 12, 12]), guard)
clip('Walk', 1.25, glide, glide, loop=True, also=swim(24, 1, 7)); clip('Run', .56, dart, dart, loop=True, also=swim(33, 1, 6.5))
hurt = P(-16, -10, 12, .05, -.25, neck=(-20, -34), skull=(-8, -20), jaw=34, bend=[24, 26, 10, -20, -36, -26, 10, 30, 30]); reel = P(26, -6, -34, .02, -.45, neck=(10, 40), skull=(-14, 24), jaw=44, bend=[-34, -30, 6, 34, 38, 14, -20, -34, -30])
clip('Flinch', .4, guard, (.25, hurt), guard); clip('HeavyHit', .85, guard, (.18, hurt), (.45, reel), guard)
daze = P(8, 4, 38, -.10, -.1, neck=(8, 14), skull=(10, -10), jaw=22, bend=[10, 16, 12, 0, -12, -18, -12, 4, 12]); clip('Parried', .6, P(0, 4, 0, .05, .2, jaw=2), (.3, P(-14, -34, -16, .16, -.4, neck=(-40, -20), skull=(-20, 0), jaw=52, bend=S_)), daze)
clip('Stunned', 1.8, daze, P(4, 4, 52, -.10, -.1, neck=(10, -10), skull=(8, 10), jaw=30, bend=[4, 10, 14, 6, -8, -16, -16, -2, 8]), daze, loop=True, also=swim(4, 1, 8)); clip('Recover', .7, daze, (.5, P(0, -8, 8, .08, -.1, neck=(-30, 0), skull=(24, 0), jaw=12, bend=S_)), guard)
# ---- Out of the water: it throws itself about on the stones and gets nowhere. ---------------------------------------------------
def flop(p, t, sec):
    for i in range(N): a = 2 * pi * (2 * t - i / 9); q = p[f'Coil{i}']; p[f'Coil{i}'] = (q[0] + 13 * cos(a) * (1 if i else .3), q[1], q[2] + 16 * sin(a * .5 + i))
    m = p['move']; p['move'] = (m[0], m[1], m[2] + .10 * abs(sin(2 * pi * t * 2))); b = p['Body']; p['Body'] = (b[0] + 8 * sin(4 * pi * t), b[1] + 26 * sin(2 * pi * t), b[2])
dry_ = P(0, 0, 58, -.10, 0, neck=(-10, 0), skull=(-6, 0), jaw=30, bend=6); clip('Stranded', 1.5, dry_, P(14, 0, 66, -.10, 0, neck=(6, 16), skull=(-10, 8), jaw=44, bend=-8), P(-10, 0, 50, -.10, 0, neck=(-14, -14), skull=(0, 0), jaw=18, bend=10), dry_, loop=True, also=flop)
# ---- Its blows ------------------------------------------------------------------------------------------------------------------
D, K = beats('EelBite')
draw = P(-8, -16, 0, .14, -.50, neck=(-46, -10), skull=(42, 6), jaw=22, bend=[30, 36, 6, -40, -52, -20, 22, 34, 26]); gape = dict(draw, Jaw=(48, 0, 0), Neck=(-50, 0, -12), Skull=(34, 0, 8))
lunge = P(0, 4, 0, .12, .52, neck=(2, 0), skull=(-14, 0), jaw=58, bend=[4, 4, 2, -4, -6, -4, 2, 4, 4]); shut = P(0, 8, 0, .06, .58, neck=(8, 0), skull=(4, 0), jaw=-3, bend=[2, 2, 0, -4, -8, -6, 0, 6, 8]); shake = lambda s: P(s * 10, 6, s * 16, .06, .35, neck=(4, s * 18), skull=(4, s * 12), jaw=-3, bend=[-s * 10, -s * 14, -s * 6, s * 8, s * 14, s * 8, -s * 4, -s * 10, -s * 10])
clip('EelBite', D, guard, (K(0, .45), draw), (K(0, .84), gape), (K(1, .15), lunge), (K(1, .8), shut), (K(2, .16), shake(1)), (K(2, .34), shake(-1)), (K(2, .52), dict(shake(.5), Jaw=(20, 0, 0))), guard)
# Lash: the head goes away from you, and the rest of it comes round. One whole turn; the tail is before it at the half.
D, K = beats('EelLash')
curl = lambda q: [q * x for x in (.6, .8, 1., 1.1, 1.2, 1.2, 1.1, 1., .9)]
clip('EelLash', D, guard, (K(0, .5), P(-34, 0, 14, .10, -.1, neck=(-8, -30), skull=(6, -16), bend=curl(16))), (K(0, .85), P(-20, 0, 18, .12, 0, neck=(-6, -36), skull=(4, -18), jaw=14, bend=curl(22))), (K(1, 0), P(100, 0, 22, .14, .05, neck=(-4, 10), skull=(4, 4), jaw=20, bend=curl(-10))), (K(1, .5), P(182, 0, 16, .12, .10, neck=(-4, 24), skull=(4, 10), jaw=20, bend=curl(-7))), (K(1, 1), P(262, 0, 10, .10, .05, neck=(-6, 26), skull=(6, 10), jaw=14, bend=curl(-13))), (K(2, .35), P(338, -4, 0, .06, -.05, neck=(-14, 10), skull=(12, 4), jaw=8, bend=curl(-8))), (K(2, .7), P(362, -4, 0, .06, -.12, neck=(-22, -4), skull=(20, 2), jaw=8, bend=[8, 12, 6, -10, -20, -14, 2, 14, 16])), P(360, -4, 0, .06, -.15, neck=(-26, -6), skull=(24, 4), jaw=8, bend=S_, lift=[4, 0, 0, 0, 0, 0, 0, 0, 0]))
# ---- Belly up ------------------------------------------------------------------------------------------------------------------------
gone = P(24, 0, 168, -.115, -.1, neck=(-6, 14), skull=(-12, 10), jaw=38, bend=[12, 18, 16, 6, -8, -16, -20, -14, -6], still=1); clip('Death', 2.2, guard, (.10, hurt), (.26, reel), (.42, P(-10, -8, 60, .10, -.2, neck=(-24, -20), skull=(-20, -10), jaw=50, bend=[30, 34, 20, -10, -30, -34, -10, 20, 30])), (.62, P(14, 4, 128, .02, -.1, neck=(4, 20), skull=(-10, 10), jaw=44, bend=[-10, 4, 18, 20, 6, -14, -24, -16, 0])), (.82, dict(gone, move=(0, .1, -.09))), gone); clip('Dead', .2, gone, gone)
if __name__ == '__main__': strikes(name)
