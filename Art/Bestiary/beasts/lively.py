# What keeps a creature from standing there and hitting: charges, side springs, leaps and rolls that end in one of its blows; steps taken into and
# out of the blows it had; and what it does when it is not striking at all: hopping about, circling, feinting, showing off. The bodies are its own
# clips and a few keys, the feet and the balance come from forge/travel.py. Left is the creature's own left; metres, seconds, degrees.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from travel import *
def keyed(d):
    f = {k: PchipInterpolator(sorted(q), np.array([q[t] for t in sorted(q)], float), axis=0, extrapolate=False) for k, q in (d or {}).items()}
    return (lambda t: {k: np.nan_to_num(g(t)) for k, g in f.items()}) if f else None
class Life:
    # k: the length of its leg over a man's, more or less: how far it hops and steps. speed: how fast it runs.
    def __init__(s, R, S, speed, k, run='Run', guard='Guard', lean=1.):
        s.R, s.S, s.v, s.k, s.run, s.guard, s.lean = R, S, speed, k, run, guard, lean; s.A = {}; s.flies = not feet(R)
    def lay(s, n, parts, path, L, **q): ov = q.pop('over', None); tread(s.R, n, splice(s.R, L, parts, path), path, L, over=keyed(ov) if isinstance(ov, dict) else ov, lean=q.pop('lean', s.lean), **q)
    def blow(s, n, src, a, path, L, **f):
        # A new blow made on an old one: what it does not say it has from that.
        o = s.S[src]; aa, q, r = o['time']; w = path(np.array([a + q * .7])); far = float(w[0, 1]); d = {k: v for k, v in o.items() if k not in ('note', 'minimum', 'flank', 'side')}; hit = o['reach'] - o.get('advance', 0) * .8; d.update(time=(round(a, 3), q, round(L - a - q, 3)), advance=round(far, 2), reach=round(hit + far, 2), like=src); d.update(f); s.S[n] = d
    # ---- Blows that arrive -------------------------------------------------------------------------------------------------------------------
    def rush(s, n, src, far, lead, frm=.45, bend=(), out=(0., -.25), hops=(), own=False, tail=0., over=None, turned=(), spin=None, start=None, **f):
        # It runs `far` ahead for `lead` seconds and comes out of the run into the blow. bend: how far it is off the line, evenly along the way.
        aa, q, r = s.S[src]['time']; t0 = frm * aa; a = lead + aa - t0; L = a + q + r + tail; st = .12 if start is None else start; e = a + q; K = {0: (0, 0, 0), st: (0, -.04 * s.k, 0)}; m = len(bend)
        T = np.linspace(st, a, m + 2)[1:-1]; prog = lambda t: far * float(np.clip(((t - st) / (a + q * .4 - st)), 0, 1)) ** 1.25
        for i, t in enumerate(T): K[float(t)] = (bend[i], prog(t), turned[i] if len(turned) > i else 0)
        K[a - .02] = (0, prog(a - .02), 0); K[a + q * .4] = (0, far, 0); K[min(e + .12, L - .2)] = (0, far + .12 * s.k, 0); K[L - .12] = (out[0], far + .12 * s.k + out[1], 0)
        p = way(K, L); s.lay(n, [(0, s.guard, 0)] + ([] if own else [(st * .5, s.run, .0, 'ground' if not s.flies else 1.5, .16)]) + [(lead, src, t0, 1., .16)], p, L, hops=hops, over=over, roll=spin); s.blow(n, src, a, p, L, **f)
    def spring(s, n, src, side, ahead, frm=.5, high=.16, hop=.27, back=0., far=.35, out=(0., -.2), over=None, **f):
        # Off the line in one hop, and in from there: the target is where it was, so it turns to it as it comes.
        aa, q, r = s.S[src]['time']; t0 = frm * aa; g = .13; lead = g + hop; a = lead + max(.17, aa - t0); L = a + q + r; e = a + q; K = {0: (0, 0, 0), g - .02: (0, 0, 0), lead: (side, -back, 0), lead + .05: (side * 1.02, -back, 0), a + q * .3: (side * .82, ahead, 0), e + .1: (side * .8, ahead + .05, 0), L - .1: (side * .8 + out[0], ahead + .05 + out[1], 0)}; p = way(K, L); s.lay(n, [(0, s.guard, .1), (lead - .06, src, max(0, aa - (a - lead) - .06), 1., .15)], p, L, hops=[(g, lead, high)], over=over, squat=.45); s.blow(n, src, a, p, L, **{**dict(turn=260), **f})
    def leap(s, n, src, far, high, frm=.5, fly=.42, out=(0., -.2), gather=.26, over=None, late=.02, lean=None, **f):
        # Through the air, and down on them with it.
        aa, q, r = s.S[src]['time']; t0 = frm * aa; a = max(gather + fly - late, aa - t0); L = a + q + r; g = a + late - fly; e = a + q; K = {0: (0, 0, 0), g: (0, -.06 * s.k, 0), a + late: (0, far, 0), e + .15: (0, far + .05, 0), L - .1: (out[0], far + .05 + out[1], 0)}; p = way(K, L); s.lay(n, [(0, s.guard, 0), (max(.02, a - (aa - t0) - .1), src, max(0, t0 - .1), 1., .18)], p, L, hops=[(g, a + late, high, .16 * s.k)], over=over, squat=.7, lean=s.lean if lean is None else lean); s.blow(n, src, a, p, L, **f)
    def drive(s, n, src, far, back=0., out=(0., -.15), side=0., over=None, tail=0., hops=(), by=.45, late=0., **f):
        # A blow thrown while it walks right through it. by: how much of the way lies behind it when the blow begins to count; late: the blow starts that much after the steps.
        aa, q, r = s.S[src]['time']; L = aa + q + r + tail; e = aa + q; K = {0: (0, 0, 0), aa * (.4 if by < .6 else .12): (0, -back, 0), aa: (side * .5, far * by, 0), e: (side, far, 0), e + .1: (side, far + .08, 0), L - .08: (side + out[0], far + .08 + out[1], 0)}; p = way(K, L); s.lay(n, [(0, s.guard, 0), (late, src, 0, 1., late)] if late else [(0, src, 0)], p, L, over=over, hops=hops); s.blow(n, src, aa, p, L, **f)
    def step(s, n, far=None, out=(0., 0.), begin=.45):
        # The blow it had, taken on the move: it steps in as it strikes, and off the line afterwards.
        o = s.S[n]; aa, q, r = o['time']; L = aa + q + r; e = aa + q; far = o.get('advance', 0) if far is None else far; base = s.R.clips[n]; K = {0: (0, 0, 0), aa * begin: (0, -.05 * s.k if far > .1 else 0, 0), aa + q * .5: (0, far, 0), e + .02: (0, far, 0), e + r * .42: (0, far, 0), L - .04: (out[0], far + out[1], 0)}; p = way(K, L); tread(s.R, n, base[1:3], p, L, lean=s.lean * .7, drag=.25); o['advance'] = round(far, 2)
    def steps(s, out, far=None, skip=()):
        # All its standing blows at once, off to one side and the other by turns.
        g = 1
        for n in list(s.S):
            o = s.S[n]
            if n in skip or o.get('flank') or o.get('like') or o.get('weight', 1) <= 0 or o.get('advance', 0) >= 1.2 or n in getattr(s.R, 'paths', {}): continue
            ad = o.get('advance', 0); s.step(n, max(ad, far) if far and ad > 0 else ad, (out[0] * g, out[1])); g = -g
    # ---- What it does between blows ----------------------------------------------------------------------------------------------------------
    def antic(s, n, near, far, cool=4., weight=1., into=(), when='any'): s.A[n] = dict(minimum=near, maximum=far, cooldown=cool, weight=weight, into=list(into), when=when)
    def hop(s, n, to, L=.56, high=.16, off=.12, down=.38, near=0., far=5., over=None, turned=0., clip=None, lean=None, squat=.8, **f):
        p = way({0: (0, 0, 0), off - .02: (0, 0, 0), down: (to[0], to[1], turned), down + .05: (to[0] * 1.03, to[1] * 1.03, turned), L: (to[0], to[1], 0 if turned == 0 else turned)}, L); s.lay(n, [(0, clip or s.guard, 0)], p, L, hops=[(off, down, high)], over=over, squat=squat, lean=s.lean if lean is None else lean); s.antic(n, near, far, **f)
    def hops(s, n, tos, each=.34, high=.14, near=0., far=5., over=None, clip=None, start=.14, tail=.16, squat=.7, lean=None, **f):
        # From one side to the other and back: tos are places, one hop to each.
        K = {0: (0, 0, 0), start - .02: (0, 0, 0)}; H = []; t = start
        for q in tos: H.append((t, t + each * .72, high)); K[t + .001] = K[max(K)]; K[t + each * .72] = (*q, 0)[:3]; K[t + each - .002] = (*q, 0)[:3]; t += each
        L = t + tail; p = way(K, L); s.lay(n, [(0, clip or s.guard, 0)], p, L, hops=H, over=over, squat=squat, lean=s.lean if lean is None else lean); s.antic(n, near, far, **f)
    def dash(s, n, K, L, near=0., far=6., run=True, over=None, hops=(), start=.08, stop=.22, roll=None, clip=None, **f):
        # Along any way at all; run: on its own gallop (it should face where it goes), else on quick steps.
        p = way(K, L); s.lay(n, [(0, clip or s.guard, 0)] + ([(start, s.run, 0, 'ground' if not s.flies else 1.5, .14), (L - stop, s.guard, .2, 1., .2)] if run else []), p, L, hops=hops, over=over, roll=roll); s.antic(n, near, far, **f)
    def feint(s, n, src, far, back, upto=.8, hold=.10, near=1., reach=4.5, over=None, high=.10, **f):
        # Comes in as if to strike, thinks better of it, and is away again.
        aa, q, r = s.S[src]['time']; t1 = aa * upto; b = t1 + hold; L = b + .50; p = way({0: (0, 0, 0), .06: (0, 0, 0), t1: (0, far, 0), b: (0, far, 0), b + .28: (0, far - back, 0), L: (0, far - back, 0)}, L); s.lay(n, [(0, src, 0), (t1, src, t1, .0, .01), (b - .02, s.guard, 0, 1., .24)], p, L, hops=[(b, b + .26, high)] if high else (), over=over); s.antic(n, near, reach, **f)
    def act(s, n, keys, L, K=None, hops=(), near=0., far=7., over=None, **f):
        # A clip of its own, on the spot or going somewhere.
        s.R.clip(n, L, keys); p = way(K or {0: (0, 0, 0)}, L); tread(s.R, n, s.R.clips[n][1:3], p, L, hops=hops, over=keyed(over), lean=s.lean, drag=.35); s.antic(n, near, far, **f)
    def gaits(s, side=None, back=None, period=None):
        # Sideways and backwards without turning, for as long as it likes.
        side = side or s.v * .42; back = back or s.v * .42
        if s.flies: return s
        s.R.pace = (side, back)
        for n, v in (('StrafeL', (side, 0, 0)), ('StrafeR', (-side, 0, 0)), ('Back', (0, -back, 0))):
            L = period or .30 * 2 * max(.7, s.k) ** .5; tread(s.R, n, splice(s.R, L, [(0, s.guard, 0)]), wave_way(v, L), L, loop=True, slack=max(.10 * s.k, .24 * abs(max(v, key=abs)) * L * .5), swing=L * .42, lift=.09 * s.k)
        return s
# ----------------------------------------------------------------------------------------------------------------------------------------------------
def hound(R, S):
    s = Life(R, S, 5., .62); wag = lambda a, f, L: {'Tail': {t: (-16, a * sin(f * t), 0) for t in np.arange(0, L + .01, .05)}}
    s.rush('Zigzag', 'Bite', 3.9, .60, bend=(.75, -.55), turned=(-6, 14), damage=13, minimum=2.4, cooldown=4.5, weight=1.1, turn=110, push=1., stagger=.5, note='comes in from one side to the other, never where the guard is')
    for n, g in (('SpringL', 1), ('SpringR', -1)): s.spring(n, 'Bite', g * 1.0, .75, damage=11, minimum=.7, cooldown=3.2, weight=.6, back=.15, note='off the line in one hop, and in from the side')
    s.leap('Pounce', 'Rake', 2.1, .34, frm=.45, fly=.40, damage=16, minimum=1.7, cooldown=5.5, weight=.8, armor=0, note='both forepaws, out of the air')
    s.steps((.28, -.12), .42, skip=('Rift',))
    ears = {'EarL': {0: (0, 0, 0), .1: (24, 0, -6), .8: (0, 0, 0)}, 'EarR': {0: (0, 0, 0), .1: (24, 0, 6), .8: (0, 0, 0)}}
    for n, g in (('HopL', 1), ('HopR', -1)): s.hop(n, (g * 1.15, .1), .54, .19, near=1., far=4., cool=2.6, weight=1.2, into=('Lunge', 'Bite', 'SpringL', 'SpringR'), over={'Nape': {0: (0, 0, 0), .24: (-10, -14 * g, 0), .54: (0, 0, 0)}, 'Jaw': {0: (0, 0, 0), .2: (18, 0, 0), .54: (0, 0, 0)}})
    s.hops('Prance', [(.55, .1), (-.5, .15), (.35, -.1), (0, .1)], .29, .17, squat=.5, near=1.6, far=5.5, cool=9., weight=1.3, into=('Lunge', 'Zigzag', 'Pounce'), over={**wag(26, 24, 1.5), 'Skull': {0: (0, 0, 0), .2: (6, -12, 16), .5: (6, 12, -16), .8: (6, -10, 14), 1.1: (4, 8, -10), 1.4: (0, 0, 0)}, 'Jaw': {0: (0, 0, 0), .2: (20, 0, 0), .4: (4, 0, 0), .6: (22, 0, 0), .8: (4, 0, 0), 1.: (20, 0, 0), 1.4: (0, 0, 0)}, 'Croup': {0: (0, 0, 0), .3: (0, 10, 5), .6: (0, -10, -5), .9: (0, 8, 4), 1.4: (0, 0, 0)}})
    bow = {'Body': {.2: (0, .10, -.13), .75: (0, .12, -.14), .92: (0, .03, -.09)}, 'Croup': {.2: (17, 0, 0), .75: (19, 0, 0)}, 'Withers': {.2: (4, 0, 0)}, 'Nape': {.2: (-16, 0, 0), .5: (-20, 8, 0), .75: (-16, -8, 0)}, 'Skull': {.2: (-12, 0, 10), .45: (-10, 6, 18), .72: (-10, -6, -18)}, 'Jaw': {.2: (16, 0, 0), .4: (26, 0, 0), .55: (10, 0, 0), .72: (26, 0, 0)}, 'ForeL': {.10: (.012, -.03, 0), .16: (.05, -.12, .05), .22: (.06, -.20, 0), .8: (.06, -.20, 0), .9: (.03, -.10, .04)}, 'ForeR': {.13: (-.012, .02, 0), .19: (-.05, -.10, .05), .25: (-.06, -.18, 0), .82: (-.06, -.18, 0), .93: (-.03, -.06, .04)}, 'Tail': {t: (-26, 30 * sin(26 * t), 0) for t in np.arange(.15, .86, .05)}}
    s.act('Bow', bow, 1.5, {0: (0, 0, 0), .94: (0, 0, 0), 1.2: (.7, .25, 0), 1.5: (.7, .25, 0)}, hops=[(.95, 1.2, .2)], near=2., far=7., cool=14., weight=1., into=('Lunge', 'Zigzag'))
    for n, g in (('RoundL', 1), ('RoundR', -1)): s.dash(n, {0: (0, 0, 0), .10: (0, 0, 10 * g), .3: (.7 * g, .1, 70 * g), .55: (2.0 * g, .65, 52 * g), .8: (2.9 * g, 1.9, -8 * g), .98: (2.75 * g, 2.7, -62 * g), 1.2: (2.5 * g, 2.8, -84 * g)}, 1.2, near=2.2, far=5.5, cool=6., weight=1.2, into=('Lunge', 'Bite', 'Pounce'), over={'Nape': {0: (0, 0, 0), .4: (0, -24 * g, 0), .8: (0, -20 * g, 0), 1.2: (0, 0, 0)}})
    s.hop('Away', (.2, -1.35), .56, .20, near=0., far=1.8, cool=4., weight=1., when='near', over={'Nape': {0: (0, 0, 0), .25: (-16, 0, 0), .56: (0, 0, 0)}, 'Jaw': {0: (0, 0, 0), .2: (24, 0, 0), .56: (0, 0, 0)}})
    return s.gaits(2.1, 2.)
def imp(R, S):
    s = Life(R, S, 3.5, .55)
    s.rush('Rush', 'Swing', 2.7, .55, frm=.42, bend=(.25,), damage=13, minimum=1.7, cooldown=4.2, weight=1.1, turn=90, note='runs in with the blade behind it and lets it come round')
    s.R.clip('Ball', 1.2, {'Body': {.1: (0, 0, -.13), .5: (0, 0, -.14)}, 'Hip': {.1: (24, -6, 0), .5: (26, 0, 0)}, 'Chest': {.1: (34, 0, 0), .5: (36, 0, 0)}, 'Neck': {.1: (26, 0, 0), .5: (26, 0, 0)}, 'Head': {.1: (24, 0, 0), .5: (24, 0, 0)}, 'HandR': {.1: (.0, -.10, .10), .5: (.0, -.10, .10)}, 'HandL': {.1: (-.06, -.14, .10), .5: (-.06, -.14, .10)}, 'FootL': {.1: (.0, -.02, .16), .5: (0, -.02, .16)}, 'FootR': {.1: (0, 0, .16), .5: (0, 0, .16)}})
    def rolling(n, path, L, src=None, m=0., t=None, **f):
        s.lay(n, [(0, s.guard, 0), (.05, 'Ball', .05, 1., .10)] + ([(t, src, m, 1., .16)] if src else [(.50, s.guard, 0, 1., .16)]), way(path, L), L, roll=(.10, .50, 360, 0), hops=[(.09, .50, .05, .0)], over={'Body': {0: (0, 0, 0), .12: (0, 0, .02), .2: (0, 0, .13), .40: (0, 0, .13), .52: (0, 0, 0)}}, **f)
    aa, q, r = S['Ankles']['time']; L = .46 + aa - .24 + q + r; a = .46 + aa - .24; p = {0: (0, 0, 0), .08: (0, 0, 0), .5: (0, 1.55, 0), a: (0, 1.8, 0), a + q: (0, 1.85, 0), L - .1: (.2, 1.65, 0)}; rolling('Tumble', p, L, 'Ankles', .24, .46); s.blow('Tumble', 'Ankles', a, way(p, L), L, damage=12, minimum=1.2, cooldown=6., weight=.8, turn=80, note='head over heels, under the guard and up slashing')
    s.drive('HitAndRun', 'Jab', .5, out=(.35, -1.25), tail=.12, hops=[(S['Jab']['time'][0] + .26, S['Jab']['time'][0] + .52, .12)], damage=8, minimum=.7, cooldown=3., weight=.8, note='pokes and is gone')
    s.steps((.22, -.1), .38)
    for n, g in (('HopL', 1), ('HopR', -1)): s.hop(n, (g * .95, .05), .50, .14, near=.8, far=3.5, cool=2.8, weight=1.1, into=('Jab', 'Swing', 'Ankles'))
    s.hop('Away', (-.15, -1.15), .52, .15, near=0., far=1.7, cool=3.5, weight=1.2, when='near', over={'Chest': {0: (0, 0, 0), .2: (-10, 0, 0), .52: (0, 0, 0)}})
    for n, g in (('RollL', 1), ('RollR', -1)): rolling(n, {0: (0, 0, 0), .1: (0, 0, 48 * g), .5: (1.45 * g, .55, 40 * g), .62: (1.55 * g, .55, 0), .74: (1.55 * g, .55, -20 * g)}, .74); s.antic(n, 1.4, 4.5, cool=7., weight=.9, into=('Ankles', 'Leap', 'Rush'))
    J = {'HandR': {}, 'HandL': {}, 'Head': {}, 'HandR.turn': {}}
    for i, t in enumerate(np.arange(.12, 1.5, .16)): g = 1 if i % 2 else -1; J['HandR'][t] = (-.06, -.02, .50 + .08 * g); J['HandR.turn'][t] = (-70 + 18 * g, 14 * g, 0); J['HandL'][t] = (.10, -.04, .34 - .10 * g); J['Head'][t] = (-10, 10 * g, 18 * g)
    J['Jaw'] = {.1: (24, 0, 0), 1.4: (22, 0, 0)}
    s.act('Jig', J, 1.62, {0: (0, 0, 0), .12: (0, 0, 0), .40: (.30, 0, 0), .46: (.30, 0, 0), .74: (-.30, .08, 0), .80: (-.30, .08, 0), 1.08: (.25, .1, 0), 1.14: (.25, .1, 0), 1.42: (0, .1, 0)}, hops=[(.14, .38, .11), (.48, .72, .11), (.82, 1.06, .11), (1.16, 1.40, .11)], near=2.2, far=7., cool=15., weight=.9, into=('Rush', 'Leap'))
    s.feint('Feint', 'Overhead', .7, 1.0, .72, near=1.2, reach=3.2, cool=8., weight=.8); s.R.clips.pop('Ball'); return s.gaits(1.45, 1.4)
def bones(R, S):
    s = Life(R, S, 3.1, .85)
    s.rush('Reel', 'Swing', 2.9, .72, frm=.42, bend=(.42, -.38), damage=12, minimum=1.9, cooldown=4.5, weight=1.1, turn=80, over={'Chest': {0: (0, 0, 0), .3: (6, 0, 12), .6: (4, 0, -13), .85: (0, 0, 0)}, 'Head': {0: (0, 0, 0), .3: (0, 0, -22), .6: (0, 0, 22), .9: (0, 0, 0)}}, note='falls toward you from one foot to the other, and swings as it arrives')
    s.drive('Dervish', 'Whirl', 1.7, by=.95, late=.05, advance=1.51, reach=3.26, flank=False, damage=11, minimum=1.4, cooldown=6., weight=.7, blockable=True, note='the turning cut, walked forward')
    s.steps((.24, -.08), .42)
    for n, g in (('ReelL', 1), ('ReelR', -1)): s.dash(n, {0: (0, 0, 0), .08: (0, 0, 0), .32: (.55 * g, .12, 0), .46: (.60 * g, .10, 0), .74: (1.15 * g, -.05, 0), .9: (1.12 * g, 0, 0)}, .94, run=False, near=1., far=4., cool=3.2, weight=1.2, into=('Thrust', 'Swing', 'Reap'), over={'Chest': {0: (0, 0, 0), .25: (6, 0, -14 * g), .55: (2, 0, 10 * g), .94: (0, 0, 0)}, 'Head': {0: (0, 0, 0), .25: (4, 0, 24 * g), .5: (0, 8, -20 * g), .94: (0, 0, 0)}})
    sh = {'Head': {}, 'Jaw': {}, 'Chest': {}}
    for i, t in enumerate(np.arange(.10, .95, .06)): g = 1 if i % 2 else -1; sh['Head'][t] = (-16 + 5 * g, 14 * g, 9 * g); sh['Jaw'][t] = (15 + 13 * g, 0, 0); sh['Chest'][t] = (-4, 4 * g, 3 * g)
    s.act('Rattle', {**sh, 'HandR': {.2: (-.10, .06, .34), .9: (-.10, .06, .34)}, 'HandL': {.2: (.16, -.02, .30), .9: (.16, -.02, .30)}, 'Body': {.15: (0, .02, -.02), .9: (0, .02, -.02)}}, 1.2, {0: (0, 0, 0), .15: (0, 0, 0), .5: (.12, .3, 0), .9: (-.1, .45, 0), 1.2: (0, .5, 0)}, near=1.8, far=6., cool=13., weight=.9, into=('Reel', 'Lurch', 'Thrust'))
    s.hop('Away', (.15, -.95), .60, .08, near=0., far=1.8, cool=4.5, weight=1., when='near', over={'Head': {0: (0, 0, 0), .3: (-14, 0, 14), .6: (0, 0, 0)}})
    s.feint('Feint', 'Overhead', .6, .7, .72, near=1.3, reach=3.2, cool=8., weight=.8, high=0); return s.gaits(1.3, 1.25)
def sword(R, S):
    s = Life(R, S, 2.9, 1.)
    s.rush('Onslaught', 'Thrust', 3.6, .80, frm=.35, damage=26, minimum=2.6, cooldown=6.5, weight=.9, armor=18, turn=70, push=2., stagger=1.1, note='shoulder down, point first, across the whole room')
    for n, g, src in (('CrossL', 1, 'Swing'), ('CrossR', -1, 'Reverse')): s.spring(n, src, g * .95, .55, high=.02, hop=.34, frm=.30, damage=17, minimum=.8, cooldown=3.6, weight=.6, turn=200, note='steps across the line and cuts from there')
    s.drive('Tempest', 'Whirl', 1.9, by=.95, advance=1.68, reach=3.78, flank=False, damage=18, minimum=1.7, cooldown=7., weight=.7, note='the great turn, carried forward')
    s.steps((.24, -.06), .48)
    up = lambda L: {'Chest': {0: (0, 0, 0), L * .3: (-3, 4, 0), L: (0, 0, 0)}, 'Head': {0: (0, 0, 0), L * .5: (2, 0, 0), L: (0, 0, 0)}}
    for n, g in (('CircleL', 1), ('CircleR', -1)): s.dash(n, {0: (0, 0, 0), .1: (0, 0, 0), .45: (.62 * g, .05, 0), .6: (.72 * g, .05, 0), .98: (1.4 * g, .12, 0), 1.15: (1.42 * g, .12, 0)}, 1.2, run=False, near=1.4, far=4.5, cool=3.4, weight=1.3, into=('Thrust', 'Reap', 'CrossL', 'CrossR'), over=up(1.2))
    s.hop('Away', (0, -1.0), .62, .05, near=0., far=2., cool=5., weight=.9, when='near', into=('Judgement',))
    s.feint('Feint', 'Overhead', .55, .75, .74, hold=.14, near=1.4, reach=3.4, cool=7., weight=1., high=0, into=('Thrust', 'Boot'))
    s.feint('Beckon', 'Reverse', .35, .1, .8, hold=.22, near=2.2, reach=6., cool=12., weight=.7, high=0, into=('Onslaught', 'Judgement')); return s.gaits(1.25, 1.15)
def ogre(R, S):
    s = Life(R, S, 2.2, 1.25)
    s.rush('Stampede', 'Gore', 5.2, 1.05, frm=.55, bend=(.3,), damage=34, minimum=4., cooldown=9., weight=1., armor=34, turn=60, push=4.4, stagger=1.9, clash=0, note='from right across the room, horns first; it cannot turn')
    s.rush('Haymaker', 'Crush', 2.3, .62, frm=.35, damage=29, minimum=2., cooldown=5., weight=1., turn=80, push=2.4, note='three thundering steps with the fist already on its way')
    s.leap('Quake', 'Smash', 2.4, .46, frm=.42, fly=.50, damage=40, minimum=2.2, cooldown=9., weight=.7, turn=70, note='jumps, and comes down with both fists')
    s.steps((.22, -.06), .45)
    B_ = {'HandL': {}, 'HandR': {}, 'Chest': {.18: (-12, 0, 0), 1.3: (-10, 0, 0)}, 'Head': {.18: (-22, 0, 0), .7: (-26, 8, 6), 1.2: (-24, -8, -6)}, 'Jaw': {.18: (34, 0, 0), 1.25: (34, 0, 0)}, 'Body': {.18: (0, .04, -.02), 1.3: (0, .04, -.02)}}
    for i, t in enumerate(np.arange(.24, 1.3, .15)): hit = (.40, -.18, .62); off = (.10, -.50, .74); l, r_ = (hit, off) if i % 2 else (off, hit); B_['HandL'][t] = (-l[0], l[1], l[2]); B_['HandR'][t] = r_
    s.act('Beat', B_, 1.6, {0: (0, 0, 0), .2: (0, 0, 0), 1.3: (0, .35, 0), 1.6: (0, .35, 0)}, near=2.6, far=9., cool=16., weight=1., into=('Stampede', 'Quake', 'Gore'))
    s.feint('Feint', 'Gore', 1., .5, .85, hold=.18, near=2., reach=5.5, cool=9., weight=.9, high=0, into=('Haymaker', 'Drive', 'Crush'))
    for n, g in (('SideL', 1), ('SideR', -1)): s.dash(n, {0: (0, 0, 0), .1: (0, 0, 0), .5: (.75 * g, .1, 0), .62: (.8 * g, .1, 0), 1.02: (1.5 * g, .25, 0), 1.15: (1.5 * g, .25, 0)}, 1.2, run=False, near=1.6, far=4.5, cool=4.2, weight=1.2, into=('Hook', 'Crush', 'Backhand'), over={'Chest': {0: (0, 0, 0), .4: (4, 0, -6 * g), .9: (4, 0, 6 * g), 1.2: (0, 0, 0)}, 'Head': {0: (0, 0, 0), .3: (0, -10 * g, 0), 1.2: (0, 0, 0)}}); 
    return s.gaits(1.05, .95)
def spinner(R, S, k=1., big=False):
    s = Life(R, S, 3.4 if big else 4.6, .62 * k); d = (lambda a, b: b if big else a); q = k ** .8
    s.rush('Skitter', 'Bite', 3.4 * q, d(.55, .72), frm=.40, bend=(d(.8, .55) * q, d(-.6, -.42) * q), own=False, damage=d(12, 21), minimum=2.2 * q, cooldown=4.4, weight=1.1, turn=120, over={'Core': {.5: (0, 0, 0), d(.9, 1.0): (-9, 0, 0), d(1.1, 1.2): (-9, 0, 0), d(1.4, 1.6): (0, 0, 0)}}, note='sideways and in, sideways and in')
    for n, g in (('SpringL', 1), ('SpringR', -1)): s.spring(n, 'Stab', g * 1.0 * q, .55 * q, high=.20 * k, hop=d(.26, .34), damage=d(9, 17), minimum=.8 * k, cooldown=3.4, weight=.6, note='hops round and stabs from there')
    s.leap('Drop', 'Slam', 2.1 * q, .55 * k, lean=.3, over={'Abdomen': {0: (0, 0, 0), .35: (22, 0, 0), .7: (16, 0, 0), 1.0: (0, 0, 0)}}, frm=.45, fly=d(.44, .56), damage=d(16, 29), minimum=1.8 * k, cooldown=6., weight=.8, note='up, and down on both forelegs')
    s.steps((.24 * q, -.12 * q), .40 * q)
    for n, g in (('SkitL', 1), ('SkitR', -1)): s.dash(n, {0: (0, 0, 0), .06: (0, 0, 0), .26: (.95 * q * g, .1, -8 * g), .34: (1.0 * q * g, .1, -8 * g), .54: (1.75 * q * g, .35 * q, -20 * g), .7: (1.75 * q * g, .35 * q, -24 * g)}, .72, run=False, near=1., far=5., cool=2.6, weight=1.3, into=('Lash', 'Bite', 'Stab'), over={'Abdomen': {0: (0, 0, 0), .25: (6, 14 * g, 0), .5: (0, -10 * g, 0), .72: (0, 0, 0)}})
    fr = {f'Foot0{a}': {.12: (0, 0, 0), .28: (.05 * g * k, -.10 * k, .62 * k), .42: (-.05 * g * k, -.22 * k, .72 * k), .56: (.10 * g * k, -.14 * k, .60 * k), .70: (-.05 * g * k, -.24 * k, .72 * k), .84: (.08 * g * k, -.14 * k, .62 * k), 1.0: (0, -.05 * k, .1 * k)} for a, g in (('L', 1), ('R', -1))}; st = R.stance; fr = {a: {t: tuple(np.asarray(v) + np.asarray(st.get(a, (0, 0, 0)), float)[:3]) for t, v in q_.items()} for a, q_ in fr.items()}
    s.act('Threat', {**fr, 'Core': {.28: (-22, 0, 0), .5: (-24, 5, 0), .7: (-24, -5, 0), .9: (-20, 0, 0)}, 'Body': {.28: (0, .06 * k, .13 * k), .9: (0, .06 * k, .12 * k)}, 'ChelL': {.3: (-34, 10, 0), .5: (-14, 0, 0), .7: (-36, 10, 0)}, 'ChelR': {.3: (-34, -10, 0), .5: (-14, 0, 0), .7: (-36, -10, 0)}, 'Fang': {.3: (-20, 0, 0), .9: (-20, 0, 0)}, 'Abdomen': {.3: (24, 0, 0), .5: (22, 8, 0), .7: (22, -8, 0), .9: (20, 0, 0)}}, 1.2, {0: (0, 0, 0), .2: (0, 0, 0), .45: (.15 * k, .15 * k, 0), .75: (-.15 * k, .25 * k, 0), 1.2: (0, .3 * k, 0)}, near=1.8 * k, far=6., cool=12., weight=1., into=('Drop', 'Lash', 'Skitter'))
    s.hop('Away', (.25 * q, -1.35 * q), .56, .30 * k, lean=.25, over={'Abdomen': {0: (0, 0, 0), .25: (16, 0, 0), .56: (0, 0, 0)}}, near=0., far=1.7 * k, cool=3.6, weight=1.1, when='near')
    for n, g in (('RoundL', 1), ('RoundR', -1)): s.dash(n, {0: (0, 0, 0), .06: (0, 0, 0), .5: (1.6 * q * g, .35 * q, -28 * g), .9: (2.5 * q * g, 1.6 * q, -72 * g), 1.05: (2.5 * q * g, 1.7 * q, -76 * g)}, 1.08 * d(1, 1.0), run=False, near=1.8, far=4.5, cool=6., weight=1., into=('Bite', 'Lash', 'Stab'))
    return s.gaits(d(2.2, 1.7), d(2.0, 1.5), period=d(.44, .56))
def wings(R, S):
    s = Life(R, S, 4.6, .5, lean=1.5); dip = lambda *q: {'Body': {t: (0, 0, z) for t, z in q}}
    s.rush('Swoop', 'Rake', 3.6, .72, frm=.30, bend=(1.1, .7), turned=(-10, -18), damage=8, minimum=2., cooldown=4., weight=1.1, turn=140, over={'Body': {0: (0, 0, 0), .35: (0, 0, .55), .75: (0, -.10, .10), .95: (0, -.24, -.35), 1.2: (0, -.24, -.2), 1.6: (0, 0, 0)}, 'Core': {0: (0, 0, 0), .3: (-14, 0, -30), .6: (24, 0, -18), .9: (0, 0, 0)}}, note='up over them and down out of the dark')
    aa, q, r = S['Bite']['time']; a = .74; L = a + q + .85; p = way({0: (0, 0, 0), .1: (0, -.1, 0), a - .2: (.55, 1.7, 0), a + q * .5: (.62, 3.0, 0), a + q + .25: (.75, 4.4, 10), a + q + .5: (.5, 4.9, 100), L: (.2, 4.8, 180)}, L); s.lay('Flyby', [(0, 'Guard', 0), (.05, 'Run', 0, 1.6, .14), (a - .2, 'Bite', aa - .2, 1., .12), (a + q + .12, 'Run', 0, 1.6, .2)], p, L, over={**dip((0, 0), (.4, .25), (a, -.25), (a + .4, .2), (L, 0)), 'Core': {0: (0, 0, 0), .4: (8, 0, 14), a: (0, 0, 24), a + .4: (-10, 0, 40), L - .1: (0, 0, 0)}}); s.blow('Flyby', 'Bite', a, p, L, damage=7, reach=4., minimum=1.7, cooldown=4.5, weight=1., turn=60, radius=.55, note='bites in passing and is behind you')
    s.steps((.35, -.35), .6)
    for n, g in (('DartL', 1), ('DartR', -1)): s.dash(n, {0: (0, 0, 0), .05: (0, 0, 0), .4: (1.35 * g, .15, -10 * g), .7: (1.6 * g, .3, -22 * g)}, .72, run=False, near=.8, far=5., cool=2.2, weight=1.3, into=('Bite', 'Rake', 'Lunge'), over={**dip((0, 0), (.25, -.28), (.5, .25), (.72, 0)), 'Core': {0: (0, 0, 0), .2: (0, 0, 42 * g), .5: (-10, 0, -16 * g), .72: (0, 0, 0)}})
    s.dash('Loop', {0: (0, 0, 0), .15: (0, .3, 0), .5: (0, -.2, 0), .8: (0, -1., 0), 1.: (0, -1.05, 0)}, 1.0, run=False, near=0., far=3., cool=7., weight=.9, roll=(.12, .82, -360, 0), over=dip((0, 0), (.2, .25), (.45, .75), (.75, .3), (1., 0)), into=('Lunge', 'Swoop'))
    for n, g in (('WheelL', 1), ('WheelR', -1)): s.dash(n, {0: (0, 0, 0), .1: (.1 * g, 0, 20 * g), .5: (1.7 * g, .5, 40 * g), .9: (2.6 * g, 2.0, -30 * g), 1.2: (2.2 * g, 2.9, -100 * g)}, 1.22, run=True, near=1.6, far=5., cool=5., weight=1.1, into=('Lunge', 'Bite'), over={**dip((0, 0), (.5, .5), (.9, .2), (1.22, 0)), 'Core': {0: (0, 0, 0), .5: (0, 0, -26 * g), 1.: (0, 0, -30 * g), 1.22: (0, 0, 0)}})
    return s
def chest(R, S):
    s = Life(R, S, 4.4, .72, lean=.5); snap = lambda ts: {'Lid': {**{0: (0, 0, 0)}, **{t: (-20, 0, 0) for t in ts}, **{t + .12: (6, 0, 0) for t in ts}, max(ts) + .3: (0, 0, 0)}}
    aa, q, r = S['Chomp']['time']; a = 1.12; L = a + q + r; H = [(.12, .40, .20), (.46, .74, .26), (a - .33, a - .02, .30)]; p = way({0: (0, 0, 0), .11: (0, 0, 0), .40: (.35, .95, 0), .46: (.35, .95, 0), .74: (-.25, 2.0, 0), .79: (-.25, 2.0, 0), a: (0, 3.2, 0), a + q: (0, 3.25, 0), L - .1: (0, 3.05, 0)}, L); s.lay('Bounding', [(0, 'Guard', 0), (a - .32, 'Chomp', aa - .32, 1., .14)], p, L, hops=H, over=snap([.25, .58])); s.blow('Bounding', 'Chomp', a, p, L, damage=20, minimum=2.2, cooldown=5., weight=1.1, turn=110, note='three great hops, the lid clapping, and the third one is its mouth')
    for n, g in (('SpringL', 1), ('SpringR', -1)): s.spring(n, 'Rake', g * .95, .6, high=.22, hop=.30, damage=14, minimum=.8, cooldown=3.6, weight=.6, note='skips round to the side and rakes')
    s.steps((.24, -.12), .42)
    for n, g in (('HopL', 1), ('HopR', -1)): s.hop(n, (1.05 * g, .1), .56, .24, near=.8, far=4., cool=2.8, weight=1.2, into=('Chomp', 'Rake', 'Lash'), over=snap([.22]))
    s.hops('Clatter', [(.35, 0), (-.35, .1), (.3, .2), (0, .3)], .27, .15, near=1.8, far=6., cool=12., weight=1., into=('Lash', 'Bounding', 'Crash'), over=snap([.2, .47, .74, 1.01]))
    s.dash('Away', {0: (0, 0, 0), .06: (0, 0, 0), .5: (.3, -1.6, 0), .66: (.3, -1.65, 0)}, .7, run=False, near=0., far=1.8, cool=4., weight=1.1, when='near', into=('Lash', 'Crash'))
    s.dash('Round', {0: (0, 0, 0), .06: (0, 0, 0), .5: (1.5, .4, -26), .95: (2.3, 1.6, -72), 1.1: (2.3, 1.65, -76)}, 1.12, run=False, near=1.6, far=4.5, cool=7., weight=.9, into=('Chomp', 'Rake')); return s.gaits(1.9, 1.8, period=.5)
def ram(R, S):
    s = Life(R, S, 3.7, .85)
    s.rush('Swerve', 'Gore', 3.7, .82, frm=.40, bend=(1.0, .75), turned=(-10, -22), damage=25, minimum=2.8, cooldown=6., weight=1., armor=20, turn=90, push=2.4, stagger=1.3, note='runs wide and hooks in from the side')
    s.leap('Pounce', 'Quake', 1.9, .36, lean=.4, frm=.46, fly=.44, damage=27, minimum=1.9, cooldown=8., weight=.7, note='throws all that weight off the floor and lets it come down')
    s.steps((.22, -.08), .5, skip=('Bristle',))
    st = R.stance; f = lambda n, d: tuple(np.asarray(st.get(n, (0, 0, 0)), float)[:3] + np.asarray(d, float))
    paw = {.12: f('FootR', (0, 0, 0))}
    for t in (.2, .58): paw.update({t: f('FootR', (0, -.14, .12)), t + .10: f('FootR', (0, -.16, .0)), t + .24: f('FootR', (0, .20, .02)), t + .32: f('FootR', (0, .05, .10))})
    s.act('Paw', {'FootR': {**paw, 1.0: f('FootR', (0, 0, 0))}, 'Nape': {.2: (18, 0, 0), .6: (22, 6, 0), .9: (20, -6, 0)}, 'Skull': {.2: (20, 0, 6), .4: (12, 0, -8), .6: (22, 0, 8), .8: (12, 0, -8), 1.: (20, 0, 0)}, 'Body': {.2: (.02, .05, -.08), 1.: (.02, .06, -.09)}, 'Jaw': {.3: (12, 0, 0), .4: (0, 0, 0), .7: (14, 0, 0), .8: (0, 0, 0)}, 'Tail': {.2: (-6, 14, 0), .5: (-6, -14, 0), .8: (-6, 14, 0), 1.1: (-6, -8, 0)}}, 1.3, near=3., far=9., cool=12., weight=1., into=('Charge', 'Swerve'))
    for n, g in (('SideL', 1), ('SideR', -1)): s.dash(n, {0: (0, 0, 0), .08: (0, 0, 0), .4: (.75 * g, .1, -6 * g), .5: (.8 * g, .1, -6 * g), .85: (1.5 * g, .3, -18 * g), 1.: (1.5 * g, .3, -20 * g)}, 1.02, run=False, near=1.6, far=5., cool=3.6, weight=1.2, into=('Headbutt', 'Gore'), over={'Nape': {0: (0, 0, 0), .4: (6, -10 * g, 0), 1.02: (0, 0, 0)}})
    s.hops('Buck', [(.35, -.45), (-.2, -.85)], .40, .20, squat=.4, lean=.5, near=0., far=2.4, cool=6., weight=1., when='near', into=('Charge', 'Headbutt'), over={'Croup': {0: (0, 0, 0), .24: (13, 0, 8), .42: (-6, 0, 0), .64: (13, 0, -8), .9: (0, 0, 0)}, 'Skull': {0: (0, 0, 0), .24: (16, 0, 0), .42: (-10, 0, 0), .64: (16, 0, 0), .95: (0, 0, 0)}}); 
    return s.gaits(1.5, 1.4, period=.6)
def mole(R, S):
    s = Life(R, S, 5.4, .72)
    s.rush('Weave', 'Rake', 4.1, .66, frm=.40, bend=(.85, -.7), turned=(4, 16), damage=15, minimum=2.6, cooldown=4.4, weight=1.1, turn=120, over={'Spine': {0: (0, 0, 0), .2: (0, 10, 0), .4: (0, -12, 0), .6: (0, 8, 0), .8: (0, 0, 0)}}, note='flat to the ground, one way and then the other')
    for n, g in (('SpringL', 1), ('SpringR', -1)): s.spring(n, 'Bite', g * 1.05, .7, high=.16, hop=.28, damage=14, minimum=.9, cooldown=3.4, weight=.6, note='off the line, teeth from the side')
    s.steps((.26, -.12), .45, skip=('Erupt',))
    for n, g in (('DartL', 1), ('DartR', -1)): s.dash(n, {0: (0, 0, 0), .06: (0, 0, 0), .34: (1.2 * g, .1, -10 * g), .6: (1.9 * g, .45, -26 * g), .72: (1.9 * g, .45, -28 * g)}, .74, run=False, near=1., far=5., cool=2.6, weight=1.3, into=('Rake', 'Bite', 'Creep'), over={'Tail': {0: (0, 0, 0), .2: (0, 24 * g, 0), .5: (0, -20 * g, 0), .74: (0, 0, 0)}, 'Spine': {0: (0, 0, 0), .2: (0, -8 * g, 0), .5: (0, 8 * g, 0), .74: (0, 0, 0)}})
    st = R.stance; f = lambda n, d: tuple(np.asarray(st.get(n, (0, 0, 0)), float)[:3] + np.asarray(d, float))
    s.act('Sniff', {'Croup': {.3: (-34, 0, 0), .95: (-34, 0, 0)}, 'Body': {.3: (0, -.06, .02), .95: (0, -.06, .02)}, 'Nape': {.3: (14, 0, 0), .5: (12, 18, 0), .8: (12, -18, 0)}, 'Skull': {.3: (16, 0, 0), .4: (8, 8, 0), .5: (18, 12, 0), .6: (8, 4, 0), .7: (18, -6, 0), .8: (8, -12, 0), .9: (16, -8, 0)}, 'Jaw': {.3: (4, 0, 0), .45: (12, 0, 0), .6: (2, 0, 0), .75: (12, 0, 0)}, 'FrillL': {.25: (0, 18, 14), .95: (0, 18, 14)}, 'FrillR': {.25: (0, -18, -14), .95: (0, -18, -14)}, **{f'Foot{a}': {.12: f(f'Foot{a}', (0, 0, 0)), .3: f(f'Foot{a}', (-.06 * g, .10, .52)), .55: f(f'Foot{a}', (-.08 * g, .02, .58)), .75: f(f'Foot{a}', (-.05 * g, .06, .52)), .98: f(f'Foot{a}', (-.05 * g, .05, .45))} for a, g in (('L', 1), ('R', -1))}}, 1.35, near=2.4, far=8., cool=13., weight=.9, into=('Spring', 'Weave'))
    s.hop('Away', (-.2, -1.5), .58, .22, near=0., far=1.8, cool=3.8, weight=1.1, when='near', into=('Spring',))
    for n, g in (('RoundL', 1), ('RoundR', -1)): s.dash(n, {0: (0, 0, 0), .08: (0, 0, 12 * g), .3: (.8 * g, .15, 64 * g), .6: (2.3 * g, .9, 42 * g), .85: (2.9 * g, 2.1, -20 * g), 1.1: (2.6 * g, 2.7, -82 * g)}, 1.18, near=2.2, far=5.5, cool=6., weight=1.1, into=('Rake', 'Spring', 'Scythe'))
    return s.gaits(2.2, 2., period=.5)
def engine(R, S):
    s = Life(R, S, 3.1, 1.2, lean=.8)
    s.rush('Haul', 'ArmSweep', 3., .85, frm=.40, damage=25, minimum=2.6, cooldown=5.5, weight=1., armor=20, turn=70, push=2.6, note='gets all its iron moving and brings the arm with it')
    s.leap('Vault', 'Slam', 2.5, .42, frm=.45, fly=.52, damage=30, minimum=2.4, cooldown=9., weight=.7, turn=70, note='off both fists into the air, and down')
    s.steps((.2, -.06), .5, skip=('Bulwark', 'Vent'))
    st = R.stance; f = lambda n, d: tuple(np.asarray(st.get(n, (0, 0, 0)), float)[:3] + np.asarray(d, float))
    P = {a: {t0: f(a, (0, 0, 0)), t0 + .16: f(a, (0, -.10, .62)), t0 + .26: f(a, (0, -.12, .70)), t0 + .34: f(a, (0, -.14, 0)), t0 + .5: f(a, (0, -.14, 0)), t0 + .62: f(a, (0, -.08, .14)), t0 + .74: f(a, (0, 0, 0))} for a, t0 in (('FootL', .10), ('FootR', .40))}
    s.act('Pound', {**P, 'Skull': {.3: (-10, 10, 0), .6: (-10, -10, 0), 1.: (-6, 0, 0)}, 'Withers': {.34: (-6, 10, 5), .46: (4, 6, 0), .66: (-6, -10, -5), .78: (4, -6, 0)}, 'Body': {.44: (0, 0, -.04), .74: (0, 0, -.04)}}, 1.3, near=2.8, far=9., cool=13., weight=1., into=('Advance', 'Vault', 'Haul'))
    for n, g in (('SideL', 1), ('SideR', -1)): s.dash(n, {0: (0, 0, 0), .1: (0, 0, 0), .5: (.75 * g, .08, 0), .62: (.8 * g, .08, 0), 1.02: (1.5 * g, .2, -10 * g), 1.18: (1.5 * g, .2, -12 * g)}, 1.22, run=False, near=1.8, far=5., cool=4.2, weight=1.2, into=('Piston', 'ArmSweep', 'Hammerfall'))
    s.dash('Away', {0: (0, 0, 0), .1: (0, 0, 0), .5: (.1, -.8, 0), .6: (.1, -.8, 0), .95: (0, -1.3, 0), 1.05: (0, -1.3, 0)}, 1.08, run=False, near=0., far=2.4, cool=6., weight=.9, when='near', into=('Advance', 'Slam')); return s.gaits(1.3, 1.2, period=.72)
def crawler(R, S):
    s = Life(R, S, 5., .6); sway = lambda L, a, g=1: {b: {t: (0, a * m * g * sin(2 * pi * (t / .42 - ph)) * sin(pi * t / L), 0) for t in np.arange(0, L + .01, .04)} for b, ph, m in (('Withers', 0, 1), ('Spine', .12, .7), ('Tail', .4, 1.1), ('Tail2', .5, 1.2), ('Tail3', .6, 1.3))}
    s.rush('Sidewind', 'Snip', 4.1, .74, frm=.35, bend=(.9, -.8), turned=(6, 18), damage=15, minimum=2.6, cooldown=4.6, weight=1.1, turn=120, over=sway(1.1, 13), note='pours across the floor from side to side and the hooks arrive first')
    aa, q, r = S['Lash']['time']; a = .42 + aa * .75; L = a + q + r; p = way({0: (0, 0, 0), .05: (0, 0, 0), .40: (.1, -.75, 0), .5: (.1, -.8, 0), a + q * .4: (0, 2.6, 0), a + q: (0, 2.7, 0), L - .1: (0, 2.45, 0)}, L); s.lay('Coil', [(0, 'Guard', 0), (.40, 'Lash', aa * .22, 1., .2)], p, L, over={'Withers': {0: (0, 0, 0), .35: (-12, 16, 0), .55: (-8, -8, 0), a: (0, 0, 0)}}); s.blow('Coil', 'Lash', a, p, L, damage=18, minimum=1.4, cooldown=5., weight=.9, turn=100, note='draws off as if it had had enough, and is there again')
    s.steps((.26, -.12), .45, skip=('Curl', 'Descend'))
    for n, g in (('SnakeL', 1), ('SnakeR', -1)): s.dash(n, {0: (0, 0, 0), .06: (0, 0, 0), .36: (1.05 * g, .1, -8 * g), .66: (1.9 * g, .45, -26 * g), .8: (1.9 * g, .45, -30 * g)}, .82, run=False, near=1., far=5., cool=2.8, weight=1.3, into=('Snip', 'Scythe', 'Lash'), over=sway(.82, 12, g))
    s.act('Rise', {'Withers': {.3: (-38, 0, 0), .5: (-36, 14, 0), .8: (-36, -14, 0), 1.05: (-30, 0, 0)}, 'Spine': {.3: (-14, 0, 0), 1.: (-12, 0, 0)}, 'Skull': {.3: (34, 0, 0), .5: (32, 12, 8), .8: (32, -12, -8), 1.05: (26, 0, 0)}, 'JawL': {.3: (0, 26, 0), .42: (0, 4, 0), .55: (0, 26, 0), .67: (0, 4, 0), .8: (0, 28, 0), 1.1: (0, 10, 0)}, 'JawR': {.3: (0, -26, 0), .42: (0, -4, 0), .55: (0, -26, 0), .67: (0, -4, 0), .8: (0, -28, 0), 1.1: (0, -10, 0)}, **{f'Foot{i}{a}': {.1: (0, 0, 0), .3: (-.18 * g, -.05 - .05 * i, .55 - .22 * i), .6: (-.12 * g, -.12, .62 - .24 * i), .9: (-.18 * g, -.05, .55 - .22 * i), 1.2: (0, 0, 0)} for i in (0, 1) for a, g in (('L', 1), ('R', -1))}}, 1.35, {0: (0, 0, 0), .3: (0, 0, 0), .55: (.15, .1, 0), .85: (-.15, .2, 0), 1.35: (0, .25, 0)}, near=2., far=7., cool=13., weight=1., into=('Lash', 'Scuttle', 'Impale'))
    s.dash('Away', {0: (0, 0, 0), .06: (0, 0, 0), .5: (.35, -1.7, 8), .7: (.35, -1.75, 8)}, .74, run=False, near=0., far=1.8, cool=4., weight=1.1, when='near', into=('Lash', 'Scuttle'), over=sway(.74, 10))
    for n, g in (('RoundL', 1), ('RoundR', -1)): s.dash(n, {0: (0, 0, 0), .06: (0, 0, 0), .45: (1.4 * g, .3, -14 * g), .9: (2.7 * g, 1.7, -66 * g), 1.1: (2.75 * g, 1.9, -78 * g)}, 1.14, run=False, near=2., far=5., cool=6., weight=1.1, into=('Snip', 'Lash', 'Scythe'), over=sway(1.14, 12, g))
    return s.gaits(2.1, 1.9, period=.42)
WAKE = dict(hound=hound, scavenger=imp, skeleton=bones, knight=sword, brute=ogre, spider=spinner, broodmother=lambda R, S: spinner(R, S, 1.5, True), bat=wings, mimic=chest, crystalback=ram, burrower=mole, sentinel=engine, deepcrawler=crawler)
# How far it strays from the straight line as it comes on, metres.
WEAVE = dict(hound=.9, scavenger=.7, skeleton=.5, knight=.2, brute=.2, spider=1.1, broodmother=.8, bat=1.2, mimic=.6, crystalback=.3, burrower=1., sentinel=0., deepcrawler=1.1)
def wake(kind, m, R):
    # -> the creature with all its moves; its blows (STRIKES) grown by the new ones, what it does between them in R.antics.
    if getattr(m, 'AWAKE', False): S = {k: dict(v) for k, v in m.STILL.items()}
    else: m.STILL = {k: dict(v) for k, v in m.STRIKES.items()}; S = {k: dict(v) for k, v in m.STILL.items()}
    s = WAKE[kind](R, S); m.STRIKES = S; m.AWAKE = True; R.antics = s.A; R.weave = WEAVE[kind]; R.pace = getattr(R, 'pace', (0., 0.)); return R
