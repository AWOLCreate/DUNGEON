# The Grave Spider: eats what the dead leave. Long, low and hairy, a skull's face in pale down across its back, two great red eyes and six
# small. Built once in its own measure (hips .36 m up); the Broodmother (broodmother.py) is the same animal grown old, a half larger and laden.
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'forge'))
from parts import *
import mats
from walker import *
HIP = [V(.095, -.175, .375), V(.125, -.105, .370), V(.125, -.025, .370), V(.095, .045, .375)]
KNEE = [V(.33, -.44, .64), V(.51, -.18, .655), V(.51, .13, .64), V(.34, .39, .66)]
TIP = [V(.58, -.77, .0), V(.90, -.31, .0), V(.91, .24, .0), V(.61, .74, .0)]
def tars(i): a, b = KNEE[i], TIP[i]; o = unit((b - a) * (1, 1, 0)); return lerp(a, b, .56) + o * .055 + V(0, 0, .045)
def rot(d, a): d = unit(d); return axis(d, a)
def make(name, K, mother=False):
    B = {}; L_ = 'LR'; M = lambda sg: V(sg, 1, 1)
    def bone(k, at, up=None): B[k] = (V(*at) * K, up)
    bone('Rig', (0, 0, 0)); bone('Core', (0, -.02, .38), 'Rig'); bone('Abdomen', (0, .115, .405), 'Core'); bone('Skull', (0, -.20, .385), 'Core'); bone('Fang', (0, -.415, .262), 'Skull')
    for q, sg in (('L', 1), ('R', -1)):
        bone('Chel' + q, V(.036, -.315, .375) * M(sg), 'Skull'); bone('Claw' + q, V(.046, -.425, .262) * M(sg), 'Chel' + q); bone('Palp' + q, V(.070, -.300, .350) * M(sg), 'Skull'); bone('Palp2' + q, V(.135, -.455, .430) * M(sg), 'Palp' + q)
        for i in range(4): bone(f'Leg{i}{q}', HIP[i] * M(sg), 'Core'); bone(f'Shin{i}{q}', KNEE[i] * M(sg), f'Leg{i}{q}'); bone(f'Tars{i}{q}', tars(i) * M(sg), f'Shin{i}{q}'); bone(f'Foot{i}{q}', TIP[i] * M(sg), f'Tars{i}{q}')
    # ---- Flesh, in its own measure -------------------------------------------------------------------------------------------------
    fat = 1.18 if mother else 1.; AC = V(0, .455 if not mother else .52, .520 if not mother else .550); AR = V(.205, .315, .190) if not mother else V(.285, .385, .265)
    def carapace(s):
        s.ball('Core', (0, -.060, .392), (.148, .178, .078), .03); s.limb('Skull', [(0, -.13, .405, .098, .072), (0, -.22, .412, .088, .076), (0, -.300, .400, .074, .066)], .035); s.ball('Core', (0, -.05, .350), (.105, .145, .045), .03)
        s.line([(0, -.10, .47), (0, -.035, .474), (0, .03, .46)], .012, .012, sym=False)
        for a in (.50, 1.05, 1.65, 2.25): d = V(sin(a), -cos(a), 0); s.line([V(0, -.035, .47) + d * .03, V(0, -.045, .46) + d * .085, V(0, -.055, .42) + d * .150], .012, .0065)
        s.line([(.012, -.12, .485), (.060, -.175, .475), (.098, -.23, .43)], .010, .007)
        s.limb('Skull', [(.085, -.235, .425, .012), (.070, -.300, .438, .012), (.030, -.340, .446, .010), (0, -.342, .447, .008)], .026, sym=True)
        for x, y, z, r in EYES: s.ball(None, (x, y - .004, z), (r * 1.02,) * 3, .006, op=1, sym=True); s.limb('Skull', [(*(V(x, y, z) + V(-r * 1.1, .004, 0)), r * .30), (*(V(x, y, z) + V(0, -.0, r * 1.15)), r * .36), (*(V(x, y, z) + V(r * 1.1, .006, 0)), r * .30)], .005, sym=True)
        for i in range(4): h = HIP[i]; o = unit(KNEE[i] * (1, 1, 0) - h * (1, 1, 0)); s.limb(f'Leg{i}L', [(*(h - o * .03 - (0, 0, .008)), .036), (*(h + o * .020 - (0, 0, .004)), .036), (*(h + o * .050 + (0, 0, .004)), .031)], .014, sym=True)
    def leg(s, i, sym=True):
        # Seven joints as a spider has them: a bowed thigh, deeper than wide and flared to a hood over the knee; the knee its own short horny cap; a fluted
        # shank flared at its end; and two slim last joints with a waist between them. The forelegs, which strike, are the heavier.
        h, k, t, f = HIP[i], KNEE[i], tars(i), TIP[i]; o = unit((k - h) * (1, 1, 0)); u = V(0, 0, 1); w = fat * ((1.12, 1., .94, 1.04) if not mother else (1.42, 1.08, .96, 1.06))[i]; b = f'Leg{i}L'; a = h + o * .062 + u * .012; c = unit(k - a); d = unit(t - k); e = unit(f - t); side = unit(np.cross(c, u)); top = unit(np.cross(side, c)); out = unit(c - d); along = lambda q, r, v: lerp(q, r, v)
        F = lambda v, up=0., r=.03, r2=None: (*(along(a, k, v) + top * up), r * w, (r2 or r) * w)
        s.limb(b, [(*(h + o * .040), .025 * w), (*(h + o * .056 + u * .006), .029 * w), (*(a + c * .012), .021 * w)], .004, sym=sym)
        s.limb(b, [F(.04, .000, .020), F(.14, .006, .028, .033), F(.34, .017, .031, .043), F(.56, .018, .028, .037), F(.76, .010, .022, .027), F(.86, .008, .0225, .027), F(.925, .008, .0245, .029), F(.945, .008, .0245, .029)], .005, wide=side, sym=sym, n=22)
        s.limb(b, [(*(k - c * .058 + top * .004), .0225 * w, .0265 * w), (*(k - c * .030 + out * .006), .0215 * w, .0255 * w), (*(k + out * .009), .0205 * w, .0240 * w), (*(k + d * .034 + out * .007), .0200 * w, .0235 * w), (*(k + d * .066 + out * .002), .0175 * w, .0205 * w)], .010, wide=side, sym=sym, n=18)
        for g in (1, -1): s.line([x for x in s.on([k - c * .040 + side * g * .03 * w + out * .012, k + side * g * .03 * w - out * .010, k + d * .040 + side * g * .03 * w + out * .008])[0]], .0050, .0042)
        ds = unit(np.cross(d, u)); dt = unit(np.cross(ds, d)); S = lambda v, r, r2=None, up=0.: (*(along(k, t, v) + dt * up), r * w, (r2 or r) * w)
        s.limb(f'Shin{i}L', [S(.11, .0175, .020), S(.22, .023, .027, .002), S(.36, .029, .032, .005), S(.60, .023, .026, .003), S(.80, .0175, .019), S(.90, .019, .021), S(.955, .0235, .025)], .004, wide=ds, sym=sym, n=22)
        s.limb(f'Tars{i}L', [(*(t - d * .004), .0165 * w), (*(t + e * .030), .0190 * w), (*lerp(t, f, .30), .0150 * w), (*lerp(t, f, .52), .0126 * w), (*lerp(t, f, .68), .0124 * w), (*lerp(t, f, .73), .0104 * w), (*lerp(t, f, .79), .0112 * w), (*lerp(t, f, .93), .0090 * w), (*(f + (0, 0, .012)), .0068 * w)], .003, sym=sym, n=24)
        # Flutes down the thigh and the shank, and the rings where the hide creases.
        cut = lambda q, wide, deep: s.line([x for x in s.on(q)[0]], wide, deep)
        for g in (1, -1):
            cut([along(a, k, v) + top * .055 * w + side * g * .024 * w for v in (.14, .26, .40, .56, .70)], .0065, .0075); cut([along(a, k, v) + side * g * .055 * w + top * .008 for v in (.14, .26, .40, .56, .70)], .0065, .0065)
            cut([along(k, t, v) + dt * .045 * w + ds * g * .022 * w for v in (.22, .34, .48, .64, .80)], .0055, .0060); cut([along(k, t, v) + ds * g * .045 * w - dt * .010 for v in (.22, .34, .48, .64, .80)], .0055, .0055)
        for v in (.775, .825): cut([along(a, k, v) + side * .05 * sin(x) * w + top * .05 * cos(x) * w for x in (-1.6, -.8, 0, .8, 1.6)], .0045, .0045)
    def face(s):
        for q in (1,):
            a, b = V(.036, -.320, .385), V(.046, -.418, .268); j_ = 1.26 if mother else 1.08; s.limb('ChelL', [(*(a + (0, .03, .0)), .034, .036), (*(a + V(0, -.004, .006)), .036 * j_, .043 * j_), (*(lerp(a, b, .5) + V(0, -.010, 0)), .037 * j_, .044 * j_), (*b, .025, .031 * j_)], .006, sym=True, n=13); [s.ball('ChelL', lerp(a, b, .93) + V(-.012 + .008 * i_, .018, -.014), (.006, .006, .012), .003, sym=True) for i_ in range(3)]; s.line([lerp(a, b, .2) + V(-.02, -.05, 0), lerp(a, b, .9) + V(-.012, -.04, 0)], .006, .004)
            p, m, k, t = V(.070, -.300, .350), V(.105, -.385, .375), V(.135, -.455, .430), V(.120, -.560, .300); s.limb('PalpL', [(*p, .022), (*m, .020), (*k, .0165)], .008, sym=True); s.limb('Palp2L', [(*(k + unit(t - k) * .008), .0165), (*lerp(k, t, .30), .019), (*lerp(k, t, .62), .0155), (*lerp(k, t, .70), .019), (*lerp(k, t, .92), .020), (*(t + unit(t - k) * .03), .010)], .005, sym=True, n=15)
        s.limb('Skull', [(0, -.300, .352, .026, .018), (0, -.345, .330, .018, .014)], .012); s.limb('PalpL', [(.045, -.300, .345, .020), (.028, -.355, .315, .014)], .01, sym=True)
    def abdomen():
        s = Sculpt(.03); s.limb('Abdomen', [(0, .110, .405, .030), (0, .165, .425, .036)], .02); s.ball('Abdomen', AC, AR, .05); s.ball('Abdomen', AC + V(0, -AR[1] * .55, .0), AR * V(.72, .55, .80), .06); s.ball('Abdomen', AC + V(0, AR[1] * .62, -.03), AR * V(.62, .48, .66), .06)
        g = lambda a, y: s.on([AC + V(sin(a) * AR[0] * 1.3, y * AR[1], cos(a) * AR[2] * 1.3)])[0][0]
        for y in (-.45, -.18, .10, .36): s.ball(None, g(.42, y), (.012, .014, .012), .012, op=1, sym=True)
        s.limb('Abdomen', [(*(g(0, y) - V(0, 0, r * .62)), r * 1.25, r) for y, r in ((-.72, .020), (-.45, .034), (-.10, .040), (.25, .032), (.55, .016))], .022)
        for y in (-.52, -.30, -.08, .14): s.line([g(.20, y), g(.62, y - .07), g(1.10, y - .16), g(1.55, y - .20)], .013, .0062)
        # Where it hangs from the waist the hide is drawn together in pleats, and again round the spinnerets.
        end = lambda a, z, y: s.on([AC + V(sin(a) * sin(z) * AR[0], y * cos(z) * AR[1], cos(a) * sin(z) * AR[2]) * 1.2])[0][0]
        for i in range(13): a = (i - 6) * .46 + .12 * (i % 2); s.line([end(a, z, -1) for z in ((.42, .62, .84, 1.02), (.38, .55, .72))[i % 2]], .014, .0075, sym=False)
        for i in range(11): a = (i - 5) * .50; s.line([end(a, z, 1) for z in (.34, .52, .70)], .011, .0055, sym=False)
        for v in (1.75, 1.98, 2.20): s.line([g(v, y) for y in (-.45, -.20, .05, .30, .52)], .012, .0055)
        for y in (.30, .46, .60, .73): s.line([g(0, y), g(.7, y - .05), g(1.45, y - .16)], .016, .007)
        for j, (x, y, z, r) in enumerate(((.020, .030, .030, .017), (.034, .010, .046, .012), (.012, .012, .010, .009))): c = AC + V(0, AR[1] * 1.04, -AR[2] * .42); s.limb('Abdomen', [(*(c + (x, -.035, z - .02)), r * 1.1), (*(c + (x * 1.2, y, z - .035)), r), (*(c + (x * 1.1, y + .030, z - .045)), r * .5)], .008, sym=True)
        # Underneath: the furrow behind the waist, two breathing slits, and the paired cords that hang the belly from its middle.
        u = lambda x, y: s.on([AC + V(x * AR[0], y * AR[1], -AR[2] * 1.3)])[0][0]; s.line([u(0, -.46), u(.25, -.45), u(.52, -.50), u(.75, -.58)], .010, .0080); s.line([u(.22, -.62), u(.40, -.60), u(.56, -.66)], .008, .0070); s.line([u(.22, -.72), u(.38, -.70)], .007, .0050)
        for y in (-.20, .05, .30, .52): s.line([u(.0, y - .03), u(.20, y), u(.45, y - .02), u(.80, y - .10)], .014, .0050)
        s.line([u(.17, y) for y in (-.40, -.10, .20, .50)], .012, .0065)
        if mother:
            r = np.random.default_rng(5)
            for i in range(26): a, y = r.uniform(-1.9, 1.9), r.uniform(-.55, .75); p, n = s.on([AC + V(sin(a) * AR[0] * 1.3, y * AR[1], cos(a) * AR[2] * 1.3)]); s.ball('Abdomen', p[0], r.uniform(.018, .042), .028)
            for y in (-.62, -.34, -.04, .26): s.limb('Abdomen', [(*(g(.16, y) - V(0, 0, .010)), .030, .012), (*(g(.55, y + .04)), .036, .012), (*(g(1.05, y + .10)), .020, .008)], .012, sym=True, wide=(0, 1, 0))
        return s
    def body():
        s = Sculpt(.02); carapace(s); face(s); [leg(s, i) for i in range(4)]; return s
    # ---- Pieces: everything below is made in its own measure and grown by K at the end ---------------------------------------------
    sc = lambda s: s.scaled(K)
    def of(n, s, step, mat, faces, b, **k): return Piece.of(n, sc(s).field(step * K), MAT[mat], faces, b if not isinstance(b, Sculpt) else sc(b), **k)
    def mk(n, m, mat, b, **k): return Piece(n, m[0] * K, m[1], MAT[mat], b, **k)
    def bristles(bd, ab):
        r = np.random.default_rng(3); out = {}; put = lambda b, m: out.setdefault(b, []).append(m); need = lambda p, d, l, w, c=.25: swept([(*(p - d * l * .1), w), (*(p + d * l * .5 + V(0, 0, -c * l * .10)), w * .62), (*(p + d * l + V(0, 0, -c * l * .4)), w * .06)], 3, (1, .3, 0))
        for i in range(4):
            for q, sg in (('L', 1), ('R', -1)):
                h, k, t, f = HIP[i], KNEE[i], tars(i), TIP[i]
                for b, a, e, n, l in ((f'Leg{i}', lerp(h, k, .22), k, 30, .050), (f'Shin{i}', k, t, 34, .056), (f'Tars{i}', t, f, 26, .034)):
                    d = unit(e - a); x = unit(np.cross(d, (0, 0, 1))); y = np.cross(x, d)
                    for j in range(n): u = (j + r.uniform(.2, .8)) / n; w = r.uniform(0, 2 * pi); o = unit(x * cos(w) + y * sin(w)); p = lerp(a, e, u) + o * .014 * fat; g = unit(o * 1.0 + d * r.uniform(.5, 1.0)); z = l * r.uniform(.6, 1.25); z = min(z, max(0, p[2] - .004) / max(1e-3, .4 * .25 - g[2])) if g[2] < .1 else z; put(b + q, need(p * M(sg), g * M(sg), z, .0024)) if z > .008 else None
        q = r.normal(size=(300, 3)); q /= np.linalg.norm(q, axis=1, keepdims=True); q = q[(q[:, 2] > -.45) & (q[:, 1] < .93)]
        for p, n in zip(*ab.on(AC + q * AR * 1.25)): put('Abdomen', need(p, unit(n + V(0, r.uniform(.4, 1.0), 0)), r.uniform(.035, .090), .0026))
        for p, n in zip(*bd.on([V(.17 * sin(a), r.uniform(-.33, .08), .52) for a in r.uniform(-1.3, 1.3, 54)])): put('Skull' if p[1] < -.15 else 'Core', need(p, unit(n + V(0, r.uniform(-.6, .4), .2)), r.uniform(.03, .06), .0022))
        for q, sg in (('L', 1), ('R', -1)):
            for _ in range(14): u = r.uniform(0, 1); w = r.uniform(0, 2 * pi); p = lerp(V(.135, -.455, .430), V(.120, -.575, .285), u); o = V(cos(w), .3, sin(w)); put('Palp2' + q, need((p + o * .012) * M(sg), unit(o + V(0, -.6, -.5)) * M(sg), r.uniform(.02, .04), .0018))
            for _ in range(9): u = r.uniform(.1, .95); p = lerp(V(.036, -.320, .385), V(.046, -.418, .268), u); o = unit(V(r.uniform(-.5, 1), -1, r.uniform(-.2, .6))); put('Chel' + q, need((p + o * .034) * M(sg), unit(o + V(0, 0, -.5)) * M(sg), r.uniform(.02, .038), .0018))
        return [mk('hair', joined(*m), 'hair', b, thin=True) for b, m in out.items()]
    def spines():
        # The stout spines a hunting spider pins its food with: in pairs under the shank, one pair at the knee of the thigh, moving with the joint.
        out = []
        for q, sg in (('L', 1), ('R', -1)):
            for i in range(4):
                h, k, t = HIP[i], KNEE[i], tars(i); d = unit(t - k); x = unit(np.cross(d, (0, 0, 1))); n = unit(np.cross(x, d)); c = unit(k - h); m = []
                for u, l in ((.30, .050), (.50, .058), (.70, .052), (.93, .040)):
                    for g in (1, -1): p = lerp(k, t, u) + (x * g * .017 - n * .012) * fat; m.append(fang(p * M(sg), unit(x * g * .75 - n * .65 + d * .95) * M(sg), l * fat, .0050 * fat, tuple(d * M(sg) * .12), 5))
                out.append(mk('spine', joined(*m), 'horn', f'Shin{i}{q}'))
                m = [fang((k - c * .045 + (x * g * .024 + V(0, 0, .010))* fat) * M(sg), unit(x * g + V(0, 0, .5) + c * .5) * M(sg), .036 * fat, .0048 * fat, (0, 0, 0), 5) for g in (1, -1)]; out.append(mk('spine', joined(*m), 'horn', f'Leg{i}{q}'))
        return out
    def build(size=2048, fine=.0044, layout=True):
        bd, ab = body(), abdomen(); ps = [of('shell', bd, fine, 'chitin', 15000 if not mother else 17000, bd), of('abdomen', ab, fine * 1.25, 'belly', 4200 if not mother else 7500, 'Abdomen')]
        for q, sg in (('L', 1), ('R', -1)):
            ps.append(mk('fang', swept([(*(V(.046, -.408, .285) * M(sg)), .0170, .019), (*(V(.047, -.436, .245) * M(sg)), .0185, .020), (*(V(.044, -.445, .200) * M(sg)), .0135, .015), (*(V(.036, -.430, .150) * M(sg)), .0080, .009), (*(V(.026, -.400, .112) * M(sg)), .0010, .0012)], 12, (1, 0, 0), 15), 'fang', 'Claw' + q, dense=1.3))
            for x, y, z, r in EYES: ps.append(mk('eye', orb(V(x, y, z) * M(sg), unit(V(x * 2.2, -.12, .02) * M(sg)), r, 14 if r > .012 else 9, 9 if r > .012 else 6), 'eye', 'Skull', dense=1.2))
            for i in range(4):
                f = TIP[i]; e = unit(f - tars(i)); o = unit(f * (1, 1, 0)); x = V(-o[1], o[0], 0)
                for g in (1, -1): p = f + V(0, 0, .014) + x * g * .004; ps.append(mk('claw', swept([(*((p - e * .006) * M(sg)), .0048), (*((p + o * .012 + x * g * .004 + V(0, 0, .002)) * M(sg)), .0040), (*((p + o * .024 + x * g * .006 + V(0, 0, -.010)) * M(sg)), .0008)], 6, (0, 0, 1), 6), 'fang', f'Foot{i}{q}'))
        ps += bristles(bd, ab) + spines(); ps += laden(bd, ab) if mother else []; return Beast(name, B, ps, size, sc(bd), .010 * K, 5) if layout else ps
    def laden(bd, ab):
        # Old: horned along the head and thighs, eggs under the skin of its flanks in nets of silk, its last brood riding on its back, and a head it has not finished with.
        r = np.random.default_rng(8); out = []; on = lambda a, y: tuple(x[0] for x in ab.on([AC + V(sin(a) * AR[0] * 1.35, y * AR[1], cos(a) * AR[2] * 1.35)]))
        for sg in (1, -1):
            for x, y, z, d, l, w in ((.045, -.285, .470, (.35, -.55, 1), .105, .0145), (.078, -.215, .468, (.75, -.25, 1), .130, .0165), (.105, -.125, .452, (1, .05, .9), .105, .0150), (.115, -.030, .445, (1, .35, .8), .080, .0130)): out.append(mk('horn', fang(V(x, y, z) * M(sg), V(*d) * M(sg), l, w, V(-.10 * sg, .30, .10), 8), 'horn', 'Skull' if y < -.15 else 'Core'))
            for i in range(4):
                h, k = HIP[i], KNEE[i]
                for u in (.45, .68, .90): p = lerp(h, k, u) + V(0, 0, .040); out.append(mk('spur', fang(p * M(sg), unit(V(0, 0, 1) + unit(k - h) * .35) * M(sg), .050 + .018 * (u > .8), .0095, (0, 0, 0), 6), 'horn', f'Leg{i}' + 'LR'[sg < 0]))
        eggs = []; net = []
        for sg in (1, -1):
            c = 1.28
            for i in range(17): a, y = c + r.uniform(-.42, .42), .22 + r.uniform(-.30, .30); p, n = on(sg * a, y); R = r.uniform(.017, .034) * (1.55 if i % 5 == 0 else 1); m = orb(p + n * R * .30, n, R, 12, 9); d = unit(n + r.normal(0, .5, 3)); q = m[0] - p; eggs.append((m[0] + d * (q @ d)[:, None] * r.uniform(-.12, .30) + unit(np.cross(d, n)) * .10 * (np.sin(q @ d / R * 2.2) * R)[:, None], m[1]))
            for i in range(11): a0, y0 = c + .62 * cos(i * .571), .22 + .44 * sin(i * .571); a1, y1 = c + .62 * cos(i * .571 + 2.5), .22 + .44 * sin(i * .571 + 2.5); q = [on(sg * lerp(a0, a1, u), lerp(y0, y1, u)) for u in np.linspace(0, 1, 9)]; net.append(swept([(*(p + n * (.004 + .046 * sin(pi * j / 8))), .0022) for j, (p, n) in enumerate(q)], 4))
        out += [mk('egg', m, 'egg', 'Abdomen', dense=.8) for m in eggs]; out.append(mk('net', joined(*net), 'silk', 'Abdomen'))
        for i in range(13):       # the brood
            a, y = r.uniform(-.75, .75), -.55 + 1.25 * i / 12; p, n = on(a, y); z = r.uniform(.75, 1.25); f = unit(V(r.normal(0, .8), -1, 0)); f = unit(f - n * (f @ n)); x = np.cross(f, n); at = lambda u, v, w: p + (x * u + f * v + n * (w + .004)) * z; m = [lathe([(0, -.026), (.014, -.020), (.020, -.004), (.017, .012), (0, .024)], at(0, -.026, .020), -f, 8), lathe([(0, -.014), (.010, -.010), (.012, 0), (.008, .010), (0, .014)], at(0, .012, .016), f, 7)]
            for sg in (1, -1):
                for j, g in enumerate((.9, .35, -.25, -.85)): k = V(sg * .034, .010 + g * .022, .036); e = V(sg * .060, .008 + g * .050, .000); m.append(swept([(*at(sg * .008, .010 + g * .006, .016), .0026), (*at(*k), .0024), (*at(*e), .0008)], 4))
            out.append(mk('young', joined(*m), 'young', 'Abdomen', dense=.9))
        import skeleton
        sk = Sculpt(.02); skeleton.skull(sk); g = sk.field(.0042); q = Piece.of('skull', g, MAT['bone'], 1500, 'Abdomen', dense=.9); c = skeleton.J('Head') + V(0, -.03, .06); p, n = on(.0, -.80); F = np.stack([V(1, 0, 0), -n, unit(np.cross(V(1, 0, 0), -n))], 1) @ ry(.22); z = .95; at = p + n * .050
        for k in ('v', 'hv'): setattr(q, k, (((getattr(q, k) - c) @ F.T * z + at) * K).astype(np.float32))
        q.n, q.hn = (q.n @ F.T).astype(np.float32), (q.hn @ F.T).astype(np.float32); out.append(q); w = []
        for i in range(12): a = i * pi / 6; d = V(cos(a), 0, 0) + unit(np.cross(n, (1, 0, 0))) * sin(a); e, m = on(.55 * cos(a), -.80 + .42 * sin(a)); w.append(swept([(*(at + n * .055 * (1 - .3 * (i % 3)) + d * .035), .0024), (*(at + d * .085 + n * .02), .0022), (*(e - m * .003), .0040)], 4, n=7))
        out.append(mk('bind', joined(*w), 'silk', 'Abdomen')); return out
    # ---- What it is made of ------------------------------------------------------------------------------------------------------
    pts = np.array([p for i in range(4) for p in (KNEE[i], tars(i), lerp(tars(i), TIP[i], .74), HIP[i] + V(.03, 0, 0))])
    dk, md, lt, pale = (srgb(c) for c in (('17100d', '3a2519', '8a5a34', 'b9a583') if not mother else ('140d10', '34202a', '7d4a3a', 'c2ab8c')))
    def fuzz(P, N, d, f): e = np.cross(N, d); e /= np.maximum(np.linalg.norm(e, axis=1, keepdims=True), 1e-6); return fbm(np.stack([(e * P).sum(1) * f, (P * d).sum(1) * f * .07, P[:, 2] * f * .3], 1), 3, 4)
    def chitin(m):
        P, N = m['P'] / K, m['N']; n, big = fbm(P * 40, 4, 2), fbm(P * 11, 4, 1); q = np.abs(P * (1, 0, 0)) + P * (0, 1, 1); D = cKDTree(pts).query(q)[0]; out = smooth(np.abs(P[:, 0]), .13, .18); r = np.linalg.norm(q[:, :2] - [0, -.05], axis=1); d = np.stack([np.sign(P[:, 0]) * .8, np.sign(P[:, 1] + .05) * .5, -.5 * np.ones(len(P))], 1); d /= np.linalg.norm(d, axis=1, keepdims=True); h = fuzz(P, N, d, 620.); band = smooth(D + n * .012, .052, .020) * out
        c = mix(dk, md, np.clip(.42 + big * .7 + h * .55 + n * .2, 0, 1)); c = mix(c, lt, np.clip(band * .75 + h * band * .6, 0, .9)); c = mix(c, lt * 1.05, np.clip(mats.edge(m, .1, .8) * .35 + smooth(h, .25, .55) * .35, 0, .7)); ring = smooth(abs(np.linalg.norm(P[:, :2] * (1, .85) - [0, -.055], axis=1) - .135), .018, .004) * (P[:, 2] > .37) * (1 - out); c = mix(c, pale, np.clip(ring * (.5 + n), 0, .7)); mid = smooth(abs(P[:, 0]), .030, .012) * (P[:, 1] > -.28) * (1 - out) * (N[:, 2] > .3); c = mix(c, pale * .8, np.clip(mid * (.55 + n * 1.2), 0, .6)); c = mix(c, dk * .3, np.clip(mats.pit(m) * .8 + mats.grime(m, .35), 0, .9))
        return dict(col=c, rough=np.clip(.62 + .20 * smooth(h, -.1, .4) + .12 * n - .16 * mats.edge(m) * smooth(n, .0, .3) + .1 * mats.grime(m), .34, .95), H=(.0013 * h + .0006 * n - .0006 * smooth(cells(P * 210, 6)[0], .30, .12)) * K)
    def belly(m):
        P, N = (m['P'] / K - AC) / AR, m['N']; n, big = fbm(P * 7, 4, 2), fbm(P * 2.6, 4, 1); d = np.tile(unit(V(0, 1, -.25)), (len(P), 1)); h = fuzz(m['P'] / K, N, d, 420.); x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]; top = smooth(z, -.05, .35); w = n * .10
        # The face on its back, looking up: brow, two sockets, the nose, a row of teeth towards the spinnerets.
        X, Y = x / .62, (y + .02) / .72; skull = smooth((X * 1.0) ** 2 + ((Y + .15) / .82) ** 2 + w * 2, 1.02, .86) + smooth(np.maximum(X / .56, abs(Y - .55) / .36) + w * 2, 1.05, .9); skull = np.clip(skull, 0, 1); eye = smooth(((X - .44) / .27) ** 2 + ((Y + .02) / .25) ** 2 + w * 3, 1.1, .75); nose = smooth(np.maximum(X / .13 + (.42 - Y) * .8, abs(Y - .34) / .13) + w * 2, 1.1, .8); teeth = smooth(abs(np.sin(X * 15)), .32, .12) * (abs(Y - .72) < .14) + smooth(abs(Y - .72), .03, .012); mark = skull * (1 - np.clip(eye + nose + teeth * .9 * (X < .5), 0, 1)) * top
        c = mix(dk, md, np.clip(.45 + big * .6 + h * .6, 0, 1)); c = mix(c, lt * .8, np.clip(smooth(h, .1, .5) * .45 * (1 - top * .4), 0, .6)); c = mix(c, pale, np.clip(mark * (.62 + h * .9 + n * .5), 0, .92)); c = mix(c, dk * .5, np.clip((eye + nose) * skull * top * .8, 0, .9)); c = mix(c, dk * .35, np.clip(mats.pit(m) * .6 + mats.grime(m, .3), 0, .9)); o = dict(col=c, rough=np.clip(.72 + .2 * h - (.10 if mother else .0), .4, .97), H=(.0013 * h + .0008 * n) * K)
        if mother: v = smooth(abs(fbm(P * 4.2, 3, 9)), .05, 0) * smooth(z, .5, .0); o['col'] = mix(o['col'], srgb('5a1f24'), v * .7); o['H'] = o['H'] + .0016 * v
        return o
    MAT = dict(chitin=chitin, belly=belly, hair=lambda m: dict(col=mix(dk * 1.3, lt, np.clip(.35 + fbm(m['P'] * 60, 3, 2) + m['cv'] * .2, 0, 1)), rough=.6, H=0 * m['ao']), fang=lambda m: dict(col=mix(srgb('0f0a0a'), srgb('6a2116'), smooth(m['P'][:, 2] / K, .19, .11) * .9), rough=.16 + .08 * fbm(m['P'] * 90, 3, 1), H=.0002 * fbm(m['P'] * 120, 3, 2)), eye=_eyes(K), horn=mats.bone('4a3a34', '120c0c', 1., 1.2), silk=mats.plain('cfc9b8', .75), young=lambda m: dict(col=mix(srgb('6b5138'), srgb('1c1210'), np.clip(.4 + fbm(m['P'] * 120, 3, 3) * 1.4, 0, 1)), rough=.5, H=.0006 * fbm(m['P'] * 260, 3, 4)), egg=eggy, bone=mats.bone('a99c80', '3b2f24', 1.2))
    # ---- How it moves ------------------------------------------------------------------------------------------------------------
    S = STRIKES if not mother else MOTHER; speed = 4.6 if not mother else 3.4
    def rig():
        limbs = {f'Foot{i}{q}': Limb(f'Leg{i}{q}', f'Shin{i}{q}', f'Tars{i}{q}', f'Foot{i}{q}', grip=TIP[i] * M(1 if q == 'L' else -1) * K, follow=.55, fold=38, pole=unit(V(0, 0, 1) + unit(KNEE[i] * (1, 1, 0)) * M(1 if q == 'L' else -1) * .25)) for i in range(4) for q in 'LR'}; o = lambda *a: tuple(V(*a) * K)
        st = {'Body': o(0, .02, -.035), 'Core': (-5, 0, 0), 'Skull': (-4, 0, 0), 'Abdomen': (6, 0, 0), 'ChelL': (-14, 4, 0), 'ChelR': (-14, -4, 0), 'ClawL': (-10, 0, 0), 'ClawR': (-10, 0, 0), 'PalpL': (-10, 6, 0), 'PalpR': (-10, -6, 0), 'Foot0L': o(-.10, -.02, .0), 'Foot0R': o(.10, -.02, .0)}
        rest = {q: (0, 0, 0) for q in st}; rest['Body'] = o(0, 0, -.075 if not mother else -.05); R = Rig(B, limbs, [], 'Core', st); four = {}
        for i in range(4):
            for q in 'LR': four[f'Foot{i}{q}'] = ((i % 2) * .5 + (q == 'R') * .5 + i * .035) % 1
        vw, vr = speed / 2.75, speed / 1.25; T1, T2 = (.36, .26) if not mother else (.58, .42); f = lambda *a: V(*a) * K
        curl = {'Body': o(0, .05, -.055 if not mother else .10), 'Core': (178, 0, 10), 'Skull': (10, 0, 0), 'Abdomen': (-14, 0, 6), 'ChelL': (-30, 10, 0), 'ChelR': (-30, -10, 0)}
        for i in range(4):
            for q, sg in (('L', 1), ('R', -1)): t = V((.05 + .02 * i) * sg * -1, -(-.10 + .07 * i) * -1 + .06, .56 + .03 * (i % 2)) * K; curl[f'Foot{i}{q}'] = tuple(t - TIP[i] * M(sg) * K)
        w = Walker(R, S, speed, .40 * K, 'Core', 'Skull', (four, .60, .085 * K, 20, T1), (four, .52, .10 * K, 26, T2), ('Foot0L', 'Foot0R'), jaw='ChelL', tail=(), rest=rest, dead=curl, fall={'Body': {.40: o(0, .05, .12), .56: o(0, .05, .30), .70: o(0, .05, .10)}}, heavy=1. if not mother else 1.4, bob=.6, roll=.7, gape=-1.2, look=.45); w.common(); C, go, st_ = R.clip, w.go, R.stance; v = w.v
        # Both jaws work together, and the feelers never stop.
        for n in ('Idle', 'Guard', 'Alert'): pass
        a, q, e, L = w.T('Bite')
        jaws = lambda ks: {**{'ChelL': ks, 'ChelR': {t: (x[0], -x[1], x[2]) for t, x in ks.items()}}, **{'Claw' + c: {t: (x[0] * 1.6, 0, 0) for t, x in ks.items()} for c in 'LR'}}; opn, shut = (-34, 12, 0), (18, -3, 0); B_ = lambda *a_: tuple(V(*st_['Body']) + f(*a_))
        up = lambda sg, x, y, z: v('Foot0' + 'LR'[sg < 0], f(x * sg, y, z)); up1 = lambda sg, x, y, z: v('Foot1' + 'LR'[sg < 0], f(x * sg, y, z))
        go('Bite', {'Body': {a * .6: B_(0, .12, .02), a + q * .3: B_(0, -.22, .0), e + .06: B_(0, -.22, -.03)}, 'Core': {a * .6: (-12, 0, 0), a + q * .3: (8, 0, 0), e + .06: (10, 0, 0)}, 'Skull': {a * .6: (-10, 0, 0), a + q * .3: (6, 0, 0)}, 'Abdomen': {a * .6: (14, 0, 0), a + q: (-6, 0, 0)}, **jaws({a * .6: opn, a + q * .2: (-40, 14, 0), a + q * .6: shut, e + .12: shut}), 'Foot0L': {a * .3: v('Foot0L'), a * .7: up(1, -.10, -.02, .18), a + q * .3: up(1, -.14, -.14, .0), L - .16: up(1, -.14, -.14, .0), L - .08: up(1, -.06, -.06, .05)}, 'Foot0R': {a * .3: v('Foot0R'), a * .7: up(-1, -.10, -.02, .18), a + q * .3: up(-1, -.14, -.14, .0), L - .12: up(-1, -.14, -.14, .0), L - .05: up(-1, -.06, -.06, .05)}})
        a, q, e, L = w.T('Stab')
        go('Stab', {'Body': {a * .65: B_(.03, .10, .06), a + q * .4: B_(-.03, -.12, -.02), e + .05: B_(-.03, -.12, -.03)}, 'Core': {a * .65: (-14, -12, 4), a + q * .4: (4, 12, -2), e + .05: (4, 12, 0)}, 'Foot0R': {a * .25: v('Foot0R'), a * .65: up(-1, -.18, .16, .52), a - .03: up(-1, -.22, .06, .56), a + q * .5: up(-1, -.50, -.34, .10), e: up(-1, -.50, -.36, .06), e + .16: up(-1, -.30, -.10, .12), L - .08: v('Foot0R')}, **jaws({a: opn, e + .1: (-10, 4, 0)}), 'Abdomen': {a * .65: (12, 6, 0), a + q: (-4, -6, 0)}})
        a, q, e, L = w.T('Flurry'); hits = np.linspace(a + .02, e - .06, 4); K_ = {c: {a * .2: v('Foot0' + c), a * .7: up(1 if c == 'L' else -1, -.20, .14, .50)} for c in 'LR'}
        for i, t in enumerate(hits): c, d = 'RL'[i % 2], 'LR'[i % 2]; sg = 1 if c == 'L' else -1; K_[c][t + .05] = up(sg, -.46, -.26, .12); K_[d][t + .05] = up(-sg, -.20, .08, .52)
        for c in 'LR': K_[c][L - .16] = up(1 if c == 'L' else -1, -.12, .0, .16)
        go('Flurry', {'Foot0L': K_['L'], 'Foot0R': K_['R'], 'Body': {a * .7: B_(0, .10, .06), a: B_(0, -.02, .05), e: B_(0, -.16, .03), e + .1: B_(0, -.12, 0)}, 'Core': {a * .7: (-18, 0, 0), **{t + .05: (-8, 9 * (1 if i % 2 == 0 else -1), 0) for i, t in enumerate(hits)}}, **jaws({a * .7: opn, a + q * .3: (-12, 4, 0), a + q * .6: opn, e: (-10, 4, 0)}), 'Abdomen': {a: (14, 0, 0)}})
        a, q, e, L = w.T('Slam')
        go('Slam', {'Body': {a * .7: B_(0, .16, .16), a - .04: B_(0, .10, .18), e: B_(0, -.12, -.10), e + .16: B_(0, -.12, -.12)}, 'Core': {a * .7: (-38, 0, 0), a - .04: (-36, 0, 0), e: (12, 0, 0), e + .16: (13, 0, 0)}, 'Abdomen': {a * .7: (30, 0, 0), e: (-8, 0, 0)}, 'Skull': {a * .7: (12, 0, 0), e: (-14, 0, 0)}, **jaws({a * .5: opn, e: (-20, 8, 0)}), **{f'Foot0{c}': {a * .25: v('Foot0' + c), a * .7: up(s_, -.16, .16, .80), a - .04: up(s_, -.14, .04, .84), e - .02: up(s_, -.38, -.18, .0), e + .22: up(s_, -.38, -.18, .0), L - .1: up(s_, -.15, -.06, .08)} for c, s_ in (('L', 1), ('R', -1))}, **{f'Foot1{c}': {a * .35: v('Foot1' + c), a * .7: up1(s_, -.30, -.10, .50), a - .04: up1(s_, -.30, -.16, .52), e: up1(s_, -.26, -.24, .0), e + .24: up1(s_, -.26, -.24, 0), L - .08: up1(s_, -.1, -.08, .07)} for c, s_ in (('L', 1), ('R', -1))}})
        a, q, e, L = w.T('Lash'); u = a - .12; air = lambda n, i, sg: {u - .06: v(n), u + .06: v(n, f(-.10 * sg, .10 if i > 1 else -.02, .16)), a + q * .4: v(n, f(-.16 * sg, -.10 if i < 2 else .16, .30 if i < 2 else .14)), e + .02: v(n), }
        go('Lash', {'Body': {u * .7: B_(0, .16, -.10), u - .03: B_(0, .16, -.12), a + q * .3: B_(0, -.10, .26), e: B_(0, -.14, .0), e + .10: B_(0, -.10, -.10)}, 'Core': {u * .7: (4, 0, 0), a: (-24, 0, 0), e: (10, 0, 0), e + .1: (6, 0, 0)}, 'Abdomen': {u * .7: (-12, 0, 0), a: (20, 0, 0), e: (-10, 0, 0)}, 'Skull': {a: (-12, 0, 0), e: (4, 0, 0)}, **jaws({u: (-20, 8, 0), a: (-42, 14, 0), e - .04: (-42, 14, 0), e + .03: shut, e + .2: shut}), **{f'Foot{i}{c}': air(f'Foot{i}{c}', i, 1 if c == 'L' else -1) for i in range(4) for c in 'LR'}})
        a, q, e, L = w.T('Venom'); hold_ = lambda y, z, p: 0
        go('Venom', {'Body': {a * .7: B_(0, .14, .10), a: B_(0, .06, .10), a + q * .5: B_(0, -.08, .05), e: B_(0, -.06, .03)}, 'Core': {a * .7: (-26, 0, 0), a + q * .3: (-6, 0, 0), e: (-4, 0, 0)}, 'Abdomen': {a * .5: (26, 0, 0), a: (34, 0, 0), a + q * .5: (4, 0, 0), e: (0, 0, 0)}, 'Skull': {a * .7: (-6, 0, 0), a + .04: (4, 0, 0), a + q * .5: (2, 12, 0), e: (2, -12, 0)}, **jaws({a * .6: (-30, 10, 0), a: (-46, 16, 0), e: (-46, 16, 0), e + .15: (-10, 4, 0)}), **{f'Foot0{c}': {a * .3: v('Foot0' + c), a * .75: up(s_, .04, .06, .56), a: up(s_, .06, .02, .54), e: up(s_, .06, .02, .50), L - .1: up(s_, 0, 0, .12)} for c, s_ in (('L', 1), ('R', -1))}})
        # Round on whoever is behind: the whole of it spins on the spot, hind legs raking.
        a, q, e, L = w.T('Whirl'); ang = [(0, 0), (a * .7, -24), (a + q * .5, 180), (e, 300), (L - .1, 360), (L, 360)]; tt = np.linspace(a * .7, L - .1, 22); dd = np.interp(tt, [x for x, _ in ang], [y for _, y in ang]); F_ = {}
        for i in range(4):
            for c, sg in (('L', 1), ('R', -1)):
                n = f'Foot{i}{c}'; base = TIP[i] * M(sg) * K + V(*R.stance.get(n, (0, 0, 0))); ks = {0: tuple(v(n))}; last = 0.
                for t, d in zip(tt, dd): g = (d / 80 + four[n]) % 1; mv = d if g > .5 else max(last, d - 40); last = mv; p = rz(radians(mv)) @ (base * V(*( (1.12, 1.12, 1) if i == 3 else (1, 1, 1)))) ; ks[float(t)] = tuple(p - TIP[i] * M(sg) * K + V(0, 0, (.07 if g > .5 else 0) + (.12 * sin(pi * (t - tt[0]) / (tt[-1] - tt[0])) if i == 3 else 0)) * K)
                ks[L] = tuple(v(n)); F_[n] = ks; F_[n + '.turn'] = {0: (0, 0, 0), **{float(t): (0, float(d), 0) for t, d in zip(tt, dd)}, L: (0, 360, 0)}          # the foot goes round with the body
        go('Whirl', {**F_, 'Core': {t: (R.stance['Core'][0], y, 0) for t, y in ang}, 'Body': {a * .7: B_(0, 0, -.05), a + q * .5: B_(0, 0, .02), e: B_(0, 0, .0)}, 'Abdomen': {a: (10, -14, 0), a + q * .5: (18, -16, 0), e: (10, 10, 0)}, **jaws({a: opn, e: (-10, 4, 0)})}, end={**R.stance, 'Core': (R.stance['Core'][0], 360, 0)})
        if mother:
            a, q, e, L = w.T('Brood'); go('Brood', {'Body': {a * .4: B_(0, .04, -.10), a: B_(0, .02, .10), a + q * .5: B_(0, .02, -.04), e: B_(0, .02, .06)}, 'Core': {a * .4: (10, 0, 0), a: (-20, 0, 0), e: (-12, 0, 0)}, 'Abdomen': {a * .4: (-16, 0, 0), a - .1: (38, 0, 0), a + q * .25: (24, 10, 8), a + q * .5: (40, -10, -8), a + q * .75: (24, 8, 6), e: (34, 0, 0)}, **jaws({a: (-42, 14, 0), e: (-42, 14, 0)}), **{f'Foot0{c}': {a * .4: v('Foot0' + c), a: up(s_, .10, .0, .60), e: up(s_, .10, .0, .56), L - .1: up(s_, 0, 0, .10)} for c, s_ in (('L', 1), ('R', -1))}})
        return R
    s_ = K; return dict(NAME=name, B=B, MAT=MAT, build=build, rig=rig, STRIKES=S, STAGE=dict(eye=V(-2.0, -2.6, 1.7) * s_, at=V(0, 0, .35) * s_, wide=2.6 * s_), SHOTS=[(tuple(V(*e) * s_), tuple(V(*a) * s_), w_ * s_) for e, a, w_ in (((-2.0, -3, 1.7), (0, 0, .33), 2.0), ((-4, -.01, .9), (0, .05, .36), 2.0), ((0, -4, 1.1), (0, 0, .34), 2.0), ((.9, -2.4, 1.1), (.02, -.28, .38), .62), ((2.0, 3, 2.2), (0, .1, .36), 2.0), ((.5, .6, 4), (0, .05, .4), 2.0))], FRONT=.42 * s_)
EYES = ((.029, -.349, .420, .0195), (.066, -.328, .418, .0115), (.040, -.318, .458, .0085), (.074, -.285, .452, .0095))
def _eyes(K):
    # Wet black domes lit from inside: a dark middle, a burning ring round it with the light broken into spokes, black again at the lid.
    C_ = np.array([(sg * x, y, z) for x, y, z, r in EYES for sg in (1, -1)]); D_ = np.array([unit(V(sg * x * 2.2, -.12, .02)) for x, y, z, r in EYES for sg in (1, -1)])
    def f(m):
        i = cKDTree(C_).query(m['P'] / K)[1]; N, d = m['N'], D_[i]; c = (N * d).sum(1); s = np.degrees(np.arccos(np.clip(c, -1, 1))); q = N - d * c[:, None]; a = np.arctan2(q[:, 2], np.abs(q[:, 0]) + .3 * q[:, 1]); sp = .62 + .38 * np.sin(a * 11 + 3 * np.sin(a * 3)); ring = smooth(s, 14, 24) * smooth(s, 62, 34); return dict(col=mix(srgb('060202'), srgb('5a0d08'), np.clip(ring * .8, 0, 1)), rough=.05 + .1 * smooth(s, 60, 85), H=0 * c, glow=srgb('ff2a10') * (ring * sp * 2.3 + .10 * smooth(s, 20, 5))[:, None])
    return f
def eggy(m): P = m['P']; n = fbm(P * 26, 4, 3); v = smooth(abs(fbm(P * 40, 3, 5)), .06, 0); yolk = np.clip(.45 + n * 1.1, 0, 1)[:, None]; return dict(col=mix(srgb('c79a5a'), srgb('5d2a1c'), np.clip(.35 + n + v * .4, 0, 1)), rough=np.clip(.46 + .2 * n - .1 * mats.edge(m), .25, .8), H=.0016 * n + .0009 * v, glow=srgb('ff7a30') * yolk * smooth(fbm(P * 9, 2, 8), -.15, .25)[:, None] * .11)
STRIKES = dict(
    Bite=dict(socket='Fang', damage=10, reach=1.2, time=(.34, .16, .42), cooldown=.7, advance=.25, radius=.26, weight=1.4, stagger=.35, push=.4, note='rocks back, then both fangs down'),
    Stab=dict(socket='Foot0R', damage=8, reach=1.6, time=(.38, .16, .40), cooldown=.8, advance=.1, radius=.22, weight=1.3, stagger=.3, push=.5, note='one foreleg like a spear'),
    Lash=dict(socket='Fang', damage=11, minimum=1.3, reach=2.8, time=(.50, .20, .55), cooldown=2., advance=1.8, radius=.30, weight=1.1, stagger=.6, push=.8, note='the pounce'),
    Flurry=dict(socket='Foot0L', damage=5, reach=1.6, time=(.42, .60, .55), cooldown=2.4, advance=.2, radius=.28, weight=.9, stagger=.25, push=.3, note='four stabs, right and left'),
    Slam=dict(socket='Foot0L', damage=15, reach=1.6, time=(.74, .14, .62), cooldown=4., radius=.45, weight=.7, stagger=1., push=1.2, armor=10, note='rears to its full height and drops on both forelegs'),
    Venom=dict(socket='Fang', damage=7, minimum=1.2, reach=2.1, time=(.70, .36, .56), cooldown=6., radius=1.2, weight=.6, stagger=.2, push=.2, blockable=False, note='spits, sweeping left to right'),
    Whirl=dict(socket='Foot3L', damage=9, reach=1.6, time=(.34, .34, .46), cooldown=2., radius=.30, weight=1.2, stagger=.5, push=.8, flank=True, note='spins on whoever is behind it'))
def grown(d, k, r, t, **m):
    d = {**d, 'damage': k, 'reach': round(d['reach'] * r, 2), 'time': tuple(round(x * t, 3) for x in d['time']), 'radius': round(d['radius'] * 1.45, 2)}
    for q in ('advance', 'minimum'):
        if q in d: d[q] = round(d[q] * r, 2)
    return {**d, **m}
S_ = STRIKES
MOTHER = dict(Bite=grown(S_['Bite'], 19, 1.5, 1.3), Stab=grown(S_['Stab'], 16, 1.5, 1.25), Lash=grown(S_['Lash'], 19, 1.5, 1.2, armor=16), Flurry=grown(S_['Flurry'], 8, 1.5, 1.2), Slam=grown(S_['Slam'], 28, 1.5, 1.3, armor=34, stagger=1.6, push=2., blockable=False), Venom=grown(S_['Venom'], 14, 1.6, 1.15, armor=20, reach=3.1), Whirl=grown(S_['Whirl'], 17, 1.5, 1.4, armor=16),
    Brood=dict(socket='Abdomen', damage=10, reach=2.4, time=(.95, .80, .75), cooldown=11., radius=2., weight=.5, stagger=.5, push=1.6, blockable=False, armor=40, note='shakes the hatching brood off its back over everything around it'))
if __name__ != 'mats': globals().update(make('Spider', 1.))
