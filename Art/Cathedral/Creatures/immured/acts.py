# How what was in the stone moves: on its hands as often as on its feet, the head always level and always on you, and quick, after so long.
#   python3 acts.py            says whether each blow reaches as far as moves.json says it does
import sys, os, pickle
OWN = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(OWN, '..'))
import importlib.util
_s = importlib.util.spec_from_file_location('immured_build', os.path.join(OWN, 'build.py')); build = importlib.util.module_from_spec(_s); _s.loader.exec_module(build); T_ = build.table()
from robed_acts import *
import robed_acts, anatomy
B = robed_acts.body(T_, 1.75 * build.SCALE); name = 'Immured'
from math import acos, degrees


# ---- Its head, and what it wears on it ------------------------------------------------------------------------------------------------
def gazing(p, t, sec, at=None, loop=False):
    # 'gaze': which way the face looks in the world (down, to its left shoulder, round), however the back under it is bent. The neck takes its share.
    g = p.pop('gaze', None)
    if g is None: return
    q = Q((1, 0, 0, 0))
    for k in ('Hips', 'Spine', 'Spine2', 'Chest'): q = q @ euler(p.get(k, (0, 0, 0)))
    d = q.inverted() @ euler(g); a = 2 * acos(min(1, abs(d.w))); d = Q((1, 0, 0, 0)).slerp(d, min(1, radians(128) / max(a, 1e-3))); n = Q((1, 0, 0, 0)).slerp(d, .46); r = n.inverted() @ d
    for k, w in (('Neck', n), ('Head', r)): e = w.to_euler('XYZ'); p[k] = tuple(degrees(x) for x in e)
def halo_(b, name, l):
    # In the right hand, for as long as it is carried there: the ring's rim in its palm, the ring flat to the ground or on edge ('held': how much, turned, tilted).
    h = b.pose.get('held'); k = 'Halo'; b.set(k, euler(b.pose.get(k, (0, 0, 0))))
    if not h or h[0] < .001: return
    w = min(1, h[0]); q = b.turn['HandR']; d, a, n = robed_acts.REST['R']; palm = b.point('HandR', B['HandR'][0] + (B['HandR'][1] - B['HandR'][0]) * .95 + n * .035 * K_()); turn = Q((0, 0, 1), radians(h[1])) @ Q((1, 0, 0), radians(h[2])); R = turn; rim = R @ V((0, 0, -.172 * K_())); goal = palm - rim; b.force(k, b.turn[k].slerp(R, w)); b.at[k] = b.at[k].lerp(goal, w)
def K_(): return robed_acts.K

anatomy.LIMBS['halo'] = dict(bones=['Halo'], solve=halo_); living(anatomy.LIMBS, gazing)

# ---- Hands ----------------------------------------------------------------------------------------------------------------------------------
sg = lambda S: 1 if S == 'L' else -1
def palm(S, x=.36, y=-.62, z=.075, out=.18, **k): s = sg(S); q = hand((s * x, y, z), (s * out, -.95, -.10), (-s * .97, -.1, .05), **{**dict(grip=(-24, 26, 18), free=1, pole=(1, -.3, 0), fan=13, thumb=4), **k}); q['slide'] = 1; return q      # on the floor, the fingers wide, up on their ends
def claw(S, x, y, z, dir=None, across=None, **k): s = sg(S); d = dir or (-.10, -.93, .20); a = across or (-.95, .1, .2); return hand((s * x, y, z), (s * d[0], d[1], d[2]), (s * a[0], a[1], a[2]), **{**dict(grip=(-4, 32, 38), free=1, pole=(1, .1, -.2), fan=12, claw=5, thumb=10), **k})
def feet(yl=.20, yr=-.26, wide=.16, hl=0, hr=30): return dict(fL=foot('L', wide, yl, 0, hl, 26), fR=foot('R', wide, yr, 0, hr, 28))
def low(dip=.49, fwd=.06, pitch=44, bow=40, gaze=(-6, 0, 0), jaw=12, **k): q = {**dict(R=palm('R'), L=palm('L'), splay=.8, **feet()), **k}; return P(dip + .03, fwd - .02, hips=(pitch + 24, q.pop('roll', 0), q.pop('yaw', 0)), bow=bow - 4, gaze=gaze, jaw=jaw, **q)      # so low that its shoulders are no higher than its hips

# ---- At rest, if it can be called that --------------------------------------------------------------------------------------------------------
def alive(p, t, sec):
    # Breath too quick for its size; the jaw never still; and now and then the head goes over all at once, like a bird's.
    a = 2 * pi * t; n = max(1, round(sec / .75)); c = V(p['Chest']); p['Chest'] = tuple(c + V((1.8 * sin(n * a), 0, 0))); m = V(p['move']); p['move'] = (m.x, m.y, m.z + .008 * K_() * sin(n * a)); p['Jaw'] = (p['Jaw'][0] + 2.5 * sin(n * a + 1) + 2 * sin(7 * a), 0, 0)
sniff = lambda r, y, x=-8: (x, r, y)
idle_ = low(R=palm('R', .34, -.60), L=claw('L', .30, -.86, .66), twist=-14, lean=5, gaze=sniff(10, 0))
clip('Idle', 3.6, idle_, (.18, dict(idle_, gaze=sniff(14, 6))), (.225, dict(idle_, gaze=sniff(-22, 14), handL=claw('L', .32, -.90, .72))), (.45, dict(idle_, gaze=sniff(-24, 22), handL=claw('L', .34, -.88, .76, grip=(6, 40, 44)))), (.50, dict(idle_, gaze=sniff(4, -20))), (.76, dict(idle_, gaze=sniff(0, -26), handL=claw('L', .28, -.84, .62))), (.82, dict(idle_, gaze=sniff(18, -4))), idle_, loop=True, also=alive)
guard = low(.46, .10, 42, 38, jaw=16, gaze=(-8, 4, 0), R=palm('R', .40, -.70), L=palm('L', .34, -.52), twist=-6)
clip('Guard', 1.6, guard, dict(low(.44, .07, 40, 40, jaw=22, gaze=(-10, -8, 3), R=palm('R', .40, -.70), L=palm('L', .34, -.52), twist=3, side=.05)), dict(low(.48, .12, 44, 36, jaw=14, gaze=(-6, 10, -4), R=palm('R', .40, -.70), L=palm('L', .34, -.52), twist=-8, side=-.04)), guard, loop=True, also=alive)

# ---- The way it goes ----------------------------------------------------------------------------------------------------------------------------
def scuttle(speed, sec_high, duties, phase, x=(.38, .16), y=(-.60, .06), bob=.03, sway=.03, yaw=7, roll=5, heel=30, sway_up=1):
    # Four limbs on one clock (phase: when each comes down: right hand, left hand, right foot, left foot); the back works under a head that does not move. duties: the share of a round for which a hand, and a foot, is down.
    hi = sec_high
    def go(p, t, sec):
        for (S, kind), ph0 in zip((('R', 'h'), ('L', 'h'), ('R', 'f'), ('L', 'f')), phase):
            ph = (t - ph0) % 1; duty = duties[kind == 'f']; step = speed * sec * duty / build.SCALE
            if ph < duty: u = ph / duty; along_, z, lift = step * (.5 - u), 0, max(0, (u - .74) / .26)
            else: u = (ph - duty) / (1 - duty); e = u * u * (3 - 2 * u); along_, z, lift = step * (e - .5), hi * sin(pi * u), (1 - u) * .8
            if kind == 'h':
                up = min(1, z / hi * 1.4 + lift * .5); g = (-26 + 34 * up, 30 + 10 * up, 34 + 8 * up); s = sg(S); q = palm(S, x[0], y[0] - along_, .075 + z + .05 * lift, grip=g, out=.18 - .1 * up); q['dir'] = (s * .16, -.95 + .35 * up, -.10 - .75 * up); q['fan'] = 13 - 6 * up; p['hand' + S] = q
            else: p['foot' + S] = foot(S, x[1], -y[1] + along_, z * .8, heel * lift - 10 * sin(pi * u) * (ph >= duty), 22)
        a = 2 * pi * t; m = V(p['move']); p['move'] = (m.x + sway * K_() * sin(a), m.y, m.z + bob * K_() * cos(2 * a + .5)); h = V(p['Hips']); p['Hips'] = tuple(h + V((2.5 * sin(2 * a), roll * sin(a), yaw * cos(a)))); c = V(p['Chest']); p['Chest'] = tuple(c + V((3 * cos(2 * a), -roll * 1.2 * sin(a), -yaw * 1.7 * cos(a)))); p['Jaw'] = (p['Jaw'][0] + 4 * sin(4 * a), 0, 0)
    return go
# Prowling: 1.89 m/s as it is drawn. Hunting: 4.16, and played a quarter faster than that.
creep = low(.45, .04, 43, 40, gaze=(-7, 6, 0), jaw=12); clip('Walk', .72, creep, dict(creep, gaze=(-7, -6, 0)), creep, loop=True, also=scuttle(1.89, .12, (.50, .58), (0, .5, .25, .75), y=(-.56, .06)))
rush = low(.40, .08, 46, 36, gaze=(-9, 0, 0), jaw=26); clip('Run', .40, rush, rush, loop=True, also=scuttle(4.16, .16, (.32, .36), (0, .46, .56, .10), y=(-.60, .0), bob=.055, sway=.02, yaw=9, roll=7, heel=46))
for label, s in (('TurnLeft', 1), ('TurnRight', -1)):
    def turning(p, t, sec, s=s):
        alive(p, t, sec)
        for i, (S, kind) in enumerate((('R', 'h'), ('L', 'f'), ('L', 'h'), ('R', 'f'))):
            ph = (t + .25 * i) % 1; a = s * 26 * ((.5 - ph / .72) if ph < .72 else ((ph - .72) / .28 - .5)); z = 0 if ph < .72 else .09 * sin(pi * (ph - .72) / .28); c, n = cos(radians(a)), sin(radians(a))
            if kind == 'h': q = dict(p['hand' + S]); x, y, _ = q['at']; q['at'] = (x * c - y * n, x * n + y * c, .05 * K_() + z * K_()); p['hand' + S] = q
            else: f = p['foot' + S]; p['foot' + S] = (f[0] * c - f[1] * n, f[0] * n + f[1] * c, z * K_(), f[3], f[4] + a)
    clip(label, .8, low(.46, .06, 43, 39, gaze=(-7, 0, s * 26), jaw=14), low(.46, .06, 43, 39, gaze=(-7, 0, s * 26), jaw=14), loop=True, also=turning)
spring_ = low(.52, -.02, 40, 46, gaze=(-10, 0, 0), jaw=20, R=palm('R', .36, -.50), L=palm('L', .36, -.52), **feet(.10, -.36, .17, 10, 44)); clip('Start', .3, guard, spring_, dict(rush, footL=foot('L', .16, .20), footR=foot('R', .16, -.34, 0, 40)))
skid = low(.50, -.06, 34, 40, gaze=(-12, 0, 0), jaw=20, R=palm('R', .44, -.84), L=palm('L', .42, -.80), **feet(.34, .20, .20, 0, 0)); clip('Stop', .4, dict(rush, footL=foot('L', .16, .30), footR=foot('R', .16, -.2, 0, 20)), skid, guard)

# ---- What it does to be noticed, and how it came out -------------------------------------------------------------------------------------------------
wide = dict(R=claw('R', .74, -.42, .96, (.45, -.80, -.10), (-.75, -.55, .3), pole=(.9, .5, -.1)), L=claw('L', .76, -.38, 1.06, (.45, -.80, .05), (-.75, -.55, .3), pole=(.9, .5, -.1)))
reared = P(.15, .04, hips=(8, 0, 0), bow=18, lean=-3, twist=6, gaze=(-26, 8, -4), jaw=30, splay=.35, fL=foot('L', .10, .22, 0, 0, 16), fR=foot('R', .12, -.18, 0, 10, 20), **wide)
def shrill(p, t, sec, a0=.30, a1=.86):
    k = max(0, min(1, (t - a0) / .08)) * max(0, min(1, (a1 - t) / .10)); a = 2 * pi * t * sec; h = p.get('gaze', (0, 0, 0)); p['gaze'] = (h[0] + 2.2 * k * sin(a * 17), h[1] + 3.2 * k * sin(a * 13 + 1), h[2] + 2 * k * sin(a * 11)); p['Jaw'] = (p['Jaw'][0] + 8 * k + 2.5 * k * sin(a * 21), 0, 0); c = V(p['Chest']); p['Chest'] = tuple(c + V((1.2 * k * sin(a * 15), 0, 0)))
back_ = P(.20, -.10, hips=(-4, 0, 0), bow=-14, gaze=(-58, 0, 6), jaw=20, splay=.4, fL=foot('L', .10, .20, 0, 0, 16), fR=foot('R', .12, -.20, 0, 12, 20), R=claw('R', .52, -.30, .80, (.2, -.6, -.6), (-.9, -.3, .2)), L=claw('L', .54, -.26, .86, (.2, -.6, -.6), (-.9, -.3, .2)))
clip('Alert', 1.5, guard, (.20, back_), (.32, dict(reared, move=(0, -.16 * K_(), -.17 * K_()))), (.84, dict(reared, move=(.01, -.13 * K_(), -.18 * K_()))), guard, also=shrill)
# Still inside. The stone has its arms shut over its breast to keep it in; an arm comes out between them, feels about in the air, and finds something to pull on.
crammed = P(.07, -.12, hips=(6, 0, 0), bow=22, gaze=(52, -6, 0), jaw=10, R=claw('R', -.10, -.13, 1.25, (.1, -.95, .1), (.9, .1, .2), grip=(30, 70, 60), pole=(.4, .5, -1)), L=claw('L', .16, -.06, .62, (.1, -.2, -1), (-.3, -.9, 0), grip=(10, 20, 20), pole=(.3, .6, -.4)), splay=.08, fL=foot('L', .02, -.10, 0, 0, 14), fR=foot('R', .02, -.13, 0, 0, 14)); struck_ = dict(crammed, handR=claw('R', .10, -.72, 1.34, (-.05, -.98, .16), (-.95, .1, .1), grip=(-20, 18, 24), fan=17, pole=(.6, .2, -1)))
clip('Breach', 1.2, crammed, (.07, struck_), (.16, dict(struck_, handR=claw('R', .11, -.69, 1.33, (-.05, -.98, .10), (-.95, .1, .1), grip=(20, 56, 50), pole=(.6, .2, -1)))), (.30, dict(struck_, handR=claw('R', .02, -.68, 1.46, (-.40, -.70, .60), (-.75, -.1, .6), grip=(-16, 24, 30), fan=16, pole=(.6, .2, -1)))), (.46, dict(struck_, handR=claw('R', .20, -.66, 1.18, (.30, -.80, -.45), (-.9, 0, .3), grip=(-10, 30, 36), fan=16, pole=(.6, .2, -1)))),
     (.62, dict(struck_, handR=claw('R', .06, -.62, 1.44, (-.50, -.60, .60), (-.70, 0, .7), grip=(-12, 26, 30), fan=14, pole=(.7, .2, -1)))), (.76, dict(struck_, handR=claw('R', .03, -.42, 1.42, (-.80, -.20, .50), (-.30, .2, .9), grip=(24, 60, 54), pole=(.8, .2, -1)))), (.90, dict(struck_, handR=claw('R', .04, -.39, 1.39, (-.80, -.15, .50), (-.30, .2, .9), grip=(30, 66, 58), pole=(.8, .2, -1)))), dict(struck_, handR=claw('R', .04, -.41, 1.41, (-.80, -.20, .50), (-.30, .2, .9), grip=(28, 64, 56), pole=(.8, .2, -1))))
# The upper half of the statue is gone in one frame, and it stands to its waist in what is left. It finds that its arms open. Then it comes out over the front of it, and down.
# TRAVEL: how far it has come from where it stood (metres, forward), which the game moves it by; the clip leaves it out.
TRAVEL = (.42, .84, 1.25)      # from, to (shares of the clip), metres
def travelled(t): u = max(0, min(1, (t - TRAVEL[0]) / (TRAVEL[1] - TRAVEL[0]))); return TRAVEL[2] * u * u * (3 - 2 * u)
def ahead(p, d):
    q = dict(p); m = q['move']; q['move'] = (m[0], m[1] - d, m[2])
    for S in 'LR':
        h = dict(q['hand' + S]); h['at'] = (h['at'][0], h['at'][1] - d, h['at'][2]); q['hand' + S] = h; f = q['foot' + S]; q['foot' + S] = (f[0], f[1] - d, *f[2:])
    return q
def comes(p, t, sec):
    k = max(0, min(1, (t - .05) / .03)) * max(0, min(1, (.40 - t) / .06)); a = 2 * pi * t * sec; h = p.get('gaze', (0, 0, 0)); p['gaze'] = (h[0] + 2.4 * k * sin(a * 17), h[1] + 3.6 * k * sin(a * 13 + 1), h[2] + 2.4 * k * sin(a * 11)); p['Jaw'] = (p['Jaw'][0] + 6 * k + 2.5 * k * sin(a * 21), 0, 0); c = V(p['Chest']); p['Chest'] = tuple(c + V((1.6 * k * sin(a * 15), 1.0 * k * sin(a * 9), 1.4 * k * sin(a * 12)))); d = -travelled(t)
    m = p['move']; p['move'] = (m[0], m[1] - d, m[2])
    for S in 'LR': h = dict(p['hand' + S]); h['at'] = (h['at'][0], h['at'][1] - d, h['at'][2]); p['hand' + S] = h; f = p['foot' + S]; p['foot' + S] = (f[0], f[1] - d, *f[2:])
bent_ = dict(struck_, handR=claw('R', .04, -.40, 1.40, (-.80, -.20, .50), (-.30, .2, .9), grip=(28, 64, 56), pole=(.8, .2, -1)))
burst_ = P(.02, -.10, hips=(-6, 0, 0), bow=-18, gaze=(-40, 0, 0), jaw=34, R=claw('R', .72, -.24, 1.46, (.7, -.5, .4), (-.5, -.6, .6), fan=16), L=claw('L', .72, -.18, 1.52, (.7, -.5, .4), (-.5, -.6, .6), fan=16), splay=.08, fL=foot('L', .02, -.10, 0, 0, 14), fR=foot('R', .02, -.13, 0, 0, 14)); burst2 = dict(burst_, Chest=(4, 6, 16), gaze=(-34, 16, 6), handR=claw('R', .66, -.40, 1.36, (.6, -.7, .2), (-.6, -.5, .5)), handL=claw('L', .76, -.02, 1.44, (.7, -.3, .5), (-.4, -.7, .6)))
rim = lambda S, x=.23, y=-.33, z=.66: claw(S, x, y, z, (.10, -.60, -.75), (-.97, -.1, .1), grip=(34, 50, 36), pole=(1, .3, .5), claw=0)
grips = P(.05, -.06, hips=(34, 0, 0), bow=46, gaze=(2, 8, 0), jaw=22, splay=.08, R=rim('R'), L=rim('L'), fL=foot('L', .02, -.10, 0, 6, 14), fR=foot('R', .02, -.13, 0, 16, 14)); hauls = P(-.02, .20, hips=(52, 8, 0), bow=40, gaze=(-4, 4, 0), jaw=28, splay=.9, R=rim('R'), L=rim('L', .24, -.34, .68), fL=foot('L', .16, .34, .50, 10, 30), fR=foot('R', .02, .02, .06, 40)); over = P(.10, .56, hips=(74, 10, 0), bow=30, gaze=(-2, -4, 0), jaw=26, splay=.9, R=palm('R', .34, -1.18), L=palm('L', .38, -1.02, .22), fL=foot('L', .18, .36, .48, 24, 30), fR=foot('R', .14, .20, .60, 50, 20))
D1 = TRAVEL[2]; lands_ = ahead(low(.52, .10, 46, 42, gaze=(6, 4, 0), jaw=16, R=palm('R', .40, -.72), L=palm('L', .42, -.66), fL=foot('L', .18, .04, .10, 30, 26), fR=foot('R', .18, -.46, .44, 60, 26)), D1); slam_ = ahead(low(.58, .12, 48, 46, gaze=(16, 8, 0), jaw=8, R=palm('R', .42, -.76), L=palm('L', .44, -.70), **feet(.16, -.26)), D1)
clip('Emerge', 2.7, bent_, (.035, dict(bent_, gaze=(24, 0, 0))), (.085, burst_), (.20, burst2), (.30, dict(burst_, gaze=(-46, -14, -5), Chest=(0, -5, -14))), (.36, dict(burst_, gaze=(-20, 0, 0))), (.45, grips), (.57, hauls), (.67, over), (.76, lands_), (.81, slam_), (.88, dict(slam_, gaze=(20, -4, 0))), (.915, ahead(dict(guard, gaze=(-10, 24, 0)), D1)), (.95, ahead(dict(guard, gaze=(-8, 16, 0)), D1)), ahead(guard, D1), also=comes)

# ---- Hurt -------------------------------------------------------------------------------------------------------------------------------------------------
jolt = low(.50, -.06, 36, 42, gaze=(6, 22, 18), jaw=30, lean=8, twist=10, R=palm('R', .42, -.62), L=claw('L', .26, -.44, .54, grip=(20, 50, 50))); clip('Flinch', .31, guard, (.30, jolt), guard)
flung = P(.34, -.26, hips=(6, -10, 0), bow=-10, lean=-14, twist=-20, gaze=(-34, -24, -20), jaw=36, splay=.5, R=claw('R', .72, .10, .66, (.6, -.2, -.6), (-.6, -.5, .4)), L=claw('L', .50, -.60, 1.36, (.2, -.6, .7), (-.8, -.4, .3)), fL=foot('L', .12, .20, .05, 6), fR=foot('R', .16, -.46, 0, 24)); clip('HeavyHit', .6, guard, (.14, jolt), (.42, flung), (.74, low(.54, -.12, 40, 44, gaze=(4, 10, 0), jaw=20)), guard)
sagged = low(.62, .02, 50, 50, lean=8, gaze=(34, 18, -8), jaw=6, R=palm('R', .40, -.66), L=palm('L', .30, -.44, grip=(-6, 40, 44)), **feet(.26, -.30, .20, 0, 40)); clip('Parried', .34, dict(guard, handR=claw('R', .20, -.96, .80)), (.35, flung), sagged)
clip('Stunned', 2.0, sagged, dict(sagged, gaze=(38, 10, 4), Chest=(26, 2, 0)), sagged, loop=True, also=alive); clip('Recover', .5, sagged, (.5, low(.52, .02, 46, 44, gaze=(10, -14, 0), jaw=20)), guard)

# ---- Its blows ----------------------------------------------------------------------------------------------------------------------------------------------
D, T = beats('ImmuredRake')
drawn = P(.40, -.04, hips=(30, 0, -8), bow=26, lean=6, twist=-30, gaze=(-8, 14, 0), jaw=22, splay=.7, R=claw('R', .74, -.02, 1.10, (.30, -.55, .75), (-.7, -.6, .3), grip=(-14, 34, 40), pole=(1, .6, .2)), L=palm('L', .34, -.66), **feet(.26, -.30))
raked = P(.42, .24, hips=(40, 0, 10), bow=34, lean=-4, twist=30, gaze=(-6, -10, 0), jaw=34, splay=.7, R=claw('R', -.34, -1.16, .62, (-.80, -.58, -.15), (-.35, .5, .75), grip=(10, 44, 48), pole=(1, -.4, .3)), L=palm('L', .40, -.60), **feet(.34, -.34, hr=42)); mid_ = P(.40, .20, hips=(36, 0, 2), bow=30, twist=2, gaze=(-7, 0, 0), jaw=34, splay=.7, R=claw('R', .26, -1.24, .98, (.0, -.98, .10), (-.8, .2, .55), grip=(-10, 28, 34), pole=(1, .1, .3)), L=palm('L', .37, -.62), **feet(.34, -.34, hr=38))
clip('ImmuredRake', D, guard, (T(0, .62), drawn), (T(0, .94), dict(drawn, Chest=tuple(V(drawn['Chest']) + V((2, 0, -4))))), (T(1, .45), mid_), (T(1, 1), raked), (T(2, .25), dict(raked, gaze=(-8, 6, 0))), guard)
D, T = beats('ImmuredRend')
tower = P(.04, -.08, hips=(-4, 0, 0), bow=-16, gaze=(14, 0, 0), jaw=34, splay=.3, R=claw('R', .30, .06, 2.02, (.10, .25, .95), (-.95, -.2, .1), grip=(-10, 36, 42), pole=(1, .3, .3)), L=claw('L', .30, .06, 2.02, (.10, .25, .95), (-.95, -.2, .1), grip=(-10, 36, 42), pole=(1, .3, .3)), fL=foot('L', .10, .24), fR=foot('R', .12, -.20, 0, 8)); over_ = P(.16, .24, hips=(20, 0, 0), bow=24, gaze=(0, 0, 0), jaw=38, splay=.4, R=claw('R', .24, -.98, 1.34, (.0, -.90, -.10), (-.95, 0, .2), pole=(1, .2, .3)), L=claw('L', .24, -.98, 1.34, (.0, -.90, -.10), (-.95, 0, .2), pole=(1, .2, .3)), fL=foot('L', .10, .44), fR=foot('R', .12, -.22, 0, 26))
rent = P(.44, .30, hips=(44, 0, 0), bow=40, gaze=(-2, 0, 0), jaw=26, splay=.7, R=claw('R', .22, -1.18, .16, (.05, -.80, -.60), (-.95, 0, .2), grip=(12, 44, 48), pole=(1, .1, .4)), L=claw('L', .22, -1.18, .16, (.05, -.80, -.60), (-.95, 0, .2), grip=(12, 44, 48), pole=(1, .1, .4)), fL=foot('L', .14, .44), fR=foot('R', .16, -.24, 0, 40))
clip('ImmuredRend', D, guard, (T(0, .60), tower), (T(0, .92), dict(tower, move=(0, .10 * K_(), -.02 * K_()))), (T(1, .5), over_), (T(1, 1), rent), (T(2, .35), dict(rent, gaze=(-4, 12, 0))), (T(2, .72), low(.48, .14, 44, 40, gaze=(-7, -4, 0), jaw=18, R=palm('R', .36, -.76), L=palm('L', .34, -.66))), guard)
D, T = beats('ImmuredPounce')
coiled = low(.60, -.16, 38, 52, gaze=(-12, 0, 0), jaw=10, R=palm('R', .30, -.46), L=palm('L', .30, -.44), **feet(-.06, -.14, .20, 34, 38)); off_ = P(.26, .20, hips=(34, 0, 0), bow=16, gaze=(-10, 0, 0), jaw=34, splay=.3, R=claw('R', .32, -1.02, 1.12, (.05, -.90, .40), (-.95, .1, .2), grip=(-16, 26, 30)), L=claw('L', .32, -1.02, 1.12, (.05, -.90, .40), (-.95, .1, .2), grip=(-16, 26, 30)), fL=foot('L', .10, -.36, .02, 52), fR=foot('R', .12, -.44, .03, 54))
flying = P(.06, .24, hips=(56, 0, 0), bow=10, gaze=(-8, 0, 0), jaw=40, splay=.2, R=claw('R', .30, -1.18, 1.10, (.0, -.96, .10), (-.95, .1, .2), grip=(-18, 30, 36)), L=claw('L', .30, -1.18, 1.10, (.0, -.96, .10), (-.95, .1, .2), grip=(-18, 30, 36)), fL=foot('L', .06, -.62, .46, 60), fR=foot('R', .08, -.70, .40, 62)); lands = low(.50, .20, 48, 34, gaze=(-4, 0, 0), jaw=30, R=palm('R', .30, -.98), L=palm('L', .30, -.96), fL=foot('L', .16, -.20, .10, 30), fR=foot('R', .18, -.34, .06, 40))
clip('ImmuredPounce', D, guard, (T(0, .50), coiled), (T(0, .88), dict(coiled, move=(0, .20 * K_(), -.62 * K_()))), (T(1, .10), off_), (T(1, .48), flying), (T(1, 1), lands), (T(2, .22), low(.58, .12, 46, 46, gaze=(2, 0, 0), jaw=16, R=palm('R', .34, -.88), L=palm('L', .34, -.84), **feet(.10, -.10, .22, 10, 20))), guard)
D, T = beats('ImmuredHalo')
# It takes hold of the ring behind its own head, and it does not come easily.
grab = P(.26, .0, hips=(14, 0, 0), bow=24, twist=-10, gaze=(22, 16, 0), jaw=20, splay=.5, R=claw('R', .10, .10, 1.62, (-.30, .50, .75), (-.9, -.4, .1), grip=(30, 50, 40), pole=(1, .3, .4)), L=claw('L', .44, -.60, .70), fL=foot('L', .14, .20), fR=foot('R', .16, -.24, 0, 12)); wrench = dict(grab, gaze=(-30, -22, 0), Chest=(4, 0, -12), Jaw=(36, 0, 0))
cocked = P(.22, -.06, hips=(10, 0, -14), bow=14, twist=-46, gaze=(-8, 4, 0), jaw=26, splay=.5, held=(1, 0, 78), R=claw('R', .72, .30, 1.16, (.60, .30, .10), (.0, -.1, 1), grip=(34, 56, 40), pole=(1, .5, .1)), L=claw('L', .40, -.72, .96), fL=foot('L', .12, .30), fR=foot('R', .16, -.30, 0, 14)); hurled = P(.24, .20, hips=(22, 0, 14), bow=24, twist=40, gaze=(-8, 0, 0), jaw=36, splay=.5, held=(1, 60, 82), R=claw('R', -.10, -1.10, 1.06, (-.40, -.90, .05), (.0, -.1, 1), grip=(6, 20, 20), pole=(1, .0, .2)), L=claw('L', .56, -.20, .74), fL=foot('L', .14, .36), fR=foot('R', .16, -.26, 0, 34))
clip('ImmuredHalo', D, dict(guard, held=(0, 0, 78)), (T(0, .30), dict(grab, held=(0, 0, 78))), (T(0, .44), dict(wrench, held=(0, 0, 78))), (T(0, .52), dict(grab, held=(.0, 0, 78))), (T(0, .60), dict(wrench, held=(.6, 0, 78))), (T(0, .82), cocked), (T(0, .97), cocked), (T(1, .8), hurled), (T(2, .25), dict(hurled, held=(0, 60, 82))), dict(guard, held=(0, 60, 82)))
# ---- And the end of it ---------------------------------------------------------------------------------------------------------------------------------------
clutch = P(.22, -.10, hips=(4, 0, 0), bow=20, gaze=(-40, 14, 0), jaw=36, splay=.4, R=claw('R', .06, -.30, 1.06, (-.80, -.40, .3), (-.2, -.5, .8), grip=(20, 50, 50)), L=claw('L', .06, -.32, 1.16, (-.80, -.40, .3), (-.2, -.5, .8), grip=(20, 50, 50)), fL=foot('L', .10, .16), fR=foot('R', .12, -.24, 0, 12)); knees = dict(clutch, move=(0, .06 * K_(), -.50 * K_()), gaze=(20, -10, 0), Jaw=(18, 0, 0), footL=foot('L', .16, -.10, 0, 44), footR=foot('R', .16, -.30, 0, 50))
curled = P(.84, .10, side=.04, hips=(16, 84, 0), bow=58, gaze=(26, 84, 0), jaw=14, splay=.1, R=claw('R', -.10, -.52, .16, (.2, -.7, -.5), (-.3, -.3, .9), grip=(26, 54, 50)), L=claw('L', .14, -.66, .05, (-.2, -.9, -.2), (-.95, .1, .1), grip=(16, 40, 44)), fL=foot('L', -.02, .22, .02, 60, 40), fR=foot('R', .20, .14, .12, 60, -30))
def last(p, t, sec): k = max(0, 1 - abs(t - .82) / .10); a = t * sec * 2 * pi; m = V(p['move']); p['move'] = (m.x + .004 * k * sin(a * 9), m.y, m.z)
clip('Death', 2.2, guard, (.10, jolt), (.26, clutch), (.36, dict(clutch, gaze=(-48, -14, 0))), (.50, knees), (.58, dict(knees, gaze=(30, 20, 0))), (.72, curled), (.76, dict(curled, move=(curled['move'][0], curled['move'][1], curled['move'][2] + .02))), (.80, curled), curled, also=last); clip('Dead', .2, curled, curled)
if __name__ == '__main__': strikes(name)
