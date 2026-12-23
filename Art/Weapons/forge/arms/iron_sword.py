"""Iron Sword. The guild's arming sword: plain iron made by someone who knew his work, and kept by several owners since."""
from smith import *
import stuff as st


def guild(line):
    # The guild's stamp, one blow of a punch: an orb with a cross standing on it, a pellet to each side.
    line([(cos(a) * .40, -.52 + sin(a) * .40) for a in np.linspace(0, TAU, 30)], .17, True); line([(0, -.14), (0, .92)], .19); line([(-.44, .42), (.44, .42)], .19); [line([(s * .72, -.52), (s * .74, -.52)], .24) for s in (1, -1)]


mats = {'steel': st.steel(art=cut(Mark(guild, (0, .232), .0062, 1)), tone=.92, rough=.33, scale=.62, rust=.10, pits=.35), 'dark iron': st.steel(tone=.44, hue='b8b2aa', dark='1e1c1b', rough=.46, scale=.80, hammer=6e-5, grind=(500, 90, 500), rust=.22, pits=.5, edge=0), 'leather': st.leather('3f2a1c', '160d08', '7a5738')}


@arm('IronSword', mats)
def build(w):
    # Blade: broad at the hilt, one wide fuller to two thirds, point for the thrust.
    y = rows(.139, .792, 150, tip=.35, base=.1); half = pw(y, (.139, .0247), (.20, .0232), (.45, .0212), (.65, .0190), (.735, .0150), (.772, .0085), (.788, .0030), (.792, .0))
    th = pw(y, (.139, .0074), (.40, .0060), (.70, .0046), (.78, .0036), (.792, .001)); run = ease(y, .60, .53)
    w.add(blade(y, -half, half, th, 'steel', bevel=.0046, fullers=[(.5, .0078 * run ** .6, .0021 * run)], dull=ease(y, .222, .180), seed=4, name='blade', weight=1.0))
    # Cross: one bar, drawn down from a stout middle, tips upset and filed to a blunt fishtail that leans toward the point.
    w.add(quillons((0, .138, 0), [(0, 0, 0, .0125, .0150), (.018, .0002, 0, .0112, .0138), (.0245, .0002, 0, .0098, .0125), (.030, .0006, 0, .0072, .0098), (.055, .0020, 0, .0062, .0080), (.074, .0050, 0, .0072, .0072), (.086, .0085, 0, .0100, .0064), (.0905, .0100, 0, .0098, .0058)], 'dark iron', n=72, p=3.6))
    # the tongue that laps the shoulders of the blade, front and back
    for z in (1, -1):
        a = np.array([(-.0135, .146), (-.0125, .156), (-.0085, .166), (-.0035, .172), (0, .1745)]); L = np.c_[a, np.full(5, .0046 * z)]; L = spline(L, 14); R = L * (-1, 1, 1); w.add(slab(L, R, lambda u, v: .0008 + .0016 * (1 - abs(2 * u - 1)) ** .8, 'dark iron', ncol=13, name='tongue'))
    # Grip: wood under cord under leather; three risers so the hand does not slide.
    rx = lambda v: pw(v, (-.052, .0172), (-.02, .0160), (.02, .0165), (.07, .0195), (.124, .0185)) * 1.0; rz = lambda v: rx(v) * .84
    bump = lambda v: rx(v) + sum(.0026 * np.exp(-((np.asarray(v) - c) / .0042) ** 2) for c in (.028, .062, .096)); w.add(strap_wrap(-.050, .126, bump, 'leather', pitch=.0150, lift=.0012, sz=.84, n=40))
    w.add(collar(-.0565, -.047, .0185, .0160, 'dark iron'), collar(.1195, .1285, .0196, .0166, 'dark iron'))
    # Pommel: a chamfered wheel, peened over the tang.
    w.add(pommel_disc(-.0665 - .001, .0262, .0155, 'dark iron', stretch=1.06))
    w.add(lathe(round_corners([(0, -.0985), (.0050, -.0985), (.0068, -.0960), (.0072, -.0915), (.0, -.0900)], [0, .001, .001, 0, 0]) + (0, .0065), 'dark iron', n=8, name='peen'))
