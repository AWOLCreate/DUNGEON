# How the crab moves: every clip, written as poses at shares of a second (anatomy.py solves the limbs), tried here without a body.
#   python3 acts.py            says whether each blow reaches as far as moves.json says it does
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from anatomy import *
import anatomy, build, frame
T_ = build.crab()[0].B; anatomy.dry({k: v for k, v in T_.items() if not k.startswith(('Sway', 'Guard'))}); name = 'Crab'
bones = anatomy.bones; legs = {n: tuple(V(q) for q in v) for n, v in frame.legs.items()}; CLAW = {k: (V(wr), M(m.tolist()), big, s) for k, (wr, m, big, s) in frame.CLAW.items()}
def ankle(hip, foot, l):
    out = V((foot.x - hip.x, foot.y - hip.y, 0)); out = out.normalized() if out.length > 1e-4 else V((1, 0, 0)); d = (out * .30 + V((0, 0, -1))).normalized()
    return foot - d * l, out


# ---- How it moves --------------------------------------------------------------------------------------------------------
def leg(b, name, l):
    n = name[3:]; f = V(b.pose.get('feet', {}).get(n, tuple(legs[n][3]))); k = l['bones']; _, h = b.base(k[0]); an, out = ankle(h, f, length(k[2])); kn = bend(h, an, length(k[0]), length(k[1]), UP + out * .25)
    b.aim(k[0], kn - h); b.aim(k[1], an - b.at[k[1]] if k[1] in b.at else an - b.tip(k[0])); b.aim(k[2], f - b.tip(k[1]))


def claw(b, name, l):
    k = l['side']; c = b.pose.get('claw' + k, {}); wr, M3, big, s = CLAW[k]; rel = c.get('rel', 1); at = V(c.get('at', tuple(wr))); at = b.point('Body', at) * rel + at * (1 - rel)
    d, up = V(c.get('dir', tuple(M3.col[1]))), V(c.get('up', tuple(M3.col[2]))); q = b.turn['Body'].slerp(Q((1, 0, 0, 0)), 1 - rel); d, up = (q @ d).normalized(), q @ up; up = (up - d * up.dot(d)).normalized()
    for _ in range(40):
        # A hand never goes through the floor: it comes up, and its fingers lie along the stones.
        side_ = d.cross(up); low = min((at + (side_ * x + d * y + up * z) * big).z for x, y, z in ((0, 2.5, 0), (0, 1.5, -.62), (0, .8, -.62), (0, 2.1, .42), (.4, .8, 0), (-.4, .8, 0)))
        if low > .02: break
        if d.z < -.02: d = V((d.x, d.y, d.z + .05)).normalized()
        else: at = at + V((0, 0, .04))
        up = (up - d * up.dot(d)).normalized()
    A, F, P = l['bones']; _, h = b.base(A); el = bend(h, at, length(A), length(F), b.turn['Body'] @ V((s * 1.0, .15, .55))); b.aim(A, el - h); b.aim(F, at - b.tip(A)); b.force(P, M((d.cross(up), d, up)).transposed().to_quaternion() @ M3.to_quaternion().inverted())
    b.set('Finger' + k, Q(M3.col[0], radians(c.get('open', 14))))


def life(p, t, sec, at, loop):
    # Laid over everything: it breathes, its eyes wander, its jaws work, and its feelers trail whatever the body does.
    w = lambda hz, ph=0: sin(2 * pi * (max(1, round(sec * hz)) if loop else sec * hz) * t + ph); quiet = p.get('still', 0); live = 1 - quiet; lag = .13 / sec; o = at(t - lag) if loop or t > lag else at(0)
    b, bo = V(p.get('Body', (0, 0, 0))), V(o.get('Body', (0, 0, 0))); d = b - bo
    for s, k in ((-1, 'R'), (1, 'L')):
        e = V(p.get('Eye' + k, (0, 0, 0))); p['Eye' + k] = tuple(e + V((2.5 * w(.37, s) - d.x * .5, 3 * w(.23, 1 + s), 0)) * live)
        m = V(p.get('Maw' + k, (0, 0, 0))); p['Maw' + k] = tuple(m + V((0, s * (2 + 3 * w(1.3, s)), 0)) * live)
        for i in range(3): f = V(p.get(f'Feeler{i}{k}', (0, 0, 0))); p[f'Feeler{i}{k}'] = tuple(f + V((-d.x * .45 + (2 + i) * w(.31, i + s), d.y * .3, -d.z * .55 + (3 + 2 * i) * w(.27, 2 * i - s))) * live)


limbs = {'leg' + n: dict(bones=['Thigh' + n, 'Shin' + n, 'Toe' + n], solve=leg) for n in legs}
limbs.update({'claw' + k: dict(bones=['Arm' + k, 'Fore' + k, 'Palm' + k], side=k, solve=claw) for k in 'RL'})
living(limbs, life)


def stand(yaw=0, wide=1, **by):
    # Where the feet are: turned under the body, spread, and any of them moved by (x, y, z).
    out = {}; c, s = cos(radians(yaw)), sin(radians(yaw))
    for n in legs: f = legs[n][3]; x, y = f.x * wide, f.y * wide; d = by.get('f' + n, (0, 0, 0)); out[n] = (x * c - y * s + d[0], x * s + y * c + d[1], d[2])
    return out


def grip(k, x, y, z, d, up=(0, 0, 1), open=14, rel=1): s = -1 if k == 'R' else 1; return dict(at=(s * x, y, z), dir=(-s * d[0], d[1], d[2]), up=(-s * up[0], up[1], up[2]), open=open, rel=rel)


def P(dip=0, pitch=0, roll=0, yaw=0, fwd=0, side=0, feet=None, R=None, L=None, bell=(0, 0, 0), **k):
    # dip: how far the body sinks. pitch: nose down is positive. Claws are written for either hand: x outward, dir x inward.
    p = {'move': (side, -fwd, -dip), 'Body': (pitch, roll, yaw), 'feet': feet or stand(), 'clawR': R or grip('R', 2.06, -2.30, 1.70, (.46, -.86, -.02), (0, -.1, 1), 16), 'clawL': L or grip('L', 2.06, -2.28, 1.62, (.46, -.86, -.04), (0, -.1, 1), 14), 'Bell': bell}
    # The feet stay where they were put although the root itself moves.
    for q in ('ShellL', 'ShellR'): p[q] = (0, 0, 0)
    p.update(k); return p


# Hands it holds often.
def up_(k, o=24): return grip(k, 2.35, -1.75, 2.35, (.30, -.86, .42), (0, -.4, 1), o)
def low(k, o=10): return grip(k, 1.9, -2.5, 1.15, (.5, -.85, -.12), (0, -.1, 1), o)
guard = P(.12, 3, R=grip('R', 2.18, -2.2, 1.92, (.46, -.88, .12), (0, -.2, 1), 26), L=grip('L', 2.12, -2.2, 1.78, (.46, -.88, .1), (0, -.2, 1), 22))


def march(yaw, step, high, bob=.05, duty=.6, rock=2.5, base=None, wide=1, speed=1):
    # A crab's gait, for a loop of 'speed' whole strides: half the feet hold the floor while the other half reach over.
    def go(p, t, sec):
        c, s = cos(radians(yaw)), sin(radians(yaw)); feet = {}
        for i, n in enumerate(('0L', '1R', '2L', '3R', '0R', '1L', '2R', '3L')):
            ph = (t * speed + (0 if i < 4 else .5) + .045 * (i % 4)) % 1; f = legs[n][3]; x, y = f.x * wide, f.y * wide; x, y = x * c - y * s, x * s + y * c
            if ph < duty: feet[n] = (x, y + step * (ph / duty - .5), 0)
            else: q = (ph - duty) / (1 - duty); e = q * q * (3 - 2 * q); feet[n] = (x, y + step * (.5 - e), high * sin(pi * q) ** .8)
        p['feet'] = feet; b = V(p['Body']); p['Body'] = tuple(b + V((rock * .5 * sin(4 * pi * t * speed), rock * sin(2 * pi * t * speed), 0))); m = V(p['move']); p['move'] = (m.x, m.y, m.z - bob * abs(sin(2 * pi * t * speed)))
    return go


# ---- Standing, walking, being hurt --------------------------------------------------------------------------------------------
clip('Idle', 3.2, P(), P(.05, 1, R=grip('R', 2.0, -2.35, 1.62, (.48, -.86, -.05), open=8), L=grip('L', 2.12, -2.25, 1.68, (.42, -.88, 0), open=20)), P(.02, -1, 1), P(), loop=True)
clip('Alert', 1.2, P(), (.25, P(-.12, -9, R=up_('R', 38), L=up_('L', 34))), (.7, P(-.1, -8, 0, 3, R=up_('R', 30), L=up_('L', 38))), guard)
clip('Guard', 2.4, guard, P(.17, 4, 1.5, 3, R=grip('R', 2.2, -2.15, 1.98, (.44, -.88, .16), (0, -.2, 1), 34), L=grip('L', 2.08, -2.3, 1.72, (.48, -.87, .06), (0, -.2, 1), 14)), P(.13, 3, -1.5, -3, R=grip('R', 2.1, -2.3, 1.86, (.48, -.87, .1), (0, -.2, 1), 18), L=grip('L', 2.16, -2.12, 1.84, (.42, -.88, .14), (0, -.2, 1), 32)), guard, loop=True)
for label, s in (('TurnLeft', 1), ('TurnRight', -1)):
    def turning(p, t, sec, s=s):
        feet = {}
        for i, n in enumerate(('0L', '1R', '2L', '3R', '0R', '1L', '2R', '3L')):
            ph = (t + (0 if i < 4 else .5)) % 1; f = legs[n][3]; a = radians(s * 17 * ((.5 - ph / .6) if ph < .6 else ((ph - .6) / .4 - .5)) ); feet[n] = (f.x * cos(a) - f.y * sin(a), f.x * sin(a) + f.y * cos(a), 0 if ph < .6 else .34 * sin(pi * (ph - .6) / .4))
        p['feet'] = feet
    clip(label, .84, guard, P(.16, 3, s * 3, s * 7, R=guard['clawR'], L=guard['clawL']), guard, loop=True, also=turning)
clip('Start', .4, P(), P(.2, 5, 0, 20, R=up_('R'), L=low('L')), P(.18, 4, 0, 40, feet=stand(40), R=up_('R'), L=low('L')))
clip('Stop', .45, P(.18, 4, 0, 40, feet=stand(40), R=up_('R'), L=low('L')), P(.26, -4, -5, 16, feet=stand(14), R=low('R'), L=up_('L')), guard)
walk = P(.16, 3, 0, 38, R=grip('R', 2.2, -2.1, 1.9, (.5, -.85, .15), (0, -.2, 1), 22), L=grip('L', 2.0, -2.2, 1.6, (.3, -.94, .05), (0, -.2, 1), 14))
clip('Walk', 1.15, walk, walk, loop=True, also=march(38, 1.15, .36))
run = P(.24, 2, -4, 66, R=grip('R', 2.35, -1.6, 2.15, (.2, -.8, .5), (0, -.5, 1), 34), L=grip('L', 1.9, -2.2, 1.5, (.35, -.9, -.05), (0, -.2, 1), 10))
clip('Run', .56, run, run, loop=True, also=march(66, 1.45, .46, .07, .56, 3.5))
hurt = P(.22, -10, 5, -9, -.35, R=grip('R', 2.5, -1.5, 1.7, (.1, -.9, .3), open=30), L=grip('L', 2.4, -1.4, 1.5, (.2, -.9, .2), open=28), EyeL=(-30, 0, 0), EyeR=(-30, 0, 0))
reel = P(.5, -15, -9, 14, -.6, R=grip('R', 2.9, -.9, 1.5, (-.3, -.9, .1), open=34), L=grip('L', 2.7, -.9, 1.3, (-.2, -.9, -.1), open=30), EyeL=(-45, 0, 10), EyeR=(-45, 0, -10))
clip('Flinch', .5, guard, (.25, hurt), guard)
clip('HeavyHit', .9, guard, (.2, hurt), (.45, reel), guard)
daze = P(.62, 9, 4, 5, 0, R=grip('R', 2.3, -2.2, .85, (.3, -.93, -.2), open=20), L=grip('L', 2.4, -2.0, .8, (.2, -.95, -.2), open=18), EyeL=(34, 0, 18), EyeR=(30, 0, -14))
clip('Parried', .7, P(.1, 2, 0, 12, .3, R=grip('R', 1.3, -2.6, 1.5, (-.1, -1, -.05), open=0)), (.3, P(.2, -14, 8, -26, -.4, R=grip('R', 2.9, -.6, 2.3, (-.6, -.5, .6), open=40), EyeL=(-30, 0, 0), EyeR=(-30, 0, 0))), daze)
clip('Stunned', 1.8, daze, P(.70, 11, -5, -4, R=grip('R', 2.35, -2.1, .75, (.25, -.94, -.22), open=12), L=grip('L', 2.3, -2.1, .9, (.3, -.93, -.15), open=26), EyeL=(20, 0, -20), EyeR=(38, 0, 16)), daze, loop=True)
clip('Recover', .9, daze, (.45, P(.3, -6, -2, 0, R=up_('R', 10), L=low('L'))), guard)

# ---- Under the altar: a heap with a bell on it ----------------------------------------------------------------------------------
def tuck(k, x=1.55, y=-1.95, z=1.62): return grip(k, x, y, z, (.72, -.62, -.30), (0, -.6, .8), 2)
folded = {n: (legs[n][3].x * .74, legs[n][3].y * .80, 0) for n in legs}
asleep = P(1.28, 4, 3, 0, feet=folded, R=tuck('R'), L=tuck('L'), EyeL=(74, 0, 0), EyeR=(74, 0, 0), still=1, **{f'Feeler0{k}': (44, 0, 0) for k in 'RL'})
clip('Dormant', 2, asleep, asleep)
def ringing(at, big, hz=1.1, fade=1.2):
    def go(p, t, sec):
        x = t * sec - at
        if x > 0: a = big * math.exp(-x * fade) * sin(2 * pi * hz * x); b = V(p['Bell']); p['Bell'] = (b.x + a, b.y + a * .6, 0)
    return go
clip('Stir', 2.6, asleep, (.25, dict(asleep, Body=(6, -3, 1.5), move=(0, 0, -1.20))), (.5, dict(asleep, Body=(3, 5, -1), move=(0, 0, -1.25))), asleep, also=ringing(.45, 9))
wake1 = P(1.20, -4, 2, 0, feet=folded, R=grip('R', 2.5, -2.2, 1.7, (.1, -.98, -.1), open=6), L=tuck('L'), EyeL=(40, 0, 0), EyeR=(10, 0, 0), bell=(5, -4, 0), still=.5)
wake2 = P(1.12, -6, -3, 0, feet=stand(0, .9), R=grip('R', 2.45, -2.5, 1.85, (.1, -.98, -.3), (0, -.3, 1), 0), L=grip('L', 2.45, -2.4, 1.85, (.1, -.98, -.3), (0, -.3, 1), 0), bell=(-6, 5, 0))
clip('Rise', 5.0, asleep, (.10, dict(asleep, Body=(0, 6, 0), move=(0, 0, -1.2))), (.24, wake1), (.38, wake2), (.52, dict(wake2, Body=(4, 3, 0), move=(0, 0, -1.02))), (.66, P(.35, 10, -4, 0, R=low('R'), L=low('L'), bell=(8, 6, 0))), (.78, P(-.30, -16, 0, 0, R=grip('R', 3.0, -1.1, 2.6, (-.35, -.6, .75), (0, -.7, .7), 44), L=grip('L', 3.0, -1.1, 2.5, (-.35, -.6, .75), (0, -.7, .7), 44), bell=(-10, -6, 0), EyeL=(-14, 0, 0), EyeR=(-14, 0, 0))), (.88, P(-.26, -14, 3, 4, R=grip('R', 3.0, -1.1, 2.6, (-.3, -.6, .75), (0, -.7, .7), 8), L=grip('L', 3.0, -1.1, 2.5, (-.35, -.6, .75), (0, -.7, .7), 44))), guard, also=ringing(3.7, 12, 1.3, .9))
# Its legs taken from under it: down on its belly, scrabbling, up again.
sprawl = {n: (legs[n][3].x * 1.16, legs[n][3].y * 1.1 + (.2 if n[0] in '01' else -.2), 0) for n in legs}
down = P(1.30, 7, 5, 0, .1, feet=sprawl, R=grip('R', 2.4, -2.4, 1.75, (.15, -.98, -.06), open=20), L=grip('L', 2.5, -2.2, 1.72, (.1, -.99, -.05), open=26), EyeL=(24, 0, 14), EyeR=(20, 0, -12), bell=(6, 8, 0))
clip('Topple', .95, guard, (.22, P(.35, -8, 13, 0, feet=stand(0, 1, f0R=(-.3, .2, .5), f1R=(-.4, 0, .6)), R=grip('R', 2.8, -1.2, 2.2, (-.2, -.8, .5), open=36))), (.55, dict(down, move=(0, -.1, -1.36), Body=(9, 8, 0), Bell=(-12, 14, 0))), (.75, dict(down, move=(0, -.1, -1.24), Body=(4, 3, 0), Bell=(9, -7, 0))), down)
def scrabble(p, t, sec):
    f = dict(p['feet'])
    for i, n in enumerate(legs): a = 2 * pi * (2 * t + i * .29); f[n] = (f[n][0] + .16 * cos(a), f[n][1] + .22 * sin(a), max(0, .30 * sin(a + 1)))
    p['feet'] = f
clip('Toppled', 1.6, down, dict(down, Body=(5, 2, 3), move=(0, -.1, -1.25)), dict(down, Body=(9, 7, -2)), down, loop=True, also=scrabble)
clip('Right', 1.3, down, (.4, P(.95, -5, -4, 0, R=low('R'), L=low('L'))), (.7, P(.05, -6, 2, 0, R=up_('R'), L=up_('L'))), guard)

# ---- Its blows: every key is placed by moves.json ------------------------------------------------------------------------------
# Pincer: the great claw goes back and opens, hangs there, then goes straight in and shuts.
D, K = beats('CrabPincer')
back = P(.22, -6, -4, -27, -.25, feet=stand(-10), R=grip('R', 2.7, -.95, 2.35, (.05, -.92, .4), (0, -.4, 1), 40), L=grip('L', 1.6, -2.5, 1.7, (.7, -.7, .1), open=8))
stab = P(.26, 8, 3, 20, .75, feet=stand(6), R=grip('R', .35, -2.55, 1.35, (-.02, -1, -.05), (0, -.05, 1), 36), L=grip('L', 2.5, -1.5, 1.5, (.2, -.95, 0), open=18))
clip('CrabPincer', D, guard, (K(0, .42), back), (K(0, .82), dict(back, Body=(-8, -5, -31), clawR=grip('R', 2.8, -.8, 2.45, (.05, -.9, .44), (0, -.4, 1), 44))), (K(1, .15), stab), (K(1, 1), dict(stab, clawR=grip('R', .3, -2.62, 1.3, (-.02, -1, -.08), (0, -.05, 1), 0), move=(0, -.9, -.28))), (K(2, .3), dict(stab, clawR=grip('R', .5, -2.4, 1.35, (-.02, -1, -.02), (0, -.05, 1), 3), Body=(5, 2, 14))), guard)
# Shear: both claws spread as wide as they go, then cross like blades.
D, K = beats('CrabShear')
wide = P(.05, -8, 0, 0, -.2, R=grip('R', 3.0, -1.0, 2.0, (-.55, -.82, .1), (0, 0, 1), 30), L=grip('L', 3.0, -1.0, 1.9, (-.55, -.82, .05), (0, 0, 1), 30), EyeL=(-10, 0, 0), EyeR=(-10, 0, 0))
cross = P(.32, 7, 0, 0, .65, R=grip('R', .55, -2.55, 1.62, (.62, -.78, -.02), open=4), L=grip('L', .45, -2.75, 1.22, (.66, -.74, -.05), open=4))
clip('CrabShear', D, guard, (K(0, .5), wide), (K(0, .86), dict(wide, Body=(-10, 0, 0), move=(0, .3, -.02))), (K(1, .0), P(.2, 0, 0, 4, .2, R=grip('R', 2.4, -2.0, 1.8, (-.1, -.99, 0), open=20), L=grip('L', 2.35, -2.1, 1.45, (.0, -1, -.05), open=16))), (K(1, 1), cross), (K(2, .25), dict(cross, move=(0, -.7, -.36))), (K(2, .62), P(.2, 0, R=grip('R', 2.4, -1.9, 1.7, (.1, -.99, 0)), L=grip('L', 2.4, -1.9, 1.6, (.1, -.99, 0)))), guard)
# Scuttle: it turns its side to you, draws its legs in, and comes.
D, K = beats('CrabScuttle')
sideon = P(.42, 0, -9, 84, -.4, feet=stand(84, .86), R=grip('R', 2.6, -.7, 1.75, (.1, -.75, .6), (-.6, -.5, .6), 6), L=grip('L', 1.9, -2.2, 1.6, (.5, -.86, .1), open=26))
dash = dict(sideon, move=(0, -.35, -.34), Body=(0, 10, 84), clawR=grip('R', 2.7, -.6, 1.6, (-.2, -.7, .66), (-.7, -.4, .6), 2))
skid = P(.5, 0, -15, 74, -.3, feet=stand(78, 1.12), R=grip('R', 2.4, -1.2, 1.5, (.2, -.9, .2), open=20), L=grip('L', 2.6, -1.2, 1.8, (0, -.95, .3), open=34))
g0, g1 = K(0, .57), K(1, 1); gallop = march(84, 2.05, .5, .06, .52, 4, wide=.96, speed=1)
def rush(p, t, sec):
    if g0 <= t <= g1:
        f0 = p['feet']; q = dict(p); x = (t - g0) * sec / .30; gallop(q, x % 1, .30); e = min(1, (t - g0) * sec / .12, (g1 - t) * sec / .1 + .001); p['feet'] = {n: tuple(V(f0[n]).lerp(V(q['feet'][n]), e)) for n in f0}; p['Body'] = q['Body']; p['move'] = q['move']
clip('CrabScuttle', D, guard, (K(0, .4), sideon), (K(0, .56), dict(sideon, Body=(0, -13, 88), move=(0, .55, -.5))), (K(0, .72), dash), (K(1, .97), dash), (K(2, .16), skid), (K(2, .45), dict(skid, Body=(3, -4, 60), feet=stand(60, 1.05))), guard, also=rush)
# Slam: it gathers itself, rears, leaves the floor, and comes down on its belly; then it is a while getting its legs under it.
D, K = beats('CrabSlam')
crouch = P(.86, 5, 0, 0, -.1, R=low('R'), L=low('L'), EyeL=(20, 0, 0), EyeR=(20, 0, 0)); rear = P(-.42, -24, 0, 0, .1, R=grip('R', 2.9, -1.0, 2.75, (-.2, -.6, .8), (0, -.7, .7), 40), L=grip('L', 2.9, -1.0, 2.65, (-.2, -.6, .8), (0, -.7, .7), 40), bell=(-9, 0, 0))
hang = {n: (legs[n][3].x * .93, legs[n][3].y * .9, 1.05) for n in legs}; splat = P(1.40, 3, 0, 0, .5, feet=sprawl, R=grip('R', 2.9, -1.9, 1.76, (0, -1, -.05), open=30), L=grip('L', 2.9, -1.9, 1.74, (0, -1, -.05), open=30), bell=(12, 0, 0), EyeL=(30, 0, 0), EyeR=(30, 0, 0))
clip('CrabSlam', D, guard, (K(0, .34), crouch), (K(0, .60), rear), (K(0, .80), P(-1.65, -10, 0, 0, .5, feet=hang, R=grip('R', 3.0, -.9, 2.9, (-.2, -.7, .7), (0, -.7, .7), 44), L=grip('L', 3.0, -.9, 2.8, (-.2, -.7, .7), (0, -.7, .7), 44))), (K(0, .92), P(-1.35, 5, 0, 0, .5, feet=hang, R=up_('R', 40), L=up_('L', 40))), (K(1, .35), splat), (K(2, .06), dict(splat, move=(0, -.5, -1.24))), (K(2, .13), splat), (K(2, .55), dict(splat, Body=(5, 5, 3), Bell=(0, 0, 0))), (K(2, .72), P(1.0, -4, -3, 0, R=low('R'), L=low('L'))), (K(2, .87), P(.0, -5, 1, 0, R=up_('R'), L=up_('L'))), guard)
# Toll: it rocks until the bell is swinging, then strikes it with the great claw.
D, K = beats('CrabToll')
def rock(s, a, r): return P(.18, -2, s * a, 0, 0, feet=stand(0, 1.12), R=grip('R', 1.55 + .3 * r, -.75 + .35 * (1 - r), 2.7 + .75 * r, (-.1, .1, 1), (0, -1, .1), 6), L=grip('L', 2.7, -1.5, 1.4, (.2, -.96, .1), open=20), bell=(s * a * 1.6, -s * a * 2.0, 0), EyeL=(-16, 0, 0), EyeR=(-16, 0, 0))
struck = dict(rock(1, 0, 1), clawR=grip('R', 1.15, -.25, 3.42, (.20, .93, .30), (0, -.3, .95), 0), Body=(-7, 4, -8))
clip('CrabToll', D, guard, (K(0, .16), rock(1, 5, 0)), (K(0, .32), rock(-1, 7, .2)), (K(0, .48), rock(1, 9, .4)), (K(0, .64), rock(-1, 10, .7)), (K(0, .80), dict(rock(1, 6, 1), clawR=grip('R', 2.35, -.75, 3.35, (.0, .35, .94), (0, -.94, .35), 4), Body=(-4, -5, 14))), (K(0, .92), dict(rock(1, 6, 1), clawR=grip('R', 2.45, -.65, 3.4, (.0, .4, .92), (0, -.92, .4), 4), Body=(-4, -6, 17))), (K(1, 0), struck), (K(1, 1), dict(struck, Body=(-3, 2, -5))), (K(2, .5), P(.15, 2, R=up_('R'), L=grip('L', 2.5, -1.7, 1.5, (.2, -.96, .1)))), guard, also=ringing(2.6, 17, 1.5, .8))
# Froth: it draws breath, then blows; the bubbles leave its jaws while it nods.
D, K = beats('CrabFroth')
inhale = P(-.05, -13, 0, 0, -.25, R=grip('R', 2.7, -1.5, 1.6, (.2, -.95, .1), open=10), L=grip('L', 2.7, -1.5, 1.5, (.2, -.95, .1), open=10), MawR=(-34, 14, 0), MawL=(-34, -14, 0)); blow = P(.35, 11, 0, 0, .25, R=grip('R', 2.75, -1.4, 1.35, (.1, -.98, 0), open=10), L=grip('L', 2.75, -1.4, 1.3, (.1, -.98, 0), open=10), MawR=(-48, 20, 0), MawL=(-48, -20, 0))
def champ(p, t, sec):
    if K(0, .3) < t < K(1, 1): a = 9 * sin(t * sec * 2 * pi * 7); p['MawR'] = tuple(V(p['MawR']) + V((a, 0, 0))); p['MawL'] = tuple(V(p['MawL']) + V((-a, 0, 0)))
clip('CrabFroth', D, guard, (K(0, .6), inhale), (K(0, .9), dict(inhale, Body=(-15, 0, 0))), (K(1, .1), blow), (K(1, .3), dict(blow, Body=(7, 3, 8))), (K(1, .5), dict(blow, Body=(12, 0, 0))), (K(1, .7), dict(blow, Body=(7, -3, -8))), (K(1, .95), blow), guard, also=champ)
# Shutter: the claws come together before its face like a pair of doors, and burst open on whoever is still there.
D, K = beats('CrabShutter')
def door(k, y=-2.45, z=1.15, o=0): return grip(k, .62, y, z, (.02, -.26, .97), (.0, -.97, -.26), o)
shut = P(.42, 8, 0, 0, 0, feet=stand(0, .95), R=door('R'), L=door('L', -2.4, 1.2), EyeL=(26, 0, 0), EyeR=(26, 0, 0)); peek = dict(shut, Body=(6, 0, 5), EyeL=(-6, 0, 0), EyeR=(-6, 0, 0))
flung = P(.12, -8, 0, 0, .55, R=grip('R', 2.7, -1.75, 1.7, (-.65, -.76, .05), (0, 0, 1), 34), L=grip('L', 2.7, -1.75, 1.6, (-.65, -.76, .05), (0, 0, 1), 34))
clip('CrabShutter', D, guard, (K(0, .75), shut), (K(1, .3), peek), (K(1, .6), dict(shut, Body=(9, 0, -5))), (K(1, .93), dict(shut, move=(0, .2, -.6), Body=(12, 0, 0))), (K(2, .10), flung), (K(2, .3), dict(flung, Body=(-5, 0, 0))), (K(2, .7), P(.15, 1, R=up_('R'), L=low('L'))), guard)
# Brood: four slow taps, the way you would knock on a door; what lives under the floor knows them.
D, K = beats('CrabBrood')
def knock(k, dn): a = grip(k, 1.7, -2.6, 1.70 * CLAW[k][2] + (.05 if dn else .75), (.12, -.72, -.70 if dn else -.35), (0, -.6, .75), 0, 0 if dn else 1); b = grip('L' if k == 'R' else 'R', 1.9, -2.4, 1.5, (.12, -.8, -.4), (0, -.5, .8), 0); return P(.40, 9 if dn else 5, 0, 4 if k == 'R' else -4, R=a if k == 'R' else b, L=a if k == 'L' else b)
clip('CrabBrood', D, guard, (K(0, .7), knock('L', False)), (K(1, .0), knock('L', True)), (K(1, .12), knock('L', False)), (K(1, .28), knock('R', True)), (K(1, .40), knock('R', False)), (K(1, .56), knock('L', True)), (K(1, .68), knock('L', False)), (K(1, .84), knock('R', True)), (K(1, .96), knock('R', False)), guard)

# ---- What is inside comes out: its half of the scene (seabishop.py has the other half, on the same clock) --------------------------
MOLT = 14.0; m = lambda s: s / MOLT
sag = P(.75, 3, 6, 0, 0, feet=stand(0, 1.05), R=low('R'), L=low('L'), EyeL=(30, 0, 14), EyeR=(28, 0, -12))
wreck = P(1.22, 2, 0, 0, 0, feet=sprawl, R=grip('R', 2.45, -2.4, 1.68, (.1, -.99, -.03), (.2, 0, 1), 16), L=grip('L', 2.5, -2.3, 1.66, (.1, -.99, -.03), (.2, 0, 1), 22), EyeL=(70, 0, 20), EyeR=(64, 0, -24), still=1)
def lids(p, a, b=None): return dict(p, ShellL=(0, a, 0), ShellR=(0, -(a if b is None else b), 0))
def shudder(p, t, sec):
    x = t * sec; a = 0 if x < .6 else 1.2 if x < 3.2 else 2.6 if x < 4.6 else .5 if x < 9.2 else 1.6 if x < 10.2 else 0; b = V(p['Body']); p['Body'] = tuple(b + V((a * sin(x * 41), a * sin(x * 53 + 1), a * .5 * sin(x * 37)))); ringing(1.4, 14, 1.2, .35)(p, t, sec)
clip('Molt', MOLT, guard, (m(.5), reel), (m(1.1), P(.35, -4, 7, 0, R=up_('R', 40), L=low('L'))), (m(1.8), P(.6, 8, -8, -4, R=low('R'), L=up_('L', 40), EyeL=(-20, 0, 0), EyeR=(-20, 0, 0))), (m(2.5), sag), (m(3.0), dict(sag, move=(0, 0, -1.0), Body=(-6, 0, 0))), (m(3.5), lids(dict(wreck, move=(0, 0, -1.18), Body=(-4, 0, 0), still=.4), 4)), (m(4.3), lids(dict(wreck, still=.8), 9)), (m(4.6), lids(wreck, 36, 44)), (m(5.0), lids(wreck, 58, 78)), (m(5.6), lids(wreck, 62, 86)), (m(9.6), lids(wreck, 62, 86)), (m(9.95), lids(dict(wreck, Body=(-7, 0, 0)), 62, 86)), (m(10.4), lids(dict(wreck, Body=(3, 0, 0)), 64, 88)), (m(11.9), lids(wreck, 64, 88)), (m(12.05), lids(dict(wreck, Body=(5, 0, 0), move=(0, 0, -1.30)), 66, 90)), (m(12.5), lids(wreck, 64, 88)), lids(wreck, 64, 88), also=shudder)
husk = lids(wreck, 64, 88); clip('Husk', 1, husk, husk)
# The empty shell, walked by water: loose, wrong, too fast.
hollow = lids(P(.35, 4, 6, 78, 0, feet=stand(78), R=grip('R', 2.4, -1.3, 1.5, (.1, -.9, -.3), open=30), L=grip('L', 2.3, -1.9, 1.2, (.2, -.9, -.4), open=34), EyeL=(70, 0, 20), EyeR=(64, 0, -24), still=1), 40, 52)
def flop(p, t, sec): a = sin(2 * pi * t); p['ShellL'] = (0, 40 + 16 * a, 0); p['ShellR'] = (0, -52 + 14 * a, 0)
clip('HuskWake', 1.3, husk, (.35, lids(P(1.1, -5, 5, 0, feet=sprawl, still=1), 58, 70)), (.7, lids(P(.2, -8, -8, 30, feet=stand(30), still=1), 30, 44)), hollow)
clip('HuskRun', .32, hollow, hollow, loop=True, also=lambda p, t, sec: (march(78, 2.1, .6, .12, .5, 9)(p, t, sec), flop(p, t, sec)))
clip('HuskFall', 1.5, hollow, (.25, lids(P(.9, 14, -14, 60, feet=stand(60, 1.15), still=1), 80, 95)), (.5, lids(dict(wreck, move=(0, 0, -1.34)), 50, 74)), (.7, lids(dict(wreck, move=(0, 0, -1.16)), 70, 92)), husk)
# It is never killed in this shape, but every creature must know how to die.
clip('Death', 3, guard, (.15, hurt), (.4, sag), (.7, dict(down, Body=(4, 9, 0))), dict(down, move=(0, 0, -1.34), Body=(3, 4, 0), still=1)); dead = dict(down, move=(0, 0, -1.34), Body=(3, 4, 0), still=1); clip('Dead', .2, dead, dead)


def ready(): return anatomy.clips, anatomy.loops
if __name__ == '__main__': strikes(name)
