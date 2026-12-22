# How a Relicback moves. It walks as its parent does, but it is small, quick and afraid, and it has a house to go into.
#   python3 acts.py            says whether each blow reaches as far as moves.json says it does
import sys, os
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(OWN, '..'))
import importlib.util
def _own(name): s = importlib.util.spec_from_file_location('relic_' + name, os.path.join(OWN, name + '.py')); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
frame = _own('frame')
from anatomy import *
import anatomy
anatomy.dry({k: v for k, v in frame.R.items() if not k.startswith(('Sway', 'Guard'))}); name = 'Relicback'
bones = anatomy.bones; legs = {n: tuple(V(q) for q in v) for n, v in frame.legs.items()}; CLAW = {k: (V(wr), M(m.tolist()), big, s) for k, (wr, m, big, s) in frame.CLAW.items()}
ORDER = ('0L', '1R', '2L', '3R', '0R', '1L', '2R', '3L'); WALKERS = [n for n in legs if n[0] != '3']
def ankle(hip, foot, l):
    out = V((foot.x - hip.x, foot.y - hip.y, 0)); out = out.normalized() if out.length > 1e-4 else V((1, 0, 0)); d = (out * .30 + V((0, 0, -1))).normalized()
    return foot - d * l, out


def leg(b, name, l):
    n = name[3:]; f = V(b.pose.get('feet', {}).get(n, tuple(legs[n][3]))); k = l['bones']; _, h = b.base(k[0]); an, out = ankle(h, f, length(k[2]))
    if b.pose.get('pack'):
        # Folded up under the cup, where nobody sees how.
        s_ = 1 if n[1] == 'L' else -1; e = .10 * (int(n[0]) - 1.4); b.aim(k[0], V((-.95 * s_, e, .52))); b.aim(k[1], V((.90 * s_, -e, -.55))); b.aim(k[2], V((-.96 * s_, e, -.12))); return
    if b.pose.get('tight'): an = f + V((0, 0, length(k[2]) * .8)) * (1 - b.pose['tight']) + (out * .5 + V((0, .4, .25))) * b.pose['tight']
    kn = bend(h, an, length(k[0]), length(k[1]), UP + out * .25); b.aim(k[0], kn - h); b.aim(k[1], an - b.tip(k[0])); b.aim(k[2], f - b.tip(k[1]))


def claw(b, name, l):
    k = l['side']; c = b.pose.get('claw' + k, {}); wr, M3, big, s = CLAW[k]; rel = c.get('rel', 1); at = V(c.get('at', tuple(wr))); at = b.point('Body', at) * rel + at * (1 - rel); d, up = V(c.get('dir', tuple(M3.col[1]))), V(c.get('up', tuple(M3.col[2]))); q = b.turn['Body'].slerp(Q((1, 0, 0, 0)), 1 - rel); d, up = (q @ d).normalized(), q @ up; up = (up - d * up.dot(d)).normalized()
    for _ in range(0 if c.get('under') else 40):
        side_ = d.cross(up); low = min((at + (side_ * x + d * y + up * z) * big).z for x, y, z in ((0, 2.5, 0), (0, 1.5, -.62), (0, .8, -.62), (0, 2.1, .42), (.4, .8, 0), (-.4, .8, 0)))
        if low > .02: break
        if d.z < -.02: d = V((d.x, d.y, d.z + .05)).normalized()
        else: at = at + V((0, 0, .04))
        up = (up - d * up.dot(d)).normalized()
    A, F, P_ = l['bones']; _, h = b.base(A); el = bend(h, at, length(A), length(F), b.turn['Body'] @ V((s * 1.0, .15, .55))); b.aim(A, el - h); b.aim(F, at - b.tip(A)); b.force(P_, M((d.cross(up), d, up)).transposed().to_quaternion() @ M3.to_quaternion().inverted()); b.set('Finger' + k, Q(M3.col[0], radians(c.get('open', 14))))


def life(p, t, sec, at, loop):
    # Quicker than its parent: feelers that never rest, eyes that look two ways, jaws like a man counting under his breath.
    w = lambda hz, ph=0: sin(2 * pi * (max(1, round(sec * hz)) if loop else sec * hz) * t + ph); live = 1 - p.get('still', 0); lag = .07 / sec; o = at(t - lag) if loop or t > lag else at(0); d = V(p.get('Body', (0, 0, 0))) - V(o.get('Body', (0, 0, 0)))
    for s, k in ((-1, 'R'), (1, 'L')):
        e = V(p.get('Eye' + k, (0, 0, 0))); p['Eye' + k] = tuple(e + V((5 * w(.9, s) - d.x * .5, 6 * w(.6, 1 + s), 0)) * live); m = V(p.get('Maw' + k, (0, 0, 0))); p['Maw' + k] = tuple(m + V((3 * w(4, s), s * (2 + 5 * w(3, s)), 0)) * live)
        for i in range(3): f = V(p.get(f'Feeler{i}{k}', (0, 0, 0))); p[f'Feeler{i}{k}'] = tuple(f + V((-d.x * .45 + (5 + 4 * i) * w(.9 + .3 * i, i + s), d.y * .3, -d.z * .55 + (7 + 4 * i) * w(.7 + .2 * i, 2 * i - s))) * live)


def cup(b, name, l):
    # The vessel rides on the back; when it is let down it goes where it is told: 'cup' is (how far, x, y, z of its lip, how it leans).
    b.set('Vessel', euler(b.pose.get('Vessel', (0, 0, 0)))); c = b.pose.get('cup')
    if not c or c[0] <= 0: return
    w = min(1, c[0]); stand_ = V((0, 0, 1)); q = Q((1, 0, 0), radians(c[4])) @ (bones['Vessel'][1] - bones['Vessel'][0]).normalized().rotation_difference(stand_); b.force('Vessel', b.turn['Vessel'].slerp(q, w)); b.at['Vessel'] = b.at['Vessel'].lerp(V(c[1:4]), w)


limbs = {'leg' + n: dict(bones=['Thigh' + n, 'Shin' + n, 'Toe' + n], solve=leg) for n in legs}
limbs.update({'claw' + k: dict(bones=['Arm' + k, 'Fore' + k, 'Palm' + k], side=k, solve=claw) for k in 'RL'}); limbs['cup'] = dict(bones=['Vessel'], solve=cup); living(limbs, life)
def stand(yaw=0, wide=1, **by):
    out = {}; c, s = cos(radians(yaw)), sin(radians(yaw))
    for n in legs: f = legs[n][3]; x, y = f.x * wide, f.y * wide; d = by.get('f' + n, (0, 0, 0)); out[n] = (x * c - y * s + d[0], x * s + y * c + d[1], d[2])
    return out
def grip(k, x, y, z, d, up=(0, 0, 1), open=14, rel=1): s = -1 if k == 'R' else 1; return dict(at=(s * x, y, z), dir=(-s * d[0], d[1], d[2]), up=(-s * up[0], up[1], up[2]), open=open, rel=rel)
def P(dip=0, pitch=0, roll=0, yaw=0, fwd=0, side=0, feet=None, R=None, L=None, house=(0, 0, 0), **k):
    p = {'move': (side, -fwd, -dip), 'Body': (pitch, roll, yaw), 'feet': feet or stand(), 'clawR': R or grip('R', 1.12, -1.80, 1.00, (.46, -.86, -.02), (0, -.1, 1), 16), 'clawL': L or grip('L', 1.14, -1.74, 1.02, (.46, -.86, -.04), (0, -.1, 1), 14), 'Vessel': house}; p.update(k); return p
def up_(k, o=26): return grip(k, 1.30, -1.35, 1.62, (.30, -.80, .52), (0, -.5, 1), o)
def low(k, o=10): return grip(k, 1.0, -1.9, .72, (.5, -.85, -.10), (0, -.1, 1), o)
guard = P(.10, 4, R=grip('R', 1.02, -1.72, 1.26, (.60, -.78, .16), (0, -.2, 1), 30), L=grip('L', 1.18, -1.62, 1.18, (.46, -.88, .12), (0, -.2, 1), 24), EyeL=(-8, 0, 0), EyeR=(-8, 0, 0))
def march(yaw, step, high, bob=.05, duty=.6, rock=3, wide=1, speed=1):
    def go(p, t, sec):
        c, s = cos(radians(yaw)), sin(radians(yaw)); feet = {}
        for i, n in enumerate(ORDER):
            ph = (t * speed + (0 if i < 4 else .5) + .045 * (i % 4)) % 1; f = legs[n][3]; x, y = f.x * wide, f.y * wide; x, y = x * c - y * s, x * s + y * c
            if ph < duty: feet[n] = (x, y + step * (ph / duty - .5), 0)
            else: q = (ph - duty) / (1 - duty); e = q * q * (3 - 2 * q); feet[n] = (x, y + step * (.5 - e), high * sin(pi * q) ** .8)
        p['feet'] = feet; b = V(p['Body']); p['Body'] = tuple(b + V((rock * .5 * sin(4 * pi * t * speed), rock * sin(2 * pi * t * speed), 0))); m = V(p['move']); p['move'] = (m.x, m.y, m.z - bob * abs(sin(2 * pi * t * speed)))
        # What it carries lags behind every step.
        h = V(p.get('Vessel', (0, 0, 0))); p['Vessel'] = tuple(h + V((rock * .7 * sin(4 * pi * t * speed - 1.1), rock * .9 * sin(2 * pi * t * speed - .9), 0)))
    return go


clip('Idle', 2.4, P(), (.18, P(.03, 2, 0, 5, R=grip('R', .55, -1.62, .98, (.30, -.90, .22), open=6))), (.30, P(.05, 5, 0, 3, R=grip('R', .32, -1.40, .92, (.20, -.50, .75), open=0))), (.42, P(.02, 1, 0, 0, L=grip('L', .45, -1.55, .95, (.30, -.85, .25), open=4))), (.52, P(.05, 5, 0, -3, L=grip('L', .28, -1.36, .92, (.20, -.50, .75), open=0))), (.70, P(-.04, -3, 0, -7)), P(), loop=True)
clip('Alert', .7, P(), (.22, P(-.26, -14, R=up_('R', 40), L=up_('L', 36), EyeL=(-24, 0, 0), EyeR=(-24, 0, 0))), (.6, P(-.22, -12, 0, 4, R=up_('R', 30), L=up_('L', 40), EyeL=(-18, 0, 0), EyeR=(-18, 0, 0))), guard)
clip('Guard', 1.4, guard, P(.15, 5, 2, 4, R=grip('R', 1.0, -1.66, 1.36, (.58, -.78, .22), (0, -.2, 1), 38), L=grip('L', 1.12, -1.70, 1.10, (.48, -.87, .06), (0, -.2, 1), 14)), P(.11, 4, -2, -4, R=grip('R', 1.0, -1.78, 1.20, (.62, -.77, .12), (0, -.2, 1), 20), L=grip('L', 1.20, -1.54, 1.26, (.42, -.88, .16), (0, -.2, 1), 34)), guard, loop=True)
for label, s in (('TurnLeft', 1), ('TurnRight', -1)):
    def turning(p, t, sec, s=s):
        feet = {}
        for i, n in enumerate(ORDER): ph = (t + (0 if i < 4 else .5)) % 1; f = legs[n][3]; a = radians(s * 24 * ((.5 - ph / .6) if ph < .6 else ((ph - .6) / .4 - .5))); feet[n] = (f.x * cos(a) - f.y * sin(a), f.x * sin(a) + f.y * cos(a), 0 if ph < .6 else .26 * sin(pi * (ph - .6) / .4))
        p['feet'] = feet
    clip(label, .5, guard, P(.14, 4, s * 4, s * 8, R=guard['clawR'], L=guard['clawL']), guard, loop=True, also=turning)
walk = P(.12, 3, 0, 24, R=grip('R', 1.0, -1.70, 1.10, (.52, -.84, .15), (0, -.2, 1), 16), L=grip('L', 1.1, -1.66, .98, (.36, -.92, .05), (0, -.2, 1), 14))
run = P(.20, 5, -5, 52, R=grip('R', 1.16, -1.30, 1.34, (.40, -.80, .42), (0, -.5, 1), 30), L=grip('L', 1.06, -1.66, .96, (.35, -.9, -.05), (0, -.2, 1), 10), EyeL=(14, 0, 0), EyeR=(14, 0, 0))
clip('Start', .26, P(), P(.18, 6, 0, 12, R=up_('R'), L=low('L')), dict(walk, feet=stand(24)))
clip('Stop', .3, dict(walk, feet=stand(24)), P(.24, -5, -6, 10, feet=stand(8), R=low('R'), L=up_('L'), house=(-6, 0, 0)), guard)
clip('Walk', .60, walk, walk, loop=True, also=march(24, .92, .28))
clip('Run', .30, run, run, loop=True, also=march(52, 1.25, .36, .08, .55, 5))
hurt = P(.28, -13, 7, -10, -.35, R=grip('R', 1.5, -1.0, 1.0, (.1, -.9, .3), open=34), L=grip('L', 1.5, -.95, 1.0, (.2, -.9, .2), open=30), EyeL=(-34, 0, 0), EyeR=(-34, 0, 0), house=(8, 4, 0)); reel = P(.44, -18, -13, 18, -.7, R=grip('R', 1.8, -.5, 1.1, (-.3, -.9, .1), open=36), L=grip('L', 1.7, -.5, 1.1, (-.2, -.9, -.1), open=32), EyeL=(-48, 0, 12), EyeR=(-48, 0, -12), house=(14, -8, 0))
clip('Flinch', .36, guard, (.25, hurt), guard); clip('HeavyHit', .7, guard, (.18, hurt), (.42, reel), guard)
daze = P(.52, 10, 6, 6, 0, R=grip('R', 1.4, -1.5, .62, (.3, -.93, -.2), open=20), L=grip('L', 1.5, -1.4, .62, (.2, -.95, -.2), open=18), EyeL=(40, 0, 24), EyeR=(34, 0, -18), house=(6, 6, 0))
clip('Parried', .55, P(.1, 3, 0, 14, .3, R=grip('R', .6, -1.9, .95, (-.1, -1, -.05), open=0)), (.3, P(.2, -18, 10, -30, -.45, R=grip('R', 1.7, -.4, 1.6, (-.6, -.5, .6), open=42), EyeL=(-36, 0, 0), EyeR=(-36, 0, 0))), daze)
clip('Stunned', 1.4, daze, P(.58, 13, -7, -5, R=grip('R', 1.45, -1.4, .55, (.25, -.94, -.22), open=12), L=grip('L', 1.4, -1.5, .66, (.3, -.93, -.15), open=26), EyeL=(24, 0, -26), EyeR=(44, 0, 20), house=(-3, -7, 0)), daze, loop=True)
clip('Recover', .6, daze, (.45, P(.2, -7, -2, 0, R=up_('R', 10), L=low('L'))), guard)

# ---- Under the vessel. It drops, pulls the cup down over itself and is a gilt cup standing on its lip; now and then the lip lifts a finger's
# width and an eye looks out from under it. ----
# (The rest of it is under the floor: nothing that size fits a cup, and nobody can see that it does not.)
packed = dict(pack=1, still=1, R=dict(grip('R', .7, -1.2, 1.0, (.9, -.4, 0), open=0), under=1), L=dict(grip('L', .7, -1.2, 1.0, (.9, -.4, 0), open=0), under=1), Feeler0L=(60, 0, 0), Feeler0R=(60, 0, 0))
shut = P(3.0, 0, 0, 0, -.40, cup=(1, 0, 0, .015, 0), **packed); peep = dict(shut, cup=(1, .02, .05, .20, 9), move=(0, .36, -2.03))
clip('Hide', 4.0, shut, (.46, shut), (.52, peep), (.56, dict(peep, EyeR=(0, 0, 18), EyeL=(4, 0, 24))), (.62, dict(peep, EyeR=(4, 0, -26), EyeL=(0, 0, -16))), (.67, shut), shut, loop=True)

# ---- Its blows ---------------------------------------------------------------------------------------------------------------
D, K = beats('RelicPinch')
back = P(.20, -7, -4, -30, -.20, feet=stand(-8), R=grip('R', 1.6, -.70, 1.42, (.05, -.92, .4), (0, -.4, 1), 44), L=grip('L', .9, -1.8, 1.1, (.7, -.7, .1), open=8), EyeL=(-14, 0, 0), EyeR=(-14, 0, 0))
stab = P(.22, 9, 3, 22, 1.0, feet=stand(6, f0R=(0, -.5, 0), f0L=(0, -.4, 0), f1L=(0, -.4, 0), f1R=(0, -.4, 0)), R=grip('R', .22, -1.95, .92, (-.02, -1, .02), (0, -.05, 1), 38), L=grip('L', 1.5, -1.0, 1.0, (.2, -.95, 0), open=18), house=(-6, 0, 0))
clip('RelicPinch', D, guard, (K(0, .5), back), (K(0, .84), dict(back, Body=(-9, -5, -34))), (K(1, .2), stab), (K(1, 1), dict(stab, clawR=grip('R', .18, -2.02, .90, (-.02, -1, 0), (0, -.05, 1), 0))), (K(2, .3), dict(stab, clawR=grip('R', .4, -1.8, .95, (-.02, -1, -.02), (0, -.05, 1), 3), Body=(5, 2, 14))), guard)
# Rush: head down behind the lip of its cup, and straight at your shins with the whole weight of it.
D, K = beats('RelicRush')
crouch = P(.34, 12, 0, 0, -.30, feet=stand(0, .94), R=grip('R', .8, -1.3, .9, (.74, -.62, .1), (0, -.3, 1), 2), L=grip('L', .8, -1.3, .9, (.74, -.62, .1), (0, -.3, 1), 2), EyeL=(44, 0, 0), EyeR=(44, 0, 0), house=(10, 0, 0))
ram = dict(crouch, move=(0, -.6, -.30), Body=(20, 0, 0), Vessel=(16, 0, 0)); g0, g1 = K(0, .86), K(1, 1); gallop = march(0, 1.5, .34, .05, .5, 4)
def rush(p, t, sec):
    if g0 <= t <= g1 + .06:
        f0 = p['feet']; q = dict(p); x = (t - g0) * sec / .20; gallop(q, x % 1, .20); e = max(0, min(1, (t - g0) * sec / .08, (g1 + .06 - t) * sec / .08)); p['feet'] = {n: tuple(V(f0[n]).lerp(V(q['feet'][n]), e)) for n in f0}; p['Body'] = q['Body']
clip('RelicRush', D, guard, (K(0, .40), crouch), (K(0, .72), dict(crouch, move=(0, .55, -.42), Body=(15, 0, 0))), (K(0, .97), ram), (K(1, 1), ram), (K(2, .14), P(.30, -14, 7, 12, -.2, feet=stand(0, 1.08), R=up_('R', 34), L=up_('L', 30), house=(-16, 5, 0))), (K(2, .5), P(.16, 2, -3, -4)), guard, also=rush)

# ---- The end of one: over on its side, the cup rolls, the legs draw in. -----------------------------------------------------------
over = {n: (legs[n][3].x * .62, legs[n][3].y * .72, .16 + .10 * (int(n[0]) % 2)) for n in legs}
dead = P(.70, 24, 30, 8, .1, feet=over, tight=.4, R=grip('R', 1.2, -1.6, .70, (.35, -.92, -.1), open=26), L=grip('L', 1.4, -1.2, 1.4, (.1, -.9, .2), open=30), EyeL=(74, 0, 30), EyeR=(66, 0, -30), still=1)
clip('Death', 1.5, guard, (.12, hurt), (.32, dict(reel, Body=(-20, -26, 22))), (.52, P(.62, 6, 24, 10, 0, feet=stand(0, 1.05), R=grip('R', 1.6, -1.2, .7, (.1, -.98, 0), open=36), L=grip('L', 1.6, -1.0, 1.2, (.1, -.9, .3), open=34), EyeL=(50, 0, 30), EyeR=(44, 0, -30), house=(10, 14, 0), still=.4)), (.70, dict(dead, Body=(28, 36, 8))), (.82, dict(dead, Body=(22, 27, 8))), dead)
clip('Dead', .2, dead, dead)
anatomy.shrink(frame.S)


if __name__ == '__main__': strikes(name)
