# Where on each creature something burns, shines or smokes, and what. Written out for the game with:  python3 forge/fires.py
# A ribbon: (bone, place as it stands, what, width, height, colour, how much, out (which way it starts), when). when: 0 always, 1 only as it hunts or strikes, 2 as it strikes.
# Sparks: ('ember', bone, place, spread, how many a second, colour, how long they live, when). Both sides: x given as ('+-', x).
import os, sys, json
FIRE, SMOKE, LIGHT, SPARK, GLINT = 0, 1, 2, 3, 4
OR, RED, COLD, GRAVE, RIFT, SHADE, TEAL, CURSE, GOLD, VENOM, SOOT, DARK = (3.2, 1.05, .18), (2.8, .42, .08), (1.15, .95, 3.2), (.42, 2.3, 1.05), (1.9, .55, 3.4), (.35, 1.5, 3.2), (.22, 2.4, 2.1), (2.0, .45, 3.0), (3.0, 1.9, .5), (.75, 2.2, .20), (.9, .62, .5), (.10, .42, .85)
def both(b, p, *r): return [(b + 'L', p, *r), (b + 'R', (-p[0], *p[1:]), *r)]
def pair(b, p, *r): return [(b, p, *r), (b, (-p[0], *p[1:]), *r)]
def eyes(b, p, hue, w=.05, l=.16, much=.8, when=1): return [x for x in pair(b, p, FIRE, w, l, hue, much, (.35, .6, .5), when)]
HOUND = [('Spine', (0, -.05, .60), LIGHT, .26, .26, RIFT, .5, None, 0), ('Spine', (.05, -.10, .56), FIRE, .16, .34, RIFT, .75, (.7, .2, .2), 0), ('Spine', (-.05, .02, .56), FIRE, .16, .34, RIFT, .75, (-.7, .2, .2), 0), ('Spine', (0, .06, .66), FIRE, .14, .30, RIFT, .6, (0, .5, 1), 1), ('ember', 'Spine', (0, -.03, .62), .12, 5, RIFT, 1.1, 0)] + eyes('Skull', (.054, -.606, .766), RIFT, .028, .12, .8)
FIRES = dict(
    sentinel=[('Vent', (x, -.66, z), FIRE, .10, .24, OR, .85, (0, -1, .35), 0) for x, z in ((-.11, 1.83), (.0, 1.88), (.11, 1.83), (-.05, 1.75), (.06, 1.75))] + [('Core', (0, -.40, 1.42), FIRE, .34, .34, OR, .8, (0, -.6, .8), 0), ('Core', (0, -.30, 1.50), LIGHT, .50, .36, OR, .35, None, 0),
        ('Core', (.26, .06, 2.86), SMOKE, .34, 1.1, SOOT, .9, None, 0), ('Core', (-.36, .06, 2.62), SMOKE, .28, .9, SOOT, .85, None, 0), ('Core', (.26, .06, 2.80), FIRE, .22, .55, OR, 1., None, 2), ('Core', (-.36, .06, 2.56), FIRE, .18, .45, OR, 1., None, 2), ('ember', 'Core', (.26, .06, 2.84), .06, 7, OR, 1.6, 0), ('ember', 'Vent', (0, -.68, 1.70), .12, 9, OR, 1.0, 0), ('ember', 'Vent', (0, -.70, 1.70), .16, 40, OR, .9, 2)] + pair('Skull', (.06, -.62, 2.30), FIRE, .07, .20, OR, .8, (.3, -.2, .8), 1),
    brute=[('Jaw', (0, -.60, 2.08), LIGHT, .30, .22, OR, .7, None, 0), ('Jaw', (.06, -.63, 2.05), FIRE, .10, .24, OR, .8, (.2, -.9, .5), 1), ('Jaw', (-.06, -.63, 2.05), FIRE, .10, .24, OR, .8, (-.2, -.9, .5), 1), ('Jaw', (0, -.66, 2.05), FIRE, .16, .38, OR, 1., (0, -1, .4), 2), ('ember', 'Jaw', (0, -.66, 2.08), .07, 6, OR, 1.2, 1), ('ember', 'Jaw', (0, -.66, 2.08), .09, 30, OR, 1., 2)] + eyes('Head', (.086, -.575, 2.18), OR, .055, .17, .8),
    knight=[('Head', (0, -.09, 1.745), LIGHT, .17, .12, COLD, .9, None, 0)] + pair('Head', (.036, -.125, 1.75), FIRE, .040, .14, COLD, .85, (.5, -.3, .5), 0) + [('ember', 'Head', (0, -.10, 1.75), .06, 3, COLD, 1.4, 1)],
    skeleton=[('Chest', (0, .015, 1.24), LIGHT, .22, .26, GRAVE, .7, None, 0), ('Chest', (0, .01, 1.13), FIRE, .15, .32, GRAVE, .8, None, 0), ('Chest', (.03, .02, 1.17), FIRE, .09, .24, GRAVE, .6, None, 1), ('ember', 'Chest', (0, 0, 1.22), .08, 3, GRAVE, 1.5, 0)] + pair('Head', (.029, -.124, 1.557), FIRE, .028, .095, GRAVE, .85, (.1, -.8, .5), 0),
    hound=HOUND, alpha=HOUND + [('Skull', (0, -.42, .88), LIGHT, .22, .22, RIFT, .35, None, 1), ('Withers', (.05, -.18, .82), FIRE, .12, .34, RIFT, .6, (.2, .6, .7), 1), ('Withers', (-.05, -.06, .80), FIRE, .12, .34, RIFT, .6, (-.2, .6, .7), 1)],
    shadow=pair('Skull', (.055, -.606, .766), FIRE, .032, .20, SHADE, .85, (.7, .9, .3), 0) + [('Spine', (0, -.05, .60), LIGHT, .22, .22, SHADE, .45, None, 0), ('Withers', (.05, -.15, .74), SMOKE, .34, .70, DARK, .8, (.2, .9, .3), 0), ('Withers', (-.06, .0, .72), SMOKE, .32, .70, DARK, .8, (-.2, .9, .3), 0), ('Croup', (.03, .30, .70), SMOKE, .32, .6, DARK, .75, (0, .9, .3), 0), ('Plume', None, SMOKE, .28, .6, DARK, .8, (0, 1, .2), 0)] + both('Hock', (.098, .43, .22), SMOKE, .18, .32, DARK, .7, (0, .9, .2), 0) + both('Paw', (.112, -.26, .06), SMOKE, .18, .30, DARK, .7, (0, .9, .2), 0),
    ancient=[('Jaw', (0, -.60, 2.08), LIGHT, .30, .22, GRAVE, .6, None, 0), ('ember', 'Chest', (0, .1, 1.9), .5, 4, (.9, 1.7, .5), 2.2, 0)] + eyes('Head', (.086, -.575, 2.18), GRAVE, .05, .15, .7),
    cursed=[('Jaw', (0, -.60, 2.08), LIGHT, .30, .22, CURSE, .7, None, 0), ('Chest', (.14, .36, 1.98), FIRE, .22, .55, CURSE, .7, (.1, .4, 1), 0), ('Chest', (-.16, .34, 1.92), FIRE, .20, .5, CURSE, .7, (-.1, .4, 1), 0), ('Chest', (.12, .36, 2.2), GLINT, .22, .22, CURSE, .8, None, 0), ('Chest', (-.18, .32, 2.1), GLINT, .18, .18, CURSE, .8, None, 0), ('ember', 'Chest', (0, .36, 2.0), .22, 6, CURSE, 1.4, 0)] + eyes('Head', (.086, -.575, 2.18), CURSE, .06, .2, .9, 0),
    mimic=[('Core', (0, .05, .68), LIGHT, .55, .30, GOLD, .35, None, 0), ('Core', (.24, -.14, .80), GLINT, .13, .13, GOLD, .8, None, 0), ('Core', (-.15, -.12, .79), GLINT, .10, .10, GOLD, .8, None, 0), ('Core', (.0, .0, .60), SMOKE, .40, .55, (1.5, .3, .5), .4, None, 1)],
    crystalback=[(f'Crystal{i}', (0, y, z + h), GLINT, .20, .20, TEAL, .85, None, 0) for i, (y, z, h) in enumerate(((-.50, 1.31, .28), (-.20, 1.35, .36), (.14, 1.30, .34), (.45, 1.26, .30), (.74, 1.20, .22)))] + [(f'Crystal{i}', (0, y, z + .10), LIGHT, .30, .24, TEAL, .14, None, 0) for i, (y, z) in enumerate(((-.53, 1.31), (-.22, 1.35), (.10, 1.30), (.42, 1.26), (.70, 1.20)))] + [(f'Crystal{i}', (0, y, z + .05), FIRE, .26, .62, TEAL, .8, None, 2) for i, (y, z) in enumerate(((-.53, 1.31), (-.22, 1.35), (.10, 1.30), (.42, 1.26), (.70, 1.20)))] + [('ember', 'Crystal2', (0, .08, 1.5), .30, 4, TEAL, 1.8, 0)],
    deepcrawler=[('Skull', (0, -1.42, .42), LIGHT, .34, .24, TEAL, .4, None, 0), ('Spine', (0, -.3, .70), LIGHT, .40, .26, TEAL, .22, None, 0), ('Tail', (0, .4, .68), LIGHT, .40, .26, TEAL, .22, None, 0), ('ember', 'Spine', (0, -.2, .66), .30, 3, TEAL, 1.8, 0)],
    spider=[('Skull', (0, -.42, .30), SMOKE, .14, .22, VENOM, .6, (0, -.6, -.6), 2), ('ember', 'Skull', (0, -.42, .30), .04, 14, VENOM, .7, 2)],
    broodmother=[('Skull', (0, -.62, .46), SMOKE, .22, .34, VENOM, .7, (0, -.6, -.6), 2), ('Abdomen', (0, .55, .72), LIGHT, .8, .6, VENOM, .22, None, 0), ('ember', 'Skull', (0, -.62, .46), .06, 18, VENOM, .7, 2)],
    bat=eyes('Skull', (.0305, -.292, .050), OR, .016, .07, .7),
    burrower=[('Skull', None, SMOKE, .34, .40, (.5, .38, .25), .35, None, 2)])
FACE = ('Skull', 'Head')
def told(kind, B):
    out = dict(name=kind, ribbons=[], sparks=[])
    for r in FIRES.get(kind, []):
        ember = r[0] == 'ember'; r = r[1:] if ember else r; b, p = r[:2]
        if b not in B: print('  no bone', b, 'on', kind); continue
        p = B[b][0] if p is None else p; o = [round(float(p[i] - B[b][0][i]), 4) for i in range(3)]
        if ember: out['sparks'].append(dict(bone=b, at=o, spread=r[2], rate=r[3], hue=list(r[4]), life=r[5], when=r[6]))
        else: d = r[7] or (0, 0, 1); out['ribbons'].append(dict(bone=b, at=o, kind=r[2], width=r[3], tall=r[4], hue=list(r[5]), much=r[6], out=list(d), when=r[8]))
    return out
if __name__ == '__main__':
    H = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [H, os.path.join(H, '..', 'beasts')]; import importlib
    of = dict(alpha='hound', shadow='hound', ancient='brute', cursed='brute'); J = dict(beasts=[told(k, importlib.import_module(of.get(k, k)).B) for k in FIRES]); p = os.path.join(H, '..', '..', '..', 'Assets', 'Resources', 'World', 'Bestiary', 'Fires.json'); json.dump(J, open(p, 'w'), separators=(',', ':')); print(len(J['beasts']), 'creatures,', sum(len(b['ribbons']) for b in J['beasts']), 'ribbons,', sum(len(b['sparks']) for b in J['beasts']), 'springs of sparks')
