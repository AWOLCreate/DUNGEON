# Where on each creature something burns, shines or smokes, and what. Written out for the game with:  python3 forge/fires.py
# A ribbon: (bone, place as it stands, what, width, height, colour, how much, out (which way it starts), when). when: 0 always, 1 only as it hunts or strikes, 2 as it strikes.
# A tenth word, 'stays': it is not dimmed when the creature fades into the dark.
# Sparks: ('ember', bone, place, spread, how many a second, colour, how long they live, when). Both sides: x given as ('+-', x).
import os, sys, json
FIRE, SMOKE, LIGHT, SPARK, GLINT = 0, 1, 2, 3, 4
OR, RED, COLD, GRAVE, RIFT, SHADE, TEAL, CURSE, GOLD, VENOM, SOOT, DARK = (3.2, 1.05, .18), (2.8, .42, .08), (1.15, .95, 3.2), (.42, 2.3, 1.05), (1.9, .55, 3.4), (.35, 1.5, 3.2), (.22, 2.4, 2.1), (2.0, .45, 3.0), (3.0, 1.9, .5), (.75, 2.2, .20), (.9, .62, .5), (.10, .42, .85)
def both(b, p, *r): return [(b + 'L', p, *r), (b + 'R', (-p[0], *p[1:]), *r)]
def pair(b, p, *r): return [(b, p, *r), (b, (-p[0], *p[1:]), *r)]
def eyes(b, p, hue, w=.05, l=.16, much=.8, when=1): return [x for x in pair(b, p, FIRE, w, l, hue, much, (.35, .6, .5), when)]
def lamp(b, p, hue, w=.05, much=.8, when=1, **k): return (b, p, LIGHT, w, w, hue, much, None, when)
AMBER, EMBER, WET, PALE = (2.4, 1.0, .22), (.75, .22, 1.2), (1.1, 1.05, .95), (.30, 1.25, 3.0)
# The break in the flank, on the right of all three hounds: light down in the cavity, and fire licking out of it.
def rift(y, z, x, hue, k=1., much=.75): return [('Spine', (-x * .35, y, z), LIGHT, .24 * k, .20 * k, hue, .55 * much, None, 0), ('Spine', (-x * .8, y - .03, z), FIRE, .10 * k, .24 * k, hue, much, (-.8, .25, .3), 0), ('Spine', (-x * .8, y + .05, z + .01), FIRE, .08 * k, .19 * k, hue, .8 * much, (-.7, .45, .3), 0), ('ember', 'Spine', (-x * .9, y, z), .06 * k, 4 * much, hue, 1.1, 0)]
# EYES of beasts/ancient.py and EYE of beasts/cursed.py, brought forward to the front of the socket.
EYES = dict(ancient=((.100, -.705, 2.180), (-.102, -.702, 2.183)), cursed=((-.192, -.735, 2.216),))
# SITES of beasts/cursed.py: where the glass breaks out of it, brought out to the nearest place outside the stone, how wide, and on which bone; and the tips of the great shards.
BROKEN = (('ArmL', (.700, .305, 1.835), .40), ('ArmL', (.566, .328, 2.089), .28), ('Chest', (.33, -.536, 1.788), .28), ('Chest', (.142, .349, 2.196), .28), ('ArmL', (.877, .23, 1.559), .24), ('ElbowL', (.932, -.154, 1.178), .30), ('PalmL', (.81, -.332, .619), .24), ('Head', (.069, -.714, 2.348), .15), ('Hip', (.516, -.128, 1.095), .18), ('ShinL', (.296, -.078, .552), .14))
TIPS = (('ArmL', (1.186, .25, 2.89)), ('Chest', (.34, .35, 2.64)), ('ElbowL', (1.63, .18, 1.35)), ('PalmL', (1.46, -.44, .75)))
CURSED = [(b, p, LIGHT, r * .9, r * .8, CURSE, .20, None, 0) for b, p, r in BROKEN] + [(b, p, GLINT, .16, .16, CURSE, .7, None, 0) for b, p in TIPS] + [('ember', 'ArmL', (.690, .315, 1.90), .18, 3, CURSE, 1.4, 0)]
# The tops of the crystals, how far up each stands.
FEET = ((.012, -.575, 1.414), (.036, -.219, 1.479), (-.033, .112, 1.399), (.032, .409, 1.383), (-.012, .737, 1.298))          # just outside the crust at the foot of each
CRYSTAL = ((-.53, 1.31, .28), (-.22, 1.35, .36), (.10, 1.30, .34), (.42, 1.26, .30), (.70, 1.20, .22))
FIRES = dict(
    sentinel=[('Vent', (x, -.69, z), FIRE, .10, .24, OR, .85, (0, -1, .35), 0) for x, z in ((-.11, 1.83), (.0, 1.88), (.11, 1.83), (-.05, 1.75), (.06, 1.75))] + [('Core', (0, -.40, 1.42), FIRE, .34, .34, OR, .8, (0, -.6, .8), 0), ('Core', (0, -.30, 1.50), LIGHT, .50, .36, OR, .35, None, 0),
        # The left flue is whole, the right one is shot away lower down.
        ('Core', (.215, .43, 2.72), SMOKE, .30, .60, SOOT, .9, None, 0), ('Core', (-.17, .43, 2.40), SMOKE, .26, .54, SOOT, .85, None, 0), ('Core', (.215, .43, 2.67), FIRE, .20, .42, OR, 1., None, 2), ('Core', (-.17, .43, 2.36), FIRE, .16, .34, OR, 1., None, 2), ('ember', 'Core', (.215, .43, 2.71), .06, 7, OR, 1.6, 0), ('ember', 'Vent', (0, -.68, 1.70), .12, 9, OR, 1.0, 0), ('ember', 'Vent', (0, -.70, 1.70), .16, 40, OR, .9, 2)] + pair('Skull', (.06, -.62, 2.255), FIRE, .07, .20, OR, .8, (.3, -.2, .8), 1),
    # Next to nothing: two sockets with something at the bottom.
    brute=[lamp('Head', p, OR, .050, .30) for p in ((.08, -.61, 2.16), (-.08, -.61, 2.16))],
    ancient=[lamp('Head', p, AMBER, .050, .5) for p in EYES['ancient']],
    # Only where the crystal breaks through (SITES in beasts/cursed.py), and in the one eye it has left.
    cursed=CURSED + [('Head', EYES['cursed'][0], FIRE, .045, .13, CURSE, .8, (-.35, .6, .5), 0)],
    knight=[('Head', (0, -.175, 1.753), LIGHT, .15, .08, COLD, .5, None, 0)] + pair('Head', (.038, -.165, 1.753), FIRE, .026, .065, COLD, .7, (.5, -.3, .5), 0) + [('ember', 'Head', (0, -.17, 1.755), .05, 3, COLD, 1.4, 1)],
    skeleton=[lamp('Head', (x, -.140, 1.562), GRAVE, .050, .6, 0) for x in (.030, -.030)] + pair('Head', (.030, -.135, 1.562), FIRE, .024, .075, GRAVE, .7, (.1, -.8, .5), 1),
    # Its right eye is blind.
    hound=rift(.015, .545, .10, RIFT, .9, .6) + [lamp('Skull', (.056, -.586, .744), RIFT, .045, .7), ('Skull', (.056, -.586, .744), FIRE, .018, .05, RIFT, .6, (.35, .6, .5), 1)],
    alpha=rift(.075, .515, .12, EMBER, .8, .4) + [lamp('Skull', (x, -.677, .673), AMBER, .042, .6) for x in (.069, -.069)],
    # Its eyes stay when the rest of it goes.
    shadow=rift(.045, .468, .09, PALE, .9, .6) + [(*lamp('Skull', (x, -.658, .624), SHADE, .052, .95, 0), 'stays') for x in (.057, -.057)] + pair('Skull', (.057, -.658, .624), FIRE, .018, .07, SHADE, .6, (.6, .9, .3), 1) + [('Withers', (.05, -.10, .66), SMOKE, .30, .55, DARK, .7, (.2, .9, .3), 0), ('Croup', (-.03, .34, .62), SMOKE, .28, .5, DARK, .65, (0, .9, .3), 0), ('Plume', None, SMOKE, .22, .45, DARK, .7, (0, 1, .2), 0)],
    crystalback=[(f'Crystal{i}', (0, y, z + h), GLINT, .20, .20, TEAL, .85, None, 0) for i, (y, z, h) in enumerate(CRYSTAL)] + [(f'Crystal{i}', p, LIGHT, .30, .24, TEAL, .14, None, 0) for i, p in enumerate(FEET)] + [(f'Crystal{i}', (0, y, z + .05), FIRE, .26, .62, TEAL, .8, None, 2) for i, (y, z, h) in enumerate(CRYSTAL)] + [('Nape', (0, -.785, .855), LIGHT, .34, .22, TEAL, .22, None, 0), ('ember', 'Crystal2', (0, .08, 1.5), .30, 4, TEAL, 1.8, 0)],
    # The pits it feels for warmth with, three to a side.
    deepcrawler=[lamp('Skull', (x * q, y, z), TEAL, w, .16, 0) for (x, y, z), w in (((.142, -1.408, .470), .034), ((.166, -1.378, .474), .028), ((.118, -1.430, .470), .024)) for q in (1, -1)],
    # No light of their own: a torch comes back out of the eye.
    bat=pair('Skull', (.046, -.262, .058), GLINT, .034, .034, WET, .5, None, 1),
    burrower=pair('Skull', (.158, -1.062, .997), GLINT, .040, .040, WET, .3, None, 1) + [('Skull', None, SMOKE, .34, .40, (.5, .38, .25), .35, None, 2)])
FACE = ('Skull', 'Head')
def told(kind, B):
    out = dict(name=kind, ribbons=[], sparks=[])
    for r in FIRES.get(kind, []):
        ember = r[0] == 'ember'; r = r[1:] if ember else r; b, p = r[:2]
        if b not in B: print('  no bone', b, 'on', kind); continue
        p = B[b][0] if p is None else p; o = [round(float(p[i] - B[b][0][i]), 4) for i in range(3)]
        if ember: out['sparks'].append(dict(bone=b, at=o, spread=r[2], rate=r[3], hue=list(r[4]), life=r[5], when=r[6]))
        else: d = r[7] or (0, 0, 1); out['ribbons'].append(dict(bone=b, at=o, kind=r[2], width=r[3], tall=r[4], hue=list(r[5]), much=r[6], out=list(d), when=r[8], stays=len(r) > 9))
    return out
if __name__ == '__main__':
    H = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [H, os.path.join(H, '..', 'beasts')]; import importlib
    J = dict(beasts=[told(k, importlib.import_module(k).B) for k in FIRES]); O = os.environ.get('BESTIARY_OUT'); p = os.path.join(O, 'game', 'Fires.json') if O else os.path.join(H, '..', '..', '..', 'Assets', 'Resources', 'World', 'Bestiary', 'Fires.json'); json.dump(J, open(p, 'w'), separators=(',', ':')); print(len(J['beasts']), 'creatures,', sum(len(b['ribbons']) for b in J['beasts']), 'ribbons,', sum(len(b['sparks']) for b in J['beasts']), 'springs of sparks')
