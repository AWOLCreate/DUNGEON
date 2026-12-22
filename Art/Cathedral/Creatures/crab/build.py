# The whole crab: shell, limbs, what stands on its back, its bones and what each piece hangs from.
#   python3 build.py [scale of the textures] [views]      a look at it
#   python3 build.py export <folder>                       its textures and body file (then ../toengine.py)
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from maker import *
import frame, shell, chapel
from frame import R as BONES, sway, guard, CLAW, BELL_AT, BELL_TURN, BELL_SIZE


def crab():
    own = shell.body(BONES) + shell.legs(BONES) + shell.claws(BONES, CLAW); load, lights = chapel.chapel(BELL_AT, BELL_TURN, BELL_SIZE); load = [p for p in load]
    # The altar cloth's loose end and the weed swing.
    if 'Sway_Cloth_0' not in BONES:
        c = next(p for p in load if p.name == 'altarcloth'); e = c.m.v; mid = lambda z: e[abs(e[:, 2] - z) < .09].mean(0) if (abs(e[:, 2] - z) < .09).any() else None; lo, hi = e[:, 2].min(), frame.RIM + .01; q = [e[(abs(e[:, 2] - z) < .10) & (e[:, 0] > 1.95)].mean(0) for z in np.linspace(hi, lo + .03, 5)]; sway('Cloth', q, 'ShellL')
        for i, p in enumerate([p for p in load if p.name.startswith('weed')]): sway(f'Weed{i}', p.line, p.bone)
        for i, (up, a, b) in enumerate((('Body', (-1.2, 0, 1.75), (1.2, 0, 1.75)), ('Thigh1L', frame.legs['1L'][0], frame.legs['1L'][1]), ('Thigh2L', frame.legs['2L'][0], frame.legs['2L'][1]))): guard(i, up, a, b)
    for p in load:
        if p.name == 'altarcloth': ch = along([f'Sway_Cloth_{i}' for i in range(4)], base='ShellL'); p.bone = lambda v, B, ix, ch=ch: np.where((v[:, 2] < frame.RIM + .02)[:, None] & (v[:, 0] > 2.0)[:, None], ch(v, B, ix), _named({'ShellL': 1.}, len(v), ix))
        elif p.name.startswith('weed'): i = int(p.name[4:]); p.bone = along([f'Sway_Weed{i}_0', f'Sway_Weed{i}_1'])
    return Creature('Crab', BONES, {'Shell': (own, 4096), 'Chapel': (load, 2048)}), lights
from maker import _named
GUARDS = [.95, .30, .30]


VIEWS = dict(three=((-7.2, -10.5, 5.2), (0, -.25, 2.2), (1100, 860), 8.6), front=((0, -12, 2.6), (0, 0, 2.2), (1200, 800), 8.6), face=((-1.2, -6, 4.4), (0, -.85, 2.35), (900, 760), 2.9), back=((6.5, 9.5, 6.0), (0, .2, 2.2), (1100, 860), 8.6), rose=((-1.6, -7, 3.9), (.5, .3, 3.5), (900, 900), 3.4), claw=((-6, -6, 3.0), (-1.9, -3.3, 1.5), (900, 700), 3.4), side=((-12, .5, 3.0), (0, -.2, 2.2), (1200, 760), 8.6), top=((-2, -5, 10), (0, 0, 2), (1000, 900), 8.8), legs=((-9, -4, 1.2), (-2.6, 0, 1.4), (1000, 700), 4.4))
def shots(C, names, out, P=None, ss=1, shadows=2048, **k): L = C.look(P); cv2.imwrite(out, np.concatenate([cv2.resize(im, (int(im.shape[1] * 800 / im.shape[0]), 800)) for im in (studio(L, e, a, res=r, ortho=o, ss=ss, shadows=shadows, **k) for e, a, r, o in (VIEWS[n] for n in names.split(',')))], 1))
if __name__ == '__main__' and sys.argv[1:2] == ['export']:
    C, lights = crab(); C.paint(); C.export(sys.argv[2], extra=dict(guards=GUARDS, lights=[list(map(float, p)) for p in lights]))
elif __name__ == '__main__':
    T = time.time(); C, lights = crab(); print(C.count(), round(time.time() - T, 1), flush=True); C.paint(float(sys.argv[1]) if len(sys.argv) > 1 else .5); print('painted', round(time.time() - T, 1), flush=True); [setattr(p, 'mat', None) for ps, _ in C.sheets.values() for p in ps]
    for n in (sys.argv[2] if len(sys.argv) > 2 else 'three,face').split(';'): shots(C, n, f'/tmp/crab_{n.split(",")[0]}.png')
    print('seen', round(time.time() - T, 1))
